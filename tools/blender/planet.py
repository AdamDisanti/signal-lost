# The planet seen from space in the opening and the ending (Adam, 12-06 playtest; docs/cutscenes.md):
# "our islands, stylised". A low-poly ocean world with the five islands the game visits, each recognisable from orbit:
#   Meadow (Crash Meadow: grass, darker woods, a pond)   Desert (dunes in bands, red mesas)
#   Crystal Caves (blue-grey rock, glowing crystal spires)   Mudlands (brown mud, olive swamp, dark pools)
#   Wasteland (rust and ash, a scorched crater with embers)
# plus a scatter of tiny islets, beaches, shallows, polar ice caps and a separate drifting cloud layer.
# Radius 1 (Unity scales it). Objects: Surface (the ground and sea), Clouds (Unity turns it slowly), and five markers
# Mark_<Island> (a tiny triangle at each island's centre, so Unity can turn an island toward the camera; removed at
# runtime). Material names (PL_*) are keys EndingProps maps onto its own URP materials. The atmosphere rim is Unity's.
# Run headless:  SIGNAL_LOST_REPO=<repo> blender --background --factory-startup --python tools/blender/planet.py
# Writes signal-lost/Assets/Resources/SignalLostModels/Planet.fbx, art/ending/Planet.blend and art/ending/Planet_*.png.
import bpy, bmesh, math, os, random
from mathutils import Vector, noise

REPO = os.environ.get("SIGNAL_LOST_REPO") or os.path.expanduser("~/signal-lost")
OUT = os.path.join(REPO, "signal-lost", "Assets", "Resources", "SignalLostModels")
ART = os.path.join(REPO, "art", "ending")

bpy.ops.wm.read_factory_settings(use_empty=True)
scene = bpy.context.scene
random.seed(1206)


def srgb(r, g, b):
    f = lambda c: c / 12.92 if c <= 0.04045 else ((c + 0.055) / 1.055) ** 2.4
    return (f(r / 255), f(g / 255), f(b / 255))


COLOURS = {
    "PL_Deep": (22, 62, 112), "PL_Sea": (30, 86, 140), "PL_Shallow": (46, 150, 170), "PL_Reef": (96, 196, 190),
    "PL_Sand": (232, 210, 150), "PL_Grass": (102, 168, 70), "PL_Forest": (50, 112, 52), "PL_Pond": (60, 140, 170),
    "PL_Dune": (224, 168, 92), "PL_DuneDark": (196, 134, 70), "PL_Mesa": (176, 82, 52),
    "PL_Rock": (110, 120, 150), "PL_RockDark": (74, 80, 112), "PL_Crystal": (150, 110, 255),
    "PL_Mud": (112, 82, 54), "PL_Swamp": (96, 110, 52), "PL_Pool": (44, 58, 40), "PL_MudShore": (140, 112, 76),
    "PL_Rust": (140, 84, 58), "PL_Ash": (84, 78, 76), "PL_Scorch": (40, 34, 34), "PL_Ember": (255, 110, 30),
    "PL_Ice": (236, 244, 250), "PL_Cloud": (255, 255, 255), "PL_Marker": (255, 0, 255),
}


def material(name, rgb):
    m = bpy.data.materials.new(name)
    m.use_nodes = True
    p = next(n for n in m.node_tree.nodes if n.type == "BSDF_PRINCIPLED")
    p.inputs["Base Color"].default_value = (*rgb, 1.0)
    m.diffuse_color = (*rgb, 1.0)
    return m


MATS = {k: material(k, srgb(*c)) for k, c in COLOURS.items()}


def direction(lat, lon):
    la, lo = math.radians(lat), math.radians(lon)
    return Vector((math.cos(la) * math.cos(lo), math.cos(la) * math.sin(lo), math.sin(la)))


def angle_deg(a, b):
    return math.degrees(a.angle(b, 0.0))


# The five, grouped on one face of the world so most of them show at once (lat, lon, angular radius in degrees).
ISLANDS = [
    ("Meadow", 8, 0, 16.0),
    ("Desert", -20, 46, 20.0),
    ("Caves", 42, 36, 14.0),
    ("Mudlands", -24, -42, 18.0),
    ("Wasteland", 38, -46, 16.0),
]
# Tiny islets elsewhere, so the far side isn't empty sea.
ISLETS = []
while len(ISLETS) < 14:
    lat, lon = random.uniform(-55, 55), random.uniform(-180, 180)
    d = direction(lat, lon)
    if all(angle_deg(d, direction(i[1], i[2])) > i[3] + 14 for i in ISLANDS) and all(angle_deg(d, j[0]) > 12 for j in ISLETS):
        ISLETS.append((d, random.uniform(2.5, 5.0), random.random() < 0.5))

CENTRES = [(name, direction(lat, lon), r, k) for k, (name, lat, lon, r) in enumerate(ISLANDS)]


def lobes(c, r, k):
    """An island is a few overlapping blobs round its centre, so no coast is a circle."""
    rng = random.Random(77 + k)
    side = c.orthogonal().normalized()
    other = c.cross(side).normalized()
    out = [(c, r * 0.72)]
    for i in range(4):
        a = rng.uniform(0, 2 * math.pi)
        off = math.radians(r * rng.uniform(0.35, 0.7))
        out.append(((c + (side * math.cos(a) + other * math.sin(a)) * math.tan(off)).normalized(), r * rng.uniform(0.38, 0.6)))
    return out


LOBES = {name: lobes(c, r, k) for name, c, r, k in CENTRES}


def fbm(p, octaves=3):
    total, amp, freq = 0.0, 1.0, 1.0
    for _ in range(octaves):
        total += amp * noise.noise(p * freq)
        amp *= 0.5
        freq *= 2.0
    return total


def land(v):
    """(height, biome) at a unit direction: height > 0 is land (1 at an island's heart), < 0 sea depth."""
    best, biome = -1.0, None
    w = (v + 0.06 * noise.noise_vector(v * 4.0) + 0.02 * noise.noise_vector(v * 13.0)).normalized()  # ragged coasts
    for name, c, r, k in CENTRES:
        seed = Vector((k * 7.1, k * 3.3, k * 5.7))
        wobble = 1.0 + 0.3 * fbm(w * 3.0 + seed) + 0.12 * noise.noise(w * 11.0 + seed)
        for lc, lr in LOBES[name]:
            f = (1.0 - angle_deg(w, lc) / max(lr * wobble, 1.0)) * (lr / (r * 0.72))
            if f > best:
                best, biome = f, name
    for k, (c, r, sandy) in enumerate(ISLETS):
        seed = Vector((k * 2.9, 40.0, k * 1.7))
        edge = r * (1.0 + 0.3 * noise.noise(v * 9.0 + seed))
        f = 1.0 - angle_deg(v, c) / max(edge, 0.5)
        if f > best:
            best, biome = f, "IsletSand" if sandy else "Islet"
    return best, biome


def latitude(v):
    return math.degrees(math.asin(max(-1.0, min(1.0, v.z))))


def ice(v):
    return abs(latitude(v)) > 67.0 + 5.0 * noise.noise(v * 4.0 + Vector((9, 9, 9)))


def relief(v, h, biome):
    """Extra radius for land (stylised, a few percent at most)."""
    if h <= 0.0:
        return 0.0
    n = noise.noise(v * 14.0)
    if biome == "Meadow":
        return 0.004 + 0.012 * h + 0.004 * max(0.0, n)
    if biome == "Desert":
        mesa = noise.noise(v * 9.0 + Vector((3, 1, 4)))
        return 0.004 + 0.006 * h + (0.014 if mesa > 0.35 and h > 0.25 else 0.0)
    if biome == "Caves":
        return 0.005 + 0.022 * h * h + 0.006 * abs(n)
    if biome == "Mudlands":
        return 0.003 + 0.004 * h
    if biome == "Wasteland":
        return 0.004 + 0.014 * h + 0.008 * abs(n)
    return 0.003 + 0.006 * h


def face_material(v, h, biome):
    if ice(v) and h < 0.5:
        return "PL_Ice"
    if h <= 0.0:
        if h > -0.12:
            return "PL_Reef"
        if h > -0.45:
            return "PL_Shallow"
        return "PL_Deep" if fbm(v * 2.5 + Vector((5, 5, 5)), 2) > 0.1 else "PL_Sea"
    shore = h < 0.14
    n = fbm(v * 9.0 + Vector((1, 2, 3)), 2)
    if biome == "Meadow":
        if shore: return "PL_Sand"
        if 0.55 < h < 0.75 and noise.noise(v * 20.0) > 0.2: return "PL_Pond"
        return "PL_Forest" if n > 0.15 else "PL_Grass"
    if biome == "Desert":
        if shore: return "PL_Sand"
        mesa = noise.noise(v * 9.0 + Vector((3, 1, 4)))
        if mesa > 0.35 and h > 0.25: return "PL_Mesa"
        band = math.sin((v.x * 3.0 + v.y * 5.0 + v.z * 2.0) * 22.0 + 3.0 * n)
        return "PL_DuneDark" if band > 0.35 else "PL_Dune"
    if biome == "Caves":
        if shore: return "PL_Sand"
        if noise.noise(v * 26.0 + Vector((2, 7, 1))) > 0.38: return "PL_Crystal"
        return "PL_RockDark" if n > 0.1 else "PL_Rock"
    if biome == "Mudlands":
        if shore: return "PL_MudShore"
        if n > 0.35: return "PL_Pool"
        return "PL_Swamp" if n > -0.05 else "PL_Mud"
    if biome == "Wasteland":
        if shore: return "PL_Ash"
        if h > 0.62: return "PL_Ember" if noise.noise(v * 40.0) > 0.35 else "PL_Scorch"
        return "PL_Ash" if n > 0.1 else "PL_Rust"
    if biome == "IsletSand":
        return "PL_Sand"
    return "PL_Sand" if shore else "PL_Grass"


def new_object(name, bm, keys):
    me = bpy.data.meshes.new(name)
    bm.to_mesh(me)
    bm.free()
    for k in keys:
        me.materials.append(MATS[k])
    ob = bpy.data.objects.new(name, me)
    scene.collection.objects.link(ob)
    return ob


def surface():
    bm = bmesh.new()
    bmesh.ops.create_icosphere(bm, subdivisions=6, radius=1.0)
    heights = {}
    for vert in bm.verts:
        d = vert.co.normalized()
        h, biome = land(d)
        heights[vert.index] = (h, biome)
        r = 1.0 + relief(d, h, biome)
        if ice(d):
            r = max(r, 1.004 + 0.004 * max(0.0, noise.noise(d * 10.0)))
        vert.co = d * r
    keys = []
    for f in bm.faces:
        c = f.calc_center_median().normalized()
        h = sum(heights[v.index][0] for v in f.verts) / len(f.verts)
        _, biome = land(c)
        key = face_material(c, h, biome)
        if key not in keys:
            keys.append(key)
        f.material_index = keys.index(key)

    # Crystal spires on the Caves island: thin glowing pyramids standing out of the rock.
    name, c, r, _ = next(i for i in CENTRES if i[0] == "Caves")
    if "PL_Crystal" not in keys:
        keys.append("PL_Crystal")
    crystal = keys.index("PL_Crystal")
    placed = 0
    while placed < 22:
        d = (c + Vector((random.uniform(-1, 1), random.uniform(-1, 1), random.uniform(-1, 1))) * math.radians(r) * 0.8).normalized()
        h, biome = land(d)
        if biome != "Caves" or h < 0.2:
            continue
        base = 1.0 + relief(d, h, biome) - 0.002
        tall = random.uniform(0.012, 0.03)
        side = d.orthogonal().normalized()
        other = d.cross(side).normalized()
        w = random.uniform(0.003, 0.006)
        ring = [bm.verts.new(d * base + (side * math.cos(a) + other * math.sin(a)) * w) for a in (0, 2.1, 4.2)]
        tip = bm.verts.new(d * (base + tall) + side * random.uniform(-0.004, 0.004))
        for i in range(3):
            bm.faces.new((ring[i], ring[(i + 1) % 3], tip)).material_index = crystal
        placed += 1
    bm.normal_update()
    return new_object("Surface", bm, keys)


def clouds():
    bm = bmesh.new()
    bmesh.ops.create_icosphere(bm, subdivisions=5, radius=1.035)
    drop = []
    for f in bm.faces:
        c = f.calc_center_median().normalized()
        swirl = Vector((c.x + 0.4 * noise.noise(c * 2.0), c.y, c.z * 1.6))
        value = fbm(swirl * 4.0 + Vector((11, 4, 2)), 3) + 0.15 * math.cos(math.radians(latitude(c)) * 3.0)
        for _, centre, r, _ in CENTRES:  # keep the five islands mostly clear
            value -= 0.6 * max(0.0, 1.0 - angle_deg(c, centre) / (r * 0.9))
        if value < 0.36:
            drop.append(f)
    bmesh.ops.delete(bm, geom=drop, context='FACES_ONLY')
    bmesh.ops.delete(bm, geom=[v for v in bm.verts if not v.link_faces], context='VERTS')
    for f in bm.faces:
        f.material_index = 0
    return new_object("Clouds", bm, ["PL_Cloud"])


def markers():
    obs = []
    for name, c, r, _ in CENTRES:
        bm = bmesh.new()
        side = c.orthogonal().normalized() * 0.001
        other = c.cross(side).normalized() * 0.001
        bm.faces.new([bm.verts.new(c * 0.9 + s) for s in (side, other, -side)])
        obs.append(new_object("Mark_" + name, bm, ["PL_Marker"]))
    return obs


def export(name, objects):
    os.makedirs(OUT, exist_ok=True)
    for ob in scene.objects:
        ob.select_set(ob in objects)
    bpy.context.view_layer.objects.active = objects[0]
    with bpy.context.temp_override(selected_objects=objects, active_object=objects[0]):
        bpy.ops.export_scene.fbx(filepath=os.path.join(OUT, name + ".fbx"), use_selection=True, object_types={'MESH'},
                                 apply_scale_options='FBX_SCALE_ALL', axis_forward='-Z', axis_up='Y', bake_space_transform=True,
                                 mesh_smooth_type='FACE', add_leaf_bones=False, bake_anim=False, path_mode='STRIP')
    print("EXPORTED", name, [(o.name, len(o.data.polygons)) for o in objects])


def preview(objects, file, lat, lon):
    """A quick flat-colour still for the docs and review (workbench)."""
    cam_data = bpy.data.cameras.new("PreviewCam")
    cam_data.lens = 50
    cam = bpy.data.objects.new("PreviewCam", cam_data)
    scene.collection.objects.link(cam)
    d = direction(lat, lon)
    cam.location = d * 4.2
    cam.rotation_euler = (-d).to_track_quat('-Z', 'Y').to_euler()
    scene.camera = cam
    scene.render.engine = 'BLENDER_WORKBENCH'
    scene.display.shading.light = 'STUDIO'
    scene.display.shading.color_type = 'MATERIAL'
    scene.display.shading.show_shadows = False
    scene.render.resolution_x = scene.render.resolution_y = 900
    scene.world = scene.world or bpy.data.worlds.new("World")
    scene.render.film_transparent = False
    scene.render.filepath = os.path.join(ART, file)
    bpy.ops.render.render(write_still=True)
    bpy.data.objects.remove(cam)


surface_ob = surface()
clouds_ob = clouds()
marks = markers()
export("Planet", [surface_ob, clouds_ob] + marks)
os.makedirs(ART, exist_ok=True)
bpy.ops.wm.save_as_mainfile(filepath=os.path.join(ART, "Planet.blend"))
if os.environ.get("PLANET_PREVIEW", "1") == "1":
    preview([surface_ob, clouds_ob], "Planet_islands.png", 10, 0)
    preview([surface_ob, clouds_ob], "Planet_far.png", 0, 180)
