using System.Collections;
using SignalLost.Enemies.Desert;
using SignalLost.Story;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SignalLost.Progression
{
    /// <summary>
    /// TESTING TOOL (Lawson, 12-06: "give me commands to skip directly to the scorpion and wyvern boss and bind it to
    /// page up and page down"; since 12-06 the developer menu's Desert Dunes rows, with the other testing tools):
    /// straight to Briarwing or straight to Pitchclaw. In the Desert Dunes, everything before the boss is done as if played
    /// (<see cref="DesertStory.BeginSkipToBoss"/>) and you're stood near it, its gauntlet cleared. From any other
    /// stage scene, or once that boss is already beaten, the desert loads fresh first (earlier islands count as finished,
    /// as with <see cref="StageSkip"/>) and the skip runs there.
    /// </summary>
    public static class BossSkip
    {
        public enum Boss { Briarwing, Pitchclaw }

        private const string DesertScene = "DesertDunes";
        private static bool loading;
        private static Boss pending;

        private static int Job(Boss boss) => boss == Boss.Briarwing ? DesertStory.BriarwingJob : DesertStory.PitchclawJob;

        public static void Go(Boss boss)
        {
            if (loading) return;
            var yellow = new Color(1f, 0.85f, 0.3f);
            DesertStory story = SceneManager.GetActiveScene().name == DesertScene ? Object.FindAnyObjectByType<DesertStory>() : null;
            if (story != null)
            {
                if (story.Skipping) { MiniBossHud.Message("TESTING TOOL: a skip is already running.", yellow, 2f); return; }
                if (story.CanSkipToBoss(Job(boss))) { story.BeginSkipToBoss(Job(boss)); return; }
            }
            else if (StageSkip.CurrentIndex < 0)
            {
                MiniBossHud.Message("TESTING TOOL: skip to a boss only works in a stage scene.", yellow, 3f);
                return;
            }
            if (!Application.CanStreamedLevelBeLoaded(DesertScene))
            {
                MiniBossHud.Message($"TESTING TOOL: {DesertScene} isn't in the build's scene list.", new Color(1f, 0.5f, 0.4f), 4f);
                return;
            }
            // Not in the desert, or that boss is already beaten: the desert from the start, then the skip.
            StageSkip.FinishUpTo(StageSkip.IndexOfScene(DesertScene));
            loading = true;
            pending = boss;
            Time.timeScale = 1f;
            SceneManager.sceneLoaded += Loaded;
            SceneManager.LoadScene(DesertScene);
        }

        private sealed class Runner : MonoBehaviour { }

        private static void Loaded(Scene scene, LoadSceneMode mode)
        {
            SceneManager.sceneLoaded -= Loaded;
            var host = new GameObject("Testing tool: skip to " + pending).AddComponent<Runner>();
            host.StartCoroutine(AfterLoad(host.gameObject, pending));
        }

        // The story has to have started (its Start sets Act 1 going) before it can be skipped.
        private static IEnumerator AfterLoad(GameObject host, Boss boss)
        {
            DesertStory story = null;
            for (int i = 0; i < 120 && story == null; i++)
            {
                yield return null;
                story = Object.FindAnyObjectByType<DesertStory>();
            }
            yield return null;
            yield return null;
            loading = false;
            if (story != null) story.BeginSkipToBoss(Job(boss));
            else MiniBossHud.Message("TESTING TOOL: no desert story in " + DesertScene + ".", new Color(1f, 0.5f, 0.4f), 3f);
            Object.Destroy(host);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => loading = false;
    }
}
