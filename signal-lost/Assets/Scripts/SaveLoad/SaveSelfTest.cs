using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using SignalLost.DevTools;
using SignalLost.Inventory;
using SignalLost.Progression;
using SignalLost.Story;
using SignalLost.UI;
using SignalLost.World;
using UnityEngine;

namespace SignalLost.SaveLoad
{
    /// <summary>
    /// TESTING TOOL (12-07): plays through the whole game with the developer menu's jumps (<see cref="DevJump"/>) and,
    /// at the start of every quest on every island (and once a quest task is done inside it), saves, loads that save
    /// and checks the game came back the same: the scene, the story's step, the quest tracker, where the player stood,
    /// health, the pockets, the run's parts, stages, flags and trophies, and the world's done and broken things. It also
    /// sails from Crash Meadow to the Crystal Caves and checks the pockets came along.
    ///
    /// Run it from Signal Lost &gt; Debug &gt; Save Load Self-Test (Play mode starts by itself). It uses save slot 3 and the
    /// camp save, and puts the player's own files back when it's done. The report is written to
    /// <see cref="ReportPath"/> and the Console.
    /// </summary>
    [AddComponentMenu("")]
    public sealed class SaveSelfTest : MonoBehaviour
    {
        private const int TestSlot = 3;
        private static SaveSelfTest instance;

        private readonly StringBuilder report = new StringBuilder();
        private int passed, failed, skipped, warnings;
        private readonly List<(string from, string to)> backups = new List<(string, string)>();

        public static bool Running => instance != null;
        public static string ReportPath => Path.Combine(Application.persistentDataPath, "save-selftest.txt");

        /// <summary>Starts the whole run (or one island, 0-4).</summary>
        public static void Begin(int onlyIsland = -1)
        {
            if (instance != null) return;
            instance = new GameObject("Save Load Self-Test").AddComponent<SaveSelfTest>();
            DontDestroyOnLoad(instance.gameObject);
            instance.StartCoroutine(instance.Run(onlyIsland));
        }

        /// <summary>A copy of the report in the project's Logs folder (editor only), next to the other diagnostics.</summary>
        public static string ProjectReportPath => Path.Combine(Path.GetDirectoryName(Application.dataPath) ?? ".", "Logs", "save-selftest.txt");

        private void Line(string text)
        {
            report.AppendLine(text);
            Debug.Log("[Save self-test] " + text);
            try { File.WriteAllText(ReportPath, report.ToString()); } catch (Exception) { }
            if (Application.isEditor)
                try
                {
                    Directory.CreateDirectory(Path.GetDirectoryName(ProjectReportPath));
                    File.WriteAllText(ProjectReportPath, report.ToString());
                }
                catch (Exception) { }
        }

#if UNITY_EDITOR
        /// <summary>The menu item asked for a run as Play mode started (it sets this before pressing Play).</summary>
        public const string PendingKey = "SignalLost.SaveSelfTest.Island";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void StartIfAsked()
        {
            int island = UnityEditor.SessionState.GetInt(PendingKey, 0);
            if (island == 0) return;
            UnityEditor.SessionState.EraseInt(PendingKey);
            Begin(island - 1);
        }
#endif

        private IEnumerator Run(int only)
        {
            Line($"Save/load self-test, {DateTime.Now:yyyy-MM-dd HH:mm}. Unity {Application.unityVersion}.");
            Backup();
            bool briefings = MechanicBriefing.Suppressed;
            MechanicBriefing.Suppressed = true;
            float started = Time.realtimeSinceStartup;
            try
            {
                for (int island = 0; island < StageSkip.StageCount; island++)
                {
                    if (only >= 0 && island != only) continue;
                    string[] quests = DevQuestLine.NamesFor(island);
                    Line($"--- {DevJump.IslandName(island)} ({quests.Length} quests)");
                    int last = island == 0 || island == StageSkip.StageCount - 1 ? quests.Length - 1 : quests.Length;
                    for (int quest = 0; quest <= last; quest++)
                    {
                        string name = quest < quests.Length ? quests[quest] : "every quest done";
                        bool jumped = false;
                        yield return Jump(island, quest, ok => jumped = ok);
                        if (!jumped) { failed++; Line($"FAIL  {name}: the developer menu couldn't get there."); continue; }
                        yield return SaveAndLoad($"{DevJump.IslandName(island)} / {name}");
                        if (island == StageSkip.StageCount - 1) continue; // the final fight: one save, before it
                        // Inside the quest: its briefing taken, then one of its tasks done, if it has any (eggs,
                        // crystals, leaks, the forge).
                        if (TakeQuest())
                        {
                            yield return new WaitForSeconds(1f);
                            yield return SaveAndLoad($"{DevJump.IslandName(island)} / {name} (quest taken)");
                        }
                        QuestTask task = FindObjectsByType<QuestTask>(FindObjectsSortMode.None).FirstOrDefault(t => t.Armed && !t.IsDone && t.isActiveAndEnabled);
                        if (task != null)
                        {
                            task.Complete();
                            yield return new WaitForSeconds(0.5f);
                            yield return SaveAndLoad($"{DevJump.IslandName(island)} / {name} (one task done)");
                        }
                    }
                    if (island == 0 && only < 0) yield return Sail();
                }
            }
            finally
            {
                MechanicBriefing.Suppressed = briefings;
                Restore();
            }
            Line($"=== Done in {(Time.realtimeSinceStartup - started) / 60f:0.0} min: {passed} passed, {failed} failed, {skipped} skipped, {warnings} warnings.");
            Line(failed == 0 ? "RESULT: PASS" : "RESULT: FAIL");
            instance = null;
            Destroy(gameObject);
        }

        // ---------- Getting there ----------

        private IEnumerator Jump(int island, int quest, Action<bool> done)
        {
            // The developer menu can't put out a lantern whose lamplighters are still about (12-06 crowds): beat them first.
            BeatKeepers();
            bool started = quest <= 0 ? DevJump.ToIsland(island) : DevJump.ToQuest(island, quest);
            for (float t = 0f; !started && t < 10f; t += Time.unscaledDeltaTime)
            {
                yield return null;
                started = quest <= 0 ? DevJump.ToIsland(island) : DevJump.ToQuest(island, quest);
            }
            if (!started) { done(false); yield break; }
            yield return null;
            for (float t = 0f; (DevJump.Busy || IslandVoyage.InProgress) && t < 900f; t += Time.unscaledDeltaTime) yield return null;
            for (float t = 0f; SaveLevel.Current == null && t < 20f; t += Time.unscaledDeltaTime) yield return null;
            yield return new WaitForSecondsRealtime(1.5f);
            done(SaveLevel.Current != null && !DevJump.Busy);
        }

        // Hears the current quest-giver's briefing (the story's own testing hook), so the quest's job is under way. Only
        // from a step where someone is waiting to talk.
        private static bool TakeQuest()
        {
            Tidy();
            var interactor = FindAnyObjectByType<SignalLost.Player.PlayerInteractor>();
            var caves = FindAnyObjectByType<CavesStory>();
            if (caves != null)
            {
                CavesStory.Stage at = caves.Current;
                if (at != CavesStory.Stage.Welcome && at != CavesStory.Stage.KnuckleReport && at != CavesStory.Stage.Report) return false;
                caves.CompleteCurrentForTests(interactor);
                return caves.Current != at;
            }
            var desert = FindAnyObjectByType<DesertStory>();
            if (desert != null)
            {
                DesertStory.Stage at = desert.Current;
                if (at != DesertStory.Stage.Welcome && at != DesertStory.Stage.ReportEggs && at != DesertStory.Stage.Report && at != DesertStory.Stage.Track) return false;
                desert.CompleteCurrentForTests();
                Tidy();
                return desert.Current != at;
            }
            var mud = FindAnyObjectByType<SignalLost.Mudlands.MudlandsStory>();
            if (mud != null)
            {
                var at = mud.Current;
                if (!at.ToString().StartsWith("Report", StringComparison.Ordinal) && at != SignalLost.Mudlands.MudlandsStory.Step.Arrive) return false;
                mud.CompleteCurrentForTests();
                Tidy();
                return mud.Current != at;
            }
            return false;
        }

        private static void BeatKeepers()
        {
            foreach (SignalLost.Mudlands.Keepers keepers in FindObjectsByType<SignalLost.Mudlands.Keepers>(FindObjectsSortMode.None))
            {
                if (keepers.Crew == null) continue;
                foreach (SignalLost.Mudlands.MudCritter critter in keepers.Crew.Members)
                    if (critter != null && !critter.IsDead && critter.TryGetComponent(out SignalLost.Combat.Health health))
                        health.TakeUnblockableDamage(health.Current + 1000f);
            }
        }

        // ---------- The round trip ----------

        private IEnumerator SaveAndLoad(string name)
        {
            string reason = null;
            bool can = false;
            for (float t = 0f; t < 20f; t += Time.unscaledDeltaTime)
            {
                Tidy();
                can = SaveGame.CanSaveNow(out reason);
                if (can) break;
                yield return null;
            }
            if (!can) { skipped++; Line($"SKIP  {name}: can't save here ({reason})"); yield break; }

            SaveData before = SaveGame.Capture();
            string questBefore = QuestKey();
            if (!SaveGame.SaveTo(TestSlot)) { failed++; Line($"FAIL  {name}: SaveTo returned false"); yield break; }
            SaveGame.Reread();
            bool restored = false;
            void OnRestored(SaveData _) => restored = true;
            SaveLevel.Restored += OnRestored;
            if (!SaveGame.Load(TestSlot)) { SaveLevel.Restored -= OnRestored; failed++; Line($"FAIL  {name}: Load returned false"); yield break; }
            for (float t = 0f; !restored && t < 90f; t += Time.unscaledDeltaTime) yield return null;
            SaveLevel.Restored -= OnRestored;
            if (!restored) { failed++; Line($"FAIL  {name}: the save never finished loading ({before.scene}, {before.stage})"); yield break; }
            yield return new WaitForSecondsRealtime(1.2f); // the story's own checks (twice a second) settle
            Tidy();

            SaveData after = SaveGame.Capture();
            var problems = new List<string>();
            var notes = new List<string>();
            if (after == null) problems.Add("no level after loading");
            else Compare(before, after, questBefore, QuestKey(), problems, notes);
            if (ScreenFade.Instance.Alpha > 0.01f) problems.Add($"the screen is still faded ({ScreenFade.Instance.Alpha:0.00})");
            var walker = FindAnyObjectByType<SignalLost.Player.FirstPersonController>();
            if (walker == null || !walker.enabled) problems.Add("the player has no control after loading");
            if (!SaveGame.CanSaveNow(out string again)) notes.Add("can't save straight after loading: " + again);

            if (problems.Count == 0)
            {
                passed++;
                Line($"PASS  {name}  [{before.stage}]");
            }
            else
            {
                failed++;
                Line($"FAIL  {name}  [{before.stage}]");
                foreach (string problem in problems) Line("        - " + problem);
            }
            foreach (string note in notes) { warnings++; Line("        note: " + note); }
        }

        private static void Tidy()
        {
            DialogueUi.Current?.CloseAll();
            for (int i = 0; i < 20 && GameplayOverlay.Current != null && GameplayOverlay.Current.CardOpen; i++) GameplayOverlay.Current.DismissCard();
            if (PauseMenu.Current != null && PauseMenu.Current.IsOpen) PauseMenu.Current.Resume();
        }

        private static string QuestKey()
        {
            var overlay = GameplayOverlay.Current;
            if (overlay == null) return "";
            var field = typeof(GameplayOverlay).GetField("trackedKey", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            return field != null ? field.GetValue(overlay) as string ?? "" : "";
        }

        private static void Compare(SaveData a, SaveData b, string questA, string questB, List<string> problems, List<string> notes)
        {
            void Same(string what, object x, object y) { if (!Equals(x, y)) problems.Add($"{what}: {x} -> {y}"); }
            void SameSet(string what, IEnumerable<string> x, IEnumerable<string> y)
            {
                var gone = x.Except(y).ToList();
                var added = y.Except(x).ToList();
                if (gone.Count > 0 || added.Count > 0)
                    problems.Add($"{what}: lost [{string.Join(", ", gone)}] gained [{string.Join(", ", added)}]");
            }
            void SameList<T>(string what, List<T> x, List<T> y)
            {
                if (!x.SequenceEqual(y)) problems.Add($"{what}: [{string.Join(", ", x)}] -> [{string.Join(", ", y)}]");
            }

            Same("scene", a.scene, b.scene);
            Same("step", a.stage, b.stage);
            Same("quest", a.label, b.label);
            string[] qa = questA.Split('|'), qb = questB.Split('|');
            if (qa[0] != qb[0]) problems.Add($"quest tracker title: \"{qa[0]}\" -> \"{qb[0]}\"");
            else if (questA != questB) notes.Add($"quest tracker text: \"{Short(questA)}\" -> \"{Short(questB)}\"");
            if (Vector3.Distance(a.position, b.position) > 0.6f) problems.Add($"position: {a.position} -> {b.position}");
            if (Mathf.Abs(Mathf.DeltaAngle(a.yaw, b.yaw)) > 3f) problems.Add($"facing: {a.yaw:0} -> {b.yaw:0}");
            if (Mathf.Abs(a.health - b.health) > 1f) problems.Add($"health: {a.health:0} -> {b.health:0}");
            Same("drinks", a.drinks, b.drinks);
            if (a.hasRespawn != b.hasRespawn || Vector3.Distance(a.respawnPosition, b.respawnPosition) > 0.6f)
                problems.Add($"respawn point: {a.respawnPosition} -> {b.respawnPosition}");
            SameSet("gear", a.items, b.items);
            SameList("scrap", a.scrap, b.scrap);
            SameList("upgrades", a.upgrades, b.upgrades);
            SameSet("supplies", a.supplyIds.Select((id, i) => id + "x" + a.supplyCounts[i]), b.supplyIds.Select((id, i) => id + "x" + b.supplyCounts[i]));
            SameSet("key items", a.keyItems, b.keyItems);
            SameSet("ship parts", a.partNames.Select((p, i) => p + "@" + a.partStages[i]), b.partNames.Select((p, i) => p + "@" + b.partStages[i]));
            SameSet("main parts", a.mainParts, b.mainParts);
            SameSet("cleared stages", a.clearedStages, b.clearedStages);
            SameSet("unlocked stages", a.unlockedStages, b.unlockedStages);
            SameSet("trophies on stands", a.trophies.Select((t, i) => t + "@" + a.stands[i]), b.trophies.Select((t, i) => t + "@" + b.stands[i]));
            SameSet("trophies lying", a.lyingTrophies, b.lyingTrophies);
            SameSet("run flags", a.runFlags, b.runFlags);
            SameSet("world", a.world, b.world);
            SameSet("story flags", a.flags, b.flags);
            SameSet("story progress", a.downed, b.downed);
            Same("story count", a.count, b.count);
            Same("propeller hat", a.propellerHat, b.propellerHat);
            Same("Skimmer owned", a.kartOwned, b.kartOwned);
            for (int i = 0; i < a.keys.Count; i++)
            {
                string key = a.keys[i];
                if (key.StartsWith("kart", StringComparison.Ordinal))
                {
                    if (Mathf.Abs(a.GetFloat(key) - b.GetFloat(key)) > 0.75f) notes.Add($"{key}: {a.values[i]} -> {b.Get(key)}");
                    continue;
                }
                if (a.values[i] != b.Get(key)) problems.Add($"{key}: {a.values[i]} -> {b.Get(key)}");
            }
            var scrapA = a.droppedScrap.GroupBy(s => s).ToDictionary(g => g.Key, g => g.Count());
            var scrapB = b.droppedScrap.GroupBy(s => s).ToDictionary(g => g.Key, g => g.Count());
            if (scrapA.Count != scrapB.Count || scrapA.Any(p => !scrapB.TryGetValue(p.Key, out int n) || n != p.Value))
                notes.Add($"scrap on the ground: {a.droppedScrap.Count} -> {b.droppedScrap.Count} (some may have been picked up or timed out)");
        }

        private static string Short(string text) => text.Length > 140 ? text.Substring(0, 140) + "..." : text.Replace("\n", " / ");

        // ---------- The boat ----------

        // Crash Meadow's last quest is boarding the boat: the pockets should come along to the Crystal Caves.
        private IEnumerator Sail()
        {
            bool ready = false;
            yield return Jump(0, DevQuestLine.NamesFor(0).Length - 1, ok => ready = ok);
            var pockets = PlayerInventory.Current;
            if (!ready || pockets == null) { failed++; Line("FAIL  sailing to the caves: couldn't get to the boat"); yield break; }
            pockets.AddScrap(ScrapType.Wiring, 7); // something to carry that the caves' own start doesn't have
            pockets.AddKeyItem("selftest_marker");
            yield return null;
            var before = new SaveData();
            SaveGame.CapturePockets(before, pockets);
            if (!DevJump.CompleteCurrentQuest()) { failed++; Line("FAIL  sailing to the caves: the boat didn't sail"); yield break; }
            yield return null;
            for (float t = 0f; (DevJump.Busy || IslandVoyage.InProgress) && t < 300f; t += Time.unscaledDeltaTime) yield return null;
            yield return new WaitForSecondsRealtime(1.5f);
            pockets = PlayerInventory.Current;
            if (pockets == null || StageSkip.CurrentIndex != 1) { failed++; Line("FAIL  sailing to the caves: didn't arrive"); yield break; }
            var after = new SaveData();
            SaveGame.CapturePockets(after, pockets);
            var problems = new List<string>();
            if (!before.items.All(after.items.Contains)) problems.Add($"gear: [{string.Join(", ", before.items)}] -> [{string.Join(", ", after.items)}]");
            if (!before.scrap.SequenceEqual(after.scrap)) problems.Add($"scrap: [{string.Join(", ", before.scrap)}] -> [{string.Join(", ", after.scrap)}]");
            if (!before.upgrades.SequenceEqual(after.upgrades)) problems.Add($"upgrades: [{string.Join(", ", before.upgrades)}] -> [{string.Join(", ", after.upgrades)}]");
            if (!before.keyItems.All(after.keyItems.Contains)) problems.Add($"key items: [{string.Join(", ", before.keyItems)}] -> [{string.Join(", ", after.keyItems)}]");
            pockets.RemoveKeyItem("selftest_marker");
            if (problems.Count == 0) { passed++; Line("PASS  sailing to the caves: the pockets came along"); }
            else
            {
                failed++;
                Line("FAIL  sailing to the caves: the pockets didn't come along");
                foreach (string problem in problems) Line("        - " + problem);
            }
        }

        // ---------- The player's own files ----------

        private void Backup()
        {
            var files = new List<string> { CampSave.FilePath };
            for (int slot = 1; slot <= SaveGame.SlotCount; slot++) files.Add(SaveGame.PathFor(slot));
            foreach (string file in files)
            {
                string copy = file + ".selftest-backup";
                try
                {
                    if (File.Exists(copy)) File.Delete(copy);
                    if (File.Exists(file)) File.Copy(file, copy);
                    backups.Add((file, copy));
                }
                catch (Exception exception) { Line("Couldn't back up " + file + ": " + exception.Message); }
            }
        }

        private void Restore()
        {
            foreach ((string file, string copy) in backups)
            {
                try
                {
                    if (File.Exists(file)) File.Delete(file);
                    if (File.Exists(copy)) { File.Copy(copy, file); File.Delete(copy); }
                }
                catch (Exception exception) { Line("Couldn't put back " + file + ": " + exception.Message); }
            }
            SaveGame.Reread();
            Line("Your save slots and camp save are back as they were.");
        }
    }
}
