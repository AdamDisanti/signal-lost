using SignalLost.Inventory;
using SignalLost.Player;
using SignalLost.World;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

namespace SignalLost.Story
{
    /// <summary>
    /// The Skimmer as the player's own (docs/desert-revamp.md, 12-02; the go-kart until the 12-05 space rework). After
    /// Cindermaw it is left damaged and becomes an optional purchase in Eugene's shop ("Vrenn's Skimmer", for the Skimmer
    /// Keycard Vrenn hands over and scrap; the upgrade keeps its old id, mos_gokart, for saves), and
    /// it comes along to the later islands. Once owned, every island with a camp has the kart parked just outside it,
    /// ready to get into (<see cref="KartBoarding"/>). Like the Learner's Permit, owning it is also remembered for the
    /// play session (<see cref="OwnedThisSession"/>), since pockets don't carry between scenes yet.
    /// </summary>
    public static class KartGarage
    {
        public const string UpgradeId = "mos_gokart";
        /// <summary>The assembled, armed kart, built by the desert installer (Assets/Resources).</summary>
        public const string PrefabPath = "SignalLost/GoKart";

        public static bool OwnedThisSession { get; set; }
        public static bool Owned => OwnedThisSession || (PlayerInventory.Current != null && PlayerInventory.Current.Owns(UpgradeId));
        public static KartVehicle Parked { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            OwnedThisSession = false;
            Parked = null;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Install()
        {
            SceneManager.sceneLoaded += (scene, mode) => Watch();
            Watch();
        }

        private static void Watch()
        {
            if (Object.FindAnyObjectByType<IslandCamp>() == null) return;
            new GameObject("Kart Garage").AddComponent<KartGarageWatcher>();
        }

        /// <summary>Parks the player's kart outside this island's camp (once per scene). Returns it, or null.</summary>
        public static KartVehicle Spawn()
        {
            if (Parked != null) return Parked;
            var camp = Object.FindAnyObjectByType<IslandCamp>();
            var prefab = Resources.Load<GameObject>(PrefabPath);
            if (camp == null || prefab == null) return null;
            Vector3 centre = camp.transform.position;
            Vector3 spot = centre + camp.transform.forward * 14f;
            for (int i = 0; i < 16; i++)
            {
                float a = i * 22.5f * Mathf.Deg2Rad;
                Vector3 c = centre + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * (13f + (i % 2) * 3f);
                if (!NavMesh.SamplePosition(c, out NavMeshHit hit, 4f, NavMesh.AllAreas)) continue;
                if (Physics.CheckBox(hit.position + Vector3.up * 0.8f, new Vector3(1.2f, 0.6f, 1.4f), Quaternion.identity, ~0, QueryTriggerInteraction.Ignore)) continue;
                spot = hit.position;
                break;
            }
            Quaternion facing = Quaternion.LookRotation(Vector3.ProjectOnPlane(spot - centre, Vector3.up).normalized);
            GameObject kart = Object.Instantiate(prefab, spot + Vector3.up * 0.15f, facing);
            kart.name = "Vrenn's Skimmer";
            Parked = kart.GetComponent<KartVehicle>();
            if (Parked != null) Parked.MakeDrivable();
            return Parked;
        }
    }

    /// <summary>Waits for the scene to settle, then parks the kart if it's owned, and again the moment it's bought.</summary>
    public sealed class KartGarageWatcher : MonoBehaviour
    {
        private PlayerInventory pockets;

        private System.Collections.IEnumerator Start()
        {
            yield return null;
            yield return null;
            pockets = PlayerInventory.Current;
            if (pockets != null) pockets.Purchased += OnPurchased;
            if (KartGarage.Owned) KartGarage.Spawn();
        }

        private void OnDestroy()
        {
            if (pockets != null) pockets.Purchased -= OnPurchased;
        }

        private void OnPurchased(Upgrade upgrade)
        {
            if (upgrade == null || upgrade.Id != KartGarage.UpgradeId) return;
            KartGarage.OwnedThisSession = true;
            KartGarage.Spawn();
            SignalLost.Enemies.Desert.MiniBossHud.Message("MO'S GO-KART is parked outside camp", new Color(0.6f, 1f, 0.7f), 3f);
        }
    }

    /// <summary>"Get in the kart" on a kart that isn't part of the tryout (the bought one).</summary>
    public sealed class KartBoarding : MonoBehaviour, IInteractable
    {
        private KartVehicle vehicle;

        private void Awake() => vehicle = GetComponent<KartVehicle>();

        public string Prompt => vehicle != null && vehicle.CanBoard ? "Get on the Skimmer" : "";
        public bool CanInteract(PlayerInteractor player) => vehicle != null && vehicle.CanBoard;
        public bool Interact(PlayerInteractor player) => vehicle != null && vehicle.Board(player.gameObject);
    }
}
