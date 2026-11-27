"""Algiers Walkable Street Hub medium-high precision faceted FBX builders (matching concept_street_hub_v2)."""

import math
import os
import bmesh
from mathutils import Vector
from scene_common import FacetedBuilder


def _add_diamond_iron_railing_span(b: FacetedBuilder, p0, p1, y_bot, y_top, mat="Mat_WroughtIron", bay_width=0.58):
    """Build an authentic French-Algiers diamond-lattice wrought-iron balustrade span matching concept_street_hub_v2."""
    v0 = Vector((p0[0], 0.0, p0[1]))
    v1 = Vector((p1[0], 0.0, p1[1]))
    seg = v1 - v0
    length = seg.length
    if length < 0.15:
        return
    d = seg.normalized()
    n_bays = max(1, int(round(length / bay_width)))
    step = length / n_bays
    mid_y = (y_bot + y_top) * 0.5
    h = y_top - y_bot

    # Heavy beveled top handrail & lower rail
    mid_pt = (v0 + v1) * 0.5
    yaw = math.degrees(math.atan2(d.x, d.z))
    b.add_box((0.062, 0.052, length + 0.05), center=(mid_pt.x, y_top, mid_pt.z),
              rot_deg=(0.0, yaw, 0.0), mat=mat, bevel=0.008)
    b.add_box((0.044, 0.036, length + 0.02), center=(mid_pt.x, y_bot + 0.05, mid_pt.z),
              rot_deg=(0.0, yaw, 0.0), mat=mat, bevel=0.005)
    b.add_box((0.036, 0.028, length), center=(mid_pt.x, y_top - 0.11, mid_pt.z),
              rot_deg=(0.0, yaw, 0.0), mat=mat, bevel=0.004)

    # Vertical posts & iconic diamond-lattice criss-cross ironwork in each bay
    ry0 = y_bot + 0.06
    ry1 = y_top - 0.11
    rmy = (ry0 + ry1) * 0.5
    for i in range(n_bays + 1):
        pt = v0 + d * (i * step)
        rad = 0.020 if (i == 0 or i == n_bays or i % 3 == 0) else 0.012
        b.add_strut((pt.x, y_bot, pt.z), (pt.x, y_top, pt.z), radius=rad, sides=6, mat=mat)
        if i < n_bays:
            p_a = v0 + d * (i * step)
            p_m = v0 + d * ((i + 0.5) * step)
            p_b = v0 + d * ((i + 1.0) * step)
            # Diamond X-bars + inner diamond lozenge
            b.add_strut((p_a.x, ry0, p_a.z), (p_b.x, ry1, p_b.z), radius=0.010, sides=6, mat=mat)
            b.add_strut((p_b.x, ry0, p_b.z), (p_a.x, ry1, p_a.z), radius=0.010, sides=6, mat=mat)
            # Diamond ring accents (4 facets around bay center)
            b.add_strut((p_m.x, ry0 + 0.04, p_m.z), (p_a.x + d.x * step * 0.18, rmy, p_a.z + d.z * step * 0.18), radius=0.009, sides=6, mat=mat)
            b.add_strut((p_a.x + d.x * step * 0.18, rmy, p_a.z + d.z * step * 0.18), (p_m.x, ry1 - 0.04, p_m.z), radius=0.009, sides=6, mat=mat)
            b.add_strut((p_m.x, ry1 - 0.04, p_m.z), (p_b.x - d.x * step * 0.18, rmy, p_b.z - d.z * step * 0.18), radius=0.009, sides=6, mat=mat)
            b.add_strut((p_b.x - d.x * step * 0.18, rmy, p_b.z - d.z * step * 0.18), (p_m.x, ry0 + 0.04, p_m.z), radius=0.009, sides=6, mat=mat)


def _add_arched_window_with_shutters(b: FacetedBuilder, cx, sill_y, wall_z, win_w, rect_h,
                                     shutter_mat="Mat_TurquoiseShutter", open_angle=35.0):
    """Build a Mediterranean recessed arched window with fanlight mullions + open louvered shutters."""
    arch_r = win_w * 0.5
    # Stone surround arch & sill
    b.add_arch_opening_surround(win_w, rect_h, arch_r, frame_w=0.14, depth=0.22,
                                center=(cx, sill_y, wall_z + 0.03), mat="Mat_CreamStone", segments=8)
    b.add_box((win_w + 0.42, 0.12, 0.28), center=(cx, sill_y - 0.04, wall_z + 0.06),
              mat="Mat_CreamStone", bevel=0.015)

    # Recessed deep glass backing (proud of recessed upper-story backing wall!)
    b.add_box((win_w + 0.04, rect_h + arch_r * 0.96, 0.08),
              center=(cx, sill_y + (rect_h + arch_r * 0.96) * 0.5, wall_z - 0.14),
              mat="Mat_DeepOcean")

    # Arched window frame & fanlight radial mullions
    b.add_box((0.055, rect_h + arch_r, 0.07), center=(cx, sill_y + (rect_h + arch_r) * 0.5, wall_z - 0.06),
              mat=shutter_mat, bevel=0.005)
    for hy in (sill_y + rect_h * 0.48, sill_y + rect_h):
        b.add_box((win_w, 0.055, 0.07), center=(cx, hy, wall_z - 0.06), mat=shutter_mat, bevel=0.005)
    # 3 radial fanlight spokes
    spring_y = sill_y + rect_h
    for deg in (45.0, 90.0, 135.0):
        rad = math.radians(deg)
        b.add_strut((cx, spring_y, wall_z - 0.06),
                    (cx + math.cos(rad) * arch_r, spring_y + math.sin(rad) * arch_r, wall_z - 0.06),
                    radius=0.018, sides=6, mat=shutter_mat)

    # Open louvered twin wooden shutters hinged at outer jambs
    sh_w = win_w * 0.52
    sh_h = rect_h + 0.08
    for side in (-1, 1):
        hinge_x = cx + side * (win_w * 0.5 + 0.08)
        ang = -side * open_angle  # swing outward from wall
        # Offset center of leaf outward from hinge
        rad = math.radians(ang)
        lx = hinge_x + side * (sh_w * 0.5) * math.cos(rad)
        lz = wall_z + 0.14 + (sh_w * 0.5) * abs(math.sin(rad))
        ly = sill_y + sh_h * 0.5
        # Shutter leaf outer slab
        b.add_box((sh_w, sh_h, 0.045), center=(lx, ly, lz), rot_deg=(0.0, ang, 0.0),
                  mat=shutter_mat, bevel=0.006)
        # Sculpted louver ribs along leaf
        n_slats = 9
        for s in range(n_slats):
            sy = sill_y + 0.16 + (sh_h - 0.32) * (s / max(1, n_slats - 1))
            b.add_box((sh_w - 0.10, 0.025, 0.068), center=(lx, sy, lz),
                      rot_deg=(28.0, ang, 0.0), mat=shutter_mat, bevel=0.002)


def build_algiers_facade_arcade_unit(out_dir: str):
    """Detailed 2-story Mediterranean French-colonial building module
    (width=9.0m, height=9.2m, depth=2.6m, bottom y=0, front face at +Z)
    with ground-floor recessed arched colonnade doors, upper-floor recessed arched windows
    with fanlight mullions & open louvered shutters, sculpted cornice molding,
    and a wrought-iron diamond-lattice Juliet balcony!
    """
    b = FacetedBuilder("Algiers_FacadeArcadeUnit")

    W = 9.0
    H = 9.2
    D = 2.6
    # Front wall plane sits at z = +1.3 (so depth spans [-1.3 .. +1.3], front face at +Z)
    z_back = -D * 0.5
    z_front = D * 0.5

    # 1. Core building mass (recessed slightly at ground floor arcade & upper window alcoves for real depth!)
    # Ground floor back wall recessed behind colonnade
    b.add_box_bounds(-W * 0.5, W * 0.5, 0.0, 4.15, z_back, z_front - 0.72, mat="Mat_WarmPlaster")
    # Upper story coral-terracotta rear mass + proud facade piers framing real recessed arched windows!
    b.add_box_bounds(-W * 0.5, W * 0.5, 4.15, 8.75, z_back, z_front - 0.22, mat="Mat_CoralTerracotta")
    # Proud upper-story coral facade segments around the 3 recessed arched window openings
    for x0, x1 in ((-4.50, -3.66), (-2.34, -0.71), (0.71, 2.34), (3.66, 4.50)):
        b.add_box_bounds(x0, x1, 4.15, 8.75, z_front - 0.22, z_front, mat="Mat_CoralTerracotta")
    # Lower apron & upper spandrel bands above/below the 3 upper windows
    b.add_box_bounds(-3.66, -2.34, 4.15, 5.25, z_front - 0.22, z_front, mat="Mat_CoralTerracotta")
    b.add_box_bounds(-0.71,  0.71, 4.15, 4.85, z_front - 0.22, z_front, mat="Mat_CoralTerracotta")
    b.add_box_bounds( 2.34,  3.66, 4.15, 5.25, z_front - 0.22, z_front, mat="Mat_CoralTerracotta")
    b.add_box_bounds(-3.66, -2.34, 7.75, 8.75, z_front - 0.22, z_front, mat="Mat_CoralTerracotta")
    b.add_box_bounds(-0.71,  0.71, 7.80, 8.75, z_front - 0.22, z_front, mat="Mat_CoralTerracotta")
    b.add_box_bounds( 2.34,  3.66, 7.75, 8.75, z_front - 0.22, z_front, mat="Mat_CoralTerracotta")

    # Ground floor stone colonnade piers & 3 recessed arched bays
    bay_xs = (-3.0, 0.0, 3.0)
    pier_xs = (-4.5, -1.5, 1.5, 4.5)
    for i, px in enumerate(pier_xs):
        pw = 0.56 if i in (0, 3) else 0.72
        cx = px + (0.28 if i == 0 else (-0.28 if i == 3 else 0.0))
        b.add_box((pw, 4.15, 0.78), center=(cx, 2.075, z_front - 0.36), mat="Mat_WarmPlaster", bevel=0.02)
        # Stone plinth base & capital
        b.add_box((pw + 0.12, 0.38, 0.88), center=(cx, 0.19, z_front - 0.35), mat="Mat_CreamStone", bevel=0.015)
        b.add_box((pw + 0.12, 0.18, 0.88), center=(cx, 2.55, z_front - 0.35), mat="Mat_CreamStone", bevel=0.015)

    # Spandrel wall above ground-floor arches (y = 3.50..4.15)
    b.add_box_bounds(-W * 0.5, W * 0.5, 3.55, 4.15, z_front - 0.72, z_front, mat="Mat_WarmPlaster")

    for bx in bay_xs:
        # Sculpted stone colonnade arch
        b.add_arch_opening_surround(2.15, 2.48, 1.075, frame_w=0.22, depth=0.78,
                                    center=(bx, 0.0, z_front - 0.36), mat="Mat_CreamStone", segments=10)
        # Recessed paneled mahogany door inside colonnade
        b.add_box((1.55, 2.65, 0.14), center=(bx, 1.325, z_front - 0.68), mat="Mat_MahoganyWood", bevel=0.015)
        b.add_box((1.22, 1.02, 0.06), center=(bx, 1.95, z_front - 0.60), mat="Mat_TerracottaDark", bevel=0.008)
        b.add_box((1.22, 0.92, 0.06), center=(bx, 0.78, z_front - 0.60), mat="Mat_TerracottaDark", bevel=0.008)
        b.add_box((1.82, 0.14, 0.24), center=(bx, 0.07, z_front - 0.64), mat="Mat_CreamStone", bevel=0.01)

    # 2. Horizontal Stringcourse Belt Molding between 1st & 2nd floor
    b.add_box((W + 0.10, 0.28, 0.36), center=(0.0, 4.22, z_front + 0.06), mat="Mat_CreamStone", bevel=0.025)
    b.add_box((W + 0.04, 0.14, 0.22), center=(0.0, 4.42, z_front + 0.02), mat="Mat_WarmOchre", bevel=0.015)

    # 3. Upper-Floor Arched Windows with Open Louvered Shutters
    _add_arched_window_with_shutters(b, -3.0, 5.25, z_front, 1.28, 1.85, shutter_mat="Mat_TurquoiseShutter", open_angle=32.0)
    _add_arched_window_with_shutters(b,  0.0, 4.85, z_front, 1.38, 2.25, shutter_mat="Mat_CobaltShutter", open_angle=26.0)
    _add_arched_window_with_shutters(b,  3.0, 5.25, z_front, 1.28, 1.85, shutter_mat="Mat_TurquoiseShutter", open_angle=32.0)

    # 4. Wrought-Iron Diamond-Lattice Juliet Balcony on Center Upper Window!
    jb_w = 2.15
    jb_d = 0.62
    jb_y = 4.78
    # Stone slab & 2 sculpted corbel brackets
    b.add_box((jb_w, 0.16, jb_d), center=(0.0, jb_y, z_front + jb_d * 0.5), mat="Mat_CreamStone", bevel=0.018)
    for cx_corb in (-0.78, 0.78):
        b.add_extruded_poly_yz(
            [(jb_y - 0.06, z_front), (jb_y - 0.06, z_front + jb_d - 0.06),
             (jb_y - 0.26, z_front + jb_d * 0.55), (jb_y - 0.44, z_front + 0.10), (jb_y - 0.44, z_front)],
            cx_corb - 0.09, cx_corb + 0.09, mat="Mat_CreamStone", bevel=0.01
        )
    # Diamond-lattice iron railing wrapping front & sides of Juliet balcony
    z_rail = z_front + jb_d - 0.05
    _add_diamond_iron_railing_span(b, (-jb_w * 0.5 + 0.05, z_rail), (jb_w * 0.5 - 0.05, z_rail), jb_y + 0.08, jb_y + 0.98)
    _add_diamond_iron_railing_span(b, (-jb_w * 0.5 + 0.05, z_front), (-jb_w * 0.5 + 0.05, z_rail), jb_y + 0.08, jb_y + 0.98)
    _add_diamond_iron_railing_span(b, ( jb_w * 0.5 - 0.05, z_front), ( jb_w * 0.5 - 0.05, z_rail), jb_y + 0.08, jb_y + 0.98)

    # 5. Sculpted Upper Cornice Molding + Roof Parapet (y = 8.65 -> 9.20)
    b.add_box((W + 0.14, 0.18, 0.40), center=(0.0, 8.68, z_front + 0.08), mat="Mat_CreamStone", bevel=0.02)
    b.add_box((W + 0.24, 0.24, 0.56), center=(0.0, 8.90, z_front + 0.14), mat="Mat_CreamStone", bevel=0.025)
    b.add_box_bounds(-W * 0.5, W * 0.5, 8.75, 9.20, z_back, z_front + 0.04, mat="Mat_WarmOchre", bevel=0.015)

    return b.build_and_export(os.path.join(out_dir, "Algiers_FacadeArcadeUnit.fbx"))


def build_algiers_overhanging_balcony(out_dir: str):
    """Iconic Meursault 2nd-floor balcony (width=7.0m, depth=2.1m, projecting +Z from z=0, slab top y=0.24m)
    with sculpted corbel brackets, stone slab, and intricate diamond-lattice wrought-iron balustrade.
    """
    b = FacetedBuilder("Algiers_OverhangingBalcony")

    W = 7.0
    D = 2.1
    slab_h = 0.24

    # 1. Stepped stone balcony slab (y = 0 -> 0.24, z = 0 -> 2.1)
    b.add_box_bounds(-W * 0.5, W * 0.5, 0.0, slab_h, 0.0, D, mat="Mat_CreamStone", bevel=0.022)
    # Recessed tiled floor deck on top (Mat_WarmOchre)
    b.add_box_bounds(-W * 0.5 + 0.14, W * 0.5 - 0.14, slab_h - 0.02, slab_h + 0.015, 0.04, D - 0.14,
                     mat="Mat_WarmOchre", bevel=0.005)
    # Decorative lower cornice trim under slab edge
    b.add_box_bounds(-W * 0.5 - 0.06, W * 0.5 + 0.06, -0.08, 0.02, 0.0, D - 0.10,
                     mat="Mat_SaffronWall", bevel=0.014)

    # 2. 5 Sculpted Stepped Corbel Brackets underneath (y = -0.58 -> 0.0)
    for cx in (-3.0, -1.5, 0.0, 1.5, 3.0):
        b.add_extruded_poly_yz(
            [(0.0, 0.0), (0.0, D - 0.18), (-0.18, D - 0.26), (-0.28, D * 0.58),
             (-0.46, 0.52), (-0.58, 0.22), (-0.58, 0.0)],
            cx - 0.12, cx + 0.12, mat="Mat_CreamStone", bevel=0.012
        )

    # 3. Intricate Diamond-Lattice Wrought-Iron Balustrade (front + left + right sides)
    y_bot = slab_h
    y_top = slab_h + 1.02
    x_l = -W * 0.5 + 0.08
    x_r =  W * 0.5 - 0.08
    z_f = D - 0.08

    _add_diamond_iron_railing_span(b, (x_l, z_f), (x_r, z_f), y_bot, y_top, bay_width=0.56)
    _add_diamond_iron_railing_span(b, (x_l, 0.05), (x_l, z_f), y_bot, y_top, bay_width=0.52)
    _add_diamond_iron_railing_span(b, (x_r, 0.05), (x_r, z_f), y_bot, y_top, bay_width=0.52)

    # Ornate corner newel finials
    for nx, nz in ((x_l, z_f), (x_r, z_f)):
        b.add_revolved(
            [(0.036, 0.0), (0.042, 0.03), (0.024, 0.065), (0.036, 0.095), (0.012, 0.135)],
            sides=8, center=(nx, y_top + 0.02, nz), mat="Mat_WroughtIron"
        )

    return b.build_and_export(os.path.join(out_dir, "Algiers_OverhangingBalcony.fbx"))


def build_algiers_streetcar(out_dir: str):
    """Medium-high detail vintage 1940s Algiers tramcar
    (width=2.1m, length=5.6m, height=3.1m, bottom y=0, facing -Z)
    with sculpted crimson lower paneled body, sunlit gold clerestory cabin,
    5 recessed multi-pane arched windows per side + front 3-pane cab, curved roof monitor,
    twin brass headlights, iron cowcatcher bumper, undercarriage bogie wheels, and folding roof pantograph!
    """
    b = FacetedBuilder("Algiers_Streetcar")

    W = 2.10
    L = 5.60
    hw = W * 0.5
    hl = L * 0.5

    # 1. Undercarriage Bogie Frame + 4 Flanged Iron Wheels resting cleanly at y=0
    wheel_r = 0.28
    b.add_box((1.52, 0.22, 3.65), center=(0.0, 0.36, 0.0), mat="Mat_WroughtIron", bevel=0.015)
    # Axle boxes & side bogie beams
    for sx in (-0.82, 0.82):
        b.add_box((0.12, 0.18, 2.75), center=(sx, 0.34, 0.0), mat="Mat_WroughtIron", bevel=0.01)
        for wz in (-1.35, 1.35):
            # Flanged wheel (outer tread + inner flange, bottom cleanly at y=0!)
            b.add_prism(12, wheel_r - 0.025, wheel_r - 0.025, 0.11, center=(sx, wheel_r, wz), rot_deg=(0.0, 0.0, 90.0),
                        mat="Mat_WroughtIron", bevel=0.008)
            b.add_prism(12, wheel_r, wheel_r, 0.03,
                        center=(sx - (0.06 if sx > 0 else -0.06), wheel_r, wz),
                        rot_deg=(0.0, 0.0, 90.0), mat="Mat_WroughtIron")
            # Axle hub
            b.add_prism(8, 0.075, 0.075, 0.16, center=(sx, wheel_r, wz), rot_deg=(0.0, 0.0, 90.0),
                        mat="Mat_BrassGold")
    # Axles connecting wheels
    for wz in (-1.35, 1.35):
        b.add_strut((-0.82, wheel_r, wz), (0.82, wheel_r, wz), radius=0.055, sides=8, mat="Mat_WroughtIron")

    # Iron Cowcatcher Bumpers (front at -Z, rear at +Z)
    for sz in (-1.0, 1.0):
        z_end = sz * hl
        b.add_box((W - 0.16, 0.16, 0.22), center=(0.0, 0.48, z_end + sz * 0.04), mat="Mat_WroughtIron", bevel=0.015)
        # Angled iron cowcatcher grate bars
        for gx in (-0.72, -0.48, -0.24, 0.0, 0.24, 0.48, 0.72):
            b.add_strut((gx, 0.44, z_end - sz * 0.05), (gx * 0.88, 0.12, z_end + sz * 0.12),
                        radius=0.016, sides=6, mat="Mat_WroughtIron")
        b.add_box((1.54, 0.045, 0.06), center=(0.0, 0.14, z_end + sz * 0.10), mat="Mat_WroughtIron", bevel=0.006)
        # Corner boarding steps
        for sx in (-1.0, 1.0):
            b.add_box((0.18, 0.045, 0.62), center=(sx * (hw - 0.04), 0.34, sz * (hl - 0.48)),
                      mat="Mat_WroughtIron", bevel=0.005)

    # 2. Lower Crimson Paneled Body (y = 0.50 -> 1.48m)
    # Tapered beveled chamfer ends (octagonal tram silhouette)
    def _tram_ring(y, rx, rz, chamfer=0.22):
        return [
            (-rx + chamfer, y, -rz),
            ( rx - chamfer, y, -rz),
            ( rx, y, -rz + chamfer),
            ( rx, y,  rz - chamfer),
            ( rx - chamfer, y,  rz),
            (-rx + chamfer, y,  rz),
            (-rx, y,  rz - chamfer),
            (-rx, y, -rz + chamfer),
        ]

    b.add_loft([
        _tram_ring(0.50, hw - 0.06, hl - 0.08, 0.26),
        _tram_ring(0.62, hw,        hl,        0.26),
        _tram_ring(1.44, hw,        hl,        0.26),
        _tram_ring(1.50, hw + 0.02, hl + 0.02, 0.26),
    ], mat="Accent_TramRed")

    # Raised brass waist belt rail & decorative recessed lower crimson panels
    b.add_loft([
        _tram_ring(1.46, hw + 0.03, hl + 0.03, 0.26),
        _tram_ring(1.53, hw + 0.03, hl + 0.03, 0.26),
    ], mat="Mat_BrassGold", cap_start=False, cap_end=False)
    for sx in (-1.0, 1.0):
        for i in range(5):
            pz = -1.76 + i * 0.88
            b.add_box((0.03, 0.56, 0.72), center=(sx * (hw + 0.005), 1.02, pz), mat="Mat_TerracottaDark", bevel=0.006)
            b.add_box((0.04, 0.46, 0.62), center=(sx * (hw + 0.008), 1.02, pz), mat="Accent_TramRed", bevel=0.006)

    # Twin Brass Headlights on front (-Z) apron + single rear tail lamp
    for hx in (-0.52, 0.52):
        b.add_prism(10, 0.115, 0.13, 0.12, center=(hx, 0.96, -hl - 0.03), rot_deg=(90.0, 0.0, 0.0),
                    mat="Mat_BrassGold", bevel=0.008)
        b.add_prism(10, 0.095, 0.095, 0.03, center=(hx, 0.96, -hl - 0.095), rot_deg=(90.0, 0.0, 0.0),
                    mat="Accent_BladeWhite")
    # Center front brass destination plaque
    b.add_box((0.76, 0.18, 0.05), center=(0.0, 2.38, -hl + 0.04), mat="Mat_WroughtIron", bevel=0.006)
    b.add_box((0.64, 0.11, 0.03), center=(0.0, 2.38, -hl + 0.01), mat="Accent_BladeWhite")

    # 3. Upper Sunlit Gold Clerestory Cabin (y = 1.50 -> 2.42m)
    # Recessed dark window glass core
    b.add_loft([
        _tram_ring(1.52, hw - 0.08, hl - 0.10, 0.24),
        _tram_ring(2.38, hw - 0.08, hl - 0.10, 0.24),
    ], mat="Mat_DeepOcean")

    # Upper gold cornice & window header frieze
    b.add_loft([
        _tram_ring(2.22, hw, hl, 0.26),
        _tram_ring(2.44, hw + 0.03, hl + 0.03, 0.26),
    ], mat="Accent_TramGold")

    # 5 Recessed Multi-Pane Arched Windows per side (6 vertical gold pilasters + upper arch headers)
    win_z_centers = [-1.76 + i * 0.88 for i in range(5)]
    pilaster_zs = [-2.20 + i * 0.88 for i in range(6)]
    for sx in (-1.0, 1.0):
        for pz in pilaster_zs:
            b.add_box((0.12, 0.78, 0.13), center=(sx * (hw - 0.03), 1.88, pz), mat="Accent_TramGold", bevel=0.008)
        for wz in win_z_centers:
            # Horizontal mullion bar + arched transom bar inside each window
            b.add_box((0.06, 0.045, 0.76), center=(sx * (hw - 0.05), 2.02, wz), mat="Accent_TramGold", bevel=0.004)
            b.add_box((0.05, 0.04, 0.76), center=(sx * (hw - 0.06), 1.54, wz), mat="Mat_BrassGold", bevel=0.003)

    # Front (-Z) & Rear (+Z) 3-Pane Operator Cabs
    for sz in (-1.0, 1.0):
        # 4 mullions creating 3 front cab panes
        for mx in (-0.78, -0.28, 0.28, 0.78):
            b.add_box((0.10, 0.78, 0.12), center=(mx, 1.88, sz * (hl - 0.04)), mat="Accent_TramGold", bevel=0.007)
        # Corner angled cab posts
        for sx in (-1.0, 1.0):
            b.add_box((0.14, 0.78, 0.14), center=(sx * (hw - 0.12), 1.88, sz * (hl - 0.14)),
                      rot_deg=(0.0, 45.0, 0.0), mat="Accent_TramGold", bevel=0.008)

    # 4. Vaulted Curved Roof + Raised Clerestory Roof Monitor (y = 2.44 -> 2.74m)
    b.add_loft([
        _tram_ring(2.44, hw + 0.07, hl + 0.10, 0.28),
        _tram_ring(2.53, hw + 0.04, hl + 0.07, 0.28),
        _tram_ring(2.60, hw - 0.18, hl - 0.16, 0.24),
    ], mat="Accent_TramGold")
    # Raised clerestory monitor deck along center of roof
    b.add_loft([
        _tram_ring(2.58, 0.56, 2.05, 0.16),
        _tram_ring(2.71, 0.54, 2.00, 0.16),
        _tram_ring(2.76, 0.44, 1.90, 0.14),
    ], mat="Mat_TerracottaDark")
    # Monitor side clerestory vent louvers
    for sx in (-0.55, 0.55):
        for vz in (-1.4, -0.7, 0.0, 0.7, 1.4):
            b.add_box((0.04, 0.08, 0.46), center=(sx, 2.65, vz), mat="Accent_WindowGlow")

    # 5. Folding Diamond Scissor Roof Pantograph (y = 2.75 -> 3.10m)
    py_base = 2.75
    py_mid = 2.94
    py_top = 3.09
    b.add_box((0.72, 0.045, 0.66), center=(0.0, py_base, 0.0), mat="Mat_WroughtIron", bevel=0.005)
    for sx in (-0.28, 0.28):
        b.add_strut((sx, py_base, -0.26), (sx, py_mid, -0.52), radius=0.015, sides=6, mat="Mat_WroughtIron")
        b.add_strut((sx, py_base,  0.26), (sx, py_mid,  0.52), radius=0.015, sides=6, mat="Mat_WroughtIron")
        b.add_strut((sx, py_mid, -0.52), (sx, py_top, -0.06), radius=0.013, sides=6, mat="Mat_WroughtIron")
        b.add_strut((sx, py_mid,  0.52), (sx, py_top,  0.06), radius=0.013, sides=6, mat="Mat_WroughtIron")
    # Pantograph collector contact bow
    b.add_strut((-0.68, py_top, 0.0), (0.68, py_top, 0.0), radius=0.018, sides=6, mat="Mat_WroughtIron")
    b.add_strut((-0.68, py_top, 0.0), (-0.82, py_top - 0.08, 0.0), radius=0.014, sides=6, mat="Mat_WroughtIron")
    b.add_strut(( 0.68, py_top, 0.0), ( 0.82, py_top - 0.08, 0.0), radius=0.014, sides=6, mat="Mat_WroughtIron")

    return b.build_and_export(os.path.join(out_dir, "Algiers_Streetcar.fbx"))


def _add_palm_frond(b: FacetedBuilder, origin, yaw_deg, pitch_deg, length, width, droop, mat="Mat_PalmEmerald"):
    """Sculpt a multi-segment V-folded emerald palm frond with serrated leaflet silhouette."""
    yaw = math.radians(yaw_deg)
    pitch = math.radians(pitch_deg)
    fwd = Vector((math.sin(yaw), 0.0, math.cos(yaw)))
    right = Vector((math.cos(yaw), 0.0, -math.sin(yaw)))
    up = Vector((0.0, 1.0, 0.0))

    n_segs = 7
    spine_pts = []
    for i in range(n_segs + 1):
        t = i / n_segs
        dist = length * t
        # Graceful parabolic arch upward then drooping downward
        y_off = math.sin(pitch) * dist - droop * (t * t) * length
        horiz = math.cos(pitch) * dist
        spine_pts.append(Vector(origin) + fwd * horiz + up * y_off)

    # Central woody midrib
    b.add_tube_path(spine_pts, [0.036 * (1.0 - 0.72 * (i / n_segs)) for i in range(n_segs + 1)],
                    sides=5, mat=mat)

    # V-folded serrated leaflet blades on both left and right sides of the spine
    tmp = bmesh.new()
    for i in range(n_segs):
        t0 = i / n_segs
        t1 = (i + 1) / n_segs
        tm = (t0 + t1) * 0.5
        p0, p1 = spine_pts[i], spine_pts[i + 1]
        pm = (p0 + p1) * 0.5

        # Envelope width peaks around t=0.45 and tapers cleanly to tip
        env0 = math.sin(math.pi * min(1.0, t0 * 0.92 + 0.08))
        env1 = math.sin(math.pi * min(1.0, t1 * 0.92 + 0.08))
        envm = math.sin(math.pi * min(1.0, tm * 0.92 + 0.08))

        w0 = width * env0 * 0.78
        w1 = width * env1 * 0.78
        wm = width * envm * 1.15  # serrated peak sticking outward!
        drop0 = w0 * 0.36
        drop1 = w1 * 0.36
        dropm = wm * 0.42

        for side in (-1.0, 1.0):
            # Each segment forms a faceted V-folded serrated leaflet chevron with real thickness
            a0 = p0 + up * 0.015
            a1 = p1 + up * 0.015
            outer_0 = p0 + right * (side * w0) - up * drop0 + fwd * 0.04
            outer_m = pm + right * (side * wm) - up * dropm + fwd * 0.09
            outer_1 = p1 + right * (side * w1) - up * drop1 + fwd * 0.04
            # Upper face + underside face (slight thickness so solid from all angles!)
            th = Vector((0.0, -0.022, 0.0))
            v_a0 = tmp.verts.new(a0)
            v_a1 = tmp.verts.new(a1)
            v_o0 = tmp.verts.new(outer_0)
            v_om = tmp.verts.new(outer_m)
            v_o1 = tmp.verts.new(outer_1)

            vb_a0 = tmp.verts.new(a0 + th)
            vb_a1 = tmp.verts.new(a1 + th)
            vb_o0 = tmp.verts.new(outer_0 + th * 0.4)
            vb_om = tmp.verts.new(outer_m + th * 0.4)
            vb_o1 = tmp.verts.new(outer_1 + th * 0.4)

            if side > 0:
                tmp.faces.new((v_a0, v_o0, v_om, v_a1))
                tmp.faces.new((v_a1, v_om, v_o1))
                tmp.faces.new((vb_a1, vb_om, vb_o0, vb_a0))
                tmp.faces.new((vb_o1, vb_om, vb_a1))
            else:
                tmp.faces.new((v_a1, v_om, v_o0, v_a0))
                tmp.faces.new((v_o1, v_om, v_a1))
                tmp.faces.new((vb_a0, vb_o0, vb_om, vb_a1))
                tmp.faces.new((vb_a1, vb_om, vb_o1))

    b.add_raw_bmesh_unity(tmp, mat=mat)
    tmp.free()


def build_algiers_palm_tree(out_dir: str):
    """Sculpted multi-ring gently curved Mediterranean date palm (height=6.8m, bottom y=0)
    with ringed bark trunk segments, crown shaft, and 14 gracefully arched V-folded emerald palm fronds.
    """
    b = FacetedBuilder("Algiers_PalmTree")

    trunk_h = 5.65
    n_rings = 16
    seg_h = trunk_h / n_rings

    # 1. Flared root collar at y=0 + 16 Ringed Bark Trunk Segments curving gently
    for i in range(n_rings):
        t0 = i / n_rings
        t1 = (i + 1) / n_rings
        y0 = t0 * trunk_h
        y1 = t1 * trunk_h
        # Gentle Mediterranean lean curve
        x0 = math.sin(t0 * math.pi * 0.85) * 0.34
        z0 = math.sin(t0 * math.pi * 0.65) * 0.16
        x1 = math.sin(t1 * math.pi * 0.85) * 0.34
        z1 = math.sin(t1 * math.pi * 0.65) * 0.16

        # Taper from flared root base to slender neck, then slight crown swell at top
        r_base = 0.29 * (1.0 - 0.44 * t0) + (0.05 if i == 0 else 0.0)
        r_top = 0.29 * (1.0 - 0.44 * t1) + 0.032  # flared bark-ring lip!

        r0, r1 = [], []
        sides = 7
        twist = i * 0.18
        for s in range(sides):
            a = twist + 2.0 * math.pi * s / sides
            r0.append((x0 + math.cos(a) * r_base, y0, z0 + math.sin(a) * r_base))
            r1.append((x1 + math.cos(a) * r_top, y1, z1 + math.sin(a) * r_top))
        b.add_loft([r0, r1], mat="Mat_PalmTrunk", cap_start=(i == 0), cap_end=(i == n_rings - 1))

    # Crown shaft & date-cluster core at top of trunk
    crown_x = math.sin(math.pi * 0.85) * 0.34
    crown_z = math.sin(math.pi * 0.65) * 0.16
    crown_origin = (crown_x, trunk_h + 0.08, crown_z)
    b.add_revolved(
        [(0.18, -0.10), (0.27, 0.06), (0.24, 0.24), (0.12, 0.36)],
        sides=8, center=crown_origin, mat="Mat_PalmTrunk"
    )

    # 2. 14 Gracefully Arched V-Folded Emerald Palm Fronds (8 lower wide fronds + 6 upper arching fronds)
    for i in range(8):
        yaw = i * 45.0 + (i % 2) * 8.0
        _add_palm_frond(
            b,
            origin=(crown_x, trunk_h + 0.08, crown_z),
            yaw_deg=yaw,
            pitch_deg=26.0 + (i % 3) * 5.0,
            length=2.45 + (i % 2) * 0.22,
            width=0.52,
            droop=0.72,
            mat="Mat_PalmEmerald",
        )
    for i in range(6):
        yaw = i * 60.0 + 22.0
        _add_palm_frond(
            b,
            origin=(crown_x, trunk_h + 0.22, crown_z),
            yaw_deg=yaw,
            pitch_deg=54.0 + (i % 2) * 6.0,
            length=1.95 + (i % 2) * 0.16,
            width=0.44,
            droop=0.46,
            mat="Mat_PalmEmerald",
        )

    return b.build_and_export(os.path.join(out_dir, "Algiers_PalmTree.fbx"))


def build_algiers_bistro_set(out_dir: str):
    """Sculpted round Café Céleste table (height=0.76m) with ornate tripod wrought-iron pedestal,
    two coffee cups + carafe on top, and a matching bentwood café chair (seat=0.46m).
    """
    b = FacetedBuilder("Algiers_BistroSet")

    # 1. Round Café Table at (0, 0, 0), top y = 0.76m
    table_h = 0.76
    # Marble/ochre beveled round tabletop + brass rim band
    b.add_prism(12, 0.45, 0.46, 0.042, center=(0.0, table_h - 0.021, 0.0), mat="Mat_WarmOchre", bevel=0.008)
    b.add_prism(12, 0.472, 0.472, 0.032, center=(0.0, table_h - 0.024, 0.0), mat="Mat_BrassGold")
    # Turned wrought-iron central column
    b.add_revolved(
        [
            (0.085, 0.08), (0.065, 0.14), (0.042, 0.22), (0.055, 0.36),
            (0.036, 0.48), (0.044, 0.64), (0.110, 0.72),
        ],
        sides=8, center=(0.0, 0.0, 0.0), mat="Mat_WroughtIron"
    )
    # 3 Curved tripod wrought-iron scroll legs resting at y=0
    for i in range(3):
        a = math.radians(i * 120.0 + 30.0)
        ca, sa = math.cos(a), math.sin(a)
        pts = [
            (ca * 0.055, 0.22, sa * 0.055),
            (ca * 0.180, 0.19, sa * 0.180),
            (ca * 0.285, 0.10, sa * 0.285),
            (ca * 0.320, 0.015, sa * 0.320),
        ]
        b.add_tube_path(pts, [0.022, 0.020, 0.018, 0.016], sides=6, mat="Mat_WroughtIron")
        b.add_prism(6, 0.028, 0.022, 0.018, center=(ca * 0.320, 0.009, sa * 0.320), mat="Mat_WroughtIron")

    # Two Coffee Cups + Saucers + Brass Carafe on tabletop
    for cx, cz, cmat in ((-0.15, 0.11, "Accent_BladeWhite"), (0.18, -0.06, "Accent_Canary")):
        b.add_revolved([(0.038, 0.0), (0.068, 0.012), (0.060, 0.014)], sides=10, center=(cx, table_h, cz), mat="Accent_BladeWhite")
        b.add_revolved([(0.030, 0.008), (0.042, 0.068), (0.035, 0.068), (0.026, 0.018)], sides=8, center=(cx, table_h, cz), mat=cmat)
        b.add_tube_path(
            [(cx + 0.036, table_h + 0.056, cz), (cx + 0.060, table_h + 0.042, cz), (cx + 0.034, table_h + 0.022, cz)],
            0.0055, sides=5, mat=cmat
        )
    # Small carafe center-back
    b.add_revolved(
        [(0.048, 0.0), (0.052, 0.025), (0.040, 0.125), (0.030, 0.165), (0.036, 0.185), (0.014, 0.205)],
        sides=8, center=(-0.05, table_h, -0.14), mat="Mat_BrassGold"
    )

    # 2. Matching Bentwood Café Chair beside table at x = +0.72, facing -X toward table
    ch_x = 0.72
    seat_y = 0.46
    # Round beveled seat
    b.add_prism(10, 0.205, 0.21, 0.032, center=(ch_x, seat_y - 0.016, 0.0), mat="Mat_MahoganyWood", bevel=0.006)
    # 4 gracefully curved bentwood legs + circular foot ring
    for i in range(4):
        a = math.radians(i * 90.0 + 45.0)
        ca, sa = math.cos(a), math.sin(a)
        b.add_tube_path(
            [
                (ch_x + ca * 0.205, 0.0, sa * 0.205),
                (ch_x + ca * 0.180, 0.22, sa * 0.180),
                (ch_x + ca * 0.165, seat_y - 0.025, sa * 0.165),
            ],
            [0.013, 0.015, 0.016], sides=6, mat="Mat_MahoganyWood"
        )
    # Circular under-seat stretcher ring
    ring_pts = [(ch_x + math.cos(2 * math.pi * i / 10) * 0.178, 0.20, math.sin(2 * math.pi * i / 10) * 0.178) for i in range(11)]
    b.add_tube_path(ring_pts, 0.010, sides=5, mat="Mat_MahoganyWood", cap_start=False, cap_end=False)

    # Classic bentwood arched loop backrest (on +X side of chair so chair faces -X toward table!)
    loop_pts = []
    for i in range(11):
        t = i / 10.0  # 0 -> 1 along hoop from -Z seat edge up over crest to +Z seat edge
        ang = math.pi * t
        lz = -math.cos(ang) * 0.185
        ly = seat_y + math.sin(ang) * 0.42
        lx = ch_x + 0.165 + math.sin(ang) * 0.075
        loop_pts.append((lx, ly, lz))
    b.add_tube_path(loop_pts, 0.014, sides=6, mat="Mat_MahoganyWood")
    # Inner smaller bentwood heart/arch loop
    inner_pts = []
    for i in range(9):
        t = i / 8.0
        ang = math.pi * t
        lz = -math.cos(ang) * 0.115
        ly = seat_y + 0.02 + math.sin(ang) * 0.30
        lx = ch_x + 0.165 + math.sin(ang) * 0.055
        inner_pts.append((lx, ly, lz))
    b.add_tube_path(inner_pts, 0.010, sides=5, mat="Mat_MahoganyWood")

    return b.build_and_export(os.path.join(out_dir, "Algiers_BistroSet.fbx"))


def build_algiers_sailboat(out_dir: str):
    """Sculpted faceted Mediterranean lateen-rigged sailboat (length=3.8m along Z, keel y=0)
    with curved hull planking, mast, boom, and billowed faceted lateen sail (Accent_BladeWhite).
    """
    b = FacetedBuilder("Algiers_Sailboat")

    # 1. Curved Multi-Station Faceted Hull (z = -1.90 stern -> +1.90 bow, y = 0.0 keel -> 0.68 gunwale)
    stations = [
        # (z, half_w_keel, half_w_chine, half_w_gunwale, y_keel, y_chine, y_gunwale)
        (-1.85, 0.06, 0.32, 0.44, 0.18, 0.32, 0.62),
        (-1.10, 0.08, 0.50, 0.65, 0.06, 0.24, 0.56),
        ( 0.00, 0.08, 0.56, 0.72, 0.00, 0.20, 0.54),
        ( 0.95, 0.06, 0.42, 0.56, 0.04, 0.24, 0.60),
        ( 1.90, 0.015, 0.03, 0.05, 0.20, 0.42, 0.72),
    ]
    hull_rings = []
    for z, wk, wc, wg, yk, yc, yg in stations:
        hull_rings.append([
            (-wk, yk, z), (wk, yk, z),
            (wc, yc, z), (wg, yg, z),
            (wg * 0.85, yg - 0.06, z), (-wg * 0.85, yg - 0.06, z),
            (-wg, yg, z), (-wc, yc, z),
        ])
    b.add_loft(hull_rings, mat="Mat_CoralTerracotta", cap_start=True, cap_end=True)

    # Cream gunwale rubbing strake & keel skeg
    b.add_box((0.08, 0.14, 2.75), center=(0.0, 0.07, -0.05), mat="Mat_MahoganyWood", bevel=0.01)
    # Wooden thwarts (deck benches) + rudder & tiller
    for bz, bw in ((-1.15, 0.96), (-0.15, 1.18), (0.80, 0.86)):
        b.add_box((bw, 0.05, 0.26), center=(0.0, 0.46, bz), mat="Mat_MahoganyWood", bevel=0.008)
    b.add_box((0.05, 0.50, 0.32), center=(0.0, 0.32, -1.96), mat="Mat_MahoganyWood", bevel=0.006)
    b.add_strut((0.0, 0.58, -1.92), (0.0, 0.66, -1.22), radius=0.022, sides=6, mat="Mat_MahoganyWood")

    # 2. Mast + Angled Lateen Yard Spar + Lower Boom
    b.add_prism(8, 0.055, 0.032, 3.15, center=(0.0, 0.38, 0.28), base_at_center=True, mat="Mat_MahoganyWood")
    # Classic angled Mediterranean lateen yard spar
    yard_p0 = (0.02, 1.05, 1.75)
    yard_p1 = (0.04, 3.95, -1.45)
    b.add_strut(yard_p0, yard_p1, radius=0.032, sides=6, mat="Mat_MahoganyWood", r1=0.018)
    # Lower boom
    boom_p0 = (0.02, 0.92, 0.32)
    boom_p1 = (0.14, 1.08, -1.78)
    b.add_strut(boom_p0, boom_p1, radius=0.026, sides=6, mat="Mat_MahoganyWood", r1=0.018)

    # 3. Billowed Faceted Triangular Lateen Sail (Accent_BladeWhite, 4x4 grid with wind belly!)
    tmp = bmesh.new()
    v_tack = Vector((0.04, 1.06, 1.68))
    v_peak = Vector((0.06, 3.88, -1.40))
    v_clew = Vector((0.16, 1.10, -1.72))

    # Build a 4-tier triangular faceted grid with wind-bellied +X displacement
    N = 4
    grid = {}
    for i in range(N + 1):
        for j in range(N + 1 - i):
            u = i / N
            v = j / N
            w = 1.0 - u - v
            p = v_tack * w + v_peak * u + v_clew * v
            # Billow outward along +X where interior (u*v*w > 0)
            belly = 27.0 * u * v * w * 0.42
            p = p + Vector((belly, 0.0, 0.0))
            grid[(i, j)] = (tmp.verts.new(p), tmp.verts.new(p + Vector((-0.028, 0.0, 0.0))))

    for i in range(N):
        for j in range(N - i):
            a0, a1 = grid[(i, j)]
            b0, b1 = grid[(i + 1, j)]
            c0, c1 = grid[(i, j + 1)]
            tmp.faces.new((a0, b0, c0))
            tmp.faces.new((c1, b1, a1))
            if i + j + 2 <= N:
                d0, d1 = grid[(i + 1, j + 1)]
                tmp.faces.new((b0, d0, c0))
                tmp.faces.new((c1, d1, b1))

    b.add_raw_bmesh_unity(tmp, mat="Accent_BladeWhite")
    tmp.free()

    return b.build_and_export(os.path.join(out_dir, "Algiers_Sailboat.fbx"))


def build_all_algiers(out_dir: str):
    return [
        build_algiers_facade_arcade_unit(out_dir),
        build_algiers_overhanging_balcony(out_dir),
        build_algiers_streetcar(out_dir),
        build_algiers_palm_tree(out_dir),
        build_algiers_bistro_set(out_dir),
        build_algiers_sailboat(out_dir),
    ]
