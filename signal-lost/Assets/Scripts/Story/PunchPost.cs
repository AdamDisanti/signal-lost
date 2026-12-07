using System;
using SignalLost.Audio;
using SignalLost.Combat;
using SignalLost.Effects;
using SignalLost.Enemies.Desert;
using SignalLost.Melee;
using SignalLost.Player;
using SignalLost.Scanner;
using UnityEngine;

namespace SignalLost.Story
{
    /// <summary>
    /// A cracked crystal sealing the cave mouth for the Crystal Caves' "Knuckle Down" quest (docs/crystal-caves-flow.md): only
    /// punches hurt it, and only while the story has it <see cref="Armed"/> (from telling Cavendish about the knuckles,
    /// 12-07; until then it shows no health bar either). Laser bolts do nothing and say to use the
    /// fists. Each punch shows more of its cracks; broken, it shatters, hides and raises <see cref="Broken"/>; it stays broken.
    /// </summary>
    [RequireComponent(typeof(Health))]
    public sealed partial class PunchPost : MonoBehaviour
    {
        [Tooltip("Hidden when it breaks (the stone and its cracks).")]
        [SerializeField] private GameObject model;
        [Tooltip("Crack sets, shown one more per share of health lost (the first ones are the lightest).")]
        [SerializeField] private GameObject[] crackStages = Array.Empty<GameObject>();

        private Health health;
        private QuestSignalSource signal;
        private bool armed;
        private float nextHint;
        // One punch (or smash) breaks into one crystal only: the crystals stand shoulder to shoulder, and a hit landing
        // between two used to damage both (Amanda, 12-07: breaking one took a second with it).
        private static int punchFrame = -1;
        private static PunchPost punched;

        public event Action<PunchPost> Broken;
        public bool IsBroken => health != null && health.IsDead;

        /// <summary>Only an armed post can be broken, and only an armed one shows on the scanner.</summary>
        public bool Armed
        {
            get => armed;
            set
            {
                armed = value;
                if (signal != null) signal.enabled = armed && !IsBroken;
                // No health bar under the crosshair until it can be broken (Adam, 12-07).
                if (health != null) health.HideReadout = !armed;
            }
        }

        private void Awake()
        {
            health = GetComponent<Health>();
            signal = GetComponent<QuestSignalSource>();
            health.DamageModifier = Filter;
            health.Damaged += OnPunched;
            health.Died += OnDied;
            ShowCracks();
            Armed = armed;
        }

        private void OnDestroy()
        {
            if (health != null)
            {
                health.Damaged -= OnPunched;
                health.Died -= OnDied;
            }
        }

        // The first set shows from the start (it reads as cracked, unlike the level's rock); each punch adds more.
        private void ShowCracks()
        {
            int shown = 1 + Mathf.CeilToInt((1f - health.Normalized) * (crackStages.Length - 1));
            for (int i = 0; i < crackStages.Length; i++) if (crackStages[i] != null) crackStages[i].SetActive(i < shown);
        }

        private void OnPunched(Health _, float amount, GameObject source)
        {
            ShowCracks();
            if (health.IsDead) return;
            Vector3 at = transform.position + Vector3.up * 1.5f;
            ParticleBurst.Spawn(ParticleBurst.Kind.Sparks, at, Vector3.up, 12, 0.3f, 3f, 60f);
        }

        private float Filter(float amount, GameObject source)
        {
            if (armed && RageMeter.DealingMelee)
            {
                if (punchFrame == Time.frameCount && punched != this && punched != null) return 0f;
                punchFrame = Time.frameCount;
                punched = this;
                return amount;
            }
            bool fromPlayer = source != null && source.GetComponentInParent<PlayerLife>() != null;
            if (armed && fromPlayer && Time.time >= nextHint)
            {
                nextHint = Time.time + 3f;
                MiniBossHud.Message("It's too tough for bolts. Put your fists up and punch it.", new Color(1f, 0.85f, 0.45f), 2.5f);
            }
            return 0f;
        }

        private void OnDied(Health _)
        {
            Vector3 at = transform.position + Vector3.up * 3f; // the middle of a crystal several metres high
            ParticleBurst.Spawn(ParticleBurst.Kind.Sparks, at, Vector3.up, 60, 0.5f, 6f, 120f);
            ParticleBurst.Spawn(ParticleBurst.Kind.Smoke, at, Vector3.up, 20, 1.2f, 2f, 60f, new Color(0.5f, 0.45f, 0.4f, 0.7f));
            Sfx.PlayAt("stone_rise", at, 1f, 0.7f, 40f); // the rumble the cave's stones use, lower
            if (model != null) model.SetActive(false);
            foreach (Collider part in GetComponentsInChildren<Collider>()) part.enabled = false;
            Armed = armed; // signal off
            Broken?.Invoke(this);
        }
    }
}
