using System;
using System.Collections;
using System.Collections.Generic;
using SignalLost.Audio;
using SignalLost.Effects;
using SignalLost.Enemies.Desert;
using SignalLost.Player;
using SignalLost.Scanner;
using SignalLost.UI;
using UnityEngine;
using UnityEngine.InputSystem;

namespace SignalLost.Story
{
    /// <summary>
    /// The gauss forge of the Crystal Caves' Knuckle Down quest, with its focus-ring mini-game (after the Quidditch focus
    /// challenge in Hogwarts Mystery; docs/caves-knuckle-quest.md). Once the story has it <see cref="Armed"/> and
    /// <see cref="Ready"/> (the three parts gathered), E lends the <see cref="ForgeHammer"/>, holds the player at the anvil
    /// and runs an attempt: six targets, one at a time, two over each of three knuckle areas, never the same area twice in
    /// a row. Each target is two dashed circles with a solid ring that closes onto the inner one and opens out again, over
    /// and over. The player moves the dot (it follows the cursor) onto the target and clicks (since 12-07; it was a push
    /// into the dashed circles): the ring's size at the click is the grade (between the dashed circles a Perfect, the
    /// ring shown green, a little wider a Great, wider still a Good), and the hammer comes down. A cue under the target
    /// says what to press. The grades fill the heat bar (25 %, 20 %, 15 %); 10 s without a strike is a miss. A full bar forges the knuckles (<see cref="Done"/>). Short of it, the heat is gone: the
    /// bellows (<see cref="ForgeBellows"/>, E) heat the blank again for a new attempt.
    /// </summary>
    public sealed class ForgeBench : MonoBehaviour, IInteractable, ForgeHammer.ITarget
    {
        public enum Phase { Idle, Countdown, Circle, Result, Done }
        public enum Grade { Miss, Good, Great, Perfect }

        [SerializeField] private ForgeHammer hammer;
        [Tooltip("The blank on the anvil: shown once the forge is worked, glowing while hot.")]
        [SerializeField] private Renderer blank;
        [Tooltip("The finished knuckles on the bench beside the anvil: shown once forged, until the player takes them (E).")]
        [SerializeField] private GameObject knuckles;
        [Tooltip("Where the player stands for an attempt, facing the anvil (the close-up).")]
        [SerializeField] private Transform stand;
        [SerializeField, Min(1)] private int circles = 6;
        [Tooltip("Seconds each circle has before it counts as a miss.")]
        [SerializeField, Min(1f)] private float circleTime = 10f;
        [Tooltip("Seconds the ring takes to close from its widest to the inner dashed circle (and as long to open again).")]
        [SerializeField, Min(0.3f)] private float shrinkTime = 1.6f;
        [Tooltip("Sizes in pixels on a 1080p screen (scaled with the screen's height): the ring at its widest, the two " +
                 "dashed circles (the ring between them is a Perfect), the ring's widest for a Great, and the dot.")]
        [SerializeField] private float startRadius = 150f, dashOuter = 70f, dashInner = 50f, greatRadius = 100f, markerRadius = 20f;
        [Tooltip("How far a circle may sit from its area's middle, in 1080p pixels.")]
        [SerializeField] private float jitter = 40f;
        [Tooltip("How fast the marker catches up with the cursor (per second).")]
        [SerializeField] private float follow = 18f;
        [Tooltip("Marker speed on the gamepad's right stick, 1080p pixels per second.")]
        [SerializeField] private float stickSpeed = 900f;
        [Tooltip("The three knuckle areas' middles: 1080p pixels from the screen's centre (finger rings, left bolster, right bolster).")]
        [SerializeField] private Vector2[] areas = { new Vector2(0f, -250f), new Vector2(-460f, 60f), new Vector2(460f, 60f) };

        public static readonly string[] AreaNames = { "finger rings", "left bolster", "right bolster" };
        private static readonly int[] Fills = { 0, 15, 20, 25 }; // by Grade
        private static readonly Color Hot = new Color(1f, 0.55f, 0.15f), ColdColour = new Color(0.25f, 0.25f, 0.27f);

        private QuestSignalSource signal;
        private bool armed, ready;
        private Material blankMaterial;
        private readonly List<Grade> grades = new List<Grade>();
        private readonly List<int> order = new List<int>();
        private float countdown, circleClock, forced = -1f;
        private Vector2 ringCentre, marker, aim; // ring in 1080p pixels from the centre; marker and aim in screen pixels
        private PlayerInteractor player;
        private Transform eyes;
        private FirstPersonController controller;
        private bool frozen;
        private Vector3 bodyPosition, eyesLocalPos;
        private Quaternion bodyRotation, eyesLocalRot;

        /// <summary>Raised when the player takes the forged knuckles from the bench.</summary>
        public event Action<ForgeBench> Done;
        /// <summary>Raised when an attempt starts, each circle is graded, an attempt ends and the blank is heated (for the quest text).</summary>
        public event Action<ForgeBench> Changed;

        /// <summary>The knuckles are taken (equipped): the forge's part of the quest is over.</summary>
        public bool IsDone { get; private set; }
        /// <summary>The knuckles are made and lie on the bench, waiting for E.</summary>
        public bool Forged { get; private set; }
        public Phase Current { get; private set; }
        public bool Working => Current != Phase.Idle;
        /// <summary>The blank can be worked; false after a failed attempt until the bellows are pumped.</summary>
        public bool Heated { get; private set; } = true;
        /// <summary>The heat bar, 0 to 100 (and a little past it on the last circle).</summary>
        public int Bar { get; private set; }
        public int Circles => circles;
        public IReadOnlyList<Grade> Grades => grades;
        /// <summary>Each circle's knuckle area this attempt (0 finger rings, 1 left bolster, 2 right bolster).</summary>
        public IReadOnlyList<int> Order => order;
        public int CurrentArea => grades.Count < order.Count ? order[grades.Count] : -1;
        /// <summary>The parts still missing, shown when E is pressed too early (set by the story).</summary>
        public string MissingParts { get; set; } = "";
        public Vector3 Centre => transform.position;
        public bool Finished => Forged;
        public string Prompt => !CanInteract(null) ? "" : Forged ? "Equip the Gaussian Brass Knuckles"
            : Heated || !ready ? "Forge the knuckles" : "Forge the knuckles (pump the bellows first)";

        /// <summary>Only an armed forge responds.</summary>
        public bool Armed
        {
            get => armed;
            set
            {
                armed = value;
                Refresh();
            }
        }

        /// <summary>The parts are in: the forge can be worked, and the scanner leads to it.</summary>
        public bool Ready
        {
            get => ready;
            set
            {
                ready = value;
                Refresh();
            }
        }

        private void Awake()
        {
            signal = GetComponent<QuestSignalSource>();
            if (blank != null)
            {
                blankMaterial = blank.material;
                blank.gameObject.SetActive(false);
            }
            if (knuckles != null) knuckles.SetActive(false);
            Refresh();
        }

        private void OnDestroy()
        {
            if (blankMaterial != null) Destroy(blankMaterial);
        }

        private void OnDisable() => Abort();

        public bool CanInteract(PlayerInteractor who) => isActiveAndEnabled && armed && !IsDone && !Working && (Forged || (hammer != null && !hammer.InUse));

        public bool Interact(PlayerInteractor who)
        {
            if (!CanInteract(who)) return false;
            if (Forged)
            {
                Equip();
                return true;
            }
            if (!ready)
            {
                MiniBossHud.Message("Still need: " + MissingParts, new Color(1f, 0.85f, 0.45f), 2.5f);
                return true;
            }
            if (!Heated)
            {
                MiniBossHud.Message("The blank's gone cold. Pump the bellows (E) first.", new Color(1f, 0.7f, 0.4f), 2.5f);
                return true;
            }
            if (!hammer.Lend(this, who)) return false;
            player = who;
            StartCoroutine(Run());
            return true;
        }

        // The bench takes no hits: the hammer strikes by itself on each good circle.
        public void Strike(Vector3 point) { }

        /// <summary>The bellows: heats a cold blank for a new attempt.</summary>
        public bool NeedsHeat => armed && ready && !Forged && !Working && !Heated;

        public void Reheat()
        {
            if (!NeedsHeat) return;
            Heated = true;
            ShowBlank();
            ParticleBurst.Spawn(ParticleBurst.Kind.Fireball, BlankTop, Vector3.up, 8, 0.3f, 1.5f, 40f);
            Sfx.PlayAt("fire_crackle", Centre, 0.8f, 1.3f, 20f);
            Changed?.Invoke(this);
        }

        /// <summary>Forges the knuckles now (a full bar; also used by tests): the blank goes and the knuckles lie on the
        /// bench beside the anvil until the player takes them (Amanda, 12-07: equipped on purpose, with E).</summary>
        public void Complete()
        {
            if (Forged) return;
            Forged = true;
            Vector3 at = BlankTop;
            if (blank != null) blank.gameObject.SetActive(false);
            if (knuckles != null) knuckles.SetActive(true);
            ParticleBurst.Spawn(ParticleBurst.Kind.Sparks, at, Vector3.up, 60, 0.35f, 7f, 120f);
            ParticleBurst.Spawn(ParticleBurst.Kind.Smoke, at, Vector3.up, 20, 0.7f, 2f, 80f);
            Sfx.PlayAt("laser_charge_full", at, 1f, 1f, 30f);
            CameraShake.Add(0.25f);
            Changed?.Invoke(this);
        }

        /// <summary>Takes the forged knuckles from the bench (E; also used by tests).</summary>
        public void Equip()
        {
            if (!Forged || IsDone) return;
            IsDone = true;
            if (knuckles != null) knuckles.SetActive(false);
            Sfx.Play("item_pickup");
            Refresh();
            Done?.Invoke(this);
        }

        /// <summary>Tests: ends the current target as if the dot was pushed in with the ring at <paramref name="ringRadius"/>
        /// (1080p pixels; wider than the ring ever gets is a miss).</summary>
        public void ResolveCircleForTests(float ringRadius)
        {
            if (Current == Phase.Circle) forced = ringRadius;
        }

        /// <summary>The grade for a push with the ring at <paramref name="ringRadius"/> (1080p pixels).</summary>
        public Grade GradeFor(float ringRadius) =>
            ringRadius > startRadius + 0.01f ? Grade.Miss : ringRadius <= dashOuter ? Grade.Perfect : ringRadius <= greatRadius ? Grade.Great : Grade.Good;

        // ---------------------------------------------------------------- the attempt

        private IEnumerator Run()
        {
            Bar = 0;
            grades.Clear();
            Shuffle();
            Freeze();
            ShowBlank();
            Sfx.PlayAt("fire_crackle", Centre, 0.7f, 1f, 20f);
            Sfx.Play("ui_open", 0.8f);
            Current = Phase.Countdown;
            Changed?.Invoke(this);
            // The dot is out and follows the cursor through the count, so the player starts where they mean to.
            for (countdown = 3f; countdown > 0f; countdown -= Time.deltaTime)
            {
                if (Application.isFocused && !UiMenus.AnyOpen) Steer(Time.deltaTime, Screen.height / 1080f);
                yield return null;
            }
            Sfx.Play("scanner_ping", 0.9f, 1.3f);

            for (int i = 0; i < circles; i++)
            {
                float s = Screen.height / 1080f;
                ringCentre = areas[order[i]] + UnityEngine.Random.insideUnitCircle * jitter;
                circleClock = 0f;
                forced = -1f;
                Grade grade = Grade.Miss;
                Current = Phase.Circle;
                while (circleClock < circleTime)
                {
                    yield return null;
                    if (forced >= 0f) { grade = GradeFor(forced); break; }
                    if (!Application.isFocused || UiMenus.AnyOpen) continue; // held while away
                    float dt = Time.deltaTime;
                    circleClock += dt;
                    Steer(dt, s);
                    // A click strikes (Adam, 12-07: pushing the dot in was hard to time and it wasn't clear what to
                    // press). The dot has to be on the target, anywhere inside the ring's widest reach; the ring's size
                    // at the click is the grade. A click off the target is no strike, just a reminder.
                    if (!StrikePressed()) continue;
                    if (Vector2.Distance(marker, ScreenAt(ringCentre, s)) <= (startRadius + markerRadius) * s) { grade = GradeFor(Radius); break; }
                    Sfx.Play("ui_click", 0.4f, 0.7f); // the cue under the target says "move the dot here"
                }
                grades.Add(grade);
                Bar += Fills[(int)grade];
                Current = Phase.Result;
                Say(grade == Grade.Miss ? "MISS" : grade.ToString().ToUpperInvariant(), GradeColour(grade), 0.5f); // gone before the next target (0.6 s on)
                Changed?.Invoke(this);
                if (grade != Grade.Miss)
                {
                    hammer.Swing();
                    yield return new WaitForSeconds(0.33f); // the slam lands
                    int sparks = grade == Grade.Perfect ? 30 : grade == Grade.Great ? 20 : 12;
                    ParticleBurst.Spawn(ParticleBurst.Kind.Sparks, BlankTop, Vector3.up, sparks, 0.25f, 5f, 80f);
                    Sfx.PlayAt("gong", BlankTop, 0.7f, 1.4f + (int)grade * 0.1f, 25f);
                    CameraShake.Add(0.06f + (int)grade * 0.02f);
                    yield return new WaitForSeconds(0.3f);
                }
                else
                {
                    Sfx.PlayAt("crab_block", BlankTop, 0.6f, 0.7f, 20f);
                    yield return new WaitForSeconds(0.6f);
                }
                if (Bar >= 100 || Bar + (circles - 1 - i) * Fills[(int)Grade.Perfect] < 100) break; // full, or it can't be any more
            }

            bool passed = Bar >= 100;
            Current = Phase.Done;
            Sfx.Play(passed ? "quest_chime" : "death_sting", 0.7f);
            Say(passed ? "The knuckles take shape!" : "The heat's gone. Pump the bellows (E) and go again.", passed ? UiTheme.Good : UiTheme.Warning, 1.6f);
            yield return new WaitForSeconds(1.6f);
            Stop();
            if (passed) Complete();
            else
            {
                Heated = false;
                ShowBlank();
                Changed?.Invoke(this);
            }
        }

        // Two of each area, shuffled until no area comes twice in a row.
        private void Shuffle()
        {
            order.Clear();
            for (int i = 0; i < circles; i++) order.Add(i % areas.Length);
            for (int tries = 0; tries < 100; tries++)
            {
                for (int i = order.Count - 1; i > 0; i--)
                {
                    int j = UnityEngine.Random.Range(0, i + 1);
                    (order[i], order[j]) = (order[j], order[i]);
                }
                bool apart = true;
                for (int i = 1; i < order.Count; i++) apart &= order[i] != order[i - 1];
                if (apart) return;
            }
        }

        // The strike: left click, or the pad's A / right trigger.
        private static bool StrikePressed()
        {
            Mouse mouse = Mouse.current;
            Gamepad pad = Gamepad.current;
            return (mouse != null && mouse.leftButton.wasPressedThisFrame) ||
                   (pad != null && (pad.buttonSouth.wasPressedThisFrame || pad.rightTrigger.wasPressedThisFrame));
        }

        // The dot catches up with the cursor; the right stick moves where it is heading.
        private void Steer(float dt, float s)
        {
            Mouse mouse = Mouse.current;
            if (mouse != null && mouse.delta.ReadValue().sqrMagnitude > 0f)
            {
                Vector2 at = mouse.position.ReadValue();
                aim = new Vector2(at.x, Screen.height - at.y);
            }
            Gamepad pad = Gamepad.current;
            if (pad != null)
            {
                Vector2 stick = pad.rightStick.ReadValue();
                aim += new Vector2(stick.x, -stick.y) * (stickSpeed * s * dt);
            }
            aim = new Vector2(Mathf.Clamp(aim.x, 0f, Screen.width), Mathf.Clamp(aim.y, 0f, Screen.height));
            marker = Vector2.Lerp(marker, aim, 1f - Mathf.Exp(-follow * dt));
        }

        // The ring closes from its widest onto the inner dashed circle and opens out again, eased at both ends.
        private float Radius => Mathf.Lerp(startRadius, dashInner, Mathf.SmoothStep(0f, 1f, Mathf.PingPong(circleClock / shrinkTime, 1f)));
        private static Vector2 ScreenAt(Vector2 fromCentre, float s) => new Vector2(Screen.width * 0.5f, Screen.height * 0.5f) + fromCentre * s;
        private Vector3 BlankTop => blank != null ? blank.bounds.center + Vector3.up * blank.bounds.extents.y : Centre + Vector3.up;

        // Ends the attempt: the player back as they were, the hammer back.
        private void Stop(bool putBack = true)
        {
            Current = Phase.Idle;
            Unfreeze(putBack);
            if (hammer != null && ReferenceEquals(hammer.Target, this)) hammer.Return();
        }

        // The hammer went back mid-attempt (the player died) or the forge went away: the attempt is dropped, the blank stays hot.
        private void Abort()
        {
            if (!Working) return;
            StopAllCoroutines();
            Bar = 0;
            grades.Clear();
            Stop(false);
            Changed?.Invoke(this);
        }

        private void Update()
        {
            if (Working && Current != Phase.Done && (hammer == null || !ReferenceEquals(hammer.Target, this))) Abort();
        }

        private void ShowBlank()
        {
            if (blank == null) return;
            blank.gameObject.SetActive(!Forged);
            if (blankMaterial == null) return;
            blankMaterial.SetColor("_BaseColor", Heated ? Hot : ColdColour);
            blankMaterial.SetColor("_EmissionColor", Heated ? Hot * 2.5f : Color.black);
        }

        private void Refresh()
        {
            if (signal != null) signal.enabled = armed && ready && !IsDone;
        }

        // ---------------------------------------------------------------- camera and controls (as PitCrewTryout's)

        // The player is set at the anvil looking down at the blank and held there: the controller stays on (switched off,
        // the body and its arms hide, and the hammer would hang in the air), held in place with the cursor freed as for a
        // menu; E and the hammer's own swing are off. The OS cursor is hidden: only the dot shows.
        private void Freeze()
        {
            if (player == null) return;
            GameObject body = player.gameObject;
            frozen = true;
            controller = body.GetComponent<FirstPersonController>();
            if (controller != null)
            {
                controller.Hold();
                controller.SetMenuOpen(true);
            }
            player.enabled = false;
            Camera cam = body.GetComponentInChildren<Camera>();
            eyes = cam != null ? cam.transform : null;
            bodyPosition = body.transform.position;
            bodyRotation = body.transform.rotation;
            if (stand != null) Place(body, stand.position, stand.rotation);
            if (eyes != null)
            {
                eyesLocalPos = eyes.localPosition;
                eyesLocalRot = eyes.localRotation;
                eyes.rotation = Quaternion.LookRotation(BlankTop - eyes.position);
            }
            marker = aim = new Vector2(Screen.width * 0.5f, Screen.height * 0.5f);
        }

        // putBack false: the player died mid-attempt, and the respawn has already placed them.
        private void Unfreeze(bool putBack)
        {
            if (!frozen) return;
            frozen = false;
            if (eyes != null) eyes.SetLocalPositionAndRotation(eyesLocalPos, eyesLocalRot);
            if (putBack && player != null) Place(player.gameObject, bodyPosition, bodyRotation);
            if (player != null) player.enabled = true;
            if (controller != null)
            {
                controller.Release(Vector3.zero);
                controller.SetMenuOpen(false); // captures the cursor again
            }
        }

        // Keeps the cursor hidden and in the window while held, touching it only when something changed it (after a refocus,
        // say): setting it every frame made it jump.
        private void LateUpdate()
        {
            if (!frozen || !Application.isFocused) return;
            if (Cursor.lockState != CursorLockMode.Confined) Cursor.lockState = CursorLockMode.Confined;
            if (Cursor.visible) Cursor.visible = false;
        }

        private static void Place(GameObject body, Vector3 position, Quaternion rotation)
        {
            var controller = body.GetComponent<CharacterController>();
            bool was = controller != null && controller.enabled;
            if (was) controller.enabled = false;
            body.transform.SetPositionAndRotation(position, rotation);
            if (was) controller.enabled = true;
        }

        // ---------------------------------------------------------------- the panel (PitCrewTryout's look, the forge's orange)

        private string feedback = "";
        private Color feedbackColour = Color.white;
        private float feedbackUntil;
        private GUIStyle title, body, big, small;

        private const float FeedbackFade = 0.2f;

        private void Say(string text, Color colour, float seconds)
        {
            feedback = text;
            feedbackColour = colour;
            feedbackUntil = Time.time + seconds;
        }

        private static Color GradeColour(Grade grade) =>
            grade == Grade.Perfect ? UiTheme.Good : grade == Grade.Great ? new Color(1f, 0.85f, 0.3f) : grade == Grade.Good ? UiTheme.Text : UiTheme.Warning;

        private void OnGUI()
        {
            if (!Working) return;
            float s = Screen.height / 1080f;
            if (title == null)
            {
                title = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold, richText = true };
                body = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, richText = true, wordWrap = true };
                big = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
                small = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
            }
            title.fontSize = Mathf.RoundToInt(30 * s);
            body.fontSize = Mathf.RoundToInt(22 * s);
            big.fontSize = Mathf.RoundToInt(72 * s);
            small.fontSize = Mathf.RoundToInt(26 * s);

            // The ring and the dot.
            Vector2 centre = ScreenAt(ringCentre, s);
            if (Current == Phase.Circle)
            {
                // The target: a faint disc, the Perfect band (green) between the two dashed circles, and the solid ring
                // closing and opening over them, its colour the grade a push would get now.
                float radius = Radius;
                Grade now = GradeFor(radius);
                Disc(centre, dashOuter * s, new Color(0f, 0f, 0f, 0.22f));
                Band(centre, dashOuter * s, dashInner / dashOuter, new Color(UiTheme.Good.r, UiTheme.Good.g, UiTheme.Good.b, 0.35f));
                Dashed(centre, dashOuter * s, 3f * s, Color.white);
                Dashed(centre, dashInner * s, 3f * s, Color.white);
                Ring(centre, radius * s, 9f * s, new Color(0.05f, 0.05f, 0.08f, 0.9f));
                Ring(centre, radius * s, 5.5f * s, now == Grade.Perfect ? UiTheme.Good : now == Grade.Great ? new Color(1f, 0.85f, 0.3f) : Color.white);
                // The cue: what to press, under the target, lit up while the ring is green.
                bool onTarget = Vector2.Distance(marker, centre) <= (startRadius + markerRadius) * s;
                GUI.color = now == Grade.Perfect && onTarget ? UiTheme.Good : new Color(1f, 1f, 1f, 0.75f);
                GUI.Label(new Rect(centre.x - 200f * s, centre.y + startRadius * s + 6f * s, 400f * s, 34f * s),
                    onTarget ? (now == Grade.Perfect ? "CLICK!" : "click when green") : "move the dot here", small);
                GUI.color = Color.white;
                float left = Mathf.Max(0f, circleTime - circleClock);
                GUI.color = left <= 3f ? UiTheme.Warning : UiTheme.Text; // red for the last 3 s
                GUI.Label(new Rect(centre.x - 100f * s, centre.y - startRadius * s - 40f * s, 200f * s, 34f * s), $"{left:0.0} s", small);
                GUI.color = Color.white;
            }
            if (Current == Phase.Countdown || Current == Phase.Circle || Current == Phase.Result)
            {
                // The dot: a glowing blue orb in a brass rim.
                Disc(marker, (markerRadius + 4f) * s, new Color(0.05f, 0.05f, 0.08f, 0.9f));
                Disc(marker, (markerRadius + 2f) * s, new Color(0.95f, 0.72f, 0.3f));
                Disc(marker, markerRadius * s, new Color(0.12f, 0.5f, 0.85f));
                Disc(marker + new Vector2(-0.3f, -0.3f) * markerRadius * s, markerRadius * 0.45f * s, new Color(0.55f, 0.85f, 1f, 0.8f));
            }
            if (Current == Phase.Countdown)
            {
                GUI.color = new Color(1f, 0.85f, 0.4f);
                GUI.Label(new Rect(0f, Screen.height * 0.35f, Screen.width, 100f * s), Mathf.CeilToInt(countdown).ToString(), big);
                GUI.Label(new Rect(0f, Screen.height * 0.35f + 100f * s, Screen.width, 40f * s), "Dot on the circle, LEFT CLICK when the ring turns green", small);
                GUI.color = Color.white;
            }
            // The grade pops over the target just hit and fades out before the next one shows; never over a live target.
            if (Time.time < feedbackUntil && Current != Phase.Circle)
            {
                GUI.color = new Color(feedbackColour.r, feedbackColour.g, feedbackColour.b, Mathf.Clamp01((feedbackUntil - Time.time) / FeedbackFade));
                Vector2 at = Current == Phase.Done ? new Vector2(Screen.width * 0.5f, Screen.height * 0.4f) : centre;
                GUI.Label(new Rect(at.x - 400f * s, at.y - 22f * s, 800f * s, 44f * s), feedback, title);
                GUI.color = Color.white;
            }

            // The panel along the bottom: the knuckles, the heat bar and the circle count.
            var panel = new Rect(Screen.width * 0.5f - 420f * s, Screen.height - 250f * s, 840f * s, 220f * s);
            Fill(panel, new Color(0.08f, 0.08f, 0.1f, 0.88f));
            Fill(new Rect(panel.x, panel.y, panel.width, 4f * s), UiTheme.Accent);
            Fill(new Rect(panel.x, panel.y + 4f * s, panel.width, 2f * s), new Color(UiTheme.Accent.r, UiTheme.Accent.g, UiTheme.Accent.b, 0.35f));
            int shown = Mathf.Min(grades.Count + (Current == Phase.Circle ? 1 : 0), circles);
            GUI.Label(new Rect(panel.x, panel.y + 12f * s, panel.width, 40f * s),
                Current == Phase.Countdown ? "FORGE  -  GET READY" : $"FORGE  -  SHAPE THE KNUCKLES  ({Mathf.Max(1, shown)} / {circles})", title);
            GUI.Label(new Rect(panel.x + 20f * s, panel.y + 50f * s, panel.width - 40f * s, 30f * s),
                "Move the dot onto the circle, then <b>LEFT CLICK</b> when the ring turns <color=#8fe6a8>green</color> (between the dashed lines).", body);
            Knuckles(new Rect(panel.x + 40f * s, panel.y + 92f * s, 260f * s, 110f * s), s);
            var bar = new Rect(panel.x + 340f * s, panel.y + 118f * s, 460f * s, 36f * s);
            Fill(bar, new Color(0.22f, 0.22f, 0.24f));
            Fill(new Rect(bar.x, bar.y, bar.width * Mathf.Clamp01(Bar / 100f), bar.height), Color.Lerp(new Color(0.6f, 0.18f, 0.15f), UiTheme.Accent, Bar / 100f));
            GUI.Label(new Rect(bar.x, bar.y, bar.width, bar.height), $"{Mathf.Min(Bar, 100)} %", small);
            GUI.Label(new Rect(bar.x, bar.y + bar.height, bar.width, 30f * s), "HEAT  (fill it before the circles run out)", body);
        }

        // A flat knuckle-duster: four finger rings over a grip bar with a bolster at each end. The area being worked is
        // outlined in orange; areas already worked glow warmer.
        private void Knuckles(Rect r, float s)
        {
            int active = Current == Phase.Circle ? CurrentArea : -1;
            Color Part(int area)
            {
                int worked = 0;
                for (int i = 0; i < grades.Count; i++) if (order[i] == area && grades[i] != Grade.Miss) worked++;
                return Color.Lerp(UiTheme.PanelLight, new Color(1f, 0.55f, 0.15f, 0.95f), worked * 0.4f);
            }
            float ring = r.height * 0.2f;
            float bolster = r.height * 0.24f;
            var barRect = new Rect(r.x + bolster, r.y + r.height * 0.62f, r.width - bolster * 2f, r.height * 0.26f);
            var left = new Vector2(r.x + bolster, barRect.center.y);
            var right = new Vector2(r.xMax - bolster, barRect.center.y);
            if (active == 1) Disc(left, bolster + 3f * s, UiTheme.Accent);
            if (active == 2) Disc(right, bolster + 3f * s, UiTheme.Accent);
            if (active == 0) Fill(new Rect(r.x + bolster - 3f * s, r.y + r.height * 0.3f - ring - 3f * s, r.width - bolster * 2f + 6f * s, ring * 2f + 6f * s), UiTheme.Accent);
            Fill(barRect, UiTheme.PanelLight);
            Disc(left, bolster, Part(1));
            Disc(right, bolster, Part(2));
            for (int i = 0; i < 4; i++)
            {
                var c = new Vector2(Mathf.Lerp(r.x + bolster + ring, r.xMax - bolster - ring, i / 3f), r.y + r.height * 0.3f);
                Disc(c, ring, Part(0));
                Disc(c, ring * 0.5f, new Color(0.08f, 0.08f, 0.1f, 1f));
            }
        }

        private static void Disc(Vector2 centre, float radius, Color colour)
        {
            Color before = GUI.color;
            GUI.color = colour;
            GUI.DrawTexture(new Rect(centre.x - radius, centre.y - radius, radius * 2f, radius * 2f), UiTheme.Disc.texture);
            GUI.color = before;
        }

        // A dashed circle: the ring of dots with every other stretch left out.
        private static void Dashed(Vector2 centre, float radius, float thickness, Color colour)
        {
            const int dashes = 20;
            int dots = Mathf.Max(dashes * 2, Mathf.CeilToInt(2f * Mathf.PI * radius / (thickness * 0.6f)));
            for (int i = 0; i < dots; i++)
            {
                if ((i * dashes * 2 / dots) % 2 == 1) continue;
                float a = i * Mathf.PI * 2f / dots;
                Disc(centre + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * radius, thickness * 0.5f, colour);
            }
        }

        // A flat band from inner (a share of radius) out to radius, from a texture made once for that share.
        private static Texture2D band;
        private static float bandInner = -1f;

        private static void Band(Vector2 centre, float radius, float inner, Color colour)
        {
            if (band == null || !Mathf.Approximately(bandInner, inner))
            {
                const int size = 256;
                if (band == null) band = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave };
                var pixels = new Color32[size * size];
                for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float d = new Vector2(x + 0.5f - size * 0.5f, y + 0.5f - size * 0.5f).magnitude / (size * 0.5f);
                    float alpha = Mathf.Clamp01((1f - d) * size * 0.5f) * Mathf.Clamp01((d - inner) * size * 0.5f); // soft one-pixel edges
                    pixels[y * size + x] = new Color32(255, 255, 255, (byte)(alpha * 255f));
                }
                band.SetPixels32(pixels);
                band.Apply();
                bandInner = inner;
            }
            Color before = GUI.color;
            GUI.color = colour;
            GUI.DrawTexture(new Rect(centre.x - radius, centre.y - radius, radius * 2f, radius * 2f), band);
            GUI.color = before;
        }

        // A ring of small dots, close enough to read as a line at any size.
        private static void Ring(Vector2 centre, float radius, float thickness, Color colour)
        {
            int dots = Mathf.Max(24, Mathf.CeilToInt(2f * Mathf.PI * radius / (thickness * 0.6f)));
            for (int i = 0; i < dots; i++)
            {
                float a = i * Mathf.PI * 2f / dots;
                Disc(centre + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * radius, thickness * 0.5f, colour);
            }
        }

        private static void Fill(Rect rect, Color colour)
        {
            Color before = GUI.color;
            GUI.color = colour;
            GUI.DrawTexture(rect, Texture2D.whiteTexture);
            GUI.color = before;
        }
    }
}
