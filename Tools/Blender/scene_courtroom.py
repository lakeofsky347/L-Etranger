"""Courtroom medium-high precision faceted FBX builders (matching concept_courtroom_v2_final)."""

import math
import os
from scene_common import FacetedBuilder


def build_court_coffered_ceiling_tile(out_dir: str):
    """Recessed stepped mahogany-and-gold coffered ceiling bay (3.2m x 3.2m, top at y=0, hanging down to y=-0.34m)
    with vibrant turquoise inset panel (Mat_TurquoiseTile) and beveled mitered framing!
    """
    b = FacetedBuilder("Court_CofferedCeilingTile")

    S = 3.20
    hs = S * 0.5  # 1.60

    # 1. Deeply recessed vibrant turquoise inset panel at top (y = -0.05 -> 0.0)
    b.add_box_bounds(-hs, hs, -0.05, 0.0, -hs, hs, mat="Mat_TurquoiseTile")

    # 2. Inner stepped brass-gold decorative beading molding around turquoise recess (y = -0.13 -> -0.04)
    def _add_square_frame(outer_h, inner_h, y0, y1, mat, bevel=0.008):
        thick = outer_h - inner_h
        # North & South beams (full outer width)
        b.add_box_bounds(-outer_h, outer_h, y0, y1, outer_h - thick, outer_h, mat=mat, bevel=bevel)
        b.add_box_bounds(-outer_h, outer_h, y0, y1, -outer_h, -outer_h + thick, mat=mat, bevel=bevel)
        # West & East beams (between N & S)
        b.add_box_bounds(-outer_h, -outer_h + thick, y0, y1, -inner_h, inner_h, mat=mat, bevel=bevel)
        b.add_box_bounds(outer_h - thick, outer_h, y0, y1, -inner_h, inner_h, mat=mat, bevel=bevel)

    # Inner gold step frame
    _add_square_frame(hs - 0.24, hs - 0.36, -0.14, -0.04, mat="Mat_BrassGold", bevel=0.008)
    # Middle ochre-saffron stepped coffer surround
    _add_square_frame(hs - 0.12, hs - 0.26, -0.24, -0.04, mat="Mat_WarmOchre", bevel=0.012)
    # Outer deep mahogany structural coffer beam
    _add_square_frame(hs, hs - 0.16, -0.34, -0.04, mat="Mat_MahoganyWood", bevel=0.015)

    # Corner brass rosette bosses at intersections of outer beams
    for sx in (-1.0, 1.0):
        for sz in (-1.0, 1.0):
            b.add_prism(8, 0.095, 0.075, 0.035, center=(sx * (hs - 0.08), -0.355, sz * (hs - 0.08)),
                        mat="Mat_BrassGold")

    return b.build_and_export(os.path.join(out_dir, "Court_CofferedCeilingTile.fbx"))


def build_court_ceiling_fan(out_dir: str):
    """Vintage 4-blade brass/mahogany colonial courtroom ceiling fan
    (span=2.1m diameter, pivot at ceiling y=0 hanging down 0.85m).
    """
    b = FacetedBuilder("Court_CeilingFan")

    # 1. Ceiling canopy rosette at y=0
    b.add_revolved(
        [(0.12, 0.0), (0.115, -0.03), (0.065, -0.065), (0.032, -0.095)],
        sides=10, center=(0.0, 0.0, 0.0), mat="Mat_BrassGold"
    )
    # 2. Downrod (y = -0.08 -> -0.58)
    b.add_prism(8, 0.020, 0.020, 0.52, center=(0.0, -0.34, 0.0), mat="Mat_BrassGold")
    # Decorative motor canopy collar
    b.add_revolved(
        [(0.032, -0.52), (0.075, -0.56), (0.165, -0.61), (0.195, -0.66),
         (0.195, -0.74), (0.150, -0.78), (0.065, -0.81), (0.025, -0.84), (0.008, -0.85)],
        sides=12, center=(0.0, 0.0, 0.0), mat="Mat_BrassGold"
    )
    # Recessed dark cooling vent band around motor housing
    b.add_prism(12, 0.198, 0.198, 0.035, center=(0.0, -0.70, 0.0), mat="Mat_WroughtIron")

    # 3. 4 Ornate Brass Blade Brackets + 4 Wide Pitched Mahogany Blades (radius = 1.05m -> span = 2.10m!)
    blade_y = -0.715
    for i in range(4):
        yaw = i * 90.0 + 45.0
        # Brass blade iron bracket extending from motor housing
        b.add_box((0.26, 0.022, 0.095), center=(0.0, blade_y + 0.014, 0.0), rot_deg=(0.0, yaw, 0.0),
                  mat="Mat_BrassGold", bevel=0.004)
        # Actual pitched mahogany blade offset radially along local +X after yaw
        rad = math.radians(yaw)
        # In Unity LH Ry(yaw): local (x,0,0) -> (x*cos(yaw), 0, -x*sin(yaw))
        cx = 0.62 * math.cos(rad)
        cz = -0.62 * math.sin(rad)
        # Sculpt tapered faceted mahogany paddle blade (root width 0.15m -> tip width 0.23m, length 0.86m)
        blade_pts = [
            (-0.43, -0.072),
            ( 0.34, -0.112),
            ( 0.43, -0.075),
            ( 0.43,  0.075),
            ( 0.34,  0.112),
            (-0.43,  0.072),
        ]
        # Extrude along Y (-0.011..+0.011), pitched 12 deg around X!
        b.add_extruded_poly_xz(blade_pts, -0.011, 0.011, center=(cx, blade_y, cz),
                               rot_deg=(12.0, yaw, 0.0), mat="Mat_MahoganyWood", bevel=0.003)
        # Brass rivet plate where blade meets bracket
        rx_p = 0.25 * math.cos(rad)
        rz_p = -0.25 * math.sin(rad)
        b.add_box((0.14, 0.028, 0.095), center=(rx_p, blade_y + 0.005, rz_p),
                  rot_deg=(12.0, yaw, 0.0), mat="Mat_BrassGold", bevel=0.004)

    return b.build_and_export(os.path.join(out_dir, "Court_CeilingFan.fbx"))


def build_court_judge_bench(out_dir: str):
    """Monumental paneled mahogany Judge Dais (width=5.4m, height=1.45m, depth=1.8m, bottom y=0, front facing +Z)
    with stepped platform, recessed wainscoting panels, molded cornice, brass lamp, wooden gavel & soundblock!
    """
    b = FacetedBuilder("Court_JudgeBench")

    W = 5.40
    H = 1.45
    D = 1.80
    hw = W * 0.5
    hd = D * 0.5

    # 1. Two-tier stepped Dais Platform (y = 0 -> 0.38m)
    b.add_box_bounds(-hw, hw, 0.0, 0.19, -hd, hd, mat="Mat_MahoganyWood", bevel=0.014)
    b.add_box_bounds(-hw + 0.22, hw - 0.22, 0.19, 0.38, -hd, hd - 0.16, mat="Mat_MahoganyWood", bevel=0.014)
    # Brass stair nosing trim along front edge of steps
    b.add_box((W - 0.04, 0.024, 0.03), center=(0.0, 0.185, hd - 0.005), mat="Mat_BrassGold")
    b.add_box((W - 0.46, 0.024, 0.03), center=(0.0, 0.375, hd - 0.165), mat="Mat_BrassGold")

    # 2. Imposing Paneled Mahogany Bench Front & Wing Returns (y = 0.38 -> 1.38m, front face near z = +0.58)
    desk_w = 4.60
    desk_hw = desk_w * 0.5
    desk_z_front = 0.58
    desk_z_back = -0.14

    # Main paneled front chest + left/right wing returns enclosing judge's seat
    b.add_box_bounds(-desk_hw, desk_hw, 0.38, 1.35, desk_z_back, desk_z_front, mat="Mat_MahoganyWood", bevel=0.015)
    for sx in (-1.0, 1.0):
        x0 = sx * desk_hw - (0.36 if sx > 0 else 0.0)
        x1 = sx * desk_hw + (0.0 if sx > 0 else 0.36)
        b.add_box_bounds(x0, x1, 0.38, 1.35, -hd + 0.12, desk_z_back + 0.05, mat="Mat_MahoganyWood", bevel=0.012)

    # 5 Recessed Mitered Wainscoting Panels + Fluted Pilasters along front (+Z) face!
    n_panels = 5
    panel_span = (desk_w - 0.40) / n_panels
    for i in range(n_panels + 1):
        px = -desk_hw + 0.20 + i * panel_span
        b.add_box((0.12, 0.94, 0.07), center=(px, 0.86, desk_z_front + 0.02), mat="Mat_MahoganyWood", bevel=0.010)
        b.add_box((0.15, 0.07, 0.09), center=(px, 1.30, desk_z_front + 0.025), mat="Mat_BrassGold", bevel=0.006)
        b.add_box((0.15, 0.09, 0.09), center=(px, 0.43, desk_z_front + 0.025), mat="Mat_MahoganyWood", bevel=0.006)
    for i in range(n_panels):
        cx = -desk_hw + 0.20 + (i + 0.5) * panel_span
        # Outer raised molding frame & inner darker beveled panel
        b.add_box((panel_span - 0.18, 0.72, 0.045), center=(cx, 0.86, desk_z_front + 0.015), mat="Mat_AmberCoffin", bevel=0.012)
        b.add_box((panel_span - 0.32, 0.56, 0.055), center=(cx, 0.86, desk_z_front + 0.022), mat="Mat_MahoganyWood", bevel=0.010)

    # 3. Thick Molded Overhanging Cornice Desktop (y = 1.34 -> 1.45m)
    b.add_box_bounds(-desk_hw - 0.14, desk_hw + 0.14, 1.34, 1.45, desk_z_back - 0.10, desk_z_front + 0.14,
                     mat="Mat_MahoganyWood", bevel=0.018)
    # Raised front privacy rail lip along top front edge
    b.add_box((desk_w + 0.18, 0.055, 0.08), center=(0.0, 1.45, desk_z_front + 0.06),
              mat="Mat_MahoganyWood", bevel=0.010)
    # Wing return caps
    for sx in (-1.0, 1.0):
        x0 = sx * (desk_hw + 0.08) - (0.48 if sx > 0 else 0.0)
        x1 = sx * (desk_hw + 0.08) + (0.0 if sx > 0 else 0.48)
        b.add_box_bounds(x0, x1, 1.34, 1.44, -hd + 0.06, desk_z_back, mat="Mat_MahoganyWood", bevel=0.014)

    # 4. Judicial Props on Desktop (y = 1.45m): Brass Banker's Lamp + Wooden Gavel & Soundblock!
    # Brass banker's lamp on left-front (-1.15, 1.45, 0.25)
    lx, lz = -1.15, 0.26
    b.add_revolved([(0.10, 0.0), (0.095, 0.025), (0.032, 0.055), (0.022, 0.28)], sides=8,
                   center=(lx, 1.45, lz), mat="Mat_BrassGold")
    b.add_prism(8, 0.055, 0.055, 0.24, center=(lx, 1.74, lz + 0.03), rot_deg=(0.0, 0.0, 90.0),
                mat="Accent_SunGold", bevel=0.008)
    b.add_box((0.26, 0.03, 0.075), center=(lx, 1.79, lz + 0.03), mat="Mat_BrassGold", bevel=0.005)

    # Soundblock + Carved Wooden Gavel on right-center (+0.78, 1.45, 0.28)
    gx, gz = 0.78, 0.28
    b.add_revolved([(0.105, 0.0), (0.105, 0.028), (0.088, 0.042), (0.088, 0.058)], sides=10,
                   center=(gx, 1.45, gz), mat="Mat_MahoganyWood")
    b.add_prism(10, 0.108, 0.108, 0.012, center=(gx, 1.472, gz), mat="Mat_BrassGold")
    # Gavel resting diagonally across soundblock
    b.add_prism(8, 0.014, 0.018, 0.28, center=(gx - 0.14, 1.525, gz - 0.02), rot_deg=(0.0, 22.0, 90.0),
                mat="Mat_MahoganyWood")
    b.add_prism(8, 0.040, 0.040, 0.11, center=(gx - 0.02, 1.535, gz + 0.02), rot_deg=(90.0, 22.0, 0.0),
                mat="Mat_MahoganyWood", bevel=0.008)
    b.add_prism(8, 0.043, 0.043, 0.018, center=(gx - 0.02, 1.535, gz + 0.02), rot_deg=(90.0, 22.0, 0.0),
                mat="Mat_BrassGold")

    return b.build_and_export(os.path.join(out_dir, "Court_JudgeBench.fbx"))


def build_court_prosecutor_lectern(out_dir: str):
    """Sculpted angled courtroom podium/lectern (width=1.45m, height=1.28m, depth=1.05m, bottom y=0, front facing +Z)
    with beveled panels, book lip, draped scarlet judicial cloth (Accent_ProsecutorScarlet), and brass trim!
    """
    b = FacetedBuilder("Court_ProsecutorLectern")

    W = 1.45
    H = 1.28
    D = 1.05

    # 1. Stepped Plinth Base (y = 0 -> 0.18m)
    b.add_box((W, 0.10, D), center=(0.0, 0.05, 0.0), mat="Mat_MahoganyWood", bevel=0.014)
    b.add_box((W - 0.14, 0.09, D - 0.14), center=(0.0, 0.14, 0.0), mat="Mat_MahoganyWood", bevel=0.012)
    b.add_box((W - 0.10, 0.025, D - 0.10), center=(0.0, 0.10, 0.0), mat="Mat_BrassGold")

    # 2. Tapered Paneled Podium Pedestal (y = 0.18 -> 1.14m)
    b.add_loft([
        [(-0.56, 0.18, -0.36), (0.56, 0.18, -0.36), (0.56, 0.18, 0.36), (-0.56, 0.18, 0.36)],
        [(-0.52, 1.14, -0.34), (0.52, 1.14, -0.34), (0.52, 1.14, 0.38), (-0.52, 1.14, 0.38)],
    ], mat="Mat_MahoganyWood")

    # Side recessed beveled moldings + corner pilasters
    for sx in (-1.0, 1.0):
        b.add_box((0.06, 0.78, 0.50), center=(sx * 0.54, 0.66, 0.01), mat="Mat_AmberCoffin", bevel=0.010)
        b.add_box((0.075, 0.64, 0.38), center=(sx * 0.545, 0.66, 0.01), mat="Mat_MahoganyWood", bevel=0.008)
        for sz in (-0.34, 0.35):
            b.add_box((0.11, 0.96, 0.11), center=(sx * 0.54, 0.66, sz), mat="Mat_MahoganyWood", bevel=0.010)

    # 3. Overhanging Slanted Reading Desk + Raised Book Lip (y = 1.12 -> 1.28m)
    # Sloped desk rises toward front (+Z) so speaker standing at -Z reads cleanly!
    b.add_box((W - 0.04, 0.075, D - 0.08), center=(0.0, 1.20, 0.02), rot_deg=(-12.0, 0.0, 0.0),
              mat="Mat_MahoganyWood", bevel=0.012)
    # Under-desk cornice collar
    b.add_box((W - 0.16, 0.08, D - 0.22), center=(0.0, 1.12, 0.02), mat="Mat_MahoganyWood", bevel=0.010)
    # Raised book stop lip at speaker's edge (-Z) & brass trim along front (+Z) crest
    b.add_box((W - 0.10, 0.048, 0.045), center=(0.0, 1.145, -0.42), rot_deg=(-12.0, 0.0, 0.0),
              mat="Mat_BrassGold", bevel=0.006)
    b.add_box((W - 0.08, 0.036, 0.045), center=(0.0, 1.275,  0.46), rot_deg=(-12.0, 0.0, 0.0),
              mat="Mat_BrassGold", bevel=0.005)

    # 4. Draped Scarlet Judicial Cloth hanging boldly down the front (+Z) face with sculpted faceted folds!
    cloth_w = 0.88
    n_folds = 5
    fold_w = cloth_w / n_folds
    for i in range(n_folds):
        fx = -cloth_w * 0.5 + (i + 0.5) * fold_w
        z_bulge = 0.42 + (0.035 if i % 2 == 0 else 0.010)
        # Tapered hanging cloth fold from top front rim down to pointed banner hem
        hem_y = 0.34 if i == n_folds // 2 else (0.40 if abs(i - n_folds // 2) == 1 else 0.46)
        b.add_loft([
            [(fx - fold_w * 0.48, 1.16, 0.39), (fx + fold_w * 0.48, 1.16, 0.39),
             (fx + fold_w * 0.46, 1.16, z_bulge + 0.02), (fx - fold_w * 0.46, 1.16, z_bulge + 0.02)],
            [(fx - fold_w * 0.46, hem_y, 0.38), (fx + fold_w * 0.46, hem_y, 0.38),
             (fx + fold_w * 0.42, hem_y, z_bulge + 0.015), (fx - fold_w * 0.42, hem_y, z_bulge + 0.015)],
        ], mat="Accent_ProsecutorScarlet")
        # Gold tassel/fringe hem bar at bottom of each fold
        b.add_box((fold_w * 0.92, 0.048, 0.042), center=(fx, hem_y - 0.024, z_bulge - 0.005),
                  mat="Mat_BrassGold", bevel=0.005)

    return b.build_and_export(os.path.join(out_dir, "Court_ProsecutorLectern.fbx"))


def build_court_gallery_bench(out_dir: str):
    """Detailed wooden courtroom gallery bench (length=3.6m along X, seat height=0.46m, bottom y=0, facing +Z)
    with sculpted curved armrests, beveled seat, angled paneled backrest, and sturdy end stanchions!
    """
    b = FacetedBuilder("Court_GalleryBench")

    L = 3.60
    hl = L * 0.5  # 1.80
    seat_y = 0.46

    # 1. Sturdy Sculpted End Stanchions + Center Support Stanchion (bottom at y=0)
    # Sculpted curved pew-end silhouette in YZ plane
    end_profile = [
        (0.00, -0.26), (0.00,  0.27), (0.08,  0.27), (0.12,  0.22),
        (0.40,  0.24), (0.64,  0.26), (0.68,  0.22), (0.68, -0.14),
        (0.95, -0.20), (0.95, -0.29), (0.44, -0.24), (0.08, -0.26),
    ]
    for sx in (-1.0, 1.0):
        ex = sx * (hl - 0.045)
        b.add_extruded_poly_yz(end_profile, ex - 0.042, ex + 0.042, mat="Mat_MahoganyWood", bevel=0.010)
        # Molded curved armrest cap on top of end stanchion
        b.add_box((0.115, 0.045, 0.46), center=(ex, 0.695, 0.04), mat="Mat_MahoganyWood", bevel=0.010)

    # 2 intermediate support legs underneath seat
    for ix in (-0.60, 0.60):
        b.add_box((0.065, seat_y - 0.04, 0.42), center=(ix, (seat_y - 0.04) * 0.5, 0.0),
                  mat="Mat_MahoganyWood", bevel=0.008)

    # 2. Deep Beveled Contoured Seat Plank (top cleanly at y = 0.46m!)
    b.add_box((L - 0.14, 0.045, 0.46), center=(0.0, seat_y - 0.0225, 0.02),
              mat="Mat_MahoganyWood", bevel=0.010, segments=2)
    # Under-seat apron & lower longitudinal stretcher beam
    b.add_box((L - 0.14, 0.075, 0.04), center=(0.0, seat_y - 0.075, 0.19), mat="Mat_MahoganyWood", bevel=0.005)
    b.add_box((L - 0.14, 0.065, 0.06), center=(0.0, 0.15, -0.02), mat="Mat_MahoganyWood", bevel=0.006)

    # 3. Angled Paneled Mahogany Backrest (y = 0.46 -> 0.96m, tilted back 10 deg)
    b.add_box((L - 0.12, 0.48, 0.042), center=(0.0, 0.71, -0.21), rot_deg=(-10.0, 0.0, 0.0),
              mat="Mat_MahoganyWood", bevel=0.008)
    # Thick molded top cap rail along backrest
    b.add_box((L - 0.08, 0.058, 0.072), center=(0.0, 0.96, -0.255), rot_deg=(-10.0, 0.0, 0.0),
              mat="Mat_MahoganyWood", bevel=0.010)
    # 4 Recessed decorative backrest panels along front & back
    for i in range(4):
        px = -1.26 + i * 0.84
        b.add_box((0.70, 0.30, 0.052), center=(px, 0.71, -0.205), rot_deg=(-10.0, 0.0, 0.0),
                  mat="Mat_AmberCoffin", bevel=0.008)

    return b.build_and_export(os.path.join(out_dir, "Court_GalleryBench.fbx"))


def build_court_defendant_dock(out_dir: str):
    """Heavy mitered mahogany defendant dock rail (width=2.6m, height=1.18m, depth=1.7m, bottom y=0,
    open at -Z for player, front rail at +Z) with thick beveled handrail, turned vertical balusters,
    and paneled kickboard right in front of the player!
    """
    b = FacetedBuilder("Court_DefendantDock")

    W = 2.60
    H = 1.18
    D = 1.70
    hw = W * 0.5  # 1.30
    hd = D * 0.5  # 0.85

    kick_h = 0.48
    rail_y = H - 0.045  # top cleanly at 1.18m

    # 1. Four Sturdy Corner Newel Posts (2 front at +Z, 2 rear at -Z)
    posts = [(-hw + 0.08, hd - 0.08), (hw - 0.08, hd - 0.08),
             (-hw + 0.08, -hd + 0.08), (hw - 0.08, -hd + 0.08)]
    for px, pz in posts:
        b.add_box((0.16, H - 0.06, 0.16), center=(px, (H - 0.06) * 0.5, pz),
                  mat="Mat_MahoganyWood", bevel=0.014)
        # Base plinth collar & top brass cap molding
        b.add_box((0.20, 0.10, 0.20), center=(px, 0.05, pz), mat="Mat_MahoganyWood", bevel=0.010)
        b.add_box((0.18, 0.025, 0.18), center=(px, H - 0.09, pz), mat="Mat_BrassGold", bevel=0.004)

    # 2. Paneled Lower Kickboard (front + left + right sides, y = 0 -> 0.48m)
    # Front kickboard
    b.add_box((W - 0.20, kick_h, 0.10), center=(0.0, kick_h * 0.5, hd - 0.08), mat="Mat_MahoganyWood", bevel=0.010)
    b.add_box((W - 0.14, 0.06, 0.14), center=(0.0, kick_h, hd - 0.08), mat="Mat_MahoganyWood", bevel=0.008)
    for i in range(3):
        bx = -0.74 + i * 0.74
        b.add_box((0.58, 0.28, 0.12), center=(bx, kick_h * 0.5, hd - 0.08), mat="Mat_AmberCoffin", bevel=0.008)

    # Left & right side kickboards
    for sx in (-1.0, 1.0):
        ex = sx * (hw - 0.08)
        b.add_box((0.10, kick_h, D - 0.20), center=(ex, kick_h * 0.5, 0.0), mat="Mat_MahoganyWood", bevel=0.010)
        b.add_box((0.14, 0.06, D - 0.14), center=(ex, kick_h, 0.0), mat="Mat_MahoganyWood", bevel=0.008)
        for sz in (-0.36, 0.36):
            b.add_box((0.12, 0.28, 0.56), center=(ex, kick_h * 0.5, sz), mat="Mat_AmberCoffin", bevel=0.008)

    # 3. Turned Vertical Balusters along Front (+Z) and Sides (-X/+X) (y = 0.50 -> 1.10m)
    bal_profile = [
        (0.036, 0.00), (0.036, 0.05), (0.024, 0.10), (0.040, 0.24),
        (0.034, 0.38), (0.022, 0.50), (0.036, 0.55), (0.036, 0.60),
    ]
    # Front balusters (7 evenly spaced)
    for i in range(7):
        bx = -0.90 + i * 0.30
        b.add_revolved(bal_profile, sides=8, center=(bx, kick_h + 0.02, hd - 0.08), mat="Mat_MahoganyWood")
    # Side balusters (4 per side)
    for sx in (-1.0, 1.0):
        ex = sx * (hw - 0.08)
        for i in range(4):
            bz = -0.45 + i * 0.30
            b.add_revolved(bal_profile, sides=8, center=(ex, kick_h + 0.02, bz), mat="Mat_MahoganyWood")

    # 4. Heavy Beveled Mitered Top Handrail (y = 1.09 -> 1.18m) wrapping Front & Sides!
    b.add_box((W + 0.02, 0.09, 0.20), center=(0.0, rail_y, hd - 0.08), mat="Mat_MahoganyWood", bevel=0.016, segments=2)
    for sx in (-1.0, 1.0):
        ex = sx * (hw - 0.08)
        b.add_box((0.20, 0.09, D + 0.02), center=(ex, rail_y, 0.0), mat="Mat_MahoganyWood", bevel=0.016, segments=2)
    # Brass reinforcement brackets at inner front corners
    for sx in (-1.0, 1.0):
        b.add_box((0.12, 0.02, 0.12), center=(sx * (hw - 0.14), rail_y - 0.045, hd - 0.14),
                  mat="Mat_BrassGold", bevel=0.003)

    return b.build_and_export(os.path.join(out_dir, "Court_DefendantDock.fbx"))


def build_court_tall_window_unit(out_dir: str):
    """Tall recessed French courtroom window (width=2.2m, height=3.6m, bottom y=0, facing +Z)
    with beveled plaster surround, multi-pane sunlit glass (Accent_WindowGlow),
    and open twin cobalt louvered shutters (Mat_CobaltShutter)!
    """
    b = FacetedBuilder("Court_TallWindowUnit")

    W = 2.20
    H = 3.60
    hw = W * 0.5  # 1.10
    surr_w = 0.22
    surr_d = 0.34

    # 1. Thick Beveled Warm-Ochre Plaster Surround Casing + Projecting Stone Sill
    # Left & right jambs
    b.add_box_bounds(-hw, -hw + surr_w, 0.0, H, -surr_d * 0.5, surr_d * 0.5, mat="Mat_WarmOchre", bevel=0.018)
    b.add_box_bounds( hw - surr_w, hw, 0.0, H, -surr_d * 0.5, surr_d * 0.5, mat="Mat_WarmOchre", bevel=0.018)
    # Top header cornice & lower sill
    b.add_box_bounds(-hw - 0.08, hw + 0.08, H - surr_w, H + 0.06, -surr_d * 0.5, surr_d * 0.5 + 0.06,
                     mat="Mat_WarmOchre", bevel=0.020)
    b.add_box_bounds(-hw - 0.06, hw + 0.06, 0.0, 0.14, -surr_d * 0.5, surr_d * 0.5 + 0.09,
                     mat="Mat_CreamStone", bevel=0.016)

    # 2. Recessed Multi-Pane Sunlit Glass (Accent_WindowGlow) + Transom & Mullion Grid
    inner_w = W - 2.0 * surr_w
    inner_h = H - surr_w - 0.14
    glass_y0 = 0.14
    glass_y1 = H - surr_w
    transom_y = 2.65

    b.add_box_bounds(-inner_w * 0.5, inner_w * 0.5, glass_y0, glass_y1, -0.14, -0.08, mat="Accent_WindowGlow")
    # Heavy transom divider bar separating upper highlight window & lower French panes
    b.add_box((inner_w + 0.04, 0.12, 0.16), center=(0.0, transom_y, -0.02), mat="Mat_WarmOchre", bevel=0.010)
    # Vertical center & cross mullions across glass
    b.add_box((0.065, inner_h, 0.09), center=(0.0, (glass_y0 + glass_y1) * 0.5, -0.05), mat="Mat_WarmOchre", bevel=0.006)
    for my in (0.76, 1.38, 2.00, 3.02):
        b.add_box((inner_w, 0.052, 0.08), center=(0.0, my, -0.05), mat="Mat_WarmOchre", bevel=0.005)
    for mx in (-inner_w * 0.25, inner_w * 0.25):
        b.add_box((0.036, transom_y - glass_y0, 0.06), center=(mx, (glass_y0 + transom_y) * 0.5, -0.05),
                  mat="Mat_WarmOchre", bevel=0.004)

    # 3. Open Twin Cobalt Louvered Shutters (Mat_CobaltShutter) flanking the lower window!
    sh_h = transom_y - glass_y0 - 0.04
    sh_w = inner_w * 0.50
    sh_y0 = glass_y0 + 0.02
    sh_cy = sh_y0 + sh_h * 0.5

    for side in (-1, 1):
        # Hinged at inner jamb front edge, opened wide (~148 deg outward / folded slightly angled into room!)
        hinge_x = side * (inner_w * 0.5 + 0.02)
        open_yaw = -side * 28.0
        rad = math.radians(open_yaw)
        # Position leaf folded back alongside wall surround, angled gracefully inward toward +Z
        lx = hinge_x + side * (sh_w * 0.5) * math.cos(rad)
        lz = surr_d * 0.5 + 0.05 + (sh_w * 0.5) * abs(math.sin(rad))

        # Outer shutter leaf frame
        b.add_box((sh_w, sh_h, 0.055), center=(lx, sh_cy, lz), rot_deg=(0.0, open_yaw, 0.0),
                  mat="Mat_CobaltShutter", bevel=0.007)
        # 18 crisp angled horizontal louver slats across each shutter leaf
        for s in range(18):
            sy = sh_y0 + 0.14 + (sh_h - 0.28) * (s / 17.0)
            b.add_box((sh_w - 0.12, 0.022, 0.078), center=(lx, sy, lz),
                      rot_deg=(32.0, open_yaw, 0.0), mat="Mat_CobaltShutter", bevel=0.002)
        # 3 Brass barrel hinges
        for hy in (sh_y0 + 0.25, sh_cy, sh_y0 + sh_h - 0.25):
            b.add_prism(8, 0.015, 0.015, 0.10, center=(hinge_x, hy, surr_d * 0.5 + 0.02), mat="Mat_BrassGold")

    return b.build_and_export(os.path.join(out_dir, "Court_TallWindowUnit.fbx"))


def build_all_courtroom(out_dir: str):
    return [
        build_court_coffered_ceiling_tile(out_dir),
        build_court_ceiling_fan(out_dir),
        build_court_judge_bench(out_dir),
        build_court_prosecutor_lectern(out_dir),
        build_court_gallery_bench(out_dir),
        build_court_defendant_dock(out_dir),
        build_court_tall_window_unit(out_dir),
    ]
