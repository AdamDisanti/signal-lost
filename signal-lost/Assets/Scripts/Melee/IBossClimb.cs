using System.Collections.Generic;
using SignalLost.Combat;
using UnityEngine;

namespace SignalLost.Melee
{
    /// <summary>
    /// A boss the player can climb with the knuckles' boss combo (<see cref="BossCombo"/>): the magnet pull carries the
    /// player onto it, each punch climbs higher, and a slam finishes it. The Wasteland mech is the first; anything big
    /// can opt in by implementing this on a component and registering in <see cref="BossClimbs"/>.
    /// </summary>
    public interface IBossClimb
    {
        /// <summary>The boss's own health (combo hits land here).</summary>
        Health Body { get; }
        /// <summary>The boss's name for the HUD's prompts.</summary>
        string ClimbName { get; }
        /// <summary>Whether a combo can start or go on right now (not shielded, airborne, dormant or beaten).</summary>
        bool CanBeClimbed { get; }
        /// <summary>The middle of the boss, for aiming at it.</summary>
        Vector3 ClimbCentre { get; }

        /// <summary>
        /// Where the player's feet hang at climb progress <paramref name="t"/> (0 the start, low on the boss; 1 the top),
        /// and which way is out from the boss's surface there (toward the player).
        /// </summary>
        void ClimbPoint(float t, out Vector3 feet, out Vector3 outward);

        void ComboStarted();
        void ComboHit(int hit, int of);
        /// <summary>The finishing slam landed: the boss should stagger.</summary>
        void ComboSlammed();
        void ComboEnded();
    }

    /// <summary>The climbable bosses alive now (they add themselves while enabled).</summary>
    public static class BossClimbs
    {
        public static readonly List<IBossClimb> Live = new List<IBossClimb>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Live.Clear();

        public static void Add(IBossClimb boss)
        {
            if (!Live.Contains(boss)) Live.Add(boss);
        }

        public static void Remove(IBossClimb boss) => Live.Remove(boss);

        /// <summary>The climbable boss whose collider is <paramref name="collider"/>, or null.</summary>
        public static IBossClimb Of(Collider collider)
        {
            if (collider == null) return null;
            foreach (IBossClimb boss in Live)
                if (boss is Component c && c != null && collider.transform.IsChildOf(c.transform)) return boss;
            return null;
        }

        /// <summary>The nearest climbable boss within <paramref name="range"/> of <paramref name="point"/>, or null.</summary>
        public static IBossClimb Nearest(Vector3 point, float range)
        {
            IBossClimb best = null;
            float bestDistance = range;
            foreach (IBossClimb boss in Live)
            {
                if (boss is Component c && c == null) continue;
                float d = Vector3.Distance(point, boss.ClimbCentre);
                if (d > bestDistance) continue;
                bestDistance = d;
                best = boss;
            }
            return best;
        }
    }
}
