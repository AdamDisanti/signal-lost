# The gang's biker mice (BikerMouse.cs, the Swamp Rats MC) in Blender, for mudlands_characters.py (12-06, Christian:
# "rebuild the biker mice as rat creatures to match Clutch, with bead eyes and one item each"). Small hunched swamp
# rats like their president: a pear-shaped furry body with the dark stripe down the back and a pale belly, shaggy
# tufts on the outline, two little bone spikes, heavy haunches with long clawed hind feet, a pointed snout with a pink
# nose and buck teeth, rounded ears, antennae with the gang's glowing bulbs (their one glow, 1.2), small dark bead eyes,
# a slot mouth and a thick pink tail with a bony tip. Each wears one thing (BikerMouse's `helmet` roll): a bandana in
# the gang's black, brown or red (the old jacket colour), a dome beaten out of hull plate, or a dark shell with bone
# spikes. The jackets, the shades, the third eye, the frilled ears and the glowing tail tip are gone.
# Fur comes in the three gang shades (darker and mossier than the code's, so it reads as fur), one key per shade.
# Pivots are BikerMouse.BuildModel's, two moved (12-06): the chain arm (0.14, 0.3, 0.02) -> (0.19, 0.32, 0.05), out past
# his shoulder so the overhead twirl clears his head, and the chain from (0.05, -0.2, 0.12) to the paw, CHAIN_AT.
# The minis are mud_bikes.py's (Hoverbikes.fbx), checked here as ghosts, and so is the code's chain.
import math
from mudkit import Rig, V, euler
import mud_bikes

FURS = [(0.33, 0.43, 0.29), (0.27, 0.4, 0.38), (0.42, 0.45, 0.25)]   # the code's three greens, darker (b3.1's rule)
BANDANAS = [(0.12, 0.12, 0.13), (0.42, 0.26, 0.16), (0.6, 0.13, 0.12)]  # BikerMouse.Jackets
PALETTE = {
    "FurDark": ((0.15, 0.2, 0.16), 0), "FurLight": ((0.55, 0.6, 0.47), 0),
    "Pink": ((0.66, 0.42, 0.58), 0), "PinkDark": ((0.46, 0.26, 0.44), 0), "Glow": ((0.55, 1.0, 0.78), 1.2),
    "Claw": ((0.86, 0.8, 0.66), 0), "Bone": ((0.84, 0.79, 0.66), 0), "Eye": ((0.05, 0.05, 0.06), 0),
    "MouthDark": ((0.16, 0.08, 0.1), 0), "White": ((0.95, 0.94, 0.9), 0),
    "Hull": ((0.8, 0.79, 0.74), 0), "HullStripe": ((0.93, 0.45, 0.12), 0), "BarkDark": ((0.19, 0.15, 0.23), 0),
}
for _i, _c in enumerate(FURS):
    PALETTE["Fur%d" % _i] = (_c, 0)
for _i, _c in enumerate(BANDANAS):
    PALETTE["Bandana%d" % _i] = (_c, 0)
for _k, _v in mud_bikes.PALETTE.items():  # the bike ghosts' colours (previews only)
    PALETTE.setdefault(_k, _v)

# BikerMouse.BuildModel
RIDER_AT, HEAD_AT = V(0, 0.5, -0.1), V(0, 0.5, 0.05)   # 12-06: the head 2 cm up (was 0.48)
ARM_AT = V(0.22, 0.31, 0.03)          # 12-06: was (0.14, 0.3, 0.02)
CHAIN_AT = V(0.03, -0.25, 0.08)       # 12-06: was (0.05, -0.2, 0.12), the old rod's end
TAIL_AT = V(0, 0.06, -0.17)           # 12-06: was (0, 0.05, -0.15)
EYE_C, EYE_SPACING, EYE_R = V(0, 0.045, 0.1), 0.075, (0.024, 0.021, 0.018)
SEAT_LIFT = [0.0, 0.0, 0.09]          # 12-06: the rider sits higher on the tub (its gourd), per bike kind
BOB = 0.03                            # the bike's bob on its lift (Animate: 0.03 + sin * 0.025)
ITEMS = ["bandana", "dome", "spikes"]  # BikerMouse's helmet roll: 0, 1, 2


def loft(p, centres, sizes, up, n, key, power=2.2, label="loft"):
    return p.path(centres, [(w / 2, h / 2) for w, h in sizes], n, key, power=power, up=up, label=label)


def tuft(p, base, direction, length=0.07, radius=0.03, key="FurDark", label="tuft"):
    p.prism(V(base), V(direction).normalized().to_track_quat('Y', 'Z').to_matrix(), radius, 0.0, length, 4, key,
            twist=0.785, label=label)


# ---------------------------------------------------------------------------------------------------- meshes
def body(p, fur):
    # The rider's frame: his bottom on the seat at y = 0 (and on the ground when he's thrown and runs).
    def paint(band, i, rp):
        if rp[1] < -0.55:
            return "FurDark"                     # the stripe down his back
        if rp[1] > 0.7 and abs(rp[0]) < 0.4 and 1 <= band <= 3:
            return "FurLight"                    # pale belly
        return fur
    loft(p, [(0, 0.0, -0.05), (0, 0.1, -0.05), (0, 0.22, -0.01), (0, 0.33, 0.02), (0, 0.41, 0.035)],
         [(0.3, 0.28), (0.36, 0.32), (0.32, 0.27), (0.26, 0.2), (0.16, 0.12)], (0, 0, 1), 10, paint, label="body")
    p.ball((0, 0.43, 0.035), (0.065, 0.045, 0.055), fur, subdiv=0, label="neck")
    for s in (-1, 1):  # shoulders, round the chain arm's joint
        p.ball((0.14 * s, 0.31, 0.03), (0.07, 0.06, 0.065), fur, subdiv=0, label="shoulder")
    for s in (-1, 1):
        p.ball((0.13 * s, 0.09, -0.01), (0.1, 0.1, 0.13), fur, subdiv=0, label="haunch")
        tuft(p, (0.15 * s, 0.1, -0.1), (s * 0.5, -0.3, -1), 0.07, 0.03, label="haunch tuft")
        # long hind feet, heels up, flat on the bike's sides (on the ground when he runs)
        p.ball((0.17 * s, 0.045, 0.06), (0.045, 0.045, 0.05), fur, subdiv=0, label="heel")
        p.ball((0.18 * s, 0.02, 0.15), (0.04, 0.02, 0.1), "Pink", subdiv=0, label="sole")
        for i in range(3):
            x = 0.18 * s + (i - 1) * 0.022
            p.prism((x, 0.02, 0.24), (88, 0, 0), 0.009, 0.0, 0.035, 4, "Claw", twist=0.785, label="toe claw")
        tuft(p, (0.1 * s, 0.36, -0.03), (s * 0.6, -0.2, -0.8), 0.07, 0.03, label="ruff")
    # the left paw forward on the bars (his right one twirls the chain)
    p.rod((-0.11, 0.33, 0.08), (-0.18, 0.25, 0.2), 0.04, 5, fur, r_end=0.035, label="upper arm")
    p.rod((-0.18, 0.25, 0.2), (-0.16, 0.3, 0.33), 0.035, 5, fur, r_end=0.03, label="forearm")
    paw(p, (-0.16, 0.3, 0.355), (75, 0, 0), fur)
    for y, z in ((0.3, -0.1), (0.18, -0.15)):  # two little bone spikes down his back
        p.prism((0, y, z), (-115, 0, 0), 0.022, 0.0, 0.07, 4, "Bone", twist=0.785, label="spike")
    tuft(p, (0, 0.06, -0.19), (0, -0.4, -1), 0.07, 0.035, label="rump tuft")


def paw(p, at, rot, fur):
    at = V(at)
    p.ball(at, (0.042, 0.036, 0.042), fur, subdiv=0, label="paw")
    m = euler(rot)
    for i in range(3):
        base = at + m @ V((i - 1) * 0.022, 0.0, 0.03)
        p.prism(base, rot, 0.009, 0.0, 0.035, 4, "Claw", twist=0.785, label="claw")


def head(p, fur):
    # A rat's head: round at the back, a long pointed snout, pale underneath.
    loft(p, [(0, 0.02, -0.11), (0, 0.02, -0.04), (0, 0.01, 0.04), (0, -0.005, 0.11), (0, -0.02, 0.18), (0, -0.03, 0.24)],
         [(0.14, 0.13), (0.24, 0.21), (0.24, 0.18), (0.18, 0.135), (0.1, 0.08), (0.05, 0.045)], (0, 1, 0), 8,
         lambda band, i, rp: "FurLight" if band >= 3 and rp[1] < -0.25 else fur, label="head")
    p.ball((0, -0.03, 0.25), (0.026, 0.022, 0.022), "Pink", subdiv=0, label="nose")
    for s in (-1, 1):
        p.ball((0.035 * s, -0.035, 0.19), (0.033, 0.026, 0.03), "FurLight", subdiv=0, label="whisker pad")
        p.box((0.008 * s, -0.06, 0.205), (0.014, 0.026, 0.008), "Bone", rot=(-20, 0, 0), label="tooth")
        # rounded ears, pink inside
        p.ball((0.095 * s, 0.09, -0.04), (0.065, 0.07, 0.018), fur, rot=(0, 25 * s, -30 * s), subdiv=0, label="ear")
        p.ball((0.097 * s, 0.09, -0.03), (0.045, 0.05, 0.012), "Pink", rot=(0, 25 * s, -30 * s), subdiv=0, label="ear inside")
        # the antennae, curling back to the glowing bulbs
        p.rod((0.035 * s, 0.1, 0.0), (0.05 * s, 0.2, -0.02), 0.012, 4, "FurDark", r_end=0.009, label="stalk")
        p.rod((0.05 * s, 0.2, -0.02), (0.08 * s, 0.26, -0.07), 0.009, 4, "FurDark", r_end=0.007, label="stalk 2")
        p.ball((0.085 * s, 0.272, -0.08), 0.024, "Glow", subdiv=0, label="bulb")
        tuft(p, (0.1 * s, -0.03, 0.02), (s, -0.5, -0.3), 0.06, 0.03, label="cheek tuft")
    p.ball((0, -0.052, 0.195), (0.03, 0.008, 0.014), "MouthDark", subdiv=0, label="slot")


def item(p, kind, colour=0):
    if kind == "bandana":
        key = "Bandana%d" % colour
        loft(p, [(0, 0.075, -0.115), (0, 0.1, -0.06), (0, 0.112, 0.0), (0, 0.105, 0.06), (0, 0.09, 0.1)],
             [(0.12, 0.07), (0.25, 0.13), (0.27, 0.13), (0.24, 0.11), (0.16, 0.07)], (0, 1, 0), 8, key, label="bandana")
        p.ball((0, 0.065, -0.125), (0.04, 0.035, 0.03), key, subdiv=0, label="knot")
        for s in (-1, 1):
            p.box((0.025 * s, 0.01, -0.14), (0.035, 0.09, 0.012), key, rot=(25, 0, 10 * s), label="tail")
        for d in ((0, 0.172, 0.0), (0.075, 0.155, -0.04), (-0.075, 0.155, -0.04)):
            p.ball(d, 0.013, "White", subdiv=0, label="dot")
    else:
        shell = "Hull" if kind == "dome" else "BarkDark"
        p.ball((0, 0.085, -0.01), (0.13, 0.095, 0.135), shell, label="shell")
        if kind == "dome":
            p.prism((0, 0.08, -0.01), (0, 0, 0), 0.133, 0.133, 0.022, 9, "HullStripe", label="stripe")
        else:
            for i in range(3):
                p.prism((0, 0.165, 0.06 - i * 0.07), (-15, 0, 0), 0.02, 0.0, 0.07, 4, "Bone", twist=0.785, label="spike")


def arm(p, fur):
    # The chain arm, in its pivot's frame (BikerMouse.Animate turns it: rest -10, the twirl -160 spinning, the run's
    # fist shake -150 +- 30). A shoulder ball, a furry arm, the paw round the chain.
    p.ball((0, 0, 0), (0.07, 0.065, 0.07), fur, label="shoulder")
    p.rod((0, 0, 0), (0.015, -0.13, 0.03), 0.04, 5, fur, r_end=0.034, label="upper")
    p.rod((0.015, -0.13, 0.03), (0.03, -0.21, 0.07), 0.034, 5, fur, r_end=0.03, label="forearm")
    paw(p, (0.03, -0.235, 0.08), (165, 0, 0), fur)


def tail(p):
    pts = [V(0, 0, 0), V(0, -0.03, -0.15), V(0.04, -0.02, -0.3), V(0.1, 0.04, -0.42), V(0.14, 0.12, -0.5)]
    p.path(pts, [0.03, 0.024, 0.018, 0.013, 0.01], 5, "Pink", label="tail")
    d = (pts[-1] - pts[-2]).normalized()
    p.prism(pts[-1] - d * 0.01, d.to_track_quat('Y', 'Z').to_matrix(), 0.016, 0.0, 0.05, 4, "Bone", twist=0.785, label="tip")


def eye(p):
    p.ball((0, 0, 0), EYE_R, "Eye", subdiv=0, label="bead")


def chain_ghost(p):  # BikerMouse's code chain: 6 links down -Y
    for i in range(6):
        p.prism((0, -i * 0.07 - 0.03, 0), (0, 0, 0 if i % 2 == 0 else 90), 0.025, 0.025, 0.06, 4, "Metal", label="link")


# ---------------------------------------------------------------------------------------------------- rig
# The check and the sheet show three of them side by side, each on another mini and in another item and fur.
LINEUP = [(0, 0, "bandana", 2), (1, 1, "dome", 0), (2, 2, "spikes", 0)]  # (bike kind, fur, item, bandana colour)


def build():
    r = Rig("BikerMice", PALETTE)
    r.pivot("Visual", "Root", (0, 0, 0))
    for f in range(3):
        body(r.part("mouse2_body_%d" % f), "Fur%d" % f)
        head(r.part("mouse2_head_%d" % f), "Fur%d" % f)
        arm(r.part("mouse2_arm_%d" % f), "Fur%d" % f)
    for c in range(3):
        item(r.part("mouse2_bandana_%d" % c), "bandana", c)
    item(r.part("mouse2_dome"), "dome")
    item(r.part("mouse2_spikes"), "spikes")
    tail(r.part("mouse2_tail"))
    eye(r.part("mouse2_eye"))
    chain_ghost(r.part("mouse_chain", ghost=True))
    for kind in range(3):
        mud_bikes.mini(r.part("mouse_hover_%d_0" % kind, ghost=True), kind, "Paint%d" % (kind + 1))
    mud_bikes.pod(r.part("mouse_pod", ghost=True))

    for m, (kind, fur, it, colour) in enumerate(LINEUP):
        M = "M%d" % m
        r.pivot(M, "Visual", ((m - 1) * 1.6, 0, 0))
        r.pivot(M + " Bike", M, (0, BOB, 0))
        r.pivot(M + " Rider", M, RIDER_AT + V(0, BOB + SEAT_LIFT[kind], 0))
        r.pivot(M + " Head", M + " Rider", HEAD_AT, joint=0.08)
        r.pivot(M + " Arm", M + " Rider", ARM_AT, rot=(-10, 0, 0), joint=0.07)
        r.pivot(M + " Chain", M + " Arm", CHAIN_AT)
        for s, side in ((-1, "L"), (1, "R")):
            r.pivot(M + " Eye " + side, M + " Head", EYE_C + V(EYE_SPACING * s, 0, 0))
        r.show("mouse_hover_%d_0" % kind, M + " Bike", name=M + " Bike")
        for z in (mud_bikes.front_z(kind), mud_bikes.REAR_Z):
            r.show("mouse_pod", M + " Bike", (0, mud_bikes.POD_H, z), name=M + " Pod %.2f" % z)
        r.show("mouse2_body_%d" % fur, M + " Rider", name=M + " Body")
        r.show("mouse2_tail", M + " Rider", TAIL_AT, name=M + " Tail")
        r.show("mouse2_head_%d" % fur, M + " Head", name=M + " Head")
        key = "mouse2_bandana_%d" % colour if it == "bandana" else "mouse2_" + it
        r.show(key, M + " Head", name=M + " Item")
        r.show("mouse2_arm_%d" % fur, M + " Arm", name=M + " Arm")
        r.show("mouse_chain", M + " Chain", name=M + " Chain")
        for side in ("L", "R"):
            r.show("mouse2_eye", M + " Eye " + side, name=M + " Eye " + side)
    return r


# ---------------------------------------------------------------------------------------------------- poses
def pose(arm=(-10, 0, 0), head=(0, 0, 0), run=None):
    """BikerMouse.Animate: riding (rider on the bike), or thrown/running (the rider on the ground at `run` height, the
    bike gone)."""
    out = {}
    for m in range(3):
        M = "M%d" % m
        out[M + " Arm"] = {"rot": arm}
        out[M + " Head"] = {"rot": head}
        if run is not None:
            out[M + " Rider"] = {"pos": (0, run, 0)}
            out[M + " Bike"] = {"pos": (0, 0, 40)}
    return out


def poses():
    P = {"ride": pose()}
    for yaw in (-70, 70):
        for pitch in (-25, 25):
            P["ride look %d %d" % (yaw, pitch)] = pose(head=(pitch, yaw, 0))
    for spin in range(0, 360, 45):  # the twirl: -160, spinning round (900 deg/s), while he watches the player
        P["twirl %d" % spin] = pose(arm=(-160, spin, 0))
        for yaw in (-70, 70):
            P["twirl %d look %d" % (spin, yaw)] = pose(arm=(-160, spin, 0), head=(-25, yaw, 0))
    for a in (-180, -150, -120):  # running after the bike shaking his fist
        P["run fist %d" % a] = pose(arm=(a, 0, 0), run=0.0)
        P["run fist %d look" % a] = pose(arm=(a, 0, 0), head=(-25, 70, 0), run=0.08)
    P["thrown"] = pose(arm=(-75, 0, 0), run=0.0)   # 12-06: the arm flung forward (was -10: the chain went into the ground)
    return P


IGNORE = []
EMBED = [("M%d Eye %s" % (m, s), "M%d Head" % m) for m in range(3) for s in ("L", "R")]
GAPS = []
for _m in range(3):
    GAPS += [("M%d Arm" % _m, ["M%d Body" % _m], "M%d Rider" % _m, [(0.08, 0.3, 0.02)]),
             ("M%d Head" % _m, ["M%d Body" % _m], "M%d Rider" % _m, [(0, 0.36, 0.05)])]


def shots():
    return [("01_gang", "ride", (2.6, 1.9, 4.2), (0, 0.8, 0)),
            ("02_twirl", "twirl 90", (1.8, 1.6, 2.0), (1.6, 0.95, 0)),
            ("03_face", "ride", (0.35, 1.15, 1.1), (0, 1.0, 0)),
            ("04_run", "run fist -150", (1.6, 1.0, 2.2), (-1.6, 0.35, 0))]
