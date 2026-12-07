using SignalLost.Combat;
using SignalLost.Enemies.Desert;
using UnityEngine;

namespace SignalLost.Enemies
{
    /// <summary>
    /// Is anything fighting the player right now? Used to block saving in combat (10-24; every island 12-07). An enemy
    /// counts while it is alive and the player is inside its fight radius (<see cref="Territory"/>: every fodder creature
    /// on every island, the crabs and the frogs), and a boss counts while engaged (any boss with a health bar up, the
    /// Core Worm, the final fight). Enemies switched off (the friendly merchant, cousins waiting for their quest, bosses
    /// not yet out) never count. It looks through the scene, so call it now and then (a save, a check every half
    /// second), not every frame.
    /// </summary>
    public static class CombatCheck
    {
        public static bool EnemyEngaging(Vector3 player)
        {
            if (MiniBossHud.AnyEngaged || SignalLost.Finale.FinaleEncounter.Fighting) return true;
            foreach (MonoBehaviour behaviour in Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None))
            {
                if (behaviour == null || !behaviour.isActiveAndEnabled) continue;
                if (behaviour is Coreworm worm && worm.Fighting) return true;
                if (behaviour is DesertMiniBoss boss && boss.Engaged && !boss.IsDead) return true;
                var territorial = behaviour as ITerritorial;
                if (territorial == null) continue;
                if (behaviour.TryGetComponent(out Health health) && health.IsDead) continue;
                if (territorial.Territory != null && territorial.Territory.Contains(player)) return true;
            }
            return false;
        }
    }
}
