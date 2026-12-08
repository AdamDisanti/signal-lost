using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using SignalLost.Mudlands;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Scratch-project-only smoke test (12-07): no Jug Possum starts inside a rock (Adam's playtest: they were glitching
// into the rocks instead of sitting on top). In Play mode in the Mudlands, every possum's feet must have no solid
// collider (other than itself) above them within 3 m, nor be inside one.
[InitializeOnLoad]
public static class PossumRockSmoke
{
    const string Key = "SignalLost.PossumRockSmoke";
    static readonly StringBuilder log = new StringBuilder();

    static PossumRockSmoke() { EditorApplication.update += Tick; }

    public static void Start()
    {
        string project = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
        string temp = Path.GetFullPath(Path.GetTempPath()).TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;
        if (!Application.isBatchMode || !project.StartsWith(temp, StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Run this test only in a disposable batch-mode project under the system temp directory.");
        EditorSceneManager.OpenScene("Assets/Scenes/Large Areas/Mudlands.unity");
        SessionState.SetInt(Key, 1);
        SessionState.SetFloat(Key + "Start", (float)EditorApplication.timeSinceStartup);
        EditorApplication.EnterPlaymode();
    }

    static void Tick()
    {
        int state = SessionState.GetInt(Key, 0);
        if (state == 0 || state == 3) return;
        if (EditorApplication.timeSinceStartup - SessionState.GetFloat(Key + "Start", 0) > 200) { Done(false, "Timed out."); return; }
        if (!EditorApplication.isPlaying || EditorApplication.isCompiling) return;
        if (state == 1) { SessionState.SetInt(Key, 2); SessionState.SetFloat(Key + "Play", (float)EditorApplication.timeSinceStartup); return; }
        if (EditorApplication.timeSinceStartup - SessionState.GetFloat(Key + "Play", 0) < 5) return;
        if (state == 2)
        {
            // Hidden groups (the moonshiners) only come out with their quest: bring them all out, then look.
            SessionState.SetInt(Key, 4);
            foreach (CritterGroup group in UnityEngine.Object.FindObjectsByType<CritterGroup>(FindObjectsInactive.Include))
                if (!group.Shown) { group.Appear(); log.AppendLine("  brought out " + group.name); }
            return;
        }
        if (EditorApplication.timeSinceStartup - SessionState.GetFloat(Key + "Play", 0) < 8) return;
        try { Done(Check(), ""); }
        catch (Exception error) { Done(false, error.ToString()); }
    }

    static bool Check()
    {
        var possums = UnityEngine.Object.FindObjectsByType<JugPossum>(FindObjectsInactive.Include);
        log.AppendLine($"{possums.Length} possums");
        int buried = 0;
        foreach (JugPossum possum in possums)
        {
            Vector3 feet = possum.transform.position;
            string where = Name(possum.transform);
            var own = new HashSet<Collider>(possum.GetComponentsInChildren<Collider>(true));
            // Anything solid over its feet: cast down from 4 m up; the first hit above the feet is a roof over it.
            float over = 0f;
            string what = "";
            foreach (RaycastHit hit in Physics.RaycastAll(feet + Vector3.up * 4f, Vector3.down, 4f, ~0, QueryTriggerInteraction.Ignore))
            {
                if (own.Contains(hit.collider) || hit.collider is TerrainCollider) continue;
                if (hit.collider.GetComponentInParent<JugPossum>() != null || hit.collider.GetComponentInParent<CharacterController>() != null) continue;
                float h = hit.point.y - feet.y;
                if (h > 0.15f && h > over) { over = h; what = Name(hit.collider.transform); }
            }
            bool bad = over > 0.15f;
            if (bad) buried++;
            log.AppendLine($"  {(bad ? "BURIED" : "ok    ")} {(possum.isActiveAndEnabled ? "" : "(inactive) ")}{where} at {feet} {(bad ? $"{over:0.00} m under {what}" : "")}");
        }
        log.AppendLine(buried == 0 ? "No possum is inside a rock." : $"FAILED: {buried} possum(s) inside something solid.");
        return buried == 0;
    }

    static string Name(Transform t)
    {
        var parts = new List<string>();
        for (; t != null && parts.Count < 4; t = t.parent) parts.Insert(0, t.name);
        return string.Join("/", parts);
    }

    static void Done(bool ok, string why)
    {
        SessionState.SetInt(Key, 3);
        if (why != "") log.AppendLine("FAIL: " + why);
        log.AppendLine(ok ? "PASS" : "FAIL");
        File.WriteAllText("Logs/PossumRockSmoke.txt", log.ToString());
        EditorApplication.Exit(ok ? 0 : 1);
    }
}
