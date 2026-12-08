using System.Collections;
using SignalLost.Core;
using SignalLost.Enemies.Desert;
using SignalLost.Inventory;
using SignalLost.Mudlands;
using SignalLost.Player;
using SignalLost.UI;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SignalLost.Melee
{
    /// <summary>
    /// Melee as story progression (Adam, 12-05: "melee will start early on in the game"). Every scene's player gets bare
    /// fists on Q (a <see cref="MeleeLoadout"/> at tier 0) as something the mechanic can always do, and the Gaussian Brass
    /// Knuckles' tiers are story rewards that carry on to every later stage of the session (session flags in
    /// <see cref="MudlandsProgress"/>, the way <see cref="DrunkDriving"/> keeps the car):
    /// <list type="bullet">
    /// <item>I: the Crystal Caves' Knuckle Down quest (Amanda, 12-02), the key item <see cref="KeyItems.GaussKnuckles"/>;</item>
    /// <item>II: beating Clutch McCheddar, the Mudlands' boss;</item>
    /// <item>III: beating Briarwing, early in the Desert Dunes.</item>
    /// </list>
    /// It only ever raises the tier, so the finale and the melee arena (their playtest loadout sets III) are left alone.
    /// Added to the player at runtime, so the Player prefab is unchanged.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class KnuckleUnlock : MonoBehaviour
    {
        /// <summary>The tier the caves quest gives.</summary>
        public const int StoryTier = 1;
        /// <summary>The scenes whose stage boss gives tier II and tier III.</summary>
        public const string TierTwoScene = "Mudlands", TierThreeScene = "DesertDunes";

        private PlayerInventory pockets;
        private FirstPersonController movement;

        /// <summary>The knuckles have been earned (tier I or better).</summary>
        public bool Unlocked => EarnedTier >= 1;

        /// <summary>The highest knuckle tier the story has given this session (0: bare fists).</summary>
        public int EarnedTier =>
            MudlandsProgress.Has(MudlandsProgress.KnucklesIIIFlag) ? 3 :
            MudlandsProgress.Has(MudlandsProgress.KnucklesIIFlag) ? 2 :
            (pockets != null && pockets.HasKeyItem(KeyItems.GaussKnuckles)) || MudlandsProgress.Has(MudlandsProgress.KnucklesFlag) ? 1 : 0;

        // Every scene's player gets the component.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AttachToPlayer()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
            EnsureOnPlayer();
        }

        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode) => EnsureOnPlayer();

        private static void EnsureOnPlayer()
        {
            var gear = FindAnyObjectByType<PlayerGear>();
            if (gear != null && gear.GetComponent<KnuckleUnlock>() == null) gear.gameObject.AddComponent<KnuckleUnlock>();
        }

        private void Awake()
        {
            pockets = GetComponent<PlayerInventory>();
            movement = GetComponent<FirstPersonController>();
        }

        private void OnEnable()
        {
            if (pockets != null) pockets.Changed += Refresh;
            DesertMiniBoss.Defeated += OnBossDefeated;
        }

        private void OnDisable()
        {
            if (pockets != null) pockets.Changed -= Refresh;
            DesertMiniBoss.Defeated -= OnBossDefeated;
        }

        // Whichever of this and FinaleLoadout starts first, FinaleLoadout raises the tiers to III.
        private void Start() => Refresh();

        private void Refresh()
        {
            if (pockets != null && pockets.HasKeyItem(KeyItems.GaussKnuckles)) MudlandsProgress.Set(MudlandsProgress.KnucklesFlag);
            var loadout = GetComponent<MeleeLoadout>();
            if (loadout == null)
            {
                // Only a full player can punch (the fists read the laser's input actions); test rigs are skipped quietly.
                var gear = GetComponent<PlayerGear>();
                if (gear == null || gear.Laser == null || gear.Laser.InputActions == null || GetComponent<PlayerLife>() == null) return;
                loadout = gameObject.AddComponent<MeleeLoadout>(); // bare fists, no shoes
            }
            if (loadout.KnuckleTier < EarnedTier) loadout.KnuckleTier = EarnedTier;
            // The Moon Shoes bought at Eugene's (12-07): the pockets keep the purchase for the rest of the run, and this
            // puts the best pair owned on every stage's player. Only ever raises, like the knuckles.
            int shoes = pockets != null ? UpgradeCatalog.MoonShoeTier(pockets.Upgrades) : 0;
            if (loadout.ShoeTier < shoes) loadout.ShoeTier = shoes;
        }

        // Clutch (the Mudlands) and Briarwing (the desert) hand over the next tier.
        private void OnBossDefeated(DesertMiniBoss boss)
        {
            string scene = SceneManager.GetActiveScene().name;
            int tier = boss is ClutchMcCheddar && scene == TierTwoScene ? 2 : boss is Briarwing && scene == TierThreeScene ? 3 : 0;
            if (tier == 0 || EarnedTier >= tier) return;
            Grant(tier);
        }

        /// <summary>Gives a knuckle tier now (the bosses; also for tests), with its item card once the player is free to read it.</summary>
        public void Grant(int tier)
        {
            if (tier >= 1) MudlandsProgress.Set(MudlandsProgress.KnucklesFlag);
            if (tier >= 2) MudlandsProgress.Set(MudlandsProgress.KnucklesIIFlag);
            if (tier >= 3) MudlandsProgress.Set(MudlandsProgress.KnucklesIIIFlag);
            Refresh();
            if (tier >= 2) StartCoroutine(Card(tier));
        }

        // After the fight's own fanfare and any cutscene: wait until the player can move and no menu is open.
        private IEnumerator Card(int tier)
        {
            yield return new WaitForSeconds(2.5f);
            while ((movement != null && !movement.enabled) || UiMenus.AnyOpen) yield return null;
            if (GameplayOverlay.Instance == null) yield break;
            string keys = $"<b>{KeyBindings.Hint("attack")} + {KeyBindings.Hint("charge")}</b>";
            if (tier == 2)
                GameplayOverlay.Instance.ShowItemCard("Gaussian Brass Knuckles II",
                    "Clutch's nitro coil, wound into the knuckles.\n" +
                    "Punches leave an <b>overcharge mark</b>; punch a marked enemy, or knock one out, for <b>chain lightning</b>.\n" +
                    $"<b>{KeyBindings.Hint("charge")}</b>  magnet pull: yank a small enemy in, or fling yourself at a big one.\n" +
                    $"{keys} in mid-air  <b>air slam</b>: the higher you jump from, the harder it lands.",
                    RageHud.Gauss, "KNUCKLES UPGRADED");
            else
                GameplayOverlay.Instance.ShowItemCard("Gaussian Brass Knuckles III",
                    "A shard of Briarwing's thorn crest, charging the coils to the limit.\n" +
                    $"{keys}  smashes reach further, throw <b>chain lightning</b> and set off every <b>overcharge mark</b> around.\n" +
                    "Harder punches, and every melee hit heals a little more.",
                    RageHud.Gauss, "KNUCKLES MAXED");
        }
    }
}
