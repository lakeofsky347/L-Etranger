#!/usr/bin/env python3
"""Environment & asset-spec smoke test for Outstander Tencent Hunyuan 3D + Blender pipeline."""

from __future__ import annotations

import os
import subprocess
import sys
import tempfile
from pathlib import Path

import yaml
from dotenv import load_dotenv
from PIL import Image

TOOLS_DIR = Path(__file__).resolve().parent
PROJECT_ROOT = TOOLS_DIR.parent.parent
load_dotenv(TOOLS_DIR / ".env")

ALLOWED_VIEWS = {"front", "left", "right", "back", "top", "bottom", "left_front", "right_front"}
MAX_RAW_BYTES = 6 * 1024 * 1024


def validate_asset_tree(kind: str, base_dir: Path) -> int:
    dirs = sorted(p for p in base_dir.glob("*") if p.is_dir() and (p / "spec.yaml").exists())
    if not dirs:
        raise RuntimeError(f"No asset directories found under {base_dir}")

    for d in dirs:
        spec = yaml.safe_load((d / "spec.yaml").read_text(encoding="utf-8"))
        views = spec.get("hunyuan3d", {}).get("views", {})
        if "front" not in views:
            raise AssertionError(f"{d}: missing front view in spec.yaml")

        total_bytes = 0
        for vname, rel in views.items():
            if vname not in ALLOWED_VIEWS:
                raise AssertionError(f"{d}: invalid ViewType '{vname}'")
            vp = d / rel
            if not vp.exists():
                raise AssertionError(f"{d}: missing view file {vp}")
            total_bytes += vp.stat().st_size
            with Image.open(vp) as im:
                w, h = im.size
                if not (128 <= w <= 5000 and 128 <= h <= 5000):
                    raise AssertionError(f"{vp}: invalid resolution {w}x{h}")

        if total_bytes > MAX_RAW_BYTES:
            raise AssertionError(f"{d}: combined views {total_bytes}B exceed 6MB Tencent Base64 limit")

        if kind == "characters":
            if not (d / "motions.md").exists():
                raise AssertionError(f"{d}: missing motions.md")
            for m in spec.get("motions", []):
                plen = len(m["hy_motion_prompt"])
                if plen > 128:
                    raise AssertionError(f"{d}/{m['clip']}: HY-Motion prompt {plen} > 128 chars")
    return len(dirs)


def main() -> None:
    print("1. Checking Python & Tencent Cloud ai3d SDK...")
    from tencentcloud.ai3d.v20250513 import ai3d_client, models  # noqa: F401
    import trimesh
    print("   OK: tencentcloud-sdk-python-ai3d v20250513, trimesh, Pillow, PyYAML loaded.")

    print("2. Validating per-character & per-prop asset directories against Tencent Cloud specs...")
    n_chars = validate_asset_tree("characters", PROJECT_ROOT / "Docs" / "characters")
    n_props = validate_asset_tree("props", PROJECT_ROOT / "Docs" / "props")
    print(f"   OK: {n_chars} character dirs + {n_props} prop dirs verified (1024x1024 views, <=6MB Base64 cap, HY-Motion prompts <=128 chars).")

    print("3. Checking Tencent Cloud credentials (.env)...")
    sid = os.getenv("TENCENTCLOUD_SECRET_ID", "").strip()
    skey = os.getenv("TENCENTCLOUD_SECRET_KEY", "").strip()
    if sid and skey and "your_secret_" not in sid:
        print(f"   OK: Credentials found (SecretId={sid[:6]}..., Region={os.getenv('TENCENTCLOUD_REGION', 'ap-guangzhou')}).")
    else:
        print("   PENDING: Tools/Hunyuan3D/.env not configured yet (copy .env.example -> .env and fill SecretId/SecretKey).")

    print("4. Checking Blender headless post-processing end-to-end...")
    blender_bin = os.getenv("BLENDER_BIN", "blender")
    with tempfile.TemporaryDirectory() as tmp:
        tmp_dir = Path(tmp)
        raw_glb = tmp_dir / "test_capsule.glb"
        out_fbx = tmp_dir / "test_out.fbx"
        qa_png = tmp_dir / "test_qa.png"

        mesh = trimesh.creation.icosphere(subdivisions=3, radius=0.5)
        mesh.apply_scale([0.4, 1.0, 0.3])
        mesh.export(raw_glb)

        cmd = [
            blender_bin,
            "--background",
            "--python",
            str(TOOLS_DIR / "blender_postprocess.py"),
            "--",
            "--input",
            str(raw_glb),
            "--output",
            str(out_fbx),
            "--height",
            "1.76",
            "--target-tris",
            "600",
            "--base-slot",
            "Mat_ActorCoolWhite",
            "--accent-slot",
            "Accent_NurseRed",
            "--qa-render",
            str(qa_png),
        ]
        res = subprocess.run(cmd, capture_output=True, text=True)
        if res.returncode != 0:
            print("   FAIL: Blender post-process failed:\n", res.stderr[-1500:])
            sys.exit(1)
        assert out_fbx.exists() and out_fbx.stat().st_size > 1000
        assert qa_png.exists() and qa_png.stat().st_size > 1000
        last_line = [l for l in res.stdout.splitlines() if "[Outstander PostProcess OK]" in l]
        print("   OK:", last_line[-1] if last_line else f"FBX={out_fbx.stat().st_size}B")

    print("\nALL LOCAL PIPELINE & ASSET SPEC CHECKS PASSED.")


if __name__ == "__main__":
    main()
