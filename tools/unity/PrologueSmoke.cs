using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using SignalLost.Cutscenes;
using SignalLost.Player;
using SignalLost.Story;
using SignalLost.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// Batch Play-mode check of the opening (docs/cutscenes.md, 12-06): the Prologue (outside, the cab camera, the pilot's
// seat, the scotch, the planet, the alarm, the blackout) loading the Tutorial, and the Tutorial's burning fall and
// impact before the existing drag-out. -prologueSkip holds Space instead: the Prologue skips into the Tutorial, and the
// fall skips to the wreck.
// Copy into an Editor folder of a disposable project copy (with Scenes/Prologue.unity built):
//   Unity -batchmode -projectPath <temp-project> -executeMethod PrologueSmoke.Start [-prologueSkip] -finaleRender -logFile <log>
// Omit -quit and -nographics (captures go to Logs/Finale_Prologue_*.png). Not a physical-input test.
[InitializeOnLoad]
public static class PrologueSmoke
{
    private const string Key = "PrologueSmoke";
    private const string ScenePath = "Assets/Scenes/Prologue.unity";
    private static readonly List<string> report = new List<string>();
    private static readonly Stack<IEnumerator> steps = new Stack<IEnumerator>();
    private static readonly List<string> errors = new List<string>();
    private static double resume;
    private static bool started;
    private static bool Skip => Array.IndexOf(Environment.GetCommandLineArgs(), "-prologueSkip") >= 0;

    static PrologueSmoke() { EditorApplication.update += Tick; }

    public static void Start()
    {
        string project = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
        if (!Application.isBatchMode || !project.StartsWith(Path.GetFullPath(Path.GetTempPath())))
            throw new InvalidOperationException("Run in a disposable batch-mode project under the system temporary directory.");
        EditorSceneManager.OpenScene(ScenePath);
        SessionState.SetBool(Key, true);
        SessionState.SetFloat(Key + "Time", (float)EditorApplication.timeSinceStartup);
        EditorApplication.EnterPlaymode();
    }

    private static void Tick()
    {
        if (!SessionState.GetBool(Key, false)) return;
        if (EditorApplication.timeSinceStartup - SessionState.GetFloat(Key + "Time", 0) > 400) { Fail(new Exception("Timed out.")); return; }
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
            File.WriteAllLines("Logs/PrologueSmoke.txt", report);
            Debug.Log("PROLOGUE_SMOKE_PASS\n" + string.Join("\n", report));
            EditorApplication.Exit(0);
        }
        catch (Exception ex) { Fail(ex); }
    }

    private static void Fail(Exception ex)
    {
        SessionState.SetBool(Key, false);
        Directory.CreateDirectory("Logs");
        File.WriteAllLines("Logs/PrologueSmoke.txt", report.Concat(new[] { "FAILED: " + ex.Message }));
        Debug.LogError("PROLOGUE_SMOKE_FAIL " + ex + "\n" + string.Join("\n", report));
        EditorApplication.Exit(1);
    }

    private static Transform WreckHull()
    {
        GameObject window = GameObject.Find("Opening - Cockpit Window");
        return window != null ? window.transform.parent : null;
    }

    private static int ShownWreckParts()
    {
        Transform hull = WreckHull();
        return hull == null ? -1 : hull.GetComponentsInChildren<Renderer>().Count(r => r.enabled);
    }

    private static IEnumerator Run()
    {
        Application.logMessageReceived += (message, stack, type) =>
        {
            if ((type == LogType.Exception || type == LogType.Error) && !(message + stack).Contains("SearchDatabase")) errors.Add(message + "\n" + stack);
        };
        yield return 0.5f;
        var prologue = UnityEngine.Object.FindAnyObjectByType<Prologue>();
        Check(prologue != null, "The Prologue scene has its director.");
        Check(prologue.Ship != null && ShipModels.Part(prologue.Ship, "Clutter") != null && ShipModels.Part(prologue.Ship, "Clutter").gameObject.activeInHierarchy,
            "It loads the repaired ship, clutter and all.");
        Check(prologue.Planet != null, "...and a planet ahead.");
        yield return WaitFor(() => Prologue.Beat == "Exterior", 3f, "1. Outside: the ship on autopilot.");

        if (Skip)
        {
            yield return 1.5f;
            CutscenePlayer.SkipCurrent();
            yield return WaitFor(() => SceneManager.GetActiveScene().name == "Tutorial Demo", 10f, "Skipping the Prologue loads the Tutorial.");
            yield return WaitFor(() => CrashFall.Beat == "Sky", 5f, "The Tutorial opens on the fall.");
            Check(ShownWreckParts() == 0, "The wreck is hidden while the ship falls.");
            yield return 1f;
            CutscenePlayer.SkipCurrent();
            yield return WaitFor(() => GameObject.Find("Falling Ship") == null && ShownWreckParts() > 0, 5f, "Skipping the fall puts the wreck back and drops the falling copy.");
            yield return WaitFor(() => !CutscenePlayer.Playing, 10f, "The skip runs to the end of the opening.");
            yield return 2f;
            Check(ShownWreckParts() > 0, "The wreck is still there after waking up.");
            Check(errors.Count == 0, errors.Count == 0 ? "No errors." : "Errors:\n" + string.Join("\n---\n", errors.Take(5)));
            yield break;
        }

        yield return 5.5f;
        TMPro.TMP_Text caption = GameObject.Find("Caption")?.GetComponent<TMPro.TMP_Text>();
        Check(caption != null && caption.text == "1 day ago...", "\"1 day ago...\" over the ship (\"" + (caption != null ? caption.text : "none") + "\").");
        yield return CaptureUi("Prologue_Exterior");
        yield return WaitFor(() => Prologue.Beat == "Dashcam", 6f, "2. The cab camera...");
        yield return 6f;
        Check(GameObject.Find("Burger") != null || GameObject.Find("Bottle") != null, "...the mechanic with a burger or a bottle in hand.");
        yield return CaptureUi("Prologue_Dashcam");
        yield return WaitFor(() => Prologue.Beat == "Cockpit", 14f, "3. The pilot's seat (after 15 s of cab camera).");
        yield return 2f;
        yield return CaptureUi("Prologue_Cockpit");
        yield return WaitFor(() => Prologue.Beat == "Chug", 6f, "The big scotch...");
        yield return 1.7f;
        Check(GameObject.Find("Big Scotch") != null, "...up to the lens.");
        yield return CaptureUi("Prologue_Chug");
        yield return WaitFor(() => Prologue.Beat == "Planet", 10f, "The planet coming up...");
        yield return 4.5f;
        var flask = UnityEngine.Object.FindAnyObjectByType<PlayerFlask>();
        Check(flask != null && flask.ExtraDaze > 0.5f, "...through drunk vision (daze " + (flask != null ? flask.ExtraDaze : 0f).ToString("F2") + ").");
        yield return CaptureUi("Prologue_Planet");
        yield return WaitFor(() => Prologue.Beat == "Alarm", 10f, "The proximity alarm.");
        yield return 1.2f;
        Check(prologue.Closing > 0.8f, "...the planet filling the canopy (" + prologue.Closing.ToString("F2") + ").");
        yield return CaptureUi("Prologue_Alarm");
        yield return WaitFor(() => Prologue.Beat == "Blackout", 10f, "4. The blackout...");
        yield return WaitFor(() => SceneManager.GetActiveScene().name == "Tutorial Demo", 12f, "...then the Tutorial loads.");
        Check(ScreenFade.Instance.Alpha > 0.99f, "...in black.");

        // ---------- The Tutorial's fall ----------
        yield return WaitFor(() => CrashFall.Beat == "Sky", 5f, "The Tutorial opens on the fall: a fireball over the island.");
        Check(GameObject.Find("Falling Ship") != null, "...the falling copy of the ship...");
        Check(ShownWreckParts() == 0, "...with the wreck hidden till it lands.");
        yield return 2.2f;
        yield return CaptureUi("Prologue_FallSky");
        yield return WaitFor(() => CrashFall.Beat == "Chase", 4f, "Chasing it down...");
        yield return 1.8f;
        Transform falling = GameObject.Find("Falling Ship")?.transform;
        Check(falling != null && ShipModels.Part(ShipModels.Find(falling), "Wings And Fin") == null, "...the wings and fin torn off.");
        yield return CaptureUi("Prologue_FallChase");
        yield return WaitFor(() => CrashFall.Beat == "Ground", 5f, "From beside the trench...");
        yield return 1.5f;
        yield return CaptureUi("Prologue_FallGround");
        yield return WaitFor(() => CrashFall.Beat == "Impact", 3f, "...the impact.");
        yield return 0.3f;
        Check(GameObject.Find("Falling Ship") == null && ShownWreckParts() > 0, "The wreck is there now, the falling copy gone.");
        yield return CaptureUi("Prologue_Impact");
        yield return 4.5f;
        Check(CutscenePlayer.Playing && CrashFall.Beat == "", "Then black, and on to the existing orbit of the wreck.");
        yield return CaptureUi("Prologue_Orbit");
        CutscenePlayer.SkipCurrent();
        yield return WaitFor(() => !CutscenePlayer.Playing, 10f, "(Skipped the rest of the opening.)");
        Check(errors.Count == 0, errors.Count == 0 ? "No errors." : "Errors:\n" + string.Join("\n---\n", errors.Take(5)));
    }

    private static IEnumerator WaitFor(Func<bool> condition, float seconds, string message)
    {
        for (float t = 0f; t < seconds && !condition(); t += 0.1f) yield return 0.1f;
        Check(condition(), message);
    }

    private static IEnumerator CaptureUi(string name)
    {
        if (Array.IndexOf(Environment.GetCommandLineArgs(), "-finaleRender") < 0) yield break;
        Camera cam = Camera.main;
        if (cam == null) yield break;
        ShaderUtil.allowAsyncCompilation = false;
        const int width = 1600, height = 900;
        var texture = new RenderTexture(width, height, 24);
        texture.Create();
        var overlays = UnityEngine.Object.FindObjectsByType<Canvas>().Where(c => c.isRootCanvas && c.renderMode == RenderMode.ScreenSpaceOverlay).ToArray();
        foreach (Canvas canvas in overlays)
        {
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = cam;
            canvas.planeDistance = cam.nearClipPlane + 0.002f + 0.0005f * (100 - Mathf.Clamp(canvas.sortingOrder, 0, 99));
        }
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
        foreach (Canvas canvas in overlays) if (canvas != null) { canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.worldCamera = null; }
        UnityEngine.Object.Destroy(texture);
        UnityEngine.Object.Destroy(image);
    }

    private static void Check(bool condition, string message)
    {
        if (!condition) throw new Exception(message);
        report.Add(message);
    }
}
