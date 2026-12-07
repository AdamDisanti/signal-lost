using UnityEngine;
using UnityEngine.AI;

namespace SignalLost.Mudlands
{
    // Save and load (12-07): the save-only part of Destructible. The rest is in Mudlands/Driving/Destructible.cs.
    public sealed partial class Destructible
    {
        /// <summary>
        /// Loading a save: it was already smashed. It goes without the crash, the debris or a blast (a barrel's
        /// explosion would hurt whatever stands there now), but still raises <see cref="Broken"/>, so what it holds up
        /// follows as in play: the flood drains when the dam is gone, a lantern goes out with its pole, the moonshiners
        /// come up when their road is broken into.
        /// </summary>
        public void RestoreBroken()
        {
            if (broken) return;
            broken = true;
            if (health == null) health = GetComponent<SignalLost.Combat.Health>();
            if (health != null && !health.IsDead) health.Invulnerable = true;
            foreach (Collider part in GetComponentsInChildren<Collider>()) part.enabled = false;
            var obstacle = GetComponent<NavMeshObstacle>();
            if (obstacle != null) obstacle.enabled = false;
            foreach (Renderer part in GetComponentsInChildren<Renderer>()) part.enabled = false;
            Broken?.Invoke(this);
            AnyBroken?.Invoke(this);
        }
    }
}
