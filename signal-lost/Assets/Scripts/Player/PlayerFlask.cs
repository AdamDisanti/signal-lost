using System;
using SignalLost.Combat;
using SignalLost.Inventory;
using SignalLost.UI;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace SignalLost.Player
{
    /// <summary>
    /// The Scotch flask (F): a quick sip with the left hand while the right hand keeps its tool. Each sip heals half
    /// as much as the last while the player is still drunk; one drink wears off every <see cref="secondsPerStack"/>,
    /// and drinking past <see cref="BlackoutAfterStacks"/> knocks them out (<see cref="PlayerLife.Blackout"/>).
    /// Drunkenness slows and sways movement (<see cref="FirstPersonController.Impairment"/>) and blurs the view
    /// through the "Drunk Vision" volume. The left arm (<see cref="PlayerArms"/>) reads
    /// <see cref="DrinkProgress"/>.
    /// </summary>
    [RequireComponent(typeof(Health), typeof(PlayerGear))]
    public sealed partial class PlayerFlask : MonoBehaviour
    {
        [SerializeField] private InputActionAsset inputActions;
        [Tooltip("Post-processing volume with Lens Distortion and Chromatic Aberration for the drunk blur.")]
        [SerializeField] private Volume drunkVolume;

        [Header("Tuning (placeholders)")]
        [Tooltip("Health from each sip, by how many drinks are already in you (10-23 curve: gentler than halving). " +
                 "The last value repeats for any further sips.")]
        [SerializeField] private float[] healPerSip = { 35f, 28f, 22f, 17f, 13f, 10f };
        [Tooltip("Drunk stacks allowed; the next sip after this many causes a blackout.")]
        [SerializeField, Min(1)] private int blackoutAfterStacks = 5;
        [Tooltip("Length of the sip animation. Healing lands halfway through.")]
        [SerializeField, Min(0.1f)] private float drinkSeconds = 1f;
        [Tooltip("Seconds after a sip before the next one.")]
        [SerializeField, Min(0f)] private float drinkCooldown = 1f;
        [Tooltip("Seconds for one drink to wear off (after the last sip).")]
        [SerializeField, Min(0.1f)] private float secondsPerStack = 15f;

        private Health health;
        private PlayerGear gear;
        private PlayerLife life;
        private FirstPersonController movement;
        private InputActionAsset runtimeActions;
        private InputAction drink;
        private LensDistortion distortion;
        private ChromaticAberration aberration;
        private float drinkStarted = float.NegativeInfinity, nextDrink, nextSober;
        private bool sipApplied;

        public int DrunkStacks { get; private set; }
        public int BlackoutAfterStacks => BlackoutLimit;
        public float HealWhenSober => HealFor(0);
        /// <summary>Health the next sip restores: full while sober, halved for every drunk stack.</summary>
        public float NextSipHeal => HealFor(DrunkStacks);

        /// <summary>
        /// How far the current drink has worn off: 1 just after a sip, falling to 0 as the next stack wears off.
        /// The HUD drains the top drunk pip with it so the player can see when it is safe to drink again.
        /// </summary>
        public float StackWearing => DrunkStacks > 0 ? Mathf.Clamp01((nextSober - Time.time) / secondsPerStack) : 0f;

        /// <summary>Upgrades (Cast-Iron Liver) raise how many drinks fit before a blackout.</summary>
        public int BlackoutBonus { get; set; }

        private int BlackoutLimit => blackoutAfterStacks + BlackoutBonus;

        private float HealFor(int stacks) =>
            healPerSip == null || healPerSip.Length == 0 ? 35f : healPerSip[Mathf.Clamp(stacks, 0, healPerSip.Length - 1)];
        public bool IsDrinking { get; private set; }
        /// <summary>0 to 1 through the sip animation; 0 when not drinking.</summary>
        public float DrinkProgress => IsDrinking ? Mathf.Clamp01((Time.time - drinkStarted) / drinkSeconds) : 0f;
        /// <summary>0 (sober) to 1 (one sip from blacking out).</summary>
        public float Drunkenness => Mathf.Clamp01(DrunkStacks / (float)BlackoutLimit);
        /// <summary>Extra blur (0 to 1) from cutscenes such as waking up; visual only, never slows movement.</summary>
        public float ExtraDaze { get; set; }

        /// <summary>Raised when a sip lands. Argument: health restored.</summary>
        public event Action<float> Sipped;

        // ---------- Supplies on keys (Adam, 12-07) ----------
        // Mystery Snacks come first on the drink key: if one is in the pockets and the player is hurt, F eats it
        // (no animation) instead of a sip; once they run out, F drinks again. Hangover Pills have their own key
        // ("hangover_pills", 4 by default). The effects are PlayerUpgrades.UseSupply's, as from the pockets.
        public const string SnackId = "mystery_snack", PillsId = "hangover_pills";
        /// <summary>
        /// A snack lands this long after the key, like a sip landing as the flask reaches the mouth. In the Mudlands
        /// holding the same key 0.3 s starts the car's chug, which takes the snack back (<see cref="CancelSip"/>) so it
        /// isn't wasted.
        /// </summary>
        public const float SnackDelay = 0.4f;
        private float snackAt = -1f;
        public bool SnackPending => snackAt >= 0f;
        /// <summary>Raised when a snack is eaten (the health it gave).</summary>
        public event Action<float> SnackEaten;
        public int Snacks => pockets != null ? pockets.SupplyCount(SnackId) : 0;
        public int Pills => pockets != null ? pockets.SupplyCount(PillsId) : 0;
        private PlayerInventory pockets;
        private PlayerUpgrades upgrades;

        private void Awake()
        {
            health = GetComponent<Health>();
            gear = GetComponent<PlayerGear>();
            life = GetComponent<PlayerLife>();
            movement = GetComponent<FirstPersonController>();
            pockets = GetComponent<PlayerInventory>();
            upgrades = GetComponent<PlayerUpgrades>();
            if (inputActions != null)
            {
                runtimeActions = Instantiate(inputActions); SignalLost.Core.KeyBindings.Register(runtimeActions);
                InputActionMap map = runtimeActions.FindActionMap("Player", true);
                map.bindingMask = InputBinding.MaskByGroups("Keyboard&Mouse", "Gamepad");
                drink = map.FindAction("Drink", true);
            }
            if (drunkVolume != null)
            {
                VolumeProfile profile = drunkVolume.profile; // a private copy, so the asset is never changed
                profile.TryGet(out distortion);
                profile.TryGet(out aberration);
                drunkVolume.weight = 0f;
            }
        }

        private void OnEnable()
        {
            drink?.actionMap.Enable();
            if (life != null) life.Respawned += SoberUp;
        }

        private void OnDisable()
        {
            drink?.actionMap.Disable();
            if (life != null) life.Respawned -= SoberUp;
        }

        private void OnDestroy()
        {
            if (runtimeActions != null) Destroy(runtimeActions);
        }

        /// <summary>Takes a sip if the player has the flask and nothing stops them. Returns true if they started drinking.</summary>
        public bool TryDrink()
        {
            if (!gear.Has(PlayerItem.Flask) || IsDrinking || Time.time < nextDrink || health.IsDead ||
                (life != null && life.IsRespawning) || UiMenus.AnyOpen) return false;
            IsDrinking = true;
            sipApplied = false;
            drinkStarted = Time.time;
            nextDrink = Time.time + drinkSeconds + drinkCooldown;
            return true;
        }

        private void Update()
        {
            bool controllable = Application.isFocused && Cursor.lockState == CursorLockMode.Locked;
            if (controllable && drink != null && drink.WasPressedThisFrame() && !TrySnack()) TryDrink();
            if (controllable && !SignalLost.Core.KeyBindings.Listening && SignalLost.Core.KeyBindings.WasPressed("hangover_pills")) TakePills();
            if (SnackPending && Time.time >= snackAt)
            {
                snackAt = -1f;
                float before = health.Current;
                if (!health.IsDead && upgrades != null && upgrades.UseSupply(SnackId)) SnackEaten?.Invoke(health.Current - before);
            }

            if (IsDrinking)
            {
                if (!sipApplied && DrinkProgress >= 0.6f) // as the flask reaches the mouth
                {
                    sipApplied = true;
                    float healed = NextSipHeal;
                    health.Heal(healed);
                    DrunkStacks++;
                    nextSober = Time.time + secondsPerStack;
                    Sipped?.Invoke(healed);
                    if (DrunkStacks > BlackoutLimit && life != null) life.Blackout(PlayerLife.BlackoutMessage);
                }
                if (DrinkProgress >= 1f) IsDrinking = false;
            }

            if (DrunkStacks > 0 && Time.time >= nextSober && (life == null || !life.IsRespawning))
            {
                DrunkStacks--;
                nextSober = Time.time + secondsPerStack;
            }
            ApplyIntoxication();
        }

        /// <summary>The drink action's asset, so the Mudlands' hold-to-chug (DrunkDriving) can read the same button.</summary>
        public InputActionAsset Actions => inputActions;

        /// <summary>
        /// Hold-to-chug (Mudlands Drunk Driving) takes over a sip that has not landed yet: it stops with no heal and no
        /// drink. Returns false if there was no sip to take over, or it already landed.
        /// </summary>
        public bool CancelSip()
        {
            if (SnackPending) { snackAt = -1f; nextDrink = Time.time; return true; }
            if (!IsDrinking || sipApplied) return false;
            IsDrinking = false;
            nextDrink = Time.time + drinkCooldown;
            return true;
        }

        /// <summary>Adds drinks without healing (the chug). Never pushes past the blackout limit.</summary>
        public void AddDrinks(int drinks)
        {
            if (drinks <= 0) return;
            DrunkStacks = Mathf.Min(BlackoutLimit, DrunkStacks + drinks);
            nextSober = Time.time + secondsPerStack;
        }

        /// <summary>Wears off some drinks at once (Hangover Pills).</summary>
        public void SoberBy(int drinks)
        {
            DrunkStacks = Mathf.Max(0, DrunkStacks - drinks);
            nextSober = Time.time + secondsPerStack;
        }

        /// <summary>
        /// The drink key with a Mystery Snack in the pockets and health to gain: queues the snack instead of a sip.
        /// False (so the key sips as usual) with no snacks, at full health, or while something else stops it.
        /// </summary>
        public bool TrySnack()
        {
            if (Snacks <= 0 || upgrades == null || SnackPending || IsDrinking || Time.time < nextDrink || health.IsDead ||
                health.Current >= health.Max || (life != null && life.IsRespawning) || UiMenus.AnyOpen) return false;
            snackAt = Time.time + SnackDelay;
            nextDrink = Time.time + SnackDelay + 0.3f;
            return true;
        }

        /// <summary>The pills key: takes a Hangover Pill if there is one and a drink to wear off. True if one was taken.</summary>
        public bool TakePills()
        {
            if (upgrades == null || health.IsDead || (life != null && life.IsRespawning) || UiMenus.AnyOpen) return false;
            return upgrades.UseSupply(PillsId);
        }

        private void SoberUp()
        {
            snackAt = -1f;
            DrunkStacks = 0;
            IsDrinking = false;
            nextDrink = Time.time;
        }

        private void ApplyIntoxication()
        {
            if (movement != null) movement.Impairment = Drunkenness;
            if (drunkVolume == null) return;
            drunkVolume.weight = Mathf.Max(Drunkenness, ExtraDaze);
            if (distortion != null) distortion.intensity.value = -0.4f - Mathf.Sin(Time.time * 1.4f) * 0.16f;
            if (aberration != null) aberration.intensity.value = 1f;
        }
    }
}
