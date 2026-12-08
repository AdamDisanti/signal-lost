using SignalLost.Player;
using UnityEngine;

namespace SignalLost.Melee
{
    /// <summary>
    /// Switches melee on for one player (docs/melee-rage.md). Since 12-05 every player has it (Adam: melee starts early;
    /// <see cref="KnuckleUnlock"/> adds it to every scene's player with bare fists, then raises the knuckles' tier as the
    /// story earns them: I in the Crystal Caves, II from Clutch, III from Briarwing). The final boss level and the melee
    /// test arena raise both tiers to III through their playtest loadout (<see cref="SignalLost.Finale.FinaleLoadout"/>).
    /// It adds the fists to the Q cycle (<see cref="PlayerGear.AddFists"/>), the rage meter, the knuckles' life steal
    /// (<see cref="MeleeLifeSteal"/>), the boss combo (<see cref="BossCombo"/>) and the double jump's effect. The knuckles aren't sold in any shop, so
    /// the tiers' numbers live here instead of in the upgrade catalog. The Moon Shoes are sold at Eugene's since 12-07
    /// (the catalog's "moon_shoes" line); <see cref="KnuckleUnlock"/> raises <see cref="ShoeTier"/> to the pair owned. The arena's testing keys change the tiers.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class MeleeLoadout : MonoBehaviour
    {
        // Per tier (0 = none): punch damage and run speed with the fists up (knuckles), run speed and jump height (shoes).
        private static readonly float[] KnuckleDamage = { 1f, 1.35f, 1.55f, 1.75f };
        private static readonly float[] KnuckleSpeed = { 1f, 1.08f, 1.12f, 1.16f };
        private static readonly float[] ShoeSpeed = { 1f, 1.08f, 1.16f, 1.22f };
        private static readonly float[] ShoeJump = { 1f, 1.2f, 1.4f, 1.55f };

        // Bare fists and no shoes until something raises them (12-05; they defaulted to III when only the finale had melee).
        [SerializeField, Range(0, 3)] private int knuckleTier;
        [SerializeField, Range(0, 3)] private int shoeTier;

        private PlayerFists fists;
        private FirstPersonController movement;

        public static string Numeral(int tier) => tier switch { 1 => "I", 2 => "II", 3 => "III", _ => "" };

        /// <summary>
        /// Gaussian Brass Knuckles tier (0 bare fists): 1 the magnet lunge and the ground smash; 2 overcharge marks, chain
        /// lightning, the magnet pull and the air slam; 3 bigger smashes that set off marks. Each tier also hits harder,
        /// heals more per hit and runs faster with the fists up.
        /// </summary>
        public int KnuckleTier
        {
            get => knuckleTier;
            set { knuckleTier = Mathf.Clamp(value, 0, 3); Apply(); }
        }

        /// <summary>Moon Shoes tier (0 none): run speed and jump height; 3 adds the directional double jump.</summary>
        public int ShoeTier
        {
            get => shoeTier;
            set { shoeTier = Mathf.Clamp(value, 0, 3); Apply(); }
        }

        private void Awake()
        {
            movement = GetComponent<FirstPersonController>();
            var gear = GetComponent<PlayerGear>();
            if (gear == null || gear.Laser == null || gear.Laser.InputActions == null || GetComponent<PlayerLife>() == null)
            {
                Debug.LogWarning("MeleeLoadout needs the full player (gear, mining laser, life); turning off.", this);
                enabled = false;
                return;
            }
            fists = GetComponent<PlayerFists>();
            if (fists == null) fists = gameObject.AddComponent<PlayerFists>();
            if (GetComponent<RageMeter>() == null) gameObject.AddComponent<RageMeter>();
            if (GetComponent<MeleeLifeSteal>() == null) gameObject.AddComponent<MeleeLifeSteal>();
            if (GetComponent<BossCombo>() == null) gameObject.AddComponent<BossCombo>();
            if (movement != null && GetComponent<MoonShoesFx>() == null) gameObject.AddComponent<MoonShoesFx>();
            gear.AddFists(fists);
            Apply();
        }

        private void Apply()
        {
            if (fists != null)
            {
                fists.KnuckleTier = knuckleTier;
                fists.DamageMultiplier = KnuckleDamage[knuckleTier];
                fists.SpeedBonus = KnuckleSpeed[knuckleTier];
            }
            if (movement != null)
            {
                movement.SetSpeedBonus(this, ShoeSpeed[shoeTier]);
                movement.JumpHeightScale = ShoeJump[shoeTier];
                movement.DoubleJump = shoeTier >= 3;
            }
        }
    }
}
