using System.Collections;
using SignalLost.Combat;
using SignalLost.Enemies.Desert;
using SignalLost.Story;
using SignalLost.World;
using UnityEngine;
using Stage = SignalLost.Story.DesertStory.Stage;

namespace SignalLost.DevTools
{
    /// <summary>The Desert Dunes' quests for the developer menu (docs/dev-menu.md); the story is <see cref="DesertStory"/>.</summary>
    public sealed class DesertQuests : DevQuestLine
    {
        public static readonly string[] Names =
        {
            "Breakfast Run: four eggs", "The Fry-Up (and Briarwing)", "Smoke over the Ruins: Vrenn's Skimmer",
            "Smoke Him Out: Cindermaw", "Pitchclaw: seal the leaks", "The Core Worm", "Safe Keeping: the wrap-up"
        };

        private readonly DesertStory story;

        private DesertQuests(DesertStory story) => this.story = story;

        public static DesertQuests Find()
        {
            var story = Object.FindAnyObjectByType<DesertStory>();
            return story != null ? new DesertQuests(story) : null;
        }

        public override string[] Quests => Names;
        public override string Detail => $"{story.Current}, job {story.JobIndex + 1}";

        // A report hands over the next job, so it counts as that job's start; jobs: 0 Briarwing, 1 Cindermaw, 2 Pitchclaw.
        public override int Current => story.Current switch
        {
            Stage.Welcome or Stage.Eggs => 0,
            Stage.ReportEggs or Stage.Cooking or Stage.Breakfast => 1,
            Stage.Report => story.JobIndex == 0 ? 2 : 4,
            Stage.Track or Stage.Salvage or Stage.Tryout => 2,
            Stage.MainEvent or Stage.Arrival => 3,
            Stage.Tasks or Stage.Hunt or Stage.Fight or Stage.Loot => story.JobIndex == 0 ? 1 : story.JobIndex == 1 ? 3 : 4,
            Stage.WormWaiting or Stage.WormFight or Stage.WormLoot or Stage.Collapse or Stage.Climb => 5,
            Stage.Homecoming => 6,
            _ => 7
        };

        protected override IEnumerator Step(DevAutoplay play)
        {
            SignalLost.Mudlands.DrunkDriving.Instance?.ForceEnd(false);
            switch (story.Current)
            {
                case Stage.Hunt:
                case Stage.Fight:
                {
                    var job = story.CurrentJob;
                    if (job != null && job.gauntlet != null && !job.gauntlet.Cleared) { story.CompleteCurrentForTests(); yield return new WaitForSeconds(0.5f); }
                    DesertMiniBoss boss = job != null ? job.boss : null;
                    if (boss == null) yield break;
                    if (!boss.gameObject.activeSelf) boss.gameObject.SetActive(true);
                    // Close by: a boss resets if the player is far from its arena (the leash).
                    Vector3 bossAt = boss.transform.position;
                    play.Teleport(bossAt + Vector3.back * 8f, bossAt);
                    yield return new WaitForSeconds(1f); // let it wake up properly first
                    Health bossHealth = boss.GetComponent<Health>();
                    yield return play.Kill(bossHealth);
                    if (bossHealth != null && !bossHealth.IsDead)
                        Debug.Log($"[Developer menu] {boss.name} still standing ({bossHealth.Current:0}/{bossHealth.Max:0}, engaged {boss.Engaged}); trying again.");
                    yield return new WaitForSeconds(1.5f); // the loot drops after the fall
                    yield break;
                }
                case Stage.Arrival:
                    // Cindermaw's entrance plays out.
                    for (float t = 0f; t < 25f && story.Current == Stage.Arrival; t += Time.deltaTime) { play.SkipCutscene(); play.TopUp(); yield return null; }
                    yield break;
                case Stage.Loot:
                    yield return play.CollectLoot();
                    play.PlaceTrophies();
                    yield return new WaitForSeconds(0.3f);
                    yield break;
                case Stage.WormWaiting:
                case Stage.WormFight:
                {
                    DesertStageExit ambush = story.WormAmbush;
                    if (ambush == null) yield break;
                    if (story.Current == Stage.WormWaiting && !ambush.InCutsceneOrFight)
                    {
                        play.Teleport(ambush.EruptPosition + Vector3.back * 2f, ambush.EruptPosition);
                        for (float t = 0f; t < 30f && story.Current == Stage.WormWaiting; t += Time.deltaTime) { play.SkipCutscene(); play.TopUp(); yield return null; }
                    }
                    if (ambush.Worm != null) yield return play.Kill(ambush.Worm.GetComponent<Health>(), 150f);
                    yield return new WaitForSeconds(2f);
                    yield break;
                }
                case Stage.WormLoot:
                    yield return new WaitForSeconds(1f); // the fang drops a few seconds after the fall
                    yield return play.CollectLoot();
                    yield break;
                case Stage.Collapse:
                case Stage.Climb:
                {
                    WormLair lair = story.Lair;
                    for (float t = 0f; t < 30f && lair != null && !lair.IsOpen; t += Time.deltaTime) { play.TopUp(); yield return null; }
                    if (lair != null && lair.ExitPoint != null) play.Teleport(lair.ExitPoint.position + Vector3.up * 0.5f);
                    yield return new WaitForSeconds(0.5f);
                    yield break;
                }
                case Stage.Homecoming:
                    play.PlaceTrophies();
                    yield return null;
                    story.CompleteCurrentForTests();
                    yield break;
                default:
                    story.CompleteCurrentForTests();
                    yield return new WaitForSeconds(0.5f);
                    yield break;
            }
        }

        public override void PlaceAtStart(DevAutoplay play)
        {
            if (Current == 3) return; // the Main Event starts on the Skimmer, where the tryout left it
            play.StandBefore(story.Cavendish != null ? story.Cavendish.transform : null);
        }
    }
}
