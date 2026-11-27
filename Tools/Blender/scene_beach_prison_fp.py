"""Beach, Prison Cell & First-Person Sculpted Hands/Props FBX builders."""

import math
import os
import random
import bmesh
from mathutils import Vector
from scene_common import FacetedBuilder


def _add_fractured_rock_mass(b: FacetedBuilder, center, radii, seed, mat, skew_x=0.0, flat_bottom_y=None):
    """Sculpt an angular multi-strata fractured Mediterranean cliff boulder/spire."""
    rng = random.Random(seed)
    tmp = bmesh.new()
    bmesh.ops.create_icosphere(tmp, subdivisions=2, radius=1.0)
    rx, ry, rz = radii
    cx, cy, cz = center

    for v in tmp.verts:
        p = v.co.copy()
        # Deterministic angular rock facets & stepped horizontal sedimentary strata
        strata = math.sin(p.y * 5.2 + seed) * 0.12
        noise = (
            math.sin(p.x * 3.7 + p.z * 2.9 + seed) * 0.14
            + math.cos(p.y * 4.3 - p.x * 3.1 + seed * 1.7) * 0.12
            + (rng.random() - 0.5) * 0.12
        )
        scale_f = 1.0 + strata + noise
        x = cx + p.x * rx * scale_f + max(0.0, p.y) * skew_x
        y = cy + p.y * ry * scale_f
        z = cz + p.z * rz * scale_f
        if flat_bottom_y is not None and y < flat_bottom_y:
            y = flat_bottom_y
        v.co = Vector((x, y, z))

    b.add_raw_bmesh_unity(tmp, mat=mat)
    tmp.free()


def build_beach_coastal_cliff(out_dir: str):
    """Dramatic multi-strata fractured Mediterranean terracotta & ochre cliff formation
    (width=14m, height=10m, depth=10m, bottom y=0) with overhanging shade rock ledge for the freshwater spring!
    """
    b = FacetedBuilder("Beach_CoastalCliff")

    # Main towering rear-right strata peak (reaches y ~ 10m)
    _add_fractured_rock_mass(b, (1.8, 4.4, 0.8), (4.6, 5.4, 3.8), seed=101, mat="Mat_CoralTerracotta", skew_x=-1.1, flat_bottom_y=0.0)
    # Left-rear jagged ochre crag
    _add_fractured_rock_mass(b, (-3.4, 3.4, 1.4), (3.6, 4.1, 3.4), seed=202, mat="Mat_WarmOchre", skew_x=0.6, flat_bottom_y=0.0)
    # Right dramatic stepped buttress
    _add_fractured_rock_mass(b, (4.4, 2.7, -1.6), (2.8, 3.2, 2.9), seed=303, mat="Mat_CoralTerracotta", skew_x=-0.5, flat_bottom_y=0.0)
    # Deep shaded grotto interior backing rock (dark terracotta)
    _add_fractured_rock_mass(b, (-0.4, 1.8, 2.2), (3.2, 2.4, 2.1), seed=404, mat="Mat_TerracottaDark", flat_bottom_y=0.0)

    # Dramatic overhanging shade rock ledge cantilevering forward over the freshwater spring (-X / -Z)!
    _add_fractured_rock_mass(b, (-1.6, 4.9, -1.4), (3.5, 1.65, 2.8), seed=505, mat="Mat_CoralTerracotta", skew_x=-1.2)
    _add_fractured_rock_mass(b, (-2.8, 4.1, -2.2), (2.4, 1.15, 2.0), seed=606, mat="Mat_WarmOchre", skew_x=-0.7)

    # Foreground angular coastal boulders framing the shaded spring mouth (at y=0)
    _add_fractured_rock_mass(b, (-5.2, 0.9, -2.5), (1.7, 1.1, 1.5), seed=707, mat="Mat_CoralTerracotta", flat_bottom_y=0.0)
    _add_fractured_rock_mass(b, ( 3.1, 1.0, -3.4), (1.9, 1.2, 1.5), seed=808, mat="Mat_WarmOchre", flat_bottom_y=0.0)
    _add_fractured_rock_mass(b, (-4.2, 0.55, -0.4), (1.2, 0.72, 1.1), seed=909, mat="Mat_TerracottaDark", flat_bottom_y=0.0)

    return b.build_and_export(os.path.join(out_dir, "Beach_CoastalCliff.fbx"))


def build_beach_ocean_waves(out_dir: str):
    """Sculpted 3D rolling faceted wave bank (24m along X x 36m along Z)
    with curling turquoise wave troughs (Mat_TurquoiseSea, Mat_DeepOcean)
    and raised white foam crest ridges (Accent_BladeWhite).
    """
    b = FacetedBuilder("Beach_OceanWaves")

    W = 24.0   # X: -12 (deep sea) -> +12 (shoreline)
    L = 36.0   # Z: -18 -> +18
    nx = 20
    nz = 24

    # Build faceted wave surface with 3 rolling diagonal Mediterranean swells curling toward +X shore
    grid_pts = []
    for ix in range(nx + 1):
        u = ix / nx  # 0 (deep) -> 1 (shore)
        x = -W * 0.5 + u * W
        row = []
        for iz in range(nz + 1):
            v = iz / nz
            z = -L * 0.5 + v * L
            # Diagonal wave phase
            phase = x * 0.72 + z * 0.14
            # Sharp asymmetric curling wave crests + choppy secondary facets
            s1 = math.sin(phase)
            swell = (0.5 + 0.5 * s1) ** 1.65 * (1.35 - 0.55 * u)
            chop = math.sin(x * 1.6 - z * 0.85) * 0.18 + math.cos(z * 0.55 + x * 0.4) * 0.14
            # Curl peak slightly toward shore (+X)
            x_curl = x + max(0.0, s1) * 0.48 * (1.0 - 0.4 * u)
            y = max(0.0, swell + chop)
            row.append((x_curl, y, z, u, swell))
        grid_pts.append(row)

    # Populate turquoise, deep-ocean & foam crest triangles with guaranteed UPWARD (+Y) winding!
    tmp_turq = bmesh.new()
    tmp_deep = bmesh.new()
    tmp_foam = bmesh.new()

    def _add_upward_tri(bm_target, p0, p1, p2):
        # Ensure normal points toward +Y in Unity space: (p1-p0) x (p2-p0) has positive Y!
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
                if avg_y > 1.06 or avg_u > 0.91:
                    target = tmp_foam
                elif avg_u < 0.34 and avg_y < 0.58:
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

    # Add 3 continuous sculpted curling jagged white foam crest ribbons along the wave swells!
    for crest_idx, (crest_x, h_peak, y_base) in enumerate(((-6.0, 0.72, 0.88), (2.5, 0.62, 0.72), (9.8, 0.24, 0.14))):
        rings = []
        n_steps = 22
        for s in range(n_steps + 1):
            t = s / n_steps
            z = -17.5 + t * 35.0
            # Follow the diagonal wave ridge cleanly with organic jagged crest height
            x_ridge = crest_x - z * 0.194 + math.sin(z * 0.45 + crest_idx * 1.7) * 0.38
            x_ridge = max(-11.4, min(11.6, x_ridge))
            jag = 0.65 + 0.55 * abs(math.sin(z * 0.92 + crest_idx * 2.1))
            ch = h_peak * jag
            # Asymmetric curling wave crest triangular-quad cross section!
            rings.append([
                (x_ridge - 0.55, y_base - 0.08, z),
                (x_ridge + 0.52, y_base - 0.04, z),
                (x_ridge + 0.72, y_base + ch * 0.65, z),
                (x_ridge + 0.18, y_base + ch, z),
            ])
        b.add_loft(rings, mat="Accent_BladeWhite", cap_start=True, cap_end=True)

    return b.build_and_export(os.path.join(out_dir, "Beach_OceanWaves.fbx"))


def build_prison_barred_window(out_dir: str):
    """Beveled stone window casement (width=2.4m, height=1.6m, bottom y=0)
    with heavy riveted vertical & horizontal iron bars (Mat_WroughtIron, Mat_PrisonStone).
    """
    b = FacetedBuilder("Prison_BarredWindow")

    W = 2.40
    H = 1.60
    D = 0.44
    hw = W * 0.5  # 1.20
    frame_t = 0.20

    # 1. Beveled Cut-Stone Casement Surround (ashlar blocks: sill, lintel, left & right jamb blocks)
    # Projecting weathered stone sill at bottom (y = 0 -> 0.18)
    b.add_box_bounds(-hw - 0.06, hw + 0.06, 0.0, 0.18, -D * 0.5 - 0.04, D * 0.5 + 0.04,
                     mat="Mat_PrisonStone", bevel=0.018)
    # Heavy stone lintel with central trapezoidal keystone (y = H - 0.22 -> H)
    b.add_box_bounds(-hw - 0.04, hw + 0.04, H - 0.22, H, -D * 0.5, D * 0.5,
                     mat="Mat_PrisonStone", bevel=0.018)
    b.add_box((0.36, 0.28, D + 0.06), center=(0.0, H - 0.10, 0.0), mat="Mat_PrisonStone", bevel=0.016)
    # Segmented stone jamb blocks on left & right
    for side in (-1.0, 1.0):
        jx0 = -hw if side < 0 else hw - frame_t
        jx1 = -hw + frame_t if side < 0 else hw
        for i in range(4):
            by0 = 0.18 + i * ((H - 0.40) / 4.0)
            by1 = by0 + ((H - 0.40) / 4.0) - 0.008
            b.add_box_bounds(jx0, jx1, by0, by1, -D * 0.5, D * 0.5, mat="Mat_PrisonStone", bevel=0.014)

    # 2. Heavy Riveted Vertical & Horizontal Wrought-Iron Bars (Mat_WroughtIron)
    # 7 Vertical octagonal iron bars embedded in sill & lintel
    bar_xs = [-0.84 + i * 0.28 for i in range(7)]
    bar_ys = [0.56, 1.04]
    for bx in bar_xs:
        b.add_prism(8, 0.024, 0.024, H - 0.34, center=(bx, H * 0.5 - 0.02, 0.0), mat="Mat_WroughtIron")
        # Iron anchor sockets at top & bottom
        b.add_box((0.075, 0.045, 0.075), center=(bx, 0.19, 0.0), mat="Mat_WroughtIron", bevel=0.005)
        b.add_box((0.075, 0.045, 0.075), center=(bx, H - 0.23, 0.0), mat="Mat_WroughtIron", bevel=0.005)

    # 2 Heavy flat-bar horizontal crossbars with riveted collar bands at every intersection!
    for hy in bar_ys:
        b.add_box((W - 2.0 * frame_t + 0.08, 0.058, 0.036), center=(0.0, hy, 0.0),
                  mat="Mat_WroughtIron", bevel=0.006)
        for bx in bar_xs:
            # Riveted iron collar & front/back rivet studs
            b.add_box((0.068, 0.072, 0.064), center=(bx, hy, 0.0), mat="Mat_WroughtIron", bevel=0.006)
            for sz in (-0.036, 0.036):
                b.add_prism(6, 0.014, 0.011, 0.016, center=(bx, hy, sz), rot_deg=(90.0, 0.0, 0.0),
                            mat="Mat_WroughtIron")

    return b.build_and_export(os.path.join(out_dir, "Prison_BarredWindow.fbx"))


def build_prison_iron_cot(out_dir: str):
    """Detailed wrought-iron prison cot (width=0.95m, length=2.05m, bottom y=0, headboard at -Z)
    with curved iron headboard bars, slatted frame, sculpted folded blanket & pillow (Mat_ActorCoolWhite).
    """
    b = FacetedBuilder("Prison_IronCot")

    W = 0.95
    L = 2.05
    hw = W * 0.5   # 0.475
    hl = L * 0.5   # 1.025
    frame_y = 0.40

    # 1. Curved Tubular Wrought-Iron Headboard (-Z) & Footboard (+Z) Arches + Spindles
    for z_end, top_h in ((-hl + 0.03, 0.94), (hl - 0.03, 0.70)):
        # Continuous curved arch hoop from left foot -> up -> arch over top -> down to right foot
        hoop_pts = [
            (-hw + 0.03, 0.00, z_end),
            (-hw + 0.03, top_h - 0.14, z_end),
            (-hw + 0.12, top_h - 0.03, z_end),
            ( 0.00,      top_h,        z_end),
            ( hw - 0.12, top_h - 0.03, z_end),
            ( hw - 0.03, top_h - 0.14, z_end),
            ( hw - 0.03, 0.00, z_end),
        ]
        b.add_tube_path(hoop_pts, 0.022, sides=8, mat="Mat_WroughtIron")
        # Foot pads resting flat at y=0
        for sx in (-1.0, 1.0):
            b.add_prism(8, 0.032, 0.028, 0.024, center=(sx * (hw - 0.03), 0.012, z_end), mat="Mat_WroughtIron")
        # Horizontal tie bars & 5 vertical iron spindles
        b.add_strut((-hw + 0.04, frame_y, z_end), (hw - 0.04, frame_y, z_end), radius=0.018, sides=6, mat="Mat_WroughtIron")
        b.add_strut((-hw + 0.04, top_h - 0.16, z_end), (hw - 0.04, top_h - 0.16, z_end), radius=0.014, sides=6, mat="Mat_WroughtIron")
        for i in range(5):
            sx = -0.32 + i * 0.16
            b.add_strut((sx, frame_y, z_end), (sx, top_h - 0.03 - abs(sx) * 0.08, z_end),
                        radius=0.011, sides=6, mat="Mat_WroughtIron")

    # 2. Riveted Angle-Iron Side Rails + Slatted Bed Deck (y = 0.40m)
    for sx in (-1.0, 1.0):
        b.add_box((0.045, 0.068, L - 0.06), center=(sx * (hw - 0.03), frame_y, 0.0),
                  mat="Mat_WroughtIron", bevel=0.005)
    # 9 iron cross slats supporting mattress
    for i in range(9):
        sz = -0.80 + i * 0.20
        b.add_box((W - 0.10, 0.022, 0.055), center=(0.0, frame_y - 0.01, sz), mat="Mat_WroughtIron")

    # 3. Sculpted Faceted Mattress + Folded Blanket + Contoured Pillow (Mat_ActorCoolWhite / Mat_ActorCoolSlate)
    # Mattress (slightly rumpled faceted top!)
    b.add_box((W - 0.10, 0.14, L - 0.12), center=(0.0, frame_y + 0.09, 0.0),
              mat="Mat_ActorCoolWhite", bevel=0.028, segments=2)

    # Folded coarse wool blanket draped across the lower two-thirds of the cot (z = -0.15 -> +0.96)
    b.add_box((W - 0.06, 0.065, 1.08), center=(0.0, frame_y + 0.175, 0.40),
              mat="Mat_ActorCoolSlate", bevel=0.020, segments=2)
    # Turned-back blanket fold cuff near center
    b.add_box((W - 0.05, 0.055, 0.22), center=(0.0, frame_y + 0.205, -0.06),
              rot_deg=(4.0, 0.0, 0.0), mat="Mat_ActorCoolWhite", bevel=0.018, segments=2)
    # Blanket edge hanging slightly down over right (+X) rail
    b.add_box((0.042, 0.20, 0.98), center=(hw - 0.02, frame_y + 0.08, 0.42),
              rot_deg=(0.0, 0.0, 6.0), mat="Mat_ActorCoolSlate", bevel=0.012)

    # Contoured faceted pillow leaning softly against headboard (-Z)
    b.add_box((0.58, 0.13, 0.34), center=(0.0, frame_y + 0.22, -0.74),
              rot_deg=(14.0, 0.0, 0.0), mat="Mat_ActorCoolWhite", bevel=0.042, segments=2)

    return b.build_and_export(os.path.join(out_dir, "Prison_IronCot.fbx"))


def _build_fp_hand(out_dir: str, is_left: bool):
    """Elegant, slender sculpted faceted first-person forearm + shirt cuff (Mat_ActorCoolSlate)
    + anatomical contoured hand with beveled knuckles, articulated gently curved fingers & opposable thumb
    (Mat_ActorCoolWhite), wrist pivot at (0,0,0), extending forward along +Z (~0.185m), palm tilted slightly inward!
    """
    name = "FP_LeftHand" if is_left else "FP_RightHand"
    b = FacetedBuilder(name)

    # In Unity space (+X right, +Y up, +Z forward):
    # - Left Hand: thumb is on the RIGHT/INWARD side (+X), pinky on outer side (-X).
    # - Right Hand: thumb is on the LEFT/INWARD side (-X), pinky on outer side (+X).
    inward = 1.0 if is_left else -1.0
    # Slight natural inward palm roll (thumb edges tilt subtly upward)
    roll = math.radians(-16.0 if is_left else 16.0)
    cr, sr = math.cos(roll), math.sin(roll)

    def _rot_roll(p):
        x, y, z = p
        return (x * cr - y * sr, x * sr + y * cr, z)

    def _oval_ring(cx, cy, z, rx, ry, sides=8):
        pts = []
        for i in range(sides):
            a = 2.0 * math.pi * i / sides
            pts.append(_rot_roll((cx + math.cos(a) * rx, cy + math.sin(a) * ry, z)))
        return pts

    # 1. Slender Forearm + Tailored Crisp Shirt Cuff extending back along -Z (z = -0.24 -> -0.008)
    cuff_rings = [
        _oval_ring(0.0, -0.008, -0.240, 0.042, 0.036, 8),
        _oval_ring(0.0, -0.006, -0.140, 0.039, 0.033, 8),
        _oval_ring(0.0, -0.004, -0.068, 0.037, 0.030, 8),
        # Crisp projecting shirt cuff flare
        _oval_ring(0.0, -0.002, -0.064, 0.041, 0.033, 8),
        _oval_ring(0.0,  0.000, -0.010, 0.039, 0.031, 8),
    ]
    b.add_loft(cuff_rings, mat="Mat_ActorCoolSlate", cap_start=True, cap_end=True)
    # Subtle cufflink facet on outer wrist edge
    cl_p = _rot_roll((-inward * 0.041, -0.004, -0.032))
    b.add_box((0.008, 0.010, 0.012), center=cl_p, mat="Mat_ActorCoolWhite", bevel=0.002)

    # 2. Anatomical Contoured Wrist & Metacarpal Palm (z = -0.015 -> +0.098m)
    # Sculpted 5-station palm with wider knuckle ridge, arched dorsum, and contoured thenar thumb pad!
    def _palm_ring(z, w_in, w_out, y_top, y_bot, thumb_pad=0.0):
        # 8-vertex anatomical palm cross section
        raw = [
            ( inward * w_in,         y_bot * 0.4 + thumb_pad * 0.3, z),
            ( inward * w_in * 0.6,   y_top * 0.92, z),
            ( 0.0,                   y_top,        z),
            (-inward * w_out * 0.65, y_top * 0.88, z),
            (-inward * w_out,        y_bot * 0.35, z),
            (-inward * w_out * 0.65, y_bot * 0.85, z),
            ( 0.0,                   y_bot * 0.78, z),
            ( inward * w_in * 0.55,  y_bot - thumb_pad, z),
        ]
        # Ensure consistent CCW order regardless of inward sign
        if inward < 0:
            raw = list(reversed(raw))
        return [_rot_roll(p) for p in raw]

    palm_rings = [
        _palm_ring(-0.018, 0.030, 0.030, 0.016, -0.017, 0.000),  # wrist joint tucked inside cuff
        _palm_ring( 0.006, 0.034, 0.032, 0.017, -0.018, 0.004),  # carpal heel
        _palm_ring( 0.038, 0.044, 0.037, 0.018, -0.018, 0.010),  # mid-palm + thenar eminence
        _palm_ring( 0.074, 0.043, 0.040, 0.017, -0.014, 0.003),  # distal palm
        _palm_ring( 0.096, 0.039, 0.037, 0.015, -0.011, 0.000),  # MCP knuckle ridge
    ]
    b.add_loft(palm_rings, mat="Mat_ActorCoolWhite", cap_start=True, cap_end=True)

    # 3. Four Articulated Gently Curved 3-Phalanx Fingers (Index, Middle, Ring, Pinky)
    # Positioned across MCP knuckle ridge, gracefully arched downward like concept_street_hub_v2 & beach!
    finger_specs = [
        # (x_local_inward_mult, z_base, lengths=(p1,p2,p3), base_r, yaw_splay_deg, curl_degs=(c1,c2,c3))
        ( 0.028, 0.093, (0.036, 0.026, 0.020), 0.0096,  6.0, (14.0, 22.0, 20.0)),  # Index
        ( 0.009, 0.097, (0.040, 0.029, 0.021), 0.0098,  1.5, (16.0, 24.0, 22.0)),  # Middle (tip ~0.184m!)
        (-0.010, 0.094, (0.036, 0.026, 0.019), 0.0092, -3.0, (20.0, 26.0, 24.0)),  # Ring
        (-0.028, 0.088, (0.029, 0.021, 0.016), 0.0080, -8.5, (24.0, 28.0, 24.0)),  # Pinky
    ]

    for x_off, z_base, (l1, l2, l3), r0, splay_deg, (c1, c2, c3) in finger_specs:
        base_pt = Vector((inward * x_off, 0.003, z_base))
        # Prominent beveled MCP knuckle facet at base
        kn_pt = _rot_roll((base_pt.x, base_pt.y + 0.006, base_pt.z - 0.003))
        b.add_prism(6, r0 * 1.15, r0 * 0.92, 0.012, center=kn_pt, mat="Mat_ActorCoolWhite")

        # Build 3 phalanx segments following natural finger curl
        yaw = math.radians(inward * splay_deg)
        cur_p = base_pt
        cur_pitch = 0.0
        pts = [cur_p]
        rads = [r0]
        for seg_idx, (seg_l, d_pitch, r_scale) in enumerate((
            (l1, c1, 0.86),
            (l2, c2, 0.74),
            (l3, c3, 0.56),
        )):
            cur_pitch += math.radians(d_pitch)
            dy = -math.sin(cur_pitch) * seg_l
            horiz = math.cos(cur_pitch) * seg_l
            dx = math.sin(yaw) * horiz
            dz = math.cos(yaw) * horiz
            cur_p = cur_p + Vector((dx, dy, dz))
            pts.append(cur_p)
            rads.append(r0 * r_scale)

        rolled_pts = [_rot_roll((p.x, p.y, p.z)) for p in pts]
        b.add_tube_path(rolled_pts, rads, sides=6, mat="Mat_ActorCoolWhite")

    # 4. Opposable Sculpted 2-Segment Thumb on INWARD side (+X for Left, -X for Right)
    thumb_pts = [
        _rot_roll((inward * 0.036, -0.010, 0.028)),  # CMC base
        _rot_roll((inward * 0.056, -0.014, 0.062)),  # MCP joint
        _rot_roll((inward * 0.064, -0.010, 0.096)),  # IP joint
        _rot_roll((inward * 0.054, -0.008, 0.122)),  # thumb tip curving slightly inward
    ]
    b.add_tube_path(thumb_pts, [0.0145, 0.0125, 0.0105, 0.0078], sides=6, mat="Mat_ActorCoolWhite")

    return b.build_and_export(os.path.join(out_dir, f"{name}.fbx"))


def build_fp_revolver(out_dir: str):
    """Medium-high detail vintage 1940s faceted revolver
    (fluted 6-shot cylinder, hexagonal barrel, top sight blade, trigger guard, curved trigger,
    hammer spur in Mat_Gunmetal, checkered walnut grip scales in Mat_RevolverGrip,
    length ~0.22m, grip origin at (0,0,0) pointing +Z).
    """
    b = FacetedBuilder("FP_Revolver")

    # 1. Ergonomic Swept Walnut Grip Scales + Gunmetal Backstrap & Buttcap (origin (0,0,0) at upper palm grip!)
    # Grip extends down-and-back from (0, 0.01, -0.01) to (0, -0.075, -0.052)
    grip_rings = [
        [(-0.015,  0.014, -0.014), ( 0.015,  0.014, -0.014), ( 0.014,  0.014,  0.014), (-0.014,  0.014,  0.014)],
        [(-0.017, -0.022, -0.032), ( 0.017, -0.022, -0.032), ( 0.015, -0.022,  0.004), (-0.015, -0.022,  0.004)],
        [(-0.018, -0.058, -0.052), ( 0.018, -0.058, -0.052), ( 0.016, -0.058, -0.010), (-0.016, -0.058, -0.010)],
        [(-0.016, -0.078, -0.058), ( 0.016, -0.078, -0.058), ( 0.014, -0.078, -0.016), (-0.014, -0.078, -0.016)],
    ]
    b.add_loft(grip_rings, mat="Mat_RevolverGrip", cap_start=True, cap_end=True)

    # Faceted diamond checkering ridges on left & right grip scales + brass grip medallion
    for sx in (-1.0, 1.0):
        b.add_box((0.005, 0.052, 0.024), center=(sx * 0.016, -0.036, -0.022), rot_deg=(24.0, 0.0, 0.0),
                  mat="Mat_RevolverGrip", bevel=0.002)
        b.add_prism(6, 0.0045, 0.0045, 0.005, center=(sx * 0.018, -0.016, -0.014), rot_deg=(0.0, 0.0, 90.0),
                    mat="Mat_BrassGold")

    # Gunmetal grip frame spine (backstrap + buttcap)
    b.add_strut((0.0, 0.016, -0.015), (0.0, -0.076, -0.057), radius=0.009, sides=6, mat="Mat_Gunmetal")
    b.add_box((0.028, 0.010, 0.042), center=(0.0, -0.080, -0.037), rot_deg=(12.0, 0.0, 0.0),
              mat="Mat_Gunmetal", bevel=0.003)

    # 2. Main Revolver Receiver Frame (top strap, recoil shield, crane under cylinder)
    # Rear receiver & recoil shield
    b.add_box((0.028, 0.044, 0.036), center=(0.0, 0.032, 0.006), mat="Mat_Gunmetal", bevel=0.004)
    # Top strap over cylinder (z = 0.015 -> 0.078, y = 0.056)
    b.add_box((0.022, 0.012, 0.068), center=(0.0, 0.056, 0.046), mat="Mat_Gunmetal", bevel=0.003)
    # Lower frame crane bar under cylinder
    b.add_box((0.024, 0.016, 0.072), center=(0.0, 0.010, 0.048), mat="Mat_Gunmetal", bevel=0.003)
    # Forward frame lug joining barrel
    b.add_box((0.026, 0.044, 0.022), center=(0.0, 0.036, 0.082), mat="Mat_Gunmetal", bevel=0.004)
    # Rear sight notch wings
    for sx in (-0.008, 0.008):
        b.add_box((0.005, 0.007, 0.012), center=(sx, 0.064, 0.014), mat="Mat_Gunmetal", bevel=0.001)

    # 3. Fluted 6-Shot Revolving Cylinder (z = 0.024 -> 0.072, centered at y = 0.035)
    # Sculpted 12-vertex star-fluted profile so the 6 concave cylinder flutes read crisply in faceted shading!
    cyl_z0, cyl_z1 = 0.024, 0.072
    cyl_cy = 0.035
    r_outer = 0.0225
    r_flute = 0.0185
    cyl_rings = []
    for z_pos, flute_depth in ((cyl_z0, 0.0), (cyl_z0 + 0.006, 1.0), (cyl_z1 - 0.006, 1.0), (cyl_z1, 0.0)):
        ring = []
        for i in range(12):
            a = 2.0 * math.pi * i / 12.0 + math.pi / 12.0
            r = r_outer if (i % 2 == 0) else (r_outer - (r_outer - r_flute) * flute_depth)
            ring.append((math.cos(a) * r, cyl_cy + math.sin(a) * r, z_pos))
        cyl_rings.append(ring)
    b.add_loft(cyl_rings, mat="Mat_Gunmetal", cap_start=True, cap_end=True)

    # 4. Heavy Hexagonal Barrel + Ventilated Top Rib + Under-Barrel Ejector Shroud + Front Sight Blade!
    # Hexagonal barrel extending from z = 0.086 -> 0.172 (total revolver length ~0.23m from grip butt to muzzle!)
    b.add_prism(6, 0.0135, 0.0115, 0.092, center=(0.0, 0.048, 0.132), rot_deg=(90.0, 0.0, 0.0),
                mat="Mat_Gunmetal", bevel=0.002)
    # Top sight rib along barrel
    b.add_box((0.008, 0.007, 0.090), center=(0.0, 0.059, 0.130), mat="Mat_Gunmetal", bevel=0.0015)
    # Ramped front sight blade near muzzle
    b.add_extruded_poly_yz(
        [(0.061, 0.150), (0.073, 0.170), (0.073, 0.175), (0.061, 0.175)],
        -0.0025, 0.0025, mat="Mat_Gunmetal"
    )
    # Under-barrel ejector rod housing & rod
    b.add_prism(6, 0.0065, 0.0055, 0.072, center=(0.0, 0.032, 0.122), rot_deg=(90.0, 0.0, 0.0),
                mat="Mat_Gunmetal")
    # Dark recessed muzzle bore accent
    b.add_prism(6, 0.0055, 0.0055, 0.004, center=(0.0, 0.048, 0.178), rot_deg=(90.0, 0.0, 0.0),
                mat="Mat_WroughtIron")

    # 5. Curved Trigger Guard Loop + Curved Trigger + Sculpted Hammer Spur
    tg_pts = [
        (0.0,  0.006, 0.014),
        (0.0, -0.018, 0.022),
        (0.0, -0.022, 0.044),
        (0.0, -0.014, 0.064),
        (0.0,  0.008, 0.068),
    ]
    b.add_tube_path(tg_pts, 0.0038, sides=6, mat="Mat_Gunmetal")
    # Curved trigger inside guard
    trig_pts = [
        (0.0,  0.008, 0.044),
        (0.0, -0.004, 0.040),
        (0.0, -0.014, 0.044),
    ]
    b.add_tube_path(trig_pts, [0.0035, 0.0030, 0.0024], sides=5, mat="Mat_Gunmetal")

    # Sculpted hammer spur protruding at rear-top of frame
    b.add_extruded_poly_yz(
        [(0.044, -0.002), (0.066, -0.016), (0.071, -0.026), (0.064, -0.028), (0.050, -0.012), (0.038, -0.004)],
        -0.0045, 0.0045, mat="Mat_Gunmetal", bevel=0.001
    )

    return b.build_and_export(os.path.join(out_dir, "FP_Revolver.fbx"))


def build_fp_cigarette(out_dir: str):
    """Crisp faceted cigarette (length=0.09m along +Z, filter butt at z=0, glowing ember at z=0.09m)
    with filter band (Mat_WarmOchre), paper tube (Accent_BladeWhite), ash ring & glowing ember tip (Accent_NurseRed).
    """
    b = FacetedBuilder("FP_Cigarette")

    r = 0.0044
    # 1. Cork filter band (z = 0.000 -> 0.024)
    b.add_prism(8, r, r, 0.024, center=(0.0, 0.0, 0.012), rot_deg=(90.0, 0.0, 0.0), mat="Mat_WarmOchre")
    # Thin brass/gold cigarette band ring
    b.add_prism(8, r * 1.03, r * 1.03, 0.0025, center=(0.0, 0.0, 0.0245), rot_deg=(90.0, 0.0, 0.0), mat="Mat_BrassGold")
    # 2. Crisp white faceted paper tube (z = 0.025 -> 0.078)
    b.add_prism(8, r, r, 0.053, center=(0.0, 0.0, 0.0515), rot_deg=(90.0, 0.0, 0.0), mat="Accent_BladeWhite")
    # 3. Thin charred ash band (z = 0.078 -> 0.082)
    b.add_prism(8, r * 1.02, r * 0.96, 0.004, center=(0.0, 0.0, 0.080), rot_deg=(90.0, 0.0, 0.0), mat="Mat_ActorCoolSlate")
    # 4. Glowing tapered faceted ember tip (z = 0.082 -> 0.090)
    b.add_prism(8, r * 0.96, r * 0.58, 0.008, center=(0.0, 0.0, 0.086), rot_deg=(90.0, 0.0, 0.0), mat="Accent_NurseRed")

    return b.build_and_export(os.path.join(out_dir, "FP_Cigarette.fbx"))


def build_all_beach_prison_fp(out_dir: str):
    return [
        build_beach_coastal_cliff(out_dir),
        build_beach_ocean_waves(out_dir),
        build_prison_barred_window(out_dir),
        build_prison_iron_cot(out_dir),
        _build_fp_hand(out_dir, is_left=True),
        _build_fp_hand(out_dir, is_left=False),
        build_fp_revolver(out_dir),
        build_fp_cigarette(out_dir),
    ]
