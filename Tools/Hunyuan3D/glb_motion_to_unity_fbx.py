#!/usr/bin/env python3
"""Convert a Tripo text_to_motion animated EMPTY-node GLB into a real Unity Humanoid Armature FBX.

Maps Tripo motion node names (Hips/Spine1/Spine2/Chest/LeftLeg/LeftShin/...) onto Unity's exact
Humanoid auto-mapping names (Hips/Spine/Chest/UpperChest/LeftUpperLeg/LeftLowerLeg/...) and bakes
the world-space frame animation onto a real Blender Armature for 100% valid Unity Humanoid retargeting.
"""

from __future__ import annotations

import argparse
import sys
from pathlib import Path
from typing import Dict

import bpy
from mathutils import Vector

# Tripo text_to_motion node -> Unity Humanoid auto-mapping bone name
NAME_MAP: Dict[str, str] = {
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

PARENT_MAP: Dict[str, str] = {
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


def parse_args() -> argparse.Namespace:
    argv = sys.argv[sys.argv.index("--") + 1 :] if "--" in sys.argv else []
    p = argparse.ArgumentParser()
    p.add_argument("--input", required=True, type=Path)
    p.add_argument("--output", required=True, type=Path)
    p.add_argument("--clip-name", required=True)
    return p.parse_args(argv)


def main() -> None:
    args = parse_args()
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.gltf(filepath=str(args.input))

    scene = bpy.context.scene
    scene.render.fps = 30

    # Determine frame range from imported action
    f_start, f_end = 1, 120
    if bpy.data.actions:
        fr = bpy.data.actions[0].frame_range
        f_start = max(1, int(round(fr[0])))
        f_end = max(f_start + 1, int(round(fr[1])))
    scene.frame_start = f_start
    scene.frame_end = f_end
    scene.frame_set(f_start)
    bpy.context.view_layer.update()

    # Map source Empty objects at rest frame
    src_objs: Dict[str, bpy.types.Object] = {}
    for src_name, dst_name in NAME_MAP.items():
        obj = bpy.data.objects.get(src_name)
        if obj is not None:
            src_objs[dst_name] = obj

    if "Hips" not in src_objs:
        raise RuntimeError(f"Missing Hips node in {args.input}; found {[o.name for o in bpy.data.objects]}")

    # Build a clean Armature matching the rest-frame world positions of the Empty hierarchy
    arm_data = bpy.data.armatures.new("HumanoidRig")
    arm_obj = bpy.data.objects.new("Armature", arm_data)
    scene.collection.objects.link(arm_obj)
    bpy.context.view_layer.objects.active = arm_obj
    bpy.ops.object.mode_set(mode="EDIT")

    # Compute children lookup for bone tails
    children_of: Dict[str, list[str]] = {k: [] for k in src_objs}
    for bname, pname in PARENT_MAP.items():
        if bname in src_objs and pname in src_objs:
            children_of[pname].append(bname)

    edit_bones: Dict[str, bpy.types.EditBone] = {}
    # Create bones in topological order
    ordered = ["Hips"]
    while len(ordered) < len(src_objs):
        progressed = False
        for bname in src_objs:
            if bname not in ordered and PARENT_MAP.get(bname) in ordered:
                ordered.append(bname)
                progressed = True
        if not progressed:
            break

    for bname in ordered:
        eb = arm_data.edit_bones.new(bname)
        head = src_objs[bname].matrix_world.translation.copy()
        kids = children_of.get(bname, [])
        if kids:
            avg_kid = sum((src_objs[k].matrix_world.translation for k in kids), Vector((0, 0, 0))) / len(kids)
            tail = avg_kid
        else:
            parent_name = PARENT_MAP.get(bname)
            if parent_name and parent_name in src_objs:
                d = head - src_objs[parent_name].matrix_world.translation
                if d.length < 1e-4:
                    d = Vector((0, 0, 0.08))
                tail = head + d.normalized() * 0.08
            else:
                tail = head + Vector((0, 0, 0.10))
        if (tail - head).length < 1e-3:
            tail = head + Vector((0, 0, 0.08))
        eb.head = head
        eb.tail = tail
        pname = PARENT_MAP.get(bname)
        if pname and pname in edit_bones:
            eb.parent = edit_bones[pname]
        edit_bones[bname] = eb

    bpy.ops.object.mode_set(mode="POSE")

    # Constrain each pose bone to copy transforms from its corresponding animated Empty node
    for bname in ordered:
        pb = arm_obj.pose.bones[bname]
        c = pb.constraints.new("COPY_TRANSFORMS")
        c.target = src_objs[bname]

    # Bake full frame range directly onto the Armature action
    bpy.ops.pose.select_all(action="SELECT")
    bpy.ops.nla.bake(
        frame_start=f_start,
        frame_end=f_end,
        only_selected=True,
        visual_keying=True,
        clear_constraints=True,
        use_current_action=False,
        bake_types={"POSE"},
    )
    if arm_obj.animation_data and arm_obj.animation_data.action:
        arm_obj.animation_data.action.name = args.clip_name

    bpy.ops.object.mode_set(mode="OBJECT")

    # Remove original Empty hierarchy so FBX contains only the clean Humanoid Armature + Clip
    for obj in list(bpy.data.objects):
        if obj != arm_obj:
            bpy.data.objects.remove(obj, do_unlink=True)

    bpy.ops.object.select_all(action="DESELECT")
    arm_obj.select_set(True)
    bpy.context.view_layer.objects.active = arm_obj

    args.output.parent.mkdir(parents=True, exist_ok=True)
    bpy.ops.export_scene.fbx(
        filepath=str(args.output),
        use_selection=True,
        global_scale=1.0,
        apply_unit_scale=True,
        apply_scale_options="FBX_SCALE_ALL",
        axis_forward="-Z",
        axis_up="Y",
        object_types={"ARMATURE"},
        add_leaf_bones=False,
        bake_anim=True,
        bake_anim_use_all_actions=False,
        bake_anim_use_nla_strips=False,
        bake_anim_force_startend_keying=True,
    )
    print(f"[MotionConvert OK] {args.input.name} -> {args.output} | bones={len(ordered)} frames={f_start}..{f_end}")


if __name__ == "__main__":
    main()
