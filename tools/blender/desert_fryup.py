# Desert revamp, Act 1 rework (docs/desert-revamp.md, 11-28): Cavendish's fry-up, cooked in a physics pan. Low poly.
# Run headless: blender --background --factory-startup --python tools/blender/desert_fryup.py
# or in a live Blender through the Blender MCP: exec(open(path).read()). Reuses desert_scenery.py's kit; builds into its
# own scene "DesertFryUp" and exports one FBX per piece next to the other desert scenery.
#
# Each food comes in four shapes, one per stage, and has a material slot per side, so Unity can show each side's
# stage in its own colour: the slot names say which side. Units are metres, Z up; origins are noted per model.
import bpy, bmesh, math, os, random
from mathutils import Vector

REPO = os.environ.get("SIGNAL_LOST_REPO", r"C:\Users\Lawson\signal-lost")
_here = os.path.dirname(os.path.abspath(__file__)) if "__file__" in globals() else os.path.join(REPO, "tools", "blender")
_src = open(os.path.join(_here, "desert_scenery.py"), encoding="utf-8").read()
exec(_src.split("# ---------------------------------------------------------------- build, export, preview")[0])

if bpy.context.window is not None:
    scene = bpy.data.scenes.get("DesertFryUp") or bpy.data.scenes.new("DesertFryUp")
    bpy.context.window.scene = scene
else:
    scene = bpy.context.scene
for o in list(scene.objects):
    bpy.data.objects.remove(o, do_unlink=True)

M.update({
    "DS_PanBlack":    material("DS_PanBlack",    srgb(28, 30, 36), rough=0.35),
    "DS_PanRim":      material("DS_PanRim",      srgb(120, 124, 130), rough=0.3),
    "DS_PanHandle":   material("DS_PanHandle",   srgb(20, 20, 22), rough=0.6),
    "DS_Chrome":      material("DS_Chrome",      srgb(200, 204, 210), rough=0.25),
    "DS_EggTop":      material("DS_EggTop",      srgb(244, 244, 238), rough=0.4),
    "DS_EggBottom":   material("DS_EggBottom",   srgb(244, 244, 238), rough=0.4),
    "DS_Yolk":        material("DS_Yolk",        srgb(250, 176, 30), rough=0.25),
    "DS_BaconTop":    material("DS_BaconTop",    srgb(120, 196, 150), rough=0.5),
    "DS_BaconBottom": material("DS_BaconBottom", srgb(120, 196, 150), rough=0.5),
    "DS_BaconFat":    material("DS_BaconFat",    srgb(250, 200, 220), rough=0.5),
})

def fry_pan(name):
    """A wide non-stick pan, 0.56 m across inside, 0.07 m deep, its handle along -Y (toward the cook). Origin: the
    middle of the inside of its floor, which is flat to 0.2 m from the middle, so food sits level."""
    k = Kit()
    n = 24
    def r(rad, z):
        return [Vector((math.cos(2 * math.pi * i / n) * rad, math.sin(2 * math.pi * i / n) * rad, z)) for i in range(n)]
    # Inside: floor, the curve up the wall, the lip; then back down the outside to the base.
    k.loft([r(0.001, 0.0), r(0.20, 0.0), r(0.25, 0.018), r(0.28, 0.06), r(0.29, 0.072), r(0.30, 0.072)],
           lambda i: "DS_PanBlack" if i < 4 else "DS_PanRim", cap_bottom=False, cap_top=False)
    k.loft([r(0.30, 0.072), r(0.295, 0.06), r(0.26, 0.0), r(0.21, -0.018), r(0.001, -0.018)],
           lambda i: "DS_PanRim" if i == 0 else "DS_PanBlack", cap_bottom=False, cap_top=False)
    # Handle: a riveted bracket, then a long black grip with a hanging loop.
    k.tube([(0, -0.28, 0.05), (0, -0.34, 0.075), (0, -0.40, 0.09)], [0.022, 0.018, 0.018], 6, "DS_PanRim")
    for x in (-0.015, 0.015):
        k.tube([(x, -0.283, 0.035), (x, -0.30, 0.045)], [0.006, 0.006], 5, "DS_Chrome")
    k.tube([(0, -0.38, 0.087), (0, -0.55, 0.12), (0, -0.72, 0.14), (0, -0.74, 0.141)], [0.026, 0.024, 0.026, 0.02], 8, "DS_PanHandle")
    k.tube([(0, -0.735, 0.141), (0, -0.765, 0.142)], [0.008, 0.008], 6, "DS_Chrome")
    return k.finish(name)

# Each food comes in four shapes, one per stage of the whole piece (11-28, Lawson: "color/shape variants of the food
# that clearly indicate the stage of cooking ... per side and in all"): Raw (neither side done), Half (one side done),
# Done (both), Burnt (either side burnt). Every shape keeps the same slots, so Unity colours each side by its own stage.
STAGES = ("Raw", "Half", "Done", "Burnt")

def fried_egg(name, stage, seed=3):
    """A fried egg about 0.15 m across. Raw: a wide, thin, runny puddle with a tall glossy yolk. Half: set flat, the
    yolk lower. Done: a neat round white, puffed in the middle, with a crisp frilled rim and a firm low yolk. Burnt:
    shrunk, its rim curled up, the yolk flat, with charred blisters. DS_EggTop is the top face; DS_EggBottom the
    underside and the lower half of the rim, so the rim shows how the underside is doing. Origin: its bottom middle."""
    rng = random.Random(seed)
    k = Kit()
    n = 18
    R, jitter, thick, puff, curl, yolk_r, yolk_sq = {
        "Raw":   (0.082, 0.20, 0.007, 0.000, 0.000, 0.031, 0.80),
        "Half":  (0.077, 0.15, 0.011, 0.002, 0.000, 0.028, 0.65),
        "Done":  (0.072, 0.10, 0.015, 0.006, 0.000, 0.025, 0.50),
        "Burnt": (0.063, 0.18, 0.013, 0.000, 0.012, 0.021, 0.35),
    }[stage]
    radii = [R * (1 + rng.uniform(-jitter, jitter)) for _ in range(n)]
    def edge(scale, z, lift=0.0):
        return [Vector((math.cos(2 * math.pi * i / n) * radii[i] * scale, math.sin(2 * math.pi * i / n) * radii[i] * scale, z + lift)) for i in range(n)]
    bottom = [k.bm.verts.new(p) for p in edge(0.95, 0.0, curl * 0.6)]
    mid = [k.bm.verts.new(p) for p in edge(1.0, thick * 0.5, curl)]
    top = [k.bm.verts.new(p) for p in edge(0.9, thick, curl)]
    inner = [k.bm.verts.new(p) for p in edge(0.5, thick + puff, 0.0)]
    centre_b = k.bm.verts.new(Vector((0, 0, 0.0)))
    centre_t = k.bm.verts.new(Vector((0, 0, thick + puff * 1.2)))
    kb, kt = k.mat_index("DS_EggBottom"), k.mat_index("DS_EggTop")
    for i in range(n):
        j = (i + 1) % n
        for quad, key in (((centre_b, bottom[j], bottom[i]), kb), ((bottom[i], bottom[j], mid[j], mid[i]), kb),
                          ((mid[i], mid[j], top[j], top[i]), kt), ((top[i], top[j], inner[j], inner[i]), kt),
                          ((inner[i], inner[j], centre_t), kt)):
            f = k.bm.faces.new(quad)
            f.material_index = key
    if stage == "Done":
        # A crisp frilled rim: little lumps round the edge, in the underside's colour.
        for i in range(0, n, 2):
            a = 2 * math.pi * i / n
            k.ball((math.cos(a) * radii[i] * 0.97, math.sin(a) * radii[i] * 0.97, thick * 0.45), 0.008, "DS_EggBottom", subdiv=0, squash=(1.4, 1.4, 0.6))
    if stage == "Burnt":
        # Charred blisters on top.
        for _ in range(5):
            a, r = rng.uniform(0, 2 * math.pi), rng.uniform(0.025, 0.045)
            k.ball((math.cos(a) * r, math.sin(a) * r, thick + 0.002), rng.uniform(0.006, 0.01), "DS_EggTop", subdiv=0, squash=(1, 1, 0.6))
    k.ball((0.006, -0.005, thick + puff), yolk_r, "DS_Yolk", subdiv=2, squash=(1, 1, yolk_sq))
    return k.finish(name)

def cactus_bacon(name, stage, seed=5):
    """A rasher of "cactus bacon", green with pink fat stripes. Raw: long, straight and flat. Half: a gentle wave. Done:
    shorter, rippled and crisp. Burnt: shrunk and curled up into a C. DS_BaconTop is the top face, DS_BaconBottom the
    underside and edges. Origin: the middle of its underside."""
    k = Kit()
    L, W, T, segs, amp, waves, curl = {
        "Raw":   (0.20, 0.046, 0.008, 12, 0.000, 2.0, 0.0),
        "Half":  (0.19, 0.044, 0.008, 12, 0.004, 2.0, 0.0),
        "Done":  (0.175, 0.040, 0.007, 14, 0.008, 3.0, 0.0),
        "Burnt": (0.15, 0.036, 0.007, 14, 0.000, 0.0, 1.3),
    }[stage]
    tops, bots = [], []
    for i in range(segs + 1):
        t = i / segs
        if curl:
            th = (t - 0.5) * 2 * curl
            Rc = L / (2 * curl)
            x, z = Rc * math.sin(th), Rc * (1 - math.cos(th))
            nx, nz = -math.sin(th), math.cos(th)
        else:
            x = -L / 2 + L * t
            z = amp * (1 + math.sin(t * waves * 2 * math.pi))
            slope = amp * waves * 2 * math.pi * math.cos(t * waves * 2 * math.pi) / L
            ln = math.sqrt(1 + slope * slope)
            nx, nz = -slope / ln, 1 / ln
        base = Vector((x, 0, z))
        nrm = Vector((nx, 0, nz))
        tops.append((base + nrm * T + Vector((0, -W / 2, 0)), base + nrm * T + Vector((0, W / 2, 0))))
        bots.append((base + Vector((0, -W / 2, 0)), base + Vector((0, W / 2, 0))))
    for i in range(segs):
        (a, b), (c, d) = tops[i], tops[i + 1]
        k.face([a, c, d, b], "DS_BaconFat" if i % 3 == 1 else "DS_BaconTop")
        (a2, b2), (c2, d2) = bots[i], bots[i + 1]
        k.face([a2, b2, d2, c2], "DS_BaconBottom")
        k.face([a, a2, c2, c], "DS_BaconBottom")
        k.face([b, d, d2, b2], "DS_BaconBottom")
    k.face([tops[0][0], tops[0][1], bots[0][1], bots[0][0]], "DS_BaconBottom")
    k.face([tops[-1][0], bots[-1][0], bots[-1][1], tops[-1][1]], "DS_BaconBottom")
    return k.finish(name)

BUILDERS = [("DesertFryPan", fry_pan)] + \
    [("DesertFriedEgg" + st, (lambda st: lambda n: fried_egg(n, st))(st)) for st in STAGES] + \
    [("DesertCactusBacon" + st, (lambda st: lambda n: cactus_bacon(n, st))(st)) for st in STAGES]

os.makedirs(MODELS, exist_ok=True)
os.makedirs(ART, exist_ok=True)
export = os.environ.get("DESERT_FRYUP_EXPORT", "1") != "0"
built = []
x = 0.0
for name, make in BUILDERS:
    ob = make(name)
    dims = ob.dimensions.copy()
    ob.location = (x + dims.x * 0.5, 0, 0)
    x += dims.x + 0.2
    built.append(ob)
    if not export:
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

# A preview: each food's four stages in a row, and the pan with some food in it.
coll = bpy.data.collections.get("FryUpPreview") or bpy.data.collections.new("FryUpPreview")
if coll.name not in scene.collection.children:
    scene.collection.children.link(coll)
for o in list(coll.objects):
    bpy.data.objects.remove(o, do_unlink=True)
by = {o.name: o for o in built}
def show(src, loc, rz=0.0):
    c = bpy.data.objects.new(src + "_preview", by[src].data)
    c.location = loc
    c.rotation_euler = (0, 0, math.radians(rz))
    coll.objects.link(c)
for i, st in enumerate(STAGES):
    show("DesertFriedEgg" + st, (i * 0.22, 2.0, 0))
    show("DesertCactusBacon" + st, (i * 0.22, 2.25, 0), 90)
show("DesertFryPan", (0, 1, 0))
for src, loc, rz in (("DesertFriedEggRaw", (-0.09, 1.07, 0), 0), ("DesertFriedEggDone", (0.09, 1.08, 0), 40),
                     ("DesertFriedEggHalf", (0.0, 1.13, 0), 70), ("DesertCactusBaconRaw", (0.0, 0.92, 0), 20)):
    show(src, loc, rz)

if export:
    bpy.ops.wm.save_as_mainfile(filepath=os.path.join(ART, "DesertFryUp.blend"), copy=True)
print("DESERT_FRYUP", [(o.name, [round(c, 3) for c in o.dimensions], sum(len(p.vertices) - 2 for p in o.data.polygons)) for o in built])
