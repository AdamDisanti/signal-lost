# Clutch McCheddar (ClutchMcCheddar.cs) in Blender, for mudlands_characters.py (12-05 batch 3, the Mudlands look rules
# from Silt). Made a creature (Christian, batch 3: "too cartoonish, too much clothing: primal, less human"): a lean,
# heavy-shouldered moss-green swamp rat with a ridge of bone spikes down his back, shaggy shoulders, big clawed paws
# and long clawed hind feet, buck teeth, big ears, a long pink tail with a bony tip. His one piece of clothing is the red
# bandana with an antenna up through each side. His one glowing feature is the pair of antenna bulbs (glow 1.2).
# The jacket, shirt, jeans, belt and buckle, boots, gloves, the belt chain and the earring are gone. (His aviators
# and toothpick stay: they're props of his intro and the camp trophy, not clothes.)
# Pivots and keys are ClutchMcCheddar.BuildModel's (no pivot moved). Face parts are Blender meshes now too: clutch4_eye
# (a dark bead), clutch2_brow, clutch2_mouth (a dark slot). The hovercycle is mud_bikes.py (Hoverbikes.fbx); its seat,
# tank, pegs and bars are checked here as ghosts. Still code meshes: the aviators, the toothpick, the whip chain.
import math
from mudkit import Rig, V, euler, look_rot, bone, biped
import mud_bikes

PALETTE = {  # sRGB, as in the C#: (colour, glow)
    # 12-05 b3.1: darker, mossier fur (was (0.38, 0.5, 0.42): it read as bare skin) with a near-black stripe down his back
    "Fur": ((0.29, 0.38, 0.28), 0), "FurLight": ((0.55, 0.6, 0.47), 0), "FurDark": ((0.15, 0.2, 0.16), 0),
    "Pink": ((0.66, 0.42, 0.58), 0), "PinkDark": ((0.46, 0.26, 0.44), 0), "Glow": ((0.55, 1.0, 0.78), 1.2),
    "Bandana": ((0.62, 0.2, 0.15), 0), "White": ((0.95, 0.94, 0.9), 0), "Black": ((0.06, 0.06, 0.07), 0),
    "Claw": ((0.86, 0.8, 0.66), 0), "Bone": ((0.84, 0.79, 0.66), 0), "Eye": ((0.05, 0.05, 0.06), 0),
    "MouthDark": ((0.16, 0.08, 0.1), 0),
}
for _k, _v in mud_bikes.PALETTE.items():  # the bike ghosts' colours (previews only)
    PALETTE.setdefault(_k, _v)

# 12-06 rat pass: longer arms (0.46 + 0.48, were 0.42 + 0.42) and a heels-up rat foot (ankle 0.16 up, was 0.1)
UPPER, FORE, THIGH, SHIN, ANKLE, STAND = 0.46, 0.48, 0.44, 0.43, 0.16, 0.93
# 12-05 b3 moved: the neck up and forward (was (0, 0.6, 0.03)), so his head turns clear of his heavy shoulders
SPINE_AT, NECK, SHOULDER, HIP = (0, 0.1, -0.02), (0, 0.64, 0.06), (0.27, 0.5, 0), (0.14, -0.02, 0.02)
HIP_ON_SEAT = V(0, 0.99, -0.22)
STEER_HEAD, PEG = V(0, 1.1, 0.78), V(0.3, 0.36, 0.36)
GRIP = V(0.5, 0.59, -0.41)


def loft(p, centres, sizes, up, n, key, power=2.4, label="loft"):
    return p.path(centres, [(w / 2, h / 2) for w, h in sizes], n, key, power=power, up=up, label=label)


def build():
    r = Rig("Clutch", PALETTE)
    r.pivot("Visual", "Root", (0, 0, 0))
    r.pivot("Rider", "Visual", HIP_ON_SEAT)
    r.pivot("Spine", "Rider", SPINE_AT, joint=(0.3, (0, 0.04, 0)))
    r.pivot("Head", "Spine", NECK, joint=(0.2, (0, 0.06, -0.02)))
    for s, side in ((-1, "L"), (1, "R")):
        r.pivot("Ear " + side, "Head", (0.21 * s, 0.43, -0.04), rot=(-8, 0, -28 * s), joint=0.1)
        r.pivot("Antenna " + side, "Head", (0.09 * s, 0.45, 0.02), rot=(-12, 0, -14 * s), joint=0.05)
        r.pivot("Bandana Tail " + side, "Head", (0.07 * s, 0.34, -0.24), rot=(30, 15 * s, 10 * s), joint=0.06)
        r.pivot("Arm " + side, "Spine", (SHOULDER[0] * s, SHOULDER[1], SHOULDER[2]), joint=0.17)
        r.pivot("Elbow " + side, "Arm " + side, (0, -UPPER, 0), joint=0.13)
        r.pivot("Hand " + side, "Elbow " + side, (0, -FORE, 0), joint=0.1)
        r.pivot("Leg " + side, "Rider", (HIP[0] * s, HIP[1], HIP[2]), joint=0.17)
        r.pivot("Knee " + side, "Leg " + side, (0, -THIGH, 0), joint=0.13)
        r.pivot("Foot " + side, "Knee " + side, (0, -SHIN, 0), joint=0.11)
        r.pivot("Eye " + side, "Head", (0.1 * s, 0.25, 0.205))  # 12-05 b3: z was 0.24 (the code's white eyeballs)
        r.pivot("Brow " + side, "Head", (0.1 * s, 0.345, 0.25), rot=(0, 0, 6 * s))
    r.pivot("Mouth", "Head", (0.02, 0.015, 0.39), rot=(-35, 0, 0), scale=(1, 0.6, 1))
    parent, at = "Rider", (0, -0.02, -0.2)
    for i in range(4):
        r.pivot("Tail %d" % (i + 1), parent, at, rot=(10, 0, 0) if i == 0 else (-10, 0, 0), joint=0.11 if i == 0 else 0.07)
        parent, at = "Tail %d" % (i + 1), (0, 0, -0.27)

    hips(r.part("clutch2_hips"))
    torso(r.part("clutch2_torso"))
    head(r.part("clutch3_head"))
    for s, k in ((-1, "l"), (1, "r")):
        ear(r.part("clutch3_ear_" + k), s)
        antenna(r.part("clutch3_antenna_" + k), s)
        hand(r.part("clutch3_hand_" + k), s)
    r.part("clutch2_bandana_tail").box((0, -0.1, 0), (0.08, 0.22, 0.025), "Bandana", label="cloth")
    upper(r.part("clutch2_upper"))
    fore(r.part("clutch2_fore"))
    thigh(r.part("clutch2_thigh"))
    shin(r.part("clutch2_shin"))
    hind_foot(r.part("clutch2_boot"))
    eye(r.part("clutch4_eye"))
    r.part("clutch2_brow").ball((0, 0, 0), (0.07, 0.02, 0.025), "FurDark", subdiv=0, label="brow")
    r.part("clutch2_mouth").ball((0, 0, 0), (0.065, 0.025, 0.018), "MouthDark", subdiv=0, label="slot")
    mud_bikes.add_clutch(r, ghost=True, keys={"clutch3_body", "clutch3_tank", "clutch3_back", "clutch3_front"})
    radius = 0.075  # 12-06 rat pass: a thick rat's tail (was 0.045, tapering 0.78)
    for i in range(4):
        tail(r.part("clutch3_tail_%d" % i), radius, radius * 0.8, i == 3)
        radius *= 0.8

    r.show("clutch2_hips", "Rider", name="Hips")
    r.show("clutch2_torso", "Spine", name="Jacket")
    r.show("clutch2_mouth", "Mouth", name="Mouth")
    r.show("clutch3_head", "Head", name="Skull")
    for side in ("L", "R"):
        k = side.lower()
        r.show("clutch3_ear_" + k, "Ear " + side, name="Ear " + side)
        r.show("clutch3_antenna_" + k, "Antenna " + side, name="Stalk " + side)
        r.show("clutch2_bandana_tail", "Bandana Tail " + side, name="Bandana " + side)
        r.show("clutch2_upper", "Arm " + side, name="Sleeve " + side)
        r.show("clutch2_fore", "Elbow " + side, name="Forearm " + side)
        r.show("clutch3_hand_" + k, "Hand " + side, name="Glove " + side)
        r.show("clutch2_thigh", "Leg " + side, name="Thigh " + side)
        r.show("clutch2_shin", "Knee " + side, name="Shin " + side)
        r.show("clutch2_boot", "Foot " + side, name="Boot " + side)
        r.show("clutch4_eye", "Eye " + side, name="Eye " + side)
        r.show("clutch2_brow", "Brow " + side, name="Brow " + side)
    for i in range(4):
        r.show("clutch3_tail_%d" % i, "Tail %d" % (i + 1), name="Tail %d" % (i + 1))
    return r


# ---------------------------------------------------------------------------------------------------- body
def back(band, i, rp):
    """Ring paint for his body lofts: the dark stripe down his back, a pale belly at the front."""
    return "FurDark" if rp[1] < -0.55 else "Fur"


def tuft(p, base, direction, length=0.13, radius=0.05, key="FurDark", label="tuft"):
    """A faceted fur shard: the shaggy outline."""
    p.prism(V(base), V(direction).normalized().to_track_quat('Y', 'Z').to_matrix(), radius, 0.0, length, 4, key,
            twist=0.785, label=label)


def hips(p):
    # Big furry haunches, wider than his chest (a rat's pear shape), shaggy over the rump. (12-05 b3: no jeans or belt.)
    loft(p, [(0, -0.15, 0), (0, 0.02, -0.01), (0, 0.15, 0)], [(0.42, 0.4), (0.56, 0.5), (0.54, 0.46)], (0, 0, 1), 8, back,
         power=2.2, label="haunches")
    for x, y in ((-0.1, 0.1), (0.1, 0.1), (0, 0.0)):
        tuft(p, (x, y, -0.19), (x * 2, -0.5, -1), 0.14, 0.055, label="rump tuft")


def torso(p):
    # A rat's body: deep at the belly, narrowing to sloped shoulders, the dark stripe down the back, a pale belly, a
    # shaggy ruff of fur shards round the back of the neck and over the shoulders, and the bone spikes down his spine.
    # (12-05 b3: no jacket; b3.1: pear-shaped and shaggy, he read as human and naked.)
    def paint(band, i, rp):
        if rp[1] > 0.7 and abs(rp[0]) < 0.35 and band <= 2:
            return "FurLight"
        return back(band, i, rp)
    loft(p, [(0, -0.04, 0.03), (0, 0.15, 0.04), (0, 0.34, 0.01), (0, 0.5, -0.02), (0, 0.63, -0.02)],
         [(0.52, 0.48), (0.56, 0.5), (0.54, 0.46), (0.56, 0.42), (0.32, 0.27)], (0, 0, 1), 10, paint, power=2.2, label="body")
    for s in (-1, 1):
        p.ball((0.25 * s, 0.52, -0.02), (0.12, 0.09, 0.13), "Fur", subdiv=0, label="shoulder")
    for a in (150, 210):  # the ruff, at the back only: clear of his head and arms
        t = math.radians(a)
        tuft(p, (math.sin(t) * 0.17, 0.46, math.cos(t) * 0.17 - 0.06), (math.sin(t), -0.3, math.cos(t)), 0.15, 0.06,
             label="ruff")
    p.ball((0, 0.6, 0.02), (0.16, 0.08, 0.14), "Fur", subdiv=0, label="neck")
    for s in (-1, 1):
        tuft(p, (0.3 * s, 0.53, -0.05), (s, -0.1, -0.9), 0.13, 0.05, label="shoulder shard")
        tuft(p, (0.24 * s, 0.25, -0.15), (s * 0.7, -0.3, -0.8), 0.12, 0.05, label="flank tuft")
    for y, z, l in ((0.42, -0.22, 0.14), (0.24, -0.24, 0.12), (0.06, -0.24, 0.1)):  # the bone ridge down his back
        p.prism((0, y, z), (-115, 0, 0), 0.04, 0.0, l, 4, "Bone", twist=0.785, label="spike")


def head(p):
    # The 11-19 lofted head: round cranium, brow ridge, a snout tapering to the pink nose (pale underneath), pale
    # whisker pads and chin, feelers, the red bandana shell with its knot and white dots; faceted cheek tufts.
    loft(p, [(0, 0.24, -0.28), (0, 0.25, -0.18), (0, 0.25, -0.02), (0, 0.24, 0.12), (0, 0.25, 0.2)],
         [(0.3, 0.28), (0.5, 0.46), (0.56, 0.5), (0.5, 0.44), (0.34, 0.3)], (0, 1, 0), 8, "Fur", label="cranium")
    loft(p, [(-0.2, 0.33, 0.14), (-0.1, 0.345, 0.205), (0, 0.34, 0.215), (0.1, 0.345, 0.205), (0.2, 0.33, 0.14)],
         [(0.06, 0.05), (0.07, 0.06), (0.07, 0.055), (0.07, 0.06), (0.06, 0.05)], (0, 1, 0), 6, "Fur", power=2.2, label="brow ridge")
    # 12-06 rat pass: a longer pointed snout (to z 0.6, was 0.47)
    loft(p, [(0, 0.13, 0.04), (0, 0.12, 0.2), (0, 0.11, 0.35), (0, 0.1, 0.49), (0, 0.095, 0.585)],
         [(0.4, 0.26), (0.31, 0.2), (0.21, 0.145), (0.12, 0.09), (0.055, 0.048)], (0, 1, 0), 8,
         lambda band, i, rp: "FurLight" if rp[1] < -0.3 else "Fur", power=2.2, label="snout")
    loft(p, [(-0.2, 0.115, 0.14), (-0.1, 0.105, 0.26), (0, 0.1, 0.29), (0.1, 0.105, 0.26), (0.2, 0.115, 0.14)],
         [(0.11, 0.12), (0.15, 0.14), (0.13, 0.11), (0.15, 0.14), (0.11, 0.12)], (0, 1, 0), 6, "FurLight", power=2.2,
         label="whisker pads")
    loft(p, [(0, 0.04, 0.04), (0, 0.03, 0.2), (0, 0.012, 0.34), (0, 0.01, 0.44), (0, 0.02, 0.5)],
         [(0.32, 0.16), (0.24, 0.13), (0.16, 0.1), (0.1, 0.07), (0.06, 0.05)], (0, 1, 0), 8, "FurLight", power=2.2, label="chin")
    p.ball((0, 0.095, 0.6), (0.055, 0.045, 0.045), "Pink", subdiv=0, label="nose")
    for x in (-0.018, 0.018):  # buck teeth under the snout
        p.box((x, 0.04, 0.53), (0.03, 0.06, 0.015), "Bone", rot=(-25, 0, 0), label="tooth")
    for s in (-1, 1):
        for i in range(2):
            p.rod((0.05 * s, 0.08 + i * 0.03, 0.54), (0.3 * s, 0.06 + i * 0.1, 0.5), 0.008, 4, "PinkDark", label="feeler")
        for y, z, tilt in ((0.1, 0.06, 95),):  # rugged cheek fur (short: clear of his arm when it's overhead)
            p.prism((0.25 * s, y, z), (0, -30 * s, -tilt * s), 0.045, 0.0, 0.08, 4, "FurDark", twist=0.785, label="tuft")
    loft(p, [(0, 0.33, -0.3), (0, 0.36, -0.2), (0, 0.38, -0.02), (0, 0.39, 0.13), (0, 0.405, 0.225)],
         [(0.28, 0.16), (0.52, 0.3), (0.58, 0.3), (0.53, 0.26), (0.34, 0.13)], (0, 1, 0), 8, "Bandana", label="bandana")
    p.ball((0, 0.35, -0.31), (0.08, 0.07, 0.06), "Bandana", subdiv=0, label="knot")
    for d in ((0.154, 0.501, -0.133), (-0.154, 0.501, -0.133), (0, 0.526, 0.012), (0.244, 0.463, 0.063),
              (-0.244, 0.463, 0.063), (0.093, 0.494, 0.158)):
        p.ball(d, 0.026, "White", subdiv=0, label="dot")


def ear(p, s):
    # A big alien ear: fur outside, mauve skin inside (no longer glowing; 12-05 b3: no earring).
    p.ball((0, 0.18, 0), (0.21, 0.22, 0.05), "Fur", label="ear")
    p.ball((0, 0.18, 0.028), (0.15, 0.16, 0.03), "Pink", subdiv=0, label="inner")


def antenna(p, s):
    # Up through the bandana, curling back, ending in the glowing bulb (his one glow).
    p.rod((0, 0, 0), (0.02 * s, 0.17, 0), 0.022, 4, "FurDark", r_end=0.017, label="stalk")
    p.rod((0.02 * s, 0.17, 0), (0.06 * s, 0.3, -0.09), 0.017, 4, "FurDark", r_end=0.013, label="stalk 2")
    p.ball((0.065 * s, 0.32, -0.1), 0.048, "Glow", subdiv=0, label="bulb")


def upper(p):
    loft(p, [(0, 0.1, 0), (0, 0, 0), (0, -0.25, 0), (0, -UPPER - 0.03, 0)],
         [(0.18, 0.18), (0.24, 0.23), (0.2, 0.19), (0.17, 0.16)], (0, 0, 1), 8, back, power=2.2, label="arm")


def fore(p):
    # A furry forearm thickening to a shaggy wrist (12-05 b3: no sleeve or zip cuff).
    loft(p, [(0, 0.06, 0), (0, -0.18, 0), (0, -FORE + 0.06, 0)], [(0.16, 0.16), (0.18, 0.17), (0.17, 0.16)], (0, 0, 1), 8,
         back, power=2.2, label="forearm")
    p.prism((0, -FORE + 0.03, 0), (0, 0, 0), 0.08, 0.087, 0.06, 6, "FurDark", twist=0.3, label="wrist fur")


def hand(p, s):
    # A big bare paw: a pink palm, three long fingers with hooked claws, a thumb (12-05 b3: no glove).
    # 12-06 rat pass: a bigger paw, long fingers and big hooked claws
    p.ball((0, -0.075, 0), (0.095, 0.1, 0.07), "Fur", subdiv=0, label="paw")
    for i in range(3):
        x = (i - 1) * 0.055
        p.ball((x, -0.155, 0.03), (0.032, 0.05, 0.036), "Pink", subdiv=0, label="finger")
        p.prism((x, -0.185, 0.05), (40, 0, 0), 0.024, 0.008, 0.06, 4, "Claw", twist=0.785, label="claw")
        p.prism((x, -0.23, 0.087), (95, 0, 0), 0.0105, 0.0, 0.055, 4, "Claw", twist=0.785, label="claw hook")
    p.ball((-0.07 * s, -0.08, 0.045), (0.028, 0.042, 0.028), "Pink", rot=(0, 0, 30 * s), subdiv=0, label="thumb")


def thigh(p):
    # A heavy rat's haunch, thick at the top.
    loft(p, [(0, 0.1, 0), (0, 0, 0), (0, -0.25, 0), (0, -THIGH - 0.03, 0)],
         [(0.22, 0.22), (0.25, 0.25), (0.2, 0.19), (0.16, 0.16)], (0, 0, 1), 8, back, power=2.2, label="haunch")
    tuft(p, (0, -0.1, -0.1), (0, -0.4, -1), 0.12, 0.05, label="haunch tuft")


def shin(p):
    loft(p, [(0, 0.06, 0), (0, -SHIN * 0.5, 0), (0, -SHIN + 0.02, 0)], [(0.16, 0.16), (0.15, 0.15), (0.11, 0.11)],
         (0, 0, 1), 8, "Fur", power=2.2, label="shin")


def hind_foot(p):
    # A long clawed hind foot (12-05 b3: was the engineer boot; same key and pivot): a furry heel, a long pink sole
    # forward, three toes with claws, the sole at y = -Ankle.
    # 12-06 rat pass: a long rat's foot, heel up at the ankle (0.16 off the ground, was 0.1), the furry instep sloping
    # down to a long pink sole and toes flat on the ground.
    p.ball((0, -0.03, 0.0), (0.06, 0.06, 0.07), "Fur", subdiv=0, label="heel")
    p.ball((0, -0.085, 0.12), (0.07, 0.05, 0.16), "Fur", rot=(18, 0, 0), subdiv=0, label="instep")
    p.ball((0, -ANKLE + 0.026, 0.25), (0.068, 0.026, 0.13), "Pink", subdiv=0, label="sole")
    for i in range(3):
        x = (i - 1) * 0.045
        p.ball((x, -ANKLE + 0.03, 0.38), (0.025, 0.025, 0.045), "Pink", subdiv=0, label="toe")
        p.prism((x, -ANKLE + 0.025, 0.415), (88, 0, 0), 0.014, 0.0, 0.06, 4, "Claw", twist=0.785, label="toe claw")


def eye(p):
    # A small dark faceted bead (the cave bosses' eyes), half set into the face.
    p.ball((0, 0, 0), (0.034, 0.03, 0.026), "Eye", subdiv=0, label="bead")


def tail(p, r0, r1, last):
    p.rod((0, 0, 0), (0, 0, -0.27), r0, 4, "Pink", r_end=r1, label="tail")
    if last:  # a bony tip (was the spade)
        p.prism((0, 0, -0.27), (-90, 0, 0), 0.03, 0.0, 0.1, 4, "Bone", twist=0.785, label="tip")


# ---------------------------------------------------------------------------------------------------- poses
NAMES = {"body": "Rider", "spine": "Spine", "head": "Head",
         "legL": ("Leg L", "Knee L", "Foot L"), "legR": ("Leg R", "Knee R", "Foot R"),
         "armL": ("Arm L", "Elbow L", "Hand L"), "armR": ("Arm R", "Elbow R", "Hand R")}


def knee_pole(hip, s):   # ClutchMcCheddar.Apply
    return hip @ V(0, 0.25, 1) + hip @ V(0.55 * s, 0, 0)


def elbow_pole(chest, s):
    return chest @ V(0.85 * s, -0.45, -0.5)


def ride(crouch=0.0, up=0.0):
    p = {"Hip": HIP_ON_SEAT + V(0, up * 0.3, crouch * 0.06 + up * 0.12), "HipRot": (-6 + crouch * 22 + up * 14, 0, 0),
         "Spine": (-4 + crouch * 20, 0, 0), "Head": (-crouch * 32 - up * 10, 0, 0)}
    for s, k in ((-1, "L"), (1, "R")):
        grip = STEER_HEAD + V(GRIP.x * s, GRIP.y, GRIP.z)
        fingers = V(0.1 * s, -0.6, 0.75)
        p["Hand" + k] = grip - fingers.normalized() * 0.085 + V(0, 0.01, 0)
        p["Hand%sRot" % k] = bone(fingers, V(0, -1, 0))
        p["Foot" + k] = V(PEG.x * s, PEG.y + ANKLE, PEG.z - 0.05)
        p["Foot%sRot" % k] = (8, -4 * s, 0)
    return p


def shoulder(p, s):
    return V(p["Hip"]) + euler(p["HipRot"]) @ (V(SPINE_AT) + euler(p["Spine"]) @ V(SHOULDER[0] * s, SHOULDER[1], SHOULDER[2]))


STAND_HAND = 0.46   # 12-05 b3: the standing hands further out (0.46, was 0.38), clear of his chest
STAND_HAND_Y, STAND_DROP = 0.4, 0.16   # 12-06 rat pass: long arms hanging low in front (y 0.4 z 0.14, was 0.55, 0), crouched


def stand_pose(phase=None):
    st = math.sin(phase) if phase is not None else 0.0
    face = euler((0, 0, 0))
    # 12-06 rat pass: crouched and hunched (hip 16 cm down, hips 16, spine 26, head -36; b3 had 4, 8, 18, -14)
    return {"Hip": V(0, STAND - STAND_DROP - abs(st) * 0.03, 0), "HipRot": (16, 0, 0), "Spine": (26, 0, 0), "Head": (-36, 0, 0),
            "FootL": V(-0.17, ANKLE + max(0, st) * 0.12, st * 0.22), "FootR": V(0.17, ANKLE + max(0, -st) * 0.12, -st * 0.22),
            "FootLRot": face, "FootRRot": face, "HandL": V(-STAND_HAND, STAND_HAND_Y, 0.14 - st * 0.15), "HandR": V(STAND_HAND, STAND_HAND_Y, 0.14 + st * 0.15),
            "HandLRot": bone(V(0, -1, 0), V(1, 0, 0)), "HandRRot": bone(V(0, -1, 0), V(-1, 0, 0))}


GLASSES_DOWN = V(0, 0.19, 0.37)
LOOK_PITCH = (-30, 15)   # 12-05 b3: was (-45, 35): his long snout and the back of his skull stay out of his shoulders


def look_up(yaw, chest_pitch):
    """ClutchMcCheddar.LookUpLimit (12-06): the up end of the head's pitch clamp (spine frame). Riding it stays
    LOOK_PITCH[0] (arms up at the bars); hunched on foot (chest 42 down) it opens to -48 straight ahead, narrowing to
    -32 by 36 of yaw: the most his skull and snout clear his shoulders (swept 2-degree steps, both sides, stand and
    ride; the left side is the tighter one)."""
    on_foot = min(max((chest_pitch - 32) / 10, 0), 1)
    hunched = -48 + 16 * min(abs(yaw) / 36, 1)
    return LOOK_PITCH[0] + (hunched - LOOK_PITCH[0]) * on_foot
FACE_DOWN_HEAD, FACE_DOWN_HIP = (-50, 0, 30), 0.38   # 12-06: hip 0.38 (was 0.34): his longer snout   # 12-05 b3: was (-35, 0, 70), 0.24: his cheek on the ground, not in it


def glasses_pose():
    """ClutchMcCheddar.GlassesPose at full reach: a finger hooked on the left temple of the lowered aviators."""
    p = ride(0.15)
    for s, k in ((-1, "L"), (1, "R")):
        p["Foot" + k], p["Foot%sRot" % k] = V(0.52 * s, ANKLE, 0.22), (0, 12 * s, 0)
    pose = biped(_rig(), p, NAMES, (UPPER, FORE, THIGH, SHIN), knee_pole, elbow_pole)
    head = _rig().world(pose)["Head"]
    temple = head @ (GLASSES_DOWN + euler((4, 0, 0)) @ V(-0.22, 0.02, -0.06))
    chest = euler(p["HipRot"]) @ euler(p["Spine"])
    p["HandL"] = temple + chest @ V(-0.07, -0.1, -0.02)
    p["HandLRot"] = bone(chest @ V(0.35, 0.9, 0.3), chest @ V(1, 0, 0))
    return p


def code_poses():
    P = {"ride": ride(), "crouch": ride(1.0), "stand up": ride(0.0, 1.0)}
    p = ride()
    chest = euler(p["HipRot"]) @ euler(p["Spine"])
    # 12-05 b3: the overhead fist 16 cm further out (chest x 0.04, was -0.12) and the pump's 8 (0.1, was 0.02): his
    # forearm clears his ear
    P["overhead"] = dict(p, HandR=shoulder(p, 1) + chest @ V(0.2, 0.8, 0.05) + V(0.08, 0, 0),  # 12-06: (0.04, 0.72): longer arms, out past his ear
                         HandRRot=bone(V(0, 1, 0), chest @ V(0, 0, 1)))
    for to, nm in ((V(0, 0, 1), "crack front"), (V(1, 0, 0), "crack side")):
        p = ride()
        sh = shoulder(p, 1)
        P[nm + " up"] = dict(p, HandR=sh + V(0.14, 0.8, 0),  # 12-06: (0.14, 0.8) and 0.88, were (0, 0.7) and 0.78 (longer arms)
                               HandRRot=bone(to + V(0, -0.2, 0), V(0, 1, 0)))
        P[nm] = dict(p, HandR=sh + to * 0.88 + V(0, -0.1, 0), HandRRot=bone(to + V(0, -0.2, 0), V(0, 1, 0)), Spine=(6, -20, 0))
    p = ride()
    chest = euler(p["HipRot"]) @ euler(p["Spine"])
    P["pump"] = dict(p, HandR=shoulder(p, 1) + chest @ V(0.24, 0.8, 0.08),  # 12-06: (0.1, 0.73)
                      HandRRot=bone(chest @ V(0, 1, 0), chest @ V(0, 0, -1)))
    P["glasses"] = glasses_pose()
    P["feet down"] = dict(ride(), FootL=V(-0.52, ANKLE, 0.22), FootR=V(0.52, ANKLE, 0.22), FootLRot=(0, -12, 0),
                          FootRRot=(0, 12, 0))
    P["stand"] = stand_pose()
    P["walk A"], P["walk B"] = stand_pose(math.pi / 2), stand_pose(-math.pi / 2)
    P["sit"] = {"Hip": V(0, 0.22, 0), "HipRot": (-18, 0, 0), "Spine": (-8, 0, 0), "Head": (0, 0, 0),
                "FootL": V(-0.3, ANKLE, 0.82), "FootR": V(0.32, ANKLE, 0.7), "FootLRot": (-50, -15, 0), "FootRRot": (-50, 15, 0),
                "HandL": V(-0.42, 0.27, -0.32), "HandR": V(0.42, 0.27, -0.32),  # 12-06: y 0.27, was 0.16 (claws)
                 "HandLRot": bone(V(0, -1, 0), V(0, 0, -1)),
                "HandRRot": bone(V(0, -1, 0), V(0, 0, -1))}
    for up, nm in ((0, "face down"), (1, "face down hand up")):
        hr = bone(V(0, 0, 1), V(0, -1, 0)) if up == 0 else bone(V(0, 1, 0), V(0, 0, 1))
        P[nm] = {"Hip": V(0, FACE_DOWN_HIP, 0), "HipRot": (90, 0, 0), "Spine": (-4, 0, 0), "Head": FACE_DOWN_HEAD,
                 "FootL": V(-0.22, 0.14, -0.85), "FootR": V(0.24, 0.14, -0.82), "FootLRot": (-80, 0, 0), "FootRRot": (-80, 0, 0),
                 "HandL": V(-0.5, 0.12, 0.95), "HandR": V(0.5, 0.12, 0.9) if up == 0 else V(0.35, 1.05, 0.75),
                 "HandLRot": bone(V(0, 0, 1), V(0, -1, 0)), "HandRRot": hr}
    # ClutchMcCheddar.LookTurn: yaw 60 (85 in the rooster, getaway and slide), pitch LOOK_PITCH
    for yaw, pitch, nm in ((60, LOOK_PITCH[0], "look up L"), (-60, LOOK_PITCH[1], "look down R"),
                           (85, LOOK_PITCH[0], "look up 85"), (-85, LOOK_PITCH[1], "look down 85")):
        P[nm] = dict(ride(), Head=(pitch, yaw, 0))
    # 12-06: on foot, hunched (hips 16 + spine 26), looking up at a player near him: the wider clamp of look_up()
    for yaw, nm in ((0, "stand look up"), (-20, "stand look up L20"), (36, "stand look up R36"), (-36, "stand look up L36"),
                    (60, "stand look up R60"), (-60, "stand look up L60")):
        P[nm] = dict(stand_pose(), Head=(look_up(yaw, 42), yaw, 0))
    for mood in ("Smug", "Furious", "Shock", "Laugh"):
        P["face " + mood] = dict(ride(), _face=face(mood))
    return P


def face(mood):
    looks = {  # BossFace.For: brow angle, raise, asym, eye open, mouth open, wide, tilt
        "Furious": (32, -0.6, 0, 1.15, 0.95, 1.3, 0), "Shock": (-10, 1, 0, 1.4, 1, 0.7, 0),
        "Laugh": (-12, 0.6, 0, 0.35, 0.9, 1.3, 0), "Smug": (6, 0.1, 0.9, 0.65, 0.08, 1.15, 12),
    }
    angle, raise_, asym, eye_open, open_, wide, tilt = looks[mood]
    travel = 0.025
    out = {"Brow L": {"move": (0, travel * (raise_ + asym), 0), "turn": (0, 0, -angle + asym * 10)},
           "Brow R": {"move": (0, travel * raise_, 0), "turn": (0, 0, angle)},
           "Mouth": {"scale": (wide, 0.6 * (0.3 + 2.1 * open_), 1), "turn": (0, 0, tilt)}}
    for s in ("L", "R"):
        out["Eye " + s] = {"scale": (1, eye_open, 1), "turn": (20 if mood == "Shock" else 0, 28 if s == "L" else -28, 0)}
    return out


def poses():
    out = {}
    rig = _rig()
    bike = {n for n in rig.props}
    for nm, P in code_poses().items():
        pose = biped(rig, P, NAMES, (UPPER, FORE, THIGH, SHIN), knee_pole, elbow_pole, P.get("_face"))
        riding = nm in ("ride", "crouch", "stand up", "overhead", "pump", "glasses", "feet down") or nm.startswith("look") or nm.startswith("crack") or (nm.startswith("face ") and "down" not in nm)
        if riding and nm != "feet down":
            pose["_air"] = True  # on the bike: the bike is under him, not the ground
        pose["_only"] = bike if riding else set()
        if not riding:
            rig.floor_chain(pose, ["Tail %d" % i for i in range(1, 5)], (0, 0, -0.27))
        out[nm] = pose
    return out


_RIG = []


def _rig():
    if not _RIG:
        _RIG.append(build())
    return _RIG[0]


# Meant to touch: his seat on the saddle and his paws on the grips.
IGNORE = [("Hips", "Bike:back"), ("Glove L", "Bike:front"), ("Glove R", "Bike:front")]
EMBED = [("Eye L", "Skull"), ("Eye R", "Skull"), ("Brow L", "Skull"), ("Brow R", "Skull"), ("Mouth", "Skull")]
GAPS = [("Sleeve L", ["Jacket"], "Spine", [(0, 0.45, 0), (-0.12, 0.55, -0.06), (-0.1, 0.38, 0.1)]),
        ("Sleeve R", ["Jacket"], "Spine", [(0, 0.45, 0), (0.12, 0.55, -0.06), (0.1, 0.38, 0.1)]),
        ("Skull", ["Jacket"], "Spine", [(0, 0.55, 0)]), ("Jacket", ["Hips"], "Rider", [(0, 0.02, 0)]),
        ("Thigh L", ["Hips"], "Rider", [(0, -0.05, 0)]), ("Thigh R", ["Hips"], "Rider", [(0, -0.05, 0)])]


def shots():
    return [("01_ride", "ride", (2.2, 2.0, 3.2), (0, 1.35, 0)), ("02_stand", "stand", (1.8, 1.4, 2.8), (0, 1.0, 0)),
            ("03_face", "face Smug", (0.4, 2.25, 1.0), (0, 2.0, 0.0))]
