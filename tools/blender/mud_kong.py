# Kart Kong (KartKong.cs) in Blender, for mudlands_characters.py (12-05 batch 3, the Mudlands look rules from Silt).
# A huge alien gorilla, made a creature (Christian, batch 3: "too cartoonish, too much clothing: primal, less human"):
# one heavy barrel of a torso with the shoulders built in and a shaggy mane of faceted fur shards round the shoulders,
# a shaggy fringe over the rump, a low head under a bony brow ridge with small dark bead eyes set deep, tusks, thick
# arms with shaggy wrists and huge bare knuckle fists with bone claws, short legs, clawed feet. His one piece of clothing
# is his little racing helmet (goggles on the brim). His one glowing feature is the violet tips of his bone spines
# (glow 1.2). The scarf, belt, medal plate, glove backs and cuffs are gone; the scarf tail is gone from the code.
# Pivots and keys are KartKong.BuildModel's (12-05 batch 3 moves: the eyes, brows; see the C#). Face parts are Blender
# meshes now too: kong4_eye (a dark faceted bead), kong3_brow (a faceted fur ridge), kong3_mouth (a dark slot).
# The kart is mud_kart.py (KongKart.fbx); its seat, sides, column and steering ring are checked here as ghosts.
# Still code meshes: the banana, stars, the rage mark, roar waves.
import math
from mudkit import Rig, V, euler, look_rot, bone, biped
import mud_kart

PALETTE = {  # sRGB, as in the C#: (colour, glow)
    "Fur": ((0.31, 0.22, 0.38), 0), "FurDark": ((0.2, 0.14, 0.25), 0), "Skin": ((0.6, 0.53, 0.6), 0),
    "ChestSkin": ((0.42, 0.34, 0.45), 0), "HandSkin": ((0.26, 0.2, 0.29), 0), "Nail": ((0.86, 0.8, 0.66), 0),
    "RageSkin": ((0.9, 0.42, 0.62), 0), "Snarl": ((0.5, 0.14, 0.3), 0), "Nostril": ((0.16, 0.07, 0.18), 0),
    "Ivory": ((0.9, 0.85, 0.72), 0), "BoneDark": ((0.66, 0.58, 0.46), 0), "SpineGlow": ((0.78, 0.45, 1.0), 1.2),
    "Eye": ((0.07, 0.05, 0.08), 0), "MouthDark": ((0.17, 0.06, 0.15), 0),
    "KartRed": ((0.6, 0.22, 0.14), 0), "Leather": ((0.36, 0.24, 0.15), 0), "Chrome": ((0.78, 0.8, 0.83), 0),
    "Lens": ((0.5, 0.95, 0.85), 0), "Black": ((0.06, 0.06, 0.07), 0), "White": ((0.95, 0.94, 0.9), 0),
    "Metal": ((0.55, 0.57, 0.6), 0), "DarkMetal": ((0.2, 0.21, 0.23), 0), "MotorBlue": ((0.25, 0.6, 0.9), 0),
    "MotorGlow": ((0.3, 0.9, 1.0), 1.5),
}
for _k, _v in mud_kart.PALETTE.items():  # the kart ghosts' colours (previews only)
    PALETTE.setdefault(_k, _v)

UPPER, FORE, THIGH, SHIN, ANKLE, KNUCKLE = 0.92, 0.88, 0.5, 0.45, 0.12, 0.44
# 12-05 b3 moved: the neck up and forward (was (0, 1.32, 0.3)), so his jaw clears his chest when he looks round
SPINE_AT, NECK = (0, 0.3, 0), (0, 1.38, 0.42)
SHOULDER, HIP = (0.98, 1.0, 0), (0.4, -0.18, 0.05)
WHEEL_AT, WHEEL_R, WHEEL_TILT, HORN = mud_kart.WHEEL_AT, mud_kart.WHEEL_R, mud_kart.WHEEL_TILT, mud_kart.HORN
EYE = (0.155, 0.12, 0.45)           # 12-05 b3 moved from (0.15, 0.13, 0.47): a bead set into the face under the ridge
BROW = (0.15, 0.27, 0.47)           # 12-05 b3 moved from (0.15, 0.27, 0.53): on the brow ridge, not in front of it
MOUTH = (0, -0.27, 0.6)
BACK_SPINES = [((0, 1.4, -0.36), (0, 0.8, -0.6), 0.6), ((0, 1.22, -0.54), (0, 0.6, -0.8), 0.72),
               ((0, 1.0, -0.64), (0, 0.45, -0.9), 0.6), ((-0.58, 0.92, -0.56), (-0.42, 0.55, -0.75), 0.62),
               ((0.58, 0.92, -0.56), (0.42, 0.55, -0.75), 0.62)]
# 12-05 b3: the back crest spine stands up more and is shorter (was (0, 0.6, -0.4), (0, 0.75, -1), 0.5): it stays
# off his back spines and mane when he throws his head back
CREST = [((0, 0.66, -0.1), (0, 1, -0.4), 0.55), ((0, 0.62, -0.32), (0, 1, -0.55), 0.44)]


def spine_rest(d):
    """KartKong.AddSpine: +Y up the spine, +Z toward the front."""
    d = V(d).normalized()
    front = V(0, 0, 1) - d * d.z
    if front.length_squared < 1e-4:
        front = V(0, 1, 0) - d * d.y
    return look_rot(front, d)


def loft(p, centres, sizes, up, n, key, power=2.4, label="loft"):
    """MeshKit.Loft: rings across the path, full sizes (width, depth/height)."""
    return p.path(centres, [(w / 2, h / 2) for w, h in sizes], n, key, power=power, up=up, label=label)


def shard(p, base, direction, length, radius, key="FurDark", label="shard"):
    """A faceted fur shard (a 4-sided cone) from base along direction: the rugged outline."""
    d = V(direction).normalized()
    return p.prism(V(base), d.to_track_quat('Y', 'Z').to_matrix(), radius, 0.0, length, 4, key, twist=0.785, label=label)


def build():
    r = Rig("Kong", PALETTE)
    r.pivot("Visual", "Root", (0, 0, 0))
    r.pivot("Body", "Visual", (0, 0.92, -0.42))
    r.pivot("Spine", "Body", SPINE_AT, joint=(0.95, (0, 0.2, 0)))  # the waist: belly and chest overlap here
    r.pivot("Head", "Spine", NECK, joint=(0.66, (0, -0.1, -0.12)))  # no neck: the skull sits in the shoulders
    for s, side in ((-1, "L"), (1, "R")):
        r.pivot("Arm " + side, "Spine", (SHOULDER[0] * s, SHOULDER[1], SHOULDER[2]), joint=0.62)
        r.pivot("Elbow " + side, "Arm " + side, (0, -UPPER, 0), joint=0.4)
        r.pivot("Hand " + side, "Elbow " + side, (0, -FORE, 0), joint=0.36)
        r.pivot("Leg " + side, "Body", (HIP[0] * s, HIP[1], HIP[2]), joint=0.5)
        r.pivot("Knee " + side, "Leg " + side, (0, -THIGH, 0), joint=0.34)
        r.pivot("Foot " + side, "Knee " + side, (0, -SHIN, 0), joint=0.26)
        r.pivot("Eye " + side, "Head", (EYE[0] * s, EYE[1], EYE[2]))
        r.pivot("Brow " + side, "Head", (BROW[0] * s, BROW[1], BROW[2]), rot=(0, 0, 8 * s))
    r.pivot("Mouth", "Head", MOUTH, rot=(-12, 0, 0), scale=(1, 0.6, 1))
    for i, (root, d, length) in enumerate(BACK_SPINES):
        r.pivot("Back Spine %d" % i, "Spine", root, rot=spine_rest(d), scale=(length,) * 3, joint=0.14)
    for i, (root, d, length) in enumerate(CREST):
        r.pivot("Crest Spine %d" % i, "Head", root, rot=spine_rest(d), scale=(length,) * 3, joint=0.12)

    hips(r.part("kong3_hips"))
    torso(r.part("kong3_torso"))
    motor(r.part("kong3_motor"))
    head(r.part("kong3_head"), False)
    head(r.part("kong3_head_rage"), True)
    helmet(r.part("kong3_helmet"))
    eye(r.part("kong4_eye"))
    brow(r.part("kong3_brow"))
    mouth(r.part("kong3_mouth"))
    upper(r.part("kong3_upper"))
    fore(r.part("kong3_fore"))
    hand(r.part("kong3_hand_l"), -1)
    hand(r.part("kong3_hand_r"), 1)
    thigh(r.part("kong3_thigh"))
    shin(r.part("kong3_shin"))
    foot(r.part("kong3_foot_l"), -1)
    foot(r.part("kong3_foot_r"), 1)
    spine(r.part("kong3_spine"))
    # the kart parts he meets (checked, not exported here: KongKart.fbx is mud_kart.py)
    mud_kart.add(r, ghost=True, keys={"kong3_kart_seat", "kong3_kart_side_l", "kong3_kart_side_r", "kong3_kart_column",
                                      "kong3_steering"})

    r.show("kong3_hips", "Body", name="Hips")
    r.show("kong3_torso", "Spine", name="Torso")
    r.show("kong3_motor", "Spine", (0, 0.72, -0.92), (0, 0, 90), name="Motor")
    r.show("kong3_head", "Head", name="Face")
    r.show("kong3_helmet", "Head", name="Helmet")
    r.show("kong3_mouth", "Mouth", name="Mouth")
    for side in ("L", "R"):
        r.show("kong4_eye", "Eye " + side, name="Eye " + side)
        r.show("kong3_brow", "Brow " + side, name="Brow " + side)
        r.show("kong3_upper", "Arm " + side, name="Upper " + side)
        r.show("kong3_fore", "Elbow " + side, name="Fore " + side)
        r.show("kong3_hand_" + side.lower(), "Hand " + side, name="Fist " + side)
        r.show("kong3_thigh", "Leg " + side, name="Thigh " + side)
        r.show("kong3_shin", "Knee " + side, name="Shin " + side)
        r.show("kong3_foot_" + side.lower(), "Foot " + side, name="Sole " + side)
    for i in range(len(BACK_SPINES)):
        r.show("kong3_spine", "Back Spine %d" % i, name="Back Spine %d" % i)
    for i in range(len(CREST)):
        r.show("kong3_spine", "Crest Spine %d" % i, name="Crest Spine %d" % i)
    return r


# ---------------------------------------------------------------------------------------------------- body
def hips(p):
    # One lofted lower body with the pot belly (a small skin patch), and a shaggy fringe of fur shards over the rump.
    def paint(band, i, rp):
        return "ChestSkin" if 1 <= band <= 2 and rp[1] > 0.7 and abs(rp[0]) < 0.45 else "Fur"
    loft(p, [(0, -0.42, 0), (0, -0.12, 0.03), (0, 0.25, 0.03), (0, 0.55, 0)],
         [(1.05, 0.9), (1.6, 1.4), (1.6, 1.4), (1.4, 1.2)], (0, 0, 1), 10, paint, power=2.2, label="hips")
    for a in (150, 180, 210):
        t = math.radians(a)
        shard(p, (math.sin(t) * 0.62, -0.1, math.cos(t) * 0.58), (math.sin(t) * 0.5, -1, math.cos(t) * 0.7), 0.36, 0.15,
              label="rump shard")


def torso(p):
    # One barrel of a chest up to the great shoulders (wider than the arm pivots, so the arms grow out of it), a small
    # skin patch on the chest, and the mane: big faceted fur shards round the shoulders and the back of the neck,
    # where the scarf was.
    def paint(band, i, rp):
        return "ChestSkin" if 1 <= band <= 2 and rp[1] > 0.65 and abs(rp[0]) < 0.42 else "Fur"
    # (12-05 b3: the top lower and further back, the flanks a little slimmer, so the head and the arms clear it)
    loft(p, [(0, -0.05, 0), (0, 0.35, 0.02), (0, 0.75, 0), (0, 1.08, -0.08), (0, 1.28, -0.1), (0, 1.38, -0.12)],
         [(1.5, 1.2), (1.85, 1.45), (1.98, 1.5), (2.1, 1.3), (1.25, 0.9), (0.5, 0.45)], (0, 0, 1), 10, paint,
         power=2.2, label="torso")
    for i in range(3, 8):
        a = i / 10 * math.pi * 2
        base = V(math.sin(a) * 0.7, 1.24, math.cos(a) * 0.55 - 0.05)
        shard(p, base, (math.sin(a), -0.45, math.cos(a) * 0.8), 0.38, 0.17, label="mane")
    for s in (-1, 1):  # two more down the flanks of the hump, clear of the arms
        shard(p, (0.62 * s, 1.0, -0.5), (0.5 * s, -0.5, -1), 0.34, 0.16, label="mane")


def motor(p):
    # The ship's auxiliary starter motor on his back (the stage's part), between his spines; its core glows like
    # Silt's gyro.
    p.prism((0, -0.35, 0), (0, 0, 0), 0.28, 0.28, 0.7, 6, "Metal", label="drum")
    p.prism((0, 0.35, 0), (0, 0, 0), 0.16, 0.1, 0.2, 6, "DarkMetal", label="cap")
    for i in range(2):
        p.prism((0, -0.2 + i * 0.3, 0), (0, 0, 0), 0.31, 0.31, 0.06, 6, "MotorBlue", label="band")
    p.ball((0, 0.1, 0.3), 0.07, "MotorGlow", subdiv=0, label="core")


def head(p, rage):
    # The lofted head (cranium to a flat face, a heavy bony brow ridge, muzzle to a flat nose pad, a lower jaw the
    # tusks come up out of), with dark sockets the bead eyes sit in, small ears and shaggy cheek shards; rage: flushed
    # skin, the brow lower and forward, flared nostrils, snarl lines.
    skin = "RageSkin" if rage else "Skin"

    def cranium(band, i, rp):
        return skin if band == 5 or (band >= 4 and rp[1] < 0.55) else "Fur"
    loft(p, [(0, 0.15, -0.44), (0, 0.17, -0.34), (0, 0.15, -0.14), (0, 0.12, 0.12), (0, 0.12, 0.34), (0, 0.13, 0.44)],
         [(0.4, 0.4), (0.86, 0.8), (1.1, 1.0), (1.08, 0.98), (0.86, 0.7), (0.6, 0.46)], (0, 1, 0), 8, cranium,
         label="cranium")
    dy, dz = (-0.02, 0.02) if rage else (0, 0)
    loft(p, [(-0.48, 0.2 + dy, 0.27), (-0.24, 0.26 + dy, 0.4 + dz), (0, 0.24 + dy, 0.43 + dz), (0.24, 0.26 + dy, 0.4 + dz),
             (0.48, 0.2 + dy, 0.27)], [(0.12, 0.1), (0.2, 0.16), (0.2, 0.15), (0.2, 0.16), (0.12, 0.1)], (0, 1, 0), 6,
         "BoneDark", power=2.0, label="brow ridge")
    for s in (-1, 1):  # the dark sockets under the ridge
        p.ball((EYE[0] * s, EYE[1] + 0.01, EYE[2] - 0.035), (0.1, 0.075, 0.05), "FurDark", subdiv=0, label="socket")

    def muzzle(band, i, rp):
        return "Fur" if band == 0 and rp[1] > 0.4 else skin
    loft(p, [(0, -0.1, 0.12), (0, -0.08, 0.4), (0, -0.09, 0.58), (0, -0.08, 0.7), (0, -0.08, 0.76)],
         [(0.78, 0.52), (0.8, 0.36), (0.66, 0.3), (0.48, 0.24), (0.3, 0.16)], (0, 1, 0), 8, muzzle, power=2.6, label="muzzle")
    loft(p, [(0, -0.28, 0.16), (0, -0.33, 0.4), (0, -0.35, 0.54), (0, -0.36, 0.6)],
         [(0.66, 0.28), (0.66, 0.24), (0.56, 0.18), (0.4, 0.12)], (0, 1, 0), 8, skin, label="jaw")
    for x in (-0.07, 0.07):
        p.ball((x, -0.075, 0.758), (0.026, 0.05 if rage else 0.042, 0.02), "Nostril", rot=(0, 0, x * 300), subdiv=0,
               label="nostril")
    for s in (-1, 1):
        loft(p, [(0.5 * s, 0.16, -0.06), (0.55 * s, 0.2, -0.15), (0.58 * s, 0.25, -0.26)],
             [(0.07, 0.16), (0.06, 0.11), (0.01, 0.02)], (0, 1, 0), 4, skin, power=2.0, label="ear")
        if rage:
            p.box((s * 0.12, 0.06, 0.6), (0.025, 0.02, 0.13), "Snarl", rot=(0, s * -28, 0), label="snarl")
        p.rod((0.25 * s, -0.33, 0.5), (0.34 * s, -0.1, 0.65), 0.06, 5, "Ivory", r_end=0.042, label="tusk")
        p.rod((0.34 * s, -0.1, 0.65), (0.33 * s, 0.12, 0.58), 0.042, 5, "Ivory", r_end=0.012, label="tusk tip")


def helmet(p):
    # His one piece of clothing: a racing helmet pushed back on his head (much too small), goggles on the brim.
    tip = (-20, 0, 0)
    p.ball((0, 0.52, -0.22), (0.34, 0.23, 0.34), "KartRed", rot=tip, label="shell")
    p.box((0.12, 0.6, -0.14), (0.08, 0.17, 0.4), "White", rot=tip, label="stripe")
    p.box((0, 0.56, 0.08), (0.42, 0.04, 0.14), "Black", rot=(-35, 0, 0), label="visor")
    for s in (-1, 1):
        p.rod((0.33 * s, 0.43, -0.05), (0.2 * s, 0.5, 0.22), 0.03, 4, "Leather", label="strap")
        p.prism((0.12 * s, 0.5, 0.23), (-60, 0, 0), 0.09, 0.09, 0.045, 6, "Chrome", label="goggle rim")
        p.prism((0.12 * s, 0.52, 0.24), (-60, 0, 0), 0.07, 0.07, 0.04, 6, "Lens", label="goggle lens")


def eye(p):
    # A small dark faceted bead (the cave bosses' eyes), half set into the socket.
    p.ball((0, 0, 0), (0.058, 0.05, 0.045), "Eye", subdiv=0, label="bead")


def brow(p):
    # A faceted ridge of dark fur on the bony brow (BossFace tilts and lifts it).
    p.ball((0, 0, 0), (0.13, 0.04, 0.055), "FurDark", subdiv=0, label="brow")


def mouth(p):
    # A dark slot at the front of the jaw (BossFace opens it by stretching its height).
    p.ball((0, 0, 0), (0.2, 0.08, 0.055), "MouthDark", subdiv=0, label="slot")


def upper(p):
    loft(p, [(0, 0.22, 0), (0, 0, 0), (0, -0.4, 0), (0, -0.75, 0), (0, -UPPER - 0.06, 0)],
         [(0.5, 0.45), (0.82, 0.78), (0.74, 0.66), (0.58, 0.52), (0.5, 0.46)], (0, 0, 1), 8, "Fur", power=2.2,
         label="upper arm")


def fore(p):
    # Gorilla forearms (thicker at the wrist) ending in a shaggy ring of dark fur where the glove cuff was.
    loft(p, [(0, 0.12, 0), (0, -0.15, 0), (0, -0.55, 0), (0, -FORE + 0.04, 0)],
         [(0.44, 0.42), (0.56, 0.52), (0.62, 0.56), (0.6, 0.56)], (0, 0, 1), 8, "Fur", power=2.2, label="forearm")
    p.prism((0, -FORE + 0.02, 0), (0, 0, 0), 0.29, 0.31, 0.12, 7, "FurDark", twist=0.2, label="wrist fur")


def hand(p, side):
    # A huge bare knuckle fist: three thick fingers with big bone claws, a thumb.
    p.ball((0, -0.2, 0.0), (0.29, 0.25, 0.24), "HandSkin", label="palm")
    for i in range(3):
        x = (i - 1) * 0.165
        p.ball((x, -0.355, 0.08), (0.1, 0.09, 0.13), "HandSkin", subdiv=0, label="finger")
        p.prism((x * 0.95, -0.33, 0.2), (62, 0, 0), 0.05, 0.0, 0.15, 4, "Nail", twist=0.785, label="claw")
    p.ball((-0.22 * side, -0.26, 0.15), (0.09, 0.13, 0.09), "HandSkin", rot=(0, 0, 25 * side), subdiv=0, label="thumb")
    p.prism((-0.27 * side, -0.33, 0.21), (55, 0, 30 * side), 0.035, 0.0, 0.1, 4, "Nail", twist=0.785, label="thumb claw")


def thigh(p):
    loft(p, [(0, 0.2, 0), (0, 0, 0), (0, -0.3, 0), (0, -THIGH - 0.05, 0)],
         [(0.45, 0.45), (0.64, 0.62), (0.56, 0.54), (0.44, 0.44)], (0, 0, 1), 8, "Fur", power=2.2, label="thigh")


def shin(p):
    loft(p, [(0, 0.12, 0), (0, -0.18, 0), (0, -SHIN + 0.03, 0)],
         [(0.42, 0.42), (0.46, 0.44), (0.28, 0.28)], (0, 0, 1), 8, "Fur", power=2.2, label="shin")


def foot(p, side):
    # Toes along +Z, sole at y = -Ankle, the big grabbing toe to the inside; every toe clawed.
    p.ball((0, -0.06, 0.08), (0.2, 0.08, 0.3), "HandSkin", label="foot")
    for i in range(3):
        x = (i - 0.8) * 0.11 * -side
        p.ball((x, -0.08, 0.36), (0.065, 0.055, 0.085), "HandSkin", subdiv=0, label="toe")
        p.prism((x, -0.09, 0.43), (85, 0, 0), 0.035, 0.0, 0.1, 4, "Nail", twist=0.785, label="toe claw")
    p.ball((-0.2 * side, -0.08, 0.24), (0.065, 0.055, 0.1), "HandSkin", rot=(0, -35 * side, 0), subdiv=0, label="big toe")


def spine(p):
    # One spine, 1 m long (each pivot scales it): a fleshy collar, a bent faceted bone, the violet-glowing tip.
    p.ball((0, 0, 0), (0.17, 0.08, 0.17), "FurDark", subdiv=0, label="collar")
    p.rod((0, -0.05, 0), (0, 0.45, -0.05), 0.12, 5, "Ivory", r_end=0.08, label="shaft")
    p.rod((0, 0.45, -0.05), (0, 0.84, -0.17), 0.08, 5, "Ivory", r_end=0.036, label="shaft 2")
    p.prism((0, 0.84, -0.17), (-14, 0, 0), 0.036, 0.0, 0.16, 5, "SpineGlow", label="tip")


# ---------------------------------------------------------------------------------------------------- poses
NAMES = {"body": "Body", "spine": "Spine", "head": "Head",
         "legL": ("Leg L", "Knee L", "Foot L"), "legR": ("Leg R", "Knee R", "Foot R"),
         "armL": ("Arm L", "Elbow L", "Hand L"), "armR": ("Arm R", "Elbow R", "Hand R")}
ELBOW_POLE = (2.0, 0.0, -0.1)   # 12-05 b3: elbows out to the sides (was (0.85, -0.2, -0.5)), clear of his chest


def knee_pole(hip, s):   # KartKong.Apply
    return hip @ V(0, 0.2, 1) + hip @ V(0.45 * s, 0, 0)


def elbow_pole(chest, s):
    return chest @ V(ELBOW_POLE[0] * s, ELBOW_POLE[1], ELBOW_POLE[2])


def knuckle(side):
    return bone(V(0, -1, 0.1), V(0.4 * side, 0, -1))


def knuckle_base():
    return {"Hip": (0, 1.05, -0.1), "HipRot": (15, 0, 0), "Spine": (25, 0, 0), "Head": (-35, 0, 0),
            "HandL": V(-0.92, KNUCKLE, 1.15), "HandR": V(0.92, KNUCKLE, 1.15), "HandLRot": knuckle(-1), "HandRRot": knuckle(1),
            "FootL": V(-0.38, ANKLE, -0.2), "FootR": V(0.38, ANKLE, -0.2), "FootLRot": (0, -14, 0), "FootRRot": (0, 14, 0)}


STAND_SPINE, STAND_HEAD = 10, -16   # 12-05 b3: hunched (was -2, -6)


def stand():
    return {"Hip": (0, 1.1, 0), "HipRot": (0, 0, 0), "Spine": (STAND_SPINE, 0, 0), "Head": (STAND_HEAD, 0, 0),
            "HandL": V(-1.18, 1.0, 0.3), "HandR": V(1.18, 1.0, 0.3), "HandLRot": bone(V(0, -1, 0), V(1, 0, 0)),
            "HandRRot": bone(V(0, -1, 0), V(-1, 0, 0)), "FootL": V(-0.44, ANKLE, 0.05), "FootR": V(0.44, ANKLE, 0.05),
            "FootLRot": (0, -18, 0), "FootRRot": (0, 18, 0)}


BEAT_ROT = (bone(V(0.8, -0.2, -0.7), V(0, -1, 0)), bone(V(-0.8, -0.2, -0.7), V(0, -1, 0)))
KART_HANDS = (V(-0.1, 0.2, -0.1), V(0.1, 0.2, -0.1))   # 12-05 b3: a wider grip (x was 0.05)
KART_SPINE = 16


STEER_TURN = 20   # 12-05 b3: the wheel turns 20 degrees at full lock (was 100), his chest turns with it (spine yaw
                  # +20 * steer, was -10 * steer), so the arms don't cross his chest


def kart(steer=0.0):
    wheel = WHEEL_TILT @ euler((0, 0, -steer * STEER_TURN))
    rimL, rimR = WHEEL_AT + wheel @ V(-WHEEL_R, 0, 0), WHEEL_AT + wheel @ V(WHEEL_R, 0, 0)
    return {"Hip": (0, 0.92, -0.42), "HipRot": (-8, 0, -steer * 7), "Spine": (KART_SPINE, steer * 20, steer * 6),
            "Head": (-14, steer * 18, -steer * 6), "HandL": rimL + KART_HANDS[0], "HandR": rimR + KART_HANDS[1],
            "HandLRot": bone((WHEEL_AT - rimL) * 0.5 + V(0, -1, 0), V(0, 0, 1)),
            "HandRRot": bone((WHEEL_AT - rimR) * 0.5 + V(0, -1, 0), V(0, 0, 1)),
            "FootL": V(-0.32, 0.3, 0.22), "FootR": V(0.32, 0.3, 0.22), "FootLRot": (-25, -12, 0), "FootRRot": (-25, 12, 0),
            "_steer": steer}


def step(ph, stride, lift, swing=0.38):
    if ph < swing:
        k = ph / swing
        sm = k * k * (3 - 2 * k)
        return (-stride * 0.5 + stride * sm, math.sin(k * math.pi) * lift)
    return (stride * 0.5 - stride * (ph - swing) / (1 - swing), 0.0)


def gait(phase, gallop):
    p = knuckle_base()
    if gallop:
        p.update({"Hip": (0, 1.1, -0.25), "HipRot": (25, 0, 0), "Spine": (28, 0, 0)})
        p["HandL"], p["HandR"] = V(p["HandL"].x, p["HandL"].y, 1.45), V(p["HandR"].x, p["HandR"].y, 1.45)
    offsets = (0, 0.08, 0.5, 0.58) if gallop else (0, 0.5, 0.75, 0.25)
    hs, fs, hl, fl = (1.5, 1.3, 0.45, 0.3) if gallop else (0.75, 0.6, 0.22, 0.14)
    for i, key in enumerate(("HandL", "HandR", "FootL", "FootR")):
        z, y = step((phase + offsets[i]) % 1, hs if i < 2 else fs, hl if i < 2 else fl)
        p[key] = V(p[key]) + V(0, y, z)
        if i >= 2:  # 12-05 b3: a swinging foot points its toes down, as far as its lift allows (the toe tip stays up)
            p[key + "Rot"] = euler(p[key + "Rot"]) @ euler((math.degrees(math.asin(min(1.0, y / 0.5))), 0, 0))
    c, s2 = math.cos(phase * 2 * math.pi), abs(math.sin(phase * 4 * math.pi))
    if gallop:
        rock = math.sin(phase * 2 * math.pi)
        p["Hip"] = V(p["Hip"]) + V(0, 0.12 * rock, 0)
        p["Spine"], p["Head"] = (28 + 10 * rock, 0, 0), (-42 - 8 * rock, 0, 0)
    else:
        p["Hip"] = V(p["Hip"]) + V(0.04 * c, -0.05 * s2, 0)
        p["HipRot"], p["Spine"] = (15, 6 * c, 4 * c), (25 + 3 * s2, -10 * c, -5 * c)
        p["Head"] = (-35 + 4 * s2, 8 * c, 3 * c)
    return p


def spine_point(p, local):
    return V(p["Hip"]) + euler(p["HipRot"]) @ (V(SPINE_AT) + euler(p["Spine"]) @ V(local))


# 12-05 b3 swipe: the wind-up hand further out and back, its fingers along the forearm (was (1.35, 2.3, -0.6), fingers
# straight back: the elbow folded flat); at the end of the swipe the planted left fist sits further left (was (-0.85,
# knuckle, 1.25)) and the twist is 30 (was 42), so his left arm stays out of his chest.
SWIPE_COCK = V(1.85, 2.2, -0.75)
SWIPE_COCK_ROT = bone(V(0.4, -1, -0.6), V(-1, 0, 0))
SWIPE_END_LEFT, SWIPE_END_TWIST = V(-1.55, KNUCKLE, 0.55), -30
TYRE_RAIN = (V(-0.95, 1.7, 0.8), V(0.62, 3.3, 0.3))   # 12-05 b3: was (-0.62, 1.55, 0.65), (0.42, 3.35, 0.35)
LYING_HANDS = (V(-1.5, 0.45, -0.6), V(1.5, 0.45, -0.6))
# 12-05 b3 lying: the fists turned along the arms (was fingers straight out, the wrists bent back), the kicking feet higher
# (C# LyingPose: y 1.1 + 0.15 kick, z 0.95 + 0.1 kick; was 1.0, 0.85), so the knees don't fold flat
LYING_ROT = (bone(V(-0.6, 0, 0.8), V(0, 1, 0)), bone(V(0.6, 0, 0.8), V(0, 1, 0)))
LOOK_PITCH = (-50, -5)   # 12-05 b3: LookTurn pitch -50..-5 (was -50..30) and yaw +-35 (was 55): the jaw stays out of his chest
LOOK_YAW = 35


def face(mood):
    looks = {  # BossFace.For: brow angle, raise, asym, eye open, mouth open, wide, tilt
        "Furious": (32, -0.6, 0, 1.15, 0.95, 1.3, 0), "Shock": (-10, 1, 0, 1.4, 1, 0.7, 0),
        "Laugh": (-12, 0.6, 0, 0.35, 0.9, 1.3, 0), "Smug": (6, 0.1, 0.9, 0.65, 0.08, 1.15, 12),
    }
    angle, raise_, asym, eye_open, open_, wide, tilt = looks[mood]
    travel = 0.05
    out = {"Brow L": {"move": (0, travel * (raise_ + asym), 0), "turn": (0, 0, -angle + asym * 10)},
           "Brow R": {"move": (0, travel * raise_, 0), "turn": (0, 0, angle)},
           "Mouth": {"scale": (wide, 0.6 * (0.3 + 2.1 * open_), 1), "turn": (0, 0, tilt)}}
    for s in ("L", "R"):
        out["Eye " + s] = {"scale": (1, eye_open, 1), "turn": (20 if mood == "Shock" else 0, 28 if s == "L" else -28, 0)}
    return out


def code_poses():
    P = {}
    for s, nm in ((0, "kart"), (-1, "kart L"), (1, "kart R")):
        P[nm] = kart(s)
    g = kart()
    P["wave"] = dict(g, HandR=V(1.2, 3.0, 0.35), HandRRot=bone(V(0, 1, 0), V(0, 0, 1)), Head=(-14, 20, 8))
    P["thumbs up"] = dict(g, HandR=V(0.8, 2.3, 1.0), HandRRot=bone(V(0, 0, 1), V(-1, 0, 0)), Head=(-10, 10, -8))
    P["fist pump"] = dict(g, HandR=V(0.65, 3.45, 0.25), HandRRot=bone(V(0, 1, 0), V(0, 0, -1)), Head=(-25, 0, 0))
    P["honk"] = dict(g, HandR=HORN + V(0.05, 0.22, -0.08), HandRRot=bone(V(0, -1, 0.3), V(-1, 0, 0)), Head=(0, 25, 0))
    P["vroom"] = dict(g, Spine=(34, 0, 0), Head=(-32, 0, 0))
    P["knuckle"] = knuckle_base()
    for ph in (0, 0.25, 0.5, 0.75):
        P["walk %.2f" % ph] = gait(ph, False)
    for ph in (0, 0.1, 0.25, 0.4, 0.5, 0.6, 0.75, 0.9):
        P["gallop %.2f" % ph] = gait(ph, True)
    P["stand"] = stand()
    for pull, nm in ((0, "beat in"), (1, "beat out")):
        p = dict(stand(), Spine=(-10, 0, 0), Head=(-28, 0, 0), Hip=(0, 1.12, 0))
        chest = spine_point(p, (0, 0.85, 0.75))
        # 12-05 b3: the fists further apart (x 0.4, was 0.3) and turned along the forearms (were fingers straight back)
        p.update(HandL=chest + V(-0.4, 0, 0.4 + 0.32 * (1 - pull)), HandR=chest + V(0.4, 0, 0.4 + 0.32 * pull),
                 HandLRot=BEAT_ROT[0], HandRRot=BEAT_ROT[1])
        P[nm] = p
    up = bone(V(0, 1, 0.3), V(0, 0, 1))
    P["tyre rain"] = dict(stand(), HandR=TYRE_RAIN[1], HandL=TYRE_RAIN[0], HandRRot=up, HandLRot=up,
                          Spine=(-14, -8, 0), Head=(-30, 0, 0))
    end = V(-1.0, 1.3, 1.6)
    for nm, hand_at, twist, rot, left in (("swipe cock", SWIPE_COCK, 38, SWIPE_COCK_ROT, V(-0.85, KNUCKLE, 1.25)),
                                          ("swipe through", V(0.6, 1.75, 2.25) * 0.5 + (SWIPE_COCK + end) * 0.25, -2,
                                           bone(V(0, 0, 0.3), V(0, 0, 1)), V(-0.85, KNUCKLE, 1.25)),
                                          ("swipe end", end, SWIPE_END_TWIST, bone(V(-1, 0, 0), V(0, 0, 1)), SWIPE_END_LEFT)):
        P[nm] = dict(knuckle_base(), HandR=hand_at, HandRRot=rot, Spine=(15, twist, -twist * 0.15), HipRot=(15, twist * 0.4, 0),
                     Head=(-30, -twist * 0.6, 0), HandL=left)
    up = bone(V(0, 1, 0), V(0, 0, 1))
    P["pound up"] = dict(stand(), Spine=(-14, 0, 0), Head=(-20, 0, 0), HandL=V(-0.55, 3.45, 0.15), HandR=V(0.55, 3.45, 0.15),
                         HandLRot=up, HandRRot=up)
    # 12-05 b3: hips higher (0.88, was 0.8) and the feet further forward (z 0.2, was -0.1): a crouch, not a kneel on his toes
    P["pound slam"] = dict(knuckle_base(), Hip=(0, 0.88, 0.1), HipRot=(28, 0, 0), Spine=(45, 0, 0),
                           HandL=V(-0.5, KNUCKLE - 0.05, 1.55), HandR=V(0.5, KNUCKLE - 0.05, 1.55),
                           FootL=V(-0.5, ANKLE, 0.2), FootR=V(0.5, ANKLE, 0.2))
    # 12-05 b3: the sitting feet 8 cm higher (ankle + 0.1, was + 0.02), so the upturned heels stay out of the ground
    P["sit"] = {"Hip": (0, 0.66, -0.15), "HipRot": (-20, 0, 0), "Spine": (14, 0, 0), "Head": (-12, 0, 0),
                "HandL": V(-0.72, 0.95, 0.65), "HandR": V(0.72, 0.95, 0.65), "HandLRot": bone(V(0, -1, 1), V(1, 0, 0)),
                "HandRRot": bone(V(0, -1, 1), V(-1, 0, 0)), "FootL": V(-0.62, ANKLE + 0.1, 0.78),
                "FootR": V(0.62, ANKLE + 0.1, 0.78), "FootLRot": (-55, -28, 0), "FootRRot": (-55, 28, 0)}
    P["lying"] = {"Hip": (0, 0.68, 0.1), "HipRot": (-82, 0, 0), "Spine": (4, 0, 0), "Head": (-15, 0, 15),
                  "HandL": LYING_HANDS[0], "HandR": LYING_HANDS[1], "HandLRot": LYING_ROT[0],
                  "HandRRot": LYING_ROT[1], "FootL": V(-0.42, 1.25, 1.05), "FootR": V(0.42, 0.95, 0.85),
                  "FootLRot": (-100, -10, 0), "FootRRot": (-100, 10, 0), "_air": True}
    # the head's look limits (LookTurn: yaw +-LOOK_YAW, pitch LOOK_PITCH) on the knuckle stance and in the kart
    lo, hi = LOOK_PITCH
    for yaw, pitch, nm in ((LOOK_YAW, lo, "look up L"), (-LOOK_YAW, hi, "look down R"), (LOOK_YAW, hi, "look down L")):
        P[nm] = dict(knuckle_base(), Head=(pitch, yaw, 0))
    P["kart look"] = dict(kart(), Head=(hi, -LOOK_YAW, 0))
    P["kart look up"] = dict(kart(-1), Head=(lo, LOOK_YAW, 0))
    for mood in ("Furious", "Shock", "Laugh", "Smug"):
        P["face " + mood] = dict(knuckle_base(), _face=face(mood))
    return P


def poses():
    out = {}
    for nm, P in code_poses().items():
        extra = {}
        if "_steer" in P:
            extra["Steering Wheel"] = {"rot": WHEEL_TILT @ euler((0, 0, -P["_steer"] * STEER_TURN))}
        extra.update(P.get("_face", {}))
        pose = biped(_rig(), P, NAMES, (UPPER, FORE, THIGH, SHIN), knee_pole, elbow_pole, extra)
        pose["_only"] = set(_rig().props) if "_steer" in P else set()
        if P.get("_air"):
            pose["_air"] = True
        out[nm] = pose
    return out


_RIG = []


def _rig():
    if not _RIG:
        _RIG.append(build())
    return _RIG[0]


# Pairs meant to touch: his seat, his grip on the wheel, and his belly against the back of the wheel (as in the code).
# The face parts sit half in the head.
IGNORE = [("Hips", "Kart:kart_seat"), ("Fist L", "Kart:steering"), ("Fist R", "Kart:steering"), ("Hips", "Kart:steering")]
EMBED = [("Eye L", "Face"), ("Eye R", "Face"), ("Brow L", "Face"), ("Brow R", "Face"), ("Mouth", "Face")]
GAPS = [("Upper L", ["Torso"], "Spine", [(0, 1.0, 0), (-0.4, 1.25, -0.2), (-0.3, 0.8, 0.3), (-0.4, 0.7, -0.3)]),
        ("Upper R", ["Torso"], "Spine", [(0, 1.0, 0), (0.4, 1.25, -0.2), (0.3, 0.8, 0.3), (0.4, 0.7, -0.3)]),
        ("Thigh L", ["Hips"], "Body", [(0, -0.1, 0), (-0.2, -0.3, 0.2)]),
        ("Thigh R", ["Hips"], "Body", [(0, -0.1, 0), (0.2, -0.3, 0.2)]),
        ("Face", ["Torso"], "Spine", [(0, 1.15, 0.1)]), ("Torso", ["Hips"], "Body", [(0, 0.0, 0)])]


def shots():
    return [("01_kart", "kart", (3.6, 2.6, 5.2), (0, 1.3, 0)), ("02_knuckle", "knuckle", (4.2, 2.4, 5.0), (0, 1.4, 0)),
            ("03_face", "knuckle", (1.2, 2.6, 3.2), (0, 2.2, 0.9))]
