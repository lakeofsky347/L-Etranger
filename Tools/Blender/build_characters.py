"""
Outstander V3 Character Pipeline — Blender 4.x/5.x Batch FBX Builder & Verifier.
Builds all 18 planar-faceted sculpted characters matching the approved concept art
and exports them cleanly to Outstander/Assets/_Project/Models/Characters/.

Usage:
  /opt/homebrew/bin/blender --background --python Outstander/Tools/Blender/build_characters.py
  /opt/homebrew/bin/blender --background --python Outstander/Tools/Blender/build_characters.py -- --render-qa /path/to/qa.png
"""

import os
import sys
import math
import bpy
from mathutils import Vector

SCRIPT_DIR = os.path.dirname(os.path.abspath(__file__))
if SCRIPT_DIR not in sys.path:
    sys.path.insert(0, SCRIPT_DIR)

from char_roster import CHARACTER_REGISTRY
from char_sculpt import u2b

REPO_ROOT = os.path.abspath(os.path.join(SCRIPT_DIR, "..", "..", ".."))
OUT_DIR = os.path.join(REPO_ROOT, "Outstander", "Assets", "_Project", "Models", "Characters")


def clear_scene():
    bpy.ops.wm.read_factory_settings(use_empty=True)


def measure_character(objs):
    """
    Compute total triangle count, Unity-space height bounds (min_y, max_y),
    material slots, and verify required hierarchy nodes.
    """
    bpy.context.view_layer.update()
    tris = 0
    min_y = 1e9
    max_y = -1e9
    mats = set()
    names = {o.name for o in objs}

    for o in objs:
        if o.type == "MESH" and o.data is not None:
            mesh = o.data
            for poly in mesh.polygons:
                tris += max(1, len(poly.vertices) - 2)
            for m in mesh.materials:
                if m is not None:
                    mats.add(m.name)
            mw = o.matrix_world
            for v in mesh.vertices:
                w = mw @ v.co  # Blender Z is Unity Y!
                if w.z < min_y:
                    min_y = w.z
                if w.z > max_y:
                    max_y = w.z

    required = {"Body", "HeadGroup", "HeadAnchor", "RightArmGroup", "RightWristAnchor", "LeftWristAnchor"}
    missing = sorted(required - names)
    return {
        "tris": tris,
        "min_y": min_y,
        "max_y": max_y,
        "height": max_y - min_y,
        "materials": sorted(mats),
        "missing_nodes": missing,
    }


def export_fbx(objs, filepath):
    bpy.ops.object.select_all(action="DESELECT")
    for o in objs:
        o.select_set(True)
    if objs:
        bpy.context.view_layer.objects.active = objs[0]

    bpy.ops.export_scene.fbx(
        filepath=filepath,
        use_selection=True,
        apply_scale_options="FBX_SCALE_ALL",
        axis_forward="-Z",
        axis_up="Y",
        bake_space_transform=True,
        mesh_smooth_type="FACE",
        use_mesh_modifiers=True,
        add_leaf_bones=False,
    )


def build_all_characters():
    os.makedirs(OUT_DIR, exist_ok=True)
    results = []

    print("=" * 108)
    print("OUTSTANDER V3 — BLENDER CHARACTER BUILDER & FBX EXPORTER")
    print(f"Output Directory: {OUT_DIR}")
    print("=" * 108)

    for char_name, builder_fn, is_seated in CHARACTER_REGISTRY:
        clear_scene()
        objs = builder_fn()
        stats = measure_character(objs)

        fbx_path = os.path.join(OUT_DIR, f"{char_name}.fbx")
        export_fbx(objs, fbx_path)
        fsize = os.path.getsize(fbx_path) if os.path.exists(fbx_path) else 0

        if stats["missing_nodes"]:
            raise RuntimeError(f"{char_name} missing mandatory nodes: {stats['missing_nodes']}")
        if fsize <= 0:
            raise RuntimeError(f"{char_name}.fbx failed to export (0 bytes)")

        results.append((char_name, is_seated, fsize, stats))
        seat_str = "pelvis=0.46m" if is_seated else "standing    "
        print(
            f"  [OK] {char_name:24s} | {stats['tris']:4d} tris | "
            f"y=[{stats['min_y']:+.3f}, {stats['max_y']:.3f}]m (h={stats['height']:.2f}m) | "
            f"{seat_str} | {fsize//1024:3d} KB | mats={stats['materials']}"
        )

    print("=" * 108)
    print(f"SUCCESS: Exported {len(results)}/{len(CHARACTER_REGISTRY)} character FBX files cleanly!")
    print("=" * 108)
    return results


def render_qa_contact_sheet(qa_image_path):
    """
    Assemble ALL 18 characters in a sunlit studio lineup (2 rows: standing top/back, seated front,
    plus hero close-up lineup matching concept_characters_v2!) and render with Workbench/EEVEE
    so we can visually verify every silhouette, proportion, facial bandage, stripe, hat & prop!
    """
    clear_scene()
    scene = bpy.context.scene

    # Configure fast, crisp Workbench studio lighting with cavity/outline accents (matches art style!)
    scene.render.engine = "BLENDER_WORKBENCH"
    scene.display.shading.light = "STUDIO"
    scene.display.shading.color_type = "MATERIAL"
    scene.display.shading.show_cavity = True
    scene.display.shading.cavity_type = "BOTH"
    scene.display.shading.show_object_outline = True
    scene.display.shading.object_outline_color = (0.08, 0.12, 0.28)
    scene.display.shading.show_shadows = True
    scene.render.resolution_x = 1920
    scene.render.resolution_y = 1080
    scene.render.filepath = qa_image_path

    # Warm Mediterranean sunlit backdrop world
    world = bpy.data.worlds.new("QAWorld")
    scene.world = world
    world.color = (0.96, 0.72, 0.34)

    # Subtle floor plane at z = 0
    bpy.ops.mesh.primitive_plane_add(size=40.0, location=(0.0, 0.0, 0.0))
    floor = bpy.context.active_object
    fmat = bpy.data.materials.new("QAFloor")
    fmat.diffuse_color = (0.95, 0.85, 0.62, 1.0)
    floor.data.materials.append(fmat)

    # Row 1 (Front row, y=0): Hero lineup matching concept_characters_v2 + remaining standing
    # Row 2 (Back elevated row, y=+2.6m, z=+2.1m): Seated characters on 0.46m reference benches!
    standing_order = [
        "Char_Nurse", "Char_Marie", "Char_Raymond", "Char_Salamano", "Char_SalamanoDog",
        "Char_Prosecutor", "Char_RobotWoman", "Char_Celeste", "Char_Boss", "Char_Chaplain", "Char_Musa"
    ]
    seated_order = [
        "Char_Caretaker_Seated", "Char_Nurse_Seated", "Char_Perez_Seated",
        "Char_RobotWoman_Seated", "Char_Marie_Seated", "Char_Judge_Seated", "Char_Juror_Seated"
    ]

    reg_map = {name: fn for name, fn, _ in CHARACTER_REGISTRY}

    # Place standing lineup on lower row left-to-right (Blender -X is screen left, +X is screen right!)
    salamano_bx = 0.0
    for idx, name in enumerate(standing_order):
        objs = reg_map[name]()
        if name == "Char_SalamanoDog":
            # Place right beside Salamano's left side (Unity -0.46 -> Blender +0.46!) to verify leash!
            bx = salamano_bx + 0.46
            by = -0.14
        else:
            slot = idx if idx < 4 else idx - 1
            bx = -5.1 + slot * 1.12
            by = 0.0
            if name == "Char_Salamano":
                salamano_bx = bx
        for o in objs:
            if o.parent is None:
                o.location.x += bx
                o.location.y += by

    # Place seated lineup on upper tier left-to-right WITH 0.46m reference seat blocks!
    bench_mat = bpy.data.materials.new("QABench")
    bench_mat.diffuse_color = (0.52, 0.24, 0.10, 1.0)
    for idx, name in enumerate(seated_order):
        objs = reg_map[name]()
        bx = -3.9 + idx * 1.30
        bz = 2.25
        for o in objs:
            if o.parent is None:
                o.location.x += bx
                o.location.z += bz
        # Reference 0.46m seat block directly under seated pelvis!
        bpy.ops.mesh.primitive_cube_add(size=1.0, location=(bx, 0.06, bz + 0.23))
        seat = bpy.context.active_object
        seat.scale = (0.52, 0.44, 0.46)
        seat.data.materials.append(bench_mat)

    # Orthographic front-slightly-angled camera framing BOTH rows clearly!
    cam_data = bpy.data.cameras.new("QACam")
    cam_data.type = "ORTHO"
    cam_data.ortho_scale = 12.6
    cam = bpy.data.objects.new("QACam", cam_data)
    scene.collection.objects.link(cam)
    cam.location = (0.8, -12.0, 2.25)
    direction = Vector((0.0, 0.0, 2.05)) - cam.location
    cam.rotation_euler = direction.to_track_quat("-Z", "Y").to_euler()
    scene.camera = cam

    os.makedirs(os.path.dirname(os.path.abspath(qa_image_path)), exist_ok=True)
    bpy.ops.render.render(write_still=True)
    print(f"[QA] Rendered contact sheet to: {qa_image_path}")

    # Also render a tight 3/4 Hero Lineup close-up matching concept_characters_v2!
    closeup_path = qa_image_path.replace(".png", "_closeup.png")
    cam_data.ortho_scale = 6.2
    cam.location = (-2.6, -9.5, 1.35)
    direction2 = Vector((-2.4, 0.0, 0.98)) - cam.location
    cam.rotation_euler = direction2.to_track_quat("-Z", "Y").to_euler()
    scene.render.filepath = closeup_path
    bpy.ops.render.render(write_still=True)
    print(f"[QA] Rendered hero close-up to: {closeup_path}")


if __name__ == "__main__":
    argv = sys.argv
    qa_path = None
    if "--" in argv:
        extra = argv[argv.index("--") + 1:]
        if "--render-qa" in extra:
            qa_path = extra[extra.index("--render-qa") + 1]

    build_all_characters()
    if qa_path:
        render_qa_contact_sheet(qa_path)
