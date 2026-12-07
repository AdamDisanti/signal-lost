using System;
using System.Collections;
using System.Collections.Generic;
using SignalLost.Audio;
using SignalLost.Combat;
using SignalLost.Effects;
using SignalLost.Enemies;
using SignalLost.Player;
using SignalLost.UI;
using UnityEngine;
using UnityEngine.AI;
using Random = UnityEngine.Random;

namespace SignalLost.Story
{
    /// <summary>
    /// "The Main Event" (docs/desert-revamp.md, Act 2): Marshal Mo clears the Dustbowl Speedway's circuit, from the go-kart.
    /// Once armed, it waits for the player to come onto the track in the kart (<see cref="CanRun"/>); the start lights count
    /// it in (three reds, then all green) and the pests pour out.
    /// 12-05 (Lawson: spawns "too far apart", "the encounter feels empty"; "don't have it be wave based"): no waves. It is
    /// a kill count: kill <see cref="KillTarget"/> of them. Enemies come out in packs, close round the track ahead of the
    /// kart (and now and then behind or beside it), topped up all the time to the current tier's crowd size. Every so many
    /// kills a new tier starts (<see cref="tiers"/>): Mo announces it and different, nastier kinds join in, more at once.
    /// Stragglers left far behind are cleared away (not counted) so the fight stays round the kart. Dying, a wrecked kart
    /// or leaving the track calls it off: the enemies go and the count drops back to the start of the tier it was in.
    /// Done, the lights go red and stay red (<see cref="RedLights"/>): the story brings Cindermaw on.
    /// </summary>
    public sealed partial class TrackWaves : MonoBehaviour
    {
        [Serializable]
        public sealed class Group
        {
            public GameObject prefab;
            [Tooltip("How often this kind is picked, against the tier's others.")]
            [Min(0.01f)] public float weight = 1f;
        }

        [Serializable]
        public sealed class Tier
        {
            public string announcement = "";
            [Tooltip("The kill count this tier starts at.")]
            [Min(0)] public int fromKills;
            [Tooltip("How many may be out at once.")]
            [Min(1)] public int maxAlive = 12;
            [Tooltip("Enemies per pack.")]
            public Vector2Int packSize = new Vector2Int(3, 5);
            [Tooltip("Seconds between packs (while there's room).")]
            [Min(0.1f)] public float packEvery = 1.5f;
            public Group[] groups = Array.Empty<Group>();
        }

        [SerializeField] private Tier[] tiers = Array.Empty<Tier>();
        [SerializeField, Min(1)] private int killTarget = 80;
        [Tooltip("The start lights' three lamps, left to right.")]
        [SerializeField] private Renderer[] lamps = Array.Empty<Renderer>();
        [Tooltip("The circuit's centreline (closed), on the ground.")]
        [SerializeField] private Vector3[] line = Array.Empty<Vector3>();
        [SerializeField, Min(1f)] private float halfWidth = 8f;
        [Serializable]
        public sealed class PathLine
        {
            public Vector3[] points = Array.Empty<Vector3>();
        }
        [Tooltip("The paths through the infield (12-05): open centrelines that count as track too.")]
        [SerializeField] private PathLine[] paths = Array.Empty<PathLine>();
        [SerializeField, Min(1f)] private float pathHalfWidth = 5f;
        [Tooltip("Farther than this from the track (metres past its edge) calls the event off.")]
        [SerializeField, Min(5f)] private float abandonPast = 45f;
        [Tooltip("Packs come out this many metres along the track from the kart (min, max).")]
        [SerializeField] private Vector2 spawnAhead = new Vector2(16f, 42f);
        [Tooltip("Enemies farther than this from the kart are cleared away (not counted).")]
        [SerializeField, Min(20f)] private float straggleRange = 75f;
        [SerializeField] private string announcer = "Vrenn";
        [Tooltip("Chase speed for the enemies (the kart is quick).")]
        [SerializeField, Min(0.5f)] private float fodderSpeed = 1.4f;

        public bool Armed { get; private set; }
        public bool Running { get; private set; }
        public bool Finished { get; private set; }
        public int Kills { get; private set; }
        public int KillTarget => killTarget;
        /// <summary>The tier the kill count is in (0-based).</summary>
        public int TierIndex { get; private set; }
        public int TierCount => tiers.Length;
        public int AliveCount { get { Prune(); return alive.Count; } }
        public int MaxAlive => tiers.Length > 0 ? tiers[TierIndex].maxAlive : 0;
        /// <summary>The lights went green: the count is on.</summary>
        public event Action Started;
        /// <summary>A new tier (its index) started: new kinds join in.</summary>
        public event Action<int> TierReached;
        public event Action<int> KillsChanged;
        public event Action AllCleared;
        public event Action CalledOff;
        /// <summary>The player came onto the track but <see cref="CanRun"/> said no (on foot): once each time.</summary>
        public event Action NeedsKart;
        /// <summary>Whether it may start (set by the story: the player is in the kart). Null: always.</summary>
        public Func<bool> CanRun { get; set; }
        private bool toldNeedsKart;

        private readonly List<GameObject> alive = new List<GameObject>();
        private Transform player;
        private Health playerHealth;
        private CombatZone zone;
        private Coroutine running;
        private bool counting;
        private float nextPack;
        private static readonly Color Off = new Color(0.12f, 0.05f, 0.05f), Red = new Color(0.9f, 0.04f, 0.02f), Green = new Color(0.1f, 0.9f, 0.15f);

        private void Start()
        {
            var controller = FindAnyObjectByType<FirstPersonController>();
            if (controller != null)
            {
                player = controller.transform;
                playerHealth = controller.GetComponentInParent<Health>();
                if (playerHealth != null) playerHealth.Died += OnPlayerDied;
            }
            zone = GetComponent<CombatZone>();
            if (zone == null)
            {
                zone = gameObject.AddComponent<CombatZone>();
                zone.Radius = 95f;
            }
            Lights(Off, Off, Off);
        }

        private void OnDestroy()
        {
            if (playerHealth != null) playerHealth.Died -= OnPlayerDied;
        }

        /// <summary>Starts waiting for the player to come onto the track.</summary>
        public void Arm()
        {
            if (Finished) return;
            Armed = true;
        }

        /// <summary>When it's done: all three lights red, flashing.</summary>
        public void RedLights() => StartCoroutine(Flash());

        private void Update()
        {
            if (!Armed || Finished || player == null) return;
            float off = PastEdge(player.position);
            if (!Running)
            {
                bool onTrack = off <= 1f && (playerHealth == null || !playerHealth.IsDead);
                if (onTrack && (CanRun == null || CanRun())) { toldNeedsKart = false; running = StartCoroutine(Run()); }
                else if (onTrack && !toldNeedsKart) { toldNeedsKart = true; NeedsKart?.Invoke(); }
                else if (!onTrack) toldNeedsKart = false;
                return;
            }
            if (off > abandonPast) { CallOff("Oi! Where are you going? Come back when you're ready to race!"); return; }
            if (!counting) return;

            Prune();
            if (Kills >= killTarget) { Finish(); return; }
            Tier tier = tiers[TierIndex];
            if (alive.Count < tier.maxAlive && Time.time >= nextPack)
            {
                nextPack = Time.time + tier.packEvery * (alive.Count < tier.maxAlive / 2 ? 0.5f : 1f); // quicker when it's thin
                StartCoroutine(SpawnPack(tier, Mathf.Min(Random.Range(tier.packSize.x, tier.packSize.y + 1), tier.maxAlive - alive.Count)));
            }
        }

        // Counts the dead, clears away stragglers and anything destroyed.
        private void Prune()
        {
            for (int i = alive.Count - 1; i >= 0; i--)
            {
                GameObject enemy = alive[i];
                if (enemy == null) { alive.RemoveAt(i); continue; }
                if (IsDead(enemy))
                {
                    alive.RemoveAt(i);
                    if (counting) AddKill();
                    continue;
                }
                if (counting && player != null && (enemy.transform.position - player.position).sqrMagnitude > straggleRange * straggleRange)
                {
                    alive.RemoveAt(i);
                    ParticleBurst.Spawn(ParticleBurst.Kind.Sand, enemy.transform.position + Vector3.up * 0.5f, Vector3.up, 10, 0.8f, 3f, 60f);
                    Destroy(enemy);
                }
            }
        }

        private void AddKill()
        {
            Kills++;
            KillsChanged?.Invoke(Kills);
            while (TierIndex + 1 < tiers.Length && Kills >= tiers[TierIndex + 1].fromKills)
            {
                TierIndex++;
                Say(tiers[TierIndex].announcement);
                MiniBossHudMessage($"{Kills} DOWN! {tiers[TierIndex].announcement.ToUpperInvariant()}", new Color(1f, 0.8f, 0.4f));
                Sfx.Play("kart_horn", 0.8f, 0.9f);
                nextPack = 0f;
                TierReached?.Invoke(TierIndex);
            }
        }

        /// <summary>Metres from the track's centreline (flat), with the nearest sample's index.</summary>
        public float TrackDistance(Vector3 point, out int index)
        {
            index = 0;
            if (line.Length < 2) return Vector3.Distance(Flat(point), Flat(transform.position));
            float best = float.MaxValue;
            for (int i = 0; i < line.Length; i++)
            {
                Vector3 a = Flat(line[i]), b = Flat(line[(i + 1) % line.Length]), ab = b - a;
                float t = Mathf.Clamp01(Vector3.Dot(Flat(point) - a, ab) / Mathf.Max(1e-6f, ab.sqrMagnitude));
                float d = (Flat(point) - (a + ab * t)).sqrMagnitude;
                if (d < best) { best = d; index = i; }
            }
            return Mathf.Sqrt(best);
        }

        public bool OnTrack(Vector3 point) => PastEdge(point) <= 1f;

        /// <summary>Metres past the edge of the circuit or an infield path, whichever is nearer (negative: on it).</summary>
        public float PastEdge(Vector3 point)
        {
            float off = TrackDistance(point, out _) - halfWidth;
            foreach (PathLine path in paths) off = Mathf.Min(off, PathDistance(path.points, point, out _) - pathHalfWidth);
            return off;
        }

        public int PathCount => paths.Length;
        public IReadOnlyList<Vector3> PathPoints(int index) => paths[index].points;

        private static float PathDistance(Vector3[] points, Vector3 point, out int index)
        {
            index = 0;
            float best = float.MaxValue;
            for (int i = 0; i < points.Length - 1; i++)
            {
                Vector3 a = Flat(points[i]), ab = Flat(points[i + 1]) - a;
                float t = Mathf.Clamp01(Vector3.Dot(Flat(point) - a, ab) / Mathf.Max(1e-6f, ab.sqrMagnitude));
                float d = (Flat(point) - (a + ab * t)).sqrMagnitude;
                if (d < best) { best = d; index = i; }
            }
            return Mathf.Sqrt(best);
        }
        public float HalfWidth => halfWidth;
        public IReadOnlyList<Vector3> Line => line;

        private static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);

        /// <summary>The kart was wrecked: it's called off; it reruns when the player is back on in a kart.</summary>
        public void CallOffWrecked()
        {
            if (Running) CallOff("Skimmer down! Get her patched up and we'll pick up where you left off.");
        }

        private IEnumerator Run()
        {
            Running = true;
            counting = false;
            TierIndex = TierFor(Kills);
            Say(Kills == 0 ? $"Clear the ruins! {killTarget} of 'em, and keep that Skimmer moving! {tiers[TierIndex].announcement}"
                : $"Back at it! {Kills} down, {killTarget - Kills} to go!");
            Lights(Off, Off, Off);
            yield return new WaitForSeconds(1.2f);
            for (int i = 0; i < 3; i++)
            {
                Lights(i >= 0 ? Red : Off, i >= 1 ? Red : Off, i >= 2 ? Red : Off);
                Sfx.Play("scanner_ping", 0.8f, 0.8f);
                yield return new WaitForSeconds(0.8f);
            }
            Lights(Green, Green, Green);
            Sfx.Play("kart_horn", 0.9f, 1.1f);
            MiniBossHudMessage($"GO! KILL {killTarget - Kills}!", new Color(0.6f, 1f, 0.6f));
            counting = true;
            nextPack = 0f;
            running = null;
            Started?.Invoke();
            // Two packs at once to open with: the track's busy from the start.
            StartCoroutine(SpawnPack(tiers[TierIndex], tiers[TierIndex].packSize.y));
            StartCoroutine(SpawnPack(tiers[TierIndex], tiers[TierIndex].packSize.x));
        }

        private int TierFor(int kills)
        {
            int index = 0;
            for (int i = 0; i < tiers.Length; i++) if (kills >= tiers[i].fromKills) index = i;
            return index;
        }

        private void Finish()
        {
            counting = false;
            Running = false;
            Armed = false;
            Finished = true;
            // The rest scatter: Mo's had enough.
            foreach (GameObject enemy in alive)
            {
                if (enemy == null) continue;
                ParticleBurst.Spawn(ParticleBurst.Kind.Sand, enemy.transform.position + Vector3.up * 0.5f, Vector3.up, 12, 0.8f, 3f, 60f);
                Destroy(enemy);
            }
            alive.Clear();
            Say($"{killTarget}! That's the lot! Ruins are clear!");
            AllCleared?.Invoke();
        }

        // A pack round one spot on the track ahead of the kart (or behind, or level with it now and then).
        private IEnumerator SpawnPack(Tier tier, int count)
        {
            if (count <= 0 || !TryPackCentre(out Vector3[] on, out bool closed, out int index)) yield break;
            for (int n = 0; n < count && counting && alive.Count < tier.maxAlive; n++)
            {
                GameObject prefab = Pick(tier);
                if (prefab == null || !TrySpawnNear(on, closed, index, out Vector3 at)) continue;
                Vector3 look = player != null ? player.position - at : -transform.forward;
                look.y = 0f;
                GameObject spawned = Instantiate(prefab, at, look.sqrMagnitude > 0.01f ? Quaternion.LookRotation(look) : Quaternion.identity, transform);
                spawned.name = prefab.name;
                foreach (ITerritorial enemy in spawned.GetComponentsInChildren<ITerritorial>()) enemy.Territory.Zone = zone;
                // Quicker than usual, to keep up with the go-kart (12-02).
                foreach (SignalLost.Enemies.Desert.DesertFodder fodder in spawned.GetComponentsInChildren<SignalLost.Enemies.Desert.DesertFodder>()) fodder.SpeedMultiplier = fodderSpeed;
                alive.Add(spawned);
                ParticleBurst.Spawn(ParticleBurst.Kind.Sand, at + Vector3.up * 0.5f, Vector3.up, 14, 0.8f, 3f, 60f);
                yield return new WaitForSeconds(0.08f);
            }
        }

        private static GameObject Pick(Tier tier)
        {
            float total = 0f;
            foreach (Group g in tier.groups) if (g != null && g.prefab != null) total += g.weight;
            float roll = Random.value * total;
            foreach (Group g in tier.groups)
            {
                if (g == null || g.prefab == null) continue;
                roll -= g.weight;
                if (roll <= 0f) return g.prefab;
            }
            return null;
        }

        // The pack's sample: on the circuit, or on an infield path if the kart is on one; mostly ahead of the kart along it,
        // sometimes behind.
        private bool TryPackCentre(out Vector3[] on, out bool closed, out int index)
        {
            on = line;
            closed = true;
            index = 0;
            if (line.Length < 2) return false;
            int here = 0;
            if (player != null)
            {
                float best = TrackDistance(player.position, out here) - halfWidth;
                foreach (PathLine path in paths)
                {
                    if (path.points.Length < 2) continue;
                    float d = PathDistance(path.points, player.position, out int i) - pathHalfWidth;
                    if (d < best) { best = d; on = path.points; closed = false; here = i; }
                }
            }
            float step = Mathf.Max(0.5f, Vector3.Distance(on[0], on[1]));
            int ahead = Mathf.RoundToInt(Random.Range(spawnAhead.x, spawnAhead.y) / step);
            if (Random.value < 0.2f) ahead = -ahead;
            if (closed) index = ((here + ahead) % on.Length + on.Length) % on.Length;
            else
            {
                // A path has ends: if "ahead" runs off one, go the other way.
                index = here + ahead;
                if (index < 0 || index >= on.Length - 1) index = here - ahead;
                index = Mathf.Clamp(index, 0, on.Length - 2);
            }
            return true;
        }

        // A NavMesh spot within a few metres of a sample, across the track or path, not too close to the kart.
        private bool TrySpawnNear(Vector3[] on, bool closed, int index, out Vector3 point)
        {
            point = transform.position;
            float width = closed ? halfWidth : pathHalfWidth;
            for (int attempt = 0; attempt < 10; attempt++)
            {
                int i = index + Random.Range(-3, 4);
                i = closed ? (i + on.Length) % on.Length : Mathf.Clamp(i, 0, on.Length - 2);
                Vector3 a = on[i], b = on[(i + 1) % on.Length];
                Vector3 across = Vector3.Cross(Vector3.up, (b - a).normalized);
                Vector3 candidate = a + across * Random.Range(-width * 0.85f, width * 0.85f);
                if (!NavMesh.SamplePosition(candidate, out NavMeshHit hit, 3f, NavMesh.AllAreas)) continue;
                if (!SpawnSafety.IsSafe(hit.position)) continue;
                if (player != null && Vector3.Distance(hit.position, player.position) < 11f) continue;
                point = hit.position;
                return true;
            }
            return false;
        }

        private void OnPlayerDied(Health _)
        {
            if (Running) CallOff("Down you go! Dust yourself off and we'll pick up where you left off.");
        }

        private void CallOff(string line)
        {
            if (running != null) StopCoroutine(running);
            StopAllCoroutines();
            running = null;
            Running = false;
            counting = false;
            foreach (GameObject enemy in alive) if (enemy != null) Destroy(enemy);
            alive.Clear();
            // Back to the start of the tier it was in.
            if (tiers.Length > 0) Kills = Mathf.Min(Kills, tiers[TierFor(Kills)].fromKills);
            KillsChanged?.Invoke(Kills);
            Lights(Off, Off, Off);
            Say(line);
            CalledOff?.Invoke();
        }

        private IEnumerator Flash()
        {
            for (int i = 0; i < 8; i++)
            {
                Lights(Red, Red, Red);
                yield return new WaitForSeconds(0.25f);
                Lights(Off, Off, Off);
                yield return new WaitForSeconds(0.15f);
            }
            Lights(Red, Red, Red);
        }

        private void Lights(Color a, Color b, Color c)
        {
            Color[] colours = { a, b, c };
            for (int i = 0; i < lamps.Length && i < 3; i++)
            {
                if (lamps[i] == null) continue;
                Material m = lamps[i].material;
                m.color = colours[i];
                if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", colours[i]);
                if (m.HasProperty("_EmissionColor"))
                {
                    m.EnableKeyword("_EMISSION");
                    m.SetColor("_EmissionColor", colours[i] == Off ? Color.black : colours[i] * 1.4f);
                }
            }
        }

        private static bool IsDead(GameObject enemy)
        {
            var health = enemy.GetComponent<Health>();
            return health != null && health.IsDead;
        }

        private void Say(string line) => DialogueUi.Instance.Subtitle(announcer, line, 3.5f);

        private static void MiniBossHudMessage(string text, Color colour) => SignalLost.Enemies.Desert.MiniBossHud.Message(text, colour, 2f);

        // ---------- For tests ----------

        /// <summary>Tests: kills every enemy out now; returns how many.</summary>
        public int KillAliveForTests()
        {
            int killed = 0;
            foreach (GameObject enemy in alive.ToArray())
            {
                if (enemy == null) continue;
                var health = enemy.GetComponent<Health>();
                if (health == null || health.IsDead) continue;
                health.TakeDamage(health.Max * 10f);
                killed++;
            }
            return killed;
        }

        /// <summary>Tests: what's out now, by prefab name.</summary>
        public string AliveKindsForTests()
        {
            var counts = new SortedDictionary<string, int>();
            foreach (GameObject enemy in alive) if (enemy != null) counts[enemy.name] = counts.TryGetValue(enemy.name, out int c) ? c + 1 : 1;
            var parts = new List<string>();
            foreach (var pair in counts) parts.Add(pair.Key + " x" + pair.Value);
            return string.Join(", ", parts);
        }

        /// <summary>Tests: the alive enemies' positions.</summary>
        public List<Vector3> AlivePositionsForTests()
        {
            var list = new List<Vector3>();
            foreach (GameObject enemy in alive) if (enemy != null) list.Add(enemy.transform.position);
            return list;
        }

        /// <summary>Tests (and the boss cheat): skips the count outright, as if the target was reached.</summary>
        public void CompleteForTests()
        {
            if (Finished) return;
            StopAllCoroutines();
            running = null;
            foreach (GameObject enemy in alive) if (enemy != null) Destroy(enemy);
            alive.Clear();
            Kills = killTarget;
            counting = Running = Armed = false;
            Finished = true;
            AllCleared?.Invoke();
        }
    }
}
