# The Wasteland's new look (Adam, 12-06: "retexture the ground ... add rocks and structures for more character").
# Run headless:  SIGNAL_LOST_REPO=<repo> blender --background --factory-startup --python tools/blender/wasteland_kit.py
#
# 1. Ground textures: tileable grey detail maps (ash, cracked earth, scorch, rock strata, sand ripples, dead grass),
#    made from periodic noise and wrapped Voronoi cells so they repeat without seams. Unity multiplies them with each
#    ground colour (FinaleBuilder.GroundMaterial), so the palette stays the builder's and the textures add the grain.
#    -> Assets/Prefabs/Enviornment objects/Wasteland/Textures/WastelandGround_<Kind>.png
# 2. Scenery: low-poly, flat-shaded rock formations and ruined structures, one FBX each. Units are metres, Z is up,
#    each prop's origin is the middle of its footprint at ground level. Material names (WL_*) are keys that
#    FinaleScenery.cs maps onto the project's own URP materials, so colours are set in Unity.
#    -> Assets/Prefabs/Enviornment objects/Wasteland/Models/Wasteland<Name>.fbx, art/wasteland/WastelandKit.blend
import bpy, bmesh, math, os, random
import numpy as np
from mathutils import Euler, Matrix, Vector

REPO = os.environ.get("SIGNAL_LOST_REPO") or os.path.expanduser("~/signal-lost")
ROOT = os.path.join(REPO, "signal-lost", "Assets", "Prefabs", "Enviornment objects", "Wasteland")
MODELS = os.path.join(ROOT, "Models")
TEXTURES = os.path.join(ROOT, "Textures")
ART = os.path.join(REPO, "art", "wasteland")
SIZE = 512

bpy.ops.wm.read_factory_settings(use_empty=True)
scene = bpy.context.scene
scene.unit_settings.system = 'METRIC'


# ---------------------------------------------------------------- textures

def fractal(rng, size, beta, low=1.0):
    """Periodic fractal noise: white noise shaped by 1/f^beta in frequency space, so it tiles exactly. 0..1."""
    white = rng.standard_normal((size, size)).astype(np.float32)
    fx = np.fft.fftfreq(size)[:, None]
    fy = np.fft.fftfreq(size)[None, :]
    f = np.sqrt(fx * fx + fy * fy) * size
    f[0, 0] = 1.0
    shape = 1.0 / np.power(np.maximum(f, low), beta)
    shape[0, 0] = 0.0
    out = np.real(np.fft.ifft2(np.fft.fft2(white) * shape)).astype(np.float32)
    out -= out.min()
    out /= max(out.max(), 1e-6)
    return out


def cells(rng, size, count):
    """Wrapped Voronoi: F1 and F2 distances (in pixels) to scattered points, tiling across the edges."""
    pts = rng.uniform(0, size, (count, 2)).astype(np.float32)
    yy, xx = np.mgrid[0:size, 0:size].astype(np.float32)
    f1 = np.full((size, size), 1e9, np.float32)
    f2 = np.full((size, size), 1e9, np.float32)
    for px, py in pts:
        dx = np.abs(xx - px)
        dx = np.minimum(dx, size - dx)
        dy = np.abs(yy - py)
        dy = np.minimum(dy, size - dy)
        d = np.sqrt(dx * dx + dy * dy)
        f2 = np.where(d < f1, f1, np.minimum(f2, d))
        f1 = np.minimum(f1, d)
    return f1, f2


def warp(img, rng, amount):
    """Shifts each row and column by a periodic wobble (keeps the tiling)."""
    size = img.shape[0]
    sx = (fractal(rng, size, 2.2)[:, 0] - 0.5) * amount
    out = np.empty_like(img)
    for i in range(size):
        out[i] = np.roll(img[i], int(sx[i]))
    return out


def save(name, value):
    """value: 0..1 detail; stored as grey (RGB) with full alpha."""
    v = np.clip(value, 0.0, 1.0).astype(np.float32)
    img = bpy.data.images.new("WastelandGround_" + name, SIZE, SIZE, alpha=True)
    rgba = np.ones((SIZE, SIZE, 4), np.float32)
    rgba[..., 0] = rgba[..., 1] = rgba[..., 2] = v
    img.pixels.foreach_set(rgba.ravel())
    img.filepath_raw = os.path.join(TEXTURES, "WastelandGround_" + name + ".png")
    img.file_format = 'PNG'
    img.save()
    print("TEXTURE", name, round(float(v.mean()), 3), round(float(v.min()), 3), round(float(v.max()), 3))


def make_textures():
    os.makedirs(TEXTURES, exist_ok=True)
    rng = np.random.default_rng(1206)
    S = SIZE

    # Ash: soft drifts of pale and dark ash with fine grit and a few soot flecks.
    drifts = fractal(rng, S, 1.6, 2.0)
    grit = fractal(rng, S, 0.4)
    soot = fractal(rng, S, 1.0, 8.0)
    ash = 0.8 + 0.3 * (drifts - 0.5) + 0.22 * (grit - 0.5) - 0.3 * np.clip((soot - 0.68) * 5.0, 0, 1)
    save("Ash", ash)

    # Cracked earth: dried plates split by dark cracks, the plates' edges curling up a little lighter.
    f1, f2 = cells(rng, S, 46)
    edge = f2 - f1
    crack = np.clip(1.0 - edge / 3.2, 0, 1)
    rim = np.clip(1.0 - np.abs(edge - 6.0) / 4.0, 0, 1)
    plate = fractal(rng, S, 1.3, 3.0)
    small_f1, small_f2 = cells(rng, S, 260)
    small = np.clip(1.0 - (small_f2 - small_f1) / 1.6, 0, 1)
    cracked = 0.86 + 0.1 * (plate - 0.5) + 0.06 * rim - 0.55 * crack - 0.18 * small + 0.05 * (grit - 0.5)
    save("Cracked", cracked)

    # Scorch: blackened blotches and streaks blown outward, with glassy bright specks.
    blot = fractal(rng, S, 1.8, 1.5)
    streak = warp(fractal(rng, S, 1.2, 4.0), rng, 40)
    specks = (fractal(rng, S, 0.2) > 0.82).astype(np.float32)
    scorch = 0.74 + 0.36 * (blot - 0.5) - 0.28 * np.clip((streak - 0.5) * 4, 0, 1) + 0.25 * specks + 0.14 * (grit - 0.5)
    save("Scorch", scorch)

    # Rock: wavy strata bands, chips and cracks.
    yy = np.mgrid[0:S, 0:S][0].astype(np.float32)
    wob = (fractal(rng, S, 2.0, 1.0) - 0.5) * 40.0
    bands = 0.5 + 0.5 * np.sin((yy + wob) / S * 2 * math.pi * 9)
    bands2 = 0.5 + 0.5 * np.sin((yy + wob * 1.7) / S * 2 * math.pi * 23)
    rf1, rf2 = cells(rng, S, 30)
    rock_crack = np.clip(1.0 - (rf2 - rf1) / 2.0, 0, 1)
    rock = 0.8 + 0.2 * (bands - 0.5) + 0.05 * (bands2 - 0.5) + 0.08 * (fractal(rng, S, 1.1, 2.0) - 0.5) - 0.3 * rock_crack
    save("Rock", rock)

    # Sand: wind ripples, bent by drifts, with grains.
    xx = np.mgrid[0:S, 0:S][1].astype(np.float32)
    bend = (fractal(rng, S, 2.2, 1.0) - 0.5) * 60.0
    ripples = 0.5 + 0.5 * np.sin((xx + bend) / S * 2 * math.pi * 26)
    sand = 0.86 + 0.14 * (ripples - 0.5) + 0.12 * (fractal(rng, S, 0.3) - 0.5) + 0.08 * (drifts - 0.5)
    save("Sand", sand)

    # Dead grass: dry tufts (short dark-and-light streaks) on dusty soil.
    blades = warp(fractal(rng, S, 0.7, 30.0), rng, 6)
    tufts = fractal(rng, S, 1.4, 4.0)
    grass = 0.78 + 0.4 * (blades - 0.5) * np.clip(tufts * 2.0, 0.3, 1.0) + 0.16 * (drifts - 0.5)
    save("Grass", grass)


# ---------------------------------------------------------------- materials (preview colours only)

def srgb(r, g, b):
    f = lambda c: c / 12.92 if c <= 0.04045 else ((c + 0.055) / 1.055) ** 2.4
    return (f(r / 255), f(g / 255), f(b / 255))


def material(name, rgb, emit=False):
    m = bpy.data.materials.get(name) or bpy.data.materials.new(name)
    m.use_nodes = True
    p = next(n for n in m.node_tree.nodes if n.type == "BSDF_PRINCIPLED")
    p.inputs["Base Color"].default_value = (*rgb, 1.0)
    if emit:
        p.inputs["Emission Color"].default_value = (*rgb, 1.0)
        p.inputs["Emission Strength"].default_value = 3.0
    m.diffuse_color = (*rgb, 1.0)
    return m


M = {k: material(k, srgb(*c), k == "WL_Ember") for k, c in {
    "WL_Rock": (118, 112, 106), "WL_RockDark": (82, 77, 73), "WL_RockBand": (150, 128, 102), "WL_Char": (40, 36, 34),
    "WL_Concrete": (150, 146, 138), "WL_ConcreteDark": (100, 97, 92), "WL_Rust": (140, 74, 42), "WL_Metal": (96, 100, 104),
    "WL_Plank": (92, 68, 50), "WL_Bone": (214, 204, 180), "WL_Ember": (255, 120, 40), "WL_Paint": (190, 150, 60),
}.items()}


# ---------------------------------------------------------------- mesh kit

class Kit:
    """Collects faces into one bmesh; each face carries a material key."""

    def __init__(self):
        self.bm = bmesh.new()
        self.keys = []

    def k(self, key):
        if key not in self.keys:
            self.keys.append(key)
        return self.keys.index(key)

    def loft(self, rings, key_of, cap_bottom=True, cap_top=True):
        n = len(rings[0])
        verts = [[self.bm.verts.new(Vector(p)) for p in ring] for ring in rings]
        for i in range(len(rings) - 1):
            k = self.k(key_of(i))
            for j in range(n):
                f = self.bm.faces.new((verts[i][j], verts[i][(j + 1) % n], verts[i + 1][(j + 1) % n], verts[i + 1][j]))
                f.material_index = k
        if cap_bottom:
            self.bm.faces.new(list(reversed(verts[0]))).material_index = self.k(key_of(0))
        if cap_top:
            self.bm.faces.new(verts[-1]).material_index = self.k(key_of(len(rings) - 2))
        return verts

    def box(self, centre, size, key, rot_z=0.0, tilt=(0.0, 0.0)):
        """An oriented box: size (x, y, z), turned rot_z about Z then tilted (x, y) degrees."""
        ret = bmesh.ops.create_cube(self.bm, size=1.0)
        k = self.k(key)
        rz, tx, ty = math.radians(rot_z), math.radians(tilt[0]), math.radians(tilt[1])
        for v in ret["verts"]:
            p = Vector((v.co.x * size[0], v.co.y * size[1], v.co.z * size[2]))
            p.rotate(Euler((tx, ty, rz), 'XYZ'))
            v.co = p + Vector(centre)
        for f in {f for v in ret["verts"] for f in v.link_faces}:
            f.material_index = k

    def ball(self, centre, radius, key, squash=(1, 1, 1), jitter=0.0, rng=None, subdiv=1):
        ret = bmesh.ops.create_icosphere(self.bm, subdivisions=subdiv, radius=radius)
        k = self.k(key)
        for v in ret["verts"]:
            j = 1.0 + (rng.uniform(-jitter, jitter) if rng and jitter else 0.0)
            v.co = Vector((v.co.x * squash[0] * j, v.co.y * squash[1] * j, v.co.z * squash[2] * j)) + Vector(centre)
        for f in {f for v in ret["verts"] for f in v.link_faces}:
            f.material_index = k

    def tube(self, path, radii, sides, key, cap=True):
        rings = []
        for i, p in enumerate(path):
            p = Vector(p)
            t = (Vector(path[min(i + 1, len(path) - 1)]) - Vector(path[max(i - 1, 0)])).normalized()
            up = Vector((0, 0, 1)) if abs(t.z) < 0.95 else Vector((1, 0, 0))
            u = t.cross(up).normalized()
            w = t.cross(u).normalized()
            r = radii[i] if isinstance(radii, (list, tuple)) else radii
            rings.append([p + (u * math.cos(2 * math.pi * s / sides) + w * math.sin(2 * math.pi * s / sides)) * r for s in range(sides)])
        return self.loft(rings, lambda i: key, cap, cap)

    def finish(self, name):
        bmesh.ops.remove_doubles(self.bm, verts=self.bm.verts, dist=0.0005)
        bmesh.ops.recalc_face_normals(self.bm, faces=self.bm.faces)
        me = bpy.data.meshes.new(name)
        self.bm.to_mesh(me)
        self.bm.free()
        for key in self.keys:
            me.materials.append(M[key])
        for poly in me.polygons:
            poly.use_smooth = False
        ob = bpy.data.objects.new(name, me)
        scene.collection.objects.link(ob)
        return ob


def ring(radius, sides, z, rng, jitter=0.15, squash=1.0, offset=(0.0, 0.0), phase=0.0):
    out = []
    for s in range(sides):
        a = phase + 2 * math.pi * s / sides
        r = radius * (1.0 + rng.uniform(-jitter, jitter))
        out.append((offset[0] + math.cos(a) * r, offset[1] + math.sin(a) * r * squash, z))
    return out


# ---------------------------------------------------------------- rocks

def spire(name, seed, height):
    """A jagged, scorched rock spire leaning a little, blackened at the foot."""
    rng = random.Random(seed)
    kit = Kit()
    n = 7
    lean = (rng.uniform(-0.12, 0.12), rng.uniform(-0.12, 0.12))
    rings, steps = [], 7
    for i in range(steps + 1):
        t = i / steps
        r = (2.6 if seed % 2 else 2.1) * (1.0 - 0.78 * t) ** 1.1 + 0.15
        z = -0.6 + t * (height + 0.6)
        rings.append(ring(r, n, z, rng, 0.22, 0.8, (lean[0] * z, lean[1] * z), phase=seed))
    # The top breaks off ragged: a few points pushed up.
    top = rings[-1]
    rings[-1] = [(x, y, z + rng.uniform(-0.6, 0.7)) for x, y, z in top]
    bands = ["WL_Char", "WL_RockDark", "WL_Rock", "WL_RockBand", "WL_Rock", "WL_Rock", "WL_RockDark"]
    kit.loft(rings, lambda i: bands[i])
    # Broken chunks at the base.
    for _ in range(4):
        a = rng.uniform(0, 2 * math.pi)
        kit.ball((math.cos(a) * 2.8, math.sin(a) * 2.4, 0.25), rng.uniform(0.5, 0.9), rng.choice(["WL_Rock", "WL_RockDark"]), (1, 0.9, 0.6), 0.25, rng)
    return kit.finish(name)


def mesa(name, seed):
    """A flat-topped butte in strata, a slab sheared off one side and fallen against it."""
    rng = random.Random(seed)
    kit = Kit()
    rings = []
    heights = [-0.8, 1.6, 2.4, 4.4, 5.2, 7.0]
    for i, z in enumerate(heights):
        r = 7.0 - i * 0.35 + (0.4 if i % 2 else 0.0)
        rings.append(ring(r, 10, z, rng, 0.1, 0.72, phase=0.3))
    kit.loft(rings, lambda i: ["WL_Char", "WL_Rock", "WL_RockBand", "WL_RockDark", "WL_RockBand", "WL_Rock"][i])
    kit.box((7.2, -1.0, 2.0), (1.4, 5.5, 4.6), "WL_RockDark", rot_z=12, tilt=(0, -24))
    kit.box((6.0, 3.6, 0.6), (2.2, 1.8, 1.4), "WL_Rock", rot_z=40, tilt=(10, 6))
    return kit.finish(name)


def arch(name, seed):
    """A natural arch snapped by the blast: two legs and the stump of the span, the rest fallen between them."""
    rng = random.Random(seed)
    kit = Kit()
    span = 9.0
    for side in (-1, 1):
        rings = []
        for i in range(6):
            t = i / 5
            x = side * (span * 0.5 - 1.2 * t * t * (1 if side < 0 else 0.6))
            r = 2.0 - 0.6 * t
            rings.append(ring(r, 7, -0.5 + t * 8.0, rng, 0.15, 0.75, (x, 0.0), phase=side))
        kit.loft(rings, lambda i: "WL_Char" if i == 0 else ("WL_RockBand" if i == 3 else "WL_Rock"))
    # The left leg keeps a stub of the span, curling over, ending in a broken face.
    path = [(-span * 0.5 + 0.8, 0, 7.2), (-span * 0.5 + 2.4, 0, 8.6), (-0.6, 0, 9.2)]
    kit.tube(path, [1.6, 1.3, 1.2], 7, "WL_RockDark")
    # The fallen span: three blocks in a line on the ground.
    for i in range(3):
        kit.ball((-1.4 + i * 1.6, rng.uniform(-0.6, 0.6), 0.6), 1.1, rng.choice(["WL_Rock", "WL_RockDark"]), (1.3, 1, 0.75), 0.2, rng)
    return kit.finish(name)


def boulders(name, seed):
    rng = random.Random(seed)
    kit = Kit()
    for i in range(6):
        a, d = rng.uniform(0, 2 * math.pi), rng.uniform(0, 2.4)
        r = rng.uniform(0.9, 1.8)
        kit.ball((math.cos(a) * d, math.sin(a) * d, r * 0.45), r, ["WL_Rock", "WL_RockDark", "WL_RockBand"][i % 3], (1, rng.uniform(0.7, 1), 0.7), 0.25, rng)
    return kit.finish(name)


# ---------------------------------------------------------------- structures

def radio_mast(name, seed):
    """A lattice radio mast, buckled halfway and bent over, its dish fallen at its foot."""
    rng = random.Random(seed)
    kit = Kit()
    base, top, h1 = 1.6, 0.7, 9.0
    corners = [(1, 1), (-1, 1), (-1, -1), (1, -1)]
    bend = lambda z: (0.0 if z < h1 else (z - h1) ** 1.6 * 0.45, 0.0)
    def leg_point(c, z):
        w = base + (top - base) * min(z / 16.0, 1.0)
        bx, by = bend(z)
        return (c[0] * w * 0.5 + bx, c[1] * w * 0.5 + by, z - (0.0 if z < h1 else (z - h1) ** 1.5 * 0.08))
    zs = [0.0, 3.0, 6.0, 9.0, 11.0, 13.0, 14.5]
    for c in corners:
        kit.tube([leg_point(c, z) for z in zs], 0.09, 4, "WL_Rust")
    for i in range(len(zs) - 1):
        for j in range(4):
            a, b = corners[j], corners[(j + 1) % 4]
            kit.tube([leg_point(a, zs[i]), leg_point(b, zs[i + 1])], 0.05, 3, "WL_Metal")
            kit.tube([leg_point(a, zs[i + 1]), leg_point(b, zs[i + 1])], 0.05, 3, "WL_Rust")
    # A blinking-light housing at the bent top, and a red-and-white warning band (paint).
    tip = leg_point((0, 0), 14.5)
    kit.ball(tip, 0.3, "WL_Ember")
    # The fallen dish: a shallow bowl on its side.
    rings = [ring(r, 12, z, rng, 0.0, 1.0) for r, z in ((0.2, 0.0), (1.2, 0.35), (2.0, 0.8))]
    verts = kit.loft(rings, lambda i: "WL_Paint", cap_bottom=True, cap_top=False)
    rot = Matrix.Rotation(math.radians(70), 4, 'Y')
    for row in verts:
        for v in row:
            v.co = rot @ v.co + Vector((3.2, 1.8, 1.2))
    kit.tube([(3.0, 1.8, 0.4), (3.6, 1.8, 1.4)], 0.08, 4, "WL_Metal")
    # Concrete footing.
    kit.box((0, 0, 0.1), (2.4, 2.4, 0.5), "WL_Concrete")
    return kit.finish(name)


def bunker(name, seed):
    """A squat concrete bunker, one corner blown in: the roof slab cracked and tipped, rubble spilling out, soot over the slot."""
    rng = random.Random(seed)
    kit = Kit()
    L, W, H, t = 8.0, 6.0, 3.0, 0.5
    kit.box((0, W / 2 - t / 2, H / 2), (L, t, H), "WL_Concrete")               # back wall
    kit.box((-L / 2 + t / 2, 0, H / 2), (t, W, H), "WL_Concrete")               # left wall
    kit.box((-1.4, -W / 2 + t / 2, H / 2), (L - 2.8 - 2.6, t, H), "WL_Concrete")  # front wall, left part
    kit.box((-1.4, -W / 2 + t / 2 - 0.02, H * 0.72), (2.6, t + 0.06, 0.3), "WL_Char")  # soot over the firing slot
    kit.box((L / 2 - t / 2, 1.2, H * 0.35), (t, W - 2.4, H * 0.7), "WL_ConcreteDark")  # right wall, blown down to a stub
    kit.box((-1.0, 0.4, H + 0.25), (L - 2.0, W - 0.4, 0.5), "WL_ConcreteDark")  # roof, intact part
    kit.box((L / 2 - 1.4, -0.6, H - 0.9), (3.4, W - 0.8, 0.5), "WL_Concrete", rot_z=6, tilt=(8, 24))  # the tipped slab
    for i in range(9):
        kit.box((L / 2 + rng.uniform(-0.5, 2.5), rng.uniform(-W / 2, W / 2), 0.3), (rng.uniform(0.5, 1.2), rng.uniform(0.4, 1.0), rng.uniform(0.3, 0.7)),
                rng.choice(["WL_Concrete", "WL_ConcreteDark", "WL_Char"]), rot_z=rng.uniform(0, 90), tilt=(rng.uniform(-20, 20), rng.uniform(-20, 20)))
    # Bent rebar sticking out of the break.
    for i in range(5):
        y = -W / 2 + 1.0 + i * 0.9
        kit.tube([(L / 2 - 0.3, y, H - 0.2), (L / 2 + 0.5, y + 0.2, H + 0.4), (L / 2 + 0.9, y - 0.1, H + 0.2)], 0.05, 3, "WL_Rust")
    # A door, hanging open.
    kit.box((-L / 2 - 0.2, -1.2, 1.1), (0.15, 1.2, 2.2), "WL_Rust", rot_z=-35)
    return kit.finish(name)


def pylon(name, seed):
    """A power pylon, snapped at the knee and leaning, its cables hanging to the ground."""
    rng = random.Random(seed)
    kit = Kit()
    lean = math.radians(14)
    def p(x, y, z):
        return (x + math.sin(lean) * max(0.0, z - 3.0), y, z * math.cos(lean) if z > 3.0 else z)
    feet = [(-1.4, -1.0), (1.4, -1.0), (1.4, 1.0), (-1.4, 1.0)]
    for fx, fy in feet:
        kit.tube([p(fx, fy, 0), p(fx * 0.6, fy * 0.6, 3.0), p(fx * 0.25, fy * 0.25, 10.0)], 0.12, 4, "WL_Metal")
    for z0, z1 in ((0.0, 3.0), (3.0, 6.5), (6.5, 10.0)):
        for i in range(4):
            a, b = feet[i], feet[(i + 1) % 4]
            s0, s1 = 1.0 - 0.75 * z0 / 10.0, 1.0 - 0.75 * z1 / 10.0
            kit.tube([p(a[0] * s0, a[1] * s0, z0), p(b[0] * s1, b[1] * s1, z1)], 0.06, 3, "WL_Rust")
    kit.tube([p(-3.2, 0, 9.4), p(3.2, 0, 9.4)], 0.14, 4, "WL_Metal")  # cross arm
    for x in (-3.0, 3.0):
        kit.ball(p(x, 0, 9.0), 0.22, "WL_Concrete", (1, 1, 1.6))  # insulators
        top = p(x, 0, 8.7)
        kit.tube([top, (top[0] + 1.5, -2.0, top[2] * 0.55), (top[0] + 2.0, -5.5, 0.6), (top[0] + 2.2, -8.0, 0.05)], 0.05, 3, "WL_Char")
    kit.box((0, 0, 0.15), (3.6, 2.6, 0.4), "WL_Concrete")
    return kit.finish(name)


def shack(name, seed):
    """A burnt-out shack: charred posts, a half-standing wall of planks, the roof fallen in."""
    rng = random.Random(seed)
    kit = Kit()
    L, W, H = 5.0, 4.0, 2.8
    for x, y in ((-L / 2, -W / 2), (L / 2, -W / 2), (L / 2, W / 2), (-L / 2, W / 2)):
        h = H * rng.uniform(0.5, 1.0)
        kit.box((x, y, h / 2), (0.25, 0.25, h), "WL_Char", tilt=(rng.uniform(-6, 6), rng.uniform(-6, 6)))
    for i in range(9):  # the back wall's planks, burnt to ragged heights
        h = H * rng.uniform(0.3, 0.95)
        kit.box((-L / 2 + 0.3 + i * 0.55, W / 2, h / 2), (0.5, 0.12, h), rng.choice(["WL_Plank", "WL_Char", "WL_Plank"]))
    for i in range(5):  # one side wall, lower
        h = H * rng.uniform(0.15, 0.6)
        kit.box((-L / 2, -W / 2 + 0.4 + i * 0.75, h / 2), (0.12, 0.7, h), rng.choice(["WL_Plank", "WL_Char"]))
    kit.box((0.3, 0.2, 1.0), (L * 0.9, W * 0.7, 0.14), "WL_Char", rot_z=8, tilt=(18, -10))  # fallen roof
    kit.box((1.5, -1.0, 0.25), (1.0, 0.6, 0.5), "WL_Rust")  # stove
    kit.tube([(1.5, -1.0, 0.5), (1.5, -1.0, 2.4), (1.9, -0.6, 2.8)], 0.1, 5, "WL_Rust")  # flue
    kit.ball((1.5, -1.0, 0.55), 0.18, "WL_Ember")
    return kit.finish(name)


def fuel_tanks(name, seed):
    """Two fuel tanks on saddles; one burst open, its skin peeled back in petals and blackened."""
    rng = random.Random(seed)
    kit = Kit()
    for k, y in enumerate((-1.8, 1.8)):
        burst = k == 1
        path = [(-3.5, y, 1.6), (3.5 if not burst else 0.8, y, 1.6)]
        kit.tube(path, 1.3, 10, "WL_Rust" if burst else "WL_Metal")
        for x in (-2.4, 2.0):
            kit.box((x, y, 0.4), (0.5, 2.4, 0.8), "WL_Concrete")
        if burst:  # petals peeled open at the end
            for s in range(7):
                a = 2 * math.pi * s / 7
                c, sn = math.cos(a), math.sin(a)
                kit.tube([(0.8, y + c * 1.25, 1.6 + sn * 1.25), (1.8, y + c * 2.0, 1.6 + sn * 1.9), (2.2, y + c * 2.2, 1.6 + sn * 1.6)],
                         [0.3, 0.22, 0.08], 3, "WL_Char")
            kit.ball((0.6, y, 1.6), 1.05, "WL_Char", (0.3, 1, 1))
        else:
            kit.box((0.0, y, 2.95), (5.6, 0.25, 0.08), "WL_Paint")  # a faded stripe
    return kit.finish(name)


def ribcage(name, seed):
    """Bleached ribs of something huge washed up and burnt: a spine half-sunk, ribs arching out of the ash."""
    rng = random.Random(seed)
    kit = Kit()
    spine = [(x, 0.0, 0.2 + 0.25 * math.sin(x * 0.3)) for x in np.linspace(-9, 9, 10)]
    kit.tube(spine, 0.45, 6, "WL_Bone")
    for i, x in enumerate(np.linspace(-7, 7, 8)):
        size = 4.6 * (1.0 - abs(x) / 11.0)
        for side in (-1, 1):
            if rng.random() < 0.18:
                continue  # a few ribs gone
            broken = rng.random() < 0.3
            ts = np.linspace(0, 0.65 if broken else 1.0, 6)
            pts = [(x + 0.4 * math.sin(t * 2.0), side * math.sin(t * math.pi * 0.85) * size * 0.8, math.sin(t * math.pi * 0.62) * size) for t in ts]
            kit.tube(pts, [0.3 * (1.0 - 0.6 * t) for t in ts], 5, "WL_Bone")
    kit.ball((-10.5, 0, 0.8), 1.6, "WL_Bone", (1.6, 1.0, 0.8), 0.12, rng)  # the skull's crown, sunk
    kit.ball((-10.0, 0, 0.15), 1.9, "WL_Char", (1.8, 1.3, 0.2))  # scorched patch under it
    return kit.finish(name)


BUILDERS = [
    ("WastelandSpireA", lambda n: spire(n, 3, 12.0)),
    ("WastelandSpireB", lambda n: spire(n, 8, 8.0)),
    ("WastelandMesa", lambda n: mesa(n, 5)),
    ("WastelandArch", lambda n: arch(n, 7)),
    ("WastelandBoulders", lambda n: boulders(n, 11)),
    ("WastelandRadioMast", lambda n: radio_mast(n, 13)),
    ("WastelandBunker", lambda n: bunker(n, 17)),
    ("WastelandPylon", lambda n: pylon(n, 19)),
    ("WastelandShack", lambda n: shack(n, 23)),
    ("WastelandFuelTanks", lambda n: fuel_tanks(n, 29)),
    ("WastelandRibcage", lambda n: ribcage(n, 31)),
]


def make_models():
    os.makedirs(MODELS, exist_ok=True)
    built = []
    x = 0.0
    for name, make in BUILDERS:
        ob = make(name)
        for other in scene.objects:
            other.select_set(other == ob)
        bpy.context.view_layer.objects.active = ob
        with bpy.context.temp_override(selected_objects=[ob], active_object=ob):
            bpy.ops.export_scene.fbx(filepath=os.path.join(MODELS, name + ".fbx"), use_selection=True, object_types={'MESH'},
                                     apply_scale_options='FBX_SCALE_ALL', axis_forward='-Z', axis_up='Y', bake_space_transform=True,
                                     mesh_smooth_type='FACE', add_leaf_bones=False, bake_anim=False, path_mode='STRIP')
        dims = ob.dimensions.copy()
        ob.location = (x + dims.x * 0.5, 0, 0)
        x += dims.x + 4.0
        built.append(ob)
    print("WASTELAND_MODELS", [(o.name, [round(c, 1) for c in o.dimensions], len(o.data.polygons)) for o in built])


make_textures()
make_models()
os.makedirs(ART, exist_ok=True)
bpy.ops.wm.save_as_mainfile(filepath=os.path.join(ART, "WastelandKit.blend"))
print("WASTELAND_KIT_DONE")
