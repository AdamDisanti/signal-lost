# Desert revamp, Act 2 (docs/desert-revamp.md, 12-05 space rework): the Causeway Ruins. Lawson: "The track should be
# entirely replaced with natural structures or sci fi ruins i want the go cart themeing entirely removed". The circuit
# is now an ancient alien causeway: pale weathered stone with glowing glyph inlays. These replace the go-kart track's
# pieces one for one (same footprints, so the driving stays the same):
#   start gate + start lights -> DesertRuinGate + DesertGlyphLamp (three crystals hung under its cracked lintel)
#   boost pad -> DesertGlyphBooster    tabletop jump -> DesertRockTable    whoops -> DesertStoneRipples
#   kicker -> DesertTiltedSlab         tyre wall -> DesertFallenColumn     gantry -> DesertRuinArch
#   crash pillar -> DesertRuinObelisk  kerbs -> DesertRuinBlocks           grandstand -> DesertRuinColonnade
#   and new: DesertRuinWall (the raised causeway's broken parapets), DesertLavaPuddleA/B/C (Cindermaw's lava, a smooth
#   domed puddle with a crusted lip; its UV.x runs 0 at the middle to 1 at the rim for the lava shader).
#
# Run in a live Blender through the Blender MCP: exec(open(path).read(), {"__name__": "__main__", "__file__": path}),
# or headless: blender --background --factory-startup --python tools/blender/desert_ruins.py
# Units are metres, Z up, +Y the direction of travel, origin on the ground at the middle; Unity local = (x, z, y).
import bpy, bmesh, math, os, random
from mathutils import Vector, Matrix

REPO = os.environ.get("SIGNAL_LOST_REPO", r"C:\Users\Lawson\signal-lost")
_here = os.path.dirname(os.path.abspath(__file__)) if "__file__" in globals() else os.path.join(REPO, "tools", "blender")
_src = open(os.path.join(_here, "desert_scenery.py"), encoding="utf-8").read()
exec(_src.split("# ---------------------------------------------------------------- build, export, preview")[0])
_kart = open(os.path.join(_here, "desert_gokart.py"), encoding="utf-8").read()
exec(_kart[_kart.index("def beam("):_kart.index("# ---------------------------------------------------------------- the layout")])

if bpy.context.window is not None:
    scene = bpy.data.scenes.get("DesertRuins") or bpy.data.scenes.new("DesertRuins")
    bpy.context.window.scene = scene
else:
    scene = bpy.context.scene
for o in list(scene.objects):
    bpy.data.objects.remove(o, do_unlink=True)

M.update({
    "DS_RuinStone": material("DS_RuinStone", srgb(206, 186, 152), rough=0.9),
    "DS_RuinPale":  material("DS_RuinPale",  srgb(226, 212, 184), rough=0.9),
    "DS_RuinDark":  material("DS_RuinDark",  srgb(132, 112, 96), rough=0.9),
    "DS_RuinGlyph": material("DS_RuinGlyph", srgb(110, 206, 255), rough=0.3, emit=srgb(110, 206, 255)),
    "DS_Boost":     material("DS_Boost",     srgb(120, 236, 255), rough=0.3, emit=srgb(120, 236, 255)),
    "DS_Lamp":      material("DS_Lamp",      srgb(200, 200, 200), rough=0.2),
    "DS_Lava":      material("DS_Lava",      srgb(255, 110, 20), rough=0.2, emit=srgb(255, 110, 20)),
    "DS_LavaCrust": material("DS_LavaCrust", srgb(40, 26, 22), rough=0.9),
})

# ---------------------------------------------------------------- helpers
def worn_block(k, centre, size, rng, key, chip=0.06, key_top=None, rz=0.0):
    """A cut stone block with chipped, uneven top edges and a slightly swollen middle (weathered)."""
    c = Vector(centre)
    hx, hy, hz = size[0] / 2, size[1] / 2, size[2] / 2
    rot = Matrix.Rotation(math.radians(rz), 3, 'Z')
    def ring(z, inset, j):
        pts = []  # two points per side: the corner and the side's middle
        corners = [(-hx, -hy), (hx, -hy), (hx, hy), (-hx, hy)]
        for i in range(4):
            (x0, y0), (x1, y1) = corners[i], corners[(i + 1) % 4]
            for t in (0.0, 0.5):
                x, y = x0 + (x1 - x0) * t, y0 + (y1 - y0) * t
                sx = (abs(x) - inset) / max(abs(x), 1e-6) if x else 1
                sy = (abs(y) - inset) / max(abs(y), 1e-6) if y else 1
                p = Vector((x * sx + rng.uniform(-j, j), y * sy + rng.uniform(-j, j), z + rng.uniform(-j, j) * (1 if z > -hz + 1e-6 else 0)))
                pts.append(c + rot @ p)
        return pts
    rings = [ring(-hz, 0.0, 0.0), ring(-hz * 0.2, -chip * 0.3, chip * 0.4), ring(hz - chip, 0.0, chip * 0.5), ring(hz, chip, chip * 0.6)]
    k.loft(rings, lambda i: key if i < 2 else (key_top or key))

def glyph_strip(k, a, b, normal, width, rng, key="DS_RuinGlyph"):
    """A broken line of glyph marks from a to b, laid just proud of a face whose outward normal is given."""
    a, b, n = Vector(a), Vector(b), Vector(normal).normalized()
    d = b - a
    L = d.length
    d.normalize()
    s = d.cross(n).normalized()
    t = 0.0
    while t < L:
        seg = rng.uniform(0.15, 0.45) * width * 4
        e = min(L, t + seg)
        p0, p1 = a + d * t + n * 0.012, a + d * e + n * 0.012
        w = width * rng.choice((0.5, 1.0, 1.0))
        k.face([p0 - s * w / 2, p1 - s * w / 2, p1 + s * w / 2, p0 + s * w / 2], key)
        if rng.random() < 0.4:  # a little side glyph
            q = (p0 + p1) / 2
            k.face([q - s * width * 1.4 - d * w / 2, q - s * width * 1.4 + d * w / 2, q - s * w / 2 + d * w / 2, q - s * w / 2 - d * w / 2], key)
        t = e + rng.uniform(0.1, 0.3) * width * 4

def monolith(k, base, w0, d0, w1, d1, h, rng, key="DS_RuinStone", lean=(0.0, 0.0), segments=4, glyph_face=None):
    """A tapering stone pillar of stacked, slightly offset courses; glyphs down one face (+Y or -Y)."""
    base = Vector(base)
    rings = []
    for i in range(segments + 1):
        t = i / segments
        w, d = w0 + (w1 - w0) * t, d0 + (d1 - d0) * t
        c = base + Vector((lean[0] * t * h, lean[1] * t * h, t * h)) + Vector((rng.uniform(-0.04, 0.04), rng.uniform(-0.04, 0.04), 0)) * (1 if 0 < i < segments else 0)
        j = 0.03 if 0 < i < segments else 0.0
        rings.append([c + Vector((x * w / 2 + rng.uniform(-j, j), y * d / 2 + rng.uniform(-j, j), 0)) for x, y in ((-1, -1), (1, -1), (1, 1), (-1, 1))])
        if 0 < i < segments:  # a course joint: a slight inset band
            rings.append([c + Vector((x * (w / 2 - 0.05), y * (d / 2 - 0.05), 0.04)) for x, y in ((-1, -1), (1, -1), (1, 1), (-1, 1))])
            rings.append([c + Vector((x * w / 2, y * d / 2, 0.08)) for x, y in ((-1, -1), (1, -1), (1, 1), (-1, 1))])
    k.loft(rings, lambda i: "DS_RuinDark" if (i % 3 == 1 and i < len(rings) - 2) else key)
    if glyph_face:
        sy = 1 if glyph_face > 0 else -1
        top = base + Vector((lean[0] * h * 0.85, lean[1] * h * 0.85, h * 0.85))
        glyph_strip(k, base + Vector((0, sy * d0 / 2, 0.6)), top + Vector((0, sy * (d0 + (d1 - d0) * 0.85) / 2, 0)), (0, sy, 0), min(w0, w1) * 0.12, rng)

def scatter_rubble(k, centre, radius, count, rng, size=(0.25, 0.7), key="DS_RuinStone"):
    for _ in range(count):
        a = rng.uniform(0, 2 * math.pi)
        r = rng.uniform(0.2, 1.0) * radius
        s = rng.uniform(*size)
        p = Vector(centre) + Vector((math.cos(a) * r, math.sin(a) * r, s * 0.3))
        worn_block(k, p, (s, s * rng.uniform(0.6, 1.2), s * rng.uniform(0.5, 0.9)), rng, key if rng.random() < 0.7 else "DS_RuinDark", chip=s * 0.12, rz=rng.uniform(0, 90))

# ---------------------------------------------------------------- the gate and its crystals
GATE_HALF = 10.4     # pylon centres from the middle (the track is 16 m wide)
LAMP_Z = 7.2         # the crystals' tops (they hang from cradles under the lintel)
LAMP_X = (-1.5, 0.0, 1.5)

def ruin_gate(name):
    """The start gate: two tall leaning pylons with glyphs down their faces and a cracked lintel across the track, sagging
    at its break, with three stone cradles under its middle that the count-in crystals hang from."""
    rng = random.Random(11)
    k = Kit()
    for sx in (-1, 1):
        monolith(k, (sx * GATE_HALF, 0, 0), 2.4, 2.0, 1.7, 1.5, 9.0, rng, lean=(-sx * 0.025, 0.0), segments=5, glyph_face=-1)
        monolith(k, (sx * GATE_HALF, 0, 0), 2.4, 2.0, 1.7, 1.5, 0.01, rng)  # (base cap)
        worn_block(k, (sx * GATE_HALF, 0, 0.35), (3.4, 2.8, 0.7), rng, "DS_RuinDark", chip=0.15)
        scatter_rubble(k, (sx * (GATE_HALF + 1.2), 0.4, 0), 2.4, 6, rng)
    # The lintel in two halves, meeting at a crack just off-centre; the right half has dropped a little.
    for sx, drop in ((-1, 0.0), (1, 0.18)):
        x0, x1 = sx * 0.25, sx * (GATE_HALF + 1.3)
        z = 8.55 - drop
        worn_block(k, ((x0 + x1) / 2, 0, z), (abs(x1 - x0), 1.6, 1.0), rng, "DS_RuinStone", chip=0.12, rz=0)
        glyph_strip(k, (x0 + sx * 0.4, -0.81, z), (x1 - sx * 1.6, -0.81, z), (0, -1, 0), 0.14, rng)
        glyph_strip(k, (x0 + sx * 0.4, 0.81, z), (x1 - sx * 1.6, 0.81, z), (0, 1, 0), 0.14, rng)
    # Pointed capstones over the pylons, and a glyph ring standing on the lintel over the crack.
    for sx in (-1, 1):
        cx = sx * (GATE_HALF + 0.2)
        base = [Vector((cx + x * 0.85, y * 0.75, 9.05)) for x, y in ((-1, -1), (1, -1), (1, 1), (-1, 1))]
        apex = Vector((cx - sx * 0.2, 0, 10.9))
        for i in range(4):
            k.face([base[i], base[(i + 1) % 4], apex], "DS_RuinPale")
    k.loft([disc_ring('y', (0, -0.15, 10.4), 1.25, 16), disc_ring('y', (0, 0.15, 10.4), 1.25, 16)], lambda i: "DS_RuinStone", cap_bottom=False, cap_top=False)
    k.loft([disc_ring('y', (0, -0.15, 10.4), 0.95, 16), disc_ring('y', (0, 0.15, 10.4), 0.95, 16)], lambda i: "DS_RuinGlyph", cap_bottom=False, cap_top=False)
    for a in range(16):
        p0 = [Vector((math.cos(2 * math.pi * (a + t) / 16) * r, y, 10.4 + math.sin(2 * math.pi * (a + t) / 16) * r)) for t, r, y in ((0, 1.25, -0.15), (1, 1.25, -0.15), (1, 0.95, -0.15), (0, 0.95, -0.15))]
        k.face(p0, "DS_RuinStone")
        k.face([q + Vector((0, 0.3, 0)) for q in reversed(p0)], "DS_RuinStone")
    worn_block(k, (0, 0, 9.25), (1.6, 1.0, 0.5), rng, "DS_RuinDark", chip=0.06)
    # The crystal cradles: stone collars hanging under the lintel.
    for x in LAMP_X:
        worn_block(k, (x, 0, 7.75), (0.7, 0.7, 0.5), rng, "DS_RuinDark", chip=0.06)
        drum(k, 'z', (x, 0, LAMP_Z), [(0.0, 0.18), (0.25, 0.22), (0.3, 0.12)], 8, lambda i: "DS_RuinStone")
    return k.finish(name)

def glyph_lamp(name):
    """A count-in crystal: a long faceted crystal hanging point-down, origin at its top. One material (Unity tints it)."""
    k = Kit()
    rings = []
    for z, r in ((0.0, 0.05), (-0.08, 0.2), (-0.55, 0.22), (-0.85, 0.01)):
        rings.append([Vector((math.cos(2 * math.pi * s / 6 + 0.3) * r, math.sin(2 * math.pi * s / 6 + 0.3) * r, z)) for s in range(6)])
    k.loft(rings, lambda i: "DS_Lamp")
    return k.finish(name)

# ---------------------------------------------------------------- the track's features
# Lawson, 12-05 (second pass): the pads floated, the road read as a road and "the techy ramps look weird". The features
# are now natural rock, each one closed solid whose sides run 0.6 m below its origin, so the Unity installer can sink it
# into the ground and tilt it to the slope without a gap ever showing.
SKIRT = 0.6

def rock_block(k, HW, HL, cols, rows, height, key_of, rng, lips=((0.35, 0.3, "DS_RockMid"), (0.9, None, "DS_RockDark")),
               jitter=0.0):
    """A driveable lump of rock: a top grid (height(x, y) over 2HW x 2HL), its edge falling through rounded, weathered
    lips to a skirt SKIRT below the origin, closed underneath. key_of(x, y, z) picks each top face's material.
    Each lip is (outward offset, drop below the edge or None for halfway to the ground, material)."""
    grid = []
    for r in range(rows + 1):
        y = -HL + 2 * HL * r / rows
        row = []
        for c in range(cols + 1):
            x = -HW + 2 * HW * c / cols
            edge = r in (0, rows) or c in (0, cols)
            j = 0.0 if edge else jitter
            row.append(Vector((x, y, height(x, y) + rng.uniform(-j, j))))
        grid.append(row)
    for r in range(rows):
        for c in range(cols):
            q = [grid[r][c], grid[r][c + 1], grid[r + 1][c + 1], grid[r + 1][c]]
            m = sum(q, Vector()) / 4
            k.face(q, key_of(m.x, m.y, m.z))
    # The perimeter, anticlockwise from above.
    per = [(0, c) for c in range(cols)] + [(r, cols) for r in range(rows)] + [(rows, c) for c in range(cols, 0, -1)] + [(r, 0) for r in range(rows, 0, -1)]
    def outward(r, c):
        ox = -1 if c == 0 else 1 if c == cols else 0
        oy = -1 if r == 0 else 1 if r == rows else 0
        v = Vector((ox, oy, 0))
        return v.normalized() if v.length else v
    rings = [[grid[r][c] for r, c in per]]
    for off, drop, _ in lips:
        ring = []
        for (r, c), top in zip(per, rings[0]):
            o = outward(r, c) * (off + rng.uniform(-0.12, 0.12) * off)
            z = top.z - drop if drop is not None else top.z * 0.45 - 0.08
            ring.append(top + o + Vector((0, 0, z - top.z + rng.uniform(-0.05, 0.05))))
        rings.append(ring)
    last = lips[-1][0] + 0.15
    rings.append([Vector((p.x, p.y, -SKIRT)) + outward(r, c) * last for (r, c), p in zip(per, rings[0])])
    keys = [l[2] for l in lips] + ["DS_RockDark"]
    for i in range(len(rings) - 1):
        n = len(rings[i])
        for j in range(n):
            a, b = rings[i][j], rings[i][(j + 1) % n]
            k.face([a, rings[i + 1][j], rings[i + 1][(j + 1) % n], b], keys[i])
    k.face(list(reversed(rings[-1])), "DS_RockDark")

def _seg_dist(p, a, b):
    ab = b - a
    t = max(0.0, min(1.0, (p - a).dot(ab) / ab.length_squared))
    return (a + ab * t - p).length

def glyph_booster(name):
    """A boost pad as a glowing fissure: a low, dark rock shelf 6 x 5 m, barely proud of the ground, split by three
    cracks that fan forward (+Y) and glow from below (DS_Boost, flashed in Unity). The cracks are the shelf's own faces,
    sunk a little, so nothing is laid over anything (no z-fighting)."""
    rng = random.Random(21)
    k = Kit()
    HW, HL = 3.0, 2.5
    cracks = []
    for y0 in (-1.7, -0.3, 1.1):
        tip = Vector((rng.uniform(-0.15, 0.15), y0 + 1.0))
        for sx in (-1, 1):
            mid = Vector((sx * rng.uniform(0.8, 1.1), y0 + 0.45 + rng.uniform(-0.1, 0.1)))
            end = Vector((sx * rng.uniform(1.8, 2.2), y0 + rng.uniform(-0.15, 0.1)))
            cracks += [(tip, mid), (mid, end)]
    def crack(x, y):
        p = Vector((x, y))
        return min(_seg_dist(p, a, b) for a, b in cracks)
    def height(x, y):
        # High enough that the ground's bumps never show through its cracks (they did, sand-orange, at 0.1: 12-05).
        dome = 0.07 + 0.12 * (1 - (x / HW) ** 2) * (1 - (y / HL) ** 2)
        return dome - (0.03 if crack(x, y) < 0.16 else 0.0)
    def key_of(x, y, z):
        if crack(x, y) < 0.17:
            return "DS_Boost"
        return "DS_RockMid" if (math.sin(x * 1.7 + y * 0.6) + math.sin(y * 2.3)) > 1.1 else "DS_RockDark"
    rock_block(k, HW, HL, 30, 25, height, key_of, rng, lips=((0.3, 0.16, "DS_RockDark"), (0.6, 0.4, "DS_RockDark")), jitter=0.006)
    return k.finish(name)

def rock_table(name):
    """The tabletop jump as a natural sandstone table: 15 m across, 17 m along, a deck 1.2 m up with long ramps at both
    ends, weathered strata round its sides and boulders at its shoulders. Drivable both ways."""
    rng = random.Random(31)
    k = Kit()
    H, HW, HL = 1.2, 7.5, 8.5
    def height(x, y):
        a = abs(y)
        if a < HL - 4.8:
            z = H + 0.04 * math.cos(y / (HL - 4.8) * math.pi / 2)
        else:
            t = (HL - a) / 4.8           # 0 at the foot, 1 at the deck
            z = H * (3 * t * t - 2 * t * t * t) - 0.05
        return z * (1 - 0.05 * (x / HW) ** 2)
    def key_of(x, y, z):
        if z > H - 0.02:
            return "DS_RockBand" if math.sin(y * 1.1 + x * 0.15) > 0.55 else "DS_RockLight"
        return "DS_RockLight" if math.sin(z * 9.0) > -0.3 else "DS_RockMid"
    rock_block(k, HW, HL, 10, 24, height, key_of, rng, lips=((0.45, 0.35, "DS_RockMid"), (1.0, None, "DS_RockDark")), jitter=0.015)
    for sx in (-1, 1):
        for y in (-3.0, 2.5):
            k.ball((sx * (HW + 1.2), y + rng.uniform(-1, 1), 0.3), rng.uniform(0.6, 0.9), "DS_RockMid", subdiv=1, squash=(1.2, 1.0, 0.7), jitter=0.12, rng=rng)
    return k.finish(name)

def stone_ripples(name):
    """The whoops as wind-carved stone: four smooth humps of banded sandstone right across the way (15.2 x 16 m)."""
    rng = random.Random(33)
    k = Kit()
    HW, HL = 7.6, 8.0
    def height(x, y):
        z = 0.55 * max(0.0, math.sin((y + HL) / (2 * HL) * 4 * math.pi - math.pi / 2) * 0.5 + 0.5) ** 1.3
        return z * (1 - 0.15 * abs(x / HW)) - 0.04
    key_of = lambda x, y, z: "DS_RockBand" if z > 0.34 else "DS_RockLight"
    rock_block(k, HW, HL, 10, 40, height, key_of, rng, lips=((0.3, 0.2, "DS_RockMid"), (0.7, None, "DS_RockDark")), jitter=0.01)
    return k.finish(name)

def tilted_slab(name):
    """The kicker as a tilted rock outcrop: a bed of sandstone strata pushed up out of the ground, 6.6 wide and 6.4 long,
    rising from below the ground to 1.4 m at its far end, where it breaks off in a weathered step. Its top shows the
    strata as bands across it; rubble lies under the raised edge."""
    rng = random.Random(41)
    k = Kit()
    HW, HL, H = 3.3, 3.2, 1.4
    def height(x, y):
        t = (y + HL) / (2 * HL)
        return -0.06 + (H + 0.06) * (t * 0.85 + 0.15 * t * t) - 0.05 * (x / HW) ** 2
    def key_of(x, y, z):
        band = math.floor((y + HL + 0.25 * math.sin(x * 1.3)) / 0.9)
        return ("DS_RockLight", "DS_RockBand", "DS_RockLight", "DS_RockMid")[band % 4]
    rock_block(k, HW, HL, 8, 12, height, key_of, rng, lips=((0.3, 0.35, "DS_RockMid"), (0.75, None, "DS_RockDark")), jitter=0.012)
    for _ in range(6):
        k.ball((rng.uniform(-HW, HW), HL + rng.uniform(0.9, 2.0), 0.1), rng.uniform(0.25, 0.5), "DS_RockMid", subdiv=1, squash=(1.2, 1.0, 0.7), jitter=0.15, rng=rng)
    return k.finish(name)

def fallen_column(name):
    """A chicane wall: a toppled fluted column lying across the road, 6.6 m long, its broken end (+X) towards the gap and
    its square base at -X; about 1.4 m high."""
    rng = random.Random(51)
    k = Kit()
    R = 0.72
    sides = 12
    pts = []
    for x in (-2.9, -1.2, 0.5, 2.2, 3.1):
        r = R * (1.0 - 0.04 * (x + 2.9) / 6)
        ring = []
        for s in range(sides):
            a = 2 * math.pi * s / sides
            rr = r * (0.93 if s % 2 else 1.0) + (rng.uniform(-0.05, 0.03) if x > 2.5 else 0)
            ring.append(Vector((x + (rng.uniform(-0.25, 0.2) if x > 2.5 else 0), math.cos(a) * rr, R + math.sin(a) * rr - 0.06)))
        pts.append(ring)
    k.loft(pts, lambda i: "DS_RuinDark" if i == 1 else "DS_RuinStone")
    # Drum joints, glyph rings, the base block and chunks broken off the end.
    worn_block(k, (-3.0, 0, 0.8), (0.7, 1.9, 1.6), rng, "DS_RuinStone", chip=0.12)
    for x in (-1.2, 0.5):
        k.loft([disc_ring('x', (x - 0.03, 0, R - 0.06), R * 1.02, 12), disc_ring('x', (x + 0.03, 0, R - 0.06), R * 1.02, 12)], lambda i: "DS_RuinGlyph", cap_bottom=False, cap_top=False)
    scatter_rubble(k, (3.4, 0, 0), 0.9, 4, rng, size=(0.25, 0.5))
    return k.finish(name)

def ruin_arch(name):
    """The gantry's place: a broken ring arch over the road, 21 m wide: a ring of wedge stones on two legs, its keystone
    and two of its stones fallen (they lie at its foot), glyphs round its inner face."""
    rng = random.Random(61)
    k = Kit()
    R0, R1, D = 9.4, 10.9, 1.6
    n = 15
    for i in range(n):
        if i in (7, 8):
            continue  # the fallen ones
        a0, a1 = math.pi * i / n, math.pi * (i + 1) / n - 0.012
        sag = 0.12 if i > 8 else 0.0
        rings = []
        for y in (-D / 2, D / 2):
            ring = [Vector((math.cos(a0) * R0, y, 1.2 + math.sin(a0) * R0 - sag)), Vector((math.cos(a1) * R0, y, 1.2 + math.sin(a1) * R0 - sag)),
                    Vector((math.cos(a1) * R1, y, 1.2 + math.sin(a1) * R1 - sag)), Vector((math.cos(a0) * R1, y, 1.2 + math.sin(a0) * R1 - sag))]
            rings.append(ring)
        k.loft(rings, lambda j: "DS_RuinStone" if i % 3 else "DS_RuinPale")
        if i % 2 == 0:
            am = (a0 + a1) / 2
            p = Vector((math.cos(am) * (R0 - 0.01), 0, 1.2 + math.sin(am) * (R0 - 0.01) - sag))
            k.ball(p, 0.16, "DS_RuinGlyph", subdiv=0, squash=(1, 3, 1))
    for sx in (-1, 1):
        worn_block(k, (sx * (R0 + R1) / 2, 0, 0.6), (R1 - R0 + 0.5, D + 0.4, 1.2), rng, "DS_RuinDark", chip=0.1)
    # The fallen stones, cracked on the ground at the arch's foot (off the road).
    for x, y in ((10.6, 2.4), (-11.0, -2.2), (11.5, -1.6)):
        worn_block(k, (x, y, 0.35), (1.4, 1.5, 0.75), rng, "DS_RuinStone", chip=0.12, rz=rng.uniform(0, 60))
    return k.finish(name)

def ruin_obelisk(name):
    """An obelisk: 7 m of tapering stone with glyphs down two faces, cracked part-way, on a stepped plinth."""
    rng = random.Random(71)
    k = Kit()
    worn_block(k, (0, 0, 0.3), (2.8, 2.8, 0.6), rng, "DS_RuinDark", chip=0.1)
    monolith(k, (0, 0, 0.55), 1.7, 1.7, 0.9, 0.9, 6.0, rng, lean=(0.015, 0.0), segments=4, glyph_face=-1)
    glyph_strip(k, (0, 0.86, 1.2), (0.06, 0.6, 5.4), (0, 1, 0), 0.12, rng)
    tip = [Vector((0.09 + x * 0.45, y * 0.45, 6.55)) for x, y in ((-1, -1), (1, -1), (1, 1), (-1, 1))]
    apex = Vector((0.12, 0, 7.3))
    for i in range(4):
        k.face([tip[i], tip[(i + 1) % 4], apex], "DS_RuinPale")
    scatter_rubble(k, (0.4, 0.6, 0), 2.0, 4, rng)
    return k.finish(name)

def ruin_blocks(name):
    """Kerb rubble: two or three cut blocks half sunk on a bend's inside, 2 m along."""
    rng = random.Random(81)
    k = Kit()
    worn_block(k, (0, -0.45, 0.2), (1.1, 0.9, 0.6), rng, "DS_RuinStone", chip=0.08, rz=4)
    worn_block(k, (0.15, 0.55, 0.15), (0.9, 0.8, 0.45), rng, "DS_RuinDark", chip=0.08, rz=-7)
    k.face([Vector((-0.4, -0.88, 0.505)), Vector((0.3, -0.88, 0.505)), Vector((0.3, -0.82, 0.505)), Vector((-0.4, -0.82, 0.505))], "DS_RuinGlyph")
    return k.finish(name)

def ruin_wall(name):
    """A broken causeway parapet, 6 m along +Y and 0.8 m thick: courses of blocks, its top ragged, a glyph band."""
    rng = random.Random(91)
    k = Kit()
    y = -3.0
    while y < 3.0:
        L = rng.uniform(0.9, 1.5)
        L = min(L, 3.0 - y)
        h = rng.uniform(0.6, 1.3) if rng.random() < 0.8 else rng.uniform(0.25, 0.4)
        worn_block(k, (0, y + L / 2, h / 2 - 0.1), (0.8, L - 0.04, h + 0.2), rng, "DS_RuinStone" if rng.random() < 0.75 else "DS_RuinPale", chip=0.07)
        if h > 0.6:
            k.face([Vector((-0.41, y + 0.1, 0.35)), Vector((-0.41, y + L - 0.1, 0.35)), Vector((-0.41, y + L - 0.1, 0.43)), Vector((-0.41, y + 0.1, 0.43))], "DS_RuinGlyph")
        y += L
    scatter_rubble(k, (0.9, 0, 0), 1.5, 3, rng, size=(0.2, 0.45))
    return k.finish(name)

def ruin_colonnade(name):
    """The grandstand's place: a ruined colonnade 18 m long on a stepped platform: six columns (two broken off), a
    surviving stretch of architrave over three of them, fallen drums."""
    rng = random.Random(101)
    k = Kit()
    for i, (w, h) in enumerate(((20.0, 0.5), (18.6, 1.0), (17.4, 1.4))):
        worn_block(k, (0, 0, h - 0.25), (w, 5.2 - i * 0.8, 0.5), rng, "DS_RuinDark" if i == 0 else "DS_RuinStone", chip=0.1)
    heights = (6.0, 6.0, 6.0, 3.1, 6.0, 1.8)
    for i, h in enumerate(heights):
        x = -7.5 + i * 3.0
        sides = 12
        rings = [[Vector((x + math.cos(2 * math.pi * s / sides) * r * (0.92 if s % 2 else 1), math.sin(2 * math.pi * s / sides) * r * (0.92 if s % 2 else 1), z)) for s in range(sides)]
                 for z, r in ((1.4, 0.62), (1.6, 0.5), (1.4 + h * 0.5, 0.48), (1.4 + h, 0.44))]
        k.loft(rings, lambda j: "DS_RuinDark" if j == 0 else "DS_RuinStone")
        if h > 5:
            worn_block(k, (x, 0, 1.4 + h + 0.2), (1.3, 1.3, 0.4), rng, "DS_RuinPale", chip=0.06)
    worn_block(k, (-4.5, 0, 7.95), (8.2, 1.2, 0.9), rng, "DS_RuinStone", chip=0.1)
    glyph_strip(k, (-8.2, -0.61, 7.95), (-0.9, -0.61, 7.95), (0, -1, 0), 0.14, rng)
    for x, y in ((3.2, -3.4), (5.8, 3.0), (9.5, -2.0)):
        k.tube([(x - 0.7, y, 0.45), (x + 0.7, y + 0.3, 0.45)], [0.45, 0.43], 10, "DS_RuinStone")
    return k.finish(name)

# ---------------------------------------------------------------- lava puddles
def lava_puddle(name, seed):
    """A puddle of lava about 2 m across (radius ~1, scaled in Unity): an organic blob outline, the molten middle domed
    a little (a meniscus) and rolling down to a dark crusted lip that sits on the ground. UV.x is 0 at the middle and
    1 at the rim, for the lava shader's cooling edge; UV.y is round the rim."""
    rng = random.Random(seed)
    sides = 40
    k = Kit()
    harmonics = [(rng.uniform(0.06, 0.13), 2, rng.uniform(0, 6.3)), (rng.uniform(0.05, 0.1), 3, rng.uniform(0, 6.3)), (rng.uniform(0.02, 0.05), 5, rng.uniform(0, 6.3)), (rng.uniform(0.01, 0.03), 9, rng.uniform(0, 6.3))]
    def radius(a):
        return 1.0 + sum(amp * math.sin(n * a + ph) for amp, n, ph in harmonics)
    # (fraction of the radius, height) from the middle out: the dome, the meniscus edge, the crust lip, the ground.
    prof = [(0.0, 0.07), (0.3, 0.068), (0.55, 0.062), (0.75, 0.054), (0.88, 0.044), (0.95, 0.03), (1.0, 0.018), (1.06, 0.02), (1.12, 0.0)]
    verts = []
    bm = k.bm
    uv_of = {}
    for r_i, (f, z) in enumerate(prof):
        ring = []
        for s in range(sides if f > 0 else 1):
            a = 2 * math.pi * s / sides
            R = radius(a) * f
            v = bm.verts.new((math.cos(a) * R, math.sin(a) * R, z))
            uv_of[v] = (min(1.0, f), s / sides)
            ring.append(v)
        verts.append(ring)
    lava, crust = k.mat_index("DS_Lava"), k.mat_index("DS_LavaCrust")
    for s in range(sides):
        f = bm.faces.new((verts[0][0], verts[1][s], verts[1][(s + 1) % sides]))
        f.material_index = lava
    for r in range(1, len(verts) - 1):
        for s in range(sides):
            f = bm.faces.new((verts[r][s], verts[r + 1][s], verts[r + 1][(s + 1) % sides], verts[r][(s + 1) % sides]))
            f.material_index = crust if r >= 6 else lava
    uv = bm.loops.layers.uv.new("UVMap")
    for f in bm.faces:
        for loop in f.loops:
            loop[uv].uv = uv_of[loop.vert]
    return k.finish(name)

# ---------------------------------------------------------------- the lair (12-05, second pass)
# The smoke pictures still showed go-kart leftovers round Cindermaw's tunnel: a riveted culvert with a chequered band, a
# yellow chevron warning sign on the hill, and a chequered banner under the gully's sandstone arch. These replace them.

M.setdefault("DS_Ember", material("DS_Ember", srgb(255, 90, 30), rough=0.3, emit=srgb(255, 90, 30)))
M.setdefault("DS_White", material("DS_White", srgb(236, 232, 222), rough=0.5))
M.setdefault("DS_Rust", material("DS_Rust", srgb(150, 78, 44)))

_speed = open(os.path.join(_here, "desert_speedway.py"), encoding="utf-8").read()

def _slice(src, start, end):
    return src[src.index(start):src.index(end)]

# The hill and the arch keep their shapes (same seeds, so the same rock), minus the sign and the banner.
_hill = _slice(_speed, "def tunnel_hill(", "def shield_pad(")
_hill = _hill[:_hill.index("    cylinder(k, (6.4, 5.0, 0.0)")] + "    return k.finish(name)\n"
_arch = _slice(_speed, "def rock_arch(", "def track_gantry(")
_arch = _arch[:_arch.index("    # The banner on two chains.")] + "    return k.finish(name)\n"
exec(_hill.replace("def tunnel_hill(", "def lair_hill("))
exec(_arch.replace("def rock_arch(", "def sand_arch("))

def ruin_portal(name, seed=7):
    """The mouth Cindermaw tears out of, as a sunken ruin: the same passage as the old culvert (6 m across inside, its
    arch centred 1.4 m up, 6 m deep along Y, opening to +Y) but built of fitted stone voussoirs with a glowing glyph band
    round the opening, a cracked keystone, and fallen blocks at its feet."""
    rng = random.Random(seed)
    k = Kit()
    R, D, n = 3.0, 6.0, 11
    T = 0.7                                      # the voussoirs' depth into the arch
    def arc(r, i):
        a = math.pi * i / n
        return math.cos(a) * r, math.sin(a) * r + 1.4
    # The passage: stone outside, dark worn stone inside, a voussoir per segment at the front.
    for i in range(n):
        (ox0, oz0), (ox1, oz1) = arc(R + T, i), arc(R + T, i + 1)
        (ix0, iz0), (ix1, iz1) = arc(R, i), arc(R, i + 1)
        for y0, y1 in ((-D / 2, 0.0), (0.0, D / 2)):
            k.face([Vector((ox0, y0, oz0)), Vector((ox1, y0, oz1)), Vector((ox1, y1, oz1)), Vector((ox0, y1, oz0))], "DS_RuinStone")
            k.face([Vector((ix0, y0, iz0)), Vector((ix0, y1, iz0)), Vector((ix1, y1, iz1)), Vector((ix1, y0, iz1))], "DS_RuinDark")
        for y in (-D / 2, D / 2):
            face = [Vector((ox0, y, oz0)), Vector((ix0, y, iz0)), Vector((ix1, y, iz1)), Vector((ox1, y, oz1))]
            k.face(face if y > 0 else list(reversed(face)), "DS_RuinPale" if i % 2 == 0 else "DS_RuinStone")
    # Straight jambs down into the sand.
    for s in (-1, 1):
        box(k, (s * (R + T / 2), 0, 0.65), (T, D, 2.0), "DS_RuinStone")
    # A frame of proud voussoirs on the face, each a little askew, the keystone cracked and slipped.
    for i in range(n):
        a = math.pi * (i + 0.5) / n
        r = R + T + 0.35
        x, z = math.cos(a) * r, math.sin(a) * r + 1.4
        drop = -0.18 if i == n // 2 else 0.0
        box(k, (x, D / 2 + 0.2, z + drop), (0.85, 0.5, 0.7), "DS_RuinPale" if i % 2 else "DS_RuinStone",
            ry=-math.degrees(a) + 90 + rng.uniform(-4, 4))
    # The glyph band just inside the opening, broken where stones have fallen.
    for i in range(n):
        if i in (2, 7):
            continue
        (x0, z0), (x1, z1) = arc(R - 0.02, i + 0.15), arc(R - 0.02, i + 0.85)
        mx, mz = (x0 + x1) / 2, (z0 + z1) / 2
        ang = math.degrees(math.atan2(z1 - z0, x1 - x0))
        box(k, (mx, D / 2 - 0.25, mz), (math.hypot(x1 - x0, z1 - z0), 0.3, 0.06), "DS_RuinGlyph", ry=-ang)
    # Two squat pylons flanking it, glyph-cut, and fallen blocks.
    for s in (-1, 1):
        box(k, (s * (R + 1.9), D / 2 - 0.4, 1.6), (1.3, 1.3, 3.4), "DS_RuinStone", rz=rng.uniform(-6, 6))
        box(k, (s * (R + 1.9), D / 2 + 0.27, 2.2), (0.18, 0.04, 1.6), "DS_RuinGlyph")
        box(k, (s * (R + 1.9), D / 2 - 0.4, 3.45), (1.5, 1.5, 0.3), "DS_RuinPale")
        for _ in range(2):
            box(k, (s * rng.uniform(3.6, 5.2), D / 2 + rng.uniform(0.6, 1.8), 0.25), (rng.uniform(0.7, 1.1), rng.uniform(0.5, 0.8), 0.5),
                "DS_RuinStone", rz=rng.uniform(0, 90), ry=rng.uniform(-10, 10))
    return k.finish(name)

BUILDERS = [
    ("DesertRuinGate", ruin_gate),
    ("DesertGlyphLamp", glyph_lamp),
    ("DesertGlyphBooster", glyph_booster),
    ("DesertRockTable", rock_table),
    ("DesertStoneRipples", stone_ripples),
    ("DesertTiltedSlab", tilted_slab),
    ("DesertFallenColumn", fallen_column),
    ("DesertRuinArch", ruin_arch),
    ("DesertRuinObelisk", ruin_obelisk),
    ("DesertRuinBlocks", ruin_blocks),
    ("DesertRuinWall", ruin_wall),
    ("DesertRuinColonnade", ruin_colonnade),
    ("DesertLavaPuddleA", lambda n: lava_puddle(n, 1)),
    ("DesertLavaPuddleB", lambda n: lava_puddle(n, 2)),
    ("DesertLavaPuddleC", lambda n: lava_puddle(n, 3)),
    ("DesertRuinPortal", ruin_portal),
    ("DesertLairHill", lambda n: lair_hill(n, 67)),
    ("DesertSandArch", lambda n: sand_arch(n, 53)),
]

os.makedirs(MODELS, exist_ok=True)
os.makedirs(ART, exist_ok=True)
wanted = {s.strip() for s in os.environ.get("DESERT_RUINS_ONLY", "").split(",") if s.strip()}
export = os.environ.get("DESERT_RUINS_EXPORT", "1") != "0"
built = []
x = 0.0
for name, make in BUILDERS:
    ob = make(name)
    dims = ob.dimensions.copy()
    ob.location = (x + dims.x * 0.5, 0.0, 0)
    x += dims.x + 3.0
    built.append(ob)
    if not export or (wanted and name not in wanted):
        continue
    saved = ob.location.copy()
    ob.location = (0, 0, 0)
    for other in scene.objects:
        other.select_set(other == ob)
    with bpy.context.temp_override(selected_objects=[ob], active_object=ob):
        bpy.ops.export_scene.fbx(filepath=os.path.join(MODELS, name + ".fbx"), use_selection=True, object_types={'MESH'},
                                 apply_scale_options='FBX_SCALE_ALL', axis_forward='-Z', axis_up='Y', bake_space_transform=True,
                                 mesh_smooth_type='FACE', add_leaf_bones=False, bake_anim=False, path_mode='STRIP')
    ob.location = saved

if export:
    bpy.ops.wm.save_as_mainfile(filepath=os.path.join(ART, "DesertRuins.blend"), copy=True)
print("DESERT_RUINS", [(o.name, [round(c, 2) for c in o.dimensions], sum(len(p.vertices) - 2 for p in o.data.polygons)) for o in built])
