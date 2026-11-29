"""Master Blender Python high-precision scene-asset builder & FBX verifier for Outstander V4.

Run with:
  /opt/homebrew/bin/blender --background --python Outstander/Tools/Blender/build_scenes.py
"""

import os
import sys
import bpy
import bmesh
from mathutils import Vector

SCRIPT_DIR = os.path.dirname(os.path.abspath(__file__))
if SCRIPT_DIR not in sys.path:
    sys.path.insert(0, SCRIPT_DIR)

from scene_common import CANONICAL_MATERIALS, reset_scene, b2u
from scene_vigil import build_all_vigil
from scene_algiers import build_all_algiers
from scene_courtroom import build_all_courtroom
from scene_beach_prison_fp import build_all_beach_prison_fp

EXPECTED_FILES = [
    # Vigil (6: 5 upgraded + 1 NEW)
    "Vigil_CoffinAssembly.fbx",
    "Vigil_GeodesicLamp.fbx",
    "Vigil_LouveredShutterDoor.fbx",
    "Vigil_WoodenChair.fbx",
    "Vigil_SideTableCoffee.fbx",
    "Vigil_VaultedBackWall.fbx",
    # Algiers (18: 8 existing + 10 NEW Belcourt Landmarks & Details)
    "Algiers_FacadeArcadeUnit.fbx",
    "Algiers_OverhangingBalcony.fbx",
    "Algiers_Streetcar.fbx",
    "Algiers_PalmTree.fbx",
    "Algiers_BistroSet.fbx",
    "Algiers_Sailboat.fbx",
    "Algiers_StreetLamp.fbx",
    "Algiers_CatenaryArch.fbx",
    "Algiers_ExteriorStaircase.fbx",
    "Algiers_TramBusStop.fbx",
    "Algiers_NewsstandKiosk.fbx",
    "Algiers_CinemaFacade.fbx",
    "Algiers_BathingJettyRaft.fbx",
    "Algiers_BathingRaft.fbx",
    "Algiers_HarborCranePier.fbx",
    "Algiers_AlleyArchBridge.fbx",
    "Algiers_CornerFountain.fbx",
    "Algiers_GrocerStall.fbx",
    # Courtroom (8: 7 upgraded + 1 NEW)
    "Court_CofferedCeilingTile.fbx",
    "Court_CeilingFan.fbx",
    "Court_JudgeBench.fbx",
    "Court_ProsecutorLectern.fbx",
    "Court_GalleryBench.fbx",
    "Court_DefendantDock.fbx",
    "Court_TallWindowUnit.fbx",
    "Court_PilasterWallBay.fbx",
    # Beach & Prison (5: 4 upgraded + 1 NEW)
    "Beach_CoastalCliff.fbx",
    "Beach_OceanWaves.fbx",
    "Prison_BarredWindow.fbx",
    "Prison_IronCot.fbx",
    "Prison_StoneDoorAndLantern.fbx",
    # First-Person Hands & Props (4)
    "FP_LeftHand.fbx",
    "FP_RightHand.fbx",
    "FP_Revolver.fbx",
    "FP_Cigarette.fbx",
]


def verify_reimported_fbx(fbx_path: str):
    """Re-import an exported FBX into a fresh Blender scene and check geometry, normals,
    canonical material slots, and Unity-space bounding box.
    """
    reset_scene()
    bpy.ops.import_scene.fbx(filepath=fbx_path)

    mesh_objs = [o for o in bpy.context.scene.objects if o.type == 'MESH']
    arm_objs = [o for o in bpy.context.scene.objects if o.type == 'ARMATURE']
    if not mesh_objs:
        return None, [f"REIMPORT FAILED (no mesh objects): {os.path.basename(fbx_path)}"]

    bone_count = sum(len(a.data.bones) for a in arm_objs)

    errors = []
    total_verts = 0
    total_tris = 0
    zero_area_faces = 0
    inverted_components = 0
    mats = []
    u_xs, u_ys, u_zs = [], [], []

    for obj in mesh_objs:
        me = obj.data
        mw = obj.matrix_world
        total_verts += len(me.vertices)
        total_tris += sum(max(1, len(p.vertices) - 2) for p in me.polygons)

        for m in me.materials:
            if m is None:
                errors.append(f"NULL MATERIAL SLOT in {os.path.basename(fbx_path)}")
                continue
            mname = m.name
            if mname not in mats:
                mats.append(mname)
            if mname not in CANONICAL_MATERIALS:
                errors.append(f"NON-CANONICAL REIMPORT MATERIAL in {os.path.basename(fbx_path)}: {mname}")

        # Inspect world-transformed coordinates & face normals using bmesh
        bm = bmesh.new()
        bm.from_mesh(me)
        bmesh.ops.transform(bm, matrix=mw, verts=bm.verts)
        bm.verts.ensure_lookup_table()
        bm.faces.ensure_lookup_table()

        for v in bm.verts:
            # Blender FBX import with axis_forward='-Z', axis_up='Y' restores Blender space:
            # u2b was (-ux, -uz, uy), so b2u gives exact Unity (ux, uy, uz)
            u = b2u(v.co.x, v.co.y, v.co.z)
            u_xs.append(u.x)
            u_ys.append(u.y)
            u_zs.append(u.z)

        # Check closed connected shells for inverted signed volume (negative signed volume => inverted normals)
        visited = set()
        for f in bm.faces:
            if f.calc_area() < 1e-10:
                zero_area_faces += 1
            if f in visited:
                continue
            # Flood-fill connected component
            stack = [f]
            comp = []
            visited.add(f)
            while stack:
                cur = stack.pop()
                comp.append(cur)
                for e in cur.edges:
                    for lf in e.link_faces:
                        if lf not in visited:
                            visited.add(lf)
                            stack.append(lf)
            # Check if closed manifold shell (every edge has exactly 2 linked faces)
            is_closed = all(len(e.link_faces) == 2 for cf in comp for e in cf.edges)
            if is_closed and len(comp) >= 4:
                # Compute signed volume (sum of v0 . (v1 x v2) / 6 over triangulated faces)
                vol = 0.0
                for cf in comp:
                    vs = [v.co for v in cf.verts]
                    v0 = vs[0]
                    for k in range(1, len(vs) - 1):
                        vol += v0.dot(vs[k].cross(vs[k + 1])) / 6.0
                if vol < -1e-7:
                    inverted_components += 1
        bm.free()

    if inverted_components > 0:
        errors.append(f"INVERTED NORMALS ({inverted_components} closed shell(s)) in {os.path.basename(fbx_path)}")

    umin = (round(min(u_xs), 3), round(min(u_ys), 3), round(min(u_zs), 3))
    umax = (round(max(u_xs), 3), round(max(u_ys), 3), round(max(u_zs), 3))
    usize = (round(umax[0] - umin[0], 3), round(umax[1] - umin[1], 3), round(umax[2] - umin[2], 3))

    info = {
        "file": os.path.basename(fbx_path),
        "verts": total_verts,
        "tris": total_tris,
        "bones": bone_count,
        "materials": mats,
        "unity_min": umin,
        "unity_max": umax,
        "unity_size": usize,
        "zero_area": zero_area_faces,
        "inverted": inverted_components,
    }
    return info, errors


def main():
    project_root = os.path.abspath(os.path.join(SCRIPT_DIR, "..", ".."))
    out_dir = os.path.join(project_root, "Assets", "_Project", "Models", "Scenes")
    os.makedirs(out_dir, exist_ok=True)

    print(f"=== Outstander V4 High-Precision Blender Scene Builder -> {out_dir} ===")
    results = []
    results.extend(build_all_vigil(out_dir))
    results.extend(build_all_algiers(out_dir))
    results.extend(build_all_courtroom(out_dir))
    results.extend(build_all_beach_prison_fp(out_dir))

    print(f"\n=== EXPORT & RE-IMPORT VERIFICATION SUMMARY ({len(EXPECTED_FILES)} FBX ASSETS) ===")
    by_name = {}
    errors = []
    total_tris_all = 0
    for r in results:
        fname = r["file"] if isinstance(r, dict) else str(r)
        fbx_path = os.path.join(out_dir, fname)
        fbytes = os.path.getsize(fbx_path) if os.path.isfile(fbx_path) else 0
        if fbytes <= 0:
            errors.append(f"MISSING/EMPTY: {fname}")
            continue

        re_info, re_errs = verify_reimported_fbx(fbx_path)
        errors.extend(re_errs)
        if re_info is None:
            continue

        by_name[fname] = re_info
        if re_info["verts"] <= 0 or re_info["tris"] <= 0:
            errors.append(f"EMPTY GEOMETRY: {fname}")
            continue
        for m in re_info["materials"]:
            if m not in CANONICAL_MATERIALS:
                errors.append(f"NON-CANONICAL MATERIAL in {fname}: {m}")

        total_tris_all += re_info["tris"]
        inv_flag = f"INV={re_info['inverted']} Z={re_info['zero_area']} B={re_info['bones']}"
        print(
            f"  {fname:32s} | {fbytes:7d} B | "
            f"V={re_info['verts']:5d} T={re_info['tris']:5d} | {inv_flag} | "
            f"size(U)={re_info['unity_size']} min={re_info['unity_min']} max={re_info['unity_max']} | "
            f"mats={re_info['materials']}"
        )

    for exp in EXPECTED_FILES:
        if exp not in by_name:
            errors.append(f"NOT BUILT: {exp}")

    print(f"\nTotal exported: {len(results)}/{len(EXPECTED_FILES)} FBX files | Total Triangles: {total_tris_all:,}")
    if errors:
        print("ERRORS FOUND:")
        for e in errors:
            print("  ERROR:", e)
        sys.exit(1)

    print(f"ALL {len(EXPECTED_FILES)} HIGH-PRECISION V4 SCENE & FP FBX ASSETS VERIFIED CLEANLY (0 INVERTED NORMALS)!")


if __name__ == "__main__":
    main()
