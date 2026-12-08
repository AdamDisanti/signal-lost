using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using SignalLost.Combat;
using SignalLost.Finale;
using SignalLost.Inventory;
using SignalLost.Player;
using SignalLost.Progression;
using SignalLost.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Batch Play-mode check of the final level's ending cutscenes (docs/cutscenes.md), without playing the whole fight:
// it skips the intro, puts the mech in phase 3, knocks it down, then follows the ending through the fall, the choice
// (spare by default; -endingExecute for the laser), the rebuild, the goodbyes, boarding, the flight and the credits card.
// Copy into an Editor folder of a disposable project copy:
//   Unity -batchmode -projectPath <temp-project> -executeMethod EndingSmoke.Start [-endingExecute] -finaleRender -logFile <log>
// Omit -quit and -nographics (it renders captures to Logs/Finale_Ending_*.png). Not a physical-input test.
[InitializeOnLoad]
public static class EndingSmoke
{
    private const string Key = "EndingSmoke";
    private const string Scene = "Assets/Scenes/Large Areas/Wasteland.unity";
    private static readonly List<string> report = new List<string>();
    private static readonly Stack<IEnumerator> steps = new Stack<IEnumerator>();
    private static readonly List<string> errors = new List<string>();
    private static double resume;
    private static bool started;
    private static bool Execute => Array.IndexOf(Environment.GetCommandLineArgs(), "-endingExecute") >= 0;

    static EndingSmoke() { EditorApplication.update += Tick; }

    // The camp save is shared with the real game (same data folder): set aside here, put back on exit.
    private static string Backup => CampSave.FilePath + ".ending-smoke-backup";

    private static void RestoreSave()
    {
        if (SessionState.GetBool(Key + "HadSave", false) && File.Exists(Backup)) File.Copy(Backup, CampSave.FilePath, true);
        else File.Delete(CampSave.FilePath);
        File.Delete(Backup);
    }

    public static void Start()
    {
        if (File.Exists(CampSave.FilePath)) File.Copy(CampSave.FilePath, Backup, true);
        SessionState.SetBool(Key + "HadSave", File.Exists(CampSave.FilePath));
        File.Delete(CampSave.FilePath);
        EditorSceneManager.OpenScene(Scene);
        SessionState.SetBool(Key, true);
        SessionState.SetFloat(Key + "Time", (float)EditorApplication.timeSinceStartup);
        EditorApplication.EnterPlaymode();
    }

    private static void Tick()
    {
        if (!SessionState.GetBool(Key, false)) return;
        if (EditorApplication.timeSinceStartup - SessionState.GetFloat(Key + "Time", 0) > 480) { Fail(new Exception("Timed out.")); return; }
        if (!EditorApplication.isPlaying || EditorApplication.isCompiling || EditorApplication.timeSinceStartup < resume) return;
        try
        {
            if (!started) { started = true; steps.Push(Run()); }
            while (steps.Count > 0)
            {
                IEnumerator top = steps.Peek();
                if (!top.MoveNext()) { steps.Pop(); continue; }
                if (top.Current is IEnumerator nested) { steps.Push(nested); continue; }
                resume = EditorApplication.timeSinceStartup + (top.Current is float seconds ? seconds : 0);
                return;
            }
            SessionState.SetBool(Key, false);
            Directory.CreateDirectory("Logs");
            File.WriteAllLines("Logs/EndingSmoke.txt", report);
            RestoreSave();
            Debug.Log("ENDING_SMOKE_PASS\n" + string.Join("\n", report));
            EditorApplication.Exit(0);
        }
        catch (Exception ex) { Fail(ex); }
    }

    private static void Fail(Exception ex)
    {
        SessionState.SetBool(Key, false);
        Directory.CreateDirectory("Logs");
        File.WriteAllLines("Logs/EndingSmoke.txt", report.Concat(new[] { "FAILED: " + ex.Message }));
        RestoreSave();
        Debug.LogError("ENDING_SMOKE_FAIL " + ex + "\n" + string.Join("\n", report));
        EditorApplication.Exit(1);
    }

    private static IEnumerator Run()
    {
        Application.logMessageReceived += (message, stack, type) =>
        {
            if ((type == LogType.Exception || type == LogType.Error) && !(message + stack).Contains("SearchDatabase")) errors.Add(message + "\n" + stack);
        };
        MechanicBriefing.Suppressed = true;
        // Every earlier trophy on its stand, as after a full playthrough (the camp in the rebuild shows them).
        for (int stand = 0; stand < CampSave.FinaleStand; stand++)
        {
            Trophy trophy = Trophy.All.FirstOrDefault(t => t.Level == CampSave.LevelOfStand(stand) && !CampSave.IsPlaced(t.Id));
            if (trophy != null) CampSave.Place(trophy.Id, stand);
        }
        yield return 3f;
        var life = UnityEngine.Object.FindAnyObjectByType<PlayerLife>();
        var encounter = UnityEngine.Object.FindAnyObjectByType<FinaleEncounter>();
        CavendishMech mech = encounter.Mech;
        var body = life.GetComponent<CharacterController>();
        body.enabled = false;
        life.transform.position = encounter.transform.position + (life.transform.position - encounter.transform.position).normalized * 25f;
        body.enabled = true;
        yield return WaitFor(() => encounter.Current == FinaleEncounter.State.Intro, 3f, "Walking into the arena starts the intro.");
        encounter.SkipIntro();
        yield return WaitFor(() => mech.Current == CavendishMech.State.Fighting, 6f, "Skipped to the fight.");
        life.Health.Invulnerable = true;
        mech.ResetToPhase(3);
        yield return 1f;
        foreach (FinaleEncounter.Add add in FinaleEncounter.Adds.ToArray()) if (add.Go != null) UnityEngine.Object.Destroy(add.Go);
        mech.Health.Invulnerable = false;
        mech.Health.TakeDamage(mech.Health.Max * 10f, life.gameObject);
        yield return WaitFor(() => encounter.Current == FinaleEncounter.State.Won, 3f, "Phase 3, knocked to zero: the mech goes down.");

        // ---------- The ending (12-06): spare Cavendish, the whale, the rebuild, goodbyes, the flight ----------
        {
            life.Health.Invulnerable = true;
            FinaleEnding ending = encounter.Ending;
            Check(ending != null, "Beating the mech starts the ending.");
            Vector3 mechAt = mech.transform.position;
            yield return WaitFor(() => SignalLost.Cutscenes.CutscenePlayer.Playing && ScreenFade.Instance.Alpha < 0.5f, 8f, "It fades into the ending cutscene.");
            Camera Cam() => Camera.main;
            yield return 1.2f;
            yield return CaptureUi("Ending_Fall", Cam());
            yield return WaitFor(() => !mech.gameObject.activeSelf, 10f, "The mech hits the ground and blows apart.");
            yield return 0.4f;
            yield return CaptureUi("Ending_Explosion", Cam());
            yield return WaitFor(() => SignalLost.Cutscenes.CutscenePlayer.Current != null && SignalLost.Cutscenes.CutscenePlayer.Current.ChoiceShowing != null, 30f,
                "Cavendish crawls out, waving a white flag, and the player has to choose.");
            Check(GameObject.Find("Cavendish (cutscene)") != null && GameObject.Find("White Flag") != null, "Cavendish surrenders (white flag and all).");
            float apart = Vector3.Distance(new Vector3(ending.ParleySpot.x, 0f, ending.ParleySpot.z), new Vector3(mechAt.x, 0f, mechAt.z));
            Check(apart >= 30f, $"They talk away from the wrecked mech, down toward the dock ({apart:0} m from it).");
            yield return CaptureUi("Ending_Choice", Cam());
            if (!Execute)
            {
                Check(SignalLost.Cutscenes.CutscenePlayer.ChooseCurrent(0), "Pressing 1...");
                yield return WaitFor(() => ending.Verdict == 0, 2f, "...spares him.");
                yield return WaitFor(() => ending.Whale != null && ending.Whale.gameObject.activeSelf, 30f, "He sails off on the raft... and the sky whale bursts out of the sea.");
                yield return 3.4f;
                yield return CaptureUi("Ending_Whale", Cam());
                yield return WaitFor(() => ending.CavendishGone, 10f, "It swallows Cavendish and the raft whole.");
            }
            else
            {
                Check(SignalLost.Cutscenes.CutscenePlayer.ChooseCurrent(1), "Pressing 2...");
                yield return WaitFor(() => ending.Verdict == 1, 2f, "...tries to execute him.");
                yield return WaitFor(() => GameObject.Find("Execution Beam") != null, 12f, "The mechanic raises the laser.");
                yield return 0.9f;
                yield return CaptureUi("Ending_Execute", Cam());
                yield return WaitFor(() => GameObject.Find("Dropped White Flag") != null && GameObject.Find("Cavendish (cutscene)") != null, 6f,
                    "...but Cavendish dives clear, leaving his flag in the dirt.");
                yield return WaitFor(() => ending.Aboard, 20f, "He legs it to the raft and casts off.");
                yield return WaitFor(() => GameObject.Find("Missed Shot") != null, 12f, "The mechanic shoots after him...");
                yield return 0.6f;
                yield return CaptureUi("Ending_Shooting", Cam());
                yield return WaitFor(() => GameObject.Find("Missed Shot") == null, 12f, "...every shot wide, until the laser overheats.");
                yield return WaitFor(() => ending.Whale != null && ending.Whale.gameObject.activeSelf, 30f, "The sky whale bursts out of the sea anyway...");
                yield return WaitFor(() => ending.CavendishGone, 10f, "...and swallows Cavendish and the raft whole.");
            }
            yield return WaitFor(() => ending.Current == FinaleEnding.Stage.Rebuild && SignalLost.Cutscenes.CutscenePlayer.Playing, 25f, Execute ? "On to the rebuild." : "Karma is a beach. On to the rebuild.");
            yield return 5.5f;
            yield return CaptureUi("Ending_Timelapse", Cam());
            Check(ending.ScrapHeap != null && ending.ScrapHeap.gameObject.activeSelf, "The mech's parts are hauled into a heap beside the ship.");
            Check(ending.Camp != null && ending.Camp.gameObject.activeSelf, "The crabs put the camp up where the old one was.");
            yield return WaitFor(() => ending.RepairStage >= 1, 15f, "Day one: the wings and fin are fixed.");
            yield return WaitFor(() => ending.RepairStage >= 2, 15f, "Day two: the pods and the dressing.");
            yield return CaptureUi("Ending_Timelapse2", Cam());
            yield return WaitFor(() => ending.Rebuilt, 25f, "Three days and nights later the ship is rebuilt.");
            Check(ending.RepairStage == 3, "Day three: the hull, and she's whole.");
            Transform repaired = ending.RepairedShip;
            Check(repaired != null && repaired.gameObject.activeInHierarchy && SignalLost.Cutscenes.ShipModels.Part(repaired, "Hull Shell") != null,
                "She's the Blender ship now (Model (Repaired)), hull and all.");
            Check(ending.ShipLevel, $"She stands level on her landing legs ({(repaired != null ? Vector3.Angle(repaired.up, Vector3.up) : -1f):0.0} degrees off upright).");
            // 12-06 playtest: the wings had no colliders. Rays straight down at both wing tips must hit the ship.
            Physics.SyncTransforms();
            foreach (float x in new[] { -9.5f, 9.5f })
            {
                Vector3 tip = repaired.TransformPoint(new Vector3(x, 0f, -4.2f));
                bool hit = Physics.RaycastAll(tip + Vector3.up * 20f, Vector3.down, 40f, ~0, QueryTriggerInteraction.Ignore)
                    .Any(h => h.collider.transform.IsChildOf(repaired));
                Check(hit, $"The {(x < 0 ? "port" : "starboard")} wing is solid (a ray down at x {x} hits it).");
            }
            Check(repaired.GetComponentsInChildren<Collider>().Where(c => c.enabled).All(c => !c.transform.IsChildOf(SignalLost.Cutscenes.ShipModels.Part(repaired, "Clutter"))),
                "No colliders on the (cleared) clutter.");
            Transform clutter = SignalLost.Cutscenes.ShipModels.Part(repaired, "Clutter");
            Check(clutter != null && !clutter.gameObject.activeInHierarchy, "The crabs cleared out the bottles and burger boxes.");
            Check(ending.ScrapHeap == null || !ending.ScrapHeap.gameObject.activeSelf, "The mech has been taken apart, piece by piece.");
            Check(ending.IslandDebris.Count > 0 && ending.IslandDebris.All(d => d == null || !d.activeSelf), $"The island's wreckage is cleared away ({ending.IslandDebris.Count} pieces).");
            int stands = ending.Camp != null ? ending.Camp.GetComponentsInChildren<TrophyStand>().Length : 0;
            Check(stands == CampSave.FinaleStand + 1 && ending.FlagStand != null, $"The camp has every level's trophy stands and one more for Cavendish's flag ({stands}).");
            yield return 1f;
            yield return CaptureUi("Ending_Rebuilt", Cam());
            yield return WaitFor(() => ending.Current == FinaleEnding.Stage.Goodbyes && !SignalLost.Cutscenes.CutscenePlayer.Playing, 25f, "Back in play.");
            var interactor = life.GetComponent<PlayerInteractor>();
            Check(PlayerInventory.Current != null && PlayerInventory.Current.HasKeyItem(FinaleEnding.FlagTrophy), "Eugene hands over Cavendish's White Flag.");
            Check(ending.Eugene == null || ending.Eugene.GetComponent<EndingInteraction>() == null, "Thanks wait until the flag is on its stand.");
            for (int i = 0; i < 5 && GameplayOverlay.Current != null && GameplayOverlay.Current.CardOpen; i++) GameplayOverlay.Current.DismissCard();
            Check(ending.FlagStand.Prompt.Contains("Cavendish's White Flag") && ending.FlagStand.Interact(interactor), "E on the new stand: the flag goes on it.");
            Check(CampSave.IsPlaced(FinaleEnding.FlagTrophy), "Cavendish's flag is on display at camp for good.");
            yield return 0.5f;
            var thank = ending.Eugene != null ? ending.Eugene.GetComponent<EndingInteraction>() : null;
            Check(thank != null && thank.Prompt.Contains("Thank") && life.GetComponent<CharacterController>().enabled, "Eugene waits by the ship to be thanked (E), the player free to walk up.");
            yield return CaptureUi("Ending_Goodbyes", Cam());
            Check(thank != null && thank.Interact(null), "E on Eugene: the goodbyes.");
            yield return 3f;
            SignalLost.Cutscenes.CutscenePlayer.SkipCurrent();
            yield return WaitFor(() => ending.Current == FinaleEnding.Stage.Board && !SignalLost.Cutscenes.CutscenePlayer.Playing, 10f, "Goodbyes said: board the ship.");
            var board = ending.Ship != null ? ending.Ship.GetComponent<EndingInteraction>() : null;
            Check(board != null && board.Prompt.Contains("Board") && board.Interact(null), "E on the ship: aboard.");
            yield return 4.5f;
            yield return CaptureUi("Ending_Cockpit", Cam());
            IEnumerator Beat(string beat, float most, string line) => WaitFor(() => ending.FlightBeat == beat, most, line);
            yield return Beat("Countdown", 20f, "Two for the road, then the countdown from the pilot's seat.");
            yield return 6.5f;
            yield return CaptureUi("Ending_Countdown", Cam());
            yield return Beat("LiftOff", 15f, "Lift-off...");
            yield return 2.5f;
            Check(UnityEngine.Object.FindObjectsByType<SignalLost.Cutscenes.ShipThrusters>(FindObjectsSortMode.None).Any(t => t.Lift > 0.5f), "...on the belly's blue thrusters (no fire), the crabs waving.");
            yield return CaptureUi("Ending_TakeOff", Cam());
            yield return Beat("OverCamp", 15f, "She turns and roars out over the camp.");
            yield return 4f;
            yield return CaptureUi("Ending_OverCamp", Cam());
            yield return Beat("Whale", 15f, "Climbing, the sky whale glides past the canopy.");
            yield return 3.5f;
            Check(GameObject.Find("SkyWhale") != null, "...the whale is there.");
            yield return CaptureUi("Ending_WhalePass", Cam());
            yield return Beat("Clouds", 20f, "Up through the clouds...");
            yield return Beat("Space", 15f, "...and out into the black.");
            yield return 2.5f;
            yield return CaptureUi("Ending_Space", Cam());
            yield return Beat("Junk", 15f, "Cavendish's junk, tumbling in orbit.");
            Check(GameObject.Find("Cavendish's Junk") != null && GameObject.Find("Junk Sign") != null, "...with his PROPERTY OF CAVENDISH sign.");
            yield return 2.5f;
            yield return CaptureUi("Ending_Junk", Cam());
            yield return Beat("Sunrise", 20f, "The gravity turn, into a sunrise over the planet's edge.");
            yield return 5f;
            yield return CaptureUi("Ending_Sunrise", Cam());
            yield return WaitFor(() => GameObject.Find("Nav Computer") != null, 20f, "The mechanic plots a course.");
            Check(UnityEngine.Object.FindObjectsByType<SignalLost.Cutscenes.ShipThrusters>(FindObjectsSortMode.None).Any(t => t.Main > 0.5f), "...the main engines burning blue.");
            yield return 2.4f;
            yield return CaptureUi("Ending_Nav", Cam());
            yield return Beat("Warp", 20f, "Warp drive charged: hold on to your hat!");
            yield return 5.6f;
            yield return CaptureUi("Ending_Warp", Cam());
            yield return Beat("Arrival", 15f, "A white-out...");
            yield return WaitFor(() => GameObject.Find("SpaceCasino") != null, 5f, "...and out of it, the Lucky Comet.");
            yield return 2.5f;
            yield return CaptureUi("Ending_Casino", Cam());
            yield return Beat("BarTab", 20f, "On black: the casino's bar tab.");
            yield return 7f;
            Check(GameObject.Find("Bar Tab") != null, "...itemised, with Cavendish's tab on it.");
            yield return CaptureUi("Ending_BarTab", Cam());
            yield return 6f;
            Check(ending.ReceiptWaiting && GameObject.Find("Bar Tab") != null && ending.Current != FinaleEnding.Stage.Credits,
                "The bar tab stays up, waiting for a key (12-06).");
            yield return CaptureUi("Ending_BarTabWaiting", Cam());
            ending.ContinueFromReceipt();
            yield return WaitFor(() => ending.Current == FinaleEnding.Stage.Credits, 5f, "A key: on to the credits.");
            yield return 1.5f;
            Check(ScreenFade.Instance.Alpha > 0.99f, "...and fade to black for the credits.");
            yield return CaptureUi("Ending_Credits", Cam());
            // The credit cards (Adam, 12-07): title, "Developed by" with the team, the school and course, then the wait.
            var captionField = typeof(ScreenFade).GetField("title", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            var subField = typeof(ScreenFade).GetField("subtitle", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            var seen = new List<string>();
            bool capturedTeam = false;
            for (float t = 0f; t < 20f; t += 0.25f)
            {
                string heading = ((TMPro.TextMeshProUGUI)captionField.GetValue(ScreenFade.Instance)).text;
                string sub = ((TMPro.TextMeshProUGUI)subField.GetValue(ScreenFade.Instance)).text;
                string card = heading + " | " + sub;
                if (heading != "" && (seen.Count == 0 || seen[seen.Count - 1] != card)) seen.Add(card);
                if (heading == "Developed by" && !capturedTeam) { capturedTeam = true; yield return CaptureUi("Ending_CreditsTeam", Cam()); }
                if (heading == "Thanks for playing") break;
                yield return 0.25f;
            }
            report.Add("  cards: " + string.Join("  /  ", seen));
            Check(seen.Any(c => c.StartsWith("Signal Lost")), "A title card: Signal Lost.");
            Check(seen.Any(c => c.StartsWith("Developed by") && SignalLost.Finale.Credits.Names.All(c.Contains)), "\"Developed by\" with all five names.");
            Check(seen.Any(c => c == "University of Central Florida | AI For Game Programming"), "The school and course card.");
            Check(seen.Count > 0 && seen[seen.Count - 1].StartsWith("Thanks for playing") && !seen.Any(c => c.Contains("[insert")),
                "It ends on \"Thanks for playing\", waiting for a key; no placeholder left.");
            Check(errors.Count == 0, errors.Count == 0 ? "No errors in the ending." : "Errors in the ending:\n" + string.Join("\n---\n", errors.Take(5)));
            ScreenFade.Instance.Set(0f);
            ScreenFade.Instance.SetCaption("");
        }

    }

    private static IEnumerator WaitFor(Func<bool> condition, float seconds, string message)
    {
        for (float t = 0f; t < seconds && !condition(); t += 0.1f) yield return 0.1f;
        Check(condition(), message);
    }

    private static IEnumerator CaptureUi(string name, Camera cam)
    {
        Camera shot = Camera.main != null ? Camera.main : cam;
        var switched = new List<Canvas>();
        foreach (Canvas canvas in UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsInactive.Exclude))
        {
            if (!canvas.isRootCanvas || canvas.renderMode != RenderMode.ScreenSpaceOverlay) continue;
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = shot;
            // Right at the near plane, so the world can't cover it (higher sorting orders nearer).
            canvas.planeDistance = shot.nearClipPlane + 0.002f + 0.0005f * (100 - Mathf.Clamp(canvas.sortingOrder, 0, 99));
            switched.Add(canvas);
        }
        yield return Capture(name, shot);
        foreach (Canvas canvas in switched) if (canvas != null) canvas.renderMode = RenderMode.ScreenSpaceOverlay;
    }

    private static IEnumerator Capture(string name, Camera cam)
    {
        if (Array.IndexOf(Environment.GetCommandLineArgs(), "-finaleRender") < 0) yield break;
        ShaderUtil.allowAsyncCompilation = false;
        const int width = 1600, height = 900;
        var texture = new RenderTexture(width, height, 24);
        texture.Create();
        var overlays = UnityEngine.Object.FindObjectsByType<Canvas>().Where(c => c.isRootCanvas && c.renderMode == RenderMode.ScreenSpaceOverlay).ToArray();
        RenderTexture old = cam.targetTexture;
        cam.targetTexture = texture;
        foreach (Canvas canvas in overlays) { canvas.renderMode = RenderMode.ScreenSpaceCamera; canvas.worldCamera = cam; canvas.planeDistance = cam.nearClipPlane + 0.02f; }
        yield return null;
        yield return null;
        Canvas.ForceUpdateCanvases();
        UnityEngine.Rendering.RenderPipeline.SubmitRenderRequest(cam, new UnityEngine.Rendering.RenderPipeline.StandardRequest { destination = texture });
        RenderTexture active = RenderTexture.active;
        RenderTexture.active = texture;
        var image = new Texture2D(width, height, TextureFormat.RGB24, false);
        image.ReadPixels(new Rect(0, 0, width, height), 0, 0);
        image.Apply();
        Directory.CreateDirectory("Logs");
        File.WriteAllBytes("Logs/Finale_" + name + ".png", image.EncodeToPNG());
        RenderTexture.active = active;
        foreach (Canvas canvas in overlays) { canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.worldCamera = null; }
        cam.targetTexture = old;
        UnityEngine.Object.Destroy(texture);
        UnityEngine.Object.Destroy(image);
    }

    private static void Check(bool condition, string message)
    {
        if (!condition) throw new Exception(message);
        report.Add(message);
    }

}
