using System;
using SignalLost.Inventory;
using SignalLost.Player;
using SignalLost.UI;
using UnityEngine;

namespace SignalLost.Progression
{
    /// <summary>
    /// A boss trophy lying in the loot a boss leaves behind (meeting notes 10-23). E picks it up into the pockets (as a
    /// key item); the player then sets it on a <see cref="TrophyStand"/> at camp.
    /// </summary>
    public sealed class TrophyPickup : MonoBehaviour, IInteractable
    {
        [SerializeField] private string trophyId;

        public Trophy Trophy => Trophy.Find(trophyId);
        public string Prompt => "Pick up " + (Trophy != null ? Trophy.Name : "trophy");

        /// <summary>Raised when any trophy is picked up, with its Id.</summary>
        public static event Action<string> PickedUp;

        /// <summary>Lays a trophy on the ground at <paramref name="position"/>, glinting so it stands out from the loot.</summary>
        public static TrophyPickup Create(string trophyId, Vector3 position)
        {
            Trophy trophy = Trophy.Find(trophyId);
            var root = new GameObject(trophy != null ? trophy.Name : trophyId);
            root.transform.position = position;
            GameObject model = trophy != null ? trophy.LoadModel() : null;
            Transform visual = model != null ? Instantiate(model, root.transform).transform : GameObject.CreatePrimitive(PrimitiveType.Cube).transform;
            visual.SetParent(root.transform, false);
            foreach (Collider part in visual.GetComponentsInChildren<Collider>()) Destroy(part);
            // Floats and spins at the shared collectable size; its floating box is what the crosshair finds.
            var floating = root.AddComponent<FloatingPickup>();
            floating.SetModel(visual);
            var glow = new GameObject("Glint").AddComponent<Light>();
            glow.transform.SetParent(root.transform, false);
            glow.transform.localPosition = new Vector3(0f, 1f, 0f);
            glow.type = LightType.Point;
            glow.color = new Color(1f, 0.85f, 0.35f);
            glow.range = 5f;
            glow.intensity = 3f;
            var pickup = root.AddComponent<TrophyPickup>();
            pickup.trophyId = trophyId;
            return pickup;
        }

        public bool CanInteract(PlayerInteractor player) => isActiveAndEnabled && player.Gear != null;

        public bool Interact(PlayerInteractor player)
        {
            PlayerInventory inventory = player.Gear.Inventory;
            if (inventory == null) return false;
            inventory.AddKeyItem(trophyId);
            // 12-07: it goes straight onto its stand at camp (the pick-up is still announced first, so the stories
            // see the same pick-up then placement as when it was carried home).
            PickedUp?.Invoke(trophyId);
            bool placed = TrophyStand.AutoPlace(trophyId);
            GameplayOverlay.Instance.ShowItemCard(Trophy != null ? Trophy.Name : trophyId,
                placed ? "A trophy for the camp. The crabs have already set it on its stand by the tent; it stays there for good."
                       : "A trophy for the camp. Take it home and set it on a trophy stand by the tent; it stays there for good.",
                new Color(1f, 0.85f, 0.35f), "BOSS TROPHY");
            Destroy(gameObject);
            return true;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => PickedUp = null;
    }
}
