using System;
using System.Collections;
using System.Collections.Generic;
using SignalLost.Audio;
using SignalLost.Combat;
using SignalLost.Effects;
using SignalLost.Player;
using SignalLost.UI;
using UnityEngine;
using UnityEngine.InputSystem;
using Random = UnityEngine.Random;

namespace SignalLost.Story
{
    /// <summary>
    /// "Fry-Up du Jour" (docs/desert-revamp.md, Act 1): Cavendish's breakfast, cooked in a physics pan over the camp fire,
    /// after Lawson's reference video. Simplified 11-28 (Lawson: "overly complex with too many different elements"):
    /// three eggs and two rashers of cactus bacon, no meters.
    /// <list type="bullet">
    /// <item><b>Tilt</b>: the mouse tilts the pan, and the food slides and rolls. Let go and it settles level.</item>
    /// <item><b>Toss</b>: a sharp upward flick of the mouse tosses what's in the pan; it comes down turned over.</item>
    /// <item><b>Bacon</b>: 1 drops the bacon in, whenever you like.</item>
    /// <item><b>Serve</b>: E, once the bacon is in.</item>
    /// </list>
    /// The side on the pan cooks. Each piece shows its own stage (<see cref="FoodItem"/>): its sides by colour, the whole
    /// by its shape. A piece scores a point done on both sides, half a point on one, none raw, burnt or dropped in the
    /// fire; out of ten. The story arms it (<see cref="Ready"/>) and listens for <see cref="Cooked"/>.
    /// </summary>
    public sealed class CookingStation : MonoBehaviour, IInteractable
    {
        public enum Phase { Idle, Cooking, Done }

        public const int Eggs = 3, Rashers = 2;

        [Tooltip("The pan, at rest over the fire: its handle points along -Z, toward the cook.")]
        [SerializeField] private Transform pan;
        [Tooltip("Hidden food to copy, each with a child model per stage (Raw, Half, Done, Burnt).")]
        [SerializeField] private GameObject eggTemplate, baconTemplate;
        [SerializeField, Min(10f)] private float servesItselfAfter = 90f;
        [Tooltip("Degrees of tilt per pixel of mouse movement.")]
        [SerializeField] private float tiltPerPixel = 0.09f;
        [SerializeField] private float maxTilt = 38f;
        [Tooltip("An upward mouse speed (pixels a second) past this tosses.")]
        [SerializeField] private float flickSpeed = 2200f;
        [Tooltip("The fastest the pan turns, degrees a second.")]
        [SerializeField] private float maxTurnSpeed = 200f;

        public bool Ready { get; set; }
        public bool Cooking => phase != Phase.Idle;
        public Phase Current => phase;
        /// <summary>The finished fry-up's score out of ten.</summary>
        public event Action<int> Cooked;
        public int LastScore { get; private set; }
        public IReadOnlyList<FoodItem> Items => items;
        public int Dropped { get; private set; }
        public bool BaconIn { get; private set; }
        public Rigidbody PanBody => panBody;

        public string Prompt => Ready && !Cooking ? "Cook the fry-up" : "";
        public bool CanInteract(PlayerInteractor player) => isActiveAndEnabled && Ready && !Cooking;

        private Phase phase;
        private readonly List<FoodItem> items = new List<FoodItem>();
        private Rigidbody panBody;
        private Collider floor;
        private Vector3 panRest;
        private Quaternion panRestRot;
        private float pitch, roll, tossTimer, clock;
        private bool serveNow, remindedBacon;
        private Behaviour[] frozen = Array.Empty<Behaviour>();
        private Transform eyes;
        private Vector3 eyesLocalPos;
        private Quaternion eyesLocalRot, bodyRot;
        private GameObject player;
        private SfxLoop sizzle;
        private Collider[] standCollider = Array.Empty<Collider>();
        private PhysicsMaterial foodSurface;
        private readonly List<(Light light, float intensity)> dimmed = new List<(Light, float)>();
        private readonly List<Behaviour> pausedFlicker = new List<Behaviour>();
        private readonly List<Renderer> hiddenFlames = new List<Renderer>();
        private string feedback = "";
        private float feedbackUntil;
        private Color feedbackColour = Color.white;

        public bool CanServe => phase == Phase.Cooking && BaconIn;

        public bool Interact(PlayerInteractor who)
        {
            if (!CanInteract(who)) return false;
            StartCoroutine(Cook(who.gameObject));
            return true;
        }

        private void Awake()
        {
            if (pan == null) return;
            panRest = pan.position;
            panRestRot = pan.rotation;
            BuildPanPhysics();
            standCollider = GetComponents<Collider>();
        }

        // A kinematic body for the pan: a flat floor and a ring of walls a little taller than the lip, so a good toss stays
        // in. Non-stick: food slides at a gentle tilt (PhysX patch friction holds small light pieces at ~0.3).
        private void BuildPanPhysics()
        {
            if (!pan.TryGetComponent(out panBody)) panBody = pan.gameObject.AddComponent<Rigidbody>();
            panBody.isKinematic = true;
            panBody.interpolation = RigidbodyInterpolation.Interpolate;
            panBody.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
            var surface = new PhysicsMaterial("Pan") { dynamicFriction = 0.06f, staticFriction = 0.08f, bounciness = 0.05f,
                frictionCombine = PhysicsMaterialCombine.Minimum, bounceCombine = PhysicsMaterialCombine.Minimum };
            var floorBox = new GameObject("Pan Floor").AddComponent<BoxCollider>();
            floorBox.transform.SetParent(pan, false);
            floorBox.transform.localPosition = new Vector3(0f, -0.02f, 0f);
            floorBox.size = new Vector3(0.48f, 0.04f, 0.48f);
            floorBox.sharedMaterial = surface;
            floor = floorBox;
            const int walls = 16;
            for (int i = 0; i < walls; i++)
            {
                float a = 360f * i / walls;
                var wall = new GameObject("Pan Wall").AddComponent<BoxCollider>();
                wall.transform.SetParent(pan, false);
                wall.transform.localRotation = Quaternion.Euler(0f, a, 0f) * Quaternion.Euler(-28f, 0f, 0f);
                wall.transform.localPosition = Quaternion.Euler(0f, a, 0f) * new Vector3(0f, 0.06f, 0.27f);
                wall.size = new Vector3(0.12f, 0.16f, 0.03f);
                wall.sharedMaterial = surface;
            }
            foodSurface = new PhysicsMaterial("Food") { dynamicFriction = 0.06f, staticFriction = 0.08f, bounciness = 0.05f,
                frictionCombine = PhysicsMaterialCombine.Minimum, bounceCombine = PhysicsMaterialCombine.Minimum };
        }

        /// <summary>Tests: cooks without anyone at the controls, scoring <paramref name="score"/>.</summary>
        public void CookForTests(int score)
        {
            LastScore = Mathf.Clamp(score, 1, 10);
            Ready = false;
            Cooked?.Invoke(LastScore);
        }

        // ---------------------------------------------------------------- the cook

        private IEnumerator Cook(GameObject who)
        {
            Begin(who);
            Freeze(true);
            DialogueUi.Instance.Subtitle("Cavendish", "Three eggs. Cook both sides: flick the pan up to flip them. Bacon whenever you like.", 5f);
            for (int i = 0; i < Eggs; i++)
            {
                yield return new WaitForSeconds(0.6f);
                CrackEgg(i);
            }
            while (phase == Phase.Cooking)
            {
                Tick(Time.deltaTime);
                ReadControls();
                if (serveNow || clock >= servesItselfAfter) break;
                yield return null;
            }
            Freeze(false);
            Finish();
        }

        /// <summary>Starts a cook (also used by tests, with no one frozen).</summary>
        public void Begin(GameObject who)
        {
            Ready = false;
            player = who;
            phase = Phase.Cooking;
            clock = 0f;
            Dropped = 0;
            BaconIn = serveNow = remindedBacon = false;
            pitch = roll = tossTimer = 0f;
            foreach (FoodItem f in items) if (f != null) Destroy(f.gameObject);
            items.Clear();
            foreach (Collider c in standCollider) c.enabled = false; // the stand's use box would get in the food's way
            DimFire(true);
            if (sizzle == null) sizzle = Sfx.AddLoop(gameObject, "fire_crackle", 0.5f, false, childName: "Sizzle");
            if (sizzle != null) sizzle.Level = 0f;
            Sfx.Play("ui_open", 0.8f);
        }

        private void Tick(float dt)
        {
            clock += dt;
            if (!BaconIn && !remindedBacon && clock > 15f)
            {
                remindedBacon = true;
                DialogueUi.Instance.Subtitle("Cavendish", "Don't forget the bacon! Press 1.", 3f);
            }
            int sizzling = 0;
            foreach (FoodItem f in items)
            {
                if (f == null || f.Dropped) continue;
                f.Cook(dt);
                if (f.OnPan) sizzling++;
            }
            if (sizzle != null) sizzle.Level = Mathf.Clamp01(sizzling / 4f);
            CheckDropped();
        }

        /// <summary>Ends the cook and scores it (also used by tests).</summary>
        public void Finish()
        {
            phase = Phase.Done;
            foreach (FoodItem f in items)
                if (f != null && f.Body != null) f.Body.isKinematic = true;
            if (sizzle != null) sizzle.Level = 0f;
            LastScore = Score();
            Sfx.Play("quest_chime", 0.7f);
            if (panBody != null) { panBody.position = panRest; panBody.rotation = panRestRot; }
            pan.SetPositionAndRotation(panRest, panRestRot);
            foreach (Collider c in standCollider) c.enabled = true;
            DimFire(false);
            phase = Phase.Idle;
            Cooked?.Invoke(LastScore);
        }

        // The camp fire's glow light hangs 0.6 m over the logs, right where the pan is, and its flames (additive particles)
        // rise through the pan: together they washed the food's colours out (a burnt side read as white). So while cooking
        // the fire burns down to coals: the flame particles near the pan are hidden, and nearby lights (their flicker
        // paused, since it rewrites the brightness every frame) burn at a fifth.
        private void DimFire(bool on)
        {
            if (on)
            {
                dimmed.Clear();
                pausedFlicker.Clear();
                hiddenFlames.Clear();
                foreach (Light l in FindObjectsByType<Light>(FindObjectsSortMode.None))
                {
                    if (l.type == LightType.Directional || Vector3.Distance(l.transform.position, panRest) > 2.5f) continue;
                    foreach (Behaviour flicker in l.GetComponents<FlickerLight>())
                        if (flicker.enabled) { flicker.enabled = false; pausedFlicker.Add(flicker); }
                    dimmed.Add((l, l.intensity));
                    l.intensity *= 0.2f;
                }
                foreach (ParticleSystemRenderer r in FindObjectsByType<ParticleSystemRenderer>(FindObjectsSortMode.None))
                {
                    if (!r.enabled || r.transform.IsChildOf(transform)) continue;
                    Vector3 d = r.transform.position - panRest;
                    if (new Vector2(d.x, d.z).magnitude > 1.2f || d.y > 0.5f) continue;
                    r.enabled = false;
                    hiddenFlames.Add(r);
                }
            }
            else
            {
                foreach ((Light l, float intensity) in dimmed) if (l != null) l.intensity = intensity;
                foreach (Behaviour flicker in pausedFlicker) if (flicker != null) flicker.enabled = true;
                foreach (Renderer r in hiddenFlames) if (r != null) r.enabled = true;
                dimmed.Clear();
                pausedFlicker.Clear();
                hiddenFlames.Clear();
            }
        }

        /// <summary>Drops the two rashers in (once).</summary>
        public bool AddBacon()
        {
            if (phase != Phase.Cooking || BaconIn) return false;
            BaconIn = true;
            Drop(baconTemplate, FoodItem.Kind.Bacon, new Vector3(-0.08f, 0f, -0.1f), 25f);
            Drop(baconTemplate, FoodItem.Kind.Bacon, new Vector3(0.09f, 0f, -0.06f), -15f);
            Sfx.Play("mud_splat", 0.5f, 1.3f);
            Say("Bacon in!", Good);
            return true;
        }

        private void CrackEgg(int i)
        {
            Vector2 spot = new Vector2(Mathf.Cos(i * 2.1f + 0.4f), Mathf.Sin(i * 2.1f + 0.4f)) * 0.11f;
            Drop(eggTemplate, FoodItem.Kind.Egg, new Vector3(spot.x, 0f, spot.y), Random.Range(0f, 360f));
            Sfx.Play("mud_splat", 0.5f, 1.6f);
        }

        private void Drop(GameObject template, FoodItem.Kind kind, Vector3 local, float yaw)
        {
            if (template == null || pan == null) return;
            Vector3 at = pan.TransformPoint(local + Vector3.up * 0.09f);
            GameObject piece = Instantiate(template, at, pan.rotation * Quaternion.Euler(0f, yaw, 0f), transform);
            piece.name = template.name;
            piece.SetActive(true);
            var body = piece.AddComponent<Rigidbody>();
            body.mass = kind == FoodItem.Kind.Egg ? 0.06f : 0.05f;
            body.linearDamping = 0.2f;
            body.angularDamping = 0.6f;
            body.interpolation = RigidbodyInterpolation.Interpolate;
            body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            body.sleepThreshold = 0f; // a slowly tilting pan doesn't wake sleeping food: keep these few pieces awake
            var box = piece.AddComponent<BoxCollider>();
            box.center = new Vector3(0f, 0.008f, 0f);
            box.size = kind == FoodItem.Kind.Egg ? new Vector3(0.13f, 0.016f, 0.13f) : new Vector3(0.19f, 0.016f, 0.044f);
            box.sharedMaterial = foodSurface;
            var food = piece.AddComponent<FoodItem>();
            food.Init(kind, pan, floor);
            items.Add(food);
        }

        // ---------------------------------------------------------------- the pan

        private void ReadControls()
        {
            Mouse mouse = Mouse.current;
            Keyboard k = Keyboard.current;
            Vector2 delta = mouse != null ? mouse.delta.ReadValue() : Vector2.zero;
            float dt = Mathf.Max(Time.deltaTime, 0.0001f);
            if (delta.y / dt > flickSpeed && tossTimer <= 0f) Toss();
            else
            {
                pitch = Mathf.Clamp(pitch - delta.y * tiltPerPixel, -maxTilt, maxTilt);
                roll = Mathf.Clamp(roll - delta.x * tiltPerPixel, -maxTilt, maxTilt);
            }
            // Let go and the pan drifts back level.
            float settle = 1f - Mathf.Exp(-1.6f * dt);
            pitch = Mathf.Lerp(pitch, 0f, settle);
            roll = Mathf.Lerp(roll, 0f, settle);
            if (k != null)
            {
                if (k.digit1Key.wasPressedThisFrame) AddBacon();
                if (k.eKey.wasPressedThisFrame)
                {
                    if (CanServe) serveNow = true;
                    else Say("Bacon first! Press 1.", Bad);
                }
            }
        }

        /// <summary>Tilts the pan by degrees (tests drive it this way).</summary>
        public void TiltForTests(float pitchDegrees, float rollDegrees)
        {
            pitch = Mathf.Clamp(pitchDegrees, -maxTilt, maxTilt);
            roll = Mathf.Clamp(rollDegrees, -maxTilt, maxTilt);
        }

        /// <summary>Tests: starts a cook with no one at the pan (nobody frozen) and cracks the eggs in.</summary>
        public void BeginForTests()
        {
            Begin(null);
            for (int i = 0; i < Eggs; i++) CrackEgg(i);
            StartCoroutine(TestLoop());
        }

        private IEnumerator TestLoop()
        {
            while (phase == Phase.Cooking)
            {
                Tick(Time.deltaTime);
                yield return null;
            }
        }

        /// <summary>A flick of the wrist: everything resting in the pan goes up, turning over toward the cook.</summary>
        public void Toss()
        {
            tossTimer = 0.45f;
            Sfx.Play("chain_swish", 0.5f, 1.4f);
            foreach (FoodItem f in items)
            {
                if (f == null || f.Body == null || f.Dropped || !f.OnPan) continue;
                // Up and a touch back toward the middle, spinning about the pan's left-right axis: about half a turn in the air.
                Vector3 toMiddle = Vector3.ProjectOnPlane(pan.position - f.transform.position, Vector3.up) * 1.2f;
                f.Body.linearVelocity = Vector3.up * 2.4f + toMiddle;
                f.Body.angularVelocity = pan.right * (Mathf.PI / 0.5f) + Random.insideUnitSphere * 0.4f;
            }
        }

        private void FixedUpdate()
        {
            if (panBody == null || phase != Phase.Cooking) return;
            tossTimer = Mathf.Max(0f, tossTimer - Time.fixedDeltaTime);
            // The toss's little jump: up and back in 0.2 s.
            float hop = tossTimer > 0.25f ? Mathf.Sin((0.45f - tossTimer) / 0.2f * Mathf.PI) * 0.05f : 0f;
            // The wrist turns the pan quickly but not instantly: a snap of the floor would fling the food.
            Quaternion tilt = Quaternion.RotateTowards(panBody.rotation, panRestRot * Quaternion.Euler(pitch, 0f, roll), maxTurnSpeed * Time.fixedDeltaTime);
            panBody.MovePosition(panRest + Vector3.up * hop);
            panBody.MoveRotation(tilt);
        }

        private void CheckDropped()
        {
            foreach (FoodItem f in items)
            {
                if (f == null || f.Dropped) continue;
                Vector3 d = f.transform.position - panRest;
                if (d.y < -0.3f || new Vector2(d.x, d.z).magnitude > 0.6f)
                {
                    f.Dropped = true;
                    Dropped++;
                    ParticleBurst.Spawn(ParticleBurst.Kind.Smoke, f.transform.position, Vector3.up, 12, 0.2f, 1.5f, 40f);
                    Sfx.Play("electric_sizzle", 0.5f, 0.9f);
                    Say("Into the fire!", Bad);
                    DialogueUi.Instance.Subtitle("Cavendish", f.FoodKind == FoodItem.Kind.Egg ? "Not the EGG!" : "The fire's eating better than I am.", 2.5f);
                    f.gameObject.SetActive(false);
                }
            }
        }

        /// <summary>Out of ten: a point a piece done on both sides, half a point on one (never below 1).</summary>
        public int Score()
        {
            float points = 0f;
            foreach (FoodItem f in items) if (f != null) points += f.Points;
            return Mathf.Clamp(Mathf.RoundToInt(10f * points / (Eggs + Rashers)), 1, 10);
        }

        // ---------------------------------------------------------------- the view

        private void Freeze(bool on)
        {
            if (on)
            {
                if (player == null) return;
                frozen = new Behaviour[] { player.GetComponent<FirstPersonController>(), player.GetComponent<MiningLaser>(), player.GetComponent<PlayerInteractor>() };
                foreach (Behaviour b in frozen) if (b != null) b.enabled = false;
                // The controller frees the cursor when disabled; keep it captured so the mouse moves the pan, not a pointer.
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
                Camera cam = player.GetComponentInChildren<Camera>();
                eyes = cam != null ? cam.transform : null;
                bodyRot = player.transform.rotation;
                if (eyes != null)
                {
                    eyesLocalPos = eyes.localPosition;
                    eyesLocalRot = eyes.localRotation;
                    // Over the handle, looking down into the pan, as in the reference video.
                    Vector3 from = panRest - Flat(pan.forward) * 0.62f + Vector3.up * 0.62f;
                    eyes.SetPositionAndRotation(from, Quaternion.LookRotation(panRest + Flat(pan.forward) * 0.04f - from, Vector3.up));
                }
            }
            else
            {
                // Re-enabling the controller captures the cursor again; it isn't touched here.
                foreach (Behaviour b in frozen) if (b != null) b.enabled = true;
                frozen = Array.Empty<Behaviour>();
                if (eyes != null)
                {
                    eyes.localPosition = eyesLocalPos;
                    eyes.localRotation = eyesLocalRot;
                }
                if (player != null) player.transform.rotation = bodyRot;
            }
        }

        private static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z).normalized;

        private static readonly Color Good = new Color(0.6f, 1f, 0.6f), Bad = new Color(1f, 0.5f, 0.45f);

        private void Say(string text, Color colour)
        {
            feedback = text;
            feedbackColour = colour;
            feedbackUntil = Time.time + 1.4f;
        }

        private GUIStyle line, big;

        // Just the controls along the bottom: the food itself shows how it's doing.
        private void OnGUI()
        {
            if (phase != Phase.Cooking) return;
            float s = Screen.height / 1080f;
            if (line == null)
            {
                line = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, richText = true };
                big = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
            }
            line.fontSize = Mathf.RoundToInt(22 * s);
            big.fontSize = Mathf.RoundToInt(30 * s);
            var strip = new Rect(Screen.width * 0.5f - 430f * s, Screen.height - 80f * s, 860f * s, 50f * s);
            Color before = GUI.color;
            GUI.color = new Color(0.12f, 0.08f, 0.05f, 0.75f);
            GUI.DrawTexture(strip, Texture2D.whiteTexture);
            GUI.color = before;
            string bacon = BaconIn ? "" : "   <b>1</b> add the bacon";
            string serve = CanServe ? "   <b>E</b> serve" : "";
            GUI.Label(strip, $"<b>Mouse</b> tilt the pan   <b>Flick up</b> toss and flip{bacon}{serve}", line);
            if (Time.time < feedbackUntil)
            {
                GUI.color = feedbackColour;
                GUI.Label(new Rect(strip.x, strip.y - 50f * s, strip.width, 44f * s), feedback, big);
                GUI.color = before;
            }
        }
    }
}
