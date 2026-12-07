# Speedy, the chimpanzee clerk at the Bayou DMV (docs/mudlands.md, quest "The Written Test", 12-06). He takes the
# written test from you at his terminal outside the driving school, once you've got through the line.
# Run inside Blender (Blender MCP: exec(open(path).read()), or blender --background --python tools/blender/mud_speedy.py).
# Built like the desert locals (desert_npcs.py, lowkit): low poly, flat shaded, split into the parts that move (SpeedyBody,
# SpeedyHead, SpeedyArmL, SpeedyArmR), each object's origin at its pivot, so Unity animates them by code (LocalIdle).
# Z is up and he faces -Y (Blender's front view). One FBX into Assets/Prefabs/NPC/Mudlands/Models, the .blend into
# art/mudlands-npcs. Unity: Signal Lost > NPC > Build Mudlands Locals (MudlandsNpcBuilder.cs).
import bpy, math, os, sys, importlib
from mathutils import Vector

REPO = globals().get("REPO") or os.environ.get("SIGNAL_LOST_REPO") or os.path.abspath(
    os.path.join(os.path.dirname(globals().get("__file__", os.getcwd())), "..", ".."))
sys.path.insert(0, os.path.join(REPO, "tools", "blender"))
import lowkit
importlib.reload(lowkit)
from lowkit import Kit, material, srgb

MODELS = os.path.join(REPO, "signal-lost", "Assets", "Prefabs", "NPC", "Mudlands", "Models")
ART = os.path.join(REPO, "art", "mudlands-npcs")

scene = bpy.data.scenes.get("MudlandsNpcs") or bpy.data.scenes.new("MudlandsNpcs")
for o in list(scene.objects):
    bpy.data.objects.remove(o, do_unlink=True)
if bpy.context.window is not None:
    bpy.context.window.scene = scene

M = {
    "SpeedyFur": material("SpeedyFur", srgb(58, 44, 38)),
    "SpeedyFurDark": material("SpeedyFurDark", srgb(36, 28, 26)),
    "SpeedySkin": material("SpeedySkin", srgb(218, 172, 136)),
    "SpeedySkinDark": material("SpeedySkinDark", srgb(168, 120, 92)),
    "SpeedyShirt": material("SpeedyShirt", srgb(232, 232, 220)),
    "SpeedyTie": material("SpeedyTie", srgb(156, 44, 48)),
    "SpeedyPants": material("SpeedyPants", srgb(58, 66, 96)),
    "SpeedyBelt": material("SpeedyBelt", srgb(40, 32, 28)),
    "SpeedyVisor": material("SpeedyVisor", srgb(70, 190, 110), rough=0.3),
    "SpeedyVisorBand": material("SpeedyVisorBand", srgb(36, 96, 60)),
    "SpeedyBadge": material("SpeedyBadge", srgb(232, 192, 70), metal=0.6, rough=0.35),
    "SpeedyStamp": material("SpeedyStamp", srgb(132, 88, 56)),
    "SpeedyInk": material("SpeedyInk", srgb(150, 36, 46)),
    "SpeedyPencil": material("SpeedyPencil", srgb(246, 196, 50)),
    "Eye": material("NpcEye", srgb(16, 14, 14), rough=0.15),
    "Shine": material("NpcShine", srgb(255, 255, 255), emit=srgb(255, 255, 255)),
}

parts = []


def part(name, pivot):
    k = Kit(M)
    parts.append((name, k, pivot))
    return k


def eyes(k, centre, radius):
    for sx in (1, -1):
        c = Vector((centre[0] * sx, centre[1], centre[2]))
        k.ball(c, radius, "Eye", subdiv=1)
        k.ball(c + Vector((0.3 * radius * sx, -0.75 * radius, 0.35 * radius)), radius * 0.32, "Shine", subdiv=0)


# ---------------------------------------------------------------- body: legs, trousers, shirt, tie, badge
body = part("SpeedyBody", (0, 0, 0))
for sx in (1, -1):
    # Short bowed legs in trousers, big dark feet with a thumb-like big toe.
    body.tube([(0.12 * sx, 0.0, 0.56), (0.15 * sx, -0.03, 0.3), (0.13 * sx, 0.0, 0.1)], [0.1, 0.085, 0.075], 7, "SpeedyPants")
    body.ball((0.13 * sx, -0.07, 0.05), 0.08, "SpeedyFurDark", subdiv=1, squash=(0.9, 1.6, 0.6))
    body.ball((0.2 * sx, -0.12, 0.04), 0.035, "SpeedySkinDark", subdiv=0, squash=(1.0, 1.3, 0.8))
# Hips and belly (trousers), then the shirt up to the shoulders.
body.lathe((0, 0, 0.5), [(0.16, 0.0), (0.21, 0.08), (0.22, 0.16)], 10, lambda i: "SpeedyPants")
body.lathe((0, 0, 0.66), [(0.225, 0.0), (0.225, 0.04)], 10, lambda i: "SpeedyBelt")
body.lathe((0, 0, 0.7), [(0.225, 0.0), (0.235, 0.12), (0.225, 0.24), (0.2, 0.34), (0.13, 0.4), (0.07, 0.43)], 10, lambda i: "SpeedyShirt")
body.ball((0, 0.02, 0.98), 0.17, "SpeedyShirt", subdiv=1, squash=(1.45, 0.95, 0.55))  # broad shoulders
body.lathe((0, 0, 1.08), [(0.075, 0.0), (0.07, 0.07)], 8, lambda i: "SpeedyFur")  # neck
# Collar points and the tie.
for sx in (1, -1):
    body.blade([(0.015 * sx, -0.11, 1.08), (0.07 * sx, -0.15, 1.03)], [0.03, 0.02], 0.008, "SpeedyShirt", normal_hint=(0, -1, 0))
body.blade([(0, -0.17, 1.06), (0, -0.215, 0.92), (0, -0.23, 0.78)], [0.022, 0.032, 0.036], 0.01, "SpeedyTie", normal_hint=(0, -1, 0))
body.ball((0, -0.155, 1.065), 0.024, "SpeedyTie", subdiv=0)
# The name badge (it says SPEEDY, trust us) and a pencil in the shirt pocket.
body.box((0.11, -0.21, 0.94), (0.07, 0.012, 0.04), "SpeedyBadge")
body.tube([(-0.12, -0.205, 0.9), (-0.125, -0.21, 1.0)], [0.009, 0.009], 6, "SpeedyPencil")
body.ball((-0.125, -0.21, 1.005), 0.01, "SpeedyInk", subdiv=0)

# ---------------------------------------------------------------- head: chimp face, big ears, green eyeshade
head = part("SpeedyHead", (0, -0.02, 1.13))
head.ball((0, 0.0, 1.27), 0.165, "SpeedyFur", subdiv=2, squash=(1.0, 0.98, 0.95))
head.ball((0, -0.1, 1.24), 0.125, "SpeedySkin", subdiv=2, squash=(1.0, 0.75, 1.0))  # the face
head.ball((0, -0.18, 1.155), 0.095, "SpeedySkin", subdiv=1, squash=(1.2, 1.1, 0.8))  # the big chimp muzzle
head.box((0, -0.255, 1.125), (0.12, 0.014, 0.014), "SpeedySkinDark")  # mouth
for sx in (1, -1):
    head.ball((0.02 * sx, -0.268, 1.185), 0.013, "SpeedySkinDark", subdiv=0)  # nostrils
head.ball((0, -0.155, 1.305), 0.06, "SpeedySkinDark", subdiv=1, squash=(2.3, 0.8, 0.55))  # brow ridge
eyes(head, (0.052, -0.2, 1.265), 0.024)
for sx in (1, -1):
    # Big round ears.
    head.lathe((0.175 * sx, -0.01, 1.255), [(0.0, 0.0), (0.075, 0.0), (0.075, 0.025), (0.0, 0.025)], 9,
               lambda i: "SpeedySkin", axis=(sx, 0.15, 0))
    head.lathe((0.19 * sx, -0.018, 1.255), [(0.0, 0.0), (0.045, 0.0), (0.045, 0.012), (0.0, 0.012)], 8,
               lambda i: "SpeedySkinDark", axis=(sx, 0.15, 0))
# The eyeshade: a band round the head and a green see-through brim over the eyes.
head.lathe((0, -0.005, 1.33), [(0.172, 0.0), (0.172, 0.035)], 12, lambda i: "SpeedyVisorBand")
head.blade([(-0.15, -0.14, 1.355), (0, -0.25, 1.345), (0.15, -0.14, 1.355)], [0.045, 0.06, 0.045], 0.006, "SpeedyVisor",
           normal_hint=(0, -0.3, 1))
head.ball((0, -0.02, 1.43), 0.06, "SpeedyFurDark", subdiv=0, squash=(1.3, 1.0, 0.5))  # a tuft over the band

# ---------------------------------------------------------------- arms: long chimp arms, short sleeves, stamp and form
for sx, nm in ((1, "SpeedyArmL"), (-1, "SpeedyArmR")):
    arm = part(nm, (0.25 * sx, 0.0, 1.0))
    arm.tube([(0.25 * sx, 0.0, 1.02), (0.3 * sx, -0.01, 0.9)], [0.085, 0.08], 8, "SpeedyShirt")  # sleeve
    arm.tube([(0.29 * sx, -0.01, 0.92), (0.33 * sx, -0.04, 0.68), (0.32 * sx, -0.12, 0.5)], [0.06, 0.055, 0.05], 7, "SpeedyFur")
    arm.ball((0.32 * sx, -0.14, 0.46), 0.06, "SpeedySkin", subdiv=1, squash=(0.8, 1.0, 1.25))  # hand
    if sx < 0:
        # Right hand: the rubber stamp (a knob handle on a block, red ink pad face down).
        arm.lathe((-0.32, -0.2, 0.44), [(0.02, 0.0), (0.016, 0.06), (0.032, 0.09), (0.0, 0.11)], 7, lambda i: "SpeedyStamp")
        arm.box((-0.32, -0.2, 0.425), (0.075, 0.05, 0.03), "SpeedyStamp")
        arm.box((-0.32, -0.2, 0.405), (0.07, 0.045, 0.01), "SpeedyInk")
    else:
        # Left hand: a clipboard with the test on it.
        arm.box((0.36, -0.2, 0.5), (0.012, 0.17, 0.23), "SpeedyBelt")
        arm.box((0.367, -0.2, 0.49), (0.004, 0.15, 0.19), "SpeedyShirt")
        arm.box((0.37, -0.2, 0.605), (0.008, 0.05, 0.02), "SpeedyBadge")

os.makedirs(MODELS, exist_ok=True)
os.makedirs(ART, exist_ok=True)
objs = [k.finish(name, scene, pivot) for name, k, pivot in parts]
# A chimp's head is big for its body: scale it up about the neck (its pivot), so it stays on the shoulders.
from mathutils import Matrix
for o in objs:
    if o.name == "SpeedyHead":
        o.data.transform(Matrix.Scale(1.22, 4))
for other in scene.objects:
    other.select_set(other in objs)
with bpy.context.temp_override(selected_objects=objs, active_object=objs[0]):
    bpy.ops.export_scene.fbx(filepath=os.path.join(MODELS, "MudSpeedy.fbx"), use_selection=True, object_types={'MESH'},
                             apply_scale_options='FBX_SCALE_ALL', axis_forward='-Z', axis_up='Y', bake_space_transform=True,
                             mesh_smooth_type='FACE', add_leaf_bones=False, bake_anim=False, path_mode='STRIP')
summary = {"parts": [o.name for o in objs], "tris": sum(sum(len(p.vertices) - 2 for p in o.data.polygons) for o in objs),
           "height": round(max((o.matrix_world @ Vector(c)).z for o in objs for c in o.bound_box), 2)}
bpy.ops.wm.save_as_mainfile(filepath=os.path.join(ART, "MudlandsNpcs.blend"), copy=True)
print("MUD_SPEEDY", summary)
