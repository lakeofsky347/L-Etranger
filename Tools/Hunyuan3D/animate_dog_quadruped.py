#!/usr/bin/env python3
"""Bake TWO clean looping clips onto Char_SalamanoDog.fbx (Generic quadruped rig):
  1. Dog_Idle_Breathe (90 frames / 3.0s loop)
  2. Dog_Walk_Slow    (60 frames / 2.0s loop — gentle four-beat elderly spaniel amble)
"""

from __future__ import annotations

import math
import sys
from pathlib import Path

import bpy


def _clear_existing_actions(arm: bpy.types.Object) -> None:
    if arm.animation_data:
        arm.animation_data.action = None
        for track in list(arm.animation_data.nla_tracks):
            arm.animation_data.nla_tracks.remove(track)
    for act in list(bpy.data.actions):
        bpy.data.actions.remove(act, do_unlink=True)


def _bake_idle_breathe(arm: bpy.types.Object) -> bpy.types.Action:
    action = bpy.data.actions.new(name="Dog_Idle_Breathe")
    arm.animation_data.action = action

    bone_anims = {
        "tripo::Spine_0": (0.032, 0.0, 0.0),
        "tripo::Spine_1": (0.042, 0.0, 0.0),
        "tripo::Head_0":  (0.050, 0.068, 0.0),
        "tripo::Head_1":  (0.028, 0.038, 0.0),
        "bone_26":        (0.035, 0.060, 0.0),  # gentle low tail sway
    }

    for pb in arm.pose.bones:
        pb.rotation_mode = "XYZ"
        pb.rotation_euler = (0.0, 0.0, 0.0)
        pb.location = (0.0, 0.0, 0.0)

    for frame in range(1, 91, 3):
        t = (frame - 1) / 90.0 * math.tau
        s1 = math.sin(t)
        s2 = math.sin(t * 2.0)
        for bname, (rx, ry, rz) in bone_anims.items():
            pb = arm.pose.bones.get(bname)
            if pb is None:
                continue
            pb.rotation_euler = (rx * s1, ry * s1, rz * s2)
            pb.keyframe_insert(data_path="rotation_euler", frame=frame)
        root_pb = arm.pose.bones.get("tripo::Root")
        if root_pb:
            root_pb.location = (0.0, 0.0, 0.004 * s1)
            root_pb.keyframe_insert(data_path="location", frame=frame)

    # Exact seamless loop closure at frame 90
    for bname in bone_anims:
        pb = arm.pose.bones.get(bname)
        if pb:
            pb.rotation_euler = (0.0, 0.0, 0.0)
            pb.keyframe_insert(data_path="rotation_euler", frame=90)
    if arm.pose.bones.get("tripo::Root"):
        arm.pose.bones["tripo::Root"].location = (0.0, 0.0, 0.0)
        arm.pose.bones["tripo::Root"].keyframe_insert(data_path="location", frame=90)
    return action


def _bake_walk_slow(arm: bpy.types.Object) -> bpy.types.Action:
    """Four-beat slow elderly spaniel walk cycle (60 frames = 2.0s at 30fps).

    Quadruped bone hierarchy verified in Char_SalamanoDog.fbx:
      - Front-Left:  tripo::0_Left_Limb_0 -> _1 -> _2 -> _3
      - Front-Right: bone_9 -> tripo::0_Right_Limb_0 -> _1 -> _2
      - Hind-Left:   tripo::1_Left_Limb_0 -> _1 -> _2 -> _3
      - Hind-Right:  tripo::1_Right_Limb_0 -> _1 -> _2 -> _3
      - Spine/Head/Tail: tripo::Root, Spine_0, Spine_1, Head_0, Head_1, bone_26
    """
    action = bpy.data.actions.new(name="Dog_Walk_Slow")
    arm.animation_data.action = action

    for pb in arm.pose.bones:
        pb.rotation_mode = "XYZ"
        pb.rotation_euler = (0.0, 0.0, 0.0)
        pb.location = (0.0, 0.0, 0.0)

    # 4-beat lateral walk phases: FL=0, HR=0.25, FR=0.50, HL=0.75
    legs = [
        # (upper_bone, lower_bone, paw_bone, phase_offset, upper_amp, knee_amp)
        ("tripo::0_Left_Limb_1",  "tripo::0_Left_Limb_2",  "tripo::0_Left_Limb_3",  0.00, 0.28, 0.26),
        ("tripo::0_Right_Limb_0", "tripo::0_Right_Limb_1", "tripo::0_Right_Limb_2", 0.50, 0.28, 0.26),
        ("tripo::1_Left_Limb_0",  "tripo::1_Left_Limb_1",  "tripo::1_Left_Limb_2",  0.75, 0.26, 0.24),
        ("tripo::1_Right_Limb_0", "tripo::1_Right_Limb_1", "tripo::1_Right_Limb_2", 0.25, 0.26, 0.24),
    ]

    total_frames = 60
    for frame in range(1, total_frames + 1, 2):
        u = (frame - 1) / float(total_frames)
        t = u * math.tau
        for upper, lower, paw, ph, u_amp, k_amp in legs:
            p = (u + ph) * math.tau
            swing = math.sin(p)
            lift = max(0.0, math.cos(p))
            pb_u = arm.pose.bones.get(upper)
            pb_l = arm.pose.bones.get(lower)
            pb_p = arm.pose.bones.get(paw)
            if pb_u:
                pb_u.rotation_euler = (u_amp * swing, 0.0, 0.0)
                pb_u.keyframe_insert(data_path="rotation_euler", frame=frame)
            if pb_l:
                pb_l.rotation_euler = (-k_amp * lift, 0.0, 0.0)
                pb_l.keyframe_insert(data_path="rotation_euler", frame=frame)
            if pb_p:
                pb_p.rotation_euler = (0.14 * lift, 0.0, 0.0)
                pb_p.keyframe_insert(data_path="rotation_euler", frame=frame)

        # Gentle torso stride bob, lateral sway, head nod, and low drooping tail sway
        root_pb = arm.pose.bones.get("tripo::Root")
        if root_pb:
            root_pb.location = (0.005 * math.sin(t), 0.0, 0.007 * abs(math.sin(t)))
            root_pb.rotation_euler = (0.025 * math.sin(t * 2.0), 0.03 * math.sin(t), 0.02 * math.cos(t))
            root_pb.keyframe_insert(data_path="location", frame=frame)
            root_pb.keyframe_insert(data_path="rotation_euler", frame=frame)

        for bn, rx, ry, rz in (
            ("tripo::Spine_0", 0.028 * math.sin(t * 2.0), 0.045 * math.sin(t), 0.0),
            ("tripo::Spine_1", 0.030 * math.cos(t * 2.0), -0.040 * math.sin(t), 0.0),
            ("tripo::Head_0",  0.045 * math.sin(t * 2.0 - 0.5), 0.035 * math.sin(t), 0.0),
            ("tripo::Head_1",  0.030 * math.sin(t * 2.0 - 0.8), 0.020 * math.sin(t), 0.0),
            ("bone_26",        0.040 * math.sin(t * 2.0), 0.090 * math.sin(t + 0.6), 0.0),
        ):
            pb = arm.pose.bones.get(bn)
            if pb:
                pb.rotation_euler = (rx, ry, rz)
                pb.keyframe_insert(data_path="rotation_euler", frame=frame)

    # Exact seamless loop closure at frame 61 == frame 1
    end_f = total_frames + 1
    for upper, lower, paw, ph, u_amp, k_amp in legs:
        p = ph * math.tau
        swing = math.sin(p)
        lift = max(0.0, math.cos(p))
        for bn, val in ((upper, u_amp * swing), (lower, -k_amp * lift), (paw, 0.14 * lift)):
            pb = arm.pose.bones.get(bn)
            if pb:
                pb.rotation_euler = (val, 0.0, 0.0)
                pb.keyframe_insert(data_path="rotation_euler", frame=end_f)
    if arm.pose.bones.get("tripo::Root"):
        rpb = arm.pose.bones["tripo::Root"]
        rpb.location = (0.0, 0.0, 0.0)
        rpb.rotation_euler = (0.0, 0.0, 0.02)
        rpb.keyframe_insert(data_path="location", frame=end_f)
        rpb.keyframe_insert(data_path="rotation_euler", frame=end_f)
    for bn, rx, ry in (
        ("tripo::Spine_0", 0.0, 0.0),
        ("tripo::Spine_1", 0.030, 0.0),
        ("tripo::Head_0",  0.045 * math.sin(-0.5), 0.0),
        ("tripo::Head_1",  0.030 * math.sin(-0.8), 0.0),
        ("bone_26",        0.0, 0.090 * math.sin(0.6)),
    ):
        pb = arm.pose.bones.get(bn)
        if pb:
            pb.rotation_euler = (rx, ry, 0.0)
            pb.keyframe_insert(data_path="rotation_euler", frame=end_f)

    return action


def main() -> None:
    fbx_path = Path(sys.argv[sys.argv.index("--") + 1])
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=str(fbx_path))

    arms = [o for o in bpy.data.objects if o.type == "ARMATURE"]
    if not arms:
        raise RuntimeError(f"No armature found in {fbx_path}")
    arm = arms[0]

    scene = bpy.context.scene
    scene.render.fps = 30
    _clear_existing_actions(arm)
    arm.animation_data_create()

    bpy.context.view_layer.objects.active = arm
    bpy.ops.object.mode_set(mode="POSE")

    act_idle = _bake_idle_breathe(arm)
    act_walk = _bake_walk_slow(arm)

    # Push both clips onto NLA tracks so FBX exports BOTH Dog_Idle_Breathe and Dog_Walk_Slow cleanly!
    bpy.ops.object.mode_set(mode="OBJECT")
    arm.animation_data.action = None
    for act in (act_idle, act_walk):
        track = arm.animation_data.nla_tracks.new()
        track.name = act.name
        strip = track.strips.new(act.name, int(act.frame_range[0]), act)
        strip.name = act.name

    bpy.ops.object.select_all(action="DESELECT")
    for obj in bpy.context.scene.objects:
        if obj.type in {"MESH", "ARMATURE"}:
            obj.select_set(True)

    bpy.ops.export_scene.fbx(
        filepath=str(fbx_path),
        use_selection=True,
        global_scale=1.0,
        apply_unit_scale=True,
        apply_scale_options="FBX_SCALE_ALL",
        axis_forward="-Z",
        axis_up="Y",
        bake_space_transform=False,
        object_types={"ARMATURE", "MESH"},
        mesh_smooth_type="OFF",
        add_leaf_bones=False,
        bake_anim=True,
        bake_anim_use_all_actions=False,
        bake_anim_use_nla_strips=True,
        bake_anim_simplify_factor=0.001,
    )
    print(f"[DogAnim OK] Baked Dog_Idle_Breathe (90f) + Dog_Walk_Slow (60f) into {fbx_path}")


if __name__ == "__main__":
    main()
