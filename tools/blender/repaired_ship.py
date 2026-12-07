# The GRS Rusty Wrench, repaired (Adam, 12-06: "a fully repaired ship model made in Blender, for the opening and the
# ending"), and its blue thruster plume ("replace the fire contrail with glowy blue sparking effects like the mining
# laser, made in Blender").
#
# The ship is built on the same station profile as the wreck (crashed_ship.py, CrashSiteWreckBuilder.cs), with the
# dents taken out and every plate back, so it lines up with the wreck in the Wasteland's staged repair. Its parts keep
# the wreck's names, which the ending's timelapse swaps one by one:
#   "Hull Shell"     the closed, panelled hull with the canopy frame, the nose and the main engine block;
#   "Wings And Fin"  both wings whole, with nav lights (port red, starboard green), and the tail fin;
#   "Dressing"       the thruster pods, nose thrusters, antenna, landing legs and belly lift ports;
# and adds three more:
#   "Cockpit"        the inside: floor, bulkhead, seat, dash with screens and dials, yoke, throttles, side consoles,
#                    an overhead panel and the dashcam (the prologue's opening shot);
#   "Canopy Glass"   tinted glass, seen from both sides;
#   "Clutter"        the mess (removable): bottles, a big scotch, burgers, wrappers, fries, soda cups, cans, a pizza box.
# Empties mark where the thrusters fire from and where the cameras sit: "Thruster Main L/R" and "Thruster Pod L/R"
# (exhaust out of the back), "Thruster Lift FL/FR/BL/BR" (exhaust down), "Pilot Eye" and "Dashcam".
#
# The plume (ShipThruster.fbx) is five separate meshes along +Z (the exhaust direction in Unity), 1 m across at the
# nozzle and 4 m long, for ShipThrusters.cs to scale, flicker and spin: an outer glow cone, a bright core, three shock
# diamonds, a flare disc at the nozzle and three jagged arcs that crackle round the plume like the laser's coils.
#
# Coordinates as crashed_ship.py: Unity hull space (x starboard, y up, z nose) through U(). Material names start RS_
# (ship) and TH_ (thruster); Unity swaps in its own by name (Scripts/Cutscenes/ShipModels.cs).
#
# Run inside Blender (Blender MCP: exec this file), or headless:
#   blender --background --python tools/blender/repaired_ship.py [-- --no-render]
import bpy, math, os, sys, random, importlib
from mathutils import Vector, Matrix

HERE = os.path.dirname(os.path.abspath(__file__)) if "__file__" in globals() else os.path.expanduser("~/signal-lost/tools/blender")
if HERE not in sys.path:
    sys.path.insert(0, HERE)
import crashed_ship as cs  # noqa: E402
importlib.reload(cs)

REPO = os.environ.get("SIGNAL_LOST_REPO") or os.path.dirname(os.path.dirname(HERE))
OUT = os.path.join(REPO, "signal-lost", "Assets", "Resources", "SignalLostModels")
ART = os.path.join(REPO, "art", "repaired-ship")
BLEND = os.path.join(ART, "RepairedShip.blend")

U = cs.U
STATIONS, SIDES, NOSE_TIP = cs.STATIONS, cs.SIDES, cs.NOSE_TIP

# name: (gamma colour, roughness, metallic, emission colour or None, alpha)
PALETTE = {
    "RS_Hull": ((0.9, 0.88, 0.83), 0.55, 0.1, None, 1),
    "RS_Stripe": ((0.95, 0.47, 0.13), 0.5, 0.05, None, 1),
    "RS_Seam": ((0.3, 0.29, 0.27), 0.8, 0.2, None, 1),
    "RS_Metal": ((0.46, 0.48, 0.52), 0.4, 0.75, None, 1),
    "RS_Dark": ((0.13, 0.13, 0.15), 0.8, 0.3, None, 1),
    "RS_Black": ((0.05, 0.05, 0.06), 0.6, 0.0, None, 1),
    "RS_Yellow": ((0.98, 0.78, 0.12), 0.6, 0.0, None, 1),
    "RS_NavGreen": ((0.2, 1.0, 0.45), 0.4, 0.0, (0.3, 1.0, 0.5), 1),
    "RS_NavRed": ((1.0, 0.12, 0.08), 0.4, 0.0, (1.0, 0.1, 0.05), 1),
    "RS_Glass": ((0.47, 0.75, 0.9), 0.1, 0.0, None, 0.35),
    "RS_Thrust": ((0.3, 0.95, 1.0), 0.3, 0.0, (0.3, 0.95, 1.0), 1),
    "RS_Screen": ((0.25, 0.85, 0.75), 0.3, 0.0, (0.25, 0.85, 0.75), 1),
    "RS_ScreenAmber": ((1.0, 0.65, 0.2), 0.3, 0.0, (1.0, 0.6, 0.15), 1),
    "RS_Dial": ((0.9, 0.9, 0.85), 0.4, 0.0, None, 1),
    "RS_Seat": ((0.42, 0.24, 0.14), 0.7, 0.0, None, 1),
    "RS_Wall": ((0.36, 0.37, 0.4), 0.7, 0.3, None, 1),
    # The clutter.
    "RS_BottleGreen": ((0.16, 0.45, 0.22), 0.15, 0.0, None, 1),
    "RS_BottleBrown": ((0.45, 0.25, 0.08), 0.15, 0.0, None, 1),
    "RS_Scotch": ((0.78, 0.47, 0.12), 0.1, 0.0, None, 1),
    "RS_Label": ((0.93, 0.88, 0.74), 0.7, 0.0, None, 1),
    "RS_Bun": ((0.86, 0.6, 0.3), 0.7, 0.0, None, 1),
    "RS_Patty": ((0.3, 0.17, 0.1), 0.8, 0.0, None, 1),
    "RS_Lettuce": ((0.42, 0.72, 0.2), 0.6, 0.0, None, 1),
    "RS_Cheese": ((1.0, 0.8, 0.2), 0.5, 0.0, None, 1),
    "RS_Paper": ((0.93, 0.9, 0.82), 0.8, 0.0, None, 1),
    "RS_FastRed": ((0.86, 0.15, 0.12), 0.6, 0.0, None, 1),
    "RS_Fry": ((0.98, 0.82, 0.35), 0.7, 0.0, None, 1),
    "RS_Can": ((0.72, 0.74, 0.77), 0.3, 0.8, None, 1),
    "RS_Cardboard": ((0.72, 0.55, 0.35), 0.9, 0.0, None, 1),
    # The plume.
    "TH_Outer": ((0.3, 0.8, 1.0), 0.5, 0.0, (0.3, 0.8, 1.0), 0.35),
    "TH_Core": ((0.75, 0.97, 1.0), 0.5, 0.0, (0.7, 0.97, 1.0), 0.85),
    "TH_Diamond": ((0.55, 0.92, 1.0), 0.5, 0.0, (0.5, 0.95, 1.0), 0.6),
    "TH_Flare": ((0.6, 0.95, 1.0), 0.5, 0.0, (0.6, 0.95, 1.0), 0.7),
    "TH_Arc": ((0.85, 1.0, 1.0), 0.5, 0.0, (0.8, 1.0, 1.0), 1),
}

# crashed_ship's helpers (panel, fin, airfoil) ask for its Wreck* keys: they point at the matching RS_ material.
ALIASES = {"WreckHull": "RS_Hull", "WreckStripe": "RS_Stripe", "WreckPanelSeam": "RS_Seam", "WreckMetal": "RS_Metal",
           "WreckInterior": "RS_Dark", "WreckWarningBlack": "RS_Black", "WreckWarningYellow": "RS_Yellow",
           "WreckNavLight": "RS_NavGreen", "WreckFaultLamp": "RS_NavRed", "WreckScorch": "RS_Dark"}


def materials():
    mats = {}
    for name, (rgb, rough, metal, emit, alpha) in PALETTE.items():
        m = bpy.data.materials.get(name) or bpy.data.materials.new(name)
        m.use_nodes = True
        p = next(n for n in m.node_tree.nodes if n.type == "BSDF_PRINCIPLED")
        lin = cs.srgb(*rgb)
        p.inputs["Base Color"].default_value = (*lin, 1.0)
        p.inputs["Roughness"].default_value = rough
        p.inputs["Metallic"].default_value = metal
        p.inputs["Alpha"].default_value = alpha
        if emit is not None:
            p.inputs["Emission Color"].default_value = (*cs.srgb(*emit), 1.0)
            p.inputs["Emission Strength"].default_value = 4.0
        else:
            p.inputs["Emission Strength"].default_value = 0.0
        if alpha < 1:
            try:
                m.surface_render_method = 'BLENDED'
            except (AttributeError, TypeError):
                pass
        m.diffuse_color = (*lin, alpha)
        mats[name] = m
    for alias, name in ALIASES.items():
        mats[alias] = mats[name]
    return mats


def R(s, j):
    """The hull's rings without the wreck's dents."""
    return cs.clean_ring(s, j)


def axis(s, p):
    return Vector((0.0, STATIONS[s][3], p.z))


def ring_loop(centre, axis_dir, radius, n=12):
    c, ax = Vector(centre), Vector(axis_dir).normalized()
    ref = Vector((0, 1, 0)) if abs(ax.y) < 0.9 else Vector((1, 0, 0))
    u = ax.cross(ref).normalized()
    w = ax.cross(u).normalized()
    pts = [c + (u * math.cos(2 * math.pi * i / n) + w * math.sin(2 * math.pi * i / n)) * radius for i in range(n)]
    return pts + [pts[0]]


def coil(k, centre, axis_dir, radius, thick, key, n=12):
    """A thin glowing ring (the laser's charge coils), as a closed tube."""
    k.tube(ring_loop(centre, axis_dir, radius, n), [thick] * (n + 1), 4, key, caps=False)


# ---------------------------------------------------------------- the hull

def hull_shell(k):
    rnd = random.Random(4511)
    last = len(STATIONS) - 1
    for s in range(last):
        for j in range(SIDES):
            if cs.canopy(s, j):
                continue
            a, b, c, d = R(s, j), R(s, j + 1), R(s + 1, j + 1), R(s + 1, j)
            m = (a + b + c + d) / 4
            out = (m - Vector((0, (STATIONS[s][3] + STATIONS[s + 1][3]) / 2, m.z))).normalized()
            key = "WreckStripe" if j in (0, 6) or (s == 0 and j == 3) else "WreckHull"
            cs.panel(k, a, b, c, d, out, key, rnd)
    # The nose cone, with an orange tip.
    tip_at = 0.72
    for j in range(SIDES):
        a, b = R(last, j), R(last, j + 1)
        ta, tb = a.lerp(NOSE_TIP, tip_at), b.lerp(NOSE_TIP, tip_at)
        out = (a + b) / 2 - Vector((0, STATIONS[last][3], (a.z + b.z) / 2)) + Vector((0, 0, 0.6))
        k.poly([a, b, tb, ta], "RS_Hull", out)
        k.poly([ta, tb, NOSE_TIP], "RS_Stripe", out + Vector((0, 0, 0.8)))
    # The canopy frame: arcs at each station and struts between them, round the glass.
    for s in (5, 6, 7):
        arc = [proud(R(s, j), s, 0.04) for j in range(1, 6)]
        k.tube(arc, [0.09 if s == 5 else 0.07] * len(arc), 4, "RS_Stripe" if s == 5 else "RS_Metal", caps=True)
    for j in range(1, 6):
        k.tube([proud(R(s, j), s, 0.04) for s in (5, 6, 7)], [0.06] * 3, 4, "RS_Metal", caps=True)
    engine_block(k)


def proud(p, s, by):
    a = axis(s, p)
    return p + (p - a).normalized() * by


def engine_block(k):
    """The tail closed by a collar and a plate, with the two main engine bells (coils glowing in their throats)."""
    tail = [R(0, j) for j in range(SIDES)]
    cz = STATIONS[0][0]
    ax = Vector((0, STATIONS[0][3], cz))
    outer = [ax + (p - ax) * 1.05 + Vector((0, 0, 0.3)) for p in tail]
    back = [ax + (p - ax) * 1.05 + Vector((0, 0, -0.3)) for p in tail]
    for j in range(SIDES):
        jn = (j + 1) % SIDES
        k.poly([outer[j], outer[jn], back[jn], back[j]], "RS_Metal", (outer[j] + outer[jn]) / 2 - ax)
        k.poly([tail[j], tail[jn], outer[jn], outer[j]], "RS_Seam", (tail[j] + tail[jn]) / 2 - ax)
    k.poly(back, "RS_Dark", Vector((0, 0, -1)))
    for side in (-1, 1):
        c = Vector((1.15 * side, 2.25, cz - 0.3))
        bell(k, c, 1.0)


def bell(k, at, size):
    """An engine bell opening backward (-z) from at, with glowing coils inside."""
    k.lathe(at, (0, 0, -1), [(0.45 * size, -0.05), (0.62 * size, 0.25), (0.92 * size, 1.05 * size), (0.98 * size, 1.12 * size),
                            (0.9 * size, 1.12 * size), (0.58 * size, 0.3), (0.4 * size, 0.05)], 12,
            lambda i, j: "RS_Stripe" if i == 3 else "RS_Metal")
    k.lathe(at + Vector((0, 0, -0.08)), (0, 0, -1), [(0.42 * size, 0.0), (0.05, 0.02)], 12, "RS_Thrust")
    for t in (0.35, 0.6, 0.85):
        coil(k, at + Vector((0, 0, -t * size)), (0, 0, 1), (0.55 + 0.38 * t) * size, 0.035 * size, "RS_Thrust")


# ---------------------------------------------------------------- wings and fin

def wings_and_fin(k):
    for side in (-1, 1):
        cs.airfoil(k, Vector((3.2 * side, 1.6, 2.0)), Vector((3.2 * side, 1.6, -6.5)), Vector((10.5 * side, 1.1, -2.5)),
                   Vector((10.5 * side, 1.1, -5.5)), 0.42, 0.16, lambda i, j: "RS_Stripe" if i >= 3 else "RS_Hull", steps=4)
        # Flap lines, a fence and the tip's nav light (port red, starboard green).
        for u in (0.25, 0.5):
            a = Vector((3.2 * side, 1.6, -6.5)).lerp(Vector((10.5 * side, 1.1, -5.5)), u)
            b = Vector((3.2 * side, 1.6, -6.5)).lerp(Vector((10.5 * side, 1.1, -5.5)), u + 0.22)
            k.tube([a + Vector((0, 0.22, 0.9)), b + Vector((0, 0.18, 0.7))], [0.03, 0.03], 4, "RS_Seam")
        k.box((10.45 * side, 1.25, -4.0), (0.2, 0.2, 0.32), "RS_NavGreen" if side > 0 else "RS_NavRed")
        k.slab([(6.6 * side, 1.95, 0.2), (6.6 * side, 1.95, -3.5), (6.6 * side, 2.35, -2.6), (6.6 * side, 2.3, -0.2)], 0.08, "RS_Metal")
        k.box((3.25 * side, 1.75, -2.2), (0.6, 0.5, 8.2), "RS_Seam", Matrix.Rotation(math.radians(-6 * side), 3, 'Z'))
    cs.fin(k, False)


# ---------------------------------------------------------------- dressing: pods, thrusters, antenna, legs

POD_Y, POD_X = 3.35, 2.95
SOCKETS = {}


def dressing(k):
    for side in (-1, 1):
        x = POD_X * side
        k.lathe((x, POD_Y, -6.6), (0, 0, -1), [(0.05, -0.6), (0.38, -0.25), (0.55, 0.3), (0.58, 2.8), (0.5, 3.6), (0.42, 3.9)], 8,
                lambda i, j: "RS_Stripe" if i == 2 else "RS_Metal")
        bell(k, Vector((x, POD_Y, -10.45)), 0.62)
        k.box((x - 0.55 * side, POD_Y - 0.35, -8.0), (0.7, 0.25, 1.8), "RS_Seam", Matrix.Rotation(math.radians(30 * side), 3, 'Z'))
        SOCKETS["Thruster Pod " + ("R" if side > 0 else "L")] = Vector((x, POD_Y, -10.55))
        SOCKETS["Thruster Main " + ("R" if side > 0 else "L")] = Vector((1.15 * side, 2.25, STATIONS[0][0] - 0.4))
    # Antenna mast and dish, with its lamp.
    base = Vector((-0.9, 5.0, -6.3))
    tipp = base + Vector((-0.55, 1.6, 0.0))
    k.tube([base, base.lerp(tipp, 0.5) + Vector((0.05, 0, 0)), tipp], [0.07, 0.06, 0.05], 6, "RS_Metal")
    k.lathe(tipp + Vector((-0.15, 0.25, 0)), (-0.45, 0.6, 0.4), [(0.03, -0.05), (0.42, 0.1), (0.46, 0.16), (0.04, 0.06)], 10, "RS_Hull")
    k.box(tipp + Vector((0, 0.05, 0)), (0.14, 0.14, 0.14), "RS_NavRed")
    # The vent grille on the tail's back and the sensor blister on the spine.
    for i in range(5):
        k.box((-1.25 + i * 0.3, 4.62, -8.2), (0.12, 0.12, 1.5), "RS_Black", Matrix.Rotation(math.radians(8), 3, 'Z'))
    k.box((-0.65, 4.53, -8.2), (1.7, 0.06, 1.8), "RS_Metal", Matrix.Rotation(math.radians(8), 3, 'Z'))
    k.lathe((0.6, 5.15, 1.6), (0, 1, 0), [(0.55, 0.0), (0.5, 0.18), (0.32, 0.32), (0.05, 0.38)], 8, lambda i, j: "RS_Metal" if i < 2 else "RS_NavGreen")
    # Nose thruster quads.
    for side in (-1, 1):
        at = Vector((1.75 * side, 3.1, 9.6))
        k.box(at, (0.35, 0.35, 0.5), "RS_Metal")
        for dz in (-0.12, 0.12):
            k.lathe(at + Vector((0.18 * side, 0, dz)), (side, 0, 0), [(0.06, 0), (0.1, 0.12), (0.08, 0.14)], 6, "RS_Thrust")
    # Landing legs: a nose leg and two mains, down to the ground (y 0), on round pads.
    for top, foot in ((Vector((0, 0.7, 9.0)), Vector((0, 0.08, 9.3))),
                      (Vector((2.0, 1.1, -3.0)), Vector((2.7, 0.08, -3.2))),
                      (Vector((-2.0, 1.1, -3.0)), Vector((-2.7, 0.08, -3.2)))):
        knee = top.lerp(foot, 0.5) + Vector((0, 0, 0.25))
        k.tube([top, knee, foot], [0.13, 0.11, 0.1], 6, "RS_Metal")
        k.tube([top + Vector((0, -0.1, -0.5)), knee], [0.06, 0.06], 5, "RS_Seam")
        k.lathe(foot, (0, 1, 0), [(0.45, -0.08), (0.5, -0.04), (0.42, 0.06), (0.12, 0.09)], 10, "RS_Black")
    # Belly lift ports: four glowing grates facing down (the take-off lifts on them).
    for name, at in (("FL", Vector((-1.3, 0.62, 5.6))), ("FR", Vector((1.3, 0.62, 5.6))),
                     ("BL", Vector((-1.55, 0.3, -6.2))), ("BR", Vector((1.55, 0.3, -6.2)))):
        k.lathe(at + Vector((0, 0.1, 0)), (0, -1, 0), [(0.5, 0.0), (0.55, 0.12), (0.42, 0.14)], 10, "RS_Metal")
        k.lathe(at + Vector((0, 0.08, 0)), (0, -1, 0), [(0.4, 0.0), (0.05, 0.01)], 10, "RS_Thrust")
        for dx in (-0.2, 0.0, 0.2):
            k.box(at + Vector((dx, 0.0, 0)), (0.05, 0.05, 0.8), "RS_Black")
        SOCKETS["Thruster Lift " + name] = at + Vector((0, -0.05, 0))
    # Belly skids.
    for side in (-1, 1):
        k.box((0.9 * side, 0.55, 1.0), (0.4, 0.25, 12.0), "RS_Metal")


# ---------------------------------------------------------------- the cockpit

EYE = Vector((0.0, 3.75, 6.35))
DASH = Vector((0.0, 3.42, 8.5))
DASH_TILT = Matrix.Rotation(math.radians(-25), 3, 'X')


def on_dash(x, z, up=0.05):
    """A point on the dash's sloped top: x across, z along the slope (toward the nose)."""
    return DASH + DASH_TILT @ Vector((x, 0.05 + up, z))


def cockpit(k):
    k.box((0, 2.25, 7.4), (3.4, 0.12, 4.8), "RS_Dark")
    # The inside of the skin round the cockpit (the hull's plates face out only), and inside the nose.
    last = len(STATIONS) - 1
    for s in range(5, last):
        for j in range(SIDES):
            if cs.canopy(s, j):
                continue
            quad = [R(s, j), R(s, j + 1), R(s + 1, j + 1), R(s + 1, j)]
            m = sum(quad, Vector()) / 4
            centre = Vector((0, (STATIONS[s][3] + STATIONS[s + 1][3]) / 2, m.z))
            k.poly([centre + (p - centre) * 0.95 for p in quad], "RS_Wall", centre - m)
    tip = NOSE_TIP + Vector((0, 0, -0.3))
    for j in range(SIDES):
        a, b = R(last, j), R(last, j + 1)
        c = Vector((0, STATIONS[last][3], a.z))
        k.poly([c + (a - c) * 0.95, c + (b - c) * 0.95, tip], "RS_Wall", c - (a + b) / 2 + Vector((0, 0, -0.5)))
    # The bulkhead behind the seat, with a hatch in it.
    hub = Vector((0, STATIONS[5][3], STATIONS[5][0] + 0.04))
    for j in range(SIDES):
        a = axis(5, R(5, j)) + (R(5, j) - axis(5, R(5, j))) * 0.93 + Vector((0, 0, 0.04))
        b = axis(5, R(5, j + 1)) + (R(5, j + 1) - axis(5, R(5, j + 1))) * 0.93 + Vector((0, 0, 0.04))
        k.poly([hub, a, b], "RS_Dark", Vector((0, 0, 1)))
    k.box((0, 3.25, 5.1), (1.0, 1.9, 0.08), "RS_Metal")
    for p, size, key in (((0, 4.25, 5.1), (1.2, 0.1, 0.1), "RS_Yellow"), ((-0.55, 3.25, 5.1), (0.1, 2.0, 0.1), "RS_Yellow"),
                         ((0.55, 3.25, 5.1), (0.1, 2.0, 0.1), "RS_Yellow"), ((0.35, 3.25, 5.16), (0.08, 0.3, 0.06), "RS_Black")):
        k.box(p, size, key)
    # The pilot's seat.
    k.box((0, 2.6, 6.2), (0.5, 0.6, 0.5), "RS_Metal")
    k.box((0, 2.98, 6.2), (0.82, 0.18, 0.78), "RS_Seat")
    back = Matrix.Rotation(math.radians(-10), 3, 'X')
    k.box((0, 3.6, 5.82), (0.82, 1.1, 0.16), "RS_Seat", back)
    k.box((0, 4.28, 5.72), (0.46, 0.3, 0.16), "RS_Stripe", back)
    for side in (-1, 1):
        k.box((0.46 * side, 3.22, 6.25), (0.1, 0.08, 0.6), "RS_Black")
    # The dash: a body under the glass, its sloped top with three screens, dials and buttons, and a glare shield.
    k.box((0, 2.8, 8.95), (2.7, 1.1, 0.95), "RS_Dark")
    k.box(DASH, (2.6, 0.1, 0.95), "RS_Black", DASH_TILT)
    for i, x in enumerate((-0.82, 0.0, 0.82)):
        k.box(on_dash(x, 0.05), (0.62, 0.03, 0.42), "RS_ScreenAmber" if i == 1 else "RS_Screen", DASH_TILT)
        k.box(on_dash(x, 0.05, 0.0), (0.7, 0.03, 0.5), "RS_Metal", DASH_TILT)
    for x in (-1.12, -0.42, 0.42, 1.12):
        k.lathe(on_dash(x, -0.33, 0.0), DASH_TILT @ Vector((0, 1, 0)), [(0.11, 0.0), (0.12, 0.02), (0.1, 0.035), (0.01, 0.04)], 10, "RS_Dial")
        k.box(on_dash(x + 0.03, -0.33, 0.045), (0.015, 0.01, 0.09), "RS_NavRed", DASH_TILT @ Matrix.Rotation(math.radians(35), 3, 'Y'))
    lamps = ("RS_NavGreen", "RS_NavGreen", "RS_Yellow", "RS_NavRed", "RS_NavGreen", "RS_Yellow")
    for i in range(12):
        k.box(on_dash(-1.1 + i * 0.2, 0.36), (0.08, 0.04, 0.06), lamps[i % len(lamps)], DASH_TILT)
    k.box((0, 3.5, 9.15), (2.2, 0.06, 0.4), "RS_Dark")  # the glare shield, where the bottles stand
    # The yoke, on its column.
    k.tube([Vector((0, 2.9, 8.45)), Vector((0, 3.12, 7.8))], [0.07, 0.06], 6, "RS_Metal")
    k.tube([Vector((-0.3, 3.38, 7.76)), Vector((-0.3, 3.14, 7.76)), Vector((0.3, 3.14, 7.76)), Vector((0.3, 3.38, 7.76))], [0.05] * 4, 6, "RS_Black")
    k.box((0, 3.14, 7.77), (0.16, 0.12, 0.08), "RS_Stripe")
    # Side consoles; the throttle quadrant on the right, a cup holder on the left.
    for side in (-1, 1):
        k.box((1.3 * side, 2.75, 7.4), (0.65, 1.0, 2.4), "RS_Dark", Matrix.Rotation(math.radians(-8 * side), 3, 'Z'))
        for i in range(4):
            k.box((1.25 * side, 3.28, 6.65 + i * 0.5), (0.12, 0.05, 0.12), lamps[(i + (2 if side > 0 else 0)) % len(lamps)])
    k.box((0.95, 3.32, 6.95), (0.3, 0.22, 0.65), "RS_Metal")
    for dx in (-0.06, 0.06):
        k.tube([Vector((0.95 + dx, 3.42, 6.9)), Vector((0.95 + dx, 3.72, 7.05))], [0.025, 0.025], 5, "RS_Black")
        k.box((0.95 + dx, 3.76, 7.07), (0.07, 0.08, 0.1), "RS_Stripe")
    k.lathe((-1.2, 3.26, 7.6), (0, 1, 0), [(0.08, 0.0), (0.1, 0.0), (0.1, 0.1), (0.085, 0.1)], 8, "RS_Metal")
    # The overhead panel behind the glass, with switches.
    k.box((0, 4.88, 5.35), (1.3, 0.12, 0.55), "RS_Black")
    for i in range(6):
        k.box((-0.5 + i * 0.2, 4.8, 5.4), (0.05, 0.08, 0.05), lamps[(i + 1) % len(lamps)])
    # The dashcam on the dash's left corner, looking back at the seat, its record light on.
    # Stuck up on the canopy's middle arc, like a dashcam on a windscreen.
    cam = Vector((-0.55, 4.1, 8.1))
    k.box(cam, (0.18, 0.12, 0.14), "RS_Black")
    k.lathe(cam + Vector((0, 0, -0.07)), (0, 0, -1), [(0.045, 0.0), (0.05, 0.04), (0.035, 0.05)], 8, "RS_Metal")
    k.box(cam + Vector((0.06, 0.05, -0.075)), (0.025, 0.025, 0.01), "RS_NavRed")
    k.box(cam + Vector((0, 0.14, 0.03)), (0.04, 0.2, 0.04), "RS_Metal")
    SOCKETS["Dashcam"] = cam + Vector((0, 0, -0.12))
    SOCKETS["Pilot Eye"] = EYE


def canopy_glass(k):
    for s in (5, 6):
        for j in range(1, 5):
            a, b, c, d = R(s, j), R(s, j + 1), R(s + 1, j + 1), R(s + 1, j)
            m = (a + b + c + d) / 4
            out = m - Vector((0, (STATIONS[s][3] + STATIONS[s + 1][3]) / 2, m.z))
            k.poly([a, b, c, d], "RS_Glass", out)
            inset = [p - out.normalized() * 0.02 for p in (a, b, c, d)]
            k.poly(inset, "RS_Glass", -out)


# ---------------------------------------------------------------- the clutter

def bottle(k, at, axis_dir, key, size=1.0, label=True):
    prof = [(0.002, 0.0), (0.075, 0.0), (0.08, 0.02), (0.08, 0.2), (0.06, 0.25), (0.026, 0.3), (0.026, 0.38), (0.031, 0.39), (0.002, 0.392)]
    k.lathe(at, axis_dir, [(r * size, h * size) for r, h in prof], 8, key)
    if label:
        k.lathe(Vector(at) + Vector(axis_dir).normalized() * 0.07 * size, axis_dir, [(0.083 * size, 0.0), (0.083 * size, 0.09 * size)], 8, "RS_Label")


def scotch(k, at, turn=0.0):
    rot = Matrix.Rotation(math.radians(turn), 3, 'Y')
    at = Vector(at)
    k.box(at + Vector((0, 0.15, 0)), (0.17, 0.3, 0.11), "RS_Scotch", rot)
    k.box(at + Vector((0, 0.14, 0)) + rot @ Vector((0, 0, -0.057)), (0.13, 0.12, 0.01), "RS_Label", rot)
    k.lathe(at + Vector((0, 0.3, 0)), (0, 1, 0), [(0.06, 0.0), (0.03, 0.04), (0.03, 0.1), (0.036, 0.1), (0.036, 0.14), (0.002, 0.14)], 8,
            lambda i, j: "RS_Black" if i >= 3 else "RS_Scotch")


def burger(k, at, bitten=False):
    at = Vector(at)
    k.lathe(at, (0, 1, 0), [(0.002, 0.0), (0.11, 0.0), (0.12, 0.025), (0.11, 0.045), (0.002, 0.045)], 10, "RS_Bun")
    k.lathe(at + Vector((0, 0.045, 0)), (0, 1, 0), [(0.13, 0.0), (0.13, 0.012), (0.002, 0.012)], 10, "RS_Lettuce")
    k.lathe(at + Vector((0, 0.057, 0)), (0, 1, 0), [(0.125, 0.0), (0.125, 0.03), (0.002, 0.03)], 10, "RS_Patty")
    k.box(at + Vector((0, 0.09, 0)), (0.2, 0.01, 0.2), "RS_Cheese", Matrix.Rotation(math.radians(45), 3, 'Y'))
    if not bitten:
        k.lathe(at + Vector((0, 0.095, 0)), (0, 1, 0), [(0.115, 0.0), (0.12, 0.03), (0.1, 0.065), (0.05, 0.085), (0.002, 0.09)], 10, "RS_Bun")
    else:
        # A bite out of the front: the top bun is a half dome.
        k.lathe(at + Vector((-0.03, 0.095, -0.02)), (0, 1, 0), [(0.09, 0.0), (0.095, 0.025), (0.07, 0.055), (0.002, 0.07)], 7, "RS_Bun")


def burger_box(k, at, turn):
    rot = Matrix.Rotation(math.radians(turn), 3, 'Y')
    at = Vector(at)
    k.box(at + Vector((0, 0.03, 0)), (0.26, 0.06, 0.26), "RS_FastRed", rot)
    # The lid flung open behind.
    hinge = at + rot @ Vector((0, 0.06, -0.13))
    lid = rot @ Matrix.Rotation(math.radians(-165), 3, 'X')
    k.box(hinge + lid @ Vector((0, 0.03, 0.13)), (0.26, 0.06, 0.26), "RS_FastRed", lid)


def wrapper(k, at, rnd, size=0.09):
    at = Vector(at)
    pts = []
    for i in range(6):
        a = i / 6 * math.pi * 2
        r = size * rnd.uniform(0.6, 1.0)
        pts.append(at + Vector((math.cos(a) * r, rnd.uniform(0.0, size * 0.6), math.sin(a) * r)))
    top = at + Vector((0, size * 0.9, 0))
    for i in range(6):
        k.poly([pts[i], pts[(i + 1) % 6], top], "RS_Paper", (pts[i] + pts[(i + 1) % 6]) / 2 - at + Vector((0, 0.3, 0)))


def fries(k, at, rnd, tipped=False):
    at = Vector(at)
    if not tipped:
        k.lathe(at, (0, 1, 0), [(0.05, 0.0), (0.07, 0.15), (0.002, 0.15)], 4, "RS_FastRed")
        for _ in range(7):
            p = at + Vector((rnd.uniform(-0.04, 0.04), 0.17, rnd.uniform(-0.03, 0.03)))
            k.box(p, (0.015, rnd.uniform(0.08, 0.13), 0.015), "RS_Fry", Matrix.Rotation(rnd.uniform(-0.3, 0.3), 3, 'Z'))
    else:
        k.lathe(at + Vector((0, 0.05, 0)), (1, 0, 0.3), [(0.05, 0.0), (0.07, 0.15), (0.002, 0.15)], 4, "RS_FastRed")
        for _ in range(9):
            p = at + Vector((rnd.uniform(0.12, 0.35), 0.01, rnd.uniform(-0.12, 0.15)))
            k.box(p, (0.1, 0.015, 0.015), "RS_Fry", Matrix.Rotation(rnd.uniform(0, 3), 3, 'Y'))


def soda(k, at):
    at = Vector(at)
    k.lathe(at, (0, 1, 0), [(0.002, 0.0), (0.045, 0.0), (0.06, 0.18), (0.002, 0.18)], 8, lambda i, j: "RS_FastRed")
    k.lathe(at + Vector((0, 0.18, 0)), (0, 1, 0), [(0.064, 0.0), (0.06, 0.02), (0.002, 0.02)], 8, "RS_Paper")
    k.tube([at + Vector((0.01, 0.19, 0)), at + Vector((0.03, 0.3, 0.01))], [0.008, 0.008], 4, "RS_Stripe")


def can(k, at, rnd, crushed=False):
    at = Vector(at)
    if crushed:
        k.box(at + Vector((0, 0.03, 0)), (0.07, 0.06, 0.08), "RS_Can", Matrix.Rotation(rnd.uniform(0, 3), 3, 'Y') @ Matrix.Rotation(0.4, 3, 'X'))
    else:
        k.lathe(at, (0, 1, 0) if rnd.random() < 0.5 else (1, 0, rnd.uniform(-0.5, 0.5)), [(0.002, 0.0), (0.033, 0.0), (0.033, 0.12), (0.002, 0.12)], 8, "RS_Can")


def clutter(k):
    rnd = random.Random(99)
    # On the glare shield, against the glass: the empties lined up like trophies.
    for i, (x, key) in enumerate(((-0.7, "RS_BottleGreen"), (-0.5, "RS_BottleBrown"), (-0.3, "RS_BottleGreen"), (0.55, "RS_BottleBrown"), (0.78, "RS_BottleGreen"))):
        bottle(k, (x, 3.53, 9.2), (0, 1, 0), key, 0.85)
    can(k, (0.25, 3.53, 9.22), rnd)
    # On the dash: a half-eaten burger in its box, a wrapper.
    burger_box(k, on_dash(0.95, -0.2, 0.03), 15)
    burger(k, on_dash(0.95, -0.2, 0.08), bitten=True)
    wrapper(k, on_dash(-0.4, 0.12, 0.0), rnd)
    # Left console: the big scotch (the night's main event), another burger, the cup holder's soda.
    scotch(k, (-1.28, 3.27, 6.75), 20)
    burger(k, (-1.3, 3.27, 8.2))
    soda(k, (-1.2, 3.28, 7.6))
    # Right console: fries, a wrapper, a can.
    fries(k, (1.3, 3.27, 8.05), rnd)
    wrapper(k, (1.28, 3.27, 7.55), rnd, 0.08)
    can(k, (1.22, 3.27, 6.4), rnd, crushed=True)
    # The floor: bottles rolling about, cans, wrappers, tipped fries and a pizza box.
    for at, ax, key in (((-0.75, 2.39, 6.9), (1, 0, 0.6), "RS_BottleGreen"), ((0.55, 2.39, 7.4), (-0.4, 0, 1), "RS_BottleBrown"),
                        ((-0.2, 2.39, 7.9), (1, 0, -0.2), "RS_BottleGreen"), ((0.95, 2.39, 6.0), (0.3, 0, 1), "RS_BottleBrown")):
        bottle(k, Vector(at), ax, key, 1.0, label=False)
    bottle(k, Vector((-1.0, 2.31, 6.0)), (0, 1, 0), "RS_BottleBrown", 1.0)
    for at in ((0.25, 2.31, 6.75), (-0.5, 2.31, 7.5), (0.7, 2.31, 8.3)):
        can(k, Vector(at), rnd, crushed=rnd.random() < 0.6)
    for at in ((-0.35, 2.31, 6.55), (0.45, 2.31, 7.95), (-0.85, 2.31, 8.2)):
        wrapper(k, Vector(at), rnd, 0.1)
    fries(k, Vector((0.1, 2.31, 8.4)), rnd, tipped=True)
    k.box((-0.65, 2.34, 8.55), (0.48, 0.05, 0.48), "RS_Cardboard", Matrix.Rotation(math.radians(12), 3, 'Y'))
    k.box((-0.65, 2.37, 8.55), (0.2, 0.012, 0.12), "RS_FastRed", Matrix.Rotation(math.radians(12), 3, 'Y'))
    soda(k, Vector((0.75, 2.31, 5.6)))


# ---------------------------------------------------------------- the thruster plume

def thruster(mats, col):
    """Five meshes along +Z in Unity (out of the nozzle), 1 m across at the nozzle, 4 m long."""
    objs = []

    def part(name, fn):
        k = cs.Kit(mats)
        fn(k)
        ob = k.finish(name, col)
        objs.append(ob)
        return ob

    O = Vector((0, 0, 0))
    part("Plume Outer", lambda k: k.lathe(O, (0, 0, 1), [(0.5, 0.0), (0.62, 0.5), (0.5, 1.6), (0.3, 3.0), (0.02, 4.2)], 12, "TH_Outer"))
    part("Plume Core", lambda k: k.lathe(O, (0, 0, 1), [(0.3, 0.0), (0.34, 0.3), (0.22, 1.4), (0.08, 2.6), (0.01, 3.2)], 10, "TH_Core"))

    def diamonds(k):
        for i, z in enumerate((0.7, 1.55, 2.3)):
            r = 0.3 - i * 0.06
            k.lathe((0, 0, z - 0.3), (0, 0, 1), [(0.01, 0.0), (r, 0.3), (0.01, 0.6)], 8, "TH_Diamond")
    part("Plume Diamonds", diamonds)
    part("Plume Flare", lambda k: k.lathe((0, 0, 0.02), (0, 0, 1), [(0.75, 0.0), (0.02, 0.06)], 16, "TH_Flare"))

    def arcs(k):
        rnd = random.Random(7)
        for a in range(3):
            pts = []
            for i in range(9):
                t = i / 8
                ang = a * 2.1 + t * 2.4 + rnd.uniform(-0.35, 0.35)
                r = 0.45 * (1 - t * 0.7) + rnd.uniform(-0.08, 0.08)
                pts.append(Vector((math.cos(ang) * r, math.sin(ang) * r, t * 2.6)))
            k.tube(pts, [0.03 * (1 - i / 12) for i in range(len(pts))], 4, "TH_Arc")
    part("Plume Arcs", arcs)
    return objs


# ---------------------------------------------------------------- build, export, previews

def build_ship(mats):
    col = cs.collection("RepairedShip")
    root = bpy.data.objects.new("RepairedShip", None)
    col.objects.link(root)
    SOCKETS.clear()
    parts = {}
    for name, fn in (("Hull Shell", hull_shell), ("Wings And Fin", wings_and_fin), ("Dressing", dressing),
                     ("Cockpit", cockpit), ("Canopy Glass", canopy_glass), ("Clutter", clutter)):
        k = cs.Kit(mats)
        fn(k)
        ob = k.finish("RepairedShip " + name, col)
        ob.parent = root
        parts[name] = ob
    for name, at in SOCKETS.items():
        e = bpy.data.objects.new(name, None)
        e.empty_display_size = 0.3
        e.location = U(at)
        col.objects.link(e)
        e.parent = root
    return root, col, parts


def previews(root_col, size=(1200, 800)):
    shots = [
        ("preview_starboard", U(17, 8, 9), U(0, 2.5, -1)),
        ("preview_port_rear", U(-15, 7, -18), U(0, 2.5, -2)),
        ("preview_cockpit", U(0.0, 3.85, 6.1), U(0.0, 3.55, 9.2)),
        ("preview_dashcam", U(-0.55, 4.1, 7.95), U(0.0, 3.3, 6.2)),
        ("preview_thruster", Vector((7, -4, 3)), Vector((0, 0, 1.8))),
    ]
    scene = bpy.context.scene
    try:
        scene.render.engine = 'BLENDER_EEVEE_NEXT'
    except TypeError:
        try:
            scene.render.engine = 'BLENDER_EEVEE'
        except TypeError:
            pass
    scene.render.resolution_x, scene.render.resolution_y = size
    if scene.world is None:
        scene.world = bpy.data.worlds.new("World")
    scene.world.use_nodes = True
    bg = next(n for n in scene.world.node_tree.nodes if n.type == "BACKGROUND")
    bg.inputs[0].default_value = (0.55, 0.6, 0.68, 1)
    bg.inputs[1].default_value = 0.9
    sun = bpy.data.objects.get("ShipPreviewSun")
    if sun is None:
        sun = bpy.data.objects.new("ShipPreviewSun", bpy.data.lights.new("ShipPreviewSun", 'SUN'))
        scene.collection.objects.link(sun)
    sun.data.energy = 3.5
    sun.rotation_euler = (math.radians(50), 0, math.radians(35))
    cam_data = bpy.data.cameras.get("ShipPreviewCam") or bpy.data.cameras.new("ShipPreviewCam")
    cam = bpy.data.objects.get("ShipPreviewCam") or bpy.data.objects.new("ShipPreviewCam", cam_data)
    if cam.name not in scene.collection.objects:
        scene.collection.objects.link(cam)
    scene.camera = cam
    files = []
    show = {"RepairedShip": True, "ShipThruster": False}
    for label, eye, look in shots:
        thr = label == "preview_thruster"
        for c in bpy.data.collections:
            c.hide_render = c.name not in (("ShipThruster",) if thr else ("RepairedShip",))
        cam_data.lens = 18 if label in ("preview_cockpit", "preview_dashcam") else 35
        cam.location = eye
        cam.rotation_euler = (Vector(look) - Vector(eye)).to_track_quat('-Z', 'Y').to_euler()
        path = os.path.join(ART, label + ".png")
        scene.render.filepath = path
        bpy.ops.render.render(write_still=True)
        files.append(path)
    for c in bpy.data.collections:
        c.hide_render = False
    return files


def run(render=True):
    os.makedirs(ART, exist_ok=True)
    mats = materials()
    root, col, parts = build_ship(mats)
    tcol = cs.collection("ShipThruster")
    plume = thruster(mats, tcol)
    plume_root_offset = Vector((0, 12, 0))  # beside the ship in the .blend (exports at its own origin)
    cs.export([root], os.path.join(OUT, "RepairedShip.fbx"))
    cs.export(plume, os.path.join(OUT, "ShipThruster.fbx"))
    stats = {o.name: len(o.data.polygons) for o in parts.values()}
    stats.update({o.name: len(o.data.polygons) for o in plume})
    stats["sockets"] = sorted(SOCKETS)
    bpy.ops.wm.save_as_mainfile(filepath=BLEND, copy=True)
    if render:
        stats["previews"] = previews(col)
    return stats


if __name__ == "__main__":
    print(run(render="--no-render" not in sys.argv))
