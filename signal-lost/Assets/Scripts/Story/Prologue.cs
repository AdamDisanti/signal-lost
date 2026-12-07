using System.Collections;
using SignalLost.Audio;
using SignalLost.Core;
using SignalLost.Cutscenes;
using SignalLost.Mudlands;
using SignalLost.Player;
using SignalLost.UI;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace SignalLost.Story
{
    /// <summary>
    /// The opening (12-06, Adam; docs/cutscenes.md): the night before the crash, in its own scene (Scenes/Prologue,
    /// built by Editor/PrologueBuilder). New Game plays it, then loads the Tutorial, which opens on the burning fall
    /// and the impact before the drag out of the wreck.
    /// <list type="number">
    /// <item>Outside: the GRS Rusty Wrench cruising on autopilot, "1 day ago..." (8 s).</item>
    /// <item>The cab camera (15 s): the mechanic at the controls, eating burgers and drinking, the cockpit a tip of
    /// bottles and old fast food.</item>
    /// <item>First person from the pilot's seat: the instruments, more bottles, a big scotch chugged, the planet
    /// getting closer, the view swimming, the proximity alarm, and the blackout.</item>
    /// </list>
    /// Space is built here at runtime: the stars, the planet and the repaired ship (with its clutter) sit still and the
    /// planet comes to meet it, so nothing flies far from the origin.
    /// </summary>
    public sealed class Prologue : MonoBehaviour
    {
        /// <summary>Where the prologue is up to (for the smoke test): Exterior, Dashcam, Cockpit, Chug, Planet, Alarm, Blackout, Done.</summary>
        public static string Beat { get; private set; } = "";

        [Tooltip("Load the Tutorial when it ends (off for tests that only watch it).")]
        [SerializeField] private bool loadTutorial = true;

        private const float PlanetRadius = 900f, PlanetFar = 14000f, PlanetNear = 1500f;
        private Transform ship, planet, stars;
        private ShipThrusters thrusters;
        private PlayerFlask flask;
        private float beatStart, approach, daze;
        private Canvas overlay;
        private RectTransform recFrame;
        private Image recDot, alarmWash;
        private TextMeshProUGUI recClock, caption, captionSub;
        private bool alarm;

        public Transform Ship => ship;
        public Transform Planet => planet;
        /// <summary>0 far away, 1 filling the canopy.</summary>
        public float Closing => approach;
        public float Daze => daze;

        private void Start()
        {
            Beat = "";
            BuildSpace();
            StartCoroutine(Begin());
        }

        private IEnumerator Begin()
        {
            yield return null; // the player and its camera settle first
            Play();
        }

        // ---------- Space ----------

        private void BuildSpace()
        {
            RenderSettings.fog = false;
            ship = ShipModels.LoadShip(transform);
            if (ship != null)
            {
                ship.localPosition = Vector3.zero;
                ship.localRotation = Quaternion.identity;
                ShipModels.SetClutter(ship, true);
                thrusters = ShipThrusters.Attach(ship);
                if (thrusters != null) thrusters.Main = 0.45f;
                SpaceDust(ship);
            }
            ParticleSystem field = EndingProps.Stars(transform.position, 15000f, 2600);
            field.transform.SetParent(transform, true);
            var all = new ParticleSystem.Particle[field.particleCount];
            int n = field.GetParticles(all);
            for (int i = 0; i < n; i++) all[i].startSize *= 8f;
            field.SetParticles(all, n);
            stars = field.transform;
            planet = EndingProps.Planet(Vector3.zero, PlanetRadius, new Color(0.18f, 0.45f, 0.66f), new Color(0.36f, 0.6f, 0.3f));
            planet.SetParent(transform, true);
            PlacePlanet();
        }

        // Specks streaming past the ship, so it reads as moving.
        private static void SpaceDust(Transform ship)
        {
            var go = new GameObject("Space Dust");
            go.transform.SetParent(ship, false);
            go.transform.localPosition = new Vector3(0f, 2f, 110f);
            go.transform.localRotation = Quaternion.LookRotation(Vector3.back);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.startLifetime = 2.6f;
            main.startSpeed = 95f;
            main.startSize = new ParticleSystem.MinMaxCurve(0.05f, 0.14f);
            main.startColor = new Color(0.75f, 0.85f, 1f, 0.7f);
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            main.maxParticles = 400;
            var emission = ps.emission;
            emission.rateOverTime = 70f;
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(90f, 50f, 1f);
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = SignalLost.Effects.EffectMaterials.Additive(SignalLost.Effects.EffectMaterials.Look.Glow);
            r.renderMode = ParticleSystemRenderMode.Stretch;
            r.velocityScale = 0.04f;
            r.lengthScale = 1f;
            ps.Play();
        }

        // Ahead of the nose and a touch above it (seen over the dash from the seat), nearer as the approach goes on.
        private void PlacePlanet()
        {
            if (planet == null) return;
            float distance = Mathf.Lerp(PlanetFar, PlanetNear, approach);
            Vector3 ahead = ship != null ? ship.forward : Vector3.forward, up = ship != null ? ship.up : Vector3.up;
            Vector3 at = (ship != null ? ship.position : transform.position) + ahead * distance + up * distance * 0.06f;
            planet.position = at;
            // It turns a little, so the coasts slide by.
            planet.rotation = Quaternion.Euler(18f, Time.time * 0.6f, 0f);
        }

        private void Update()
        {
            PlacePlanet();
            if (flask != null) flask.ExtraDaze = daze;
            if (recDot != null) recDot.enabled = Mathf.Repeat(Time.time, 1f) < 0.6f;
            if (recClock != null) recClock.text = "23:41:" + (7 + Mathf.FloorToInt(Time.time - beatStart)).ToString("00") + "  ·  CAB CAM 2";
            if (alarmWash != null) alarmWash.color = new Color(1f, 0.1f, 0.05f, alarm ? 0.12f + 0.12f * Mathf.Sin(Time.time * 9f) : 0f);
        }

        // ---------- The cutscene ----------

        private Transform Socket(string name) => ShipModels.Socket(ship, name);
        private Vector3 ShipPoint(Vector3 local) => ship != null ? ship.TransformPoint(local) : transform.TransformPoint(local);
        private float Since => Time.time - beatStart;

        // Where the mechanic stands in front of the seat (as in the ending's "one for the road").
        private Vector3 CockpitFloor()
        {
            Transform eye = Socket("Pilot Eye");
            return eye != null ? eye.position - ship.up * 1.44f + ship.forward * 0.4f : ShipPoint(new Vector3(0f, 2.3f, 6.75f));
        }

        private Vector3 EyeAt()
        {
            Transform eye = Socket("Pilot Eye");
            return eye != null ? eye.position : ShipPoint(new Vector3(0f, 3.75f, 6.35f));
        }

        // Out over the nose, swimming more the drunker the view.
        private Vector3 EyeLook()
        {
            float t = Time.time;
            Vector3 sway = (ship.right * (Mathf.Sin(t * 0.9f) * 1.3f + Mathf.Sin(t * 2.3f) * 0.3f) + ship.up * Mathf.Sin(t * 1.3f) * 0.6f) * daze;
            return EyeAt() + ship.forward * 12f - ship.up * 0.7f + sway;
        }

        private void Play()
        {
            Cutscene scene = Cutscene.Make("Prologue: one day ago")
                .Add(p => { Setup(p); return null; })
                // 1. Outside: the Rusty Wrench on autopilot, the planet a speck ahead.
                .Do(() => Mark("Exterior"))
                .Inside(() => ShipPoint(Vector3.Lerp(new Vector3(-17f, 7.5f, -36f), new Vector3(-10f, 4.5f, -27f), Mathf.SmoothStep(0f, 1f, Since / 8f))),
                    () => ShipPoint(new Vector3(0f, 2.2f, 8f)), 46f, showPlayer: false)
                .Add(p => { DarkSky(p); return null; })
                .Together(Caption)
                .FadeIn(1.6f)
                .Run(p => Hold(p, 8f))
                // 2. The cab camera.
                .Do(() => { Mark("Dashcam"); ShowRec(true); SetCaption(""); })
                .Inside(() => Socket("Dashcam") != null ? Socket("Dashcam").position : ShipPoint(new Vector3(-0.55f, 4.1f, 7.98f)),
                    () => CockpitFloor() + ship.up * 1.3f + ship.right * 0.1f, 64f)
                .Together(Feast)
                .Wait(0.8f)
                .Say("Ship", "Autopilot reminder: a pilot is legally required to be... piloting.", 3.2f)
                .Say("Mechanic", "Mm-hm. I'm piloting. I'm piloting this burger.", 2.8f)
                .Say("Ship", "That is your fifth burger.", 2.2f)
                .Say("Mechanic", "Five's a nice round number. Like a burger.", 2.8f)
                .Run(p => Hold(p, 15f))
                // 3. The pilot's seat: the instruments, the bottles, the planet ahead.
                .Do(() => { Mark("Cockpit"); ShowRec(false); daze = 0.25f; })
                .Inside(EyeAt, EyeLook, 70f, showPlayer: false)
                .Together(Approach)
                .Say("Mechanic", "Right. Inbound to... whatever that is. Nightcap time.", 2.8f)
                .Do(() => Mark("Chug"))
                .Run(Chug)
                .Do(() => Mark("Planet"))
                .Together(Swim)
                .Say("Ship", "Proximity alert. There is a planet ahead.", 2.6f)
                .Say("Mechanic", "Pfft. Planets are huge. I'd see one coming.", 2.8f)
                .Do(() => { Mark("Alarm"); alarm = true; })
                .Together(Alarm)
                .Say("Ship", "PULL UP. PULL UP. PULL--", 2.4f)
                .Say("Mechanic", "...five more minutes...", 2.4f)
                // 4. Out like a light.
                .Do(() => Mark("Blackout"))
                .Run(Blackout)
                .Add(p => { p.KeepBlackAtEnd(); return null; });

            scene.Play(() =>
            {
                Mark("Done");
                alarm = false;
                daze = 0f;
                if (flask != null) flask.ExtraDaze = 0f;
                ScreenFade.Instance.Set(1f);
                ScreenFade.Instance.SetCaption("");
                if (overlay != null) Destroy(overlay.gameObject);
                if (loadTutorial) SceneManager.LoadScene(SceneNames.FirstLevel);
            });
        }

        private void Mark(string beat)
        {
            Beat = beat;
            beatStart = Time.time;
        }

        private IEnumerator Hold(CutscenePlayer p, float seconds)
        {
            while (Since < seconds && !p.Skipping) yield return null;
        }

        private void Setup(CutscenePlayer p)
        {
            ScreenFade.Instance.Set(1f);
            BuildOverlay();
            if (p.Player != null)
            {
                flask = p.Player.GetComponent<PlayerFlask>();
                Vector3 floor = CockpitFloor();
                CutsceneActor.PlacePlayer(p, floor, floor + (ship != null ? ship.forward : Vector3.forward) * 3f);
                p.Player.transform.position = floor;
                Camera eyes = p.Player.GetComponentInChildren<Camera>(true);
                if (eyes != null) SpaceCamera(eyes);
            }
        }

        private void DarkSky(CutscenePlayer p)
        {
            if (p.Drone != null && p.Drone.Camera != null) SpaceCamera(p.Drone.Camera);
        }

        private static void SpaceCamera(Camera cam)
        {
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.black;
            cam.nearClipPlane = 0.1f; // the scotch comes right up to the lens
            cam.farClipPlane = Mathf.Max(cam.farClipPlane, 20000f);
        }

        // ---------- The overlay: the caption, the cab camera's frame, the alarm ----------

        private void BuildOverlay()
        {
            // Under the black (82), so the fade covers it; over the subtitles' own layer.
            overlay = UiTheme.CreateCanvas("Prologue Overlay", 80);
            overlay.GetComponent<GraphicRaycaster>().enabled = false;

            alarmWash = UiTheme.Block("Alarm", overlay.transform, Color.clear);
            alarmWash.raycastTarget = false;
            UiTheme.Stretch(alarmWash.rectTransform);

            caption = UiTheme.Label("Caption", overlay.transform, 64f, UiTheme.Text, TextAlignmentOptions.BottomLeft, FontStyles.Bold | FontStyles.Italic);
            UiTheme.Place(caption.rectTransform, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(110f, 230f), new Vector2(1200f, 90f));
            captionSub = UiTheme.Label("Caption Sub", overlay.transform, 28f, UiTheme.Muted, TextAlignmentOptions.TopLeft);
            UiTheme.Place(captionSub.rectTransform, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(114f, 180f), new Vector2(1400f, 50f));
            SetCaption("");

            // The cab camera: corner brackets, REC and a clock.
            recFrame = UiTheme.Rect("Cab Camera", overlay.transform);
            UiTheme.Stretch(recFrame, 50f);
            Color bracket = new Color(1f, 1f, 1f, 0.75f);
            foreach (Vector2 corner in new[] { new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, 1f), new Vector2(1f, 1f) })
            {
                Image across = UiTheme.Block("Bracket", recFrame, bracket);
                UiTheme.Place(across.rectTransform, corner, corner, Vector2.zero, new Vector2(90f, 5f));
                Image down = UiTheme.Block("Bracket", recFrame, bracket);
                UiTheme.Place(down.rectTransform, corner, corner, Vector2.zero, new Vector2(5f, 90f));
            }
            recDot = UiTheme.Circle("Rec Dot", recFrame, new Color(1f, 0.12f, 0.1f));
            UiTheme.Place(recDot.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(40f, -40f), new Vector2(30f, 30f));
            TextMeshProUGUI rec = UiTheme.Label("Rec", recFrame, 34f, Color.white, TextAlignmentOptions.Left, FontStyles.Bold);
            UiTheme.Place(rec.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(84f, -34f), new Vector2(200f, 44f));
            rec.text = "REC";
            recClock = UiTheme.Label("Clock", recFrame, 28f, Color.white, TextAlignmentOptions.Right);
            UiTheme.Place(recClock.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-40f, -36f), new Vector2(600f, 40f));
            TextMeshProUGUI tag = UiTheme.Label("Ship Tag", recFrame, 24f, new Color(1f, 1f, 1f, 0.8f), TextAlignmentOptions.Right);
            UiTheme.Place(tag.rectTransform, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-40f, 34f), new Vector2(700f, 36f));
            tag.text = "GRS RUSTY WRENCH  ·  AUTOPILOT: ON  ·  PILOT: TECHNICALLY";
            ShowRec(false);
        }

        private void ShowRec(bool on)
        {
            if (recFrame != null) recFrame.gameObject.SetActive(on);
        }

        private void SetCaption(string heading, string sub = "")
        {
            if (caption != null) caption.text = heading;
            if (captionSub != null) captionSub.text = sub;
        }

        // "1 day ago..." typed on over the ship.
        private IEnumerator Caption(CutscenePlayer p)
        {
            const string heading = "1 day ago...";
            yield return p.WaitStep(1.2f);
            for (int i = 1; i <= heading.Length && !p.Skipping; i++)
            {
                SetCaption(heading.Substring(0, i));
                if (heading[i - 1] != ' ' && heading[i - 1] != '.') Sfx.Play("ui_click", 0.25f, 1.4f);
                yield return new WaitForSeconds(heading[i - 1] == '.' ? 0.28f : 0.09f);
            }
            SetCaption(heading);
            yield return p.WaitStep(0.6f);
            if (Beat == "Exterior") SetCaption(heading, "The GRS Rusty Wrench. One mechanic aboard. Autopilot engaged.");
        }

        // ---------- The cab camera: burgers and booze ----------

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

        private static GameObject Burger(Transform parent)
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

        private static GameObject Bottle(Transform parent, Color glass, float scale)
        {
            var root = new GameObject("Bottle").transform;
            root.SetParent(parent, false);
            root.localScale = Vector3.one * scale;
            Material m = MudArt.Paint(glass, 0.85f);
            Part(PrimitiveType.Cylinder, root, new Vector3(0f, 0f, 0f), new Vector3(0.14f, 0.18f, 0.14f), m);
            Part(PrimitiveType.Sphere, root, new Vector3(0f, 0.18f, 0f), new Vector3(0.14f, 0.07f, 0.14f), m);
            Part(PrimitiveType.Cylinder, root, new Vector3(0f, 0.27f, 0f), new Vector3(0.045f, 0.07f, 0.045f), m);
            Part(PrimitiveType.Cylinder, root, new Vector3(0f, 0.345f, 0f), new Vector3(0.05f, 0.012f, 0.05f), MudArt.Paint(new Color(0.85f, 0.7f, 0.25f), 0.6f));
            Part(PrimitiveType.Cylinder, root, new Vector3(0f, -0.01f, 0f), new Vector3(0.143f, 0.07f, 0.143f), MudArt.Paint(new Color(0.93f, 0.88f, 0.74f), 0.1f));
            return root.gameObject;
        }

        // Bites of burger and swigs from a bottle, in turn, until the cab camera cuts away.
        private IEnumerator Feast(CutscenePlayer p)
        {
            DroneCam drone = p.Drone;
            if (drone == null || drone.FigureArm == null) yield break;
            GameObject burger = Burger(drone.FigureArm);
            burger.transform.localPosition = new Vector3(0f, -0.55f, 0.1f);
            GameObject bottle = Bottle(drone.FigureArm, new Color(0.16f, 0.45f, 0.22f), 0.8f);
            bottle.transform.localPosition = new Vector3(0f, -0.62f, 0.08f);
            bottle.SetActive(false);
            p.Own(burger);
            p.Own(bottle);

            IEnumerator Raise(float from, float to, float seconds)
            {
                for (float t = 0f; t < seconds && Beat == "Dashcam"; t += Time.deltaTime)
                {
                    drone.FigureArmRaise = Mathf.Lerp(from, to, Mathf.SmoothStep(0f, 1f, t / seconds));
                    yield return null;
                }
                drone.FigureArmRaise = to;
            }

            int round = 0;
            while (Beat == "Dashcam" && !p.Skipping)
            {
                bool eat = round % 3 != 2;
                burger.SetActive(eat);
                bottle.SetActive(!eat);
                yield return Raise(10f, eat ? 140f : 155f, 0.45f);
                if (eat)
                    for (int i = 0; i < 2 && Beat == "Dashcam"; i++)
                    {
                        Sfx.Play("mud_splat", 0.3f, 1.7f + Random.value * 0.2f); // munch
                        yield return Raise(140f, 128f, 0.18f);
                        yield return Raise(128f, 140f, 0.18f);
                    }
                else
                {
                    Sfx.Play("flask_glug", 0.7f, 0.95f);
                    for (float t = 0f; t < 0.9f && Beat == "Dashcam"; t += Time.deltaTime) yield return null;
                }
                yield return Raise(eat ? 140f : 155f, 15f, 0.4f);
                if (!eat) Sfx.Play("flask_hiccup", 0.7f);
                for (float t = 0f; t < 0.7f && Beat == "Dashcam"; t += Time.deltaTime) yield return null;
                round++;
            }
            drone.FigureArmRaise = 0f;
            if (burger != null) Destroy(burger);
            if (bottle != null) Destroy(bottle);
        }

        // ---------- The pilot's seat: the big scotch ----------

        private IEnumerator Chug(CutscenePlayer p)
        {
            Camera cam = p.Drone != null ? p.Drone.Camera : null;
            if (cam == null) yield break;
            GameObject scotch = Bottle(cam.transform, new Color(0.78f, 0.47f, 0.12f), 1.25f);
            scotch.name = "Big Scotch";
            p.Own(scotch);
            foreach (Renderer r in scotch.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            Transform t = scotch.transform;
            // Its neck tip (0.35 up its axis, scaled) at the mouth, the bottle tipped up past level.
            Vector3 lowAt = new Vector3(0.42f, -0.75f, 0.75f);
            Quaternion lowTurn = Quaternion.Euler(-15f, 0f, -12f);
            Quaternion upTurn = Quaternion.Euler(-138f, 0f, 8f);
            Vector3 neck = upTurn * Vector3.up * 0.35f * 1.25f;
            Vector3 upAt = new Vector3(0.05f, -0.2f, 0.2f) - neck;
            t.localPosition = lowAt;
            t.localRotation = lowTurn;
            Sfx.Play("flask_uncork", 0.9f);
            yield return p.WaitStep(0.5f);
            for (float s = 0f; s < 0.9f && !p.Skipping; s += Time.deltaTime)
            {
                float k = Mathf.SmoothStep(0f, 1f, s / 0.9f);
                t.localPosition = Vector3.Lerp(lowAt, upAt, k);
                t.localRotation = Quaternion.Slerp(lowTurn, upTurn, k);
                yield return null;
            }
            // Glug, glug, glug: the view tips back and starts to swim.
            for (int i = 0; i < 3 && !p.Skipping; i++)
            {
                Sfx.Play("flask_glug", 1f, 0.9f - i * 0.05f);
                for (float s = 0f; s < 0.75f && !p.Skipping; s += Time.deltaTime)
                {
                    daze = Mathf.MoveTowards(daze, 0.35f + 0.15f * (i + 1), Time.deltaTime * 0.4f);
                    t.localPosition = upAt + new Vector3(0f, Mathf.Sin(s * 18f) * 0.006f, 0f);
                    yield return null;
                }
            }
            for (float s = 0f; s < 0.8f && !p.Skipping; s += Time.deltaTime)
            {
                float k = Mathf.SmoothStep(0f, 1f, s / 0.8f);
                t.localPosition = Vector3.Lerp(upAt, lowAt + Vector3.down * 0.3f, k);
                t.localRotation = Quaternion.Slerp(upTurn, lowTurn, k);
                yield return null;
            }
            Destroy(scotch);
            Sfx.Play("flask_ahh", 1f, 0.9f);
            yield return p.WaitStep(0.7f);
            Sfx.Play("flask_burp", 0.9f, 0.85f);
            yield return p.WaitStep(0.6f);
        }

        // ---------- The planet ----------

        // From the pilot's seat on, the planet swells until it fills the canopy.
        private IEnumerator Approach(CutscenePlayer p)
        {
            float from = approach;
            for (float s = 0f; s < 16f && !p.Skipping; s += Time.deltaTime)
            {
                float k = s / 16f;
                approach = Mathf.Lerp(from, 1f, Mathf.Pow(k, 1.6f));
                if (thrusters != null) thrusters.Main = Mathf.Lerp(0.45f, 0.15f, k); // nobody on the throttle
                yield return null;
            }
            approach = 1f;
        }

        // After the scotch: the view swims harder and harder.
        private IEnumerator Swim(CutscenePlayer p)
        {
            float from = daze;
            for (float s = 0f; s < 8f && !p.Skipping; s += Time.deltaTime)
            {
                daze = Mathf.Lerp(from, 1f, Mathf.SmoothStep(0f, 1f, s / 8f));
                yield return null;
            }
            daze = 1f;
        }

        private IEnumerator Alarm(CutscenePlayer p)
        {
            while (alarm && !p.Skipping)
            {
                Sfx.Play("scanner_ping", 0.7f, 2.1f);
                yield return new WaitForSeconds(0.28f);
                Sfx.Play("scanner_ping", 0.7f, 1.6f);
                yield return new WaitForSeconds(0.5f);
            }
        }

        // Heavy eyelids: the black closes in, opens once, and shuts.
        private IEnumerator Blackout(CutscenePlayer p)
        {
            ScreenFade fade = ScreenFade.Instance;
            yield return p.FadeStep(0.75f, 0.9f);
            yield return p.FadeStep(0.2f, 0.5f);
            yield return p.WaitStep(0.5f);
            Sfx.Play("blackout_whoosh", 0.9f);
            yield return p.FadeStep(1f, 1.1f);
            alarm = false;
            fade.Set(1f);
            yield return p.WaitStep(1.2f);
        }
    }
}
