using SignalLost.Combat;
using UnityEngine;

namespace SignalLost.Melee
{
    /// <summary>
    /// The knuckles' life steal (Adam, 12-05: with the finisher gone, melee damage dealt heals). Every point of melee
    /// damage the player deals to an enemy with the Gaussian Brass Knuckles on (punches, pounds, smashes and the marks
    /// they set off) heals a share of it: <see cref="RatePerTier"/> by knuckle tier, raised by
    /// <see cref="RagePerStack"/> for each rage stack. Bare fists don't heal. Chain lightning doesn't count (it isn't
    /// dealt inside <see cref="RageMeter.As"/>). During a boss fight (a boss bar is up, or the final fight is on) it heals
    /// <see cref="BossFightShare"/> as much, from the boss and its adds alike (Adam, 12-06: it was too strong; the Scotch
    /// should be needed 5-7 times a boss fight). Added to the player by <see cref="MeleeLoadout"/>. Numbers are provisional.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class MeleeLifeSteal : MonoBehaviour
    {
        /// <summary>Share of melee damage healed, by knuckle tier (0 bare fists).</summary>
        public static readonly float[] RatePerTier = { 0f, 0.02f, 0.025f, 0.03f };
        /// <summary>Extra share per rage stack, as a multiplier on the tier's rate (10 stacks: x1.25).</summary>
        public const float RagePerStack = 0.025f;
        /// <summary>How much of the usual rate heals while a boss fight is on.</summary>
        public const float BossFightShare = 0.5f;

        /// <summary>True while a boss fight is on: a boss bar is showing or the final fight is running.</summary>
        public static bool InBossFight => SignalLost.Enemies.Desert.MiniBossHud.AnyEngaged || SignalLost.Finale.FinaleEncounter.Fighting;

        private Health health;
        private PlayerFists fists;
        private RageMeter rage;

        /// <summary>Health healed so far (tests, tuning).</summary>
        public float Healed { get; private set; }

        /// <summary>The share of melee damage healed right now.</summary>
        public float Rate
        {
            get
            {
                int tier = fists != null ? Mathf.Clamp(fists.KnuckleTier, 0, RatePerTier.Length - 1) : 0;
                return RatePerTier[tier] * (1f + RagePerStack * (rage != null ? rage.Stacks : 0)) * (InBossFight ? BossFightShare : 1f);
            }
        }

        private void Awake()
        {
            health = GetComponent<Health>();
            fists = GetComponent<PlayerFists>();
        }

        private void OnEnable() => Health.AnyDamaged += OnAnyDamaged;
        private void OnDisable() => Health.AnyDamaged -= OnAnyDamaged;

        private void OnAnyDamaged(Health target, float applied, GameObject source)
        {
            if (health == null || health.IsDead || applied <= 0f || !RageMeter.DealingMelee) return;
            if (source == null || !source.transform.IsChildOf(transform) || target.transform.IsChildOf(transform)) return;
            if (!MeleeTargets.IsEnemy(target)) return;
            if (rage == null) rage = GetComponent<RageMeter>();
            float heal = applied * Rate;
            if (heal > 0f && health.Heal(heal)) Healed += heal;
        }
    }
}
