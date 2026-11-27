"""Character silhouettes, poses, and signature color placement."""

from dataclasses import dataclass
from math import cos, pi, radians, sin

from mathutils import Vector

from char_sculpt import (
    BLADE, CANARY, COBALT, CRIMSON, GOLD, MAGENTA, ORANGE, RED, SCARLET, SLATE, WHITE, WOOD,
    Mesh, SECTORS, anchor, bifurcate, leg_rings, oval, relief, tube, u2b,
)


SEAT = .46
DOG_OFFSET = (-.46, 0, .14)  # SculptedActorBuilder.cs
SALAMANO_GRIP = (.268, .739, .282)


@dataclass(frozen=True)
class Actor:
    name: str
    height: float
    seated: bool = False
    shoulder: float = .205
    waist: float = .147
    hips: float = .176
    depth: float = .111
    female: bool = False
    torso: str = WHITE
    trousers: str = SLATE
    hair: str = ""
    hat: str = ""
    hands: str = ""


def tilt_point(point, angle):
    x, y, z = point
    c, s = cos(angle), sin(angle)
    return (x, y * c - z * s, z * c + y * s)


def head_mesh(actor, tilt):
    """Flat frontal planes, a narrow chin, and a rear cranial silhouette."""
    mesh = Mesh("HeadGroup")
    female_scale = .95 if actor.female else 1
    profile = [
        (-.027, .057, .050, -.018), (.038, .052, .052, -.014),
        (.063, .056, .064, .007), (.084, .073, .076, .004),
        (.127, .084, .091, .002), (.158, .087, .092, -.003),
        (.193, .083, .088, -.007), (.220, .065, .069, -.010),
        (.231, .039, .044, -.009),
    ]
    rings = [
        oval(0, y, z, w * female_scale, d, back=.88)
        for y, w, d, z in profile
    ]
    # The face is a broad plane, with a shallow center ridge through the brow and chin.
    for ring in rings[2:7]:
        for i in (1, 15):
            x, y, z = ring[i]
            ring[i] = (x, y, z + .003)
    bands = [WHITE] * (len(rings) - 1)
    if actor.hat == "nurse":
        bands[4] = [RED if i in {13, 14, 15, 0, 1, 2} else WHITE for i in range(SECTORS)]
        # A level band wraps the front and temples on the same surface as the face.
        for k in (4, 5):
            for i, (x, y, z) in enumerate(rings[k]):
                if i in {13, 14, 15, 0, 1, 2, 3}:
                    rings[k][i] = (x, y, z + .005)
    mesh.loft(rings, bands)

    if actor.hair == "bob":
        # Joined perimeter cuts travel from a diagonal fringe to a single blunt nape.
        fringe = [.171, .181, .190, .146, .079, .075, .073, .073, .075,
                  .075, .077, .079, .086, .126, .157, .163]
        baseline, rim = [], []
        for i, y in enumerate(fringe):
            angle = i * pi / 8
            x, z = sin(angle), cos(angle)
            depth = .091 if z > 0 else .083
            baseline.append((.078 * x, y + .010, -.007 + (depth - .016) * z))
            rim.append((.102 * x, y, -.008 + (depth + .005) * z))
        mesh.loft([
            baseline, rim, oval(0, .188, -.011, .104, .099, back=.90),
            oval(-.010, .226, -.009, .088, .083, back=.93),
            oval(-.012, .251, -.009, .050, .053),
        ], SLATE)
    elif actor.hair == "swept":
        hairline = [.205, .205, .191, .172, .149, .143, .137, .134,
                    .132, .134, .141, .149, .160, .177, .191, .201]
        rim = [(x, y, z) for (x, _, z), y in zip(
            oval(0, .17, -.010, .090, .091, back=.91), hairline)]
        mesh.loft([
            [(x * .85, y, z * .87) for x, y, z in rim], rim,
            oval(-.011, .219, -.018, .094, .087, back=.94),
            oval(-.020, .251, -.034, .065, .053),
        ], SLATE)
    if actor.hat == "nurse":
        mesh.loft([
            oval(0, .190, -.014, .088, .090, sides=12),
            oval(0, .231, -.015, .100, .090, sides=12),
            oval(0, .268, -.022, .101, .077, sides=12),
            oval(0, .280, -.026, .077, .063, sides=12),
        ], WHITE)
        mesh.loft([
            oval(0, .097, -.076, .047, .036, sides=10),
            oval(0, .128, -.086, .056, .042, sides=10),
            oval(0, .160, -.074, .048, .034, sides=10),
        ], WHITE)
    elif actor.hat == "cloche":
        mesh.loft([
            oval(0, .186, -.008, .103, .108),
            oval(0, .192, -.008, .119, .120),
            oval(0, .204, -.011, .116, .119),
            oval(0, .214, -.011, .093, .096),
            oval(0, .255, -.015, .085, .090),
            oval(0, .285, -.015, .061, .064),
            oval(0, .300, -.015, .028, .033),
        ], CANARY)
    mesh.vertices = [tilt_point(p, tilt) for p in mesh.vertices]
    return mesh


def torso_sections(actor, neck_y, neck_z):
    """Waist, rib, shoulders and neck form a single continuous outer shell."""
    w, d, s = actor.waist, actor.depth, actor.shoulder
    if actor.name == "Salamano":
        return [
            oval(0, .98, .003, .174, .125, back=1.14),
            oval(0, 1.13, .084, .181, .140, back=1.17),
            oval(0, 1.25, .159, .200, .139, back=1.15),
            oval(0, neck_y - .061, neck_z - .025, .183, .115, back=1.19),
            oval(0, neck_y - .006, neck_z, .067, .060),
        ]
    shift = neck_z * .55
    if actor.name == "Perez":
        shift = .060
    yoke = [
        (x, y - .022 * abs(x) / s, z)
        for x, y, z in oval(0, neck_y - .024, neck_z - .015, s, d * .74, back=.97)
    ]
    return [
        oval(0, neck_y - .501, shift * -.16, actor.hips * .95, d * .97),
        oval(0, neck_y - .365, shift * .35, w, d * .87),
        oval(0, neck_y - .246, shift * .85, w * 1.02, d * .93),
        oval(0, neck_y - .140, neck_z - .020, s * .84, d * 1.04, back=.84),
        yoke,
        oval(0, neck_y + .006, neck_z - .005, .058, .055),
    ]


def ring_mix(a, b, amounts):
    return [tuple(Vector(p).lerp(Vector(q), t)) for p, q, t in zip(a, b, amounts)]


def marie_bodice(sections):
    hip, waist, rib, bust, shoulder, neck = sections
    # Neckline uses shared points. On the side the orange runs across the shoulder
    # cap and joins the back strap. At center front the boundary drops into a V.
    neckline = ring_mix(bust, shoulder, [
        .03, .40, .93, .86, .23, .63, .91, .69,
        .51, .69, .91, .63, .23, .86, .93, .40,
    ])
    shoulder_color = [ORANGE if i in {2, 3, 4, 5, 10, 11, 12, 13} else WHITE
                      for i in range(SECTORS)]
    inset = ring_mix(shoulder, neck, [.49] * SECTORS)
    return (
        [hip, ring_mix(hip, waist, [.5] * SECTORS), waist, rib, bust, neckline,
         shoulder, inset, neck],
        [CRIMSON, ORANGE, CRIMSON, ORANGE, ORANGE, shoulder_color, shoulder_color, WHITE],
    )


def robe_bodice(sections):
    hip, waist, rib, bust, shoulder, neck = sections
    position = [sin(i * pi / 8) for i in range(SECTORS)]
    sash_center = [.52 + .43 * x for x in position]
    # The scarlet band is part of the robe shell and continues across the back.
    low = ring_mix(waist, shoulder, [t - .067 for t in sash_center])
    high = ring_mix(waist, shoulder, [min(.999, t + .084) for t in sash_center])
    # Follow the chest's fuller volume along the diagonal, including on the back.
    for ring in (low, high):
        for i, (x, y, z) in enumerate(ring):
            t = (y - waist[i][1]) / (shoulder[i][1] - waist[i][1])
            ring[i] = (x, y, z + cos(i * pi / 8) * .024 * sin(pi * t))
    return [hip, waist, low, high, shoulder, neck], [WHITE, WHITE, SCARLET, WHITE, WHITE]


def tailored_bodice(actor, sections):
    if actor.name == "Salamano":
        return sections, [SLATE, SLATE, SLATE, SLATE]
    hip, waist, rib, bust, shoulder, neck = sections
    if actor.name in {"Perez", "Boss", "Juror", "Celeste", "Caretaker", "RobotWoman", "Musa"}:
        # Crisp front panel boundaries share the torso mesh. Broader at the
        # shoulder, the suit opening closes into a V high on the chest.
        if actor.name in {"Perez", "Boss", "Juror"}:
            v = ring_mix(rib, bust, [.26, .76] + [.65] * 13 + [.76])
            lapel = [WHITE if i in {0, 15} else SLATE for i in range(SECTORS)]
            return [hip, waist, rib, v, bust, shoulder, neck], [SLATE, SLATE, SLATE, lapel, lapel, lapel]
        bib = [WHITE if i in {0, 1, 14, 15} else SLATE for i in range(SECTORS)]
        if actor.name in {"Caretaker", "RobotWoman"}:
            return sections, [bib, bib, bib, bib, WHITE]
        if actor.name == "Celeste":
            vest = [SLATE if i in {0, 1, 2, 13, 14, 15} else WHITE for i in range(SECTORS)]
            return sections, [vest, vest, vest, WHITE, WHITE]
        if actor.name == "Musa":
            return sections, [WHITE, WHITE, WHITE, WHITE, WHITE]
    return sections, [actor.torso] * (len(sections) - 1)


def skirt_sections(actor, hip, neck_y):
    """From the hem up to the torso. Seated skirts flow across their lap."""
    name = actor.name
    if actor.seated:
        long_robe = name == "Judge"
        width = .251 if long_robe else actor.hips + .050
        return [
            oval(0, .413 if long_robe else .454, .440, width, .094 if long_robe else .073, tilt=1.34),
            oval(0, .482, .334, width - .012, .091, tilt=1.22),
            oval(0, .521, .205, width - .027, .099, tilt=.91),
            oval(0, .568, .085, actor.hips + .008, .107, tilt=.50),
            hip,
        ]
    if name == "Salamano":
        return [
            oval(0, .377, -.003, .236, .151, back=.93),
            oval(0, .554, -.012, .212, .136, back=1.06),
            oval(0, .767, -.012, .193, .129, back=1.08),
            hip,
        ]
    if name in {"Chaplain", "Prosecutor"}:
        return [
            oval(0, .148 if name == "Chaplain" else .212, .011, .274 if name == "Prosecutor" else .243, .171),
            oval(0, .406, -.010, .247 if name == "Prosecutor" else .223, .152),
            oval(0, .710, -.027, .206 if name == "Prosecutor" else .192, .125),
            hip,
        ]
    hem_y = .540 if name == "Marie" else .505
    return [
        oval(0, hem_y, .025, actor.hips + .050, .119, back=.93),
        oval(0, hem_y + .107, .014, actor.hips + .032, .114, back=.91),
        oval(0, hem_y + .220, .003, actor.hips + .015, .111, back=.94),
        hip,
    ]


def skirt_bands(actor, rings):
    if actor.name == "Marie":
        # Split the same fabric surface into horizontal color bands on the
        # standing dress, with those same bands following the seated drape.
        split = [rings[0]]
        for index, (a, b) in enumerate(zip(rings, rings[1:])):
            count = (2, 1, 2, 2)[index] if actor.seated else (2, 2, 3)[index]
            split.extend(ring_mix(a, b, [step / count] * SECTORS) for step in range(1, count + 1))
        return split, [ORANGE if i % 2 == 0 else CRIMSON for i in range(len(split) - 1)]
    if actor.name == "RobotWoman":
        panel = [WHITE if i in {0, 1, 2, 13, 14, 15} else SLATE for i in range(SECTORS)]
        return rings, [panel] * (len(rings) - 1)
    return rings, [actor.torso] * (len(rings) - 1)


def body_legs(actor, body, hip_ring, separate):
    legs = []
    long_robe = actor.name in {"Prosecutor", "Chaplain", "Salamano"}
    for side in (-1, 1):
        base_x = .074 if (separate and actor.female) else (.088 if actor.female or actor.name == "Perez" else .096)
        if separate and long_robe:
            base_x = .082
        x = side * base_x
        width, depth = (.062, .068) if (separate and actor.female) else ((.072, .076) if actor.female else (.079, .088))
        if separate and long_robe:
            width, depth = .062, .068
        if actor.name == "Salamano":
            hip, knee, ankle = (x, .680, .008), (x * 1.08, .408, .052), (x * 1.18, .108, -.002)
        elif actor.seated:
            hip = (x, .535 if separate else .530, .015 if separate else .052)
            knee = (x * 1.03, .468, .398 if actor.name not in {"Perez", "Juror"} else .374)
            ankle = (x * 1.07, .112, knee[2] - .028)
        else:
            high_hip = (hip_ring[0][1] - .145) if separate else (hip_ring[0][1] - .105)
            hip = (x, high_hip, .003)
            knee = (x * 1.02, .475, .012)
            ankle = (x * 1.10, .105, -.006)
        legs.append(leg_rings(side, hip, knee, ankle, width, depth, seated=actor.seated))
    if not separate:
        return bifurcate(body, hip_ring, *legs, actor.trousers, SLATE)
    for rings in legs:
        body.loft(rings, [actor.trousers] * (len(rings) - 4) + [SLATE] * 3)
    return None


def necktie(body, neck_y, z):
    relief(body, [
        (-.024, neck_y - .036, z + .088), (.024, neck_y - .036, z + .088),
        (.012, neck_y - .101, z + .123), (.028, neck_y - .342, z + .098),
        (.001, neck_y - .383, z + .092), (-.027, neck_y - .342, z + .098),
        (-.012, neck_y - .101, z + .123),
    ], COBALT, .025)


def jabot(body, neck_y, z, depth):
    top_y, low_y = neck_y - .018, neck_y - .199
    top_z, low_z = z + .069, z + depth
    top, bottom = [], []
    for i in range(7):
        t = i / 6 - .5
        ridge = .011 if i % 2 else 0
        top.append((t * .090, top_y, top_z + ridge * .40))
        bottom.append((t * .181, low_y + .023 * abs(t), low_z + ridge))
    a, b = body.ring(top), body.ring(bottom)
    c = body.ring([(x, y, z - .028) for x, y, z in top])
    d = body.ring([(x, y, z - .028) for x, y, z in bottom])
    for i in range(6):
        j = i + 1
        for face in ((a[i], a[j], b[j], b[i]), (c[i], c[j], d[j], d[i]),
                     (a[i], a[j], c[j], c[i]), (b[i], b[j], d[j], d[i])):
            body.face(face, WHITE)
    body.face((a[0], b[0], d[0], c[0]), WHITE)
    body.face((a[-1], b[-1], d[-1], c[-1]), WHITE)


def shirt_collar(body, y, z):
    for side in (-1, 1):
        relief(body, [(side * x, y + dy, z + dz) for x, dy, dz in
                      ((.019, -.022, .084), (.056, .011, .050), (.104, -.057, .099),
                       (.060, -.130, .113))], WHITE, .022)


def cross(body, y, z):
    design = [(-.009, .056), (.009, .056), (.009, .023), (.036, .023),
              (.036, .006), (.009, .006), (.009, -.054), (-.009, -.054),
              (-.009, .006), (-.036, .006), (-.036, .023), (-.009, .023)]
    relief(body, [(x, y + dy, z) for x, dy in design], GOLD, .021)


def arm_pose(actor, side, neck_y, neck_z):
    x = side * (actor.shoulder - .024)
    shoulder = Vector((x, neck_y - .076, neck_z - .015))
    if actor.name == "Prosecutor" and side == 1:
        return shoulder, Vector((.310, neck_y - .127, .290)), Vector((.436, neck_y + .058, .517))
    if actor.name == "Salamano":
        return shoulder, Vector((side * .231, 1.043, .145)), Vector(
            (.269, .833, .241) if side == 1 else (-.233, .853, .161))
    if actor.seated:
        if actor.name == "Caretaker" and side == 1:
            return shoulder, Vector((.236, .778, .084)), Vector((.117, .793, .304))
        if actor.name == "Judge" and side == 1:
            return shoulder, Vector((.243, .794, .146)), Vector((.219, 1.039, .371))
        if actor.name == "Perez" and side == 1:
            return shoulder, Vector((.214, .748, .161)), Vector((.167, .635, .326))
        return shoulder, Vector((side * (actor.shoulder + .026), neck_y - .355, .067)), Vector(
            (side * .108, .591, .352))
    return shoulder, Vector((side * (actor.shoulder + .031), neck_y - .358, neck_z - .011)), Vector(
        (side * (actor.shoulder + .068), neck_y - .614, neck_z + .043))


def build_arm(mesh, actor, side, pose):
    shoulder, elbow, wrist = pose
    direction = (wrist - elbow).normalized()
    # Tuck the arm root smoothly inward & slightly lower inside the torso shoulder slope (never sticking up like shoulder pads!)
    start = shoulder + Vector((-side * .048, -.006, 0))
    w = .058 if actor.female else .068
    if actor.name == "Caretaker":
        w = .076
    sections = [(start, w * .62, w * .68), (shoulder + Vector((0, -.016, 0)), w * .84, w * .84)]
    slots = [WHITE if actor.name in {"Marie", "Caretaker", "Celeste"} else actor.torso]

    def add(point, width, depth, slot):
        sections.append((point, width, depth))
        slots.append(slot)

    sleeve = slots[0]
    if actor.name == "RobotWoman":
        slots[0] = sleeve = SLATE
    if actor.name == "Marie":
        add(shoulder.lerp(elbow, .41), w * .86, w * .87, WHITE)
    elif actor.name in {"Raymond", "Nurse", "Musa"}:
        cuff = .76 if actor.name == "Raymond" else .53
        add(shoulder.lerp(elbow, cuff - .06), w * .82, w * .82, sleeve)
        add(shoulder.lerp(elbow, cuff), w * .89, w * .87, sleeve)
        add(shoulder.lerp(elbow, cuff + .085), w * .87, w * .84, sleeve)
        add(shoulder.lerp(elbow, cuff + .115), w * .67, w * .67, sleeve)
    else:
        add(shoulder.lerp(elbow, .46), w * .91, w * .89, sleeve)
    short = actor.name in {"Marie", "Raymond", "Nurse", "Musa"}
    bell = actor.name in {"Prosecutor", "Judge", "Chaplain"}
    add(elbow, w * (.70 if short else .83), w * (.69 if short else .86), WHITE if short else sleeve)
    add(elbow.lerp(wrist, .44), w * (.70 if short else .81), w * (.71 if short else .79), WHITE if short else sleeve)
    if not short:
        add(elbow.lerp(wrist, .90), w * (.99 if bell else .65), w * (.95 if bell else .66), sleeve)
        add(elbow.lerp(wrist, .94), w * .53, w * .51, sleeve)
    wrap = actor.name == "Raymond" and side == 1
    if wrap:
        add(elbow.lerp(wrist, .86), w * .51, w * .52, WHITE)
    add(wrist, w * .49, w * .47, MAGENTA if wrap else WHITE)

    pointing = actor.name == "Prosecutor" and side == 1
    grasping = actor.hands and side == 1
    if pointing:
        palm = wrist + direction * .069
        add(palm, .035, .026, WHITE)
        tip = palm + direction * .033
        add(tip, .029, .022, WHITE)
        outward = Vector((.014, .039, .016))
        index = palm + outward * .49
        tube(mesh, [
            (index, .013, .015), (tip + outward * .66, .013, .013),
            (tip + direction * .066 + outward, .009, .010),
            (tip + direction * .074 + outward, .007, .008),
        ], WHITE, sides=8)
    elif grasping:
        add(wrist + direction * .047, w * .57, w * .49, WHITE)
        add(wrist + direction * .076, w * .47, w * .47, WHITE)
        add(wrist + direction * .092, w * .31, w * .30, WHITE)
    else:
        add(wrist + direction * .047, w * .56, w * .43, MAGENTA if wrap else WHITE)
        add(wrist + direction * .081 + Vector((-side * .006, 0, 0)), w * .43, w * .33, WHITE)
        add(wrist + direction * .109 + Vector((-side * .013, 0, 0)), w * .29, w * .24, WHITE)
        add(wrist + direction * .121 + Vector((-side * .016, 0, 0)), w * .17, w * .13, WHITE)
        thumb_root = wrist + direction * .032
        thumb_side = Vector((-side * .028, .005, .013))
        tube(mesh, [
            (thumb_root, .018, .014), (thumb_root + thumb_side, .012, .011),
            (thumb_root + thumb_side + direction * .036, .007, .008),
        ], [MAGENTA if wrap else WHITE, WHITE], sides=8)
    tube(mesh, sections, slots)


def held_prop(arm, actor, pose):
    _, elbow, wrist = pose
    along = (wrist - elbow).normalized()
    grip = wrist + along * .056
    if actor.hands == "leash":
        # The matching dog-space leash endpoint uses the same contact point.
        return anchor("RightGripAnchor", SALAMANO_GRIP)
    if actor.hands == "mug":
        x, y, z = grip + Vector((-.076, -.015, .030))
        rings = [
            oval(x, y - .046, z, .042, .040, sides=12),
            oval(x, y - .035, z, .051, .049, sides=12),
            oval(x, y + .060, z, .054, .052, sides=12),
            oval(x, y + .060, z, .044, .042, sides=12),
            oval(x, y + .034, z, .043, .041, sides=12),
        ]
        arm.loft(rings, CANARY)
        tube(arm, [
            ((x + .047, y + .029, z), .011, .011), ((x + .081, y + .029, z), .011, .011),
            ((x + .092, y + .012, z), .011, .011), ((x + .080, y - .014, z), .011, .011),
            ((x + .046, y - .016, z), .011, .011),
        ], CANARY, sides=8, reference=(0, 0, 1))
    elif actor.hands == "kerchief":
        x, y, z = grip
        relief(arm, [
            (x - .013, y + .006, z + .021), (x + .035, y - .036, z + .018),
            (x + .043, y - .111, z + .023), (x + .006, y - .141, z + .011),
            (x - .037, y - .071, z + .020),
        ], COBALT, .020)
    elif actor.hands == "gavel":
        t = Vector((.19, .89, .38)).normalized()
        top = grip + t * .170
        tube(arm, [
            (grip - t * .075, .013, .013), (grip, .014, .014),
            (top, .016, .016),
        ], WOOD, sides=8)
        across = Vector((.92, -.11, -.36)).normalized()
        tube(arm, [(top + across * length, r, r) for length, r in
                   ((-.081, .024), (-.070, .035), (.070, .035), (.081, .024))],
             WOOD, sides=10, reference=(0, 1, 0))
    elif actor.hands == "knife":
        x, y, z = grip
        arm.loft([
            oval(x, y + .026, z, .012, .018, sides=8),
            oval(x + .005, y - .048, z + .017, .013, .018, sides=8),
            oval(x + .007, y - .062, z + .017, .010, .014, sides=8),
        ], SLATE)
        relief(arm, [
            (x - .003, y - .047, z + .020), (x + .023, y - .061, z + .020),
            (x + .044, y - .146, z + .044), (x + .018, y - .132, z + .039),
        ], BLADE, .008)
    return None


def build_human(actor):
    body = Mesh("Body")
    name = actor.name
    pitch = radians({"Salamano": 31, "Perez": 16, "Prosecutor": 9}.get(name, 0))
    head = head_mesh(actor, pitch)
    crown = max(head.vertices, key=lambda p: p[1])
    neck_y = actor.height - crown[1]
    neck_z = {"Salamano": .257, "Perez": .134, "Prosecutor": .088}.get(name, 0)
    neck = (0, neck_y, neck_z)

    sections = torso_sections(actor, neck_y, neck_z)
    if name == "Marie":
        sections, bands = marie_bodice(sections)
    elif name == "Prosecutor":
        sections, bands = robe_bodice(sections)
    else:
        sections, bands = tailored_bodice(actor, sections)

    skirted = name in {"Marie", "Nurse", "RobotWoman", "Salamano", "Prosecutor", "Judge", "Chaplain"}
    hip = sections[0]
    joint = body_legs(actor, body, hip, separate=skirted)
    if skirted:
        skirt, skirt_slots = skirt_bands(actor, skirt_sections(actor, hip, neck_y))
        body.loft(skirt[:-1] + sections, skirt_slots + bands)
    else:
        ids = [joint] + [body.ring(ring) for ring in sections[1:]]
        for a, b, slot in zip(ids, ids[1:], bands):
            body.join(a, b, slot)
        body.cap(ids[-1], actor.torso)

    if name in {"Prosecutor", "Judge"}:
        jabot(body, neck_y, neck_z, actor.depth + .033)
    elif name == "Raymond":
        necktie(body, neck_y, neck_z)
        shirt_collar(body, neck_y, neck_z)
    elif name == "Chaplain":
        cross(body, neck_y - .171, neck_z + actor.depth + .001)
    elif name == "Boss":
        # A broad overlapping front with two angled revers suggests the
        # double-breasted cut at gameplay scale.
        relief(body, [
            (-.091, neck_y - .084, .089), (-.057, neck_y - .132, .121),
            (.031, neck_y - .262, .116), (.064, neck_y - .480, .086),
            (.094, neck_y - .487, .077), (.072, neck_y - .251, .104),
            (.086, neck_y - .139, .110), (.105, neck_y - .096, .085),
        ], SLATE, .035)

    left_pose = arm_pose(actor, -1, neck_y, neck_z)
    right_pose = arm_pose(actor, 1, neck_y, neck_z)
    build_arm(body, actor, -1, left_pose)
    right = Mesh("RightArmGroup")
    build_arm(right, actor, 1, right_pose)
    grip = held_prop(right, actor, right_pose)

    body_obj = body.object()
    head.vertices = [Vector(p) + Vector(neck) for p in head.vertices]
    head_obj = head.object(neck)
    arm_obj = right.object(right_pose[0])
    anchor("HeadAnchor", crown, head_obj)
    anchor("RightWristAnchor", right_pose[2] - right_pose[0], arm_obj)
    anchor("LeftWristAnchor", left_pose[2])
    if grip is not None:
        grip.parent = arm_obj
        grip.location = u2b(Vector(SALAMANO_GRIP) - right_pose[0])
    if actor.seated:
        anchor("PelvisAnchor", (0, SEAT, .043), body_obj)
    return body_obj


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
    collar = (.045, .329, .223)
    end = Vector(SALAMANO_GRIP) - Vector(DOG_OFFSET)
    leash = Mesh("Leash")
    tube(leash, [(p, .007, .007) for p in (
        collar, (.111, .303, .244), (.209, .274, .292), (.312, .261, .327),
        (.423, .279, .346), (.525, .328, .348), (.607, .407, .327),
        (.666, .502, .289), (.705, .621, .225), end,
    )], CANARY, sides=8, reference=(0, 0, 1))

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


def dress(name, height, *, seated=False, torso=WHITE, hair="", hat=""):
    return Actor(name, height, seated, .184, .117, .166, .100, True, torso, WHITE, hair, hat)


CHARACTER_REGISTRY = (
    Actor("Boss", 1.77, shoulder=.211, torso=SLATE, hair="swept"),
    Actor("Caretaker", 1.337, True, .224, .178, .195, .126, hands="mug"),
    Actor("Celeste", 1.76, shoulder=.222, waist=.164, hips=.190, depth=.125),
    Actor("Chaplain", 1.80, shoulder=.192, torso=SLATE),
    Actor("Judge", 1.391, True, .216, .164, .192, .119, torso=SLATE, hands="gavel"),
    Actor("Juror", 1.344, True, torso=SLATE),
    dress("Marie", 1.68, hair="bob"),
    dress("Marie", 1.367, seated=True, hair="bob"),
    Actor("Musa", 1.78, shoulder=.192, waist=.134, hips=.163, depth=.104, hands="knife"),
    dress("Nurse", 1.70, hat="nurse"),
    dress("Nurse", 1.396, seated=True, hat="nurse"),
    Actor("Perez", 1.300, True, .175, .127, .159, .105, torso=SLATE, hands="kerchief"),
    Actor("Prosecutor", 1.84, shoulder=.218, waist=.155, hips=.174, depth=.110),
    Actor("Raymond", 1.76, shoulder=.221, waist=.143, hips=.173, hair="swept"),
    dress("RobotWoman", 1.68, hat="cloche"),
    dress("RobotWoman", 1.415, seated=True, hat="cloche"),
    Actor("Salamano", 1.56, shoulder=.202, waist=.170, hips=.181, torso=SLATE, hands="leash"),
    Actor("SalamanoDog", .365),
)


def fbx_name(actor):
    return f"Char_{actor.name}{'_Seated' if actor.seated else ''}.fbx"


def build(actor):
    return build_salamano_dog() if actor.name == "SalamanoDog" else build_human(actor)
