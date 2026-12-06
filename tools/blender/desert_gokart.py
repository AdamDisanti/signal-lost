# Desert revamp, Act 2 rework (docs/desert-revamp.md, 11-28): Marshal Mo's go-kart for the Pit Crew Tryout, in pieces,
# its engine (modelled on a Honda GX200, with no maker's name or badge) and the impact wrench. Low poly, flat shaded.
# Run headless: blender --background --factory-startup --python tools/blender/desert_gokart.py
# or in a live Blender through the Blender MCP: exec(open(path).read()). It reuses desert_scenery.py's kit and builds into
# its own scene "DesertGoKart", exporting one FBX per part next to the other desert scenery.
#
# Units are metres, Z up, +Y is the kart's front. The frame's origin is the middle of the kart on the ground. Every other
# part's origin is its socket on the frame (SOCKETS below), so Unity places a part by putting it at its socket: Unity
# local = (x, z, y) of these Blender coordinates, as for the other desert props. The engine is modelled facing its own
# way (recoil starter +X, air cleaner -Y, as in Lawson's photo) and sits on the kart turned 180 degrees about Z.
import bpy, bmesh, math, os, random
from mathutils import Vector, Matrix

REPO = os.environ.get("SIGNAL_LOST_REPO", r"C:\Users\Lawson\signal-lost")
_here = os.path.dirname(os.path.abspath(__file__)) if "__file__" in globals() else os.path.join(REPO, "tools", "blender")
_src = open(os.path.join(_here, "desert_scenery.py"), encoding="utf-8").read()
exec(_src.split("# ---------------------------------------------------------------- build, export, preview")[0])

if bpy.context.window is not None:
    scene = bpy.data.scenes.get("DesertGoKart") or bpy.data.scenes.new("DesertGoKart")
    bpy.context.window.scene = scene
else:
    scene = bpy.context.scene
for o in list(scene.objects):
    bpy.data.objects.remove(o, do_unlink=True)

M.update({
    "DS_Black":     material("DS_Black",     srgb(30, 30, 32), rough=0.5),
    "DS_Tyre":      material("DS_Tyre",      srgb(40, 38, 38), rough=0.9),
    "DS_Chrome":    material("DS_Chrome",    srgb(200, 204, 210), rough=0.25),
    "DS_Yellow":    material("DS_Yellow",    srgb(240, 196, 40), rough=0.5),
    "DS_Red":       material("DS_Red",       srgb(206, 52, 40), rough=0.5),
    "DS_HullDark":  material("DS_HullDark",  srgb(84, 88, 94), rough=0.6),
    "DS_Tube":      material("DS_Tube",      srgb(70, 72, 76), rough=0.45),
    "DS_Plate":     material("DS_Plate",     srgb(186, 190, 194), rough=0.35),
    "DS_Steel":     material("DS_Steel",     srgb(206, 210, 214), rough=0.3),
    "DS_Alu":       material("DS_Alu",       srgb(170, 172, 174), rough=0.45),
    "DS_EngineRed": material("DS_EngineRed", srgb(198, 22, 30), rough=0.4),
    "DS_TankWhite": material("DS_TankWhite", srgb(236, 232, 218), rough=0.4),
    "DS_Rubber":    material("DS_Rubber",    srgb(22, 22, 24), rough=0.9),
    "DS_Orange":    material("DS_Orange",    srgb(240, 104, 28), rough=0.45),
    "DS_Tarp":      material("DS_Tarp",      srgb(50, 92, 150), rough=0.8),
    "DS_LaserGlow": material("DS_LaserGlow", srgb(90, 240, 255), rough=0.2, emit=srgb(90, 240, 255)),
})

# ---------------------------------------------------------------- helpers
def beam(k, a, b, w, h, key, up=(0, 0, 1)):
    """A box w x h in section from a to b (square tube, plate edge, bracket)."""
    a, b = Vector(a), Vector(b)
    d = (b - a).normalized()
    u = Vector(up)
    if abs(d.dot(u)) > 0.95:
        u = Vector((1, 0, 0)) if abs(d.x) < 0.9 else Vector((0, 1, 0))
    s = d.cross(u).normalized()
    t = s.cross(d).normalized()
    def sec(p):
        return [p + s * w / 2 + t * h / 2, p - s * w / 2 + t * h / 2, p - s * w / 2 - t * h / 2, p + s * w / 2 - t * h / 2]
    k.loft([sec(a), sec(b)], lambda i: key)

def box(k, centre, size, key, rz=0.0, rx=0.0, ry=0.0):
    ret = bmesh.ops.create_cube(k.bm, size=1.0)
    m = Matrix.Translation(Vector(centre)) @ Matrix.Rotation(math.radians(rz), 4, 'Z') @ Matrix.Rotation(math.radians(rx), 4, 'X') \
        @ Matrix.Rotation(math.radians(ry), 4, 'Y') @ Matrix.Diagonal((size[0], size[1], size[2], 1.0))
    bmesh.ops.transform(k.bm, matrix=m, verts=ret["verts"])
    idx = k.mat_index(key)
    for f in {f for v in ret["verts"] for f in v.link_faces}:
        f.material_index = idx

def rbox(k, lo, hi, bevel, key, key_top=None):
    """A box from corner lo to hi with its vertical edges bevelled (an octagon lofted in Z), top edge bevelled too."""
    (x0, y0, z0), (x1, y1, z1) = lo, hi
    def octo(z, inset):
        b = bevel + inset
        xa, xb, ya, yb = x0 + inset, x1 - inset, y0 + inset, y1 - inset
        return [Vector(p) for p in [(xa + b, ya, z), (xb - b, ya, z), (xb, ya + b, z), (xb, yb - b, z),
                                    (xb - b, yb, z), (xa + b, yb, z), (xa, yb - b, z), (xa, ya + b, z)]]
    rings = [octo(z0, 0.0), octo(z1 - bevel, 0.0), octo(z1, bevel * 0.8)]
    k.loft(rings, lambda i: key if i == 0 else (key_top or key))

def disc_ring(axis, centre, radius, sides, phase=0.0):
    """Points round a circle about an axis (one of 'x', 'y', 'z')."""
    c = Vector(centre)
    pts = []
    for s in range(sides):
        a = 2 * math.pi * s / sides + phase
        ca, sa = math.cos(a) * radius, math.sin(a) * radius
        pts.append(c + (Vector((0, ca, sa)) if axis == 'x' else Vector((ca, 0, sa)) if axis == 'y' else Vector((ca, sa, 0))))
    return pts

def drum(k, axis, centre, profile, sides, key_of, phase=0.0):
    """A lathe shape about an axis: profile is a list of (offset along the axis, radius)."""
    c = Vector(centre)
    unit = Vector((1, 0, 0)) if axis == 'x' else Vector((0, 1, 0)) if axis == 'y' else Vector((0, 0, 1))
    rings = [disc_ring(axis, c + unit * t, max(r, 0.0005), sides, phase) for t, r in profile]
    k.loft(rings, key_of)

def cyl(k, a, b, r, sides, key, cap=True):
    k.tube([a, b], [r, r], sides, key, cap=cap)

# ---------------------------------------------------------------- the layout (Blender kart coordinates)
RAIL_X, RAIL_Z, RAIL = 0.32, 0.20, 0.04          # main rails: square tube, centre height
FRONT_Y, REAR_Y = 0.86, -1.0                     # rail ends
FRONT_AXLE_Y, KINGPIN_X = 0.70, 0.56             # front axle beam and kingpins
FRONT_R, FRONT_W = 0.23, 0.15                    # front wheel radius, width
REAR_R, REAR_W = 0.27, 0.22                      # rear wheel radius, width
REAR_AXLE_Y, REAR_AXLE_Z, REAR_AXLE_HALF = -0.70, 0.27, 0.70
PLATE_Z = 0.34                                   # engine plate top
UPRIGHT_FOOT, UPRIGHT_TOP = Vector((0, 0.56, RAIL_Z)), Vector((0, 0.42, 0.70))
ENGINE_SOCKET = Vector((-0.10, -0.80, PLATE_Z))
TURRET_PIVOT = Vector((0, FRONT_Y - 0.02, 0.74))     # the turret's yaw/pitch pivot, on a post at the nose  # the engine's base centre; it sits turned 180 about Z
ENGINE_PTO_X = -0.255                            # its clutch sprocket, along its own X (so +0.255 on the kart, flipped)
SPROCKET_X = ENGINE_SOCKET.x - ENGINE_PTO_X      # the rear axle's sprocket lines up under it
LUGS, FRONT_PCD, REAR_PCD = 5, 0.07, 0.085      # five-stud hubs, pitch-circle radii

SOCKETS = {
    # part: (location, yaw about Z in degrees)
    "DesertGoKartRearAxle": ((0, REAR_AXLE_Y, REAR_AXLE_Z), 0),
    "DesertGoKartEngine":   (tuple(ENGINE_SOCKET), 180),
    "DesertGoKartSeat":     ((0, -0.18, 0.30), 0),
    "DesertGoKartSteering": (tuple(UPRIGHT_TOP), 0),
    "FrontLeft":  ((-(KINGPIN_X + 0.06 + FRONT_W / 2), FRONT_AXLE_Y, FRONT_R + 0.01), 180),
    "FrontRight": ((KINGPIN_X + 0.06 + FRONT_W / 2, FRONT_AXLE_Y, FRONT_R + 0.01), 0),
    "RearLeft":   ((-(REAR_AXLE_HALF + REAR_W / 2), REAR_AXLE_Y, REAR_AXLE_Z), 180),
    "RearRight":  ((REAR_AXLE_HALF + REAR_W / 2, REAR_AXLE_Y, REAR_AXLE_Z), 0),
}

# ---------------------------------------------------------------- the frame
def gokart_frame(name):
    """The bare chassis on two jack stands: tube rails, the front axle beam with its kingpins, spindles and hubs, the
    steering upright and its brace, the slotted seat plates, the bearing hangers for the rear axle, the engine plate
    and the rear brake caliper. Everything bolts to this."""
    k = Kit()
    # Rails and cross members.
    for s in (-1, 1):
        beam(k, (s * RAIL_X, FRONT_Y, RAIL_Z), (s * RAIL_X, REAR_Y, RAIL_Z), RAIL, RAIL, "DS_Tube")
        # The rails kick in at the nose.
        beam(k, (s * RAIL_X, FRONT_Y, RAIL_Z), (s * 0.18, FRONT_Y + 0.12, RAIL_Z + 0.02), RAIL, RAIL, "DS_Tube")
    for y in (FRONT_Y - 0.02, 0.30, -0.06, -0.56, REAR_Y + 0.02):
        beam(k, (-RAIL_X, y, RAIL_Z), (RAIL_X, y, RAIL_Z), RAIL * 0.9, RAIL * 0.9, "DS_Tube")
    # Nerf bar at the front.
    k.tube([(-0.18, FRONT_Y + 0.12, RAIL_Z + 0.02), (-0.24, FRONT_Y + 0.2, RAIL_Z + 0.06), (0.24, FRONT_Y + 0.2, RAIL_Z + 0.06),
            (0.18, FRONT_Y + 0.12, RAIL_Z + 0.02)], [0.016] * 4, 6, "DS_Tube")
    # Foot rest.
    beam(k, (-0.22, FRONT_Y - 0.06, RAIL_Z + 0.06), (0.22, FRONT_Y - 0.06, RAIL_Z + 0.06), 0.03, 0.03, "DS_Tube")
    # Front axle beam, kingpins, spindles, hub flanges with five studs, steering arms and the tie rod.
    cyl(k, (-KINGPIN_X, FRONT_AXLE_Y, RAIL_Z), (KINGPIN_X, FRONT_AXLE_Y, RAIL_Z), 0.022, 8, "DS_Tube")
    for s in (-1, 1):
        beam(k, (s * RAIL_X, FRONT_AXLE_Y, RAIL_Z), (s * RAIL_X, FRONT_AXLE_Y, RAIL_Z - 0.03), 0.05, 0.06, "DS_Tube")
        cyl(k, (s * KINGPIN_X, FRONT_AXLE_Y, RAIL_Z - 0.06), (s * KINGPIN_X, FRONT_AXLE_Y, RAIL_Z + 0.1), 0.026, 8, "DS_HullDark")
        hz = FRONT_R + 0.01
        cyl(k, (s * KINGPIN_X, FRONT_AXLE_Y, hz), (s * (KINGPIN_X + 0.06), FRONT_AXLE_Y, hz), 0.018, 8, "DS_Steel")
        drum(k, 'x', (s * (KINGPIN_X + 0.05), FRONT_AXLE_Y, hz), [(0, 0.03), (0.0, 0.09) if s > 0 else (0.0, 0.09), (0.012 * s, 0.09), (0.012 * s, 0.03)] if s > 0
             else [(0.012 * s, 0.03), (0.012 * s, 0.09), (0.0, 0.09), (0.0, 0.03)], 10, lambda i: "DS_Steel")
        for n in range(LUGS):
            a = 2 * math.pi * n / LUGS + math.pi / 2
            p = Vector((s * (KINGPIN_X + 0.06), FRONT_AXLE_Y + math.cos(a) * FRONT_PCD, hz + math.sin(a) * FRONT_PCD))
            cyl(k, p, p + Vector((s * 0.03, 0, 0)), 0.006, 5, "DS_Steel")
        beam(k, (s * KINGPIN_X, FRONT_AXLE_Y, RAIL_Z + 0.06), (s * (KINGPIN_X - 0.05), FRONT_AXLE_Y - 0.12, RAIL_Z + 0.06), 0.02, 0.012, "DS_Steel")
    cyl(k, (-(KINGPIN_X - 0.05), FRONT_AXLE_Y - 0.12, RAIL_Z + 0.06), (KINGPIN_X - 0.05, FRONT_AXLE_Y - 0.12, RAIL_Z + 0.06), 0.008, 6, "DS_Steel")
    # The steering upright, its brace to the nose, a bushing at the top and a gusset at the foot.
    beam(k, UPRIGHT_FOOT, UPRIGHT_TOP, 0.035, 0.035, "DS_Tube")
    cyl(k, UPRIGHT_TOP - (UPRIGHT_TOP - UPRIGHT_FOOT).normalized() * 0.02, UPRIGHT_TOP + (UPRIGHT_TOP - UPRIGHT_FOOT).normalized() * 0.03, 0.03, 8, "DS_HullDark")
    k.tube([UPRIGHT_TOP - (UPRIGHT_TOP - UPRIGHT_FOOT).normalized() * 0.06, Vector((0, FRONT_Y - 0.02, RAIL_Z + 0.02))], [0.012, 0.012], 6, "DS_Tube")
    for s in (-1, 1):
        beam(k, (s * RAIL_X, 0.56, RAIL_Z), (0, 0.50, 0.36), 0.025, 0.025, "DS_Tube")
    # Seat plates: slotted aluminium, one each side, a low run under the seat and an upright behind it.
    for s in (-1, 1):
        x = s * 0.26
        outline = [(0.10, RAIL_Z), (-0.50, RAIL_Z), (-0.58, 0.80), (-0.46, 0.80), (-0.40, 0.36), (0.10, 0.31)]
        pts_out = [Vector((x + s * 0.006, y, z)) for y, z in outline]
        pts_in = [Vector((x - s * 0.006, y, z)) for y, z in outline]
        k.loft([pts_in, pts_out], lambda i: "DS_Plate")
        # The slots, as dark insets on the outer face.
        for j, (y, z) in enumerate([(0.02, 0.26), (-0.12, 0.26), (-0.26, 0.26), (-0.50, 0.42), (-0.51, 0.52), (-0.52, 0.62), (-0.53, 0.72)]):
            long = j < 3
            box(k, (x + s * 0.0075, y, z), (0.003, 0.09 if long else 0.07, 0.022 if long else 0.018), "DS_Black")
        for y, z in ((0.07, 0.24), (-0.46, 0.24), (-0.52, 0.76)):
            cyl(k, (x + s * 0.004, y, z), (x + s * 0.012, y, z), 0.008, 6, "DS_Steel")
    beam(k, (-0.26, -0.52, 0.78), (0.26, -0.52, 0.78), 0.02, 0.02, "DS_Tube")
    # Rear: bearing hangers for the axle, the engine plate on two raised cross members, the brake caliper.
    for s in (-1, 1):
        box(k, (s * RAIL_X, REAR_AXLE_Y, (RAIL_Z + REAR_AXLE_Z) / 2 + 0.01), (0.03, 0.12, 0.13), "DS_HullDark")
        drum(k, 'x', (s * (RAIL_X + 0.016), REAR_AXLE_Y, REAR_AXLE_Z), [(0, 0.045), (0.012 * s, 0.045), (0.012 * s, 0.025), (0.0, 0.025)] if s > 0
             else [(0.0, 0.025), (0.012 * s, 0.025), (0.012 * s, 0.045), (0, 0.045)], 10, lambda i: "DS_Black")
    for y in (-0.56, REAR_Y + 0.02):
        for s in (-1, 1):
            beam(k, (s * RAIL_X, y, RAIL_Z), (s * RAIL_X, y, PLATE_Z - 0.03), 0.03, 0.03, "DS_Tube")
        beam(k, (-RAIL_X, y, PLATE_Z - 0.025), (RAIL_X, y, PLATE_Z - 0.025), 0.035, 0.03, "DS_Tube")
    box(k, (0, (-0.56 + REAR_Y) / 2, PLATE_Z - 0.006), (0.5, abs(REAR_Y + 0.56) + 0.04, 0.012), "DS_Plate")
    for x in (ENGINE_SOCKET.x - 0.13, ENGINE_SOCKET.x + 0.13):
        for y in (ENGINE_SOCKET.y - 0.1, ENGINE_SOCKET.y + 0.1):
            box(k, (x, y, PLATE_Z + 0.003), (0.03, 0.03, 0.006), "DS_Black")  # bolt pads where the engine's feet go
    box(k, (-0.40, REAR_AXLE_Y, REAR_AXLE_Z + 0.06), (0.05, 0.08, 0.06), "DS_Red")
    beam(k, (-RAIL_X, REAR_AXLE_Y + 0.05, RAIL_Z), (-0.40, REAR_AXLE_Y + 0.02, REAR_AXLE_Z + 0.05), 0.02, 0.02, "DS_Tube")
    # The turret post at the nose (12-02: the kart is armed): a post off the front cross member, braced back to the
    # steering upright, with a mounting ring on top. The turret (DesertKartTurret) turns on it.
    post_foot, post_top = Vector((0, FRONT_Y - 0.02, RAIL_Z)), TURRET_PIVOT - Vector((0, 0, 0.07))
    beam(k, post_foot, post_top, 0.04, 0.04, "DS_Tube")
    beam(k, post_top - Vector((0, 0, 0.12)), UPRIGHT_TOP - (UPRIGHT_TOP - UPRIGHT_FOOT).normalized() * 0.12, 0.025, 0.025, "DS_Tube")
    for sx in (-1, 1):
        beam(k, (sx * RAIL_X, FRONT_Y - 0.06, RAIL_Z), post_top - Vector((0, 0, 0.2)), 0.022, 0.022, "DS_Tube")
    drum(k, 'z', post_top, [(0.0, 0.03), (0.0, 0.085), (0.04, 0.085), (0.04, 0.03)], 12, lambda i: "DS_HullDark")
    return k.finish(name)

def jack_stands(name):
    """The two yellow jack stands the bare frame stands on during the tryout, in kart coordinates. Taken away once the
    kart is built and driven."""
    k = Kit()
    for y in (0.30, -0.56):
        for s in (-1, 1):
            beam(k, (s * 0.12, y, 0.0), (s * 0.05, y, RAIL_Z - RAIL / 2), 0.03, 0.03, "DS_Yellow")
            beam(k, (s * 0.12, y - 0.1, 0.0), (s * 0.05, y, RAIL_Z - RAIL / 2), 0.025, 0.025, "DS_Yellow")
        box(k, (0, y, RAIL_Z - RAIL / 2 - 0.01), (0.14, 0.06, 0.02), "DS_Yellow")
        box(k, (0, y - 0.05, 0.01), (0.3, 0.22, 0.02), "DS_Yellow")
    return k.finish(name)

def laser_turret(name):
    """The kart's laser turret (12-02), in the mining laser's spirit: a dark cannon body with orange hazard panels, two
    barrels with cyan emitter rings for the rapid fire, and a fat charge coil between them for the charged shot.
    Origin: its yaw/pitch pivot, on the mounting ring; the barrels point along +Y. A yoke turns with it."""
    k = Kit()
    # Yoke: a turntable and two cheeks.
    drum(k, 'z', (0, 0, -0.07), [(0.0, 0.08), (0.03, 0.08), (0.03, 0.06), (0.05, 0.05)], 12, lambda i: "DS_HullDark")
    for sx in (-1, 1):
        box(k, (sx * 0.1, 0.0, 0.02), (0.025, 0.1, 0.12), "DS_HullDark")
    # Body: a squat housing with orange side panels and cooling fins on top.
    rbox(k, (-0.085, -0.17, -0.045), (0.085, 0.12, 0.085), 0.025, "DS_Black", "DS_HullDark")
    for sx in (-1, 1):
        box(k, (sx * 0.087, -0.03, 0.02), (0.006, 0.16, 0.07), "DS_Orange")
    for i in range(5):
        box(k, (0, -0.13 + i * 0.045, 0.095), (0.14, 0.012, 0.02), "DS_Steel")
    # The charge coil: a fat barrel in the middle wrapped in glowing rings.
    cyl(k, (0, 0.12, 0.01), (0, 0.34, 0.01), 0.035, 10, "DS_HullDark")
    for j in range(4):
        y = 0.15 + j * 0.045
        drum(k, 'y', (0, y, 0.01), [(0.0, 0.035), (0.0, 0.048), (0.016, 0.048), (0.016, 0.035)], 10, lambda i: "DS_LaserGlow")
    drum(k, 'y', (0, 0.34, 0.01), [(0.0, 0.02), (0.0, 0.05), (0.03, 0.045), (0.03, 0.02)], 10, lambda i: "DS_Steel")
    # Twin rapid-fire barrels either side, each with an emitter ring at the muzzle.
    for sx in (-1, 1):
        cyl(k, (sx * 0.06, 0.1, -0.025), (sx * 0.06, 0.38, -0.025), 0.016, 8, "DS_Steel")
        drum(k, 'y', (sx * 0.06, 0.37, -0.025), [(0.0, 0.016), (0.0, 0.026), (0.025, 0.026), (0.025, 0.012)], 8, lambda i: "DS_LaserGlow")
    # A little sight on top.
    box(k, (0.05, 0.05, 0.11), (0.02, 0.06, 0.03), "DS_Orange")
    return k.finish(name)

def rear_axle(name):
    """The live rear axle, origin at its centre: the shaft, the big sprocket (under the engine's clutch), the brake
    disc, and a five-stud hub flange at each end."""
    k = Kit()
    H = REAR_AXLE_HALF
    cyl(k, (-H, 0, 0), (H, 0, 0), 0.02, 10, "DS_Steel")
    # Sprocket: a plate with teeth.
    teeth = 30
    pts_l, pts_r = [], []
    for i in range(teeth * 2):
        a = math.pi * i / teeth
        r = 0.105 if i % 2 == 0 else 0.095
        pts_l.append(Vector((SPROCKET_X - 0.004, math.cos(a) * r, math.sin(a) * r)))
        pts_r.append(Vector((SPROCKET_X + 0.004, math.cos(a) * r, math.sin(a) * r)))
    k.loft([pts_l, pts_r], lambda i: "DS_Black")
    drum(k, 'x', (SPROCKET_X, 0, 0), [(-0.03, 0.03), (-0.03, 0.04), (0.012, 0.04), (0.012, 0.03)], 8, lambda i: "DS_HullDark")
    # Brake disc.
    drum(k, 'x', (-0.40, 0, 0), [(-0.003, 0.03), (-0.003, 0.09), (0.003, 0.09), (0.003, 0.03)], 14, lambda i: "DS_Steel")
    # Hubs at the ends, studs out along X.
    for s in (-1, 1):
        prof = [(0, 0.03), (0, 0.075), (0.014, 0.075), (0.014, 0.03)]
        drum(k, 'x', (s * (H - 0.014) if s > 0 else -H, 0, 0), prof, 10, lambda i: "DS_Steel")
        for n in range(LUGS):
            a = 2 * math.pi * n / LUGS + math.pi / 2
            p = Vector((s * H, math.cos(a) * REAR_PCD * 0.62, math.sin(a) * REAR_PCD * 0.62))
            cyl(k, p, p + Vector((s * 0.035, 0, 0)), 0.006, 5, "DS_Steel")
    return k.finish(name)

def seat(name):
    """A black high-back kart seat, origin at its socket (under the middle of the cushion)."""
    k = Kit()
    rbox(k, (-0.21, -0.30, 0.0), (0.21, 0.12, 0.08), 0.04, "DS_Black", "DS_Rubber")
    # The back, leaning back, a padded panel on it.
    back = [Vector(p) for p in [(-0.21, -0.30, 0.04), (0.21, -0.30, 0.04), (0.21, -0.40, 0.56), (-0.21, -0.40, 0.56)]]
    back2 = [p + Vector((0, -0.06, 0.0)) for p in back]
    k.loft([back, back2], lambda i: "DS_Black")
    k.face([Vector((-0.21, -0.30, 0.04)), Vector((-0.21, -0.40, 0.56)), Vector((0.21, -0.40, 0.56)), Vector((0.21, -0.30, 0.04))], "DS_Black")
    k.face([Vector((-0.21, -0.36, 0.04)), Vector((0.21, -0.36, 0.04)), Vector((0.21, -0.46, 0.56)), Vector((-0.21, -0.46, 0.56))], "DS_Black")
    pad = [Vector(p) for p in [(-0.17, -0.295, 0.12), (0.17, -0.295, 0.12), (0.17, -0.385, 0.52), (-0.17, -0.385, 0.52)]]
    pad2 = [p + Vector((0, 0.03, 0.0)) for p in pad]
    k.loft([pad, pad2], lambda i: "DS_Rubber")
    rbox(k, (-0.17, -0.24, 0.08), (0.17, 0.08, 0.11), 0.03, "DS_Rubber")
    # Side bolsters.
    for s in (-1, 1):
        beam(k, (s * 0.2, -0.28, 0.12), (s * 0.2, -0.36, 0.48), 0.04, 0.06, "DS_Black")
    return k.finish(name)

def steering(name):
    """The steering column, origin at the upright's bushing: the shaft runs down the upright to a pitman arm at the foot
    and up to a three-spoke wheel tilted toward the driver."""
    k = Kit()
    axis = (UPRIGHT_TOP - UPRIGHT_FOOT).normalized()
    foot = -axis * ((UPRIGHT_TOP - UPRIGHT_FOOT).length - 0.04)
    hub = axis * 0.07
    cyl(k, foot, hub, 0.012, 6, "DS_Steel")
    beam(k, foot + axis * 0.02, foot + axis * 0.02 + Vector((0, 0.08, 0)), 0.03, 0.012, "DS_Steel")
    # The wheel: its normal leans back toward the seat.
    n = Vector((0, -0.62, 0.78)).normalized()
    u = Vector((1, 0, 0))
    v = n.cross(u).normalized()
    R = 0.15
    rim = [hub + (u * math.cos(2 * math.pi * i / 16) + v * math.sin(2 * math.pi * i / 16)) * R for i in range(17)]
    k.tube(rim, [0.016] * 17, 6, "DS_Rubber", cap=False)
    for a in (math.pi / 2 + 0.0, math.pi / 2 + 2.1, math.pi / 2 - 2.1):
        cyl(k, hub, hub + (u * math.cos(a) + v * math.sin(a)) * (R - 0.01), 0.008, 5, "DS_Steel")
    cyl(k, hub - n * 0.01, hub + n * 0.025, 0.03, 8, "DS_Black")
    return k.finish(name)

def chain(name):
    """The drive chain from the engine's clutch sprocket down to the axle sprocket, in kart coordinates (origin at the
    kart's origin). Shown once both the engine and the axle are fitted."""
    k = Kit()
    top = Vector((SPROCKET_X, ENGINE_SOCKET.y - 0.0, ENGINE_SOCKET.z + 0.11))  # engine sprocket height (its crank)
    bottom = Vector((SPROCKET_X, REAR_AXLE_Y, REAR_AXLE_Z))
    r_top, r_bot = 0.04, 0.10
    d = (top - bottom)
    d.x = 0
    dn = d.normalized()
    perp = Vector((0, -dn.z, dn.y))
    for side in (-1, 1):
        a = bottom + perp * r_bot * side
        b = top + perp * r_top * side
        beam(k, a, b, 0.012, 0.016, "DS_Black", up=(1, 0, 0))
    return k.finish(name)

def front_wheel(name):
    return wheel(name, FRONT_R, FRONT_W, FRONT_PCD, 7)

def rear_wheel(name):
    return wheel(name, REAR_R, REAR_W, REAR_PCD * 0.62, 11)

def wheel(name, R, W, pcd, seed):
    """A turf tyre on a pressed-steel rim, origin at the hub centre, axle along X, the outer face (and its five lug holes)
    at +X. Chunky chevron tread blocks round the crown."""
    rng = random.Random(seed)
    k = Kit()
    sides = 20
    k.loft([disc_ring('x', (-W / 2, 0, 0), R * 0.66, sides), disc_ring('x', (-W / 2, 0, 0), R * 0.92, sides),
            disc_ring('x', (-W / 2 + 0.025, 0, 0), R, sides), disc_ring('x', (W / 2 - 0.025, 0, 0), R, sides),
            disc_ring('x', (W / 2, 0, 0), R * 0.92, sides), disc_ring('x', (W / 2, 0, 0), R * 0.66, sides)],
           lambda i: "DS_Tyre", cap_bottom=False, cap_top=False)
    # Tread: two rows of offset blocks.
    for i in range(sides):
        a = 2 * math.pi * (i + 0.5) / sides
        for row, x in ((0, -W * 0.22), (1, W * 0.22)):
            aa = a + (math.pi / sides if row else 0.0)
            c = Vector((x, math.cos(aa) * (R + 0.008), math.sin(aa) * (R + 0.008)))
            box(k, c, (W * 0.36, 0.035, 0.018), "DS_Rubber", rx=math.degrees(aa) + 90 + (14 if row else -14))
    # The rim: a dished steel disc, a raised centre, the hub bore.
    k.loft([disc_ring('x', (-W / 2 + 0.01, 0, 0), R * 0.66, sides), disc_ring('x', (-W / 2 + 0.01, 0, 0), R * 0.4, sides),
            disc_ring('x', (0.0, 0, 0), R * 0.4, sides), disc_ring('x', (W / 2 - 0.01, 0, 0), R * 0.66, sides)],
           lambda i: "DS_Steel", cap_bottom=False, cap_top=False)
    k.loft([disc_ring('x', (W / 2 - 0.012, 0, 0), R * 0.66, sides), disc_ring('x', (W / 2 - 0.004, 0, 0), R * 0.64, sides),
            disc_ring('x', (W / 2 - 0.004, 0, 0), pcd + 0.035, sides), disc_ring('x', (W / 2 + 0.006, 0, 0), pcd + 0.02, sides),
            disc_ring('x', (W / 2 + 0.006, 0, 0), 0.025, sides)], lambda i: "DS_Steel", cap_bottom=False, cap_top=True)
    k.loft([disc_ring('x', (W / 2 + 0.007, 0, 0), 0.024, 10), disc_ring('x', (W / 2 + 0.03, 0, 0), 0.02, 10)], lambda i: "DS_Black")
    for n in range(LUGS):
        a = 2 * math.pi * n / LUGS + math.pi / 2
        box(k, (W / 2 + 0.0065, math.cos(a) * pcd, math.sin(a) * pcd), (0.002, 0.016, 0.016), "DS_Black", rx=math.degrees(a))
    return k.finish(name)

def lug_nut(name):
    """A wheel nut with a flange, its axis along X, origin at its back face."""
    k = Kit()
    k.loft([disc_ring('x', (0, 0, 0), 0.02, 12), disc_ring('x', (0.004, 0, 0), 0.02, 12)], lambda i: "DS_Chrome")
    hexa = [Vector((0.004, math.cos(math.pi / 3 * s) * 0.015, math.sin(math.pi / 3 * s) * 0.015)) for s in range(6)]
    k.loft([hexa, [p + Vector((0.022, 0, 0)) for p in hexa]], lambda i: "DS_Chrome")
    return k.finish(name)

# ---------------------------------------------------------------- the engine (GX200 layout, no badge)
GX = 1.1  # a touch over life size, to read on the kart

def gx_engine(name):
    """A single-cylinder 6.5 hp-class kart engine laid out like a Honda GX200, from Lawson's photo: grey aluminium
    crankcase and sump with four mounting feet; the red fan housing and slotted recoil cover on the +X side, with a
    plain round centre badge (no lettering), the black T-grip and the red stop switch; the cream fuel tank on top with a
    ribbed chrome cap; the black air cleaner on the -Y side with the carburettor and its choke, throttle and fuel levers
    under it; the finned cylinder under the tank, inclined toward +Y, with its spark plug and lead; the black muffler
    behind the tank; the keyed output shaft on -X with a centrifugal clutch and its sprocket. Origin: the middle of its
    base. Separately modelled from the kart, as asked."""
    k = Kit()
    def P(x, y, z):
        return Vector((x * GX, y * GX, z * GX))
    def rb(lo, hi, bevel, key, top=None):
        rbox(k, tuple(c * GX for c in lo), tuple(c * GX for c in hi), bevel * GX, key, top)
    # Sump and feet.
    rb((-0.125, -0.115, 0.0), (0.105, 0.135, 0.05), 0.02, "DS_Alu")
    for x in (-0.118, 0.118):
        for y in (-0.09, 0.09):
            box(k, P(x, y, 0.008), (0.04 * GX, 0.035 * GX, 0.016 * GX), "DS_Alu")
            cyl(k, P(x, y, 0.016), P(x, y, 0.024), 0.008 * GX, 6, "DS_Steel")
    # Crankcase.
    rb((-0.12, -0.105, 0.045), (0.10, 0.125, 0.21), 0.03, "DS_Alu")
    # PTO side cover and the output shaft, keyed, with a clutch drum and sprocket.
    drum(k, 'x', P(-0.12, 0.0, 0.115), [(0.0, 0.095 * GX), (-0.02 * GX, 0.09 * GX), (-0.032 * GX, 0.06 * GX), (-0.036 * GX, 0.03 * GX)], 12, lambda i: "DS_Alu")
    for i in range(6):
        a = 2 * math.pi * i / 6
        cyl(k, P(-0.135, math.cos(a) * 0.075, 0.115 + math.sin(a) * 0.075), P(-0.142, math.cos(a) * 0.075, 0.115 + math.sin(a) * 0.075), 0.007 * GX, 6, "DS_Steel")
    cyl(k, P(-0.15, 0.0, 0.115), P(-0.26, 0.0, 0.115), 0.0175 * GX, 10, "DS_Steel")
    box(k, P(-0.245, 0.0, 0.133), (0.02 * GX, 0.006 * GX, 0.006 * GX), "DS_Steel")
    drum(k, 'x', P(-0.175, 0.0, 0.115), [(0.0, 0.02 * GX), (0.0, 0.055 * GX), (-0.045 * GX, 0.055 * GX), (-0.045 * GX, 0.02 * GX)], 14, lambda i: "DS_Black")
    teeth = 12
    pts_a, pts_b = [], []
    for i in range(teeth * 2):
        a = math.pi * i / teeth
        r = (0.04 if i % 2 == 0 else 0.032) * GX
        pts_a.append(P(-0.226, 0, 0.115) + Vector((0, math.cos(a) * r, math.sin(a) * r)))
        pts_b.append(P(-0.234, 0, 0.115) + Vector((0, math.cos(a) * r, math.sin(a) * r)))
    k.loft([pts_a, pts_b], lambda i: "DS_Steel")
    # Fan housing (red) round the flywheel, reaching over toward the cylinder under the tank.
    hub_y, hub_z = 0.005, 0.15
    prof = [(0.0, 0.145 * GX), (0.06 * GX, 0.145 * GX), (0.07 * GX, 0.138 * GX)]
    drum(k, 'x', P(0.10, hub_y, hub_z), prof, 16, lambda i: "DS_EngineRed")
    rb((0.02, 0.06, 0.17), (0.165, 0.19, 0.285), 0.02, "DS_EngineRed")
    # Recoil starter cover: a red dome with radial slots and a plain dark badge.
    # A rounded rim, then a flat face (x 0.208) the slots are cut into.
    drum(k, 'x', P(0.168, hub_y, hub_z), [(0.0, 0.134 * GX), (0.022 * GX, 0.132 * GX), (0.036 * GX, 0.122 * GX), (0.04 * GX, 0.11 * GX), (0.04 * GX, 0.0)], 24, lambda i: "DS_EngineRed")
    face_x = 0.168 + 0.04 + 0.0015
    for i in range(30):
        a = 2 * math.pi * i / 30
        # Long slots inside, short ones in between near the rim, as on the real cover.
        for r0, r1 in ((0.052, 0.104),) if i % 2 == 0 else ((0.06, 0.104),):
            c = P(face_x, hub_y + math.cos(a) * (r0 + r1) / 2, hub_z + math.sin(a) * (r0 + r1) / 2)
            box(k, c, (0.003 * GX, (r1 - r0) * GX, 0.0075 * GX), "DS_Black", rx=math.degrees(a))
    # The round centre badge: dark and plain (no maker's name), with a thin red ring.
    drum(k, 'x', P(face_x, hub_y, hub_z), [(0.0, 0.046 * GX), (0.003 * GX, 0.046 * GX), (0.003 * GX, 0.0)], 20, lambda i: "DS_Black")
    drum(k, 'x', P(face_x + 0.0032, hub_y, hub_z), [(0.0, 0.032 * GX), (0.001 * GX, 0.032 * GX), (0.001 * GX, 0.0)], 20, lambda i: "DS_HullDark")
    for a in (0.6, 2.4, 4.2):
        cyl(k, P(0.198, hub_y + math.cos(a) * 0.126, hub_z + math.sin(a) * 0.126), P(0.206, hub_y + math.cos(a) * 0.126, hub_z + math.sin(a) * 0.126), 0.008 * GX, 6, "DS_Steel")
    # Recoil T-grip and rope guide on the -Y side.
    cyl(k, P(0.16, -0.12, 0.18), P(0.17, -0.15, 0.18), 0.006 * GX, 5, "DS_Black")
    k.tube([P(0.175, -0.165, 0.12), P(0.178, -0.17, 0.18), P(0.175, -0.165, 0.24)], [0.017 * GX, 0.014 * GX, 0.017 * GX], 6, "DS_Black")
    # Stop switch: a red knob on a black boss, +Y side of the housing, with its yellow lead.
    box(k, P(0.16, 0.165, 0.175), (0.02 * GX, 0.03 * GX, 0.04 * GX), "DS_Black")
    box(k, P(0.172, 0.17, 0.18), (0.018 * GX, 0.02 * GX, 0.028 * GX), "DS_EngineRed")
    k.tube([P(0.155, 0.18, 0.16), P(0.12, 0.19, 0.12), P(0.06, 0.15, 0.07)], [0.004 * GX] * 3, 4, "DS_Yellow")
    # Fuel tank: cream, rounded, a seam band round it, a ribbed chrome cap.
    rb((-0.10, -0.03, 0.27), (0.175, 0.205, 0.375), 0.04, "DS_TankWhite")
    rb((-0.105, -0.035, 0.30), (0.18, 0.21, 0.31), 0.04, "DS_TankWhite")
    cap_c = P(0.07, 0.11, 0.375)
    drum(k, 'z', cap_c, [(0.0, 0.035 * GX), (0.012 * GX, 0.04 * GX), (0.022 * GX, 0.038 * GX), (0.028 * GX, 0.02 * GX), (0.03 * GX, 0.0)], 12, lambda i: "DS_Chrome")
    for i in range(8):
        a = 2 * math.pi * i / 8
        box(k, cap_c + Vector((math.cos(a) * 0.036 * GX, math.sin(a) * 0.036 * GX, 0.014 * GX)), (0.012 * GX, 0.012 * GX, 0.018 * GX), "DS_Chrome", rz=math.degrees(a))
    # Muffler behind the tank (toward -X), black with ribs and a stubby outlet.
    rb((-0.165, 0.0, 0.25), (-0.06, 0.19, 0.355), 0.02, "DS_Black")
    for y in (0.04, 0.08, 0.12, 0.16):
        box(k, P(-0.168, y, 0.30), (0.006 * GX, 0.012 * GX, 0.08 * GX), "DS_HullDark")
    cyl(k, P(-0.12, 0.19, 0.27), P(-0.12, 0.22, 0.25), 0.014 * GX, 8, "DS_HullDark")
    # Cylinder with cooling fins, inclined toward +Y under the tank, its head and spark plug.
    base = P(-0.02, 0.09, 0.14)
    d = Vector((0, math.sin(math.radians(60)), math.cos(math.radians(60))))
    for i in range(8):
        c = base + d * (0.012 + i * 0.014) * GX
        fin = [c + Vector((x, -d.z * y, d.y * y)) for x, y in ((-0.075 * GX, -0.06 * GX), (0.075 * GX, -0.06 * GX), (0.075 * GX, 0.06 * GX), (-0.075 * GX, 0.06 * GX))]
        k.loft([fin, [p + d * 0.004 * GX for p in fin]], lambda j: "DS_Alu")
    cyl(k, base, base + d * 0.12 * GX, 0.045 * GX, 10, "DS_Alu")
    head = base + d * 0.13 * GX
    k.loft([[head + Vector((x, -d.z * y, d.y * y)) for x, y in ((-0.07 * GX, -0.055 * GX), (0.07 * GX, -0.055 * GX), (0.07 * GX, 0.055 * GX), (-0.07 * GX, 0.055 * GX))],
            [head + d * 0.04 * GX + Vector((x, -d.z * y, d.y * y)) for x, y in ((-0.06 * GX, -0.045 * GX), (0.06 * GX, -0.045 * GX), (0.06 * GX, 0.045 * GX), (-0.06 * GX, 0.045 * GX))]],
           lambda j: "DS_Alu")
    plug_at = head + d * 0.02 * GX + Vector((0.07 * GX, 0, 0))
    cyl(k, plug_at, plug_at + Vector((0.03 * GX, 0.01 * GX, 0.0)), 0.009 * GX, 6, "DS_Chrome")
    k.tube([plug_at + Vector((0.03 * GX, 0.01 * GX, 0)), plug_at + Vector((0.06 * GX, 0.015 * GX, 0.0)), plug_at + Vector((0.075 * GX, -0.01 * GX, -0.04 * GX))], [0.013 * GX, 0.012 * GX, 0.006 * GX], 6, "DS_Black")
    k.tube([plug_at + Vector((0.075 * GX, -0.01 * GX, -0.04 * GX)), P(0.11, 0.12, 0.16)], [0.005 * GX, 0.005 * GX], 4, "DS_Black")
    # Air cleaner on the -Y side: a black two-part box with a wing nut on top, and its carb and levers below.
    rb((-0.10, -0.245, 0.16), (0.095, -0.12, 0.30), 0.018, "DS_Black")
    rb((-0.105, -0.25, 0.25), (0.10, -0.115, 0.265), 0.018, "DS_HullDark")
    rb((-0.095, -0.24, 0.265), (0.09, -0.125, 0.345), 0.014, "DS_Black")
    cyl(k, P(-0.005, -0.19, 0.345), P(-0.005, -0.19, 0.365), 0.012 * GX, 6, "DS_Black")
    box(k, P(-0.005, -0.19, 0.372), (0.04 * GX, 0.008 * GX, 0.02 * GX), "DS_Black")
    rb((-0.065, -0.16, 0.095), (0.03, -0.105, 0.16), 0.01, "DS_Alu")
    box(k, P(-0.02, -0.17, 0.12), (0.06 * GX, 0.02 * GX, 0.03 * GX), "DS_Black")  # float bowl
    beam(k, P(0.02, -0.165, 0.15), P(0.06, -0.19, 0.17), 0.008 * GX, 0.004 * GX, "DS_Black")  # choke
    beam(k, P(-0.04, -0.165, 0.10), P(-0.07, -0.20, 0.09), 0.008 * GX, 0.004 * GX, "DS_Black")  # fuel valve
    beam(k, P(0.03, -0.12, 0.2), P(0.08, -0.135, 0.24), 0.01 * GX, 0.004 * GX, "DS_Steel")  # throttle
    box(k, P(0.082, -0.137, 0.243), (0.02 * GX, 0.012 * GX, 0.012 * GX), "DS_Black")
    k.tube([P(0.0, 0.0, 0.27), P(-0.02, -0.08, 0.2), P(-0.03, -0.12, 0.15)], [0.004 * GX] * 3, 4, "DS_Black")  # fuel line
    # Oil filler cap low on the +Y side, and the drain bolt.
    cyl(k, P(-0.07, 0.125, 0.07), P(-0.07, 0.155, 0.08), 0.022 * GX, 8, "DS_Alu")
    box(k, P(-0.07, 0.16, 0.082), (0.012 * GX, 0.016 * GX, 0.04 * GX), "DS_HullDark")
    cyl(k, P(0.08, 0.135, 0.03), P(0.08, 0.15, 0.03), 0.01 * GX, 6, "DS_Steel")
    return k.finish(name)

# ---------------------------------------------------------------- the impact wrench (no maker's name)
def impact_wrench(name):
    """A cordless impact wrench, origin at the tip of its socket, the drive along +Y (it points at the nut along +Y).
    Black socket and anvil, a satin hammer case, an orange-and-black motor body, a rubber grip going down to a trigger,
    and a slide-on battery pack at the foot. A little LED under the nose."""
    k = Kit()
    # Socket and anvil.
    drum(k, 'y', (0, 0, 0), [(0.0, 0.016), (0.0, 0.022), (-0.055, 0.022), (-0.055, 0.017), (-0.07, 0.012)], 6, lambda i: "DS_Black")
    box(k, (0, -0.075, 0), (0.016, 0.02, 0.016), "DS_Steel")
    # Hammer case.
    drum(k, 'y', (0, -0.08, 0), [(0.0, 0.026), (-0.01, 0.034), (-0.06, 0.04), (-0.07, 0.044)], 12, lambda i: "DS_Steel")
    # Motor body.
    drum(k, 'y', (0, -0.15, 0), [(0.0, 0.046), (-0.02, 0.05), (-0.1, 0.05), (-0.12, 0.046), (-0.13, 0.03), (-0.13, 0.0)], 12, lambda i: "DS_Orange" if i < 2 else "DS_Black")
    for y in (-0.255, -0.262, -0.269):
        box(k, (0.049, y, 0.0), (0.004, 0.003, 0.03), "DS_Black")
        box(k, (-0.049, y, 0.0), (0.004, 0.003, 0.03), "DS_Black")
    box(k, (0, -0.2, 0.046), (0.05, 0.08, 0.012), "DS_Black")
    # Grip and trigger.
    k.tube([(0, -0.22, -0.03), (0, -0.225, -0.1), (0, -0.215, -0.17)], [0.024, 0.022, 0.026], 8, "DS_Rubber")
    k.tube([(0, -0.235, -0.04), (0, -0.24, -0.1), (0, -0.232, -0.16)], [0.02, 0.018, 0.02], 8, "DS_Orange")
    box(k, (0, -0.19, -0.06), (0.016, 0.02, 0.035), "DS_Black", rx=-10)
    box(k, (0.022, -0.21, -0.02), (0.006, 0.012, 0.01), "DS_Black")  # forward/reverse
    # Battery at the foot.
    rbox(k, (-0.045, -0.29, -0.23), (0.045, -0.15, -0.17), 0.012, "DS_Orange", "DS_Black")
    rbox(k, (-0.04, -0.28, -0.245), (0.04, -0.16, -0.228), 0.01, "DS_Black")
    box(k, (0, -0.155, -0.205), (0.02, 0.008, 0.012), "DS_Red")
    # LED.
    box(k, (0, -0.13, -0.04), (0.012, 0.01, 0.008), "DS_Yellow")
    return k.finish(name)

def parts_tarp(name):
    """A blue tarp the parts lie on, 2.4 x 1.6 m, slightly crumpled, with brass grommets."""
    rng = random.Random(5)
    k = Kit()
    nx, ny, W, D = 6, 4, 2.4, 1.6
    pts = [[Vector((-W / 2 + W * i / nx, -D / 2 + D * j / ny, 0.008 + rng.uniform(0, 0.012))) for i in range(nx + 1)] for j in range(ny + 1)]
    for j in range(ny):
        for i in range(nx):
            k.face([pts[j][i], pts[j][i + 1], pts[j + 1][i + 1], pts[j + 1][i]], "DS_Tarp")
    for x in (-W / 2 + 0.05, W / 2 - 0.05):
        for y in (-D / 2 + 0.05, D / 2 - 0.05):
            cyl(k, (x, y, 0.0), (x, y, 0.024), 0.02, 6, "DS_Yellow")
    return k.finish(name)

BUILDERS = [
    ("DesertGoKartFrame", gokart_frame),
    ("DesertGoKartRearAxle", rear_axle),
    ("DesertGoKartEngine", gx_engine),
    ("DesertGoKartSeat", seat),
    ("DesertGoKartSteering", steering),
    ("DesertGoKartChain", chain),
    ("DesertGoKartFrontWheel", front_wheel),
    ("DesertGoKartRearWheel", rear_wheel),
    ("DesertGoKartLugNut", lug_nut),
    ("DesertImpactWrench", impact_wrench),
    ("DesertPartsTarp", parts_tarp),
    ("DesertGoKartStands", jack_stands),
    ("DesertKartTurret", laser_turret),
]

def assemble_preview(objs):
    """Puts copies of the parts at their sockets, as a check that they fit, in a collection that isn't exported."""
    coll = bpy.data.collections.get("Assembled") or bpy.data.collections.new("Assembled")
    if coll.name not in scene.collection.children:
        scene.collection.children.link(coll)
    for o in list(coll.objects):
        bpy.data.objects.remove(o, do_unlink=True)
    def put(src, loc, yaw):
        c = bpy.data.objects.new(src.name + "_fit", src.data)
        c.location = Vector(loc) + Vector((0, 0, 0))
        c.rotation_euler = (0, 0, math.radians(yaw))
        coll.objects.link(c)
        return c
    by = {o.name: o for o in objs}
    put(by["DesertGoKartFrame"], (0, 0, 0), 0)
    put(by["DesertKartTurret"], tuple(TURRET_PIVOT), 0)
    put(by["DesertGoKartChain"], (0, 0, 0), 0)
    for part in ("DesertGoKartRearAxle", "DesertGoKartEngine", "DesertGoKartSeat", "DesertGoKartSteering"):
        loc, yaw = SOCKETS[part]
        put(by[part], loc, yaw)
    for slot in ("FrontLeft", "FrontRight", "RearLeft", "RearRight"):
        loc, yaw = SOCKETS[slot]
        w = by["DesertGoKartFrontWheel" if slot.startswith("Front") else "DesertGoKartRearWheel"]
        put(w, loc, yaw)
    return coll

os.makedirs(MODELS, exist_ok=True)
os.makedirs(ART, exist_ok=True)
wanted = {s.strip() for s in os.environ.get("DESERT_GOKART_ONLY", "").split(",") if s.strip()}
export = os.environ.get("DESERT_GOKART_EXPORT", "1") != "0"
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
    bpy.ops.wm.save_as_mainfile(filepath=os.path.join(ART, "DesertGoKart.blend"), copy=True)
print("DESERT_GOKART", [(o.name, [round(c, 3) for c in o.dimensions], sum(len(p.vertices) - 2 for p in o.data.polygons)) for o in built])
