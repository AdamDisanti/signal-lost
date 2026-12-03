using SignalLost.Inventory;
using SignalLost.Mudlands;
using SignalLost.Player;
using UnityEngine;

namespace SignalLost.Melee
{
    /// <summary>
    /// The Gaussian Brass Knuckles as story gear (docs/crystal-caves-flow.md, "Knuckle Down"). Earned in the Crystal
    /// Caves as the key item <see cref="KeyItems.GaussKnuckles"/>; from then on the player gets the fists on Q with
    /// Knuckles I (no Moon Shoes), on every later stage of the session too (<see cref="MudlandsProgress.KnucklesFlag"/>),
    /// the way <see cref="DrunkDriving"/> keeps the car. Added to the player at runtime, so the Player prefab is unchanged.
    /// A player that already has a <see cref="MeleeLoadout"/> (the finale, the melee arena) is left alone.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class KnuckleUnlock : MonoBehaviour
    {
        /// <summary>The tier the caves quest gives.</summary>
        public const int StoryTier = 1;

        private PlayerInventory pockets;

        public bool Unlocked => (pockets != null && pockets.HasKeyItem(KeyItems.GaussKnuckles)) || MudlandsProgress.Has(MudlandsProgress.KnucklesFlag);

        // Every scene's player gets the component; it does nothing until the knuckles are earned.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AttachToPlayer()
        {
            UnityEngine.SceneManagement.SceneManager.sceneLoaded -= OnSceneLoaded;
            UnityEngine.SceneManagement.SceneManager.sceneLoaded += OnSceneLoaded;
            EnsureOnPlayer();
        }

        private static void OnSceneLoaded(UnityEngine.SceneManagement.Scene scene, UnityEngine.SceneManagement.LoadSceneMode mode) => EnsureOnPlayer();

        private static void EnsureOnPlayer()
        {
            var gear = FindAnyObjectByType<PlayerGear>();
            if (gear != null && gear.GetComponent<KnuckleUnlock>() == null) gear.gameObject.AddComponent<KnuckleUnlock>();
        }

        private void Awake() => pockets = GetComponent<PlayerInventory>();

        private void OnEnable()
        {
            if (pockets != null) pockets.Changed += Refresh;
        }

        private void OnDisable()
        {
            if (pockets != null) pockets.Changed -= Refresh;
        }

        // Whichever of this and FinaleLoadout starts first, FinaleLoadout raises the tiers to III.
        private void Start() => Refresh();

        private void Refresh()
        {
            if (pockets != null && pockets.HasKeyItem(KeyItems.GaussKnuckles)) MudlandsProgress.Set(MudlandsProgress.KnucklesFlag);
            if (!Unlocked || GetComponent<MeleeLoadout>() != null) return;
            var loadout = gameObject.AddComponent<MeleeLoadout>();
            loadout.KnuckleTier = StoryTier;
            loadout.ShoeTier = 0; // MeleeLoadout defaults to the finale's tier III on both
        }
    }
}
