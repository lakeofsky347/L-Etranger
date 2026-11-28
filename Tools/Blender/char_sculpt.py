"""Faceted low-poly sculpting primitives shared by the character roster (V6).

Dimensions are in metres in Unity space: +X is the actor's right, +Y is up and
+Z is forward. Convert to Blender space only when creating the objects.

Every shell built here is closed and manifold. Shells may interpenetrate
(arm roots inside the torso, legs inside a skirt); they never share edges.
"""

from math import copysign, cos, pi, sin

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
TERRACOTTA = "Accent_BossTerracotta"
CYAN = "Accent_MusaCyan"

# sRGB swatches for Blender previews. Unity remaps these slots to its lit/HDR materials.
SWATCHES = {
    WHITE: "CFD6DE", SLATE: "647387", WOOD: "78442E",
    RED: "E60012", SCARLET: "9E0B0F", ORANGE: "F57C1F", CRIMSON: "D92626",
    COBALT: "1E56E8", MAGENTA: "C2185B", CANARY: "F5D316",
    BLADE: "FFFDF5", GOLD: "FFA726", TERRACOTTA: "F05B32", CYAN: "00BBD6",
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
    mat.use_nodes = True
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
    """Closed surfaces from vertex rings with a material slot per face."""

    def __init__(self, name):
        self.name = name
        self.vertices = []
        self.faces = []
        self.slots = []

    def ring(self, points):
        ids = list(range(len(self.vertices), len(self.vertices) + len(points)))
        self.vertices.extend(tuple(p) for p in points)
        return ids

    def face(self, indices, slot):
        self.faces.append(tuple(indices))
        self.slots.append(slot)

    def join(self, a, b, slot):
        for i in range(len(a)):
            j = (i + 1) % len(a)
            self.face((a[i], a[j], b[j], b[i]), slot if isinstance(slot, str) else slot[i])

    def cap(self, ring, slot):
        self.face(tuple(ring), slot if isinstance(slot, str) else slot[0])

    def loft(self, rings, slots, cap_start=True, cap_end=True):
        ids = [self.ring(ring) for ring in rings]
        bands = [slots] * (len(ids) - 1) if isinstance(slots, str) else list(slots)
        if len(bands) != len(ids) - 1:
            raise ValueError(f"{self.name}: loft needs one material assignment per band "
                             f"({len(bands)} for {len(ids)} rings)")
        for a, b, band in zip(ids, ids[1:], bands):
            self.join(a, b, band)
        if cap_start:
            self.cap(ids[0], bands[0])
        if cap_end:
            self.cap(ids[-1], bands[-1])
        return ids

    def band(self, lower, upper, slot, thickness, axis_of=None):
        """A closed strap whose outer face sits `thickness` proud of a surface.

        `lower`/`upper` are matching surface rings. Each strap vertex is pushed
        out radially from `axis_of(point)` (default: the ring centroid).
        """
        def push(ring, amount):
            centre = sum((Vector(p) for p in ring), Vector()) / len(ring)
            out = []
            for p in ring:
                p = Vector(p)
                c = axis_of(p) if axis_of else Vector((centre.x, p.y, centre.z))
                d = p - c
                d.y = 0 if axis_of is None else d.y
                out.append(p + d.normalized() * amount if d.length > 1e-6 else p)
            return out
        a_out, b_out = push(lower, thickness), push(upper, thickness)
        a_in, b_in = push(lower, -thickness * .6), push(upper, -thickness * .6)
        ids = [self.ring(r) for r in (a_out, b_out, b_in, a_in)]
        for a, b in zip(ids, ids[1:] + ids[:1]):
            self.join(a, b, slot)

    def solid(self, front, back, slot):
        """A closed, fitted relief with a single front contour."""
        a, b = self.ring(front), self.ring(back)
        self.join(a, b, slot)
        self.cap(a, slot)
        self.cap(b, slot)

    def transform(self, fn):
        self.vertices = [tuple(fn(Vector(p))) for p in self.vertices]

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
            # Non-planar n-gons triangulate unpredictably in Unity; keep caps honest.
            bmesh.ops.triangulate(bm, faces=[f for f in bm.faces if len(f.verts) > 4])
            bm.to_mesh(data)
        finally:
            bm.free()
        data.polygons.foreach_set("use_smooth", [False] * len(data.polygons))
        data.update()

        obj = bpy.data.objects.new(self.name, data)
        bpy.context.collection.objects.link(obj)
        obj.location = u2b(origin)
        return obj


# --------------------------------------------------------------------------- sections

def sect(x, y, z, width, front, back=None, *, sides=16, square=2.0, tilt=0.0):
    """Horizontal superellipse section; index 0 is centre-front, then toward +X.

    `front`/`back` are the forward and rearward half-depths. `square` > 2 gives
    the boxier rib-cage/pelvis planes; 2 is an ellipse. `tilt` pitches the ring
    about X (positive raises the front edge).
    """
    back = front if back is None else back
    e = 2.0 / square
    points = []
    for i in range(sides):
        a = 2 * pi * i / sides
        s, c = sin(a), cos(a)
        px = width * copysign(abs(s) ** e, s)
        pz = copysign(abs(c) ** e, c) * (front if c >= 0 else back)
        points.append((x + px, y + pz * sin(tilt), z + pz * cos(tilt)))
    return points


def oval(x, y, z, width, depth, *, sides=16, tilt=0, back=1):
    """Compatibility wrapper (ellipse with an optional reduced back)."""
    return sect(x, y, z, width, depth, depth * back, sides=sides, tilt=tilt)


def frame(tangent, reference):
    t = Vector(tangent).normalized()
    ref = Vector(reference)
    if abs(ref.dot(t)) > .97:
        ref = Vector((0, 0, 1)) if abs(t.z) < .9 else Vector((0, 1, 0))
    u = (ref - t * ref.dot(t)).normalized()
    v = t.cross(u)
    return u, v


def tube_rings(sections, sides=10, reference=(1, 0, 0), square=2.0):
    """Sections: (centre, half width along u, half depth along +v[, rear depth]).

    Frames follow the bend; the reference vector fixes the width axis.
    """
    centres = [Vector(s[0]) for s in sections]
    rings = []
    e = 2.0 / square
    for i, sec in enumerate(sections):
        centre, width, depth = Vector(sec[0]), sec[1], sec[2]
        rear = sec[3] if len(sec) > 3 else depth
        tangent = centres[min(i + 1, len(centres) - 1)] - centres[max(i - 1, 0)]
        u, v = frame(tangent, reference)
        ring = []
        for j in range(sides):
            a = 2 * pi * j / sides
            s, c = sin(a), cos(a)
            cu = copysign(abs(c) ** e, c) * width
            sv = copysign(abs(s) ** e, s) * (depth if s >= 0 else rear)
            ring.append(tuple(centre + u * cu + v * sv))
        rings.append(ring)
    return rings


def tube(mesh, sections, slots, *, sides=10, reference=(1, 0, 0), square=2.0):
    return mesh.loft(tube_rings(sections, sides, reference, square), slots)


def relief(mesh, outline, slot, thickness=.012):
    """Single closed relief on the forward surface of another form."""
    mesh.solid(outline, [(x, y, z - thickness) for x, y, z in outline], slot)


def ring_mix(a, b, amounts):
    if not isinstance(amounts, (list, tuple)):
        amounts = [amounts] * len(a)
    return [tuple(Vector(p).lerp(Vector(q), t)) for p, q, t in zip(a, b, amounts)]


def sample_rings(rings, params):
    """Point per index along the ring stack at fractional ring parameter."""
    out = []
    last = len(rings) - 1
    for i, t in enumerate(params):
        t = max(0.0, min(last - 1e-6, t))
        k = int(t)
        out.append(tuple(Vector(rings[k][i]).lerp(Vector(rings[k + 1][i]), t - k)))
    return out


def rings_at_height(rings, heights):
    """Per index, the point on the ring stack whose Y equals heights[i]."""
    out = []
    for i, target in enumerate(heights):
        column = [Vector(r[i]) for r in rings]
        point = column[0] if target <= column[0].y else column[-1]
        for a, b in zip(column, column[1:]):
            if (a.y - target) * (b.y - target) <= 0 and abs(b.y - a.y) > 1e-9:
                point = a.lerp(b, (target - a.y) / (b.y - a.y))
                break
        out.append(tuple(point))
    return out


def scaled(ring, factor, centre=None, lift=0.0):
    """Scale a ring about its centroid (XZ only) and optionally lift it."""
    pts = [Vector(p) for p in ring]
    c = centre if centre is not None else sum(pts, Vector()) / len(pts)
    fx, fz = (factor, factor) if not isinstance(factor, tuple) else factor
    return [(c.x + (p.x - c.x) * fx, p.y + lift, c.z + (p.z - c.z) * fz) for p in pts]


def foot(mesh, ankle, length, width, height, slot, *, toe_out=0.0, sides=10):
    """Faceted shoe lofted heel-to-toe with a flat sole on y=0.

    `ankle` is the ankle joint (Unity space); `length` heel-to-toe, `width`
    the half width across the ball, `height` the ankle-joint height.
    """
    ax, _, az = ankle
    back = length * .22
    toe_dir = Vector((sin(toe_out), 0, cos(toe_out)))
    side_dir = Vector((cos(toe_out), 0, -sin(toe_out)))
    profile = (  # (forward fraction from heel, half width, top as fraction of ankle height)
        (0.00, .50, .60), (0.09, .70, .95), (0.25, .80, 1.25),
        (0.47, .92, .92), (0.70, 1.0, .52), (0.87, .84, .38), (1.0, .40, .24),
    )
    rings = []
    for f, w, h in profile:
        c = Vector((ax, 0, az)) + toe_dir * (f * length - back)
        top = h * height
        ring = []
        for j in range(sides):
            a = 2 * pi * j / sides
            s, co = sin(a), cos(a)
            px = copysign(abs(s) ** .8, s) * w * width
            py = 0.0 if co < -.7 else top * (.5 + .5 * co)
            p = c + side_dir * px
            ring.append((p.x, py, p.z))
        rings.append(ring)
    return mesh.loft(rings, slot)
