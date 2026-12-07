using System;
using System.Collections;
using System.Collections.Generic;
using SignalLost.Mudlands;
using SignalLost.Player;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace SignalLost.Cutscenes
{
    /// <summary>
    /// The mechanic as a cutscene actor (12-06 playtest: the drone view's code-built figure has one stiff piece per arm,
    /// so the bottle missed his mouth and the arm hit his head). It's a dressed copy of the rigged Blender body
    /// (<see cref="PlayerBody.BuildActor"/>) playing its clips by name, with the cutscene clips from
    /// tools/blender/player_body.py:
    /// <list type="bullet">
    /// <item><c>CabIdle</c>: a drunken sway at the controls, the snack held ready;</item>
    /// <item><c>CabBite</c>: the burger up to the mouth, a bite and three chews;</item>
    /// <item><c>CabSwig</c>: the bottle's neck to his lips, the head tipped back;</item>
    /// <item><c>Dragged</c>: limp, the arms straight up over the head, the legs flopping behind (lay him down and
    /// <see cref="PinHands"/> to whoever is pulling).</item>
    /// </list>
    /// A burger or a bottle sits in the right glove (<see cref="Hold"/>). The bottle tips its neck to his mouth as the
    /// glove comes up to it, so a swig lands wherever the arm ends up.
    /// </summary>
    public sealed class CutsceneMechanic : MonoBehaviour
    {
        public enum Prop { None, Burger, Bottle, Scotch }

        private static readonly HashSet<string> Loops = new HashSet<string> { "Idle", "Walk", "Run", "CabIdle", "Dragged", "HatDangle", "HatDrag" };
        // In the actor's own space (origin between the boots, +Z his front): just in front of his lips.
        private static readonly Vector3 MouthRest = new Vector3(0f, 1.2f, 0.33f);
        private const float GripDrop = 0.08f;   // from the wrist down to the middle of the fist, at rest

        private PlayableGraph graph;
        private AnimationMixerPlayable mixer;
        private readonly Dictionary<string, int> inputs = new Dictionary<string, int>();
        private readonly List<AnimationClipPlayable> playables = new List<AnimationClipPlayable>();
        private readonly List<float> times = new List<float>(), weights = new List<float>(), lengths = new List<float>();
        private readonly List<bool> loops = new List<bool>();
        private int current = -1;
        private float fade = 0.2f;

        private Transform handR, handL, head, gripR, held;
        private Vector3 mouthLocal;
        private Prop holding;
        private Func<Vector3> pinTo, lieToward;

        public Transform Head => head;
        public Transform HandR => handR;
        public Transform HandL => handL;
        /// <summary>Where his lips are now.</summary>
        public Vector3 Mouth => head != null ? head.TransformPoint(mouthLocal) : transform.TransformPoint(MouthRest);
        /// <summary>The clip playing (or fading in) now.</summary>
        public string Clip { get; private set; } = "";
        public GameObject Held => held != null ? held.gameObject : null;

        /// <summary>
        /// A mechanic standing at <paramref name="at"/> facing <paramref name="facing"/>, owned by the cutscene (gone when it
        /// ends). Starts in <paramref name="clip"/>. Null if the body model is missing.
        /// </summary>
        public static CutsceneMechanic Spawn(CutscenePlayer owner, Vector3 at, Quaternion facing, bool propellerHat, string clip = "CabIdle")
        {
            Transform root = PlayerBody.BuildActor(null, propellerHat);
            if (root == null)
            {
                Debug.LogWarning("[CutsceneMechanic] Resources/SignalLost/PlayerBody is missing: run tools/blender/player_body.py.");
                return null;
            }
            root.SetPositionAndRotation(at, facing);
            if (owner != null) owner.Own(root.gameObject);
            var actor = root.gameObject.AddComponent<CutsceneMechanic>();
            actor.Build();
            actor.Play(clip, 0f);
            actor.LateUpdate();
            return actor;
        }

        private static Transform Find(Transform root, string name)
        {
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true)) if (t.name == name) return t;
            return null;
        }

        private void Build()
        {
            handR = Find(transform, "HandR");
            handL = Find(transform, "HandL");
            head = Find(transform, "Head");
            // Measured in the bind pose: the mouth on the head, and a fist-centre grip on the right glove that keeps the
            // actor's own axes at rest (so a burger held in it sits level when the arm hangs).
            if (head != null) mouthLocal = head.InverseTransformPoint(transform.TransformPoint(MouthRest));
            if (handR != null)
            {
                gripR = new GameObject("Grip R").transform;
                gripR.SetParent(handR, false);
                gripR.SetPositionAndRotation(handR.position - transform.up * GripDrop, transform.rotation);
            }

            Animator animator = GetComponentInChildren<Animator>();
            if (animator == null) animator = transform.GetChild(0).gameObject.AddComponent<Animator>();
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            graph = PlayableGraph.Create("Cutscene Mechanic");
            graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
            Dictionary<string, AnimationClip> clips = PlayerBody.LoadClips();
            mixer = AnimationMixerPlayable.Create(graph, clips.Count);
            AnimationPlayableOutput.Create(graph, "Body", animator).SetSourcePlayable(mixer);
            int index = 0;
            foreach (KeyValuePair<string, AnimationClip> pair in clips)
            {
                AnimationClipPlayable playable = AnimationClipPlayable.Create(graph, pair.Value);
                playable.SetApplyFootIK(false);
                graph.Connect(playable, 0, mixer, index);
                inputs[pair.Key] = index;
                playables.Add(playable);
                times.Add(0f);
                weights.Add(0f);
                lengths.Add(Mathf.Max(pair.Value.length, 0.01f));
                loops.Add(Loops.Contains(pair.Key) || pair.Value.isLooping);
                index++;
            }
        }

        private void OnDestroy()
        {
            if (graph.IsValid()) graph.Destroy();
            if (held != null) Destroy(held.gameObject);
        }

        // ---------- Clips ----------

        /// <summary>Cross-fades to a clip from its start. Clips not in the body play nothing (a warning).</summary>
        public void Play(string clip, float fadeSeconds = 0.2f)
        {
            if (!inputs.TryGetValue(clip, out int i))
            {
                Debug.LogWarning("[CutsceneMechanic] No clip " + clip + " in the body.");
                return;
            }
            current = i;
            Clip = clip;
            times[i] = 0f;
            fade = fadeSeconds;
            if (fadeSeconds <= 0f) for (int k = 0; k < weights.Count; k++) weights[k] = k == i ? 1f : 0f;
        }

        public float Length(string clip) => inputs.TryGetValue(clip, out int i) ? lengths[i] : 0f;

        /// <summary>Plays a clip through once (or until skipped), then fades to <paramref name="then"/>.</summary>
        public IEnumerator Once(CutscenePlayer p, string clip, string then = "CabIdle", float fadeSeconds = 0.2f)
        {
            Play(clip, fadeSeconds);
            float length = Length(clip);
            for (float t = 0f; t < length - fadeSeconds && (p == null || !p.Skipping); t += Time.deltaTime) yield return null;
            if (!string.IsNullOrEmpty(then)) Play(then, fadeSeconds);
        }

        // ---------- Props ----------

        /// <summary>Puts a prop in his right glove (None empties it).</summary>
        public void Hold(Prop prop)
        {
            if (held != null) Destroy(held.gameObject);
            held = null;
            holding = prop;
            if (prop == Prop.None || gripR == null) return;
            GameObject go = prop == Prop.Burger ? Burger(gripR) : Bottle(gripR, prop == Prop.Scotch);
            held = go.transform;
            foreach (Renderer r in go.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
        }

        private static GameObject Part(PrimitiveType shape, Transform parent, Vector3 at, Vector3 size, Material m)
        {
            GameObject go = GameObject.CreatePrimitive(shape);
            Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localPosition = at;
            go.transform.localScale = size;
            go.GetComponent<Renderer>().sharedMaterial = m;
            return go;
        }

        /// <summary>A stacked burger (bun, lettuce, cheese, patty, bun), about 13 cm across, centred on its parent.</summary>
        public static GameObject Burger(Transform parent)
        {
            var root = new GameObject("Burger").transform;
            root.SetParent(parent, false);
            Material bun = MudArt.Paint(new Color(0.86f, 0.6f, 0.3f), 0.2f);
            Part(PrimitiveType.Sphere, root, new Vector3(0f, 0.035f, 0f), new Vector3(0.13f, 0.06f, 0.13f), bun);
            Part(PrimitiveType.Cylinder, root, new Vector3(0f, 0.005f, 0f), new Vector3(0.135f, 0.012f, 0.135f), MudArt.Paint(new Color(0.42f, 0.72f, 0.2f), 0.3f));
            Part(PrimitiveType.Cylinder, root, new Vector3(0f, -0.012f, 0f), new Vector3(0.12f, 0.014f, 0.12f), MudArt.Paint(new Color(0.3f, 0.17f, 0.1f), 0.2f));
            Part(PrimitiveType.Cube, root, new Vector3(0f, 0.003f, 0f), new Vector3(0.12f, 0.006f, 0.12f), MudArt.Paint(new Color(1f, 0.8f, 0.2f), 0.4f));
            Part(PrimitiveType.Cylinder, root, new Vector3(0f, -0.03f, 0f), new Vector3(0.12f, 0.014f, 0.12f), bun);
            return root.gameObject;
        }

        /// <summary>A bottle standing on its parent's up axis, its middle (where it's held) at the parent; the neck tip is
        /// <see cref="NeckTip"/> up.</summary>
        public static GameObject Bottle(Transform parent, bool scotch)
        {
            var root = new GameObject(scotch ? "Scotch" : "Bottle").transform;
            root.SetParent(parent, false);
            var body = new GameObject("Shape").transform;
            body.SetParent(root, false);
            body.localPosition = Vector3.down * 0.05f; // held a little above its middle
            Material glass = MudArt.Paint(scotch ? new Color(0.78f, 0.47f, 0.12f) : new Color(0.16f, 0.45f, 0.22f), 0.85f);
            Part(PrimitiveType.Cylinder, body, Vector3.zero, new Vector3(0.075f, 0.09f, 0.075f), glass);
            Part(PrimitiveType.Sphere, body, new Vector3(0f, 0.09f, 0f), new Vector3(0.075f, 0.04f, 0.075f), glass);
            Part(PrimitiveType.Cylinder, body, new Vector3(0f, 0.14f, 0f), new Vector3(0.026f, 0.045f, 0.026f), glass);
            Part(PrimitiveType.Cylinder, body, new Vector3(0f, 0.188f, 0f), new Vector3(0.03f, 0.007f, 0.03f), MudArt.Paint(new Color(0.85f, 0.7f, 0.25f), 0.6f));
            Part(PrimitiveType.Cylinder, body, new Vector3(0f, -0.01f, 0f), new Vector3(0.077f, 0.04f, 0.077f), MudArt.Paint(new Color(0.93f, 0.88f, 0.74f), 0.1f));
            return root.gameObject;
        }

        /// <summary>From a <see cref="Bottle"/>'s origin (the grip) up to its neck tip.</summary>
        public const float NeckTip = 0.145f;

        // ---------- Being dragged ----------

        /// <summary>
        /// Lays him on his back and keeps the middle of his gloves at <paramref name="hands"/> every frame (whoever is
        /// pulling him), his body stretched back from there toward the ground, away from <paramref name="pullToward"/>
        /// (a point the pull goes toward). Null stops it.
        /// </summary>
        public void PinHands(Func<Vector3> hands, Func<Vector3> pullToward)
        {
            pinTo = hands;
            lieToward = pullToward;
        }

        // ---------- Each frame ----------

        private void LateUpdate()
        {
            if (!graph.IsValid()) return;
            float dt = Time.deltaTime;
            for (int i = 0; i < weights.Count; i++)
            {
                float target = i == current ? 1f : 0f;
                weights[i] = fade <= 0f ? target : Mathf.MoveTowards(weights[i], target, dt / fade);
                if (weights[i] <= 0f && i != current) continue;
                times[i] += dt;
                float t = loops[i] ? Mathf.Repeat(times[i], lengths[i]) : Mathf.Min(times[i], lengths[i]);
                playables[i].SetTime(t);
            }
            float sum = 0f;
            foreach (float w in weights) sum += w;
            for (int i = 0; i < weights.Count; i++) mixer.SetInputWeight(i, sum > 0f ? weights[i] / sum : 0f);
            graph.Evaluate(0f);

            if (pinTo != null) Pin();
            if (held != null && holding != Prop.Burger) AimBottle();
        }

        // On his back, the gloves at the pull and the body sloping back down to the ground.
        private void Pin()
        {
            if (handL == null || handR == null) return;
            Vector3 target = pinTo();
            Vector3 toward = lieToward != null ? lieToward() - target : transform.up;
            toward.y = 0f;
            if (toward.sqrMagnitude < 0.0001f) toward = Vector3.ProjectOnPlane(transform.up, Vector3.up);
            toward.Normalize();
            // The gloves' middle in his own space (the clip moves them; it's measured from this frame's pose).
            Vector3 local = transform.InverseTransformPoint((handL.position + handR.position) * 0.5f);
            float reach = local.magnitude;
            Quaternion lying = Quaternion.LookRotation(Vector3.up, toward);            // front to the sky, head to the pull
            Vector3 side = Vector3.Cross(Vector3.up, toward);
            float ground = CutsceneActor.Ground(target - toward * reach).y + 0.24f;   // his back's thickness off the ground
            float tilt = Mathf.Asin(Mathf.Clamp((target.y - ground) / Mathf.Max(reach, 0.1f), -0.5f, 0.95f)) * Mathf.Rad2Deg;
            Quaternion rotation = Quaternion.AngleAxis(-tilt, side) * lying;
            transform.rotation = rotation;
            transform.position = target - rotation * local;
        }

        // The bottle stands in the fist; as the fist reaches his mouth its neck goes to his lips, the base tipped up.
        private void AimBottle()
        {
            Vector3 mouth = Mouth;
            float drink = Mathf.InverseLerp(0.26f, 0.12f, Vector3.Distance(gripR.position, mouth));
            Vector3 toFace = Vector3.ProjectOnPlane(mouth - gripR.position, transform.up);
            if (toFace.sqrMagnitude < 0.0001f) toFace = -transform.forward;
            Vector3 neck = (toFace.normalized - transform.up * 0.7f).normalized;     // into the mouth, base up and out
            Quaternion drinking = Quaternion.FromToRotation(Vector3.up, neck);
            Quaternion standing = gripR.rotation;
            Quaternion turn = Quaternion.Slerp(standing, drinking, drink);
            held.rotation = turn;
            Vector3 atGrip = gripR.position;
            Vector3 atMouth = mouth - turn * Vector3.up * NeckTip;
            held.position = Vector3.Lerp(atGrip, atMouth, drink);
        }
    }
}
