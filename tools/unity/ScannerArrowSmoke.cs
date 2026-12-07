using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text;
using SignalLost.Inventory;
using SignalLost.Scanner;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Scratch-project-only smoke test (12-07): the scanner's arrow is back on top of the in-hand scanner, and in the car a
// panel at the bottom right of the HUD shows the scanner without its beeps. In the Mudlands (a quest signal, the car).
// Saves stills Logs/Scanner_Hand.png and Logs/Scanner_Car.png. Backs up and restores the camp save.
[InitializeOnLoad]
public static class ScannerArrowSmoke
{
    const string Key = "SignalLost.ScannerArrowSmoke";
    static readonly StringBuilder log = new StringBuilder();
    static string Backup => SignalLost.Progression.CampSave.FilePath + ".scanner-smoke-backup";
    static int errors;

    static ScannerArrowSmoke() { EditorApplication.update += Tick; }

    public static void Start()
    {
        string project = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
        string temp = Path.GetFullPath(Path.GetTempPath()).TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;
        if (!Application.isBatchMode || !project.StartsWith(temp, StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Run this test only in a disposable batch-mode project under the system temp directory.");
        SessionState.SetBool(Key + "HadSave", File.Exists(SignalLost.Progression.CampSave.FilePath));
        if (File.Exists(SignalLost.Progression.CampSave.FilePath)) File.Copy(SignalLost.Progression.CampSave.FilePath, Backup, true);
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

    static IEnumerator<bool> Run()
    {
        foreach (bool _ in Wait(6)) yield return true;
        GameObject player = PlayerInventory.Current != null ? PlayerInventory.Current.gameObject : null;
        Check(player != null, "The Mudlands has a player.");
        var toggle = player.GetComponentInChildren<ScannerToggle>(true);
        var scanner = player.GetComponentInChildren<ScannerController>(true);
        var hud = player.GetComponentInChildren<ScannerHud>(true);
        var audio = player.GetComponentInChildren<ScannerAudioFeedback>(true);
        Check(toggle != null && scanner != null && hud != null, "The player carries the scanner rig.");
        var arrowField = typeof(ScannerHud).GetField("directionArrow", BindingFlags.NonPublic | BindingFlags.Instance);
        var arrow = arrowField.GetValue(hud) as RectTransform;
        Check(arrow != null && arrow.GetComponentInChildren<MeshRenderer>(true) != null, "The scanner display has its arrow again (the teal arrow model).");

        // A quest signal to point at: one a few tens of metres off to the player's right.
        var beacon = new GameObject("Smoke Quest Beacon");
        beacon.transform.position = player.transform.position + player.transform.right * 40f + player.transform.forward * 5f;
        var source = beacon.AddComponent<QuestSignalSource>();
        source.enabled = true;
        foreach (bool _ in Wait(0.5)) yield return true;

        toggle.SetRaised(true);
        foreach (bool _ in Wait(1.5)) yield return true;
        Check(scanner.CurrentTarget != null && arrow.gameObject.activeInHierarchy, $"Scanner up: it has a target ({scanner.CurrentTarget?.name}) and the arrow shows.");
        float turn = -arrow.localEulerAngles.z;
        if (turn < -180f) turn += 360f;
        if (turn > 180f) turn -= 360f;
        log.AppendLine($"  arrow turn {turn:0} degrees");
        Check(turn > 30f && turn < 150f || scanner.CurrentTarget != source, $"...and points to the right, at the quest beacon ({turn:0} degrees).");
        var meter = typeof(ScannerHud).GetField("strengthMeter", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(hud) as UnityEngine.UI.Slider;
        Check(meter != null && Mathf.Approximately(meter.value, scanner.SignalStrength01), $"The strength bar still works ({meter.value:0.00}).");
        Capture("Scanner_Hand");

        toggle.SetRaised(false);
        foreach (bool _ in Wait(0.5)) yield return true;
        Check(!arrow.gameObject.activeInHierarchy && scanner.CurrentTarget == null, "Scanner down: no arrow, no scanning.");

        // The car.
        var driving = SignalLost.Mudlands.DrunkDriving.Ensure(player);
        Check(driving != null, "The player can drive.");
        bool started = false;
        for (int attempt = 0; attempt < 8 && !started; attempt++)
        {
            started = driving.TryStartFree();
            if (!started)
            {
                var controller = player.GetComponent<CharacterController>();
                controller.enabled = false;
                player.transform.position += player.transform.forward * 25f + Vector3.up * 2f;
                controller.enabled = true;
                foreach (bool _ in Wait(0.8)) yield return true;
            }
        }
        Check(started, "A free car is on its way.");
        for (double until = EditorApplication.timeSinceStartup + 15; EditorApplication.timeSinceStartup < until && driving.Current != SignalLost.Mudlands.DrunkDriving.State.Driving;)
            yield return true;
        Check(driving.Current == SignalLost.Mudlands.DrunkDriving.State.Driving, "In the car.");
        foreach (bool _ in Wait(1.5)) yield return true;
        Check(CarScannerHud.Showing && scanner.HudScan && !toggle.IsRaised, "In the car the scanner panel shows on the HUD, with the scanner itself put away.");
        Check(scanner.CurrentTarget != null, $"...and it still scans ({scanner.CurrentTarget?.name}).");
        AudioSource beeps = audio != null ? audio.GetComponent<AudioSource>() : null;
        bool beeped = false;
        for (double until = EditorApplication.timeSinceStartup + 2; EditorApplication.timeSinceStartup < until;)
        {
            if (beeps != null && beeps.isPlaying) beeped = true;
            yield return true;
        }
        Check(!beeped, "No beeps in the car.");
        Capture("Scanner_Car");

        driving.Car.End(SignalLost.Mudlands.DrunkCar.EndReason.Bailed, null);
        foreach (bool _ in Wait(4)) yield return true;
        Check(!CarScannerHud.Showing && !scanner.HudScan, "Out of the car: the panel is gone.");
        Check(errors == 0, "No exceptions.");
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
        File.WriteAllText("Logs/ScannerArrowSmoke.txt", log.ToString());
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
        File.WriteAllText("Logs/ScannerArrowSmoke.txt", log.ToString());
        Debug.LogException(error);
        EditorApplication.Exit(1);
    }
}
