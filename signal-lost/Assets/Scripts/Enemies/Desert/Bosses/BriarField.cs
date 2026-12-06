using System.Collections;
using System.Collections.Generic;
using SignalLost.Audio;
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
        private Material thorn, carpet, burnt, withered, flower;
        private Color neon, bloomNeon;
        private float stingDamage, spireDamage;
        private GameObject owner;
        private int stage;
        private float nextSpores, nextSpires;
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
            carpet = Tinted(baseMaterial, "Bramble", new Color(0.09f, 0.16f, 0.07f), neonColour * 0.35f);
            burnt = Tinted(baseMaterial, "Bramble (burnt)", new Color(0.05f, 0.04f, 0.035f), new Color(0.25f, 0.06f, 0.02f));
            withered = Tinted(baseMaterial, "Bramble (withered)", new Color(0.24f, 0.18f, 0.11f), Color.black);
            flower = Tinted(neonMaterial != null ? neonMaterial : baseMaterial, "Bloom", bloomColour, bloomColour * 3f);
            var rng = new System.Random(seed);
            float R(float a, float b) => a + (float)rng.NextDouble() * (b - a);
            var placed = new List<(Vector3, float)>();
            int tries = 0;
            while (patches.Count < count && tries++ < count * 30)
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
                p = BossFx.Ground(p, 6f, 12f);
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

        private Patch MakePatch(Vector3 at, float radius, float seed, System.Random rng, int index)
        {
            float R(float a, float b) => a + (float)rng.NextDouble() * (b - a);
            var go = new GameObject("Bramble Patch");
            go.transform.SetParent(transform, true);
            go.transform.position = at;
            var verts = new Vector3[Rim + 1];
            var tris = new int[Rim * 3];
            verts[0] = Vector3.up * 0.09f;
            for (int i = 0; i < Rim; i++)
            {
                float a = i * Mathf.PI * 2f / Rim;
                float lobe = 1f + 0.22f * Mathf.Sin(4f * a + seed) + 0.1f * Mathf.Sin(7f * a + seed * 1.3f);
                Vector3 p = at + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * (radius * lobe);
                verts[i + 1] = new Vector3(p.x - at.x, BossFx.Ground(p, 3f, 6f).y - at.y + 0.05f, p.z - at.z);
                tris[i * 3] = 0;
                tris[i * 3 + 1] = 1 + (i + 1) % Rim;
                tris[i * 3 + 2] = 1 + i;
            }
            var mesh = new Mesh { name = "Bramble", vertices = verts, triangles = tris };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            var patch = new Patch { at = at, radius = radius, root = go.transform };
            var mat = go.AddComponent<MeshRenderer>();
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            mat.sharedMaterial = carpet;
            mat.shadowCastingMode = ShadowCastingMode.Off;
            patch.carpet = mat;
            var box = go.AddComponent<BoxCollider>();
            box.center = Vector3.up * 0.06f;
            box.size = new Vector3(radius * 1.4f, 0.08f, radius * 1.4f);
            patch.collider = box;
            go.AddComponent<BriarPatchFire>().Bind(this, index);
            // Thorns leaning out of the bramble, and two or three glowing buds.
            int thorns = 3 + rng.Next(3);
            for (int i = 0; i < thorns; i++)
            {
                Vector2 o = new Vector2(R(-1f, 1f), R(-1f, 1f)) * radius * 0.6f;
                Vector3 p = BossFx.Ground(at + new Vector3(o.x, 0f, o.y), 3f, 6f);
                Vector3 lean = (Vector3.up * 1.6f + new Vector3(o.x, 0f, o.y).normalized).normalized;
                if (spike == null) break;
                GameObject t = BossFx.Prop("Bramble Thorn", spike, thorn, p, Quaternion.LookRotation(lean),
                    new Vector3(0.1f, 0.1f, R(0.45f, 0.9f)), false, go.transform);
                patch.thorns.Add(t.transform);
            }
            int buds = 2 + rng.Next(2);
            for (int i = 0; i < buds; i++)
            {
                Vector2 o = new Vector2(R(-1f, 1f), R(-1f, 1f)) * radius * 0.55f;
                Vector3 p = BossFx.Ground(at + new Vector3(o.x, 0f, o.y), 3f, 6f) + Vector3.up * 0.25f;
                GameObject b = BossFx.Prop("Bramble Bud", bulb, flower, p, Quaternion.identity, Vector3.one * 0.22f, false, go.transform);
                patch.buds.Add(b.transform);
            }
            if (index % 6 == 0)
            {
                var l = new GameObject("Bramble Glow").AddComponent<Light>();
                l.transform.SetParent(go.transform, false);
                l.transform.localPosition = Vector3.up * 1.2f;
                l.type = LightType.Point;
                l.color = neon;
                l.range = 9f;
                l.intensity = 1.6f;
                l.shadows = LightShadows.None;
                lights.Add(l);
            }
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
                float s = Mathf.Lerp(0.22f, 0.55f, t);
                foreach (Patch p in patches)
                    foreach (Transform b in p.buds)
                        if (b != null) b.localScale = new Vector3(s, s * 0.8f, s);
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
            if (carpet != null && carpet.HasProperty("_EmissionColor")) carpet.SetColor("_EmissionColor", colour * carpetGlow);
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
                    if (b != null) b.localScale = Vector3.one * 0.22f;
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
                ParticleBurst.Spawn(ParticleBurst.Kind.Mist, at + Vector3.up * 0.4f, Vector3.up, 4, 1.6f, 0.8f, 90f, bloomNeon);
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
