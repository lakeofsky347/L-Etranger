"""The sunlit Algiers arcade, ironwork, street furniture and harbor."""

import math
import os
import sys

_SCRIPT_DIR = os.path.dirname(os.path.abspath(__file__))
if _SCRIPT_DIR not in sys.path:
    sys.path.insert(0, _SCRIPT_DIR)

from scene_common import (
    CANONICAL_MATERIALS, FacetedBuilder, add_cup, add_lantern, arch_profile, b2u,
    chamfered_rectangle, rectangular_ring, reset_scene, u2b,
)

CREAM = "Mat_CreamStone"
CORAL = "Mat_CoralTerracotta"
TERRA_DARK = "Mat_TerracottaDark"
PLASTER = "Mat_WarmPlaster"
SAFFRON = "Mat_SaffronWall"
OCHRE = "Mat_WarmOchre"
WOOD = "Mat_MahoganyWood"
IRON = "Mat_WroughtIron"
BRASS = "Mat_BrassGold"
COBALT = "Mat_CobaltShutter"
TEAL = "Mat_TurquoiseShutter"
TILE_TEAL = "Mat_TurquoiseTile"
SEA_TEAL = "Mat_TurquoiseSea"
EMERALD = "Mat_PalmEmerald"
GLASS = "Mat_DeepOcean"
GLOW = "Accent_WindowGlow"
TRAM_RED = "Accent_TramRed"
TRAM_GOLD = "Accent_TramGold"


def _awning(b, x, y, z, width, cloth):
    """A continuous pitched canopy with seven woven stripes and a folded valance."""
    cross_section = [
        (y, z), (y-.39, 2.28), (y-.56, 2.28), (y-.56, 2.254),
        (y-.411, 2.254), (y-.028, z),
    ]
    n = len(cross_section)
    points = [(x-width/2 + width*i/7, py, pz)
              for i in range(8) for py, pz in cross_section]
    faces = [tuple(range(n))]
    materials = [cloth]
    for band in range(7):
        for i in range(n):
            j = (i+1) % n
            faces.append((band*n+i, band*n+j, (band+1)*n+j, (band+1)*n+i))
            materials.append(cloth if band % 2 == 0 else CREAM)
    faces.append(tuple(range(7*n, 8*n)))
    materials.append(cloth)
    b.add_mesh(points, faces, materials)


def _window(b, x, y, half_width, height, shutter):
    spring = y + height - .56
    glass = arch_profile(x,y,spring,half_width-.07,.48,8)
    margin = arch_profile(x,y,spring,half_width+.01,.56,8)
    outer = arch_profile(x,y,spring,half_width+.13,.67,8)
    b.extrude_xy(glass,1.350,1.385,GLASS)
    b.reveal(glass,margin,1.385,1.61,OCHRE)
    b.arch_band(margin,outer,1.583,1.67,CREAM)
    b.box(x-half_width-.18,x+half_width+.18,y-.115,y+.025,1.36,1.77,CREAM,bevel=.023)
    b.box(x-.025,x+.025,y,spring+.48,1.37,1.416,shutter)
    b.box(x-half_width+.07,x+half_width-.07,spring-.025,spring+.025,1.37,1.416,shutter)
    for side in (-1,1):
        hinge = x+side*(half_width+.016)
        end = hinge+side*.393
        panel = [(hinge,1.616),(end,1.815),(end+side*.028,1.772),(hinge,1.558)]
        b.extrude_xz(panel,y+.075,spring+.037,shutter)


def _railing(b, start, end, low, high, bays, *, diamonds=True):
    x0, z0 = start
    x1, z1 = end

    def point(t, y):
        return (x0+(x1-x0)*t, y, z0+(z1-z0)*t)

    for y, radius in ((low+.12,.019),(high,.032)):
        b.rod(point(0,y),point(1,y),radius,IRON,sides=4)
    for i in range(bays+1):
        t = i/bays
        b.rod(point(t,low),point(t,high),.024 if i in (0,bays) else .013,IRON,sides=4)
    if diamonds:
        for i in range(0,bays,3):
            t0, t1 = (i+.10)/bays, min((i+1.90)/bays,1)
            mid = (high+low)/2 + .04
            center = (t0+t1)/2
            outline = [point(t0,mid), point(center,mid+.135),
                       point(t1,mid), point(center,mid-.135)]
            for p, q in zip(outline, outline[1:]+outline[:1]):
                b.rod(p,q,.010,IRON,sides=4)


def build_algiers_facade_arcade_unit(out_dir):
    b = FacetedBuilder("Algiers_FacadeArcadeUnit")
    edges = (-4.60,-1.54,1.54,4.60)
    for index, (left,right) in enumerate(zip(edges,edges[1:])):
        x = (left+right)/2
        base = (CORAL,SAFFRON,SAFFRON)[index]
        top = (CORAL,SAFFRON,"Mat_WarmPlaster")[index]
        shutter = (COBALT,TEAL,TEAL)[index]
        b.box(left,right,0,4.20,-1.6,.38,base)
        arcade = arch_profile(x,0,2.45,.94,.93)
        masonry = arch_profile(x,0,2.45,1.08,1.06)
        b.arch_spandrel(masonry,left,right,4.20,.38,1.593,base)
        b.arch_band(arcade,masonry,.375,1.674,CREAM if index != 1 else OCHRE)
        door = arch_profile(x,.10,2.31,.73,.61,8)
        b.extrude_xy(door,.361,.443,GLASS)
        b.box(x-.715,x+.715,.02,.116,.39,.80,CREAM,bevel=.011)
        b.box(x-.021,x+.021,.11,2.906,.412,.467,shutter)
        b.box(x-.73,x+.73,2.282,2.330,.412,.467,shutter)
        b.box(left,right,4.20,8.83,-1.60,1.35,top)

        # Plaster fills around the carved upper opening instead of covering its glass.
        y = 5.08 if index == 1 else 5.35
        height = 2.73 if index == 1 else 2.50
        spring = y+height-.56
        mouth = arch_profile(x,y,spring,.72,.67,8)
        b.box(left,right,4.20,y,1.35,1.60,top)
        b.arch_spandrel(mouth,left,right,8.83,1.35,1.60,top)
        _window(b,x,y,.59,height,shutter)

    # Upper awnings are on the flanking rooms and leave the center balcony door clear.
    _awning(b,-3.07,3.49,1.60,2.29,COBALT)
    _awning(b,3.07,3.49,1.60,2.29,TEAL)
    _awning(b,3.07,8.25,1.61,2.02,TEAL)
    b.box(-4.60,4.60,4.07,4.29,1.56,1.80,CREAM,bevel=.028)
    b.box(-4.62,4.62,8.75,8.92,-1.61,1.79,CREAM,bevel=.030)
    b.box(-4.74,4.74,8.90,9.14,-1.62,1.93,"Mat_TerracottaDark",bevel=.106)
    b.box(-4.60,4.60,9.10,9.40,-1.59,1.65,CORAL,bevel=.034)

    # One shallow Juliet guard. The Unity balcony is a separate, much deeper module.
    b.box(-1.08,1.08,4.70,4.92,1.58,2.28,CREAM,bevel=.030)
    _railing(b,(-1.025,2.21),(1.025,2.21),4.92,5.81,12)
    return b.export(out_dir)


def build_algiers_overhanging_balcony(out_dir):
    b = FacetedBuilder("Algiers_OverhangingBalcony")
    b.box(-3.56,3.56,0,.24,0,2.1,CREAM,bevel=.041)
    for x in (-2.92,-1.46,0,1.46,2.92):
        b.extrude_yz([(-.015,0),(.042,0),(.042,1.89),(-.148,1.76),
                      (-.323,1.02),(-.64,.25),(-.64,0)],x-.13,x+.13,CREAM)
    left, right, front = -3.47,3.47,2.037
    _railing(b,(left,front),(right,front),.24,1.365,38)
    for x in (left,right):
        _railing(b,(x,.07),(x,front),.24,1.365,11)
        b.turn([(.050,1.338),(.043,1.398),(.022,1.435)],IRON,(x,0,front))
    return b.export(out_dir)


def build_algiers_streetcar(out_dir):
    b = FacetedBuilder("Algiers_Streetcar")
    red, gold = "Accent_TramRed", "Accent_TramGold"

    def car_ring(y, width, length):
        return rectangular_ring(width,length,y,corner=.26)

    b.loft([car_ring(y,w,d) for y,w,d in ((.22,1.91,5.45),(.37,2.15,5.73),
                                           (.93,2.16,5.78),(1.01,2.19,5.8))],
           [IRON,IRON,red,gold,gold])
    b.loft([car_ring(1.005,2.165,5.746),car_ring(2.33,2.165,5.746)],GLASS)
    for side in (-1,1):
        x0,x1 = sorted((side*1.067,side*1.107))
        b.box(x0,x1,1.006,1.245,-2.63,2.63,gold)
        b.box(x0,x1,2.227,2.439,-2.63,2.63,gold)
        for z in (-2.61,-1.86,-1.12,-.37,.37,1.12,1.86,2.61):
            b.box(x0,x1,1.22,2.26,z-.046,z+.046,gold)
        for z in (-1.73,1.73):
            b.turn([(.324,side*0-.10),(.328,.10)],IRON,(side*.89,.328,z),sides=12,axis="x")
            b.turn([(.168,-.012),(.168,.012)],"Mat_Gunmetal",(side*.996,.328,z),sides=10,axis="x")

    for side in (-1,1):
        near, far = sorted((side*2.865,side*2.907))
        b.box(-.807,.807,1.00,1.30,near,far,gold)
        b.box(-.807,.807,2.219,2.42,near,far,gold)
        for x in (-.785,-.263,.263,.785):
            b.box(x-.030,x+.030,1.26,2.27,near,far,gold)
        for sign in (-1,1):
            xa, xb = sorted((sign*.785,sign*1.078))
            b.extrude_xz([(sign*.785,side*2.893),(sign*1.078,side*2.632),
                          (sign*1.038,side*2.613),(sign*.765,side*2.854)],1.005,2.416,gold)
        b.turn([(.125,side*2.881),(.108,side*2.974)],BRASS,(0,.719,0),sides=10,axis="z")
        b.turn([(.085,side*2.963),(.079,side*3.005)],"Accent_WindowGlow",(0,.719,0),sides=10,axis="z")

    b.loft([car_ring(y,w,d) for y,w,d in ((2.366,2.16,5.79),(2.426,2.26,5.87),
                                          (2.51,2.12,5.76),(2.629,1.53,5.34))],
           [red,red,gold,CREAM,CREAM])
    b.box(-.46,.46,2.60,2.744,-1.95,1.95,red,bevel=.031)
    b.box(-.445,.445,2.737,2.79,-1.98,1.98,gold,bevel=.017)

    # 1940s diamond-frame pantograph rising to exact overhead contact wire height y = 3.850m
    b.box(-.34, .34, 2.785, 2.845, -.46, .46, IRON, bevel=.010)
    for sx in (-.26, .26):
        for sz in (-.34, .34):
            b.turn([(.032, 2.785), (.026, 2.860)], BRASS, (sx, 0, sz), sides=6)
        # Lower diamond struts -> mid-knuckle (y = 3.34m, z = ±0.72m)
        b.rod((sx, 2.845, -.34), (sx, 3.340, -.72), .018, IRON, sides=6)
        b.rod((sx, 2.845,  .34), (sx, 3.340,  .72), .018, IRON, sides=6)
        # Upper diamond struts -> collector pivot (y = 3.810m, z = 0)
        b.rod((sx, 3.340, -.72), (sx, 3.810, 0.0), .016, IRON, sides=6)
        b.rod((sx, 3.340,  .72), (sx, 3.810, 0.0), .016, IRON, sides=6)
    # Cross-bracing at mid-knuckles
    b.rod((-.26, 3.340, -.72), (.26, 3.340, -.72), .014, IRON, sides=6)
    b.rod((-.26, 3.340,  .72), (.26, 3.340,  .72), .014, IRON, sides=6)
    # Top collector bow & brass contact shoe aligned to exact y = 3.850m (zero air gap with Algiers_CatenaryArch!)
    b.box(-.46, .46, 3.806, 3.844, -.052, .052, IRON, bevel=.006)
    b.box(-.42, .42, 3.840, 3.850, -.024, .024, BRASS)
    for sx in (-1, 1):
        b.rod((sx*.45, 3.828, 0.0), (sx*.58, 3.740, 0.0), .014, IRON, sides=6)
    return b.export(out_dir)


def build_algiers_palm_tree(out_dir):
    b = FacetedBuilder("Algiers_PalmTree")
    trunk = "Mat_PalmTrunk"
    leaves = "Mat_PalmEmerald"
    stations = [(-.24,0,-.13,.213),(-.23,.20,-.13,.162),(-.20,1.12,-.10,.141),
                (-.12,2.25,-.065,.139),(.01,3.42,.02,.128),(.17,4.54,.12,.111),
                (.29,5.46,.18,.129),(.27,5.69,.18,.185)]
    rings = [[(x+r*math.cos(math.tau*i/7),y,z+r*math.sin(math.tau*i/7)) for i in range(7)]
             for x,y,z,r in stations]
    b.loft(rings,trunk)
    b.turn([(.14,5.43),(.26,5.67),(.153,5.89)],trunk,(.27,0,.18),sides=7)

    def frond(a, length, y, arch, tip, width):
        forward = (math.cos(a), math.sin(a))
        transverse = (-forward[1],forward[0])
        sections = [(0,y,.065),(.26,y+.67*arch,.29*width),(.51,y+arch,.50*width),
                    (.71,y+.84*arch,.44*width),(.88,y+.36*arch,.27*width),
                    (1,y+tip,.014)]
        blade = []
        for t, level, w in sections:
            x = .27+length*t*forward[0]
            z = .18+length*t*forward[1]
            sag = min(.15,w*.42)
            blade.append([(x+w*transverse[0],level-sag,z+w*transverse[1]),
                          (x,level,z),(x-w*transverse[0],level-sag,z-w*transverse[1]),
                          (x,level-min(.08,w*.8),z)])
        b.loft(blade,leaves,triangulate=True)

    outer = [(0,2.225),(31,2.42),(67,2.40),(100,2.34),(138,2.52),
             (180,2.525),(222,2.35),(270,2.371),(311,2.32),(340,2.20)]
    for i, (angle,length) in enumerate(outer):
        frond(math.radians(angle),length,5.60,.29+(i%3)*.105,-.70+(i%4)*.10,.76)
    for angle,length,y,arch in ((20,1.58,5.79,.70),(106,1.72,5.815,.962),
                                (183,1.62,5.81,.83),(253,1.74,5.77,.88),
                                (322,1.64,5.82,.79)):
        frond(math.radians(angle),length,y,arch,.58,.61)
    return b.export(out_dir)


def build_algiers_bistro_set(out_dir):
    b = FacetedBuilder("Algiers_BistroSet")
    b.turn([(.429,.700),(.476,.725),(.476,.754),(.453,.760)],OCHRE,sides=16)
    b.turn([(.100,.033),(.096,.083),(.037,.22),(.028,.69),(.110,.709)],IRON)
    for i in range(3):
        a = math.pi/6 + i*math.tau/3
        x,z = math.cos(a),math.sin(a)
        b.rod((x*.286,.019,z*.286),(x*.045,.15,z*.045),.021,IRON,sides=4)
    add_cup(b,-.170,.757,.123,.032,CREAM)
    add_cup(b,.166,.757,-.111,.032,CREAM)
    b.turn([(.038,.756),(.050,.781),(.051,.881),(.036,.914),(.025,.936)],BRASS,(.11,0,.145))
    b.turn([(.025,.929),(.032,.946),(.014,.98)],BRASS,(.11,0,.145))

    x = .744
    b.turn([(.221,.417),(.237,.438),(.228,.46)],WOOD,(x,0,-.12),sides=12)
    for dx in (-1,1):
        for dz in (-1,1):
            b.loft([rectangular_ring(.041,.044,0,x+dx*.17,-.12+dz*.184,.006),
                    rectangular_ring(.047,.049,.444,x+dx*.13,-.12+dz*.148,.006)],WOOD)
        b.loft([rectangular_ring(.048,.052,.416,x+dx*.143,-.28,.006),
                rectangular_ring(.045,.046,.959,x+dx*.160,-.323,.006)],WOOD)
    b.box(.573,.914,.845,.98,-.369,-.31,OCHRE,bevel=.016)
    b.box(.59,.899,.672,.713,-.333,-.289,WOOD,bevel=.009)
    return b.export(out_dir)


def build_algiers_sailboat(out_dir):
    b = FacetedBuilder("Algiers_Sailboat")
    hull = [(-.40,-1.79),(.40,-1.79),(.72,-1.10),(.765,.24),(.48,1.22),
            (.061,1.933),(-.061,1.933),(-.48,1.22),(-.765,.24),(-.72,-1.10)]
    b.loft([[(x*s,y,z*sz) for x,z in hull] for s,sz,y in
            ((.43,.82,0),(.80,.95,.33),(1,1,.587),(.983,.985,.637))],
           [CORAL,CORAL,COBALT,CREAM,WOOD])
    b.box(-.076,.076,.59,.72,-2.15,-1.76,WOOD,bevel=.014)
    b.rod((0,.61,-.10),(0,3.971,-.10),.036,WOOD,tip=.020)
    b.turn([(.028,3.946),(.017,3.993)],BRASS,(0,0,-.1))
    b.rod((0,3.953,-.13),(.035,1.08,1.62),.021,WOOD,tip=.013)
    b.rod((0,1.03,-1.71),(.035,1.08,1.62),.024,WOOD,tip=.012)
    # Camber ridge within a single closed sail, with a single coloured foot.
    sail = [(0,3.922,-.125),(.058,2.64,.62),(.064,1.18,1.55),
            (.048,1.139,-1.635),(.017,2.22,-.96),(.252,1.91,-.17)]
    points = sail + [(x-.018,y,z) for x,y,z in sail]
    faces = [(i,(i+1)%5,5) for i in range(5)]
    faces += [(i+6,11,(i+1)%5+6) for i in range(5)]
    faces += [(i,i+6,(i+1)%5+6,(i+1)%5) for i in range(5)]
    b.add_mesh(points,faces,[CREAM,CREAM,SAFFRON,CREAM,CREAM]*2+[CREAM]*5)
    b.rod((-.624,.63,.20),(0,3.89,-.10),.009,WOOD,sides=4)
    return b.export(out_dir)


def build_algiers_street_lamp(out_dir):
    b = FacetedBuilder("Algiers_StreetLamp")
    b.turn([(.24,0),(.24,.033),(.141,.061),(.098,.117),(.064,.29),(.049,.37)],IRON)
    b.turn([(.049,.32),(.043,.67),(.034,3.46),(.031,4.10)],IRON)
    b.rod((0,3.76,0),(0,4.135,.22),.027,IRON,tip=.023)
    b.rod((0,4.135,.22),(0,4.16,.67),.024,IRON,tip=.019)
    b.turn([(.070,4.04),(.046,4.14),(.025,4.292),(.011,4.4)],IRON)
    add_lantern(b,0,.641,3.59,4.165,.146,cap_material=BRASS)
    return b.export(out_dir)


def build_algiers_catenary_arch(out_dir):
    b = FacetedBuilder("Algiers_CatenaryArch")
    # Twin fluted wrought-iron poles at x = ±6.955 with brass finials
    for x in (-6.955, 6.955):
        b.turn([(.105, 0), (.105, .082), (.074, .118), (.053, .33), (.047, 5.45)],
               IRON, (x, 0, 0), aspect=.32/.105)
        b.turn([(.060, 5.38), (.070, 5.45), (.027, 5.58)], BRASS, (x, 0, 0))

    # Upper catenary messenger cable arching smoothly across street
    upper_pts = [
        (-6.955, 5.26, 0), (-4.6, 4.92, 0), (-2.6, 4.74, 0),
        (0, 4.66, 0), (2.6, 4.74, 0), (4.6, 4.92, 0), (6.955, 5.26, 0),
    ]
    for p, q in zip(upper_pts, upper_pts[1:]):
        b.rod(p, q, .014, IRON, sides=4)

    # Lower horizontal steady span wire anchored to poles and aligned at exact y = 3.850m over tram lanes
    lower_pts = [
        (-6.955, 4.05, 0), (-2.60, 3.850, 0), (2.60, 3.850, 0), (6.955, 4.05, 0),
    ]
    for p, q in zip(lower_pts, lower_pts[1:]):
        b.rod(p, q, .012, IRON, sides=4)

    # Vertical droppers + brass insulator frogs + longitudinal overhead contact wire at EXACT y = 3.850m
    # (Arch S at z=103.5 & Arch N at z=111.5 -> ±4.3m wire spans continuously over tram at x=-2.6, z=110.5!)
    for x in (-2.60, 2.60):
        b.rod((x, 4.74, 0), (x, 3.850, 0), .011, IRON, sides=4)
        b.turn([(.034, 3.852), (.038, 3.890), (.024, 3.930)], BRASS, (x, 0, 0), sides=6)
        b.rod((x, 3.850, -4.30), (x, 3.850, 4.30), .014, IRON, sides=4)
    return b.export(out_dir)


def _striped_canopy(b, x0, x1, y_back, y_front, z_back, z_front, valance_h, stripes, cloth_a, cloth_b, thickness=0.032):
    """Flexible closed pitched striped awning facing +Z with folded valance."""
    cross_section = [
        (y_back, z_back),
        (y_front, z_front),
        (y_front - valance_h, z_front),
        (y_front - valance_h, z_front - thickness),
        (y_front - thickness * 1.15, z_front - thickness),
        (y_back - thickness, z_back),
    ]
    n = len(cross_section)
    width = x1 - x0
    points = [
        (x0 + width * i / stripes, py, pz)
        for i in range(stripes + 1)
        for py, pz in cross_section
    ]
    faces = [tuple(range(n))]
    materials = [cloth_a]
    for band in range(stripes):
        mat = cloth_a if band % 2 == 0 else cloth_b
        for i in range(n):
            j = (i + 1) % n
            faces.append((band * n + i, band * n + j, (band + 1) * n + j, (band + 1) * n + i))
            materials.append(mat)
    faces.append(tuple(range(stripes * n, (stripes + 1) * n)))
    materials.append(cloth_a if (stripes - 1) % 2 == 0 else cloth_b)
    b.add_mesh(points, faces, materials)


def _sloped_railing(b, x, z0, y0, z1, y1, height, posts, *, diamonds=True):
    """Wrought-iron sloped balustrade running from (x, y0, z0) up to (x, y1, z1)."""
    def pt(t, dy):
        return (x, y0 + (y1 - y0) * t + dy, z0 + (z1 - z0) * t)

    b.rod(pt(0.0, 0.14), pt(1.0, 0.14), 0.018, IRON, sides=4)
    b.rod(pt(0.0, height), pt(1.0, height), 0.030, IRON, sides=4)
    for i in range(posts + 1):
        t = i / posts
        rad = 0.026 if i in (0, posts) else 0.013
        b.rod(pt(t, 0.0), pt(t, height), rad, IRON, sides=4)
    if diamonds:
        for i in range(0, posts, 3):
            t0 = (i + 0.15) / posts
            t1 = min((i + 1.85) / posts, 1.0)
            tc = 0.5 * (t0 + t1)
            mid_h = 0.52 * height + 0.04
            outline = [pt(t0, mid_h), pt(tc, mid_h + 0.14), pt(t1, mid_h), pt(tc, mid_h - 0.14)]
            for p, q in zip(outline, outline[1:] + outline[:1]):
                b.rod(p, q, 0.010, IRON, sides=4)


def _bollard(b, x, y, z, scale=1.0):
    """Heavy Mediterranean harbor cast-iron mooring bollard with brass cap."""
    s = scale
    b.box(x - 0.24 * s, x + 0.24 * s, y, y + 0.08 * s, z - 0.24 * s, z + 0.24 * s, IRON, bevel=0.02 * s)
    b.turn([
        (0.16 * s, 0.08 * s),
        (0.13 * s, 0.18 * s),
        (0.12 * s, 0.44 * s),
        (0.18 * s, 0.52 * s),
        (0.17 * s, 0.59 * s),
        (0.10 * s, 0.62 * s),
    ], IRON, (x, y, z), sides=10)
    b.turn([(0.08 * s, 0.61 * s), (0.04 * s, 0.65 * s)], BRASS, (x, y, z), sides=8)
    b.rod((x - 0.22 * s, y + 0.40 * s, z), (x + 0.22 * s, y + 0.40 * s, z), 0.032 * s, IRON, sides=6)


def _crate(b, cx, y0, cz, w, h, d, body_mat, trim_mat):
    """Wooden Mediterranean shipping/produce crate with bevelled corner battens."""
    x0, x1 = cx - w / 2, cx + w / 2
    z0, z1 = cz - d / 2, cz + d / 2
    b.box(x0 + 0.02, x1 - 0.02, y0 + 0.02, y0 + h - 0.02, z0 + 0.02, z1 - 0.02, body_mat)
    bt = 0.045
    # Horizontal top/bottom rails
    for ry in (y0, y0 + h - bt):
        b.box(x0, x1, ry, ry + bt, z0, z0 + bt, trim_mat)
        b.box(x0, x1, ry, ry + bt, z1 - bt, z1, trim_mat)
        b.box(x0, x0 + bt, ry, ry + bt, z0, z1, trim_mat)
        b.box(x1 - bt, x1, ry, ry + bt, z0, z1, trim_mat)
    # Vertical corner posts
    for sx in (x0, x1 - bt):
        for sz in (z0, z1 - bt):
            b.box(sx, sx + bt, y0, y0 + h, sz, sz + bt, trim_mat)


def build_algiers_exterior_staircase(out_dir):
    """French-Mediterranean cream-stone exterior staircase rising y=0.00m -> exact y=4.350m
    with upper corridor landing (y=4.350m, width 3.20m, depth 2.20m).
    24 risers @ 0.18125m, 23 treads @ 0.320m (slope = 29.53 deg, CharacterController-friendly).
    """
    b = FacetedBuilder("Algiers_ExteriorStaircase")
    num_risers = 24
    landing_y = 4.350
    riser = landing_y / num_risers          # 0.18125m
    tread = 0.320                           # 29.53 deg comfortable climb
    stair_half_w = 0.90                     # 1.80m clear walkable stair width
    stringer_w = 0.16                       # 2.12m outer stair width
    run_len = (num_risers - 1) * tread      # 7.360m (z = 0.00 -> 7.36m)
    land_z0 = run_len                       # 7.360m
    land_z1 = run_len + 2.20                # 9.560m (2.20m deep landing)
    land_half_w = 1.60                      # 3.20m wide upper corridor landing

    # 1. Stepped cream-stone treads (solid masonry blocks with subtle ochre nosing strips)
    for i in range(num_risers - 1):
        y_top = (i + 1) * riser
        y_bot = max(0.0, y_top - 0.42)
        z0 = i * tread
        z1 = (i + 1) * tread + 0.04  # overlap into next riser for watertight collider
        b.box(-stair_half_w, stair_half_w, y_bot, y_top, z0, z1, CREAM)
        b.box(-stair_half_w, stair_half_w, y_top - 0.032, y_top, z0 - 0.015, z0 + 0.045, OCHRE, bevel=0.006)

    # 2. Stepped solid plaster/stone under-stair support structure with side arches
    b.extrude_yz([
        (0.0, 0.0),
        (riser, 0.0),
        (landing_y - 0.18, run_len),
        (0.0, run_len),
    ], -stair_half_w - stringer_w, stair_half_w + stringer_w, PLASTER)

    # Flanking masonry stringer cheek walls rising cleanly along the stair
    for side in (-1, 1):
        xa, xb = sorted((side * stair_half_w, side * (stair_half_w + stringer_w)))
        b.extrude_yz([
            (0.0, -0.04),
            (0.28, -0.04),
            (landing_y + 0.06, run_len),
            (landing_y - 0.24, run_len),
            (0.0, 0.10),
        ], xa, xb, CREAM)
        # Decorative arched courtyard niche relief panels along outer stair wall
        for nz, nh in ((3.95, 1.55), (5.85, 2.35)):
            outer_x = side * (stair_half_w + stringer_w)
            px0, px1 = sorted((outer_x, outer_x + side * 0.055))
            b.box(px0, px1, 0.10, nh, nz - 0.62, nz + 0.62, OCHRE, bevel=0.018)

    # 3. Upper corridor landing slab at EXACT y = 4.350m (width 3.20m, depth 2.20m)
    b.box(-land_half_w, land_half_w, landing_y - 0.28, landing_y, land_z0, land_z1, CREAM, bevel=0.025)
    # Recessed decorative floor border trim flush at y = 4.350m
    b.box(-land_half_w + 0.04, land_half_w - 0.04, landing_y - 0.34, landing_y - 0.24,
          land_z0 + 0.04, land_z1 - 0.04, OCHRE, bevel=0.015)

    # 4. Heavy Mediterranean stone support piers & arched beam beneath upper landing
    for sx in (-1.42, 1.42):
        for sz in (land_z0 + 0.18, land_z1 - 0.18):
            b.box(sx - 0.18, sx + 0.18, 0.0, 0.22, sz - 0.18, sz + 0.18, OCHRE, bevel=0.025)
            b.box(sx - 0.14, sx + 0.14, 0.22, landing_y - 0.42, sz - 0.14, sz + 0.14, CREAM)
            b.box(sx - 0.19, sx + 0.19, landing_y - 0.44, landing_y - 0.26, sz - 0.19, sz + 0.19, OCHRE, bevel=0.025)
    # Front/back lintel beams tying piers
    b.box(-1.42, 1.42, landing_y - 0.48, landing_y - 0.26, land_z1 - 0.30, land_z1 - 0.06, CREAM)
    b.box(-1.42, 1.42, landing_y - 0.48, landing_y - 0.26, land_z0 + 0.06, land_z0 + 0.30, CREAM)

    # 5. Wrought-iron railings along stair flanks + landing back & front returns (leaves ±X landing edges OPEN for corridor/balcony flow!)
    rail_x = stair_half_w + stringer_w * 0.5  # ±0.98m
    for side in (-1, 1):
        _sloped_railing(b, side * rail_x, 0.06, 0.20, land_z0 + 0.04, landing_y, 1.00, 21, diamonds=True)
        # Bottom & top stair newel finials
        b.turn([(0.048, 1.18), (0.056, 1.24), (0.026, 1.30)], BRASS, (side * rail_x, 0.0, 0.06))
        b.turn([(0.048, landing_y + 0.98), (0.056, landing_y + 1.04), (0.026, landing_y + 1.10)],
               BRASS, (side * rail_x, 0.0, land_z0 + 0.04))

    # Landing rear balustrade (z = land_z1 - 0.08) + short front overhang guards (leaving ±X open!)
    back_z = land_z1 - 0.08
    front_z = land_z0 + 0.06
    _railing(b, (-land_half_w + 0.08, back_z), (land_half_w - 0.08, back_z), landing_y, landing_y + 1.02, 18)
    _railing(b, (-land_half_w + 0.08, front_z), (-rail_x, front_z), landing_y, landing_y + 1.02, 4, diamonds=False)
    _railing(b, (rail_x, front_z), (land_half_w - 0.08, front_z), landing_y, landing_y + 1.02, 4, diamonds=False)
    for sx in (-land_half_w + 0.08, land_half_w - 0.08):
        for sz in (front_z, back_z):
            b.turn([(0.046, landing_y + 1.00), (0.054, landing_y + 1.06), (0.024, landing_y + 1.12)],
                   BRASS, (sx, 0.0, sz))

    return b.export(out_dir)


def build_algiers_tram_bus_stop(out_dir):
    """1940s Belcourt wrought-iron arched tram & suburban bus shelter (~4.4m W x 1.8m D x 3.1m H)
    with cast-iron slatted bench, slatted vaulted canopy, and enamel route sign post.
    """
    b = FacetedBuilder("Algiers_TramBusStop")

    # 1. Cream-stone stepped sidewalk platform
    b.box(-2.22, 2.22, 0.0, 0.12, -0.90, 0.90, CREAM, bevel=0.022)

    # 2. Fluted cast-iron shelter columns & decorative arched brackets
    rear_z, front_z = -0.74, 0.58
    for x in (-2.00, 0.0, 2.00):
        b.turn([(0.095, 0.12), (0.095, 0.18), (0.065, 0.28), (0.042, 0.52), (0.036, 2.56)],
               IRON, (x, 0.0, rear_z), sides=8)
        b.turn([(0.056, 2.48), (0.064, 2.56), (0.042, 2.60)], BRASS, (x, 0.0, rear_z), sides=8)
    for x in (-2.00, 2.00):
        b.turn([(0.095, 0.12), (0.095, 0.18), (0.065, 0.28), (0.042, 0.52), (0.036, 2.56)],
               IRON, (x, 0.0, front_z), sides=8)
        b.turn([(0.056, 2.48), (0.064, 2.56), (0.042, 2.60)], BRASS, (x, 0.0, front_z), sides=8)
        # Side diagonal wrought-iron bracing struts
        b.rod((x, 2.15, rear_z), (x, 2.54, rear_z + 0.42), 0.018, IRON, sides=4)
        b.rod((x, 2.15, front_z), (x, 2.54, front_z - 0.42), 0.018, IRON, sides=4)
        b.rod((x, 2.54, rear_z), (x, 2.54, front_z), 0.028, IRON, sides=4)

    # 3. Rear windbreak: terracotta wainscoting + iron-mullioned glass bays + brass timetable case
    b.box(-1.98, 1.98, 0.12, 0.96, rear_z - 0.05, rear_z + 0.05, CORAL, bevel=0.015)
    b.box(-2.02, 2.02, 0.94, 1.02, rear_z - 0.07, rear_z + 0.07, CREAM, bevel=0.012)
    b.box(-1.96, 1.96, 1.02, 2.46, rear_z - 0.018, rear_z + 0.018, GLASS)
    # Iron vertical mullions & upper transom bar
    for mx in (-1.33, -0.66, 0.66, 1.33):
        b.box(mx - 0.02, mx + 0.02, 1.02, 2.48, rear_z - 0.035, rear_z + 0.035, IRON)
    b.box(-2.00, 2.00, 2.44, 2.54, rear_z - 0.045, rear_z + 0.045, IRON)
    # Framed Belcourt / Plage de Masson bus timetable board on center rear panel
    b.panel(0.0, 1.66, 0.92, 0.72, rear_z + 0.04, PLASTER, BRASS, border=0.042, depth=0.030)

    # 4. Arched slatted canopy (barrel-vaulted profile spanning z = -0.92..+0.92, x = -2.22..+2.22)
    arch_z_segs = 10
    arch_inner = []
    arch_outer = []
    for i in range(arch_z_segs + 1):
        ang = math.pi * i / arch_z_segs
        pz = -0.92 * math.cos(ang)
        py = 2.56 + 0.44 * math.sin(ang)
        arch_inner.append((py - 0.055, pz * 0.96))
        arch_outer.append((py, pz))
    # Build continuous arched slatted canopy shell across 12 X-bays
    n_arc = len(arch_outer)
    slats = 12
    for s in range(slats):
        xa = -2.20 + 4.40 * s / slats
        xb = -2.20 + 4.40 * (s + 1) / slats
        mat = TEAL if s % 2 == 0 else CREAM
        for i in range(n_arc - 1):
            y0i, z0i = arch_inner[i]
            y1i, z1i = arch_inner[i + 1]
            y0o, z0o = arch_outer[i]
            y1o, z1o = arch_outer[i + 1]
            b.extrude_yz([(y0i, z0i), (y1i, z1i), (y1o, z1o), (y0o, z0o)], xa, xb, mat)
    # Exposed wrought-iron arched roof ribs & scalloped eaves trim
    for rx in (-2.18, -1.10, 0.0, 1.10, 2.18):
        for i in range(n_arc - 1):
            y0o, z0o = arch_outer[i]
            y1o, z1o = arch_outer[i + 1]
            b.rod((rx, y0o + 0.02, z0o), (rx, y1o + 0.02, z1o), 0.022, IRON, sides=4)
    # Brass roof ridge cresting & front fascia trim
    b.box(-2.22, 2.22, 3.00, 3.08, -0.04, 0.04, BRASS, bevel=0.010)
    b.box(-2.22, 2.22, 2.46, 2.58, 0.86, 0.94, IRON, bevel=0.012)
    b.box(-2.22, 2.22, 2.46, 2.58, -0.94, -0.86, IRON, bevel=0.012)

    # 5. Cast-iron & mahogany slatted waiting bench (seat y = 0.46m)
    for bx in (-1.30, 0.0, 1.30):
        b.box(bx - 0.035, bx + 0.035, 0.12, 0.44, -0.54, -0.08, IRON)
        b.rod((bx, 0.42, -0.54), (bx, 0.92, -0.64), 0.022, IRON, sides=4)
        if bx != 0.0:
            b.rod((bx, 0.44, -0.10), (bx, 0.66, -0.14), 0.020, IRON, sides=4)
            b.rod((bx, 0.66, -0.14), (bx, 0.66, -0.58), 0.020, IRON, sides=4)
    for sz in (-0.48, -0.35, -0.22, -0.10):
        b.box(-1.46, 1.46, 0.43, 0.47, sz - 0.042, sz + 0.042, WOOD, bevel=0.008)
    for sy, sz in ((0.58, -0.57), (0.72, -0.60), (0.86, -0.63)):
        b.box(-1.46, 1.46, sy - 0.042, sy + 0.042, sz - 0.02, sz + 0.02, WOOD, bevel=0.006)

    # 6. Enamel tram/bus stop sign post on right front (+X, +Z)
    px, pz = 2.18, 0.68
    b.turn([(0.10, 0.0), (0.085, 0.16), (0.044, 0.34), (0.032, 3.04)], IRON, (px, 0.0, pz), sides=8)
    b.turn([(0.048, 3.02), (0.056, 3.07), (0.020, 3.14)], BRASS, (px, 0.0, pz), sides=8)
    # Double-sided octagonal enamel sign disc ("ARRÊT / TRAMWAY")
    b.turn([(0.24, -0.028), (0.24, 0.028)], TRAM_RED, (px, 2.74, pz), sides=8, axis="z")
    b.turn([(0.17, -0.036), (0.17, 0.036)], TRAM_GOLD, (px, 2.74, pz), sides=8, axis="z")
    b.turn([(0.11, -0.042), (0.11, 0.042)], CREAM, (px, 2.74, pz), sides=8, axis="z")

    return b.export(out_dir)


def build_algiers_newsstand_kiosk(out_dir):
    """1940s French corner newsstand kiosk (~2.2m wide, ~3.34m tall) — octagonal dark-iron
    & cobalt-shutter pavilion with brass finial spire and tiered newspaper racks.
    """
    b = FacetedBuilder("Algiers_NewsstandKiosk")

    # 1. Stepped octagonal cream-stone plinth
    b.turn([(1.16, 0.0), (1.16, 0.12), (1.08, 0.18)], CREAM, sides=8)

    # 2. Lower panelled cobalt-shutter octagonal body & dark-iron corner pilasters
    b.turn([(0.98, 0.18), (0.98, 1.00)], COBALT, sides=8)
    b.turn([(1.06, 0.98), (1.08, 1.04), (1.04, 1.08)], BRASS, sides=8)

    # 8 wrought-iron corner columns rising from plinth to cornice
    for i in range(8):
        ang = math.tau * i / 8.0 + math.pi / 8.0
        cx, cz = 0.96 * math.cos(ang), 0.96 * math.sin(ang)
        b.turn([(0.052, 0.18), (0.042, 0.42), (0.038, 2.26), (0.054, 2.30)], IRON, (cx, 0.0, cz), sides=6)

    # 3. Upper kiosk core (warm lit interior + glazed front serving counter + side poster panels)
    b.turn([(0.82, 1.08), (0.82, 2.22)], GLOW, sides=8)
    # Solid rear & side cobalt/terracotta poster display panels (leaving front +Z serving window open)
    for i in range(8):
        ang = math.tau * i / 8.0
        nx, nz = math.cos(ang), math.sin(ang)
        if nz > 0.65:
            # Front serving opening: add mahogany serving counter shelf & brass frame
            b.box(-0.52, 0.52, 1.04, 1.12, 0.86, 1.18, WOOD, bevel=0.015)
            b.box(-0.48, 0.48, 2.08, 2.24, 0.86, 0.96, IRON)
            continue
        # Side/back display panels & folded newspaper/magazine racks
        px, pz = 0.90 * nx, 0.90 * nz
        tx, tz = -nz, nx
        panel_mat = (CORAL, SAFFRON, CREAM, COBALT, OCHRE)[i % 5]
        w_half = 0.30
        pts = [
            (px - tx * w_half, 1.18, pz - tz * w_half),
            (px + tx * w_half, 1.18, pz + tz * w_half),
            (px + tx * w_half, 2.08, pz + tz * w_half),
            (px - tx * w_half, 2.08, pz - tz * w_half),
        ]
        # Solid extruded panel thickness outward
        pts_out = [(x + nx * 0.05, y, z + nz * 0.05) for x, y, z in pts]
        b.loft([pts, pts_out], panel_mat)

    # 4. Tiered front & side slanted newspaper racks filled with folded cream/coral newspapers
    for sx in (-0.82, 0.82):
        b.box(sx - 0.16, sx + 0.16, 0.20, 0.94, 0.68, 0.98, IRON, bevel=0.012)
        for tier in range(3):
            ty = 0.34 + tier * 0.22
            tz = 0.96 - tier * 0.06
            mat = CREAM if tier % 2 == 0 else SAFFRON
            b.box(sx - 0.13, sx + 0.13, ty, ty + 0.16, tz, tz + 0.07, mat, bevel=0.008)
    # Front lower counter news stack
    b.box(-0.44, -0.06, 1.12, 1.24, 0.92, 1.12, CREAM, bevel=0.008)
    b.box(0.06, 0.44, 1.12, 1.20, 0.92, 1.12, CORAL, bevel=0.008)

    # 5. Scalloped eaves, frieze band, flared Parisian dome-pagoda roof & tall brass finial spire
    b.turn([(1.04, 2.22), (1.18, 2.28), (1.20, 2.38), (1.06, 2.44)], IRON, sides=8)
    b.turn([(1.12, 2.30), (1.12, 2.38)], BRASS, sides=8)
    b.turn([
        (1.10, 2.42),
        (0.92, 2.62),
        (0.66, 2.82),
        (0.32, 2.98),
        (0.14, 3.04),
    ], TEAL, sides=8)
    # Dark-iron roof hip ribs
    for i in range(8):
        ang = math.tau * i / 8.0 + math.pi / 8.0
        cx, cz = math.cos(ang), math.sin(ang)
        b.rod((1.12 * cx, 2.42, 1.12 * cz), (0.14 * cx, 3.04, 0.14 * cz), 0.022, IRON, sides=4)
    # Brass finial spire peaking at y = 3.34m
    b.turn([
        (0.15, 3.02), (0.11, 3.08), (0.13, 3.14), (0.07, 3.20), (0.04, 3.28), (0.015, 3.34),
    ], BRASS, sides=8)

    return b.export(out_dir)


def build_algiers_cinema_facade(out_dir):
    """1930s Art-Deco Cinéma Fernandel street facade (exact width=9.20m, height=9.40m
    matching Algiers_FacadeArcadeUnit!) with stepped grand entrance, illuminated geometric
    marquee canopy, twin recessed lit movie poster showcases, and central ticket kiosk.
    """
    b = FacetedBuilder("Algiers_CinemaFacade")

    # 1. Main facade solid backing block (x in [-4.60, +4.60], z in [-1.60, +1.35], y in [0.0, 9.10])
    b.box(-4.60, 4.60, 0.0, 8.95, -1.60, 0.35, PLASTER)
    # Left & right lower masonry wings framing the deep stepped grand lobby entrance
    b.box(-4.60, -2.18, 0.0, 4.50, 0.35, 1.60, CREAM)
    b.box(2.18, 4.60, 0.0, 4.50, 0.35, 1.60, CREAM)
    # Lower terracotta base dado plinth
    b.box(-4.60, -2.16, 0.0, 0.85, 1.56, 1.68, TERRA_DARK, bevel=0.020)
    b.box(2.16, 4.60, 0.0, 0.85, 1.56, 1.68, TERRA_DARK, bevel=0.020)

    # 2. Stepped grand entrance (2 cream-stone steps + recessed glazed lobby doors + central ticket kiosk)
    b.box(-2.22, 2.22, 0.0, 0.14, 0.35, 2.25, CREAM, bevel=0.015)
    b.box(-2.14, 2.14, 0.14, 0.28, 0.35, 1.88, OCHRE, bevel=0.015)
    # Recessed lobby entrance glazed double doors left & right of kiosk
    b.box(-2.12, 2.12, 0.28, 3.55, 0.35, 0.50, GLASS)
    for dx in (-1.52, -0.92, 0.92, 1.52):
        b.box(dx - 0.04, dx + 0.04, 0.28, 3.52, 0.46, 0.56, WOOD)
    for dy in (0.28, 1.65, 2.78, 3.46):
        b.box(-2.14, 2.14, dy, dy + 0.08, 0.46, 0.56, BRASS)
    # Glowing lobby interior header transom
    b.box(-2.06, 2.06, 2.86, 3.44, 0.44, 0.52, GLOW)

    # Central Art-Deco octagonal ticket kiosk (at x=0, z=1.42)
    b.turn([(0.64, 0.28), (0.64, 1.18), (0.68, 1.24)], CORAL, (0.0, 0.0, 1.42), sides=8)
    b.turn([(0.68, 1.22), (0.68, 1.28)], BRASS, (0.0, 0.0, 1.42), sides=8)
    b.turn([(0.56, 1.28), (0.56, 2.28)], GLOW, (0.0, 0.0, 1.42), sides=8)
    for i in range(8):
        ang = math.tau * i / 8.0 + math.pi / 8.0
        kx, kz = 0.58 * math.cos(ang), 1.42 + 0.58 * math.sin(ang)
        b.rod((kx, 1.26, kz), (kx, 2.32, kz), 0.024, BRASS, sides=4)
    b.turn([(0.66, 2.28), (0.60, 2.42), (0.42, 2.54), (0.16, 2.62)], BRASS, (0.0, 0.0, 1.42), sides=8)

    # 3. Twin recessed illuminated movie poster showcases left (-3.38) & right (+3.38)
    for side, poster_mat in ((-1, CORAL), (1, COBALT)):
        px = side * 3.38
        # Outer stepped brass Art-Deco frame
        b.box(px - 0.88, px + 0.88, 0.92, 2.94, 1.56, 1.72, BRASS, bevel=0.025)
        # Backlit warm glow surround
        b.box(px - 0.74, px + 0.74, 1.06, 2.80, 1.66, 1.74, GLOW)
        # Stylized faceted movie poster sheet inside showcase
        b.box(px - 0.58, px + 0.58, 1.20, 2.66, 1.73, 1.77, poster_mat)
        b.box(px - 0.44, px + 0.44, 1.38, 2.22, 1.76, 1.79, SAFFRON)
        b.box(px - 0.44, px + 0.44, 2.34, 2.54, 1.76, 1.79, CREAM)

    # 4. Bold geometric Art-Deco illuminated marquee canopy (y = 3.55..4.62m, projecting to z = +3.45m!)
    marquee_outer = [
        (-4.20, 1.55), (4.20, 1.55), (4.20, 2.85), (3.45, 3.45),
        (-3.45, 3.45), (-4.20, 2.85),
    ]
    marquee_mid = [
        (-4.10, 1.56), (4.10, 1.56), (4.10, 2.82), (3.38, 3.38),
        (-3.38, 3.38), (-4.10, 2.82),
    ]
    # Lower coral fascia, central illuminated signboard strip, upper brass stepped crown
    b.extrude_xz(marquee_outer, 3.56, 3.74, CORAL)
    b.extrude_xz(marquee_mid, 3.74, 4.34, GLOW)
    b.extrude_xz(marquee_outer, 4.34, 4.52, CORAL)
    b.extrude_xz([
        (-3.65, 1.58), (3.65, 1.58), (3.65, 2.75), (3.00, 3.24),
        (-3.00, 3.24), (-3.65, 2.75),
    ], 4.52, 4.66, BRASS)
    # Recessed glowing soffit grid under marquee
    b.box(-3.20, 3.20, 3.52, 3.58, 1.72, 3.12, GLOW)
    # Vertical Art-Deco brass rib dividers across marquee letter-board
    for mx in (-3.25, -2.15, -1.05, 1.05, 2.15, 3.25):
        b.box(mx - 0.04, mx + 0.04, 3.70, 4.38, 3.34, 3.46, BRASS)
    # Twin diagonal wrought-iron suspension tie-rods holding marquee to upper facade
    for sx in (-3.35, 3.35):
        b.rod((sx, 4.58, 3.10), (sx, 6.25, 1.62), 0.032, IRON, sides=6)
        b.turn([(0.07, 1.56), (0.07, 1.68)], BRASS, (sx, 6.25, 0.0), sides=8, axis="z")

    # 5. Upper 1930s Art-Deco fluted facade (y = 4.50..9.40m)
    b.box(-4.60, 4.60, 4.50, 8.85, 0.35, 1.58, CREAM)
    # 6 bold fluted vertical Art-Deco pilasters
    for px in (-4.38, -2.55, -0.96, 0.96, 2.55, 4.38):
        b.box(px - 0.22, px + 0.22, 4.52, 8.95, 1.54, 1.82, OCHRE, bevel=0.025)
        b.box(px - 0.07, px + 0.07, 4.66, 8.85, 1.78, 1.88, BRASS)
    # 3 tall narrow recessed Art-Deco vertical glowing window slots between pilasters
    for wx in (-1.75, 0.0, 1.75):
        b.box(wx - 0.42, wx + 0.42, 5.10, 8.15, 1.54, 1.68, TERRA_DARK, bevel=0.020)
        b.box(wx - 0.30, wx + 0.30, 5.22, 8.03, 1.64, 1.70, GLOW)
        for gy in (5.92, 6.62, 7.32):
            b.box(wx - 0.32, wx + 0.32, gy - 0.035, gy + 0.035, 1.68, 1.73, BRASS)
    # Flanking geometric Art-Deco sunburst relief medallions on outer upper bays
    for sx in (-3.46, 3.46):
        b.box(sx - 0.56, sx + 0.56, 5.40, 7.80, 1.56, 1.68, CORAL, bevel=0.025)
        b.box(sx - 0.36, sx + 0.36, 5.64, 7.56, 1.66, 1.74, SAFFRON, bevel=0.020)
        b.box(sx - 0.14, sx + 0.14, 5.88, 7.32, 1.72, 1.79, BRASS)

    # 6. Dramatic stepped Art-Deco parapet crown peaking at EXACT y = 9.40m
    b.box(-4.60, 4.60, 8.82, 9.04, -1.60, 1.88, TERRA_DARK, bevel=0.035)
    b.box(-3.60, 3.60, 9.02, 9.22, -1.55, 1.84, CORAL, bevel=0.030)
    b.box(-1.85, 1.85, 9.20, 9.40, -1.50, 1.82, BRASS, bevel=0.028)

    return b.export(out_dir)


def build_algiers_bathing_jetty_raft(out_dir):
    """Port bathing jetty with timber plank deck at exact y=0.550m, stone descent steps to y=0.00m,
    wooden pilings down to y=-1.20m, iron bollards, and 2 colorful striped changing cabanas.
    """
    b = FacetedBuilder("Algiers_BathingJettyRaft")
    deck_y = 0.550

    # 1. Shoreward quay stone descent steps (z = -0.96 -> 0.00m, rising 0.00 -> 0.550m)
    for idx in range(3):
        sy = (idx + 1) * (deck_y / 3.0)
        sz0 = -0.96 + idx * 0.32
        b.box(-2.40, 2.40, 0.0, sy, sz0, sz0 + 0.34, CREAM, bevel=0.015)

    # 2. Timber cross-bearers & longitudinal stringers (y = 0.24..0.45m)
    # Wide shore cabana platform: x in [-2.80, +2.80], z in [0.00, 4.40]
    # Narrower seaward pier tongue: x in [-1.80, +1.80], z in [4.40, 10.40]
    for sx in (-2.55, -1.55, 0.0, 1.55, 2.55):
        z_end = 10.35 if abs(sx) <= 1.60 else 4.35
        b.box(sx - 0.11, sx + 0.11, 0.24, 0.45, 0.05, z_end, WOOD)
    for bz in (0.30, 1.65, 3.00, 4.30):
        b.box(-2.78, 2.78, 0.22, 0.43, bz - 0.11, bz + 0.11, WOOD)
    for bz in (5.80, 7.30, 8.80, 10.25):
        b.box(-1.78, 1.78, 0.22, 0.43, bz - 0.11, bz + 0.11, WOOD)

    # 3. Faceted timber plank deck with top at EXACT y = 0.550m
    plank_pitch = 0.32
    plank_gap = 0.02
    z_cursor = 0.0
    p_idx = 0
    while z_cursor < 10.40 - 1e-4:
        z_next = min(10.40, z_cursor + plank_pitch)
        half_w = 2.80 if z_cursor < 4.40 else 1.80
        mat = OCHRE if p_idx % 3 == 0 else WOOD
        b.box(-half_w, half_w, 0.45, deck_y, z_cursor + plank_gap * 0.5, z_next - plank_gap * 0.5, mat, bevel=0.010)
        z_cursor = z_next
        p_idx += 1
    # Side timber edge curbs along seaward tongue
    for side in (-1, 1):
        xa, xb = sorted((side * 1.68, side * 1.82))
        b.box(xa, xb, deck_y - 0.02, deck_y + 0.09, 4.40, 10.40, CREAM, bevel=0.014)

    # 4. Submerged wooden pilings plunging down to EXACT y = -1.20m + diagonal timber braces
    piling_coords = [
        (-2.55, 0.45), (2.55, 0.45), (-2.55, 2.40), (2.55, 2.40), (-2.55, 4.20), (2.55, 4.20),
        (-1.55, 4.45), (1.55, 4.45), (-1.55, 6.40), (1.55, 6.40),
        (-1.55, 8.35), (1.55, 8.35), (-1.55, 10.15), (1.55, 10.15),
    ]
    for px, pz in piling_coords:
        top_p = deck_y + 0.55 if pz > 4.30 and abs(px) > 1.4 else deck_y - 0.02
        b.turn([(0.16, -1.20), (0.15, top_p)], WOOD, (px, 0.0, pz), sides=8)
        if top_p > deck_y:
            b.turn([(0.165, top_p - 0.04), (0.165, top_p + 0.02), (0.08, top_p + 0.06)],
                   BRASS, (px, 0.0, pz), sides=8)
    for bz in (2.40, 6.40, 8.35, 10.15):
        hw = 2.55 if bz < 4.3 else 1.55
        b.rod((-hw, -0.85, bz), (hw, 0.25, bz), 0.055, WOOD, sides=6)
        b.rod((hw, -0.85, bz), (-hw, 0.25, bz), 0.055, WOOD, sides=6)

    # 5. Seaward water-descent stone/timber bathing steps (z = 10.40..11.30m, stepping 0.55m -> 0.00m)
    for idx in range(3):
        sy = deck_y - (idx + 1) * (deck_y / 3.0)
        sz0 = 10.40 + idx * 0.30
        b.box(-1.10, 1.10, -0.40, max(0.0, sy + 0.001), sz0, sz0 + 0.32, CREAM, bevel=0.014)
    # Brass swim handrail descending to the water
    for sx in (-1.04, 1.04):
        b.rod((sx, deck_y, 10.32), (sx, deck_y + 0.82, 10.32), 0.024, BRASS, sides=6)
        b.rod((sx, deck_y + 0.82, 10.32), (sx, 0.52, 11.20), 0.024, BRASS, sides=6)
        b.rod((sx, 0.52, 11.20), (sx, -0.35, 11.20), 0.024, BRASS, sides=6)

    # 6. Four cast-iron mooring bollards along the pier
    for bx, bz in ((-1.56, 5.55), (1.56, 5.55), (-1.56, 9.45), (1.56, 9.45)):
        _bollard(b, bx, deck_y, bz, scale=0.72)

    # 7. Two colorful striped Mediterranean changing cabanas (left Cobalt/Cream, right Coral/Cream)
    for side, stripe_mat in ((-1, COBALT), (1, CORAL)):
        cx = side * 1.96
        cz = 2.25
        cw, cd, ch = 1.44, 1.72, 2.25
        x0, x1 = cx - cw / 2, cx + cw / 2
        z0, z1 = cz - cd / 2, cz + cd / 2
        # Striped vertical facade boards around perimeter
        n_strips = 6
        for k in range(n_strips):
            smat = stripe_mat if k % 2 == 0 else CREAM
            # Front & back walls along X
            xa = x0 + cw * k / n_strips
            xb = x0 + cw * (k + 1) / n_strips
            b.box(xa, xb, deck_y, deck_y + ch, z0, z0 + 0.09, smat)
            b.box(xa, xb, deck_y, deck_y + ch, z1 - 0.09, z1, smat)
            # Outer side wall along Z
            za = z0 + cd * k / n_strips
            zb = z0 + cd * (k + 1) / n_strips
            ox0, ox1 = (x0, x0 + 0.09) if side < 0 else (x1 - 0.09, x1)
            b.box(ox0, ox1, deck_y, deck_y + ch, za, zb, smat)
        # Inner walkway-facing wall with louvered mahogany changing door
        ix0, ix1 = (x1 - 0.09, x1) if side < 0 else (x0, x0 + 0.09)
        b.box(ix0, ix1, deck_y, deck_y + ch, z0, cz - 0.42, CREAM)
        b.box(ix0, ix1, deck_y, deck_y + ch, cz + 0.42, z1, CREAM)
        b.box(ix0, ix1, deck_y + 1.92, deck_y + ch, cz - 0.42, cz + 0.42, stripe_mat)
        # Louvered door recessed slightly + brass knob
        dx0, dx1 = (x1 - 0.13, x1 - 0.03) if side < 0 else (x0 + 0.03, x0 + 0.13)
        b.box(dx0, dx1, deck_y + 0.04, deck_y + 1.90, cz - 0.39, cz + 0.39, WOOD, bevel=0.012)
        kx = x1 + 0.01 if side < 0 else x0 - 0.01
        b.turn([(0.032, -0.02), (0.032, 0.02)], BRASS, (kx, deck_y + 0.96, cz + 0.26), sides=8, axis="x")
        # Pitched gabled roof overhanging the cabana
        roof_profile = [
            (x0 - 0.14, deck_y + ch - 0.04),
            (cx, deck_y + ch + 0.56),
            (x1 + 0.14, deck_y + ch - 0.04),
            (x1 + 0.14, deck_y + ch - 0.14),
            (cx, deck_y + ch + 0.44),
            (x0 - 0.14, deck_y + ch - 0.14),
        ]
        b.extrude_xy(roof_profile, z0 - 0.16, z1 + 0.16, CREAM)
        b.box(cx - 0.06, cx + 0.06, deck_y + ch + 0.52, deck_y + ch + 0.62, z0 - 0.18, z1 + 0.18, stripe_mat)

    return b.export(out_dir)


def build_algiers_bathing_raft(out_dir):
    """Floating weathered-wood & barrel-buoy Mediterranean bathing raft (3.4m x 3.4m,
    deck at exact y=0.180m, brass ladder cleats) for Marie's canonical reunion.
    """
    b = FacetedBuilder("Algiers_BathingRaft")
    half = 1.70
    deck_y = 0.180

    # 1. Submerged twin pontoon float barrels on left & right (y = -0.34..+0.06m) with wrought-iron hoops
    for bx in (-1.22, 1.22):
        for bz in (-0.82, 0.82):
            b.turn([
                (0.18, -0.66), (0.23, -0.52), (0.25, 0.0), (0.23, 0.52), (0.18, 0.66),
            ], TERRA_DARK, (bx, -0.14, bz), sides=10, axis="z")
            for hz in (-0.42, 0.0, 0.42):
                b.turn([(0.258, hz - 0.025), (0.258, hz + 0.025)], IRON, (bx, -0.14, bz), sides=10, axis="z")

    # 2. Timber under-frame beams & gunwale perimeter
    for bx in (-1.52, -0.52, 0.52, 1.52):
        b.box(bx - 0.08, bx + 0.08, 0.02, 0.11, -1.62, 1.62, WOOD)
    for bz in (-1.52, 0.0, 1.52):
        b.box(-1.62, 1.62, 0.02, 0.11, bz - 0.08, bz + 0.08, WOOD)

    # 3. Weathered timber plank deck with top at EXACT y = 0.180m (3.40m x 3.40m)
    n_planks = 12
    step = (2.0 * half) / n_planks
    for i in range(n_planks):
        z0 = -half + i * step + 0.008
        z1 = -half + (i + 1) * step - 0.008
        mat = OCHRE if i % 2 == 0 else WOOD
        b.box(-half, half, 0.11, deck_y, z0, z1, mat, bevel=0.008)

    # Sun-bleached corner bumper blocks
    for sx in (-1, 1):
        for sz in (-1, 1):
            xa, xb = sorted((sx * 1.48, sx * 1.72))
            za, zb = sorted((sz * 1.48, sz * 1.72))
            b.box(xa, xb, 0.08, deck_y + 0.015, za, zb, CREAM, bevel=0.014)

    # 4. Four brass corner mooring cleats on deck
    for sx in (-1.40, 1.40):
        for sz in (-1.40, 1.40):
            b.box(sx - 0.06, sx + 0.06, deck_y, deck_y + 0.035, sz - 0.04, sz + 0.04, BRASS)
            b.box(sx - 0.13, sx + 0.13, deck_y + 0.035, deck_y + 0.072, sz - 0.025, sz + 0.025, BRASS, bevel=0.006)

    # 5. Brass boarding swim ladder descending from +Z edge (y = +0.52m grab rails down to y = -0.60m)
    for lx in (-0.28, 0.28):
        b.rod((lx, deck_y, 1.44), (lx, deck_y + 0.34, 1.44), 0.020, BRASS, sides=6)
        b.rod((lx, deck_y + 0.34, 1.44), (lx, deck_y + 0.34, 1.76), 0.020, BRASS, sides=6)
        b.rod((lx, deck_y + 0.34, 1.76), (lx, -0.62, 1.76), 0.020, BRASS, sides=6)
    for ry in (-0.48, -0.22, 0.04):
        b.box(-0.28, 0.28, ry - 0.018, ry + 0.018, 1.72, 1.80, WOOD, bevel=0.005)

    # 6. Folded striped Mediterranean beach towel on deck corner (subtle story detail)
    b.box(-1.24, -0.58, deck_y, deck_y + 0.035, -1.16, -0.68, COBALT, bevel=0.008)
    b.box(-1.12, -0.70, deck_y + 0.005, deck_y + 0.040, -1.14, -0.70, CREAM, bevel=0.006)

    return b.export(out_dir)


def build_algiers_harbor_crane_pier(out_dir):
    """1940s dockside wrought-iron cargo crane (pedestal, winch house, angled lattice boom ~7.6m,
    hanging brass hook) over stacked wooden shipping crates and heavy harbor bollards.
    """
    b = FacetedBuilder("Algiers_HarborCranePier")

    # 1. Cream-stone & iron dockside crane plinth
    b.box(-1.62, 1.62, 0.0, 0.36, -1.62, 1.62, CREAM, bevel=0.035)
    b.box(-1.46, 1.46, 0.36, 0.48, -1.46, 1.46, IRON, bevel=0.020)

    # 2. Flared lattice portal pedestal (y = 0.48..2.46m) + circular turntable ring
    bot_c = [(-1.32, 0.48, -1.32), (1.32, 0.48, -1.32), (1.32, 0.48, 1.32), (-1.32, 0.48, 1.32)]
    top_c = [(-0.78, 2.46, -0.78), (0.78, 2.46, -0.78), (0.78, 2.46, 0.78), (-0.78, 2.46, 0.78)]
    for p, q in zip(bot_c, top_c):
        b.rod(p, q, 0.095, IRON, sides=6)
    for i in range(4):
        j = (i + 1) % 4
        b.rod(bot_c[i], top_c[j], 0.042, IRON, sides=4)
        b.rod(bot_c[j], top_c[i], 0.042, IRON, sides=4)
        b.rod(top_c[i], top_c[j], 0.065, IRON, sides=4)
    # Slewing turntable ring & brass gear teeth band
    b.turn([(0.98, 2.42), (0.98, 2.62)], IRON, sides=12)
    b.turn([(1.02, 2.48), (1.02, 2.56)], BRASS, sides=12)

    # 3. Rotating winch house / operator cab (y = 2.62..4.15m)
    b.box(-0.96, 0.96, 2.62, 4.10, -1.36, 0.86, IRON, bevel=0.030)
    b.box(-1.02, 1.02, 4.06, 4.22, -1.42, 0.94, TERRA_DARK, bevel=0.025)
    # Rear heavy cast-iron counterweight & brass nameplate band
    b.box(-0.88, 0.88, 2.74, 3.68, -1.78, -1.34, IRON, bevel=0.035)
    b.box(-0.76, 0.76, 3.12, 3.36, -1.82, -1.74, BRASS)
    # Glazed front & side operator cab windows
    b.box(-0.72, 0.72, 3.20, 3.92, 0.84, 0.90, GLASS)
    for sx in (-1, 1):
        xa, xb = sorted((sx * 0.94, sx * 1.00))
        b.box(xa, xb, 3.20, 3.92, -0.05, 0.72, GLASS)
    # A-frame top gantry mast (rising to y = 5.05m)
    for sx in (-0.54, 0.54):
        b.rod((sx, 4.16, -0.82), (sx * 0.65, 5.05, -0.15), 0.055, IRON, sides=4)
        b.rod((sx, 4.16, 0.62), (sx * 0.65, 5.05, -0.15), 0.055, IRON, sides=4)
    b.rod((-0.38, 5.05, -0.15), (0.38, 5.05, -0.15), 0.055, BRASS, sides=6)

    # 4. Angled lattice jib boom rising to height y = 7.62m at z = +4.45m
    boom_base = [
        (-0.42, 2.95, 0.72), (0.42, 2.95, 0.72),
        (0.42, 3.55, 0.50), (-0.42, 3.55, 0.50),
    ]
    boom_tip = [
        (-0.18, 7.36, 4.46), (0.18, 7.36, 4.46),
        (0.18, 7.64, 4.30), (-0.18, 7.64, 4.30),
    ]
    for p, q in zip(boom_base, boom_tip):
        b.rod(p, q, 0.044, IRON, sides=4)
    # Zigzag lattice bracing along 6 boom bays
    n_bays = 6
    def lerp_pt(a, b_pt, t):
        return (a[0] + (b_pt[0] - a[0]) * t, a[1] + (b_pt[1] - a[1]) * t, a[2] + (b_pt[2] - a[2]) * t)

    for k in range(n_bays):
        t0, t1 = k / n_bays, (k + 1) / n_bays
        r0 = [lerp_pt(boom_base[i], boom_tip[i], t0) for i in range(4)]
        r1 = [lerp_pt(boom_base[i], boom_tip[i], t1) for i in range(4)]
        for i in range(4):
            j = (i + 1) % 4
            b.rod(r1[i], r1[j], 0.024, IRON, sides=4)
            b.rod(r0[i], r1[j], 0.020, IRON, sides=4)

    # Top pulley sheave & twin suspension cables from gantry mast to boom tip
    b.turn([(0.22, -0.06), (0.22, 0.06)], BRASS, (0.0, 7.50, 4.42), sides=10, axis="x")
    for sx in (-1, 1):
        b.rod((sx * 0.34, 5.05, -0.15), (sx * 0.18, 7.62, 4.30), 0.020, IRON, sides=4)

    # 5. Hanging hoist cable, weighted pulley block & curved brass cargo hook
    b.rod((0.0, 7.45, 4.45), (0.0, 4.18, 4.45), 0.018, IRON, sides=6)
    b.box(-0.14, 0.14, 3.86, 4.22, 4.33, 4.57, IRON, bevel=0.024)
    b.turn([(0.055, 3.74), (0.045, 3.88)], BRASS, (0.0, 0.0, 4.45), sides=6)
    # Curved faceted brass cargo hook (C-hook from y=3.76 down to 3.44)
    hook_pts = [
        (0.0, 3.76, 4.45),
        (0.0, 3.64, 4.54),
        (0.0, 3.48, 4.52),
        (0.0, 3.44, 4.38),
        (0.0, 3.55, 4.29),
    ]
    for p, q in zip(hook_pts, hook_pts[1:]):
        b.rod(p, q, 0.036, BRASS, sides=6)

    # 6. Stacked wooden shipping crates alongside the crane base
    _crate(b, 2.55, 0.0, 0.10, 1.15, 0.92, 1.05, OCHRE, WOOD)
    _crate(b, 2.85, 0.0, -1.02, 0.96, 0.86, 0.92, WOOD, OCHRE)
    _crate(b, 2.66, 0.92, -0.25, 0.84, 0.72, 0.82, OCHRE, WOOD)

    # 7. Two heavy harbor mooring bollards on front pier edge
    _bollard(b, -2.25, 0.0, 1.95, scale=0.95)
    _bollard(b, 2.25, 0.0, 2.20, scale=0.95)

    return b.export(out_dir)


def build_algiers_alley_arch_bridge(out_dir):
    """Old-town Casbah narrow-alley flying stone arch bridge (clear span = 5.20m,
    clear passage height ~3.85-4.10m, total height = 7.20m) with overhead strung clothesline,
    colorful faceted hanging laundry cloths, stepped side curbs, and mounted wall kerosene lantern.
    """
    b = FacetedBuilder("Algiers_AlleyArchBridge")

    half_span = 2.60       # exact 5.20m clear span between piers
    outer_x = 3.95         # flanking Casbah stone abutment piers
    pier_z = 1.35          # pier depth z in [-1.35, +1.35]

    # 1. Flanking Casbah masonry piers (x in [-3.95, -2.60] and [+2.60, +3.95])
    for side in (-1, 1):
        xa, xb = sorted((side * half_span, side * outer_x))
        b.box(xa, xb, 0.0, 7.04, -pier_z, pier_z, PLASTER)
        # Cream-stone lower rusticated pier plinth
        b.box(xa - 0.04, xb + 0.04, 0.0, 1.10, -pier_z - 0.04, pier_z + 0.04, CREAM, bevel=0.020)
        # Stepped side curbs inside alley edges (leaving 4.36m clear cobbled walkway)
        cx0, cx1 = sorted((side * (half_span - 0.42), side * half_span))
        b.box(cx0, cx1, 0.0, 0.16, -1.62, 1.62, CREAM, bevel=0.018)

    # 2. Flying semicircular/elliptical stone arch spanning x in [-2.60, +2.60]
    # Spring at y = 2.65m, arch intrados crown at y = 4.15m (clear height > 3.85m across walkway!)
    inner_arch = arch_profile(0.0, 0.0, 2.65, half_span, 1.50, segments=14)
    outer_arch = arch_profile(0.0, 0.0, 2.65, half_span + 0.28, 1.78, segments=14)
    # Stone arch ring band on front and back + vaulted intrados soffit
    b.arch_band(inner_arch, outer_arch, -1.24, 1.24, CREAM)
    # Solid upper Casbah bridge body & spandrels rising from outer_arch to y = 7.04m
    b.arch_spandrel(outer_arch, -outer_x, outer_x, 7.04, -1.18, 1.18, PLASTER)

    # 3. Terracotta roof tile cornice & stepped Casbah parapet peaking at y = 7.20m
    b.box(-outer_x - 0.08, outer_x + 0.08, 6.88, 7.06, -1.42, 1.42, CREAM, bevel=0.025)
    b.box(-outer_x - 0.12, outer_x + 0.12, 7.04, 7.20, -1.46, 1.46, TERRA_DARK, bevel=0.032)

    # 4. Twin small shuttered Casbah upper bridge windows (glowing warmly on Day 11 Lost Dog Night!)
    for wx in (-1.15, 1.15):
        for side_z in (-1, 1):
            z_face = side_z * 1.18
            za, zb = sorted((z_face, z_face + side_z * 0.10))
            b.box(wx - 0.44, wx + 0.44, 5.10, 6.25, za, zb, CREAM, bevel=0.018)
            ga, gb = sorted((z_face + side_z * 0.06, z_face + side_z * 0.11))
            b.box(wx - 0.30, wx + 0.30, 5.24, 6.12, ga, gb, GLOW)
            # Small splayed cobalt wooden shutters flanking each window
            for sx in (-1, 1):
                sx0, sx1 = sorted((wx + sx * 0.38, wx + sx * 0.68))
                sa, sb = sorted((z_face + side_z * 0.04, z_face + side_z * 0.16))
                b.box(sx0, sx1, 5.20, 6.14, sa, sb, COBALT, bevel=0.010)

    # 5. Overhead strung clothesline + 5 colorful faceted hanging laundry cloths (z = +1.56m)
    line_z = 1.56
    rope_pts = [
        (-half_span, 5.25, line_z),
        (-1.60, 4.96, line_z),
        (-0.65, 4.78, line_z),
        (0.00,  4.72, line_z),
        (0.65,  4.78, line_z),
        (1.60,  4.96, line_z),
        (half_span, 5.25, line_z),
    ]
    for p, q in zip(rope_pts, rope_pts[1:]):
        b.rod(p, q, 0.012, IRON, sides=4)
    # Iron rope anchor hooks on piers
    for side in (-1, 1):
        b.rod((side * half_span, 5.25, 1.32), (side * half_span, 5.25, line_z + 0.04), 0.022, IRON, sides=4)

    # 5 gently wind-tilted solid hanging laundry cloths
    cloth_specs = [
        (-1.72, 4.98, 0.52, 0.68, CREAM, 0.06),
        (-0.92, 4.82, 0.44, 0.56, CORAL, -0.05),
        (-0.08, 4.72, 0.58, 0.72, COBALT, 0.07),
        (0.82,  4.80, 0.46, 0.60, SAFFRON, -0.04),
        (1.65,  4.96, 0.50, 0.64, TEAL, 0.05),
    ]
    for cx, cy_top, cw, ch, cmat, tilt_z in cloth_specs:
        # Closed subtle trapezoidal cloth prism hanging from clothesline
        top_ring = [
            (cx - cw * 0.5, cy_top, line_z - 0.014),
            (cx + cw * 0.5, cy_top, line_z - 0.014),
            (cx + cw * 0.5, cy_top, line_z + 0.014),
            (cx - cw * 0.5, cy_top, line_z + 0.014),
        ]
        bot_ring = [
            (cx - cw * 0.53, cy_top - ch, line_z + tilt_z - 0.012),
            (cx + cw * 0.53, cy_top - ch, line_z + tilt_z - 0.012),
            (cx + cw * 0.53, cy_top - ch, line_z + tilt_z + 0.012),
            (cx - cw * 0.53, cy_top - ch, line_z + tilt_z + 0.012),
        ]
        b.loft([top_ring, bot_ring], cmat)

    # 6. Mounted wrought-iron wall kerosene lantern on right pier (Day 11 Lost Dog Night beacon!)
    b.box(half_span - 0.06, half_span + 0.02, 2.58, 3.16, 1.06, 1.24, IRON)
    b.rod((half_span, 3.06, 1.15), (half_span - 0.44, 3.12, 1.15), 0.022, IRON, sides=4)
    b.rod((half_span, 2.66, 1.15), (half_span - 0.34, 3.08, 1.15), 0.018, IRON, sides=4)
    add_lantern(b, half_span - 0.42, 1.15, 2.60, 3.14, 0.145, cap_material=BRASS)

    return b.export(out_dir)


def build_algiers_corner_fountain(out_dir):
    """Octagonal cream-stone French street corner drinking fountain (~2.0m diameter)
    with recessed turquoise basin, fluted pedestal column, brass water spouts & finial.
    """
    b = FacetedBuilder("Algiers_CornerFountain")

    # 1. Octagonal stepped stone base (diameter = 2.04m)
    b.turn([(1.02, 0.0), (1.02, 0.12), (0.96, 0.18)], CREAM, sides=8)

    # 2. Hollow octagonal moulded fountain basin (concave revolved profile, watertight!)
    b.turn([
        (0.92, 0.18),
        (0.94, 0.68),
        (0.99, 0.74),
        (0.96, 0.80),
        (0.78, 0.80),
        (0.74, 0.72),
        (0.70, 0.34),
    ], CREAM, sides=8)
    # Warm ochre coping accent ring & turquoise tile inner trim
    b.turn([(0.985, 0.75), (0.985, 0.79)], OCHRE, sides=8)
    b.turn([(0.75, 0.36), (0.75, 0.60)], TILE_TEAL, sides=8)

    # 3. Sparkling turquoise water disc inside basin
    b.turn([(0.74, 0.56), (0.75, 0.66)], SEA_TEAL, sides=8)

    # 4. Central fluted stone drinking pedestal column rising to y = 1.78m
    b.turn([
        (0.32, 0.34),
        (0.28, 0.68),
        (0.22, 0.84),
        (0.19, 1.48),
        (0.25, 1.56),
        (0.27, 1.66),
        (0.20, 1.76),
    ], CREAM, sides=8)
    # 4 ornate brass water spouts & recessed turquoise tile escutcheons
    for i in range(4):
        ang = math.tau * i / 4.0
        nx, nz = math.cos(ang), math.sin(ang)
        b.rod((0.18 * nx, 1.24, 0.18 * nz), (0.36 * nx, 1.20, 0.36 * nz), 0.024, BRASS, sides=6)
        b.rod((0.36 * nx, 1.20, 0.36 * nz), (0.39 * nx, 1.12, 0.39 * nz), 0.018, BRASS, sides=6)
        # Stylized low-poly crystalline water arc descending into basin
        b.rod((0.39 * nx, 1.12, 0.39 * nz), (0.50 * nx, 0.66, 0.50 * nz), 0.015, SEA_TEAL, tip=0.022, sides=5)

    # 5. Turned brass pinecone finial peaking at y = 2.02m
    b.turn([
        (0.14, 1.74), (0.11, 1.80), (0.14, 1.88), (0.09, 1.96), (0.025, 2.02),
    ], BRASS, sides=8)

    return b.export(out_dir)


def build_algiers_grocer_stall(out_dir):
    """Mediterranean corner grocer stall (~3.84m wide) with striped coral/cream awning,
    roll-down turquoise shutter front, wooden produce display crates, and hanging brass scale.
    """
    b = FacetedBuilder("Algiers_GrocerStall")

    # 1. Base stone curb & timber stall booth (width = 3.84m, x in [-1.92, +1.92], z in [-0.86, +0.86])
    b.box(-1.92, 1.92, 0.0, 0.10, -0.86, 0.86, CREAM, bevel=0.016)
    # Rear plaster wall & side wing pilasters
    b.box(-1.86, 1.86, 0.10, 2.74, -0.82, -0.66, PLASTER)
    for side in (-1, 1):
        xa, xb = sorted((side * 1.66, side * 1.88))
        b.box(xa, xb, 0.10, 2.74, -0.82, 0.24, CREAM, bevel=0.018)
    # Interior mahogany serving counter & upper wooden back shelf
    b.box(-1.66, 1.66, 0.10, 0.92, -0.66, 0.18, WOOD, bevel=0.015)
    b.box(-1.72, 1.72, 0.90, 0.98, -0.68, 0.26, OCHRE, bevel=0.014)
    b.box(-1.62, 1.62, 1.48, 1.56, -0.66, -0.34, WOOD)
    b.box(-1.62, 1.62, 1.92, 2.00, -0.66, -0.34, WOOD)
    # Wooden roof header & coral signboard fascia
    b.box(-1.92, 1.92, 2.68, 2.94, -0.86, 0.30, CORAL, bevel=0.022)
    b.box(-1.58, 1.58, 2.74, 2.90, 0.26, 0.34, CREAM, bevel=0.010)

    # 2. Partially rolled-down corrugated turquoise shutter front & iron housing box
    b.box(-1.74, 1.74, 2.46, 2.70, 0.14, 0.32, IRON, bevel=0.018)
    for side in (-1, 1):
        xa, xb = sorted((side * 1.62, side * 1.70))
        b.box(xa, xb, 0.96, 2.48, 0.16, 0.26, IRON)
    for slat in range(4):
        sy = 2.06 + slat * 0.10
        b.box(-1.64, 1.64, sy, sy + 0.085, 0.18, 0.24, TEAL, bevel=0.006)
    b.box(-1.66, 1.66, 2.02, 2.07, 0.17, 0.26, IRON)

    # 3. Striped coral & cream pitched canvas awning projecting forward to z = +1.22m
    _striped_canopy(b, -1.92, 1.92, 2.60, 2.14, 0.26, 1.22, 0.24, 9, CORAL, CREAM)
    for sx in (-1.78, 1.78):
        b.rod((sx, 1.82, 0.24), (sx, 2.10, 1.16), 0.018, IRON, sides=4)

    # 4. Slanted wooden display rack & 6 overflowing Mediterranean produce crates along front
    b.box(-1.68, 1.68, 0.10, 0.44, 0.24, 0.80, WOOD)
    produce_mats = [CORAL, SAFFRON, EMERALD, CORAL, OCHRE, EMERALD]
    for idx in range(6):
        cx = -1.35 + idx * 0.54
        pmat = produce_mats[idx]
        # Crate box sitting on angled display ledge
        _crate(b, cx, 0.44, 0.54, 0.46, 0.26, 0.44, OCHRE if idx % 2 == 0 else WOOD, WOOD if idx % 2 == 0 else OCHRE)
        # Faceted produce mound inside crate (oranges / lemons / olives)
        b.turn([
            (0.18, 0.64), (0.19, 0.72), (0.14, 0.80), (0.06, 0.84),
        ], pmat, (cx, 0.0, 0.54), sides=7)

    # 5. Hanging brass grocer balance scale beneath the awning
    b.rod((0.0, 2.46, 0.56), (0.0, 1.94, 0.56), 0.012, BRASS, sides=4)
    b.rod((-0.22, 1.94, 0.56), (0.22, 1.94, 0.56), 0.014, BRASS, sides=4)
    for sx in (-0.20, 0.20):
        b.rod((sx, 1.94, 0.56), (sx, 1.66, 0.56), 0.008, IRON, sides=4)
        b.turn([(0.06, 1.62), (0.12, 1.67), (0.08, 1.68)], BRASS, (sx, 0.0, 0.56), sides=8)

    return b.export(out_dir)


# ==============================================================================
# V3 ZONE 2 BELCOURT PORT TOWN ADDITIONS (10 NEW ARCHITECTURAL MODULES)
# ==============================================================================


def _wall_shuttered_window(b, cx, y0, w, h, wall_z, facing_sign, shutter_mat,
                           frame_mat=CREAM, pane_mat=TERRA_DARK, muntin_mat=None):
    """Recessed Mediterranean window on a Z-facing wall with cream stone sill/frame
    and splayed louvered shutter panels (no glass slot required).
    """
    s = facing_sign
    hw = w * 0.5
    muntin = frame_mat if muntin_mat is None else muntin_mat

    # Outer stone frame surround
    fa, fb = sorted((wall_z - s * 0.02, wall_z + s * 0.08))
    b.box(cx - hw - 0.10, cx + hw + 0.10, y0 - 0.08, y0 + h + 0.10, fa, fb, frame_mat, bevel=0.014)
    # Recessed dark window shadow pane
    pa, pb = sorted((wall_z + s * 0.03, wall_z + s * 0.085))
    b.box(cx - hw, cx + hw, y0, y0 + h, pa, pb, pane_mat)
    # Cross muntins
    ma, mb = sorted((wall_z + s * 0.075, wall_z + s * 0.105))
    b.box(cx - 0.024, cx + 0.024, y0, y0 + h, ma, mb, muntin)
    b.box(cx - hw, cx + hw, y0 + h * 0.52 - 0.024, y0 + h * 0.52 + 0.024, ma, mb, muntin)
    # Projecting stone sill & lintel cornice
    sa, sb = sorted((wall_z - s * 0.01, wall_z + s * 0.16))
    b.box(cx - hw - 0.14, cx + hw + 0.14, y0 - 0.12, y0 - 0.01, sa, sb, frame_mat, bevel=0.014)
    b.box(cx - hw - 0.12, cx + hw + 0.12, y0 + h + 0.04, y0 + h + 0.14, sa, sb, frame_mat, bevel=0.012)
    # Splayed faceted shutter leaves flanking the opening
    leaf_w = hw * 0.86
    for side in (-1, 1):
        hx = cx + side * (hw + 0.05)
        ex = hx + side * leaf_w
        z_in = wall_z + s * 0.075
        z_out = wall_z + s * 0.165
        t = s * 0.038
        panel = [(hx, z_in), (ex, z_out), (ex, z_out + t), (hx, z_in + t)]
        b.extrude_xz(panel, y0 + 0.02, y0 + h - 0.02, shutter_mat)


def _side_shuttered_window(b, cz, y0, w, h, wall_x, facing_sign, shutter_mat,
                           frame_mat=CREAM, pane_mat=TERRA_DARK, muntin_mat=None):
    """Recessed Mediterranean window on an X-facing side wall with splayed shutters."""
    s = facing_sign
    hw = w * 0.5
    muntin = frame_mat if muntin_mat is None else muntin_mat

    fa, fb = sorted((wall_x - s * 0.02, wall_x + s * 0.08))
    b.box(fa, fb, y0 - 0.08, y0 + h + 0.10, cz - hw - 0.10, cz + hw + 0.10, frame_mat, bevel=0.014)
    pa, pb = sorted((wall_x + s * 0.03, wall_x + s * 0.085))
    b.box(pa, pb, y0, y0 + h, cz - hw, cz + hw, pane_mat)
    ma, mb = sorted((wall_x + s * 0.075, wall_x + s * 0.105))
    b.box(ma, mb, y0, y0 + h, cz - 0.024, cz + 0.024, muntin)
    b.box(ma, mb, y0 + h * 0.52 - 0.024, y0 + h * 0.52 + 0.024, cz - hw, cz + hw, muntin)
    sa, sb = sorted((wall_x - s * 0.01, wall_x + s * 0.15))
    b.box(sa, sb, y0 - 0.12, y0 - 0.01, cz - hw - 0.14, cz + hw + 0.14, frame_mat, bevel=0.014)
    leaf_w = hw * 0.84
    for side in (-1, 1):
        hz = cz + side * (hw + 0.05)
        ez = hz + side * leaf_w
        x_in = wall_x + s * 0.075
        x_out = wall_x + s * 0.155
        t = s * 0.036
        panel = [(x_in, hz), (x_out, ez), (x_out + t, ez), (x_in + t, hz)]
        b.extrude_xz(panel, y0 + 0.02, y0 + h - 0.02, shutter_mat)


def _hipped_roof(b, x0, x1, z0, z1, y_eave, y_ridge, ridge_half_x, ridge_half_z,
                 tile_mat, trim_mat, tiers=4):
    """Watertight multi-tiered hipped terracotta roof with raised ridge cap & hip ribs."""
    cx = 0.5 * (x0 + x1)
    cz = 0.5 * (z0 + z1)
    w = x1 - x0
    d = z1 - z0
    # Eaves fascia slab
    b.box(x0, x1, y_eave - 0.14, y_eave, z0, z1, trim_mat, bevel=0.020)
    # Stepped hipped roof shell
    rings = []
    mats = [trim_mat]
    for i in range(tiers + 1):
        t = i / tiers
        rw = w * (1.0 - t) + (2.0 * ridge_half_x) * t
        rd = d * (1.0 - t) + (2.0 * ridge_half_z) * t
        ry = y_eave + (y_ridge - 0.12 - y_eave) * t
        rings.append(rectangular_ring(rw, rd, ry, cx, cz))
        if i < tiers:
            mats.append(tile_mat if i % 2 == 0 else trim_mat)
    mats.append(trim_mat)
    b.loft(rings, mats)
    # Raised terracotta ridge cap reaching exact y_ridge
    b.box(cx - ridge_half_x - 0.08, cx + ridge_half_x + 0.08,
          y_ridge - 0.16, y_ridge,
          cz - max(0.14, ridge_half_z), cz + max(0.14, ridge_half_z),
          trim_mat, bevel=0.025)
    # Four raised terracotta hip ribs along the 4 roof corners
    eave_pts = [
        (x0 + 0.06, y_eave, z0 + 0.06),
        (x1 - 0.06, y_eave, z0 + 0.06),
        (x1 - 0.06, y_eave, z1 - 0.06),
        (x0 + 0.06, y_eave, z1 - 0.06),
    ]
    ridge_pts = [
        (cx - ridge_half_x, y_ridge - 0.10, cz - ridge_half_z),
        (cx + ridge_half_x, y_ridge - 0.10, cz - ridge_half_z),
        (cx + ridge_half_x, y_ridge - 0.10, cz + ridge_half_z),
        (cx - ridge_half_x, y_ridge - 0.10, cz + ridge_half_z),
    ]
    for ep, rp in zip(eave_pts, ridge_pts):
        b.rod(ep, rp, 0.065, trim_mat, sides=4)


def _iron_bollard(b, x, y, z, height=0.44):
    """Heavy cast-iron dockside mooring bollard (100% Mat_WroughtIron) rising exact `height`."""
    s = height / 0.44
    b.box(x - 0.22 * s, x + 0.22 * s, y, y + 0.055 * s, z - 0.22 * s, z + 0.22 * s, IRON, bevel=0.012 * s)
    b.turn([
        (0.145 * s, 0.055 * s),
        (0.115 * s, 0.14 * s),
        (0.108 * s, 0.30 * s),
        (0.165 * s, 0.36 * s),
        (0.158 * s, 0.41 * s),
        (0.088 * s, 0.44 * s),
    ], IRON, (x, y, z), sides=10)
    b.rod((x - 0.18 * s, y + 0.28 * s, z), (x + 0.18 * s, y + 0.28 * s, z), 0.024 * s, IRON, sides=6)


def build_algiers_cargo_warehouse(out_dir):
    """East Commercial Cargo Port warehouse (16.00m x 10.00m x 7.60m).
    Loading arches face +Z, saffron/ochre plaster, hipped terracotta tile roof,
    recessed iron cargo shutters, and stacked exterior shipping crates.
    Canonical slots: Mat_SaffronWall, Mat_WarmOchre, Mat_CoralTerracotta,
                     Mat_TerracottaDark, Mat_CreamStone, Mat_WroughtIron.
    """
    b = FacetedBuilder("Algiers_CargoWarehouse")

    # 1. Main warehouse core masonry block (leaves front Z in [3.45, 4.40] for deep loading arches)
    b.box(-7.65, 7.65, 0.0, 5.42, -4.65, 3.45, SAFFRON)
    # Rusticated cream-stone perimeter plinth along sides and rear
    b.box(-7.76, 7.76, 0.0, 0.78, -4.76, -4.60, CREAM, bevel=0.020)
    for side in (-1, 1):
        xa, xb = sorted((side * 7.60, side * 7.76))
        b.box(xa, xb, 0.0, 0.78, -4.74, 4.44, CREAM, bevel=0.020)
    # Low stone loading apron curb across the front (+Z) staying strictly within Z <= 5.00
    b.box(-7.74, 7.74, 0.0, 0.14, 3.45, 4.98, CREAM, bevel=0.018)

    # 2. Front +Z triple arched cargo loading facade (Z in [3.45, 4.40])
    bay_edges = (-7.65, -2.55, 2.55, 7.65)
    for left, right in zip(bay_edges, bay_edges[1:]):
        cx = 0.5 * (left + right)
        inner = arch_profile(cx, 0.14, 2.55, 1.56, 1.46, segments=12)
        outer = arch_profile(cx, 0.14, 2.55, 1.80, 1.70, segments=12)
        b.arch_spandrel(outer, left, right, 5.42, 3.45, 4.40, SAFFRON)
        b.arch_band(inner, outer, 3.44, 4.46, CREAM)
        # Ochre stone keystone at arch crown
        b.box(cx - 0.22, cx + 0.22, 3.98, 4.38, 4.38, 4.52, OCHRE, bevel=0.018)
        # Recessed dark loading bay shadow back & corrugated raised iron shutter
        b.box(cx - 1.56, cx + 1.56, 0.14, 4.02, 3.44, 3.56, IRON)
        for slat in range(5):
            sy = 2.86 + slat * 0.21
            b.box(cx - 1.50, cx + 1.50, sy, sy + 0.17, 3.56, 3.68, TERRA_DARK if slat % 2 == 0 else IRON)
        # Iron vertical guide channels & overhead iron lintel beam
        for sx in (-1, 1):
            gx = cx + sx * 1.52
            b.box(gx - 0.05, gx + 0.05, 0.14, 2.88, 3.55, 3.68, IRON)
        b.box(cx - 1.56, cx + 1.56, 2.78, 2.88, 3.56, 3.72, IRON)

    # Cream-stone lower pier collars & ochre vertical pilaster strips between loading bays
    for px0, px1 in ((-7.72, -6.92), (-3.28, -1.82), (1.82, 3.28), (6.92, 7.72)):
        b.box(px0, px1, 0.14, 0.82, 3.42, 4.48, CREAM, bevel=0.018)
        pc = 0.5 * (px0 + px1)
        b.box(pc - 0.26, pc + 0.26, 0.82, 5.14, 4.38, 4.50, OCHRE, bevel=0.015)

    # 3. Side & rear warehouse pilasters and high clerestory louvered vents
    for side in (-1, 1):
        wx = side * 7.65
        pa, pb = sorted((wx, wx + side * 0.14))
        for pz in (-3.20, 0.0, 3.20):
            b.box(pa, pb, 0.78, 5.18, pz - 0.28, pz + 0.28, OCHRE, bevel=0.015)
        for vz in (-1.60, 1.60):
            va, vb = sorted((wx - side * 0.02, wx + side * 0.10))
            b.box(va, vb, 3.48, 4.52, vz - 0.96, vz + 0.96, CREAM, bevel=0.018)
            la, lb = sorted((wx + side * 0.05, wx + side * 0.12))
            b.box(la, lb, 3.60, 4.40, vz - 0.82, vz + 0.82, IRON)
    for rx in (-5.10, 0.0, 5.10):
        b.box(rx - 0.96, rx + 0.96, 3.48, 4.52, -4.74, -4.62, CREAM, bevel=0.018)
        b.box(rx - 0.82, rx + 0.82, 3.60, 4.40, -4.77, -4.68, IRON)
    for px in (-7.35, -2.55, 2.55, 7.35):
        b.box(px - 0.26, px + 0.26, 0.78, 5.18, -4.78, -4.64, OCHRE, bevel=0.015)

    # 4. Upper stone frieze & cornice band
    b.box(-7.82, 7.82, 5.14, 5.42, -4.80, 4.58, CREAM, bevel=0.025)
    b.box(-7.76, 7.76, 5.02, 5.16, -4.74, 4.52, OCHRE)

    # 5. Classic Mediterranean hipped terracotta tile roof (exact outer eaves 16.00 x 10.00, peak Y = 7.60m)
    _hipped_roof(b, -8.00, 8.00, -5.00, 5.00, 5.54, 7.60, 3.20, 0.18, CORAL, TERRA_DARK, tiers=4)

    # 6. Stacked exterior dockside cargo crates along front apron & piers (strictly within Z <= 4.96)
    # Left-center pier cluster
    _crate(b, -2.58, 0.14, 4.66, 0.96, 0.84, 0.56, OCHRE, TERRA_DARK)
    _crate(b, -2.52, 0.98, 4.66, 0.74, 0.66, 0.50, TERRA_DARK, OCHRE)
    # Right-center pier cluster
    _crate(b, 2.55, 0.14, 4.66, 1.02, 0.88, 0.56, OCHRE, TERRA_DARK)
    _crate(b, 2.60, 1.02, 4.68, 0.78, 0.68, 0.48, OCHRE, TERRA_DARK)
    # Crates staged inside/at the mouth of the left and right loading arches
    _crate(b, -5.60, 0.14, 4.30, 1.08, 0.92, 0.96, OCHRE, TERRA_DARK)
    _crate(b, -4.52, 0.14, 4.26, 0.88, 0.78, 0.86, TERRA_DARK, OCHRE)
    _crate(b, -5.18, 1.06, 4.28, 0.82, 0.72, 0.76, OCHRE, TERRA_DARK)
    _crate(b, 5.55, 0.14, 4.28, 1.04, 0.90, 0.94, OCHRE, TERRA_DARK)
    _crate(b, 4.56, 0.14, 4.24, 0.86, 0.74, 0.82, TERRA_DARK, OCHRE)
    # Iron corner straps on hero front crates
    for cx_s in (-2.58, 2.55):
        b.box(cx_s - 0.49, cx_s + 0.49, 0.52, 0.58, 4.37, 4.95, IRON)

    return b.export(out_dir)


def build_algiers_harbor_lighthouse(out_dir):
    """Tapered whitewashed Mediterranean breakwater lighthouse (4.40m x 4.40m x 14.50m)
    with stepped octagonal plinth, corbelled lantern gallery, wrought-iron railing,
    glowing Fresnel beacon (Accent_WindowGlow), and domed cupola spire.
    Canonical slots: Mat_WarmPlaster, Mat_CreamStone, Mat_WroughtIron,
                     Mat_BrassGold, Accent_WindowGlow.
    """
    b = FacetedBuilder("Algiers_HarborLighthouse")

    # 1. Stepped octagonal cream-stone breakwater plinth (exact 4.40m x 4.40m at base)
    b.turn([
        (2.20, 0.0),
        (2.20, 0.48),
        (2.06, 0.62),
        (2.02, 1.28),
        (1.88, 1.44),
    ], CREAM, sides=8)

    # 2. Tapered 12-sided whitewashed plaster shaft (Y = 1.44 -> 10.30m)
    b.turn([
        (1.74, 1.44),
        (1.62, 4.10),
        (1.48, 7.20),
        (1.32, 10.30),
    ], PLASTER, sides=12)
    # Cream-stone horizontal masonry belt courses
    for by, br in ((4.10, 1.67), (7.20, 1.53), (10.22, 1.38)):
        b.turn([(br - 0.04, by - 0.10), (br, by - 0.06), (br, by + 0.08), (br - 0.04, by + 0.12)],
               CREAM, sides=12)

    # 3. Arched entrance doorway facing +Z + entry steps on plinth
    b.box(-0.62, 0.62, 1.44, 3.26, 1.46, 1.84, CREAM, bevel=0.025)
    b.box(-0.42, 0.42, 1.44, 3.04, 1.78, 1.88, IRON, bevel=0.012)
    b.turn([(0.045, 1.86), (0.045, 1.93)], BRASS, (0.28, 2.24, 0.0), sides=8, axis="z")
    # Stepped access stair block on +Z plinth side
    b.box(-0.66, 0.66, 0.48, 0.96, 1.72, 2.12, CREAM, bevel=0.015)
    b.box(-0.62, 0.62, 0.96, 1.44, 1.66, 1.96, CREAM, bevel=0.015)

    # 4. Recessed vertical tower stair slit windows (front +Z & sides ±X)
    b.box(-0.26, 0.26, 4.86, 5.92, 1.44, 1.62, CREAM, bevel=0.015)
    b.box(-0.14, 0.14, 4.98, 5.80, 1.56, 1.64, IRON)
    for side in (-1, 1):
        xa, xb = sorted((side * 1.32, side * 1.50))
        b.box(xa, xb, 7.78, 8.82, -0.26, 0.26, CREAM, bevel=0.015)
        ia, ib = sorted((side * 1.44, side * 1.52))
        b.box(ia, ib, 7.90, 8.70, -0.14, 0.14, IRON)

    # 5. Corbelled stone gallery deck (Y = 10.28 -> 11.10m) & 12 stone brackets
    b.turn([
        (1.34, 10.28),
        (1.48, 10.56),
        (1.74, 10.88),
        (1.76, 11.10),
    ], CREAM, sides=12)
    for i in range(12):
        ang = math.tau * i / 12.0
        nx, nz = math.cos(ang), math.sin(ang)
        b.rod((1.30 * nx, 10.18, 1.30 * nz), (1.68 * nx, 10.92, 1.68 * nz), 0.075, CREAM, sides=4)

    # 6. Wrought-iron lantern gallery railing (12 stanchions + top/mid/bottom rings)
    r_rail = 1.66
    for i in range(12):
        a0 = math.tau * i / 12.0
        a1 = math.tau * ((i + 1) % 12) / 12.0
        x0, z0 = r_rail * math.cos(a0), r_rail * math.sin(a0)
        x1, z1 = r_rail * math.cos(a1), r_rail * math.sin(a1)
        b.rod((x0, 11.10, z0), (x0, 12.04, z0), 0.026, IRON, sides=4)
        b.turn([(0.042, 12.02), (0.032, 12.10)], BRASS, (x0, 0.0, z0), sides=6)
        for ry, rr in ((11.24, 0.018), (11.62, 0.018), (12.02, 0.028)):
            b.rod((x0, ry, z0), (x1, ry, z1), rr, IRON, sides=4)

    # 7. Watchroom parapet & glowing Fresnel beacon lantern room (Y = 11.10 -> 13.06m)
    b.turn([(1.16, 11.10), (1.16, 11.72)], PLASTER, sides=12)
    b.turn([(1.20, 11.68), (1.20, 11.76)], IRON, sides=12)
    # Glowing Mediterranean beacon lens core
    b.turn([(0.98, 11.74), (0.98, 12.98)], GLOW, sides=12)
    # Brass Fresnel cornice rings & 8 diagonal-braced wrought-iron lantern astragals
    b.turn([(1.12, 11.74), (1.12, 11.82)], BRASS, sides=12)
    b.turn([(1.14, 12.92), (1.14, 13.02)], BRASS, sides=12)
    for i in range(8):
        a0 = math.tau * i / 8.0
        a1 = math.tau * ((i + 1) % 8) / 8.0
        x0, z0 = 1.07 * math.cos(a0), 1.07 * math.sin(a0)
        x1, z1 = 1.07 * math.cos(a1), 1.07 * math.sin(a1)
        b.rod((x0, 11.74, z0), (x0, 13.00, z0), 0.024, IRON, sides=4)
        b.rod((x0, 11.78, z0), (x1, 12.96, z1), 0.015, IRON, sides=4)

    # 8. Domed wrought-iron cupola cap, brass ribs, ventilator ball & spire to EXACT Y = 14.50m
    b.turn([
        (1.22, 13.00),
        (1.20, 13.14),
        (1.06, 13.42),
        (0.80, 13.70),
        (0.46, 13.90),
        (0.20, 14.00),
    ], IRON, sides=12)
    for i in range(6):
        ang = math.tau * i / 6.0
        nx, nz = math.cos(ang), math.sin(ang)
        b.rod((1.16 * nx, 13.08, 1.16 * nz), (0.78 * nx, 13.72, 0.78 * nz), 0.022, BRASS, sides=4)
        b.rod((0.78 * nx, 13.72, 0.78 * nz), (0.20 * nx, 14.00, 0.20 * nz), 0.020, BRASS, sides=4)
    b.turn([
        (0.16, 13.98),
        (0.24, 14.12),
        (0.14, 14.24),
        (0.05, 14.32),
        (0.022, 14.500),
    ], BRASS, sides=8)

    return b.export(out_dir)


def build_algiers_shipping_office(out_dir):
    """2-story French colonial port shipping office (12.00m x 8.50m x 8.80m) with
    walkable shaded colonnaded portico alcove and interior mahogany clerk desk facing +Z.
    Canonical slots: Mat_WarmPlaster, Mat_CreamStone, Mat_SaffronWall, Mat_TerracottaDark,
                     Mat_CobaltShutter, Mat_MahoganyWood, Mat_BrassGold.
    """
    b = FacetedBuilder("Algiers_ShippingOffice")

    # 1. Ground floor enclosed rear office block (Z in [-4.00, +1.20], Y in [0, 4.18])
    b.box(-5.75, 5.75, 0.0, 4.18, -4.00, 1.20, PLASTER)
    # Cream-stone lower perimeter plinth around rear and sides
    b.box(-5.82, 5.82, 0.0, 0.68, -4.08, 1.22, CREAM, bevel=0.018)

    # 2. Walkable shaded front portico floor deck (Z in [1.20, 4.14], Y = 0.00..0.14)
    b.box(-5.80, 5.80, 0.0, 0.14, 1.20, 4.12, CREAM, bevel=0.018)
    b.box(-5.65, 5.65, 0.0, 0.07, 4.10, 4.24, CREAM, bevel=0.010)

    # 3. Open front arched colonnade along Z in [3.55, 4.02] (3 wide walkable portico bays)
    bay_edges = (-5.75, -1.92, 1.92, 5.75)
    for left, right in zip(bay_edges, bay_edges[1:]):
        cx = 0.5 * (left + right)
        inner = arch_profile(cx, 0.14, 2.48, 1.44, 1.10, segments=10)
        outer = arch_profile(cx, 0.14, 2.48, 1.62, 1.26, segments=10)
        b.arch_spandrel(outer, left, right, 4.18, 3.55, 4.02, PLASTER)
        b.arch_band(inner, outer, 3.53, 4.06, CREAM)
    # Stone pier bases & impost capitals on the 4 portico piers
    for px in (-5.50, -1.92, 1.92, 5.50):
        hw = 0.28 if abs(px) > 4.0 else 0.34
        b.box(px - hw, px + hw, 0.14, 0.50, 3.50, 4.08, CREAM, bevel=0.018)
        b.box(px - hw, px + hw, 2.40, 2.54, 3.50, 4.08, CREAM, bevel=0.016)
    # Open side portico arches (X = ±5.75..-5.30, Z in [1.20, 3.55])
    for side in (-1, 1):
        xa, xb = sorted((side * 5.32, side * 5.75))
        b.box(xa, xb, 3.36, 4.18, 1.20, 3.56, PLASTER)
        b.box(xa - 0.02, xb + 0.02, 3.24, 3.40, 1.20, 3.56, CREAM, bevel=0.014)
    # Exposed mahogany timber ceiling beams inside the shaded portico
    for bx in (-4.40, -3.00, -1.50, 0.0, 1.50, 3.00, 4.40):
        b.box(bx - 0.08, bx + 0.08, 3.92, 4.14, 1.20, 3.56, WOOD)

    # 4. Rear portico wall: double mahogany entrance doors + twin shuttered windows
    b.box(-1.08, 1.08, 0.14, 2.94, 1.18, 1.32, CREAM, bevel=0.018)
    b.box(-0.92, 0.92, 0.14, 2.80, 1.24, 1.34, WOOD, bevel=0.012)
    b.box(-0.025, 0.025, 0.14, 2.80, 1.33, 1.37, TERRA_DARK)
    for sx in (-0.12, 0.12):
        b.turn([(0.032, 1.34), (0.032, 1.40)], BRASS, (sx, 1.26, 0.0), sides=8, axis="z")
    # Flanking shuttered windows looking out into the portico
    for wx in (-3.80, 3.80):
        _wall_shuttered_window(b, wx, 1.08, 1.12, 1.66, 1.20, 1, COBALT, CREAM, TERRA_DARK, WOOD)

    # 5. Interior mahogany clerk desk & shipping counter inside the portico alcove (facing +Z)
    b.box(-1.60, 1.60, 0.14, 0.98, 1.62, 2.34, WOOD, bevel=0.016)
    b.box(-1.68, 1.68, 0.96, 1.06, 1.56, 2.42, WOOD, bevel=0.018)
    # Three brass-trimmed front modesty panels facing +Z
    for px in (-1.02, 0.0, 1.02):
        b.panel(px, 0.56, 0.84, 0.62, 2.34, WOOD, BRASS, border=0.035, depth=0.024)
    # Brass clerk counter rail along desk front edge
    b.rod((-1.48, 1.22, 2.34), (1.48, 1.22, 2.34), 0.018, BRASS, sides=6)
    for rx in (-1.46, -0.48, 0.48, 1.46):
        b.rod((rx, 1.06, 2.34), (rx, 1.22, 2.34), 0.016, BRASS, sides=6)
    # Open shipping ledger & brass banker's lamp on clerk desktop
    b.box(-0.34, 0.34, 1.06, 1.11, 1.82, 2.18, CREAM, bevel=0.006)
    b.box(-0.02, 0.02, 1.06, 1.12, 1.82, 2.18, WOOD)
    b.turn([(0.09, 1.06), (0.07, 1.12), (0.024, 1.38)], BRASS, (1.12, 0.0, 1.98), sides=8)
    b.box(0.98, 1.26, 1.36, 1.48, 1.90, 2.06, COBALT, bevel=0.015)

    # 6. Second floor (Y = 4.18 -> 7.56m, saffron plaster over stone belt course)
    b.box(-5.88, 5.88, 4.06, 4.30, -4.12, 4.14, CREAM, bevel=0.022)
    b.box(-5.75, 5.75, 4.30, 7.56, -4.00, 4.02, SAFFRON)
    # Corner cream-stone pilasters
    for sx in (-1, 1):
        for sz in (-1, 1):
            xa, xb = sorted((sx * 5.38, sx * 5.80))
            za, zb = sorted((sz * 3.66, sz * 4.08))
            b.box(xa, xb, 4.30, 7.46, za, zb, CREAM, bevel=0.016)
    # Maritime office brass-framed signboard plaque above center portico arch
    b.box(-2.30, 2.30, 4.34, 4.78, 4.00, 4.14, CREAM, bevel=0.018)
    b.box(-2.14, 2.14, 4.42, 4.70, 4.12, 4.18, BRASS, bevel=0.010)
    # 3 tall French colonial shuttered windows on +Z front facade
    for wx in (-3.80, 0.0, 3.80):
        _wall_shuttered_window(b, wx, 5.02, 1.16, 1.84, 4.02, 1, COBALT, CREAM, TERRA_DARK, WOOD)
    # Shallow cream & mahogany Juliet rail on center 2F window
    b.box(-0.88, 0.88, 4.90, 5.04, 4.02, 4.24, CREAM, bevel=0.016)
    b.box(-0.82, 0.82, 5.56, 5.64, 4.16, 4.24, WOOD)
    for rx in (-0.78, -0.39, 0.0, 0.39, 0.78):
        b.box(rx - 0.025, rx + 0.025, 5.04, 5.60, 4.17, 4.23, WOOD)
    # Side & rear upper windows
    for side in (-1, 1):
        for wz in (-1.95, 1.65):
            _side_shuttered_window(b, wz, 5.02, 1.08, 1.78, side * 5.75, side, COBALT, CREAM, TERRA_DARK, WOOD)
        _side_shuttered_window(b, -1.95, 1.18, 1.08, 1.66, side * 5.75, side, COBALT, CREAM, TERRA_DARK, WOOD)
    for wx in (-3.60, 0.0, 3.60):
        _wall_shuttered_window(b, wx, 5.02, 1.10, 1.78, -4.00, -1, COBALT, CREAM, TERRA_DARK, WOOD)

    # 7. Upper cornice & overhanging hipped terracotta roof (exact 12.00 x 8.50 x 8.80m)
    b.box(-5.88, 5.88, 7.36, 7.58, -4.14, 4.14, CREAM, bevel=0.022)
    _hipped_roof(b, -6.00, 6.00, -4.25, 4.25, 7.64, 8.70, 2.25, 0.16, TERRA_DARK, TERRA_DARK, tiers=3)
    # Twin brass rooftop ridge finials peaking at EXACT Y = 8.800m
    for fx in (-2.20, 2.20):
        b.turn([(0.065, 8.66), (0.048, 8.73), (0.022, 8.800)], BRASS, (fx, 0.0, 0.0), sides=8)

    return b.export(out_dir)


def build_algiers_corniche_balustrade(out_dir):
    """Modular stone Mediterranean sea promenade balustrade (8.00m x 0.48m x 1.06m)
    with 3 moulded square piers, stepped plinth, top coping rail, and 16 turned balusters.
    Canonical slots: Mat_CreamStone, Mat_WarmOchre.
    """
    b = FacetedBuilder("Algiers_CornicheBalustrade")

    # 1. Continuous bottom stone plinth beam (X in [-4.00, +4.00])
    b.box(-4.00, 4.00, 0.0, 0.055, -0.22, 0.22, OCHRE, bevel=0.008)
    b.box(-4.00, 4.00, 0.05, 0.18, -0.20, 0.20, CREAM, bevel=0.014)

    # 2. Three square stone balustrade piers (left end, center, right end -> exact ±4.00 x ±0.24)
    for px in (-3.76, 0.0, 3.76):
        b.box(px - 0.24, px + 0.24, 0.0, 0.22, -0.24, 0.24, CREAM, bevel=0.016)
        b.box(px - 0.19, px + 0.19, 0.22, 0.90, -0.19, 0.19, CREAM, bevel=0.012)
        # Decorative warm ochre recessed relief tablets on sea (+Z) and promenade (-Z) faces
        for sz in (-1, 1):
            za, zb = sorted((sz * 0.18, sz * 0.215))
            b.box(px - 0.12, px + 0.12, 0.34, 0.78, za, zb, OCHRE, bevel=0.010)
        # Moulded pier cap & stepped ochre capstone peaking at EXACT Y = 1.060m
        b.box(px - 0.24, px + 0.24, 0.90, 1.00, -0.24, 0.24, CREAM, bevel=0.016)
        b.box(px - 0.17, px + 0.17, 1.00, 1.060, -0.17, 0.17, OCHRE, bevel=0.014)

    # 3. Continuous top coping handrail spanning between piers (Y = 0.84..0.98)
    for x0, x1 in ((-3.56, -0.20), (0.20, 3.56)):
        b.box(x0, x1, 0.83, 0.88, -0.16, 0.16, OCHRE, bevel=0.008)
        b.box(x0, x1, 0.87, 0.98, -0.20, 0.20, CREAM, bevel=0.018)

    # 4. Sixteen turned faceted classical balusters (8 per bay)
    for bay_x0, bay_x1 in ((-3.36, -0.40), (0.40, 3.36)):
        for i in range(8):
            t = i / 7.0
            bx = bay_x0 + (bay_x1 - bay_x0) * t
            # Bottom square plinth & top square abacus
            b.box(bx - 0.068, bx + 0.068, 0.18, 0.24, -0.068, 0.068, CREAM, bevel=0.008)
            b.box(bx - 0.068, bx + 0.068, 0.77, 0.83, -0.068, 0.068, CREAM, bevel=0.008)
            # Turned octagonal vase shaft
            b.turn([
                (0.052, 0.24),
                (0.042, 0.32),
                (0.072, 0.45),
                (0.068, 0.56),
                (0.038, 0.68),
                (0.054, 0.77),
            ], CREAM, (bx, 0.0, 0.0), sides=8)
            # Warm ochre belly collar ring
            b.turn([(0.075, 0.47), (0.075, 0.52)], OCHRE, (bx, 0.0, 0.0), sides=8)

    return b.export(out_dir)


def build_algiers_hillside_terrace_block(out_dir):
    """Stepped warm saffron/coral Mediterranean hillside residence block
    (14.00m x 9.00m x 10.50m) with cobalt/turquoise louvered shutters & roof parapets.
    Sea-facing facade faces +Z.
    Canonical slots: Mat_SaffronWall, Mat_CoralTerracotta, Mat_WarmPlaster,
                     Mat_CreamStone, Mat_TerracottaDark, Mat_CobaltShutter,
                     Mat_TurquoiseShutter.
    """
    b = FacetedBuilder("Algiers_HillsideTerraceBlock")

    # 1. Left stepped townhouse volume (X in [-6.80, -2.20], Z in [-4.22, +4.16], H = 9.15 + tile cap)
    # Outer side shutters/cornices reach exact X = -7.00, rear/front reach Z in [-4.50, +4.50]
    b.box(-6.80, -2.20, 0.0, 9.15, -4.22, 4.16, SAFFRON)
    b.box(-6.96, -2.18, 0.0, 0.78, -4.30, 4.24, CREAM, bevel=0.018)
    for by in (3.22, 6.20, 8.96):
        b.box(-7.00, -2.18, by, by + 0.20, -4.32, 4.26, CREAM, bevel=0.016)
    # Stepped roof parapet & terracotta tile roof cap on left wing (cleanly above parapet deck)
    b.box(-6.80, -2.20, 9.15, 9.56, -4.22, -3.92, SAFFRON)
    b.box(-6.80, -2.20, 9.15, 9.56, 3.86, 4.16, SAFFRON)
    b.box(-6.80, -6.50, 9.15, 9.56, -4.22, 4.16, SAFFRON)
    b.box(-6.86, -2.20, 9.54, 9.66, -4.26, 4.20, CREAM, bevel=0.014)
    _hipped_roof(b, -6.48, -2.35, -3.88, 3.82, 9.74, 10.22, 1.15, 1.35, TERRA_DARK, TERRA_DARK, tiers=2)

    # 2. Center hero stepped volume (X in [-2.20, +2.50], Z in [-4.30, +4.30], H = 10.50m)
    b.box(-2.20, 2.50, 0.0, 8.65, -4.30, 4.30, CORAL)
    b.box(-2.22, 2.52, 0.0, 0.84, -4.44, 4.44, CREAM, bevel=0.018)
    for by in (3.32, 6.26, 8.46):
        b.box(-2.24, 2.54, by, by + 0.22, -4.50, 4.50, CREAM, bevel=0.018)
    # Center roof terrace parapet (Y = 8.65..9.24)
    b.box(-2.20, 2.50, 8.65, 9.18, 4.00, 4.30, CORAL)
    b.box(-2.20, 2.50, 8.65, 9.18, -4.30, -4.00, CORAL)
    b.box(-2.24, 2.54, 9.14, 9.28, 3.96, 4.36, CREAM, bevel=0.014)
    # Recessed rooftop plaster penthouse pavilion rising to EXACT Y = 10.500m
    b.box(-1.82, 2.12, 8.65, 10.36, -4.06, 2.40, PLASTER)
    b.box(-1.88, 2.18, 10.32, 10.500, -4.12, 2.46, CREAM, bevel=0.018)
    for wx in (-0.80, 1.05):
        _wall_shuttered_window(b, wx, 9.12, 0.82, 0.92, 2.40, 1, TEAL, CREAM, TERRA_DARK, CREAM)

    # 3. Right stepped townhouse volume (X in [+2.50, +6.80], Z in [-4.22, +4.08], H = 8.42 + tile cap)
    b.box(2.50, 6.80, 0.0, 3.26, -4.22, 4.08, SAFFRON)
    b.box(2.50, 6.80, 3.26, 8.42, -4.22, 4.08, PLASTER)
    b.box(2.48, 6.96, 0.0, 0.72, -4.30, 4.16, CREAM, bevel=0.018)
    for by in (3.18, 5.88, 8.24):
        b.box(2.48, 7.00, by, by + 0.20, -4.32, 4.18, CREAM, bevel=0.016)
    b.box(2.50, 6.80, 8.42, 8.84, 3.78, 4.08, PLASTER)
    b.box(2.50, 6.80, 8.42, 8.84, -4.22, -3.92, PLASTER)
    b.box(6.50, 6.80, 8.42, 8.84, -4.22, 4.08, PLASTER)
    b.box(2.48, 6.86, 8.80, 8.92, -4.26, 4.12, CREAM, bevel=0.014)
    _hipped_roof(b, 2.66, 6.48, -3.88, 3.74, 9.00, 9.48, 1.10, 1.30, TERRA_DARK, TERRA_DARK, tiers=2)

    # 4. Sea-facing +Z facade windows, splayed louvered shutters & ground doorways (ZERO coplanar Z-fighting!)
    # Left wing (+Z at z = 4.16)
    for wy in (3.92, 6.86):
        for wx in (-5.58, -3.48):
            _wall_shuttered_window(b, wx, wy, 0.94, 1.62, 4.16, 1, COBALT, CREAM, TERRA_DARK, CREAM)
    _wall_shuttered_window(b, -3.48, 1.16, 0.94, 1.48, 4.16, 1, COBALT, CREAM, TERRA_DARK, CREAM)
    b.box(-6.06, -5.08, 0.0, 2.52, 4.14, 4.30, CREAM, bevel=0.018)
    b.box(-5.90, -5.24, 0.0, 2.38, 4.26, 4.34, TERRA_DARK)

    # Center coral volume (+Z at z = 4.30 -> projecting shutters reach exact Z = 4.50!)
    for wy in (3.96, 6.72):
        for wx in (-0.98, 1.28):
            _wall_shuttered_window(b, wx, wy, 0.96, 1.56, 4.30, 1, TEAL, CREAM, TERRA_DARK, CREAM)
    _wall_shuttered_window(b, 1.28, 1.18, 0.96, 1.48, 4.30, 1, TEAL, CREAM, TERRA_DARK, CREAM)
    b.box(-1.48, -0.48, 0.0, 2.58, 4.28, 4.44, CREAM, bevel=0.018)
    b.box(-1.32, -0.64, 0.0, 2.42, 4.40, 4.48, TERRA_DARK)

    # Right wing (+Z at z = 4.08)
    for wy in (3.86, 6.46):
        for wx in (3.72, 5.64):
            _wall_shuttered_window(b, wx, wy, 0.92, 1.54, 4.08, 1, COBALT, CREAM, TERRA_DARK, CREAM)
    _wall_shuttered_window(b, 3.72, 1.16, 0.92, 1.44, 4.08, 1, COBALT, CREAM, TERRA_DARK, CREAM)
    b.box(5.14, 6.14, 0.0, 2.48, 4.06, 4.22, CREAM, bevel=0.016)
    b.box(5.30, 5.98, 0.0, 2.34, 4.18, 4.26, TERRA_DARK)

    # 5. Rear (-Z) & side (±X) projecting shuttered windows (strictly within X in [-7.00, +7.00], Z in [-4.50, +4.50])
    for wx, z_rear in ((-5.58, -4.22), (-3.48, -4.22), (-0.98, -4.30), (1.28, -4.30), (3.72, -4.22), (5.64, -4.22)):
        _wall_shuttered_window(b, wx, 4.00, 0.90, 1.50, z_rear, -1, COBALT if abs(wx) > 2.2 else TEAL, CREAM, TERRA_DARK, CREAM)
        _wall_shuttered_window(b, wx, 6.62, 0.90, 1.44, z_rear, -1, TEAL if abs(wx) > 2.2 else COBALT, CREAM, TERRA_DARK, CREAM)
    for side, wx, smat in ((-1, -6.80, COBALT), (1, 6.80, TEAL)):
        for wz in (-1.90, 1.80):
            for wy in (3.95, 6.55):
                _side_shuttered_window(b, wz, wy, 0.90, 1.46, wx, side, smat, CREAM, TERRA_DARK, CREAM)

    return b.export(out_dir)


def build_algiers_hillside_stairs(out_dir):
    """Walkable Mediterranean cream-stone hillside staircase (3.20m x 4.80m x 2.40m).
    Bottom step front-center at (0, 0, 0), climbs +Z to exact Y = 2.400m at Z = 4.800m
    (26.57 deg slope), with terraced stone cheek walls and wrought-iron handrails.
    Canonical slots: Mat_CreamStone, Mat_WarmOchre, Mat_WroughtIron.
    """
    b = FacetedBuilder("Algiers_HillsideStairs")

    num_steps = 14
    total_h = 2.400
    total_d = 4.800
    riser = total_h / num_steps
    tread = total_d / num_steps
    stair_hw = 1.28      # 2.56m clear walkable stair width
    cheek_w = 0.29       # cheek wall reaches ±1.57m; coping/relief reaches exact ±1.60m (3.200m)

    # 1. Solid sloped masonry base under the steps (watertight, zero underside gaps)
    b.extrude_yz([
        (0.0, 0.0),
        (riser * 0.9, 0.0),
        (total_h - 0.04, total_d),
        (0.0, total_d),
    ], -stair_hw, stair_hw, CREAM)

    # 2. Fourteen cream-stone steps with warm ochre nosing strips (top step flush at Y=2.400, Z=4.800)
    for i in range(num_steps):
        y_top = (i + 1) * riser
        y_bot = max(0.0, i * riser - 0.04)
        z0 = i * tread
        z1 = total_d if i == num_steps - 1 else (i + 1) * tread + 0.02
        b.box(-stair_hw, stair_hw, y_bot, y_top, z0, z1, CREAM)
        # Subtle warm ochre nosing tread lip flush at step top
        b.box(-stair_hw, stair_hw, y_top - 0.032, y_top, z0, z0 + 0.055, OCHRE)

    # 3. Flanking cream-stone terraced cheek walls (rise +0.86m above lower steps, leveling cleanly at Y = 2.400m)
    z_level = 3.08  # where step_y + 0.86 reaches exact 2.400m
    for side in (-1, 1):
        xa, xb = sorted((side * stair_hw, side * (stair_hw + cheek_w)))
        ca, cb = sorted((side * (stair_hw - 0.01), side * 1.600))
        # Main cheek wall profile capped at Y = 2.34 (coping stone brings top to exact 2.400)
        b.extrude_yz([
            (0.0, 0.0),
            (0.84, 0.0),
            (2.34, z_level),
            (2.34, total_d),
            (0.0, total_d),
        ], xa, xb, CREAM)
        # Warm ochre coping cap overhanging slightly to exact ±1.600m (zero Z-fighting!)
        b.extrude_yz([
            (0.84, 0.0),
            (0.90, 0.0),
            (2.400, z_level),
            (2.34, z_level),
        ], ca, cb, OCHRE)
        b.box(ca, cb, 2.34, 2.400, z_level - 0.02, total_d, OCHRE)
        # Projecting warm ochre decorative relief panel on outer cheek flank (cleanly proud by 0.025m)
        outer_x = side * (stair_hw + cheek_w)
        pa, pb = sorted((outer_x - side * 0.005, outer_x + side * 0.025))
        b.box(pa, pb, 0.28, 1.54, 2.28, 4.44, OCHRE)

    # 4. Wrought-iron handrails mounted along inner cheek walls (stays strictly within Y <= 2.400m)
    for side in (-1, 1):
        rx = side * (stair_hw - 0.065)
        wall_x = side * stair_hw
        # Lower-to-upper sloped grab bar climbing parallel to steps at exact 26.57 deg
        p_start = (rx, 0.88, 0.14)
        p_knee = (rx, 2.34, z_level)
        p_end = (rx, 2.34, total_d - 0.14)
        b.rod(p_start, p_knee, 0.026, IRON, sides=6)
        b.rod(p_knee, p_end, 0.026, IRON, sides=6)
        # Lower companion guard bar
        b.rod((rx, 0.56, 0.14), (rx, 2.02, z_level), 0.015, IRON, sides=4)
        # Front vertical iron newel anchored into first step/cheek
        b.rod((rx, 0.14, 0.14), (rx, 0.90, 0.14), 0.028, IRON, sides=6)
        # Wall-mount wrought-iron brackets anchoring handrail into cream-stone cheek wall
        for t in (0.0, 0.28, 0.56, 0.84, 1.0):
            bz = 0.14 + (z_level - 0.14) * t
            by = 0.88 + (2.34 - 0.88) * t
            b.rod((rx, by, bz), (wall_x, by - 0.06, bz), 0.018, IRON, sides=4)
            b.box(*sorted((wall_x - side * 0.025, wall_x)), by - 0.11, by - 0.01, bz - 0.045, bz + 0.045, IRON)
        for bz in (3.85, total_d - 0.14):
            b.rod((rx, 2.34, bz), (wall_x, 2.28, bz), 0.018, IRON, sides=4)
            b.box(*sorted((wall_x - side * 0.025, wall_x)), 2.23, 2.33, bz - 0.045, bz + 0.045, IRON)

    return b.export(out_dir)


def build_algiers_courthouse_dome(out_dir):
    """Distant classical neoclassical Palais de Justice skyline silhouette
    (22.00m x 16.00m x 20.00m) with grand podium steps, hexastyle pedimented colonnade
    facing +Z, 12-sided columned drum, ribbed dome, and gilded cupola spire.
    Canonical slots: Mat_WarmPlaster, Mat_CreamStone, Mat_WarmOchre, Mat_BrassGold.
    """
    b = FacetedBuilder("Algiers_CourthouseDome")

    # 1. Grand stepped stone podium base (exact 22.00m x 16.00m)
    b.box(-11.00, 11.00, 0.0, 0.85, -8.00, 5.80, CREAM, bevel=0.04)
    b.box(-10.80, 10.80, 0.85, 2.20, -7.80, 5.60, OCHRE, bevel=0.03)
    b.box(-10.90, 10.90, 2.05, 2.28, -7.88, 5.72, CREAM, bevel=0.025)
    # Front ceremonial portico podium & 6 monumental stone steps reaching exact Z = +8.00
    b.box(-6.00, 6.00, 0.0, 2.20, 5.55, 6.80, CREAM)
    for i in range(6):
        sy = 2.20 * (6 - i) / 6.0
        z_front = 6.80 + (i + 1) * (1.20 / 6.0)
        b.box(-5.80, 5.80, 0.0, sy, 6.75, z_front, CREAM)
    # Flanking ceremonial stair cheek blocks
    for side in (-1, 1):
        xa, xb = sorted((side * 5.80, side * 6.45))
        b.box(xa, xb, 0.0, 2.38, 6.40, 8.00, CREAM, bevel=0.03)
        b.box(xa + 0.06, xb - 0.06, 2.36, 2.52, 6.46, 7.94, OCHRE, bevel=0.02)

    # 2. Main neoclassical building wing (X in [-10.40, +10.40], Z in [-7.20, +5.00], Y = 2.28..10.50)
    b.box(-10.40, 10.40, 2.28, 10.45, -7.20, 5.00, PLASTER)
    # Corner stone quoins & rhythmic neoclassical wall pilasters + recessed ochre window bays
    for sx in (-1, 1):
        for sz in (-1, 1):
            xa, xb = sorted((sx * 9.55, sx * 10.52))
            za, zb = sorted((sz * 6.35 if sz < 0 else 4.20, sz * 7.32 if sz < 0 else 5.12))
            b.box(xa, xb, 2.28, 10.35, za, zb, CREAM, bevel=0.03)
    # Front wing flank bays left & right of portico
    for wx in (-8.30, -6.70, 6.70, 8.30):
        b.box(wx - 0.54, wx + 0.54, 3.60, 8.20, 4.96, 5.12, CREAM, bevel=0.02)
        b.box(wx - 0.36, wx + 0.36, 3.80, 8.00, 5.06, 5.16, OCHRE)
    # Side facade pilasters & recessed arched window bays
    for side in (-1, 1):
        wx = side * 10.40
        for wz in (-5.0, -2.5, 0.0, 2.5):
            pa, pb = sorted((wx, wx + side * 0.22))
            b.box(pa, pb, 2.28, 10.20, wz - 0.28, wz + 0.28, CREAM, bevel=0.02)
        for wz in (-3.75, -1.25, 1.25):
            va, vb = sorted((wx, wx + side * 0.14))
            b.box(va, vb, 3.80, 8.10, wz - 0.65, wz + 0.65, OCHRE)
    # Rear facade pilasters & window bays
    for rx in (-7.2, -3.6, 0.0, 3.6, 7.2):
        b.box(rx - 0.30, rx + 0.30, 2.28, 10.20, -7.42, -7.18, CREAM, bevel=0.02)
    for rx in (-5.4, -1.8, 1.8, 5.4):
        b.box(rx - 0.72, rx + 0.72, 3.80, 8.10, -7.32, -7.18, OCHRE)

    # Heavy classical entablature, frieze & roof balustrade parapet (Y = 10.10..11.55)
    b.box(-10.75, 10.75, 10.05, 10.55, -7.52, 5.32, CREAM, bevel=0.04)
    b.box(-10.60, 10.60, 10.50, 10.85, -7.38, 5.20, OCHRE, bevel=0.03)
    b.box(-10.85, 10.85, 10.82, 11.15, -7.62, 5.42, CREAM, bevel=0.04)
    # Rooftop perimeter parapet wall
    b.box(-10.50, 10.50, 11.15, 11.65, -7.30, -6.88, CREAM, bevel=0.02)
    b.box(-10.50, 10.50, 11.15, 11.65, 4.70, 5.12, CREAM, bevel=0.02)
    for side in (-1, 1):
        xa, xb = sorted((side * 10.08, side * 10.50))
        b.box(xa, xb, 11.15, 11.65, -7.30, 5.12, CREAM, bevel=0.02)

    # 3. Projecting +Z hexastyle classical temple portico & triangular pediment
    for cx in (-5.00, -3.00, -1.00, 1.00, 3.00, 5.00):
        # Column plinth base, fluted octagonal shaft, capital
        b.box(cx - 0.46, cx + 0.46, 2.20, 2.66, 6.20, 7.12, CREAM, bevel=0.03)
        b.turn([
            (0.38, 2.66),
            (0.35, 3.40),
            (0.31, 9.25),
            (0.44, 9.68),
            (0.48, 9.95),
        ], CREAM, (cx, 0.0, 6.66), sides=8)
    # Portico entablature spanning Z = 5.00..7.25
    b.box(-5.85, 5.85, 9.95, 10.45, 4.95, 7.22, CREAM, bevel=0.04)
    b.box(-5.68, 5.68, 10.42, 10.82, 5.02, 7.12, OCHRE, bevel=0.02)
    b.box(-6.05, 6.05, 10.78, 11.12, 4.90, 7.36, CREAM, bevel=0.04)
    # Triangular classical pediment (convex extruded triangle + recessed ochre tympanum)
    ped_outer = [(-6.05, 11.10), (6.05, 11.10), (0.0, 13.55)]
    ped_inner = [(-5.15, 11.24), (5.15, 11.24), (0.0, 13.18)]
    b.extrude_xy(ped_outer, 5.00, 7.28, CREAM)
    b.extrude_xy(ped_inner, 7.22, 7.38, OCHRE)
    # Brass neoclassical medallion emblem in tympanum & apex finial
    b.turn([(0.52, 7.34), (0.48, 7.46)], BRASS, (0.0, 12.05, 0.0), sides=10, axis="z")
    b.turn([(0.22, 13.50), (0.14, 13.86), (0.05, 14.08)], BRASS, (0.0, 0.0, 7.16), sides=8)
    # Grand recessed central courthouse portal behind columns
    b.box(-1.85, 1.85, 2.28, 7.10, 4.92, 5.18, CREAM, bevel=0.03)
    b.box(-1.35, 1.35, 2.28, 6.55, 5.10, 5.22, OCHRE)

    # 4. Central dome transition attic, 12-sided columned drum & grand ribbed dome
    # Square attic pedestal
    b.box(-5.00, 5.00, 10.45, 12.05, -5.00, 3.00, CREAM, bevel=0.06)
    dome_cz = -1.00
    # 12-sided neoclassical drum (Y = 12.05 -> 14.85m)
    b.turn([(4.48, 12.05), (4.42, 12.35), (4.26, 14.62)], PLASTER, (0.0, 0.0, dome_cz), sides=12)
    b.turn([(4.64, 14.58), (4.72, 14.78), (4.54, 14.92)], CREAM, (0.0, 0.0, dome_cz), sides=12)
    # 12 engaged drum columns & ochre clerestory drum window panels
    for i in range(12):
        ang = math.tau * i / 12.0
        cx, cz = 4.38 * math.cos(ang), dome_cz + 4.38 * math.sin(ang)
        b.turn([(0.24, 12.15), (0.20, 14.52), (0.28, 14.64)], CREAM, (cx, 0.0, cz), sides=6)
        ang_mid = ang + math.pi / 12.0
        wx, wz = 4.20 * math.cos(ang_mid), dome_cz + 4.20 * math.sin(ang_mid)
        b.turn([(0.34, 12.65), (0.34, 14.15)], OCHRE, (wx, 0.0, wz), sides=4)

    # Ribbed hemispherical neoclassical dome (Y = 14.88 -> 18.25m)
    dome_profile = [
        (4.36, 14.88),
        (4.18, 15.65),
        (3.72, 16.45),
        (2.96, 17.20),
        (2.02, 17.82),
        (1.16, 18.20),
    ]
    b.turn(dome_profile, PLASTER, (0.0, 0.0, dome_cz), sides=12)
    # 12 raised brass meridian ribs curving over the dome
    for i in range(12):
        ang = math.tau * i / 12.0
        nx, nz = math.cos(ang), math.sin(ang)
        pts = [((r + 0.06) * nx, y, dome_cz + (r + 0.06) * nz) for r, y in dome_profile]
        for p, q in zip(pts, pts[1:]):
            b.rod(p, q, 0.075, BRASS, sides=4)

    # 5. Classical lantern cupola & gilded spire peaking at EXACT Y = 20.000m
    b.turn([(1.24, 18.14), (1.16, 18.30)], CREAM, (0.0, 0.0, dome_cz), sides=8)
    b.turn([(0.82, 18.28), (0.82, 19.04)], OCHRE, (0.0, 0.0, dome_cz), sides=8)
    for i in range(8):
        ang = math.tau * i / 8.0
        cx, cz = 1.04 * math.cos(ang), dome_cz + 1.04 * math.sin(ang)
        b.turn([(0.10, 18.28), (0.09, 19.04)], CREAM, (cx, 0.0, cz), sides=6)
    b.turn([
        (1.18, 19.02),
        (1.04, 19.22),
        (0.68, 19.44),
        (0.28, 19.56),
    ], CREAM, (0.0, 0.0, dome_cz), sides=8)
    b.turn([
        (0.24, 19.54),
        (0.30, 19.66),
        (0.14, 19.76),
        (0.05, 19.86),
        (0.025, 20.000),
    ], BRASS, (0.0, 0.0, dome_cz), sides=8)

    return b.export(out_dir)


def build_algiers_cove_breakwater_rock(out_dir):
    """Dramatic flat-faceted Mediterranean ochre/terracotta coastal reef rock promontory
    (16.00m x 12.00m x 5.40m) shielding West Bathing Cove.
    Canonical slots: Mat_WarmOchre, Mat_CoralTerracotta, Mat_TerracottaDark.
    """
    b = FacetedBuilder("Algiers_CoveBreakwaterRock")

    def add_crag(cx, cz, rx, rz, h, phase, *, sides=8, top_shift=(0.0, 0.0)):
        # 5 stratified irregular angular rings from undercut base to faceted summit
        levels = [
            (0.00, 0.94, 0.00),
            (0.24, 1.04, 0.14),
            (0.56, 0.88, 0.36),
            (0.84, 0.62, 0.68),
            (1.00, 0.30, 1.00),
        ]
        rings = []
        for lvl_idx, (yh, scale, shift_t) in enumerate(levels):
            ring = []
            for i in range(sides):
                ang = math.tau * i / sides + phase + lvl_idx * 0.12
                wobble = (
                    1.0
                    + 0.16 * math.sin(ang * 2.0 + phase * 1.7 + lvl_idx * 0.8)
                    + 0.09 * math.cos(ang * 3.0 - phase * 1.1)
                )
                px = cx + top_shift[0] * shift_t + rx * scale * wobble * math.cos(ang)
                pz = cz + top_shift[1] * shift_t + rz * scale * wobble * math.sin(ang)
                py = h * yh
                if lvl_idx == len(levels) - 1:
                    py += 0.05 * h * math.sin(ang * 2.0 + phase)
                ring.append((px, max(0.0, py), pz))
            rings.append(ring)
        # Stratified Mediterranean rock materials: dark sea-splash base -> coral mid -> sunlit ochre summit
        b.loft(
            rings,
            [TERRA_DARK, TERRA_DARK, CORAL, OCHRE, OCHRE, OCHRE],
            triangulate=True,
        )

    # 9 overlapping sculptural coastal rock masses forming a curving reef promontory
    add_crag(-0.5, -0.3, 4.1, 3.5, 5.35, 0.25, sides=9, top_shift=(-0.3, -0.2))
    add_crag(-4.4, 0.5, 3.4, 2.9, 3.95, 1.10, sides=8, top_shift=(-0.5, 0.2))
    add_crag(-6.2, 1.4, 2.2, 2.2, 2.55, 2.05, sides=7, top_shift=(-0.4, 0.1))
    add_crag(3.8, -0.6, 3.6, 2.8, 3.70, 0.72, sides=8, top_shift=(0.5, -0.2))
    add_crag(6.3, -1.2, 2.1, 2.1, 2.30, 1.85, sides=7, top_shift=(0.4, -0.1))
    add_crag(1.2, 3.1, 3.1, 2.7, 2.95, 2.60, sides=8, top_shift=(0.2, 0.4))
    add_crag(-2.2, -3.2, 3.4, 2.6, 4.10, 0.48, sides=8, top_shift=(-0.2, -0.3))
    add_crag(2.4, -3.4, 2.8, 2.3, 3.15, 1.52, sides=7, top_shift=(0.2, -0.2))
    add_crag(-3.2, 3.2, 2.5, 2.2, 2.15, 2.95, sides=7, top_shift=(-0.2, 0.3))

    # Normalize exact Unity bounding box to 16.00m x 12.00m x 5.40m, bottom-center Y = 0.000
    u_pts = [b2u(v.co.x, v.co.y, v.co.z) for v in b.mesh.verts]
    ux_min, ux_max = min(p.x for p in u_pts), max(p.x for p in u_pts)
    uy_min, uy_max = min(p.y for p in u_pts), max(p.y for p in u_pts)
    uz_min, uz_max = min(p.z for p in u_pts), max(p.z for p in u_pts)
    cx_u = 0.5 * (ux_min + ux_max)
    cz_u = 0.5 * (uz_min + uz_max)
    sx = 16.00 / max(1e-5, ux_max - ux_min)
    sy = 5.40 / max(1e-5, uy_max - uy_min)
    sz = 12.00 / max(1e-5, uz_max - uz_min)
    for v, p in zip(b.mesh.verts, u_pts):
        nx = (p.x - cx_u) * sx
        ny = (p.y - uy_min) * sy
        nz = (p.z - cz_u) * sz
        v.co = u2b(nx, ny, nz)

    return b.export(out_dir)


def build_algiers_changing_cabana_row(out_dir):
    """Row of 3 blue-and-white striped wooden beach changing cabanas
    (4.80m x 2.00m x 2.85m) with pitched striped roofs and louvered doors facing +Z.
    Canonical slots: Mat_CobaltShutter, Mat_CreamStone, Mat_MahoganyWood, Mat_BrassGold.
    """
    b = FacetedBuilder("Algiers_ChangingCabanaRow")

    # 1. Shared cream-stone terrace plinth & mahogany boardwalk front deck step
    b.box(-2.40, 2.40, 0.0, 0.14, -0.94, 0.78, CREAM, bevel=0.014)
    b.box(-2.40, 2.40, 0.0, 0.12, 0.78, 1.00, WOOD, bevel=0.012)

    # 2. Three striped changing cabanas side by side (cx = -1.56, 0.00, +1.56)
    cab_w = 1.50
    z0, z1 = -0.88, 0.76
    y_bot, y_eave = 0.14, 2.18
    y_ridge = 2.79

    for idx, cx in enumerate((-1.56, 0.0, 1.56)):
        x0, x1 = cx - cab_w * 0.5, cx + cab_w * 0.5
        # Striped vertical board walls (6 stripes across rear & outer sides)
        n_stripes = 6
        for k in range(n_stripes):
            smat = COBALT if k % 2 == 0 else CREAM
            # Rear wall (-Z)
            xa = x0 + cab_w * k / n_stripes
            xb = x0 + cab_w * (k + 1) / n_stripes
            b.box(xa, xb, y_bot, y_eave, z0, z0 + 0.08, smat)
            # Side walls (±X)
            za = z0 + (z1 - z0) * k / n_stripes
            zb = z0 + (z1 - z0) * (k + 1) / n_stripes
            b.box(x0, x0 + 0.08, y_bot, y_eave, za, zb, smat)
            b.box(x1 - 0.08, x1, y_bot, y_eave, za, zb, smat)

        # Front wall (+Z) flanking the wooden changing door (striped jambs + transom lintel)
        door_hw = 0.37
        # Left & right front striped jambs
        jamb_w = cab_w * 0.5 - door_hw
        for side in (-1, 1):
            jx0 = x0 if side < 0 else cx + door_hw
            for sub in range(2):
                smat = COBALT if (sub + (0 if side < 0 else 1)) % 2 == 0 else CREAM
                sa = jx0 + jamb_w * sub * 0.5
                sb = jx0 + jamb_w * (sub + 1) * 0.5
                b.box(sa, sb, y_bot, y_eave, z1 - 0.08, z1, smat)
        # Upper front lintel above door
        b.box(cx - door_hw, cx + door_hw, 1.98, y_eave, z1 - 0.08, z1, COBALT)
        # Mahogany door frame perimeter (4 trim strips — leaves striped louvered door leaf open!)
        b.box(cx - door_hw - 0.035, cx - door_hw + 0.02, y_bot, 2.00, z1 - 0.09, z1 + 0.02, WOOD)
        b.box(cx + door_hw - 0.02, cx + door_hw + 0.035, y_bot, 2.00, z1 - 0.09, z1 + 0.02, WOOD)
        b.box(cx - door_hw - 0.035, cx + door_hw + 0.035, 1.95, 2.01, z1 - 0.09, z1 + 0.02, WOOD)
        b.box(cx - door_hw - 0.035, cx + door_hw + 0.035, y_bot, y_bot + 0.04, z1 - 0.09, z1 + 0.02, WOOD)
        # Recessed striped wooden changing door leaf facing +Z
        b.box(cx - door_hw + 0.02, cx + door_hw - 0.02, y_bot + 0.03, 1.96, z1 - 0.10, z1 - 0.025, CREAM)
        # Alternating blue & white vertical door stiles + upper mahogany ventilation louvers
        b.box(cx - door_hw + 0.05, cx - 0.09, y_bot + 0.06, 1.48, z1 - 0.025, z1 + 0.008, COBALT)
        b.box(cx + 0.09, cx + door_hw - 0.05, y_bot + 0.06, 1.48, z1 - 0.025, z1 + 0.008, COBALT)
        b.box(cx - door_hw + 0.03, cx + door_hw - 0.03, 1.48, 1.53, z1 - 0.025, z1 + 0.015, WOOD)
        for slat in range(4):
            sy = 1.56 + slat * 0.092
            b.box(cx - door_hw + 0.06, cx + door_hw - 0.06, sy, sy + 0.055, z1 - 0.025, z1 + 0.018, WOOD)
        # Brass door knob & brass cabin number plaque above door
        b.turn([(0.030, z1 - 0.01), (0.030, z1 + 0.045)], BRASS, (cx + 0.24, 1.04, 0.0), sides=8, axis="z")
        b.box(cx - 0.10, cx + 0.10, 2.03, 2.13, z1 - 0.01, z1 + 0.025, BRASS, bevel=0.005)

        # Mahogany corner posts & top eave fascia trim
        for sx in (x0, x1 - 0.045):
            b.box(sx, sx + 0.045, y_bot, y_eave, z1 - 0.045, z1 + 0.01, WOOD)
            b.box(sx, sx + 0.045, y_bot, y_eave, z0 - 0.01, z0 + 0.045, WOOD)

        # Closed triangular gable tympanums front (+Z) and back (-Z)
        b.extrude_xy([(x0, y_eave - 0.04), (x1, y_eave - 0.04), (cx, y_ridge - 0.04)], z0, z0 + 0.08, CREAM)
        b.extrude_xy([(x0, y_eave - 0.04), (x1, y_eave - 0.04), (cx, y_ridge - 0.04)], z1 - 0.08, z1, CREAM)

        # Pitched striped roof slopes (built as convex quad prisms for crisp flat-faceted stripes!)
        rx0 = -2.40 if idx == 0 else x0 - 0.02
        rx1 = 2.40 if idx == 2 else x1 + 0.02
        rz0, rz1 = -1.00, 0.98
        t_roof = 0.075
        n_rstripes = 6
        for k in range(n_rstripes):
            rmat = COBALT if k % 2 == 0 else CREAM
            za = rz0 + (rz1 - rz0) * k / n_rstripes
            zb = rz0 + (rz1 - rz0) * (k + 1) / n_rstripes
            # Left roof slope (convex quad)
            left_slope = [
                (rx0, y_eave - 0.08),
                (cx, y_ridge - t_roof),
                (cx, y_ridge),
                (rx0, y_eave - 0.08 + t_roof),
            ]
            # Right roof slope (convex quad)
            right_slope = [
                (cx, y_ridge - t_roof),
                (rx1, y_eave - 0.08),
                (rx1, y_eave - 0.08 + t_roof),
                (cx, y_ridge),
            ]
            b.extrude_xy(left_slope, za, zb, rmat)
            b.extrude_xy(right_slope, za, zb, rmat)
        # Mahogany ridge cap & twin brass gable finials peaking at EXACT Y = 2.850m
        b.box(cx - 0.055, cx + 0.055, y_ridge - 0.02, y_ridge + 0.03, rz0, rz1, WOOD, bevel=0.008)
        for fz in (rz0 + 0.08, rz1 - 0.08):
            b.turn([(0.032, y_ridge + 0.01), (0.022, 2.850)], BRASS, (cx, 0.0, fz), sides=6)

    return b.export(out_dir)


def build_algiers_breakwater_quay_wall(out_dir):
    """Modular stone breakwater quay wall & walkable deck (12.00m x 4.20m x 2.80m).
    Walkable stone deck top flush at EXACT Y = 0.000m, battered underwater ashlar apron
    extending down to Y = -2.360m (nearly 1.9m below sea level Y = -0.50m), and
    3 cast-iron harbor mooring bollards rising to Y = +0.440m (exact 2.800m height).
    Canonical slots: Mat_CreamStone, Mat_WarmOchre, Mat_WroughtIron.
    """
    b = FacetedBuilder("Algiers_BreakwaterQuayWall")

    # 1. Walkable flagged stone quay deck flush at EXACT Y = 0.000m (X in [-6.00, +6.00], Z in [-2.10, +2.10])
    # Massive segmented cream-stone coping curb stones along both +Z and -Z quay edges
    n_blocks = 10
    bw = 12.00 / n_blocks
    for i in range(n_blocks):
        x0 = -6.00 + i * bw + (0.0 if i == 0 else 0.008)
        x1 = -6.00 + (i + 1) * bw - (0.0 if i == n_blocks - 1 else 0.008)
        b.box(x0, x1, -0.24, 0.000, 1.46, 2.10, CREAM, bevel=0.016)
        b.box(x0, x1, -0.24, 0.000, -2.10, -1.46, CREAM, bevel=0.016)
        # Central flagged quay pavement slabs (alternating cream & ochre, flush at Y = 0.000m)
        mat_a = OCHRE if i % 2 == 0 else CREAM
        mat_b = CREAM if i % 2 == 0 else OCHRE
        b.box(x0, x1, -0.24, 0.000, 0.008, 1.448, mat_a, bevel=0.010)
        b.box(x0, x1, -0.24, 0.000, -1.448, -0.008, mat_b, bevel=0.010)

    # 2. Battered ashlar stone quay wall apron descending beneath the sea (Y = -0.24 -> -2.360m)
    # Upper tidal stone course (Y = -0.22..-0.96)
    b.loft([
        rectangular_ring(12.00, 4.02, -0.96),
        rectangular_ring(12.00, 3.92, -0.22),
    ], CREAM)
    # Horizontal warm-ochre waterline stringcourse masonry belt (Y = -0.58..-0.42)
    b.box(-6.00, 6.00, -0.58, -0.42, -2.02, 2.02, OCHRE, bevel=0.016)
    # Lower battered submerged apron footing (Y = -2.360..-0.94, expanding cleanly to exact 4.20m D)
    b.loft([
        rectangular_ring(12.00, 4.20, -2.360),
        rectangular_ring(12.00, 4.08, -1.58),
        rectangular_ring(12.00, 4.00, -0.94),
    ], OCHRE)
    # Vertical stone buttress pilaster joints along seaward (+Z) quay face
    for px in (-4.00, 0.0, 4.00):
        b.box(px - 0.18, px + 0.18, -2.34, -0.22, 1.94, 2.08, CREAM, bevel=0.015)

    # 3. Three heavy cast-iron harbor mooring bollards along seaward +Z edge (exact top Y = +0.440m)
    for bx in (-4.20, 0.0, 4.20):
        _iron_bollard(b, bx, 0.000, 1.58, height=0.440)

    # 4. Two cast-iron mooring rings bolted into +Z quay face & iron dockside sea ladder
    for rx in (-2.10, 2.10):
        b.box(rx - 0.14, rx + 0.14, -0.48, -0.26, 1.96, 2.06, IRON, bevel=0.010)
        # Octagonal iron ring hanging from mooring plate
        ring_pts = [
            (rx + 0.12 * math.cos(math.tau * k / 8.0),
             -0.46 + 0.12 * math.sin(math.tau * k / 8.0),
             2.07)
            for k in range(8)
        ]
        for p, q in zip(ring_pts, ring_pts[1:] + ring_pts[:1]):
            b.rod(p, q, 0.018, IRON, sides=4)
    # Seaward iron boat-boarding ladder at X = +5.15
    for lx in (4.95, 5.35):
        b.rod((lx, -1.68, 2.05), (lx, -0.04, 2.05), 0.022, IRON, sides=6)
    for k in range(6):
        ry = -1.52 + k * 0.28
        b.rod((4.95, ry, 2.05), (5.35, ry, 2.05), 0.018, IRON, sides=6)

    return b.export(out_dir)


def build_all_algiers_v3(out_dir):
    return [
        build_algiers_cargo_warehouse(out_dir),
        build_algiers_harbor_lighthouse(out_dir),
        build_algiers_shipping_office(out_dir),
        build_algiers_corniche_balustrade(out_dir),
        build_algiers_hillside_terrace_block(out_dir),
        build_algiers_hillside_stairs(out_dir),
        build_algiers_courthouse_dome(out_dir),
        build_algiers_cove_breakwater_rock(out_dir),
        build_algiers_changing_cabana_row(out_dir),
        build_algiers_breakwater_quay_wall(out_dir),
    ]


def build_all_algiers(out_dir):
    return [
        build_algiers_facade_arcade_unit(out_dir),
        build_algiers_overhanging_balcony(out_dir),
        build_algiers_streetcar(out_dir),
        build_algiers_palm_tree(out_dir),
        build_algiers_bistro_set(out_dir),
        build_algiers_sailboat(out_dir),
        build_algiers_street_lamp(out_dir),
        build_algiers_catenary_arch(out_dir),
        # V2 Belcourt Town Landmarks & Street Details (10)
        build_algiers_exterior_staircase(out_dir),
        build_algiers_tram_bus_stop(out_dir),
        build_algiers_newsstand_kiosk(out_dir),
        build_algiers_cinema_facade(out_dir),
        build_algiers_bathing_jetty_raft(out_dir),
        build_algiers_bathing_raft(out_dir),
        build_algiers_harbor_crane_pier(out_dir),
        build_algiers_alley_arch_bridge(out_dir),
        build_algiers_corner_fountain(out_dir),
        build_algiers_grocer_stall(out_dir),
        # V3 Belcourt Port Town Architectural Additions (10 NEW)
        *build_all_algiers_v3(out_dir),
    ]


if __name__ == "__main__":
    import bmesh
    import bpy

    project_root = os.path.abspath(os.path.join(_SCRIPT_DIR, "..", ".."))
    out_dir = os.path.join(project_root, "Assets", "_Project", "Models", "Scenes")
    os.makedirs(out_dir, exist_ok=True)

    run_all = "--all" in sys.argv
    exported = build_all_algiers(out_dir) if run_all else build_all_algiers_v3(out_dir)

    targets = {
        "Algiers_CargoWarehouse.fbx": (16.00, 10.00, 7.60),
        "Algiers_HarborLighthouse.fbx": (4.40, 4.40, 14.50),
        "Algiers_ShippingOffice.fbx": (12.00, 8.50, 8.80),
        "Algiers_CornicheBalustrade.fbx": (8.00, 0.48, 1.06),
        "Algiers_HillsideTerraceBlock.fbx": (14.00, 9.00, 10.50),
        "Algiers_HillsideStairs.fbx": (3.20, 4.80, 2.40),
        "Algiers_CourthouseDome.fbx": (22.00, 16.00, 20.00),
        "Algiers_CoveBreakwaterRock.fbx": (16.00, 12.00, 5.40),
        "Algiers_ChangingCabanaRow.fbx": (4.80, 2.00, 2.85),
        "Algiers_BreakwaterQuayWall.fbx": (12.00, 4.20, 2.80),
    }

    print(f"\n=== V3 ZONE 2 ALGIERS FBX EXPORT & VERIFICATION ({len(exported)} files) ===")
    errors = []
    for fname in exported:
        fbx_path = os.path.join(out_dir, fname)
        reset_scene()
        bpy.ops.import_scene.fbx(filepath=fbx_path)
        mesh_objs = [o for o in bpy.context.scene.objects if o.type == "MESH"]
        if not mesh_objs:
            errors.append(f"NO MESH: {fname}")
            continue
        u_xs, u_ys, u_zs = [], [], []
        mats = []
        tris = 0
        verts = 0
        inverted = 0
        zero_area = 0
        smooth_faces = 0
        for obj in mesh_objs:
            me = obj.data
            verts += len(me.vertices)
            tris += sum(max(1, len(p.vertices) - 2) for p in me.polygons)
            smooth_faces += sum(1 for p in me.polygons if p.use_smooth)
            for m in me.materials:
                if m is None:
                    errors.append(f"NULL MAT in {fname}")
                    continue
                if m.name not in mats:
                    mats.append(m.name)
                if m.name not in CANONICAL_MATERIALS:
                    errors.append(f"NON-CANONICAL MAT in {fname}: {m.name}")
            bm = bmesh.new()
            bm.from_mesh(me)
            bmesh.ops.transform(bm, matrix=obj.matrix_world, verts=bm.verts)
            bm.verts.ensure_lookup_table()
            bm.faces.ensure_lookup_table()
            for v in bm.verts:
                u = b2u(v.co.x, v.co.y, v.co.z)
                u_xs.append(u.x)
                u_ys.append(u.y)
                u_zs.append(u.z)
            visited = set()
            for f in bm.faces:
                if f.calc_area() < 1e-10:
                    zero_area += 1
                if f in visited:
                    continue
                stack = [f]
                comp = []
                visited.add(f)
                while stack:
                    cur = stack.pop()
                    comp.append(cur)
                    for e in cur.edges:
                        for lf in e.link_faces:
                            if lf not in visited:
                                visited.add(lf)
                                stack.append(lf)
                if all(len(e.link_faces) == 2 for cf in comp for e in cf.edges) and len(comp) >= 4:
                    vol = 0.0
                    for cf in comp:
                        vs = [v.co for v in cf.verts]
                        v0 = vs[0]
                        for k in range(1, len(vs) - 1):
                            vol += v0.dot(vs[k].cross(vs[k + 1])) / 6.0
                    if vol < -1e-7:
                        inverted += 1
            bm.free()

        w = round(max(u_xs) - min(u_xs), 3)
        d = round(max(u_zs) - min(u_zs), 3)
        h = round(max(u_ys) - min(u_ys), 3)
        umin = (round(min(u_xs), 3), round(min(u_ys), 3), round(min(u_zs), 3))
        umax = (round(max(u_xs), 3), round(max(u_ys), 3), round(max(u_zs), 3))

        if inverted > 0:
            errors.append(f"INVERTED NORMALS ({inverted}) in {fname}")
        if smooth_faces > 0:
            errors.append(f"SMOOTH FACES ({smooth_faces}) in {fname}")
        if fname in targets:
            tw, td, th = targets[fname]
            for axis, got, exp in (("W", w, tw), ("D", d, td), ("H", h, th)):
                pct = abs(got - exp) / exp * 100.0
                if pct > 2.0:
                    errors.append(f"DIM {axis} OUT OF TOLERANCE in {fname}: got {got}m vs {exp}m ({pct:.2f}%)")

        print(
            f"  {fname:32s} | V={verts:5d} T={tris:5d} | INV={inverted} Z={zero_area} SM={smooth_faces} | "
            f"W×D×H=({w:.3f}×{d:.3f}×{h:.3f}) | min={umin} max={umax} | mats={mats}"
        )

    if errors:
        print("ERRORS:")
        for e in errors:
            print("  ERROR:", e)
        sys.exit(1)
    print(f"ALL {len(exported)} ZONE 2 ALGIERS FBX ASSETS PASSED VERIFICATION!")
