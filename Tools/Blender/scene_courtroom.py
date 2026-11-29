"""Marionette courtroom architecture and colonial wood furnishings."""

import math
import os
import sys

_SCRIPT_DIR = os.path.dirname(os.path.abspath(__file__))
if _SCRIPT_DIR not in sys.path:
    sys.path.insert(0, _SCRIPT_DIR)

from scene_common import FacetedBuilder, arch_profile, rectangular_ring

WOOD = "Mat_MahoganyWood"
OCHRE = "Mat_WarmOchre"
BRASS = "Mat_BrassGold"
RED = "Mat_TerracottaDark"
COBALT = "Mat_CobaltShutter"
BAIZE = "Mat_TurquoiseShutter"
PAPER = "Mat_CreamStone"


def build_court_coffered_ceiling_tile(out_dir):
    b = FacetedBuilder("Court_CofferedCeilingTile")
    b.box(-1.6,1.6,-.079,0,-1.6,1.6,"Mat_TurquoiseTile")
    profile = [(1.6,-.061),(1.6,-.385),(1.454,-.385),
               (1.395,-.297),(1.272,-.297),(1.217,-.195),
               (1.132,-.195),(1.075,-.073)]
    points = [point for r,y in profile for point in rectangular_ring(2*r,2*r,y)]
    faces = []
    materials = []
    bands = [WOOD,OCHRE,WOOD,OCHRE,WOOD,OCHRE,WOOD,WOOD]
    for i, material in enumerate(bands):
        a,c = 4*i,4*((i+1)%len(profile))
        for j in range(4):
            k = (j+1)%4
            faces.append((a+j,a+k,c+k,c+j))
            materials.append(material)
    b.add_mesh(points,faces,materials)
    return b.export(out_dir)


def build_court_ceiling_fan(out_dir):
    b = FacetedBuilder("Court_CeilingFan")
    b.turn([(.131,0),(.131,-.029),(.079,-.073),(.026,-.103)],BRASS)
    b.rod((0,-.090,0),(0,-.562,0),.021,BRASS,sides=8)
    b.turn([(.058,-.505),(.128,-.563),(.168,-.617),(.151,-.746),
            (.114,-.793),(.057,-.806)],BRASS,sides=10)
    for i in range(4):
        a = i*math.pi/2
        co,si = math.cos(a),math.sin(a)
        outline = [(.104,-.047),(.287,-.066),(.759,-.123),(.796,-.090),
                   (.796,.091),(.747,.130),(.29,.086),(.104,.054)]
        b.loft([[(x*co-z*si,-.671+.23*z-.027*x+offset,x*si+z*co)
                 for x,z in outline] for offset in (-.022,.008)],WOOD)
        b.rod((.108*co,-.657,.108*si),(.267*co,-.674,.267*si),.027,BRASS,sides=4)
    b.rod((0,-.792,0),(0,-.996,0),.007,BRASS,sides=4)
    b.turn([(.011,-.986),(.024,-1.011),(.011,-1.037)],BRASS)
    return b.export(out_dir)


def build_court_judge_bench(out_dir):
    b = FacetedBuilder("Court_JudgeBench")
    b.box(-2.7,2.7,0,.19,-.9,.911,WOOD,bevel=.031)
    b.box(-2.54,2.54,.172,.38,-.873,.715,OCHRE,bevel=.036)
    b.box(-2.39,2.39,.352,1.402,-.539,.621,WOOD,bevel=.028)
    for i in range(5):
        x = (i-2)*.907
        b.panel(x,.873,.801,.778,.609,WOOD,OCHRE,border=.061,depth=.071)
    for x in (-2.38,2.38):
        b.box(x-.071,x+.071,.365,1.39,-.485,.655,OCHRE,bevel=.022)
    b.box(-2.56,2.56,1.367,1.55,-.63,.76,OCHRE,bevel=.036)
    b.box(-2.50,2.50,1.525,1.618,.553,.733,WOOD,bevel=.022)
    # One low banker’s lamp keeps the desk scale legible from the dock.
    b.turn([(.112,1.545),(.112,1.566),(.032,1.598),(.025,1.785)],BRASS,(-1.61,0,.20))
    b.extrude_yz([(1.746,.094),(1.759,.312),(1.834,.294),(1.869,.231),
                  (1.869,.157),(1.833,.109)],-1.833,-1.387,"Mat_TurquoiseShutter")
    return b.export(out_dir)


def build_court_prosecutor_lectern(out_dir):
    b = FacetedBuilder("Court_ProsecutorLectern")
    b.box(-.674,.674,0,.12,-.476,.50,WOOD,bevel=.025)
    b.box(-.594,.594,.107,.205,-.425,.439,OCHRE,bevel=.028)
    b.loft([rectangular_ring(1.037,.727,.196,corner=.058),
            rectangular_ring(1.124,.754,1.164,corner=.059)],WOOD)
    for x in (-.445,.445):
        b.panel(x,.641,.225,.77,.367,WOOD,OCHRE,.038,.048)
    b.extrude_yz([(1.087,.535),(1.203,-.525),(1.335,-.525),
                  (1.209,.535)],-.725,.725,OCHRE)
    b.box(-.683,.683,1.145,1.224,.514,.566,WOOD,bevel=.011)
    x = [-.311,-.236,-.137,-.041,.071,.163,.250,.311]
    z = [.546,.576,.557,.585,.552,.578,.556,.550]
    top = [(px,1.219,pz-.030) for px,pz in zip(x,z)]
    hem = [(px*.91,.284+.14*abs(px/.311),pz-.021) for px,pz in zip(x,z)]
    pleats = top+hem
    points = pleats + [(px,y,pz-.022) for px,y,pz in pleats]
    faces = []
    n = len(x)
    for i in range(n-1):
        j = i+1
        faces.extend([(i,j,n+j,n+i),(2*n+i,3*n+i,3*n+j,2*n+j),
                      (i,2*n+i,2*n+j,j),(n+i,n+j,3*n+j,3*n+i)])
    for i in (0,n-1):
        faces.append((i,n+i,3*n+i,2*n+i))
    b.add_mesh(points,faces,"Accent_ProsecutorScarlet")
    return b.export(out_dir)


def build_court_gallery_bench(out_dir):
    b = FacetedBuilder("Court_GalleryBench")
    b.box(-1.789,1.789,.396,.46,-.254,.301,OCHRE,bevel=.017)
    for x in (-1.70,0,1.70):
        b.loft([rectangular_ring(.111,.532,0,x,-.009,.016),
                rectangular_ring(.129,.474,.425,x,-.003,.018)],WOOD)
        b.loft([rectangular_ring(.099,.089,.394,x,-.211,.012),
                rectangular_ring(.087,.072,1.012,x,-.276,.010)],WOOD)
    # Slight rake gives clearance behind the seated pose.
    b.extrude_yz([(.573,-.274),(.573,-.204),(.927,-.247),(.927,-.307)],
                 -1.753,1.753,WOOD)
    b.box(-1.768,1.768,.893,.968,-.312,-.237,OCHRE,bevel=.010)
    for side in (-1,1):
        x = side*1.756
        b.box(x-.040,x+.040,.418,.677,.17,.242,WOOD,bevel=.010)
        b.box(x-.063,x+.063,.639,.708,-.250,.267,OCHRE,bevel=.016)
    return b.export(out_dir)


def build_court_defendant_dock(out_dir):
    b = FacetedBuilder("Court_DefendantDock")
    for x in (-1.247,1.247):
        for z in (-.778,.778):
            b.box(x-.095,x+.095,0,1.114,z-.095,z+.095,WOOD,bevel=.015)
    outer = [(-1.342,-.873),(-1.148,-.873),(-1.148,.670),
             (1.148,.670),(1.148,-.873),(1.342,-.873),(1.342,.873),(-1.342,.873)]
    b.extrude_xz(outer,1.106,1.18,OCHRE)
    b.box(-1.24,1.24,0,.223,.711,.845,WOOD)
    for x in (-.78,0,.78):
        b.panel(x,.112,.727,.156,.828,WOOD,OCHRE,border=.031,depth=.029)
    for i in range(9):
        x = (i-4)*.238
        b.loft([rectangular_ring(w,.082,y,x,.778,.011)
                for y,w in ((.207,.092),(.39,.072),(.50,.093),(.91,.057),(1.112,.072))],WOOD)
    for side in (-1,1):
        x = side*1.245
        b.box(x-.071,x+.071,0,.224,-.8,.79,WOOD)
        for z in (-.53,-.264,0,.264,.53):
            b.loft([rectangular_ring(.082,w,y,x,z,.010)
                    for y,w in ((.210,.085),(.41,.066),(.50,.085),(.92,.059),(1.111,.072))],WOOD)
    return b.export(out_dir)


def _shutter_leaf(b, side):
    start = side*.693
    end = side*1.691

    def plank(outline, thickness):
        # Each outline is a cross-section in (Y, depth) swept along the angled leaf.
        b.loft([[(start+(end-start)*p,y,.148+.490*p+z) for y,z in outline]
                for p in thickness],COBALT)

    for extent in ((0,.098),(.902,1)):
        plank([(.29,-.044),(2.735,-.044),(2.735,.025),(.29,.025)],extent)
    for low,high in ((.29,.475),(1.44,1.565),(2.55,2.735)):
        plank([(low,-.039),(high,-.039),(high,.020),(low,.020)],(.085,.915))
    for base in (.498,1.583):
        for i in range(11):
            y = base+i*.085
            plank([(y,.021),(y+.018,.018),(y+.061,-.028),(y+.047,-.033)],(.089,.911))


def build_court_tall_window_unit(out_dir):
    b = FacetedBuilder("Court_TallWindowUnit")
    glass = arch_profile(0,.187,2.73,.667,.705)
    mouth = arch_profile(0,.154,2.73,.750,.758)
    edge = arch_profile(0,.105,2.73,1.067,.970)
    b.extrude_xy(glass,-.165,-.115,"Accent_WindowGlow")
    b.reveal(glass,mouth,-.115,.16,OCHRE)
    b.arch_band(mouth,edge,-.180,.168,"Mat_CreamStone")
    b.box(-1.10,1.10,0,.180,-.18,.324,OCHRE,bevel=.022)
    b.box(-.033,.033,.17,3.426,-.13,-.038,WOOD)
    for y,w in ((.994,.667),(1.833,.667),(2.713,.666)):
        b.box(-w,w,y-.031,y+.031,-.13,-.037,WOOD)
    for side in (-1,1):
        _shutter_leaf(b,side)
    return b.export(out_dir)


def _pilaster(b, x):
    for y0,y1,w,z,m in ((0,.254,.49,.19,WOOD),(.247,.363,.41,.153,OCHRE),
                        (4.989,5.144,.455,.166,OCHRE),(5.124,5.273,.50,.186,WOOD)):
        b.box(x-w/2,x+w/2,y0,y1,-.015,z,m,bevel=.014)
    profile = [(x-.171,-.025),(x+.171,-.025),(x+.171,.113),(x+.151,.141)]
    for i in range(4):
        middle = x+.106-i*.0707
        profile.extend([(middle+.026,.141),(middle+.016,.121),
                        (middle-.016,.121),(middle-.026,.141)])
    profile += [(x-.151,.141),(x-.171,.113)]
    b.extrude_xz(profile,.342,5.008,OCHRE)


def build_court_pilaster_wall_bay(out_dir):
    b = FacetedBuilder("Court_PilasterWallBay")
    b.box(-2.1,2.1,0,5.4,-.19,.015,RED)
    b.box(-2.1,2.1,0,1.409,.006,.07,WOOD)
    b.box(-2.1,2.1,0,.124,.048,.139,OCHRE,bevel=.021)
    for x in (-.994,0,.994):
        b.panel(x,.711,.882,1.016,.060,WOOD,OCHRE,border=.062,depth=.076)
    b.box(-2.1,2.1,1.345,1.465,.035,.164,OCHRE,bevel=.024)
    for x in (-1.817,1.817):
        _pilaster(b,x)
    b.box(-2.1,2.1,5.105,5.25,.008,.156,WOOD,bevel=.023)
    b.box(-2.1,2.1,5.230,5.4,-.002,.190,OCHRE,bevel=.028)
    return b.export(out_dir)


def _add_baluster(b, x, z, y0, y1, radius=0.044, wood_mat=WOOD, collar_mat=OCHRE, sides=8):
    """Turned faceted classical French mahogany baluster with vase belly and collars."""
    h = y1 - y0
    # Lower square plinth
    b.box(x - radius * 1.15, x + radius * 1.15, y0, y0 + h * 0.09,
          z - radius * 1.15, z + radius * 1.15, collar_mat, bevel=0.006)
    # Turned wooden shaft with flared vase belly
    profile = [
        (radius * 0.88, y0 + h * 0.08),
        (radius * 0.62, y0 + h * 0.16),
        (radius * 0.96, y0 + h * 0.30),
        (radius * 1.08, y0 + h * 0.42),
        (radius * 0.92, y0 + h * 0.54),
        (radius * 0.56, y0 + h * 0.68),
        (radius * 0.72, y0 + h * 0.77),
        (radius * 0.58, y0 + h * 0.84),
        (radius * 0.86, y0 + h * 0.92),
    ]
    b.turn(profile, wood_mat, center=(x, 0.0, z), sides=sides)
    # Upper square abacus cap
    b.box(x - radius * 1.15, x + radius * 1.15, y0 + h * 0.91, y1,
          z - radius * 1.15, z + radius * 1.15, collar_mat, bevel=0.006)


def _add_judicial_chair(b, cx, seat_z, seat_y, back_top_y, seat_w=0.60, back_z=-0.88):
    """High-backed French Cour d'Assises judicial armchair nestled cleanly behind bench."""
    hw = seat_w * 0.5
    front_z = seat_z + 0.25
    rear_z = back_z + 0.045
    # 4 legs grounded cleanly at Y=0.000
    for sx in (-1, 1):
        lx = cx + sx * (hw - 0.045)
        b.box(lx - 0.032, lx + 0.032, 0.0, seat_y, front_z - 0.064, front_z, WOOD, bevel=0.006)
        b.box(lx - 0.034, lx + 0.034, 0.0, back_top_y - 0.11, back_z, back_z + 0.068, WOOD, bevel=0.007)
        # Brass finial cap on backrest stiles
        b.turn([(0.022, back_top_y - 0.12), (0.032, back_top_y - 0.085),
                (0.028, back_top_y - 0.055), (0.012, back_top_y - 0.038)],
               BRASS, center=(lx, 0.0, back_z + 0.034), sides=8)
        # Side stretcher + armrest post & contoured armrest
        b.box(lx - 0.020, lx + 0.020, 0.14, 0.19, rear_z, front_z - 0.02, WOOD)
        b.box(lx - 0.026, lx + 0.026, seat_y, seat_y + 0.23, front_z - 0.08, front_z - 0.02, WOOD, bevel=0.005)
        b.box(lx - 0.038, lx + 0.038, seat_y + 0.21, seat_y + 0.265, rear_z, front_z + 0.01, OCHRE, bevel=0.008)
    # Cross stretchers
    b.box(cx - hw + 0.04, cx + hw - 0.04, 0.14, 0.19, seat_z - 0.025, seat_z + 0.025, WOOD)
    # Seat apron frame & crimson/terracotta cushion
    b.box(cx - hw, cx + hw, seat_y - 0.075, seat_y, rear_z, front_z, WOOD, bevel=0.008)
    b.box(cx - hw + 0.04, cx + hw - 0.04, seat_y - 0.01, seat_y + 0.042,
          rear_z + 0.03, front_z - 0.02, RED, bevel=0.010)
    # Arched mahogany crest rail & high upholstered back panel
    arch_outer = arch_profile(cx, seat_y + 0.08, back_top_y - 0.12, hw - 0.02, 0.12, segments=8)
    b.extrude_xy(arch_outer, back_z + 0.008, back_z + 0.060, WOOD)
    arch_pad = arch_profile(cx, seat_y + 0.13, back_top_y - 0.15, hw - 0.075, 0.095, segments=8)
    b.extrude_xy(arch_pad, back_z + 0.046, back_z + 0.086, RED)
    # Brass tack rail across base of crest
    b.box(cx - hw + 0.07, cx + hw - 0.07, seat_y + 0.10, seat_y + 0.135,
          back_z + 0.055, back_z + 0.080, BRASS)


def build_court_three_seat_judge_bench(out_dir):
    """Zone 4 Hero: 3-Seat Presiding Judge + 2 Assessors Bench (6.80m x 1.85m x 1.58m, +Z front)."""
    b = FacetedBuilder("Court_ThreeSeatJudgeBench")

    # 1. Flanking Left & Right Assessor Bays (X in [-3.40, -1.16] and [+1.16, +3.40])
    for side in (-1, 1):
        x0 = 1.16 if side == 1 else -3.40
        x1 = 3.40 if side == 1 else -1.16
        # Heavy stepped mahogany plinth & ochre base molding
        b.box(x0, x1, 0.0, 0.135, -0.22, 0.74, WOOD, bevel=0.018)
        b.box(x0 + 0.04, x1 - 0.04, 0.12, 0.22, -0.18, 0.68, OCHRE, bevel=0.016)
        # Main front mahogany carcass (open behind z=-0.10 for leg clearance)
        b.box(x0 + 0.06, x1 - 0.06, 0.20, 1.03, -0.10, 0.62, WOOD, bevel=0.014)
        # 2 carved coffered front panels per wing
        for px in (side * 1.72, side * 2.74):
            b.panel(px, 0.615, 0.80, 0.62, 0.615, WOOD, OCHRE, border=0.052, depth=0.048)
        # Brass horizontal frieze strip & outer fluted pilaster
        b.box(x0 + 0.14, x1 - 0.14, 0.945, 0.985, 0.615, 0.652, BRASS)
        outer_x = side * 3.27
        b.box(outer_x - 0.075, outer_x + 0.075, 0.20, 1.03, 0.56, 0.675, OCHRE, bevel=0.014)
        # Wing cornice & desktop slab
        b.box(x0 + 0.01, x1 - 0.01, 1.01, 1.115, -0.34, 0.73, OCHRE, bevel=0.018)
        b.box(x0 + 0.03, x1 - 0.03, 1.095, 1.135, -0.30, 0.71, WOOD, bevel=0.008)
        # Raised mahogany front modesty lip on wing
        b.box(x0 + 0.06, x1 - 0.06, 1.12, 1.185, 0.58, 0.70, WOOD, bevel=0.012)
        # Inlaid green/turquoise baize desktop surface
        b.box(x0 + 0.14, x1 - 0.14, 1.128, 1.148, -0.24, 0.56, BAIZE)
        # Assessor brass inkwell detail
        ix = side * 2.52
        b.box(ix - 0.08, ix + 0.08, 1.145, 1.168, 0.24, 0.38, BRASS, bevel=0.005)
        b.turn([(0.028, 1.166), (0.030, 1.198), (0.018, 1.215)], BRASS, center=(ix, 0.0, 0.31), sides=8)
        # Solid paneled side return wing closing outer end cleanly
        rx0 = 3.22 if side == 1 else -3.40
        rx1 = 3.40 if side == 1 else -3.22
        b.box(rx0, rx1, 0.0, 1.115, -0.88, 0.70, WOOD, bevel=0.016)
        b.box(rx0 + 0.002 if side == -1 else rx1 - 0.024,
              rx0 + 0.024 if side == -1 else rx1 - 0.002,
              0.24, 0.94, -0.74, 0.48, OCHRE, bevel=0.006)

    # 2. Raised Central Presiding Judge Bay (X in [-1.24, +1.24], projects forward to Z=+0.925)
    b.box(-1.26, 1.26, 0.0, 0.15, -0.26, 0.925, WOOD, bevel=0.020)
    b.box(-1.21, 1.21, 0.135, 0.245, -0.22, 0.865, OCHRE, bevel=0.018)
    b.box(-1.16, 1.16, 0.225, 1.18, -0.14, 0.785, WOOD, bevel=0.016)
    # Grand central coffered panel flanked by vertical ochre pilasters & brass medallions
    b.panel(0.0, 0.695, 1.38, 0.74, 0.780, WOOD, OCHRE, border=0.068, depth=0.062)
    b.panel(0.0, 0.695, 0.96, 0.48, 0.805, WOOD, BRASS, border=0.026, depth=0.024)
    for sx in (-1, 1):
        px = sx * 0.96
        b.box(px - 0.11, px + 0.11, 0.24, 1.16, 0.72, 0.845, OCHRE, bevel=0.016)
        b.box(px - 0.055, px + 0.055, 0.34, 1.06, 0.835, 0.865, WOOD, bevel=0.008)
        b.box(px - 0.075, px + 0.075, 1.08, 1.135, 0.82, 0.868, BRASS, bevel=0.006)
    # Center bay brass frieze trim & heavy stepped cornice
    b.box(-0.76, 0.76, 1.105, 1.145, 0.785, 0.825, BRASS)
    b.box(-1.26, 1.26, 1.16, 1.275, -0.34, 0.915, OCHRE, bevel=0.020)
    b.box(-1.22, 1.22, 1.255, 1.298, -0.30, 0.890, WOOD, bevel=0.010)
    # Raised central front lip & green/turquoise baize desktop inlay
    b.box(-1.18, 1.18, 1.285, 1.355, 0.73, 0.875, WOOD, bevel=0.014)
    b.box(-1.06, 1.06, 1.292, 1.312, -0.24, 0.71, BAIZE)

    # Presiding Judge Desktop Details: Gavel + Sounding Block & Twin Brass Inkstand
    # Octagonal brass-rimmed sounding block
    b.turn([(0.095, 1.310), (0.095, 1.335), (0.082, 1.345)], WOOD, center=(0.56, 0.0, 0.28), sides=8)
    b.turn([(0.084, 1.338), (0.084, 1.349)], BRASS, center=(0.56, 0.0, 0.28), sides=8)
    # Judicial gavel resting cleanly across sounding block
    b.rod((0.36, 1.365, 0.14), (0.58, 1.375, 0.30), 0.014, WOOD, sides=6)
    b.rod((0.52, 1.378, 0.35), (0.63, 1.378, 0.23), 0.032, WOOD, sides=8)
    b.rod((0.535, 1.378, 0.335), (0.555, 1.378, 0.315), 0.035, BRASS, sides=8)
    b.rod((0.595, 1.378, 0.268), (0.615, 1.378, 0.248), 0.035, BRASS, sides=8)
    # Twin brass inkstand
    b.box(-0.74, -0.44, 1.310, 1.335, 0.24, 0.42, BRASS, bevel=0.006)
    for ix in (-0.66, -0.52):
        b.turn([(0.030, 1.332), (0.032, 1.368), (0.018, 1.388)], BRASS, center=(ix, 0.0, 0.33), sides=8)

    # 3. Three High-Backed Judicial Chairs built cleanly in rear seating alcoves
    # Center Presiding Chair reaches exact Y=1.580m, rear edge exact Z=-0.925m
    _add_judicial_chair(b, cx=0.0, seat_z=-0.59, seat_y=0.46, back_top_y=1.580, seat_w=0.68, back_z=-0.925)
    # Left & Right Assessor Chairs (aligned with ±1.95m seated assessor coordinates)
    _add_judicial_chair(b, cx=-2.05, seat_z=-0.59, seat_y=0.45, back_top_y=1.420, seat_w=0.60, back_z=-0.910)
    _add_judicial_chair(b, cx=+2.05, seat_z=-0.59, seat_y=0.45, back_top_y=1.420, seat_w=0.60, back_z=-0.910)

    return b.export(out_dir)


def build_court_clerk_desk(out_dir):
    """Zone 4: Lower French Greffier Mahogany Desk (2.40m x 1.15m x 0.96m, +Z front)."""
    b = FacetedBuilder("Court_ClerkDesk")

    # Twin pedestal bases & drawer carcasses (open center kneehole on -Z clerk side)
    for side in (-1, 1):
        x0 = 0.58 if side == 1 else -1.14
        x1 = 1.14 if side == 1 else -0.58
        cx = 0.5 * (x0 + x1)
        b.box(x0 - 0.02, x1 + 0.02, 0.0, 0.08, -0.52, 0.52, WOOD, bevel=0.012)
        b.box(x0, x1, 0.07, 0.75, -0.49, 0.49, WOOD, bevel=0.010)
        # Side recessed molding frames on outer flanks
        fx0 = 1.125 if side == 1 else -1.155
        fx1 = 1.155 if side == 1 else -1.125
        b.box(fx0, fx1, 0.16, 0.66, -0.38, 0.38, OCHRE, bevel=0.007)
        # 3 clerk-side (-Z) drawers with brass pulls
        for row in range(3):
            dy0 = 0.12 + row * 0.205
            dy1 = dy0 + 0.175
            b.box(x0 + 0.05, x1 - 0.05, dy0, dy1, -0.512, -0.485, OCHRE, bevel=0.006)
            b.box(cx - 0.07, cx + 0.07, dy0 + 0.075, dy0 + 0.102, -0.535, -0.508, BRASS, bevel=0.004)

    # Center shallow pencil drawer above kneehole
    b.box(-0.58, 0.58, 0.62, 0.75, -0.47, 0.38, WOOD, bevel=0.008)
    b.box(-0.52, 0.52, 0.64, 0.73, -0.495, -0.465, OCHRE, bevel=0.005)
    b.box(-0.06, 0.06, 0.672, 0.698, -0.518, -0.490, BRASS, bevel=0.004)

    # Panelled Modesty Front facing +Z (3 carved coffered panels + ochre plinth & trim)
    b.box(-1.14, 1.14, 0.0, 0.08, 0.38, 0.52, WOOD, bevel=0.012)
    b.box(-1.12, 1.12, 0.07, 0.135, 0.38, 0.505, OCHRE, bevel=0.010)
    b.box(-1.12, 1.12, 0.12, 0.75, 0.36, 0.495, WOOD, bevel=0.010)
    for px in (-0.72, 0.0, 0.72):
        b.panel(px, 0.435, 0.60, 0.46, 0.492, WOOD, OCHRE, border=0.042, depth=0.038)
    b.box(-1.06, 1.06, 0.685, 0.715, 0.492, 0.518, BRASS)

    # Overhanging Beveled Mahogany Desktop (exact X=2.40m, Z=1.15m) & leather blotter pad
    b.box(-1.20, 1.20, 0.745, 0.815, -0.575, 0.575, WOOD, bevel=0.014)
    b.box(-1.16, 1.16, 0.732, 0.758, -0.545, 0.545, OCHRE, bevel=0.008)
    b.box(-0.56, 0.56, 0.812, 0.824, -0.34, 0.30, OCHRE, bevel=0.004)

    # Open Docket Ledger (mahogany cover + splayed left/right cream-stone page blocks)
    b.box(-0.36, 0.26, 0.822, 0.838, -0.18, 0.24, WOOD, bevel=0.004)
    # Left & right open pages angled gently down into center binding crease
    b.extrude_xy([(-0.34, 0.836), (-0.06, 0.836), (-0.06, 0.854), (-0.19, 0.868), (-0.34, 0.860)],
                 -0.16, 0.22, PAPER)
    b.extrude_xy([(-0.04, 0.836), (0.24, 0.836), (0.24, 0.860), (0.09, 0.868), (-0.04, 0.854)],
                 -0.16, 0.22, PAPER)
    # Brass spine clasp & pen beside ledger
    b.box(-0.062, -0.038, 0.836, 0.856, -0.17, 0.23, BRASS)
    b.rod((0.30, 0.830, -0.08), (0.44, 0.832, 0.16), 0.008, BRASS, sides=6)

    # Stacked legal docket folios on left of desk
    b.box(-1.02, -0.66, 0.814, 0.842, -0.04, 0.32, WOOD, bevel=0.004)
    b.box(-1.00, -0.68, 0.840, 0.864, -0.02, 0.30, PAPER, bevel=0.004)
    b.box(-0.98, -0.70, 0.862, 0.884, 0.00, 0.28, WOOD, bevel=0.004)

    # Low Classic Brass Desk Lamp (reaches exact Y=0.960m) + brass inkwell
    lx, lz = 0.82, 0.18
    b.turn([(0.095, 0.815), (0.095, 0.835), (0.068, 0.852), (0.024, 0.866),
            (0.020, 0.922), (0.034, 0.935)], BRASS, center=(lx, 0.0, lz), sides=8)
    # Faceted brass horizontal desk lamp shade cowl peaking at Y=0.960m
    b.extrude_yz([(0.916, lz - 0.055), (0.916, lz + 0.055), (0.946, lz + 0.042),
                  (0.960, lz + 0.018), (0.960, lz - 0.018), (0.946, lz - 0.042)],
                 lx - 0.135, lx + 0.135, BRASS)
    b.turn([(0.034, 0.815), (0.036, 0.852), (0.020, 0.870)], BRASS, center=(0.48, 0.0, 0.28), sides=8)

    return b.export(out_dir)


def build_court_tiered_jury_box(out_dir):
    """Zone 4: 2-Row Raised Mahogany French Banc des Jures facing +Z.

    Local X=9.20m (6 bays @ 1.40m pitch + South entry stairs + North end wall),
    Local Z=3.40m (front balustrade, Row 1 deck Y=0.32m, Row 2 deck Y=0.72m, rear back wall),
    Local Y=1.75m. Placed at (+6.80, 0, +6.70) yaw=-90 deg -> World 3.40m(X) x 9.20m(Z) x 1.75m(Y).
    """
    b = FacetedBuilder("Court_TieredJuryBox")

    # 1. Raised Tiered Floor Decks (Row 1 top EXACT Y=0.320m, Row 2 top EXACT Y=0.720m)
    # Row 1 main platform (spans x in [-4.46, +4.48], z in [+0.20, +1.52])
    b.box(-4.46, 4.48, 0.0, 0.320, 0.20, 1.52, WOOD)
    b.box(-3.92, 4.48, 0.295, 0.320, 1.46, 1.54, OCHRE)
    # Row 2 raised platform (spans x in [-4.46, +4.48], z in [-1.58, +0.26])
    b.box(-4.46, 4.48, 0.0, 0.720, -1.58, 0.26, WOOD)
    b.box(-3.92, 4.48, 0.692, 0.720, 0.22, 0.28, OCHRE)

    # 2. South-End Tiered Wooden Entry Stairs (x in [-4.50, -3.90], climbing +Z -> -Z)
    # Step 1 (Y=0.16m) from courtroom floor into Row 1
    b.box(-4.50, -3.90, 0.0, 0.160, 1.24, 1.68, WOOD)
    b.box(-4.50, -3.90, 0.140, 0.165, 1.62, 1.70, OCHRE)
    # Step 2 (Row 1 landing Y=0.32m) already covered by platform + nosing
    b.box(-4.50, -3.90, 0.295, 0.320, 1.20, 1.28, OCHRE)
    # Step 3 (intermediate riser Y=0.52m from Row 1 up to Row 2)
    b.box(-4.50, -3.90, 0.320, 0.520, -0.10, 0.56, WOOD)
    b.box(-4.50, -3.90, 0.495, 0.525, 0.50, 0.58, OCHRE)
    # Step 4 nosing at Row 2 landing (Y=0.72m)
    b.box(-4.50, -3.90, 0.695, 0.720, -0.14, -0.06, OCHRE)
    # Stepped South stair cheek stringer & handrail (outer edge X=-4.60..-4.46)
    b.box(-4.60, -4.46, 0.0, 0.96, 1.14, 1.66, WOOD, bevel=0.012)
    b.box(-4.60, -4.46, 0.0, 1.26, -0.12, 1.18, WOOD, bevel=0.012)
    b.box(-4.60, -4.46, 0.0, 1.72, -1.70, -0.08, WOOD, bevel=0.012)
    # Stair cheek ochre top caps & brass newel finials
    b.box(-4.60, -4.44, 0.94, 1.00, 1.12, 1.68, OCHRE, bevel=0.008)
    b.box(-4.60, -4.44, 1.24, 1.30, -0.14, 1.18, OCHRE, bevel=0.008)
    b.box(-4.60, -4.44, 1.68, 1.750, -1.70, -0.08, OCHRE, bevel=0.010)
    b.turn([(0.036, 0.99), (0.048, 1.045), (0.022, 1.09)], BRASS, center=(-4.52, 0.0, 1.60), sides=8)

    # 3. Front Balustrade Wall & 6 Carved Coffered Panels (x in [-3.92, +4.60], z in [+1.44, +1.70])
    b.box(-3.92, 4.60, 0.0, 0.14, 1.44, 1.70, WOOD, bevel=0.014)
    b.box(-3.90, 4.56, 0.125, 0.21, 1.46, 1.67, OCHRE, bevel=0.012)
    b.box(-3.88, 4.54, 0.19, 1.18, 1.48, 1.64, WOOD, bevel=0.012)
    # 6 evenly spaced coffered front panels strictly within [-3.80, +4.30] (clean stair entry clearance)
    front_pilasters = [-3.80 + i * 1.35 for i in range(7)]
    for i in range(6):
        cx = 0.5 * (front_pilasters[i] + front_pilasters[i + 1])
        b.panel(cx, 0.685, 1.06, 0.72, 1.635, WOOD, OCHRE, border=0.056, depth=0.044)
    for px in front_pilasters:
        b.box(px - 0.055, px + 0.055, 0.20, 1.17, 1.60, 1.68, OCHRE, bevel=0.010)
    b.box(-3.82, 4.32, 1.09, 1.125, 1.635, 1.672, BRASS)
    bay_xs = (-3.50, -2.10, -0.70, 0.70, 2.10, 3.50)
    # Overhanging front writing rail / balustrade cap
    b.box(-3.92, 4.60, 1.16, 1.25, 1.36, 1.70, OCHRE, bevel=0.016)
    b.box(-3.88, 4.56, 1.235, 1.268, 1.39, 1.67, WOOD, bevel=0.008)
    # Front stair-entry newel finial
    b.turn([(0.038, 1.255), (0.050, 1.315), (0.020, 1.365)], BRASS, center=(-3.84, 0.0, 1.54), sides=8)

    # 4. Mid-Row Divider & Row 2 Front Writing Rail (between Row 1 backs and Row 2 knees)
    b.box(-3.92, 4.46, 0.320, 1.43, 0.30, 0.54, WOOD, bevel=0.012)
    b.box(-3.92, 4.46, 1.41, 1.49, 0.22, 0.58, OCHRE, bevel=0.014)
    b.box(-3.86, 4.40, 1.35, 1.385, 0.28, 0.315, BRASS)

    # 5. Twelve Clean Bench Seating Bays facing +Z (2 Rows x 6 Jurors at 1.40m pitch)
    divider_xs = (-3.90, -2.80, -1.40, 0.0, 1.40, 2.80, 4.22)
    for deck_y, seat_z in ((0.320, 0.90), (0.720, -0.50)):
        seat_top = deck_y + 0.450
        # Continuous beveled bench seat plank across all 6 bays
        b.box(-3.90, 4.26, seat_top - 0.055, seat_top, seat_z - 0.24, seat_z + 0.24, OCHRE, bevel=0.010)
        # Front modesty apron under bench seat
        b.box(-3.88, 4.24, deck_y, seat_top - 0.045, seat_z + 0.14, seat_z + 0.20, WOOD)
        # Gently raked mahogany backrest behind jurors
        b.extrude_yz([(seat_top - 0.02, seat_z - 0.25), (seat_top - 0.02, seat_z - 0.19),
                      (seat_top + 0.46, seat_z - 0.25), (seat_top + 0.46, seat_z - 0.32)],
                     -3.90, 4.26, WOOD)
        b.box(-3.90, 4.26, seat_top + 0.43, seat_top + 0.49, seat_z - 0.33, seat_z - 0.24, OCHRE, bevel=0.008)
        # 7 armrest stanchions cleanly separating each of the 6 juror bays
        for dx in divider_xs:
            b.box(dx - 0.042, dx + 0.042, deck_y, seat_top + 0.21, seat_z - 0.26, seat_z + 0.24, WOOD, bevel=0.008)
            b.box(dx - 0.052, dx + 0.052, seat_top + 0.19, seat_top + 0.24,
                  seat_z - 0.27, seat_z + 0.26, OCHRE, bevel=0.008)
            b.box(dx - 0.028, dx + 0.028, seat_top + 0.235, seat_top + 0.252,
                  seat_z - 0.18, seat_z + 0.18, BRASS)

    # 6. North End Enclosure Wall (x in [+4.34, +4.60], stepped to match front/mid/rear tiers)
    b.box(4.34, 4.60, 0.0, 1.25, 0.50, 1.70, WOOD, bevel=0.012)
    b.box(4.34, 4.60, 0.0, 1.49, -0.40, 0.56, WOOD, bevel=0.012)
    b.box(4.34, 4.60, 0.0, 1.72, -1.70, -0.36, WOOD, bevel=0.012)
    b.box(4.32, 4.60, 1.22, 1.27, 0.50, 1.70, OCHRE, bevel=0.008)
    b.box(4.32, 4.60, 1.46, 1.51, -0.40, 0.56, OCHRE, bevel=0.008)
    b.box(4.32, 4.60, 1.68, 1.750, -1.70, -0.36, OCHRE, bevel=0.010)

    # 7. Rear Mahogany Back Wall & Cornice Cap (z in [-1.70, -1.52], top EXACT Y=1.750m)
    b.box(-4.60, 4.60, 0.0, 1.695, -1.70, -1.52, WOOD, bevel=0.014)
    b.box(-4.60, 4.60, 1.675, 1.750, -1.70, -1.50, OCHRE, bevel=0.012)
    b.box(-4.44, 4.44, 1.56, 1.60, -1.525, -1.495, BRASS)
    for bx in bay_xs:
        b.panel(bx, 1.18, 1.06, 0.62, -1.525, WOOD, OCHRE, border=0.048, depth=0.032)

    return b.export(out_dir)


def build_court_witness_bar(out_dir):
    """Zone 4: Standalone Center Courtroom Barre des Temoins (2.20m x 0.55m x 1.08m)."""
    b = FacetedBuilder("Court_WitnessBar")

    # Heavy grounded base plinth beam + wide side stabilizer feet (exact X=2.20m, Z=0.55m)
    b.box(-1.10, 1.10, 0.0, 0.105, -0.17, 0.17, WOOD, bevel=0.014)
    for sx in (-1, 1):
        fx = sx * 0.94
        b.box(fx - 0.16, fx + 0.16, 0.0, 0.11, -0.275, 0.275, WOOD, bevel=0.014)
        b.box(fx - 0.125, fx + 0.125, 0.095, 0.17, -0.225, 0.225, OCHRE, bevel=0.012)
    b.box(-1.02, 1.02, 0.095, 0.165, -0.135, 0.135, OCHRE, bevel=0.012)

    # 2 Heavy Turned End Stanchions (X = ±0.94m) topped with Brass Finials at exact Y=1.080m
    for sx in (-1, 1):
        px = sx * 0.94
        # Square chamfered base pedestal
        b.box(px - 0.10, px + 0.10, 0.15, 0.34, -0.10, 0.10, WOOD, bevel=0.012)
        # Turned mahogany shaft
        b.turn([(0.072, 0.33), (0.056, 0.42), (0.078, 0.55), (0.066, 0.68),
                (0.052, 0.78), (0.070, 0.89)], WOOD, center=(px, 0.0, 0.0), sides=8)
        # Brass decorative rings around stanchion
        b.turn([(0.078, 0.35), (0.082, 0.38), (0.074, 0.40)], BRASS, center=(px, 0.0, 0.0), sides=8)
        b.turn([(0.072, 0.86), (0.078, 0.89), (0.072, 0.915)], BRASS, center=(px, 0.0, 0.0), sides=8)
        # Square capital supporting top rail
        b.box(px - 0.105, px + 0.105, 0.90, 0.995, -0.105, 0.105, OCHRE, bevel=0.012)
        # Turned brass ball finial peaking at exact Y=1.080m
        b.turn([(0.052, 0.99), (0.036, 1.012), (0.054, 1.040), (0.044, 1.066), (0.016, 1.080)],
               BRASS, center=(px, 0.0, 0.0), sides=8)

    # 7 Intermediate Turned Balusters with Brass Mid-Rings
    for i in range(7):
        bx = -0.66 + i * 0.22
        _add_baluster(b, bx, 0.0, 0.16, 0.92, radius=0.038, wood_mat=WOOD, collar_mat=OCHRE, sides=8)
        b.turn([(0.044, 0.51), (0.047, 0.54), (0.044, 0.57)], BRASS, center=(bx, 0.0, 0.0), sides=8)

    # Lower horizontal tie rail & Broad Molded Mahogany Top Grip Rail
    b.box(-0.90, 0.90, 0.165, 0.245, -0.065, 0.065, WOOD, bevel=0.008)
    b.box(-1.04, 1.04, 0.91, 0.985, -0.135, 0.135, WOOD, bevel=0.012)
    b.box(-1.06, 1.06, 0.965, 1.025, -0.145, 0.145, OCHRE, bevel=0.014)

    # Central Brass Plaque ("Barre des Temoins" plate framed on both +Z and -Z faces)
    b.box(-0.32, 0.32, 0.69, 0.89, -0.068, 0.068, WOOD, bevel=0.010)
    b.box(-0.27, 0.27, 0.725, 0.855, -0.084, 0.084, BRASS, bevel=0.006)
    for sx in (-1, 1):
        for sy in (0.745, 0.835):
            b.box(sx * 0.23 - 0.014, sx * 0.23 + 0.014, sy - 0.014, sy + 0.014, -0.094, 0.094, OCHRE)

    return b.export(out_dir)


def build_court_gallery_divider_rail(out_dir):
    """Zone 4: Classical French Public Gallery Mahogany Balustrade (7.60m x 0.28m x 1.04m)."""
    b = FacetedBuilder("Court_GalleryDividerRail")

    # Full-span stepped mahogany base plinth (exact X=7.60m, Z=0.28m) & ochre sill molding
    b.box(-3.80, 3.80, 0.0, 0.105, -0.140, 0.140, WOOD, bevel=0.014)
    b.box(-3.76, 3.76, 0.095, 0.165, -0.115, 0.115, OCHRE, bevel=0.010)

    # 4 Square Classical Newel Posts dividing the 7.60m rail into 3 symmetrical bays
    newel_xs = (-3.66, -1.22, 1.22, 3.66)
    for nx in newel_xs:
        b.box(nx - 0.115, nx + 0.115, 0.0, 0.22, -0.132, 0.132, WOOD, bevel=0.012)
        b.box(nx - 0.100, nx + 0.100, 0.20, 0.84, -0.112, 0.112, WOOD, bevel=0.010)
        # Decorative ochre vertical inset blocks on front & back of newel post
        b.box(nx - 0.062, nx + 0.062, 0.28, 0.76, -0.126, 0.126, OCHRE, bevel=0.008)
        # Stepped newel capital
        b.box(nx - 0.125, nx + 0.125, 0.825, 0.925, -0.135, 0.135, OCHRE, bevel=0.014)
        # Turned spherical mahogany/ochre ball finial reaching exact Y=1.040m
        b.turn([(0.056, 0.920), (0.042, 0.945), (0.068, 0.985), (0.056, 1.022), (0.022, 1.040)],
               WOOD, center=(nx, 0.0, 0.0), sides=8)

    # 21 Turned Classical Balusters (7 per bay across 3 bays)
    bays = ((-3.54, -1.34), (-1.10, 1.10), (1.34, 3.54))
    for x0, x1 in bays:
        count = 7
        step = (x1 - x0) / (count + 1)
        for i in range(1, count + 1):
            bx = x0 + i * step
            _add_baluster(b, bx, 0.0, 0.16, 0.84, radius=0.044, wood_mat=WOOD, collar_mat=OCHRE, sides=8)

    # Continuous Molded Handrail connecting all 4 newels cleanly
    b.box(-3.75, 3.75, 0.830, 0.895, -0.118, 0.118, WOOD, bevel=0.010)
    b.box(-3.77, 3.77, 0.875, 0.935, -0.132, 0.132, OCHRE, bevel=0.014)

    return b.export(out_dir)


def build_v3_courtroom(out_dir):
    """Export ONLY the 5 new V3 French Cour d'Assises architectural furniture FBXs."""
    return [
        build_court_three_seat_judge_bench(out_dir),
        build_court_clerk_desk(out_dir),
        build_court_tiered_jury_box(out_dir),
        build_court_witness_bar(out_dir),
        build_court_gallery_divider_rail(out_dir),
    ]


def build_all_courtroom(out_dir):
    return [
        build_court_coffered_ceiling_tile(out_dir),
        build_court_ceiling_fan(out_dir),
        build_court_judge_bench(out_dir),
        build_court_prosecutor_lectern(out_dir),
        build_court_gallery_bench(out_dir),
        build_court_defendant_dock(out_dir),
        build_court_tall_window_unit(out_dir),
        build_court_pilaster_wall_bay(out_dir),
        *build_v3_courtroom(out_dir),
    ]


if __name__ == "__main__":
    project_root = os.path.abspath(os.path.join(_SCRIPT_DIR, "..", ".."))
    out_dir = os.path.join(project_root, "Assets", "_Project", "Models", "Scenes")
    os.makedirs(out_dir, exist_ok=True)
    exported = build_v3_courtroom(out_dir)
    print(f"Exported {len(exported)} V3 Zone 4 courtroom FBXs to {out_dir}: {exported}")
