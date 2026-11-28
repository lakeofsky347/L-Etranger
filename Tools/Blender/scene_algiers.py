"""The sunlit Algiers arcade, ironwork, street furniture and harbor."""

import math

from scene_common import (
    FacetedBuilder, add_cup, add_lantern, arch_profile, chamfered_rectangle, rectangular_ring,
)

CREAM = "Mat_CreamStone"
CORAL = "Mat_CoralTerracotta"
SAFFRON = "Mat_SaffronWall"
OCHRE = "Mat_WarmOchre"
WOOD = "Mat_MahoganyWood"
IRON = "Mat_WroughtIron"
BRASS = "Mat_BrassGold"
COBALT = "Mat_CobaltShutter"
TEAL = "Mat_TurquoiseShutter"
GLASS = "Mat_DeepOcean"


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
    ]
