// Copy-only smoke (never in the real project). Batch: -executeMethod MudRadioPassSmoke.Start (it exits itself).
// Adam's playtest (12-07): the radio pass over every Mudlands quest. Plays Mudlands.unity and walks the whole chain
// (jobs done with MudlandsStory.CompleteCurrentForTests, bosses skipped, the lamplighters beaten first). At every report
// step, with the player sent far from camp: the objective says to radio him, the HUD hint says "Cavendish has news!",
// the "radio him" pop-up shows, and pressing the radio (CavendishRadio.Call) gives the report from there and moves the
// story on. The welcome is also taken by radio. Ends at Done with no errors. Writes Logs/MudRadioPassSmoke.txt.
using System;
using System.Collections;
using System.IO;
using System.Linq;
using SignalLost.Combat;
using SignalLost.Inventory;
using SignalLost.Mudlands;
using SignalLost.NPC;
using SignalLost.Progression;
using SignalLost.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

[InitializeOnLoad]
public static class MudRadioPassSmoke
{
    private const string Key = "SignalLost.MudRadioPassSmoke";
    internal static bool done;
    internal static readonly System.Text.StringBuilder report = new System.Text.StringBuilder();
    private static string error;
    private static MudRadioPassRunner runner;
    private static string Backup => CampSave.FilePath + ".radio-pass-backup";

    static MudRadioPassSmoke()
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
        SessionState.SetBool(Key + "HadSave", File.Exists(CampSave.FilePath));
        if (File.Exists(CampSave.FilePath)) File.Copy(CampSave.FilePath, Backup, true);
        File.Delete(CampSave.FilePath);
        EditorSceneManager.OpenScene("Assets/Scenes/Large Areas/Mudlands.unity");
        SessionState.SetBool(Key, true);
        SessionState.SetFloat(Key + "Deadline", (float)EditorApplication.timeSinceStartup + 600);
        EditorApplication.EnterPlaymode();
    }

    private static void Update()
    {
        if (!SessionState.GetBool(Key, false)) return;
        try
        {
            Require(error == null, error);
            Require(EditorApplication.timeSinceStartup < SessionState.GetFloat(Key + "Deadline", 0), "timed out");
            if (!EditorApplication.isPlaying || EditorApplication.isCompiling) return;
            if (runner == null) runner = new GameObject("Mud Radio Pass").AddComponent<MudRadioPassRunner>();
            if (!done) return;
            Finish(true, null);
        }
        catch (Exception exception) { Finish(false, exception); }
    }

    private static void Finish(bool ok, Exception exception)
    {
        SessionState.SetBool(Key, false);
        if (SessionState.GetBool(Key + "HadSave", false) && File.Exists(Backup)) File.Copy(Backup, CampSave.FilePath, true);
        else File.Delete(CampSave.FilePath);
        File.Delete(Backup);
        if (exception != null) report.AppendLine("FAIL: " + exception.Message);
        report.AppendLine(ok ? "PASS" : "FAIL");
        File.WriteAllText("Logs/MudRadioPassSmoke.txt", report.ToString());
        EditorApplication.Exit(ok ? 0 : 1);
    }

    internal static void Require(bool ok, string message)
    {
        if (!ok) throw new InvalidOperationException(message);
    }
}

public sealed class MudRadioPassRunner : MonoBehaviour
{
    private static void Note(string line) => MudRadioPassSmoke.report.AppendLine(line);

    private IEnumerator Start()
    {
        yield return new WaitForSeconds(3f);
        var story = FindAnyObjectByType<MudlandsStory>();
        MudRadioPassSmoke.Require(story != null && story.Cavendish != null, "no MudlandsStory or Cavendish");
        var pockets = PlayerInventory.Current;
        MudRadioPassSmoke.Require(pockets != null, "no player");
        // Far from camp: the far side of the island from Cavendish.
        Vector3 camp = story.Cavendish.transform.position;
        Vector3 far = new Vector3(-camp.x, camp.y, -camp.z);
        if ((far - camp).magnitude < 80f) far = camp + new Vector3(120f, 0f, 0f);

        int reports = 0;
        int popupsBeforeJob = CavendishRadio.PopupsShown;
        for (int i = 0; i < 90 && story.Current != MudlandsStory.Step.Done; i++)
        {
            MudlandsStory.Step before = story.Current;
            if (before == MudlandsStory.Step.Arrive || IsReport(before))
            {
                Teleport(pockets.gameObject, far);
                yield return new WaitForSeconds(0.4f);
                float distance = Vector3.Distance(pockets.transform.position, camp);
                int popups = popupsBeforeJob; // the pop-up may already have come while the job finished
                if (IsReport(before))
                {
                    string objective = Objective(story);
                    MudRadioPassSmoke.Require(objective.Contains("radio him"), $"{before}: the objective doesn't say to radio him: \"{objective}\"");
                    for (float t = 0f; t < 4f && (!CavendishRadio.NewsShowing || CavendishRadio.PopupsShown == popups); t += 0.2f)
                        yield return new WaitForSeconds(0.2f);
                    MudRadioPassSmoke.Require(CavendishRadio.NewsShowing, $"{before}: the HUD hint doesn't say Cavendish has news");
                    MudRadioPassSmoke.Require(CavendishRadio.PopupsShown > popups, $"{before}: no \"radio him\" pop-up (dialogue popup open {DialogueUi.Instance.PopupOpen}, menus {UiMenus.AnyOpen}, reachable {CavendishRadio.Reachable != null})");
                }
                MudRadioPassSmoke.Require(CavendishRadio.Call(), $"{before}: the radio can't reach Cavendish from {distance:0} m");
                for (int k = 0; k < 60 && DialogueUi.Instance.PopupOpen; k++)
                {
                    yield return new WaitForSeconds(0.1f);
                    DialogueUi.Instance.Advance();
                }
                yield return new WaitForSeconds(0.6f);
                MudRadioPassSmoke.Require(story.Current != before, $"{before}: the radio call didn't move the story on");
                if (IsReport(before)) reports++;
                Note($"{before}: radioed from {distance:0} m (pop-up and news hint shown) -> {story.Current}");
                continue;
            }
            if (before == MudlandsStory.Step.Lanterns || before == MudlandsStory.Step.HexLanterns) BeatKeepers();
            var signal = story.Cavendish.GetComponent<SignalLost.Scanner.QuestSignalSource>();
            bool offSeen = signal == null || !signal.enabled;
            popupsBeforeJob = CavendishRadio.PopupsShown;
            string did = story.CompleteCurrentForTests();
            for (float t = 0f; t < (before == MudlandsStory.Step.HexLanterns ? 2f : 0.8f); t += Time.deltaTime)
            {
                yield return null;
            }
            Note($"  (Cavendish's signal was off during {before}: {offSeen}; popups so far {CavendishRadio.PopupsShown})");
            Note($"{before}: {did}");
        }
        MudRadioPassSmoke.Require(story.Current == MudlandsStory.Step.Done, "story stuck at " + story.Current);
        MudRadioPassSmoke.Require(reports >= 10, $"only {reports} reports were radioed");
        Note($"Done: {reports} reports radioed, {CavendishRadio.PopupsShown} pop-ups.");
        MudRadioPassSmoke.done = true;
    }

    private static bool IsReport(MudlandsStory.Step step) => step.ToString().StartsWith("Report");

    private static string Objective(MudlandsStory story)
    {
        var method = typeof(MudlandsStory).GetMethod("Objective", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public);
        if (method != null) return (string)method.Invoke(story, method.GetParameters().Length == 1 ? new object[] { story.Current } : null) ?? "";
        return "";
    }

    // The lamplighters keep their lanterns lit: beat every keeper crew first (the old story smoke stuck here).
    private static void BeatKeepers()
    {
        foreach (Keepers keepers in FindObjectsByType<Keepers>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (keepers.Crew != null)
                foreach (MudCritter critter in keepers.Crew.Members)
                    if (critter != null && !critter.IsDead && critter.TryGetComponent(out Health health)) health.TakeDamage(health.Max * 10f, null);
    }

    private static void Teleport(GameObject player, Vector3 to)
    {
        var body = player.GetComponent<CharacterController>();
        if (body != null) body.enabled = false;
        player.transform.position = to + Vector3.up * 40f;
        if (Physics.Raycast(player.transform.position, Vector3.down, out RaycastHit hit, 200f, ~0, QueryTriggerInteraction.Ignore))
            player.transform.position = hit.point + Vector3.up * 0.2f;
        if (body != null) body.enabled = true;
    }
}
