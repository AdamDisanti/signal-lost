using System;
using System.Collections.Generic;
using SignalLost.Combat;
using SignalLost.Player;
using UnityEngine;
using UnityEngine.AI;
using Random = UnityEngine.Random;

namespace SignalLost.Enemies.Desert
{
    /// <summary>
    /// The fight before a boss (12-06, Lawson: "significant combat encounters before facing both of the bosses";
    /// docs/desert-boss-rework.md). Armed by the story when the boss's hunt begins: the boss is held back (hidden, or
    /// circling overhead), and once the player walks into the arena a set of waves comes at them, one after another.
    /// Clearing the last wave releases the boss. If the player leaves (or dies and respawns elsewhere) the waves
    /// scatter and it starts again next time.
    ///
    /// Put it at the arena's middle, which needs a NavMesh. It can also throw a small skirmish at a point (a leak sealed
    /// at the sump draws a few fodder), whether or not it is armed.
    /// </summary>
    public sealed class BossGauntlet : MonoBehaviour
    {
        [Serializable]
        public sealed class Group
        {
            public GameObject prefab;
            [Min(1)] public int count = 1;
        }

        [Serializable]
        public sealed class Wave
        {
            public Group[] groups = Array.Empty<Group>();
            [Tooltip("Seconds after the wave before it before this one comes.")]
            [Min(0f)] public float delay = 3f;
            [Tooltip("Shown when the wave comes, under the wave count.")]
            public string line = "";
        }

        private enum State { Idle, Armed, Running, Cleared }

        [SerializeField] private DesertMiniBoss boss;
        [Tooltip("Keep the boss switched off until the waves are done (Pitchclaw). Otherwise it is held: Briarwing circles overhead.")]
        [SerializeField] private bool hideBoss = true;
        [SerializeField] private Wave[] waves = Array.Empty<Wave>();
        [SerializeField] private Group[] skirmish = Array.Empty<Group>();
        [SerializeField, Min(1f)] private float startRadius = 24f;
        [SerializeField, Min(1f)] private float giveUpRadius = 60f;
        [SerializeField, Min(0f)] private float spawnRadiusMin = 10f;
        [SerializeField, Min(0.5f)] private float spawnRadiusMax = 20f;
        [SerializeField, Min(0f)] private float minPlayerDistance = 7f;
        [SerializeField] private string title = "Gauntlet";
        [Tooltip("The objective while armed, before the first wave.")]
        [TextArea] [SerializeField] private string approachObjective = "";
        [Tooltip("Shown when the last wave falls and the boss comes.")]
        [SerializeField] private string releaseLine = "";
        [SerializeField] private Color colour = new Color(0.5f, 0.95f, 1f);

        private readonly List<GameObject> alive = new List<GameObject>();
        private State state;
        private int wave = -1;
        private float nextWaveAt = -1f, awaySince = -1f;
        private Transform player, view;
        private CombatZone zone;

        public bool Cleared => state == State.Cleared;
        public bool Running => state == State.Running;
        public bool Armed => state == State.Armed || state == State.Running;
        public bool HidesBoss => hideBoss;
        public DesertMiniBoss Boss => boss;
        public int WaveCount => waves.Length;
        public int AliveCount => alive.Count;

        /// <summary>The objective line for the quest panel.</summary>
        public string Objective => state == State.Running
            ? $"{title}: wave {Mathf.Clamp(wave + 1, 1, waves.Length)} / {waves.Length}\nEnemies left: {alive.Count}"
            : approachObjective;

        /// <summary>The waves are done: the boss is released (the story takes it from here).</summary>
        public event Action<BossGauntlet> Released;
        /// <summary>A wave came, an enemy fell, or it reset: the objective may have changed.</summary>
        public event Action<BossGauntlet> Changed;

        /// <summary>Holds the boss and waits for the player.</summary>
        public void Arm()
        {
            if (state == State.Cleared || waves.Length == 0)
            {
                Release();
                return;
            }
            if (state == State.Running) return;
            state = State.Armed;
            wave = -1;
            Hold(true);
            Changed?.Invoke(this);
        }

        /// <summary>A few fodder near a point (a sealed leak, a broken nest), drawn by the noise.</summary>
        public void Skirmish(Vector3 near)
        {
            FindPlayer();
            foreach (Group group in skirmish) Spawn(group, near, 5f, 12f);
        }

        /// <summary>Testing: skips the waves and releases the boss.</summary>
        public void ClearForTests()
        {
            ClearEnemies();
            state = State.Armed;
            Release();
        }

        private void Hold(bool on)
        {
            if (boss == null) return;
            if (hideBoss)
            {
                if (on && boss.gameObject.activeSelf) boss.gameObject.SetActive(false);
                return;
            }
            if (on && !boss.gameObject.activeSelf) boss.gameObject.SetActive(true);
            if (boss.gameObject.activeSelf) boss.Held = on;
        }

        private void Release()
        {
            if (state == State.Cleared) return;
            state = State.Cleared;
            if (boss != null && !hideBoss && boss.gameObject.activeSelf) boss.Held = false;
            if (!string.IsNullOrEmpty(releaseLine)) MiniBossHud.Message(releaseLine, colour, 3.5f);
            Released?.Invoke(this);
            Changed?.Invoke(this);
        }

        private void FindPlayer()
        {
            if (player != null) return;
            var controller = FindAnyObjectByType<FirstPersonController>();
            if (controller == null) return;
            player = controller.transform;
            Camera camera = controller.GetComponentInChildren<Camera>();
            view = camera != null ? camera.transform : player;
        }

        private void Update()
        {
            if (state != State.Armed && state != State.Running) return;
            FindPlayer();
            if (player == null) return;
            int before = alive.Count;
            alive.RemoveAll(item => item == null);
            float distance = Flat(player.position - transform.position);

            if (state == State.Armed)
            {
                if (distance > startRadius) return;
                state = State.Running;
                wave = -1;
                nextWaveAt = Time.time + 0.8f;
                MiniBossHud.Message(title.ToUpperInvariant(), colour, 3f, "Hold out. Clear every wave.");
                Changed?.Invoke(this);
                return;
            }

            // Running: the player walked off (or died and woke up at camp): the waves scatter.
            if (distance > giveUpRadius)
            {
                if (awaySince < 0f) awaySince = Time.time;
                if (Time.time - awaySince > 3f) Scatter();
                return;
            }
            awaySince = -1f;
            if (before != alive.Count) Changed?.Invoke(this);

            if (alive.Count > 0) return;
            if (nextWaveAt < 0f)
            {
                if (wave + 1 >= waves.Length)
                {
                    Release();
                    return;
                }
                nextWaveAt = Time.time + waves[wave + 1].delay;
                if (wave >= 0) MiniBossHud.Message($"WAVE {wave + 1} CLEARED", colour, 2f);
            }
            if (Time.time < nextWaveAt) return;
            nextWaveAt = -1f;
            wave++;
            Wave next = waves[wave];
            foreach (Group group in next.groups) Spawn(group, transform.position, spawnRadiusMin, spawnRadiusMax);
            MiniBossHud.Message($"WAVE {wave + 1} / {waves.Length}", colour, 2.5f, string.IsNullOrEmpty(next.line) ? null : next.line);
            Changed?.Invoke(this);
        }

        private void Scatter()
        {
            awaySince = -1f;
            ClearEnemies();
            state = State.Armed;
            wave = -1;
            nextWaveAt = -1f;
            MiniBossHud.Message("The waves scatter. Come back when you're ready.", new Color(1f, 0.75f, 0.5f), 3f);
            Changed?.Invoke(this);
        }

        private void ClearEnemies()
        {
            foreach (GameObject item in alive)
                if (item != null) Destroy(item);
            alive.Clear();
        }

        private void Spawn(Group group, Vector3 around, float min, float max)
        {
            if (group == null || group.prefab == null || player == null) return;
            if (!TryFindSpawnPoint(around, min, max, out Vector3 centre)) return;
            for (int i = 0; i < group.count; i++)
            {
                Vector3 point = centre;
                if (i > 0)
                {
                    Vector2 jitter = Random.insideUnitCircle * 2f;
                    if (NavMesh.SamplePosition(centre + new Vector3(jitter.x, 0f, jitter.y), out NavMeshHit near, 1.5f, NavMesh.AllAreas) &&
                        SpawnSafety.IsSafe(near.position))
                        point = near.position;
                }
                Vector3 toPlayer = player.position - point;
                toPlayer.y = 0f;
                GameObject spawned = Instantiate(group.prefab, point, toPlayer.sqrMagnitude > 0.01f ? Quaternion.LookRotation(toPlayer) : Quaternion.identity, transform);
                spawned.name = group.prefab.name;
                foreach (ITerritorial enemy in spawned.GetComponentsInChildren<ITerritorial>()) enemy.Territory.Zone = Zone;
                SignalLost.Effects.ParticleBurst.Spawn(SignalLost.Effects.ParticleBurst.Kind.Sand, point + Vector3.up * 0.5f, Vector3.up, 12, 1.2f, 4f, 60f);
                alive.Add(spawned);
                var health = spawned.GetComponent<Health>();
                if (health != null) health.Died += OnEnemyDied;
            }
        }

        private CombatZone Zone
        {
            get
            {
                if (zone != null) return zone;
                zone = GetComponent<CombatZone>();
                if (zone == null) zone = gameObject.AddComponent<CombatZone>();
                zone.Radius = giveUpRadius * 0.5f;
                return zone;
            }
        }

        private void OnEnemyDied(Health health)
        {
            health.Died -= OnEnemyDied;
            alive.Remove(health.gameObject);
            // Desert fodder removes its own body; other enemies only hide theirs.
            if (health.GetComponent<DesertFodder>() == null) Destroy(health.gameObject, 6f);
            Changed?.Invoke(this);
        }

        // A NavMesh point on a ring round a centre, away from the player and preferably out of their view.
        private bool TryFindSpawnPoint(Vector3 around, float min, float max, out Vector3 point)
        {
            point = around;
            bool found = false;
            float best = float.NegativeInfinity;
            for (int attempt = 0; attempt < 12; attempt++)
            {
                float angle = Random.value * Mathf.PI * 2f;
                Vector3 candidate = around + new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * Random.Range(min, max);
                if (!NavMesh.SamplePosition(candidate, out NavMeshHit hit, 3f, NavMesh.AllAreas)) continue;
                if (Flat(hit.position - player.position) < minPlayerDistance) continue;
                if (!SpawnSafety.IsSafe(hit.position)) continue;
                float score = Random.value * 0.3f;
                if (view != null)
                {
                    Vector3 to = hit.position - view.position;
                    to.y = 0f;
                    Vector3 forward = view.forward;
                    forward.y = 0f;
                    if (to.sqrMagnitude > 0.01f && forward.sqrMagnitude > 0.01f) score -= Vector3.Dot(forward.normalized, to.normalized) * 0.6f;
                }
                if (score > best)
                {
                    best = score;
                    point = hit.position;
                    found = true;
                }
            }
            return found;
        }

        private static float Flat(Vector3 v)
        {
            v.y = 0f;
            return v.magnitude;
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(0.5f, 0.95f, 1f, 0.7f);
            Vector3 previous = transform.position + Vector3.right * startRadius;
            for (int i = 1; i <= 40; i++)
            {
                float a = i * Mathf.PI * 2f / 40f;
                Vector3 next = transform.position + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * startRadius;
                Gizmos.DrawLine(previous, next);
                previous = next;
            }
        }
    }
}
