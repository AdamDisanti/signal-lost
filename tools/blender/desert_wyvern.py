# Briarwing, the Thorn Wyvern: a long-necked, two-legged wyvern on its folded wing-arms, overgrown with thornwood,
# with a pair of the ship's wing thruster pods lashed onto its forearms. About 14 m across the wings. See
# docs/desert-bosses.md.
#
# 12-07 (Lawson: the ship's wing bits were "just stapled onto him and offer no benefit"): the hull panels pinned in the
# membranes are gone. Instead it has grafted two of the ship's wing thrusters onto the leading edge of its wings, one
# on top of each forearm, nozzle to the trailing edge, so they push it forward in flight and kick it sideways when one
# fires alone. Thornwood has grown round them to hold them on, and a neon vein runs from the arm into each pod: it feeds
# them its own glow, so the exhaust burns in its phase colour. They are skinned to the forearm alone, so they ride the
# wing rigidly; sockets at each pod's nose and nozzle (ThrusterNoseL/R, ThrusterL/R) tell Briarwing.cs where to put
# the exhaust and which way it points.
import math, os
from mathutils import Vector, Matrix, Euler
import importlib
from bosskit import Boss, srgb, sym, mirror, X, Y, Z
import wyvern_motion
importlib.reload(wyvern_motion)


def build():
    b = Boss("Briarwing")
    b.material("Hide", srgb(70, 54, 44), rough=0.85)
    b.material("Belly", srgb(132, 108, 80), rough=0.85)
    b.material("Scute", srgb(96, 104, 82), rough=0.8)
    b.material("Thorn", srgb(176, 182, 140), rough=0.6, emit=srgb(120, 255, 90), strength=0.0)
    b.material("Membrane", srgb(150, 92, 56), rough=0.9)
    b.material("MembraneDark", srgb(104, 62, 42), rough=0.9)
    b.material("Hull", srgb(176, 182, 188), rough=0.35, metal=0.7)
    b.material("HullDark", srgb(58, 60, 66), rough=0.45, metal=0.8)
    b.material("Trim", srgb(214, 116, 44), rough=0.5, metal=0.2)
    b.material("Lash", srgb(46, 36, 28), rough=0.9)
    b.material("Claw", srgb(36, 32, 30), rough=0.5)
    b.material("Teeth", srgb(230, 220, 192), rough=0.5)
    b.material("Maw", srgb(70, 22, 26), rough=0.8)
    b.material("Eye", srgb(140, 255, 100), emit=srgb(140, 255, 100), strength=4.0)
    b.material("Glow", srgb(120, 255, 90), emit=srgb(120, 255, 90), strength=3.0)
    # Neon bioluminescence (12-06): veins along the wing fingers, glow bulbs down the spine and in the tail club.
    # Unity tints it by phase (green, then magenta).
    b.material("Neon", srgb(120, 255, 140), rough=0.3, emit=srgb(90, 255, 120), strength=6.0)

    # ------------------------------------------------------------ skeleton
    # 12-06 rework: Tail6 (the club), a toe joint per foot, an outer joint in every wing finger (FingerNTip, which the
    # motion pass flexes against the air) and sockets at the finger tips (FingerNEnd; Briarwing.cs hangs its wing
    # trails on Finger3End). Every older bone keeps its name and place: Briarwing.cs, the builder's hitboxes and the
    # look-at all name them.
    b.bone("Root", (0, 0, 0))
    b.bone("Pivot", (0, 0.2, 2.8), "Root")          # spins and rolls turn about the body's middle
    b.bone("Hips", (0, 0.9, 2.7), "Pivot")
    b.bone("Spine", (0, -0.3, 2.95), "Hips")
    b.bone("Chest", (0, -1.3, 3.15), "Spine")
    b.bone("Neck1", (0, -1.9, 3.65), "Chest")
    b.bone("Neck2", (0, -2.4, 4.2), "Neck1")
    b.bone("Neck3", (0, -2.8, 4.75), "Neck2")
    b.bone("Head", (0, -3.05, 5.1), "Neck3")
    b.bone("Jaw", (0, -3.25, 4.87), "Head")
    b.bone("Mouth", (0, -4.65, 4.9), "Head")          # socket: thorns and roars come from here
    tail = [(0, 2.0, 2.65), (0, 3.2, 2.35), (0, 4.4, 2.0), (0, 5.6, 1.68), (0, 6.7, 1.45), (0, 7.2, 1.37)]
    prev = "Hips"
    for i, p in enumerate(tail):
        prev = b.bone("Tail%d" % (i + 1), p, prev)
    for side, s in (("L", 1), ("R", -1)):
        b.bone("Thigh" + side, (0.85 * s, 1.0, 2.5), "Hips")
        b.bone("Shin" + side, (1.05 * s, 0.2, 1.45), "Thigh" + side)
        b.bone("Foot" + side, (1.05 * s, 1.0, 0.5), "Shin" + side)
        b.bone("Toe" + side, (1.07 * s, 0.62, 0.17), "Foot" + side)
        b.bone("WingArm" + side, (1.0 * s, -1.2, 3.25), "Chest")
        b.bone("WingFore" + side, (2.2 * s, -0.4, 3.7), "WingArm" + side)
        b.bone("WingHand" + side, (2.5 * s, -2.4, 0.45), "WingFore" + side)
        wr = Vector((2.5 * s, -2.4, 0.45))
        for f in (1, 2, 3):
            tip = _TIPS[f - 1].copy()
            tip.x *= s
            b.bone("Finger%d%s" % (f, side), wr, "WingHand" + side)
            b.bone("Finger%dTip%s" % (f, side), wr.lerp(tip, _JOINT), "Finger%d%s" % (f, side))
            b.bone("Finger%dEnd%s" % (f, side), tip, "Finger%dTip%s" % (f, side))
        pod = _thruster_frame(s)
        b.bone("ThrusterNose" + side, pod["nose"], "WingFore" + side)
        b.bone("Thruster" + side, pod["exit"], "WingFore" + side)

    # ------------------------------------------------------------ body
    # Sections are smoothed through Catmull-Rom (three times as many) and shaded smooth; thorns, plates and claws stay
    # faceted.
    body = [(2.3, 2.62, 1.1, 1.1), (1.5, 2.72, 1.8, 1.7), (0.6, 2.86, 2.15, 2.0), (-0.4, 3.0, 2.15, 2.1),
            (-1.2, 3.12, 1.9, 2.05), (-1.75, 3.3, 1.4, 1.6), (-2.05, 3.5, 0.95, 1.1)]
    body = resample(body, 3)
    smooth(b.loft("Body", [((0, y, z), w, h) for y, z, w, h in body], X, Z, 18, 2.2,
                  lambda c, k, i: "Belly" if c.z < 2.45 + 0.05 * (1 - c.y) else "Hide",
                  chain=["Hips", "Spine", "Chest"]))
    # belly plates: overlapping bands under the barrel and the chest
    for i, y in enumerate([1.5, 1.0, 0.5, 0.0, -0.5, -1.0, -1.45]):
        sec = min(body, key=lambda q: abs(q[0] - y))
        b.box("BellyPlate%d" % i, (0, y, sec[1] - sec[3] * 0.47), (sec[2] * 0.55, 0.52, 0.08), "Belly",
              rot=(math.radians(8), 0, 0), taper=0.85, chain=["Hips", "Spine", "Chest"])
    # scutes: overlapping plates down the back
    for i, y in enumerate([1.9, 1.3, 0.7, 0.1, -0.5, -1.1, -1.6]):
        zt = 2.62 + (2.0 - y) * 0.12 + 0.9
        b.box("Scute%d" % i, (0, y, zt), (0.9 - 0.04 * abs(i - 3), 0.7, 0.18), "Scute", rot=(math.radians(-12), 0, 0),
              taper=0.7, chain=["Hips", "Spine", "Chest"])
        b.spike("BackThorn%d" % i, (0, y, zt + 0.05), (0, 0.55, 1), 0.9 + 0.35 * (i % 2) + 0.15 * (3 - abs(i - 3)), 0.17,
                "Thorn", n=5, bend=(0, 0.35, 0), segments=2, chain=["Hips", "Spine", "Chest"])
        smooth(b.blob("SpineBulb%d" % i, (0, y - 0.3, zt + 0.12), (0.12, 0.12, 0.1), "Neon", subdiv=2,
                      chain=["Hips", "Spine", "Chest"]))
        for s in (1, -1):
            b.spike("FlankThorn%d%d" % (i, s), (0.62 * s, y + 0.1, zt - 0.45), (0.9 * s, 0.35, 0.6), 0.45, 0.09, "Thorn",
                    n=5, chain=["Hips", "Spine", "Chest"])

    # ------------------------------------------------------------ neck and head
    neck = [(0, -1.5, 3.25, 0.9, 0.95), (0, -1.95, 3.7, 0.78, 0.84), (0, -2.4, 4.22, 0.66, 0.72),
            (0, -2.8, 4.75, 0.58, 0.62), (0, -3.05, 5.08, 0.52, 0.55)]
    nk = resample(neck, 3)
    smooth(b.path("Neck", [q[:3] for q in nk], [(q[3], q[4]) for q in nk], "Hide", n=14, power=2.3,
                  chain=["Chest", "Neck1", "Neck2", "Neck3", "Head"]))
    # throat plates down the underside of the neck
    for i in range(1, len(nk) - 1, 2):
        c = Vector(nk[i][:3])
        d = (Vector(nk[i + 1][:3]) - Vector(nk[i - 1][:3])).normalized()
        u = d.cross(Z).normalized()
        v = u.cross(d).normalized()
        if v.z < 0:
            v = -v
        b.box("ThroatPlate%d" % i, c - v * nk[i][4] * 0.93, (nk[i][3] * 0.9, 0.34, 0.07), "Belly",
              rot=(-math.atan2(d.z, -d.y), 0, 0), taper=0.8, chain=["Chest", "Neck1", "Neck2", "Neck3", "Head"])
    for i, (x, y, z, _, _) in enumerate(neck[1:]):
        b.spike("NeckThorn%d" % i, (0, y + 0.1, z + 0.45 - 0.05 * i), (0, 0.8, 0.8), 0.75 - 0.08 * i, 0.12, "Thorn",
                n=5, bend=(0, 0.3, -0.1), segments=2, chain=["Chest", "Neck1", "Neck2", "Neck3", "Head"])
        for s in (1, -1):
            b.spike("NeckSide%d%d" % (i, s), (0.36 * s, y + 0.05, z + 0.12), (0.8 * s, 0.5, 0.4), 0.32, 0.06, "Thorn",
                    chain=["Chest", "Neck1", "Neck2", "Neck3", "Head"])
    # skull: a long wedge with a heavy brow, scaled up about the head joint
    HS = 1.3
    HEAD = Vector((0, -3.05, 5.1))
    hp = lambda p: HEAD + (Vector(p) - HEAD) * HS
    skull = resample([(0, -2.85, 5.18, 0.78, 0.72), (0, -3.2, 5.22, 0.84, 0.66), (0, -3.65, 5.12, 0.7, 0.5),
                      (0, -4.1, 5.0, 0.52, 0.36), (0, -4.5, 4.92, 0.34, 0.24)], 2)
    smooth(b.loft("Skull", [(hp(q[:3]), q[3] * HS, q[4] * HS) for q in skull], X, Z, 14, 2.6,
                  lambda c, k, i: "Maw" if 0 <= k < len(skull) - 1 and c.z < hp(skull[k][:3]).z - 0.18 else "Hide",
                  bone="Head"))
    for s in (1, -1):
        b.box("Brow%d" % s, hp((0.34 * s, -3.4, 5.4)), (0.16, 0.62, 0.12), "Hide",
              rot=(math.radians(14), 0, math.radians(-16 * s)), taper=0.6, bone="Head")
        for t in range(3):
            b.spike("BrowThorn%d%d" % (s, t), hp((0.36 * s, -3.6 + 0.2 * t, 5.43)), (0.5 * s, 0.7, 0.7),
                    0.3 + 0.1 * t, 0.06, "Thorn", bone="Head")
        smooth(b.blob("Eye%d" % s, hp((0.37 * s, -3.5, 5.28)), (0.1, 0.16, 0.09), "Eye", subdiv=2, bone="Head"))
        b.spike("Horn%d" % s, hp((0.3 * s, -2.95, 5.45)), (0.35 * s, 1, 0.55), 2.0, 0.2, "Thorn", n=6, segments=4,
                bend=(0, 0.1, -0.5), bone="Head")
        b.spike("HornSmall%d" % s, hp((0.42 * s, -3.15, 5.35)), (1 * s, 0.6, 0.3), 0.8, 0.1, "Thorn", n=5, segments=2,
                bone="Head")
        b.spike("CheekThorn%d" % s, hp((0.38 * s, -3.0, 4.98)), (1 * s, 0.7, -0.2), 0.65, 0.1, "Thorn", n=5, bone="Head")
        for t in range(4):   # upper teeth
            b.spike("Tooth%d%d" % (s, t), hp((0.24 * s - 0.04 * t * s, -3.75 - 0.18 * t, 4.95 - 0.02 * t)), (0, -0.1, -1),
                    0.16, 0.045, "Teeth", n=4, bone="Head")
    b.spike("NoseThorn", hp((0, -4.3, 5.03)), (0, -0.4, 1), 0.38, 0.07, "Thorn", n=5, bone="Head")
    jaw = resample([(0, -3.0, 4.86, 0.62, 0.32), (0, -3.6, 4.8, 0.56, 0.26), (0, -4.1, 4.78, 0.4, 0.2),
                    (0, -4.45, 4.78, 0.26, 0.14)], 2)
    smooth(b.loft("Jaw", [(hp(q[:3]), q[3] * HS, q[4] * HS) for q in jaw], X, Z, 10, 2.2,
                  lambda c, k, i: "Maw" if 0 <= k < len(jaw) - 1 and c.z > hp(jaw[k][:3]).z + 0.08 else "Hide",
                  bone="Jaw"))
    smooth(b.loft("Tongue", [(hp((0, -3.15, 4.9)), 0.3, 0.07), (hp((0, -3.7, 4.86)), 0.26, 0.06),
                             (hp((0, -4.1, 4.85)), 0.14, 0.04)], X, Z, 8, 2.0, "Maw", bone="Jaw"))
    for s in (1, -1):
        for t in range(3):
            b.spike("LowTooth%d%d" % (s, t), hp((0.2 * s - 0.04 * t * s, -3.7 - 0.2 * t, 4.88)), (0, 0, 1), 0.13, 0.04,
                    "Teeth", n=4, bone="Jaw")
        b.spike("ChinThorn%d" % s, hp((0.2 * s, -3.4, 4.68)), (0.4 * s, 0.3, -1), 0.35, 0.06, "Thorn", bone="Jaw")
    smooth(b.blob("ThroatGlow", hp((0, -3.35, 4.98)), (0.18, 0.35, 0.1), "Glow", subdiv=2, bone="Head"))

    # ------------------------------------------------------------ tail
    tchain = ["Hips", "Tail1", "Tail2", "Tail3", "Tail4", "Tail5", "Tail6"]
    tpts = resample([(0, 1.9, 2.66, 0.62)] + [(x, y, z, r) for (x, y, z), r in zip(tail[:5], [0.55, 0.45, 0.35, 0.26, 0.18])]
                    + [(0, 7.6, 1.3, 0.12)], 4)
    smooth(b.path("Tail", [q[:3] for q in tpts], [q[3] for q in tpts], "Hide", n=12, power=2.2, chain=tchain))
    for i in range(1, 6):
        x, y, z = tail[i - 1]
        r = [0.55, 0.45, 0.35, 0.26, 0.18][i - 1]
        b.spike("TailThorn%d" % i, (0, y, z + r * 0.9), (0, 0.7, 1), 0.7 - 0.08 * i, 0.12 - 0.012 * i, "Thorn",
                n=5, bend=(0, 0.3, 0), segments=2, chain=tchain)
        for s in (1, -1):
            b.spike("TailSide%d%d" % (i, s), (r * 0.85 * s, y + 0.2, z + 0.1), (1 * s, 0.45, 0.3), 0.45 - 0.04 * i, 0.07,
                    "Thorn", chain=tchain)
        if i < 5:   # small dorsal thorns between the big ones
            xm, ym, zm = Vector(tail[i - 1]).lerp(Vector(tail[i]), 0.5)
            b.spike("TailNub%d" % i, (0, ym, zm + r * 0.82), (0, 0.6, 1), 0.3, 0.06, "Thorn", chain=tchain)
    for k, d in enumerate([(0, 1, 0.2), (0.8, 0.6, 0.5), (-0.8, 0.6, 0.5), (0.7, 0.7, -0.4), (-0.7, 0.7, -0.4), (0, 0.5, 1)]):
        b.spike("TailClub%d" % k, (0, 7.45, 1.32), d, 0.9 if k == 0 else 0.6, 0.11, "Thorn", n=5, segments=2,
                bone="Tail6")
    smooth(b.blob("TailClubGlow", (0, 7.45, 1.32), (0.26, 0.3, 0.26), "Neon", subdiv=2, bone="Tail6"))

    # ------------------------------------------------------------ legs and wings, each side
    for side, s in (("L", 1), ("R", -1)):
        hip, knee, ankle, toe = (Vector((0.85 * s, 1.0, 2.5)), Vector((1.05 * s, 0.2, 1.45)), Vector((1.05 * s, 1.0, 0.5)),
                                 Vector((1.07 * s, 0.62, 0.17)))
        smooth(b.blob("Thigh" + side, (0.95 * s, 0.75, 2.15), (0.52, 0.88, 0.82), "Hide", subdiv=3,
                      rot=(math.radians(35), 0, 0), bone="Thigh" + side))
        smooth(b.path("ThighBone" + side, [hip, hip.lerp(knee, 0.5) + Vector((0.04 * s, -0.05, 0)), knee],
                      [0.42, 0.4, 0.3], "Hide", n=12, chain=["Thigh" + side, "Shin" + side], blend=0.2))
        smooth(b.path("Shin" + side, [knee, knee.lerp(ankle, 0.35) + Vector((0, 0.04, 0)), ankle],
                      [0.29, 0.24, 0.18], "Hide", n=10, chain=["Shin" + side, "Foot" + side], blend=0.2))
        b.spike("KneeThorn" + side, (1.08 * s, 0.05, 1.5), (0.2 * s, -1, 0.3), 0.5, 0.09, "Thorn", n=5, bone="Shin" + side)
        smooth(b.path("Foot" + side, [ankle, ankle.lerp(toe, 0.5), toe], [0.18, 0.17, 0.19], "Hide", n=10,
                      chain=["Foot" + side, "Toe" + side], blend=0.25))
        for t, dx in enumerate((-0.2, 0, 0.2)):
            root = toe + Vector((dx * s * 0.6, 0, 0))
            end = toe + Vector((dx * s, -0.42 + 0.06 * abs(dx) * 5, -0.07))
            smooth(b.path("Toe%s%d" % (side, t), [root, root.lerp(end, 0.5) + Vector((0, 0, 0.03)), end],
                          [0.1, 0.085, 0.065], "Hide", n=8, bone="Toe" + side))
            b.spike("Talon%s%d" % (side, t), end, (dx * s, -1, 0.05), 0.42, 0.075, "Claw", n=5, segments=2,
                    bend=(0, 0, -0.25), bone="Toe" + side)
        b.spike("Spur" + side, (ankle[0], ankle[1] + 0.1, 0.45), (0, 1, -0.3), 0.35, 0.06, "Claw", n=5, bone="Foot" + side)

        sh, el, wr = Vector((1.0 * s, -1.2, 3.25)), Vector((2.2 * s, -0.4, 3.7)), Vector((2.5 * s, -2.4, 0.45))
        smooth(b.path("WingArm" + side, [sh, sh.lerp(el, 0.45) + Vector((0, 0.05, 0.08)), el], [0.44, 0.38, 0.28],
                      "Hide", n=12, chain=["WingArm" + side, "WingFore" + side], blend=0.25))
        smooth(b.path("WingFore" + side, [el, el.lerp(wr, 0.3) + Vector((0.05 * s, 0, 0)), el.lerp(wr, 0.7), wr],
                      [0.27, 0.24, 0.19, 0.16], "Hide", n=10, chain=["WingFore" + side, "WingHand" + side], blend=0.15))
        smooth(b.blob("Wrist" + side, wr + Vector((0, 0, 0.1)), (0.25, 0.27, 0.23), "Hide", subdiv=2,
                      bone="WingHand" + side))
        b.spike("ElbowThorn" + side, el + Vector((0, 0.1, 0.2)), (0.3 * s, 0.6, 1), 0.9, 0.12, "Thorn", n=5, segments=2,
                bend=(0, 0.4, 0), bone="WingFore" + side)
        b.spike("ThumbClaw" + side, wr + Vector((0, -0.15, 0.05)), (0.1 * s, -1, -0.25), 0.75, 0.1, "Claw", n=5,
                segments=2, bend=(0, 0, -0.4), bone="WingHand" + side)
        tips = []
        for f in range(3):
            tip = _TIPS[f].copy()
            tip.x *= s
            tips.append(tip)
        for f, tip in enumerate(tips):
            name = "Finger%d%s" % (f + 1, side)
            fch = [name, "Finger%dTip%s" % (f + 1, side)]
            base = wr + Vector((0, 0, 0.15))
            smooth(b.path(name, [base, base.lerp(tip, _JOINT), tip], [0.11, 0.075, 0.035], "Hide", n=8, chain=fch,
                          blend=0.3))
            # a neon vein along the finger's top edge
            smooth(b.path(name + "Vein", [wr + Vector((0, 0, 0.24)), wr.lerp(tip, _JOINT) + Vector((0, 0, 0.16)),
                                          tip + Vector((0, 0, 0.05))], [0.045, 0.034, 0.02], "Neon", n=6, chain=fch,
                          blend=0.3))
            for k in (0.35, 0.65):
                p = wr.lerp(tip, k)
                b.spike("FingerThorn%d%s%d" % (f, side, int(k * 10)), p, (0.4 * s, 0.6, 0.6), 0.35, 0.05, "Thorn",
                        bone=fch[0] if k < _JOINT else fch[1])
        membrane(b, side, s, wr, el, tips)
        thruster_pod(b, side, s)
    return b


# ------------------------------------------------------------ the wing thrusters (12-07)
# Rest-pose frame of the left pod (mirrored for the right): the forearm's direction, the wing's chord at the forearm
# (toward the trailing edge: straight back once the wing is spread) and the wing's upper face (its normal).
_POD_AT, _POD_LEN, _POD_R = 0.3, 1.9, 0.36
# 12-07 (Lawson: "style the thrusters ... to be flatter ... so that they fit more in line with the wings"): the pods
# were round nacelles standing half a metre proud of the wing. Now a flat fairing: squashed to under half its depth
# through the wing (_POD_FLAT, along the wing's normal), a little wider along the span (_POD_WIDE), sat down on the arm.
_POD_FLAT, _POD_WIDE, _POD_LIFT = 0.42, 1.25, 0.22


def _thruster_frame(s):
    el, wr, rear = _EL.copy(), _WR.copy(), _TIPS[2].copy()
    along = (wr - el).normalized()
    chord = (rear - el) - along * (rear - el).dot(along)
    chord.normalize()
    up = along.cross(chord).normalized()
    centre = el.lerp(wr, _POD_AT) + up * _POD_LIFT - chord * 0.1
    m = lambda v: Vector((v.x * s, v.y, v.z))
    return {"along": m(along), "chord": m(chord), "up": m(up), "centre": m(centre),
            "nose": m(centre - chord * _POD_LEN * 0.5), "exit": m(centre + chord * _POD_LEN * 0.5),
            "arm": m(el.lerp(wr, _POD_AT)), "arm2": m(el.lerp(wr, _POD_AT + 0.22))}


def thruster_pod(b, side, s):
    f = _thruster_frame(s)
    bone = "WingFore" + side
    chord, up, nose = f["chord"], f["up"], f["nose"]
    side_v = chord.cross(up).normalized()
    at = lambda t, r=0.0, a=0.0: nose + chord * (_POD_LEN * t) + (up * (math.cos(a) * _POD_FLAT) + side_v * (math.sin(a) * _POD_WIDE)) * r
    # The nacelle: an intake lip, a fat body, a waist and a flared nozzle bell. A trim band round its middle.
    prof = [(0.0, 0.25), (0.05, 0.31), (0.18, 0.35), (0.5, 0.36), (0.74, 0.34), (0.86, 0.28), (0.92, 0.26), (1.0, 0.33)]
    secs = [(at(t), r * 2 * _POD_R / 0.36 * _POD_FLAT, r * 2 * _POD_R / 0.36 * _POD_WIDE, up, side_v) for t, r in prof]
    smooth(b.loft("ThrusterPod" + side, secs, up, side_v, 18, 2.0,
                  lambda c, k, i: "HullDark" if k >= 5 else ("Trim" if k == 2 else "Hull"), cap_start=False, cap_end=False,
                  bone=bone))
    # The intake fan (dark) and the nozzle's burning heart (neon: Unity tints it with the phase).
    b.loft("ThrusterFan" + side, [(at(0.06), 0.56 * _POD_FLAT, 0.56 * _POD_WIDE, up, side_v), (at(0.09), 0.56 * _POD_FLAT, 0.56 * _POD_WIDE, up, side_v)], up, side_v, 14,
           2.0, "HullDark", bone=bone)
    b.loft("ThrusterSpinner" + side, [(at(0.02), 0.16 * _POD_FLAT, 0.16 * _POD_WIDE, up, side_v), (at(0.1), 0.02, 0.02, up, side_v)], up, side_v,
           10, 2.0, "Hull", bone=bone)
    smooth(b.loft("ThrusterGlow" + side, [(at(0.88), 0.44 * _POD_FLAT, 0.44 * _POD_WIDE, up, side_v), (at(0.95), 0.4 * _POD_FLAT, 0.4 * _POD_WIDE, up, side_v)], up, side_v,
                  14, 2.0, "Neon", bone=bone))
    # Two stabiliser fins on the top, like the ship's.
    for k, a in enumerate((-0.6, 0.6)):
        b.spike("ThrusterFin%s%d" % (side, k), at(0.7, _POD_R * 0.9, a), (up * math.cos(a) + side_v * math.sin(a)) * 0.2 + chord,
                0.45, 0.1, "Hull", n=3, bone=bone)   # laid back along the fairing, not standing up
    # Struts from the forearm up into the pod's belly.
    for k, (t, arm) in enumerate(((0.32, f["arm"]), (0.66, f["arm2"]))):
        b.path("ThrusterStrut%s%d" % (side, k), [arm + up * 0.1, at(t, _POD_R * 0.7, math.pi)], [(0.07, 0.2), (0.06, 0.16)],
               "HullDark", n=8, power=3.0, bone=bone)
    # Thornwood grown round pod and arm to hold it on, with a few thorns sticking out of the lashings.
    for k, t in enumerate((0.26, 0.62)):
        ring = [at(t, _POD_R + 0.04, 2 * math.pi * i / 12) for i in range(13)]
        b.path("ThrusterLash%s%d" % (side, k), ring, 0.05, "Lash", n=6, bone=bone)
        b.path("ThrusterVine%s%d" % (side, k), [at(t, _POD_R, math.pi), f["arm"].lerp(f["arm2"], k) + up * 0.05,
                                                f["arm"].lerp(f["arm2"], k) - up * 0.3 + chord * 0.15],
               [0.06, 0.07, 0.04], "Lash", n=6, bone=bone)
        for j, a in enumerate((0.9, 2.4, -1.6)):
            out = up * math.cos(a) + side_v * math.sin(a)
            b.spike("ThrusterThorn%s%d%d" % (side, k, j), at(t, _POD_R + 0.06, a), out + chord * 0.4, 0.32, 0.05, "Thorn",
                    bone=bone)
    # The neon vein feeding it: out of the arm and into the pod's back.
    smooth(b.path("ThrusterFeed" + side, [f["arm2"] + up * 0.05, f["arm2"].lerp(at(0.78), 0.5) + up * 0.15,
                                          at(0.78, _POD_R * 0.9, 0.0)], [0.05, 0.045, 0.04], "Neon", n=6, bone=bone))



# ------------------------------------------------------------ wing poses for flight
# The wings rest folded like a bat's: the forearm runs down to the knuckle the wyvern walks on and the three fingers
# fold straight back up along it. Opening one for flight means turning every joint a long way, so flight poses are
# solved here from what the wing should do (its stroke angle, sweep and fold) instead of being typed as joint angles.
# Left wing, Blender axes: out = +X, back = +Y, up = +Z. Rest points are the skeleton's (see build()).
_SH, _EL, _WR = Vector((1.0, -1.2, 3.25)), Vector((2.2, -0.4, 3.7)), Vector((2.5, -2.4, 0.45))
_TIPS = [Vector((3.0, 0.4, 4.9)), Vector((3.9, 2.3, 3.7)), Vector((3.3, 3.6, 1.9))]
# Bone axes: local X = world X, local Y = world up, local Z = world forward (-Y).
_B = Matrix(((1, 0, 0), (0, 0, -1), (0, 1, 0)))
# Directions of the arm, forearm and three fingers, spread flat (the downstroke) and folded (the upstroke).
# Spread, the leading edge sweeps back about 35 degrees (a span of about 19 m); folded, the wrist tucks in behind the
# shoulder and the fingers lie back and up along the body.
# 12-06 (Lawson: in flight the wings "arn't correctly fully extended out and still somewhat folded"): spread is now
# fanned right out: the forearm nearly straight out from the elbow, the leading finger straight out (a little
# forward), the middle one out and back, the last one back toward the hips. Was a narrow, swept-back arrow.
# 12-07 (Lawson: "the front part of his wings dont correctly extend and are folded"): the leading edge zig-zagged even
# spread (arm forward, forearm 25 degrees back from it, leading finger 21 degrees forward again), which from below read
# as a folded wing. Arm, forearm and leading finger now run nearly in one line, swept back a little.
_SPREAD = [Vector((1, -0.04, 0.1)), Vector((1, 0.1, 0.03)), Vector((1, 0.04, 0.03)), Vector((0.78, 0.62, 0)), Vector((0.42, 0.9, 0))]
_FOLDED = [Vector((0.5, 0.2, 0.84)), Vector((0.3, 0.94, -0.18)), Vector((0.15, 0.75, 0.65)), Vector((0.05, 0.8, 0.6)), Vector((-0.05, 0.85, 0.5))]
_JOINT = 0.55   # the outer finger joints (FingerNTip) sit this far from the wrist to the tip


def _frame(u, n):
    u = u.normalized()
    n = (n - u * u.dot(n)).normalized()
    return Matrix((u, n, u.cross(n))).transposed()


def _degrees(rel, near=None):
    local = _B.inverted() @ rel @ _B
    e = local.to_euler('XYZ', Euler([math.radians(a) for a in near], 'XYZ')) if near else local.to_euler('XYZ')
    return tuple(round(math.degrees(a), 2) for a in e)


def wing_pose(elevation, sweep=0.0, fold=0.0, twist=0.0, curl=0.0, near=None):
    """Joint angles (left and right) for a wing raised `elevation` degrees above level (negative: below), swept
    `sweep` degrees forward, folded 0 (spread) to 1 (tucked for the upstroke), twisted `twist` degrees about its span
    (+ leading edge up) and with the finger tips curled `curl` degrees by the air. `near`: a previous pose, so
    successive keys take the closest angles and the blend between them doesn't swing round the long way."""
    stroke = (Matrix.Rotation(math.radians(-sweep), 3, 'Z') @ Matrix.Rotation(math.radians(-elevation), 3, 'Y')
              @ Matrix.Rotation(math.radians(twist), 3, 'X'))
    up = stroke @ Vector((0, 0, 1))
    rest = [_EL - _SH, _WR - _EL] + [t - _WR for t in _TIPS]
    rest_n = (_TIPS[0] - _WR).cross(_TIPS[1] - _WR).normalized()
    if rest_n.x < 0:
        rest_n = -rest_n
    world = []
    for i, (a, b) in enumerate(zip(_SPREAD, _FOLDED)):
        d = a.normalized().slerp(b.normalized(), fold)
        d = stroke @ d
        if i >= 2 and curl:
            d = Matrix.Rotation(math.radians(-curl), 3, stroke @ Vector((0, 1, 0))) @ d
        world.append(_frame(d, up) @ _frame(rest[i], rest_n).inverted())
    arm, fore, f1, f2, f3 = world
    hand = f2
    n = near or {}
    pose = {"WingArmL": _degrees(arm, n.get("WingArmL")), "WingForeL": _degrees(arm.inverted() @ fore, n.get("WingForeL")),
            "WingHandL": _degrees(fore.inverted() @ hand, n.get("WingHandL")),
            "Finger1L": _degrees(hand.inverted() @ f1, n.get("Finger1L")), "Finger2L": (0, 0, 0),
            "Finger3L": _degrees(hand.inverted() @ f3, n.get("Finger3L"))}
    return sym(pose)


def _ease(a, b, t):
    t = max(0.0, min(1.0, t))
    return a + (b - a) * (0.5 - 0.5 * math.cos(math.pi * t))


def stroke(t, down, top=50.0, bottom=-38.0, sweep=16.0, fold=0.3, bob=0.3, back=-6.0):
    """One wingbeat sampled at phase t (0-1): the downstroke takes the first `down` of it. Returns the wing's
    (elevation, sweep, fold, twist, curl) and the body's bob in metres (it rises through the downstroke, peaks just
    after it, and sinks through the upstroke)."""
    if t < down:
        u = t / down
        elev = _ease(top, bottom, u)
        sw = _ease(0.0, sweep, u)
        fl = 0.0
        tw = -6.0
        curl = 12.0 * math.sin(math.pi * u)
    else:
        u = (t - down) / (1.0 - down)
        elev = _ease(bottom, top, u)
        sw = _ease(sweep, back, u * 1.6) if u < 0.62 else _ease(back, 0.0, (u - 0.62) / 0.38)
        # 12-06: folded briefly through the middle of the upstroke and open again before the top (it was held
        # folded for most of the beat, so in flight the wings looked half shut).
        fl = _ease(0.0, fold, u / 0.4) if u < 0.4 else _ease(fold, 0.0, (u - 0.4) / 0.42)
        tw = 6.0
        curl = 0.0
    # The body: lowest at the top of the stroke, highest a little after the bottom.
    return (elev, sw, fl, tw, curl), bob * math.cos(2 * math.pi * (t - down * 1.3))


def blend(a, b, start, end, step=2):
    """Keys from pose `a` at frame `start` to pose `b` at frame `end`, every `step` frames, turning each joint the short
    way (a quaternion blend). Key-frame curves between far-apart joint angles swing the wings round the long way."""
    keys = []
    bones = set(a) | set(b)
    near = {}
    for f in range(start, end + 1, step):
        t = (f - start) / float(end - start)
        t = 0.5 - 0.5 * math.cos(math.pi * t)
        pose = {}
        for k in bones:
            va, vb = a.get(k, (0, 0, 0)), b.get(k, (0, 0, 0))
            if k == "Root@":
                pose[k] = tuple(x + (y - x) * t for x, y in zip(va, vb))
                continue
            qa = Euler([math.radians(x) for x in va], 'XYZ').to_quaternion()
            qb = Euler([math.radians(x) for x in vb], 'XYZ').to_quaternion()
            q = qa.slerp(qb, t)
            e = q.to_euler('XYZ', Euler([math.radians(x) for x in near[k]], 'XYZ')) if k in near else q.to_euler('XYZ')
            pose[k] = near[k] = tuple(round(math.degrees(x), 2) for x in e)
        keys.append((f, pose))
    if keys[-1][0] != end:
        keys.append((end, dict(b)))
    return keys

# ------------------------------------------------------------ model helpers (12-06)
def resample(points, per=3):
    """Catmull-Rom through tuples of numbers (a centre and its sizes), with per - 1 new tuples between each pair."""
    pts = [tuple(float(x) for x in p) for p in points]
    out = []
    n = len(pts)
    for i in range(n - 1):
        p0, p1, p2, p3 = pts[max(i - 1, 0)], pts[i], pts[i + 1], pts[min(i + 2, n - 1)]
        for k in range(per):
            t = k / per
            t2, t3 = t * t, t * t * t
            out.append(tuple(0.5 * (2 * b + (-a + c) * t + (2 * a - 5 * b + 4 * c - d) * t2 + (-a + 3 * b - 3 * c + d) * t3)
                             for a, b, c, d in zip(p0, p1, p2, p3)))
    out.append(pts[-1])
    return out


def smooth(ob):
    """Smooth shading on a part's quads and triangles (its end caps, n-gons, stay flat)."""
    for poly in ob.data.polygons:
        if len(poly.vertices) <= 4:
            poly.use_smooth = True
    return ob


def _step(x):
    x = max(0.0, min(1.0, x))
    return x * x * (3 - 2 * x)


def membrane(b, side, s, wr, el, tips, rows=7, camber=0.16):
    """A wing's membrane: a fan from the wrist to its rim (the three finger tips, the ragged trailing edge, the flank
    and the elbow), cut into `rows` rows so it can bend. Weights run smoothly from the hand at the wrist out to the
    finger joints, then to the outer finger joints (FingerNTip) at the rim, so the membrane flexes with them. Between
    the fingers it is cambered (bellied out) a little."""
    hipside, chestside = Vector((0.85 * s, 1.2, 2.75)), Vector((1.0 * s, -0.9, 3.2))
    w = wr + Vector((0, 0, 0.2))
    f1, f2, f3 = tips
    m12 = f1.lerp(f2, 0.5).lerp(w, 0.28)
    m23 = f2.lerp(f3, 0.5).lerp(w, 0.3)
    m3h = f3.lerp(hipside, 0.5).lerp(w, 0.22)
    rag = [f1.lerp(m12, 0.55) + Vector((0, 0, -0.2)), f2.lerp(m23, 0.5) + Vector((0, 0.25, -0.15))]
    H = "WingHand" + side
    F = ["Finger%d%s" % (k, side) for k in (1, 2, 3)]
    # the rim, in order round the wing: (point, weights there, camber between the fingers)
    rim = [(f1, [(F[0], 1)], 0.0), (rag[0], [(F[0], 0.75), (F[1], 0.25)], 0.87), (m12, [(F[0], 0.5), (F[1], 0.5)], 0.87),
           (f2, [(F[1], 1)], 0.0), (rag[1], [(F[1], 0.75), (F[2], 0.25)], 0.8), (m23, [(F[1], 0.5), (F[2], 0.5)], 0.8),
           (f3, [(F[2], 1)], 0.0), (m3h, [(F[2], 0.5), ("Hips", 0.5)], 1.0), (hipside, [("Hips", 1)], 0.0),
           (chestside, [("Chest", 1)], 0.0), (el, [("WingFore" + side, 1)], 0.5)]
    n0 = (f1 - w).cross(f2 - w).normalized()
    if n0.x * s < 0:
        n0 = -n0

    def spoke(cw, t):
        """Weights at a fraction t of the way from the wrist out to a rim point with weights cw."""
        h = _step(t / 0.3)
        g = _step((t - (_JOINT - 0.12)) / 0.24)
        out = {H: 1 - h}
        for bone, wt in cw:
            if bone.startswith("Finger"):
                out[bone] = out.get(bone, 0) + h * wt * (1 - g)
                tip = bone[:-1] + "Tip" + side
                out[tip] = out.get(tip, 0) + h * wt * g
            else:
                out[bone] = out.get(bone, 0) + h * wt
        return out

    verts, weights, index = [], [], {}

    def vert(key, p, ws):
        if key not in index:
            total = sum(ws.values())
            index[key] = len(verts)
            verts.append(p)
            weights.append([(k, v / total) for k, v in ws.items() if v / total > 0.002])
        return index[key]

    faces = []
    n = len(rim)
    for c in range(n):
        (pa, wa, ca), (pb, wb, cb) = rim[c], rim[(c + 1) % n]
        grid = {}
        for i in range(rows + 1):
            r = i / rows
            for j in range(i + 1):
                t = j / i if i else 0.0
                if i == 0:
                    key = ("w",)
                elif j == 0:
                    key = ("spoke", c, i)
                elif j == i:
                    key = ("spoke", (c + 1) % n, i)
                else:
                    key = ("in", c, i, j)
                p = w + ((pa - w) * (1 - t) + (pb - w) * t) * r
                p = p + n0 * (camber * (pa - pb).length * 0.35 * math.sin(0.5 * math.pi * r) * (ca * (1 - t) + cb * t))
                ws = {}
                for k, v in spoke(wa, r).items():
                    ws[k] = ws.get(k, 0) + v * (1 - t)
                for k, v in spoke(wb, r).items():
                    ws[k] = ws.get(k, 0) + v * t
                grid[i, j] = vert(key, p, ws)
        for i in range(rows):
            for j in range(i + 1):
                faces.append((grid[i, j], grid[i + 1, j], grid[i + 1, j + 1]))
                if j < i:
                    faces.append((grid[i, j], grid[i + 1, j + 1], grid[i, j + 1]))
    if s < 0:
        faces = [tuple(reversed(f)) for f in faces]
    smooth(b.sheet("Membrane" + side, verts, faces, "Membrane", weights))


# ------------------------------------------------------------ animation
STANCE = {}


def animate(b):
    rig = wyvern_motion.Rig(b)
    # Every deforming bone is keyed in every clip (the sockets, Mouth and FingerNEnd, never move on their own).
    b.base = {name: (0, 0, 0) for name in b.order if name != "Mouth" and "End" not in name}
    b.base["Root@"] = (0, 0, 0)

    def tail_wave(t, amp, phase=0.0):
        return {"Tail%d" % (i + 1): (2 * math.sin(t + i * 0.5 + phase), amp * math.sin(t + phase - i * 0.6), 0) for i in range(6)}

    # ---- Locomotion (12-06): the feet and the wing-knuckles stay planted while they bear weight (wyvern_motion.gait
    # solves the legs and arms every frame), the body rides over them, and the neck and tail answer through the motion
    # pass's springs.
    # Idle (4 s): breathing, a slow shift of weight from foot to foot, looking about, the tail swaying.
    def idle_body(t):
        a = 2 * math.pi * t
        breath, shift = math.sin(2 * a), math.sin(a)
        look = math.sin(a + 0.4) * 0.8 + 0.35 * math.sin(3 * a)
        p = {"Root@": (0.08 * shift, -0.04 + 0.03 * breath, 0.02 * math.sin(2 * a + 1)),
             "Hips": (0.6 * breath, 2 * shift, -1.6 * shift), "Spine": (-0.6 * breath, -0.6 * shift, 0),
             "Chest": (-1.8 * breath, -1.4 * shift, 1.2 * shift),
             "Neck1": (-1.5 * breath + 2 * math.sin(a + 0.8), 5 * look, 0), "Neck2": (1.5 * math.sin(a + 1.2), 4 * look, 0),
             "Neck3": (1.0 * math.sin(a + 1.6), 3 * look, 0),
             "Head": (2 * math.sin(a + 1.8) + 1.2 * breath, 6 * look, 2.5 * math.sin(a)),
             "Jaw": (-3 - 4 * max(0.0, breath), 0, 0)}
        p.update(tail_wave(a, 7, 0.3))
        p.update(sym({"Finger2L": (0, 2.5 * math.sin(2 * a), 0), "Finger3L": (0, 1.5 * math.sin(2 * a + 0.5), 0)}))
        return p
    b.clip("Idle", wyvern_motion.gait(rig, 120, 0.0, 1.0, {"FootL": 0, "FootR": 0, "HandL": 0, "HandR": 0}, 0, idle_body),
           loop=True)

    # Walk (1.2 s a cycle at 3.4 m/s): a lateral-sequence knuckle-walk, left foot, left hand, right foot, right hand,
    # each on the ground 62% of the time. The body dips as each foot lands, sways over the planted side, the hips and
    # shoulders twist against each other and the head stays steady.
    def walk_body(t):
        a = 2 * math.pi * t
        hy, cy = 4 * math.sin(a), -3.5 * math.cos(a)
        p = {"Root@": (0.07 * math.sin(a + 0.4), -0.07 - 0.05 * math.cos(2 * a - 0.3), 0),
             "Hips": (0.8 * math.cos(2 * a), hy, -3 * math.sin(a)), "Spine": (0, -0.4 * hy, 0),
             "Chest": (-1.2 * math.cos(2 * a), cy, 2.5 * math.cos(a)),
             "Neck1": (4 + 1.5 * math.cos(2 * a), -0.6 * cy, 0), "Neck2": (-2, -0.3 * cy, 0), "Neck3": (-1, 0, 0),
             "Head": (-1 - 2 * math.cos(2 * a - 0.3), -0.7 * (hy * 0.6 + cy * 0.1), -1.5 * math.cos(a)), "Jaw": (-4, 0, 0)}
        p.update({"Tail%d" % (i + 1): (1.5 * math.sin(2 * a - i * 0.6), -4 * math.sin(a - 0.5 - i * 0.55), 0)
                  for i in range(6)})
        return p
    b.clip("Walk", wyvern_motion.gait(rig, 36, 3.4, 0.62, {"FootL": 0.0, "HandL": 0.25, "FootR": 0.5, "HandR": 0.75},
                                      0.42, walk_body, fore_lift=0.55, fore_duty=0.5, fore_shift=0.35), loop=True)

    # Run (0.67 s a cycle at 7.5 m/s): a gallop. The hind feet land a beat apart, then the wing-knuckles; the back flexes
    # and stretches with each bound, the body leans in and is off the ground between the knuckles and the feet.
    def run_body(t):
        a = 2 * math.pi * t
        flex = math.sin(a + 0.3)
        p = {"Root@": (0.04 * math.sin(a), -0.16 + 0.15 * math.cos(a - 1.3), 0), "Pivot": (3, 0, 0),
             "Hips": (8 * flex, 3 * math.sin(a), -2 * math.sin(a)), "Spine": (-3 * flex, 0, 0),
             "Chest": (-7 * flex, -3 * math.sin(a), 2 * math.sin(a)),
             "Neck1": (12 + 7 * math.sin(a - 0.7), 0, 0), "Neck2": (-5 - 2 * math.sin(a - 1.0), 0, 0), "Neck3": (-4, 0, 0),
             "Head": (-12 - 5 * math.sin(a - 0.9), -2 * math.sin(a), 0), "Jaw": (-10 - 8 * max(0.0, math.sin(a + 1)), 0, 0)}
        p.update({"Tail%d" % (i + 1): (6 + 4 * math.sin(a - 0.9 - i * 0.6), 3 * math.sin(a - i * 0.5), 0) for i in range(6)})
        p.update(sym({"Finger1L": (0, -6, 0), "Finger2L": (0, -8, 0), "Finger3L": (0, -10, 0)}))
        return p
    b.clip("Run", wyvern_motion.gait(rig, 20, 7.5, 0.4, {"FootL": 0.0, "FootR": 0.1, "HandR": 0.5, "HandL": 0.6},
                                     0.6, run_body, fore_lift=0.75, push=45.0, fore_duty=0.3, fore_shift=1.0), loop=True)

    spread = sym({"WingArmL": (-10, 10, 55), "WingForeL": (-20, 0, 40), "WingHandL": (40, 0, 30),
                  "Finger1L": (10, 0, -5), "Finger2L": (0, 15, 0), "Finger3L": (-10, 25, 5)})
    rear = {"Root@": (0, 0.5, 0.5), "Hips": (-18, 0, 0), "Spine": (-8, 0, 0), "Chest": (-6, 0, 0),
            "Neck1": (14, 0, 0), "Neck2": (6, 0, 0), "Head": (12, 0, 0), "Tail1": (18, 0, 0), "Tail2": (6, 0, 0),
            "ThighL": (26, 0, 0), "ThighR": (26, 0, 0), "ShinL": (-10, 0, 0), "ShinR": (-10, 0, 0),
            "FootL": (-14, 0, 0), "FootR": (-14, 0, 0)}

    # Roar: rears up, wings flared, head thrown up, jaw wide.
    roar = dict(rear, **spread)
    roar.update({"Neck1": (-10, 0, 0), "Neck2": (-14, 0, 0), "Neck3": (-10, 0, 0), "Head": (-18, 0, 0), "Jaw": (-38, 0, 0)})
    b.clip("Roar", [(0, {}), (14, rear), (22, roar), (40, dict(roar, Head=(-22, 6, 4))), (50, dict(roar, Head=(-20, -6, -4))),
                    (66, {})], events={"roar": 20})

    # Swipe (left wing-claw): rears onto the right side, raises the left arm, sweeps it across in front.
    wind = {"Root@": (-0.3, 0.3, 0), "Hips": (-8, 10, -6), "Chest": (-6, 12, -10), "Neck1": (0, -14, 0), "Head": (0, -10, 0),
            "WingArmL": (-50, 20, 40), "WingForeL": (-40, 0, 10), "WingHandL": (-30, 0, 0), "Finger1L": (0, 0, -10)}
    strike = {"Root@": (0.4, 0.05, 0.9), "Hips": (2, -14, 6), "Chest": (8, -22, 10), "Neck1": (8, 10, 0), "Head": (4, 10, 0),
              "WingArmL": (20, -50, 10), "WingForeL": (20, -20, -10), "WingHandL": (30, 0, 0), "Jaw": (-15, 0, 0)}
    b.clip("SwipeL", [(0, {}), (10, wind), (13, dict(wind, WingArmL=(-56, 24, 44))), (17, strike), (22, dict(strike, Jaw=(-5, 0, 0))),
                      (34, {})], events={"hit": 16, "move": 13})
    b.clip("SwipeR", [(f, mirror(p)) for f, p in [(0, {}), (10, wind), (13, dict(wind, WingArmL=(-56, 24, 44))), (17, strike),
                                                   (22, dict(strike, Jaw=(-5, 0, 0))), (34, {})]], events={"hit": 16, "move": 13})

    # Slam (the third, delayed hit): rears high with both arms up, hangs there, then crashes both down.
    up = dict(rear)
    up.update(sym({"WingArmL": (-70, 10, 30), "WingForeL": (-50, 0, 10), "WingHandL": (-30, 0, 0)}))
    up.update({"Neck1": (-6, 0, 0), "Head": (-10, 0, 0), "Jaw": (-25, 0, 0), "Root@": (0, 1.0, 0.4)})
    down = {"Root@": (0, -0.35, 1.4), "Hips": (16, 0, 0), "Spine": (6, 0, 0), "Chest": (10, 0, 0), "Neck1": (18, 0, 0),
            "Head": (10, 0, 0), "Jaw": (-10, 0, 0), "Tail1": (-14, 0, 0), "Tail2": (-6, 0, 0)}
    down.update(sym({"WingArmL": (30, 0, 0), "WingForeL": (30, 0, 0), "WingHandL": (20, 0, 0), "ThighL": (-20, 0, 0),
                     "ShinL": (20, 0, 0)}))
    b.clip("Slam", [(0, {}), (14, up), (26, dict(up, **{"Root@": (0, 1.15, 0.3)})),
                    (31, down), (40, dict(down, **{"Root@": (0, -0.25, 1.4)})), (56, {})], events={"hit": 31, "move": 27})

    # Tail lash: turns its body left, coils the tail, then whips it round through ~220 degrees behind it.
    coil = {"Root": (0, -30, 0), "Hips": (0, -10, 0), "Chest": (0, 25, 0), "Neck1": (0, 20, 0), "Head": (0, 10, 0)}
    coil.update({"Tail%d" % i: (0, 18, 0) for i in range(1, 6)})
    whip = {"Root": (0, 70, 0), "Hips": (0, 25, -6), "Chest": (0, -30, 4), "Neck1": (0, -20, 0), "Head": (0, -10, 0)}
    whip.update({"Tail%d" % i: (2, -22 - 4 * i, 0) for i in range(1, 6)})
    follow = dict(whip)
    follow.update({"Root": (0, 100, 0)})
    follow.update({"Tail%d" % i: (0, -10, 0) for i in range(1, 6)})
    b.clip("TailLash", [(0, {}), (14, coil), (18, dict(coil, Root=(0, -36, 0))), (25, whip), (30, follow), (52, {})],
           events={"hit_start": 20, "hit_end": 28})

    # Lunge: pulls its head back and down, then shoots forward with a snapping bite.
    pull = {"Root@": (0, -0.2, -0.4), "Hips": (6, 0, 0), "Chest": (-8, 0, 0), "Neck1": (-20, 0, 0), "Neck2": (-18, 0, 0),
            "Neck3": (10, 0, 0), "Head": (14, 0, 0), "Jaw": (-10, 0, 0),
            "ThighL": (14, 0, 0), "ThighR": (14, 0, 0), "ShinL": (-10, 0, 0), "ShinR": (-10, 0, 0)}
    shoot = {"Root@": (0, 0.1, 0.6), "Hips": (-4, 0, 0), "Chest": (10, 0, 0), "Neck1": (24, 0, 0), "Neck2": (18, 0, 0),
             "Neck3": (8, 0, 0), "Head": (-6, 0, 0), "Jaw": (-40, 0, 0), "ThighL": (-30, 0, 0), "ThighR": (-24, 0, 0)}
    shoot.update(sym({"WingForeL": (20, 0, 0), "WingHandL": (-20, 0, 0)}))
    bite = dict(shoot, Jaw=(0, 0, 0), Head=(6, 0, 0))
    b.clip("Lunge", [(0, {}), (16, pull), (19, dict(pull, Neck1=(-24, 0, 0))), (24, shoot), (27, bite), (34, bite),
                     (50, {})], events={"move_start": 19, "move_end": 27, "hit": 27})

    # Barrage: rears up with wings spread, the thorns flare, then three volleys snapped out of its spread wings.
    flare = dict(rear, **spread)
    flare.update({"Neck1": (-4, 0, 0), "Head": (6, 0, 0), "Jaw": (-30, 0, 0)})
    snap = dict(flare)
    snap.update(sym({"WingArmL": (-4, 18, 60), "WingForeL": (-10, 0, 50), "Finger2L": (0, 25, 0)}))
    snap.update({"Chest": (2, 0, 0), "Head": (14, 0, 0), "Jaw": (-40, 0, 0)})
    keys = [(0, {}), (20, flare), (30, flare)]
    for v in (36, 54, 72):
        keys += [(v - 4, dict(flare, Chest=(-10, 0, 0))), (v, snap), (v + 8, flare)]
    keys += [(96, {})]
    b.clip("Barrage", keys, events={"volley": [36, 54, 72], "flare": 18})

    # Hop: crouches and springs up (the code lifts it); Glide: wings out in the air; SpinDive: a corkscrew with wings
    # wrapped tight; SpinRecover: lands tangled, thrashes and rights itself.
    crouch = {"Root@": (0, -0.6, 0), "Hips": (14, 0, 0), "Chest": (10, 0, 0), "Neck1": (10, 0, 0),
              "ThighL": (30, 0, 0), "ThighR": (30, 0, 0), "ShinL": (-34, 0, 0), "ShinR": (-34, 0, 0),
              "FootL": (20, 0, 0), "FootR": (20, 0, 0)}
    crouch.update(sym({"WingArmL": (-20, 10, 40), "WingForeL": (-20, 0, 30)}))
    air = dict(spread)
    air.update({"Hips": (-4, 0, 0), "ThighL": (-30, 0, 0), "ThighR": (-30, 0, 0), "ShinL": (40, 0, 0), "ShinR": (40, 0, 0),
                "Tail1": (-8, 0, 0), "Tail2": (-6, 0, 0)})
    # ---- Flight (11-22, the user: "make the desert wyvern's flight look like real flight", with a dragon-flight video as
    # the reference). It used to flap between two poses 0.6 s apart, the same speed up and down, with the body still.
    # Real flight, tuned to its size (about 19 m across the open wings, 11.5 m long): one wingbeat every 1.2 s in cruise (1.0 s when hovering or taking off);
    # a full, wide downstroke (wing open, swept down and forward) that drives the body up; a slower upstroke with the
    # wing folded at the elbow and wrist and the fingers swept back, while the body sinks; glides with the wings held
    # open between flaps; and the wings flaring forward to brake before landing, then folding away. Banking into turns
    # and the climb itself are the code's (Briarwing.cs), timed by the "downstroke"/"upstroke" events below.
    fly_body = {"Hips": (-4, 0, 0), "Neck1": (14, 0, 0), "Neck2": (4, 0, 0), "Head": (-12, 0, 0),
                "ThighL": (-48, 0, 0), "ThighR": (-48, 0, 0), "ShinL": (62, 0, 0), "ShinR": (62, 0, 0),
                "FootL": (34, 0, 0), "FootR": (34, 0, 0), "Tail1": (-6, 0, 0), "Tail2": (-4, 0, 0), "Tail3": (-2, 0, 0)}
    def fly(wings, up=0.0, chest=0.0, tail=0.0, more=None):
        """A flying pose: the flight body, the wings, the body's bob (metres) and its pitch, the tail's answer to it."""
        p = dict(fly_body)
        p.update(wings)
        p.update({"Root@": (0, up, 0), "Chest": (chest, 0, 0), "Neck1": (14 - chest * 1.5, 0, 0),
                  "Head": (-12 - chest, 0, 0), "Tail1": (-6 + tail, 0, 0), "Tail2": (-4 + tail * 0.6, 0, 0)})
        p.update(more or {})
        return p

    def beats(length, down, step=2, start=0, near=None, body=None, **shape):
        """Keys for one wingbeat of `length` frames from frame `start`, sampled every `step` frames."""
        keys = []
        for f in range(0, length + 1, step):
            t = f / length
            (elev, sw, fl, tw, curl), up = stroke(t % 1.0 if f < length else 0.0, down, **shape)
            near = wing_pose(elev, sw, fl, tw, curl, near)
            chest = -3 * math.sin(2 * math.pi * t)
            pose = fly(near, up, chest, -4 * math.sin(2 * math.pi * (t - 0.15))) if body is None else dict(body(t), **near, **{"Root@": (0, up, 0)})
            keys.append((start + f, pose))
        return keys, near

    # Flap: cruising flight, 1.2 s a beat; the downstroke takes 0.43 s, the upstroke (folded) 0.77 s.
    flap, last = beats(36, 13 / 36)
    b.clip("Flap", flap, loop=True, events={"downstroke": 0, "upstroke": 13, "flap": 2})
    top = flap[0][1]
    flap_up = top   # the top of the stroke (the plunge starts from it)
    bottom = flap[7][1]   # frame 14: the bottom of the downstroke

    # Glide: wings held open with a slight upward set, the fingers working the air, the body steady (3 s loop).
    glide = wing_pose(7, -2, 0.04)
    glide_b = wing_pose(4, 0, 0.0, 2, 7)
    b.clip("Glide", [(0, fly(glide, 0, 0, 0, {"Head": (-12, 3, 0), "Tail3": (0, 3, 0)})),
                     (45, fly(glide_b, 0.06, -1, -2, {"Head": (-12, -4, 0), "Tail3": (0, -3, 0)})),
                     (90, fly(glide, 0, 0, 0, {"Head": (-12, 3, 0), "Tail3": (0, 3, 0)}))], loop=True)

    # Hover: held in the air at the top of the hop, body raised, the wings sweeping forward and back (1.0 s a beat).
    hover_body = {"Pivot": (-24, 0, 0), "ThighL": (-18, 0, 0), "ThighR": (-18, 0, 0), "ShinL": (26, 0, 0), "ShinR": (26, 0, 0),
                  "FootL": (6, 0, 0), "FootR": (6, 0, 0), "Tail1": (14, 0, 0), "Tail2": (6, 0, 0), "Neck1": (30, 0, 0), "Head": (2, 0, 0)}
    hover, _ = beats(30, 11 / 30, body=lambda t: dict(hover_body), top=38.0, bottom=-16.0, sweep=36.0, fold=0.45, bob=0.2, back=-24.0)
    b.clip("Hover", hover, loop=True, events={"downstroke": 0, "upstroke": 11, "flap": 2})

    # Takeoff: crouch with the wings lifting, spring as the first huge downstroke drives it off the ground, fold and
    # recover, a second full beat, and it is flying (the code climbs it, faster on each downstroke).
    lift = dict(crouch, **wing_pose(46, 0, 0.4))
    spring = dict(fly_body, **{k: v for k, v in top.items() if k.startswith(("Wing", "Finger"))}, **{"Root@": (0, 0.2, 0), "ThighL": (-6, 0, 0), "ThighR": (-6, 0, 0), "ShinL": (0, 0, 0),
                                       "ShinR": (0, 0, 0), "FootL": (-20, 0, 0), "FootR": (-20, 0, 0), "Neck1": (4, 0, 0)})
    first, near = beats(28, 9 / 28, start=16, bob=0.3)
    second, _ = beats(28, 9 / 28, start=44, near=near, bob=0.24)
    b.clip("Takeoff", blend({}, lift, 0, 12) + [(16, dict(first[0][1], **{k: v for k, v in spring.items() if not k.startswith(("Wing", "Finger"))}))]
           + first[1:] + second[1:],
           events={"launch": 16, "downstroke": [16, 44], "upstroke": [25, 53], "flap": [17, 45]})

    tuck = {"Neck1": (24, 0, 0), "Neck2": (10, 0, 0), "Head": (6, 0, 0), "Jaw": (-25, 0, 0),
            "ThighL": (-40, 0, 0), "ThighR": (-40, 0, 0), "ShinL": (50, 0, 0), "ShinR": (50, 0, 0)}
    tuck.update(sym({"WingArmL": (-30, -10, -20), "WingForeL": (-10, 0, -10), "Finger1L": (0, -10, 0),
                     "Finger2L": (0, -20, 0), "Finger3L": (0, -25, 0)}))
    tuck.update({"Tail%d" % i: (-4, 0, 0) for i in range(1, 6)})
    keys = []
    for k in range(7):
        keys.append((k * 5, dict(tuck, Pivot=(0, 0, 120 * k))))
    b.clip("SpinDive", keys, loop=True)
    tangled = {"Root@": (0.3, -0.4, 0), "Pivot": (0, 0, 24), "Hips": (0, 0, 10), "Neck1": (30, 20, 0), "Neck2": (14, 0, 0),
               "Head": (10, 0, 20), "Jaw": (-20, 0, 0), "ThighL": (-20, 0, 0), "ShinL": (30, 0, 0)}
    tangled.update(sym({"WingArmL": (10, -20, 30), "WingForeL": (20, 0, 20)}))
    thrash = dict(tangled, Pivot=(0, 0, -12), Head=(-10, -20, -10), Neck1=(10, -20, 0))
    b.clip("SpinRecover", [(0, tangled), (16, thrash), (30, tangled), (46, thrash), (62, dict(thrash, Pivot=(0, 0, 0))),
                           (80, {})], events={"recovered": 66})


    # Hop (the spinning dive's leap): crouch, spring, and one full downstroke that carries it up into the hover.
    b.clip("Hop", blend({}, lift, 0, 10) + [(14, dict(lift, **{"Root@": (0, -0.7, 0)})), (17, dict(spring, **{k: v for k, v in top.items() if k.startswith(("Wing", "Finger"))})),
                   (25, dict(bottom, **{"Root@": (0, 0.3, 0)}))],
           events={"launch": 15, "downstroke": [15], "upstroke": [25], "flap": [16]})

    # Plunge: the stoop. The wings fold back in stages, half-swept first, then tucked tight with the head down.
    plunge = dict(tuck)
    plunge.update({"Root": (60, 0, 0), "Neck1": (20, 0, 0), "Head": (10, 0, 0)})
    half = dict(fly_body, **wing_pose(18, -22, 0.7), **{"Root": (30, 0, 0)})
    b.clip("Plunge", blend(flap_up, half, 0, 6) + blend(half, plunge, 6, 14)[1:] + [(18, plunge)], events={})

    # Land: from a glide, the flare (body up, wings swept forward and wide as air brakes, legs reaching down), two short
    # braking beats, the touchdown taken in the legs, the wings held out for balance and folded away.
    flare_w = wing_pose(24, 26, 0.0, 22)            # forward, wide, leading edge high: an air brake
    brake_w = wing_pose(-18, 32, 0.08, 10)
    reach = {"Pivot": (-30, 0, 0), "ThighL": (-34, 0, 0), "ThighR": (-34, 0, 0), "ShinL": (12, 0, 0), "ShinR": (12, 0, 0),
             "FootL": (-14, 0, 0), "FootR": (-14, 0, 0), "Tail1": (18, 0, 0), "Tail2": (8, 0, 0), "Neck1": (26, 0, 0), "Head": (4, 0, 0)}
    touch = dict(crouch, **wing_pose(14, 0, 0.35))
    touch.update({"Root@": (0, -0.45, 0)})
    b.clip("Land", [(0, fly(glide)), (10, dict(reach, **flare_w)), (17, dict(reach, **brake_w, **{"Root@": (0, 0.2, 0)})),
                    (23, dict(reach, **flare_w, **{"Root@": (0, 0.1, 0)})), (29, dict(reach, **brake_w, **{"Root@": (0, 0.15, 0)})),
                    (34, touch)] + blend(touch, {}, 34, 56)[1:],
           events={"touchdown": 34, "downstroke": [10, 23], "upstroke": [17, 29], "flap": [11, 24]})

    stuck = {"Root@": (0, -0.9, 0.6), "Root": (28, 0, 0), "Neck1": (34, 0, 0), "Neck2": (24, 0, 0), "Head": (20, 0, 0),
             "Hips": (-10, 0, 0), "Tail1": (-20, 0, 0), "Tail2": (-10, 0, 0), "ThighL": (-30, 0, 0), "ThighR": (-30, 0, 0)}
    stuck.update(sym({"WingArmL": (10, -10, 60), "WingForeL": (10, 0, 50), "WingHandL": (30, 0, 0)}))
    pull_free = dict(stuck, Root=(12, 0, 0), Neck1=(10, 0, 0), Head=(-20, 0, 0), Jaw=(-30, 0, 0))
    b.clip("Impact", [(0, stuck), (20, dict(stuck, Root=(30, 0, 4))), (36, dict(stuck, Root=(30, 0, -4))), (56, pull_free),
                      (72, {})], events={"hit": 0, "free": 58})

    # ---- The bloom wyvern (12-06): five new moves (docs/desert-boss-rework.md).
    # Briar call: rears, wings high, then drives both wing-knuckles into the ground and roars down at it, neck low;
    # the briar walls rise as it holds there, shuddering.
    call_up = dict(up)
    call_up.update({"Jaw": (-30, 0, 0), "Root@": (0, 1.1, 0.2)})
    call_down = dict(down)
    call_down.update(sym({"WingArmL": (36, -14, 20), "WingForeL": (36, 0, 10), "WingHandL": (30, 0, 0),
                          "Finger2L": (0, 30, 0), "Finger3L": (0, 40, 0)}))
    call_down.update({"Neck1": (30, 0, 0), "Neck2": (18, 0, 0), "Neck3": (-14, 0, 0), "Head": (-24, 0, 0), "Jaw": (-44, 0, 0)})
    keys = [(0, {}), (14, call_up), (22, dict(call_up, **{"Root@": (0, 1.25, 0.1)})), (27, call_down)]
    for k, f in enumerate(range(31, 56, 4)):
        keys.append((f, dict(call_down, Head=(-24 + 4 * (k % 2), 4 * (1 if k % 2 else -1), 0),
                             Chest=(10 + 2 * (k % 2), 0, 2 * (1 if k % 2 else -1)))))
    keys += [(74, {})]
    b.clip("BriarCall", keys, events={"slam": 27, "roar": 30, "grow": 34, "free": 58})

    # Gust: rises into a hover, rears back and hammers the air forward with three huge, slow, forward-swept beats.
    gust_body = dict(hover_body, Pivot=(-34, 0, 0), Neck1=(40, 0, 0), Head=(-6, 0, 0), Jaw=(-20, 0, 0))
    gust, near = beats(26, 9 / 26, body=lambda t: dict(gust_body), top=56.0, bottom=-30.0, sweep=58.0, fold=0.5, bob=0.25,
                       back=-30.0)
    keys = blend({}, dict(crouch, **wing_pose(46, 0, 0.4)), 0, 10)
    for k in range(3):
        keys += [(12 + k * 26 + f, p) for f, p in gust if f > 0 or k == 0]
    keys += blend(gust[0][1], {}, 12 + 3 * 26, 12 + 3 * 26 + 20)[1:]
    b.clip("Gust", keys, events={"launch": 10, "gust": [14, 40, 66], "downstroke": [12, 38, 64], "flap": [13, 39, 65],
                                 "land": 90})

    # Spore spit: the throat swells (neck pulled in), then three pumps of the head, each spitting a pod.
    swell = {"Root@": (0, 0.2, -0.2), "Chest": (-10, 0, 0), "Neck1": (-24, 0, 0), "Neck2": (-10, 0, 0), "Neck3": (20, 0, 0),
             "Head": (-14, 0, 0), "Jaw": (-6, 0, 0)}
    swell.update(sym({"WingArmL": (-14, 10, 30), "WingForeL": (-10, 0, 20), "Finger2L": (0, 20, 0)}))
    keys = [(0, {}), (14, swell)]
    for k, (f, yaw) in enumerate(((22, -16), (36, 0), (50, 16))):
        spit = dict(swell, Neck1=(16, yaw * 0.5, 0), Neck2=(10, yaw * 0.5, 0), Neck3=(-4, 0, 0), Head=(-26, 0, 0),
                    Jaw=(-48, 0, 0), Chest=(8, 0, 0))
        keys += [(f - 5, dict(swell, Neck1=(-28, yaw * 0.5, 0))), (f, spit), (f + 4, dict(spit, Jaw=(-20, 0, 0)))]
    keys += [(74, {})]
    b.clip("Spit", keys, events={"spit": [22, 36, 50]})

    # Tail spear: turns its back on the target, coils the tail up over its hips like a scorpion, then spears it straight
    # back at them, holds (stuck a beat) and turns back round.
    back_turn = {"Root": (0, 165, 0), "Neck1": (0, -30, 0), "Neck2": (0, -24, 0), "Head": (0, -20, 0)}
    coil_up = dict(back_turn, **{"Tail1": (28, 0, 0), "Tail2": (30, 0, 0), "Tail3": (34, 0, 0), "Tail4": (30, 0, 0),
                                 "Tail5": (24, 0, 0), "Hips": (-8, 0, 0), "Root@": (0, 0.1, -0.3)})
    spear = dict(back_turn, **{"Tail1": (6, 0, 0), "Tail2": (-2, 0, 0), "Tail3": (-2, 0, 0), "Tail4": (0, 0, 0),
                               "Tail5": (-4, 0, 0), "Hips": (10, 0, 0), "Chest": (8, 0, 0), "Root@": (0, -0.1, 1.3)})
    b.clip("TailSpear", [(0, {}), (12, dict(back_turn, **{"Tail1": (8, 0, 0)})), (20, coil_up),
                         (26, dict(coil_up, Tail3=(40, 0, 0), Tail4=(36, 0, 0))), (30, spear),
                         (36, dict(spear, Tail5=(-2, 4, 0))), (44, dict(spear, Tail5=(-2, -4, 0))), (52, coil_up), (72, {})],
           events={"turn": 12, "hit": 30, "free": 50})

    # Strafe: flying low and fast, head down and jaw wide, wings set back half-swept (loops while it makes its pass).
    strafe_w = wing_pose(6, -28, 0.35, -4, 4)
    strafe_w2 = wing_pose(2, -24, 0.3, -2, 9)
    strafe_more = {"Neck1": (36, 0, 0), "Neck2": (14, 0, 0), "Head": (6, 0, 0), "Jaw": (-40, 0, 0)}
    b.clip("Strafe", [(0, fly(strafe_w, 0, 6, -4, strafe_more)), (12, fly(strafe_w2, -0.08, 8, -6, dict(strafe_more, Jaw=(-28, 0, 0)))),
                      (24, fly(strafe_w, 0, 6, -4, strafe_more))], loop=True)

    # Stagger: rocks back, head thrown aside. Death: crumples onto its side, wing over itself.
    hit = {"Root@": (0, 0, -0.5), "Hips": (-8, 0, 6), "Chest": (-14, 10, 8), "Neck1": (-20, 24, 0), "Head": (-10, 20, 10),
           "Jaw": (-25, 0, 0)}
    b.clip("Stagger", [(0, {}), (6, hit), (22, dict(hit, Neck1=(-10, 10, 0))), (40, {})])
    dead = {"Root@": (0, 0.45, 0), "Root": (0, 0, -78), "Hips": (0, 0, -6), "Neck1": (10, 30, 0), "Neck2": (14, 20, 0),
            "Head": (10, 18, 0), "Jaw": (-28, 0, 0)}
    dead.update({"Tail%d" % i: (0, 10, 0) for i in range(1, 6)})
    dead.update(sym({"WingArmL": (20, 0, 50), "WingForeL": (10, 0, 30)}))
    b.clip("Death", [(0, {}), (8, hit), (20, dict(hit, **{"Root@": (0, 0.2, -0.6)})), (40, dead), (70, dead)])
    # Smooth in-betweens, overlap and follow-through on every clip (wyvern_motion.py).
    wyvern_motion.finish(b, rig)
    return b


def shots(b, folder):
    return b.previews(folder, [
        ("wyvern_front", None, 0, (-9.0, -15.0, 6.0), (0, 0, 2.8)),
        ("wyvern_side", None, 0, (17.0, 0.5, 4.5), (0, 1.5, 2.6)),
        ("wyvern_back", None, 0, (-8.0, 14.0, 7.5), (0, 0, 2.8)),
        ("wyvern_face", None, 0, (-2.6, -8.5, 6.2), (0, -3.6, 5.0)),
        ("wyvern_roar", "Roar", 26, (-11.0, -14.0, 6.0), (0, 0, 3.2)),
        ("wyvern_swipe", "SwipeL", 16, (-11.0, -14.0, 6.0), (0, 0, 3.0)),
        ("wyvern_slam_up", "Slam", 22, (-11.0, -14.0, 6.0), (0, 0, 3.4)),
        ("wyvern_barrage", "Barrage", 36, (-11.0, -14.0, 6.0), (0, 0, 3.4)),
        ("wyvern_lunge", "Lunge", 26, (14.0, -6.0, 5.0), (0, -1, 3.0)),
        ("wyvern_tail", "TailLash", 25, (-8.0, 15.0, 9.0), (0, 2, 2.5)),
        ("wyvern_walk", "Walk", 10, (14.0, -8.0, 5.0), (0, 0, 2.6)),
        ("wyvern_hover", "Hover", 11, (-11.0, -14.0, 6.0), (0, 0, 3.4)),
        ("wyvern_flap_top", "Flap", 0, (-11.0, -14.0, 6.0), (0, 0, 3.2)),
        ("wyvern_flap_down", "Flap", 13, (-11.0, -14.0, 6.0), (0, 0, 3.2)),
        ("wyvern_flap_fold", "Flap", 22, (-11.0, -14.0, 6.0), (0, 0, 3.2)),
        ("wyvern_glide", "Glide", 0, (-11.0, -14.0, 9.0), (0, 0, 3.2)),
        ("wyvern_land", "Land", 12, (14.0, -8.0, 5.0), (0, 0, 2.8)),
        ("wyvern_spin", "SpinDive", 7, (14.0, -8.0, 5.0), (0, 0, 2.6)),
        ("wyvern_impact", "Impact", 10, (14.0, -8.0, 5.0), (0, 0, 2.0)),
        ("wyvern_death", "Death", 60, (-11.0, -14.0, 6.0), (0, 0, 1.6)),
        ("wyvern_briarcall", "BriarCall", 34, (-11.0, -14.0, 6.0), (0, 0, 2.6)),
        ("wyvern_gust", "Gust", 20, (-11.0, -14.0, 6.0), (0, 0, 3.6)),
        ("wyvern_spit", "Spit", 22, (14.0, -6.0, 5.0), (0, -1, 3.6)),
        ("wyvern_tailspear", "TailSpear", 30, (14.0, -6.0, 6.0), (0, 0, 2.6)),
        ("wyvern_strafe", "Strafe", 0, (-11.0, -14.0, 9.0), (0, 0, 3.2)),
    ])


def flight_strips(b, folder):
    """Frame strips of the flight clips (one wingbeat, the takeoff, the landing), for reviewing the motion. Returns the
    contact sheets written. Not part of the export: call it after build/animate/bake_clips."""
    import bosskit
    sheets = []
    plans = [("flap_front", "Flap", range(0, 36, 3), (0.0, -26.0, 5.5), (0, 0, 3.6)),
             ("flap_side", "Flap", range(0, 36, 3), (24.0, -2.0, 5.0), (0, 0.5, 3.6)),
             ("hover_side", "Hover", range(0, 30, 3), (24.0, -2.0, 5.0), (0, 0.5, 3.6)),
             ("takeoff_side", "Takeoff", range(0, 72, 6), (24.0, -2.0, 5.0), (0, 0.5, 3.4)),
             ("land_side", "Land", range(0, 57, 5), (24.0, -2.0, 5.0), (0, 0.5, 3.0)),
             ("plunge_side", "Plunge", range(0, 19, 3), (24.0, -2.0, 5.0), (0, 0.5, 3.0)),
             # 12-06: the ground gaits and the attacks, for the motion pass
             ("walk_side", "Walk", range(0, 36, 3), (20.0, -2.0, 4.0), (0, 0, 2.2)),
             ("run_side", "Run", range(0, 20, 2), (20.0, -2.0, 4.0), (0, 0, 2.2)),
             ("idle_front", "Idle", range(0, 120, 10), (-9.0, -15.0, 6.0), (0, 0, 2.8)),
             ("swipe_front", "SwipeL", range(0, 34, 3), (-9.0, -16.0, 6.0), (0, 0, 3.0)),
             ("slam_side", "Slam", range(0, 56, 5), (20.0, -4.0, 5.0), (0, 0, 3.0)),
             ("taillash_top", "TailLash", range(0, 52, 4), (0.0, 6.0, 22.0), (0, 1.5, 1.5)),
             ("lunge_side", "Lunge", range(0, 50, 4), (20.0, -4.0, 5.0), (0, -1, 3.0)),
             ("barrage_front", "Barrage", range(0, 96, 8), (-9.0, -16.0, 6.0), (0, 0, 3.4))]
    for name, clip, frames, eye, at in plans:
        shots = [("%s_%02d" % (name, f), clip, f, eye, at) for f in frames]
        paths = b.previews(os.path.join(folder, name), shots, size=(560, 400))
        out = os.path.join(folder, name + ".png")
        bosskit.contact_sheet(paths, out, cols=4, scale=1)
        sheets.append(out)
    return sheets
