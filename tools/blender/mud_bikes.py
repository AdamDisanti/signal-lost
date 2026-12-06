# The Mudlands hoverbikes in Blender (Hoverbikes.cs), for mudlands_characters.py (12-05 batch 3, Christian: "keep them,
# just simplified"): the same machines in the team's low-poly style, in fewer, bigger pieces.
#   Clutch's long chopper (Hoverbikes.Clutch): the log keel, ship-strut frame, fuel-cell engine and two pipes, the bone
#   tusks in purple plate, the nose cowls with one flame each, leaf fins, pegs; the gourd tank with its flame and speedo;
#   the hide saddle, bone sissy bar, tail cowl and light; the landing-gear tyre (the stage's part) laid flat as the rear
#   lift ring round its fan; the steering with the bucket-rim front ring, the little skull, the seed-pod headlight and
#   the ape-hangers; the nitro cap. Glows are down to the lamps and the lift glow (low, 1.2-1.5).
#   The gang's minis (Hoverbikes.Mini, BikerMouse.cs): longhorn, skipper and tub, each in the four gang paints, on two
#   little lift rings with their fans.
# Every anchor is the C#'s (RearAxle, FrontAxle, SteerHead, Seat, PegAt, the pipe ends, TailLightAt, RearPod, FrontPod,
# the grips at (+-0.5, 0.59, -0.41) on the Front End, the nitro cap), so Clutch's rider poses and the gang's stay put.
import math
from mudkit import Rig, V, euler, look_rot
from mud_kart import torus

PALETTE = {  # sRGB, as in Hoverbikes.cs / MudPalette / BikerMouse.Paints
    "Bark": ((0.3, 0.23, 0.34), 0), "BarkDark": ((0.19, 0.15, 0.23), 0), "Bone": ((0.88, 0.84, 0.72), 0),
    "BoneDark": ((0.68, 0.62, 0.5), 0), "Leaf": ((0.16, 0.46, 0.44), 0), "LeafLight": ((0.32, 0.66, 0.56), 0),
    "Gourd": ((0.62, 0.45, 0.24), 0), "GourdRib": ((0.68, 0.38, 0.14), 0), "Rust": ((0.55, 0.29, 0.15), 0),
    "Lift": ((0.3, 0.95, 0.85), 1.2), "Paint": ((0.27, 0.21, 0.3), 0), "PaintHi": ((0.42, 0.3, 0.5), 0),
    "Chrome": ((0.82, 0.83, 0.86), 0), "Leather": ((0.1, 0.09, 0.1), 0), "Hide": ((0.36, 0.24, 0.3), 0),
    "HideDark": ((0.27, 0.17, 0.22), 0), "FlameOrange": ((0.9, 0.5, 0.16), 0), "FlameYellow": ((0.92, 0.78, 0.3), 0),
    "FlameRed": ((0.8, 0.3, 0.14), 0), "Lamp": ((1.0, 0.93, 0.7), 1.5), "TailRed": ((1.0, 0.12, 0.08), 1.5),
    "Plate": ((0.95, 0.85, 0.2), 0), "Hull": ((0.8, 0.79, 0.74), 0), "HullDark": ((0.4, 0.43, 0.47), 0),
    "HullStripe": ((0.93, 0.45, 0.12), 0), "Metal": ((0.55, 0.57, 0.6), 0), "DarkMetal": ((0.2, 0.21, 0.23), 0),
    "Rubber": ((0.11, 0.11, 0.12), 0), "Black": ((0.06, 0.06, 0.07), 0), "Glass": ((0.12, 0.3, 0.32), 0),
    "NitroRed": ((0.8, 0.14, 0.12), 0),
    # 12-06: the gang paints faded and muddy (were 0.75,0.15,0.15 / 0.2,0.35,0.75 / 0.9,0.7,0.15 / 0.2,0.6,0.35), the gourd duller
    "Paint0": ((0.5, 0.2, 0.17), 0), "Paint1": ((0.22, 0.3, 0.45), 0), "Paint2": ((0.58, 0.48, 0.22), 0),
    "Paint3": ((0.24, 0.4, 0.28), 0),
}

# Hoverbikes.Clutch anchors
REAR_AXLE, FRONT_AXLE = V(0, 0.52, -1.05), V(0, 0.42, 1.72)
STEER_HEAD, SEAT, PEG = V(0, 1.1, 0.78), V(0, 0.86, -0.24), V(0.3, 0.36, 0.36)
PIPE_LOW, PIPE_HIGH, TAIL_LIGHT = V(0.29, 0.5, -1.42), V(0.31, 0.64, -1.4), V(0, 0.88, -1.55)
REAR_POD, FRONT_POD = V(0, 0.32, -1.05), V(0, 0.3, 1.72)
RING_R, RING_T, FRONT_R, FRONT_T = 0.39, 0.13, 0.22, 0.06
FORK = (FRONT_AXLE - STEER_HEAD).normalized()
NITRO_AT = V(0, 1.17, 0.12)
GRIP = V(0.5, 0.59, -0.41)
# Hoverbikes.Mini
POD_R, POD_T, POD_H, REAR_Z = 0.14, 0.045, 0.18, -0.45


def front_z(kind):
    return 0.75 if kind == 0 else 0.55


def leaf(p, centre, rot, half, key="Leaf", label="leaf"):
    """A flat faceted leaf blade (an octahedron-ish ball, no subdivisions)."""
    return p.ball(centre, half, key, rot=rot, subdiv=0, label=label)


# ---------------------------------------------------------------------------------------------------- Clutch's chopper
def add_clutch(r, ghost=False, keys=None):
    if "Hovercycle" not in r.pivots:
        r.pivot("Hovercycle", "Visual", (0, 0, 0))
        r.pivot("Front End", "Hovercycle", STEER_HEAD)
        r.pivot("Landing Gear", "Hovercycle", REAR_POD)
        r.pivot("Nitro Cap", "Hovercycle", NITRO_AT)
    parts = [("clutch3_body", body, "Hovercycle", (0, 0, 0)), ("clutch3_tank", tank, "Hovercycle", (0, 0, 0)),
             ("clutch3_back", back_end, "Hovercycle", (0, 0, 0)), ("clutch3_landing_gear", landing_gear, "Landing Gear", (0, 0, 0)),
             ("clutch3_rear_fan", rear_fan, "Landing Gear", (0, 0, 0)), ("clutch3_front", front_end, "Front End", (0, 0, 0)),
             ("clutch3_front_fan", front_fan, "Front End", FRONT_POD - STEER_HEAD), ("clutch2_nitro_cap", nitro_cap, "Nitro Cap", (0, 0, 0))]
    names = {}
    for key, fn, pivot, at in parts:
        if keys is not None and key not in keys:
            continue
        fn(r.part(key, ghost=ghost))
        names[key] = r.show(key, pivot, at, name="Bike:" + key.split("_", 1)[1], prop=True)
    return names


def body(p):
    # 12-06 (Christian: "too complicated or modern"): one chunky swamp log for the keel, one sheet of faded hull plate
    # strapped over it with hide, a thick branch up to the steering, two big bone tusks, one crude bone exhaust horn
    # (both pipe ends sit in its mouth, so the backfires still come out there), bone pegs. No struts, cowls, flames,
    # fins, sheaths or chrome pipes.
    p.rod((0, 0.38, -0.85), (0, 0.42, 0.95), 0.17, 6, "Bark", r_end=0.14, label="keel")
    p.rod((0, 0.42, 0.95), (0, 0.48, 1.45), 0.14, 6, "Bark", r_end=0.07, label="keel nose")
    p.box((0, 0.6, -0.25), (0.42, 0.06, 0.95), "Paint", rot=(-4, 0, 0), label="hull plate")
    for z in (-0.55, 0.12):
        p.prism((0, 0.47, z), (0, 0, 90), 0.2, 0.2, 0.06, 6, "HideDark", twist=0.3, label="strap")
    p.rod((0, 0.45, 0.55), STEER_HEAD + V(0, -0.04, -0.03), 0.085, 5, "Bark", r_end=0.07, label="branch")
    for s in (-1, 1):
        root, tip = V(0.12 * s, 0.42, 0.7), V(0.36 * s, 0.56, 2.3)
        p.rod(root, (root + tip) * 0.5 + V(0.1 * s, -0.08, 0), 0.1, 5, "Bone", r_end=0.08, label="tusk")
        p.rod((root + tip) * 0.5 + V(0.1 * s, -0.08, 0), tip, 0.08, 5, "Bone", r_end=0.025, label="tusk tip")
        peg = V(PEG.x * s, PEG.y, PEG.z)
        p.rod((0.1 * s, 0.38, PEG.z - 0.02), peg + V(0.1 * s, 0, 0), 0.045, 4, "Bone", r_end=0.035, label="peg")
    mouth = (PIPE_LOW + PIPE_HIGH) * 0.5
    p.rod((0.12, 0.55, -0.55), mouth + V(0, 0, 0.12), 0.07, 5, "BoneDark", r_end=0.09, label="exhaust horn")
    p.prism(mouth + V(0, 0, 0.12), (-90, 0, 0), 0.09, 0.12, 0.14, 5, "BoneDark", label="horn mouth")


def tank(p):
    # the gourd tank, faded and patched, and the nitro button (a red berry in a bark cup)
    p.ball((0, 1.02, 0.38), (0.2, 0.16, 0.35), "Gourd", rot=(-6, 0, 0), label="gourd")
    p.ball((0.08, 1.1, 0.46), (0.1, 0.06, 0.14), "Paint", rot=(-6, 0, 0), subdiv=0, label="patch")
    p.rod((0, 1.13, 0.72), (0, 1.21, 0.82), 0.04, 4, "Bark", label="stalk")
    p.prism((0, 1.13, 0.17), (0, 0, 0), 0.055, 0.05, 0.04, 5, "Bark", label="nitro well")
    p.ball((0, 1.17, 0.17), (0.035, 0.022, 0.035), "NitroRed", subdiv=0, label="nitro button")


def back_end(p):
    # the hide saddle and one curved rib of bone for a backrest; the tail light is a red glow bulb lashed to the keel's
    # end (TailLightAt, for his tail-light trail)
    p.ball(SEAT + V(0, -0.06, 0), (0.15, 0.08, 0.33), "Hide", label="saddle")
    p.rod((-0.12, 0.8, -0.72), (-0.1, 1.28, -0.9), 0.05, 4, "Bone", r_end=0.04, label="rib")
    p.rod((0.12, 0.8, -0.72), (0.1, 1.28, -0.9), 0.05, 4, "Bone", r_end=0.04, label="rib")
    p.rod((-0.1, 1.28, -0.9), (0.1, 1.28, -0.9), 0.045, 4, "Bone", label="rib top")
    p.rod((0, 0.42, -1.2), TAIL_LIGHT + V(0, -0.05, 0.06), 0.06, 4, "Bark", label="tail post")
    p.ball(TAIL_LIGHT, (0.08, 0.06, 0.06), "TailRed", subdiv=0, label="tail light")


def landing_gear(p):
    # the stage's part: the fat aircraft tyre laid flat as the rear lift ring, four tread blocks, the hub, the lift
    # glow under it, and the two oleo struts it hangs from
    torus(p, (0, 0, 0), (0, 0, 0), RING_R, RING_T, "Rubber", n=10, m=4, label="tyre")
    for i in range(4):
        a = i * 90 + 45
        d = euler((0, a, 0)) @ V(0, 0, RING_R + RING_T - 0.01)
        p.box(d, (0.12, 0.2, 0.06), "Rubber", rot=(0, a, 0), label="tread")
    p.prism((0, -RING_T - 0.014, 0), (0, 0, 0), RING_R + 0.02, RING_R + 0.02, 0.014, 10, "Lift", label="lift glow")
    p.prism((0, -0.1, 0), (0, 0, 0), 0.12, 0.1, 0.2, 6, "Metal", label="hub")
    for s in (-1, 1):
        foot = V(0.3 * s, 0.08, 0.16)
        p.rod(foot, V(0.12 * s, 0.5, 0.27), 0.06, 5, "Metal", label="oleo")  # 12-06: dull and thick (was chrome)


def rear_fan(p):
    for i in range(4):
        a = i * 90
        leaf(p, euler((0, a, 0)) @ V(0, 0, 0.1 + (RING_R - 0.2) * 0.5), euler((0, a, 0)) @ euler((0, 0, 28)),
             ((RING_R - 0.2) * 0.26, 0.016, (RING_R - 0.2) * 0.5), label="blade")


def front_end(p):
    # 12-06: one thick bark fork down to the bucket-rim front ring, a glowing seed pod for the headlight in a hide cup,
    # and a bent branch each side for bars (the grips stay at (+-0.5, 0.59, -0.41), where his hands go). No clamp,
    # skull or chrome.
    pod = FRONT_POD - STEER_HEAD
    p.rod((0, 0.08, 0.02), pod + V(0, FRONT_T + 0.02, -0.04), 0.065, 5, "Bark", r_end=0.05, label="fork")
    torus(p, pod, (0, 0, 0), FRONT_R, FRONT_T, "Metal", n=8, m=4, label="front ring")
    p.prism(pod + V(0, -FRONT_T - 0.012, 0), (0, 0, 0), FRONT_R, FRONT_R, 0.012, 8, "Lift", label="lift glow")
    lamp = V(0, -0.1, 0.26)
    p.prism(lamp + V(0, 0, -0.08), (90, 0, 0), 0.1, 0.13, 0.09, 6, "HideDark", label="lamp cup")
    p.ball(lamp + V(0, 0, 0.02), (0.1, 0.1, 0.12), "Lamp", subdiv=0, label="seed pod")
    for s in (-1, 1):
        root, bend, grip = V(0.05 * s, 0.08, 0), V(0.32 * s, 0.42, -0.24), V(0.46 * s, 0.59, -0.41)
        p.rod(root, bend, 0.055, 5, "Bark", r_end=0.045, label="branch")
        p.rod(bend, grip, 0.045, 5, "Bark", r_end=0.04, label="branch")
        p.rod(grip, grip + V(0.12 * s, -0.01, -0.01), 0.048, 5, "Hide", label="grip wrap")


def front_fan(p):
    for i in range(3):
        a = i * 120
        leaf(p, euler((0, a, 0)) @ V(0, 0, 0.06 + (FRONT_R - 0.1) * 0.5), euler((0, a, 0)) @ euler((0, 0, 28)),
             ((FRONT_R - 0.1) * 0.26, 0.012, (FRONT_R - 0.1) * 0.5), label="blade")


def nitro_cap(p):
    # the hinged lid over the nitro button
    p.box((0, 0.025, 0.05), (0.1, 0.014, 0.1), "Metal", label="lid")
    p.box((0, 0.012, 0.1), (0.1, 0.02, 0.014), "Metal", label="lip")


# ---------------------------------------------------------------------------------------------------- the gang's minis
def add_minis(r, ghost=False, spacing=1.8):
    names = {}
    for kind in range(3):
        for paint in range(4):
            key = "mouse_hover_%d_%d" % (kind, paint)
            mini(r.part(key, ghost=ghost), kind, "Paint%d" % paint)
            pv = r.pivot("Mini %d %d" % (kind, paint), "Visual", (2.2 + paint * spacing, 0, kind * 2.6 - 2.6))
            names[key] = r.show(key, pv, name="Mini:%d_%d" % (kind, paint), prop=True)
            if paint == 0:
                for z in (front_z(kind), REAR_Z):
                    r.show("mouse_pod", pv, (0, POD_H, z), name="Mini:pod %d %.2f" % (kind, z), prop=True)
                    r.show("mouse_pod_fan", pv, (0, POD_H, z), name="Mini:fan %d %.2f" % (kind, z), prop=True)
    pod(r.part("mouse_pod", ghost=ghost))
    pod_fan(r.part("mouse_pod_fan", ghost=ghost))
    return names


def mini(p, kind, paint):
    # 12-06 (Christian: "too complicated or modern"): one chunky body each, lashed together: a hollow log (longhorn,
    # with two bone prongs), a turtle shell (skipper) or the big gourd (tub), a muddy painted patch in the gang colour,
    # a thick branch down to the front ring, a crooked branch for bars, one stout strut back to the rear ring. No
    # number plate, exhaust, fins, legshield, lamp or bucket fan.
    front = front_z(kind)
    if kind == 0:  # longhorn: a hollow log with a hide seat pad and two bone prongs
        p.rod((0, 0.3, -0.55), (0, 0.33, 0.5), 0.13, 6, "Bark", r_end=0.11, label="log")
        p.ball((0, 0.45, -0.1), (0.12, 0.045, 0.17), "Hide", subdiv=0, label="seat pad")
        p.box((0.12, 0.33, 0.2), (0.03, 0.12, 0.3), paint, rot=(0, 4, 0), label="paint patch")
        for s in (-1, 1):
            p.rod((0.06 * s, 0.32, 0.4), (0.18 * s, 0.36, 1.05), 0.05, 4, "Bone", r_end=0.02, label="prong")
        bar_y, bar_z, stem = 0.86, 0.3, (0, 0.38, 0.38)
    elif kind == 1:  # skipper: a turtle shell, painted, on a bark keel
        p.rod((0, 0.27, -0.45), (0, 0.27, 0.4), 0.08, 5, "Bark", label="keel")
        p.ball((0, 0.38, -0.05), (0.24, 0.14, 0.42), paint, label="shell")
        p.ball((0, 0.47, -0.05), (0.15, 0.06, 0.26), "BarkDark", subdiv=0, label="shell top")
        bar_y, bar_z, stem = 0.8, 0.3, (0, 0.44, 0.3)
    else:  # tub: the gourd, a painted band round it
        p.ball((0, 0.42, -0.2), (0.2, 0.18, 0.32), "Gourd", label="gourd")
        p.prism((0, 0.3, -0.2), (0, 0, 0), 0.205, 0.205, 0.06, 8, paint, label="band")
        p.rod((0, 0.27, -0.1), (0, 0.27, 0.42), 0.07, 5, "Bark", label="foot log")
        bar_y, bar_z, stem = 0.88, 0.33, (0, 0.5, 0.1)
    p.rod(stem, (0.04, bar_y, bar_z), 0.04, 5, "Bark", r_end=0.035, label="stem")
    p.rod((-0.2, bar_y + 0.03, bar_z - 0.02), (0.04, bar_y, bar_z), 0.035, 4, "Bark", label="bar")
    p.rod((0.04, bar_y, bar_z), (0.21, bar_y + 0.05, bar_z - 0.03), 0.035, 4, "Bark", label="bar")
    p.rod((0, 0.32, front - 0.32), (0, POD_H + POD_T, front), 0.045, 5, "Bark", r_end=0.04, label="fork")
    p.rod((0, 0.3, -0.25), (0, POD_H + POD_T, REAR_Z + 0.05), 0.055, 5, "Bark", r_end=0.045, label="strut")


def pod(p):
    # a little lift ring with its glow and hub
    torus(p, (0, 0, 0), (0, 0, 0), POD_R, POD_T, "Metal", n=8, m=4, label="ring")
    p.prism((0, -POD_T - 0.012, 0), (0, 0, 0), POD_R, POD_R, 0.012, 8, "Lift", label="lift glow")
    p.prism((0, -POD_T * 0.7, 0), (0, 0, 0), 0.035, 0.028, POD_T * 1.2, 6, "DarkMetal", label="hub")


def pod_fan(p):
    for i in range(3):
        a = i * 120
        leaf(p, euler((0, a, 0)) @ V(0, 0, 0.035 + 0.045), euler((0, a, 0)) @ euler((0, 0, 28)), (0.022, 0.008, 0.045),
             label="blade")


# ---------------------------------------------------------------------------------------------------- the character
def build():
    r = Rig("Hoverbikes", PALETTE)
    r.pivot("Visual", "Root", (0, 0, 0))
    add_clutch(r)
    add_minis(r)
    r.props.clear()
    return r


def poses():
    return {"rest": {"_air": True}}


CHECK = False  # a vehicle on its own: its riders' checks test it as ghosts
IGNORE = []
EMBED = []
GAPS = []


def shots():
    return [("01_bikes", "rest", (5.5, 3.2, 7.0), (2.2, 0.5, -0.4))]
