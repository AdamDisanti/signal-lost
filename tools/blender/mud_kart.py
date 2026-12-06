# Kart Kong's go-kart (KartKong.BuildKart) in Blender, for mudlands_characters.py (12-05 batch 3, Christian: "keep
# them, just simplified"). The same scrap machine in the team's low-poly style, in fewer, bigger pieces: pipe rails and
# axles, a plank deck, the hull panel and the tin sheet with his "1", the dish nose, the crate seat with its sack and
# hull-plate backrest, the engine block and stovepipe, the gourd tank, the tyre bumper and reed flag pole, the column
# with the horn, the rebar steering ring, the checkered rag and four wheels that don't match. No glowing bits (Kong's
# spine tips are the only glow on him).
# Every key is its own part (KartKong breaks the kart by throwing each part off on its own). Pivots and anchors are the
# C#'s: Steering Wheel at WHEEL_AT turned WHEEL_TILT, Flag, the four wheel pivots, the horn bulb.
import math
from mudkit import Rig, V, euler, look_rot

PALETTE = {  # sRGB, as in KartKong.cs / MudPalette / Hoverbikes
    "Rust": ((0.55, 0.28, 0.14), 0), "RustDark": ((0.36, 0.18, 0.1), 0), "Tape": ((0.62, 0.62, 0.6), 0),
    "Plank": ((0.46, 0.36, 0.48), 0), "PlankDark": ((0.3, 0.23, 0.33), 0), "Sack": ((0.62, 0.5, 0.34), 0),
    "Tin": ((0.66, 0.68, 0.66), 0), "Reed": ((0.36, 0.5, 0.3), 0), "KartRed": ((0.6, 0.22, 0.14), 0),
    "KartYellow": ((0.8, 0.64, 0.24), 0), "Gold": ((0.72, 0.58, 0.3), 0), "Hull": ((0.8, 0.79, 0.74), 0),
    "HullDark": ((0.4, 0.43, 0.47), 0), "HullStripe": ((0.93, 0.45, 0.12), 0), "Metal": ((0.55, 0.57, 0.6), 0),
    "DarkMetal": ((0.2, 0.21, 0.23), 0), "Rubber": ((0.11, 0.11, 0.12), 0), "RubberGrey": ((0.26, 0.25, 0.27), 0),
    "Gourd": ((0.86, 0.55, 0.22), 0), "Bark": ((0.3, 0.23, 0.34), 0), "Black": ((0.06, 0.06, 0.07), 0),
    "White": ((0.95, 0.94, 0.9), 0),
}

# 12-05 b3 moved: the wheel forward and up, off his belly (was (0, 0.98, 0.3)), and bigger for his hands (was 0.25);
# the horn up beside it (was (0.42, 0.56, 0.56), down by his knee)
WHEEL_AT, WHEEL_R = V(0, 1.1, 0.72), 0.36
WHEEL_TILT = look_rot((0, -0.92, 0.39), (0, 0, 1))
HORN = V(0.34, 0.9, 0.84)
FLAG_AT = (-0.52, 1.92, -0.97)
WHEELS = [((-0.62, 0.21, 0.66), 0.21, 0.2, -1), ((0.62, 0.21, 0.66), 0.21, 0.2, 1),
          ((-0.67, 0.25, -0.62), 0.25, 0.27, -1), ((0.67, 0.25, -0.62), 0.25, 0.27, 1)]


def torus(p, centre, rot, radius, tube, key, n=8, m=4, label="torus"):
    """A closed faceted ring round the rotation's +Y (n segments round, m sides to the tube)."""
    R = euler(rot)
    c = V(centre)
    verts, faces = [], []
    for i in range(n):
        a = (i + 0.5) * 2 * math.pi / n
        out = V(math.cos(a), 0, math.sin(a))
        for j in range(m):
            b = (j + 0.5) * 2 * math.pi / m
            verts.append(c + R @ (out * (radius + tube * math.cos(b)) + V(0, tube * math.sin(b), 0)))
    for i in range(n):
        for j in range(m):
            i2, j2 = (i + 1) % n, (j + 1) % m
            faces.append((i * m + j, i2 * m + j, i2 * m + j2, i * m + j2))
    return p.add(verts, faces, key, label)


def add(r, ghost=False, keys=None):
    """The kart's pivots and parts on rig r (under its "Visual" pivot). ghost: stand-ins the check sees but that
    aren't exported (Kong's own file); keys: only these keys."""
    if "Kart" not in r.pivots:
        r.pivot("Kart", "Visual", (0, 0, 0))
        r.pivot("Steering Wheel", "Kart", WHEEL_AT, rot=WHEEL_TILT)
        r.pivot("Flag", "Kart", FLAG_AT)
        for i, (at, rad, w, s) in enumerate(WHEELS):
            r.pivot("Kart Wheel %d" % i, "Kart", at)
    parts = [("kong3_kart_frame", frame, "Kart"), ("kong3_kart_floor", floor, "Kart"), ("kong3_kart_side_l", side_l, "Kart"),
             ("kong3_kart_side_r", side_r, "Kart"), ("kong3_kart_nose", nose, "Kart"), ("kong3_kart_seat", seat, "Kart"),
             ("kong3_kart_engine", engine, "Kart"), ("kong3_kart_gourd", gourd, "Kart"),
             ("kong3_kart_tyre_bumper", bumper, "Kart"), ("kong3_kart_column", column, "Kart"),
             ("kong3_steering", steering, "Steering Wheel"), ("kong3_flag", flag, "Flag")]
    names = {}
    for key, fn, pivot in parts:
        if keys is not None and key not in keys:
            continue
        fn(r.part(key, ghost=ghost))
        names[key] = r.show(key, pivot, name="Kart:" + key[6:], prop=True)
    for i, (at, rad, w, s) in enumerate(WHEELS):
        key = "kong3_wheel%d" % i
        if keys is not None and key not in keys:
            continue
        wheel(r.part(key, ghost=ghost), i, rad, w, s)
        names[key] = r.show(key, "Kart Wheel %d" % i, name="Kart:wheel%d" % i, prop=True)
    return names


def frame(p):
    # two pipe rails that don't match, a pipe front axle, a rebar back axle
    p.rod((-0.45, 0.2, -1.0), (-0.38, 0.22, 0.94), 0.04, 4, "Rust", label="rail")
    p.rod((0.45, 0.19, -1.0), (0.36, 0.22, 0.94), 0.036, 4, "Metal", label="rail")
    p.rod((-0.56, 0.21, 0.66), (0.56, 0.21, 0.66), 0.034, 4, "RustDark", label="axle")
    p.rod((-0.6, 0.25, -0.62), (0.6, 0.25, -0.62), 0.036, 4, "DarkMetal", label="axle")


def floor(p):
    # the deck: two broad alien-wood planks laid a little crooked
    p.box((-0.2, 0.245, -0.08), (0.4, 0.05, 1.5), "Plank", rot=(0, 1.5, -1.5), label="plank")
    p.box((0.21, 0.245, -0.12), (0.4, 0.05, 1.38), "PlankDark", rot=(0, -2, 1.5), label="plank")


def side_l(p):
    # a hull panel off the wreck, orange stripe and all
    # (12-05 b3: lower, under his hips, was 0.35 high to 0.49)
    p.box((-0.5, 0.3, 0.02), (0.035, 0.18, 0.78), "Hull", rot=(0, 0, 2), label="panel")
    p.box((-0.52, 0.35, 0.02), (0.04, 0.05, 0.79), "HullStripe", rot=(0, 0, 2), label="stripe")


def side_r(p):
    # a rusty tin sheet with his hand-painted "1"
    p.box((0.51, 0.3, 0.02), (0.05, 0.18, 0.76), "Rust", label="tin")
    p.box((0.54, 0.3, 0.02), (0.02, 0.14, 0.04), "White", label="one")
    p.box((0.54, 0.36, -0.02), (0.02, 0.035, 0.08), "White", rot=(35, 0, 0), label="one flag")


def nose(p):
    # an old dish antenna bolted on the front, on two rusty struts
    p.prism((0, 0.4, 0.96), (78, 0, 0), 0.1, 0.27, 0.08, 6, "Hull", label="dish")
    for s in (-1, 1):
        p.rod((0.12 * s, 0.38, 0.9), (0.14 * s, 0.26, 0.68), 0.024, 4, "Rust", label="strut")


def seat(p):
    # a crate of planks, a stuffed sack for a cushion, a bent hull plate for a backrest
    c = V(0, 0.355, -0.42)
    p.box(c, (0.55, 0.2, 0.46), "Plank", label="crate")
    p.ball(c + V(0, 0.13, 0), (0.28, 0.07, 0.23), "Sack", rot=(0, 0, 3), subdiv=0, label="sack")
    p.box((0, 0.66, -0.68), (0.5, 0.4, 0.04), "Hull", rot=(-12, 0, 0), label="backrest")
    p.box((0, 0.76, -0.695), (0.51, 0.07, 0.045), "HullStripe", rot=(-12, 0, 0), label="backrest stripe")


def engine(p):
    # a rusty block with tin fins and its stovepipe exhaust ending in a tin can
    p.box((0.28, 0.36, -0.78), (0.28, 0.22, 0.26), "Rust", label="block")
    p.box((0.28, 0.5, -0.78), (0.24, 0.06, 0.22), "Tin", label="fins")
    p.rod((0.4, 0.38, -0.88), (0.52, 0.52, -1.01), 0.05, 5, "RustDark", label="pipe")
    p.prism((0.52, 0.5, -1.02), (0, 0, 0), 0.07, 0.07, 0.14, 6, "Tin", label="can")


def gourd(p):
    p.ball((-0.26, 0.38, -0.78), (0.15, 0.13, 0.16), "Gourd", subdiv=0, label="gourd")
    p.prism((-0.26, 0.49, -0.78), (0, 0, 0), 0.035, 0.03, 0.08, 5, "Bark", label="stalk")


def bumper(p):
    # an old tyre lashed across the back, and the reed flag pole
    torus(p, (0, 0.32, -1.1), (90, 0, 0), 0.2, 0.08, "Rubber", n=8, m=4, label="tyre")
    p.rod((-0.52, 0.3, -0.86), (-0.52, 1.95, -0.97), 0.024, 4, "Reed", r_end=0.014, label="pole")


def column(p):
    # a bent pipe up to the wheel, taped, and the horn: a gold bugle with a red rubber bulb
    p.rod((0, 0.24, 0.9), (0.02, 0.7, 0.9), 0.035, 4, "Rust", label="pipe")
    p.rod((0.02, 0.7, 0.9), WHEEL_AT, 0.035, 4, "Rust", label="pipe")
    p.box((0.015, 0.55, 0.9), (0.1, 0.12, 0.1), "Tape", label="tape")
    p.rod((0.02, 0.8, 0.88), HORN + V(-0.04, -0.06, 0.02), 0.02, 4, "Metal", label="bracket")
    p.prism(HORN + V(0.0, -0.02, 0.06), (80, 0, 0), 0.075, 0.0, 0.17, 5, "Gold", label="bugle")
    p.ball(HORN, (0.075, 0.075, 0.09), "KartRed", subdiv=0, label="bulb")


def steering(p, radius=None):
    # a ring of bent rebar, one flat-bar spoke, yellow tape at the top (the wheel's local frame: ring in x/y)
    R = radius or WHEEL_R
    n = 6
    for i in range(n):
        a0, a1 = (i + 0.5) * 2 * math.pi / n, (i + 1.5) * 2 * math.pi / n
        p.rod((math.cos(a0) * R, math.sin(a0) * R, 0), (math.cos(a1) * R, math.sin(a1) * R, 0), 0.036, 4, "Rust", label="rim")
    p.box((0, 0, 0), (R * 2, 0.05, 0.02), "Metal", label="spoke")
    p.box((0, R, -0.01), (0.08, 0.08, 0.09), "KartYellow", label="tape")


def flag(p):
    # the checkered rag: four big checks
    for x in range(2):
        for y in range(2):
            p.box((0, -y * 0.14, -0.08 - x * 0.16), (0.02, 0.14, 0.16), "Black" if (x + y) % 2 == 0 else "White",
                  label="check")


def wheel(p, index, radius, width, side):
    """Axle along local X, hub facing out (side). None match: a tyre with a hubcap, a wooden cart wheel, a fat tyre,
    a hull disc on a bald tyre."""
    axle = (0, 0, -90 * side)  # +Y of the prism points outward along X
    hub = V(side * width * 0.5, 0, 0)
    if index == 1:
        p.prism(V(-side * width * 0.35, 0, 0), axle, radius, radius, width * 0.7, 8, "Plank", label="cart wheel")
        p.prism(hub - V(side * 0.02, 0, 0), axle, 0.06, 0.05, 0.05, 6, "PlankDark", label="hub")
        return
    tyre = "RubberGrey" if index == 3 else "Rubber"
    w = width * (0.8 if index == 3 else 1.0)
    p.prism(V(-side * w * 0.5, 0, 0), axle, radius, radius, w, 8, tyre, label="tyre")
    cap = {0: ("Metal", 0.55), 2: ("Rust", 0.45), 3: ("Hull", 0.75)}[index]
    p.prism(V(side * w * 0.5 - side * 0.005, 0, 0), axle, radius * cap[1], radius * cap[1] * 0.85, 0.03, 6, cap[0], label="hubcap")


# ---------------------------------------------------------------------------------------------------- the character
def build():
    r = Rig("KongKart", PALETTE)
    r.pivot("Visual", "Root", (0, 0, 0))
    add(r)
    r.props.clear()
    return r


def poses():
    return {"rest": {}}


CHECK = False  # a vehicle on its own: its riders' checks test it as ghosts
IGNORE = [("Kart:kart_frame", "Kart:wheel%d" % i) for i in range(4)] + [
    ("Kart:kart_column", "Kart:steering"), ("Kart:kart_tyre_bumper", "Kart:flag")]
EMBED = []
GAPS = []


def shots():
    return [("01_kart", "rest", (2.6, 1.8, 3.4), (0, 0.55, 0))]
