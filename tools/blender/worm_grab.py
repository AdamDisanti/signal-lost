# The Sand Worm's grab attack, animated (Adam, 12-06: "Create the animations for this attack using blender").
#
# The worm itself is procedural (Coreworm.cs bends one body mesh along its path every frame and turns its three jaws
# in code), so this file doesn't remodel it. Instead it keys the attack's motion on a small control rig, and Unity
# plays those keys on top of the worm's own movement during the grab:
#   Lift    moved up       -> the head rears up by that many metres
#   Rear    turned         -> the head tips back (degrees)
#   Lunge   turned         -> the head snaps forward / down (degrees)
#   Jaw     turned         -> the jaws open (degrees, on top of the worm's own mouth)
#   Throat  scaled         -> the gulp: a bulge swelling the head (scale)
# Unity reads each bone's change from its rest pose as a size (distance, angle, scale), so the FBX axis conversion
# can't flip a sign. Clips (24 fps):
#   Bite    the snap: rears up under the player, jaws wide, SNAP shut, a gulp, and down it plunges with them
#   Drag    looped while it swims off with the player inside: chewing, the throat heaving
#   Flinch  one punch from inside: a jolt, the jaws crack open
#   Spit    retching them out: the bulge rises up the throat, it rears back, then thrusts forward, jaws wide
#
# Run headless:  blender --background --python tools/blender/worm_grab.py
# Writes signal-lost/Assets/Resources/SignalLostAnimations/WormGrab.fbx and art/desert-bosses/WormGrab.blend.
import bpy, math, os

HERE = os.path.dirname(os.path.abspath(__file__)) if "__file__" in globals() else None
REPO = os.environ.get("SIGNAL_LOST_REPO") or (os.path.dirname(os.path.dirname(HERE)) if HERE else os.path.expanduser("~/signal-lost"))
OUT = os.path.join(REPO, "signal-lost", "Assets", "Resources", "SignalLostAnimations")
FBX = os.path.join(OUT, "WormGrab.fbx")
BLEND = os.path.join(REPO, "art", "desert-bosses", "WormGrab.blend")
FPS = 24
BONES = ["Lift", "Rear", "Lunge", "Jaw", "Throat"]

# Keys per clip: frame -> {bone: value}. Lift in metres, Rear/Lunge/Jaw in degrees, Throat a scale.
REST = {"Lift": 0.0, "Rear": 0.0, "Lunge": 0.0, "Jaw": 0.0, "Throat": 1.0}
CLIPS = {
    "Bite": [
        (0, {}),
        (4, {"Lift": 1.6, "Rear": 22, "Jaw": 55}),            # bursting up, jaws spreading
        (7, {"Lift": 2.6, "Rear": 30, "Jaw": 80}),            # widest: the player is in its mouth
        (9, {"Lift": 2.4, "Rear": 10, "Jaw": 0, "Lunge": 8}), # SNAP
        (12, {"Lift": 2.2, "Lunge": 18, "Throat": 1.45}),     # the gulp swells the head
        (16, {"Lift": 1.0, "Lunge": 45, "Throat": 1.25}),     # tipping over to plunge back in
        (20, {"Lift": 0.0, "Lunge": 60, "Throat": 1.15}),
    ],
    "Drag": [
        (0, {"Jaw": 0, "Throat": 1.15}),
        (6, {"Jaw": 14, "Throat": 1.3, "Rear": 6}),
        (12, {"Jaw": 0, "Throat": 1.2, "Lunge": 6}),
        (18, {"Jaw": 10, "Throat": 1.32, "Rear": 4}),
        (24, {"Jaw": 0, "Throat": 1.15}),
    ],
    "Flinch": [
        (0, {"Throat": 1.2}),
        (2, {"Lift": 0.6, "Rear": 16, "Jaw": 26, "Throat": 1.5}),
        (6, {"Throat": 1.2}),
    ],
    "Spit": [
        (0, {"Throat": 1.2}),
        (5, {"Lift": 1.5, "Rear": 20, "Throat": 1.55}),             # the bulge rides up the throat
        (8, {"Lift": 2.4, "Rear": 38, "Throat": 1.7, "Jaw": 20}),   # rearing back, retching
        (11, {"Lift": 2.6, "Lunge": 24, "Jaw": 85, "Throat": 1.0}), # HURL: forward, jaws wide, out they come
        (15, {"Lift": 2.2, "Lunge": 10, "Jaw": 60}),
        (20, {"Lift": 1.6, "Jaw": 25}),
        (26, {}),
    ],
}
LOOPS = {"Drag"}


def clean():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.context.scene.render.fps = FPS


def build_rig():
    arm_data = bpy.data.armatures.new("WormGrabRig")
    arm = bpy.data.objects.new("WormGrabRig", arm_data)
    bpy.context.scene.collection.objects.link(arm)
    bpy.context.view_layer.objects.active = arm
    arm.select_set(True)
    bpy.ops.object.mode_set(mode='EDIT')
    root = arm_data.edit_bones.new("Root")
    root.head, root.tail = (0, 0, 0), (0, 0, 0.3)
    for i, name in enumerate(BONES):
        b = arm_data.edit_bones.new(name)
        b.head = (0.5 * (i + 1), 0, 0)
        b.tail = (0.5 * (i + 1), 0, 0.3)
        b.parent = root
    bpy.ops.object.mode_set(mode='POSE')
    for pb in arm.pose.bones:
        pb.rotation_mode = 'XYZ'
    return arm


def pose(arm, values):
    v = dict(REST)
    v.update(values)
    for name in BONES:
        pb = arm.pose.bones[name]
        pb.location = (0, 0, 0)
        pb.rotation_euler = (0, 0, 0)
        pb.scale = (1, 1, 1)
    arm.pose.bones["Lift"].location = (0, v["Lift"], 0)  # along the bone (up its length)
    arm.pose.bones["Rear"].rotation_euler = (math.radians(v["Rear"]), 0, 0)
    arm.pose.bones["Lunge"].rotation_euler = (math.radians(v["Lunge"]), 0, 0)
    arm.pose.bones["Jaw"].rotation_euler = (math.radians(v["Jaw"]), 0, 0)
    s = v["Throat"]
    arm.pose.bones["Throat"].scale = (s, s, s)


def key(arm, frame):
    for name in BONES:
        pb = arm.pose.bones[name]
        pb.keyframe_insert("location", frame=frame, group=name)
        pb.keyframe_insert("rotation_euler", frame=frame, group=name)
        pb.keyframe_insert("scale", frame=frame, group=name)


def fcurves(action):
    try:
        return list(action.fcurves)
    except AttributeError:  # Blender 4.4+ layered actions
        out = []
        for layer in action.layers:
            for strip in layer.strips:
                for bag in strip.channelbags:
                    out.extend(bag.fcurves)
        return out


def bake(arm):
    ad = arm.animation_data or arm.animation_data_create()
    for name, keys in CLIPS.items():
        act = bpy.data.actions.new("WormGrab_" + name)
        act.use_fake_user = True
        try:
            slot = act.slots.new(id_type='OBJECT', name=arm.name)
        except Exception:
            slot = None
        ad.action = act
        if slot is not None:
            try:
                ad.action_slot = slot
            except Exception:
                pass
        for frame, values in keys:
            pose(arm, values)
            key(arm, frame)
        for fc in fcurves(act):
            for kp in fc.keyframe_points:
                kp.interpolation = 'BEZIER'
                kp.handle_left_type = kp.handle_right_type = 'AUTO_CLAMPED'
            if name in LOOPS:
                try:
                    fc.modifiers.new('CYCLES')
                except Exception:
                    pass
    ad.action = None
    pose(arm, {})


def export(arm):
    os.makedirs(OUT, exist_ok=True)
    os.makedirs(os.path.dirname(BLEND), exist_ok=True)
    for ob in bpy.context.scene.objects:
        ob.select_set(ob == arm)
    bpy.context.view_layer.objects.active = arm
    bpy.ops.object.mode_set(mode='OBJECT')
    bpy.ops.export_scene.fbx(filepath=FBX, use_selection=True, object_types={'ARMATURE'},
                             apply_scale_options='FBX_SCALE_ALL', axis_forward='-Z', axis_up='Y',
                             bake_space_transform=False, add_leaf_bones=False,
                             primary_bone_axis='Y', secondary_bone_axis='X', use_armature_deform_only=False,
                             bake_anim=True, bake_anim_use_all_bones=True, bake_anim_use_nla_strips=False,
                             bake_anim_use_all_actions=True, bake_anim_force_startend_keying=True,
                             bake_anim_step=1.0, bake_anim_simplify_factor=0.0)
    bpy.ops.wm.save_as_mainfile(filepath=BLEND)
    size = os.path.getsize(FBX)
    if size < 2000:
        raise RuntimeError("WormGrab.fbx is suspiciously small (%d bytes)" % size)
    print("WORM_GRAB_EXPORTED", FBX, size, [a.name for a in bpy.data.actions])


clean()
rig = build_rig()
bake(rig)
export(rig)
