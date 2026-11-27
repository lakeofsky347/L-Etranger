"""Master Blender Python scene-asset builder for Outstander V3.

Run with:
  /opt/homebrew/bin/blender --background --python Outstander/Tools/Blender/build_scenes.py
"""

import os
import sys
import json

SCRIPT_DIR = os.path.dirname(os.path.abspath(__file__))
if SCRIPT_DIR not in sys.path:
    sys.path.insert(0, SCRIPT_DIR)

from scene_common import CANONICAL_MATERIALS
from scene_vigil import build_all_vigil
from scene_algiers import build_all_algiers
from scene_courtroom import build_all_courtroom
from scene_beach_prison_fp import build_all_beach_prison_fp

EXPECTED_FILES = [
    # Vigil (5)
    "Vigil_CoffinAssembly.fbx",
    "Vigil_GeodesicLamp.fbx",
    "Vigil_LouveredShutterDoor.fbx",
    "Vigil_WoodenChair.fbx",
    "Vigil_SideTableCoffee.fbx",
    # Algiers (6)
    "Algiers_FacadeArcadeUnit.fbx",
    "Algiers_OverhangingBalcony.fbx",
    "Algiers_Streetcar.fbx",
    "Algiers_PalmTree.fbx",
    "Algiers_BistroSet.fbx",
    "Algiers_Sailboat.fbx",
    # Courtroom (7)
    "Court_CofferedCeilingTile.fbx",
    "Court_CeilingFan.fbx",
    "Court_JudgeBench.fbx",
    "Court_ProsecutorLectern.fbx",
    "Court_GalleryBench.fbx",
    "Court_DefendantDock.fbx",
    "Court_TallWindowUnit.fbx",
    # Beach & Prison (4)
    "Beach_CoastalCliff.fbx",
    "Beach_OceanWaves.fbx",
    "Prison_BarredWindow.fbx",
    "Prison_IronCot.fbx",
    # First-Person Hands & Props (4)
    "FP_LeftHand.fbx",
    "FP_RightHand.fbx",
    "FP_Revolver.fbx",
    "FP_Cigarette.fbx",
]


def main():
    project_root = os.path.abspath(os.path.join(SCRIPT_DIR, "..", ".."))
    out_dir = os.path.join(project_root, "Assets", "_Project", "Models", "Scenes")
    os.makedirs(out_dir, exist_ok=True)

    print(f"=== Outstander V3 Blender Scene Builder -> {out_dir} ===")
    results = []
    results.extend(build_all_vigil(out_dir))
    results.extend(build_all_algiers(out_dir))
    results.extend(build_all_courtroom(out_dir))
    results.extend(build_all_beach_prison_fp(out_dir))

    print("\n=== EXPORT VERIFICATION SUMMARY ===")
    by_name = {}
    errors = []
    for r in results:
        by_name[r["file"]] = r
        fbx_path = os.path.join(out_dir, r["file"])
        if not os.path.isfile(fbx_path) or r["bytes"] <= 0:
            errors.append(f"MISSING/EMPTY: {r['file']}")
        if r["verts"] <= 0 or r["tris"] <= 0:
            errors.append(f"EMPTY GEOMETRY: {r['file']}")
        for m in r["materials"]:
            if m not in CANONICAL_MATERIALS:
                errors.append(f"NON-CANONICAL MATERIAL in {r['file']}: {m}")
        print(
            f"  {r['file']:32s} | {r['bytes']:7d} B | "
            f"V={r['verts']:5d} T={r['tris']:5d} | "
            f"size(U)={r['unity_size']} min={r['unity_min']} max={r['unity_max']} | "
            f"mats={r['materials']}"
        )

    for exp in EXPECTED_FILES:
        if exp not in by_name:
            errors.append(f"NOT BUILT: {exp}")

    print(f"\nTotal exported: {len(results)}/{len(EXPECTED_FILES)} FBX files.")
    if errors:
        print("ERRORS FOUND:")
        for e in errors:
            print("  ERROR:", e)
        sys.exit(1)

    print("ALL 26 SCENE & FP FBX ASSETS VERIFIED CLEANLY!")


if __name__ == "__main__":
    main()
