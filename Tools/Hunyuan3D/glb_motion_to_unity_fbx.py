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


def _yaw_fwd(yaw_deg: float) -> Tuple[float, float, float]:
    """Forward (-Y) horizontal vector rotated around +Z by yaw_deg (+ = turn left / right shoulder fwd)."""
    r = math.radians(yaw_deg)
    return (math.sin(r), -math.cos(r), 0.0)


def _ease(u: float, mode: str) -> float:
    u = max(0.0, min(1.0, u))
    if mode == "linear":
        return u
    if mode == "smooth":
        return u * u * (3.0 - 2.0 * u)
    if mode == "ease_in":
        return u * u * u
    if mode == "gravity":
        return u * u
    if mode == "ease_out":
        inv = 1.0 - u
        return 1.0 - inv * inv * inv
    if mode == "snap":
        inv = 1.0 - u
        return 1.0 - inv * inv * inv * inv * inv
    if mode == "overshoot":
        c1 = 1.70158
        c3 = c1 + 1.0
        v = u - 1.0
        return 1.0 + c3 * v * v * v + c1 * v * v
    if mode == "anticipate":
        c1 = 1.4
        c3 = c1 + 1.0
        return c3 * u * u * u - c1 * u * u
    return u * u * (3.0 - 2.0 * u)


def _eval_keys(t: float, keys: List[Tuple[float, float, str]]) -> float:
    """Evaluate piecewise non-linear keyframe track [(t_norm, value, ease_to_here), ...]."""
    if t <= keys[0][0]:
        return keys[0][1]
    if t >= keys[-1][0]:
        return keys[-1][1]
    for i in range(len(keys) - 1):
        t0, v0, _ = keys[i]
        t1, v1, mode = keys[i + 1]
        if t0 <= t <= t1:
            span = max(1e-6, t1 - t0)
            u = (t - t0) / span
            return v0 + (v1 - v0) * _ease(u, mode)
    return keys[-1][1]


def _v_lerp(a: Tuple[float, float, float], b: Tuple[float, float, float], w: float) -> Tuple[float, float, float]:
    return (a[0] + (b[0] - a[0]) * w, a[1] + (b[1] - a[1]) * w, a[2] + (b[2] - a[2]) * w)


def _aim_vec(x: float, y: float, z: float) -> Tuple[float, float, float]:
    v = Vector((x, y, z))
    if v.length < 1e-6:
        return (0.0, -1.0, 0.0)
    v.normalize()
    return (v.x, v.y, v.z)


def build_procedural_clip(kind: str, clip_name: str) -> Tuple[bpy.types.Object, int, int]:
    """Generate clean Canonical 1.70m T-Pose Humanoid clips with weighty non-linear timing."""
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

    def bake_samples(f_start: int, f_end: int, sampler, *, ground_mode: str = "min_loop", clamp_floor: bool = False):
        """Sample clip across [f_start, f_end], ground lowest foot cleanly to Z=0, and keyframe."""
        n_frames = f_end - f_start
        # Measure ground shift
        if ground_mode == "frame1":
            r0, hp0 = sampler(0.0)
            apply_world_rotations_to_pose(arm_obj, rest_rot3, r0, hp0, 1, {})
            bpy.context.view_layer.update()
            z_shift = -measure_lowest_foot_z(arm_obj)
        else:
            min_fz = 1e9
            for k in range(16):
                r_k, hp_k = sampler(k / 16.0)
                apply_world_rotations_to_pose(arm_obj, rest_rot3, r_k, hp_k, 1, {})
                bpy.context.view_layer.update()
                min_fz = min(min_fz, measure_lowest_foot_z(arm_obj))
            z_shift = -min_fz

        nonlocal action
        bpy.data.actions.remove(action)
        action = bpy.data.actions.new(name=clip_name)
        arm_obj.animation_data.action = action

        prev_quats: Dict[str, Quaternion] = {}
        for f in range(f_start, f_end + 1):
            t = (f - f_start) / float(max(1, n_frames))
            rots, hpos = sampler(t)
            target_hips = hpos + Vector((0.0, 0.0, z_shift))
            if clamp_floor:
                apply_world_rotations_to_pose(arm_obj, rest_rot3, rots, target_hips, f, prev_quats)
                bpy.context.view_layer.update()
                fz = measure_lowest_foot_z(arm_obj)
                if fz < 0.0:
                    target_hips = target_hips + Vector((0.0, 0.0, -fz))
                    apply_world_rotations_to_pose(arm_obj, rest_rot3, rots, target_hips, f, prev_quats)
            else:
                apply_world_rotations_to_pose(arm_obj, rest_rot3, rots, target_hips, f, prev_quats)

    if kind == "walk_stooped":
        # 60-frame (2.0s) weighty elderly shuffling walk (Salamano & Perez):
        # Asymmetric stance/swing timing, clear hip drop & lateral sway, spine counter-rotation,
        # bowed shoulder follow-through, strictly forward-bending knees!
        f_start, f_end = 1, 60

        def sample_walk(t: float) -> Tuple[Dict[str, Matrix], Vector]:
            # Non-linear gait phase warp: lingers slightly longer on weighted foot plant
            phase = t * math.tau
            s = math.sin(phase)
            c = math.cos(phase)
            # Weighted foot-plant curve (sharper push-off, slower heavy settle)
            l_swing = max(0.0, math.sin(phase - 0.35)) ** 1.4
            r_swing = max(0.0, math.sin(phase + math.pi - 0.35)) ** 1.4
            # Double-frequency heavy step impact dip (drops deeper just after heel strike)
            step_drop = -0.028 * (0.5 + 0.5 * math.cos(phase * 2.0 - 0.55)) - 0.068
            # Clear lateral weight transfer over planted support leg
            sway_x = 0.032 * math.sin(phase - 0.25)
            # Pelvic roll (drops slightly toward swing leg) & counter-rotation
            hip_roll = -4.2 * math.sin(phase - 0.20)
            hip_yaw = 6.5 * math.sin(phase - 0.10)
            chest_yaw = -5.0 * math.sin(phase - 0.35)  # upper torso counter-rotates with lag!
            # Bowed shoulder follow-through lagging slightly behind footfall
            sh_bob_l = -0.17 - 0.045 * math.sin(phase * 2.0 - 0.90) + 0.025 * s
            sh_bob_r = -0.17 - 0.045 * math.sin(phase * 2.0 - 0.90) - 0.025 * s

            # Forward thigh swing (+deg = forward -Y); shin strictly trails thigh (positive knee bend!)
            l_thigh_fwd = 15.0 + 18.0 * math.sin(phase - 0.15)
            r_thigh_fwd = 15.0 - 18.0 * math.sin(phase - 0.15)
            l_knee_bend = 22.0 + 24.0 * l_swing
            r_knee_bend = 22.0 + 24.0 * r_swing
            l_shin_fwd = l_thigh_fwd - l_knee_bend
            r_shin_fwd = r_thigh_fwd - r_knee_bend

            # Delayed heavy arm swing (trails hips by ~0.35 rad)
            l_arm_fwd = 16.0 - 13.0 * math.sin(phase - 0.40)
            r_arm_fwd = 16.0 + 13.0 * math.sin(phase - 0.40)
            stoop_bob = 2.4 * math.sin(phase * 2.0 - 0.85)

            rots = {
                "Hips":          _aim_delta(UP, _deg_dir_from_up(7.5, hip_roll), FWD, _yaw_fwd(hip_yaw)),
                "Spine":         _aim_delta(UP, _deg_dir_from_up(15.5 + 0.4 * stoop_bob, -hip_roll * 0.4), FWD, _yaw_fwd(hip_yaw * 0.4)),
                "Chest":         _aim_delta(UP, _deg_dir_from_up(24.0 + 0.7 * stoop_bob, -hip_roll * 0.6), FWD, _yaw_fwd(chest_yaw * 0.7)),
                "UpperChest":    _aim_delta(UP, _deg_dir_from_up(28.5 + 1.0 * stoop_bob, 0.0), FWD, _yaw_fwd(chest_yaw)),
                "Neck":          _aim_delta(UP, _deg_dir_from_up(20.0 + 0.6 * stoop_bob, 0.0), FWD, _yaw_fwd(chest_yaw * 0.3)),
                "Head":          _aim_delta(UP, _deg_dir_from_up(10.0 + 1.5 * stoop_bob, -1.5 * s), FWD, FWD),
                "LeftShoulder":  _aim_delta(L_ARM, _aim_vec(0.96, -0.14 - 0.05 * s, sh_bob_l), UP, UP),
                "LeftUpperArm":  _aim_delta(L_ARM, _deg_dir_from_down(l_arm_fwd, 11.0), UP, (1.0, 0.0, 0.0)),
                "LeftLowerArm":  _aim_delta(L_ARM, _deg_dir_from_down(l_arm_fwd + 22.0, 4.0), UP, (1.0, 0.0, 0.0)),
                "LeftHand":      _aim_delta(L_ARM, _deg_dir_from_down(l_arm_fwd + 18.0, 2.0), UP, (1.0, 0.0, 0.0)),
                "RightShoulder": _aim_delta(R_ARM, _aim_vec(-0.96, -0.14 + 0.05 * s, sh_bob_r), UP, UP),
                "RightUpperArm": _aim_delta(R_ARM, _deg_dir_from_down(r_arm_fwd, -11.0), UP, (-1.0, 0.0, 0.0)),
                "RightLowerArm": _aim_delta(R_ARM, _deg_dir_from_down(r_arm_fwd + 22.0, -4.0), UP, (-1.0, 0.0, 0.0)),
                "RightHand":     _aim_delta(R_ARM, _deg_dir_from_down(r_arm_fwd + 18.0, -2.0), UP, (-1.0, 0.0, 0.0)),
                "LeftUpperLeg":  _aim_delta(DOWN, _deg_dir_from_down(l_thigh_fwd, 2.5), FWD, FWD),
                "LeftLowerLeg":  _aim_delta(DOWN, _deg_dir_from_down(l_shin_fwd, 1.0), FWD, FWD),
                "LeftFoot":      _aim_delta(FWD, _aim_vec(0.0, -1.0, -0.05 + 0.14 * l_swing - 0.06 * max(0.0, c)), UP, UP),
                "LeftToes":      _aim_delta(FWD, FWD, UP, UP),
                "RightUpperLeg": _aim_delta(DOWN, _deg_dir_from_down(r_thigh_fwd, -2.5), FWD, FWD),
                "RightLowerLeg": _aim_delta(DOWN, _deg_dir_from_down(r_shin_fwd, -1.0), FWD, FWD),
                "RightFoot":     _aim_delta(FWD, _aim_vec(0.0, -1.0, -0.05 + 0.14 * r_swing - 0.06 * max(0.0, -c)), UP, UP),
                "RightToes":     _aim_delta(FWD, FWD, UP, UP),
            }
            hips_pos = Vector((sway_x, 0.0, 0.960 + step_drop))
            return rots, hips_pos

        bake_samples(f_start, f_end, sample_walk, ground_mode="min_loop")

    elif kind == "mourn_sob":
        # 120-frame (4.0s) seated bowed mourning / quiet sobbing loop (PRESERVED INTACT — forward-bending seated knees!)
        f_start, f_end = 1, 120

        def sample_sob(t: float) -> Tuple[Dict[str, Matrix], Vector]:
            phase = t * math.tau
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

        bake_samples(f_start, f_end, sample_sob, ground_mode="frame1")

    elif kind == "prosecutor_accuse":
        # 120-frame (4.0s) WEIGHTY courtroom accusation loop:
        # Coiled shoulder anticipation -> explosive forward torso lean & rapid pointing arm thrust
        # -> authoritative overshoot/recoil & righteous tremor hold (zero robotic sine waves!).
        f_start, f_end = 1, 120

        # Non-linear dramatic tracks (seamless loop: t=0 == t=1)
        k_thrust = [
            (0.00, 0.10, "linear"),
            (0.16, -0.35, "ease_in"),     # deep coiled anticipation back!
            (0.27, 1.12, "snap"),         # EXPLOSIVE accusing thrust + overshoot!
            (0.36, 0.92, "ease_out"),     # crisp authoritative recoil settle
            (0.54, 0.96, "smooth"),       # tense hold
            (0.60, 1.08, "snap"),         # second rhetorical jab!
            (0.68, 0.94, "ease_out"),     # settle
            (0.80, 0.88, "smooth"),       # sustained glare hold
            (1.00, 0.10, "smooth"),       # weighty recovery to loop start
        ]
        k_forearm_lag = [
            (0.00, 0.08, "linear"),
            (0.18, -0.40, "ease_in"),     # forearm lags coil by ~2 frames
            (0.30, 1.16, "snap"),         # whip-snaps straight slightly AFTER shoulder!
            (0.39, 0.94, "ease_out"),
            (0.56, 0.96, "smooth"),
            (0.62, 1.10, "snap"),
            (0.71, 0.95, "ease_out"),
            (0.82, 0.88, "smooth"),
            (1.00, 0.08, "smooth"),
        ]
        k_lean = [
            (0.00, 3.0, "linear"),
            (0.15, -3.5, "ease_in"),      # draws chest back before striking
            (0.28, 15.0, "snap"),         # fierce forward torso drive!
            (0.38, 11.2, "ease_out"),     # authoritative settle
            (0.58, 13.5, "snap"),         # emphatic emphasis
            (0.70, 11.0, "ease_out"),
            (0.82, 10.2, "smooth"),
            (1.00, 3.0, "smooth"),
        ]
        k_yaw = [
            (0.00, -4.0, "linear"),
            (0.16, -18.0, "ease_in"),     # right shoulder coils far back
            (0.27, 16.0, "snap"),         # right shoulder whips hard forward toward defendant!
            (0.37, 11.0, "ease_out"),
            (0.60, 14.0, "snap"),
            (0.78, 10.0, "smooth"),
            (1.00, -4.0, "smooth"),
        ]

        def sample_accuse(t: float) -> Tuple[Dict[str, Matrix], Vector]:
            th = _eval_keys(t, k_thrust)
            fa = _eval_keys(t, k_forearm_lag)
            lean = _eval_keys(t, k_lean)
            yaw = _eval_keys(t, k_yaw)
            # Subtle righteous indignation micro-tremor ONLY during peak accusing hold (0.34..0.78)
            hold_env = max(0.0, min(1.0, (t - 0.30) * 8.0)) * max(0.0, min(1.0, (0.82 - t) * 8.0))
            tremor = hold_env * (0.018 * math.sin(t * math.tau * 9.0) + 0.010 * math.sin(t * math.tau * 15.0))

            # Pelvic weight shift forward onto left foot during thrust, back onto right during coil
            hip_y = -0.042 * th
            hip_x = 0.026 * th
            hip_z = 0.955 - 0.022 * max(0.0, -th) - 0.018 * max(0.0, th)
            hip_yaw = yaw * 0.35

            # Right arm interpolates from coiled-at-chest (th < 0) to razor-straight accusing thrust (th ~ 1)
            th01 = max(0.0, min(1.2, (th + 0.35) / 1.45))
            fa01 = max(0.0, min(1.2, (fa + 0.40) / 1.50))
            r_sh_dir = _aim_vec(-0.92 + 0.16 * th01, 0.34 - 0.82 * th01, -0.08 + 0.24 * th01)
            r_ua_dir = _aim_vec(-0.60 + 0.72 * th01, 0.20 - 1.18 * th01, -0.78 + 0.90 * th01 + tremor)
            r_la_dir = _aim_vec(0.45 - 0.31 * fa01, -0.45 - 0.54 * fa01, 0.46 - 0.34 * fa01 + tremor * 1.4)
            r_hd_dir = _aim_vec(0.32 - 0.20 * fa01, -0.58 - 0.41 * fa01, 0.38 - 0.28 * fa01 + tremor * 1.8)

            # Left arm counter-balances crisply against judicial robe/sash
            l_la_z = 0.22 + 0.16 * th01

            rots = {
                "Hips":          _aim_delta(UP, _deg_dir_from_up(2.5 + 0.25 * lean, 1.8 * th), FWD, _yaw_fwd(hip_yaw)),
                "Spine":         _aim_delta(UP, _deg_dir_from_up(lean * 0.55, 0.8 * th), FWD, _yaw_fwd(yaw * 0.55)),
                "Chest":         _aim_delta(UP, _deg_dir_from_up(lean * 0.85, 0.5 * th), FWD, _yaw_fwd(yaw * 0.85)),
                "UpperChest":    _aim_delta(UP, _deg_dir_from_up(lean, 0.0), FWD, _yaw_fwd(yaw)),
                "Neck":          _aim_delta(UP, _deg_dir_from_up(max(0.0, lean * 0.35), 0.0), FWD, _yaw_fwd(yaw * 0.2)),
                "Head":          _aim_delta(UP, _deg_dir_from_up(2.0 + 3.5 * th01 + 35.0 * tremor, -1.5 * th), FWD, FWD),
                "RightShoulder": _aim_delta(R_ARM, r_sh_dir, UP, UP),
                "RightUpperArm": _aim_delta(R_ARM, r_ua_dir, UP, UP),
                "RightLowerArm": _aim_delta(R_ARM, r_la_dir, UP, UP),
                "RightHand":     _aim_delta(R_ARM, r_hd_dir, UP, UP),
                "LeftShoulder":  _aim_delta(L_ARM, _aim_vec(0.96, -0.06 + 0.14 * th01, -0.10 - 0.04 * th01), UP, UP),
                "LeftUpperArm":  _aim_delta(L_ARM, _aim_vec(0.24 + 0.08 * th01, -0.22 + 0.10 * th01, -0.94), UP, (0.9, 0.2, 0.2)),
                "LeftLowerArm":  _aim_delta(L_ARM, _aim_vec(-0.74, -0.60, l_la_z), UP, UP),
                "LeftHand":      _aim_delta(L_ARM, _aim_vec(-0.80, -0.56, l_la_z - 0.04), UP, UP),
                # Planted courtroom stance absorbing forward lunge
                "LeftUpperLeg":  _aim_delta(DOWN, _deg_dir_from_down(8.0 + 6.0 * max(0.0, th), 3.0), FWD, FWD),
                "LeftLowerLeg":  _aim_delta(DOWN, _deg_dir_from_down(-3.0 - 4.0 * max(0.0, th), 1.5), FWD, FWD),
                "LeftFoot":      _aim_delta(FWD,  (0.06, -0.998, 0.00), UP, UP),
                "LeftToes":      _aim_delta(FWD,  (0.06, -0.998, 0.00), UP, UP),
                "RightUpperLeg": _aim_delta(DOWN, _deg_dir_from_down(-6.0 + 4.0 * max(0.0, -th), -4.0), FWD, FWD),
                "RightLowerLeg": _aim_delta(DOWN, _deg_dir_from_down(-10.0 - 4.0 * max(0.0, th), -2.0), FWD, FWD),
                "RightFoot":     _aim_delta(FWD,  (-0.08, -0.996, 0.00), UP, UP),
                "RightToes":     _aim_delta(FWD,  (-0.08, -0.996, 0.00), UP, UP),
            }
            hips_pos = Vector((hip_x, hip_y, hip_z))
            return rots, hips_pos

        bake_samples(f_start, f_end, sample_accuse, ground_mode="min_loop")

    elif kind == "musa_draw_knife":
        # 90-frame (3.0s) WEIGHTY defensive knife draw & poised glare:
        # Slight defensive knee/hip drop anticipation -> sharp snapping right forearm whip
        # drawing knife forward -> taut poised glare.
        f_start, f_end = 1, 90

        k_crouch = [
            (0.00, 0.20, "linear"),
            (0.18, 1.00, "ease_in"),      # defensive knee/hip drop anticipation!
            (0.30, 0.82, "snap"),         # explosive upward/forward drive on whip
            (0.42, 0.90, "ease_out"),     # settles into low taut combat crouch
            (0.78, 0.85, "smooth"),       # poised glare hold
            (1.00, 0.20, "smooth"),
        ]
        k_draw = [
            (0.00, 0.00, "linear"),
            (0.19, -0.55, "ease_in"),     # right hand snaps back to hip sheath!
            (0.31, 1.15, "snap"),         # SHARP snapping right forearm whip forward!
            (0.41, 0.94, "ease_out"),     # crisp overshoot settle into guard
            (0.78, 0.96, "smooth"),       # taut poised blade glare
            (1.00, 0.00, "smooth"),
        ]
        k_whip_lag = [
            (0.00, 0.00, "linear"),
            (0.21, -0.60, "ease_in"),     # forearm lags sheath coil by ~2 frames
            (0.33, 1.20, "snap"),         # whips blade tip into sunlight with snap!
            (0.43, 0.95, "ease_out"),
            (0.78, 0.96, "smooth"),
            (1.00, 0.00, "smooth"),
        ]
        k_yaw = [
            (0.00, -4.0, "linear"),
            (0.19, -22.0, "ease_in"),     # right hip/shoulder coils back toward sheath
            (0.31, 18.0, "snap"),         # whips forward into lethal stance
            (0.42, 12.0, "ease_out"),
            (0.78, 10.0, "smooth"),
            (1.00, -4.0, "smooth"),
        ]

        def sample_draw(t: float) -> Tuple[Dict[str, Matrix], Vector]:
            cr = _eval_keys(t, k_crouch)
            dr = _eval_keys(t, k_draw)
            wh = _eval_keys(t, k_whip_lag)
            yaw = _eval_keys(t, k_yaw)

            # Subtle taut breathing weight shift during poised glare (0.42..0.78)
            glare_env = max(0.0, min(1.0, (t - 0.38) * 10.0)) * max(0.0, min(1.0, (0.82 - t) * 10.0))
            glare_sway = glare_env * 0.018 * math.sin(t * math.tau * 2.0)

            hip_drop = -0.095 * cr
            hip_x = -0.025 * max(0.0, -dr) + 0.020 * max(0.0, dr) + glare_sway
            hip_y = 0.035 * max(0.0, -dr) - 0.040 * max(0.0, dr)

            # Right arm: sheath coil (dr < 0) -> snapping forward knife guard (dr ~ 1)
            if dr < 0.0:
                u = min(1.0, -dr / 0.55)
                r_ua = _v_lerp((-0.26, -0.18, -0.95), (-0.42, 0.44, -0.79), u)
            else:
                u = min(1.15, dr)
                r_ua = _v_lerp((-0.26, -0.18, -0.95), (-0.18, -0.82, -0.54 + 0.14 * u), min(1.0, u))

            if wh < 0.0:
                u = min(1.0, -wh / 0.60)
                r_la = _v_lerp((0.05, -0.45, -0.89), (0.30, -0.32, -0.90), u)
                r_hd = _v_lerp((0.05, -0.55, -0.83), (0.36, -0.44, -0.82), u)
            else:
                u = min(1.2, wh)
                r_la = _v_lerp((0.05, -0.45, -0.89), (0.14, -0.96, 0.16 + 0.08 * (u - 1.0)), min(1.0, u))
                r_hd = _v_lerp((0.05, -0.55, -0.83), (0.10, -0.97, 0.22 + 0.10 * (u - 1.0)), min(1.0, u))

            # Left arm raises into defensive counter-guard
            g = max(0.0, min(1.0, cr))
            l_ua = _aim_vec(0.32 + 0.10 * g, -0.22 - 0.32 * g, -0.92 + 0.24 * g)
            l_la = _aim_vec(-0.44 - 0.16 * g, -0.72 - 0.16 * g, 0.08 + 0.34 * g)

            # Athletic flexed knees (strictly forward-bending!)
            l_thigh_f = 12.0 + 18.0 * cr
            r_thigh_f = 4.0 + 14.0 * cr
            l_knee = 16.0 + 26.0 * cr
            r_knee = 14.0 + 24.0 * cr

            rots = {
                "Hips":          _aim_delta(UP, _deg_dir_from_up(6.0 * cr, -2.5 * max(0.0, -dr)), FWD, _yaw_fwd(yaw * 0.45)),
                "Spine":         _aim_delta(UP, _deg_dir_from_up(9.0 * cr, 0.0), FWD, _yaw_fwd(yaw * 0.65)),
                "Chest":         _aim_delta(UP, _deg_dir_from_up(14.0 * cr, 0.0), FWD, _yaw_fwd(yaw * 0.90)),
                "UpperChest":    _aim_delta(UP, _deg_dir_from_up(16.0 * cr, 0.0), FWD, _yaw_fwd(yaw)),
                "Neck":          _aim_delta(UP, _deg_dir_from_up(8.0 * cr, 0.0), FWD, _yaw_fwd(yaw * 0.2)),
                "Head":          _aim_delta(UP, _deg_dir_from_up(-2.0 + 4.0 * cr, 0.0), FWD, FWD),
                "RightShoulder": _aim_delta(R_ARM, _aim_vec(-0.92, -0.24 * dr, -0.06 + 0.12 * max(0.0, dr)), UP, UP),
                "RightUpperArm": _aim_delta(R_ARM, _aim_vec(*r_ua), UP, UP),
                "RightLowerArm": _aim_delta(R_ARM, _aim_vec(*r_la), UP, UP),
                "RightHand":     _aim_delta(R_ARM, _aim_vec(*r_hd), UP, UP),
                "LeftShoulder":  _aim_delta(L_ARM, _aim_vec(0.95, -0.18 * g, 0.04 * g), UP, UP),
                "LeftUpperArm":  _aim_delta(L_ARM, l_ua, UP, UP),
                "LeftLowerArm":  _aim_delta(L_ARM, l_la, UP, UP),
                "LeftHand":      _aim_delta(L_ARM, l_la, UP, UP),
                "LeftUpperLeg":  _aim_delta(DOWN, _deg_dir_from_down(l_thigh_f, 7.0), FWD, FWD),
                "LeftLowerLeg":  _aim_delta(DOWN, _deg_dir_from_down(l_thigh_f - l_knee, 4.0), FWD, FWD),
                "LeftFoot":      _aim_delta(FWD,  (0.10, -0.994, 0.0), UP, UP),
                "LeftToes":      _aim_delta(FWD,  (0.10, -0.994, 0.0), UP, UP),
                "RightUpperLeg": _aim_delta(DOWN, _deg_dir_from_down(r_thigh_f, -9.0), FWD, FWD),
                "RightLowerLeg": _aim_delta(DOWN, _deg_dir_from_down(r_thigh_f - r_knee, -5.0), FWD, FWD),
                "RightFoot":     _aim_delta(FWD,  (-0.14, -0.990, 0.0), UP, UP),
                "RightToes":     _aim_delta(FWD,  (-0.14, -0.990, 0.0), UP, UP),
            }
            hips_pos = Vector((hip_x, hip_y, 0.960 + hip_drop))
            return rots, hips_pos

        bake_samples(f_start, f_end, sample_draw, ground_mode="min_loop")

    elif kind == "musa_collapse":
        # 75-frame (2.5s) NON-LOOPING violent beach gunshot collapse:
        # Violent chest-impact snap backward -> asymmetric knee buckle -> accelerating gravity drop
        # onto sand (HipsZ ~ 0.12) with subtle heavy ground settle bounce!
        f_start, f_end = 1, 75

        k_hips_z = [
            (0.00, 0.955, "linear"),
            (0.14, 0.920, "snap"),        # jolt back on bullet strike
            (0.32, 0.600, "gravity"),     # asymmetric knees buckle sharply
            (0.62, 0.115, "gravity"),     # accelerating gravity drop onto sand!
            (0.71, 0.148, "ease_out"),    # heavy ground settle bounce
            (0.80, 0.120, "ease_in"),     # final heavy settle on sand (~0.12m!)
            (1.00, 0.120, "linear"),
        ]
        k_hips_y = [
            (0.00, 0.00, "linear"),
            (0.14, 0.10, "snap"),         # violent backward impact jolt (+Y = backward)
            (0.34, 0.24, "ease_out"),
            (0.62, 0.56, "gravity"),      # falls backward onto beach sand
            (0.80, 0.60, "ease_out"),
            (1.00, 0.60, "linear"),
        ]
        k_hips_x = [
            (0.00, 0.00, "linear"),
            (0.32, -0.06, "ease_in"),     # twists slightly to right side as left knee buckles
            (0.62, -0.14, "gravity"),
            (0.80, -0.15, "ease_out"),
            (1.00, -0.15, "linear"),
        ]
        # Back-pitch angle of torso from UP (0 = upright, -86 = flat on back on sand!)
        k_torso_back = [
            (0.00, 4.0, "linear"),
            (0.12, -26.0, "snap"),        # violent chest-impact snap backward!
            (0.30, -34.0, "ease_out"),    # staggered reel backward
            (0.62, -84.0, "gravity"),     # slams flat onto sand
            (0.71, -78.0, "ease_out"),    # subtle torso rebound off sand
            (0.80, -85.0, "ease_in"),     # dead weight settle
            (1.00, -85.0, "linear"),
        ]
        k_head_back = [
            (0.00, 2.0, "linear"),
            (0.15, -36.0, "snap"),        # head whips back 2 frames after chest strike
            (0.34, -42.0, "ease_out"),
            (0.66, -86.0, "gravity"),     # head hits sand slightly AFTER torso!
            (0.75, -78.0, "ease_out"),    # small head bounce
            (0.84, -84.0, "ease_in"),
            (1.00, -84.0, "linear"),
        ]
        k_l_knee = [
            (0.00, 8.0, "linear"),
            (0.16, 22.0, "snap"),
            (0.34, 88.0, "ease_in"),      # left knee buckles first!
            (0.64, 46.0, "ease_out"),     # left knee arched slightly above sand, foot resting flat at Z>=0!
            (0.82, 42.0, "ease_out"),
            (1.00, 42.0, "linear"),
        ]
        k_r_knee = [
            (0.00, 6.0, "linear"),
            (0.20, 16.0, "ease_in"),
            (0.38, 64.0, "ease_in"),      # right knee buckles asynchronously after left
            (0.64, 14.0, "ease_out"),     # right leg extended loosely flat along sand (Z>=0)
            (0.82, 12.0, "ease_out"),
            (1.00, 12.0, "linear"),
        ]
        k_arm_fling = [
            (0.00, 0.00, "linear"),
            (0.16, 1.00, "snap"),         # arms fling wide/up in chest impact shock
            (0.40, 0.72, "ease_out"),
            (0.66, 0.05, "gravity"),      # arms drop heavily to sand with lag
            (0.75, 0.16, "ease_out"),     # subtle sand flop bounce
            (0.84, 0.04, "ease_in"),
            (1.00, 0.04, "linear"),
        ]

        def sample_collapse(t: float) -> Tuple[Dict[str, Matrix], Vector]:
            hz = _eval_keys(t, k_hips_z)
            hy = _eval_keys(t, k_hips_y)
            hx = _eval_keys(t, k_hips_x)
            tb = _eval_keys(t, k_torso_back)
            hb = _eval_keys(t, k_head_back)
            lk = _eval_keys(t, k_l_knee)
            rk = _eval_keys(t, k_r_knee)
            af = _eval_keys(t, k_arm_fling)
            fall01 = max(0.0, min(1.0, (t - 0.16) / 0.46))
            fall_s = _ease(fall01, "smooth")

            twist = -18.0 * fall_s
            side_roll = -10.0 * fall_s

            # Thighs rotate from vertical DOWN (0 deg) to resting supine on sand:
            # left thigh arches slightly UP (+104 deg) so bent knee rises off sand and foot plants at Z~0;
            # right thigh extends flat (+96 deg) so shin & heel lie naturally on the sand surface (Z~0)!
            l_thigh_f = 6.0 + 98.0 * fall_s
            r_thigh_f = 4.0 + 92.0 * fall_s
            l_shin_f = l_thigh_f - lk
            r_shin_f = r_thigh_f - rk

            # Arms: upright ready -> shock fling wide/up -> limp sprawl flat on sand (+Z near 0)
            l_ua_x = 0.30 + 0.62 * max(af, fall_s)
            l_ua_y = -0.18 + 0.48 * fall_s - 0.15 * af
            l_ua_z = -0.92 + 1.18 * af * (1.0 - 0.75 * fall_s) + 0.88 * fall_s
            r_ua_x = -0.30 - 0.60 * max(af, fall_s)
            r_ua_y = -0.25 + 0.56 * fall_s
            r_ua_z = -0.88 + 1.15 * af * (1.0 - 0.75 * fall_s) + 0.85 * fall_s

            # Forearms settle flat on sand when fallen (z slightly positive so hands never clip below Z=0)
            l_la = _aim_vec(0.74 + 0.20 * fall_s, -0.45 + 0.82 * fall_s, -0.35 + 0.75 * af * (1.0 - fall_s) + 0.38 * fall_s)
            r_la = _aim_vec(-0.68 - 0.22 * fall_s, -0.52 + 0.74 * fall_s, -0.30 + 0.70 * af * (1.0 - fall_s) + 0.34 * fall_s)

            # Up-axis for spine when supine: when tb -> -85 deg, spine points along +Y (backward) and chest faces +Z (skyward)
            chest_face_up = _aim_vec(math.sin(math.radians(twist)), -math.cos(math.radians(tb)), -math.sin(math.radians(tb)))

            rots = {
                "Hips":          _aim_delta(UP, _deg_dir_from_up(tb * 0.82, side_roll), FWD, chest_face_up),
                "Spine":         _aim_delta(UP, _deg_dir_from_up(tb * 0.92, side_roll * 0.8), FWD, chest_face_up),
                "Chest":         _aim_delta(UP, _deg_dir_from_up(tb, side_roll * 0.6), FWD, chest_face_up),
                "UpperChest":    _aim_delta(UP, _deg_dir_from_up(tb * 1.02, side_roll * 0.4), FWD, chest_face_up),
                "Neck":          _aim_delta(UP, _deg_dir_from_up(0.5 * (tb + hb), side_roll * 0.5), FWD, chest_face_up),
                "Head":          _aim_delta(UP, _deg_dir_from_up(hb, side_roll * 1.4), FWD, _aim_vec(-0.35 * fall_s, -math.cos(math.radians(hb)), -math.sin(math.radians(hb)))),
                "LeftShoulder":  _aim_delta(L_ARM, _aim_vec(0.95, 0.22 * fall_s, 0.14 * af), UP, UP),
                "LeftUpperArm":  _aim_delta(L_ARM, _aim_vec(l_ua_x, l_ua_y, l_ua_z), UP, UP),
                "LeftLowerArm":  _aim_delta(L_ARM, l_la, UP, UP),
                "LeftHand":      _aim_delta(L_ARM, l_la, UP, UP),
                "RightShoulder": _aim_delta(R_ARM, _aim_vec(-0.95, 0.25 * fall_s, 0.14 * af), UP, UP),
                "RightUpperArm": _aim_delta(R_ARM, _aim_vec(r_ua_x, r_ua_y, r_ua_z), UP, UP),
                "RightLowerArm": _aim_delta(R_ARM, r_la, UP, UP),
                "RightHand":     _aim_delta(R_ARM, r_la, UP, UP),
                "LeftUpperLeg":  _aim_delta(DOWN, _deg_dir_from_down(l_thigh_f, 12.0 * fall_s + 3.0), FWD, chest_face_up),
                "LeftLowerLeg":  _aim_delta(DOWN, _deg_dir_from_down(l_shin_f, 8.0 * fall_s + 1.0), FWD, chest_face_up),
                "LeftFoot":      _aim_delta(FWD,  _aim_vec(0.18 * fall_s, -0.95 + 0.35 * fall_s, -0.04 + 0.30 * fall_s), UP, UP),
                "LeftToes":      _aim_delta(FWD,  _aim_vec(0.18 * fall_s, -0.95 + 0.35 * fall_s, -0.02 + 0.28 * fall_s), UP, UP),
                "RightUpperLeg": _aim_delta(DOWN, _deg_dir_from_down(r_thigh_f, -15.0 * fall_s - 4.0), FWD, chest_face_up),
                "RightLowerLeg": _aim_delta(DOWN, _deg_dir_from_down(r_shin_f, -10.0 * fall_s - 2.0), FWD, chest_face_up),
                "RightFoot":     _aim_delta(FWD,  _aim_vec(-0.22 * fall_s, -0.95 + 0.40 * fall_s, -0.04 + 0.28 * fall_s), UP, UP),
                "RightToes":     _aim_delta(FWD,  _aim_vec(-0.22 * fall_s, -0.95 + 0.40 * fall_s, -0.02 + 0.26 * fall_s), UP, UP),
            }
            hips_pos = Vector((hx, hy, hz))
            return rots, hips_pos

        bake_samples(f_start, f_end, sample_collapse, ground_mode="frame1", clamp_floor=True)

    elif kind == "talk_restrained":
        # 120-frame (4.0s) organic restrained conversation loop:
        # Asymmetric weight shift between hips, subtle torso counter-twist, deliberate paused hand gestures!
        f_start, f_end = 1, 120

        k_weight = [
            (0.00, 0.00, "linear"),
            (0.18, 0.85, "smooth"),       # settles onto left hip
            (0.42, 0.80, "smooth"),       # quiet attentive hold
            (0.62, -0.75, "smooth"),      # shifts naturally onto right hip
            (0.84, -0.65, "smooth"),      # brief pause
            (1.00, 0.00, "smooth"),
        ]
        k_r_gest = [
            (0.00, 0.05, "linear"),
            (0.10, 0.00, "smooth"),
            (0.22, 1.00, "ease_out"),     # deliberate right-hand explanatory rise
            (0.33, 0.92, "smooth"),       # meaningful pause holding point
            (0.46, 0.06, "ease_in"),      # lowers calmly during listening beat
            (0.66, 0.08, "smooth"),       # quiet pause
            (0.75, 0.55, "ease_out"),     # smaller secondary accent
            (0.86, 0.10, "smooth"),
            (1.00, 0.05, "smooth"),
        ]
        k_l_gest = [
            (0.00, 0.05, "linear"),
            (0.48, 0.05, "smooth"),       # stays quiet while right hand speaks
            (0.60, 0.88, "ease_out"),     # left hand rises for counter-phrase
            (0.72, 0.78, "smooth"),       # deliberate pause
            (0.88, 0.08, "ease_in"),
            (1.00, 0.05, "smooth"),
        ]
        k_nod = [
            (0.00, 1.0, "linear"),
            (0.24, 5.5, "smooth"),        # subtle emphasis nod with right gesture
            (0.38, -1.5, "smooth"),       # attentive listen lift
            (0.48, 6.5, "ease_out"),      # thoughtful understanding nod
            (0.58, 0.5, "smooth"),
            (0.72, 4.5, "smooth"),
            (1.00, 1.0, "smooth"),
        ]

        def sample_talk(t: float) -> Tuple[Dict[str, Matrix], Vector]:
            w = _eval_keys(t, k_weight)
            rg = _eval_keys(t, k_r_gest)
            lg = _eval_keys(t, k_l_gest)
            nod = _eval_keys(t, k_nod)
            breath = math.sin(t * math.tau * 2.0)

            hip_x = 0.032 * w
            hip_z = 0.955 - 0.012 * abs(w) + 0.004 * breath
            # Subtle spine counter-twist opposite to speaking gesture
            chest_yaw = -6.0 * w + 5.5 * rg - 5.0 * lg
            chest_tilt = -2.8 * w

            r_ua = _aim_vec(-0.22 - 0.08 * rg, -0.14 - 0.34 * rg, -0.96 + 0.24 * rg)
            r_la = _aim_vec(0.16 + 0.14 * rg, -0.42 - 0.52 * rg, -0.78 + 1.08 * rg)
            r_hd = _aim_vec(0.12 + 0.18 * rg, -0.52 - 0.44 * rg, -0.72 + 1.06 * rg)

            l_ua = _aim_vec(0.22 + 0.08 * lg, -0.14 - 0.30 * lg, -0.96 + 0.20 * lg)
            l_la = _aim_vec(-0.16 - 0.14 * lg, -0.40 - 0.50 * lg, -0.80 + 1.02 * lg)
            l_hd = _aim_vec(-0.12 - 0.16 * lg, -0.50 - 0.44 * lg, -0.74 + 1.00 * lg)

            # Free leg softens knee slightly while weight rests on support leg
            l_knee = 6.0 + 10.0 * max(0.0, -w)
            r_knee = 6.0 + 10.0 * max(0.0, w)

            rots = {
                "Hips":          _aim_delta(UP, _deg_dir_from_up(1.5, 2.5 * w), FWD, _yaw_fwd(3.0 * w)),
                "Spine":         _aim_delta(UP, _deg_dir_from_up(2.5 + 0.6 * breath, chest_tilt * 0.5), FWD, _yaw_fwd(chest_yaw * 0.4)),
                "Chest":         _aim_delta(UP, _deg_dir_from_up(3.5 + 0.9 * breath, chest_tilt), FWD, _yaw_fwd(chest_yaw * 0.8)),
                "UpperChest":    _aim_delta(UP, _deg_dir_from_up(4.0 + 1.0 * breath, chest_tilt * 0.6), FWD, _yaw_fwd(chest_yaw)),
                "Neck":          _aim_delta(UP, _deg_dir_from_up(3.0 + 0.4 * nod, -1.5 * w), FWD, _yaw_fwd(chest_yaw * 0.25)),
                "Head":          _aim_delta(UP, _deg_dir_from_up(nod, -3.5 * w), FWD, _yaw_fwd(-2.0 * w)),
                "RightShoulder": _aim_delta(R_ARM, _aim_vec(-0.98, -0.10 * rg, -0.08 + 0.10 * rg), UP, UP),
                "RightUpperArm": _aim_delta(R_ARM, r_ua, UP, UP),
                "RightLowerArm": _aim_delta(R_ARM, r_la, UP, UP),
                "RightHand":     _aim_delta(R_ARM, r_hd, UP, UP),
                "LeftShoulder":  _aim_delta(L_ARM, _aim_vec(0.98, -0.10 * lg, -0.08 + 0.10 * lg), UP, UP),
                "LeftUpperArm":  _aim_delta(L_ARM, l_ua, UP, UP),
                "LeftLowerArm":  _aim_delta(L_ARM, l_la, UP, UP),
                "LeftHand":      _aim_delta(L_ARM, l_hd, UP, UP),
                "LeftUpperLeg":  _aim_delta(DOWN, _deg_dir_from_down(2.0 + 0.5 * l_knee, 3.0), FWD, FWD),
                "LeftLowerLeg":  _aim_delta(DOWN, _deg_dir_from_down(2.0 - 0.5 * l_knee, 1.5), FWD, FWD),
                "LeftFoot":      _aim_delta(FWD,  (0.06, -0.998, 0.0), UP, UP),
                "LeftToes":      _aim_delta(FWD,  (0.06, -0.998, 0.0), UP, UP),
                "RightUpperLeg": _aim_delta(DOWN, _deg_dir_from_down(2.0 + 0.5 * r_knee, -3.0), FWD, FWD),
                "RightLowerLeg": _aim_delta(DOWN, _deg_dir_from_down(2.0 - 0.5 * r_knee, -1.5), FWD, FWD),
                "RightFoot":     _aim_delta(FWD,  (-0.06, -0.998, 0.0), UP, UP),
                "RightToes":     _aim_delta(FWD,  (-0.06, -0.998, 0.0), UP, UP),
            }
            hips_pos = Vector((hip_x, 0.0, hip_z))
            return rots, hips_pos

        bake_samples(f_start, f_end, sample_talk, ground_mode="min_loop")

    elif kind == "chaplain_recoil_stagger":
        # NEW 64-frame (2.13s) NON-LOOPING Prison Climax collar-grab recoil & stagger:
        # Sharp backward flinch -> half-step stagger back -> forearms rise defensively guarding
        # chest/cross -> head recoils and settles sorrowfully bowed.
        f_start, f_end = 1, 64

        k_flinch = [
            (0.00, 0.00, "linear"),
            (0.11, -0.25, "snap"),        # brief tug forward by Meursault grabbing collar
            (0.26, 1.12, "snap"),         # EXPLOSIVE backward flinch!
            (0.46, 0.55, "ease_out"),     # catching balance mid-stagger
            (0.70, 0.15, "smooth"),       # settles upright-shaken
            (1.00, 0.08, "smooth"),
        ]
        k_step_back = [
            (0.00, 0.00, "linear"),
            (0.11, -0.04, "snap"),        # pulled slightly forward
            (0.28, 0.16, "snap"),         # lurches backward
            (0.54, 0.30, "ease_out"),     # stumbles half-step back
            (0.74, 0.28, "smooth"),       # stabilizes on staggered feet
            (1.00, 0.28, "linear"),
        ]
        k_guard_arms = [
            (0.00, 0.15, "linear"),
            (0.24, 1.15, "snap"),         # forearms snap defensively up over chest/cross!
            (0.42, 0.95, "ease_out"),
            (0.72, 0.68, "smooth"),       # hands stay clasped guarding pectoral cross
            (1.00, 0.62, "smooth"),
        ]
        k_head_pitch = [
            (0.00, 4.0, "linear"),
            (0.12, -4.0, "snap"),
            (0.28, -22.0, "snap"),        # sharp head recoil back!
            (0.54, 4.0, "ease_out"),      # recovers gaze
            (0.80, 20.0, "smooth"),       # settles sorrowfully bowed
            (1.00, 22.0, "smooth"),
        ]
        k_r_step_lift = [
            (0.00, 0.0, "linear"),
            (0.22, 0.0, "linear"),
            (0.36, 1.0, "ease_out"),      # right foot lifts to catch stagger step back
            (0.52, 0.0, "ease_in"),       # plants firmly behind!
            (1.00, 0.0, "linear"),
        ]

        def sample_stagger(t: float) -> Tuple[Dict[str, Matrix], Vector]:
            fl = _eval_keys(t, k_flinch)
            sb = _eval_keys(t, k_step_back)
            ga = _eval_keys(t, k_guard_arms)
            hp = _eval_keys(t, k_head_pitch)
            rl = _eval_keys(t, k_r_step_lift)

            stagger_done = _ease(max(0.0, min(1.0, (t - 0.22) / 0.36)), "smooth")
            hip_drop = -0.055 * max(0.0, fl) - 0.025 * stagger_done
            hip_x = -0.045 * stagger_done

            # Torso snaps back during flinch, then bows humbly forward at end
            end_bow = _ease(max(0.0, min(1.0, (t - 0.56) / 0.36)), "smooth")
            torso_pitch = -18.0 * fl + 12.0 * end_bow
            chest_yaw = -12.0 * fl - 6.0 * stagger_done

            # Defensive raised forearms guarding chest/cross
            g01 = max(0.0, min(1.15, ga))
            l_ua = _aim_vec(0.26 - 0.06 * g01, -0.22 - 0.44 * g01, -0.94 + 0.38 * g01)
            l_la = _aim_vec(-0.62 - 0.16 * g01, -0.48 - 0.12 * g01, -0.25 + 0.85 * g01)
            r_ua = _aim_vec(-0.26 + 0.06 * g01, -0.22 - 0.44 * g01, -0.94 + 0.38 * g01)
            r_la = _aim_vec(0.62 + 0.16 * g01, -0.48 - 0.12 * g01, -0.25 + 0.85 * g01)

            # Staggered legs: right leg steps backward, left leg stays forward absorbing recoil (knees match hip drop!)
            l_thigh_f = 4.0 + 22.0 * max(0.0, fl) + 16.0 * stagger_done
            l_knee = 8.0 + 36.0 * max(0.0, fl) + 22.0 * stagger_done
            r_thigh_f = 2.0 - 14.0 * stagger_done + 12.0 * rl
            r_knee = 8.0 + 40.0 * rl + 22.0 * stagger_done

            rots = {
                "Hips":          _aim_delta(UP, _deg_dir_from_up(torso_pitch * 0.35, -3.0 * fl), FWD, _yaw_fwd(chest_yaw * 0.4)),
                "Spine":         _aim_delta(UP, _deg_dir_from_up(torso_pitch * 0.65, -2.0 * fl), FWD, _yaw_fwd(chest_yaw * 0.7)),
                "Chest":         _aim_delta(UP, _deg_dir_from_up(torso_pitch * 0.90, 0.0), FWD, _yaw_fwd(chest_yaw)),
                "UpperChest":    _aim_delta(UP, _deg_dir_from_up(torso_pitch, 0.0), FWD, _yaw_fwd(chest_yaw)),
                "Neck":          _aim_delta(UP, _deg_dir_from_up(0.5 * (torso_pitch + hp), 0.0), FWD, _yaw_fwd(chest_yaw * 0.3)),
                "Head":          _aim_delta(UP, _deg_dir_from_up(hp, 3.0 * fl), FWD, FWD),
                "LeftShoulder":  _aim_delta(L_ARM, _aim_vec(0.94, -0.18 * g01, 0.16 * max(0.0, fl) - 0.10 * end_bow), UP, UP),
                "LeftUpperArm":  _aim_delta(L_ARM, l_ua, UP, UP),
                "LeftLowerArm":  _aim_delta(L_ARM, l_la, UP, UP),
                "LeftHand":      _aim_delta(L_ARM, l_la, UP, UP),
                "RightShoulder": _aim_delta(R_ARM, _aim_vec(-0.94, -0.18 * g01, 0.16 * max(0.0, fl) - 0.10 * end_bow), UP, UP),
                "RightUpperArm": _aim_delta(R_ARM, r_ua, UP, UP),
                "RightLowerArm": _aim_delta(R_ARM, r_la, UP, UP),
                "RightHand":     _aim_delta(R_ARM, r_la, UP, UP),
                "LeftUpperLeg":  _aim_delta(DOWN, _deg_dir_from_down(l_thigh_f, 4.0), FWD, FWD),
                "LeftLowerLeg":  _aim_delta(DOWN, _deg_dir_from_down(l_thigh_f - l_knee, 2.0), FWD, FWD),
                "LeftFoot":      _aim_delta(FWD,  (0.06, -0.998, 0.0), UP, UP),
                "LeftToes":      _aim_delta(FWD,  (0.06, -0.998, 0.0), UP, UP),
                "RightUpperLeg": _aim_delta(DOWN, _deg_dir_from_down(r_thigh_f, -5.0), FWD, FWD),
                "RightLowerLeg": _aim_delta(DOWN, _deg_dir_from_down(r_thigh_f - r_knee, -3.0), FWD, FWD),
                "RightFoot":     _aim_delta(FWD,  _aim_vec(-0.08, -0.996, -0.04 + 0.14 * rl), UP, UP),
                "RightToes":     _aim_delta(FWD,  (-0.08, -0.996, 0.0), UP, UP),
            }
            hips_pos = Vector((hip_x, sb, 0.955 + hip_drop))
            return rots, hips_pos

        bake_samples(f_start, f_end, sample_stagger, ground_mode="min_loop")

    elif kind == "npc_wave_greet":
        # NEW 90-frame (3.0s) LOOPING warm reunion wave (Ending 3D & Ending 4):
        # Relaxed weight shift, elbow-led right arm raise with organic friendly wave & wrist lag,
        # subtle warm head nod and open posture.
        f_start, f_end = 1, 90

        k_lift = [
            (0.00, 0.00, "linear"),
            (0.18, 1.04, "overshoot"),    # elbow-led warm arm lift with soft settle
            (0.24, 1.00, "smooth"),
            (0.72, 1.00, "smooth"),       # held warmly aloft while waving
            (0.92, 0.00, "smooth"),       # graceful arm lower
            (1.00, 0.00, "linear"),
        ]
        k_forearm_lift = [
            (0.00, 0.00, "linear"),
            (0.05, 0.02, "smooth"),       # subtle elbow-led lag!
            (0.22, 1.04, "overshoot"),
            (0.28, 1.00, "smooth"),
            (0.75, 1.00, "smooth"),       # trails slightly on the way down too
            (0.95, 0.00, "smooth"),
            (1.00, 0.00, "linear"),
        ]
        k_wave = [
            (0.00, 0.00, "linear"),
            (0.22, 0.00, "smooth"),
            (0.32, 1.00, "smooth"),       # wave right/out
            (0.44, -0.95, "smooth"),      # wave left/in
            (0.56, 0.90, "smooth"),       # wave right/out
            (0.68, -0.75, "smooth"),      # wave left/in
            (0.78, 0.00, "smooth"),
            (1.00, 0.00, "linear"),
        ]
        k_wrist_wave = [
            (0.00, 0.00, "linear"),
            (0.25, 0.00, "smooth"),
            (0.35, 1.15, "smooth"),       # wrist follows forearm with ~3-frame warm lag!
            (0.47, -1.10, "smooth"),
            (0.59, 1.05, "smooth"),
            (0.71, -0.85, "smooth"),
            (0.81, 0.00, "smooth"),
            (1.00, 0.00, "linear"),
        ]
        k_nod = [
            (0.00, 1.0, "linear"),
            (0.20, -3.5, "smooth"),       # bright welcoming lift
            (0.34, 6.5, "smooth"),        # warm friendly head nod!
            (0.48, -1.0, "smooth"),
            (0.62, 5.0, "smooth"),        # second gentle smile nod
            (0.82, 1.0, "smooth"),
            (1.00, 1.0, "linear"),
        ]

        def sample_wave(t: float) -> Tuple[Dict[str, Matrix], Vector]:
            lf = _eval_keys(t, k_lift)
            fl = _eval_keys(t, k_forearm_lift)
            wv = _eval_keys(t, k_wave)
            ww = _eval_keys(t, k_wrist_wave)
            nod = _eval_keys(t, k_nod)

            # Relaxed weight shift onto left hip while waving with right arm
            hip_x = 0.032 * lf
            hip_z = 0.956 - 0.010 * lf
            chest_yaw = -6.0 * lf
            chest_tilt = 3.2 * lf  # gentle friendly lean away from raised waving arm

            # Right upper arm sweeps smoothly from relaxed side up to open waving elbow height
            r_ua = _aim_vec(-0.20 - 0.68 * lf, -0.10 - 0.24 * lf, -0.97 + 1.18 * lf)
            # Right forearm unfolds upward and sways cleanly left-right during wave
            r_la = _aim_vec(-0.14 - 0.34 * wv * fl + 0.04 * fl, -0.22 - 0.16 * fl, -0.96 + 1.88 * fl)
            # Hand follows forearm with warm wrist lag
            r_hd = _aim_vec(-0.12 - 0.50 * ww * fl + 0.04 * fl, -0.24 - 0.16 * fl, -0.95 + 1.88 * fl)

            # Left arm relaxed & welcoming at side
            l_ua = _aim_vec(0.22 + 0.04 * lf, -0.10, -0.97)
            l_la = _aim_vec(0.12, -0.28, -0.95)

            rots = {
                "Hips":          _aim_delta(UP, _deg_dir_from_up(1.0, 2.6 * lf), FWD, _yaw_fwd(2.5 * lf)),
                "Spine":         _aim_delta(UP, _deg_dir_from_up(1.5, chest_tilt * 0.5), FWD, _yaw_fwd(chest_yaw * 0.4)),
                "Chest":         _aim_delta(UP, _deg_dir_from_up(1.0 - 1.5 * lf, chest_tilt), FWD, _yaw_fwd(chest_yaw * 0.8)),
                "UpperChest":    _aim_delta(UP, _deg_dir_from_up(0.5 - 2.0 * lf, chest_tilt * 0.8), FWD, _yaw_fwd(chest_yaw)),
                "Neck":          _aim_delta(UP, _deg_dir_from_up(1.5 + 0.3 * nod, -2.0 * lf), FWD, _yaw_fwd(chest_yaw * 0.2)),
                "Head":          _aim_delta(UP, _deg_dir_from_up(nod, -5.5 * lf), FWD, FWD),
                "RightShoulder": _aim_delta(R_ARM, _aim_vec(-0.96, -0.12 * lf, -0.06 + 0.28 * lf), UP, UP),
                "RightUpperArm": _aim_delta(R_ARM, r_ua, UP, UP),
                "RightLowerArm": _aim_delta(R_ARM, r_la, UP, UP),
                "RightHand":     _aim_delta(R_ARM, r_hd, UP, UP),
                "LeftShoulder":  _aim_delta(L_ARM, _aim_vec(0.98, -0.05, -0.10), UP, UP),
                "LeftUpperArm":  _aim_delta(L_ARM, l_ua, UP, UP),
                "LeftLowerArm":  _aim_delta(L_ARM, l_la, UP, UP),
                "LeftHand":      _aim_delta(L_ARM, l_la, UP, UP),
                "LeftUpperLeg":  _aim_delta(DOWN, _deg_dir_from_down(2.0, 3.0), FWD, FWD),
                "LeftLowerLeg":  _aim_delta(DOWN, _deg_dir_from_down(-1.0, 1.5), FWD, FWD),
                "LeftFoot":      _aim_delta(FWD,  (0.06, -0.998, 0.0), UP, UP),
                "LeftToes":      _aim_delta(FWD,  (0.06, -0.998, 0.0), UP, UP),
                "RightUpperLeg": _aim_delta(DOWN, _deg_dir_from_down(3.0 + 4.0 * lf, -4.0), FWD, FWD),
                "RightLowerLeg": _aim_delta(DOWN, _deg_dir_from_down(-1.0 - 5.0 * lf, -2.0), FWD, FWD),
                "RightFoot":     _aim_delta(FWD,  (-0.08, -0.996, 0.0), UP, UP),
                "RightToes":     _aim_delta(FWD,  (-0.08, -0.996, 0.0), UP, UP),
            }
            hips_pos = Vector((hip_x, 0.0, hip_z))
            return rots, hips_pos

        bake_samples(f_start, f_end, sample_wave, ground_mode="min_loop")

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
    p.add_argument(
        "--procedural",
        choices=[
            "walk_stooped",
            "mourn_sob",
            "prosecutor_accuse",
            "musa_draw_knife",
            "musa_collapse",
            "talk_restrained",
            "chaplain_recoil_stagger",
            "npc_wave_greet",
        ],
        default=None,
    )
    p.add_argument("--output", type=Path, default=None)
    p.add_argument("--clip-name", default=None)
    p.add_argument(
        "--batch-all",
        action="store_true",
        help="Export all 14 Canonical 1.70m T-Pose Humanoid clips (4 Tripo GLBs + 2 legacy FBXs + 8 procedural)",
    )
    return p.parse_args(argv)


def run_batch_all() -> None:
    tools_dir = Path(__file__).resolve().parent
    project_root = tools_dir.parent.parent
    raw_dir = tools_dir / "output" / "shared_motions"
    out_dir = project_root / "Assets" / "_Project" / "Animations" / "SharedMotions"
    out_dir.mkdir(parents=True, exist_ok=True)

    # 1. Retained Tripo shared motion GLBs (4 clips)
    glb_clips = [
        "Shared_Idle_Stand",
        "Caretaker_Sit_OfferCoffee",
        "Judge_Sit_WipeBrow",
        "Shared_Walk_Slow",
    ]
    for name in glb_clips:
        src = raw_dir / f"{name}.glb"
        dst = out_dir / f"{name}.fbx"
        arm, f0, f1 = retarget_glb(src, name)
        export_motion_fbx(arm, dst)
        print(f"[T-Pose GLB OK] {src.name} -> {dst.name} | bones={len(arm.data.bones)} frames={f0}..{f1}")

    # 2. Clean & retarget legacy FBXs onto the exact same Canonical 1.70m T-Pose Armature (2 clips)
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

    # 3. Canonical T-Pose Humanoid procedural clips (8 clips: Mourn_Sob preserved + 5 upgraded weighty + 2 NEW dramatic)
    for kind, name in (
        ("walk_stooped", "Shared_Walk_Stooped"),
        ("mourn_sob", "Mourn_Sob"),
        ("prosecutor_accuse", "Prosecutor_Accuse_Point"),
        ("musa_draw_knife", "Musa_Draw_Knife"),
        ("musa_collapse", "Musa_Collapse"),
        ("talk_restrained", "Shared_Talk_Restrained"),
        ("chaplain_recoil_stagger", "Chaplain_Recoil_Stagger"),
        ("npc_wave_greet", "NPC_Wave_Greet"),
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
