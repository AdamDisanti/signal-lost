using System.Collections;
using SignalLost.Combat;
using SignalLost.Mudlands;
using UnityEngine;
using MStep = SignalLost.Mudlands.MudlandsStory.Step;

namespace SignalLost.DevTools
{
    /// <summary>The Mudlands' quests for the developer menu (docs/dev-menu.md); the story is <see cref="MudlandsStory"/>.</summary>
    public sealed class MudlandsQuests : DevQuestLine
    {
        public static readonly string[] Names =
        {
            "The Written Test", "The Practical", "Kart Kong", "Three Gongs", "Break the Dam", "Master Silt",
            "Lights Out", "Hex Lanterns", "Granny Drowse (the Sloth Witch)", "Clutch McCheddar", "Safe Keeping: the wrap-up"
        };

        private readonly MudlandsStory story;

        private MudlandsQuests(MudlandsStory story) => this.story = story;

        public static MudlandsQuests Find()
        {
            var story = Object.FindAnyObjectByType<MudlandsStory>();
            return story != null ? new MudlandsQuests(story) : null;
        }

        public override string[] Quests => Names;
        public override string Detail => story.Current.ToString();
        public override int Current => MudlandsStory.DevQuestIndex(story.Current);

        protected override IEnumerator Step(DevAutoplay play)
        {
            DrunkDriving.Instance?.ForceEnd(false);
            MudBossEncounter fight = story.CurrentFight;
            switch (story.Current)
            {
                case MStep.Kong:
                case MStep.Silt:
                case MStep.Witch:
                case MStep.Clutch:
                    if (fight == null) { story.CompleteCurrentForTests(); yield break; }
                    if (fight.Current == MudBossEncounter.State.Armed)
                    {
                        play.Teleport(fight.transform.position + Vector3.back * 3f, fight.transform.position);
                        for (float t = 0f; t < 5f && fight.Current == MudBossEncounter.State.Armed; t += Time.deltaTime) yield return null;
                    }
                    for (float t = 0f; t < 20f && fight.Current == MudBossEncounter.State.Cutscene; t += Time.deltaTime)
                    {
                        fight.SkipEntrance();
                        yield return null;
                    }
                    if (fight.Boss != null) yield return play.Kill(fight.Boss.GetComponent<Health>());
                    yield return new WaitForSeconds(3.5f); // the loot drops after the fall (Clutch's lasts about 3 s)
                    yield break;
                case MStep.KongLoot:
                case MStep.SiltLoot:
                case MStep.WitchLoot:
                case MStep.ClutchLoot:
                    yield return play.CollectLoot();
                    play.PlaceTrophies();
                    yield return new WaitForSeconds(0.5f); // the story checks its loot twice a second
                    yield break;
                case MStep.ReportClutch:
                    play.PlaceTrophies();
                    story.CompleteCurrentForTests();
                    yield return new WaitForSeconds(0.2f);
                    yield break;
                default:
                    story.CompleteCurrentForTests();
                    yield return new WaitForSeconds(0.5f);
                    yield break;
            }
        }

        public override void PlaceAtStart(DevAutoplay play) => play.StandBefore(story.Cavendish != null ? story.Cavendish.transform : null);
    }
}
