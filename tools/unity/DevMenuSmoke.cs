// Copy-only smoke (never in the real project). Batch: -executeMethod DevMenuSmoke.Start (no -quit; it exits itself).
// The developer menu (docs/dev-menu.md): builds Settings > Developer, then through DevJump (the menu's own calls) fast-
// forwards every island to the end of its quests, checking the loadout, the parts, the trophies and the stage clears on
// the way; jumps to an island's start by boat; and jumps back to an earlier island, checking the later progress is gone.
// Optional: -devMenuOnly <island> runs only that island's fast-forward.
using System;
using System.Collections;
using System.IO;
using System.Linq;
using SignalLost.DevTools;
using SignalLost.Inventory;
using SignalLost.Progression;
using SignalLost.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

[InitializeOnLoad]
public static class DevMenuSmoke
{
    private const string Key = "SignalLost.DevMenuSmoke";
    internal static bool done;
    internal static string report = "";
    internal static string error;
    private static DevMenuSmokeRunner runner;
    private static string Backup => CampSave.FilePath + ".smoke-backup";

    static DevMenuSmoke()
    {
        EditorApplication.update += Update;
        Application.logMessageReceived += (message, trace, type) =>
        {
            if (!SessionState.GetBool(Key, false) || !EditorApplication.isPlaying) return;
            if (type != LogType.Error && type != LogType.Exception && type != LogType.Assert) return;
            if (trace != null && trace.Contains("UnityEditor.Search")) return;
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
        string[] args = Environment.GetCommandLineArgs();
        int only = Array.IndexOf(args, "-devMenuOnly");
        SessionState.SetInt(Key + "Only", only >= 0 && only + 1 < args.Length ? int.Parse(args[only + 1]) : -1);
        EditorSceneManager.OpenScene("Assets/Scenes/MainMenu.unity");
        SessionState.SetBool(Key, true);
        SessionState.SetFloat(Key + "Deadline", (float)EditorApplication.timeSinceStartup + 2400);
        EditorApplication.EnterPlaymode();
    }

    internal static int Only => SessionState.GetInt(Key + "Only", -1);

    private static void Update()
    {
        if (!SessionState.GetBool(Key, false)) return;
        try
        {
            if (error != null) throw new Exception(error);
            if (EditorApplication.timeSinceStartup > SessionState.GetFloat(Key + "Deadline", 0)) throw new Exception("timed out. So far: " + report);
            if (!EditorApplication.isPlaying || EditorApplication.isCompiling) return;
            if (runner == null)
            {
                runner = new GameObject("Dev Menu Smoke").AddComponent<DevMenuSmokeRunner>();
                Object.DontDestroyOnLoad(runner.gameObject);
            }
            if (!done) return;
            Debug.Log("DEV_MENU_PLAY_MODE_PASS:" + report);
            File.WriteAllText("Logs/DevMenuSmoke.txt", "PASS\n" + report);
            SessionState.SetBool(Key, false);
            RestoreSave();
            EditorApplication.Exit(0);
        }
        catch (Exception exception)
        {
            SessionState.SetBool(Key, false);
            RestoreSave();
            Directory.CreateDirectory("Logs");
            File.WriteAllText("Logs/DevMenuSmoke.txt", "FAIL\n" + exception.Message + "\n" + report);
            Debug.LogError("DEV_MENU_PLAY_MODE_FAIL: " + exception.Message + "\nSo far:" + report);
            EditorApplication.Exit(1);
        }
    }
}

public sealed class DevMenuSmokeRunner : MonoBehaviour
{
    private void Start()
    {
        SignalLost.UI.MechanicBriefing.Suppressed = true;
        StartCoroutine(Run());
    }

    private static void Note(string line)
    {
        DevMenuSmoke.report += "\n  " + line;
        Debug.Log("[DevMenuSmoke] " + line);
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
                DevMenuSmoke.error = exception.Message;
                yield break;
            }
            yield return current;
        }
        DevMenuSmoke.done = true;
    }

    private static IEnumerator Jump(Func<bool> start, string what, float seconds = 600f)
    {
        float began = Time.realtimeSinceStartup;
        Require(start(), what + ": the jump didn't start.");
        string message = null;
        void Got(string m) => message = m;
        DevJump.Finished += Got;
        while (DevJump.Busy && Time.realtimeSinceStartup - began < seconds) yield return null;
        DevJump.Finished -= Got;
        Require(!DevJump.Busy, what + ": still running after " + seconds + " s.");
        Require(message != null && !message.StartsWith("couldn't", StringComparison.Ordinal), what + ": " + message);
        yield return new WaitForSeconds(1f);
        Note($"{what}: {message} ({Time.realtimeSinceStartup - began:0} s)");
    }

    private static PlayerInventory Pockets => PlayerInventory.Current;

    private IEnumerator Steps()
    {
        // ---------- The page ----------
        Canvas canvas = UiTheme.CreateCanvas("Smoke settings", 5);
        SettingsPanel panel = SettingsPanel.Create(canvas.transform, new Vector2(900f, 640f));
        panel.Show(SettingsPanel.Page.Developer);
        yield return null;
        DevMenuPage page = panel.GetComponentInChildren<DevMenuPage>(true);
        Require(page != null && page.isActiveAndEnabled, "Settings > Developer didn't build its page.");
        int islandButtons = page.GetComponentsInChildren<UnityEngine.UI.Button>(true).Count(b => b.name.StartsWith("Island ", StringComparison.Ordinal));
        Require(islandButtons == StageSkip.StageCount, $"Expected {StageSkip.StageCount} island buttons, got {islandButtons}.");
        Require(SignalLost.Core.KeyBindings.Find("cheat") == null && SignalLost.Core.KeyBindings.Find("stage_next") == null, "The testing keys are still bound.");
        Object.Destroy(canvas.gameObject);
        Note("Settings > Developer: 5 islands, testing keys gone");

        int only = DevMenuSmoke.Only;

        // ---------- Each island, played to its end ----------
        if (only < 0 || only == 0)
        {
            yield return Jump(() => DevJump.ToQuest(0, TutorialQuests.Names.Length), "Crash Meadow to the end");
            var story = Object.FindAnyObjectByType<SignalLost.Story.TutorialStory>();
            Require(story.Current == SignalLost.Story.TutorialStory.Stage.DemoComplete, "Tutorial ended at " + story.Current);
            Require(CampSave.IsPlaced("chief_toad_crown"), "The crown isn't on a stand.");
            Require(StageProgress.IsCleared(StageProgress.Tutorial), "The tutorial isn't cleared.");
            Require(Pockets.Owns("padded_overalls"), "The first upgrade wasn't bought.");
            Require(TutorialQuests.Find().Current == TutorialQuests.Names.Length - 1, "Not stopped at Set Sail.");
            if (only < 0)
            {
                // Completing "Set Sail" boards the boat, as playing would.
                yield return Jump(DevJump.CompleteCurrentQuest, "Crash Meadow: complete Set Sail", 180f);
                Require(SceneManager.GetActiveScene().name == "CrystalCaves", "Set Sail didn't sail to the caves.");
            }
        }
        if (only < 0 || only == 1)
        {
            // From the start (by boat), so the pockets are the menu's loadout rather than what the sail carried over.
            yield return Jump(() => DevJump.ToIsland(1), "Crystal Caves from the start (by boat)", 180f);
            Require(CavesQuests.Find().Current == 0, "Not at the caves' start.");
            yield return Jump(() => DevJump.ToQuest(1, CavesQuests.Names.Length), "Crystal Caves to the end");
            Require(SceneManager.GetActiveScene().name == "CrystalCaves", "Not in the caves.");
            Require(Pockets.Owns("padded_overalls_3") && Pockets.Owns("overclocked_coil_3"), "The tutorial's upgrades (top tier) weren't given. Owned: " + string.Join(", ", Pockets.Upgrades) + $" ({DevLoadout.LastGiven} given; {Object.FindObjectsByType<PlayerInventory>(FindObjectsSortMode.None).Length} inventories)");
            Require(CampSave.IsPlaced("chief_toad_crown"), "The tutorial's crown isn't on its stand.");
            Require(CampSave.IsPlaced("cave_axolotl_gill") && CampSave.IsPlaced("geode_bear_claw"), "The caves' trophies aren't on the rack.");
            Require(StageProgress.HasMainPart("Flight Control Module") && StageProgress.IsCleared(SignalLost.Story.CavesStory.HomeStage), "The caves aren't finished.");
        }
        if (only < 0 || only == 2)
        {
            yield return Jump(() => DevJump.ToQuest(2, MudlandsQuests.Names.Length), "Mudlands to the end");
            Require(Pockets.Owns("crystal_disruptor"), "The caves' Disruptor wasn't given.");
            Require(SignalLost.Mudlands.MudlandsProgress.Has(SignalLost.Mudlands.MudlandsProgress.KnucklesIIFlag), "Clutch didn't give Knuckles II.");
            Require(StageProgress.HasMainPart(SignalLost.Mudlands.MudlandsProgress.MainPart), "No Landing Gear.");
            Require(CampSave.IsPlaced("clutch_aviators"), "Clutch's aviators aren't on a stand.");
        }
        if (only < 0 || only == 3)
        {
            yield return Jump(() => DevJump.ToQuest(3, DesertQuests.Names.Length), "Desert Dunes to the end", 900f);
            Require(Pockets.Owns("swamp_waders"), "The Mudlands' upgrades weren't given.");
            Require(StageProgress.HasMainPart("Engine Core"), "No Engine Core.");
            Require(CampSave.IsPlaced("core_worm_fang"), "The Core Worm's fang isn't on a stand.");
            Require(SignalLost.Mudlands.MudlandsProgress.Has(SignalLost.Mudlands.MudlandsProgress.KnucklesIIIFlag), "Briarwing didn't give Knuckles III.");
        }
        if (only < 0 || only == 4)
        {
            yield return Jump(() => DevJump.ToQuest(4, 5), "Wasteland to phase 3");
            var encounter = Object.FindAnyObjectByType<SignalLost.Finale.FinaleEncounter>();
            Require(encounter.Mech.Phase == 3 && !encounter.Mech.Shielded, $"Expected phase 3, got {encounter.Mech.Phase}.");
            yield return Jump(DevJump.CompleteCurrentQuest, "Wasteland: complete phase 3");
            Require(encounter.Current == SignalLost.Finale.FinaleEncounter.State.Won, "The mech didn't go down.");
        }

        // ---------- An island's start, by boat ----------
        if (only < 0)
        {
            yield return Jump(() => DevJump.ToIsland(2), "Mudlands from the start (by boat)");
            Require(SceneManager.GetActiveScene().name == "Mudlands" && MudlandsQuests.Find().Current == 0, "Not at the Mudlands' start.");
            Require(Pockets.Owns("crystal_disruptor") && !Pockets.Owns("swamp_waders"), "The loadout should be the tutorial's and the caves' only.");
            Require(StageProgress.IsCleared(StageProgress.CrystalCaves) && !StageProgress.IsCleared(StageProgress.Mudlands), "The stage clears are wrong.");

            // ---------- Back to an earlier island: the later progress goes ----------
            yield return Jump(() => DevJump.ToQuest(0, 3), "Back to Crash Meadow: Bucket & Barter");
            Require(TutorialQuests.Find().Current == 3, "Not at Bucket & Barter.");
            Require(!StageProgress.IsCleared(StageProgress.CrystalCaves) && !CampSave.IsPlaced("cave_axolotl_gill"), "The caves' progress survived going back.");
        }
    }
}
