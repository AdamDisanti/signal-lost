using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using SignalLost.Combat;
using SignalLost.Enemies.Caves;
using SignalLost.Enemies.Desert;
using SignalLost.Inventory;
using SignalLost.Player;
using SignalLost.Scanner;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;

// Scratch-project-only smoke test (12-07, Adam's playtest round 4), in the real Crystal Caves:
// 1. The Axolotl's fight starts at its lair; while it hides, with a quest marker on far away, the raised scanner points
//    at the Axolotl, not the marker. 2. Walking far across the ledge (well past twice its arena) keeps the fight on.
// 3. Dying in the fight brings the player back just outside its arena, on the ledge, and the boss resets.
// 4. Leaving the ledge (out of the cave mouth) mid-fight resets it. Writes Logs/AxolotlLedgeSmoke.txt.
[InitializeOnLoad]
public static class AxolotlLedgeSmoke
{
    const string Key = "SignalLost.AxolotlLedgeSmoke";
    static readonly StringBuilder log = new StringBuilder();
    static string Backup => SignalLost.Progression.CampSave.FilePath + ".axolotl-ledge-backup";
    static IEnumerator<bool> run;
    static int errors;

    static AxolotlLedgeSmoke() { EditorApplication.update += Tick; }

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

    static void Tick()
    {
        int state = SessionState.GetInt(Key, 0);
        if (state == 0 || state == 3) return;
        if (EditorApplication.timeSinceStartup - SessionState.GetFloat(Key + "Start", 0) > 300) { Done(new Exception("Timed out.")); return; }
        if (!EditorApplication.isPlaying || EditorApplication.isCompiling) return;
        if (state == 1)
        {
            SessionState.SetInt(Key, 2);
            Application.logMessageReceived += (m, s, t) => { if (t == LogType.Exception && !(s ?? "").Contains("Search")) { errors++; log.AppendLine("ERROR: " + m); } };
            run = Run();
        }
        try { if (run != null && !run.MoveNext()) { run = null; Done(null); } }
        catch (Exception error) { run = null; Done(error); }
    }

    static double until;
    static IEnumerable<bool> Wait(double seconds)
    {
        until = EditorApplication.timeSinceStartup + seconds;
        while (EditorApplication.timeSinceStartup < until) yield return true;
    }

    static void Check(bool ok, string what)
    {
        if (!ok) throw new Exception("FAILED: " + what);
        log.AppendLine(what);
    }

    static GameObject player;
    static void Place(Vector3 at)
    {
        var body = player.GetComponent<CharacterController>();
        body.enabled = false;
        player.transform.position = at + Vector3.up * 0.1f;
        body.enabled = true;
    }

    static IEnumerator<bool> Run()
    {
        foreach (bool _ in Wait(5)) yield return true;
        player = PlayerInventory.Current != null ? PlayerInventory.Current.gameObject : null;
        Check(player != null, "The caves have a player.");
        var hp = player.GetComponent<Health>();
        var life = player.GetComponent<PlayerLife>();
        var axo = UnityEngine.Object.FindAnyObjectByType<CaveAxolotl>(FindObjectsInactive.Include);
        var lair = UnityEngine.Object.FindAnyObjectByType<AxolotlLair>(FindObjectsInactive.Include);
        Check(axo != null && lair != null, "The Axolotl and its lair are in the caves.");
        var scanner = player.GetComponentInChildren<ScannerController>(true);
        var toggle = player.GetComponentInChildren<ScannerToggle>(true);
        scanner.DisruptsCamouflage = true;
        scanner.Silenced = false; // a fresh save: before Cavendish's first talk the scanner is silent
        typeof(AxolotlLair).GetField("assumePartsCollected", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(lair, true);
        float arena = (float)typeof(DesertMiniBoss).GetField("arenaRadius", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(axo);
        Vector3 home = axo.transform.position;
        log.AppendLine($"  Axolotl home {home}, arena radius {arena}; lair at {lair.transform.position}, trigger {lair.TriggerRadius}");
        hp.Invulnerable = true;

        // 1. Start the fight.
        Place(lair.transform.position);
        for (double t = EditorApplication.timeSinceStartup + 12; EditorApplication.timeSinceStartup < t && !(axo.Engaged && !axo.Dormant && axo.CurrentMove != "Intro"); ) yield return true;
        Check(axo.Engaged && !axo.Dormant, "Walking into the lair starts the fight.");
        foreach (bool _ in Wait(2)) yield return true;

        // A quest marker far away (Cavendish's), on.
        var cav = UnityEngine.Object.FindObjectsByType<SignalLost.NPC.NpcActor>(FindObjectsInactive.Exclude).FirstOrDefault(n => n.Kind == SignalLost.NPC.NpcActor.Role.Cavendish);
        GameObject marker = cav != null ? cav.gameObject : new GameObject("Smoke Marker");
        if (cav == null) marker.transform.position = home + new Vector3(90f, 0f, -60f);
        var quest = marker.GetComponent<QuestSignalSource>() ?? marker.AddComponent<QuestSignalSource>();
        quest.enabled = true;

        // Hide.
        typeof(CaveAxolotl).GetField("hideQueued", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(axo, true);
        for (double t = EditorApplication.timeSinceStartup + 15; EditorApplication.timeSinceStartup < t && !axo.IsHiding; ) yield return true;
        Check(axo.IsHiding, "It hides among the crystals.");
        scanner.Silenced = false;
        toggle.SetRaised(true);
        foreach (bool _ in Wait(1.2)) yield return true;
        log.AppendLine($"  scanner raised {toggle.IsRaised}, enabled {scanner.isActiveAndEnabled}, silenced {scanner.Silenced}, hud scan {scanner.HudScan}");
        var target = scanner.CurrentTarget;
        var own = axo.GetComponentInChildren<EnemySignalSource>(true);
        log.AppendLine($"  its signal source: {(own != null ? own.name + (own.isActiveAndEnabled ? " (on)" : " (off)") : "none")}; scanner silenced {scanner.Silenced}");
        Check(target != null && target.transform.IsChildOf(axo.transform), $"While it hides, the scanner points at the Axolotl, not the quest marker {Vector3.Distance(marker.transform.position, home):0} m away (target: {(target != null ? target.name : "none")}).");

        // 2. Far across the ledge.
        Vector3 far = home;
        float best = 0f;
        for (float x = -60f; x <= 130f; x += 4f)
            for (float z = -170f; z <= -20f; z += 4f)
            {
                var p = new Vector3(x, home.y, z);
                if (!CaveAxolotl.OnLedge(p) || !NavMesh.SamplePosition(p, out NavMeshHit hit, 3f, NavMesh.AllAreas) || Mathf.Abs(hit.position.y - home.y) > 6f) continue;
                float d = new Vector2(hit.position.x - home.x, hit.position.z - home.z).magnitude;
                if (d > best) { best = d; far = hit.position; }
            }
        Check(best > arena * 2f + 5f, $"There is ledge {best:0} m from its home (old leash: {arena * 2f:0} m).");
        Place(far);
        foreach (bool _ in Wait(2.5)) yield return true;
        Check(axo.Engaged, $"{best:0} m away across the ledge, the fight is still on (it used to give up at {arena * 2f:0} m).");

        // 3. Die in the fight: back just outside its arena, on the ledge.
        Place(home + (far - home).normalized * Mathf.Max(4f, arena * 0.5f));
        foreach (bool _ in Wait(0.5)) yield return true;
        hp.Invulnerable = false;
        hp.TakeDamage(99999f, null);
        log.AppendLine($"  just after the death: engaged {axo.Engaged}, dormant {axo.Dormant}, lair fighting {lair.InCutsceneOrFight}");
        foreach (bool _ in Wait(0.3)) yield return true;
        log.AppendLine($"  0.3 s on: engaged {axo.Engaged}, dormant {axo.Dormant}, lair fighting {lair.InCutsceneOrFight}");
        for (double t = EditorApplication.timeSinceStartup + 12; EditorApplication.timeSinceStartup < t && (life.IsRespawning || hp.IsDead); ) yield return true;
        foreach (bool _ in Wait(0.5)) yield return true;
        hp.Invulnerable = true;
        Vector3 back = player.transform.position;
        float fromHome = new Vector2(back.x - home.x, back.z - home.z).magnitude;
        log.AppendLine($"  respawned at {back}, {fromHome:0.0} m from its home; tried: {BossRespawn.LastReport}");
        Check(fromHome > arena && fromHome < arena + 10f && CaveAxolotl.OnLedge(back) && Mathf.Abs(back.y - home.y) < 6f,
            $"Dying brings the player back just outside its arena ({fromHome:0} m from home, arena {arena:0}), on the ledge.");
        for (int k = 0; k < 6; k++) { log.AppendLine($"  +{k * 0.5f:0.0}s: engaged {axo.Engaged}, dormant {axo.Dormant}, lair fighting {lair.InCutsceneOrFight}, move {axo.CurrentMove}, player {player.transform.position}"); foreach (bool _ in Wait(0.5)) yield return true; }
        log.AppendLine($"  after the respawn: engaged {axo.Engaged}, dormant {axo.Dormant}, lair fighting {lair.InCutsceneOrFight}, move {axo.CurrentMove}");
        Check(!axo.Engaged || axo.Dormant, "...and the Axolotl's fight reset.");

        // 4. Leaving the ledge mid-fight resets it.
        Place(lair.transform.position);
        for (double t = EditorApplication.timeSinceStartup + 15; EditorApplication.timeSinceStartup < t && !(axo.Engaged && !axo.Dormant); ) yield return true;
        Check(axo.Engaged, "Walking back in starts it again.");
        foreach (bool _ in Wait(1)) yield return true;
        Vector3 outside = new Vector3(140f, home.y, -175f);
        if (NavMesh.SamplePosition(outside, out NavMeshHit o, 30f, NavMesh.AllAreas)) outside = o.position;
        Check(!CaveAxolotl.OnLedge(outside), $"{outside} is off the ledge (out of the cave mouth).");
        Place(outside);
        foreach (bool _ in Wait(2.5)) yield return true;
        Check(!axo.Engaged, "Leaving the ledge mid-fight resets it.");
        Check(errors == 0, "No exceptions.");
    }

    static void Done(Exception error)
    {
        SessionState.SetInt(Key, 3);
        string path = SignalLost.Progression.CampSave.FilePath;
        if (SessionState.GetBool(Key + "HadSave", false) && File.Exists(Backup)) { File.Copy(Backup, path, true); File.Delete(Backup); }
        else if (File.Exists(path)) File.Delete(path);
        log.AppendLine(error == null ? "PASS" : "FAIL: " + error.Message);
        File.WriteAllText("Logs/AxolotlLedgeSmoke.txt", log.ToString());
        EditorApplication.Exit(error == null ? 0 : 1);
    }
}
