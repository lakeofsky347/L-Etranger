"""
All 18 bespoke sculpted character builders for Outstander V3.
Closely matches the user-approved concept art:
  - concept_characters_v2 (Nurse, Marie, Raymond, Salamano + Dog, Prosecutor)
  - concept_courtroom_v2_final (Prosecutor pointing, Judge, RobotWoman yellow bowler, Nurse, Jurors)
  - concept_vigil_room_v2 (Caretaker yellow coffee cup, Nurse red bandage, Perez cobalt handkerchief)

Every character exports top-level FBX nodes:
  - Body              (mesh at 0,0,0; feet at y=0.00m; seated pelvis underside at y=0.46m; facing Unity +Z)
  - HeadGroup         (mesh pivoted at base of neck for Marionette head jerks)
      └── HeadAnchor  (empty at crown of head for silver marionette string)
  - RightArmGroup     (mesh pivoted at right shoulder for Prosecutor pointing / Judge gavel)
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
    create_empty,
)

WHITE = "Mat_ActorCoolWhite"
SLATE = "Mat_ActorCoolSlate"


# ==============================================================================
# SHARED ACCESSORY / GARMENT SCULPTING HELPERS
# ==============================================================================

def _add_nurse_cap_and_bandage(head_mesh, xf, scale=1.0):
    """
    Crisp sculpted nurse cap perched on upper crown + PURE TRUE RED (#E60012)
    horizontal folded bandage wrapped tightly across upper face/eyes with subtle back tie tails.
    """
    s = scale
    # 1) Sculpted Nurse Cap (angular faceted folded crown sitting high on back-top of head)
    cap_slices = [
        (0.240, -0.015, 0.072, 0.056),
        (0.278, -0.022, 0.084, 0.050),
        (0.326, -0.032, 0.082, 0.042),
        (0.354, -0.038, 0.064, 0.030),
    ]
    cap_rings = []
    for y, cz, rx, rz in cap_slices:
        r = anatomical_ring(0.0, y * s, cz * s, rx * s, rz * s, n=8, back_flat=0.22)
        cap_rings.append([xf(p) for p in r])
    head_mesh.add_loft(cap_rings, WHITE, cap_start=True, cap_end=True)

    # Turned front brim cuff ridge on nurse cap
    brim_pts = [
        xf((-0.078 * s, 0.272 * s, 0.022 * s)),
        xf((-0.042 * s, 0.280 * s, 0.048 * s)),
        xf(( 0.000 * s, 0.282 * s, 0.056 * s)),
        xf(( 0.042 * s, 0.280 * s, 0.048 * s)),
        xf(( 0.078 * s, 0.272 * s, 0.022 * s)),
    ]
    head_mesh.add_ribbon(brim_pts, 0.038 * s, 0.014 * s, WHITE, up_hint=(0, 1, 0))

    # 2) PURE TRUE RED horizontal folded facial bandage across upper face/eyes (Accent_NurseRed)
    # Two subtly overlapped angled cloth bands for realistic folded gauze look
    band_slices = [
        (0.162, 0.010, 0.079, 0.100),
        (0.178, 0.011, 0.082, 0.105),
        (0.194, 0.010, 0.083, 0.106),
        (0.214, 0.008, 0.081, 0.104),
        (0.228, 0.006, 0.078, 0.100),
    ]
    band_rings = []
    for idx, (y, cz, rx, rz) in enumerate(band_slices):
        # Slight organic diagonal fold crease across middle of bandage
        tilt = 2.5 if idx % 2 == 0 else -1.8
        r = anatomical_ring(0.0, y * s, cz * s, rx * s, rz * s, n=10,
                            front_pinch=0.06, crease_front=0.007 * s, pitch_deg=tilt)
        band_rings.append([xf(p) for p in r])
    head_mesh.add_loft(band_rings, "Accent_NurseRed", cap_start=True, cap_end=True)

    # Small folded bandage knot & trailing cloth tails at back-left of head (like concept_courtroom_v2)
    knot_c = xf((-0.024 * s, 0.190 * s, -0.098 * s))
    head_mesh.add_faceted_box(knot_c, (0.034 * s, 0.036 * s, 0.026 * s), "Accent_NurseRed")
    for side_t, dy_t in ((-0.018, -0.068), (0.014, -0.054)):
        t_pts = [
            xf((-0.022 * s, 0.186 * s, -0.102 * s)),
            xf((-0.022 * s + side_t * s, 0.186 * s + dy_t * 0.55 * s, -0.118 * s)),
            xf((-0.022 * s + side_t * 1.45 * s, 0.186 * s + dy_t * s, -0.124 * s)),
        ]
        head_mesh.add_ribbon(t_pts, [0.024 * s, 0.020 * s, 0.014 * s], 0.008 * s,
                             "Accent_NurseRed", up_hint=(0, 0, -1))


def _add_marie_wavy_bob(head_mesh, xf, scale=1.0):
    """
    Sculpted faceted wavy bob hair framing Marie's chiseled head (matching concept_characters_v2).
    """
    s = scale
    # Sculpted side-parted wavy crown + full back bob shell enveloping top/sides/back of cranium
    # Open at the front face so the chiseled face plane reads crisply!
    wave_levels = [
        (0.112, -0.028, 0.074, 0.088, 0.58),  # nape bob tips curling gently inward
        (0.148, -0.020, 0.094, 0.102, 0.52),  # voluminous lower wave
        (0.186, -0.012, 0.092, 0.106, 0.44),  # mid-cheek wave tuck
        (0.224, -0.008, 0.098, 0.110, 0.34),  # temple wave crest
        (0.262, -0.008, 0.086, 0.104, 0.12),  # upper crown volume
        (0.294, -0.010, 0.060, 0.076, -0.20), # sculpted top wave
        (0.312, -0.012, 0.028, 0.042, -0.40), # apex
    ]
    # Build sculpted outer bob shell (open horseshoe on lower rings, closed on crown)
    # Use a full sculpted shell shifted slightly back + sculpted front side-swept fringe wave!
    rings = []
    for y, cz, rx, rz, front_cut in wave_levels:
        ring = []
        n = 12
        for k in range(n):
            ang = 2.0 * math.pi * k / n
            ca, sa = math.cos(ang), math.sin(ang)
            # Push front vertices slightly back behind cheekbones on lower face so face shows cleanly
            r_x = rx * s
            r_z = rz * s
            if sa > 0.25 and front_cut > 0.2:
                # Pull front hair inward behind face plane while flaring cheek waves
                r_z *= (1.0 - 0.52 * front_cut * sa)
                r_x *= (1.0 + 0.06 * math.sin(y * 32.0))
            lx = ca * r_x
            lz = cz * s + sa * r_z
            ring.append(xf((lx, y * s, lz)))
        rings.append(ring)
    head_mesh.add_loft(rings, WHITE, cap_start=True, cap_end=True)

    # Iconic asymmetric side-swept sculpted forehead wave (top-right across brow)
    wave_pts = [
        xf((-0.068 * s, 0.236 * s, 0.068 * s)),
        xf((-0.018 * s, 0.254 * s, 0.096 * s)),
        xf(( 0.044 * s, 0.246 * s, 0.088 * s)),
        xf(( 0.084 * s, 0.210 * s, 0.048 * s)),
        xf(( 0.086 * s, 0.158 * s, 0.016 * s)),
    ]
    head_mesh.add_tube(
        wave_pts,
        [(0.020 * s, 0.018 * s), (0.028 * s, 0.022 * s), (0.030 * s, 0.024 * s),
         (0.026 * s, 0.022 * s), (0.018 * s, 0.016 * s)],
        WHITE, n=6
    )
    # Left temple tucked wave
    wave_l = [
        xf((-0.066 * s, 0.242 * s, 0.056 * s)),
        xf((-0.086 * s, 0.200 * s, 0.032 * s)),
        xf((-0.084 * s, 0.148 * s, 0.008 * s)),
    ]
    head_mesh.add_tube(wave_l, [0.022 * s, 0.026 * s, 0.018 * s], WHITE, n=6)


def _add_bowler_hat(head_mesh, xf, scale=1.0):
    """
    Iconic CANARY-YELLOW (#F5D316) bowler hat with curled upturned brim, dark slate hatband,
    and crisp faceted dome crown (matching concept_courtroom_v2_final!).
    """
    s = scale
    # Sculpted curved upturned bowler brim (12-sided faceted ring loft)
    brim_y = 0.236 * s
    brim_profiles = [
        # (rx, rz, y_offset) -> inner band -> flat mid-brim -> curled outer lip -> underside return
        (0.078, 0.096, 0.000),
        (0.118, 0.136, -0.004),
        (0.142, 0.160,  0.010),  # crisp curled brim lip!
        (0.144, 0.162,  0.020),
        (0.122, 0.140,  0.006),
        (0.082, 0.100,  0.008),
    ]
    brim_rings = []
    for rx, rz, dy in brim_profiles:
        ring = []
        for k in range(12):
            ang = 2.0 * math.pi * k / 12
            ca, sa = math.cos(ang), math.sin(ang)
            # Subtle classic bowler curl: higher on left/right sides!
            side_curl = (ca * ca) * 0.012 * s if rx > 0.11 else 0.0
            ring.append(xf((ca * rx * s, brim_y + dy * s + side_curl, -0.002 * s + sa * rz * s)))
        brim_rings.append(ring)
    head_mesh.add_loft(brim_rings, "Accent_Canary", cap_start=False, cap_end=False)

    # Dark slate ribbon hatband around base of crown
    band_r0 = [xf(p) for p in anatomical_ring(0.0, 0.242 * s, -0.002 * s, 0.084 * s, 0.103 * s, n=12)]
    band_r1 = [xf(p) for p in anatomical_ring(0.0, 0.264 * s, -0.002 * s, 0.083 * s, 0.102 * s, n=12)]
    head_mesh.add_loft([band_r0, band_r1], SLATE, cap_start=True, cap_end=True)

    # Sculpted faceted bowler dome crown (Accent_Canary)
    crown_slices = [
        (0.260, 0.081, 0.100),
        (0.296, 0.080, 0.098),
        (0.328, 0.072, 0.088),
        (0.352, 0.054, 0.066),
        (0.366, 0.028, 0.036),
    ]
    crown_rings = [
        [xf(p) for p in anatomical_ring(0.0, y * s, -0.002 * s, rx * s, rz * s, n=12)]
        for (y, rx, rz) in crown_slices
    ]
    head_mesh.add_loft(crown_rings, "Accent_Canary", cap_start=True, cap_end=True)


def _add_judge_cap(head_mesh, xf, scale=1.0):
    """Dignified French magistrate sculpted faceted toque cap (Mat_ActorCoolSlate)."""
    s = scale
    slices = [
        (0.236, 0.078, 0.098),
        (0.272, 0.086, 0.104),
        (0.314, 0.088, 0.104),
        (0.328, 0.076, 0.090),
    ]
    rings = [
        [xf(p) for p in anatomical_ring(0.0, y * s, -0.004 * s, rx * s, rz * s, n=10)]
        for (y, rx, rz) in slices
    ]
    head_mesh.add_loft(rings, SLATE, cap_start=True, cap_end=True)


def _add_flared_skirt(body, waist_y, hem_y, waist_rx, waist_rz, hem_rx, hem_rz,
                      mat=WHITE, pleats=0.0, band_mats=None, n=12, z_off=0.0):
    """Continuous multi-slice flared A-line skirt or full-length robe lower shell."""
    steps = len(band_mats) if band_mats is not None else 5
    rings = []
    for i in range(steps + 1):
        t = i / steps
        y = waist_y + (hem_y - waist_y) * t
        # Graceful subtle A-line flare curve
        flare = t ** 0.92
        rx = waist_rx + (hem_rx - waist_rx) * flare
        rz = waist_rz + (hem_rz - waist_rz) * flare
        p_amp = pleats * (0.25 + 0.75 * t)
        rings.append(anatomical_ring(0.0, y, z_off, rx, rz, n=n, back_flat=0.06, pleat_amp=p_amp))
    body.add_loft(rings, mat, cap_start=True, cap_end=True, ring_mats=band_mats)


def _add_necktie(body, neck_pos, chest_front, waist_y, mat, width=0.056):
    """Crisp sculpted faceted necktie with knot & tapered diamond blade."""
    ny = neck_pos.y - 0.015
    cz = chest_front.z + 0.012
    # Sculpted triangular tie knot
    body.add_faceted_box((0.0, ny - 0.018, cz + 0.004), (0.044, 0.042, 0.026), mat, taper_top=1.25)
    # Tapered tie blade descending smoothly over sternum to waist
    pts = [
        (0.0, ny - 0.036, cz + 0.008),
        (0.0, ny - 0.130, cz + 0.014),
        (0.0, ny - 0.260, cz + 0.006),
        (0.0, waist_y + 0.065, cz - 0.004),
        (0.0, waist_y + 0.020, cz - 0.006),
    ]
    widths = [0.032, width * 0.85, width, width * 0.92, 0.010]
    body.add_ribbon(pts, widths, 0.012, mat, up_hint=(0, 0, 1))


def _finalize_character(body_mesh, head_mesh, head_pivot, head_top_local,
                        rarm_mesh, rarm_pivot, rwrist_world, lwrist_world):
    """
    Finalize top-level FBX objects with exact required hierarchy:
      Body (0,0,0)
      HeadGroup (at neck base) -> HeadAnchor (at crown of head)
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
# 1 & 2. NURSE (Standing & Seated)
# ==============================================================================

def build_nurse(seated=False):
    pelvis_y = 0.46 if seated else 0.90
    shoulder_y = pelvis_y + 0.53
    body = SculptMesh("Body")
    lm = build_torso_core(body, pelvis_y, shoulder_y, gender="female", mat=WHITE,
                          waist_scale=0.92, hip_scale=1.04)

    # Tailored Nurse V-neck lapel collar + cinched uniform belt
    build_tailored_collar_and_lapels(body, lm["neck_pos"], lm["chest_front"],
                                     style="v_nurse", mat=WHITE, mat_inner=SLATE)
    # Subtle waist seam belt
    wy = lm["waist_pos"].y
    belt0 = anatomical_ring(0.0, wy - 0.018, 0.0, 0.108, 0.088, n=10)
    belt1 = anatomical_ring(0.0, wy + 0.018, 0.0, 0.110, 0.089, n=10)
    body.add_loft([belt0, belt1], WHITE, cap_start=True, cap_end=True)

    if seated:
        build_seated_legs(body, pelvis_y=0.46, hip_x=0.090, gender="female",
                          mat_leg=WHITE, mat_shoe=SLATE, skirt_mat=WHITE, knee_z=0.41)
    else:
        # Tailored flared knee-length A-line nurse skirt (concept_characters_v2 leftmost!)
        _add_flared_skirt(body, wy - 0.01, 0.48, 0.108, 0.088, 0.215, 0.165,
                          mat=WHITE, pleats=0.008, n=10)
        build_standing_legs(body, hip_y=0.90, hip_x=0.088, gender="female",
                            mat_leg=WHITE, mat_shoe=SLATE, start_y_override=0.52)

    # Left arm (part of Body) & Right arm (RightArmGroup pivoted at right shoulder)
    sh_l = lm["shoulder_l"]
    sh_r = lm["shoulder_r"]
    if seated:
        el_l = sh_l + Vector((-0.055, -0.24, 0.04))
        wr_l = Vector((-0.095, 0.63, 0.27))
        el_r = sh_r + Vector(( 0.055, -0.24, 0.04))
        wr_r = Vector(( 0.095, 0.63, 0.27))
        hpose = "lap"
    else:
        el_l = sh_l + Vector((-0.045, -0.27, -0.015))
        wr_l = sh_l + Vector((-0.072, -0.52,  0.032))
        el_r = sh_r + Vector(( 0.045, -0.27, -0.015))
        wr_r = sh_r + Vector(( 0.072, -0.52,  0.032))
        hpose = "relaxed"

    build_arm_chain(body, sh_l, el_l, wr_l, side=-1.0, gender="female",
                    sleeve_style="short_cuff", mat_skin=WHITE, mat_sleeve=WHITE, hand_pose=hpose)

    rarm = SculptMesh("RightArmGroup", pivot_unity=sh_r)
    build_arm_chain(rarm, sh_r, el_r, wr_r, side=1.0, gender="female",
                    sleeve_style="short_cuff", mat_skin=WHITE, mat_sleeve=WHITE, hand_pose=hpose)

    head = SculptMesh("HeadGroup")
    head_top, xf = build_chiseled_head(head, scale=0.98, gender="female", mat=WHITE)
    _add_nurse_cap_and_bandage(head, xf, scale=0.98)
    head_top = xf((0.0, 0.352, -0.022))

    return _finalize_character(body, head, lm["neck_pos"], head_top, rarm, sh_r, wr_r, wr_l)


# ==============================================================================
# 3 & 4. MARIE (Standing & Seated)
# ==============================================================================

def build_marie(seated=False):
    pelvis_y = 0.46 if seated else 0.89
    shoulder_y = pelvis_y + 0.52
    body = SculptMesh("Body")

    # Marie's iconic Orange & Crimson horizontal striped sleeveless A-line sundress!
    # Torso core gets alternating horizontal dress bands from hip to upper chest, with bare cool-white collarbones/neck!
    O = "Accent_MarieOrange"
    C = "Accent_MarieCrimson"
    torso_bands = [O, C, O, C, O, WHITE, WHITE]  # 7 bands between 8 rings in build_torso_core!
    lm = build_torso_core(body, pelvis_y, shoulder_y, gender="female", mat=WHITE,
                          waist_scale=0.88, hip_scale=1.02, band_mats=torso_bands)

    # Sleeveless V-neck shoulder straps flowing smoothly from bodice up over collarbones!
    ny = lm["neck_pos"].y
    cz = lm["chest_front"].z
    for side in (-1.0, 1.0):
        strap_pts = [
            (side * 0.078, ny - 0.145, cz + 0.002),
            (side * 0.098, ny - 0.068, cz - 0.020),
            (side * 0.106, ny - 0.022, -0.002),
            (side * 0.095, ny - 0.072, -0.074),
            (side * 0.078, ny - 0.145, -0.086),
        ]
        body.add_ribbon(strap_pts, [0.044, 0.036, 0.030, 0.034, 0.042], 0.012, O, up_hint=(0, 1, 0))
    # Crisp bare V-neck neckline reveal at upper chest (cool grey-white skin)
    body.add_faceted_box((0.0, ny - 0.095, cz - 0.004), (0.064, 0.100, 0.020), WHITE, taper_top=1.55)

    if seated:
        build_seated_legs(body, pelvis_y=0.46, hip_x=0.088, gender="female",
                          mat_leg=WHITE, mat_shoe=SLATE,
                          skirt_stripes=[C, O, C, O, C], knee_z=0.41)
    else:
        # Seamless continuous flared A-line sundress skirt with 6 crisp alternating orange/crimson bands!
        wy = lm["waist_pos"].y
        _add_flared_skirt(body, wy + 0.01, 0.50, 0.102, 0.084, 0.232, 0.168,
                          mat=O, pleats=0.005, band_mats=[C, O, C, O, C, O], n=12)
        build_standing_legs(body, hip_y=0.89, hip_x=0.086, gender="female",
                            mat_leg=WHITE, mat_shoe=SLATE, start_y_override=0.54)

    # Graceful slender bare arms
    sh_l, sh_r = lm["shoulder_l"], lm["shoulder_r"]
    if seated:
        el_l = sh_l + Vector((-0.052, -0.23, 0.04))
        wr_l = Vector((-0.095, 0.62, 0.27))
        el_r = sh_r + Vector(( 0.052, -0.23, 0.04))
        wr_r = Vector(( 0.095, 0.62, 0.27))
        hpose = "lap"
    else:
        el_l = sh_l + Vector((-0.048, -0.26, -0.012))
        wr_l = sh_l + Vector((-0.076, -0.51,  0.036))
        el_r = sh_r + Vector(( 0.048, -0.26, -0.012))
        wr_r = sh_r + Vector(( 0.076, -0.51,  0.036))
        hpose = "relaxed"

    build_arm_chain(body, sh_l, el_l, wr_l, side=-1.0, gender="female",
                    sleeve_style="bare", mat_skin=WHITE, hand_pose=hpose)
    rarm = SculptMesh("RightArmGroup", pivot_unity=sh_r)
    build_arm_chain(rarm, sh_r, el_r, wr_r, side=1.0, gender="female",
                    sleeve_style="bare", mat_skin=WHITE, hand_pose=hpose)

    head = SculptMesh("HeadGroup")
    head_top, xf = build_chiseled_head(head, scale=0.97, gender="female", mat=WHITE)
    _add_marie_wavy_bob(head, xf, scale=0.97)
    head_top = xf((0.0, 0.308, -0.006))

    return _finalize_character(body, head, lm["neck_pos"], head_top, rarm, sh_r, wr_r, wr_l)


# ==============================================================================
# 5. RAYMOND (Standing — Cobalt Tie + Magenta Wrapped Left Hand)
# ==============================================================================

def build_raymond():
    pelvis_y = 0.94
    shoulder_y = 1.50
    body = SculptMesh("Body")
    lm = build_torso_core(body, pelvis_y, shoulder_y, gender="male", mat=WHITE,
                          broad_scale=1.07, waist_scale=0.92, hip_scale=0.98)

    # Crisp collared shirt + Cobalt blue necktie + tailored high-waist beltline + creased trousers
    build_tailored_collar_and_lapels(body, lm["neck_pos"], lm["chest_front"],
                                     style="shirt", mat=WHITE, mat_inner=SLATE)
    _add_necktie(body, lm["neck_pos"], lm["chest_front"], lm["waist_pos"].y,
                 mat="Accent_RaymondCobalt", width=0.054)

    # Tailored high-waisted trouser waistband blended smoothly into pelvis
    wy = lm["waist_pos"].y
    wb_rings = [
        anatomical_ring(0.0, pelvis_y - 0.01, 0.0, 0.172, 0.114, n=10, back_flat=0.08),
        anatomical_ring(0.0, pelvis_y + 0.08, 0.0, 0.160, 0.108, n=10, back_flat=0.08),
        anatomical_ring(0.0, wy + 0.01,       0.0, 0.136, 0.100, n=10, back_flat=0.08),
    ]
    body.add_loft(wb_rings, WHITE, cap_start=True, cap_end=True)

    build_standing_legs(body, hip_y=pelvis_y, hip_x=0.100, gender="male",
                        mat_leg=WHITE, mat_shoe=SLATE, trousers=True, stance_x=0.018)

    # Rolled-up dress shirt sleeves! LEFT hand wrapped in vivid MAGENTA bandage!
    sh_l, sh_r = lm["shoulder_l"], lm["shoulder_r"]
    el_l = sh_l + Vector((-0.055, -0.28, -0.012))
    wr_l = sh_l + Vector((-0.068, -0.56,  0.036))
    el_r = sh_r + Vector(( 0.055, -0.28, -0.012))
    wr_r = sh_r + Vector(( 0.068, -0.56,  0.036))

    build_arm_chain(body, sh_l, el_l, wr_l, side=-1.0, gender="male",
                    sleeve_style="rolled", mat_skin=WHITE, mat_sleeve=WHITE,
                    hand_pose="relaxed", hand_wrap_mat="Accent_RaymondMagenta")

    rarm = SculptMesh("RightArmGroup", pivot_unity=sh_r)
    build_arm_chain(rarm, sh_r, el_r, wr_r, side=1.0, gender="male",
                    sleeve_style="rolled", mat_skin=WHITE, mat_sleeve=WHITE, hand_pose="relaxed")

    head = SculptMesh("HeadGroup")
    head_top, _ = build_chiseled_head(head, scale=1.02, gender="male", mat=WHITE)
    return _finalize_character(body, head, lm["neck_pos"], head_top, rarm, sh_r, wr_r, wr_l)


# ==============================================================================
# 6. SALAMANO (Standing — Elderly Stooped Posture, Trench Overcoat, Leash Loop)
# ==============================================================================

def build_salamano():
    pelvis_y = 0.90
    shoulder_y = 1.44
    body = SculptMesh("Body")
    lm = build_torso_core(body, pelvis_y, shoulder_y, gender="male", stoop_deg=14.0,
                          mat=WHITE, broad_scale=0.98, waist_scale=1.06, hip_scale=1.04)

    # Bold wide notched-lapel knee-length trench overcoat!
    build_tailored_collar_and_lapels(body, lm["neck_pos"], lm["chest_front"],
                                     style="notched", width=0.16, depth_y=0.28,
                                     mat=WHITE, mat_inner=SLATE)
    # Sculpted trench coat flared lower body down to knees (y = 0.52m)
    _add_flared_skirt(body, lm["waist_pos"].y + 0.06, 0.52, 0.168, 0.128, 0.228, 0.172,
                      mat=WHITE, pleats=0.008, n=12, z_off=0.015)
    # Crisp vertical front coat overlap split line
    body.add_faceted_box((0.0, 0.78, 0.148), (0.022, 0.52, 0.018), SLATE)

    build_standing_legs(body, hip_y=0.88, hip_x=0.095, gender="male",
                        mat_leg=WHITE, mat_shoe=SLATE, trousers=True,
                        stance_x=0.015, start_y_override=0.56)

    # Left hand grips canary-yellow leash loop (dog stands beside Salamano's left side like concept_characters_v2!)
    sh_l, sh_r = lm["shoulder_l"], lm["shoulder_r"]
    el_l = sh_l + Vector((-0.038, -0.27, 0.025))
    wr_l = Vector((-0.245, 0.87, 0.085))
    el_r = sh_r + Vector(( 0.042, -0.27, 0.015))
    wr_r = sh_r + Vector(( 0.056, -0.54, 0.055))

    build_arm_chain(body, sh_l, el_l, wr_l, side=-1.0, gender="male",
                    sleeve_style="long_tailored", mat_skin=WHITE, mat_sleeve=WHITE,
                    mat_lining=SLATE, hand_pose="grip")

    # Sculpted canary-yellow leash handle loop held cleanly in Salamano's left hand!
    loop_pts = [
        wr_l + Vector((-0.010, -0.020, 0.015)),
        wr_l + Vector((-0.025, -0.085, 0.032)),
        wr_l + Vector((-0.008, -0.145, 0.020)),
        wr_l + Vector(( 0.012, -0.090, -0.005)),
        wr_l + Vector(( 0.002, -0.022, 0.005)),
    ]
    body.add_tube(loop_pts, [0.009] * len(loop_pts), "Accent_Canary", n=6)

    rarm = SculptMesh("RightArmGroup", pivot_unity=sh_r)
    build_arm_chain(rarm, sh_r, el_r, wr_r, side=1.0, gender="male",
                    sleeve_style="long_tailored", mat_skin=WHITE, mat_sleeve=WHITE,
                    mat_lining=SLATE, hand_pose="relaxed")

    head = SculptMesh("HeadGroup")
    head_top, _ = build_chiseled_head(head, scale=1.00, gender="male", pitch_deg=15.0, mat=WHITE)
    return _finalize_character(body, head, lm["neck_pos"], head_top, rarm, sh_r, wr_r, wr_l)


# ==============================================================================
# 7. SALAMANO'S DOG (Lean Faceted Greyhound/Spaniel + Canary Collar & Curved Leash)
# ==============================================================================

def build_salamano_dog():
    """
    Sculpted lean faceted greyhound/spaniel matching concept_characters_v2:
      - Standing at (0,0,0) facing Unity +Z, paws planted cleanly at y = 0.000m.
      - Canary-yellow collar + graceful sweeping leash rising toward (+0.22, 0.86, -0.06)
        so placing dog at (-0.46, 0, 0.14) beside Salamano connects seamlessly to his left hand!
    """
    body = SculptMesh("Body")

    # 1) Sculpted deep-chested greyhound torso -> tucked waist -> angled hindquarters
    torso_slices = [
        # (z, cy, rx, ry)
        (-0.27, 0.41, 0.048, 0.056),  # rump
        (-0.20, 0.43, 0.072, 0.082),  # pelvis/haunch
        (-0.08, 0.42, 0.060, 0.068),  # lean tucked greyhound waist!
        ( 0.06, 0.39, 0.082, 0.106),  # deep faceted ribcage
        ( 0.19, 0.41, 0.084, 0.102),  # chest/shoulder blades
        ( 0.26, 0.45, 0.058, 0.066),  # lower neck base
    ]
    torso_rings = []
    for z, cy, rx, ry in torso_slices:
        ring = []
        for k in range(8):
            ang = 2.0 * math.pi * k / 8
            ring.append((math.cos(ang) * rx, cy + math.sin(ang) * ry, z))
        torso_rings.append(ring)
    body.add_loft(torso_rings, WHITE, cap_start=True, cap_end=True)

    # 2) Slender curved greyhound tail
    tail_pts = [
        (0.0, 0.43, -0.26),
        (0.0, 0.38, -0.35),
        (0.0, 0.28, -0.41),
        (0.0, 0.21, -0.44),
        (0.0, 0.23, -0.48),
    ]
    body.add_tube(tail_pts, [0.022, 0.017, 0.013, 0.010, 0.006], WHITE, n=6)

    # 3) Articulated slender legs (front left/right, hind left/right with real hock angles!)
    for side in (-1.0, 1.0):
        # Front leg (left in Body; right in RightArmGroup for hierarchy cleanliness)
        fl_pts = [
            (side * 0.062, 0.42, 0.18),
            (side * 0.066, 0.30, 0.17),
            (side * 0.064, 0.16, 0.18),
            (side * 0.064, 0.04, 0.19),
            (side * 0.064, 0.012, 0.22),
        ]
        fl_rads = [0.032, 0.024, 0.019, 0.016, 0.014]
        if side < 0:
            body.add_tube(fl_pts, fl_rads, WHITE, n=6)
            body.add_faceted_box((side * 0.064, 0.016, 0.215), (0.034, 0.032, 0.060), SLATE)

        # Hind leg (angled muscular thigh -> rear hock -> slender metatarsal -> planted paw at y=0!)
        hl_pts = [
            (side * 0.064, 0.43, -0.18),
            (side * 0.068, 0.31, -0.14),
            (side * 0.066, 0.17, -0.23),
            (side * 0.064, 0.04, -0.20),
            (side * 0.064, 0.012, -0.17),
        ]
        body.add_tube(hl_pts, [0.042, 0.032, 0.021, 0.016, 0.014], WHITE, n=6)
        body.add_faceted_box((side * 0.064, 0.016, -0.175), (0.034, 0.032, 0.058), SLATE)

    # Front right leg in RightArmGroup
    rleg_pivot = Vector((0.062, 0.42, 0.18))
    rarm = SculptMesh("RightArmGroup", pivot_unity=rleg_pivot)
    fr_pts = [
        (0.062, 0.42, 0.18),
        (0.066, 0.30, 0.17),
        (0.064, 0.16, 0.18),
        (0.064, 0.04, 0.19),
        (0.064, 0.012, 0.22),
    ]
    rarm.add_tube(fr_pts, [0.032, 0.024, 0.019, 0.016, 0.014], WHITE, n=6)
    rarm.add_faceted_box((0.064, 0.016, 0.215), (0.034, 0.032, 0.060), SLATE)

    # 4) Arched neck + CANARY-YELLOW collar + graceful sweeping leash up to Salamano's hand!
    neck_pivot = Vector((0.0, 0.45, 0.24))
    head = SculptMesh("HeadGroup", pivot_unity=neck_pivot)

    neck_pts = [
        (0.0, 0.44, 0.23),
        (0.0, 0.53, 0.27),
        (0.0, 0.61, 0.30),
    ]
    head.add_tube(neck_pts, [(0.052, 0.058), (0.044, 0.048), (0.038, 0.042)], WHITE, n=8)

    # Vivid CANARY-YELLOW collar snugly wrapped around mid-neck!
    collar_pts = [(0.0, 0.505, 0.258), (0.0, 0.545, 0.275)]
    head.add_tube(collar_pts, [(0.054, 0.058), (0.052, 0.056)], "Accent_Canary", n=8)

    # Sweeping curved canary leash arching gracefully upward from collar toward Salamano's hand!
    leash_pts = [
        (0.025, 0.53, 0.26),
        (0.085, 0.50, 0.18),
        (0.145, 0.56, 0.09),
        (0.190, 0.69, 0.01),
        (0.215, 0.86, -0.06),
    ]
    body.add_tube(leash_pts, [0.0085] * len(leash_pts), "Accent_Canary", n=6)

    # 5) Chiseled faceted greyhound head & tapered muzzle + folded triangular ears!
    muzzle_slices = [
        # (z, cy, rx, ry)
        (0.24, 0.635, 0.044, 0.046),  # occiput
        (0.30, 0.648, 0.052, 0.054),  # sculpted cranium
        (0.35, 0.638, 0.044, 0.044),  # brow stop
        (0.41, 0.618, 0.030, 0.032),  # mid muzzle
        (0.47, 0.606, 0.020, 0.022),  # slender snout
        (0.50, 0.602, 0.012, 0.014),  # nose tip
    ]
    m_rings = []
    for z, cy, rx, ry in muzzle_slices:
        ring = []
        for k in range(8):
            ang = 2.0 * math.pi * k / 8
            ring.append((math.cos(ang) * rx, cy + math.sin(ang) * ry, z))
        m_rings.append(ring)
    head.add_loft(m_rings, WHITE, cap_start=True, cap_end=True)

    # Folded angular ears (slate inner shadow + cool-white outer fold)
    for side in (-1.0, 1.0):
        ear_pts = [
            (side * 0.042, 0.672, 0.285),
            (side * 0.068, 0.658, 0.258),
            (side * 0.072, 0.604, 0.242),
        ]
        head.add_ribbon(ear_pts, [0.030, 0.034, 0.014], 0.012, SLATE, up_hint=(0, 0, 1))

    head_top_local = Vector((0.0, 0.70, 0.30)) - neck_pivot
    return _finalize_character(
        body, head, neck_pivot, head_top_local,
        rarm, rleg_pivot, Vector((0.064, 0.04, 0.19)), Vector((-0.064, 0.04, 0.19))
    )


# ==============================================================================
# 8. PROSECUTOR (Tall 1.88m Draped Judicial Robe + Scarlet Sash + Accusing Arm)
# ==============================================================================

def build_prosecutor():
    pelvis_y = 0.96
    shoulder_y = 1.56
    body = SculptMesh("Body")
    lm = build_torso_core(body, pelvis_y, shoulder_y, gender="male", mat=WHITE,
                          broad_scale=1.12, waist_scale=1.10, hip_scale=1.12)

    # Imposing full-length sculpted pleated judicial robe flowing down to ankles (y=0.12m)!
    _add_flared_skirt(body, shoulder_y - 0.12, 0.12, 0.215, 0.140, 0.315, 0.230,
                      mat=WHITE, pleats=0.018, n=14)

    # Structured high collar + layered white French judicial jabot bib!
    build_tailored_collar_and_lapels(body, lm["neck_pos"], lm["chest_front"],
                                     style="jabot", mat=WHITE, mat_inner=SLATE)

    # DEEP BLOOD-SCARLET (#9E0B0F) wide diagonal judicial sash draped smoothly over right shoulder
    # diagonally across chest down to left hip & wrapping cleanly around the back!
    sh_y = lm["shoulder_y"]
    wy = lm["waist_pos"].y - 0.08
    sash_front = [
        ( 0.145, sh_y + 0.032,  0.030),  # over right shoulder
        ( 0.125, sh_y - 0.035,  0.142),  # upper right chest
        ( 0.035, sh_y - 0.180,  0.168),  # center chest diagonal
        (-0.075, sh_y - 0.340,  0.172),  # lower left ribs
        (-0.185, wy + 0.010,    0.148),  # left waist hip
        (-0.228, wy - 0.040,    0.025),  # left side wrap
        (-0.175, wy - 0.040,   -0.142),  # back left hip
        ( 0.010, sh_y - 0.230, -0.158),  # diagonal across back
        ( 0.135, sh_y - 0.040, -0.120),  # back right shoulder
        ( 0.145, sh_y + 0.032,  0.030),  # close over shoulder
    ]
    body.add_ribbon(sash_front, 0.115, 0.022, "Accent_ProsecutorScarlet", up_hint=(0, 0, 1))

    # Ankles & dress shoes peeking cleanly under robe hem
    build_standing_legs(body, hip_y=0.96, hip_x=0.105, gender="male",
                        mat_leg=SLATE, mat_shoe=SLATE, trousers=True,
                        stance_x=0.025, start_y_override=0.18)

    # Left arm: imposing draped bell sleeve angled slightly forward/down (resting near podium)
    sh_l, sh_r = lm["shoulder_l"], lm["shoulder_r"]
    el_l = sh_l + Vector((-0.070, -0.26, 0.05))
    wr_l = sh_l + Vector((-0.110, -0.50, 0.19))
    build_arm_chain(body, sh_l, el_l, wr_l, side=-1.0, gender="male",
                    sleeve_style="bell_robe", mat_skin=WHITE, mat_sleeve=WHITE,
                    mat_lining=SLATE, hand_pose="relaxed")

    # Right arm (RightArmGroup): DRAMATIC RAISED ACCUSING POINTING ARM (concept_courtroom_v2_final!)
    # Sculpted extended straight forward (+Z) with accusing index finger + draped bell sleeve!
    rarm = SculptMesh("RightArmGroup", pivot_unity=sh_r)
    el_r = sh_r + Vector(( 0.045, -0.02, 0.28))
    wr_r = sh_r + Vector((-0.020,  0.03, 0.56))
    build_arm_chain(rarm, sh_r, el_r, wr_r, side=1.0, gender="male",
                    sleeve_style="bell_robe", mat_skin=WHITE, mat_sleeve=WHITE,
                    mat_lining=SLATE, hand_pose="pointing")

    # Sculpted gravity drape hanging beneath Prosecutor's raised pointing bell sleeve!
    drape_pts = [
        sh_r + Vector(( 0.02, -0.06, 0.10)),
        el_r + Vector(( 0.02, -0.14, 0.00)),
        wr_r + Vector(( 0.00, -0.17, -0.06)),
    ]
    rarm.add_ribbon(drape_pts, [0.10, 0.17, 0.22], 0.028, WHITE, up_hint=(1, 0, 0))

    head = SculptMesh("HeadGroup")
    head_top, _ = build_chiseled_head(head, scale=1.05, gender="male", pitch_deg=3.0, mat=WHITE)
    return _finalize_character(body, head, lm["neck_pos"], head_top, rarm, sh_r, wr_r, wr_l)


# ==============================================================================
# 9 & 10. ROBOT WOMAN (Standing & Seated — Iconic Canary-Yellow Bowler Hat)
# ==============================================================================

def build_robot_woman(seated=False):
    pelvis_y = 0.46 if seated else 0.89
    shoulder_y = pelvis_y + 0.52
    body = SculptMesh("Body")
    lm = build_torso_core(body, pelvis_y, shoulder_y, gender="female", mat=WHITE,
                          broad_scale=1.03, waist_scale=0.88, hip_scale=1.02)

    # Sharp angular belted blazer with notched lapels!
    build_tailored_collar_and_lapels(body, lm["neck_pos"], lm["chest_front"],
                                     style="notched", width=0.135, depth_y=0.22,
                                     mat=WHITE, mat_inner=SLATE)
    # Crisp slate waist belt + metallic buckle accent
    wy = lm["waist_pos"].y
    b0 = anatomical_ring(0.0, wy - 0.022, 0.0, 0.112, 0.090, n=10)
    b1 = anatomical_ring(0.0, wy + 0.022, 0.0, 0.114, 0.092, n=10)
    body.add_loft([b0, b1], SLATE, cap_start=True, cap_end=True)
    body.add_faceted_box((0.0, wy, 0.096), (0.044, 0.040, 0.016), WHITE)

    if seated:
        # Sharp pleated skirt draped cleanly over seated thighs (concept_courtroom_v2_final front left!)
        build_seated_legs(body, pelvis_y=0.46, hip_x=0.088, gender="female",
                          mat_leg=WHITE, mat_shoe=SLATE, skirt_mat=WHITE, knee_z=0.41)
    else:
        # Tailored blazer peplum hem + crisp faceted pleated knee-length skirt!
        _add_flared_skirt(body, wy - 0.02, wy - 0.16, 0.114, 0.092, 0.168, 0.128,
                          mat=WHITE, pleats=0.004, n=10)
        _add_flared_skirt(body, wy - 0.14, 0.47, 0.156, 0.118, 0.215, 0.158,
                          mat=WHITE, pleats=0.014, n=14)
        build_standing_legs(body, hip_y=0.89, hip_x=0.086, gender="female",
                            mat_leg=WHITE, mat_shoe=SLATE, start_y_override=0.51)

    sh_l, sh_r = lm["shoulder_l"], lm["shoulder_r"]
    if seated:
        el_l = sh_l + Vector((-0.055, -0.23, 0.04))
        wr_l = Vector((-0.092, 0.625, 0.28))
        el_r = sh_r + Vector(( 0.055, -0.23, 0.04))
        wr_r = Vector(( 0.092, 0.625, 0.28))
        hpose_l = "lap"
        hpose_r = "lap"
    else:
        # Crisp mechanical stance: left forearm bent slightly holding radio-timetable ledger
        el_l = sh_l + Vector((-0.045, -0.26, 0.01))
        wr_l = sh_l + Vector((-0.035, -0.34, 0.23))
        el_r = sh_r + Vector(( 0.045, -0.26, -0.01))
        wr_r = sh_r + Vector(( 0.064, -0.51, 0.03))
        hpose_l = "grip"
        hpose_r = "relaxed"

    build_arm_chain(body, sh_l, el_l, wr_l, side=-1.0, gender="female",
                    sleeve_style="long_tailored", mat_skin=WHITE, mat_sleeve=WHITE,
                    mat_lining=SLATE, hand_pose=hpose_l)
    if not seated:
        # Radio schedule clipboard in left hand
        body.add_faceted_box(wr_l + Vector((0.03, 0.02, 0.08)), (0.16, 0.016, 0.22),
                             SLATE, rot_euler_deg=(24, 0, -8))

    rarm = SculptMesh("RightArmGroup", pivot_unity=sh_r)
    build_arm_chain(rarm, sh_r, el_r, wr_r, side=1.0, gender="female",
                    sleeve_style="long_tailored", mat_skin=WHITE, mat_sleeve=WHITE,
                    mat_lining=SLATE, hand_pose=hpose_r)

    head = SculptMesh("HeadGroup")
    head_top, xf = build_chiseled_head(head, scale=0.98, gender="female", mat=WHITE)
    _add_bowler_hat(head, xf, scale=0.98)
    head_top = xf((0.0, 0.365, -0.002))

    return _finalize_character(body, head, lm["neck_pos"], head_top, rarm, sh_r, wr_r, wr_l)


# ==============================================================================
# 11. CARETAKER SEATED (Vigil Room — Holding Steaming Canary-Yellow Coffee Cup!)
# ==============================================================================

def build_caretaker_seated():
    pelvis_y = 0.46
    shoulder_y = pelvis_y + 0.55
    body = SculptMesh("Body")
    lm = build_torso_core(body, pelvis_y, shoulder_y, gender="male", stoop_deg=5.0,
                          mat=WHITE, broad_scale=0.98, waist_scale=1.04)

    # Open collared shirt + tailored slate waistcoat vest overlay
    build_tailored_collar_and_lapels(body, lm["neck_pos"], lm["chest_front"],
                                     style="shirt", mat=WHITE, mat_inner=SLATE)
    # Waistcoat front panels
    wy = lm["waist_pos"].y
    vest_rings = [
        anatomical_ring(0.0, pelvis_y + 0.05, 0.012, 0.164, 0.118, n=10),
        anatomical_ring(0.0, wy,              0.016, 0.148, 0.110, n=10),
        anatomical_ring(0.0, wy + 0.22,       0.022, 0.172, 0.124, n=10),
    ]
    body.add_loft(vest_rings, SLATE, cap_start=True, cap_end=True)

    build_seated_legs(body, pelvis_y=0.46, hip_x=0.098, gender="male",
                      mat_leg=WHITE, mat_shoe=SLATE, trousers=True, knee_z=0.43)

    sh_l, sh_r = lm["shoulder_l"], lm["shoulder_r"]
    el_l = sh_l + Vector((-0.055, -0.26, 0.05))
    wr_l = Vector((-0.145, 0.64, 0.30))
    build_arm_chain(body, sh_l, el_l, wr_l, side=-1.0, gender="male",
                    sleeve_style="long_tailored", mat_skin=WHITE, mat_sleeve=WHITE,
                    mat_lining=SLATE, hand_pose="lap")

    # Right arm raised to chest height holding the steaming CANARY-YELLOW coffee cup (concept_vigil_room_v2!)
    rarm = SculptMesh("RightArmGroup", pivot_unity=sh_r)
    el_r = sh_r + Vector(( 0.065, -0.24, 0.08))
    wr_r = Vector(( 0.115, 0.84, 0.29))
    build_arm_chain(rarm, sh_r, el_r, wr_r, side=1.0, gender="male",
                    sleeve_style="long_tailored", mat_skin=WHITE, mat_sleeve=WHITE,
                    mat_lining=SLATE, hand_pose="grip")

    # Faceted CANARY-YELLOW coffee cup + handle + delicate angular steam wisps!
    cup_c = wr_r + Vector((-0.055, 0.035, 0.045))
    cup_rings = [
        anatomical_ring(cup_c.x, cup_c.y - 0.045, cup_c.z, 0.036, 0.036, n=8),
        anatomical_ring(cup_c.x, cup_c.y + 0.005, cup_c.z, 0.044, 0.044, n=8),
        anatomical_ring(cup_c.x, cup_c.y + 0.050, cup_c.z, 0.048, 0.048, n=8),
    ]
    rarm.add_loft(cup_rings, "Accent_Canary", cap_start=True, cap_end=True)
    # Cup handle
    h_pts = [
        cup_c + Vector((0.042,  0.030, 0.0)),
        cup_c + Vector((0.068,  0.015, 0.0)),
        cup_c + Vector((0.066, -0.018, 0.0)),
        cup_c + Vector((0.038, -0.028, 0.0)),
    ]
    rarm.add_tube(h_pts, [0.007] * 4, "Accent_Canary", n=6)
    # Sculpted angular steam wisp rising above coffee cup (matches concept_vigil_room_v2!)
    steam_pts = [
        cup_c + Vector(( 0.000, 0.065, 0.0)),
        cup_c + Vector((-0.014, 0.125, 0.006)),
        cup_c + Vector(( 0.018, 0.195, -0.004)),
        cup_c + Vector((-0.006, 0.255, 0.004)),
    ]
    rarm.add_ribbon(steam_pts, [0.014, 0.022, 0.018, 0.006], 0.006, WHITE, up_hint=(0, 0, 1))

    head = SculptMesh("HeadGroup")
    head_top, _ = build_chiseled_head(head, scale=1.00, gender="male", pitch_deg=4.0, yaw_deg=-10.0, mat=WHITE)
    return _finalize_character(body, head, lm["neck_pos"], head_top, rarm, sh_r, wr_r, wr_l)


# ==============================================================================
# 12. PEREZ SEATED (Vigil Room — Frail Elderly Figure + Cobalt Handkerchief!)
# ==============================================================================

def build_perez_seated():
    pelvis_y = 0.46
    shoulder_y = pelvis_y + 0.52
    body = SculptMesh("Body")
    lm = build_torso_core(body, pelvis_y, shoulder_y, gender="male", stoop_deg=11.0,
                          mat=WHITE, broad_scale=0.93, waist_scale=0.96)

    build_tailored_collar_and_lapels(body, lm["neck_pos"], lm["chest_front"],
                                     style="notched", width=0.14, depth_y=0.22,
                                     mat=WHITE, mat_inner=SLATE)
    build_seated_legs(body, pelvis_y=0.46, hip_x=0.094, gender="male",
                      mat_leg=WHITE, mat_shoe=SLATE, trousers=True, knee_z=0.41)

    sh_l, sh_r = lm["shoulder_l"], lm["shoulder_r"]
    el_l = sh_l + Vector((-0.045, -0.25, 0.05))
    wr_l = Vector((-0.135, 0.62, 0.28))
    build_arm_chain(body, sh_l, el_l, wr_l, side=-1.0, gender="male",
                    sleeve_style="long_tailored", mat_skin=WHITE, mat_sleeve=WHITE,
                    mat_lining=SLATE, hand_pose="lap")

    # Right arm raised near cheek holding folded COBALT-BLUE handkerchief (concept_vigil_room_v2!)
    rarm = SculptMesh("RightArmGroup", pivot_unity=sh_r)
    el_r = sh_r + Vector(( 0.055, -0.22, 0.14))
    wr_r = Vector(( 0.068, 0.99, 0.24))
    build_arm_chain(rarm, sh_r, el_r, wr_r, side=1.0, gender="male",
                    sleeve_style="long_tailored", mat_skin=WHITE, mat_sleeve=WHITE,
                    mat_lining=SLATE, hand_pose="grip")

    # Draped folded triangular COBALT-BLUE handkerchief hanging from hand near cheek!
    hk_top = wr_r + Vector((-0.022, 0.055, 0.032))
    hk_rings = [
        [hk_top + Vector((-0.015, 0.0, -0.008)), hk_top + Vector((0.015, 0.0, -0.008)),
         hk_top + Vector((0.018, 0.0,  0.012)), hk_top + Vector((-0.018, 0.0, 0.012))],
        [hk_top + Vector((-0.048, -0.075, -0.012)), hk_top + Vector((0.046, -0.075, -0.006)),
         hk_top + Vector((0.052, -0.075,  0.024)), hk_top + Vector((-0.050, -0.075, 0.020))],
        [hk_top + Vector((-0.068, -0.165, -0.014)), hk_top + Vector((0.064, -0.165, -0.010)),
         hk_top + Vector((0.038, -0.175,  0.028)), hk_top + Vector((-0.042, -0.175, 0.024))],
    ]
    rarm.add_loft(hk_rings, "Accent_RaymondCobalt", cap_start=True, cap_end=True)

    head = SculptMesh("HeadGroup")
    head_top, _ = build_chiseled_head(head, scale=0.98, gender="male", pitch_deg=14.0, yaw_deg=8.0, mat=WHITE)
    return _finalize_character(body, head, lm["neck_pos"], head_top, rarm, sh_r, wr_r, wr_l)


# ==============================================================================
# 13. JUDGE SEATED (Courtroom — Dignified Judicial Robe, Jabot, Cap, Raised Gavel)
# ==============================================================================

def build_judge_seated():
    pelvis_y = 0.46
    shoulder_y = pelvis_y + 0.58
    body = SculptMesh("Body")
    lm = build_torso_core(body, pelvis_y, shoulder_y, gender="male", mat=WHITE,
                          broad_scale=1.10, waist_scale=1.10, hip_scale=1.10)

    build_tailored_collar_and_lapels(body, lm["neck_pos"], lm["chest_front"],
                                     style="jabot", mat=WHITE, mat_inner=SLATE)
    build_seated_legs(body, pelvis_y=0.46, hip_x=0.102, gender="male",
                      mat_leg=SLATE, mat_shoe=SLATE, skirt_mat=WHITE, knee_z=0.42)

    sh_l, sh_r = lm["shoulder_l"], lm["shoulder_r"]
    el_l = sh_l + Vector((-0.065, -0.25, 0.08))
    wr_l = Vector((-0.18, 0.72, 0.34))
    build_arm_chain(body, sh_l, el_l, wr_l, side=-1.0, gender="male",
                    sleeve_style="bell_robe", mat_skin=WHITE, mat_sleeve=WHITE,
                    mat_lining=SLATE, hand_pose="lap")

    # RightArmGroup: raised judicial gavel arm!
    rarm = SculptMesh("RightArmGroup", pivot_unity=sh_r)
    el_r = sh_r + Vector(( 0.065, -0.21, 0.14))
    wr_r = Vector(( 0.21, 0.90, 0.36))
    build_arm_chain(rarm, sh_r, el_r, wr_r, side=1.0, gender="male",
                    sleeve_style="bell_robe", mat_skin=WHITE, mat_sleeve=WHITE,
                    mat_lining=SLATE, hand_pose="grip")

    # Sculpted judicial gavel held cleanly in right hand
    g_base = wr_r + Vector((0.0, -0.02, 0.03))
    g_tip = g_base + Vector((-0.02, 0.14, 0.16))
    rarm.add_tube([g_base, g_tip], [0.011, 0.013], SLATE, n=6)
    rarm.add_faceted_box(g_tip, (0.115, 0.056, 0.056), SLATE, rot_euler_deg=(35, 0, 8))

    head = SculptMesh("HeadGroup")
    head_top, xf = build_chiseled_head(head, scale=1.04, gender="male", pitch_deg=3.0, mat=WHITE)
    _add_judge_cap(head, xf, scale=1.04)
    head_top = xf((0.0, 0.335, -0.004))

    return _finalize_character(body, head, lm["neck_pos"], head_top, rarm, sh_r, wr_r, wr_l)


# ==============================================================================
# 14. JUROR SEATED (Courtroom Jury Box & Gallery — Clean Monochrome Tailored Suit)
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
    build_seated_legs(body, pelvis_y=0.46, hip_x=0.098, gender="male",
                      mat_leg=WHITE, mat_shoe=SLATE, trousers=True, knee_z=0.42)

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
# 15. CELESTE (Standing — Bistro Waistcoat, Rolled Sleeves, Apron, SunGold Towel)
# ==============================================================================

def build_celeste():
    pelvis_y = 0.92
    shoulder_y = 1.47
    body = SculptMesh("Body")
    lm = build_torso_core(body, pelvis_y, shoulder_y, gender="male", mat=WHITE,
                          broad_scale=1.04, waist_scale=1.06, hip_scale=1.04)

    build_tailored_collar_and_lapels(body, lm["neck_pos"], lm["chest_front"],
                                     style="shirt", mat=WHITE, mat_inner=SLATE)
    # Bistro slate waistcoat over shirt (clearly visible above crisp white apron!)
    wy = lm["waist_pos"].y
    vest = [
        anatomical_ring(0.0, wy - 0.02, 0.0, 0.158, 0.118, n=10),
        anatomical_ring(0.0, wy + 0.14, 0.0, 0.176, 0.128, n=10),
        anatomical_ring(0.0, wy + 0.28, 0.0, 0.194, 0.134, n=10),
        anatomical_ring(0.0, wy + 0.36, 0.0, 0.188, 0.122, n=10),
    ]
    body.add_loft(vest, SLATE, cap_start=True, cap_end=True)

    # Crisp full white bistro apron wrapped from waist down below knees!
    _add_flared_skirt(body, wy + 0.01, 0.44, 0.162, 0.118, 0.206, 0.152,
                      mat=WHITE, pleats=0.008, n=12, z_off=0.010)
    # Waist apron sash tie
    ap0 = anatomical_ring(0.0, wy - 0.016, 0.0, 0.166, 0.122, n=10)
    ap1 = anatomical_ring(0.0, wy + 0.024, 0.0, 0.166, 0.122, n=10)
    body.add_loft([ap0, ap1], WHITE, cap_start=True, cap_end=True)

    build_standing_legs(body, hip_y=pelvis_y, hip_x=0.098, gender="male",
                        mat_leg=SLATE, mat_shoe=SLATE, trousers=True,
                        stance_x=0.016, start_y_override=0.48)

    # Left arm bent forward horizontally carrying draped SUNGOLD café towel!
    sh_l, sh_r = lm["shoulder_l"], lm["shoulder_r"]
    el_l = sh_l + Vector((-0.050, -0.27, 0.02))
    wr_l = sh_l + Vector((-0.015, -0.29, 0.26))
    el_r = sh_r + Vector(( 0.052, -0.27, 0.01))
    wr_r = sh_r + Vector(( 0.068, -0.52, 0.08))

    build_arm_chain(body, sh_l, el_l, wr_l, side=-1.0, gender="male",
                    sleeve_style="rolled", mat_skin=WHITE, mat_sleeve=WHITE, hand_pose="relaxed")

    # Sculpted folded SunGold café towel draped cleanly over Celeste's left forearm!
    t_mid = el_l.lerp(wr_l, 0.56)
    towel_pts = [
        t_mid + Vector((-0.048, -0.21, 0.0)),
        t_mid + Vector((-0.046,  0.02, 0.0)),
        t_mid + Vector(( 0.000,  0.048, 0.0)),
        t_mid + Vector(( 0.046,  0.02, 0.0)),
        t_mid + Vector(( 0.048, -0.23, 0.0)),
    ]
    body.add_ribbon(towel_pts, 0.115, 0.014, "Accent_SunGold", up_hint=(0, 0, 1))

    rarm = SculptMesh("RightArmGroup", pivot_unity=sh_r)
    build_arm_chain(rarm, sh_r, el_r, wr_r, side=1.0, gender="male",
                    sleeve_style="rolled", mat_skin=WHITE, mat_sleeve=WHITE, hand_pose="relaxed")

    head = SculptMesh("HeadGroup")
    head_top, _ = build_chiseled_head(head, scale=1.01, gender="male", mat=WHITE)
    return _finalize_character(body, head, lm["neck_pos"], head_top, rarm, sh_r, wr_r, wr_l)


# ==============================================================================
# 16. BOSS (Standing — Sharp Double-Breasted Shipping-Office Suit & Terracotta Tie)
# ==============================================================================

def build_boss():
    pelvis_y = 0.94
    shoulder_y = 1.50
    body = SculptMesh("Body")
    lm = build_torso_core(body, pelvis_y, shoulder_y, gender="male", mat=WHITE,
                          broad_scale=1.12, waist_scale=1.02, hip_scale=1.04)

    # Sharp double-breasted jacket with wide peaked lapels & crisp hem
    build_tailored_collar_and_lapels(body, lm["neck_pos"], lm["chest_front"],
                                     style="notched", width=0.175, depth_y=0.25,
                                     mat=WHITE, mat_inner=SLATE)
    _add_flared_skirt(body, lm["waist_pos"].y + 0.04, pelvis_y - 0.16,
                      0.158, 0.114, 0.194, 0.136, mat=WHITE, pleats=0.004, n=10)
    # Double-breasted slate buttons (2x2 crisp faceted discs)
    cz = lm["chest_front"].z + 0.008
    for bx in (-0.048, 0.048):
        for by in (lm["waist_pos"].y + 0.04, lm["waist_pos"].y - 0.04):
            body.add_faceted_box((bx, by, cz), (0.018, 0.018, 0.012), SLATE)

    # Terracotta tie accent (Mat_CoralTerracotta)
    _add_necktie(body, lm["neck_pos"], lm["chest_front"], lm["waist_pos"].y + 0.02,
                 mat="Mat_CoralTerracotta", width=0.058)

    build_standing_legs(body, hip_y=pelvis_y, hip_x=0.102, gender="male",
                        mat_leg=WHITE, mat_shoe=SLATE, trousers=True, stance_x=0.016)

    sh_l, sh_r = lm["shoulder_l"], lm["shoulder_r"]
    el_l = sh_l + Vector((-0.052, -0.27, 0.01))
    wr_l = sh_l + Vector((-0.048, -0.46, 0.14))
    el_r = sh_r + Vector(( 0.055, -0.28, -0.01))
    wr_r = sh_r + Vector(( 0.068, -0.55, 0.04))

    build_arm_chain(body, sh_l, el_l, wr_l, side=-1.0, gender="male",
                    sleeve_style="long_tailored", mat_skin=WHITE, mat_sleeve=WHITE,
                    mat_lining=SLATE, hand_pose="grip")
    # Crisp shipping-office ledger tucked cleanly in left hand/arm
    body.add_faceted_box(wr_l + Vector((0.02, 0.02, 0.05)), (0.042, 0.28, 0.21), SLATE)

    rarm = SculptMesh("RightArmGroup", pivot_unity=sh_r)
    build_arm_chain(rarm, sh_r, el_r, wr_r, side=1.0, gender="male",
                    sleeve_style="long_tailored", mat_skin=WHITE, mat_sleeve=WHITE,
                    mat_lining=SLATE, hand_pose="relaxed")

    head = SculptMesh("HeadGroup")
    head_top, _ = build_chiseled_head(head, scale=1.03, gender="male", mat=WHITE)
    return _finalize_character(body, head, lm["neck_pos"], head_top, rarm, sh_r, wr_r, wr_l)


# ==============================================================================
# 17. CHAPLAIN (Standing — Tall Tailored Priest Cassock + Golden Pectoral Cross)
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

    # Full-length tailored priest cassock flaring cleanly down to ankles (y=0.10m)
    wy = lm["waist_pos"].y
    _add_flared_skirt(body, wy + 0.04, 0.10, 0.146, 0.108, 0.258, 0.190,
                      mat=WHITE, pleats=0.012, n=12)
    # Cassock waist cincture sash (slate subtle contrast)
    c0 = anatomical_ring(0.0, wy - 0.028, 0.0, 0.152, 0.112, n=10)
    c1 = anatomical_ring(0.0, wy + 0.028, 0.0, 0.150, 0.111, n=10)
    body.add_loft([c0, c1], SLATE, cap_start=True, cap_end=True)

    # Sculpted GOLDEN PECTORAL CROSS (Accent_SunGold) hanging cleanly on chest cord!
    cy = lm["chest_front"].y - 0.06
    cz = lm["chest_front"].z + 0.014
    body.add_faceted_box((0.0, cy, cz), (0.026, 0.165, 0.018), "Accent_SunGold")
    body.add_faceted_box((0.0, cy + 0.028, cz), (0.110, 0.026, 0.018), "Accent_SunGold")
    # Subtle golden suspension cord around collar
    cord_pts = [
        (-0.062, lm["neck_pos"].y - 0.01, lm["neck_pos"].z + 0.01),
        (-0.036, cy + 0.12, cz),
        ( 0.000, cy + 0.08, cz),
        ( 0.036, cy + 0.12, cz),
        ( 0.062, lm["neck_pos"].y - 0.01, lm["neck_pos"].z + 0.01),
    ]
    body.add_tube(cord_pts, [0.005] * 5, "Accent_SunGold", n=6)

    build_standing_legs(body, hip_y=pelvis_y, hip_x=0.098, gender="male",
                        mat_leg=SLATE, mat_shoe=SLATE, trousers=True,
                        stance_x=0.012, start_y_override=0.16)

    sh_l, sh_r = lm["shoulder_l"], lm["shoulder_r"]
    el_l = sh_l + Vector((-0.048, -0.28, 0.04))
    wr_l = sh_l + Vector(( 0.025, -0.45, 0.21))
    el_r = sh_r + Vector(( 0.048, -0.28, 0.04))
    wr_r = sh_r + Vector((-0.025, -0.45, 0.21))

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
# 18. MUSA (Beach Arab — Turquoise Simple Tunic/Shorts + Gleaming Faceted Knife!)
# ==============================================================================

def build_musa():
    pelvis_y = 0.91
    shoulder_y = 1.46
    body = SculptMesh("Body")

    # Simple open turquoise-sea beach tunic/waist-wrap over lean athletic cool-white figure
    T = "Mat_TurquoiseSea"
    torso_bands = [T, T, T, WHITE, WHITE, WHITE, WHITE]
    lm = build_torso_core(body, pelvis_y, shoulder_y, gender="male", mat=WHITE,
                          broad_scale=1.00, waist_scale=0.90, hip_scale=0.96,
                          band_mats=torso_bands)

    # Loose turquoise beach shorts draping seamlessly over pelvis & upper thighs!
    wy = lm["waist_pos"].y
    shorts_pelv = [
        anatomical_ring(0.0, pelvis_y - 0.10, 0.0, 0.178, 0.120, n=10, back_flat=0.08),
        anatomical_ring(0.0, pelvis_y + 0.02, 0.0, 0.172, 0.116, n=10, back_flat=0.08),
        anatomical_ring(0.0, wy + 0.03,       0.0, 0.146, 0.106, n=10, back_flat=0.08),
    ]
    body.add_loft(shorts_pelv, T, cap_start=True, cap_end=True)
    for side in (-1.0, 1.0):
        sh_pts = [
            (side * 0.088, pelvis_y + 0.02, 0.0),
            (side * 0.108, pelvis_y - 0.16, side * 0.015),
            (side * 0.122, pelvis_y - 0.34, side * 0.025),
        ]
        body.add_tube(sh_pts, [(0.098, 0.104), (0.094, 0.100), (0.088, 0.094)], T, n=8)

    # Athletic wider defensive stance on beach sand (planted cleanly at y=0.000m, full legs inside shorts!)
    build_standing_legs(body, hip_y=pelvis_y, hip_x=0.098, gender="male",
                        mat_leg=WHITE, mat_shoe=SLATE, trousers=False,
                        stance_x=0.058, stance_z=0.035, shoe_style="bare",
                        start_y_override=None)

    sh_l, sh_r = lm["shoulder_l"], lm["shoulder_r"]
    # Left arm alert/balanced out slightly
    el_l = sh_l + Vector((-0.075, -0.25, 0.04))
    wr_l = sh_l + Vector((-0.120, -0.44, 0.18))
    build_arm_chain(body, sh_l, el_l, wr_l, side=-1.0, gender="male",
                    sleeve_style="bare", mat_skin=WHITE, hand_pose="relaxed")

    # RightArmGroup: taut defensive stance gripping GLEAMING FACETED KNIFE (Accent_BladeWhite!)
    rarm = SculptMesh("RightArmGroup", pivot_unity=sh_r)
    el_r = sh_r + Vector(( 0.075, -0.23, 0.09))
    wr_r = sh_r + Vector(( 0.035, -0.28, 0.34))
    build_arm_chain(rarm, sh_r, el_r, wr_r, side=1.0, gender="male",
                    sleeve_style="bare", mat_skin=WHITE, hand_pose="grip")

    # Sculpted dagger/switchblade handle (Mat_ActorCoolSlate) + diamond-faceted gleaming blade (Accent_BladeWhite)
    k_grip = wr_r + Vector(( 0.000, 0.00, 0.04))
    k_guard = k_grip + Vector(( 0.018, 0.03, 0.07))
    k_tip = k_guard + Vector(( 0.065, 0.10, 0.25))
    rarm.add_tube([k_grip - Vector((0, 0, 0.05)), k_guard], [0.015, 0.017], SLATE, n=6)
    rarm.add_faceted_box(k_guard, (0.054, 0.026, 0.016), SLATE)

    # Razor-crisp diamond-cross-section faceted blade catching the 42C sun!
    k_mid = k_guard.lerp(k_tip, 0.50)
    b0 = [
        k_guard + Vector((-0.011,  0.000, 0.0)),
        k_guard + Vector(( 0.000,  0.026, 0.0)),
        k_guard + Vector(( 0.011,  0.000, 0.0)),
        k_guard + Vector(( 0.000, -0.024, 0.0)),
    ]
    b1 = [
        k_mid + Vector((-0.008,  0.000, 0.0)),
        k_mid + Vector(( 0.000,  0.022, 0.0)),
        k_mid + Vector(( 0.008,  0.000, 0.0)),
        k_mid + Vector(( 0.000, -0.018, 0.0)),
    ]
    b2 = [
        k_tip + Vector((-0.002,  0.000, 0.0)),
        k_tip + Vector(( 0.000,  0.003, 0.0)),
        k_tip + Vector(( 0.002,  0.000, 0.0)),
        k_tip + Vector(( 0.000, -0.003, 0.0)),
    ]
    rarm.add_loft([b0, b1, b2], "Accent_BladeWhite", cap_start=True, cap_end=True)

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
