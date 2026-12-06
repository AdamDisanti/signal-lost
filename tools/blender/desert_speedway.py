# Desert revamp, Act 2 (docs/desert-revamp.md): the Dustbowl Speedway's props, low poly and flat shaded.
# Run headless: blender --background --factory-startup --python tools/blender/desert_speedway.py
# (or in a live Blender through the Blender MCP: exec(open(path).read())). It reuses desert_scenery.py's kit and materials
# (everything above that file's "build, export, preview" line), builds into its own scene "DesertSpeedway" and exports
# one FBX per prop next to the other desert scenery. Units are metres, Z up, +Y is each prop's front; each prop's origin
# is the middle of its footprint at ground level unless its docstring says otherwise.
import bpy, bmesh, math, os, random
from mathutils import Vector, Matrix

REPO = os.environ.get("SIGNAL_LOST_REPO", r"C:\Users\Lawson\signal-lost")
_here = os.path.dirname(os.path.abspath(__file__)) if "__file__" in globals() else os.path.join(REPO, "tools", "blender")
_src = open(os.path.join(_here, "desert_scenery.py"), encoding="utf-8").read()
exec(_src.split("# ---------------------------------------------------------------- build, export, preview")[0])

if bpy.context.window is not None:
    scene = bpy.data.scenes.get("DesertSpeedway") or bpy.data.scenes.new("DesertSpeedway")
    bpy.context.window.scene = scene
else:
    scene = bpy.context.scene  # headless: the startup scene is ours alone
for o in list(scene.objects):
    bpy.data.objects.remove(o, do_unlink=True)

M.update({
    "DS_Hull":     material("DS_Hull",     srgb(150, 156, 160), rough=0.6),
    "DS_HullDark": material("DS_HullDark", srgb(84, 88, 94), rough=0.6),
    "DS_Rust":     material("DS_Rust",     srgb(150, 78, 44)),
    "DS_Red":      material("DS_Red",      srgb(206, 52, 40), rough=0.5),
    "DS_White":    material("DS_White",    srgb(236, 232, 222), rough=0.5),
    "DS_Black":    material("DS_Black",    srgb(30, 30, 32), rough=0.5),
    "DS_Tyre":     material("DS_Tyre",     srgb(40, 38, 38), rough=0.9),
    "DS_Chrome":   material("DS_Chrome",   srgb(200, 204, 210), rough=0.25),
    "DS_Yellow":   material("DS_Yellow",   srgb(240, 196, 40), rough=0.5),
    "DS_Lamp":     material("DS_Lamp",     srgb(60, 20, 18), rough=0.2),
    "DS_Canvas":   material("DS_Canvas",   srgb(214, 120, 60)),
    "DS_Teal":     material("DS_Teal",     srgb(52, 150, 150), rough=0.5),
    # The circuit's features and Cindermaw's lava (12-05).
    "DS_TrackDirt": material("DS_TrackDirt", srgb(150, 118, 92)),
    "DS_Boost":    material("DS_Boost",    srgb(255, 150, 40), rough=0.3, emit=srgb(255, 150, 40)),
    "DS_Lava":     material("DS_Lava",     srgb(255, 110, 20), rough=0.3, emit=srgb(255, 110, 20)),
    "DS_LavaCrust": material("DS_LavaCrust", srgb(40, 26, 22), rough=0.9),
    "DS_ShieldGlow": material("DS_ShieldGlow", srgb(90, 230, 255), rough=0.3, emit=srgb(90, 230, 255)),
    "DS_Ember":    material("DS_Ember",    srgb(255, 90, 30), rough=0.3, emit=srgb(255, 90, 30)),
})

def box(k, centre, size, key, rz=0.0, rx=0.0, ry=0.0):
    """An axis box of the given size (x, y, z), turned by rz/rx/ry degrees about its centre."""
    ret = bmesh.ops.create_cube(k.bm, size=1.0)
    m = Matrix.Translation(Vector(centre)) @ Matrix.Rotation(math.radians(rz), 4, 'Z') @ Matrix.Rotation(math.radians(rx), 4, 'X') \
        @ Matrix.Rotation(math.radians(ry), 4, 'Y') @ Matrix.Diagonal((size[0], size[1], size[2], 1.0))
    bmesh.ops.transform(k.bm, matrix=m, verts=ret["verts"])
    idx = k.mat_index(key)
    for f in {f for v in ret["verts"] for f in v.link_faces}:
        f.material_index = idx

def cylinder(k, a, b, radius, sides, key, cap=True):
    k.tube([a, b], [radius, radius], sides, key, cap=cap)

# The Pit Crew Tryout's go-kart, its engine and the impact wrench moved to desert_gokart.py (11-28).

# ---------------------------------------------------------------- the track
def start_lights(name, seed):
    """The start lights: a hull-plate panel hung on two chains, with three hooded lamp sockets across its front (+Y).
    Origin at the top of its chains (hang it under the start gate's beam); lamps (DesertStartLamp) go at
    x -0.8 / 0 / 0.8, y 0.16, z -1.35."""
    k = Kit()
    box(k, (0, 0, -1.35), (2.6, 0.24, 0.8), "DS_Black")
    box(k, (0, 0, -0.93), (2.7, 0.3, 0.06), "DS_HullDark")
    for x in (-0.8, 0.0, 0.8):
        box(k, (x, 0.2, -1.08), (0.6, 0.3, 0.05), "DS_HullDark", rx=-15)
        for s in (-1, 1):
            box(k, (x + s * 0.3, 0.2, -1.32), (0.04, 0.3, 0.5), "DS_HullDark")
    for x in (-1.1, 1.1):
        for i in range(5):
            box(k, (x, 0, -0.1 - i * 0.18), (0.05, 0.05, 0.15), "DS_Chrome", rz=90 * (i % 2))
    box(k, (0, -0.13, -1.35), (2.4, 0.02, 0.6), "DS_Rust")
    return k.finish(name)

def start_lamp(name, seed):
    """One lamp lens: a shallow dome facing +Y, 0.46 m across; origin at its back. Unity tints it red/green."""
    rng = random.Random(seed)
    k = Kit()
    rings = []
    for i, (yy, rr) in enumerate([(0.0, 0.23), (0.05, 0.22), (0.1, 0.17), (0.13, 0.08), (0.14, 0.01)]):
        rings.append([Vector((math.cos(2 * math.pi * s / 12) * rr, yy, math.sin(2 * math.pi * s / 12) * rr)) for s in range(12)])
    k.loft(rings, lambda i: "DS_Lamp")
    return k.finish(name)

def flag_tower(name, seed):
    """The flag tower: four rusty girder legs with cross bracing, a ladder up the back (-Y), a hull-plate booth on a
    platform 5 m up (its floor is at z 5.0, open towards +Y), a striped awning and a chequered flag on a pole."""
    rng = random.Random(seed)
    k = Kit()
    h = 5.0
    for x in (-1.2, 1.2):
        for y in (-1.2, 1.2):
            cylinder(k, (x * 1.15, y * 1.15, -0.3), (x, y, h), 0.09, 6, "DS_Rust")
    for z0, z1 in ((0.2, 2.5), (2.5, 4.8)):
        for s in (-1, 1):
            cylinder(k, (-1.15 * (1 - z0 / 40), s * 1.2, z0), (1.15, s * 1.2, z1), 0.04, 4, "DS_HullDark")
            cylinder(k, (s * 1.2, -1.15, z0), (s * 1.2, 1.15, z1), 0.04, 4, "DS_HullDark")
    # Ladder up the back.
    for x in (-0.3, 0.3):
        cylinder(k, (x, -1.45, 0.0), (x, -1.3, h + 1.0), 0.03, 4, "DS_Chrome")
    for i in range(16):
        z = 0.3 + i * 0.32
        cylinder(k, (-0.3, -1.45 + 0.15 * z / (h + 1), z), (0.3, -1.45 + 0.15 * z / (h + 1), z), 0.025, 4, "DS_Chrome")
    # Platform and booth.
    box(k, (0, 0, h - 0.1), (3.2, 3.2, 0.2), "DS_HullDark")
    box(k, (0, -1.5, h + 1.0), (3.0, 0.1, 2.0), "DS_Hull")
    for s in (-1, 1):
        box(k, (s * 1.5, -0.4, h + 1.0), (0.1, 2.2, 2.0), "DS_Hull", rz=s * 2)
        box(k, (s * 1.5, 1.2, h + 0.5), (0.1, 0.6, 1.0), "DS_Rust")
    box(k, (0, 0.6, h + 0.5), (3.0, 0.08, 1.0), "DS_Hull")  # waist-high front rail plate
    for i in range(6):
        box(k, (-1.25 + i * 0.5, 0.0, h + 2.15), (0.5, 3.6, 0.06), "DS_Red" if i % 2 == 0 else "DS_White", rx=8)
    # The flag.
    cylinder(k, (1.4, -1.4, h + 2.0), (1.4, -1.4, h + 4.0), 0.035, 5, "DS_Chrome")
    for c in range(4):
        for r in range(3):
            box(k, (1.4, -1.4 + 0.12 + c * 0.25, h + 3.85 - r * 0.25), (0.02, 0.25, 0.25), "DS_Black" if (c + r) % 2 == 0 else "DS_White",
                rx=rng.uniform(-6, 6))
    return k.finish(name)

def grandstand(name, seed):
    """A ramshackle grandstand of hull plates: four stepped rows of benches facing +Y, 14 m wide, on rusty posts,
    with a lopsided roof and a hand-painted sign."""
    rng = random.Random(seed)
    k = Kit()
    W = 14.0
    for row in range(4):
        y = -row * 1.1
        z = 0.5 + row * 0.75
        box(k, (0, y, z - 0.2), (W, 1.1, 0.12), "DS_Hull" if row % 2 == 0 else "DS_HullDark", rx=rng.uniform(-1.5, 1.5))
        box(k, (0, y + 0.3, z + 0.12), (W - 0.4, 0.4, 0.08), "DS_Rust")
        for x in range(-6, 7, 3):
            box(k, (x, y, (z - 0.25) / 2 - 0.1), (0.2, 0.2, z - 0.05), "DS_Rust")
    # Back wall and side plates.
    box(k, (0, -3.9, 2.2), (W, 0.12, 4.4), "DS_HullDark", rx=-2)
    for s in (-1, 1):
        box(k, (s * W / 2, -1.6, 1.5), (0.12, 4.8, 3.0), "DS_Hull", rz=s * 2)
    # Roof on four posts, sagging one way.
    for x in (-6.5, 6.5):
        cylinder(k, (x, -3.6, 0.0), (x, -3.6, 5.4), 0.1, 6, "DS_HullDark")
        cylinder(k, (x, 0.6, 0.0), (x, 0.6, 4.6 + (0.3 if x > 0 else -0.2)), 0.1, 6, "DS_HullDark")
    for i in range(5):
        box(k, (-5.6 + i * 2.8, -1.5, 5.1 - i * 0.05), (2.9, 5.0, 0.07), "DS_Canvas" if i % 2 == 0 else "DS_Hull", rx=-9, ry=rng.uniform(-2, 2))
    # A sign on the roof edge: chequers and a red board.
    box(k, (0, 0.9, 4.2), (6.0, 0.1, 0.9), "DS_Red")
    for c in range(12):
        box(k, (-2.75 + c * 0.5, 0.96, 4.55), (0.5, 0.04, 0.2), "DS_Black" if c % 2 == 0 else "DS_White")
    return k.finish(name)

def boom_post(name, seed):
    """The gate's boom post: a striped box with a counterweight housing; the arm pivots at z 1.05 (y 0, x 0)."""
    k = Kit()
    box(k, (0, 0, 0.5), (0.45, 0.45, 1.0), "DS_HullDark")
    box(k, (0, 0, 1.05), (0.55, 0.55, 0.2), "DS_Yellow")
    box(k, (-0.4, 0, 1.05), (0.35, 0.3, 0.3), "DS_Black")
    return k.finish(name)

def boom_arm(name, seed):
    """The boom's arm: 6.5 m along +X from its pivot (the origin), red and white stripes, a sign hanging off it."""
    k = Kit()
    for i in range(13):
        box(k, (0.25 + i * 0.5, 0, 0), (0.5, 0.12, 0.14), "DS_Red" if i % 2 == 0 else "DS_White")
    box(k, (3.2, 0, -0.32), (0.9, 0.04, 0.5), "DS_White")
    box(k, (3.2, 0.03, -0.32), (0.8, 0.02, 0.12), "DS_Red")
    for x in (2.9, 3.5):
        cylinder(k, (x, 0, -0.06), (x, 0, -0.08), 0.01, 3, "DS_Chrome")
    return k.finish(name)

def track_tunnel(name, seed):
    """The tunnel mouth Cindermaw comes out of: a half-buried culvert of riveted hull plates, 6 m wide and 4.6 m
    tall, 6 m deep along Y (it opens towards +Y), with a rusty grille rolled up over its mouth."""
    rng = random.Random(seed)
    k = Kit()
    R, D, n = 3.0, 6.0, 9
    outer, inner = [], []
    for i in range(n + 1):
        a = math.pi * i / n
        outer.append((math.cos(a) * (R + 0.35), math.sin(a) * (R + 0.35) + 1.4))
        inner.append((math.cos(a) * R, math.sin(a) * R + 1.4))
    for i in range(n):
        for j, y0 in enumerate((-D / 2, 0.0)):
            y1 = y0 + D / 2
            key = "DS_Hull" if (i + j) % 2 == 0 else "DS_HullDark"
            (ox0, oz0), (ox1, oz1) = outer[i], outer[i + 1]
            (ix0, iz0), (ix1, iz1) = inner[i], inner[i + 1]
            k.face([Vector((ox0, y0, oz0)), Vector((ox1, y0, oz1)), Vector((ox1, y1, oz1)), Vector((ox0, y1, oz0))], key)
            k.face([Vector((ix0, y0, iz0)), Vector((ix0, y1, iz0)), Vector((ix1, y1, iz1)), Vector((ix1, y0, iz1))], "DS_Rust")
    for y in (-D / 2, D / 2):
        for i in range(n):
            (ox0, oz0), (ox1, oz1) = outer[i], outer[i + 1]
            (ix0, iz0), (ix1, iz1) = inner[i], inner[i + 1]
            k.face([Vector((ox0, y, oz0)), Vector((ix0, y, iz0)), Vector((ix1, y, iz1)), Vector((ox1, y, oz1))], "DS_HullDark")
    # Straight legs down into the sand.
    for s in (-1, 1):
        box(k, (s * (R + 0.17), 0, 0.6), (0.35, D, 1.9), "DS_HullDark")
    # The rolled-up grille and a chequered band over the mouth.
    cylinder(k, (-R, D / 2 + 0.25, 4.1), (R, D / 2 + 0.25, 4.1), 0.25, 8, "DS_Rust")
    for c in range(10):
        box(k, (-2.25 + c * 0.5, D / 2 + 0.1, 4.75), (0.5, 0.05, 0.35), "DS_Black" if c % 2 == 0 else "DS_White")
    return k.finish(name)


# ---------------------------------------------------------------- the circuit's features (12-05)
# Lawson: "add some structural variety to the track". All face +Y (the direction of travel); X is across the track.

def side_prism(k, profile, x0, x1, key_of_edge, key_cap):
    """A solid from a closed (y, z) profile (anticlockwise seen from +X) run across X from x0 to x1.
    key_of_edge(i) is the material of the face along profile edge i."""
    n = len(profile)
    a = [Vector((x0, y, z)) for y, z in profile]
    b = [Vector((x1, y, z)) for y, z in profile]
    for i in range(n):
        j = (i + 1) % n
        k.face([a[i], a[j], b[j], b[i]], key_of_edge(i))
    k.face(list(reversed(a)), key_cap)
    k.face(b, key_cap)

def stripes(k, pts, width, keys, lift=0.02):
    """Painted stripes along a (y, z) polyline at x set per call: pts are (x, y, z) points; alternating keys per segment."""
    for i in range(len(pts) - 1):
        p, q = Vector(pts[i]), Vector(pts[i + 1])
        d = q - p
        mid = (p + q) / 2
        pitch = math.degrees(math.atan2(d.z, d.y))
        box(k, (mid.x, mid.y, mid.z + lift), (width, d.length + 0.01, 0.04), keys[i % len(keys)], rx=pitch)

def tyre(k, centre, rng, key="DS_Tyre", radius=0.42, height=0.26):
    cx, cy, cz = centre
    outline = []
    for s in range(10):
        ang = 2 * math.pi * s / 10
        r = radius * (1 + rng.uniform(-0.03, 0.03))
        outline.append((cx + math.cos(ang) * r, cy + math.sin(ang) * r))
    k.prism(outline, cz, cz + height, key)
    # The hole, as a dark disc on top.
    inner = [(cx + math.cos(2 * math.pi * s / 8) * radius * 0.5, cy + math.sin(2 * math.pi * s / 8) * radius * 0.5) for s in range(8)]
    k.prism(inner, cz + height, cz + height + 0.01, "DS_Black")

def tyre_stack(k, x, y, rng, layers=3, top="DS_White"):
    for i in range(layers):
        tyre(k, (x + rng.uniform(-0.04, 0.04), y + rng.uniform(-0.04, 0.04), i * 0.27), rng, top if i == layers - 1 else "DS_Tyre")

def track_jump(name, seed):
    """A tabletop jump right across the track: 14.8 m wide, 17 m long (y -8.5..8.5), 1.2 m high, a 4 m flat top.
    Packed dirt on top, rock faces, red-and-white kerbs along its edges and a chequered lip, tyre stacks on its
    shoulders and hull plates bolted down its sides."""
    rng = random.Random(seed)
    k = Kit()
    W, H = 7.4, 1.2
    prof = [(-8.5, 0.0), (8.5, 0.0), (8.5, 0.015), (2.5, H), (-1.5, H), (-8.5, 0.015)]
    side_prism(k, prof, -W, W, lambda i: "DS_TrackDirt" if i in (2, 3, 4) else "DS_RockMid", "DS_RockDark")
    for x in (-W + 0.2, W - 0.2):
        stripes(k, [(x, -8.5, 0.015), (x, -6.75, 0.31), (x, -5.0, 0.61), (x, -3.25, 0.9), (x, -1.5, H), (x, 0.5, H), (x, 2.5, H),
                    (x, 4.0, 0.9), (x, 5.5, 0.61), (x, 7.0, 0.31), (x, 8.5, 0.015)], 0.4, ["DS_Red", "DS_White"])
    for c in range(15):
        for r in range(2):
            box(k, (-7.0 + c, -1.25 + r * 0.5, H + 0.02), (1.0, 0.5, 0.04), "DS_Black" if (c + r) % 2 == 0 else "DS_White")
    for s in (-1, 1):
        for y in (-5.5, -1.0, 3.0, 6.0):
            z = min(H, max(0.3, H - abs(y - 0.5) * 0.17)) * 0.5
            box(k, (s * (W + 0.03), y, z), (0.06, 2.6, z * 2), "DS_HullDark" if y % 2 else "DS_Hull", ry=rng.uniform(-3, 3))
        for y in (-1.0, 1.0, 2.2):
            tyre_stack(k, s * (W + 0.6), y, rng, layers=4 if y == 1.0 else 3, top="DS_Red")
    return k.finish(name)

def track_kicker(name, seed):
    """A kicker ramp on one lane: 6.6 m wide (x -3.3..3.3), up 6 m to a 1 m lip, then a sheer drop (it throws the
    kart into the air). Hull-plate deck, a striped lip, chevrons on its sheer back and a girder frame under it."""
    rng = random.Random(seed)
    k = Kit()
    W, H = 3.3, 1.0
    prof = [(-3.2, 0.0), (3.2, 0.0), (3.2, H), (2.8, H), (-3.2, 0.015)]
    side_prism(k, prof, -W, W, lambda i: "DS_Hull" if i in (3, 4) else "DS_HullDark", "DS_HullDark")
    # Plate seams and rivets across the deck.
    for t in (0.25, 0.5, 0.75):
        y = -3.2 + 6.0 * t
        box(k, (0, y, 0.015 + (H - 0.015) * t + 0.02), (2 * W - 0.2, 0.08, 0.03), "DS_Rust", rx=math.degrees(math.atan2(H, 6.0)))
    for c in range(11):
        box(k, (-3.0 + c * 0.6, 3.0, H + 0.02), (0.6, 0.4, 0.04), "DS_Red" if c % 2 == 0 else "DS_White")
    for c in range(4):
        x = -2.4 + c * 1.6
        for s in (-1, 1):
            box(k, (x + s * 0.25, 3.23, H * 0.5), (0.12, 0.04, 0.7), "DS_Yellow", ry=s * 40)
    for s in (-1, 1):
        cylinder(k, (s * (W + 0.05), -3.0, 0.02), (s * (W + 0.05), 3.0, H - 0.05), 0.07, 5, "DS_Rust")
        cylinder(k, (s * (W + 0.05), 3.0, 0.0), (s * (W + 0.05), 3.0, H), 0.07, 5, "DS_Rust")
    return k.finish(name)

def track_whoops(name, seed):
    """Whoops: four rounded humps across the whole track (x -7.6..7.6), 16 m along (y -8..8), 0.45 m high, packed dirt
    with a kerb down each side; the kart bucks over them."""
    rng = random.Random(seed)
    k = Kit()
    W = 7.6
    prof = [(-8.0, 0.0), (8.0, 0.0)]
    top = []
    for i in range(64, -1, -1):
        y = -8.0 + 16.0 * i / 64
        top.append((y, 0.015 + 0.45 * math.sin(math.pi * (y + 8.0) / 4.0) ** 2))
    prof += top
    side_prism(k, prof, -W, W, lambda i: "DS_RockMid" if i == 0 else "DS_TrackDirt", "DS_RockDark")
    for x in (-W + 0.2, W - 0.2):
        pts = [(x, y, z) for y, z in reversed(top[::4])]
        stripes(k, pts, 0.35, ["DS_Red", "DS_White"])
    return k.finish(name)

def tyre_wall(name, seed):
    """A chicane wall of tyre stacks, 6 m long across the track (x -3..3), lashed to a rusty rail; the white-topped
    stacks at its end mark the gap."""
    rng = random.Random(seed)
    k = Kit()
    for i in range(7):
        x = -3.0 + i * 0.92 + 0.2
        tyre_stack(k, x, 0.0, rng, layers=4 if i == 6 else 3, top="DS_White" if i >= 5 else "DS_Red")
        tyre_stack(k, x + 0.46, -0.78, rng, layers=2, top="DS_Tyre")
    for z in (0.35, 0.75):
        box(k, (0.0, 0.44, z), (6.4, 0.05, 0.12), "DS_Rust")
    for x in (-3.0, 0.0, 3.0):
        box(k, (x, 0.48, 0.45), (0.1, 0.1, 0.95), "DS_HullDark")
    # A hazard board on the end of the wall, facing the oncoming karts.
    box(k, (2.9, -0.3, 1.45), (0.9, 0.06, 0.6), "DS_Yellow")
    for s in (-1, 1):
        box(k, (2.9 + s * 0.18, -0.34, 1.45), (0.1, 0.03, 0.42), "DS_Black", ry=s * 35)
    cylinder(k, (2.9, -0.28, 1.1), (2.9, -0.28, 1.15), 0.05, 4, "DS_HullDark")
    return k.finish(name)

def boost_pad(name, seed):
    """A boost pad: a 6 x 5 m dark plate flush with the track, three glowing chevrons pointing +Y down it."""
    k = Kit()
    box(k, (0, 0, 0.02), (6.0, 5.0, 0.04), "DS_HullDark")
    for i in range(3):
        y = -1.6 + i * 1.5
        for s in (-1, 1):
            # Each arm: a slanted bar from the middle back to the side.
            box(k, (s * 1.15, y - 0.45, 0.05), (2.5, 0.42, 0.02), "DS_Boost", rz=s * 24)
    for s in (-1, 1):
        box(k, (s * 2.9, 0, 0.05), (0.2, 5.0, 0.03), "DS_Yellow")
    return k.finish(name)

def rock_arch(name, seed):
    """A natural sandstone arch over the track: two stacked-rock legs 22 m apart (x ±11), a slab of a lintel 8.5 m up,
    banded like the buttes, with a chequered banner hung under it."""
    rng = random.Random(seed)
    k = Kit()
    for s in (-1, 1):
        rings = []
        for i, (z, r) in enumerate([(-0.5, 2.6), (1.5, 2.2), (3.5, 2.0), (5.5, 1.9), (7.5, 2.3), (9.0, 2.8)]):
            rings.append(ring(r, 9, z, rng, jitter=0.12, offset=(s * (11.0 + rng.uniform(-0.3, 0.3)), rng.uniform(-0.3, 0.3)), phase=rng.uniform(0, 1)))
        k.loft(rings, lambda i: STRATA[i % len(STRATA)])
    # The lintel: a lumpy slab along X.
    path = [(x, rng.uniform(-0.2, 0.2), 9.6 + 0.7 * math.cos(math.pi * x / 26.0) + rng.uniform(-0.15, 0.15)) for x in [-13.5, -9, -4.5, 0, 4.5, 9, 13.5]]
    rad = [2.0, 1.8, 1.5, 1.4, 1.5, 1.8, 2.0]
    k.tube(path, rad, 8, "DS_RockLight", rng=rng, jitter=0.08)
    k.tube([(p[0], p[1], p[2] + 0.4) for p in path], [r * 0.7 for r in rad], 7, "DS_RockBand", rng=rng, jitter=0.1)
    # The banner on two chains.
    for x in (-4.2, 4.2):
        cylinder(k, (x, 0, 8.4), (x, 0, 6.9), 0.03, 4, "DS_Chrome")
    for c in range(16):
        for r in range(2):
            box(k, (-3.75 + c * 0.5, 0.0, 6.65 - r * 0.5), (0.5, 0.05, 0.5), "DS_Black" if (c + r) % 2 == 0 else "DS_White")
    return k.finish(name)

def track_gantry(name, seed):
    """A girder gantry over the track: lattice posts at x ±11, a truss 7 m up, a big red sign board with a chequered
    band and a row of hanging lamps facing +Y... and -Y."""
    rng = random.Random(seed)
    k = Kit()
    for s in (-1, 1):
        x = s * 11.0
        for dx in (-0.45, 0.45):
            for dy in (-0.45, 0.45):
                cylinder(k, (x + dx, dy, 0.0), (x + dx, dy, 7.6), 0.07, 5, "DS_Rust")
        for z in range(0, 7):
            cylinder(k, (x - 0.45, -0.45, z + 0.2), (x + 0.45, 0.45, z + 1.2), 0.035, 4, "DS_HullDark")
            cylinder(k, (x + 0.45, -0.45, z + 0.2), (x - 0.45, 0.45, z + 1.2), 0.035, 4, "DS_HullDark")
        box(k, (x, 0, 0.15), (1.6, 1.6, 0.3), "DS_HullDark")
    for z in (6.7, 7.5):
        for dy in (-0.4, 0.4):
            cylinder(k, (-11.5, dy, z), (11.5, dy, z), 0.07, 5, "DS_Rust")
    for i in range(23):
        x = -11.0 + i
        cylinder(k, (x, -0.4, 6.7), (x + 1.0, -0.4, 7.5), 0.03, 4, "DS_HullDark")
        cylinder(k, (x, 0.4, 6.7), (x + 1.0, 0.4, 7.5), 0.03, 4, "DS_HullDark")
    box(k, (0, 0.5, 6.1), (12.0, 0.12, 1.6), "DS_Red", rx=rng.uniform(-2, 2))
    for c in range(24):
        box(k, (-5.75 + c * 0.5, 0.58, 6.75), (0.5, 0.04, 0.25), "DS_Black" if c % 2 == 0 else "DS_White")
    for c in range(6):
        x = -4.5 + c * 1.8
        box(k, (x, 0.6, 5.9), (1.2, 0.05, 0.7), "DS_White")
        box(k, (x, 0.62, 5.9), (0.9, 0.03, 0.2), "DS_Black")
    for x in (-8.0, -5.0, 5.0, 8.0):
        cylinder(k, (x, 0, 6.6), (x, 0, 6.2), 0.02, 4, "DS_Chrome")
        box(k, (x, 0, 6.05), (0.5, 0.4, 0.3), "DS_HullDark")
        box(k, (x, 0.2, 6.05), (0.38, 0.03, 0.2), "DS_Yellow")
    return k.finish(name)

def lava_pool(name, seed):
    """A pool of lava, about 2 m across (radius ~1; Unity scales it to size): a glowing, lumpy blob with a black crust
    rim and a few crust floes on it. Flat: 4 cm tall."""
    rng = random.Random(seed)
    k = Kit()
    n = 18
    radii = [1.0 + 0.16 * math.sin(3 * 2 * math.pi * i / n + 0.7) + rng.uniform(-0.07, 0.07) for i in range(n)]
    rim = [(math.cos(2 * math.pi * i / n) * r * 1.12, math.sin(2 * math.pi * i / n) * r * 1.12) for i, r in enumerate(radii)]
    hot = [(math.cos(2 * math.pi * i / n) * r * 0.97, math.sin(2 * math.pi * i / n) * r * 0.97) for i, r in enumerate(radii)]
    k.prism(rim, 0.0, 0.025, "DS_LavaCrust")
    k.prism(hot, 0.0, 0.04, "DS_Lava")
    for i in range(9):
        a = 2 * math.pi * i / 9 + rng.uniform(-0.5, 0.5)
        d = rng.uniform(0.15, 0.75)
        cx, cy = math.cos(a) * d, math.sin(a) * d
        floe = [(cx + math.cos(2 * math.pi * j / 6) * rng.uniform(0.06, 0.14), cy + math.sin(2 * math.pi * j / 6) * rng.uniform(0.06, 0.14)) for j in range(6)]
        k.prism(floe, 0.03, 0.05, "DS_LavaCrust")
    return k.finish(name)


def tunnel_hill(name, seed):
    """The rocky hill Cindermaw's tunnel is dug into (12-05, Lawson: the tunnel looked like "a random structure on the side
    of the track that does nothing"): a banded sandstone mound, 20 m wide and 9 m tall, behind and over the culvert (the
    culvert, DesertTrackTunnel, stands at the origin opening to +Y; the hill's face meets its front). Scorched rock round
    the mouth, glowing ember cracks down the face, bones and claw marks, and a crooked warning sign."""
    rng = random.Random(seed)
    k = Kit()
    # Lofted rings, an ellipse cut flat at the front: everything ahead of y = 2.2 is left out, so the mouth shows.
    rings = []
    for i, (z, rx, ry) in enumerate([(-0.6, 10.5, 9.0), (1.5, 10.0, 8.6), (3.5, 9.0, 7.8), (5.4, 7.6, 6.6), (7.2, 5.6, 5.0), (8.6, 3.2, 3.0), (9.3, 1.0, 0.9)]):
        ring_pts = []
        for j in range(16):
            a = 2 * math.pi * j / 16
            r = 1.0 + rng.uniform(-0.15, 0.15)
            x, y = math.cos(a) * rx * r, math.sin(a) * ry * r - 4.0
            y = min(y, 2.2 + (z / 9.3) * -3.0)  # the face leans back as it rises
            ring_pts.append(Vector((x, y, z)))
        rings.append(ring_pts)
    k.loft(rings, lambda i: STRATA[i % len(STRATA)], cap_bottom=False)
    # The dark inside of the tunnel: a black arch just in front of the hill's face, with a glow of embers along its foot
    # (the tunnel's inside is 6 m across, its arch centred 1.4 m up).
    arch = [Vector((math.cos(math.pi * i / 10) * 2.95, 2.3, math.sin(math.pi * i / 10) * 2.95 + 1.4)) for i in range(11)]
    k.face(arch + [Vector((-2.95, 2.3, -0.1)), Vector((2.95, 2.3, -0.1))], "DS_LavaCrust")
    box(k, (0, 2.45, 0.15), (5.4, 0.25, 0.3), "DS_Ember")
    for x in (-1.6, -0.4, 0.9, 2.0):
        k.ball((x, 2.5, 0.35), rng.uniform(0.25, 0.4), "DS_LavaCrust", subdiv=1, squash=(1.3, 0.8, 0.7), jitter=0.2, rng=rng)
    # Scorched rock round the mouth (the tunnel's front is at y 3.25, 3.7 m across, 5.3 tall).
    for c in range(9):
        a = math.pi * c / 8
        x, z = math.cos(a) * 4.4, math.sin(a) * 4.0 + 1.4
        k.ball((x, 2.6 + rng.uniform(-0.2, 0.2), z), rng.uniform(0.7, 1.1), "DS_LavaCrust", subdiv=1, squash=(1, 0.6, 1), jitter=0.15, rng=rng)
    # Ember cracks running down the face.
    for c in range(5):
        x0 = rng.uniform(-8, 8)
        if abs(x0) < 4.6:
            x0 = 4.6 * (1 if x0 >= 0 else -1) + x0 * 0.6
        pts = []
        z = rng.uniform(4.5, 7.0)
        x = x0
        while z > 0.2:
            y = min(2.25 + (z / 9.3) * -3.0, 2.2) + 0.12 - (abs(x) / 10.5) ** 2 * 3.0
            pts.append((x, y, z))
            x += rng.uniform(-0.8, 0.8)
            z -= rng.uniform(0.9, 1.5)
        if len(pts) >= 2:
            k.tube(pts, [0.12] * len(pts), 4, "DS_Ember")
    # Bones and a warning sign by the mouth.
    for s in (-1, 1):
        k.tube([(s * 5.2, 4.0, 0.1), (s * 5.6, 4.6, 0.6), (s * 6.2, 4.9, 0.4)], [0.12, 0.1, 0.08], 5, "DS_White")
    cylinder(k, (6.4, 5.0, 0.0), (6.5, 5.1, 2.3), 0.06, 5, "DS_Rust")
    box(k, (6.45, 5.12, 2.0), (1.4, 0.06, 0.9), "DS_Yellow", ry=8)
    for s in (-1, 1):
        box(k, (6.45 + s * 0.25, 5.16, 2.0), (0.12, 0.03, 0.62), "DS_Black", ry=8 + s * 35)
    return k.finish(name)

def shield_pad(name, seed):
    """A shield pickup's pad, flush with the track: a hex plate 3 m across, a glowing ring and four little emitter posts."""
    k = Kit()
    hexa = [(math.cos(2 * math.pi * i / 6) * 1.5, math.sin(2 * math.pi * i / 6) * 1.5) for i in range(6)]
    k.prism(hexa, 0.0, 0.05, "DS_HullDark")
    ring_o = [(math.cos(2 * math.pi * i / 12) * 1.15, math.sin(2 * math.pi * i / 12) * 1.15) for i in range(12)]
    ring_i = [(math.cos(2 * math.pi * i / 12) * 0.95, math.sin(2 * math.pi * i / 12) * 0.95) for i in range(12)]
    for i in range(12):
        j = (i + 1) % 12
        k.face([Vector((*ring_i[i], 0.06)), Vector((*ring_o[i], 0.06)), Vector((*ring_o[j], 0.06)), Vector((*ring_i[j], 0.06))], "DS_ShieldGlow")
    for i in range(4):
        a = math.pi / 4 + i * math.pi / 2
        x, y = math.cos(a) * 1.3, math.sin(a) * 1.3
        cylinder(k, (x, y, 0.0), (x, y, 0.35), 0.07, 6, "DS_Chrome")
        k.ball((x, y, 0.4), 0.08, "DS_ShieldGlow", subdiv=1)
    return k.finish(name)

def shield_cell(name, seed):
    """The pickup itself, floating over the pad: a shield-shaped energy cell, 1.1 m tall, a glowing core in a hull-plate
    frame with a cross on its face. Origin at its middle (Unity bobs and spins it)."""
    k = Kit()
    # Shield outline (front view, X across, Z up), extruded along Y.
    outline = [(-0.45, 0.5), (0.45, 0.5), (0.5, 0.15), (0.38, -0.25), (0.0, -0.58), (-0.38, -0.25), (-0.5, 0.15)]
    def slab(scale, y0, y1, key):
        pts = [(x * scale, z * scale) for x, z in outline]
        front = [Vector((x, y1, z)) for x, z in pts]
        back = [Vector((x, y0, z)) for x, z in pts]
        n = len(pts)
        for i in range(n):
            j = (i + 1) % n
            k.face([back[i], back[j], front[j], front[i]], key)
        k.face(list(reversed(front)), key)
        k.face(back, key)
    slab(1.0, -0.12, 0.12, "DS_HullDark")
    slab(0.78, -0.16, 0.16, "DS_ShieldGlow")
    for s in (-1, 1):
        box(k, (0, s * 0.17, 0.02), (0.12, 0.02, 0.62), "DS_White")
        box(k, (0, s * 0.17, 0.1), (0.46, 0.02, 0.12), "DS_White")
    return k.finish(name)

BUILDERS = [
    ("DesertStartLights", lambda n: start_lights(n, 9)),
    ("DesertStartLamp", lambda n: start_lamp(n, 11)),
    ("DesertFlagTower", lambda n: flag_tower(n, 13)),
    ("DesertGrandstand", lambda n: grandstand(n, 17)),
    ("DesertBoomPost", lambda n: boom_post(n, 19)),
    ("DesertBoomArm", lambda n: boom_arm(n, 23)),
    ("DesertTrackTunnel", lambda n: track_tunnel(n, 29)),
    ("DesertTrackJump", lambda n: track_jump(n, 31)),
    ("DesertTrackKicker", lambda n: track_kicker(n, 37)),
    ("DesertTrackWhoops", lambda n: track_whoops(n, 41)),
    ("DesertTyreWall", lambda n: tyre_wall(n, 43)),
    ("DesertBoostPad", lambda n: boost_pad(n, 47)),
    ("DesertRockArch", lambda n: rock_arch(n, 53)),
    ("DesertTrackGantry", lambda n: track_gantry(n, 59)),
    ("DesertLavaPool", lambda n: lava_pool(n, 61)),
    ("DesertTunnelHill", lambda n: tunnel_hill(n, 67)),
    ("DesertShieldPad", lambda n: shield_pad(n, 71)),
    ("DesertShieldCell", lambda n: shield_cell(n, 73)),
]

os.makedirs(MODELS, exist_ok=True)
os.makedirs(ART, exist_ok=True)
wanted = {s.strip() for s in os.environ.get("DESERT_SPEEDWAY_ONLY", "").split(",") if s.strip()}
built = []
x = 0.0
for name, make in BUILDERS:
    ob = make(name)
    dims = ob.dimensions.copy()
    ob.location = (x + dims.x * 0.5, 0, 0)
    x += dims.x + 3.0
    built.append(ob)
    if wanted and name not in wanted:
        continue
    for other in scene.objects:
        other.select_set(other == ob)
    saved = ob.location.copy()
    ob.location = (0, 0, 0)
    with bpy.context.temp_override(selected_objects=[ob], active_object=ob):
        bpy.ops.export_scene.fbx(filepath=os.path.join(MODELS, name + ".fbx"), use_selection=True, object_types={'MESH'},
                                 apply_scale_options='FBX_SCALE_ALL', axis_forward='-Z', axis_up='Y', bake_space_transform=True,
                                 mesh_smooth_type='FACE', add_leaf_bones=False, bake_anim=False, path_mode='STRIP')
    ob.location = saved

bpy.ops.wm.save_as_mainfile(filepath=os.path.join(ART, "DesertSpeedway.blend"), copy=True)
print("DESERT_SPEEDWAY", [(o.name, [round(c, 2) for c in o.dimensions], sum(len(p.vertices) - 2 for p in o.data.polygons)) for o in built])
