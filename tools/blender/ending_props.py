# Props for the ending cutscenes (Adam, 12-06; docs/cutscenes.md):
#   SkyWhale     the massive flying sea creature that bursts out of the sea and swallows Cavendish and the raft whole.
#                Parts: Body (mouth agape), WingL / WingR (pectoral fins it flies with, pivots at the shoulders),
#                Tail (flukes, pivot at the tail stock), so Unity can flap and sweep them.
#   SpaceCasino  the space casino the mechanic sets course for: a neon ring station round a domed hub, with a spire,
#                docking arms and a giant die.
# Low-poly and flat-shaded. Material names (EP_*) are keys the runtime maps onto its own URP materials (EndingProps.cs).
# Origins: the whale's at its middle (it flies), the casino's at its hub.
# Run headless:  SIGNAL_LOST_REPO=<repo> blender --background --factory-startup --python tools/blender/ending_props.py
# Writes signal-lost/Assets/Resources/SignalLostModels/{SkyWhale,SpaceCasino}.fbx and art/ending/EndingProps.blend.
import bpy, bmesh, math, os, random
from mathutils import Euler, Matrix, Vector

REPO = os.environ.get("SIGNAL_LOST_REPO") or os.path.expanduser("~/signal-lost")
OUT = os.path.join(REPO, "signal-lost", "Assets", "Resources", "SignalLostModels")
ART = os.path.join(REPO, "art", "ending")

bpy.ops.wm.read_factory_settings(use_empty=True)
scene = bpy.context.scene


def srgb(r, g, b):
    f = lambda c: c / 12.92 if c <= 0.04045 else ((c + 0.055) / 1.055) ** 2.4
    return (f(r / 255), f(g / 255), f(b / 255))


def material(name, rgb):
    m = bpy.data.materials.new(name)
    m.use_nodes = True
    p = next(n for n in m.node_tree.nodes if n.type == "BSDF_PRINCIPLED")
    p.inputs["Base Color"].default_value = (*rgb, 1.0)
    m.diffuse_color = (*rgb, 1.0)
    return m


M = {k: material(k, srgb(*c)) for k, c in {
    "EP_WhaleBack": (38, 74, 96), "EP_WhaleBelly": (196, 206, 200), "EP_WhaleMouth": (120, 40, 58), "EP_WhaleTongue": (196, 86, 100),
    "EP_Baleen": (60, 50, 44), "EP_Glow": (90, 240, 230), "EP_Eye": (16, 14, 18), "EP_Barnacle": (150, 146, 128),
    "EP_Hull": (210, 212, 220), "EP_HullDark": (70, 74, 90), "EP_Gold": (232, 182, 70), "EP_NeonPink": (255, 70, 170),
    "EP_NeonCyan": (70, 230, 255), "EP_Glass": (120, 190, 230), "EP_Felt": (30, 120, 70), "EP_Pip": (20, 20, 24),
}.items()}


class Kit:
    def __init__(self):
        self.bm = bmesh.new()
        self.keys = []

    def k(self, key):
        if key not in self.keys:
            self.keys.append(key)
        return self.keys.index(key)

    def loft(self, rings, key_of, cap_bottom=True, cap_top=True, closed=True):
        n = len(rings[0])
        verts = [[self.bm.verts.new(Vector(p)) for p in ring] for ring in rings]
        for i in range(len(rings) - 1):
            for j in range(n if closed else n - 1):
                f = self.bm.faces.new((verts[i][j], verts[i][(j + 1) % n], verts[i + 1][(j + 1) % n], verts[i + 1][j]))
                f.material_index = self.k(key_of(i, j))
        if cap_bottom:
            self.bm.faces.new(list(reversed(verts[0]))).material_index = self.k(key_of(0, 0))
        if cap_top:
            self.bm.faces.new(verts[-1]).material_index = self.k(key_of(len(rings) - 2, 0))
        return verts

    def ball(self, centre, radius, key, squash=(1, 1, 1), subdiv=1):
        ret = bmesh.ops.create_icosphere(self.bm, subdivisions=subdiv, radius=radius)
        for v in ret["verts"]:
            v.co = Vector((v.co.x * squash[0], v.co.y * squash[1], v.co.z * squash[2])) + Vector(centre)
        for f in {f for v in ret["verts"] for f in v.link_faces}:
            f.material_index = self.k(key)

    def box(self, centre, size, key, rot=(0, 0, 0)):
        ret = bmesh.ops.create_cube(self.bm, size=1.0)
        e = Euler(tuple(math.radians(a) for a in rot), 'XYZ')
        for v in ret["verts"]:
            p = Vector((v.co.x * size[0], v.co.y * size[1], v.co.z * size[2]))
            p.rotate(e)
            v.co = p + Vector(centre)
        for f in {f for v in ret["verts"] for f in v.link_faces}:
            f.material_index = self.k(key)

    def torus(self, major, minor, seg, sides, key_of, centre=(0, 0, 0)):
        rings = []
        for i in range(seg):
            a = 2 * math.pi * i / seg
            c = Vector((math.cos(a) * major, math.sin(a) * major, 0)) + Vector(centre)
            out = Vector((math.cos(a), math.sin(a), 0))
            rings.append([c + out * math.cos(2 * math.pi * s / sides) * minor + Vector((0, 0, 1)) * math.sin(2 * math.pi * s / sides) * minor for s in range(sides)])
        rings.append(rings[0])
        verts = [[self.bm.verts.new(p) for p in ring] for ring in rings[:-1]]
        verts.append(verts[0])
        for i in range(seg):
            for j in range(sides):
                f = self.bm.faces.new((verts[i][j], verts[i][(j + 1) % sides], verts[i + 1][(j + 1) % sides], verts[i + 1][j]))
                f.material_index = self.k(key_of(i, j))

    def finish(self, name, origin=(0, 0, 0)):
        bmesh.ops.remove_doubles(self.bm, verts=self.bm.verts, dist=0.0005)
        bmesh.ops.recalc_face_normals(self.bm, faces=self.bm.faces)
        for v in self.bm.verts:
            v.co -= Vector(origin)
        me = bpy.data.meshes.new(name)
        self.bm.to_mesh(me)
        self.bm.free()
        for key in self.keys:
            me.materials.append(M[key])
        for poly in me.polygons:
            poly.use_smooth = False
        ob = bpy.data.objects.new(name, me)
        scene.collection.objects.link(ob)
        ob.location = origin
        return ob


# ---------------------------------------------------------------- the sky whale (+X is forward, Z up; about 42 m long)

def whale():
    rng = random.Random(7)
    L = 42.0
    sides = 14
    # Body stations: x, half-width, half-height, centre z. The front is the open mouth.
    stations = [(19, 5.2, 4.6, 0.6), (15, 6.4, 5.6, 0.3), (9, 7.0, 6.0, 0.0), (2, 6.6, 5.6, 0.0), (-6, 5.4, 4.6, 0.2),
                (-13, 3.6, 3.0, 0.5), (-18, 2.0, 1.8, 0.7), (-21, 1.2, 1.1, 0.8)]
    kit = Kit()
    rings = []
    for x, w, h, cz in stations:
        ring = []
        for s in range(sides):
            a = 2 * math.pi * s / sides
            y, z = math.cos(a) * w, math.sin(a) * h
            if z < 0:
                z *= 0.85  # a flatter belly
            ring.append((x, y, cz + z))
        rings.append(ring)
    belly = lambda i, j: "EP_WhaleBelly" if math.sin(2 * math.pi * j / sides) < -0.35 else "EP_WhaleBack"
    verts = kit.loft(rings, belly, cap_bottom=False, cap_top=True)
    # The mouth: a gaping hollow. The front ring is pulled open, top lip up and forward, lower jaw down.
    for j, v in enumerate(verts[0]):
        s = math.sin(2 * math.pi * j / sides)
        v.co.z += 3.0 * s
        v.co.x += 1.6 * abs(s)
    throat = [(13.0, math.cos(2 * math.pi * s / sides) * 3.2, 0.3 + math.sin(2 * math.pi * s / sides) * 3.0) for s in range(sides)]
    inner = [tuple(v.co) for v in verts[0]]
    kit.loft([inner, throat], lambda i, j: "EP_WhaleMouth", cap_bottom=False, cap_top=True)
    kit.box((16.5, 0, -2.6), (5.0, 5.0, 0.6), "EP_WhaleTongue", rot=(0, -12, 0))
    for i in range(12):  # baleen plates hanging from the top lip
        a = math.pi * (0.15 + 0.7 * i / 11)
        kit.box((19.2, math.cos(a) * 4.4, 4.2 + math.sin(a) * 1.4 - 1.0), (0.3, 0.5, 2.4), "EP_Baleen")
    for side in (-1, 1):  # eyes and glowing spots down the flanks
        kit.ball((13.5, side * 6.1, 2.4), 0.8, "EP_Eye")
        for n in range(9):
            x = 10 - n * 3.2
            w = next(st[1] for st in stations if st[0] <= x + 3.5)
            kit.ball((x, side * (w * 0.92), -0.5 + (n % 2) * 1.4), 0.45 + 0.1 * (n % 3), "EP_Glow")
    for n in range(10):  # barnacle crust on the head
        kit.ball((8 + rng.uniform(0, 9), rng.uniform(-3, 3), 5.0 + rng.uniform(0, 0.8)), rng.uniform(0.3, 0.7), "EP_Barnacle", (1, 1, 0.6))
    body = kit.finish("Body")

    parts = [body]
    for side, name in ((1, "WingL"), (-1, "WingR")):
        kit = Kit()
        root = Vector((6.0, side * 6.2, -0.6))
        tip_out = 17.0
        outline = [(0, 0), (-2.0, 0.6 * tip_out), (-5.0, tip_out), (-7.5, 0.85 * tip_out), (-7.0, 0.3 * tip_out), (-4.0, 0)]
        top = [(root.x + dx, root.y + side * dy, root.z + 0.35 - dy * 0.06) for dx, dy in outline]
        bot = [(root.x + dx, root.y + side * dy, root.z - 0.35 - dy * 0.06) for dx, dy in outline]
        if side < 0:
            top, bot = list(reversed(top)), list(reversed(bot))
        kit.loft([bot, top], lambda i, j: "EP_WhaleBack", cap_bottom=True, cap_top=True)
        for n in range(3):
            kit.ball((root.x - 3.0 - n * 1.2, root.y + side * (5 + n * 4), root.z + 0.4), 0.35, "EP_Glow")
        parts.append(kit.finish(name, origin=tuple(root)))

    kit = Kit()
    stock = Vector((-20.5, 0, 0.8))
    for side in (-1, 1):
        outline = [(0, 0), (-3.0, 3.5), (-5.5, 7.5), (-3.5, 6.5), (-1.5, 2.0)]
        top = [(stock.x + dx, stock.y + side * dy, stock.z + 0.3) for dx, dy in outline]
        bot = [(stock.x + dx, stock.y + side * dy, stock.z - 0.3) for dx, dy in outline]
        if side < 0:
            top, bot = list(reversed(top)), list(reversed(bot))
        kit.loft([bot, top], lambda i, j: "EP_WhaleBack", cap_bottom=True, cap_top=True)
    parts.append(kit.finish("Tail", origin=tuple(stock)))
    return parts


# ---------------------------------------------------------------- the space casino (Z is the station's axis; about 120 m across)

def casino():
    kit = Kit()
    kit.torus(55.0, 7.0, 40, 10, lambda i, j: "EP_NeonPink" if j == 2 and i % 2 == 0 else ("EP_NeonCyan" if j == 7 and i % 2 == 1 else ("EP_Hull" if j < 5 else "EP_HullDark")))
    for i in range(6):  # spokes
        a = 2 * math.pi * i / 6
        kit.box((math.cos(a) * 30, math.sin(a) * 30, 0), (46, 3.0, 2.4), "EP_HullDark", rot=(0, 0, math.degrees(a)))
        kit.ball((math.cos(a) * 55, math.sin(a) * 55, 7.6), 1.4, "EP_Gold")
    # The hub: a gold-banded drum with a glass dome on top.
    rings = [[(math.cos(2 * math.pi * s / 16) * r, math.sin(2 * math.pi * s / 16) * r, z) for s in range(16)]
             for r, z in ((10, -14), (16, -8), (18, -2), (18, 2), (16, 6), (12, 9))]
    kit.loft(rings, lambda i, j: "EP_Gold" if i == 2 else "EP_Hull")
    kit.ball((0, 0, 9), 11.5, "EP_Glass", (1, 1, 0.7), subdiv=2)
    kit.box((0, 0, 9.5), (8, 8, 0.6), "EP_Felt")  # the card table under the dome
    # The spire, with neon bands, and the giant die at the top.
    for n in range(6):
        z = 18 + n * 8
        r = 3.2 - n * 0.35
        kit.box((0, 0, z), (r * 2, r * 2, 7.6), "EP_HullDark" if n % 2 else "EP_Hull")
        kit.box((0, 0, z + 3.9), (r * 2 + 0.6, r * 2 + 0.6, 0.6), "EP_NeonCyan" if n % 2 else "EP_NeonPink")
    die = (0, 0, 72)
    kit.box(die, (9, 9, 9), "EP_Hull", rot=(30, 20, 45))
    e = Euler((math.radians(30), math.radians(20), math.radians(45)), 'XYZ')
    for face, count in ((Vector((0, 0, 1)), 1), (Vector((1, 0, 0)), 3), (Vector((0, 1, 0)), 5), (Vector((0, -1, 0)), 2)):
        for p in range(count):
            off = Vector(((p % 3 - 1) * 2.0, (p // 3 - 0.5) * 2.0 if count > 3 else 0.0, 0))
            if face.x:
                off = Vector((0, off.x, off.y))
            elif face.y:
                off = Vector((off.x, 0, off.y))
            pos = face * 4.6 + off
            pos.rotate(e)
            kit.ball(tuple(Vector(die) + pos), 0.8, "EP_Pip")
    # Docking arms with landing lights, below the ring.
    for i in range(3):
        a = 2 * math.pi * i / 3 + 0.5
        kit.box((math.cos(a) * 26, math.sin(a) * 26, -12), (24, 2.2, 2.2), "EP_HullDark", rot=(0, 0, math.degrees(a)))
        kit.ball((math.cos(a) * 38, math.sin(a) * 38, -12), 1.6, "EP_NeonCyan")
    kit.box((0, 0, -22), (6, 6, 14), "EP_HullDark")
    return [kit.finish("Casino")]


def export(name, objects):
    os.makedirs(OUT, exist_ok=True)
    for ob in scene.objects:
        ob.select_set(ob in objects)
    bpy.context.view_layer.objects.active = objects[0]
    with bpy.context.temp_override(selected_objects=objects, active_object=objects[0]):
        bpy.ops.export_scene.fbx(filepath=os.path.join(OUT, name + ".fbx"), use_selection=True, object_types={'MESH'},
                                 apply_scale_options='FBX_SCALE_ALL', axis_forward='-Z', axis_up='Y', bake_space_transform=True,
                                 mesh_smooth_type='FACE', add_leaf_bones=False, bake_anim=False, path_mode='STRIP')
    print("EXPORTED", name, [(o.name, [round(c, 1) for c in o.dimensions], len(o.data.polygons)) for o in objects])


whale_parts = whale()
export("SkyWhale", whale_parts)
casino_parts = casino()
export("SpaceCasino", casino_parts)
for ob in casino_parts:
    ob.location.x += 150  # side by side in the .blend
os.makedirs(ART, exist_ok=True)
bpy.ops.wm.save_as_mainfile(filepath=os.path.join(ART, "EndingProps.blend"))
print("ENDING_PROPS_DONE")
