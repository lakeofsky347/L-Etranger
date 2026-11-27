"""The headland and surf, vaulted cell props and camera-relative hand silhouettes."""

import math

from mathutils import Vector

from scene_common import FacetedBuilder, add_lantern, arch_profile, rectangular_ring

CORAL = "Mat_CoralTerracotta"
DARK = "Mat_TerracottaDark"
STONE = "Mat_PrisonStone"
SHADOW = "Mat_PrisonFloor"
IRON = "Mat_WroughtIron"
WOOD = "Mat_MahoganyWood"
WHITE = "Mat_ActorCoolWhite"
SLATE = "Mat_ActorCoolSlate"


def build_beach_coastal_cliff(out_dir):
    b = FacetedBuilder("Beach_CoastalCliff")
    # An open-bottom mouth and a separate inner back wall make this a deep,
    # solid grotto. Half of the opening extends beneath the projecting brow.
    mouth = [(-7.10,0,-4.20),(-6.78,1.37,-4.51),(-6.23,2.66,-4.68),
             (-5.19,3.56,-5.02),(-3.86,4.04,-5.104),(-2.72,3.74,-4.78),
             (-1.71,3.15,-4.42),(-.91,1.79,-3.96),(-.67,0,-3.88)]
    rim = [(-7.61,0,-4.48),(-7.59,1.83,-4.57),(-6.66,3.55,-4.40),
           (-5.43,4.58,-4.86),(-3.92,4.88,-5.01),(-2.20,4.83,-4.79),
           (-.67,3.78,-4.69),(.11,2.16,-4.18),(.49,0,-4.10)]
    ridge = [(-8.107,0,-2.03),(-7.86,2.28,-2.61),(-7.08,4.25,-2.64),
             (-5.54,6.39,-2.59),(-3.87,7.50,-2.47),(-1.16,8.40,-2.19),
             (1.48,7.52,-1.78),(3.71,3.56,-2.26),(5.26,0,-2.95)]
    crown = [(-7.74,0,2.38),(-7.43,2.11,2.51),(-6.65,4.47,2.10),
             (-4.90,6.91,1.52),(-2.83,8.55,1.70),(.54,9.973,2.08),
             (3.14,9.33,2.14),(5.43,5.69,2.65),(7.379,0,2.34)]
    back = [(-7.24,0,5.915),(-6.96,2.39,5.915),(-6.34,4.28,5.915),
            (-4.94,6.52,5.915),(-2.66,8.07,5.915),(.96,8.98,5.915),
            (3.08,8.36,5.915),(5.47,5.01,5.915),(6.98,0,5.915)]
    bend = [(-6.70,0,-1.58),(-6.45,1.20,-1.22),(-5.89,2.32,-1.66),
            (-4.86,2.79,-1.44),(-3.91,3.19,-1.20),(-2.71,3.04,-1.51),
            (-1.97,2.62,-1.34),(-1.33,1.19,-1.10),(-1.04,0,-1.31)]
    recess = [(-6.11,0,1.56),(-5.88,1.06,1.56),(-5.34,1.97,1.56),
              (-4.62,2.35,1.56),(-3.61,2.77,1.56),(-2.91,2.56,1.56),
              (-2.15,1.93,1.56),(-1.63,.89,1.56),(-1.52,0,1.56)]
    loops = [mouth,rim,ridge,crown,back,bend,recess]
    n = len(mouth)
    faces, materials = [], []

    def connect(first, second, side_a, side_b):
        a, c = first*n, second*n
        for i in range(n-1):
            faces.extend([(a+i,a+i+1,c+i),(a+i+1,c+i+1,c+i)])
            materials.extend((side_a[i],side_b[i]))

    dark = [DARK]*8
    lit = [CORAL]*8
    connect(0,1,[DARK,DARK,CORAL,CORAL,DARK,DARK,DARK,DARK],lit)
    connect(1,2,lit,[DARK,CORAL,CORAL,DARK,CORAL,DARK,CORAL,DARK])
    connect(2,3,[CORAL,DARK,CORAL,CORAL,DARK,CORAL,DARK,CORAL],lit)
    connect(3,4,lit,lit)
    connect(0,5,dark,[DARK,DARK,SHADOW,SHADOW,SHADOW,SHADOW,DARK,DARK])
    connect(5,6,[DARK,DARK,SHADOW,SHADOW,SHADOW,SHADOW,DARK,DARK],dark)
    faces.extend([
        tuple(4*n+i for i in range(n)),
        tuple(6*n+i for i in range(n)),
        (0,n,2*n,3*n,4*n,5*n-1,4*n-1,3*n-1,2*n-1,n-1,6*n-1,7*n-1,6*n,5*n),
    ])
    materials.extend([DARK,SHADOW,DARK])
    b.add_mesh([point for loop in loops for point in loop],faces,materials)

    for x,z,w,h in ((-7.55,-4.67,.43,.405),(.755,-4.55,.79,.617)):
        foot = [(-1,-.34),(-.53,-.59),(.69,-.48),(1,.19),(.47,.58),(-.81,.38)]
        b.loft([[(x+u*w*s,y,z+v*w*s) for u,v in foot]
                for s,y in ((.86,0),(1,h*.43),(.52,h))],
               [DARK,DARK,CORAL,CORAL],triangulate=True)
    return b.export(out_dir)


def build_beach_ocean_waves(out_dir):
    b = FacetedBuilder("Beach_OceanWaves")
    sea, deep = "Mat_TurquoiseSea", "Mat_DeepOcean"
    foam, foam_sun = "Mat_CreamStone", "Accent_BladeWhite"
    # The crest doubles back over its front face. Foam follows those same
    # facets, with broad white shoulders breaking into tapered fingers.
    profile = [(-12,.23),(-10.8,.39),(-8.8,.61),(-7.20,1.26),(-5.72,1.81),
               (-5.02,1.76),(-5.25,1.44),(-5.72,1.21),(-4.67,.53),
               (-3.15,.32),(-1.36,.64),(.01,1.22),(1.46,2.10),(2.33,2.03),
               (2.12,1.66),(1.60,1.36),(2.80,.45),(4.88,.21),(6.86,.39),
               (8.37,.99),(9.68,1.27),(10.53,1.19),(10.45,.86),(11.24,.33),
               (12.363,.065)]
    n = len(profile)
    z_rows = [-18,-16.2,-14.7,-12.0,-10.1,-8.6,-6.2,-4.2,-2.7,0,
              2.08,3.50,5.58,7.81,9.30,11.53,13.62,15.31,18]
    points = []
    for row,z in enumerate(z_rows):
        for i,(x,y) in enumerate(profile):
            edge = i in (0,n-1)
            band = 0 if i <= 8 else 1 if i <= 16 else 2
            phase = row*.78 + band*1.7
            stretch = (.69 + .31*(.5+.5*math.sin(phase))) if not edge else 1
            if row == 9 and i == 12:
                stretch = 2.199/2.1
            shift = .68*math.sin(phase+.8) if not edge else 0
            points.append((x+shift,y*stretch,z))
    surface_count = len(points)
    faces, materials = [], []
    for row in range(len(z_rows)-1):
        for i in range(n-1):
            a,c = row*n+i,(row+1)*n+i
            if (row+i)%2:
                faces.extend([(a,a+1,c),(a+1,c+1,c)])
            else:
                faces.extend([(a,a+1,c+1),(a,c+1,c)])
            if i in (4,12,20):
                materials.extend([foam,foam_sun if (row+i)%3 != 1 else foam])
            elif i in (5,13,21):
                materials.extend([foam if row%5 != 0 else deep,deep if row%4 != 2 else foam])
            elif i in (3,11,19):
                materials.extend([sea,foam if (row+i)%4 in (0,1) else sea])
            elif i in (6,7,8,14,15,16,22):
                materials.extend([deep,sea if (i+row)%5 == 0 else deep])
            else:
                materials.extend([sea, deep if (i+row)%4 == 1 else sea])
    perimeter = (list(range(n)) + [row*n+n-1 for row in range(1,len(z_rows))]
                 + list(range(surface_count-2,surface_count-n-1,-1))
                 + [row*n for row in range(len(z_rows)-2,0,-1)])
    # Caps at +/-Z follow the overhang cross-section and close against flat water.
    # A four-corner base avoids repeated vertices beneath curled crest points.
    corners = [(-12,0,-18),(12.363,0,-18),(12.363,0,18),(-12,0,18)]
    points += corners
    a,c,d,e = range(surface_count,surface_count+4)
    faces.extend([tuple(perimeter[:n]+[c,a]),
                  tuple([row*n+n-1 for row in range(len(z_rows))]+[d,c]),
                  tuple(list(range(surface_count-1,surface_count-n-1,-1))+[e,d]),
                  tuple([row*n for row in reversed(range(len(z_rows)))]+[a,e]),
                  (a,c,d,e)])
    materials.extend([deep]*5)
    b.add_mesh(points,faces,materials)
    return b.export(out_dir)


def build_prison_barred_window(out_dir):
    b = FacetedBuilder("Prison_BarredWindow")
    # Interior of the Unity cell is on the negative-Z side of this window.
    inner = arch_profile(0,.146,.953,.940,.549)
    face = arch_profile(0,.108,.950,1.090,.627)
    outer = arch_profile(0,.080,.950,1.232,.710)
    b.arch_band(inner,outer,.081,.252,STONE)
    b.reveal(inner,face,.09,-.237,STONE)
    b.arch_band(face,outer,-.265,-.221,STONE)
    b.box(-1.28,1.28,0,.134,-.29,.30,STONE,bevel=.019)
    for i in range(7):
        x = (i-3)*.253
        y = .953+.549*math.sqrt(1-(x/.94)**2)
        b.box(x-.022,x+.022,.112,y+.023,.032,.087,IRON,bevel=.004)
    b.box(-.967,.967,.665,.718,.024,.091,IRON,bevel=.005)
    return b.export(out_dir)


def build_prison_iron_cot(out_dir):
    b = FacetedBuilder("Prison_IronCot")
    for x in (-.422,.422):
        b.box(x-.028,x+.028,.335,.427,-.991,.991,IRON,bevel=.010)
        for z in (-.945,.945):
            b.turn([(.044,0),(.044,.031),(.029,.064),(.029,.645 if z > 0 else .958)],IRON,(x,0,z))
            if z < 0:
                b.turn([(.041,.938),(.037,.975),(.018,1.002)],IRON,(x,0,z))
    for z in (-.989,.989):
        b.box(-.468,.468,.354,.447,z-.04,z+.04,IRON,bevel=.008)
    for z,top in ((-.946,.948),(.946,.635)):
        bend = [(-.434,top-.039),(-.37,top+.002),(-.215,top+.034),
                (.215,top+.034),(.37,top+.002),(.434,top-.039)]
        lower = [(x,y-.039) for x,y in bend]
        b.arch_band(lower,bend,z-.026,z+.026,IRON)
        for x in (-.267,0,.267):
            b.rod((x,.401,z),(x,top+.013,z),.014,IRON,sides=4)
    b.box(-.457,.457,.394,.482,-.962,.953,STONE,bevel=.021)
    b.box(-.479,.479,.467,.618,-.959,.953,SLATE,bevel=.035)
    b.loft([rectangular_ring(.570,.322,.600,0,-.690,.063),
            rectangular_ring(.583,.345,.657,0,-.707,.070),
            rectangular_ring(.473,.283,.704,0,-.716,.069)],WHITE,triangulate=True)
    # One wool fold crosses the mattress and hangs over the bedside.
    blanket = [(.603,-.068),(.657,-.068),(.669,.051),(.652,.109),
               (.655,.677),(.624,.744),(.535,.776),(.522,.736),(.589,.700),(.604,.617)]
    b.extrude_yz(blanket,-.318,.467,WHITE)
    b.extrude_xy([(.412,.656),(.465,.649),(.475,.611),(.475,.485),
                  (.448,.465),(.435,.562),(.400,.610)],-.056,.695,WHITE)
    return b.export(out_dir)


def build_prison_stone_door_and_lantern(out_dir):
    b = FacetedBuilder("Prison_StoneDoorAndLantern")
    x = -.085
    inner = arch_profile(x,.062,1.819,.441,.460)
    lip = arch_profile(x,.052,1.819,.485,.515)
    outer = arch_profile(x,.045,1.819,.640,.722)
    b.extrude_xy(inner,-.121,.047,WOOD)
    b.reveal(inner,lip,.046,.119,STONE)
    b.arch_band(lip,outer,-.152,.145,STONE)
    b.box(-.725,.593,0,.082,-.152,.161,STONE,bevel=.013)
    for y in (.48,1.38):
        b.box(-.501,.325,y-.04,y+.04,.038,.081,IRON,bevel=.007)
    for px in (-.363,-.176,.014,.201):
        b.box(px-.005,px+.005,.102,1.813,.045,.053,DARK)
    b.box(.202,.314,.959,1.126,.044,.101,IRON,bevel=.012)
    b.rod((.230,1.040,.103),(.312,1.040,.103),.015,"Mat_BrassGold",sides=6)
    b.box(.581,.727,1.616,2.231,-.152,.026,STONE,bevel=.012)
    b.rod((.639,2.085,-.010),(.639,2.155,.126),.014,IRON)
    add_lantern(b,.639,.122,1.750,2.155,.067,cap_material="Mat_BrassGold")
    return b.export(out_dir)


def _build_fp_hand(out_dir, is_left):
    b = FacetedBuilder("FP_LeftHand" if is_left else "FP_RightHand")
    mirror = 1 if is_left else -1
    roll = math.radians(-14 if is_left else 15)

    def posed(p):
        x,y,z = p
        x *= mirror
        return (x*math.cos(roll)-y*math.sin(roll),x*math.sin(roll)+y*math.cos(roll),z)

    b.loft([[posed((r*math.cos(math.tau*i/10),h*math.sin(math.tau*i/10)+y,z))
             for i in range(10)] for z,r,h,y in
            ((-.290,.041,.036,-.010),(-.103,.034,.025,-.005),
             (-.093,.038,.029,-.004),(-.055,.037,.029,-.004),
             (-.049,.034,.025,-.004))],SLATE)

    knuckles = [-.038,-.023,-.020,-.004,-.001,.015,.019,.037]
    depth = [.082,.087,.089,.096,.096,.102,.102,.096]
    contour = [.41,.79,.83,1,1,.97,.90,.46]
    stations = [(-.055,.68,.012,-.015),(.004,.73,.017,-.018),
                (.041,.99,.024,-.022),(.071,1.08,.022,-.018)]
    points = []
    for z,w,upper,lower in stations:
        points.extend([(x*w,upper*h,z) for x,h in zip(knuckles,contour)])
        points.extend([(x*w,lower*h,z) for x,h in reversed(list(zip(knuckles,contour)))])
    points += [(x,h*.021,z) for x,h,z in zip(knuckles,contour,depth)]
    points += [(x,h*(-.013),z) for x,h,z in reversed(list(zip(knuckles,contour,depth)))]
    n = 16
    faces = [tuple(range(n))]
    for level in range(len(stations)):
        a,c = level*n,(level+1)*n
        for i in range(n):
            if level == 2 and i == 7:
                continue
            j = (i+1)%n
            faces.append((a+i,a+j,c+j,c+i))

    def branch(root, rings):
        previous = root
        for ring in rings:
            start = len(points)
            points.extend(ring)
            for i in range(4):
                j = (i+1)%4
                faces.append((previous[i],previous[j],start+j,start+i))
            previous = list(range(start,start+4))
        faces.append(tuple(previous))

    if is_left:
        finger_shapes = [
            [(-.038,-.009,.115),(-.043,-.028,.137),(-.043,-.038,.144)],
            [(-.013,.001,.131),(-.018,-.019,.158),(-.019,-.034,.168)],
            [(.008,.006,.143),(.007,-.008,.172),(.007,-.022,.188),(.007,-.024,.191)],
            [(.033,.010,.135),(.038,-.003,.164),(.040,-.017,.181)],
        ]
    else:
        finger_shapes = [
            [(-.032,-.007,.111),(-.027,-.025,.117),(-.019,-.036,.105)],
            [(-.010,.001,.131),(-.003,-.026,.136),(.006,-.043,.116)],
            [(.009,.005,.144),(.021,-.020,.147),(.035,-.038,.127)],
            [(.030,.012,.131),(.035,.004,.157),(.035,-.013,.178)],
        ]
    last = 4*n
    for i in range(7):
        root = [last+i,last+i+1,last+14-i,last+15-i]
        if i%2:
            faces.append(tuple(root))
            continue
        shape = finger_shapes[i//2]
        prior = Vector(((knuckles[i]+knuckles[i+1])/2,0,(depth[i]+depth[i+1])/2))
        rings = []
        for step,center in enumerate(shape):
            p = Vector(center)
            after = Vector(shape[step+1]) if step+1 < len(shape) else p
            tangent = (after-prior).normalized()
            side = Vector((1,0,0))
            up = tangent.cross(side).normalized()
            rx = (.0083,.0074,.0059,.0036)[step]
            if step == len(shape)-1:
                rx *= .76
            rings.append([p+rx*(sx*side+sy*up*.82) for sx,sy in
                          ((-.76,.94),(.82,.86),(.86,-.80),(-.89,-.65))])
            prior = p
        branch(root,rings)

    thumb = [(.049,-.002,.070),(.054,.004,.095),(.047,.012,.119),(.036,.012,.128)]
    if not is_left:
        thumb[-2:] = [(.042,.023,.105),(.026,.026,.116)]
    rings = []
    for i,(x,y,z) in enumerate(thumb):
        w = (.010,.010,.008,.0048)[i]
        rings.append([(x-w*.36,y+w*.66,z-w),(x+w*.23,y-w*.75,z-w*.82),
                      (x+w*.55,y-w*.56,z+w*.83),(x-w*.38,y+w*.65,z+w*.91)])
    branch([2*n+7,2*n+8,3*n+8,3*n+7],rings)
    b.add_mesh([posed(p) for p in points],faces,WHITE)
    return b.export(out_dir)


def build_fp_revolver(out_dir):
    b = FacetedBuilder("FP_Revolver")
    metal, grip = "Mat_Gunmetal", "Mat_RevolverGrip"
    grip_profile = [(-.035,-.052),(-.046,-.018),(-.060,-.022),
                    (-.101,-.046),(-.099,-.066),(-.077,-.061)]
    b.loft([[(x,y,z) for y,z in grip_profile] for x in (-.015,.015)],grip)
    b.extrude_yz([(-.044,-.054),(-.034,-.040),(-.015,-.036),
                  (.005,-.012),(.053,-.013),(.069,-.034),
                  (.060,-.055),(.033,-.063),(.002,-.060)],-.015,.015,metal)
    b.turn([(.017,-.011),(.023,-.002),(.023,.071),(.018,.081)],
           metal,(0,.035,0),sides=8,axis="z")
    b.extrude_yz([(.002,.022),(.010,.083),(.026,.096),(.067,.091),
                  (.068,-.026),(.049,-.035),(.013,-.023)],-.012,.012,metal)
    b.turn([(.014,.079),(.013,.095),(.013,.178),(.011,.188)],
           metal,(0,.043,0),sides=8,axis="z")
    b.box(-.008,.008,.052,.067,.076,.181,metal,bevel=.002)
    b.extrude_yz([(.065,.153),(.079,.176),(.079,.181),(.065,.182)],-.005,.005,metal)
    b.turn([(.006,.187),(.006,.188)],"Mat_PrisonFloor",(0,.043,0),sides=8,axis="z")
    guard_inner = [(-.014,-.029),(-.034,-.017),(-.031,.019),(-.018,.034)]
    guard_outer = [(-.017,-.038),(-.043,-.022),(-.040,.025),(-.017,.043)]
    b.extrude_yz(guard_inner + guard_outer[::-1],-.006,.006,metal)
    return b.export(out_dir)


def build_fp_cigarette(out_dir):
    b = FacetedBuilder("FP_Cigarette")
    b.turn([(.0046,0),(.0047,.001),(.0047,.024),(.0047,.079),
            (.005,.084),(.0044,.088),(.0015,.091)],
           ["Mat_WarmOchre","Mat_WarmOchre","Mat_WarmOchre","Mat_CreamStone",
            SLATE,"Accent_NurseRed","Accent_NurseRed","Accent_SunGold"],sides=8,axis="z")
    return b.export(out_dir)


def build_all_beach_prison_fp(out_dir):
    return [
        build_beach_coastal_cliff(out_dir),
        build_beach_ocean_waves(out_dir),
        build_prison_barred_window(out_dir),
        build_prison_iron_cot(out_dir),
        build_prison_stone_door_and_lantern(out_dir),
        _build_fp_hand(out_dir,True),
        _build_fp_hand(out_dir,False),
        build_fp_revolver(out_dir),
        build_fp_cigarette(out_dir),
    ]
