using System.Collections.Generic;
using System.Linq;
using SignalLost.Enemies.Desert;
using SignalLost.Inventory;
using SignalLost.UI;
using UnityEngine;

namespace SignalLost.Progression
{
    /// <summary>
    /// Trophies go on their stands whenever the player likes (Adam's playtest, 12-07): picking one up is enough for the
    /// story to carry on. The first time the player is back at camp with one in the pockets, Cavendish reminds them to
    /// put it on the rack, and the boat won't sail while any is still carried (<see cref="SignalLost.World.DockBoat"/>).
    /// Made on the first scene load; it does nothing where there are no stands.
    /// </summary>
    public sealed class TrophyReminder : MonoBehaviour
    {
        /// <summary>How close to a stand counts as "back at camp".</summary>
        public const float CampRadius = 18f;

        private static TrophyReminder instance;
        private static readonly HashSet<string> reminded = new HashSet<string>();
        private TrophyStand[] stands = new TrophyStand[0];
        private float nextLook, nextCheck;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Boot()
        {
            if (instance != null) return;
            var holder = new GameObject("Trophy Reminder");
            DontDestroyOnLoad(holder);
            instance = holder.AddComponent<TrophyReminder>();
        }

        /// <summary>The trophies in the pockets that are not on a stand yet.</summary>
        public static List<Trophy> Unplaced(PlayerInventory pockets) =>
            pockets == null ? new List<Trophy>() :
                pockets.KeyItems.Select(Trophy.Find).Where(t => t != null && !CampSave.IsPlaced(t.Id)).ToList();

        /// <summary>"the Kart Wheel and the Witch Ember".</summary>
        public static string Names(IList<Trophy> trophies)
        {
            var names = trophies.Select(t => "the " + t.Name).ToList();
            return names.Count <= 1 ? names.FirstOrDefault() ?? "" : string.Join(", ", names.Take(names.Count - 1)) + " and " + names[names.Count - 1];
        }

        /// <summary>Whether the reminder for this trophy has been given (tests).</summary>
        public static bool Reminded(string trophyId) => reminded.Contains(trophyId);

        private void Update()
        {
            if (Time.unscaledTime >= nextLook)
            {
                nextLook = Time.unscaledTime + 2f;
                stands = FindObjectsByType<TrophyStand>(FindObjectsInactive.Exclude);
            }
            if (stands.Length == 0 || Time.unscaledTime < nextCheck) return;
            nextCheck = Time.unscaledTime + 0.4f;
            PlayerInventory pockets = PlayerInventory.Current;
            if (pockets == null) return;
            List<Trophy> carried = Unplaced(pockets);
            if (carried.Count == 0 || carried.All(t => reminded.Contains(t.Id))) return;
            Vector3 at = pockets.transform.position;
            if (!stands.Any(s => s != null && (s.transform.position - at).sqrMagnitude < CampRadius * CampRadius)) return;
            foreach (Trophy trophy in carried) reminded.Add(trophy.Id);
            string what = Names(carried);
            DialogueUi.Instance.Subtitle("Cavendish", $"Welcome back! Put {what} on the trophy rack while you're here. Pride of place.", 5f);
            MiniBossHud.Message("Place your trophies on the rack", new Color(1f, 0.85f, 0.35f), 3.5f,
                "Walk up to an empty stand and press " + SignalLost.Core.KeyBindings.Hint("interact"));
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => reminded.Clear();

        private void OnDestroy()
        {
            if (instance == this) instance = null;
        }
    }
}
