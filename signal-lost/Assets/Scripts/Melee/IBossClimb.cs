using System.Collections.Generic;
using SignalLost.Combat;
using UnityEngine;

namespace SignalLost.Melee
{
    /// <summary>
    /// A boss the player can climb with the knuckles' boss combo (<see cref="BossCombo"/>): the magnet pull carries the
    /// player onto it, each punch hops them round it and higher, and a slam finishes it. The Wasteland mech implements
    /// it itself; every other boss and mini-boss gets a <see cref="BossClimbTarget"/> (12-06: the combo works on all of
    /// them). Implementers register in <see cref="BossClimbs"/> while enabled.
    /// </summary>
    public interface IBossClimb
    {
        /// <summary>The boss's own health (combo hits land here).</summary>
        Health Body { get; }
        /// <summary>The boss's name for the HUD's prompts.</summary>
        string ClimbName { get; }
        /// <summary>Whether a combo can start or go on right now (alive, in the fight, not shielded or mid phase change).</summary>
        bool CanBeClimbed { get; }
        /// <summary>The middle of the boss, for aiming at it and for the combo camera to circle.</summary>
        Vector3 ClimbCentre { get; }
        /// <summary>A mini-boss (12% of its health per combo) rather than a stage boss (8%).</summary>
        bool IsMiniBoss { get; }
        /// <summary>
        /// The health where the current phase ends (0 in the last): a combo never takes the boss past it (Adam, 12-06).
        /// </summary>
        float PhaseFloor { get; }

        /// <summary>
        /// Where the player's feet hang at climb progress <paramref name="t"/> (0 low on the boss, 1 the top) on the side
        /// facing <paramref name="side"/> (a flat world direction out from the boss's middle), and which way is out from
        /// the surface there.
        /// </summary>
        void ClimbPoint(float t, Vector3 side, out Vector3 feet, out Vector3 outward);

        void ComboStarted();
        void ComboHit(int hit, int of);
        /// <summary>The finishing slam landed: the boss should stagger.</summary>
        void ComboSlammed();
        void ComboEnded();
    }

    /// <summary>The climbable bosses alive now (they add themselves while enabled), and the shared climbing maths.</summary>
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

        /// <summary>The climbable boss whose collider is <paramref name="collider"/>, or null (the innermost one, if nested).</summary>
        public static IBossClimb Of(Collider collider)
        {
            if (collider == null) return null;
            IBossClimb best = null;
            int bestDepth = -1;
            foreach (IBossClimb boss in Live)
            {
                if (!(boss is Component c) || c == null || !collider.transform.IsChildOf(c.transform)) continue;
                int depth = Depth(c.transform);
                if (depth <= bestDepth) continue;
                bestDepth = depth;
                best = boss;
            }
            return best;
        }

        private static int Depth(Transform t)
        {
            int depth = 0;
            for (; t.parent != null; t = t.parent) depth++;
            return depth;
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

        /// <summary>
        /// Health of the phase boundary just below <paramref name="health"/>'s current value, from the boss bar's phase
        /// marks (fractions of max health); 0 if it's in its last phase.
        /// </summary>
        public static float FloorFromMarks(Health health, float[] marks)
        {
            if (health == null) return 0f;
            float fraction = health.Normalized, floor = 0f;
            if (marks != null)
                foreach (float mark in marks)
                    if (mark < fraction - 0.001f && mark > floor) floor = mark;
            return floor * health.Max;
        }

        /// <summary>
        /// The shared climb: a point on the surface of whatever is inside <paramref name="bounds"/> at climb height
        /// <paramref name="t"/>, on the side facing <paramref name="side"/>. It casts in from outside toward the middle and
        /// stands off the first collider of <paramref name="root"/> it meets; with none there (a gap between the legs,
        /// or a body without colliders) it uses an oval inside the bounds.
        /// </summary>
        public static void Surface(Transform root, Bounds bounds, float t, Vector3 side, out Vector3 feet, out Vector3 outward)
        {
            side.y = 0f;
            side = side.sqrMagnitude > 0.001f ? side.normalized : Vector3.forward;
            float bottom = bounds.min.y + bounds.size.y * 0.04f;
            float top = bounds.max.y - Mathf.Min(1.6f, bounds.size.y * 0.25f);
            float y = Mathf.Lerp(bottom, Mathf.Max(bottom, top), Mathf.Clamp01(t));
            Vector3 axis = new Vector3(bounds.center.x, y, bounds.center.z);
            float far = Mathf.Max(bounds.extents.x, bounds.extents.z) + 3f;
            // Hands height: the player's arms meet the boss about a metre above their feet.
            Vector3 from = axis + side * far + Vector3.up * 1.1f;
            float best = float.MaxValue;
            Vector3 surface = Vector3.zero;
            if (root != null)
            {
                foreach (RaycastHit hit in Physics.RaycastAll(from, -side, far, ~0, QueryTriggerInteraction.Ignore))
                {
                    if (hit.collider is CharacterController || !hit.collider.transform.IsChildOf(root) || hit.distance >= best) continue;
                    best = hit.distance;
                    surface = hit.point - Vector3.up * 1.1f;
                }
            }
            if (best == float.MaxValue)
            {
                float ex = Mathf.Max(0.3f, bounds.extents.x * 0.85f), ez = Mathf.Max(0.3f, bounds.extents.z * 0.85f);
                float r = 1f / Mathf.Sqrt(side.x * side.x / (ex * ex) + side.z * side.z / (ez * ez));
                surface = axis + side * r;
            }
            feet = surface + side * 0.55f;
            outward = side;
        }

        /// <summary>World bounds of the visible renderers under <paramref name="root"/> (its own position if none).</summary>
        public static Bounds Measure(Transform root, List<Renderer> cache = null)
        {
            Bounds bounds = new Bounds(root.position, Vector3.zero);
            bool any = false;
            IEnumerable<Renderer> renderers = cache != null && cache.Count > 0 ? cache : (IEnumerable<Renderer>)root.GetComponentsInChildren<Renderer>();
            foreach (Renderer r in renderers)
            {
                if (r == null || !r.enabled || !r.gameObject.activeInHierarchy) continue;
                if (!(r is MeshRenderer || r is SkinnedMeshRenderer)) continue;
                if (r.bounds.size.sqrMagnitude > 60f * 60f) continue; // a ground ring or a beam, not the body
                if (!any) { bounds = r.bounds; any = true; }
                else bounds.Encapsulate(r.bounds);
            }
            return bounds;
        }
    }
}
