"""Build, re-import and inspect the 18 Outstander character FBXs.

blender --background --python Tools/Blender/build_characters.py -- --verify-fbx
Add --render-qa /path/to/lineup.png to render the exported roster.
"""

import argparse
import math
import os
from pathlib import Path
import sys
import tempfile

import bmesh
import bpy
from mathutils import Vector

SCRIPT_DIR = Path(__file__).resolve().parent
sys.path.insert(0, str(SCRIPT_DIR))
sys.dont_write_bytecode = True

from char_roster import CHARACTER_REGISTRY, DOG_OFFSET, SALAMANO_GRIP, SEAT, build, fbx_name
from char_sculpt import (
    BLADE, CANARY, COBALT, CRIMSON, CYAN, GOLD, MAGENTA, ORANGE, RED, SCARLET, SLATE, SWATCHES,
    TERRACOTTA, WHITE, WOOD, b2u, u2b,
)

OUT_DIR = SCRIPT_DIR.parents[1] / "Assets" / "_Project" / "Models" / "Characters"
REQUIRED_PARENTS = {
    "Body": None, "HeadGroup": None, "HeadAnchor": "HeadGroup",
    "RightArmGroup": None, "RightWristAnchor": "RightArmGroup", "LeftWristAnchor": None,
}
SIGNATURES = {
    "Boss": {TERRACOTTA}, "Caretaker": {CANARY}, "Celeste": {GOLD}, "Chaplain": {GOLD},
    "Judge": {WOOD}, "Marie": {ORANGE, CRIMSON}, "Musa": {BLADE, CYAN}, "Nurse": {RED},
    "Perez": {COBALT}, "Prosecutor": {SCARLET}, "Raymond": {COBALT, MAGENTA},
    "RobotWoman": {CANARY}, "Salamano": {CANARY}, "SalamanoDog": {CANARY},
}
# Plaster-white aesthetic: the cool slate is retired from every figure.
PLASTER = True


def clear_scene():
    bpy.ops.wm.read_factory_settings(use_empty=True)


def read_fbx(path):
    if bpy.ops.import_scene.fbx(filepath=str(path), use_custom_normals=True) != {"FINISHED"}:
        raise RuntimeError(f"Could not import {path.name}")


def export_fbx(path):
    bpy.ops.object.select_all(action="SELECT")
    if bpy.ops.export_scene.fbx(
        filepath=str(path), use_selection=True, object_types={"EMPTY", "MESH"},
        axis_forward="-Z", axis_up="Y", bake_space_transform=True,
        apply_scale_options="FBX_SCALE_ALL", mesh_smooth_type="FACE",
        bake_anim=False, add_leaf_bones=False,
    ) != {"FINISHED"} or path.stat().st_size == 0:
        raise RuntimeError(f"Could not export {path.name}")


def inspect_geometry(objects):
    triangles = degenerate = smooth = invalid_edges = 0
    slots, points = set(), []
    for obj in objects:
        if obj.type != "MESH":
            continue
        mesh = obj.data
        mesh.calc_loop_triangles()
        triangles += len(mesh.loop_triangles)
        degenerate += sum(not math.isfinite(face.area) or face.area <= 1e-10
                          for face in mesh.polygons)
        degenerate += sum(not math.isfinite(tri.area) or tri.area <= 1e-10
                          for tri in mesh.loop_triangles)
        smooth += sum(poly.use_smooth for poly in mesh.polygons)
        slots.update(mat.name if mat else "<unassigned>" for mat in mesh.materials)
        if not mesh.materials:
            slots.add("<unassigned>")
        points.extend(b2u(obj.matrix_world @ v.co) for v in mesh.vertices)
        bm = bmesh.new()
        try:
            bm.from_mesh(mesh)
            invalid_edges += sum(not edge.is_manifold or not edge.is_contiguous for edge in bm.edges)
        finally:
            bm.free()

    if not points or any(not all(map(math.isfinite, p)) for p in points):
        raise ValueError("Missing mesh geometry or non-finite coordinates")
    lows = Vector(tuple(min(p[i] for p in points) for i in range(3)))
    highs = Vector(tuple(max(p[i] for p in points) for i in range(3)))
    return triangles, degenerate, smooth, invalid_edges, slots, lows, highs


def check_actor(actor, label, source=None, record=None):
    bpy.context.view_layer.update()
    objects = bpy.context.scene.objects
    tris, degen, smooth, bad_edges, slots, lows, highs = inspect_geometry(objects)
    errors = []
    missing = REQUIRED_PARENTS.keys() - objects.keys()
    if missing:
        errors.append(f"missing nodes {sorted(missing)}")
    for name, parent in REQUIRED_PARENTS.items():
        obj = objects.get(name)
        if obj and (obj.parent.name if obj.parent else None) != parent:
            errors.append(f"{name} must be parented to {parent}")
    required = {WHITE} | SIGNATURES.get(actor.name, set())
    allowed = required if PLASTER else required | {SLATE}
    if not required <= slots <= allowed or not slots <= SWATCHES.keys():
        errors.append(f"slots {sorted(slots)} must contain {sorted(required)} within {sorted(allowed)}")
    if degen or smooth or bad_edges:
        errors.append(f"degenerate polygons/triangles={degen}, smooth faces={smooth}, invalid edges={bad_edges}")
    if not 1200 <= tris <= 4000:
        errors.append(f"{tris} triangles outside 1200–4000")
    if abs(lows.y) > .002 or min(highs - lows) <= 0:
        errors.append(f"invalid bounds with ground y={lows.y:+.4f}m")

    positions = {obj.name: b2u(obj.matrix_world.translation) for obj in objects}

    def check_right(slot):
        arm = objects["RightArmGroup"]
        if slot not in {m.name for m in arm.data.materials}:
            errors.append(f"{slot} must move with RightArmGroup")

    details = ""
    if not missing:
        right, left = positions["RightWristAnchor"], positions["LeftWristAnchor"]
        shoulder = positions["RightArmGroup"]
        if right.x <= 0 or left.x >= 0 or shoulder.x <= 0:
            errors.append("wrist/arm hierarchy has incorrect handedness")
        if actor.name == "Prosecutor" and (right.y <= shoulder.y or right.z - shoulder.z < .25 or right.x <= shoulder.x):
            errors.append("accusing arm must extend up, forward and outward")
        if actor.name == "Raymond":
            check_right(MAGENTA)
        if actor.name == "Judge":
            check_right(WOOD)
        if actor.name == "Musa":
            check_right(BLADE)

    if actor.name == "SalamanoDog":
        body = objects["Body"]
        shoulder_height = max((body.matrix_world @ v.co).z for v in body.data.vertices)
        if not .34 <= shoulder_height <= .38:
            errors.append(f"dog shoulder height={shoulder_height:.3f}m")
        end = positions.get("LeashEnd")
        if end is None or (end + Vector(DOG_OFFSET) - Vector(SALAMANO_GRIP)).length > .002:
            errors.append("leash end misses Salamano's right grip at the Unity dog offset")
        details = f" | shoulder={shoulder_height:.3f}m"
    else:
        head = actor.stature / 8
        crown = positions["HeadAnchor"].y
        details += f" | crown={crown:.3f}m top={highs.y:.3f}m | {crown / head:.2f} heads"
        if not actor.seated and actor.name != "Salamano" and not 7.6 <= crown / head <= 8.05:
            errors.append(f"upright crown {crown:.3f}m is {crown / head:.2f} heads, outside the 8-head canon")
        if record and abs(record["crown"] - crown) > .003:
            errors.append("HeadAnchor is not on the crown")
        if actor.name == "Salamano":
            grip = positions.get("RightGripAnchor")
            if grip is None or objects["RightGripAnchor"].parent != objects.get("RightArmGroup"):
                errors.append("leash grip must move with RightArmGroup")
            elif (grip - Vector(SALAMANO_GRIP)).length > .002:
                errors.append("leash grip is out of position")

    if actor.seated:
        pelvis = positions.get("PelvisAnchor")
        if pelvis is None or abs(pelvis.y - SEAT) > .002:
            errors.append("seated pelvis is outside 0.460 ± 0.002m")
        if pelvis is not None:
            details += f" | pelvis={pelvis.y:.3f}m"
    if source:
        old_tris, old_lows, old_highs, old_positions = source
        if tris != old_tris or max((lows - old_lows).length, (highs - old_highs).length) > .002:
            errors.append("FBX round-trip changed triangle count or bounds")
        if positions.keys() != old_positions.keys() or any(
            (positions[name] - point).length > .002 for name, point in old_positions.items() if name in positions
        ):
            errors.append("FBX round-trip moved or lost a hierarchy node")

    status = "FAIL" if errors else label
    print(f"[{status}] {fbx_name(actor):27} | {tris:4} tris | "
          f"y=[{lows.y:+.3f}, {highs.y:.3f}]m | degenerate={degen} | missing={len(missing)}"
          f"{details} | {', '.join(sorted(slots))}", flush=True)
    if errors:
        raise ValueError("; ".join(errors))
    return tris, lows, highs, positions


def build_all(verify, out_dir=OUT_DIR):
    # Stage the full batch before replacing the Unity assets.
    with tempfile.TemporaryDirectory(prefix="outstander-characters-") as temp:
        stage = Path(temp)
        source = {}
        for actor in CHARACTER_REGISTRY:
            clear_scene()
            record = {}
            build(actor, record)
            name = fbx_name(actor)
            source[name] = check_actor(actor, "BUILD", record=record)
            export_fbx(stage / name)

        if verify:
            errors = []
            for actor in CHARACTER_REGISTRY:
                name = fbx_name(actor)
                try:
                    clear_scene()
                    read_fbx(stage / name)
                    check_actor(actor, "PASS", source[name])
                except (RuntimeError, ValueError) as error:
                    errors.append(f"{name}: {error}")
            if errors:
                raise RuntimeError("FBX verification failed:\n" + "\n".join(errors))

        out_dir.mkdir(parents=True, exist_ok=True)
        for name in source:
            os.replace(stage / name, out_dir / name)
        print(f"Exported {len(source)}/{len(CHARACTER_REGISTRY)} FBXs to {out_dir}", flush=True)
        if verify:
            print(f"VERIFIED {len(source)}/{len(CHARACTER_REGISTRY)} FBXs | 0 errors | "
                  "0 missing nodes | 0 degenerate faces", flush=True)


def render_qa(path):
    """Render front, three-quarter and seated views of the actual exported meshes."""
    path = Path(path).resolve()
    path.parent.mkdir(parents=True, exist_ok=True)
    actors = {fbx_name(actor): actor for actor in CHARACTER_REGISTRY}
    heroes = ("Nurse", "Marie", "Raymond", "Prosecutor", "RobotWoman", "Salamano")
    rest = ("Celeste", "Boss", "Chaplain", "Musa")
    seated = tuple(actor.name for actor in CHARACTER_REGISTRY if actor.seated)

    def shot(suffix, rows, yaw, scale, size):
        clear_scene()
        scene = bpy.context.scene
        scene.render.engine = "CYCLES"
        scene.cycles.device = "CPU"
        scene.cycles.samples = 12
        scene.cycles.use_denoising = True
        scene.render.resolution_x, scene.render.resolution_y = size
        scene.render.resolution_percentage = 100
        scene.world = bpy.data.worlds.new("Studio")
        scene.world.use_nodes = True
        background = scene.world.node_tree.nodes.get("Background")
        background.inputs["Color"].default_value = (.23, .26, .32, 1)
        background.inputs["Strength"].default_value = .45
        scene.view_settings.view_transform = "Standard"

        for names, is_seated, elevation in rows:
            spacing = 1.42 if is_seated else 1.38
            for index, name in enumerate(names):
                tag = f"Char_{name}{'_Seated' if is_seated else ''}.fbx"
                pivot = bpy.data.objects.new(f"QA_{name}", None)
                scene.collection.objects.link(pivot)
                x = (index - (len(names) - 1) / 2) * spacing
                pivot.location = (x, 0, elevation)
                pivot.rotation_euler.z = yaw
                shifts = [(actors[tag], (0, 0, 0))]
                if name == "Salamano":
                    shifts.append((actors["Char_SalamanoDog.fbx"], DOG_OFFSET))
                for actor, shift in shifts:
                    before = set(scene.objects)
                    read_fbx(OUT_DIR / fbx_name(actor))
                    for obj in set(scene.objects) - before:
                        if obj.parent is None:
                            obj.parent = pivot
                            obj.location += u2b(shift)
                if is_seated:
                    bpy.ops.mesh.primitive_cube_add(size=1, location=(0, 0, .230))
                    seat = bpy.context.object
                    seat.parent = pivot
                    seat.dimensions = (.535, .385, .460)
                    mat = bpy.data.materials.get("QABench") or bpy.data.materials.new("QABench")
                    mat.diffuse_color = (.24, .185, .155, 1)
                    seat.data.materials.append(mat)

        z = max(row[2] for row in rows) / 2 + .93
        cam = bpy.data.objects.new("Camera", bpy.data.cameras.new("Camera"))
        scene.collection.objects.link(cam)
        scene.camera = cam
        cam.data.type = "ORTHO"
        cam.data.ortho_scale = scale
        cam.location = (0, -12, z + 1.0)
        cam.rotation_euler = (Vector((0, 0, z)) - cam.location).to_track_quat("-Z", "Y").to_euler()
        for name, position, energy, width in (
            ("Key", (-3, -5, z + 5), 1550, 4),
            ("Fill", (4, -3, z + 1.5), 350, 5),
            ("Rim", (1, 4, z + 4), 1100, 4),
        ):
            data = bpy.data.lights.new(name, "AREA")
            data.energy, data.size = energy, width
            light = bpy.data.objects.new(name, data)
            scene.collection.objects.link(light)
            light.location = position
            light.rotation_euler = (Vector((0, 0, z)) - light.location).to_track_quat("-Z", "Y").to_euler()
        scene.render.filepath = str(path.with_name(path.stem + suffix + ".png"))
        bpy.ops.render.render(write_still=True)

    shot("", [(heroes, False, 0), (rest, False, 2.09), (seated, True, 4.18)],
         .23, 10.35, (1980, 1190))
    shot("_hero_front", [(heroes, False, 0)], 0, 8.90, (1920, 575))
    shot("_hero_34", [(heroes, False, 0)], -.95, 8.90, (1920, 575))
    shot("_seated", [(seated, True, 0)], -.50, 10.25, (1920, 495))


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--verify-fbx", action="store_true")
    parser.add_argument("--render-qa", metavar="PNG")
    parser.add_argument("--out", metavar="DIR", help="stage FBXs here instead of the Unity folder")
    args = parser.parse_args(sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else [])
    build_all(args.verify_fbx, Path(args.out).resolve() if args.out else OUT_DIR)
    if args.render_qa:
        render_qa(args.render_qa)
