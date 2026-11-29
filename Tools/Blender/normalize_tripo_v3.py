"""Normalize the sculptural Tripo Studio GLB rush chair (Vigil_RushChair_Tripo.fbx)
into a smooth-shaded Unity-ready FBX with exact manifest dimensions (0.48m x 0.48m x 0.94m,
seat top Y=0.450m), bottom-center pivot (Y=0), clean Smart UV projection, zero inverted
normals, and 100% frozen canonical Outstander material slots (clean geometric seat-cushion
vs unified mahogany timber-frame separation — zero jagged stair-step color seams!).

NOTE: The 4 hard-surface hero vehicles (Steamer, Belcourt Tram, Harbor Crane, Colonial Bus)
are generated directly by Tools/Blender/hero_vehicles_v4.py and are NOT touched here.
"""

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


def orient_long_axis_to_unity_z(obj, want_long_axis_z=False, extra_rot_z_deg=0.0):
    """Align raw Tripo mesh so its principal length lies along Blender Y (= Unity Z) if requested."""
    dims = obj.dimensions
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
    cx = 0.5 * (min_v.x + max_v.x)
    cy = 0.5 * (min_v.y + max_v.y)
    cz = min_v.z
    obj.data.transform(Matrix.Translation((-cx, -cy, -cz)))
    obj.data.transform(Matrix.Diagonal((sx, sy, sz, 1.0)))
    obj.location = (0.0, 0.0, 0.0)
    obj.rotation_euler = (0.0, 0.0, 0.0)
    obj.scale = (1.0, 1.0, 1.0)
    obj.data.update()


def clean_smooth_organic_mesh(obj, target_tris, target_dims):
    """Decimate cleanly if needed, apply gentle surface smoothing, enforce outward normals & smooth shading."""
    cur_tris = sum(len(p.vertices) - 2 for p in obj.data.polygons)
    if cur_tris > target_tris:
        mod = obj.modifiers.new(name="TripoDecimate", type="DECIMATE")
        mod.decimate_type = "COLLAPSE"
        mod.ratio = max(0.08, min(1.0, target_tris / float(cur_tris)))
        mod.use_collapse_triangulate = True
        bpy.context.view_layer.objects.active = obj
        bpy.ops.object.modifier_apply(modifier=mod.name)

    # Gentle organic smoothing (removes micro-crinkle without shrinking turned legs or seat top)
    sm = obj.modifiers.new(name="GentleSmooth", type="SMOOTH")
    sm.factor = 0.25
    sm.iterations = 2
    bpy.context.view_layer.objects.active = obj
    bpy.ops.object.modifier_apply(modifier=sm.name)

    # Re-normalize exact bounds after smoothing
    normalize_bounds_and_pivot(obj, *target_dims)

    bm = bmesh.new()
    bm.from_mesh(obj.data)
    bmesh.ops.triangulate(bm, faces=bm.faces[:])
    bmesh.ops.remove_doubles(bm, verts=bm.verts[:], dist=1e-4)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:])
    # Remove degenerate zero-area faces
    bad = [f for f in bm.faces if f.calc_area() < 1e-7]
    if bad:
        bmesh.ops.delete(bm, geom=bad, context="FACES")

    # Verify outward orientation by signed volume
    vol = 0.0
    for f in bm.faces:
        if len(f.verts) >= 3:
            v0 = f.verts[0].co
            for i in range(1, len(f.verts) - 1):
                vol += v0.dot(f.verts[i].co.cross(f.verts[i + 1].co)) / 6.0
    if vol < 0.0:
        bmesh.ops.reverse_faces(bm, faces=bm.faces[:])

    for f in bm.faces:
        f.smooth = True
    bm.to_mesh(obj.data)
    bm.free()
    obj.data.update()


def generate_smart_uvs(obj):
    """Run Smart UV Project so painterly wood/rush micro-textures wrap cleanly with zero distortion."""
    bpy.ops.object.select_all(action="DESELECT")
    obj.select_set(True)
    bpy.context.view_layer.objects.active = obj
    bpy.ops.object.mode_set(mode="EDIT")
    bpy.ops.mesh.select_all(action="SELECT")
    bpy.ops.uv.smart_project(angle_limit=math.radians(66.0), island_margin=0.02)
    bpy.ops.object.mode_set(mode="OBJECT")
    obj.data.update()


def assign_rush_chair_materials(obj):
    """Clean geometric separation:
    - Mat_WarmOchre strictly on the flat woven top cushion inner square (0.44 < w < 0.50 & abs(n.z) > 0.45)
    - Unified Mat_MahoganyWood across the entire turned frame, legs, rails, and backrest.
    """
    material_names = ["Mat_MahoganyWood", "Mat_WarmOchre"]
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

    # Build initial cushion mask on inner woven rush top square + 2-pass morphological smoothing
    # so the cushion perimeter is clean and free of jagged isolated spike triangles!
    bm = bmesh.new()
    bm.from_mesh(obj.data)
    bm.faces.ensure_lookup_table()

    flags = {}
    for f in bm.faces:
        c = f.calc_center_median()
        u = (c.x - min_v.x) / span.x
        v = (c.y - min_v.y) / span.y
        w = (c.z - min_v.z) / span.z
        n = f.normal
        # Clean inner square of woven rush cushion (backrest occupies u < 0.24)
        flags[f.index] = (
            0.44 < w < 0.50
            and abs(n.z) > 0.45
            and 0.28 < u < 0.87
            and 0.15 < v < 0.85
        )

    # 2 passes of majority-vote edge-neighbor smoothing strictly inside the seat height band
    for _ in range(2):
        new_flags = dict(flags)
        for f in bm.faces:
            c = f.calc_center_median()
            w = (c.z - min_v.z) / span.z
            if not (0.435 < w < 0.505 and abs(f.normal.z) > 0.40):
                new_flags[f.index] = False
                continue
            nbrs = [nf for e in f.edges for nf in e.link_faces if nf != f]
            if nbrs:
                on_cnt = sum(1 for nf in nbrs if flags[nf.index])
                if on_cnt > len(nbrs) / 2.0:
                    new_flags[f.index] = True
                elif on_cnt < len(nbrs) / 2.0:
                    new_flags[f.index] = False
        flags = new_flags

    bm.free()

    cushion_zs = []
    for poly in obj.data.polygons:
        is_rush_cushion = flags.get(poly.index, False)
        mat_name = "Mat_WarmOchre" if is_rush_cushion else "Mat_MahoganyWood"
        poly.material_index = slot_index[mat_name]
        poly.use_smooth = True
        if is_rush_cushion and poly.normal.z > 0.45:
            cushion_zs.append(poly.center.z)

    if cushion_zs:
        cushion_zs.sort()
        seat_y = cushion_zs[len(cushion_zs) // 2]
        print(f"  [Chair Seat Check] rush_top_polys={len(cushion_zs)} | median seat top Y = {seat_y:.4f}m (target 0.450m)")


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


def build_rush_chair():
    raw_path = os.path.join(TRIPO_RAW_DIR, "chair_meshopt.glb")
    out_name = "Vigil_RushChair_Tripo.fbx"
    dims = (0.48, 0.48, 0.94)

    obj = import_and_merge_glb(raw_path)
    orient_long_axis_to_unity_z(obj, want_long_axis_z=False)
    normalize_bounds_and_pivot(obj, *dims)
    clean_smooth_organic_mesh(obj, target_tris=4600, target_dims=dims)
    generate_smart_uvs(obj)
    assign_rush_chair_materials(obj)
    out_path = export_hero_fbx(obj, out_name)

    tris = len(obj.data.polygons)
    out_dims = tuple(round(x, 3) for x in obj.dimensions)
    fsize = os.path.getsize(out_path)
    uvs = len(obj.data.uv_layers)
    smooth_cnt = sum(1 for p in obj.data.polygons if p.use_smooth)
    print(
        f"[OK] {out_name:32s} | size={fsize:7d}B | tris={tris:5d} | "
        f"dims_bl(X,Y,Z)={out_dims} | uvs={uvs} | smooth={smooth_cnt}/{tris} | "
        f"mats={[m.name for m in obj.data.materials]}"
    )


if __name__ == "__main__":
    build_rush_chair()
