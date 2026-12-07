using System;
using System.Collections;
using SignalLost.Core;
using SignalLost.Progression;
using SignalLost.UI;
using SignalLost.World;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace SignalLost.DevTools
{
    /// <summary>
    /// TESTING TOOL (the developer menu, docs/dev-menu.md): the jumps the menu offers, run on an object that survives
    /// scene loads.
    /// <list type="bullet">
    /// <item><b>To an island:</b> everything before it counts as played (<see cref="StageSkip.ResetTo"/>), the island
    /// loads and starts from the very beginning: arriving by boat (or, for Crash Meadow, the opening), with its
    /// cutscenes. The pockets get what playing through would have left (<see cref="DevLoadout"/>).</item>
    /// <item><b>To a quest:</b> the same, then every quest before it is played through for you behind a black screen
    /// (<see cref="DevQuestLine"/>), and you're stood at the quest's start. A later quest on the island you're on
    /// carries on from where you are; an earlier one (or another island) reloads it.</item>
    /// <item><b>Complete the current quest:</b> plays it through where you are, and stops at the next one.</item>
    /// </list>
    /// </summary>
    public sealed class DevJump : MonoBehaviour
    {
        private static DevJump running;

        /// <summary>True while a jump is under way (the menu greys its buttons out).</summary>
        public static bool Busy => running != null;

        /// <summary>Raised with a short message when a jump finishes or fails.</summary>
        public static event Action<string> Finished;

        private Canvas cover;
        private TextMeshProUGUI heading, detail;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            running = null;
            Finished = null;
        }

        /// <summary>To the very start of island <paramref name="island"/> (sailing order, 0 = Crash Meadow).</summary>
        public static bool ToIsland(int island) => Begin(r => r.GoTo(island, 0));

        /// <summary>To the start of quest <paramref name="quest"/> on island <paramref name="island"/>.</summary>
        public static bool ToQuest(int island, int quest) => Begin(r => r.GoTo(island, quest));

        /// <summary>Plays the current quest through, where you are.</summary>
        public static bool CompleteCurrentQuest() => Begin(r => r.Complete());

        private static bool Begin(Func<DevJump, IEnumerator> run)
        {
            if (running != null || IslandVoyage.InProgress) return false;
            PauseMenu.Current?.Resume();
            Time.timeScale = 1f;
            running = new GameObject("Developer menu jump").AddComponent<DevJump>();
            DontDestroyOnLoad(running.gameObject);
            running.StartCoroutine(running.Run(run(running)));
            return true;
        }

        private IEnumerator Run(IEnumerator jump)
        {
            yield return jump;
            Cover(false);
            Time.timeScale = 1f;
            running = null;
            Destroy(gameObject);
        }

        private void Done(string message)
        {
            Finished?.Invoke(message);
            if (MiniBossHudReady) SignalLost.Enemies.Desert.MiniBossHud.Message("TESTING TOOL: " + message, new Color(1f, 0.85f, 0.3f), 4f);
            Debug.Log("[Developer menu] " + message);
        }

        private static bool MiniBossHudReady => UnityEngine.Object.FindAnyObjectByType<SignalLost.Player.PlayerLife>() != null;

        // ---------- To an island or a quest ----------

        private IEnumerator GoTo(int island, int quest)
        {
            if (island < 0 || island >= StageSkip.StageCount) yield break;
            string scene = IslandScene(island);
            if (!Application.CanStreamedLevelBeLoaded(scene))
            {
                Done($"{scene} isn't in the build's scene list.");
                yield break;
            }

            // A later quest on the island you're on: carry on from here.
            DevQuestLine here = StageSkip.CurrentIndex == island ? DevQuestLine.ForOpenScene() : null;
            if (here != null && quest > 0 && here.Current < quest)
            {
                yield return FastForward(here, quest, island);
                yield break;
            }

            StageSkip.ResetTo(island);
            Scene before = SceneManager.GetActiveScene(); // the island may be reloaded over itself
            if (quest <= 0)
            {
                // From the very start: by boat, or for Crash Meadow, its opening.
                if (island > 0 && IslandVoyage.BeginArrival(scene, IslandName(island)))
                {
                    yield return AfterLoad(before, scene, island);
                    while (IslandVoyage.InProgress) yield return null;
                }
                else
                {
                    // As New Game does: the opening fades itself in.
                    SceneManager.LoadScene(scene);
                    yield return AfterLoad(before, scene, island);
                }
                Done($"{StageSkip.NameOf(island)}, from the start. Everything before it counts as played.");
                yield break;
            }

            Cover(true, $"Fast-forwarding to {DevQuestLine.NamesFor(island)[Mathf.Min(quest, DevQuestLine.NamesFor(island).Length - 1)]}", "Loading " + IslandName(island) + "...");
            SceneManager.LoadScene(scene);
            yield return AfterLoad(before, scene, island);
            DevQuestLine line = DevQuestLine.ForOpenScene();
            if (line == null)
            {
                Done($"{scene} has no story the developer menu knows.");
                yield break;
            }
            yield return FastForward(line, quest, island);
        }

        // Waits for the newly loaded scene's Start methods (not the one it replaces, even if it's the same island), then
        // fills the pockets.
        private IEnumerator AfterLoad(Scene before, string scene, int island)
        {
            while (SceneManager.GetActiveScene() == before || SceneManager.GetActiveScene().name != scene) yield return null;
            yield return null;
            yield return null;
            DevAutoplay play = DevAutoplay.Find();
            if (play != null) DevLoadout.Apply(play.Player, island);
        }

        // ---------- Completing the current quest ----------

        private IEnumerator Complete()
        {
            DevQuestLine line = DevQuestLine.ForOpenScene();
            if (line == null)
            {
                Done("complete a quest works on an island (not the menu or a test scene).");
                yield break;
            }
            if (line.Current >= line.Quests.Length)
            {
                Done("every quest on this island is already done.");
                yield break;
            }
            if (line.EndsBySailing && line.Current == line.Quests.Length - 1)
            {
                // "Set Sail": board the boat, as the player would.
                SignalLost.World.IslandDock dock = SignalLost.World.IslandDock.Find(SignalLost.World.IslandDock.Role.Departure);
                if (!IslandVoyage.Begin(dock))
                {
                    Done("the boat can't sail from here.");
                    yield break;
                }
                int from = StageSkip.CurrentIndex;
                while (IslandVoyage.InProgress) yield return null;
                Done($"sailed to {StageSkip.NameOf(StageSkip.CurrentIndex >= 0 ? StageSkip.CurrentIndex : from + 1)}.");
                yield break;
            }
            yield return FastForward(line, line.Current + 1, StageSkip.CurrentIndex);
        }

        // ---------- The fast-forward ----------

        private IEnumerator FastForward(DevQuestLine line, int target, int island)
        {
            for (float t = 0f; t < 5f && !line.Ready; t += Time.deltaTime) yield return null;
            DevAutoplay play = DevAutoplay.Find();
            if (play == null)
            {
                Done("no player in this scene.");
                yield break;
            }
            target = Mathf.Min(target, line.EndsBySailing ? line.Quests.Length - 1 : line.Quests.Length);
            bool briefings = MechanicBriefing.Suppressed, cheat = CheatMode.Enabled;
            MechanicBriefing.Suppressed = true; // the pop-ups would stop the game; you'll see them when you play the quest
            play.Life.Health.Guard(this);
            string problem = null;
            try
            {
                while (line.Current < target)
                {
                    int now = line.Current;
                    Cover(true, $"Fast-forwarding to {QuestName(line, target)}", $"Playing \"{line.Quests[now]}\" for you...");
                    Debug.Log($"[Developer menu] Fast-forward: playing \"{line.Quests[now]}\" ({line.Detail}).");
                    Time.timeScale = 2.5f; // quicker, but not so quick that the physics misbehaves
                    yield return line.CompleteCurrent(play);
                    Time.timeScale = 1f;
                    if (line.Problem != null) { problem = line.Problem; break; }
                }
                play.CloseTalk();
                DismissCards();
            }
            finally
            {
                Time.timeScale = 1f;
                MechanicBriefing.Suppressed = briefings;
                CheatMode.Set(cheat);
                if (play.Life != null) play.Life.Health.Unguard(this);
            }
            if (problem != null)
            {
                Done($"couldn't fast-forward: {problem}. Stopped there; please report this.");
                yield break;
            }
            yield return null;
            line.PlaceAtStart(play);
            Done(line.Current >= line.Quests.Length
                ? $"every quest on {StageSkip.NameOf(island)} is done."
                : $"ready for \"{line.Quests[line.Current]}\". Everything before it counts as played.");
        }

        private static string QuestName(DevQuestLine line, int quest) => quest >= line.Quests.Length ? "the end of the island" : line.Quests[quest];

        private static void DismissCards()
        {
            for (int i = 0; i < 20 && GameplayOverlay.Current != null && GameplayOverlay.Current.CardOpen; i++) GameplayOverlay.Current.DismissCard();
        }

        /// <summary>The scene a jump to island <paramref name="island"/> loads (Crash Meadow starts at New Game's first scene).</summary>
        public static string IslandScene(int island) => island == 0 ? SceneNames.FirstLevel : StageSkip.SceneOf(island);

        /// <summary>The island's name as the menu shows it ("Crystal Caves").</summary>
        public static string IslandName(int island)
        {
            string name = StageSkip.NameOf(island);
            if (name.StartsWith("the ", StringComparison.Ordinal)) name = char.ToUpperInvariant(name[4]) + name.Substring(5);
            return name;
        }

        // ---------- The black cover ----------

        // Above everything (cutscenes fade the screen themselves, and would show what's being skipped).
        private void Cover(bool on, string title = "", string sub = "")
        {
            if (!on)
            {
                if (cover != null) cover.gameObject.SetActive(false);
                return;
            }
            if (cover == null)
            {
                cover = UiTheme.CreateCanvas("Developer menu: fast-forward", 96);
                cover.transform.SetParent(transform, false);
                cover.GetComponent<GraphicRaycaster>().enabled = false;
                Image black = UiTheme.Block("Black", cover.transform, new Color(0.02f, 0.02f, 0.04f, 1f));
                UiTheme.Stretch(black.rectTransform);
                heading = UiTheme.Label("Heading", black.transform, 46f, UiTheme.Accent, TextAlignmentOptions.Center, FontStyles.Bold);
                UiTheme.Place(heading.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 30f), new Vector2(1500f, 64f));
                detail = UiTheme.Label("Detail", black.transform, 26f, UiTheme.Muted, TextAlignmentOptions.Center, FontStyles.Italic);
                UiTheme.Place(detail.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -30f), new Vector2(1500f, 40f));
                TextMeshProUGUI tag = UiTheme.Label("Tag", black.transform, 20f, UiTheme.Muted, TextAlignmentOptions.Bottom);
                UiTheme.Place(tag.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 40f), new Vector2(1200f, 30f));
                tag.text = "TESTING TOOL: Settings > Developer";
            }
            cover.gameObject.SetActive(true);
            heading.text = title;
            detail.text = sub;
        }
    }
}
