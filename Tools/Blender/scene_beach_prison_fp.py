"""Beach, Prison Cell & First-Person Sculpted Hands/Props high-precision FBX builders (V4)."""

import math
import os
import random
import bmesh
from mathutils import Vector
from scene_common import FacetedBuilder


def _add_strata_rock_mass(b: FacetedBuilder, center, radii, seed, mat, skew_x=0.0,
                          flat_bottom_y=None, subdivisions=3, strata_freq=6.5, ledge_sharpness=0.18):
    """Sculpt a sharp angular multi-strata fractured Mediterranean cliff mass/boulder."""
    rng = random.Random(seed)
    tmp = bmesh.new()
    bmesh.ops.create_icosphere(tmp, subdivisions=subdivisions, radius=1.0)
    rx, ry, rz = radii
    cx, cy, cz = center

    for v in tmp.verts:
        p = v.co.copy()
        # Stepped horizontal geological bedding planes (sawtooth-like terraced strata)
        phase = p.y * strata_freq + math.sin(p.x * 1.9 + seed) * 0.45
        strata_step = math.sin(phase) * ledge_sharpness + math.sin(phase * 2.0) * (ledge_sharpness * 0.42)
        # Angular planar rock fracture cleavage
        cleavage = (
            math.sin(p.x * 3.4 + p.z * 2.8 + seed) * 0.13
            + math.cos(p.y * 4.1 - p.x * 3.3 + seed * 1.6) * 0.11
            + math.sin(p.z * 5.2 - p.y * 2.5 + seed * 0.7) * 0.06
            + (rng.random() - 0.5) * 0.08
        )
        scale_f = 1.0 + strata_step + cleavage
        x = cx + p.x * rx * scale_f + max(0.0, p.y) * skew_x
        y = cy + p.y * ry * (1.0 + cleavage * 0.65)
        z = cz + p.z * rz * scale_f
        if flat_bottom_y is not None and y < flat_bottom_y:
            y = flat_bottom_y
        v.co = Vector((x, y, z))

    b.add_raw_bmesh_unity(tmp, mat=mat)
    tmp.free()


def build_beach_coastal_cliff(out_dir: str):
    """Dramatic multi-strata fractured Mediterranean terracotta & ochre coastal headland
    (width=14m, height=10m, depth=10m, bottom y=0) with angular geological bedding planes,
    sculpted shaded grotto overhang above the freshwater spring, and clustered shoreline boulders.
    """
    b = FacetedBuilder("Beach_CoastalCliff")

    # 1. Main towering rear-right stratified cliff headland (reaches y ~ 10m)
    _add_strata_rock_mass(b, (1.9, 4.5, 0.9), (4.5, 5.3, 3.8), seed=101, mat="Mat_CoralTerracotta",
                          skew_x=-1.05, flat_bottom_y=0.0, subdivisions=3, strata_freq=7.2, ledge_sharpness=0.18)
    # Upper crowning terracotta crag spire
    _add_strata_rock_mass(b, (2.6, 7.6, 1.3), (2.6, 2.3, 2.4), seed=112, mat="Mat_WarmOchre",
                          skew_x=-0.5, subdivisions=2, strata_freq=5.5, ledge_sharpness=0.15)
    # Left-rear jagged ochre cliff flank
    _add_strata_rock_mass(b, (-3.5, 3.5, 1.5), (3.6, 4.2, 3.3), seed=202, mat="Mat_WarmOchre",
                          skew_x=0.55, flat_bottom_y=0.0, subdivisions=3, strata_freq=6.8, ledge_sharpness=0.17)
    # Right dramatic stepped sea-buttress
    _add_strata_rock_mass(b, (4.5, 2.8, -1.5), (2.7, 3.3, 2.9), seed=303, mat="Mat_CoralTerracotta",
                          skew_x=-0.45, flat_bottom_y=0.0, subdivisions=3, strata_freq=6.2, ledge_sharpness=0.16)

    # 2. Deep Shaded Freshwater Spring Grotto Arch & Dark Recess Interior
    _add_strata_rock_mass(b, (-0.3, 1.9, 2.3), (3.3, 2.5, 2.1), seed=404, mat="Mat_TerracottaDark",
                          flat_bottom_y=0.0, subdivisions=2, strata_freq=5.0, ledge_sharpness=0.14)
    # Dramatic sculpted cantilevered grotto overhang brow projecting toward -X / -Z
    _add_strata_rock_mass(b, (-1.5, 4.95, -1.35), (3.5, 1.55, 2.8), seed=505, mat="Mat_CoralTerracotta",
                          skew_x=-1.15, subdivisions=3, strata_freq=5.8, ledge_sharpness=0.16)
    _add_strata_rock_mass(b, (-2.9, 4.15, -2.15), (2.3, 1.05, 1.95), seed=606, mat="Mat_WarmOchre",
                          skew_x=-0.65, subdivisions=2, strata_freq=5.2, ledge_sharpness=0.14)
    # Dark underside shadow lip under overhang
    _add_strata_rock_mass(b, (-1.4, 3.75, -0.9), (2.4, 0.75, 1.85), seed=619, mat="Mat_TerracottaDark",
                          skew_x=-0.4, subdivisions=2, strata_freq=4.5, ledge_sharpness=0.12)

    # 3. Sharp Angular Terraced Ledge Slabs & Clustered Shoreline Boulders (y=0)
    boulders = [
        ((-5.2, 0.95, -2.4), (1.75, 1.15, 1.55), 707, "Mat_CoralTerracotta"),
        ((-4.1, 0.55, -0.4), (1.25, 0.78, 1.10), 718, "Mat_TerracottaDark"),
        ((-5.9, 0.45, -1.1), (0.95, 0.62, 0.90), 729, "Mat_WarmOchre"),
        (( 3.2, 1.05, -3.4), (1.95, 1.25, 1.55), 808, "Mat_WarmOchre"),
        (( 4.8, 0.60, -3.9), (1.20, 0.75, 1.15), 819, "Mat_CoralTerracotta"),
        (( 1.6, 0.48, -3.8), (0.92, 0.58, 0.85), 831, "Mat_TerracottaDark"),
        ((-2.6, 0.42, -3.5), (0.88, 0.52, 0.78), 909, "Mat_CoralTerracotta"),
    ]
    for pos, rads, sd, mat in boulders:
        _add_strata_rock_mass(b, pos, rads, seed=sd, mat=mat, flat_bottom_y=0.0,
                              subdivisions=2, strata_freq=4.2, ledge_sharpness=0.12)

    return b.build_and_export(os.path.join(out_dir, "Beach_CoastalCliff.fbx"))


def build_beach_ocean_waves(out_dir: str):
    """Dynamic multi-layered curling faceted Mediterranean wave bank (24m along X x 36m along Z)
    with rolling turquoise/deep-ocean troughs, overhanging breaking wave curls, jagged white foam
    crest ridges, and delicate shoreline foam lace (guaranteed upward +Y normals).
    """
    b = FacetedBuilder("Beach_OceanWaves")

    W = 24.0   # X: -12 (deep sea) -> +12 (shoreline)
    L = 36.0   # Z: -18 -> +18
    nx = 28
    nz = 32

    grid_pts = []
    for ix in range(nx + 1):
        u = ix / nx  # 0 (deep) -> 1 (shore)
        x = -W * 0.5 + u * W
        row = []
        for iz in range(nz + 1):
            v = iz / nz
            z = -L * 0.5 + v * L
            phase = x * 0.74 + z * 0.145
            s1 = math.sin(phase)
            s2 = math.sin(x * 1.45 - z * 0.62)
            swell = (0.5 + 0.5 * s1) ** 1.75 * (1.42 - 0.58 * u)
            chop = s2 * 0.16 + math.cos(z * 0.65 + x * 0.48) * 0.12
            # Asymmetric breaking wave curl pushing crests toward shore (+X)
            x_curl = x + max(0.0, s1) ** 1.3 * 0.56 * (1.0 - 0.35 * u)
            y = max(0.0, swell + chop)
            row.append((x_curl, y, z, u, swell))
        grid_pts.append(row)

    tmp_turq = bmesh.new()
    tmp_deep = bmesh.new()
    tmp_foam = bmesh.new()

    def _add_upward_tri(bm_target, p0, p1, p2):
        v0 = Vector(p0)
        v1 = Vector(p1)
        v2 = Vector(p2)
        n = (v1 - v0).cross(v2 - v0)
        if n.y < 0.0:
            v1, v2 = v2, v1
        bm_target.faces.new((
            bm_target.verts.new(v0),
            bm_target.verts.new(v1),
            bm_target.verts.new(v2),
        ))

    for ix in range(nx):
        for iz in range(nz):
            p00 = grid_pts[ix][iz]
            p10 = grid_pts[ix + 1][iz]
            p11 = grid_pts[ix + 1][iz + 1]
            p01 = grid_pts[ix][iz + 1]
            tris = [
                (p00, p10, p11),
                (p00, p11, p01),
            ] if (ix + iz) % 2 == 0 else [
                (p00, p10, p01),
                (p10, p11, p01),
            ]
            for a, c, d in tris:
                avg_y = (a[1] + c[1] + d[1]) / 3.0
                avg_u = (a[3] + c[3] + d[3]) / 3.0
                if avg_y > 1.08 or avg_u > 0.92:
                    target = tmp_foam
                elif avg_u < 0.36 and avg_y < 0.62:
                    target = tmp_deep
                else:
                    target = tmp_turq
                _add_upward_tri(target, a[:3], c[:3], d[:3])

    b.add_raw_bmesh_unity(tmp_turq, mat="Mat_TurquoiseSea", recalc_normals=False)
    b.add_raw_bmesh_unity(tmp_deep, mat="Mat_DeepOcean", recalc_normals=False)
    b.add_raw_bmesh_unity(tmp_foam, mat="Accent_BladeWhite", recalc_normals=False)
    tmp_turq.free()
    tmp_deep.free()
    tmp_foam.free()

    # 3 Sculpted Multi-Layered Curling Wave Lip Banks (turquoise wave face + jagged overhanging white foam crest!)
    wave_banks = [
        (-6.2, 0.88, 0.92, 0.72, True),
        ( 2.2, 0.74, 0.74, 0.62, True),
        ( 9.6, 0.28, 0.14, 0.36, False),
    ]
    for crest_idx, (crest_x, h_peak, y_base, curl_reach, add_curl_body) in enumerate(wave_banks):
        foam_rings = []
        curl_rings = []
        n_steps = 28
        for s in range(n_steps + 1):
            t = s / n_steps
            z = -17.6 + t * 35.2
            x_ridge = crest_x - z * 0.195 + math.sin(z * 0.42 + crest_idx * 1.7) * 0.42
            x_ridge = max(-11.4, min(11.6, x_ridge))
            jag = 0.62 + 0.58 * abs(math.sin(z * 0.88 + crest_idx * 2.1)) + 0.18 * math.cos(z * 1.95)
            ch = h_peak * jag

            if add_curl_body:
                # Turquoise curling wave barrel supporting the foam crest
                curl_rings.append([
                    (x_ridge - 0.85, y_base - 0.25, z),
                    (x_ridge + 0.30, y_base - 0.15, z),
                    (x_ridge + 0.58, y_base + ch * 0.48, z),
                    (x_ridge + 0.05, y_base + ch * 0.76, z),
                    (x_ridge - 0.48, y_base + ch * 0.42, z),
                ])

            # Jagged overhanging white foam crest cap
            foam_rings.append([
                (x_ridge - 0.42, y_base + ch * 0.42, z),
                (x_ridge + 0.32, y_base + ch * 0.34, z),
                (x_ridge + curl_reach * (0.85 + 0.25 * jag), y_base + ch * 0.72, z),
                (x_ridge + curl_reach * 0.42, y_base + ch * 1.08, z),
                (x_ridge - 0.08, y_base + ch * 0.92, z),
            ])

        if add_curl_body:
            b.add_loft(curl_rings, mat="Mat_TurquoiseSea", cap_start=True, cap_end=True)
        b.add_loft(foam_rings, mat="Accent_BladeWhite", cap_start=True, cap_end=True)

    # Delicate sculpted shoreline foam lace scallops along beach wash (x ~ +10.5..+11.9)
    lace_rings = []
    for s in range(31):
        z = -17.5 + s * (35.0 / 30.0)
        scallop = math.sin(z * 0.75) * 0.48 + math.cos(z * 1.65) * 0.22
        xl = 11.15 + scallop * 0.55
        lace_rings.append([
            (xl - 0.42, 0.02, z),
            (xl + 0.38, 0.02, z),
            (xl + 0.22, 0.11, z),
            (xl - 0.18, 0.10, z),
        ])
    b.add_loft(lace_rings, mat="Accent_BladeWhite", cap_start=True, cap_end=True)

    return b.build_and_export(os.path.join(out_dir, "Beach_OceanWaves.fbx"))


def build_prison_barred_window(out_dir: str):
    """Heavy beveled ashlar-stone window embrasure (width=2.4m, height=1.6m, bottom y=0)
    with splayed stone sill, segmented voussoir lintel & keystone, and heavy riveted vertical
    & cross wrought-iron bars.
    """
    b = FacetedBuilder("Prison_BarredWindow")

    W = 2.40
    H = 1.60
    D = 0.48
    hw = W * 0.5   # 1.20
    hd = D * 0.5   # 0.24
    frame_t = 0.22

    # 1. Stepped Splayed Cut-Stone Sill (y = 0 -> 0.20)
    b.add_box_bounds(-hw - 0.08, hw + 0.08, 0.0, 0.12, -hd - 0.05, hd + 0.06,
                     mat="Mat_PrisonStone", bevel=0.018)
    # Sloped weathered upper sill apron
    b.add_loft([
        [(-hw - 0.05, 0.11, -hd - 0.03), (hw + 0.05, 0.11, -hd - 0.03),
         ( hw + 0.05, 0.11,  hd + 0.04), (-hw - 0.05, 0.11, hd + 0.04)],
        [(-hw + 0.02, 0.20, -hd + 0.02), (hw - 0.02, 0.20, -hd + 0.02),
         ( hw - 0.02, 0.17,  hd + 0.03), (-hw + 0.02, 0.17, hd + 0.03)],
    ], mat="Mat_PrisonStone")

    # 2. Segmented Ashlar Stone Jambs + Inner Splayed Embrasure Cheeks
    n_courses = 5
    course_h = (H - 0.44) / n_courses
    for side in (-1.0, 1.0):
        jx0 = -hw if side < 0 else hw - frame_t
        jx1 = -hw + frame_t if side < 0 else hw
        for i in range(n_courses):
            by0 = 0.20 + i * course_h
            by1 = by0 + course_h - 0.008
            # Alternating ashlar block projection depth
            proj = 0.024 if (i % 2 == 0) else 0.0
            b.add_box_bounds(jx0 - (proj if side < 0 else 0.0), jx1 + (proj if side > 0 else 0.0),
                             by0, by1, -hd, hd + (0.018 if i % 2 == 0 else 0.0),
                             mat="Mat_PrisonStone", bevel=0.014)
        # Splayed inner stone reveal bevel facing into cell (+Z)
        in_x = -hw + frame_t if side < 0 else hw - frame_t
        b.add_box((0.06, H - 0.44, 0.16), center=(in_x - side * 0.02, 0.20 + (H - 0.44) * 0.5, hd * 0.55),
                  rot_deg=(0.0, side * 18.0, 0.0), mat="Mat_PrisonStone", bevel=0.008)

    # 3. Segmented Voussoir Flat-Arch Lintel + Dramatic Trapezoidal Keystone (y = H-0.24 -> H)
    n_vous = 7
    lintel_w = W + 0.10
    v_step = lintel_w / n_vous
    for i in range(n_vous):
        vx0 = -lintel_w * 0.5 + i * v_step + 0.006
        vx1 = vx0 + v_step - 0.012
        is_key = (i == n_vous // 2)
        if is_key:
            # Proud tapered trapezoidal keystone
            pts_key = [
                (-0.15, H - 0.27), (0.15, H - 0.27),
                ( 0.21, H + 0.06), (-0.21, H + 0.06),
            ]
            b.add_extruded_poly_xy(pts_key, -hd - 0.035, hd + 0.045, mat="Mat_PrisonStone", bevel=0.014)
        else:
            b.add_box_bounds(vx0, vx1, H - 0.24, H, -hd - 0.01, hd + 0.015,
                             mat="Mat_PrisonStone", bevel=0.014)

    # 4. Heavy Riveted Octagonal Wrought-Iron Bars + Forged Socket Collars + Crossbars
    bar_xs = [-0.84 + i * 0.28 for i in range(7)]
    bar_ys = [0.58, 1.04]
    for bx in bar_xs:
        # Vertical 8-sided wrought iron bar
        b.add_prism(8, 0.025, 0.025, H - 0.38, center=(bx, H * 0.5 - 0.01, -0.02), mat="Mat_WroughtIron")
        # Forged mortise anchor flanges top & bottom
        for ay in (0.21, H - 0.25):
            b.add_box((0.082, 0.042, 0.082), center=(bx, ay, -0.02), mat="Mat_WroughtIron", bevel=0.006)
            b.add_prism(8, 0.034, 0.030, 0.032, center=(bx, ay + (0.028 if ay < 0.5 else -0.028), -0.02),
                        mat="Mat_WroughtIron")

    # 2 Heavy flat-bar horizontal crossbars with wrap-around riveted iron collars & square bolt heads
    for hy in bar_ys:
        b.add_box((W - 2.0 * frame_t + 0.14, 0.064, 0.034), center=(0.0, hy, -0.02),
                  mat="Mat_WroughtIron", bevel=0.006)
        for bx in bar_xs:
            # Wrap-around forged collar clamp
            b.add_box((0.074, 0.078, 0.068), center=(bx, hy, -0.02), mat="Mat_WroughtIron", bevel=0.007)
            # Twin front & rear square forged rivet heads
            for sz in (-0.056, 0.016):
                b.add_prism(6, 0.015, 0.012, 0.018, center=(bx, hy, sz), rot_deg=(90.0, 0.0, 0.0),
                            mat="Mat_WroughtIron")
            # Horizontal bar rivets flanking each collar
            for dx in (-0.065, 0.065):
                b.add_prism(6, 0.011, 0.009, 0.048, center=(bx + dx, hy, -0.02), rot_deg=(90.0, 0.0, 0.0),
                            mat="Mat_WroughtIron")

    return b.build_and_export(os.path.join(out_dir, "Prison_BarredWindow.fbx"))


def build_prison_iron_cot(out_dir: str):
    """Detailed tubular wrought-iron jail cot (width=0.95m, length=2.05m, bottom y=0, headboard at -Z)
    with curved scrolled headboard/footboard, brass finials, iron mesh slats, sculpted undulating
    mattress, draped folded wool blanket with vertical creases, and contoured pinched pillow.
    """
    b = FacetedBuilder("Prison_IronCot")

    W = 0.95
    L = 2.05
    hw = W * 0.5   # 0.475
    hl = L * 0.5   # 1.025
    frame_y = 0.40

    # 1. Curved Scrolled Tubular Wrought-Iron Headboard (-Z) & Footboard (+Z)
    for z_end, top_h, is_head in ((-hl + 0.03, 0.96, True), (hl - 0.03, 0.72, False)):
        # Main vertical corner posts + top arch hoop
        hoop_pts = [
            (-hw + 0.03, 0.00, z_end),
            (-hw + 0.03, top_h - 0.16, z_end),
            (-hw + 0.10, top_h - 0.04, z_end),
            (-hw + 0.24, top_h,        z_end),
            ( 0.00,      top_h + 0.02, z_end),
            ( hw - 0.24, top_h,        z_end),
            ( hw - 0.10, top_h - 0.04, z_end),
            ( hw - 0.03, top_h - 0.16, z_end),
            ( hw - 0.03, 0.00, z_end),
        ]
        b.add_tube_path(hoop_pts, 0.022, sides=8, mat="Mat_WroughtIron")
        # Foot pads & brass corner finial orbs on upper shoulders
        for sx in (-1.0, 1.0):
            b.add_revolved([(0.034, 0.0), (0.032, 0.018), (0.024, 0.032)], sides=8,
                           center=(sx * (hw - 0.03), 0.0, z_end), mat="Mat_WroughtIron")
            b.add_revolved([(0.018, 0.0), (0.030, 0.018), (0.028, 0.040), (0.012, 0.056)], sides=8,
                           center=(sx * (hw - 0.03), top_h - 0.13, z_end), mat="Mat_BrassGold")
        # Horizontal tie bars & decorative forged collar rings
        b.add_strut((-hw + 0.04, frame_y, z_end), (hw - 0.04, frame_y, z_end), radius=0.019, sides=8, mat="Mat_WroughtIron")
        mid_bar_y = top_h - (0.18 if is_head else 0.14)
        b.add_strut((-hw + 0.04, mid_bar_y, z_end), (hw - 0.04, mid_bar_y, z_end), radius=0.014, sides=6, mat="Mat_WroughtIron")
        # 7 Vertical iron spindles with center ornamental ring medallions
        for i in range(7):
            sx = -0.33 + i * 0.11
            sp_top = top_h + 0.01 - (abs(sx) ** 1.6) * 0.14
            b.add_strut((sx, frame_y, z_end), (sx, sp_top, z_end), radius=0.010, sides=6, mat="Mat_WroughtIron")
            if i in (1, 3, 5):
                b.add_prism(8, 0.022, 0.022, 0.024, center=(sx, (frame_y + mid_bar_y) * 0.5, z_end),
                            mat="Mat_BrassGold")
        # Curved iron scroll braces in upper corners
        if is_head:
            for sx in (-1.0, 1.0):
                scroll = [
                    (sx * (hw - 0.04), mid_bar_y - 0.14, z_end),
                    (sx * (hw - 0.11), mid_bar_y - 0.08, z_end),
                    (sx * (hw - 0.14), mid_bar_y - 0.01, z_end),
                ]
                b.add_tube_path(scroll, 0.008, sides=6, mat="Mat_WroughtIron")

    # 2. Riveted Angle-Iron Side Rails + 11 Iron Cross Slats + Longitudinal Mesh Straps
    for sx in (-1.0, 1.0):
        rx = sx * (hw - 0.03)
        b.add_box((0.048, 0.072, L - 0.06), center=(rx, frame_y, 0.0), mat="Mat_WroughtIron", bevel=0.006)
        # Corner gusset brackets with rivets
        for sz in (-hl + 0.14, hl - 0.14):
            b.add_box((0.062, 0.088, 0.14), center=(rx, frame_y, sz), mat="Mat_WroughtIron", bevel=0.005)
    for i in range(11):
        sz = -0.85 + i * 0.17
        b.add_box((W - 0.10, 0.018, 0.048), center=(0.0, frame_y - 0.012, sz), mat="Mat_WroughtIron")
    for lx in (-0.24, 0.0, 0.24):
        b.add_box((0.032, 0.014, L - 0.14), center=(lx, frame_y - 0.002, 0.0), mat="Mat_WroughtIron")

    # 3. Sculpted Multi-Station Undulating Mattress (Mat_ActorCoolWhite)
    matt_rings = []
    n_m = 10
    mw = (W - 0.10) * 0.5
    for i in range(n_m + 1):
        t = i / n_m
        z = -0.94 + t * 1.88
        # Slight organic sag in center where prisoner sleeps
        sag = -0.022 * math.sin(math.pi * t)
        edge_round = 0.022 if (i == 0 or i == n_m) else 0.0
        w_cur = mw - edge_round
        y_bot = frame_y + 0.016
        y_top = frame_y + 0.165 + sag
        matt_rings.append([
            (-w_cur + 0.02, y_bot, z), (w_cur - 0.02, y_bot, z),
            ( w_cur, y_bot + 0.035, z), (w_cur, y_top - 0.030, z),
            ( w_cur - 0.04, y_top, z), (0.0, y_top + 0.010 + sag * 0.3, z),
            (-w_cur + 0.04, y_top, z), (-w_cur, y_top - 0.030, z),
            (-w_cur, y_bot + 0.035, z),
        ])
    b.add_loft(matt_rings, mat="Mat_ActorCoolWhite", cap_start=True, cap_end=True)

    # 4. Draped Folded Wool Blanket with Sculpted Cloth Creases (z = -0.14 -> +0.95)
    bl_rings = []
    n_b = 10
    bw = (W - 0.04) * 0.5
    for i in range(n_b + 1):
        t = i / n_b
        z = -0.14 + t * 1.09
        ripple = math.sin(t * math.pi * 3.0) * 0.012
        y_top = frame_y + 0.205 + ripple
        y_side_l = frame_y + 0.105 - 0.02 * math.sin(t * math.pi * 2.0)
        y_side_r = frame_y + 0.045 - 0.035 * math.sin(t * math.pi * 2.5)  # hangs lower on +X side!
        bl_rings.append([
            (-bw - 0.012, y_side_l, z),
            (-bw + 0.025, y_side_l, z),
            (-bw + 0.045, y_top - 0.025, z),
            (-bw * 0.35,  y_top + 0.008 - ripple * 0.5, z),
            ( bw * 0.35,  y_top + 0.012 + ripple * 0.5, z),
            ( bw - 0.025, y_top - 0.022, z),
            ( bw + 0.024, y_side_r, z),
            ( bw - 0.012, y_side_r, z),
            ( bw - 0.035, y_top - 0.052, z),
            (-bw + 0.035, y_top - 0.052, z),
        ])
    b.add_loft(bl_rings, mat="Mat_ActorCoolSlate", cap_start=True, cap_end=True)

    # Turned-back crisp white sheet cuff folded over top edge of blanket
    cuff_rings = []
    for i in range(6):
        t = i / 5.0
        z = -0.18 + t * 0.24
        arch = math.sin(t * math.pi) * 0.022
        y_c = frame_y + 0.208 + arch
        cuff_rings.append([
            (-bw + 0.01, y_c - 0.030, z), (bw - 0.01, y_c - 0.030, z),
            ( bw + 0.005, y_c, z), (0.0, y_c + 0.012, z), (-bw - 0.005, y_c, z),
        ])
    b.add_loft(cuff_rings, mat="Mat_ActorCoolWhite", cap_start=True, cap_end=True)

    # 5. Contoured Pinched Faceted Pillow leaning softly against headboard (-Z)
    pil_rings = []
    for i in range(7):
        t = i / 6.0  # across pillow width X (-0.31 -> +0.31)
        x = -0.31 + t * 0.62
        puff = math.sin(t * math.pi) ** 0.72
        dent = -0.022 * math.exp(-((t - 0.5) / 0.22) ** 2)  # gentle head indentation!
        h_p = 0.035 + 0.115 * puff + dent
        d_p = 0.11 + 0.08 * puff
        yc = frame_y + 0.225
        zc = -0.73
        pil_rings.append([
            (x, yc - h_p * 0.45, zc - d_p),
            (x, yc + h_p * 0.62, zc - d_p * 0.65),
            (x, yc + h_p * 0.55, zc + d_p * 0.45),
            (x, yc - h_p * 0.25, zc + d_p),
            (x, yc - h_p * 0.58, zc + d_p * 0.20),
        ])
    b.add_loft(pil_rings, mat="Mat_ActorCoolWhite", cap_start=True, cap_end=True)

    return b.build_and_export(os.path.join(out_dir, "Prison_IronCot.fbx"))


def build_prison_stone_door_and_lantern(out_dir: str):
    """NEW HERO ASSET: Heavy iron-studded planked oak prison door set inside a beveled stone
    arch frame with wrought-iron strap hinges, barred spyhole grille, and an adjacent wall-mounted
    wrought-iron scrolled bracket & hexagonal brass corridor lantern.
    Exact bounds: width=1.45m, height=2.55m, depth=0.32m, bottom y=0, front +Z.
    """
    b = FacetedBuilder("Prison_StoneDoorAndLantern")

    # Door arch centered slightly left (cx = -0.09) so adjacent wall lantern sits cleanly on right stone cheek
    # Total X span: [-0.725 .. +0.725] (width = 1.45m), Y: [0.0 .. 2.55m], Z: [-0.16 .. +0.16] (depth = 0.32m)
    dcx = -0.08
    open_w = 0.88
    spring_h = 1.88
    arch_r = open_w * 0.5  # 0.44 -> arch crown inner = 2.32, outer frame = 2.52
    frame_w = 0.18
    frame_d = 0.26

    # 1. Beveled Cut-Stone Arched Door Surround + Threshold Step + Keystone
    # Threshold step at bottom (y = 0 -> 0.07)
    b.add_box_bounds(-0.725, 0.58, 0.0, 0.07, -0.15, 0.15, mat="Mat_PrisonStone", bevel=0.012)
    # Segmented ashlar left & right jamb stones
    n_jamb = 6
    jh = (spring_h - 0.07) / n_jamb
    for side in (-1.0, 1.0):
        jx0 = dcx - open_w * 0.5 - frame_w if side < 0 else dcx + open_w * 0.5
        jx1 = dcx - open_w * 0.5 if side < 0 else dcx + open_w * 0.5 + frame_w
        for i in range(n_jamb):
            y0 = 0.07 + i * jh
            y1 = y0 + jh - 0.008
            extra = 0.025 if (i % 2 == 0) else 0.0
            b.add_box_bounds(jx0 - (extra if side < 0 else 0.0), jx1 + (extra if side > 0 else 0.0),
                             y0, y1, -0.14, 0.11 + (0.015 if i % 2 == 0 else 0.0),
                             mat="Mat_PrisonStone", bevel=0.012)
    # Semicircular cut-stone voussoir arch + proud keystone (top at y <= 2.55)
    r_in = arch_r
    r_out = arch_r + frame_w
    segs = 11
    for i in range(segs):
        a0 = math.pi * i / segs
        a1 = math.pi * (i + 1) / segs
        is_key = (i == segs // 2)
        er = 0.048 if is_key else 0.0
        ez = 0.024 if is_key else 0.0
        pts = [
            (dcx + math.cos(a0) * r_in, spring_h + math.sin(a0) * r_in),
            (dcx + math.cos(a0) * (r_out + er), spring_h + math.sin(a0) * (r_out + er)),
            (dcx + math.cos(a1) * (r_out + er), spring_h + math.sin(a1) * (r_out + er)),
            (dcx + math.cos(a1) * r_in, spring_h + math.sin(a1) * r_in),
        ]
        b.add_extruded_poly_xy(pts, -0.14 - ez * 0.5, 0.11 + ez, mat="Mat_PrisonStone", bevel=0.008)

    # 2. Recessed Heavy Iron-Studded Vertical-Plank Mahogany/Oak Door
    door_z0, door_z1 = -0.10, -0.01
    # Arched backing slab
    door_poly = [(dcx - arch_r, 0.07), (dcx + arch_r, 0.07)]
    for i in range(13):
        a = math.pi * i / 12.0
        door_poly.append((dcx + math.cos(a) * arch_r, spring_h + math.sin(a) * arch_r))
    b.add_extruded_poly_xy(door_poly, door_z0, door_z1, mat="Mat_MahoganyWood", bevel=0.006)

    # 6 Vertical beveled heavy oak planks on front face of door
    n_planks = 6
    pw = open_w / n_planks
    for i in range(n_planks):
        px = dcx - open_w * 0.5 + (i + 0.5) * pw
        dx_c = abs(px - dcx)
        top_y = spring_h + math.sqrt(max(0.0, arch_r * arch_r - min(arch_r - 0.01, dx_c + pw * 0.42) ** 2))
        b.add_box_bounds(px - pw * 0.46, px + pw * 0.46, 0.08, top_y, door_z1 - 0.005, door_z1 + 0.022,
                         mat="Mat_MahoganyWood", bevel=0.006)

    # Horizontal cross-brace iron bands & 24 iron nail studs
    for by in (0.32, 1.15, 1.80):
        b.add_box((open_w - 0.02, 0.075, 0.020), center=(dcx, by, door_z1 + 0.026),
                  mat="Mat_WroughtIron", bevel=0.004)
        for i in range(n_planks):
            px = dcx - open_w * 0.5 + (i + 0.5) * pw
            b.add_prism(4, 0.013, 0.009, 0.016, center=(px, by, door_z1 + 0.040),
                        rot_deg=(90.0, 0.0, 45.0), mat="Mat_WroughtIron")

    # Twin Ornate Wrought-Iron Strap Hinges (hinged on left jamb)
    hinge_x = dcx - open_w * 0.5 + 0.01
    for hy in (0.48, 1.66):
        b.add_prism(8, 0.018, 0.018, 0.14, center=(hinge_x, hy, door_z1 + 0.036), mat="Mat_WroughtIron")
        # Tapered forged hinge strap with diamond spearhead tip
        strap_pts = [
            (hinge_x, hy - 0.042), (hinge_x + 0.52, hy - 0.026),
            (hinge_x + 0.60, hy - 0.048), (hinge_x + 0.68, hy),
            (hinge_x + 0.60, hy + 0.048), (hinge_x + 0.52, hy + 0.026),
            (hinge_x, hy + 0.042),
        ]
        b.add_extruded_poly_xy(strap_pts, door_z1 + 0.020, door_z1 + 0.040, mat="Mat_WroughtIron", bevel=0.003)

    # Heavy Iron Lockbox Plate + Hanging Iron Pull Ring (right side of door)
    lx = dcx + open_w * 0.5 - 0.16
    b.add_box((0.15, 0.22, 0.032), center=(lx, 1.02, door_z1 + 0.030), mat="Mat_WroughtIron", bevel=0.005)
    b.add_prism(8, 0.026, 0.020, 0.022, center=(lx, 1.05, door_z1 + 0.052), rot_deg=(90.0, 0.0, 0.0), mat="Mat_BrassGold")
    # Hanging ring handle (octagonal loop)
    ring_pts = []
    for i in range(9):
        a = 2.0 * math.pi * i / 8.0
        ring_pts.append((lx + math.cos(a) * 0.052, 0.99 + math.sin(a) * 0.058, door_z1 + 0.064))
    b.add_tube_path(ring_pts, 0.010, sides=6, mat="Mat_WroughtIron", cap_start=False, cap_end=False)

    # Recessed Barred Spyhole Grille (at eye level y = 1.48)
    b.add_box((0.24, 0.18, 0.030), center=(dcx, 1.48, door_z1 + 0.028), mat="Mat_WroughtIron", bevel=0.005)
    b.add_box((0.17, 0.11, 0.018), center=(dcx, 1.48, door_z1 + 0.038), mat="Mat_PrisonFloor")
    for gx in (-0.05, 0.0, 0.05):
        b.add_strut((dcx + gx, 1.42, door_z1 + 0.048), (dcx + gx, 1.54, door_z1 + 0.048),
                    radius=0.008, sides=6, mat="Mat_WroughtIron")
    b.add_strut((dcx - 0.09, 1.48, door_z1 + 0.048), (dcx + 0.09, 1.48, door_z1 + 0.048),
                radius=0.008, sides=6, mat="Mat_WroughtIron")

    # 3. Adjacent Wall-Mounted Wrought-Iron Bracket & Hexagonal Brass Corridor Lantern
    # Mounted cleanly on the right stone pier cheek (x = +0.58 -> +0.725, y = 1.72 -> 2.34, z = -0.02 -> +0.16)
    lpx = 0.62
    # Wall iron backplate
    b.add_box((0.10, 0.38, 0.028), center=(lpx - 0.05, 1.98, 0.08), mat="Mat_WroughtIron", bevel=0.005)
    # Scrolled iron arm curving out toward +X/+Z
    arm_pts = [
        (lpx - 0.04, 2.12, 0.09),
        (lpx + 0.03, 2.16, 0.11),
        (lpx + 0.04, 2.10, 0.12),
    ]
    b.add_tube_path(arm_pts, 0.011, sides=6, mat="Mat_WroughtIron")
    brace_pts = [
        (lpx - 0.04, 1.84, 0.09),
        (lpx + 0.01, 1.94, 0.11),
        (lpx + 0.02, 2.13, 0.11),
    ]
    b.add_tube_path(brace_pts, 0.008, sides=6, mat="Mat_WroughtIron")

    # Hexagonal Brass & Glowing Amber Glass Lantern hanging at (x = +0.64, y = 1.74..2.12, z = +0.11)
    lan_x, lan_z = 0.635, 0.11
    # Top suspension ring & pagoda cap
    b.add_revolved(
        [(0.014, 0.0), (0.042, -0.028), (0.088, -0.072), (0.092, -0.088)],
        sides=6, center=(lan_x, 2.12, lan_z), mat="Mat_WroughtIron"
    )
    # Glowing faceted hexagonal glass body
    b.add_prism(6, 0.062, 0.080, 0.21, center=(lan_x, 1.925, lan_z), mat="Accent_SunGold")
    # 6 Wrought-iron corner cage ribs around glass
    for i in range(6):
        a = 2.0 * math.pi * i / 6.0
        ca, sa = math.cos(a), math.sin(a)
        b.add_strut((lan_x + ca * 0.065, 1.82, lan_z + sa * 0.065),
                    (lan_x + ca * 0.084, 2.03, lan_z + sa * 0.084),
                    radius=0.006, sides=5, mat="Mat_WroughtIron")
    # Lower brass cup & finial
    b.add_revolved(
        [(0.070, 0.0), (0.066, -0.022), (0.032, -0.052), (0.010, -0.082)],
        sides=6, center=(lan_x, 1.82, lan_z), mat="Mat_BrassGold"
    )

    return b.build_and_export(os.path.join(out_dir, "Prison_StoneDoorAndLantern.fbx"))


def _build_fp_hand(out_dir: str, is_left: bool):
    """ULTRA-SLEEK, ARISTOCRATIC FACETED ART-SCULPTURE FIRST-PERSON HAND (~1,800-2,300 tris!)
    matching concept_street_hub_v2 (bottom-left) & concept_blinding_beach (bottom)!
    - Slender tapered faceted forearm with crisp wrist bone/tendon planes & tailored cuffed shirt sleeve (Mat_ActorCoolSlate)
    - Anatomically contoured metacarpal palm arch with dorsal tendon planes & sculpted knuckle ridges (Mat_ActorCoolWhite)
    - 5 gracefully slender multi-phalanx articulated fingers (proximal, middle, distal + beveled nail plates!)
    - Wrist pivot at (0,0,0), extending forward along +Z (~0.195m).
      * Left hand: index & middle poised gracefully to cradle HeldCigarette at localPos=(0.024, 0.020, 0.112).
      * Right hand: poised naturally to grip HeldRevolver at localPos=(-0.012, 0.032, 0.095) or rest on mahogany dock.
    """
    name = "FP_LeftHand" if is_left else "FP_RightHand"
    b = FacetedBuilder(name)

    # Unity space: +X right, +Y up, +Z forward.
    # Left Hand: thumb on INWARD (+X), pinky on OUTER (-X).
    # Right Hand: thumb on INWARD (-X), pinky on OUTER (+X).
    inward = 1.0 if is_left else -1.0
    roll = math.radians(-18.0 if is_left else 18.0)
    cr, sr = math.cos(roll), math.sin(roll)

    def _rot(p):
        x, y, z = p
        return (x * cr - y * sr, x * sr + y * cr, z)

    def _cuff_ring(z, rx, ry, y_off=0.0, sides=16):
        # Crisp tailored oval with subtle ironed sleeve crease on top/bottom
        pts = []
        for i in range(sides):
            a = 2.0 * math.pi * i / sides
            cx = math.cos(a) * rx
            cy = math.sin(a) * ry + y_off
            pts.append(_rot((cx, cy, z)))
        return pts

    # 1. Tailored Shirt Sleeve & Crisp Turned Barrel Cuff (Mat_ActorCoolSlate, z = -0.29 -> -0.048)
    sleeve_rings = [
        _cuff_ring(-0.290, 0.041, 0.035, -0.010, 16),
        _cuff_ring(-0.220, 0.0385, 0.0325, -0.0085, 16),
        _cuff_ring(-0.155, 0.036, 0.030, -0.007, 16),
        _cuff_ring(-0.102, 0.0335, 0.0275, -0.005, 16),
        # Crisp projecting French barrel cuff step + beveled lip
        _cuff_ring(-0.098, 0.038, 0.031, -0.004, 16),
        _cuff_ring(-0.072, 0.038, 0.031, -0.003, 16),
        _cuff_ring(-0.052, 0.037, 0.030, -0.002, 16),
        _cuff_ring(-0.048, 0.035, 0.028, -0.002, 16),
    ]
    b.add_loft(sleeve_rings, mat="Mat_ActorCoolSlate", cap_start=True, cap_end=True)

    # Cuff placket overlap flap + faceted pearl cufflink button on outer edge
    placket_p = _rot((-inward * 0.037, -0.003, -0.072))
    b.add_box((0.005, 0.016, 0.044), center=placket_p, rot_deg=(0.0, 0.0, -18.0 if is_left else 18.0),
              mat="Mat_ActorCoolSlate", bevel=0.0012)
    cl_p = _rot((-inward * 0.040, -0.004, -0.068))
    b.add_prism(10, 0.0056, 0.0046, 0.005, center=cl_p, rot_deg=(0.0, 0.0, 90.0), mat="Mat_ActorCoolWhite")

    # 2. Slender Sculpted Faceted Wrist & Contoured Metacarpal Palm (Mat_ActorCoolWhite, z = -0.055 -> +0.102)
    # 16-vertex anatomical cross-sections capturing wrist bones, dorsal tendon planes, palmar hollow,
    # thenar (thumb) muscle pad & crisp sloped MCP knuckle ridge!
    def _hand_section(z, w_in, w_out, y_top, y_bot, y_mid_arch, thenar_drop, ridge_amp):
        raw = [
            ( inward * w_in,          y_bot * 0.16,                        z),  # 0: radial/thumb flank
            ( inward * w_in * 0.94,   y_top * 0.52,                        z),  # 1: radial dorsal bevel
            ( inward * w_in * 0.78,   y_top * 0.88 + ridge_amp,            z),  # 2: dorsal-index ridge
            ( inward * w_in * 0.44,   y_top + y_mid_arch * 0.7 + ridge_amp * 0.4, z),  # 3: inter-metacarpal valley
            ( inward * w_in * 0.18,   y_top + y_mid_arch + ridge_amp,      z),  # 4: dorsal-middle ridge
            (-inward * w_out * 0.22,  y_top + y_mid_arch * 0.85 + ridge_amp * 0.8, z), # 5: dorsal-ring ridge
            (-inward * w_out * 0.62,  y_top * 0.84 + ridge_amp * 0.5,      z),  # 6: dorsal-pinky ridge
            (-inward * w_out * 0.92,  y_top * 0.44,                        z),  # 7: ulnar dorsal bevel
            (-inward * w_out,         y_bot * 0.14,                        z),  # 8: ulnar/pinky flank
            (-inward * w_out * 0.88,  y_bot * 0.72,                        z),  # 9: hypothenar pad outer
            (-inward * w_out * 0.46,  y_bot * 0.92,                        z),  # 10: hypothenar pad inner
            (-inward * w_out * 0.14,  y_bot * 0.70,                        z),  # 11: palmar hollow ulnar
            ( inward * w_in * 0.10,   y_bot * 0.62,                        z),  # 12: central palmar hollow
            ( inward * w_in * 0.38,   y_bot * 0.86 - thenar_drop,          z),  # 13: thenar eminence peak
            ( inward * w_in * 0.76,   y_bot * 0.74 - thenar_drop * 0.72,   z),  # 14: thenar outer curve
            ( inward * w_in * 0.96,   y_bot * 0.42 - thenar_drop * 0.28,   z),  # 15: radial-palmar bevel
        ]
        if inward < 0:
            raw = list(reversed(raw))
        return [_rot(p) for p in raw]

    palm_rings = [
        _hand_section(-0.056, 0.025, 0.024, 0.015, -0.016, 0.002, 0.000, 0.000),  # inside cuff
        _hand_section(-0.032, 0.0255, 0.0245, 0.015, -0.016, 0.002, 0.000, 0.001), # tapered forearm wrist
        _hand_section(-0.010, 0.027, 0.0255, 0.0155, -0.016, 0.0025, 0.001, 0.001), # wrist bone neck
        _hand_section( 0.008, 0.029, 0.027, 0.016, -0.016, 0.003, 0.003, 0.0015),  # carpal styloid
        _hand_section( 0.030, 0.036, 0.031, 0.017, -0.016, 0.004, 0.008, 0.0022),  # carpal heel + thenar
        _hand_section( 0.054, 0.041, 0.035, 0.017, -0.015, 0.004, 0.010, 0.0028),  # mid-palm arch
        _hand_section( 0.078, 0.040, 0.037, 0.016, -0.012, 0.003, 0.004, 0.0034),  # distal metacarpals
        _hand_section( 0.095, 0.037, 0.035, 0.015, -0.010, 0.002, 0.001, 0.0038),  # crisp MCP knuckle crest
        _hand_section( 0.102, 0.032, 0.030, 0.010, -0.007, 0.001, 0.000, 0.001),   # distal web taper
    ]
    b.add_loft(palm_rings, mat="Mat_ActorCoolWhite", cap_start=True, cap_end=True)

    # 3. Five Gracefully Slender Articulated Multi-Phalanx Sculpted Fingers!
    def _add_sculpted_finger(base_local, yaw_deg, seg_specs, is_thumb=False):
        """Build a high-precision anatomically sculpted 3-phalanx finger
        with 12-sided crisp dorsal bone facets, distinct PIP/DIP knuckle swells, slightly flattened
        palmar pads, and a beveled flat fingernail plate at the tip!
        """
        yaw = math.radians(inward * yaw_deg)
        cur_p = Vector(base_local)
        cur_pitch = 0.0
        rings = []

        def _finger_ring(pos, pitch, rx, ry, flat_top=0.88, flat_bot=0.92, nail_pinch=0.0):
            fwd = Vector((math.sin(yaw) * math.cos(pitch), -math.sin(pitch), math.cos(yaw) * math.cos(pitch))).normalized()
            side = Vector((math.cos(yaw), 0.0, -math.sin(yaw))).normalized()
            up_v = side.cross(fwd).normalized()
            raw_angles = [0, 28, 58, 90, 122, 152, 180, 208, 238, 270, 302, 332]
            ring = []
            for deg in raw_angles:
                a = math.radians(deg)
                ca, sa = math.cos(a), math.sin(a)
                y_mult = flat_top if sa > 0 else flat_bot
                if nail_pinch > 0.0 and sa > 0.42:
                    y_mult *= (1.0 - nail_pinch)
                p = pos + side * (ca * rx) + up_v * (sa * ry * y_mult)
                ring.append(_rot((p.x, p.y, p.z)))
            return ring

        first_r = seg_specs[0][2]
        init_pitch = math.radians(seg_specs[0][1])
        fwd0 = Vector((math.sin(yaw) * math.cos(init_pitch), -math.sin(init_pitch), math.cos(yaw) * math.cos(init_pitch))).normalized()
        rings.append(_finger_ring(cur_p - fwd0 * 0.008, init_pitch, first_r * 1.08, first_r * 1.02))
        rings.append(_finger_ring(cur_p, init_pitch, first_r * 1.13, first_r * 1.06))  # MCP knuckle bulge

        for idx, (seg_l, d_pitch, r_b, r_m, r_e) in enumerate(seg_specs):
            cur_pitch += math.radians(d_pitch)
            fwd = Vector((math.sin(yaw) * math.cos(cur_pitch), -math.sin(cur_pitch), math.cos(yaw) * math.cos(cur_pitch))).normalized()
            p_q1  = cur_p + fwd * (seg_l * 0.30)
            p_mid = cur_p + fwd * (seg_l * 0.56)
            p_end = cur_p + fwd * seg_l
            is_tip = (idx == len(seg_specs) - 1)

            rings.append(_finger_ring(p_q1, cur_pitch, (r_b + r_m) * 0.5, (r_b + r_m) * 0.46))
            rings.append(_finger_ring(p_mid, cur_pitch, r_m, r_m * 0.90, nail_pinch=(0.14 if is_tip else 0.0)))
            if is_tip:
                p_nail = cur_p + fwd * (seg_l * 0.84)
                rings.append(_finger_ring(p_nail, cur_pitch, r_e * 0.96, r_e * 0.78, nail_pinch=0.24))
                rings.append(_finger_ring(p_end, cur_pitch, r_e * 0.48, r_e * 0.36, nail_pinch=0.18))
            else:
                rings.append(_finger_ring(p_end, cur_pitch, r_e * 1.07, r_e * 1.01))  # crisp PIP/DIP knuckle
            cur_p = p_end

        b.add_loft(rings, mat="Mat_ActorCoolWhite", cap_start=True, cap_end=True)

    # Distinct aristocratic posture for Left Hand (cigarette cradle!) vs Right Hand (revolver/dock poise!)
    if is_left:
        # Left hand: index & middle extend long, slender & slightly parted right around cigarette (0.024, 0.020, 0.112)
        finger_data = [
            # Index: sleek extended slight upward poise, gentle graceful arch at tip
            ((inward * 0.029, 0.005, 0.095),  9.5, [
                (0.041,  4.0, 0.0086, 0.0076, 0.0080),
                (0.028, 12.0, 0.0078, 0.0068, 0.0070),
                (0.022, 16.0, 0.0066, 0.0058, 0.0050),
            ]),
            # Middle: sleek long finger just beside cigarette shaft
            ((inward * 0.010, 0.006, 0.099), -1.0, [
                (0.045,  8.0, 0.0088, 0.0078, 0.0082),
                (0.031, 15.0, 0.0080, 0.0070, 0.0072),
                (0.023, 18.0, 0.0068, 0.0058, 0.0050),
            ]),
            # Ring: gracefully cascaded slightly lower
            ((inward * -0.009, 0.004, 0.096), -5.5, [
                (0.040, 16.0, 0.0082, 0.0072, 0.0075),
                (0.027, 22.0, 0.0073, 0.0064, 0.0066),
                (0.021, 22.0, 0.0062, 0.0054, 0.0046),
            ]),
            # Pinky: slender outer finger gracefully arched
            ((inward * -0.026, 0.000, 0.089), -11.5, [
                (0.033, 22.0, 0.0072, 0.0063, 0.0066),
                (0.023, 25.0, 0.0064, 0.0055, 0.0057),
                (0.018, 24.0, 0.0054, 0.0046, 0.0040),
            ]),
        ]
    else:
        # Right hand: aristocratic poise — index sleek forward along frame/trigger, middle/ring/pinky arched smoothly
        finger_data = [
            ((inward * 0.029, 0.005, 0.095),  7.0, [
                (0.041,  8.0, 0.0086, 0.0076, 0.0080),
                (0.028, 15.0, 0.0078, 0.0068, 0.0070),
                (0.022, 18.0, 0.0066, 0.0058, 0.0050),
            ]),
            ((inward * 0.010, 0.006, 0.099),  1.5, [
                (0.045, 16.0, 0.0088, 0.0078, 0.0082),
                (0.031, 24.0, 0.0080, 0.0070, 0.0072),
                (0.023, 24.0, 0.0068, 0.0058, 0.0050),
            ]),
            ((inward * -0.009, 0.004, 0.096), -3.5, [
                (0.040, 20.0, 0.0082, 0.0072, 0.0075),
                (0.027, 26.0, 0.0073, 0.0064, 0.0066),
                (0.021, 26.0, 0.0062, 0.0054, 0.0046),
            ]),
            ((inward * -0.026, 0.000, 0.089), -9.5, [
                (0.033, 24.0, 0.0072, 0.0063, 0.0066),
                (0.023, 28.0, 0.0064, 0.0055, 0.0057),
                (0.018, 26.0, 0.0054, 0.0046, 0.0040),
            ]),
        ]

    for base_p, splay, segs in finger_data:
        _add_sculpted_finger(base_p, splay, segs)

    # 4. Sculpted Opposable Thumb seamlessly emerging from radial thenar eminence + Thumb Web Bridge!
    thumb_pts = [
        _rot((inward * 0.020, -0.006, 0.024)),  # tucked cleanly inside radial carpal base (ZERO seam!)
        _rot((inward * 0.036, -0.009, 0.046)),  # thenar metacarpal sweep
        _rot((inward * 0.049, -0.008, 0.072)),  # thumb MCP joint
        _rot((inward * 0.054, -0.006, 0.096)),  # thumb IP joint
        _rot((inward * 0.050, -0.005, 0.116)),  # tapered distal phalanx
        _rot((inward * 0.043, -0.006, 0.130)),  # sculpted thumb tip
    ]
    thumb_rads = [0.0125, 0.0112, 0.0102, 0.0092, 0.0078, 0.0048]
    b.add_tube_path(thumb_pts, thumb_rads, sides=12, mat="Mat_ActorCoolWhite", scale_xy=(1.08, 0.84))

    # Sculpted planar thumb-index web fold (purlicue) smoothly bridging palm flank to thumb MCP!
    web_rings = [
        [
            _rot((inward * 0.028,  0.005, 0.036)),
            _rot((inward * 0.042,  0.001, 0.052)),
            _rot((inward * 0.042, -0.012, 0.052)),
            _rot((inward * 0.026, -0.014, 0.036)),
        ],
        [
            _rot((inward * 0.034,  0.006, 0.068)),
            _rot((inward * 0.048,  0.000, 0.076)),
            _rot((inward * 0.048, -0.010, 0.076)),
            _rot((inward * 0.032, -0.011, 0.068)),
        ],
        [
            _rot((inward * 0.032,  0.004, 0.088)),
            _rot((inward * 0.044, -0.002, 0.086)),
            _rot((inward * 0.044, -0.007, 0.086)),
            _rot((inward * 0.032, -0.008, 0.088)),
        ],
    ]
    b.add_loft(web_rings, mat="Mat_ActorCoolWhite", cap_start=True, cap_end=True)

    return b.build_and_export(os.path.join(out_dir, f"{name}.fbx"))


def build_fp_revolver(out_dir: str):
    """MUSEUM-GRADE 1940s FACETED REVOLVER (~2,400+ tris!):
    - Octagonal/ribbed barrel with ventilated sight rib, front blade sight & under-lug ejector rod
    - Deeply fluted 6-chamber revolving cylinder with visible rear cartridge rims & brass primers
    - Sculpted top-strap receiver, rear sight notch, sideplate screws, checkered spur hammer
    - Curved trigger guard + grooved recessed trigger
    - Ergonomically contoured walnut grip scales (Mat_RevolverGrip) with diamond checkering & brass medallion
    Length ~0.23m, grip origin at (0,0,0), barrel pointing +Z.
    """
    b = FacetedBuilder("FP_Revolver")

    # 1. Ergonomically Contoured Walnut Grip Scales (12-vertex sculpted teardrop sections!)
    def _grip_ring(y, z_back, z_front, half_w):
        z_mid = (z_back + z_front) * 0.5
        dz = (z_front - z_back) * 0.5
        pts = []
        for i in range(12):
            a = 2.0 * math.pi * i / 12.0
            # Slight palm swell fullness in middle-back
            wx = math.cos(a) * half_w * (1.0 + 0.12 * math.sin(a))
            wz = z_mid + math.sin(a) * dz
            pts.append((wx, y, wz))
        return pts

    grip_rings = [
        _grip_ring( 0.016, -0.016,  0.014, 0.0135),
        _grip_ring(-0.004, -0.024,  0.010, 0.0155),
        _grip_ring(-0.026, -0.036,  0.002, 0.0175),  # ergonomic palm swell
        _grip_ring(-0.048, -0.048, -0.008, 0.0178),
        _grip_ring(-0.068, -0.056, -0.014, 0.0170),
        _grip_ring(-0.080, -0.060, -0.018, 0.0152),  # flared grip butt
    ]
    b.add_loft(grip_rings, mat="Mat_RevolverGrip", cap_start=True, cap_end=True)

    # Faceted Diamond Checkering Relief Panels + Brass Frame Screw & Medallion on Both Sides
    for sx in (-1.0, 1.0):
        # Raised beveled checkering plaque
        b.add_box((0.005, 0.054, 0.024), center=(sx * 0.016, -0.040, -0.024),
                  rot_deg=(24.0, 0.0, 0.0), mat="Mat_RevolverGrip", bevel=0.0018)
        # Diagonal diamond checkering facets across grip scale
        for row in range(4):
            ry = -0.022 - row * 0.012
            rz = -0.015 - row * 0.006
            b.add_box((0.003, 0.007, 0.016), center=(sx * 0.0182, ry, rz),
                      rot_deg=(24.0, 0.0, 0.0), mat="Mat_RevolverGrip", bevel=0.0008)
        # Recessed brass grip medallion & frame screw
        b.add_prism(10, 0.0052, 0.0048, 0.005, center=(sx * 0.0175, -0.016, -0.014),
                    rot_deg=(0.0, 0.0, 90.0), mat="Mat_BrassGold")
        b.add_prism(8, 0.0032, 0.0030, 0.005, center=(sx * 0.0180, -0.052, -0.032),
                    rot_deg=(0.0, 0.0, 90.0), mat="Mat_BrassGold")

    # Gunmetal Backstrap, Forestrap, Buttcap & Swivel Lanyard Ring
    b.add_tube_path(
        [(0.0, 0.020, -0.015), (0.0, -0.024, -0.035), (0.0, -0.056, -0.052), (0.0, -0.080, -0.058)],
        [0.0085, 0.0095, 0.0095, 0.0085], sides=8, mat="Mat_Gunmetal"
    )
    b.add_box((0.028, 0.010, 0.044), center=(0.0, -0.083, -0.039), rot_deg=(12.0, 0.0, 0.0),
              mat="Mat_Gunmetal", bevel=0.003)
    # Lanyard ring loop at butt
    lan_pts = [(math.cos(2 * math.pi * i / 8) * 0.008, -0.092 + math.sin(2 * math.pi * i / 8) * 0.007, -0.046) for i in range(9)]
    b.add_tube_path(lan_pts, 0.0022, sides=6, mat="Mat_BrassGold", cap_start=False, cap_end=False)

    # 2. Sculpted Receiver Frame, Recoil Shield, Top Strap & Rear Sight Notch (Mat_Gunmetal)
    # Main receiver body & curved recoil shield behind cylinder
    b.add_box((0.029, 0.046, 0.036), center=(0.0, 0.033, 0.006), mat="Mat_Gunmetal", bevel=0.0045, segments=2)
    b.add_prism(12, 0.0235, 0.0225, 0.014, center=(0.0, 0.035, 0.017), rot_deg=(90.0, 0.0, 0.0),
                mat="Mat_Gunmetal", bevel=0.002)
    # Sideplate screws & cylinder release thumb latch on left flank (-X)
    for sy, sz in ((0.022, 0.002), (0.042, 0.008), (0.018, 0.016)):
        for sx in (-0.015, 0.015):
            b.add_prism(8, 0.0026, 0.0026, 0.003, center=(sx, sy, sz), rot_deg=(0.0, 0.0, 90.0), mat="Mat_BrassGold")
    b.add_box((0.006, 0.011, 0.018), center=(-0.0165, 0.038, 0.004), mat="Mat_Gunmetal", bevel=0.002)

    # Top strap over cylinder + rear U-notch sight blades
    b.add_box((0.022, 0.012, 0.072), center=(0.0, 0.058, 0.048), mat="Mat_Gunmetal", bevel=0.003)
    for sx in (-0.0075, 0.0075):
        b.add_box((0.005, 0.008, 0.015), center=(sx, 0.066, 0.014), mat="Mat_Gunmetal", bevel=0.0012)
    # Lower crane frame under cylinder + forward barrel lug
    b.add_box((0.024, 0.016, 0.074), center=(0.0, 0.009, 0.049), mat="Mat_Gunmetal", bevel=0.003)
    b.add_box((0.027, 0.046, 0.022), center=(0.0, 0.036, 0.084), mat="Mat_Gunmetal", bevel=0.004)

    # 3. Deeply Fluted 6-Chamber Revolving Cylinder (24-vertex sculpted concave flutes!)
    cyl_z0, cyl_z1 = 0.023, 0.073
    cyl_cy = 0.0355
    r_out = 0.0232
    r_flute = 0.0176
    cyl_rings = []
    # Smooth beveled ends -> deep concave 6-flute mid-section
    stations = [
        (cyl_z0,         0.0,  0.94),
        (cyl_z0 + 0.004, 0.0,  1.00),
        (cyl_z0 + 0.009, 1.0,  1.00),
        (cyl_z1 - 0.009, 1.0,  1.00),
        (cyl_z1 - 0.004, 0.0,  1.00),
        (cyl_z1,         0.0,  0.94),
    ]
    for z_pos, f_amt, r_sc in stations:
        ring = []
        for i in range(24):
            a = 2.0 * math.pi * i / 24.0
            # Every 4th vertex forms a flute valley (indices 2, 6, 10, 14, 18, 22)
            mod = i % 4
            if mod == 2:
                d_r = (r_out - r_flute) * f_amt
            elif mod in (1, 3):
                d_r = (r_out - r_flute) * 0.45 * f_amt
            else:
                d_r = 0.0
            r = (r_out - d_r) * r_sc
            ring.append((math.cos(a) * r, cyl_cy + math.sin(a) * r, z_pos))
        cyl_rings.append(ring)
    b.add_loft(cyl_rings, mat="Mat_Gunmetal", cap_start=True, cap_end=True)

    # 6 Brass Cartridge Case Rims & Primers visible in the rear chambers + recessed dark front chambers!
    for i in range(6):
        a = 2.0 * math.pi * i / 6.0
        cx_c = math.cos(a) * 0.0135
        cy_c = cyl_cy + math.sin(a) * 0.0135
        b.add_prism(8, 0.0048, 0.0048, 0.004, center=(cx_c, cy_c, cyl_z0 - 0.0015),
                    rot_deg=(90.0, 0.0, 0.0), mat="Mat_BrassGold")
        b.add_prism(8, 0.0042, 0.0042, 0.003, center=(cx_c, cy_c, cyl_z1 + 0.001),
                    rot_deg=(90.0, 0.0, 0.0), mat="Mat_WroughtIron")
    # Center cylinder pin shaft
    b.add_prism(8, 0.0045, 0.0045, 0.062, center=(0.0, cyl_cy, 0.048), rot_deg=(90.0, 0.0, 0.0), mat="Mat_WroughtIron")

    # 4. Heavy Octagonal Barrel + Ventilated Top Sight Rib + Ramped Front Blade Sight + Under-Lug Ejector Rod!
    # 8-sided tapered barrel (z = 0.088 -> 0.184)
    b.add_prism(8, 0.0142, 0.0124, 0.096, center=(0.0, 0.049, 0.136), rot_deg=(90.0, 0.0, 0.0),
                mat="Mat_Gunmetal", bevel=0.0022, angle_offset_deg=22.5)
    # Recessed muzzle crown & dark rifled bore
    b.add_prism(10, 0.0095, 0.0072, 0.004, center=(0.0, 0.049, 0.184), rot_deg=(90.0, 0.0, 0.0), mat="Mat_Gunmetal")
    b.add_prism(10, 0.0056, 0.0056, 0.005, center=(0.0, 0.049, 0.185), rot_deg=(90.0, 0.0, 0.0), mat="Mat_WroughtIron")

    # Ventilated top sight rib (top rail + 5 vertical vent posts!)
    b.add_box((0.0086, 0.0045, 0.092), center=(0.0, 0.0645, 0.134), mat="Mat_Gunmetal", bevel=0.001)
    for vz in (0.094, 0.114, 0.134, 0.154, 0.174):
        b.add_box((0.0076, 0.006, 0.007), center=(0.0, 0.060, vz), mat="Mat_Gunmetal", bevel=0.0008)

    # Ramped front sight blade with brass target bead
    b.add_extruded_poly_yz(
        [(0.066, 0.154), (0.079, 0.177), (0.079, 0.183), (0.066, 0.183)],
        -0.0026, 0.0026, mat="Mat_Gunmetal", bevel=0.0006
    )
    b.add_prism(6, 0.0022, 0.0022, 0.003, center=(0.0, 0.076, 0.175), rot_deg=(90.0, 0.0, 0.0), mat="Mat_BrassGold")

    # Full Under-Barrel Ejector Shroud Lug + Knurled Ejector Rod
    b.add_box((0.013, 0.016, 0.082), center=(0.0, 0.036, 0.128), mat="Mat_Gunmetal", bevel=0.003)
    b.add_prism(8, 0.0052, 0.0048, 0.078, center=(0.0, 0.031, 0.134), rot_deg=(90.0, 0.0, 0.0), mat="Mat_WroughtIron")
    b.add_prism(8, 0.0064, 0.0056, 0.009, center=(0.0, 0.031, 0.174), rot_deg=(90.0, 0.0, 0.0), mat="Mat_Gunmetal")

    # 5. Curved Faceted Trigger Guard + Recessed Curved Trigger + Checkered Spur Hammer
    tg_pts = [
        (0.0,  0.007, 0.014),
        (0.0, -0.014, 0.019),
        (0.0, -0.023, 0.034),
        (0.0, -0.022, 0.052),
        (0.0, -0.012, 0.066),
        (0.0,  0.008, 0.070),
    ]
    b.add_tube_path(tg_pts, [0.0040, 0.0038, 0.0036, 0.0036, 0.0038, 0.0042], sides=8,
                    mat="Mat_Gunmetal", scale_xy=(1.25, 0.72))
    trig_pts = [
        (0.0,  0.009, 0.044),
        (0.0, -0.002, 0.040),
        (0.0, -0.012, 0.042),
        (0.0, -0.017, 0.047),
    ]
    b.add_tube_path(trig_pts, [0.0038, 0.0034, 0.0028, 0.0022], sides=6,
                    mat="Mat_Gunmetal", scale_xy=(1.35, 0.70))

    # Sculpted Spur Hammer protruding at rear-top of receiver
    b.add_extruded_poly_yz(
        [(0.044, -0.002), (0.066, -0.015), (0.074, -0.027), (0.069, -0.032),
         (0.062, -0.026), (0.048, -0.012), (0.036, -0.004)],
        -0.0048, 0.0048, mat="Mat_Gunmetal", bevel=0.0012
    )
    # Hammer spur thumb serrations
    for k in range(3):
        b.add_box((0.010, 0.0025, 0.003), center=(0.0, 0.067 + k * 0.0025, -0.019 - k * 0.0035),
                  rot_deg=(30.0, 0.0, 0.0), mat="Mat_WroughtIron")

    return b.build_and_export(os.path.join(out_dir, "FP_Revolver.fbx"))


def build_fp_cigarette(out_dir: str):
    """High-precision slender faceted cigarette (length=0.090m along +Z, filter at z=0, ember at z=0.090)
    with warm cork-paper filter, fine brass band, crisp paper cylinder, irregular ash tip ring,
    and glowing #E60012 faceted ember cone.
    """
    b = FacetedBuilder("FP_Cigarette")

    r = 0.0043
    # 1. Warm cork filter band (z = 0.000 -> 0.024)
    b.add_revolved(
        [(r * 0.94, 0.000), (r, 0.002), (r, 0.023), (r * 1.02, 0.024)],
        sides=12, center=(0.0, 0.0, 0.0), rot_deg=(90.0, 0.0, 0.0), mat="Mat_WarmOchre"
    )
    # Fine brass band ring
    b.add_prism(12, r * 1.03, r * 1.03, 0.0022, center=(0.0, 0.0, 0.0245), rot_deg=(90.0, 0.0, 0.0), mat="Mat_BrassGold")
    # 2. Crisp white faceted paper tube (z = 0.025 -> 0.077)
    b.add_revolved(
        [(r, 0.0255), (r * 0.995, 0.042), (r * 1.005, 0.060), (r * 0.99, 0.077)],
        sides=12, center=(0.0, 0.0, 0.0), rot_deg=(90.0, 0.0, 0.0), mat="Accent_BladeWhite"
    )
    # 3. Crisp tapered charred ash ring (z = 0.077 -> 0.0825)
    b.add_revolved(
        [(r * 1.03, 0.077), (r * 1.05, 0.0795), (r * 0.96, 0.0825)],
        sides=12, center=(0.0, 0.0, 0.0), rot_deg=(90.0, 0.0, 0.0), mat="Mat_ActorCoolSlate"
    )
    # 4. Glowing crimson (#E60012) faceted ember tip + hot gold core
    b.add_revolved(
        [(r * 0.95, 0.0822), (r * 0.86, 0.0855), (r * 0.56, 0.0890), (r * 0.25, 0.0902)],
        sides=12, center=(0.0, 0.0, 0.0), rot_deg=(90.0, 0.0, 0.0), mat="Accent_NurseRed"
    )
    b.add_prism(8, r * 0.36, r * 0.14, 0.0022, center=(0.0, 0.0, 0.0895), rot_deg=(90.0, 0.0, 0.0), mat="Accent_SunGold")

    return b.build_and_export(os.path.join(out_dir, "FP_Cigarette.fbx"))


def build_all_beach_prison_fp(out_dir: str):
    return [
        build_beach_coastal_cliff(out_dir),
        build_beach_ocean_waves(out_dir),
        build_prison_barred_window(out_dir),
        build_prison_iron_cot(out_dir),
        build_prison_stone_door_and_lantern(out_dir),
        _build_fp_hand(out_dir, is_left=True),
        _build_fp_hand(out_dir, is_left=False),
        build_fp_revolver(out_dir),
        build_fp_cigarette(out_dir),
    ]
