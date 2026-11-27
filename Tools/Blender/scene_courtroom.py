"""Marionette courtroom architecture and colonial wood furnishings."""

import math

from scene_common import FacetedBuilder, arch_profile, rectangular_ring

WOOD = "Mat_MahoganyWood"
OCHRE = "Mat_WarmOchre"
BRASS = "Mat_BrassGold"
RED = "Mat_TerracottaDark"
COBALT = "Mat_CobaltShutter"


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
    ]
