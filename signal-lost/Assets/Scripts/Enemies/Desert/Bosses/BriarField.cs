using System.Collections;
using System.Collections.Generic;
using SignalLost.Audio;
using SignalLost.Combat;
using SignalLost.Effects;
using UnityEngine;
using UnityEngine.Rendering;

namespace SignalLost.Enemies.Desert
{
    /// <summary>
    /// The overgrowth Briarwing brings to its Roost (12-06 evening, docs/design.md; the answer to the Cindermaw's lava):
    /// a carpet of neon bramble that spreads over the sand out from where the wyvern lands, each patch with thorns and
    /// glowing buds.
    /// <list type="bullet">
    /// <item>Phase 1: the carpet rolls out over a few seconds, the sky turns. Bramble slows the player a little. Fire
    /// burns it off (it is <see cref="IIgnitable"/>), and the fire creeps on to touching patches.</item>
    /// <item>Phase 2, the bloom: burnt patches grow back, the buds open into big neon flowers, and flowers near the player
    /// burst into stinging spore clouds every few seconds.</item>
    /// <item>Phase 3, the thornstorm: under the player's feet patches flare and throw up spires of thorn (a short warning
    /// first: keep moving).</item>
    /// <item>On its death the garden withers.</item>
    /// </list>
    /// </summary>
    public sealed class BriarField : MonoBehaviour
    {
        private enum State { Hidden, Growing, Burnt, Withered }

        private sealed class Patch
        {
            public Vector3 at;
            public float radius;
            public Transform root;
            public Renderer carpet;
            public Collider collider;
            public readonly List<Transform> thorns = new List<Transform>();
            public readonly List<Transform> buds = new List<Transform>();
            public readonly List<int> next = new List<int>();
            public State state;
            public float burnAt = float.MaxValue;
            public bool flaring;
        }

        private static readonly List<BriarField> Active = new List<BriarField>();
        private const int Rim = 16;

        private readonly List<Patch> patches = new List<Patch>();
        private Mesh spike, bulb;
        private Material thorn, carpet, crack, burnt, withered, flower, stem, prickle;
        // 12-07 (Lawson: "currently it looks really out of place... why are the puddles and why are they neon colors"):
        // the patches were flat neon-green discs with glowing magenta buds that opened into flat discs. They're dry desert
        // bramble now: a dark stain of dead brush, tangled thorny stems, pale prickles and a few dusty red seed pods that
        // swell (the warning) and puff out pollen. No glow, no lights.
        private static readonly Color Pollen = new Color(0.78f, 0.58f, 0.5f);
        private Color neon, bloomNeon;
        private float stingDamage, spireDamage;
        private GameObject owner;
        private int stage;
        private float nextSpores, nextSpires, nextPrick;
        /// <summary>Thorns underfoot sting this share of the arena's sting damage, every <see cref="PrickEvery"/> seconds.</summary>
        private const float PrickShare = 0.5f, PrickEvery = 0.75f;
        private readonly List<Light> lights = new List<Light>();
        private FireStyle fire = new FireStyle { damage = 6f, duration = 3f, smoke = 0.5f, fierceness = 0.6f };

        public int Count => patches.Count;
        public int Showing { get { int n = 0; foreach (Patch p in patches) if (p.state == State.Growing) n++; return n; } }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Active.Clear();

        private void OnEnable()
        {
            if (Active.Count == 0) PlayerSlowReceiver.ExtraSlow += SlowAt;
            Active.Add(this);
        }

        private void OnDisable()
        {
            Active.Remove(this);
            if (Active.Count == 0) PlayerSlowReceiver.ExtraSlow -= SlowAt;
        }

        // ---------- Building ----------

        public void Lay(Mesh spikeMesh, Material thornMaterial, Material neonMaterial, Color neonColour, Color bloomColour, Vector3 centre,
            float radius, int count, float sting, float spire, int seed)
        {
            spike = spikeMesh;
            thorn = thornMaterial;
            neon = neonColour;
            bloomNeon = bloomColour;
            stingDamage = sting;
            spireDamage = spire;
            bulb = Resources.GetBuiltinResource<Mesh>("Sphere.fbx");
            Material baseMaterial = thornMaterial != null ? thornMaterial : neonMaterial;
            carpet = Tinted(baseMaterial, "Bramble", new Color(0.46f, 0.32f, 0.22f), Color.black);
            crack = Tinted(baseMaterial, "Bramble Cracks", new Color(0.12f, 0.08f, 0.055f), Color.black);
            burnt = Tinted(baseMaterial, "Bramble (burnt)", new Color(0.07f, 0.055f, 0.045f), new Color(0.2f, 0.05f, 0.02f));
            withered = Tinted(baseMaterial, "Bramble (withered)", new Color(0.5f, 0.39f, 0.26f), Color.black);
            stem = Tinted(baseMaterial, "Bramble Stem", new Color(0.24f, 0.16f, 0.1f), Color.black);
            prickle = Tinted(baseMaterial, "Bramble Prickle", new Color(0.62f, 0.52f, 0.38f), Color.black);
            flower = Tinted(baseMaterial, "Seed Pod", new Color(0.34f, 0.17f, 0.12f), Color.black);
            var rng = new System.Random(seed);
            float R(float a, float b) => a + (float)rng.NextDouble() * (b - a);
            var placed = new List<(Vector3, float)>();
            int tries = 0;
            while (patches.Count < count && tries++ < count * 60)
            {
                float r = R(1.6f, 2.6f);
                float d = Mathf.Sqrt((float)rng.NextDouble()) * (radius - r);
                float a = R(0f, Mathf.PI * 2f);
                Vector3 p = centre + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * d;
                bool crowded = false;
                foreach ((Vector3 at, float pr) in placed)
                {
                    Vector3 dd = at - p;
                    dd.y = 0f;
                    if (dd.magnitude < (pr + r) * 0.62f) { crowded = true; break; }
                }
                if (crowded) continue;
                p = OnSand(BossFx.Ground(p, 6f, 12f));
                // Only on open, flat sand (12-07, Lawson: "the textures clip with a lot of the existing pieces of the
                // map"): a smaller patch is tried before the spot is given up.
                float fits = 0f;
                for (float rr = r; rr >= 1.2f && fits == 0f; rr -= 0.4f)
                    if (FlatAndClear(p, rr)) fits = rr;
                if (fits == 0f) continue;
                r = fits;
                placed.Add((p, r));
                patches.Add(MakePatch(p, r, R(0f, 10f), rng, patches.Count));
            }
            for (int i = 0; i < patches.Count; i++)
                for (int j = i + 1; j < patches.Count; j++)
                {
                    Vector3 dd = patches[i].at - patches[j].at;
                    dd.y = 0f;
                    if (dd.magnitude < patches[i].radius + patches[j].radius + 0.4f)
                    {
                        patches[i].next.Add(j);
                        patches[j].next.Add(i);
                    }
                }
            PlayerSlowReceiver.Ensure();
        }

        private static Material Tinted(Material from, string name, Color colour, Color emission)
        {
            if (from == null) return null;
            var m = new Material(from) { name = name };
            m.color = colour;
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", colour);
            m.EnableKeyword("_EMISSION");
            if (m.HasProperty("_EmissionColor")) m.SetColor("_EmissionColor", emission);
            return m;
        }

        /// <summary>Largest rise allowed across one patch, so the rock only goes down on flat sand.</summary>
        private const float MaxRise = 0.3f;

        /// <summary>
        /// True when a patch of this size fits here: the sand under it is flat, nothing lies on the sand inside it (the
        /// nearest surface is the lowest one), and no collider other than the ground stands within two metres above it.
        /// </summary>
        private static bool FlatAndClear(Vector3 at, float r)
        {
            var ground = new HashSet<Collider>();
            float lo = float.MaxValue, hi = float.MinValue;
            for (int k = 0; k < 17; k++)
            {
                Vector3 q = at;
                if (k > 0)
                {
                    float a = k * Mathf.PI * 2f / 8f + (k > 8 ? Mathf.PI / 8f : 0f);
                    q += new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * r * (k > 8 ? 0.6f : 1.25f);
                }
                float lowest = float.MaxValue, nearest = float.MinValue;
                Collider under = null;
                foreach (RaycastHit hit in Physics.RaycastAll(q + Vector3.up * 3f, Vector3.down, 9f, ~0, QueryTriggerInteraction.Ignore))
                {
                    if (Ignored(hit.collider)) continue;
                    if (hit.point.y < lowest) { lowest = hit.point.y; under = hit.collider; }
                    nearest = Mathf.Max(nearest, hit.point.y);
                }
                if (under == null || nearest - lowest > 0.05f) return false;
                ground.Add(under);
                lo = Mathf.Min(lo, lowest);
                hi = Mathf.Max(hi, lowest);
            }
            if (hi - lo > MaxRise) return false;
            Vector3 middle = new Vector3(at.x, hi + 0.15f + 1f, at.z);
            foreach (Collider c in Physics.OverlapBox(middle, new Vector3(r * 1.25f, 1f, r * 1.25f), Quaternion.identity, ~0, QueryTriggerInteraction.Ignore))
                if (!ground.Contains(c) && !Ignored(c)) return false;
            return true;
        }

        private static bool Ignored(Collider c) =>
            c is CharacterController || c.GetComponentInParent<Health>() != null || c.GetComponent<BriarPatchFire>() != null;
        private static Vector3 OnSand(Vector3 p) { p.y = GroundGrid.Sand(p); return p; }

        private static float Lobe(float a, float seed) => 1f + 0.16f * Mathf.Sin(4f * a + seed) + 0.07f * Mathf.Sin(7f * a + seed * 1.3f);

        /// <summary>Ground heights under a patch, relative to its centre, sampled once on a 5 x 5 grid.</summary>
        private sealed class GroundGrid
        {
            private const int N = 5;
            private readonly float[,] h = new float[N, N];
            private readonly float span;

            public GroundGrid(Vector3 at, float radius)
            {
                span = radius * 1.3f;
                for (int i = 0; i < N; i++)
                    for (int j = 0; j < N; j++)
                    {
                        Vector3 p = at + new Vector3(Mathf.Lerp(-span, span, i / (N - 1f)), 0f, Mathf.Lerp(-span, span, j / (N - 1f)));
                        h[i, j] = Sand(p) - at.y;
                    }
            }

            /// <summary>
            /// The lowest solid surface under a point, not the nearest: the hull plates and the skiff lie on the sand, and
            /// the rock used to ride up over them.
            /// </summary>
            public static float Sand(Vector3 p)
            {
                float y = BossFx.Ground(p, 3f, 6f).y;
                foreach (RaycastHit hit in Physics.RaycastAll(p + Vector3.up * 3f, Vector3.down, 9f, ~0, QueryTriggerInteraction.Ignore))
                {
                    if (hit.collider is CharacterController || hit.collider.GetComponentInParent<Health>() != null) continue;
                    if (hit.collider.GetComponent<BriarPatchFire>() != null) continue;
                    y = Mathf.Min(y, hit.point.y);
                }
                return y;
            }

            public float At(Vector2 local)
            {
                float u = Mathf.Clamp((local.x + span) / (2f * span) * (N - 1), 0f, N - 1.001f);
                float v = Mathf.Clamp((local.y + span) / (2f * span) * (N - 1), 0f, N - 1.001f);
                int i = (int)u, j = (int)v;
                u -= i;
                v -= j;
                return Mathf.Lerp(Mathf.Lerp(h[i, j], h[i + 1, j], u), Mathf.Lerp(h[i, j + 1], h[i + 1, j + 1], u), v);
            }
        }

        private static List<Vector2> Outline(float radius, float seed, float scale)
        {
            var ring = new List<Vector2>(Rim);
            for (int i = 0; i < Rim; i++)
            {
                float a = i * Mathf.PI * 2f / Rim;
                ring.Add(new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * (radius * scale * Lobe(a, seed)));
            }
            return ring;
        }

        /// <summary>The dark ground that shows through the cracks between the plates.</summary>
        private static Mesh Underlay(Vector3 at, float radius, float seed)
        {
            var ground = new GroundGrid(at, radius);
            List<Vector2> ring = Outline(radius, seed, 1f);
            var verts = new Vector3[Rim + 1];
            var tris = new int[Rim * 3];
            verts[0] = new Vector3(0f, ground.At(Vector2.zero) + 0.03f, 0f);
            for (int i = 0; i < Rim; i++)
            {
                verts[i + 1] = new Vector3(ring[i].x, ground.At(ring[i]) + 0.03f, ring[i].y);
                tris[i * 3] = 0;
                tris[i * 3 + 1] = 1 + (i + 1) % Rim;
                tris[i * 3 + 2] = 1 + i;
            }
            var mesh = new Mesh { name = "Bramble Cracks", vertices = verts, triangles = tris };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        /// <summary>
        /// A slab of broken rock: Voronoi cells inside the patch outline, each pulled in from its neighbours to leave a crack,
        /// raised a little, tilted a little, with low sides down to the ground. Flat-shaded, so the tilts catch the light.
        /// </summary>
        private static Mesh CrackedSlab(Vector3 at, float radius, float seed, System.Random rng)
        {
            float R(float a, float b) => a + (float)rng.NextDouble() * (b - a);
            var ground = new GroundGrid(at, radius);
            var sites = new List<Vector2> { new Vector2(R(-1f, 1f), R(-1f, 1f)) * radius * 0.15f };
            int inner = 5 + rng.Next(2), outer = 9 + rng.Next(3);
            float turn = R(0f, Mathf.PI * 2f);
            for (int i = 0; i < inner; i++)
            {
                float a = turn + (i + R(-0.3f, 0.3f)) * Mathf.PI * 2f / inner;
                sites.Add(new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * radius * R(0.4f, 0.55f));
            }
            for (int i = 0; i < outer; i++)
            {
                float a = turn + (i + 0.5f + R(-0.3f, 0.3f)) * Mathf.PI * 2f / outer;
                sites.Add(new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * radius * R(0.8f, 0.95f));
            }
            List<Vector2> outline = Outline(radius, seed, 1f);
            var verts = new List<Vector3>();
            var tris = new List<int>();
            const float Gap = 0.06f;
            for (int s = 0; s < sites.Count; s++)
            {
                List<Vector2> cell = outline;
                for (int o = 0; o < sites.Count && cell.Count >= 3; o++)
                    if (o != s) cell = Clip(cell, (sites[s] + sites[o]) * 0.5f, (sites[o] - sites[s]).normalized);
                if (cell.Count < 3) continue;
                Vector2 c = Vector2.zero;
                foreach (Vector2 p in cell) c += p;
                c /= cell.Count;
                var top = new List<Vector2>(cell.Count);
                bool tiny = false;
                foreach (Vector2 p in cell)
                {
                    float d = (p - c).magnitude;
                    if (d < Gap * 2.5f) { tiny = true; break; }
                    top.Add(c + (p - c) * ((d - Gap) / d));
                }
                if (tiny) continue;
                float lift = R(0.06f, 0.15f);
                Vector2 tilt = new Vector2(R(-1f, 1f), R(-1f, 1f)) * 0.07f;
                float Height(Vector2 p) => ground.At(p) + lift + Vector2.Dot(p - c, tilt);
                // Top: a fan from the cell's middle.
                int centre = verts.Count;
                verts.Add(new Vector3(c.x, Height(c), c.y));
                for (int k = 0; k < top.Count; k++) verts.Add(new Vector3(top[k].x, Height(top[k]), top[k].y));
                for (int k = 0; k < top.Count; k++)
                {
                    tris.Add(centre);
                    tris.Add(centre + 1 + (k + 1) % top.Count);
                    tris.Add(centre + 1 + k);
                }
                // Sides: one quad per edge, its own vertices so the edges stay sharp.
                for (int k = 0; k < top.Count; k++)
                {
                    Vector2 a = top[k], b = top[(k + 1) % top.Count];
                    int q = verts.Count;
                    verts.Add(new Vector3(a.x, Height(a), a.y));
                    verts.Add(new Vector3(b.x, Height(b), b.y));
                    verts.Add(new Vector3(b.x, ground.At(b) - 0.02f, b.y));
                    verts.Add(new Vector3(a.x, ground.At(a) - 0.02f, a.y));
                    tris.Add(q); tris.Add(q + 1); tris.Add(q + 2);
                    tris.Add(q); tris.Add(q + 2); tris.Add(q + 3);
                }
            }
            var mesh = new Mesh { name = "Bramble Rock" };
            mesh.SetVertices(verts);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        /// <summary>Keeps the part of a polygon on the near side of the line through <paramref name="mid"/> facing <paramref name="normal"/>.</summary>
        private static List<Vector2> Clip(List<Vector2> poly, Vector2 mid, Vector2 normal)
        {
            var kept = new List<Vector2>(poly.Count + 2);
            for (int i = 0; i < poly.Count; i++)
            {
                Vector2 a = poly[i], b = poly[(i + 1) % poly.Count];
                float da = Vector2.Dot(a - mid, normal), db = Vector2.Dot(b - mid, normal);
                if (da <= 0f) kept.Add(a);
                if ((da < 0f) != (db < 0f) && !Mathf.Approximately(da, db)) kept.Add(Vector2.Lerp(a, b, da / (da - db)));
            }
            return kept;
        }

        private Patch MakePatch(Vector3 at, float radius, float seed, System.Random rng, int index)
        {
            float R(float a, float b) => a + (float)rng.NextDouble() * (b - a);
            var go = new GameObject("Bramble Patch");
            go.transform.SetParent(transform, true);
            go.transform.position = at;
            // 12-07 (Lawson: "it's just a smooth texture, make it like a cracked rocky texture instead"): the patch was one
            // smooth lobed disc. It's now a slab of broken rock: Voronoi plates, each a little raised and tilted, with
            // low sides, set over a dark underlay that shows through the cracks between them.
            var patch = new Patch { at = at, radius = radius, root = go.transform };
            var mat = go.AddComponent<MeshRenderer>();
            go.AddComponent<MeshFilter>().sharedMesh = CrackedSlab(at, radius, seed, rng);
            mat.sharedMaterial = carpet;
            mat.shadowCastingMode = ShadowCastingMode.Off;
            patch.carpet = mat;
            var under = new GameObject("Bramble Cracks");
            under.transform.SetParent(go.transform, false);
            under.AddComponent<MeshFilter>().sharedMesh = Underlay(at, radius * 0.97f, seed);
            var underRenderer = under.AddComponent<MeshRenderer>();
            underRenderer.sharedMaterial = crack;
            underRenderer.shadowCastingMode = ShadowCastingMode.Off;
            var box = go.AddComponent<BoxCollider>();
            box.center = Vector3.up * 0.06f;
            box.size = new Vector3(radius * 1.4f, 0.08f, radius * 1.4f);
            patch.collider = box;
            go.AddComponent<BriarPatchFire>().Bind(this, index);
            // A tangle of dead stems lying across it, nearly flat, so it reads as brush rather than a painted disc.
            int stems = 7 + rng.Next(4);
            for (int i = 0; i < stems && spike != null; i++)
            {
                Vector2 o = new Vector2(R(-1f, 1f), R(-1f, 1f)) * radius * 0.6f;
                Vector3 p = OnSand(at + new Vector3(o.x, 0f, o.y)) + Vector3.up * 0.14f;
                float yaw = R(0f, 360f);
                Vector3 along = Quaternion.Euler(-R(4f, 14f), yaw, 0f) * Vector3.forward;
                GameObject s = BossFx.Prop("Bramble Stem", spike, stem, p - along * radius * 0.35f, Quaternion.LookRotation(along),
                    new Vector3(0.07f, 0.07f, R(0.9f, 1.5f) * radius * 0.5f), false, go.transform);
                patch.thorns.Add(s.transform);
            }
            // Prickles leaning out of it, and two or three seed pods.
            int thorns = 3 + rng.Next(3);
            for (int i = 0; i < thorns; i++)
            {
                Vector2 o = new Vector2(R(-1f, 1f), R(-1f, 1f)) * radius * 0.6f;
                Vector3 p = OnSand(at + new Vector3(o.x, 0f, o.y)) + Vector3.up * 0.05f;
                Vector3 lean = (Vector3.up * 1.6f + new Vector3(o.x, 0f, o.y).normalized).normalized;
                if (spike == null) break;
                GameObject t = BossFx.Prop("Bramble Thorn", spike, prickle, p, Quaternion.LookRotation(lean),
                    new Vector3(0.08f, 0.08f, R(0.35f, 0.7f)), false, go.transform);
                patch.thorns.Add(t.transform);
            }
            int buds = 1 + rng.Next(2);
            for (int i = 0; i < buds; i++)
            {
                Vector2 o = new Vector2(R(-1f, 1f), R(-1f, 1f)) * radius * 0.55f;
                Vector3 p = OnSand(at + new Vector3(o.x, 0f, o.y)) + Vector3.up * 0.17f;
                GameObject b = BossFx.Prop("Bramble Bud", bulb, flower, p, Quaternion.identity, new Vector3(0.1f, 0.13f, 0.1f), false, go.transform);
                patch.buds.Add(b.transform);
            }
            // 12-07: no neon glow lights under the bramble any more (the lights list stays empty).
            go.SetActive(false);
            return patch;
        }

        // ---------- The fight ----------

        /// <summary>Phase 1: the bramble rolls out over the sand from where the wyvern landed.</summary>
        public void Overgrow(Vector3 from, float seconds, GameObject boss)
        {
            owner = boss;
            stage = Mathf.Max(stage, 1);
            StartCoroutine(Spread(from, seconds));
        }

        private IEnumerator Spread(Vector3 from, float seconds)
        {
            var order = new List<int>();
            for (int i = 0; i < patches.Count; i++)
                if (patches[i].state == State.Hidden || patches[i].state == State.Burnt) order.Add(i);
            order.Sort((a, b) => Flat(patches[a].at - from).CompareTo(Flat(patches[b].at - from)));
            float far = order.Count > 0 ? Mathf.Max(1f, Flat(patches[order[order.Count - 1]].at - from)) : 1f;
            float start = Time.time;
            foreach (int i in order)
            {
                float when = start + Flat(patches[i].at - from) / far * seconds;
                while (Time.time < when) yield return null;
                Grow(patches[i]);
            }
        }

        private void Grow(Patch p)
        {
            if (p.state == State.Growing) return;
            bool fresh = !p.root.gameObject.activeSelf;
            p.state = State.Growing;
            p.burnAt = float.MaxValue;
            p.root.gameObject.SetActive(true);
            p.carpet.sharedMaterial = carpet;
            p.collider.enabled = true;
            foreach (Transform t in p.thorns) t.gameObject.SetActive(true);
            foreach (Transform b in p.buds) b.gameObject.SetActive(true);
            StartCoroutine(Swell(p.root, fresh ? 0.8f : 0.5f));
            if (Random.value < 0.25f)
                ParticleBurst.Spawn(ParticleBurst.Kind.Sand, p.at + Vector3.up * 0.3f, Vector3.up, 6, p.radius * 0.5f, 2.5f, 70f);
        }

        private static IEnumerator Swell(Transform root, float seconds)
        {
            float t = 0f;
            while (t < 1f && root != null)
            {
                t = Mathf.Min(1f, t + Time.deltaTime / seconds);
                float k = 1f - (1f - t) * (1f - t) * (1f - t);
                root.localScale = new Vector3(Mathf.Lerp(0.1f, 1f, k), Mathf.Lerp(0.05f, 1f, k), Mathf.Lerp(0.1f, 1f, k));
                yield return null;
            }
        }

        /// <summary>Phase 2: burnt bramble grows back and the buds open into flowers that burst into spores.</summary>
        public void Blossom(Vector3 from)
        {
            stage = Mathf.Max(stage, 2);
            nextSpores = Time.time + 3f;
            SetColours(bloomNeon, 0.5f);
            StartCoroutine(Spread(from, 3f));
            StartCoroutine(Open());
        }

        private IEnumerator Open()
        {
            float t = 0f;
            while (t < 1f)
            {
                t = Mathf.Min(1f, t + Time.deltaTime / 2.5f);
                // Pods fatten upright (they used to open flat, into what read as neon puddles).
                float s = Mathf.Lerp(0.1f, 0.16f, t);
                foreach (Patch p in patches)
                    foreach (Transform b in p.buds)
                        if (b != null) b.localScale = new Vector3(s, s * 1.3f, s);
                yield return null;
            }
        }

        /// <summary>Phase 3: the thornstorm. Patches under the player flare and throw up spires.</summary>
        public void Thornstorm()
        {
            stage = Mathf.Max(stage, 3);
            nextSpires = Time.time + 2f;
            SetColours(Color.Lerp(bloomNeon, Color.white, 0.2f), 0.7f);
        }

        private void SetColours(Color colour, float carpetGlow)
        {
            // The bramble doesn't glow (12-07); only the wyvern's own neon changes colour with the phases.
            foreach (Light l in lights)
                if (l != null) l.color = colour;
        }

        /// <summary>The wyvern is beaten: the garden withers.</summary>
        public void Wither()
        {
            stage = 0;
            StopAllCoroutines();
            foreach (Patch p in patches)
            {
                if (!p.root.gameObject.activeSelf) continue;
                p.state = State.Withered;
                p.burnAt = float.MaxValue;
                p.carpet.sharedMaterial = withered;
                foreach (Transform b in p.buds) b.gameObject.SetActive(false);
            }
            foreach (Light l in lights)
                if (l != null) l.enabled = false;
        }

        /// <summary>Back to before the fight: bare sand.</summary>
        public void Clear()
        {
            StopAllCoroutines();
            stage = 0;
            foreach (Patch p in patches)
            {
                p.state = State.Hidden;
                p.burnAt = float.MaxValue;
                p.flaring = false;
                p.root.gameObject.SetActive(false);
                foreach (Transform b in p.buds)
                    if (b != null) b.localScale = new Vector3(0.1f, 0.13f, 0.1f);
            }
            SetColours(neon, 0.35f);
            foreach (Light l in lights)
                if (l != null) l.enabled = true;
        }

        // ---------- Fire ----------

        internal void Ignite(int index, GameObject source)
        {
            Patch p = patches[index];
            if (p.state != State.Growing || p.burnAt < float.MaxValue) return;
            p.burnAt = Time.time + 0.4f;
        }

        private void Burn(int index)
        {
            Patch p = patches[index];
            p.state = State.Burnt;
            p.burnAt = float.MaxValue;
            p.carpet.sharedMaterial = burnt;
            foreach (Transform t in p.thorns) t.gameObject.SetActive(false);
            foreach (Transform b in p.buds) b.gameObject.SetActive(false);
            FireZone.Spawn(fire, p.at, p.radius * 0.8f, null, null, 3f);
            // Bramble burns slower than oil: it creeps on to about half the touching patches.
            foreach (int n in p.next)
                if (patches[n].state == State.Growing && patches[n].burnAt == float.MaxValue && Random.value < 0.55f)
                    patches[n].burnAt = Time.time + 1.2f + Flat(patches[n].at - p.at) / 3f;
        }

        private void Update()
        {
            float now = Time.time;
            for (int i = 0; i < patches.Count; i++)
                if (patches[i].state == State.Growing && now >= patches[i].burnAt) Burn(i);
            if (stage <= 0 || !BossFx.PlayerAlive) return;
            Vector3 feet = BossFx.PlayerFeet;
            // 12-07 (Lawson: "the spikes on the floor ... don't do damage now, they only slow the player"): standing in the
            // bramble pricks as well as slowing, from the first phase on.
            if (now >= nextPrick && BossFx.PlayerGrounded && Underfoot(feet))
            {
                nextPrick = now + PrickEvery;
                BossFx.HurtPlayer(stingDamage * PrickShare, owner);
            }
            if (stage >= 2 && now >= nextSpores)
            {
                nextSpores = now + Random.Range(3.5f, 5.5f);
                int burst = 0;
                foreach (int i in Shuffled())
                {
                    Patch p = patches[i];
                    if (p.state != State.Growing || p.buds.Count == 0 || Flat(p.at - feet) > 12f || Flat(p.at - feet) < 2.5f) continue;
                    StartCoroutine(Spores(p));
                    if (++burst >= 2) break;
                }
            }
            if (stage >= 3 && now >= nextSpires)
            {
                nextSpires = now + Random.Range(3f, 4.5f);
                int flared = 0;
                foreach (int i in Shuffled())
                {
                    Patch p = patches[i];
                    if (p.state != State.Growing || p.flaring || Flat(p.at - feet) > (flared == 0 ? p.radius + 1f : 7f)) continue;
                    StartCoroutine(Spire(p));
                    if (++flared >= 3) break;
                }
            }
        }

        private List<int> Shuffled()
        {
            var order = new List<int>();
            for (int i = 0; i < patches.Count; i++) order.Add(i);
            for (int i = order.Count - 1; i > 0; i--)
            {
                int j = Random.Range(0, i + 1);
                (order[i], order[j]) = (order[j], order[i]);
            }
            return order;
        }

        /// <summary>A flower swells, then bursts into a neon spore cloud that stings while you stand in it.</summary>
        private IEnumerator Spores(Patch p)
        {
            Transform b = p.buds[Random.Range(0, p.buds.Count)];
            if (b == null) yield break;
            Vector3 rest = b.localScale;
            for (float t = 0f; t < 1f; t += Time.deltaTime / 0.8f)
            {
                if (b == null) yield break;
                b.localScale = rest * (1f + 0.6f * t + 0.1f * Mathf.Sin(t * 40f));
                yield return null;
            }
            if (b == null || p.state != State.Growing) yield break;
            b.localScale = rest;
            Vector3 at = b.position;
            Sfx.PlayAt("flask_glug", at, 0.8f, 0.7f, 40f);
            float end = Time.time + 3f, nextSting = 0f;
            while (Time.time < end)
            {
                ParticleBurst.Spawn(ParticleBurst.Kind.Mist, at + Vector3.up * 0.4f, Vector3.up, 4, 1.6f, 0.8f, 90f, Pollen);
                if (Time.time >= nextSting && BossFx.DistanceToPlayer(at + Vector3.up * 0.8f) < 2.4f)
                {
                    nextSting = Time.time + 0.6f;
                    BossFx.HurtPlayer(stingDamage * 0.6f, owner);
                }
                yield return new WaitForSeconds(0.15f);
            }
        }

        /// <summary>A patch flares (warning), then thorn spires burst up out of it.</summary>
        private IEnumerator Spire(Patch p)
        {
            p.flaring = true;
            Color flare = Color.Lerp(bloomNeon, Color.white, 0.5f);
            ParticleBurst.Spawn(ParticleBurst.Kind.Sparks, p.at + Vector3.up * 0.2f, Vector3.up, 12, 0.3f, 2f, 80f, flare);
            Sfx.PlayAt("stone_rise", p.at, 0.7f, 1.4f, 40f);
            var warn = new GameObject("Spire Warning").AddComponent<Light>();
            warn.transform.position = p.at + Vector3.up * 0.6f;
            warn.type = LightType.Point;
            warn.color = flare;
            warn.range = p.radius * 2.5f;
            warn.shadows = LightShadows.None;
            for (float t = 0f; t < 0.85f; t += Time.deltaTime)
            {
                warn.intensity = 1f + t * 6f;
                yield return null;
            }
            Destroy(warn.gameObject);
            if (p.state == State.Growing && spike != null)
            {
                for (int i = 0; i < 4; i++)
                {
                    Vector2 o = Random.insideUnitCircle * p.radius * 0.5f;
                    Vector3 at = BossFx.Ground(p.at + new Vector3(o.x, 0f, o.y), 3f, 6f);
                    var lean = (Vector3.up * 3f + Random.insideUnitSphere).normalized;
                    GroundThorn.Spawn(spike, thorn, at, -lean, 2.2f, spireDamage * 0.4f, owner, 2.4f);
                }
                Sfx.PlayAt("crab_snip", p.at, 1f, 0.5f, 50f);
                ParticleBurst.Spawn(ParticleBurst.Kind.Sand, p.at + Vector3.up * 0.3f, Vector3.up, 14, 1f, 5f, 60f);
                if (BossFx.FlatDistanceToPlayer(p.at) < p.radius && BossFx.PlayerFeet.y - p.at.y < 2.5f && BossFx.HurtPlayer(spireDamage, owner))
                    SpikeRing.PlayerKnock(p.at, 3f);
            }
            yield return new WaitForSeconds(1.5f);
            p.flaring = false;
        }

        // ---------- Queries ----------

        /// <summary>Whether a growing patch of this field is under the player's feet (the same test as the slow).</summary>
        private bool Underfoot(Vector3 feet)
        {
            foreach (Patch p in patches)
            {
                if (p.state != State.Growing) continue;
                Vector3 d = feet - p.at;
                if (Mathf.Abs(d.y) > 1.2f) continue;
                d.y = 0f;
                if (d.magnitude < p.radius * 0.85f) return true;
            }
            return false;
        }

        /// <summary>Bramble underfoot slows a little (PlayerSlowReceiver.ExtraSlow).</summary>
        public static float SlowAt(Vector3 feet)
        {
            foreach (BriarField f in Active)
            {
                if (f == null || f.stage <= 0) continue;
                foreach (Patch p in f.patches)
                {
                    if (p.state != State.Growing) continue;
                    Vector3 d = feet - p.at;
                    if (Mathf.Abs(d.y) > 1.2f) continue;
                    d.y = 0f;
                    if (d.magnitude < p.radius * 0.85f) return 0.22f;
                }
            }
            return 0f;
        }

        private static float Flat(Vector3 v) => new Vector2(v.x, v.z).magnitude;
    }

    /// <summary>One bramble patch of a <see cref="BriarField"/>: flames find it by its thin collider.</summary>
    public sealed class BriarPatchFire : MonoBehaviour, IIgnitable
    {
        private BriarField field;
        private int index;

        public void Bind(BriarField owner, int i)
        {
            field = owner;
            index = i;
        }

        public void Ignite(GameObject source)
        {
            if (field != null) field.Ignite(index, source);
        }
    }
}
