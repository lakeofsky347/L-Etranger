"""
All 18 High-Precision Planar-Sculpted Character Builders for Outstander V4.
Faithfully matches the user-approved concept art:
  - concept_characters_v2 (Nurse, Marie, Raymond, Salamano + Whippet/Greyhound, Prosecutor)
  - concept_courtroom_v2_final (Prosecutor accusing, Judge, RobotWoman canary bowler, Nurse, Jurors)
  - concept_vigil_room_v2 (Caretaker canary coffee cup, Nurse red bandage, Perez cobalt handkerchief)

Every character exports the exact canonical FBX hierarchy:
  - Body              (mesh at 0,0,0; feet at y=0.00m; seated pelvis underside at y=0.46m; facing Unity +Z)
  - HeadGroup         (mesh pivoted at neck base for Marionette head jerks)
      └── HeadAnchor  (empty at crown of head/hat for silver marionette string)
  - RightArmGroup     (mesh pivoted at right shoulder for Prosecutor accusing / Judge gavel)
      └── RightWristAnchor (empty at right wrist)
  - LeftWristAnchor   (empty at left wrist)
"""

import math
from mathutils import Vector, Matrix
from char_sculpt import (
    SculptMesh,
    anatomical_ring,
    build_chiseled_head,
    build_sculpted_hand,
    build_sculpted_shoe,
    build_standing_legs,
    build_seated_legs,
    build_torso_core,
    build_arm_chain,
    build_tailored_collar_and_lapels,
    build_pleated_skirt_or_robe,
    create_empty,
)

WHITE = "Mat_ActorCoolWhite"
SLATE = "Mat_ActorCoolSlate"


# ==============================================================================
# SHARED HIGH-PRECISION ACCESSORY & GARMENT SCULPTING HELPERS
# ==============================================================================

def _add_nurse_cap_and_bandage(head_mesh, xf, scale=1.0):
    """
    Starched vintage 1940s sculpted nurse cap (folded crown brim + winged sides)
    + thick multi-layered horizontal PURE TRUE RED (#E60012) bandage wrapped across
    upper face/eyes with overlapping gauze fold ridges & back knot tails!
    """
    s = scale

    # 1) Starched Nurse Cap perched cleanly on upper crown (matching concept_characters_v2!)
    cap_slices = [
        # (y, cz, rx, rz, front_pinch)
        (0.244, -0.014, 0.072, 0.062, 0.08),
        (0.268, -0.018, 0.084, 0.058, 0.06),
        (0.296, -0.024, 0.092, 0.052, 0.04),
        (0.326, -0.030, 0.088, 0.044, 0.04),
        (0.350, -0.036, 0.070, 0.034, 0.04),
        (0.362, -0.039, 0.044, 0.020, 0.02),
    ]
    cap_rings = []
    for y, cz, rx, rz, fp in cap_slices:
        r = anatomical_ring(0.0, y * s, cz * s, rx * s, rz * s, n=16,
                            front_pinch=fp, back_flat=0.22)
        cap_rings.append([xf(p) for p in r])
    head_mesh.add_loft(cap_rings, WHITE, cap_start=True, cap_end=True)

    # Crisp folded turned-up front cuff band & winged side corners on nurse cap
    brim_pts = []
    brim_nrms = []
    for k in range(9):
        u = -1.0 + 2.0 * (k / 8.0)  # -1 (left wing) .. +1 (right wing)
        ang = u * math.radians(78.0)
        bx = math.sin(ang) * 0.094 * s
        bz = (-0.016 + math.cos(ang) * 0.072) * s
        by = (0.278 + (1.0 - u * u) * 0.012) * s
        brim_pts.append(xf((bx, by, bz)))
        brim_nrms.append(xf((math.sin(ang), 0.15, math.cos(ang))) - xf((0.0, 0.0, 0.0)))
    brim_w = [0.034 * s, 0.040 * s, 0.044 * s, 0.046 * s, 0.048 * s, 0.046 * s, 0.044 * s, 0.040 * s, 0.034 * s]
    head_mesh.add_cloth_strip(brim_pts, brim_nrms, brim_w, 0.014 * s, WHITE, bevel=0.22)

    # 2) Thick multi-layered folded PURE TRUE RED (#E60012) horizontal facial bandage!
    # 3 distinct overlapping cloth wrap bands for genuine folded gauze depth & ridge shadows
    wrap_layers = [
        # (y_bot, y_mid, y_top, rad_boost, tilt_deg)
        (0.160, 0.174, 0.188, 1.01,  2.2),
        (0.182, 0.197, 0.212, 1.04, -1.8),
        (0.204, 0.217, 0.230, 1.02,  1.6),
    ]
    for yb, ym, yt, rb, tilt in wrap_layers:
        b_rings = []
        for y, r_mul in ((yb, 0.985), (ym, 1.015), (yt, 0.985)):
            r = anatomical_ring(
                0.0, y * s, 0.009 * s,
                0.080 * s * rb * r_mul, 0.102 * s * rb * r_mul,
                n=18, front_pinch=0.07, back_flat=0.04,
                crease_front=0.008 * s, pitch_deg=tilt
            )
            b_rings.append([xf(p) for p in r])
        head_mesh.add_loft(b_rings, "Accent_NurseRed", cap_start=True, cap_end=True)

    # Folded bandage knot & two sculpted trailing cloth tails tucked at back-left of head
    knot_c = xf((-0.026 * s, 0.192 * s, -0.100 * s))
    head_mesh.add_beveled_box(knot_c, (0.036 * s, 0.036 * s, 0.026 * s), "Accent_NurseRed", bevel=0.24)
    for side_t, dy_t, dz_t in ((-0.020, -0.076, -0.026), (0.016, -0.058, -0.022)):
        t_pts = [
            xf((-0.024 * s, 0.188 * s, -0.104 * s)),
            xf((-0.024 * s + side_t * 0.45 * s, 0.188 * s + dy_t * 0.35 * s, -0.104 * s + dz_t * 0.55 * s)),
            xf((-0.024 * s + side_t * 0.95 * s, 0.188 * s + dy_t * 0.72 * s, -0.104 * s + dz_t * 0.90 * s)),
            xf((-0.024 * s + side_t * 1.45 * s, 0.188 * s + dy_t * s,        -0.104 * s + dz_t * s)),
        ]
        nrm = xf((side_t * 4.0, -0.2, -1.0)) - xf((0.0, 0.0, 0.0))
        head_mesh.add_cloth_strip(
            t_pts, nrm, [0.024 * s, 0.022 * s, 0.018 * s, 0.012 * s],
            0.008 * s, "Accent_NurseRed", bevel=0.20
        )


def _add_marie_wavy_bob(head_mesh, xf, scale=1.0):
    """
    High-precision sculpted 1940s wavy faceted bob hair framing Marie's chiseled head
    (faithfully matching concept_characters_v2: side-parted crown, sweeping forehead wave,
    layered cheek waves curling softly around ears & nape!).
    """
    s = scale

    # 1) Sculpted main bob volume hugging cranium/back/sides (open cleanly at face!)
    bob_levels = [
        # (y, cz, rx, rz, wave_shift_x, front_pull)
        (0.108, -0.034, 0.068, 0.076,  0.000, 0.68),  # nape bob curl tuck
        (0.132, -0.028, 0.088, 0.094,  0.002, 0.62),  # lower cheek wave swell
        (0.158, -0.022, 0.096, 0.103, -0.002, 0.56),  # mid cheek bob fullness
        (0.184, -0.016, 0.092, 0.105,  0.003, 0.48),  # subtle finger-wave tuck
        (0.212, -0.012, 0.099, 0.111, -0.002, 0.36),  # temple wave crest!
        (0.240, -0.010, 0.095, 0.111,  0.002, 0.18),  # upper brow wave
        (0.268, -0.010, 0.085, 0.104,  0.001, 0.02),  # parted crown swell
        (0.292, -0.011, 0.064, 0.082,  0.000, -0.15), # upper crown
        (0.310, -0.012, 0.036, 0.048,  0.000, -0.25), # crown ridge
        (0.318, -0.012, 0.016, 0.022,  0.000, -0.30), # apex
    ]
    rings = []
    n = 18
    for y, cz, rx, rz, wx, fpull in bob_levels:
        ring = []
        for k in range(n):
            ang = 2.0 * math.pi * k / n
            ca, sa = math.cos(ang), math.sin(ang)
            r_x = rx * s
            r_z = rz * s
            # Sculpt subtle vertical hair wave facets along sides/back
            wave_mod = 1.0 + 0.035 * math.cos(5.0 * ang + y * 24.0)
            r_x *= wave_mod
            r_z *= wave_mod
            if sa > 0.18 and fpull > 0.0:
                # Pull front smoothly behind cheekbones so chiseled face plane reads crisply!
                r_z *= (1.0 - 0.54 * fpull * (sa ** 1.15))
            # Subtle side parting crease on upper left crown (+X is right, -X is left)
            part_dip = 0.0
            if y > 0.25 and abs(ca + 0.42) < 0.22 and sa > -0.3:
                part_dip = -0.009 * s * (1.0 - abs(ca + 0.42) / 0.22)
            lx = wx * s + ca * r_x
            lz = cz * s + sa * r_z
            ring.append(xf((lx, y * s + part_dip, lz)))
        rings.append(ring)
    head_mesh.add_loft(rings, WHITE, cap_start=True, cap_end=True)

    # 2) Iconic sweeping asymmetric 1940s sculpted wave lock across forehead & right cheek
    wave_r = [
        xf((-0.056 * s, 0.268 * s,  0.068 * s)),
        xf((-0.014 * s, 0.266 * s,  0.098 * s)),
        xf(( 0.036 * s, 0.254 * s,  0.096 * s)),
        xf(( 0.078 * s, 0.226 * s,  0.068 * s)),
        xf(( 0.094 * s, 0.188 * s,  0.036 * s)),
        xf(( 0.088 * s, 0.148 * s,  0.014 * s)),
        xf(( 0.068 * s, 0.118 * s, -0.010 * s)),
    ]
    head_mesh.add_tube(
        wave_r,
        [(0.016 * s, 0.014 * s), (0.028 * s, 0.022 * s), (0.032 * s, 0.024 * s),
         (0.030 * s, 0.023 * s), (0.028 * s, 0.022 * s), (0.024 * s, 0.019 * s), (0.015 * s, 0.013 * s)],
        WHITE, n=10
    )

    # 3) Secondary left cheek wave curl tucking gracefully behind left jaw
    wave_l = [
        xf((-0.054 * s, 0.262 * s,  0.064 * s)),
        xf((-0.082 * s, 0.232 * s,  0.054 * s)),
        xf((-0.094 * s, 0.194 * s,  0.032 * s)),
        xf((-0.090 * s, 0.154 * s,  0.012 * s)),
        xf((-0.072 * s, 0.120 * s, -0.012 * s)),
    ]
    head_mesh.add_tube(
        wave_l,
        [(0.018 * s, 0.016 * s), (0.026 * s, 0.021 * s), (0.028 * s, 0.022 * s),
         (0.024 * s, 0.019 * s), (0.015 * s, 0.013 * s)],
        WHITE, n=10
    )

    # 4) Sculpted nape under-curl roll for rich 3/4 & side silhouette
    nape_pts = [
        xf((-0.072 * s, 0.124 * s, -0.038 * s)),
        xf((-0.044 * s, 0.114 * s, -0.084 * s)),
        xf(( 0.000 * s, 0.110 * s, -0.098 * s)),
        xf(( 0.044 * s, 0.114 * s, -0.084 * s)),
        xf(( 0.072 * s, 0.124 * s, -0.038 * s)),
    ]
    head_mesh.add_tube(nape_pts, [0.016 * s, 0.024 * s, 0.026 * s, 0.024 * s, 0.016 * s], WHITE, n=8)


def _add_bowler_hat(head_mesh, xf, scale=1.0):
    """
    Iconic CANARY-YELLOW (#F5D316) 1940s bowler hat with curled upturned brim,
    crisp slate hatband & side bow tab, and domed faceted crown (concept_courtroom_v2_final!).
    """
    s = scale
    brim_y = 0.236 * s
    n_hat = 20

    # Upturned curled bowler brim (8-station closed torus-profile loft)
    brim_profiles = [
        (0.077, 0.095,  0.000),
        (0.106, 0.124, -0.004),
        (0.130, 0.148,  0.002),
        (0.146, 0.164,  0.013),
        (0.149, 0.167,  0.022),  # crisp curled outer lip
        (0.140, 0.158,  0.024),
        (0.124, 0.142,  0.011),
        (0.082, 0.100,  0.008),
    ]
    brim_rings = []
    for rx, rz, dy in brim_profiles:
        ring = []
        for k in range(n_hat):
            ang = 2.0 * math.pi * k / n_hat
            ca, sa = math.cos(ang), math.sin(ang)
            side_curl = (ca * ca) * 0.014 * s if rx > 0.105 else 0.0
            ring.append(xf((ca * rx * s, brim_y + dy * s + side_curl, -0.002 * s + sa * rz * s)))
        brim_rings.append(ring)
    head_mesh.add_loft(brim_rings, "Accent_Canary", cap_start=False, cap_end=False)

    # Crisp dark slate grosgrain hatband + subtle left side ribbon bow
    band_r0 = [xf(p) for p in anatomical_ring(0.0, 0.242 * s, -0.002 * s, 0.084 * s, 0.103 * s, n=n_hat)]
    band_r1 = [xf(p) for p in anatomical_ring(0.0, 0.266 * s, -0.002 * s, 0.083 * s, 0.102 * s, n=n_hat)]
    head_mesh.add_loft([band_r0, band_r1], SLATE, cap_start=True, cap_end=True)
    head_mesh.add_beveled_box(xf((-0.086 * s, 0.254 * s, 0.004 * s)), (0.012 * s, 0.024 * s, 0.042 * s), SLATE, bevel=0.22)

    # Domed faceted bowler crown (Accent_Canary)
    crown_slices = [
        (0.262, 0.081, 0.100),
        (0.286, 0.081, 0.100),
        (0.312, 0.077, 0.095),
        (0.334, 0.067, 0.083),
        (0.352, 0.052, 0.064),
        (0.365, 0.032, 0.040),
        (0.372, 0.014, 0.018),
    ]
    crown_rings = [
        [xf(p) for p in anatomical_ring(0.0, y * s, -0.002 * s, rx * s, rz * s, n=n_hat)]
        for (y, rx, rz) in crown_slices
    ]
    head_mesh.add_loft(crown_rings, "Accent_Canary", cap_start=True, cap_end=True)


def _add_judge_cap(head_mesh, xf, scale=1.0):
    """Dignified French magistrate pleated toque cap (Mat_ActorCoolSlate + crisp band)."""
    s = scale
    slices = [
        (0.236, 0.078, 0.098, 0.000),
        (0.256, 0.083, 0.102, 0.000),
        (0.284, 0.090, 0.108, 0.004),
        (0.314, 0.092, 0.109, 0.005),
        (0.330, 0.082, 0.098, 0.003),
        (0.338, 0.062, 0.074, 0.000),
    ]
    rings = [
        [xf(p) for p in anatomical_ring(0.0, y * s, -0.004 * s, rx * s, rz * s, n=18, pleat_amp=pa * s, pleat_freq=9)]
        for (y, rx, rz, pa) in slices
    ]
    head_mesh.add_loft(rings, SLATE, cap_start=True, cap_end=True)


def _add_necktie(body, neck_pos, chest_front, waist_y, mat, width=0.056):
    """High-precision 3D sculpted Windsor-knot necktie with dimple & diamond blade."""
    ny = neck_pos.y - 0.012
    cz = chest_front.z + 0.012

    # 3D sculpted triangular Windsor knot
    knot_rings = [
        [(-0.015, ny - 0.046, cz - 0.004), ( 0.015, ny - 0.046, cz - 0.004),
         ( 0.016, ny - 0.046, cz + 0.016), (-0.016, ny - 0.046, cz + 0.016)],
        [(-0.023, ny - 0.024, cz - 0.004), ( 0.023, ny - 0.024, cz - 0.004),
         ( 0.024, ny - 0.024, cz + 0.022), (-0.024, ny - 0.024, cz + 0.022)],
        [(-0.026, ny - 0.004, cz - 0.006), ( 0.026, ny - 0.004, cz - 0.006),
         ( 0.025, ny - 0.004, cz + 0.018), (-0.025, ny - 0.004, cz + 0.018)],
    ]
    body.add_loft(knot_rings, mat, cap_start=True, cap_end=True)

    # Tapered beveled tie blade curving cleanly down chest to waistband!
    pts = [
        (0.0, ny - 0.042, cz + 0.008),
        (0.0, ny - 0.110, cz + 0.015),
        (0.0, ny - 0.200, cz + 0.012),
        (0.0, ny - 0.300, cz + 0.003),
        (0.0, waist_y + 0.058, cz - 0.007),
        (0.0, waist_y + 0.016, cz - 0.009),
    ]
    widths = [0.028, width * 0.78, width * 0.94, width * 1.02, width * 0.88, 0.008]
    body.add_cloth_strip(pts, (0.0, 0.0, 1.0), widths, 0.011, mat, bevel=0.22)


def _add_waist_belt(body, wy, rx, rz, mat=SLATE, buckle_mat=WHITE, z_off=0.0, height=0.036):
    """Crisp sculpted waist belt with beveled front buckle & keeper loop."""
    b_rings = [
        anatomical_ring(0.0, wy - height * 0.50, z_off, rx, rz, n=18, back_flat=0.08),
        anatomical_ring(0.0, wy - height * 0.35, z_off, rx + 0.004, rz + 0.004, n=18, back_flat=0.08),
        anatomical_ring(0.0, wy + height * 0.35, z_off, rx + 0.004, rz + 0.004, n=18, back_flat=0.08),
        anatomical_ring(0.0, wy + height * 0.50, z_off, rx, rz, n=18, back_flat=0.08),
    ]
    body.add_loft(b_rings, mat, cap_start=True, cap_end=True)
    # Sculpted rectangular belt buckle frame + pin bar
    bz = z_off + rz + 0.006
    body.add_beveled_box((0.0, wy, bz), (0.046, height * 1.12, 0.014), buckle_mat, bevel=0.20)
    body.add_beveled_box((-0.038, wy, bz - 0.002), (0.012, height * 1.14, 0.014), mat, bevel=0.18)


def _finalize_character(body_mesh, head_mesh, head_pivot, head_top_local,
                        rarm_mesh, rarm_pivot, rwrist_world, lwrist_world):
    """
    Finalize top-level FBX objects with exact mandatory Unity hierarchy:
      Body (0,0,0)
      HeadGroup (at neck base) -> HeadAnchor (at crown of head/hat)
      RightArmGroup (at right shoulder) -> RightWristAnchor (at right wrist)
      LeftWristAnchor (at left wrist)
    """
    body_obj = body_mesh.finalize_object()
    head_obj = head_mesh.finalize_object(location_unity=head_pivot)
    head_anchor = create_empty("HeadAnchor", head_top_local, parent=head_obj)

    rarm_obj = rarm_mesh.finalize_object(location_unity=rarm_pivot)
    rwrist_local = Vector(rwrist_world) - Vector(rarm_pivot)
    rwrist_anchor = create_empty("RightWristAnchor", rwrist_local, parent=rarm_obj)

    lwrist_anchor = create_empty("LeftWristAnchor", lwrist_world)
    return [body_obj, head_obj, head_anchor, rarm_obj, rwrist_anchor, lwrist_anchor]


# ==============================================================================
# 1 & 2. NURSE (Standing & Seated — Starched Cap, True-Red Bandage, Pleated Dress)
# ==============================================================================

def build_nurse(seated=False):
    pelvis_y = 0.46 if seated else 0.90
    shoulder_y = pelvis_y + 0.53
    body = SculptMesh("Body")
    lm = build_torso_core(body, pelvis_y, shoulder_y, gender="female", mat=WHITE,
                          waist_scale=0.90, hip_scale=0.88 if not seated else 1.02)

    # Crisp open V-neck notched lapel collar (bare cool-white skin at throat, matching concept_characters_v2!)
    build_tailored_collar_and_lapels(body, lm["neck_pos"], lm["chest_front"],
                                     style="v_nurse", mat=WHITE, mat_inner=SLATE)

    # Tailored uniform cinched waist belt with subtle white buckle
    wy = lm["waist_pos"].y
    _add_waist_belt(body, wy, 0.104, 0.084, mat=WHITE, buckle_mat=WHITE, height=0.034)

    if seated:
        build_seated_legs(body, pelvis_y=0.46, hip_x=0.090, gender="female",
                          mat_leg=WHITE, mat_shoe=SLATE, skirt_mat=WHITE,
                          knee_z=0.41, shoe_style="pump")
    else:
        # Gracefully flared knee-length A-line nurse skirt with 10 crisp sculpted drape pleats!
        build_pleated_skirt_or_robe(
            body, wy - 0.01, 0.48, 0.105, 0.086, 0.222, 0.168,
            mat=WHITE, mat_lining=SLATE, pleat_amp=0.011, pleat_freq=10, n=24, steps=8
        )
        build_standing_legs(body, hip_y=0.90, hip_x=0.088, gender="female",
                            mat_leg=WHITE, mat_shoe=SLATE, shoe_style="pump",
                            start_y_override=0.52)

    sh_l, sh_r = lm["shoulder_l"], lm["shoulder_r"]
    if seated:
        el_l = sh_l + Vector((-0.055, -0.24, 0.045))
        wr_l = Vector((-0.092, 0.625, 0.275))
        el_r = sh_r + Vector(( 0.055, -0.24, 0.045))
        wr_r = Vector(( 0.092, 0.625, 0.275))
        hpose = "lap"
    else:
        el_l = sh_l + Vector((-0.044, -0.27, -0.012))
        wr_l = sh_l + Vector((-0.070, -0.52,  0.032))
        el_r = sh_r + Vector(( 0.044, -0.27, -0.012))
        wr_r = sh_r + Vector(( 0.070, -0.52,  0.032))
        hpose = "relaxed"

    build_arm_chain(body, sh_l, el_l, wr_l, side=-1.0, gender="female",
                    sleeve_style="short_cuff", mat_skin=WHITE, mat_sleeve=WHITE,
                    mat_lining=SLATE, hand_pose=hpose)

    rarm = SculptMesh("RightArmGroup", pivot_unity=sh_r)
    build_arm_chain(rarm, sh_r, el_r, wr_r, side=1.0, gender="female",
                    sleeve_style="short_cuff", mat_skin=WHITE, mat_sleeve=WHITE,
                    mat_lining=SLATE, hand_pose=hpose)

    head = SculptMesh("HeadGroup")
    head_top, xf = build_chiseled_head(head, scale=0.98, gender="female", mat=WHITE)
    _add_nurse_cap_and_bandage(head, xf, scale=0.98)
    head_top = xf((0.0, 0.360, -0.024))

    return _finalize_character(body, head, lm["neck_pos"], head_top, rarm, sh_r, wr_r, wr_l)


# ==============================================================================
# 3 & 4. MARIE (Standing & Seated — 1940s Wavy Bob + Orange/Crimson Striped Sundress)
# ==============================================================================

def build_marie(seated=False):
    pelvis_y = 0.46 if seated else 0.89
    shoulder_y = pelvis_y + 0.52
    body = SculptMesh("Body")

    # 12 bands between 13 torso rings:
    # Lower/mid bodice gets crisp Orange/Crimson alternating stripes; upper chest/collarbones stay bare cool-white!
    O = "Accent_MarieOrange"
    C = "Accent_MarieCrimson"
    torso_bands = [O, C, O, C, O, C, O, O, WHITE, WHITE, WHITE, WHITE]
    lm = build_torso_core(body, pelvis_y, shoulder_y, gender="female", mat=WHITE,
                          waist_scale=0.86, hip_scale=0.84 if not seated else 1.00, band_mats=torso_bands)

    # Sleek fitted V-neck sundress straps hugging collarbone & bust cleanly (matching concept_characters_v2!)
    ny = lm["neck_pos"].y
    cz = lm["chest_front"].z
    sh_y = lm["shoulder_y"]
    for side in (-1.0, 1.0):
        strap_pts = [
            (side * 0.016, sh_y - 0.140, cz + 0.008),  # V-neck bottom meeting bodice front
            (side * 0.062, sh_y - 0.095, cz + 0.006),  # bust slope
            (side * 0.092, sh_y - 0.036, cz - 0.026),  # front collarbone
            (side * 0.104, sh_y + 0.008,  0.000),      # shoulder apex
            (side * 0.094, sh_y - 0.042, -0.066),      # upper back strap
            (side * 0.068, sh_y - 0.115, -0.086),      # mid back bodice
        ]
        strap_nrms = [
            (side * 0.12,  0.15,  0.98),
            (side * 0.20,  0.25,  0.95),
            (side * 0.25,  0.55,  0.80),
            (side * 0.18,  0.98,  0.00),
            (side * 0.20,  0.40, -0.89),
            (side * 0.15,  0.10, -0.98),
        ]
        body.add_cloth_strip(
            strap_pts, strap_nrms,
            [0.036, 0.040, 0.030, 0.024, 0.028, 0.038],
            0.009, O, bevel=0.22
        )

    if seated:
        build_seated_legs(body, pelvis_y=0.46, hip_x=0.088, gender="female",
                          mat_leg=WHITE, mat_shoe=SLATE,
                          skirt_stripes=[C, O, C, O, C, O, C, O],
                          knee_z=0.41, shoe_style="flat")
    else:
        # Flared pleated A-line sundress skirt with 7 crisp alternating stripes matching concept_characters_v2!
        wy = lm["waist_pos"].y
        build_pleated_skirt_or_robe(
            body, wy + 0.008, 0.49, 0.098, 0.084, 0.236, 0.172,
            mat=O, mat_lining=SLATE, pleat_amp=0.008, pleat_freq=10, n=24,
            band_mats=[C, O, C, O, C, O, C]
        )
        build_standing_legs(body, hip_y=0.89, hip_x=0.086, gender="female",
                            mat_leg=WHITE, mat_shoe=SLATE, shoe_style="flat",
                            start_y_override=0.53)

    sh_l, sh_r = lm["shoulder_l"], lm["shoulder_r"]
    if seated:
        el_l = sh_l + Vector((-0.052, -0.23, 0.045))
        wr_l = Vector((-0.092, 0.620, 0.275))
        el_r = sh_r + Vector(( 0.052, -0.23, 0.045))
        wr_r = Vector(( 0.092, 0.620, 0.275))
        hpose = "lap"
    else:
        el_l = sh_l + Vector((-0.046, -0.26, -0.010))
        wr_l = sh_l + Vector((-0.074, -0.51,  0.034))
        el_r = sh_r + Vector(( 0.046, -0.26, -0.010))
        wr_r = sh_r + Vector(( 0.074, -0.51,  0.034))
        hpose = "relaxed"

    build_arm_chain(body, sh_l, el_l, wr_l, side=-1.0, gender="female",
                    sleeve_style="bare", mat_skin=WHITE, hand_pose=hpose)
    rarm = SculptMesh("RightArmGroup", pivot_unity=sh_r)
    build_arm_chain(rarm, sh_r, el_r, wr_r, side=1.0, gender="female",
                    sleeve_style="bare", mat_skin=WHITE, hand_pose=hpose)

    head = SculptMesh("HeadGroup")
    head_top, xf = build_chiseled_head(head, scale=0.97, gender="female", mat=WHITE)
    _add_marie_wavy_bob(head, xf, scale=0.97)
    head_top = xf((0.0, 0.314, -0.010))

    return _finalize_character(body, head, lm["neck_pos"], head_top, rarm, sh_r, wr_r, wr_l)


# ==============================================================================
# 5. RAYMOND (Standing — Cobalt Tie, Rolled Shirt Sleeves, Magenta Wrapped Hand)
# ==============================================================================

def build_raymond():
    pelvis_y = 0.94
    shoulder_y = 1.50
    body = SculptMesh("Body")
    lm = build_torso_core(body, pelvis_y, shoulder_y, gender="male", mat=WHITE,
                          broad_scale=1.08, waist_scale=0.91, hip_scale=0.98)

    # Crisp collared dress shirt + center button placket + Cobalt Blue Windsor necktie!
    build_tailored_collar_and_lapels(body, lm["neck_pos"], lm["chest_front"],
                                     style="shirt", mat=WHITE, mat_inner=SLATE)
    _add_necktie(body, lm["neck_pos"], lm["chest_front"], lm["waist_pos"].y,
                 mat="Accent_RaymondCobalt", width=0.056)

    # Subtle tailored shirt pocket on left chest
    body.add_beveled_box((-0.095, lm["chest_front"].y - 0.035, lm["chest_front"].z - 0.006),
                         (0.068, 0.078, 0.010), WHITE, rot_euler_deg=(0, -14, 0), bevel=0.16)

    # High-waisted tailored pleated trouser waistband + crisp slate leather belt & buckle!
    wy = lm["waist_pos"].y
    wb_rings = [
        anatomical_ring(0.0, pelvis_y - 0.01, 0.0, 0.172, 0.115, n=16, back_flat=0.08, spine_dip=0.004),
        anatomical_ring(0.0, pelvis_y + 0.06, 0.0, 0.162, 0.109, n=16, back_flat=0.08, spine_dip=0.004),
        anatomical_ring(0.0, wy - 0.02,       0.0, 0.142, 0.102, n=16, back_flat=0.08, spine_dip=0.004),
        anatomical_ring(0.0, wy + 0.02,       0.0, 0.132, 0.098, n=16, back_flat=0.08, spine_dip=0.004),
    ]
    body.add_loft(wb_rings, WHITE, cap_start=True, cap_end=True)
    _add_waist_belt(body, wy + 0.005, 0.134, 0.099, mat=SLATE, buckle_mat=WHITE, height=0.036)

    build_standing_legs(body, hip_y=pelvis_y, hip_x=0.100, gender="male",
                        mat_leg=WHITE, mat_shoe=SLATE, trousers=True,
                        stance_x=0.018, shoe_style="oxford")

    # Rolled-up dress shirt sleeves + vivid MAGENTA multi-strip wrap on RIGHT hand (canonical GDD / novel)!
    sh_l, sh_r = lm["shoulder_l"], lm["shoulder_r"]
    el_l = sh_l + Vector((-0.056, -0.28, -0.012))
    wr_l = sh_l + Vector((-0.068, -0.56,  0.038))
    el_r = sh_r + Vector(( 0.056, -0.28, -0.012))
    wr_r = sh_r + Vector(( 0.068, -0.56,  0.038))

    build_arm_chain(body, sh_l, el_l, wr_l, side=-1.0, gender="male",
                    sleeve_style="rolled", mat_skin=WHITE, mat_sleeve=WHITE,
                    mat_lining=SLATE, hand_pose="relaxed")

    rarm = SculptMesh("RightArmGroup", pivot_unity=sh_r)
    build_arm_chain(rarm, sh_r, el_r, wr_r, side=1.0, gender="male",
                    sleeve_style="rolled", mat_skin=WHITE, mat_sleeve=WHITE,
                    mat_lining=SLATE, hand_pose="relaxed",
                    hand_wrap_mat="Accent_RaymondMagenta")

    head = SculptMesh("HeadGroup")
    head_top, _ = build_chiseled_head(head, scale=1.02, gender="male", mat=WHITE)
    return _finalize_character(body, head, lm["neck_pos"], head_top, rarm, sh_r, wr_r, wr_l)


# ==============================================================================
# 6. OLD SALAMANO (Deeply Hunched ~1.58m Elder, Bent-Knee Shuffle, Worn Overcoat)
# ==============================================================================

def _build_shuffling_bent_legs(mesh_builder, hip_y=0.80, hip_x=0.092,
                               mat_leg=WHITE, mat_shoe=SLATE):
    """
    Weathered elderly arthritic legs: 14-degree bent knees, slight shuffling stagger,
    baggy worn trousers (NO crisp young fashion crease!), planted strictly at y = 0.000m.
    """
    for side in (-1.0, 1.0):
        hx = side * hip_x
        kx = side * (hip_x + 0.014)
        ax = side * (hip_x + 0.018)
        # Subtle shuffling stagger (right foot slightly ahead, left trailing)
        z_stagger = 0.032 if side > 0 else -0.022
        knee_z = 0.078 + z_stagger * 0.55
        ankle_z = z_stagger

        slices = [
            (hip_y + 0.04, hx,                  0.000,            0.082, 0.090, 0.003, 0.002),
            (hip_y * 0.86, hx + side * 0.005,   knee_z * 0.32,    0.077, 0.086, 0.003, 0.002),
            (hip_y * 0.70, kx - side * 0.002,   knee_z * 0.72,    0.072, 0.080, 0.004, 0.003),
            (hip_y * 0.55, kx,                  knee_z,           0.068, 0.075, 0.005, 0.003),  # bent arthritic knee!
            (hip_y * 0.42, kx + side * 0.002,   knee_z * 0.68,    0.065, 0.072, 0.004, 0.003),
            (hip_y * 0.28, ax - side * 0.002,   knee_z * 0.34,    0.062, 0.068, 0.003, 0.002),
            (hip_y * 0.16, ax,                  ankle_z + 0.008,  0.058, 0.064, 0.003, 0.002),
            (0.086,        ax,                  ankle_z + 0.002,  0.056, 0.063, 0.002, 0.002),
            (0.060,        ax,                  ankle_z + 0.004,  0.059, 0.066, 0.002, 0.002),  # baggy trouser cuff
        ]
        rings = [
            anatomical_ring(x, y, z, rx, rz, n=14, crease_front=cf, crease_back=cb, back_flat=0.06)
            for (y, x, z, rx, rz, cf, cb) in slices
        ]
        mesh_builder.add_loft(rings, mat_leg, cap_start=True, cap_end=True)
        build_sculpted_shoe(mesh_builder, ax, ankle_z, mat=mat_shoe, style="oxford",
                            foot_yaw_deg=side * 11.0, mat_skin=mat_leg)

    # Pelvis trouser bridge
    pb_w = hip_x + 0.074
    pb_d = 0.108
    pelv_bridge = [
        anatomical_ring(0.0, hip_y - 0.07, 0.008, pb_w * 0.68, pb_d * 0.74, n=16, back_flat=0.08),
        anatomical_ring(0.0, hip_y - 0.02, 0.006, pb_w * 0.90, pb_d * 0.90, n=16, back_flat=0.08),
        anatomical_ring(0.0, hip_y + 0.03, 0.002, pb_w * 0.96, pb_d * 0.95, n=16, back_flat=0.08),
        anatomical_ring(0.0, hip_y + 0.08, 0.000, pb_w * 0.92, pb_d * 0.90, n=16, back_flat=0.08),
    ]
    mesh_builder.add_loft(pelv_bridge, mat_leg, cap_start=True, cap_end=True)


def build_salamano():
    """
    Faithful Camusian Old Salamano (~1.58m visual height):
      - Deeply stooped kyphotic spine (33° forward pitch + sculpted rounded upper-back hunch)
      - Bent-knee shuffling elderly stance (NOT straight young model legs!)
      - Dropped-shoulder, worn loose-hanging old overcoat over slate undershirt/waistcoat
      - Head jutted forward & bowed low; left hand grips canary leash loop at (-0.245, 0.71, 0.140)
    """
    pelvis_y = 0.80
    shoulder_y = 1.29
    body = SculptMesh("Body")
    lm = build_torso_core(body, pelvis_y, shoulder_y, gender="male", stoop_deg=33.0,
                          mat=SLATE, broad_scale=0.88, waist_scale=1.08, hip_scale=1.00)

    # Sculpted kyphotic upper-back hunch ridge (rounded aged back silhouette!)
    hunch_rings = [
        anatomical_ring(0.0, 0.99, lm["offset_z"](0.38) - 0.036, 0.148, 0.084, n=14, back_flat=0.02),
        anatomical_ring(0.0, 1.10, lm["offset_z"](0.62) - 0.056, 0.172, 0.104, n=14, back_flat=0.02),
        anatomical_ring(0.0, 1.20, lm["offset_z"](0.82) - 0.064, 0.166, 0.106, n=14, back_flat=0.02),
        anatomical_ring(0.0, 1.28, lm["offset_z"](0.96) - 0.044, 0.132, 0.082, n=14, back_flat=0.02),
        anatomical_ring(0.0, 1.33, lm["offset_z"](1.02) - 0.018, 0.082, 0.056, n=14, back_flat=0.04),
    ]
    body.add_loft(hunch_rings, WHITE, cap_start=True, cap_end=True)

    # Worn, slightly saggy loose-draped old overcoat sloping naturally from stooped shoulders down to knees
    build_pleated_skirt_or_robe(
        body, shoulder_y - 0.03, 0.43,
        0.184, 0.130, 0.252, 0.198,
        mat=WHITE, mat_lining=SLATE,
        pleat_amp=0.012, pleat_freq=7, n=22, steps=12,
        z_top=lm["shoulder_z"] - 0.008, z_hem=0.044,
        front_split=True, front_split_gap=0.078, hem_thickness=0.015
    )

    # Draped upper-shoulder worn coat yoke seamlessly uniting stooped back hunch & front lapels
    yoke_rings = [
        anatomical_ring(0.0, shoulder_y - 0.08, lm["shoulder_z"] - 0.004, 0.190, 0.128, n=16, back_flat=0.05),
        anatomical_ring(0.0, shoulder_y - 0.02, lm["shoulder_z"] - 0.006, 0.184, 0.114, n=16, back_flat=0.05),
        anatomical_ring(0.0, shoulder_y + 0.03, lm["shoulder_z"] + 0.002, 0.140, 0.092, n=16, back_flat=0.06),
    ]
    body.add_loft(yoke_rings, WHITE, cap_start=True, cap_end=True)

    # Modest worn soft-rolled old coat collar & drooping lapels (less crisp than Raymond/Boss)
    build_tailored_collar_and_lapels(body, lm["neck_pos"], lm["chest_front"],
                                     style="notched", width=0.146, depth_y=0.26,
                                     mat=WHITE, mat_inner=SLATE, chest_z_offset=0.016)

    # Sagging old side coat pockets
    for side in (-1.0, 1.0):
        body.add_beveled_box(
            (side * 0.148, 0.80, 0.145), (0.098, 0.036, 0.016), WHITE,
            rot_euler_deg=(6, side * 30, -side * 10), bevel=0.20
        )

    # Bent-knee shuffling elderly legs & worn shoes
    _build_shuffling_bent_legs(body, hip_y=pelvis_y, hip_x=0.092, mat_leg=WHITE, mat_shoe=SLATE)

    # Dropped slumped shoulders & bent arms; left hand grips CANARY leash loop at (-0.245, 0.71, 0.140)
    sh_l = lm["shoulder_l"] + Vector(( 0.012, -0.025, 0.018))
    sh_r = lm["shoulder_r"] + Vector((-0.012, -0.025, 0.018))
    el_l = sh_l + Vector((-0.044, -0.24, 0.060))
    wr_l = Vector((-0.245, 0.71, 0.140))
    el_r = sh_r + Vector(( 0.046, -0.24, 0.055))
    wr_r = sh_r + Vector(( 0.048, -0.49, 0.118))

    build_arm_chain(body, sh_l, el_l, wr_l, side=-1.0, gender="male",
                    sleeve_style="long_tailored", mat_skin=WHITE, mat_sleeve=WHITE,
                    mat_lining=SLATE, hand_pose="grip")

    # Sculpted canary-yellow leash handle loop gripped cleanly in Salamano's lowered left hand!
    loop_pts = [
        wr_l + Vector((-0.008, -0.010,  0.016)),
        wr_l + Vector((-0.024, -0.062,  0.032)),
        wr_l + Vector((-0.022, -0.118,  0.024)),
        wr_l + Vector(( 0.000, -0.140,  0.008)),
        wr_l + Vector(( 0.014, -0.088, -0.006)),
        wr_l + Vector(( 0.004, -0.018,  0.004)),
    ]
    body.add_tube(loop_pts, [0.0085] * len(loop_pts), "Accent_Canary", n=8)

    rarm = SculptMesh("RightArmGroup", pivot_unity=sh_r)
    build_arm_chain(rarm, sh_r, el_r, wr_r, side=1.0, gender="male",
                    sleeve_style="long_tailored", mat_skin=WHITE, mat_sleeve=WHITE,
                    mat_lining=SLATE, hand_pose="relaxed")

    # Gaunt aged head jutted forward & bowed down (28° pitch)
    head = SculptMesh("HeadGroup")
    neck_anchor = lm["neck_pos"] + Vector((0.0, -0.018, 0.036))
    head_top, _ = build_chiseled_head(head, scale=0.96, gender="male", pitch_deg=28.0, mat=WHITE)
    return _finalize_character(body, head, neck_anchor, head_top, rarm, sh_r, wr_r, wr_l)


# ==============================================================================
# 7. SALAMANO'S DOG (Aged Mangy Bow-Backed Spaniel / Épagneul, ~2,600+ tris!)
# ==============================================================================

def _spaniel_ring(cx, cy, cz, rx, ry, n=16, spine_knob=0.007, belly_sag=0.008):
    """Aged bow-backed spaniel cross-section: knobby spine ridge, softer sagging belly, NO sighthound keel."""
    pts = []
    for k in range(n):
        ang = 2.0 * math.pi * k / n
        ca, sa = math.cos(ang), math.sin(ang)
        lx = ca * rx
        ly = sa * ry
        # Slight bony/knobby elderly dorsal ridge along top (+Y)
        if sa > 0.50:
            f = (sa - 0.50) / 0.50
            ly += spine_knob * (f ** 1.3)
            lx *= (1.0 - 0.16 * f)
        # Soft sagging old belly along bottom (-Y)
        if sa < -0.30:
            f = ((-sa) - 0.30) / 0.70
            ly -= belly_sag * (f ** 1.2)
            lx *= (1.0 - 0.08 * f)
        pts.append((cx + lx, cy + ly, cz))
    return pts


def _build_dog_paw(mesh_builder, x, z, mat_paw=WHITE, mat_pads=SLATE, width=0.036):
    """Slightly splayed elderly spaniel paw planted STRICTLY at y = 0.000m."""
    slices = [
        (z - 0.022, 0.000, 0.030, width * 0.54),
        (z - 0.002, 0.000, 0.028, width * 0.62),
        (z + 0.018, 0.000, 0.022, width * 0.58),
        (z + 0.034, 0.002, 0.013, width * 0.40),
    ]
    rings = []
    for lz, yb, yt, hw in slices:
        ym = (yb + yt) * 0.52
        rings.append([
            (x - hw * 0.88, yb, lz),
            (x + hw * 0.88, yb, lz),
            (x + hw,        ym, lz),
            (x + hw * 0.58, yt, lz),
            (x - hw * 0.58, yt, lz),
            (x - hw,        ym, lz),
        ])
    mesh_builder.add_loft(rings, mat_paw, cap_start=True, cap_end=True)
    for tx_off, tz_ext in ((-0.013, 0.035), (0.0, 0.040), (0.013, 0.035)):
        mesh_builder.add_tube(
            [(x + tx_off, 0.013, z + 0.014),
             (x + tx_off, 0.011, z + tz_ext * 0.72),
             (x + tx_off, 0.005, z + tz_ext)],
            [0.0068, 0.0060, 0.0044], mat_pads, n=6
        )


def _add_mange_scab_patch(mesh_builder, center, radii, rot_euler_deg, mat_scab=SLATE):
    """Sculpt an irregular multi-faceted raised/crusted mange/fur-loss patch on the old spaniel's hide."""
    cx, cy, cz = center
    rx, ry, rz = radii
    ax, ay, az = [math.radians(a) for a in rot_euler_deg]
    rot = Matrix.Rotation(ay, 3, 'Y') @ Matrix.Rotation(ax, 3, 'X') @ Matrix.Rotation(az, 3, 'Z')
    c = Vector((cx, cy, cz))

    # Irregular 7-sided rough faceted scab crust (organic asymmetry!)
    ang_scales = [1.05, 0.82, 1.14, 0.90, 1.18, 0.78, 0.96]
    rings = []
    for h_frac, sc in ((-0.35, 0.92), (0.15, 1.00), (0.65, 0.76), (1.00, 0.42)):
        ring = []
        for k, asc in enumerate(ang_scales):
            ang = 2.0 * math.pi * k / len(ang_scales)
            lx = math.cos(ang) * rx * sc * asc
            lz = math.sin(ang) * rz * sc * asc
            ly = h_frac * ry
            ring.append(c + rot @ Vector((lx, ly, lz)))
        rings.append(ring)
    mesh_builder.add_loft(rings, mat_scab, cap_start=True, cap_end=True, closed=True)


def build_salamano_dog():
    """
    Faithful Camusian Aged Mangy Spaniel (épagneul, 8 years old with skin scabs):
      - Low, hunched, frail posture: shoulder height ~0.36m, paws planted strictly at y = 0.000m
      - Arched/knobby elderly back + slightly sagging weak belly (ZERO greyhound tuck!)
      - Short stiff slightly bowed arthritic legs & low tucked drooping tail
      - Weary downward-hanging head & LONG DROOPING FACETED SPANIEL EARS draping past jaw
      - Irregular faceted mange/baldness scab patches in Mat_ActorCoolSlate contrasting against Mat_ActorCoolWhite
      - Sole vivid accent: thick beveled Accent_Canary collar + curved catenary leash connecting cleanly to
        Salamano's lowered left hand grip at (+0.215, 0.71, 0.000) for Unity offset (-0.46, 0, 0.14)!
    """
    body = SculptMesh("Body")

    # 1) Low, Frail, Hunched Elderly Spaniel Torso (12 stations x 16 facets — shoulder ~0.36m, hunched mid-back!)
    torso_slices = [
        # (z, cy, rx, ry, spine_knob, belly_sag)
        (-0.27, 0.255, 0.032, 0.036, 0.004, 0.002),  # drooped croup / tail root
        (-0.23, 0.285, 0.062, 0.068, 0.007, 0.005),  # weak rump
        (-0.17, 0.305, 0.078, 0.078, 0.009, 0.008),  # hindquarters
        (-0.11, 0.316, 0.074, 0.076, 0.011, 0.011),  # hunched loin arch!
        (-0.04, 0.320, 0.078, 0.082, 0.012, 0.014),  # peak bow-back + soft saggy belly!
        ( 0.03, 0.314, 0.084, 0.088, 0.011, 0.014),  # ribcage (slightly knobby/scabby)
        ( 0.10, 0.306, 0.088, 0.090, 0.009, 0.012),  # mid chest
        ( 0.16, 0.304, 0.086, 0.086, 0.008, 0.008),  # hunched shoulders (~0.36–0.39m top)
        ( 0.21, 0.300, 0.074, 0.074, 0.006, 0.005),  # brisket front
        ( 0.25, 0.296, 0.058, 0.060, 0.004, 0.003),  # slumped neck root
    ]
    torso_rings = [
        _spaniel_ring(0.0, cy, z, rx, ry, n=16, spine_knob=sp, belly_sag=bs)
        for (z, cy, rx, ry, sp, bs) in torso_slices
    ]
    # Alternate subtle slate patch ring on mid-back for additional mangy coat breakup
    ring_mats = [WHITE, WHITE, SLATE, WHITE, WHITE, SLATE, WHITE, WHITE, WHITE]
    body.add_loft(torso_rings, WHITE, cap_start=True, cap_end=True, ring_mats=ring_mats)

    # 1b) Sculpted Irregular Mange / Scabbed Fur-Loss Patches (Mat_ActorCoolSlate on dorsal spine, ribs & flanks!)
    mange_patches = [
        (( 0.012, 0.398, -0.02), (0.044, 0.014, 0.058), (  6,  14,  -8)),   # hunched spine scab
        ((-0.022, 0.390,  0.09), (0.038, 0.013, 0.046), ( -4, -18,  16)),   # shoulder blade bald patch
        (( 0.074, 0.342,  0.04), (0.030, 0.012, 0.048), (  8,  10, -68)),   # right rib mange crust
        ((-0.076, 0.338, -0.06), (0.032, 0.012, 0.052), ( -6, -12,  72)),   # left rib mange crust
        (( 0.062, 0.345, -0.16), (0.034, 0.012, 0.042), ( 12,  22, -55)),   # right rump patch
        ((-0.060, 0.332, -0.18), (0.028, 0.011, 0.040), ( 14, -20,  58)),   # left haunch patch
        (( 0.048, 0.352,  0.16), (0.026, 0.011, 0.034), ( -8,  25, -48)),   # front shoulder patch
        ((-0.052, 0.348,  0.14), (0.028, 0.011, 0.036), ( -6, -24,  52)),   # left shoulder patch
        (( 0.004, 0.382, -0.14), (0.036, 0.012, 0.044), ( 14,   8,   4)),   # lower back crust
        (( 0.000, 0.365,  0.20), (0.032, 0.011, 0.030), (-12,   0,   0)),   # nape bald patch
    ]
    for p_ctr, p_rad, p_rot in mange_patches:
        _add_mange_scab_patch(body, p_ctr, p_rad, p_rot, mat_scab=SLATE)

    # 2) Low, Weak, Tucked/Drooping Tail hanging downward between hind legs!
    tail_pts = [
        (0.0, 0.260, -0.265),
        (0.0, 0.228, -0.305),
        (0.0, 0.180, -0.318),
        (0.0, 0.132, -0.306),
        (0.0, 0.098, -0.285),
    ]
    body.add_tube(tail_pts, [0.020, 0.016, 0.013, 0.010, 0.0065], SLATE, n=8)

    # 3) Short, Stiff, Slightly Bowed Arthritic Spaniel Legs (planted strictly at y = 0.000m!)
    for side in (-1.0, 1.0):
        # Short bowed front leg (left in Body; right in RightArmGroup)
        fl_pts = [
            (side * 0.064, 0.310, 0.145),
            (side * 0.076, 0.245, 0.162),  # slightly bowed-out arthritic elbow!
            (side * 0.074, 0.175, 0.152),
            (side * 0.068, 0.105, 0.160),
            (side * 0.066, 0.052, 0.170),
            (side * 0.066, 0.022, 0.180),
        ]
        fl_rads = [
            (0.028, 0.036), (0.026, 0.030), (0.023, 0.025),
            (0.019, 0.021), (0.017, 0.018), (0.015, 0.017)
        ]
        if side < 0:
            body.add_tube(fl_pts, fl_rads, WHITE, n=10)
            _build_dog_paw(body, side * 0.066, 0.186, mat_paw=WHITE, mat_pads=SLATE)

        # Short, slightly crouched arthritic hind leg (dropped weak hock)
        hl_pts = [
            (side * 0.064, 0.295, -0.175),
            (side * 0.074, 0.232, -0.145),  # stiff thigh
            (side * 0.074, 0.175, -0.132),  # bent stifle
            (side * 0.070, 0.118, -0.176),  # low dropped hock
            (side * 0.068, 0.064, -0.170),
            (side * 0.068, 0.022, -0.156),
        ]
        hl_rads = [
            (0.032, 0.044), (0.029, 0.040), (0.024, 0.030),
            (0.020, 0.024), (0.017, 0.019), (0.015, 0.017)
        ]
        body.add_tube(hl_pts, hl_rads, WHITE, n=10)
        _build_dog_paw(body, side * 0.068, -0.150, mat_paw=WHITE, mat_pads=SLATE)

    # Front right leg in RightArmGroup
    rleg_pivot = Vector((0.064, 0.310, 0.145))
    rarm = SculptMesh("RightArmGroup", pivot_unity=rleg_pivot)
    fr_pts = [
        (0.064, 0.310, 0.145),
        (0.076, 0.245, 0.162),
        (0.074, 0.175, 0.152),
        (0.068, 0.105, 0.160),
        (0.066, 0.052, 0.170),
        (0.066, 0.022, 0.180),
    ]
    fr_rads = [
        (0.028, 0.036), (0.026, 0.030), (0.023, 0.025),
        (0.019, 0.021), (0.017, 0.018), (0.015, 0.017)
    ]
    rarm.add_tube(fr_pts, fr_rads, WHITE, n=10)
    _build_dog_paw(rarm, 0.066, 0.186, mat_paw=WHITE, mat_pads=SLATE)

    # 4) Low Forward-Slumped Neck + Thick Beveled CANARY-YELLOW Collar + Brass D-Ring!
    neck_pivot = Vector((0.0, 0.298, 0.228))
    head = SculptMesh("HeadGroup", pivot_unity=neck_pivot)

    neck_pts = [
        (0.0, 0.302, 0.218),
        (0.0, 0.296, 0.256),
        (0.0, 0.288, 0.292),
        (0.0, 0.280, 0.322),
    ]
    head.add_tube(
        neck_pts,
        [(0.056, 0.060), (0.052, 0.055), (0.048, 0.050), (0.045, 0.046)],
        WHITE, n=14
    )

    # Thick beveled CANARY-YELLOW collar snugly around the low slumped neck!
    collar_pts = [
        (0.0, 0.298, 0.246),
        (0.0, 0.295, 0.264),
        (0.0, 0.291, 0.284),
        (0.0, 0.288, 0.296),
    ]
    head.add_tube(
        collar_pts,
        [(0.055, 0.058), (0.061, 0.065), (0.060, 0.064), (0.053, 0.056)],
        "Accent_Canary", n=16
    )
    # Brass D-ring clasp on upper-right side of collar
    head.add_beveled_box((0.042, 0.348, 0.270), (0.016, 0.022, 0.020), "Accent_SunGold", bevel=0.25)

    # Smooth 14-segment catenary CANARY-YELLOW leash from low collar D-ring -> Salamano's lowered left grip!
    # In dog space (placed at (-0.46, 0, 0.14)), Salamano's left grip (-0.245, 0.71, 0.140) is (+0.215, 0.71, 0.000)!
    p_start = Vector((0.042, 0.352, 0.268))
    p_c1 = Vector((0.098, 0.305, 0.180))
    p_c2 = Vector((0.185, 0.455, 0.055))
    p_end = Vector((0.215, 0.700, 0.000))
    leash_pts = []
    for i in range(15):
        t = i / 14.0
        mt = 1.0 - t
        pt = (mt**3) * p_start + 3 * (mt**2) * t * p_c1 + 3 * mt * (t**2) * p_c2 + (t**3) * p_end
        leash_pts.append(pt)
    body.add_tube(leash_pts, [0.0082] * len(leash_pts), "Accent_Canary", n=8)

    # 5) Weary Downward-Hanging Elderly Spaniel Skull & Softer Blunter Muzzle (sniffing/panting low!)
    skull_slices = [
        # (z, cy, rx, ry, brow_pinch, jaw_taper)
        (0.290, 0.292, 0.036, 0.038, 0.04, 0.08),  # back occiput
        (0.322, 0.298, 0.056, 0.056, 0.06, 0.10),  # rounded spaniel cranium dome
        (0.356, 0.292, 0.060, 0.056, 0.10, 0.12),  # broad brow & cheeks
        (0.386, 0.278, 0.050, 0.046, 0.14, 0.14),  # spaniel forehead stop
        (0.414, 0.258, 0.038, 0.036, 0.12, 0.14),  # upper blunt muzzle
        (0.444, 0.242, 0.032, 0.032, 0.10, 0.12),  # square-ish drooping spaniel flews/jowls
        (0.470, 0.232, 0.026, 0.026, 0.08, 0.10),  # fore-snout
        (0.488, 0.228, 0.018, 0.018, 0.06, 0.08),  # nose tip
    ]
    skull_rings = []
    n_sk = 14
    for z, cy, rx, ry, bp, jt in skull_slices:
        ring = []
        for k in range(n_sk):
            ang = 2.0 * math.pi * k / n_sk
            ca, sa = math.cos(ang), math.sin(ang)
            lx = ca * rx
            ly = sa * ry
            if sa > 0.2:
                lx *= (1.0 - bp * sa)
            if sa < -0.2:
                lx *= (1.0 - jt * (-sa))
            ring.append((lx, cy + ly, z))
        skull_rings.append(ring)
    head.add_loft(skull_rings, WHITE, cap_start=True, cap_end=True)

    # Dark slate sculpted wet nose tip & small mange patch on crown
    head.add_beveled_box((0.0, 0.230, 0.490), (0.028, 0.022, 0.016), SLATE, bevel=0.28)
    _add_mange_scab_patch(head, (-0.016, 0.348, 0.336), (0.022, 0.008, 0.026), (8, -14, 18), mat_scab=SLATE)

    # 6) SIGNATURE LONG DROOPING FACETED SPANIEL EARS (épagneul — hanging heavy & low past jawline!)
    for side in (-1.0, 1.0):
        ear_pts = [
            (side * 0.050, 0.312, 0.344),  # ear attachment on side of cranium
            (side * 0.072, 0.292, 0.342),  # outer folded ear shoulder
            (side * 0.078, 0.244, 0.340),  # mid heavy hanging ear flap
            (side * 0.074, 0.194, 0.344),  # lower drooping flap past jaw!
            (side * 0.064, 0.152, 0.350),  # heavy rounded/faceted spaniel ear tip!
        ]
        ear_nrms = [
            (side * 0.85,  0.45, 0.10),
            (side * 0.96,  0.18, 0.08),
            (side * 0.98, -0.05, 0.08),
            (side * 0.96, -0.15, 0.12),
            (side * 0.92, -0.24, 0.16),
        ]
        head.add_cloth_strip(
            ear_pts, ear_nrms, [0.036, 0.054, 0.062, 0.056, 0.032],
            0.013, WHITE, bevel=0.24
        )
        # Slate inner ear fold & mangy ear-edge scuff
        head.add_beveled_box((side * 0.062, 0.242, 0.340), (0.010, 0.072, 0.034), SLATE, bevel=0.20)
        _add_mange_scab_patch(head, (side * 0.081, 0.220, 0.342), (0.016, 0.007, 0.022), (0, 0, -side * 86), mat_scab=SLATE)

    head_top_local = Vector((0.0, 0.358, 0.335)) - neck_pivot
    return _finalize_character(
        body, head, neck_pivot, head_top_local,
        rarm, rleg_pivot, Vector((0.066, 0.052, 0.170)), Vector((-0.066, 0.052, 0.170))
    )


# ==============================================================================
# 8. PROSECUTOR (Tall 1.88m Deeply Pleated Judicial Robe, Scarlet Sash, Accusing Hand)
# ==============================================================================

def build_prosecutor():
    pelvis_y = 0.96
    shoulder_y = 1.56
    body = SculptMesh("Body")
    lm = build_torso_core(body, pelvis_y, shoulder_y, gender="male", mat=WHITE,
                          broad_scale=1.12, waist_scale=1.10, hip_scale=1.12)

    # Imposing deeply pleated floor-length French Advocate-General judicial robe!
    # 32 radial facets = 16 crisp vertical box-pleats cascading smoothly from yoke to ankles (matching concept_characters_v2!)
    build_pleated_skirt_or_robe(
        body, shoulder_y - 0.10, 0.11,
        0.214, 0.140, 0.324, 0.234,
        mat=WHITE, mat_lining=SLATE,
        pleat_amp=0.019, pleat_freq=16, n=32, steps=12,
        front_split=False
    )
    # Crisp vertical center-front judicial robe seam ridge down the front panel
    seam_pts = [
        (0.0, shoulder_y - 0.30, 0.168),
        (0.0, 0.90, 0.205),
        (0.0, 0.50, 0.232),
        (0.0, 0.12, 0.246),
    ]
    body.add_cloth_strip(seam_pts, (0.0, 0.0, 1.0), 0.022, 0.010, WHITE, bevel=0.22)

    # Crisp twin-tabbed pleated white French judicial rabat/jabot at throat!
    build_tailored_collar_and_lapels(body, lm["neck_pos"], lm["chest_front"],
                                     style="jabot", mat=WHITE, mat_inner=SLATE)

    # Thick 3D sculpted diagonal BLOOD-SCARLET (#9E0B0F) judicial sash!
    # Hugs cleanly OUTSIDE the pleated robe over right shoulder -> across chest -> left hip -> around back!
    sh_y = lm["shoulder_y"]
    wy = lm["waist_pos"].y - 0.10
    sash_pts = [
        ( 0.148, sh_y + 0.036,  0.022),  # over right shoulder crest
        ( 0.142, sh_y - 0.025,  0.140),  # upper right chest
        ( 0.088, sh_y - 0.115,  0.168),  # right-center chest
        ( 0.012, sh_y - 0.215,  0.178),  # mid sternum diagonal
        (-0.082, sh_y - 0.335,  0.184),  # lower left ribcage
        (-0.176, wy + 0.025,    0.168),  # front left waist
        (-0.246, wy - 0.030,    0.072),  # outer left hip wrap
        (-0.248, wy - 0.048,   -0.062),  # rear left hip
        (-0.162, wy - 0.030,   -0.166),  # lower back left
        (-0.022, sh_y - 0.250, -0.174),  # mid back diagonal
        ( 0.095, sh_y - 0.100, -0.154),  # upper back right
        ( 0.144, sh_y + 0.008, -0.078),  # back right shoulder
        ( 0.148, sh_y + 0.036,  0.022),  # closed loop at shoulder
    ]
    sash_nrms = [
        ( 0.15,  0.96,  0.22),
        ( 0.32,  0.22,  0.92),
        ( 0.20,  0.10,  0.97),
        ( 0.04,  0.05,  0.99),
        (-0.22,  0.02,  0.97),
        (-0.55,  0.00,  0.84),
        (-0.92,  0.00,  0.38),
        (-0.94,  0.00, -0.34),
        (-0.55,  0.00, -0.84),
        (-0.05,  0.05, -0.99),
        ( 0.30,  0.15, -0.94),
        ( 0.35,  0.65, -0.68),
        ( 0.15,  0.96,  0.22),
    ]
    body.add_cloth_strip(sash_pts, sash_nrms, 0.118, 0.020, "Accent_ProsecutorScarlet", bevel=0.22)

    # Dark tailored trousers & welted dress oxfords peeking cleanly at front vent & hem!
    build_standing_legs(body, hip_y=0.96, hip_x=0.104, gender="male",
                        mat_leg=SLATE, mat_shoe=SLATE, trousers=True,
                        stance_x=0.024, shoe_style="oxford", start_y_override=0.35)

    # Left arm: poised wide pleated judicial bell sleeve resting slightly forward/down
    sh_l, sh_r = lm["shoulder_l"], lm["shoulder_r"]
    el_l = sh_l + Vector((-0.075, -0.26, 0.045))
    wr_l = sh_l + Vector((-0.118, -0.50, 0.175))
    build_arm_chain(body, sh_l, el_l, wr_l, side=-1.0, gender="male",
                    sleeve_style="bell_robe", mat_skin=WHITE, mat_sleeve=WHITE,
                    mat_lining=SLATE, hand_pose="relaxed")

    # RightArmGroup: DRAMATIC ACCUSATORY POINTING ARM!
    # Extended forward & slightly outward (+X) at shoulder-chest height so it NEVER hides his face/jabot
    # in front views AND delivers an unmistakable accusing point in the courtroom!
    rarm = SculptMesh("RightArmGroup", pivot_unity=sh_r)
    el_r = sh_r + Vector(( 0.088, -0.085, 0.255))
    wr_r = sh_r + Vector(( 0.042, -0.025, 0.545))
    build_arm_chain(rarm, sh_r, el_r, wr_r, side=1.0, gender="male",
                    sleeve_style="bell_robe", mat_skin=WHITE, mat_sleeve=WHITE,
                    mat_lining=SLATE, hand_pose="pointing")

    head = SculptMesh("HeadGroup")
    head_top, _ = build_chiseled_head(head, scale=1.05, gender="male", pitch_deg=4.0, mat=WHITE)
    return _finalize_character(body, head, lm["neck_pos"], head_top, rarm, sh_r, wr_r, wr_l)


# ==============================================================================
# 9 & 10. ROBOT WOMAN (Standing & Seated — Canary Bowler Hat, Angular Belted Blazer)
# ==============================================================================

def build_robot_woman(seated=False):
    pelvis_y = 0.46 if seated else 0.89
    shoulder_y = pelvis_y + 0.52
    body = SculptMesh("Body")
    lm = build_torso_core(body, pelvis_y, shoulder_y, gender="female", mat=WHITE,
                          broad_scale=1.04, waist_scale=0.87, hip_scale=0.88 if not seated else 1.02)

    # Sharp angular 1940s notched-lapel blazer (over crisp cool-white blouse — NO dark grey chest block!)
    build_tailored_collar_and_lapels(body, lm["neck_pos"], lm["chest_front"],
                                     style="notched", width=0.138, depth_y=0.22,
                                     mat=WHITE, mat_inner=SLATE)
    # Crisp slate waist belt + metallic white buckle
    wy = lm["waist_pos"].y
    _add_waist_belt(body, wy, 0.106, 0.086, mat=SLATE, buckle_mat=WHITE, height=0.038)

    if seated:
        build_seated_legs(body, pelvis_y=0.46, hip_x=0.088, gender="female",
                          mat_leg=WHITE, mat_shoe=SLATE, skirt_mat=WHITE,
                          knee_z=0.41, shoe_style="pump")
    else:
        # Tailored angular blazer peplum hem + deeply knife-pleated knee-length skirt!
        build_pleated_skirt_or_robe(
            body, wy - 0.015, wy - 0.175, 0.108, 0.088, 0.172, 0.130,
            mat=WHITE, mat_lining=SLATE, pleat_amp=0.005, pleat_freq=8, n=20, steps=4,
            front_split=True, front_split_gap=0.018, hem_thickness=0.012
        )
        build_pleated_skirt_or_robe(
            body, wy - 0.145, 0.47, 0.154, 0.118, 0.218, 0.160,
            mat=WHITE, mat_lining=SLATE, pleat_amp=0.014, pleat_freq=12, n=24, steps=7
        )
        build_standing_legs(body, hip_y=0.89, hip_x=0.086, gender="female",
                            mat_leg=WHITE, mat_shoe=SLATE, shoe_style="pump",
                            start_y_override=0.51)

    sh_l, sh_r = lm["shoulder_l"], lm["shoulder_r"]
    if seated:
        el_l = sh_l + Vector((-0.052, -0.23, 0.045))
        wr_l = Vector((-0.090, 0.625, 0.285))
        el_r = sh_r + Vector(( 0.052, -0.23, 0.045))
        wr_r = Vector(( 0.090, 0.625, 0.285))
        hpose_l, hpose_r = "lap", "lap"
    else:
        # Mechanical upright posture: left hand holds radio timetable card, right hand holds checking pencil!
        el_l = sh_l + Vector((-0.042, -0.26, 0.015))
        wr_l = sh_l + Vector((-0.018, -0.34, 0.245))
        el_r = sh_r + Vector(( 0.044, -0.26, 0.005))
        wr_r = sh_r + Vector(( 0.058, -0.49, 0.065))
        hpose_l, hpose_r = "grip", "grip"

    build_arm_chain(body, sh_l, el_l, wr_l, side=-1.0, gender="female",
                    sleeve_style="long_tailored", mat_skin=WHITE, mat_sleeve=WHITE,
                    mat_lining=SLATE, hand_pose=hpose_l)
    if not seated:
        # Detailed radio schedule card + clipped paper sheet in left hand
        card_c = wr_l + Vector((0.036, 0.025, 0.075))
        body.add_beveled_box(card_c, (0.150, 0.012, 0.205), SLATE, rot_euler_deg=(24, 0, -8), bevel=0.14)
        body.add_beveled_box(card_c + Vector((0.0, 0.008, 0.0)), (0.128, 0.006, 0.180), WHITE, rot_euler_deg=(24, 0, -8), bevel=0.10)

    rarm = SculptMesh("RightArmGroup", pivot_unity=sh_r)
    build_arm_chain(rarm, sh_r, el_r, wr_r, side=1.0, gender="female",
                    sleeve_style="long_tailored", mat_skin=WHITE, mat_sleeve=WHITE,
                    mat_lining=SLATE, hand_pose=hpose_r)
    if not seated:
        # Sharp checking pencil in right hand
        p_a = wr_r + Vector((-0.02, -0.06, 0.05))
        p_b = p_a + Vector((-0.04, 0.02, 0.13))
        rarm.add_tube([p_a, p_b], [0.0055, 0.0045], "Accent_Canary", n=6)

    head = SculptMesh("HeadGroup")
    head_top, xf = build_chiseled_head(head, scale=0.98, gender="female", mat=WHITE)
    _add_bowler_hat(head, xf, scale=0.98)
    head_top = xf((0.0, 0.372, -0.002))

    return _finalize_character(body, head, lm["neck_pos"], head_top, rarm, sh_r, wr_r, wr_l)


# ==============================================================================
# 11. CARETAKER SEATED (Vigil Room — Waistcoat + Steaming Canary Coffee Cup!)
# ==============================================================================

def build_caretaker_seated():
    pelvis_y = 0.46
    shoulder_y = pelvis_y + 0.55
    body = SculptMesh("Body")
    lm = build_torso_core(body, pelvis_y, shoulder_y, gender="male", stoop_deg=5.0,
                          mat=WHITE, broad_scale=0.98, waist_scale=1.04)

    build_tailored_collar_and_lapels(body, lm["neck_pos"], lm["chest_front"],
                                     style="shirt", mat=WHITE, mat_inner=SLATE)
    # Tailored buttoned slate waistcoat with crisp clearance over shirt + vertical row of white buttons
    wy = lm["waist_pos"].y
    vest_rings = [
        anatomical_ring(0.0, pelvis_y + 0.04, 0.014, 0.174, 0.128, n=16, back_flat=0.09),
        anatomical_ring(0.0, wy - 0.02,       0.017, 0.162, 0.124, n=16, back_flat=0.09),
        anatomical_ring(0.0, wy + 0.11,       0.021, 0.176, 0.134, n=16, back_flat=0.09),
        anatomical_ring(0.0, wy + 0.24,       0.024, 0.190, 0.140, n=16, back_flat=0.09),
    ]
    body.add_loft(vest_rings, SLATE, cap_start=True, cap_end=True)
    for by in (wy - 0.01, wy + 0.06, wy + 0.13, wy + 0.20):
        body.add_beveled_box((0.0, by, lm["chest_front"].z + 0.022), (0.014, 0.014, 0.010), WHITE, bevel=0.25)

    build_seated_legs(body, pelvis_y=0.46, hip_x=0.098, gender="male",
                      mat_leg=WHITE, mat_shoe=SLATE, trousers=True,
                      knee_z=0.43, shoe_style="oxford")

    sh_l, sh_r = lm["shoulder_l"], lm["shoulder_r"]
    el_l = sh_l + Vector((-0.055, -0.26, 0.05))
    wr_l = Vector((-0.145, 0.64, 0.30))
    build_arm_chain(body, sh_l, el_l, wr_l, side=-1.0, gender="male",
                    sleeve_style="long_tailored", mat_skin=WHITE, mat_sleeve=WHITE,
                    mat_lining=SLATE, hand_pose="lap")

    # Right arm raised naturally holding the steaming CANARY-YELLOW enameled coffee cup!
    rarm = SculptMesh("RightArmGroup", pivot_unity=sh_r)
    el_r = sh_r + Vector(( 0.065, -0.24, 0.085))
    wr_r = Vector(( 0.112, 0.845, 0.295))
    build_arm_chain(rarm, sh_r, el_r, wr_r, side=1.0, gender="male",
                    sleeve_style="long_tailored", mat_skin=WHITE, mat_sleeve=WHITE,
                    mat_lining=SLATE, hand_pose="grip")

    # Sculpted hollow-rimmed CANARY-YELLOW enameled coffee cup + C-handle + dark coffee + steam wisps!
    cup_c = wr_r + Vector((-0.060, 0.036, 0.044))
    cup_outer = [
        anatomical_ring(cup_c.x, cup_c.y - 0.046, cup_c.z, 0.034, 0.034, n=16),
        anatomical_ring(cup_c.x, cup_c.y - 0.036, cup_c.z, 0.039, 0.039, n=16),
        anatomical_ring(cup_c.x, cup_c.y + 0.010, cup_c.z, 0.045, 0.045, n=16),
        anatomical_ring(cup_c.x, cup_c.y + 0.048, cup_c.z, 0.049, 0.049, n=16),
        anatomical_ring(cup_c.x, cup_c.y + 0.052, cup_c.z, 0.051, 0.051, n=16),  # rolled lip!
        anatomical_ring(cup_c.x, cup_c.y + 0.050, cup_c.z, 0.044, 0.044, n=16),
        anatomical_ring(cup_c.x, cup_c.y + 0.036, cup_c.z, 0.042, 0.042, n=16),  # interior recess
    ]
    rarm.add_loft(cup_outer, "Accent_Canary", cap_start=True, cap_end=False)
    # Dark slate coffee surface inside cup
    cof0 = anatomical_ring(cup_c.x, cup_c.y + 0.034, cup_c.z, 0.041, 0.041, n=16)
    cof1 = anatomical_ring(cup_c.x, cup_c.y + 0.038, cup_c.z, 0.041, 0.041, n=16)
    rarm.add_loft([cof0, cof1], SLATE, cap_start=True, cap_end=True)

    # Curved sculpted cup handle
    h_pts = [
        cup_c + Vector((0.044,  0.034, 0.0)),
        cup_c + Vector((0.070,  0.026, 0.0)),
        cup_c + Vector((0.075,  0.002, 0.0)),
        cup_c + Vector((0.066, -0.022, 0.0)),
        cup_c + Vector((0.038, -0.030, 0.0)),
    ]
    rarm.add_tube(h_pts, [0.0068, 0.0072, 0.0072, 0.0070, 0.0065], "Accent_Canary", n=8)

    # Two graceful stylized rising steam wisps (matching concept_vigil_room_v2!)
    for sx, sh, phase in ((0.000, 0.25, 1.0), (-0.018, 0.19, -1.0)):
        st_pts = [
            cup_c + Vector((sx,                  0.062, 0.0)),
            cup_c + Vector((sx - 0.016 * phase,  0.062 + sh * 0.34,  0.006)),
            cup_c + Vector((sx + 0.018 * phase,  0.062 + sh * 0.68, -0.005)),
            cup_c + Vector((sx - 0.006 * phase,  0.062 + sh,         0.004)),
        ]
        rarm.add_cloth_strip(st_pts, (0.0, 0.0, 1.0), [0.012, 0.020, 0.016, 0.005], 0.005, WHITE, bevel=0.20)

    head = SculptMesh("HeadGroup")
    head_top, _ = build_chiseled_head(head, scale=1.00, gender="male", pitch_deg=4.0, yaw_deg=-10.0, mat=WHITE)
    return _finalize_character(body, head, lm["neck_pos"], head_top, rarm, sh_r, wr_r, wr_l)


# ==============================================================================
# 12. PEREZ SEATED (Vigil Room — Frail Elderly Figure + Draped Cobalt Handkerchief)
# ==============================================================================

def build_perez_seated():
    pelvis_y = 0.46
    shoulder_y = pelvis_y + 0.52
    body = SculptMesh("Body")
    lm = build_torso_core(body, pelvis_y, shoulder_y, gender="male", stoop_deg=13.0,
                          mat=WHITE, broad_scale=0.92, waist_scale=0.95)

    build_tailored_collar_and_lapels(body, lm["neck_pos"], lm["chest_front"],
                                     style="notched", width=0.14, depth_y=0.22,
                                     mat=WHITE, mat_inner=SLATE)
    build_seated_legs(body, pelvis_y=0.46, hip_x=0.094, gender="male",
                      mat_leg=WHITE, mat_shoe=SLATE, trousers=True,
                      knee_z=0.41, shoe_style="oxford")

    sh_l, sh_r = lm["shoulder_l"], lm["shoulder_r"]
    el_l = sh_l + Vector((-0.045, -0.25, 0.055))
    wr_l = Vector((-0.135, 0.625, 0.285))
    build_arm_chain(body, sh_l, el_l, wr_l, side=-1.0, gender="male",
                    sleeve_style="long_tailored", mat_skin=WHITE, mat_sleeve=WHITE,
                    mat_lining=SLATE, hand_pose="lap")

    # Right arm raised near cheek holding a richly pleated draped COBALT handkerchief!
    rarm = SculptMesh("RightArmGroup", pivot_unity=sh_r)
    el_r = sh_r + Vector(( 0.052, -0.22, 0.145))
    wr_r = Vector(( 0.068, 0.990, 0.245))
    build_arm_chain(rarm, sh_r, el_r, wr_r, side=1.0, gender="male",
                    sleeve_style="long_tailored", mat_skin=WHITE, mat_sleeve=WHITE,
                    mat_lining=SLATE, hand_pose="grip")

    # Rich 6-row x 9-col pleated draped COBALT-BLUE handkerchief cloth panel hanging from pinched grip!
    hk_top = wr_r + Vector((-0.022, 0.052, 0.036))
    hk_grid = []
    for r in range(6):
        t = r / 5.0
        half_w = 0.016 + 0.068 * (t ** 0.85)
        y = hk_top.y - t * 0.185
        z_c = hk_top.z + 0.010 * math.sin(t * math.pi)
        row = []
        for c in range(9):
            u = -1.0 + 2.0 * (c / 8.0)
            px = hk_top.x + u * half_w
            # Deep radial cloth drape pleats fanning from pinched top corner!
            fold_z = 0.018 * (0.15 + 0.85 * t) * math.cos(u * 2.5 * math.pi)
            drop_y = -0.016 * (1.0 - abs(u)) * (t ** 1.4)  # triangular pointed drape tip!
            row.append((px, y + drop_y, z_c + fold_z))
        hk_grid.append(row)
    rarm.add_cloth_panel(hk_grid, 0.008, "Accent_RaymondCobalt")

    head = SculptMesh("HeadGroup")
    head_top, _ = build_chiseled_head(head, scale=0.98, gender="male", pitch_deg=15.0, yaw_deg=8.0, mat=WHITE)
    return _finalize_character(body, head, lm["neck_pos"], head_top, rarm, sh_r, wr_r, wr_l)


# ==============================================================================
# 13. JUDGE SEATED (Courtroom — Pleated Judicial Robe, Jabot, Toque Cap, Turned Gavel)
# ==============================================================================

def build_judge_seated():
    pelvis_y = 0.46
    shoulder_y = pelvis_y + 0.58
    body = SculptMesh("Body")
    lm = build_torso_core(body, pelvis_y, shoulder_y, gender="male", mat=WHITE,
                          broad_scale=1.10, waist_scale=1.10, hip_scale=1.10)

    # Twin-tab pleated white judicial jabot + seated judicial robe
    build_tailored_collar_and_lapels(body, lm["neck_pos"], lm["chest_front"],
                                     style="jabot", mat=WHITE, mat_inner=SLATE)
    build_seated_legs(body, pelvis_y=0.46, hip_x=0.102, gender="male",
                      mat_leg=SLATE, mat_shoe=SLATE, skirt_mat=WHITE,
                      knee_z=0.42, shoe_style="oxford")

    sh_l, sh_r = lm["shoulder_l"], lm["shoulder_r"]
    el_l = sh_l + Vector((-0.065, -0.25, 0.085))
    wr_l = Vector((-0.18, 0.72, 0.34))
    build_arm_chain(body, sh_l, el_l, wr_l, side=-1.0, gender="male",
                    sleeve_style="bell_robe", mat_skin=WHITE, mat_sleeve=WHITE,
                    mat_lining=SLATE, hand_pose="lap")

    # RightArmGroup: raised judicial gavel arm!
    rarm = SculptMesh("RightArmGroup", pivot_unity=sh_r)
    el_r = sh_r + Vector(( 0.068, -0.21, 0.145))
    wr_r = Vector(( 0.21, 0.90, 0.36))
    build_arm_chain(rarm, sh_r, el_r, wr_r, side=1.0, gender="male",
                    sleeve_style="bell_robe", mat_skin=WHITE, mat_sleeve=WHITE,
                    mat_lining=SLATE, hand_pose="grip")

    # Sculpted turned magistrate gavel with tapered handle & banded barrel head!
    g_base = wr_r + Vector((0.00, -0.04, 0.01))
    g_mid = g_base + Vector((-0.01, 0.09, 0.10))
    g_tip = g_base + Vector((-0.02, 0.17, 0.19))
    rarm.add_tube([g_base, g_mid, g_tip], [0.012, 0.0095, 0.013], SLATE, n=10)
    # Turned gavel head oriented perpendicular to handle
    g_axis = Vector((1.0, 0.10, -0.12)).normalized()
    gh_pts = [g_tip + g_axis * d for d in (-0.065, -0.056, -0.032, 0.0, 0.032, 0.056, 0.065)]
    gh_rads = [0.024, 0.030, 0.028, 0.033, 0.028, 0.030, 0.024]
    rarm.add_tube(gh_pts, gh_rads, SLATE, n=12)

    head = SculptMesh("HeadGroup")
    head_top, xf = build_chiseled_head(head, scale=1.04, gender="male", pitch_deg=3.0, mat=WHITE)
    _add_judge_cap(head, xf, scale=1.04)
    head_top = xf((0.0, 0.340, -0.004))

    return _finalize_character(body, head, lm["neck_pos"], head_top, rarm, sh_r, wr_r, wr_l)


# ==============================================================================
# 14. JUROR SEATED (Courtroom Jury Box & Gallery — Tailored Monochrome Suit)
# ==============================================================================

def build_juror_seated():
    pelvis_y = 0.46
    shoulder_y = pelvis_y + 0.55
    body = SculptMesh("Body")
    lm = build_torso_core(body, pelvis_y, shoulder_y, gender="male", mat=WHITE,
                          broad_scale=1.02, waist_scale=0.98)

    build_tailored_collar_and_lapels(body, lm["neck_pos"], lm["chest_front"],
                                     style="notched", width=0.145, depth_y=0.22,
                                     mat=WHITE, mat_inner=SLATE)
    _add_necktie(body, lm["neck_pos"], lm["chest_front"], lm["waist_pos"].y + 0.04,
                 mat=SLATE, width=0.048)
    build_seated_legs(body, pelvis_y=0.46, hip_x=0.098, gender="male",
                      mat_leg=WHITE, mat_shoe=SLATE, trousers=True,
                      knee_z=0.42, shoe_style="oxford")

    sh_l, sh_r = lm["shoulder_l"], lm["shoulder_r"]
    el_l = sh_l + Vector((-0.055, -0.25, 0.06))
    wr_l = Vector((-0.14, 0.65, 0.33))
    el_r = sh_r + Vector(( 0.055, -0.25, 0.06))
    wr_r = Vector(( 0.14, 0.65, 0.33))

    build_arm_chain(body, sh_l, el_l, wr_l, side=-1.0, gender="male",
                    sleeve_style="long_tailored", mat_skin=WHITE, mat_sleeve=WHITE,
                    mat_lining=SLATE, hand_pose="lap")
    rarm = SculptMesh("RightArmGroup", pivot_unity=sh_r)
    build_arm_chain(rarm, sh_r, el_r, wr_r, side=1.0, gender="male",
                    sleeve_style="long_tailored", mat_skin=WHITE, mat_sleeve=WHITE,
                    mat_lining=SLATE, hand_pose="lap")

    head = SculptMesh("HeadGroup")
    head_top, _ = build_chiseled_head(head, scale=1.00, gender="male", mat=WHITE)
    return _finalize_character(body, head, lm["neck_pos"], head_top, rarm, sh_r, wr_r, wr_l)


# ==============================================================================
# 15. CELESTE (Standing — Bistro Waistcoat, Rolled Sleeves, Pleated Apron, SunGold Towel)
# ==============================================================================

def build_celeste():
    pelvis_y = 0.92
    shoulder_y = 1.47
    body = SculptMesh("Body")
    # Crisp slate bistro waistcoat built cleanly across mid-torso (zero white poke-through!)
    vest_bands = [SLATE, SLATE, SLATE, SLATE, SLATE, SLATE, SLATE, SLATE, WHITE, WHITE, WHITE, WHITE]
    lm = build_torso_core(body, pelvis_y, shoulder_y, gender="male", mat=WHITE,
                          broad_scale=1.04, waist_scale=1.05, hip_scale=1.04,
                          band_mats=vest_bands)

    build_tailored_collar_and_lapels(body, lm["neck_pos"], lm["chest_front"],
                                     style="shirt", mat=WHITE, mat_inner=SLATE)
    wy = lm["waist_pos"].y
    for by in (wy + 0.05, wy + 0.12, wy + 0.19, wy + 0.26):
        body.add_beveled_box((0.0, by, lm["chest_front"].z + 0.008), (0.014, 0.014, 0.010), WHITE, bevel=0.25)

    # Full pleated white bistro apron + waist sash tie!
    build_pleated_skirt_or_robe(
        body, wy + 0.01, 0.43, 0.160, 0.118, 0.212, 0.156,
        mat=WHITE, mat_lining=SLATE, pleat_amp=0.011, pleat_freq=10, n=24, steps=8,
        z_top=0.008, z_hem=0.012
    )
    _add_waist_belt(body, wy + 0.01, 0.164, 0.122, mat=WHITE, buckle_mat=WHITE, height=0.036)

    build_standing_legs(body, hip_y=pelvis_y, hip_x=0.098, gender="male",
                        mat_leg=SLATE, mat_shoe=SLATE, trousers=True,
                        stance_x=0.016, shoe_style="oxford", start_y_override=0.47)

    # Left arm bent forward carrying folded SUNGOLD café towel neatly draped over forearm!
    sh_l, sh_r = lm["shoulder_l"], lm["shoulder_r"]
    el_l = sh_l + Vector((-0.050, -0.27, 0.02))
    wr_l = sh_l + Vector((-0.015, -0.29, 0.26))
    el_r = sh_r + Vector(( 0.052, -0.27, 0.01))
    wr_r = sh_r + Vector(( 0.068, -0.52, 0.08))

    build_arm_chain(body, sh_l, el_l, wr_l, side=-1.0, gender="male",
                    sleeve_style="rolled", mat_skin=WHITE, mat_sleeve=WHITE,
                    mat_lining=SLATE, hand_pose="relaxed")

    # Rich sculpted draped SunGold café towel with soft drape folds over forearm!
    t_mid = el_l.lerp(wr_l, 0.56)
    t_grid = []
    # 9 stations curving up outer side -> over top of forearm -> down inner side
    arc = [
        (-0.054, -0.23), (-0.052, -0.11), (-0.050, 0.00), (-0.036, 0.044),
        ( 0.000,  0.054),
        ( 0.036,  0.044), ( 0.050, 0.00), ( 0.052, -0.12), ( 0.054, -0.25),
    ]
    for dx, dy in arc:
        row = []
        for c in range(7):
            u = -1.0 + 2.0 * (c / 6.0)
            dz = u * 0.068
            ripple = 0.006 * math.cos(u * 2.0 * math.pi) * (1.0 if dy < -0.02 else 0.2)
            row.append((t_mid.x + dx + ripple, t_mid.y + dy, t_mid.z + dz))
        t_grid.append(row)
    body.add_cloth_panel(t_grid, 0.011, "Accent_SunGold")

    rarm = SculptMesh("RightArmGroup", pivot_unity=sh_r)
    build_arm_chain(rarm, sh_r, el_r, wr_r, side=1.0, gender="male",
                    sleeve_style="rolled", mat_skin=WHITE, mat_sleeve=WHITE,
                    mat_lining=SLATE, hand_pose="relaxed")

    head = SculptMesh("HeadGroup")
    head_top, _ = build_chiseled_head(head, scale=1.01, gender="male", mat=WHITE)
    return _finalize_character(body, head, lm["neck_pos"], head_top, rarm, sh_r, wr_r, wr_l)


# ==============================================================================
# 16. BOSS (Standing — Double-Breasted Peaked-Lapel Suit, Terracotta Tie, Ledger)
# ==============================================================================

def build_boss():
    pelvis_y = 0.94
    shoulder_y = 1.50
    body = SculptMesh("Body")
    lm = build_torso_core(body, pelvis_y, shoulder_y, gender="male", mat=WHITE,
                          broad_scale=1.13, waist_scale=1.02, hip_scale=1.04)

    # Sharp double-breasted jacket with wide PEAKED lapels + crisp sculpted skirt hem!
    build_tailored_collar_and_lapels(body, lm["neck_pos"], lm["chest_front"],
                                     style="peaked", width=0.175, depth_y=0.26,
                                     mat=WHITE, mat_inner=SLATE)
    build_pleated_skirt_or_robe(
        body, lm["waist_pos"].y + 0.04, pelvis_y - 0.17,
        0.156, 0.114, 0.196, 0.138, mat=WHITE, mat_lining=SLATE,
        pleat_amp=0.005, pleat_freq=8, n=22, steps=5,
        front_split=True, front_split_gap=0.014, hem_thickness=0.014
    )
    # 6 double-breasted slate buttons (2 columns x 3 rows) + flap pockets
    cz = lm["chest_front"].z + 0.008
    for bx in (-0.052, 0.052):
        for by in (lm["waist_pos"].y + 0.08, lm["waist_pos"].y + 0.01, lm["waist_pos"].y - 0.06):
            body.add_beveled_box((bx, by, cz - 0.004), (0.016, 0.016, 0.010), SLATE, bevel=0.25)
    for side in (-1.0, 1.0):
        body.add_beveled_box((side * 0.125, pelvis_y - 0.03, 0.112), (0.082, 0.026, 0.012), WHITE,
                             rot_euler_deg=(0, side * 28, 0), bevel=0.18)

    # Mat_CoralTerracotta executive necktie!
    _add_necktie(body, lm["neck_pos"], lm["chest_front"], lm["waist_pos"].y + 0.04,
                 mat="Mat_CoralTerracotta", width=0.058)

    build_standing_legs(body, hip_y=pelvis_y, hip_x=0.102, gender="male",
                        mat_leg=WHITE, mat_shoe=SLATE, trousers=True,
                        stance_x=0.016, shoe_style="oxford")

    sh_l, sh_r = lm["shoulder_l"], lm["shoulder_r"]
    el_l = sh_l + Vector((-0.052, -0.27, 0.01))
    wr_l = sh_l + Vector((-0.048, -0.46, 0.14))
    el_r = sh_r + Vector(( 0.055, -0.28, -0.01))
    wr_r = sh_r + Vector(( 0.068, -0.55, 0.04))

    build_arm_chain(body, sh_l, el_l, wr_l, side=-1.0, gender="male",
                    sleeve_style="long_tailored", mat_skin=WHITE, mat_sleeve=WHITE,
                    mat_lining=SLATE, hand_pose="grip")
    # Detailed shipping-office bound ledger (hardcover + white page block!)
    led_c = wr_l + Vector((0.024, 0.02, 0.05))
    body.add_beveled_box(led_c, (0.044, 0.285, 0.215), SLATE, bevel=0.12)
    body.add_beveled_box(led_c + Vector((0.004, 0.0, 0.006)), (0.032, 0.268, 0.205), WHITE, bevel=0.08)

    rarm = SculptMesh("RightArmGroup", pivot_unity=sh_r)
    build_arm_chain(rarm, sh_r, el_r, wr_r, side=1.0, gender="male",
                    sleeve_style="long_tailored", mat_skin=WHITE, mat_sleeve=WHITE,
                    mat_lining=SLATE, hand_pose="relaxed")

    head = SculptMesh("HeadGroup")
    head_top, _ = build_chiseled_head(head, scale=1.03, gender="male", mat=WHITE)
    return _finalize_character(body, head, lm["neck_pos"], head_top, rarm, sh_r, wr_r, wr_l)


# ==============================================================================
# 17. CHAPLAIN (Standing — Pleated Priest Cassock, Cincture Sash, Golden Cross)
# ==============================================================================

def build_chaplain():
    pelvis_y = 0.96
    shoulder_y = 1.54
    body = SculptMesh("Body")
    lm = build_torso_core(body, pelvis_y, shoulder_y, gender="male", mat=WHITE,
                          broad_scale=1.02, waist_scale=0.96, hip_scale=1.02)

    # Roman clerical standing collar + crisp white tab
    build_tailored_collar_and_lapels(body, lm["neck_pos"], lm["chest_front"],
                                     style="roman", mat=WHITE, mat_inner=SLATE)

    # Full-length deeply pleated priest cassock down to ankles (y=0.10m)
    wy = lm["waist_pos"].y
    build_pleated_skirt_or_robe(
        body, wy + 0.04, 0.10, 0.142, 0.106, 0.264, 0.194,
        mat=WHITE, mat_lining=SLATE, pleat_amp=0.015, pleat_freq=12, n=26, steps=10
    )

    # Sculpted slate fascia/cincture waist sash + two hanging tasseled tails at left hip!
    c_rings = [
        anatomical_ring(0.0, wy - 0.034, 0.0, 0.150, 0.112, n=18, back_flat=0.08),
        anatomical_ring(0.0, wy - 0.022, 0.0, 0.154, 0.115, n=18, back_flat=0.08),
        anatomical_ring(0.0, wy + 0.022, 0.0, 0.152, 0.114, n=18, back_flat=0.08),
        anatomical_ring(0.0, wy + 0.034, 0.0, 0.148, 0.110, n=18, back_flat=0.08),
    ]
    body.add_loft(c_rings, SLATE, cap_start=True, cap_end=True)
    for tx, ty_len in ((-0.128, 0.34), (-0.156, 0.28)):
        tail_pts = [
            (tx,        wy - 0.02, 0.082),
            (tx - 0.012, wy - ty_len * 0.5, 0.104),
            (tx - 0.024, wy - ty_len,       0.122),
        ]
        body.add_cloth_strip(tail_pts, (-0.55, 0.0, 0.84), [0.038, 0.042, 0.046], 0.010, SLATE, bevel=0.20)

    # Gleaming 3D beveled GOLDEN PECTORAL CROSS (Accent_SunGold) hanging on cord!
    cy = lm["chest_front"].y - 0.065
    cz = lm["chest_front"].z + 0.016
    body.add_beveled_box((0.0, cy, cz), (0.026, 0.170, 0.018), "Accent_SunGold", bevel=0.24)
    body.add_beveled_box((0.0, cy + 0.030, cz), (0.116, 0.026, 0.018), "Accent_SunGold", bevel=0.24)
    # Inner decorative cross boss
    body.add_beveled_box((0.0, cy + 0.030, cz + 0.008), (0.034, 0.034, 0.012), "Accent_SunGold", bevel=0.25)
    cord_pts = [
        (-0.064, lm["neck_pos"].y - 0.008, lm["neck_pos"].z + 0.012),
        (-0.048, cy + 0.16, cz - 0.004),
        (-0.024, cy + 0.10, cz),
        ( 0.000, cy + 0.082, cz),
        ( 0.024, cy + 0.10, cz),
        ( 0.048, cy + 0.16, cz - 0.004),
        ( 0.064, lm["neck_pos"].y - 0.008, lm["neck_pos"].z + 0.012),
    ]
    body.add_tube(cord_pts, [0.0052] * len(cord_pts), "Accent_SunGold", n=8)

    build_standing_legs(body, hip_y=pelvis_y, hip_x=0.098, gender="male",
                        mat_leg=SLATE, mat_shoe=SLATE, trousers=True,
                        stance_x=0.012, shoe_style="oxford", start_y_override=0.16)

    sh_l, sh_r = lm["shoulder_l"], lm["shoulder_r"]
    el_l = sh_l + Vector((-0.048, -0.28, 0.045))
    wr_l = sh_l + Vector(( 0.025, -0.45, 0.215))
    el_r = sh_r + Vector(( 0.048, -0.28, 0.045))
    wr_r = sh_r + Vector((-0.025, -0.45, 0.215))

    build_arm_chain(body, sh_l, el_l, wr_l, side=-1.0, gender="male",
                    sleeve_style="long_tailored", mat_skin=WHITE, mat_sleeve=WHITE,
                    mat_lining=SLATE, hand_pose="relaxed")
    rarm = SculptMesh("RightArmGroup", pivot_unity=sh_r)
    build_arm_chain(rarm, sh_r, el_r, wr_r, side=1.0, gender="male",
                    sleeve_style="long_tailored", mat_skin=WHITE, mat_sleeve=WHITE,
                    mat_lining=SLATE, hand_pose="relaxed")

    head = SculptMesh("HeadGroup")
    head_top, _ = build_chiseled_head(head, scale=1.02, gender="male", pitch_deg=5.0, mat=WHITE)
    return _finalize_character(body, head, lm["neck_pos"], head_top, rarm, sh_r, wr_r, wr_l)


# ==============================================================================
# 18. MUSA (Beach Arab — Sculpted Turquoise Summer Attire + Gleaming Faceted Knife!)
# ==============================================================================

def build_musa():
    pelvis_y = 0.91
    shoulder_y = 1.46
    body = SculptMesh("Body")

    # Sculpted lean athletic torso with draped Turquoise Sea waist sash & loose summer shorts
    T = "Mat_TurquoiseSea"
    torso_bands = [T, T, T, T, WHITE, WHITE, WHITE, WHITE, WHITE, WHITE, WHITE, WHITE]
    lm = build_torso_core(body, pelvis_y, shoulder_y, gender="male", mat=WHITE,
                          broad_scale=1.01, waist_scale=0.89, hip_scale=0.96,
                          band_mats=torso_bands)

    # Draped sculpted turquoise waist-wrap sash + loose pleated beach shorts!
    wy = lm["waist_pos"].y
    sash_rings = [
        anatomical_ring(0.0, pelvis_y - 0.09, 0.0, 0.178, 0.122, n=18, back_flat=0.08, pleat_amp=0.005, pleat_freq=8),
        anatomical_ring(0.0, pelvis_y + 0.01, 0.0, 0.174, 0.118, n=18, back_flat=0.08, pleat_amp=0.004, pleat_freq=8),
        anatomical_ring(0.0, wy - 0.02,       0.0, 0.156, 0.110, n=18, back_flat=0.08),
        anatomical_ring(0.0, wy + 0.04,       0.0, 0.144, 0.104, n=18, back_flat=0.08),
    ]
    body.add_loft(sash_rings, T, cap_start=True, cap_end=True)

    for side in (-1.0, 1.0):
        # Align shorts tubes cleanly along Musa's athletic wider stance legs with generous clearance!
        sh_pts = [
            (side * 0.096, pelvis_y + 0.03,  0.002),
            (side * 0.108, pelvis_y - 0.10,  0.008 + side * 0.006),
            (side * 0.116, pelvis_y - 0.23,  0.014 + side * 0.012),
            (side * 0.122, pelvis_y - 0.35,  0.018 + side * 0.016),
        ]
        body.add_tube(sh_pts, [(0.108, 0.114), (0.106, 0.112), (0.102, 0.108), (0.096, 0.102)], T, n=14)

    # Athletic defensive beach stance planted strictly at y = 0.000m!
    build_standing_legs(body, hip_y=pelvis_y, hip_x=0.098, gender="male",
                        mat_leg=WHITE, mat_shoe=SLATE, trousers=False,
                        stance_x=0.058, stance_z=0.035, shoe_style="sandal")

    sh_l, sh_r = lm["shoulder_l"], lm["shoulder_r"]
    el_l = sh_l + Vector((-0.075, -0.25, 0.045))
    wr_l = sh_l + Vector((-0.122, -0.44, 0.185))
    build_arm_chain(body, sh_l, el_l, wr_l, side=-1.0, gender="male",
                    sleeve_style="bare", mat_skin=WHITE, hand_pose="relaxed")

    # RightArmGroup: taut defensive stance gripping GLEAMING DIAMOND-FACETED KNIFE!
    rarm = SculptMesh("RightArmGroup", pivot_unity=sh_r)
    el_r = sh_r + Vector(( 0.076, -0.23, 0.095))
    wr_r = sh_r + Vector(( 0.036, -0.28, 0.345))
    build_arm_chain(rarm, sh_r, el_r, wr_r, side=1.0, gender="male",
                    sleeve_style="bare", mat_skin=WHITE, hand_pose="grip")

    # Detailed switchblade/dagger: pommel + contoured slate handle + bolster guard + razor-crisp diamond blade!
    k_dir = Vector((0.22, 0.36, 0.90)).normalized()
    k_up = Vector((0.0, 1.0, 0.0))
    k_side = k_dir.cross(k_up).normalized()
    k_up = k_side.cross(k_dir).normalized()

    k_pom = wr_r - k_dir * 0.045 + Vector((0.0, 0.0, 0.04))
    k_guard = k_pom + k_dir * 0.125
    k_tip = k_guard + k_dir * 0.275

    rarm.add_tube(
        [k_pom, k_pom.lerp(k_guard, 0.45), k_guard],
        [(0.013, 0.018), (0.015, 0.021), (0.014, 0.019)],
        SLATE, n=10
    )
    rarm.add_beveled_box(k_guard, (0.056, 0.032, 0.018), SLATE, rot_euler_deg=(-22, 12, 0), bevel=0.22)

    # High-precision hollow-ground 6-facet diamond blade (Accent_BladeWhite catching 42C sunlight!)
    blade_stations = [
        (0.00, 0.009, 0.026, 0.024),
        (0.28, 0.008, 0.025, 0.022),
        (0.58, 0.006, 0.021, 0.018),
        (0.84, 0.004, 0.013, 0.011),
        (1.00, 0.001, 0.002, 0.002),
    ]
    b_rings = []
    for f, hw, h_up, h_dn in blade_stations:
        c = k_guard.lerp(k_tip, f)
        b_rings.append([
            c - k_side * hw,
            c - k_side * (hw * 0.45) + k_up * (h_up * 0.55),
            c + k_up * h_up,
            c + k_side * (hw * 0.45) + k_up * (h_up * 0.55),
            c + k_side * hw,
            c - k_up * h_dn,
        ])
    rarm.add_loft(b_rings, "Accent_BladeWhite", cap_start=True, cap_end=True)

    head = SculptMesh("HeadGroup")
    head_top, _ = build_chiseled_head(head, scale=1.00, gender="male", pitch_deg=3.0, mat=WHITE)
    return _finalize_character(body, head, lm["neck_pos"], head_top, rarm, sh_r, wr_r, wr_l)


# ==============================================================================
# COMPLETE 18-CHARACTER REGISTRY
# ==============================================================================

CHARACTER_REGISTRY = [
    ("Char_Nurse",              lambda: build_nurse(seated=False),       False),
    ("Char_Nurse_Seated",       lambda: build_nurse(seated=True),        True),
    ("Char_Marie",              lambda: build_marie(seated=False),       False),
    ("Char_Marie_Seated",       lambda: build_marie(seated=True),        True),
    ("Char_Raymond",            build_raymond,                           False),
    ("Char_Salamano",           build_salamano,                          False),
    ("Char_SalamanoDog",        build_salamano_dog,                      False),
    ("Char_Prosecutor",         build_prosecutor,                        False),
    ("Char_RobotWoman",         lambda: build_robot_woman(seated=False), False),
    ("Char_RobotWoman_Seated",  lambda: build_robot_woman(seated=True),  True),
    ("Char_Caretaker_Seated",   build_caretaker_seated,                  True),
    ("Char_Perez_Seated",       build_perez_seated,                      True),
    ("Char_Judge_Seated",       build_judge_seated,                      True),
    ("Char_Juror_Seated",       build_juror_seated,                      True),
    ("Char_Celeste",            build_celeste,                           False),
    ("Char_Boss",               build_boss,                              False),
    ("Char_Chaplain",           build_chaplain,                          False),
    ("Char_Musa",               build_musa,                              False),
]
