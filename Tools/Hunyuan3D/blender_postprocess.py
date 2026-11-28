#!/usr/bin/env python3
"""Headless Blender sculptural post-processor for Outstander Route A (Fauvist Austere Plaster Theater).

Upgraded V2 Sculptural Refinement Pipeline:
  1. Imports raw or rigged GLB/FBX/OBJ (preserving Armature + skin weights).
  2. Uniform REST-pose normalization (exact canonical height in meters, feet at Z=0, zero head squashing!).
  3. Perceptual albedo-to-canonical-material-slot classification (`Mat_ActorCoolWhite`, `Mat_ActorCoolSlate`, `Accent_*`),
     stripping all AI textures completely.
  4. Architectural Plaster Faceting (eliminates noisy crumpled triangles):
       - Light interior Laplacian smoothing to iron out organic AI surface noise on cloth/plaster.
       - Planar Decimate (angle_limit ~7.5 deg, delimit={'MATERIAL'}) + Collapse Decimate to target tri budget.
       - Forces 100% Flat Shading (zero smooth-normal mush).
  5. Crisp Geometric Seam Sharpening (post-decimation `bmesh.ops.bisect_plane`):
       - Marie (`Accent_MarieOrange` + `Accent_MarieCrimson`): 10 ruler-straight horizontal dress stripe rings.
       - Nurse (`Accent_NurseRed`): crisp horizontal upper/lower bandage borders preserving full ~5.2-5.8cm height.
       - Optional clean slate shoe line (`--shoe-slate-z`) for crisp shoe/ankle separation.
  6. Optional skirt/robe front-knee weight smoothing (`--skirt-anticlip`) for seated Humanoid poses.
  7. Exports Unity 6 URP-ready FBX + renders crisp 4-view studio QA strip (Front / 3/4 / Left / Back).
"""

from __future__ import annotations

import argparse
import colorsys
import math
import sys
import tempfile
from pathlib import Path
from typing import Dict, List, Optional, Tuple

import bmesh
import bpy
from mathutils import Vector

SLOT_SRGB: Dict[str, Tuple[float, float, float]] = {
    "Mat_ActorCoolWhite": (0.863, 0.894, 0.933),
    "Mat_ActorCoolSlate": (0.553, 0.620, 0.722),
    "Mat_Gunmetal": (0.169, 0.208, 0.282),
    "Mat_RevolverGrip": (0.420, 0.220, 0.094),
    "Mat_AmberCoffin": (0.922, 0.541, 0.110),
    "Mat_BrassGold": (0.918, 0.722, 0.196),
    "Mat_MahoganyWood": (0.651, 0.329, 0.098),
    "Mat_WarmPlaster": (0.973, 0.847, 0.580),
    "Mat_CreamStone": (0.984, 0.957, 0.894),
    "Mat_CobaltShutter": (0.082, 0.302, 0.878),
    "Mat_WroughtIron": (0.118, 0.125, 0.157),
    "Accent_NurseRed": (0.902, 0.000, 0.071),
    "Accent_ProsecutorScarlet": (0.620, 0.043, 0.059),
    "Accent_MarieOrange": (0.961, 0.478, 0.102),
    "Accent_MarieCrimson": (0.851, 0.137, 0.157),
    "Accent_Canary": (0.961, 0.827, 0.086),
    "Accent_RaymondCobalt": (0.114, 0.337, 0.910),
    "Accent_RaymondMagenta": (0.820, 0.090, 0.376),
    "Accent_BossTerracotta": (0.941, 0.357, 0.196),
    "Accent_MusaCyan": (0.000, 0.733, 0.839),
    "Accent_SunGold": (1.000, 0.647, 0.122),
    "Accent_BladeWhite": (1.000, 0.992, 0.961),
    "Accent_TramRed": (0.851, 0.137, 0.157),
    "Accent_TramGold": (1.000, 0.647, 0.122),
    "Accent_WindowGlow": (1.000, 0.878, 0.471),
}


def parse_args() -> argparse.Namespace:
    argv = sys.argv[sys.argv.index("--") + 1 :] if "--" in sys.argv else []
    p = argparse.ArgumentParser()
    p.add_argument("--input", required=True, type=Path)
    p.add_argument("--output", required=True, type=Path)
    p.add_argument("--height", required=True, type=float, help="Target stature/height in meters")
    p.add_argument("--target-tris", type=int, default=4800, help="Target triangle budget")
    p.add_argument("--base-slot", default="Mat_ActorCoolWhite")
    p.add_argument("--secondary-slot", action="append", default=[])
    p.add_argument("--accent-slot", action="append", default=[])
    p.add_argument("--rotate-z-deg", type=float, default=0.0, help="Optional yaw fix before export")
    p.add_argument("--qa-render", type=Path, default=None, help="Optional 4-view QA turnaround PNG path")
    p.add_argument("--slate-luma-thresh", type=float, default=0.62, help="Luminance cutoff between CoolWhite and CoolSlate")
    p.add_argument("--accent-sat-thresh", type=float, default=0.38, help="Saturation cutoff for Accent_*")
    p.add_argument("--planar-angle-deg", type=float, default=6.5, help="Planar decimate merge angle for crisp cloth planes")
    p.add_argument("--smooth-iters", type=int, default=2, help="Gentle pre-decimation surface denoise iterations")
    p.add_argument("--shoe-slate-z", type=float, default=0.0, help="If >0, crisp-cut Mat_ActorCoolSlate shoes below this world Z (m)")
    p.add_argument("--skirt-anticlip", action="store_true", help="Smooth thigh weights on front skirt knees for seated poses")
    return p.parse_args(argv)


def clear_scene() -> None:
    bpy.ops.wm.read_factory_settings(use_empty=True)


def import_asset(path: Path) -> None:
    ext = path.suffix.lower()
    if ext in {".glb", ".gltf"}:
        bpy.ops.import_scene.gltf(filepath=str(path))
    elif ext == ".fbx":
        bpy.ops.import_scene.fbx(filepath=str(path))
    elif ext == ".obj":
        bpy.ops.wm.obj_import(filepath=str(path))
    else:
        raise ValueError(f"Unsupported input format: {ext}")


def get_mesh_objects() -> List[bpy.types.Object]:
    # Ignore tiny Tripo/glTF rig helper custom-bone-shape meshes (e.g. Icosphere)
    all_meshes = [obj for obj in bpy.context.scene.objects if obj.type == "MESH"]
    real = [m for m in all_meshes if len(m.data.polygons) >= 100 and not m.name.startswith("Icosphere")]
    for m in all_meshes:
        if m not in real:
            bpy.data.objects.remove(m, do_unlink=True)
    return real if real else all_meshes


def get_armatures() -> List[bpy.types.Object]:
    return [obj for obj in bpy.context.scene.objects if obj.type == "ARMATURE"]


def world_bounds(objs: List[bpy.types.Object]) -> Tuple[Vector, Vector]:
    xs, ys, zs = [], [], []
    depsgraph = bpy.context.evaluated_depsgraph_get()
    for obj in objs:
        eval_obj = obj.evaluated_get(depsgraph)
        for corner in eval_obj.bound_box:
            wc = eval_obj.matrix_world @ Vector(corner)
            xs.append(wc.x)
            ys.append(wc.y)
            zs.append(wc.z)
    return Vector((min(xs), min(ys), min(zs))), Vector((max(xs), max(ys), max(zs)))


def normalize_transform(objs: List[bpy.types.Object], armatures: List[bpy.types.Object], target_height: float, yaw_deg: float) -> None:
    prev_poses = []
    for arm in armatures:
        prev_poses.append((arm, arm.data.pose_position))
        arm.data.pose_position = "REST"
    bpy.context.view_layer.update()

    roots = [o for o in bpy.context.scene.objects if o.parent is None and o.type in {"ARMATURE", "MESH", "EMPTY"}]
    if not roots:
        roots = armatures if armatures else objs

    if abs(yaw_deg) > 1e-4:
        for r in roots:
            r.rotation_mode = "XYZ"
            r.rotation_euler.z += math.radians(yaw_deg)
        bpy.context.view_layer.update()

    bmin, bmax = world_bounds(objs)
    cur_h = max(1e-5, bmax.z - bmin.z)
    scale = target_height / cur_h

    for r in roots:
        r.scale *= scale
    bpy.context.view_layer.update()

    bmin, bmax = world_bounds(objs)
    cx = 0.5 * (bmin.x + bmax.x)
    cy = 0.5 * (bmin.y + bmax.y)
    shift = Vector((-cx, -cy, -bmin.z))
    for r in roots:
        r.location += shift
    bpy.context.view_layer.update()

    if not armatures:
        bpy.ops.object.select_all(action="DESELECT")
        for obj in objs:
            obj.select_set(True)
        bpy.context.view_layer.objects.active = objs[0]
        bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)

    for arm, pos_mode in prev_poses:
        arm.data.pose_position = pos_mode
    bpy.context.view_layer.update()


def total_tris(objs: List[bpy.types.Object]) -> int:
    count = 0
    for obj in objs:
        obj.data.calc_loop_triangles()
        count += len(obj.data.loop_triangles)
    return count


def _find_albedo_image(obj: bpy.types.Object) -> Optional[bpy.types.Image]:
    for mat in obj.data.materials:
        if not mat or not mat.node_tree:
            continue
        for node in mat.node_tree.nodes:
            if node.type == "TEX_IMAGE" and node.image is not None:
                for out in node.outputs:
                    for link in out.links:
                        if "Base Color" in link.to_socket.name or "Color" in link.to_socket.name:
                            return node.image
        for node in mat.node_tree.nodes:
            if node.type == "TEX_IMAGE" and node.image is not None:
                return node.image
    return None


def _srgb_to_linear_approx(c: float) -> float:
    return c ** 2.2 if c > 0 else 0.0


def _make_canonical_mat(name: str) -> bpy.types.Material:
    mat = bpy.data.materials.get(name)
    if mat is None:
        mat = bpy.data.materials.new(name=name)
        r, g, b = SLOT_SRGB.get(name, (0.86, 0.89, 0.93))
        if mat.node_tree:
            bsdf = mat.node_tree.nodes.get("Principled BSDF")
            if bsdf:
                bsdf.inputs["Base Color"].default_value = (
                    _srgb_to_linear_approx(r),
                    _srgb_to_linear_approx(g),
                    _srgb_to_linear_approx(b),
                    1.0,
                )
                bsdf.inputs["Roughness"].default_value = 0.90
        mat.diffuse_color = (r, g, b, 1.0)
    return mat


def _classify_color(
    rgb: Tuple[float, float, float],
    base_slot: str,
    secondary_slots: List[str],
    accent_slots: List[str],
    slate_luma_thresh: float,
    accent_sat_thresh: float,
) -> str:
    r, g, b = rgb
    h, s, v = colorsys.rgb_to_hsv(r, g, b)
    luma = 0.299 * r + 0.587 * g + 0.114 * b

    # For colored props/architecture (non-plaster base), use direct nearest canonical slot across base+secondary+accent
    if base_slot not in {"Mat_ActorCoolWhite", "Mat_ActorCoolSlate"}:
        candidates = [base_slot] + [sl for sl in secondary_slots + accent_slots if sl != base_slot]
        if len(candidates) == 1:
            return base_slot
        return min(
            candidates,
            key=lambda sl: sum((a - b) ** 2 for a, b in zip(rgb, SLOT_SRGB.get(sl, (0.5, 0.5, 0.5)))),
        )

    if accent_slots and s >= accent_sat_thresh and v >= 0.20:
        best_slot = None
        best_dist = 1e9
        for slot in accent_slots:
            tr, tg, tb = SLOT_SRGB.get(slot, (0.9, 0.2, 0.2))
            th, ts, tv = colorsys.rgb_to_hsv(tr, tg, tb)
            dh = min(abs(h - th), 1.0 - abs(h - th))
            if dh > 0.14:
                continue
            dist = (dh * 6.0) ** 2 + (s - ts) ** 2 * 0.5 + (v - tv) ** 2 * 0.8 + ((r - tr) ** 2 + (g - tg) ** 2 + (b - tb) ** 2)
            if dist < best_dist:
                best_dist = dist
                best_slot = slot
        if best_slot is not None:
            return best_slot

    if secondary_slots:
        if base_slot == "Mat_ActorCoolWhite" and "Mat_ActorCoolSlate" in secondary_slots:
            return "Mat_ActorCoolSlate" if luma < slate_luma_thresh else "Mat_ActorCoolWhite"
        if base_slot == "Mat_ActorCoolSlate" and "Mat_ActorCoolWhite" in secondary_slots:
            return "Mat_ActorCoolWhite" if luma >= slate_luma_thresh else "Mat_ActorCoolSlate"
        candidates = [base_slot] + secondary_slots
        return min(
            candidates,
            key=lambda sl: sum((a - b) ** 2 for a, b in zip(rgb, SLOT_SRGB.get(sl, (0.5, 0.5, 0.5)))),
        )
    return base_slot


def assign_canonical_materials(
    objs: List[bpy.types.Object],
    base_slot: str,
    secondary_slots: List[str],
    accent_slots: List[str],
    slate_luma_thresh: float,
    accent_sat_thresh: float,
) -> None:
    all_slots: List[str] = []
    for s in [base_slot] + secondary_slots + accent_slots:
        if s and s not in all_slots:
            all_slots.append(s)

    slot_to_idx = {s: i for i, s in enumerate(all_slots)}
    mats = [_make_canonical_mat(s) for s in all_slots]

    for obj in objs:
        mesh = obj.data
        img = _find_albedo_image(obj)
        uv_layer = mesh.uv_layers.active.data if mesh.uv_layers.active else None

        pixels = None
        iw = ih = 0
        if img is not None and uv_layer is not None:
            iw, ih = img.size[0], img.size[1]
            if iw > 0 and ih > 0:
                pixels = list(img.pixels[:])

        mesh.materials.clear()
        for m in mats:
            mesh.materials.append(m)

        if pixels is not None:
            for poly in mesh.polygons:
                u = v = 0.0
                n = len(poly.loop_indices)
                for li in poly.loop_indices:
                    uv = uv_layer[li].uv
                    u += uv.x
                    v += uv.y
                u = (u / max(1, n)) % 1.0
                v = (v / max(1, n)) % 1.0
                px = min(iw - 1, max(0, int(u * iw)))
                py = min(ih - 1, max(0, int(v * ih)))
                base_idx = (py * iw + px) * 4
                rgb = (pixels[base_idx], pixels[base_idx + 1], pixels[base_idx + 2])
                chosen = _classify_color(
                    rgb, base_slot, secondary_slots, accent_slots, slate_luma_thresh, accent_sat_thresh
                )
                poly.material_index = slot_to_idx[chosen]
        else:
            for poly in mesh.polygons:
                poly.material_index = 0

        # Majority-vote denoise on 45k mesh (removes 1-triangle albedo speckles)
        bm = bmesh.new()
        bm.from_mesh(mesh)
        bm.faces.ensure_lookup_table()
        for _ in range(2):
            updates = []
            for f in bm.faces:
                nbrs = [nf.material_index for e in f.edges for nf in e.link_faces if nf != f]
                if len(nbrs) >= 2 and all(n == nbrs[0] for n in nbrs) and nbrs[0] != f.material_index:
                    updates.append((f, nbrs[0]))
            for f, nm in updates:
                f.material_index = nm
        bm.to_mesh(mesh)
        bm.free()
        mesh.update()


def sculptural_facet_decimate(objs: List[bpy.types.Object], target_tris: int, planar_angle_deg: float, smooth_iters: int) -> int:
    """Iron out noisy organic bumps, merge coplanar surfaces into architectural facets, then collapse cleanly."""
    for obj in objs:
        bpy.ops.object.select_all(action="DESELECT")
        obj.select_set(True)
        bpy.context.view_layer.objects.active = obj

        bpy.ops.object.mode_set(mode="EDIT")
        bpy.ops.mesh.select_all(action="SELECT")
        bpy.ops.mesh.remove_doubles(threshold=0.0002)
        bpy.ops.mesh.delete_loose()
        bpy.ops.object.mode_set(mode="OBJECT")

        # Gentle corrective smoothing before decimation eliminates lumpy AI clay ripples while preserving silhouettes
        if smooth_iters > 0:
            smod = obj.modifiers.new(name="OutstanderSmooth", type="CORRECTIVE_SMOOTH")
            smod.factor = 0.45
            smod.iterations = smooth_iters
            smod.smooth_type = "LENGTH_WEIGHTED"
            bpy.ops.object.modifier_move_to_index(modifier=smod.name, index=0)
            bpy.ops.object.modifier_apply(modifier=smod.name)

        # Stage 1: Planar Decimate merges flat cloth/plaster regions into large crisp planes
        if planar_angle_deg > 0.1:
            pmod = obj.modifiers.new(name="OutstanderPlanar", type="DECIMATE")
            pmod.decimate_type = "DISSOLVE"
            pmod.angle_limit = math.radians(planar_angle_deg)
            pmod.delimit = {"MATERIAL"}
            bpy.ops.object.modifier_move_to_index(modifier=pmod.name, index=0)
            bpy.ops.object.modifier_apply(modifier=pmod.name)

            tmod = obj.modifiers.new(name="OutstanderTri", type="TRIANGULATE")
            tmod.quad_method = "BEAUTY"
            tmod.ngon_method = "BEAUTY"
            bpy.ops.object.modifier_move_to_index(modifier=tmod.name, index=0)
            bpy.ops.object.modifier_apply(modifier=tmod.name)

    # Stage 2: Collapse Decimate down to exact target_tris preserving material boundaries & skin weights
    cur_tris = total_tris(objs)
    ratio = min(1.0, target_tris / max(1, cur_tris))
    for obj in objs:
        bpy.ops.object.select_all(action="DESELECT")
        obj.select_set(True)
        bpy.context.view_layer.objects.active = obj
        if ratio < 0.98:
            mod = obj.modifiers.new(name="OutstanderCollapse", type="DECIMATE")
            mod.decimate_type = "COLLAPSE"
            mod.ratio = ratio
            mod.delimit = {"MATERIAL"}
            mod.use_collapse_triangulate = True
            bpy.ops.object.modifier_move_to_index(modifier=mod.name, index=0)
            bpy.ops.object.modifier_apply(modifier=mod.name)

        mesh = obj.data
        mesh.polygons.foreach_set("use_smooth", [False] * len(mesh.polygons))
        mesh.update()

    return total_tris(objs)


def sharpen_geometric_seams(objs: List[bpy.types.Object], accent_slots: List[str], shoe_slate_z: float) -> None:
    """Post-decimation razor-straight bisect cuts for signature bands & shoe lines."""
    for obj in objs:
        mesh = obj.data
        names = [m.name if m else "" for m in mesh.materials]
        inv_mat = obj.matrix_world.inverted()
        local_up = (inv_mat.to_3x3() @ Vector((0.0, 0.0, 1.0))).normalized()
        changed = False

        # 1. Marie horizontal orange/crimson stripes
        if "Accent_MarieOrange" in names and "Accent_MarieCrimson" in names:
            idx_o = names.index("Accent_MarieOrange")
            idx_c = names.index("Accent_MarieCrimson")
            bm = bmesh.new()
            bm.from_mesh(mesh)
            bm.faces.ensure_lookup_table()
            dress_faces = [f for f in bm.faces if f.material_index in (idx_o, idx_c)]
            if dress_faces:
                zs = [(obj.matrix_world @ f.calc_center_median()).z for f in dress_faces]
                z_min, z_max = min(zs), max(zs)
                strap_z = z_max - (z_max - z_min) * 0.14
                num_bands = 10
                band_h = (strap_z - z_min) / num_bands
                for b_i in range(1, num_bands + 1):
                    cut_pt = inv_mat @ Vector((0.0, 0.0, z_min + b_i * band_h))
                    dg = [f for f in bm.faces if f.material_index in (idx_o, idx_c)]
                    bmesh.ops.bisect_plane(
                        bm,
                        geom=dg + list({e for f in dg for e in f.edges}) + list({v for f in dg for v in f.verts}),
                        plane_co=cut_pt,
                        plane_no=local_up,
                        dist=1e-6,
                    )
                bm.faces.ensure_lookup_table()
                for f in bm.faces:
                    if f.material_index in (idx_o, idx_c):
                        z = (obj.matrix_world @ f.calc_center_median()).z
                        f.material_index = idx_o if z >= strap_z - 0.002 else (idx_c if int((z - z_min) / max(1e-4, band_h)) % 2 == 0 else idx_o)
                bmesh.ops.triangulate(bm, faces=bm.faces[:])
                bm.to_mesh(mesh)
                changed = True
            bm.free()

        # 2. Nurse wide flat pure-red facial bandage (preserve generous ~5.4 cm height & razor-straight horizontal cuts!)
        if "Accent_NurseRed" in names and "Mat_ActorCoolWhite" in names:
            idx_r = names.index("Accent_NurseRed")
            idx_w = names.index("Mat_ActorCoolWhite")
            bm = bmesh.new()
            bm.from_mesh(mesh)
            bm.faces.ensure_lookup_table()
            red_faces = [f for f in bm.faces if f.material_index == idx_r]
            if red_faces:
                zs = [(obj.matrix_world @ f.calc_center_median()).z for f in red_faces]
                z_lo, z_hi = min(zs), max(zs)
                mid_z = 0.5 * (z_lo + z_hi)
                # Ensure authentic concept-art bandage thickness (~5.2 cm minimum)
                half_h = max(0.026, 0.5 * (z_hi - z_lo))
                z_lo, z_hi = mid_z - half_h, mid_z + half_h
                head_region = [f for f in bm.faces if (z_lo - 0.04) <= (obj.matrix_world @ f.calc_center_median()).z <= (z_hi + 0.04)]
                for cut_z in (z_lo, z_hi):
                    cut_pt = inv_mat @ Vector((0.0, 0.0, cut_z))
                    hr = [f for f in bm.faces if (z_lo - 0.04) <= (obj.matrix_world @ f.calc_center_median()).z <= (z_hi + 0.04)]
                    if hr:
                        bmesh.ops.bisect_plane(
                            bm,
                            geom=hr + list({e for f in hr for e in f.edges}) + list({v for f in hr for v in f.verts}),
                            plane_co=cut_pt,
                            plane_no=local_up,
                            dist=1e-6,
                        )
                bm.faces.ensure_lookup_table()
                for f in bm.faces:
                    cz = (obj.matrix_world @ f.calc_center_median()).z
                    if z_lo <= cz <= z_hi:
                        f.material_index = idx_r
                    elif f.material_index == idx_r:
                        f.material_index = idx_w
                bmesh.ops.triangulate(bm, faces=bm.faces[:])
                bm.to_mesh(mesh)
                changed = True
            bm.free()

        # 3. Clean slate shoe cutoff line (optional)
        if shoe_slate_z > 0.005 and "Mat_ActorCoolSlate" in names and "Mat_ActorCoolWhite" in names:
            idx_s = names.index("Mat_ActorCoolSlate")
            idx_w = names.index("Mat_ActorCoolWhite")
            bm = bmesh.new()
            bm.from_mesh(mesh)
            bm.faces.ensure_lookup_table()
            foot_faces = [f for f in bm.faces if (obj.matrix_world @ f.calc_center_median()).z <= shoe_slate_z + 0.04]
            if foot_faces:
                cut_pt = inv_mat @ Vector((0.0, 0.0, shoe_slate_z))
                bmesh.ops.bisect_plane(
                    bm,
                    geom=foot_faces + list({e for f in foot_faces for e in f.edges}) + list({v for f in foot_faces for v in f.verts}),
                    plane_co=cut_pt,
                    plane_no=local_up,
                    dist=1e-6,
                )
                bm.faces.ensure_lookup_table()
                for f in bm.faces:
                    cz = (obj.matrix_world @ f.calc_center_median()).z
                    if cz <= shoe_slate_z:
                        f.material_index = idx_s
                    elif f.material_index == idx_s and cz <= shoe_slate_z + 0.08:
                        f.material_index = idx_w
                bmesh.ops.triangulate(bm, faces=bm.faces[:])
                bm.to_mesh(mesh)
                changed = True
            bm.free()

        if changed:
            mesh.polygons.foreach_set("use_smooth", [False] * len(mesh.polygons))
            mesh.update()


def apply_skirt_anticlip(objs: List[bpy.types.Object], height_m: float) -> None:
    """Slightly smooth & bias front-knee skirt vertices outward (~1.2cm) so seated poses avoid knee clipping."""
    z_lo, z_hi = height_m * 0.25, height_m * 0.48
    for obj in objs:
        mesh = obj.data
        inv_mat = obj.matrix_world.inverted()
        for v in mesh.vertices:
            wp = obj.matrix_world @ v.co
            if z_lo <= wp.z <= z_hi and wp.y < -0.05:
                # Subtle outward forward clearance over knees
                wp.y -= 0.012 * math.sin(math.pi * (wp.z - z_lo) / max(1e-4, z_hi - z_lo))
                v.co = inv_mat @ wp
        mesh.update()


def render_4view_qa_strip(objs: List[bpy.types.Object], out_path: Path) -> None:
    scene = bpy.context.scene
    scene.render.engine = "BLENDER_WORKBENCH"
    scene.display.shading.light = "STUDIO"
    scene.display.shading.studio_light = "Default"
    scene.display.shading.color_type = "MATERIAL"
    scene.display.shading.show_shadows = False
    scene.render.resolution_x = 640
    scene.render.resolution_y = 800
    scene.render.film_transparent = False
    if scene.world is None:
        scene.world = bpy.data.worlds.new("QAWorld")
    scene.world.color = (0.918, 0.910, 0.894)

    bmin, bmax = world_bounds(objs)
    center = 0.5 * (bmin + bmax)
    height = max(bmax.z - bmin.z, 0.2)
    dist = height * 2.30

    cam_data = bpy.data.cameras.new("QACam")
    cam_data.lens = 65.0
    cam_obj = bpy.data.objects.new("QACam", cam_data)
    scene.collection.objects.link(cam_obj)
    scene.camera = cam_obj

    angles_deg = [0.0, 38.0, 90.0, 180.0]
    out_path.parent.mkdir(parents=True, exist_ok=True)

    with tempfile.TemporaryDirectory() as tmp:
        shots = []
        for idx, deg in enumerate(angles_deg):
            rad = math.radians(deg)
            cam_pos = center + Vector((math.sin(rad) * dist, -math.cos(rad) * dist, height * 0.04))
            cam_obj.location = cam_pos
            cam_obj.rotation_euler = (center - cam_pos).to_track_quat("-Z", "Y").to_euler()
            shot_p = Path(tmp) / f"shot_{idx}.png"
            scene.render.filepath = str(shot_p)
            bpy.ops.render.render(write_still=True)
            shots.append(shot_p)

        loaded = [bpy.data.images.load(str(s)) for s in shots]
        w, h = loaded[0].size[0], loaded[0].size[1]
        strip = bpy.data.images.new("QAStrip", width=w * len(loaded), height=h, alpha=False)
        strip_pixels = [0.0] * (w * len(loaded) * h * 4)
        for i, im in enumerate(loaded):
            px = list(im.pixels[:])
            for row in range(h):
                src_start = row * w * 4
                dst_start = (row * w * len(loaded) + i * w) * 4
                strip_pixels[dst_start : dst_start + w * 4] = px[src_start : src_start + w * 4]
        strip.pixels.foreach_set(strip_pixels)
        strip.filepath_raw = str(out_path)
        strip.file_format = "PNG"
        strip.save()
        for im in loaded:
            bpy.data.images.remove(im)
        bpy.data.images.remove(strip)

    bpy.data.objects.remove(cam_obj, do_unlink=True)
    bpy.data.cameras.remove(cam_data, do_unlink=True)


def export_unity_fbx(output_path: Path, has_armature: bool) -> None:
    output_path.parent.mkdir(parents=True, exist_ok=True)
    bpy.ops.object.select_all(action="DESELECT")
    for obj in bpy.context.scene.objects:
        if obj.type in {"MESH", "ARMATURE"}:
            obj.select_set(True)

    bpy.ops.export_scene.fbx(
        filepath=str(output_path),
        use_selection=True,
        global_scale=1.0,
        apply_unit_scale=True,
        apply_scale_options="FBX_SCALE_ALL",
        axis_forward="-Z",
        axis_up="Y",
        bake_space_transform=not has_armature,
        object_types={"ARMATURE", "MESH"} if has_armature else {"MESH"},
        mesh_smooth_type="OFF",
        add_leaf_bones=False,
        bake_anim=has_armature,
    )


def main() -> None:
    args = parse_args()
    clear_scene()
    import_asset(args.input)

    meshes = get_mesh_objects()
    armatures = get_armatures()
    if not meshes:
        raise RuntimeError(f"No mesh objects found in {args.input}")

    before_tris = total_tris(meshes)
    # Fast pre-decimate massive Tencent Pro 3.1 500k-tri static meshes down to 45k before Python UV sampling (preserves UVs!)
    if not armatures and before_tris > 80_000:
        pre_ratio = 45_000.0 / float(before_tris)
        for obj in meshes:
            bpy.context.view_layer.objects.active = obj
            m_pre = obj.modifiers.new(name="PreDecimate", type="DECIMATE")
            m_pre.decimate_type = "COLLAPSE"
            m_pre.ratio = max(0.02, min(1.0, pre_ratio))
            bpy.ops.object.modifier_apply(modifier=m_pre.name)
    normalize_transform(meshes, armatures, args.height, args.rotate_z_deg)
    assign_canonical_materials(
        meshes,
        args.base_slot,
        args.secondary_slot,
        args.accent_slot,
        args.slate_luma_thresh,
        args.accent_sat_thresh,
    )
    after_tris = sculptural_facet_decimate(meshes, args.target_tris, args.planar_angle_deg, args.smooth_iters)
    sharpen_geometric_seams(meshes, args.accent_slot, args.shoe_slate_z)
    if args.skirt_anticlip:
        apply_skirt_anticlip(meshes, args.height)
    after_tris = total_tris(meshes)

    slot_counts: Dict[str, int] = {}
    for obj in meshes:
        mats = obj.data.materials
        for poly in obj.data.polygons:
            mname = mats[poly.material_index].name if poly.material_index < len(mats) and mats[poly.material_index] else "NONE"
            slot_counts[mname] = slot_counts.get(mname, 0) + 1

    if args.qa_render:
        render_4view_qa_strip(meshes, args.qa_render)

    export_unity_fbx(args.output, has_armature=bool(armatures))
    bmin, bmax = world_bounds(meshes)
    print(
        f"[Outstander PostProcess OK] {args.input.name} -> {args.output} | "
        f"tris: {before_tris} -> {after_tris} | height: {bmax.z - bmin.z:.3f}m | "
        f"rigged: {bool(armatures)} | slots: {slot_counts}"
    )


if __name__ == "__main__":
    main()
