# Desert revamp, Act 2 (docs/desert-revamp.md, 12-05 space rework): Vrenn's Skimmer, the light hover tank that
# replaces Marshal Mo's go-kart. Lawson: "replace the car with a floating alien tank ... im leaning towards a lighter
# design". 12-07 restyle (Lawson: "more in line with the destiny 2 sparrow and coming to a sort of point at the front.
# also the side thrusters currently look like pencils"): an original long, low dart of a hull with a needle nose and
# swept strakes, a rider's saddle, a twin-nozzle ion drive at the tail, a laser cannon on the nose, two small bolt-on lift
# pods under the bow and two bolt-on side thrusters (jet nacelles, which also hold the stern up) on the ends of the
# manifold. Low poly, flat shaded, weathered bronze and graphite with teal glow.
#
# Run in a live Blender through the Blender MCP: exec(open(path).read(), {"__name__": "__main__", "__file__": path}),
# or headless: blender --background --factory-startup --python tools/blender/desert_skimmer.py
# It reuses desert_scenery.py's kit and desert_gokart.py's helpers, builds into its own scene "DesertSkimmer" and exports
# one FBX per part next to the other desert scenery.
#
# Units are metres, Z up, +Y is the front. The hull's origin is its middle on the ground (it rests on the wreck cradle).
# Every other part's origin is its socket on the hull (SOCKETS below): Unity local = (x, z, y) of these coordinates.
# The pods and side thrusters have their bolt flange on +X (outward on the right). The left bow pod is the right one
# turned 180 about Z; the left side thruster is the right one rolled 180 about Y (its intake must still face forward).
import bpy, bmesh, math, os, random
from mathutils import Vector, Matrix

REPO = os.environ.get("SIGNAL_LOST_REPO", r"C:\Users\Lawson\signal-lost")
_here = os.path.dirname(os.path.abspath(__file__)) if "__file__" in globals() else os.path.join(REPO, "tools", "blender")
_src = open(os.path.join(_here, "desert_scenery.py"), encoding="utf-8").read()
exec(_src.split("# ---------------------------------------------------------------- build, export, preview")[0])
_kart = open(os.path.join(_here, "desert_gokart.py"), encoding="utf-8").read()
exec(_kart[_kart.index("def beam("):_kart.index("# ---------------------------------------------------------------- the layout")])

if bpy.context.window is not None:
    scene = bpy.data.scenes.get("DesertSkimmer") or bpy.data.scenes.new("DesertSkimmer")
    bpy.context.window.scene = scene
else:
    scene = bpy.context.scene
for o in list(scene.objects):
    bpy.data.objects.remove(o, do_unlink=True)

M.update({
    "DS_SkimHull":  material("DS_SkimHull",  srgb(190, 112, 56), rough=0.5),
    "DS_SkimSand":  material("DS_SkimSand",  srgb(214, 188, 146), rough=0.6),
    "DS_SkimDark":  material("DS_SkimDark",  srgb(48, 50, 58), rough=0.45),
    "DS_SkimTrim":  material("DS_SkimTrim",  srgb(176, 150, 96), rough=0.35),
    "DS_SkimScorch": material("DS_SkimScorch", srgb(34, 28, 26), rough=0.9),
    "DS_SkimGlow":  material("DS_SkimGlow",  srgb(70, 236, 214), rough=0.2, emit=srgb(70, 236, 214)),
    "DS_SkimLeather": material("DS_SkimLeather", srgb(92, 58, 40), rough=0.8),
    "DS_Steel":     material("DS_Steel",     srgb(206, 210, 214), rough=0.3),
    "DS_Rubber":    material("DS_Rubber",    srgb(22, 22, 24), rough=0.9),
    "DS_LaserGlow": material("DS_LaserGlow", srgb(90, 240, 255), rough=0.2, emit=srgb(90, 240, 255)),
})

# ---------------------------------------------------------------- the layout (Blender coordinates)
NOSE_Y = 1.6                                    # the needle nose's tip
STRAKE_X, STRAKE_Y = 0.5, -0.3                  # where each swept strake's leading edge meets its side thruster's intake
BELLY = 0.28                                    # the fuselage's underside, resting on the cradle
FRONT_POD_L, FRONT_POD_W, FRONT_POD_H = 0.62, 0.3, 0.24   # lift pods: length (along Y), width (across X), height
REAR_POD_L, REAR_POD_W, REAR_POD_H = 0.88, 0.34, 0.33    # the side thrusters (12-07): length, bolt-face width, height
FRONT_PCD, REAR_PCD = 0.075, 0.085              # bolt circles (radius) on the pods' outer side plates
PLATE = 0.006                                   # the bolt plate's thickness out from the pod's side; bolts stand on it
FRONT_POD = Vector((0.26, 0.78, 0.2))
MANIFOLD_Y, MANIFOLD_Z, MANIFOLD_HALF = -0.75, 0.36, 0.56
REAR_POD = Vector((0.62, MANIFOLD_Y, 0.26))
THRUSTER = Vector((0, -1.02, 0.46))
SADDLE = Vector((0, -0.32, 0.62))
YOKE = Vector((0, 0.28, 0.62))
TURRET_PIVOT = Vector((0, 0.98, 0.7))

SOCKETS = {
    "FrontRight": (tuple(FRONT_POD), 0), "RearRight": (tuple(REAR_POD), 0),
    # The left side thruster is the right one rolled over (180 about the forward axis), not turned round: its intake
    # has to face forward (12-07). The value is a yaw, or ("roll", 180).
    "RearLeft": ((-REAR_POD.x, REAR_POD.y, REAR_POD.z), ("roll", 180)), "FrontLeft": ((-FRONT_POD.x, FRONT_POD.y, FRONT_POD.z), 180),
    "DesertSkimmerManifold": ((0, MANIFOLD_Y, MANIFOLD_Z), 0),
    "DesertSkimmerThruster": (tuple(THRUSTER), 0),
    "DesertSkimmerSaddle": (tuple(SADDLE), 0),
    "DesertSkimmerYoke": (tuple(YOKE), 0),
}

def section(y, w, z0, z1, chamfer):
    """A fuselage cross-section: an octagon-ish ring at y (counter-clockwise seen from the front)."""
    c = chamfer
    return [Vector(p) for p in [(-w / 2 + c, y, z0), (w / 2 - c, y, z0), (w / 2, y, z0 + c), (w / 2, y, z1 - c),
                                (w / 2 - c * 1.6, y, z1), (-w / 2 + c * 1.6, y, z1), (-w / 2, y, z1 - c), (-w / 2, y, z0 + c)]]

def skimmer_hull(name):
    """The bare hull as found in the wreck (12-07 restyle; Lawson: "styled more in line with the destiny 2 sparrow and
    coming to a sort of point at the front"): a long, low dart, widest at the stern where the rider sits, narrowing to a
    needle nose; a swept strake down each side from the nose back to the side thrusters' intakes; pylons under the
    strakes for the bow pods; beds for the manifold, the main drive and the saddle; a post on the nose for the cannon.
    Scorched along one flank (it crashed)."""
    k = Kit()
    ys = [(-1.0, 0.36, BELLY + 0.08, 0.52, 0.06), (-0.92, 0.48, BELLY, 0.6, 0.08), (-0.3, 0.54, BELLY, 0.6, 0.1),
          (0.35, 0.44, BELLY + 0.03, 0.6, 0.09), (0.85, 0.28, BELLY + 0.08, 0.565, 0.07), (1.25, 0.14, BELLY + 0.13, 0.5, 0.04),
          (NOSE_Y, 0.012, 0.44, 0.452, 0.004)]
    rings = [section(y, w, z0, z1, c) for y, w, z0, z1, c in ys]
    k.loft(rings, lambda i: "DS_SkimDark" if i == 0 else ("DS_SkimTrim" if i == len(ys) - 2 else "DS_SkimHull"))
    # Armour panels down the flanks under the saddle.
    for sx in (-1, 1):
        box(k, (sx * 0.272, -0.1, 0.44), (0.02, 0.8, 0.17), "DS_SkimSand")
        box(k, (sx * 0.281, -0.1, 0.44), (0.012, 0.76, 0.03), "DS_SkimDark")  # 5 mm proud of the panel (it z-fought: 12-05)
    # A dark spine down the nose with two glow strips.
    beam(k, (0, 0.4, 0.61), (0, 1.42, 0.488), 0.1, 0.02, "DS_SkimDark")
    for sx in (-1, 1):
        beam(k, (sx * 0.04, 0.45, 0.616), (sx * 0.035, 1.3, 0.51), 0.012, 0.012, "DS_SkimGlow")
    # The swept strakes: thin blades from the nose back to the side thrusters' intakes, a trim edge and a glow line on
    # each (they make the arrowhead seen from above).
    for sx in (-1, 1):
        top = [Vector((sx * 0.05, 1.38, 0.45)), Vector((sx * STRAKE_X, STRAKE_Y, 0.41)), Vector((sx * STRAKE_X, STRAKE_Y - 0.2, 0.41)),
               Vector((sx * 0.24, STRAKE_Y - 0.25, 0.44))]
        k.face(top[::sx], "DS_SkimHull")
        k.face([p - Vector((0, 0, 0.03)) for p in top][::-sx], "DS_SkimDark")
        beam(k, (sx * 0.05, 1.38, 0.435), (sx * STRAKE_X, STRAKE_Y, 0.395), 0.026, 0.034, "DS_SkimTrim")
        beam(k, (sx * 0.12, 1.0, 0.455), (sx * (STRAKE_X - 0.06), STRAKE_Y + 0.08, 0.418), 0.012, 0.008, "DS_SkimGlow")
        # The bow pod's pylon down from the strake.
        box(k, (sx * FRONT_POD.x, FRONT_POD.y, FRONT_POD.z + FRONT_POD_H / 2 + 0.04), (0.06, 0.22, 0.1), "DS_SkimDark")
    # Little canted tail fins.
    for sx in (-1, 1):
        k.face([Vector((sx * 0.14, -0.98, 0.56)), Vector((sx * 0.16, -0.7, 0.6)), Vector((sx * 0.26, -0.92, 0.82)), Vector((sx * 0.25, -1.05, 0.82))], "DS_SkimHull")
        k.face([Vector((sx * 0.14, -0.98, 0.56)), Vector((sx * 0.25, -1.05, 0.82)), Vector((sx * 0.26, -0.92, 0.82)), Vector((sx * 0.16, -0.7, 0.6))], "DS_SkimDark")
    # Beds: the manifold's saddle clamps at the rear, the drive's mounting ring, the saddle rail, the yoke bushing.
    for sx in (-1, 1):
        box(k, (sx * 0.2, MANIFOLD_Y, MANIFOLD_Z - 0.06), (0.06, 0.12, 0.08), "DS_SkimTrim")
    drum(k, 'y', (0, -1.008, THRUSTER.z), [(0.0, 0.16), (0.03, 0.16), (0.03, 0.1)], 10, lambda i: "DS_SkimTrim")  # off the hull's tail cap
    box(k, (0, -0.32, 0.605), (0.08, 0.5, 0.02), "DS_SkimTrim")
    drum(k, 'z', (0, YOKE.y, 0.6), [(0.0, 0.05), (0.03, 0.05), (0.03, 0.03)], 8, lambda i: "DS_SkimTrim")
    # The cannon's post on the nose.
    drum(k, 'z', (0, TURRET_PIVOT.y, 0.54), [(0.0, 0.07), (0.09, 0.05), (0.09, 0.03)], 8, lambda i: "DS_SkimDark")
    # Crash scorch on the right flank and the right strake.
    box(k, (0.29, -0.2, 0.42), (0.01, 0.35, 0.14), "DS_SkimScorch", rx=8)
    box(k, (0.3, 0.2, 0.432), (0.12, 0.3, 0.012), "DS_SkimScorch", rz=-14)
    return k.finish(name)

def cradle(name):
    """The wreck's props: the hull rests on two half-buried slabs of ruin stone (hidden once it flies)."""
    k = Kit()
    rng = random.Random(9)
    for y, w in ((0.55, 0.42), (-0.62, 0.5)):
        pts = [Vector((-w / 2, y - 0.14, -0.06)), Vector((w / 2, y - 0.13, -0.06)), Vector((w / 2 - 0.02, y + 0.15, -0.06)), Vector((-w / 2 + 0.03, y + 0.14, -0.06))]
        top = [p + Vector((rng.uniform(-0.02, 0.02), rng.uniform(-0.02, 0.02), BELLY + 0.06 + rng.uniform(-0.01, 0.01))) for p in pts]
        k.loft([pts, top], lambda i: "DS_RockBand")
    return k.finish(name)

def pod(name, L, W, H, pcd, big):
    """A bow lift pod: a nacelle along Y, tapered the same both ways (the left one is the right one turned round), with
    a teal emitter grille along its belly, vents on top, and a flat side plate on +X that the five bolts go on. Origin at
    its centre (the socket)."""
    k = Kit()
    def sec(y, w, h):
        c = min(w, h) * 0.3
        return [Vector(p) for p in [(-w / 2 + c, y, -h / 2), (w / 2 - c, y, -h / 2), (w / 2, y, -h / 2 + c), (w / 2, y, h / 2 - c),
                                    (w / 2 - c, y, h / 2), (-w / 2 + c, y, h / 2), (-w / 2, y, h / 2 - c), (-w / 2, y, -h / 2 + c)]]
    # Drawn out to a blunt point at each end (12-07, to sit with the dart of a hull), bronze tips.
    prof = [(-L / 2, 0.22, 0.25), (-L / 2 + 0.08, 0.65, 0.65), (-L / 2 + 0.16, 1.0, 1.0), (L / 2 - 0.16, 1.0, 1.0), (L / 2 - 0.08, 0.65, 0.65), (L / 2, 0.22, 0.25)]
    k.loft([sec(y, W * a, H * b) for y, a, b in prof], lambda i: "DS_SkimTrim" if i in (0, 4) else "DS_SkimHull")
    # The bolt plate on the outer side, a dark ring inside the bolt circle and a teal hub.
    # (Each stands proud of the one under it: the plate's face was flush with the pod's side and z-fought, 12-05.)
    drum(k, 'x', (W / 2, 0, 0), [(-0.004, pcd + 0.04), (PLATE, pcd + 0.04)], 12, lambda i: "DS_SkimTrim")
    drum(k, 'x', (W / 2 + PLATE, 0, 0), [(0.0, pcd - 0.025), (0.004, pcd - 0.028), (0.006, 0.02)], 12, lambda i: "DS_SkimDark")
    drum(k, 'x', (W / 2 + PLATE + 0.006, 0, 0), [(0.0, 0.02), (0.004, 0.012), (0.004, 0.0)], 8, lambda i: "DS_SkimGlow")
    for n in range(5):
        a = 2 * math.pi * n / 5 + math.pi / 2
        box(k, (W / 2 + PLATE + 0.003, math.cos(a) * pcd, math.sin(a) * pcd), (0.004, 0.022, 0.022), "DS_SkimScorch", rx=math.degrees(a))
    # The emitter along the belly, with dark vanes across it.
    box(k, (0, 0, -H / 2 - 0.006), (W * 0.62, L - 0.2, 0.012), "DS_SkimGlow")
    for j in range(-3, 4):
        box(k, (0, j * (L - 0.2) / 7, -H / 2 - 0.012), (W * 0.66, 0.014, 0.012), "DS_SkimDark")
    # Vents on top and a glow seam round the nose and tail.
    for j in range(3 if big else 2):
        box(k, (0, (j - (1 if big else 0.5)) * 0.08, H / 2 + 0.004), (W * 0.45, 0.025, 0.01), "DS_SkimDark")
    for y in (-L / 2 + 0.16, L / 2 - 0.16):
        k.loft([sec(y - 0.01, W * 1.05, H * 1.05), sec(y + 0.01, W * 1.05, H * 1.05)], lambda i: "DS_SkimGlow", cap_bottom=False, cap_top=False)
    return k.finish(name)

def side_thruster(name):
    """A side thruster (12-07; they were long lift prongs that "look like pencils"): a stubby jet nacelle along Y, out
    on the end of the manifold, that both shoves the Skimmer along and holds its stern up. A steel intake lip round a
    dark fan at the front, a graphite body with bronze bands and a teal seam, a scorched bell nozzle at the back with a
    glowing throat, a teal seam and a fin both top and bottom (it is the same either way up: the left one is the right
    one rolled over). The bolt boss and plate stand out on +X (the five bolts go on it, as on the old stern pods). Origin
    at its centre (the socket)."""
    k = Kit()
    W, pcd, front = REAR_POD_W, REAR_PCD, REAR_POD_L / 2
    body = [(-0.06, 0.10), (0.0, 0.125), (0.0, 0.15), (-0.05, 0.16), (-0.32, 0.165), (-0.62, 0.155), (-0.7, 0.13),
            (-0.77, 0.14), (-0.88, 0.17), (-0.88, 0.135), (-0.76, 0.09)]
    keys = ["DS_SkimDark", "DS_Steel", "DS_Steel", "DS_SkimDark", "DS_SkimDark", "DS_SkimTrim", "DS_SkimScorch", "DS_SkimScorch", "DS_SkimScorch", "DS_SkimDark"]
    drum(k, 'y', (0, front, 0), body, 12, lambda i: keys[i], math.pi / 12)
    # The fan: a spinner and eight blades on the intake's dark face.
    drum(k, 'y', (0, front - 0.06, 0), [(0.0, 0.035), (0.045, 0.0)], 8, lambda i: "DS_Steel")
    for n in range(8):
        a = 2 * math.pi * n / 8
        box(k, (math.cos(a) * 0.065, front - 0.062, math.sin(a) * 0.065), (0.07, 0.006, 0.024), "DS_SkimTrim", ry=-math.degrees(a))
    # Bronze bands and a teal seam along the top.
    for t in (-0.14, -0.5):
        drum(k, 'y', (0, front + t, 0), [(0.0, 0.163), (0.0, 0.172), (-0.035, 0.172), (-0.035, 0.163)], 12, lambda i: "DS_SkimTrim", math.pi / 12)
    for sz in (-1, 1):
        box(k, (0, -0.05, sz * 0.166), (0.02, 0.3, 0.008), "DS_SkimGlow")
    # The glowing throat deep in the bell, and a hot ring round it.
    drum(k, 'y', (0, front - 0.755, 0), [(0.0, 0.0), (0.0, 0.092), (-0.002, 0.092)], 12, lambda i: "DS_SkimGlow")
    drum(k, 'y', (0, front - 0.8, 0), [(0.0, 0.098), (0.0, 0.11), (-0.015, 0.112), (-0.015, 0.1)], 12, lambda i: "DS_SkimGlow")
    # A canted fin top and bottom, back by the nozzle (two faces each, one each way).
    for sz in (-1, 1):
        fin = [Vector((0.0, -0.12, sz * 0.16)), Vector((0.0, -0.4, sz * 0.16)), Vector((-0.03, -0.44, sz * 0.235)), Vector((-0.03, -0.3, sz * 0.235))]
        k.face(fin, "DS_SkimHull")
        k.face(fin[::-1], "DS_SkimDark")
    # The bolt boss out to +X, the plate on it, a dark ring inside the bolt circle and a teal hub.
    drum(k, 'x', (0.08, 0, 0), [(0.0, pcd + 0.035), (W / 2 - 0.08 - 0.004, pcd + 0.035)], 12, lambda i: "DS_SkimDark")
    drum(k, 'x', (W / 2, 0, 0), [(-0.004, pcd + 0.04), (PLATE, pcd + 0.04)], 12, lambda i: "DS_SkimTrim")
    drum(k, 'x', (W / 2 + PLATE, 0, 0), [(0.0, pcd - 0.025), (0.004, pcd - 0.028), (0.006, 0.02)], 12, lambda i: "DS_SkimDark")
    drum(k, 'x', (W / 2 + PLATE + 0.006, 0, 0), [(0.0, 0.02), (0.004, 0.012), (0.004, 0.0)], 8, lambda i: "DS_SkimGlow")
    for n in range(5):
        a = 2 * math.pi * n / 5 + math.pi / 2
        box(k, (W / 2 + PLATE + 0.003, math.cos(a) * pcd, math.sin(a) * pcd), (0.004, 0.022, 0.022), "DS_SkimScorch", rx=math.degrees(a))
    return k.finish(name)

def front_pod(name):
    return pod(name, FRONT_POD_L, FRONT_POD_W, FRONT_POD_H, FRONT_PCD, False)

def rear_pod(name):
    # The stern pods became the side thrusters (12-07); the file keeps its name (Unity's builder loads it by name).
    return side_thruster(name)

def bolt(name):
    """A pod bolt: a flanged hex head with a teal core, its axis along X, origin at its back face."""
    k = Kit()
    k.loft([disc_ring('x', (0, 0, 0), 0.022, 12), disc_ring('x', (0.005, 0, 0), 0.022, 12)], lambda i: "DS_SkimTrim")
    hexa = [Vector((0.005, math.cos(math.pi / 3 * s) * 0.016, math.sin(math.pi / 3 * s) * 0.016)) for s in range(6)]
    k.loft([hexa, [p + Vector((0.02, 0, 0)) for p in hexa]], lambda i: "DS_Steel")
    k.loft([disc_ring('x', (0.025, 0, 0), 0.007, 8), disc_ring('x', (0.027, 0, 0), 0.007, 8)], lambda i: "DS_SkimGlow")
    return k.finish(name)

def manifold(name):
    """The thrust manifold: a beam across the stern that the big pods bolt to (a stub flange at each end) with a
    coupling in the middle that feeds the thruster. Origin at its middle."""
    k = Kit()
    H = MANIFOLD_HALF
    drum(k, 'x', (-H, 0, 0), [(0.0, 0.05), (0.04, 0.06), (2 * H - 0.04, 0.06), (2 * H, 0.05)], 10, lambda i: "DS_SkimDark")
    for sx in (-1, 1):
        drum(k, 'x', (sx * (H - 0.06), 0, 0), [(0.0, 0.07), (0.0, 0.09), (0.066 * sx, 0.09), (0.066 * sx, 0.07)], 10, lambda i: "DS_SkimTrim")
        box(k, (sx * (H - 0.2), 0, 0.07), (0.1, 0.08, 0.04), "DS_SkimHull")
    drum(k, 'y', (0, 0.06, 0), [(0.0, 0.1), (-0.12, 0.11), (-0.16, 0.08)], 10, lambda i: "DS_SkimTrim" if i == 0 else "DS_SkimDark")
    for sx in (-1, 1):
        # Struts down to the big pods (their tops sit under the beam's ends).
        box(k, (sx * 0.6, 0, -0.06), (0.1, 0.12, 0.14), "DS_SkimDark")
        box(k, (sx * 0.32, 0, 0.0), (0.12, 0.13, 0.13), "DS_SkimHull")
        box(k, (sx * 0.32, -0.07, 0.0), (0.08, 0.004, 0.02), "DS_SkimGlow")
    return k.finish(name)

def thruster(name):
    """The ion thruster: twin bell nozzles out the back with glowing throats and rings, on a housing with cooling fins.
    Origin at its mounting ring (the front of the housing); it points along -Y."""
    k = Kit()
    rbox(k, (-0.2, -0.3, -0.13), (0.2, 0.0, 0.13), 0.04, "DS_SkimDark", "DS_SkimHull")
    for i in range(5):
        box(k, (0, -0.05 - i * 0.05, 0.14), (0.3, 0.012, 0.03), "DS_SkimTrim")
    for sx in (-1, 1):
        drum(k, 'y', (sx * 0.1, -0.3, 0), [(0.0, 0.085), (-0.04, 0.09), (-0.16, 0.12), (-0.2, 0.13), (-0.2, 0.11), (-0.06, 0.06)], 12,
             lambda i: "DS_SkimTrim" if i == 0 else ("DS_SkimHull" if i < 3 else "DS_SkimDark"))
        drum(k, 'y', (sx * 0.1, -0.364, 0), [(0.0, 0.0), (0.0, 0.06), (0.002, 0.06)], 12, lambda i: "DS_SkimGlow")  # off the throat's cap
        drum(k, 'y', (sx * 0.1, -0.33, 0), [(0.0, 0.092), (0.0, 0.104), (-0.02, 0.106), (-0.02, 0.094)], 12, lambda i: "DS_SkimGlow")
    return k.finish(name)

def saddle(name):
    """The rider's saddle: a long padded seat with a raised back and two foot pegs. Origin at its base."""
    k = Kit()
    ring = lambda y, w, h: [Vector((-w / 2, y, 0.0)), Vector((w / 2, y, 0.0)), Vector((w / 2, y, h * 0.7)), Vector((w * 0.3, y, h)),
                            Vector((-w * 0.3, y, h)), Vector((-w / 2, y, h * 0.7))]
    k.loft([ring(0.3, 0.12, 0.05), ring(0.15, 0.2, 0.08), ring(-0.15, 0.28, 0.08), ring(-0.27, 0.3, 0.16), ring(-0.33, 0.26, 0.19)],
           lambda i: "DS_SkimLeather")
    box(k, (0, 0.0, 0.004), (0.1, 0.5, 0.012), "DS_SkimDark")
    for sx in (-1, 1):
        beam(k, (sx * 0.12, 0.12, -0.1), (sx * 0.3, 0.16, -0.12), 0.03, 0.03, "DS_SkimTrim")
        box(k, (sx * 0.3, 0.16, -0.11), (0.08, 0.06, 0.02), "DS_Rubber")
    return k.finish(name)

def yoke(name):
    """The control yoke: a column up from the bushing to swept handlebars with rubber grips, and a small teal display."""
    k = Kit()
    k.tube([(0, 0, 0), (0, -0.03, 0.18), (0, -0.08, 0.3)], [0.025, 0.022, 0.022], 8, "DS_SkimDark")
    for sx in (-1, 1):
        k.tube([(0, -0.08, 0.3), (sx * 0.14, -0.12, 0.32), (sx * 0.24, -0.2, 0.3)], [0.018, 0.016, 0.016], 6, "DS_SkimTrim")
        k.tube([(sx * 0.24, -0.2, 0.3), (sx * 0.29, -0.24, 0.29)], [0.022, 0.022], 6, "DS_Rubber")
    rbox(k, (-0.07, -0.06, 0.3), (0.07, 0.0, 0.36), 0.01, "DS_SkimDark")
    box(k, (0, -0.067, 0.334), (0.11, 0.004, 0.04), "DS_SkimGlow", rx=-15)
    return k.finish(name)

def conduits(name):
    """Glowing power conduits from the manifold's coupling into the thruster and up the spine (shown once both are in)."""
    k = Kit()
    for sx in (-1, 1):
        k.tube([(sx * 0.08, MANIFOLD_Y - 0.1, MANIFOLD_Z), (sx * 0.09, -0.9, 0.42), (sx * 0.1, -1.0, THRUSTER.z - 0.05)], [0.018, 0.018, 0.018], 6, "DS_SkimGlow")
        k.tube([(sx * 0.16, MANIFOLD_Y + 0.02, MANIFOLD_Z + 0.05), (sx * 0.2, -0.5, 0.56), (sx * 0.22, -0.1, 0.6)], [0.014, 0.014, 0.014], 6, "DS_SkimGlow")
    return k.finish(name)

def cannon(name):
    """The nose cannon (the old kart turret's job, the same muzzles): a graphite housing with bronze cheek plates, two
    rapid-fire barrels with emitter rings and a charge coil between them. Origin at its pivot; barrels along +Y."""
    k = Kit()
    drum(k, 'z', (0, 0, -0.08), [(0.0, 0.09), (0.03, 0.09), (0.03, 0.07), (0.05, 0.06)], 12, lambda i: "DS_SkimDark")
    for sx in (-1, 1):
        box(k, (sx * 0.11, -0.01, 0.02), (0.03, 0.14, 0.14), "DS_SkimHull")
    k.loft([section(-0.2, 0.17, -0.05, 0.09, 0.03), section(0.0, 0.18, -0.055, 0.1, 0.035), section(0.12, 0.13, -0.04, 0.07, 0.025)],
           lambda i: "DS_SkimDark")
    for i in range(4):
        box(k, (0, -0.15 + i * 0.05, 0.1), (0.12, 0.012, 0.018), "DS_SkimTrim")
    cyl(k, (0, 0.12, 0.01), (0, 0.34, 0.01), 0.035, 10, "DS_SkimDark")
    for j in range(4):
        drum(k, 'y', (0, 0.15 + j * 0.045, 0.01), [(0.0, 0.035), (0.0, 0.048), (0.016, 0.048), (0.016, 0.035)], 10, lambda i: "DS_LaserGlow")
    drum(k, 'y', (0, 0.34, 0.01), [(0.0, 0.02), (0.0, 0.05), (0.03, 0.045), (0.03, 0.02)], 10, lambda i: "DS_SkimTrim")
    for sx in (-1, 1):
        cyl(k, (sx * 0.06, 0.1, -0.025), (sx * 0.06, 0.38, -0.025), 0.016, 8, "DS_Steel")
        drum(k, 'y', (sx * 0.06, 0.37, -0.025), [(0.0, 0.016), (0.0, 0.026), (0.025, 0.026), (0.025, 0.012)], 8, lambda i: "DS_LaserGlow")
    box(k, (0.05, 0.02, 0.12), (0.02, 0.07, 0.03), "DS_SkimGlow")
    return k.finish(name)

def bolt_driver(name):
    """Vrenn's bolt driver (the impact wrench's job): origin at its socket tip, the drive along +Y. A graphite nose with
    a bronze hammer case wrapped in teal coils, a grip down to a trigger and a glowing power cell at its foot."""
    k = Kit()
    drum(k, 'y', (0, 0, 0), [(0.0, 0.016), (0.0, 0.022), (-0.055, 0.022), (-0.055, 0.017), (-0.07, 0.012)], 6, lambda i: "DS_SkimDark")
    drum(k, 'y', (0, -0.075, 0), [(0.0, 0.028), (-0.01, 0.036), (-0.13, 0.046), (-0.15, 0.05), (-0.2, 0.05), (-0.22, 0.03), (-0.22, 0.0)], 12,
         lambda i: "DS_SkimHull" if i < 3 else "DS_SkimDark")
    for j in range(3):
        drum(k, 'y', (0, -0.1 - j * 0.035, 0), [(0.0, 0.037 + j * 0.003), (0.0, 0.045 + j * 0.003), (-0.012, 0.045 + j * 0.003), (-0.012, 0.037 + j * 0.003)], 12, lambda i: "DS_SkimGlow")
    k.tube([(0, -0.22, -0.03), (0, -0.225, -0.1), (0, -0.215, -0.17)], [0.024, 0.022, 0.026], 8, "DS_Rubber")
    box(k, (0, -0.19, -0.06), (0.016, 0.02, 0.035), "DS_SkimTrim", rx=-10)
    rbox(k, (-0.04, -0.28, -0.23), (0.04, -0.16, -0.17), 0.012, "DS_SkimDark", "DS_SkimHull")
    box(k, (0, -0.152, -0.2), (0.05, 0.006, 0.03), "DS_SkimGlow")
    return k.finish(name)

def debris(name):
    """Bits of the crash for dressing round the wreck: bent hull plates, a snapped fin, a scorched panel."""
    k = Kit()
    rng = random.Random(4)
    for i, (x, y) in enumerate([(-1.2, 0.4), (0.9, -0.8), (1.6, 0.9), (-0.4, -1.4)]):
        a = rng.uniform(0, math.pi)
        d = Vector((math.cos(a), math.sin(a), 0))
        s = Vector((-d.y, d.x, 0))
        c = Vector((x, y, 0.02))
        L, W = rng.uniform(0.4, 0.7), rng.uniform(0.25, 0.4)
        bend = rng.uniform(0.04, 0.14)
        pts = [c - d * L / 2 - s * W / 2, c + s * 0 - d * 0.0 + Vector((0, 0, bend)) - s * W / 2, c + d * L / 2 - s * W / 2 + Vector((0, 0, 0.03)),
               c + d * L / 2 + s * W / 2, c + Vector((0, 0, bend)) + s * W / 2, c - d * L / 2 + s * W / 2]
        key = "DS_SkimHull" if i % 2 == 0 else "DS_SkimScorch"
        k.face(pts, key)
        k.face(list(reversed([p - Vector((0, 0, 0.015)) for p in pts])), "DS_SkimDark")
    k.face([Vector((0.2, 1.6, 0.0)), Vector((0.6, 1.5, 0.0)), Vector((0.5, 1.7, 0.4)), Vector((0.35, 1.75, 0.42))], "DS_SkimHull")
    k.face([Vector((0.2, 1.6, 0.0)), Vector((0.35, 1.75, 0.42)), Vector((0.5, 1.7, 0.4)), Vector((0.6, 1.5, 0.0))], "DS_SkimDark")
    return k.finish(name)

BUILDERS = [
    ("DesertSkimmerHull", skimmer_hull),
    ("DesertSkimmerCradle", cradle),
    ("DesertSkimmerFrontPod", front_pod),
    ("DesertSkimmerRearPod", rear_pod),
    ("DesertSkimmerBolt", bolt),
    ("DesertSkimmerManifold", manifold),
    ("DesertSkimmerThruster", thruster),
    ("DesertSkimmerSaddle", saddle),
    ("DesertSkimmerYoke", yoke),
    ("DesertSkimmerConduits", conduits),
    ("DesertSkimmerCannon", cannon),
    ("DesertBoltDriver", bolt_driver),
    ("DesertSkimmerDebris", debris),
]

def assemble_preview(objs):
    """Copies of the parts at their sockets (with bolts on the pods), as a check that they fit; not exported."""
    coll = bpy.data.collections.get("SkimmerAssembled") or bpy.data.collections.new("SkimmerAssembled")
    if coll.name not in scene.collection.children:
        scene.collection.children.link(coll)
    for o in list(coll.objects):
        bpy.data.objects.remove(o, do_unlink=True)
    by = {o.name: o for o in objs}
    def turn(yaw):
        return Matrix.Rotation(math.radians(yaw[1]), 3, 'Y') if isinstance(yaw, tuple) else Matrix.Rotation(math.radians(yaw), 3, 'Z')
    def put(src, loc, yaw, offset=(0, -5, 0)):
        c = bpy.data.objects.new(src.name + "_fit", src.data)
        c.location = Vector(loc) + Vector(offset)
        c.rotation_euler = turn(yaw).to_euler()
        coll.objects.link(c)
        return c
    put(by["DesertSkimmerHull"], (0, 0, 0), 0)
    put(by["DesertSkimmerCradle"], (0, 0, 0), 0)
    put(by["DesertSkimmerConduits"], (0, 0, 0), 0)
    put(by["DesertSkimmerCannon"], tuple(TURRET_PIVOT), 0)
    for part in ("DesertSkimmerManifold", "DesertSkimmerThruster", "DesertSkimmerSaddle", "DesertSkimmerYoke"):
        loc, yaw = SOCKETS[part]
        put(by[part], loc, yaw)
    for slot in ("FrontLeft", "FrontRight", "RearLeft", "RearRight"):
        loc, yaw = SOCKETS[slot]
        front = slot.startswith("Front")
        put(by["DesertSkimmerFrontPod" if front else "DesertSkimmerRearPod"], loc, yaw)
        W, pcd = (FRONT_POD_W, FRONT_PCD) if front else (REAR_POD_W, REAR_PCD)
        for n in range(5):
            a = 2 * math.pi * n / 5 + math.pi / 2
            local = Vector((W / 2 + PLATE + 0.0015, math.cos(a) * pcd, math.sin(a) * pcd))
            world = turn(yaw) @ local + Vector(loc)
            put(by["DesertSkimmerBolt"], world, yaw)
    return coll

os.makedirs(MODELS, exist_ok=True)
os.makedirs(ART, exist_ok=True)
wanted = {s.strip() for s in os.environ.get("DESERT_SKIMMER_ONLY", "").split(",") if s.strip()}
export = os.environ.get("DESERT_SKIMMER_EXPORT", "1") != "0"
built = []
x = 0.0
for name, make in BUILDERS:
    ob = make(name)
    dims = ob.dimensions.copy()
    ob.location = (x + dims.x * 0.5, 4.0, 0)
    x += dims.x + 0.6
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
assemble_preview(built)

if export:
    bpy.ops.wm.save_as_mainfile(filepath=os.path.join(ART, "DesertSkimmer.blend"), copy=True)
print("DESERT_SKIMMER", [(o.name, [round(c, 3) for c in o.dimensions], sum(len(p.vertices) - 2 for p in o.data.polygons)) for o in built])
