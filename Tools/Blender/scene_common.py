"""Closed, flat-shaded scene meshes authored in Unity metres and exported from Blender."""

import math
import os

import bmesh
import bpy
from mathutils import Vector

# Exact frozen canonical material palette (37 slots — Unity maps by exact slot name via OutstanderModelImporter.cs)
CANONICAL_MATERIALS = {
    # World Faceted Lit (24)
    "Mat_SaffronWall":       (0.976, 0.780, 0.310, 1.0, 0.75, 0.0),
    "Mat_CoralTerracotta":   (0.933, 0.365, 0.212, 1.0, 0.78, 0.0),
    "Mat_TerracottaDark":    (0.580, 0.210, 0.140, 1.0, 0.82, 0.0),
    "Mat_WarmPlaster":       (0.955, 0.885, 0.745, 1.0, 0.82, 0.0),
    "Mat_WarmOchre":         (0.890, 0.620, 0.240, 1.0, 0.78, 0.0),
    "Mat_CreamStone":        (0.940, 0.905, 0.815, 1.0, 0.80, 0.0),
    "Mat_TurquoiseTile":     (0.060, 0.720, 0.760, 1.0, 0.45, 0.0),
    "Mat_TurquoiseSea":      (0.000, 0.706, 0.847, 1.0, 0.35, 0.0),
    "Mat_DeepOcean":         (0.070, 0.260, 0.560, 1.0, 0.40, 0.0),
    "Mat_CobaltShutter":     (0.110, 0.330, 0.820, 1.0, 0.65, 0.0),
    "Mat_TurquoiseShutter":  (0.080, 0.740, 0.680, 1.0, 0.62, 0.0),
    "Mat_MahoganyWood":      (0.420, 0.195, 0.095, 1.0, 0.60, 0.0),
    "Mat_AmberCoffin":       (0.760, 0.430, 0.120, 1.0, 0.48, 0.0),
    "Mat_BrassGold":         (0.860, 0.670, 0.220, 1.0, 0.28, 0.85),
    "Mat_WroughtIron":       (0.110, 0.125, 0.165, 1.0, 0.42, 0.75),
    "Mat_PalmEmerald":       (0.180, 0.800, 0.251, 1.0, 0.68, 0.0),
    "Mat_PalmTrunk":         (0.450, 0.270, 0.150, 1.0, 0.85, 0.0),
    "Mat_SunGoldSand":       (1.000, 0.655, 0.149, 1.0, 0.88, 0.0),
    "Mat_PrisonStone":       (0.240, 0.320, 0.490, 1.0, 0.85, 0.0),
    "Mat_PrisonFloor":       (0.120, 0.185, 0.350, 1.0, 0.85, 0.0),
    "Mat_Gunmetal":          (0.165, 0.185, 0.220, 1.0, 0.35, 0.85),
    "Mat_RevolverGrip":      (0.320, 0.165, 0.095, 1.0, 0.65, 0.0),
    "Mat_ActorCoolWhite":    (0.812, 0.839, 0.871, 1.0, 0.65, 0.0),
    "Mat_ActorCoolSlate":    (0.557, 0.600, 0.667, 1.0, 0.68, 0.0),
    # Vivid HDR Signature Accents (13)
    "Accent_BladeWhite":        (1.000, 0.990, 0.960, 1.0, 0.20, 0.0),
    "Accent_SunGold":           (1.000, 0.780, 0.250, 1.0, 0.25, 0.0),
    "Accent_TramRed":           (0.851, 0.149, 0.149, 1.0, 0.38, 0.0),
    "Accent_TramGold":          (0.980, 0.740, 0.220, 1.0, 0.38, 0.0),
    "Accent_Canary":            (0.961, 0.827, 0.086, 1.0, 0.35, 0.0),
    "Accent_NurseRed":          (0.902, 0.000, 0.071, 1.0, 0.30, 0.0),
    "Accent_ProsecutorScarlet": (0.620, 0.043, 0.059, 1.0, 0.45, 0.0),
    "Accent_MarieOrange":       (0.960, 0.470, 0.120, 1.0, 0.35, 0.0),
    "Accent_MarieCrimson":      (0.860, 0.110, 0.180, 1.0, 0.35, 0.0),
    "Accent_RaymondCobalt":     (0.120, 0.320, 0.880, 1.0, 0.40, 0.0),
    "Accent_RaymondMagenta":    (0.850, 0.160, 0.560, 1.0, 0.35, 0.0),
    "Accent_SunShaftGold":      (1.000, 0.850, 0.350, 1.0, 0.20, 0.0),
    "Accent_WindowGlow":        (1.000, 0.900, 0.520, 1.0, 0.18, 0.0),
}



def reset_scene():
    bpy.ops.wm.read_factory_settings(use_empty=True)


def get_material(name):
    color = CANONICAL_MATERIALS[name]
    material = bpy.data.materials.get(name)
    if material is None:
        material = bpy.data.materials.new(name)
        material.diffuse_color = color[:4]
        material.use_nodes = True
        surface = material.node_tree.nodes.get("Principled BSDF")
        surface.inputs["Base Color"].default_value = color[:4]
        surface.inputs["Roughness"].default_value = color[4]
        surface.inputs["Metallic"].default_value = color[5]
        if name in {"Accent_WindowGlow", "Accent_SunShaftGold", "Accent_BladeWhite"}:
            surface.inputs["Emission Color"].default_value = color[:4]
            surface.inputs["Emission Strength"].default_value = 1.6 if name == "Accent_WindowGlow" else 0.6
    return material


def u2b(x, y, z):
    # Unity is left-handed. FBX's forward/up conversion supplies the matching axis layout.
    return Vector((-x, -z, y))


def b2u(x, y, z):
    return Vector((-x, z, -y))


def arch_profile(cx, bottom, spring, half_width, rise, segments=10):
    """Left ground point, arch from left to right, and right ground point."""
    crown = [
        (cx - half_width * math.cos(math.pi * i / segments),
         spring + rise * math.sin(math.pi * i / segments))
        for i in range(segments + 1)
    ]
    return [(cx - half_width, bottom), *crown, (cx + half_width, bottom)]


def chamfered_rectangle(x0, x1, z0, z1, corner):
    return [
        (x0 + corner, z0), (x1 - corner, z0), (x1, z0 + corner),
        (x1, z1 - corner), (x1 - corner, z1), (x0 + corner, z1),
        (x0, z1 - corner), (x0, z0 + corner),
    ]


def rectangular_ring(width, depth, y, x=0, z=0, corner=0):
    if corner:
        outline = chamfered_rectangle(x-width/2, x+width/2, z-depth/2, z+depth/2, corner)
    else:
        outline = [(x-width/2, z-depth/2), (x+width/2, z-depth/2),
                   (x+width/2, z+depth/2), (x-width/2, z+depth/2)]
    return [(px, y, pz) for px, pz in outline]


class FacetedBuilder:
    def __init__(self, name):
        self.name = name
        self.mesh = bmesh.new()
        self.materials = {}

    def add_mesh(self, points, faces, material):
        """Add indexed geometry with a material for the entire shell or one per face."""
        vertices = [self.mesh.verts.new(u2b(*point)) for point in points]
        materials = [material] * len(faces) if isinstance(material, str) else material
        for indices, name in zip(faces, materials, strict=True):
            if name not in self.materials:
                if name not in CANONICAL_MATERIALS:
                    raise ValueError(f"{self.name}: unknown material {name}")
                self.materials[name] = len(self.materials)
            face = self.mesh.faces.new([vertices[i] for i in indices])
            face.material_index = self.materials[name]

    def loft(self, rings, material, *, triangulate=False):
        """A capped loft, with optional material bands from the first cap to the last."""
        n = len(rings[0])
        if any(len(ring) != n for ring in rings):
            raise ValueError(f"{self.name}: mismatched loft rings")
        bands = [material] * (len(rings) + 1) if isinstance(material, str) else material
        if len(bands) != len(rings) + 1:
            raise ValueError(f"{self.name}: mismatched loft materials")
        faces = [tuple(reversed(range(n)))]
        materials = [bands[0]]
        for level in range(len(rings) - 1):
            a, b = level * n, (level + 1) * n
            for i in range(n):
                j = (i + 1) % n
                if triangulate:
                    faces.extend(((a+i, a+j, b+i), (a+j, b+j, b+i)))
                    materials.extend([bands[level + 1]] * 2)
                else:
                    faces.append((a+i, a+j, b+j, b+i))
                    materials.append(bands[level + 1])
        faces.append(tuple(range((len(rings) - 1) * n, len(rings) * n)))
        materials.append(bands[-1])
        self.add_mesh([point for ring in rings for point in ring], faces, materials)

    def box(self, x0, x1, y0, y1, z0, z1, material, bevel=0):
        width, depth = x1 - x0, z1 - z0
        x, z = (x0 + x1)/2, (z0 + z1)/2
        if bevel:
            self.loft([
                rectangular_ring(width-2*bevel, depth-2*bevel, y0, x, z, bevel/2),
                rectangular_ring(width, depth, y0+bevel, x, z, bevel),
                rectangular_ring(width, depth, y1-bevel, x, z, bevel),
                rectangular_ring(width-2*bevel, depth-2*bevel, y1, x, z, bevel/2),
            ], material)
        else:
            self.loft([rectangular_ring(width, depth, y, x, z) for y in (y0, y1)], material)

    def extrude_xy(self, outline, z0, z1, material):
        self.loft([[(x, y, z) for x, y in outline] for z in (z0, z1)], material)

    def extrude_yz(self, outline, x0, x1, material):
        self.loft([[(x, y, z) for y, z in outline] for x in (x0, x1)], material)

    def extrude_xz(self, outline, y0, y1, material):
        self.loft([[(x, y, z) for x, z in outline] for y in (y0, y1)], material)

    def turn(self, profile, material, center=(0, 0, 0), sides=8, axis="y", aspect=1):
        """Revolve an ordered (radius, axial offset) profile, including concave rims."""
        cx, cy, cz = center
        rings = []
        for r, offset in profile:
            ring = []
            for i in range(sides):
                angle = math.tau * i / sides
                a, b = r * math.cos(angle), r * math.sin(angle) * aspect
                if axis == "y":
                    ring.append((cx+a, cy+offset, cz+b))
                elif axis == "z":
                    ring.append((cx+a, cy+b, cz+offset))
                else:
                    ring.append((cx+offset, cy+a, cz+b))
            rings.append(ring)
        self.loft(rings, material)

    def rod(self, start, end, radius, material, *, tip=None, sides=6):
        a, b = Vector(start), Vector(end)
        direction = (b - a).normalized()
        reference = Vector((0, 1, 0) if abs(direction.y) < 0.9 else (1, 0, 0))
        u = direction.cross(reference).normalized()
        v = direction.cross(u)
        self.loft([
            [pos + r * (u * math.cos(math.tau*i/sides) + v * math.sin(math.tau*i/sides))
             for i in range(sides)]
            for pos, r in ((a, radius), (b, radius if tip is None else tip))
        ], material)

    def arch_band(self, inner, outer, z0, z1, material):
        """Continuous jambs and arch between corresponding open profiles using convex quads only."""
        n = len(inner)
        if len(outer) != n or n < 2:
            raise ValueError(f"{self.name}: arch_band requires matching inner/outer profiles")
        # 4 rings of n vertices: inner@z0 (0..n-1), outer@z0 (n..2n-1), inner@z1 (2n..3n-1), outer@z1 (3n..4n-1)
        points = (
            [(x, y, z0) for x, y in inner] +
            [(x, y, z0) for x, y in outer] +
            [(x, y, z1) for x, y in inner] +
            [(x, y, z1) for x, y in outer]
        )
        faces = []
        for i in range(n - 1):
            j = i + 1
            # Front cap (z1), Back cap (z0), Inner intrados, Outer extrados
            faces.append((2 * n + i, 2 * n + j, 3 * n + j, 3 * n + i))
            faces.append((i, n + i, n + j, j))
            faces.append((i, j, 2 * n + j, 2 * n + i))
            faces.append((n + i, 3 * n + i, 3 * n + j, n + j))
        # End caps at left base (0) and right base (n-1)
        faces.append((0, 2 * n, 3 * n, n))
        faces.append((n - 1, 2 * n - 1, 4 * n - 1, 3 * n - 1))
        self.add_mesh(points, faces, material)

    def reveal(self, opening, mouth, z_back, z_front, material):
        """Splayed walls from a recessed opening to its wider front edge."""
        n = len(opening)
        points = [(x, y, z+offset) for offset in (0, -0.025)
                  for profile, z in ((opening, z_back), (mouth, z_front))
                  for x, y in profile]
        faces = []
        for i in range(n-1):
            j = i+1
            faces.extend([
                (i, j, n+j, n+i), (2*n+i, 3*n+i, 3*n+j, 2*n+j),
                (i, 2*n+i, 2*n+j, j), (n+i, n+j, 3*n+j, 3*n+i),
            ])
        for i in (0, n-1):
            faces.append((i, n+i, 3*n+i, 2*n+i))
        self.add_mesh(points, faces, material)

    def arch_spandrel(self, mouth, left, right, top, z0, z1, material):
        """Full solid wall from the outer arch profile to rectangular bay edges using convex quads only."""
        x_left = mouth[0][0]
        y_left = mouth[0][1]
        x_right = mouth[-1][0]
        y_right = mouth[-1][1]
        # Left solid pier (left -> x_left)
        if x_left > left + 1e-4:
            self.box(left, x_left, y_left, top, z0, z1, material)
        # Right solid pier (x_right -> right)
        if right > x_right + 1e-4:
            self.box(x_right, right, y_right, top, z0, z1, material)
        # Upper convex spandrel strips from every arch segment up to the rectangular lintel top
        for i in range(len(mouth) - 1):
            x0, y0 = mouth[i]
            x1, y1 = mouth[i + 1]
            if x1 <= x0 + 1e-5:
                continue
            if y0 >= top - 1e-5 and y1 >= top - 1e-5:
                continue
            quad = [(x0, y0), (x1, y1), (x1, top), (x0, top)]
            self.extrude_xy(quad, z0, z1, material)

    def panel(self, x, y, width, height, z, material, frame_material, border=0.045, depth=0.034):
        """Recessed rectangular field with one continuous raised molding."""
        outer = [(x-width/2, y-height/2), (x+width/2, y-height/2),
                 (x+width/2, y+height/2), (x-width/2, y+height/2)]
        inner = [(x-width/2+border, y-height/2+border), (x+width/2-border, y-height/2+border),
                 (x+width/2-border, y+height/2-border), (x-width/2+border, y+height/2-border)]
        rings = [outer, outer, inner, inner]
        points = [(px, py, pz) for ring, pz in zip(rings, (z, z+depth, z+depth*0.34, z))
                  for px, py in ring]
        faces = []
        for ring in range(4):
            for i in range(4):
                a, b = 4*ring, 4*((ring+1) % 4)
                j = (i+1) % 4
                faces.append((a+i, a+j, b+j, b+i))
        self.add_mesh(points, faces, frame_material)
        self.extrude_xy(inner, z-0.009, z+depth*0.18, material)

    def export(self, out_dir):
        reset_scene()
        # Triangulate before the final winding pass, keeping all planar normals hard.
        bmesh.ops.triangulate(self.mesh, faces=list(self.mesh.faces), quad_method="SHORT_EDGE")
        bmesh.ops.recalc_face_normals(self.mesh, faces=list(self.mesh.faces))
        mesh = bpy.data.meshes.new(self.name)
        self.mesh.to_mesh(mesh)
        self.mesh.free()
        for name in self.materials:
            mesh.materials.append(get_material(name))
        mesh.polygons.foreach_set("use_smooth", [False] * len(mesh.polygons))
        mesh.update()

        obj = bpy.data.objects.new(self.name, mesh)
        bpy.context.collection.objects.link(obj)
        bpy.context.view_layer.objects.active = obj
        obj.select_set(True)
        path = os.path.join(out_dir, self.name + ".fbx")
        status = bpy.ops.export_scene.fbx(
            filepath=path, use_selection=True, object_types={"MESH"},
            axis_forward="-Z", axis_up="Y", bake_space_transform=True,
            apply_scale_options="FBX_SCALE_ALL", mesh_smooth_type="FACE",
            use_mesh_modifiers=False, add_leaf_bones=False,
        )
        if status != {"FINISHED"}:
            raise RuntimeError(f"Failed to export {path}: {status}")
        return os.path.basename(path)


def add_lantern(builder, x, z, bottom, top, width, *, cap_material="Mat_BrassGold"):
    """A compact hexagonal glazed lantern with a pitched metal cap."""
    height = top - bottom
    low, high = bottom + 0.16*height, top - 0.27*height
    builder.turn([(width*0.67, low), (width, high)], "Accent_WindowGlow", (x, 0, z), sides=6)
    builder.turn([(width*0.42, bottom), (width*0.78, low+0.015*height)], cap_material, (x, 0, z), sides=6)
    builder.turn([(width*1.12, high-0.012*height), (width*1.12, high+0.05*height),
                  (width*0.28, top)], cap_material, (x, 0, z), sides=6)
    for i in range(6):
        a = math.tau * i / 6
        u, v = math.cos(a), math.sin(a)
        builder.rod((x+u*width*0.67, low, z+v*width*0.67),
                    (x+u*width, high, z+v*width), width*0.065, cap_material, sides=4)


def add_cup(builder, x, y, z, radius, ceramic):
    builder.turn([(radius*1.10, 0), (radius*1.37, radius*0.16),
                  (radius*1.28, radius*0.21)], ceramic, (x, y, z), sides=10)
    builder.turn([(radius*0.65, radius*0.16), (radius, radius*1.30),
                  (radius*0.84, radius*1.29), (radius*0.56, radius*0.32)],
                 ceramic, (x, y, z), sides=10)
    builder.turn([(radius*0.80, radius*1.12), (radius*0.84, radius*1.17)],
                 "Mat_MahoganyWood", (x, y, z), sides=10)
    outer = [(x+radius*a, y+radius*b) for a, b in ((.78,.47),(1.30,.51),(1.58,.88),(1.38,1.18),(.94,1.21))]
    inner = [(x+radius*a, y+radius*b) for a, b in ((.88,.62),(1.22,.64),(1.38,.88),(1.28,1.01),(.94,1.04))]
    builder.arch_band(inner, outer, z-radius*.14, z+radius*.14, ceramic)
