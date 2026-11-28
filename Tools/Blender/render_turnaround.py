"""Orthographic three-view (front / right profile / back) sheets of exported character FBXs.

blender --background --python Tools/Blender/render_turnaround.py -- --out /path/sheet.png \
    [--names Nurse Marie ...] [--cols 2] [--source DIR]

Each cell carries a head-unit grid (crown / 8ths of standing height) so the
8-head canon can be read straight off the sheet.
"""

import argparse
import math
from pathlib import Path
import sys

import bpy
from mathutils import Vector

SCRIPT_DIR = Path(__file__).resolve().parent
sys.path.insert(0, str(SCRIPT_DIR))
sys.dont_write_bytecode = True

DEFAULT_SOURCE = SCRIPT_DIR.parents[1] / "Assets" / "_Project" / "Models" / "Characters"
VIEWS = ((0.0, "FRONT"), (math.pi / 2, "SIDE"), (math.pi, "BACK"))
VIEW_GAP = .78
CELL_GAP = .55
ROW_GAP = .75


def flat_material(name, rgba, emission=False):
    mat = bpy.data.materials.get(name) or bpy.data.materials.new(name)
    mat.use_nodes = True
    nodes = mat.node_tree.nodes
    nodes.clear()
    out = nodes.new("ShaderNodeOutputMaterial")
    if emission:
        shader = nodes.new("ShaderNodeEmission")
        shader.inputs["Color"].default_value = rgba
        shader.inputs["Strength"].default_value = 1.0
    else:
        shader = nodes.new("ShaderNodeBsdfDiffuse")
        shader.inputs["Color"].default_value = rgba
    mat.node_tree.links.new(shader.outputs[0], out.inputs[0])
    return mat


def bar(name, x0, x1, z, thickness, mat, y=.45):
    bpy.ops.mesh.primitive_cube_add(size=1, location=((x0 + x1) / 2, y, z))
    obj = bpy.context.object
    obj.name = name
    obj.dimensions = (x1 - x0, .002, thickness)
    obj.data.materials.append(mat)
    obj.visible_shadow = False
    return obj


def label(text, x, z, size, mat, align="CENTER"):
    curve = bpy.data.curves.new(f"T_{text}", "FONT")
    curve.body = text
    curve.size = size
    curve.align_x = align
    obj = bpy.data.objects.new(f"T_{text}", curve)
    bpy.context.scene.collection.objects.link(obj)
    obj.location = (x, .40, z)
    obj.rotation_euler = (math.pi / 2, 0, 0)
    obj.data.materials.append(mat)
    obj.visible_shadow = False
    return obj


def import_fbx(path, pivot):
    before = set(bpy.context.scene.objects)
    bpy.ops.import_scene.fbx(filepath=str(path), use_custom_normals=True)
    new = set(bpy.context.scene.objects) - before
    for obj in new:
        if obj.parent is None:
            obj.parent = pivot
    return new


def world_bounds(objects):
    pts = [o.matrix_world @ v.co for o in objects if o.type == "MESH" for v in o.data.vertices]
    lo = Vector((min(p[i] for p in pts) for i in range(3)))
    hi = Vector((max(p[i] for p in pts) for i in range(3)))
    return lo, hi


def build_sheet(entries, cols, title):
    scene = bpy.context.scene
    grid_major = flat_material("GridMajor", (.50, .52, .56, 1), True)
    grid_minor = flat_material("GridMinor", (.70, .71, .73, 1), True)
    ink = flat_material("Ink", (.16, .17, .20, 1), True)

    cell_w = 2 * VIEW_GAP + 1.0
    max_h = max(h for _, _, h in entries)
    rows = math.ceil(len(entries) / cols)
    row_h = max_h + ROW_GAP
    for index, (label_text, paths, height) in enumerate(entries):
        r, c = divmod(index, cols)
        cx = c * (cell_w + CELL_GAP)
        base_z = -r * row_h
        head = height / 8
        x0, x1 = cx - cell_w / 2 + .05, cx + cell_w / 2 - .05
        for k in range(9):
            bar(f"G{index}_{k}", x0, x1, base_z + k * head, .0045 if k in (0, 4, 8) else .0028,
                grid_major if k in (0, 4, 8) else grid_minor)
            label(str(8 - k), x0 - .03, base_z + k * head - .018, .05, ink, "RIGHT")
        label(label_text, cx, base_z + max_h + .12, .085, ink)
        for v, (yaw, tag) in enumerate(VIEWS):
            pivot = bpy.data.objects.new(f"P{index}_{tag}", None)
            scene.collection.objects.link(pivot)
            pivot.location = (cx + (v - 1) * VIEW_GAP, 0, base_z)
            pivot.rotation_euler.z = yaw
            for path, offset in paths:
                for obj in import_fbx(path, pivot):
                    if obj.parent == pivot:
                        obj.location += Vector(offset)
            label(tag, pivot.location.x, base_z - .11, .045, ink)

    width = cols * cell_w + (cols - 1) * CELL_GAP + .5
    height = rows * row_h + .3
    centre_x = (cols - 1) * (cell_w + CELL_GAP) / 2
    centre_z = -(rows - 1) * row_h + (rows * row_h) / 2 - .35
    label(title, centre_x, max_h + .38, .11, ink)
    height += .35
    centre_z += .17
    return width, height, centre_x, centre_z


def setup_render(width, height, cx, cz, out, px_per_m):
    scene = bpy.context.scene
    scene.render.engine = "CYCLES"
    scene.cycles.device = "CPU"
    scene.cycles.samples = 24
    scene.cycles.use_denoising = True
    scene.render.resolution_x = int(width * px_per_m)
    scene.render.resolution_y = int(height * px_per_m)
    scene.render.resolution_percentage = 100
    scene.view_settings.view_transform = "Standard"
    scene.render.film_transparent = False
    world = bpy.data.worlds.new("Studio")
    scene.world = world
    world.use_nodes = True
    bg = world.node_tree.nodes.get("Background")
    bg.inputs["Color"].default_value = (.80, .79, .76, 1)
    bg.inputs["Strength"].default_value = .55

    # Backdrop catches soft shadows like the reference sheets.
    bpy.ops.mesh.primitive_plane_add(size=1, location=(cx, .9, cz))
    wall = bpy.context.object
    wall.rotation_euler = (math.pi / 2, 0, 0)
    wall.scale = (width * 1.4, height * 1.4, 1)
    wall.data.materials.append(flat_material("Backdrop", (.83, .82, .79, 1)))

    cam = bpy.data.objects.new("Camera", bpy.data.cameras.new("Camera"))
    scene.collection.objects.link(cam)
    scene.camera = cam
    cam.data.type = "ORTHO"
    cam.data.ortho_scale = max(width, height)
    cam.data.sensor_fit = "AUTO"
    cam.location = (cx, -20, cz)
    cam.rotation_euler = (math.pi / 2, 0, 0)
    cam.data.clip_end = 60
    for name, loc, energy, size in (
        ("Key", (cx - 6, -9, cz + 7), 700, 6),
        ("Fill", (cx + 7, -8, cz + 2), 260, 8),
        ("Top", (cx, -2, cz + 9), 220, 6),
    ):
        data = bpy.data.lights.new(name, "AREA")
        data.energy, data.size = energy, size
        light = bpy.data.objects.new(name, data)
        scene.collection.objects.link(light)
        light.location = loc
        light.rotation_euler = (Vector((cx, 0, cz)) - light.location).to_track_quat("-Z", "Y").to_euler()
    scene.render.filepath = str(out)
    bpy.ops.render.render(write_still=True)


DOG_OFFSET_U = (-.46, 0, .14)


def u2b(p):
    return (-p[0], -p[2], p[1])


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("--out", required=True)
    parser.add_argument("--names", nargs="*")
    parser.add_argument("--cols", type=int, default=3)
    parser.add_argument("--source", default=str(DEFAULT_SOURCE))
    parser.add_argument("--title", default="OUTSTANDER · CHARACTER TURNAROUND")
    parser.add_argument("--px", type=int, default=260)
    parser.add_argument("--upper", action="store_true", help="single row: frame head to hips only")
    args = parser.parse_args(sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else [])

    source = Path(args.source)
    names = args.names or sorted(p.stem.replace("Char_", "") for p in source.glob("Char_*.fbx")
                                 if "Dog" not in p.stem)
    bpy.ops.wm.read_factory_settings(use_empty=True)
    entries = []
    for name in names:
        paths = [(source / f"Char_{name}.fbx", (0, 0, 0))]
        if name == "Salamano":
            paths.append((source / "Char_SalamanoDog.fbx", u2b(DOG_OFFSET_U)))
        # Measure standing height from the FBX itself.
        probe = bpy.data.objects.new("probe", None)
        bpy.context.scene.collection.objects.link(probe)
        objs = import_fbx(paths[0][0], probe)
        bpy.context.view_layer.update()
        lo, hi = world_bounds(objs)
        for obj in list(objs) + [probe]:
            bpy.data.objects.remove(obj, do_unlink=True)
        entries.append((name.replace("_", " "), paths, hi.z - lo.z))
    width, height, cx, cz = build_sheet(entries, max(1, min(args.cols, len(entries))), args.title)
    if args.upper:
        top = max(h for _, _, h in entries)
        cz, height = top * .76, top * .52
    setup_render(width, height, cx, cz, Path(args.out).resolve(), args.px)


if __name__ == "__main__":
    main()
