# Blender-side copies of the shape maths behind Player/MechanicModel.cs (the pockets-menu mechanic), so a Blender-built
# body matches the menu figure surface for surface:
#   * SoftShape (Player/SoftShape.cs): ellipsoids, round cones and round boxes in groups, joined by a polynomial smooth
#     minimum (core pieces with CoreBlend, each group with JointBlend, groups to the core with AttachBlend), meshed by
#     surface nets and pulled onto the surface.
#   * MechanicModel.Shape: the superquadric "soft box" every other part uses (Ends along its main axis, Around across).
# Everything here works in Unity's figure space (x right, y up, z forward, left-handed) with Unity's Euler order, and
# to_blender() turns points into the bosskit frame (x left, -y forward, z up).
import math
import numpy as np

FAR = 1e6


# ---------------------------------------------------------------- Unity transforms (numpy 4x4, column vectors)
def rot_x(deg):
    c, s = math.cos(math.radians(deg)), math.sin(math.radians(deg))
    return np.array([[1, 0, 0], [0, c, -s], [0, s, c]], float)


def rot_y(deg):
    c, s = math.cos(math.radians(deg)), math.sin(math.radians(deg))
    return np.array([[c, 0, s], [0, 1, 0], [-s, 0, c]], float)


def rot_z(deg):
    c, s = math.cos(math.radians(deg)), math.sin(math.radians(deg))
    return np.array([[c, -s, 0], [s, c, 0], [0, 0, 1]], float)


def euler(e):
    """Unity's Quaternion.Euler(x, y, z): z first, then x, then y."""
    return rot_y(e[1]) @ rot_x(e[0]) @ rot_z(e[2])


def trs(pos=(0, 0, 0), eul=(0, 0, 0), scale=(1, 1, 1)):
    m = np.eye(4)
    m[:3, :3] = euler(eul) @ np.diag(np.broadcast_to(np.asarray(scale, float), 3))
    m[:3, 3] = pos
    return m


def apply(m, pts):
    pts = np.asarray(pts, float).reshape(-1, 3)
    return pts @ m[:3, :3].T + m[:3, 3]


def to_blender(pts):
    """Unity figure space -> bosskit (Blender) space: right +x -> -x, forward +z -> -y, up +y -> +z."""
    p = np.asarray(pts, float).reshape(-1, 3)
    return np.stack([-p[:, 0], -p[:, 2], p[:, 1]], axis=1)


# ---------------------------------------------------------------- MechanicModel.Shape
class Shape:
    def __init__(self, ends, around, along_z=False):
        self.ends = min(max(ends, 0.1), 1.5)
        self.around = min(max(around, 0.1), 1.5)
        self.along_z = along_z

    def front(self, across, up):
        rest = 1 - abs(up) ** (2 / self.ends)
        if rest <= 0:
            return 0.0
        left = rest ** (self.ends / self.around) - abs(across) ** (2 / self.around)
        return left ** (self.around * 0.5) if left > 0 else 0.0

    def girth(self, along):
        return self.front(0.0, along)

    def unit_mesh(self, around_n=32, up_n=16):
        """A closed superquadric of diameter 1 (half extents 0.5): verts (N,3) and quad/tri faces."""
        def spow(v, e):
            return math.copysign(abs(v) ** e, v)
        verts, faces = [], []
        verts.append((0, -0.5, 0))
        for i in range(1, up_n):
            eta = -math.pi / 2 + math.pi * i / up_n
            r, u = spow(math.cos(eta), self.ends), spow(math.sin(eta), self.ends)
            for j in range(around_n):
                w = 2 * math.pi * j / around_n
                verts.append((0.5 * r * spow(math.cos(w), self.around), 0.5 * u, 0.5 * r * spow(math.sin(w), self.around)))
        verts.append((0, 0.5, 0))
        top = len(verts) - 1
        ring = lambda i, j: 1 + (i - 1) * around_n + (j % around_n)
        for j in range(around_n):
            faces.append((0, ring(1, j + 1), ring(1, j)))
            faces.append((top, ring(up_n - 1, j), ring(up_n - 1, j + 1)))
        for i in range(1, up_n - 1):
            for j in range(around_n):
                faces.append((ring(i, j), ring(i, j + 1), ring(i + 1, j + 1), ring(i + 1, j)))
        v = np.array(verts, float)
        if self.along_z:                       # main axis along z instead of y
            v = v[:, [0, 2, 1]] * np.array([1, -1, 1])
        return v, faces


BALL = Shape(1, 1)
SOFT = Shape(0.45, 0.45)
BAND = Shape(0.2, 0.95)


# ---------------------------------------------------------------- SoftShape
class SoftShape:
    def __init__(self, core_blend=0.01, attach_blend=0.01, joint_blend=0.003):
        self.core_blend, self.attach_blend, self.joint_blend = core_blend, attach_blend, joint_blend
        self.pieces = []           # (group, kind, params) with params already in figure space
        self.groups = 1

    def new_group(self):
        self.groups += 1
        return self.groups - 1

    # Every piece takes m, the 4x4 from its bone's space to figure space (rotation and uniform scale only).
    @staticmethod
    def _scale(m):
        return float(np.linalg.norm(m[:3, 0]))

    def cone(self, group, a, ra, b, rb, m=np.eye(4)):
        s = self._scale(m)
        self.pieces.append((group, "cone", (apply(m, a)[0], ra * s, apply(m, b)[0], rb * s)))

    def ellipsoid(self, group, centre, radii, m=np.eye(4)):
        s = self._scale(m)
        self.pieces.append((group, "ellipsoid", (apply(m, centre)[0], m[:3, :3] / s, np.asarray(radii, float) * s)))

    def round_box(self, group, centre, half, rounding, m=np.eye(4)):
        s = self._scale(m)
        self.pieces.append((group, "box", (apply(m, centre)[0], m[:3, :3] / s, np.asarray(half, float) * s, rounding * s)))

    def scale_blends(self, s):
        self.core_blend *= s
        self.attach_blend *= s
        self.joint_blend *= s

    # ---- distances (vectorised over points p, shape (N,3))
    @staticmethod
    def _cone(p, a, ra, b, rb):
        ba = b - a
        l2 = ba.dot(ba)
        o = p - a
        if l2 < 1e-10:
            return np.linalg.norm(o, axis=1) - max(ra, rb)
        rr = ra - rb
        a2 = l2 - rr * rr
        il2 = 1.0 / l2
        y = o @ ba
        z = y - l2
        x2 = np.sum((o * l2 - np.outer(y, ba)) ** 2, axis=1)
        y2 = y * y * l2
        z2 = z * z * l2
        k = np.sign(rr) * rr * rr * x2
        d = (np.sqrt(np.maximum(x2 * a2 * il2, 0)) + y * rr) * il2 - ra
        end_b = np.sign(z) * a2 * z2 > k
        end_a = (np.sign(y) * a2 * y2 < k) & ~end_b
        d = np.where(end_b, np.sqrt(x2 + z2) * il2 - rb, d)
        d = np.where(end_a, np.sqrt(x2 + y2) * il2 - ra, d)
        return d

    @staticmethod
    def _ellipsoid(p, c, rot, r):
        q = (p - c) @ rot                       # into the piece's axes
        k0 = np.linalg.norm(q / r, axis=1)
        k1 = np.linalg.norm(q / (r * r), axis=1)
        with np.errstate(divide="ignore", invalid="ignore"):
            d = k0 * (k0 - 1) / k1
        return np.where(k1 < 1e-8, -r.min(), d)

    @staticmethod
    def _box(p, c, rot, half, rounding):
        q = np.abs((p - c) @ rot) - half
        outside = np.linalg.norm(np.maximum(q, 0), axis=1)
        return outside + np.minimum(q.max(axis=1), 0) - rounding

    @staticmethod
    def smooth_min(a, b, k):
        if k <= 0:
            return np.minimum(a, b)
        h = np.maximum(k - np.abs(a - b), 0) / k
        return np.minimum(a, b) - h * h * k * 0.25

    def piece_distance(self, p, piece):
        group, kind, prm = piece
        if kind == "cone":
            return self._cone(p, *prm)
        if kind == "ellipsoid":
            return self._ellipsoid(p, *prm)
        return self._box(p, *prm)

    def distance(self, p, each=None):
        core = np.full(len(p), FAR)
        groups = {}
        for piece in self.pieces:
            d = self.piece_distance(p, piece)
            if each is not None:
                each.append(d)
            g = piece[0]
            if g == 0:
                core = self.smooth_min(core, d, self.core_blend)
            else:
                groups[g] = self.smooth_min(groups.get(g, np.full(len(p), FAR)), d, self.joint_blend)
        best = core
        for g, d in groups.items():
            best = np.minimum(best, self.smooth_min(core, d, self.attach_blend))
        return best

    def bounds(self):
        lo, hi = np.full(3, FAR), np.full(3, -FAR)
        for _, kind, prm in self.pieces:
            if kind == "cone":
                a, ra, b, rb = prm
                lo = np.minimum(lo, np.minimum(a - ra, b - rb))
                hi = np.maximum(hi, np.maximum(a + ra, b + rb))
            elif kind == "ellipsoid":
                c, _, r = prm
                lo, hi = np.minimum(lo, c - r.max()), np.maximum(hi, c + r.max())
            else:
                c, _, half, rounding = prm
                e = np.linalg.norm(half) + rounding
                lo, hi = np.minimum(lo, c - e), np.maximum(hi, c + e)
        return lo, hi

    def build(self, cell):
        """Surface nets over a grid of cell metres; returns verts (N,3) and quads, in figure space."""
        lo, hi = self.bounds()
        lo, hi = lo - cell * 2 - self.core_blend, hi + cell * 2 + self.core_blend
        n = np.ceil((hi - lo) / cell).astype(int) + 1
        axes = [lo[i] + np.arange(n[i]) * cell for i in range(3)]
        gx, gy, gz = np.meshgrid(*axes, indexing="ij")
        pts = np.stack([gx.ravel(), gy.ravel(), gz.ravel()], axis=1)
        f = self.distance(pts).reshape(n)
        inside = f < 0

        # One vertex per straddling cell: the mean of its edge crossings.
        c = n - 1
        total = np.zeros((*c, 3))
        count = np.zeros(c)
        corners = [(i, j, k) for i in (0, 1) for j in (0, 1) for k in (0, 1)]
        for (i0, j0, k0) in corners:
            for axis in range(3):
                d = [0, 0, 0]
                d[axis] = 1
                i1, j1, k1 = i0 + d[0], j0 + d[1], k0 + d[2]
                if i1 > 1 or j1 > 1 or k1 > 1:
                    continue
                fa = f[i0:i0 + c[0], j0:j0 + c[1], k0:k0 + c[2]]
                fb = f[i1:i1 + c[0], j1:j1 + c[1], k1:k1 + c[2]]
                cross = (fa < 0) != (fb < 0)
                with np.errstate(divide="ignore", invalid="ignore"):
                    t = np.where(cross, fa / (fa - fb), 0)
                pos = np.zeros((*c, 3))
                pos[..., 0] = i0 + t * d[0]
                pos[..., 1] = j0 + t * d[1]
                pos[..., 2] = k0 + t * d[2]
                total += np.where(cross[..., None], pos, 0)
                count += cross
        has = count > 0
        index = -np.ones(c, int)
        index[has] = np.arange(has.sum())
        ci = np.argwhere(has)
        verts = lo + (ci + total[has] / count[has][:, None]) * cell

        # One quad per straddling grid edge, joining the four cells around it.
        quads = []
        for axis in range(3):
            a1, a2 = [x for x in range(3) if x != axis]
            sl_a = [slice(None)] * 3
            sl_b = [slice(None)] * 3
            sl_a[axis] = slice(0, n[axis] - 1)
            sl_b[axis] = slice(1, n[axis])
            fa, fb = inside[tuple(sl_a)], inside[tuple(sl_b)]
            edges = np.argwhere(fa != fb)
            flip = fa[tuple(edges.T)]
            for e, fl in zip(edges, flip):
                if e[a1] < 1 or e[a2] < 1 or e[a1] >= c[a1] or e[a2] >= c[a2]:
                    continue
                cells = []
                for (u, v) in ((0, 0), (1, 0), (1, 1), (0, 1)):
                    q = list(e)
                    q[a1] -= u
                    q[a2] -= v
                    cells.append(index[tuple(q)])
                if min(cells) < 0:
                    continue
                quads.append(cells[::-1] if fl else cells)

        # Pull every vertex onto the surface (two Newton steps along the field's slope).
        for _ in range(2):
            e = cell * 0.25
            g = np.zeros_like(verts)
            for axis in range(3):
                d = np.zeros(3)
                d[axis] = e
                g[:, axis] = (self.distance(verts + d) - self.distance(verts - d)) / (2 * e)
            dist = self.distance(verts)
            g2 = np.maximum((g * g).sum(axis=1), 1e-12)
            step = (dist / g2)[:, None] * g
            step_len = np.linalg.norm(step, axis=1, keepdims=True)
            verts = verts - np.where(step_len > cell, step / step_len * cell, step)
        return verts, quads
