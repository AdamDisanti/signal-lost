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
    /// after Lawson's reference video. Simplified 11-28, and 12-06 to one big egg (Lawson: no bacon, "only cook the egg";
    /// a longer cook with an obvious doneness; a pan that is easier to hold, so the challenge is the cooking, not keeping
    /// the egg in; and it may only leave the pan over the rim). 12-07 (Lawson: "far too easy now ... cooking all 3 eggs at
    /// once and make it possible to drop them", keeping the flip on a flick of the mouse): all three eggs go in together,
    /// the pan tilts far enough to tip them out, its rim is rounded over (no invisible guard any more), and the flip is a
    /// flick of the mouse, so a wild flick or a toss with the pan tipped can throw an egg clean out.
    /// <list type="bullet">
    /// <item><b>Tilt</b>: the mouse tilts the pan and the eggs slide. Let go and it settles level.</item>
    /// <item><b>Flip</b>: flick the mouse up (or Space) to toss the eggs; they come down turned over. The harder the
    /// flick, the higher they go, and a toss goes the way the pan is tipped.</item>
    /// <item><b>Serve</b>: E, whenever you like. It serves itself after <see cref="servesItselfAfter"/> seconds.</item>
    /// </list>
    /// The side on the pan cooks, about 10 s to set (<see cref="FoodItem"/>): each egg shades as it cooks, and a pair of
    /// bars per egg on the HUD shows each side's doneness against the perfect band. Scored out of ten from all three eggs'
    /// doneness; a dropped egg stops cooking and Cavendish still eats it, sand and all, for a third of its worth. The story
    /// arms it (<see cref="Ready"/>), listens for <see cref="Cooked"/> and pays by the score.
    /// </summary>
    public sealed class CookingStation : MonoBehaviour, IInteractable
    {
        public enum Phase { Idle, Cooking, Done }

        public const int Eggs = 3;
        /// <summary>The eggs are Briarwing's: bigger than a hen's (12-07: smaller than the old single egg, so three fit).</summary>
        public const float EggScale = 1.12f;

        [Tooltip("The pan, at rest over the fire: its handle points along -Z, toward the cook.")]
        [SerializeField] private Transform pan;
        [Tooltip("Hidden food to copy, each with a child model per stage (Raw, Half, Done, Burnt).")]
        [SerializeField] private GameObject eggTemplate;
        [SerializeField, Min(10f)] private float servesItselfAfter = 150f;
        [Tooltip("Degrees of tilt per pixel of mouse movement.")]
        [SerializeField] private float tiltPerPixel = 0.035f;
        [Tooltip("12-07: past the wall's 39 degrees, so a hard tilt tips the eggs out over the low side.")]
        [SerializeField] private float maxTilt = 44f;
        [Tooltip("An upward mouse flick at least this fast (pixels a second) tosses the eggs.")]
        [SerializeField] private float flickSpeed = 1800f;
        [Tooltip("The fastest the pan turns, degrees a second.")]
        [SerializeField] private float maxTurnSpeed = 90f;

        public bool Ready { get; set; }
        public bool Cooking => phase != Phase.Idle;
        public Phase Current => phase;
        /// <summary>The finished fry-up's score out of ten.</summary>
        public event Action<int> Cooked;
        public int LastScore { get; private set; }
        public IReadOnlyList<FoodItem> Items => items;
        public int Dropped { get; private set; }
        public Rigidbody PanBody => panBody;

        public string Prompt => Ready && !Cooking ? "Cook the fry-up" : "";
        public bool CanInteract(PlayerInteractor player) => isActiveAndEnabled && Ready && !Cooking;

        private Phase phase;
        private readonly List<FoodItem> items = new List<FoodItem>();
        private Rigidbody panBody;
        private Collider floor;
        private Vector3 panRest;
        private Quaternion panRestRot;
        private float pitch, roll, tossTimer, clock, aimPitch, aimRoll;
        private bool serveNow, remindedFlip;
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

        public bool CanServe => phase == Phase.Cooking;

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

        // A kinematic body for the pan, shaped like the model (tools/blender/desert_fryup.py): a round floor 0.21 m in radius,
        // a ring of panels following the curve up to the lip (0.29 m out, 7 cm up), then the lip rolled over: a short flat
        // top and a face curving down and out, so an egg pushed up the wall slides off over a round edge instead of
        // catching on a corner (12-07; the invisible guard that kept every toss in is gone). Every piece overlaps its
        // neighbours and the floor (12-06: gaps let eggs slip through): an egg can only leave over the top. Non-stick, but
        // not glassy: the eggs slide at a fair tilt, not at a twitch.
        private void BuildPanPhysics()
        {
            if (!pan.TryGetComponent(out panBody)) panBody = pan.gameObject.AddComponent<Rigidbody>();
            panBody.isKinematic = true;
            panBody.interpolation = RigidbodyInterpolation.Interpolate;
            panBody.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
            var surface = new PhysicsMaterial("Pan") { dynamicFriction = 0.12f, staticFriction = 0.16f, bounciness = 0.02f,
                frictionCombine = PhysicsMaterialCombine.Minimum, bounceCombine = PhysicsMaterialCombine.Minimum };
            var floorObject = new GameObject("Pan Floor");
            floorObject.transform.SetParent(pan, false);
            var disc = floorObject.AddComponent<MeshCollider>();
            disc.sharedMesh = Disc(0.215f, 0.04f, 24);
            disc.convex = true;
            disc.sharedMaterial = surface;
            floor = disc;
            const int segments = 24;
            // The curve: from under the floor's edge (r 0.19) up to the lip (r 0.295, 7.5 cm up), about 39 degrees.
            Vector2 low = new Vector2(0.19f, -0.012f), high = new Vector2(0.295f, 0.075f);
            float slope = Mathf.Atan2(high.y - low.y, high.x - low.x) * Mathf.Rad2Deg, length = Vector2.Distance(low, high);
            Vector2 mid = (low + high) * 0.5f;
            for (int i = 0; i < segments; i++)
            {
                Quaternion yaw = Quaternion.Euler(0f, 360f * i / segments, 0f);
                var wall = new GameObject("Pan Wall").AddComponent<BoxCollider>();
                wall.transform.SetParent(pan, false);
                wall.transform.localRotation = yaw * Quaternion.Euler(-slope, 0f, 0f);
                // Sunk half its thickness below the curve, so its top face is the pan's surface.
                wall.transform.localPosition = yaw * new Vector3(0f, mid.y, mid.x) + wall.transform.localRotation * new Vector3(0f, -0.012f, 0f);
                wall.size = new Vector3(0.095f, 0.024f, length + 0.02f);
                wall.sharedMaterial = surface;
                // The rolled lip: a flat top, then a face sloping down and out (the rounded edge, in two facets).
                foreach ((float angle, float r, float y) in new[] { (0f, 0.302f, 0.075f), (35f, 0.318f, 0.068f) })
                {
                    var lip = new GameObject("Pan Lip").AddComponent<BoxCollider>();
                    lip.transform.SetParent(pan, false);
                    lip.transform.localRotation = yaw * Quaternion.Euler(angle, 0f, 0f);
                    lip.transform.localPosition = yaw * new Vector3(0f, y, r) + lip.transform.localRotation * new Vector3(0f, -0.012f, 0f);
                    lip.size = new Vector3(0.095f, 0.024f, 0.026f);
                    lip.sharedMaterial = surface;
                }
            }
            foodSurface = new PhysicsMaterial("Egg") { dynamicFriction = 0.12f, staticFriction = 0.16f, bounciness = 0f,
                frictionCombine = PhysicsMaterialCombine.Minimum, bounceCombine = PhysicsMaterialCombine.Minimum };
        }

        // A flat many-sided prism, its top face at y = 0: the pan's round floor.
        private static Mesh Disc(float radius, float thickness, int sides)
        {
            var vertices = new Vector3[sides * 2];
            var triangles = new List<int>();
            for (int i = 0; i < sides; i++)
            {
                float a = i * Mathf.PI * 2f / sides;
                var p = new Vector3(Mathf.Cos(a) * radius, 0f, Mathf.Sin(a) * radius);
                vertices[i] = p;
                vertices[i + sides] = p + Vector3.down * thickness;
            }
            for (int i = 1; i < sides - 1; i++)
            {
                triangles.AddRange(new[] { 0, i + 1, i });
                triangles.AddRange(new[] { sides, sides + i, sides + i + 1 });
            }
            for (int i = 0; i < sides; i++)
            {
                int j = (i + 1) % sides;
                triangles.AddRange(new[] { i, j, sides + j, i, sides + j, sides + i });
            }
            var mesh = new Mesh { name = "Pan Floor", vertices = vertices, triangles = triangles.ToArray() };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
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
            DialogueUi.Instance.Subtitle("Cavendish", "All three at once, chef! Flick the mouse up to flip them. Golden, not black, and keep them IN the pan!", 5f);
            for (int i = 0; i < Eggs; i++)
            {
                yield return new WaitForSeconds(0.45f);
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
            serveNow = remindedFlip = false;
            pitch = roll = aimPitch = aimRoll = tossTimer = 0f;
            lastFlick = -1f;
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
            foreach (FoodItem f in items)
                if (f != null && !f.Dropped && !remindedFlip && f.Sides[f.DownSide()] >= FoodItem.DoneAt && f.Sides[1 - f.DownSide()] < FoodItem.DoneAt * 0.5f)
                {
                    remindedFlip = true;
                    DialogueUi.Instance.Subtitle("Cavendish", "That side's set! Flip before it browns. Flick the mouse up!", 3f);
                }
            int sizzling = 0;
            foreach (FoodItem f in items)
            {
                if (f == null || f.Dropped) continue;
                f.Cook(dt);
                if (f.OnPan) sizzling++;
            }
            if (sizzle != null) sizzle.Level = Mathf.Clamp01(sizzling * 0.8f);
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

        // The three go in round the middle, a third of a turn apart.
        private void CrackEgg(int i)
        {
            float a = (i * 120f + 30f) * Mathf.Deg2Rad;
            Drop(eggTemplate, FoodItem.Kind.Egg, new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * 0.115f, Random.Range(0f, 360f));
            Sfx.Play("mud_splat", 0.6f, 1.4f);
        }

        private void Drop(GameObject template, FoodItem.Kind kind, Vector3 local, float yaw)
        {
            if (template == null || pan == null) return;
            Vector3 at = pan.TransformPoint(local + Vector3.up * 0.09f);
            GameObject piece = Instantiate(template, at, pan.rotation * Quaternion.Euler(0f, yaw, 0f), transform);
            piece.name = template.name;
            piece.transform.localScale = Vector3.Scale(template.transform.localScale, Vector3.one * EggScale);
            piece.SetActive(true);
            var body = piece.AddComponent<Rigidbody>();
            body.mass = 0.12f;
            body.linearDamping = 0.35f;
            body.angularDamping = 0.8f;
            body.interpolation = RigidbodyInterpolation.Interpolate;
            body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            body.sleepThreshold = 0f; // a slowly tilting pan doesn't wake sleeping food: keep these few pieces awake
            var box = piece.AddComponent<BoxCollider>();
            // In the piece's own (scaled) space: a slab about 19 cm across and 3 cm thick.
            box.center = new Vector3(0f, 0.01f, 0f);
            box.size = new Vector3(0.13f, 0.02f, 0.13f);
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
            // 12-06 (Lawson: the pan was too twitchy): a third of the old tilt per pixel, a smaller limit, and the pan
            // eases toward where the mouse puts it rather than snapping. Flipping is a key, not a flick, so a quick move
            // of the mouse no longer throws the egg.
            aimPitch = Mathf.Clamp(aimPitch - delta.y * tiltPerPixel, -maxTilt, maxTilt);
            aimRoll = Mathf.Clamp(aimRoll - delta.x * tiltPerPixel, -maxTilt, maxTilt);
            float settle = 1f - Mathf.Exp(-1.2f * dt); // let go and it drifts back level
            aimPitch = Mathf.Lerp(aimPitch, 0f, settle);
            aimRoll = Mathf.Lerp(aimRoll, 0f, settle);
            float ease = 1f - Mathf.Exp(-8f * dt);
            pitch = Mathf.Lerp(pitch, aimPitch, ease);
            roll = Mathf.Lerp(roll, aimRoll, ease);
            // The flip (12-07: back on a flick of the mouse, Lawson's "flipping mechanic with the flicking of the mouse"):
            // a fast upward flick tosses, harder flicks higher. Space still works, at a medium toss.
            float upSpeed = delta.y / dt;
            if (upSpeed > flickSpeed && delta.y > 12f && Time.time - lastFlick > 0.35f && tossTimer <= 0f)
            {
                lastFlick = Time.time;
                Toss(Mathf.Clamp(upSpeed / (flickSpeed * 1.6f), 0.75f, 1.7f));
            }
            else if (k != null && k.spaceKey.wasPressedThisFrame && tossTimer <= 0f) Toss(1f);
            if (k != null && k.eKey.wasPressedThisFrame && CanServe) serveNow = true;
        }

        /// <summary>Tilts the pan by degrees (tests drive it this way).</summary>
        public void TiltForTests(float pitchDegrees, float rollDegrees)
        {
            pitch = aimPitch = Mathf.Clamp(pitchDegrees, -maxTilt, maxTilt);
            roll = aimRoll = Mathf.Clamp(rollDegrees, -maxTilt, maxTilt);
        }

        /// <summary>Tests: starts a cook with no one at the pan (nobody frozen) and cracks the egg in.</summary>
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

        private float lastFlick;

        /// <summary>
        /// A flick of the wrist: every egg resting in the pan goes up, turning over toward the cook. <paramref name="power"/>
        /// 1 is a clean toss; harder ones go higher and drift further. The toss leaves along the pan's own up, so with the
        /// pan tipped the eggs fly off that way (12-07: tossing with the pan tilted is how eggs end up in the fire).
        /// </summary>
        public void Toss(float power = 1f)
        {
            tossTimer = 0.7f;
            Sfx.Play("chain_swish", 0.5f, 1.2f + 0.2f * power);
            foreach (FoodItem f in items)
            {
                if (f == null || f.Body == null || f.Dropped || !f.OnPan) continue;
                // Up and a touch back toward the middle, spinning about the pan's left-right axis: about half a turn in
                // the air at power 1, a bit more on a hard flick (so an over-eager flick can land it the wrong way up).
                Vector3 toMiddle = Vector3.ProjectOnPlane(pan.position - f.transform.position, Vector3.up) * 1.2f;
                Vector3 up = Vector3.SlerpUnclamped(Vector3.up, pan.up, 1.4f); // a little past the pan's own tilt
                f.Body.linearVelocity = up * (2.4f * Mathf.Sqrt(power)) + toMiddle + Random.insideUnitSphere * 0.12f * (power - 0.7f);
                f.Body.angularVelocity = pan.right * (Mathf.PI / 0.5f) * Mathf.Lerp(1f, 1.25f, power - 1f) + Random.insideUnitSphere * 0.4f * power;
            }
        }

        private void FixedUpdate()
        {
            if (panBody == null || phase != Phase.Cooking) return;
            tossTimer = Mathf.Max(0f, tossTimer - Time.fixedDeltaTime);
            // The toss's little jump: up and back in 0.2 s.
            float hop = tossTimer > 0.5f ? Mathf.Sin((0.7f - tossTimer) / 0.2f * Mathf.PI) * 0.05f : 0f;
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
                    Say($"Egg dropped! ({Dropped} / {Eggs})", Bad);
                    DialogueUi.Instance.Subtitle("Cavendish", Dropped == 1
                        ? "My EGG! ...Leave it. I'll still eat it. Five-second rule. Capybara rules are longer."
                        : "Another one! Fine. Extra crunchy. Keep the rest IN the pan!", 3f);
                    f.gameObject.SetActive(false);
                }
            }
        }

        /// <summary>Out of ten, from how well each egg is done (<see cref="FoodItem.Points"/>; dropped ones count a third); never below 1.</summary>
        public int Score()
        {
            float points = 0f;
            foreach (FoodItem f in items) if (f != null) points += f.Points;
            return Mathf.Clamp(Mathf.RoundToInt(10f * points / Eggs), 1, 10);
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

        private static readonly Color Bad = new Color(1f, 0.5f, 0.45f);

        private void Say(string text, Color colour)
        {
            feedback = text;
            feedbackColour = colour;
            feedbackUntil = Time.time + 1.4f;
        }

        private GUIStyle line, big;

        // The controls along the bottom, and above them a doneness bar for each side of the egg (12-06, Lawson: "the cooked
        // level of the egg be more obvious"): raw grey to set, a green PERFECT band, browning amber, burnt red, a marker
        // at the side's heat, the side in the pan flagged as cooking, and a word for each.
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
            int left = Mathf.Max(0, Mathf.CeilToInt(servesItselfAfter - clock));
            GUI.Label(strip, $"<b>Mouse</b> tilt   <b>Flick up</b> flip   <b>E</b> serve   ({left / 60}:{left % 60:00} left)", line);
            // A pair of bars per egg, the first egg at the top (12-07: three eggs).
            float rowH = 30f * s, top = strip.y - 12f * s - rowH * 2f * Eggs - 10f * s * (Eggs - 1);
            for (int i = 0; i < items.Count; i++)
            {
                FoodItem egg = items[i];
                if (egg == null) continue;
                float y = top + i * (rowH * 2f + 10f * s);
                var r = new Rect(strip.x + 40f * s, y, strip.width - 80f * s, rowH);
                if (egg.Dropped)
                {
                    GUI.color = new Color(0.12f, 0.08f, 0.05f, 0.8f);
                    GUI.DrawTexture(new Rect(r.x - 8f * s, r.y, r.width + 16f * s, rowH * 2f), Texture2D.whiteTexture);
                    GUI.color = before;
                    GUI.Label(new Rect(r.x, r.y, r.width, rowH * 2f), $"<b>Egg {i + 1}</b>: <color=#FF8A70>DROPPED</color>  (he'll still eat it...)", line);
                    continue;
                }
                int down = egg.DownSide();
                DonenessBar(egg, i, 0, down == 0, r, s);
                DonenessBar(egg, i, 1, down == 1, new Rect(r.x, r.y + rowH, r.width, rowH), s);
            }
            if (Time.time < feedbackUntil)
            {
                GUI.color = feedbackColour;
                GUI.Label(new Rect(strip.x, top - 52f * s, strip.width, 44f * s), feedback, big);
                GUI.color = before;
            }
        }

        private const float BarMax = 2f;
        private static readonly Color PerfectBand = new Color(0.35f, 0.95f, 0.4f), BrownBand = new Color(0.95f, 0.6f, 0.2f), BurntBand = new Color(0.85f, 0.18f, 0.12f);
        private GUIStyle barLabel;

        private void DonenessBar(FoodItem egg, int index, int side, bool cooking, Rect r, float s)
        {
            if (barLabel == null) barLabel = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleLeft, richText = true, fontStyle = FontStyle.Bold };
            barLabel.fontSize = Mathf.RoundToInt(16 * s);
            Color before = GUI.color;
            var label = new Rect(r.x, r.y, 230f * s, r.height);
            var bar = new Rect(r.x + 235f * s, r.y + r.height * 0.2f, r.width - 235f * s, r.height * 0.6f);
            GUI.color = new Color(0.12f, 0.08f, 0.05f, 0.8f);
            GUI.DrawTexture(new Rect(r.x - 8f * s, r.y, r.width + 16f * s, r.height), Texture2D.whiteTexture);
            // The bands: raw (shading to set), perfect, browning, burnt.
            float X(float heat) => bar.x + bar.width * Mathf.Clamp01(heat / BarMax);
            const int steps = 12;
            for (int i = 0; i < steps; i++)
            {
                float a = FoodItem.DoneAt * i / steps, b = FoodItem.DoneAt * (i + 1) / steps;
                GUI.color = FoodItem.ColourAt(side, (a + b) * 0.5f) * 0.85f;
                GUI.DrawTexture(new Rect(X(a), bar.y, X(b) - X(a) + 1f, bar.height), Texture2D.whiteTexture);
            }
            GUI.color = PerfectBand;
            GUI.DrawTexture(new Rect(X(FoodItem.DoneAt), bar.y, X(FoodItem.PerfectUntil) - X(FoodItem.DoneAt), bar.height), Texture2D.whiteTexture);
            GUI.color = BrownBand;
            GUI.DrawTexture(new Rect(X(FoodItem.PerfectUntil), bar.y, X(FoodItem.BurntAt) - X(FoodItem.PerfectUntil), bar.height), Texture2D.whiteTexture);
            GUI.color = BurntBand;
            GUI.DrawTexture(new Rect(X(FoodItem.BurntAt), bar.y, X(BarMax) - X(FoodItem.BurntAt), bar.height), Texture2D.whiteTexture);
            // The marker: a white needle at the side's heat, pulsing while that side is in the pan.
            float heat = egg.Sides[side];
            float pulse = cooking ? 0.75f + 0.25f * Mathf.Sin(Time.time * 8f) : 0.6f;
            GUI.color = new Color(1f, 1f, 1f, pulse);
            GUI.DrawTexture(new Rect(X(heat) - 3f * s, r.y + 2f * s, 6f * s, r.height - 4f * s), Texture2D.whiteTexture);
            string state = egg.Describe(side);
            string hex = state == "PERFECT" ? "#7CFF83" : state == "Browning" ? "#FFB347" : state == "BURNT" ? "#FF5A45" : "#E8E2D6";
            string name = $"Egg {index + 1} " + (side == 0 ? "bottom" : "yolk");
            GUI.color = before;
            GUI.Label(label, $"{(cooking ? "<color=#FFB347>▼</color> " : "   ")}{name}: <color={hex}>{state}</color>", barLabel);
        }
    }
}
