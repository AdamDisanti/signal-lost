# Cavendish's mech for the Wasteland final boss (Adam, 12-05: "pacific rim meets a decepticon"; 30% bigger than the
# first code-built mech, so about 20 m tall). Low poly, flat shaded, built from the ship parts the player handed over:
#   - chest: the Reactor Core behind armoured doors that swing open for the chest laser (also the weak spot);
#   - shoulders: rocket pods (the desert's Flight Control Module) with hatches that open to fire;
#   - back: the Engine Core turbine backpack and two thrusters; Decepticon fins;
#   - left forearm: the Cooling System gauntlet (coolant tubes) for the tidal wave; right hand: a scrap claw;
#   - legs: the Mudlands' landing gear struts and heel wheels; hip: the desert fuel tank;
#   - head: Cavendish (CavendishCapybara, seated in Unity at the PilotSeat empty) behind a glass canopy, under an
#     angular Decepticon helmet with angry eye strips, a crest, little capybara ears and the Navigation Computer dish.
#
# Rigid parts on named pivots (empties), not a skinned mesh: CavendishMech.cs animates the pivots in code so every
# pose lines up with the attack timing. Every pivot has no rotation at rest; Unity imports the model facing -Z with the
# axis conversion on its root, and MechModel.cs turns it round and straightens the pivots so their local axes match
# the mech's (+X right, +Y up, +Z forward).
#
# Run inside Blender (Blender MCP: exec this file), or headless:
#   blender --background --python tools/blender/cavendish_mech.py
# Builds the scene "CavendishMech", exports the FBX for Unity, saves the .blend and renders previews.
# Units are metres; Z is up and the mech faces -Y (Blender's front view), standing on Z = 0. The mech's left is +X.
# Material names are keys: Unity replaces each with its own URP material (MechModel.cs), so colours here are previews.
import bpy, bmesh, math, os, sys
from mathutils import Vector, Matrix

HERE = os.path.dirname(os.path.abspath(__file__)) if "__file__" in globals() else None
REPO = os.environ.get("SIGNAL_LOST_REPO") or (os.path.dirname(os.path.dirname(HERE)) if HERE else os.path.expanduser("~/signal-lost"))
sys.path.insert(0, os.path.join(REPO, "tools", "blender"))
import importlib, lowkit
importlib.reload(lowkit)
from lowkit import Kit, srgb

FBX = os.path.join(REPO, "signal-lost", "Assets", "Prefabs", "Enviornment objects", "Wasteland", "Models", "CavendishMech.fbx")
ART = os.path.join(REPO, "art", "cavendish-mech")
BLEND = os.path.join(ART, "CavendishMech.blend")
SCENE = "CavendishMech"

# ---------------------------------------------------------------- materials (preview colours; keys for Unity)
PALETTE = {
    "MechGunmetal":     (srgb(58, 63, 74), 0.55, 0.6, None),
    "MechGunmetalDark": (srgb(33, 35, 42), 0.6, 0.5, None),
    "MechArmour":       (srgb(219, 214, 199), 0.5, 0.1, None),
    "MechTrim":         (srgb(237, 120, 38), 0.45, 0.2, None),
    "MechFrame":        (srgb(40, 41, 46), 0.7, 0.3, None),
    "MechSteel":        (srgb(158, 163, 171), 0.35, 0.9, None),
    "MechHazard":       (srgb(250, 204, 38), 0.5, 0.0, None),
    "MechRust":         (srgb(140, 69, 33), 0.8, 0.2, None),
    "MechRubber":       (srgb(26, 26, 28), 0.9, 0.0, None),
    "MechFur":          (srgb(117, 79, 51), 0.9, 0.0, None),
    "MechGlowTeal":     (srgb(64, 204, 191), 0.4, 0.0, srgb(64, 204, 191)),
    "MechGlowReactor":  (srgb(191, 255, 77), 0.4, 0.0, srgb(191, 255, 77)),
    "MechGlowEngine":   (srgb(255, 140, 38), 0.4, 0.0, srgb(255, 140, 38)),
    "MechGlowCoolant":  (srgb(89, 204, 255), 0.4, 0.0, srgb(89, 204, 255)),
    "MechGlowEye":      (srgb(255, 77, 38), 0.4, 0.0, srgb(255, 77, 38)),
    "MechGlass":        (srgb(153, 230, 255), 0.05, 0.0, None),
}


def make_materials():
    mats = {}
    for name, (rgb, rough, metal, emit) in PALETTE.items():
        m = bpy.data.materials.get(name) or bpy.data.materials.new(name)
        m.use_nodes = True
        p = next(n for n in m.node_tree.nodes if n.type == "BSDF_PRINCIPLED")
        p.inputs["Base Color"].default_value = (*rgb, 1.0)
        p.inputs["Roughness"].default_value = rough
        p.inputs["Metallic"].default_value = metal
        if emit is not None:
            p.inputs["Emission Color"].default_value = (*emit, 1.0)
            p.inputs["Emission Strength"].default_value = 4.0
        else:
            p.inputs["Emission Strength"].default_value = 0.0
        if name == "MechGlass":
            p.inputs["Alpha"].default_value = 0.25
            for attr, value in (("surface_render_method", "BLENDED"), ("blend_method", "BLEND")):
                try:
                    setattr(m, attr, value)
                except (AttributeError, TypeError):
                    pass
        m.diffuse_color = (*rgb, 1.0)
        mats[name] = m
    return mats


# ---------------------------------------------------------------- shape helpers (world coordinates, rest pose)

def R(pitch=0.0, yaw=0.0, roll=0.0):
    """Rotation: pitch about X (+ tips the front, -Y, up), yaw about Z, roll about Y."""
    return (Matrix.Rotation(math.radians(yaw), 3, 'Z') @ Matrix.Rotation(math.radians(pitch), 3, 'X')
            @ Matrix.Rotation(math.radians(roll), 3, 'Y'))


def ring8(w, d, ch, z):
    hw, hd = w / 2, d / 2
    c = min(ch, hw * 0.45, hd * 0.45)
    return [(-hw + c, -hd, z), (hw - c, -hd, z), (hw, -hd + c, z), (hw, hd - c, z),
            (hw - c, hd, z), (-hw + c, hd, z), (-hw, hd - c, z), (-hw, -hd + c, z)]


def cbox(k, centre, size, key, ch=0.15, taper=(1.0, 1.0), rot=None, shift=(0.0, 0.0)):
    """A box with chamfered vertical edges (the machined look). taper scales its top face; shift slides it."""
    w, d, h = size
    c = Vector(centre)
    rot = rot or Matrix.Identity(3)
    bottom = ring8(w, d, ch, -h / 2)
    top = [(x * taper[0] + shift[0], y * taper[1] + shift[1], z) for (x, y, z) in ring8(w, d, ch, h / 2)]
    k.loft([[c + rot @ Vector(p) for p in ring] for ring in (bottom, top)], lambda i: key)


def spike(k, base, tip, r, key, sides=4):
    k.tube([base, tip], [r, 0.001], sides, key)


def rod(k, a, b, r, key, sides=8):
    k.tube([a, b], [r, r], sides, key)


def mirror(v, s):
    return (v[0] * s, v[1], v[2])


# ---------------------------------------------------------------- the mech

class Mech:
    def __init__(self):
        scene = bpy.data.scenes.get(SCENE)
        if scene is not None:
            for o in list(scene.objects):
                bpy.data.objects.remove(o, do_unlink=True)
        else:
            scene = bpy.data.scenes.new(SCENE)
        self.scene = scene
        self.mats = make_materials()
        self.at = {}       # pivot name -> rest world position
        self.obj = {}      # pivot name -> empty
        root = bpy.data.objects.new("CavendishMech", None)
        root.empty_display_type = 'ARROWS'
        scene.collection.objects.link(root)
        self.at["CavendishMech"] = Vector((0, 0, 0))
        self.obj["CavendishMech"] = root

    def pivot(self, name, at, parent="CavendishMech"):
        e = bpy.data.objects.new(name, None)
        e.empty_display_type = 'PLAIN_AXES'
        e.empty_display_size = 0.6
        self.scene.collection.objects.link(e)
        e.parent = self.obj[parent]
        e.location = Vector(at) - self.at[parent]
        self.at[name] = Vector(at)
        self.obj[name] = e
        return e

    def part(self, name, pivot, build):
        k = Kit(self.mats)
        build(k)
        ob = k.finish(name, self.scene, pivot=self.at[pivot])
        ob.parent = self.obj[pivot]
        ob.location = (0, 0, 0)
        return ob


def build():
    m = Mech()
    P = m.pivot

    # ---- rig (rest pose)
    P("Hips", (0, 0, 10.2))
    for s, side in ((1, "L"), (-1, "R")):
        P("Leg" + side, (2.5 * s, 0, 10.0), "Hips")
        P("Knee" + side, (2.5 * s, 0, 5.6), "Leg" + side)
        P("Foot" + side, (2.5 * s, 0, 1.4), "Knee" + side)
    P("Waist", (0, 0, 11.0), "Hips")
    P("Chest", (0, 0, 11.0), "Waist")
    P("Reactor", (0, -2.0, 14.6), "Chest")
    P("ReactorGlow", (0, -2.0, 14.6), "Reactor")
    P("ChestMuzzle", (0, -2.7, 14.6), "Reactor")
    P("ChestDoorL", (1.45, -2.3, 14.6), "Chest")
    P("ChestDoorR", (-1.45, -2.3, 14.6), "Chest")
    P("Cockpit", (0, -0.3, 17.6), "Chest")
    P("PilotSeat", (0, -0.95, 17.75), "Cockpit")
    P("Dish", (-1.75, 0.5, 19.35), "Cockpit")
    P("Turbine", (0, 4.75, 14.2), "Chest")
    for s, side in ((1, "L"), (-1, "R")):
        P("Thruster" + side, (1.7 * s, 2.8, 12.2), "Chest")
        P("ThrusterExit" + side, (1.7 * s, 3.55, 10.75), "Thruster" + side)
        P("Pod" + side, (3.5 * s, 0.9, 18.0), "Chest")
        P("Hatch" + side, (3.5 * s, 2.15, 18.85), "Pod" + side)
        P("PodMuzzle" + side, (3.5 * s, 0.4, 19.4), "Pod" + side)
        P("Shoulder" + side, (4.6 * s, 0, 16.2), "Chest")
        P("Elbow" + side, (4.6 * s, 0, 12.4), "Shoulder" + side)
    P("CoolantMuzzle", (4.6, -0.3, 7.7), "ElbowL")
    P("Claw", (-4.6, -0.3, 8.4), "ElbowR")

    # ---- legs: landing gear struts, heel wheels, clawed feet
    for s, side in ((1, "L"), (-1, "R")):
        x = 2.5 * s

        def foot(k, x=x, s=s):
            cbox(k, (x, -0.6, 0.55), (2.5, 4.3, 1.1), "MechGunmetal", ch=0.3, taper=(0.85, 0.85))
            cbox(k, (x, -1.3, 1.12), (1.8, 2.0, 0.35), "MechArmour", ch=0.2, rot=R(pitch=-12))
            cbox(k, (x, -2.15, 1.0), (2.0, 0.22, 0.14), "MechTrim", rot=R(pitch=-12))
            for dx in (-0.8, 0.0, 0.8):  # toe claws
                cbox(k, (x + dx, -2.95, 0.4), (0.62, 1.2, 0.62), "MechGunmetalDark", ch=0.12, taper=(0.7, 0.8), rot=R(pitch=80))
                spike(k, (x + dx, -3.45, 0.42), (x + dx * 1.1, -4.15, 0.08), 0.3, "MechSteel")
            spike(k, (x, 1.3, 0.6), (x, 2.5, 0.15), 0.38, "MechSteel")  # heel spur
            k.ball((x, 0, 1.4), 0.75, "MechFrame", subdiv=1)
            out = x + 1.35 * s  # the landing-gear wheel on the outside of the heel
            k.lathe((out, 0.9, 0.68), [(0.68, -0.32), (0.68, 0.32)], 14, lambda i: "MechRubber", axis=(s, 0, 0))
            k.lathe((out, 0.9, 0.68), [(0.34, -0.4), (0.34, 0.4)], 8, lambda i: "MechSteel", axis=(s, 0, 0))
            rod(k, (x + 0.6 * s, 0.9, 0.68), (out, 0.9, 0.68), 0.16, "MechSteel")
        m.part("Foot" + side + "Mesh", "Foot" + side, foot)

        def shin(k, x=x, s=s):
            cbox(k, (x, -0.2, 3.6), (2.2, 2.3, 3.6), "MechGunmetal", ch=0.3, taper=(1.15, 1.08))
            cbox(k, (x, -1.42, 3.85), (1.6, 0.4, 3.0), "MechArmour", ch=0.15, taper=(1.2, 1.0), rot=R(pitch=6))
            cbox(k, (x, -1.62, 2.7), (1.3, 0.12, 0.22), "MechHazard", rot=R(pitch=6))
            cbox(k, (x, -1.62, 2.4), (1.3, 0.12, 0.22), "MechFrame", rot=R(pitch=6))
            cbox(k, (x, -0.2, 1.95), (2.35, 2.45, 0.3), "MechTrim", ch=0.3)
            spike(k, (x, -1.35, 5.2), (x, -2.35, 5.95), 0.5, "MechTrim")  # knee spike
            k.ball((x, 0, 5.6), 0.85, "MechFrame", subdiv=1)
            # The Mudlands' landing gear: an oleo strut down the back of the calf.
            rod(k, (x, 1.25, 1.7), (x, 1.25, 4.9), 0.3, "MechSteel")
            rod(k, (x, 1.25, 3.5), (x, 1.25, 5.1), 0.46, "MechFrame", sides=10)
            for i in range(4):
                rod(k, (x, 1.25, 3.55 + i * 0.12), (x, 1.25, 3.6 + i * 0.12), 0.5, "MechHazard" if i % 2 == 0 else "MechFrame", sides=10)
            for zz in (2.9, 4.2):  # side vents with an engine glow behind
                cbox(k, (x + 1.12 * s, -0.2, zz), (0.16, 1.3, 0.8), "MechGunmetalDark")
                cbox(k, (x + 1.19 * s, -0.2, zz), (0.05, 1.0, 0.45), "MechGlowEngine")
        m.part("Shin" + side + "Mesh", "Knee" + side, shin)

        def thigh(k, x=x, s=s):
            cbox(k, (x, 0, 7.85), (2.0, 2.0, 3.5), "MechGunmetal", ch=0.3, taper=(1.25, 1.18))
            cbox(k, (x, -1.17, 7.9), (1.5, 0.32, 2.7), "MechArmour", ch=0.12, taper=(1.15, 1.0))
            cbox(k, (x, -1.36, 8.95), (1.4, 0.1, 0.18), "MechTrim")
            cbox(k, (x + 1.08 * s, -0.5, 8.3), (0.06, 0.25, 1.6), "MechGlowTeal")
            rod(k, (x + 1.15 * s, 0.35, 9.4), (x + 1.05 * s, 0.35, 6.3), 0.2, "MechSteel")
            rod(k, (x + 1.15 * s, 0.35, 9.5), (x + 1.12 * s, 0.35, 8.0), 0.33, "MechFrame")
            cbox(k, (x, -1.0, 5.85), (1.4, 0.6, 1.0), "MechTrim", ch=0.15, rot=R(pitch=-20))  # knee cap
            k.ball((x, 0, 10.0), 1.0, "MechFrame", subdiv=1)
        m.part("Thigh" + side + "Mesh", "Leg" + side, thigh)

    # ---- hips: pelvis, Decepticon skirt plates, the fuel tank
    def hips(k):
        cbox(k, (0, 0, 10.3), (4.2, 2.6, 1.6), "MechFrame", ch=0.4, taper=(1.1, 1.0))
        cbox(k, (0, 0, 11.0), (4.9, 3.05, 0.5), "MechTrim", ch=0.4)
        cbox(k, (0, -1.6, 9.7), (2.1, 0.38, 1.9), "MechArmour", ch=0.2, taper=(1.35, 1.0), rot=R(pitch=-10))
        cbox(k, (0, -1.83, 9.4), (0.9, 0.1, 0.9), "MechGlowTeal", rot=R(pitch=-10))
        cbox(k, (0, 1.5, 9.9), (2.5, 0.32, 1.7), "MechGunmetal", ch=0.15, taper=(1.2, 1.0))
        for s in (1, -1):
            cbox(k, (2.85 * s, -0.15, 10.25), (0.38, 2.7, 2.2), "MechGunmetal", ch=0.12, taper=(1.0, 1.2), rot=R(roll=-18 * s))
            cbox(k, (2.95 * s, -0.15, 10.0), (0.1, 2.0, 0.2), "MechTrim", rot=R(roll=-16 * s))
        # The desert's fuel tank, strapped to the back of the right hip.
        k.lathe((-2.1, 1.45, 9.4), [(0.0, -0.05), (0.42, 0.1), (0.52, 0.4), (0.52, 1.3), (0.42, 1.6), (0.0, 1.75)], 10, lambda i: "MechRust")
        for zz in (9.95, 10.55):
            k.lathe((-2.1, 1.45, zz), [(0.55, 0.0), (0.55, 0.14)], 10, lambda i: "MechHazard")
    m.part("HipsMesh", "Hips", hips)

    # ---- torso: abs, the V chest, reactor housing, collar, backpack, fins
    def torso(k):
        for i, (w, d) in enumerate(((2.1, 1.9), (2.5, 2.1), (3.0, 2.3))):
            z = 11.55 + i * 0.68
            cbox(k, (0, 0, z), (w, d, 0.62), "MechFrame", ch=0.3)
            cbox(k, (0, -d / 2 - 0.08, z), (w * 0.7, 0.3, 0.52), "MechGunmetal", ch=0.08)
        cbox(k, (0, 0.1, 13.6), (4.6, 3.2, 1.2), "MechGunmetal", ch=0.4, taper=(1.15, 1.05))
        cbox(k, (0, 0.1, 15.3), (6.6, 3.9, 2.4), "MechGunmetal", ch=0.5, taper=(1.16, 1.08), shift=(0.0, -0.25))
        for s in (1, -1):
            cbox(k, (1.9 * s, -2.0, 15.25), (2.7, 0.5, 2.0), "MechArmour", ch=0.15, taper=(1.1, 1.0), shift=(0.0, 0.25), rot=R(yaw=16 * s, roll=-8 * s))
            cbox(k, (1.95 * s, -1.85, 16.3), (2.8, 0.3, 0.26), "MechTrim", rot=R(yaw=16 * s, roll=-8 * s))
            cbox(k, (1.7 * s, -2.12, 14.2), (1.4, 0.12, 0.18), "MechGlowTeal", rot=R(yaw=18 * s, roll=-14 * s))
            cbox(k, (1.7 * s, -2.1, 13.9), (1.2, 0.12, 0.14), "MechGlowTeal", rot=R(yaw=18 * s, roll=-14 * s))
            for i in range(3):  # hazard stripes along the lower chest
                cbox(k, (s * (2.4 + i * 0.32), -1.85, 13.35), (0.16, 0.2, 0.42), "MechHazard" if i % 2 == 0 else "MechFrame", rot=R(roll=30 * s))
        # The reactor's housing: a heavy ring in the middle of the chest.
        k.lathe((0, -1.55, 14.6), [(1.3, 0.0), (1.38, 0.35), (1.3, 0.7), (1.0, 0.7)], 12, lambda i: "MechFrame", axis=(0, -1, 0))
        k.lathe((0, -2.25, 14.6), [(1.39, 0.0), (1.39, 0.08)], 12, lambda i: "MechHazard", axis=(0, -1, 0))
        k.lathe((0, -1.4, 14.6), [(0.95, 0.0), (0.95, 0.1)], 12, lambda i: "MechGunmetalDark", axis=(0, -1, 0))
        # Collar, neck and the shoulder bridge.
        cbox(k, (0, 0.2, 16.9), (2.7, 2.5, 0.8), "MechFrame", ch=0.3)
        rod(k, (0, -0.3, 16.7), (0, -0.3, 17.7), 0.75, "MechSteel", sides=10)
        cbox(k, (0, 0.4, 16.55), (8.6, 2.6, 1.0), "MechGunmetal", ch=0.4, taper=(0.86, 0.9))
        cbox(k, (0, -0.95, 16.95), (3.0, 0.3, 0.22), "MechTrim")
        cbox(k, (0, 1.95, 14.8), (5.0, 0.6, 3.6), "MechFrame", ch=0.3)
        # The Engine Core backpack: a turbine housing with glowing rings, two exhaust stacks.
        k.lathe((0, 2.2, 14.2), [(1.5, 0.0), (1.75, 0.4), (1.65, 1.9), (1.35, 2.5)], 14, lambda i: "MechFrame", axis=(0, 1, 0))
        k.lathe((0, 2.7, 14.2), [(1.79, 0.0), (1.79, 0.18)], 14, lambda i: "MechGlowEngine", axis=(0, 1, 0))
        k.lathe((0, 3.7, 14.2), [(1.71, 0.0), (1.71, 0.16)], 14, lambda i: "MechGlowEngine", axis=(0, 1, 0))
        k.lathe((0, 4.65, 14.2), [(1.25, 0.0), (1.25, 0.08)], 14, lambda i: "MechSteel", axis=(0, 1, 0))
        for s in (1, -1):
            rod(k, (0.95 * s, 3.0, 15.6), (1.05 * s, 3.45, 18.1), 0.3, "MechSteel", sides=8)
            rod(k, (1.05 * s, 3.45, 18.0), (1.06 * s, 3.5, 18.35), 0.36, "MechRust", sides=8)
            # Decepticon back fins sweeping up and out.
            cbox(k, (1.9 * s, 3.3, 17.7), (0.45, 2.6, 4.4), "MechGunmetal", ch=0.15, taper=(0.8, 0.2), shift=(0.0, 1.1), rot=R(pitch=-14, roll=-20 * s))
            cbox(k, (1.97 * s, 2.2, 17.4), (0.5, 0.3, 3.6), "MechTrim", ch=0.05, taper=(1.0, 0.6), shift=(0.0, 0.9), rot=R(pitch=-14, roll=-20 * s))
            cbox(k, (2.05 * s, 3.3, 16.4), (0.5, 1.2, 0.5), "MechGlowEngine", ch=0.05, rot=R(pitch=-14, roll=-20 * s))
            # Thruster mounts.
            cbox(k, (1.7 * s, 2.5, 12.8), (1.0, 1.0, 1.0), "MechFrame", ch=0.2)
            # Pod mounts.
            cbox(k, (3.4 * s, 0.9, 17.25), (1.3, 1.5, 0.7), "MechFrame", ch=0.2)
    m.part("TorsoMesh", "Chest", torso)

    # ---- the reactor (weak spot and the laser's source), and its doors
    def cage(k):
        for i in range(6):
            a = i * math.pi / 3
            rim = Vector((math.cos(a), 0, math.sin(a)))
            rod(k, Vector((0, -1.75, 14.6)) + rim * 1.05, Vector((0, -2.35, 14.6)) + rim * 0.55, 0.07, "MechSteel", sides=5)
        k.lathe((0, -1.75, 14.6), [(1.0, 0.0), (1.0, 0.12)], 12, lambda i: "MechSteel", axis=(0, -1, 0))
    m.part("ReactorCageMesh", "Reactor", cage)
    m.part("ReactorCoreMesh", "ReactorGlow", lambda k: k.ball((0, -2.0, 14.6), 0.8, "MechGlowReactor", subdiv=2))

    for s, side in ((1, "L"), (-1, "R")):
        def door(k, s=s):
            # Swings open about its outer edge; shut, the two leave a glowing slit down the middle.
            cbox(k, (0.82 * s, -2.42, 14.6), (1.15, 0.26, 2.3), "MechArmour", ch=0.1)
            cbox(k, (0.82 * s, -2.58, 15.55), (1.1, 0.08, 0.2), "MechTrim")
            cbox(k, (0.82 * s, -2.58, 13.65), (1.1, 0.08, 0.2), "MechTrim")
            for i in range(3):
                cbox(k, (0.82 * s, -2.58, 14.3 + i * 0.3), (0.8, 0.06, 0.12), "MechHazard" if i % 2 == 0 else "MechFrame")
        m.part("ChestDoor" + side + "Mesh", "ChestDoor" + side, door)

    # ---- the head: Cavendish's canopy under an angular helmet
    def head(k):
        cbox(k, (0, 0.05, 19.25), (2.85, 2.7, 0.45), "MechGunmetal", ch=0.35, taper=(0.75, 0.8))
        cbox(k, (0, 1.2, 18.4), (2.6, 0.45, 1.7), "MechGunmetal", ch=0.15)
        for s in (1, -1):
            cbox(k, (1.32 * s, -0.05, 18.35), (0.42, 2.5, 1.7), "MechGunmetal", ch=0.12, taper=(1.0, 0.9))
            cbox(k, (1.02 * s, -1.38, 17.85), (0.6, 0.45, 0.9), "MechArmour", ch=0.1, rot=R(yaw=-24 * s))
            cbox(k, (0.95 * s, -1.48, 18.82), (0.85, 0.1, 0.15), "MechGlowEye", rot=R(roll=16 * s))  # angry eye strips
            cbox(k, (1.55 * s, -0.4, 18.4), (0.1, 0.6, 0.5), "MechGlowTeal")
            spike(k, (1.3 * s, 0.35, 19.3), (2.05 * s, 1.0, 20.15), 0.2, "MechTrim")  # horns
            k.ball((1.05 * s, 0.75, 19.5), 0.3, "MechFur", subdiv=1, squash=(1.0, 0.55, 1.15))  # little capybara ears
        cbox(k, (0, -0.55, 17.55), (1.9, 1.9, 0.38), "MechFrame", ch=0.2)
        cbox(k, (0, -1.3, 19.05), (2.7, 0.5, 0.36), "MechTrim", ch=0.1, rot=R(pitch=14))
        cbox(k, (0, 0.25, 19.75), (0.28, 2.3, 0.95), "MechGunmetal", ch=0.06, taper=(1.0, 0.35), shift=(0.0, -0.4))  # crest
        cbox(k, (0, -0.2, 19.9), (0.3, 0.9, 0.12), "MechTrim")
    m.part("HelmetMesh", "Cockpit", head)
    m.part("CanopyMesh", "Cockpit", lambda k: k.ball((0, -1.0, 18.35), 1.0, "MechGlass", subdiv=2, squash=(1.02, 0.78, 0.85)))

    def dish(k):
        # The Fog Forest's Navigation Computer: a radar dish on a mast on the helmet's right.
        rod(k, (-1.75, 0.5, 18.7), (-1.75, 0.5, 19.35), 0.08, "MechSteel", sides=6)
        k.lathe((-1.75, 0.5, 19.35), [(0.06, 0.0), (0.45, 0.08), (0.75, 0.28)], 12, lambda i: "MechArmour", axis=(0, -0.6, 0.8))
        k.ball((-1.75, 0.2, 19.75), 0.09, "MechGlowTeal", subdiv=1)
    m.part("DishMesh", "Dish", dish)

    # ---- the turbine fan and the thrusters
    def turbine(k):
        for i in range(8):
            a = i * 45
            rot = R(yaw=0, roll=a) @ R(pitch=0, yaw=25)
            cbox(k, Vector((0, 4.75, 14.2)) + R(roll=a) @ Vector((0, 0, 0.7)), (0.26, 0.06, 1.0), "MechSteel", ch=0.02, rot=rot)
        k.lathe((0, 4.75, 14.2), [(0.3, 0.0), (0.18, 0.3)], 8, lambda i: "MechGlowEngine", axis=(0, 1, 0))
    m.part("TurbineMesh", "Turbine", turbine)

    for s, side in ((1, "L"), (-1, "R")):
        def nozzle(k, s=s):
            axis = (0, 0.45, -0.9)
            c = Vector((1.7 * s, 2.8, 12.2))
            k.lathe(c, [(0.5, 0.0), (0.58, 0.45), (0.85, 1.2), (1.0, 1.65)], 12, lambda i: "MechFrame", axis=axis)
            k.lathe(c, [(0.3, 0.1), (0.7, 1.55)], 12, lambda i: "MechGlowEngine", axis=axis)
            k.lathe(c, [(0.62, -0.3), (0.62, 0.05)], 12, lambda i: "MechRust", axis=axis)
        m.part("Nozzle" + side + "Mesh", "Thruster" + side, nozzle)

    # ---- shoulder rocket pods (Flight Control Module), with hatches
    for s, side in ((1, "L"), (-1, "R")):
        x = 3.5 * s

        def pod(k, x=x, s=s):
            cbox(k, (x, 0.9, 18.15), (2.2, 2.7, 1.5), "MechGunmetal", ch=0.25, taper=(0.95, 0.9))
            cbox(k, (x + 1.15 * s, 1.1, 18.1), (0.3, 2.2, 1.0), "MechGunmetalDark", ch=0.08, taper=(1.0, 0.7), rot=R(roll=-10 * s))
            cbox(k, (x, -0.42, 18.1), (1.7, 0.12, 1.1), "MechArmour", ch=0.1)
            cbox(k, (x, -0.5, 18.45), (1.5, 0.08, 0.16), "MechTrim")
            cbox(k, (x + 1.02 * s, 0.9, 18.15), (0.1, 2.0, 0.5), "MechHazard")
            for row in range(2):  # missile tubes, noses showing
                for col in range(3):
                    cx = x + (col - 1) * 0.55
                    cy = 0.3 + row * 0.8
                    rod(k, (cx, cy, 18.55), (cx, cy - 0.12, 18.82), 0.22, "MechFrame", sides=8)
                    spike(k, (cx, cy - 0.12, 18.78), (cx, cy - 0.16, 19.05), 0.16, "MechTrim", sides=8)
        m.part("Pod" + side + "Mesh", "Pod" + side, pod)

        def hatch(k, x=x):
            cbox(k, (x, 1.0, 18.95), (2.1, 2.45, 0.22), "MechGunmetal", ch=0.25)
            cbox(k, (x, -0.1, 19.08), (1.7, 0.2, 0.06), "MechHazard")
            cbox(k, (x, 1.0, 19.08), (0.25, 2.0, 0.06), "MechTrim")
        m.part("Hatch" + side + "Mesh", "Hatch" + side, hatch)

    # ---- arms: huge pauldrons with wing-panel fins, a coolant gauntlet (left) and a scrap claw (right)
    for s, side in ((1, "L"), (-1, "R")):
        x = 4.6 * s

        def upper(k, x=x, s=s):
            k.ball((x, 0, 16.2), 1.15, "MechFrame", subdiv=1)
            cbox(k, (x, 0, 14.25), (1.9, 1.9, 3.0), "MechGunmetal", ch=0.3, taper=(1.12, 1.12))
            cbox(k, (x + 0.97 * s, 0, 13.9), (0.06, 0.9, 1.6), "MechGlowTeal")
            cbox(k, (x, -1.0, 14.3), (1.3, 0.25, 2.2), "MechArmour", ch=0.08)
            # The pauldron: a heavy angled shell over the shoulder, with Decepticon spikes swept back.
            cbox(k, (x + 0.45 * s, 0, 16.85), (3.9, 3.9, 2.0), "MechGunmetal", ch=0.55, taper=(0.68, 0.74), shift=(0.25 * s, 0.0), rot=R(roll=-16 * s))
            cbox(k, (x + 2.0 * s, -0.05, 16.3), (0.4, 3.3, 2.1), "MechArmour", ch=0.18, taper=(1.0, 0.85), rot=R(roll=-16 * s))
            cbox(k, (x + 2.23 * s, -0.05, 16.3), (0.08, 1.9, 0.4), "MechHazard", rot=R(roll=-16 * s))
            cbox(k, (x + 2.21 * s, -1.0, 16.9), (0.08, 0.7, 0.14), "MechGlowTeal", rot=R(roll=-16 * s))
            cbox(k, (x + 0.45 * s, 0, 15.9), (4.1, 4.1, 0.26), "MechTrim", ch=0.55, rot=R(roll=-16 * s))
            for i, dy in enumerate((-1.0, 0.0, 1.0)):
                base = (x + (1.0 + 0.2 * i) * s, dy, 17.55 - 0.1 * i)
                spike(k, base, (x + (1.9 + 0.35 * i) * s, dy * 1.1 + 1.6, 19.9 - 0.35 * abs(dy)), 0.34, "MechSteel")
            spike(k, (x + 1.6 * s, -1.6, 16.6), (x + 2.3 * s, -2.9, 16.9), 0.3, "MechTrim")  # a horn forward
            for i in range(3):  # Old Buzzard's wing panels, layered behind
                cbox(k, (x + (0.6 + i * 0.4) * s, 1.95 + i * 0.12, 16.6 - i * 0.3), (1.8 - i * 0.3, 0.16, 1.5), "MechArmour" if i != 1 else "MechTrim", ch=0.05, rot=R(pitch=-20, roll=-25 * s))
        m.part("UpperArm" + side + "Mesh", "Shoulder" + side, upper)

    def gauntlet(k):
        x = 4.6
        k.ball((x, 0, 12.4), 0.85, "MechFrame", subdiv=1)
        cbox(k, (x, 0, 10.75), (2.2, 2.2, 3.0), "MechGunmetal", ch=0.35, taper=(0.82, 0.82))
        for zz in (9.7, 10.6, 11.5):  # the Cooling System's glowing rings
            k.lathe((x, 0, zz), [(1.3, 0.0), (1.3, 0.18)], 12, lambda i: "MechGlowCoolant")
        for dy in (-0.55, 0.55):
            k.tube([(x + 1.1, dy, 12.0), (x + 1.3, dy, 11.0), (x + 1.2, dy, 9.6), (x + 0.85, dy, 9.2)], [0.16, 0.16, 0.16, 0.16], 6, "MechGlowCoolant")
        cbox(k, (x, 1.25, 11.2), (1.0, 0.6, 1.3), "MechSteel", ch=0.1)  # pump
        cbox(k, (x, 1.57, 11.2), (0.7, 0.06, 0.8), "MechGlowCoolant")
        # The fist.
        cbox(k, (x, -0.1, 8.6), (1.8, 1.9, 1.5), "MechFrame", ch=0.25)
        for i in range(4):
            cbox(k, (x - 0.54 + i * 0.36, -0.45, 7.95), (0.32, 0.9, 0.5), "MechGunmetalDark", ch=0.06)
        cbox(k, (x, -0.95, 8.4), (1.5, 0.2, 0.6), "MechTrim", ch=0.06)
        cbox(k, (x + 0.85, -0.3, 8.5), (0.3, 0.8, 0.7), "MechGunmetalDark", rot=R(roll=-20))
        k.lathe((x, -0.3, 7.7), [(0.55, 0.0), (0.4, 0.15)], 10, lambda i: "MechGlowCoolant", axis=(0, 0, -1))
    m.part("GauntletMesh", "ElbowL", gauntlet)

    def claw(k):
        x = -4.6
        k.ball((x, 0, 12.4), 0.85, "MechFrame", subdiv=1)
        cbox(k, (x, 0, 10.8), (2.3, 2.3, 3.0), "MechGunmetal", ch=0.35, taper=(0.85, 0.85))
        cbox(k, (x, -1.2, 10.9), (1.5, 0.25, 2.3), "MechArmour", ch=0.08)
        cbox(k, (x - 1.17, 0, 10.7), (0.06, 1.0, 1.8), "MechGlowEye")
        cbox(k, (x, -1.35, 11.7), (1.3, 0.08, 0.18), "MechTrim")
        rod(k, (x - 1.25, 0.45, 12.0), (x - 1.15, 0.45, 9.4), 0.18, "MechSteel")
        cbox(k, (x, -0.1, 8.95), (1.7, 1.7, 1.0), "MechFrame", ch=0.25)
        for dx in (-0.55, 0.0, 0.55):  # three talons
            spike(k, (x + dx, -0.4, 8.55), (x + dx * 1.35, -1.25, 7.0), 0.3, "MechSteel")
        spike(k, (x + 0.85, -0.3, 8.8), (x + 1.3, -1.0, 7.8), 0.25, "MechSteel")
        cbox(k, (x, -0.95, 9.2), (1.5, 0.2, 0.4), "MechHazard", ch=0.06)
    m.part("ClawMesh", "ElbowR", claw)
    return m


# ---------------------------------------------------------------- export and previews

def export(m):
    os.makedirs(os.path.dirname(FBX), exist_ok=True)
    os.makedirs(ART, exist_ok=True)
    scene = m.scene
    window = bpy.context.window
    if window is not None:
        window.scene = scene
    view_layer = scene.view_layers[0]
    objs = list(scene.objects)
    for ob in objs:
        ob.select_set(True)
    with bpy.context.temp_override(scene=scene, view_layer=view_layer, selected_objects=objs, active_object=m.obj["CavendishMech"]):
        bpy.ops.export_scene.fbx(filepath=FBX, use_selection=True, object_types={'EMPTY', 'MESH'},
                                 apply_scale_options='FBX_SCALE_ALL', axis_forward='-Z', axis_up='Y',
                                 bake_space_transform=False, mesh_smooth_type='FACE', use_mesh_modifiers=True,
                                 add_leaf_bones=False, bake_anim=False, path_mode='STRIP')
    bpy.ops.wm.save_as_mainfile(filepath=BLEND, copy=True)


def previews(m, shots, size=(1100, 1100)):
    scene = m.scene
    cam_data = bpy.data.cameras.get("MechPreviewCam") or bpy.data.cameras.new("MechPreviewCam")
    cam_data.lens = 40
    cam_data.clip_end = 500
    temp = []
    cam = bpy.data.objects.new("MechPreviewCamera", cam_data)
    scene.collection.objects.link(cam)
    scene.camera = cam
    temp.append(cam)
    for name, energy, rot in (("Sun", 3.4, (50, 0, -35)), ("Fill", 0.9, (60, 0, 150)), ("Rim", 1.6, (20, 0, 200))):
        data = bpy.data.lights.get("MechPreview" + name) or bpy.data.lights.new("MechPreview" + name, 'SUN')
        data.energy = energy
        light = bpy.data.objects.new("MechPreview" + name, data)
        light.rotation_euler = tuple(math.radians(a) for a in rot)
        scene.collection.objects.link(light)
        temp.append(light)
    gm = bpy.data.meshes.new("MechPreviewGround")
    bm = bmesh.new()
    bmesh.ops.create_grid(bm, x_segments=1, y_segments=1, size=80)
    bm.to_mesh(gm)
    bm.free()
    mat = bpy.data.materials.get("MechPreviewDirt") or bpy.data.materials.new("MechPreviewDirt")
    mat.use_nodes = True
    next(n for n in mat.node_tree.nodes if n.type == "BSDF_PRINCIPLED").inputs["Base Color"].default_value = (*srgb(120, 104, 88), 1)
    gm.materials.append(mat)
    ground = bpy.data.objects.new("MechPreviewGround", gm)
    scene.collection.objects.link(ground)
    temp.append(ground)
    world = bpy.data.worlds.get("MechPreviewWorld") or bpy.data.worlds.new("MechPreviewWorld")
    world.use_nodes = True
    bg = next(n for n in world.node_tree.nodes if n.type == "BACKGROUND")
    bg.inputs["Color"].default_value = (*srgb(150, 120, 105), 1)
    bg.inputs["Strength"].default_value = 0.7
    scene.world = world
    current = scene.render.engine
    engines = [i.identifier for i in bpy.types.RenderSettings.bl_rna.properties["engine"].enum_items]
    for engine in ("BLENDER_EEVEE_NEXT", "BLENDER_EEVEE", "BLENDER_WORKBENCH"):
        if engine in engines:
            scene.render.engine = engine
            break
    scene.render.resolution_x, scene.render.resolution_y = size
    out = []
    for fname, loc, at, lens in shots:
        cam_data.lens = lens
        cam.location = Vector(loc)
        cam.rotation_euler = (Vector(at) - cam.location).to_track_quat('-Z', 'Y').to_euler()
        scene.render.filepath = os.path.join(ART, fname + ".png")
        bpy.ops.render.render(write_still=True, scene=scene.name)
        out.append(scene.render.filepath)
    for o in temp:
        bpy.data.objects.remove(o, do_unlink=True)
    return out


SHOTS = [
    ("CavendishMech_front", (-14, -40, 9), (0, 0, 10.2), 40),
    ("CavendishMech_back", (22, 34, 13), (0, 0, 11), 40),
    ("CavendishMech_head", (-4, -11, 19.5), (0, -0.5, 17.6), 45),
    ("CavendishMech_low", (8, -20, 2), (0, 0, 12), 30),
]


def run(render=True):
    m = build()
    export(m)
    stats = {"objects": len(m.scene.objects), "triangles": sum(sum(len(p.vertices) - 2 for p in o.data.polygons) for o in m.scene.objects if o.type == 'MESH')}
    if render:
        stats["previews"] = previews(m, SHOTS)
    return stats


if __name__ == "__main__":
    print(run(render="--no-render" not in sys.argv))
