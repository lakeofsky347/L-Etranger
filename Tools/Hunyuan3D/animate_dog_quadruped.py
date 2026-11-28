#!/usr/bin/env python3
"""Add a clean looping Dog_Idle_Breathe keyframe clip directly onto Char_SalamanoDog.fbx (Generic quadruped rig)."""

from __future__ import annotations

import math
import sys
from pathlib import Path

import bpy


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
    scene.frame_start = 1
    scene.frame_end = 90

    bpy.context.view_layer.objects.active = arm
    bpy.ops.object.mode_set(mode="POSE")

    action = bpy.data.actions.new(name="Dog_Idle_Breathe")
    arm.animation_data_create()
    arm.animation_data.action = action

    # Subtle breathing on spine + head look + gentle tail/ear sway over 90 frames (3.0s loop)
    bone_anims = {
        "tripo::Spine_0": (0.035, 0.0, 0.0),
        "tripo::Spine_1": (0.045, 0.0, 0.0),
        "tripo::Head_0": (0.055, 0.075, 0.0),
        "tripo::Head_1": (0.030, 0.040, 0.0),
    }

    for pb in arm.pose.bones:
        pb.rotation_mode = "XYZ"

    for frame in range(1, 91, 3):
        t = (frame - 1) / 90.0 * 2.0 * math.pi
        s1 = math.sin(t)
        s2 = math.sin(t * 2.0)
        for bname, (rx, ry, rz) in bone_anims.items():
            pb = arm.pose.bones.get(bname)
            if pb is None:
                continue
            pb.rotation_euler = (rx * s1, ry * math.sin(t * 0.5 * 2.0), rz * s2)
            pb.keyframe_insert(data_path="rotation_euler", frame=frame)
        # Subtle breathing chest lift on Root
        root_pb = arm.pose.bones.get("tripo::Root")
        if root_pb:
            root_pb.location = (0.0, 0.0, 0.004 * s1)
            root_pb.keyframe_insert(data_path="location", frame=frame)

    # Close loop at frame 90
    for bname in bone_anims:
        pb = arm.pose.bones.get(bname)
        if pb:
            pb.rotation_euler = (0.0, 0.0, 0.0)
            pb.keyframe_insert(data_path="rotation_euler", frame=90)
    if arm.pose.bones.get("tripo::Root"):
        arm.pose.bones["tripo::Root"].location = (0.0, 0.0, 0.0)
        arm.pose.bones["tripo::Root"].keyframe_insert(data_path="location", frame=90)

    bpy.ops.object.mode_set(mode="OBJECT")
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
        bake_anim_use_nla_strips=False,
    )
    print(f"[DogAnim OK] Baked Dog_Idle_Breathe (90 frames) into {fbx_path}")


if __name__ == "__main__":
    main()
