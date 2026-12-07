using System.Collections;
using System.Linq;
using SignalLost.Combat;
using SignalLost.Enemies.Caves;
using SignalLost.Inventory;
using SignalLost.Story;
using UnityEngine;
using Stage = SignalLost.Story.CavesStory.Stage;

namespace SignalLost.DevTools
{
    /// <summary>The Crystal Caves' quests for the developer menu (docs/dev-menu.md); the story is <see cref="CavesStory"/>.</summary>
    public sealed class CavesQuests : DevQuestLine
    {
        public static readonly string[] Names =
        {
            "Knuckle Down: the gauss forge", "Job 1: the Beetles", "Job 2: the Shard Mole", "Job 3: the Geode Bear",
            "The Deep Chamber: the Cave Axolotl", "All Packed: home to camp"
        };

        private readonly CavesStory story;

        private CavesQuests(CavesStory story) => this.story = story;

        public static CavesQuests Find()
        {
            var story = Object.FindAnyObjectByType<CavesStory>();
            return story != null ? new CavesQuests(story) : null;
        }

        public override string[] Quests => Names;
        public override string Detail => $"{story.Current}, job {story.JobIndex + 1}";

        // A job's report hands over the next job, so it counts as the next quest's start.
        public override int Current => story.Current switch
        {
            Stage.Welcome or Stage.Knuckles => 0,
            Stage.KnuckleReport => 1,
            Stage.Tasks or Stage.Hunt or Stage.Fight or Stage.Loot => 1 + story.JobIndex,
            Stage.Report => 2 + story.JobIndex,
            Stage.Finale or Stage.FinaleFight or Stage.FinaleLoot => 4,
            Stage.Homecoming => 5,
            _ => 6
        };

        protected override IEnumerator Step(DevAutoplay play)
        {
            switch (story.Current)
            {
                case Stage.Hunt:
                case Stage.Fight:
                    foreach (var boss in story.CurrentBosses.Where(b => b != null && !b.IsDead))
                    {
                        play.Teleport(boss.transform.position - boss.transform.forward * 8f, boss.transform.position);
                        yield return play.Kill(boss.GetComponent<Health>());
                    }
                    yield return new WaitForSeconds(1.5f); // the loot drops after the fall
                    yield break;
                case Stage.Loot:
                case Stage.FinaleLoot:
                    yield return play.CollectLoot();
                    play.PlaceTrophies();
                    yield return new WaitForSeconds(0.2f);
                    play.PlaceTrophies(); // a trophy picked up last gets its stand now
                    yield break;
                case Stage.Homecoming:
                    play.PlaceTrophies();
                    yield return null;
                    story.CompleteCurrentForTests(play.Interactor);
                    yield break;
                case Stage.Finale:
                case Stage.FinaleFight:
                    yield return Axolotl(play);
                    yield break;
                default:
                    story.CompleteCurrentForTests(play.Interactor);
                    yield return new WaitForSeconds(0.2f);
                    yield break;
            }
        }

        // The Crystal Disruptor bought (as the player would, from Eugene), into the chamber, and the fight played down.
        private IEnumerator Axolotl(DevAutoplay play)
        {
            AxolotlLair lair = story.Lair;
            if (lair == null || lair.Axolotl == null) yield break;
            if (!story.CanSeeAxolotl)
            {
                var pockets = PlayerInventory.Current;
                Upgrade disruptor = UpgradeCatalog.Find("crystal_disruptor");
                if (pockets != null && disruptor != null && !pockets.Owns(disruptor.Id))
                {
                    foreach ((ScrapType type, int amount) in disruptor.Cost) pockets.AddScrap(type, amount);
                    pockets.Buy(disruptor);
                }
                yield return null;
            }
            CaveAxolotl axolotl = lair.Axolotl;
            if (!lair.InCutsceneOrFight)
            {
                play.Teleport(lair.transform.position + Vector3.back * 5f, lair.transform.position);
                for (float t = 0f; t < 15f && !lair.InCutsceneOrFight; t += Time.deltaTime) yield return null;
            }
            for (float t = 0f; t < 20f && !axolotl.Engaged; t += Time.deltaTime) { play.SkipCutscene(); play.TopUp(); yield return null; }
            var health = axolotl.GetComponent<Health>();
            for (float until = Time.time + 150f; !axolotl.IsDead && Time.time < until;)
            {
                play.TopUp();
                play.SkipCutscene();
                if (axolotl.IsDisguised) axolotl.Disrupt();
                foreach (CrystalChameleon c in lair.ChamberChameleons)
                    if (c != null && !c.IsDead && !c.IsDisguised) c.GetComponent<Health>().TakeDamage(9999f, play.Player);
                if (!health.TakeDamage(health.Max * 0.06f, play.Player) && axolotl.Engaged) health.TakeUnblockableDamage(health.Max * 0.03f, play.Player);
                yield return new WaitForSeconds(0.25f);
            }
            yield return new WaitForSeconds(1.5f); // the module and the gill drop
        }

        public override void PlaceAtStart(DevAutoplay play) => play.StandBefore(story.Cavendish != null ? story.Cavendish.transform : null);
    }
}
