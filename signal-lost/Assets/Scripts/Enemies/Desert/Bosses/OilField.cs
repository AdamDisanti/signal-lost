using System.Collections;
using System.Collections.Generic;
using SignalLost.Combat;
using UnityEngine;
using UnityEngine.Rendering;

namespace SignalLost.Enemies.Desert
{
    /// <summary>
    /// The oil that floods Pitchclaw's sump (12-06 evening, docs/design.md): a field of crude-oil cells laid over the
    /// arena, each touching its neighbours, so fire runs through the oil the way it would through a real spill.
    /// <list type="bullet">
    /// <item>A cell is <b>dry</b> (hidden), <b>oil</b>, <b>burning</b>, then <b>scorched</b>. Scorched cells fill with oil
    /// again while the wells flow.</item>
    /// <item><see cref="Erupt"/> floods the cells out from the wells over a few seconds, nearest first, like the
    /// Cindermaw's lava. Dry lanes are left so there is always a way across.</item>
    /// <item>Fire lit in one cell travels to each touching cell after a delay set by the distance
    /// (<see cref="spreadSpeed"/>), so a lit spill burns outward as a front the player can outrun.</item>
    /// <item>Any flame, a bolt shot into it, or the boss's lightning lights it (<see cref="OilCell"/> is
    /// <see cref="IIgnitable"/> and <see cref="IBoltReflector"/>). Oil slows the player like a fuel pool.</item>
    /// </list>
    /// It also adopts puddles already laid in the scene (the builder's oil pools): those start as oil.
    /// </summary>
    public sealed class OilField : MonoBehaviour
    {
        private enum State { Dry, Oil, Burning, Scorched }

        private sealed class Cell
        {
            public Vector3 at;
            public float radius;
            public Transform root;
            public Renderer renderer;
            public Collider collider;
            public Vector3 full;
            public bool adopted;
            public State state;
            public float timer, igniteAt = float.MaxValue;
            public GameObject source;
            public readonly List<int> next = new List<int>();
        }

        private static readonly List<OilField> Active = new List<OilField>();
        private const int Rim = 18;

        [SerializeField] private Material oilMaterial;
        [SerializeField] private FireStyle fire = new FireStyle { damage = 9f, duration = 7f, smoke = 0.55f, fierceness = 0.7f };
        [Tooltip("How fast fire runs through touching oil, in metres a second.")]
        [SerializeField, Min(0.5f)] private float spreadSpeed = 5.5f;
        [SerializeField, Min(1f)] private float burnSeconds = 7f;
        [Tooltip("Seconds a scorched cell waits before oil wells back into it (while the wells flow).")]
        [SerializeField, Min(1f)] private float refillSeconds = 9f;

        private readonly List<Cell> cells = new List<Cell>();
        private Material burningMaterial, scorchedMaterial;
        private Coroutine spreading;

        /// <summary>Who the fire doesn't hurt when it lit the fire itself (the boss).</summary>
        public GameObject Owner { get; set; }
        /// <summary>While true, scorched cells fill with oil again.</summary>
        public bool Flowing { get; set; }
        public float RefillSeconds { get => refillSeconds; set => refillSeconds = Mathf.Max(1f, value); }

        public int CellCount => cells.Count;
        public int Count(bool burning) { int n = 0; foreach (Cell c in cells) if (c.state == (burning ? State.Burning : State.Oil)) n++; return n; }
        public int Showing { get { int n = 0; foreach (Cell c in cells) if (c.state != State.Dry) n++; return n; } }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Active.Clear();

        private void OnEnable() => Active.Add(this);
        private void OnDisable() => Active.Remove(this);

        // ---------- Building ----------

        /// <summary>
        /// Lays the field: adopts the given puddles as oil, then grows <paramref name="count"/> hidden cells out from the
        /// wells and the puddles, each touching one already laid, inside <paramref name="radius"/> of the centre and out
        /// of the dry lanes (angles in degrees, each a lane <paramref name="laneWidth"/> metres wide).
        /// </summary>
        public void Lay(Material oil, Vector3 centre, float radius, int count, IList<Renderer> puddles, IList<Vector3> wells,
            IList<float> lanes, float laneWidth, int seed)
        {
            oilMaterial = oil;
            MakeMaterials();
            var rng = new System.Random(seed);
            float R(float a, float b) => a + (float)rng.NextDouble() * (b - a);
            if (puddles != null)
                foreach (Renderer p in puddles)
                {
                    if (p == null) continue;
                    Vector3 e = p.bounds.extents;
                    var cell = new Cell { at = p.transform.position, radius = Mathf.Max(0.8f, (e.x + e.z) * 0.5f), root = p.transform,
                        renderer = p, full = p.transform.localScale, adopted = true, state = State.Oil };
                    cell.collider = p.GetComponent<Collider>();
                    if (cell.collider == null)
                    {
                        var box = p.gameObject.AddComponent<BoxCollider>();
                        Bounds local = p.GetComponent<MeshFilter>() is MeshFilter mf && mf.sharedMesh != null ? mf.sharedMesh.bounds : new Bounds(Vector3.zero, Vector3.one * 2f);
                        box.center = local.center;
                        box.size = new Vector3(local.size.x, Mathf.Max(0.05f, local.size.y), local.size.z);
                        cell.collider = box;
                    }
                    p.gameObject.AddComponent<OilCell>().Bind(this, cells.Count);
                    cells.Add(cell);
                }
            var seeds = new List<Vector3>();
            if (wells != null) seeds.AddRange(wells);
            foreach (Cell c in cells) seeds.Add(c.at);
            if (seeds.Count == 0) seeds.Add(centre);
            var placed = new List<(Vector3 at, float r)>();
            foreach (Vector3 s in seeds) placed.Add((s, 1.6f));
            int tries = 0, made = 0;
            while (made < count && tries++ < count * 40)
            {
                (Vector3 from, float fr) = placed[rng.Next(placed.Count)];
                float r = R(1.3f, 2.5f);
                float a = R(0f, Mathf.PI * 2f);
                Vector3 p = from + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * ((fr + r) * R(0.55f, 0.8f));
                Vector3 flat = p - centre;
                flat.y = 0f;
                if (flat.magnitude + r * 0.6f > radius || InLane(flat, lanes, laneWidth, r)) continue;
                bool crowded = false;
                foreach ((Vector3 at, float pr) in placed)
                {
                    Vector3 d = at - p;
                    d.y = 0f;
                    if (d.magnitude < (pr + r) * 0.5f) { crowded = true; break; }
                }
                if (crowded) continue;
                p = BossFx.Ground(p, 6f, 12f);
                placed.Add((p, r));
                cells.Add(MakeCell(p, r, R(0f, 10f), cells.Count));
                made++;
            }
            // Touching cells are neighbours.
            for (int i = 0; i < cells.Count; i++)
                for (int j = i + 1; j < cells.Count; j++)
                {
                    Vector3 d = cells[i].at - cells[j].at;
                    if (Mathf.Abs(d.y) > 1.5f) continue;
                    d.y = 0f;
                    if (d.magnitude < cells[i].radius + cells[j].radius + 0.5f)
                    {
                        cells[i].next.Add(j);
                        cells[j].next.Add(i);
                    }
                }
            PlayerSlowReceiver.Ensure();
        }

        private static bool InLane(Vector3 flat, IList<float> lanes, float width, float r)
        {
            if (lanes == null || flat.magnitude < 3.5f) return false;
            foreach (float lane in lanes)
            {
                var dir = new Vector3(Mathf.Cos(lane * Mathf.Deg2Rad), 0f, Mathf.Sin(lane * Mathf.Deg2Rad));
                if (Vector3.Dot(flat, dir) < 0f) continue;
                if (Vector3.Cross(dir, flat).magnitude < width * 0.5f + r * 0.8f) return true;
            }
            return false;
        }

        private void MakeMaterials()
        {
            if (oilMaterial == null || burningMaterial != null) return;
            burningMaterial = new Material(oilMaterial) { name = oilMaterial.name + " (burning)" };
            Set(burningMaterial, "_GlowColor", new Color(1f, 0.45f, 0.1f));
            Set(burningMaterial, "_Glow", 1.8f);
            Set(burningMaterial, "_ShallowColor", new Color(0.35f, 0.12f, 0.03f));
            scorchedMaterial = new Material(oilMaterial) { name = oilMaterial.name + " (scorched)" };
            Set(scorchedMaterial, "_DeepColor", new Color(0.05f, 0.04f, 0.035f));
            Set(scorchedMaterial, "_ShallowColor", new Color(0.16f, 0.12f, 0.09f));
            Set(scorchedMaterial, "_GlowColor", new Color(0.6f, 0.15f, 0.03f));
            Set(scorchedMaterial, "_Glow", 0.25f);
            Set(scorchedMaterial, "_Sheen", 0.05f);
            Set(scorchedMaterial, "_Smoothness", 0.1f);
            Set(scorchedMaterial, "_Ripple", 0f);
        }

        private static void Set(Material m, string name, Color c) { if (m.HasProperty(name)) m.SetColor(name, c); }
        private static void Set(Material m, string name, float v) { if (m.HasProperty(name)) m.SetFloat(name, v); }

        /// <summary>One hidden cell: a lobed disc draped over the ground (UV.x 0 in the middle, 1 at the rim, for the Fluid Puddle shader).</summary>
        private Cell MakeCell(Vector3 at, float radius, float seed, int index)
        {
            var go = new GameObject("Oil Cell");
            go.transform.SetParent(transform, true);
            go.transform.position = at;
            var verts = new Vector3[Rim + 1];
            var uv = new Vector2[Rim + 1];
            var tris = new int[Rim * 3];
            verts[0] = Vector3.up * 0.04f;
            for (int i = 0; i < Rim; i++)
            {
                float a = i * Mathf.PI * 2f / Rim;
                float lobe = 1f + 0.18f * Mathf.Sin(3f * a + seed) + 0.1f * Mathf.Sin(5f * a + seed * 1.7f);
                Vector3 p = at + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * (radius * lobe);
                verts[i + 1] = new Vector3(p.x - at.x, BossFx.Ground(p, 3f, 6f).y - at.y + 0.04f, p.z - at.z);
                uv[i + 1] = new Vector2(1f, i / (float)Rim);
                tris[i * 3] = 0;
                tris[i * 3 + 1] = 1 + (i + 1) % Rim;
                tris[i * 3 + 2] = 1 + i;
            }
            var mesh = new Mesh { name = "Oil Cell", vertices = verts, uv = uv, triangles = tris };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = oilMaterial;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            var box = go.AddComponent<BoxCollider>();
            box.center = Vector3.up * 0.04f;
            box.size = new Vector3(radius * 1.5f, 0.06f, radius * 1.5f);
            go.AddComponent<OilCell>().Bind(this, index);
            var cell = new Cell { at = at, radius = radius, root = go.transform, renderer = renderer, collider = box, full = Vector3.one, state = State.Dry };
            Hide(cell);
            return cell;
        }

        private static void Hide(Cell c)
        {
            c.root.gameObject.SetActive(false);
            c.state = State.Dry;
            c.igniteAt = float.MaxValue;
        }

        // ---------- Flooding ----------

        /// <summary>Floods the dry cells out from a point over some seconds, nearest first; each swells in.</summary>
        public void Erupt(Vector3 source, float seconds)
        {
            if (spreading != null) StopCoroutine(spreading);
            spreading = StartCoroutine(Spread(source, seconds, float.MaxValue));
        }

        /// <summary>A gusher: the dry cells within a radius of a point fill at once (and catch if it's burning).</summary>
        public void Gush(Vector3 point, float radius, bool burning, GameObject source)
        {
            for (int i = 0; i < cells.Count; i++)
            {
                Cell c = cells[i];
                if (Flat(c.at - point) > radius + c.radius) continue;
                if (c.state == State.Dry || c.state == State.Scorched) Fill(c);
                if (burning) Queue(i, Time.time + Flat(c.at - point) / spreadSpeed, source);
            }
        }

        private IEnumerator Spread(Vector3 source, float seconds, float reach)
        {
            var order = new List<int>();
            for (int i = 0; i < cells.Count; i++)
                if (cells[i].state == State.Dry && Flat(cells[i].at - source) <= reach) order.Add(i);
            order.Sort((a, b) => Flat(cells[a].at - source).CompareTo(Flat(cells[b].at - source)));
            float far = order.Count > 0 ? Mathf.Max(1f, Flat(cells[order[order.Count - 1]].at - source)) : 1f;
            float start = Time.time;
            foreach (int i in order)
            {
                float when = start + Flat(cells[i].at - source) / far * seconds;
                while (Time.time < when) yield return null;
                if (cells[i].state == State.Dry) Fill(cells[i]);
            }
            spreading = null;
        }

        private void Fill(Cell c)
        {
            c.state = State.Oil;
            c.timer = 0f;
            c.renderer.sharedMaterial = oilMaterial;
            c.collider.enabled = true;
            if (!c.root.gameObject.activeSelf)
            {
                c.root.gameObject.SetActive(true);
                if (!c.adopted) StartCoroutine(Swell(c));
            }
        }

        private static IEnumerator Swell(Cell c)
        {
            float t = 0f;
            while (t < 1f && c.root != null)
            {
                t = Mathf.Min(1f, t + Time.deltaTime / 0.7f);
                float k = 1f - (1f - t) * (1f - t);
                c.root.localScale = new Vector3(c.full.x * Mathf.Lerp(0.15f, 1f, k), c.full.y, c.full.z * Mathf.Lerp(0.15f, 1f, k));
                yield return null;
            }
        }

        // ---------- Fire ----------

        /// <summary>Lights a cell after a delay (OilCell, flames and bolts call this).</summary>
        internal void Ignite(int index, GameObject source, float delay)
        {
            if (index < 0 || index >= cells.Count) return;
            Queue(index, Time.time + delay, source);
        }

        private void Queue(int index, float when, GameObject source)
        {
            Cell c = cells[index];
            if (c.state != State.Oil || when >= c.igniteAt) return;
            c.igniteAt = when;
            c.source = source;
        }

        private void Burn(int index)
        {
            Cell c = cells[index];
            c.state = State.Burning;
            c.igniteAt = float.MaxValue;
            c.timer = burnSeconds * Random.Range(0.85f, 1.15f);
            c.renderer.sharedMaterial = burningMaterial != null ? burningMaterial : oilMaterial;
            Transform immune = c.source != null && Owner != null && c.source == Owner ? Owner.transform : null;
            FireZone.Spawn(fire, c.at, c.radius * 0.85f, c.source, immune, c.timer);
            // The fire runs on into touching oil, arriving after the time it takes to cross the gap.
            foreach (int n in c.next)
                Queue(n, Time.time + Mathf.Max(0.15f, Flat(cells[n].at - c.at) / spreadSpeed), c.source);
        }

        private void Update()
        {
            float now = Time.time, dt = Time.deltaTime;
            for (int i = 0; i < cells.Count; i++)
            {
                Cell c = cells[i];
                switch (c.state)
                {
                    case State.Oil:
                        if (now >= c.igniteAt) Burn(i);
                        break;
                    case State.Burning:
                        c.timer -= dt;
                        if (c.timer <= 0f)
                        {
                            c.state = State.Scorched;
                            c.timer = refillSeconds * Random.Range(0.8f, 1.3f);
                            c.renderer.sharedMaterial = scorchedMaterial != null ? scorchedMaterial : oilMaterial;
                        }
                        break;
                    case State.Scorched:
                        if (!Flowing) break;
                        c.timer -= dt;
                        if (c.timer <= 0f) Fill(c);
                        break;
                }
            }
        }

        /// <summary>Puts every fire out and lets the oil be (scorched stays scorched): the boss is beaten.</summary>
        public void DieOut()
        {
            Flowing = false;
            foreach (Cell c in cells)
            {
                c.igniteAt = float.MaxValue;
                if (c.state == State.Burning) c.timer = Mathf.Min(c.timer, 1.5f);
            }
        }

        /// <summary>Back to before the fight: generated cells dry and hidden, adopted puddles plain oil.</summary>
        public void ResetField()
        {
            StopAllCoroutines();
            spreading = null;
            Flowing = false;
            foreach (Cell c in cells)
            {
                if (c.adopted)
                {
                    c.state = State.Oil;
                    c.igniteAt = float.MaxValue;
                    c.renderer.sharedMaterial = oilMaterial;
                    c.root.localScale = c.full;
                }
                else Hide(c);
            }
        }

        // ---------- Queries ----------

        /// <summary>The middle of the oil (unlit) cell nearest a point, or null.</summary>
        public Vector3? NearestOil(Vector3 point, float within = 999f)
        {
            Vector3? best = null;
            float bd = within;
            foreach (Cell c in cells)
            {
                if (c.state != State.Oil) continue;
                float d = Flat(c.at - point);
                if (d < bd)
                {
                    bd = d;
                    best = c.at;
                }
            }
            return best;
        }

        private int CellAt(Vector3 feet, float inset)
        {
            for (int i = 0; i < cells.Count; i++)
            {
                Cell c = cells[i];
                if (c.state == State.Dry || c.state == State.Scorched) continue;
                Vector3 d = feet - c.at;
                if (Mathf.Abs(d.y) > 1.2f) continue;
                d.y = 0f;
                if (d.magnitude < c.radius * inset) return i;
            }
            return -1;
        }

        /// <summary>The unlit oil cells (middle, radius) within a distance of a point, in every field.</summary>
        public static List<(Vector3 at, float radius)> OilNear(Vector3 point, float within)
        {
            var found = new List<(Vector3, float)>();
            foreach (OilField f in Active)
            {
                if (f == null) continue;
                foreach (Cell c in f.cells)
                    if (c.state == State.Oil && Flat(c.at - point) <= within) found.Add((c.at, c.radius));
            }
            return found;
        }

        /// <summary>True if a point stands in oil (lit or not) in any field.</summary>
        public static bool OilAt(Vector3 feet)
        {
            foreach (OilField f in Active)
                if (f != null && f.CellAt(feet, 0.95f) >= 0) return true;
            return false;
        }

        /// <summary>The slow from unlit oil under a point (0 or 0.45), as <see cref="FuelPool.SlowAt"/>.</summary>
        public static float SlowAt(Vector3 feet)
        {
            foreach (OilField f in Active)
            {
                if (f == null) continue;
                int i = f.CellAt(feet, 0.9f);
                if (i >= 0 && f.cells[i].state == State.Oil) return 0.45f;
            }
            return 0f;
        }

        /// <summary>Lights the oil cells within a radius of a point, in every field.</summary>
        public static int IgniteAt(Vector3 point, float radius, GameObject source)
        {
            int lit = 0;
            foreach (OilField f in Active)
            {
                if (f == null) continue;
                for (int i = 0; i < f.cells.Count; i++)
                {
                    Cell c = f.cells[i];
                    if (c.state != State.Oil || Mathf.Abs(c.at.y - point.y) > 3f || Flat(c.at - point) > c.radius + radius) continue;
                    f.Queue(i, Time.time, source);
                    lit++;
                }
            }
            return lit;
        }

        /// <summary>Lights the oil cells a ring passes over (Arc Slam's shock ring).</summary>
        public static void IgniteRing(Vector3 centre, float ringRadius, float width, GameObject source)
        {
            foreach (OilField f in Active)
            {
                if (f == null) continue;
                for (int i = 0; i < f.cells.Count; i++)
                {
                    Cell c = f.cells[i];
                    if (c.state == State.Oil && Mathf.Abs(Flat(c.at - centre) - ringRadius) < c.radius + width) f.Queue(i, Time.time, source);
                }
            }
        }

        private static float Flat(Vector3 v) => new Vector2(v.x, v.z).magnitude;
    }

    /// <summary>One cell of an <see cref="OilField"/>: flames and bolts find it by its thin collider.</summary>
    public sealed class OilCell : MonoBehaviour, IIgnitable, IBoltReflector
    {
        private OilField field;
        private int index;

        public void Bind(OilField owner, int i)
        {
            field = owner;
            index = i;
        }

        public void Ignite(GameObject source)
        {
            if (field != null) field.Ignite(index, source, 0.9f); // a flame catches it in about a second; the field's own spread is quicker
        }

        public bool TryReflect(Vector3 hitPoint, Vector3 incoming, Transform shooter, out Vector3 newDirection, out float damageMultiplier)
        {
            newDirection = incoming;
            damageMultiplier = 1f;
            if (field != null) field.Ignite(index, shooter != null ? shooter.gameObject : null, 0f);
            return false;
        }
    }
}
