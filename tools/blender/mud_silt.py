# Silt the Mudbender (MudbenderOtter.cs) in Blender, for mudlands_characters.py.
# A big, chunky, blindfolded river otter martial artist: one round furry body with a cream belly, a green sash, thick
# arms with big paws, short thick legs with big flat feet, a long rudder tail, a big low head with a white blindfold.
# Colours: fur, cream, white, sash green (+ the shared black and mouth colours); the gyro's blue glow is the accent. Pivots and attach points match MudbenderOtter.BuildModel (moved pivots are marked "moved" with the reason).
import math
from mudkit import Rig, V, euler

# sRGB, as in the C#: (colour, glow)
PALETTE = {
    "Fur": ((0.42, 0.28, 0.18), 0), "Cream": ((0.9, 0.82, 0.66), 0), "Robe": ((0.27, 0.52, 0.28), 0),
    "White": ((0.96, 0.96, 0.94), 0), "Black": ((0.06, 0.06, 0.07), 0),
    "MouthDark": ((0.22, 0.05, 0.06), 0), "Tongue": ((0.85, 0.35, 0.4), 0),
    # the gyro stabilizer (the stage's ship part) and his props
    "Metal": ((0.55, 0.57, 0.6), 0), "GyroBlue": ((0.25, 0.6, 0.9), 0), "GyroGlow": ((0.3, 0.9, 1.0), 1.5),
    "Stone": ((0.45, 0.48, 0.47), 0), "Mud": ((0.33, 0.24, 0.16), 0), "Tea": ((0.5, 0.35, 0.15), 0),
    # his earthbending: stone gauntlets and back stones with glowing amber cracks (his one bold accent, like the cave
    # bosses' crystals)
    "EarthGlow": ((1.0, 0.62, 0.25), 1.2), "Claw": ((0.86, 0.8, 0.68), 0),
}

# Pivots (parent frame, Unity axes). Kept from the C# unless marked.
TORSO = (0, 0.9, 0)
HEAD = (0, 0.82, 0.13)          # moved from (0, 0.95, 0.05): a bigger head sitting low and forward (the hunch)
ARM = 0.49                      # moved from 0.36: broad shoulders, so the thick arms clear the body and the head
ARM_Y = 0.55                    # moved from 0.6
LEG = (0.26, 0.55, 0)           # moved from 0.22: a wider stance
TAIL = (0, 0.56, -0.28)         # moved from (0, 0.35, -0.3): rooted on his back, clear of the tea rock
TIES = (0, 0.06, -0.335)         # moved from (0, 0.06, -0.27): on the bigger head's band
HELD = (0, 1.62, 0.4)           # moved from (0, 1.25, 0.45): the mud ball used to sit inside his head
GYRO = (-0.2, -0.09, -0.4)      # moved from (-0.38, -0.18, 0.05): on the sash at his back, clear of arm and thigh
BROW = (0.11, 0.18, 0.225)
MOUTH = (0, -0.2, 0.315)
FOOT = (0, -0.47, 0)            # new: the ankle. The code keeps the feet level with the body (LevelFeet), so they
                                # stay flat on the ground through the stride instead of digging their toes in


def build():
    r = Rig("Silt", PALETTE)
    r.pivot("Visual", "Root", (0, 0, 0))
    r.pivot("Torso", "Visual", TORSO)
    r.pivot("Head", "Torso", HEAD, joint=(0.36, (0, -0.24, 0)))  # where the head sits into the shoulders (0.32 before
    # the 12-05 shoulder yoke: the yoke is now the socket the base of the skull turns in)
    r.pivot("Ties", "Head", TIES, joint=0.1)
    r.pivot("Brow L", "Head", (-BROW[0], BROW[1], BROW[2]), rot=(0, 0, -4))
    r.pivot("Brow R", "Head", BROW, rot=(0, 0, 4))
    r.pivot("Mouth", "Head", MOUTH, rot=(-15, 0, 0), scale=(1, 0.6, 1))
    r.pivot("Arm L", "Torso", (-ARM, ARM_Y, 0), joint=0.24)
    r.pivot("Arm R", "Torso", (ARM, ARM_Y, 0), joint=0.24)
    r.pivot("Leg L", "Visual", (-LEG[0], LEG[1], 0), joint=0.3)
    r.pivot("Leg R", "Visual", (LEG[0], LEG[1], 0), joint=0.3)
    r.pivot("Foot L", "Leg L", FOOT, joint=0.13, level="Visual")
    r.pivot("Foot R", "Leg R", FOOT, joint=0.13, level="Visual")
    r.pivot("Tail", "Visual", TAIL, joint=0.22)
    r.pivot("Held", "Torso", HELD)

    body(r.part("otter_body"))
    head(r.part("otter_head"))
    ties(r.part("otter_ties"))
    brow(r.part("otter_brow"))
    mouth(r.part("otter_mouth"))
    arm(r.part("otter_arm"))
    leg(r.part("otter_leg"))
    foot(r.part("otter_foot"))
    tail(r.part("otter_tail"))
    gyro(r.part("otter_gyro"))
    props(r)

    r.show("otter_body", "Torso", name="Body")
    r.show("otter_head", "Head", name="Face")
    r.show("otter_ties", "Ties", name="Ties")
    r.show("otter_brow", "Brow L", name="Brow L")
    r.show("otter_brow", "Brow R", name="Brow R")
    r.show("otter_mouth", "Mouth", name="Mouth")
    r.show("otter_arm", "Arm L", name="Arm L")
    r.show("otter_arm", "Arm R", name="Arm R")
    r.show("otter_leg", "Leg L", name="Leg L")
    r.show("otter_leg", "Leg R", name="Leg R")
    r.show("otter_foot", "Foot L", name="Foot L")
    r.show("otter_foot", "Foot R", name="Foot R")
    r.show("otter_tail", "Tail", name="Tail")
    r.show("otter_gyro", "Torso", GYRO, name="Gyro")
    # props, shown only in the poses that use them
    r.show("otter_mudball", "Held", name="Mud Ball", prop=True)
    r.show("otter_cup", "Arm R", (0, -0.7, 0.17), name="Tea", prop=True)  # moved from z 0.1: in front of the paw
    r.show("otter_boulder", "Root", (0, -0.2, 0), name="Tea Rock", prop=True)  # seat 0.30 above his feet
    return r


# ---------------------------------------------------------------------------------------------------- parts
# 12-05 (second pass, Christian: "still feels off from the other islands" -> one chunky body, creature first, fewer
# tiny details, fewer clothes): a big round river otter in the cave bosses' way of building, a few large faceted
# masses with no neck and no gaps. Clothes are down to the blindfold and a green sash.
def body(p):
    # One pear-shaped body, hips to the base of the head (torso frame: the pivot is 0.9 m up), cream belly in front.
    def paint(band, i, rp):
        x, y = rp
        if 1 <= band <= 3 and y > 0.6 and abs(x) < 0.5:   # a small cream chest patch (12-05: was most of the front)
            return "Cream"
        return "Fur"
    # hunched: the upper body leans forward over the belly
    p.vloft([(-0.44, 0.28, 0.17), (-0.32, 0.45, 0.27), (-0.1, 0.45, 0.34), (0.14, 0.43, 0.35, (0, 0.02)),
             (0.36, 0.4, 0.3, (0, 0.05)), (0.54, 0.31, 0.24, (0, 0.09)), (0.68, 0.17, 0.15, (0, 0.12))],
            10, paint, power=2.4, phase=0.0, label="body")
    # 12-05 pass 4 (Christian: "no gaps near the shoulders"): one yoke of muscle across the upper body, from shoulder
    # ball to shoulder ball (its ends sit inside them), sloping up to the base of the head and filling the upper back,
    # so the arms grow out of the body instead of hanging beside it.
    p.loft([((-0.5, 0.55, -0.02), 0.36, 0.32, (0, 0, 1), (0, 1, 0)),
            ((-0.3, 0.53, -0.04), 0.46, 0.26, (0, 0, 1), (0, 1, 0)),
            ((-0.12, 0.545, -0.02), 0.46, 0.29, (0, 0, 1), (0, 1, 0)),
            ((0.12, 0.545, -0.02), 0.46, 0.29, (0, 0, 1), (0, 1, 0)),
            ((0.3, 0.53, -0.04), 0.46, 0.26, (0, 0, 1), (0, 1, 0)),
            ((0.5, 0.55, -0.02), 0.36, 0.32, (0, 0, 1), (0, 1, 0))], 8, "Fur", power=2.4, phase=0.5, label="shoulders")
    # a rugged ridge down his back: faceted fur tufts, and three earth stones with glowing seams between them
    for k, (y, z) in enumerate(((0.62, -0.13), (0.46, -0.24), (0.28, -0.31))):
        p.prism((0, y, z), (-120, 0, 0), 0.09, 0.0, 0.2, 4, "Fur", twist=0.785, label="tuft")
    for k, (y, z, sz) in enumerate(((0.12, -0.36, 0.17), (-0.04, -0.37, 0.15))):
        p.ball((0.0, y, z), (sz, sz * 0.75, 0.08), "Stone", rot=(10, 0, 20 * (1 - 2 * k)), subdiv=0, label="back stone")
        p.box((0.0, y, z - 0.06), (sz * 1.5, 0.03, 0.04), "EarthGlow", rot=(10, 0, -25 + 50 * k), label="back crack")
    # the sash: a green band round the belly with a knot on his right
    p.vloft([(-0.16, 0.465, 0.365), (-0.02, 0.46, 0.37)], 10, "Robe", power=2.4, phase=0.0, label="sash")
    p.box((0.22, -0.09, 0.34), (0.16, 0.13, 0.08), "Robe", rot=(0, 25, 10), label="knot")


def head(p):
    # A big, wide otter head sitting low on the body (no neck), a broad cream muzzle, a black nose, small ears and the
    # blindfold, bold and wide.
    p.vloft([(-0.25, 0.18, 0.18, (0, 0.03)), (-0.15, 0.3, 0.28), (0.0, 0.34, 0.3), (0.13, 0.32, 0.27),
             (0.22, 0.25, 0.21), (0.28, 0.13, 0.11)], 10, "Fur", power=2.4, phase=0.0, label="cranium")
    p.ball((0, -0.11, 0.2), (0.24, 0.15, 0.17), "Cream", label="muzzle")
    p.ball((0, -0.04, 0.36), (0.075, 0.055, 0.05), "Black", subdiv=0, label="nose")
    for x, y, z in ((0, 0.27, -0.04), (-0.1, 0.25, -0.12), (0.1, 0.25, -0.12)):  # a rugged tuft on the crown
        p.prism((x, y, z), (-35, 0, x * -150), 0.07, 0.0, 0.14, 4, "Fur", twist=0.785, label="crown tuft")
    for s in (-1, 1):
        p.ball((0.27 * s, 0.17, -0.05), (0.08, 0.075, 0.05), "Fur", subdiv=0, label="ear")
    p.vloft([(-0.005, 0.355, 0.32), (0.065, 0.36, 0.322), (0.13, 0.338, 0.296)], 10, "White", power=2.4, phase=0.0,
            label="blindfold")


def ties(p):
    # The blindfold's knot and two broad tails behind it.
    p.ball((0, 0, 0), (0.07, 0.055, 0.045), "White", subdiv=0, label="knot")
    p.blade([(-0.01, -0.01, -0.01), (-0.06, -0.1, -0.13), (-0.1, -0.17, -0.27)], [0.045, 0.042, 0.035], 0.008,
            "White", normal=(1, 0, 0.3), label="tie L")
    p.blade([(0.01, -0.01, -0.01), (0.05, -0.12, -0.1), (0.08, -0.23, -0.18)], [0.045, 0.042, 0.035], 0.008,
            "White", normal=(1, 0, -0.3), label="tie R")


def brow(p):
    # his dark brows: one faceted ridge each (12-05 b3: simpler, was a smooth ball)
    p.ball((0, 0, 0), (0.075, 0.024, 0.035), "Black", subdiv=0, label="brow")


def mouth(p):
    # A simple dark slot (12-05 b3: was BossFace.Mouth's lips, inside and tongue); the face stretches it open.
    w, h = 0.12, 0.06
    p.ball((0, 0, 0), (w * 0.5, h * 0.5, h * 0.38), "MouthDark", subdiv=0, label="slot")


def arm(p):
    # A round shoulder, one thick tapering arm, a stone gauntlet with a glowing crack round the forearm, and a big
    # clawed paw (the cup sits at (0, -0.7, 0.17), the claws under it).
    p.ball((0, 0, 0), 0.21, "Fur", label="shoulder")  # big enough to close the gap to the body in every pose
    p.path([(0, -0.05, 0), (0, -0.32, 0.01), (0, -0.58, 0.02)], [0.145, 0.125, 0.1], 7, "Fur", power=2.2,
           label="arm")
    p.prism((0, -0.62, 0.02), (0, 30, 0), 0.145, 0.16, 0.13, 6, "Stone", label="gauntlet low")
    p.prism((0, -0.47, 0.015), (0, 0, 0), 0.16, 0.135, 0.12, 6, "Stone", label="gauntlet high")
    p.prism((0, -0.5, 0.017), (0, 15, 0), 0.168, 0.168, 0.03, 6, "EarthGlow", label="gauntlet glow")
    p.ball((0, -0.71, 0.03), (0.15, 0.13, 0.15), "Fur", label="paw")
    for x in (-0.075, -0.025, 0.025, 0.075):
        p.prism((x, -0.8, 0.1), (-70, 0, 0), 0.038, 0.0, 0.16, 4, "Claw", label="claw")


def leg(p):
    # A round thigh on the hip (it turns in place, so it always meets the body the same way) and a short thick shin
    # tapering to the ankle.
    p.ball((0, 0, 0), 0.25, "Fur", label="thigh")
    p.path([(0, -0.08, 0), (0, -0.28, 0.01), (0, -0.44, 0)], [0.2, 0.15, 0.08], 7, "Fur", power=2.2, label="shin")


def foot(p):
    # A big flat otter foot under the ankle (the pivot), sole 8 cm down: hip to sole 0.55 m with the leg straight.
    p.ball((0, -0.035, 0.07), (0.12, 0.045, 0.17), "Fur", label="foot")
    p.ball((0, -0.01, 0), 0.08, "Fur", subdiv=0, label="heel")


def tail(p):
    # A long, thick otter rudder, back and a little down from its root.
    p.ball((0, 0, 0), 0.16, "Fur", subdiv=0, label="root")
    p.path([(0, 0, 0), (0, -0.06, -0.32), (0, -0.13, -0.64), (0, -0.18, -0.95)],
           [(0.17, 0.13), (0.15, 0.09), (0.1, 0.055), (0.03, 0.02)], 7, "Fur", power=2.4, label="tail")


def gyro(p):
    # The ship's gyro stabilizer (the stage's part), hung from his sash like a bell.
    p.ball((0, 0, 0), 0.15, "Metal", label="gyro body")
    p.prism((0, -0.02, 0), (90, 0, 0), 0.19, 0.19, 0.04, 8, "GyroBlue", label="ring 1")
    p.prism((0, -0.02, 0), (0, 0, 90), 0.19, 0.19, 0.04, 8, "GyroBlue", label="ring 2")
    p.ball((0, 0, 0.13), 0.05, "GyroGlow", subdiv=0, label="core")


def props(r):
    b = r.part("otter_boulder")      # the tea rock he sits on, lifts and throws (top 0.5 above its centre)
    b.ball((0, 0, 0), (0.9, 0.5, 0.8), "Stone", label="rock")
    b.ball((0.5, -0.12, -0.35), (0.42, 0.33, 0.38), "Stone", rot=(0, 30, 10), subdiv=0, label="lump")
    b.ball((-0.45, -0.18, 0.3), (0.38, 0.28, 0.35), "Stone", rot=(0, -20, -8), subdiv=0, label="lump")
    b.ball((0, -0.38, 0), (0.8, 0.16, 0.7), "Mud", subdiv=0, label="mud")
    c = r.part("otter_column")
    c.prism((0, -1.35, 0), (0, 0, 0), 0.75, 0.55, 1.45, 7, "Stone", label="column")
    cup = r.part("otter_cup")
    cup.prism((0, 0, 0), (0, 0, 0), 0.06, 0.08, 0.1, 8, "White", label="cup")
    cup.prism((0, 0.085, 0), (0, 0, 0), 0.07, 0.07, 0.01, 8, "Tea", label="tea")
    m = r.part("otter_mudball")
    m.ball((0, 0, 0), (0.45, 0.42, 0.45), "Mud", label="mud ball")
    m.ball((0.18, 0.2, 0.15), (0.16, 0.12, 0.14), "Mud", subdiv=0, label="clump")
    rb = r.part("otter_rubble")
    rb.ball((0, 0, 0), (0.28, 0.2, 0.24), "Stone", subdiv=0, label="rubble")
    pl = r.part("otter_pillar")
    pl.prism((0, -4, 0), (0, 0, 0), 1.0, 0.8, 4.0, 7, "Stone", label="pillar")
    pl.prism((0, -0.02, 0), (0, 0, 0), 0.82, 0.72, 0.06, 7, "Mud", label="mud cap")
    w = r.part("earth_wall")         # its BoxCollider is (6, 3, 0.9) centred 1.5 up: keep the slab to that
    w.box((0, 1.5, 0), (6, 3, 0.9), "Stone", label="slab")
    w.box((-1.6, 3.1, 0), (1.4, 0.4, 0.8), "Stone", rot=(0, 0, 8), label="crest")
    w.box((1.2, 3.05, 0.05), (2, 0.3, 0.7), "Stone", rot=(0, 0, -5), label="crest 2")
    w.box((0, 0.2, 0.47), (6.2, 0.5, 0.1), "Mud", label="mud")
    ck = r.part("rock_crack")
    ck.box((0, 0, 0), (1.2, 0.02, 0.12), "Black", rot=(0, 30, 0), label="crack")
    ck.box((0, 0, 0), (0.9, 0.02, 0.1), "Black", rot=(0, -40, 0), label="crack 2")
    sp = r.part("rock_spike")
    sp.prism((0, 0, 0), (0, 0, 0), 0.55, 0.0, 1.6, 5, "Stone", label="spike")
    sp.prism((0.4, 0, 0.2), (0, 0, -15), 0.3, 0.0, 0.9, 4, "Stone", label="spike 2")


# ---------------------------------------------------------------------------------------------------- poses
# The code sets absolute local rotations: legs (pitch, 0, -spread | +spread), arms (lift, 0, -25 | 15),
# torso (lean, twist, 0) at (0, torsoY, 0), Visual down by crouch + dip, head (0, look, quiet 20), tail, ties.
ANKLE = 0.47


def feet_down(legL, legR):
    """The new walk height (12-05, MudbenderOtter.AnimateBoss): the body sits as low as the lower ankle needs, with the
    feet kept level, so both stay on the ground (it was crouch + 0.55 (1 - cos swing), which sank the back foot)."""
    reach = max(-(euler(r) @ V(0, -1, 0)).y for r in (legL, legR))
    return ANKLE * (1 - reach)


def body_pose(legs=-25, spread=22, armR=-80, armL=-100, lean=0, twist=0, torsoY=0.9, down=None, legsL=None, legsR=None,
              rollL=None, rollR=None, head=(0, 0, 0), tail=(0, 0, 0), ties=(0, 0, 0), visual_roll=0, **extra):
    lL = (legs if legsL is None else legsL, 0, -spread if rollL is None else rollL)
    lR = (legs if legsR is None else legsR, 0, spread if rollR is None else rollR)
    if down is None:
        down = feet_down(lL, lR)
    pose = {
        "Leg L": {"rot": lL},
        "Leg R": {"rot": lR},
        "Arm R": {"rot": (armR, 0, 15)},
        "Arm L": {"rot": (armL, 0, -25)},
        "Torso": {"rot": (lean, twist, 0), "pos": (0, torsoY, 0)},
        "Visual": {"pos": (0, -down, 0), "rot": (0, 0, visual_roll)},
        "Head": {"rot": head},
        "Tail": {"rot": tail},
        "Ties": {"rot": ties},
        "_only": set(),
    }
    pose.update(extra)
    return pose


def entrance_pose(legs, armR, armL, lean, plant=1.0):
    # MudbenderOtter.Pose(): legs roll -18/18, arms 15/-25; since 12-05 it also plants the feet (plant 1), except on the
    # seat (0) and in the somersault (the spin places the body).
    l = (legs, 0, -18)
    return body_pose(legs=legs, spread=18, armR=armR, armL=armL, lean=lean, down=feet_down(l, (legs, 0, 18)) * plant)


def face(mood):
    looks = {  # BossFace.For: brow angle, raise, asym, mouth open, wide, tilt
        "Focus": (14, -0.2, 0, 0, 0.85, 0), "Furious": (32, -0.6, 0, 0.95, 1.3, 0), "Shock": (-10, 1, 0, 1, 0.7, 0),
        "Hurt": (-24, 0.4, 0, 0.75, 0.85, 0), "Laugh": (-12, 0.6, 0, 0.9, 1.3, 0), "Smug": (6, 0.1, 0.9, 0.08, 1.15, 12),
        "Sleepy": (-6, -0.25, 0, 0.12, 0.9, 0), "Talk": (0, 0, 0, 0.9, 1, 0),
    }
    angle, raise_, asym, open_, wide, tilt = looks[mood]
    travel = 0.018
    return {
        "Brow L": {"move": (0, travel * (raise_ + asym), 0), "turn": (0, 0, -angle + asym * 10)},
        "Brow R": {"move": (0, travel * raise_, 0), "turn": (0, 0, angle)},
        "Mouth": {"scale": (wide, 0.6 * (0.3 + 2.1 * open_), 1), "turn": (0, 0, tilt)},
    }


def poses():
    P = {}
    P["idle"] = body_pose(armR=-70, armL=-110)
    P["idle2"] = body_pose(armR=-90, armL=-90)
    P["mudball"] = body_pose(armR=-170, armL=-170, legs=-35, lean=-10, _only={"Mud Ball"})
    P["wall"] = body_pose(armR=-170, armL=-170, lean=-10)
    P["rush wind"] = body_pose(armR=-170, lean=-12, legs=-40)
    P["rush"] = body_pose(armR=20, lean=35, legs=-40)
    P["winded"] = body_pose(armR=-10, armL=-10, lean=25, torsoY=0.93)
    P["stance"] = body_pose(armR=-90, armL=-90, legs=-45, spread=30)
    P["palm"] = body_pose(armR=-90, armL=-10, lean=12)
    P["dazed L"] = body_pose(armR=-30, armL=-30, lean=15)
    P["dazed R"] = body_pose(armR=-30, armL=-30, lean=-15)
    P["leap"] = body_pose(armR=-120, armL=-40, lean=60, _air=True)
    P["tremor up"] = body_pose(armR=-175, armL=-175, legs=-45, spread=30, lean=-10)
    P["tremor slam"] = body_pose(armR=30, armL=30, legs=-60, spread=34, lean=45, torsoY=0.75)
    P["stomp"] = body_pose(armR=25, armL=25, legs=-50, spread=32, lean=18)
    P["opener"] = body_pose(armR=-170, armL=-170, legs=-40, spread=28, lean=-14)
    P["throw"] = body_pose(armR=-70, armL=-60, legs=-40, spread=28, lean=22)
    # the walk (speed 3.5: swing 28.6) and at full stride (speed 5: swing 34), both ways, and the sidestep shuffle
    for sw, nm in ((28.6, "walk A"), (-28.6, "walk B"), (34, "run A"), (-34, "run B")):
        P[nm] = body_pose(legsL=-4 - sw, legsR=-4 + sw, spread=9, armR=-22 - 0.8 * sw, armL=-22 + 0.8 * sw, lean=8,
                          twist=-sw * 0.35, tail=(0, 22 * (1 if sw > 0 else -1), 0))
    for sw, nm in ((28.6, "side A"), (-28.6, "side B")):
        st = sw * 0.7
        P[nm] = body_pose(legs=-4, rollL=-9 + st, rollR=9 + st, armR=-22, armL=-22, lean=2)
    P["look L"] = body_pose(head=(0, -40, 20), lean=-14, ties=(24, 15, 0))
    P["look R"] = body_pose(head=(0, 40, 20), lean=-14, ties=(-24, -15, 0))
    P["ties up"] = body_pose(ties=(-24, 15, 0), lean=-14)
    # the entrance: on the tea rock with the cup, standing up on it, the tuck, the landing, the earthbending
    P["tea"] = entrance_pose(-80, -110, -30, 0, plant=0)
    P["tea"]["_only"] = {"Tea", "Tea Rock"}
    P["tea"]["_air"] = True
    P["rise"] = entrance_pose(-30, -60, -60, 10)
    P["rise"]["_only"] = {"Tea Rock"}
    P["rise"]["_ground"] = -0.5 + 0.5  # the rock's top
    P["rise"]["_show"] = {"Tea Rock": {"pos": (0, -0.5, 0)}}
    P["tuck"] = entrance_pose(-90, -50, -50, 35, plant=0)  # moved from -95: the thighs met the belly
    P["tuck"]["_air"] = True
    P["land"] = entrance_pose(-35, -40, -40, 15)
    P["bend"] = entrance_pose(-40, 15, 15, 22)
    P["sweep"] = entrance_pose(-40, -170, -170, -8)
    # the death: a bow, then he sits down cross-legged
    P["bow"] = body_pose(lean=50, armR=-80, armL=-100)
    # moved: he sits on his trouser seat (down 0.34, was 0.45 into the ground), legs level (-88, was -80) and the
    # tail lifted along the ground (25)
    P["sit"] = body_pose(legs=-88, spread=40, lean=0, armR=-80, armL=-100, down=0.30, tail=(25, 0, 0))
    # the face moods on the idle body
    for mood in ("Focus", "Furious", "Shock", "Hurt", "Laugh", "Smug", "Sleepy", "Talk"):
        P["face " + mood] = dict(body_pose(), **face(mood))
    return P


# Pairs meant to touch, and face parts meant to sit half in the head.
IGNORE = [("Tea", "Arm R")]
EMBED = [("Brow L", "Face"), ("Brow R", "Face"), ("Mouth", "Face")]


# Joints that must show no daylight (mudkit.gap_check): from the limb's pivot to points deep in the body (Torso frame),
# the line stays inside the limb, the body or the head the whole way. The shoulder lines fan up under the head, over
# the back, across the chest and down the flank, where pass 3 showed 6-31 cm of daylight. (The notch between cheek and
# shoulder top that opens when he turns his head away is the shoulder line, not a gap, so the head isn't a target.)
def _shoulder(s):
    return [(0, 0.66, 0.08), (0.1 * s, 0.62, -0.08), (0, 0.62, -0.12), (0, 0.62, 0.2), (0.05 * s, 0.5, -0.1),
            (0, 0.4, 0.05), (0, 0.3, 0)]


GAPS = [("Arm L", ["Body", "Face"], "Torso", _shoulder(-1)), ("Arm R", ["Body", "Face"], "Torso", _shoulder(1)),
        ("Face", ["Body"], "Torso", [(0, 0.5, 0.05), (0, 0.55, 0.2)]),
        ("Leg L", ["Body"], "Torso", [(0, -0.3, 0), (0, -0.25, 0.15)]),
        ("Leg R", ["Body"], "Torso", [(0, -0.3, 0), (0, -0.25, 0.15)]),
        ("Tail", ["Body"], "Torso", [(0, -0.3, -0.05)])]


def shots():
    at = (0, 1.05, 0)
    return [("01_front", "idle", (1.8, 1.7, 4.6), at), ("08_face_Furious", "face Furious", (0.6, 1.8, 1.35), (0, 1.7, 0.06))]
