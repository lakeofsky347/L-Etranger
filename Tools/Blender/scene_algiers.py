"""The sunlit Algiers arcade, ironwork, street furniture and harbor."""

import math

from scene_common import (
    FacetedBuilder, add_cup, add_lantern, arch_profile, chamfered_rectangle, rectangular_ring,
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
        # V2 Belcourt Town Landmarks & Street Details (10 NEW)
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
    ]
