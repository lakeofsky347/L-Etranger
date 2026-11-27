"""Shared Blender 5.x-safe high-precision faceted bmesh utilities, canonical materials, and Unity FBX export."""

import math
import os
import bpy
import bmesh
from mathutils import Matrix, Vector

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
    """Clear all objects, meshes, and materials for a clean deterministic build."""
    bpy.ops.wm.read_factory_settings(use_empty=True)


def get_material(name: str):
    """Return or create a canonical Blender material by exact frozen slot name."""
    if name not in CANONICAL_MATERIALS:
        raise ValueError(f"Material '{name}' is NOT in the frozen CANONICAL_MATERIALS contract!")
    mat = bpy.data.materials.get(name)
    if mat is None:
        r, g, b, a, rough, metal = CANONICAL_MATERIALS[name]
        mat = bpy.data.materials.new(name=name)
        mat.use_nodes = True
        bsdf = mat.node_tree.nodes.get("Principled BSDF")
        if bsdf is not None:
            bsdf.inputs["Base Color"].default_value = (r, g, b, a)
            bsdf.inputs["Roughness"].default_value = rough
            bsdf.inputs["Metallic"].default_value = metal
    return mat


def u2b(ux: float, uy: float, uz: float) -> Vector:
    """Convert Unity local coordinates (X=Right, Y=Up, Z=Forward)
    into Blender coordinates so that exporting with:
      axis_forward='-Z', axis_up='Y', bake_space_transform=True
    places vertices at exact (ux, uy, uz) in Unity!
    """
    return Vector((-ux, -uz, uy))


def b2u(bx: float, by: float, bz: float) -> Vector:
    """Inverse of u2b: convert Blender coordinates to Unity coordinates."""
    return Vector((-bx, bz, -by))


class FacetedBuilder:
    """Accumulates crisp faceted multi-material geometry in Unity coordinates (X=right, Y=up, Z=forward)."""

    def __init__(self, name: str):
        self.name = name
        self.bm = bmesh.new()
        self.mat_names = []
        self._mat_to_idx = {}

    def mat_idx(self, mat_name: str) -> int:
        if mat_name not in CANONICAL_MATERIALS:
            raise ValueError(f"Unknown canonical material: {mat_name}")
        if mat_name not in self._mat_to_idx:
            self._mat_to_idx[mat_name] = len(self.mat_names)
            self.mat_names.append(mat_name)
        return self._mat_to_idx[mat_name]

    def _transform_u_to_b_matrix(self, center=(0, 0, 0), rot_deg=(0, 0, 0), scale=(1, 1, 1)) -> Matrix:
        """Build a 4x4 matrix that transforms a local Unity-space point directly into Blender space.
        Unity rotation order: ZXY (matching Unity Quaternion.Euler(rx, ry, rz)).
        """
        m_u2b = Matrix((
            (-1.0,  0.0,  0.0, 0.0),
            ( 0.0,  0.0, -1.0, 0.0),
            ( 0.0,  1.0,  0.0, 0.0),
            ( 0.0,  0.0,  0.0, 1.0),
        ))
        rx, ry, rz = [math.radians(a) for a in rot_deg]
        cx, sx = math.cos(rx), math.sin(rx)
        cy, sy = math.cos(ry), math.sin(ry)
        cz, sz = math.cos(rz), math.sin(rz)
        mx = Matrix((
            (1,  0,   0, 0),
            (0, cx, -sx, 0),
            (0, sx,  cx, 0),
            (0,  0,   0, 1),
        ))
        my = Matrix((
            ( cy, 0, sy, 0),
            (  0, 1,  0, 0),
            (-sy, 0, cy, 0),
            (  0, 0,  0, 1),
        ))
        mz = Matrix((
            (cz, -sz, 0, 0),
            (sz,  cz, 0, 0),
            ( 0,   0, 1, 0),
            ( 0,   0, 0, 1),
        ))
        ms = Matrix.Diagonal((scale[0], scale[1], scale[2], 1.0))
        mt = Matrix.Translation(Vector(center))
        m_unity = mt @ my @ mx @ mz @ ms
        return m_u2b @ m_unity

    def add_box(self, size, center=(0, 0, 0), rot_deg=(0, 0, 0), mat="Mat_WarmPlaster", bevel=0.0, segments=1):
        """Add an optionally beveled box defined in Unity space (sx, sy, sz) around center."""
        sx, sy, sz = size
        hx, hy, hz = sx * 0.5, sy * 0.5, sz * 0.5
        tmp = bmesh.new()
        bmesh.ops.create_cube(tmp, size=1.0)
        for v in tmp.verts:
            v.co = Vector((v.co.x * sx, v.co.y * sy, v.co.z * sz))
        if bevel > 0.0:
            max_b = min(hx, hy, hz) * 0.45
            b_amt = min(bevel, max_b)
            if b_amt > 1e-5:
                bmesh.ops.bevel(
                    tmp,
                    geom=list(tmp.edges),
                    offset=b_amt,
                    segments=segments,
                    affect='EDGES',
                    clamp_overlap=True,
                )
        xform = self._transform_u_to_b_matrix(center=center, rot_deg=rot_deg)
        self._merge_tmp(tmp, xform, mat)
        tmp.free()

    def add_box_bounds(self, x0, x1, y0, y1, z0, z1, mat="Mat_WarmPlaster", bevel=0.0, segments=1):
        """Add a box spanning exact Unity bounds [x0..x1], [y0..y1], [z0..z1]."""
        self.add_box(
            size=(abs(x1 - x0), abs(y1 - y0), abs(z1 - z0)),
            center=((x0 + x1) * 0.5, (y0 + y1) * 0.5, (z0 + z1) * 0.5),
            mat=mat,
            bevel=bevel,
            segments=segments,
        )

    def add_prism(self, sides, r_bot, r_top, height, center=(0, 0, 0), rot_deg=(0, 0, 0),
                  mat="Mat_WarmPlaster", bevel=0.0, scale_xz=(1.0, 1.0), base_at_center=False,
                  cap_ends=True, twist_deg=0.0, angle_offset_deg=0.0):
        """Add a tapered polygonal prism along local Unity +Y."""
        tmp = bmesh.new()
        y0 = 0.0 if base_at_center else -height * 0.5
        y1 = height if base_at_center else height * 0.5
        sx, sz = scale_xz
        ao = math.radians(angle_offset_deg)
        tw = math.radians(twist_deg)

        bot_verts = []
        top_verts = []
        for i in range(sides):
            a0 = ao + 2.0 * math.pi * i / sides
            a1 = a0 + tw
            bot_verts.append(tmp.verts.new((math.cos(a0) * r_bot * sx, y0, math.sin(a0) * r_bot * sz)))
            top_verts.append(tmp.verts.new((math.cos(a1) * r_top * sx, y1, math.sin(a1) * r_top * sz)))

        for i in range(sides):
            ni = (i + 1) % sides
            tmp.faces.new((bot_verts[i], bot_verts[ni], top_verts[ni], top_verts[i]))
        if cap_ends:
            if r_bot > 1e-5:
                tmp.faces.new(list(reversed(bot_verts)))
            if r_top > 1e-5:
                tmp.faces.new(top_verts)

        if bevel > 0.0:
            bmesh.ops.recalc_face_normals(tmp, faces=tmp.faces)
            bmesh.ops.bevel(
                tmp,
                geom=list(tmp.edges),
                offset=bevel,
                segments=1,
                affect='EDGES',
                clamp_overlap=True,
            )

        xform = self._transform_u_to_b_matrix(center=center, rot_deg=rot_deg)
        self._merge_tmp(tmp, xform, mat)
        tmp.free()

    def add_extruded_poly_xy(self, pts_xy, z0, z1, center=(0, 0, 0), rot_deg=(0, 0, 0),
                             mat="Mat_WarmPlaster", bevel=0.0):
        """Extrude a 2D polygon in Unity XY plane from z0 to z1."""
        tmp = bmesh.new()
        front = [tmp.verts.new((x, y, z0)) for (x, y) in pts_xy]
        back = [tmp.verts.new((x, y, z1)) for (x, y) in pts_xy]
        n = len(pts_xy)
        tmp.faces.new(front)
        tmp.faces.new(list(reversed(back)))
        for i in range(n):
            ni = (i + 1) % n
            tmp.faces.new((front[i], back[i], back[ni], front[ni]))
        bmesh.ops.recalc_face_normals(tmp, faces=tmp.faces)
        if bevel > 0.0:
            bmesh.ops.bevel(tmp, geom=list(tmp.edges), offset=bevel, segments=1, affect='EDGES', clamp_overlap=True)
        xform = self._transform_u_to_b_matrix(center=center, rot_deg=rot_deg)
        self._merge_tmp(tmp, xform, mat)
        tmp.free()

    def add_extruded_poly_xz(self, pts_xz, y0, y1, center=(0, 0, 0), rot_deg=(0, 0, 0),
                             mat="Mat_WarmPlaster", bevel=0.0):
        """Extrude a 2D polygon in Unity XZ plane from y0 to y1."""
        tmp = bmesh.new()
        bot = [tmp.verts.new((x, y0, z)) for (x, z) in pts_xz]
        top = [tmp.verts.new((x, y1, z)) for (x, z) in pts_xz]
        n = len(pts_xz)
        tmp.faces.new(bot)
        tmp.faces.new(list(reversed(top)))
        for i in range(n):
            ni = (i + 1) % n
            tmp.faces.new((bot[i], top[i], top[ni], bot[ni]))
        bmesh.ops.recalc_face_normals(tmp, faces=tmp.faces)
        if bevel > 0.0:
            bmesh.ops.bevel(tmp, geom=list(tmp.edges), offset=bevel, segments=1, affect='EDGES', clamp_overlap=True)
        xform = self._transform_u_to_b_matrix(center=center, rot_deg=rot_deg)
        self._merge_tmp(tmp, xform, mat)
        tmp.free()

    def add_extruded_poly_yz(self, pts_yz, x0, x1, center=(0, 0, 0), rot_deg=(0, 0, 0),
                             mat="Mat_WarmPlaster", bevel=0.0):
        """Extrude a 2D polygon in Unity YZ plane from x0 to x1."""
        tmp = bmesh.new()
        left = [tmp.verts.new((x0, y, z)) for (y, z) in pts_yz]
        right = [tmp.verts.new((x1, y, z)) for (y, z) in pts_yz]
        n = len(pts_yz)
        tmp.faces.new(left)
        tmp.faces.new(list(reversed(right)))
        for i in range(n):
            ni = (i + 1) % n
            tmp.faces.new((left[i], right[i], right[ni], left[ni]))
        bmesh.ops.recalc_face_normals(tmp, faces=tmp.faces)
        if bevel > 0.0:
            bmesh.ops.bevel(tmp, geom=list(tmp.edges), offset=bevel, segments=1, affect='EDGES', clamp_overlap=True)
        xform = self._transform_u_to_b_matrix(center=center, rot_deg=rot_deg)
        self._merge_tmp(tmp, xform, mat)
        tmp.free()

    def add_loft(self, rings, mat="Mat_WarmPlaster", cap_start=True, cap_end=True,
                 center=(0, 0, 0), rot_deg=(0, 0, 0)):
        """Loft a sequence of Unity-space point rings of equal vertex count."""
        tmp = bmesh.new()
        bm_rings = []
        for ring in rings:
            bm_rings.append([tmp.verts.new(Vector(p)) for p in ring])
        n = len(bm_rings[0])
        for r in range(len(bm_rings) - 1):
            r0, r1 = bm_rings[r], bm_rings[r + 1]
            for i in range(n):
                ni = (i + 1) % n
                tmp.faces.new((r0[i], r0[ni], r1[ni], r1[i]))
        if cap_start:
            tmp.faces.new(list(reversed(bm_rings[0])))
        if cap_end:
            tmp.faces.new(bm_rings[-1])
        bmesh.ops.recalc_face_normals(tmp, faces=tmp.faces)
        xform = self._transform_u_to_b_matrix(center=center, rot_deg=rot_deg)
        self._merge_tmp(tmp, xform, mat)
        tmp.free()

    def add_revolved(self, profile_ry, sides=12, center=(0, 0, 0), rot_deg=(0, 0, 0),
                     mat="Mat_BrassGold", cap_bottom=True, cap_top=True, scale_xz=(1.0, 1.0),
                     angle_offset_deg=0.0):
        """Revolve a list of (radius, y) profile points around Unity +Y axis."""
        rings = []
        sx, sz = scale_xz
        ao = math.radians(angle_offset_deg)
        for r, y in profile_ry:
            r_eff = max(r, 1e-4)
            ring = []
            for i in range(sides):
                a = ao + 2.0 * math.pi * i / sides
                ring.append((math.cos(a) * r_eff * sx, y, math.sin(a) * r_eff * sz))
            rings.append(ring)
        self.add_loft(rings, mat=mat, cap_start=cap_bottom, cap_end=cap_top, center=center, rot_deg=rot_deg)

    def add_fluted_column(self, r_bot, r_top, height, flutes=12, flute_depth=0.008,
                          center=(0, 0, 0), rot_deg=(0, 0, 0), mat="Mat_WroughtIron",
                          base_at_center=True, y_steps=2):
        """Build a faceted classical fluted column shaft along Unity +Y."""
        y0 = 0.0 if base_at_center else -height * 0.5
        y1 = height if base_at_center else height * 0.5
        n_pts = flutes * 2
        rings = []
        # Smooth end collars + fluted middle shaft
        fracs = [0.0, 0.04] + [0.04 + 0.92 * (k / max(1, y_steps)) for k in range(1, y_steps)] + [0.96, 1.0]
        for f in fracs:
            y = y0 + (y1 - y0) * f
            r_base = r_bot + (r_top - r_bot) * f
            fd = flute_depth if (0.03 < f < 0.97) else 0.0
            ring = []
            for i in range(n_pts):
                a = 2.0 * math.pi * i / n_pts
                r = r_base - (fd if (i % 2 == 1) else 0.0)
                ring.append((math.cos(a) * r, y, math.sin(a) * r))
            rings.append(ring)
        self.add_loft(rings, mat=mat, cap_start=True, cap_end=True, center=center, rot_deg=rot_deg)

    def add_fluted_pilaster(self, width, height, depth, flutes=5, center=(0, 0, 0),
                            mat_shaft="Mat_SaffronWall", mat_trim="Mat_WarmOchre",
                            mat_accent="Mat_BrassGold"):
        """Build a complete classical fluted pilaster centered at (cx, bottom=cy, back=cz), projecting +Z."""
        cx, cy, cz = center
        plinth_h = min(0.42, height * 0.085)
        cap_h = min(0.36, height * 0.075)
        shaft_y0 = cy + plinth_h
        shaft_y1 = cy + height - cap_h
        shaft_h = shaft_y1 - shaft_y0

        # Stepped Attic plinth base
        self.add_box((width + 0.12, plinth_h * 0.48, depth + 0.08),
                     center=(cx, cy + plinth_h * 0.24, cz + (depth + 0.08) * 0.5),
                     mat=mat_trim, bevel=0.012)
        self.add_box((width + 0.06, plinth_h * 0.34, depth + 0.04),
                     center=(cx, cy + plinth_h * 0.65, cz + (depth + 0.04) * 0.5),
                     mat=mat_shaft, bevel=0.010)
        self.add_box((width + 0.09, plinth_h * 0.18, depth + 0.06),
                     center=(cx, cy + plinth_h * 0.91, cz + (depth + 0.06) * 0.5),
                     mat=mat_trim, bevel=0.008)

        # Core shaft backing
        self.add_box((width, shaft_h, depth * 0.72),
                     center=(cx, (shaft_y0 + shaft_y1) * 0.5, cz + depth * 0.36),
                     mat=mat_shaft, bevel=0.008)

        # Crisp vertical flutes (raised fillets between recessed fluted channels on +Z face)
        n_ribs = flutes + 1
        inner_w = width - 0.08
        rib_w = inner_w / (flutes * 2.15 + 1.0)
        step = (inner_w - rib_w) / max(1, flutes)
        for i in range(n_ribs):
            rx = cx - (inner_w - rib_w) * 0.5 + i * step
            self.add_box((rib_w, shaft_h - 0.06, depth * 0.32),
                         center=(rx, (shaft_y0 + shaft_y1) * 0.5, cz + depth * 0.84),
                         mat=mat_shaft, bevel=0.005)
        # Side frame borders of shaft
        for sx in (-1.0, 1.0):
            self.add_box((0.045, shaft_h, depth * 0.32),
                         center=(cx + sx * (width * 0.5 - 0.022), (shaft_y0 + shaft_y1) * 0.5, cz + depth * 0.84),
                         mat=mat_shaft, bevel=0.005)

        # Classical capital (necking astragal + echinus flare + abacus slab)
        self.add_box((width + 0.06, cap_h * 0.16, depth + 0.05),
                     center=(cx, shaft_y1 + cap_h * 0.08, cz + (depth + 0.05) * 0.5),
                     mat=mat_accent, bevel=0.006)
        self.add_box((width + 0.11, cap_h * 0.34, depth + 0.08),
                     center=(cx, shaft_y1 + cap_h * 0.33, cz + (depth + 0.08) * 0.5),
                     mat=mat_shaft, bevel=0.012)
        self.add_box((width + 0.18, cap_h * 0.30, depth + 0.13),
                     center=(cx, shaft_y1 + cap_h * 0.65, cz + (depth + 0.13) * 0.5),
                     mat=mat_trim, bevel=0.014)
        self.add_box((width + 0.22, cap_h * 0.22, depth + 0.16),
                     center=(cx, shaft_y1 + cap_h * 0.89, cz + (depth + 0.16) * 0.5),
                     mat=mat_trim, bevel=0.012)

    def add_molded_panel_frame(self, width, height, frame_w, depth, center=(0, 0, 0),
                               rot_deg=(0, 0, 0), mat_frame="Mat_WarmOchre",
                               mat_field="Mat_SaffronWall", mat_inner="Mat_BrassGold",
                               recess_field=True):
        """Add a classical mitered rectangular boiserie/wainscoting wall panel facing +Z."""
        cx, cy, cz = center
        hw = width * 0.5
        hh = height * 0.5
        # Outer 4 mitered molding rails
        self.add_box((width, frame_w, depth), center=(cx, cy + hh - frame_w * 0.5, cz + depth * 0.5),
                     rot_deg=rot_deg, mat=mat_frame, bevel=0.010)
        self.add_box((width, frame_w, depth), center=(cx, cy - hh + frame_w * 0.5, cz + depth * 0.5),
                     rot_deg=rot_deg, mat=mat_frame, bevel=0.010)
        inner_h = max(0.05, height - 2.0 * frame_w)
        self.add_box((frame_w, inner_h, depth), center=(cx - hw + frame_w * 0.5, cy, cz + depth * 0.5),
                     rot_deg=rot_deg, mat=mat_frame, bevel=0.010)
        self.add_box((frame_w, inner_h, depth), center=(cx + hw - frame_w * 0.5, cy, cz + depth * 0.5),
                     rot_deg=rot_deg, mat=mat_frame, bevel=0.010)
        # Inner stepped gilt/bevel bead
        iw = max(0.06, width - 2.0 * frame_w)
        ih = max(0.06, height - 2.0 * frame_w)
        bead = min(0.032, frame_w * 0.35)
        if mat_inner:
            self.add_box((iw, bead, depth * 0.65), center=(cx, cy + ih * 0.5 - bead * 0.5, cz + depth * 0.32),
                         rot_deg=rot_deg, mat=mat_inner, bevel=0.004)
            self.add_box((iw, bead, depth * 0.65), center=(cx, cy - ih * 0.5 + bead * 0.5, cz + depth * 0.32),
                         rot_deg=rot_deg, mat=mat_inner, bevel=0.004)
            self.add_box((bead, max(0.02, ih - 2.0 * bead), depth * 0.65),
                         center=(cx - iw * 0.5 + bead * 0.5, cy, cz + depth * 0.32),
                         rot_deg=rot_deg, mat=mat_inner, bevel=0.004)
            self.add_box((bead, max(0.02, ih - 2.0 * bead), depth * 0.65),
                         center=(cx + iw * 0.5 - bead * 0.5, cy, cz + depth * 0.32),
                         rot_deg=rot_deg, mat=mat_inner, bevel=0.004)
        # Inner field panel (recessed or raised beveled plaque)
        if mat_field:
            if recess_field:
                self.add_box((iw - bead, ih - bead, depth * 0.32),
                             center=(cx, cy, cz + depth * 0.16), rot_deg=rot_deg, mat=mat_field, bevel=0.005)
            else:
                self.add_box((iw - bead * 2.2, ih - bead * 2.2, depth * 0.78),
                             center=(cx, cy, cz + depth * 0.42), rot_deg=rot_deg, mat=mat_field, bevel=0.012)

    def add_strut(self, p0, p1, radius, sides=6, mat="Mat_WroughtIron", r1=None):
        """Add a faceted cylindrical/polygonal strut connecting Unity points p0 -> p1."""
        v0 = Vector(p0)
        v1 = Vector(p1)
        d = v1 - v0
        length = d.length
        if length < 1e-5:
            return
        r_end = radius if r1 is None else r1
        dn = d.normalized()
        up_ref = Vector((0, 1, 0)) if abs(dn.y) < 0.92 else Vector((1, 0, 0))
        t1 = dn.cross(up_ref).normalized()
        t2 = dn.cross(t1).normalized()

        ring0 = []
        ring1 = []
        for i in range(sides):
            a = 2.0 * math.pi * i / sides
            off = t1 * math.cos(a) + t2 * math.sin(a)
            ring0.append(tuple(v0 + off * radius))
            ring1.append(tuple(v1 + off * r_end))
        self.add_loft([ring0, ring1], mat=mat, cap_start=True, cap_end=True)

    def add_tube_path(self, points, radii, sides=6, mat="Mat_WroughtIron", cap_start=True, cap_end=True,
                      scale_xy=(1.0, 1.0)):
        """Sweep a polygonal cross-section along a polyline of Unity points."""
        pts = [Vector(p) for p in points]
        if len(pts) < 2:
            return
        if isinstance(radii, (int, float)):
            rads = [float(radii)] * len(pts)
        else:
            rads = list(radii)
        s1, s2 = scale_xy
        rings = []
        prev_t1 = None
        for idx, p in enumerate(pts):
            if idx == 0:
                tang = (pts[1] - pts[0]).normalized()
            elif idx == len(pts) - 1:
                tang = (pts[-1] - pts[-2]).normalized()
            else:
                tang = (pts[idx + 1] - pts[idx - 1]).normalized()
            if prev_t1 is None:
                ref = Vector((0, 1, 0)) if abs(tang.y) < 0.9 else Vector((1, 0, 0))
                t1 = tang.cross(ref).normalized()
            else:
                t1 = (prev_t1 - tang * prev_t1.dot(tang))
                if t1.length < 1e-5:
                    ref = Vector((0, 1, 0)) if abs(tang.y) < 0.9 else Vector((1, 0, 0))
                    t1 = tang.cross(ref).normalized()
                else:
                    t1.normalize()
            t2 = tang.cross(t1).normalized()
            prev_t1 = t1
            r = rads[idx]
            ring = []
            for s in range(sides):
                a = 2.0 * math.pi * s / sides
                off = (t1 * math.cos(a) * s1 + t2 * math.sin(a) * s2) * r
                ring.append(tuple(p + off))
            rings.append(ring)
        self.add_loft(rings, mat=mat, cap_start=cap_start, cap_end=cap_end)

    def add_arch_opening_surround(self, width, spring_h, arch_r, frame_w, depth,
                                  center=(0, 0, 0), rot_deg=(0, 0, 0),
                                  mat="Mat_CreamStone", segments=12, keystone_mat=None):
        """Build a semicircular stone arch frame (jambs + impost capitals + voussoirs + projecting keystone)."""
        half_in = width * 0.5
        # Left & right jambs + base plinths
        for side in (-1.0, 1.0):
            jx = center[0] + side * (half_in + frame_w * 0.5)
            self.add_box((frame_w, spring_h, depth), center=(jx, center[1] + spring_h * 0.5, center[2]),
                         rot_deg=rot_deg, mat=mat, bevel=0.012)
            # Molded impost capital (2 stepped slabs)
            self.add_box((frame_w * 1.25, 0.06, depth * 1.12), center=(jx, center[1] + spring_h - 0.06, center[2]),
                         rot_deg=rot_deg, mat=mat, bevel=0.008)
            self.add_box((frame_w * 1.42, 0.09, depth * 1.22), center=(jx, center[1] + spring_h + 0.01, center[2]),
                         rot_deg=rot_deg, mat=mat, bevel=0.012)

        # Semicircular arch ring of sculpted trapezoidal voussoirs
        r_in = arch_r
        r_out = arch_r + frame_w
        k_mat = keystone_mat if keystone_mat else mat
        for i in range(segments):
            a0 = math.pi * i / segments
            a1 = math.pi * (i + 1) / segments
            is_key = (i == segments // 2 or (segments % 2 == 0 and i == segments // 2 - 1))
            extra_r = 0.055 if is_key else 0.0
            extra_z = 0.032 if is_key else 0.0
            pts = [
                (math.cos(a0) * r_in, spring_h + math.sin(a0) * r_in),
                (math.cos(a0) * (r_out + extra_r), spring_h + math.sin(a0) * (r_out + extra_r)),
                (math.cos(a1) * (r_out + extra_r), spring_h + math.sin(a1) * (r_out + extra_r)),
                (math.cos(a1) * r_in, spring_h + math.sin(a1) * r_in),
            ]
            self.add_extruded_poly_xy(pts, -depth * 0.5 - extra_z, depth * 0.5 + extra_z,
                                      center=center, rot_deg=rot_deg, mat=(k_mat if is_key else mat), bevel=0.008)

    def add_raw_bmesh_unity(self, tmp: bmesh.types.BMesh, mat: str, center=(0, 0, 0), rot_deg=(0, 0, 0),
                            recalc_normals=True):
        """Merge a custom Unity-space bmesh directly."""
        xform = self._transform_u_to_b_matrix(center=center, rot_deg=rot_deg)
        self._merge_tmp(tmp, xform, mat, recalc_normals=recalc_normals)

    def _merge_tmp(self, tmp: bmesh.types.BMesh, xform: Matrix, mat_name: str, recalc_normals=True):
        """Transform tmp bmesh into Blender space, fix winding/normals, and copy into self.bm."""
        if recalc_normals:
            bmesh.ops.recalc_face_normals(tmp, faces=tmp.faces)
        vert_map = {}
        for v in tmp.verts:
            co_b = xform @ v.co
            vert_map[v] = self.bm.verts.new(co_b)
        idx = self.mat_idx(mat_name)
        # Because xform has det < 0 (u2b reflection), reversing face loops preserves outward normals!
        for f in tmp.faces:
            try:
                nf = self.bm.faces.new([vert_map[v] for v in reversed(f.verts)])
                nf.material_index = idx
                nf.smooth = False
            except ValueError:
                pass

    def build_and_export(self, fbx_path: str):
        """Create Blender object, apply flat shading, export FBX for Unity, return stats dict."""
        reset_scene()

        mesh = bpy.data.meshes.new(self.name)
        self.bm.to_mesh(mesh)
        self.bm.free()

        # Blender 4.x/5.x-safe flat shading (NEVER mesh.use_auto_smooth!)
        mesh.polygons.foreach_set("use_smooth", [False] * len(mesh.polygons))
        mesh.update()

        for mname in self.mat_names:
            mesh.materials.append(get_material(mname))

        obj = bpy.data.objects.new(self.name, mesh)
        bpy.context.collection.objects.link(obj)
        bpy.context.view_layer.objects.active = obj
        obj.select_set(True)

        # Compute exact Unity-space bounding box from Blender vertices
        u_xs, u_ys, u_zs = [], [], []
        for v in mesh.vertices:
            u = b2u(v.co.x, v.co.y, v.co.z)
            u_xs.append(u.x)
            u_ys.append(u.y)
            u_zs.append(u.z)
        umin = (min(u_xs), min(u_ys), min(u_zs))
        umax = (max(u_xs), max(u_ys), max(u_zs))
        usize = (umax[0] - umin[0], umax[1] - umin[1], umax[2] - umin[2])

        # Count triangles (polygons after triangulation)
        tri_count = sum(max(1, len(p.vertices) - 2) for p in mesh.polygons)
        vert_count = len(mesh.vertices)

        os.makedirs(os.path.dirname(fbx_path), exist_ok=True)
        bpy.ops.export_scene.fbx(
            filepath=fbx_path,
            use_selection=True,
            apply_scale_options='FBX_SCALE_ALL',
            axis_forward='-Z',
            axis_up='Y',
            bake_space_transform=True,
            mesh_smooth_type='FACE',
            use_mesh_modifiers=True,
            add_leaf_bones=False,
        )

        fsize = os.path.getsize(fbx_path) if os.path.exists(fbx_path) else 0
        return {
            "file": os.path.basename(fbx_path),
            "bytes": fsize,
            "verts": vert_count,
            "tris": tri_count,
            "materials": list(self.mat_names),
            "unity_min": tuple(round(v, 3) for v in umin),
            "unity_max": tuple(round(v, 3) for v in umax),
            "unity_size": tuple(round(v, 3) for v in usize),
        }
