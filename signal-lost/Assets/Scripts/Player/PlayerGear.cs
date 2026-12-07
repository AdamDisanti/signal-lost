using System;
using System.Collections.Generic;
using SignalLost.Combat;
using SignalLost.Inventory;
using SignalLost.Melee;
using SignalLost.Scanner;
using SignalLost.UI;
using UnityEngine;

namespace SignalLost.Player
{
    /// <summary>
    /// The player's three items and what is in their right hand (meeting notes 10-22). Since 12-05 every player has
    /// fists (<see cref="MeleeLoadout"/>, added by <see cref="SignalLost.Melee.KnuckleUnlock"/>), usable once the laser
    /// is found. Picking (game-wide; Christian 12-06): <b>1</b> the laser, <b>2</b> the scanner, <b>3</b> the fists
    /// (knuckles). The mouse wheel cycles them: up goes 1, 2, 3 (and round), down goes back 3, 2, 1. 2 with the scanner
    /// already out does nothing.
    /// The flask is drunk with the left hand (<see cref="PlayerFlask"/>).
    /// Other systems put the tools away while they need the hands (drinking, respawning) with <see cref="Holster"/>.
    /// Items not owned yet stay unusable; collecting one shows its "new gear" card.
    /// </summary>
    [RequireComponent(typeof(PlayerInventory))]
    public sealed partial class PlayerGear : MonoBehaviour
    {
        public enum Held { Nothing, Laser, Scanner, Fists }

        [SerializeField] private MiningLaser laser;
        [Tooltip("The ScannerRig's toggle under the camera. Q only works once the scanner is owned.")]
        [SerializeField] private ScannerToggle scanner;
        [Tooltip("Items the player already has when the scene starts (free-play scenes start with everything).")]
        [SerializeField] private PlayerItem[] startingItems = Array.Empty<PlayerItem>();
        [Tooltip("Show a card explaining each item the first time it is collected.")]
        [SerializeField] private bool introduceItems = true;

        private PlayerInventory inventory;
        private readonly HashSet<object> holsters = new HashSet<object>();
        private bool scannerWasRaised, fistsOut;
        private PlayerFists fists;
        private UnityEngine.InputSystem.InputActionAsset actions;
        private UnityEngine.InputSystem.InputAction scannerKey, laserKey, fistsKey, wheel;
        private float nextWheelStep;
        private const float WheelStepGap = 0.15f; // one item per wheel flick, even from a trackpad's long swipe

        public PlayerInventory Inventory => inventory;
        public MiningLaser Laser => laser;
        public ScannerToggle Scanner => scanner;
        public bool ScannerRaised => scanner != null && scanner.isActiveAndEnabled && scanner.IsRaised;
        public bool Holstered => holsters.Count > 0;
        public PlayerFists Fists => fists;
        /// <summary>Bare fists can be held (where a scene added them) once the laser is found.</summary>
        public bool CanUseFists => fists != null && Has(PlayerItem.MiningLaser);

        /// <summary>What the right hand is holding right now.</summary>
        public Held InHand => Holstered ? Held.Nothing : ScannerRaised ? Held.Scanner : fistsOut && CanUseFists ? Held.Fists :
            Has(PlayerItem.MiningLaser) ? Held.Laser : Held.Nothing;

        /// <summary>Raised after an item is collected (not for starting items).</summary>
        public event Action<PlayerItem> Collected;

        private void Awake()
        {
            inventory = GetComponent<PlayerInventory>();
            if (laser == null) laser = GetComponent<MiningLaser>();
            if (scanner == null) scanner = GetComponentInChildren<ScannerToggle>(true);
            foreach (PlayerItem item in startingItems) inventory.Add(item);
            BindKeys();
            Refresh();
        }

        private void BindKeys()
        {
            var source = laser != null ? laser.InputActions : null;
            if (source == null) return;
            actions = Instantiate(source);
            SignalLost.Core.KeyBindings.Register(actions);
            scannerKey = actions.FindAction("Player/ToggleScanner", true);
            laserKey = actions.FindAction("Player/EquipLaser", true);
            fistsKey = actions.FindAction("Player/EquipFists", true);
            wheel = actions.FindAction("Player/CycleGear", true);
            scannerKey.Enable();
            laserKey.Enable();
            fistsKey.Enable();
            wheel.Enable();
            // The scanner reads Q itself; it hands every press to us and never toggles on its own.
            if (scanner != null) scanner.SwapPressed = () => true;
        }

        /// <summary>
        /// Adds bare fists (3, and the wheel's cycle). Only <see cref="MeleeLoadout"/> calls this.
        /// </summary>
        public void AddFists(PlayerFists added)
        {
            fists = added;
            Refresh();
        }

        private void OnDestroy()
        {
            if (actions != null) Destroy(actions);
        }

        /// <summary>Puts the fists up (true) or back to the laser (false), lowering the scanner.</summary>
        public void SetFistsOut(bool up)
        {
            if (up && !CanUseFists) return;
            if (up && scanner != null && scanner.IsRaised) scanner.SetRaised(false);
            fistsOut = up;
            Refresh();
        }

        /// <summary>Whether <paramref name="item"/> can be taken in hand now (owned, and for the fists, the laser found).</summary>
        public bool CanHold(Held item) => item switch
        {
            Held.Laser => Has(PlayerItem.MiningLaser) && laser != null,
            Held.Scanner => Has(PlayerItem.Scanner) && scanner != null,
            Held.Fists => CanUseFists,
            _ => false
        };

        /// <summary>Takes <paramref name="item"/> in hand, putting the others away. False if it can't be held now.</summary>
        public bool Select(Held item)
        {
            if (Holstered || !CanHold(item)) return false;
            switch (item)
            {
                case Held.Scanner:
                    fistsOut = false;
                    if (!scanner.enabled) Refresh();
                    if (scanner.enabled) scanner.SetRaised(true);
                    break;
                case Held.Fists:
                    SetFistsOut(true);
                    break;
                case Held.Laser:
                    if (scanner != null && scanner.IsRaised) scanner.SetRaised(false);
                    fistsOut = false;
                    break;
            }
            Refresh();
            return true;
        }

        private static readonly Held[] Cycle = { Held.Laser, Held.Scanner, Held.Fists };

        // The wheel: the next (or previous) item that can be held, in the order laser (1), scanner (2), fists (3).
        private void Step(int direction)
        {
            int at = Array.IndexOf(Cycle, InHand);
            if (at < 0) at = 0;
            for (int i = 1; i < Cycle.Length; i++)
            {
                Held next = Cycle[((at + direction * i) % Cycle.Length + Cycle.Length) % Cycle.Length];
                if (Select(next)) return;
            }
        }

        private void Update()
        {
            if (actions == null || Holstered) return;
            if (!Application.isFocused || Cursor.lockState != CursorLockMode.Locked) return;
            if (scannerKey.WasPressedThisFrame() && !ScannerRaised) Select(Held.Scanner); // 2 again: nothing (Adam, 12-06)
            if (laserKey.WasPressedThisFrame()) Select(Held.Laser);
            if (fistsKey.WasPressedThisFrame()) Select(Held.Fists);
            float scroll = wheel.ReadValue<float>();
            if (Mathf.Abs(scroll) > 0.01f && Time.unscaledTime >= nextWheelStep)
            {
                nextWheelStep = Time.unscaledTime + WheelStepGap;
                Step(scroll > 0f ? 1 : -1); // wheel up: next (1, 2, 3); wheel down: back (3, 2, 1)
            }
        }

        public bool Has(PlayerItem item) => inventory.Has(item);

        /// <summary>Gives the player an item. Returns false if they already had it.</summary>
        public bool Collect(PlayerItem item)
        {
            if (!inventory.Add(item)) return false;
            Refresh();
            if (introduceItems) Introduce(item);
            Collected?.Invoke(item);
            return true;
        }

        /// <summary>Puts both tools away until <see cref="Unholster"/> is called with the same key.</summary>
        public void Holster(object key)
        {
            if (holsters.Add(key)) Refresh();
        }

        public void Unholster(object key)
        {
            if (holsters.Remove(key)) Refresh();
        }

        // Follows the scanner being raised or lowered from anywhere.
        private void LateUpdate()
        {
            if (ScannerRaised == scannerWasRaised) return;
            scannerWasRaised = ScannerRaised;
            Refresh();
        }

        private void Refresh()
        {
            if (scanner != null)
            {
                bool canScan = Has(PlayerItem.Scanner) && !Holstered;
                if (!canScan && scanner.enabled) scanner.enabled = false; // disabling also lowers it
                else if (canScan && !scanner.enabled) scanner.enabled = true;
            }
            bool fistsUp = fistsOut && CanUseFists && !Holstered && !ScannerRaised;
            if (laser != null) laser.enabled = Has(PlayerItem.MiningLaser) && !Holstered && !ScannerRaised && !fistsUp;
            if (fists != null && fists.enabled != fistsUp) fists.enabled = fistsUp;
            scannerWasRaised = ScannerRaised;
        }

        // A short card explaining what the new gear does and how to use it.
        private void Introduce(PlayerItem item)
        {
            GameplayOverlay overlay = GameplayOverlay.Instance;
            var flask = GetComponent<PlayerFlask>();
            if (item == PlayerItem.MiningLaser && laser != null)
            {
                string combo = laser.ComboCooldown > 0f ? $" The third hit stuns critters, then needs {laser.ComboCooldown:0.#} s to recharge." : "";
                overlay.ShowItemCard("Mining Laser",
                    "Your trusty, slightly rusty multitool.\n" +
                    $"<b>Left click</b>  three-hit combo.{combo}\n" +
                    $"<b>Hold right click</b>  charge a bolt, release to fire ({laser.TapShotCooldown:0.#}-{laser.ShotCooldown:0.#} s cooldown). " +
                    "A full charge bursts on impact.\n" +
                    "<b>C in mid-air</b>  smash down. The higher you jump from, the harder it hits.",
                    UiTheme.Accent);
            }
            else if (item == PlayerItem.Scanner)
            {
                overlay.ShowItemCard("Scanner",
                    "Sniffs out ship junk, critters and anyone with a job for you.\n" +
                    $"<b>{SignalLost.Core.KeyBindings.Display("swap")}</b>  scanner, <b>{SignalLost.Core.KeyBindings.Display("laser")}</b>  laser, or the mouse wheel.\n" +
                    "It locks onto your current objective; the bar fills and the beeps quicken as you get close.",
                    UiTheme.SpeakerColor("Cavendish"));
            }
            else if (item == PlayerItem.Flask)
            {
                string heal = flask != null ? $"+{flask.HealWhenSober:0} HP while sober, half as much for every drink still in your system." : "heals you.";
                string limit = flask != null ? $"More than {flask.BlackoutAfterStacks} sips in a row and you black out." : "";
                overlay.ShowItemCard("Scotch Flask",
                    "Kirkland Signature. Medicinal. Probably.\n" +
                    $"<b>F</b>  take a quick sip: {heal}\n{limit}",
                    new Color(1f, 0.78f, 0.34f));
            }
        }
    }
}
