# The propeller hat (docs/propeller-hat.md): a classic six-panel beanie cap in red, green, blue and yellow with a blue
# brim, a beaded stalk on top and a two-blade blue propeller.
# Run inside Blender (Blender MCP: exec(open(path).read(), {"__file__": path}), or headless:
#   blender --background --factory-startup --python tools/blender/propeller_hat.py).
# Set SIGNAL_LOST_REPO to the checkout to write into. Two objects, each with its origin at its pivot:
#   Cap        origin at the middle of the cap's band (where it sits on the head),
#   Propeller  origin at the hub, so Unity spins it about its local up axis.
# Z is up and the brim faces -Y (Blender's front view), which lands on Unity's +Z. One FBX into
# Assets/Resources/SignalLost/PropellerHat.fbx (loaded at run time by Player/PropellerHat.cs), a pixel-art HUD icon strip
# into Assets/Resources/SignalLost/PropellerHatIcon.png, and the .blend and a preview render into art/propeller-hat.
import bpy, math, os, sys, importlib
from mathutils import Vector

REPO = os.environ.get("SIGNAL_LOST_REPO", r"C:\Users\Lawson\signal-lost")
sys.path.insert(0, os.path.join(REPO, "tools", "blender"))
import lowkit
importlib.reload(lowkit)
from lowkit import Kit, material, srgb

OUT = os.path.join(REPO, "signal-lost", "Assets", "Resources", "SignalLost")
ART = os.path.join(REPO, "art", "propeller-hat")

scene = bpy.data.scenes.get("PropellerHat") or bpy.data.scenes.new("PropellerHat")
for o in list(scene.objects):
    bpy.data.objects.remove(o, do_unlink=True)
if bpy.context.window is not None:
    bpy.context.window.scene = scene

M = {
    "HatRed": material("HatRed", srgb(214, 28, 40), rough=0.9),
    "HatGreen": material("HatGreen", srgb(40, 158, 72), rough=0.9),
    "HatBlue": material("HatBlue", srgb(30, 78, 186), rough=0.9),
    "HatYellow": material("HatYellow", srgb(246, 196, 52), rough=0.9),
    "HatStitch": material("HatStitch", srgb(240, 236, 226), rough=0.9),
    "HatBeadOrange": material("HatBeadOrange", srgb(246, 120, 40), rough=0.3),
    "HatBeadNavy": material("HatBeadNavy", srgb(40, 40, 150), rough=0.3),
    "HatBeadPink": material("HatBeadPink", srgb(246, 160, 190), rough=0.3),
    "HatProp": material("HatProp", srgb(40, 150, 226), rough=0.35),
}

R, H = 0.125, 0.105          # cap radius and dome height (m); the mechanic's head is about 0.24 m across
SIDES = 36                   # 6 panels of 6 segments
# Panels clockwise seen from above, starting at the front (-Y): red, green, blue, yellow, blue, yellow; so the front
# seam is yellow | red, as in the reference picture.
PANELS = ["HatRed", "HatGreen", "HatBlue", "HatYellow", "HatBlue", "HatYellow"]


def around(seg):
    """Angle of segment boundary seg: 0 at the front (-Y), turning clockwise seen from above (towards +X)."""
    return 2 * math.pi * seg / SIDES


def ring_point(a, r, z):
    return Vector((math.sin(a) * r, -math.cos(a) * r, z))


cap = Kit(M)
# Dome: rings from the band (z=0) up to near the crown; one material per panel.
STEPS = 7
band = 0.022                 # a short straight band under the dome
rings = [(R, 0.0), (R, band)]
for i in range(1, STEPS + 1):
    phi = (math.pi / 2) * i / STEPS
    rings.append((R * math.cos(phi) * (1 - 0.06 * math.sin(phi)), band + H * math.sin(phi)))
rings[-1] = (0.012, band + H)
for ri in range(len(rings) - 1):
    (r0, z0), (r1, z1) = rings[ri], rings[ri + 1]
    for s in range(SIDES):
        a0, a1 = around(s), around(s + 1)
        key = PANELS[s // (SIDES // 6)]
        cap.face([ring_point(a0, r0, z0), ring_point(a0, r1, z1), ring_point(a1, r1, z1), ring_point(a1, r0, z0)], key)
# Crown cap and bottom (closed so it is a solid hat).
top = rings[-1]
for s in range(SIDES):
    cap.face([ring_point(around(s), top[0], top[1]), Vector((0, 0, top[1] + 0.002)), ring_point(around(s + 1), top[0], top[1])],
             PANELS[s // (SIDES // 6)])
cap.face([ring_point(around(s), R * 0.98, 0.001) for s in range(SIDES)], "HatBlue")
# White seam stitching: thin raised strips along each panel seam.
for p in range(6):
    a = around(p * SIDES // 6)
    path = [ring_point(a, r * 1.012, z) for r, z in rings[1:-1]]
    cap.blade(path, [0.0014] * len(path), 0.001, "HatStitch", normal_hint=tuple(ring_point(a, 1, 0)))
# Brim: a curved bill out the front, sloping a little down, with a stitched edge.
BRIM_SPAN = math.radians(68)   # half the angle the bill covers
BRIM_OUT = 0.078
segs = 12
inner, outer = [], []
for i in range(segs + 1):
    a = -BRIM_SPAN + 2 * BRIM_SPAN * i / segs
    reach = BRIM_OUT * max(0.0, math.cos(a / BRIM_SPAN * math.pi / 2)) ** 0.9
    inner.append(ring_point(a, R * 0.97, 0.004))
    outer.append(ring_point(a, R + reach, 0.004 - 0.022 * (reach / BRIM_OUT)))
T = 0.006
for i in range(segs):
    a, b, c, d = inner[i], inner[i + 1], outer[i + 1], outer[i]
    up = Vector((0, 0, T))
    cap.face([a + up, b + up, c + up, d + up], "HatBlue")
    cap.face([d, c, b, a], "HatBlue")
    cap.face([d, c, c + up, d + up], "HatBlue")
    # One stitched line round the bill's edge.
    e0, e1 = d.lerp(a, 0.12) + up * 1.15, c.lerp(b, 0.12) + up * 1.15
    cap.blade([e0, e1], [0.0016, 0.0016], 0.0006, "HatStitch", normal_hint=(0, 0, 1))
cap.face([inner[0], inner[0] + Vector((0, 0, T)), outer[0] + Vector((0, 0, T)), outer[0]], "HatBlue")
cap.face([outer[-1], outer[-1] + Vector((0, 0, T)), inner[-1] + Vector((0, 0, T)), inner[-1]], "HatBlue")
# Stalk: three beads stacked on the crown, then the hub sits on top.
crown = band + H
cap.ball((0, 0, crown + 0.012), 0.012, "HatBeadPink", subdiv=1)
cap.ball((0, 0, crown + 0.034), 0.012, "HatBeadNavy", subdiv=1)
cap.ball((0, 0, crown + 0.056), 0.012, "HatBeadOrange", subdiv=1)
cap.tube([(0, 0, crown), (0, 0, crown + 0.07)], [0.004, 0.004], 6, "HatStitch")
HUB_Z = crown + 0.074

# Chin strap (12-06, Lawson: "a chin strap ... that holds the hat onto the players head"): a leather strap from the band
# on each side, down past the cheeks and under the chin, with a little buckle on the left. It is shaped round the
# mechanic's head as the hat wears it (Player/MechanicModel.cs: the hat at 2.2x, its band 0.055 m above the middle of a
# head 0.53 x 0.49 x 0.49 m), so in hat units the head is an ellipsoid centred just below and in front of the band.
M["HatStrap"] = material("HatStrap", srgb(58, 42, 34), rough=0.75)
M["HatBuckle"] = material("HatBuckle", srgb(206, 200, 184), rough=0.35, metal=0.8)
HEAD_SCALE = 2.2
HEAD_C = Vector((0.0, -0.02 / HEAD_SCALE, -0.055 / HEAD_SCALE))          # head centre (hat units; front is -Y)
HEAD_A, HEAD_B = 0.265 / HEAD_SCALE * 1.07, 0.245 / HEAD_SCALE * 1.07   # half width and half height, just proud of the skin
STRAP_W, STRAP_T = 0.0085, 0.0028                                         # half width (along Y) and thickness
STRAP_END = math.radians(108)                                             # tucks up inside the band on each side


def strap_point(t):
    """t from -STRAP_END (right cheek) through 0 (under the chin) to +STRAP_END (left cheek); and its outward normal."""
    p = HEAD_C + Vector((HEAD_A * math.sin(t), 0.0, -HEAD_B * math.cos(t)))
    n = Vector((math.sin(t) / HEAD_A, 0.0, -math.cos(t) / HEAD_B)).normalized()
    return p, n


steps = 24
Yw = Vector((0, STRAP_W, 0))
rings_s = []
for i in range(steps + 1):
    p, n = strap_point(-STRAP_END + 2 * STRAP_END * i / steps)
    o, inn = p + n * STRAP_T, p - n * STRAP_T
    rings_s.append((o - Yw, o + Yw, inn + Yw, inn - Yw))
for i in range(steps):
    a, b = rings_s[i], rings_s[i + 1]
    for k in range(4):
        cap.face([a[k], a[(k + 1) % 4], b[(k + 1) % 4], b[k]], "HatStrap")
# The buckle, a square frame on the left cheek (Blender +X is the wearer's left).
p, n = strap_point(math.radians(58))
side = Vector((0, 1, 0)).cross(n).normalized()
from mathutils import Matrix
rot = Matrix((side, Vector((0, 1, 0)), n)).transposed()
for dx, dy, sx, sy in ((0.0085, 0, 0.0028, 0.024), (-0.0085, 0, 0.0028, 0.024), (0, 0.0105, 0.017, 0.003), (0, -0.0105, 0.017, 0.003)):
    cap.box(p + n * 0.0038 + side * dx + Vector((0, dy, 0)), (sx, sy, 0.0026), "HatBuckle", rot=rot)

prop = Kit(M)
prop.lathe((0, 0, HUB_Z), [(0.010, -0.006), (0.012, 0.0), (0.008, 0.008)], 10, lambda i: "HatProp")
SPAN = 0.17
for side in (1, -1):
    path = [(side * x, 0, HUB_Z + 0.002) for x in (0.008, 0.04, 0.09, 0.14, 0.16, SPAN)]
    widths = [0.008, 0.02, 0.026, 0.024, 0.017, 0.006]
    # Opposite pitch on each blade, so it reads as a propeller rather than a flat bar.
    prop.blade(path, widths, 0.0025, "HatProp", normal_hint=(0, side * 0.35, 1))

cap_ob = cap.finish("Cap", scene, (0, 0, 0))
prop_ob = prop.finish("Propeller", scene, (0, 0, HUB_Z))
objs = [cap_ob, prop_ob]

os.makedirs(OUT, exist_ok=True)
os.makedirs(ART, exist_ok=True)
for other in scene.objects:
    other.select_set(other in objs)
with bpy.context.temp_override(selected_objects=objs, active_object=objs[0], scene=scene):
    bpy.ops.export_scene.fbx(filepath=os.path.join(OUT, "PropellerHat.fbx"), use_selection=True, object_types={'MESH'},
                             apply_scale_options='FBX_SCALE_ALL', axis_forward='-Z', axis_up='Y', bake_space_transform=True,
                             mesh_smooth_type='FACE', add_leaf_bones=False, bake_anim=False, path_mode='STRIP')

# Preview render (workbench, material colours) from the front three-quarter view.
cam_data = bpy.data.cameras.new("HatCam")
cam = bpy.data.objects.new("HatCam", cam_data)
scene.collection.objects.link(cam)
cam.location = (0.42, -0.5, 0.36)
direction = Vector((0, 0, 0.08)) - cam.location
cam.rotation_euler = direction.to_track_quat('-Z', 'Y').to_euler()
cam_data.lens = 50
scene.camera = cam
scene.render.engine = 'BLENDER_WORKBENCH'
scene.display.shading.light = 'STUDIO'
scene.display.shading.color_type = 'MATERIAL'
scene.display.shading.show_object_outline = True
scene.render.resolution_x = scene.render.resolution_y = 700
scene.render.filepath = os.path.join(ART, "PropellerHat_preview.png")
bpy.ops.render.render(write_still=True, scene=scene.name)

# Pixel-art HUD icon (12-06): the same model drawn tiny with no smoothing. Each pixel takes the exact colour of its
# material (from a flat-lit pass) at one of three shades (from a studio-lit pass), with a dark outline round the
# silhouette. FRAMES frames with the propeller turned a little further each time (a two-blade propeller repeats every
# 180 degrees), side by side in one strip, so the HUD can spin it.
import numpy as np
ICON, FRAMES = 48, 4
cam_data.type = 'ORTHO'
cam_data.ortho_scale = 0.47
cam.location = (0.4, -0.55, 0.42)
direction = Vector((0, 0, 0.11)) - cam.location
cam.rotation_euler = direction.to_track_quat('-Z', 'Y').to_euler()
scene.render.resolution_x = scene.render.resolution_y = ICON
scene.render.film_transparent = True
scene.display.render_aa = 'OFF'
scene.display.shading.show_object_outline = False
scene.display.shading.show_cavity = False
scene.display.shading.show_specular_highlight = False
scene.view_settings.view_transform = 'Standard'
scene.render.image_settings.file_format = 'PNG'
scene.render.image_settings.color_mode = 'RGBA'


def to_srgb(c):
    return [((x * 12.92) if x <= 0.0031308 else (1.055 * x ** (1 / 2.4) - 0.055)) for x in c]


bases = np.array([to_srgb(m.diffuse_color[:3]) for m in M.values()])
SHADES = np.array([0.68, 0.88, 1.08])
OUTLINE = np.array([0.1, 0.09, 0.16, 1.0])
tmp = os.path.join(ART, "_icon_frame.png")


def shot(light):
    scene.display.shading.light = light
    scene.render.filepath = tmp
    bpy.ops.render.render(write_still=True, scene=scene.name)
    img = bpy.data.images.load(tmp)
    px = np.array(img.pixels[:]).reshape(ICON, ICON, 4)  # rows bottom to top, in sRGB (Standard view)
    bpy.data.images.remove(img)
    return px


# Thicker blades for the icon only, so they read at this size (the game model keeps its thin ones).
prop_ob.scale = (1.0, 1.35, 2.2)
strip = np.zeros((ICON, ICON * FRAMES, 4))
rest = prop_ob.rotation_euler.z
for f in range(FRAMES):
    prop_ob.rotation_euler.z = rest + math.pi * f / FRAMES
    flat, lit = shot('FLAT'), shot('STUDIO')
    solid = flat[:, :, 3] > 0.5
    # Drop lone pixels (a blade tip seen edge on).
    n = np.zeros(solid.shape, int)
    n[1:, :] += solid[:-1, :]; n[:-1, :] += solid[1:, :]; n[:, 1:] += solid[:, :-1]; n[:, :-1] += solid[:, 1:]
    solid &= n > 0
    which = np.argmin(((flat[:, :, None, :3] - bases[None, None]) ** 2).sum(-1), axis=-1)
    base = bases[which]
    ratio = lit[:, :, :3].mean(-1) / np.maximum(flat[:, :, :3].mean(-1), 1e-3)
    ratio = ratio / np.median(ratio[solid]) if solid.any() else ratio
    shade = SHADES[np.argmin(np.abs(ratio[:, :, None] - SHADES[None, None]), axis=-1)]
    out = np.zeros_like(flat)
    out[:, :, :3] = np.clip(base * shade[:, :, None], 0, 1)
    out[:, :, 3] = 1.0
    out[~solid] = 0
    grown = solid.copy()
    grown[1:, :] |= solid[:-1, :]; grown[:-1, :] |= solid[1:, :]; grown[:, 1:] |= solid[:, :-1]; grown[:, :-1] |= solid[:, 1:]
    out[grown & ~solid] = OUTLINE
    strip[:, f * ICON:(f + 1) * ICON] = out
os.remove(tmp)
prop_ob.rotation_euler.z = rest
prop_ob.scale = (1, 1, 1)
scene.display.shading.light = 'STUDIO'
icon = bpy.data.images.new("PropellerHatIcon", ICON * FRAMES, ICON, alpha=True)
icon.colorspace_settings.name = 'sRGB'
icon.pixels[:] = strip.reshape(-1).tolist()
icon.filepath_raw = os.path.join(OUT, "PropellerHatIcon.png")
icon.file_format = 'PNG'
icon.save()
bpy.data.images.remove(icon)
bpy.data.objects.remove(cam, do_unlink=True)

bpy.ops.wm.save_as_mainfile(filepath=os.path.join(ART, "PropellerHat.blend"), copy=True)
tris = sum(sum(len(p.vertices) - 2 for p in o.data.polygons) for o in objs)
print("PROPELLER_HAT", {"objects": [o.name for o in objs], "tris": tris, "hub_z": round(HUB_Z, 3)})
