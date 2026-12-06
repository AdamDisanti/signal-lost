using SignalLost.Combat;
using UnityEngine;

namespace SignalLost.Melee
{
    /// <summary>
    /// The knuckles' life steal (Adam, 12-05: with the finisher gone, melee damage dealt heals). Every point of melee
    /// damage the player deals to an enemy with the Gaussian Brass Knuckles on (punches, pounds, smashes and the marks
    /// they set off) heals a share of it: <see cref="RatePerTier"/> by knuckle tier, raised by
    /// <see cref="RagePerStack"/> for each rage stack. Bare fists don't heal. Chain lightning doesn't count (it isn't
    /// dealt inside <see cref="RageMeter.As"/>). Added to the player by <see cref="MeleeLoadout"/>. Numbers are provisional.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class MeleeLifeSteal : MonoBehaviour
    {
        /// <summary>Share of melee damage healed, by knuckle tier (0 bare fists).</summary>
        public static readonly float[] RatePerTier = { 0f, 0.04f, 0.05f, 0.06f };
        /// <summary>Extra share per rage stack, as a multiplier on the tier's rate (10 stacks: x1.5).</summary>
        public const float RagePerStack = 0.05f;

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
                return RatePerTier[tier] * (1f + RagePerStack * (rage != null ? rage.Stacks : 0));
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
