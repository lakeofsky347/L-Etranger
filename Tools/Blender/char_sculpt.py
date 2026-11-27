"""
High-Precision Planar-Faceted Anatomical & Tailored Garment Sculpting Library
for Outstander V4 Character Pipeline (Blender 4.x / 5.x).

All sculpting helpers work in intuitive Unity space:
  +X = character's right
  +Y = up (feet planted cleanly at y = 0.000m, seated pelvis underside at y = 0.460m)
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
# FROZEN ART BIBLE MATERIAL PREVIEW COLORS (auto-mapped in Unity by slot name)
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
    """Get or create a Blender material with exact canonical slot name."""
    mat = bpy.data.materials.get(name)
    if mat is None:
        mat = bpy.data.materials.new(name=name)
        mat.use_nodes = True
        bsdf = mat.node_tree.nodes.get("Principled BSDF")
        rgba = MATERIAL_COLORS.get(name, (0.8, 0.8, 0.8, 1.0))
        if bsdf is not None:
            bsdf.inputs["Base Color"].default_value = rgba
            bsdf.inputs["Roughness"].default_value = 0.52 if name.startswith("Mat_") else 0.32
        mat.diffuse_color = rgba
    return mat


def _quad_area(v0, v1, v2, v3):
    a = (v1 - v0).cross(v2 - v0).length * 0.5
    b = (v2 - v0).cross(v3 - v0).length * 0.5
    return a + b


def _tri_area(v0, v1, v2):
    return (v1 - v0).cross(v2 - v0).length * 0.5


class SculptMesh:
    """
    Multi-material bmesh builder in Unity coordinates.
    Builds continuous, watertight, flat-shaded planar-faceted geometry with zero degenerate faces.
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
        # Skip degenerate faces with duplicate verts or near-zero area
        uniq = []
        for v in verts:
            if not uniq or (v.co - uniq[-1].co).length > 1e-6:
                uniq.append(v)
        if len(uniq) >= 2 and (uniq[0].co - uniq[-1].co).length <= 1e-6:
            uniq.pop()
        if len(uniq) < 3:
            return None
        if len(uniq) == 3:
            if _tri_area(uniq[0].co, uniq[1].co, uniq[2].co) < 1e-9:
                return None
        elif len(uniq) == 4:
            if _quad_area(uniq[0].co, uniq[1].co, uniq[2].co, uniq[3].co) < 1e-9:
                return None
        mi = self.mat_idx(mat_name)
        try:
            f = self.bm.faces.new(uniq)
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

    def add_cloth_panel(self, grid_unity, thickness, mat_name, mat_inner=None,
                        closed_u=False, row_mats=None):
        """
        Build a TRUE watertight 3D cloth shell from a 2D parametric grid of Unity points
        grid_unity[row][col] (rows = vertical/lengthwise, cols = circumferential/widthwise).
        Extrudes outward +thickness*0.5 and inward -thickness*0.5 along smooth vertex normals
        and stitches ALL boundary rims cleanly! Ideal for open overcoats, flared skirts/robes,
        lapels, draped aprons, jabots, and handkerchiefs.
        """
        n_rows = len(grid_unity)
        n_cols = len(grid_unity[0])
        if n_rows < 2 or n_cols < 2:
            return
        pts = [[Vector(p) for p in row] for row in grid_unity]
        inner_mat = mat_inner if mat_inner is not None else mat_name
        half_t = thickness * 0.5

        # Compute smooth per-vertex normals in Unity space
        outer_verts = []
        inner_verts = []
        for r in range(n_rows):
            o_row = []
            i_row = []
            for c in range(n_cols):
                # Row tangent (v)
                if r == 0:
                    tv = pts[1][c] - pts[0][c]
                elif r == n_rows - 1:
                    tv = pts[r][c] - pts[r - 1][c]
                else:
                    tv = pts[r + 1][c] - pts[r - 1][c]

                # Col tangent (u)
                if closed_u:
                    tu = pts[r][(c + 1) % n_cols] - pts[r][(c - 1) % n_cols]
                elif c == 0:
                    tu = pts[r][1] - pts[r][0]
                elif c == n_cols - 1:
                    tu = pts[r][c] - pts[r][c - 1]
                else:
                    tu = pts[r][c + 1] - pts[r][c - 1]

                nrm = tu.cross(tv)
                if nrm.length < 1e-6:
                    nrm = Vector((0, 0, 1))
                else:
                    nrm.normalize()

                p = pts[r][c]
                o_row.append(self.bm.verts.new(self._to_local_b(p + nrm * half_t)))
                i_row.append(self.bm.verts.new(self._to_local_b(p - nrm * half_t)))
            outer_verts.append(o_row)
            inner_verts.append(i_row)

        col_count = n_cols if closed_u else (n_cols - 1)

        # Outer & inner faces
        for r in range(n_rows - 1):
            m_out = row_mats[r] if row_mats is not None else mat_name
            m_in = row_mats[r] if (row_mats is not None and mat_inner is None) else inner_mat
            for c in range(col_count):
                cn = (c + 1) % n_cols
                self.add_face([outer_verts[r][c], outer_verts[r][cn], outer_verts[r + 1][cn], outer_verts[r + 1][c]], m_out)
                self.add_face([inner_verts[r][cn], inner_verts[r][c], inner_verts[r + 1][c], inner_verts[r + 1][cn]], m_in)

        # Stitch top & bottom rims
        m_top = row_mats[0] if row_mats is not None else mat_name
        m_bot = row_mats[-1] if row_mats is not None else mat_name
        for c in range(col_count):
            cn = (c + 1) % n_cols
            self.add_face([outer_verts[0][cn], outer_verts[0][c], inner_verts[0][c], inner_verts[0][cn]], m_top)
            self.add_face([outer_verts[-1][c], outer_verts[-1][cn], inner_verts[-1][cn], inner_verts[-1][c]], m_bot)

        # Stitch left & right rims if open panel
        if not closed_u:
            for r in range(n_rows - 1):
                m_edge = row_mats[r] if row_mats is not None else mat_name
                self.add_face([outer_verts[r][0], outer_verts[r + 1][0], inner_verts[r + 1][0], inner_verts[r][0]], m_edge)
                self.add_face([outer_verts[r + 1][-1], outer_verts[r][-1], inner_verts[r][-1], inner_verts[r + 1][-1]], m_edge)

    def add_tube(self, points_unity, radii, mat_name, n=12, cap_start=True,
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

    def add_cloth_strip(self, points_unity, normals_unity, widths, thickness, mat_name,
                        bevel=0.22):
        """
        Twist-free 3D beveled cloth strip (sash, strap, lapel, tie, collar, bandage tail)
        where each point specifies an explicit outward surface normal!
        Uses an 8-facet beveled rectangular cross-section so light catches the cloth edges crisply.
        """
        pts = [Vector(p) for p in points_unity]
        if len(pts) < 2:
            return
        if isinstance(normals_unity, Vector) or (
            isinstance(normals_unity, (tuple, list)) and len(normals_unity) == 3 and isinstance(normals_unity[0], (int, float))
        ):
            nrms = [Vector(normals_unity).normalized()] * len(pts)
        else:
            nrms = [Vector(n).normalized() for n in normals_unity]

        rings = []
        for i, p in enumerate(pts):
            if i == 0:
                t = (pts[1] - pts[0])
            elif i == len(pts) - 1:
                t = (pts[-1] - pts[-2])
            else:
                t = (pts[i + 1] - pts[i - 1])
            if t.length < 1e-6:
                t = Vector((0, 1, 0))
            t.normalize()

            nrm = nrms[i]
            # Orthogonalize normal against tangent
            nrm = nrm - t * nrm.dot(t)
            if nrm.length < 1e-4:
                alt = Vector((0, 0, 1)) if abs(t.z) < 0.85 else Vector((1, 0, 0))
                nrm = alt - t * alt.dot(t)
            nrm.normalize()
            side = t.cross(nrm).normalized()

            w = (float(widths[i]) if isinstance(widths, (list, tuple)) else float(widths)) * 0.5
            th = float(thickness) * 0.5
            bw = w * (1.0 - bevel)
            bt = th * (1.0 - bevel * 0.6)

            rings.append([
                p - side * bw - nrm * th,
                p + side * bw - nrm * th,
                p + side * w  - nrm * bt,
                p + side * w  + nrm * bt,
                p + side * bw + nrm * th,
                p - side * bw + nrm * th,
                p - side * w  + nrm * bt,
                p - side * w  - nrm * bt,
            ])
        self.add_loft(rings, mat_name, cap_start=True, cap_end=True, closed=True)

    def add_ribbon(self, points_unity, widths, thickness, mat_name, up_hint=None):
        """Back-compatible wrapper using twist-free parallel-transport surface normals."""
        pts = [Vector(p) for p in points_unity]
        if len(pts) < 2:
            return
        hint = Vector(up_hint).normalized() if up_hint is not None else Vector((0, 0, 1))
        nrms = []
        prev_n = None
        for i in range(len(pts)):
            t = (pts[1] - pts[0]) if i == 0 else ((pts[-1] - pts[-2]) if i == len(pts) - 1 else (pts[i + 1] - pts[i - 1]))
            t = t.normalized() if t.length > 1e-6 else Vector((0, 1, 0))
            cand = hint if prev_n is None else prev_n
            n = cand - t * cand.dot(t)
            if n.length < 1e-4:
                alt = Vector((0, 0, 1)) if abs(t.z) < 0.8 else Vector((1, 0, 0))
                n = alt - t * alt.dot(t)
            n.normalize()
            prev_n = n
            nrms.append(n)
        self.add_cloth_strip(pts, nrms, widths, thickness, mat_name, bevel=0.18)

    def add_beveled_box(self, center_unity, size_unity, mat_name, rot_euler_deg=(0, 0, 0),
                        taper_top=1.0, bevel=0.16):
        """Crisp 8-sided chamfered box/prism in Unity coordinates."""
        cx, cy, cz = center_unity
        sx, sy, sz = size_unity
        hx, hy, hz = sx * 0.5, sy * 0.5, sz * 0.5
        rx, ry, rz = [math.radians(a) for a in rot_euler_deg]
        rot = Matrix.Rotation(ry, 3, 'Y') @ Matrix.Rotation(rx, 3, 'X') @ Matrix.Rotation(rz, 3, 'Z')
        c = Vector((cx, cy, cz))

        def make_ring(y_off, sc):
            ax = hx * sc
            az = hz * sc
            bx = ax * (1.0 - bevel)
            bz = az * (1.0 - bevel)
            local_pts = [
                (-bx, y_off, -az), ( bx, y_off, -az),
                ( ax, y_off, -bz), ( ax, y_off,  bz),
                ( bx, y_off,  az), (-bx, y_off,  az),
                (-ax, y_off,  bz), (-ax, y_off, -bz),
            ]
            return [c + rot @ Vector(p) for p in local_pts]

        by = hy * (1.0 - bevel * 0.5)
        rings = [
            make_ring(-hy, 0.90),
            make_ring(-by, 1.00),
            make_ring( by, taper_top),
            make_ring( hy, taper_top * 0.90),
        ]
        self.add_loft(rings, mat_name, cap_start=True, cap_end=True, closed=True)

    def add_faceted_box(self, center_unity, size_unity, mat_name, rot_euler_deg=(0, 0, 0),
                        taper_top=1.0):
        self.add_beveled_box(center_unity, size_unity, mat_name, rot_euler_deg=rot_euler_deg,
                             taper_top=taper_top, bevel=0.14)

    def finalize_object(self, parent=None, location_unity=None, rotation_unity_deg=None):
        """Convert bmesh into a clean flat-shaded Blender mesh object with canonical materials."""
        bmesh.ops.recalc_face_normals(self.bm, faces=self.bm.faces)

        mesh = bpy.data.meshes.new(self.name + "Mesh")
        self.bm.to_mesh(mesh)
        self.bm.free()

        # Blender 4.x/5.x safe crisp flat faceted shading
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
            ux, uy, uz = [math.radians(a) for a in rotation_unity_deg]
            obj.rotation_mode = 'XYZ'
            obj.rotation_euler = (-ux, uz, -uy)

        return obj


# ==============================================================================
# HIGH-PRECISION ANATOMICAL CROSS-SECTION GENERATOR (UNITY COORDS)
# ==============================================================================

def anatomical_ring(cx, cy, cz, rx, rz, n=16, front_pinch=0.0, back_flat=0.0,
                    chest_bump=0.0, sternum_dip=0.0, spine_dip=0.0,
                    crease_front=0.0, crease_back=0.0, pitch_deg=0.0,
                    waist_indent=0.0, pleat_amp=0.0, pleat_freq=None,
                    cheek_flare=0.0, orbit_recess=0.0, clav_ridge=0.0):
    """
    Generate an anatomically chiseled horizontal cross-section ring in Unity coords.
    angle=0 is +X (right), pi/2 is +Z (front), pi is -X (left), 3pi/2 is -Z (back).
    Supports planar facial anatomy, torso musculature, trouser creases, and box pleats.
    """
    pitch = math.radians(pitch_deg)
    cp, sp = math.cos(pitch), math.sin(pitch)
    pts = []
    pf = pleat_freq if pleat_freq is not None else (n // 2)

    for k in range(n):
        ang = 2.0 * math.pi * k / n
        ca = math.cos(ang)
        sa = math.sin(ang)

        lx = ca * rx
        lz = sa * rz

        if sa > 0.0:
            if front_pinch != 0.0:
                lx *= (1.0 - front_pinch * (sa ** 1.45))
            if crease_front != 0.0 and abs(ca) < 0.32:
                lz += crease_front * ((1.0 - abs(ca) / 0.32) ** 1.3)
            if chest_bump != 0.0:
                # Dual sculpted pectoral / bust planar facets with crisp central sternum valley
                side_peak = math.exp(-((abs(ca) - 0.48) / 0.30) ** 2)
                lz += chest_bump * (sa ** 0.8) * side_peak
            if sternum_dip != 0.0 and abs(ca) < 0.28:
                lz -= sternum_dip * (1.0 - abs(ca) / 0.28)
            if cheek_flare != 0.0:
                # High planar zygomatic cheekbones at +/-55 deg from nose
                cheek = math.exp(-((abs(ca) - 0.72) / 0.24) ** 2) * max(0.0, sa)
                lx += (1.0 if ca >= 0 else -1.0) * cheek_flare * cheek
                lz += cheek_flare * 0.45 * cheek
            if orbit_recess != 0.0:
                # Subtle faceless recessed eye-socket planes on either side of nasal ridge
                eye = math.exp(-((abs(ca) - 0.36) / 0.20) ** 2) * (sa ** 1.2)
                lz -= orbit_recess * eye
            if clav_ridge != 0.0:
                # Sculpted collarbone ridge across upper front yoke
                clav = math.exp(-((abs(ca) - 0.55) / 0.32) ** 2) * sa
                lz += clav_ridge * clav
        else:
            if back_flat != 0.0:
                lz *= (1.0 - back_flat * ((-sa) ** 1.4))
            if spine_dip != 0.0 and abs(ca) < 0.26:
                lz += spine_dip * (1.0 - abs(ca) / 0.26)  # pushes slightly forward (+Z) inward
            if crease_back != 0.0 and abs(ca) < 0.30:
                lz -= crease_back * ((1.0 - abs(ca) / 0.30) ** 1.3)

        if waist_indent != 0.0:
            lx *= (1.0 - waist_indent * (abs(ca) ** 2))

        if pleat_amp != 0.0:
            # Sculpted architectural box/knife pleat waves around circumference
            pleat = math.cos(pf * ang) * pleat_amp
            # Slightly sharpen pleat ridges for crisp light/shadow facets
            pleat_sharp = math.copysign(abs(pleat) ** 0.85, pleat) * (abs(pleat_amp) ** 0.15)
            lx += ca * pleat_sharp
            lz += sa * pleat_sharp

        ry = -lz * sp
        rz_rot = lz * cp
        pts.append((cx + lx, cy + ry, cz + rz_rot))
    return pts


# ==============================================================================
# 1. CHISELED ART-SCHOOL FACELESS HEAD & SCULPTED NECK (~650-800 tris)
# ==============================================================================

def build_chiseled_head(mesh_builder, scale=1.0, gender="female",
                        pitch_deg=0.0, yaw_deg=0.0, mat="Mat_ActorCoolWhite"):
    """
    Sculpt a museum-grade Asaro-style planar-faceted faceless head + anatomical neck.
    Built in HeadGroup local space where pivot (0,0,0) is at base of neck.
    Returns (head_top_local_vec, xf_fn).
    """
    is_fem = (gender == "female")
    s = scale
    w_scale = 0.92 if is_fem else 1.03
    neck_r = (0.042 if is_fem else 0.051) * s

    p_rad = math.radians(pitch_deg)
    y_rad = math.radians(yaw_deg)
    rot_m = Matrix.Rotation(y_rad, 3, 'Y') @ Matrix.Rotation(p_rad, 3, 'X')
    head_hinge = Vector((0.0, 0.072 * s, 0.0))

    def xf(pt):
        v = Vector(pt) - head_hinge
        return head_hinge + (rot_m @ v)

    # 1) Graceful sculpted neck with sternocleidomastoid V-muscles & trapezius flare
    neck_slices = [
        # (y, rx, rz, cz, sterno_bump, spine_dip)
        (-0.028 * s, neck_r * 1.38, neck_r * 1.24, -0.008 * s, 0.005 * s, 0.003 * s),
        (-0.004 * s, neck_r * 1.15, neck_r * 1.08, -0.003 * s, 0.004 * s, 0.002 * s),
        ( 0.022 * s, neck_r * 0.98, neck_r * 0.96,  0.000 * s, 0.003 * s, 0.002 * s),
        ( 0.048 * s, neck_r * 0.94, neck_r * 0.93,  0.002 * s, 0.002 * s, 0.001 * s),
        ( 0.074 * s, neck_r * 0.96, neck_r * 0.96,  0.004 * s, 0.001 * s, 0.001 * s),
        ( 0.100 * s, neck_r * 1.04, neck_r * 1.06,  0.005 * s, 0.000 * s, 0.000 * s),
    ]
    neck_rings = []
    for y, rx, rz, cz, sb, sd in neck_slices:
        r = anatomical_ring(0.0, y, cz, rx, rz, n=14, back_flat=0.06,
                            chest_bump=sb, spine_dip=sd)
        blend = max(0.0, min(1.0, (y - 0.02 * s) / (0.06 * s)))
        neck_rings.append([Vector(p).lerp(xf(p), blend) for p in r])
    mesh_builder.add_loft(neck_rings, mat, cap_start=True, cap_end=True)

    # 2) Chiseled planar-faceted faceless head (16-sided x 14 vertical portrait stations!)
    # (y, cz, rx, rz, front_pinch, back_flat, nose_ridge, cheek_flare, orbit_recess)
    jaw_w = 0.90 if is_fem else 1.04
    head_slices = [
        (0.072,  0.036, 0.018 * jaw_w, 0.026, 0.42, 0.10, 0.003, 0.000, 0.000),  # tapered chin apex
        (0.086,  0.028, 0.036 * jaw_w, 0.048, 0.34, 0.08, 0.005, 0.000, 0.000),  # chin bevel
        (0.104,  0.019, 0.052 * jaw_w, 0.067, 0.25, 0.06, 0.007, 0.000, 0.000),  # crisp mandibular jawline
        (0.124,  0.014, 0.061 * jaw_w, 0.078, 0.20, 0.05, 0.009, 0.002, 0.000),  # lower cheek hollow
        (0.144,  0.011, 0.068,         0.085, 0.16, 0.05, 0.011, 0.006, 0.000),  # sculpted sub-malar plane
        (0.164,  0.010, 0.074,         0.091, 0.13, 0.04, 0.014, 0.010, 0.002),  # high angular cheekbones!
        (0.180,  0.009, 0.075,         0.092, 0.12, 0.04, 0.015, 0.005, 0.007),  # recessed eye-socket orbital plane!
        (0.194,  0.009, 0.076,         0.095, 0.11, 0.04, 0.014, 0.002, 0.004),  # upper orbital / glabella
        (0.208,  0.008, 0.077,         0.098, 0.09, 0.04, 0.011, 0.000, 0.000),  # crisp planar brow ridge!
        (0.226,  0.005, 0.075,         0.096, 0.08, 0.04, 0.006, 0.000, 0.000),  # lower forehead plane
        (0.246,  0.000, 0.070,         0.091, 0.06, 0.04, 0.002, 0.000, 0.000),  # upper forehead slope
        (0.266, -0.005, 0.059,         0.078, 0.04, 0.05, 0.000, 0.000, 0.000),  # parietal cranium bevel
        (0.284, -0.008, 0.042,         0.057, 0.02, 0.05, 0.000, 0.000, 0.000),  # upper crown facet
        (0.295, -0.009, 0.020,         0.028, 0.00, 0.04, 0.000, 0.000, 0.000),  # crown apex
    ]
    head_rings = []
    for y, cz, rx, rz, fp, bf, nr, cf, orb in head_slices:
        ring = anatomical_ring(
            0.0, y * s, cz * s,
            rx * s * w_scale, rz * s,
            n=16, front_pinch=fp, back_flat=bf,
            crease_front=nr * s, cheek_flare=cf * s, orbit_recess=orb * s
        )
        head_rings.append([xf(p) for p in ring])
    mesh_builder.add_loft(head_rings, mat, cap_start=True, cap_end=True)

    # 3) Sculpted anatomical planar ear shells (outer helix curve + recessed lobe/concha)
    for side in (-1.0, 1.0):
        ex = side * 0.072 * s * w_scale
        # Outer ear shell loft
        ear_pts = [
            xf((ex - side * 0.002 * s, 0.140 * s, -0.004 * s)),  # earlobe base
            xf((ex + side * 0.009 * s, 0.148 * s, -0.011 * s)),  # lower helix
            xf((ex + side * 0.014 * s, 0.168 * s, -0.016 * s)),  # mid outer helix
            xf((ex + side * 0.012 * s, 0.189 * s, -0.012 * s)),  # upper helix crest
            xf((ex + side * 0.003 * s, 0.197 * s, -0.002 * s)),  # anterior root
        ]
        ear_rads = [
            (0.005 * s, 0.007 * s),
            (0.007 * s, 0.011 * s),
            (0.008 * s, 0.015 * s),
            (0.007 * s, 0.013 * s),
            (0.004 * s, 0.007 * s),
        ]
        mesh_builder.add_tube(ear_pts, ear_rads, mat, n=8, cap_start=True, cap_end=True)

    head_top = xf((0.0, 0.298 * s, -0.006 * s))
    return head_top, xf


# ==============================================================================
# 2. HIGH-PRECISION ARTICULATED 5-FINGER SCULPTED HANDS (~400 tris per hand!)
# ==============================================================================

def build_sculpted_hand(mesh_builder, wrist_pos, arm_dir, side=1.0,
                        mat="Mat_ActorCoolWhite", scale=1.0, pose="relaxed",
                        wrap_mat=None):
    """
    Sculpt a true high-precision 5-finger articulated mannequin hand:
      - Contoured 10-facet palm with carpal transition, thenar thumb pad, and knuckle ridge
      - Individually sculpted multi-phalanx thumb + index + middle + ring + pinky fingers
      - Optional Raymond multi-strip magenta hand bandage cleanly wrapped OUTSIDE the palm (zero clipping!)
    """
    w = Vector(wrist_pos)
    d = Vector(arm_dir).normalized()

    # Robust orthonormal hand frame:
    #   d         = wrist -> fingertip axis
    #   palm_norm = palm face normal pointing generally inward toward body / cupped direction
    #   thumb_dir = axis from pinky -> thumb (generally forward +Z or up +Y)
    if pose == "pointing":
        # Pointing arm goes mostly +Z; palm faces inward (-side * X), thumb points UP (+Y)!
        up_ref = Vector((0.0, 1.0, 0.0))
        thumb_dir = (up_ref - d * up_ref.dot(d)).normalized()
        palm_norm = thumb_dir.cross(d).normalized()
        if palm_norm.x * (-side) < 0:
            palm_norm = -palm_norm
    elif pose == "lap":
        # Resting palm downward (-Y) onto thigh, thumb points inward (-side * X)
        down_ref = Vector((0.0, -1.0, 0.0))
        palm_norm = (down_ref - d * down_ref.dot(d)).normalized()
        thumb_dir = Vector((-side, 0.0, 0.0))
        thumb_dir = (thumb_dir - d * thumb_dir.dot(d) - palm_norm * thumb_dir.dot(palm_norm)).normalized()
    else:
        inward_hint = Vector((-side, 0.0, 0.22)).normalized()
        if abs(d.dot(inward_hint)) > 0.88:
            inward_hint = Vector((0.0, 1.0, 0.0))
        thumb_dir = d.cross(inward_hint).normalized()
        palm_norm = thumb_dir.cross(d).normalized()
        if palm_norm.x * (-side) < 0:
            palm_norm = -palm_norm
            thumb_dir = -thumb_dir
        if thumb_dir.z < -0.20 and abs(d.y) > 0.45:
            thumb_dir = -thumb_dir

    s = scale
    palm_len = 0.088 * s
    palm_w = 0.039 * s
    palm_t = 0.015 * s

    # 1) Contoured anatomical palm loft (5 slices x 10 facets)
    palm_profile = [
        (-0.008 * s, palm_w * 0.68, palm_t * 0.96,  0.000),  # wrist carpus overlap
        ( 0.016 * s, palm_w * 0.86, palm_t * 1.08,  0.003),  # thenar pad swell
        ( 0.044 * s, palm_w * 1.02, palm_t * 1.02,  0.002),  # mid metacarpal palm
        ( 0.072 * s, palm_w * 1.04, palm_t * 0.92, -0.002),  # sculpted knuckle ridge
        ( 0.090 * s, palm_w * 0.92, palm_t * 0.72, -0.002),  # finger web base
    ]
    palm_rings = []
    for dist, rw, rt, arch in palm_profile:
        c = w + d * dist
        ring = []
        for k in range(10):
            ang = 2.0 * math.pi * k / 10
            ca, sa = math.cos(ang), math.sin(ang)
            # Subtle palm cup concavity & dorsal knuckle arch
            cup = (-0.0025 * s if sa > 0.3 else 0.002 * s) * (1.0 - abs(ca))
            # Thenar pad bulge on thumb side (+ca, +sa)
            thenar = (0.004 * s if (ca > 0.2 and sa > 0.1 and dist < 0.05 * s) else 0.0)
            pt = c + thumb_dir * (ca * rw) + palm_norm * (sa * rt + arch * s + cup + thenar)
            ring.append(pt)
        palm_rings.append(ring)
    mesh_builder.add_loft(palm_rings, mat, cap_start=True, cap_end=True)

    # 2) Optional Raymond vivid MAGENTA multi-strip hand wrap (cleanly outside palm & lower wrist!)
    if wrap_mat is not None:
        # 7 overlapping diagonal gauze wraps covering lower wrist -> palm -> knuckles -> thumb base!
        for i in range(7):
            t0 = -0.056 * s + i * 0.022 * s
            t1 = t0 + 0.022 * s
            skew_dir = 1.0 if (i % 2 == 0) else -0.85
            r_scale = 1.08 + (0.07 if i in (2, 3, 4) else 0.03)
            w_fac = 0.88 if i == 0 else (0.98 if i == 1 else (1.18 if i < 6 else 1.10))
            t_fac = 1.24 if i == 0 else (1.36 if i == 1 else 1.54)
            band_rings = []
            for tt in (t0, (t0 + t1) * 0.5, t1):
                bulge = 1.05 if tt == (t0 + t1) * 0.5 else 1.00
                ring = []
                for k in range(12):
                    ang = 2.0 * math.pi * k / 12
                    ca, sa = math.cos(ang), math.sin(ang)
                    skew = ca * 0.010 * s * skew_dir
                    pt = (w + d * (tt + skew)
                          + thumb_dir * (ca * palm_w * w_fac * r_scale * bulge)
                          + palm_norm * (sa * palm_t * t_fac * r_scale * bulge))
                    ring.append(pt)
                band_rings.append(ring)
            mesh_builder.add_loft(band_rings, wrap_mat, cap_start=True, cap_end=True)

        # Diagonal figure-eight thumb-web wrap strap
        fig8_pts = []
        fig8_nrms = []
        for k in range(9):
            u = k / 8.0
            ang = -0.5 * math.pi + u * 2.0 * math.pi
            ca, sa = math.cos(ang), math.sin(ang)
            dist = (0.025 + 0.050 * (0.5 + 0.5 * math.sin(ang))) * s
            nrm = (thumb_dir * ca + palm_norm * sa).normalized()
            pt = w + d * dist + thumb_dir * (ca * palm_w * 1.24) + palm_norm * (sa * palm_t * 1.56)
            fig8_pts.append(pt)
            fig8_nrms.append(nrm)
        mesh_builder.add_cloth_strip(fig8_pts, fig8_nrms, 0.018 * s, 0.007 * s, wrap_mat, bevel=0.2)

    # 3) Articulated 3-segment Thumb (metacarpal + proximal + distal phalanges)
    th_base = w + d * (0.022 * s) + thumb_dir * (palm_w * 0.82) + palm_norm * (0.005 * s)
    if pose == "grip":
        th_p1 = th_base + d * (0.028 * s) + thumb_dir * (0.026 * s) + palm_norm * (0.022 * s)
        th_p2 = th_p1   + d * (0.020 * s) + thumb_dir * (0.004 * s) + palm_norm * (0.024 * s)
        th_p3 = th_p2   + d * (0.012 * s) - thumb_dir * (0.016 * s) + palm_norm * (0.014 * s)
    elif pose == "pointing":
        th_p1 = th_base + d * (0.030 * s) + thumb_dir * (0.028 * s) + palm_norm * (0.010 * s)
        th_p2 = th_p1   + d * (0.024 * s) + thumb_dir * (0.016 * s) + palm_norm * (0.008 * s)
        th_p3 = th_p2   + d * (0.018 * s) + thumb_dir * (0.005 * s) + palm_norm * (0.004 * s)
    elif pose == "lap":
        th_p1 = th_base + d * (0.028 * s) + thumb_dir * (0.022 * s) + palm_norm * (0.005 * s)
        th_p2 = th_p1   + d * (0.024 * s) + thumb_dir * (0.010 * s) + palm_norm * (0.004 * s)
        th_p3 = th_p2   + d * (0.018 * s) + thumb_dir * (0.002 * s) + palm_norm * (0.002 * s)
    else:
        th_p1 = th_base + d * (0.028 * s) + thumb_dir * (0.025 * s) + palm_norm * (0.008 * s)
        th_p2 = th_p1   + d * (0.024 * s) + thumb_dir * (0.010 * s) + palm_norm * (0.010 * s)
        th_p3 = th_p2   + d * (0.018 * s) + thumb_dir * (0.000 * s) + palm_norm * (0.010 * s)

    mesh_builder.add_tube(
        [th_base, th_p1, th_p2, th_p3],
        [0.0125 * s, 0.0102 * s, 0.0086 * s, 0.0058 * s],
        mat, n=6, cap_start=True, cap_end=True
    )

    # 4) All 4 Individually Sculpted Articulated Fingers (Index, Middle, Ring, Pinky)
    # Spec: (name, lateral_frac, total_len, base_rad, splay_deg, base_curl_deg)
    finger_specs = [
        ("index",   0.66, 0.082 * s, 0.0082 * s,  5.0,  14.0),
        ("middle",  0.22, 0.090 * s, 0.0084 * s,  1.2,  18.0),
        ("ring",   -0.22, 0.084 * s, 0.0078 * s, -2.0,  22.0),
        ("pinky",  -0.66, 0.068 * s, 0.0068 * s, -5.5,  26.0),
    ]

    knuckle_line = w + d * (palm_len - 0.003 * s)
    for fname, lat_f, flen, frad, splay_deg, relaxed_curl in finger_specs:
        # Slight anatomical arc along knuckle line (middle furthest forward, pinky set back)
        k_off = (0.003 if fname == "middle" else (-0.006 if fname == "pinky" else 0.0)) * s
        p0 = knuckle_line + thumb_dir * (palm_w * lat_f) + d * k_off
        splay_rad = math.radians(splay_deg)
        f_base_dir = (d * math.cos(splay_rad) + thumb_dir * math.sin(splay_rad)).normalized()

        # Per-phalanx bend angles toward palm_norm (degrees)
        if pose == "pointing":
            if fname == "index":
                # Straight, razor-sharp accusatory extended index finger!
                a1, a2, a3 = -3.0, 2.0, 4.0
                flen *= 1.12
            else:
                # Tightly curled fist fingers beneath pointing index!
                a1, a2, a3 = 68.0, 145.0, 205.0
        elif pose == "grip":
            # Natural grip curl around cup / leash / gavel / knife
            a1, a2, a3 = 48.0, 112.0, 162.0
        elif pose == "lap":
            # Softly curved graceful resting hand
            a1, a2, a3 = 8.0, 18.0, 26.0
        else:
            # Relaxed art-school mannequin pose (progressive elegant curl)
            a1 = relaxed_curl * 0.45
            a2 = relaxed_curl * 1.10
            a3 = relaxed_curl * 1.75

        l1, l2, l3 = flen * 0.44, flen * 0.31, flen * 0.25

        def fdir(deg):
            r = math.radians(deg)
            return (f_base_dir * math.cos(r) + palm_norm * math.sin(r)).normalized()

        p1 = p0 + fdir(a1) * l1
        p2 = p1 + fdir(a2) * l2
        p3 = p2 + fdir(a3) * l3

        mesh_builder.add_tube(
            [p0, p1, p2, p3],
            [frad, frad * 0.88, frad * 0.74, frad * 0.48],
            mat, n=6, cap_start=True, cap_end=True
        )


# ==============================================================================
# 3. TAILORED SCULPTED FOOTWEAR (STRICTLY PLANTED AT y = 0.000m)
# ==============================================================================

def build_sculpted_shoe(mesh_builder, ankle_x, ankle_z, mat="Mat_ActorCoolSlate",
                        style="oxford", foot_yaw_deg=0.0, mat_skin="Mat_ActorCoolWhite"):
    """
    Sculpt a chiseled high-precision faceted shoe with sole planted STRICTLY at y = 0.000m.
    Styles: 'pump' (Nurse/RobotWoman), 'flat' (Marie), 'oxford' (Men), 'sandal' (Musa).
    """
    yr = math.radians(foot_yaw_deg)
    rot = Matrix.Rotation(yr, 3, 'Y')
    base = Vector((ankle_x, 0.0, ankle_z))

    def pt(lx, ly, lz):
        return base + rot @ Vector((lx, ly, lz))

    if style == "pump":
        # Sleek 1940s low-heel pointed court pump with sculpted arch & heel block!
        slices = [
            # (lz, y_bot, y_top, hw, toe_round)
            (-0.056, 0.000, 0.064, 0.028, 0.65),  # heel back
            (-0.030, 0.000, 0.072, 0.034, 0.72),  # heel cup
            (-0.004, 0.000, 0.058, 0.035, 0.70),  # heel breast
            ( 0.034, 0.012, 0.044, 0.032, 0.65),  # sculpted lifted arch!
            ( 0.078, 0.000, 0.045, 0.038, 0.72),  # ball of foot
            ( 0.122, 0.000, 0.036, 0.034, 0.68),  # vamp taper
            ( 0.156, 0.000, 0.025, 0.022, 0.60),  # toe box
            ( 0.178, 0.005, 0.017, 0.010, 0.50),  # pointed toe tip
        ]
        # Distinct sculpted low block heel planted cleanly at y = 0.000m
        mesh_builder.add_beveled_box(
            pt(0.0, 0.015, -0.032), (0.038, 0.030, 0.042), mat,
            rot_euler_deg=(0.0, foot_yaw_deg, 0.0), taper_top=1.08, bevel=0.18
        )
    elif style == "flat":
        # Marie's elegant 1940s Mediterranean low summer flat / slingback!
        slices = [
            (-0.052, 0.000, 0.054, 0.028, 0.65),
            (-0.020, 0.000, 0.060, 0.034, 0.72),
            ( 0.030, 0.003, 0.046, 0.034, 0.70),
            ( 0.082, 0.000, 0.042, 0.038, 0.74),
            ( 0.128, 0.000, 0.033, 0.033, 0.70),
            ( 0.158, 0.000, 0.022, 0.021, 0.60),
            ( 0.174, 0.004, 0.015, 0.010, 0.50),
        ]
    elif style == "bare" or style == "sandal":
        # Musa's lean sculpted Mediterranean bare foot / minimal leather sandal sole
        slices = [
            (-0.054, 0.000, 0.058, 0.031, 0.68),
            (-0.014, 0.000, 0.068, 0.036, 0.72),
            ( 0.042, 0.004, 0.052, 0.038, 0.72),
            ( 0.098, 0.000, 0.038, 0.042, 0.76),
            ( 0.144, 0.000, 0.026, 0.040, 0.72),
            ( 0.172, 0.002, 0.017, 0.026, 0.62),
        ]
    else:
        # Tailored masculine 1940s creased dress oxford with welt sole & stacked heel
        slices = [
            (-0.064, 0.000, 0.074, 0.036, 0.70),  # heel counter
            (-0.022, 0.000, 0.084, 0.042, 0.75),  # ankle quarters
            ( 0.028, 0.004, 0.074, 0.042, 0.74),  # instep / laces plane
            ( 0.078, 0.000, 0.056, 0.046, 0.76),  # vamp crease
            ( 0.132, 0.000, 0.044, 0.043, 0.74),  # toe cap seam
            ( 0.176, 0.000, 0.032, 0.032, 0.68),  # tapered toe box
            ( 0.204, 0.005, 0.021, 0.016, 0.55),  # chiseled dress toe tip
        ]
        # Sole welt edge band hugging y=0.000..0.012m
        welt_pts = [
            pt(-0.040, 0.006, -0.058),
            pt(-0.046, 0.006,  0.080),
            pt(-0.036, 0.006,  0.172),
            pt( 0.000, 0.006,  0.206),
            pt( 0.036, 0.006,  0.172),
            pt( 0.046, 0.006,  0.080),
            pt( 0.040, 0.006, -0.058),
        ]
        mesh_builder.add_tube(welt_pts, [0.006] * len(welt_pts), mat, n=6)

    # 8-faceted chiseled shoe upper loft
    rings = []
    for lz, y_bot, y_top, hw, tr in slices:
        ym1 = y_bot + (y_top - y_bot) * 0.28
        ym2 = y_bot + (y_top - y_bot) * 0.72
        rings.append([
            pt(-hw * 0.86, y_bot, lz),
            pt( hw * 0.86, y_bot, lz),
            pt( hw * 1.00, ym1,   lz),
            pt( hw * 0.92, ym2,   lz),
            pt( hw * tr * 0.55, y_top, lz),
            pt(-hw * tr * 0.55, y_top, lz),
            pt(-hw * 0.92, ym2,   lz),
            pt(-hw * 1.00, ym1,   lz),
        ])
    mesh_builder.add_loft(rings, mat, cap_start=True, cap_end=True)

    # For pumps/flats: subtle sculpted cool-white instep bridge emerging smoothly into ankle
    if style in ("pump", "flat"):
        instep = [
            anatomical_ring(ankle_x, 0.044, ankle_z + 0.025, 0.028, 0.038, n=10),
            anatomical_ring(ankle_x, 0.068, ankle_z + 0.004, 0.029, 0.034, n=10),
        ]
        mesh_builder.add_loft(instep, mat_skin, cap_start=True, cap_end=True)


# ==============================================================================
# 4. STANDING & SEATED ANATOMICAL LEGS / TAILORED TROUSERS / DRAPED SKIRTS
# ==============================================================================

def build_standing_legs(mesh_builder, hip_y=0.90, hip_x=0.095, gender="female",
                        mat_leg="Mat_ActorCoolWhite", mat_shoe="Mat_ActorCoolSlate",
                        trousers=False, stance_x=0.012, stance_z=0.0,
                        shoe_style=None, start_y_override=None):
    """
    High-precision continuous anatomical standing legs (quads -> sculpted kneecap ->
    gastrocnemius calf curve -> slender ankle) OR crisp pressed tailored trousers
    with front & rear knife creases, planted strictly at y=0.000m.
    """
    is_fem = (gender == "female")
    if shoe_style is None:
        shoe_style = "pump" if is_fem else "oxford"

    for side in (-1.0, 1.0):
        ax = side * (hip_x + stance_x)
        az = stance_z * side
        hx = side * hip_x
        kx = side * (hip_x + stance_x * 0.42)

        if trousers:
            # 11-slice crisp tailored 1940s high-waisted pleated dress trousers
            # (y, x, z, rx, rz, front_crease, back_crease)
            slices = [
                (hip_y + 0.04, hx,                 0.000, 0.084, 0.094, 0.009, 0.006),  # upper hip drape
                (hip_y * 0.88, hx + side * 0.003,  0.005, 0.078, 0.088, 0.011, 0.008),  # upper thigh
                (hip_y * 0.74, hx + side * 0.004,  0.008, 0.071, 0.080, 0.013, 0.009),  # mid thigh
                (hip_y * 0.60, kx + side * 0.001,  0.011, 0.064, 0.072, 0.014, 0.010),  # above knee
                (hip_y * 0.51, kx,                 0.012, 0.061, 0.069, 0.015, 0.010),  # knee break
                (hip_y * 0.40, kx + side * 0.003,  0.004, 0.059, 0.067, 0.014, 0.010),  # upper calf drape
                (hip_y * 0.28, kx + side * 0.005, -0.002, 0.056, 0.064, 0.013, 0.009),  # mid shin
                (hip_y * 0.16, ax,                 az - 0.005, 0.052, 0.060, 0.012, 0.008),  # lower shin
                (0.088,        ax,                 az - 0.006, 0.050, 0.059, 0.010, 0.007),  # trouser break above shoe
                (0.064,        ax,                 az - 0.004, 0.053, 0.062, 0.009, 0.006),  # crisp turned trouser cuff!
            ]
        else:
            # 12-slice museum-grade anatomical sculpted mannequin legs!
            # Real quadriceps sweep, sculpted patella kneecap, calf gastrocnemius curve, slender ankle!
            s = 0.94 if is_fem else 1.04
            slices = [
                (hip_y + 0.03, hx,                 0.000, 0.074 * s, 0.082 * s, 0.002, 0.000),  # hip root
                (hip_y * 0.88, hx + side * 0.004,  0.006, 0.068 * s, 0.075 * s, 0.003, 0.000),  # upper thigh swell
                (hip_y * 0.74, hx + side * 0.002,  0.011, 0.059 * s, 0.065 * s, 0.004, 0.000),  # mid quadriceps
                (hip_y * 0.61, kx,                 0.015, 0.049 * s, 0.054 * s, 0.005, 0.000),  # lower thigh taper
                (hip_y * 0.53, kx - side * 0.003,  0.020, 0.044 * s, 0.048 * s, 0.008, 0.000),  # sculpted patella kneecap!
                (hip_y * 0.47, kx - side * 0.002,  0.008, 0.042 * s, 0.045 * s, 0.005, 0.000),  # sub-knee slender hollow
                (hip_y * 0.37, kx + side * 0.006, -0.010, 0.050 * s, 0.057 * s, 0.004, 0.003),  # sculpted calf muscle peak!
                (hip_y * 0.27, kx + side * 0.003, -0.011, 0.042 * s, 0.048 * s, 0.003, 0.004),  # lower gastrocnemius taper
                (hip_y * 0.17, ax,                 az - 0.008, 0.032 * s, 0.037 * s, 0.002, 0.005),  # Achilles tendon taper!
                (0.090,        ax,                 az - 0.007, 0.028 * s, 0.033 * s, 0.002, 0.004),  # narrow ankle neck
                (0.056,        ax,                 az - 0.005, 0.030 * s, 0.035 * s, 0.001, 0.002),  # ankle malleoli entering shoe
            ]

        if start_y_override is not None:
            cutoff = start_y_override + 0.16
            kept = [sl for sl in slices if sl[0] <= cutoff]
            if len(kept) < len(slices):
                above = [sl for sl in slices if sl[0] > cutoff][-1]
                below = kept[0] if kept else slices[-1]
                t = (cutoff - below[0]) / max(1e-5, (above[0] - below[0]))
                top_sl = tuple(below[i] + (above[i] - below[i]) * t for i in range(7))
                slices = [top_sl] + kept
            else:
                slices = kept

        rings = [
            anatomical_ring(x, y, z, rx, rz, n=14, crease_front=cf, crease_back=cb, back_flat=0.05)
            for (y, x, z, rx, rz, cf, cb) in slices
        ]
        mesh_builder.add_loft(rings, mat_leg, cap_start=True, cap_end=True)
        build_sculpted_shoe(mesh_builder, ax, az, mat=mat_shoe, style=shoe_style,
                            foot_yaw_deg=side * (6.5 if is_fem else 8.5), mat_skin=mat_leg)

    # Seamless sculpted pelvis/trouser hip block when legs reach hip_y (no groin seam or boxy step!)
    if start_y_override is None or start_y_override >= hip_y - 0.15:
        pb_w = hip_x + (0.064 if is_fem else 0.076)
        pb_d = 0.102 if is_fem else 0.110
        pelv_bridge = [
            anatomical_ring(0.0, hip_y - 0.08, 0.004, pb_w * 0.66, pb_d * 0.72, n=16, back_flat=0.08, spine_dip=0.004),
            anatomical_ring(0.0, hip_y - 0.03, 0.004, pb_w * 0.88, pb_d * 0.88, n=16, back_flat=0.08, spine_dip=0.005),
            anatomical_ring(0.0, hip_y + 0.02, 0.002, pb_w * 0.96, pb_d * 0.94, n=16, back_flat=0.08, spine_dip=0.004),
            anatomical_ring(0.0, hip_y + 0.08, 0.000, pb_w * 0.92, pb_d * 0.90, n=16, back_flat=0.08, spine_dip=0.003),
        ]
        mesh_builder.add_loft(pelv_bridge, mat_leg, cap_start=True, cap_end=True)


def build_seated_legs(mesh_builder, pelvis_y=0.46, hip_x=0.095, gender="female",
                      mat_leg="Mat_ActorCoolWhite", mat_shoe="Mat_ActorCoolSlate",
                      trousers=False, skirt_mat=None, skirt_stripes=None,
                      knee_z=0.42, shoe_style=None):
    """
    High-precision continuous anatomical seated thighs -> sculpted knees -> calves -> planted shoes.
    CRITICAL GROUNDING CONTRACT:
      - Underside of seated pelvis & thighs sits FLUSH at y = pelvis_y (0.460m).
      - Soles of shoes sit FLUSH at y = 0.000m.
    """
    is_fem = (gender == "female")
    if shoe_style is None:
        shoe_style = "pump" if is_fem else "oxford"
    thigh_r = 0.068 if is_fem else 0.075
    thigh_cy = pelvis_y + thigh_r  # underside == pelvis_y (0.460m)!
    shin_r = 0.048 if is_fem else 0.058

    # Seated pelvis underside cushion block flush at y = pelvis_y
    pelv_w = 0.168 if is_fem else 0.176
    pelv_rings = [
        anatomical_ring(0.0, pelvis_y,        0.016, pelv_w * 0.95, 0.126, n=16, back_flat=0.14),
        anatomical_ring(0.0, pelvis_y + 0.04, 0.013, pelv_w * 1.02, 0.132, n=16, back_flat=0.12),
        anatomical_ring(0.0, pelvis_y + 0.09, 0.007, pelv_w * 1.00, 0.128, n=16, back_flat=0.12),
        anatomical_ring(0.0, pelvis_y + 0.15, 0.000, pelv_w * 0.90, 0.118, n=16, back_flat=0.10),
    ]
    mesh_builder.add_loft(pelv_rings, skirt_mat if skirt_mat else mat_leg, cap_start=True, cap_end=True)

    # Rich multi-pleat continuous seated skirt/robe shell draped smoothly over thighs & past knees!
    if skirt_mat is not None or skirt_stripes is not None:
        z_stops = [-0.05, 0.04, 0.13, 0.22, 0.31, knee_z - 0.01, knee_z + 0.028, knee_z + 0.048, knee_z + 0.056]
        skirt_rings = []
        for idx, z in enumerate(z_stops):
            t = idx / (len(z_stops) - 1)
            half_w = (pelv_w + 0.020) * (1.0 + 0.10 * min(1.0, t * 1.25))
            if idx <= 5:
                f = idx / 5.0
                y_top = thigh_cy + thigh_r * (1.14 - 0.12 * f)
                y_bot = pelvis_y
            elif idx == 6:
                y_top = thigh_cy + thigh_r * 0.62
                y_bot = pelvis_y - 0.055
            elif idx == 7:
                y_top = pelvis_y + 0.025
                y_bot = pelvis_y - 0.130
            else:
                y_top = pelvis_y - 0.075
                y_bot = pelvis_y - 0.205

            ym = (y_top + y_bot) * 0.50
            # 16-vertex sculpted seated skirt cross-section with thigh contours, central lap valley & hem pleats!
            pleat = 0.009 * (0.3 + 0.7 * t)
            ring = [
                (-half_w * 0.90, y_bot,              z),
                (-half_w * 0.45, y_bot + 0.004,      z),
                ( 0.0,           y_bot + 0.008,      z),
                ( half_w * 0.45, y_bot + 0.004,      z),
                ( half_w * 0.90, y_bot,              z),
                ( half_w * 1.02, y_bot + (ym - y_bot) * 0.55, z),
                ( half_w * 1.00, ym + pleat * 0.4,   z),
                ( half_w * 0.90, y_top - 0.022,      z),
                ( half_w * 0.62, y_top - 0.004 + pleat * 0.5, z),
                ( half_w * 0.34, y_top + 0.004,      z),
                ( half_w * 0.14, y_top - 0.008,      z),
                ( 0.0,           y_top - 0.015,      z),  # subtle natural cloth valley between thighs!
                (-half_w * 0.14, y_top - 0.008,      z),
                (-half_w * 0.34, y_top + 0.004,      z),
                (-half_w * 0.62, y_top - 0.004 + pleat * 0.5, z),
                (-half_w * 0.90, y_top - 0.022,      z),
            ]
            skirt_rings.append(ring)

        if skirt_stripes is not None:
            band_mats = [skirt_stripes[i % len(skirt_stripes)] for i in range(len(skirt_rings) - 1)]
            mesh_builder.add_loft(skirt_rings, skirt_stripes[0], cap_start=True, cap_end=True, ring_mats=band_mats)
        else:
            mesh_builder.add_loft(skirt_rings, skirt_mat, cap_start=True, cap_end=True)

    # Individual sculpted thighs + sculpted calves + planted shoes
    for side in (-1.0, 1.0):
        hx = side * hip_x
        kx = side * (hip_x + (0.006 if is_fem else 0.015))
        ax = kx

        if skirt_mat is None and skirt_stripes is None:
            pts = [
                (hx,                 thigh_cy,          0.01),
                (hx * 0.7 + kx * 0.3, thigh_cy - 0.002, knee_z * 0.35),
                (hx * 0.3 + kx * 0.7, thigh_cy - 0.006, knee_z * 0.70),
                (kx,                 thigh_cy - 0.012,  knee_z - 0.020),
                (kx,                 thigh_cy - 0.042,  knee_z + 0.012),
                (kx,                 0.38,              knee_z + 0.018),
                (kx,                 0.29,              knee_z + 0.012),
                (ax,                 0.18,              knee_z + 0.004),
                (ax,                 0.10,              knee_z - 0.002),
                (ax,                 0.058,             knee_z - 0.004),
            ]
            if trousers:
                rads = [
                    (thigh_r * 1.08, thigh_r * 1.02),
                    (thigh_r * 1.02, thigh_r * 0.98),
                    (thigh_r * 0.95, thigh_r * 0.92),
                    (thigh_r * 0.88, thigh_r * 0.88),
                    (shin_r * 1.08,  shin_r * 1.08),
                    (shin_r * 1.04,  shin_r * 1.06),
                    (shin_r * 0.98,  shin_r * 1.02),
                    (shin_r * 0.90,  shin_r * 0.94),
                    (shin_r * 0.84,  shin_r * 0.88),
                    (shin_r * 0.88,  shin_r * 0.92),
                ]
            else:
                rads = [
                    (thigh_r * 1.04, thigh_r * 1.00),
                    (thigh_r * 0.96, thigh_r * 0.94),
                    (thigh_r * 0.86, thigh_r * 0.86),
                    (thigh_r * 0.78, thigh_r * 0.78),
                    (shin_r * 0.92,  shin_r * 0.94),
                    (shin_r * 1.02,  shin_r * 1.06),
                    (shin_r * 0.92,  shin_r * 0.98),
                    (shin_r * 0.70,  shin_r * 0.76),
                    (shin_r * 0.60,  shin_r * 0.66),
                    (shin_r * 0.62,  shin_r * 0.66),
                ]
            mesh_builder.add_tube(pts, rads, mat_leg, n=14, cap_start=True, cap_end=True)
        else:
            # Skirt covers thighs; sculpt anatomical calves emerging cleanly from under hem!
            pts = [
                (kx, pelvis_y - 0.01, knee_z + 0.010),
                (kx, 0.37,            knee_z + 0.014),
                (kx, 0.29,            knee_z + 0.008),
                (ax, 0.19,            knee_z + 0.002),
                (ax, 0.10,            knee_z - 0.003),
                (ax, 0.056,           knee_z - 0.004),
            ]
            rads = [
                (shin_r * 0.94, shin_r * 0.96),
                (shin_r * 1.02, shin_r * 1.08),  # sculpted calf muscle
                (shin_r * 0.92, shin_r * 0.98),
                (shin_r * 0.72, shin_r * 0.78),
                (shin_r * 0.58, shin_r * 0.64),  # slender ankle
                (shin_r * 0.60, shin_r * 0.64),
            ]
            mesh_builder.add_tube(pts, rads, mat_leg, n=14, cap_start=True, cap_end=True)

        build_sculpted_shoe(mesh_builder, ax, knee_z - 0.004, mat=mat_shoe,
                            style=shoe_style, foot_yaw_deg=side * 5.0, mat_skin=mat_leg)


# ==============================================================================
# 5. HIGH-PRECISION SCULPTED ANATOMICAL TORSO (~580-720 tris)
# ==============================================================================

def build_torso_core(mesh_builder, pelvis_y, shoulder_y, gender="female",
                     stoop_deg=0.0, mat="Mat_ActorCoolWhite",
                     broad_scale=1.0, waist_scale=1.0, hip_scale=1.0,
                     band_mats=None):
    """
    Continuous 13-slice x 16-facet sculpted anatomical torso from pelvis -> cinched waist ->
    ribcage -> sculpted pectorals/bust & sternum valley -> collarbones -> trapezius -> neck socket.
    If band_mats is passed, len(band_mats) must be 12 (between 13 rings).
    """
    is_fem = (gender == "female")
    torso_h = shoulder_y - pelvis_y
    stoop = math.radians(stoop_deg)

    def offset_z(frac):
        return math.sin(stoop) * (frac ** 1.32) * torso_h

    def offset_y(frac):
        return pelvis_y + frac * torso_h - (1.0 - math.cos(stoop)) * (frac ** 1.55) * torso_h * 0.35

    # 13 anatomical slices: (frac_h, rx, rz, chest_bump, sternum_dip, spine_dip, back_flat, front_pinch, clav)
    if is_fem:
        profile = [
            (0.00, 0.158 * hip_scale,   0.108, 0.000, 0.000, 0.005, 0.08, 0.04, 0.000),  # hip base
            (0.10, 0.152 * hip_scale,   0.104, 0.000, 0.000, 0.006, 0.08, 0.04, 0.000),  # iliac crest
            (0.21, 0.134 * hip_scale,   0.094, 0.000, 0.000, 0.007, 0.09, 0.05, 0.000),  # lower waist taper
            (0.34, 0.102 * waist_scale, 0.080, 0.000, 0.002, 0.008, 0.10, 0.06, 0.000),  # cinched hourglass waist!
            (0.45, 0.114 * waist_scale, 0.086, 0.004, 0.004, 0.007, 0.10, 0.05, 0.000),  # lower ribcage
            (0.56, 0.128 * broad_scale, 0.094, 0.015, 0.006, 0.006, 0.10, 0.04, 0.000),  # sub-bust ribs
            (0.67, 0.142 * broad_scale, 0.101, 0.034, 0.011, 0.006, 0.10, 0.04, 0.000),  # chiseled bust plane!
            (0.76, 0.148 * broad_scale, 0.099, 0.026, 0.008, 0.006, 0.10, 0.04, 0.000),  # upper bust slope
            (0.85, 0.158 * broad_scale, 0.090, 0.008, 0.004, 0.005, 0.11, 0.05, 0.006),  # clavicle / upper chest
            (0.91, 0.160 * broad_scale, 0.084, 0.002, 0.003, 0.004, 0.12, 0.06, 0.009),  # sculpted collarbones & smooth shoulder yoke!
            (0.97, 0.122 * broad_scale, 0.074, 0.000, 0.002, 0.003, 0.11, 0.05, 0.004),  # graceful trapezius slope
            (1.03, 0.076 * broad_scale, 0.062, 0.000, 0.000, 0.002, 0.08, 0.02, 0.000),  # neck transition
            (1.07, 0.052,               0.050, 0.000, 0.000, 0.000, 0.05, 0.00, 0.000),  # neck socket
        ]
    else:
        profile = [
            (0.00, 0.164 * hip_scale,   0.114, 0.000, 0.000, 0.005, 0.08, 0.04, 0.000),  # pelvis base
            (0.11, 0.156 * hip_scale,   0.109, 0.000, 0.000, 0.006, 0.08, 0.04, 0.000),  # iliac crest
            (0.23, 0.144 * waist_scale, 0.102, 0.000, 0.002, 0.007, 0.09, 0.05, 0.000),  # lower waist
            (0.35, 0.134 * waist_scale, 0.097, 0.000, 0.003, 0.008, 0.10, 0.05, 0.000),  # tapered athletic waist
            (0.47, 0.150 * broad_scale, 0.106, 0.005, 0.004, 0.007, 0.10, 0.05, 0.000),  # mid ribcage
            (0.59, 0.168 * broad_scale, 0.116, 0.012, 0.006, 0.006, 0.10, 0.04, 0.000),  # lower pectorals
            (0.71, 0.186 * broad_scale, 0.123, 0.023, 0.009, 0.006, 0.10, 0.04, 0.000),  # bold angular pectorals!
            (0.81, 0.195 * broad_scale, 0.116, 0.016, 0.007, 0.006, 0.11, 0.04, 0.005),  # upper chest
            (0.89, 0.198 * broad_scale, 0.105, 0.006, 0.004, 0.005, 0.12, 0.05, 0.009),  # clavicle & natural shoulder yoke!
            (0.95, 0.164 * broad_scale, 0.092, 0.000, 0.003, 0.004, 0.12, 0.05, 0.005),  # sloped upper shoulder
            (1.00, 0.122 * broad_scale, 0.078, 0.000, 0.002, 0.003, 0.10, 0.04, 0.000),  # trapezius slope
            (1.04, 0.080 * broad_scale, 0.066, 0.000, 0.000, 0.002, 0.07, 0.02, 0.000),  # neck base
            (1.07, 0.060,               0.056, 0.000, 0.000, 0.000, 0.05, 0.00, 0.000),  # neck socket
        ]

    rings = []
    for frac, rx, rz, cb, sdip, spdip, bf, fp, clv in profile:
        y = offset_y(frac)
        z = offset_z(frac)
        ring = anatomical_ring(
            0.0, y, z, rx, rz, n=16,
            front_pinch=fp, back_flat=bf, chest_bump=cb,
            sternum_dip=sdip, spine_dip=spdip, clav_ridge=clv,
            pitch_deg=stoop_deg * frac * 0.55
        )
        rings.append(ring)

    mesh_builder.add_loft(rings, mat, cap_start=True, cap_end=True, ring_mats=band_mats)

    sh_y = offset_y(0.90)
    sh_z = offset_z(0.90)
    sh_x = (0.162 if is_fem else 0.198) * broad_scale
    neck_y = offset_y(1.05)
    neck_z = offset_z(1.05)
    chest_y = offset_y(0.73)
    chest_z = offset_z(0.73) + (0.112 if is_fem else 0.133)
    waist_y = offset_y(0.34)
    waist_z = offset_z(0.34)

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
        "offset_z": offset_z,
        "offset_y": offset_y,
    }


# ==============================================================================
# 6. ARTICULATED ARMS, TAILORED SLEEVES & 5-FINGER HANDS (~850-1000 tris/arm!)
# ==============================================================================

def build_arm_chain(mesh_builder, shoulder_pos, elbow_pos, wrist_pos, side=1.0,
                    gender="female", sleeve_style="bare",
                    mat_skin="Mat_ActorCoolWhite", mat_sleeve="Mat_ActorCoolWhite",
                    mat_lining="Mat_ActorCoolSlate", hand_pose="relaxed",
                    hand_wrap_mat=None):
    """
    Sculpt a continuous high-precision articulated arm (deltoid cap -> sculpted bicep ->
    articulated elbow -> tapered forearm -> wrist + 5-finger articulated hand)
    with crisp tailored sleeves & recessed cuff openings!
    """
    is_fem = (gender == "female")
    p_sh_orig = Vector(shoulder_pos)
    p_el = Vector(elbow_pos)
    p_wr = Vector(wrist_pos)
    r_sh = 0.043 if is_fem else 0.054
    r_bi = 0.039 if is_fem else 0.050
    r_el = 0.034 if is_fem else 0.042
    r_fa = 0.033 if is_fem else 0.042
    r_wr = 0.024 if is_fem else 0.031

    p_sh = p_sh_orig + Vector((-side * 0.006, -0.024, 0.0))
    p_in = p_sh_orig + Vector((-side * 0.056, -0.012, 0.0))

    dir_u = (p_el - p_sh).normalized()
    dir_l = (p_wr - p_el).normalized()

    p_u1 = p_sh.lerp(p_el, 0.22)
    p_u2 = p_sh.lerp(p_el, 0.54)
    p_u3 = p_el - dir_u * 0.038
    p_el_m = p_el + (dir_l - dir_u).normalized() * (-0.004)
    p_l1 = p_el + dir_l * 0.040
    p_l2 = p_el.lerp(p_wr, 0.35)
    p_l3 = p_el.lerp(p_wr, 0.72)

    if sleeve_style == "bare":
        pts = [p_in, p_sh, p_u1, p_u2, p_u3, p_el_m, p_l1, p_l2, p_l3, p_wr]
        rads = [
            (r_sh * 0.78, r_sh * 0.84),
            (r_sh * 0.96, r_sh * 1.00),  # smooth rounded deltoid slope!
            (r_bi * 0.96, r_bi * 1.00),  # bicep curve
            (r_bi * 0.88, r_bi * 0.92),
            (r_el * 0.96, r_el * 0.98),
            (r_el * 0.94, r_el * 0.98),  # elbow joint
            (r_fa * 1.00, r_fa * 1.02),  # brachioradialis forearm swell
            (r_fa * 0.90, r_fa * 0.93),
            (r_wr * 1.12, r_wr * 1.14),
            (r_wr * 0.96, r_wr * 1.02),  # slender wrist
        ]
        mesh_builder.add_tube(pts, rads, mat_skin, n=12)

    elif sleeve_style == "short_cuff":
        # Nurse crisp tailored short sleeve with turned-up cuff band + dark recessed opening!
        p_c0 = p_sh.lerp(p_el, 0.44)
        p_c1 = p_sh.lerp(p_el, 0.54)
        p_c2 = p_sh.lerp(p_el, 0.68)
        mesh_builder.add_tube(
            [p_in, p_sh, p_u1, p_c0, p_c1],
            [r_sh * 1.06, r_sh * 1.24, r_sh * 1.18, r_sh * 1.14, r_sh * 1.13],
            mat_sleeve, n=14
        )
        # Crisp folded cuff band with slight outward step & beveled bottom rim
        mesh_builder.add_tube(
            [p_c1 - dir_u * 0.004, p_c1 + dir_u * 0.008, p_c2 - dir_u * 0.008, p_c2],
            [r_sh * 1.15, r_sh * 1.27, r_sh * 1.25, r_sh * 1.22],
            mat_sleeve, n=14, cap_end=False
        )
        # Dark recessed inner sleeve shadow cuff
        mesh_builder.add_tube([p_c1, p_c2], [r_el * 0.98, r_sh * 1.16], mat_lining, n=12)
        # Sculpted bare arm emerging smoothly from inside sleeve
        mesh_builder.add_tube(
            [p_c0, p_u3, p_el_m, p_l1, p_l2, p_l3, p_wr],
            [r_bi * 0.92, r_el * 0.98, r_el * 0.95, r_fa * 1.02, r_fa * 0.92, r_wr * 1.14, r_wr],
            mat_skin, n=12
        )

    elif sleeve_style == "rolled":
        # Raymond / Celeste rolled-up dress shirt sleeves with sculpted cloth bunching + turned cuff!
        p_r0 = p_el - dir_u * 0.012
        p_r1 = p_el + dir_l * 0.036
        p_r2 = p_el.lerp(p_wr, 0.21)
        p_r3 = p_el.lerp(p_wr, 0.30)
        p_r4 = p_el.lerp(p_wr, 0.37)
        # Upper shirt sleeve with crisp cloth wrinkle ridges approaching elbow
        mesh_builder.add_tube(
            [p_in, p_sh, p_u1, p_u2, p_u3, p_r0, p_r1],
            [r_sh * 1.14, r_sh * 1.30, r_sh * 1.22, r_sh * 1.26, r_el * 1.34, r_el * 1.24, r_el * 1.32],
            mat_sleeve, n=14
        )
        # Double-layered sculpted rolled cuff fold!
        mesh_builder.add_tube(
            [p_r1, p_r2, p_r3, p_r4],
            [r_el * 1.34, r_el * 1.50, r_el * 1.46, r_el * 1.36],
            mat_sleeve, n=14, cap_end=False
        )
        # Inner cuff shadow bevel
        mesh_builder.add_tube([p_r2, p_r4], [r_fa * 0.98, r_el * 1.28], mat_lining, n=12)
        # Sculpted athletic bare forearm & wrist
        mesh_builder.add_tube(
            [p_r1, p_r3, p_l2, p_l3, p_wr],
            [r_fa * 0.96, r_fa * 1.04, r_fa * 0.95, r_wr * 1.18, r_wr * 1.00],
            mat_skin, n=12
        )

    elif sleeve_style == "long_tailored":
        # Crisp tailored blazer / trench / suit / cassock sleeve with elbow fold & wrist cuff!
        p_cuff_a = p_el.lerp(p_wr, 0.86)
        p_cuff_b = p_el.lerp(p_wr, 0.93)
        mesh_builder.add_tube(
            [p_in, p_sh, p_u1, p_u2, p_u3, p_el_m, p_l1, p_l2, p_l3, p_cuff_a, p_cuff_b],
            [
                r_sh * 1.14, r_sh * 1.32, r_sh * 1.22, r_sh * 1.18,
                r_el * 1.28, r_el * 1.22, r_el * 1.24, r_fa * 1.26,
                r_wr * 1.56, r_wr * 1.48, r_wr * 1.45,
            ],
            mat_sleeve, n=14, cap_end=False
        )
        # Recessed dark cuff shadow + neat shirt cuff peek into wrist
        mesh_builder.add_tube([p_cuff_a, p_cuff_b], [r_wr * 1.06, r_wr * 1.38], mat_lining, n=12)
        mesh_builder.add_tube([p_cuff_a, p_wr], [r_wr * 1.08, r_wr * 1.00], mat_skin, n=12)

    elif sleeve_style == "bell_robe":
        # Prosecutor / Judge dramatic wide pleated judicial bell sleeve!
        p_cuff = p_el.lerp(p_wr, 0.79 if hand_pose == "pointing" else 0.87)
        pts_bell = [p_in, p_sh, p_u1, p_u2, p_u3, p_el_m, p_l1, p_l2, p_l3, p_cuff]
        # Build with real pleated bell cross-sections AND natural gravity droop downward (-Y)!
        tangents = []
        for i in range(len(pts_bell)):
            t = (pts_bell[1] - pts_bell[0]) if i == 0 else ((pts_bell[-1] - pts_bell[-2]) if i == len(pts_bell) - 1 else (pts_bell[i + 1] - pts_bell[i - 1]))
            tangents.append(t.normalized() if t.length > 1e-6 else Vector((0, -1, 0)))

        t0 = tangents[0]
        ref = Vector((0, 0, 1)) if abs(t0.dot(Vector((0, 0, 1)))) < 0.90 else Vector((1, 0, 0))
        u_ax = ref.cross(t0).normalized()
        v_ax = t0.cross(u_ax).normalized()

        bell_scales = [1.18, 1.38, 1.46, 1.56, 1.76, 1.92, 2.15, 2.55, 3.05, 3.45]
        bell_rings = []
        n_b = 16
        for i, p in enumerate(pts_bell):
            if i > 0:
                rot_ax = tangents[i - 1].cross(tangents[i])
                dot_v = max(-1.0, min(1.0, tangents[i - 1].dot(tangents[i])))
                if rot_ax.length > 1e-6:
                    rm = Matrix.Rotation(math.acos(dot_v), 3, rot_ax.normalized())
                    u_ax = (rm @ u_ax).normalized()
                    v_ax = tangents[i].cross(u_ax).normalized()

            frac = i / (len(pts_bell) - 1)
            base_r = r_sh * (0.85 - 0.15 * frac) * bell_scales[i]
            # Gravity droop pulls bottom of wide bell sleeve naturally downward (-Y)!
            droop_dir = Vector((0.0, -1.0, 0.0))
            droop_dir = droop_dir - tangents[i] * droop_dir.dot(tangents[i])
            if droop_dir.length > 1e-4:
                droop_dir.normalize()
            else:
                droop_dir = Vector((0.0, 0.0, 0.0))

            ring = []
            for k in range(n_b):
                ang = 2.0 * math.pi * k / n_b
                radial = u_ax * math.cos(ang) + v_ax * math.sin(ang)
                pleat = 1.0 + 0.075 * frac * math.cos(6.0 * ang)
                # Extra vertical hang along bottom half of bell sleeve
                down_dot = max(0.0, radial.dot(droop_dir))
                hang = droop_dir * (0.075 * (frac ** 1.4) * (down_dot ** 1.2))
                ring.append(p + radial * (base_r * pleat) + hang)
            bell_rings.append(ring)

        mesh_builder.add_loft(bell_rings, mat_sleeve, cap_start=True, cap_end=False)
        # Deep dark slate interior sleeve opening + sculpted wrist emerging cleanly!
        inner_cuff = [p_cuff.lerp(pt, 0.88) for pt in bell_rings[-1]]
        deep_ring = [p_l2 + (pt - p_cuff) * 0.34 for pt in bell_rings[-1]]
        mesh_builder.add_loft([bell_rings[-1], inner_cuff, deep_ring], mat_lining, cap_start=False, cap_end=True)
        mesh_builder.add_tube([p_l2, p_cuff, p_wr], [r_wr * 1.18, r_wr * 1.06, r_wr * 0.98], mat_skin, n=12)

    build_sculpted_hand(
        mesh_builder, p_wr, dir_l, side=side,
        mat=mat_skin, scale=0.95 if is_fem else 1.05,
        pose=hand_pose, wrap_mat=hand_wrap_mat
    )
    return p_wr


# ==============================================================================
# 7. TAILORED COLLARS, LAPELS, JABOTS, PLEATED SKIRTS & OPEN OVERCOATS
# ==============================================================================

def build_tailored_collar_and_lapels(mesh_builder, neck_pos, chest_front,
                                     style="notched", width=0.14, depth_y=0.22,
                                     mat="Mat_ActorCoolWhite", mat_inner="Mat_ActorCoolSlate",
                                     chest_z_offset=0.0):
    """
    Sculpt crisp 3D folded collars, notched/peaked lapels, and twin-tab French judicial jabots
    hugging the torso contours with ZERO floating dark triangles!
    """
    nx, ny, nz = neck_pos.x, neck_pos.y, neck_pos.z
    cz = chest_front.z + chest_z_offset

    # 1) Contoured stand collar wrapping around back & sides of neck
    if style in ("shirt", "v_nurse", "notched", "peaked", "jabot"):
        c_pts = []
        c_nrms = []
        for k in range(11):
            ang = math.radians(-135.0 + k * 27.0)  # wraps smoothly from left front around back to right front
            px = nx + math.sin(ang) * 0.064
            pz = nz - math.cos(ang) * 0.060
            c_pts.append((px, ny + 0.016, pz))
            c_nrms.append((math.sin(ang), 0.18, -math.cos(ang)))
        col_h = 0.044 if style != "jabot" else 0.052
        mesh_builder.add_cloth_strip(c_pts, c_nrms, col_h, 0.014, mat, bevel=0.22)

    if style == "shirt":
        # Crisp folded dress-shirt pointed collar wings (Raymond / Caretaker / Celeste)
        for side in (-1.0, 1.0):
            pts = [
                (nx + side * 0.054, ny + 0.022, nz + 0.024),
                (nx + side * 0.062, ny - 0.008, nz + 0.054),
                (nx + side * 0.044, ny - 0.036, cz - 0.012),
                (nx + side * 0.016, ny - 0.048, cz + 0.004),
            ]
            nrms = [
                (side * 0.65, 0.25, 0.72),
                (side * 0.45, 0.20, 0.87),
                (side * 0.25, 0.15, 0.96),
                (side * 0.10, 0.10, 0.99),
            ]
            mesh_builder.add_cloth_strip(pts, nrms, [0.034, 0.044, 0.038, 0.016], 0.011, mat, bevel=0.20)

    elif style == "v_nurse":
        # Nurse's crisp open V-neck notched lapel collar (matching concept_characters_v2!)
        # Notice: bare cool-white throat & collarbone skin stays cleanly visible inside the V!
        for side in (-1.0, 1.0):
            pts = [
                (nx + side * 0.058, ny + 0.006, nz + 0.024),
                (nx + side * 0.080, ny - 0.038, nz + 0.068),
                (nx + side * 0.072, ny - 0.088, cz + 0.004),
                (nx + side * 0.036, ny - 0.132, cz + 0.010),
                (nx + side * 0.005, ny - 0.162, cz + 0.010),
            ]
            nrms = [
                (side * 0.50, 0.35, 0.79),
                (side * 0.30, 0.25, 0.92),
                (side * 0.18, 0.15, 0.97),
                (side * 0.12, 0.10, 0.99),
                (side * 0.06, 0.05, 0.99),
            ]
            mesh_builder.add_cloth_strip(pts, nrms, [0.034, 0.052, 0.056, 0.042, 0.020], 0.012, mat, bevel=0.22)
        # Subtle crisp white front bodice button placket below V-neck!
        plack_pts = [
            (0.0, ny - 0.162, cz + 0.006),
            (0.0, ny - 0.260, cz + 0.002),
            (0.0, ny - 0.350, cz - 0.014),
        ]
        mesh_builder.add_cloth_strip(plack_pts, (0.0, 0.0, 1.0), 0.028, 0.008, mat, bevel=0.18)

    elif style in ("notched", "peaked"):
        # Bold tailored 3D folded jacket/overcoat notched or peaked lapels (Salamano, Boss, RobotWoman, Juror, Perez)
        is_peak = (style == "peaked")
        for side in (-1.0, 1.0):
            # Upper collar wing meeting the notch
            col_pts = [
                (nx + side * 0.062, ny + 0.012, nz + 0.022),
                (nx + side * (width * 0.62), ny - depth_y * 0.18, nz + 0.068),
                (nx + side * (width * 0.70), ny - depth_y * 0.32, cz + 0.010),
            ]
            col_nrms = [(side * 0.45, 0.30, 0.84), (side * 0.25, 0.20, 0.94), (side * 0.15, 0.10, 0.98)]
            mesh_builder.add_cloth_strip(col_pts, col_nrms, [0.034, 0.046, 0.042], 0.014, mat, bevel=0.22)

            # Main folded lapel blade sweeping from notch/peak down to button stance
            peak_x = width * (0.94 if is_peak else 0.80)
            lap_pts = [
                (nx + side * peak_x,          ny - depth_y * (0.28 if is_peak else 0.34), cz + 0.014),
                (nx + side * (width * 0.64),  ny - depth_y * 0.56, cz + 0.020),
                (nx + side * (width * 0.36),  ny - depth_y * 0.80, cz + 0.018),
                (nx + side * 0.016,           ny - depth_y * 1.02, cz + 0.012),
            ]
            lap_nrms = [
                (side * 0.22, 0.10, 0.97),
                (side * 0.18, 0.05, 0.98),
                (side * 0.12, 0.02, 0.99),
                (side * 0.06, 0.00, 1.00),
            ]
            mesh_builder.add_cloth_strip(
                lap_pts, lap_nrms,
                [0.064 if is_peak else 0.056, 0.068, 0.052, 0.026],
                0.015, mat, bevel=0.22
            )

    elif style == "jabot":
        # French Advocate-General / Magistrate twin-tab pleated white judicial rabat/jabot!
        # Perched cleanly right beneath the chin & standing collar, clearly ABOVE the scarlet sash!
        for side in (-1.0, 1.0):
            # Each tab is a 5-row x 5-col sculpted pleated cloth panel fanning gracefully downward!
            grid = []
            for r in range(5):
                t = r / 4.0
                y = ny - 0.005 - t * 0.215
                z_base = nz + 0.060 + (cz - (nz + 0.060) + 0.026) * (t ** 0.65)
                x_in = side * (0.003 + 0.005 * t)
                x_out = side * (0.036 + 0.042 * t)
                row = []
                for c in range(5):
                    u = c / 4.0
                    px = x_in + (x_out - x_in) * u
                    # 2 crisp vertical pleats per tab!
                    pz = z_base + 0.007 * math.sin(u * 2.0 * math.pi) * (0.3 + 0.7 * t)
                    row.append((px, y, pz))
                # Ensure consistent winding across left/right sides
                if side < 0:
                    row.reverse()
                grid.append(row)
            mesh_builder.add_cloth_panel(grid, 0.012, mat, mat_inner=mat)

    elif style == "roman":
        # Priest standing clerical collar (dark slate) + crisp inset white clerical tab (Chaplain!)
        c_rings = [
            anatomical_ring(nx, ny - 0.010, nz, 0.068, 0.066, n=16),
            anatomical_ring(nx, ny + 0.012, nz, 0.066, 0.064, n=16),
            anatomical_ring(nx, ny + 0.036, nz, 0.064, 0.062, n=16),
        ]
        mesh_builder.add_loft(c_rings, mat_inner, cap_start=True, cap_end=True)
        mesh_builder.add_beveled_box(
            (0.0, ny + 0.013, nz + 0.064), (0.036, 0.030, 0.012), mat, bevel=0.18
        )


def build_pleated_skirt_or_robe(body, top_y, hem_y, top_rx, top_rz, hem_rx, hem_rz,
                                mat="Mat_ActorCoolWhite", mat_lining="Mat_ActorCoolSlate",
                                pleat_amp=0.014, pleat_freq=10, n=24, steps=8,
                                z_top=0.0, z_hem=0.0, band_mats=None,
                                front_split=False, front_split_gap=0.04,
                                hem_thickness=0.012):
    """
    Build a high-precision sculpted pleated A-line skirt or floor-length judicial robe!
    Features:
      - 24–28 radial facets with crisp architectural cloth pleat waves growing toward hem
      - Optional real front opening / split vent (for open robes/overcoats showing trousers!)
      - Solid dark interior hem lip so looking upward never reveals paper-thin hollow geometry!
    """
    n_steps = len(band_mats) if band_mats is not None else steps

    if front_split:
        # Open-front 3D cloth shell wrapping from right front edge around back to left front edge!
        grid = []
        for i in range(n_steps + 1):
            t = i / n_steps
            y = top_y + (hem_y - top_y) * t
            cz = z_top + (z_hem - z_top) * t
            flare = t ** 0.92
            rx = top_rx + (hem_rx - top_rx) * flare
            rz = top_rz + (hem_rz - top_rz) * flare
            p_amp = pleat_amp * (0.20 + 0.80 * t)
            # Split widens gently toward hem
            half_gap_ang = math.atan2(front_split_gap * (0.35 + 0.65 * t), max(0.05, rz))
            start_ang = math.pi * 0.5 - half_gap_ang  # front-right edge
            end_ang = -1.5 * math.pi + half_gap_ang   # front-left edge (going clockwise around right->back->left)

            row = []
            for k in range(n):
                u = k / (n - 1)
                ang = start_ang + (end_ang - start_ang) * u
                ca, sa = math.cos(ang), math.sin(ang)
                # Taper pleats to zero right at the crisp straight front coat edges
                edge_fade = math.sin(u * math.pi) ** 0.6
                pleat = math.cos(pleat_freq * ang) * p_amp * edge_fade
                lx = ca * (rx + pleat)
                lz = sa * (rz + pleat)
                if sa < 0:
                    lz *= (1.0 - 0.05 * ((-sa) ** 1.4))
                row.append((lx, y, cz + lz))
            grid.append(row)
        body.add_cloth_panel(grid, hem_thickness, mat, mat_inner=mat_lining,
                             closed_u=False, row_mats=band_mats)
        return

    # Closed continuous pleated A-line skirt or full robe with thick hem return
    # Uses an organic hip-contour flare (smooth bell-curve over upper hip so ZERO underlying torso pokes through!)
    rings = []
    for i in range(n_steps + 1):
        t = i / n_steps
        y = top_y + (hem_y - top_y) * t
        cz = z_top + (z_hem - z_top) * t
        flare = t ** 0.72
        rx = top_rx + (hem_rx - top_rx) * flare
        rz = top_rz + (hem_rz - top_rz) * flare
        p_amp = pleat_amp * (0.14 + 0.86 * (t ** 1.15))
        rings.append(anatomical_ring(
            0.0, y, cz, rx, rz, n=n, back_flat=0.05,
            pleat_amp=p_amp, pleat_freq=pleat_freq
        ))
    body.add_loft(rings, mat, cap_start=True, cap_end=False, ring_mats=band_mats)

    # Crisp thick bottom hem lip + subtle recessed inner shadow lining
    hem_outer = rings[-1]
    hem_inner = [
        (p[0] * 0.93, p[1] + 0.002, z_hem + (p[2] - z_hem) * 0.93)
        for p in hem_outer
    ]
    hem_up = [
        (p[0] * 0.88, hem_y + 0.065, z_hem + (p[2] - z_hem) * 0.88)
        for p in hem_outer
    ]
    hem_mat = band_mats[-1] if band_mats is not None else mat
    body.add_loft([hem_outer, hem_inner], hem_mat, cap_start=False, cap_end=False)
    body.add_loft([hem_inner, hem_up], mat_lining, cap_start=False, cap_end=True)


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
