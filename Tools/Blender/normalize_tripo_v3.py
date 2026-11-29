"""Normalize the 5 QA-approved Tripo Studio GLB hero assets into Unity-ready flat-faceted FBXs
with exact manifest dimensions, bottom-center pivot (Y=0), +Z forward, zero inverted normals,
and 100% frozen canonical Outstander material slots."""

import math
import os
import sys

import bmesh
import bpy
from mathutils import Euler, Matrix, Vector

SCRIPT_DIR = os.path.dirname(os.path.abspath(__file__))
if SCRIPT_DIR not in sys.path:
    sys.path.insert(0, SCRIPT_DIR)

from scene_common import CANONICAL_MATERIALS, get_material, reset_scene

PROJECT_ROOT = os.path.abspath(os.path.join(SCRIPT_DIR, "..", ".."))
TRIPO_RAW_DIR = os.path.join(PROJECT_ROOT, "Tools", "Hunyuan3D", "output", "tripo_v3")
TRIPO_OUT_DIR = os.path.join(PROJECT_ROOT, "Assets", "_Project", "Models", "TripoHero")
os.makedirs(TRIPO_OUT_DIR, exist_ok=True)


def import_and_merge_glb(glb_path):
    reset_scene()
    bpy.ops.import_scene.gltf(filepath=glb_path)
    meshes = [obj for obj in bpy.data.objects if obj.type == "MESH"]
    if not meshes:
        raise RuntimeError(f"No mesh objects imported from {glb_path}")
    bpy.ops.object.select_all(action="DESELECT")
    for obj in meshes:
        obj.select_set(True)
    bpy.context.view_layer.objects.active = meshes[0]
    if len(meshes) > 1:
        bpy.ops.object.join()
    obj = bpy.context.view_layer.objects.active
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    return obj


def orient_long_axis_to_unity_z(obj, want_long_axis_z=True, extra_rot_z_deg=0.0):
    """Align raw Tripo mesh so its principal length lies along Blender Y (= Unity Z)."""
    dims = obj.dimensions
    # Blender axes: X -> Unity -X, Y -> Unity -Z, Z -> Unity +Y (up)
    if want_long_axis_z and dims.x > dims.y * 1.15:
        obj.rotation_euler = Euler((0.0, 0.0, math.radians(90.0)), "XYZ")
        bpy.ops.object.transform_apply(location=False, rotation=True, scale=False)
    if abs(extra_rot_z_deg) > 1e-3:
        obj.rotation_euler = Euler((0.0, 0.0, math.radians(extra_rot_z_deg)), "XYZ")
        bpy.ops.object.transform_apply(location=False, rotation=True, scale=False)


def normalize_bounds_and_pivot(obj, target_w, target_d, target_h, preserve_aspect_xy=False):
    """Scale mesh to exact Unity (W=X, D=Z, H=Y) => Blender (X=W, Y=D, Z=H), pivot bottom-center Z_bl=0."""
    bbox = [obj.matrix_world @ Vector(c) for c in obj.bound_box]
    min_v = Vector((min(v.x for v in bbox), min(v.y for v in bbox), min(v.z for v in bbox)))
    max_v = Vector((max(v.x for v in bbox), max(v.y for v in bbox), max(v.z for v in bbox)))
    cur = max_v - min_v
    sx = target_w / max(cur.x, 1e-5)
    sy = target_d / max(cur.y, 1e-5)
    sz = target_h / max(cur.z, 1e-5)
    if preserve_aspect_xy:
        sxy = min(sx, sy)
        sx = sy = sxy
    # Center X/Y and shift bottom to Z=0 before scaling
    cx = 0.5 * (min_v.x + max_v.x)
    cy = 0.5 * (min_v.y + max_v.y)
    cz = min_v.z
    obj.data.transform(Matrix.Translation((-cx, -cy, -cz)))
    obj.data.transform(Matrix.Diagonal((sx, sy, sz, 1.0)))
    obj.location = (0.0, 0.0, 0.0)
    obj.rotation_euler = (0.0, 0.0, 0.0)
    obj.scale = (1.0, 1.0, 1.0)
    obj.data.update()


def decimate_and_flat_facet(obj, target_tris):
    cur_tris = sum(len(p.vertices) - 2 for p in obj.data.polygons)
    if cur_tris > target_tris:
        mod = obj.modifiers.new(name="TripoDecimate", type="DECIMATE")
        mod.decimate_type = "COLLAPSE"
        mod.ratio = max(0.08, min(1.0, target_tris / float(cur_tris)))
        mod.use_collapse_triangulate = True
        bpy.context.view_layer.objects.active = obj
        bpy.ops.object.modifier_apply(modifier=mod.name)

    bm = bmesh.new()
    bm.from_mesh(obj.data)
    bmesh.ops.triangulate(bm, faces=bm.faces[:])
    bmesh.ops.remove_doubles(bm, verts=bm.verts[:], dist=1e-4)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:])
    # Remove degenerate zero-area faces
    bad = [f for f in bm.faces if f.calc_area() < 1e-7]
    if bad:
        bmesh.ops.delete(bm, geom=bad, context="FACES")
    for f in bm.faces:
        f.smooth = False
    bm.to_mesh(obj.data)
    bm.free()
    obj.data.update()


def assign_canonical_slots_by_region(obj, material_names, classifier_fn):
    obj.data.materials.clear()
    slot_index = {}
    for mname in material_names:
        assert mname in CANONICAL_MATERIALS, f"Non-canonical material {mname}"
        slot_index[mname] = len(obj.data.materials)
        obj.data.materials.append(get_material(mname))

    bbox = [Vector(c) for c in obj.bound_box]
    min_v = Vector((min(v.x for v in bbox), min(v.y for v in bbox), min(v.z for v in bbox)))
    max_v = Vector((max(v.x for v in bbox), max(v.y for v in bbox), max(v.z for v in bbox)))
    span = Vector((max(max_v.x - min_v.x, 1e-5), max(max_v.y - min_v.y, 1e-5), max(max_v.z - min_v.z, 1e-5)))

    for poly in obj.data.polygons:
        c = poly.center
        u = (c.x - min_v.x) / span.x
        v = (c.y - min_v.y) / span.y
        w = (c.z - min_v.z) / span.z  # normalized height 0..1
        n = poly.normal
        mat_name = classifier_fn(u, v, w, n, c)
        poly.material_index = slot_index[mat_name]
        poly.use_smooth = False


def export_hero_fbx(obj, out_name):
    out_path = os.path.join(TRIPO_OUT_DIR, out_name)
    obj.name = os.path.splitext(out_name)[0]
    bpy.ops.object.select_all(action="DESELECT")
    obj.select_set(True)
    bpy.context.view_layer.objects.active = obj
    bpy.ops.export_scene.fbx(
        filepath=out_path,
        use_selection=True,
        global_scale=1.0,
        apply_unit_scale=True,
        apply_scale_options="FBX_SCALE_ALL",
        axis_forward="-Z",
        axis_up="Y",
        use_mesh_modifiers=True,
        mesh_smooth_type="FACE",
        bake_space_transform=True,
        embed_textures=False,
    )
    return out_path


def build_all():
    specs = [
        {
            "raw": "steamer30k_meshopt.glb",
            "out": "Algiers_CargoSteamer_Tripo.fbx",
            "dims": (6.20, 24.00, 8.80),
            "tris": 7800,
            "long_z": True,
            "mats": ["Mat_TerracottaDark", "Mat_WroughtIron", "Mat_WarmPlaster", "Mat_WarmOchre", "Mat_MahoganyWood", "Mat_BrassGold"],
            "classify": lambda u, v, w, n, c: (
                "Mat_TerracottaDark" if w < 0.17 else
                "Mat_WroughtIron" if w < 0.36 else
                "Mat_MahoganyWood" if (w < 0.44 and abs(n.z) > 0.6) else
                "Mat_WarmOchre" if (w > 0.62 and 0.36 < v < 0.64 and abs(u - 0.5) < 0.24) else
                "Mat_WroughtIron" if (w > 0.65 and (v <= 0.36 or v >= 0.64)) else
                "Mat_WarmPlaster"
            ),
        },
        {
            "raw": "tram30k_meshopt.glb",
            "out": "Algiers_BelcourtTram_Tripo.fbx",
            "dims": (2.25, 6.80, 3.850),
            "tris": 7500,
            "long_z": True,
            "mats": ["Accent_TramRed", "Accent_TramGold", "Mat_CreamStone", "Mat_WroughtIron", "Mat_BrassGold", "Accent_WindowGlow"],
            "classify": lambda u, v, w, n, c: (
                "Mat_WroughtIron" if (w < 0.19 or w > 0.78) else
                "Accent_TramGold" if (0.43 < w < 0.48) else
                "Accent_TramRed" if w < 0.44 else
                "Accent_WindowGlow" if (0.50 < w < 0.68 and abs(u - 0.5) < 0.40 and (v < 0.05 or v > 0.95)) else
                "Mat_CreamStone" if w < 0.74 else
                "Mat_BrassGold"
            ),
        },
        {
            "raw": "crane_meshopt.glb",
            "out": "Algiers_HarborCrane_Tripo.fbx",
            "dims": (4.40, 7.20, 10.60),
            "tris": 6800,
            "long_z": True,
            "mats": ["Mat_WroughtIron", "Mat_TerracottaDark", "Mat_BrassGold", "Mat_CreamStone"],
            "classify": lambda u, v, w, n, c: (
                "Mat_CreamStone" if w < 0.05 else
                "Mat_TerracottaDark" if (0.36 < w < 0.56) else
                "Mat_BrassGold" if (w > 0.62 and (v < 0.25 or v > 0.75)) else
                "Mat_WroughtIron"
            ),
        },
        {
            "raw": "bus_meshopt.glb",
            "out": "Algiers_ColonialBus_Tripo.fbx",
            "dims": (2.45, 8.20, 3.15),
            "tris": 7500,
            "long_z": True,
            "mats": ["Mat_WarmOchre", "Mat_CreamStone", "Mat_WroughtIron", "Mat_BrassGold", "Mat_DeepOcean", "Accent_WindowGlow"],
            "classify": lambda u, v, w, n, c: (
                "Mat_WroughtIron" if (w < 0.24 or w > 0.87) else
                "Accent_WindowGlow" if (0.28 < w < 0.46 and (v < 0.05 or v > 0.95) and abs(u - 0.5) > 0.22) else
                "Mat_BrassGold" if (0.22 < w < 0.50 and (v < 0.06 or v > 0.94) and abs(u - 0.5) <= 0.22) else
                "Mat_WarmOchre" if w < 0.53 else
                "Mat_DeepOcean" if (0.55 < w < 0.76 and abs(u - 0.5) > 0.43 and abs(n.x) > 0.75) else
                "Mat_CreamStone"
            ),
        },
        {
            "raw": "chair_meshopt.glb",
            "out": "Vigil_RushChair_Tripo.fbx",
            "dims": (0.48, 0.48, 0.94),
            "tris": 4200,
            "long_z": False,
            "mats": ["Mat_MahoganyWood", "Mat_WarmOchre", "Mat_AmberCoffin"],
            "classify": lambda u, v, w, n, c: (
                "Mat_WarmOchre" if (0.42 < w < 0.53 and 0.14 < u < 0.86 and 0.14 < v < 0.86) else
                "Mat_AmberCoffin" if (w > 0.62 and abs(n.y) > 0.55) else
                "Mat_MahoganyWood"
            ),
        },
    ]

    for sp in specs:
        raw_path = os.path.join(TRIPO_RAW_DIR, sp["raw"])
        obj = import_and_merge_glb(raw_path)
        orient_long_axis_to_unity_z(obj, want_long_axis_z=sp["long_z"])
        normalize_bounds_and_pivot(obj, *sp["dims"])
        decimate_and_flat_facet(obj, sp["tris"])
        assign_canonical_slots_by_region(obj, sp["mats"], sp["classify"])
        out_path = export_hero_fbx(obj, sp["out"])
        tris = len(obj.data.polygons)
        dims = tuple(round(x, 3) for x in obj.dimensions)
        fsize = os.path.getsize(out_path)
        print(f"[OK] {sp['out']:32s} | size={fsize:7d}B | tris={tris:5d} | dims_bl(X,Y,Z)={dims} | mats={[m.name for m in obj.data.materials]}")


if __name__ == "__main__":
    build_all()
