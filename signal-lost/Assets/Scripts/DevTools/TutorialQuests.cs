using System.Collections;
using SignalLost.Combat;
using SignalLost.Story;
using UnityEngine;
using Stage = SignalLost.Story.TutorialStory.Stage;

namespace SignalLost.DevTools
{
    /// <summary>Crash Meadow's quests for the developer menu (docs/dev-menu.md); the story is <see cref="TutorialStory"/>.</summary>
    public sealed class TutorialQuests : DevQuestLine
    {
        public static readonly string[] Names =
        {
            "The crash (opening)", "Salvage Run: find your tools", "The Big Crab", "Bucket & Barter: meet Eugene",
            "Pond Life: the frogs", "The Chief Toad", "Trophy Night", "Set Sail: the boat to the caves"
        };

        private readonly TutorialStory story;

        private TutorialQuests(TutorialStory story) => this.story = story;

        public static TutorialQuests Find()
        {
            var story = Object.FindAnyObjectByType<TutorialStory>();
            return story != null ? new TutorialQuests(story) : null;
        }

        public override string[] Quests => Names;
        public override bool EndsBySailing => true;
        public override string Detail => story.Current.ToString();

        // Each quest starts with its quest-giver ready to hand it over (see the class summary on DevQuestLine).
        public override int Current => story.Current switch
        {
            Stage.Opening or Stage.Greeting => 0,
            Stage.SearchGear when !story.GearFound => 1,
            Stage.SearchGear or Stage.Fight or Stage.MerchantComing => 2,
            Stage.MerchantIntro or Stage.FirstUpgrade => 3,
            Stage.ShowCavendish or Stage.Frogs => 4,
            Stage.FrogsDone or Stage.ChiefToad or Stage.ToadFight or Stage.ToadBeaten => 5,
            Stage.TrophyPlaced => 6,
            _ => 7
        };

        protected override IEnumerator Step(DevAutoplay play)
        {
            switch (story.Current)
            {
                case Stage.Opening:
                    story.CompleteCurrentForTests();
                    // The wake-up by the fire plays out before Cavendish speaks.
                    for (float t = 0f; t < 20f && story.Current == Stage.Opening; t += Time.deltaTime) { play.SkipCutscene(); yield return null; }
                    yield break;
                case Stage.ChiefToad:
                case Stage.ToadFight:
                {
                    ChiefToadEncounter toad = story.Toad;
                    if (toad == null) yield break;
                    if (toad.Current == ChiefToadEncounter.State.Armed && toad.Pond != null)
                    {
                        play.Teleport(toad.Pond.position + Vector3.back * 6f, toad.Pond.position);
                        yield return new WaitForSeconds(0.3f);
                    }
                    toad.Skip();
                    for (float t = 0f; t < 10f && toad.Current != ChiefToadEncounter.State.Fighting && toad.Current != ChiefToadEncounter.State.Defeated; t += Time.deltaTime)
                        yield return null;
                    if (toad.Toad != null) yield return play.Kill(toad.Toad.GetComponent<Health>());
                    yield return new WaitForSeconds(1.5f); // the loot drops after the fall
                    yield break;
                }
                case Stage.ToadBeaten:
                    yield return play.CollectLoot();
                    play.PlaceTrophies();
                    yield return null;
                    story.CompleteCurrentForTests(); // the cooling system to Cavendish
                    yield break;
                default:
                    story.CompleteCurrentForTests();
                    yield return new WaitForSeconds(0.2f);
                    yield break;
            }
        }

        public override void PlaceAtStart(DevAutoplay play)
        {
            switch (Current)
            {
                case 0: return; // the opening plays where it is
                case 3: play.StandBefore(story.Merchant != null ? story.Merchant.transform : null, 2.5f); return;
                case 7: play.StandBefore(story.Cavendish != null ? story.Cavendish.transform : null); return;
                default: play.StandBefore(story.Cavendish != null ? story.Cavendish.transform : null); return;
            }
        }
    }
}
