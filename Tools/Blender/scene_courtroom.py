"""Marionette Courtroom high-precision faceted FBX builders (V4 — matching concept_courtroom_v2_final)."""

import math
import os
from scene_common import FacetedBuilder


def build_court_coffered_ceiling_tile(out_dir: str):
    """Deep multi-stepped mitered mahogany & gold coffered ceiling bay (3.2m x 3.2m, top at y=0,
    hanging down to y=-0.36m) with vibrant turquoise inset panel (Mat_TurquoiseTile), stepped
    moldings, corner brass rosettes, and a sculpted octagonal central rosette boss!
    """
    b = FacetedBuilder("Court_CofferedCeilingTile")

    S = 3.20
    hs = S * 0.5  # 1.60

    # 1. Deeply recessed vibrant turquoise inset panel at top (y = -0.045 -> 0.0)
    b.add_box_bounds(-hs, hs, -0.045, 0.0, -hs, hs, mat="Mat_TurquoiseTile")

    def _add_square_frame(outer_h, inner_h, y0, y1, mat, bevel=0.008):
        thick = outer_h - inner_h
        b.add_box_bounds(-outer_h, outer_h, y0, y1, outer_h - thick, outer_h, mat=mat, bevel=bevel)
        b.add_box_bounds(-outer_h, outer_h, y0, y1, -outer_h, -outer_h + thick, mat=mat, bevel=bevel)
        b.add_box_bounds(-outer_h, -outer_h + thick, y0, y1, -inner_h, inner_h, mat=mat, bevel=bevel)
        b.add_box_bounds(outer_h - thick, outer_h, y0, y1, -inner_h, inner_h, mat=mat, bevel=bevel)

    # 4-tier stepped mitered coffer moldings descending cleanly toward room
    _add_square_frame(hs - 0.30, hs - 0.40, -0.10, -0.04, mat="Mat_BrassGold",    bevel=0.007)
    _add_square_frame(hs - 0.21, hs - 0.32, -0.18, -0.04, mat="Mat_SaffronWall",  bevel=0.010)
    _add_square_frame(hs - 0.11, hs - 0.23, -0.27, -0.04, mat="Mat_WarmOchre",    bevel=0.012)
    _add_square_frame(hs,        hs - 0.14, -0.35, -0.04, mat="Mat_MahoganyWood", bevel=0.015)

    # Lower brass soffit trim strip along outer mahogany beams
    _add_square_frame(hs - 0.02, hs - 0.08, -0.362, -0.342, mat="Mat_BrassGold", bevel=0.004)

    # Corner brass rosette bosses tucked cleanly inside 3.20m tile boundary for seamless edge-to-edge tiling
    for sx in (-1.0, 1.0):
        for sz in (-1.0, 1.0):
            b.add_revolved(
                [(0.088, 0.0), (0.080, -0.018), (0.056, -0.032), (0.026, -0.040)],
                sides=8, center=(sx * (hs - 0.095), -0.345, sz * (hs - 0.095)), mat="Mat_BrassGold"
            )

    # Sculpted 8-petal Central Octagonal Medallion Rosette Boss in center of turquoise panel!
    b.add_revolved(
        [(0.24, 0.0), (0.22, -0.018), (0.14, -0.038), (0.075, -0.056), (0.025, -0.068)],
        sides=8, center=(0.0, -0.042, 0.0), mat="Mat_BrassGold"
    )
    for k in range(8):
        ang = math.radians(k * 45.0)
        b.add_box((0.06, 0.022, 0.11),
                  center=(math.sin(ang) * 0.145, -0.058, math.cos(ang) * 0.145),
                  rot_deg=(0.0, k * 45.0, 0.0), mat="Mat_WarmOchre", bevel=0.004)

    return b.build_and_export(os.path.join(out_dir, "Court_CofferedCeilingTile.fbx"))


def build_court_ceiling_fan(out_dir: str):
    """Detailed 4-blade colonial courtroom ceiling fan (span=2.1m diameter, pivot at ceiling y=0
    hanging down ~0.92m) with fluted downrod, sculpted ventilated brass motor housing, angled
    mahogany paddle blades with brass blade irons, and hanging beaded pull-chain!
    """
    b = FacetedBuilder("Court_CeilingFan")

    # 1. Tiered Ceiling Canopy Rosette at y=0
    b.add_revolved(
        [(0.13, 0.0), (0.125, -0.025), (0.090, -0.048), (0.058, -0.074), (0.032, -0.102)],
        sides=12, center=(0.0, 0.0, 0.0), mat="Mat_BrassGold"
    )
    # 2. Fluted Brass Downrod (y = -0.08 -> -0.58)
    b.add_fluted_column(0.021, 0.021, 0.50, flutes=8, flute_depth=0.0025,
                        center=(0.0, -0.58, 0.0), mat="Mat_BrassGold", base_at_center=True)
    # Sculpted Brass Motor Housing with Ventilated Cooling Band & Turned Lower Finial
    b.add_revolved(
        [
            (0.032, -0.52), (0.072, -0.56), (0.155, -0.60), (0.198, -0.65),
            (0.205, -0.70), (0.198, -0.75), (0.148, -0.79), (0.078, -0.82),
            (0.042, -0.85), (0.018, -0.88),
        ],
        sides=14, center=(0.0, 0.0, 0.0), mat="Mat_BrassGold"
    )
    # Recessed dark cooling vent band + 14 raised brass cooling louver ribs
    b.add_prism(14, 0.202, 0.202, 0.038, center=(0.0, -0.70, 0.0), mat="Mat_WroughtIron")
    for k in range(14):
        ang = 2.0 * math.pi * k / 14.0
        b.add_box((0.010, 0.044, 0.012), center=(math.cos(ang) * 0.204, -0.70, math.sin(ang) * 0.204),
                  rot_deg=(0.0, -math.degrees(ang), 0.0), mat="Mat_BrassGold")

    # 3. 4 Ornate Scrolled Brass Blade Irons + 4 Wide Pitched Mahogany Paddle Blades (span = 2.10m!)
    blade_y = -0.715
    for i in range(4):
        yaw = i * 90.0 + 45.0
        rad = math.radians(yaw)
        # Ornate tapered brass blade iron bracket
        b.add_box((0.28, 0.022, 0.105), center=(0.0, blade_y + 0.014, 0.0), rot_deg=(0.0, yaw, 0.0),
                  mat="Mat_BrassGold", bevel=0.005)
        # Wide tapered faceted mahogany paddle blade (root 0.15 -> tip 0.24, length 0.86m)
        cx = 0.62 * math.cos(rad)
        cz = -0.62 * math.sin(rad)
        blade_pts = [
            (-0.43, -0.072), (0.32, -0.118), (0.43, -0.078),
            ( 0.43,  0.078), (0.32,  0.118), (-0.43,  0.072),
        ]
        b.add_extruded_poly_xz(blade_pts, -0.011, 0.011, center=(cx, blade_y, cz),
                               rot_deg=(12.0, yaw, 0.0), mat="Mat_MahoganyWood", bevel=0.003)
        # Recessed warm cane/amber decorative inset panel on blade face
        inset_pts = [
            (-0.30, -0.046), (0.25, -0.078), (0.33, -0.048),
            ( 0.33,  0.048), (0.25,  0.078), (-0.30,  0.046),
        ]
        b.add_extruded_poly_xz(inset_pts, -0.013, 0.013, center=(cx, blade_y, cz),
                               rot_deg=(12.0, yaw, 0.0), mat="Mat_AmberCoffin", bevel=0.002)
        # Ornate brass rivet mounting plate with 3 raised brass studs
        rx_p = 0.25 * math.cos(rad)
        rz_p = -0.25 * math.sin(rad)
        b.add_box((0.15, 0.028, 0.105), center=(rx_p, blade_y + 0.006, rz_p),
                  rot_deg=(12.0, yaw, 0.0), mat="Mat_BrassGold", bevel=0.004)

    # 4. Hanging Beaded Brass Pull-Chain & Teardrop Fob (y = -0.84 -> -1.04)
    b.add_strut((0.028, -0.83, 0.0), (0.028, -0.99, 0.0), radius=0.0035, sides=5, mat="Mat_BrassGold")
    for k in range(5):
        b.add_prism(6, 0.0065, 0.0065, 0.010, center=(0.028, -0.86 - k * 0.026, 0.0), mat="Mat_BrassGold")
    b.add_revolved([(0.005, 0.0), (0.014, -0.022), (0.012, -0.040), (0.004, -0.052)],
                   sides=8, center=(0.028, -0.985, 0.0), mat="Mat_BrassGold")

    return b.build_and_export(os.path.join(out_dir, "Court_CeilingFan.fbx"))


def build_court_judge_bench(out_dir: str):
    """Monumental classical Judge Dais (width=5.4m, height=1.55m, depth=1.8m, bottom y=0, front +Z)
    with stepped podium stairs, deeply recessed raised-molding wainscoting panels, carved fluted
    pilasters, molded overhanging desk cornice, brass banker's lamp, gavel, soundblock & law books!
    """
    b = FacetedBuilder("Court_JudgeBench")

    W = 5.40
    D = 1.80
    hw = W * 0.5   # 2.70
    hd = D * 0.5   # 0.90

    # 1. Two-Tier Stepped Classical Dais Platform with Brass Stair Nosings (y = 0 -> 0.40m)
    b.add_box_bounds(-hw, hw, 0.0, 0.20, -hd, hd, mat="Mat_MahoganyWood", bevel=0.015)
    b.add_box_bounds(-hw + 0.24, hw - 0.24, 0.20, 0.40, -hd, hd - 0.18, mat="Mat_MahoganyWood", bevel=0.015)
    b.add_box((W - 0.04, 0.024, 0.032), center=(0.0, 0.195, hd - 0.005), mat="Mat_BrassGold")
    b.add_box((W - 0.50, 0.024, 0.032), center=(0.0, 0.395, hd - 0.185), mat="Mat_BrassGold")

    # 2. Imposing Paneled Mahogany Bench Front & Wing Returns (y = 0.40 -> 1.44m, front at z = +0.58)
    desk_w = 4.64
    desk_hw = desk_w * 0.5
    desk_z_front = 0.58
    desk_z_back = -0.14

    b.add_box_bounds(-desk_hw, desk_hw, 0.40, 1.40, desk_z_back, desk_z_front, mat="Mat_MahoganyWood", bevel=0.016)
    for sx in (-1.0, 1.0):
        x0 = sx * desk_hw - (0.38 if sx > 0 else 0.0)
        x1 = sx * desk_hw + (0.0 if sx > 0 else 0.38)
        b.add_box_bounds(x0, x1, 0.40, 1.40, -hd + 0.10, desk_z_back + 0.05, mat="Mat_MahoganyWood", bevel=0.014)

    # 6 Carved Fluted Pilasters + 5 Deeply Recessed Raised-Molding Wainscoting Panels along Front (+Z)
    n_panels = 5
    panel_span = (desk_w - 0.36) / n_panels
    for i in range(n_panels + 1):
        px = -desk_hw + 0.18 + i * panel_span
        b.add_fluted_pilaster(0.15, 0.98, 0.095, flutes=3, center=(px, 0.41, desk_z_front - 0.01),
                              mat_shaft="Mat_MahoganyWood", mat_trim="Mat_MahoganyWood", mat_accent="Mat_BrassGold")
    for i in range(n_panels):
        cx = -desk_hw + 0.18 + (i + 0.5) * panel_span
        b.add_molded_panel_frame(panel_span - 0.20, 0.78, frame_w=0.068, depth=0.065,
                                 center=(cx, 0.90, desk_z_front - 0.005),
                                 mat_frame="Mat_AmberCoffin", mat_field="Mat_MahoganyWood",
                                 mat_inner="Mat_BrassGold", recess_field=False)

    # 3. Multi-Stepped Molded Overhanging Desk Cornice (y = 1.38 -> 1.55m!)
    # Lower dentil frieze molding under overhang
    b.add_box_bounds(-desk_hw - 0.08, desk_hw + 0.08, 1.37, 1.43, desk_z_back - 0.06, desk_z_front + 0.10,
                     mat="Mat_MahoganyWood", bevel=0.012)
    # Main overhanging molded desktop slab
    b.add_box_bounds(-desk_hw - 0.16, desk_hw + 0.16, 1.42, 1.50, desk_z_back - 0.12, desk_z_front + 0.16,
                     mat="Mat_MahoganyWood", bevel=0.018, segments=2)
    # Raised front privacy crest rail reaching exact height = 1.55m!
    b.add_box((desk_w + 0.20, 0.056, 0.085), center=(0.0, 1.522, desk_z_front + 0.075),
              mat="Mat_MahoganyWood", bevel=0.012)
    b.add_box((desk_w + 0.14, 0.018, 0.032), center=(0.0, 1.505, desk_z_front + 0.135), mat="Mat_BrassGold")
    # Wing return molded desk caps
    for sx in (-1.0, 1.0):
        x0 = sx * (desk_hw + 0.10) - (0.50 if sx > 0 else 0.0)
        x1 = sx * (desk_hw + 0.10) + (0.0 if sx > 0 else 0.50)
        b.add_box_bounds(x0, x1, 1.41, 1.50, -hd + 0.04, desk_z_back, mat="Mat_MahoganyWood", bevel=0.014)

    # 4. Judicial Desktop Props (y = 1.50m): Brass Banker's Lamp, Carved Gavel & Soundblock, Law Volumes!
    # Ornate Brass Banker's Lamp on left-front (-1.18, 1.50, 0.25)
    lx, lz = -1.18, 0.25
    b.add_revolved([(0.108, 0.0), (0.102, 0.022), (0.068, 0.042), (0.030, 0.068)],
                   sides=10, center=(lx, 1.50, lz), mat="Mat_BrassGold")
    b.add_tube_path([(lx, 1.56, lz), (lx, 1.72, lz - 0.03), (lx, 1.82, lz + 0.02)],
                    [0.018, 0.015, 0.013], sides=8, mat="Mat_BrassGold")
    b.add_prism(10, 0.060, 0.060, 0.26, center=(lx, 1.80, lz + 0.04), rot_deg=(0.0, 0.0, 90.0),
                mat="Accent_SunGold", bevel=0.008)
    b.add_box((0.28, 0.028, 0.080), center=(lx, 1.855, lz + 0.04), mat="Mat_BrassGold", bevel=0.006)

    # Turned Wooden Soundblock + Carved Gavel on right-center (+0.78, 1.50, 0.28)
    gx, gz = 0.78, 0.28
    b.add_revolved([(0.112, 0.0), (0.112, 0.024), (0.094, 0.038), (0.094, 0.058), (0.082, 0.064)],
                   sides=12, center=(gx, 1.50, gz), mat="Mat_MahoganyWood")
    b.add_prism(12, 0.115, 0.115, 0.012, center=(gx, 1.522, gz), mat="Mat_BrassGold")
    b.add_revolved([(0.011, 0.0), (0.017, 0.04), (0.012, 0.12), (0.016, 0.28)], sides=8,
                   center=(gx - 0.24, 1.578, gz - 0.06), rot_deg=(0.0, 22.0, -90.0), mat="Mat_MahoganyWood")
    b.add_revolved([(0.036, -0.058), (0.044, -0.035), (0.042, 0.0), (0.044, 0.035), (0.036, 0.058)],
                   sides=10, center=(gx - 0.01, 1.588, gz + 0.02), rot_deg=(90.0, 22.0, 0.0), mat="Mat_MahoganyWood")
    b.add_prism(10, 0.046, 0.046, 0.018, center=(gx - 0.01, 1.588, gz + 0.02),
                rot_deg=(90.0, 22.0, 0.0), mat="Mat_BrassGold")

    # Stacked French Penal Code Law Volumes on far right (+1.48, 1.50, 0.22)
    for k, (yaw_b, mat_b) in enumerate(((6.0, "Accent_ProsecutorScarlet"), (-8.0, "Mat_TerracottaDark"))):
        by = 1.526 + k * 0.052
        b.add_box((0.26, 0.046, 0.19), center=(1.48, by, 0.22), rot_deg=(0.0, yaw_b, 0.0), mat=mat_b, bevel=0.005)
        b.add_box((0.24, 0.036, 0.175), center=(1.485, by, 0.225), rot_deg=(0.0, yaw_b, 0.0), mat="Accent_BladeWhite")

    return b.build_and_export(os.path.join(out_dir, "Court_JudgeBench.fbx"))


def build_court_prosecutor_lectern(out_dir: str):
    """Ornate paneled mahogany prosecutor lectern (width=1.45m, height=1.28m, depth=1.05m, bottom y=0,
    front +Z) with angled reading desk, beveled book lip, sculpted side corbels, fluted front pilasters,
    open legal dossier, and sculpted draped Accent_ProsecutorScarlet judicial cloth with vertical folds!
    """
    b = FacetedBuilder("Court_ProsecutorLectern")

    W = 1.45
    D = 1.05

    # 1. Stepped Molded Plinth Base (y = 0 -> 0.19m)
    b.add_box((W, 0.10, D), center=(0.0, 0.05, 0.0), mat="Mat_MahoganyWood", bevel=0.014)
    b.add_box((W - 0.14, 0.095, D - 0.14), center=(0.0, 0.145, 0.0), mat="Mat_MahoganyWood", bevel=0.012)
    b.add_box((W - 0.10, 0.024, D - 0.10), center=(0.0, 0.10, 0.0), mat="Mat_BrassGold")

    # 2. Tapered Paneled Podium Pedestal + Fluted Corner Pilasters + Sculpted Side Corbels
    b.add_loft([
        [(-0.56, 0.19, -0.36), (0.56, 0.19, -0.36), (0.56, 0.19, 0.36), (-0.56, 0.19, 0.36)],
        [(-0.52, 1.13, -0.34), (0.52, 1.13, -0.34), (0.52, 1.13, 0.38), (-0.52, 1.13, 0.38)],
    ], mat="Mat_MahoganyWood")

    # Fluted front corner pilasters & raised-molding side panels + sculpted side S-corbels!
    for sx in (-1.0, 1.0):
        # Fluted front pilaster framing the scarlet cloth
        b.add_fluted_pilaster(0.14, 0.92, 0.085, flutes=3, center=(sx * 0.49, 0.20, 0.34),
                              mat_shaft="Mat_MahoganyWood", mat_trim="Mat_MahoganyWood", mat_accent="Mat_BrassGold")
        # Rear corner pilaster
        b.add_box((0.11, 0.94, 0.11), center=(sx * 0.53, 0.66, -0.34), mat="Mat_MahoganyWood", bevel=0.010)
        # Side recessed beveled panel
        b.add_box((0.058, 0.76, 0.48), center=(sx * 0.54, 0.66, 0.01), mat="Mat_AmberCoffin", bevel=0.010)
        b.add_box((0.074, 0.60, 0.34), center=(sx * 0.548, 0.66, 0.01), mat="Mat_MahoganyWood", bevel=0.008)
        # Sculpted S-curve side corbel bracket supporting overhanging reading desk!
        b.add_extruded_poly_xy(
            [(sx * 0.52, 1.14), (sx * 0.70, 1.14), (sx * 0.68, 1.04),
             (sx * 0.59, 0.94), (sx * 0.58, 0.80), (sx * 0.52, 0.74)],
            -0.12, 0.16, mat="Mat_MahoganyWood", bevel=0.009
        )

    # 3. Overhanging Angled Reading Desk + Brass Book Lip + Open Legal Dossier
    b.add_box((W - 0.04, 0.076, D - 0.08), center=(0.0, 1.20, 0.02), rot_deg=(-12.0, 0.0, 0.0),
              mat="Mat_MahoganyWood", bevel=0.014, segments=2)
    b.add_box((W - 0.16, 0.082, D - 0.22), center=(0.0, 1.12, 0.02), mat="Mat_MahoganyWood", bevel=0.010)
    b.add_box((W - 0.10, 0.048, 0.046), center=(0.0, 1.145, -0.42), rot_deg=(-12.0, 0.0, 0.0),
              mat="Mat_BrassGold", bevel=0.006)
    b.add_box((W - 0.08, 0.036, 0.046), center=(0.0, 1.275,  0.46), rot_deg=(-12.0, 0.0, 0.0),
              mat="Mat_BrassGold", bevel=0.005)
    # Open white indictment dossier resting on angled desk
    b.add_box((0.52, 0.018, 0.34), center=(0.0, 1.245, 0.00), rot_deg=(-12.0, 0.0, 0.0),
              mat="Accent_BladeWhite", bevel=0.004)
    b.add_box((0.55, 0.012, 0.37), center=(0.0, 1.236, 0.00), rot_deg=(-12.0, 0.0, 0.0),
              mat="Mat_TerracottaDark", bevel=0.003)

    # 4. Sculpted Draped Accent_ProsecutorScarlet Judicial Cloth with 9 Deep Cascading Vertical Folds!
    cloth_w = 0.84
    n_folds = 9
    fold_w = cloth_w / n_folds
    for i in range(n_folds):
        u = (i + 0.5) / n_folds  # 0..1 across width
        fx = -cloth_w * 0.5 + u * cloth_w
        # Alternating deep sinusoidal vertical fabric pleats!
        z_crest = 0.425 + (0.042 if i % 2 == 0 else 0.010)
        z_mid   = 0.415 + (0.034 if i % 2 == 0 else 0.008)
        # Graceful pointed banner hem deepest at center
        dist_c = abs(u - 0.5) * 2.0  # 0 at center, 1 at edges
        hem_y = 0.32 + dist_c * 0.16
        b.add_loft([
            [(fx - fold_w * 0.50, 1.18, 0.39), (fx + fold_w * 0.50, 1.18, 0.39),
             (fx + fold_w * 0.44, 1.18, z_crest + 0.016), (fx - fold_w * 0.44, 1.18, z_crest + 0.016)],
            [(fx - fold_w * 0.48, 0.78, 0.39), (fx + fold_w * 0.48, 0.78, 0.39),
             (fx + fold_w * 0.42, 0.78, z_mid + 0.018), (fx - fold_w * 0.42, 0.78, z_mid + 0.018)],
            [(fx - fold_w * 0.45, hem_y, 0.385), (fx + fold_w * 0.45, hem_y, 0.385),
             (fx + fold_w * 0.38, hem_y, z_crest + 0.014), (fx - fold_w * 0.38, hem_y, z_crest + 0.014)],
        ], mat="Accent_ProsecutorScarlet")
        # Gold bullion fringe hem + hanging tassel drop at bottom of every fold!
        b.add_box((fold_w * 0.94, 0.042, 0.038), center=(fx, hem_y - 0.020, z_crest - 0.002),
                  mat="Mat_BrassGold", bevel=0.004)
        if i in (0, 2, 4, 6, 8):
            b.add_revolved([(0.008, 0.0), (0.016, -0.025), (0.018, -0.065), (0.006, -0.082)],
                           sides=6, center=(fx, hem_y - 0.038, z_crest + 0.002), mat="Mat_BrassGold")

    return b.build_and_export(os.path.join(out_dir, "Court_ProsecutorLectern.fbx"))


def build_court_gallery_bench(out_dir: str):
    """High-precision courtroom wooden gallery bench (length=3.6m, seat=0.46m, bottom y=0, facing +Z)
    with curved ergonomic paneled backrest, sculpted scrolled wooden armrests, beveled bullnose
    seat plank, and solid carved end stanchions!
    """
    b = FacetedBuilder("Court_GalleryBench")

    L = 3.60
    hl = L * 0.5  # 1.80
    seat_y = 0.46

    # 1. Solid Carved Pew-End Stanchions with Recessed Side Panels & Sculpted Scrolled Armrests
    end_profile = [
        (0.00, -0.27), (0.00,  0.28), (0.08,  0.28), (0.12,  0.22),
        (0.40,  0.24), (0.64,  0.28), (0.70,  0.24), (0.70, -0.14),
        (0.98, -0.21), (0.98, -0.30), (0.44, -0.25), (0.08, -0.27),
    ]
    for sx in (-1.0, 1.0):
        ex = sx * (hl - 0.048)
        b.add_extruded_poly_yz(end_profile, ex - 0.044, ex + 0.044, mat="Mat_MahoganyWood", bevel=0.010)
        # Recessed decorative amber inset panel on outer face of pew end
        b.add_box((0.020, 0.42, 0.34), center=(ex + sx * 0.042, 0.38, 0.01), mat="Mat_AmberCoffin", bevel=0.006)
        # Sculpted scrolled wooden armrest cap curving down gracefully at front!
        arm_pts = [
            (ex, 0.715, -0.18),
            (ex, 0.715,  0.04),
            (ex, 0.710,  0.20),
            (ex, 0.675,  0.28),
            (ex, 0.635,  0.26),
        ]
        b.add_tube_path(arm_pts, [0.056, 0.058, 0.056, 0.048, 0.038], sides=8,
                        mat="Mat_MahoganyWood", scale_xy=(1.15, 0.55))

    # 2 Carved intermediate support stanchions underneath seat
    for ix in (-0.60, 0.60):
        b.add_box((0.070, seat_y - 0.04, 0.44), center=(ix, (seat_y - 0.04) * 0.5, 0.01),
                  mat="Mat_MahoganyWood", bevel=0.010)
        b.add_box((0.105, 0.06, 0.48), center=(ix, 0.03, 0.01), mat="Mat_MahoganyWood", bevel=0.008)

    # 2. Contoured Beveled Bullnose Seat Plank (top cleanly at y = 0.46m!)
    b.add_box((L - 0.14, 0.046, 0.47), center=(0.0, seat_y - 0.023, 0.025),
              mat="Mat_MahoganyWood", bevel=0.014, segments=2)
    b.add_box((L - 0.14, 0.075, 0.042), center=(0.0, seat_y - 0.076, 0.20), mat="Mat_MahoganyWood", bevel=0.006)
    b.add_box((L - 0.14, 0.068, 0.062), center=(0.0, 0.15, -0.02), mat="Mat_MahoganyWood", bevel=0.007)

    # 3. Ergonomic Curved Paneled Mahogany Backrest (y = 0.46 -> 0.99m)
    # Multi-station curved lumbar profile along X
    back_rings = []
    for x_pos in (-hl + 0.06, 0.0, hl - 0.06):
        back_rings.append([
            (x_pos, 0.46, -0.175), (x_pos, 0.46, -0.215),
            (x_pos, 0.68, -0.245), (x_pos, 0.95, -0.285),
            (x_pos, 0.95, -0.245), (x_pos, 0.68, -0.202),
        ])
    b.add_loft(back_rings, mat="Mat_MahoganyWood", cap_start=True, cap_end=True)

    # Thick molded bullnose top crest rail along backrest
    b.add_box((L - 0.06, 0.064, 0.082), center=(0.0, 0.975, -0.268), rot_deg=(-11.0, 0.0, 0.0),
              mat="Mat_MahoganyWood", bevel=0.014, segments=2)

    # 4 Deeply Molded Recessed Backrest Panels + Carved Divider Stiles
    for i in range(4):
        px = -1.26 + i * 0.84
        b.add_box((0.72, 0.34, 0.048), center=(px, 0.72, -0.228), rot_deg=(-11.0, 0.0, 0.0),
                  mat="Mat_AmberCoffin", bevel=0.010)
        b.add_box((0.58, 0.22, 0.056), center=(px, 0.72, -0.226), rot_deg=(-11.0, 0.0, 0.0),
                  mat="Mat_MahoganyWood", bevel=0.008)
    for sx in (-0.84, 0.0, 0.84):
        b.add_box((0.085, 0.46, 0.062), center=(sx, 0.72, -0.230), rot_deg=(-11.0, 0.0, 0.0),
                  mat="Mat_MahoganyWood", bevel=0.008)

    return b.build_and_export(os.path.join(out_dir, "Court_GalleryBench.fbx"))


def build_court_defendant_dock(out_dir: str):
    """Heavy mitered mahogany defendant dock enclosure (width=2.64m, height=1.18m, depth=1.70m,
    bottom y=0, open -Z, front rail +Z) matching foreground of concept_courtroom_v2_final!
    Features thick chamfered mitered top rail, 15 sculpted turned vertical balusters, raised-panel
    lower kickboard, and sturdy paneled corner newel posts!
    """
    b = FacetedBuilder("Court_DefendantDock")

    W = 2.64
    H = 1.18
    D = 1.70
    hw = W * 0.5  # 1.32
    hd = D * 0.5  # 0.85

    kick_h = 0.48
    rail_y = H - 0.046  # top cleanly at 1.18m

    # 1. Four Massive Paneled Corner Newel Posts (2 front +Z, 2 rear -Z)
    posts = [(-hw + 0.09, hd - 0.09), (hw - 0.09, hd - 0.09),
             (-hw + 0.09, -hd + 0.09), (hw - 0.09, -hd + 0.09)]
    for px, pz in posts:
        b.add_box((0.175, H - 0.06, 0.175), center=(px, (H - 0.06) * 0.5, pz),
                  mat="Mat_MahoganyWood", bevel=0.015)
        # Stepped base plinth & mid-collar & upper brass necking ring
        b.add_box((0.225, 0.11, 0.225), center=(px, 0.055, pz), mat="Mat_MahoganyWood", bevel=0.012)
        b.add_box((0.205, 0.055, 0.205), center=(px, kick_h, pz), mat="Mat_MahoganyWood", bevel=0.008)
        b.add_box((0.195, 0.026, 0.195), center=(px, H - 0.098, pz), mat="Mat_BrassGold", bevel=0.004)
        # Recessed decorative amber vertical panels on newel post faces
        b.add_box((0.186, 0.44, 0.095), center=(px, 0.78, pz), mat="Mat_AmberCoffin", bevel=0.006)
        b.add_box((0.095, 0.44, 0.186), center=(px, 0.78, pz), mat="Mat_AmberCoffin", bevel=0.006)

    # 2. Raised-Panel Molded Lower Kickboard (front + left + right sides, y = 0 -> 0.48m)
    # Front kickboard + 3 recessed raised-molding panels
    b.add_box((W - 0.22, kick_h, 0.11), center=(0.0, kick_h * 0.5, hd - 0.09), mat="Mat_MahoganyWood", bevel=0.012)
    b.add_box((W - 0.14, 0.064, 0.16), center=(0.0, kick_h, hd - 0.09), mat="Mat_MahoganyWood", bevel=0.010)
    b.add_box((W - 0.14, 0.09, 0.15), center=(0.0, 0.045, hd - 0.09), mat="Mat_MahoganyWood", bevel=0.008)
    for i in range(3):
        bx = -0.75 + i * 0.75
        b.add_box((0.60, 0.29, 0.125), center=(bx, kick_h * 0.52, hd - 0.09), mat="Mat_AmberCoffin", bevel=0.010)
        b.add_box((0.48, 0.19, 0.135), center=(bx, kick_h * 0.52, hd - 0.09), mat="Mat_MahoganyWood", bevel=0.008)

    # Left & right side kickboards + raised panels
    for sx in (-1.0, 1.0):
        ex = sx * (hw - 0.09)
        b.add_box((0.11, kick_h, D - 0.22), center=(ex, kick_h * 0.5, 0.0), mat="Mat_MahoganyWood", bevel=0.012)
        b.add_box((0.16, 0.064, D - 0.14), center=(ex, kick_h, 0.0), mat="Mat_MahoganyWood", bevel=0.010)
        b.add_box((0.15, 0.09, D - 0.14), center=(ex, 0.045, 0.0), mat="Mat_MahoganyWood", bevel=0.008)
        for sz in (-0.36, 0.36):
            b.add_box((0.125, 0.29, 0.56), center=(ex, kick_h * 0.52, sz), mat="Mat_AmberCoffin", bevel=0.010)
            b.add_box((0.135, 0.19, 0.44), center=(ex, kick_h * 0.52, sz), mat="Mat_MahoganyWood", bevel=0.008)

    # 3. 15 Finely Sculpted Classical Turned Vertical Balusters (12-sided lathe profile!)
    bal_profile = [
        (0.042, 0.00), (0.042, 0.04), (0.028, 0.08), (0.036, 0.11),
        (0.022, 0.15), (0.044, 0.25), (0.046, 0.31), (0.032, 0.40),
        (0.022, 0.47), (0.032, 0.51), (0.026, 0.55), (0.040, 0.58), (0.040, 0.61),
    ]
    for i in range(7):
        bx = -0.90 + i * 0.30
        b.add_revolved(bal_profile, sides=12, center=(bx, kick_h + 0.015, hd - 0.09), mat="Mat_MahoganyWood")
    for sx in (-1.0, 1.0):
        ex = sx * (hw - 0.09)
        for i in range(4):
            bz = -0.45 + i * 0.30
            b.add_revolved(bal_profile, sides=12, center=(ex, kick_h + 0.015, bz), mat="Mat_MahoganyWood")

    # 4. Heavy Chamfered Mitered Top Handrail (width = 2.64m, top cleanly at y = 1.18m!)
    # Under-rail cove molding
    b.add_box((W - 0.08, 0.038, 0.15), center=(0.0, rail_y - 0.052, hd - 0.09), mat="Mat_MahoganyWood", bevel=0.008)
    b.add_box((W, 0.092, 0.21), center=(0.0, rail_y, hd - 0.09), mat="Mat_MahoganyWood", bevel=0.020, segments=2)
    for sx in (-1.0, 1.0):
        ex = sx * (hw - 0.09)
        b.add_box((0.15, 0.038, D - 0.08), center=(ex, rail_y - 0.052, 0.0), mat="Mat_MahoganyWood", bevel=0.008)
        b.add_box((0.21, 0.092, D), center=(ex, rail_y, 0.0), mat="Mat_MahoganyWood", bevel=0.020, segments=2)
        # Brass corner reinforcement brackets on inner mitered front corners
        b.add_box((0.14, 0.022, 0.14), center=(sx * (hw - 0.15), rail_y - 0.048, hd - 0.15),
                  mat="Mat_BrassGold", bevel=0.004)

    return b.build_and_export(os.path.join(out_dir, "Court_DefendantDock.fbx"))


def build_court_tall_window_unit(out_dir: str):
    """Tall deeply recessed courtroom window (width=2.2m, height=3.6m, bottom y=0, facing +Z)
    with classical plaster architrave & pediment sill, multi-pane wooden muntin grid, glowing
    amber glass (Accent_WindowGlow), and twin angled open cobalt louvered shutters (22 slats each)!
    """
    b = FacetedBuilder("Court_TallWindowUnit")

    W = 2.20
    H = 3.60
    hw = W * 0.5   # 1.10
    surr_w = 0.22
    surr_d = 0.36

    # 1. Classical Molded Plaster Architrave Surround + Stepped Cornice Header + Corbelled Stone Sill
    for sx in (-1.0, 1.0):
        jx0 = -hw if sx < 0 else hw - surr_w
        jx1 = -hw + surr_w if sx < 0 else hw
        b.add_box_bounds(jx0, jx1, 0.0, H, -surr_d * 0.5, surr_d * 0.5, mat="Mat_WarmOchre", bevel=0.018)
        # Raised classical architrave edge fillet
        fx = jx0 + 0.035 if sx < 0 else jx1 - 0.035
        b.add_box((0.065, H - 0.16, 0.055), center=(fx, H * 0.5, surr_d * 0.5 + 0.02),
                  mat="Mat_SaffronWall", bevel=0.008)
    # Stepped classical pediment header cornice
    b.add_box_bounds(-hw - 0.06, hw + 0.06, H - surr_w, H + 0.02, -surr_d * 0.5, surr_d * 0.5 + 0.05,
                     mat="Mat_WarmOchre", bevel=0.018)
    b.add_box_bounds(-hw - 0.12, hw + 0.12, H + 0.01, H + 0.10, -surr_d * 0.5, surr_d * 0.5 + 0.11,
                     mat="Mat_SaffronWall", bevel=0.018)
    # Projecting stone sill + twin sculpted sill corbels
    b.add_box_bounds(-hw - 0.08, hw + 0.08, 0.0, 0.145, -surr_d * 0.5, surr_d * 0.5 + 0.11,
                     mat="Mat_CreamStone", bevel=0.016)
    for sx in (-0.78, 0.78):
        b.add_box((0.14, 0.14, 0.12), center=(sx, 0.07, surr_d * 0.5 + 0.05), mat="Mat_WarmOchre", bevel=0.010)

    # 2. Recessed Glowing Amber Glass (Accent_WindowGlow) + Multi-Pane Wooden Muntin Grid
    inner_w = W - 2.0 * surr_w
    inner_h = H - surr_w - 0.145
    glass_y0 = 0.145
    glass_y1 = H - surr_w
    transom_y = 2.66

    b.add_box_bounds(-inner_w * 0.5, inner_w * 0.5, glass_y0, glass_y1, -0.15, -0.09, mat="Accent_WindowGlow")
    # Heavy molded transom divider bar
    b.add_box((inner_w + 0.04, 0.13, 0.18), center=(0.0, transom_y, -0.02), mat="Mat_WarmOchre", bevel=0.012)
    # Center vertical meeting rail + horizontal muntins + sub-vertical sash bars
    b.add_box((0.068, inner_h, 0.095), center=(0.0, (glass_y0 + glass_y1) * 0.5, -0.055), mat="Mat_WarmOchre", bevel=0.006)
    for my in (0.76, 1.38, 2.00, 3.04):
        b.add_box((inner_w, 0.050, 0.082), center=(0.0, my, -0.055), mat="Mat_WarmOchre", bevel=0.005)
    for mx in (-inner_w * 0.25, inner_w * 0.25):
        b.add_box((0.038, inner_h, 0.065), center=(mx, (glass_y0 + glass_y1) * 0.5, -0.055),
                  mat="Mat_WarmOchre", bevel=0.004)

    # 3. Twin Angled Open Cobalt Louvered Shutters (Mat_CobaltShutter) with 22 Slats Each + Tilt Rod + Hinges!
    sh_h = transom_y - glass_y0 - 0.03
    sh_w = inner_w * 0.50
    sh_y0 = glass_y0 + 0.015
    sh_cy = sh_y0 + sh_h * 0.5

    for side in (-1, 1):
        hinge_x = side * (inner_w * 0.5 + 0.025)
        open_yaw = -side * 28.0
        rad = math.radians(open_yaw)
        lx = hinge_x + side * (sh_w * 0.5) * math.cos(rad)
        lz = surr_d * 0.5 + 0.05 + (sh_w * 0.5) * abs(math.sin(rad))

        # Outer leaf frame slab + raised perimeter stiles/rails
        b.add_box((sh_w, sh_h, 0.052), center=(lx, sh_cy, lz), rot_deg=(0.0, open_yaw, 0.0),
                  mat="Mat_CobaltShutter", bevel=0.007)
        # Middle horizontal lock rail dividing upper & lower louver bays
        b.add_box((sh_w - 0.02, 0.09, 0.062), center=(lx, sh_cy - 0.08, lz), rot_deg=(0.0, open_yaw, 0.0),
                  mat="Mat_CobaltShutter", bevel=0.005)
        # 22 crisp angled horizontal louver slats across each shutter leaf
        for s in range(22):
            sy = sh_y0 + 0.12 + (sh_h - 0.24) * (s / 21.0)
            if abs(sy - (sh_cy - 0.08)) < 0.055:
                continue
            b.add_box((sh_w - 0.12, 0.020, 0.080), center=(lx, sy, lz),
                      rot_deg=(34.0, open_yaw, 0.0), mat="Mat_CobaltShutter", bevel=0.002)
        # 3 Brass barrel hinges
        for hy in (sh_y0 + 0.24, sh_cy, sh_y0 + sh_h - 0.24):
            b.add_prism(8, 0.016, 0.016, 0.11, center=(hinge_x, hy, surr_d * 0.5 + 0.025), mat="Mat_BrassGold")

    return b.build_and_export(os.path.join(out_dir, "Court_TallWindowUnit.fbx"))


def build_court_pilaster_wall_bay(out_dir: str):
    """NEW HERO ASSET: Classical courtroom wall bay directly matching concept_courtroom_v2_final!
    Exact bounds: width=4.2m (x in [-2.1..+2.1]), height=5.4m (y in [0.0..5.4]),
    depth=0.38m (z in [-0.19..+0.19]), bottom y=0, front +Z.
    Features sculpted fluted saffron pilasters with capitals & plinths, recessed golden framed
    wall boiserie panel, upper entablature cornice, lower dado wainscot, and rich coral surround!
    """
    b = FacetedBuilder("Court_PilasterWallBay")

    W = 4.20
    H = 5.40
    D = 0.38
    hw = W * 0.5   # 2.10
    hd = D * 0.5   # 0.19
    z_back = -hd
    z_wall = -0.10   # main coral wall front plane (pilasters & cornice project cleanly to z = +0.19!)

    # 1. Rich Coral-Terracotta Main Wall Surround (4.2m x 5.4m)
    b.add_box_bounds(-hw, hw, 0.0, H, z_back, z_wall, mat="Mat_CoralTerracotta")

    # 2. Continuous Lower Dado Wainscoting & Mahogany Baseboard (y = 0 -> 1.12m)
    b.add_box_bounds(-hw, hw, 0.0, 0.18, z_wall, z_wall + 0.08, mat="Mat_MahoganyWood", bevel=0.010)
    b.add_box_bounds(-hw, hw, 0.18, 1.04, z_wall, z_wall + 0.045, mat="Mat_CoralTerracotta", bevel=0.008)
    # Recessed lower wainscot boiserie panel under main panel
    b.add_molded_panel_frame(2.44, 0.62, frame_w=0.075, depth=0.065,
                             center=(0.0, 0.61, z_wall + 0.035),
                             mat_frame="Mat_WarmOchre", mat_field="Mat_SaffronWall",
                             mat_inner="Mat_BrassGold", recess_field=True)
    # Molded projecting dado chair rail at y = 1.04..1.14
    b.add_box_bounds(-hw, hw, 1.04, 1.14, z_wall, z_wall + 0.105, mat="Mat_WarmOchre", bevel=0.014)

    # 3. Twin Sculpted Fluted Classical Saffron Pilasters cleanly inside [-2.10..+2.10] for seamless bay tiling!
    for sx in (-1.0, 1.0):
        px = sx * (hw - 0.35)  # +/- 1.75m -> capital (width 0.44+0.22=0.66) spans cleanly within +/-2.08m!
        b.add_fluted_pilaster(
            width=0.44, height=4.92, depth=0.13, flutes=5,
            center=(px, 0.0, z_wall),
            mat_shaft="Mat_SaffronWall", mat_trim="Mat_WarmOchre", mat_accent="Mat_BrassGold"
        )

    # 4. Recessed Golden Framed Classical Wall Boiserie Panel (centerpiece matching concept_courtroom_v2_final!)
    b.add_molded_panel_frame(
        width=2.48, height=3.10, frame_w=0.14, depth=0.095,
        center=(0.0, 3.01, z_wall),
        mat_frame="Mat_WarmOchre", mat_field="Mat_SaffronWall",
        mat_inner="Mat_BrassGold", recess_field=True
    )
    b.add_molded_panel_frame(
        width=2.04, height=2.66, frame_w=0.045, depth=0.048,
        center=(0.0, 3.01, z_wall + 0.025),
        mat_frame="Mat_BrassGold", mat_field=None, mat_inner=None, recess_field=True
    )

    # 5. Classical Upper Entablature Architrave, Frieze & Projecting Stepped Cornice (y = 4.90 -> 5.40m, z <= +0.19)
    b.add_box_bounds(-hw, hw, 4.90, 5.02, z_wall, z_wall + 0.14, mat="Mat_WarmOchre", bevel=0.012)
    b.add_box_bounds(-hw, hw, 5.02, 5.20, z_wall, z_wall + 0.11, mat="Mat_SaffronWall", bevel=0.010)
    for i in range(14):
        dx = -hw + (i + 0.5) * (W / 14.0)
        b.add_box((0.15, 0.08, 0.14), center=(dx, 5.22, z_wall + 0.12), mat="Mat_WarmOchre", bevel=0.006)
    b.add_box_bounds(-hw, hw, 5.24, H, z_wall, hd, mat="Mat_WarmOchre", bevel=0.018)

    return b.build_and_export(os.path.join(out_dir, "Court_PilasterWallBay.fbx"))


def build_all_courtroom(out_dir: str):
    return [
        build_court_coffered_ceiling_tile(out_dir),
        build_court_ceiling_fan(out_dir),
        build_court_judge_bench(out_dir),
        build_court_prosecutor_lectern(out_dir),
        build_court_gallery_bench(out_dir),
        build_court_defendant_dock(out_dir),
        build_court_tall_window_unit(out_dir),
        build_court_pilaster_wall_bay(out_dir),
    ]
