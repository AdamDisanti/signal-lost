using UnityEngine;

namespace SignalLost.Mudlands
{
    /// <summary>
    /// 12-06: a held crowd that piles into a boss fight once it gets going (docs/mudlands.md section 5, "Quest crowds"):
    /// Kart Kong's fans boo from the front of the grandstand, then pour onto the track when his kart breaks (Tantrum, his
    /// phase 2 on the boss bar). Put it next to the <see cref="CritterGroup"/>; with the group's settle on, they go back
    /// to booing if you leave (and pour down again next time).
    /// </summary>
    [RequireComponent(typeof(CritterGroup))]
    public sealed class CrowdJoinsFight : MonoBehaviour
    {
        [SerializeField] private MudBossEncounter fight;
        [Tooltip("They join in at this phase (as the boss bar shows it).")]
        [SerializeField, Min(1)] private int phase = 2;

        private CritterGroup crowd;

        public void Configure(MudBossEncounter encounter, int atPhase)
        {
            fight = encounter;
            phase = atPhase;
        }

        private void Awake() => crowd = GetComponent<CritterGroup>();

        private void Update()
        {
            if (fight == null || crowd == null || !crowd.IsHeld || fight.Current != MudBossEncounter.State.Fighting) return;
            if (fight.Boss != null && !fight.Boss.IsDead && fight.Boss.DisplayPhase >= phase) crowd.Wake();
        }
    }
}
