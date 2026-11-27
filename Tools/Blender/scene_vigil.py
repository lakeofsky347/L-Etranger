"""Vigil Room medium-high precision faceted FBX builders (matching concept_vigil_room_v2)."""

import math
import os
import bmesh
from mathutils import Vector
from scene_common import FacetedBuilder


def _hex_coffin_ring(half_len, shoulder_x, half_w_center, half_w_end, y):
    """6-point French coffin plan profile (length along X, width along Z)."""
    return [
        (-half_len, y, -half_w_end),
        (-shoulder_x, y, -half_w_center),
        ( shoulder_x, y, -half_w_center),
        ( half_len, y, -half_w_end),
        ( half_len, y,  half_w_end),
        ( shoulder_x, y,  half_w_center),
        (-shoulder_x, y,  half_w_center),
        (-half_len, y,  half_w_end),
    ]


def build_vigil_coffin_assembly(out_dir: str):
    """Ornate stepped-lid French hexagonal coffin (2.05m wide along X, bottom at y=0)
    with beveled molding rails, 6 raised brass corner screws/handles, resting squarely
    on TWO sculpted solid carpentry A-frame trestles.
    """
    b = FacetedBuilder("Vigil_CoffinAssembly")

    # 1. TWO Sculpted Carpentry A-Frame Trestles (y = 0.0 -> 0.60m)
    trestle_h = 0.60
    beam_h = 0.085
    beam_top = trestle_h
    beam_bot = trestle_h - beam_h
    for tx in (-0.64, 0.64):
        # Top saddle beam with chamfered ends
        b.add_box((0.15, beam_h, 0.80), center=(tx, (beam_top + beam_bot) * 0.5, 0.0),
                  mat="Mat_MahoganyWood", bevel=0.012)
        # Beveled cradle bolster pads on top of trestle
        b.add_box((0.17, 0.025, 0.72), center=(tx, beam_top - 0.01, 0.0),
                  mat="Mat_MahoganyWood", bevel=0.006)

        # Splayed A-frame legs (front & back pairs, widening slightly along Z and X)
        for sz in (-1.0, 1.0):
            # Each trestle has 2 sturdy splayed legs (front-back A-frame)
            p_top = (tx, beam_bot + 0.02, sz * 0.14)
            p_bot = (tx, 0.0, sz * 0.38)
            # Construct solid chamfered rectangular leg via lofted 4-pt profile so foot sits dead flat at y=0!
            hw_x_top, hw_z_top = 0.052, 0.052
            hw_x_bot, hw_z_bot = 0.058, 0.058
            r_bot = [
                (p_bot[0] - hw_x_bot, 0.0, p_bot[2] - hw_z_bot),
                (p_bot[0] + hw_x_bot, 0.0, p_bot[2] - hw_z_bot),
                (p_bot[0] + hw_x_bot, 0.0, p_bot[2] + hw_z_bot),
                (p_bot[0] - hw_x_bot, 0.0, p_bot[2] + hw_z_bot),
            ]
            r_top = [
                (p_top[0] - hw_x_top, p_top[1], p_top[2] - hw_z_top),
                (p_top[0] + hw_x_top, p_top[1], p_top[2] - hw_z_top),
                (p_top[0] + hw_x_top, p_top[1], p_top[2] + hw_z_top),
                (p_top[0] - hw_x_top, p_top[1], p_top[2] + hw_z_top),
            ]
            b.add_loft([r_bot, r_top], mat="Mat_MahoganyWood")
            # Foot shoe pad
            b.add_box((0.13, 0.032, 0.13), center=(p_bot[0], 0.016, p_bot[2]),
                      mat="Mat_MahoganyWood", bevel=0.006)

        # Mortised lower crossbar + upper collar tie + diagonal brace
        b.add_box((0.085, 0.068, 0.64), center=(tx, 0.19, 0.0), mat="Mat_MahoganyWood", bevel=0.009)
        b.add_box((0.095, 0.055, 0.40), center=(tx, 0.44, 0.0), mat="Mat_MahoganyWood", bevel=0.008)
        # Side wooden pegs / mortise tenons protruding subtly
        for sz in (-0.33, 0.33):
            b.add_box((0.115, 0.032, 0.032), center=(tx, 0.19, sz), mat="Mat_BrassGold", bevel=0.004)

    # 2. Stepped-Lid French Hexagonal Coffin (total length = 2.05m along X, y = 0.60 -> 1.19m)
    hl = 1.025  # 2.05m total width along X
    sh = 0.52   # shoulder break along X
    # Layered profile from base plinth -> tapered casket walls -> cornice rail -> stepped lid -> top facet
    rings = [
        _hex_coffin_ring(hl * 0.96, sh * 0.98, 0.34, 0.21, 0.600),  # coffin bottom resting on trestles
        _hex_coffin_ring(hl * 1.00, sh * 1.00, 0.37, 0.23, 0.635),  # flared base plinth molding
        _hex_coffin_ring(hl * 0.96, sh * 0.97, 0.34, 0.21, 0.665),  # plinth step-in
        _hex_coffin_ring(hl * 0.98, sh * 0.99, 0.38, 0.24, 0.985),  # tall flared casket side walls
        _hex_coffin_ring(hl * 1.02, sh * 1.01, 0.415, 0.265, 1.015),  # projecting lid lip molding lower
        _hex_coffin_ring(hl * 1.02, sh * 1.01, 0.415, 0.265, 1.055),  # projecting lid lip molding upper
        _hex_coffin_ring(hl * 0.97, sh * 0.98, 0.37, 0.235, 1.075),  # stepped lid shoulder
        _hex_coffin_ring(hl * 0.87, sh * 0.90, 0.29, 0.175, 1.155),  # beveled sloped lid rise
        _hex_coffin_ring(hl * 0.78, sh * 0.82, 0.21, 0.115, 1.190),  # raised flat crown panel
    ]
    b.add_loft(rings, mat="Mat_AmberCoffin", cap_start=True, cap_end=True)

    # Dark mahogany recessed molding bands around lower plinth and upper lid seam
    seam_rings = [
        _hex_coffin_ring(hl * 0.985, sh * 0.995, 0.388, 0.246, 0.980),
        _hex_coffin_ring(hl * 0.992, sh * 1.000, 0.394, 0.250, 1.000),
    ]
    b.add_loft(seam_rings, mat="Mat_MahoganyWood", cap_start=False, cap_end=False)

    # 3. 6 Raised Brass Lid Screws/Finials (3 front, 3 back) + 4 Side Carrying Handles!
    screw_positions = [
        (-0.74, 0.31), (0.0, 0.385), (0.74, 0.31),
        (-0.74, -0.31), (0.0, -0.385), (0.74, -0.31),
    ]
    for sx, sz in screw_positions:
        # Brass escutcheon collar
        b.add_prism(8, 0.032, 0.024, 0.024, center=(sx, 1.055, sz), base_at_center=True, mat="Mat_BrassGold")
        # Raised gleaming bolt head / finial
        b.add_revolved(
            [(0.014, 0.0), (0.016, 0.022), (0.026, 0.036), (0.020, 0.054), (0.008, 0.062)],
            sides=8, center=(sx, 1.075, sz), mat="Accent_BladeWhite"
        )

    # 4 side carrying handles (2 on front wall, 2 on back wall)
    for sz_sign in (-1.0, 1.0):
        z_wall = sz_sign * 0.365
        for hx in (-0.34, 0.34):
            # Mounting backplate
            b.add_box((0.20, 0.055, 0.018), center=(hx, 0.84, z_wall + sz_sign * 0.008),
                      mat="Mat_BrassGold", bevel=0.005)
            # Handle bar & brackets
            for dx in (-0.07, 0.07):
                b.add_box((0.024, 0.024, 0.042), center=(hx + dx, 0.84, z_wall + sz_sign * 0.026),
                          mat="Mat_BrassGold", bevel=0.004)
            b.add_strut((hx - 0.085, 0.825, z_wall + sz_sign * 0.045),
                        (hx + 0.085, 0.825, z_wall + sz_sign * 0.045),
                        radius=0.013, sides=6, mat="Mat_BrassGold")

    return b.build_and_export(os.path.join(out_dir, "Vigil_CoffinAssembly.fbx"))


def build_vigil_geodesic_lamp(out_dir: str):
    """Faceted 20-panel geodesic lantern shade (Accent_SunGold glass + Mat_BrassGold wireframe ribs
    + ceiling rod & canopy, pivot at top ceiling mount y=0 extending down ~1.10m).
    """
    b = FacetedBuilder("Vigil_GeodesicLamp")

    # 1. Ceiling canopy rosette at y=0
    b.add_revolved(
        [(0.11, 0.0), (0.105, -0.025), (0.065, -0.055), (0.032, -0.085)],
        sides=10, center=(0.0, 0.0, 0.0), mat="Mat_BrassGold"
    )
    # 2. Vertical brass suspension rod (y = -0.07 -> -0.64)
    b.add_prism(8, 0.014, 0.014, 0.58, center=(0.0, -0.36, 0.0), mat="Mat_BrassGold")
    # Decorative mid-rod brass ring + crown collar
    b.add_revolved(
        [(0.024, 0.0), (0.032, -0.018), (0.024, -0.036)],
        sides=8, center=(0.0, -0.34, 0.0), mat="Mat_BrassGold"
    )
    b.add_revolved(
        [(0.030, 0.0), (0.068, -0.035), (0.075, -0.055)],
        sides=10, center=(0.0, -0.60, 0.0), mat="Mat_BrassGold"
    )

    # 3. 20-Panel Faceted Geodesic Lantern Shade (y = -0.65 -> -1.08, radius ~0.27m)
    # Build a crisp 5-fold geodesic dome (5 top triangles, 10 equatorial triangles, 5 lower-taper panels = 20 faces!)
    cy = -0.87
    r_eq_hi = 0.275
    r_eq_lo = 0.245
    r_top = 0.078
    r_bot = 0.145
    y_top = -0.65
    y_hi = -0.78
    y_lo = -0.96
    y_bot = -1.08

    n = 5
    ring_top = [(math.cos(2 * math.pi * i / n) * r_top, y_top, math.sin(2 * math.pi * i / n) * r_top) for i in range(n)]
    ring_hi = [(math.cos(2 * math.pi * (i + 0.5) / n) * r_eq_hi, y_hi, math.sin(2 * math.pi * (i + 0.5) / n) * r_eq_hi) for i in range(n)]
    ring_lo = [(math.cos(2 * math.pi * i / n) * r_eq_lo, y_lo, math.sin(2 * math.pi * i / n) * r_eq_lo) for i in range(n)]
    ring_bot = [(math.cos(2 * math.pi * (i + 0.5) / n) * r_bot, y_bot, math.sin(2 * math.pi * (i + 0.5) / n) * r_bot) for i in range(n)]

    # Construct glass lantern mesh directly in Unity coords
    tmp = bmesh.new()
    vt = [tmp.verts.new(Vector(p)) for p in ring_top]
    vh = [tmp.verts.new(Vector(p)) for p in ring_hi]
    vl = [tmp.verts.new(Vector(p)) for p in ring_lo]
    vb = [tmp.verts.new(Vector(p)) for p in ring_bot]

    edges_for_ribs = set()
    def _add_tri(a, c, d, pa, pc, pd):
        tmp.faces.new((a, c, d))
        for p1, p2 in ((pa, pc), (pc, pd), (pd, pa)):
            k = (p1, p2) if p1 < p2 else (p2, p1)
            edges_for_ribs.add(k)

    # Top cap + 5 upper crown quads split into triangles + 10 antiprism triangles + 5 lower facets
    tmp.faces.new(vt)
    for i in range(n):
        ni = (i + 1) % n
        # Upper crown (2 triangles per sector = 10, wait: 5 triangles + 5 antiprism upper + 5 antiprism lower + 5 bottom = 20 panels!)
        _add_tri(vt[i], vt[ni], vh[i], ring_top[i], ring_top[ni], ring_hi[i])
        _add_tri(vt[ni], vh[ni], vh[i], ring_top[ni], ring_hi[ni], ring_hi[i])
        # Equatorial belt (10 triangles)
        _add_tri(vh[i], vl[ni], vl[i], ring_hi[i], ring_lo[ni], ring_lo[i])
        _add_tri(vh[i], vh[ni], vl[ni], ring_hi[i], ring_hi[ni], ring_lo[ni])
        # Lower taper belt (5 quads -> 5 bottom skirt facets)
        _add_tri(vl[i], vl[ni], vb[i], ring_lo[i], ring_lo[ni], ring_bot[i])
        _add_tri(vl[ni], vb[ni], vb[i], ring_lo[ni], ring_bot[ni], ring_bot[i])
    tmp.faces.new(list(reversed(vb)))

    b.add_raw_bmesh_unity(tmp, mat="Accent_SunGold")
    tmp.free()

    # Crisp Mat_BrassGold wireframe ribs along EVERY geodesic edge!
    for p1, p2 in edges_for_ribs:
        b.add_strut(p1, p2, radius=0.0085, sides=6, mat="Mat_BrassGold")

    # Inner glowing bulb core visible subtly from below
    b.add_revolved(
        [(0.015, 0.0), (0.048, -0.04), (0.052, -0.09), (0.025, -0.13)],
        sides=8, center=(0.0, -0.84, 0.0), mat="Accent_BladeWhite"
    )

    return b.build_and_export(os.path.join(out_dir, "Vigil_GeodesicLamp.fbx"))


def build_vigil_louvered_shutter_door(out_dir: str):
    """Tall double-leaf French colonial louvered shutter door (1.5m wide x 2.7m tall, bottom y=0, facing +Z)
    with beveled wood casing frame, 24 angled louver slats per leaf (Mat_CobaltShutter), recessed dark frame,
    and brass hinges.
    """
    b = FacetedBuilder("Vigil_LouveredShutterDoor")

    W = 1.50
    H = 2.70
    frame_w = 0.095
    frame_d = 0.16

    # 1. Outer beveled mahogany casing frame (left jamb, right jamb, top lintel, threshold sill)
    b.add_box_bounds(-W * 0.5, -W * 0.5 + frame_w, 0.0, H, -frame_d * 0.5, frame_d * 0.5,
                     mat="Mat_MahoganyWood", bevel=0.012)
    b.add_box_bounds(W * 0.5 - frame_w, W * 0.5, 0.0, H, -frame_d * 0.5, frame_d * 0.5,
                     mat="Mat_MahoganyWood", bevel=0.012)
    b.add_box_bounds(-W * 0.5 - 0.03, W * 0.5 + 0.03, H - frame_w, H + 0.03, -frame_d * 0.5 - 0.015, frame_d * 0.5 + 0.025,
                     mat="Mat_MahoganyWood", bevel=0.014)
    b.add_box_bounds(-W * 0.5, W * 0.5, 0.0, 0.045, -frame_d * 0.5 - 0.01, frame_d * 0.5 + 0.02,
                     mat="Mat_MahoganyWood", bevel=0.008)

    # Recessed dark backing reveal behind louvers
    b.add_box_bounds(-W * 0.5 + frame_w, W * 0.5 - frame_w, 0.045, H - frame_w, -frame_d * 0.5, -frame_d * 0.25,
                     mat="Mat_TerracottaDark")

    # 2. Double Shutter Leaves (Mat_CobaltShutter) with 24 angled louver slats each!
    inner_w = W - 2.0 * frame_w
    leaf_w = inner_w * 0.5 - 0.008
    leaf_h = H - frame_w - 0.055
    leaf_y0 = 0.05
    leaf_y1 = leaf_y0 + leaf_h
    stile_w = 0.068
    rail_h = 0.09
    leaf_d = 0.055
    leaf_z = 0.02

    for side in (-1, 1):
        cx = side * (leaf_w * 0.5 + 0.006)
        x0 = cx - leaf_w * 0.5
        x1 = cx + leaf_w * 0.5

        # Left & right stiles
        b.add_box_bounds(x0, x0 + stile_w, leaf_y0, leaf_y1, leaf_z - leaf_d * 0.5, leaf_z + leaf_d * 0.5,
                         mat="Mat_CobaltShutter", bevel=0.007)
        b.add_box_bounds(x1 - stile_w, x1, leaf_y0, leaf_y1, leaf_z - leaf_d * 0.5, leaf_z + leaf_d * 0.5,
                         mat="Mat_CobaltShutter", bevel=0.007)
        # Bottom, middle (lock rail), and top rails
        mid_y = leaf_y0 + leaf_h * 0.44
        b.add_box_bounds(x0 + stile_w - 0.005, x1 - stile_w + 0.005, leaf_y0, leaf_y0 + rail_h * 1.35,
                         leaf_z - leaf_d * 0.5, leaf_z + leaf_d * 0.5, mat="Mat_CobaltShutter", bevel=0.006)
        b.add_box_bounds(x0 + stile_w - 0.005, x1 - stile_w + 0.005, mid_y - rail_h * 0.5, mid_y + rail_h * 0.5,
                         leaf_z - leaf_d * 0.5, leaf_z + leaf_d * 0.5, mat="Mat_CobaltShutter", bevel=0.006)
        b.add_box_bounds(x0 + stile_w - 0.005, x1 - stile_w + 0.005, leaf_y1 - rail_h, leaf_y1,
                         leaf_z - leaf_d * 0.5, leaf_z + leaf_d * 0.5, mat="Mat_CobaltShutter", bevel=0.006)

        # 24 Angled Louver Slats split across lower bay (10) & upper bay (14)
        slat_w = leaf_w - 2.0 * stile_w + 0.01
        lower_y0, lower_y1 = leaf_y0 + rail_h * 1.4, mid_y - rail_h * 0.55
        upper_y0, upper_y1 = mid_y + rail_h * 0.55, leaf_y1 - rail_h - 0.02

        for count, by0, by1 in ((10, lower_y0, lower_y1), (14, upper_y0, upper_y1)):
            step = (by1 - by0) / count
            for i in range(count):
                sy = by0 + (i + 0.5) * step
                b.add_box((slat_w, 0.015, 0.068), center=(cx, sy, leaf_z), rot_deg=(36.0, 0.0, 0.0),
                          mat="Mat_CobaltShutter", bevel=0.002)

        # 3 Brass barrel hinges on outer jamb edge of each leaf
        hinge_x = x0 if side == -1 else x1
        for hy in (0.35, 1.35, 2.35):
            b.add_prism(8, 0.014, 0.014, 0.11, center=(hinge_x, hy, leaf_z + 0.028), mat="Mat_BrassGold")
            b.add_box((0.045, 0.085, 0.012), center=(hinge_x - side * 0.022, hy, leaf_z + 0.024),
                      mat="Mat_BrassGold", bevel=0.002)

    # Center vertical astragal bead + brass Espagnolette latch handle
    b.add_box((0.026, leaf_h, 0.022), center=(0.0, (leaf_y0 + leaf_y1) * 0.5, leaf_z + 0.028),
              mat="Mat_CobaltShutter", bevel=0.004)
    b.add_box((0.036, 0.16, 0.018), center=(0.038, 1.18, leaf_z + 0.036), mat="Mat_BrassGold", bevel=0.004)
    b.add_strut((0.038, 1.18, leaf_z + 0.048), (0.038, 1.10, leaf_z + 0.082), radius=0.011, sides=6, mat="Mat_BrassGold")

    return b.build_and_export(os.path.join(out_dir, "Vigil_LouveredShutterDoor.fbx"))


def build_vigil_wooden_chair(out_dir: str):
    """Medium-high detail French bistro/nursing-home wooden chair (seat height = 0.46m, bottom y=0, facing +Z)
    with contoured slatted backrest, chamfered legs, side stretchers, and beveled seat plank.
    """
    b = FacetedBuilder("Vigil_WoodenChair")

    seat_y = 0.46
    seat_thick = 0.036
    seat_w = 0.45
    seat_d = 0.44

    # 1. Beveled contoured seat plank (top cleanly at y = 0.46m)
    b.add_box((seat_w, seat_thick, seat_d), center=(0.0, seat_y - seat_thick * 0.5, 0.0),
              mat="Mat_MahoganyWood", bevel=0.010, segments=2)

    # Under-seat apron rails
    apron_y = seat_y - seat_thick - 0.024
    b.add_box((seat_w - 0.08, 0.048, 0.024), center=(0.0, apron_y,  0.175), mat="Mat_MahoganyWood", bevel=0.004)
    b.add_box((seat_w - 0.08, 0.048, 0.024), center=(0.0, apron_y, -0.175), mat="Mat_MahoganyWood", bevel=0.004)
    b.add_box((0.024, 0.048, seat_d - 0.08), center=(-0.18, apron_y, 0.0), mat="Mat_MahoganyWood", bevel=0.004)
    b.add_box((0.024, 0.048, seat_d - 0.08), center=( 0.18, apron_y, 0.0), mat="Mat_MahoganyWood", bevel=0.004)

    # 2. Front chamfered tapered legs (y = 0 -> seat underside)
    for sx in (-1.0, 1.0):
        # Front leg slightly splayed forward
        b.add_loft([
            [(sx * 0.195 - 0.016, 0.0, 0.195 - 0.016),
             (sx * 0.195 + 0.016, 0.0, 0.195 - 0.016),
             (sx * 0.195 + 0.016, 0.0, 0.195 + 0.016),
             (sx * 0.195 - 0.016, 0.0, 0.195 + 0.016)],
            [(sx * 0.180 - 0.021, seat_y - seat_thick, 0.175 - 0.021),
             (sx * 0.180 + 0.021, seat_y - seat_thick, 0.175 - 0.021),
             (sx * 0.180 + 0.021, seat_y - seat_thick, 0.175 + 0.021),
             (sx * 0.180 - 0.021, seat_y - seat_thick, 0.175 + 0.021)],
        ], mat="Mat_MahoganyWood")

        # Rear leg continuous up into gently raked backrest stile (y = 0 -> 0.93m)
        rear_pts = [
            (sx * 0.190, 0.00, -0.205, 0.016),
            (sx * 0.182, 0.43, -0.185, 0.021),
            (sx * 0.186, 0.68, -0.220, 0.019),
            (sx * 0.192, 0.93, -0.255, 0.017),
        ]
        rings = []
        for rx, ry, rz, hw in rear_pts:
            rings.append([
                (rx - hw, ry, rz - hw),
                (rx + hw, ry, rz - hw),
                (rx + hw, ry, rz + hw),
                (rx - hw, ry, rz + hw),
            ])
        b.add_loft(rings, mat="Mat_MahoganyWood")

        # Side stretchers (double height on classic French bistro/institution chair)
        b.add_strut((sx * 0.188, 0.14, 0.188), (sx * 0.187, 0.14, -0.198), radius=0.011, sides=6, mat="Mat_MahoganyWood")
        b.add_strut((sx * 0.185, 0.26, 0.182), (sx * 0.185, 0.26, -0.192), radius=0.010, sides=6, mat="Mat_MahoganyWood")

    # Front & rear cross stretchers
    b.add_strut((-0.188, 0.16, 0.188), (0.188, 0.16, 0.188), radius=0.011, sides=6, mat="Mat_MahoganyWood")
    b.add_strut((-0.187, 0.16, -0.198), (0.187, 0.16, -0.198), radius=0.011, sides=6, mat="Mat_MahoganyWood")

    # 3. Contoured Crest Rail + Lower Back Rail + 3 Vertical Backrest Slats
    # Curved crest rail at top (y = 0.87..0.93)
    crest_segs = 5
    for i in range(crest_segs):
        t0 = -1.0 + 2.0 * i / crest_segs
        t1 = -1.0 + 2.0 * (i + 1) / crest_segs
        x0, x1 = t0 * 0.195, t1 * 0.195
        z0 = -0.250 - (1.0 - t0 * t0) * 0.025
        z1 = -0.250 - (1.0 - t1 * t1) * 0.025
        y0_arch = 0.905 + (1.0 - t0 * t0) * 0.022
        y1_arch = 0.905 + (1.0 - t1 * t1) * 0.022
        b.add_loft([
            [(x0, y0_arch - 0.032, z0 - 0.012), (x0, y0_arch + 0.032, z0 - 0.012),
             (x0, y0_arch + 0.032, z0 + 0.012), (x0, y0_arch - 0.032, z0 + 0.012)],
            [(x1, y1_arch - 0.032, z1 - 0.012), (x1, y1_arch + 0.032, z1 - 0.012),
             (x1, y1_arch + 0.032, z1 + 0.012), (x1, y1_arch - 0.032, z1 + 0.012)],
        ], mat="Mat_MahoganyWood")

    # Lower back horizontal rail
    b.add_box((0.36, 0.036, 0.020), center=(0.0, 0.56, -0.205), rot_deg=(-8.0, 0.0, 0.0),
              mat="Mat_MahoganyWood", bevel=0.004)

    # 3 contoured vertical backrest slats
    for sl_x, z_off in ((-0.095, -0.008), (0.0, -0.018), (0.095, -0.008)):
        b.add_box((0.048, 0.34, 0.014), center=(sl_x, 0.735, -0.228 + z_off), rot_deg=(-8.5, 0.0, 0.0),
                  mat="Mat_MahoganyWood", bevel=0.003)

    return b.build_and_export(os.path.join(out_dir, "Vigil_WoodenChair.fbx"))


def build_vigil_side_table_coffee(out_dir: str):
    """Small wooden vigil stool/table (height = 0.62m) with beveled top, chamfered legs,
    plus a sculpted enameled canary-yellow coffee cup (Accent_Canary) with curved handle & saucer
    + vintage tin coffee carafe!
    """
    b = FacetedBuilder("Vigil_SideTableCoffee")

    table_h = 0.62
    top_t = 0.036
    top_w = 0.48

    # 1. Beveled wooden tabletop (y = 0.584 -> 0.620)
    b.add_box((top_w, top_t, top_w), center=(0.0, table_h - top_t * 0.5, 0.0),
              mat="Mat_MahoganyWood", bevel=0.010)
    # Recessed apron skirt
    b.add_box((0.36, 0.055, 0.36), center=(0.0, table_h - top_t - 0.027, 0.0),
              mat="Mat_MahoganyWood", bevel=0.005)

    # 4 gently splayed chamfered legs + lower shelf at y = 0.18
    for sx in (-1.0, 1.0):
        for sz in (-1.0, 1.0):
            r_bot = [
                (sx * 0.19 - 0.016, 0.0, sz * 0.19 - 0.016),
                (sx * 0.19 + 0.016, 0.0, sz * 0.19 - 0.016),
                (sx * 0.19 + 0.016, 0.0, sz * 0.19 + 0.016),
                (sx * 0.19 - 0.016, 0.0, sz * 0.19 + 0.016),
            ]
            r_top = [
                (sx * 0.16 - 0.022, table_h - top_t, sz * 0.16 - 0.022),
                (sx * 0.16 + 0.022, table_h - top_t, sz * 0.16 - 0.022),
                (sx * 0.16 + 0.022, table_h - top_t, sz * 0.16 + 0.022),
                (sx * 0.16 - 0.022, table_h - top_t, sz * 0.16 + 0.022),
            ]
            b.add_loft([r_bot, r_top], mat="Mat_MahoganyWood")
    b.add_box((0.34, 0.024, 0.34), center=(0.0, 0.18, 0.0), mat="Mat_MahoganyWood", bevel=0.005)

    # 2. Enameled Canary-Yellow Coffee Cup + Saucer (at x = +0.08, z = +0.05, y = 0.62)
    cx, cz = 0.085, 0.045
    # Saucer
    b.add_revolved(
        [(0.045, 0.0), (0.082, 0.014), (0.086, 0.020), (0.074, 0.020), (0.042, 0.008)],
        sides=10, center=(cx, table_h, cz), mat="Accent_BladeWhite"
    )
    # Canary coffee cup body (hollowed outer + inner rim)
    cup_y = table_h + 0.010
    b.add_revolved(
        [
            (0.038, 0.0), (0.048, 0.032), (0.054, 0.095), (0.056, 0.105),
            (0.048, 0.105), (0.044, 0.072), (0.034, 0.018),
        ],
        sides=10, center=(cx, cup_y, cz), mat="Accent_Canary"
    )
    # Dark coffee liquid disc inside cup
    b.add_prism(10, 0.045, 0.045, 0.008, center=(cx, cup_y + 0.086, cz), mat="Mat_MahoganyWood")
    # Curved C-handle on cup (+X side)
    handle_pts = [
        (cx + 0.048, cup_y + 0.084, cz),
        (cx + 0.078, cup_y + 0.080, cz),
        (cx + 0.086, cup_y + 0.055, cz),
        (cx + 0.074, cup_y + 0.030, cz),
        (cx + 0.045, cup_y + 0.026, cz),
    ]
    b.add_tube_path(handle_pts, 0.0075, sides=6, mat="Accent_Canary")

    # 3. Vintage French Tin Coffee Carafe / Pot (at x = -0.09, z = -0.05, y = 0.62)
    px, pz = -0.095, -0.055
    b.add_revolved(
        [
            (0.068, 0.0), (0.072, 0.020), (0.062, 0.145), (0.048, 0.195),
            (0.054, 0.215), (0.046, 0.235), (0.018, 0.258), (0.008, 0.275),
        ],
        sides=10, center=(px, table_h, pz), mat="Mat_BrassGold"
    )
    # Carafe spout (+X/+Z direction)
    b.add_tube_path(
        [
            (px + 0.054, table_h + 0.10, pz + 0.015),
            (px + 0.095, table_h + 0.155, pz + 0.028),
            (px + 0.112, table_h + 0.205, pz + 0.035),
        ],
        [0.018, 0.013, 0.009], sides=6, mat="Mat_BrassGold"
    )
    # Carafe iron handle (-X/-Z side)
    b.add_tube_path(
        [
            (px - 0.050, table_h + 0.195, pz - 0.012),
            (px - 0.098, table_h + 0.185, pz - 0.025),
            (px - 0.105, table_h + 0.110, pz - 0.028),
            (px - 0.062, table_h + 0.045, pz - 0.015),
        ],
        0.009, sides=6, mat="Mat_WroughtIron"
    )

    return b.build_and_export(os.path.join(out_dir, "Vigil_SideTableCoffee.fbx"))


def build_all_vigil(out_dir: str):
    return [
        build_vigil_coffin_assembly(out_dir),
        build_vigil_geodesic_lamp(out_dir),
        build_vigil_louvered_shutter_door(out_dir),
        build_vigil_wooden_chair(out_dir),
        build_vigil_side_table_coffee(out_dir),
    ]
