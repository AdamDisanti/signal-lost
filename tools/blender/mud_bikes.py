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
    "Gourd": ((0.86, 0.55, 0.22), 0), "GourdRib": ((0.68, 0.38, 0.14), 0), "Rust": ((0.55, 0.29, 0.15), 0),
    "Lift": ((0.3, 0.95, 0.85), 1.2), "Paint": ((0.3, 0.2, 0.38), 0), "PaintHi": ((0.42, 0.3, 0.5), 0),
    "Chrome": ((0.82, 0.83, 0.86), 0), "Leather": ((0.1, 0.09, 0.1), 0), "Hide": ((0.36, 0.24, 0.3), 0),
    "HideDark": ((0.27, 0.17, 0.22), 0), "FlameOrange": ((0.9, 0.5, 0.16), 0), "FlameYellow": ((0.92, 0.78, 0.3), 0),
    "FlameRed": ((0.8, 0.3, 0.14), 0), "Lamp": ((1.0, 0.93, 0.7), 1.5), "TailRed": ((1.0, 0.12, 0.08), 1.5),
    "Plate": ((0.95, 0.85, 0.2), 0), "Hull": ((0.8, 0.79, 0.74), 0), "HullDark": ((0.4, 0.43, 0.47), 0),
    "HullStripe": ((0.93, 0.45, 0.12), 0), "Metal": ((0.55, 0.57, 0.6), 0), "DarkMetal": ((0.2, 0.21, 0.23), 0),
    "Rubber": ((0.11, 0.11, 0.12), 0), "Black": ((0.06, 0.06, 0.07), 0), "Glass": ((0.12, 0.3, 0.32), 0),
    "NitroRed": ((0.8, 0.14, 0.12), 0),
    "Paint0": ((0.75, 0.15, 0.15), 0), "Paint1": ((0.2, 0.35, 0.75), 0), "Paint2": ((0.9, 0.7, 0.15), 0),
    "Paint3": ((0.2, 0.6, 0.35), 0),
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
    # the keel: a swamp log tapering to a knob under the cowls
    p.rod((0, 0.35, -0.52), (0, 0.4, 0.95), 0.13, 6, "Bark", r_end=0.11, label="keel")
    p.rod((0, 0.4, 0.95), (0, 0.47, 1.42), 0.11, 6, "Bark", r_end=0.06, label="keel nose")
    # the frame: ship struts from the steering head down to the log and back to the saddle, tail rails over the ring
    p.rod(STEER_HEAD + V(0, -0.02, -0.04), (0, 0.76, 0.02), 0.055, 5, "Hull", label="top strut")
    p.rod(STEER_HEAD + V(0, -0.06, -0.03), (0, 0.46, 0.62), 0.05, 5, "Hull", label="down strut")
    for x in (-0.09, 0.09):
        p.rod((x, 0.78, -0.2), (x * 1.5, 0.82, -1.42), 0.035, 4, "Hull", label="tail rail")
    p.rod((0, 0.76, 0.02), (0, 0.44, -0.36), 0.05, 5, "Hull", label="seat post")
    # the engine: a ship fuel cell on its side with its orange band
    p.prism((0, 0.58, -0.4), (90, 0, 0), 0.18, 0.18, 0.72, 6, "Hull", label="cell")
    p.prism((0, 0.58, -0.08), (90, 0, 0), 0.19, 0.19, 0.1, 6, "HullStripe", label="band")
    # two scrap pipes swept back over the ring to bone-flared ends (the flames come out there)
    for start, mid, end in (((0.1, 0.6, -0.38), (0.26, 0.55, -0.7), PIPE_LOW), ((0.06, 0.7, -0.38), (0.24, 0.69, -0.75), PIPE_HIGH)):
        p.rod(start, mid, 0.045, 5, "Metal", label="pipe")
        p.rod(mid, end, 0.045, 5, "Metal", label="pipe")
        p.prism(end, (-90, 0, 0), 0.05, 0.085, 0.16, 5, "Bone", label="flare")
    for s in (-1, 1):
        # a long bone tusk out front in a purple sheath
        root, mid, tip = V(0.1 * s, 0.42, 0.62), V(0.34 * s, 0.38, 1.6), V(0.3 * s, 0.56, 2.42)
        p.rod(root, mid, 0.08, 5, "Bone", r_end=0.06, label="tusk")
        p.rod(mid, tip, 0.06, 5, "Bone", r_end=0.02, label="tusk tip")
        p.box((0.3 * s, 0.43, 1.35), (0.05, 0.17, 0.55), "Paint", rot=(0, 8 * s, 0), label="sheath")
        # the nose cowl with one painted flame
        cowl = look_rot((s, 0.35, 0.15), (0, 1, -0.25))
        p.box((0.17 * s, 0.66, 0.98), (0.62, 0.34, 0.04), "Paint", rot=cowl, label="cowl")
        p.box((0.19 * s, 0.64, 0.98), (0.4, 0.08, 0.05), "FlameOrange", rot=cowl @ euler((0, 0, -6 * s)), label="flame")
        # a leaf fin at the back, swept up and out
        fin_root, fin_tip = V(0.22 * s, 0.74, -0.9), V(0.74 * s, 1.02, -1.5)
        leaf(p, (fin_root + fin_tip) * 0.5, look_rot(fin_tip - fin_root, (0.25 * s, 1, 0.15)),
             (0.17, 0.02, (fin_tip - fin_root).length * 0.5), label="fin")
        # a peg for his foot
        peg = V(PEG.x * s, PEG.y, PEG.z)
        p.rod((0.08 * s, 0.36, PEG.z - 0.02), peg + V(0.1 * s, 0, 0), 0.032, 4, "Metal", label="peg")


def tank(p):
    # a teardrop gourd painted purple, one flame each side, the speedo
    p.ball((0, 1.02, 0.38), (0.19, 0.15, 0.35), "Paint", rot=(-6, 0, 0), label="gourd")
    p.rod((0, 1.13, 0.72), (0, 1.21, 0.82), 0.035, 4, "Gourd", label="stalk")
    for s in (-1, 1):
        p.ball((0.16 * s, 1.02, 0.45), (0.035, 0.05, 0.16), "FlameRed", rot=(-4, 0, 0), subdiv=0, label="flame")
    p.ball((0, 1.15, 0.25), (0.065, 0.03, 0.065), "Glass", subdiv=0, label="speedo")
    p.prism((0, 1.13, 0.17), (0, 0, 0), 0.05, 0.05, 0.04, 5, "DarkMetal", label="nitro well")
    p.ball((0, 1.17, 0.17), (0.035, 0.018, 0.035), "NitroRed", subdiv=0, label="nitro button")


def back_end(p):
    # the hide saddle with a pillion hump, the bone sissy bar and its pad, the tail cowl, light and plate
    p.ball(SEAT + V(0, -0.06, 0), (0.15, 0.08, 0.31), "Hide", label="saddle")
    p.ball((0, 0.86, -0.66), (0.16, 0.08, 0.17), "HideDark", rot=(-10, 0, 0), subdiv=0, label="pillion")
    for x in (-0.12, 0.12):
        p.rod((x, 0.84, -0.8), (x * 0.8, 1.72, -0.98), 0.035, 4, "Bone", r_end=0.025, label="sissy bar")
    p.rod((-0.11, 1.72, -0.98), (0.11, 1.72, -0.98), 0.03, 4, "Bone", label="cross bone")
    p.box((0, 1.25, -0.88), (0.24, 0.32, 0.06), "Leather", rot=(-12, 0, 0), label="pad")
    p.box((0, 0.86, -1.36), (0.32, 0.36, 0.04), "Paint", rot=look_rot((0, 1, -0.35), (0, 0, 1)), label="tail cowl")
    p.ball(TAIL_LIGHT, (0.08, 0.045, 0.045), "TailRed", subdiv=0, label="tail light")
    p.box(TAIL_LIGHT + V(0, -0.12, 0.03), (0.2, 0.12, 0.025), "Plate", rot=(-30, 0, 0), label="plate")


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
        p.rod(foot, V(0.12 * s, 0.5, 0.27), 0.045, 5, "Chrome", label="oleo")


def rear_fan(p):
    for i in range(4):
        a = i * 90
        leaf(p, euler((0, a, 0)) @ V(0, 0, 0.1 + (RING_R - 0.2) * 0.5), euler((0, a, 0)) @ euler((0, 0, 28)),
             ((RING_R - 0.2) * 0.26, 0.016, (RING_R - 0.2) * 0.5), label="blade")


def front_end(p):
    # the triple clamp, two struts down to the bucket-rim front ring with a little skull on its nose, the seed-pod
    # headlight, the ape-hanger bars (grips at (+-0.5, 0.59, -0.41) here, where his hands go)
    pod = FRONT_POD - STEER_HEAD
    p.box((0, 0.05, 0.02), (0.3, 0.06, 0.14), "HullDark", label="clamp")
    for x in (-0.11, 0.11):
        p.rod((x, 0.07, 0.03), pod + V(x * 1.2, FRONT_T + 0.02, -0.04), 0.035, 4, "Hull", label="fork")
    torus(p, pod, (0, 0, 0), FRONT_R, FRONT_T, "Metal", n=8, m=4, label="front ring")
    p.prism(pod + V(0, -FRONT_T - 0.012, 0), (0, 0, 0), FRONT_R, FRONT_R, 0.012, 8, "Lift", label="lift glow")
    p.ball(pod + V(0, 0.07, FRONT_R + 0.05), (0.05, 0.045, 0.065), "Bone", subdiv=0, label="skull")
    lamp = V(0, -0.1, 0.26)
    p.prism(lamp + V(0, 0, -0.07), (90, 0, 0), 0.1, 0.13, 0.08, 6, "Hull", label="lamp cup")
    p.ball(lamp + V(0, 0, 0.02), (0.11, 0.11, 0.09), "Lamp", subdiv=0, label="lamp")
    for s in (-1, 1):
        riser, top, grip = V(0.09 * s, 0.06, 0), V(0.2 * s, 0.6, -0.3), V(0.44 * s, 0.59, -0.41)
        p.rod(riser, top, 0.03, 4, "Metal", label="bar")
        p.rod(top, grip, 0.03, 4, "Metal", label="bar")
        p.rod(grip, grip + V(0.14 * s, -0.01, -0.01), 0.04, 5, "Rubber", label="grip")
    p.rod((-0.2, 0.6, -0.3), (0.2, 0.6, -0.3), 0.024, 4, "Metal", label="cross bar")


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
    front = front_z(kind)
    if kind == 0:  # longhorn: log keel, two bone prongs, a painted gourd tank, tall bars
        p.rod((0, 0.3, -0.5), (0, 0.34, 0.42), 0.085, 6, "Bark", r_end=0.07, label="keel")
        p.ball((0, 0.47, 0.12), (0.13, 0.1, 0.2), paint, subdiv=0, label="tank")
        for s in (-1, 1):
            p.rod((0.05 * s, 0.32, 0.3), (0.16 * s, 0.29, 0.75), 0.04, 4, "Bone", r_end=0.03, label="prong")
            p.rod((0.16 * s, 0.29, 0.75), (0.14 * s, 0.4, 1.14), 0.03, 4, "Bone", r_end=0.012, label="prong tip")
        p.rod((0, 0.55, 0.32), (0, POD_H + POD_T, front), 0.028, 4, "Hull", label="fork")
        p.rod((0, 0.55, 0.3), (0, 0.95, 0.25), 0.026, 4, "Metal", label="stem")
        p.rod((-0.18, 0.95, 0.25), (0.18, 0.95, 0.25), 0.026, 4, "Metal", label="bars")
    elif kind == 1:  # skipper: a shell of painted hull plate, a number plate, a leaf fin
        p.box((0, 0.32, -0.06), (0.18, 0.06, 0.86), "HullDark", rot=(-3, 0, 0), label="keel")
        for s in (-1, 1):
            p.box((0.1 * s, 0.43, -0.05), (0.03, 0.2, 0.7), paint, rot=(0, 0, -17 * s), label="side plate")
        p.box((0, 0.5, 0.1), (0.18, 0.03, 0.45), paint, rot=(-11, 0, 0), label="top plate")
        p.box((0, 0.62, 0.47), (0.18, 0.16, 0.025), "Hull", rot=(-8, 0, 0), label="number plate")
        p.box((0, 0.62, 0.487), (0.05, 0.1, 0.01), "Black", rot=(-8, 0, 0), label="number")
        leaf(p, (0, 0.675, -0.46), look_rot((0, 0.35, -0.32), (1, 0, 0)), (0.11, 0.015, 0.24), label="fin")
        p.rod((0, 0.5, 0.3), (0, POD_H + POD_T, front), 0.03, 4, "Hull", label="fork")
        p.rod((0, 0.5, 0.3), (0, 0.75, 0.32), 0.026, 4, "Black", label="stem")
        p.rod((-0.2, 0.75, 0.32), (0.2, 0.75, 0.32), 0.026, 4, "Black", label="bars")
    else:  # tub: a round gourd body with a painted band, a leaf legshield and seed-pod lamp, a bucket fan on its back
        p.ball((0, 0.42, -0.2), (0.2, 0.18, 0.32), "Gourd", label="gourd")
        p.prism((0, 0.3, -0.2), (0, 0, 0), 0.205, 0.205, 0.06, 8, paint, label="band")
        p.box((0, 0.24, 0.17), (0.22, 0.05, 0.45), "Bark", label="floorboard")
        leaf(p, (0, 0.51, 0.445), look_rot((0, 0.54, 0.05), (0, 0.1, 1)), (0.15, 0.015, 0.27), label="legshield")
        p.ball((0, 0.7, 0.52), (0.045, 0.045, 0.036), "Lamp", subdiv=0, label="lamp")
        p.rod((-0.18, 0.8, 0.4), (0.18, 0.8, 0.4), 0.026, 4, "Metal", label="bars")
        p.rod((0, 0.8, 0.4), (0, POD_H + POD_T, front), 0.026, 4, "Metal", label="fork")
        p.prism((0, 0.45, -0.5), (-90, 0, 0), 0.12, 0.14, 0.16, 8, "Metal", label="bucket")
        for i in range(3):
            a = i * 120
            leaf(p, V(0, 0.45, -0.6) + euler((-90, 0, 0)) @ (euler((0, a, 0)) @ V(0, 0, 0.065)),
                 euler((-90, 0, 0)) @ euler((0, a, 0)) @ euler((0, 0, 28)), (0.025, 0.008, 0.05), label="fan")
    # struts down to the back ring, and an exhaust can
    p.rod((0, 0.32, -0.3), (0.08, POD_H + POD_T, REAR_Z + 0.05), 0.022, 4, "Hull", label="strut")
    p.rod((0, 0.32, -0.3), (-0.08, POD_H + POD_T, REAR_Z + 0.05), 0.022, 4, "Hull", label="strut")
    p.rod((0.08, 0.32, -0.45), (0.1, 0.38, -0.7), 0.032, 5, "Metal", label="exhaust")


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
