"""Outstander character canon V6 — slender 8-head faceted mannequins.

Every figure is built from one proportion canon measured in head units
(H = stature / 8) and posed through a small spine chain, so standing, seated
and hunched variants share anatomy. The cool-white / slate mannequin body
carries exactly one signature colour per character (Marie's stripe pair and
Raymond's tie + wrist wrap are the documented exceptions).
"""

from dataclasses import dataclass
from math import cos, pi, radians, sin

from mathutils import Matrix, Vector

from char_sculpt import (
    BLADE, CANARY, COBALT, CRIMSON, CYAN, GOLD, MAGENTA, ORANGE, RED, SCARLET, SLATE, TERRACOTTA,
    WHITE, WOOD,
    Mesh, anchor, foot, oval, relief, ring_mix, rings_at_height, sample_rings, scaled, sect,
    tube, u2b,
)


SEAT = .46
DOG_OFFSET = (-.46, 0, .14)  # SculptedActorBuilder.cs
SIDES = 16

# Landmark heights in head units for an upright figure (crown = 8).
CANON = {
    "crown": 8.0, "chin": 7.0, "neck": 6.70, "shoulder": 6.30, "armpit": 6.18,
    "chest": 5.95, "waist": 5.15, "hip": 4.40, "hip_joint": 4.25, "crotch": 4.0,
    "knee": 2.15, "ankle": .30,
}
UPPER_ARM, FOREARM, HAND = 1.42, 1.20, .80

# Half widths / depths in head units.
BUILDS = {
    "male":   dict(shoulder=1.00, chest=.74, waist=.58, hips=.66, depth=.46, neck=.205,
                   arm=.20, thigh=.35, calf=.23, leg_x=.34, bust=0.0, foot=.19),
    "female": dict(shoulder=.86, chest=.64, waist=.48, hips=.74, depth=.44, neck=.18,
                   arm=.165, thigh=.34, calf=.21, leg_x=.36, bust=.05, foot=.17),
    "stocky": dict(shoulder=1.04, chest=.84, waist=.74, hips=.80, depth=.58, neck=.22,
                   arm=.23, thigh=.40, calf=.26, leg_x=.40, bust=0.0, foot=.20),
    "frail":  dict(shoulder=.90, chest=.66, waist=.60, hips=.64, depth=.44, neck=.17,
                   arm=.18, thigh=.31, calf=.20, leg_x=.33, bust=0.0, foot=.18),
}


@dataclass(frozen=True)
class Actor:
    name: str
    stature: float                 # upright crown height in metres (8 heads)
    seated: bool = False
    build: str = "male"
    garment: str = "suit"          # shirt, suit, vest, bib, dress, stripes, panel, robe, coat
    torso: str = WHITE
    trousers: str = SLATE
    hem: float = 0.0               # skirt / robe hem height in head units (0 = trousers)
    sleeve: float = 1.0            # 0 bare, .30 cap, .45 short, .62 rolled, 1 long
    hair: str = ""
    hat: str = ""
    hands: str = ""
    posture: tuple = (0, -2, 3, 6)  # pelvis, lumbar, thorax, neck lean (degrees, + = forward)
    head_pitch: float = 0.0
    shape: tuple = ()               # (key, value) overrides of the build widths
    face: str = ""                  # "" | apple | boxer
    extras: tuple = ()              # moustache, ears, pince_nez, bowtie, felt_hat, sandals
    pose: str = ""                  # "" | orator | clasp | behind | stiff
    plaster: bool = True            # pure plaster-white body; only the signature keeps colour
    hand_style: str = ""            # override for empty hands: fist | flat

    @property
    def height(self):
        return self.stature


# --------------------------------------------------------------------------- spine

class Spine:
    """Piecewise-rigid chain: hip joint, lumbar, thorax, neck pivots."""

    PIVOTS = (CANON["hip_joint"], CANON["waist"], CANON["chest"], CANON["neck"])

    def __init__(self, H, origin, degrees):
        self.H = H
        self.heights = [k * H for k in self.PIVOTS]
        self.pos = [Vector(origin)]
        self.rot = [Matrix.Rotation(radians(degrees[0]), 3, "X")]
        for i in range(1, 4):
            span = Vector((0, self.heights[i] - self.heights[i - 1], 0))
            self.pos.append(self.pos[-1] + self.rot[-1] @ span)
            self.rot.append(self.rot[-1] @ Matrix.Rotation(radians(degrees[i]), 3, "X"))

    def segment(self, y):
        k = 0
        for i, h in enumerate(self.heights):
            if y >= h - 1e-9:
                k = i
        return k

    def map(self, p):
        p = Vector(p)
        k = self.segment(p.y)
        return self.pos[k] + self.rot[k] @ Vector((p.x, p.y - self.heights[k], p.z))

    def map_ring(self, ring):
        return [tuple(self.map(p)) for p in ring]


def figure(actor):
    H = actor.stature / 8
    b = dict(BUILDS[actor.build], belly=0.0)
    b.update(dict(actor.shape))
    if actor.seated:
        origin = (0, SEAT + .36 * H, .02)
        spine = Spine(H, origin, actor.posture)
    else:
        origin = (0, CANON["hip_joint"] * H, 0)
        spine = Spine(H, origin, actor.posture)
    return H, b, spine


# --------------------------------------------------------------------------- head

HEAD_SPEC = (  # y, z centre, half width, front, back, tilt (head units; chin at y=.34)
    (.45, .035, .20, .21, .20, -.45),
    (.62, .04, .30, .31, .31, -.18),
    (.84, .025, .32, .34, .45, 0),
    (1.00, .01, .35, .35, .49, 0),
    (1.14, .00, .345, .34, .49, 0),
    (1.26, -.02, .29, .29, .42, 0),
    (1.335, -.04, .17, .17, .24, 0),
    (1.355, -.05, .07, .06, .10, 0),
)
HEAD_SIDES = 12
HEAD_AXIS_Z = -.03


def head_rings(actor, H):
    fem = .94 if actor.build == "female" else 1.0
    wide = 1.06 if actor.build == "stocky" else 1.0
    rings = []
    for y, zc, w, f, bk, tilt in HEAD_SPEC:
        ring = sect(0, y * H, zc * H, w * H * fem * wide, f * H, bk * H,
                    sides=HEAD_SIDES, square=2.15, tilt=tilt)
        rings.append(ring)
    # Broad facial plane, a wedge of nose and a brow ridge.
    for k in (2, 3, 4):
        for i in (1, 11):
            x, y, z = rings[k][i]
            rings[k][i] = (x * .97, y, z + .035 * H)
    if actor.face == "apple":
        # "une petite figure de pomme": round, full cheeks, small chin.
        for k, f in ((0, 1.30), (1, 1.18), (2, 1.10), (3, 1.04)):
            rings[k] = [(x * f, y, z) for x, y, z in rings[k]]
    x, y, z = rings[2][0]
    if actor.face == "boxer":
        # "un nez de boxeur": flattened, broad nose.
        rings[2][0] = (x, y - .03 * H, z + .028 * H)
        for i in (1, 11):
            px, py, pz = rings[2][i]
            rings[2][i] = (px * 1.04, py, pz + .02 * H)
    else:
        rings[2][0] = (x, y - .02 * H, z + .045 * H)
    x, y, z = rings[3][0]
    rings[3][0] = (x, y, z + .025 * H)
    x, y, z = rings[0][0]
    rings[0][0] = (x, y - .015 * H, z + .01 * H)
    return rings


def radial(ring, factor, H, lift=0.0):
    """Scale a head-space ring about the skull axis (XZ) and lift it."""
    az = HEAD_AXIS_Z * H
    if not isinstance(factor, (list, tuple)):
        factor = [factor] * len(ring)
    return [(x * f, y + lift * H, az + (z - az) * f) for (x, y, z), f in zip(ring, factor)]


def head_cover(mesh, rings, H, edge, outer, slot):
    """Closed hair / hat shell: a lining hidden inside the skull, a visible
    rim at `edge`, then the `outer` layers up to the crown."""
    lining = [radial(rings[5], .45, H), radial(edge, .78, H, .10), radial(edge, .97, H)]
    mesh.loft(lining + outer, slot)


def hair_shell(mesh, rings, H, hairline, flare, slot, *, top_lift=.06, volume=1.08, quiff=0.0):
    edge = rings_at_height(rings, [h * H for h in hairline])
    outer = [radial(edge, flare, H)]
    vol = volume if isinstance(volume, (list, tuple)) else [volume] * HEAD_SIDES
    for t in (.22, .46, .72):
        mid = rings_at_height(rings, [(h + (1.06 - h) * t) * H if h < 1.06 else h * H + .02 * H * t
                                      for h in hairline])
        grow = [max(1.045, f + (v - f) * t) for f, v in zip(flare, vol)]
        outer.append(radial(mid, grow, H, top_lift * .2 * t))
    top_rings = rings[4:]
    for k, ring in enumerate(top_rings):
        lift = top_lift * (k + 1) / len(top_rings)
        layer = radial(ring, volume, H, lift)
        if quiff:
            layer = [(x, y + quiff * H * max(0, (z / H + .1)) * 1.6, z + quiff * H * .4)
                     for x, y, z in layer]
        # Keep the shell above its own lower edge on every column.
        layer = [(x, max(y, o[1] + .02 * H), z) for (x, y, z), o in zip(layer, outer[-1])]
        outer.append(layer)
    head_cover(mesh, rings, H, edge, outer, slot)


def build_head(actor, H, b):
    mesh = Mesh("HeadGroup")
    rings = head_rings(actor, H)
    skull = mesh.loft(rings, WHITE)
    del skull
    neck_w = b["neck"] * H
    tube(mesh, [
        ((0, -.34 * H, -.02 * H), neck_w * 1.05, neck_w * 1.05),
        ((0, .02 * H, 0), neck_w, neck_w * 1.02),
        ((0, .42 * H, .02 * H), neck_w * .96, neck_w),
        ((0, .62 * H, .00), neck_w * .9, neck_w * .9),
    ], WHITE, sides=10, reference=(1, 0, 0))

    if actor.hair == "bob":
        hair_shell(mesh, rings, H,
                   [1.13, 1.11, .78, .64, .62, .63, .65, .63, .62, .64, .78, 1.11],
                   [1.05, 1.07, 1.16, 1.22, 1.22, 1.20, 1.18, 1.20, 1.22, 1.22, 1.16, 1.07],
                   SLATE, top_lift=.07, volume=1.12)
    elif actor.hair == "swept":
        hair_shell(mesh, rings, H,
                   [1.15, 1.18, 1.08, .98, .88, .80, .77, .80, .88, .98, 1.08, 1.18],
                   [1.04, 1.04, 1.03, 1.02, 1.02, 1.02, 1.02, 1.02, 1.02, 1.02, 1.03, 1.04],
                   SLATE, top_lift=.10,
                   volume=[1.18, 1.15, 1.10, 1.07, 1.06, 1.06, 1.06, 1.06, 1.06, 1.07, 1.10, 1.15])

    if actor.hat == "scarf":
        # "un foulard ... sur la tête", knotted at the nape.
        hair_shell(mesh, rings, H,
                   [1.15, 1.14, 1.06, .90, .74, .64, .60, .64, .74, .90, 1.06, 1.14],
                   [1.09, 1.09, 1.10, 1.12, 1.13, 1.13, 1.13, 1.13, 1.13, 1.12, 1.10, 1.09],
                   WHITE, top_lift=.08, volume=1.12)
        knot = Vector((0, .76 * H, -.34 * H))
        tube(mesh, [(knot + Vector((0, .05 * H, .06 * H)), .07 * H, .06 * H),
                    (knot, .09 * H, .07 * H), (knot + Vector((0, -.16 * H, -.05 * H)), .06 * H, .03 * H),
                    (knot + Vector((0, -.30 * H, -.06 * H)), .03 * H, .015 * H)],
             WHITE, sides=8, reference=(1, 0, 0))
        # "sous les yeux un bandeau qui faisait le tour de la tête.
        #  À la hauteur du nez, le bandeau était plat."
        low = rings_at_height(rings, [.74 * H] * HEAD_SIDES)
        high = rings_at_height(rings, [.88 * H] * HEAD_SIDES)
        for ring in (low, high):
            flat = max(ring[i][2] for i in (11, 0, 1))
            for i in (11, 0, 1):
                ring[i] = (ring[i][0], ring[i][1], flat)
        mesh.band(low, high, RED, .030 * H,
                  axis_of=lambda p: Vector((0, p.y, HEAD_AXIS_Z * H)))
    if actor.hat == "nurse":
        axis = Vector((0, 0, HEAD_AXIS_Z * H))
        base = rings_at_height(rings, [h * H for h in
                                       (1.10, 1.09, 1.06, 1.02, .98, .95, .94, .95, .98, 1.02, 1.06, 1.09)])

        def grow(ring, f, lift, fz=None):
            return [(axis.x + (x - axis.x) * f, y + lift * H, axis.z + (z - axis.z) * (fz or f))
                    for x, y, z in ring]
        head_cover(mesh, rings, H, base, [
            grow(base, 1.07, 0), grow(base, 1.10, .14),
            grow(base, 1.12, .34), grow(base, 1.04, .48), grow(base, .70, .53),
        ], WHITE)
        # Signature: the red bandage blindfolds her across the eyes.
        low = rings_at_height(rings, [.90 * H] * HEAD_SIDES)
        high = rings_at_height(rings, [1.04 * H] * HEAD_SIDES)
        mesh.band(low, high, RED, .032 * H,
                  axis_of=lambda p: Vector((0, p.y, HEAD_AXIS_Z * H)))
    elif actor.hat == "cloche":
        axis = Vector((0, 0, HEAD_AXIS_Z * H))
        base = rings_at_height(rings, [h * H for h in
                                       (1.01, 1.0, .97, .90, .84, .80, .78, .80, .84, .90, .97, 1.0)])

        def grow(ring, f, lift):
            return [(axis.x + (x - axis.x) * f, y + lift * H, axis.z + (z - axis.z) * f)
                    for x, y, z in ring]
        # A deep bell pulled down to the brow with a short, down-turned brim.
        head_cover(mesh, rings, H, base, [
            grow(base, 1.06, .04), grow(base, 1.15, -.06),
            grow(base, 1.17, -.02), grow(base, 1.12, .10), grow(base, 1.13, .24),
            grow(base, 1.10, .36), grow(base, .98, .46), grow(base, .78, .53),
            grow(base, .46, .58), grow(base, .15, .60),
        ], CANARY)
    if "moustache" in actor.extras:
        # Céleste's and the concierge's white moustaches.
        pts = [(-.19, .73), (-.06, .80), (0, .785), (.06, .80), (.19, .73), (.13, .69), (0, .745), (-.13, .69)]
        front = [(x * H, y * H, (.395 - 1.3 * x * x) * H) for x, y in pts]
        mesh.solid(front, [(x, y, z - .07 * H) for x, y, z in front], WHITE)
    if "ears" in actor.extras:
        # Pérez's "curieuses oreilles ballantes et mal ourlées".
        for side in (-1, 1):
            c = Vector((side * .335 * H, .86 * H, -.03 * H))
            mesh.loft([sect(c.x + side * .02 * H * abs(sin(f)), c.y + .15 * H * sin(f), c.z,
                            .045 * H * cos(f) + .004 * H, .09 * H * cos(f) + .004 * H, sides=8)
                       for f in (-1.2, -.5, .3, 1.1)], WHITE)
    if "pince_nez" in actor.extras:
        # The prosecutor's "lorgnon".
        for side in (-1, 1):
            c = Vector((side * .11 * H, .96 * H, .372 * H))
            tube(mesh, [(c - Vector((0, 0, .012 * H)), .058 * H, .058 * H),
                        (c + Vector((0, 0, .012 * H)), .058 * H, .058 * H)], SLATE, sides=8)
        tube(mesh, [((-.06 * H, .985 * H, .40 * H), .012 * H, .012 * H),
                    ((.06 * H, .985 * H, .40 * H), .012 * H, .012 * H)], SLATE, sides=6, reference=(0, 1, 0))
    return mesh, rings


# --------------------------------------------------------------------------- torso

def torso_rings(actor, H, b):
    """Ordered (key, ring) pairs in upright local space, crotch to neck."""
    dk = b["depth"] / .46
    hips, waist, chest, sh = b["hips"], b["waist"], b["chest"], b["shoulder"]

    def S(y, w, f, bk, zc=0.0, sq=2.3):
        return sect(0, y * H, zc * H, w * H, f * H * dk, bk * H * dk, sides=SIDES, square=sq)

    rings = [
        ("crotch", S(3.95, hips * .62, .30, .34, -.02, 2.0)),
        ("hipl", S(4.15, hips * .93, .40, .47, -.03, 2.3)),
        ("hip", S(4.40, hips, .42, .53, -.04, 2.4)),
        ("iliac", S(4.78, (hips + waist) / 2, .40 + b["belly"] * .8, .45, -.03, 2.3)),
        ("waist", S(5.15, waist, .38 + b["belly"], .39, -.01, 2.2)),
        ("rib", S(5.52, waist + (chest - waist) * .6, .44 + b["belly"] * .55, .41, .01, 2.5)),
    ]
    if b["bust"]:
        rings.append(("underbust", S(5.74, waist + (chest - waist) * .85, .44, .40, .02, 2.5)))
    rings += [
        ("chest", S(5.95, chest, .48 + b["bust"], .43, .02, 2.4)),
        ("armpit", S(6.18, chest * .97, .43, .43, .0, 2.4)),
    ]
    yw = sh * .79
    yoke = S(6.47, yw, .30, .34, -.03, 2.3)
    yoke = [(x, y - .13 * H * (abs(x) / (yw * H)) ** 1.6, z) for x, y, z in yoke]
    rings.append(("yoke", yoke))
    n = b["neck"]
    trap = sect(0, 6.66 * H, -.05 * H, n * 1.85 * H, n * 1.25 * H, n * 1.45 * H, sides=SIDES, square=2.1)
    trap = [(x, y - .07 * H * (abs(x) / (n * 1.85 * H)) ** 2, z) for x, y, z in trap]
    rings.append(("trap", trap))
    rings.append(("neck", sect(0, 6.80 * H, -.06 * H, n * 1.08 * H, n * 1.10 * H, n * 1.15 * H,
                               sides=SIDES, square=2.0)))
    return rings


def faces(*indices):
    return set(i % SIDES for i in indices)


V_SHALLOW = faces(15, 0)
V_DEEP = faces(14, 15, 0, 1)
V_COLLAR = faces(13, 14, 15, 0, 1, 2)
PANEL = faces(13, 14, 15, 0, 1, 2)


def mixed(base, accent, which):
    return [accent if i in which else base for i in range(SIDES)]


def torso_slots(actor, keys):
    """Material for each band between consecutive torso rings."""
    g = actor.garment
    out = []
    for lo, hi in zip(keys, keys[1:]):
        lower = lo in {"crotch", "hipl", "hip", "iliac"}
        if g == "overall":
            # "bleu de chauffe": a one-piece workman's boiler suit.
            slot = {"yoke": mixed(SLATE, WHITE, faces(15, 0)),
                    "trap": mixed(SLATE, WHITE, V_COLLAR)}.get(lo, SLATE)
        elif g == "apron":
            # Céleste: slate shirt, long white bib apron.
            slot = {"crotch": SLATE, "hipl": SLATE, "armpit": mixed(SLATE, WHITE, V_DEEP),
                    "yoke": SLATE, "trap": mixed(SLATE, WHITE, V_COLLAR)}.get(lo, mixed(SLATE, WHITE, PANEL))
        elif g == "shirt":
            slot = actor.trousers if lower else WHITE
        elif g in {"suit", "vest"}:
            slot = {"chest": mixed(SLATE, WHITE, V_SHALLOW),
                    "armpit": mixed(SLATE, WHITE, V_DEEP),
                    "yoke": mixed(SLATE, WHITE, V_COLLAR),
                    "trap": mixed(SLATE, WHITE, V_COLLAR)}.get(lo, SLATE)
            if g == "vest" and lo in {"crotch", "hipl"}:
                slot = actor.trousers
        elif g == "bib":
            slot = WHITE if lo == "trap" else mixed(SLATE, WHITE, PANEL)
        elif g == "panel":
            slot = mixed(SLATE, WHITE, PANEL) if lo not in {"yoke", "trap"} else mixed(SLATE, WHITE, V_COLLAR)
        elif g == "stripes":
            if lo in {"crotch", "hipl", "hip", "iliac", "waist"}:
                slot = None  # filled by stripe pass
            elif lo == "neckline":
                slot = mixed(WHITE, ORANGE, STRAPS)
            elif lo in {"yoke", "trap"}:
                slot = WHITE
            else:
                slot = ORANGE
        elif g == "robe":
            slot = actor.torso
            if actor.torso == SLATE and lo == "trap":
                slot = WHITE
        else:  # dress / coat
            slot = actor.torso
        out.append(slot)
    return out


STRAPS = faces(2, 3, 12, 13, 5, 6, 9, 10)
NECKLINE = (.10, .40, .80, .92, .55, .92, .86, .74, .66, .74, .86, .92, .55, .92, .80, .40)


def marie_neckline(upright):
    """Swap the armpit ring for a sleeveless V neckline between bust and yoke."""
    keys = [k for k, _ in upright]
    rings = dict(upright)
    line = ring_mix(rings["chest"], rings["yoke"], list(NECKLINE))
    out = [(k, r) for k, r in upright if k != "armpit"]
    out.insert(keys.index("chest") + 1, ("neckline", line))
    return out


# --------------------------------------------------------------------------- skirts

def skirt_rings_standing(actor, H, b):
    """Hem upward to just below the hip ring (upright local space)."""
    dk = b["depth"] / .46
    hips = b["hips"]
    robe = actor.garment == "robe"
    hem = actor.hem
    flare = .26 if robe else (.16 if actor.garment in {"stripes", "dress"} else .14)
    rings = []
    count = 5 if robe else 4
    for k in range(count):
        t = k / count               # 0 = hem
        y = hem + (4.10 - hem) * t
        w = hips + .05 + flare * (1 - t) ** 1.3
        f = (.44 + .12 * (1 - t)) * dk
        bk = (.52 + .10 * (1 - t)) * dk
        ring = sect(0, y * H, -.03 * H, w * H, f * H, (bk + (.10 * (1 - t) if actor.pose else 0)) * H,
                    sides=SIDES, square=2.25)
        if actor.pose == "orator":
            # Deep cast folds: alternate columns push in and out, fading toward the hips.
            amp = .045 * H * (1 - t) ** 1.2
            ring = [(x + (x / max(1e-6, (x * x + (z + .03 * H) ** 2) ** .5)) * amp * (1 if i % 2 else -1),
                     yy, z + ((z + .03 * H) / max(1e-6, (x * x + (z + .03 * H) ** 2) ** .5)) * amp * (1 if i % 2 else -1))
                    for i, (x, yy, z) in enumerate(ring)]
        rings.append(ring)
    return rings


def skirt_rings_seated(actor, H, b, hip_ring, legs):
    """Lap drape: from the hips the cloth runs along the thighs, over the knees
    and (for longer hems) falls in front of the shins.

    Ring index 0 starts at the front of the hip ring, travels over the top of
    the lap and ends at the front of the shins, so the loft never twists.
    """
    from math import atan2
    t, c = b["thigh"] * H * .92, b["calf"] * H
    hip = sum((l[0] for l in legs), Vector()) / 2
    knee = sum((l[1] for l in legs), Vector()) / 2
    ankle = sum((l[2] for l in legs), Vector()) / 2
    lx = max(abs(l[1].x) for l in legs)
    pitch = atan2(hip.y - knee.y, knee.z - hip.z)
    across = lx + t + .07 * H
    drop = max(0.0, CANON["knee"] - actor.hem)
    rings = []
    if actor.garment == "robe":
        rings.append(sect(0, .36 * H, ankle.z + .02 * H, across * 1.10, c + .22 * H, .55 * H,
                          sides=SIDES, square=2.3, tilt=-.04))
        rings.append(sect(0, knee.y - .80 * H, knee.z - .06 * H, across * 1.04, c + .20 * H, .40 * H,
                          sides=SIDES, square=2.3, tilt=.10))
    elif drop > .05:
        y = knee.y - drop * H
        z = knee.z + (ankle.z - knee.z) * (drop / 1.85) + .02 * H
        rings.append(sect(0, y, z, across * 1.02, c + .14 * H, c + .10 * H,
                          sides=SIDES, square=2.3, tilt=-.05))
    # Over the knee: half-way between the lap tilt and a hanging ring.
    rings.append(sect(0, knee.y - .10 * H, knee.z + .02 * H, across * 1.03,
                      t * .62 + .16 * H, t * .70, sides=SIDES, square=2.3,
                      tilt=(pi / 2 - pitch) * (.62 if drop > .05 or actor.garment == "robe" else .80)))
    for f, grow in ((.72, .10), (.30, .09)):
        p = hip.lerp(knee, f)
        r = t * (1 - .36 * f)
        rings.append(sect(0, p.y, p.z, across - .02 * H * f, r + grow * H, r * .98,
                          sides=SIDES, square=2.5, tilt=pi / 2 - pitch))
    hz = sum(q[2] for q in hip_ring) / SIDES
    hy = sum(q[1] for q in hip_ring) / SIDES
    rings.append(sect(0, (hy + hip.y) / 2 + .02 * H, hz + .10 * H, across * .98,
                      .52 * H, .50 * H, sides=SIDES, square=2.4, tilt=.75))
    return rings


# --------------------------------------------------------------------------- limbs

def arm_joints(actor, H, b, spine, side):
    """Shoulder, elbow, wrist and fingertip in posed (world) space."""
    sx = b["shoulder"] - b["arm"] * 1.05
    shoulder = spine.map((side * sx * H, CANON["shoulder"] * H, -.03 * H))
    seated = actor.seated
    name = actor.name
    clear = b["hips"] + b["arm"] * .62
    if actor.hem and not seated:
        clear = b["hips"] + .08 + b["arm"] * .62

    up, fore, hand = None, None, None
    if actor.pose == "orator" and side == 1:
        # The accusing arm: thrust up and forward over the dock.
        up, fore, hand = (.36, .20, .91), (.18, .64, .75), (.12, .58, .80)
    elif actor.pose == "orator" and side == -1:
        # Fist planted on the hip, elbow flung back: the orator's stance.
        up = Vector((-.62, -.70, -.36)).normalized()
        elbow = shoulder + up * UPPER_ARM * H
        target = spine.map((-(b["hips"] - .05) * H, 4.92 * H, .04 * H))
        wrist = elbow + (target - elbow).normalized() * FOREARM * H
        tip = wrist + Vector((.12, -.78, .62)).normalized() * HAND * H
        return shoulder, elbow, wrist, tip
    elif actor.pose in {"clasp", "behind"}:
        # Hands folded before the belly (the chaplain) or clasped behind the back (the boss).
        front = actor.pose == "clasp"
        up = Vector((side * .22, -.95, .18 if front else -.30)).normalized()
        elbow = shoulder + up * UPPER_ARM * H
        dk = b["depth"] / .46
        z = (.40 * dk + b["belly"] + .20) if front else -(.42 * dk + .16)
        target = spine.map((side * .13 * H, (4.98 if front else 4.80) * H, z * H))
        wrist = elbow + (target - elbow).normalized() * min(FOREARM * H, (target - elbow).length)
        tip = wrist + Vector((-side * .80, -.45, .30 if front else -.30)).normalized() * HAND * H
        return shoulder, elbow, wrist, tip
    elif name == "Prosecutor" and side == 1:
        up, fore, hand = (.42, .02, .90), (.24, .80, .55), (.20, .86, .46)
    elif name == "Judge" and side == 1:
        up, fore, hand = (.30, -.78, .55), (-.06, .62, .78), (-.05, .70, .72)
    elif name == "Caretaker" and side == 1:
        up, fore, hand = (.10, -1, .12), (-.35, .10, .93), (-.40, .0, .92)
    elif name == "Salamano":
        up, fore, hand = (side * .14, -1, .32), (side * .06, -1, .42), (0, -1, .30)
    elif seated:
        up, fore, hand = (side * .08, -1, .16), (-side * .16, -.28, 1), (-side * .10, -.55, 1)
    if up is None:
        elbow_x = max(sx + .08, clear - .03)
        wrist_x = max(elbow_x + .03, clear + .02)
        el = Vector((side * elbow_x * H, 0, 0))
        up = (el.x - shoulder.x, -UPPER_ARM * H, -.03 * H)
        up = Vector(up).normalized()
        elbow = shoulder + up * UPPER_ARM * H
        bend = .02 if actor.pose == "stiff" else .14
        fore = Vector((side * wrist_x * H - elbow.x, -FOREARM * H, bend * H)).normalized()
        wrist = elbow + fore * FOREARM * H
        curl = .02 if actor.hem else -.04
        tip = wrist + Vector((side * curl, -1, .10)).normalized() * HAND * H
        return shoulder, elbow, wrist, tip
    up, fore, hand = (Vector(v).normalized() for v in (up, fore, hand))
    elbow = shoulder + up * UPPER_ARM * H
    wrist = elbow + fore * FOREARM * H
    return shoulder, elbow, wrist, wrist + hand * HAND * H


def leg_joints(actor, H, b, spine, side):
    x = side * b["leg_x"] * H * (.88 if actor.hem else 1.0)
    hip = spine.map((x, CANON["hip_joint"] * H, 0))
    if actor.seated:
        lean = .04 if actor.name not in {"Perez", "Juror"} else -.02
        thigh = 2.05 * H
        knee = Vector((x * 1.10, SEAT + .02 * H, hip.z + thigh * (1 - lean)))
        ankle_y = CANON["ankle"] * H
        shin = 1.85 * H
        dy = knee.y - ankle_y
        dz = max(0.0, (shin ** 2 - dy ** 2)) ** .5
        ankle = Vector((x * 1.12, ankle_y, knee.z - dz * .35 + .02 * H))
        return hip, knee, ankle
    bend = .14 if actor.name == "Salamano" else .04
    knee = Vector((x * .82, CANON["knee"] * H - (.06 * H if bend > .1 else 0), hip.z + bend * H))
    ankle = Vector((x * .72, CANON["ankle"] * H, hip.z - .03 * H))
    return hip, knee, ankle


def build_leg(mesh, actor, H, b, side, joints, skin):
    hip, knee, ankle = joints
    t, c = b["thigh"] * H, b["calf"] * H
    if actor.hem:
        t *= .84
    if actor.seated:
        root = hip + (hip - knee).normalized() * .30 * H + Vector((0, .05 * H, 0))
    else:
        root = hip + Vector((0, .34 * H, -.02 * H))
    trouser = actor.hem == 0 or actor.garment in {"coat", "robe"}
    sec = [
        (root, t * .90, t * .92),
        (hip, t, t * 1.0, t * 1.08),
        (hip.lerp(knee, .40), t * .86, t * .86, t * .92),
        (hip.lerp(knee, .78), t * .66, t * .66),
        (knee, t * .58, t * .60, t * .56),
        (knee.lerp(ankle, .14), c * .90, c * .82, c * .98),
        (knee.lerp(ankle, .32), c, c * .84, c * 1.14),
        (knee.lerp(ankle, .64), c * .70, c * .64, c * .76),
        (knee.lerp(ankle, .92), c * (.60 if trouser else .46), c * (.62 if trouser else .48)),
        (ankle + Vector((0, .02 * H, 0)), c * (.62 if trouser else .44), c * (.64 if trouser else .46)),
    ]
    slot = actor.trousers if trouser else skin
    tube(mesh, sec, slot, sides=10, reference=(1, 0, 0))
    foot(mesh, ankle, 1.12 * H, b["foot"] * H * (.92 if "sandals" in actor.extras else 1),
         CANON["ankle"] * H * (.70 if "sandals" in actor.extras else 1.05), SLATE,
         toe_out=side * radians(7))


def build_arm(mesh, actor, H, b, side, joints):
    shoulder, elbow, wrist, tip = joints
    a = b["arm"] * H
    sleeve = actor.sleeve
    garment_slot = {
        "shirt": WHITE, "suit": SLATE, "vest": WHITE, "bib": SLATE, "panel": SLATE,
        "overall": SLATE, "apron": SLATE,
        "stripes": ORANGE, "robe": actor.torso, "dress": actor.torso, "coat": actor.torso,
    }[actor.garment]
    bell = actor.garment == "robe"
    hand_dir = (tip - wrist).normalized()
    root = shoulder + Vector((-side * .02 * H, .07 * H, 0))

    # (param 0..1 along the arm, centre, width, depth)
    sec = [
        (0.00, root, a * .70, a * .70),
        (0.01, shoulder + Vector((0, -.03 * H, 0)), a * 1.0, a * .98),
        (0.10, shoulder.lerp(elbow, .20), a * .98, a * .95),
        (0.25, shoulder.lerp(elbow, .50), a * .92, a * .90),
        (0.43, shoulder.lerp(elbow, .86), a * .76, a * .78),
        (0.50, elbow, a * .74, a * .70),
        (0.61, elbow.lerp(wrist, .22), a * .82, a * .74),
        (0.80, elbow.lerp(wrist, .60), a * .62, a * .58),
        (0.96, elbow.lerp(wrist, .92), a * .42, a * .52),
        (1.00, wrist, a * .40, a * .52),
    ]
    raised = wrist.y > shoulder.y
    if bell and raised:
        # Gravity: the wide sleeve has slid back down the raised forearm.
        sec[6] = (0.61, elbow.lerp(wrist, .14), a * 1.02, a * .98)
        sec[7] = (0.70, elbow.lerp(wrist, .36), a * 1.36, a * 1.30)
        sec.insert(8, (0.71, elbow.lerp(wrist, .37), a * .64, a * .58))
        sec.insert(9, (0.82, elbow.lerp(wrist, .62), a * .60, a * .55))
    elif bell:
        sec[7] = (0.80, elbow.lerp(wrist, .60), a * .96, a * .92)
        sec[8] = (0.96, elbow.lerp(wrist, .94), a * 1.24, a * 1.18)
        sec.insert(9, (0.97, elbow.lerp(wrist, .95), a * .50, a * .56))
    wrap = actor.name == "Raymond" and side == 1
    if 0 < sleeve < 1:
        # A rolled cuff: proud ring at the sleeve end, stepping back to the bare arm.
        p = sleeve
        def at(param):
            if param <= .5:
                return shoulder.lerp(elbow, param / .5)
            return elbow.lerp(wrist, (param - .5) / .5)
        base = min(sec, key=lambda s: abs(s[0] - p))
        sec += [(p - .025, at(p - .025), base[2] * 1.14, base[3] * 1.14),
                (p + .004, at(p + .004), base[2] * 1.12, base[3] * 1.12),
                (p + .012, at(p + .012), base[2] * .92, base[3] * .92)]
        sec.sort(key=lambda s: s[0])
    if wrap:
        sec += [(.84, elbow.lerp(wrist, .68), a * .66, a * .64),
                (.90, elbow.lerp(wrist, .80), a * .62, a * .66),
                (.985, elbow.lerp(wrist, .97), a * .50, a * .60)]
        sec.sort(key=lambda s: s[0])

    # The sleeve / forearm tube stops just inside the palm; the hand is its own shell.
    sec.append((1.02, wrist + hand_dir * .06 * H, a * .40, a * .50))
    pointing = actor.name == "Prosecutor" and side == 1
    if pointing:
        style = "point"
    elif actor.pose == "orator" and side == -1:
        style = "fist"
    elif actor.hands and side == 1:
        style = "grip"
    else:
        style = "rest" if actor.seated else "relaxed"
        if actor.pose in {"clasp", "behind"}:
            style = "grip"
        elif actor.hand_style and not actor.seated:
            style = actor.hand_style

    slots = []
    for (p0, *_), (p1, *_) in zip(sec, sec[1:]):
        mid = (p0 + p1) / 2
        if wrap and .84 <= mid <= 1.0:
            slots.append(MAGENTA)
        elif bell and raised:
            slots.append(garment_slot if mid < .705 else WHITE)
        elif mid < sleeve or (bell and mid < 1.0) or (sleeve >= 1 and mid < 1.0):
            slots.append(garment_slot)
        else:
            slots.append(WHITE)
    tube(mesh, [(c, w, d) for _, c, w, d in sec], slots, sides=10, reference=(1, 0, 0))

    # Deltoid: a faceted ellipsoid that rounds the shoulder into the yoke.
    from math import cos as _cos, sin as _sin
    centre = shoulder + Vector((-side * .04 * H, -.035 * H, -.01 * H))
    lats = [radians(v) for v in (-62, -28, 6, 38, 66)]
    delt = [sect(centre.x, centre.y + a * 1.06 * _sin(f), centre.z, a * .99 * _cos(f),
                 a * .97 * _cos(f), sides=10) for f in lats]
    mesh.loft(delt, garment_slot if sleeve > 0 or bell else WHITE)

    fwd = Vector((0, 0, 1))
    fwd = (fwd - hand_dir * fwd.dot(hand_dir)).normalized() if abs(hand_dir.z) < .95 else Vector((0, 1, 0))
    build_hand(mesh, wrist, hand_dir, side, H * b["arm"] / .20, style)
    return wrist + hand_dir * .40 * H, hand_dir, fwd


# Finger layout across the knuckles (offset toward the thumb, length, radius) in head units.
FINGERS = ((.115, .36, .036), (.040, .40, .038), (-.038, .37, .035), (-.108, .29, .031))
HAND_CURL = {  # per-finger (knuckle, middle) curl in degrees, toward the palm
    "relaxed": ((14, 18), (18, 22), (22, 26), (26, 30)),
    "rest": ((10, 14), (12, 16), (14, 18), (18, 22)),
    "grip": ((66, 74), (68, 76), (70, 78), (72, 80)),
    "fist": ((82, 88), (82, 88), (82, 88), (82, 88)),
    "point": ((0, 6), (82, 88), (82, 88), (82, 88)),
    "flat": ((3, 4), (3, 4), (4, 5), (5, 6)),
}


def build_hand(mesh, wrist, along, side, H, style):
    """Faceted plaster hand: a tapered palm block, four jointed fingers and an
    opposable thumb. `H` is the head unit scaled by the build's arm thickness.

    Frame: `d` runs wrist -> knuckles, `n` is the palm normal (the side the
    fingers curl toward) and `t` points across the palm to the thumb.
    """
    from math import cos as _cos, sin as _sin
    d = Vector(along).normalized()
    hint = Vector((0, -1, 0)) if style in {"rest", "point"} else Vector((-side, 0, 0))
    n = hint - d * hint.dot(d)
    if n.length < 1e-4:
        n = Vector((0, 0, 1)) - d * d.z
    n.normalize()
    t = n.cross(d).normalized() * side
    if style in {"rest", "point"}:
        t = d.cross(n).normalized() * side

    # Palm: wrist -> knuckles, wider than deep, slightly cupped toward n.
    thick = 1.25 if style in {"fist", "point", "grip"} else 1.0
    palm = [
        (wrist - d * .02 * H, .13 * H, .065 * H * thick),
        (wrist + d * .12 * H + t * .01 * H, .175 * H, .072 * H * thick),
        (wrist + d * .30 * H + n * .005 * H, .19 * H, .062 * H * thick),
        (wrist + d * .42 * H + n * .012 * H, .175 * H, .050 * H * thick),
    ]
    tube(mesh, palm, WHITE, sides=8, reference=tuple(t), square=2.6)

    def chain(base, length, radius, curls, splay=0.0, taper=.70):
        curled = curls[0] > 60
        if curled:
            # Curled fingers fold compactly against the palm, reading as a solid fist.
            length, radius, taper = length * .66, radius * 1.45, .90
        elif style == "point":
            length, radius = length * .92, radius * 1.18
        a1, a2 = (radians(c) for c in curls)
        a3 = a2 * (.35 if curled else .8)
        lean = d + t * splay
        lean.normalize()
        pts, angle = [base], 0.0
        for frac, ang in ((.45, a1), (.32, a2), (.23, a3)):
            angle += ang
            step = lean * _cos(angle) + n * _sin(angle)
            pts.append(pts[-1] + step * length * frac * H)
        radii = [radius, radius * .94, radius * .86, radius * taper]
        tube(mesh, [(p, r * H * 1.05, r * H * .88) for p, r in zip(pts, radii)], WHITE,
             sides=6, reference=tuple(t))

    knuckle_line = wrist + d * .40 * H + n * .01 * H
    for (off, length, radius), curls in zip(FINGERS, HAND_CURL[style]):
        splay = off * (.35 if style == "relaxed" else .15)
        chain(knuckle_line + t * off * H, length, radius, curls, splay)

    # Thumb: from the heel of the palm on the thumb side.
    base = wrist + d * .10 * H + t * .10 * H + n * .03 * H
    if style in {"fist", "point", "grip"}:
        # Wraps across the front of the curled fingers.
        tdir = (d * .55 + n * .55 - t * .25).normalized()
        bend = -t * .9 + n * .3
    else:
        tdir = (d * .70 + t * .38 + n * .35).normalized()
        bend = n
    bend.normalize()
    p1 = base + tdir * .14 * H
    p2 = p1 + (tdir * .8 + bend * .35).normalized() * .12 * H
    p3 = p2 + (tdir * .6 + bend * .6).normalized() * .09 * H
    tube(mesh, [(base, .055 * H, .048 * H), (p1, .046 * H, .040 * H), (p2, .040 * H, .035 * H),
                (p3, .028 * H, .025 * H)], WHITE, sides=6, reference=tuple(n))


# --------------------------------------------------------------------------- details

def surface_z(rings, y, x=0.0):
    """Front surface depth of the upright torso at (x, y)."""
    ring = [Vector(p) for p in rings_at_height(rings, [y] * SIDES)]
    order = [0, 1, 2, 3, 4] if x >= 0 else [0, 15, 14, 13, 12]
    column = [ring[i] for i in order]
    ax = abs(x)
    for a, b in zip(column, column[1:]):
        if abs(a.x) <= ax <= abs(b.x) and abs(abs(b.x) - abs(a.x)) > 1e-9:
            return a.lerp(b, (ax - abs(a.x)) / (abs(b.x) - abs(a.x))).z
    return column[-1].z if ax > abs(column[-1].x) else column[0].z


def densify(outline, step):
    out = []
    for a, b in zip(outline, outline[1:] + outline[:1]):
        a, b = Vector(a), Vector(b)
        n = max(1, int((b - a).length / step + .999))
        out.extend(tuple(a.lerp(b, k / n)) for k in range(n))
    return out


def surface_relief(mesh, spine, rings, H, outline, slot, lift, thickness, step=.10):
    """A relief whose front follows the torso surface (outline in head units)."""
    pts = densify([(x * H, y * H) for x, y in outline], step * H)
    front = [(x, y, surface_z(rings, y, x) + lift * H) for x, y in pts]
    back = [(x, y, z - thickness * H) for x, y, z in front]
    mesh.solid(spine.map_ring(front), spine.map_ring(back), slot)


def jabot(mesh, spine, rings, H, b):
    top_y, low_y = 6.66 * H, 6.06 * H
    top, bottom = [], []
    for i in range(7):
        t = i / 6 - .5
        ridge = .035 * H if i % 2 else 0
        x0, x1 = t * .26 * H, t * .50 * H
        top.append((x0, top_y, surface_z(rings, top_y, x0) + .03 * H + ridge * .4))
        yb = low_y + .06 * H * abs(t)
        bottom.append((x1, yb, surface_z(rings, yb, x1) + .07 * H + ridge))
    pts = [top, bottom, [(x, y, z - .10 * H) for x, y, z in top],
           [(x, y, z - .10 * H) for x, y, z in bottom]]
    a, bb, c, d = (mesh.ring(spine.map_ring(p)) for p in pts)
    for i in range(6):
        j = i + 1
        for face in ((a[i], a[j], bb[j], bb[i]), (c[i], c[j], d[j], d[i]),
                     (a[i], a[j], c[j], c[i]), (bb[i], bb[j], d[j], d[i])):
            mesh.face(face, WHITE)
    mesh.face((a[0], bb[0], d[0], c[0]), WHITE)
    mesh.face((a[-1], bb[-1], d[-1], c[-1]), WHITE)


def necktie(mesh, spine, rings, H, slot=COBALT, wide=1.0):
    surface_relief(mesh, spine, rings, H, [
        (-.055 * wide, 6.66), (.055 * wide, 6.66), (.035 * wide, 6.50), (.085 * wide, 5.40), (0, 5.26),
        (-.085 * wide, 5.40), (-.035 * wide, 6.50)], slot, .030 + (.03 if wide > 1 else 0), .08)


def shirt_collar(mesh, spine, rings, H):
    for side in (-1, 1):
        outline = [(side * .04, 6.74), (side * .21, 6.66), (side * .25, 6.50), (side * .06, 6.48)]
        if side < 0:
            outline.reverse()
        surface_relief(mesh, spine, rings, H, outline, WHITE, .028, .08)


def lapels(mesh, spine, rings, H, slot):
    for side in (-1, 1):
        outline = [(side * .08, 6.66), (side * .34, 6.42), (side * .26, 6.26), (side * .05, 5.78)]
        if side < 0:
            outline.reverse()
        surface_relief(mesh, spine, rings, H, outline, slot, .022, .07)


def gold_cross(mesh, spine, rings, H, scale=1.0):
    y0 = 5.90
    design = [(-.03, .20), (.03, .20), (.03, .08), (.12, .08), (.12, .02), (.03, .02),
              (.03, -.20), (-.03, -.20), (-.03, .02), (-.12, .02), (-.12, .08), (-.03, .08)]
    surface_relief(mesh, spine, rings, H, [(x * scale, y0 + y * scale) for x, y in design], GOLD,
                   .05, .08, step=1)


def surface_back(rings, y, x=0.0):
    """Rear surface depth of the upright torso at (x, y)."""
    ring = [Vector(p) for p in rings_at_height(rings, [y] * SIDES)]
    order = [8, 7, 6, 5, 4] if x >= 0 else [8, 9, 10, 11, 12]
    column = [ring[i] for i in order]
    ax = abs(x)
    for a, b in zip(column, column[1:]):
        if abs(a.x) <= ax <= abs(b.x) and abs(abs(b.x) - abs(a.x)) > 1e-9:
            return a.lerp(b, (ax - abs(a.x)) / (abs(b.x) - abs(a.x))).z
    return column[-1].z if ax > abs(column[-1].x) else column[0].z


def shoulder_towel(mesh, spine, rings, H, b):
    """Céleste's sun-gold towel slung over his left shoulder, front and back."""
    x = -(b["shoulder"] * .58)
    path = []
    for y, side in ((5.05, "f"), (5.55, "f"), (5.95, "f"), (6.30, "f"), (6.56, "top"), (6.30, "b"),
                    (5.90, "b"), (5.40, "b"), (5.00, "b")):
        if side == "top":
            yy = rings_at_height(rings, [y * H] * SIDES)
            path.append(Vector((x * H, (6.47 - .13 * (abs(x) / (b["shoulder"] * .79)) ** 1.6 + .09) * H, -.03 * H)))
            continue
        z = surface_z(rings, y * H, x * H) + .05 * H if side == "f" else surface_back(rings, y * H, x * H) - .05 * H
        path.append(Vector((x * H * (1.02 if side == "f" else 1.0), y * H, z)))
    tube(mesh, [(Vector(spine.map(p)), .19 * H, .032 * H) for p in path], GOLD, sides=6, reference=(1, 0, 0))


def waist_sash(mesh, torso, keys, H):
    """Musa's turquoise cloth sash knotted at the waist, one end hanging at the left hip."""
    k = keys.index("waist")
    lower = sample_rings(torso, [k - .30] * SIDES)
    upper = sample_rings(torso, [k + .35] * SIDES)
    mesh.band(lower, upper, CYAN, .022)
    start = Vector(lower[13]) + Vector((-.05 * H, .02 * H, .04 * H))
    pts = [start + Vector((-.20 * H * (t ** 1.3), -1.05 * H * t, .04 * H * t)) for t in (0, .2, .4, .6, .8, 1)]
    tube(mesh, [(p, (.07 + .03 * i / 5) * H, .02 * H) for i, p in enumerate(pts)], CYAN, sides=6,
         reference=(.7, 0, .7))


def apron_skirt(mesh, spine, H, b):
    """The hanging half of a bib apron: a curved slab from hips to knees."""
    dk = b["depth"] / .46
    rings = []
    n = 7
    for y, w, d in ((4.62, b["hips"] * .92, .48 + b["belly"] * .7), (4.30, b["hips"] * 1.0, .55),
                    (3.40, b["hips"] * 1.02, .52), (2.45, b["hips"] * 1.0, .48)):
        outer, inner = [], []
        for k in range(n):
            a = radians(-72 + 144 * k / (n - 1))
            outer.append((w * H * sin(a), y * H, (d * dk * cos(a) + .02) * H))
            inner.append((w * H * .96 * sin(a), y * H, (d * dk * cos(a) - .02) * H))
        rings.append(spine.map_ring(outer + inner[::-1]))
    mesh.loft(rings, WHITE)


def prosecutor_sash(mesh, torso, keys, robe, H):
    """A broad scarlet sash from the right shoulder to the left hip, gathered in a
    knot whose two tails fall down the robe: the one colour on a plaster figure."""
    lo, hi = keys.index("iliac"), keys.index("yoke")
    stack = torso[lo:hi + 1]
    span = len(stack) - 1
    centre = [span * (.46 + .46 * sin(2 * pi * i / SIDES)) for i in range(SIDES)]
    lower = sample_rings(stack, [c - .48 for c in centre])
    upper = sample_rings(stack, [c + .48 for c in centre])
    mesh.band(lower, upper, SCARLET, .016)

    def on_robe(y, index, lift):
        ring = rings_at_height(robe, [y] * SIDES)
        c = sum((Vector(p) for p in ring), Vector()) / SIDES
        p = Vector(ring[index])
        n = Vector((p.x - c.x, 0, p.z - c.z)).normalized()
        return p + n * lift, n

    knot_y = sum(p[1] for p in lower) / SIDES * .5 + lower[14][1] * .5
    knot, n = on_robe(knot_y, 14, .05 * H)
    side = Vector((n.z, 0, -n.x))
    tube(mesh, [(knot - n * .05 * H, .13 * H, .10 * H), (knot + n * .02 * H, .16 * H, .13 * H),
                (knot + n * .07 * H, .10 * H, .08 * H)], SCARLET, sides=10, reference=(0, 1, 0))
    for index, length, swing in ((14, 1.45, .00), (15, 1.10, .04)):
        sections = []
        for k in range(6):
            y = knot_y - (.06 + length * k / 5) * H
            p, nn = on_robe(y, index, .035 * H)
            p += Vector((0, 0, swing * H * k / 5))
            sections.append((p, (.085 + .03 * k / 5) * H, .02 * H))
        tube(mesh, sections, SCARLET, sides=6, reference=tuple(side))


def sash(mesh, rings, keys):
    lo, hi = keys.index("waist"), keys.index("yoke")
    stack = rings[lo:hi + 1]
    span = len(stack) - 1
    centre = [span * (.40 + .42 * sin(2 * pi * i / SIDES)) for i in range(SIDES)]
    lower = sample_rings(stack, [c - .34 for c in centre])
    upper = sample_rings(stack, [c + .34 for c in centre])
    mesh.band(lower, upper, SCARLET, .010)


# --------------------------------------------------------------------------- props

def held_prop(arm, actor, H, palm, hand_dir, fwd):
    if actor.hands == "leash":
        # The canary leash wound twice around his fist: his one colour.
        side_axis = hand_dir.cross(fwd).normalized()
        for turn, (r, shift) in enumerate(((.13, -.04), (.12, .07))):
            centre = palm + hand_dir * shift * H
            loop = []
            for k in range(9):
                ang = 2 * pi * k / 8 + turn * .4
                loop.append(centre + (fwd * cos(ang) * 1.0 + side_axis * sin(ang) * .8) * r * H
                            + hand_dir * .012 * H * k)
            tube(arm, [(p, .022 * H, .022 * H) for p in loop], CANARY, sides=6, reference=tuple(hand_dir))
        tail = palm + fwd * .13 * H
        tube(arm, [(tail, .022 * H, .022 * H), (tail + Vector((0, -.22 * H, .08 * H)), .022 * H, .022 * H),
                   (tail + Vector((0, -.40 * H, .20 * H)), .022 * H, .022 * H)], CANARY, sides=6,
             reference=(1, 0, 0))
    if actor.hands == "mug":
        x, y, z = palm + Vector((-.07 * H, .02 * H, .10 * H))
        r = .17 * H
        rings = [
            oval(x, y - .24 * H, z, r * .82, r * .80, sides=12),
            oval(x, y - .20 * H, z, r, r * .98, sides=12),
            oval(x, y + .22 * H, z, r * 1.04, r, sides=12),
            oval(x, y + .22 * H, z, r * .86, r * .84, sides=12),
            oval(x, y + .12 * H, z, r * .84, r * .82, sides=12),
        ]
        arm.loft(rings, CANARY)
        tube(arm, [((x + r * .9, y + .12 * H, z), .04 * H, .04 * H),
                   ((x + r * 1.6, y + .10 * H, z), .04 * H, .04 * H),
                   ((x + r * 1.7, y - .06 * H, z), .04 * H, .04 * H),
                   ((x + r * .9, y - .12 * H, z), .04 * H, .04 * H)],
             CANARY, sides=8, reference=(0, 0, 1))
    elif actor.hands == "kerchief":
        x, y, z = palm + fwd * .05 * H
        relief(arm, [
            (x - .06 * H, y + .04 * H, z + .07 * H), (x + .14 * H, y - .10 * H, z + .07 * H),
            (x + .18 * H, y - .44 * H, z + .09 * H), (x + .02 * H, y - .56 * H, z + .05 * H),
            (x - .16 * H, y - .30 * H, z + .07 * H),
        ], COBALT, .07 * H)
    elif actor.hands == "gavel":
        t = (hand_dir + Vector((0, .4, 0))).normalized()
        grip = palm
        top = grip + t * .72 * H
        tube(arm, [(grip - t * .30 * H, .05 * H, .05 * H), (grip, .055 * H, .055 * H),
                   (top, .06 * H, .06 * H)], WOOD, sides=8)
        across = fwd.cross(t).normalized()
        tube(arm, [(top + across * length * H, r * H, r * H) for length, r in
                   ((-.34, .10), (-.30, .15), (.30, .15), (.34, .10))],
             WOOD, sides=10, reference=(0, 1, 0))
    elif actor.hands == "knife":
        grip = palm
        down = Vector((0, -1, .05)).normalized()
        arm.loft([oval(grip.x, grip.y + .12 * H, grip.z, .05 * H, .07 * H, sides=8),
                  oval(grip.x, grip.y - .18 * H, grip.z + .02 * H, .055 * H, .075 * H, sides=8),
                  oval(grip.x, grip.y - .23 * H, grip.z + .02 * H, .04 * H, .06 * H, sides=8)], SLATE)
        b0 = grip + down * .22 * H + Vector((0, 0, .02 * H))
        blade = [(b0.x + .012 * H, b0.y, b0.z + .07 * H), (b0.x + .012 * H, b0.y, b0.z - .05 * H),
                 (b0.x + .012 * H, b0.y - .66 * H, b0.z + .04 * H)]
        arm.solid(blade, [(x - .024 * H, y, z) for x, y, z in blade], BLADE)


# --------------------------------------------------------------------------- human

def build_human(actor, record=None):
    H, b, spine = figure(actor)
    body = Mesh("Body")
    upright = torso_rings(actor, H, b)
    if actor.garment == "stripes":
        upright = marie_neckline(upright)
    keys = [k for k, _ in upright]
    local = [r for _, r in upright]
    slots = torso_slots(actor, keys)

    skirted = actor.hem > 0
    legs = [leg_joints(actor, H, b, spine, s) for s in (-1, 1)]
    posed = [spine.map_ring(r) for r in local]
    if skirted:
        start = keys.index("hip")
        posed_torso, torso_band_slots = posed[start:], slots[start:]
        if actor.seated:
            skirt = skirt_rings_seated(actor, H, b, posed_torso[0], legs)
        else:
            skirt = [spine.map_ring(r) for r in skirt_rings_standing(actor, H, b)]
        fill = actor.torso if actor.garment not in {"stripes", "panel"} else None
        skirt_slots = [fill] * len(skirt)
        if actor.garment == "panel":
            skirt_slots = [mixed(SLATE, WHITE, PANEL)] * len(skirt)
        rings = skirt + posed_torso
        bands = skirt_slots + torso_band_slots
        if actor.garment == "stripes":
            # Re-split the dress below the bust into even horizontal stripes.
            cut = len(skirt) + keys[start:].index("rib")
            dense, stripe = [], []
            for k in range(cut):
                n = 2
                for s in range(n):
                    dense.append(ring_mix(rings[k], rings[k + 1], s / n))
            stripe = [CRIMSON if i % 2 == 0 else ORANGE for i in range(len(dense))]
            rings = dense + rings[cut:]
            bands = stripe + bands[cut:]
        body.loft(rings, bands)
        torso_stack = posed_torso
    else:
        body.loft(posed, slots)
        torso_stack = posed

    skin = WHITE
    for side, joints in zip((-1, 1), legs):
        build_leg(body, actor, H, b, side, joints, skin)

    if actor.name in {"Prosecutor", "Judge"}:
        jabot(body, spine, local, H, b)
    if actor.pose == "orator":
        prosecutor_sash(body, torso_stack, keys[keys.index("hip"):], rings, H)
    elif actor.name == "Prosecutor":
        sash(body, torso_stack, keys[keys.index("hip"):] if skirted else keys)
    elif actor.name == "Boss":
        # The patron's broad terracotta tie between plaster lapels.
        necktie(body, spine, local, H, TERRACOTTA, wide=1.35)
        shirt_collar(body, spine, local, H)
        lapels(body, spine, local, H, WHITE)
    elif actor.name == "Raymond":
        necktie(body, spine, local, H)
        shirt_collar(body, spine, local, H)
    elif actor.name == "Chaplain":
        gold_cross(body, spine, local, H, scale=1.7)
    elif actor.garment == "suit" or actor.name == "Boss":
        lapels(body, spine, local, H, SLATE)
    if "bowtie" in actor.extras:
        # "un nœud d'étoffe noire trop petit pour sa chemise à grand col blanc"
        shirt_collar(body, spine, local, H)
        surface_relief(body, spine, local, H, [(-.09, 6.66), (0, 6.62), (.09, 6.66), (.09, 6.56),
                                               (0, 6.60), (-.09, 6.56)], SLATE, .06, .06, step=1)
    if actor.garment == "apron":
        apron_skirt(body, spine, H, b)
    if actor.name == "Celeste":
        shoulder_towel(body, spine, local, H, b)
    if actor.name == "Musa":
        waist_sash(body, torso_stack, keys, H)
    if "felt_hat" in actor.extras and actor.seated:
        # His wide-brimmed soft felt hat, resting on his lap.
        hip = sum((l[0] for l in legs), Vector()) / 2
        knee = sum((l[1] for l in legs), Vector()) / 2
        c = hip.lerp(knee, .62) + Vector((-.12 * H, b["thigh"] * H * .95, 0))
        body.loft([sect(c.x, c.y, c.z, .34 * H, .32 * H, sides=12),
                   sect(c.x, c.y + .03 * H, c.z, .36 * H, .34 * H, sides=12),
                   sect(c.x, c.y + .05 * H, c.z, .20 * H, .19 * H, sides=12),
                   sect(c.x, c.y + .20 * H, c.z, .18 * H, .17 * H, sides=12),
                   sect(c.x, c.y + .25 * H, c.z, .10 * H, .10 * H, sides=12)], SLATE)

    head, head_local_rings = build_head(actor, H, b)
    neck = spine.map((0, 6.66 * H, -.06 * H))
    head_rot = spine.rot[3] @ Matrix.Rotation(radians(actor.head_pitch), 3, "X")
    head.transform(lambda p: neck + head_rot @ p)

    left = arm_joints(actor, H, b, spine, -1)
    right = arm_joints(actor, H, b, spine, 1)
    build_arm(body, actor, H, b, -1, left)
    arm = Mesh("RightArmGroup")
    palm, hand_dir, fwd = build_arm(arm, actor, H, b, 1, right)
    held_prop(arm, actor, H, palm, hand_dir, fwd)

    if actor.plaster:
        for m in (body, head, arm):
            m.slots = [WHITE if slot == SLATE else slot for slot in m.slots]
    body_obj = body.object()
    head_obj = head.object(neck)
    arm_obj = arm.object(right[0])
    skull_top = max((Vector(p) for p in head_local_rings[-1]), key=lambda p: p.y)
    crown = head_rot @ Vector((0, skull_top.y, skull_top.z))
    anchor("HeadAnchor", crown, head_obj)
    anchor("RightWristAnchor", right[2] - right[0], arm_obj)
    anchor("LeftWristAnchor", left[2])
    if actor.hands == "leash":
        grip = anchor("RightGripAnchor", palm - right[0], arm_obj)
        del grip
    if actor.seated:
        anchor("PelvisAnchor", (0, SEAT, .043), body_obj)
    if record is not None:
        record.update(head_unit=H, crown=(neck + crown).y, grip=tuple(palm))
    return body_obj


def salamano_grip():
    actor = next(a for a in CHARACTER_REGISTRY if a.name == "Salamano")
    H, b, spine = figure(actor)
    shoulder, elbow, wrist, tip = arm_joints(actor, H, b, spine, 1)
    return tuple(wrist + (tip - wrist).normalized() * .40 * H)


# --------------------------------------------------------------------------- dog

def dog_rings(profile, sides=12):
    """Longitudinal body cross sections, starting at the spine."""
    return [
        [(rx * sin(t), y + ry * cos(t), z) for t in
         (2 * pi * i / sides for i in range(sides))]
        for z, y, rx, ry in profile
    ]


def dog_leg(mesh, x, z, foreground):
    reach = .034 if foreground else -.047
    rings = [
        oval(x * .93, .274, z, .050, .061, sides=10),
        oval(x, .214, z + reach * .28, .049, .055, sides=10),
        oval(x * 1.08, .150, z + reach * .82, .035, .038, sides=10),
        oval(x * 1.12, .070, z + reach * .41, .023, .027, sides=10),
        oval(x * 1.12, .033, z + .016, .029, .046, sides=10),
        oval(x * 1.12, 0, z + .020, .027, .044, sides=10),
    ]
    mesh.loft(rings, WHITE)


def build_salamano_dog():
    body = Mesh("Body")
    body_profile = [
        (-.329, .231, .061, .078), (-.266, .240, .091, .104),
        (-.172, .244, .094, .121), (-.066, .234, .087, .120),
        (.043, .246, .106, .116), (.147, .249, .100, .107),
        (.196, .267, .071, .089), (.249, .286, .058, .064),
        (.271, .278, .054, .057),
    ]
    patterns = [(), (11, 0, 1), (11, 0), (2,), (1, 2), (1,), (), ()]
    bands = [[SLATE if i in patch else WHITE for i in range(12)] for patch in patterns]
    bands[-2:] = [CANARY, WHITE]
    body.loft(dog_rings(body_profile), bands)
    for side in (-1, 1):
        dog_leg(body, side * .071, -.238, False)
    dog_leg(body, -.070, .126, True)
    tube(body, [
        ((0, .248, -.302), .029, .030), ((-.017, .194, -.360), .024, .025),
        ((-.030, .137, -.401), .016, .017), ((-.031, .135, -.458), .011, .011),
        ((-.013, .148, -.491), .006, .006),
    ], SLATE, sides=10)

    right = Mesh("RightArmGroup")
    dog_leg(right, .070, .126, True)
    head = Mesh("HeadGroup")
    head.loft(dog_rings([
        (.229, .286, .058, .064), (.271, .283, .091, .074),
        (.325, .267, .089, .076), (.371, .239, .063, .056),
        (.421, .222, .057, .034), (.456, .220, .046, .028),
        (.470, .225, .036, .021),
    ]), [WHITE, WHITE, WHITE, WHITE, WHITE, SLATE])
    for side in (-1, 1):
        x = side * .069
        tube(head, [
            ((x, .309, .291), .032, .045), ((x + side * .026, .278, .303), .037, .048),
            ((x + side * .033, .223, .332), .029, .040),
            ((x + side * .033, .174, .345), .023, .027),
            ((x + side * .029, .157, .353), .016, .018),
        ], SLATE, sides=10)

    # The collar-to-hand sweep stays in front of both actors, then rises to the grip.
    collar = Vector((.045, .329, .223))
    end = Vector(SALAMANO_GRIP) - Vector(DOG_OFFSET)
    leash = Mesh("Leash")
    mid = collar.lerp(end, .5)
    sag = Vector((0, -.16, .10))
    points = [collar.lerp(end, t) + sag * (4 * t * (1 - t)) for t in (0, .14, .3, .46, .62, .78, .9, 1)]
    tube(leash, [(p, .007, .007) for p in points], CANARY, sides=8, reference=(0, 0, 1))
    del mid

    for m in (body, right, head):
        m.slots = [WHITE if slot == SLATE else slot for slot in m.slots]
    body_obj = body.object()
    leash_obj = leash.object()
    anchor("LeashEnd", end, leash_obj)
    head_pivot = Vector((0, .274, .230))
    head_obj = head.object(head_pivot)
    anchor("HeadAnchor", Vector((0, .357, .278)) - head_pivot, head_obj)
    shoulder = Vector((.070, .250, .126))
    right_obj = right.object(shoulder)
    anchor("RightWristAnchor", Vector((.078, .071, .137)) - shoulder, right_obj)
    anchor("LeftWristAnchor", (-.078, .071, .137))
    return body_obj


# --------------------------------------------------------------------------- roster

def woman(name, stature, seated=False, **kw):
    kw.setdefault("build", "female")
    return Actor(name, stature, seated, **kw)


SEATED_POSTURE = (-6, 4, 4, 6)

CHARACTER_REGISTRY = (
    # Le patron: authoritative, chest out, hands clasped behind his back; terracotta tie.
    Actor("Boss", 1.78, garment="suit", torso=SLATE, hair="swept", pose="behind",
          posture=(0, -5, 3, 2), head_pitch=-6, shape=(("belly", .06),)),
    # Le concierge: 64, Parisian, white moustache; leans in with the café au lait (canary cup).
    Actor("Caretaker", 1.70, True, garment="bib", torso=SLATE, hands="mug",
          posture=(-8, 8, 8, 10), extras=("moustache",)),
    # Céleste: "son gros ventre, son tablier et ses moustaches blanches"; sun-gold towel.
    Actor("Celeste", 1.74, build="stocky", garment="apron", sleeve=.62,
          posture=(0, -7, 2, 4), shape=(("belly", .20), ("waist", .82)), extras=("moustache",)),
    # L'aumônier: gentle, head bowed, hands folded; the large gold cross.
    Actor("Chaplain", 1.80, garment="robe", torso=SLATE, hem=.40, pose="clasp",
          posture=(0, 2, 5, 10), head_pitch=12),
    # Le président: upright on the bench, gavel raised.
    Actor("Judge", 1.76, True, garment="robe", torso=SLATE, hem=.40, hands="gavel",
          posture=(-4, 2, 4, 2), head_pitch=-4),
    # The jury: interchangeable, stiff, colourless puppets.
    Actor("Juror", 1.74, True, garment="suit", torso=SLATE, posture=(-2, 0, 0, 0)),
    # Marie: young, slender, narrow-shouldered, lightly upright; the striped summer dress.
    woman("Marie", 1.68, garment="stripes", torso=ORANGE, hem=2.40, sleeve=0, hair="bob",
          shape=(("shoulder", .74), ("chest", .60)), extras=("sandals",), posture=(0, -4, 2, -2),
          head_pitch=-6),
    woman("Marie", 1.68, True, garment="stripes", torso=ORANGE, hem=2.40, sleeve=0, hair="bob",
          shape=(("shoulder", .74), ("chest", .60)), extras=("sandals",), posture=SEATED_POSTURE),
    # L'Arabe: lean, wary, head lowered; turquoise sash and the glint of the blade.
    Actor("Musa", 1.80, garment="overall", sleeve=.62, hands="knife",
          shape=(("shoulder", .96), ("chest", .70), ("waist", .54)), posture=(2, 4, 6, 6),
          head_pitch=8),
    # L'infirmière: modest, still; the red bandage under her eyes.
    woman("Nurse", 1.70, garment="dress", hem=1.70, sleeve=.85, hat="scarf", posture=(0, 0, 2, 6),
          head_pitch=4),
    woman("Nurse", 1.70, True, garment="dress", hem=1.70, sleeve=.85, hat="scarf",
          posture=SEATED_POSTURE),
    # Thomas Pérez: small, frail, slumped with grief; the cobalt handkerchief.
    Actor("Perez", 1.62, True, build="frail", garment="suit", torso=SLATE, hands="kerchief",
          posture=(-4, 14, 12, 14), head_pitch=8, extras=("bowtie", "ears", "felt_hat")),
    # Le procureur: tall, thin orator; one arm accuses, the other fist on the hip; scarlet sash.
    Actor("Prosecutor", 1.90, garment="robe", hem=.26, posture=(-2, -9, 15, 2), head_pitch=-18,
          shape=(("shoulder", .94), ("chest", .66), ("waist", .50), ("hips", .58), ("arm", .18),
                 ("neck", .19)),
          pose="orator"),
    # Raymond: short, broad-shouldered boxer, chest out and fists clenched; cobalt tie, magenta wrap.
    Actor("Raymond", 1.68, garment="shirt", sleeve=.45, hair="swept", face="boxer", hand_style="fist",
          posture=(0, -5, 6, 4), head_pitch=-5,
          shape=(("shoulder", 1.10), ("chest", .82), ("waist", .62), ("arm", .22), ("neck", .23))),
    # La petite femme automate: small, rigid, arms straight; the canary cloche.
    woman("RobotWoman", 1.52, garment="panel", torso=SLATE, hem=1.95, hat="cloche",
          posture=(0, 0, 0, 0), face="apple", pose="stiff", hand_style="flat"),
    woman("RobotWoman", 1.52, True, garment="panel", torso=SLATE, hem=1.95, hat="cloche",
          posture=(0, 0, 0, 0), face="apple"),
    # Salamano: stooped like his spaniel, neck stretched forward; the canary leash round his fist.
    Actor("Salamano", 1.68, build="frail", garment="coat", torso=SLATE, hem=1.75, hands="leash",
          posture=(2, 6, 10, 18), head_pitch=-4),
    Actor("SalamanoDog", .365),
)

SALAMANO_GRIP = salamano_grip()


def fbx_name(actor):
    return f"Char_{actor.name}{'_Seated' if actor.seated else ''}.fbx"


def build(actor, record=None):
    return build_salamano_dog() if actor.name == "SalamanoDog" else build_human(actor, record)
