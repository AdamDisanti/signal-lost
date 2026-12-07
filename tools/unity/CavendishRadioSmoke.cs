using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using SignalLost.Inventory;
using SignalLost.NPC;
using SignalLost.Progression;
using SignalLost.UI;
using SignalLost.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Scratch-project-only smoke test (12-07): talking to Cavendish over the radio (R) from far away in the Mudlands, his
// reminders as radio subtitles, the camp's trophy reminder, and the boat refusing to sail with a trophy in the pockets.
// Saves Logs/Radio_Hint.png and Logs/Radio_Popup.png. Backs up and restores the camp save (the runner restores the folder).
[InitializeOnLoad]
public static class CavendishRadioSmoke
{
    const string Key = "SignalLost.CavendishRadioSmoke";
    static readonly StringBuilder log = new StringBuilder();
    static string Backup => SignalLost.Progression.CampSave.FilePath + ".radio-smoke-backup";
    static int errors;

    static CavendishRadioSmoke() { EditorApplication.update += Tick; }

    public static void Start()
    {
        string project = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
        string temp = Path.GetFullPath(Path.GetTempPath()).TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;
        if (!Application.isBatchMode || !project.StartsWith(temp, StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Run this test only in a disposable batch-mode project under the system temp directory.");
        SessionState.SetBool(Key + "HadSave", File.Exists(SignalLost.Progression.CampSave.FilePath));
        if (File.Exists(SignalLost.Progression.CampSave.FilePath)) File.Copy(SignalLost.Progression.CampSave.FilePath, Backup, true);
        SignalLost.Progression.CampSave.Clear();
        EditorSceneManager.OpenScene("Assets/Scenes/Large Areas/Mudlands.unity");
        SessionState.SetInt(Key, 1);
        SessionState.SetFloat(Key + "Start", (float)EditorApplication.timeSinceStartup);
        EditorApplication.EnterPlaymode();
    }

    static IEnumerator<bool> run;
    static void Tick()
    {
        int state = SessionState.GetInt(Key, 0);
        if (state == 0 || state == 3) return;
        if (EditorApplication.timeSinceStartup - SessionState.GetFloat(Key + "Start", 0) > 240) { Fail(new Exception("Timed out.")); return; }
        if (!EditorApplication.isPlaying || EditorApplication.isCompiling) return;
        if (state == 1)
        {
            SessionState.SetInt(Key, 2);
            Application.logMessageReceived += (m, s, t) => { if (t == LogType.Exception && !(s ?? "").Contains("Search")) { errors++; log.AppendLine("ERROR: " + m); } };
            run = Run();
        }
        try { if (run != null && !run.MoveNext()) { run = null; Finish(); } }
        catch (Exception error) { run = null; Fail(error); }
    }

    static double waitUntil;
    static IEnumerable<bool> Wait(double seconds)
    {
        waitUntil = EditorApplication.timeSinceStartup + seconds;
        while (EditorApplication.timeSinceStartup < waitUntil) yield return true;
    }

    static void Check(bool ok, string what)
    {
        if (!ok) throw new Exception("FAILED: " + what);
        log.AppendLine(what);
    }

    static void Teleport(GameObject player, Vector3 to)
    {
        var controller = player.GetComponent<CharacterController>();
        if (controller != null) controller.enabled = false;
        player.transform.position = to;
        if (controller != null) controller.enabled = true;
    }

    static string SubtitleText()
    {
        var field = typeof(DialogueUi).GetField("subtitleText", BindingFlags.NonPublic | BindingFlags.Instance);
        return (field.GetValue(DialogueUi.Instance) as TMPro.TextMeshProUGUI)?.text ?? "";
    }

    static IEnumerator<bool> Run()
    {
        foreach (bool _ in Wait(6)) yield return true;
        GameObject player = PlayerInventory.Current != null ? PlayerInventory.Current.gameObject : null;
        Check(player != null, "The Mudlands has a player.");
        var story = UnityEngine.Object.FindAnyObjectByType<SignalLost.Mudlands.MudlandsStory>();
        Check(story != null && story.Current == SignalLost.Mudlands.MudlandsStory.Step.Arrive, $"The Mudlands story starts at Arrive ({story?.Current}).");
        NpcActor cavendish = CavendishRadio.Reachable;
        Check(cavendish != null, "The radio can reach Cavendish.");
        Check(SignalLost.Core.KeyBindings.Find("radio")?.Default == "<Keyboard>/r", "The radio is on R (rebindable).");

        // Far away from him.
        Vector3 away = cavendish.transform.position + Vector3.right * 60f;
        if (Physics.Raycast(away + Vector3.up * 200f, Vector3.down, out RaycastHit ground, 400f, ~0, QueryTriggerInteraction.Ignore)) away = ground.point + Vector3.up * 1f;
        Teleport(player, away);
        foreach (bool _ in Wait(1.5)) yield return true;
        float distance = Vector3.Distance(player.transform.position, cavendish.transform.position);
        Check(distance > 30f, $"The mechanic is {distance:0} m from Cavendish.");
        Check(CavendishRadio.HintShowing, "The HUD shows the radio hint.");
        log.AppendLine("  news showing: " + CavendishRadio.NewsShowing);
        Capture("Radio_Hint");

        Check(CavendishRadio.Call(), "Radioing him works.");
        foreach (bool _ in Wait(1.0)) yield return true;
        DialogueUi ui = DialogueUi.Instance;
        Check(ui.PopupOpen && ui.RadioCall, "His popup opens over the radio, and stays open far away.");
        Capture("Radio_Popup");
        for (int i = 0; i < 40 && ui.PopupOpen; i++)
        {
            ui.Advance();
            ui.Advance();
            foreach (bool _ in Wait(0.15)) yield return true;
        }
        Check(!ui.PopupOpen, "Read to the end.");
        foreach (bool _ in Wait(0.5)) yield return true;
        Check(story.Current != SignalLost.Mudlands.MudlandsStory.Step.Arrive, $"The talk moved the story on, as walking up would ({story.Current}).");

        // A reminder: his speech bubble, as a radio subtitle.
        var before = story.Current;
        Check(CavendishRadio.Call(), "Radioing him again.");
        foreach (bool _ in Wait(0.5)) yield return true;
        string subtitle = SubtitleText();
        log.AppendLine("  subtitle: " + subtitle);
        Check(ui.PopupOpen ? ui.RadioCall : subtitle.Contains("(radio)"), "His reply reaches the player (a radio popup or a radio subtitle).");
        if (ui.PopupOpen) ui.CloseAll();
        foreach (bool _ in Wait(0.5)) yield return true;

        // A trophy in the pockets: reminded at camp, and the boat won't sail with it.
        var pockets = PlayerInventory.Current;
        pockets.AddKeyItem(KeyItems.KartWheel);
        Check(TrophyReminder.Unplaced(pockets).Count == 1, "Carrying the Kart Wheel, not yet on a stand.");
        TrophyStand stand = UnityEngine.Object.FindObjectsByType<TrophyStand>(FindObjectsInactive.Exclude)
            .FirstOrDefault(s => CampSave.LevelOfStand(s.Index) == CampLevel.Mudlands && s.TrophyId == null);
        Check(stand != null, "The Mudlands has an empty stand at camp.");
        Teleport(player, stand.transform.position + stand.transform.forward * 2.5f + Vector3.up * 0.5f);
        foreach (bool _ in Wait(1.5)) yield return true;
        Check(TrophyReminder.Reminded(KeyItems.KartWheel), $"Back at camp: Cavendish says to put it on the rack ({SubtitleText()}).");

        DockBoat boat = UnityEngine.Object.FindObjectsByType<DockBoat>(FindObjectsInactive.Exclude).FirstOrDefault(b => b.Dock != null && b.Dock.Departs);
        Check(boat != null, "The Mudlands has a departure boat.");
        StageProgress.ClearStage(boat.Dock.RequiredStage, null);
        Check(boat.Dock.IsOpen, "The boat is open to sail (the stage cleared for the test).");
        var interactor = player.GetComponent<SignalLost.Player.PlayerInteractor>();
        boat.Interact(interactor);
        foreach (bool _ in Wait(0.3)) yield return true;
        Check(!IslandVoyage.InProgress, "With the trophy still in the pockets, the boat won't sail.");
        Check(stand.Interact(interactor) && CampSave.IsPlaced(KeyItems.KartWheel), "The trophy goes on the stand.");
        Check(TrophyReminder.Unplaced(pockets).Count == 0, "Nothing left to place.");
        Check(errors == 0, "No exceptions.");
        boat.Interact(interactor);
        Check(IslandVoyage.InProgress, "Now the boat sails.");
    }

    static void Capture(string name)
    {
        Camera camera = Camera.main;
        if (camera == null) { log.AppendLine("  (no main camera for " + name + ")"); return; }
        var rt = new RenderTexture(1600, 900, 24, RenderTextureFormat.ARGB32);
        RenderTexture before = camera.targetTexture;
        camera.targetTexture = rt;
        // Overlay canvases aren't in a camera render: put them in front of the camera for the shot.
        var switched = new List<Canvas>();
        foreach (Canvas canvas in UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsInactive.Exclude))
        {
            if (!canvas.isRootCanvas || canvas.renderMode != RenderMode.ScreenSpaceOverlay) continue;
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = camera;
            canvas.planeDistance = camera.nearClipPlane + 0.002f + 0.0005f * (100 - Mathf.Clamp(canvas.sortingOrder, 0, 99));
            switched.Add(canvas);
        }
        Canvas.ForceUpdateCanvases();
        camera.Render();
        camera.targetTexture = before;
        foreach (Canvas canvas in switched) if (canvas != null) canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        RenderTexture.active = rt;
        var tex = new Texture2D(1600, 900, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, 1600, 900), 0, 0);
        tex.Apply();
        RenderTexture.active = null;
        rt.Release();
        File.WriteAllBytes("Logs/" + name + ".png", tex.EncodeToPNG());
        log.AppendLine("  captured Logs/" + name + ".png");
    }

    static void Finish()
    {
        Restore();
        log.AppendLine("PASS");
        File.WriteAllText("Logs/CavendishRadioSmoke.txt", log.ToString());
        EditorApplication.Exit(0);
    }

    static void Restore()
    {
        string path = SignalLost.Progression.CampSave.FilePath;
        if (SessionState.GetBool(Key + "HadSave", false) && File.Exists(Backup)) { File.Copy(Backup, path, true); File.Delete(Backup); }
        else if (File.Exists(path)) File.Delete(path);
    }

    static void Fail(Exception error)
    {
        SessionState.SetInt(Key, 3);
        Restore();
        log.AppendLine("FAIL: " + error);
        File.WriteAllText("Logs/CavendishRadioSmoke.txt", log.ToString());
        Debug.LogException(error);
        EditorApplication.Exit(1);
    }
}
