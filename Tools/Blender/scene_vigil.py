"""Marengo vigil room in amber timber, cobalt and sculpted plaster."""

import itertools
import math
import os
import sys

SCRIPT_DIR = os.path.dirname(os.path.abspath(__file__))
if SCRIPT_DIR not in sys.path:
    sys.path.insert(0, SCRIPT_DIR)

from scene_common import FacetedBuilder, add_cup, arch_profile, rectangular_ring

WOOD = "Mat_MahoganyWood"
AMBER = "Mat_AmberCoffin"
BRASS = "Mat_BrassGold"
IRON = "Mat_WroughtIron"
COBALT = "Mat_CobaltShutter"
CORAL = "Mat_CoralTerracotta"
SAFFRON = "Mat_SaffronWall"
PLASTER = "Mat_WarmPlaster"
STONE = "Mat_CreamStone"
OCHRE = "Mat_WarmOchre"
TERRACOTTA = "Mat_TerracottaDark"
PALM_GREEN = "Mat_PalmEmerald"
PALM_TRUNK = "Mat_PalmTrunk"
GLASS = "Mat_DeepOcean"
GLOW = "Accent_WindowGlow"


def build_vigil_coffin_assembly(out_dir):
    b = FacetedBuilder("Vigil_CoffinAssembly")
    # Twin A-frame mahogany trestles firmly grounded at y = 0.000
    for x in (-0.64, 0.64):
        for side in (-1, 1):
            b.loft([rectangular_ring(0.13, 0.13, 0.0, x, side*0.395, 0.012),
                    rectangular_ring(0.106, 0.11, 0.53, x, side*0.14, 0.010)], WOOD)
        b.box(x-.077, x+.077, .51, .61, -.407, .407, WOOD, bevel=.012)
        b.box(x-.051, x+.051, .177, .244, -.329, .329, AMBER, bevel=.007)

    # Classic French hexagonal coffin plan (wider at shoulders x=-0.43, tapering toward head & foot)
    plan = [(-1.056, -.194), (-.43, -.435), (1.056, -.245),
            (1.056, .245), (-.43, .435), (-1.056, .194)]
    levels = [(.610, .890), (.635, .965), (.666, .965), (.690, .910),
              (1.000, .967), (1.022, 1.005), (1.072, 1.005), (1.205, .785)]
    b.loft([[(x*s, y, z*s) for x, z in plan] for y, s in levels],
           [AMBER, AMBER, AMBER, AMBER, AMBER, WOOD, AMBER, AMBER, AMBER])

    # Crisp brass side carry handles along the tapered flanks (2 per side)
    for side in (-1, 1):
        for x, z_hull, yaw in ((-0.74, 0.305, -0.34), (0.36, 0.338, 0.12)):
            dx = 0.095 * math.cos(yaw)
            dz = 0.095 * math.sin(yaw) * side
            p0 = (x - dx, 0.855, side * z_hull - dz)
            p1 = (x + dx, 0.855, side * z_hull + dz)
            off = side * 0.042
            q0 = (p0[0], 0.840, p0[2] + off)
            q1 = (p1[0], 0.840, p1[2] + off)
            b.rod(p0, q0, 0.011, BRASS, sides=6)
            b.rod(p1, q1, 0.011, BRASS, sides=6)
            b.rod(q0, q1, 0.013, BRASS, sides=6)

    # 4 unmistakably visible, slightly unscrewed raised brass/silver lid screws
    # (Camus: "the shiny screws, not yet driven home")
    # Placed squarely on the upper lid deck (2 shoulder corners + 2 foot corners)
    for x, z in ((-0.36, 0.255), (-0.36, -0.255), (0.66, 0.145), (0.66, -0.145)):
        # Dark recessed washer collar seated flush on lid top (y=1.205)
        b.turn([(0.042, 1.202), (0.040, 1.214), (0.026, 1.217)], IRON, (x, 0, z), sides=8)
        # Exposed threaded brass shank standing ~4.8 cm proud above lid (clearly unscrewed!)
        b.turn([
            (0.015, 1.213), (0.019, 1.221), (0.014, 1.228),
            (0.019, 1.236), (0.014, 1.243), (0.019, 1.251), (0.016, 1.258),
        ], BRASS, (x, 0, z), sides=6)
        # Prominent hexagonal brass flange + bright silver-white slotted screw head
        b.turn([
            (0.038, 1.256), (0.040, 1.267), (0.036, 1.286), (0.029, 1.294),
        ], [BRASS, BRASS, "Accent_BladeWhite", "Accent_BladeWhite", "Accent_BladeWhite"], (x, 0, z), sides=6)
        # Twin raised crown cheeks forming a deep, unmistakable slotted screw groove across the top
        for sz in (-0.014, 0.014):
            b.box(x - 0.024, x + 0.024, 1.289, 1.301, z + sz - 0.007, z + sz + 0.007, "Accent_BladeWhite")

    return b.export(out_dir)


def build_vigil_geodesic_lamp(out_dir):
    b = FacetedBuilder("Vigil_GeodesicLamp")
    # CRITICAL: Ceiling canopy anchored at exact y = 0.000; cord & 20-face icosahedron hang DOWNWARD to y = -1.160
    phi = (1 + math.sqrt(5)) / 2
    raw = [(0, a, c*phi) for a in (-1, 1) for c in (-1, 1)]
    raw += [(a, c*phi, 0) for a in (-1, 1) for c in (-1, 1)]
    raw += [(a*phi, 0, c) for a in (-1, 1) for c in (-1, 1)]
    edges = {
        (i, j) for i, j in itertools.combinations(range(12), 2)
        if math.isclose(math.dist(raw[i], raw[j]), 2)
    }
    # Centered on x=0, z=0, icosahedron spans y in [-1.125, -0.555]
    points = [(0.285*x/phi, -0.840 + 0.285*y/phi, 0.285*z/phi) for x, y, z in raw]
    faces = [face for face in itertools.combinations(range(12), 3)
             if all(edge in edges for edge in itertools.combinations(face, 2))]
    b.add_mesh(points, faces, [
        "Accent_SunShaftGold" if .35 < sum(raw[i][1] for i in face)/3 < .90 else "Accent_WindowGlow"
        for face in faces
    ])
    for a, c in sorted(edges):
        b.rod(points[a], points[c], .0075, BRASS, sides=4)
    # Ceiling canopy top flush at exact y = 0.000
    b.turn([(.115, 0.0), (.115, -.024), (.062, -.044), (.026, -.062)], BRASS, sides=10)
    # Brass pendant downrod hanging downward to icosahedron crown
    b.rod((0, -.058, 0), (0, -.565, 0), .015, BRASS, sides=8)
    b.turn([(.044, -.545), (.046, -.568), (.024, -.582)], BRASS, sides=8)
    # Bottom brass finial terminating at exact y = -1.160
    b.turn([(.038, -1.102), (.040, -1.126), (.014, -1.160)], BRASS, sides=8)
    return b.export(out_dir)


def build_vigil_louvered_shutter_door(out_dir):
    b = FacetedBuilder("Vigil_LouveredShutterDoor")
    b.box(-.81, .81, 2.654, 2.755, -.10, .121, WOOD, bevel=.013)
    for side in (-1, 1):
        x0, x1 = sorted((side*.81, side*.704))
        b.box(x0, x1, 0, 2.669, -.09, .119, WOOD, bevel=.010)
        a, c = sorted((side*.016, side*.710))
        b.box(a, c, .018, .15, -.079, .087, COBALT, bevel=.008)
        b.box(a, c, 2.542, 2.657, -.079, .087, COBALT, bevel=.008)
        b.box(a, c, 1.235, 1.329, -.079, .088, COBALT, bevel=.007)
        for x in (a+.038, c-.038):
            b.box(x-.036, x+.036, .108, 2.575, -.078, .081, COBALT, bevel=.006)
        for start, step, rows in ((.175,.086,12), (1.352,.088,13)):
            for i in range(rows):
                y = start + step*i
                blade = [(y-.016,.066), (y+.008,.081), (y+.063,-.053), (y+.040,-.063)]
                b.extrude_yz(blade, a+.057, c-.057, COBALT)
        x = side*.105
        b.box(x-.013,x+.013,1.242,1.316,.072,.110,BRASS)
        b.rod((x,1.269,.106),(x+side*.037,1.269,.134),.008,BRASS,sides=6)
    return b.export(out_dir)


def build_vigil_wooden_chair(out_dir):
    b = FacetedBuilder("Vigil_WoodenChair")
    b.box(-.23,.23,.414,.46,-.225,.225,AMBER,bevel=.009)
    for side in (-1, 1):
        b.loft([rectangular_ring(.050,.051,0,side*.187,.167,.006),
                rectangular_ring(.059,.059,.436,side*.177,.167,.008)], WOOD)
        b.loft([rectangular_ring(.060,.054,0,side*.193,-.244,.007),
                rectangular_ring(.064,.062,.44,side*.182,-.193,.008),
                rectangular_ring(.056,.051,.982,side*.198,-.2735,.007)], WOOD)
        b.box(side*.177-.026,side*.177+.026,.409,.436,-.191,.172,WOOD)
    b.box(-.188,.188,.174,.217,.151,.180,WOOD)
    b.box(-.208,.208,.798,.933,-.281,-.225,AMBER,bevel=.009)
    b.box(-.188,.188,.641,.698,-.261,-.216,WOOD,bevel=.007)
    return b.export(out_dir)


def build_vigil_side_table_coffee(out_dir):
    b = FacetedBuilder("Vigil_SideTableCoffee")
    b.turn([(.210,.568),(.238,.585),(.240,.611),(.229,.620)], AMBER, sides=12)
    b.turn([(.115,0),(.129,.025),(.097,.073),(.038,.236),(.047,.572)], WOOD, sides=8)
    add_cup(b, -.110, .618, .073, .044, "Accent_Canary")

    x, z = .070, -.064
    b.turn([(.062,.618),(.083,.637),(.086,.734),(.051,.809),
            (.043,.858),(.065,.871),(.055,.890),(.022,.897)], BRASS, (x,0,z), sides=10)
    b.turn([(.020,.886),(.022,.905),(.012,.916)], WOOD, (x,0,z), sides=8)
    b.extrude_xy([(-.005,.746),(-.039,.813),(-.095,.839),
                  (-.086,.861),(-.027,.846),(.035,.792)], z-.023,z+.023,BRASS)
    b.arch_band([(.137,.690),(.174,.728),(.177,.802),(.127,.822)],
                [(.135,.661),(.202,.710),(.207,.818),(.122,.852)],
                z-.013,z+.013,WOOD)
    return b.export(out_dir)


def build_vigil_vaulted_back_wall(out_dir):
    b = FacetedBuilder("Vigil_VaultedBackWall")
    b.box(-5,5,0,4.4,-.325,-.165,CORAL)
    for cx, half_width, spring, rise in ((-3.30,1.38,2.56,1.12),
                                         (0,1.53,2.72,1.34),
                                         (3.30,1.38,2.56,1.12)):
        inner = arch_profile(cx,0,spring-.04,half_width-.235,rise-.15)
        mouth = arch_profile(cx,0,spring,half_width,rise)
        edge = arch_profile(cx,0,spring,half_width+.105,rise+.095)
        b.extrude_xy(inner,-.20,-.145,SAFFRON)
        b.reveal(inner,mouth,-.145,.278,"Mat_WarmOchre")
        b.arch_band(mouth,edge,.258,.330,CORAL)
        b.arch_spandrel(edge,cx-1.65,cx+1.65,4.4,-.165,.276,CORAL)
    for x0, x1 in ((-5,-4.95),(4.95,5)):
        b.box(x0,x1,0,4.4,-.165,.277,CORAL)
    return b.export(out_dir)


def _add_angled_box_xz(b, p0, u, v, u0, u1, v0, v1, y0, y1, material):
    """Add a closed manifold vertical prism oriented along orthonormal XZ axes (u, v)."""
    ox, oz = p0
    ux, uz = u
    vx, vz = v
    pts = [
        (ox + u0 * ux + v0 * vx, oz + u0 * uz + v0 * vz),
        (ox + u1 * ux + v0 * vx, oz + u1 * uz + v0 * vz),
        (ox + u1 * ux + v1 * vx, oz + u1 * uz + v1 * vz),
        (ox + u0 * ux + v1 * vx, oz + u0 * uz + v1 * vz),
    ]
    b.extrude_xz(pts, y0, y1, material)


def _add_yz_arch_spandrel_and_trim(
    b, x0, x1, cz, spring, half_width, rise, top,
    wall_mat, trim_mat, trim_w=0.11, trim_proud=0.022, segments=12
):
    """Build a semicircular/segmental arch in the YZ plane facing -X with convex prisms only."""
    inner = [
        (spring + rise * math.sin(math.pi * i / segments),
         cz - half_width * math.cos(math.pi * i / segments))
        for i in range(segments + 1)
    ]
    outer = [
        (spring + (rise + trim_w) * math.sin(math.pi * i / segments),
         cz - (half_width + trim_w) * math.cos(math.pi * i / segments))
        for i in range(segments + 1)
    ]
    for i in range(segments):
        iy0, iz0 = inner[i]
        iy1, iz1 = inner[i + 1]
        oy0, oz0 = outer[i]
        oy1, oz1 = outer[i + 1]
        # Molded archivolt trim band proud slightly on -X courtyard face
        b.extrude_yz([(iy0, iz0), (iy1, iz1), (oy1, oz1), (oy0, oz0)],
                     x0 - trim_proud, x1 + 0.008, trim_mat)
        # Solid convex spandrel strip above extrados up to lintel top
        if oy0 < top - 1e-4 or oy1 < top - 1e-4:
            b.extrude_yz([(oy0, oz0), (oy1, oz1), (top, oz1), (top, oz0)],
                         x0, x1, wall_mat)


def _add_hall_wainscot_x(b, x0, x1, z_face, normal_sign, y_floor=0.0, top_y=1.16):
    """Horizontal interior wall wainscot (skirting + coral dado + mahogany chair rail) along X."""
    if x1 - x0 < 0.05:
        return
    z_a = z_face
    z_skirt = z_face + normal_sign * 0.032
    z_dado = z_face + normal_sign * 0.022
    z_rail = z_face + normal_sign * 0.044
    z0, z1 = sorted((z_a, z_skirt))
    b.box(x0, x1, y_floor, y_floor + 0.14, z0, z1, WOOD)
    z0, z1 = sorted((z_a, z_dado))
    b.box(x0, x1, y_floor + 0.14, top_y - 0.055, z0, z1, CORAL)
    z0, z1 = sorted((z_a, z_rail))
    b.box(x0, x1, top_y - 0.055, top_y, z0, z1, WOOD, bevel=0.008)


def _add_hall_wainscot_z(b, z0, z1, x_face, normal_sign, y_floor=0.0, top_y=1.16):
    """Horizontal interior wall wainscot (skirting + coral dado + mahogany chair rail) along Z."""
    if z1 - z0 < 0.05:
        return
    x_a = x_face
    x_skirt = x_face + normal_sign * 0.032
    x_dado = x_face + normal_sign * 0.022
    x_rail = x_face + normal_sign * 0.044
    xa, xb = sorted((x_a, x_skirt))
    b.box(xa, xb, y_floor, y_floor + 0.14, z0, z1, WOOD)
    xa, xb = sorted((x_a, x_dado))
    b.box(xa, xb, y_floor + 0.14, top_y - 0.055, z0, z1, CORAL)
    xa, xb = sorted((x_a, x_rail))
    b.box(xa, xb, top_y - 0.055, top_y, z0, z1, WOOD, bevel=0.008)


def build_vigil_skylight_mortuary_shell(out_dir):
    """Zone 1D + 1E: Flat-beamed Skylight Mortuary Hall + Enclosed Pure-Indoor Director Corridor.

    Target W x D x H: 11.60m x 18.80m x 4.85m
    Bounds: X in [-5.80, +5.80], Z in [-6.75, +12.05], Y in [-0.24, +4.61] (floor top Y=0.000).
    ZERO cross-vaults!
    """
    b = FacetedBuilder("Vigil_SkylightMortuaryShell")

    x_out_w, x_in_w = -5.80, -5.55
    x_in_e, x_out_e = 5.55, 5.80
    z_out_s, z_in_s = -6.75, -6.45
    z_part_s, z_part_n = 6.45, 6.75
    z_in_n, z_out_n = 11.75, 12.05

    y_base = -0.240
    y_ceil_hall = 4.360
    y_roof_hall = 4.540
    y_top = 4.610
    y_ceil_corr = 3.560
    y_roof_corr = 3.820
    y_para_corr = 4.100

    # --- 1. Foundation Plinth, Subfloor & Corridor Floor ---
    # Mortuary Hall subfloor top slightly recessed to -0.015 so Unity Mat_VigilMosaicFloor at Y=0.000 never z-fights.
    b.box(x_out_w, x_out_e, y_base, -0.015, z_out_s, z_part_s, STONE)
    # Pure-Indoor Director Corridor solid cream-stone floor flush at exact Y = 0.000
    b.box(x_out_w, x_out_e, y_base, 0.000, z_part_s, z_out_n, STONE)
    # Exterior cream-stone plinth skirting along outer walls (flush with outer envelope)
    b.box(x_out_w, x_out_e, y_base, 0.000, z_out_s, z_in_s, STONE)
    b.box(x_in_e, x_out_e, y_base, 0.000, z_in_s, z_part_s, STONE)
    b.box(x_out_w, x_in_w, y_base, 0.000, z_in_s, z_part_s, STONE)

    # --- 2. South Exterior Wall (Mortuary Hall Back) ---
    b.box(x_out_w, x_out_e, 0.000, y_roof_hall, z_out_s, z_in_s, PLASTER)
    _add_hall_wainscot_x(b, x_in_w, x_in_e, z_in_s, +1, 0.0, 1.16)
    # Subtle interior wall pilasters along South wall
    for px in (-2.80, 0.0, 2.80):
        b.box(px - 0.14, px + 0.14, 1.16, y_ceil_hall, z_in_s, z_in_s + 0.055, PLASTER)

    # --- 3. West Wall (Mortuary Hall) with TWO Clear French-Doorway Openings at Z=-2.60 & Z=+2.60 ---
    # Each opening: W=1.82m ([-3.51, -1.69] and [+1.69, +3.51]), H=2.94m (Y in [0.00, 2.94])
    door_h = 2.940
    west_solid_spans = [
        (z_in_s, -3.51),
        (-1.69, 1.69),
        (3.51, z_part_s),
    ]
    for za, zb in west_solid_spans:
        b.box(x_out_w, x_in_w, 0.000, y_roof_hall, za, zb, PLASTER)
        _add_hall_wainscot_z(b, za, zb, x_in_w, +1, 0.0, 1.16)
    for dz in (-2.60, 2.60):
        za, zb = dz - 0.91, dz + 0.91
        # Wall lintel above doorway opening
        b.box(x_out_w, x_in_w, door_h, y_roof_hall, za, zb, PLASTER)
        # Cream-stone threshold slab flush at Y=0.000
        b.box(x_out_w, x_in_w + 0.04, y_base, 0.000, za - 0.04, zb + 0.04, STONE)
        # Cream-stone exterior lintel molding trim (staying strictly >= x_out_w)
        b.box(x_out_w, x_out_w + 0.05, door_h, door_h + 0.14, za - 0.12, zb + 0.12, STONE)

    # --- 4. East Wall (Mortuary Hall) with TWO High Window Cutouts at Z=-2.40 & Z=+2.40 ---
    # Each high window: W=1.40m ([-3.10, -1.70] and [+1.70, +3.10]), Y in [1.45, 3.25]
    win_y0, win_y1 = 1.450, 3.250
    east_solid_spans = [
        (z_in_s, -3.10),
        (-1.70, 1.70),
        (3.10, z_part_s),
    ]
    for za, zb in east_solid_spans:
        b.box(x_in_e, x_out_e, 0.000, y_roof_hall, za, zb, PLASTER)
    for wz in (-2.40, 2.40):
        za, zb = wz - 0.70, wz + 0.70
        # Wall below sill and above window head
        b.box(x_in_e, x_out_e, 0.000, win_y0, za, zb, PLASTER)
        b.box(x_in_e, x_out_e, win_y1, y_roof_hall, za, zb, PLASTER)
        # Cream-stone sloped/beveled window sill ledge (interior + exterior)
        b.box(x_in_e - 0.05, x_out_e, win_y0 - 0.07, win_y0 + 0.01, za - 0.08, zb + 0.08, STONE, bevel=0.008)
        # Crisp mahogany inner window casing frame leaving cutout completely open for sunlight & shutters
        b.box(x_in_e - 0.02, x_in_e + 0.09, win_y0 + 0.01, win_y1, za, za + 0.055, WOOD)
        b.box(x_in_e - 0.02, x_in_e + 0.09, win_y0 + 0.01, win_y1, zb - 0.055, zb, WOOD)
        b.box(x_in_e - 0.02, x_in_e + 0.09, win_y1 - 0.06, win_y1, za, zb, WOOD)
    # Continuous East interior wainscot runs cleanly below both high windows
    _add_hall_wainscot_z(b, z_in_s, z_part_s, x_in_e, -1, 0.0, 1.16)

    # --- 5. North Partition Wall (Hall <-> Pure Indoor Director Corridor) ---
    # Clear mahogany double-doorway centered at X=0.00: X in [-1.05, +1.05], door H=2.45, transom [2.45, 3.00]
    nd_w = 1.05
    nd_h = 2.45
    nd_transom_top = 3.00
    # Solid partition left & right piers
    b.box(x_out_w, -nd_w, 0.000, y_roof_hall, z_part_s, z_part_n, PLASTER)
    b.box(nd_w, x_out_e, 0.000, y_roof_hall, z_part_s, z_part_n, PLASTER)
    # Partition header above transom
    b.box(-nd_w, nd_w, nd_transom_top, y_roof_hall, z_part_s, z_part_n, PLASTER)
    # Hall-side coral wainscot flanking North doorway
    _add_hall_wainscot_x(b, x_in_w, -nd_w - 0.12, z_part_s, -1, 0.0, 1.16)
    _add_hall_wainscot_x(b, nd_w + 0.12, x_in_e, z_part_s, -1, 0.0, 1.16)
    # Mahogany doorway jambs, architrave moldings & transom bar
    for sx in (-1, 1):
        jx0, jx1 = sorted((sx * nd_w, sx * (nd_w - 0.07)))
        b.box(jx0, jx1, 0.000, nd_transom_top, z_part_s - 0.03, z_part_n + 0.03, WOOD)
        ax0, ax1 = sorted((sx * nd_w, sx * (nd_w + 0.12)))
        b.box(ax0, ax1, 0.000, nd_transom_top + 0.12, z_part_s - 0.045, z_part_s + 0.01, WOOD, bevel=0.008)
        b.box(ax0, ax1, 0.000, nd_transom_top + 0.12, z_part_n - 0.01, z_part_n + 0.045, WOOD, bevel=0.008)
    # Head architrave & transom crossbeam
    b.box(-nd_w - 0.12, nd_w + 0.12, nd_transom_top, nd_transom_top + 0.12, z_part_s - 0.045, z_part_s + 0.01, WOOD, bevel=0.008)
    b.box(-nd_w - 0.12, nd_w + 0.12, nd_transom_top, nd_transom_top + 0.12, z_part_n - 0.01, z_part_n + 0.045, WOOD, bevel=0.008)
    b.box(-nd_w, nd_w, nd_h, nd_h + 0.08, z_part_s - 0.02, z_part_n + 0.02, WOOD)
    # Glazed mahogany transom above doorway (3 mullions + frosted panes)
    b.box(-nd_w + 0.07, nd_w - 0.07, nd_h + 0.08, nd_transom_top - 0.04, z_part_s + 0.12, z_part_s + 0.16, GLOW)
    for mx in (-0.34, 0.34):
        b.box(mx - 0.025, mx + 0.025, nd_h + 0.07, nd_transom_top, z_part_s + 0.09, z_part_s + 0.19, WOOD)

    # Twin paneled mahogany door leaves swung open 68 deg into the corridor (wide ~1.78m clear walkthrough!)
    leaf_len = 0.94
    leaf_th = 0.055
    open_ang = math.radians(68.0)
    for side in (-1, 1):
        hx = side * (nd_w - 0.07)
        hz = z_part_n - 0.02
        # Direction into corridor (+Z) angled slightly inward from jamb
        ux = -side * math.cos(open_ang)
        uz = math.sin(open_ang)
        vx = -uz * side
        vz = ux * side
        u = (ux, uz)
        v = (vx, vz)
        # Main leaf core
        _add_angled_box_xz(b, (hx, hz), u, v, 0.0, leaf_len, -leaf_th / 2, leaf_th / 2, 0.015, nd_h - 0.015, WOOD)
        # Raised stiles & rails on both faces for crisp flat-faceted paneling
        for rail_y0, rail_y1 in ((0.015, 0.24), (0.98, 1.14), (2.22, nd_h - 0.015)):
            _add_angled_box_xz(b, (hx, hz), u, v, 0.0, leaf_len, -leaf_th / 2 - 0.014, leaf_th / 2 + 0.014, rail_y0, rail_y1, WOOD)
        for su0, su1 in ((0.0, 0.11), (leaf_len - 0.11, leaf_len)):
            _add_angled_box_xz(b, (hx, hz), u, v, su0, su1, -leaf_th / 2 - 0.014, leaf_th / 2 + 0.014, 0.015, nd_h - 0.015, WOOD)

    # --- 6. Pure-Indoor Whitewashed Director Corridor (Zone 1E, Z in [+6.75, +12.05]) ---
    # Completely enclosed West, East, and North walls (no exterior leaks!)
    b.box(x_out_w, x_in_w, 0.000, y_roof_corr, z_part_n, z_out_n, PLASTER)
    b.box(x_in_e, x_out_e, 0.000, y_roof_corr, z_part_n, z_out_n, PLASTER)
    b.box(x_out_w, x_out_e, 0.000, y_roof_corr, z_in_n, z_out_n, PLASTER)
    # Corridor flat whitewashed ceiling & roof slab (soffit at Y=3.560 -> world Y=3.800)
    b.box(x_out_w, x_out_e, y_ceil_corr, y_roof_corr, z_part_n, z_out_n, PLASTER)
    # Corridor exterior parapet + cream-stone coping
    b.box(x_out_w, x_out_w + 0.24, y_roof_corr, y_para_corr - 0.06, z_part_n, z_out_n, PLASTER)
    b.box(x_out_e - 0.24, x_out_e, y_roof_corr, y_para_corr - 0.06, z_part_n, z_out_n, PLASTER)
    b.box(x_out_w, x_out_e, y_roof_corr, y_para_corr - 0.06, z_in_n, z_out_n, PLASTER)
    b.box(x_out_w, x_out_w + 0.28, y_para_corr - 0.06, y_para_corr, z_part_n, z_out_n, STONE)
    b.box(x_out_e - 0.28, x_out_e, y_para_corr - 0.06, y_para_corr, z_part_n, z_out_n, STONE)
    b.box(x_out_w, x_out_e, y_para_corr - 0.06, y_para_corr, z_in_n - 0.04, z_out_n, STONE)

    # Corridor interior pilasters, ceiling ribs & low wainscot
    for px in (-3.20, -1.60, 1.60, 3.20):
        b.box(px - 0.14, px + 0.14, y_ceil_corr - 0.16, y_ceil_corr, z_part_n, z_in_n, PLASTER)
    for pz in (8.35, 10.10):
        b.box(x_in_w, x_in_w + 0.09, 0.000, y_ceil_corr, pz - 0.14, pz + 0.14, PLASTER)
        b.box(x_in_e - 0.09, x_in_e, 0.000, y_ceil_corr, pz - 0.14, pz + 0.14, PLASTER)
    _add_hall_wainscot_z(b, z_part_n, z_in_n, x_in_w, +1, 0.0, 0.98)
    _add_hall_wainscot_z(b, z_part_n, z_in_n, x_in_e, -1, 0.0, 0.98)
    _add_hall_wainscot_x(b, x_in_w, -1.06, z_in_n, -1, 0.0, 0.98)
    _add_hall_wainscot_x(b, 1.06, x_in_e, z_in_n, -1, 0.0, 0.98)
    _add_hall_wainscot_x(b, x_in_w, -nd_w - 0.12, z_part_n, +1, 0.0, 0.98)
    _add_hall_wainscot_x(b, nd_w + 0.12, x_in_e, z_part_n, +1, 0.0, 0.98)

    # Closed Director's Office Mahogany Double Doors on far North wall (Z = +11.65..+11.75, X = 0.00)
    dd_w = 0.95
    dd_h = 2.48
    # Outer mahogany frame & lintel
    b.box(-dd_w - 0.11, -dd_w, 0.000, dd_h + 0.11, z_in_n - 0.10, z_in_n, WOOD, bevel=0.008)
    b.box(dd_w, dd_w + 0.11, 0.000, dd_h + 0.11, z_in_n - 0.10, z_in_n, WOOD, bevel=0.008)
    b.box(-dd_w - 0.11, dd_w + 0.11, dd_h, dd_h + 0.13, z_in_n - 0.11, z_in_n, WOOD, bevel=0.008)
    # Stone door threshold step
    b.box(-dd_w - 0.14, dd_w + 0.14, 0.000, 0.035, z_in_n - 0.16, z_in_n, STONE)
    # Twin closed paneled mahogany door leaves + meeting astragal + handles
    for side in (-1, 1):
        lx0, lx1 = sorted((side * 0.012, side * dd_w))
        # Recessed door leaf core
        b.box(lx0, lx1, 0.035, dd_h, z_in_n - 0.068, z_in_n - 0.01, WOOD)
        # Raised stiles & rails on corridor-facing (-Z) face for crisp flat-faceted paneling
        b.box(lx0, lx0 + 0.11, 0.035, dd_h, z_in_n - 0.092, z_in_n - 0.060, WOOD)
        b.box(lx1 - 0.11, lx1, 0.035, dd_h, z_in_n - 0.092, z_in_n - 0.060, WOOD)
        for ry0, ry1 in ((0.035, 0.22), (0.94, 1.12), (2.26, dd_h)):
            b.box(lx0, lx1, ry0, ry1, z_in_n - 0.092, z_in_n - 0.060, WOOD)
        # Raised inner beveled panel bosses
        b.box(lx0 + 0.145, lx1 - 0.145, 0.255, 0.905, z_in_n - 0.084, z_in_n - 0.064, WOOD, bevel=0.008)
        b.box(lx0 + 0.145, lx1 - 0.145, 1.155, 2.225, z_in_n - 0.084, z_in_n - 0.064, WOOD, bevel=0.008)
        # Vertical handle pull bar (stone accent)
        hx = side * 0.095
        b.box(hx - 0.016, hx + 0.016, 1.00, 1.18, z_in_n - 0.130, z_in_n - 0.088, STONE)
    # Center astragal seam molding
    b.box(-0.022, 0.022, 0.035, dd_h, z_in_n - 0.095, z_in_n - 0.065, WOOD)

    # --- 7. Mortuary Hall Flat Ceiling, Exposed Mahogany Cross-Beams & Recessed Skylight Verriere ---
    # ZERO cross-vaults! Flat whitewashed ceiling at Y = 4.360 with central skylight cutout X[-2.10, +2.10], Z[-1.70, +1.70]
    sky_x = 2.10
    sky_z = 1.70
    b.box(x_out_w, x_out_e, y_ceil_hall, y_roof_hall, z_out_s, -sky_z, PLASTER)
    b.box(x_out_w, x_out_e, y_ceil_hall, y_roof_hall, sky_z, z_part_n, PLASTER)
    b.box(x_out_w, -sky_x, y_ceil_hall, y_roof_hall, -sky_z, sky_z, PLASTER)
    b.box(sky_x, x_out_e, y_ceil_hall, y_roof_hall, -sky_z, sky_z, PLASTER)

    # Exposed mahogany perimeter wall cornice plates
    b.box(x_in_w, x_in_e, y_ceil_hall - 0.14, y_ceil_hall, z_in_s, z_in_s + 0.14, WOOD)
    b.box(x_in_w, x_in_e, y_ceil_hall - 0.14, y_ceil_hall, z_part_s - 0.14, z_part_s, WOOD)
    b.box(x_in_w, x_in_w + 0.14, y_ceil_hall - 0.14, y_ceil_hall, z_in_s, z_part_s, WOOD)
    b.box(x_in_e - 0.14, x_in_e, y_ceil_hall - 0.14, y_ceil_hall, z_in_s, z_part_s, WOOD)

    # Exposed mahogany cross-beams per Manifest 1.2 (Z = -4.6, -2.75, -0.9, +0.95, +2.8, +4.65) + skylight headers
    beam_y0 = y_ceil_hall - 0.24
    for bz in (-4.60, -2.75, -sky_z, sky_z, 2.80, 4.65):
        b.box(x_in_w, x_in_e, beam_y0, y_ceil_hall, bz - 0.11, bz + 0.11, WOOD, bevel=0.012)
    # Split transverse beams at Z = -0.90 and +0.95 flanking the recessed skylight
    for bz in (-0.90, 0.95):
        b.box(x_in_w, -sky_x, beam_y0, y_ceil_hall, bz - 0.10, bz + 0.10, WOOD, bevel=0.010)
        b.box(sky_x, x_in_e, beam_y0, y_ceil_hall, bz - 0.10, bz + 0.10, WOOD, bevel=0.010)
    # Longitudinal mahogany skylight trimmer beams running full Hall length at X = +-2.10
    for bx in (-sky_x, sky_x):
        b.box(bx - 0.11, bx + 0.11, beam_y0, y_ceil_hall, z_in_s, z_part_s, WOOD, bevel=0.012)
    # Secondary ceiling timber joists framing the whitewashed coffers (visible in top-right elevation)
    for jx in (-3.85, 3.85):
        b.box(jx - 0.055, jx + 0.055, y_ceil_hall - 0.10, y_ceil_hall, z_in_s, z_part_s, WOOD)
    for jx in (-0.70, 0.70):
        b.box(jx - 0.055, jx + 0.055, y_ceil_hall - 0.10, y_ceil_hall, z_in_s, -sky_z, WOOD)
        b.box(jx - 0.055, jx + 0.055, y_ceil_hall - 0.10, y_ceil_hall, sky_z, z_part_s, WOOD)

    # Recessed Central Frosted-Glass Skylight Verriere (4.20m x 3.40m centered at X=0, Z=0)
    # Splayed/stepped whitewashed plaster lightwell shaft + exterior stone skylight curb up to Y = +4.610
    curb_w = 0.16
    b.box(-sky_x - curb_w, sky_x + curb_w, y_ceil_hall, y_top, -sky_z - curb_w, -sky_z, PLASTER)
    b.box(-sky_x - curb_w, sky_x + curb_w, y_ceil_hall, y_top, sky_z, sky_z + curb_w, PLASTER)
    b.box(-sky_x - curb_w, -sky_x, y_ceil_hall, y_top, -sky_z, sky_z, PLASTER)
    b.box(sky_x, sky_x + curb_w, y_ceil_hall, y_top, -sky_z, sky_z, PLASTER)
    # Stone cap on skylight curb
    b.box(-sky_x - curb_w - 0.03, sky_x + curb_w + 0.03, y_top - 0.045, y_top, -sky_z - curb_w - 0.03, -sky_z + 0.02, STONE)
    b.box(-sky_x - curb_w - 0.03, sky_x + curb_w + 0.03, y_top - 0.045, y_top, sky_z - 0.02, sky_z + curb_w + 0.03, STONE)
    b.box(-sky_x - curb_w - 0.03, -sky_x + 0.02, y_top - 0.045, y_top, -sky_z, sky_z, STONE)
    b.box(sky_x - 0.02, sky_x + curb_w + 0.03, y_top - 0.045, y_top, -sky_z, sky_z, STONE)

    # Frosted glass glazing slab (Accent_WindowGlow) recessed inside lightwell
    b.box(-sky_x + 0.02, sky_x - 0.02, y_roof_hall - 0.02, y_roof_hall + 0.02, -sky_z + 0.02, sky_z - 0.02, GLOW)
    # Mahogany verriere skylight mullion bars dividing glass into 3 x 2 panes + center pendant mounting boss
    for mx in (-0.70, 0.70):
        b.box(mx - 0.04, mx + 0.04, y_roof_hall - 0.07, y_roof_hall + 0.03, -sky_z, sky_z, WOOD)
    b.box(-sky_x, sky_x, y_roof_hall - 0.07, y_roof_hall + 0.03, -0.045, 0.045, WOOD)
    # Central mahogany pendant mounting boss descending to exact ceiling soffit Y = 4.360
    b.box(-0.14, 0.14, y_ceil_hall, y_roof_hall - 0.02, -0.14, 0.14, WOOD, bevel=0.015)

    # Exterior Hall Roof Parapet & Stone Coping reaching exact Y = +4.610
    b.box(x_out_w, x_out_e, y_roof_hall, y_top, z_out_s, z_in_s, STONE)
    b.box(x_out_w, x_out_e, y_roof_hall, y_top, z_part_s, z_part_n, STONE)
    b.box(x_out_w, x_in_w, y_roof_hall, y_top, z_in_s, z_part_s, STONE)
    b.box(x_in_e, x_out_e, y_roof_hall, y_top, z_in_s, z_part_s, STONE)

    return b.export(out_dir)


def build_vigil_arched_veranda_bay(out_dir):
    """Zone 1B + 1C: Shaded 3-Arch Mediterranean Stone Veranda & West Entry Steps.

    Target W x D x H: 4.40m x 19.00m x 4.35m
    Bounds: X in [-2.20, +2.20], Z in [-9.50, +9.50], Y in [-0.24, +4.11] (deck top Y=0.000).
    3 semicircular arches face -X toward courtyard.
    """
    b = FacetedBuilder("Vigil_ArchedVerandaBay")

    x_step_w = -2.20
    x_arch_w = -1.70
    x_arch_e = -1.24
    x_deck_e = 2.20
    z_s, z_n = -9.50, 9.50
    y_base = -0.240
    y_soffit = 3.860
    y_cornice = 3.740
    y_top = 4.110

    # --- 1. Foundation Apron, Ochre Mortar Sub-Deck & Cream-Stone Flagstone Pavers ---
    b.box(x_arch_w, x_deck_e, y_base, -0.012, z_s, z_n, OCHRE)
    # Stone perimeter foundation edge along -X
    b.box(x_arch_w - 0.02, x_arch_w + 0.08, y_base, 0.000, z_s, z_n, STONE)
    # Running-bond cream-stone flagstone pavers topping out flush at exact Y = 0.000
    rows_z = 15
    cols_x = 3
    dz = (z_n - z_s - 0.12) / rows_z
    dx = (x_deck_e - (x_arch_w + 0.08) - 0.04) / cols_x
    gap = 0.026
    for rz in range(rows_z):
        za = z_s + 0.06 + rz * dz + gap / 2
        zb = z_s + 0.06 + (rz + 1) * dz - gap / 2
        stagger = 0.18 if (rz % 2 == 1) else 0.0
        for cx in range(cols_x):
            xa = max(x_arch_w + 0.08 + gap / 2, x_arch_w + 0.08 + cx * dx + stagger * 0.25 + gap / 2)
            xb = min(x_deck_e - gap / 2, x_arch_w + 0.08 + (cx + 1) * dx + stagger * 0.25 - gap / 2)
            if xb - xa > 0.12:
                b.box(xa, xb, -0.014, 0.000, za, zb, STONE)

    # --- 2. West Entry Stone Steps (2 risers descending Y=0.000 -> -0.240, X in [-2.20, -1.70]) ---
    b.box(x_step_w, x_arch_w, y_base, -0.120, -3.20, 3.20, STONE, bevel=0.010)
    b.box(-1.95, x_arch_w, -0.120, 0.000, -3.06, 3.06, STONE, bevel=0.010)

    # --- 3. 3 Semicircular Mediterranean Colonial Arches along -X (Z = -4.20, 0.00, +4.20) ---
    pier_zs = (-6.30, -2.10, 2.10, 6.30)
    pier_hw = 0.23
    spring_y = 1.840
    # 4 square piers with stone plinth bases, plaster shafts & stepped stone impost capitals
    for pz in pier_zs:
        # Molded stone plinth base
        b.box(x_arch_w - 0.04, x_arch_e + 0.04, 0.000, 0.26, pz - pier_hw - 0.04, pz + pier_hw + 0.04, STONE, bevel=0.012)
        # Whitewashed plaster pier shaft
        b.box(x_arch_w, x_arch_e, 0.26, spring_y - 0.16, pz - pier_hw, pz + pier_hw, PLASTER)
        # Stepped stone impost capital
        b.box(x_arch_w - 0.04, x_arch_e + 0.04, spring_y - 0.16, spring_y - 0.06, pz - pier_hw - 0.04, pz + pier_hw + 0.04, STONE, bevel=0.010)
        b.box(x_arch_w - 0.06, x_arch_e + 0.06, spring_y - 0.06, spring_y, pz - pier_hw - 0.06, pz + pier_hw + 0.06, STONE, bevel=0.010)
        # Upper spandrel pier backing above capital
        b.box(x_arch_w, x_arch_e, spring_y, y_cornice, pz - pier_hw, pz + pier_hw, PLASTER)

    # 3 semicircular arches spanning between the piers (clear span 3.74m, rise 1.56m -> crown Y=3.40m)
    for cz in (-4.20, 0.00, 4.20):
        _add_yz_arch_spandrel_and_trim(
            b, x_arch_w, x_arch_e, cz, spring_y, 1.87, 1.56, y_cornice,
            PLASTER, STONE, trim_w=0.11, trim_proud=0.022, segments=12
        )

    # --- 4. Flanking North & South Arcade Wing Bays (Z in [-9.50, -6.53] & [+6.53, +9.50]) ---
    for za, zb in ((z_s, -6.53), (6.53, z_n)):
        # Solid whitewashed arcade wing wall with stone plinth & shallow recessed colonial blind niche
        b.box(x_arch_w, x_arch_e, 0.26, y_cornice, za, zb, PLASTER)
        b.box(x_arch_w - 0.03, x_arch_e + 0.03, 0.000, 0.26, za, zb, STONE)
        # Corner pilaster trim
        cz_mid = (za + zb) / 2.0
        b.box(x_arch_w - 0.03, x_arch_w + 0.04, 0.26, y_cornice, cz_mid - 1.10, cz_mid - 0.90, PLASTER)
        b.box(x_arch_w - 0.03, x_arch_w + 0.04, 0.26, y_cornice, cz_mid + 0.90, cz_mid + 1.10, PLASTER)
        b.box(x_arch_w - 0.04, x_arch_w + 0.04, 1.05, 1.15, cz_mid - 0.96, cz_mid + 0.96, STONE)

    # --- 5. North & South End Return Walls ---
    # South end wall: solid enclosed colonial wing return
    b.box(x_arch_w, x_deck_e, 0.000, y_top, z_s, z_s + 0.26, PLASTER)
    b.box(x_arch_w, x_deck_e, 0.000, 0.26, z_s + 0.26, z_s + 0.30, STONE)
    # North end wall: arched colonial portal matching mv_act1_marengo.jpg top-left plan
    n_z0, n_z1 = z_n - 0.26, z_n
    portal_cx, portal_hw, portal_sp, portal_rise = 0.25, 1.05, 2.05, 1.05
    inner_p = arch_profile(portal_cx, 0.0, portal_sp, portal_hw, portal_rise, segments=10)
    outer_p = arch_profile(portal_cx, 0.0, portal_sp, portal_hw + 0.11, portal_rise + 0.11, segments=10)
    b.arch_band(inner_p, outer_p, n_z0 - 0.015, n_z1 + 0.000, STONE)
    b.arch_spandrel(outer_p, x_arch_w, x_deck_e, y_top, n_z0, n_z1, PLASTER)

    # --- 6. Veranda Roof Slab, Horizontal Cream-Stone Cornice & Whitewashed Parapet ---
    # Flat ceiling slab (soffit at Y=3.860 -> world Y=4.100)
    b.box(x_arch_w, x_deck_e, y_soffit, 4.000, z_s, z_n, PLASTER)
    # Crisp projecting horizontal cream-stone cornice along -X facade
    b.box(x_arch_w - 0.12, x_arch_e, y_cornice, 3.820, z_s, z_n, STONE, bevel=0.010)
    b.box(x_arch_w - 0.18, x_arch_e, 3.820, 3.905, z_s, z_n, STONE, bevel=0.012)
    # Whitewashed parapet wall & cream-stone coping reaching exact Y = +4.110
    b.box(x_arch_w - 0.02, x_arch_e - 0.12, 3.905, 4.055, z_s, z_n, PLASTER)
    b.box(x_arch_w - 0.07, x_arch_e - 0.07, 4.055, y_top, z_s, z_n, STONE, bevel=0.008)
    # End parapet coping caps along South & North
    b.box(x_arch_w - 0.07, x_deck_e, 4.055, y_top, z_s, z_s + 0.30, STONE)
    b.box(x_arch_w - 0.07, x_deck_e, 4.055, y_top, z_n - 0.30, z_n, STONE)

    # --- 7. Exposed Dark Timber Veranda Rafters & Wall Plates (Mat_MahoganyWood) ---
    b.box(x_arch_e, x_arch_e + 0.16, 3.62, y_soffit, z_s + 0.26, z_n - 0.26, WOOD, bevel=0.010)
    b.box(x_deck_e - 0.16, x_deck_e, 3.62, y_soffit, z_s + 0.26, z_n - 0.26, WOOD, bevel=0.010)
    for i in range(15):
        rz = -8.40 + i * 1.20
        b.box(x_arch_e, x_deck_e - 0.02, 3.68, y_soffit, rz - 0.06, rz + 0.06, WOOD, bevel=0.008)
    for px in (-0.25, 0.95):
        b.box(px - 0.045, px + 0.045, 3.77, y_soffit, z_s + 0.26, z_n - 0.26, WOOD)

    return b.export(out_dir)


def build_vigil_marengo_courtyard_wall(out_dir):
    """Zone 1A: Sunlit Marengo Asylum Courtyard Perimeter Walls, West Wrought-Iron Gate,
    Brass Plaque, 2 Limestone Benches, and Opposite Whitewashed Asylum Wing Facade.

    Target W x D x H: 14.20m x 19.40m x 3.80m
    Bounds: X in [-7.10, +7.10], Z in [-9.70, +9.70], Y in [0.00, +3.80].
    East side (+X) stays 100% open toward Veranda!
    """
    b = FacetedBuilder("Vigil_MarengoCourtyardWall")

    x_w, x_e = -7.10, 7.10
    z_s, z_n = -9.70, 9.70
    wall_t = 0.40
    wall_h = 3.56
    cope_top = 3.74
    y_top = 3.800

    # --- 1. West Perimeter Wall (X in [-7.10, -6.70]) with Central Entry Gate Bay (Z in [-2.05, +2.05]) ---
    for za, zb in ((z_s, -2.05), (2.05, z_n)):
        b.box(x_w, x_w + wall_t, 0.34, wall_h, za, zb, PLASTER)
        b.box(x_w, x_w + wall_t + 0.03, 0.000, 0.34, za, zb, STONE)
        # Crisp beveled terracotta coping profile extruded along Z
        b.loft([
            [(x_w, wall_h, za), (x_w + wall_t + 0.04, wall_h, za),
             (x_w + wall_t + 0.02, wall_h + 0.06, za), (x_w + wall_t * 0.50, cope_top, za),
             (x_w + 0.02, wall_h + 0.06, za)],
            [(x_w, wall_h, zb), (x_w + wall_t + 0.04, wall_h, zb),
             (x_w + wall_t + 0.02, wall_h + 0.06, zb), (x_w + wall_t * 0.50, cope_top, zb),
             (x_w + 0.02, wall_h + 0.06, zb)],
        ], TERRACOTTA)
        # Courtyard-facing stone curb
        b.box(x_w + wall_t, x_w + wall_t + 0.14, 0.000, 0.07, za, zb, STONE)

    # Interior structural pilasters along West wall
    for pz in (-5.80, 5.80):
        b.box(x_w + wall_t, x_w + wall_t + 0.14, 0.000, wall_h, pz - 0.24, pz + 0.24, PLASTER)
        b.box(x_w + wall_t, x_w + wall_t + 0.17, 0.000, 0.36, pz - 0.27, pz + 0.27, STONE)

    # Twin Stepped Cream-Stone Gate Piers flanking West Gate (rising to exact Y = +3.800)
    for side in (-1, 1):
        za, zb = sorted((side * 1.55, side * 2.05))
        cz = (za + zb) / 2.0
        b.box(x_w, x_w + 0.54, 0.000, 0.42, za - 0.03, zb + 0.03, STONE, bevel=0.012)
        b.box(x_w + 0.02, x_w + 0.50, 0.42, 3.52, za, zb, PLASTER)
        # Cream-stone pier neck molding & pyramidal cap reaching exact Y = 3.800
        b.box(x_w, x_w + 0.54, 3.52, 3.64, za - 0.04, zb + 0.04, STONE, bevel=0.010)
        b.loft([
            rectangular_ring(0.50, 0.54, 3.64, x_w + 0.27, cz),
            rectangular_ring(0.14, 0.16, y_top, x_w + 0.27, cz),
        ], STONE)

    # West Wrought-Iron Double Entry Gate (Z in [-1.55, +1.55], Y in [0.04, 3.16])
    gx0, gx1 = x_w + 0.18, x_w + 0.28
    # Threshold sill under gate
    b.box(x_w, x_w + 0.54, 0.000, 0.045, -1.55, 1.55, STONE)
    for side in (-1, 1):
        za, zb = sorted((side * 0.025, side * 1.52))
        # Outer & meeting iron stiles
        b.box(gx0, gx1, 0.045, 3.06, za, za + 0.055, IRON)
        b.box(gx0, gx1, 0.045, 3.06, zb - 0.055, zb, IRON)
        # Horizontal rails (bottom, kick-top, lock rail, frieze rail, top rail)
        for ry0, ry1 in ((0.045, 0.11), (0.64, 0.70), (1.38, 1.44), (2.70, 2.76), (3.00, 3.06)):
            b.box(gx0, gx1, ry0, ry1, za, zb, IRON)
        # Lower solid iron kick panel
        b.box(gx0 + 0.025, gx1 - 0.025, 0.11, 0.64, za + 0.05, zb - 0.05, IRON)
        # 7 vertical iron pickets per leaf with pointed spearhead finials
        for k in range(7):
            pz = za + 0.18 + k * 0.185
            if pz > zb - 0.12:
                continue
            b.box(gx0 + 0.032, gx1 - 0.032, 0.70, 3.06, pz - 0.015, pz + 0.015, IRON)
            # Spearhead diamond finial above top rail
            b.loft([
                rectangular_ring(0.036, 0.036, 3.06, (gx0 + gx1) / 2, pz),
                rectangular_ring(0.054, 0.054, 3.11, (gx0 + gx1) / 2, pz),
                rectangular_ring(0.010, 0.010, 3.20, (gx0 + gx1) / 2, pz),
            ], IRON)
        # Decorative frieze rings between upper rails
        for k in range(6):
            rz = za + 0.27 + k * 0.185
            if rz < zb - 0.16:
                b.box(gx0 + 0.028, gx1 - 0.028, 2.78, 2.98, rz - 0.045, rz + 0.045, IRON)

    # Marengo Asylum Engraved Brass Plaque centered on West Gate (Y=1.45, Z=0.00 -> matches vigil_courtyard_plaque!)
    b.box(gx1 - 0.01, gx1 + 0.05, 1.30, 1.60, -0.40, 0.40, IRON, bevel=0.008)
    b.box(gx1 + 0.04, gx1 + 0.075, 1.33, 1.57, -0.36, 0.36, BRASS, bevel=0.008)
    # Secondary brass crest plaque on North gate pier interior face
    b.box(x_w + 0.50, x_w + 0.545, 1.32, 1.62, 1.62, 1.98, BRASS, bevel=0.008)

    # --- 2. North Perimeter Wall (Z in [+9.30, +9.70], X in [-7.10, +7.10]) ---
    b.box(x_w, x_e, 0.34, wall_h, z_n - wall_t, z_n, PLASTER)
    b.box(x_w, x_e, 0.000, 0.34, z_n - wall_t - 0.03, z_n, STONE)
    b.box(x_w + wall_t, x_e, 0.000, 0.07, z_n - wall_t - 0.14, z_n - wall_t, STONE)
    # Pitched terracotta coping along North wall
    b.loft([
        [(x_w, wall_h, z_n), (x_w, wall_h, z_n - wall_t - 0.04),
         (x_w, wall_h + 0.06, z_n - wall_t - 0.02), (x_w, cope_top, z_n - wall_t * 0.50),
         (x_w, wall_h + 0.06, z_n - 0.02)],
        [(x_e, wall_h, z_n), (x_e, wall_h, z_n - wall_t - 0.04),
         (x_e, wall_h + 0.06, z_n - wall_t - 0.02), (x_e, cope_top, z_n - wall_t * 0.50),
         (x_e, wall_h + 0.06, z_n - 0.02)],
    ], TERRACOTTA)
    for px in (-3.60, 0.20, 4.00):
        b.box(px - 0.24, px + 0.24, 0.000, wall_h, z_n - wall_t - 0.14, z_n - wall_t, PLASTER)
        b.box(px - 0.27, px + 0.27, 0.000, 0.36, z_n - wall_t - 0.17, z_n - wall_t, STONE)
    # Clean stone East end pier terminating North wall cleanly at X = +7.10
    b.box(x_e - 0.44, x_e, 0.000, 3.66, z_n - wall_t - 0.06, z_n, STONE, bevel=0.012)

    # --- 3. South Perimeter Wall + Opposite Whitewashed Asylum Wing Facade (Z in [-9.70, -9.08]) ---
    wing_split_x = -1.60
    # West portion of South wall (perimeter wall matching North wall)
    b.box(x_w, wing_split_x, 0.34, wall_h, z_s, z_s + wall_t, PLASTER)
    b.box(x_w, wing_split_x, 0.000, 0.34, z_s, z_s + wall_t + 0.03, STONE)
    b.box(x_w + wall_t, wing_split_x, 0.000, 0.07, z_s + wall_t, z_s + wall_t + 0.14, STONE)
    b.loft([
        [(x_w, wall_h, z_s), (x_w, wall_h + 0.06, z_s + 0.02),
         (x_w, cope_top, z_s + wall_t * 0.50), (x_w, wall_h + 0.06, z_s + wall_t + 0.02),
         (x_w, wall_h, z_s + wall_t + 0.04)],
        [(wing_split_x, wall_h, z_s), (wing_split_x, wall_h + 0.06, z_s + 0.02),
         (wing_split_x, cope_top, z_s + wall_t * 0.50), (wing_split_x, wall_h + 0.06, z_s + wall_t + 0.02),
         (wing_split_x, wall_h, z_s + wall_t + 0.04)],
    ], TERRACOTTA)

    # East portion of South wall: Opposite Whitewashed Colonial Asylum Wing Facade (X in [-1.60, +7.10])
    # Matches the whitewashed colonial wing visible on the right of mv_act1_marengo.jpg bottom-left!
    wf_z_in = z_s + 0.62
    b.box(wing_split_x, x_e, 0.36, 3.60, z_s, wf_z_in, PLASTER)
    b.box(wing_split_x, x_e, 0.000, 0.36, z_s, wf_z_in + 0.04, STONE)
    # Stone horizontal stringcourse belt & cornice band
    b.box(wing_split_x - 0.04, x_e, 2.00, 2.12, z_s, wf_z_in + 0.06, STONE, bevel=0.008)
    b.box(wing_split_x - 0.04, x_e, 3.48, 3.62, z_s, wf_z_in + 0.10, STONE, bevel=0.010)
    # Sloped terracotta colonial roof eave topping out at exact Y = +3.800
    b.loft([
        [(wing_split_x - 0.04, 3.60, wf_z_in + 0.14), (wing_split_x - 0.04, 3.60, z_s),
         (wing_split_x - 0.04, y_top, z_s), (wing_split_x - 0.04, y_top, z_s + 0.22)],
        [(x_e, 3.60, wf_z_in + 0.14), (x_e, 3.60, z_s),
         (x_e, y_top, z_s), (x_e, y_top, z_s + 0.22)],
    ], TERRACOTTA)
    # 3 colonial upper-story windows with stone sills, lintels & recessed wrought-iron casement bars
    for wx in (0.10, 2.80, 5.50):
        b.box(wx - 0.56, wx + 0.56, 2.26, 2.34, wf_z_in - 0.02, wf_z_in + 0.09, STONE, bevel=0.008)
        b.box(wx - 0.56, wx + 0.56, 3.24, 3.34, wf_z_in - 0.02, wf_z_in + 0.07, STONE, bevel=0.008)
        b.box(wx - 0.50, wx + 0.50, 2.34, 3.24, wf_z_in - 0.01, wf_z_in + 0.03, IRON)
        # Crisp plaster/stone vertical mullion & cross muntin
        b.box(wx - 0.028, wx + 0.028, 2.34, 3.24, wf_z_in + 0.02, wf_z_in + 0.055, STONE)
        b.box(wx - 0.50, wx + 0.50, 2.76, 2.82, wf_z_in + 0.02, wf_z_in + 0.055, STONE)
    # Wing courtyard-facing stone curb
    b.box(wing_split_x, x_e, 0.000, 0.07, wf_z_in, wf_z_in + 0.14, STONE)

    # --- 4. Two Sculpted Limestone Courtyard Benches (seat top exact Y = 0.450m) ---
    # Local X=+0.10, Z=+-7.20 -> world (-16.0, 0, +-7.2) when CourtyardWall is placed at (-16.1, 0, 0)
    for bz in (-7.20, 7.20):
        bx = 0.10
        # Heavy beveled limestone seat slab (2.40m x 0.56m, Y in [0.355, 0.450])
        b.box(bx - 1.20, bx + 1.20, 0.355, 0.450, bz - 0.28, bz + 0.28, STONE, bevel=0.014)
        # Twin sculpted trapezoidal stone support pedestals with stepped plinth feet
        for sx in (-0.82, 0.82):
            lx = bx + sx
            b.box(lx - 0.14, lx + 0.14, 0.000, 0.065, bz - 0.24, bz + 0.24, STONE, bevel=0.008)
            b.loft([
                rectangular_ring(0.20, 0.42, 0.065, lx, bz, 0.012),
                rectangular_ring(0.15, 0.34, 0.22, lx, bz, 0.010),
                rectangular_ring(0.20, 0.42, 0.355, lx, bz, 0.012),
            ], STONE)

    return b.export(out_dir)


def build_vigil_cypress_tree(out_dir):
    """Zone 1A: Sculpted Faceted Mediterranean Cypress Tree.

    Target W x D x H: 1.60m x 1.60m x 6.40m
    Bounds: X in [-0.80, +0.80], Z in [-0.80, +0.80], Y in [0.00, +6.40].
    """
    b = FacetedBuilder("Vigil_CypressTree")

    # Flared faceted dark trunk grounded cleanly at Y = 0.000
    b.turn([
        (0.21, 0.000), (0.16, 0.22), (0.135, 0.65),
        (0.125, 1.15), (0.10, 2.20), (0.06, 3.20),
    ], PALM_TRUNK, sides=8)

    # Sculpted 12-sided fluted & twisted Mediterranean cypress flame spire
    # Exact outer X/Z extent calibrated to +-0.800m at mid-lower swell, apex at exact Y = 6.400m
    tiers = [
        # (y, r_major, r_minor, twist_rad)
        (0.86, 0.36, 0.28, 0.00),
        (1.22, 0.68, 0.56, 0.14),
        (1.75, 0.78, 0.66, 0.26),
        (2.35, 0.800, 0.69, 0.00),  # cardinal peaks hit exact +-0.800 in X and Z!
        (3.05, 0.73, 0.62, 0.22),
        (3.80, 0.62, 0.52, 0.42),
        (4.55, 0.48, 0.40, 0.60),
        (5.25, 0.33, 0.27, 0.78),
        (5.85, 0.18, 0.15, 0.95),
        (6.24, 0.065, 0.055, 1.05),
        (6.400, 0.012, 0.012, 1.05),
    ]
    sides = 12
    rings = []
    for y, r_maj, r_min, tw in tiers:
        ring = []
        for i in range(sides):
            ang = math.tau * i / sides + tw
            # Alternating vertical foliage ribs (cardinal indices 0,3,6,9 at tw=0 hit r_maj=0.800!)
            r = r_maj if (i % 3 == 0) else (r_min if (i % 3 == 1) else (r_maj + r_min) * 0.52)
            px = max(-0.800, min(0.800, r * math.cos(ang)))
            pz = max(-0.800, min(0.800, r * math.sin(ang)))
            ring.append((px, y, pz))
        rings.append(ring)
    b.loft(rings, PALM_GREEN, triangulate=True)

    # 8 sculpted overlapping upright cypress foliage tufts nestled around flanks for rich faceted light/shadow
    tufts = [
        (0.0, 0.96, 2.35, 0.42, 0.30),
        (math.pi * 0.5, 1.05, 2.55, 0.42, 0.30),
        (math.pi, 0.92, 2.25, 0.42, 0.30),
        (math.pi * 1.5, 1.12, 2.65, 0.41, 0.29),
        (math.pi * 0.25, 2.05, 3.85, 0.38, 0.27),
        (math.pi * 0.75, 2.20, 4.05, 0.36, 0.26),
        (math.pi * 1.25, 1.95, 3.70, 0.38, 0.27),
        (math.pi * 1.75, 2.35, 4.25, 0.34, 0.24),
    ]
    for ang, y0, y1, offset_r, tuft_r in tufts:
        cx = offset_r * math.cos(ang)
        cz = offset_r * math.sin(ang)
        t_rings = []
        for frac, rad_scale in ((0.0, 0.28), (0.30, 1.0), (0.68, 0.72), (1.0, 0.10)):
            ty = y0 + (y1 - y0) * frac
            tr = tuft_r * rad_scale
            # Pull center slightly inward near tip so plume hugs cypress spire
            shift = 1.0 - 0.38 * frac
            ring = []
            for k in range(6):
                a = math.tau * k / 6 + ang
                px = max(-0.795, min(0.795, cx * shift + tr * math.cos(a)))
                pz = max(-0.795, min(0.795, cz * shift + tr * math.sin(a)))
                ring.append((px, ty, pz))
            t_rings.append(ring)
        b.loft(t_rings, PALM_GREEN, triangulate=True)

    return b.export(out_dir)


def build_vigil_french_door_double(out_dir):
    """Zone 1: Tall Cobalt-Blue Colonial French Double Doors with Louvered Transoms & Glazed Panels.

    Target W x D x H: 1.84m x 0.36m x 2.95m
    Bounds: X in [-0.92, +0.92], Z in [-0.18, +0.18], Y in [0.00, +2.95].
    """
    b = FacetedBuilder("Vigil_FrenchDoorDouble")

    hw = 0.920
    hd = 0.180
    h_tot = 2.950
    frame_w = 0.085
    trans_y0, trans_y1 = 2.340, 2.430
    head_y0 = 2.865

    # --- 1. Mahogany Outer Jambs, Head, Threshold Sill & Architrave Moldings ---
    # Threshold sill flush at Y = 0.000 + brass wear plate
    b.box(-hw, hw, 0.000, 0.042, -hd, hd, WOOD, bevel=0.008)
    b.box(-hw + frame_w, hw - frame_w, 0.038, 0.048, -0.055, 0.055, BRASS)
    # Main jambs & head spanning wall depth (Z in [-0.145, +0.145])
    b.box(-hw, -hw + frame_w, 0.042, h_tot, -0.145, 0.145, WOOD)
    b.box(hw - frame_w, hw, 0.042, h_tot, -0.145, 0.145, WOOD)
    b.box(-hw, hw, head_y0, h_tot, -0.145, 0.145, WOOD)
    # Molded architrave casings on both +Z and -Z faces reaching exact Z = +-0.180
    for sz in (-1, 1):
        za, zb = sorted((sz * 0.135, sz * hd))
        b.box(-hw, -hw + 0.105, 0.042, h_tot, za, zb, WOOD, bevel=0.008)
        b.box(hw - 0.105, hw, 0.042, h_tot, za, zb, WOOD, bevel=0.008)
        b.box(-hw, hw, head_y0 - 0.015, h_tot, za, zb, WOOD, bevel=0.008)
    # Transom crossbeam
    b.box(-hw + frame_w, hw - frame_w, trans_y0, trans_y1, -0.125, 0.125, WOOD, bevel=0.008)

    # --- 2. Cobalt-Blue Louvered Upper Transom (Y in [2.43, 2.865]) ---
    tx0, tx1 = -hw + frame_w, hw - frame_w
    # Outer cobalt transom frame & central vertical mullion
    b.box(tx0, tx1, trans_y1, trans_y1 + 0.045, -0.055, 0.055, COBALT)
    b.box(tx0, tx1, head_y0 - 0.045, head_y0, -0.055, 0.055, COBALT)
    b.box(tx0, tx0 + 0.045, trans_y1, head_y0, -0.055, 0.055, COBALT)
    b.box(tx1 - 0.045, tx1, trans_y1, head_y0, -0.055, 0.055, COBALT)
    b.box(-0.028, 0.028, trans_y1, head_y0, -0.055, 0.055, COBALT)
    # 5 angled cobalt louver slats per half
    for side in (-1, 1):
        la, lb = sorted((side * 0.028, side * (hw - frame_w - 0.045)))
        for k in range(5):
            ly = trans_y1 + 0.068 + k * 0.064
            blade = [(ly - 0.012, 0.042), (ly + 0.008, 0.050),
                     (ly + 0.044, -0.036), (ly + 0.024, -0.044)]
            b.extrude_yz(blade, la, lb, COBALT)

    # --- 3. Twin Tall Cobalt-Blue Glazed Double Door Leaves (Y in [0.048, 2.335]) ---
    ly0, ly1 = 0.048, 2.335
    kick_top = 0.880
    stile_w = 0.095
    lz = 0.042
    for side in (-1, 1):
        lx0, lx1 = sorted((side * 0.012, side * (hw - frame_w - 0.006)))
        # Outer vertical stiles
        b.box(lx0, lx0 + stile_w, ly0, ly1, -lz, lz, COBALT, bevel=0.006)
        b.box(lx1 - stile_w, lx1, ly0, ly1, -lz, lz, COBALT, bevel=0.006)
        # Bottom rail, mid lock rail, and top rail
        b.box(lx0, lx1, ly0, ly0 + 0.14, -lz, lz, COBALT, bevel=0.006)
        b.box(lx0, lx1, kick_top - 0.09, kick_top + 0.03, -lz, lz, COBALT, bevel=0.006)
        b.box(lx0, lx1, ly1 - 0.11, ly1, -lz, lz, COBALT, bevel=0.006)

        # Lower solid cobalt raised kick panel (beveled both sides)
        b.box(lx0 + stile_w - 0.01, lx1 - stile_w + 0.01, ly0 + 0.13, kick_top - 0.08, -0.024, 0.024, COBALT)
        b.box(lx0 + stile_w + 0.045, lx1 - stile_w - 0.045, ly0 + 0.185, kick_top - 0.135, -0.038, 0.038, COBALT, bevel=0.010)

        # Upper 2x3 French glazed window grid (Y in [kick_top + 0.03, ly1 - 0.11])
        gx0, gx1 = lx0 + stile_w, lx1 - stile_w
        gy0, gy1 = kick_top + 0.03, ly1 - 0.11
        gmid_x = (gx0 + gx1) / 2.0
        # Recessed dark reflective glass sheet (Mat_DeepOcean)
        b.box(gx0 - 0.008, gx1 + 0.008, gy0 - 0.008, gy1 + 0.008, -0.012, 0.012, GLASS)
        # Central vertical cobalt muntin + 2 horizontal muntins (2x3 = 6 panes per leaf)
        b.box(gmid_x - 0.022, gmid_x + 0.022, gy0, gy1, -0.032, 0.032, COBALT)
        for frac in (1.0 / 3.0, 2.0 / 3.0):
            my = gy0 + (gy1 - gy0) * frac
            b.box(gx0, gx1, my - 0.020, my + 0.020, -0.032, 0.032, COBALT)

        # Brass barrel hinges along outer jamb (3 per leaf)
        hx = side * (hw - frame_w - 0.004)
        for hy in (0.34, 1.18, 2.04):
            b.rod((hx, hy - 0.055, lz + 0.008), (hx, hy + 0.055, lz + 0.008), 0.013, BRASS, sides=6)

        # Brass escutcheon plates & curved French door lever handles on both +Z and -Z faces
        px = side * 0.062
        for sz in (-1, 1):
            b.box(px - 0.020, px + 0.020, 0.94, 1.16, sz * lz, sz * (lz + 0.012), BRASS)
            z_base = sz * (lz + 0.010)
            z_tip = sz * (lz + 0.072)
            b.rod((px, 1.05, z_base), (px, 1.05, z_tip), 0.011, BRASS, sides=6)
            b.rod((px, 1.05, z_tip), (px + side * 0.095, 1.05, z_tip), 0.012, BRASS, sides=6)

    # Central meeting astragal & vertical French brass cremone espagnolette lock rod on +Z side
    b.box(-0.018, 0.018, ly0, ly1, -lz - 0.008, lz + 0.008, COBALT)
    b.rod((0.022, ly0 + 0.04, lz + 0.018), (0.022, ly1 - 0.04, lz + 0.018), 0.009, BRASS, sides=6)
    b.box(-0.005, 0.048, 1.01, 1.09, lz + 0.008, lz + 0.036, BRASS)

    return b.export(out_dir)


def build_vigil_enamel_pendant_lamp(out_dir):
    """Zone 1D: Classic White Conical Enamel Pendant Lamp with Glowing Bulb.

    Target W x D x H: 0.56m x 0.56m x 1.16m
    Pivot: Ceiling canopy top flush at exact Y = 0.000, hangs down into -Y to Y = -1.160m.
    """
    b = FacetedBuilder("Vigil_EnamelPendantLamp")

    # Ceiling canopy rose flush at exact Y = 0.000 (16-sided)
    b.turn([
        (0.095, 0.000), (0.095, -0.018), (0.068, -0.038), (0.034, -0.056),
    ], PLASTER, sides=16)
    # Brass ceiling strain-relief collar
    b.turn([
        (0.032, -0.050), (0.032, -0.066), (0.018, -0.076),
    ], BRASS, sides=10)

    # Slender dark wrought-iron suspension downrod (Y = -0.070 -> -0.840)
    b.rod((0.0, -0.070, 0.0), (0.0, -0.840, 0.0), 0.011, IRON, sides=8)
    # Brass knurled mid-coupling ring & upper socket gallery
    b.turn([
        (0.020, -0.440), (0.024, -0.455), (0.020, -0.470),
    ], BRASS, sides=8)
    b.turn([
        (0.024, -0.825), (0.042, -0.845), (0.046, -0.885), (0.064, -0.908),
    ], BRASS, sides=12)
    # Dark enamel collar ring at top of conical shade
    b.turn([
        (0.068, -0.896), (0.076, -0.916), (0.064, -0.922),
    ], IRON, sides=16)

    # Thick closed-manifold white conical enamel shade (16-sided -> cardinal points hit exact +-0.280m => 0.560m W/D!)
    # Outer profile sweeps down to flared rolled rim (r=0.280 at Y=-1.093) with crisp dark enamel rim band,
    # then folds cleanly back up inside to top cavity so bulb hangs unobstructed underneath.
    b.turn([
        (0.068, -0.906),
        (0.118, -0.950),
        (0.205, -1.022),
        (0.272, -1.080),
        (0.280, -1.093),
        (0.276, -1.102),
        (0.264, -1.096),
        (0.194, -1.032),
        (0.106, -0.960),
        (0.056, -0.918),
    ], [
        PLASTER, PLASTER, PLASTER, PLASTER, IRON, IRON,
        PLASTER, PLASTER, PLASTER, PLASTER, PLASTER,
    ], sides=16)

    # Glowing faceted incandescent bulb peeking beneath shade, reaching exact Y = -1.160m
    b.turn([
        (0.026, -0.945),
        (0.028, -0.985),
        (0.048, -1.038),
        (0.058, -1.088),
        (0.050, -1.128),
        (0.028, -1.152),
        (0.010, -1.160),
    ], GLOW, sides=10)

    return b.export(out_dir)


def build_v3_vigil(out_dir):
    return [
        build_vigil_skylight_mortuary_shell(out_dir),
        build_vigil_arched_veranda_bay(out_dir),
        build_vigil_marengo_courtyard_wall(out_dir),
        build_vigil_cypress_tree(out_dir),
        build_vigil_french_door_double(out_dir),
        build_vigil_enamel_pendant_lamp(out_dir),
    ]


def build_all_vigil(out_dir):
    return [
        build_vigil_coffin_assembly(out_dir),
        build_vigil_geodesic_lamp(out_dir),
        build_vigil_louvered_shutter_door(out_dir),
        build_vigil_wooden_chair(out_dir),
        build_vigil_side_table_coffee(out_dir),
        build_vigil_vaulted_back_wall(out_dir),
        *build_v3_vigil(out_dir),
    ]


if __name__ == "__main__":
    project_root = os.path.abspath(os.path.join(SCRIPT_DIR, "..", ".."))
    out_dir = os.path.join(project_root, "Assets", "_Project", "Models", "Scenes")
    os.makedirs(out_dir, exist_ok=True)
    exported = build_v3_vigil(out_dir)
    print(f"Exported {len(exported)} Zone 1 V3 Vigil FBXs -> {out_dir}: {exported}")
