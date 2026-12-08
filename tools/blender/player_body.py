# The player's whole body (docs/player-body.md, Lawson 12-06): the mechanic, rigged, with his locomotion and the
# propeller hat's "dragged by the hat" animations. Until now the world only had first-person arms; this body casts the
# player's shadow (and is ready for a third-person view).
#
# Run inside Blender (Blender MCP: exec(open(path).read(), {"__file__": path, "__name__": "__main__"}), or headless:
#   blender --background --factory-startup --python tools/blender/player_body.py).
# Set SIGNAL_LOST_REPO to the checkout to write into.
#
# The body is the pockets-menu figure (Player/MechanicModel.cs) rebuilt in Blender from its own numbers and shape maths
# (tools/blender/softshape.py): the blended suit, sleeves and gloves, the rounded-box cap, face, bands and boots. So the
# propeller hat and its chin strap fit both: short and round, ~1.66 m to the top of the cap, a big head (0.53 x 0.49 x
# 0.49 m, centred 1.37 m up), an egg of a suit over stubby legs, short puffy arms and curled mitten gloves. Bosskit conventions (tools/blender/bosskit.py):
# metres, Z up, facing -Y, every bone pointing up with no roll, so a pose is (pitch, yaw, roll) in degrees:
# + pitch tips the part above a joint forward (so a limb hanging below swings BACK; forward swings are negative),
# + yaw turns to the character's left (+X), + roll lifts the left side (a left arm out to the side is + roll).
#
# Out: Assets/Resources/SignalLost/PlayerBody.fbx (loaded at run time by Player/PlayerBody.cs) with four skinned meshes
# (Body; WorkCap, BushHat and Neckerchief, which Unity shows per island outfit) and one take per clip, named
# PlayerBody_<Clip>; the .blend, the clip table and preview sheets go to art/player-body/.
import bpy, math, os, sys, importlib, json
from mathutils import Vector

REPO = os.environ.get("SIGNAL_LOST_REPO", r"C:\Users\Lawson\signal-lost")
sys.path.insert(0, os.path.join(REPO, "tools", "blender"))
import bosskit
importlib.reload(bosskit)
from bosskit import Boss, srgb, mirror, merge, sym, _fcurves, contact_sheet, FPS

OUT = os.path.join(REPO, "signal-lost", "Assets", "Resources", "SignalLost")
ART = os.path.join(REPO, "art", "player-body")
rad = math.radians

b = Boss("PlayerBody")

# ------------------------------------------------------------ materials (named PlayerBody<Key>; Unity recolours the
# outfit ones per island from World/Outfits.cs, so these are the meadow colours)
def c255(color):
    return srgb(*(round(v * 255) for v in color))

b.material("Suit", c255((0.93, 0.48, 0.15)), rough=0.85)
b.material("Trim", c255((0.9, 0.86, 0.78)), rough=0.85)
b.material("Glove", c255((0.62, 0.44, 0.27)), rough=0.9)
b.material("Skin", c255((0.93, 0.74, 0.58)), rough=0.7)
b.material("SkinShade", c255((0.93 * 0.92, 0.74 * 0.92, 0.58 * 0.92)), rough=0.7)
b.material("Boot", c255((0.25, 0.18, 0.13)), rough=0.8)
b.material("Belt", c255((0.18, 0.16, 0.15)), rough=0.8)
b.material("Patch", c255((0.42, 0.9, 0.86)), rough=0.6)
b.material("Eyes", c255((0.08, 0.07, 0.07)), rough=0.4)
b.material("Stubble", c255((0.47, 0.34, 0.27)), rough=0.9)
b.material("Hat", c255((0.93, 0.48, 0.15)), rough=0.85)
b.material("HatPeak", c255((0.93 * 0.85, 0.48 * 0.85, 0.15 * 0.85)), rough=0.85)
b.material("HatDent", c255((0.93 * 0.88, 0.48 * 0.88, 0.15 * 0.88)), rough=0.85)
b.material("HatBand", c255((0.55, 0.3, 0.18)), rough=0.8)
b.material("GoggleRim", c255((0.82, 0.63, 0.28)), rough=0.4, metal=0.6)
b.material("Lens", c255((0.35, 0.65, 0.75)), rough=0.15)
b.material("Scarf", c255((0.75, 0.3, 0.2)), rough=0.85)

# ------------------------------------------------------------ skeleton
# Hang is the top of the tree and sits in the hat: the propeller-hat clips swing the whole limp body about it.
HANG_Z = 1.5
b.bone("Hang", (0, 0, HANG_Z))
b.bone("Root", (0, 0, 0), "Hang")
b.bone("Pelvis", (0, 0, 0.46), "Root")
b.bone("Spine", (0, 0, 0.78), "Pelvis")
b.bone("Head", (0, 0, 1.17), "Spine")
for side, s in (("L", 1), ("R", -1)):
    b.bone("Arm" + side, (0.28 * s, 0, 1.03), "Spine")
    b.bone("Forearm" + side, (0.28 * s, 0, 0.82), "Arm" + side)
    b.bone("Hand" + side, (0.28 * s, 0, 0.59), "Forearm" + side)   # the wrist: the glove's root (first-person arm clips)
    b.bone("Leg" + side, (0.135 * s, 0, 0.42), "Pelvis")
    b.bone("Shin" + side, (0.135 * s, 0, 0.27), "Leg" + side)
    b.bone("Foot" + side, (0.135 * s, 0, 0.12), "Shin" + side)

GROUP = {}          # part object -> which mesh it joins (Body, Arms, Cap, BushHat, Neckerchief)


def part(ob, group="Body"):
    GROUP[ob.name] = group
    return ob


def band(name, z, height, rx, ry, mat, group="Body", **skin):
    """A flat band round the body (a belt, a hat band), elliptical, rx/ry its half widths."""
    secs = [((0, 0, z - height / 2), rx * 2, ry * 2), ((0, 0, z + height / 2), rx * 2, ry * 2)]
    return part(b.loft(name, secs, (1, 0, 0), (0, 1, 0), 20, 2.0, mat, **skin), group)


# ------------------------------------------------------------ the body, part for part as MechanicModel.BuildFigure
# Built in Unity's figure space with MechanicModel's own numbers and shapes (tools/blender/softshape.py has the maths),
# so this body and the pockets-menu figure are the same surface. Arms hang straight here (the rest pose); the clips'
# STAND pose tips them 8 degrees out, as on the voyage figure.
import bmesh
import numpy as np
sys.path.insert(0, os.path.join(REPO, "tools", "blender"))
import softshape
importlib.reload(softshape)
from softshape import Shape, SoftShape, BALL, SOFT, BAND, trs, apply, to_blender

GRIP = 0.75                     # BuildFigure's default hand curl (the menu figure's fists)
I4 = np.eye(4)


def smoothstep(e0, e1, x):
    t = np.clip((x - e0) / (e1 - e0), 0, 1)
    return t * t * (3 - 2 * t)


def mesh_part(name, verts_u, faces, mat, group="Body", **skin):
    """A part from figure-space vertices: into the Blender frame, one material, skinned (bone=, chain= or weights=)."""
    bm = bmesh.new()
    vs = [bm.verts.new(tuple(v)) for v in to_blender(verts_u)]
    for f in faces:
        try:
            bm.faces.new([vs[i] for i in f])
        except ValueError:
            pass
    bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-6)
    ob = b._object(name, bm, [mat])
    return part(b._skin(ob, **skin), group)


def shaped(name, parent, shape, pos, size, mat, eul=(0, 0, 0), group="Body", segs=(28, 14), **skin):
    """MechanicModel.Part: a Shape of diameter 1 scaled to size, placed under parent (a 4x4). Returns its transform."""
    m = parent @ trs(pos, eul, size)
    v, f = shape.unit_mesh(*segs)
    mesh_part(name, apply(m, v), f, mat, group, **skin)
    return m


def soft_part(name, shape, cell, mat, weights_of, tris, group="Body"):
    """A SoftShape meshed at the menu's cell size, then collapsed in Blender to about tris triangles (the menu's
    meshes are far denser than a player body needs; weights carry through the collapse)."""
    v, quads = shape.build(cell)
    ob = mesh_part(name, v, quads, mat, group, weights=weights_of(v))
    have = 2 * len(ob.data.polygons)
    if have > tris:
        mod = ob.modifiers.new("Decimate", 'DECIMATE')
        mod.ratio = tris / have
        with bpy.context.temp_override(object=ob, active_object=ob):
            bpy.ops.object.modifier_apply(modifier=mod.name)
    return ob


# ---- the suit: belly and chest as one egg, the legs melting in (MechanicModel.SuitMesh)
BELLY_AT, BELLY_SIZE = np.array([0, 0.62, 0.03]), np.array([0.68, 0.64, 0.54])
CHEST_AT, CHEST_SIZE = np.array([0, 0.9, 0.01]), np.array([0.56, 0.56, 0.44])
suit = SoftShape(core_blend=0.09, attach_blend=0.06)
suit.ellipsoid(0, BELLY_AT, BELLY_SIZE * 0.5)
suit.ellipsoid(0, CHEST_AT, CHEST_SIZE * 0.5)
for s in (-1, 1):
    suit.cone(suit.new_group(), (0.135 * s, 0.46, 0), 0.125, (0.135 * s, 0.13, 0.005), 0.112)


def suit_weights(v):
    each = []
    suit.distance(v, each)
    torso = SoftShape.smooth_min(each[0], each[1], 0.09)
    out = []
    for i, p in enumerate(v):
        leg_l, leg_r = each[2][i], each[3][i]          # group 1 (Unity -x) is the left leg
        side, d_leg = ("L", leg_l) if leg_l < leg_r else ("R", leg_r)
        w_leg = float(np.clip((torso[i] - d_leg) / 0.06 + 0.5, 0, 1))
        w_spine = float(smoothstep(0.70, 0.88, p[1]))
        w_shin = float(smoothstep(0.31, 0.23, p[1]))
        ws = {}
        for bone, w in (("Pelvis", (1 - w_leg) * (1 - w_spine)), ("Spine", (1 - w_leg) * w_spine),
                        ("Leg" + side, w_leg * (1 - w_shin)), ("Shin" + side, w_leg * w_shin)):
            if w > 1e-3:
                ws[bone] = ws.get(bone, 0) + w
        out.append(list(ws.items()))
    return out


soft_part("Suit", suit, 0.016, "Suit", suit_weights, 7000)


def ring(name, y, height, mat):
    """MechanicModel.Ring: a band round the belly at a height, just proud of it."""
    g = BALL.girth((y - BELLY_AT[1]) / (BELLY_SIZE[1] * 0.5))
    shaped(name, I4, BAND, (BELLY_AT[0], y, BELLY_AT[2]), (BELLY_SIZE[0] * g + 0.016, height, BELLY_SIZE[2] * g + 0.016),
           mat, segs=(40, 10), weights=None, bone="Pelvis")


ring("Belt", 0.44, 0.065, "Belt")
ring("Stripe", 0.51, 0.045, "Trim")

# The Maintenance Corps patch on the chest (MechanicModel.OnSurface), with its little gear.
px, py = -0.12, 1.01
u, v_ = (px - CHEST_AT[0]) / (CHEST_SIZE[0] * 0.5), (py - CHEST_AT[1]) / (CHEST_SIZE[1] * 0.5)
pz = CHEST_AT[2] + CHEST_SIZE[2] * 0.5 * BALL.front(u, v_)
slope = (BALL.front(u + 0.05, v_) - BALL.front(u - 0.05, v_)) * CHEST_SIZE[2] * 0.5 / (2 * 0.05 * CHEST_SIZE[0] * 0.5)
patch = shaped("Patch", I4, SOFT, (px, py, pz - 0.02 * 0.2), (0.1, 0.1, 0.02), "Patch",
               eul=(0, -math.degrees(math.atan(slope)), 0), bone="Spine")
shaped("PatchGear", patch, SOFT, (0, 0, 0.6), (0.5, 0.5, 0.4), "Trim", segs=(16, 8), bone="Spine")

for s, side in ((-1, "L"), (1, "R")):
    shaped("Boot" + side, I4, Shape(0.7, 0.8), (0.135 * s, 0.065, 0.04), (0.23, 0.14, 0.31), "Boot", bone="Foot" + side)

# ---- arms: a round shoulder melting into a sleeve (MechanicModel.ArmMesh), the cream cuff and the glove
FINGER_W = (0.0235, 0.0245, 0.0235, 0.021)
FINGER_L = (0.05, 0.055, 0.05, 0.04)
KNUCKLE_Z = (0.03, 0.032, 0.03, 0.024)
KNUCKLE_Y = (0.002, 0.003, 0.001, -0.003)
RELAXED = (12, 15, 19, 24)
SPLAY = (-5, -1.5, 2, 6)
lerp = lambda a, b_, t: a + (b_ - a) * t

def sleeve_weights(v, arm_b, fore_b, hand_b):
    """Shoulder to elbow blends Arm into Forearm, elbow to cuff Forearm into Hand, in straight ramps along the sleeve.
    So the sleeve stretches evenly when the first-person arm clips lengthen the arm (tools/blender/player_arms.py), and
    bends round like a soft sleeve in the body clips."""
    out = []
    for y in v[:, 1]:
        if y >= 0.98:
            out.append([(arm_b, 1.0)])
        elif y >= 0.82:
            t = float((0.98 - y) / 0.16)
            out.append([(arm_b, 1 - t), (fore_b, t)])
        elif y >= 0.66:
            t = float((0.82 - y) / 0.16)
            out.append([(fore_b, 1 - t), (hand_b, t)])
        else:
            out.append([(hand_b, 1.0)])
    return out


for s, side in ((-1, "L"), (1, "R")):
    arm_b, fore_b = "Arm" + side, "Forearm" + side
    shoulder = trs((0.28 * s, 1.03, 0))
    sleeve = SoftShape(core_blend=0.05)
    sleeve.ellipsoid(0, (-0.02 * s, -0.035, 0), (0.085, 0.08, 0.085), shoulder)
    sleeve.cone(0, (0, -0.06, 0), 0.08, (0, -0.335, 0.005), 0.07, shoulder)
    soft_part("Sleeve" + side, sleeve, 0.011, "Suit",
              lambda v: sleeve_weights(v, arm_b, fore_b, "Hand" + side), 1600, group="Arms")
    shaped("Cuff" + side, shoulder, BAND, (0, -0.34, 0), (0.155, 0.05, 0.165), "Trim", segs=(24, 8), group="Arms",
           bone="Hand" + side)

    # The glove (MechanicModel.Hand): bones laid out as Hand.Build, curled to GRIP, meshed in hand units x 1.75.
    hand = shoulder @ trs((0, -0.44, 0), (90, 90 * s, 0), 1.75)
    glove = SoftShape(core_blend=0.014, attach_blend=0.01, joint_blend=0.004)
    glove.scale_blends(1.75)
    glove.round_box(0, (0, -0.003, -0.014), (0.03, 0.009, 0.027), 0.017, hand)
    glove.ellipsoid(0, (0.002 * s, 0.007, -0.018), (0.043, 0.021, 0.041), hand)
    glove.ellipsoid(0, (0.003 * s, 0.004, 0.022), (0.046, 0.018, 0.018), hand)
    glove.ellipsoid(0, (-0.03 * s, -0.014, -0.026), (0.023, 0.02, 0.031), hand)
    glove.cone(0, (0, -0.003, -0.045), 0.031, (0, -0.003, -0.066), 0.032, hand)
    for i in range(4):
        x = -(1.5 - i) * 0.0205 * s
        knuckle = hand @ trs((x, KNUCKLE_Y[i], KNUCKLE_Z[i]), (lerp(RELAXED[i], 84, GRIP), SPLAY[i] * (1 - GRIP * 0.7) * s, 0))
        middle = knuckle @ trs((0, 0, FINGER_L[i] * 0.52), (lerp(16 + i * 3, 100, GRIP), 0, 0))
        r, l1, l2 = FINGER_W[i] * 0.6, FINGER_L[i] * 0.52, FINGER_L[i] * 0.48
        g = glove.new_group()
        glove.cone(g, (0, 0, -0.006), r, (0, 0, l1), r * 0.96, knuckle)
        glove.cone(g, (0, 0, 0), r * 0.96, (0, -0.0015, l2 - r * 0.25), r * 0.9, middle)
    thumb = hand @ trs((-0.04 * s, -0.008, -0.012), (lerp(14, 30, GRIP), lerp(-38, 40, GRIP) * s, lerp(-10, -25, GRIP) * s))
    tip = thumb @ trs((0, 0, 0.032), (lerp(10, 28, GRIP), 0, 0))
    g = glove.new_group()
    glove.cone(g, (0, 0, -0.01), 0.0185, (0, 0, 0.032), 0.017, thumb)
    glove.cone(g, (0, 0, 0), 0.017, (0, -0.001, 0.02), 0.0155, tip)
    soft_part("Glove" + side, glove, 0.0024 * 1.75, "Glove", lambda v: [[("Hand" + side, 1.0)]] * len(v), 1800,
              group="Arms")

# ---- head and face (MechanicModel.BuildHead), in head units under the head's own scale
HEAD_SHAPE, CAP_SHAPE = Shape(0.92, 0.9), Shape(0.85, 0.92)
HEAD = trs((0, 1.37, 0.02), (0, 0, 0), (0.53, 0.49, 0.49))
shaped("HeadBall", I4, HEAD_SHAPE, (0, 1.37, 0.02), (0.53, 0.49, 0.49), "Skin", segs=(48, 28), bone="Head")


def face_z(x, y):
    return 0.5 * HEAD_SHAPE.front(x / 0.5, y / 0.5)


def on_face(name, mat, shape, x, y, size, inset, segs=(16, 8)):
    d = 0.02
    yaw = math.degrees(math.atan((face_z(x + d, y) - face_z(x - d, y)) / (2 * d)))
    pitch = math.degrees(math.atan((face_z(x, y + d) - face_z(x, y - d)) / (2 * d)))
    shaped(name, HEAD, shape, (x, y, face_z(x, y) - inset), size, mat, eul=(pitch, -yaw, 0), segs=segs, bone="Head")


for s, side in ((-1, "L"), (1, "R")):
    shaped("Eye" + side, HEAD, SOFT, (0.18 * s, -0.03, face_z(0.18 * s, -0.03) - 0.006), (0.11, 0.1, 0.04), "Eyes",
           segs=(20, 10), bone="Head")
shaped("Nose", HEAD, BALL, (0, -0.15, face_z(0, -0.15) + 0.02), (0.11, 0.13, 0.1), "SkinShade", segs=(20, 12), bone="Head")
on_face("Mouth", "Eyes", Shape(0.4, 0.5), 0, -0.255, (0.17, 0.03, 0.03), 0.004)
STUBBLE = [(-0.12, -0.31), (-0.06, -0.325), (0, -0.315), (0.06, -0.33), (0.12, -0.31), (-0.09, -0.37), (-0.03, -0.38),
           (0.035, -0.375), (0.095, -0.365), (-0.045, -0.42), (0.02, -0.425), (-0.19, -0.27), (-0.22, -0.21),
           (0.19, -0.275), (0.225, -0.215), (-0.16, -0.35), (0.165, -0.345)]
for i, (x, y) in enumerate(STUBBLE):
    on_face("Stubble%d" % i, "Stubble", BALL, x, y, (0.019, 0.019, 0.01), 0.003, segs=(8, 4))

# The orange work cap with its cream badge (its own mesh: hidden for the bush hat, and under the propeller hat).
CAP_AT, CAP_SIZE = (0, 0.25, -0.01), (1.06, 0.64, 1.06)
shaped("CapDome", HEAD, CAP_SHAPE, CAP_AT, CAP_SIZE, "Hat", group="Cap", segs=(48, 24), bone="Head")
shaped("CapPeak", HEAD, Shape(0.35, 0.7), (0, 0.08, face_z(0, 0.08) + 0.11), (0.88, 0.07, 0.36), "HatPeak", eul=(10, 0, 0),
       group="Cap", segs=(32, 10), bone="Head")
badge_z = CAP_AT[2] + CAP_SIZE[2] * 0.5 * CAP_SHAPE.front(0, (0.27 - CAP_AT[1]) / (CAP_SIZE[1] * 0.5))
shaped("CapBadge", HEAD, SOFT, (0, 0.27, badge_z - 0.005), (0.2, 0.15, 0.04), "Trim", eul=(-12, 0, 0), group="Cap",
       segs=(20, 10), bone="Head")

# The bush hat with goggles on its band (islands whose outfit has one: the desert).
shaped("BushBrim", HEAD, Shape(0.25, 0.95), (0, 0.36, 0.01), (1.55, 0.07, 1.5), "Hat", eul=(-6, 0, 0), group="BushHat",
       segs=(48, 10), bone="Head")
shaped("BushCrown", HEAD, Shape(0.7, 0.9), (0, 0.55, -0.01), (0.9, 0.42, 0.86), "Hat", group="BushHat", segs=(40, 16),
       bone="Head")
shaped("BushDent", HEAD, Shape(0.4, 0.9), (0, 0.75, -0.01), (0.6, 0.06, 0.5), "HatDent", group="BushHat", segs=(32, 8),
       bone="Head")
shaped("BushBand", HEAD, BAND, (0, 0.42, -0.01), (0.93, 0.1, 0.89), "HatBand", group="BushHat", segs=(40, 8), bone="Head")
for s, side in ((-1, "L"), (1, "R")):
    rim = shaped("Goggle" + side, HEAD, BALL, (0.17 * s, 0.45, 0.44), (0.24, 0.18, 0.08), "GoggleRim", eul=(-20, 0, 0),
                 group="BushHat", segs=(20, 10), bone="Head")
    shaped("Lens" + side, rim, BALL, (0, 0, 0.3), (0.75, 0.7, 0.6), "Lens", group="BushHat", segs=(20, 10), bone="Head")

# The neckerchief, tied where the head meets the chest with its point down the front (desert).
shaped("Kerchief", I4, BAND, (0, 1.15, 0.02), (0.42, 0.07, 0.38), "Scarf", group="Neckerchief", segs=(32, 8), bone="Spine")
shaped("KerchiefPoint", I4, SOFT, (0, 1.08, 0.2), (0.15, 0.15, 0.03), "Scarf", eul=(-15, 0, 45), group="Neckerchief",
       segs=(16, 8), bone="Spine")

# ------------------------------------------------------------ clips
BONES = list(b.order)
b.base = {k: (0, 0, 0) for k in BONES}
b.base["Root@"] = (0, 0, 0)
STAND = sym({"ArmL": (0, 0, 8), "ForearmL": (-4, 0, 0)})   # as the voyage figure: arms 8 degrees out
b.base.update(STAND)


def clip(name, keys, loop=False, events=None):
    keys = [(f, dict(p)) for f, p in keys]
    keys[0][1].setdefault("Root@", b.base["Root@"])
    b.clip(name, keys, loop, events)


def cycle(frames, step, pose_at):
    """Keys every `step` frames over a loop of `frames`, pose_at(phase 0..2pi); the last key repeats the first."""
    out = []
    for f in range(0, frames + 1, step):
        out.append((f, pose_at(2 * math.pi * (f % frames) / frames)))
    return out


S = math.sin
IDLE_OUT = 30   # degrees the idle arms hang out from the sides

# Idle: breathing, a little sway. The arms hang just clear of the suit (Lawson 12-07: at 18 degrees out the upper arms
# sank into the egg of a suit's sides when standing still), the elbows a touch bent so the gloves rest by the hips.
clip("Idle", cycle(72, 12, lambda p: merge(STAND, {
    "Spine": (1.5 * S(p), 0, 0), "Head": (-1.5 * S(p), 1.5 * S(p * 0.5), 0), "Root@": (0, -0.006 * (1 - math.cos(p)) / 2, 0),
    "ArmL": (-4 + 1.5 * S(p), 0, IDLE_OUT - S(p)), "ForearmL": (-8, 0, -6), "ArmR": (-4 + 1.5 * S(p), 0, -IDLE_OUT + S(p)),
    "ForearmR": (-8, 0, 6)})), loop=True)

# Walk: a waddle. Two steps a cycle; the body bobs and rolls over the planted foot, arms swing against the legs.
walk0 = merge(STAND, {"LegL": (-26, 0, 0), "ShinL": (8, 0, 0), "FootL": (14, 0, 0), "LegR": (22, 0, 0), "ShinR": (14, 0, 0),
                      "FootR": (-12, 0, 0), "ArmL": (16, 0, 18), "ForearmL": (-10, 0, 0), "ArmR": (-24, 0, -18), "ForearmR": (-22, 0, 0),
                      "Pelvis": (0, -6, 0), "Spine": (2, 8, 0), "Head": (0, -3, 0), "Root@": (0, -0.005, 0)})
walk1 = merge(STAND, {"LegL": (-2, 0, 0), "ShinL": (2, 0, 0), "LegR": (-12, 0, 0), "ShinR": (42, 0, 0), "FootR": (-18, 0, 0),
                      "ArmL": (-2, 0, 18), "ArmR": (-6, 0, -18), "Pelvis": (0, 0, 4), "Spine": (2, 0, -3), "Root@": (0, 0.03, 0)})
clip("Walk", [(0, walk0), (8, walk1), (16, mirror(walk0)), (24, mirror(walk1)), (32, walk0)], loop=True)

# Run: leaning in, elbows bent, a bigger bounce.
run0 = merge(STAND, {"LegL": (-48, 0, 0), "ShinL": (14, 0, 0), "FootL": (10, 0, 0), "LegR": (34, 0, 0), "ShinR": (52, 0, 0),
                     "FootR": (-20, 0, 0), "ArmL": (40, 0, 16), "ForearmL": (-70, 0, 0), "ArmR": (-52, 0, -14), "ForearmR": (-82, 0, 0),
                     "Pelvis": (6, -8, 0), "Spine": (10, 10, 0), "Head": (-10, -4, 0), "Root@": (0, -0.012, 0)})
run1 = merge(STAND, {"LegL": (-12, 0, 0), "ShinL": (20, 0, 0), "LegR": (-30, 0, 0), "ShinR": (96, 0, 0), "FootR": (-30, 0, 0),
                     "ArmL": (6, 0, 16), "ForearmL": (-72, 0, 0), "ArmR": (-12, 0, -16), "ForearmR": (-76, 0, 0),
                     "Pelvis": (6, 0, 4), "Spine": (10, 0, -3), "Head": (-10, 0, 0), "Root@": (0, 0.06, 0)})
clip("Run", [(0, run0), (5, run1), (10, mirror(run0)), (15, mirror(run1)), (20, run0)], loop=True)

# Crouch: knees bent, leaning forward, hands ready.
CROUCH = merge(STAND, sym({"LegL": (-60, 0, 4), "ShinL": (104, 0, 0), "FootL": (-44, 0, 0), "ArmL": (-22, 0, 22),
                           "ForearmL": (-34, 0, 0)}), {"Spine": (16, 0, 0), "Head": (-14, 0, 0), "Root@": (0, -0.12, -0.04)})
clip("CrouchIdle", cycle(60, 15, lambda p: merge(CROUCH, {"Spine": (16 + 1.5 * S(p), 0, 0)})), loop=True)


def crouch_walk(p):
    swing = 18 * S(p)
    lift = max(0.0, -S(p)) * 22, max(0.0, S(p)) * 22
    return merge(CROUCH, {"LegL": (-60 - swing, 0, 4), "ShinL": (104 + lift[0], 0, 0), "FootL": (-44 - lift[0] * 0.5, 0, 0),
                          "LegR": (-60 + swing, 0, -4), "ShinR": (104 + lift[1], 0, 0), "FootR": (-44 - lift[1] * 0.5, 0, 0),
                          "ArmL": (-22 + 14 * S(p), 0, 22), "ArmR": (-22 - 14 * S(p), 0, -22), "Pelvis": (0, -5 * S(p), 0),
                          "Root@": (0, -0.12 + 0.015 * abs(math.cos(p)), -0.04)})
clip("CrouchWalk", cycle(36, 6, crouch_walk), loop=True)

# Jump (the rise): knees tucked, arms flung up. Fall: legs dangling, arms out, a little flailing.
clip("Jump", [(0, merge(STAND, {"LegL": (-20, 0, 0), "ShinL": (30, 0, 0)})),
              (8, merge(STAND, {"LegL": (-38, 0, 0), "ShinL": (62, 0, 0), "FootL": (-14, 0, 0), "LegR": (-12, 0, 0), "ShinR": (44, 0, 0),
                                "ArmL": (-42, 0, 48), "ForearmL": (-36, 0, 0), "ArmR": (-30, 0, -52), "ForearmR": (-30, 0, 0),
                                "Spine": (-6, 0, 0), "Head": (-6, 0, 0)})),
              (14, merge(STAND, {"LegL": (-34, 0, 0), "ShinL": (58, 0, 0), "FootL": (-12, 0, 0), "LegR": (-14, 0, 0), "ShinR": (46, 0, 0),
                                 "ArmL": (-38, 0, 52), "ForearmL": (-32, 0, 0), "ArmR": (-28, 0, -55), "ForearmR": (-28, 0, 0),
                                 "Spine": (-5, 0, 0), "Head": (-5, 0, 0)}))])
clip("Fall", cycle(24, 4, lambda p: merge(STAND, {
    "LegL": (-16 + 6 * S(p), 0, 4), "ShinL": (26 + 8 * S(p + 1), 0, 0), "FootL": (16, 0, 0),
    "LegR": (-8 - 6 * S(p), 0, -4), "ShinR": (20 - 8 * S(p + 1), 0, 0), "FootR": (18, 0, 0),
    "ArmL": (-22, 0, 68 + 8 * S(p)), "ForearmL": (-28, 0, 0), "ArmR": (-22, 0, -68 + 8 * S(p + 2)), "ForearmR": (-28, 0, 0),
    "Head": (-6, 0, 0)})), loop=True)

# Slide: feet first, leaning back on the ground, one leg out in front, arms back for balance.
SLIDE = merge(STAND, {"Root": (-38, 0, 0), "Root@": (0, -0.06, 0.08), "LegL": (-58, 0, 6), "ShinL": (16, 0, 0), "FootL": (-20, 0, 0),
                      "LegR": (-32, 0, -10), "ShinR": (78, 0, 0), "FootR": (-10, 0, 0), "Spine": (6, 0, 0), "Head": (26, 0, 0),
                      "ArmL": (34, 0, 44), "ForearmL": (-24, 0, 0), "ArmR": (30, 0, -48), "ForearmR": (-20, 0, 0)})
clip("Slide", cycle(20, 5, lambda p: merge(SLIDE, {"Head": (26 + 1.5 * S(2 * p), 0, 0), "ArmL": (34, 0, 44 + 3 * S(p)),
                                                     "ArmR": (30, 0, -48 + 3 * S(p + 1))})), loop=True)

# ---- The propeller hat drags him about: he goes limp and hangs from the chin strap, the hat doing all the work.
# Hang (in the hat) is the pivot. Limbs lag a quarter swing behind the body, like a rag doll.
LIMP = merge(STAND, {"Head": (8, 0, 5), "Spine": (6, 0, 0), "ArmL": (-6, 0, 14), "ForearmL": (-8, 0, 0), "ArmR": (-4, 0, -12),
                     "ForearmR": (-10, 0, 0), "LegL": (-6, 0, 2), "ShinL": (14, 0, 0), "FootL": (26, 0, 0), "LegR": (2, 0, -2),
                     "ShinR": (20, 0, 0), "FootR": (32, 0, 0)})

# Lift-off: yanked up by the head: chin up, arms and legs flung, then everything flops.
clip("HatLiftoff", [
    (0, STAND),
    (4, merge(STAND, {"Root@": (0, 0.05, 0), "Head": (-12, 0, 0), "Spine": (-6, 0, 0), "ArmL": (14, 0, 36), "ForearmL": (-4, 0, 0),
                      "ArmR": (16, 0, -34), "ForearmR": (-6, 0, 0), "LegL": (-36, 0, 4), "ShinL": (52, 0, 0), "FootL": (30, 0, 0),
                      "LegR": (22, 0, -4), "ShinR": (30, 0, 0), "FootR": (20, 0, 0)})),
    (10, merge(LIMP, {"Hang": (6, 0, -4), "Head": (14, 0, 9), "ArmL": (-32, 0, 56), "ForearmL": (-42, 0, 0), "ArmR": (-26, 0, -50),
                      "ForearmR": (-36, 0, 0), "LegL": (12, 0, 4), "ShinL": (22, 0, 0), "LegR": (-26, 0, -6), "ShinR": (56, 0, 0)})),
    (16, merge(LIMP, {"Hang": (-3, 0, 2), "ArmL": (2, 0, 10), "ArmR": (4, 0, -8)})),
    (22, merge(LIMP, {"Hang": (3, 0, -1)}))], events={"limp": 16})


def dangle(p):
    """Hanging still in the air: a slow pendulum swing, the head lolling, limbs swinging after the body."""
    lag = p - math.pi / 2
    return merge(LIMP, {
        "Hang": (5 * S(p), 0, 3 * S(p + 1.2)), "Head": (8 + 3 * S(lag), 0, 5 + 4 * S(lag + 1.2)), "Spine": (6 + 2 * S(lag), 0, 0),
        "ArmL": (-6 - 9 * S(lag), 0, 14 + 4 * S(lag + 1.2)), "ArmR": (-4 - 9 * S(lag), 0, -12 + 4 * S(lag + 1.2)),
        "ForearmL": (-8 - 6 * S(lag - 0.6), 0, 0), "ForearmR": (-10 - 6 * S(lag - 0.6), 0, 0),
        "LegL": (-6 - 7 * S(lag), 0, 2 + 3 * S(lag + 1.2)), "LegR": (2 - 7 * S(lag), 0, -2 + 3 * S(lag + 1.2)),
        "ShinL": (14 + 6 * S(lag - 0.6), 0, 0), "ShinR": (20 + 6 * S(lag - 0.6), 0, 0)})
clip("HatDangle", cycle(72, 6, dangle), loop=True)


def drag(p):
    """Towed along by the hat: the body trails behind it at a slant, arms and legs streaming back and flapping."""
    f = 2 * p
    return merge(LIMP, {
        "Hang": (32 + 3 * S(p), 0, 2.5 * S(p + 0.8)), "Head": (-8 + 2 * S(f), 0, 3 * S(p)), "Spine": (-6, 0, 0),
        "ArmL": (42 + 10 * S(f), 0, 26 + 6 * S(f + 1)), "ForearmL": (-12 + 10 * S(f + 0.7), 0, 0),
        "ArmR": (40 + 10 * S(f + 2.2), 0, -24 + 6 * S(f + 3.2)), "ForearmR": (-10 + 10 * S(f + 2.9), 0, 0),
        "LegL": (12 + 11 * S(f), 0, 4), "ShinL": (22 + 16 * S(f + 1), 0, 0), "FootL": (40, 0, 0),
        "LegR": (14 + 11 * S(f + math.pi), 0, -4), "ShinR": (24 + 16 * S(f + math.pi + 1), 0, 0), "FootR": (42, 0, 0)})
clip("HatDrag", cycle(48, 4, drag), loop=True)


def back(p):
    """Flying backwards (Lawson 12-07: "let the player fly backwards"): he keeps facing the way he looks while the hat
    hauls him back, so the body trails the other way, feet and arms streaming out in front, the head tipped forward to
    watch where he has been."""
    f = 2 * p
    return merge(LIMP, {
        "Hang": (-26 + 3 * S(p), 0, 2.5 * S(p + 0.8)), "Head": (12 + 2 * S(f), 0, 3 * S(p)), "Spine": (6, 0, 0),
        "ArmL": (-38 + 9 * S(f), 0, 30 + 6 * S(f + 1)), "ForearmL": (-20 + 8 * S(f + 0.7), 0, 0),
        "ArmR": (-36 + 9 * S(f + 2.2), 0, -28 + 6 * S(f + 3.2)), "ForearmR": (-18 + 8 * S(f + 2.9), 0, 0),
        "LegL": (-30 + 9 * S(f), 0, 5), "ShinL": (16 + 10 * S(f + 1), 0, 0), "FootL": (8, 0, 0),
        "LegR": (-26 + 9 * S(f + math.pi), 0, -5), "ShinR": (18 + 10 * S(f + math.pi + 1), 0, 0), "FootR": (10, 0, 0)})
clip("HatBack", cycle(48, 4, back), loop=True)


def glide(p):
    """Out of puff and sinking: a gentle sway, arms drifting up and out, legs paddling slowly."""
    return merge(LIMP, {
        "Hang": (3 * S(p), 0, 2 * S(p + 1)), "Head": (2, 0, 3 * S(p)),
        "ArmL": (-12, 0, 46 + 8 * S(p)), "ForearmL": (-26, 0, 0), "ArmR": (-12, 0, -46 + 8 * S(p + 0.8)), "ForearmR": (-26, 0, 0),
        "LegL": (-14 + 12 * S(p), 0, 3), "ShinL": (30 + 14 * S(p + 1), 0, 0), "FootL": (22, 0, 0),
        "LegR": (-14 - 12 * S(p), 0, -3), "ShinR": (30 - 14 * S(p + 1), 0, 0), "FootR": (24, 0, 0)})
clip("HatGlide", cycle(60, 6, glide), loop=True)

# Touch-down: the knees buckle, then he finds his feet.
clip("HatLand", [
    (0, merge(LIMP, {"LegL": (-8, 0, 2), "ShinL": (6, 0, 0), "FootL": (14, 0, 0), "LegR": (-6, 0, -2), "ShinR": (8, 0, 0), "FootR": (16, 0, 0)})),
    (4, merge(STAND, sym({"LegL": (-36, 0, 6), "ShinL": (66, 0, 0), "FootL": (-30, 0, 0), "ArmL": (-36, 0, 42), "ForearmL": (-32, 0, 0)}),
              {"Root@": (0, -0.1, -0.02), "Spine": (18, 0, 0), "Head": (-8, 0, 0)})),
    (12, merge(STAND, {"Root@": (0, 0.012, 0), "Spine": (-4, 0, 0), "ArmL": (-8, 0, 26), "ArmR": (-8, 0, -26)})),
    (21, STAND)])

# ---- Cutscenes (Adam 12-06 playtest: the code-built figure's stiff one-piece arm missed his mouth and hit his head).
# Cutscene/CutsceneMechanic.cs plays these on a copy of this body, with the burger or bottle in the right glove. The
# arm angles were solved in Blender so the glove lands on the mouth (the body's arms are short: 0.44 m to the wrist),
# with a real elbow bend: the right shoulder is at (-0.28, 0, 1.03), the mouth about (-0.02, -0.37, 1.2).
HOLD = merge(STAND, {"ArmR": (-15, 20, 5), "ForearmR": (-80, 0, 0)})            # the burger or bottle in front of the chest
BITE = merge(STAND, {"ArmR": (-110, 20, -30), "ForearmR": (-10, 0, 0), "Head": (8, 0, 0), "Spine": (3, 0, 0)})
SWIG = merge(STAND, {"ArmR": (-120, 10, -35), "ForearmR": (-10, 0, 0), "Head": (-12, 0, 0), "Spine": (-6, 0, 0)})

# CabIdle: at the controls, a bit worse for wear: a slow drunken sway, the head lolling, the snack held ready.
clip("CabIdle", cycle(72, 8, lambda p: merge(HOLD, {
    "Spine": (2 + 1.5 * S(p), 0, 3 * S(p)), "Head": (-2 + 2 * S(p + 1), 3 * S(p * 0.5), -4 * S(p + 0.6)),
    "Pelvis": (0, 0, -1.5 * S(p)), "ArmL": (-4 + 2 * S(p), 0, 14 + 2 * S(p + 1)), "ForearmL": (-10, 0, 0)})), loop=True)

# CabBite: up to the mouth, a big bite (the head dips to meet it), three chews as the burger comes back down.
clip("CabBite", [
    (0, HOLD),
    (10, merge(BITE, {"Head": (2, 0, 0)})),
    (14, merge(BITE, {"Head": (12, 0, 0), "Spine": (5, 0, 0)})),                       # chomp
    (19, merge(BITE, {"ArmR": (-96, 20, -26), "ForearmR": (-26, 0, 0), "Head": (-4, 0, 0)})),   # tear it off
    (25, merge(HOLD, {"ArmR": (-50, 20, -14), "ForearmR": (-64, 0, 0), "Head": (5, 0, 2)})),
    (31, merge(HOLD, {"Head": (-3, 0, -2)})), (37, merge(HOLD, {"Head": (5, 0, 2)})),
    (43, merge(HOLD, {"Head": (-3, 0, -2)})), (52, HOLD)], events={"bite": 14})

# CabSwig: the bottle up, its neck to his lips, the head tipped back for a long pull, a shudder, then down.
clip("CabSwig", [
    (0, HOLD),
    (12, SWIG),
    (20, merge(SWIG, {"Head": (-16, 0, 0), "Spine": (-8, 0, 0)})),
    (34, merge(SWIG, {"Head": (-17, 0, 2), "Spine": (-9, 0, 0)})),
    (40, merge(SWIG, {"Head": (-10, 0, -3)})),
    (48, merge(HOLD, {"Head": (6, 0, 0), "Spine": (4, 0, 0)})),                         # the shudder
    (52, merge(HOLD, {"Head": (-4, 0, 3)})), (60, HOLD)], events={"glug": 14})


def dragged(p):
    """Hauled along on his back by the wrists (Unity lays him down; this is in standing space): both arms straight up
    over the head where Cavendish holds them, the body limp, the head lolling, the legs bumping and flopping a beat
    behind like a rag doll's (the propeller hat's dangle, on the ground)."""
    lag, f = p - math.pi / 2, 2 * p
    return merge(LIMP, {
        "ArmL": (-172, 0, 10 + 2 * S(p)), "ForearmL": (-4, 0, 0), "ArmR": (-172, 0, -10 + 2 * S(p + 1)), "ForearmR": (-4, 0, 0),
        "HandL": (10, 0, 0), "HandR": (10, 0, 0),
        "Spine": (-4 + 2 * S(f), 3 * S(p), 0), "Pelvis": (0, 4 * S(lag), 2 * S(f)),
        "Head": (10 + 6 * S(lag), 4 * S(p + 0.5), 14 * S(p * 0.5 + 0.4)),
        "LegL": (-8 + 6 * S(f), -6, 8 + 4 * S(lag)), "ShinL": (18 + 12 * S(f + 0.9), 0, 0), "FootL": (34, 0, 0),
        "LegR": (-4 + 6 * S(f + 2.1), 8, -10 + 4 * S(lag + 1.4)), "ShinR": (24 + 12 * S(f + 3.0), 0, 0), "FootR": (36, 0, 0)})
clip("Dragged", cycle(48, 4, dragged), loop=True)

# ------------------------------------------------------------ build: armature + one skinned mesh per group
arm_data = bpy.data.armatures.new(b.name + "Armature")
arm = bpy.data.objects.new(b.name + "Rig", arm_data)
b.scene.collection.objects.link(arm)
view_layer = b.scene.view_layers[0]
view_layer.objects.active = arm
with bpy.context.temp_override(scene=b.scene, view_layer=view_layer, active_object=arm, object=arm):
    bpy.ops.object.mode_set(mode='EDIT')
    for name in b.order:
        head, parent = b.bones[name]
        eb = arm_data.edit_bones.new(name)
        eb.head = head
        eb.tail = head + Vector((0, 0, 0.12))
        eb.roll = 0.0
        if parent is not None:
            eb.parent = arm_data.edit_bones[parent]
            eb.use_connect = False
    bpy.ops.object.mode_set(mode='OBJECT')
b.arm = arm
for pb in arm.pose.bones:
    pb.rotation_mode = 'XYZ'

meshes = []
unweighted = 0
MESH_NAME = {"Body": "Body", "Arms": "Arms", "Cap": "WorkCap", "BushHat": "BushHat", "Neckerchief": "Neckerchief"}
by_group = {}
for o in b.parts:
    by_group.setdefault(GROUP.get(o.name, "Body"), []).append(o)
for group in ("Body", "Arms", "Cap", "BushHat", "Neckerchief"):
    obs = by_group[group]
    with bpy.context.temp_override(scene=b.scene, view_layer=view_layer, active_object=obs[0],
                                   selected_editable_objects=obs, selected_objects=obs, object=obs[0]):
        bpy.ops.object.join()
    ob = obs[0]
    old = bpy.data.objects.get(MESH_NAME[group])
    if old is not None and old is not ob:
        old.name = old.name + "_old"
    ob.name = ob.data.name = MESH_NAME[group]
    for poly in ob.data.polygons:
        poly.use_smooth = True
    ob.parent = arm
    mod = ob.modifiers.new("Armature", 'ARMATURE')
    mod.object = arm
    unweighted += sum(1 for v in ob.data.vertices if not v.groups)
    meshes.append(ob)
b.mesh = meshes[0]
table = b.bake_clips()
exec(open(os.path.join(REPO, "tools", "blender", "player_arms.py")).read())   # the first-person arm clips

# ------------------------------------------------------------ export
os.makedirs(OUT, exist_ok=True)
os.makedirs(ART, exist_ok=True)
fbx = os.path.join(OUT, "PlayerBody.fbx")
arm.animation_data.action = None
for pb in arm.pose.bones:
    pb.rotation_euler = (0, 0, 0)
    pb.location = (0, 0, 0)
sel = [arm] + meshes
for ob in b.scene.objects:
    ob.select_set(ob in sel)
with bpy.context.temp_override(scene=b.scene, view_layer=view_layer, selected_objects=sel, active_object=arm):
    bpy.ops.export_scene.fbx(filepath=fbx, use_selection=True, object_types={'ARMATURE', 'MESH'},
                             apply_scale_options='FBX_SCALE_ALL', axis_forward='-Z', axis_up='Y',
                             bake_space_transform=False, mesh_smooth_type='FACE', add_leaf_bones=False,
                             primary_bone_axis='Y', secondary_bone_axis='X', use_armature_deform_only=False,
                             bake_anim=True, bake_anim_use_all_bones=True, bake_anim_use_nla_strips=False,
                             bake_anim_use_all_actions=True, bake_anim_force_startend_keying=True,
                             bake_anim_step=1.0, bake_anim_simplify_factor=0.0, path_mode='STRIP')
clips = [{"name": n, "length": i["length"], "loop": i["loop"],
          "events": [{"name": k, "times": [v]} for k, v in i["events"].items()]} for n, i in table.items()]
with open(os.path.join(ART, "PlayerBodyClips.json"), "w") as f:
    json.dump({"model": "PlayerBody", "clips": clips}, f, indent=1)

# ------------------------------------------------------------ previews: the propeller hat on, posed in each clip
hat_path = os.path.join(OUT, "PropellerHat.fbx")
hat_obs = []
if os.path.exists(hat_path):
    before = set(bpy.data.objects)
    with bpy.context.temp_override(scene=b.scene, view_layer=view_layer):
        bpy.ops.import_scene.fbx(filepath=hat_path, axis_forward='-Z', axis_up='Y')
    hat_obs = [o for o in bpy.data.objects if o not in before]
    holder = bpy.data.objects.new("PreviewHat", None)
    b.scene.collection.objects.link(holder)
    for o in hat_obs:
        if o.parent is None:
            o.parent = holder
    # As MechanicModel wears it: band 1.425 m up, 2.2x, riding on the head bone.
    holder.parent = arm
    holder.parent_type = 'BONE'
    holder.parent_bone = "Head"
    bpy.context.view_layer.update()
    from mathutils import Matrix
    holder.matrix_world = Matrix.Translation((0, 0, 1.425)) @ Matrix.Diagonal((2.2, 2.2, 2.2, 1))
    hat_obs.append(holder)
meshes_by = {m.name: m for m in meshes}
if hat_obs:
    meshes_by["WorkCap"].hide_render = True
meshes_by["BushHat"].hide_render = True
meshes_by["Neckerchief"].hide_render = True

shots = []
side_cam, front_cam, at = (2.6, -2.2, 1.3), (0.9, -3.2, 1.2), (0, 0, 0.85)
for name, frame in (("Idle", 0), ("Walk", 0), ("Walk", 8), ("Run", 0), ("Run", 5), ("CrouchIdle", 0), ("CrouchWalk", 9),
                    ("Jump", 14), ("Fall", 6), ("Slide", 0), ("HatLiftoff", 4), ("HatLiftoff", 10), ("HatDangle", 0),
                    ("HatDangle", 36), ("HatDrag", 0), ("HatDrag", 12), ("HatBack", 0), ("HatBack", 12), ("HatGlide", 15), ("HatLand", 4), ("CabIdle", 0), ("CabBite", 14), ("CabSwig", 20), ("Dragged", 0)):
    view = (3.0, -0.4, 1.3) if name in ("HatDrag", "HatBack", "Run", "Walk", "Slide", "CrouchWalk") else side_cam
    shots.append(("%s_%d" % (name, frame), name, frame, view, at))
shots.append(("Rest_front", None, 0, front_cam, (0, 0, 0.95)))
paths = b.previews(os.path.join(ART, "frames"), shots, size=(520, 600))
contact_sheet(paths, os.path.join(ART, "PlayerBody_sheet.png"), cols=5, scale=1)
# First-person views of the arm clips: only the arms, from the eye (the right shoulder's camera, as the game anchors it).
for m in meshes:
    m.hide_render = m.name != "Arms"
for o in hat_obs:
    o.hide_render = True
eye = (-0.08, 0, 1.35)
fp_shots = []
for name, frame in (("RestR", 0), ("RunR", 6), ("RunR", 18), ("LaserHold", 0), ("LaserCharge", 10), ("LaserJab", 9), ("LaserBash", 10),
                    ("LaserSlam", 9), ("LaserSlam", 16), ("LaserSmashRaised", 0), ("ScannerHold", 0), ("GuardR", 0),
                    ("GuardL", 0), ("GuardRunR", 6), ("GuardRunL", 18), ("FistJab", 14), ("FistCross", 14),
                    ("FistHook", 14), ("FistPound", 14), ("FistPoundL", 14), ("FistFinisher", 17),
                    ("FlaskSwig", 30), ("FlaskGulp", 0)):
    fp_shots.append(("FP_%s_%d" % (name, frame), name, frame, eye, (eye[0], eye[1] - 1, eye[2])))
fp_paths = b.previews(os.path.join(ART, "frames_fp"), fp_shots, size=(640, 360), fov=75)   # the player camera
contact_sheet(fp_paths, os.path.join(ART, "PlayerBody_arms_sheet.png"), cols=4, scale=1)
for o in hat_obs:
    bpy.data.objects.remove(o, do_unlink=True)
for m in meshes:
    m.hide_render = False
bpy.ops.wm.save_as_mainfile(filepath=os.path.join(ART, "PlayerBody.blend"), copy=True)
print("PLAYER_BODY", {"meshes": [m.name for m in meshes], "tris": sum(len(p.vertices) - 2 for m in meshes for p in m.data.polygons),
                      "bones": len(b.order), "clips": list(table), "unweighted": unweighted})
