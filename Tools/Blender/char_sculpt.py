"""
Core planar-faceted mannequin & tailored garment sculpting library for Outstander V3.
All sculpting helpers work in intuitive Unity space:
  +X = character's right
  +Y = up (feet planted cleanly at y = 0.0, seated pelvis underside at y = 0.46)
  +Z = forward (face, toes, seated thighs, pointing arms face +Z)

Coordinates convert cleanly to Blender (X=-ux, Y=-uz, Z=uy) so exporting via:
  axis_forward='-Z', axis_up='Y', bake_space_transform=True
lands in Unity facing +Z with Y-up, feet at y=0, and exact right/left chirality.
"""

import math
import bpy
import bmesh
from mathutils import Vector, Matrix


# ==============================================================================
# FROZEN V3 ART BIBLE MATERIAL PREVIEW COLORS (auto-mapped in Unity by slot name)
# ==============================================================================
MATERIAL_COLORS = {
    "Mat_ActorCoolWhite":       (0.812, 0.839, 0.871, 1.0),  # #CFD6DE
    "Mat_ActorCoolSlate":       (0.557, 0.600, 0.667, 1.0),  # #8E99AA
    "Mat_CoralTerracotta":      (0.933, 0.365, 0.212, 1.0),  # #EE5D36
    "Mat_TurquoiseSea":         (0.000, 0.706, 0.847, 1.0),  # #00B4D8
    "Accent_NurseRed":          (0.902, 0.000, 0.071, 1.0),  # #E60012
    "Accent_ProsecutorScarlet": (0.620, 0.043, 0.059, 1.0),  # #9E0B0F
    "Accent_MarieOrange":       (0.961, 0.486, 0.122, 1.0),  # #F57C1F
    "Accent_MarieCrimson":      (0.851, 0.149, 0.149, 1.0),  # #D92626
    "Accent_RaymondCobalt":     (0.118, 0.337, 0.910, 1.0),  # #1E56E8
    "Accent_RaymondMagenta":    (0.761, 0.094, 0.357, 1.0),  # #C2185B
    "Accent_Canary":            (0.961, 0.827, 0.086, 1.0),  # #F5D316
    "Accent_SunGold":           (1.000, 0.655, 0.149, 1.0),  # #FFA726
    "Accent_BladeWhite":        (1.000, 0.992, 0.961, 1.0),  # #FFFDF5
}


def u2b(x, y, z):
    """Convert Unity (x=right, y=up, z=forward) to Blender (x=-ux, y=-uz, z=uy)."""
    return Vector((-float(x), -float(z), float(y)))


def uvec(x, y, z):
    return Vector((float(x), float(y), float(z)))


def get_or_create_material(name):
    """Get or create a Blender material with exact frozen V3 slot name."""
    mat = bpy.data.materials.get(name)
    if mat is None:
        mat = bpy.data.materials.new(name=name)
        mat.use_nodes = True
        bsdf = mat.node_tree.nodes.get("Principled BSDF")
        rgba = MATERIAL_COLORS.get(name, (0.8, 0.8, 0.8, 1.0))
        if bsdf is not None:
            bsdf.inputs["Base Color"].default_value = rgba
            bsdf.inputs["Roughness"].default_value = 0.55 if name.startswith("Mat_") else 0.35
        mat.diffuse_color = rgba
    return mat


class SculptMesh:
    """
    Multi-material bmesh builder in Unity coordinates.
    All geometry is built cleanly as continuous faceted surfaces with flat shading.
    """

    def __init__(self, name, pivot_unity=(0.0, 0.0, 0.0)):
        self.name = name
        self.pivot = Vector(pivot_unity)
        self.bm = bmesh.new()
        self.materials = []
        self._mat_index = {}

    def mat_idx(self, mat_name):
        if mat_name not in self._mat_index:
            self._mat_index[mat_name] = len(self.materials)
            self.materials.append(mat_name)
        return self._mat_index[mat_name]

    def _to_local_b(self, p_unity):
        rel = Vector(p_unity) - self.pivot
        return u2b(rel.x, rel.y, rel.z)

    def add_face(self, verts, mat_name):
        mi = self.mat_idx(mat_name)
        try:
            f = self.bm.faces.new(verts)
            f.material_index = mi
            return f
        except ValueError:
            return None

    def add_loft(self, rings_unity, mat_name, cap_start=True, cap_end=True,
                 closed=True, ring_mats=None):
        """
        Loft a sequence of 3D rings (each a list of Unity (x,y,z) points with equal count).
        If ring_mats is provided (list of len(rings)-1 material names), each band gets its own material.
        """
        if len(rings_unity) < 2:
            return []
        n = len(rings_unity[0])
        bm_rings = []
        for ring in rings_unity:
            assert len(ring) == n, f"Ring vertex count mismatch: {len(ring)} vs {n}"
            bm_rings.append([self.bm.verts.new(self._to_local_b(p)) for p in ring])

        created = []
        for i in range(len(bm_rings) - 1):
            r0 = bm_rings[i]
            r1 = bm_rings[i + 1]
            m = ring_mats[i] if ring_mats is not None else mat_name
            count = n if closed else (n - 1)
            for j in range(count):
                jn = (j + 1) % n
                f = self.add_face([r0[j], r0[jn], r1[jn], r1[j]], m)
                if f is not None:
                    created.append(f)

        if cap_start and closed and n >= 3:
            c0 = sum((Vector(p) for p in rings_unity[0]), Vector((0, 0, 0))) / n
            vc = self.bm.verts.new(self._to_local_b(c0))
            m0 = ring_mats[0] if ring_mats is not None else mat_name
            for j in range(n):
                jn = (j + 1) % n
                self.add_face([bm_rings[0][jn], bm_rings[0][j], vc], m0)

        if cap_end and closed and n >= 3:
            c1 = sum((Vector(p) for p in rings_unity[-1]), Vector((0, 0, 0))) / n
            vc = self.bm.verts.new(self._to_local_b(c1))
            m1 = ring_mats[-1] if ring_mats is not None else mat_name
            for j in range(n):
                jn = (j + 1) % n
                self.add_face([bm_rings[-1][j], bm_rings[-1][jn], vc], m1)

        return created

    def add_tube(self, points_unity, radii, mat_name, n=8, cap_start=True,
                 cap_end=True, aspect_z=1.0, phase_rad=0.0):
        """
        Continuous faceted tube along a 3D polyline using parallel-transport frames.
        radii can be a list of floats OR list of (rx, rz) tuples.
        """
        pts = [Vector(p) for p in points_unity]
        if len(pts) < 2:
            return
        tangents = []
        for i in range(len(pts)):
            if i == 0:
                t = (pts[1] - pts[0])
            elif i == len(pts) - 1:
                t = (pts[-1] - pts[-2])
            else:
                t = (pts[i + 1] - pts[i - 1])
            if t.length < 1e-6:
                t = Vector((0, 1, 0))
            tangents.append(t.normalized())

        # Initial orthonormal frame in Unity space
        t0 = tangents[0]
        ref = Vector((0, 0, 1)) if abs(t0.dot(Vector((0, 0, 1)))) < 0.92 else Vector((1, 0, 0))
        u_axis = ref.cross(t0).normalized()
        v_axis = t0.cross(u_axis).normalized()

        rings = []
        for i, p in enumerate(pts):
            if i > 0:
                t_prev = tangents[i - 1]
                t_curr = tangents[i]
                rot_axis = t_prev.cross(t_curr)
                dot_val = max(-1.0, min(1.0, t_prev.dot(t_curr)))
                if rot_axis.length > 1e-6:
                    angle = math.acos(dot_val)
                    rot_mat = Matrix.Rotation(angle, 3, rot_axis.normalized())
                    u_axis = (rot_mat @ u_axis).normalized()
                    v_axis = t_curr.cross(u_axis).normalized()

            r = radii[i]
            if isinstance(r, (tuple, list)):
                rx, rz = float(r[0]), float(r[1])
            else:
                rx, rz = float(r), float(r) * aspect_z

            ring = []
            for k in range(n):
                ang = phase_rad + 2.0 * math.pi * k / n
                offset = u_axis * (math.cos(ang) * rx) + v_axis * (math.sin(ang) * rz)
                ring.append(p + offset)
            rings.append(ring)

        self.add_loft(rings, mat_name, cap_start=cap_start, cap_end=cap_end, closed=True)

    def add_ribbon(self, points_unity, widths, thickness, mat_name, up_hint=None):
        """
        Extruded faceted 3D cloth ribbon/sash/strap with crisp rectangular cross-section.
        """
        pts = [Vector(p) for p in points_unity]
        if len(pts) < 2:
            return
        hint = Vector(up_hint) if up_hint is not None else Vector((0, 0, 1))
        rings = []
        for i, p in enumerate(pts):
            if i == 0:
                t = (pts[1] - pts[0]).normalized()
            elif i == len(pts) - 1:
                t = (pts[-1] - pts[-2]).normalized()
            else:
                t = (pts[i + 1] - pts[i - 1]).normalized()
            if abs(t.dot(hint)) > 0.95:
                alt = Vector((1, 0, 0)) if abs(t.x) < 0.8 else Vector((0, 1, 0))
                side = t.cross(alt).normalized()
            else:
                side = t.cross(hint).normalized()
            normal = side.cross(t).normalized()
            w = float(widths[i]) * 0.5 if isinstance(widths, (list, tuple)) else float(widths) * 0.5
            th = float(thickness) * 0.5
            rings.append([
                p - side * w - normal * th,
                p + side * w - normal * th,
                p + side * w + normal * th,
                p - side * w + normal * th,
            ])
        self.add_loft(rings, mat_name, cap_start=True, cap_end=True, closed=True)

    def add_faceted_box(self, center_unity, size_unity, mat_name, rot_euler_deg=(0, 0, 0),
                        taper_top=1.0):
        """Faceted tapered box/prism in Unity coordinates."""
        cx, cy, cz = center_unity
        sx, sy, sz = size_unity
        hx, hy, hz = sx * 0.5, sy * 0.5, sz * 0.5
        rx, ry, rz = [math.radians(a) for a in rot_euler_deg]
        # Unity Euler XYZ rotation in Unity coords
        rot = Matrix.Rotation(ry, 3, 'Y') @ Matrix.Rotation(rx, 3, 'X') @ Matrix.Rotation(rz, 3, 'Z')
        c = Vector((cx, cy, cz))
        b_ring = [
            c + rot @ Vector((-hx, -hy, -hz)),
            c + rot @ Vector(( hx, -hy, -hz)),
            c + rot @ Vector(( hx, -hy,  hz)),
            c + rot @ Vector((-hx, -hy,  hz)),
        ]
        t_ring = [
            c + rot @ Vector((-hx * taper_top, hy, -hz * taper_top)),
            c + rot @ Vector(( hx * taper_top, hy, -hz * taper_top)),
            c + rot @ Vector(( hx * taper_top, hy,  hz * taper_top)),
            c + rot @ Vector((-hx * taper_top, hy,  hz * taper_top)),
        ]
        self.add_loft([b_ring, t_ring], mat_name, cap_start=True, cap_end=True, closed=True)

    def finalize_object(self, parent=None, location_unity=None, rotation_unity_deg=None):
        """
        Convert bmesh into a flat-shaded Blender mesh object with canonical materials.
        """
        bmesh.ops.recalc_face_normals(self.bm, faces=self.bm.faces)

        mesh = bpy.data.meshes.new(self.name + "Mesh")
        self.bm.to_mesh(mesh)
        self.bm.free()

        # Blender 4.x/5.x safe flat faceted shading (NEVER use deprecated use_auto_smooth)
        if len(mesh.polygons) > 0:
            mesh.polygons.foreach_set("use_smooth", [False] * len(mesh.polygons))
        mesh.update()

        for mat_name in self.materials:
            mesh.materials.append(get_or_create_material(mat_name))

        obj = bpy.data.objects.new(self.name, mesh)
        bpy.context.scene.collection.objects.link(obj)
        if parent is not None:
            obj.parent = parent

        loc = self.pivot if location_unity is None else Vector(location_unity)
        obj.location = u2b(loc.x, loc.y, loc.z)

        if rotation_unity_deg is not None:
            # Map Unity Euler (ux, uy, uz) -> Blender Euler for axis_forward='-Z', axis_up='Y'
            # Unity +X pitch -> Blender +X; Unity +Y yaw -> Blender -Z; Unity +Z roll -> Blender +Y
            ux, uy, uz = [math.radians(a) for a in rotation_unity_deg]
            obj.rotation_mode = 'XYZ'
            obj.rotation_euler = (-ux, uz, -uy)

        return obj


# ==============================================================================
# ANATOMICAL RING & SILHOUETTE GENERATORS (UNITY COORDINATES)
# ==============================================================================

def anatomical_ring(cx, cy, cz, rx, rz, n=10, front_pinch=0.0, back_flat=0.0,
                    chest_bump=0.0, crease_front=0.0, pitch_deg=0.0,
                    waist_indent=0.0, pleat_amp=0.0):
    """
    Generate an anatomically chiseled horizontal cross-section ring in Unity coords.
    angle=0 is +X (right), angle=pi/2 is +Z (front), angle=pi is -X (left), angle=3pi/2 is -Z (back).
    """
    pitch = math.radians(pitch_deg)
    cp, sp = math.cos(pitch), math.sin(pitch)
    pts = []
    for k in range(n):
        ang = 2.0 * math.pi * k / n
        ca = math.cos(ang)
        sa = math.sin(ang)

        lx = ca * rx
        lz = sa * rz

        # Front sternum / face ridge / trouser crease sharpness
        if sa > 0.0:
            if front_pinch != 0.0:
                lx *= (1.0 - front_pinch * (sa ** 1.5))
            if crease_front != 0.0 and abs(ca) < 0.35:
                lz += crease_front * (1.0 - abs(ca) / 0.35)
            if chest_bump != 0.0:
                # Dual sculpted pectoral/bust planar facets
                side_peak = math.exp(-((abs(ca) - 0.52) / 0.34) ** 2)
                lz += chest_bump * sa * side_peak
        else:
            # Slightly flatter anatomical back
            if back_flat != 0.0:
                lz *= (1.0 - back_flat * ((-sa) ** 1.5))

        if waist_indent != 0.0:
            lx *= (1.0 - waist_indent * (abs(ca) ** 2))

        if pleat_amp != 0.0:
            pleat = math.cos(k * math.pi) * pleat_amp
            lx += ca * pleat
            lz += sa * pleat

        # Optional forward/backward ring tilt (for stooped posture or sloped shoulders)
        ry = -lz * sp
        rz_rot = lz * cp
        pts.append((cx + lx, cy + ry, cz + rz_rot))
    return pts


def build_chiseled_head(mesh_builder, scale=1.0, gender="female",
                        pitch_deg=0.0, yaw_deg=0.0, mat="Mat_ActorCoolWhite"):
    """
    Sculpt a graceful art-school planar-faceted faceless head + slender neck.
    Built in HeadGroup local space where pivot (0,0,0) is at base of neck.
    Returns head_top_y (local offset for HeadAnchor) and head_center_y.
    """
    is_fem = (gender == "female")
    # Graceful 7.5-8 head proportions: head height ~0.225-0.238m
    s = scale
    w_scale = 0.94 if is_fem else 1.03
    neck_r = (0.044 if is_fem else 0.052) * s

    # Transform helper for head pitch/yaw around neck top (0, 0.075*s, 0)
    p_rad = math.radians(pitch_deg)
    y_rad = math.radians(yaw_deg)
    rot_m = Matrix.Rotation(y_rad, 3, 'Y') @ Matrix.Rotation(p_rad, 3, 'X')
    head_hinge = Vector((0.0, 0.072 * s, 0.0))

    def xf(pt):
        v = Vector(pt) - head_hinge
        return head_hinge + (rot_m @ v)

    # 1) Slender sculpted neck (starts slightly below pivot so tilts never open a gap!)
    neck_slices = [
        (-0.025 * s, neck_r * 1.24, neck_r * 1.15, -0.005 * s),
        ( 0.015 * s, neck_r * 1.02, neck_r * 0.98,  0.000 * s),
        ( 0.058 * s, neck_r * 0.95, neck_r * 0.94,  0.003 * s),
        ( 0.095 * s, neck_r * 0.98, neck_r * 1.02,  0.006 * s),
    ]
    neck_rings = []
    for y, rx, rz, cz in neck_slices:
        r = anatomical_ring(0.0, y, cz, rx, rz, n=8, back_flat=0.06)
        neck_rings.append([xf(p) if y > 0.05 * s else Vector(p) for p in r])
    mesh_builder.add_loft(neck_rings, mat, cap_start=True, cap_end=True)

    # 2) Chiseled planar-faceted faceless head (10-sided angular portrait planes!)
    # Slices: (local_y, center_z, rx, rz, front_pinch, back_flat, nose_ridge)
    head_slices = [
        (0.074,  0.032, 0.024, 0.034, 0.38, 0.08, 0.004),  # sharp tapered chin point
        (0.098,  0.020, 0.048, 0.062, 0.24, 0.06, 0.008),  # angular jawline
        (0.130,  0.012, 0.064, 0.080, 0.16, 0.05, 0.011),  # sculpted hollow cheek planes
        (0.166,  0.010, 0.075, 0.092, 0.12, 0.04, 0.014),  # bold angular cheekbones
        (0.200,  0.008, 0.076, 0.096, 0.10, 0.04, 0.012),  # planar brow / temple ridge
        (0.236,  0.003, 0.072, 0.093, 0.08, 0.04, 0.005),  # crisp sloped forehead plane
        (0.268, -0.004, 0.058, 0.077, 0.05, 0.05, 0.000),  # upper cranium bevel
        (0.290, -0.008, 0.034, 0.048, 0.02, 0.05, 0.000),  # crown apex facet
    ]
    head_rings = []
    for y, cz, rx, rz, fp, bf, nr in head_slices:
        ring = anatomical_ring(
            0.0, y * s, cz * s,
            rx * s * w_scale, rz * s,
            n=10, front_pinch=fp, back_flat=bf, crease_front=nr * s
        )
        head_rings.append([xf(p) for p in ring])
    mesh_builder.add_loft(head_rings, mat, cap_start=True, cap_end=True)

    # 3) Delicate chiseled ear bevels (subtle planar diamond wedges)
    for side in (-1.0, 1.0):
        ex = side * 0.073 * s * w_scale
        pts = [
            xf((ex, 0.145 * s, -0.008 * s)),
            xf((ex + side * 0.012 * s, 0.168 * s, -0.012 * s)),
            xf((ex + side * 0.008 * s, 0.194 * s, -0.006 * s)),
        ]
        mesh_builder.add_tube(pts, [(0.006 * s, 0.010 * s), (0.008 * s, 0.015 * s), (0.005 * s, 0.009 * s)],
                              mat, n=6, cap_start=True, cap_end=True)

    head_top = xf((0.0, 0.296 * s, -0.004 * s))
    return head_top, xf


def build_sculpted_hand(mesh_builder, wrist_pos, arm_dir, side=1.0,
                        mat="Mat_ActorCoolWhite", scale=1.0, pose="relaxed",
                        wrap_mat=None):
    """
    Sculpt an expressive art-school mannequin hand: tapered palm + angled thumb + tapered fingers.
    arm_dir: unit direction from elbow -> wrist.
    side: +1 for character's right hand, -1 for character's left hand.
    """
    w = Vector(wrist_pos)
    d = Vector(arm_dir).normalized()
    # Palm inward normal points roughly toward body center (-side * X)
    inward_hint = Vector((-side, 0.0, 0.25)).normalized()
    if abs(d.dot(inward_hint)) > 0.9:
        inward_hint = Vector((0.0, 1.0, 0.0))
    palm_side = d.cross(inward_hint).normalized()  # thumb-to-pinky width axis
    palm_norm = palm_side.cross(d).normalized()    # palm face normal
    if palm_norm.x * (-side) < 0:
        palm_norm = -palm_norm
        palm_side = -palm_side
    # Ensure thumb side (+thumb_dir) points generally forward (+Z) or up (+Y)
    thumb_dir = palm_side
    if thumb_dir.z < -0.25 and abs(d.y) > 0.5:
        thumb_dir = -thumb_dir

    s = scale
    palm_len = 0.088 * s
    palm_w = 0.036 * s
    palm_t = 0.015 * s

    # Tapered sculpted palm loft
    p0 = w
    p1 = w + d * (palm_len * 0.45)
    p2 = w + d * palm_len
    palm_rings = []
    for pt, rw, rt in [
        (p0, palm_w * 0.72, palm_t * 0.90),
        (p1, palm_w * 1.02, palm_t * 1.02),
        (p2, palm_w * 0.94, palm_t * 0.78),
    ]:
        ring = []
        for k in range(6):
            ang = 2.0 * math.pi * k / 6
            ring.append(pt + thumb_dir * (math.cos(ang) * rw) + palm_norm * (math.sin(ang) * rt))
        palm_rings.append(ring)
    mesh_builder.add_loft(palm_rings, wrap_mat if wrap_mat else mat, cap_start=True, cap_end=True)

    # Optional Raymond diagonal wrapped wrist/palm bandage coils (bold & vivid like concept_characters_v2!)
    if wrap_mat is not None:
        for i in range(5):
            t = -0.042 * s + i * 0.028 * s
            c = w + d * t
            coil = []
            for k in range(8):
                ang = 2.0 * math.pi * k / 8
                skew = math.sin(ang) * 0.010 * s
                coil.append(c + d * skew + thumb_dir * (math.cos(ang) * palm_w * 1.32)
                            + palm_norm * (math.sin(ang) * palm_t * 1.65))
            coil2 = [pt + d * (0.022 * s) for pt in coil]
            mesh_builder.add_loft([coil, coil2], wrap_mat, cap_start=True, cap_end=True)

    # Distinct angled thumb (2 segments)
    th0 = w + d * (0.022 * s) + thumb_dir * (palm_w * 0.85) + palm_norm * (0.004 * s)
    if pose == "grip":
        th1 = th0 + d * (0.032 * s) + thumb_dir * (0.024 * s) + palm_norm * (0.018 * s)
        th2 = th1 + d * (0.020 * s) - thumb_dir * (0.010 * s) + palm_norm * (0.022 * s)
    elif pose == "pointing":
        th1 = th0 + d * (0.030 * s) + thumb_dir * (0.022 * s) + palm_norm * (0.012 * s)
        th2 = th1 + d * (0.022 * s) + thumb_dir * (0.006 * s) + palm_norm * (0.010 * s)
    else:
        th1 = th0 + d * (0.032 * s) + thumb_dir * (0.022 * s) + palm_norm * (0.006 * s)
        th2 = th1 + d * (0.026 * s) + thumb_dir * (0.008 * s) + palm_norm * (0.010 * s)
    mesh_builder.add_tube([th0, th1, th2], [0.011 * s, 0.009 * s, 0.006 * s], mat, n=6)

    # Tapered sculpted fingers!
    if pose == "pointing":
        # Dramatic accusatory extended index finger (Prosecutor!) + curled remaining fingers
        idx0 = p2 + thumb_dir * (palm_w * 0.55)
        idx1 = idx0 + d * (0.048 * s)
        idx2 = idx1 + d * (0.042 * s)
        mesh_builder.add_tube([idx0, idx1, idx2], [0.0095 * s, 0.008 * s, 0.0055 * s], mat, n=6)
        # Curled middle/ring/pinky block
        curl0 = p2 - thumb_dir * (palm_w * 0.18)
        curl1 = curl0 + d * (0.028 * s) + palm_norm * (0.022 * s)
        curl2 = curl1 - d * (0.018 * s) + palm_norm * (0.024 * s)
        mesh_builder.add_tube([curl0, curl1, curl2],
                              [(0.024 * s, 0.012 * s), (0.022 * s, 0.011 * s), (0.018 * s, 0.009 * s)],
                              mat, n=6)
    elif pose == "grip":
        # Curled gripping finger blade around handle/cup/leash
        f0 = p2
        f1 = f0 + d * (0.036 * s) + palm_norm * (0.024 * s)
        f2 = f1 - d * (0.014 * s) + palm_norm * (0.034 * s)
        f3 = f2 - d * (0.024 * s) + palm_norm * (0.004 * s)
        mesh_builder.add_tube([f0, f1, f2, f3],
                              [(palm_w * 0.88, 0.011 * s), (palm_w * 0.84, 0.010 * s),
                               (palm_w * 0.76, 0.009 * s), (palm_w * 0.64, 0.007 * s)],
                              mat, n=6)
    elif pose == "lap":
        # Gently extended graceful resting fingers
        f0 = p2
        f1 = f0 + d * (0.046 * s) + palm_norm * (0.006 * s)
        f2 = f1 + d * (0.038 * s) + palm_norm * (0.008 * s)
        mesh_builder.add_tube([f0, f1, f2],
                              [(palm_w * 0.86, 0.010 * s), (palm_w * 0.72, 0.008 * s),
                               (palm_w * 0.42, 0.005 * s)],
                              mat, n=6)
    else:
        # Expressive graceful mannequin open hand (index slightly separate + tapered blade)
        idx0 = p2 + thumb_dir * (palm_w * 0.52)
        idx1 = idx0 + d * (0.042 * s) + palm_norm * (0.008 * s)
        idx2 = idx1 + d * (0.036 * s) + palm_norm * (0.012 * s)
        mesh_builder.add_tube([idx0, idx1, idx2], [0.0085 * s, 0.007 * s, 0.0045 * s], mat, n=6)

        f0 = p2 - thumb_dir * (palm_w * 0.15)
        f1 = f0 + d * (0.045 * s) + palm_norm * (0.011 * s)
        f2 = f1 + d * (0.038 * s) + palm_norm * (0.016 * s)
        mesh_builder.add_tube([f0, f1, f2],
                              [(palm_w * 0.62, 0.010 * s), (palm_w * 0.50, 0.008 * s),
                               (palm_w * 0.28, 0.005 * s)],
                              mat, n=6)


def build_sculpted_shoe(mesh_builder, ankle_x, ankle_z, mat="Mat_ActorCoolSlate",
                        style="oxford", foot_yaw_deg=0.0):
    """
    Sculpt a chiseled faceted shoe with sole planted STRICTLY at y = 0.000m.
    """
    yr = math.radians(foot_yaw_deg)
    rot = Matrix.Rotation(yr, 3, 'Y')
    base = Vector((ankle_x, 0.0, ankle_z))

    def pt(lx, ly, lz):
        return base + rot @ Vector((lx, ly, lz))

    if style == "pump":
        # Sleek feminine low-heel court pump
        # Longitudinal profile from heel (-0.055) to tapered toe (+0.165)
        slices = [
            (-0.052, 0.000, 0.068, 0.032),
            (-0.018, 0.000, 0.072, 0.036),
            ( 0.035, 0.004, 0.052, 0.037),
            ( 0.095, 0.000, 0.044, 0.036),
            ( 0.145, 0.000, 0.028, 0.024),
            ( 0.172, 0.005, 0.018, 0.011),
        ]
    elif style == "bare":
        # Sculpted lean foot / minimal sandal
        slices = [
            (-0.052, 0.000, 0.062, 0.034),
            (-0.010, 0.000, 0.072, 0.038),
            ( 0.055, 0.000, 0.052, 0.041),
            ( 0.125, 0.000, 0.034, 0.042),
            ( 0.168, 0.002, 0.020, 0.028),
        ]
    else:
        # Tailored masculine faceted dress oxford
        slices = [
            (-0.062, 0.000, 0.078, 0.038),
            (-0.012, 0.000, 0.088, 0.043),
            ( 0.055, 0.000, 0.068, 0.045),
            ( 0.128, 0.000, 0.046, 0.042),
            ( 0.180, 0.000, 0.030, 0.028),
            ( 0.205, 0.006, 0.020, 0.014),
        ]

    rings = []
    for lz, y_bot, y_top, hw in slices:
        ym = (y_bot + y_top) * 0.55
        rings.append([
            pt(-hw * 0.88, y_bot, lz),
            pt( hw * 0.88, y_bot, lz),
            pt( hw,        ym,    lz),
            pt( hw * 0.55, y_top, lz),
            pt(-hw * 0.55, y_top, lz),
            pt(-hw,        ym,    lz),
        ])
    mesh_builder.add_loft(rings, mat, cap_start=True, cap_end=True)


def build_standing_legs(mesh_builder, hip_y=0.90, hip_x=0.095, gender="female",
                        mat_leg="Mat_ActorCoolWhite", mat_shoe="Mat_ActorCoolSlate",
                        trousers=False, stance_x=0.012, stance_z=0.0,
                        shoe_style=None, start_y_override=None):
    """
    Continuous anatomical standing legs (or crisp creased tailored trousers) planted cleanly at y=0.
    """
    is_fem = (gender == "female")
    if shoe_style is None:
        shoe_style = "pump" if is_fem else "oxford"

    for side in (-1.0, 1.0):
        ax = side * (hip_x + stance_x)
        az = stance_z * side
        hx = side * hip_x
        kx = side * (hip_x + stance_x * 0.45)

        if trousers:
            # Crisp pressed tailored trousers with sharp front pleat crease
            slices = [
                (hip_y + 0.04, hx, 0.000, 0.078, 0.086, 0.008),
                (hip_y * 0.78, hx + side * 0.003, 0.006, 0.072, 0.080, 0.010),
                (hip_y * 0.53, kx, 0.010, 0.062, 0.068, 0.012),
                (hip_y * 0.28, kx + side * 0.005, 0.000, 0.056, 0.062, 0.011),
                (0.068,        ax, az - 0.006, 0.050, 0.058, 0.009),
            ]
        else:
            # Graceful sculpted anatomical mannequin legs (thigh -> knee -> calf -> slender ankle)
            s = 0.94 if is_fem else 1.04
            slices = [
                (hip_y + 0.03, hx, 0.000, 0.068 * s, 0.074 * s, 0.002),
                (hip_y * 0.78, hx + side * 0.002, 0.008, 0.060 * s, 0.066 * s, 0.003),
                (hip_y * 0.54, kx, 0.016, 0.047 * s, 0.050 * s, 0.005),  # sculpted knee
                (hip_y * 0.36, kx + side * 0.003, -0.008, 0.049 * s, 0.055 * s, 0.003),  # sculpted calf muscle
                (hip_y * 0.16, ax, az - 0.008, 0.034 * s, 0.038 * s, 0.002),
                (0.058,        ax, az - 0.006, 0.030 * s, 0.035 * s, 0.001),  # slender ankle
            ]

        if start_y_override is not None:
            # Always overlap generously (+0.16m) inside skirts/shorts/coats so zero gaps can ever appear!
            cutoff = start_y_override + 0.16
            kept = [sl for sl in slices if sl[0] <= cutoff]
            if len(kept) < len(slices):
                # Interpolate exact top slice at cutoff
                above = [sl for sl in slices if sl[0] > cutoff][-1]
                below = kept[0] if kept else slices[-1]
                t = (cutoff - below[0]) / max(1e-5, (above[0] - below[0]))
                top_sl = tuple(below[i] + (above[i] - below[i]) * t for i in range(6))
                slices = [top_sl] + kept
            else:
                slices = kept

        rings = [
            anatomical_ring(x, y, z, rx, rz, n=8, crease_front=cf, back_flat=0.05)
            for (y, x, z, rx, rz, cf) in slices
        ]
        mesh_builder.add_loft(rings, mat_leg, cap_start=True, cap_end=True)
        build_sculpted_shoe(mesh_builder, ax, az, mat=mat_shoe, style=shoe_style,
                            foot_yaw_deg=side * (7.0 if is_fem else 9.0))

    # Seamless sculpted pelvis/trouser hip bridge when legs reach hip_y (eliminates any groin seam!)
    if start_y_override is None or start_y_override >= hip_y - 0.15:
        pb_w = hip_x + (0.068 if is_fem else 0.082)
        pb_d = 0.104 if is_fem else 0.114
        pelv_bridge = [
            anatomical_ring(0.0, hip_y - 0.06, 0.004, pb_w * 0.90, pb_d * 0.88, n=10, back_flat=0.08),
            anatomical_ring(0.0, hip_y + 0.01, 0.002, pb_w * 0.98, pb_d * 0.96, n=10, back_flat=0.08),
            anatomical_ring(0.0, hip_y + 0.07, 0.000, pb_w * 0.95, pb_d * 0.94, n=10, back_flat=0.08),
        ]
        mesh_builder.add_loft(pelv_bridge, mat_leg, cap_start=True, cap_end=True)


def build_seated_legs(mesh_builder, pelvis_y=0.46, hip_x=0.095, gender="female",
                      mat_leg="Mat_ActorCoolWhite", mat_shoe="Mat_ActorCoolSlate",
                      trousers=False, skirt_mat=None, skirt_stripes=None,
                      knee_z=0.42):
    """
    Continuous anatomical seated thighs -> knees -> calves -> planted shoes.
    CRITICAL GROUNDING CONTRACT:
      - Underside of seated pelvis & thighs sits FLUSH at y = pelvis_y (0.460m).
      - Soles of shoes sit FLUSH at y = 0.000m.
    """
    is_fem = (gender == "female")
    shoe_style = "pump" if is_fem else "oxford"
    thigh_r = 0.068 if is_fem else 0.075
    thigh_cy = pelvis_y + thigh_r  # underside == pelvis_y (0.460m)!
    shin_r = 0.048 if is_fem else 0.058

    # Seated pelvis underside cushion block at y = pelvis_y..pelvis_y+0.15
    pelv_w = 0.168 if is_fem else 0.175
    pelv_rings = [
        anatomical_ring(0.0, pelvis_y,        0.015, pelv_w * 0.96, 0.125, n=10, back_flat=0.14),
        anatomical_ring(0.0, pelvis_y + 0.07, 0.010, pelv_w * 1.03, 0.132, n=10, back_flat=0.12),
        anatomical_ring(0.0, pelvis_y + 0.14, 0.000, pelv_w * 0.92, 0.120, n=10, back_flat=0.10),
    ]
    mesh_builder.add_loft(pelv_rings, skirt_mat if skirt_mat else mat_leg, cap_start=True, cap_end=True)

    # If seated skirt/robe, drape a clean continuous faceted skirt shell over both thighs!
    if skirt_mat is not None or skirt_stripes is not None:
        # Drape from waist/pelvis forward across knees & smoothly down past knees (7 rings = 6 crisp bands!)
        z_stops = [-0.04, 0.07, 0.18, 0.29, knee_z - 0.01, knee_z + 0.030, knee_z + 0.048, knee_z + 0.052]
        skirt_rings = []
        for idx, z in enumerate(z_stops):
            t = idx / (len(z_stops) - 1)
            half_w = (pelv_w + 0.018) * (1.0 + 0.08 * min(1.0, t * 1.2))
            if idx <= 4:
                y_top = thigh_cy + thigh_r * (1.12 - 0.10 * (idx / 4.0))
                y_bot = pelvis_y
            elif idx == 5:
                y_top = thigh_cy + thigh_r * 0.65
                y_bot = pelvis_y - 0.05
            elif idx == 6:
                y_top = pelvis_y + 0.02
                y_bot = pelvis_y - 0.12
            else:
                y_top = pelvis_y - 0.08
                y_bot = pelvis_y - 0.19
            ym = (y_top + y_bot) * 0.52
            ring = [
                (-half_w * 0.92, y_bot, z),
                ( 0.0,           y_bot + 0.004, z),
                ( half_w * 0.92, y_bot, z),
                ( half_w,        ym,    z),
                ( half_w * 0.80, y_top - 0.012, z),
                ( half_w * 0.34, y_top, z),
                ( 0.0,           y_top - 0.010, z),
                (-half_w * 0.34, y_top, z),
                (-half_w * 0.80, y_top - 0.012, z),
                (-half_w,        ym,    z),
            ]
            skirt_rings.append(ring)

        if skirt_stripes is not None:
            band_mats = [skirt_stripes[i % len(skirt_stripes)] for i in range(len(skirt_rings) - 1)]
            mesh_builder.add_loft(skirt_rings, skirt_stripes[0], cap_start=True, cap_end=True, ring_mats=band_mats)
        else:
            mesh_builder.add_loft(skirt_rings, skirt_mat, cap_start=True, cap_end=True)

    # Individual sculpted thighs (for trousered/uncovered) + vertical shins + shoes
    for side in (-1.0, 1.0):
        hx = side * hip_x
        kx = side * (hip_x + (0.006 if is_fem else 0.014))
        ax = kx

        if skirt_mat is None and skirt_stripes is None:
            # Continuous thigh -> knee -> calf -> ankle tube!
            pts = [
                (hx, thigh_cy,        0.02),
                (hx * 0.5 + kx * 0.5, thigh_cy - 0.004, knee_z * 0.52),
                (kx, thigh_cy - 0.012, knee_z - 0.02),
                (kx, thigh_cy - 0.055, knee_z + 0.015),
                (kx, 0.30,            knee_z + 0.012),
                (ax, 0.16,            knee_z + 0.004),
                (ax, 0.058,           knee_z - 0.004),
            ]
            rads = [
                (thigh_r * 1.04, thigh_r),
                (thigh_r * 0.96, thigh_r * 0.95),
                (thigh_r * 0.84, thigh_r * 0.84),
                (shin_r * 1.02,  shin_r * 1.02),
                (shin_r * 0.98,  shin_r * 1.04),
                (shin_r * 0.82 if trousers else shin_r * 0.72, shin_r * 0.86 if trousers else shin_r * 0.76),
                (shin_r * 0.78 if trousers else shin_r * 0.62, shin_r * 0.82 if trousers else shin_r * 0.66),
            ]
            mesh_builder.add_tube(pts, rads, mat_leg, n=8, cap_start=True, cap_end=True)
        else:
            # Skirt covers thighs; sculpt clean calves emerging from under skirt hem down to planted shoes!
            pts = [
                (kx, pelvis_y - 0.02, knee_z + 0.008),
                (kx, 0.30,            knee_z + 0.008),
                (ax, 0.16,            knee_z + 0.002),
                (ax, 0.058,           knee_z - 0.004),
            ]
            rads = [
                (shin_r * 0.95, shin_r * 0.98),
                (shin_r * 0.96, shin_r * 1.02),
                (shin_r * 0.70, shin_r * 0.74),
                (shin_r * 0.60, shin_r * 0.64),
            ]
            mesh_builder.add_tube(pts, rads, mat_leg, n=8, cap_start=True, cap_end=True)

        build_sculpted_shoe(mesh_builder, ax, knee_z - 0.004, mat=mat_shoe,
                            style=shoe_style, foot_yaw_deg=side * 5.0)


def build_torso_core(mesh_builder, pelvis_y, shoulder_y, gender="female",
                     stoop_deg=0.0, mat="Mat_ActorCoolWhite",
                     broad_scale=1.0, waist_scale=1.0, hip_scale=1.0,
                     band_mats=None):
    """
    Continuous multi-slice sculpted torso from pelvis -> cinched waist -> ribcage ->
    pectorals/bust -> sloping collarbones -> neck socket.
    Returns dict of key anatomical attachment landmarks (neck_pos, shoulder_l, shoulder_r, waist_y, chest_z).
    """
    is_fem = (gender == "female")
    torso_h = shoulder_y - pelvis_y
    stoop = math.radians(stoop_deg)

    def offset_z(frac):
        # Gentle forward curve for stooped elderly characters (Salamano / Perez)
        return math.sin(stoop) * (frac ** 1.35) * torso_h

    def offset_y(frac):
        return pelvis_y + frac * torso_h - (1.0 - math.cos(stoop)) * (frac ** 1.6) * torso_h * 0.35

    # Normalized anatomical slices: (frac_h, rx, rz, chest_bump, back_flat, front_pinch)
    if is_fem:
        profile = [
            (0.00, 0.156 * hip_scale,   0.106, 0.000, 0.08, 0.04),  # hip base
            (0.16, 0.144 * hip_scale,   0.098, 0.000, 0.08, 0.04),  # upper hip
            (0.36, 0.106 * waist_scale, 0.082, 0.000, 0.10, 0.06),  # cinched graceful waist
            (0.56, 0.128 * broad_scale, 0.094, 0.012, 0.10, 0.04),  # lower ribcage
            (0.74, 0.146 * broad_scale, 0.102, 0.032, 0.10, 0.04),  # chiseled bust plane
            (0.90, 0.172 * broad_scale, 0.090, 0.008, 0.12, 0.06),  # shoulder / collarbone yoke
            (1.00, 0.128 * broad_scale, 0.074, 0.000, 0.12, 0.06),  # sloped trapezius
            (1.06, 0.056,               0.054, 0.000, 0.06, 0.00),  # neck socket
        ]
    else:
        profile = [
            (0.00, 0.162 * hip_scale,   0.112, 0.000, 0.08, 0.04),  # hip/pelvis
            (0.18, 0.150 * hip_scale,   0.104, 0.000, 0.08, 0.04),  # iliac crest
            (0.36, 0.136 * waist_scale, 0.098, 0.000, 0.10, 0.05),  # tapered waist
            (0.58, 0.164 * broad_scale, 0.114, 0.010, 0.10, 0.04),  # mid chest
            (0.76, 0.188 * broad_scale, 0.122, 0.020, 0.10, 0.04),  # broad angular pectorals
            (0.92, 0.214 * broad_scale, 0.106, 0.006, 0.12, 0.05),  # tailored shoulder yoke
            (1.00, 0.148 * broad_scale, 0.084, 0.000, 0.12, 0.05),  # trapezius slope
            (1.06, 0.064,               0.060, 0.000, 0.06, 0.00),  # neck socket
        ]

    rings = []
    for frac, rx, rz, cb, bf, fp in profile:
        y = offset_y(frac)
        z = offset_z(frac)
        ring = anatomical_ring(
            0.0, y, z, rx, rz, n=10,
            front_pinch=fp, back_flat=bf, chest_bump=cb,
            pitch_deg=stoop_deg * frac * 0.55
        )
        rings.append(ring)

    mesh_builder.add_loft(rings, mat, cap_start=True, cap_end=True, ring_mats=band_mats)

    sh_y = offset_y(0.92)
    sh_z = offset_z(0.92)
    sh_x = (0.174 if is_fem else 0.212) * broad_scale
    neck_y = offset_y(1.05)
    neck_z = offset_z(1.05)
    chest_y = offset_y(0.75)
    chest_z = offset_z(0.75) + (0.112 if is_fem else 0.132)
    waist_y = offset_y(0.36)
    waist_z = offset_z(0.36)

    return {
        "neck_pos": Vector((0.0, neck_y, neck_z)),
        "shoulder_r": Vector(( sh_x, sh_y, sh_z)),
        "shoulder_l": Vector((-sh_x, sh_y, sh_z)),
        "chest_front": Vector((0.0, chest_y, chest_z)),
        "waist_pos": Vector((0.0, waist_y, waist_z)),
        "shoulder_x": sh_x,
        "shoulder_y": sh_y,
        "shoulder_z": sh_z,
        "pelvis_y": pelvis_y,
    }


def build_arm_chain(mesh_builder, shoulder_pos, elbow_pos, wrist_pos, side=1.0,
                    gender="female", sleeve_style="bare",
                    mat_skin="Mat_ActorCoolWhite", mat_sleeve="Mat_ActorCoolWhite",
                    mat_lining="Mat_ActorCoolSlate", hand_pose="relaxed",
                    hand_wrap_mat=None):
    """
    Sculpt a continuous articulated arm (shoulder -> elbow -> wrist + sculpted hand)
    with real tailored sleeves (short cuffed, rolled forearm, long fitted, wide judicial bell).
    """
    is_fem = (gender == "female")
    p_sh = Vector(shoulder_pos)
    p_el = Vector(elbow_pos)
    p_wr = Vector(wrist_pos)
    r_sh = 0.044 if is_fem else 0.054
    r_el = 0.036 if is_fem else 0.044
    r_wr = 0.026 if is_fem else 0.033

    # Smooth elbow midpoint for crisp anatomical curvature
    dir_upper = (p_el - p_sh).normalized()
    dir_lower = (p_wr - p_el).normalized()
    p_sh_tucked = p_sh + Vector((-side * 0.010, -0.014, 0.0))
    p_mid_u = p_sh_tucked.lerp(p_el, 0.5)
    p_el_pre = p_el - dir_upper * 0.035
    p_el_post = p_el + dir_lower * 0.035
    p_mid_l = p_el.lerp(p_wr, 0.55)

    # Shoulder deltoid cap tucked cleanly INSIDE torso trapezius line so shoulders slope gracefully!
    p_in = p_sh + Vector((-side * 0.056, -0.016, 0.0))
    p_sh = p_sh_tucked

    if sleeve_style == "bare":
        pts = [p_in, p_sh, p_mid_u, p_el_pre, p_el_post, p_mid_l, p_wr]
        rads = [r_sh * 0.92, r_sh, r_sh * 0.88, r_el, r_el * 0.96, r_wr * 1.18, r_wr]
        mesh_builder.add_tube(pts, rads, mat_skin, n=8)
    elif sleeve_style == "short_cuff":
        # Nurse tailored short sleeve with turned-up cuff band + bare forearm!
        p_cuff_top = p_sh.lerp(p_el, 0.54)
        p_cuff_bot = p_sh.lerp(p_el, 0.68)
        mesh_builder.add_tube(
            [p_in, p_sh, p_cuff_top],
            [r_sh * 1.05, r_sh * 1.18, r_sh * 1.12],
            mat_sleeve, n=8
        )
        # Turned cuff band (crisp wider step)
        mesh_builder.add_tube(
            [p_cuff_top, p_cuff_bot],
            [r_sh * 1.24, r_sh * 1.22],
            mat_sleeve, n=8
        )
        # Bare arm emerging from inside sleeve
        mesh_builder.add_tube(
            [p_cuff_top, p_el_pre, p_el_post, p_mid_l, p_wr],
            [r_el * 0.98, r_el, r_el * 0.96, r_wr * 1.16, r_wr],
            mat_skin, n=8
        )
    elif sleeve_style == "rolled":
        # Raymond / Celeste rolled-up dress shirt sleeves with chunky sculpted cuff folds!
        p_roll_top = p_el.lerp(p_wr, 0.14)
        p_roll_mid = p_el.lerp(p_wr, 0.25)
        p_roll_bot = p_el.lerp(p_wr, 0.34)
        mesh_builder.add_tube(
            [p_in, p_sh, p_mid_u, p_el_pre, p_roll_top],
            [r_sh * 1.12, r_sh * 1.26, r_sh * 1.18, r_el * 1.22, r_el * 1.20],
            mat_sleeve, n=8
        )
        # Crisp folded rolled-cuff ridge
        mesh_builder.add_tube(
            [p_roll_top, p_roll_mid, p_roll_bot],
            [r_el * 1.38, r_el * 1.44, r_el * 1.34],
            mat_sleeve, n=8
        )
        # Bare sculpted forearm & wrist
        mesh_builder.add_tube(
            [p_roll_mid, p_mid_l, p_wr],
            [r_el * 0.94, r_wr * 1.22, r_wr],
            mat_skin, n=8
        )
    elif sleeve_style == "long_tailored":
        # Tailored suit / trench coat / cassock sleeve down to wrist cuff
        p_cuff = p_el.lerp(p_wr, 0.90)
        mesh_builder.add_tube(
            [p_in, p_sh, p_mid_u, p_el_pre, p_el_post, p_mid_l, p_cuff],
            [r_sh * 1.12, r_sh * 1.28, r_sh * 1.18, r_el * 1.24, r_el * 1.20, r_wr * 1.56, r_wr * 1.44],
            mat_sleeve, n=8
        )
        # Inner cuff recess & wrist
        mesh_builder.add_tube([p_cuff, p_wr], [r_wr * 1.24, r_wr * 1.05], mat_lining, n=8)
    elif sleeve_style == "bell_robe":
        # Prosecutor / Judge dramatic wide flared judicial bell sleeve!
        p_cuff = p_el.lerp(p_wr, 0.88)
        mesh_builder.add_tube(
            [p_in, p_sh, p_mid_u, p_el_pre, p_el_post, p_mid_l, p_cuff],
            [(r_sh * 1.15, r_sh * 1.15), (r_sh * 1.35, r_sh * 1.35),
             (r_sh * 1.42, r_sh * 1.38), (r_el * 1.65, r_el * 1.55),
             (r_el * 1.80, r_el * 1.65), (r_wr * 2.75, r_wr * 2.40),
             (r_wr * 3.35, r_wr * 2.90)],
            mat_sleeve, n=8, cap_end=False
        )
        # Dark slate inner bell cuff depth + wrist emerging cleanly
        mesh_builder.add_tube(
            [p_mid_l, p_cuff, p_wr],
            [r_wr * 1.30, r_wr * 2.65, r_wr * 1.05],
            mat_lining, n=8
        )

    build_sculpted_hand(
        mesh_builder, p_wr, dir_lower, side=side,
        mat=mat_skin, scale=0.95 if is_fem else 1.04,
        pose=hand_pose, wrap_mat=hand_wrap_mat
    )
    return p_wr


def build_tailored_collar_and_lapels(mesh_builder, neck_pos, chest_front,
                                     style="notched", width=0.14, depth_y=0.22,
                                     mat="Mat_ActorCoolWhite", mat_inner="Mat_ActorCoolSlate"):
    """
    Sculpt crisp folded dress/coat/shirt collars & faceted lapels framing the chest!
    """
    nx, ny, nz = neck_pos.x, neck_pos.y, neck_pos.z
    cz = chest_front.z

    # Back stand collar wrapping around neck base
    collar_pts = []
    for k in range(7):
        ang = math.radians(-135 + k * 45)  # wraps around back & sides of neck
        collar_pts.append((
            nx + math.sin(ang) * 0.068,
            ny + 0.015,
            nz - math.cos(ang) * 0.064
        ))
    mesh_builder.add_ribbon(collar_pts, 0.044, 0.014, mat, up_hint=(0, 1, 0))

    if style == "shirt":
        # Crisp pointed dress-shirt collar wings (Raymond / Caretaker / Celeste)
        for side in (-1.0, 1.0):
            pts = [
                (nx + side * 0.058, ny + 0.012, nz + 0.018),
                (nx + side * 0.052, ny - 0.022, cz - 0.008),
                (nx + side * 0.018, ny - 0.042, cz + 0.006),
            ]
            mesh_builder.add_ribbon(pts, [0.036, 0.042, 0.022], 0.012, mat, up_hint=(0, 0, 1))
    elif style == "v_nurse":
        # Crisp folded Nurse V-neck lapel collar (concept_characters_v2 leftmost!)
        for side in (-1.0, 1.0):
            pts = [
                (nx + side * 0.064, ny + 0.004, nz + 0.012),
                (nx + side * 0.072, ny - 0.055, cz + 0.008),
                (nx + side * 0.008, ny - 0.145, cz + 0.010),
            ]
            mesh_builder.add_ribbon(pts, [0.032, 0.052, 0.024], 0.012, mat, up_hint=(0, 0, 1))
        # Subtle V-neck shadow recess
        mesh_builder.add_faceted_box(
            (0.0, ny - 0.075, cz - 0.004), (0.048, 0.12, 0.016), mat_inner, taper_top=1.6
        )
    elif style == "notched":
        # Bold faceted blazer/trench/suit notched lapels (Salamano / Boss / RobotWoman / Juror)
        for side in (-1.0, 1.0):
            pts = [
                (nx + side * 0.068, ny + 0.002, nz + 0.014),
                (nx + side * (width * 0.72), ny - depth_y * 0.34, cz + 0.016),
                (nx + side * (width * 0.45), ny - depth_y * 0.68, cz + 0.018),
                (nx + side * 0.016, ny - depth_y, cz + 0.012),
            ]
            mesh_builder.add_ribbon(pts, [0.036, 0.068, 0.056, 0.028], 0.015, mat, up_hint=(0, 0, 1))
        # Inner V-front shirt/lining contrast
        mesh_builder.add_faceted_box(
            (0.0, ny - depth_y * 0.48, cz - 0.004),
            (width * 0.56, depth_y * 0.92, 0.022), mat_inner, taper_top=1.45
        )
    elif style == "jabot":
        # French judicial layered pleated white jabot bib (Prosecutor & Judge!)
        bib_rings = [
            [(-0.040, ny - 0.012, cz - 0.006), (0.040, ny - 0.012, cz - 0.006),
             (0.044, ny - 0.012, cz + 0.016), (-0.044, ny - 0.012, cz + 0.016)],
            [(-0.052, ny - 0.110, cz + 0.004), (0.052, ny - 0.110, cz + 0.004),
             (0.058, ny - 0.110, cz + 0.030), (-0.058, ny - 0.110, cz + 0.030)],
            [(-0.064, ny - 0.215, cz + 0.002), (0.064, ny - 0.215, cz + 0.002),
             (0.068, ny - 0.215, cz + 0.026), (-0.068, ny - 0.215, cz + 0.026)],
        ]
        mesh_builder.add_loft(bib_rings, mat, cap_start=True, cap_end=True)
    elif style == "roman":
        # Priest standing clerical collar + crisp white tab (Chaplain!)
        ring0 = anatomical_ring(nx, ny - 0.008, nz, 0.068, 0.066, n=10)
        ring1 = anatomical_ring(nx, ny + 0.032, nz, 0.064, 0.062, n=10)
        mesh_builder.add_loft([ring0, ring1], mat_inner, cap_start=True, cap_end=True)
        mesh_builder.add_faceted_box(
            (0.0, ny + 0.012, nz + 0.064), (0.034, 0.030, 0.012), mat
        )


def create_empty(name, location_unity, parent=None):
    """Create an Empty anchor at exact Unity local coordinates (relative to parent if parented)."""
    empty = bpy.data.objects.new(name, None)
    bpy.context.scene.collection.objects.link(empty)
    empty.empty_display_size = 0.08
    if parent is not None:
        empty.parent = parent
    loc = Vector(location_unity)
    empty.location = u2b(loc.x, loc.y, loc.z)
    return empty
