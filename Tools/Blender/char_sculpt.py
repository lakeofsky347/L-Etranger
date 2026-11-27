"""Low-poly lofts and connected garment topology for the character roster.

Dimensions are in metres in Unity space: +X is the actor's right, +Y is up,
and +Z is forward. Convert to Blender space only when creating the objects.
"""

from math import cos, pi, sin

import bmesh
import bpy
from mathutils import Vector


WHITE = "Mat_ActorCoolWhite"
SLATE = "Mat_ActorCoolSlate"
WOOD = "Mat_MahoganyWood"
RED = "Accent_NurseRed"
SCARLET = "Accent_ProsecutorScarlet"
ORANGE = "Accent_MarieOrange"
CRIMSON = "Accent_MarieCrimson"
COBALT = "Accent_RaymondCobalt"
MAGENTA = "Accent_RaymondMagenta"
CANARY = "Accent_Canary"
BLADE = "Accent_BladeWhite"
GOLD = "Accent_SunGold"

# sRGB swatches for Blender previews. Unity remaps these slots to its lit/HDR materials.
SWATCHES = {
    WHITE: "CFD6DE", SLATE: "647387", WOOD: "78442E",
    RED: "E60012", SCARLET: "9E0B0F", ORANGE: "F57C1F", CRIMSON: "D92626",
    COBALT: "1E56E8", MAGENTA: "C2185B", CANARY: "F5D316",
    BLADE: "FFFDF5", GOLD: "FFA726",
}


def material(name):
    existing = bpy.data.materials.get(name)
    if existing:
        return existing
    swatch = SWATCHES[name]
    srgb = [int(swatch[i:i + 2], 16) / 255 for i in (0, 2, 4)]
    rgb = [value / 12.92 if value <= .04045 else ((value + .055) / 1.055) ** 2.4 for value in srgb]
    mat = bpy.data.materials.new(name)
    mat.diffuse_color = (*rgb, 1.0)
    mat.node_tree.nodes.get("Principled BSDF").inputs["Base Color"].default_value = mat.diffuse_color
    return mat


def u2b(point):
    x, y, z = point
    return Vector((-x, -z, y))


def b2u(point):
    x, y, z = point
    return Vector((-x, z, -y))


def anchor(name, position, parent=None):
    obj = bpy.data.objects.new(name, None)
    bpy.context.collection.objects.link(obj)
    obj.parent = parent
    obj.location = u2b(position)
    obj.empty_display_size = .025
    return obj


class Mesh:
    """Build closed surfaces from shared vertex rings and per-face material slots."""

    def __init__(self, name):
        self.name = name
        self.vertices = []
        self.faces = []
        self.slots = []

    def ring(self, points):
        ids = list(range(len(self.vertices), len(self.vertices) + len(points)))
        self.vertices.extend(points)
        return ids

    def face(self, indices, slot):
        self.faces.append(indices)
        self.slots.append(slot)

    def join(self, a, b, slot):
        for i in range(len(a)):
            j = (i + 1) % len(a)
            self.face((a[i], a[j], b[j], b[i]), slot if isinstance(slot, str) else slot[i])

    def cap(self, ring, slot):
        self.face(tuple(ring), slot)

    def loft(self, rings, slots, cap_start=True, cap_end=True):
        ids = [self.ring(ring) for ring in rings]
        bands = [slots] * (len(ids) - 1) if isinstance(slots, str) else slots
        if len(bands) != len(ids) - 1:
            raise ValueError(f"{self.name}: loft needs one material assignment per band")
        for a, b, band in zip(ids, ids[1:], bands):
            self.join(a, b, band)
        if cap_start:
            self.cap(ids[0], bands[0] if isinstance(bands[0], str) else bands[0][0])
        if cap_end:
            self.cap(ids[-1], bands[-1] if isinstance(bands[-1], str) else bands[-1][0])
        return ids

    def solid(self, front, back, slot):
        """A closed, fitted relief with a single front contour."""
        a, b = self.ring(front), self.ring(back)
        self.join(a, b, slot)
        self.cap(a, slot)
        self.cap(b, slot)

    def object(self, pivot=(0, 0, 0)):
        data = bpy.data.meshes.new(self.name)
        origin = Vector(pivot)
        data.from_pydata([u2b(Vector(p) - origin) for p in self.vertices], [], self.faces)
        data.update()
        indices = {}
        for name in dict.fromkeys(self.slots):
            indices[name] = len(data.materials)
            data.materials.append(material(name))
        for poly, name in zip(data.polygons, self.slots):
            poly.material_index = indices[name]

        bm = bmesh.new()
        try:
            bm.from_mesh(data)
            bmesh.ops.recalc_face_normals(bm, faces=list(bm.faces))
            bm.to_mesh(data)
        finally:
            bm.free()
        data.polygons.foreach_set("use_smooth", [False] * len(data.polygons))
        data.update()

        obj = bpy.data.objects.new(self.name, data)
        bpy.context.collection.objects.link(obj)
        obj.location = u2b(origin)
        return obj


SECTORS = 16


def oval(x, y, z, width, depth, *, sides=SECTORS, tilt=0, back=1):
    """Horizontal section, optionally tipped forward as cloth drapes onto a lap."""
    points = []
    for i in range(sides):
        angle = 2 * pi * i / sides
        fore = cos(angle)
        offset = depth * fore * (back if fore < 0 else 1)
        points.append((x + width * sin(angle), y + offset * sin(tilt), z + offset * cos(tilt)))
    return points


def tube_rings(sections, sides=12, reference=(1, 0, 0)):
    """Sections contain (center, half width, half depth). Frames follow the bend."""
    centers = [Vector(s[0]) for s in sections]
    ref = Vector(reference)
    rings = []
    for i, (center, width, depth) in enumerate(sections):
        tangent = centers[min(i + 1, len(centers) - 1)] - centers[max(i - 1, 0)]
        tangent.normalize()
        u = (ref - tangent * ref.dot(tangent)).normalized()
        v = tangent.cross(u)
        rings.append([
            Vector(center) + u * (width * cos(angle)) + v * (depth * sin(angle))
            for angle in (2 * pi * j / sides for j in range(sides))
        ])
    return rings


def tube(mesh, sections, slots, *, sides=12, reference=(1, 0, 0)):
    return mesh.loft(tube_rings(sections, sides, reference), slots)


def relief(mesh, outline, slot, thickness=.012):
    """Single closed relief on the forward surface of another form."""
    mesh.solid(outline, [(x, y, z - thickness) for x, y, z in outline], slot)


def foot_rings(x, z, width, length, *, sides=12):
    """Sections from ankle to sole, with an extended toe and a flat ground plane."""
    return [
        oval(x, .115, z, width * .80, length * .37, sides=sides),
        oval(x, .073, z + length * .37, width * .91, length * .76, sides=sides),
        oval(x, .040, z + length * .51, width, length, sides=sides),
        oval(x, .009, z + length * .51, width, length, sides=sides),
        oval(x, .000, z + length * .50, width * .91, length * .95, sides=sides),
    ]


def leg_rings(side, hip, knee, ankle, width, depth, *, seated=False):
    """Tapered leg and foot, from the high thigh to the outsole."""
    h, k, a = (Vector(p) for p in (hip, knee, ankle))
    if seated:
        sections = [
            (h, width, depth),
            (h.lerp(k, .48), width * .93, depth * .95),
            (k.lerp(h, .18), width * .81, depth * .88),
            (k, width * .74, depth * .75),
            (k.lerp(a, .23), width * .70, depth * .89),
            (k.lerp(a, .56), width * .60, depth * .70),
        ]
        rings = tube_rings(sections, reference=(1, 0, 0))
        # A descending tangent points the cross-section's second axis forward.
        rings = [[ring[(3 - i) % 12] for i in range(12)] for ring in rings]
    else:
        sections = [
            (h, width, depth),
            (h.lerp(k, .40), width * .88, depth * .92),
            (k, width * .73, depth * .73),
            (k.lerp(a, .30), width * .77, depth * .80),
            (k.lerp(a, .66), width * .59, depth * .62),
        ]
        rings = [oval(*p, w, d, sides=12) for p, w, d in sections]
    rings.extend(foot_rings(a.x, a.z, width * .72, depth * 1.26))
    # Start each loop at its inner front corner so it meets the split hip ring.
    return [[ring[(side * i - side) % 12] for i in range(12)] for ring in rings]


def bifurcate(mesh, hip, left_leg, right_leg, slot, shoe):
    """Connect trousers to the hip with a common crotch saddle and two leg loops."""
    hip_ids = mesh.ring(hip)
    back = Vector(hip[8])
    front = Vector(hip[0])
    crotch = []
    for t, drop in ((.25, .065), (.50, .090), (.75, .063)):
        p = back.lerp(front, t)
        p.y -= drop
        crotch.append(p)
    saddle = mesh.ring(crotch)
    for side, rings in ((-1, left_leg), (1, right_leg)):
        root = [hip_ids[(side * i) % SECTORS] for i in range(9)] + saddle
        ids = [root] + [mesh.ring(ring) for ring in rings]
        for i, (a, b) in enumerate(zip(ids, ids[1:])):
            mesh.join(a, b, slot if i < len(ids) - 4 else shoe)
        mesh.cap(ids[-1], shoe)
    return hip_ids
