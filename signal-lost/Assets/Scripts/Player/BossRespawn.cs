using UnityEngine;
using UnityEngine.AI;

namespace SignalLost.Player
{
    /// <summary>
    /// Dying in a boss fight brings the player back just outside that boss's arena, not at camp (Adam, 12-07), so they
    /// don't have to walk all the way back. The boss still resets to full health as before; walk back in to retry.
    /// Bosses call <see cref="Near"/> when the player dies fighting them; the next respawn uses that spot once.
    /// </summary>
    public static class BossRespawn
    {
        private static bool pending;
        private static Vector3 position;
        private static Quaternion rotation;

        /// <summary>A spot is waiting for the next respawn (tests).</summary>
        public static bool Pending => pending;

        /// <summary>Where the last boss respawn put the player (tests).</summary>
        public static Vector3 LastSpot { get; private set; }

        /// <summary>The spots tried and turned down by the last <see cref="Near"/> (tests).</summary>
        public static string LastReport { get; private set; } = "";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => pending = false;

        // A spot belongs to the level it was set in.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Hook() => UnityEngine.SceneManagement.SceneManager.sceneLoaded += (_, _) => pending = false;

        /// <summary>
        /// Sets the next respawn to just outside an arena of <paramref name="radius"/> round <paramref name="centre"/>,
        /// on the side the player died on (<paramref name="died"/>), facing the arena. Tries round the ring for walkable
        /// ground at about the arena's own height (not a level below), and accepts a spot only if
        /// <paramref name="allowed"/> says so (null: any).
        /// </summary>
        public static void Near(Vector3 centre, float radius, Vector3 died, System.Func<Vector3, bool> allowed = null)
        {
            Vector3 away = died - centre;
            away.y = 0f;
            if (away.sqrMagnitude < 0.01f) away = Vector3.forward;
            away.Normalize();
            var why = new System.Text.StringBuilder();
            // Just outside first, then a little further, all the way round; at worst just inside the edge.
            foreach (float distance in new[] { radius + 4f, radius + 8f, radius + 14f, radius + 22f, radius + 32f, radius - 2f })
                for (int i = 0; i < 24; i++)
                {
                    // 0, +15, -15, +30, -30 ... degrees round from the side they died on.
                    float angle = (i + 1) / 2 * 15f * (i % 2 == 0 ? 1f : -1f);
                    Vector3 want = centre + Quaternion.Euler(0f, angle, 0f) * away * distance;
                    if (!Ground(want, centre.y, out Vector3 spot)) { why.Append($"{distance:0}m {angle:0}: no ground; "); continue; }
                    if (allowed != null && !allowed(spot)) { why.Append($"{distance:0}m {angle:0}: not allowed; "); continue; }
                    Vector3 face = centre - spot;
                    face.y = 0f;
                    Set(spot, Quaternion.LookRotation(face.sqrMagnitude > 0.01f ? face : Vector3.forward));
                    LastReport = why.ToString();
                    return;
                }
            LastReport = "no spot: " + why;
        }

        /// <summary>Sets the next respawn to exactly this spot.</summary>
        public static void Set(Vector3 at, Quaternion facing)
        {
            pending = true;
            position = at;
            rotation = facing;
        }

        /// <summary>Takes the waiting spot, if any (PlayerLife, at the respawn).</summary>
        public static bool Take(out Vector3 at, out Quaternion facing)
        {
            at = position;
            facing = rotation;
            if (!pending) return false;
            pending = false;
            LastSpot = at;
            return true;
        }

        public static void Clear() => pending = false;

        private static bool Ground(Vector3 want, float height, out Vector3 spot)
        {
            spot = want;
            if (NavMesh.SamplePosition(new Vector3(want.x, height, want.z), out NavMeshHit hit, 6f, NavMesh.AllAreas) &&
                Mathf.Abs(hit.position.y - height) < 5f && Flat(hit.position - want).magnitude < 4f)
            {
                spot = hit.position + Vector3.up * 0.1f;
                return true;
            }
            // No NavMesh here (some test scenes): the ground under it, at about the arena's height.
            if (Physics.Raycast(new Vector3(want.x, height + 6f, want.z), Vector3.down, out RaycastHit ground, 14f, ~0, QueryTriggerInteraction.Ignore) &&
                ground.normal.y > 0.6f && ground.collider.GetComponentInParent<CharacterController>() == null)
            {
                spot = ground.point + Vector3.up * 0.1f;
                return true;
            }
            return false;
        }

        private static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);
    }
}
