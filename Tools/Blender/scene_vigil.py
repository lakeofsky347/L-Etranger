"""Vigil Room high-precision faceted FBX builders (V4 — matching concept_vigil_room_v2)."""

import math
import os
import bmesh
from mathutils import Vector
from scene_common import FacetedBuilder


def _hex_coffin_ring(half_len, shoulder_x, half_w_center, half_w_end, y):
    """8-point mitered French coffin plan profile (length along X, width along Z)."""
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
    """High-precision multi-stepped mitered hexagonal French coffin (2.05m wide along X, bottom y=0)
    with deep beveled molding ledges, chamfered paneled walls, bottom plinth skirt, 6 sculpted brass
    wing-nut bolts & side carrying handles, resting on heavy mortised carpentry A-frame trestles.
    """
    b = FacetedBuilder("Vigil_CoffinAssembly")

    # 1. TWO Heavy Carpentry A-Frame Trestles (y = 0.0 -> 0.60m) with mortised tenon joints & bolsters
    trestle_h = 0.60
    beam_h = 0.088
    beam_top = trestle_h
    beam_bot = trestle_h - beam_h
    for tx in (-0.64, 0.64):
        # Wide chamfered top bolster beam + sculpted cradle pad
        b.add_box((0.16, beam_h, 0.84), center=(tx, (beam_top + beam_bot) * 0.5, 0.0),
                  mat="Mat_MahoganyWood", bevel=0.014, segments=2)
        b.add_box((0.185, 0.028, 0.74), center=(tx, beam_top - 0.010, 0.0),
                  mat="Mat_AmberCoffin", bevel=0.007)
        # Beveled bolster end caps
        for sz in (-0.42, 0.42):
            b.add_box((0.172, beam_h * 0.78, 0.024), center=(tx, (beam_top + beam_bot) * 0.5, sz),
                      mat="Mat_MahoganyWood", bevel=0.005)

        # Splayed beveled octagonal timber A-frame legs (resting dead flat at y=0)
        for sz in (-1.0, 1.0):
            p_top = (tx, beam_bot + 0.02, sz * 0.145)
            p_bot = (tx, 0.0, sz * 0.39)
            # 8-vertex chamfered timber leg loft so foot sits dead flat at y=0!
            def _chamfer_rect(cx, cy, cz, hx, hz, ch):
                return [
                    (cx - hx + ch, cy, cz - hz), (cx + hx - ch, cy, cz - hz),
                    (cx + hx, cy, cz - hz + ch), (cx + hx, cy, cz + hz - ch),
                    (cx + hx - ch, cy, cz + hz), (cx - hx + ch, cy, cz + hz),
                    (cx - hx, cy, cz + hz - ch), (cx - hx, cy, cz - hz + ch),
                ]
            b.add_loft([
                _chamfer_rect(p_bot[0], 0.0, p_bot[2], 0.056, 0.058, 0.012),
                _chamfer_rect(p_top[0], p_top[1], p_top[2], 0.050, 0.052, 0.010),
            ], mat="Mat_MahoganyWood")
            # Beveled foot shoe plinth
            b.add_box((0.135, 0.036, 0.140), center=(p_bot[0], 0.018, p_bot[2]),
                      mat="Mat_MahoganyWood", bevel=0.007)
            # Diagonal knee brace between leg and top bolster
            b.add_strut((tx, 0.38, sz * 0.24), (tx, beam_bot, sz * 0.34),
                        radius=0.022, sides=6, mat="Mat_MahoganyWood")

        # Mortised lower crossbar + upper collar tie + protruding oak tenons & brass peg pins
        b.add_box((0.088, 0.072, 0.66), center=(tx, 0.19, 0.0), mat="Mat_MahoganyWood", bevel=0.010)
        b.add_box((0.098, 0.056, 0.42), center=(tx, 0.44, 0.0), mat="Mat_MahoganyWood", bevel=0.009)
        for sz in (-0.345, 0.345):
            # Protruding mortise tenon block + wedge pin
            b.add_box((0.058, 0.052, 0.058), center=(tx, 0.19, sz), mat="Mat_AmberCoffin", bevel=0.005)
            b.add_box((0.125, 0.028, 0.024), center=(tx, 0.19, sz), mat="Mat_BrassGold", bevel=0.004)
        for sz in (-0.215, 0.215):
            b.add_box((0.118, 0.022, 0.022), center=(tx, 0.44, sz), mat="Mat_BrassGold", bevel=0.003)

    # 2. Multi-Stepped Mitered Hexagonal French Coffin (length = 2.05m along X, y = 0.60 -> 1.21m)
    hl = 1.025
    sh = 0.52
    rings = [
        _hex_coffin_ring(hl * 0.95, sh * 0.97, 0.335, 0.205, 0.600),  # bottom resting squarely on trestles
        _hex_coffin_ring(hl * 1.00, sh * 1.00, 0.375, 0.232, 0.625),  # flared base plinth lower
        _hex_coffin_ring(hl * 1.00, sh * 1.00, 0.375, 0.232, 0.652),  # flared base plinth upper
        _hex_coffin_ring(hl * 0.955, sh * 0.965, 0.340, 0.210, 0.672),  # plinth step-in molding
        _hex_coffin_ring(hl * 0.980, sh * 0.990, 0.382, 0.242, 0.975),  # tall flared casket walls
        _hex_coffin_ring(hl * 1.015, sh * 1.010, 0.408, 0.260, 0.995),  # lower lid cornice bead
        _hex_coffin_ring(hl * 1.030, sh * 1.020, 0.422, 0.270, 1.018),  # main overhanging lid ledge lower
        _hex_coffin_ring(hl * 1.030, sh * 1.020, 0.422, 0.270, 1.058),  # main overhanging lid ledge upper
        _hex_coffin_ring(hl * 0.985, sh * 0.990, 0.382, 0.244, 1.074),  # 1st stepped mitered lid bevel
        _hex_coffin_ring(hl * 0.955, sh * 0.965, 0.358, 0.226, 1.096),  # 1st lid shelf
        _hex_coffin_ring(hl * 0.875, sh * 0.905, 0.292, 0.176, 1.158),  # sloped mitered lid rise
        _hex_coffin_ring(hl * 0.840, sh * 0.875, 0.262, 0.155, 1.174),  # upper crown bevel step
        _hex_coffin_ring(hl * 0.770, sh * 0.815, 0.205, 0.112, 1.205),  # raised flat crown panel
    ]
    b.add_loft(rings, mat="Mat_AmberCoffin", cap_start=True, cap_end=True)

    # Dark Mahogany Recessed Molding Bands (plinth reveal, lid seam & top crown border)
    for y_lo, y_hi, sc_x, sc_z in (
        (0.652, 0.674, 0.978, 0.985),
        (0.972, 0.996, 1.002, 1.006),
        (1.062, 1.080, 0.972, 0.975),
    ):
        b.add_loft([
            _hex_coffin_ring(hl * sc_x, sh * sc_x, 0.378 * sc_z, 0.238 * sc_z, y_lo),
            _hex_coffin_ring(hl * sc_x, sh * sc_x, 0.382 * sc_z, 0.242 * sc_z, y_hi),
        ], mat="Mat_MahoganyWood", cap_start=False, cap_end=False)

    # Recessed Decorative Side Wall Framing Panels along Front & Back Center Faces
    for sz_sign in (-1.0, 1.0):
        z_face = sz_sign * 0.362
        b.add_box((0.92, 0.19, 0.022), center=(0.0, 0.82, z_face + sz_sign * 0.008),
                  rot_deg=(-sz_sign * 7.5, 0.0, 0.0), mat="Mat_MahoganyWood", bevel=0.006)
        b.add_box((0.82, 0.13, 0.026), center=(0.0, 0.82, z_face + sz_sign * 0.012),
                  rot_deg=(-sz_sign * 7.5, 0.0, 0.0), mat="Mat_AmberCoffin", bevel=0.006)

    # 3. 6 Detailed Sculpted Brass Wing-Nut Lid Bolts (3 front, 3 back) + 4 Ornate Side Carrying Handles
    screw_positions = [
        (-0.74, 0.315), (0.0, 0.392), (0.74, 0.315),
        (-0.74, -0.315), (0.0, -0.392), (0.74, -0.315),
    ]
    for sx, sz in screw_positions:
        # Octagonal brass escutcheon rosette plate
        b.add_revolved(
            [(0.036, 0.0), (0.034, 0.010), (0.024, 0.022), (0.018, 0.028)],
            sides=8, center=(sx, 1.058, sz), mat="Mat_BrassGold"
        )
        # Raised gleaming bolt stem + sculpted twin butterfly wing-nut ears!
        b.add_revolved(
            [(0.014, 0.0), (0.015, 0.022), (0.022, 0.036), (0.018, 0.056), (0.008, 0.064)],
            sides=8, center=(sx, 1.080, sz), mat="Accent_BladeWhite"
        )
        for wx in (-1.0, 1.0):
            b.add_box((0.022, 0.024, 0.009), center=(sx + wx * 0.022, 1.124, sz),
                      rot_deg=(0.0, 0.0, wx * 18.0), mat="Accent_BladeWhite", bevel=0.003)

    # 4 Ornate Side Carrying Handles (embossed brass backplate, twin pivot lugs, curved bail bar!)
    for sz_sign in (-1.0, 1.0):
        z_wall = sz_sign * 0.368
        for hx in (-0.34, 0.34):
            # Stepped embossed brass backplate
            b.add_box((0.23, 0.064, 0.018), center=(hx, 0.835, z_wall + sz_sign * 0.010),
                      mat="Mat_BrassGold", bevel=0.006)
            b.add_box((0.18, 0.044, 0.024), center=(hx, 0.835, z_wall + sz_sign * 0.014),
                      mat="Mat_BrassGold", bevel=0.005)
            # Twin bracket lugs + curved hanging bail handle
            for dx in (-0.075, 0.075):
                b.add_prism(8, 0.018, 0.015, 0.040, center=(hx + dx, 0.835, z_wall + sz_sign * 0.032),
                            rot_deg=(90.0, 0.0, 0.0), mat="Mat_BrassGold")
            bail_pts = [
                (hx - 0.078, 0.835, z_wall + sz_sign * 0.046),
                (hx - 0.088, 0.798, z_wall + sz_sign * 0.056),
                (hx,         0.790, z_wall + sz_sign * 0.060),
                (hx + 0.088, 0.798, z_wall + sz_sign * 0.056),
                (hx + 0.078, 0.835, z_wall + sz_sign * 0.046),
            ]
            b.add_tube_path(bail_pts, [0.009, 0.011, 0.014, 0.011, 0.009], sides=8, mat="Mat_BrassGold")

    return b.build_and_export(os.path.join(out_dir, "Vigil_CoffinAssembly.fbx"))


def build_vigil_geodesic_lamp(out_dir: str):
    """Intricate sculpted 20-panel geodesic lantern (pivot at ceiling y=0 hanging down ~1.12m)
    with raised mitered brass structural ribs, vertex node bosses, faceted luminous amber/gold
    glass panels, decorative brass finial, and fluted ceiling canopy.
    """
    b = FacetedBuilder("Vigil_GeodesicLamp")

    # 1. Fluted Tiered Ceiling Canopy Rosette at y=0
    b.add_revolved(
        [(0.125, 0.0), (0.120, -0.020), (0.092, -0.036), (0.068, -0.058), (0.036, -0.088)],
        sides=12, center=(0.0, 0.0, 0.0), mat="Mat_BrassGold"
    )
    b.add_fluted_column(0.016, 0.016, 0.56, flutes=8, flute_depth=0.0025,
                        center=(0.0, -0.62, 0.0), mat="Mat_BrassGold", base_at_center=True)
    # Turned mid-rod decorative collet + lantern crown collar
    b.add_revolved(
        [(0.020, 0.0), (0.034, -0.016), (0.038, -0.028), (0.026, -0.044)],
        sides=10, center=(0.0, -0.32, 0.0), mat="Mat_BrassGold"
    )
    b.add_revolved(
        [(0.028, 0.0), (0.054, -0.022), (0.082, -0.045), (0.090, -0.062)],
        sides=10, center=(0.0, -0.59, 0.0), mat="Mat_BrassGold"
    )

    # 2. 20-Panel Faceted Geodesic Lantern Shade (y = -0.64 -> -1.07, radius ~0.28m)
    r_top, y_top = 0.084, -0.645
    r_hi,  y_hi  = 0.282, -0.780
    r_lo,  y_lo  = 0.252, -0.955
    r_bot, y_bot = 0.148, -1.070

    n = 5
    ring_top = [(math.cos(2 * math.pi * i / n) * r_top, y_top, math.sin(2 * math.pi * i / n) * r_top) for i in range(n)]
    ring_hi  = [(math.cos(2 * math.pi * (i + 0.5) / n) * r_hi, y_hi, math.sin(2 * math.pi * (i + 0.5) / n) * r_hi) for i in range(n)]
    ring_lo  = [(math.cos(2 * math.pi * i / n) * r_lo, y_lo, math.sin(2 * math.pi * i / n) * r_lo) for i in range(n)]
    ring_bot = [(math.cos(2 * math.pi * (i + 0.5) / n) * r_bot, y_bot, math.sin(2 * math.pi * (i + 0.5) / n) * r_bot) for i in range(n)]

    tmp_gold = bmesh.new()
    tmp_glow = bmesh.new()
    edges_for_ribs = set()
    all_nodes = set(ring_top + ring_hi + ring_lo + ring_bot)

    def _add_panel_tri(bm_t, pa, pc, pd):
        va, vc, vd = bm_t.verts.new(Vector(pa)), bm_t.verts.new(Vector(pc)), bm_t.verts.new(Vector(pd))
        bm_t.faces.new((va, vc, vd))
        for p1, p2 in ((pa, pc), (pc, pd), (pd, pa)):
            k = (p1, p2) if p1 < p2 else (p2, p1)
            edges_for_ribs.add(k)

    # Upper crown & equatorial panels in Accent_SunGold; lower radiant aperture panels in Accent_WindowGlow!
    for i in range(n):
        ni = (i + 1) % n
        _add_panel_tri(tmp_gold, ring_top[i], ring_top[ni], ring_hi[i])
        _add_panel_tri(tmp_gold, ring_top[ni], ring_hi[ni], ring_hi[i])
        _add_panel_tri(tmp_gold, ring_hi[i], ring_lo[ni], ring_lo[i])
        _add_panel_tri(tmp_gold, ring_hi[i], ring_hi[ni], ring_lo[ni])
        _add_panel_tri(tmp_glow, ring_lo[i], ring_lo[ni], ring_bot[i])
        _add_panel_tri(tmp_glow, ring_lo[ni], ring_bot[ni], ring_bot[i])

    # Top & bottom pentagonal caps
    vt_cap = [tmp_gold.verts.new(Vector(p)) for p in ring_top]
    tmp_gold.faces.new(vt_cap)
    vb_cap = [tmp_glow.verts.new(Vector(p)) for p in ring_bot]
    tmp_glow.faces.new(list(reversed(vb_cap)))

    b.add_raw_bmesh_unity(tmp_gold, mat="Accent_SunGold")
    b.add_raw_bmesh_unity(tmp_glow, mat="Accent_WindowGlow")
    tmp_gold.free()
    tmp_glow.free()

    # 3. Raised Mitered Brass Wireframe Ribs + Faceted Vertex Node Bosses
    for p1, p2 in edges_for_ribs:
        b.add_strut(p1, p2, radius=0.0105, sides=6, mat="Mat_BrassGold")
    for nd in all_nodes:
        b.add_prism(6, 0.014, 0.014, 0.016, center=nd, mat="Mat_BrassGold")

    # 4. Inner Glowing Bulb Core + Sculpted Lower Brass Pendant Finial Drop
    b.add_revolved(
        [(0.014, 0.0), (0.048, -0.04), (0.054, -0.09), (0.022, -0.13)],
        sides=8, center=(0.0, -0.82, 0.0), mat="Accent_BladeWhite"
    )
    b.add_revolved(
        [(0.036, 0.0), (0.042, -0.016), (0.020, -0.038), (0.026, -0.056), (0.008, -0.088)],
        sides=8, center=(0.0, y_bot, 0.0), mat="Mat_BrassGold"
    )

    return b.build_and_export(os.path.join(out_dir, "Vigil_GeodesicLamp.fbx"))


def build_vigil_louvered_shutter_door(out_dir: str):
    """Deeply recessed double-leaf French colonial louvered shutter door (1.50m x 2.70m, bottom y=0, facing +Z)
    with molded perimeter mahogany casing, paneled lower dado rail, 28 crisp angled cobalt louver blades per leaf,
    tilt rods, 6 brass mortise barrel hinges, and Espagnolette latch handle.
    """
    b = FacetedBuilder("Vigil_LouveredShutterDoor")

    W = 1.50
    H = 2.70
    frame_w = 0.098
    frame_d = 0.18

    # 1. Stepped Molded Mahogany Perimeter Architrave Casing + Projecting Cornice Lintel + Threshold Sill
    for sx in (-1.0, 1.0):
        jx0 = -W * 0.5 if sx < 0 else W * 0.5 - frame_w
        jx1 = -W * 0.5 + frame_w if sx < 0 else W * 0.5
        b.add_box_bounds(jx0, jx1, 0.0, H, -frame_d * 0.5, frame_d * 0.5, mat="Mat_MahoganyWood", bevel=0.012)
        # Inner stepped casing bead
        bx = jx1 - 0.014 if sx < 0 else jx0 + 0.014
        b.add_box((0.028, H - frame_w, frame_d + 0.024), center=(bx, (H - frame_w) * 0.5, 0.008),
                  mat="Mat_MahoganyWood", bevel=0.005)
    # Multi-stepped cornice lintel & threshold sill
    b.add_box_bounds(-W * 0.5 - 0.02, W * 0.5 + 0.02, H - frame_w, H + 0.01, -frame_d * 0.5 - 0.01, frame_d * 0.5 + 0.02,
                     mat="Mat_MahoganyWood", bevel=0.012)
    b.add_box_bounds(-W * 0.5 - 0.06, W * 0.5 + 0.06, H + 0.005, H + 0.055, -frame_d * 0.5 - 0.01, frame_d * 0.5 + 0.05,
                     mat="Mat_MahoganyWood", bevel=0.014)
    b.add_box_bounds(-W * 0.5 - 0.02, W * 0.5 + 0.02, 0.0, 0.050, -frame_d * 0.5 - 0.01, frame_d * 0.5 + 0.03,
                     mat="Mat_MahoganyWood", bevel=0.008)

    # Deeply recessed backing reveal behind louvers
    b.add_box_bounds(-W * 0.5 + frame_w, W * 0.5 - frame_w, 0.05, H - frame_w, -frame_d * 0.5, -frame_d * 0.28,
                     mat="Mat_TerracottaDark")

    # 2. Double Shutter Leaves (Mat_CobaltShutter) with Paneled Lower Dado + 28 Angled Louver Blades Each!
    inner_w = W - 2.0 * frame_w
    leaf_w = inner_w * 0.5 - 0.008
    leaf_h = H - frame_w - 0.055
    leaf_y0 = 0.052
    leaf_y1 = leaf_y0 + leaf_h
    stile_w = 0.068
    rail_h = 0.085
    leaf_d = 0.058
    leaf_z = 0.018

    dado_top_y = leaf_y0 + 0.44
    mid_rail_y = leaf_y0 + leaf_h * 0.52

    for side in (-1, 1):
        cx = side * (leaf_w * 0.5 + 0.006)
        x0 = cx - leaf_w * 0.5
        x1 = cx + leaf_w * 0.5

        # Left & right vertical stiles
        b.add_box_bounds(x0, x0 + stile_w, leaf_y0, leaf_y1, leaf_z - leaf_d * 0.5, leaf_z + leaf_d * 0.5,
                         mat="Mat_CobaltShutter", bevel=0.007)
        b.add_box_bounds(x1 - stile_w, x1, leaf_y0, leaf_y1, leaf_z - leaf_d * 0.5, leaf_z + leaf_d * 0.5,
                         mat="Mat_CobaltShutter", bevel=0.007)
        # Bottom, dado top, middle lock rail, and top rails
        for ry0, ry1 in (
            (leaf_y0, leaf_y0 + rail_h),
            (dado_top_y - rail_h * 0.45, dado_top_y + rail_h * 0.45),
            (mid_rail_y - rail_h * 0.50, mid_rail_y + rail_h * 0.50),
            (leaf_y1 - rail_h, leaf_y1),
        ):
            b.add_box_bounds(x0 + stile_w - 0.005, x1 - stile_w + 0.005, ry0, ry1,
                             leaf_z - leaf_d * 0.5, leaf_z + leaf_d * 0.5, mat="Mat_CobaltShutter", bevel=0.006)

        # Paneled Lower Dado Inset Plaque (between bottom rail and dado top rail)
        dado_h = (dado_top_y - rail_h * 0.45) - (leaf_y0 + rail_h)
        dado_cy = (leaf_y0 + rail_h) + dado_h * 0.5
        b.add_box((leaf_w - 2.0 * stile_w + 0.008, dado_h + 0.008, 0.026),
                  center=(cx, dado_cy, leaf_z), mat="Mat_CobaltShutter", bevel=0.004)
        b.add_box((leaf_w - 2.0 * stile_w - 0.055, dado_h - 0.055, 0.048),
                  center=(cx, dado_cy, leaf_z), mat="Mat_CobaltShutter", bevel=0.010)

        # 28 Crisp Angled Louver Blades per leaf (12 lower-mid bay + 16 upper bay!) + center vertical tilt rod
        slat_w = leaf_w - 2.0 * stile_w + 0.012
        bay1_y0, bay1_y1 = dado_top_y + rail_h * 0.50, mid_rail_y - rail_h * 0.52
        bay2_y0, bay2_y1 = mid_rail_y + rail_h * 0.52, leaf_y1 - rail_h - 0.01

        for count, by0, by1 in ((12, bay1_y0, bay1_y1), (16, bay2_y0, bay2_y1)):
            step = (by1 - by0) / count
            for i in range(count):
                sy = by0 + (i + 0.5) * step
                b.add_box((slat_w, 0.014, 0.072), center=(cx, sy, leaf_z), rot_deg=(36.0, 0.0, 0.0),
                          mat="Mat_CobaltShutter", bevel=0.002)
            # Vertical louver tilt-control rod down center of each bay
            b.add_prism(6, 0.007, 0.007, by1 - by0 - 0.03, center=(cx, (by0 + by1) * 0.5, leaf_z + 0.032),
                        mat="Mat_CobaltShutter")

        # 3 Brass Mortise Barrel Hinges with finials on outer jamb edge of each leaf
        hinge_x = x0 if side == -1 else x1
        for hy in (0.38, 1.35, 2.34):
            b.add_prism(8, 0.015, 0.015, 0.12, center=(hinge_x, hy, leaf_z + 0.030), mat="Mat_BrassGold")
            for dy in (-0.068, 0.068):
                b.add_prism(8, 0.018, 0.008, 0.022, center=(hinge_x, hy + dy, leaf_z + 0.030), mat="Mat_BrassGold")
            b.add_box((0.050, 0.092, 0.012), center=(hinge_x - side * 0.024, hy, leaf_z + 0.026),
                      mat="Mat_BrassGold", bevel=0.002)

    # Center Vertical Astragal Molding + Brass Espagnolette Lock Plate & Sculpted Lever Handle
    b.add_box((0.028, leaf_h, 0.026), center=(0.0, (leaf_y0 + leaf_y1) * 0.5, leaf_z + 0.032),
              mat="Mat_CobaltShutter", bevel=0.005)
    b.add_box((0.042, 0.19, 0.018), center=(0.044, 1.18, leaf_z + 0.038), mat="Mat_BrassGold", bevel=0.005)
    b.add_tube_path(
        [(0.044, 1.18, leaf_z + 0.046), (0.044, 1.17, leaf_z + 0.088), (0.044, 1.07, leaf_z + 0.094)],
        [0.010, 0.011, 0.009], sides=8, mat="Mat_BrassGold"
    )

    return b.build_and_export(os.path.join(out_dir, "Vigil_LouveredShutterDoor.fbx"))


def build_vigil_wooden_chair(out_dir: str):
    """High-precision French colonial nursing-home wooden chair (seat y=0.46m, bottom y=0, facing +Z)
    with sculpted turned/chamfered legs, double stretchers, contoured beveled seat, curved arched
    crest rail, and 5 curved vertical backrest slats.
    """
    b = FacetedBuilder("Vigil_WoodenChair")

    seat_y = 0.46
    seat_thick = 0.038
    seat_w = 0.46
    seat_d = 0.45

    # 1. Contoured Beveled Seat Plank (top cleanly at y = 0.46m) + Molded Apron Rails
    b.add_box((seat_w, seat_thick, seat_d), center=(0.0, seat_y - seat_thick * 0.5, 0.0),
              mat="Mat_MahoganyWood", bevel=0.012, segments=2)
    # Subtle warm wood center saddle seat inset
    b.add_box((seat_w - 0.09, 0.012, seat_d - 0.09), center=(0.0, seat_y - 0.004, 0.005),
              mat="Mat_AmberCoffin", bevel=0.004)
    apron_y = seat_y - seat_thick - 0.025
    b.add_box((seat_w - 0.08, 0.052, 0.026), center=(0.0, apron_y,  0.176), mat="Mat_MahoganyWood", bevel=0.005)
    b.add_box((seat_w - 0.08, 0.052, 0.026), center=(0.0, apron_y, -0.176), mat="Mat_MahoganyWood", bevel=0.005)
    b.add_box((0.026, 0.052, seat_d - 0.08), center=(-0.182, apron_y, 0.0), mat="Mat_MahoganyWood", bevel=0.005)
    b.add_box((0.026, 0.052, seat_d - 0.08), center=( 0.182, apron_y, 0.0), mat="Mat_MahoganyWood", bevel=0.005)

    # 2. Turned Tapered Front Legs + Continuous Raked Rear Stiles (y = 0 -> 0.95m)
    front_leg_prof = [
        (0.015, 0.000), (0.017, 0.035), (0.014, 0.065), (0.019, 0.150),
        (0.022, 0.250), (0.018, 0.310), (0.023, 0.360), (0.023, seat_y - seat_thick),
    ]
    for sx in (-1.0, 1.0):
        b.add_revolved(front_leg_prof, sides=8, center=(sx * 0.188, 0.0, 0.185), mat="Mat_MahoganyWood")

        # Continuous chamfered rear leg sweeping up into gently raked backrest post
        rear_pts = [
            (sx * 0.192, 0.00, -0.208, 0.016),
            (sx * 0.185, 0.22, -0.195, 0.019),
            (sx * 0.182, 0.43, -0.186, 0.022),
            (sx * 0.186, 0.68, -0.222, 0.019),
            (sx * 0.194, 0.94, -0.258, 0.017),
        ]
        rings = []
        for rx, ry, rz, hw in rear_pts:
            c = hw * 0.28
            rings.append([
                (rx - hw + c, ry, rz - hw), (rx + hw - c, ry, rz - hw),
                (rx + hw, ry, rz - hw + c), (rx + hw, ry, rz + hw - c),
                (rx + hw - c, ry, rz + hw), (rx - hw + c, ry, rz + hw),
                (rx - hw, ry, rz + hw - c), (rx - hw, ry, rz - hw + c),
            ])
        b.add_loft(rings, mat="Mat_MahoganyWood")
        # Turned top post finials
        b.add_revolved([(0.017, 0.0), (0.021, 0.016), (0.013, 0.032), (0.006, 0.042)],
                       sides=8, center=(sx * 0.194, 0.94, -0.258), mat="Mat_MahoganyWood")

        # Double turned side stretchers
        b.add_strut((sx * 0.188, 0.14, 0.185), (sx * 0.188, 0.14, -0.200), radius=0.011, sides=8, mat="Mat_MahoganyWood")
        b.add_strut((sx * 0.188, 0.26, 0.185), (sx * 0.185, 0.26, -0.193), radius=0.010, sides=8, mat="Mat_MahoganyWood")

    # Front & rear cross stretchers
    b.add_strut((-0.188, 0.17, 0.185), (0.188, 0.17, 0.185), radius=0.012, sides=8, mat="Mat_MahoganyWood")
    b.add_strut((-0.188, 0.17, -0.200), (0.188, 0.17, -0.200), radius=0.011, sides=8, mat="Mat_MahoganyWood")

    # 3. Contoured Curved Crest Rail + Lower Curved Rail + 5 Sculpted Backrest Spindles
    crest_segs = 8
    for i in range(crest_segs):
        t0 = -1.0 + 2.0 * i / crest_segs
        t1 = -1.0 + 2.0 * (i + 1) / crest_segs
        x0, x1 = t0 * 0.194, t1 * 0.194
        z0 = -0.254 - (1.0 - t0 * t0) * 0.032
        z1 = -0.254 - (1.0 - t1 * t1) * 0.032
        y0_a = 0.905 + (1.0 - t0 * t0) * 0.028
        y1_a = 0.905 + (1.0 - t1 * t1) * 0.028
        b.add_loft([
            [(x0, y0_a - 0.034, z0 - 0.013), (x0, y0_a + 0.034, z0 - 0.013),
             (x0, y0_a + 0.034, z0 + 0.013), (x0, y0_a - 0.034, z0 + 0.013)],
            [(x1, y1_a - 0.034, z1 - 0.013), (x1, y1_a + 0.034, z1 - 0.013),
             (x1, y1_a + 0.034, z1 + 0.013), (x1, y1_a - 0.034, z1 + 0.013)],
        ], mat="Mat_MahoganyWood")
        # Lower curved rail
        lz0 = -0.204 - (1.0 - t0 * t0) * 0.020
        lz1 = -0.204 - (1.0 - t1 * t1) * 0.020
        b.add_loft([
            [(x0, 0.542, lz0 - 0.011), (x0, 0.578, lz0 - 0.011),
             (x0, 0.578, lz0 + 0.011), (x0, 0.542, lz0 + 0.011)],
            [(x1, 0.542, lz1 - 0.011), (x1, 0.578, lz1 - 0.011),
             (x1, 0.578, lz1 + 0.011), (x1, 0.542, lz1 + 0.011)],
        ], mat="Mat_MahoganyWood")

    # 5 Contoured Curved Vertical Backrest Slats
    for idx in range(5):
        t = -0.68 + idx * 0.34
        sx = t * 0.194
        z_curve = -(1.0 - t * t) * 0.024
        b.add_box((0.036 if idx == 2 else 0.026, 0.35, 0.014),
                  center=(sx, 0.742, -0.228 + z_curve), rot_deg=(-8.8, 0.0, 0.0),
                  mat="Mat_MahoganyWood", bevel=0.003)

    return b.build_and_export(os.path.join(out_dir, "Vigil_WoodenChair.fbx"))


def build_vigil_side_table_coffee(out_dir: str):
    """Refined wooden vigil side table (height=0.62m) with beveled molded top, carved apron,
    turned tapered legs, lower shelf, enameled canary coffee mug with delicate D-handle & saucer,
    and fluted French brass/tin coffee carafe with curved spout, hinged domed lid & scrolled handle.
    """
    b = FacetedBuilder("Vigil_SideTableCoffee")

    table_h = 0.62
    top_t = 0.036
    top_w = 0.48

    # 1. Stepped Molded Beveled Tabletop + Carved Apron + Turned Tapered Legs + Lower Shelf
    b.add_box((top_w, top_t * 0.65, top_w), center=(0.0, table_h - top_t * 0.325, 0.0),
              mat="Mat_MahoganyWood", bevel=0.010, segments=2)
    b.add_box((top_w - 0.04, top_t * 0.45, top_w - 0.04), center=(0.0, table_h - top_t * 0.80, 0.0),
              mat="Mat_AmberCoffin", bevel=0.006)
    # Recessed carved apron skirt with brass corner studs
    b.add_box((0.36, 0.060, 0.36), center=(0.0, table_h - top_t - 0.030, 0.0),
              mat="Mat_MahoganyWood", bevel=0.006)
    for sx in (-0.175, 0.175):
        for sz in (-0.175, 0.175):
            b.add_prism(6, 0.012, 0.010, 0.010, center=(sx, table_h - top_t - 0.030, sz), mat="Mat_BrassGold")

    # 4 Turned Tapered Wooden Legs
    leg_prof = [
        (0.015, 0.000), (0.018, 0.035), (0.014, 0.070), (0.019, 0.180),
        (0.022, 0.380), (0.018, 0.460), (0.024, 0.510), (0.024, table_h - top_t),
    ]
    for sx in (-1.0, 1.0):
        for sz in (-1.0, 1.0):
            b.add_revolved(leg_prof, sides=8, center=(sx * 0.175, 0.0, sz * 0.175), mat="Mat_MahoganyWood")
    # Lower beveled shelf with raised gallery lip
    b.add_box((0.36, 0.024, 0.36), center=(0.0, 0.18, 0.0), mat="Mat_MahoganyWood", bevel=0.006)
    b.add_box((0.32, 0.014, 0.32), center=(0.0, 0.195, 0.0), mat="Mat_AmberCoffin", bevel=0.004)

    # 2. Enameled Canary Coffee Mug + Profiled White Porcelain Saucer (at x=+0.088, z=+0.048)
    cx, cz = 0.088, 0.048
    b.add_revolved(
        [(0.042, 0.0), (0.056, 0.005), (0.084, 0.016), (0.088, 0.022), (0.076, 0.022), (0.046, 0.009)],
        sides=14, center=(cx, table_h, cz), mat="Accent_BladeWhite"
    )
    cup_y = table_h + 0.010
    b.add_revolved(
        [
            (0.036, 0.0), (0.044, 0.018), (0.050, 0.048), (0.054, 0.095),
            (0.057, 0.106), (0.050, 0.107), (0.046, 0.085), (0.036, 0.020),
        ],
        sides=14, center=(cx, cup_y, cz), mat="Accent_Canary"
    )
    # Dark enamel lip rim + dark coffee surface inside cup
    b.add_prism(14, 0.047, 0.047, 0.006, center=(cx, cup_y + 0.088, cz), mat="Mat_MahoganyWood")
    # Delicate sculpted D-handle
    handle_pts = [
        (cx + 0.050, cup_y + 0.088, cz),
        (cx + 0.078, cup_y + 0.085, cz),
        (cx + 0.088, cup_y + 0.062, cz),
        (cx + 0.082, cup_y + 0.036, cz),
        (cx + 0.066, cup_y + 0.024, cz),
        (cx + 0.044, cup_y + 0.024, cz),
    ]
    b.add_tube_path(handle_pts, [0.007, 0.0075, 0.0075, 0.007, 0.0065, 0.006], sides=8,
                    mat="Accent_Canary", scale_xy=(0.75, 1.25))

    # 3. Fluted French Brass/Tin Coffee Carafe (at x=-0.095, z=-0.055)
    px, pz = -0.095, -0.055
    # Stepped base ring + fluted tapered body + hinged domed lid with finial
    b.add_revolved([(0.072, 0.0), (0.074, 0.016), (0.066, 0.028)], sides=14, center=(px, table_h, pz), mat="Mat_BrassGold")
    b.add_fluted_column(0.066, 0.048, 0.165, flutes=12, flute_depth=0.0035,
                        center=(px, table_h + 0.024, pz), mat="Mat_BrassGold", base_at_center=True)
    # Neck collar + hinged domed lid + knob finial
    b.add_revolved(
        [(0.048, 0.185), (0.056, 0.205), (0.050, 0.218), (0.042, 0.242),
         (0.022, 0.262), (0.010, 0.274), (0.015, 0.285), (0.006, 0.296)],
        sides=12, center=(px, table_h, pz), mat="Mat_BrassGold"
    )
    # Lid hinge clasp at back
    b.add_box((0.018, 0.026, 0.016), center=(px - 0.052, table_h + 0.214, pz - 0.012),
              mat="Mat_WroughtIron", bevel=0.003)
    # Curved gooseneck pouring spout (+X/+Z)
    b.add_tube_path(
        [
            (px + 0.054, table_h + 0.092, pz + 0.015),
            (px + 0.088, table_h + 0.128, pz + 0.024),
            (px + 0.104, table_h + 0.176, pz + 0.030),
            (px + 0.118, table_h + 0.214, pz + 0.035),
        ],
        [0.018, 0.014, 0.011, 0.008], sides=8, mat="Mat_BrassGold"
    )
    # Ornate wrought-iron S-scroll handle (-X/-Z)
    b.add_tube_path(
        [
            (px - 0.050, table_h + 0.202, pz - 0.012),
            (px - 0.096, table_h + 0.205, pz - 0.024),
            (px - 0.112, table_h + 0.155, pz - 0.028),
            (px - 0.102, table_h + 0.092, pz - 0.026),
            (px - 0.064, table_h + 0.042, pz - 0.016),
        ],
        [0.009, 0.010, 0.0095, 0.009, 0.0085], sides=8, mat="Mat_WroughtIron"
    )

    return b.build_and_export(os.path.join(out_dir, "Vigil_SideTableCoffee.fbx"))


def build_vigil_vaulted_back_wall(out_dir: str):
    """NEW HERO ASSET: The iconic chamfered vaulted wall alcove & recessed paneling directly from
    concept_vigil_room_v2!
    Exact bounds: width=10.0m (x in [-5.0..+5.0]), height=4.4m (y in [0.0..4.4]),
    depth=0.65m (z in [-0.325..+0.325]), bottom y=0, front +Z.
    Features Mat_SaffronWall radiant faceted center alcove + Mat_CoralTerracotta framing ribs & dado!
    """
    b = FacetedBuilder("Vigil_VaultedBackWall")

    W = 10.0
    H = 4.40
    D = 0.65
    hw = W * 0.5   # 5.0
    hd = D * 0.5   # 0.325
    z_back = -hd
    z_alco = -hd + 0.16   # recessed alcove back wall (-0.165)
    z_mid  =  0.06        # main framing wall plane
    z_rib  =  hd          # proud projecting architectural framing ribs (+0.325)

    # 1. Full Structural Back Backing Slab (Mat_SaffronWall)
    b.add_box_bounds(-hw, hw, 0.0, H, z_back, z_alco, mat="Mat_SaffronWall")

    # 2. Radiant Faceted Sun-Glow Alcove Center Panels (directly matching concept_vigil_room_v2!)
    # Nested vertical faceted glow strips & octagonal luminous center facets behind the Nurse & Lamp
    b.add_box_bounds(-1.05, 1.05, 1.08, 4.18, z_alco, z_alco + 0.035, mat="Mat_SaffronWall", bevel=0.010)
    # Flanking angled glow facets (catching crisp cel-shaded planar bands like the concept painting!)
    for sx in (-1.0, 1.0):
        # Inner tall chevron facet panel
        pts_in = [
            (sx * 1.05, 1.08), (sx * 1.62, 1.08),
            (sx * 1.72, 3.35), (sx * 1.05, 4.18),
        ]
        b.add_extruded_poly_xy(pts_in, z_alco, z_alco + 0.065, mat="Mat_WarmOchre", bevel=0.012)
        # Outer splayed coral-terracotta alcove cheek panel
        pts_out = [
            (sx * 1.62, 1.08), (sx * 3.10, 1.08),
            (sx * 3.10, 3.15), (sx * 2.15, 4.18), (sx * 1.72, 3.35),
        ]
        b.add_extruded_poly_xy(pts_out, z_alco, z_alco + 0.105, mat="Mat_CoralTerracotta", bevel=0.015)

    # 3. Iconic Chamfered Vaulted Arch Framing Ribs & Corner Spandrels (Mat_CoralTerracotta)
    # Left & Right proud flanking wall piers (x in [-5.0..-3.10] and [+3.10..+5.0])
    for sx in (-1.0, 1.0):
        px0 = -hw if sx < 0 else 3.10
        px1 = -3.10 if sx < 0 else hw
        b.add_box_bounds(px0, px1, 0.0, H, z_alco, z_mid, mat="Mat_CoralTerracotta")
        # Recessed vertical saffron wall niche panel on each outer flank bay
        flank_cx = sx * 4.05
        b.add_molded_panel_frame(1.22, 2.55, frame_w=0.12, depth=0.10,
                                 center=(flank_cx, 2.52, z_mid),
                                 mat_frame="Mat_CoralTerracotta", mat_field="Mat_SaffronWall",
                                 mat_inner="Mat_WarmOchre", recess_field=True)

        # Chamfered upper vault corner spandrel (45-deg vaulted corner echoing concept_vigil_room_v2!)
        spandrel_pts = [
            (sx * 3.10, 3.10),
            (sx * 3.10, H),
            (sx * 1.95, H),
        ]
        b.add_extruded_poly_xy(spandrel_pts, z_alco, z_mid + 0.08, mat="Mat_CoralTerracotta", bevel=0.016)

        # Bold projecting chamfered framing ribs outlining the pentagonal vaulted alcove!
        # Vertical pier rib (y = 0 -> 3.15)
        b.add_box((0.24, 3.22, z_rib - z_alco), center=(sx * 3.12, 1.61, (z_alco + z_rib) * 0.5),
                  mat="Mat_CoralTerracotta", bevel=0.018)
        # Inner saffron reveal chamfer along vertical rib
        b.add_box((0.10, 3.16, 0.22), center=(sx * 2.98, 1.58, z_mid + 0.04),
                  mat="Mat_WarmOchre", bevel=0.010)
        # Diagonal vaulted roof-slope rib from (sx*3.12, 3.14) up to (sx*1.98, 4.28)
        b.add_strut((sx * 3.12, 3.14, z_rib - 0.11), (sx * 1.98, 4.26, z_rib - 0.11),
                    radius=0.115, sides=6, mat="Mat_CoralTerracotta")
        b.add_strut((sx * 2.98, 3.08, z_mid + 0.08), (sx * 1.92, 4.14, z_mid + 0.08),
                    radius=0.055, sides=6, mat="Mat_WarmOchre")

    # Top horizontal vault lintel beam spanning between diagonal ribs (x in [-2.05..+2.05], y = 4.16..4.40)
    b.add_box_bounds(-2.15, 2.15, 4.16, H, z_alco, z_rib - 0.02, mat="Mat_CoralTerracotta", bevel=0.018)
    b.add_box_bounds(-2.00, 2.00, 4.08, 4.18, z_alco, z_mid + 0.10, mat="Mat_WarmOchre", bevel=0.010)
    # Full-width top ceiling crown cornice along top edge
    b.add_box_bounds(-hw, hw, H - 0.14, H, z_mid - 0.04, z_rib, mat="Mat_CoralTerracotta", bevel=0.015)

    # 4. Continuous Beveled Lower Dado Wainscoting (y = 0 -> 1.12m) with Chair Rail & Mahogany Baseboard!
    b.add_box_bounds(-hw, hw, 0.0, 1.06, z_alco, z_mid + 0.04, mat="Mat_CoralTerracotta", bevel=0.012)
    # Recessed decorative dado wainscoting panels across center alcove (5 bays)
    for i in range(5):
        px = -2.28 + i * 1.14
        b.add_molded_panel_frame(0.94, 0.68, frame_w=0.075, depth=0.065,
                                 center=(px, 0.58, z_mid + 0.04),
                                 mat_frame="Mat_CoralTerracotta", mat_field="Mat_WarmOchre",
                                 mat_inner="Mat_TerracottaDark", recess_field=True)
    # Molded chair rail cap at y = 1.06..1.14
    b.add_box_bounds(-hw, hw, 1.05, 1.13, z_alco, z_mid + 0.11, mat="Mat_WarmOchre", bevel=0.014)
    # Dark mahogany baseboard plinth at bottom (y = 0 -> 0.16)
    b.add_box_bounds(-hw, hw, 0.0, 0.16, z_alco, z_mid + 0.10, mat="Mat_MahoganyWood", bevel=0.010)

    return b.build_and_export(os.path.join(out_dir, "Vigil_VaultedBackWall.fbx"))


def build_all_vigil(out_dir: str):
    return [
        build_vigil_coffin_assembly(out_dir),
        build_vigil_geodesic_lamp(out_dir),
        build_vigil_louvered_shutter_door(out_dir),
        build_vigil_wooden_chair(out_dir),
        build_vigil_side_table_coffee(out_dir),
        build_vigil_vaulted_back_wall(out_dir),
    ]
