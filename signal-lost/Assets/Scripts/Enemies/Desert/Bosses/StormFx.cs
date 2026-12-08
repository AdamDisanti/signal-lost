using System.Collections.Generic;
using SignalLost.Audio;
using SignalLost.Effects;
using UnityEngine;
using UnityEngine.Rendering;

namespace SignalLost.Enemies.Desert
{
    /// <summary>
    /// Pitchclaw's lightning (the storm forge, docs/desert-boss-rework.md, 12-06; redone the same evening): neon bolts,
    /// a shock ring running out over the ground, and patches of crackling ground. Every bolt that lands sets crude oil
    /// alight (<see cref="IgniteAt"/>), which is how its lightning and its oil work together in every phase.
    ///
    /// The effects are drawn additive (soft glow plus a bright core) with the shared effect materials, tinted by vertex
    /// colour, and hold a steady shape between a few re-strikes, so they read as lightning rather than flicker.
    /// </summary>
    public static class StormFx
    {
        /// <summary>The soft band used for every bolt and ring (additive, tinted per vertex).</summary>
        public static Material Band => EffectMaterials.Additive(EffectMaterials.Look.Beam);

        private static readonly Dictionary<Color, Material> Tinted = new Dictionary<Color, Material>();

        /// <summary>A copy of a material in one colour (cached): Briarwing's neon vines and pods.</summary>
        public static Material Tint(Material arc, Color colour)
        {
            if (arc == null) return null;
            if (Tinted.TryGetValue(colour, out Material m) && m != null) return m;
            m = new Material(arc) { name = arc.name + " (tint)" };
            m.color = colour;
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", colour);
            if (m.HasProperty("_EmissionColor")) m.SetColor("_EmissionColor", colour * 3f);
            Tinted[colour] = m;
            return m;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Tinted.Clear();

        /// <summary>Lights every unlit pool of crude oil, and every oil cell of an arena's oil field, near a point.</summary>
        public static int IgniteAt(Vector3 point, float radius, GameObject source)
        {
            int lit = OilField.IgniteAt(point, radius, source);
            foreach (FuelPool pool in new List<FuelPool>(FuelPool.All))
            {
                if (pool == null || pool.Burning) continue;
                Vector3 d = pool.transform.position - point;
                d.y = 0f;
                if (d.magnitude < pool.Radius + radius)
                {
                    pool.Ignite(source);
                    lit++;
                }
            }
            return lit;
        }

        /// <summary>True if the player's feet are in oil (a pool or an oil-field cell, lit or not).</summary>
        public static bool PlayerInOil()
        {
            Vector3 feet = BossFx.PlayerFeet;
            if (OilField.OilAt(feet)) return true;
            foreach (FuelPool pool in FuelPool.All)
            {
                if (pool == null) continue;
                Vector3 d = pool.transform.position - feet;
                if (Mathf.Abs(d.y) > 1.2f) continue;
                d.y = 0f;
                if (d.magnitude < pool.Radius) return true;
            }
            return false;
        }

        /// <summary>A light that flashes and fades (the bolts and strikes).</summary>
        public static Light Flash(Vector3 at, Color colour, float range, float intensity, float life)
        {
            var go = new GameObject("Storm Flash");
            go.transform.position = at;
            var light = go.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = colour;
            light.range = range;
            light.intensity = intensity;
            light.shadows = LightShadows.None;
            go.AddComponent<FadeLight>().Begin(life);
            return light;
        }

        internal static LineRenderer Line(GameObject go, int order)
        {
            var line = go.AddComponent<LineRenderer>();
            line.sharedMaterial = Band;
            line.useWorldSpace = true;
            line.shadowCastingMode = ShadowCastingMode.Off;
            line.receiveShadows = false;
            line.textureMode = LineTextureMode.Stretch;
            line.numCapVertices = 3;
            line.numCornerVertices = 2;
            line.sortingOrder = order;
            return line;
        }

        private static Vector3[] crackleBuffer = new Vector3[64];

        /// <summary>
        /// Live current along a path (Lawson 12-07: "make sure that they move like electricity would when arcing"). Call
        /// it a few dozen times a second: every point of the path is thrown a little sideways at random (the two ends stay
        /// put) and a jagged extra point goes between each pair, so the line crawls and snaps like an arc instead of
        /// sitting still like a beam. Points are in the line's own space. <paramref name="flat"/> keeps the jitter
        /// mostly level (a line on the ground).
        /// </summary>
        public static void Crackle(LineRenderer line, IList<Vector3> path, float jag, bool flat = false)
        {
            int count = path.Count * 2 - 1;
            if (count < 2 || line == null) return;
            if (crackleBuffer.Length < count) crackleBuffer = new Vector3[count * 2];
            for (int i = 0; i < path.Count; i++)
            {
                bool end = i == 0 || i == path.Count - 1;
                crackleBuffer[i * 2] = path[i] + (end ? Vector3.zero : Kick(jag * 0.4f, flat));
                if (end && i > 0) break;
                crackleBuffer[i * 2 + 1] = (path[i] + path[i + 1]) * 0.5f + Kick(jag, flat);
            }
            line.positionCount = count;
            line.SetPositions(crackleBuffer);
        }

        private static Vector3 Kick(float size, bool flat)
        {
            Vector3 k = Random.insideUnitSphere * size;
            if (flat) k.y *= 0.15f;
            return k;
        }

        /// <summary>White-hot toward the middle of a colour (the bright core of a bolt).</summary>
        internal static Color Core(Color colour) => Color.Lerp(colour, Color.white, 0.75f);

        private sealed class FadeLight : MonoBehaviour
        {
            private Light lightSource;
            private float life, age, start;

            public void Begin(float seconds)
            {
                lightSource = GetComponent<Light>();
                life = Mathf.Max(0.05f, seconds);
                start = lightSource.intensity;
            }

            private void Update()
            {
                age += Time.deltaTime;
                float k = Mathf.Clamp01(1f - age / life);
                lightSource.intensity = start * k * k;
                if (age >= life) Destroy(gameObject);
            }
        }
    }

    /// <summary>
    /// A neon bolt between two points: a soft glow in the bolt's colour round a white-hot core. Its jagged shape (midpoint
    /// displacement) is re-struck every few hundredths of a second while it lives, most of the way to a fresh shape each
    /// time, and its brightness and width flicker, so it writhes and snaps like a real arc (Lawson 12-07: it used to hold
    /// one shape and read as a beam of light). Long bolts throw a branch or two. It brightens in a snap and fades out.
    /// </summary>
    public sealed class LightningBolt : MonoBehaviour
    {
        private LineRenderer glow, core;
        private Vector3 from, to;
        private Transform followFrom, followTo;
        private Color colour;
        private float life, age, width, jag;
        private Vector2[] offsets;
        private float nextStrike, flicker = 1f;
        // How often the shape is re-struck, and how far toward the fresh shape (the rest is the old one, so it crawls).
        private const float StrikeEvery = 0.035f, StrikeTo = 0.7f;

        /// <param name="arc">Kept for older callers; the bolt always draws with <see cref="StormFx.Band"/>.</param>
        public static LightningBolt Strike(Material arc, Color colour, Vector3 from, Vector3 to, float width = 0.25f, float life = 0.3f,
            bool light = true, Transform followFrom = null, Transform followTo = null, bool branches = true)
        {
            var go = new GameObject("Lightning Bolt");
            var bolt = go.AddComponent<LightningBolt>();
            bolt.glow = StormFx.Line(go, 0);
            var coreGo = new GameObject("Core");
            coreGo.transform.SetParent(go.transform, false);
            bolt.core = StormFx.Line(coreGo, 1);
            bolt.from = from;
            bolt.to = to;
            bolt.followFrom = followFrom;
            bolt.followTo = followTo;
            bolt.colour = colour;
            bolt.width = Mathf.Max(0.03f, width);
            bolt.life = Mathf.Max(0.08f, life);
            float length = Vector3.Distance(from, to);
            bolt.jag = Mathf.Clamp(length * 0.09f, 0.1f, 2.2f);
            int n = Mathf.Clamp(Mathf.CeilToInt(length / 0.7f), 6, 48);
            bolt.offsets = Shape(n, bolt.jag);
            bolt.nextStrike = Time.time + StrikeEvery;
            bolt.Draw(1f);
            if (light) StormFx.Flash(Vector3.Lerp(from, to, 0.7f), colour, Mathf.Clamp(length, 10f, 30f), 5f, bolt.life + 0.15f);
            if (branches && length > 6f)
            {
                int count = length > 14f ? 2 : 1;
                for (int i = 0; i < count; i++) bolt.Branch(Random.Range(0.25f, 0.7f), length);
            }
            return bolt;
        }

        /// <summary>A jagged line: offsets (sideways, up) from the straight path, zero at both ends.</summary>
        private static Vector2[] Shape(int n, float jag)
        {
            var o = new Vector2[n + 1];
            Displace(o, 0, n, jag);
            return o;
        }

        private static void Displace(Vector2[] o, int a, int b, float jag)
        {
            if (b - a < 2) return;
            int m = (a + b) / 2;
            o[m] = (o[a] + o[b]) * 0.5f + Random.insideUnitCircle * jag;
            Displace(o, a, m, jag * 0.55f);
            Displace(o, m, b, jag * 0.55f);
        }

        private void Branch(float along, float length)
        {
            Vector3 dir = (to - from).normalized;
            Vector3 start = Point(Mathf.RoundToInt(along * (offsets.Length - 1)), dir, Frame(dir, out Vector3 up), up);
            Vector3 off = Vector3.Slerp(dir, Random.onUnitSphere, 0.45f).normalized;
            if (off.y > 0f && dir.y < 0f) off.y = -off.y * 0.5f; // branches hang downward from a falling bolt
            Strike(null, colour, start, start + off * length * Random.Range(0.18f, 0.35f), width * 0.45f, life * 0.7f, false, null, null, false);
        }

        private static Vector3 Frame(Vector3 dir, out Vector3 up)
        {
            Vector3 side = Vector3.Cross(dir, Mathf.Abs(dir.y) > 0.9f ? Vector3.right : Vector3.up).normalized;
            up = Vector3.Cross(side, dir);
            return side;
        }

        private Vector3 Point(int i, Vector3 dir, Vector3 side, Vector3 up)
        {
            float t = i / (float)(offsets.Length - 1);
            Vector2 o = offsets[i];
            return Vector3.Lerp(from, to, t) + side * o.x + up * o.y;
        }

        private void Draw(float strength)
        {
            if (followFrom != null) from = followFrom.position;
            if (followTo != null) to = followTo.position;
            Vector3 dir = (to - from).normalized;
            if (dir.sqrMagnitude < 0.0001f) dir = Vector3.up;
            Vector3 side = Frame(dir, out Vector3 up);
            int n = offsets.Length;
            glow.positionCount = core.positionCount = n;
            for (int i = 0; i < n; i++)
            {
                Vector3 p = Point(i, dir, side, up);
                glow.SetPosition(i, p);
                core.SetPosition(i, p);
            }
            var taper = new AnimationCurve(new Keyframe(0f, 0.7f), new Keyframe(0.5f, 1f), new Keyframe(1f, 0.45f));
            glow.widthCurve = core.widthCurve = taper;
            glow.widthMultiplier = width * 4f * Mathf.Lerp(0.7f, 1.1f, flicker);
            core.widthMultiplier = width * 1.1f * Mathf.Lerp(0.6f, 1.15f, flicker);
            Color g = colour;
            g.a = 0.55f * strength * flicker;
            Color c = StormFx.Core(colour);
            c.a = strength * Mathf.Lerp(0.55f, 1f, flicker);
            glow.startColor = glow.endColor = g;
            core.startColor = core.endColor = c;
        }

        private void Update()
        {
            age += Time.deltaTime;
            if (age >= life)
            {
                Destroy(gameObject);
                return;
            }
            float t = age / life;
            // Re-strike: most of the way to a fresh jagged shape every few hundredths of a second, with a flicker.
            if (Time.time >= nextStrike)
            {
                nextStrike = Time.time + StrikeEvery * Random.Range(0.7f, 1.4f);
                Vector2[] fresh = Shape(offsets.Length - 1, jag);
                for (int i = 0; i < offsets.Length; i++) offsets[i] = Vector2.Lerp(offsets[i], fresh[i], StrikeTo);
                flicker = Random.Range(0.35f, 1f);
            }
            // A snap to full brightness, a short hold, then a fade.
            float strength = t < 0.15f ? 1f : Mathf.Pow(1f - (t - 0.15f) / 0.85f, 1.6f);
            Draw(strength);
        }
    }

    /// <summary>
    /// Arc Slam's shock ring: a band of light on the ground with a low, bright wall of current standing on it, running
    /// out at a steady speed from where it struck. It hugs the terrain. Jump it: it hurts once if it passes under
    /// the player while they're on the ground. Short arcs stand up from the wall here and there, and it lights the oil
    /// it crosses.
    /// </summary>
    public sealed class ArcRing : MonoBehaviour
    {
        private const int Segments = 72;
        private const float Wall = 0.75f, Band = 1.3f;

        private Mesh mesh;
        private Color colour;
        private float radius, startRadius, endRadius, speed, damage, nextArc;
        private bool hit;
        private GameObject owner;
        private Light glowLight;
        private readonly Vector3[] verts = new Vector3[(Segments + 1) * 5];
        private readonly Color[] colours = new Color[(Segments + 1) * 5];
        private readonly float[] heights = new float[Segments + 1];

        public static ArcRing Spawn(Material arc, Color colour, Vector3 centre, float startRadius, float endRadius, float speed, float damage,
            GameObject owner)
        {
            var go = new GameObject("Arc Ring");
            go.transform.position = centre;
            var ring = go.AddComponent<ArcRing>();
            ring.colour = colour;
            ring.radius = ring.startRadius = startRadius;
            ring.endRadius = endRadius;
            ring.speed = speed;
            ring.damage = damage;
            ring.owner = owner;
            ring.Build(go);
            ring.glowLight = go.AddComponent<Light>();
            ring.glowLight.type = LightType.Point;
            ring.glowLight.color = colour;
            ring.glowLight.intensity = 4f;
            ring.glowLight.shadows = LightShadows.None;
            Sfx.PlayAt("electric_sizzle", centre, 1f, 0.6f, 50f);
            StormFx.Flash(centre + Vector3.up * 2f, colour, 18f, 6f, 0.3f);
            return ring;
        }

        private void Build(GameObject go)
        {
            mesh = new Mesh { name = "Arc Ring" };
            mesh.MarkDynamic();
            // Per segment five rings of vertices: the band's outer edge, its middle (on the ground), its inner edge,
            // and the wall's foot and top. UV.y runs across the band texture: 0.5 is its bright middle, 0/1 its edges.
            var uv = new Vector2[verts.Length];
            var tris = new List<int>();
            for (int i = 0; i <= Segments; i++)
            {
                float u = i / (float)Segments * 12f;
                uv[i * 5] = new Vector2(u, 0f);
                uv[i * 5 + 1] = new Vector2(u, 0.5f);
                uv[i * 5 + 2] = new Vector2(u, 1f);
                uv[i * 5 + 3] = new Vector2(u, 0.5f);
                uv[i * 5 + 4] = new Vector2(u, 1f);
                if (i == Segments) continue;
                int a = i * 5, b = (i + 1) * 5;
                foreach ((int p, int q) in new[] { (0, 1), (1, 2), (3, 4) })
                {
                    tris.Add(a + p); tris.Add(b + p); tris.Add(b + q);
                    tris.Add(a + p); tris.Add(b + q); tris.Add(a + q);
                }
            }
            Reshape();
            mesh.uv = uv;
            mesh.SetTriangles(tris, 0);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = StormFx.Band;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
        }

        private void Reshape()
        {
            Vector3 c = transform.position;
            float fade = Mathf.Clamp01((endRadius - radius) / 4f) * Mathf.Clamp01((radius - startRadius) / 0.6f + 0.4f);
            Color band = colour;
            band.a = 0.7f * fade;
            Color edge = band;
            edge.a = 0f;
            Color wall = StormFx.Core(colour);
            wall.a = 0.9f * fade;
            for (int i = 0; i <= Segments; i++)
            {
                float a = (i % Segments) * Mathf.PI * 2f / Segments;
                var dir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                // One ground sample per segment (every other frame) keeps the ring on the sand without a ray per vertex.
                if (Time.frameCount % 2 == i % 2 || heights[i] == 0f) heights[i] = BossFx.Ground(c + dir * radius, 3f, 6f).y - c.y + 0.06f;
                float y = heights[i];
                verts[i * 5] = dir * (radius + Band * 0.5f) + Vector3.up * y;
                verts[i * 5 + 1] = dir * radius + Vector3.up * y;
                verts[i * 5 + 2] = dir * Mathf.Max(0f, radius - Band * 0.5f) + Vector3.up * y;
                verts[i * 5 + 3] = dir * radius + Vector3.up * y;
                verts[i * 5 + 4] = dir * radius + Vector3.up * (y + Wall);
                colours[i * 5] = edge;
                colours[i * 5 + 1] = band;
                colours[i * 5 + 2] = edge;
                colours[i * 5 + 3] = wall;
                colours[i * 5 + 4] = wall;
            }
            mesh.vertices = verts;
            mesh.colors = colours;
            mesh.RecalculateBounds();
        }

        private void Update()
        {
            radius += speed * Time.deltaTime;
            Reshape();
            Vector3 centre = transform.position;
            if (glowLight != null) glowLight.range = radius * 2f + 6f;
            // A few short arcs stand up from the wall: each holds its shape for its short life.
            if (Time.time >= nextArc)
            {
                nextArc = Time.time + 0.07f;
                float a = Random.value * Mathf.PI * 2f;
                Vector3 foot = centre + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * radius;
                foot.y = BossFx.Ground(foot, 3f, 6f).y + 0.1f;
                LightningBolt.Strike(null, colour, foot, foot + Vector3.up * Random.Range(0.9f, 1.6f) + Random.insideUnitSphere * 0.3f,
                    0.07f, 0.16f, false, null, null, false);
            }
            OilField.IgniteRing(centre, radius, 0.8f, owner);
            foreach (FuelPool pool in new List<FuelPool>(FuelPool.All))
            {
                if (pool == null || pool.Burning) continue;
                Vector3 d = pool.transform.position - centre;
                d.y = 0f;
                if (Mathf.Abs(d.magnitude - radius) < pool.Radius + 0.5f) pool.Ignite(owner);
            }
            if (!hit && BossFx.PlayerGrounded && Mathf.Abs(BossFx.FlatDistanceToPlayer(centre) - radius) < 0.8f)
            {
                hit = BossFx.HurtPlayer(damage, owner);
                if (hit) SpikeRing.PlayerKnock(centre, 2f);
            }
            if (radius >= endRadius) Destroy(gameObject);
        }

        private void OnDestroy()
        {
            if (mesh != null) Destroy(mesh);
        }
    }

    /// <summary>
    /// A patch of ground crackling with current (the Thunder Charge's trail, Conduit's pools): a glowing disc on the
    /// sand with a slow pulse and an arc now and then. It stings anyone standing in it and lights oil it touches.
    /// </summary>
    public sealed class ArcPatch : MonoBehaviour
    {
        private const int Rim = 20;
        private Color colour;
        private float radius, life, age, damage, nextSting, nextArc;
        private GameObject owner;
        private Mesh mesh;
        private Color[] colours;

        public static ArcPatch Spawn(Material arc, Color colour, Vector3 ground, float radius, float life, float damage, GameObject owner)
        {
            var go = new GameObject("Arc Patch");
            go.transform.position = ground;
            var patch = go.AddComponent<ArcPatch>();
            patch.colour = colour;
            patch.radius = radius;
            patch.life = life;
            patch.damage = damage;
            patch.owner = owner;
            patch.Build(go);
            StormFx.IgniteAt(ground, radius, owner);
            return patch;
        }

        private void Build(GameObject go)
        {
            // A disc draped on the ground: bright in the middle (band texture's middle), fading to the rim.
            Vector3 c = transform.position;
            var verts = new Vector3[Rim + 1];
            var uv = new Vector2[Rim + 1];
            colours = new Color[Rim + 1];
            verts[0] = Vector3.up * 0.05f;
            uv[0] = new Vector2(0.5f, 0.5f);
            var tris = new int[Rim * 3];
            for (int i = 0; i < Rim; i++)
            {
                float a = i * Mathf.PI * 2f / Rim;
                Vector3 p = c + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * radius;
                verts[i + 1] = new Vector3(p.x - c.x, BossFx.Ground(p, 1.5f, 3f).y - c.y + 0.05f, p.z - c.z);
                uv[i + 1] = new Vector2(0.5f, 0f);
                tris[i * 3] = 0;
                tris[i * 3 + 1] = 1 + (i + 1) % Rim;
                tris[i * 3 + 2] = 1 + i;
            }
            mesh = new Mesh { name = "Arc Patch", vertices = verts, uv = uv, triangles = tris };
            mesh.RecalculateBounds();
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = StormFx.Band;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
        }

        private void Update()
        {
            age += Time.deltaTime;
            if (age >= life)
            {
                Destroy(gameObject);
                return;
            }
            float fade = Mathf.Clamp01(age / 0.2f) * Mathf.Clamp01((life - age) / 0.6f);
            Color c = colour;
            c.a = (0.45f + 0.15f * Mathf.Sin(age * 9f)) * fade;
            for (int i = 0; i < colours.Length; i++) colours[i] = c;
            mesh.colors = colours;
            Vector3 centre = transform.position;
            if (Time.time >= nextArc)
            {
                nextArc = Time.time + Random.Range(0.25f, 0.45f);
                Vector3 a = centre + (Vector3)(Random.insideUnitCircle * radius * 0.8f).XZ() + Vector3.up * 0.1f;
                LightningBolt.Strike(null, colour, a, a + Vector3.up * Random.Range(0.5f, 1.1f) + Random.insideUnitSphere * 0.35f,
                    0.06f, 0.18f, false, null, null, false);
            }
            if (Time.time >= nextSting && BossFx.PlayerGrounded && BossFx.FlatDistanceToPlayer(centre) < radius
                && Mathf.Abs(BossFx.PlayerFeet.y - centre.y) < 1.2f)
            {
                nextSting = Time.time + 0.6f;
                if (BossFx.HurtPlayer(damage, owner)) Sfx.PlayAt("electric_sizzle", centre, 0.6f, 1.3f, 20f);
            }
        }

        private void OnDestroy()
        {
            if (mesh != null) Destroy(mesh);
        }
    }
}
