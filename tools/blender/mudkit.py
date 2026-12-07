# Mudlands characters in Blender (docs/mudlands.md, "Characters rebuilt in Blender"), on top of the team's kits:
# lowkit's flat-shaded, closed low-poly pieces and bosskit's material, preview and contact-sheet conventions.
#
# The Mudlands bosses and critters keep their code animation (MudbenderOtter.cs, KartKong.cs, ...): every frame the
# code turns, moves and scales named pivots that BuildModel made. So these models are not rigged. Each model is a set
# of meshes, one per MudArt mesh key ("otter_body", "otter_arm", ...), built in the frame of the part that shows it
# (Unity axes: x right, y up, z forward), and exported as one FBX per character to
# Assets/Resources/SignalLost/MudCharacters/<Name>.fbx with <Name>Palette.json. In Unity, MudArt.Cached uses the
# Blender mesh for a key when there is one and builds the old code mesh otherwise (MudLibrary.cs).
#
# To check the models against the animation, each character script also copies its code's pivot tree (Rig) and the
# poses its code reaches (the extremes of every state, the intro, the death, the face moods), then
#   - renders them (previews + contact sheet, like the desert and cave bosses),
#   - tests every pose for clipping: a vertex of one part inside a solid shape of another part that moves on its own
#     pivot, deeper than a tolerance and outside the joint zone where the two are meant to overlap (a shoulder ball in
#     the body). Parts on the same pivot never move apart, so they are designed, not checked.
#
# Geometry is written in Unity's axes and turned into Blender's (Z up, front facing -Y) only for the Blender objects:
# (x, y, z) -> (-x, -z, y), the same as mudlands_buildings.py, so the numbers match the C#.
import bpy, bmesh, math, os, json
from mathutils import Vector, Matrix
from mathutils.bvhtree import BVHTree
import lowkit, bosskit

FPS = 30


def srgb_to_linear(c):
    return tuple(x / 12.92 if x <= 0.04045 else ((x + 0.055) / 1.055) ** 2.4 for x in c)


def V(*a):
    if len(a) == 1:
        a = a[0]
    return Vector((float(a[0]), float(a[1]), float(a[2])))


def euler(e):
    """Unity's Quaternion.Euler(x, y, z) as a 3x3 matrix (Z first, then X, then Y), in Unity axes. A 3x3 Matrix passes
    through (rotations the code builds with LookRotation / IK)."""
    if isinstance(e, Matrix):
        return e.to_3x3()
    x, y, z = (math.radians(a) for a in e)
    return Matrix.Rotation(y, 3, 'Y') @ Matrix.Rotation(x, 3, 'X') @ Matrix.Rotation(z, 3, 'Z')


def trs(pos=(0, 0, 0), rot=(0, 0, 0), scale=(1, 1, 1)):
    m = euler(rot).to_4x4() if not isinstance(rot, Matrix) else rot.to_4x4()
    m = Matrix.Translation(V(pos)) @ m @ Matrix.Diagonal((*scale, 1.0))
    return m


_RAY = Vector((0.5774, 0.5773, 0.5775))


def inside(tree, v, d=_RAY):
    """Ray parity: a point is inside a closed shape if a ray from it crosses the surface an odd number of times."""
    n, o = 0, v
    for _ in range(32):
        hit = tree.ray_cast(o, d)
        if hit[0] is None:
            break
        n += 1
        o = hit[0] + d * 1e-5
    return n % 2 == 1


def to_blender(p):
    return Vector((-p[0], -p[2], p[1]))


# ---------------------------------------------------------------------------------------------------- shapes
class Shape:
    """One closed solid (verts in its part's frame, faces as vertex index tuples, a material key per face)."""

    def __init__(self, verts, faces, keys, label=""):
        self.verts = [V(v) for v in verts]
        self.faces = faces
        self.keys = keys if isinstance(keys, list) else [keys] * len(faces)
        self.label = label


def _ring(c, u, v, w, h, n, power, phase=0.5):
    out = []
    for i in range(n):
        t = 2 * math.pi * (i + phase) / n
        co, si = math.cos(t), math.sin(t)
        x = math.copysign(abs(co) ** (2 / power), co) * w / 2
        y = math.copysign(abs(si) ** (2 / power), si) * h / 2
        out.append(c + u * x + v * y)
    return out


class Part:
    """The mesh for one MudArt key: closed low-poly shapes, flat shaded, one material key per face."""

    def __init__(self, key):
        self.key = key
        self.shapes = []

    def add(self, verts, faces, keys, label=""):
        # Outward winding (right-hand rule in the numbers as given): a closed solid's signed volume is positive.
        vs = [V(v) for v in verts]
        vol = 0.0
        for f in faces:
            for t in range(1, len(f) - 1):
                vol += vs[f[0]].dot(vs[f[t]].cross(vs[f[t + 1]]))
        if vol < 0:
            faces = [tuple(reversed(f)) for f in faces]
        s = Shape(vs, faces, keys, label)
        self.shapes.append(s)
        return s

    # -- primitives (all closed) --
    def ball(self, centre, radii, key, rot=(0, 0, 0), subdiv=1, label="ball"):
        """A faceted ellipsoid (an icosphere: subdiv 1 = 80 faces, 0 = 20)."""
        if isinstance(radii, (int, float)):
            radii = (radii, radii, radii)
        bm = bmesh.new()
        bmesh.ops.create_icosphere(bm, subdivisions=subdiv, radius=1.0)
        m = trs(centre, rot) @ Matrix.Diagonal((*radii, 1.0))
        verts = [m @ v.co for v in bm.verts]
        bm.verts.index_update()
        faces = [tuple(v.index for v in f.verts) for f in bm.faces]
        bm.free()
        return self.add(verts, faces, key, label)

    def box(self, centre, size, key, rot=(0, 0, 0), taper=1.0, label="box"):
        hx, hy, hz = size[0] / 2, size[1] / 2, size[2] / 2
        corners = []
        for z in (-hz, hz):
            for y in (-hy, hy):
                for x in (-hx, hx):
                    t = taper if y > 0 else 1.0
                    corners.append((x * t, y, z * t))
        m = trs(centre, rot)
        verts = [m @ V(c) for c in corners]
        faces = [(0, 2, 3, 1), (4, 5, 7, 6), (0, 1, 5, 4), (2, 6, 7, 3), (0, 4, 6, 2), (1, 3, 7, 5)]
        return self.add(verts, faces, key, label)

    def prism(self, base, rot, r_bottom, r_top, height, sides, key, twist=0.0, label="prism"):
        """MeshKit.Prism: a ring of `sides` at base, another `height` up the rotation's +Y; r_top 0 = cone."""
        m = trs(base, rot)
        verts, faces = [], []
        for ring, (r, h) in enumerate(((r_bottom, 0.0), (r_top, height))):
            if r <= 1e-5:
                verts.append(m @ V(0, h, 0))
                continue
            for i in range(sides):
                a = (i + 0.5) * 2 * math.pi / sides + twist
                verts.append(m @ V(math.cos(a) * r, h, math.sin(a) * r))
        if r_top <= 1e-5:
            tip = sides
            for i in range(sides):
                faces.append((i, tip, (i + 1) % sides))
            faces.append(tuple(range(sides)))
        else:
            for i in range(sides):
                j = (i + 1) % sides
                faces.append((i, sides + i, sides + j, j))
            faces.append(tuple(range(sides)))
            faces.append(tuple(sides + i for i in reversed(range(sides))))
        return self.add(verts, faces, key, label)

    def rod(self, a, b, r, sides, key, r_end=None, label="rod"):
        a, b = V(a), V(b)
        d = b - a
        rot = d.normalized().to_track_quat('Y', 'Z').to_matrix()
        return self.prism(a, rot, r, r if r_end is None else r_end, d.length, sides, key, label=label)

    def loft(self, sections, n, key, power=2.0, phase=0.5, cap_start=True, cap_end=True, label="loft"):
        """sections: (centre, width, height, u, v) rings (u across, v up the ring); key: a key, or
        f(band, i, ring position (x, y in -1..1)) -> key for the side faces (band = section index below the face)."""
        rings = []
        for c, w, h, u, v in sections:
            rings.append(_ring(V(c), V(u).normalized(), V(v).normalized(), w, h, n, power, phase))
        verts = [p for r in rings for p in r]
        faces, keys = [], []
        for k in range(len(rings) - 1):
            for i in range(n):
                j = (i + 1) % n
                faces.append((k * n + i, k * n + j, (k + 1) * n + j, (k + 1) * n + i))
                t = 2 * math.pi * (i + 1 + phase - 0.5) / n
                keys.append(key if isinstance(key, str) else key(k, i, (math.cos(t), math.sin(t))))
        if cap_start:
            faces.append(tuple(reversed(range(n))))
            keys.append(key if isinstance(key, str) else key(-1, -1, (0, -1)))
        if cap_end:
            last = (len(rings) - 1) * n
            faces.append(tuple(last + i for i in range(n)))
            keys.append(key if isinstance(key, str) else key(len(rings) - 1, -1, (0, 1)))
        return self.add(verts, faces, keys, label)

    def vloft(self, rings, n, key, centre=(0, 0, 0), power=2.4, phase=0.5, **kw):
        """A vertical loft (bodies, robes): rings [(y, half width x, half depth z, (dx, dz) offset)] round +Y.
        Ring position y+ = front (+z)."""
        secs = []
        for r in rings:
            y, hw, hd = r[0], r[1], r[2]
            off = r[3] if len(r) > 3 else (0, 0)
            secs.append((V(centre) + V(off[0], y, off[1]), hw * 2, hd * 2, (1, 0, 0), (0, 0, 1)))
        return self.loft(secs, n, key, power, phase, **kw)

    def path(self, points, radii, n, key, power=2.0, up=(0, 1, 0), label="path", phase=0.5):
        """A tube through points; radii per point, a number or (across, up) half sizes."""
        pts = [V(p) for p in points]
        secs = []
        for i, p in enumerate(pts):
            d = (pts[min(i + 1, len(pts) - 1)] - pts[max(i - 1, 0)]).normalized()
            ref = V(up)
            if abs(d.dot(ref)) > 0.95:
                ref = V(0, 0, 1)
            u = d.cross(ref).normalized()
            v = u.cross(d).normalized()
            r = radii[i]
            rw, rh = (r, r) if isinstance(r, (int, float)) else r
            secs.append((p, rw * 2, rh * 2, u, v))
        return self.loft(secs, n, key, power, phase, label=label)

    def blade(self, points, widths, thick, key, normal=(0, 0, 1), label="blade"):
        """A thin flat strip along a path (ties, whiskers, cloth tails), closed."""
        pts = [V(p) for p in points]
        nh = V(normal).normalized()
        top, bot = [], []
        for i, p in enumerate(pts):
            d = (pts[min(i + 1, len(pts) - 1)] - pts[max(i - 1, 0)]).normalized()
            side = d.cross(nh).normalized()
            nn = side.cross(d).normalized()
            w = widths[i]
            top += [p + side * w + nn * thick, p - side * w + nn * thick]
            bot += [p + side * w - nn * thick, p - side * w - nn * thick]
        verts = top + bot
        n = len(pts)
        B = 2 * n
        faces = []
        for i in range(n - 1):
            a, b, c, d = 2 * i, 2 * i + 1, 2 * i + 2, 2 * i + 3
            faces.append((a, c, d, b))
            faces.append((B + a, B + b, B + d, B + c))
            faces.append((a, B + a, B + c, c))
            faces.append((b, d, B + d, B + b))
        faces.append((0, 1, B + 1, B + 0))
        faces.append((2 * n - 2, B + 2 * n - 2, B + 2 * n - 1, 2 * n - 1))
        return self.add(verts, faces, key, label)

    def triangles(self):
        return sum(len(f) - 2 for s in self.shapes for f in s.faces)


# ---------------------------------------------------------------------------------------------------- the rig
class Rig:
    """A copy of a character's pivot tree, as its BuildModel makes it (positions and rest turns in the parent's frame,
    Unity axes), and where each mesh key is shown."""

    def __init__(self, name, palette):
        self.name = name
        self.palette = palette            # material key -> (sRGB colour, glow)
        self.pivots = {"Root": (None, V(0, 0, 0), (0, 0, 0), (1, 1, 1))}
        self.order = ["Root"]
        self.parts = {}                   # mesh key -> Part
        self.shows = []                   # (instance name, mesh key, pivot, local position, local rotation, scale)
        self.joint = {}                   # pivot -> radius of the zone where its parts and its parent's may overlap
        self.props = set()                # instances that are props (rocks, cups) rather than the body
        self.joint_level = {}
        self.ghosts = set()               # mesh keys that stand in for code meshes (eyes, the kart): checked, not exported

    def pivot(self, name, parent, pos, rot=(0, 0, 0), joint=0.0, scale=(1, 1, 1), level=None):
        """level: the code keeps this pivot's world turn equal to that pivot's (feet kept flat)."""
        if level is not None:
            self.joint_level[name] = {"level": level}
        self.pivots[name] = (parent, V(pos), rot if isinstance(rot, Matrix) else tuple(rot), tuple(scale))
        self.order.append(name)
        self.joint[name] = joint
        return name

    def part(self, key, ghost=False):
        """ghost: a stand-in for a mesh the code still builds (eyes, brows, a vehicle), so the check sees it; it isn't
        exported, so Unity keeps the code mesh for that key."""
        p = Part(key)
        self.parts[key] = p
        if ghost:
            self.ghosts.add(key)
        return p

    def show(self, key, pivot, pos=(0, 0, 0), rot=(0, 0, 0), name=None, scale=(1, 1, 1), prop=False):
        name = name or key
        self.shows.append((name, key, pivot, V(pos), tuple(rot), tuple(scale)))
        if prop:
            self.props.add(name)
        return name

    def chain(self, pivot):
        out = []
        while pivot is not None:
            out.append(pivot)
            pivot = self.pivots[pivot][0]
        return out

    def world(self, pose):
        """pose: {pivot: {"rot": euler (replaces the rest turn, like the code's absolute localRotation), "turn": euler
        (applied after the rest turn, like BossFace), "pos": local position, "move": added to the rest position,
        "scale": local scale}}. Returns pivot -> 4x4 matrix (Unity axes)."""
        mats = {}
        for name in self.order:
            parent, pos, rot, scale = self.pivots[name]
            p = pose.get(name, {})
            if "level" in self.joint_level.get(name, {}) and "rot" not in p:
                p = dict(p, level=self.joint_level[name]["level"])
            r = euler(p["rot"]) if "rot" in p else euler(rot)
            if "turn" in p:
                r = r @ euler(p["turn"])
            ps = V(p["pos"]) if "pos" in p else pos.copy()
            if "move" in p:
                ps += V(p["move"])
            sc = p.get("scale", scale)
            m = Matrix.Translation(ps) @ r.to_4x4() @ Matrix.Diagonal((*sc, 1.0))
            mats[name] = (mats[parent] @ m) if parent is not None else m
            if "level" in p:
                # kept level with another pivot (feet with the body): world turn = that pivot's
                w = mats[name]
                lv = mats[p["level"]].to_3x3().normalized()
                mats[name] = Matrix.Translation(w.to_translation()) @ lv.to_4x4()
        return mats

    def floor_chain(self, pose, names, tip, floor=0.05):
        """A sprung chain (a tail, hanging fur) whose Jiggle keeps its tip above the ground (12-05 b3): each joint turns
        about its X as little as it takes to lift its tip (local `tip`) to `floor`."""
        for name in names:
            best = None
            for a in range(0, 181, 5):
                for sgn in (1, -1):
                    pose[name] = {"turn": (a * sgn, 0, 0)}
                    if (self.world(pose)[name] @ V(tip)).y >= floor:
                        best = a * sgn
                        break
                if best is not None:
                    break
            pose[name] = {"turn": (best or 0, 0, 0)}

    def instances(self, pose, hide=()):
        """(instance name, pivot, world matrix of the shown mesh, Part) for a pose."""
        mats = self.world(pose)
        out = []
        for name, key, pivot, pos, rot, scale in self.shows:
            if name in hide or pose.get("_hide") and name in pose["_hide"]:
                continue
            if pose.get("_only") is not None and name in self.props and name not in pose["_only"]:
                continue
            extra = pose.get("_show", {}).get(name, {})
            m = mats[pivot] @ trs(extra.get("pos", pos), extra.get("rot", rot), extra.get("scale", scale))
            out.append((name, pivot, m, self.parts[key]))
        return out

    def triangles(self, keys=None):
        return {k: p.triangles() for k, p in self.parts.items() if (keys is None or k in keys) and k not in self.ghosts}

    # ------------------------------------------------------------------------------------------------ clip check
    def embed_check(self, poses, pairs):
        """Face parts meant to sit half in the head (brows, mouth): for each pair (part, host) and pose, the share of
        the part's vertices outside the host (0 = buried, 1 = floating) and the gap from its nearest vertex to the
        host's surface (> 0 = floating off it). Returns {pair: (min share, max share, max gap in cm)}."""
        out = {}
        for a, b in pairs:
            shares, gaps = [], []
            for pname, pose in poses.items():
                inst = {n: (m, part) for n, pv, m, part in self.instances(pose)}
                if a not in inst or b not in inst:
                    continue
                ma, pa = inst[a]
                mb, pb = inst[b]
                trees = []
                for sh in pb.shapes:
                    vs = [mb @ v for v in sh.verts]
                    tris = [(f[0], f[t], f[t + 1]) for f in sh.faces for t in range(1, len(f) - 1)]
                    trees.append(BVHTree.FromPolygons(vs, tris, all_triangles=True))
                outside, nearest = 0, 1e9
                verts = [ma @ v for sh in pa.shapes for v in sh.verts]
                for v in verts:
                    best = 1e9
                    hidden = False
                    for t in trees:
                        loc, nrm, idx, dist = t.find_nearest(v)
                        if loc is None:
                            continue
                        if inside(t, v):
                            hidden = True
                        best = min(best, dist)
                    if not hidden:
                        outside += 1
                        nearest = min(nearest, best)
                    else:
                        nearest = min(nearest, 0.0)
                shares.append(outside / max(1, len(verts)))
                gaps.append(nearest)
            if shares:
                out[f"{a} on {b}"] = (round(min(shares), 2), round(max(shares), 2), round(max(gaps) * 100, 1))
        return out

    def clip_check(self, poses, tolerance=0.012, ignore=(), report_limit=6):
        """For each pose: every vertex of every shown part tested against every solid shape of the parts on other
        pivots. A hit deeper than `tolerance`, outside the joint zones on the pivot chain between the two, is a clip.
        ignore: pairs of instance names (either order) that are meant to touch (a paw holding a cup).
        Returns {pose name: [(a, b, depth in cm, where)]}."""
        out = {}
        ign = {frozenset(p) for p in ignore}
        for pname, pose in poses.items():
            mats = self.world(pose)
            inst = self.instances(pose)
            worldshapes = []
            for name, pivot, m, part in inst:
                shapes = []
                for s in part.shapes:
                    vs = [m @ v for v in s.verts]
                    shapes.append((s, vs))
                worldshapes.append((name, pivot, shapes))
            trees = {}
            boxes = {}
            for name, pivot, shapes in worldshapes:
                tl = []
                for s, vs in shapes:
                    tris = []
                    for f in s.faces:
                        for t in range(1, len(f) - 1):
                            tris.append((f[0], f[t], f[t + 1]))
                    lo = Vector((min(v.x for v in vs), min(v.y for v in vs), min(v.z for v in vs)))
                    hi = Vector((max(v.x for v in vs), max(v.y for v in vs), max(v.z for v in vs)))
                    tl.append((BVHTree.FromPolygons(vs, tris, all_triangles=True), lo, hi))
                trees[name] = tl
                allv = [v for _, vs in shapes for v in vs]
                boxes[name] = (Vector((min(v.x for v in allv), min(v.y for v in allv), min(v.z for v in allv))),
                               Vector((max(v.x for v in allv), max(v.y for v in allv), max(v.z for v in allv))))
            clips = []
            for ai, (an, ap, ash) in enumerate(worldshapes):
                for bi, (bn, bp, bsh) in enumerate(worldshapes):
                    if ai == bi or ap == bp or frozenset((an, bn)) in ign:
                        continue
                    la, ha = boxes[an]
                    lb, hb = boxes[bn]
                    if any(ha[k] < lb[k] or hb[k] < la[k] for k in range(3)):
                        continue
                    if pose.get("_ignore") and (frozenset((an, bn)) in {frozenset(p) for p in pose["_ignore"]}):
                        continue
                    ca, cb = self.chain(ap), self.chain(bp)
                    common = next(p for p in ca if p in cb)
                    path = [p for p in ca if p != common and p not in cb] + [p for p in cb if p != common and p not in ca]
                    zones = []
                    for p in path:
                        j = self.joint.get(p, 0.0)
                        r, off = (j, (0, 0, 0)) if isinstance(j, (int, float)) else j
                        if r > 0:
                            zones.append((mats[p] @ V(off), r))
                    worst = (0.0, None)
                    for s, vs in ash:
                        for v in vs:
                            if any((v - c).length < r for c, r in zones):
                                continue
                            for tree, lo, hi in trees[bn]:
                                if v.x < lo.x or v.y < lo.y or v.z < lo.z or v.x > hi.x or v.y > hi.y or v.z > hi.z:
                                    continue
                                loc, nrm, idx, dist = tree.find_nearest(v)
                                if loc is None or dist <= worst[0]:
                                    continue
                                if inside(tree, v):
                                    worst = (dist, v.copy())
                    if worst[0] > tolerance:
                        clips.append((an, bn, round(worst[0] * 100, 1), tuple(round(c, 2) for c in worst[1])))
            # the ground (y = 0 in the Root frame): nothing but props may go under it (feet may press in 3 cm)
            if not pose.get("_air"):
                for name, pivot, shapes in worldshapes:
                    if name in self.props:
                        continue
                    low = min(v.y for _, vs in shapes for v in vs)
                    if low < -0.03:
                        clips.append((name, "Ground", round(-low * 100, 1), ()))
            clips.sort(key=lambda c: -c[2])
            out[pname] = clips[:report_limit] if report_limit else clips
        return out

    def gap_check(self, poses, gaps, step=0.01, tolerance=0.015):
        """Daylight at the joints (12-05, Christian: "no gaps near the shoulders"). gaps: [(instance, [cover instances],
        frame pivot, [targets in that pivot's frame])]: from the instance's pivot to each target (a point deep in the body)
        the straight line must stay inside the instance or a cover the whole way. Returns {pose: [(instance, longest
        uncovered stretch in cm, target index)]} for stretches over `tolerance`."""
        out = {}
        for pname, pose in poses.items():
            mats = self.world(pose)
            inst = {n: (pv, m, part) for n, pv, m, part in self.instances(pose)}
            cache = {}

            def trees(name):
                if name not in cache:
                    pv, m, part = inst[name]
                    tl = []
                    for s in part.shapes:
                        vs = [m @ v for v in s.verts]
                        tris = [(f[0], f[t], f[t + 1]) for f in s.faces for t in range(1, len(f) - 1)]
                        lo = Vector((min(v.x for v in vs), min(v.y for v in vs), min(v.z for v in vs)))
                        hi = Vector((max(v.x for v in vs), max(v.y for v in vs), max(v.z for v in vs)))
                        tl.append((BVHTree.FromPolygons(vs, tris, all_triangles=True), lo, hi))
                    cache[name] = tl
                return cache[name]

            found = []
            for name, covers, frame, targets in gaps:
                if name not in inst:
                    continue
                tl = [t for n in [name] + [c for c in covers if c in inst] for t in trees(n)]
                a = mats[inst[name][0]].to_translation()
                worst = (0.0, -1)
                for ti, tgt in enumerate(targets):
                    b = mats[frame] @ V(tgt)
                    n = max(2, int((b - a).length / step))
                    run = best = 0
                    for k in range(n + 1):
                        p = a.lerp(b, k / n)
                        hit = any(lo.x <= p.x <= hi.x and lo.y <= p.y <= hi.y and lo.z <= p.z <= hi.z and inside(t, p)
                                  for t, lo, hi in tl)
                        run = 0 if hit else run + 1
                        best = max(best, run)
                    gap = best * (b - a).length / n
                    if gap > worst[0]:
                        worst = (gap, ti)
                if worst[0] > tolerance:
                    found.append((name, round(worst[0] * 100, 1), worst[1]))
            out[pname] = found
        return out

    # ------------------------------------------------------------------------------------------------ Blender objects
    def materials(self):
        mats = {}
        for key, (rgb, glow) in self.palette.items():
            # lowkit's material (Unity rebuilds its own by name from the palette json; this is for previews)
            lin = srgb_to_linear(rgb)
            m = lowkit.material(f"{self.name}_{key}", lin, rough=0.85, emit=lin if glow > 0 else None)
            if glow <= 0:
                p = next(n for n in m.node_tree.nodes if n.type == "BSDF_PRINCIPLED")
                p.inputs["Emission Strength"].default_value = 0.0
            mats[key] = m
        return mats

    def _mesh(self, name, shapes_world, mats, scene):
        """One Blender mesh object from [(Shape, verts in Unity axes)]."""
        bm = bmesh.new()
        keys = []
        for s, vs in shapes_world:
            bv = [bm.verts.new(to_blender(v)) for v in vs]
            for f, k in zip(s.faces, s.keys):
                try:
                    face = bm.faces.new([bv[i] for i in reversed(f)])  # the axis swap mirrors, so reverse the winding
                except ValueError:
                    continue
                if k not in keys:
                    keys.append(k)
                face.material_index = keys.index(k)
        old = bpy.data.meshes.get(name)
        if old is not None and old.users == 0:
            bpy.data.meshes.remove(old)
        me = bpy.data.meshes.new(name)
        bm.normal_update()
        bm.to_mesh(me)
        bm.free()
        for k in keys:
            me.materials.append(mats[k])
        for poly in me.polygons:
            poly.use_smooth = False
        ob = bpy.data.objects.new(name, me)
        scene.collection.objects.link(ob)
        return ob

    def scene(self, label):
        name = f"{self.name}{label}"
        sc = bpy.data.scenes.get(name)
        if sc is None:
            sc = bpy.data.scenes.new(name)
        for o in list(sc.objects):
            bpy.data.objects.remove(o, do_unlink=True)
        return sc

    def build_parts(self):
        """The export scene: one object per mesh key at the origin, in its part's own frame."""
        sc = self.scene("Parts")
        mats = self.materials()
        obs = []
        x = 0.0
        for key, part in self.parts.items():
            if key in self.ghosts:
                continue
            ob = self._mesh(key, [(s, s.verts) for s in part.shapes], mats, sc)
            obs.append(ob)
        return sc, obs

    def export(self, fbx_path, palette_path):
        sc, obs = self.build_parts()
        os.makedirs(os.path.dirname(fbx_path), exist_ok=True)
        view_layer = sc.view_layers[0]
        for o in sc.objects:
            o.select_set(True, view_layer=view_layer)
        with bpy.context.temp_override(scene=sc, view_layer=view_layer, selected_objects=obs, active_object=obs[0]):
            bpy.ops.export_scene.fbx(filepath=fbx_path, use_selection=True, object_types={'MESH'},
                                     apply_scale_options='FBX_SCALE_ALL', axis_forward='-Z', axis_up='Y',
                                     bake_space_transform=True, mesh_smooth_type='FACE', add_leaf_bones=False,
                                     bake_anim=False, path_mode='STRIP')
        real = {k: p for k, p in self.parts.items() if k not in self.ghosts}
        used = sorted({k for p in real.values() for s in p.shapes for k in s.keys})
        data = {"character": self.name, "colorSpace": "sRGB",
                "materials": [{"name": f"{self.name}_{k}", "key": k, "color": [round(c, 4) for c in self.palette[k][0]],
                               "glow": self.palette[k][1]} for k in used],
                "meshes": [{"key": k, "triangles": p.triangles()} for k, p in real.items()]}
        with open(palette_path, "w") as f:
            json.dump(data, f, indent=1)
        return obs

    def pose_object(self, pose, label="Pose", scene=None, mats=None, ground=True):
        sc = scene or self.scene(label)
        mats = mats or self.materials()
        shapes = []
        for name, pivot, m, part in self.instances(pose):
            for s in part.shapes:
                shapes.append((s, [m @ v for v in s.verts]))
        ob = self._mesh(f"{self.name}{label}Mesh", shapes, mats, sc)
        return sc, ob

    def render(self, poses, shots, folder, size=(900, 900), ground_y=0.0):
        """poses: {name: pose}; shots: [(file, pose name, camera position (Unity axes), look-at (Unity axes))]."""
        os.makedirs(folder, exist_ok=True)
        mats = self.materials()
        sc = self.scene("Preview")
        cam_data = bpy.data.cameras.get("MudPreviewCam") or bpy.data.cameras.new("MudPreviewCam")
        cam_data.lens = 50
        cam = bpy.data.objects.new("MudPreviewCamera", cam_data)
        sc.collection.objects.link(cam)
        sc.camera = cam
        sun_data = bpy.data.lights.get("MudPreviewSun") or bpy.data.lights.new("MudPreviewSun", 'SUN')
        sun_data.energy = 3.2
        sun = bpy.data.objects.new("MudPreviewSun", sun_data)
        sun.rotation_euler = (math.radians(50), 0, math.radians(-35))
        sc.collection.objects.link(sun)
        fill_data = bpy.data.lights.get("MudPreviewFill") or bpy.data.lights.new("MudPreviewFill", 'SUN')
        fill_data.energy = 0.9
        fill = bpy.data.objects.new("MudPreviewFill", fill_data)
        fill.rotation_euler = (math.radians(60), 0, math.radians(150))
        sc.collection.objects.link(fill)
        gm_me = bpy.data.meshes.new("MudPreviewGround")
        bm = bmesh.new()
        bmesh.ops.create_grid(bm, x_segments=1, y_segments=1, size=7)
        bm.to_mesh(gm_me)
        bm.free()
        gm = bpy.data.materials.get("MudPreviewMud") or bpy.data.materials.new("MudPreviewMud")
        gm.use_nodes = True
        gm.node_tree.nodes["Principled BSDF"].inputs["Base Color"].default_value = (*srgb_to_linear((0.36, 0.3, 0.24)), 1)
        gm_me.materials.append(gm)
        ground = bpy.data.objects.new("MudPreviewGround", gm_me)
        ground.location = (0, 0, ground_y)
        sc.collection.objects.link(ground)
        world = bpy.data.worlds.get("MudWorld") or bpy.data.worlds.new("MudWorld")
        world.use_nodes = True
        world.node_tree.nodes["Background"].inputs["Color"].default_value = (*srgb_to_linear((0.62, 0.68, 0.72)), 1)
        world.node_tree.nodes["Background"].inputs["Strength"].default_value = 0.9
        sc.world = world
        for engine in ('BLENDER_EEVEE', 'BLENDER_EEVEE_NEXT', 'BLENDER_WORKBENCH'):
            try:
                sc.render.engine = engine
                break
            except TypeError:
                continue
        sc.render.resolution_x, sc.render.resolution_y = size
        sc.render.film_transparent = False
        out = []
        built = {}
        for fname, pname, camp, at in shots:
            for o in built.values():
                o.hide_render = True
            if pname not in built:
                _, ob = self.pose_object(poses[pname], label="Preview", scene=sc, mats=mats)
                ob.name = "pose_" + pname
                built[pname] = ob
            built[pname].hide_render = False
            cam.location = to_blender(camp)
            cam.rotation_euler = (to_blender(at) - cam.location).to_track_quat('-Z', 'Y').to_euler()
            sc.render.filepath = os.path.join(folder, fname + ".png")
            bpy.ops.render.render(write_still=True, scene=sc.name)
            out.append(sc.render.filepath)
        return out


# ---------------------------------------------------------------------------------------------------- the code's IK
# Kong, Granny Drowse and Clutch pose a biped every frame from a Pose struct (hip position and turn, spine, head, where
# each hand and foot goes and how it's turned) through two-bone IK (KartKong.Limb, SlothWitch.Limb, Clutch.Limb). These
# are those functions, in the same numbers, so their poses can be checked here.
def look_rot(forward, up=(0, 1, 0)):
    """Quaternion.LookRotation(forward, up) as a matrix."""
    f = V(forward).normalized()
    u = V(up)
    x = u.cross(f)
    if x.length < 1e-6:
        x = V(0, 1, 0).cross(f) if abs(f.y) < 0.99 else V(1, 0, 0)
    x.normalize()
    y = f.cross(x)
    return Matrix((x, y, f)).transposed()


def on_plane(v, n):
    v, n = V(v), V(n)
    return v - n * (v.dot(n) / max(n.length_squared, 1e-12))


def bone(along, hint):
    """KartKong.Bone: a bone pointing along a direction (its local -Y), its local +Z toward a hint."""
    along, hint = V(along), V(hint)
    if along.length_squared < 1e-8:
        along = V(0, -1, 0)
    if along.cross(hint).length_squared < 1e-6 * along.length_squared * max(hint.length_squared, 1e-6):
        hint = V(0, 1, 0) if abs(along.normalized().y) < 0.9 else V(0, 0, 1)
    return look_rot(along, hint) @ euler((-90, 0, 0))


def rot_of(r):
    return euler(r) if not isinstance(r, Matrix) else r.to_3x3()


def biped(rig, P, names, lengths, knee_pole, elbow_pole, extra=None):
    """A code Pose -> a mudkit pose. P: Hip, HipRot, Spine, Head, HandL/R, FootL/R (Visual space), HandLRot... (euler or
    matrix). names: {"body", "spine", "head", "arm": (root L, mid L, end L, root R, ...)...}; lengths: (upper, fore, thigh,
    shin); knee_pole(hiprot, side), elbow_pole(chest, side): the bend hints, as in each boss's Apply."""
    pose = {names["body"]: {"pos": V(P["Hip"]), "rot": rot_of(P["HipRot"])},
            names["spine"]: {"rot": rot_of(P["Spine"])}, names["head"]: {"rot": rot_of(P.get("Head", (0, 0, 0)))}}
    pose.update(extra or {})
    mats = rig.world(pose)
    hip = rot_of(P["HipRot"])
    chest = hip @ rot_of(P["Spine"])
    up, fore, thigh, shin = lengths
    limbs = [(names["legL"], thigh, shin, P["FootL"], P["FootLRot"], knee_pole(hip, -1)),
             (names["legR"], thigh, shin, P["FootR"], P["FootRRot"], knee_pole(hip, 1)),
             (names["armL"], up, fore, P["HandL"], P["HandLRot"], elbow_pole(chest, -1)),
             (names["armR"], up, fore, P["HandR"], P["HandRRot"], elbow_pole(chest, 1))]
    for (root, mid, end), a, b, target, end_rot, pole in limbs:
        parent = rig.pivots[root][0]
        pm = mats[parent]
        prot = pm.to_3x3().normalized()
        start = pm @ rig.pivots[root][1]
        d = V(target) - start
        length = d.length
        dr = d / length if length > 1e-4 else prot @ V(0, -1, 0)
        length = min(max(length, abs(a - b) + 0.01), a + b - 0.002)
        along = (a * a - b * b + length * length) / (2 * length)
        height = math.sqrt(max(0.0, a * a - along * along))
        bend = on_plane(pole, dr)
        if bend.length_squared < 1e-6:
            bend = on_plane(prot @ V(0, 0, 1), dr)
        bend.normalize()
        joint = start + dr * along + bend * height
        tip = start + dr * length
        upper, lower = bone(joint - start, bend), bone(tip - joint, bend)
        pose[root] = {"rot": prot.inverted() @ upper}
        pose[mid] = {"rot": upper.inverted() @ lower}
        pose[end] = {"rot": lower.inverted() @ rot_of(end_rot)}
    return pose


def contact_sheet(paths, out, cols=4, scale=1):
    return bosskit.contact_sheet(paths, out, cols=cols, scale=scale)
