# Granny Drowse, the Sloth Witch (SlothWitch.cs) in Blender, for mudlands_characters.py (12-05 batch 3, the Mudlands
# look rules from Silt). Made a creature (Christian, batch 3: "too cartoonish, too much clothing: primal, less human"):
# a hunched old swamp sloth under long shaggy fur gone green with moss, a mossy mantle over her shoulders, long shaggy
# fur hanging down her back where the cape was, the pale sloth mask and dark eye stripes, small dark bead eyes under
# heavy lids, long furry arms with a shaggy fringe at the elbows and long hooked claws, furry legs. Her one piece of
# clothing is the crooked hat (only the real witch wears it in the clone beam). Her one glowing feature is the lucky
# star on her hat tip (glow 1.2). The robe, belt, buckle, brooch, bell sleeves, stockings, bun and spectacles are gone;
# the spore pouch is a hide bag tied in her fur.
# Pivots and keys are SlothWitch.BuildModel's (no pivot moved). Face parts are Blender meshes now too: witch3_eye (a
# dark bead), witch2_lids, witch2_brow, witch2_mouth (a dark slot). Still code meshes: the snaggle tooth, the wand, the
# antigrav coil, the lantern, the stars. The open cloth (cape fur, hat brim) is built as thin closed slabs so it can be
# checked.
import math
from mudkit import Rig, V, euler, look_rot, bone, biped, on_plane

PALETTE = {  # sRGB, as in the C#: (colour, glow); 12-05 b3: the moss and hide colours are new
    "Fur": ((0.5, 0.44, 0.36), 0), "FurDark": ((0.36, 0.3, 0.24), 0), "Mask": ((0.88, 0.82, 0.68), 0),
    "Patch": ((0.25, 0.2, 0.16), 0), "Hair": ((0.72, 0.71, 0.69), 0), "Robe": ((0.27, 0.15, 0.35), 0),
    "RobeDark": ((0.18, 0.1, 0.24), 0), "Lining": ((0.45, 0.18, 0.3), 0), "Shawl": ((0.38, 0.47, 0.3), 0),
    "ShawlDark": ((0.27, 0.34, 0.21), 0), "HatColor": ((0.16, 0.1, 0.2), 0), "HatUnder": ((0.24, 0.15, 0.29), 0),
    "Band": ((0.38, 0.56, 0.32), 0), "Gold": ((0.86, 0.72, 0.32), 0), "Leather": ((0.38, 0.25, 0.15), 0),
    "StripeA": ((0.33, 0.18, 0.42), 0), "StripeB": ((0.1, 0.08, 0.11), 0), "Claw": ((0.84, 0.78, 0.62), 0),
    "Straw": ((0.8, 0.68, 0.38), 0), "StrawDark": ((0.62, 0.5, 0.26), 0), "Twine": ((0.55, 0.16, 0.13), 0),
    "Handle": ((0.4, 0.29, 0.19), 0), "Wart": ((0.56, 0.52, 0.36), 0), "PatchCloth": ((0.42, 0.3, 0.2), 0),
    "Black": ((0.06, 0.06, 0.07), 0), "Hex": ((0.45, 1.0, 0.35), 0), "StarGlow": ((0.45, 1.0, 0.35), 1.2),
    "FurMoss": ((0.4, 0.42, 0.3), 0), "Moss": ((0.36, 0.46, 0.27), 0), "MossDark": ((0.24, 0.32, 0.19), 0),
    "Hide": ((0.42, 0.31, 0.22), 0), "Eye": ((0.06, 0.05, 0.07), 0), "MouthDark": ((0.2, 0.08, 0.1), 0),
}

# 12-06 sloth pass: very long arms (0.5 + 0.52, were 0.38 + 0.38), stubby legs (0.18 + 0.18, were 0.26 + 0.26), so she
# stands 14 cm lower (hip 0.46, was 0.6)
UPPER, FORE, THIGH, SHIN, ANKLE, STAND_HIP = 0.5, 0.52, 0.18, 0.18, 0.085, 0.46
SPINE_AT, NECK, SHOULDER, HIP = (0, 0.04, 0), (0, 0.78, 0.06), (0.31, 0.58, -0.02), (0.15, -0.03, 0)
C = V(0, 0.2, 0.02)            # HeadCentre
HEM_R = 0.44                   # the fur bell's radius at its hem
BROOM_REST = V(0, 0.6, 0)
WAND_LOCAL = V(0, -0.35, 1).normalized()
WAND_FIX = look_rot(WAND_LOCAL, (0, 1, 0)).inverted()


def loft(p, centres, sizes, up, n, key, power=2.4, label="loft"):
    return p.path(centres, [(w / 2, h / 2) for w, h in sizes], n, key, power=power, up=up, label=label)


def build():
    r = Rig("Witch", PALETTE)
    r.pivot("Visual", "Root", (0, 0, 0))
    r.pivot("Broom", "Visual", BROOM_REST)
    r.pivot("Body", "Visual", (0, STAND_HIP, 0))
    r.pivot("Spine", "Body", SPINE_AT, joint=(0.36, (0, 0.05, 0)))
    r.pivot("Cape 1", "Spine", (0, 0.62, -0.26), rot=(28, 0, 0), joint=0.12)
    r.pivot("Cape 2", "Cape 1", (0, -0.3, 0), rot=(6, 0, 0), joint=0.12)
    r.pivot("Cape 3", "Cape 2", (0, -0.3, 0), rot=(6, 0, 0), joint=0.12)
    r.pivot("Head", "Spine", NECK, joint=(0.24, (0, 0.04, 0)))
    r.pivot("Hat", "Head", C + V(0, 0.2, -0.02), rot=(-10, 0, 8))
    r.pivot("Hat Mid", "Hat", (0, 0.3, 0), rot=(-14, 0, 0), joint=0.27)  # the bends overlap on purpose (no gap)
    r.pivot("Hat Tip", "Hat Mid", (0, 0.3, 0), rot=(-30, 0, 0), joint=0.2)
    for s, side in ((-1, "L"), (1, "R")):
        r.pivot("Arm " + side, "Spine", (SHOULDER[0] * s, SHOULDER[1], SHOULDER[2]), joint=0.17)
        r.pivot("Elbow " + side, "Arm " + side, (0, -UPPER, 0), joint=0.15)
        r.pivot("Hand " + side, "Elbow " + side, (0, -FORE, 0), joint=0.1)
        r.pivot("Leg " + side, "Body", (HIP[0] * s, HIP[1], HIP[2]), joint=0.12)
        r.pivot("Knee " + side, "Leg " + side, (0, -THIGH, 0), joint=0.09)
        r.pivot("Foot " + side, "Knee " + side, (0, -SHIN, 0), joint=0.1)  # 12-06: 0.1 (was 0.08): the thicker shin
        r.pivot("Eye " + side, "Head", C + V(0.09 * s, 0.03, 0.255))
        r.pivot("Brow " + side, "Head", C + V(0.1 * s, 0.115, 0.232), rot=(0, 0, -6 * s))  # 12-05 b3: z was 0.24
    r.pivot("Lids", "Head", C + V(0, 0.05, 0.262))
    r.pivot("Mouth", "Head", C + V(0, -0.13, 0.265), rot=(-20, 0, 0), scale=(1, 0.6, 1))

    hips(r.part("witch2_hips"))
    torso(r.part("witch2_torso"))
    for i, (top, bottom) in enumerate(((0.62, 0.56), (0.56, 0.5), (0.5, 0.44))):
        cape(r.part("witch2_cape%d" % i), top, bottom, 0.3, i == 2)
    head(r.part("witch2_head"))
    hat(r.part("witch2_hat"))
    r.part("witch2_hat_mid").prism((0, -0.07, 0), (0, 0, 0), 0.198, 0.122, 0.38, 7, "HatColor", label="crown")
    hat_tip(r.part("witch2_hat_tip"))
    upper(r.part("witch2_upper"))
    fore(r.part("witch2_fore"))
    hand(r.part("witch2_hand"))
    leg(r.part("witch2_thigh"), THIGH, 0.1, 0.085)   # 12-06: stubby and thick
    leg(r.part("witch2_shin"), SHIN, 0.085, 0.07)
    eye(r.part("witch3_eye"))
    lids(r.part("witch2_lids"))
    brow(r.part("witch2_brow"))
    mouth(r.part("witch2_mouth"))
    foot(r.part("witch2_foot"))
    broom(r.part("witch2_broom"))

    r.show("witch2_hips", "Body", name="Hips")
    r.show("witch2_torso", "Spine", name="Torso")
    for i in range(3):
        r.show("witch2_cape%d" % i, "Cape %d" % (i + 1), name="Cape %d" % (i + 1))
    r.show("witch2_head", "Head", name="Face")
    r.show("witch2_hat", "Head", C + V(0, 0.2, -0.02), (-10, 0, 8), name="Witch Hat")  # a Part on the head: rigid with it
    r.show("witch2_hat_mid", "Hat Mid", name="Crown")
    r.show("witch2_hat_tip", "Hat Tip", name="Tip")
    for side in ("L", "R"):
        r.show("witch2_upper", "Arm " + side, name="Sleeve " + side)
        r.show("witch2_fore", "Elbow " + side, name="Forearm " + side)
        r.show("witch2_hand", "Hand " + side, name="Paw " + side)
        r.show("witch2_thigh", "Leg " + side, name="Thigh " + side)
        r.show("witch2_shin", "Knee " + side, name="Shin " + side)
        r.show("witch2_foot", "Foot " + side, name="Foot " + side)
    r.show("witch2_broom", "Broom", name="Broom Model", prop=True)
    r.show("witch2_lids", "Lids", name="Lids")
    r.show("witch2_mouth", "Mouth", name="Mouth")
    for side in ("L", "R"):
        r.show("witch3_eye", "Eye " + side, name="Eye " + side)
        r.show("witch2_brow", "Brow " + side, name="Brow " + side)
    return r


# ---------------------------------------------------------------------------------------------------- body
def hips(p):
    # Below the waist: long shaggy fur gone green with moss, hanging in a solid bell to a ragged fringe of faceted fur
    # shards, and the hide bag of spores tied in her fur on her left hip (she digs in it). (12-05 b3: no robe, belt or
    # buckle.)
    p.ball((0, 0.04, -0.02), (0.36, 0.24, 0.34), "FurMoss", label="middle")
    # (shorter than the robe was, -0.24 not -0.36, so her short furry legs show below it and it stays off the ground
    # when she sits)
    p.vloft([(-0.24, HEM_R, HEM_R), (-0.1, 0.41, 0.41), (0.02, 0.365, 0.365), (0.1, 0.35, 0.35)], 8, "FurMoss",
            centre=(0, 0, -0.01), power=2.0, phase=0.5, label="fur")
    for i in range(12):  # the ragged fringe: shards of fur round the hem (12-06: shaggier, 12 longer shards, were 8)
        a = (i + 0.5) / 12 * math.pi * 2
        drop = 0.07 + 0.05 * ((i * 7) % 3) / 2
        p.prism((math.cos(a) * (HEM_R - 0.05), -0.21, math.sin(a) * (HEM_R - 0.05) - 0.01), (180, 0, 0), 0.08, 0.0,
                drop + 0.04, 3, "FurDark" if i % 2 else "FurMoss", twist=-a, label="fringe")
    for i in range(10):  # shaggy shards hanging off the bell's sides
        a = (i + 0.25) / 10 * math.pi * 2
        p.prism((math.cos(a) * 0.38, -0.02, math.sin(a) * 0.38 - 0.01), V(math.cos(a) * 0.35, -1, math.sin(a) * 0.35).normalized().to_track_quat('Y', 'Z').to_matrix(),
                0.07, 0.0, 0.14, 3, "FurDark" if i % 3 == 0 else "FurMoss", twist=-a, label="shag")
    for a, y in ((0.6, 0.0), (2.4, -0.1), (4.0, -0.04)):  # moss clumps in the fur
        p.ball((math.cos(a) * 0.4, y, math.sin(a) * 0.4 - 0.01), (0.1, 0.07, 0.1), "Moss", rot=(0, -math.degrees(a), 0),
               subdiv=0, label="moss")
    p.ball((-0.375, -0.06, 0.13), (0.085, 0.11, 0.07), "Hide", rot=(0, -32, 0), subdiv=0, label="pouch")
    p.prism((-0.375, 0.035, 0.13), (0, -32, 0), 0.05, 0.035, 0.05, 5, "Twine", label="tie")


def torso(p):
    # One lofted hunched body of shaggy fur, round shoulders the arms grow out of, and the mossy mantle over her
    # shoulders with a ragged edge of moss shards and a long drape down her back. (12-05 b3: no shawl or brooch.)
    # (12-05 b3: slimmer at the chest, 0.56 wide at the shoulders' height (was 0.72), so her arms come forward clear of it)
    # 12-06 sloth pass: rounder (a deeper, rounder belly; the back where it was, under the long fur on the cape
    # pivots), the width at the arms unchanged; hunched by the poses
    loft(p, [(0, -0.08, -0.01), (0, 0.18, 0.0), (0, 0.42, -0.03), (0, 0.62, -0.06), (0, 0.74, -0.03)],
         [(0.62, 0.6), (0.68, 0.68), (0.58, 0.62), (0.46, 0.5), (0.3, 0.3)], (0, 0, 1), 10, "FurMoss", power=2.1,
         label="body")
    for s in (-1, 1):  # shaggy shards down her flanks
        for y, z, l in ((0.3, -0.06, 0.15), (0.12, 0.02, 0.14)):
            p.prism((0.3 * s, y, z), (s * 0.6, -1, -0.2), 0.07, 0.0, l, 3, "FurDark", twist=0.5, label="flank shag")
    for x in (-0.3, 0.3):
        p.ball((x, 0.56, -0.02), (0.14, 0.13, 0.14), "Fur", label="shoulder")
    p.vloft([(0.07, 0.36, 0.36), (0.17, 0.3, 0.3), (0.29, 0.17, 0.17)], 8, "Moss", centre=(0, 0.46, -0.03), power=2.0,
            phase=0.5, label="mantle")
    for i in (1, 2, 5, 6):  # front and back only, clear of the arms
        a = (i + 0.5) / 8 * math.pi * 2
        p.prism((math.cos(a) * 0.335, 0.53, math.sin(a) * 0.335 - 0.03), (180, 0, 0), 0.085, 0.0, 0.1, 3, "MossDark",
                twist=-a, label="moss shard")
    p.blade([(0, 0.54, -0.335), (0, 0.4, -0.355), (0, 0.24, -0.345)], [0.24, 0.12, 0.005], 0.008, "Moss",
            normal=(0, 0, 1), label="drape")


def cape(p, top, bottom, length, ragged):
    # Long shaggy fur hanging down her back where the cape was (on the code's cape pivots, so it still swings): a
    # thick slab of dark fur, the last one ending in three ragged locks.
    end = 0.7 if ragged else 1.0
    p.blade([(0, 0, -0.03), (0, -length * end, -0.03)], [top / 2, (top + (bottom - top) * end) / 2], 0.014, "FurDark",
            normal=(0, 0, 1), label="fur")
    if ragged:
        w = top + (bottom - top) * end
        for c in range(3):
            x = (c - 1) * w / 3
            p.blade([(x, -length * end + 0.01, -0.03), (x, -length * (1.15 if c % 2 == 0 else 0.95), -0.03)],
                    [w / 6, 0.004], 0.014, "FurMoss" if c == 1 else "FurDark", normal=(0, 0, 1), label="lock")


def head(p):
    # The 11-19 lofted head: round at the back, a broad flat face with the pale sloth mask, dark stripes back from her
    # eyes, a pale muzzle under the button nose; grey shaggy fur poking out under the hat, the wart. (12-05 b3: no bun.)
    def mask(band, i, rp):
        x, y = rp
        return "Mask" if band == 5 or (band == 4 and y < 0.6) or (band == 3 and y < 0.2 and abs(x) < 0.8) else "Fur"
    c = C
    loft(p, [c + V(0, 0.02, -0.27), c + V(0, 0.02, -0.16), c + V(0, 0.01, 0.02), c + V(0, 0, 0.15), c + V(0, -0.01, 0.215),
             c + V(0, -0.01, 0.25)], [(0.3, 0.3), (0.52, 0.5), (0.6, 0.54), (0.54, 0.42), (0.44, 0.26), (0.28, 0.16)],
         (0, 1, 0), 8, mask, label="cranium")
    for s in (-1, 1):
        loft(p, [c + V(0.127 * s, 0.028, 0.261), c + V(0.172 * s, 0.02, 0.245), c + V(0.25 * s, 0.005, 0.175),
                 c + V(0.278 * s, -0.005, 0.09)], [(0.03, 0.06), (0.03, 0.07), (0.03, 0.055), (0.02, 0.03)], (0, 1, 0), 5,
             "Patch", power=2.0, label="eye stripe")
    loft(p, [c + V(0, -0.09, 0.14), c + V(0, -0.105, 0.22), c + V(0, -0.115, 0.26)], [(0.26, 0.16), (0.22, 0.13), (0.13, 0.08)],
         (0, 1, 0), 8, "Mask", power=2.2, label="muzzle")
    p.ball(c + V(0, -0.05, 0.3), (0.06, 0.045, 0.04), "Black", subdiv=0, label="nose")
    # 12-06 sloth pass: no grey hair or wart: a sloth's shaggy ruff of fur shards framing the mask, round the sides
    # and back of her head under the hat
    for i in range(7):
        a = math.radians(140 + (400 - 140) * i / 6)
        d = V(math.cos(a), 0, math.sin(a))
        to = (d * 0.9 + V(0, -0.7, 0)).normalized()
        p.rod(c + d * 0.25 + V(0, 0.02, 0), c + d * 0.25 + V(0, 0.02, 0) + to * 0.16, 0.06, 4, "FurDark" if i % 2 else "Fur",
              r_end=0.0, label="ruff")
    p.ball(c + V(0, 0.02, -0.27), (0.12, 0.09, 0.07), "Fur", subdiv=0, label="nape fur")


def hat(p):
    # The crooked hat: a wavy drooping brim (a thin closed ring), the crown, the moss band, a buckle and a patch.
    n = 12
    verts, faces = [], []
    for i in range(n):
        a = i * 2 * math.pi / n
        r = 0.53 + 0.035 * math.sin(5 * a) + 0.015 * math.sin(3 * a + 1)
        front = max(0.0, math.sin(a))
        y = -0.085 * front * front + 0.025 * math.sin(4 * a + 0.5) - 0.01
        verts += [(math.cos(a) * 0.2, 0.012, math.sin(a) * 0.2), (math.cos(a) * r, y + 0.006, math.sin(a) * r),
                  (math.cos(a) * r, y - 0.006, math.sin(a) * r), (math.cos(a) * 0.2, -0.002, math.sin(a) * 0.2)]
    keys = []
    for i in range(n):
        j = (i + 1) % n
        for k, key in ((0, "HatColor"), (1, "HatColor"), (2, "HatUnder"), (3, "HatUnder")):
            k2 = (k + 1) % 4
            faces.append((4 * i + k, 4 * i + k2, 4 * j + k2, 4 * j + k))
            keys.append(key)
    p.add(verts, faces, keys, label="brim")
    p.prism((0, 0, 0), (0, 0, 0), 0.25, 0.185, 0.31, 7, "HatColor", label="crown")
    p.prism((0, 0.015, 0), (0, 0, 0), 0.258, 0.242, 0.08, 7, "Band", label="band")
    p.box((0, 0.055, 0.254), (0.11, 0.095, 0.025), "Gold", rot=(-4, 0, 0), label="buckle")
    out = V(-0.94, 0, 0.34).normalized()
    p.box(V(0, 0.19, 0) + out * 0.22, (0.11, 0.1, 0.016), "PatchCloth", rot=look_rot(out) @ euler((-12, 0, 8)), label="patch")


def hat_tip(p):
    # The floppy tip, a gold thread, and her lucky star: the one thing on her that glows.
    p.prism((0, -0.06, 0), (0, 0, 0), 0.134, 0.014, 0.43, 6, "HatColor", label="tip")
    p.rod((0, 0.36, 0), (0, 0.29, 0.05), 0.005, 3, "Gold", label="thread")
    star = []
    for i in range(10):
        a = math.pi / 2 + i * math.pi / 5
        rr = 0.05 if i % 2 == 0 else 0.0225
        star.append((math.cos(a) * rr, 0.25 + math.sin(a) * rr, 0.06))
    verts = star + [(0, 0.25, 0.078), (0, 0.25, 0.042)]
    faces = [(i, (i + 1) % 10, 10) for i in range(10)] + [((i + 1) % 10, i, 11) for i in range(10)]
    p.add(verts, faces, "StarGlow", label="star")


def upper(p):
    # A long furry upper arm (12-05 b3: no sleeve).
    loft(p, [(0, 0.08, 0), (0, -0.02, 0), (0, -0.25, 0), (0, -UPPER - 0.02, 0)],
         [(0.14, 0.14), (0.17, 0.17), (0.15, 0.15), (0.13, 0.13)], (0, 0, 1), 8, "Fur", power=2.2, label="arm")
    for y, a in ((-0.2, 200), (-0.34, 160)):  # shaggy shards hanging off the back of the arm (12-06)
        t = math.radians(a)
        p.prism((math.sin(t) * 0.06, y, math.cos(t) * 0.06), (math.sin(t) * 0.4, -1, math.cos(t)), 0.05, 0.0, 0.12, 3,
                "FurDark", twist=0.5, label="arm shag")


def fore(p):
    # The long furry forearm, with a shaggy fringe of fur shards hanging off the elbow (12-05 b3: was the bell sleeve).
    p.rod((0, 0.05, 0), (0, -FORE + 0.03, 0), 0.068, 6, "Fur", r_end=0.054, label="forearm")
    for i in range(5):
        a = (i + 0.5) / 5 * math.pi * 2
        d = V(math.cos(a), 0, math.sin(a))
        p.rod(d * 0.05 + V(0, 0.02, 0), d * 0.1 + V(0, -0.14, 0), 0.04, 4, "FurDark" if i % 2 else "Fur", r_end=0.0,
              label="fringe")


def hand(p):
    # Fingers down the hand's -Y; three long hooked sloth claws curling toward the palm (+Z).
    # 12-06 sloth pass: big hooked sloth claws (about twice as long, 0.3 down, curling 0.17 toward the palm)
    p.ball((0, -0.06, 0.01), (0.08, 0.085, 0.06), "Fur", subdiv=0, label="paw")
    for i in (-1, 0, 1):
        x = i * 0.038
        a, b, c = V(x, -0.11, 0.03), V(x * 1.12, -0.235, 0.06), V(x * 1.18, -0.3, 0.16)
        p.rod(a, b, 0.026, 4, "Claw", r_end=0.019, label="claw")
        p.rod(b, c, 0.019, 4, "Claw", r_end=0.004, label="claw tip")


def leg(p, length, top, bottom):
    # A short furry leg: a ball at the joint and one tapering shaft (12-05 b3: no striped stockings).
    p.ball((0, 0, 0), top * 1.04, "Fur", subdiv=0, label="joint")
    p.prism((0, -length, 0), (0, 0, 0), bottom, top, length, 6, "Fur", label="shaft")


def eye(p):
    # A small dark faceted bead (the cave bosses' eyes), half set into the mask under the heavy lids.
    p.ball((0, 0, 0), (0.03, 0.027, 0.024), "Eye", subdiv=0, label="bead")


def lids(p):
    # The heavy lids over both eyes (BossFace makes them taller the sleepier she is).
    for x in (-0.09, 0.09):
        p.ball((x, 0, 0), (0.05, 0.018, 0.02), "Patch", subdiv=0, label="lid")


def brow(p):
    p.ball((0, 0, 0), (0.05, 0.016, 0.02), "Patch", subdiv=0, label="brow")  # 12-06: dark fur, was grey hair


def mouth(p):
    p.ball((0, 0, 0), (0.055, 0.0225, 0.016), "MouthDark", subdiv=0, label="slot")


def foot(p):
    p.ball((0, -0.03, 0.04), (0.078, 0.055, 0.13), "Fur", subdiv=0, label="foot")
    for i in (-1, 0, 1):
        x = i * 0.034
        a, b, c = V(x, -0.04, 0.155), V(x * 1.2, -0.05, 0.225), V(x * 1.25, -0.083, 0.255)
        p.rod(a, b, 0.016, 4, "Claw", r_end=0.012, label="claw")
        p.rod(b, c, 0.012, 4, "Claw", r_end=0.002, label="claw tip")


def broom(p):
    # The gnarled broom: handle curling up at the front, the knitted cushion, bindings, a bristle bundle with fewer,
    # bigger twigs (12 before).
    p.path([(0, 0, -0.88), (-0.01, -0.008, 0.1), (0, 0, 1.25)], [0.045, 0.045, 0.045], 5, "Handle", label="handle")
    p.path([(0, 0, 1.25), (0, 0.12, 1.37), (0, 0.16, 1.27)], [0.035, 0.035, 0.035], 5, "Handle", label="curl")
    p.ball((0, 0.045, -0.1), (0.16, 0.05, 0.22), "Shawl", label="cushion")
    p.prism((0, 0, -0.86), (90, 0, 0), 0.075, 0.08, 0.07, 5, "Twine", label="binding")
    p.prism((0, 0, -1.02), (90, 0, 0), 0.135, 0.14, 0.05, 6, "Twine", label="binding 2")
    p.prism((0, 0, -0.88), (-90, 0, 0), 0.07, 0.26, 0.62, 6, "StrawDark", label="bristles")
    for i in range(7):
        f, a = (i + 0.5) / 7, i * 2.39996
        d = V(math.cos(a), math.sin(a), 0)
        length = 0.7 + 0.12 * math.sin(i * 1.7)
        p.rod(V(0, 0, -0.86) + d * 0.06 * math.sqrt(f), V(0, -0.03, -0.86 - length) + d * (0.1 + 0.24 * math.sqrt(f)), 0.045, 4,
              "StrawDark" if i % 3 == 0 else "Straw", r_end=0.012, label="twig")


# ---------------------------------------------------------------------------------------------------- poses
NAMES = {"body": "Body", "spine": "Spine", "head": "Head",
         "legL": ("Leg L", "Knee L", "Foot L"), "legR": ("Leg R", "Knee R", "Foot R"),
         "armL": ("Arm L", "Elbow L", "Hand L"), "armR": ("Arm R", "Elbow R", "Hand R")}


def knee_pole(hip, s):   # SlothWitch.Apply
    return hip @ V(0, 0, 1) + hip @ V(0.2 * s, 0, 0)


ELBOW_POLE = (1.6, 0.2, -0.4)   # 12-05 b3: elbows out to the sides (was (0.8, -0.3, -0.55)), clear of her body


def elbow_pole(chest, s):
    return chest @ V(ELBOW_POLE[0] * s, ELBOW_POLE[1], ELBOW_POLE[2])


def grip(fingers, palm):
    return bone(V(fingers), V(palm))


def wand_aim(d):
    d = V(d).normalized()
    up = on_plane(V(0, 1, 0), d)
    if up.length_squared < 0.01:
        up = on_plane(V(0, 0, -1), d)
    return look_rot(d, up) @ WAND_FIX


def ride(r=(0, 0, 0)):
    R = euler(r)
    b = BROOM_REST
    toes = R @ look_rot((0, -0.5, 1), (0, 1, 0.5))
    return {"Broom": b, "BroomRot": R, "Hip": b + R @ V(0, 0.15, -0.08), "HipRot": R @ euler((-6, 0, 0)), "Spine": (32, 0, 0),
            "Head": (-26, 0, 0), "HandL": b + R @ V(-0.08, 0.1, 0.44), "HandLRot": R @ grip((0.35, -1, 0.15), (1, 0, 0)),
            "HandR": b + R @ V(0.25, 0.36, 0.3), "HandRRot": wand_aim(R @ V(0.15, 0.45, 1)),
            "FootL": b + R @ V(-0.3, -0.32, 0.13), "FootR": b + R @ V(0.3, -0.29, -0.0),
            "FootLRot": toes @ euler((0, -15, 0)), "FootRRot": toes @ euler((0, 15, 0)), "_ride": True}


# 12-05 b3 poses: the standing hands further out (L -0.44, R (0.46, 0.55, 0.24); were +-0.38, 0.52, 0.22) and the
# walking ones too (x 0.5, was 0.36), so her claws swing clear of her fur; sitting up on her rump (hip 0.42, turn -6,
# hands (+-0.52, 0.3, -0.2); was 0.24, -28, (+-0.4, 0.13, -0.32)); lying and crouching 12 and 10 cm higher (her fur
# is a solid bell), the lying hands at 0.24 (was 0.12).
WALK_HAND_X, WALK_HAND_Y = 0.54, 0.34   # 12-06 sloth pass: x 0.54 y 0.34 (were 0.5, 0.56): long arms swinging low
LOOK_YAW, LOOK_PITCH = 55, (-35, 35)   # SlothWitch.LookTurn (12-05 b3: up to -35, was -45: her head clears her hump)


def stand():
    # 12-06 sloth pass: more hunched (spine 30, head -26; were 24, -20), the long arms hanging low (y 0.3; was 0.52)
    return {"Hip": (0, STAND_HIP - 0.015, -0.02), "HipRot": (0, 0, 0), "Spine": (30, 0, 0), "Head": (-26, 0, 0),
            "HandL": V(-0.5, 0.3, 0.26), "HandR": V(0.52, 0.32, 0.28), "HandLRot": grip((-0.1, -1, 0.3), (0.6, 0, 0.4)),
            "HandRRot": wand_aim((0.1, -0.65, 1)), "FootL": V(-0.17, ANKLE, 0.03), "FootR": V(0.17, ANKLE, 0.03),
            "FootLRot": (0, -14, 0), "FootRRot": (0, 14, 0), "Broom": BROOM_REST, "BroomRot": (0, 0, 0)}


def walk(ph):
    s, c = math.sin(ph), math.cos(ph)
    p = stand()
    p.update(FootL=V(-0.16, ANKLE + 0.09 * max(0, c), 0.17 * s + 0.03), FootR=V(0.16, ANKLE + 0.09 * max(0, -c), -0.17 * s + 0.03),
             FootLRot=(-12 * max(0, c), -10, 0), FootRRot=(-12 * max(0, -c), 10, 0),
             Hip=V(0.05 * c, STAND_HIP - 0.02 - 0.045 * abs(s), 0), HipRot=(0, 12 * s, -9 * c),
             Spine=(32 + 4 * abs(c), -16 * s, 8 * c), Head=(-28 + 7 * abs(math.sin(ph - 0.6)), 9 * s, -6 * c),
             HandL=V(-WALK_HAND_X - 0.04 * max(0, -s), WALK_HAND_Y + 0.2 * max(0, -s), 0.22 - 0.32 * s),
             HandR=V(WALK_HAND_X + 0.04 * max(0, s), WALK_HAND_Y + 0.2 * max(0, s), 0.22 + 0.32 * s),
             HandLRot=grip((0, -1, 0.4 + 0.4 * max(0, -s)), (0, 0, 1)), HandRRot=wand_aim((0.1, -0.55 + 0.3 * max(0, s), 1)))
    return p


def code_poses():
    P = {}
    P["ride"] = ride()
    for r, nm in (((-16, 0, 24), "ride bank"), ((16, 4, -24), "ride dive")):
        P[nm] = ride(r)
    b, R = BROOM_REST, euler((0, 0, 0))
    shoulder = b + V(0.31, 0.72, 0.17)
    aim = (V(0, 1.2, 6) - shoulder).normalized()
    P["hex up"] = dict(ride(), HandR=b + V(0.36, 0.98, -0.02), HandRRot=wand_aim(V(0.15, 1, 0.35)), Spine=(32, 0, 0))
    # 12-05 b3: the hex wind-up twists less (spine yaw -6, was -14): her broom arm stays out of her chest
    P["hex wind"] = dict(ride(), HandR=b + V(0.38, 1.02, -0.26), HandRRot=wand_aim(V(0.1, 0.75, -0.66)), Spine=(20, -6, 0))
    P["hex flick"] = dict(ride(), HandR=shoulder + aim * 0.72, HandRRot=wand_aim(aim), Spine=(48, 10, 0))
    p = ride()
    hip = V(p["Hip"])
    P["spore dig"] = dict(p, HandL=hip + euler(p["HipRot"]) @ V(-0.44, 0.05, 0.16), HandLRot=grip((0, -1, 0.2), (1, 0, 0)),
                          Spine=(32, 16, -8))
    P["spore toss"] = dict(ride(), HandL=b + V(-0.26, 0.8, 0.62), HandLRot=grip((0, -0.3, 1), (0, 1, 0)), Spine=(38, -10, -8))
    mid = b + V(0.24, 0.46, 0.42)
    pot = (V(0, 1.58, 3) - mid).normalized()
    for w, nm in ((0, "stir A"), (math.pi, "stir B")):
        sw = V(math.cos(w), 0, math.sin(w))
        P[nm] = dict(ride(), HandR=mid + sw * 0.1, HandRRot=wand_aim(pot + sw * 0.3), HandL=b + V(-0.1, 0.1, 0.44),
                     Spine=(40, -8 + math.sin(w) * 6, math.cos(w) * 4), Head=(-12, 0, 0))
    P["clone"] = dict(ride(), HandL=b + V(-0.5, 1.46, 0.25), HandLRot=grip((-0.3, 1, 0.2), (0, 0, 1)),
                      HandR=shoulder + aim * 0.72, HandRRot=wand_aim(aim), Spine=(30, 0, 0), Head=(-20, 0, 0))
    for k, nm in ((0, "wobble A"), (math.pi / 2, "wobble B")):
        P[nm] = dict(ride(), HandL=b + V(-0.45, 0.3, 0.22), HandR=b + V(0.45, 0.3, 0.22), HandLRot=grip((0, -1, 0), (0, 0, 1)),
                     HandRRot=wand_aim((0.3, -1, 0.3)), Head=(-10 + math.sin(k) * 18, 0, math.cos(k) * 26),
                     Spine=(25, 0, math.sin(k) * 10))
    P["flourish"] = dict(ride(), HandL=b + V(-0.45, 1.55, 0.15), HandR=b + V(0.45, 1.55, 0.15),
                         HandLRot=grip((-0.3, 1, 0.1), (0, 0, 1)), HandRRot=wand_aim((0.3, 1, 0.15)), Spine=(10, 0, 0), Head=(-28, 0, 0))
    P["doze"] = dict(ride(), Spine=(46, 0, 0), Head=(35, 0, 10))
    P["stand"] = stand()
    for ph, nm in ((math.pi / 2, "walk A"), (-math.pi / 2, "walk B"), (0, "walk C")):
        P[nm] = walk(ph)
    for w, nm in ((0, "flail A"), (2.0, "flail B")):
        p = stand()
        p.update(Hip=(0, STAND_HIP, 0), HipRot=(math.sin(w * 0.5) * 15, 0, 0), Spine=(-15 + math.sin(w * 0.7) * 20, 0, math.sin(w * 0.45) * 15),
                 Head=(-20 + math.sin(w * 0.9) * 15, 0, math.cos(w * 0.6) * 20),
                 HandL=V(-0.6, 1.25 + 0.32 * math.sin(w), 0.3 * math.cos(w)), HandR=V(0.6, 1.25 + 0.32 * math.sin(w + 2.1), 0.3 * math.cos(w + 2.1)),
                 HandLRot=grip((-0.6, 0.8, 0), (0, 0, 1)), HandRRot=wand_aim((0.5, 1, 0.2)),
                 FootL=V(-0.22, 0.15 + 0.13 * math.sin(w * 1.3), 0.18 * math.cos(w * 1.3)),
                 FootR=V(0.22, 0.15 - 0.13 * math.sin(w * 1.3), -0.18 * math.cos(w * 1.3)), FootLRot=(0, 0, 0), FootRRot=(0, 0, 0), _air=True)
        P[nm] = p
    P["lying"] = dict(stand(), Hip=(0, 0.45, 0), HipRot=(-82, 0, 0), Spine=(-4, 0, 0), Head=(-8, 0, 25),
                      HandL=V(-0.82, 0.24, -0.42), HandR=V(0.8, 0.24, -0.5), HandLRot=grip((-1, 0, 0.2), (0, 1, 0)),
                      HandRRot=wand_aim((1, -0.1, -0.3)), FootL=V(-0.3, 0.12, 0.42), FootR=V(0.32, 0.15, 0.4),
                      FootLRot=look_rot((-0.3, 1, 0.2), (0, 0, -1)), FootRRot=look_rot((0.3, 1, 0.2), (0, 0, -1)))
    P["sit"] = dict(stand(), Hip=(0, 0.42, -0.12), HipRot=(-6, 0, 0), Spine=(24, 0, 0), Head=(-6, 0, 8),
                    HandL=V(-0.52, 0.3, -0.2), HandR=V(0.52, 0.3, -0.2), HandLRot=grip((0, -1, -0.3), (0, 0, -1)),
                    HandRRot=wand_aim((0.3, -0.4, 1)), FootL=V(-0.2, ANKLE, 0.42), FootR=V(0.22, ANKLE, 0.38),
                    FootLRot=(-30, -15, 0), FootRRot=(-30, 15, 0))
    P["crouch"] = dict(stand(), Hip=(0, 0.5, 0.1),  # 12-06: 0.5 (was 0.52): stubby legs
                       HipRot=(30, 0, 0), Spine=(18, 0, 0), Head=(-38, 0, 0),
                       HandL=V(-0.26, 0.42, 0.42), HandR=V(0.26, 0.42, 0.42), HandLRot=grip((0, -1, 0.2), (0, 0, -1)),
                       HandRRot=wand_aim((0.2, -0.7, 1)), FootL=V(-0.18, ANKLE, 0.14), FootR=V(0.18, ANKLE, 0.14))
    P["crouch"]["Head"] = (-24, 0, 0)  # 12-06: -24 (b3 -30, was -38): her head clears her rounder chest
    for yaw, pitch, nm in ((LOOK_YAW, LOOK_PITCH[0], "look up L"), (-LOOK_YAW, LOOK_PITCH[1], "look down R")):
        P[nm] = dict(ride(), Head=(pitch, yaw, 0))
    for mood in ("Sleepy", "Smug", "Furious", "Shock"):
        P["face " + mood] = dict(ride(), _face=face(mood))
    return P


def face(mood):
    looks = {  # BossFace.For: brow angle, raise, asym, eye open, mouth open, wide, tilt
        "Furious": (32, -0.6, 0, 1.15, 0.95, 1.3, 0), "Shock": (-10, 1, 0, 1.4, 1, 0.7, 0),
        "Sleepy": (-6, -0.25, 0, 0.3, 0.12, 0.9, 0), "Smug": (6, 0.1, 0.9, 0.65, 0.08, 1.15, 12),
    }
    angle, raise_, asym, eye_open, open_, wide, tilt = looks[mood]
    travel = 0.02
    out = {"Brow L": {"move": (0, travel * (raise_ + asym), 0), "turn": (0, 0, -angle + asym * 10)},
           "Brow R": {"move": (0, travel * raise_, 0), "turn": (0, 0, angle)},
           "Mouth": {"scale": (wide, 0.6 * (0.3 + 2.1 * open_), 1), "turn": (0, 0, tilt)},
           "Lids": {"scale": (1, min(4.5, max(0.25, 1 + 3 * (1 - eye_open))), 1)}}
    for s in ("L", "R"):
        out["Eye " + s] = {"scale": (1, eye_open, 1), "turn": (20 if mood == "Shock" else 0, 28 if s == "L" else -28, 0)}
    return out


def poses():
    out = {}
    rig = _rig()
    for nm, P in code_poses().items():
        extra = {"Broom": {"pos": V(P["Broom"]), "rot": euler(P["BroomRot"])}}
        extra.update(P.get("_face", {}))
        pose = biped(rig, P, NAMES, (UPPER, FORE, THIGH, SHIN), knee_pole, elbow_pole, extra)
        riding = P.get("_ride", False)
        if not riding and not P.get("_air"):
            floor_capes(rig, pose)
        pose["_only"] = {"Broom Model"} if riding else set()
        if riding or P.get("_air"):
            pose["_air"] = True
        out[nm] = pose
    return out


def floor_capes(rig, pose, floor=0.05):
    """SlothWitch.Jiggle with a floor (12-05 b3): the hanging fur swings on its springs but its tip can't go below
    the ground, so lying on her back it lies along the ground instead of through it."""
    for i in (1, 2, 3):
        name = "Cape %d" % i
        best = None
        for a in range(0, 181, 5):
            for sgn in (1, -1):
                pose[name] = {"turn": (a * sgn, 0, 0)}
                tip = rig.world(pose)[name] @ V(0, -0.3, 0)
                if tip.y >= floor:
                    best = a * sgn
                    break
            if best is not None:
                break
        pose[name] = {"turn": (best or 0, 0, 0)}


_RIG = []


def _rig():
    if not _RIG:
        _RIG.append(build())
    return _RIG[0]


# Meant to touch: her seat on the broom cushion; her left paw round the handle; the fur down her back over her
# shaggy rump (one coat of fur, lying on it); her legs under the skirt (as in the code: thighs and knees are under
# the robe, and the code's skirt is an open shell they move inside).
IGNORE = [("Hips", "Broom Model"), ("Paw L", "Broom Model"), ("Cape 2", "Hips"), ("Cape 3", "Hips"), ("Thigh L", "Hips"), ("Thigh R", "Hips"), ("Shin L", "Hips"), ("Shin R", "Hips")]
EMBED = [("Eye L", "Face"), ("Eye R", "Face"), ("Brow L", "Face"), ("Brow R", "Face"), ("Mouth", "Face"),
         ("Lids", "Face")]
GAPS = [("Sleeve L", ["Torso"], "Spine", [(0, 0.5, 0), (-0.12, 0.6, -0.08), (-0.1, 0.4, 0.1)]),
        ("Sleeve R", ["Torso"], "Spine", [(0, 0.5, 0), (0.12, 0.6, -0.08), (0.1, 0.4, 0.1)]),
        ("Face", ["Torso"], "Spine", [(0, 0.62, -0.02)]), ("Torso", ["Hips"], "Body", [(0, 0.05, 0)]),
        ("Crown", ["Witch Hat"], "Hat", [(0, 0.12, 0)]), ("Tip", ["Crown"], "Hat Mid", [(0, 0.12, 0)])]


def shots():
    return [("01_ride", "ride", (2.0, 1.9, 3.0), (0, 1.15, 0)), ("02_stand", "stand", (1.8, 1.4, 2.6), (0, 0.95, 0)),
            ("03_face", "face Smug", (0.5, 1.95, 1.2), (0, 1.75, 0.2))]
