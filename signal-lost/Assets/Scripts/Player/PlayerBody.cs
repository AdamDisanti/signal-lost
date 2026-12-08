using System.Collections.Generic;
using SignalLost.World;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;
using UnityEngine.Rendering;

namespace SignalLost.Player
{
    /// <summary>
    /// The player's whole body in the world (docs/player-body.md, Lawson 12-06). Until now the world only had the
    /// first-person arms; this is the mechanic, head to boots, built and animated in Blender
    /// (tools/blender/player_body.py, the same shapes as the pockets-menu figure) and loaded from
    /// Resources/SignalLost/PlayerBody.
    /// <list type="bullet">
    /// <item>In first person every part but the arms only casts a shadow (the camera sits inside the head), so the shadow walks,
    /// runs, crouches, slides and jumps with the player and, under the propeller hat, hangs limp and is dragged about by
    /// the hat. <see cref="ThirdPerson"/> shows the body itself, for a third-person view later.</item>
    /// <item>It wears the island outfit (<see cref="Outfits.Mechanic"/>): the colours, and the work cap, bush hat and
    /// neckerchief meshes. Owning the propeller hat swaps the cap or bush hat for it (strapped on, propeller spinning
    /// from <see cref="PropellerHat.PropellerAngle"/>), as on the menu figure.</item>
    /// <item>The clips play through a small Playables mixer (no Animator Controller asset): idle, walk, run, crouch,
    /// crouch-walk, slide, jump and fall on foot; lift-off, a limp dangle, the drag (the body trailing behind the hat),
    /// the glide and the landing under the hat. In flight the body turns to trail along the flight and swings on the hat
    /// as it speeds up and slows down.</item>
    /// <item>The arms are the first-person view too (Lawson 12-06: no more hands-only view). In first person each arm
    /// plays the arm clip <see cref="PlayerArms"/> picks (holding and swinging the laser, the scanner, the fists, the
    /// flask) on its own masked layer, and is moved to the camera, so it sits in view where the old hands were. The
    /// Arms mesh (sleeves, cuffs, gloves) shows; the held tool follows the right hand and the flask sits in the left.
    /// In third person the arms go back to the body clips, except an arm that is doing something (holding the laser
    /// or the scanner, the fists, the flask): that one plays its arm clip on the body, reaching from the body's own
    /// shoulder, with the tool in the body's hand, and while the hands are busy the body under the hat turns to face
    /// where the player looks (12-06: the gear had no animation in flight).</item>
    /// <item>The drawn arms sit at the camera and are stretched to reach the old hands' places, so in first person
    /// they cast no shadow. A copy of the Arms mesh on its own arm bones casts it instead: it stays on the body's
    /// shoulders and reaches, at the body's own arm length, the way the drawn hands reach (Lawson 12-06: the arms
    /// looked disconnected in the shadow).</item>
    /// </list>
    /// Added by <see cref="FirstPersonController"/> at start-up, like <see cref="PropellerHat"/>, so no scene or prefab
    /// needs wiring. Hidden whenever the controller is off (cars, cutscenes, the voyage).
    /// </summary>
    [DefaultExecutionOrder(200)] // after the camera, the tools and PlayerArms have moved on this frame
    public sealed class PlayerBody : MonoBehaviour
    {
        /// <summary>Show the body to the cameras (a third-person view), not only its shadow.</summary>
        public static bool ThirdPerson;

        [Tooltip("Seconds to cross-fade from one clip to the next.")]
        [SerializeField, Min(0.01f)] private float fade = 0.15f;
        [Tooltip("Metres covered by one walk cycle and one run cycle (sets how fast the legs go for the speed).")]
        [SerializeField, Min(0.1f)] private float walkStride = 1.9f, runStride = 3.2f;
        [Tooltip("In flight: degrees the body swings on the hat per m/s² of speeding up or slowing down, and the most.")]
        [SerializeField] private float swingPerAcceleration = 4f, maxSwing = 30f;
        [Tooltip("The swing's spring (per second) and damping: low and loose, so the body lags like a dead weight.")]
        [SerializeField] private float swingSpring = 18f, swingDamping = 3.5f;

        private const string ModelPath = "SignalLost/PlayerBody";
        // Where the clips hang the body from (the Blender rig's Hang bone, inside the hat), metres above the feet.
        private const float HangHeight = 1.5f;

        private enum Clip { Idle, Walk, Run, CrouchIdle, CrouchWalk, Jump, Fall, Slide, HatLiftoff, HatDangle, HatDrag, HatGlide, HatLand, HatBack }
        private static readonly bool[] Loops = { true, true, true, true, true, false, true, true, false, true, true, true, false, true };
        private const int ClipCount = 14;

        // ---- The first-person arms (PlayerArms picks the clips; tools/blender/player_arms.py made them).
        [Tooltip("Seconds to cross-fade an arm from one arm clip to the next.")]
        [SerializeField, Min(0.01f)] private float armFade = 0.08f;
        // Switching items (1, 2, 3, the wheel; Christian 12-06: fists to scanner or laser was too sharp): the new item
        // comes up into view from below, and the arm clips cross-fade more slowly meanwhile.
        [Tooltip("Seconds for a newly picked item to come up into view.")]
        [SerializeField, Min(0.05f)] private float drawTime = 0.32f;
        [Tooltip("Seconds to cross-fade the arm clips while an item comes up (slower than a swing's cross-fade).")]
        [SerializeField, Min(0.01f)] private float switchFade = 0.18f;
        [Tooltip("How far below the view (m) and how far tipped down (degrees) a new item starts.")]
        [SerializeField] private float drawDrop = 0.3f, drawTilt = 28f;
        private PlayerGear.Held lastHeld = PlayerGear.Held.Nothing;
        private PlayerGear armsGear;
        private float drawLeft;   // 1 the moment an item is picked, down to 0 when it is up
        private bool drawBoth;    // the left arm comes up too (to or from the fists)
        // The clips were made for an eye here, per arm (rig space, x = 0.08 on the right arm's side): each arm's
        // shoulder (0.28, 1.03) less FirstPersonController.RightShoulder. In first person this point goes to the camera.
        private static readonly Vector3 ArmEye = new Vector3(0.08f, 1.35f, 0f);
        // The glove at rest (player_body.py): the old hands' frame, at the wrist, in hand units of 1.75.
        private static readonly Vector3 GloveAt = new Vector3(0.28f, 0.59f, 0f);
        private const float GloveScale = 1.75f, HandScale = 1.2f; // HandScale: the old first-person hands' size
        // The flask in the left hand (as the old hands held it; recorded into art/player-body/arm_poses.json).
        private static readonly Vector3 FlaskAt = new Vector3(-0.0585f, -0.049f, -0.01f);
        private static readonly Quaternion FlaskTurn = new Quaternion(0.5f, 0.5f, 0.5f, -0.5f);
        private const float FlaskScale = 0.45f;

        private PlayerArms arms;
        private Transform view, heldFlask;
        private AnimationLayerMixerPlayable layers;
        private readonly AnimationMixerPlayable[] armMixers = new AnimationMixerPlayable[2];  // 0 right, 1 left
        private readonly List<string> armNames = new List<string>();
        private readonly List<float> armLengths = new List<float>();
        private readonly List<AnimationClipPlayable>[] armPlayables = { new List<AnimationClipPlayable>(), new List<AnimationClipPlayable>() };
        private float[][] armWeights = new float[2][];
        private readonly Transform[] armBones = new Transform[2], grips = new Transform[2];
        private readonly Matrix4x4[] armParentRest = new Matrix4x4[2];
        private Renderer armsRenderer;
        // The arms' shadow in first person: a copy of the Arms mesh skinned to its own Arm, Forearm and Hand bones,
        // posed each frame on the body's shoulders (0 right, 1 left; 0 Arm, 1 Forearm, 2 Hand).
        [Tooltip("In first person, how far the shadow's hands reach against the drawn arms (which the clips stretch 1.9 " +
                 "times so the hands reach the old hands' places).")]
        [SerializeField, Range(0.2f, 1f)] private float shadowReach = 1f / 1.9f;
        private SkinnedMeshRenderer shadowArms;
        private readonly Transform[][] shadowBones = { new Transform[3], new Transform[3] };
        private readonly Transform[][] drawnBones = { new Transform[3], new Transform[3] };
        private readonly Quaternion[][] shadowRest = { new Quaternion[3], new Quaternion[3] };
        private static readonly string[] ArmChain = { "Arm", "Forearm", "Hand" };
        private float firstPerson = 1f;
        private bool armsShown = true;
        // Third person (the propeller hat's flight view, 12-06): an arm that is doing something (holding the laser or
        // the scanner, the fists, the flask) plays its arm clip on the body itself, reaching from the body's own
        // shoulder the way the first-person shadow does, and the tool sits in the body's hand. 0-1 per arm (0 right,
        // 1 left): how far the arm has come up out of the body's clip.
        private readonly float[] bodyArms = new float[2];
        private readonly Vector3[][] armRestPosition = { new Vector3[3], new Vector3[3] };
        private readonly Vector3[][] armRestScale = { new Vector3[3], new Vector3[3] };
        private readonly Quaternion[][] bodyClipRotation = { new Quaternion[3], new Quaternion[3] };
        private readonly Vector3[][] bodyClipPosition = { new Vector3[3], new Vector3[3] };
        private readonly Vector3[][] bodyClipScale = { new Vector3[3], new Vector3[3] };
        private readonly Vector3[] armReach = new Vector3[2];
        private readonly Quaternion[] armHand = new Quaternion[2];
        // Under the hat the body turns to face where the player looks while the hands are busy (aiming, punching,
        // drinking), until this time; otherwise it trails along the flight.
        private float faceLookUntil;
        // Flying backwards (Lawson 12-07): he keeps facing the way he looks and the hat hauls him back (HatBack), rather
        // than spinning round to face the flight. 0 to 1, eased; "backing" holds between the enter and leave angles.
        private float backBlend;
        private bool backing;
        private const float BackEnterAngle = 120f, BackLeaveAngle = 95f;
        private const float ArmRiseTime = 0.15f, FaceLookHold = 0.6f;

        private FirstPersonController controller;
        private PropellerHat hat;
        private Transform rig, model, hatModel, propeller;
        private Quaternion propellerRest = Quaternion.identity;
        private readonly List<Renderer> renderers = new List<Renderer>();
        private readonly List<string[]> materialKeys = new List<string[]>();
        private SkinnedMeshRenderer workCap, bushHat, neckerchief;
        private PlayableGraph graph;
        private AnimationMixerPlayable mixer;
        private readonly AnimationClipPlayable[] playables = new AnimationClipPlayable[ClipCount];
        private readonly float[] lengths = new float[ClipCount], times = new float[ClipCount], weights = new float[ClipCount], targets = new float[ClipCount];
        private readonly bool[] has = new bool[ClipCount];
        private bool built, failed, shown = true, thirdPersonShown, wasAirborne;
        private string outfitKey;
        private Vector3 lastPosition, velocity, swing, swingVelocity, lastFlatVelocity;
        private float yaw, airTime, flightTime, landLeft;

        /// <summary>True once the Blender body has loaded and is playing.</summary>
        public bool Ready => built;
        /// <summary>The clip with the most weight this frame (for tests and debugging).</summary>
        public string CurrentClip { get; private set; } = "";
        /// <summary>The body's root, under the player (null until it has loaded).</summary>
        public Transform Rig => rig;
        /// <summary>The propeller hat on the body's head while owned (null otherwise).</summary>
        public Transform HatModel => hatModel != null && hatModel.gameObject.activeSelf ? hatModel : null;
        /// <summary>The right hand's grip: the frame the old first-person hand was built in (tools and knuckles go here).</summary>
        public Transform RightGrip => grips[0];
        /// <summary>The left hand's grip (the flask, the knuckles).</summary>
        public Transform LeftGrip => grips[1];
        /// <summary>How much the arms are in first person (1) or on the body's own clips (0).</summary>
        public float FirstPersonArms => firstPerson;
        /// <summary>
        /// In third person: the tool the body's right hand holds this frame (the laser's held model or the scanner), or
        /// null. <see cref="HatCamera"/> keeps it drawn while it hides the rest of what hangs in front of the eyes.
        /// </summary>
        public Transform ThirdPersonTool { get; private set; }

        private void Awake()
        {
            controller = GetComponent<FirstPersonController>();
            hat = GetComponent<PropellerHat>();
            arms = GetComponent<PlayerArms>();
            Camera camera = GetComponentInChildren<Camera>(true);
            view = camera != null ? camera.transform : null;
        }

        private void Start() => Build();

        private void OnDestroy()
        {
            if (graph.IsValid()) graph.Destroy();
        }

        private void Build()
        {
            if (built || failed) return;
            var source = Resources.Load<GameObject>(ModelPath);
            AnimationClip[] clips = Resources.LoadAll<AnimationClip>(ModelPath);
            if (source == null)
            {
                failed = true;
                Debug.LogWarning("PlayerBody: no model at Resources/" + ModelPath + "; the player has no body or shadow.");
                return;
            }

            rig = new GameObject("Player Body").transform;
            rig.SetParent(transform, false);
            model = Instantiate(source, rig, false).transform;
            model.name = "Mechanic";
            foreach (Collider collider in model.GetComponentsInChildren<Collider>(true)) Destroy(collider);
            ToBindPose();

            foreach (SkinnedMeshRenderer skin in model.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                skin.updateWhenOffscreen = true; // the swing and the drag move it well outside its bind-pose bounds
                if (skin.name == "Arms") armsRenderer = skin;
                if (skin.name == "WorkCap") workCap = skin;
                else if (skin.name == "BushHat") bushHat = skin;
                else if (skin.name == "Neckerchief") neckerchief = skin;
            }
            // Blender's -Y forward should come in facing +Z; if the cap's peak points back, turn him round.
            if (workCap != null && workCap.sharedMesh != null &&
                rig.InverseTransformPoint(workCap.transform.TransformPoint(workCap.sharedMesh.bounds.center)).z < 0f)
                model.localRotation = Quaternion.Euler(0f, 180f, 0f) * model.localRotation;

            // The propeller hat, set where the menu figure wears it (in the rest pose), then riding on the head bone.
            Transform head = Find(model, "Head");
            GameObject hatSource = PropellerHat.LoadModel();
            if (hatSource != null && head != null)
            {
                hatModel = Instantiate(hatSource, rig, false).transform;
                hatModel.name = "Propeller Hat";
                hatModel.localPosition = MechanicModel.PropellerHatAt;
                hatModel.localRotation = Quaternion.identity;
                hatModel.localScale = Vector3.one * MechanicModel.PropellerHatScale;
                hatModel.SetParent(head, true);
                foreach (Collider collider in hatModel.GetComponentsInChildren<Collider>(true)) Destroy(collider);
                propeller = hatModel.Find("Propeller");
                if (propeller != null) propellerRest = propeller.localRotation;
            }

            BuildGrips();
            BuildShadowArms();

            foreach (Renderer renderer in rig.GetComponentsInChildren<Renderer>(true))
            {
                if (IsHeld(renderer)) continue; // the flask keeps its own look
                renderers.Add(renderer);
                Material[] shared = renderer.sharedMaterials;
                var keys = new string[shared.Length];
                for (int i = 0; i < shared.Length; i++)
                {
                    string name = shared[i] != null ? shared[i].name.Replace(" (Instance)", "") : "";
                    keys[i] = name.StartsWith("PlayerBody") ? name.Substring("PlayerBody".Length) : null;
                }
                materialKeys.Add(keys);
                renderer.receiveShadows = true;
            }
            ApplyShadowMode();

            // The mixer: every clip on its own input, cross-faded by hand each frame.
            Animator animator = model.GetComponentInChildren<Animator>();
            if (animator == null) animator = model.gameObject.AddComponent<Animator>();
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            graph = PlayableGraph.Create("Player Body");
            graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
            mixer = AnimationMixerPlayable.Create(graph, ClipCount);
            // Layers: the body's clips, then each arm's arm clips, masked to that arm, on top (first person only).
            layers = AnimationLayerMixerPlayable.Create(graph, 3);
            graph.Connect(mixer, 0, layers, 0);
            layers.SetInputWeight(0, 1f);
            AnimationPlayableOutput.Create(graph, "Body", animator).SetSourcePlayable(layers);
            string[] names = System.Enum.GetNames(typeof(Clip));
            var armClips = new List<AnimationClip>();
            foreach (AnimationClip clip in clips)
            {
                if (clip.name.StartsWith("__preview__")) continue;
                string suffix = clip.name.Substring(clip.name.LastIndexOf('_') + 1);
                int index = System.Array.IndexOf(names, suffix);
                if (index < 0)
                {
                    if (!armNames.Contains(suffix)) { armNames.Add(suffix); armLengths.Add(Mathf.Max(clip.length, 0.001f)); armClips.Add(clip); }
                    continue;
                }
                if (has[index]) continue;
                playables[index] = AnimationClipPlayable.Create(graph, clip);
                playables[index].SetApplyFootIK(false);
                graph.Connect(playables[index], 0, mixer, index);
                lengths[index] = Mathf.Max(clip.length, 0.01f);
                has[index] = true;
            }
            if (!has[(int)Clip.Idle])
            {
                Debug.LogWarning("PlayerBody: no PlayerBody_Idle clip; the body stands in its bind pose.");
            }
            BuildArmLayers(animator, armClips);
            weights[(int)Clip.Idle] = 1f;
            lastPosition = transform.position;
            built = true;
            ApplyOutfit(true);
            LateUpdate();
        }

        private void LateUpdate()
        {
            if (!built) return;
            float dt = Time.deltaTime;
            bool show = controller == null || controller.isActiveAndEnabled;
            if (show != shown)
            {
                shown = show;
                rig.gameObject.SetActive(show);
            }
            if (!show)
            {
                lastPosition = transform.position;
                return;
            }
            if (thirdPersonShown != ThirdPerson) ApplyShadowMode();
            ApplyOutfit(false);

            // How the player is moving (from where the controller put them; a teleport is not a speed).
            Vector3 moved = transform.position - lastPosition;
            lastPosition = transform.position;
            if (dt > 0f && moved.sqrMagnitude < 25f) velocity = moved / dt;
            Vector3 flat = new Vector3(velocity.x, 0f, velocity.z);
            float speed = Mathf.Min(flat.magnitude, 30f);

            Choose(dt, speed);
            Steer(dt, flat, speed);
            TrackSwitch(dt);
            PlayArms(dt);
            Play(dt, speed);
            PoseArmsOnBody();
            ToCamera();

            if (propeller != null && hat != null)
                propeller.localRotation = propellerRest * Quaternion.AngleAxis(hat.PropellerAngle, Vector3.up);
        }

        // ---------- Which clip ----------

        private void Choose(float dt, float speed)
        {
            System.Array.Clear(targets, 0, ClipCount);
            bool airborne = hat != null && hat.Airborne;
            bool grounded = controller == null || controller.IsGrounded;
            airTime = grounded ? 0f : airTime + dt;
            flightTime = airborne ? flightTime + dt : 0f;
            if (wasAirborne && !airborne && grounded) BeginLanding();
            wasAirborne = airborne;
            if (landLeft > 0f) landLeft -= dt;

            if (airborne)
            {
                landLeft = 0f;
                if (hat.State == PropellerHat.Phase.Flying && flightTime < Length(Clip.HatLiftoff) * 0.9f) Target(Clip.HatLiftoff);
                else if (hat.State == PropellerHat.Phase.Flying)
                {
                    // Hanging limp when hovering; dragged along behind the hat when it flies.
                    float drag = Mathf.InverseLerp(0.6f, hat.FlySpeed * 0.8f, speed);
                    Target(Clip.HatDangle, 1f - drag);
                    Target(Clip.HatDrag, drag * (1f - backBlend));
                    Target(Clip.HatBack, drag * backBlend);
                }
                else Target(Clip.HatGlide);
                if (flightTime <= dt) Restart(Clip.HatLiftoff);
            }
            else if (landLeft > 0f) Target(Clip.HatLand);
            else if (airTime > 0.12f && controller != null && !controller.IsSliding)
            {
                if (controller.VerticalSpeed > 0f) Target(Clip.Jump);
                else Target(Clip.Fall);
            }
            else if (controller != null && controller.IsSliding) Target(Clip.Slide);
            else if (controller != null && controller.IsCrouched) Target(speed > 0.3f ? Clip.CrouchWalk : Clip.CrouchIdle);
            else if (speed < 0.25f) Target(Clip.Idle);
            else if (controller != null && controller.IsRunning && speed > walkStride * 1.6f) Target(Clip.Run);
            else Target(Clip.Walk);
            if (targets[(int)Clip.Jump] > 0f && weights[(int)Clip.Jump] <= 0f) Restart(Clip.Jump);
        }

        private void BeginLanding()
        {
            if (!has[(int)Clip.HatLand]) return;
            landLeft = lengths[(int)Clip.HatLand];
            Restart(Clip.HatLand);
        }

        private void Restart(Clip clip) => times[(int)clip] = 0f;

        private float Length(Clip clip) => has[(int)clip] ? lengths[(int)clip] : 0f;

        private void Target(Clip clip, float weight = 1f)
        {
            int i = (int)clip;
            // A missing clip falls back to the idle, so the body never goes to the bind pose.
            targets[has[i] ? i : (int)Clip.Idle] += weight;
        }

        // ---------- Playing it ----------

        private void Play(float dt, float speed)
        {
            float sum = 0f;
            for (int i = 0; i < ClipCount; i++)
            {
                weights[i] = Mathf.MoveTowards(weights[i], targets[i], dt / fade);
                sum += weights[i];
            }
            int top = 0;
            for (int i = 0; i < ClipCount; i++)
            {
                if (sum > 0f) weights[i] /= sum;
                if (weights[i] > weights[top]) top = i;
                if (!has[i]) continue;
                if (weights[i] > 0f || targets[i] > 0f)
                {
                    times[i] += dt * Rate((Clip)i, speed);
                    times[i] = Loops[i] ? Mathf.Repeat(times[i], lengths[i]) : Mathf.Min(times[i], lengths[i]);
                }
                else if (!Loops[i]) times[i] = 0f;
                mixer.SetInputWeight(i, weights[i]);
                playables[i].SetTime(times[i]);
            }
            CurrentClip = ((Clip)top).ToString();
            graph.Evaluate(0f);
        }

        // The legs keep pace with the ground: the clip's speed follows the player's speed over the stride.
        private float Rate(Clip clip, float speed)
        {
            int i = (int)clip;
            switch (clip)
            {
                case Clip.Walk: return Mathf.Clamp(speed / walkStride * lengths[i], 0.5f, 2.5f);
                case Clip.Run: return Mathf.Clamp(speed / runStride * lengths[i], 0.6f, 2.2f);
                case Clip.CrouchWalk: return Mathf.Clamp(speed / (walkStride * 0.55f) * lengths[i], 0.5f, 2.5f);
                default: return 1f;
            }
        }

        // ---------- Facing and the swing on the hat ----------

        private void Steer(float dt, Vector3 flat, float speed)
        {
            bool airborne = hat != null && hat.Airborne;
            // On foot the body faces where the player looks; under the hat it turns to trail along the flight.
            float targetYaw = 0f;
            if (airborne && HandsBusy()) faceLookUntil = Time.time + FaceLookHold;
            // Backing away (S held): the flight is mostly behind where he looks. Then he faces away from it instead of
            // turning round, and the HatBack clip trails him the other way.
            float flightAngle = speed > 0.8f ? Vector3.Angle(transform.forward, flat) : 0f;
            backing = airborne && speed > 0.8f && flightAngle > (backing ? BackLeaveAngle : BackEnterAngle);
            backBlend = Mathf.MoveTowards(backBlend, backing ? 1f : 0f, dt * 3f);
            if (airborne && Time.time < faceLookUntil) targetYaw = 0f; // using the gear: face the aim
            else if (airborne && backing) targetYaw = Vector3.SignedAngle(transform.forward, -flat, Vector3.up);
            else if (airborne && speed > 0.8f) targetYaw = Vector3.SignedAngle(transform.forward, flat, Vector3.up);
            else if (airborne) targetYaw = yaw;
            yaw = Mathf.MoveTowardsAngle(yaw, targetYaw, (airborne ? 220f : 600f) * dt);

            // A dead weight under the hat: speeding up leaves the body behind, slowing down swings it on ahead.
            Vector3 accel = dt > 0f ? (flat - lastFlatVelocity) / dt : Vector3.zero;
            lastFlatVelocity = flat;
            Vector3 goal = Vector3.zero;
            if (airborne)
            {
                Vector3 local = Quaternion.Inverse(transform.rotation * Quaternion.Euler(0f, yaw, 0f)) * accel;
                goal = new Vector3(Mathf.Clamp(-local.z * swingPerAcceleration, -maxSwing, maxSwing), 0f,
                    Mathf.Clamp(local.x * swingPerAcceleration, -maxSwing, maxSwing));
            }
            swingVelocity += ((goal - swing) * swingSpring - swingVelocity * swingDamping) * dt;
            swing += swingVelocity * dt;
            swing = Vector3.ClampMagnitude(swing, maxSwing * 1.2f);

            Quaternion turn = Quaternion.Euler(0f, yaw, 0f) * Quaternion.Euler(swing.x, 0f, swing.z);
            var pivot = new Vector3(0f, HangHeight, 0f);
            rig.localRotation = turn;
            rig.localPosition = pivot - turn * pivot;
        }

        // ---------- The arms ----------

        // A grip on each hand bone: the frame the old first-person hand was built in (MechanicModel's hand units), worked
        // out from the glove's place at rest. Tools, knuckles and the flask were all measured against it.
        private void BuildGrips()
        {
            for (int side = 0; side < 2; side++)
            {
                float s = side == 0 ? 1f : -1f;
                string tag = side == 0 ? "R" : "L";
                Transform hand = Find(model, "Hand" + tag);
                armBones[side] = Find(model, "Arm" + tag);
                if (hand == null || armBones[side] == null) continue;
                Matrix4x4 toRig = rig.worldToLocalMatrix;
                armParentRest[side] = toRig * armBones[side].parent.localToWorldMatrix;
                Matrix4x4 glove = Matrix4x4.TRS(new Vector3(GloveAt.x * s, GloveAt.y, GloveAt.z), Quaternion.Euler(90f, 90f * s, 0f), Vector3.one * GloveScale);
                Matrix4x4 local = (toRig * hand.localToWorldMatrix).inverse * glove;
                // The grip carries the old hand's finger joints, curled into a fist and never drawn (the Blender glove is
                // what shows), so the knuckle-duster rings still find their fingers (MeleeGearModels.FitKnuckles).
                MechanicModel.Hand fingers = MechanicModel.BuildHand(hand, "Grip" + tag, s, Outfits.Paint(Color.white));
                fingers.Curl(1f);
                foreach (Renderer drawn in fingers.Root.GetComponentsInChildren<Renderer>(true)) Destroy(drawn);
                grips[side] = fingers.Root;
                grips[side].localPosition = local.GetColumn(3);
                grips[side].localRotation = local.rotation;
                grips[side].localScale = local.lossyScale;
            }
            if (arms == null || arms.FlaskModel == null || grips[1] == null) return;
            heldFlask = Instantiate(arms.FlaskModel, grips[1], false).transform;
            heldFlask.name = "Held Flask";
            heldFlask.localPosition = FlaskAt;
            heldFlask.localRotation = FlaskTurn;
            heldFlask.localScale = Vector3.one * FlaskScale;
            foreach (Collider part in heldFlask.GetComponentsInChildren<Collider>(true)) Destroy(part);
            foreach (MonoBehaviour behaviour in heldFlask.GetComponentsInChildren<MonoBehaviour>(true)) Destroy(behaviour);
            heldFlask.gameObject.SetActive(false);
        }

        // A second Arms mesh on its own copy of each arm's bones (side by side with the real ones under the spine), which
        // only casts the arms' shadow in first person.
        private void BuildShadowArms()
        {
            if (!(armsRenderer is SkinnedMeshRenderer drawn)) return;
            var swap = new Dictionary<Transform, Transform>();
            for (int side = 0; side < 2; side++)
            {
                string tag = side == 0 ? "R" : "L";
                Transform parent = null;
                for (int j = 0; j < 3; j++)
                {
                    Transform bone = Find(model, ArmChain[j] + tag);
                    if (bone == null) break;
                    var copy = new GameObject(bone.name + " Shadow").transform;
                    copy.SetParent(j == 0 ? bone.parent : parent, false);
                    copy.localPosition = bone.localPosition;
                    copy.localRotation = bone.localRotation;
                    copy.localScale = bone.localScale;
                    drawnBones[side][j] = bone;
                    shadowBones[side][j] = copy;
                    shadowRest[side][j] = bone.localRotation;
                    armRestPosition[side][j] = bone.localPosition;
                    armRestScale[side][j] = bone.localScale;
                    swap[bone] = copy;
                    parent = copy;
                }
            }
            shadowArms = Instantiate(drawn.gameObject, drawn.transform.parent, false).GetComponent<SkinnedMeshRenderer>();
            shadowArms.name = "Arms Shadow";
            Transform[] bones = drawn.bones;
            for (int i = 0; i < bones.Length; i++)
                if (bones[i] != null && swap.TryGetValue(bones[i], out Transform copy)) bones[i] = copy;
            shadowArms.bones = bones;
        }

        // Poses the shadow arms (before the drawn arms go to the camera): each reaches from the body's shoulder toward
        // where its drawn hand is from the drawn shoulder, scaled to the body's arm, elbow out and down; the hand turns
        // as the drawn hand does.
        private void PoseShadowArms()
        {
            if (shadowArms == null) return;
            for (int side = 0; side < 2; side++)
            {
                Transform[] bone = shadowBones[side], drawn = drawnBones[side];
                if (bone[2] == null) continue;
                for (int j = 0; j < 3; j++) bone[j].localRotation = shadowRest[side][j];
                Vector3 a = bone[0].position, f = bone[1].position, h = bone[2].position;
                float l1 = Vector3.Distance(a, f), l2 = Vector3.Distance(f, h);
                Vector3 to = (drawn[2].position - drawn[0].position) * shadowReach;
                float d = Mathf.Clamp(to.magnitude, Mathf.Abs(l1 - l2) + 0.001f, (l1 + l2) * 0.999f);
                Vector3 u = to.sqrMagnitude > 1e-8f ? to.normalized : -rig.up;
                Vector3 pole = rig.TransformDirection(new Vector3(side == 0 ? 0.5f : -0.5f, -0.8f, -0.3f));
                Vector3 v = (pole - u * Vector3.Dot(pole, u)).normalized;
                float along = (l1 * l1 - l2 * l2 + d * d) / (2f * d);
                Vector3 elbow = a + u * along + v * Mathf.Sqrt(Mathf.Max(0f, l1 * l1 - along * along));
                bone[0].rotation = Quaternion.FromToRotation(f - a, elbow - a) * bone[0].rotation;
                bone[1].rotation = Quaternion.FromToRotation(bone[2].position - bone[1].position, a + u * d - elbow) * bone[1].rotation;
                bone[2].rotation = drawn[2].rotation;
            }
        }

        private bool IsHeld(Renderer renderer) =>
            (grips[0] != null && renderer.transform.IsChildOf(grips[0])) || (grips[1] != null && renderer.transform.IsChildOf(grips[1]));

        // Each arm's own mixer of every arm clip (a clip only moves the arm it was made for), masked to that arm.
        private void BuildArmLayers(Animator animator, List<AnimationClip> armClips)
        {
            for (int side = 0; side < 2; side++)
            {
                armWeights[side] = new float[armClips.Count];
                armMixers[side] = AnimationMixerPlayable.Create(graph, armClips.Count);
                foreach (AnimationClip clip in armClips)
                {
                    var playable = AnimationClipPlayable.Create(graph, clip);
                    playable.SetApplyFootIK(false);
                    graph.Connect(playable, 0, armMixers[side], armPlayables[side].Count);
                    armPlayables[side].Add(playable);
                }
                graph.Connect(armMixers[side], 0, layers, 1 + side);
                layers.SetLayerMaskFromAvatarMask((uint)(1 + side), ArmMask(animator.transform, armBones[side]));
                layers.SetInputWeight(1 + side, 0f);
            }
            if (armClips.Count == 0) Debug.LogWarning("PlayerBody: no arm clips; the first-person arms stay on the body's clips.");
        }

        // A mask with every transform under the animator, only the arm's (shoulder to fingertips) switched on.
        private static AvatarMask ArmMask(Transform root, Transform arm)
        {
            var mask = new AvatarMask();
            Transform[] all = root.GetComponentsInChildren<Transform>(true);
            mask.transformCount = all.Length;
            for (int i = 0; i < all.Length; i++)
            {
                mask.SetTransformPath(i, Path(root, all[i]));
                mask.SetTransformActive(i, arm != null && all[i].IsChildOf(arm));
            }
            return mask;
        }

        private static string Path(Transform root, Transform t)
        {
            string path = "";
            for (; t != null && t != root; t = t.parent) path = path.Length == 0 ? t.name : t.name + "/" + path;
            return path;
        }

        // The arm clips PlayerArms asks for, cross-faded per arm, timed exactly (a strike's hit is on its frame).
        private void PlayArms(float dt)
        {
            firstPerson = Mathf.MoveTowards(firstPerson, ThirdPerson ? 0f : 1f, dt / 0.2f);
            for (int side = 0; side < 2; side++)
            {
                bool engaged = ThirdPerson && arms != null && arms.Visible && armNames.Count > 0 &&
                               (side == 0 ? arms.RightClip != "RestR" : arms.LeftClip != "RestL");
                bodyArms[side] = Mathf.MoveTowards(bodyArms[side], engaged ? 1f : 0f, dt / ArmRiseTime);
            }
            if (!armMixers[0].IsValid() || armNames.Count == 0) return;
            for (int side = 0; side < 2; side++)
            {
                string want = arms != null ? (side == 0 ? arms.RightClip : arms.LeftClip) : side == 0 ? "RestR" : "RestL";
                float t = arms != null ? (side == 0 ? arms.RightTime : arms.LeftTime) : 0f;
                int target = armNames.IndexOf(want);
                if (target < 0) target = armNames.IndexOf(side == 0 ? "RestR" : "RestL");
                // The run swing, blended over the clip by its own eased weight (PlayerArms.RunBlend).
                string runName = null;
                float runT = 0f, runWeight = arms != null ? arms.RunBlend(side, out runName, out runT) : 0f;
                int run = runWeight > 0f ? armNames.IndexOf(runName) : -1;
                if (run < 0 || run == target) runWeight = 0f;
                float[] w = armWeights[side];
                float sum = 0f;
                for (int i = 0; i < w.Length; i++)
                {
                    float goal = i == target ? 1f - runWeight : i == run ? runWeight : 0f;
                    w[i] = Mathf.MoveTowards(w[i], goal, dt / (drawLeft > 0f ? switchFade : armFade));
                    sum += w[i];
                }
                if (sum <= 0f && target >= 0) { w[target] = 1f; sum = 1f; }
                for (int i = 0; i < w.Length; i++)
                {
                    armMixers[side].SetInputWeight(i, w[i] / sum);
                    if (i == target) armPlayables[side][i].SetTime(t * armLengths[i]);
                    else if (i == run) armPlayables[side][i].SetTime(runT * armLengths[i]);
                }
                layers.SetInputWeight(1 + side, firstPerson);
            }
        }

        // Starts the draw when what the right hand holds changes to an item (not when it is put away).
        private void TrackSwitch(float dt)
        {
            if (armsGear == null && arms != null) armsGear = arms.GetComponent<PlayerGear>();
            PlayerGear.Held held = armsGear != null ? armsGear.InHand : PlayerGear.Held.Nothing;
            if (held == lastHeld)
            {
                drawLeft = Mathf.MoveTowards(drawLeft, 0f, dt / drawTime);
                return;
            }
            if (held != PlayerGear.Held.Nothing && lastHeld != PlayerGear.Held.Nothing)
            {
                drawLeft = 1f;
                drawBoth = held == PlayerGear.Held.Fists || lastHeld == PlayerGear.Held.Fists;
            }
            lastHeld = held;
        }

        // True while the hands are doing more than carrying: a swing, a charge, a smash, the scanner up, the fists out, a
        // swig. (Just holding the laser, or empty hands, doesn't count.)
        private bool HandsBusy()
        {
            if (arms == null || !arms.Visible) return false;
            string right = arms.RightClip;
            return (right != "RestR" && right != "LaserHold") || arms.LeftClip != "RestL";
        }

        // Third person (12-06): each busy arm plays its arm clip on the body. The clips were made for the first-person
        // view (stretched toward the old hands' places), so, as the first-person shadow does, the arm is not taken
        // as it is: it reaches from the body's shoulder toward where the clip puts the hand, scaled to the body's arm,
        // elbow out and down, and the hand turns as the clip turns it (fingers too). Eased in and out over the body's
        // own clip (the dangle under the hat).
        private void PoseArmsOnBody()
        {
            if (firstPerson > 0f || (bodyArms[0] <= 0f && bodyArms[1] <= 0f) || !armMixers[0].IsValid()) return;
            if (drawnBones[0][2] == null || drawnBones[1][2] == null) return;
            // The body's clips as Play left them.
            for (int side = 0; side < 2; side++)
                for (int j = 0; j < 3; j++)
                {
                    Transform bone = drawnBones[side][j];
                    bodyClipRotation[side][j] = bone.localRotation;
                    bodyClipPosition[side][j] = bone.localPosition;
                    bodyClipScale[side][j] = bone.localScale;
                }
            // The arm clips on top, for the arms in use: where their hands go.
            for (int side = 0; side < 2; side++) layers.SetInputWeight(1 + side, bodyArms[side] > 0f ? 1f : 0f);
            graph.Evaluate(0f);
            for (int side = 0; side < 2; side++)
            {
                layers.SetInputWeight(1 + side, firstPerson);
                Transform[] bone = drawnBones[side];
                armReach[side] = (bone[2].position - bone[0].position) * shadowReach;
                armHand[side] = bone[2].rotation;
            }
            for (int side = 0; side < 2; side++)
            {
                float w = Mathf.SmoothStep(0f, 1f, bodyArms[side]);
                if (w <= 0f) continue;
                Transform[] bone = drawnBones[side];
                for (int j = 0; j < 3; j++)
                {
                    bone[j].localPosition = armRestPosition[side][j];
                    bone[j].localRotation = shadowRest[side][j];
                    bone[j].localScale = armRestScale[side][j];
                }
                Vector3 a = bone[0].position, f = bone[1].position, h = bone[2].position;
                float l1 = Vector3.Distance(a, f), l2 = Vector3.Distance(f, h);
                Vector3 to = armReach[side];
                float d = Mathf.Clamp(to.magnitude, Mathf.Abs(l1 - l2) + 0.001f, (l1 + l2) * 0.999f);
                Vector3 u = to.sqrMagnitude > 1e-8f ? to.normalized : -rig.up;
                Vector3 pole = rig.TransformDirection(new Vector3(side == 0 ? 0.5f : -0.5f, -0.8f, -0.3f));
                Vector3 v = pole - u * Vector3.Dot(pole, u);
                v = v.sqrMagnitude > 1e-8f ? v.normalized : -rig.up;
                float along = (l1 * l1 - l2 * l2 + d * d) / (2f * d);
                Vector3 elbow = a + u * along + v * Mathf.Sqrt(Mathf.Max(0f, l1 * l1 - along * along));
                bone[0].rotation = Quaternion.FromToRotation(f - a, elbow - a) * bone[0].rotation;
                bone[1].rotation = Quaternion.FromToRotation(bone[2].position - bone[1].position, a + u * d - elbow) * bone[1].rotation;
                bone[2].rotation = armHand[side];
                if (w >= 1f) continue;
                for (int j = 0; j < 3; j++)
                {
                    Quaternion reached = bone[j].localRotation;
                    bone[j].localRotation = Quaternion.Slerp(bodyClipRotation[side][j], reached, w);
                    bone[j].localPosition = Vector3.Lerp(bodyClipPosition[side][j], armRestPosition[side][j], w);
                    bone[j].localScale = Vector3.Lerp(bodyClipScale[side][j], armRestScale[side][j], w);
                }
            }
        }

        // First person: each arm, as the clip posed it about the body at rest, goes to the camera (the clips' eye point
        // to the camera), so the swings and punches happen in view however the body under it bobs or crouches. Then
        // the held tool follows the right hand and the flask shows in the left.
        private void ToCamera()
        {
            bool visible = arms == null || arms.Visible;
            if (visible != armsShown)
            {
                armsShown = visible;
                if (armsRenderer != null) armsRenderer.forceRenderingOff = !visible;
                foreach (Transform grip in grips) if (grip != null) grip.gameObject.SetActive(visible);
            }
            if (heldFlask != null) heldFlask.gameObject.SetActive(arms != null && arms.HoldingFlask);
            ThirdPersonTool = null;
            if (view == null) return;
            if (firstPerson <= 0f)
            {
                HoldOnBody();
                return;
            }
            PoseShadowArms();
            Matrix4x4 rigWorld = rig.localToWorldMatrix;
            for (int side = 0; side < 2; side++)
            {
                Transform arm = armBones[side];
                if (arm == null) continue;
                float s = side == 0 ? 1f : -1f;
                Matrix4x4 eye = rigWorld * Matrix4x4.Translate(new Vector3(ArmEye.x * s, ArmEye.y, ArmEye.z));
                Matrix4x4 onBody = rigWorld * armParentRest[side] * Matrix4x4.TRS(arm.localPosition, arm.localRotation, arm.localScale);
                // A newly picked item rises from below the view (ease-out), and the arm with it.
                float drop = side == 0 || drawBoth ? drawLeft * drawLeft : 0f;
                Matrix4x4 rise = drop > 0f
                    ? Matrix4x4.TRS(new Vector3(0f, -drawDrop * drop, 0f), Quaternion.Euler(drawTilt * drop, 0f, 0f), Vector3.one)
                    : Matrix4x4.identity;
                Matrix4x4 inView = view.localToWorldMatrix * rise * eye.inverse * onBody;
                Vector3 position = Vector3.Lerp(arm.position, inView.GetColumn(3), firstPerson);
                Quaternion rotation = Quaternion.Slerp(arm.rotation, inView.rotation, firstPerson);
                arm.SetPositionAndRotation(position, rotation);
            }
            if (firstPerson < 0.5f || arms == null || grips[0] == null) return;
            PlayerGear gear = arms.GetComponent<PlayerGear>();
            if (gear == null) return;
            if (arms.RightClip.StartsWith("Laser") && gear.Laser != null && gear.Laser.HeldTool != null)
                Hold(gear.Laser.HeldTool, MechanicModel.LaserHold);
            else if (arms.RightClip == "ScannerHold" && gear.Scanner != null && gear.Scanner.Visual != null)
                Hold(gear.Scanner.Visual.transform, MechanicModel.ScannerHold);
        }

        // Third person: the laser or the scanner in the body's right hand, once the arm is up (HatCamera keeps it drawn).
        private void HoldOnBody()
        {
            if (bodyArms[0] < 0.5f || arms == null || !arms.Visible || grips[0] == null) return;
            PlayerGear gear = arms.GetComponent<PlayerGear>();
            if (gear == null) return;
            Transform tool = null;
            if (arms.RightClip.StartsWith("Laser") && gear.Laser != null && gear.Laser.HeldTool != null)
            {
                tool = gear.Laser.HeldTool;
                Hold(tool, MechanicModel.LaserHold);
            }
            else if (arms.RightClip == "ScannerHold" && gear.Scanner != null && gear.Scanner.Visual != null)
            {
                tool = gear.Scanner.Visual.transform;
                Hold(tool, MechanicModel.ScannerHold);
            }
            ThirdPersonTool = tool;
        }

        // Puts a tool where the right hand holds it: the old hands sat at hold.HandPosition/HandRotation in the tool.
        private void Hold(Transform tool, MechanicModel.ToolHold hold)
        {
            float viewScale = view.lossyScale.x;
            float inTool = HandScale * viewScale / Mathf.Max(0.0001f, tool.lossyScale.x);
            Matrix4x4 world = grips[0].localToWorldMatrix * Matrix4x4.TRS(hold.HandPosition, hold.HandRotation, Vector3.one * inTool).inverse;
            tool.SetPositionAndRotation(world.GetColumn(3), world.rotation);
        }

        // ---------- Look ----------

        private void ApplyShadowMode()
        {
            thirdPersonShown = ThirdPerson;
            foreach (Renderer renderer in renderers)
            {
                if (renderer == null) continue;
                // The propeller, like the rest of the hat, only casts its shadow in first person (Adam, 12-06: it showed
                // when you looked up at the sky).
                // The arms' shadow copy casts their shadow in first person, and is off in third person.
                if (renderer == shadowArms)
                {
                    renderer.shadowCastingMode = ShadowCastingMode.ShadowsOnly;
                    renderer.forceRenderingOff = ThirdPerson;
                    continue;
                }
                // The arms are the first-person view, and what holds things: they always show. In first person they sit
                // at the camera, so their shadow comes from the copy on the body instead.
                bool arm = renderer == armsRenderer;
                renderer.shadowCastingMode = ThirdPerson ? ShadowCastingMode.On :
                    arm ? ShadowCastingMode.Off : ShadowCastingMode.ShadowsOnly;
            }
        }

        private void ApplyOutfit(bool force)
        {
            IslandLook look = StageTheme.Current;
            bool hatOn = hat != null && hat.Owned && hatModel != null;
            string key = look + (hatOn ? "|hat" : "");
            if (!force && key == outfitKey) return;
            outfitKey = key;
            MechanicLook wear = Outfits.Mechanic(look);
            if (workCap != null) workCap.gameObject.SetActive(!wear.BushHat && !hatOn);
            if (bushHat != null) bushHat.gameObject.SetActive(wear.BushHat && !hatOn);
            if (neckerchief != null) neckerchief.gameObject.SetActive(wear.Neckerchief);
            if (hatModel != null) hatModel.gameObject.SetActive(hatOn);
            for (int r = 0; r < renderers.Count; r++)
            {
                Renderer renderer = renderers[r];
                if (renderer == null) continue;
                string[] keys = materialKeys[r];
                Material[] materials = renderer.sharedMaterials;
                bool changed = false;
                for (int i = 0; i < materials.Length && i < keys.Length; i++)
                {
                    if (keys[i] == null || !TryColour(keys[i], wear, out Color color)) continue;
                    materials[i] = Outfits.Paint(color);
                    changed = true;
                }
                if (changed) renderer.sharedMaterials = materials;
            }
        }

        // The Blender materials are named PlayerBody<Key>; each takes the outfit's colour as the menu figure does.
        private static bool TryColour(string key, MechanicLook wear, out Color color)
        {
            switch (key)
            {
                case "Suit": color = wear.Suit; return true;
                case "Trim": color = wear.Trim; return true;
                case "Glove": color = wear.Glove; return true;
                case "Skin": color = wear.Skin; return true;
                case "SkinShade": color = wear.Skin * 0.92f; return true;
                case "Boot": color = wear.Boot; return true;
                case "Belt": color = wear.Belt; return true;
                case "Patch": color = wear.Patch; return true;
                case "Eyes": color = MechanicModel.Eyes; return true;
                case "Stubble": color = new Color(0.47f, 0.34f, 0.27f); return true;
                case "Hat": color = wear.Hat; return true;
                case "HatPeak": color = wear.Hat * 0.85f; return true;
                case "HatDent": color = wear.Hat * 0.88f; return true;
                case "HatBand": color = wear.HatBand; return true;
                case "GoggleRim": color = new Color(0.82f, 0.63f, 0.28f); return true;
                case "Lens": color = wear.Lens; return true;
                case "Scarf": color = wear.Scarf; return true;
                default: color = default; return false;
            }
        }

        // The FBX comes in posed in whatever frame Blender exported last, not at rest. Everything measured from the rig at
        // load (the hat on the head, the hand grips, the arms' rest frame) wants the bind pose, so put the bones there
        // first, parents before children, from the skin's bind poses.
        private void ToBindPose()
        {
            SkinnedMeshRenderer skin = null;
            foreach (SkinnedMeshRenderer candidate in model.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                if (candidate.sharedMesh != null && (skin == null || candidate.bones.Length > skin.bones.Length)) skin = candidate;
            if (skin == null) return;
            Transform[] bones = skin.bones;
            Matrix4x4[] binds = skin.sharedMesh.bindposes;
            var order = new List<int>();
            for (int i = 0; i < bones.Length && i < binds.Length; i++) if (bones[i] != null) order.Add(i);
            order.Sort((a, b) => Depth(bones[a]).CompareTo(Depth(bones[b])));
            foreach (int i in order)
            {
                Matrix4x4 world = skin.transform.localToWorldMatrix * binds[i].inverse;
                bones[i].SetPositionAndRotation(world.GetColumn(3), world.rotation);
            }
        }

        private static int Depth(Transform t)
        {
            int depth = 0;
            for (; t != null; t = t.parent) depth++;
            return depth;
        }

        private static Transform Find(Transform root, string name)
        {
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true)) if (t.name == name) return t;
            return null;
        }

        // ---------- A dressed copy for cutscenes ----------

        /// <summary>
        /// A copy of the body for cutscenes (Cutscenes/CutsceneMechanic, 12-06): the Blender mechanic in his bind pose
        /// under a root whose +Z is his front and whose origin is between his boots, dressed in the island outfit, with
        /// the propeller hat on or his own cap. No animation and no player logic: the caller plays the clips
        /// (<see cref="LoadClips"/>). Null if the model is missing.
        /// </summary>
        public static Transform BuildActor(Transform parent, bool propellerHat)
        {
            var source = Resources.Load<GameObject>(ModelPath);
            if (source == null) return null;
            var root = new GameObject("Mechanic (cutscene)").transform;
            if (parent != null) root.SetParent(parent, false);
            Transform model = Instantiate(source, root, false).transform;
            model.name = "Mechanic";
            foreach (Collider collider in model.GetComponentsInChildren<Collider>(true)) Destroy(collider);
            BindPose(model);
            SkinnedMeshRenderer workCap = null, bushHat = null, neckerchief = null;
            foreach (SkinnedMeshRenderer skin in model.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                skin.updateWhenOffscreen = true;
                if (skin.name == "WorkCap") workCap = skin;
                else if (skin.name == "BushHat") bushHat = skin;
                else if (skin.name == "Neckerchief") neckerchief = skin;
            }
            if (workCap != null && workCap.sharedMesh != null &&
                root.InverseTransformPoint(workCap.transform.TransformPoint(workCap.sharedMesh.bounds.center)).z < 0f)
                model.localRotation = Quaternion.Euler(0f, 180f, 0f) * model.localRotation;

            Transform hatModel = null;
            Transform head = Find(model, "Head");
            GameObject hatSource = propellerHat ? PropellerHat.LoadModel() : null;
            if (hatSource != null && head != null)
            {
                hatModel = Instantiate(hatSource, root, false).transform;
                hatModel.name = "Propeller Hat";
                hatModel.localPosition = MechanicModel.PropellerHatAt;
                hatModel.localRotation = Quaternion.identity;
                hatModel.localScale = Vector3.one * MechanicModel.PropellerHatScale;
                hatModel.SetParent(head, true);
                foreach (Collider collider in hatModel.GetComponentsInChildren<Collider>(true)) Destroy(collider);
            }

            MechanicLook wear = Outfits.Mechanic(StageTheme.Current);
            bool hatOn = hatModel != null;
            if (workCap != null) workCap.gameObject.SetActive(!wear.BushHat && !hatOn);
            if (bushHat != null) bushHat.gameObject.SetActive(wear.BushHat && !hatOn);
            if (neckerchief != null) neckerchief.gameObject.SetActive(wear.Neckerchief);
            foreach (Renderer renderer in model.GetComponentsInChildren<Renderer>(true))
            {
                renderer.shadowCastingMode = ShadowCastingMode.On;
                renderer.receiveShadows = true;
                Material[] materials = renderer.sharedMaterials;
                for (int i = 0; i < materials.Length; i++)
                {
                    string name = materials[i] != null ? materials[i].name.Replace(" (Instance)", "") : "";
                    if (name.StartsWith("PlayerBody") && TryColour(name.Substring("PlayerBody".Length), wear, out Color color))
                        materials[i] = Outfits.Paint(color);
                }
                renderer.sharedMaterials = materials;
            }
            return root;
        }

        /// <summary>The body's clips by name (the part after "PlayerBody_"), for <see cref="BuildActor"/>'s copies.</summary>
        public static Dictionary<string, AnimationClip> LoadClips()
        {
            var clips = new Dictionary<string, AnimationClip>();
            foreach (AnimationClip clip in Resources.LoadAll<AnimationClip>(ModelPath))
            {
                if (clip.name.StartsWith("__preview__")) continue;
                string name = clip.name.Substring(clip.name.LastIndexOf('_') + 1);
                if (!clips.ContainsKey(name)) clips[name] = clip;
            }
            return clips;
        }

        // The bones in their bind pose (the FBX's default pose is whichever frame Blender exported last).
        private static void BindPose(Transform model)
        {
            SkinnedMeshRenderer skin = null;
            foreach (SkinnedMeshRenderer candidate in model.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                if (candidate.sharedMesh != null && (skin == null || candidate.bones.Length > skin.bones.Length)) skin = candidate;
            if (skin == null) return;
            Transform[] bones = skin.bones;
            Matrix4x4[] binds = skin.sharedMesh.bindposes;
            var order = new List<int>();
            for (int i = 0; i < bones.Length && i < binds.Length; i++) if (bones[i] != null) order.Add(i);
            order.Sort((a, b) => Depth(bones[a]).CompareTo(Depth(bones[b])));
            foreach (int i in order)
            {
                Matrix4x4 world = skin.transform.localToWorldMatrix * binds[i].inverse;
                bones[i].SetPositionAndRotation(world.GetColumn(3), world.rotation);
            }
        }
    }
}
