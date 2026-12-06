// Copy-only smoke (never in the real project; put it in Assets/Editor/Smoke of a disposable copy under %TEMP%).
// Batch: -executeMethod BossRework1206Smoke.Start (no -quit; it exits itself). Env BOSS_SMOKE = Briarwing or Pitchclaw,
// output folder STAGE_SMOKE_OUT.
// The 12-06 boss rework (docs/desert-boss-rework.md): plays the boss's test scene, runs every one of its moves in each
// phase through DuelBoss.DebugRunAttack, and checks each ends, lands the boss back on its NavMesh and throws no errors.
// Briarwing also circles while held (its gauntlet) and dives in when released. Saves a contact sheet of the new moves.
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using SignalLost.Combat;
using SignalLost.Enemies.Desert;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;

[InitializeOnLoad]
public static class BossRework1206Smoke
{
    private const string Key = "SignalLost.BossRework1206Smoke";
    internal static bool done;
    internal static string report = "";
    private static string error;
    private static BossReworkRunner runner;
    internal static string Out => Environment.GetEnvironmentVariable("STAGE_SMOKE_OUT") ?? Path.Combine(Path.GetTempPath(), "StageOrderSmoke");
    internal static string Boss => Environment.GetEnvironmentVariable("BOSS_SMOKE") ?? "Briarwing";

    static BossRework1206Smoke()
    {
        EditorApplication.update += Update;
        Application.logMessageReceived += (message, trace, type) =>
        {
            if (!SessionState.GetBool(Key, false) || !EditorApplication.isPlaying) return;
            if (type != LogType.Error && type != LogType.Exception && type != LogType.Assert) return;
            if (trace != null && trace.Contains("UnityEditor.Search")) return;
            error = message + "\n" + trace;
        };
    }

    public static void Start()
    {
        string project = Path.GetFullPath(Path.Combine(Application.dataPath, "..")).Replace('\\', '/');
        string temporary = Path.GetFullPath(Path.GetTempPath()).Replace('\\', '/').TrimEnd('/') + "/";
        if (!Application.isBatchMode || !project.StartsWith(temporary, StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Use only a disposable batch-mode project under the system temporary directory.");
        EditorSceneManager.OpenScene($"Assets/Scenes/Bosses/{Boss}Test.unity");
        SessionState.SetBool(Key, true);
        SessionState.SetFloat(Key + "Deadline", (float)EditorApplication.timeSinceStartup + 900);
        EditorApplication.EnterPlaymode();
    }

    private static void Update()
    {
        if (!SessionState.GetBool(Key, false)) return;
        try
        {
            Require(error == null, error);
            Require(EditorApplication.timeSinceStartup < SessionState.GetFloat(Key + "Deadline", 0), "timed out. So far: " + report);
            if (!EditorApplication.isPlaying || EditorApplication.isCompiling) return;
            if (runner == null) runner = new GameObject("Boss Rework Smoke").AddComponent<BossReworkRunner>();
            if (!done) return;
            Finish(0, $"BOSS_REWORK_PASS ({Boss}):");
        }
        catch (Exception exception)
        {
            Debug.LogException(exception);
            Finish(1, $"BOSS_REWORK_FAIL ({Boss}) after:");
        }
    }

    private static void Finish(int code, string label)
    {
        SessionState.SetBool(Key, false);
        Directory.CreateDirectory(Out);
        File.WriteAllText(Path.Combine(Out, $"boss_rework_{Boss}.txt"), label + report.Replace(";", ";\n"));
        Debug.Log(label + report);
        EditorApplication.Exit(code);
    }

    internal static void Require(bool ok, string message)
    {
        if (!ok) throw new InvalidOperationException(message);
    }
}

public sealed class BossReworkRunner : MonoBehaviour
{
    private const BindingFlags Any = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.FlattenHierarchy;
    private static void Note(string line) => BossRework1206Smoke.report += " " + line + ";";

    private static readonly Dictionary<string, string[]> NewMoves = new Dictionary<string, string[]>
    {
        ["Briarwing"] = new[] { "BriarWall", "Gust", "TailSpear", "SporeSpit", "Strafe" },
        ["Pitchclaw"] = new[] { "ArcSlam", "StaticLance", "Conduit", "ThunderCharge", "Overcharge", "StormCall" },
    };

    private DuelBoss boss;
    private Transform player;
    private Health playerHealth;
    private Camera shotCamera;
    private RenderTexture target;
    private readonly List<(string label, Texture2D shot)> shots = new List<(string, Texture2D)>();

    private IEnumerator Start()
    {
        yield return new WaitForSeconds(3f);
        boss = FindObjectsByType<DuelBoss>(FindObjectsSortMode.None).FirstOrDefault(b => b.GetType().Name == BossRework1206Smoke.Boss);
        BossRework1206Smoke.Require(boss != null, "no " + BossRework1206Smoke.Boss);
        player = FindAnyObjectByType<CharacterController>()?.transform;
        BossRework1206Smoke.Require(player != null, "no player");
        playerHealth = player.GetComponent<Health>();
        shotCamera = new GameObject("Move Camera").AddComponent<Camera>();
        shotCamera.fieldOfView = 60f;
        shotCamera.farClipPlane = 600f;
        target = new RenderTexture(480, 320, 24) { antiAliasing = 4 };
        shotCamera.targetTexture = target;
        Place(boss.transform.position + boss.transform.forward * 9f);
        yield return new WaitForSeconds(2f);

        if (boss is Briarwing wyvern) yield return Held(wyvern);

        var attacks = ((IEnumerable)typeof(DuelBoss).GetField("Attacks", Any).GetValue(boss)).Cast<object>()
            .Select(a => (string)a.GetType().GetField("Name").GetValue(a)).ToList();
        string[] fresh = NewMoves[BossRework1206Smoke.Boss];
        foreach (string move in fresh) BossRework1206Smoke.Require(attacks.Contains(move), "no " + move + " attack");
        Note($"{attacks.Count} moves ({fresh.Length} new): {string.Join(", ", attacks)}");

        int phases = BossRework1206Smoke.Boss == "Pitchclaw" ? 4 : 3;
        for (int phase = 1; phase <= phases; phase++)
        {
            SetPhase(phase);
            yield return new WaitForSeconds(0.5f);
            var timings = new List<string>();
            foreach (string move in phase == 1 ? attacks : fresh.ToList())
            {
                // Some moves want the player near, some far; alternate so both kinds get a target in range.
                Place(boss.transform.position + boss.transform.forward * (move == "StaticLance" || move == "ThunderCharge" || move == "SporeSpit" || move == "Strafe" ? 14f : 7f));
                yield return new WaitForSeconds(0.2f);
                float took = 0f;
                yield return RunMove(move, phase, t => took = t);
                timings.Add($"{move} {took:0.0}s");
            }
            Note($"phase {phase}: " + string.Join(", ", timings));
            if (boss is Briarwing) Note($"phase {phase}: {BriarHedge.All.Count} hedges standing");
        }
        SaveSheet();
        BossRework1206Smoke.done = true;
    }

    private IEnumerator RunMove(string move, int phase, Action<float> took)
    {
        BossRework1206Smoke.Require(boss.DebugRunAttack(move), "couldn't run " + move);
        float t0 = Time.time;
        bool shot = false;
        while (Time.time - t0 < 25f)
        {
            if (playerHealth != null) playerHealth.Heal(1000f);
            if (!shot && Time.time - t0 > 1.3f && NewMoves[BossRework1206Smoke.Boss].Contains(move))
            {
                shot = true;
                Shoot($"{move} P{phase}");
            }
            if (Time.time - t0 > 0.3f && string.IsNullOrEmpty(CurrentMove())) break;
            yield return null;
        }
        float seconds = Time.time - t0;
        took(seconds);
        BossRework1206Smoke.Require(string.IsNullOrEmpty(CurrentMove()), $"{move} (phase {phase}) never ended");
        var agent = boss.GetComponent<NavMeshAgent>();
        BossRework1206Smoke.Require(agent == null || agent.enabled, $"{move} (phase {phase}) left the boss off its NavMesh");
        float height = boss.transform.position.y - Ground(boss.transform.position).y;
        BossRework1206Smoke.Require(height < 1.5f, $"{move} (phase {phase}) left the boss {height:0.0} m up");
        yield return new WaitForSeconds(0.4f);
    }

    // Briarwing over its brood: held, it takes off and circles high; released, it dives in and the fight starts.
    private IEnumerator Held(Briarwing wyvern)
    {
        Place(wyvern.transform.position + wyvern.transform.forward * 25f);
        wyvern.Held = true;
        float top = 0f;
        float t0 = Time.time;
        while (Time.time - t0 < 9f)
        {
            top = Mathf.Max(top, wyvern.transform.position.y - Ground(wyvern.transform.position).y);
            if (playerHealth != null) playerHealth.Heal(1000f);
            yield return null;
        }
        Shoot("Circling (held)");
        BossRework1206Smoke.Require(top > 8f, $"held, Briarwing only rose {top:0.0} m (it should circle high)");
        BossRework1206Smoke.Require(wyvern.GetComponent<Health>().Invulnerable, "held, Briarwing can be hurt");
        wyvern.Held = false;
        t0 = Time.time;
        while (Time.time - t0 < 15f && (CurrentMove() == "Intro" || CurrentMove() == "Circling" || Time.time - t0 < 0.5f))
        {
            if (playerHealth != null) playerHealth.Heal(1000f);
            yield return null;
        }
        float height = wyvern.transform.position.y - Ground(wyvern.transform.position).y;
        BossRework1206Smoke.Require(wyvern.Engaged, "released, Briarwing didn't engage");
        BossRework1206Smoke.Require(height < 1.5f, $"released, Briarwing didn't land ({height:0.0} m up)");
        BossRework1206Smoke.Require(!wyvern.GetComponent<Health>().Invulnerable, "released, Briarwing is still invulnerable");
        Note($"held: circled up to {top:0.0} m; released: dived in and landed in {Time.time - t0:0.0} s");
        // The dive-in started the fight's moves; let the scheduler idle by cancelling whatever it picked.
        typeof(DuelBoss).GetMethod("CancelMove", Any).Invoke(boss, null);
        yield return new WaitForSeconds(0.5f);
    }

    private string CurrentMove()
    {
        PropertyInfo p = boss.GetType().GetProperty("CurrentMove", Any);
        return p != null ? (string)p.GetValue(boss) : null;
    }

    private void SetPhase(int phase)
    {
        FieldInfo field = typeof(DuelBoss).GetField("<DuelPhase>k__BackingField", Any);
        BossRework1206Smoke.Require(field != null, "can't set the phase");
        field.SetValue(boss, phase);
        MethodInfo hook = boss.GetType().GetMethod("OnDuelPhase", Any);
        hook.Invoke(boss, new object[] { phase });
    }

    private void Place(Vector3 at)
    {
        var controller = player.GetComponent<CharacterController>();
        controller.enabled = false;
        player.position = Ground(at) + Vector3.up * 0.2f;
        controller.enabled = true;
    }

    private static Vector3 Ground(Vector3 at)
    {
        int mask = ~LayerMask.GetMask("Ignore Raycast");
        foreach (RaycastHit hit in Physics.RaycastAll(at + Vector3.up * 40f, Vector3.down, 100f, mask, QueryTriggerInteraction.Ignore).OrderBy(h => h.distance))
            if (hit.collider.GetComponentInParent<DuelBoss>() == null && hit.collider.GetComponentInParent<CharacterController>() == null) return hit.point;
        return new Vector3(at.x, 0f, at.z);
    }

    private void Shoot(string label)
    {
        if (shots.Count >= 24) return;
        Vector3 b = boss.transform.position;
        Vector3 side = Vector3.Cross(Vector3.up, (player.position - b).normalized);
        shotCamera.transform.position = b + side * 16f + Vector3.up * 8f - (player.position - b).normalized * 4f;
        shotCamera.transform.LookAt((b + player.position) * 0.5f + Vector3.up * 2f);
        shotCamera.Render();
        RenderTexture.active = target;
        var tex = new Texture2D(480, 320, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, 480, 320), 0, 0);
        tex.Apply();
        RenderTexture.active = null;
        shots.Add((label, tex));
    }

    private void SaveSheet()
    {
        if (shots.Count == 0) return;
        int cols = 4, rows = (shots.Count + cols - 1) / cols;
        var sheet = new Texture2D(480 * cols, 320 * rows, TextureFormat.RGB24, false);
        for (int i = 0; i < shots.Count; i++)
            sheet.SetPixels(i % cols * 480, (rows - 1 - i / cols) * 320, 480, 320, shots[i].shot.GetPixels());
        sheet.Apply();
        Directory.CreateDirectory(BossRework1206Smoke.Out);
        File.WriteAllBytes(Path.Combine(BossRework1206Smoke.Out, $"boss_rework_{BossRework1206Smoke.Boss}.png"), sheet.EncodeToPNG());
        Note("sheet: " + string.Join(" | ", shots.Select(s => s.label)));
    }
}
