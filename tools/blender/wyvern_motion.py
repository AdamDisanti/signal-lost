# Briarwing's motion pass (12-06, the user: "the attack animations and wing animations look very stiff ... make it a full
# blown model and rig it so that it has smooth animations and locomotion").
#
# The clips in desert_wyvern.py are written as a few key poses. bosskit bakes each key on every bone at once, so the
# whole body started and stopped together on every key. finish(b) turns every clip into one key per frame before it is
# baked, and adds what a hand animator would:
#   - smooth in-betweens: a monotone cubic through the keys (no overshoot through a bite or a slam, no stops between
#     keys that keep going the same way);
#   - overlap down the neck and the tail: each joint follows the one before it on a damped spring, so the tail whips
#     after the hips turn and the head settles after a lunge;
#   - follow-through in the wings: the forearm, hand and fingers trail the arm by a frame or two, and the outer finger
#     joints (the new FingerNTip bones) flex against the air the wing is moving through, so the membrane billows;
#   - planted feet: gait() builds the walk, run and idle with the feet and wing-knuckles on the ground (a two-joint IK
#     solve per frame), instead of swinging the legs with sine waves.
# bosskit.py is shared with the other bosses and is not changed: this works on Boss.clips before bake_clips().
import math
from mathutils import Vector, Matrix, Euler

FPS = 30
_B = Matrix(((1, 0, 0), (0, 0, -1), (0, 1, 0)))   # bone axes -> world (bone X = world X, Y = up, Z = forward)
_BT = _B.transposed()


def _rot(e):
    return Euler([math.radians(a) for a in e], 'XYZ').to_matrix()


class Rig:
    """Forward kinematics of a bosskit skeleton (every bone's rest axes line up with the world's)."""

    def __init__(self, b):
        self.head = {n: Vector(h) for n, (h, p) in b.bones.items()}
        self.parent = {n: p for n, (h, p) in b.bones.items()}

    def matrix(self, pose, name, cache):
        """World deformation matrix of a bone: maps a rest-pose point attached to it to where the pose puts it."""
        m = cache.get(name)
        if m is not None:
            return m
        h = self.head[name]
        r = (_B @ _rot(pose.get(name, (0, 0, 0))) @ _BT).to_4x4()
        local = Matrix.Translation(h) @ r @ Matrix.Translation(-h)
        if name == "Root":
            local = Matrix.Translation(_B @ Vector(pose.get("Root@", (0, 0, 0)))) @ local
        p = self.parent[name]
        m = self.matrix(pose, p, cache) @ local if p else local
        cache[name] = m
        return m

    def point(self, pose, bone, p, cache=None):
        return self.matrix(pose, bone, {} if cache is None else cache) @ Vector(p)

    def pitch_above(self, pose, bone):
        """Sum of the pitches of a bone's ancestors (good enough where yaw and roll stay small)."""
        s, p = 0.0, self.parent[bone]
        while p:
            s += pose.get(p, (0, 0, 0))[0]
            p = self.parent[p]
        return s


# ------------------------------------------------------------------------------------------------ IK
def solve_pitch(rig, pose, joints, end_bone, target, iters=14):
    """Turns the pitch of two joints (e.g. thigh and shin) so the head of end_bone reaches target (only its height and
    fore-aft place: pitch never moves a point sideways). Damped least squares, starting from the pose's own angles."""
    a = [pose.get(j, (0, 0, 0))[0] for j in joints]
    end = rig.head[end_bone]

    def reach(angles):
        q = dict(pose)
        for j, v in zip(joints, angles):
            old = pose.get(j, (0, 0, 0))
            q[j] = (v, old[1], old[2])
        p = rig.point(q, end_bone, end)
        return Vector((p.y - target.y, p.z - target.z))

    for _ in range(iters):
        r = reach(a)
        if r.length < 1e-4:
            break
        cols = []
        for i in range(len(a)):
            da = list(a)
            da[i] += 0.5
            cols.append((reach(da) - r) / 0.5)
        # J is 2x2: columns are d(reach)/d(angle)
        j00, j10, j01, j11 = cols[0].x, cols[0].y, cols[1].x, cols[1].y
        lam = 2e-5
        a00, a01, a11 = j00 * j00 + j10 * j10 + lam, j00 * j01 + j10 * j11, j01 * j01 + j11 * j11 + lam
        g0, g1 = j00 * r.x + j10 * r.y, j01 * r.x + j11 * r.y
        det = a00 * a11 - a01 * a01
        if abs(det) < 1e-12:
            break
        s0 = (a11 * g0 - a01 * g1) / det
        s1 = (a00 * g1 - a01 * g0) / det
        n = math.hypot(s0, s1)
        if n > 12.0:
            s0, s1 = s0 * 12.0 / n, s1 * 12.0 / n
        a = [a[0] - s0, a[1] - s1]
    for j, v in zip(joints, a):
        old = pose.get(j, (0, 0, 0))
        pose[j] = (round(v, 3), old[1], old[2])
    return pose


def _minjerk(s):
    s = max(0.0, min(1.0, s))
    return s * s * s * (10 - 15 * s + 6 * s * s)


def _smooth(s):
    s = max(0.0, min(1.0, s))
    return s * s * (3 - 2 * s)


def gait(rig, frames, speed, duty, offsets, lift, body, fore_lift=None, push=38.0, settle=None, fore_duty=None,
         fore_shift=0.0, fore_ground=0.4):
    """A locomotion cycle of `frames` frames with every foot and wing-knuckle planted while it bears weight.
    speed: metres a second the boss moves (the planted feet slide back at it, so they stay put in the world).
    duty: share of the cycle each limb is on the ground (1: always, for the idle). offsets: limb -> phase it lands.
    lift: swing height of the feet (fore_lift: of the knuckles). body(t) -> the body's pose at phase t (0-1).
    Limbs: "FootL", "FootR" (hind) and "HandL", "HandR" (the wing-knuckles). The knuckles have their own duty
    (fore_duty), are planted fore_shift metres ahead of their rest place and at fore_ground height (the wrist joint;
    its pad is about 0.2 m under it): the long forearm cannot fold tight enough to reach the ground right under the
    shoulder."""
    period = frames / FPS
    fore_duty = duty if fore_duty is None else fore_duty
    fore_lift = lift if fore_lift is None else fore_lift
    keys = []
    prev = {}
    for f in range(frames + 1):
        t = (f % frames) / frames if f < frames else 0.0
        pose = dict(body(t))
        for j in prev:                       # start each solve from the last frame's angles
            if j not in pose:
                pose[j] = prev[j]
            else:
                pose[j] = (prev[j][0], pose[j][1], pose[j][2])
        for limb, phase in offsets.items():
            side = limb[-1]
            u = (t - phase) % 1.0
            hind = limb.startswith("Foot")
            dl = duty if hind else fore_duty
            stride = speed * period * dl if dl < 1 else 0.0
            if hind:
                toe0, ankle0 = rig.head["Toe" + side], rig.head["Foot" + side]
                ground = toe0
            else:
                k0 = rig.head["WingHand" + side]
                ground = Vector((k0.x, k0.y - fore_shift, fore_ground if dl < 1 else k0.z))
            if dl >= 1 or u < dl:
                s = u / dl if dl < 1 else 0.5
                y = ground.y + stride * (s - 0.5)
                z = ground.z
                roll_off = _smooth((s - 0.62) / 0.38) if dl < 1 else 0.0
                phi = push * roll_off                    # the heel (or the knuckle) lifts as the limb pushes off
                toe = 0.0
            else:
                s = (u - dl) / (1 - dl)
                e = _minjerk(s)
                y = ground.y + stride * (0.5 - e)
                h = lift if hind else fore_lift
                z = ground.z + h * math.sin(math.pi * s) ** 0.9
                phi = push * (1 - _smooth(s / 0.7)) + 16 * math.sin(math.pi * min(1, s / 0.6)) * (1 - _smooth(s / 0.8))
                toe = 28 * math.sin(math.pi * s)          # the toes curl while the foot is off the ground
            if hind:
                rel = ankle0 - toe0
                c, sn = math.cos(math.radians(phi)), math.sin(math.radians(phi))
                ankle = Vector((toe0.x, y + rel.y * c - rel.z * sn, z + rel.y * sn + rel.z * c))
                solve_pitch(rig, pose, ["Thigh" + side, "Shin" + side], "Foot" + side, ankle)
                above = rig.pitch_above(pose, "Foot" + side)
                old = pose.get("Foot" + side, (0, 0, 0))
                pose["Foot" + side] = (round(phi - above, 3), old[1], old[2])
                old = pose.get("Toe" + side, (0, 0, 0))
                pose["Toe" + side] = (round(toe - phi, 3), old[1], old[2])
            else:
                solve_pitch(rig, pose, ["WingArm" + side, "WingFore" + side], "WingHand" + side, Vector((0, y, z)))
                above = rig.pitch_above(pose, "WingHand" + side)
                old = pose.get("WingHand" + side, (0, 0, 0))
                pose["WingHand" + side] = (round(-phi * 0.6 - above, 3), old[1], old[2])
        prev = {k: v for k, v in pose.items() if k.startswith(("Thigh", "Shin", "WingArm", "WingFore"))}
        keys.append((f, pose))
    if settle:
        keys = settle(keys)
    return keys


# ------------------------------------------------------------------------------------------------ dense sampling
def _slope(h0, h1, d0, d1):
    if d0 * d1 <= 0:
        return 0.0
    return 3 * (h0 + h1) / ((2 * h1 + h0) / d0 + (h1 + 2 * h0) / d1)


def _dense_channel(ts, ps, loop):
    """Per-frame values of one channel through keys (ts, ps): a monotone cubic (C1, no overshoot)."""
    n = len(ts)
    N = ts[-1]
    if n == 1:
        return [ps[0]] * (N + 1)
    ms = [0.0] * n
    delta = ps[-1] - ps[0]
    for k in range(n):
        if loop and (k == 0 or k == n - 1):
            if n < 3:
                continue
            t0, p0 = ts[-2] - N, ps[-2] - delta
            t1, p1 = ts[1], ps[1]
            h0, h1 = 0 - t0, t1
            ms[k] = _slope(h0, h1, (ps[0] - p0) / h0, (p1 - ps[0]) / h1)
            continue
        if k == 0 or k == n - 1:
            continue
        h0, h1 = ts[k] - ts[k - 1], ts[k + 1] - ts[k]
        ms[k] = _slope(h0, h1, (ps[k] - ps[k - 1]) / h0, (ps[k + 1] - ps[k]) / h1)
    out = []
    k = 0
    for f in range(N + 1):
        while k < n - 2 and f > ts[k + 1]:
            k += 1
        t0, t1 = ts[k], ts[k + 1]
        h = t1 - t0
        s = (f - t0) / h
        s2, s3 = s * s, s * s * s
        out.append((2 * s3 - 3 * s2 + 1) * ps[k] + (s3 - 2 * s2 + s) * h * ms[k] + (-2 * s3 + 3 * s2) * ps[k + 1]
                   + (s3 - s2) * h * ms[k + 1])
    return out


def densify(base, keys, loop):
    """keys [(frame, overrides)] -> one full pose per frame (every bone in base, plus Root@)."""
    by_frame = {}
    for f, p in keys:
        by_frame[int(f)] = p                       # a later key on the same frame wins
    frames = sorted(by_frame)
    bones = set(base)
    for p in by_frame.values():
        bones |= set(p)
    full = []
    for f in frames:
        q = dict(base)
        q.update(by_frame[f])
        full.append(q)
    N = frames[-1]
    out = [dict() for _ in range(N + 1)]
    # Each key's angles as the set closest to the key before (the same turn can be written many ways: 340 degrees
    # apart, or the other Euler branch). Curved channel by channel, a mismatched pair spun the forearm a whole turn
    # in a few frames where the crouch met the first wingbeat (Takeoff, Hop, Plunge, Gust; 12-06).
    for b in bones:
        if b == "Root@":
            continue
        prev = None
        for q in full:
            v = q.get(b, (0, 0, 0))
            e = Euler([math.radians(x) for x in v], 'XYZ')
            if prev is not None:
                e = e.to_matrix().to_euler('XYZ', prev)
            q[b] = tuple(math.degrees(x) for x in e)
            prev = e
    for b in bones:
        chans = []
        for c in range(3):
            ps = [float(q.get(b, (0, 0, 0))[c]) for q in full]
            chans.append(_dense_channel(frames, ps, loop) if len(set(ps)) > 1 else [ps[0]] * (N + 1))
        for f in range(N + 1):
            out[f][b] = (chans[0][f], chans[1][f], chans[2][f])
    return out


# ------------------------------------------------------------------------------------------------ springs
def follow(target, freq, zeta, loop):
    """A damped spring chasing `target` (one value a frame). Loops run three cycles and keep the last, so the
    result joins up."""
    N = len(target) - 1
    if N < 1:
        return list(target)
    delta = target[-1] - target[0] if loop else 0.0
    if loop:
        series = []
        for c in range(3):
            series += [v + c * delta for v in target[:-1]]
        series.append(target[-1] + 2 * delta)
    else:
        series = list(target)
    w = 2 * math.pi * freq
    sub = 4
    dt = 1.0 / (FPS * sub)
    x, v = series[0], 0.0
    res = [x]
    for i in range(1, len(series)):
        a, b = series[i - 1], series[i]
        for s in range(sub):
            tgt = a + (b - a) * (s + 1) / sub
            v += (w * w * (tgt - x) - 2 * zeta * w * v) * dt
            x += v * dt
        res.append(x)
    if not loop:
        return res
    res = [r - 2 * delta for r in res[-(N + 1):]]
    err = res[-1] - (res[0] + delta)
    return [r - err * f / N for f, r in enumerate(res)]


def _fade_end(N, f, frames=10):
    return max(0.0, min(1.0, (N - f) / float(frames)))


NECK = (["Root", "Pivot", "Hips", "Spine", "Chest"],
        [("Neck1", 5.0, 0.75, 6), ("Neck2", 4.6, 0.7, 10), ("Neck3", 4.2, 0.66, 13), ("Head", 4.0, 0.7, 15)])
TAIL = (["Root", "Pivot", "Hips"],
        [("Tail1", 4.2, 0.62, 8), ("Tail2", 3.6, 0.56, 14), ("Tail3", 3.1, 0.5, 20), ("Tail4", 2.8, 0.46, 26),
         ("Tail5", 2.5, 0.42, 32), ("Tail6", 2.3, 0.4, 36)])


def overlap(frames, chain_spec, loop, scale=1.0):
    """Each joint of a chain lags the one before it: the chain's running (pitch, yaw) is followed on a spring, joint
    by joint, and the lag is held to max degrees (scaled) at each joint."""
    base, chain = chain_spec
    N = len(frames) - 1
    for c in (0, 1):
        world = [sum(fr.get(b, (0, 0, 0))[c] for b in base) for fr in frames]
        prev_raw, prev_lag = world, world
        for name, freq, zeta, most in chain:
            raw = [w + fr.get(name, (0, 0, 0))[c] for w, fr in zip(prev_raw, frames)]
            lag = follow(raw, freq, zeta, loop)
            m = most * scale
            lag = [r + max(-m, min(m, l - r)) for r, l in zip(raw, lag)]
            for f, fr in enumerate(frames):
                own = fr.get(name, (0, 0, 0))
                value = lag[f] - prev_lag[f]
                if not loop:
                    k = _fade_end(N, f)
                    value = own[c] + (value - own[c]) * k
                v = list(own)
                v[c] = value
                fr[name] = tuple(v)
            prev_raw, prev_lag = raw, lag
    return frames


def delay(frames, bones, d, loop):
    """Plays `bones` d frames late (wing joints trailing the arm). Non-looping clips catch up by the end."""
    N = len(frames) - 1
    src = {b: [fr.get(b, (0, 0, 0)) for fr in frames] for b in bones}
    for b in bones:
        vals = src[b]
        dl = [vals[-1][c] - vals[0][c] for c in range(3)] if loop else [0, 0, 0]
        for f in range(N + 1):
            dd = d if loop else d * min(1.0, f / 3.0) * _fade_end(N, f, 8)
            x = f - dd
            wraps = 0
            if loop:
                while x < 0:
                    x += N
                    wraps -= 1
            else:
                x = max(0.0, x)
            i = int(math.floor(x))
            t = x - i
            i = min(i, N)
            j = min(i + 1, N)
            v = tuple(vals[i][c] + (vals[j][c] - vals[i][c]) * t + dl[c] * wraps for c in range(3))
            frames[f][b] = v
    return frames


def membrane_flex(rig, frames, loop, gain=1.6, most=30.0, freq=4.5, zeta=0.45):
    """The outer finger joints bend against the air: each FingerNTip turns out of the membrane's plane, away from the
    way the middle of its finger is moving, through a spring (so it trails, then snaps over)."""
    N = len(frames) - 1
    for side in ("L", "R"):
        w0 = rig.head["WingHand" + side]
        mids = [rig.head["Finger%dTip%s" % (k, side)] for k in (1, 2, 3)]
        tips = [rig.head["Finger%dEnd%s" % (k, side)] for k in (1, 2, 3)]
        n0 = (tips[0] - w0).cross(tips[1] - w0).normalized()
        axes = []
        for k in range(3):
            d = (tips[k] - w0).normalized()
            axes.append((_BT @ d.cross(n0)).normalized())
        pos = []      # per frame: (normal, [mid points])
        for fr in frames:
            cache = {}
            w = rig.point(fr, "WingHand" + side, w0, cache)
            t1 = rig.point(fr, "Finger1" + side, tips[0], cache)
            t2 = rig.point(fr, "Finger2" + side, tips[1], cache)
            n = (t1 - w).cross(t2 - w)
            n = n.normalized() if n.length > 1e-6 else n0
            ms = [rig.point(fr, "Finger%d%s" % (k + 1, side), mids[k], cache) for k in range(3)]
            pos.append((n, ms))
        for k in range(3):
            raw = []
            for f in range(N + 1):
                if loop:
                    a, b = (f - 1) % N, (f + 1) % N
                else:
                    a, b = max(0, f - 1), min(N, f + 1)
                span = (b - a) if not loop else 2
                v = (pos[b][1][k] - pos[a][1][k]) * (FPS / max(1, span))
                raw.append(max(-most, min(most, -gain * v.dot(pos[f][0]))))
            bend = follow(raw, freq, zeta, loop)
            name = "Finger%dTip%s" % (k + 1, side)
            for f, fr in enumerate(frames):
                ang = max(-most, min(most, bend[f]))
                if not loop:
                    ang *= _fade_end(N, f, 8)
                e = Matrix.Rotation(math.radians(ang), 3, axes[k]).to_euler('XYZ')
                fr[name] = tuple(math.degrees(x) for x in e)
    return frames


WING = ["WingFore", "WingHand", "Finger1", "Finger2", "Finger3"]
GROUNDED = {"Walk", "Run", "Idle"}


def finish(b, rig=None):
    """Replaces every clip's keys with one smoothed, overlapped key per frame (see the top of this file)."""
    rig = rig or Rig(b)
    out = []
    for name, keys, loop, events in b.clips:
        frames = densify(b.base, keys, loop)
        overlap(frames, TAIL, loop)
        overlap(frames, NECK, loop, 0.6 if name in GROUNDED else 1.0)
        if name not in GROUNDED:
            for side in ("L", "R"):
                delay(frames, ["WingFore" + side], 1.0, loop)
                delay(frames, ["WingHand" + side], 1.5, loop)
                delay(frames, ["Finger%d%s" % (k, side) for k in (1, 2, 3)], 2.0, loop)
        membrane_flex(rig, frames, loop, gain=0.5 if name in GROUNDED else 1.6)
        rounded = []
        for f, fr in enumerate(frames):
            rounded.append((f, {k: tuple(round(x, 3) for x in v) for k, v in fr.items()}))
        out.append((name, rounded, loop, events))
    b.clips[:] = out
    return b
