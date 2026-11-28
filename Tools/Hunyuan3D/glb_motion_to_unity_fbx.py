#!/usr/bin/env python3
"""Convert Tripo GLB / legacy rigged FBX motions & procedural clips into Canonical 1.70m T-Pose Unity Humanoid FBXs.

Guarantees:
  - Every exported motion FBX shares an identical Canonical 1.70m Upright T-Pose Rest Armature:
      * Facing -Y (Unity +Z), Up +Z (Unity +Y), Left +X, Right -X
      * Arms straight horizontal along ±X, legs straight vertical down to Z = 0.000
      * Clean aligned bone rolls, 22 Unity Humanoid auto-mapping bone names
  - Proper seated Hips drop & knee bend grounded so feet rest at Z = 0.000
  - ZERO non-Hips translation fcurves (eliminates all Unity animationImportWarnings on Head/Neck/Spine/limbs)
  - Supports:
      1. Tripo text_to_motion Empty-node GLBs (--input *.glb)
      2. Legacy rigged FBX clips (--input *.fbx)
      3. Clean procedural T-Pose Humanoid clips (--procedural walk_stooped | mourn_sob)
"""

from __future__ import annotations

import argparse
import math
import sys
from pathlib import Path
from typing import Dict, List, Optional, Tuple

import bpy
from mathutils import Euler, Matrix, Quaternion, Vector

# Canonical 1.70m Upright Unity Humanoid T-Pose bone coordinates in Blender space (m)
# Facing -Y (Unity +Z), Up +Z (Unity +Y), Left +X, Right -X
CANONICAL_TPOSE: Dict[str, Tuple[Vector, Vector]] = {
    "Hips":          (Vector(( 0.000,  0.000, 0.960)), Vector(( 0.000,  0.000, 1.060))),
    "Spine":         (Vector(( 0.000,  0.000, 1.060)), Vector(( 0.000,  0.000, 1.190))),
    "Chest":         (Vector(( 0.000,  0.000, 1.190)), Vector(( 0.000,  0.000, 1.320))),
    "UpperChest":    (Vector(( 0.000,  0.000, 1.320)), Vector(( 0.000,  0.000, 1.445))),
    "Neck":          (Vector(( 0.000,  0.000, 1.445)), Vector(( 0.000,  0.000, 1.535))),
    "Head":          (Vector(( 0.000,  0.000, 1.535)), Vector(( 0.000,  0.000, 1.700))),
    # Left Arm (+X horizontal T-pose)
    "LeftShoulder":  (Vector(( 0.055,  0.000, 1.410)), Vector(( 0.165,  0.000, 1.410))),
    "LeftUpperArm":  (Vector(( 0.165,  0.000, 1.410)), Vector(( 0.445,  0.000, 1.410))),
    "LeftLowerArm":  (Vector(( 0.445,  0.000, 1.410)), Vector(( 0.700,  0.000, 1.410))),
    "LeftHand":      (Vector(( 0.700,  0.000, 1.410)), Vector(( 0.810,  0.000, 1.410))),
    # Right Arm (-X horizontal T-pose)
    "RightShoulder": (Vector((-0.055,  0.000, 1.410)), Vector((-0.165,  0.000, 1.410))),
    "RightUpperArm": (Vector((-0.165,  0.000, 1.410)), Vector((-0.445,  0.000, 1.410))),
    "RightLowerArm": (Vector((-0.445,  0.000, 1.410)), Vector((-0.700,  0.000, 1.410))),
    "RightHand":     (Vector((-0.700,  0.000, 1.410)), Vector((-0.810,  0.000, 1.410))),
    # Left Leg (straight vertical to Z = 0.000)
    "LeftUpperLeg":  (Vector(( 0.095,  0.000, 0.940)), Vector(( 0.095,  0.000, 0.500))),
    "LeftLowerLeg":  (Vector(( 0.095,  0.000, 0.500)), Vector(( 0.095,  0.000, 0.075))),
    "LeftFoot":      (Vector(( 0.095,  0.000, 0.075)), Vector(( 0.095, -0.130, 0.000))),
    "LeftToes":      (Vector(( 0.095, -0.130, 0.000)), Vector(( 0.095, -0.220, 0.000))),
    # Right Leg (straight vertical to Z = 0.000)
    "RightUpperLeg": (Vector((-0.095,  0.000, 0.940)), Vector((-0.095,  0.000, 0.500))),
    "RightLowerLeg": (Vector((-0.095,  0.000, 0.500)), Vector((-0.095,  0.000, 0.075))),
    "RightFoot":     (Vector((-0.095,  0.000, 0.075)), Vector((-0.095, -0.130, 0.000))),
    "RightToes":     (Vector((-0.095, -0.130, 0.000)), Vector((-0.095, -0.220, 0.000))),
}

PARENT_MAP: Dict[str, Optional[str]] = {
    "Hips": None,
    "Spine": "Hips",
    "Chest": "Spine",
    "UpperChest": "Chest",
    "Neck": "UpperChest",
    "Head": "Neck",
    "LeftShoulder": "UpperChest",
    "LeftUpperArm": "LeftShoulder",
    "LeftLowerArm": "LeftUpperArm",
    "LeftHand": "LeftLowerArm",
    "RightShoulder": "UpperChest",
    "RightUpperArm": "RightShoulder",
    "RightLowerArm": "RightUpperArm",
    "RightHand": "RightLowerArm",
    "LeftUpperLeg": "Hips",
    "LeftLowerLeg": "LeftUpperLeg",
    "LeftFoot": "LeftLowerLeg",
    "LeftToes": "LeftFoot",
    "RightUpperLeg": "Hips",
    "RightLowerLeg": "RightUpperLeg",
    "RightFoot": "RightLowerLeg",
    "RightToes": "RightFoot",
}

ORDERED_BONES: List[str] = list(CANONICAL_TPOSE.keys())

# Tripo text_to_motion Empty node -> Canonical bone name
GLB_NAME_MAP: Dict[str, str] = {
    "Hips": "Hips",
    "Spine1": "Spine",
    "Spine2": "Chest",
    "Chest": "UpperChest",
    "Neck1": "Neck",
    "Head": "Head",
    "LeftShoulder": "LeftShoulder",
    "LeftArm": "LeftUpperArm",
    "LeftForeArm": "LeftLowerArm",
    "LeftHand": "LeftHand",
    "RightShoulder": "RightShoulder",
    "RightArm": "RightUpperArm",
    "RightForeArm": "RightLowerArm",
    "RightHand": "RightHand",
    "LeftLeg": "LeftUpperLeg",
    "LeftShin": "LeftLowerLeg",
    "LeftFoot": "LeftFoot",
    "LeftToeBase": "LeftToes",
    "RightLeg": "RightUpperLeg",
    "RightShin": "RightLowerLeg",
    "RightFoot": "RightFoot",
    "RightToeBase": "RightToes",
}

# Mixamo / Meshy / Hunyuan / Canonical FBX bone -> Canonical bone name
FBX_NAME_MAP: Dict[str, str] = {
    "Hips": "Hips",
    "Spine": "Spine",
    "Spine1": "Chest",
    "Chest": "Chest",
    "Spine2": "UpperChest",
    "UpperChest": "UpperChest",
    "Neck": "Neck",
    "Head": "Head",
    "LeftShoulder": "LeftShoulder",
    "LeftArm": "LeftUpperArm",
    "LeftUpperArm": "LeftUpperArm",
    "LeftForeArm": "LeftLowerArm",
    "LeftLowerArm": "LeftLowerArm",
    "LeftHand": "LeftHand",
    "RightShoulder": "RightShoulder",
    "RightArm": "RightUpperArm",
    "RightUpperArm": "RightUpperArm",
    "RightForeArm": "RightLowerArm",
    "RightLowerArm": "RightLowerArm",
    "RightHand": "RightHand",
    "LeftUpLeg": "LeftUpperLeg",
    "LeftUpperLeg": "LeftUpperLeg",
    "LeftLeg": "LeftLowerLeg",
    "LeftLowerLeg": "LeftLowerLeg",
    "LeftFoot": "LeftFoot",
    "LeftToeBase": "LeftToes",
    "LeftToes": "LeftToes",
    "RightUpLeg": "RightUpperLeg",
    "RightUpperLeg": "RightUpperLeg",
    "RightLeg": "RightLowerLeg",
    "RightLowerLeg": "RightLowerLeg",
    "RightFoot": "RightFoot",
    "RightToeBase": "RightToes",
    "RightToes": "RightToes",
}


def build_canonical_tpose_armature() -> Tuple[bpy.types.Object, Dict[str, Matrix]]:
    """Create the canonical 1.70m Upright T-Pose Humanoid Armature and return (arm_obj, rest_rot3_map)."""
    arm_data = bpy.data.armatures.new("HumanoidRig")
    arm_obj = bpy.data.objects.new("Armature", arm_data)
    bpy.context.scene.collection.objects.link(arm_obj)
    bpy.context.view_layer.objects.active = arm_obj
    bpy.ops.object.mode_set(mode="EDIT")

    edit_bones: Dict[str, bpy.types.EditBone] = {}
    for bname in ORDERED_BONES:
        head, tail = CANONICAL_TPOSE[bname]
        eb = arm_data.edit_bones.new(bname)
        eb.head = head.copy()
        eb.tail = tail.copy()
        # Clean consistent roll: arms +Z points up (+Z world); torso/head/legs +Z points forward (-Y world)
        if any(tok in bname for tok in ("Shoulder", "Arm", "Hand")):
            eb.align_roll(Vector((0.0, 0.0, 1.0)))
        else:
            eb.align_roll(Vector((0.0, -1.0, 0.0)))
        pname = PARENT_MAP[bname]
        if pname is not None:
            eb.parent = edit_bones[pname]
        edit_bones[bname] = eb

    bpy.ops.object.mode_set(mode="OBJECT")

    rest_rot3: Dict[str, Matrix] = {}
    for bname in ORDERED_BONES:
        bone = arm_data.bones[bname]
        rest_rot3[bname] = bone.matrix_local.to_3x3().normalized()
    return arm_obj, rest_rot3


def iter_action_fcurves(action: bpy.types.Action):
    """Yield (container, fcurve) supporting both Blender 5.x slotted actions and legacy action.fcurves."""
    if hasattr(action, "layers") and len(action.layers) > 0:
        for layer in action.layers:
            for strip in layer.strips:
                for cb in strip.channelbags:
                    for fc in list(cb.fcurves):
                        yield cb.fcurves, fc
    elif hasattr(action, "fcurves"):
        for fc in list(action.fcurves):
            yield action.fcurves, fc


def strip_non_hips_translation_and_scale(action: bpy.types.Action) -> int:
    """Guarantee ZERO location/scale fcurves on any non-Hips bone (eliminates Unity Head translation warnings)."""
    removed = 0
    for container, fc in iter_action_fcurves(action):
        dp = fc.data_path
        if dp.endswith(".scale"):
            container.remove(fc)
            removed += 1
        elif dp.endswith(".location") and 'pose.bones["Hips"]' not in dp:
            container.remove(fc)
            removed += 1
    return removed


def apply_world_rotations_to_pose(
    arm_obj: bpy.types.Object,
    rest_rot3: Dict[str, Matrix],
    world_delta_rots: Dict[str, Matrix],
    hips_world_pos: Vector,
    frame: int,
    prev_quats: Dict[str, Quaternion],
) -> None:
    """Apply world-space T-pose delta rotations & Hips world position onto Canonical T-Pose pose bones and keyframe."""
    rest_hips_head = CANONICAL_TPOSE["Hips"][0]
    world_actual: Dict[str, Matrix] = {}

    for bname in ORDERED_BONES:
        pb = arm_obj.pose.bones[bname]
        pb.rotation_mode = "QUATERNION"
        r_delta = world_delta_rots.get(bname)
        m_rest = rest_rot3[bname]

        if r_delta is not None:
            m_target = (r_delta @ m_rest).normalized()
        else:
            pname = PARENT_MAP[bname]
            if pname is not None and pname in world_actual:
                m_target = (world_actual[pname] @ rest_rot3[pname].inverted() @ m_rest).normalized()
            else:
                m_target = m_rest.copy()

        pname = PARENT_MAP[bname]
        if pname is None:
            r_basis = (m_rest.inverted() @ m_target).normalized()
            q = r_basis.to_quaternion()
            if bname in prev_quats and q.dot(prev_quats[bname]) < 0.0:
                q.negate()
            prev_quats[bname] = q.copy()
            pb.rotation_quaternion = q
            pb.location = m_rest.inverted() @ (hips_world_pos - rest_hips_head)
            pb.keyframe_insert(data_path="location", frame=frame)
            pb.keyframe_insert(data_path="rotation_quaternion", frame=frame)
        else:
            m_zero = (world_actual[pname] @ rest_rot3[pname].inverted() @ m_rest).normalized()
            r_basis = (m_zero.inverted() @ m_target).normalized()
            q = r_basis.to_quaternion()
            if bname in prev_quats and q.dot(prev_quats[bname]) < 0.0:
                q.negate()
            prev_quats[bname] = q.copy()
            pb.rotation_quaternion = q
            pb.location = Vector((0.0, 0.0, 0.0))
            pb.keyframe_insert(data_path="rotation_quaternion", frame=frame)

        world_actual[bname] = m_target


def measure_lowest_foot_z(arm_obj: bpy.types.Object) -> float:
    """Measure the lowest foot/toe tip world Z on the posed canonical armature."""
    zs = []
    for bn in ("LeftFoot", "RightFoot", "LeftToes", "RightToes"):
        pb = arm_obj.pose.bones.get(bn)
        if pb is not None:
            zs.append((arm_obj.matrix_world @ pb.tail).z)
            zs.append((arm_obj.matrix_world @ pb.head).z)
    return min(zs) if zs else 0.0


def retarget_glb(input_path: Path, clip_name: str) -> Tuple[bpy.types.Object, int, int]:
    """Import Tripo text_to_motion Empty-node GLB and retarget cleanly onto Canonical 1.70m T-Pose Armature."""
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.gltf(filepath=str(input_path))

    scene = bpy.context.scene
    scene.render.fps = 30

    f_start, f_end = 1, 120
    if bpy.data.actions:
        fr = bpy.data.actions[0].frame_range
        f_start = max(1, int(round(fr[0])))
        f_end = max(f_start + 1, int(round(fr[1])))

    src_objs: Dict[str, bpy.types.Object] = {}
    for src_name, dst_name in GLB_NAME_MAP.items():
        obj = bpy.data.objects.get(src_name)
        if obj is not None:
            src_objs[dst_name] = obj
    if "Hips" not in src_objs:
        raise RuntimeError(f"Missing Hips in {input_path}")

    arm_obj, rest_rot3 = build_canonical_tpose_armature()
    action = bpy.data.actions.new(name=clip_name)
    arm_obj.animation_data_create()
    arm_obj.animation_data.action = action

    # Measure leg-length ratio vs Tripo GLB (~0.96 / 1.00) so hips drop & stride scale cleanly to 1.70m armature
    hips_scale = 0.96

    # Pass 1: Sample all frames
    frame_samples: List[Tuple[int, Dict[str, Matrix], Vector]] = []
    for f in range(f_start, f_end + 1):
        scene.frame_set(f)
        bpy.context.view_layer.update()
        rots = {
            dst: src_objs[dst].matrix_world.to_3x3().normalized()
            for dst in src_objs
        }
        hips_pos = src_objs["Hips"].matrix_world.translation.copy() * hips_scale
        frame_samples.append((f, rots, hips_pos))

    # Measure initial grounded foot Z offset on frame 1 (keeps collapse clips falling accurately while grounding seated/standing feet!)
    bpy.context.view_layer.objects.active = arm_obj
    bpy.ops.object.mode_set(mode="POSE")
    f0, rots0, hpos0 = frame_samples[0]
    tmp_prev: Dict[str, Quaternion] = {}
    apply_world_rotations_to_pose(arm_obj, rest_rot3, rots0, hpos0, f0, tmp_prev)
    bpy.context.view_layer.update()
    # Check minimum foot Z over first 10 frames (avoids catching a mid-step lifted foot on walk frame 1)
    foot_zs = []
    for fi in range(min(len(frame_samples), 15)):
        _, r_i, hp_i = frame_samples[fi]
        apply_world_rotations_to_pose(arm_obj, rest_rot3, r_i, hp_i, f0, {})
        bpy.context.view_layer.update()
        foot_zs.append(measure_lowest_foot_z(arm_obj))
    z_ground_shift = -min(foot_zs)

    # Clear temporary frame keyframes before final pass
    bpy.data.actions.remove(action)
    action = bpy.data.actions.new(name=clip_name)
    arm_obj.animation_data.action = action

    prev_quats: Dict[str, Quaternion] = {}
    for f, rots, hips_pos in frame_samples:
        grounded_hips = hips_pos + Vector((0.0, 0.0, z_ground_shift))
        apply_world_rotations_to_pose(arm_obj, rest_rot3, rots, grounded_hips, f, prev_quats)

    bpy.ops.object.mode_set(mode="OBJECT")
    strip_non_hips_translation_and_scale(action)

    # Remove original Empty objects so FBX contains ONLY the clean Canonical Armature + Action
    for obj in list(bpy.data.objects):
        if obj != arm_obj:
            bpy.data.objects.remove(obj, do_unlink=True)
    arm_obj.name = "Armature"

    scene.frame_start = f_start
    scene.frame_end = f_end
    return arm_obj, f_start, f_end


def retarget_fbx(input_path: Path, clip_name: str) -> Tuple[bpy.types.Object, int, int]:
    """Import legacy rigged FBX (e.g. Meshy/Mixamo) and retarget cleanly onto Canonical 1.70m T-Pose Armature."""
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=str(input_path))

    scene = bpy.context.scene
    scene.render.fps = 30

    src_arms = [o for o in bpy.context.scene.objects if o.type == "ARMATURE"]
    if not src_arms:
        raise RuntimeError(f"No Armature found in {input_path}")
    src_arm = src_arms[0]

    f_start, f_end = 1, 120
    if src_arm.animation_data and src_arm.animation_data.action:
        fr = src_arm.animation_data.action.frame_range
        f_start = max(1, int(round(fr[0])))
        f_end = max(f_start + 1, int(round(fr[1])))

    # Map source bones and compute REST-to-T-pose orientation correction for each mapped bone
    src_arm.data.pose_position = "REST"
    bpy.context.view_layer.update()

    src_map: Dict[str, str] = {}
    src_rest_world3: Dict[str, Matrix] = {}
    q_align_inv: Dict[str, Matrix] = {}

    for src_bn, dst_bn in FBX_NAME_MAP.items():
        bone = src_arm.data.bones.get(src_bn)
        if bone is None:
            continue
        src_map[dst_bn] = src_bn
        m_rest_w = (src_arm.matrix_world @ bone.matrix_local).to_3x3().normalized()
        src_rest_world3[dst_bn] = m_rest_w

        v_src = ((src_arm.matrix_world @ bone.tail_local) - (src_arm.matrix_world @ bone.head_local))
        c_head, c_tail = CANONICAL_TPOSE[dst_bn]
        v_canon = (c_tail - c_head)
        if v_src.length > 1e-5 and v_canon.length > 1e-5:
            q_al = v_src.normalized().rotation_difference(v_canon.normalized())
            q_align_inv[dst_bn] = q_al.inverted().to_matrix()
        else:
            q_align_inv[dst_bn] = Matrix.Identity(3)

    if "Hips" not in src_map:
        raise RuntimeError(f"No Hips bone in {input_path}")

    src_hips_rest_z = (src_arm.matrix_world @ src_arm.data.bones[src_map["Hips"]].head_local).z
    hips_scale = 0.960 / max(0.4, src_hips_rest_z)

    src_arm.data.pose_position = "POSE"
    bpy.context.view_layer.update()

    arm_obj, rest_rot3 = build_canonical_tpose_armature()
    action = bpy.data.actions.new(name=clip_name)
    arm_obj.animation_data_create()
    arm_obj.animation_data.action = action

    # Sample source frames
    frame_samples: List[Tuple[int, Dict[str, Matrix], Vector]] = []
    for f in range(f_start, f_end + 1):
        scene.frame_set(f)
        bpy.context.view_layer.update()
        rots: Dict[str, Matrix] = {}
        for dst_bn, src_bn in src_map.items():
            pb = src_arm.pose.bones[src_bn]
            m_pose_w = (src_arm.matrix_world @ pb.matrix).to_3x3().normalized()
            # World rotation delta relative to Canonical T-pose:
            # Delta_from_src_rest @ (T_pose -> src_rest)
            delta_w = (m_pose_w @ src_rest_world3[dst_bn].inverted()).normalized()
            rots[dst_bn] = (delta_w @ q_align_inv[dst_bn]).normalized()
        src_hips_pb = src_arm.pose.bones[src_map["Hips"]]
        hips_pos = (src_arm.matrix_world @ src_hips_pb.matrix).translation.copy() * hips_scale
        frame_samples.append((f, rots, hips_pos))

    # Measure grounded foot floor Z shift across the clip (crucial for seated Meshy clips where Hips stayed at Z=1.0m!)
    bpy.context.view_layer.objects.active = arm_obj
    bpy.ops.object.mode_set(mode="POSE")
    f0 = frame_samples[0][0]
    foot_zs = []
    step = max(1, len(frame_samples) // 16)
    for fi in range(0, len(frame_samples), step):
        _, r_i, hp_i = frame_samples[fi]
        apply_world_rotations_to_pose(arm_obj, rest_rot3, r_i, hp_i, f0, {})
        bpy.context.view_layer.update()
        foot_zs.append(measure_lowest_foot_z(arm_obj))
    z_ground_shift = -min(foot_zs)
    # For seated clips, keep seated Hips comfortably on a 0.46m chair seat (>= 0.48m)
    if "sit" in clip_name.lower():
        min_hips_after = min(hp.z + z_ground_shift for _, _, hp in frame_samples)
        if min_hips_after < 0.48:
            z_ground_shift += (0.48 - min_hips_after)

    # Center horizontal X/Y around frame-1 Hips so seated/standing characters don't drift off their anchor
    hips_xy_offset = Vector((frame_samples[0][2].x, frame_samples[0][2].y, 0.0))

    bpy.data.actions.remove(action)
    action = bpy.data.actions.new(name=clip_name)
    arm_obj.animation_data.action = action

    prev_quats: Dict[str, Quaternion] = {}
    for f, rots, hips_pos in frame_samples:
        grounded_hips = hips_pos - hips_xy_offset + Vector((0.0, 0.0, z_ground_shift))
        apply_world_rotations_to_pose(arm_obj, rest_rot3, rots, grounded_hips, f, prev_quats)

    bpy.ops.object.mode_set(mode="OBJECT")
    strip_non_hips_translation_and_scale(action)

    # Delete source armature + heavy meshes (13MB -> ~180KB clean Humanoid clip!)
    for obj in list(bpy.data.objects):
        if obj != arm_obj:
            bpy.data.objects.remove(obj, do_unlink=True)
    arm_obj.name = "Armature"

    scene.frame_start = f_start
    scene.frame_end = f_end
    return arm_obj, f_start, f_end


def _world_rot_xyz(rx_deg: float, ry_deg: float, rz_deg: float) -> Matrix:
    return Euler((math.radians(rx_deg), math.radians(ry_deg), math.radians(rz_deg)), "XYZ").to_matrix()


def _aim_delta(rest_dir: Tuple[float, float, float], target_dir: Tuple[float, float, float],
               rest_up: Tuple[float, float, float], target_up: Tuple[float, float, float]) -> Matrix:
    """Compute exact 3x3 world rotation matrix mapping (rest_dir, rest_up) -> (target_dir, target_up)."""
    def basis(d_raw, u_raw):
        d = Vector(d_raw).normalized()
        u = Vector(u_raw)
        u = u - d * u.dot(d)
        if u.length < 1e-5:
            fallback = Vector((0.0, 0.0, 1.0)) if abs(d.z) < 0.9 else Vector((0.0, -1.0, 0.0))
            u = fallback - d * fallback.dot(d)
        u.normalize()
        s = d.cross(u).normalized()
        return Matrix((s, d, u)).transposed()
    return (basis(target_dir, target_up) @ basis(rest_dir, rest_up).inverted()).normalized()


def _deg_dir_from_down(fwd_deg: float, out_deg: float = 0.0) -> Tuple[float, float, float]:
    """Direction starting from straight down (0,0,-1), pitched forward (-Y) by fwd_deg and outward (+X) by out_deg."""
    rf, ro = math.radians(fwd_deg), math.radians(out_deg)
    return (math.sin(ro), -math.sin(rf) * math.cos(ro), -math.cos(rf) * math.cos(ro))


def _deg_dir_from_up(fwd_deg: float, side_deg: float = 0.0) -> Tuple[float, float, float]:
    """Direction starting from straight up (0,0,+1), pitched forward (-Y) by fwd_deg and sideways (+X) by side_deg."""
    rf, rs = math.radians(fwd_deg), math.radians(side_deg)
    return (math.sin(rs), -math.sin(rf) * math.cos(rs), math.cos(rf) * math.cos(rs))


def build_procedural_clip(kind: str, clip_name: str) -> Tuple[bpy.types.Object, int, int]:
    """Generate clean looping T-Pose Humanoid clips: 'walk_stooped', 'mourn_sob', or 'prosecutor_accuse'."""
    bpy.ops.wm.read_factory_settings(use_empty=True)
    scene = bpy.context.scene
    scene.render.fps = 30

    arm_obj, rest_rot3 = build_canonical_tpose_armature()
    action = bpy.data.actions.new(name=clip_name)
    arm_obj.animation_data_create()
    arm_obj.animation_data.action = action

    bpy.context.view_layer.objects.active = arm_obj
    bpy.ops.object.mode_set(mode="POSE")

    UP = (0.0, 0.0, 1.0)
    DOWN = (0.0, 0.0, -1.0)
    FWD = (0.0, -1.0, 0.0)
    L_ARM = (1.0, 0.0, 0.0)
    R_ARM = (-1.0, 0.0, 0.0)

    if kind == "walk_stooped":
        # 60-frame (2.0s) hunched, shuffling slow walk for Salamano & Perez (exact forward knee flexion!)
        f_start, f_end = 1, 60
        prev_quats: Dict[str, Quaternion] = {}

        def sample_walk(phase: float) -> Tuple[Dict[str, Matrix], Vector]:
            s = math.sin(phase)
            c = math.cos(phase)
            bob = -0.016 * abs(s) - 0.055
            sway_x = 0.016 * s

            # Forward thigh swing (+deg = forward -Y); shin trails backward relative to thigh (human knee bend!)
            l_thigh_fwd = 14.0 + 16.0 * s
            r_thigh_fwd = 14.0 - 16.0 * s
            l_knee_bend = 22.0 + 18.0 * max(0.0, -c)
            r_knee_bend = 22.0 + 18.0 * max(0.0, c)
            l_shin_fwd = l_thigh_fwd - l_knee_bend
            r_shin_fwd = r_thigh_fwd - r_knee_bend

            l_arm_fwd = 14.0 - 12.0 * s
            r_arm_fwd = 14.0 + 12.0 * s

            rots = {
                "Hips":          _aim_delta(UP, _deg_dir_from_up(6.0, 1.5 * s), FWD, (math.sin(math.radians(3*s)), -1.0, 0.0)),
                "Spine":         _aim_delta(UP, _deg_dir_from_up(14.0, 0.0), FWD, FWD),
                "Chest":         _aim_delta(UP, _deg_dir_from_up(22.0, 0.0), FWD, FWD),
                "UpperChest":    _aim_delta(UP, _deg_dir_from_up(26.0, 0.0), FWD, FWD),
                "Neck":          _aim_delta(UP, _deg_dir_from_up(18.0, 0.0), FWD, FWD),
                "Head":          _aim_delta(UP, _deg_dir_from_up(8.0 + 2.0 * math.sin(phase * 2.0), 0.0), FWD, FWD),
                "LeftShoulder":  _aim_delta(L_ARM, (0.98, -0.08, -0.14), UP, UP),
                "LeftUpperArm":  _aim_delta(L_ARM, _deg_dir_from_down(l_arm_fwd, 12.0), UP, (1.0, 0.0, 0.0)),
                "LeftLowerArm":  _aim_delta(L_ARM, _deg_dir_from_down(l_arm_fwd + 18.0, 4.0), UP, (1.0, 0.0, 0.0)),
                "LeftHand":      _aim_delta(L_ARM, _deg_dir_from_down(l_arm_fwd + 16.0, 2.0), UP, (1.0, 0.0, 0.0)),
                "RightShoulder": _aim_delta(R_ARM, (-0.98, -0.08, -0.14), UP, UP),
                "RightUpperArm": _aim_delta(R_ARM, _deg_dir_from_down(r_arm_fwd, -12.0), UP, (-1.0, 0.0, 0.0)),
                "RightLowerArm": _aim_delta(R_ARM, _deg_dir_from_down(r_arm_fwd + 18.0, -4.0), UP, (-1.0, 0.0, 0.0)),
                "RightHand":     _aim_delta(R_ARM, _deg_dir_from_down(r_arm_fwd + 16.0, -2.0), UP, (-1.0, 0.0, 0.0)),
                "LeftUpperLeg":  _aim_delta(DOWN, _deg_dir_from_down(l_thigh_fwd, 2.0), FWD, FWD),
                "LeftLowerLeg":  _aim_delta(DOWN, _deg_dir_from_down(l_shin_fwd, 1.0), FWD, FWD),
                "LeftFoot":      _aim_delta(FWD, (0.0, -1.0, -0.06 + 0.08 * c), UP, UP),
                "LeftToes":      _aim_delta(FWD, FWD, UP, UP),
                "RightUpperLeg": _aim_delta(DOWN, _deg_dir_from_down(r_thigh_fwd, -2.0), FWD, FWD),
                "RightLowerLeg": _aim_delta(DOWN, _deg_dir_from_down(r_shin_fwd, -1.0), FWD, FWD),
                "RightFoot":     _aim_delta(FWD, (0.0, -1.0, -0.06 - 0.08 * c), UP, UP),
                "RightToes":     _aim_delta(FWD, FWD, UP, UP),
            }
            hips_pos = Vector((sway_x, 0.0, 0.960 + bob))
            return rots, hips_pos

        min_fz = 1e9
        for k in range(12):
            r_k, hp_k = sample_walk(k / 12.0 * math.tau)
            apply_world_rotations_to_pose(arm_obj, rest_rot3, r_k, hp_k, 1, {})
            bpy.context.view_layer.update()
            min_fz = min(min_fz, measure_lowest_foot_z(arm_obj))
        z_shift = -min_fz

        bpy.data.actions.remove(action)
        action = bpy.data.actions.new(name=clip_name)
        arm_obj.animation_data.action = action

        for f in range(f_start, f_end + 1):
            phase = (f - f_start) / float(f_end - f_start) * math.tau
            rots, hpos = sample_walk(phase)
            apply_world_rotations_to_pose(arm_obj, rest_rot3, rots, hpos + Vector((0.0, 0.0, z_shift)), f, prev_quats)

    elif kind == "mourn_sob":
        # 120-frame (4.0s) seated bowed mourning / quiet sobbing loop (Vigil Perez, elders & Day 11 Salamano)
        # Uses exact 3D aim vectors so thighs extend cleanly FORWARD (-Y, ~88 deg), shins vertical DOWN (-Z),
        # feet grounded at Z=0, torso & head gently bowed forward with slow chest/shoulder sobbing cadence.
        f_start, f_end = 1, 120
        prev_quats = {}

        def sample_sob(phase: float) -> Tuple[Dict[str, Matrix], Vector]:
            breath = math.sin(phase)
            tremble = 0.45 * math.sin(phase * 3.0) + 0.30 * math.sin(phase * 5.0)
            heave = breath * 2.0 + tremble * 1.0

            rots = {
                "Hips":          _aim_delta(UP, _deg_dir_from_up(-2.0, 0.0), FWD, FWD),
                "Spine":         _aim_delta(UP, _deg_dir_from_up(10.0 + 0.5 * heave, 0.0), FWD, FWD),
                "Chest":         _aim_delta(UP, _deg_dir_from_up(18.0 + 0.9 * heave, 0.0), FWD, FWD),
                "UpperChest":    _aim_delta(UP, _deg_dir_from_up(25.0 + 1.2 * heave, 0.0), FWD, FWD),
                "Neck":          _aim_delta(UP, _deg_dir_from_up(34.0 + 0.9 * heave, 0.0), FWD, FWD),
                "Head":          _aim_delta(UP, _deg_dir_from_up(42.0 + 1.3 * heave, 1.5 * math.sin(phase * 2.0)), FWD, FWD),
                # Shoulders gently slumped; forearms angled forward & inward resting clasped above knees/lap
                "LeftShoulder":  _aim_delta(L_ARM, (0.96, -0.18, -0.18 + 0.02 * heave), UP, UP),
                "LeftUpperArm":  _aim_delta(L_ARM, (0.14, -0.46, -0.88), UP, (0.8, 0.4, 0.4)),
                "LeftLowerArm":  _aim_delta(L_ARM, (-0.54, -0.78, -0.30 + 0.015 * heave), UP, UP),
                "LeftHand":      _aim_delta(L_ARM, (-0.58, -0.78, -0.22), UP, UP),
                "RightShoulder": _aim_delta(R_ARM, (-0.96, -0.18, -0.18 + 0.02 * heave), UP, UP),
                "RightUpperArm": _aim_delta(R_ARM, (-0.14, -0.46, -0.88), UP, (-0.8, 0.4, 0.4)),
                "RightLowerArm": _aim_delta(R_ARM, (0.54, -0.78, -0.30 + 0.015 * heave), UP, UP),
                "RightHand":     _aim_delta(R_ARM, (0.58, -0.78, -0.22), UP, UP),
                # Seated legs: thighs cleanly FORWARD (-Y, ~88 deg!), shins vertical DOWN (-Z), feet flat on floor!
                "LeftUpperLeg":  _aim_delta(DOWN, ( 0.08, -0.995, -0.04), FWD, UP),
                "LeftLowerLeg":  _aim_delta(DOWN, ( 0.02, -0.04,  -0.999), FWD, FWD),
                "LeftFoot":      _aim_delta(FWD,  ( 0.05, -0.998, -0.02), UP, UP),
                "LeftToes":      _aim_delta(FWD,  ( 0.05, -0.999,  0.00), UP, UP),
                "RightUpperLeg": _aim_delta(DOWN, (-0.08, -0.995, -0.04), FWD, UP),
                "RightLowerLeg": _aim_delta(DOWN, (-0.02, -0.04,  -0.999), FWD, FWD),
                "RightFoot":     _aim_delta(FWD,  (-0.05, -0.998, -0.02), UP, UP),
                "RightToes":     _aim_delta(FWD,  (-0.05, -0.999,  0.00), UP, UP),
            }
            hips_pos = Vector((0.0, 0.0, 0.520))
            return rots, hips_pos

        r0, hp0 = sample_sob(0.0)
        apply_world_rotations_to_pose(arm_obj, rest_rot3, r0, hp0, 1, {})
        bpy.context.view_layer.update()
        z_shift = -measure_lowest_foot_z(arm_obj)

        bpy.data.actions.remove(action)
        action = bpy.data.actions.new(name=clip_name)
        arm_obj.animation_data.action = action

        for f in range(f_start, f_end + 1):
            phase = (f - f_start) / float(f_end - f_start) * math.tau
            rots, hpos = sample_sob(phase)
            apply_world_rotations_to_pose(arm_obj, rest_rot3, rots, hpos + Vector((0.0, 0.0, z_shift)), f, prev_quats)

    elif kind == "prosecutor_accuse":
        # 120-frame (4.0s) dignified, commanding upright courtroom accusation loop:
        # Feet firmly planted at Z=0, spine upright with intense ~8 deg forward lean,
        # RIGHT arm extended straight forward pointing accusingly at the defendant with emphatic cadence,
        # LEFT hand steady near chest/judicial sash.
        f_start, f_end = 1, 120
        prev_quats = {}

        def sample_accuse(phase: float) -> Tuple[Dict[str, Matrix], Vector]:
            # Rhythmic rhetorical cadence: steady hold -> emphatic jab forward -> dignified hold
            pulse = 0.5 + 0.5 * math.sin(phase)
            jab = math.sin(phase * 2.0) * 0.5 + 0.5 * math.sin(phase)
            lean = 7.5 + 1.8 * pulse
            twist_rad = math.radians(-8.0 - 2.5 * pulse)  # right shoulder turned slightly forward toward defendant
            fwd_tw = (math.sin(twist_rad), -math.cos(twist_rad), 0.0)

            # Right arm extended boldly forward (-Y) at shoulder/chest height pointing accusingly!
            arm_pitch_z = 0.04 + 0.08 * jab
            arm_in_x = 0.14 + 0.04 * pulse

            rots = {
                "Hips":          _aim_delta(UP, _deg_dir_from_up(2.0, 0.0), FWD, (0.04, -1.0, 0.0)),
                "Spine":         _aim_delta(UP, _deg_dir_from_up(lean * 0.55, 0.0), FWD, fwd_tw),
                "Chest":         _aim_delta(UP, _deg_dir_from_up(lean * 0.85, 0.0), FWD, fwd_tw),
                "UpperChest":    _aim_delta(UP, _deg_dir_from_up(lean, 0.0), FWD, fwd_tw),
                "Neck":          _aim_delta(UP, _deg_dir_from_up(4.0, 0.0), FWD, FWD),
                "Head":          _aim_delta(UP, _deg_dir_from_up(2.0 + 2.2 * jab, 0.0), FWD, FWD),
                # Commanding RIGHT accusing arm extended forward (-Y) toward defendant
                "RightShoulder": _aim_delta(R_ARM, (-0.88, -0.44,  0.14 + 0.04 * jab), UP, UP),
                "RightUpperArm": _aim_delta(R_ARM, (arm_in_x * 0.3, -0.98, arm_pitch_z), UP, UP),
                "RightLowerArm": _aim_delta(R_ARM, (arm_in_x,       -0.98, arm_pitch_z + 0.04), UP, UP),
                "RightHand":     _aim_delta(R_ARM, (arm_in_x * 0.8, -0.99, arm_pitch_z + 0.02), UP, UP),
                # Dignified LEFT arm steady at side, forearm folded cleanly across chest/robe
                "LeftShoulder":  _aim_delta(L_ARM, (0.98, -0.10, -0.10), UP, UP),
                "LeftUpperArm":  _aim_delta(L_ARM, (0.20, -0.22, -0.95), UP, (0.9, 0.2, 0.2)),
                "LeftLowerArm":  _aim_delta(L_ARM, (-0.72, -0.62, 0.28 + 0.04 * pulse), UP, UP),
                "LeftHand":      _aim_delta(L_ARM, (-0.78, -0.58, 0.22), UP, UP),
                # Authoritative planted standing stance (feet grounded squarely at Z=0)
                "LeftUpperLeg":  _aim_delta(DOWN, ( 0.05, -0.10, -0.993), FWD, FWD),
                "LeftLowerLeg":  _aim_delta(DOWN, ( 0.03, -0.02, -0.999), FWD, FWD),
                "LeftFoot":      _aim_delta(FWD,  ( 0.06, -0.998, 0.00), UP, UP),
                "LeftToes":      _aim_delta(FWD,  ( 0.06, -0.998, 0.00), UP, UP),
                "RightUpperLeg": _aim_delta(DOWN, (-0.06,  0.08, -0.995), FWD, FWD),
                "RightLowerLeg": _aim_delta(DOWN, (-0.04,  0.04, -0.998), FWD, FWD),
                "RightFoot":     _aim_delta(FWD,  (-0.08, -0.996, 0.00), UP, UP),
                "RightToes":     _aim_delta(FWD,  (-0.08, -0.996, 0.00), UP, UP),
            }
            hips_pos = Vector((0.0, -0.015 * pulse, 0.955))
            return rots, hips_pos

        r0, hp0 = sample_accuse(0.0)
        apply_world_rotations_to_pose(arm_obj, rest_rot3, r0, hp0, 1, {})
        bpy.context.view_layer.update()
        z_shift = -measure_lowest_foot_z(arm_obj)

        bpy.data.actions.remove(action)
        action = bpy.data.actions.new(name=clip_name)
        arm_obj.animation_data.action = action

        for f in range(f_start, f_end + 1):
            phase = (f - f_start) / float(f_end - f_start) * math.tau
            rots, hpos = sample_accuse(phase)
            apply_world_rotations_to_pose(arm_obj, rest_rot3, rots, hpos + Vector((0.0, 0.0, z_shift)), f, prev_quats)
    else:
        raise ValueError(f"Unknown procedural clip kind: {kind}")

    bpy.ops.object.mode_set(mode="OBJECT")
    strip_non_hips_translation_and_scale(action)
    scene.frame_start = f_start
    scene.frame_end = f_end
    return arm_obj, f_start, f_end


def export_motion_fbx(arm_obj: bpy.types.Object, output_path: Path) -> None:
    """Export Armature with EXACT Canonical 1.70m T-Pose as FBX Bind/Rest Pose and clean NLA clip."""
    action = arm_obj.animation_data.action if arm_obj.animation_data else None
    if action is None:
        raise RuntimeError(f"No action on armature for {output_path}")

    # Move action onto an NLA track with extrapolation='HOLD_FORWARD' and park scene at frame 0!
    # At frame 0 (strictly before strip start frame 1), HOLD_FORWARD evaluates to 100% pure Canonical 1.70m T-Pose,
    # guaranteeing Blender writes the EXACT T-Pose as the FBX Bind/Rest Pose, while frames 1..f_end (inclusive!)
    # stay 100% posed without ever snapping back to rest on the final frame.
    for tr in list(arm_obj.animation_data.nla_tracks):
        arm_obj.animation_data.nla_tracks.remove(tr)
    track = arm_obj.animation_data.nla_tracks.new()
    track.name = action.name
    strip = track.strips.new(action.name, int(round(action.frame_range[0])), action)
    strip.name = action.name
    strip.extrapolation = "HOLD_FORWARD"
    arm_obj.animation_data.action = None

    bpy.context.view_layer.objects.active = arm_obj
    bpy.ops.object.mode_set(mode="POSE")
    for pb in arm_obj.pose.bones:
        pb.matrix_basis.identity()
    bpy.ops.object.mode_set(mode="OBJECT")
    bpy.context.scene.frame_set(0)
    bpy.context.view_layer.update()

    bpy.ops.object.select_all(action="DESELECT")
    arm_obj.select_set(True)
    bpy.context.view_layer.objects.active = arm_obj

    output_path.parent.mkdir(parents=True, exist_ok=True)
    bpy.ops.export_scene.fbx(
        filepath=str(output_path),
        use_selection=True,
        global_scale=1.0,
        apply_unit_scale=True,
        apply_scale_options="FBX_SCALE_ALL",
        axis_forward="-Z",
        axis_up="Y",
        object_types={"ARMATURE"},
        add_leaf_bones=False,
        bake_anim=True,
        bake_anim_use_all_bones=False,
        bake_anim_use_all_actions=False,
        bake_anim_use_nla_strips=True,
        bake_anim_force_startend_keying=True,
        bake_anim_simplify_factor=0.0,
    )


def parse_args() -> argparse.Namespace:
    argv = sys.argv[sys.argv.index("--") + 1 :] if "--" in sys.argv else []
    p = argparse.ArgumentParser()
    p.add_argument("--input", type=Path, default=None, help="Source GLB or FBX file")
    p.add_argument("--procedural", choices=["walk_stooped", "mourn_sob", "prosecutor_accuse"], default=None)
    p.add_argument("--output", type=Path, default=None)
    p.add_argument("--clip-name", default=None)
    p.add_argument("--batch-all", action="store_true", help="Convert all 7 Tripo GLBs, clean 3 legacy FBXs, and generate 2 procedural clips")
    return p.parse_args(argv)


def run_batch_all() -> None:
    tools_dir = Path(__file__).resolve().parent
    project_root = tools_dir.parent.parent
    raw_dir = tools_dir / "output" / "shared_motions"
    out_dir = project_root / "Assets" / "_Project" / "Animations" / "SharedMotions"
    out_dir.mkdir(parents=True, exist_ok=True)

    # 1. All 7 Tripo shared motion GLBs
    glb_clips = [
        "Shared_Idle_Stand",
        "Caretaker_Sit_OfferCoffee",
        "Judge_Sit_WipeBrow",
        "Musa_Collapse",
        "Musa_Draw_Knife",
        "Shared_Talk_Restrained",
        "Shared_Walk_Slow",
    ]
    for name in glb_clips:
        src = raw_dir / f"{name}.glb"
        dst = out_dir / f"{name}.fbx"
        arm, f0, f1 = retarget_glb(src, name)
        export_motion_fbx(arm, dst)
        print(f"[T-Pose GLB OK] {src.name} -> {dst.name} | bones={len(arm.data.bones)} frames={f0}..{f1}")

    # 2. Clean & retarget legacy FBXs onto the exact same Canonical 1.70m T-Pose Armature
    fbx_jobs = [
        (raw_dir / "Chaplain_Sit_LookAtHands.fbx", out_dir / "Chaplain_Sit_LookAtHands.fbx", "Chaplain_Sit_LookAtHands"),
        (tools_dir / "output" / "01_Marie" / "motions" / "Marie_Sit_CourtGallery.fbx", out_dir / "Marie_Sit_CourtGallery.fbx", "Marie_Sit_CourtGallery"),
    ]
    for src, dst, name in fbx_jobs:
        if not src.exists():
            print(f"[SKIP] Missing {src}")
            continue
        arm, f0, f1 = retarget_fbx(src, name)
        export_motion_fbx(arm, dst)
        print(f"[T-Pose FBX OK] {src.name} -> {dst.name} | bones={len(arm.data.bones)} frames={f0}..{f1}")

    # 3. Generate clean Canonical T-Pose Humanoid procedural clips (including dignified upright Prosecutor_Accuse_Point)
    for kind, name in (
        ("walk_stooped", "Shared_Walk_Stooped"),
        ("mourn_sob", "Mourn_Sob"),
        ("prosecutor_accuse", "Prosecutor_Accuse_Point"),
    ):
        dst = out_dir / f"{name}.fbx"
        arm, f0, f1 = build_procedural_clip(kind, name)
        export_motion_fbx(arm, dst)
        print(f"[T-Pose PROC OK] {kind} -> {dst.name} | bones={len(arm.data.bones)} frames={f0}..{f1}")


def main() -> None:
    args = parse_args()
    if args.batch_all:
        run_batch_all()
        return

    if args.output is None or args.clip_name is None:
        raise SystemExit("Must pass --batch-all OR (--output and --clip-name with --input/--procedural)")

    if args.procedural:
        arm, f0, f1 = build_procedural_clip(args.procedural, args.clip_name)
    elif args.input:
        if args.input.suffix.lower() in {".glb", ".gltf"}:
            arm, f0, f1 = retarget_glb(args.input, args.clip_name)
        else:
            arm, f0, f1 = retarget_fbx(args.input, args.clip_name)
    else:
        raise SystemExit("Provide either --input or --procedural")

    export_motion_fbx(arm, args.output)
    print(f"[MotionConvert OK] {args.clip_name} -> {args.output} | bones={len(arm.data.bones)} frames={f0}..{f1}")


if __name__ == "__main__":
    main()
