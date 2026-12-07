using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text;
using SignalLost.Inventory;
using System.Linq;
using SignalLost.Story;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Scratch-project-only smoke test (12-07): the Crystal Caves cut to the top ledge. Walks the player at the ledge's edge
// all the way round and checks the invisible wall keeps them up (and a flight over it with the hat's height), and that
// every fight zone, task and the chamber stands on the ledge. Saves Logs/Ledge_Edge.png and Logs/Ledge_Mouth.png. Backs up and restores the camp save (the runner restores the whole save folder).
[InitializeOnLoad]
public static class CavesLedgeSmoke
{
    const string Key = "SignalLost.CavesLedgeSmoke";
    static readonly StringBuilder log = new StringBuilder();
    static string Backup => SignalLost.Progression.CampSave.FilePath + ".ledge-smoke-backup";
    static int errors;

    static CavesLedgeSmoke() { EditorApplication.update += Tick; }

    public static void Start()
    {
        string project = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
        string temp = Path.GetFullPath(Path.GetTempPath()).TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;
        if (!Application.isBatchMode || !project.StartsWith(temp, StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Run this test only in a disposable batch-mode project under the system temp directory.");
        SessionState.SetBool(Key + "HadSave", File.Exists(SignalLost.Progression.CampSave.FilePath));
        if (File.Exists(SignalLost.Progression.CampSave.FilePath)) File.Copy(SignalLost.Progression.CampSave.FilePath, Backup, true);
        EditorSceneManager.OpenScene("Assets/Scenes/Large Areas/CrystalCaves.unity");
        SessionState.SetInt(Key, 1);
        SessionState.SetFloat(Key + "Start", (float)EditorApplication.timeSinceStartup);
        EditorApplication.EnterPlaymode();
    }

    static IEnumerator<bool> run;
    static void Tick()
    {
        int state = SessionState.GetInt(Key, 0);
        if (state == 0 || state == 3) return;
        if (EditorApplication.timeSinceStartup - SessionState.GetFloat(Key + "Start", 0) > 400) { Fail(new Exception("Timed out.")); return; }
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
        Physics.SyncTransforms();
    }

    static float GroundBelow(Vector3 at)
    {
        var hits = Physics.RaycastAll(at + Vector3.up * 3f, Vector3.down, 80f, ~0, QueryTriggerInteraction.Ignore)
            .Where(h => h.collider.GetComponentInParent<CharacterController>() == null).OrderBy(h => h.distance).ToArray();
        return hits.Length > 0 ? hits[0].point.y : float.NegativeInfinity;
    }

    static IEnumerator<bool> Run()
    {
        foreach (bool _ in Wait(6)) yield return true;
        GameObject player = PlayerInventory.Current != null ? PlayerInventory.Current.gameObject : null;
        Check(player != null, "The Crystal Caves has a player.");
        var controller = player.GetComponent<CharacterController>();
        var story = UnityEngine.Object.FindAnyObjectByType<CavesStory>();
        Check(story != null, "The caves' story is installed.");

        Transform wall = GameObject.Find("Ledge Wall (invisible)")?.transform;
        Check(wall != null && wall.childCount > 50, $"The ledge has its invisible wall ({wall?.childCount} pieces).");
        Check(wall.GetComponentsInChildren<Renderer>().Length == 0, "...with nothing drawn.");

        // The fights and tasks on the ledge (about 18 m up; the deep level is about 2 m).
        var lair = story.Lair;
        Check(lair != null && lair.transform.position.y > 12f, $"The Axolotl's chamber is on the ledge (y {lair?.transform.position.y:0.0}).");
        foreach (QuestTask task in UnityEngine.Object.FindObjectsByType<QuestTask>(FindObjectsInactive.Include))
            if (task.transform.position.y < 12f && task.transform.position.z > -145f && task.transform.position.x > -60f)
                throw new Exception($"FAILED: task {task.name} at {task.transform.position} is below the ledge.");
        log.AppendLine("Every cave task stands on the ledge.");
        foreach (string name in new[] { "Shard Mole", "Geode Bear", "The Beetles (band)" })
        {
            GameObject found = UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsInactive.Include).FirstOrDefault(t => t.name == name)?.gameObject;
            Check(found != null && found.transform.position.y > 12f, $"{name} waits on the ledge (y {found?.transform.position.y:0.0}).");
        }

        // Walk off the edge all round: from 6 m inside the edge, push outward for 3 s.
        Vector2 centre = new Vector2(36f, -95f), radii = new Vector2(78f, 56f);
        int tried = 0, held = 0;
        string fell = null;
        for (int a = 0; a < 360; a += 20)
        {
            float r = a * Mathf.Deg2Rad;
            var dir = new Vector2(Mathf.Cos(r), Mathf.Sin(r));
            Vector2 edge = centre + Vector2.Scale(dir, radii);
            Vector2 outward = new Vector2(dir.x / radii.x, dir.y / radii.y).normalized;
            Vector2 start2 = edge - outward * 9f;
            float floor = GroundBelow(new Vector3(start2.x, 40f, start2.y));
            if (floor < 12f || floor > 30f) continue; // that bearing meets the cave wall or the mouth, not a drop
            float beyond = GroundBelow(new Vector3(edge.x + outward.x * 8f, 40f, edge.y + outward.y * 8f));
            if (beyond > 10f) continue; // no drop there (rock or the mouth)
            tried++;
            Teleport(player, new Vector3(start2.x, floor + 0.2f, start2.y));
            foreach (bool _ in Wait(0.3)) yield return true;
            float vertical = 0f;
            for (double until = EditorApplication.timeSinceStartup + 3; EditorApplication.timeSinceStartup < until;)
            {
                vertical = controller.isGrounded ? -2f : vertical - 20f * Time.deltaTime;
                controller.Move(new Vector3(outward.x, 0f, outward.y) * 7f * Time.deltaTime + Vector3.up * vertical * Time.deltaTime);
                yield return true;
            }
            if (player.transform.position.y > 12f) held++;
            else fell = fell ?? $"{a} degrees (now at {player.transform.position})";
        }
        Check(tried >= 8, $"Pushed at the edge on {tried} bearings.");
        Check(held == tried, $"The invisible wall held on {held} of {tried} bearings{(fell != null ? ", fell at " + fell : "")}.");

        // Off the sides of the tunnel's inner stretch, where it crosses the cave to the ledge.
        int sides = 0;
        for (float t = 0.5f; t <= 0.96f; t += 0.08f)
            foreach (float side in new[] { -1f, 1f })
            {
                Vector2 at = SignalLost.Editor.CrystalCavesTerrain.PointOnPath(t);
                Vector2 ahead = SignalLost.Editor.CrystalCavesTerrain.PointOnPath(Mathf.Min(1f, t + 0.02f)) - SignalLost.Editor.CrystalCavesTerrain.PointOnPath(t - 0.02f);
                Vector2 push = new Vector2(-ahead.y, ahead.x).normalized * side;
                float floor = GroundBelow(new Vector3(at.x, 40f, at.y));
                Teleport(player, new Vector3(at.x, floor + 0.2f, at.y));
                foreach (bool _ in Wait(0.2)) yield return true;
                float vertical = 0f;
                for (double until = EditorApplication.timeSinceStartup + 2.5; EditorApplication.timeSinceStartup < until;)
                {
                    vertical = controller.isGrounded ? -2f : vertical - 20f * Time.deltaTime;
                    controller.Move(new Vector3(push.x, 0f, push.y) * 7f * Time.deltaTime + Vector3.up * vertical * Time.deltaTime);
                    yield return true;
                }
                if (player.transform.position.y < 8f) throw new Exception($"FAILED: pushed off the tunnel's side at t {t:0.00} ({side}): now at {player.transform.position}.");
                sides++;
            }
        log.AppendLine($"The tunnel's inner stretch held on {sides} pushes off its sides.");

        // Over the top, as the hat would: 12 m up at the edge, still pushing out.
        {
            Vector2 edge = centre + new Vector2(0f, radii.y);
            Vector2 start2 = edge - Vector2.up * 9f;
            float floor = GroundBelow(new Vector3(start2.x, 40f, start2.y));
            Teleport(player, new Vector3(start2.x, floor + 12f, start2.y));
            for (double until = EditorApplication.timeSinceStartup + 2; EditorApplication.timeSinceStartup < until;)
            {
                controller.Move(Vector3.forward * 7f * Time.deltaTime);
                yield return true;
            }
            Vector2 at = new Vector2(player.transform.position.x, player.transform.position.z);
            Check(at.y < edge.y + 1f, $"Flying 12 m up, the wall still stops the player at the edge (z {at.y:0.0}, edge {edge.y:0.0}).");
        }

        // Pictures: the edge from the ledge, and the ledge from the way in.
        Teleport(player, new Vector3(20f, GroundBelow(new Vector3(20f, 40f, -55f)) + 0.2f, -55f));
        player.transform.rotation = Quaternion.LookRotation(Vector3.forward);
        foreach (bool _ in Wait(1)) yield return true;
        Capture("Ledge_Edge");
        Teleport(player, new Vector3(96f, GroundBelow(new Vector3(96f, 40f, -86f)) + 0.2f, -86f));
        player.transform.rotation = Quaternion.LookRotation(new Vector3(-1f, 0f, -0.2f));
        foreach (bool _ in Wait(1)) yield return true;
        Capture("Ledge_Mouth");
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
        File.WriteAllText("Logs/CavesLedgeSmoke.txt", log.ToString());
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
        File.WriteAllText("Logs/CavesLedgeSmoke.txt", log.ToString());
        Debug.LogException(error);
        EditorApplication.Exit(1);
    }
}
