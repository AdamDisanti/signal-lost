using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using SignalLost.Combat;
using SignalLost.Finale;
using SignalLost.Player;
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

    public static void Start()
    {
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
                yield return WaitFor(() => ending.Verdict == 1, 2f, "...executes him.");
                yield return WaitFor(() => GameObject.Find("Execution Beam") != null, 12f, "The mechanic raises the laser.");
                yield return 0.9f;
                yield return CaptureUi("Ending_Execute", Cam());
                yield return WaitFor(() => ending.CavendishGone && GameObject.Find("Cavendish (cutscene)") == null, 6f, "The beam vaporises Cavendish.");
            }
            yield return WaitFor(() => ending.Current == FinaleEnding.Stage.Rebuild && SignalLost.Cutscenes.CutscenePlayer.Playing, 25f, Execute ? "On to the rebuild." : "Karma is a beach. On to the rebuild.");
            yield return 5.5f;
            yield return CaptureUi("Ending_Timelapse", Cam());
            yield return WaitFor(() => ending.Rebuilt, 25f, "Three days and nights later the ship is rebuilt.");
            yield return 1f;
            yield return CaptureUi("Ending_Rebuilt", Cam());
            yield return WaitFor(() => ending.Current == FinaleEnding.Stage.Goodbyes && !SignalLost.Cutscenes.CutscenePlayer.Playing, 25f, "Back in play: thank Eugene and the cousins.");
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
            yield return 7.5f;
            yield return CaptureUi("Ending_TakeOff", Cam());
            yield return WaitFor(() => GameObject.Find("Nav Computer") != null, 30f, "Out in space, the mechanic plots a course.");
            yield return 2.4f;
            yield return CaptureUi("Ending_Nav", Cam());
            yield return WaitFor(() => GameObject.Find("SpaceCasino") != null, 15f, "The space casino comes into view.");
            yield return 2.5f;
            yield return CaptureUi("Ending_Casino", Cam());
            yield return WaitFor(() => ending.Current == FinaleEnding.Stage.Credits, 20f, "Into orbit round it...");
            yield return 1.5f;
            Check(ScreenFade.Instance.Alpha > 0.99f, "...and fade to black: [insert credits].");
            yield return CaptureUi("Ending_Credits", Cam());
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
