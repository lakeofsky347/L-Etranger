#!/usr/bin/env python3
"""Tencent Cloud Hunyuan 3D (ai3d v20250513) CLI pipeline for Outstander.

Official API alignment (verified against tencentcloud-sdk-python-ai3d v20250513):
  - SubmitHunyuanTo3DProJob:
      * Front view via ImageBase64; auxiliary views via MultiViewImages (ViewImage).
      * Model 3.0 ViewTypes: left, right, back (supports LowPoly / Geometry / Normal).
      * Model 3.1 ViewTypes: left, right, back, top, bottom, left_front, right_front (LowPoly unavailable).
      * Single-side resolution: 128..5000 px; total raw image bytes <= 6 MB (<= 8 MB after Base64).
  - SubmitAutoRiggingJob:
      * File3D uses InputFile3D (FBX/GLB, <= 60 MB). Humanoid requires A/T-Pose, empty hands.
      * Optional MotionType (1..48) for humanoid preview/preset; omit for quadrupeds.
  - SubmitHunyuanTo3DMotionJob (HY-Motion-1.0):
      * Prompt <= 128 chars, Duration 1..12s, RetargetFile (InputFile3D from AutoRigging output).
  - SubmitHunyuan3DPartJob (Model 1.5):
      * FBX part segmentation via InputFile3D.

Standard workflow reads per-asset directories:
  - Docs/characters/<id>/{views/*.png, spec.yaml, motions.md}
  - Docs/props/<id>/{views/*.png, spec.yaml}
"""

from __future__ import annotations

import argparse
import base64
import json
import os
import subprocess
import time
from pathlib import Path
from typing import Dict, List, Optional

import requests
import yaml
from dotenv import load_dotenv
from PIL import Image
from tencentcloud.ai3d.v20250513 import ai3d_client, models
from tencentcloud.common import credential
from tencentcloud.common.profile.client_profile import ClientProfile
from tencentcloud.common.profile.http_profile import HttpProfile

TOOLS_DIR = Path(__file__).resolve().parent
PROJECT_ROOT = TOOLS_DIR.parent.parent
DEFAULT_OUT_ROOT = TOOLS_DIR / "output"

VIEW_TYPES_3_0 = {"left", "right", "back"}
VIEW_TYPES_3_1 = {"left", "right", "back", "top", "bottom", "left_front", "right_front"}
MAX_BASE64_RAW_BYTES = 6 * 1024 * 1024  # 6 MB raw -> <= 8 MB Base64 cap

load_dotenv(TOOLS_DIR / ".env")


def _build_client(region: Optional[str] = None) -> ai3d_client.Ai3dClient:
    secret_id = os.getenv("TENCENTCLOUD_SECRET_ID", "").strip()
    secret_key = os.getenv("TENCENTCLOUD_SECRET_KEY", "").strip()
    if not secret_id or not secret_key or "your_secret_" in secret_id:
        raise RuntimeError(
            "Missing Tencent Cloud credentials. Copy Tools/Hunyuan3D/.env.example to "
            "Tools/Hunyuan3D/.env and set TENCENTCLOUD_SECRET_ID and TENCENTCLOUD_SECRET_KEY."
        )

    reg = region or os.getenv("TENCENTCLOUD_REGION", "ap-guangzhou")
    cred = credential.Credential(secret_id, secret_key)
    http_profile = HttpProfile()
    http_profile.endpoint = "ai3d.tencentcloudapi.com"
    http_profile.reqTimeout = 120
    client_profile = ClientProfile()
    client_profile.httpProfile = http_profile
    return ai3d_client.Ai3dClient(cred, reg, client_profile)


def _validate_and_encode_views(front: Path, extra_views: Dict[str, Path], model_ver: str) -> tuple[str, List[models.ViewImage]]:
    allowed = VIEW_TYPES_3_1 if model_ver == "3.1" else VIEW_TYPES_3_0
    all_files = [("front", front)]
    for k, v in extra_views.items():
        if k not in allowed:
            print(f"  [WARN] Skipping view '{k}' (unsupported on Model {model_ver}; supported: {sorted(allowed)})")
            continue
        all_files.append((k, v))

    total_bytes = 0
    for vname, p in all_files:
        if not p.exists():
            raise FileNotFoundError(f"View '{vname}' not found: {p}")
        size = p.stat().st_size
        total_bytes += size
        with Image.open(p) as im:
            w, h = im.size
            if not (128 <= w <= 5000 and 128 <= h <= 5000):
                raise ValueError(f"View '{vname}' resolution {w}x{h} outside Tencent [128, 5000] limit: {p}")

    if total_bytes > MAX_BASE64_RAW_BYTES:
        raise ValueError(
            f"Combined raw image size {total_bytes / (1024*1024):.2f} MB exceeds Tencent Base64 6.00 MB limit."
        )

    front_b64 = base64.b64encode(front.read_bytes()).decode("ascii")
    mv_list: List[models.ViewImage] = []
    for vname, p in all_files[1:]:
        vi = models.ViewImage()
        vi.ViewType = vname
        vi.ViewImageBase64 = base64.b64encode(p.read_bytes()).decode("ascii")
        mv_list.append(vi)
    return front_b64, mv_list


def _download_file(url: str, dest: Path) -> Path:
    dest.parent.mkdir(parents=True, exist_ok=True)
    # Prefer IPv4 direct curl for Tencent COS reliability on macOS (avoids IPv6/proxy stalls)
    r = subprocess.run(
        ["curl", "--noproxy", "*", "--ipv4", "-fSL", "--connect-timeout", "30", "-o", str(dest), url],
        capture_output=True,
        text=True,
    )
    if r.returncode != 0:
        r2 = subprocess.run(
            ["curl", "--ipv4", "-fSL", "--connect-timeout", "30", "-o", str(dest), url],
            capture_output=True,
            text=True,
        )
        if r2.returncode != 0:
            raise RuntimeError(f"Failed downloading {url[:80]}:\n{r.stderr}\n{r2.stderr}")
    return dest


def _poll_job(poll_fn, job_id: str, interval: float = 5.0, timeout: float = 900.0):
    t0 = time.monotonic()
    while True:
        resp = poll_fn(job_id)
        status = getattr(resp, "Status", "UNKNOWN")
        elapsed = int(time.monotonic() - t0)
        print(f"  [{elapsed:>3d}s] Job {job_id}: {status}", flush=True)
        if status == "DONE":
            return resp
        if status == "FAIL":
            code = getattr(resp, "ErrorCode", "")
            msg = getattr(resp, "ErrorMessage", "")
            raise RuntimeError(f"Tencent Cloud ai3d job {job_id} failed: {code} - {msg}")
        if time.monotonic() - t0 > timeout:
            raise TimeoutError(f"Timed out waiting for job {job_id} after {timeout}s")
        time.sleep(interval)


def _call_with_retry(fn, max_retries: int = 8, wait_s: float = 12.0):
    from tencentcloud.common.exception.tencent_cloud_sdk_exception import TencentCloudSDKException
    for attempt in range(1, max_retries + 1):
        try:
            return fn()
        except TencentCloudSDKException as e:
            if e.code in ("RequestLimitExceeded.JobNumExceed", "FailedOperation.RequestTimeout") and attempt < max_retries:
                print(f"  [RETRY {attempt}/{max_retries}] {e.code} — waiting {wait_s:.0f}s...", flush=True)
                time.sleep(wait_s)
            else:
                raise


def _save_result_files(result_files, out_dir: Path, stem: str) -> List[Dict[str, str]]:
    saved: List[Dict[str, str]] = []
    if not result_files:
        return saved
    for idx, f3d in enumerate(result_files):
        ftype = (getattr(f3d, "Type", None) or "GLB").lower()
        url = getattr(f3d, "Url", None)
        preview = getattr(f3d, "PreviewImageUrl", None)
        entry: Dict[str, str] = {"type": ftype}
        if url:
            ext = "zip" if ".zip" in url.lower() else ftype
            suffix = f"_{idx}" if idx > 0 else ""
            out_path = out_dir / f"{stem}{suffix}.{ext}"
            _download_file(url, out_path)
            entry["url"] = url
            entry["path"] = str(out_path)
            print(f"  Downloaded 3D asset -> {out_path}")
        if preview:
            prev_path = out_dir / f"{stem}_preview{idx}.png"
            _download_file(preview, prev_path)
            entry["preview_url"] = preview
            entry["preview_path"] = str(prev_path)
        saved.append(entry)
    return saved


def _resolve_asset_dir(asset_dir: Path) -> tuple[dict, Path, Dict[str, Path]]:
    spec_path = asset_dir / "spec.yaml"
    if not spec_path.exists():
        raise FileNotFoundError(f"Missing spec.yaml in {asset_dir}")
    spec = yaml.safe_load(spec_path.read_text(encoding="utf-8"))
    views_cfg = spec.get("hunyuan3d", {}).get("views", {})
    if "front" not in views_cfg:
        raise ValueError(f"{spec_path} must declare hunyuan3d.views.front")
    front = asset_dir / views_cfg["front"]
    extras = {k: asset_dir / v for k, v in views_cfg.items() if k != "front"}
    return spec, front, extras


def cmd_generate(args: argparse.Namespace) -> Path:
    spec = None
    front_path: Optional[Path] = Path(args.front) if args.front else None
    extra_views: Dict[str, Path] = {}

    if args.asset_dir:
        asset_dir = Path(args.asset_dir)
        spec, front_path, extra_views = _resolve_asset_dir(asset_dir)
        args.name = args.name or spec["id"]
        if args.out_dir is None:
            args.out_dir = str(DEFAULT_OUT_ROOT / args.name)
        hy_cfg = spec.get("hunyuan3d", {})
        if args.model is None:
            args.model = str(hy_cfg.get("model", "3.0"))
        if args.generate_type is None:
            args.generate_type = str(hy_cfg.get("generate_type", "Geometry"))
        # Omit FaceCount unless explicitly passed via --face-count (saves 10 credits/asset; Blender decimates locally)

    args.model = args.model or os.getenv("HY3D_MODEL", "3.0")
    args.generate_type = args.generate_type or os.getenv("HY3D_GENERATE_TYPE", "Geometry")
    out_dir = Path(args.out_dir or (DEFAULT_OUT_ROOT / (args.name or "manual")))
    out_dir.mkdir(parents=True, exist_ok=True)

    for vtype in ("left", "right", "back", "top", "bottom", "left_front", "right_front"):
        val = getattr(args, vtype, None)
        if val:
            extra_views[vtype] = Path(val)

    if args.model == "3.1" and args.generate_type == "LowPoly":
        raise ValueError("Tencent Cloud Model 3.1 does not support GenerateType=LowPoly; use Geometry or Model 3.0.")

    client = _build_client(args.region)
    req = models.SubmitHunyuanTo3DProJobRequest()
    req.Model = args.model
    req.GenerateType = args.generate_type
    req.ResultFormat = args.result_format
    req.EnablePBR = bool(args.enable_pbr)

    if args.generate_type == "LowPoly":
        req.PolygonType = args.polygon_type
    elif args.face_count:
        req.FaceCount = int(args.face_count)

    if front_path:
        front_b64, mv_list = _validate_and_encode_views(front_path, extra_views, args.model)
        req.ImageBase64 = front_b64
        if mv_list:
            req.MultiViewImages = mv_list
    elif args.prompt:
        req.Prompt = args.prompt
    else:
        raise ValueError("Provide --asset-dir, --front, or --prompt.")

    used_views = ["front"] + [v.ViewType for v in (req.MultiViewImages or [])] if front_path else ["prompt"]
    print(
        f"Submitting HunyuanTo3DProJob (name={args.name}, model={req.Model}, "
        f"type={req.GenerateType}, views={used_views}, format={req.ResultFormat})..."
    )
    resp = _call_with_retry(lambda: client.SubmitHunyuanTo3DProJob(req))
    job_id = resp.JobId
    print(f"Submitted JobId: {job_id}")

    def _query(jid: str):
        q = models.QueryHunyuanTo3DProJobRequest()
        q.JobId = jid
        return client.QueryHunyuanTo3DProJob(q)

    done = _poll_job(_query, job_id, interval=args.poll_interval)
    files = _save_result_files(done.ResultFile3Ds, out_dir, f"{args.name}_raw")

    manifest = {
        "name": args.name,
        "job_id": job_id,
        "model": args.model,
        "generate_type": args.generate_type,
        "face_count": args.face_count,
        "credits_consumed": getattr(done, "ResultCreditConsumed", None),
        "credit_details": getattr(done, "ResultCreditDetails", None),
        "views": used_views,
        "files": files,
    }
    manifest_path = out_dir / f"{args.name}_manifest.json"
    manifest_path.write_text(json.dumps(manifest, indent=2, ensure_ascii=False), encoding="utf-8")
    print(f"Saved manifest -> {manifest_path}")

    if args.postprocess and spec and files:
        raw_path = next((f["path"] for f in files if f.get("path", "").lower().endswith((".glb", ".fbx", ".obj"))), None)
        if raw_path:
            _run_blender_postprocess(spec, Path(raw_path), out_dir)

    return manifest_path


def _run_blender_postprocess(spec: dict, input_mesh: Path, out_dir: Path) -> None:
    bp = spec["blender_postprocess"]
    blender_bin = os.getenv("BLENDER_BIN", "blender")
    fbx_out = PROJECT_ROOT / bp["unity_fbx"]
    qa_png = out_dir / f"{spec['id']}_qa_preview.png"
    cmd = [
        blender_bin,
        "--background",
        "--python",
        str(TOOLS_DIR / "blender_postprocess.py"),
        "--",
        "--input",
        str(input_mesh),
        "--output",
        str(fbx_out),
        "--height",
        str(spec["dimensions"]["height_m"]),
        "--target-tris",
        str(bp["target_tris"]),
        "--base-slot",
        bp.get("base_material_slot", "Mat_ActorCoolWhite"),
        "--qa-render",
        str(qa_png),
    ]
    for slot in bp.get("secondary_material_slots", []):
        cmd.extend(["--secondary-slot", slot])
    for slot in bp.get("accent_material_slots", []):
        cmd.extend(["--accent-slot", slot])
    print(f"Running Blender post-process -> {fbx_out}")
    subprocess.run(cmd, check=True)


def cmd_rig(args: argparse.Namespace) -> Path:
    """Submit Tencent Cloud native Auto-Rigging (SubmitAutoRiggingJob) using InputFile3D."""
    client = _build_client(args.region)
    out_dir = Path(args.out_dir or (DEFAULT_OUT_ROOT / args.name))
    out_dir.mkdir(parents=True, exist_ok=True)

    f3d = models.InputFile3D()
    f3d.Type = args.file_type.upper()
    f3d.Url = args.url

    req = models.SubmitAutoRiggingJobRequest()
    req.File3D = f3d
    if args.motion_type is not None:
        req.MotionType = int(args.motion_type)

    print(f"Submitting AutoRiggingJob (name={args.name}, type={f3d.Type}, motion_type={args.motion_type})...")
    resp = client.SubmitAutoRiggingJob(req)
    job_id = resp.JobId
    print(f"Submitted AutoRigging JobId: {job_id}")

    def _query(jid: str):
        q = models.DescribeAutoRiggingJobRequest()
        q.JobId = jid
        return client.DescribeAutoRiggingJob(q)

    done = _poll_job(_query, job_id, interval=args.poll_interval)
    files = _save_result_files(done.ResultFile3Ds, out_dir, f"{args.name}_rigged")
    mpath = out_dir / f"{args.name}_rig_manifest.json"
    mpath.write_text(json.dumps({"name": args.name, "job_id": job_id, "files": files}, indent=2), encoding="utf-8")
    print(f"Saved rig manifest -> {mpath}")
    return mpath


def cmd_motion(args: argparse.Namespace) -> None:
    """Generate skeletal animation FBX via Tencent HY-Motion-1.0 (SubmitHunyuanTo3DMotionJob)."""
    client = _build_client(args.region)

    jobs_to_run = []
    if args.char_dir:
        cdir = Path(args.char_dir)
        spec = yaml.safe_load((cdir / "spec.yaml").read_text(encoding="utf-8"))
        if spec["rigging_and_skinning"]["rig_type"] != "Humanoid":
            raise ValueError(f"{spec['id']} is non-humanoid ({spec['rigging_and_skinning']['rig_type']}); HY-Motion-1.0 supports humanoid rigs only.")
        clip_filter = set(args.clips) if args.clips else None
        for m in spec.get("motions", []):
            if clip_filter and m["clip"] not in clip_filter:
                continue
            jobs_to_run.append((m["clip"], m["hy_motion_prompt"], int(m.get("duration_s", 5))))
        out_dir = Path(args.out_dir or (DEFAULT_OUT_ROOT / spec["id"] / "motions"))
    else:
        if not args.prompt:
            raise ValueError("Provide either --char-dir or --prompt.")
        jobs_to_run.append((args.name or "motion", args.prompt, int(args.duration)))
        out_dir = Path(args.out_dir or (DEFAULT_OUT_ROOT / "motions"))

    out_dir.mkdir(parents=True, exist_ok=True)
    for clip_name, prompt, duration in jobs_to_run:
        if len(prompt) > 128:
            raise ValueError(f"HY-Motion-1.0 Prompt exceeds 128-char hard limit ({len(prompt)}): {clip_name}")

        req = models.SubmitHunyuanTo3DMotionJobRequest()
        req.Model = "HY-Motion-1.0"
        req.Prompt = prompt
        req.Duration = max(1, min(12, duration))
        req.EnableMesh = not args.skeleton_only
        req.EnableRewrite = bool(args.enable_rewrite)
        req.EnableDurationEst = bool(args.enable_duration_est)
        if args.retarget_url:
            rf = models.InputFile3D()
            rf.Type = "FBX"
            rf.Url = args.retarget_url
            req.RetargetFile = rf

        print(f"Submitting HY-Motion-1.0 job '{clip_name}' ({len(prompt)}/128 chars, {req.Duration}s)...")
        resp = _call_with_retry(lambda: client.SubmitHunyuanTo3DMotionJob(req))
        job_id = resp.JobId
        print(f"Submitted Motion JobId: {job_id}")

        def _query(jid: str):
            q = models.DescribeHunyuanTo3DMotionJobRequest()
            q.JobId = jid
            return client.DescribeHunyuanTo3DMotionJob(q)

        done = _poll_job(_query, job_id, interval=args.poll_interval)
        _save_result_files(done.ResultFile3Ds, out_dir, clip_name)


def cmd_part(args: argparse.Namespace) -> None:
    """Run Tencent Cloud 3D Part Segmentation (Model 1.5, FBX input)."""
    client = _build_client(args.region)
    out_dir = Path(args.out_dir or (DEFAULT_OUT_ROOT / args.name))
    out_dir.mkdir(parents=True, exist_ok=True)

    f3d = models.InputFile3D()
    f3d.Type = "FBX"
    f3d.Url = args.url

    req = models.SubmitHunyuan3DPartJobRequest()
    req.Model = "1.5"
    req.File = f3d
    req.EnableStagedGeneration = bool(args.staged)
    req.EnablePostProcess = bool(args.enable_postprocess)

    resp = client.SubmitHunyuan3DPartJob(req)
    job_id = resp.JobId
    print(f"Submitted Part Segmentation JobId: {job_id}")

    def _query(jid: str):
        q = models.QueryHunyuan3DPartJobRequest()
        q.JobId = jid
        return client.QueryHunyuan3DPartJob(q)

    done = _poll_job(_query, job_id, interval=args.poll_interval)
    _save_result_files(done.ResultFile3Ds, out_dir, f"{args.name}_parts")


def cmd_batch(args: argparse.Namespace) -> None:
    dirs: List[Path] = []
    if args.kind in ("characters", "all"):
        dirs.extend(sorted(p for p in (PROJECT_ROOT / "Docs" / "characters").glob("*") if (p / "spec.yaml").exists()))
    if args.kind in ("props", "all"):
        dirs.extend(sorted(p for p in (PROJECT_ROOT / "Docs" / "props").glob("*") if (p / "spec.yaml").exists()))

    selected = set(args.ids) if args.ids else None
    for d in dirs:
        if selected and d.name not in selected:
            continue
        gen_ns = argparse.Namespace(
            asset_dir=str(d),
            name=None,
            out_dir=None,
            front=None,
            left=None,
            right=None,
            back=None,
            top=None,
            bottom=None,
            left_front=None,
            right_front=None,
            prompt=None,
            model=args.model,
            generate_type=args.generate_type,
            polygon_type="triangle",
            face_count=args.face_count,
            result_format="GLB",
            enable_pbr=False,
            postprocess=args.postprocess,
            region=args.region,
            poll_interval=args.poll_interval,
        )
        cmd_generate(gen_ns)


def build_parser() -> argparse.ArgumentParser:
    p = argparse.ArgumentParser(description="Outstander Tencent Hunyuan 3D Pipeline CLI (ai3d v20250513)")
    p.add_argument("--region", default=None, help="Tencent Cloud region (default: ap-guangzhou)")
    p.add_argument("--poll-interval", type=float, default=5.0)
    sub = p.add_subparsers(dest="command", required=True)

    g = sub.add_parser("generate", help="Run Pro 3.0/3.1 multi-view generation from asset dir or individual view files")
    g.add_argument("--asset-dir", help="Path to Docs/characters/<id> or Docs/props/<id>")
    g.add_argument("--name", default=None)
    g.add_argument("--out-dir", default=None)
    g.add_argument("--front")
    g.add_argument("--left")
    g.add_argument("--right")
    g.add_argument("--back")
    g.add_argument("--top")
    g.add_argument("--bottom")
    g.add_argument("--left-front", dest="left_front")
    g.add_argument("--right-front", dest="right_front")
    g.add_argument("--prompt")
    g.add_argument("--model", default=None, choices=["3.0", "3.1"])
    g.add_argument("--generate-type", default=None, choices=["Geometry", "LowPoly", "Normal"])
    g.add_argument("--polygon-type", default="triangle", choices=["triangle", "quadrilateral"])
    g.add_argument("--face-count", type=int, default=None)
    g.add_argument("--result-format", default="GLB", choices=["GLB", "OBJ", "FBX"])
    g.add_argument("--enable-pbr", action="store_true")
    g.add_argument("--postprocess", action="store_true")
    g.set_defaults(func=cmd_generate)

    rig = sub.add_parser("rig", help="Run Tencent Cloud native Auto-Rigging (SubmitAutoRiggingJob)")
    rig.add_argument("--name", required=True)
    rig.add_argument("--url", required=True, help="Generated GLB/FBX ResultFile3D URL (valid 24h)")
    rig.add_argument("--file-type", default="GLB", choices=["GLB", "FBX"])
    rig.add_argument("--motion-type", type=int, default=None, help="Optional humanoid preset 1..48 (omit for quadrupeds)")
    rig.add_argument("--out-dir", default=None)
    rig.set_defaults(func=cmd_rig)

    mot = sub.add_parser("motion", help="Generate skeletal animation FBX via HY-Motion-1.0")
    mot.add_argument("--char-dir", help="Character directory Docs/characters/<id> containing spec.yaml")
    mot.add_argument("--clips", nargs="*", help="Optional subset of clip names from spec.yaml")
    mot.add_argument("--name", default=None)
    mot.add_argument("--prompt", help="Single motion prompt (<= 128 chars)")
    mot.add_argument("--duration", type=int, default=5, help="Duration in seconds (1..12)")
    mot.add_argument("--retarget-url", help="Rigged FBX URL from SubmitAutoRiggingJob to retarget onto")
    mot.add_argument("--skeleton-only", action="store_true")
    mot.add_argument("--enable-rewrite", action="store_true")
    mot.add_argument("--enable-duration-est", action="store_true")
    mot.add_argument("--out-dir", default=None)
    mot.set_defaults(func=cmd_motion)

    part = sub.add_parser("part", help="Split FBX into sub-mesh parts via Hunyuan 3D Part 1.5")
    part.add_argument("--name", required=True)
    part.add_argument("--url", required=True, help="FBX URL")
    part.add_argument("--staged", action="store_true")
    part.add_argument("--enable-postprocess", action="store_true")
    part.add_argument("--out-dir", default=None)
    part.set_defaults(func=cmd_part)

    b = sub.add_parser("batch", help="Batch generate from Docs/characters/* and/or Docs/props/*")
    b.add_argument("--kind", default="all", choices=["characters", "props", "all"])
    b.add_argument("--ids", nargs="*", help="Specific asset folder names (e.g. 01_Marie 01_Revolver)")
    b.add_argument("--model", default=None, choices=["3.0", "3.1"])
    b.add_argument("--generate-type", default=None, choices=["Geometry", "LowPoly", "Normal"])
    b.add_argument("--face-count", type=int, default=None)
    b.add_argument("--postprocess", action="store_true")
    b.set_defaults(func=cmd_batch)

    return p


def main() -> None:
    parser = build_parser()
    args = parser.parse_args()
    args.func(args)


if __name__ == "__main__":
    main()
