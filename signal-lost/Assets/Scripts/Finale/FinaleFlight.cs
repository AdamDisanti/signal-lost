using System.Collections;
using System.Collections.Generic;
using SignalLost.Audio;
using SignalLost.Cutscenes;
using SignalLost.Effects;
using SignalLost.Mudlands;
using SignalLost.Player;
using SignalLost.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SignalLost.Finale
{
    /// <summary>
    /// The flight home (12-06, Adam: "like Subnautica's ending"; a close adaptation, docs/cutscenes.md): two for the road
    /// on the dashcam; the countdown from the pilot's seat; lift-off on the belly thrusters while the crabs wave; over the
    /// camp; the sky whale gliding past the canopy; up through the clouds into black; Cavendish's junk in orbit; a gravity
    /// turn into a sunrise over the planet's edge; the course to the Lucky Comet; a blue warp and a white-out; arrival;
    /// the casino's bar tab on black; credits.
    /// </summary>
    public sealed partial class FinaleEnding
    {
        /// <summary>
        /// The flight's beat, for tests: Board, Countdown, LiftOff, OverCamp, Whale, Clouds, Space, Junk, Sunrise, Nav,
        /// Warp, Arrival, BarTab, Credits.
        /// </summary>
        public string FlightBeat { get; private set; } = "";

        /// <summary>The bar tab is up, waiting for any key before the credits.</summary>
        public bool ReceiptWaiting { get; private set; }
        private bool continueFromReceipt;

        /// <summary>Testing: as if a key were pressed on the bar tab.</summary>
        public void ContinueFromReceipt() => continueFromReceipt = true;

        private static bool AnyKeyDown()
        {
            var keyboard = UnityEngine.InputSystem.Keyboard.current;
            var mouse = UnityEngine.InputSystem.Mouse.current;
            var pad = UnityEngine.InputSystem.Gamepad.current;
            return (keyboard != null && keyboard.anyKey.wasPressedThisFrame) ||
                   (mouse != null && (mouse.leftButton.wasPressedThisFrame || mouse.rightButton.wasPressedThisFrame)) ||
                   (pad != null && (pad.buttonSouth.wasPressedThisFrame || pad.startButton.wasPressedThisFrame));
        }

        private Transform flyer;
        private Vector3 launchPad, flightFront = Vector3.forward, flightSide = Vector3.right, spaceAt, planetAt, sunDir = Vector3.forward;
        private bool lifted, climbing, coasting;
        private Image whiteOut;
        private TextMeshProUGUI bigNumber;
        private Transform sunBall, planet;

        private Vector3 Fly() => flyer != null ? flyer.position : launchPad;
        private Vector3 FlyForward() => flyer != null ? flyer.forward : flightFront;

        private IEnumerator Flight()
        {
            if (repaired == null && burnt != null) repaired = ShipModels.Find(burnt.parent);
            launchPad = ship != null ? ship.position : transform.position;
            flightFront = ship != null ? Flat(ship.forward) : Vector3.forward;
            flightSide = Vector3.Cross(Vector3.up, flightFront);
            Vector3 shipAt = launchPad, front = flightFront, side = flightSide;
            Bounds hull = ShipBounds();
            Vector3 cockpit = hull.center + front * hull.extents.magnitude * 0.42f + Vector3.up * hull.extents.y * 0.35f;
            // In the Blender ship: on the cockpit floor in front of the seat, seen from the dashcam (as in the opening).
            Transform eye = ShipModels.Socket(repaired, "Pilot Eye"), dashcam = ShipModels.Socket(repaired, "Dashcam");
            if (eye != null) cockpit = eye.position - repaired.up * 1.44f + repaired.forward * 0.4f;
            // The cab camera (as the Prologue's): over the dash, level with his face.
            Vector3 CockpitCam() => dashcam != null ? ShipModels.CabCamera(repaired) : p0().Player.transform.position + p0().Player.transform.forward * 2.6f + Vector3.up * 1.4f;
            Vector3 CockpitLook() => p0().Player.transform.position + (repaired != null ? repaired.up : Vector3.up) * (dashcam != null ? 1.15f : 1.2f);
            CutsceneMechanic pilot = null;
            // In flight: the pilot's own eyes in the flying copy, looking out over the nose.
            Vector3 EyeAt()
            {
                Transform e = ShipModels.Socket(ShipModels.Find(flyer), "Pilot Eye");
                return e != null ? e.position : Fly() + Vector3.up * 3.7f + FlyForward() * 6f;
            }
            Vector3 EyeLook() => EyeAt() + FlyForward() * 12f - (flyer != null ? flyer.up : Vector3.up) * 1.1f;
            Vector3 campAt = camp != null ? camp.transform.position : shipAt + front * 120f;
            Vector3 fromCamp = Flat(campAt - shipAt);
            if (fromCamp.sqrMagnitude < 0.01f) fromCamp = front;
            Transform casino = null;
            GameObject flask = null;
            FlightBeat = "Board";

            Cutscene flight = Cutscene.Make("Ending: the flight")
                .Shot(() => shipAt + side * 16f + front * 6f + Vector3.up * 4f, () => hull.center, 50f)
                .Move(() => p0().Player.transform, () => shipAt + side * 3.5f + front * 2f, 2.2f)
                .FadeOut(0.5f)
                .Add(p =>
                {
                    // A flying copy of the ship (the real one is static scenery); the real one hides.
                    if (ship != null)
                    {
                        flyer = CutsceneActor.Puppet(p, ship.gameObject, ship.position, ship.rotation, "Ship (flight)").transform;
                        flyer.position = ship.position;
                        foreach (ParticleSystem ps in flyer.GetComponentsInChildren<ParticleSystem>(true)) ps.gameObject.SetActive(false);
                        foreach (Renderer r in ship.GetComponentsInChildren<Renderer>()) r.enabled = false;
                        flyerThrusters = ShipThrusters.Attach(ShipModels.Find(flyer));
                    }
                    BuildOverlay(p);
                    // Into the cockpit.
                    CutsceneActor.PlacePlayer(p, cockpit, cockpit + front * 3f);
                    p.Player.transform.position = cockpit;
                    return null;
                })
                .Add(p =>
                {
                    // The rigged mechanic (12-06 playtest: the drone figure's stiff arm missed his mouth), with the scotch.
                    var hat = p.Player != null ? p.Player.GetComponent<SignalLost.Player.PropellerHat>() : null;
                    pilot = CutsceneMechanic.Spawn(p, p.Player.transform.position, Quaternion.LookRotation(front), hat != null && hat.Owned);
                    if (pilot != null) pilot.Hold(CutsceneMechanic.Prop.Scotch);
                    return null;
                })
                .Inside(CockpitCam, CockpitLook, dashcam != null ? 62f : 50f, showPlayer: false)
                .FadeIn(0.5f)
                .Say("Mechanic", "Right then. One for the road.", 2.2f)
                .Run(p => pilot != null ? PilotSwigs(p, pilot) : Swigs(p, f => flask = f))
                .Say("Mechanic", "Ahh. Okay. Two for the road. Let's go home.", 2.6f)
                // The countdown, from the pilot's seat.
                .Do(() => { FlightBeat = "Countdown"; if (flask != null) Destroy(flask); if (pilot != null) Destroy(pilot.gameObject); })
                .Inside(EyeAt, EyeLook, 72f, showPlayer: false)
                .Say("Ship", "Launch sequence engaged. All systems are... technically go.", 2.8f)
                .Say("Mechanic", "Technically. My favourite kind of go.", 2.2f)
                .Run(Countdown)
                // Lift-off, behind the crabs waving her off.
                .Do(() => FlightBeat = "LiftOff")
                // Low behind the crabs, so they wave in the foreground as she rises past them.
                .Shot(() => CutsceneActor.Ground(shipAt + front * 34f + side * 6f) + Vector3.up * 1.6f, () => shipAt + front * 6f + Vector3.up * 9f, 60f, showPlayer: false)
                .Together(CrewWave)
                .Together(LiftOff)
                .Say("Eugene", "Go get 'em, pal! And don't forget to write!", 2.4f)
                .Run(p => Until(p, () => lifted, 6f))
                // Over the camp they put back up.
                .Do(() => FlightBeat = "OverCamp")
                .Shot(() => CutsceneActor.Ground(campAt + fromCamp * 12f + Vector3.Cross(Vector3.up, fromCamp) * 4f) + Vector3.up * 1.6f, () => Fly() + Vector3.up * 3f, 60f, showPlayer: false)
                .Run(p => OverCamp(p, campAt))
                // The sky whale, gliding past the canopy.
                .Do(() => FlightBeat = "Whale")
                .Inside(EyeAt, () => EyeAt() + FlyForward() * 12f + (flyer != null ? flyer.up : Vector3.up) * 1.2f, 72f, showPlayer: false)
                .Together(Climb)
                .Together(WhalePass)
                .Wait(1.6f)
                .Say("Mechanic", "Whoa! ...Hey there, big fella.", 2.2f)
                .Say("Mechanic", "Thanks for taking out the trash.", 2.4f)
                .Wait(0.6f)
                // Up through the clouds and out into the black.
                .Do(() => FlightBeat = "Clouds")
                .Run(Clouds)
                .Do(() => FlightBeat = "Space")
                .Shot(() => Fly() - FlyForward() * 30f + flightSide * 9f + Vector3.up * 6f, () => Fly() + FlyForward() * 12f, 55f, showPlayer: false)
                .Together(Coast)
                .Run(p => FadeWhite(p, 0f, 1.4f))
                .Say("Mechanic", "Space. Sweet, empty, capybara-free space.", 2.8f)
                // Cavendish's junk.
                .Do(() => FlightBeat = "Junk")
                .Add(p => { SpawnJunk(p); return null; })
                .Shot(() => Fly() - FlyForward() * 16f + flightSide * 11f + Vector3.up * 4f, () => Fly() + FlyForward() * 40f, 60f, showPlayer: false)
                .Wait(1.2f)
                .Say("Mechanic", "...Mostly empty. Is that Cavendish's junk?!", 2.6f)
                .Say("Mechanic", "He's been dumping it in orbit. Of course he has.", 2.8f)
                // The gravity turn, into a sunrise over the planet's edge.
                .Do(() => FlightBeat = "Sunrise")
                .Add(p => { PlaceSun(p); return null; })
                .Shot(() => Fly() + flightSide * 42f - FlyForward() * 26f + Vector3.up * 5f, () => Fly() + sunDir * 140f, 50f, showPlayer: false)
                .Together(Sunrise)
                .Wait(2.2f)
                .Say("Mechanic", "...Now that's a sunrise.", 2.8f)
                .Wait(1.6f)
                .Do(() => FlightBeat = "Nav")
                .Run(p => NavScreen(p))
                .Say("Mechanic", "Course set: the Lucky Comet. Let's see if my luck's better than my landings.")
                // The warp.
                .Do(() => FlightBeat = "Warp")
                .Shot(() => Fly() - FlyForward() * 26f + Vector3.up * 7f + flightSide * 4f, () => Fly() + FlyForward() * 20f, 55f, showPlayer: false)
                .Say("Ship", "Warp drive charged.", 1.8f)
                .Say("Mechanic", "Hold on to your hat!", 1.6f)
                .Run(Warp)
                // Out of the white: the Lucky Comet.
                .Do(() => FlightBeat = "Arrival")
                .Add(p =>
                {
                    coasting = false;
                    // Three jumps away: the planet and its sun are gone.
                    if (sunBall != null) sunBall.gameObject.SetActive(false);
                    if (planet != null) planet.gameObject.SetActive(false);
                    Vector3 there = spaceAt + Vector3.up * 3000f;
                    p.Own(EndingProps.Stars(there, 1200f, 1500).gameObject);
                    casino = EndingProps.Load("SpaceCasino");
                    if (casino != null)
                    {
                        p.Own(casino.gameObject);
                        casino.position = there + flightFront * 300f + Vector3.up * 40f;
                        casino.rotation = Quaternion.Euler(18f, 0f, 8f);
                    }
                    if (flyer != null) flyer.SetPositionAndRotation(there, Quaternion.LookRotation(flightFront));
                    if (flyerThrusters != null) flyerThrusters.Main = 0.5f;
                    return null;
                })
                .Shot(() => Fly() - flightFront * 30f + Vector3.up * 14f + flightSide * 20f, () => casino != null ? casino.position : Fly() + flightFront * 200f, 55f, showPlayer: false)
                .Together(p => Orbit(p, flyer, () => casino != null ? casino.position : Fly() + flightFront * 300f))
                .Run(p => FadeWhite(p, 0f, 1.4f))
                .Say("Mechanic", "The Lucky Comet. Tonight, my luck changes.", 3f)
                .Wait(2.4f)
                .FadeOut(1f)
                // The tab.
                .Do(() => FlightBeat = "BarTab")
                .Run(BarTab)
                .Do(() => { Current = Stage.Credits; FlightBeat = "Credits"; })
                .Add(p => { p.KeepBlackAtEnd(); return null; });
            bool done = false;
            flight.Play(() => done = true);
            yield return new WaitUntil(() => done);
            // The credits roll up over black (12-07); any key skips to the end. Then "Thanks for playing", and any key goes
            // back to the title screen.
            ScreenFade.Instance.Set(1f);
            ScreenFade.Instance.SetCaption("");
            yield return RollCredits();
            ScreenFade.Instance.SetCaption("Thanks for playing", "Press any key");
            yield return new WaitForSecondsRealtime(1.5f);
            while (!AnyKeyDown()) yield return null;
            ScreenFade.Instance.SetCaption("");
            if (Application.CanStreamedLevelBeLoaded("MainMenu")) UnityEngine.SceneManagement.SceneManager.LoadScene("MainMenu");
        }

        // ---------- The credits (12-07) ----------

        /// <summary>The credits are rolling (for tests).</summary>
        public bool CreditsRolling { get; private set; }

        /// <summary>Testing: as if a key were pressed during the credits (skips to the end).</summary>
        public void SkipCredits() => skipCredits = true;
        private bool skipCredits;

        // The team and roles are docs/team.md's; the asset notes are docs/assets.md's. Keep them in step with those files.
        private static readonly string[] CreditLines =
        {
            "<size=96><b>SIGNAL LOST</b></size>",
            "",
            "",
            Heading("The Team"),
            Role("Project Lead, Architecture and Integration"), "Adam Disanti", "",
            Role("Mechanics and Core Gameplay"), "Amanda Go", "Movement, scanner and healing", "",
            Role("Mechanics and Core Gameplay"), "Christian Reyes", "Combat, enemy AI, quests and the merchant", "",
            Role("Level Design"), "Lawson Gober", "",
            Role("Art and UI Design"), "Nicole Langel",
            "",
            "",
            Heading("Starring"),
            "The Mechanic",
            "Cavendish",
            "Eugene, the merchant crab",
            "The Bucket Brothers",
            "Doris, Marshal Mo and Old Gus",
            "Vrenn, the bounty hunter",
            "and every boss who got knocked flat",
            "",
            "",
            Heading("Made With"),
            "Unity 6 and the Universal Render Pipeline",
            "Blender",
            "TextMesh Pro (Unity Technologies)",
            "Liberation Sans, SIL Open Font License 1.1",
            "",
            "Models, textures, sound effects and code made for Signal Lost,",
            "with AI assistance. No third-party asset packs.",
            "",
            "",
            Heading("Thanks"),
            "To everyone who playtested,",
            "and to you, for playing.",
            "",
            "",
            "<size=40><color=#BDC9E6>No capybaras were harmed. Cavendish's bar tab remains unpaid.</color></size>",
        };

        private static string Heading(string text) => "<size=46><color=#FF9E38><b>" + text.ToUpperInvariant() + "</b></color></size>";
        private static string Role(string text) => "<size=30><color=#BDC9E6>" + text + "</color></size>";

        private IEnumerator RollCredits()
        {
            CreditsRolling = true;
            skipCredits = false;
            Canvas canvas = UiTheme.CreateCanvas("Credits", 86);
            canvas.GetComponent<GraphicRaycaster>().enabled = false;
            Image black = UiTheme.Block("Black", canvas.transform, Color.black);
            black.raycastTarget = false;
            UiTheme.Stretch(black.rectTransform);
            TextMeshProUGUI roll = UiTheme.Label("Roll", canvas.transform, 38f, UiTheme.Text, TextAlignmentOptions.Top);
            roll.raycastTarget = false;
            roll.richText = true;
            roll.lineSpacing = 12f;
            roll.text = string.Join("\n", CreditLines);
            var rect = roll.rectTransform;
            // Anchored to the bottom of the screen, it starts just below it and climbs until its last line has gone off the top.
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0f);
            rect.pivot = new Vector2(0.5f, 1f);
            rect.sizeDelta = new Vector2(1500f, 100f);
            roll.ForceMeshUpdate();
            float height = roll.preferredHeight;
            rect.sizeDelta = new Vector2(1500f, height);
            float screen = ((RectTransform)canvas.transform).rect.height;
            float from = 0f, to = screen + height, speed = 70f; // canvas units a second
            yield return new WaitForSecondsRealtime(0.5f);
            for (float y = from; y < to && !skipCredits; y += speed * Time.unscaledDeltaTime)
            {
                rect.anchoredPosition = new Vector2(0f, y);
                if (AnyKeyDown()) break;
                yield return null;
            }
            Destroy(canvas.gameObject);
            CreditsRolling = false;
            yield return null; // so the key that skipped doesn't also leave the thanks card
        }

        private static IEnumerator Until(CutscenePlayer p, System.Func<bool> ready, float most)
        {
            for (float t = 0f; t < most && !p.Skipping && !ready(); t += Time.deltaTime) yield return null;
        }

        // ---------- The overlay: the white-out and the countdown ----------

        private void BuildOverlay(CutscenePlayer p)
        {
            Canvas canvas = UiTheme.CreateCanvas("Flight Overlay", 84);
            canvas.GetComponent<GraphicRaycaster>().enabled = false;
            p.Own(canvas.gameObject);
            whiteOut = UiTheme.Block("White", canvas.transform, new Color(1f, 1f, 1f, 0f));
            whiteOut.raycastTarget = false;
            UiTheme.Stretch(whiteOut.rectTransform);
            bigNumber = UiTheme.Label("Countdown", canvas.transform, 150f, ShipThrusters.Energy, TextAlignmentOptions.Center, FontStyles.Bold);
            UiTheme.Place(bigNumber.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 60f), new Vector2(900f, 200f));
            bigNumber.text = "";
        }

        private void SetWhite(float alpha)
        {
            if (whiteOut != null) whiteOut.color = new Color(1f, 1f, 1f, Mathf.Clamp01(alpha));
        }

        private float White => whiteOut != null ? whiteOut.color.a : 0f;

        private IEnumerator FadeWhite(CutscenePlayer p, float to, float seconds)
        {
            float from = White;
            for (float t = 0f; t < seconds && !p.Skipping; t += Time.deltaTime)
            {
                SetWhite(Mathf.Lerp(from, to, Mathf.SmoothStep(0f, 1f, t / seconds)));
                yield return null;
            }
            SetWhite(to);
        }

        // ---------- Countdown and lift-off ----------

        private IEnumerator Countdown(CutscenePlayer p)
        {
            for (int n = 5; n >= 1 && !p.Skipping; n--)
            {
                if (bigNumber != null) bigNumber.text = n.ToString();
                Sfx.Play("scanner_ping", 0.8f, 0.85f + (5 - n) * 0.07f);
                if (flyerThrusters != null) { flyerThrusters.Lift = 0.1f + (5 - n) * 0.07f; flyerThrusters.Main = 0.1f; }
                CameraShake.Add(0.04f * (6 - n));
                yield return p.WaitStep(0.9f);
            }
            if (bigNumber != null) bigNumber.text = "";
            Sfx.Play("rev", 1f, 0.55f);
            Sfx.Play("laser_charge_full", 0.7f, 0.6f);
            yield return p.WaitStep(0.3f);
        }

        private IEnumerator LiftOff(CutscenePlayer p)
        {
            lifted = false;
            if (flyer == null) { lifted = true; yield break; }
            Vector3 from = flyer.position;
            if (flyerThrusters != null) { flyerThrusters.Lift = 1f; flyerThrusters.Main = 0.2f; }
            Sfx.PlayAt("rev", from, 1f, 0.5f, 300f);
            for (float t = 0f; t < 4f && !p.Skipping; t += Time.deltaTime)
            {
                float k = t / 4f;
                flyer.position = from + Vector3.up * (22f * Mathf.SmoothStep(0f, 1f, k)) + Random.insideUnitSphere * 0.04f * (1f - k);
                CameraShake.Add(Time.deltaTime * 0.35f * (1f - k));
                if (t < 2.6f) ParticleBurst.Spawn(ParticleBurst.Kind.Sand, from + Flat(Random.insideUnitSphere) * 8f, Vector3.up + Random.insideUnitSphere * 0.5f, 2, 1.6f, 4f, 70f);
                yield return null;
            }
            if (p.Skipping) flyer.position = from + Vector3.up * 22f;
            lifted = true;
        }

        // The crabs (Eugene and the cousins) turn to the ship and hop up and down, waving their claws.
        private IEnumerator CrewWave(CutscenePlayer p)
        {
            var rest = new List<Vector3>();
            foreach (Transform c in crew) rest.Add(c != null ? c.position : Vector3.zero);
            Sfx.Play("crab_cheer", 0.9f);
            float cheerAt = 2.5f;
            for (float t = 0f; t < 9f && !p.Skipping; t += Time.deltaTime)
            {
                for (int i = 0; i < crew.Count; i++)
                {
                    if (crew[i] == null) continue;
                    crew[i].position = rest[i] + Vector3.up * Mathf.Abs(Mathf.Sin(t * 6f + i * 0.9f)) * 0.45f;
                    Vector3 look = Flat(Fly() - rest[i]);
                    if (look.sqrMagnitude > 0.01f)
                        crew[i].rotation = Quaternion.LookRotation(look) * Quaternion.Euler(0f, Mathf.Sin(t * 9f + i) * 18f, 0f);
                }
                if (t > cheerAt) { Sfx.Play("crab_cheer", 0.7f, Random.Range(0.9f, 1.2f)); cheerAt += 2.5f; }
                yield return null;
            }
            for (int i = 0; i < crew.Count; i++) if (crew[i] != null) crew[i].position = rest[i];
        }

        // She turns toward the camp, the mains light, and she roars out over it, climbing.
        private IEnumerator OverCamp(CutscenePlayer p, Vector3 campAt)
        {
            if (flyer == null) yield break;
            Vector3 dir = Flat(campAt - flyer.position);
            if (dir.sqrMagnitude < 0.01f) dir = flightFront;
            Quaternion start = flyer.rotation, toward = Quaternion.LookRotation(dir);
            for (float t = 0f; t < 1.5f && !p.Skipping; t += Time.deltaTime)
            {
                flyer.rotation = Quaternion.Slerp(start, toward, Mathf.SmoothStep(0f, 1f, t / 1.5f));
                yield return null;
            }
            flyer.rotation = toward;
            Sfx.PlayAt("laser_slam", flyer.position, 1f, 0.5f, 500f);
            Sfx.Play("crab_cheer", 0.9f);
            float speed = 5f;
            for (float t = 0f; t < 4.5f && !p.Skipping; t += Time.deltaTime)
            {
                float k = t / 4.5f;
                if (flyerThrusters != null) { flyerThrusters.Main = 1f; flyerThrusters.Lift = 1f - k; }
                speed = Mathf.Lerp(5f, 70f, k * k);
                flyer.rotation = toward * Quaternion.Euler(-20f * Mathf.SmoothStep(0f, 1f, k), 0f, 0f);
                flyer.position += flyer.forward * speed * Time.deltaTime + Vector3.up * 3f * Time.deltaTime;
                yield return null;
            }
            climbing = true;
        }

        // Up and up at full burn (in the background until the clouds).
        private IEnumerator Climb(CutscenePlayer p)
        {
            climbing = true;
            if (flyer == null) yield break;
            Quaternion level = Quaternion.LookRotation(Flat(flyer.forward));
            float pitch = Mathf.Asin(Mathf.Clamp(flyer.forward.y, -1f, 1f)) * Mathf.Rad2Deg; // nose up, in degrees
            while (climbing && flyer != null)
            {
                pitch = Mathf.MoveTowards(pitch, 35f, 6f * Time.deltaTime);
                flyer.rotation = level * Quaternion.Euler(-pitch, 0f, 0f);
                flyer.position += flyer.forward * 70f * Time.deltaTime;
                if (flyerThrusters != null) { flyerThrusters.Main = 1f; flyerThrusters.Lift = 0f; }
                yield return null;
            }
        }

        // The sky whale crosses the view ahead, wings beating, and lets out a low song.
        private IEnumerator WhalePass(CutscenePlayer p)
        {
            Transform w = EndingProps.Load("SkyWhale");
            if (w == null || flyer == null) yield break;
            p.Own(w.gameObject);
            w.localScale = Vector3.one * 1.1f;
            Transform wingL = EndingProps.Find(w, "WingL"), wingR = EndingProps.Find(w, "WingR"), tail = EndingProps.Find(w, "Tail");
            Quaternion lRest = wingL != null ? wingL.localRotation : Quaternion.identity, rRest = wingR != null ? wingR.localRotation : Quaternion.identity;
            Quaternion tRest = tail != null ? tail.localRotation : Quaternion.identity;
            Vector3 from = new Vector3(60f, 2f, 80f), to = new Vector3(-85f, 9f, 66f); // in the ship's frame
            Sfx.Play("turtle_whistle", 0.8f, 0.4f);
            const float seconds = 7.5f;
            for (float t = 0f; t < seconds && !p.Skipping && flyer != null; t += Time.deltaTime)
            {
                Vector3 local = Vector3.Lerp(from, to, t / seconds);
                w.position = flyer.TransformPoint(local);
                w.rotation = Quaternion.LookRotation(flyer.TransformDirection(new Vector3(-1f, 0.08f, 0.2f)), Vector3.up);
                float flap = Mathf.Sin(t * 2.4f) * 26f;
                if (wingL != null) wingL.localRotation = lRest * Quaternion.AngleAxis(flap, Vector3.forward);
                if (wingR != null) wingR.localRotation = rRest * Quaternion.AngleAxis(-flap, Vector3.forward);
                if (tail != null) tail.localRotation = tRest * Quaternion.AngleAxis(Mathf.Sin(t * 1.8f) * 14f, Vector3.right);
                if (t > 3f && t - Time.deltaTime <= 3f) Sfx.Play("turtle_whistle", 0.7f, 0.33f);
                yield return null;
            }
            w.gameObject.SetActive(false);
        }

        // Cloud banks rush past the canopy and white it out; out the top, it's black and full of stars.
        private IEnumerator Clouds(CutscenePlayer p)
        {
            var puffs = new List<GameObject>();
            if (flyer != null)
            {
                Material cloud = MudArt.Clear(new Color(1f, 1f, 1f, 0.5f), 0.4f);
                for (int i = 0; i < 40; i++)
                {
                    GameObject puff = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                    Destroy(puff.GetComponent<Collider>());
                    puff.name = "Cloud";
                    puff.GetComponent<Renderer>().sharedMaterial = cloud;
                    puff.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    puff.transform.position = flyer.position + flyer.forward * (70f + i * 6f) + flyer.right * Random.Range(-45f, 45f) + flyer.up * Random.Range(-25f, 25f);
                    puff.transform.localScale = new Vector3(Random.Range(18f, 40f), Random.Range(8f, 16f), Random.Range(18f, 40f));
                    p.Own(puff);
                    puffs.Add(puff);
                }
            }
            Sfx.Play("blackout_whoosh", 1f, 0.7f);
            Sfx.Play("amb_wind", 0.8f, 1.3f);
            for (float t = 0f; t < 3.2f && !p.Skipping; t += Time.deltaTime)
            {
                SetWhite(Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(1.2f, 3.1f, t)) * 0.97f);
                CameraShake.Add(Time.deltaTime * 0.25f);
                yield return null;
            }
            SetWhite(0.97f);
            climbing = false;
            foreach (GameObject puff in puffs) if (puff != null) Destroy(puff);
            EnterSpace(p);
        }

        // One for the road, and another: the scotch to his lips twice (CabSwig), with the old swig's sounds.
        private static IEnumerator PilotSwigs(CutscenePlayer p, CutsceneMechanic pilot)
        {
            Sfx.Play("flask_uncork", 0.8f);
            for (int i = 0; i < 2 && !p.Skipping; i++)
            {
                pilot.Play("CabSwig", 0.2f);
                float length = pilot.Length("CabSwig");
                bool glugged = false;
                for (float t = 0f; t < length - 0.2f && !p.Skipping; t += Time.deltaTime)
                {
                    if (!glugged && t > 0.45f) { glugged = true; Sfx.Play("flask_glug", 0.9f, 1f - i * 0.05f); }
                    yield return null;
                }
                pilot.Play("CabIdle", 0.25f);
                yield return p.WaitStep(0.3f);
            }
            Sfx.Play("flask_ahh", 0.9f);
            yield return p.WaitStep(0.6f);
            Sfx.Play("flask_burp", 0.8f);
        }

        private const float PlanetRadius = 4000f, PlanetDrop = 4600f;

        // Stars spread far out (behind the planet's edge) need to be bigger to read.
        private static ParticleSystem BigStars(ParticleSystem stars, float scale)
        {
            var all = new ParticleSystem.Particle[stars.particleCount];
            int n = stars.GetParticles(all);
            for (int i = 0; i < n; i++) all[i].startSize *= scale;
            stars.SetParticles(all, n);
            return stars;
        }

        private void EnterSpace(CutscenePlayer p)
        {
            RenderSettings.fog = false;
            FindSky();
            spaceAt = launchPad + Vector3.up * 2600f;
            // A big planet a good way down, so its edge lies low and wide ahead, as from orbit.
            planetAt = spaceAt + Vector3.down * PlanetDrop + flightFront * 1500f;
            p.Own(BigStars(EndingProps.Stars(spaceAt, 7000f, 2200), 4f).gameObject);
            planet = EndingProps.Planet(planetAt, PlanetRadius, new Color(0.16f, 0.42f, 0.62f), new Color(0.55f, 0.47f, 0.3f));
            p.Own(planet.gameObject);
            // Home, the Wasteland, below and behind; the other islands spread ahead toward the edge.
            EndingProps.FaceIsland(planet, "Wasteland", (spaceAt - flightFront * 1200f) - planetAt, 0f, -flightFront);
            if (flyer != null) flyer.SetPositionAndRotation(spaceAt, Quaternion.LookRotation(flightFront) * Quaternion.Euler(-28f, 0f, 0f));
            if (flyerThrusters != null) { flyerThrusters.Main = 0.7f; flyerThrusters.Lift = 0f; }
            if (p.Drone != null && p.Drone.Camera != null)
            {
                p.Drone.Camera.clearFlags = CameraClearFlags.SolidColor;
                p.Drone.Camera.backgroundColor = Color.black;
                p.Drone.Camera.farClipPlane = Mathf.Max(p.Drone.Camera.farClipPlane, 16000f);
            }
        }

        // In orbit: she coasts on, easing level (the gravity turn), until the warp.
        private IEnumerator Coast(CutscenePlayer p)
        {
            coasting = true;
            while (coasting && flyer != null)
            {
                Quaternion level = Quaternion.LookRotation(flightFront);
                flyer.rotation = Quaternion.Slerp(flyer.rotation, level, 1f - Mathf.Exp(-0.35f * Time.deltaTime));
                flyer.position += flyer.forward * 14f * Time.deltaTime;
                if (flyerThrusters != null) flyerThrusters.Main = 0.6f;
                yield return null;
            }
        }

        // ---------- Cavendish's junk ----------

        private void SpawnJunk(CutscenePlayer p)
        {
            if (flyer == null) return;
            var rng = new System.Random(612);
            float R(float a, float b) => a + (float)rng.NextDouble() * (b - a);
            Material crate = MudArt.Paint(new Color(0.62f, 0.45f, 0.26f), 0.1f), rust = MudArt.Paint(new Color(0.5f, 0.27f, 0.14f), 0.2f);
            Material metal = MudArt.Paint(new Color(0.55f, 0.57f, 0.6f), 0.5f), cloth = MudArt.Paint(new Color(0.96f, 0.95f, 0.9f), 0.1f);
            Material teal = MudArt.Paint(new Color(0.2f, 0.55f, 0.55f), 0.3f);
            GameObject Piece(PrimitiveType shape, Vector3 size, Material m, Transform parent = null, Vector3 local = default)
            {
                GameObject go = GameObject.CreatePrimitive(shape);
                Destroy(go.GetComponent<Collider>());
                go.GetComponent<Renderer>().sharedMaterial = m;
                if (parent != null) { go.transform.SetParent(parent, false); go.transform.localPosition = local; }
                go.transform.localScale = size;
                return go;
            }
            var root = new GameObject("Cavendish's Junk").transform;
            p.Own(root.gameObject);
            for (int i = 0; i < 24; i++)
            {
                var piece = new GameObject("Junk " + i).transform;
                piece.SetParent(root, false);
                piece.position = flyer.position + flightFront * R(30f, 170f) + flightSide * R(-20f, 20f) * (i % 2 == 0 ? 1f : 0.5f) + Vector3.up * R(-9f, 12f);
                piece.rotation = Random.rotation;
                switch (i % 6)
                {
                    case 0: Piece(PrimitiveType.Cube, Vector3.one * R(1.2f, 2.2f), crate, piece); break;
                    case 1: Piece(PrimitiveType.Cylinder, new Vector3(0.9f, 0.7f, 0.9f), rust, piece); break;
                    case 2: Piece(PrimitiveType.Cube, new Vector3(R(2f, 3.5f), 0.12f, R(1.2f, 2f)), metal, piece); break;
                    case 3:
                        // A crate flying his white flag.
                        Piece(PrimitiveType.Cube, Vector3.one * 1.6f, crate, piece);
                        Piece(PrimitiveType.Cylinder, new Vector3(0.06f, 1.2f, 0.06f), metal, piece, new Vector3(0f, 1.9f, 0f));
                        Piece(PrimitiveType.Cube, new Vector3(0.9f, 0.55f, 0.03f), cloth, piece, new Vector3(0.48f, 2.7f, 0f));
                        break;
                    case 4: Piece(PrimitiveType.Sphere, new Vector3(1.4f, 0.8f, 1.1f), teal, piece); break; // a deflated pool float
                    default: Piece(PrimitiveType.Cube, new Vector3(0.5f, 1.8f, 0.5f), metal, piece); break;
                }
                StartCoroutine(Tumble(p, piece, Random.onUnitSphere * R(20f, 70f), Random.insideUnitSphere * 0.6f));
            }
            // His sign, drifting by the ship's path.
            var sign = new GameObject("Junk Sign").transform;
            sign.SetParent(root, false);
            sign.position = flyer.position + flightFront * 55f + flightSide * 7f + Vector3.up * 2.5f;
            sign.rotation = Quaternion.LookRotation(-flightFront) * Quaternion.Euler(0f, -25f, 12f);
            Piece(PrimitiveType.Cube, new Vector3(5.4f, 2.2f, 0.12f), crate, sign);
            var text = new GameObject("Text").AddComponent<TextMeshPro>();
            text.transform.SetParent(sign, false);
            text.transform.localPosition = new Vector3(0f, 0f, -0.08f);
            text.text = "PROPERTY OF\n<b>CAVENDISH</b>\n<size=60%>KEEP OFF. THIS MEANS YOU, MECHANIC.</size>";
            text.fontSize = 6f;
            text.alignment = TextAlignmentOptions.Center;
            text.color = new Color(0.15f, 0.08f, 0.04f);
            text.rectTransform.sizeDelta = new Vector2(5.2f, 2.1f);
            StartCoroutine(Tumble(p, sign, new Vector3(0f, 6f, 4f), Vector3.zero));
        }

        private static IEnumerator Tumble(CutscenePlayer p, Transform piece, Vector3 spin, Vector3 drift)
        {
            while (piece != null && p != null)
            {
                piece.Rotate(spin * Time.deltaTime, Space.World);
                piece.position += drift * Time.deltaTime;
                yield return null;
            }
        }

        // ---------- The sunrise ----------

        // The sun, just under the planet's edge as seen from the ship, ahead.
        private void PlaceSun(CutscenePlayer p)
        {
            Vector3 at = Fly();
            Vector3 toCentre = planetAt - at;
            float d = toCentre.magnitude;
            // The horizon ahead: the tangent from the ship to the planet, in the plane of "down to the planet" and "ahead".
            float dip = Mathf.Asin(Mathf.Clamp01(PlanetRadius / d)) * Mathf.Rad2Deg;
            Vector3 down = toCentre / d;
            Vector3 axis = Vector3.Cross(down, flightFront).normalized;
            Vector3 horizon = Quaternion.AngleAxis(-dip, axis) * down;
            if (Vector3.Dot(horizon, flightFront) < 0f) horizon = Quaternion.AngleAxis(dip, axis) * down;
            sunDir = horizon;
            var root = new GameObject("Sun (sunrise)").transform;
            p.Own(root.gameObject);
            GameObject ball = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Destroy(ball.GetComponent<Collider>());
            ball.transform.SetParent(root, false);
            ball.transform.localScale = Vector3.one * 700f;
            ball.GetComponent<Renderer>().sharedMaterial = MudArt.Glow(new Color(1f, 0.93f, 0.78f), 12f);
            // The glare round it: one big additive glow billboard (the stars' material), riding with the sun.
            var glare = new GameObject("Glare").AddComponent<ParticleSystem>();
            glare.transform.SetParent(root, false);
            glare.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = glare.main;
            main.loop = false;
            main.playOnAwake = false;
            main.startLifetime = 100000f;
            main.startSpeed = 0f;
            main.maxParticles = 2;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            var emission = glare.emission;
            emission.enabled = false;
            var shape = glare.shape;
            shape.enabled = false;
            var glareRenderer = glare.GetComponent<ParticleSystemRenderer>();
            glareRenderer.sharedMaterial = EffectMaterials.Additive(EffectMaterials.Look.Glow);
            glareRenderer.maxParticleSize = 10f;
            glare.Emit(new ParticleSystem.EmitParams { position = Vector3.zero, startSize = 4200f, startColor = new Color(1f, 0.78f, 0.5f, 0.9f), startLifetime = 100000f }, 1);
            glare.Emit(new ParticleSystem.EmitParams { position = Vector3.zero, startSize = 1500f, startColor = new Color(1f, 0.95f, 0.85f, 1f), startLifetime = 100000f }, 1);
            ball.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            sunBall = root;
            SunAt(-2.5f);
        }

        // The sun's height over the planet's edge, in degrees seen from the ship.
        private void SunAt(float degrees)
        {
            if (sunBall == null) return;
            Vector3 raised = (sunDir + Vector3.up * Mathf.Tan(degrees * Mathf.Deg2Rad)).normalized;
            sunBall.position = Fly() + raised * 11000f;
            if (sun != null)
            {
                sun.transform.rotation = Quaternion.LookRotation(-raised);
                sun.intensity = Mathf.Lerp(0.15f, Mathf.Max(1f, sunIntensity), Mathf.InverseLerp(-1.5f, 2f, degrees));
                sun.color = Color.Lerp(new Color(1f, 0.7f, 0.45f), Color.white, Mathf.InverseLerp(0f, 5f, degrees));
            }
        }

        private IEnumerator Sunrise(CutscenePlayer p)
        {
            bool flashed = false;
            for (float t = 0f; t < 9f && !p.Skipping; t += Time.deltaTime)
            {
                float degrees = Mathf.Lerp(-2.5f, 5f, Mathf.SmoothStep(0f, 1f, t / 9f));
                SunAt(degrees);
                // The first light over the edge: a bright flash.
                if (!flashed && degrees > -0.4f) { flashed = true; SetWhite(0.35f); Sfx.Play("crystal_ding", 0.6f, 0.6f); }
                else if (flashed) SetWhite(Mathf.MoveTowards(White, 0f, Time.deltaTime * 0.35f));
                yield return null;
            }
            SetWhite(0f);
        }

        // ---------- The warp ----------

        private IEnumerator Warp(CutscenePlayer p)
        {
            coasting = false;
            if (flyerThrusters != null) flyerThrusters.Main = 1f;
            Sfx.Play("laser_charge", 0.9f, 0.6f);
            var streaks = new List<LineRenderer>();
            Material glow = MudArt.Glow(ShipThrusters.Energy, 4f), white = MudArt.Glow(new Color(0.85f, 0.97f, 1f), 5f);
            var root = new GameObject("Warp Streaks").transform;
            p.Own(root.gameObject);
            for (int i = 0; i < 80; i++)
            {
                var line = new GameObject("Streak").AddComponent<LineRenderer>();
                line.transform.SetParent(root, false);
                line.sharedMaterial = i % 3 == 0 ? white : glow;
                line.widthMultiplier = Random.Range(0.08f, 0.25f);
                line.positionCount = 2;
                line.useWorldSpace = true;
                line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                streaks.Add(line);
            }
            var lanes = new List<Vector3>();
            for (int i = 0; i < streaks.Count; i++)
            {
                float a = Random.value * Mathf.PI * 2f, r = Random.Range(7f, 38f);
                lanes.Add(new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, Random.Range(-40f, 320f)));
            }
            float speed = 0f;
            bool widened = false;
            for (float t = 0f; t < 4f && !p.Skipping && flyer != null; t += Time.deltaTime)
            {
                float k = t / 4f;
                speed = Mathf.Lerp(0f, 700f, k * k);
                flyer.position += flyer.forward * (14f + speed * 0.06f) * Time.deltaTime;
                for (int i = 0; i < streaks.Count; i++)
                {
                    Vector3 lane = lanes[i];
                    lane.z -= speed * Time.deltaTime;
                    if (lane.z < -60f) lane.z += 380f;
                    lanes[i] = lane;
                    float length = 1f + speed * 0.06f;
                    streaks[i].SetPosition(0, flyer.TransformPoint(lane));
                    streaks[i].SetPosition(1, flyer.TransformPoint(lane + Vector3.forward * length));
                    streaks[i].enabled = k > 0.08f;
                }
                // Blue sparks crackling over the hull, more and more.
                int sparks = Mathf.CeilToInt(k * 6f);
                for (int s = 0; s < sparks; s++)
                    ParticleBurst.Spawn(ParticleBurst.Kind.Sparks, flyer.TransformPoint(new Vector3(Random.Range(-10f, 10f), Random.Range(1f, 6f), Random.Range(-11f, 13f))),
                        Random.onUnitSphere, 4, 0.12f, 9f, 80f, Color.Lerp(ShipThrusters.Energy, Color.white, Random.value * 0.6f));
                CameraShake.Add(Time.deltaTime * 0.5f * k);
                if (!widened && k > 0.4f)
                {
                    widened = true;
                    p.Camera(new DroneCam.Shot
                    {
                        Position = () => Fly() - FlyForward() * 22f + Vector3.up * 5f, Focus = () => Fly() + FlyForward() * 30f, FieldOfView = 105f,
                        Cut = false, Follow = 1.2f, ShowFigure = false, KeepAboveGround = false, Unscaled = false, Orbit = 0f,
                    });
                    Sfx.Play("warp_in", 1f, 0.8f);
                }
                if (k > 0.8f) SetWhite(Mathf.InverseLerp(0.8f, 1f, k));
                yield return null;
            }
            Sfx.Play("laser_slam", 1f, 0.7f);
            Sfx.Play("warp_in", 1f, 1.2f);
            SetWhite(1f);
            Destroy(root.gameObject);
            yield return p.WaitStep(0.9f);
        }

        // ---------- The bar tab ----------

        // On black: the Lucky Comet has kept the mechanic's tab, and it has grown.
        private IEnumerator BarTab(CutscenePlayer p)
        {
            Canvas canvas = UiTheme.CreateCanvas("Bar Tab", 85);
            canvas.GetComponent<GraphicRaycaster>().enabled = false;
            p.Own(canvas.gameObject);
            var root = (RectTransform)canvas.transform;
            Color ink = new Color(0.16f, 0.12f, 0.1f), paper = new Color(0.95f, 0.93f, 0.86f);
            RectTransform slip = UiTheme.Place(UiTheme.Rect("Slip", root), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(900f, 860f));
            slip.localRotation = Quaternion.Euler(0f, 0f, 1.2f);
            UiTheme.Stretch(UiTheme.Block("Paper", slip, paper).rectTransform);
            TextMeshProUGUI Line(string name, string text, float size, float y, TextAlignmentOptions align, FontStyles style = FontStyles.Normal, float x = 0f, float width = 820f)
            {
                TextMeshProUGUI label = UiTheme.Label(name, slip, size, ink, align, style);
                UiTheme.Place(label.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(x, y), new Vector2(width, size * 1.6f));
                label.text = text;
                return label;
            }
            Line("Casino", "THE LUCKY COMET", 54f, -60f, TextAlignmentOptions.Center, FontStyles.Bold);
            Line("Strap", "Space Casino & Lounge  -  open all cycles", 24f, -120f, TextAlignmentOptions.Center, FontStyles.Italic);
            Line("Welcome", "WELCOME BACK, MECHANIC!  Your tab, as you left it:", 28f, -185f, TextAlignmentOptions.Center, FontStyles.Bold);
            string[,] items =
            {
                { "Scotch (house), 212 glasses", "4,240 cr" },
                { "Scotch (the good stuff), 1 bottle, \"borrowed\"", "900 cr" },
                { "Karaoke damages: \"Fly Me to the Moon\", nine times", "1,350 cr" },
                { "Cavendish's tab (you co-signed, apparently)", "61,000 cr" },
                { "Interest, three years", "yes" },
            };
            var shown = new List<TextMeshProUGUI>();
            for (int i = 0; i < items.GetLength(0); i++)
            {
                float y = -265f - i * 62f;
                shown.Add(Line("Item " + i, items[i, 0], 27f, y, TextAlignmentOptions.Left, FontStyles.Normal, -90f, 640f));
                shown.Add(Line("Amount " + i, items[i, 1], 27f, y, TextAlignmentOptions.Right, FontStyles.Bold, 290f, 220f));
            }
            TextMeshProUGUI rule = Line("Rule", "- - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -", 24f, -580f, TextAlignmentOptions.Center);
            TextMeshProUGUI total = Line("Total", "TOTAL DUE ON ARRIVAL:   67,490 cr + yes", 34f, -625f, TextAlignmentOptions.Center, FontStyles.Bold);
            TextMeshProUGUI footer = Line("Footer", "Your usual stool is ready.\nPlease do not land on the roulette tables again.", 24f, -720f, TextAlignmentOptions.Center, FontStyles.Italic);
            TextMeshProUGUI stamp = UiTheme.Label("Stamp", slip, 92f, new Color(0.8f, 0.12f, 0.1f, 0.85f), TextAlignmentOptions.Center, FontStyles.Bold);
            UiTheme.Place(stamp.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(200f, -335f), new Vector2(700f, 130f));
            stamp.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 12f);
            stamp.text = "OVERDUE";
            foreach (TextMeshProUGUI t in shown) t.enabled = false;
            rule.enabled = total.enabled = footer.enabled = stamp.enabled = false;
            Sfx.Play("shop_bell", 0.8f);
            yield return p.WaitStep(1.2f);
            for (int i = 0; i < shown.Count; i += 2)
            {
                shown[i].enabled = shown[i + 1].enabled = true;
                Sfx.Play("shop_chaching", 0.55f, 0.9f + i * 0.04f);
                yield return p.WaitStep(0.7f);
            }
            rule.enabled = total.enabled = true;
            Sfx.Play("shop_chaching", 0.9f, 0.7f);
            yield return p.WaitStep(1.2f);
            stamp.enabled = true;
            Sfx.Play("gong", 0.7f, 1.2f);
            yield return p.WaitStep(0.8f);
            footer.enabled = true;
            yield return p.WaitStep(1.2f);
            // It stays up until any key (Adam, 12-06), with a faint hint fading in under the slip.
            TextMeshProUGUI press = UiTheme.Label("Press Any Key", root, 26f, new Color(1f, 1f, 1f, 0f), TextAlignmentOptions.Center);
            UiTheme.Place(press.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 70f), new Vector2(600f, 40f));
            press.text = "Press any key";
            ReceiptWaiting = true;
            continueFromReceipt = false;
            for (float t = 0f; !p.Skipping && !continueFromReceipt && !AnyKeyDown(); t += Time.unscaledDeltaTime)
            {
                press.color = new Color(1f, 1f, 1f, Mathf.Clamp01(t / 1.5f) * (0.45f + 0.15f * Mathf.Sin(t * 2.5f)));
                yield return null;
            }
            ReceiptWaiting = false;
            Destroy(canvas.gameObject);
        }
    }
}
