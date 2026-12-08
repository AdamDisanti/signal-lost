using System;
using System.Linq;
using SignalLost.Inventory;
using SignalLost.Player;
using UnityEngine;

namespace SignalLost.Progression
{
    /// <summary>
    /// A trophy stand at the base camp (meeting notes 10-23). E on an empty stand while carrying a boss trophy sets it
    /// there; <see cref="CampSave"/> remembers it, so the camp shows it in every level and every later session.
    /// Each stand in a camp has its own <see cref="index"/>.
    /// </summary>
    public sealed class TrophyStand : MonoBehaviour, IInteractable
    {
        [SerializeField] private int index;
        [Tooltip("Where the trophy sits (its top).")]
        [SerializeField] private Transform mount;

        private GameObject shown;
        private string shownId;

        /// <summary>Raised when a trophy is set on any stand, with its Id.</summary>
        public static event Action<string> Placed;

        public int Index => index;
        /// <summary>Where the trophy sits.</summary>
        public Transform Mount => mount != null ? mount : transform;
        public string TrophyId => CampSave.TrophyOn(index);

        public string Prompt
        {
            get
            {
                if (TrophyId != null) return "";
                Trophy carried = Carried(PlayerInventory.Current);
                return carried != null ? "Place " + carried.Name : "";
            }
        }

        private void OnEnable()
        {
            CampSave.Changed += Refresh;
            Refresh();
        }

        private void OnDisable() => CampSave.Changed -= Refresh;

        public bool CanInteract(PlayerInteractor player) =>
            isActiveAndEnabled && TrophyId == null && player.Gear != null && Carried(player.Gear.Inventory) != null;

        public bool Interact(PlayerInteractor player)
        {
            if (!CanInteract(player)) return false;
            Trophy trophy = Carried(player.Gear.Inventory);
            player.Gear.Inventory.RemoveKeyItem(trophy.Id);
            CampSave.Place(trophy.Id, index);
            Placed?.Invoke(trophy.Id);
            return true;
        }

        // The first boss trophy in the pockets that is not already on display and belongs to this stand's level.
        private Trophy Carried(PlayerInventory inventory) =>
            inventory == null ? null : inventory.KeyItems.Select(Trophy.Find)
                .FirstOrDefault(t => t != null && t.Level == CampSave.LevelOfStand(index) && !CampSave.IsPlaced(t.Id));

        private void Refresh()
        {
            string id = TrophyId;
            if (id == shownId) return;
            if (shown != null) Destroy(shown);
            shown = null;
            shownId = id;
            Trophy trophy = Trophy.Find(id);
            GameObject model = trophy != null ? trophy.LoadModel() : null;
            if (model == null) return;
            shown = Instantiate(model, mount != null ? mount : transform, false);
            shown.name = trophy.Name;
            foreach (Collider part in shown.GetComponentsInChildren<Collider>()) Destroy(part);
        }

        /// <summary>
        /// Sends a trophy straight to the first free stand of its level at camp (Lawson, 12-07: "trophies automatically
        /// get put onto their stands so the player doesn't keep having to go back and forth"). Raises <see cref="Placed"/>
        /// as if it had been set there by hand. False if it has no level or every stand of its level is taken.
        /// </summary>
        public static bool AutoPlace(string trophyId)
        {
            Trophy trophy = Trophy.Find(trophyId);
            if (trophy == null || CampSave.IsPlaced(trophyId)) return false;
            int stand = CampSave.FreeStand(trophy.Level);
            if (stand < 0) return false;
            PlayerInventory pockets = PlayerInventory.Current;
            if (pockets != null) pockets.RemoveKeyItem(trophyId);
            CampSave.Place(trophyId, stand);
            Placed?.Invoke(trophyId);
            return true;
        }

        /// <summary>
        /// For a stand made at run time (the ending's camp, 12-06): gives it its save slot. Set it while the stand is
        /// inactive; it shows its trophy when it wakes.
        /// </summary>
        public void Configure(int standIndex)
        {
            index = standIndex;
            if (isActiveAndEnabled) { shownId = "?"; Refresh(); }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Placed = null;
    }
}
