# The crashed ship (the GRS Rusty Wrench) for the tutorial's crash site, and its burnt, more broken self for the
# Wasteland finale (Adam, 12-06: "use blender to remake the crashed space ship and crash site model ... same layout,
# new model"). The outside of the wreck: its panelled hull, torn bay edges, wings, tail fin, thruster pods, antenna,
# vents, rungs and landing strut.
#
# Same layout: the hull is built on the exact station profile CrashSiteWreckBuilder.cs uses (the same rings, dents
# and openings: the reactor bay over the mining laser's spot, the cockpit canopy, the smashed starboard window the
# mechanic is pulled out through, and the open engine bay). Unity keeps that builder's colliders, interiors, sockets,
# cockpit and markings, and shows this model in place of its plain outer skin, so every story spot (the laser in the
# bay, the cockpit view, the window, the fires) stays where it was. The scanner's spot (under a fallen hull panel by the
# tail) is outside the wreck and also unchanged; the fallen panel and the other hull debris are modelled here too.
#
# Coordinates: written in the hull's own Unity space (x starboard, y up, z toward the nose), converted by U() to
# Blender's (the model faces -Y, its starboard at -X, Z up), the same convention as cavendish_mech.py, so Unity imports
# it with the hull's axes. Material names are the Unity materials' names; Unity swaps in its own.
#
# Run inside Blender (Blender MCP: exec this file), or headless:
#   blender --background --python tools/blender/crashed_ship.py
# Builds the scenes, exports the FBXs, saves the .blend and renders previews.
import bpy, bmesh, math, os, sys, random
from mathutils import Vector, Matrix

HERE = os.path.dirname(os.path.abspath(__file__)) if "__file__" in globals() else None
REPO = os.environ.get("SIGNAL_LOST_REPO") or (os.path.dirname(os.path.dirname(HERE)) if HERE else os.path.expanduser("~/signal-lost"))
MODELS = os.path.join(REPO, "signal-lost", "Assets", "Prefabs", "Enviornment objects", "TutorialCrashSite", "Shipwreck", "Models")
ART = os.path.join(REPO, "art", "crashed-ship")
BLEND = os.path.join(ART, "CrashedShip.blend")


def srgb(r, g, b):
    f = lambda c: c / 12.92 if c <= 0.04045 else ((c + 0.055) / 1.055) ** 2.4
    return (f(r), f(g), f(b))


# Preview colours (the Unity materials' colours, which are gamma values); names are the Unity materials'.
PALETTE = {
    "WreckHull": ((0.86, 0.84, 0.79), 0.65, 0.1, None),
    "WreckStripe": ((0.95, 0.47, 0.13), 0.6, 0.05, None),
    "WreckInterior": ((0.11, 0.11, 0.13), 0.8, 0.3, None),
    "WreckMetal": ((0.46, 0.48, 0.52), 0.45, 0.7, None),
    "WreckScorch": ((0.07, 0.065, 0.06), 0.95, 0.0, None),
    "WreckWarningYellow": ((0.98, 0.78, 0.12), 0.65, 0.0, None),
    "WreckWarningBlack": ((0.05, 0.05, 0.06), 0.7, 0.0, None),
    "WreckNavLight": ((0.2, 1.0, 0.45), 0.4, 0.0, (0.3, 1.0, 0.5)),
    "WreckFaultLamp": ((1.0, 0.12, 0.08), 0.4, 0.0, (1.0, 0.1, 0.05)),
    "WreckPanelSeam": ((0.3, 0.29, 0.27), 0.8, 0.2, None),
    "WreckCable": ((0.16, 0.13, 0.12), 0.75, 0.0, None),
    # The burnt ship's (new in Unity too).
    "WreckBurntHull": ((0.34, 0.32, 0.3), 0.9, 0.15, None),
    "WreckBurntStripe": ((0.42, 0.19, 0.08), 0.9, 0.05, None),
    "WreckSoot": ((0.1, 0.09, 0.085), 0.95, 0.0, None),
    "WreckRust": ((0.45, 0.21, 0.1), 0.9, 0.2, None),
    "WreckEmber": ((1.0, 0.35, 0.08), 0.5, 0.0, (1.0, 0.3, 0.05)),
}


def materials():
    mats = {}
    for name, (rgb, rough, metal, emit) in PALETTE.items():
        m = bpy.data.materials.get(name) or bpy.data.materials.new(name)
        m.use_nodes = True
        p = next(n for n in m.node_tree.nodes if n.type == "BSDF_PRINCIPLED")
        lin = srgb(*rgb)
        p.inputs["Base Color"].default_value = (*lin, 1.0)
        p.inputs["Roughness"].default_value = rough
        p.inputs["Metallic"].default_value = metal
        if emit is not None:
            p.inputs["Emission Color"].default_value = (*srgb(*emit), 1.0)
            p.inputs["Emission Strength"].default_value = 3.0
        else:
            p.inputs["Emission Strength"].default_value = 0.0
        m.diffuse_color = (*lin, 1.0)
        mats[name] = m
    return mats


def U(x, y=None, z=None):
    """Unity hull space (x starboard, y up, z nose) to Blender (faces -Y, starboard -X, Z up)."""
    if y is None:
        x, y, z = x
    return Vector((-x, -z, y))


# ---------------------------------------------------------------- the station profile (CrashSiteWreckBuilder.cs)

STATIONS = [(-11.5, 5.0, 3.6, 2.3), (-9, 6, 4.3, 2.5), (-5.5, 7, 4.9, 2.7), (-2, 7.3, 5.1, 2.8), (1.5, 7.1, 5, 2.8),
            (5, 6.4, 4.6, 2.7), (8, 5, 3.9, 2.5), (10.5, 3.2, 2.8, 2.2), (12.2, 1.4, 1.5, 1.9)]  # z, width, height, centre y
SIDES = 12
NOSE_TIP = Vector((0.0, 1.8, 13.3))


def i32(n):
    n &= 0xFFFFFFFF
    return n - 0x100000000 if n & 0x80000000 else n


def hash01(n):
    n = i32(i32(n << 13) ^ n)
    v = i32(i32(n * i32(i32(n * n) * 15731 + 789221)) + 1376312589) & 0x7FFFFFFF
    return 1.0 - v / 1073741824.0


def noise(seed):
    return Vector((hash01(seed * 3 + 1), hash01(seed * 3 + 2), hash01(seed * 3 + 3)))


def damage(s, j):
    return 0.28 if 2 <= s <= 4 and math.cos((j % SIDES) * math.pi * 2 / SIDES) > 0 else 0.12


def clean_ring(s, j):
    z, w, h, y0 = STATIONS[s]
    a = (j % SIDES) * math.pi * 2 / SIDES
    c, si = math.cos(a), math.sin(a)
    x = w * 0.5 * math.copysign(abs(c) ** 0.6, c)
    y = h * 0.5 * math.copysign(abs(si) ** (0.35 if si < 0 else 0.7), si)
    return Vector((x, y0 + y, z))


def ring(s, j):
    return clean_ring(s, j) + noise(s * 31 + j % SIDES) * damage(s, j)


def axis_at(s, p):
    return Vector((0.0, STATIONS[s][3], p.z))


def missing(s, j, burnt):
    if (s in (2, 3)) and 0 <= j <= 5:
        return True
    if s == 4 and j in (1, 2):
        return True
    if (s == 1 and j == 8) or (s == 5 and j == 10) or (s == 6 and j == 7) or (s == 0 and j == 4):
        return True
    if burnt:  # the fire and the years: more of the skin gone
        return (s == 1 and j in (2, 3, 9)) or (s == 4 and j in (3, 4, 10)) or (s == 0 and j in (2, 3, 7)) or (s == 6 and j == 8) or (s == 7 and j == 9)
    return False


def canopy(s, j):
    return s in (5, 6) and 1 <= j <= 4


def face_material(s, j, burnt, rnd):
    if j in (0, 6):
        key = "WreckStripe"
    elif 8 <= j <= 10 and s >= 5:
        key = "WreckScorch"
    elif (s in (1, 4)) and j in (2, 11):
        key = "WreckScorch"
    elif s == 0 and j == 3:
        key = "WreckStripe"
    else:
        key = "WreckHull"
    if not burnt:
        return key
    roll = rnd.random()
    if key == "WreckStripe":
        return "WreckBurntStripe" if roll < 0.7 else "WreckSoot"
    if key == "WreckScorch":
        return key
    return "WreckSoot" if roll < 0.3 else "WreckRust" if roll < 0.45 else "WreckBurntHull"


# ---------------------------------------------------------------- a mesh kit whose faces face where they're told

class Kit:
    def __init__(self, mats):
        self.mats = mats
        self.bm = bmesh.new()
        self.keys = []

    def mi(self, key):
        if key not in self.keys:
            self.keys.append(key)
        return self.keys.index(key)

    def poly(self, pts, key, out=None):
        """A face through Unity-space points; out (a Unity-space direction) says which way it faces."""
        pts = [Vector(p) for p in pts]
        if out is not None and len(pts) >= 3:
            n = (pts[1] - pts[0]).cross(pts[2] - pts[0])
            if len(pts) > 3:
                n = Vector((0, 0, 0))
                for i in range(len(pts)):
                    n += pts[i].cross(pts[(i + 1) % len(pts)])
            # Unity is left-handed: a face wound clockwise seen from outside faces out there.
            # We build in Unity coordinates and convert, which mirrors once; compare in Blender space instead.
            nb = (U(pts[1]) - U(pts[0])).cross(U(pts[2]) - U(pts[0]))
            if len(pts) > 3:
                nb = Vector((0, 0, 0))
                for i in range(len(pts)):
                    nb += U(pts[i]).cross(U(pts[(i + 1) % len(pts)]))
            if nb.dot(U(Vector(out)) - U(Vector((0, 0, 0)))) < 0:
                pts.reverse()
        f = self.bm.faces.new([self.bm.verts.new(U(p)) for p in pts])
        f.material_index = self.mi(key)
        return f

    def solid(self, faces_pts, key_of, centre):
        c = Vector(centre)
        for i, pts in enumerate(faces_pts):
            m = sum((Vector(p) for p in pts), Vector()) / len(pts)
            self.poly(pts, key_of(i) if callable(key_of) else key_of, m - c)

    def box(self, centre, size, key, rot=None):
        c = Vector(centre)
        rot = rot or Matrix.Identity(3)
        hx, hy, hz = size[0] / 2, size[1] / 2, size[2] / 2
        v = [c + rot @ Vector((x, y, z)) for z in (-hz, hz) for y in (-hy, hy) for x in (-hx, hx)]
        quads = ((0, 2, 3, 1), (4, 5, 7, 6), (0, 1, 5, 4), (2, 6, 7, 3), (0, 4, 6, 2), (1, 3, 7, 5))
        self.solid([[v[i] for i in q] for q in quads], key, c)

    def loft(self, rings, key_of, caps=True):
        """Rings of Unity points; faces face away from each ring's centre."""
        n = len(rings[0])
        cents = [sum((Vector(p) for p in r), Vector()) / n for r in rings]
        for i in range(len(rings) - 1):
            for j in range(n):
                quad = [rings[i][j], rings[i][(j + 1) % n], rings[i + 1][(j + 1) % n], rings[i + 1][j]]
                m = sum((Vector(p) for p in quad), Vector()) / 4
                self.poly(quad, key_of(i, j), m - (cents[i] + cents[i + 1]) / 2)
        if caps:
            self.poly(rings[0], key_of(0, -1), cents[0] - cents[1])
            self.poly(rings[-1], key_of(len(rings) - 2, -1), cents[-1] - cents[-2])

    def tube(self, path, radii, sides, key, caps=True):
        rings = []
        for i, p in enumerate(path):
            p = Vector(p)
            t = (Vector(path[min(i + 1, len(path) - 1)]) - Vector(path[max(i - 1, 0)])).normalized()
            ref = Vector((0, 1, 0)) if abs(t.y) < 0.95 else Vector((1, 0, 0))
            u = t.cross(ref).normalized()
            w = t.cross(u).normalized()
            rings.append([p + (u * math.cos(2 * math.pi * s / sides) + w * math.sin(2 * math.pi * s / sides)) * radii[i] for s in range(sides)])
        self.loft(rings, (lambda i, j: key) if isinstance(key, str) else key, caps)

    def lathe(self, centre, axis, profile, sides, key):
        """Rings round an axis: profile is [(radius, along), ...]."""
        c, ax = Vector(centre), Vector(axis).normalized()
        ref = Vector((0, 1, 0)) if abs(ax.y) < 0.9 else Vector((1, 0, 0))
        u = ax.cross(ref).normalized()
        w = ax.cross(u).normalized()
        rings = [[c + ax * h + (u * math.cos(2 * math.pi * s / sides) + w * math.sin(2 * math.pi * s / sides)) * max(r, 0.002) for s in range(sides)] for r, h in profile]
        self.loft(rings, (lambda i, j: key) if isinstance(key, str) else key, caps=True)

    def slab(self, top, thick, key, side_key=None):
        """A plate: a polygon (Unity points, roughly flat) given thickness downward along its normal."""
        top = [Vector(p) for p in top]
        n = Vector((0, 0, 0))
        for i in range(len(top)):
            n += top[i].cross(top[(i + 1) % len(top)])
        n = n.normalized()
        if n.y < 0:
            n = -n
        bot = [p - n * thick for p in top]
        c = sum(top, Vector()) / len(top) - n * thick / 2
        faces = [top, list(reversed(bot))]
        for i in range(len(top)):
            faces.append([top[i], top[(i + 1) % len(top)], bot[(i + 1) % len(top)], bot[i]])
        self.solid(faces, lambda i: key if i < 2 else (side_key or key), c)

    def finish(self, name, collection):
        bmesh.ops.remove_doubles(self.bm, verts=self.bm.verts, dist=0.0002)
        old = bpy.data.meshes.get(name)
        if old is not None:
            bpy.data.meshes.remove(old)
        me = bpy.data.meshes.new(name)
        self.bm.to_mesh(me)
        self.bm.free()
        for k in self.keys:
            me.materials.append(self.mats[k])
        for p in me.polygons:
            p.use_smooth = False
        ob = bpy.data.objects.new(name, me)
        collection.objects.link(ob)
        return ob


# ---------------------------------------------------------------- the hull

def panel(k, a, b, c, d, out, key, rnd, raise_by=0.035, border=0.11):
    """A hull plate: a chamfered seam round a raised panel, sometimes with a vent or rivets."""
    m = (a + b + c + d) / 4
    inner = []
    for p in (a, b, c, d):
        span = (m - p).length
        t = min(0.45, border / max(span, 0.01))
        inner.append(p.lerp(m, t) + out * raise_by)
    outer = [a, b, c, d]
    for i in range(4):
        k.poly([outer[i], outer[(i + 1) % 4], inner[(i + 1) % 4], inner[i]], "WreckPanelSeam", out)
    k.poly(inner, key, out)
    # Details on some plates: a dark louvre vent or a row of rivets.
    roll = rnd.random()
    if roll < 0.08 and key in ("WreckHull", "WreckBurntHull"):
        along = (inner[1] - inner[0])
        across = (inner[3] - inner[0])
        for v in range(3):
            o = inner[0] + across * (0.3 + v * 0.18) + along * 0.25
            k.poly([o, o + along * 0.5, o + along * 0.5 + across * 0.08, o + across * 0.08], "WreckWarningBlack", out)
    elif roll < 0.2:
        for t in (0.2, 0.4, 0.6, 0.8):
            p = inner[0].lerp(inner[1], t) + (inner[3] - inner[0]) * 0.08 + out * 0.025
            k.box(p, (0.07, 0.07, 0.07), "WreckMetal")


def hull(k, burnt):
    rnd = random.Random(451 if not burnt else 1451)
    last = len(STATIONS) - 1
    present = {}
    for s in range(last):
        for j in range(SIDES):
            present[(s, j)] = not (missing(s, j, burnt) or canopy(s, j))
    for s in range(last):
        for j in range(SIDES):
            a, b, c, d = ring(s, j), ring(s, j + 1), ring(s + 1, j + 1), ring(s + 1, j)
            m = (a + b + c + d) / 4
            out = (m - Vector((0, (STATIONS[s][3] + STATIONS[s + 1][3]) / 2, m.z))).normalized()
            if not present[(s, j)]:
                continue
            panel(k, a, b, c, d, out, face_material(s, j, burnt, rnd), rnd)
            # Thickness and torn metal where a plate meets a hole.
            for (p, q, ns, nj) in ((a, b, s - 1, j), (b, c, s, j + 1), (c, d, s + 1, j), (d, a, s, j - 1)):
                nj %= SIDES
                gone = ns < 0 or ns >= last or not present.get((ns, nj), True)
                if ns < 0 or ns >= last:
                    gone = False  # the tail and nose ends are closed by other parts
                if not gone:
                    continue
                if canopy(ns, nj):
                    continue  # the canopy frame and glass are Unity's
                pi, qi = axis_at(s, p) + (p - axis_at(s, p)) * 0.93, axis_at(s, q) + (q - axis_at(s, q)) * 0.93
                edge_out = ((p + q) / 2 - m).normalized()
                k.poly([p, q, qi, pi], "WreckScorch", edge_out)
                # Shards: jagged teeth of skin bent outward into the hole.
                teeth = 2 if (p - q).length < 2.2 else 3
                for t in range(teeth):
                    u0, u1 = t / teeth, (t + 1) / teeth
                    base0, base1 = p.lerp(q, u0), p.lerp(q, u1)
                    tip = p.lerp(q, (u0 + u1) / 2 + rnd.uniform(-0.12, 0.12)) + edge_out * rnd.uniform(0.25, 0.7) + out * rnd.uniform(0.05, 0.35)
                    k.poly([base0, base1, tip], "WreckScorch" if burnt or rnd.random() < 0.5 else face_material(s, j, burnt, rnd), out)
                    k.poly([base1, base0, tip], "WreckInterior", -out)
    # The nose cone, scraped where it ploughed in.
    for j in range(SIDES):
        a, b = ring(last, j), ring(last, j + 1)
        m = (a + b + NOSE_TIP) / 3
        key = ("WreckHull" if not burnt else "WreckBurntHull") if j < SIDES // 2 else "WreckScorch"
        k.poly([a, b, NOSE_TIP], key, m - Vector((0, STATIONS[last][3], m.z)) + Vector((0, 0, 0.5)))
    # A reinforced collar round the open tail (the engine bay is Unity's).
    tail = [ring(0, j) for j in range(SIDES)]
    cz = STATIONS[0][0]
    ax = Vector((0, STATIONS[0][3], cz))
    outer = [ax + (p - ax) * 1.06 + Vector((0, 0, 0.35)) for p in tail]
    back = [ax + (p - ax) * 1.06 + Vector((0, 0, -0.25)) for p in tail]
    innr = [ax + (p - ax) * 0.9 + Vector((0, 0, -0.25)) for p in tail]
    for j in range(SIDES):
        jn = (j + 1) % SIDES
        k.poly([outer[j], outer[jn], back[jn], back[j]], "WreckMetal", (outer[j] + outer[jn]) / 2 - ax)
        k.poly([back[j], back[jn], innr[jn], innr[j]], "WreckScorch" if burnt else "WreckMetal", Vector((0, 0, -1)))
        k.poly([tail[j], tail[jn], outer[jn], outer[j]], "WreckPanelSeam", (tail[j] + tail[jn]) / 2 - ax)


# ---------------------------------------------------------------- wings, fin, pods and details

def airfoil(k, root_le, root_te, tip_le, tip_te, root_t, tip_t, key_of, steps=4, break_at=None, rnd=None):
    """A wing as chord sections from root to tip: a flat-bottomed, low-poly aerofoil."""
    sections = []
    for i in range(steps + 1):
        u = i / steps
        if break_at is not None and u > break_at:
            break
        le, te = root_le.lerp(tip_le, u), root_te.lerp(tip_te, u)
        t = root_t + (tip_t - root_t) * u
        chord = te - le
        up = Vector((0, 1, 0))
        sec = [le + up * (t * 0.15), le + chord * 0.25 + up * t, le + chord * 0.65 + up * (t * 0.8), te + up * (t * 0.15),
               te - up * (t * 0.1), le + chord * 0.55 - up * (t * 0.2), le + chord * 0.08 - up * (t * 0.15)]
        sections.append(sec)
    if break_at is not None and rnd is not None:
        # A ragged break: the last section's points pulled about.
        last = sections[-1]
        sections[-1] = [p + Vector((rnd.uniform(-0.5, 0.5), rnd.uniform(-0.1, 0.1), rnd.uniform(-0.2, 0.2))) for p in last]
    k.loft(sections, key_of, caps=True)
    return sections


def wings(k, burnt):
    rnd = random.Random(77 if not burnt else 177)
    hull_key = "WreckBurntHull" if burnt else "WreckHull"
    stripe = "WreckBurntStripe" if burnt else "WreckStripe"
    # Port wing: whole in the tutorial; snapped halfway in the Wasteland.
    port_break = 0.55 if burnt else None
    secs = airfoil(k, Vector((-3.2, 1.6, 2.0)), Vector((-3.2, 1.6, -6.5)), Vector((-10.5, 1.1, -2.5)), Vector((-10.5, 1.1, -5.5)), 0.42, 0.16,
                   lambda i, j: (stripe if i >= 3 and not burnt else ("WreckSoot" if burnt and j in (1, 2) else hull_key)), steps=4,
                   break_at=port_break, rnd=rnd)
    if not burnt:
        # Flap lines, the wingtip nav light, a fence.
        for u in (0.25, 0.5):
            a = Vector((-3.2, 1.6, -6.5)).lerp(Vector((-10.5, 1.1, -5.5)), u)
            b = Vector((-3.2, 1.6, -6.5)).lerp(Vector((-10.5, 1.1, -5.5)), u + 0.22)
            k.tube([a + Vector((0, 0.22, 0.9)), b + Vector((0, 0.18, 0.7))], [0.03, 0.03], 4, "WreckPanelSeam")
        k.box((-10.45, 1.25, -4.0), (0.2, 0.2, 0.32), "WreckNavLight")
        k.slab([(-6.6, 1.95, 0.2), (-6.6, 1.95, -3.5), (-6.6, 2.35, -2.6), (-6.6, 2.3, -0.2)], 0.08, "WreckMetal")
    else:
        # Spars sticking out of the break.
        end = secs[-1]
        for p in (end[1], end[2], end[5]):
            k.tube([p, p + Vector((-rnd.uniform(0.5, 1.1), rnd.uniform(-0.1, 0.25), rnd.uniform(-0.3, 0.3)))], [0.07, 0.05], 5, "WreckRust")
    # Starboard wing: torn off short (the scraped stub the ship rolled onto).
    secs = airfoil(k, Vector((3.2, 1.6, 2.0)), Vector((3.2, 1.6, -6.5)), Vector((6.3, 1.4, 0.0)), Vector((6.3, 1.4, -5.9)), 0.42, 0.34,
                   lambda i, j: "WreckScorch" if j in (4, 5) else hull_key, steps=2, break_at=0.9 if burnt else 1.0, rnd=rnd)
    end = secs[-1]
    for p in (end[1], end[2], end[5]):
        k.tube([p, p + Vector((rnd.uniform(0.4, 0.9), rnd.uniform(-0.15, 0.2), rnd.uniform(-0.3, 0.3)))], [0.07, 0.05], 5, "WreckMetal" if not burnt else "WreckRust")
    # Wing roots: fairings blending them into the hull.
    for side in (-1, 1):
        k.box((3.25 * side, 1.75, -2.2), (0.6, 0.5, 8.2), "WreckPanelSeam" if not burnt else "WreckSoot", Matrix.Rotation(math.radians(-6 * side), 3, 'Z'))


def fin(k, burnt):
    hull_key = "WreckBurntHull" if burnt else "WreckHull"
    stripe = "WreckBurntStripe" if burnt else "WreckStripe"
    rnd = random.Random(9)
    # Root along the tail's spine; leaning back and a little to port, as before.
    root_le, root_te = Vector((0, 4.45, -7.4)), Vector((0, 4.3, -11.2))
    tip_le, tip_te = Vector((0.9, 7.45, -10.3)), Vector((1.1, 7.5, -11.8))
    top = 0.62 if burnt else 1.0  # snapped off in the Wasteland
    sections = []
    for i in range(5):
        u = i / 4 * top
        le, te = root_le.lerp(tip_le, u), root_te.lerp(tip_te, u)
        t = 0.2 - 0.12 * u
        side = Vector((1, 0, 0))
        chord = te - le
        sections.append([le, le + chord * 0.3 + side * t, te + side * 0.03, te - side * 0.03, le + chord * 0.3 - side * t])
    if burnt:
        sections[-1] = [p + Vector((0, rnd.uniform(-0.35, 0.35), rnd.uniform(-0.2, 0.2))) for p in sections[-1]]
    k.loft(sections, lambda i, j: stripe if (i == 3 and not burnt) else hull_key, caps=True)
    # Rudder hinge line and a beacon on top.
    if not burnt:
        k.tube([root_te.lerp(root_le, 0.15) + Vector((0, 0.1, 0)), tip_te.lerp(tip_le, 0.2) + Vector((0, -0.2, 0))], [0.04, 0.03], 4, "WreckPanelSeam")
        k.box(tip_le.lerp(tip_te, 0.5) + Vector((0, 0.12, 0)), (0.18, 0.18, 0.18), "WreckFaultLamp")


def pods(k, burnt):
    """Two manoeuvring-thruster pods on the tail's shoulders, with nozzles."""
    for side in (-1, 1):
        crushed = burnt and side > 0
        y, x = 3.35, 2.95 * side
        body = "WreckSoot" if burnt else "WreckMetal"
        k.lathe((x, y, -6.6), (0, 0, -1), [(0.05, -0.6), (0.38, -0.25), (0.55, 0.3), (0.58, 2.8), (0.5, 3.6), (0.42, 3.9)], 8,
                lambda i, j: ("WreckStripe" if not burnt else "WreckBurntStripe") if i == 2 else body)
        if not crushed:
            k.lathe((x, y, -10.4), (0, 0, -1), [(0.32, 0.0), (0.45, 0.45), (0.62, 0.95), (0.55, 0.98), (0.38, 0.5), (0.2, 0.1)], 8,
                    lambda i, j: "WreckScorch")
        # A strut onto the hull.
        k.box((x - 0.55 * side, y - 0.35, -8.0), (0.7, 0.25, 1.8), "WreckPanelSeam", Matrix.Rotation(math.radians(30 * side), 3, 'Z'))


def details(k, burnt):
    rnd = random.Random(3)
    metal = "WreckRust" if burnt else "WreckMetal"
    # Antenna mast and dish over the tail (bent in the Wasteland).
    base = Vector((-0.9, 5.0, -6.3))
    tipp = base + (Vector((-0.55, 1.6, 0.0)) if not burnt else Vector((-1.3, 0.8, 0.4)))
    k.tube([base, base.lerp(tipp, 0.5) + Vector((0.05, 0, 0)), tipp], [0.07, 0.06, 0.05], 6, metal)
    if not burnt:
        k.lathe(tipp + Vector((-0.15, 0.25, 0)), (-0.45, 0.6, 0.4), [(0.03, -0.05), (0.42, 0.1), (0.46, 0.16), (0.04, 0.06)], 10, "WreckHull")
        k.box(tipp + Vector((0, 0.05, 0)), (0.14, 0.14, 0.14), "WreckFaultLamp")
    # The vent grille on the tail's back.
    for i in range(5):
        k.box((-1.25 + i * 0.3, 4.62, -8.2), (0.12, 0.12, 1.5), "WreckWarningBlack", Matrix.Rotation(math.radians(8), 3, 'Z'))
    k.box((-0.65, 4.53, -8.2), (1.7, 0.06, 1.8), "WreckMetal" if not burnt else "WreckSoot", Matrix.Rotation(math.radians(8), 3, 'Z'))
    # A sensor blister on the spine ahead of the bay.
    k.lathe((0.6, 5.15, 1.6), (0, 1, 0), [(0.55, 0.0), (0.5, 0.18), (0.32, 0.32), (0.05, 0.38)], 8, lambda i, j: "WreckMetal" if i < 2 else ("WreckNavLight" if not burnt else "WreckSoot"))
    # Hand rungs under the torn bay, for climbing in (starboard flank).
    # Each rung's ends sit on the skin: the hull's x at that height, between the ring points below and at the hole.
    low, high = ring(3, SIDES - 1), ring(3, 0)
    for i in range(4):
        y = low.y + 0.35 + i * 0.45
        f = max(0.0, min(1.0, (y - low.y) / max(0.01, high.y - low.y)))
        x = low.x + (high.x - low.x) * f - 0.02
        k.tube([(x, y, -1.4), (x + 0.2, y, -1.4), (x + 0.2, y, -0.6), (x, y, -0.6)], [0.035] * 4, 4, metal, caps=True)
    # Hazard bands round the bay's lip: yellow and black blocks along the ring edges fore and aft of the hole.
    for s, js in ((2, range(0, 6)), (4, (0, 3, 4, 5))):
        z_side = 1 if s == 2 else -1  # sit on the plate's side of the edge, not over the hole
        for j in js:
            a, b = ring(s, j), ring(s, j + 1)
            t = (b - a).normalized()
            mid = (a + b) / 2
            n = (mid - axis_at(s, mid)).normalized()
            w = t.cross(n).normalized()
            rot = Matrix((t, n, w)).transposed()
            for half in range(2):
                p = a.lerp(b, 0.25 + half * 0.5) + n * 0.05 + Vector((0, 0, -0.22 * z_side))
                k.box(p, ((b - a).length * 0.46, 0.07, 0.3), "WreckWarningYellow" if (j + half) % 2 == 0 else "WreckWarningBlack", rot)
    # Manoeuvring thruster quads at the nose.
    for side in (-1, 1):
        at = Vector((1.75 * side, 3.1, 9.6))
        k.box(at, (0.35, 0.35, 0.5), metal)
        for dz in (-0.12, 0.12):
            k.lathe(at + Vector((0.18 * side, 0, dz)), (side, 0, 0), [(0.06, 0), (0.1, 0.12), (0.08, 0.14)], 6, "WreckScorch")
    # The nose landing strut, snapped and bent, with its wheel.
    strut_top, knee, foot = Vector((2.0, 1.4, 6.3)), Vector((2.6, 0.7, 6.0)), Vector((3.2, 0.25, 6.4))
    k.tube([strut_top, knee, foot], [0.14, 0.12, 0.1], 6, "WreckMetal" if not burnt else "WreckRust")
    if not burnt:
        k.lathe(foot + Vector((0.2, 0, 0)), (1, 0, 0), [(0.05, -0.15), (0.38, -0.15), (0.42, 0.0), (0.38, 0.15), (0.05, 0.15)], 10, "WreckWarningBlack")
    # Belly armour skids along the bottom, scraped.
    for side in (-1, 1):
        k.box((0.9 * side, 0.55, 1.0), (0.4, 0.25, 12.0), "WreckScorch" if burnt else "WreckMetal")
    if burnt:
        # Embers smouldering in the torn bay and the tail.
        for _ in range(14):
            p = Vector((rnd.uniform(-2.0, 2.4), rnd.uniform(1.35, 1.6), rnd.uniform(-5.0, 1.0)))
            k.box(p, (rnd.uniform(0.15, 0.35), 0.05, rnd.uniform(0.15, 0.35)), "WreckEmber", Matrix.Rotation(rnd.uniform(0, 3), 3, 'Y'))


# ---------------------------------------------------------------- crash-site debris

def debris(k_for, burnt=False):
    """Hull debris pieces (each its own object): the fallen panel over the scanner, a hull chunk and a broken wing tip."""
    out = {}
    hull_key = "WreckHull"
    # The fallen hull panel (2.2 x 1.3 m, curved, with a stripe band and torn corner): the scanner's lean-to.
    k = k_for()
    rnd = random.Random(21)
    rows = []
    for i in range(5):
        x = -1.1 + i * 0.55
        bend = 0.12 * math.cos((i - 2) / 2 * 1.2)
        rows.append([Vector((x, bend, -0.65)), Vector((x, bend + 0.02, 0.65))])
    for i in range(4):
        a, b, c, d = rows[i][0], rows[i + 1][0], rows[i + 1][1], rows[i][1]
        panel(k, a, b, c, d, Vector((0, 1, 0)), "WreckStripe" if i == 1 else hull_key, rnd, 0.025, 0.08)
        th = Vector((0, -0.06, 0))
        k.poly([a + th, d + th, c + th, b + th], "WreckInterior", Vector((0, -1, 0)))
        if i == 0:
            k.poly([a, a + th, d + th, d], "WreckScorch", Vector((-1, 0, 0)))
        if i == 3:
            k.poly([b, c, c + th, b + th], "WreckScorch", Vector((1, 0, 0)))
        k.poly([a, b, b + th, a + th], "WreckScorch", Vector((0, 0, -1)))
        k.poly([d, d + th, c + th, c], "WreckScorch", Vector((0, 0, 1)))
    for t in (-0.9, -0.3, 0.3, 0.9):
        k.box((t, 0.17, 0.55), (0.06, 0.06, 0.06), "WreckMetal")
    out["HullPanel"] = k
    # A hull chunk: three plates of skin on two snapped ribs.
    k = k_for()
    rnd = random.Random(22)
    for i in range(3):
        a0 = math.radians(-50 + i * 33)
        a1 = math.radians(-50 + (i + 1) * 33)
        r = 1.8
        a, b = Vector((math.sin(a0) * r, math.cos(a0) * r - r, -1.1)), Vector((math.sin(a1) * r, math.cos(a1) * r - r, -1.1))
        c, d = b + Vector((0, 0, 2.2)), a + Vector((0, 0, 2.2))
        n = ((a + c) / 2 - Vector((0, -r, 0))).normalized()
        panel(k, a, b, c, d, n, "WreckStripe" if i == 2 else hull_key, rnd)
        k.poly([d, c, b, a], "WreckInterior", -n)
    for z in (-0.8, 0.8):
        k.tube([Vector((math.sin(math.radians(a)) * 1.72, math.cos(math.radians(a)) * 1.72 - 1.8, z)) for a in (-55, -20, 15, 52)], [0.08] * 4, 5, "WreckMetal")
    out["HullChunk"] = k
    # A broken wing tip, with its stripe and nav light.
    k = k_for()
    rnd = random.Random(23)
    airfoil(k, Vector((0, 0.3, 1.6)), Vector((0, 0.3, -1.4)), Vector((-2.6, 0.2, 0.1)), Vector((-2.6, 0.2, -1.2)), 0.3, 0.14,
            lambda i, j: "WreckStripe" if i >= 2 else hull_key, steps=3)
    k.box((-2.55, 0.33, -0.55), (0.18, 0.18, 0.28), "WreckNavLight")
    for p in (Vector((0.05, 0.45, 0.6)), Vector((0.05, 0.4, -0.5))):
        k.tube([p, p + Vector((0.5, rnd.uniform(-0.05, 0.1), rnd.uniform(-0.2, 0.2)))], [0.06, 0.04], 5, "WreckMetal")
    out["BrokenWing"] = k
    return out


# ---------------------------------------------------------------- build, export, previews

def collection(name):
    col = bpy.data.collections.get(name) or bpy.data.collections.new(name)
    if col.name not in bpy.context.scene.collection.children:
        bpy.context.scene.collection.children.link(col)
    for ob in list(col.objects):
        bpy.data.objects.remove(ob, do_unlink=True)
    # Hidden or excluded collections can't be selected, and the exporter only takes the selection.
    layer = bpy.context.view_layer.layer_collection.children.get(col.name)
    if layer is not None:
        layer.exclude = False
        layer.hide_viewport = False
    col.hide_viewport = False
    return col


def build_ship(mats, burnt):
    name = "CrashedShipBurnt" if burnt else "CrashedShip"
    col = collection(name)
    root = bpy.data.objects.new(name, None)
    col.objects.link(root)
    parts = {}
    for part, fn in (("Hull Shell", lambda k: hull(k, burnt)), ("Wings And Fin", lambda k: (wings(k, burnt), fin(k, burnt))),
                     ("Dressing", lambda k: (pods(k, burnt), details(k, burnt)))):
        k = Kit(mats)
        fn(k)
        ob = k.finish(name + " " + part, col)
        ob.parent = root
        parts[part] = ob
    return root, col


def build_debris(mats):
    col = collection("CrashDebris")
    roots = {}
    for name, k in debris(lambda: Kit(mats)).items():
        ob = k.finish("Debris" + name, col)
        roots[name] = ob
    return col, roots


def export(objects, path):
    os.makedirs(os.path.dirname(path), exist_ok=True)
    bpy.ops.object.select_all(action='DESELECT')
    for ob in objects:
        ob.select_set(True)
        for c in ob.children_recursive:
            c.select_set(True)
    chosen = sum(1 for ob in bpy.context.selected_objects if ob.type == 'MESH')
    if chosen == 0:
        raise RuntimeError("nothing selected to export to " + path)
    bpy.ops.export_scene.fbx(filepath=path, use_selection=True, object_types={'EMPTY', 'MESH'},
                             apply_scale_options='FBX_SCALE_ALL', axis_forward='-Z', axis_up='Y',
                             bake_space_transform=False, mesh_smooth_type='FACE', use_mesh_modifiers=True,
                             add_leaf_bones=False, bake_anim=False, path_mode='STRIP')


def previews(targets, size=(1200, 800)):
    scene = bpy.context.scene
    try:
        scene.render.engine = 'BLENDER_EEVEE_NEXT'
    except TypeError:
        try:
            scene.render.engine = 'BLENDER_EEVEE'
        except TypeError:
            pass
    scene.render.resolution_x, scene.render.resolution_y = size
    if scene.world is None:
        scene.world = bpy.data.worlds.new("World")
    scene.world.use_nodes = True
    bg = next(n for n in scene.world.node_tree.nodes if n.type == "BACKGROUND")
    bg.inputs[0].default_value = (0.55, 0.6, 0.68, 1)
    bg.inputs[1].default_value = 0.9
    sun = bpy.data.objects.get("ShipPreviewSun")
    if sun is None:
        sun = bpy.data.objects.new("ShipPreviewSun", bpy.data.lights.new("ShipPreviewSun", 'SUN'))
        scene.collection.objects.link(sun)
    sun.data.energy = 3.5
    sun.rotation_euler = (math.radians(50), 0, math.radians(35))
    cam_data = bpy.data.cameras.get("ShipPreviewCam") or bpy.data.cameras.new("ShipPreviewCam")
    cam = bpy.data.objects.get("ShipPreviewCam") or bpy.data.objects.new("ShipPreviewCam", cam_data)
    if cam.name not in scene.collection.objects:
        scene.collection.objects.link(cam)
    scene.camera = cam
    cam_data.lens = 35
    files = []
    for label, col, eye, look in targets:
        for c in bpy.data.collections:
            if c.name in ("CrashedShip", "CrashedShipBurnt", "CrashDebris"):
                c.hide_render = c.name != col
        cam.location = eye
        d = Vector(look) - Vector(eye)
        cam.rotation_euler = d.to_track_quat('-Z', 'Y').to_euler()
        path = os.path.join(ART, label + ".png")
        scene.render.filepath = path
        bpy.ops.render.render(write_still=True)
        files.append(path)
    for c in bpy.data.collections:
        if c.name in ("CrashedShip", "CrashedShipBurnt", "CrashDebris"):
            c.hide_render = False
    return files


SHOTS = [
    ("preview_starboard", "CrashedShip", U(16, 9, 4), U(0, 3, -1)),
    ("preview_port", "CrashedShip", U(-17, 8, -6), U(0, 3, -1)),
    ("preview_burnt", "CrashedShipBurnt", U(16, 10, -8), U(0, 3, -1)),
    ("preview_debris", "CrashDebris", Vector((0, -9, 4)), Vector((0, 0, 0))),
]


def run(render=True):
    os.makedirs(ART, exist_ok=True)
    mats = materials()
    clean, _ = build_ship(mats, False)
    burnt, _ = build_ship(mats, True)
    col, pieces = build_debris(mats)
    # Debris laid out side by side for the preview only (each exports at its own origin).
    export([clean], os.path.join(MODELS, "CrashedShip.fbx"))
    export([burnt], os.path.join(MODELS, "CrashedShipBurnt.fbx"))
    export(list(pieces.values()), os.path.join(MODELS, "CrashDebris.fbx"))
    for i, ob in enumerate(pieces.values()):
        ob.location = (-4 + i * 4, 0, 0)
    stats = {o.name: len(o.data.polygons) for c in (clean, burnt) for o in c.children}
    stats.update({o.name: len(o.data.polygons) for o in pieces.values()})
    bpy.ops.wm.save_as_mainfile(filepath=BLEND, copy=True)
    if render:
        stats["previews"] = previews(SHOTS)
    for ob in pieces.values():
        ob.location = (0, 0, 0)
    return stats


if __name__ == "__main__":
    print(run(render="--no-render" not in sys.argv))
