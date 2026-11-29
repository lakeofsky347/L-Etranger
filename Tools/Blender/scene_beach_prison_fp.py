"""The headland and surf, vaulted cell props and camera-relative hand silhouettes."""

import math
import os
import sys

import bmesh
import bpy
from mathutils import Vector

_SCRIPT_DIR = os.path.dirname(os.path.abspath(__file__))
if _SCRIPT_DIR not in sys.path:
    sys.path.insert(0, _SCRIPT_DIR)

from scene_common import (
    CANONICAL_MATERIALS, FacetedBuilder, add_lantern, arch_profile, b2u,
    get_material, rectangular_ring, reset_scene, u2b,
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


def build_beach_masson_bungalow(out_dir):
    """Act 3 Masson's sea-facing coastal timber bungalow (10.60m x 8.20m x 5.20m).

    Pivot: bottom-center (0, 0, 0) at sand contact Y=0.000m.
    Orientation: covered shaded veranda & central front wooden staircase strictly face +Z (Sea).
    Local layout:
      X in [-5.30, +5.30] (10.60m)
      Y in [ 0.00, +5.20] ( 5.20m; veranda deck top flush at Y=1.150m)
      Z in [-4.10, +4.10] ( 8.20m; cabin [-3.85,-0.35], veranda [-0.35,+1.90], stairs [+1.90,+4.10])
    """
    b = FacetedBuilder("Beach_MassonBungalow")
    cream = "Mat_CreamStone"
    cobalt = "Mat_CobaltShutter"
    brass = "Mat_BrassGold"

    deck_y = 1.150

    # 1. Low timber pilings & stone footing pads (Y = 0.00 -> 1.04m)
    front_post_xs = (-4.85, -2.95, -1.15, 1.15, 2.95, 4.85)
    rear_post_xs = (-4.85, -2.40, 0.00, 2.40, 4.85)
    for z, xs in ((1.76, front_post_xs), (-0.35, rear_post_xs), (-3.72, rear_post_xs)):
        for x in xs:
            b.box(x - 0.15, x + 0.15, 0.000, 0.12, z - 0.15, z + 0.15, cream, bevel=0.015)
            b.box(x - 0.105, x + 0.105, 0.10, 1.05, z - 0.105, z + 0.105, WOOD, bevel=0.010)

    # Under-deck longitudinal timber girders & cross-joists
    for z in (-3.72, -2.05, -0.35, 1.76):
        b.box(-5.05, 5.05, 0.88, 1.05, z - 0.09, z + 0.09, WOOD, bevel=0.008)
    for x in (-4.85, -2.95, -1.15, 0.00, 1.15, 2.95, 4.85):
        b.box(x - 0.07, x + 0.07, 0.94, 1.05, -3.82, 1.84, WOOD)

    # 2. Veranda & cabin timber deck floor (top strictly flush at Y = 1.150m)
    b.box(-5.10, 5.10, 1.04, deck_y, -3.88, 1.90, OCHRE, bevel=0.012)
    # Front and side timber deck rim fascia trim (flush below Y=1.150m)
    b.box(-5.14, 5.14, 1.00, deck_y - 0.004, 1.84, 1.92, WOOD, bevel=0.008)
    for sx in (-1, 1):
        b.box(sx * 5.04 - 0.08, sx * 5.04 + 0.08, 1.00, deck_y - 0.004, -3.90, 1.92, WOOD, bevel=0.008)

    # 3. Weathered timber cabin body (X in [-4.85,+4.85], Z in [-3.80,-0.35], Y=1.15..3.45m)
    cab_z0, cab_z1 = -3.80, -0.35
    cab_x0, cab_x1 = -4.85, 4.85
    eave_y = 3.45
    ridge_y = 4.96
    ridge_z = -2.075

    # Core timber cabin shell
    b.box(cab_x0, cab_x1, deck_y, eave_y, cab_z0, cab_z1, OCHRE)
    # Horizontal weathered clapboard siding relief strips around all 4 walls
    for k in range(9):
        y0 = deck_y + 0.14 + k * 0.245
        y1 = y0 + 0.165
        if y1 > eave_y - 0.04:
            continue
        mat = OCHRE if k % 2 == 0 else WOOD
        # Rear wall clapboards
        b.box(cab_x0 - 0.025, cab_x1 + 0.025, y0, y1, cab_z0 - 0.025, cab_z0 + 0.01, mat)
        # Side wall clapboards
        b.box(cab_x0 - 0.025, cab_x0 + 0.01, y0, y1, cab_z0, cab_z1, mat)
        b.box(cab_x1 - 0.01, cab_x1 + 0.025, y0, y1, cab_z0, cab_z1, mat)
        # Front wall clapboards (split around doorway X in [-0.66,+0.66])
        b.box(cab_x0, -0.68, y0, y1, cab_z1 - 0.01, cab_z1 + 0.025, mat)
        b.box(0.68, cab_x1, y0, y1, cab_z1 - 0.01, cab_z1 + 0.025, mat)

    # Corner vertical timber pilasters & eave frieze board
    for sx in (-1, 1):
        for sz_pos in (cab_z0, cab_z1):
            b.box(sx * 4.85 - 0.09, sx * 4.85 + 0.09, deck_y, eave_y + 0.02,
                  sz_pos - 0.09, sz_pos + 0.09, WOOD, bevel=0.008)

    # Triangular gable pediments on East/West ends (Z in [-3.80,-0.35], Y=3.45..4.96)
    gable_profile = [(eave_y, cab_z0), (ridge_y, ridge_z), (eave_y, cab_z1)]
    b.extrude_yz(gable_profile, cab_x0, cab_x1, OCHRE)
    # Vertical board-and-batten gable trim strips on West & East gable faces
    for gz in (-3.25, -2.65, -2.075, -1.50, -0.90):
        gy_top = eave_y + (ridge_y - eave_y) * max(0.0, 1.0 - abs(gz - ridge_z) / (ridge_z - cab_z0))
        if gy_top > eave_y + 0.14:
            for sx in (-1, 1):
                x_face = sx * 4.86
                b.box(x_face - 0.02, x_face + 0.02, eave_y, gy_top - 0.04, gz - 0.03, gz + 0.03, WOOD)

    # Side wall framed casement windows (matches blueprint side cross-section!)
    for sx in (-1, 1):
        xf = sx * 4.86
        w_out = sx * 0.06
        x_lo, x_hi = min(xf, xf + w_out), max(xf, xf + w_out)
        b.box(x_lo, x_hi, 1.92, 2.86, -2.56, -1.60, WOOD, bevel=0.008)
        b.box(x_lo - 0.01 * sx, x_hi + 0.01 * sx, 2.00, 2.78, -2.48, -1.68, DARK)
        # Window cross mullions & sill
        b.box(x_lo, x_hi + 0.02 * sx, 2.36, 2.42, -2.50, -1.66, OCHRE)
        b.box(x_lo, x_hi + 0.02 * sx, 1.98, 2.80, -2.11, -2.05, OCHRE)
        b.box(x_lo - 0.02, x_hi + 0.02, 1.88, 1.95, -2.62, -1.54, WOOD, bevel=0.006)

    # Front sea-facing cabin doorway (X in [-0.64,+0.64], Z=-0.35, Y=1.15..3.12m)
    b.box(-0.68, 0.68, deck_y, 3.16, cab_z1 - 0.03, cab_z1 + 0.08, WOOD, bevel=0.010)
    b.box(-0.56, 0.56, deck_y + 0.02, 3.04, cab_z1 - 0.05, cab_z1 + 0.04, DARK)
    # Recessed paneled mahogany door leaf + brass doorknob
    b.box(-0.50, 0.50, deck_y + 0.03, 2.98, cab_z1 - 0.02, cab_z1 + 0.055, WOOD)
    b.panel(0.0, 2.44, 0.72, 0.80, cab_z1 + 0.055, DARK, WOOD, border=0.045, depth=0.024)
    b.panel(0.0, 1.62, 0.72, 0.68, cab_z1 + 0.055, DARK, WOOD, border=0.045, depth=0.024)
    b.turn([(0.028, 0.0), (0.028, 0.055), (0.042, 0.075), (0.020, 0.095)],
           brass, (0.36, 2.08, cab_z1 + 0.055), sides=8, axis="z")

    # Two flanking sea-facing veranda windows with open cobalt louvered shutters
    for wx in (-2.75, 2.75):
        b.box(wx - 0.72, wx + 0.72, 1.84, 3.02, cab_z1 - 0.02, cab_z1 + 0.07, WOOD, bevel=0.008)
        b.box(wx - 0.62, wx + 0.62, 1.92, 2.94, cab_z1 - 0.04, cab_z1 + 0.045, DARK)
        b.box(wx - 0.64, wx + 0.64, 2.40, 2.46, cab_z1 + 0.03, cab_z1 + 0.08, OCHRE)
        b.box(wx - 0.03, wx + 0.03, 1.90, 2.96, cab_z1 + 0.03, cab_z1 + 0.08, OCHRE)
        b.box(wx - 0.78, wx + 0.78, 1.79, 1.87, cab_z1 - 0.02, cab_z1 + 0.12, WOOD, bevel=0.008)
        # Flanking open cobalt shutters
        for side in (-1, 1):
            sx0 = wx + side * 0.72
            sx1 = sx0 + side * 0.44
            b.box(min(sx0, sx1), max(sx0, sx1), 1.88, 2.98, cab_z1 + 0.02, cab_z1 + 0.085, cobalt, bevel=0.006)

    # 4. Pitched terracotta shingle gable roof (X in [-5.30,+5.30], Z in [-4.10,+0.05], Y max = 5.200m)
    roof_x0, roof_x1 = -5.30, 5.30
    roof_z_rear, roof_z_front = -4.10, 0.05
    roof_ridge_z = -2.025
    roof_eave_y = 3.36
    roof_peak_y = 5.08

    # Solid pitched timber roof sheathing deck
    b.extrude_yz([
        (roof_eave_y, roof_z_rear),
        (roof_peak_y, roof_ridge_z),
        (roof_eave_y, roof_z_front),
        (roof_eave_y - 0.14, roof_z_front),
        (roof_peak_y - 0.16, roof_ridge_z),
        (roof_eave_y - 0.14, roof_z_rear),
    ], roof_x0, roof_x1, WOOD)

    # Stepped terracotta shingle tile courses (7 overlapping bands on front & rear slopes)
    n_courses = 7
    for slope_sign, z_eave in ((-1, roof_z_rear), (1, roof_z_front)):
        for c in range(n_courses):
            t0 = c / n_courses
            t1 = min(1.0, (c + 1.04) / n_courses)
            zc0 = z_eave + (roof_ridge_z - z_eave) * t0
            zc1 = z_eave + (roof_ridge_z - z_eave) * t1
            yc0 = roof_eave_y + (roof_peak_y - roof_eave_y) * t0
            yc1 = roof_eave_y + (roof_peak_y - roof_eave_y) * t1
            mat = CORAL if c % 2 == 0 else DARK
            th = 0.085
            b.extrude_yz([
                (yc0, zc0),
                (yc1, zc1),
                (yc1 + th, zc1),
                (yc0 + th + 0.025, zc0),
            ], roof_x0, roof_x1, mat)
        # Longitudinal terracotta shingle seam battens for crisp faceted tile rhythm
        for rx_i in range(11):
            rx = -5.00 + rx_i * 1.00
            b.extrude_yz([
                (roof_eave_y + 0.07, z_eave),
                (roof_peak_y + 0.07, roof_ridge_z),
                (roof_peak_y + 0.11, roof_ridge_z),
                (roof_eave_y + 0.11, z_eave),
            ], rx - 0.035, rx + 0.035, DARK)

    # Continuous terracotta ridge cap reaching exact Y = 5.200m
    b.box(roof_x0, roof_x1, roof_peak_y + 0.04, 5.200, roof_ridge_z - 0.13, roof_ridge_z + 0.13, DARK, bevel=0.025)

    # Exposed gable bargeboard fascia trim on West & East ends
    for sx in (-1, 1):
        bx0 = sx * 5.28 - 0.02
        bx1 = sx * 5.28 + 0.02
        b.extrude_yz([
            (roof_eave_y - 0.16, roof_z_rear),
            (roof_peak_y - 0.10, roof_ridge_z),
            (roof_eave_y - 0.16, roof_z_front),
            (roof_eave_y - 0.02, roof_z_front),
            (roof_peak_y + 0.04, roof_ridge_z),
            (roof_eave_y - 0.02, roof_z_rear),
        ], bx0, bx1, WOOD)

    # 5. Veranda support posts & header beam (Z = +1.76, Y = 1.15 -> 2.89m, tucked cleanly under awning)
    header_y0, header_y1 = 2.75, 2.88
    for x in front_post_xs:
        b.box(x - 0.085, x + 0.085, deck_y, header_y0 + 0.02, 1.675, 1.845, WOOD, bevel=0.008)
    b.box(-5.10, 5.10, header_y0, header_y1, 1.67, 1.85, WOOD, bevel=0.008)
    # Side porch eave beams connecting cabin front wall to veranda header
    for sx in (-1, 1):
        b.box(sx * 4.85 - 0.08, sx * 4.85 + 0.08, header_y0, header_y1, -0.35, 1.84, WOOD)

    # 6. Wide blue-and-white striped canvas porch awning (Mat_CobaltShutter + Mat_CreamStone)
    # 26 crisp alternating faceted stripes spanning exact X in [-5.30, +5.30], sloping over veranda to Z=+2.28
    n_stripes = 26
    stripe_w = (roof_x1 - roof_x0) / n_stripes
    aw_z0, aw_y0 = -0.04, 3.40
    aw_z1, aw_y1 = 2.28, 2.84
    valance_y_bot = 2.58
    for s in range(n_stripes):
        sx0 = roof_x0 + s * stripe_w
        sx1 = sx0 + stripe_w
        smat = cobalt if s % 2 == 0 else cream
        # Sloping canvas canopy stripe
        b.extrude_yz([
            (aw_y0 - 0.045, aw_z0),
            (aw_y0, aw_z0),
            (aw_y1, aw_z1),
            (aw_y1 - 0.045, aw_z1),
        ], sx0, sx1, smat)
        # Hanging scalloped front valance flap along Z = +2.28
        dip = 0.04 if s % 2 == 0 else 0.00
        b.box(sx0, sx1, valance_y_bot - dip, aw_y1, aw_z1 - 0.045, aw_z1, smat)

    # Awning front iron tension bar & sloped timber rafters underneath
    b.box(-5.26, 5.26, aw_y1 - 0.08, aw_y1 - 0.04, aw_z1 - 0.07, aw_z1 - 0.03, WOOD)
    for rx in (-4.85, -2.95, -1.15, 1.15, 2.95, 4.85):
        b.extrude_yz([
            (aw_y0 - 0.12, -0.35),
            (aw_y0 - 0.04, -0.35),
            (aw_y1 - 0.04, aw_z1 - 0.05),
            (aw_y1 - 0.12, aw_z1 - 0.05),
        ], rx - 0.045, rx + 0.045, WOOD)

    # 7. Timber veranda balustrade (Y = 1.15 -> 2.02m; open center X in [-1.15,+1.15] for stairs!)
    rail_bot_y0, rail_bot_y1 = deck_y + 0.09, deck_y + 0.15
    rail_top_y0, rail_top_y1 = deck_y + 0.80, deck_y + 0.87  # Y = 2.02m
    for x0, x1 in ((-4.85, -1.15), (1.15, 4.85)):
        b.box(x0, x1, rail_bot_y0, rail_bot_y1, 1.72, 1.80, WOOD, bevel=0.005)
        b.box(x0, x1, rail_top_y0, rail_top_y1, 1.70, 1.82, WOOD, bevel=0.008)
        n_bal = 13
        for bi in range(1, n_bal):
            bx = x0 + (x1 - x0) * bi / n_bal
            b.box(bx - 0.024, bx + 0.024, rail_bot_y1 - 0.01, rail_top_y0 + 0.01, 1.735, 1.785, OCHRE)
    # Left & right side veranda balustrades
    for sx in (-1, 1):
        bx = sx * 4.85
        b.box(bx - 0.04, bx + 0.04, rail_bot_y0, rail_bot_y1, -0.35, 1.76, WOOD, bevel=0.005)
        b.box(bx - 0.06, bx + 0.06, rail_top_y0, rail_top_y1, -0.35, 1.76, WOOD, bevel=0.008)
        for bi in range(1, 8):
            bz = -0.35 + (1.76 - (-0.35)) * bi / 8.0
            b.box(bx - 0.024, bx + 0.024, rail_bot_y1 - 0.01, rail_top_y0 + 0.01, bz - 0.024, bz + 0.024, OCHRE)

    # 8. Central front timber staircase descending Y=1.150m at Z=+1.90 down to Y=0.000m at Z=+4.10
    stair_z0, stair_z1 = 1.90, 4.10  # exact 2.20m run, 27.6 deg slope!
    stair_hw = 1.15
    n_steps = 7
    step_run = (stair_z1 - stair_z0) / n_steps
    step_rise = deck_y / n_steps

    # Inclined side timber stringers + bottom footing pads at Z=+4.10, Y=0.000m
    for sx in (-1, 1):
        str_x = sx * (stair_hw - 0.06)
        b.extrude_yz([
            (deck_y - 0.22, stair_z0),
            (deck_y, stair_z0),
            (0.14, stair_z1),
            (0.000, stair_z1),
            (0.000, stair_z1 - 0.24),
        ], str_x - 0.055, str_x + 0.055, WOOD)
        # Bottom stair newel post & sloped handrail
        b.box(str_x - 0.065, str_x + 0.065, 0.000, 0.94, stair_z1 - 0.13, stair_z1, WOOD, bevel=0.008)
        b.extrude_yz([
            (rail_top_y0 - 0.02, 1.76),
            (rail_top_y1, 1.76),
            (0.94, stair_z1 - 0.04),
            (0.86, stair_z1 - 0.04),
        ], str_x - 0.048, str_x + 0.048, WOOD)
        # Stair handrail balusters
        for bi in range(1, 6):
            t = bi / 6.0
            bz = stair_z0 + (stair_z1 - stair_z0) * t
            by_lo = deck_y * (1.0 - t) + 0.04
            by_hi = (rail_top_y0 - 0.01) * (1.0 - t) + 0.89 * t
            b.box(str_x - 0.022, str_x + 0.022, by_lo, by_hi, bz - 0.022, bz + 0.022, OCHRE)

    # 7 crisp wooden treads + risers descending cleanly to sand at Y=0.000m
    for s in range(n_steps):
        tz0 = stair_z0 + s * step_run
        tz1 = tz0 + step_run + (0.0 if s == n_steps - 1 else 0.025)
        ty_top = deck_y - (s + 1) * step_rise + step_rise * 0.55
        if s == n_steps - 1:
            ty_top = max(0.11, step_rise * 0.72)
        ty_bot = max(0.000, ty_top - 0.055)
        b.box(-stair_hw + 0.08, stair_hw - 0.08, ty_bot, ty_top, tz0, min(stair_z1, tz1), OCHRE, bevel=0.006)
        # Timber riser kickboard
        riser_bot = max(0.000, ty_bot - step_rise + 0.04)
        b.box(-stair_hw + 0.10, stair_hw - 0.10, riser_bot, ty_bot + 0.005, tz0, tz0 + 0.035, WOOD)

    # 9. Veranda bistro table w/ wine bottle & glasses + 2 chairs on left veranda (X=-2.10, Z=+0.55)
    tx, tz = -2.10, 0.55
    table_top_y = deck_y + 0.74
    # Bistro pedestal table
    b.turn([
        (0.24, 0.00), (0.20, 0.04), (0.055, 0.08), (0.042, 0.68), (0.14, 0.71),
    ], WOOD, (tx, deck_y, tz), sides=8)
    b.turn([
        (0.36, 0.70), (0.39, 0.72), (0.39, 0.74), (0.37, 0.74),
    ], OCHRE, (tx, deck_y, tz), sides=10)
    # Wine bottle (Mat_TerracottaDark + Mat_BrassGold neck foil)
    bx_w, bz_w = tx - 0.06, tz + 0.04
    b.turn([
        (0.042, 0.00), (0.044, 0.16), (0.038, 0.19), (0.017, 0.22), (0.016, 0.275),
    ], DARK, (bx_w, table_top_y, bz_w), sides=8)
    b.turn([
        (0.018, 0.265), (0.018, 0.305), (0.013, 0.312),
    ], brass, (bx_w, table_top_y, bz_w), sides=8)
    # 2 stemmed wine glasses (Mat_CreamStone stem/bowl + Mat_TerracottaDark wine)
    for gx, gz in ((tx + 0.12, tz - 0.05), (tx + 0.08, tz + 0.14)):
        b.turn([
            (0.034, 0.00), (0.032, 0.008), (0.007, 0.014), (0.007, 0.082),
            (0.036, 0.115), (0.034, 0.165), (0.028, 0.165), (0.028, 0.120),
        ], cream, (gx, table_top_y, gz), sides=8)
        b.turn([(0.029, 0.112), (0.031, 0.138)], DARK, (gx, table_top_y, gz), sides=8)
    # Small brass tray/ashtray
    b.turn([(0.075, 0.00), (0.085, 0.012), (0.065, 0.014)], brass, (tx - 0.14, table_top_y, tz - 0.10), sides=8)

    # 2 rustic timber veranda chairs flanking bistro table
    for cx, face_dir in ((tx - 0.60, 1), (tx + 0.60, -1)):
        seat_y = deck_y + 0.45
        b.box(cx - 0.19, cx + 0.19, seat_y - 0.035, seat_y, tz - 0.19, tz + 0.19, OCHRE, bevel=0.006)
        for lx in (-0.16, 0.16):
            for lz in (-0.16, 0.16):
                b.box(cx + lx - 0.022, cx + lx + 0.022, deck_y, seat_y - 0.02,
                      tz + lz - 0.022, tz + lz + 0.022, WOOD)
        # Backrest posts & slats on outer side of chair
        back_x = cx - face_dir * 0.16
        for lz in (-0.16, 0.16):
            b.box(back_x - 0.022, back_x + 0.022, seat_y - 0.02, seat_y + 0.44,
                  tz + lz - 0.022, tz + lz + 0.022, WOOD)
        for ry in (seat_y + 0.18, seat_y + 0.36):
            b.box(back_x - 0.018, back_x + 0.018, ry - 0.04, ry + 0.04, tz - 0.16, tz + 0.16, OCHRE)

    return b.export(out_dir)


def build_beach_curved_sand_terrain(out_dir):
    """Act 3 ~160m curved golden Mediterranean beach terrain (185.00m x 52.00m x 3.20m).

    Spans X in [-10.0, +175.0] (185.00m), Z in [-26.0, +26.0] (52.00m), Y in [0.000, +3.200].
    Walkable golden beach flats Y = 0.04..0.58m follow crescent bay waterline
    Z_waterline(x) = +13.0 + 6.5 * sin(pi * x / 160), backed by gentle rear dune berm up to Y=3.20m.
    Watertight closed manifold mesh with clean faceted triangles ready for Unity MeshCollider.
    """
    b = FacetedBuilder("Beach_CurvedSandTerrain")
    sand = "Mat_SunGoldSand"

    x_min, x_max = -10.0, 175.0
    z_min, z_max = -26.0, 26.0
    nx, nz = 56, 18  # 57 x 19 grid -> ~2,200 crisp faceted top triangles

    def smoothstep(edge0, edge1, val):
        t = max(0.0, min(1.0, (val - edge0) / (edge1 - edge0)))
        return t * t * (3.0 - 2.0 * t)

    def waterline_z(x):
        xc = max(0.0, min(160.0, x))
        return 13.0 + 6.5 * math.sin(math.pi * xc / 160.0)

    def raw_height(x, z):
        zw = waterline_z(x)
        # 1. Gentle undulating walkable beach flats (Y in ~0.10..0.56m)
        dune_ripples = (
            0.26
            + 0.12 * math.sin(x * 0.065 + z * 0.14)
            + 0.08 * math.cos(x * 0.11 - z * 0.19 + 0.7)
            + 0.05 * math.sin(x * 0.032 + 1.1)
        )
        # Slope softly from mid-beach down toward crescent waterline
        shore_t = smoothstep(zw - 6.0, zw + 0.5, z)
        y = dune_ripples * (1.0 - 0.55 * shore_t) + 0.14 * shore_t

        # 2. Foreshore descending cleanly beneath ocean waves (Z > zw up to +26m)
        if z > zw:
            wet_t = smoothstep(zw, z_max, z)
            y = y * (1.0 - wet_t) + 0.03 * wet_t

        # 3. Rear coastal dune berm rising smoothly up to ~3.20m behind Z < -8.5m
        if z < -8.0:
            berm_t = smoothstep(-8.0, z_min, z)
            berm_ridge = (
                2.55
                + 0.42 * math.sin(x * 0.048 + 0.5)
                + 0.25 * math.cos(x * 0.105 - 0.3)
            )
            # Soft cove-like pocket directly behind Masson's bungalow (X in [-8,+8])
            bungalow_cut = 1.0 - 0.45 * math.exp(-((x / 10.5) ** 2)) * (1.0 - smoothstep(-14.5, -22.0, z))
            y += (berm_t ** 1.35) * berm_ridge * bungalow_cut

        # 4. Level walkable pads under Masson's Bungalow stairs & Spring Cove Headland
        bung_pad = math.exp(-((x / 7.5) ** 2) - (((z + 3.0) / 5.5) ** 2))
        y = y * (1.0 - 0.85 * bung_pad) + 0.04 * (0.85 * bung_pad)

        spring_pad = math.exp(-(((x - 160.5) / 8.0) ** 2) - (((z - 0.8) / 5.5) ** 2))
        y = y * (1.0 - 0.85 * spring_pad) + 0.14 * (0.85 * spring_pad)

        return max(0.025, y)

    xs = [x_min + (x_max - x_min) * i / nx for i in range(nx + 1)]
    zs = [z_min + (z_max - z_min) * j / nz for j in range(nz + 1)]

    # Compute raw grid and normalize rear berm peak strictly to Y = 3.200m
    grid_y = [[raw_height(x, z) for x in xs] for z in zs]
    peak_y = max(y for row in grid_y for y in row)
    if peak_y > 0.60:
        scale_high = (3.200 - 0.58) / (peak_y - 0.58)
        for j in range(nz + 1):
            for i in range(nx + 1):
                if grid_y[j][i] > 0.58:
                    grid_y[j][i] = 0.58 + (grid_y[j][i] - 0.58) * scale_high

    cols = nx + 1
    rows = nz + 1
    points = [(xs[i], grid_y[j][i], zs[j]) for j in range(rows) for i in range(cols)]

    faces = []
    materials = []
    # Top faceted terrain triangles
    for j in range(nz):
        for i in range(nx):
            a = j * cols + i
            b_idx = a + 1
            c = (j + 1) * cols + i
            d = c + 1
            xm = 0.5 * (xs[i] + xs[i + 1])
            zm = 0.5 * (zs[j] + zs[j + 1])
            ym = 0.25 * (grid_y[j][i] + grid_y[j][i + 1] + grid_y[j + 1][i] + grid_y[j + 1][i + 1])
            zw = waterline_z(xm)
            # Warm ochre accents along tidal wet shoreline band & steep rear berm toe
            is_ochre = (zm > zw - 1.2) or (ym > 1.75 and (i + j) % 3 == 0) or (zm < -21.0)
            m1 = OCHRE if is_ochre else sand
            m2 = OCHRE if (zm > zw - 0.5 or (ym > 2.25 and (i + j) % 2 == 1)) else sand
            if (i + j) % 2 == 0:
                faces.extend([(a, c, b_idx), (b_idx, c, d)])
            else:
                faces.extend([(a, c, d), (a, d, b_idx)])
            materials.extend([m1, m2])

    # Closed perimeter skirt down to flat bottom Y = 0.000m (strictly 2-manifold closed shell!)
    perim_top = (
        [i for i in range(cols)]                                   # South edge (z = z_min, x increasing)
        + [j * cols + nx for j in range(1, rows)]                  # East edge  (x = x_max, z increasing)
        + [nz * cols + i for i in range(nx - 1, -1, -1)]           # North edge (z = z_max, x decreasing)
        + [j * cols for j in range(nz - 1, 0, -1)]                 # West edge  (x = x_min, z decreasing)
    )
    bot_start = len(points)
    for ti in perim_top:
        px, _, pz = points[ti]
        points.append((px, 0.000, pz))
    center_bot = len(points)
    points.append((0.5 * (x_min + x_max), 0.000, 0.5 * (z_min + z_max)))

    np_ring = len(perim_top)
    for k in range(np_ring):
        kn = (k + 1) % np_ring
        t0, t1 = perim_top[k], perim_top[kn]
        b0, b1 = bot_start + k, bot_start + kn
        faces.extend([(t0, t1, b1), (t0, b1, b0)])
        materials.extend([OCHRE, OCHRE])
        # Bottom fan triangle closing base cleanly at Y = 0.000m
        faces.append((center_bot, b0, b1))
        materials.append(OCHRE)

    b.add_mesh(points, faces, materials)
    return b.export(out_dir)


def build_beach_spring_cove_headland(out_dir):
    """Act 3 stepped red-terracotta coastal headland with cool shadow overhang & spring basin.

    Target Dimensions: 22.00m (X) x 20.00m (Z) x 11.80m (Y).
    Pivot: bottom-center (0, 0, 0) at Y=0.000m; X in [-11.00,+11.00], Z in [-10.00,+10.00].
    Shaded spring cove & cantilevered sandstone overhang open toward -X / +Z, framing
    the pebble-ringed freshwater spring basin around (-5.5, 0.0, -0.3) while keeping
    the West approach & Musa's stance (-6.6, 0.39, -0.9) unobstructed.
    """
    b = FacetedBuilder("Beach_SpringCoveHeadland")
    sea = "Mat_TurquoiseSea"

    def add_rock_stratum(y0, y1, ring0, ring1, mat_side, mat_top):
        b.loft(
            [[(x, y0, z) for x, z in ring0], [(x, y1, z) for x, z in ring1]],
            [DARK, mat_side, mat_top],
            triangulate=True,
        )

    # 1. C-shaped lower cliff base enclosing the shaded cove (Y = 0.00 -> 4.10m)
    # Leaves cove cavity X in [-11.0, -2.5], Z in [-3.4, +3.2] OPEN at ground level!
    # 1A. Main East-South massif (X in [-2.6, +11.0], Z in [-10.0, +4.2])
    east_base_0 = [
        (-2.2, -9.8), (4.2, -10.0), (10.2, -8.6), (11.0, -3.5),
        (10.8, 3.2), (8.2, 6.2), (2.4, 5.4), (-1.2, 3.6),
        (-2.5, 1.4), (-2.8, -1.6), (-2.2, -4.6), (-3.8, -7.2),
    ]
    east_base_1 = [
        (-2.4, -9.4), (4.0, -9.6), (9.8, -8.2), (10.6, -3.2),
        (10.4, 3.0), (7.8, 5.8), (2.2, 5.0), (-1.5, 3.3),
        (-2.9, 1.2), (-3.2, -1.5), (-2.6, -4.4), (-4.0, -6.9),
    ]
    add_rock_stratum(0.00, 2.15, east_base_0, east_base_1, DARK, CORAL)

    east_mid_0 = east_base_1
    east_mid_1 = [
        (-2.8, -9.0), (3.8, -9.2), (9.4, -7.8), (10.2, -2.8),
        (10.0, 2.8), (7.5, 5.5), (1.8, 4.8), (-2.0, 3.0),
        (-3.4, 1.0), (-3.7, -1.4), (-3.1, -4.2), (-4.5, -6.5),
    ]
    add_rock_stratum(2.05, 4.15, east_mid_0, east_mid_1, CORAL, OCHRE)

    # 1B. North seaward promontory arm jutting into surf (+Z to exact +10.00)
    north_arm_0 = [
        (-3.6, 3.4), (2.6, 3.2), (8.6, 4.4), (9.4, 7.6),
        (5.4, 9.8), (0.8, 10.0), (-3.4, 8.8), (-5.8, 6.2),
    ]
    north_arm_1 = [
        (-3.9, 3.5), (2.4, 3.4), (8.1, 4.6), (8.8, 7.4),
        (5.0, 9.3), (0.7, 9.5), (-3.2, 8.2), (-5.4, 5.8),
    ]
    add_rock_stratum(0.00, 2.40, north_arm_0, north_arm_1, DARK, CORAL)

    north_arm_2 = [
        (-4.2, 3.6), (2.2, 3.6), (7.6, 4.8), (8.2, 7.0),
        (4.5, 8.5), (0.5, 8.6), (-3.0, 7.3), (-4.8, 5.2),
    ]
    add_rock_stratum(2.30, 4.60, north_arm_1, north_arm_2, CORAL, OCHRE)

    north_arm_3 = [
        (-3.4, 3.8), (2.0, 3.8), (6.6, 4.9), (7.0, 6.5),
        (3.8, 7.6), (0.4, 7.6), (-2.4, 6.4), (-3.8, 4.8),
    ]
    add_rock_stratum(4.45, 6.90, north_arm_2, north_arm_3, DARK, CORAL)

    # 1C. South-West cove flank buttress framing south side of spring (leaving Z > -3.5 open)
    sw_flank_0 = [
        (-8.6, -8.8), (-3.4, -10.0), (1.2, -9.2), (0.8, -5.2),
        (-2.6, -4.0), (-6.2, -4.2), (-9.2, -6.2),
    ]
    sw_flank_1 = [
        (-8.2, -8.3), (-3.2, -9.4), (1.0, -8.7), (0.6, -5.0),
        (-2.8, -3.8), (-5.8, -4.0), (-8.5, -5.8),
    ]
    add_rock_stratum(0.00, 2.35, sw_flank_0, sw_flank_1, DARK, OCHRE)

    sw_flank_2 = [
        (-7.4, -7.6), (-3.0, -8.6), (0.8, -8.0), (0.5, -4.8),
        (-3.0, -3.6), (-5.4, -3.9), (-7.6, -5.4),
    ]
    add_rock_stratum(2.25, 4.35, sw_flank_1, sw_flank_2, CORAL, OCHRE)

    # 2. Dramatic cantilevered overhanging terracotta grotto brow (Y = 3.85 -> 6.85m)
    # Two stepped sedimentary sandstone ledges projecting boldly forward to X = -8.8m OVER the spring basin!
    overhang_low_bot = [
        (-7.2, -5.8), (-3.4, -7.6), (3.6, -8.3), (9.2, -6.8),
        (9.8, -1.8), (9.2, 4.0), (5.8, 6.9), (-1.0, 6.4),
        (-5.2, 4.6), (-7.4, 2.5), (-7.9, -0.6), (-7.5, -3.6),
    ]
    overhang_low_top = [
        (-8.0, -6.1), (-3.6, -7.9), (3.6, -8.5), (9.3, -6.9),
        (9.9, -1.8), (9.3, 4.0), (5.6, 6.7), (-1.2, 6.2),
        (-5.8, 4.5), (-8.5, 2.2), (-8.9, -0.8), (-8.3, -3.9),
    ]
    add_rock_stratum(3.85, 5.20, overhang_low_bot, overhang_low_top, DARK, CORAL)

    overhang_hi_bot = [
        (-7.6, -5.7), (-3.4, -7.5), (3.5, -8.1), (9.0, -6.5),
        (9.5, -1.5), (8.9, 3.8), (5.3, 6.4), (-1.1, 6.0),
        (-5.5, 4.3), (-8.2, 2.0), (-8.6, -0.7), (-8.0, -3.6),
    ]
    overhang_hi_top = [
        (-6.8, -5.2), (-3.0, -6.9), (3.3, -7.5), (8.6, -6.0),
        (9.1, -1.2), (8.4, 3.5), (4.8, 5.9), (-0.9, 5.5),
        (-5.0, 3.9), (-7.4, 1.6), (-7.8, -0.8), (-7.2, -3.2),
    ]
    add_rock_stratum(5.10, 6.85, overhang_hi_bot, overhang_hi_top, CORAL, OCHRE)

    # Stepped rock arch corbel cheeks flanking the cave mouth for a craggy wind-eroded silhouette
    for cheek_y0, cheek_y1, ring0, ring1, cmat in (
        (
            2.95, 4.15,
            [(-5.6, 3.1), (-2.6, 2.8), (-2.2, 5.2), (-5.2, 5.8), (-6.6, 4.6)],
            [(-6.4, 2.6), (-2.8, 2.4), (-2.4, 5.0), (-5.5, 5.4), (-7.2, 4.1)],
            DARK,
        ),
        (
            2.95, 4.15,
            [(-6.8, -5.2), (-3.4, -4.6), (-2.8, -3.3), (-5.8, -3.5), (-7.6, -4.2)],
            [(-7.2, -5.0), (-3.6, -4.4), (-3.0, -3.0), (-6.2, -3.1), (-8.0, -3.8)],
            DARK,
        ),
    ):
        add_rock_stratum(cheek_y0, cheek_y1, ring0, ring1, cmat, CORAL)

    # 3. Upper stepped sedimentary cliff strata rising to exact crown Y = 11.800m
    tier4_bot = [
        (-6.0, -5.0), (-2.4, -6.6), (3.2, -7.2), (8.4, -5.6),
        (8.9, -1.0), (8.1, 3.2), (4.4, 5.4), (-0.8, 5.0),
        (-4.6, 3.4), (-6.8, 1.2), (-7.0, -1.2), (-6.4, -3.2),
    ]
    tier4_top = [
        (-4.8, -4.4), (-1.6, -5.8), (3.0, -6.4), (7.8, -4.8),
        (8.3, -0.6), (7.4, 2.8), (3.8, 4.6), (-0.6, 4.2),
        (-3.8, 2.8), (-5.6, 0.9), (-5.8, -1.0), (-5.2, -2.8),
    ]
    add_rock_stratum(6.70, 9.25, tier4_bot, tier4_top, DARK, CORAL)

    tier5_bot = [
        (-3.2, -3.8), (-0.4, -5.0), (3.4, -5.4), (7.2, -4.0),
        (7.7, -0.2), (6.6, 2.4), (3.2, 3.6), (-0.4, 3.2),
        (-2.8, 1.8), (-3.8, 0.0), (-3.6, -1.8),
    ]
    tier5_top = [
        (-1.6, -3.0), (0.8, -4.0), (3.6, -4.2), (6.4, -3.0),
        (6.8, 0.2), (5.6, 1.8), (2.8, 2.6), (0.2, 2.2),
        (-1.4, 1.0), (-2.0, -0.4), (-1.8, -1.6),
    ]
    add_rock_stratum(9.10, 11.800, tier5_bot, tier5_top, CORAL, OCHRE)

    # 4. Pebble-ringed freshwater spring basin centered at (-5.5, 0.0, -0.3) under overhang
    sx, sz = -5.50, -0.30
    pool_ring_0 = [
        (sx + 1.65 * math.cos(math.tau * i / 10), 0.00, sz + 1.32 * math.sin(math.tau * i / 10))
        for i in range(10)
    ]
    pool_ring_1 = [
        (sx + 1.50 * math.cos(math.tau * i / 10), 0.30, sz + 1.20 * math.sin(math.tau * i / 10))
        for i in range(10)
    ]
    b.loft([pool_ring_0, pool_ring_1], [DARK, OCHRE, sea], triangulate=True)

    # 16 faceted low coastal pebbles ringing the freshwater spring basin
    pebble_foot = [(-1.0, -0.45), (-0.45, -0.78), (0.62, -0.64), (1.0, 0.12), (0.50, 0.72), (-0.75, 0.52)]
    for p in range(16):
        ang = math.tau * p / 16.0 + 0.15
        rx = 1.68 + (p % 3) * 0.14
        rz = 1.36 + ((p + 1) % 3) * 0.11
        px = sx + math.cos(ang) * rx
        pz = sz + math.sin(ang) * rz
        # Keep Musa's immediate stance (-6.6, -0.9) clear of tall pebbles
        if math.hypot(px - (-6.6), pz - (-0.9)) < 0.75:
            continue
        pw = 0.24 + (p % 3) * 0.08
        ph = 0.18 + (p % 2) * 0.09
        pmat = DARK if p % 3 == 0 else (OCHRE if p % 3 == 1 else CORAL)
        b.loft([
            [(px + u * pw * s, y, pz + v * pw * s) for u, v in pebble_foot]
            for s, y in ((1.0, 0.00), (0.85, ph * 0.58), (0.45, ph))
        ], [DARK, DARK, pmat, OCHRE], triangulate=True)

    # Inner grotto flat boulder behind the spring + west shingle scree reaching exact X = -11.00m
    for bx, bz, bw, bh, bmat in (
        (-3.65, -0.65, 0.92, 0.62, OCHRE),   # shaded seating rock at rear of spring
        (-4.40, 2.25, 1.05, 0.78, CORAL),    # north cove toe boulder
        (-7.60, -4.60, 1.10, 0.85, DARK),    # south cove toe boulder
        (-10.15, -5.80, 0.85, 0.42, OCHRE),  # west cliff-toe rock reaching exact X = -11.00m
        (-9.60, 4.90, 0.78, 0.36, DARK),     # north-west wave shingle boulder
    ):
        b.loft([
            [(bx + u * bw * s, y, bz + v * bw * s) for u, v in pebble_foot]
            for s, y in ((1.0, 0.00), (0.86, bh * 0.55), (0.46, bh))
        ], [DARK, DARK, bmat, OCHRE], triangulate=True)

    return b.export(out_dir)


def build_prison_vaulted_cell_shell(out_dir):
    """Act 5 barrel-vaulted condemned prison cell enclosure (5.80m x 6.00m x 4.45m).

    Pivot: Floor top strictly at Y = 0.000m (floor slab Y in [-0.15, 0.000], vault outer crown Y = 4.300m).
    Clear interior: X in [-2.60, +2.60] (5.20m), Z in [-2.70, +2.70] (5.40m), vault crown Y = 4.08m.
    Exact cutouts:
      +Z North wall: recessed window cutout X in [-1.20,+1.20], Y in [1.65, 3.26] for Prison_BarredWindow.
      +X East wall:  arched door cutout centered Z=+0.40, Z in [-0.18,+0.98], Y in [0.00, 2.26] for Prison_ArchedPeepholeDoor.
    """
    b = FacetedBuilder("Prison_VaultedCellShell")

    ix = 2.60    # interior half-width
    ox = 2.90    # exterior half-width (5.80m total X)
    iz = 2.70    # interior half-depth
    oz = 3.00    # exterior half-depth (6.00m total Z)
    spring_y = 2.55
    vault_rise_in = 1.53   # interior crown Y = 4.08m
    vault_rise_out = 1.75  # exterior crown Y = 4.30m (4.30 - (-0.15) = 4.450m exact!)
    floor_bot = -0.150

    # 1. Flagstone floor slab (top surface strictly flush at Y = 0.000m)
    b.box(-ox, ox, floor_bot, -0.014, -oz, oz, SHADOW)
    # Coursed beveled interior flagstone tiles reaching exact Y = 0.000m
    n_fx, n_fz = 6, 7
    dx = (2.0 * ox) / n_fx
    dz = (2.0 * oz) / n_fz
    for j in range(n_fz):
        for i in range(n_fx):
            fx0 = -ox + i * dx + (0.008 if i > 0 else 0.0)
            fx1 = -ox + (i + 1) * dx - (0.008 if i < n_fx - 1 else 0.0)
            fz0 = -oz + j * dz + (0.008 if j > 0 else 0.0)
            fz1 = -oz + (j + 1) * dz - (0.008 if j < n_fz - 1 else 0.0)
            fmat = SHADOW if (i + j) % 3 != 0 else STONE
            b.box(fx0, fx1, -0.016, 0.000, fz0, fz1, fmat)

    # 2. West solid stone wall (X in [-2.90, -2.60], Z in [-3.00, +3.00], Y in [0.00, 2.55])
    b.box(-ox, -ix, 0.000, spring_y, -oz, oz, STONE)
    # Lower interior stone plinth skirting along West wall
    b.box(-ix, -ix + 0.04, 0.000, 0.24, -iz, iz, SHADOW)

    # 3. East stone wall (X in [+2.60, +2.90], Z in [-3.00, +3.00], Y in [0.00, 2.55])
    # Exact arched door cutout centered Z=+0.40, half-width 0.58m (Z in [-0.18, +0.98]), spring 1.68m, crown 2.26m
    door_cz = 0.40
    door_hw = 0.58
    door_spring = 1.68
    door_rise = 0.58
    door_z0 = door_cz - door_hw  # -0.18
    door_z1 = door_cz + door_hw  # +0.98

    # Solid East wall piers south and north of the arched doorway
    b.box(ix, ox, 0.000, spring_y, -oz, door_z0, STONE)
    b.box(ix, ox, 0.000, spring_y, door_z1, oz, STONE)
    # Convex arched spandrel masonry above doorway curve up to spring_y (2.55m)
    n_dseg = 10
    door_arc = [
        (door_cz - door_hw * math.cos(math.pi * k / n_dseg),
         door_spring + door_rise * math.sin(math.pi * k / n_dseg))
        for k in range(n_dseg + 1)
    ]
    for k in range(n_dseg):
        z0, y0 = door_arc[k]
        z1, y1 = door_arc[k + 1]
        b.extrude_yz([(y0, z0), (y1, z1), (spring_y, z1), (spring_y, z0)], ix, ox, STONE)
    # Lower interior stone plinth skirting along East wall (stopped cleanly at door jambs)
    b.box(ix - 0.04, ix, 0.000, 0.24, -iz, door_z0 - 0.14, SHADOW)
    b.box(ix - 0.04, ix, 0.000, 0.24, door_z1 + 0.14, iz, SHADOW)

    # 4. Barrel vault arched ceiling (14 faceted masonry voussoir segments spanning Z in [-3.00,+3.00])
    n_vseg = 14
    v_in = [
        (-ix * math.cos(math.pi * k / n_vseg),
         spring_y + vault_rise_in * math.sin(math.pi * k / n_vseg))
        for k in range(n_vseg + 1)
    ]
    v_out = [
        (-ox * math.cos(math.pi * k / n_vseg),
         spring_y + vault_rise_out * math.sin(math.pi * k / n_vseg))
        for k in range(n_vseg + 1)
    ]
    b.arch_band(v_in, v_out, -oz, oz, STONE)

    # 3 transverse stone vault ribs (Z = -1.75, 0.00, +1.75) + corbel impost brackets
    rib_in = [
        (-(ix - 0.13) * math.cos(math.pi * k / n_vseg),
         spring_y + (vault_rise_in - 0.13) * math.sin(math.pi * k / n_vseg))
        for k in range(n_vseg + 1)
    ]
    for rz in (-1.75, 0.00, 1.75):
        b.arch_band(rib_in, v_in, rz - 0.12, rz + 0.12, SHADOW)
        for sx in (-1, 1):
            cx0 = sx * ix - (0.15 if sx > 0 else 0.0)
            cx1 = sx * ix + (0.0 if sx > 0 else 0.15)
            b.box(cx0, cx1, spring_y - 0.16, spring_y + 0.04, rz - 0.14, rz + 0.14, SHADOW, bevel=0.015)

    # 5. South solid end wall & barrel vault tympanum (Z in [-3.00, -2.70])
    b.box(-ix, ix, 0.000, spring_y, -oz, -iz, STONE)
    b.box(-ix, ix, 0.000, 0.24, -iz, -iz + 0.04, SHADOW)
    # Convex vertical fan strips filling the South semicircular tympanum (no degenerate quads at corners)
    for k in range(n_vseg):
        x0, y0 = v_in[k]
        x1, y1 = v_in[k + 1]
        if x1 <= x0 + 1e-5:
            continue
        if y0 > spring_y + 1e-4 and y1 > spring_y + 1e-4:
            b.extrude_xy([(x0, spring_y), (x1, spring_y), (x1, y1), (x0, y0)], -oz, -iz, STONE)
        elif y1 > spring_y + 1e-4:
            b.extrude_xy([(x0, spring_y), (x1, spring_y), (x1, y1)], -oz, -iz, STONE)
        elif y0 > spring_y + 1e-4:
            b.extrude_xy([(x0, spring_y), (x1, spring_y), (x0, y0)], -oz, -iz, STONE)

    # 6. North stone end wall & barrel vault tympanum (Z in [+2.70, +3.00])
    # Exact recessed rectangular window cutout: X in [-1.20, +1.20], Y in [1.65, 3.26] for Prison_BarredWindow!
    win_hx = 1.20
    win_y0, win_y1 = 1.65, 3.26
    # Lower apron wall below window sill
    b.box(-ix, ix, 0.000, win_y0, iz, oz, STONE)
    b.box(-ix, ix, 0.000, 0.24, iz - 0.04, iz, SHADOW)
    # Left & right vertical piers flanking window (up to spring_y = 2.55m)
    b.box(-ix, -win_hx, win_y0, spring_y, iz, oz, STONE)
    b.box(win_hx, ix, win_y0, spring_y, iz, oz, STONE)
    # Upper tympanum masonry cleanly clipped around window top (Y = 3.26m)
    for k in range(n_vseg):
        x0, y0 = v_in[k]
        x1, y1 = v_in[k + 1]
        if x1 <= x0 + 1e-5:
            continue
        # Sub-clip interval against [-win_hx, +win_hx] so window cutout has exact vertical jambs
        cuts = sorted({x0, x1} | {cx for cx in (-win_hx, win_hx) if x0 < cx < x1})
        for ci in range(len(cuts) - 1):
            sx0, sx1 = cuts[ci], cuts[ci + 1]
            t0 = (sx0 - x0) / (x1 - x0)
            t1 = (sx1 - x0) / (x1 - x0)
            sy0 = y0 + (y1 - y0) * t0
            sy1 = y0 + (y1 - y0) * t1
            mid_x = 0.5 * (sx0 + sx1)
            bot_y = win_y1 if abs(mid_x) < win_hx else spring_y
            if sy0 > bot_y + 1e-4 and sy1 > bot_y + 1e-4:
                b.extrude_xy([(sx0, bot_y), (sx1, bot_y), (sx1, sy1), (sx0, sy0)], iz, oz, STONE)
            elif sy1 > bot_y + 1e-4:
                b.extrude_xy([(sx0, bot_y), (sx1, bot_y), (sx1, sy1)], iz, oz, STONE)
            elif sy0 > bot_y + 1e-4:
                b.extrude_xy([(sx0, bot_y), (sx1, bot_y), (sx0, sy0)], iz, oz, STONE)

    # Interior stone window sill ledge & lintel relief
    b.box(-win_hx - 0.10, win_hx + 0.10, win_y0 - 0.08, win_y0, iz - 0.06, iz + 0.02, SHADOW, bevel=0.010)

    # 7. Subtle faceted interior stone ashlar relief blocks (catches silver moonlight cleanly)
    ashlar_blocks = [
        # (wall, pos_along, y0, length, height, mat)
        ("W", -1.60, 0.55, 0.72, 0.30, SHADOW),
        ("W", 0.35, 1.25, 0.85, 0.32, STONE),
        ("W", -0.85, 1.85, 0.78, 0.28, SHADOW),
        ("W", 1.55, 0.85, 0.68, 0.30, SHADOW),
        ("S", -1.45, 0.72, 0.82, 0.30, SHADOW),
        ("S", 0.40, 1.48, 0.90, 0.32, STONE),
        ("S", 1.50, 0.60, 0.74, 0.28, SHADOW),
        ("S", -0.55, 2.25, 0.88, 0.30, SHADOW),
        ("N", -1.85, 0.68, 0.76, 0.30, SHADOW),
        ("N", 1.82, 0.92, 0.72, 0.28, SHADOW),
        ("N", 0.00, 0.55, 0.96, 0.30, SHADOW),
        ("E", -1.55, 0.75, 0.78, 0.30, SHADOW),
        ("E", -1.10, 1.62, 0.70, 0.28, STONE),
        ("E", 1.75, 1.15, 0.68, 0.30, SHADOW),
    ]
    for wall, pos, ay0, alen, ah, amat in ashlar_blocks:
        if wall == "W":
            b.box(-ix, -ix + 0.025, ay0, ay0 + ah, pos - alen * 0.5, pos + alen * 0.5, amat, bevel=0.006)
        elif wall == "E":
            b.box(ix - 0.025, ix, ay0, ay0 + ah, pos - alen * 0.5, pos + alen * 0.5, amat, bevel=0.006)
        elif wall == "S":
            b.box(pos - alen * 0.5, pos + alen * 0.5, ay0, ay0 + ah, -iz, -iz + 0.025, amat, bevel=0.006)
        else:
            b.box(pos - alen * 0.5, pos + alen * 0.5, ay0, ay0 + ah, iz - 0.025, iz, amat, bevel=0.006)

    return b.export(out_dir)


def build_prison_arched_peephole_door(out_dir):
    """Act 5 arched stone-framed iron-studded prison cell door w/ warm amber peephole.

    Target Dimensions: 1.45m (X) x 0.34m (Z) x 2.45m (Y).
    Pivot: bottom-center Y=0.000m; interior face strictly faces +Z (rotated yaw=-90 on East cell wall).
    """
    b = FacetedBuilder("Prison_ArchedPeepholeDoor")
    brass = "Mat_BrassGold"
    glow = "Accent_WindowGlow"

    # 1. Arched stone door frame & threshold sill (X in [-0.725,+0.725], Z in [-0.170,+0.170], Y in [0.000,+2.450])
    inner = arch_profile(0.0, 0.055, 1.700, 0.520, 0.520, segments=12)
    outer = arch_profile(0.0, 0.000, 1.725, 0.725, 0.725, segments=12)
    b.arch_band(inner, outer, -0.170, 0.145, STONE)
    b.box(-0.725, 0.725, 0.000, 0.068, -0.170, 0.170, STONE, bevel=0.012)

    # Raised chamfered radial stone voussoir blocks & central keystone on interior (+Z) face
    n_v = 9
    for k in range(n_v):
        a0 = math.pi * (k + 0.08) / n_v
        a1 = math.pi * (k + 0.92) / n_v
        r_in = 0.525
        r_out = 0.725 if k != n_v // 2 else 0.725
        y_sp = 1.715
        v_quad = [
            (-r_in * math.cos(a0), y_sp + r_in * math.sin(a0)),
            (-r_in * math.cos(a1), y_sp + r_in * math.sin(a1)),
            (-r_out * math.cos(a1), y_sp + r_out * math.sin(a1)),
            (-r_out * math.cos(a0), y_sp + r_out * math.sin(a0)),
        ]
        z_proj = 0.170 if k % 2 == 0 else 0.158
        b.extrude_xy(v_quad, 0.125, z_proj, STONE)

    # Vertical stone jamb quoin blocks flanking door
    for sx in (-1, 1):
        for q in range(4):
            qy0 = 0.09 + q * 0.40
            qy1 = qy0 + 0.34
            x_in = sx * 0.525
            x_out = sx * 0.725
            z_proj = 0.168 if q % 2 == 0 else 0.156
            b.box(min(x_in, x_out), max(x_in, x_out), qy0, qy1, 0.125, z_proj, STONE, bevel=0.008)

    # 2. Heavy recessed dark mahogany timber arched door leaf (Z in [-0.075, +0.055])
    leaf = arch_profile(0.0, 0.055, 1.700, 0.530, 0.530, segments=12)
    b.extrude_xy(leaf, -0.075, 0.055, WOOD)
    # Recessed vertical plank battens on interior face
    for px in (-0.32, -0.11, 0.11, 0.32):
        py_top = 1.70 + 0.51 * math.sqrt(max(0.0, 1.0 - (px / 0.52) ** 2))
        b.box(px - 0.010, px + 0.010, 0.07, py_top - 0.04, 0.048, 0.062, IRON)

    # 3. Forged wrought-iron perimeter arch band, 3 horizontal strap hinges & rivet studs
    band_in = arch_profile(0.0, 0.065, 1.700, 0.465, 0.465, segments=12)
    band_out = arch_profile(0.0, 0.065, 1.700, 0.520, 0.520, segments=12)
    b.arch_band(band_in, band_out, 0.052, 0.076, IRON)

    for sy in (0.42, 1.12, 1.70):
        b.box(-0.515, 0.515, sy - 0.042, sy + 0.042, 0.054, 0.088, IRON, bevel=0.008)
        # Forged hinge barrels on left jamb (-X)
        b.turn([(0.024, 0.0), (0.024, 0.11)], IRON, (-0.49, sy - 0.055, 0.095), sides=6)
        # Iron rivet studs along each horizontal strap
        for rx in (-0.42, -0.26, -0.10, 0.10, 0.26, 0.42):
            b.box(rx - 0.016, rx + 0.016, sy - 0.016, sy + 0.016, 0.084, 0.102, IRON, bevel=0.004)

    # Arch perimeter iron rivet studs
    for k in range(1, 8):
        ang = math.pi * k / 8.0
        rx = -0.492 * math.cos(ang)
        ry = 1.700 + 0.492 * math.sin(ang)
        b.box(rx - 0.015, rx + 0.015, ry - 0.015, ry + 0.015, 0.072, 0.090, IRON, bevel=0.004)

    # 4. Glowing warm amber eye-level peephole (Y = 1.56m, X = 0.0)
    py_c = 1.56
    # Outer forged-iron peephole frame & sliding shutter cover
    b.box(-0.125, 0.125, py_c - 0.135, py_c + 0.135, 0.054, 0.096, IRON, bevel=0.010)
    # Warm glowing amber glass aperture (Accent_WindowGlow!)
    b.box(-0.078, 0.078, py_c - 0.088, py_c + 0.088, 0.072, 0.102, glow)
    # 3 slender vertical iron peephole grille bars across amber glow
    for gx in (-0.042, 0.000, 0.042):
        b.box(gx - 0.006, gx + 0.006, py_c - 0.094, py_c + 0.094, 0.096, 0.112, IRON)
    # Small slid-open iron peephole flap & brass thumb-stud to the left
    b.box(-0.225, -0.125, py_c - 0.085, py_c + 0.085, 0.060, 0.092, IRON, bevel=0.006)
    b.turn([(0.016, 0.0), (0.016, 0.024)], brass, (-0.175, py_c, 0.090), sides=6, axis="z")

    # 5. Right-side iron lock escutcheon & brass pull ring / latch (X = +0.34, Y = 1.04m)
    lx, ly = 0.34, 1.04
    b.box(lx - 0.068, lx + 0.068, ly - 0.115, ly + 0.115, 0.054, 0.098, IRON, bevel=0.010)
    # Brass central rose boss & latch handle
    b.turn([(0.036, 0.0), (0.030, 0.025), (0.016, 0.042)], brass, (lx, ly + 0.02, 0.096), sides=8, axis="z")
    # Faceted octagonal brass pull ring hanging cleanly below boss
    r_ring = 0.048
    ring_c = (lx, ly - 0.032, 0.128)
    for k in range(8):
        a0 = math.tau * k / 8.0
        a1 = math.tau * (k + 1) / 8.0
        p0 = (ring_c[0] + r_ring * math.cos(a0), ring_c[1] + r_ring * math.sin(a0), ring_c[2])
        p1 = (ring_c[0] + r_ring * math.cos(a1), ring_c[1] + r_ring * math.sin(a1), ring_c[2])
        b.rod(p0, p1, 0.009, brass, sides=6)

    return b.export(out_dir)


def build_prison_stool_czech_paper(out_dir):
    """Act 5 rustic wooden prison stool topped w/ folded yellowed Czech traveler newspaper.

    Target Dimensions: 0.44m (X) x 0.44m (Z) x 0.52m (Y).
    Pivot: bottom-center Y=0.000m; newspaper fold crest reaches exact Y=0.520m.
    """
    b = FacetedBuilder("Prison_StoolCzechPaper")
    cream = "Mat_CreamStone"

    seat_bot = 0.435
    seat_top = 0.484

    # 1. Rustic chamfered round wooden stool seat (exact radius 0.220m -> 0.440m diameter!)
    b.turn([
        (0.205, seat_bot),
        (0.220, seat_bot + 0.012),
        (0.220, seat_top - 0.010),
        (0.208, seat_top),
    ], WOOD, (0.0, 0.0, 0.0), sides=12)
    # Under-seat apron block reinforcing leg joints
    b.turn([(0.155, 0.395), (0.165, seat_bot + 0.005)], WOOD, (0.0, 0.0, 0.0), sides=8)

    # 2. 4 splayed tapered rustic wooden legs (Y = 0.000 -> 0.445m)
    leg_angles = [math.radians(45 + 90 * k) for k in range(4)]
    leg_bots = []
    leg_mids = []
    for ang in leg_angles:
        c, s = math.cos(ang), math.sin(ang)
        p_top = (0.132 * c, 0.442, 0.132 * s)
        p_bot = (0.190 * c, 0.008, 0.190 * s)
        # Lower stretcher rung intersection at Y = 0.148m
        t_r = (0.148 - 0.008) / (0.442 - 0.008)
        p_mid = (
            p_bot[0] + (p_top[0] - p_bot[0]) * t_r,
            0.148,
            p_bot[2] + (p_top[2] - p_bot[2]) * t_r,
        )
        leg_bots.append(p_bot)
        leg_mids.append(p_mid)
        b.rod(p_bot, p_top, 0.020, WOOD, tip=0.025, sides=6)
        # Flat grounded wooden foot pad resting flush at exact Y = 0.000m
        b.turn([(0.022, 0.000), (0.022, 0.018)], WOOD, (p_bot[0], 0.0, p_bot[2]), sides=6)

    # 4 mortised horizontal stretcher rungs connecting adjacent splayed legs
    for k in range(4):
        b.rod(leg_mids[k], leg_mids[(k + 1) % 4], 0.013, WOOD, sides=6)

    # 3. Folded yellowed Czech traveler newspaper clipping on top (Y = 0.484 -> exact 0.520m)
    yaw = math.radians(18.0)
    cy, sy = math.cos(yaw), math.sin(yaw)

    def rot_pt(u, y, v):
        return (u * cy - v * sy, y, u * sy + v * cy)

    def paper_quad_prism(u0, u1, v0, v1, y_pts_bot, y_pts_top, mat):
        # y_pts order: (u0,v0), (u1,v0), (u1,v1), (u0,v1)
        ring_bot = [
            rot_pt(u0, y_pts_bot[0], v0),
            rot_pt(u1, y_pts_bot[1], v0),
            rot_pt(u1, y_pts_bot[2], v1),
            rot_pt(u0, y_pts_bot[3], v1),
        ]
        ring_top = [
            rot_pt(u0, y_pts_top[0], v0),
            rot_pt(u1, y_pts_top[1], v0),
            rot_pt(u1, y_pts_top[2], v1),
            rot_pt(u0, y_pts_top[3], v1),
        ]
        b.loft([ring_bot, ring_top], mat)

    # Lower folded newspaper stack (aged yellowed broadsheet, Mat_WarmOchre)
    paper_quad_prism(
        -0.130, 0.130, -0.098, 0.098,
        (seat_top, seat_top, seat_top, seat_top),
        (seat_top + 0.005, seat_top + 0.006, seat_top + 0.005, seat_top + 0.005),
        OCHRE,
    )
    # Upper folded cream-yellow newspaper broadsheet with crisp thin V-tent fold peaking at Y = 0.520m!
    # Left page rising toward center fold crease at u = 0.0
    paper_quad_prism(
        -0.122, 0.000, -0.092, 0.092,
        (seat_top + 0.005, seat_top + 0.026, seat_top + 0.025, seat_top + 0.005),
        (seat_top + 0.011, 0.520, 0.519, seat_top + 0.011),
        cream,
    )
    # Right page sloping down from center fold crease with lightly curled corner
    paper_quad_prism(
        0.000, 0.122, -0.092, 0.092,
        (seat_top + 0.026, seat_top + 0.007, seat_top + 0.005, seat_top + 0.025),
        (0.520, seat_top + 0.014, seat_top + 0.011, 0.519),
        cream,
    )
    # Crisp printed newspaper masthead & column ink relief strips hugging both sloped pages
    def left_page_y(u):
        t = (u + 0.122) / 0.122
        return (seat_top + 0.011) * (1.0 - t) + 0.520 * t

    def right_page_y(u):
        t = u / 0.122
        return 0.520 * (1.0 - t) + (seat_top + 0.0125) * t

    # Masthead dark bar on left page
    u0, u1 = -0.104, -0.018
    paper_quad_prism(
        u0, u1, 0.048, 0.070,
        (left_page_y(u0) - 0.001, left_page_y(u1) - 0.001, left_page_y(u1) - 0.001, left_page_y(u0) - 0.001),
        (left_page_y(u0) + 0.002, left_page_y(u1) + 0.002, left_page_y(u1) + 0.002, left_page_y(u0) + 0.002),
        WOOD,
    )
    # Printed column lines on left page
    for vi in range(4):
        vv0 = -0.068 + vi * 0.028
        vv1 = vv0 + 0.014
        paper_quad_prism(
            -0.102, -0.018, vv0, vv1,
            (left_page_y(-0.102) - 0.001, left_page_y(-0.018) - 0.001, left_page_y(-0.018) - 0.001, left_page_y(-0.102) - 0.001),
            (left_page_y(-0.102) + 0.0015, left_page_y(-0.018) + 0.0015, left_page_y(-0.018) + 0.0015, left_page_y(-0.102) + 0.0015),
            OCHRE,
        )
    # Printed column lines on right page
    for vi in range(4):
        vv0 = -0.064 + vi * 0.032
        vv1 = vv0 + 0.014
        paper_quad_prism(
            0.018, 0.102, vv0, vv1,
            (right_page_y(0.018) - 0.001, right_page_y(0.102) - 0.001, right_page_y(0.102) - 0.001, right_page_y(0.018) - 0.001),
            (right_page_y(0.018) + 0.0015, right_page_y(0.102) + 0.0015, right_page_y(0.102) + 0.0015, right_page_y(0.018) + 0.0015),
            OCHRE,
        )

    return b.export(out_dir)


def build_v3_beach_prison(out_dir):
    return [
        build_beach_masson_bungalow(out_dir),
        build_beach_curved_sand_terrain(out_dir),
        build_beach_spring_cove_headland(out_dir),
        build_prison_vaulted_cell_shell(out_dir),
        build_prison_arched_peephole_door(out_dir),
        build_prison_stool_czech_paper(out_dir),
    ]


def build_all_beach_prison_fp(out_dir):
    return [
        build_beach_coastal_cliff(out_dir),
        build_beach_ocean_waves(out_dir),
        build_beach_masson_bungalow(out_dir),
        build_beach_curved_sand_terrain(out_dir),
        build_beach_spring_cove_headland(out_dir),
        build_prison_barred_window(out_dir),
        build_prison_iron_cot(out_dir),
        build_prison_stone_door_and_lantern(out_dir),
        build_prison_vaulted_cell_shell(out_dir),
        build_prison_arched_peephole_door(out_dir),
        build_prison_stool_czech_paper(out_dir),
        _build_fp_hand(out_dir, True),
        _build_fp_hand(out_dir, False),
        build_fp_revolver(out_dir),
        build_fp_cigarette(out_dir),
    ]


def _verify_v3_fbx(fbx_path, expected_wdh):
    """Re-import exported FBX and verify dimensions (±2%), 0 inverted normals, canonical mats ONLY."""
    reset_scene()
    bpy.ops.import_scene.fbx(filepath=fbx_path)
    mesh_objs = [o for o in bpy.context.scene.objects if o.type == "MESH"]
    if not mesh_objs:
        return None, [f"NO MESH OBJECTS in {os.path.basename(fbx_path)}"]

    errors = []
    total_verts = 0
    total_tris = 0
    zero_area = 0
    inverted = 0
    smooth_faces = 0
    mats = []
    u_xs, u_ys, u_zs = [], [], []

    for obj in mesh_objs:
        me = obj.data
        mw = obj.matrix_world
        total_verts += len(me.vertices)
        total_tris += sum(max(1, len(p.vertices) - 2) for p in me.polygons)
        smooth_faces += sum(1 for p in me.polygons if p.use_smooth)
        for m in me.materials:
            if m is None:
                errors.append(f"NULL MATERIAL in {os.path.basename(fbx_path)}")
                continue
            if m.name not in mats:
                mats.append(m.name)
            if m.name not in CANONICAL_MATERIALS:
                errors.append(f"NON-CANONICAL MATERIAL in {os.path.basename(fbx_path)}: {m.name}")

        bm = bmesh.new()
        bm.from_mesh(me)
        bmesh.ops.transform(bm, matrix=mw, verts=bm.verts)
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
            is_closed = all(len(e.link_faces) == 2 for cf in comp for e in cf.edges)
            if is_closed and len(comp) >= 4:
                vol = 0.0
                for cf in comp:
                    vs = [v.co for v in cf.verts]
                    v0 = vs[0]
                    for k in range(1, len(vs) - 1):
                        vol += v0.dot(vs[k].cross(vs[k + 1])) / 6.0
                if vol < -1e-7:
                    inverted += 1
        bm.free()

    umin = (round(min(u_xs), 4), round(min(u_ys), 4), round(min(u_zs), 4))
    umax = (round(max(u_xs), 4), round(max(u_ys), 4), round(max(u_zs), 4))
    # Actual W(X), D(Z), H(Y)
    actual_wdh = (
        round(umax[0] - umin[0], 4),
        round(umax[2] - umin[2], 4),
        round(umax[1] - umin[1], 4),
    )
    for axis_name, act, exp in zip(("W(X)", "D(Z)", "H(Y)"), actual_wdh, expected_wdh):
        err_pct = abs(act - exp) / exp * 100.0
        if err_pct > 2.0:
            errors.append(
                f"DIM MISMATCH {os.path.basename(fbx_path)} {axis_name}: actual={act:.4f}m vs target={exp:.4f}m ({err_pct:.2f}%)"
            )
    if inverted > 0:
        errors.append(f"INVERTED NORMALS ({inverted}) in {os.path.basename(fbx_path)}")
    if zero_area > 0:
        errors.append(f"ZERO-AREA FACES ({zero_area}) in {os.path.basename(fbx_path)}")
    if smooth_faces > 0:
        errors.append(f"SMOOTH FACES ({smooth_faces}) in {os.path.basename(fbx_path)}")

    return {
        "file": os.path.basename(fbx_path),
        "verts": total_verts,
        "tris": total_tris,
        "wdh": actual_wdh,
        "target_wdh": expected_wdh,
        "umin": umin,
        "umax": umax,
        "inverted": inverted,
        "zero_area": zero_area,
        "smooth": smooth_faces,
        "materials": mats,
    }, errors


if __name__ == "__main__":
    project_root = os.path.abspath(os.path.join(_SCRIPT_DIR, "..", ".."))
    out_dir = os.path.join(project_root, "Assets", "_Project", "Models", "Scenes")
    os.makedirs(out_dir, exist_ok=True)

    targets = {
        "Beach_MassonBungalow.fbx":     (10.60, 8.20, 5.20),
        "Beach_CurvedSandTerrain.fbx":  (185.00, 52.00, 3.20),
        "Beach_SpringCoveHeadland.fbx": (22.00, 20.00, 11.80),
        "Prison_VaultedCellShell.fbx":  (5.80, 6.00, 4.45),
        "Prison_ArchedPeepholeDoor.fbx": (1.45, 0.34, 2.45),
        "Prison_StoolCzechPaper.fbx":   (0.44, 0.44, 0.52),
    }

    exported = build_v3_beach_prison(out_dir)
    all_errors = []
    print(f"=== V3 Zone 3 & Zone 5 Blender Export & Verification ({len(exported)}/6 FBX) ===")
    for fname in exported:
        fpath = os.path.join(out_dir, fname)
        fsize = os.path.getsize(fpath) if os.path.isfile(fpath) else 0
        info, errs = _verify_v3_fbx(fpath, targets[fname])
        all_errors.extend(errs)
        if info:
            print(
                f"  {fname:30s} | {fsize:7d} B | V={info['verts']:5d} T={info['tris']:5d} | "
                f"W×D×H={info['wdh']} (target={info['target_wdh']}) | "
                f"min={info['umin']} max={info['umax']} | "
                f"INV={info['inverted']} Z={info['zero_area']} SM={info['smooth']} | "
                f"mats={info['materials']}"
            )
    if all_errors:
        print("VERIFICATION ERRORS:")
        for e in all_errors:
            print("  ERROR:", e)
        sys.exit(1)
    print("ALL 6 ZONE 3/5 V3 FBX ASSETS PASSED 100% VERIFICATION!")
