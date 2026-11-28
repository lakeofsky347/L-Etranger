"""The headland and surf, vaulted cell props and camera-relative hand silhouettes."""

import math
import os

import bmesh
import bpy
from mathutils import Vector

from scene_common import (
    FacetedBuilder, add_lantern, arch_profile, get_material,
    rectangular_ring, reset_scene, u2b,
)

CORAL = "Mat_CoralTerracotta"
DARK = "Mat_TerracottaDark"
OCHRE = "Mat_WarmOchre"
STONE = "Mat_PrisonStone"
SHADOW = "Mat_PrisonFloor"
IRON = "Mat_WroughtIron"
WOOD = "Mat_MahoganyWood"
WHITE = "Mat_ActorCoolWhite"
SLATE = "Mat_ActorCoolSlate"


def build_beach_coastal_cliff(out_dir):
    b = FacetedBuilder("Beach_CoastalCliff")
    # Layered stepped terracotta & ochre Mediterranean sea-erosion headland.
    # Solid stratified limestone/sandstone benches (zero hollow dark-purple cave, zero stray floating rocks).
    def add_stratum(y0, y1, ring0, ring1, mat_side, mat_top):
        b.loft(
            [[(x, y0, z) for x, z in ring0], [(x, y1, z) for x, z in ring1]],
            [DARK, mat_side, mat_top],
            triangulate=True,
        )

    # Tier 1: Wide grounded wave-cut plinth (y = 0.0 -> 1.85m), anchored firmly below sand dunes
    r1_bot = [
        (-7.40, -3.90), (-5.20, -4.45), (-2.20, -4.25), (0.80, -4.35),
        (3.80, -3.70), (6.60, -2.20), (7.30, 1.90), (6.90, 5.80),
        (1.20, 5.90), (-4.20, 5.85), (-7.20, 5.60), (-7.85, 1.40),
    ]
    r1_top = [
        (-7.15, -3.55), (-4.95, -4.05), (-2.05, -3.80), (0.90, -3.95),
        (3.55, -3.35), (6.20, -1.85), (7.05, 1.95), (6.75, 5.75),
        (1.20, 5.85), (-4.10, 5.80), (-7.00, 5.55), (-7.60, 1.45),
    ]
    add_stratum(0.00, 1.85, r1_bot, r1_top, DARK, OCHRE)

    # Tier 2: Sunlit ochre sea-erosion bench with subtle undercut wave notch (y = 1.78 -> 3.65m)
    r2_bot = [
        (-6.85, -3.35), (-4.60, -3.85), (-1.90, -3.55), (0.85, -3.70),
        (3.30, -3.05), (5.80, -1.40), (6.75, 2.00), (6.55, 5.70),
        (1.15, 5.80), (-3.95, 5.75), (-6.80, 5.45), (-7.35, 1.45),
    ]
    r2_top = [
        (-6.60, -3.70), (-4.35, -4.25), (-1.60, -4.00), (1.10, -3.95),
        (3.55, -3.20), (5.55, -1.25), (6.45, 2.05), (6.35, 5.65),
        (1.10, 5.75), (-3.85, 5.70), (-6.60, 5.35), (-7.15, 1.40),
    ]
    add_stratum(1.78, 3.65, r2_bot, r2_top, CORAL, OCHRE)

    # Tier 3: Projecting Mediterranean sandstone brow casting crisp shade along lower beach (y = 3.55 -> 5.70m)
    r3_bot = [
        (-6.40, -3.55), (-4.10, -4.15), (-1.45, -3.90), (1.20, -3.75),
        (3.40, -2.95), (5.20, -0.95), (6.10, 2.15), (6.05, 5.60),
        (1.05, 5.70), (-3.70, 5.65), (-6.35, 5.25), (-6.90, 1.40),
    ]
    r3_top = [
        (-5.85, -2.75), (-3.65, -3.35), (-1.10, -3.15), (1.40, -2.95),
        (3.35, -2.15), (4.85, -0.40), (5.70, 2.25), (5.75, 5.55),
        (1.00, 5.65), (-3.55, 5.60), (-6.00, 5.10), (-6.50, 1.50),
    ]
    add_stratum(3.55, 5.70, r3_bot, r3_top, CORAL, OCHRE)

    # Tier 4: Stepped terracotta cliff wall rising toward crown (y = 5.60 -> 7.85m)
    r4_bot = [
        (-5.40, -2.35), (-3.25, -2.90), (-0.80, -2.65), (1.50, -2.45),
        (3.25, -1.55), (4.45, 0.15), (5.20, 2.40), (5.30, 5.45),
        (0.90, 5.60), (-3.30, 5.50), (-5.50, 4.95), (-5.90, 1.55),
    ]
    r4_top = [
        (-4.50, -1.65), (-2.45, -2.10), (-0.25, -1.95), (1.65, -1.75),
        (3.15, -0.80), (4.05, 0.70), (4.65, 2.55), (4.75, 5.35),
        (0.85, 5.50), (-2.95, 5.40), (-4.80, 4.75), (-5.10, 1.70),
    ]
    add_stratum(5.60, 7.85, r4_bot, r4_top, DARK, CORAL)

    # Tier 5: Sun-bleached upper headland crown plateau (y = 7.75 -> 9.65m)
    r5_bot = [
        (-3.60, -1.10), (-1.65, -1.55), (0.35, -1.35), (1.90, -1.05),
        (3.10, 0.10), (3.85, 2.35), (4.00, 5.15), (0.75, 5.35),
        (-2.45, 5.20), (-3.95, 4.20), (-4.20, 1.75),
    ]
    r5_top = [
        (-2.30, -0.15), (-0.80, -0.45), (0.70, -0.25), (1.85, 0.15),
        (2.65, 1.10), (3.10, 2.65), (3.20, 4.75), (0.65, 4.95),
        (-1.80, 4.75), (-2.85, 3.65), (-3.00, 1.85),
    ]
    add_stratum(7.75, 9.65, r5_bot, r5_top, CORAL, OCHRE)

    # Grounded stepped scree boulders fused tightly against the right-front cliff toe (NO floating left boulder!)
    for x, z, w, h, mat in (
        (-3.85, -4.15, 1.15, 0.92, OCHRE),
        (1.65, -4.05, 1.25, 0.85, CORAL),
        (4.35, -3.20, 1.10, 0.74, DARK),
    ):
        foot = [(-1.0, -.42), (-.48, -.68), (.65, -.56), (1.0, .14), (.52, .62), (-.78, .44)]
        b.loft([[(x + u*w*s, y, z + v*w*s) for u, v in foot]
                for s, y in ((1.00, 0.0), (0.88, h*0.52), (0.48, h))],
               [DARK, DARK, mat, OCHRE], triangulate=True)

    return b.export(out_dir)


def build_beach_ocean_waves(out_dir):
    b = FacetedBuilder("Beach_OceanWaves")
    sea, deep = "Mat_TurquoiseSea", "Mat_DeepOcean"
    foam, foam_sun = "Mat_CreamStone", "Accent_BladeWhite"
    # Three curling Mediterranean wave bands ending in a crisp, cleanly angled plunging foam
    # shoreline edge (descending decisively from y=+0.56m above SandDunes down to y=-0.32m below
    # dune troughs over ~1.1m horizontal run) so the surf enters the sloped sand cleanly with
    # ZERO coplanar Z-clipping or alternating sand/water triangle checkerboarding!
    profile = [
        (-12.0, .24), (-10.8, .40), (-8.8, .62), (-7.20, 1.26), (-5.72, 1.81),
        (-5.02, 1.76), (-5.25, 1.44), (-5.72, 1.21), (-4.67, .55),
        (-3.15, .36), (-1.36, .66), (.01, 1.24), (1.46, 2.02), (2.33, 1.94),
        (2.12, 1.58), (1.60, 1.28), (2.80, .52), (4.65, .36), (6.35, .52),
        (7.70, .92), (8.60, 1.02), (9.35, .78), (9.95, .54), (10.55, .10),
        (11.15, -.34),
    ]
    n = len(profile)
    # Finer Z subdivision (29 rows, ~1.28m spacing) for a graceful, clean Faceted shoreline contour
    z_rows = [round(-18.0 + 36.0 * k / 28.0, 3) for k in range(29)]
    points = []
    for row, z in enumerate(z_rows):
        for i, (x, y) in enumerate(profile):
            edge = i in (0, n - 1)
            shore_lip = i >= n - 3
            band = 0 if i <= 8 else 1 if i <= 16 else 2
            phase = row * .52 + band * 1.7
            if edge:
                stretch = 1.0
            elif shore_lip:
                # Keep plunging foam lip angle steep & consistent along Z (zero flattening into sand!)
                stretch = 1.0
            else:
                stretch = .74 + .26 * (.5 + .5 * math.sin(phase))
            if row == 14 and i == 12:
                stretch = 2.15 / 2.02
            if i == 0:
                shift = 0.0
            elif shore_lip:
                # Smooth natural bay curve along the plunging shoreline contour
                shift = 0.45 * math.sin(row * 0.36 + 0.4)
            else:
                shift = .62 * math.sin(phase + .8)
            points.append((x + shift, y * stretch, z))
    surface_count = len(points)
    faces, materials = [], []
    for row in range(len(z_rows) - 1):
        for i in range(n - 1):
            a, c = row * n + i, (row + 1) * n + i
            if (row + i) % 2:
                faces.extend([(a, a + 1, c), (a + 1, c + 1, c)])
            else:
                faces.extend([(a, a + 1, c + 1), (a, c + 1, c)])
            if i in (4, 12, 20):
                materials.extend([foam, foam_sun if (row + i) % 3 != 1 else foam])
            elif i in (5, 13, 21):
                materials.extend([foam if row % 5 != 0 else deep, deep if row % 4 != 2 else foam])
            elif i in (3, 11, 19):
                materials.extend([sea, foam if (row + i) % 4 in (0, 1) else sea])
            elif i in (22, 23):
                # Clean crisp sunlit white-foam shoreline lip plunging cleanly into the sand
                materials.extend([foam, foam_sun if (row + i) % 2 == 0 else foam])
            elif i in (6, 7, 8, 14, 15, 16):
                materials.extend([deep, sea if (i + row) % 5 == 0 else deep])
            else:
                materials.extend([sea, deep if (i + row) % 4 == 1 else sea])
    perimeter = (list(range(n)) + [row * n + n - 1 for row in range(1, len(z_rows))]
                 + list(range(surface_count - 2, surface_count - n - 1, -1))
                 + [row * n for row in range(len(z_rows) - 2, 0, -1)])
    # Close base cleanly at y = -0.50m well below plunging shoreline edge (-0.34m)
    base_y = -0.50
    corners = [(-12.0, base_y, -18.0), (points[n - 1][0], base_y, -18.0),
               (points[surface_count - 1][0], base_y, 18.0), (-12.0, base_y, 18.0)]
    points += corners
    a, c, d, e = range(surface_count, surface_count + 4)
    faces.extend([tuple(perimeter[:n] + [c, a]),
                  tuple([row * n + n - 1 for row in range(len(z_rows))] + [d, c]),
                  tuple(list(range(surface_count - 1, surface_count - n - 1, -1)) + [e, d]),
                  tuple([row * n for row in reversed(range(len(z_rows)))] + [a, e]),
                  (a, c, d, e)])
    materials.extend([deep] * 5)
    b.add_mesh(points, faces, materials)
    return b.export(out_dir)


def build_prison_barred_window(out_dir):
    b = FacetedBuilder("Prison_BarredWindow")
    # Interior of the Unity cell is on the negative-Z side of this window.
    # Wall cutout in Unity is x in [-1.20, 1.20], y in [0.00, 1.61] (local to window at y=1.50).
    inner = arch_profile(0, .146, .953, .940, .549)
    face = arch_profile(0, .108, .950, 1.090, .627)
    outer = arch_profile(0, .080, .950, 1.232, .710)
    b.arch_band(inner, outer, .081, .252, STONE)
    b.reveal(inner, face, .09, -.237, STONE)
    b.arch_band(face, outer, -.265, -.221, STONE)
    # Solid stone masonry spandrels flush with wall filling full outer rectangle x in [-1.26, 1.26], y in [0, 1.66]
    # so ZERO sky leaks through top-left or top-right corners of the rectangular wall cutout!
    b.arch_spandrel(outer, -1.26, 1.26, 1.66, -0.22, 0.24, STONE)
    b.box(-1.28, 1.28, 0.0, .134, -.29, .30, STONE, bevel=.019)
    for i in range(7):
        x = (i - 3) * .253
        y = .953 + .549 * math.sqrt(1 - (x / .94) ** 2)
        b.box(x - .022, x + .022, .112, y + .023, .032, .087, IRON, bevel=.004)
    b.box(-.967, .967, .665, .718, .024, .091, IRON, bevel=.005)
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
    """Build a rigged 12-bone Generic-ready faceted first-person hand with exact per-vertex skin weights.

    Armature hierarchy (canonical bone names for Unity Generic rig finger posing):
      Forearm
        └── Hand
              ├── Thumb_01 -> Thumb_02
              ├── Index_01 -> Index_02
              ├── Middle_01 -> Middle_02
              ├── Ring_01 -> Ring_02
              └── Pinky_01 -> Pinky_02
    """
    name = "FP_LeftHand" if is_left else "FP_RightHand"
    b = FacetedBuilder(name)
    mirror = 1 if is_left else -1
    roll = math.radians(-14 if is_left else 14)

    def posed(p):
        x, y, z = p
        x *= mirror
        return (x * math.cos(roll) - y * math.sin(roll),
                x * math.sin(roll) + y * math.cos(roll), z)

    # Track per-vertex skin weights as list of {bone_name: weight} aligned with bm.verts creation order
    vert_weights = []

    def record_loft_weights(rings, ring_weight_specs):
        for ring, wspec in zip(rings, ring_weight_specs):
            for _ in ring:
                vert_weights.append(dict(wspec))

    # 1. Forearm sleeve cuff (SLATE)
    sleeve_stations = [
        (-.290, .041, .036, -.010, {"Forearm": 1.0}),
        (-.103, .034, .025, -.005, {"Forearm": 1.0}),
        (-.093, .038, .029, -.004, {"Forearm": 1.0}),
        (-.055, .037, .029, -.004, {"Forearm": 0.65, "Hand": 0.35}),
        (-.049, .034, .025, -.004, {"Forearm": 0.40, "Hand": 0.60}),
    ]
    sleeve_rings = [
        [posed((r * math.cos(math.tau * i / 10), h * math.sin(math.tau * i / 10) + y, z))
         for i in range(10)]
        for z, r, h, y, _ in sleeve_stations
    ]
    b.loft(sleeve_rings, SLATE)
    record_loft_weights(sleeve_rings, [st[4] for st in sleeve_stations])

    # 2. Sculpted faceted plaster palm + 4 fingers + thumb (WHITE) in clean neutral relaxed rest pose
    knuckles = [-.038, -.023, -.020, -.004, -.001, .015, .019, .037]
    depth = [.082, .087, .089, .096, .096, .102, .102, .096]
    contour = [.41, .79, .83, 1.0, 1.0, .97, .90, .46]
    stations = [
        (-.055, .68, .012, -.015, {"Forearm": 0.45, "Hand": 0.55}),
        (.004,  .73, .017, -.018, {"Hand": 1.0}),
        (.041,  .99, .024, -.022, {"Hand": 1.0}),
        (.071, 1.08, .022, -.018, {"Hand": 1.0}),
    ]
    points = []
    hand_weights = []
    for z, w, upper, lower, wspec in stations:
        for x, h in zip(knuckles, contour):
            points.append((x * w, upper * h, z))
            hand_weights.append(dict(wspec))
        for x, h in reversed(list(zip(knuckles, contour))):
            points.append((x * w, lower * h, z))
            hand_weights.append(dict(wspec))
    # Knuckle ridge ring (level 4)
    for x, h, z in zip(knuckles, contour, depth):
        points.append((x, h * .021, z))
        hand_weights.append({"Hand": 1.0})
    for x, h, z in reversed(list(zip(knuckles, contour, depth))):
        points.append((x, h * (-.013), z))
        hand_weights.append({"Hand": 1.0})

    n = 16
    faces = [tuple(range(n))]
    for level in range(len(stations)):
        a, c = level * n, (level + 1) * n
        for i in range(n):
            if level == 2 and i == 7:
                continue
            j = (i + 1) % n
            faces.append((a + i, a + j, c + j, c + i))

    def branch(root, rings, ring_wspecs):
        previous = root
        for ring, wspec in zip(rings, ring_wspecs):
            start = len(points)
            points.extend(ring)
            for _ in ring:
                hand_weights.append(dict(wspec))
            for i in range(4):
                j = (i + 1) % 4
                faces.append((previous[i], previous[j], start + j, start + i))
            previous = list(range(start, start + 4))
        faces.append(tuple(previous))

    # Clean neutral relaxed rest pose for BOTH hands (ideal for Generic bone posing into any grip!)
    # Order matches knuckles pairs: 0=Pinky (x=-0.030), 1=Ring (x=-0.012), 2=Middle (x=+0.007), 3=Index (x=+0.028)
    finger_specs = [
        ("Pinky",  [(-.036, -.005, .114), (-.039, -.014, .136), (-.040, -.024, .150)]),
        ("Ring",   [(-.013,  .001, .130), (-.015, -.009, .156), (-.016, -.020, .172)]),
        ("Middle", [( .008,  .005, .140), ( .008, -.005, .168), ( .008, -.017, .188)]),
        ("Index",  [( .031,  .007, .134), ( .033, -.003, .162), ( .034, -.014, .180)]),
    ]
    bone_defs = {
        "Forearm": (posed((0.0, -0.007, -0.275)), posed((0.0, -0.004, -0.045)), None),
        "Hand":    (posed((0.0, -0.004, -0.045)), posed((0.0,  0.002,  0.088)), "Forearm"),
    }

    last = 4 * n
    for i in range(7):
        root = [last + i, last + i + 1, last + 14 - i, last + 15 - i]
        if i % 2:
            faces.append(tuple(root))
            continue
        fname, shape = finger_specs[i // 2]
        mcp = Vector(((knuckles[i] + knuckles[i + 1]) / 2.0, 0.002, (depth[i] + depth[i + 1]) / 2.0))
        pip = Vector(shape[0])
        dip = Vector(shape[1])
        tip = Vector(shape[2])
        bone_defs[f"{fname}_01"] = (posed(mcp), posed(pip), "Hand")
        bone_defs[f"{fname}_02"] = (posed(pip), posed(tip), f"{fname}_01")

        # Blend knuckle root vertices lightly into Finger_01 so bending at MCP deforms cleanly
        for ridx in root:
            hand_weights[ridx] = {"Hand": 0.65, f"{fname}_01": 0.35}

        prior = mcp
        rings = []
        ring_wspecs = [
            {f"{fname}_01": 0.85, f"{fname}_02": 0.15},  # PIP ring
            {f"{fname}_01": 0.15, f"{fname}_02": 0.85},  # DIP ring
            {f"{fname}_02": 1.0},                        # Tip ring
        ]
        for step, center in enumerate(shape):
            p = Vector(center)
            after = Vector(shape[step + 1]) if step + 1 < len(shape) else p
            tangent = (after - prior).normalized()
            side = Vector((1, 0, 0))
            up = tangent.cross(side).normalized()
            rx = (.0083, .0072, .0054)[step]
            if step == len(shape) - 1:
                rx *= .78
            rings.append([p + rx * (sx * side + sy * up * .82) for sx, sy in
                          ((-.76, .94), (.82, .86), (.86, -.80), (-.89, -.65))])
            prior = p
        branch(root, rings, ring_wspecs)

    # Thumb in clean neutral open rest pose
    thumb = [(.049, -.002, .068), (.055, .004, .094), (.052, .011, .118), (.044, .012, .131)]
    thumb_root = [2 * n + 7, 2 * n + 8, 3 * n + 8, 3 * n + 7]
    for ridx in thumb_root:
        hand_weights[ridx] = {"Hand": 0.60, "Thumb_01": 0.40}
    bone_defs["Thumb_01"] = (posed((.039, -.003, .052)), posed(thumb[1]), "Hand")
    bone_defs["Thumb_02"] = (posed(thumb[1]), posed(thumb[3]), "Thumb_01")

    thumb_rings = []
    thumb_wspecs = [
        {"Thumb_01": 1.0},
        {"Thumb_01": 0.60, "Thumb_02": 0.40},
        {"Thumb_02": 1.0},
        {"Thumb_02": 1.0},
    ]
    for i, (x, y, z) in enumerate(thumb):
        w = (.010, .0096, .0078, .0048)[i]
        thumb_rings.append([(x - w * .36, y + w * .66, z - w),
                            (x + w * .23, y - w * .75, z - w * .82),
                            (x + w * .55, y - w * .56, z + w * .83),
                            (x - w * .38, y + w * .65, z + w * .91)])
    branch(thumb_root, thumb_rings, thumb_wspecs)

    b.add_mesh([posed(p) for p in points], faces, WHITE)
    vert_weights.extend(hand_weights)

    # Build Blender Scene with Mesh + 12-bone Armature + Exact Skin Weights
    reset_scene()
    bmesh.ops.triangulate(b.mesh, faces=list(b.mesh.faces), quad_method="SHORT_EDGE")
    bmesh.ops.recalc_face_normals(b.mesh, faces=list(b.mesh.faces))

    mesh = bpy.data.meshes.new(name)
    b.mesh.to_mesh(mesh)
    b.mesh.free()
    for mname in b.materials:
        mesh.materials.append(get_material(mname))
    mesh.polygons.foreach_set("use_smooth", [False] * len(mesh.polygons))
    mesh.update()

    # Create lightweight 12-bone Armature in Blender space (via u2b)
    arm_data = bpy.data.armatures.new(f"{name}_Rig")
    arm_obj = bpy.data.objects.new(f"{name}_Armature", arm_data)
    bpy.context.collection.objects.link(arm_obj)
    bpy.context.view_layer.objects.active = arm_obj
    bpy.ops.object.mode_set(mode="EDIT")

    bone_order = [
        "Forearm", "Hand",
        "Thumb_01", "Thumb_02",
        "Index_01", "Index_02",
        "Middle_01", "Middle_02",
        "Ring_01", "Ring_02",
        "Pinky_01", "Pinky_02",
    ]
    ebones = {}
    # Align finger bone roll so local +X points across knuckles (consistent finger curl hinge axis)
    palm_side = u2b(mirror, 0.0, 0.0)
    for bname in bone_order:
        u_head, u_tail, pname = bone_defs[bname]
        eb = arm_data.edit_bones.new(bname)
        eb.head = u2b(*u_head)
        eb.tail = u2b(*u_tail)
        eb.align_roll(u2b(0.0, 1.0, 0.0))  # align bone +Z toward dorsal back-of-hand (+Y Unity)
        if pname and pname in ebones:
            eb.parent = ebones[pname]
        ebones[bname] = eb

    bpy.ops.object.mode_set(mode="OBJECT")

    mesh_obj = bpy.data.objects.new(name, mesh)
    bpy.context.collection.objects.link(mesh_obj)
    mesh_obj.parent = arm_obj
    arm_mod = mesh_obj.modifiers.new(name="Armature", type="ARMATURE")
    arm_mod.object = arm_obj

    # Create all 12 vertex groups & assign exact weights
    vgroups = {bname: mesh_obj.vertex_groups.new(name=bname) for bname in bone_order}
    if len(vert_weights) != len(mesh.vertices):
        raise RuntimeError(f"{name}: weight count mismatch {len(vert_weights)} vs {len(mesh.vertices)}")
    for vidx, wmap in enumerate(vert_weights):
        total = sum(wmap.values())
        for bname, w in wmap.items():
            if w > 1e-5:
                vgroups[bname].add([vidx], w / total, "REPLACE")

    bpy.ops.object.select_all(action="DESELECT")
    arm_obj.select_set(True)
    mesh_obj.select_set(True)
    bpy.context.view_layer.objects.active = arm_obj

    path = os.path.join(out_dir, name + ".fbx")
    status = bpy.ops.export_scene.fbx(
        filepath=path,
        use_selection=True,
        object_types={"ARMATURE", "MESH"},
        axis_forward="-Z",
        axis_up="Y",
        bake_space_transform=False,
        apply_scale_options="FBX_SCALE_ALL",
        mesh_smooth_type="FACE",
        use_mesh_modifiers=False,
        add_leaf_bones=False,
        bake_anim=False,
    )
    if status != {"FINISHED"}:
        raise RuntimeError(f"Failed to export rigged hand {path}: {status}")
    return os.path.basename(path)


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
