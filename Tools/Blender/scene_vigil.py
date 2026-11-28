"""Marengo vigil room in amber timber, cobalt and sculpted plaster."""

import itertools
import math

from scene_common import FacetedBuilder, add_cup, arch_profile, rectangular_ring

WOOD = "Mat_MahoganyWood"
AMBER = "Mat_AmberCoffin"
BRASS = "Mat_BrassGold"
IRON = "Mat_WroughtIron"
COBALT = "Mat_CobaltShutter"
CORAL = "Mat_CoralTerracotta"
SAFFRON = "Mat_SaffronWall"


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


def build_all_vigil(out_dir):
    return [
        build_vigil_coffin_assembly(out_dir),
        build_vigil_geodesic_lamp(out_dir),
        build_vigil_louvered_shutter_door(out_dir),
        build_vigil_wooden_chair(out_dir),
        build_vigil_side_table_coffee(out_dir),
        build_vigil_vaulted_back_wall(out_dir),
    ]
