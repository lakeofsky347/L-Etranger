"""Algiers Walkable Street Hub high-precision faceted FBX builders (V4 — matching concept_street_hub_v2)."""

import math
import os
import bmesh
from mathutils import Vector
from scene_common import FacetedBuilder


def _add_diamond_octagon_iron_railing(b: FacetedBuilder, p0, p1, y_bot, y_top,
                                      mat="Mat_WroughtIron", bay_width=0.56):
    """Build an authentic French-Algiers interlocking diamond-and-octagon wrought-iron filigree balustrade
    matching the iconic foreground balcony of concept_street_hub_v2!
    """
    v0 = Vector((p0[0], 0.0, p0[1]))
    v1 = Vector((p1[0], 0.0, p1[1]))
    seg = v1 - v0
    length = seg.length
    if length < 0.15:
        return
    d = seg.normalized()
    n_bays = max(1, int(round(length / bay_width)))
    step = length / n_bays

    mid_pt = (v0 + v1) * 0.5
    yaw = math.degrees(math.atan2(d.x, d.z))

    # Heavy beveled top handrail + upper frieze bar + lower frieze bar + bottom shoe rail
    b.add_box((0.068, 0.056, length + 0.05), center=(mid_pt.x, y_top, mid_pt.z),
              rot_deg=(0.0, yaw, 0.0), mat=mat, bevel=0.010, segments=2)
    b.add_box((0.042, 0.028, length + 0.02), center=(mid_pt.x, y_top - 0.115, mid_pt.z),
              rot_deg=(0.0, yaw, 0.0), mat=mat, bevel=0.005)
    b.add_box((0.042, 0.028, length + 0.02), center=(mid_pt.x, y_bot + 0.105, mid_pt.z),
              rot_deg=(0.0, yaw, 0.0), mat=mat, bevel=0.005)
    b.add_box((0.048, 0.036, length + 0.02), center=(mid_pt.x, y_bot + 0.030, mid_pt.z),
              rot_deg=(0.0, yaw, 0.0), mat=mat, bevel=0.005)

    # Interlocking octagon-and-diamond lattice in each bay + top frieze mini-diamonds
    ry0 = y_bot + 0.11
    ry1 = y_top - 0.12
    rmy = (ry0 + ry1) * 0.5
    rh = (ry1 - ry0) * 0.5
    for i in range(n_bays + 1):
        pt = v0 + d * (i * step)
        rad = 0.022 if (i == 0 or i == n_bays or i % 3 == 0) else 0.013
        b.add_strut((pt.x, y_bot, pt.z), (pt.x, y_top, pt.z), radius=rad, sides=6, mat=mat)
        # Forged center collar ring on main stanchions
        if i == 0 or i == n_bays or i % 3 == 0:
            b.add_prism(8, 0.028, 0.028, 0.040, center=(pt.x, rmy, pt.z), mat=mat)

        if i < n_bays:
            p_a = v0 + d * (i * step)
            p_m = v0 + d * ((i + 0.5) * step)
            p_b = v0 + d * ((i + 1.0) * step)

            # Full X-diagonal iron bars
            b.add_strut((p_a.x, ry0, p_a.z), (p_b.x, ry1, p_b.z), radius=0.010, sides=6, mat=mat)
            b.add_strut((p_b.x, ry0, p_b.z), (p_a.x, ry1, p_a.z), radius=0.010, sides=6, mat=mat)

            # Sculpted central octagonal filigree loop (8 vertices around bay center!)
            oct_r_x = step * 0.34
            oct_r_y = rh * 0.72
            oct_pts = []
            for k in range(9):
                ang = math.radians(k * 45.0 + 22.5)
                off_d = math.cos(ang) * oct_r_x
                off_y = math.sin(ang) * oct_r_y
                pp = p_m + d * off_d
                oct_pts.append((pp.x, rmy + off_y, pp.z))
            b.add_tube_path(oct_pts, 0.0095, sides=6, mat=mat, cap_start=False, cap_end=False)

            # Central forged rosette node at X-crossing
            b.add_prism(6, 0.022, 0.018, 0.032, center=(p_m.x, rmy, p_m.z),
                        rot_deg=(0.0, yaw, 90.0), mat=mat)

            # Upper frieze ring accent between top rail and upper frieze bar
            f_y = y_top - 0.058
            p_q1 = v0 + d * ((i + 0.25) * step)
            p_q3 = v0 + d * ((i + 0.75) * step)
            b.add_strut((p_q1.x, y_top - 0.11, p_q1.z), (p_m.x, y_top - 0.01, p_m.z), radius=0.007, sides=5, mat=mat)
            b.add_strut((p_m.x, y_top - 0.01, p_m.z), (p_q3.x, y_top - 0.11, p_q3.z), radius=0.007, sides=5, mat=mat)


def _add_arched_french_window(b: FacetedBuilder, cx, sill_y, wall_z, win_w, rect_h,
                              shutter_mat="Mat_TurquoiseShutter", open_angle=32.0):
    """High-precision Mediterranean deeply recessed arched French window with true 5-spoke radial
    fanlight mullions, semicircular sash ring, stone corbel sill, and angled open louvered shutters
    with 14 visible louver slats & brass hinges.
    """
    arch_r = win_w * 0.5
    spring_y = sill_y + rect_h

    # 1. Sculpted Stone Arch Surround + Projecting Sill with Twin Mini Corbels
    b.add_arch_opening_surround(win_w, rect_h, arch_r, frame_w=0.145, depth=0.26,
                                center=(cx, sill_y, wall_z + 0.02), mat="Mat_CreamStone", segments=10)
    b.add_box((win_w + 0.44, 0.125, 0.30), center=(cx, sill_y - 0.05, wall_z + 0.06),
              mat="Mat_CreamStone", bevel=0.016)
    for sx in (-1.0, 1.0):
        b.add_extruded_poly_yz(
            [(sill_y - 0.11, wall_z), (sill_y - 0.11, wall_z + 0.18),
             (sill_y - 0.26, wall_z + 0.09), (sill_y - 0.28, wall_z)],
            cx + sx * (win_w * 0.44) - 0.055, cx + sx * (win_w * 0.44) + 0.055,
            mat="Mat_CreamStone", bevel=0.008
        )

    # 2. Recessed Deep Ocean Glass Backing
    b.add_box((win_w + 0.04, rect_h + arch_r * 0.96, 0.08),
              center=(cx, sill_y + (rect_h + arch_r * 0.96) * 0.5, wall_z - 0.18),
              mat="Mat_DeepOcean")

    # 3. True Radial Fanlight Arch Mullions + Double Casement Sash Grid
    mull_z = wall_z - 0.09
    # Center vertical astragal + side jamb sashes
    b.add_box((0.056, rect_h, 0.075), center=(cx, sill_y + rect_h * 0.5, mull_z), mat=shutter_mat, bevel=0.005)
    for sx in (-1.0, 1.0):
        b.add_box((0.046, rect_h, 0.075), center=(cx + sx * (win_w * 0.5 - 0.023), sill_y + rect_h * 0.5, mull_z),
                  mat=shutter_mat, bevel=0.004)
    # Transom springline bar + 2 lower horizontal muntin bars
    b.add_box((win_w, 0.068, 0.085), center=(cx, spring_y, mull_z), mat=shutter_mat, bevel=0.006)
    for frac in (0.34, 0.67):
        b.add_box((win_w, 0.036, 0.062), center=(cx, sill_y + rect_h * frac, mull_z), mat=shutter_mat, bevel=0.004)
    # Semicircular inner fanlight ring + outer arch sash ring + 5 radial fanlight spokes!
    for r_ring, thick in ((arch_r - 0.02, 0.022), (arch_r * 0.46, 0.015)):
        arc_pts = []
        for k in range(11):
            a = math.pi * k / 10.0
            arc_pts.append((cx + math.cos(a) * r_ring, spring_y + math.sin(a) * r_ring, mull_z))
        b.add_tube_path(arc_pts, thick, sides=6, mat=shutter_mat)
    for deg in (30.0, 60.0, 90.0, 120.0, 150.0):
        rad = math.radians(deg)
        b.add_strut((cx, spring_y, mull_z),
                    (cx + math.cos(rad) * (arch_r - 0.01), spring_y + math.sin(rad) * (arch_r - 0.01), mull_z),
                    radius=0.015, sides=6, mat=shutter_mat)

    # 4. Angled Open Louvered Wooden Shutters with 14 Crisp Slats + Brass Strap Hinges
    sh_w = win_w * 0.52
    sh_h = rect_h + 0.06
    for side in (-1, 1):
        hinge_x = cx + side * (win_w * 0.5 + 0.09)
        ang = -side * open_angle
        rad = math.radians(ang)
        lx = hinge_x + side * (sh_w * 0.5) * math.cos(rad)
        lz = wall_z + 0.14 + (sh_w * 0.5) * abs(math.sin(rad))
        ly = sill_y + sh_h * 0.5

        # Shutter perimeter stiles & rails (true frame slab)
        b.add_box((sh_w, sh_h, 0.044), center=(lx, ly, lz), rot_deg=(0.0, ang, 0.0),
                  mat=shutter_mat, bevel=0.006)
        # 14 crisp projecting angled louver slats
        n_slats = 14
        for s in range(n_slats):
            sy = sill_y + 0.14 + (sh_h - 0.28) * (s / (n_slats - 1))
            b.add_box((sh_w - 0.11, 0.022, 0.072), center=(lx, sy, lz),
                      rot_deg=(30.0, ang, 0.0), mat=shutter_mat, bevel=0.002)
        # 2 Brass barrel hinges at outer jamb
        for hy in (sill_y + 0.30, sill_y + sh_h - 0.30):
            b.add_prism(8, 0.016, 0.016, 0.10, center=(hinge_x, hy, wall_z + 0.14), mat="Mat_BrassGold")


def build_algiers_facade_arcade_unit(out_dir: str):
    """High-precision 2-story French-colonial Mediterranean townhouse block
    (width=9.2m, height=9.4m, depth=3.2m, bottom y=0, front face at +Z)
    with deeply recessed vaulted ground-floor colonnade arches & paneled doors,
    2nd-floor recessed arched French windows with radial fanlight mullions & angled open shutters,
    sculpted dentil roof cornice, and intricate diamond-lattice wrought-iron Juliet balconies!
    """
    b = FacetedBuilder("Algiers_FacadeArcadeUnit")

    W = 9.20
    H = 9.40
    D = 3.20
    hw = W * 0.5   # 4.60
    z_back = -D * 0.5   # -1.60
    z_front = D * 0.5   # +1.60

    # 1. Ground Floor Deeply Recessed Vaulted Colonnade (y = 0.0 -> 4.25m, arcade depth = 1.15m!)
    z_arc_back = z_front - 1.15
    b.add_box_bounds(-hw, hw, 0.0, 4.25, z_back, z_arc_back, mat="Mat_WarmPlaster")
    # Vaulted arcade ceiling soffit slab & cross arches inside walkway
    b.add_box_bounds(-hw, hw, 3.68, 4.25, z_arc_back, z_front, mat="Mat_WarmPlaster")

    bay_xs = (-3.06, 0.0, 3.06)
    pier_xs = (-4.60, -1.53, 1.53, 4.60)
    for i, px in enumerate(pier_xs):
        pw = 0.60 if i in (0, 3) else 0.78
        cx = px + (0.30 if i == 0 else (-0.30 if i == 3 else 0.0))
        # Main rusticated pier shaft
        b.add_box((pw, 4.25, 0.90), center=(cx, 2.125, z_front - 0.45), mat="Mat_WarmPlaster", bevel=0.022)
        # Rusticated stone band courses on front piers
        for ry in (0.72, 1.24, 1.76, 2.28):
            b.add_box((pw + 0.04, 0.06, 0.94), center=(cx, ry, z_front - 0.45), mat="Mat_CreamStone", bevel=0.008)
        # Stepped stone plinth base & molded impost capital
        b.add_box((pw + 0.16, 0.42, 1.02), center=(cx, 0.21, z_front - 0.44), mat="Mat_CreamStone", bevel=0.016)
        b.add_box((pw + 0.16, 0.20, 1.02), center=(cx, 2.60, z_front - 0.44), mat="Mat_CreamStone", bevel=0.016)
        # Interior vaulted transverse rib connecting pier to back wall
        b.add_box((0.28, 0.45, 0.40), center=(cx, 3.50, z_arc_back + 0.18), mat="Mat_CreamStone", bevel=0.010)

    for bx in bay_xs:
        # Deeply recessed vaulted colonnade arch surround with voussoirs & keystone
        b.add_arch_opening_surround(2.22, 2.55, 1.11, frame_w=0.22, depth=0.92,
                                    center=(bx, 0.0, z_front - 0.45), mat="Mat_CreamStone", segments=12)
        # Recessed double-leaf paneled wooden shop/apartment door + arched fanlight transom!
        b.add_box((1.62, 2.75, 0.14), center=(bx, 1.375, z_arc_back + 0.06), mat="Mat_MahoganyWood", bevel=0.014)
        for sx in (-0.36, 0.36):
            # Upper & lower raised door panels on each leaf
            b.add_box((0.58, 0.98, 0.05), center=(bx + sx, 1.98, z_arc_back + 0.14), mat="Mat_TerracottaDark", bevel=0.008)
            b.add_box((0.58, 0.86, 0.05), center=(bx + sx, 0.82, z_arc_back + 0.14), mat="Mat_TerracottaDark", bevel=0.008)
            # Brass door pull handle
            b.add_prism(6, 0.016, 0.016, 0.16, center=(bx + sx * 0.22, 1.18, z_arc_back + 0.19), mat="Mat_BrassGold")
        # Stone threshold step
        b.add_box((1.92, 0.14, 0.32), center=(bx, 0.07, z_arc_back + 0.14), mat="Mat_CreamStone", bevel=0.012)
        # Arched doorway surround inside colonnade
        b.add_arch_opening_surround(1.56, 2.42, 0.78, frame_w=0.14, depth=0.20,
                                    center=(bx, 0.0, z_arc_back + 0.08), mat="Mat_CreamStone", segments=8)

    # 2. Horizontal Stringcourse Belt Molding between 1st & 2nd floor
    b.add_box((W + 0.14, 0.28, 0.42), center=(0.0, 4.30, z_front + 0.07), mat="Mat_CreamStone", bevel=0.025)
    b.add_box((W + 0.06, 0.16, 0.26), center=(0.0, 4.50, z_front + 0.02), mat="Mat_WarmOchre", bevel=0.015)

    # 3. 2nd-Story Coral-Terracotta Facade with Real Recessed Window Alcoves (y = 4.25 -> 8.80m)
    b.add_box_bounds(-hw, hw, 4.25, 8.80, z_back, z_front - 0.26, mat="Mat_CoralTerracotta")
    # Proud facade piers framing the 3 deeply recessed arched French windows
    for x0, x1 in ((-hw, -3.72), (-2.40, -0.72), (0.72, 2.40), (3.72, hw)):
        b.add_box_bounds(x0, x1, 4.25, 8.80, z_front - 0.26, z_front, mat="Mat_CoralTerracotta")
    # Apron & spandrel wall bands below/above windows
    b.add_box_bounds(-3.72, -2.40, 4.25, 5.30, z_front - 0.26, z_front, mat="Mat_CoralTerracotta")
    b.add_box_bounds(-0.72,  0.72, 4.25, 4.92, z_front - 0.26, z_front, mat="Mat_CoralTerracotta")
    b.add_box_bounds( 2.40,  3.72, 4.25, 5.30, z_front - 0.26, z_front, mat="Mat_CoralTerracotta")
    b.add_box_bounds(-3.72, -2.40, 7.82, 8.80, z_front - 0.26, z_front, mat="Mat_CoralTerracotta")
    b.add_box_bounds(-0.72,  0.72, 7.86, 8.80, z_front - 0.26, z_front, mat="Mat_CoralTerracotta")
    b.add_box_bounds( 2.40,  3.72, 7.82, 8.80, z_front - 0.26, z_front, mat="Mat_CoralTerracotta")

    # 3 Recessed Arched French Windows with Radial Fanlight Mullions & Angled Open Shutters
    _add_arched_french_window(b, -3.06, 5.30, z_front, 1.30, 1.88, shutter_mat="Mat_TurquoiseShutter", open_angle=34.0)
    _add_arched_french_window(b,  0.00, 4.92, z_front, 1.40, 2.26, shutter_mat="Mat_CobaltShutter",    open_angle=26.0)
    _add_arched_french_window(b,  3.06, 5.30, z_front, 1.30, 1.88, shutter_mat="Mat_TurquoiseShutter", open_angle=34.0)

    # 4. Intricate Diamond-Lattice Wrought-Iron Juliet Balcony (Center) + Flanking Window Balconettes!
    jb_w = 2.24
    jb_d = 0.68
    jb_y = 4.84
    b.add_box((jb_w, 0.16, jb_d), center=(0.0, jb_y, z_front + jb_d * 0.5), mat="Mat_CreamStone", bevel=0.018)
    for cx_corb in (-0.82, 0.0, 0.82):
        b.add_extruded_poly_yz(
            [(jb_y - 0.06, z_front), (jb_y - 0.06, z_front + jb_d - 0.06),
             (jb_y - 0.24, z_front + jb_d * 0.58), (jb_y - 0.46, z_front + 0.12), (jb_y - 0.46, z_front)],
            cx_corb - 0.09, cx_corb + 0.09, mat="Mat_CreamStone", bevel=0.010
        )
    z_rail = z_front + jb_d - 0.05
    _add_diamond_octagon_iron_railing(b, (-jb_w * 0.5 + 0.05, z_rail), (jb_w * 0.5 - 0.05, z_rail), jb_y + 0.08, jb_y + 1.00, bay_width=0.52)
    _add_diamond_octagon_iron_railing(b, (-jb_w * 0.5 + 0.05, z_front), (-jb_w * 0.5 + 0.05, z_rail), jb_y + 0.08, jb_y + 1.00, bay_width=0.52)
    _add_diamond_octagon_iron_railing(b, ( jb_w * 0.5 - 0.05, z_front), ( jb_w * 0.5 - 0.05, z_rail), jb_y + 0.08, jb_y + 1.00, bay_width=0.52)

    # Sleek low wrought-iron balconette window guards on flanking windows
    for wx in (-3.06, 3.06):
        _add_diamond_octagon_iron_railing(b, (wx - 0.68, z_front + 0.14), (wx + 0.68, z_front + 0.14), 5.30, 5.92, bay_width=0.45)

    # 5. Sculpted Projecting Dentil Roof Cornice + Parapet Coping (y = 8.65 -> 9.40m)
    # Bed molding frieze
    b.add_box((W + 0.12, 0.16, 0.36), center=(0.0, 8.70, z_front + 0.06), mat="Mat_CreamStone", bevel=0.016)
    # 30 Individual Sculpted Dentil Blocks along cornice soffit!
    n_dentils = 30
    d_step = W / n_dentils
    for i in range(n_dentils):
        dx = -hw + (i + 0.5) * d_step
        b.add_box((d_step * 0.54, 0.14, 0.24), center=(dx, 8.84, z_front + 0.14), mat="Mat_CreamStone", bevel=0.008)
    # Deep projecting corona cornice slab
    b.add_box((W + 0.28, 0.22, 0.62), center=(0.0, 9.02, z_front + 0.18), mat="Mat_CreamStone", bevel=0.025)
    # Warm ochre roof parapet wall + stone coping cap
    b.add_box_bounds(-hw, hw, 8.80, 9.32, z_back, z_front + 0.04, mat="Mat_WarmOchre", bevel=0.014)
    b.add_box_bounds(-hw - 0.04, hw + 0.04, 9.30, H, z_back - 0.02, z_front + 0.08, mat="Mat_CreamStone", bevel=0.012)

    return b.build_and_export(os.path.join(out_dir, "Algiers_FacadeArcadeUnit.fbx"))


def build_algiers_overhanging_balcony(out_dir: str):
    """Iconic Meursault 2nd-floor balcony (width=7.0m, depth=2.1m, projecting +Z from z=0, slab top y=0.24m)
    matching concept_street_hub_v2 foreground — sculpted stone corbel brackets, beveled tiered slab,
    and intricate interlocking diamond-and-octagon wrought-iron filigree balustrade!
    """
    b = FacetedBuilder("Algiers_OverhangingBalcony")

    W = 7.0
    D = 2.1
    slab_h = 0.24

    # 1. Stepped Tiered Stone Balcony Slab (y = 0 -> 0.24, z = 0 -> 2.1)
    b.add_box_bounds(-W * 0.5, W * 0.5, 0.0, slab_h, 0.0, D, mat="Mat_CreamStone", bevel=0.024, segments=2)
    # Recessed tiled deck floor on top (Mat_WarmOchre)
    b.add_box_bounds(-W * 0.5 + 0.14, W * 0.5 - 0.14, slab_h - 0.02, slab_h + 0.015, 0.04, D - 0.14,
                     mat="Mat_WarmOchre", bevel=0.005)
    # Lower stepped saffron soffit frieze & stone drip molding
    b.add_box_bounds(-W * 0.5 - 0.06, W * 0.5 + 0.06, -0.09, 0.015, 0.0, D - 0.10,
                     mat="Mat_SaffronWall", bevel=0.014)

    # 2. 5 Deeply Sculpted Stepped S-Curve Stone Corbel Brackets (y = -0.64 -> 0.0)
    for cx in (-3.0, -1.5, 0.0, 1.5, 3.0):
        b.add_extruded_poly_yz(
            [(0.0, 0.0), (0.0, D - 0.14), (-0.14, D - 0.18), (-0.22, D - 0.34),
             (-0.30, D * 0.56), (-0.48, 0.54), (-0.64, 0.24), (-0.64, 0.0)],
            cx - 0.125, cx + 0.125, mat="Mat_CreamStone", bevel=0.014
        )
        # Side volute scroll molding ribs on each corbel
        for sx in (-0.132, 0.132):
            b.add_prism(8, 0.075, 0.075, 0.032, center=(cx + sx, -0.14, D - 0.32),
                        rot_deg=(0.0, 0.0, 90.0), mat="Mat_CreamStone")
            b.add_prism(8, 0.058, 0.058, 0.032, center=(cx + sx, -0.46, 0.36),
                        rot_deg=(0.0, 0.0, 90.0), mat="Mat_CreamStone")

    # 3. Intricate Interlocking Diamond-and-Octagon Wrought-Iron Filigree Balustrade
    y_bot = slab_h
    y_top = slab_h + 1.02
    x_l = -W * 0.5 + 0.08
    x_r =  W * 0.5 - 0.08
    z_f = D - 0.08

    _add_diamond_octagon_iron_railing(b, (x_l, z_f), (x_r, z_f), y_bot, y_top, bay_width=0.56)
    _add_diamond_octagon_iron_railing(b, (x_l, 0.05), (x_l, z_f), y_bot, y_top, bay_width=0.50)
    _add_diamond_octagon_iron_railing(b, (x_r, 0.05), (x_r, z_f), y_bot, y_top, bay_width=0.50)

    # Ornate turned wrought-iron corner newel finials
    for nx, nz in ((x_l, z_f), (x_r, z_f)):
        b.add_revolved(
            [(0.038, 0.0), (0.044, 0.028), (0.024, 0.064), (0.038, 0.098), (0.018, 0.132), (0.008, 0.155)],
            sides=10, center=(nx, y_top + 0.02, nz), mat="Mat_WroughtIron"
        )

    return b.build_and_export(os.path.join(out_dir, "Algiers_OverhangingBalcony.fbx"))


def build_algiers_streetcar(out_dir: str):
    """High-precision vintage 1940s Algiers tramcar (~4,500+ tris!)
    (width=2.1m, length=5.6m, height=3.1m, bottom y=0, facing -Z)
    with paneled crimson skirt & brass belt trim, upper gold clerestory cabin with arched transoms
    & visible interior wooden bench seats, 3-pane rounded front driver cab, twin recessed brass
    headlights, slatted iron cowcatcher, detailed dual rail-bogie wheels & leaf springs, roof
    clerestory vents, and articulated scissor pantograph!
    """
    b = FacetedBuilder("Algiers_Streetcar")

    W = 2.10
    L = 5.60
    hw = W * 0.5
    hl = L * 0.5

    # 1. Detailed Dual Rail-Bogie Undercarriage, Spoked Flanged Wheels & Leaf Springs (bottom at y=0!)
    wheel_r = 0.28
    b.add_box((1.54, 0.22, 3.72), center=(0.0, 0.37, 0.0), mat="Mat_WroughtIron", bevel=0.016)
    for sx in (-0.83, 0.83):
        # Heavy side bogie frame girder & leaf spring suspension packs
        b.add_box((0.12, 0.16, 2.95), center=(sx, 0.34, 0.0), mat="Mat_WroughtIron", bevel=0.012)
        for spz in (-0.65, 0.65):
            for layer in range(3):
                b.add_box((0.15, 0.026, 0.58 - layer * 0.12), center=(sx, 0.22 - layer * 0.028, spz),
                          mat="Mat_WroughtIron", bevel=0.004)
        for wz in (-1.36, 1.36):
            # Flanged iron wheel rim + inner flange + 8 radial wheel spokes + brass axle journal box!
            b.add_prism(14, wheel_r - 0.024, wheel_r - 0.024, 0.105, center=(sx, wheel_r, wz),
                        rot_deg=(0.0, 0.0, 90.0), mat="Mat_WroughtIron", bevel=0.008)
            b.add_prism(14, wheel_r, wheel_r, 0.028,
                        center=(sx - (0.058 if sx > 0 else -0.058), wheel_r, wz),
                        rot_deg=(0.0, 0.0, 90.0), mat="Mat_WroughtIron")
            # Axle journal box & brass hub cap
            b.add_box((0.16, 0.18, 0.18), center=(sx + (0.04 if sx > 0 else -0.04), wheel_r + 0.02, wz),
                      mat="Mat_WroughtIron", bevel=0.008)
            b.add_prism(8, 0.068, 0.062, 0.18, center=(sx, wheel_r, wz),
                        rot_deg=(0.0, 0.0, 90.0), mat="Mat_BrassGold")
            # Brake shoe pad against wheel tread
            b.add_box((0.08, 0.14, 0.06), center=(sx, wheel_r, wz + (0.29 if wz < 0 else -0.29)),
                      mat="Mat_WroughtIron", bevel=0.005)
    for wz in (-1.36, 1.36):
        b.add_strut((-0.83, wheel_r, wz), (0.83, wheel_r, wz), radius=0.055, sides=8, mat="Mat_WroughtIron")

    # Slatted Iron Cowcatchers, Buffers & Boarding Steps (front -Z & rear +Z)
    for sz in (-1.0, 1.0):
        z_end = sz * hl
        b.add_box((W - 0.14, 0.16, 0.22), center=(0.0, 0.48, z_end + sz * 0.04), mat="Mat_WroughtIron", bevel=0.015)
        for gx in (-0.76, -0.57, -0.38, -0.19, 0.0, 0.19, 0.38, 0.57, 0.76):
            b.add_strut((gx, 0.44, z_end - sz * 0.04), (gx * 0.88, 0.11, z_end + sz * 0.14),
                        radius=0.015, sides=6, mat="Mat_WroughtIron")
        b.add_box((1.58, 0.045, 0.062), center=(0.0, 0.13, z_end + sz * 0.12), mat="Mat_WroughtIron", bevel=0.006)
        # Twin round iron buffer discs
        for bx in (-0.56, 0.56):
            b.add_prism(8, 0.062, 0.072, 0.09, center=(bx, 0.48, z_end + sz * 0.16),
                        rot_deg=(90.0, 0.0, 0.0), mat="Mat_WroughtIron", bevel=0.005)
        # Slatted corner boarding steps + vertical brass grab rails
        for sx in (-1.0, 1.0):
            b.add_box((0.20, 0.042, 0.64), center=(sx * (hw - 0.03), 0.33, sz * (hl - 0.48)),
                      mat="Mat_WroughtIron", bevel=0.005)
            b.add_strut((sx * (hw + 0.04), 0.68, sz * (hl - 0.28)), (sx * (hw + 0.04), 1.92, sz * (hl - 0.28)),
                        radius=0.014, sides=6, mat="Mat_BrassGold")

    # 2. Lower Crimson Paneled Body Skirt with Brass Belt Strip (y = 0.50 -> 1.50m)
    def _tram_ring(y, rx, rz, chamfer=0.26):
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
        _tram_ring(0.50, hw - 0.06, hl - 0.08, 0.28),
        _tram_ring(0.62, hw,        hl,        0.28),
        _tram_ring(1.44, hw,        hl,        0.28),
        _tram_ring(1.50, hw + 0.02, hl + 0.02, 0.28),
    ], mat="Accent_TramRed")

    # Raised Brass Waist Belt Trim & Lower Skirting Trim
    for y0, y1 in ((0.60, 0.64), (1.45, 1.53)):
        b.add_loft([
            _tram_ring(y0, hw + 0.032, hl + 0.032, 0.28),
            _tram_ring(y1, hw + 0.032, hl + 0.032, 0.28),
        ], mat="Mat_BrassGold", cap_start=False, cap_end=False)

    # 5 Recessed Raised-Molding Side Crimson Panels per side
    for sx in (-1.0, 1.0):
        for i in range(5):
            pz = -1.76 + i * 0.88
            b.add_box((0.032, 0.60, 0.74), center=(sx * (hw + 0.006), 1.03, pz), mat="Mat_TerracottaDark", bevel=0.006)
            b.add_box((0.044, 0.48, 0.62), center=(sx * (hw + 0.010), 1.03, pz), mat="Accent_TramRed", bevel=0.008)
            b.add_box((0.048, 0.03, 0.64), center=(sx * (hw + 0.012), 1.32, pz), mat="Mat_BrassGold")

    # Twin Recessed Brass Headlights with Glowing Glass & Hooded Visors on Front (-Z) Apron!
    for hx in (-0.52, 0.52):
        b.add_revolved(
            [(0.115, 0.0), (0.132, 0.06), (0.136, 0.12), (0.112, 0.125)],
            sides=12, center=(hx, 0.96, -hl - 0.01), rot_deg=(-90.0, 0.0, 0.0), mat="Mat_BrassGold"
        )
        b.add_prism(12, 0.104, 0.100, 0.025, center=(hx, 0.96, -hl - 0.125), rot_deg=(90.0, 0.0, 0.0),
                    mat="Accent_BladeWhite")
    # Center front vintage Algiers route emblem shield
    b.add_prism(8, 0.14, 0.14, 0.035, center=(0.0, 1.06, -hl - 0.01), rot_deg=(90.0, 0.0, 0.0), mat="Mat_BrassGold")

    # 3. Upper Sunlit Gold Clerestory Cabin with VISIBLE INTERIOR WOODEN BENCH SEATS!
    # Interior floor deck + longitudinal mahogany slatted passenger benches visible through recessed cabin!
    b.add_box((W - 0.24, 0.06, L - 0.44), center=(0.0, 1.51, 0.0), mat="Mat_MahoganyWood")
    for sx in (-1.0, 1.0):
        # Longitudinal wooden passenger bench seat & backrest along each side wall
        b.add_box((0.36, 0.055, 3.65), center=(sx * (hw - 0.34), 1.72, 0.0), mat="Mat_AmberCoffin", bevel=0.006)
        b.add_box((0.06, 0.34, 3.65), center=(sx * (hw - 0.18), 1.90, 0.0), mat="Mat_MahoganyWood", bevel=0.005)
        # Interior vertical brass passenger grab poles
        for gz in (-1.20, 0.0, 1.20):
            b.add_strut((sx * 0.42, 1.52, gz), (sx * 0.42, 2.40, gz), radius=0.018, sides=6, mat="Mat_BrassGold")
    # Recessed dark center cabin core (set well inside at hw - 0.45 so side benches show clearly!)
    b.add_loft([
        _tram_ring(1.54, hw - 0.44, hl - 0.56, 0.18),
        _tram_ring(2.38, hw - 0.44, hl - 0.56, 0.18),
    ], mat="Mat_DeepOcean")

    # Upper gold cornice & window header frieze
    b.add_loft([
        _tram_ring(2.22, hw, hl, 0.28),
        _tram_ring(2.44, hw + 0.03, hl + 0.03, 0.28),
    ], mat="Accent_TramGold")

    # 5 Recessed Multi-Pane Arched-Transom Windows per side
    win_z_centers = [-1.76 + i * 0.88 for i in range(5)]
    pilaster_zs = [-2.20 + i * 0.88 for i in range(6)]
    for sx in (-1.0, 1.0):
        for pz in pilaster_zs:
            b.add_box((0.13, 0.78, 0.13), center=(sx * (hw - 0.03), 1.88, pz), mat="Accent_TramGold", bevel=0.009)
            b.add_box((0.15, 0.06, 0.15), center=(sx * (hw - 0.03), 2.18, pz), mat="Mat_BrassGold", bevel=0.005)
        for wz in win_z_centers:
            # Horizontal transom bar + brass sill + curved arched transom corner spandrels!
            b.add_box((0.065, 0.044, 0.76), center=(sx * (hw - 0.05), 2.04, wz), mat="Accent_TramGold", bevel=0.004)
            b.add_box((0.065, 0.040, 0.76), center=(sx * (hw - 0.06), 1.54, wz), mat="Mat_BrassGold", bevel=0.004)
            # Arched transom top molding curve
            for k in range(5):
                a0 = math.pi * k / 5.0
                a1 = math.pi * (k + 1) / 5.0
                z0_a = wz + math.cos(a0) * 0.36
                y0_a = 2.05 + math.sin(a0) * 0.14
                z1_a = wz + math.cos(a1) * 0.36
                y1_a = 2.05 + math.sin(a1) * 0.14
                b.add_strut((sx * (hw - 0.04), y0_a, z0_a), (sx * (hw - 0.04), y1_a, z1_a),
                            radius=0.018, sides=6, mat="Accent_TramGold")

    # Front (-Z) & Rear (+Z) 3-Pane Rounded Operator Cabs + Destination Box + Sun Visor
    for sz in (-1.0, 1.0):
        for mx in (-0.78, -0.28, 0.28, 0.78):
            b.add_box((0.10, 0.78, 0.12), center=(mx, 1.88, sz * (hl - 0.04)), mat="Accent_TramGold", bevel=0.008)
        for sx in (-1.0, 1.0):
            b.add_box((0.15, 0.78, 0.15), center=(sx * (hw - 0.13), 1.88, sz * (hl - 0.15)),
                      rot_deg=(0.0, 45.0, 0.0), mat="Accent_TramGold", bevel=0.009)
        # Operator control pedestal visible behind front glass
        b.add_prism(8, 0.14, 0.12, 0.56, center=(0.0, 1.78, sz * (hl - 0.34)), mat="Mat_BrassGold")
        # Illuminated Destination Box & Sun Visor Eyebrow
        b.add_box((0.84, 0.20, 0.08), center=(0.0, 2.38, sz * (hl + 0.02)), mat="Mat_WroughtIron", bevel=0.007)
        b.add_box((0.70, 0.12, 0.04), center=(0.0, 2.38, sz * (hl + 0.05)), mat="Accent_BladeWhite")
        b.add_box((1.58, 0.04, 0.22), center=(0.0, 2.26, sz * (hl + 0.09)),
                  rot_deg=(sz * 18.0, 0.0, 0.0), mat="Mat_TerracottaDark", bevel=0.006)

    # 4. Vaulted Curved Roof + Raised Clerestory Vent Monitor (y = 2.44 -> 2.77m)
    b.add_loft([
        _tram_ring(2.44, hw + 0.08, hl + 0.12, 0.28),
        _tram_ring(2.53, hw + 0.04, hl + 0.08, 0.28),
        _tram_ring(2.61, hw - 0.18, hl - 0.16, 0.24),
    ], mat="Accent_TramGold")
    b.add_loft([
        _tram_ring(2.58, 0.58, 2.10, 0.16),
        _tram_ring(2.71, 0.55, 2.04, 0.16),
        _tram_ring(2.77, 0.44, 1.92, 0.14),
    ], mat="Mat_TerracottaDark")
    for sx in (-0.56, 0.56):
        for vz in (-1.52, -0.76, 0.0, 0.76, 1.52):
            b.add_box((0.045, 0.085, 0.52), center=(sx, 2.65, vz), mat="Accent_WindowGlow", bevel=0.004)
            b.add_box((0.055, 0.018, 0.54), center=(sx, 2.70, vz), mat="Mat_BrassGold")

    # 5. Articulated Diamond Scissor Roof Pantograph with Porcelain Insulators (y = 2.76 -> 3.10m)
    py_base = 2.76
    py_mid = 2.94
    py_top = 3.09
    b.add_box((0.76, 0.045, 0.70), center=(0.0, py_base, 0.0), mat="Mat_WroughtIron", bevel=0.006)
    for sx in (-0.30, 0.30):
        for sz in (-0.28, 0.28):
            b.add_revolved([(0.032, 0.0), (0.022, 0.022), (0.030, 0.044)], sides=8,
                           center=(sx, py_base - 0.02, sz), mat="Accent_BladeWhite")
        b.add_strut((sx, py_base + 0.02, -0.26), (sx, py_mid, -0.54), radius=0.015, sides=6, mat="Mat_WroughtIron")
        b.add_strut((sx, py_base + 0.02,  0.26), (sx, py_mid,  0.54), radius=0.015, sides=6, mat="Mat_WroughtIron")
        b.add_strut((sx, py_mid, -0.54), (sx, py_top, -0.07), radius=0.013, sides=6, mat="Mat_WroughtIron")
        b.add_strut((sx, py_mid,  0.54), (sx, py_top,  0.07), radius=0.013, sides=6, mat="Mat_WroughtIron")
        # Spring tension cylinder at base
        b.add_strut((sx, py_base + 0.04, -0.22), (sx, py_base + 0.04, 0.22), radius=0.020, sides=6, mat="Mat_BrassGold")
    # Dual collector contact bows
    for dz in (-0.06, 0.06):
        b.add_strut((-0.70, py_top, dz), (0.70, py_top, dz), radius=0.016, sides=6, mat="Mat_WroughtIron")
        b.add_strut((-0.70, py_top, dz), (-0.84, py_top - 0.08, dz), radius=0.012, sides=6, mat="Mat_WroughtIron")
        b.add_strut(( 0.70, py_top, dz), ( 0.84, py_top - 0.08, dz), radius=0.012, sides=6, mat="Mat_WroughtIron")

    return b.build_and_export(os.path.join(out_dir, "Algiers_Streetcar.fbx"))


def _add_palm_frond(b: FacetedBuilder, origin, yaw_deg, pitch_deg, length, width, droop, mat="Mat_PalmEmerald"):
    """Sculpt a high-precision 8-segment V-folded emerald palm frond with crisp serrated leaflet teeth."""
    yaw = math.radians(yaw_deg)
    pitch = math.radians(pitch_deg)
    fwd = Vector((math.sin(yaw), 0.0, math.cos(yaw)))
    right = Vector((math.cos(yaw), 0.0, -math.sin(yaw)))
    up = Vector((0.0, 1.0, 0.0))

    n_segs = 8
    spine_pts = []
    for i in range(n_segs + 1):
        t = i / n_segs
        dist = length * t
        y_off = math.sin(pitch) * dist - droop * (t * t) * length
        horiz = math.cos(pitch) * dist
        spine_pts.append(Vector(origin) + fwd * horiz + up * y_off)

    # Central woody midrib
    b.add_tube_path(spine_pts, [0.036 * (1.0 - 0.76 * (i / n_segs)) for i in range(n_segs + 1)],
                    sides=5, mat=mat)

    tmp = bmesh.new()
    for i in range(n_segs):
        t0 = i / n_segs
        t1 = (i + 1) / n_segs
        tm = (t0 + t1) * 0.5
        p0, p1 = spine_pts[i], spine_pts[i + 1]
        pm = (p0 + p1) * 0.5

        env0 = math.sin(math.pi * min(1.0, t0 * 0.90 + 0.10))
        env1 = math.sin(math.pi * min(1.0, t1 * 0.90 + 0.10))
        envm = math.sin(math.pi * min(1.0, tm * 0.90 + 0.10))

        w0 = width * env0 * 0.72
        w1 = width * env1 * 0.72
        wm = width * envm * 1.24  # crisp serrated leaflet tooth!
        drop0 = w0 * 0.36
        drop1 = w1 * 0.36
        dropm = wm * 0.44

        for side in (-1.0, 1.0):
            a0 = p0 + up * 0.016
            a1 = p1 + up * 0.016
            outer_0 = p0 + right * (side * w0) - up * drop0 + fwd * 0.04
            outer_m = pm + right * (side * wm) - up * dropm + fwd * 0.11
            outer_1 = p1 + right * (side * w1) - up * drop1 + fwd * 0.04
            th = Vector((0.0, -0.022, 0.0))

            v_a0, v_a1 = tmp.verts.new(a0), tmp.verts.new(a1)
            v_o0, v_om, v_o1 = tmp.verts.new(outer_0), tmp.verts.new(outer_m), tmp.verts.new(outer_1)
            vb_a0, vb_a1 = tmp.verts.new(a0 + th), tmp.verts.new(a1 + th)
            vb_o0, vb_om, vb_o1 = tmp.verts.new(outer_0 + th * 0.35), tmp.verts.new(outer_m + th * 0.35), tmp.verts.new(outer_1 + th * 0.35)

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
    """High-precision Mediterranean date palm (height=6.8m, bottom y=0) with 20 sculpted overlapping
    diamond-scar bark trunk rings, lush fibrous crown with golden date clusters, and 18 gracefully
    arched multi-segment V-folded emerald fronds with crisp serrated leaflet teeth!
    """
    b = FacetedBuilder("Algiers_PalmTree")

    trunk_h = 5.65
    n_rings = 20

    # 1. Flared Root Collar + 20 Overlapping Diamond-Scar Bark Trunk Rings
    for i in range(n_rings):
        t0 = i / n_rings
        t1 = (i + 1) / n_rings
        y0 = t0 * trunk_h
        y1 = t1 * trunk_h
        x0 = math.sin(t0 * math.pi * 0.85) * 0.34
        z0 = math.sin(t0 * math.pi * 0.65) * 0.16
        x1 = math.sin(t1 * math.pi * 0.85) * 0.34
        z1 = math.sin(t1 * math.pi * 0.65) * 0.16

        r_base = 0.285 * (1.0 - 0.44 * t0) + (0.065 if i == 0 else 0.0)
        r_top  = 0.285 * (1.0 - 0.44 * t1) + 0.036  # crisp overlapping palm bark lip!

        r0, r1 = [], []
        sides = 9
        twist = i * (math.pi / sides)  # alternating half-step creates authentic diamond bark scars!
        for s in range(sides):
            a = twist + 2.0 * math.pi * s / sides
            scar_bump = 1.0 + (0.08 if s % 2 == 0 else -0.04)
            r0.append((x0 + math.cos(a) * r_base, y0, z0 + math.sin(a) * r_base))
            r1.append((x1 + math.cos(a) * r_top * scar_bump, y1, z1 + math.sin(a) * r_top * scar_bump))
        b.add_loft([r0, r1], mat="Mat_PalmTrunk", cap_start=(i == 0), cap_end=(i == n_rings - 1))

    # Lush Fibrous Crown Shaft + 4 Hanging Golden Date Clusters
    crown_x = math.sin(math.pi * 0.85) * 0.34
    crown_z = math.sin(math.pi * 0.65) * 0.16
    b.add_revolved(
        [(0.18, -0.14), (0.29, 0.04), (0.31, 0.18), (0.25, 0.30), (0.14, 0.40)],
        sides=10, center=(crown_x, trunk_h + 0.08, crown_z), mat="Mat_PalmTrunk"
    )
    for k in range(4):
        ang = math.radians(k * 90.0 + 35.0)
        dx, dz = math.cos(ang) * 0.30, math.sin(ang) * 0.30
        b.add_revolved(
            [(0.02, 0.0), (0.085, -0.10), (0.105, -0.22), (0.075, -0.34), (0.025, -0.42)],
            sides=7, center=(crown_x + dx, trunk_h + 0.04, crown_z + dz), mat="Mat_WarmOchre"
        )

    # 2. 18 Gracefully Arched Multi-Segment V-Folded Emerald Fronds (10 wide lower + 8 upper crown!)
    for i in range(10):
        yaw = i * 36.0 + (i % 2) * 6.0
        _add_palm_frond(
            b,
            origin=(crown_x, trunk_h + 0.08, crown_z),
            yaw_deg=yaw,
            pitch_deg=22.0 + (i % 3) * 5.0,
            length=2.48 + (i % 2) * 0.24,
            width=0.52,
            droop=0.72,
            mat="Mat_PalmEmerald",
        )
    for i in range(8):
        yaw = i * 45.0 + 18.0
        _add_palm_frond(
            b,
            origin=(crown_x, trunk_h + 0.24, crown_z),
            yaw_deg=yaw,
            pitch_deg=52.0 + (i % 2) * 7.0,
            length=1.96 + (i % 2) * 0.18,
            width=0.44,
            droop=0.45,
            mat="Mat_PalmEmerald",
        )

    return b.build_and_export(os.path.join(out_dir, "Algiers_PalmTree.fbx"))


def build_algiers_bistro_set(out_dir: str):
    """High-precision Café Céleste ornate scrolled tripod iron bistro table (height=0.76m) with
    marble-rim top, espresso cups & saucers + brass carafe, plus a Parisian Thonet bentwood café
    chair (seat=0.46m).
    """
    b = FacetedBuilder("Algiers_BistroSet")

    # 1. Round Bistro Table at (0, 0, 0), top y = 0.76m
    table_h = 0.76
    b.add_prism(16, 0.455, 0.465, 0.040, center=(0.0, table_h - 0.020, 0.0), mat="Mat_WarmOchre", bevel=0.008)
    # Recessed cream marble top inlay + proud brass rim band
    b.add_prism(16, 0.420, 0.420, 0.012, center=(0.0, table_h - 0.003, 0.0), mat="Mat_CreamStone")
    b.add_prism(16, 0.476, 0.476, 0.034, center=(0.0, table_h - 0.024, 0.0), mat="Mat_BrassGold")

    # Turned fluted wrought-iron central column
    b.add_revolved(
        [
            (0.088, 0.08), (0.068, 0.14), (0.042, 0.22), (0.058, 0.34),
            (0.036, 0.46), (0.046, 0.62), (0.118, 0.72),
        ],
        sides=10, center=(0.0, 0.0, 0.0), mat="Mat_WroughtIron"
    )
    # 3 Ornate Scrolled Tripod Wrought-Iron Legs + Decorative Under-Table Scroll Braces!
    for i in range(3):
        a = math.radians(i * 120.0 + 30.0)
        ca, sa = math.cos(a), math.sin(a)
        # Main S-curve leg
        pts = [
            (ca * 0.055, 0.24, sa * 0.055),
            (ca * 0.165, 0.21, sa * 0.165),
            (ca * 0.265, 0.12, sa * 0.265),
            (ca * 0.325, 0.020, sa * 0.325),
        ]
        b.add_tube_path(pts, [0.022, 0.020, 0.018, 0.016], sides=8, mat="Mat_WroughtIron")
        b.add_revolved([(0.030, 0.0), (0.026, 0.016), (0.018, 0.026)], sides=8,
                       center=(ca * 0.325, 0.0, sa * 0.325), mat="Mat_WroughtIron")
        # Inner scroll curl brace on leg
        sc_pts = [
            (ca * 0.052, 0.36, sa * 0.052),
            (ca * 0.145, 0.30, sa * 0.145),
            (ca * 0.185, 0.20, sa * 0.185),
        ]
        b.add_tube_path(sc_pts, 0.010, sides=6, mat="Mat_WroughtIron")
        # Upper under-table support spider arm
        b.add_strut((ca * 0.06, 0.68, sa * 0.06), (ca * 0.34, 0.72, sa * 0.34), radius=0.014, sides=6, mat="Mat_WroughtIron")

    # Two Espresso Cups + Profiled Saucers + Brass Carafe
    for cx, cz, cmat in ((-0.15, 0.11, "Accent_BladeWhite"), (0.18, -0.06, "Accent_Canary")):
        b.add_revolved([(0.036, 0.0), (0.068, 0.012), (0.072, 0.016), (0.058, 0.015)],
                       sides=12, center=(cx, table_h, cz), mat="Accent_BladeWhite")
        b.add_revolved([(0.028, 0.008), (0.040, 0.040), (0.044, 0.070), (0.036, 0.070), (0.026, 0.018)],
                       sides=12, center=(cx, table_h, cz), mat=cmat)
        b.add_prism(10, 0.035, 0.035, 0.004, center=(cx, table_h + 0.056, cz), mat="Mat_MahoganyWood")
        b.add_tube_path(
            [(cx + 0.036, table_h + 0.058, cz), (cx + 0.062, table_h + 0.052, cz),
             (cx + 0.060, table_h + 0.034, cz), (cx + 0.032, table_h + 0.022, cz)],
            0.0055, sides=6, mat=cmat
        )
    # Brass Coffee Carafe with spout & handle
    px, pz = -0.05, -0.14
    b.add_revolved(
        [(0.048, 0.0), (0.054, 0.022), (0.044, 0.122), (0.032, 0.165), (0.038, 0.184), (0.015, 0.208), (0.008, 0.220)],
        sides=10, center=(px, table_h, pz), mat="Mat_BrassGold"
    )
    b.add_tube_path([(px + 0.036, table_h + 0.09, pz), (px + 0.072, table_h + 0.165, pz)],
                    [0.012, 0.007], sides=6, mat="Mat_BrassGold")
    b.add_tube_path([(px - 0.034, table_h + 0.16, pz), (px - 0.068, table_h + 0.12, pz), (px - 0.044, table_h + 0.04, pz)],
                    0.006, sides=6, mat="Mat_WroughtIron")

    # 2. Parisian Thonet-Style Bentwood Café Chair beside table at x = +0.72, facing -X
    ch_x = 0.72
    seat_y = 0.46
    # Round beveled seat with recessed warm cane-ochre seat disc (top at y = 0.46m!)
    b.add_prism(14, 0.208, 0.214, 0.034, center=(ch_x, seat_y - 0.017, 0.0), mat="Mat_MahoganyWood", bevel=0.007)
    b.add_prism(14, 0.168, 0.168, 0.008, center=(ch_x, seat_y - 0.002, 0.0), mat="Mat_AmberCoffin")
    # 4 gracefully splayed bentwood legs + circular stretcher ring
    for i in range(4):
        a = math.radians(i * 90.0 + 45.0)
        ca, sa = math.cos(a), math.sin(a)
        b.add_tube_path(
            [
                (ch_x + ca * 0.208, 0.00, sa * 0.208),
                (ch_x + ca * 0.184, 0.18, sa * 0.184),
                (ch_x + ca * 0.172, 0.34, sa * 0.172),
                (ch_x + ca * 0.165, seat_y - 0.025, sa * 0.165),
            ],
            [0.012, 0.014, 0.015, 0.016], sides=8, mat="Mat_MahoganyWood"
        )
    ring_pts = [(ch_x + math.cos(2 * math.pi * i / 14) * 0.180, 0.19, math.sin(2 * math.pi * i / 14) * 0.180) for i in range(15)]
    b.add_tube_path(ring_pts, 0.010, sides=6, mat="Mat_MahoganyWood", cap_start=False, cap_end=False)

    # Classic Thonet double-loop arched bentwood backrest (+X side so chair faces -X toward table!)
    loop_pts = []
    for i in range(15):
        t = i / 14.0
        ang = math.pi * t
        lz = -math.cos(ang) * 0.190
        ly = seat_y + math.sin(ang) * 0.435
        lx = ch_x + 0.165 + math.sin(ang) * 0.082
        loop_pts.append((lx, ly, lz))
    b.add_tube_path(loop_pts, 0.0145, sides=8, mat="Mat_MahoganyWood")
    # Inner Thonet arch loop + curved side reinforcement braces
    inner_pts = []
    for i in range(13):
        t = i / 12.0
        ang = math.pi * t
        lz = -math.cos(ang) * 0.118
        ly = seat_y + 0.02 + math.sin(ang) * 0.315
        lx = ch_x + 0.165 + math.sin(ang) * 0.060
        inner_pts.append((lx, ly, lz))
    b.add_tube_path(inner_pts, 0.0105, sides=8, mat="Mat_MahoganyWood")
    for sz in (-1.0, 1.0):
        b.add_strut((ch_x + 0.08, seat_y - 0.015, sz * 0.175),
                    (ch_x + 0.19, seat_y + 0.18, sz * 0.178), radius=0.0085, sides=6, mat="Mat_MahoganyWood")

    return b.build_and_export(os.path.join(out_dir, "Algiers_BistroSet.fbx"))


def build_algiers_sailboat(out_dir: str):
    """Refined Mediterranean lateen-rigged sailboat (length=3.8m along Z, keel y=0)
    with clinker-planked multi-station hull, cream rubbing strake, wooden deck floorboards & thwarts,
    tapered mast, standing wire shrouds & stays, angled lateen yard & boom, and 6x6 billowed faceted sail.
    """
    b = FacetedBuilder("Algiers_Sailboat")

    # 1. Multi-Station Clinker-Stepped Faceted Hull (z = -1.85 stern -> +1.92 bow, y = 0 keel -> 0.72 bow)
    stations = [
        (-1.85, 0.06, 0.28, 0.38, 0.44, 0.18, 0.30, 0.46, 0.62),
        (-1.20, 0.08, 0.44, 0.56, 0.64, 0.06, 0.20, 0.38, 0.56),
        (-0.30, 0.08, 0.52, 0.66, 0.73, 0.00, 0.16, 0.34, 0.54),
        ( 0.55, 0.07, 0.46, 0.58, 0.65, 0.02, 0.18, 0.36, 0.57),
        ( 1.25, 0.05, 0.28, 0.36, 0.42, 0.08, 0.24, 0.44, 0.63),
        ( 1.92, 0.015, 0.02, 0.035, 0.05, 0.20, 0.36, 0.54, 0.74),
    ]
    hull_rings = []
    for z, wk, w1, w2, wg, yk, y1, y2, yg in stations:
        hull_rings.append([
            (-wk, yk, z), (wk, yk, z),
            (w1, y1, z), (w2, y2, z), (wg, yg, z),
            (wg * 0.86, yg - 0.06, z), (-wg * 0.86, yg - 0.06, z),
            (-wg, yg, z), (-w2, y2, z), (-w1, y1, z),
        ])
    b.add_loft(hull_rings, mat="Mat_CoralTerracotta", cap_start=True, cap_end=True)

    # Cream Gunwale Rubbing Strake running along both port & starboard rails
    for sx in (-1.0, 1.0):
        strake_pts = [(sx * st[4] * 1.01, st[8], st[0]) for st in stations]
        b.add_tube_path(strake_pts, 0.028, sides=6, mat="Mat_CreamStone")

    # Keel skeg, wooden cockpit floorboards, 3 deck thwarts, rudder & sculpted tiller
    b.add_box((0.08, 0.15, 2.80), center=(0.0, 0.075, -0.05), mat="Mat_MahoganyWood", bevel=0.010)
    for fx in (-0.28, -0.14, 0.0, 0.14, 0.28):
        b.add_box((0.11, 0.024, 2.15), center=(fx, 0.22, -0.18), mat="Mat_AmberCoffin", bevel=0.003)
    for bz, bw in ((-1.20, 0.94), (-0.18, 1.24), (0.76, 0.92)):
        b.add_box((bw, 0.048, 0.28), center=(0.0, 0.46, bz), mat="Mat_MahoganyWood", bevel=0.008)
    # Foredeck triangle platform at bow
    b.add_extruded_poly_xz([(-0.42, 1.12), (0.42, 1.12), (0.0, 1.88)], 0.56, 0.61, mat="Mat_AmberCoffin", bevel=0.006)
    # Rudder blade & curved tiller
    b.add_box((0.05, 0.52, 0.34), center=(0.0, 0.32, -1.98), mat="Mat_MahoganyWood", bevel=0.007)
    b.add_tube_path([(0.0, 0.58, -1.94), (0.0, 0.64, -1.62), (0.0, 0.68, -1.20)],
                    [0.024, 0.020, 0.015], sides=6, mat="Mat_MahoganyWood")

    # 2. Tapered Mast, Brass Hound Rings, Standing Shrouds & Lateen Spars
    b.add_prism(10, 0.056, 0.030, 3.22, center=(0.0, 0.36, 0.28), base_at_center=True, mat="Mat_MahoganyWood")
    b.add_prism(10, 0.048, 0.048, 0.08, center=(0.0, 2.38, 0.28), mat="Mat_BrassGold")
    b.add_revolved([(0.032, 0.0), (0.042, 0.03), (0.015, 0.07)], sides=8, center=(0.0, 3.58, 0.28), mat="Mat_BrassGold")
    # Standing wire shrouds (port, starboard, forestay, backstay)
    mast_top = (0.0, 3.42, 0.28)
    b.add_strut(mast_top, (-0.68, 0.55, -0.08), radius=0.008, sides=5, mat="Mat_WroughtIron")
    b.add_strut(mast_top, ( 0.68, 0.55, -0.08), radius=0.008, sides=5, mat="Mat_WroughtIron")
    b.add_strut(mast_top, ( 0.00, 0.72,  1.86), radius=0.008, sides=5, mat="Mat_WroughtIron")
    b.add_strut(mast_top, ( 0.00, 0.60, -1.80), radius=0.007, sides=5, mat="Mat_WroughtIron")

    # Angled Mediterranean lateen yard spar & lower boom
    yard_p0 = (0.02, 1.04, 1.78)
    yard_p1 = (0.05, 3.98, -1.48)
    b.add_strut(yard_p0, yard_p1, radius=0.032, sides=8, mat="Mat_MahoganyWood", r1=0.018)
    boom_p0 = (0.02, 0.92, 0.32)
    boom_p1 = (0.16, 1.08, -1.80)
    b.add_strut(boom_p0, boom_p1, radius=0.026, sides=8, mat="Mat_MahoganyWood", r1=0.018)

    # 3. 6x6 Billowed Faceted Triangular Lateen Sail (Accent_BladeWhite)
    tmp = bmesh.new()
    v_tack = Vector((0.04, 1.06, 1.72))
    v_peak = Vector((0.07, 3.92, -1.42))
    v_clew = Vector((0.18, 1.10, -1.74))
    N = 6
    grid = {}
    for i in range(N + 1):
        for j in range(N + 1 - i):
            u = i / N
            v = j / N
            w = 1.0 - u - v
            p = v_tack * w + v_peak * u + v_clew * v
            belly = 27.0 * u * v * w * 0.48
            p = p + Vector((belly, 0.0, 0.0))
            grid[(i, j)] = (tmp.verts.new(p), tmp.verts.new(p + Vector((-0.026, 0.0, 0.0))))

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


def build_algiers_street_lamp(out_dir: str):
    """NEW HERO ASSET: Ornate colonial wrought-iron Mediterranean street lamp (height=4.4m, bottom y=0)
    with stepped octagonal plinth, 12-flute tapered cast-iron column, decorative collar rings,
    scrolled S-bracket arm, and hexagonal brass lantern with glowing Accent_SunGold glass panes.
    """
    b = FacetedBuilder("Algiers_StreetLamp")

    # 1. Stepped Octagonal Cast-Iron Plinth Base (y = 0.0 -> 0.72m)
    b.add_revolved(
        [
            (0.24, 0.00), (0.24, 0.08), (0.20, 0.14), (0.18, 0.44),
            (0.19, 0.48), (0.14, 0.56), (0.125, 0.68), (0.105, 0.74),
        ],
        sides=8, center=(0.0, 0.0, 0.0), mat="Mat_WroughtIron"
    )
    # Recessed decorative plinth panels on 4 cardinal faces
    for k in range(4):
        yaw = k * 90.0
        rad = math.radians(yaw)
        b.add_box((0.10, 0.22, 0.024), center=(math.sin(rad) * 0.178, 0.29, math.cos(rad) * 0.178),
                  rot_deg=(0.0, yaw, 0.0), mat="Mat_BrassGold", bevel=0.004)

    # 2. 12-Flute Tapered Cast-Iron Column Shaft (y = 0.72 -> 3.48m) + Astragal Collar Rings
    b.add_fluted_column(0.088, 0.056, 2.76, flutes=12, flute_depth=0.006,
                        center=(0.0, 0.72, 0.0), mat="Mat_WroughtIron", base_at_center=True)
    for ry, rr in ((1.45, 0.092), (2.45, 0.078), (3.42, 0.082)):
        b.add_revolved([(rr * 0.84, -0.04), (rr, 0.0), (rr * 0.84, 0.04)],
                       sides=10, center=(0.0, ry, 0.0), mat="Mat_WroughtIron")
    # Decorative top post acanthus capital & brass finial spire
    b.add_revolved(
        [(0.058, 3.45), (0.095, 3.55), (0.112, 3.64), (0.078, 3.70), (0.042, 3.78), (0.012, 3.92)],
        sides=8, center=(0.0, 0.0, 0.0), mat="Mat_WroughtIron"
    )

    # 3. Graceful S-Scrolled Wrought-Iron Cantilevered Bracket Arm (extending +Z to z = +0.62m)
    arm_pts = [
        (0.0, 3.54, 0.06),
        (0.0, 3.74, 0.22),
        (0.0, 3.84, 0.44),
        (0.0, 3.78, 0.58),
        (0.0, 3.66, 0.62),
    ]
    b.add_tube_path(arm_pts, [0.022, 0.020, 0.018, 0.016, 0.015], sides=8, mat="Mat_WroughtIron")
    # Lower curved filigree scroll brace supporting arm
    brace_pts = [
        (0.0, 2.98, 0.06),
        (0.0, 3.16, 0.26),
        (0.0, 3.46, 0.36),
        (0.0, 3.78, 0.42),
    ]
    b.add_tube_path(brace_pts, 0.013, sides=6, mat="Mat_WroughtIron")
    # Inner forged volute C-scroll accent curl
    curl_pts = [
        (0.0, 3.30, 0.14),
        (0.0, 3.42, 0.24),
        (0.0, 3.56, 0.22),
        (0.0, 3.58, 0.12),
        (0.0, 3.48, 0.10),
    ]
    b.add_tube_path(curl_pts, 0.009, sides=6, mat="Mat_WroughtIron")

    # 4. Ornate Hexagonal Brass Lantern Crown (centered at z=+0.62, y=3.66..4.40m — top cleanly at 4.40m!)
    lz = 0.62
    # Lower lantern pedestal cradle & finial
    b.add_revolved(
        [(0.014, 3.52), (0.042, 3.58), (0.095, 3.65), (0.125, 3.72)],
        sides=6, center=(0.0, 0.0, lz), mat="Mat_BrassGold"
    )
    # Tapered glowing hexagonal glass lantern body (y = 3.72 -> 4.10)
    b.add_prism(6, 0.112, 0.162, 0.38, center=(0.0, 3.91, lz), mat="Accent_SunGold")
    # 6 sculpted brass corner mullions + lower/upper hexagonal framing collars
    for i in range(6):
        a = 2.0 * math.pi * i / 6.0
        ca, sa = math.cos(a), math.sin(a)
        b.add_strut((ca * 0.118, 3.71, lz + sa * 0.118),
                    (ca * 0.168, 4.11, lz + sa * 0.168),
                    radius=0.0095, sides=6, mat="Mat_BrassGold")
    # Tiered Pagoda Brass Hood + Vented Crown + Spire Finial reaching y = 4.40m!
    b.add_revolved(
        [(0.188, 4.09), (0.172, 4.14), (0.095, 4.24), (0.068, 4.28),
         (0.032, 4.33), (0.012, 4.40)],
        sides=6, center=(0.0, 0.0, lz), mat="Mat_BrassGold"
    )

    return b.build_and_export(os.path.join(out_dir, "Algiers_StreetLamp.fbx"))


def build_algiers_catenary_arch(out_dir: str):
    """NEW HERO ASSET: Overhead iron tramway wire span & fluted side stanchions matching
    concept_street_hub_v2!
    Exact bounds: span=14.0m along X ([-7.0..+7.0]), height=6.4m (y=0..6.4m), bottom y=0.
    """
    b = FacetedBuilder("Algiers_CatenaryArch")

    half_span = 7.0   # total width = 14.0m
    H = 6.40

    # 1. Twin Fluted Cast-Iron Roadside Tramway Stanchions at x = -7.0 and x = +7.0
    for sx in (-1.0, 1.0):
        px = sx * (half_span - 0.18)
        # Stepped octagonal cast-iron pedestal base (y = 0 -> 0.85)
        b.add_revolved(
            [(0.24, 0.0), (0.24, 0.10), (0.19, 0.18), (0.17, 0.60),
             (0.18, 0.66), (0.13, 0.78), (0.11, 0.88)],
            sides=8, center=(px, 0.0, 0.0), mat="Mat_WroughtIron"
        )
        # Fluted tapered cast-iron pole shaft (y = 0.85 -> 5.95)
        b.add_fluted_column(0.095, 0.062, 5.10, flutes=10, flute_depth=0.006,
                            center=(px, 0.85, 0.0), mat="Mat_WroughtIron", base_at_center=True)
        # Decorative intermediate astragal rings
        for ry, rr in ((2.4, 0.098), (4.2, 0.084), (5.25, 0.082), (5.92, 0.086)):
            b.add_revolved([(rr * 0.84, -0.04), (rr, 0.0), (rr * 0.84, 0.04)],
                           sides=10, center=(px, ry, 0.0), mat="Mat_WroughtIron")
        # Turned finial spire cap reaching y = 6.40m
        b.add_revolved(
            [(0.068, 5.95), (0.095, 6.06), (0.056, 6.18), (0.026, 6.30), (0.008, H)],
            sides=8, center=(px, 0.0, 0.0), mat="Mat_BrassGold"
        )

        # Ornate Cantilevered Scrolled Cross-Arm Bracket pointing inward toward street center!
        inward = -sx
        b.add_strut((px, 5.86, 0.0), (px + inward * 1.15, 5.86, 0.0), radius=0.024, sides=6, mat="Mat_WroughtIron")
        b.add_strut((px, 5.34, 0.0), (px + inward * 0.95, 5.34, 0.0), radius=0.020, sides=6, mat="Mat_WroughtIron")
        # Curved filigree arch brace underneath cross-arm
        brace_pts = [
            (px + inward * 0.06, 4.78, 0.0),
            (px + inward * 0.34, 5.04, 0.0),
            (px + inward * 0.68, 5.26, 0.0),
            (px + inward * 0.98, 5.84, 0.0),
        ]
        b.add_tube_path(brace_pts, 0.015, sides=6, mat="Mat_WroughtIron")
        # Decorative scroll ring inside bracket
        sc_cx = px + inward * 0.34
        sc_pts = [(sc_cx + math.cos(2 * math.pi * k / 8) * 0.14, 5.58 + math.sin(2 * math.pi * k / 8) * 0.14, 0.0) for k in range(9)]
        b.add_tube_path(sc_pts, 0.010, sides=6, mat="Mat_WroughtIron", cap_start=False, cap_end=False)

    # 2. Overhead Parabolic Catenary Wire Span + Lower Contact Suspension Span + Vertical Dropper Hangers!
    x_start = -(half_span - 0.18)
    x_end   =  (half_span - 0.18)
    n_seg = 16
    top_wire_pts = []
    bot_wire_pts = []
    for i in range(n_seg + 1):
        t = i / n_seg
        x = x_start + (x_end - x_start) * t
        # Parabolic catenary sag (deepest at street center x=0)
        sag = 4.0 * t * (1.0 - t)
        top_wire_pts.append((x, 5.86 - sag * 0.38, 0.0))
        bot_wire_pts.append((x, 5.34 - sag * 0.10, 0.0))

    b.add_tube_path(top_wire_pts, 0.016, sides=6, mat="Mat_WroughtIron")
    b.add_tube_path(bot_wire_pts, 0.014, sides=6, mat="Mat_WroughtIron")

    # Vertical Dropper Hanger Rods & Porcelain/Brass Insulator Bells across the street span
    for i in range(2, n_seg - 1, 2):
        pt_t = top_wire_pts[i]
        pt_b = bot_wire_pts[i]
        b.add_strut(pt_t, pt_b, radius=0.0085, sides=5, mat="Mat_WroughtIron")
        # Ceramic insulator bell near suspension junction
        b.add_revolved([(0.028, -0.03), (0.042, 0.0), (0.022, 0.04)], sides=8,
                       center=(pt_b[0], pt_b[1] + 0.04, 0.0), mat="Mat_BrassGold")

    # Twin Tramway Contact-Wire Suspension Frogs/Clamps above tram lanes (at x = -2.2 and x = +2.2)
    for tx in (-2.2, 2.2):
        b.add_box((0.18, 0.09, 0.34), center=(tx, 5.20, 0.0), mat="Mat_WroughtIron", bevel=0.008)
        b.add_revolved([(0.045, 0.0), (0.036, 0.04), (0.042, 0.08)], sides=8,
                       center=(tx, 5.24, 0.0), mat="Accent_BladeWhite")
        # Short longitudinal contact-wire stub indicating tram line direction (+Z/-Z)
        b.add_strut((tx, 5.16, -0.32), (tx, 5.16, 0.32), radius=0.012, sides=6, mat="Mat_WroughtIron")

    return b.build_and_export(os.path.join(out_dir, "Algiers_CatenaryArch.fbx"))


def build_all_algiers(out_dir: str):
    return [
        build_algiers_facade_arcade_unit(out_dir),
        build_algiers_overhanging_balcony(out_dir),
        build_algiers_streetcar(out_dir),
        build_algiers_palm_tree(out_dir),
        build_algiers_bistro_set(out_dir),
        build_algiers_sailboat(out_dir),
        build_algiers_street_lamp(out_dir),
        build_algiers_catenary_arch(out_dir),
    ]
