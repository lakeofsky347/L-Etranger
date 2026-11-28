#!/usr/bin/env python3
"""Resumable Tripo CLI + Blender sculptural V2 batch runner for Outstander Route A.

Enforces visually verified Tripo view orientation:
  - Tripo `left.png`  = profile facing LEFT  (<-)
  - Tripo `right.png` = profile facing RIGHT (->)
"""

from __future__ import annotations

import argparse
import json
import shutil
import subprocess
import sys
from pathlib import Path
from typing import Dict, List

import yaml

TOOLS_DIR = Path(__file__).resolve().parent
PROJECT_ROOT = TOOLS_DIR.parent.parent
OUT_ROOT = TOOLS_DIR / "output"
POSTPROCESS = TOOLS_DIR / "blender_postprocess.py"

# Visually verified mapping from Docs/characters/<id>/views/<src> -> Tripo filename
# Guarantees Tripo left.png ALWAYS faces LEFT (<-) and right.png ALWAYS faces RIGHT (->).
TRIPO_CHAR_VIEW_MAP: Dict[str, Dict[str, str]] = {
    "02_Nurse":      {"front": "front.png", "left": "right.png", "right": "left.png", "back": "back.png"},
    "03_Raymond":    {"front": "front.png", "right": "left.png", "back": "back.png"},
    "04_Musa":       {"front": "front.png", "left": "right.png", "right": "left.png", "back": "back.png"},
    "05_Salamano":   {"front": "front.png", "right": "left.png", "back": "back.png"},
    "06_SalamanoDog":{"front": "front.png", "left": "left.png", "right": "right.png", "back": "back.png"},
    "07_RobotWoman": {"front": "front.png", "left": "left.png", "right": "right.png", "back": "back.png"},
    "08_Celeste":    {"front": "front.png", "left": "left.png", "back": "back.png"},
    "09_Caretaker":  {"front": "front.png", "left": "left.png", "back": "back.png"},
    "10_Perez":      {"front": "front.png", "right": "right.png", "back": "back.png"},
    "11_Boss":       {"front": "front.png", "left": "left.png", "right": "right.png", "back": "back.png"},
    "12_Prosecutor": {"front": "front.png", "right": "left.png", "back": "back.png"},
    "13_Judge":      {"front": "front.png", "left": "right.png", "right": "left.png", "back": "back.png"},
    "14_Juror":      {"front": "front.png", "left": "left.png", "right": "right.png", "back": "back.png"},
    "15_Chaplain":   {"front": "front.png", "left": "right.png", "right": "left.png", "back": "back.png"},
}

# Per-character Blender post-process tuning (calibrated for Route A clean canonical slots)
CHAR_PP_OVERRIDES: Dict[str, Dict] = {
    "03_Raymond":    {"slate_luma": 0.62, "accent_sat": 0.58, "shoe_z": 0.0, "skirt_anticlip": False},
    "04_Musa":       {"slate_luma": 0.56, "accent_sat": 0.36, "shoe_z": 0.06, "skirt_anticlip": False},
    "05_Salamano":   {"slate_luma": 0.58, "accent_sat": 0.40, "shoe_z": 0.06, "skirt_anticlip": False},
    "06_SalamanoDog":{"slate_luma": 0.00, "accent_sat": 0.40, "shoe_z": 0.0, "skirt_anticlip": False},
    "07_RobotWoman": {"slate_luma": 0.58, "accent_sat": 0.42, "shoe_z": 0.055, "skirt_anticlip": True},
    "08_Celeste":    {"slate_luma": 0.62, "accent_sat": 0.42, "shoe_z": 0.06, "skirt_anticlip": False},
    "09_Caretaker":  {"slate_luma": 0.60, "accent_sat": 0.42, "shoe_z": 0.06, "skirt_anticlip": False},
    "10_Perez":      {"slate_luma": 0.65, "accent_sat": 0.58, "shoe_z": 0.0, "skirt_anticlip": False},
    "11_Boss":       {"slate_luma": 0.54, "accent_sat": 0.42, "shoe_z": 0.06, "skirt_anticlip": False},
    "12_Prosecutor": {"slate_luma": 0.50, "accent_sat": 0.38, "shoe_z": 0.06, "skirt_anticlip": True},
    "13_Judge":      {"slate_luma": 0.50, "accent_sat": 0.38, "shoe_z": 0.06, "skirt_anticlip": True},
    "14_Juror":      {"slate_luma": 0.62, "accent_sat": 0.58, "shoe_z": 0.06, "skirt_anticlip": False},
    "15_Chaplain":   {"slate_luma": 0.62, "accent_sat": 0.45, "shoe_z": 0.0, "skirt_anticlip": True},
}

TRIPO_PROP_IDS = [
    "01_Revolver",
    "02_CanaryMug",
    "04_MusaKnife",
    "05_RaymondBoater",
    "06_PerezHat",
    "07_RadioBooklet",
    "08_JudgeToque",
]


def _run_tripo_json(cmd: List[str]) -> dict:
    print("  CMD:", " ".join(cmd), flush=True)
    res = subprocess.run(cmd, capture_output=True, text=True)
    if res.returncode != 0:
        raise RuntimeError(f"Tripo command failed ({res.returncode}):\nSTDOUT:\n{res.stdout[-1500:]}\nSTDERR:\n{res.stderr[-1500:]}")
    # Extract trailing JSON object from stdout
    for line in reversed(res.stdout.splitlines()):
        line = line.strip()
        if line.startswith("{") and line.endswith("}"):
            return json.loads(line)
    raise RuntimeError(f"Could not parse JSON from tripo output:\n{res.stdout[-1500:]}")


def _detect_rig_yaw(glb_path: Path) -> float:
    code = f"""
import bpy
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.gltf(filepath={str(glb_path)!r})
for a in [o for o in bpy.context.scene.objects if o.type == 'ARMATURE']:
    foot = next((b for b in a.data.bones if 'foot' in b.name.lower()), None)
    toe = next((b for b in a.data.bones if 'toe' in b.name.lower()), None)
    if foot and toe:
        d = (a.matrix_world @ toe.head_local) - (a.matrix_world @ foot.head_local)
        print(f'TOE_DIR: {{d.x:.4f}} {{d.y:.4f}} {{d.z:.4f}}')
        break
"""
    res = subprocess.run(["blender", "--background", "--python-expr", code], capture_output=True, text=True)
    for line in res.stdout.splitlines():
        if line.startswith("TOE_DIR:"):
            parts = line.split()
            x, y = float(parts[1]), float(parts[2])
            if abs(y) >= abs(x):
                return 0.0 if y < 0 else 180.0
            return -90.0 if x > 0 else 90.0
    return -90.0  # Tripo GLB default faces +X -> -90 brings to -Y (Unity +Z)


def process_character(cid: str, skip_rig: bool = False, install: bool = True) -> None:
    print(f"\n================ CHARACTER: {cid} ================", flush=True)
    cdir = PROJECT_ROOT / "Docs" / "characters" / cid
    spec = yaml.safe_load((cdir / "spec.yaml").read_text(encoding="utf-8"))
    out_dir = OUT_ROOT / cid / "tripo_prod"
    vdir = out_dir / "views"
    vdir.mkdir(parents=True, exist_ok=True)

    # 1. Stage views with strictly verified Tripo naming
    vmap = TRIPO_CHAR_VIEW_MAP[cid]
    staged_paths: List[str] = []
    for tripo_view in ("front", "left", "back", "right"):
        if tripo_view in vmap:
            src = cdir / "views" / vmap[tripo_view]
            dst = vdir / f"{tripo_view}.png"
            shutil.copy2(src, dst)
            staged_paths.append(str(dst))

    # 2. Generate base mesh via Tripo HD v3.1 (resumable)
    gen_meta_path = out_dir / "gen_result.json"
    if gen_meta_path.exists():
        gen_meta = json.loads(gen_meta_path.read_text(encoding="utf-8"))
        print(f"  [RESUME] Generation already complete: {gen_meta['task_id']}")
    else:
        gen_cmd = [
            "tripo", "make", "--yes", "--no-open", "--json", "--quiet",
            "--model", "tripo-v3.1",
            "-p", "texture=true",
            "-p", "pbr=false",
            "-p", "texture_quality=standard",
            "-p", "face_limit=45000",
            "-o", str(out_dir / "gen"),
            "--name", f"{cid.lower()}_gen",
            *staged_paths,
        ]
        gen_meta = _run_tripo_json(gen_cmd)
        gen_meta_path.write_text(json.dumps(gen_meta, indent=2), encoding="utf-8")
        print(f"  [GEN OK] task={gen_meta['task_id']} credits={gen_meta.get('credits_consumed')}")

    mesh_for_blender = Path(gen_meta["model_file"])
    is_dog = spec["rigging_and_skinning"]["rig_type"] != "Humanoid"

    # 3. Rig via Tripo (resumable)
    if not skip_rig:
        rig_meta_path = out_dir / "rig_result.json"
        if rig_meta_path.exists():
            rig_meta = json.loads(rig_meta_path.read_text(encoding="utf-8"))
            print(f"  [RESUME] Rig already complete: {rig_meta['task_id']}")
        else:
            then_arg = "rig:rig_type=quadruped" if is_dog else "rig:spec=unity"
            rig_cmd = [
                "tripo", "make", "--yes", "--no-open", "--json", "--quiet",
                "--then", then_arg,
                "-o", str(out_dir / "rig"),
                "--name", f"{cid.lower()}_rig",
                gen_meta["task_id"],
            ]
            rig_meta = _run_tripo_json(rig_cmd)
            rig_meta_path.write_text(json.dumps(rig_meta, indent=2), encoding="utf-8")
            print(f"  [RIG OK] task={rig_meta['task_id']} credits={rig_meta.get('credits_consumed')}")
        mesh_for_blender = Path(rig_meta["model_file"])

    # 4. Blender Sculptural V2 Post-Process
    bp = spec["blender_postprocess"]
    ov = CHAR_PP_OVERRIDES.get(cid, {"slate_luma": 0.60, "accent_sat": 0.38, "shoe_z": 0.0, "skirt_anticlip": False})
    yaw_fix = -90.0 if is_dog else _detect_rig_yaw(mesh_for_blender)
    clean_fbx = out_dir / Path(bp["unity_fbx"]).name
    qa_png = out_dir / f"{cid}_4view_qa.png"

    bcmd = [
        "blender", "--background", "--python", str(POSTPROCESS), "--",
        "--input", str(mesh_for_blender),
        "--output", str(clean_fbx),
        "--height", str(spec["dimensions"]["height_m"]),
        "--target-tris", str(bp["target_tris"]),
        "--rotate-z-deg", str(yaw_fix),
        "--base-slot", bp["base_material_slot"],
        "--slate-luma-thresh", str(ov["slate_luma"]),
        "--accent-sat-thresh", str(ov["accent_sat"]),
        "--planar-angle-deg", "7.0",
        "--smooth-iters", "2",
        "--qa-render", str(qa_png),
    ]
    for s in bp.get("secondary_material_slots", []):
        bcmd.extend(["--secondary-slot", s])
    for a in bp.get("accent_material_slots", []):
        bcmd.extend(["--accent-slot", a])
    if ov["shoe_z"] > 0:
        bcmd.extend(["--shoe-slate-z", str(ov["shoe_z"])])
    if ov["skirt_anticlip"]:
        bcmd.append("--skirt-anticlip")

    subprocess.run(bcmd, check=True)
    if install:
        dest = PROJECT_ROOT / bp["unity_fbx"]
        dest.parent.mkdir(parents=True, exist_ok=True)
        shutil.copy2(clean_fbx, dest)
        print(f"  [INSTALLED] -> {dest}", flush=True)


def process_prop(pid: str, install: bool = True) -> None:
    print(f"\n================ PROP: {pid} ================", flush=True)
    pdir = PROJECT_ROOT / "Docs" / "props" / pid
    spec = yaml.safe_load((pdir / "spec.yaml").read_text(encoding="utf-8"))
    out_dir = OUT_ROOT / pid / "tripo_prod"
    vdir = out_dir / "views"
    vdir.mkdir(parents=True, exist_ok=True)

    staged: List[str] = []
    for vn in ("front", "left", "back", "right"):
        src = pdir / "views" / f"{vn}.png"
        if src.exists():
            dst = vdir / f"{vn}.png"
            shutil.copy2(src, dst)
            staged.append(str(dst))

    gen_meta_path = out_dir / "gen_result.json"
    if gen_meta_path.exists():
        gen_meta = json.loads(gen_meta_path.read_text(encoding="utf-8"))
        print(f"  [RESUME] Prop already complete: {gen_meta['task_id']}")
    else:
        gen_cmd = [
            "tripo", "make", "--yes", "--no-open", "--json", "--quiet",
            "--model", "tripo-v3.1",
            "-p", "texture=true",
            "-p", "pbr=false",
            "-p", "texture_quality=standard",
            "-p", "face_limit=30000",
            "-o", str(out_dir / "gen"),
            "--name", f"{pid.lower()}_gen",
            *staged,
        ]
        gen_meta = _run_tripo_json(gen_cmd)
        gen_meta_path.write_text(json.dumps(gen_meta, indent=2), encoding="utf-8")
        print(f"  [PROP GEN OK] task={gen_meta['task_id']} credits={gen_meta.get('credits_consumed')}")

    bp = spec["blender_postprocess"]
    clean_fbx = out_dir / Path(bp["unity_fbx"]).name
    qa_png = out_dir / f"{pid}_4view_qa.png"

    bcmd = [
        "blender", "--background", "--python", str(POSTPROCESS), "--",
        "--input", gen_meta["model_file"],
        "--output", str(clean_fbx),
        "--height", str(spec["dimensions"]["height_m"]),
        "--target-tris", str(bp["target_tris"]),
        "--rotate-z-deg", "-90",
        "--base-slot", bp["base_material_slot"],
        "--planar-angle-deg", "5.0",
        "--smooth-iters", "0",
        "--qa-render", str(qa_png),
    ]
    for a in bp.get("accent_material_slots", []):
        bcmd.extend(["--accent-slot", a])

    subprocess.run(bcmd, check=True)
    if install:
        dest = PROJECT_ROOT / bp["unity_fbx"]
        dest.parent.mkdir(parents=True, exist_ok=True)
        shutil.copy2(clean_fbx, dest)
        print(f"  [INSTALLED] -> {dest}", flush=True)


def main() -> None:
    p = argparse.ArgumentParser()
    p.add_argument("--kind", choices=["characters", "props"], required=True)
    p.add_argument("--ids", nargs="+", required=True)
    p.add_argument("--skip-rig", action="store_true")
    p.add_argument("--no-install", action="store_true")
    args = p.parse_args()

    for item_id in args.ids:
        if args.kind == "characters":
            process_character(item_id, skip_rig=args.skip_rig, install=not args.no_install)
        else:
            process_prop(item_id, install=not args.no_install)


if __name__ == "__main__":
    main()
