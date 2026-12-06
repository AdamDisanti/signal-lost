# The first-person arm clips (docs/player-body.md, Lawson 12-06: no more hands-only view; the rigged body does
# everything). Run from player_body.py after the body clips are baked; uses its namespace (b, arm, table, ART, REPO).
#
# The poses come from the game itself: art/player-body/arm_poses.json was recorded from the old first-person hand code
# (FirstPersonHands, MiningLaser, PlayerFists, the scanner hold): for every action, where the hand's root goes, in
# camera space, sample by sample. Each clip here puts the body's glove there with a two-bone IK (shoulder, elbow,
# wrist), so the swings, punches and swigs keep their tuned shapes and timing.
#
# The camera space is anchored to each shoulder as the game does (FirstPersonController.RightShoulder: the shoulder is
# 0.2 m out and 0.32 m down from the eye). The body's arms are short (0.44 m to the wrist), and the old hands reached
# as far as 0.82 m, so these clips also stretch the upper arm and forearm (STRETCH), and shrink the glove to the old
# hands' size (handScale 1.2 against the body's 1.75). Unity plays them only in first person, with each arm moved to
# the camera (Player/PlayerBody.cs).
#
# Second pass (Lawson 12-06: the arms felt stiffer than the old hands when running, with the knuckles and running with
# the knuckles):
# - the old hands' sleeve was fixed to the glove, so for the empty-hand and fist clips (ALIGNED) the forearm now runs
#   straight back out of the glove along the old sleeve's line and the upper arm takes up the difference to the
#   shoulder, instead of a two-bone solve bending the wrist;
# - the guard breathes (GuardR, GuardL: the old 6 mm bob, one loop = one breath; Unity sets the phase);
# - the guard pumps with the run (GuardRunR, GuardRunL: the guard swung about the shoulder by the run clip's own arc,
#   as the old hands did);
# - the pound and the finisher move both fists (FistPoundL, FistFinisherL, recorded from PlayerFists.GetPose like the
#   rest).
import json
import math
import numpy as np
from mathutils import Matrix, Vector, Quaternion
from softshape import euler as unity_euler

STRETCH = 1.9
UPPER, LOWER = 0.21, 0.23          # the body's shoulder-elbow and elbow-wrist lengths (bones Arm, Forearm, Hand)
GLOVE_SCALE = 1.75                 # the glove's hand units at rest (player_body.py)
C = np.array([[-1, 0, 0], [0, 0, -1], [0, 1, 0]], float)   # Unity figure axes -> Blender (softshape.to_blender)

poses = json.load(open(os.path.join(ART, "arm_poses.json")))
shoulder_cam = np.array(poses["rightShoulder"], float)
BOB = 0.006                        # PlayerFists.GetPose's breathing bob (metres, camera up)
ALIGNED = ("Rest", "Run", "Guard", "Fist")   # clip-name starts: forearm along the old sleeve
# The old sleeve reached 0.53 hand units (x 1.2) back from the glove, so its far end was always out of view; the
# aligned forearm is as long, so the elbow and the upper arm stay off-screen too (a shorter one fans out at the camera).
OLD_SLEEVE = 0.64


def old_sleeve_u(side_u):
    """The old first-person sleeve's direction in the hand's frame (Unity axes; MechanicModel.BuildHand: a sausage
    along -z, turned (-12, 4 * side, 0)), pointing from the wrist back toward the elbow."""
    return unity_euler((-12, 4 * side_u, 0)) @ np.array([0.0, 0.0, -1.0])


def to_b_rot(m_u):
    return C @ m_u @ C.T


def quat_unity(x, y, z, w):
    q = np.array([x, y, z, w], float)
    x, y, z, w = q / np.linalg.norm(q)
    return np.array([[1 - 2 * (y * y + z * z), 2 * (x * y - z * w), 2 * (x * z + y * w)],
                     [2 * (x * y + z * w), 1 - 2 * (x * x + z * z), 2 * (y * z - x * w)],
                     [2 * (x * z - y * w), 2 * (y * z + x * w), 1 - 2 * (x * x + y * y)]])


def mat4(rot, pos, scale=1.0):
    m = Matrix.Identity(4)
    r = Matrix([list(row) for row in rot]) @ Matrix.Diagonal((scale, scale, scale))
    for i in range(3):
        for j in range(3):
            m[i][j] = r[i][j]
        m[i][3] = pos[i]
    return m


def norm(v):
    n = np.linalg.norm(v)
    return v / n if n > 1e-9 else v


def frame(y_axis, z_hint, fallback):
    """A bone frame (columns X, Y, Z) with Y along y_axis and Z as close to z_hint as it can be."""
    y = norm(y_axis)
    z = z_hint - y * np.dot(z_hint, y)
    if np.linalg.norm(z) < 1e-4:
        z = fallback - y * np.dot(fallback, y)
    z = norm(z)
    x = np.cross(y, z)
    return np.stack([x, y, z], axis=1)


R0 = np.array([[1, 0, 0], [0, 0, -1], [0, 1, 0]], float)   # an up-pointing bone's rest frame: X, Y = up, Z = forward


def arm_pose(side_u, sample, aligned=False):
    """Armature-space matrices for Arm, Forearm and Hand putting the glove at one recorded camera-space pose.
    side_u: 1 for the right arm (Unity +x), -1 for the left. aligned: the forearm runs straight back out of the glove
    along the old sleeve (the upper arm stretches or shrinks to meet it) instead of a two-bone solve."""
    sb = -side_u                                          # Blender x of that side
    tag = "R" if side_u > 0 else "L"
    shoulder_u = np.array([0.28 * side_u, 1.03, 0.0])
    eye_u = shoulder_u - shoulder_cam * np.array([side_u, 1, 1])
    p_u = eye_u + np.array(sample[:3])
    wrist = C @ p_u
    hand_rot = to_b_rot(quat_unity(*sample[3:7]))
    scale = sample[7]
    glove_rest = to_b_rot(unity_euler((90, 90 * side_u, 0)))   # the glove frame at rest (player_body.py: hand)
    hand_bone = hand_rot @ glove_rest.T @ R0

    a = C @ shoulder_u
    l1, l2 = UPPER * STRETCH, LOWER * STRETCH
    if aligned:
        sleeve = norm(hand_rot @ (C @ old_sleeve_u(side_u)))
        elbow = wrist + sleeve * OLD_SLEEVE
        lower = frame(sleeve, hand_bone[:, 2], np.array([0.0, -1.0, 0.0]))
        # Back up to the shoulder; when the elbow lands next to it the forearm's line takes over, so it never flips.
        upper = frame((a - elbow) + sleeve * 0.05, lower[:, 2], np.array([0.0, -1.0, 0.0]))
        return tag, (mat4(upper, a), mat4(lower, elbow), mat4(hand_bone, wrist, scale / GLOVE_SCALE))
    to_wrist = wrist - a
    d = np.linalg.norm(to_wrist)
    u = to_wrist / d
    d = min(max(d, abs(l1 - l2) + 1e-3), (l1 + l2) * 0.999)
    wrist = a + u * d                                     # out of reach: the arm straightens toward it
    pole = norm(np.array([0.7 * sb, 0.4, -1.0]))          # elbows out, back and down
    v = norm(pole - u * np.dot(pole, u))
    along = (l1 * l1 - l2 * l2 + d * d) / (2 * d)
    elbow = a + u * along + v * math.sqrt(max(0.0, l1 * l1 - along * along))

    # Each bone's Y points back up its limb (bones point up at rest, limbs hang down). The upper arm's Z (forward at
    # rest) follows the way the forearm bends; the forearm's Z follows the hand, so the wrist hardly twists.
    upper = frame(-(elbow - a), wrist - elbow, -pole)
    lower = frame(-(wrist - elbow), hand_bone[:, 2], upper[:, 2])
    return tag, (mat4(upper, a), mat4(lower, elbow), mat4(hand_bone, wrist, scale / GLOVE_SCALE))


def key_arm(tag, mats, frame_no, last):
    names = ("Arm" + tag, "Forearm" + tag, "Hand" + tag)
    parent_world = arm.pose.bones["Arm" + tag].parent.bone.matrix_local   # Spine, at rest
    parent_rest = arm.pose.bones["Arm" + tag].parent.bone.matrix_local
    for name, world in zip(names, mats):
        pb = arm.pose.bones[name]
        rest = pb.bone.matrix_local
        basis = (rest.inverted() @ parent_rest) @ parent_world.inverted() @ world
        loc, rot, sca = basis.decompose()
        e = rot.to_euler('XYZ', last.get(name)) if last.get(name) is not None else rot.to_euler('XYZ')
        last[name] = e
        pb.rotation_euler = e
        pb.location = loc
        pb.scale = sca
        pb.keyframe_insert("rotation_euler", frame=frame_no, group=name)
        pb.keyframe_insert("location", frame=frame_no, group=name)
        pb.keyframe_insert("scale", frame=frame_no, group=name)
        parent_world, parent_rest = world, rest


def derived_clips():
    """The breathing guard and the guard pumped by the run, from the recorded guard and run clips."""
    out = {}
    for tag, s in (("R", 1), ("L", -1)):
        guard = poses["clips"]["Guard" + tag]["samples"][0]
        rest = poses["clips"]["Rest" + tag]["samples"][0]
        n = 24
        out["Guard" + tag] = {"side": tag, "loop": True, "samples": [
            [guard[0], guard[1] + BOB * math.sin(2 * math.pi * i / n)] + guard[2:] for i in range(n + 1)]}
        # The run clip is the rest pose swung about the shoulder (FirstPersonController.ArmSwing): take each arc back
        # out of it and swing the guard by it instead.
        sh = shoulder_cam * np.array([s, 1, 1])
        rest_r = quat_unity(*rest[3:7])
        g_p, g_r = np.array(guard[:3]), quat_unity(*guard[3:7])
        run = []
        for smp in poses["clips"]["Run" + tag]["samples"]:
            arc = quat_unity(*smp[3:7]) @ rest_r.T
            p = sh + arc @ (g_p - sh)
            q = Matrix([list(r) for r in arc @ g_r]).to_quaternion()
            run.append([float(p[0]), float(p[1]), float(p[2]), float(q.x), float(q.y), float(q.z),
                        float(q.w), guard[7]])
        out["GuardRun" + tag] = {"side": tag, "loop": True, "samples": run}
    return out


poses["clips"].update(derived_clips())

ad = arm.animation_data or arm.animation_data_create()
arm_table = {}
for clip_name, data in poses["clips"].items():
    side_u = 1 if data["side"] == "R" else -1
    full = "PlayerBody_" + clip_name
    old = bpy.data.actions.get(full)
    if old is not None:
        bpy.data.actions.remove(old)
    act = bpy.data.actions.new(full)
    act.use_fake_user = True
    try:
        slot = act.slots.new(id_type='OBJECT', name=arm.name)
    except Exception:
        slot = None
    ad.action = act
    if slot is not None:
        try:
            ad.action_slot = slot
        except Exception:
            pass
    for pb in arm.pose.bones:
        pb.rotation_euler = (0, 0, 0)
        pb.location = (0, 0, 0)
        pb.scale = (1, 1, 1)
    last = {}
    # Every other bone is keyed at rest, so nothing carries over from another clip when the FBX is baked.
    mine = {n + data["side"] for n in ("Arm", "Forearm", "Hand")}
    for pb in arm.pose.bones:
        if pb.name in mine:
            continue
        for path in ("rotation_euler", "location", "scale"):
            pb.keyframe_insert(path, frame=0, group=pb.name)
    for i, sample in enumerate(data["samples"]):
        tag, mats = arm_pose(side_u, sample, clip_name.startswith(ALIGNED))
        key_arm(tag, mats, i, last)
    frames = len(data["samples"]) - 1
    for fc in _fcurves(act):
        for kp in fc.keyframe_points:
            kp.interpolation = 'LINEAR'
        if data["loop"]:
            try:
                fc.modifiers.new('CYCLES')
            except Exception:
                pass
    events = {"hit": data["hit"] * frames / FPS} if "hit" in data else {}
    arm_table[clip_name] = {"length": round(frames / FPS, 4), "loop": data["loop"], "events": events, "side": data["side"]}
# The body clips only key rotations (and the Root's position): key the arm bones' position and size at rest in them
# too, or the stretch of whichever arm clip the FBX baked last would carry into them.
for clip_name in list(table):
    act = bpy.data.actions.get("PlayerBody_" + clip_name)
    ad.action = act
    try:
        ad.action_slot = act.slots[0]
    except Exception:
        pass
    for pb in arm.pose.bones:
        pb.location = (0, 0, 0)
        pb.scale = (1, 1, 1)
        if pb.name == "Root":
            continue
        pb.keyframe_insert("location", frame=0, group=pb.name)
        pb.keyframe_insert("scale", frame=0, group=pb.name)
ad.action = None
for pb in arm.pose.bones:
    pb.rotation_euler = (0, 0, 0)
    pb.location = (0, 0, 0)
    pb.scale = (1, 1, 1)
table.update(arm_table)
ARM_CLIPS = list(arm_table)
