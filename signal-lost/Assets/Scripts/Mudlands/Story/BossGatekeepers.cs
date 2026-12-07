using System;
using SignalLost.Audio;
using SignalLost.Player;
using SignalLost.UI;
using UnityEngine;

namespace SignalLost.Mudlands
{
    /// <summary>
    /// 12-06: who you go through before a boss will see you (docs/mudlands.md section 5, "Quest crowds"): Silt's
    /// students at the foot of the road to his dojo gate ("First, my students."). Once the
    /// story has given the job (<see cref="Begin"/>), the first wave comes out when you get near (or at once); each wave
    /// beaten brings the next; the last one beaten arms the boss's encounter, and its entrance plays when you walk in.
    /// Beaten gatekeepers stay beaten: dying to the boss afterwards only sends the boss away (MudBossEncounter).
    /// </summary>
    public sealed class BossGatekeepers : MonoBehaviour
    {
        [SerializeField] private MudBossEncounter fight;
        [SerializeField] private CritterGroup[] waves = Array.Empty<CritterGroup>();
        [Tooltip("Who says the wave lines (subtitles).")]
        [SerializeField] private string speaker = "";
        [Tooltip("Said as each wave comes out (one per wave, may be empty).")]
        [SerializeField] private string[] waveLines = Array.Empty<string>();
        [Tooltip("The first wave comes out when the player is this close (0: as soon as the job is given).")]
        [SerializeField, Min(0f)] private float startRadius = 24f;

        private bool begun, done;
        private int current = -1;
        private PlayerLife player;

        public bool Done => done;

        public void Configure(MudBossEncounter encounter, CritterGroup[] groups, string who, string[] lines, float radius)
        {
            fight = encounter;
            waves = groups;
            speaker = who;
            waveLines = lines;
            startRadius = radius;
        }

        /// <summary>The story gave the job: the gatekeepers wait for the player.</summary>
        public void Begin()
        {
            if (begun) return;
            begun = true;
            if (waves.Length == 0) Finish();
        }

        private void Update()
        {
            if (!begun || done) return;
            if (current < 0)
            {
                if (player == null) player = FindAnyObjectByType<PlayerLife>();
                if (player == null || player.IsRespawning) return;
                Vector3 offset = player.transform.position - transform.position;
                offset.y = 0f;
                if (startRadius <= 0f || offset.magnitude <= startRadius) Next();
                return;
            }
            if (waves[current] == null || waves[current].AllDown) Next();
        }

        private void Next()
        {
            current++;
            if (current >= waves.Length) { Finish(); return; }
            if (waves[current] != null) waves[current].Appear();
            if (current < waveLines.Length && !string.IsNullOrEmpty(waveLines[current]))
                DialogueUi.Instance?.Subtitle(speaker, waveLines[current], 3.5f);
            Sfx.EnemyAlert(transform.position);
        }

        private void Finish()
        {
            done = true;
            if (fight != null) fight.Arm();
        }
    }
}
