using System.Collections;
using SignalLost.Finale;
using UnityEngine;

namespace SignalLost.DevTools
{
    /// <summary>
    /// The Wasteland's "quests" for the developer menu (docs/dev-menu.md): the final fight's phases and shields, then the
    /// ending. The fight is <see cref="FinaleEncounter"/> and <see cref="CavendishMech"/>.
    /// </summary>
    public sealed class FinaleQuests : DevQuestLine
    {
        public static readonly string[] Names =
        {
            "Showdown: Cavendish's mech (intro)", "Phase 1", "First shield: the motes", "Phase 2",
            "Second shield: the light beam", "Phase 3 and the last stand", "The ending"
        };

        private readonly FinaleEncounter encounter;

        private FinaleQuests(FinaleEncounter encounter) => this.encounter = encounter;

        public static FinaleQuests Find()
        {
            var encounter = Object.FindAnyObjectByType<FinaleEncounter>();
            return encounter != null ? new FinaleQuests(encounter) : null;
        }

        private CavendishMech Mech => encounter.Mech;

        public override string[] Quests => Names;
        public override string Detail => $"{encounter.Current}, phase {Mech.Phase}{(Mech.Shielded ? ", shielded" : "")}";

        public override int Current => encounter.Current switch
        {
            FinaleEncounter.State.Waiting or FinaleEncounter.State.Intro => 0,
            FinaleEncounter.State.Won => 6,
            _ => Mech.Phase == 1 ? (Mech.Shielded ? 2 : 1) : Mech.Phase == 2 ? (Mech.Shielded ? 4 : 3) : 5
        };

        protected override IEnumerator Step(DevAutoplay play)
        {
            switch (encounter.Current)
            {
                case FinaleEncounter.State.Waiting:
                case FinaleEncounter.State.Intro:
                    if (encounter.Current == FinaleEncounter.State.Waiting)
                    {
                        StandInArena(play);
                        for (float t = 0f; t < 5f && encounter.Current == FinaleEncounter.State.Waiting; t += Time.deltaTime) yield return null;
                    }
                    encounter.SkipIntro();
                    for (float t = 0f; t < 8f && Mech.Current != CavendishMech.State.Fighting; t += Time.deltaTime) { play.TopUp(); yield return null; }
                    yield break;
                case FinaleEncounter.State.Fighting when Mech.Shielded:
                    encounter.FinishRepairForTests();
                    // The stagger, then the next phase roars in.
                    for (float t = 0f; t < 8f && Mech.Current != CavendishMech.State.Fighting; t += Time.deltaTime) { play.TopUp(); yield return null; }
                    yield break;
                case FinaleEncounter.State.Fighting:
                {
                    // Down to the next shield (or, in phase 3, to zero), a slice at a time so the thresholds work as in play.
                    int phase = Mech.Phase;
                    var health = Mech.Health;
                    for (float until = Time.time + 90f; Time.time < until && !Mech.Shielded && Mech.Phase == phase && !health.IsDead
                         && encounter.Current == FinaleEncounter.State.Fighting;)
                    {
                        play.TopUp();
                        if (!health.TakeDamage(health.Max * 0.04f, play.Player) && phase == 3 && Mech.LastStanding)
                            health.TakeUnblockableDamage(health.Max * 0.04f, play.Player);
                        yield return new WaitForSeconds(0.12f);
                    }
                    yield return new WaitForSeconds(0.5f);
                    yield break;
                }
                default:
                    play.SkipCutscene();
                    yield return new WaitForSeconds(0.5f);
                    yield break;
            }
        }

        // Inside the arena, facing the mech, a good way back from it.
        private void StandInArena(DevAutoplay play)
        {
            Vector3 centre = encounter.transform.position;
            Vector3 away = play.Player.transform.position - centre;
            away.y = 0f;
            if (away.sqrMagnitude < 1f) away = Vector3.back;
            play.Teleport(centre + away.normalized * 24f, Mech != null ? Mech.transform.position : centre);
        }

        public override void PlaceAtStart(DevAutoplay play)
        {
            int quest = Current;
            if (quest == 0 || quest == 6) return; // the arrival, and the ending's cutscene
            StandInArena(play);
            if (quest == 2 || quest == 4) encounter.ShowShieldBriefings(Mech.Phase);
        }
    }
}
