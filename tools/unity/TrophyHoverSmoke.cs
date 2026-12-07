// Copy-only smoke (never in the real project). Batch: -executeMethod TrophyHoverSmoke.Start (no -quit; it exits itself).
// The trophy hover pop-up (docs/trophy-stands.md): in the Crystal Caves camp, sets the Chief Toad's crown on the tutorial
// stand, aims the player's view at it and checks the interactor finds the stand and the HUD card shows the trophy's name,
// where it was won and its line; then looks away and checks the card fades. Also checks every trophy has its lines.
using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using SignalLost.Player;
using SignalLost.Progression;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

[InitializeOnLoad]
public static class TrophyHoverSmoke
{
    private const string Key = "SignalLost.TrophyHoverSmoke";
    internal static bool done;
    internal static string report = "";
    internal static string error;
    private static TrophyHoverSmokeRunner runner;
    private static string Backup => CampSave.FilePath + ".smoke-backup";

    static TrophyHoverSmoke()
    {
        EditorApplication.update += Update;
        Application.logMessageReceived += (message, trace, type) =>
        {
            if (!SessionState.GetBool(Key, false) || !EditorApplication.isPlaying) return;
            if (type != LogType.Exception && type != LogType.Assert) return;
            if (trace != null && trace.Contains("UnityEditor.Search")) return; // the editor's own search indexer
            error = error ?? message + "\n" + trace;
        };
    }

    private static void RestoreSave()
    {
        if (SessionState.GetBool(Key + "HadSave", false) && File.Exists(Backup)) File.Copy(Backup, CampSave.FilePath, true);
        else File.Delete(CampSave.FilePath);
        File.Delete(Backup);
    }

    public static void Start()
    {
        string project = Path.GetFullPath(Path.Combine(Application.dataPath, "..")).Replace('\\', '/');
        string temporary = Path.GetFullPath(Path.GetTempPath()).Replace('\\', '/').TrimEnd('/') + "/";
        if (!Application.isBatchMode || !project.StartsWith(temporary, StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Use only a disposable batch-mode project under the system temporary directory.");
        if (File.Exists(CampSave.FilePath)) File.Copy(CampSave.FilePath, Backup, true);
        else File.Delete(Backup);
        SessionState.SetBool(Key + "HadSave", File.Exists(CampSave.FilePath));
        File.Delete(CampSave.FilePath);
        EditorSceneManager.OpenScene("Assets/Scenes/Large Areas/CrystalCaves.unity");
        SessionState.SetBool(Key, true);
        SessionState.SetFloat(Key + "Deadline", (float)EditorApplication.timeSinceStartup + 600);
        EditorApplication.EnterPlaymode();
    }

    private static void Update()
    {
        if (!SessionState.GetBool(Key, false)) return;
        try
        {
            if (error != null) throw new Exception(error);
            if (EditorApplication.timeSinceStartup > SessionState.GetFloat(Key + "Deadline", 0)) throw new Exception("timed out. So far: " + report);
            if (!EditorApplication.isPlaying || EditorApplication.isCompiling) return;
            if (runner == null) runner = new GameObject("Trophy Hover Smoke").AddComponent<TrophyHoverSmokeRunner>();
            if (!done) return;
            Debug.Log("TROPHY_HOVER_PASS:" + report);
            File.WriteAllText("Logs/TrophyHoverSmoke.txt", "PASS\n" + report);
            SessionState.SetBool(Key, false);
            RestoreSave();
            EditorApplication.Exit(0);
        }
        catch (Exception exception)
        {
            SessionState.SetBool(Key, false);
            RestoreSave();
            Directory.CreateDirectory("Logs");
            File.WriteAllText("Logs/TrophyHoverSmoke.txt", "FAIL\n" + exception.Message + "\n" + report);
            Debug.LogError("TROPHY_HOVER_FAIL: " + exception.Message + "\nSo far:" + report);
            EditorApplication.Exit(1);
        }
    }
}

public sealed class TrophyHoverSmokeRunner : MonoBehaviour
{
    private void Start()
    {
        SignalLost.UI.MechanicBriefing.Suppressed = true;
        StartCoroutine(Run());
    }

    private static void Note(string line)
    {
        TrophyHoverSmoke.report += "\n  " + line;
        Debug.Log("[TrophyHoverSmoke] " + line);
    }

    private static void Require(bool ok, string message)
    {
        if (!ok) throw new Exception(message);
    }

    private IEnumerator Run()
    {
        IEnumerator steps = Steps();
        while (true)
        {
            object current;
            try
            {
                if (!steps.MoveNext()) break;
                current = steps.Current;
            }
            catch (Exception exception)
            {
                TrophyHoverSmoke.error = exception.Message;
                yield break;
            }
            yield return current;
        }
        TrophyHoverSmoke.done = true;
    }

    // Turns the player to face the point and tilts the camera pivot to look straight at it.
    private static void Aim(PlayerInteractor player, Camera view, Vector3 at)
    {
        Vector3 flat = at - player.transform.position;
        flat.y = 0f;
        player.transform.rotation = Quaternion.LookRotation(flat);
        // The pivot takes the whole aim (yaw and pitch), whatever turns the body.
        view.transform.parent.rotation = Quaternion.LookRotation(at - view.transform.position);
        view.transform.localRotation = Quaternion.identity;
    }

    private static T Field<T>(object target, string name) =>
        (T)target.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic).GetValue(target);

    private IEnumerator Steps()
    {
        foreach (Trophy trophy in Trophy.All)
            Require(!string.IsNullOrWhiteSpace(trophy.From) && !string.IsNullOrWhiteSpace(trophy.Line), trophy.Id + " has no pop-up lines.");
        Note($"All {Trophy.All.Length} trophies have a From and a Line");

        yield return new WaitForSeconds(2f);
        TrophyStand stand = Object.FindObjectsByType<TrophyStand>(FindObjectsSortMode.None).FirstOrDefault(s => s.Index == 0);
        Require(stand != null, "No tutorial trophy stand (index 0) in the caves camp.");
        CampSave.Place("chief_toad_crown", 0);
        Require(stand.TrophyId == "chief_toad_crown", "The crown didn't go on the stand.");

        PlayerInteractor player = Object.FindAnyObjectByType<PlayerInteractor>();
        Require(player != null, "No player.");
        Camera view = Field<Camera>(player, "view");
        Require(view != null && view.transform.parent != null, "The player's camera has no pivot.");
        var body = player.GetComponent<CharacterController>();
        if (body != null) body.enabled = false;
        player.transform.position = stand.transform.position + stand.transform.forward * 4f;
        if (body != null) body.enabled = true;
        Physics.SyncTransforms();
        Vector3 trophyTop = stand.transform.position + Vector3.up * 1.05f;
        for (int i = 0; i < 20; i++) { Aim(player, view, trophyTop); yield return null; }
        yield return new WaitForSeconds(0.5f);
        Aim(player, view, trophyTop);
        yield return null;
        string seen = Physics.SphereCast(view.transform.position, 0.12f, view.transform.forward, out RaycastHit hit, 8f, ~0, QueryTriggerInteraction.Ignore)
            ? $"{hit.collider.name} at {hit.distance:0.0} m" : "nothing";
        Require(player.Admiring == stand, "Looking at the stand from 4 m didn't find it (Admiring = " + (player.Admiring != null ? player.Admiring.name : "null") +
                $"; interactor enabled {player.isActiveAndEnabled}; eye {view.transform.position}, looking {view.transform.forward}, stand {stand.transform.position}; the ray hits {seen}).");

        Transform card = Object.FindObjectsByType<CanvasGroup>(FindObjectsSortMode.None).Select(g => g.transform).FirstOrDefault(t => t.name == "Trophy Card");
        Require(card != null, "The HUD has no trophy card.");
        var group = card.GetComponent<CanvasGroup>();
        Require(group.alpha > 0.9f, "The trophy card didn't fade in (alpha " + group.alpha + ").");
        string name = card.Find("Name").GetComponent<TMP_Text>().text, from = card.Find("From").GetComponent<TMP_Text>().text;
        string line = card.Find("Line").GetComponent<TMP_Text>().text;
        Require(name == "Chief Toad's Crown" && from.Contains("Chief Toad") && line.Contains("pond") && from.StartsWith("Won from the "), $"The card reads \"{name}\" / \"{from}\" / \"{line}\".");
        Note($"Looking at the crown from 4 m: \"{name}\" / \"{from}\" / \"{line}\"");

        // Too far: 12 m away (reach is 8 m).
        if (body != null) body.enabled = false;
        player.transform.position = stand.transform.position + stand.transform.forward * 12f;
        if (body != null) body.enabled = true;
        Physics.SyncTransforms();
        Aim(player, view, trophyTop);
        yield return null;
        Aim(player, view, trophyTop);
        yield return new WaitForSeconds(1f);
        Aim(player, view, trophyTop);
        yield return null;
        Require(player.Admiring == null, "The stand was found from 12 m.");
        Require(group.alpha < 0.1f, "The card didn't fade out (alpha " + group.alpha + ").");
        Note("From 12 m: no pop-up");

        // An empty stand shows nothing.
        TrophyStand empty = Object.FindObjectsByType<TrophyStand>(FindObjectsSortMode.None).FirstOrDefault(s => s.TrophyId == null);
        if (empty != null)
        {
            if (body != null) body.enabled = false;
            player.transform.position = empty.transform.position + empty.transform.forward * 3f;
            if (body != null) body.enabled = true;
            Physics.SyncTransforms();
            Vector3 top = empty.transform.position + Vector3.up * 0.9f;
            for (int i = 0; i < 10; i++) { Aim(player, view, top); yield return null; }
            Require(player.Admiring == null, "An empty stand counted as a trophy.");
            Note("An empty stand: no pop-up");
        }
    }
}
