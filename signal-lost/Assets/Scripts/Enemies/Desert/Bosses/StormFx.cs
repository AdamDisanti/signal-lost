using System.Collections.Generic;
using SignalLost.Audio;
using SignalLost.Effects;
using UnityEngine;
using UnityEngine.Rendering;

namespace SignalLost.Enemies.Desert
{
    /// <summary>
    /// Pitchclaw's lightning (the storm forge, docs/desert-boss-rework.md, 12-06): neon bolts, a ring of lightning running
    /// out over the ground, and patches of crackling ground. Every bolt that lands sets crude oil alight
    /// (<see cref="IgniteAt"/>), which is how its lightning and its oil work together in every phase.
    /// </summary>
    public static class StormFx
    {
        private static readonly Dictionary<Color, Material> Tinted = new Dictionary<Color, Material>();

        /// <summary>A copy of the arc material in one colour (cached).</summary>
        public static Material Tint(Material arc, Color colour)
        {
            if (arc == null) return null;
            if (Tinted.TryGetValue(colour, out Material m) && m != null) return m;
            m = new Material(arc) { name = arc.name + " (arc)" };
            m.color = colour;
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", colour);
            if (m.HasProperty("_EmissionColor")) m.SetColor("_EmissionColor", colour * 3f);
            Tinted[colour] = m;
            return m;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Tinted.Clear();

        /// <summary>Lights every unlit pool of crude oil within <paramref name="radius"/> of a point.</summary>
        public static int IgniteAt(Vector3 point, float radius, GameObject source)
        {
            int lit = 0;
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

        /// <summary>True if the player's feet are in a pool of oil (lit or not).</summary>
        public static bool PlayerInOil()
        {
            Vector3 feet = BossFx.PlayerFeet;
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
                lightSource.intensity = start * Mathf.Clamp01(1f - age / life) * (0.7f + 0.3f * Random.value);
                if (age >= life) Destroy(gameObject);
            }
        }
    }

    /// <summary>A jagged neon bolt between two points, re-forking every few hundredths of a second until it fades.</summary>
    public sealed class LightningBolt : MonoBehaviour
    {
        private LineRenderer line;
        private Vector3 from, to;
        private Transform followFrom, followTo;
        private float life, age, width, jag, nextFork;

        public static LightningBolt Strike(Material arc, Color colour, Vector3 from, Vector3 to, float width = 0.25f, float life = 0.3f,
            bool light = true, Transform followFrom = null, Transform followTo = null)
        {
            var go = new GameObject("Lightning Bolt");
            var bolt = go.AddComponent<LightningBolt>();
            bolt.line = go.AddComponent<LineRenderer>();
            bolt.line.sharedMaterial = StormFx.Tint(arc, colour);
            bolt.line.useWorldSpace = true;
            bolt.line.shadowCastingMode = ShadowCastingMode.Off;
            bolt.line.receiveShadows = false;
            bolt.line.numCapVertices = 2;
            bolt.from = from;
            bolt.to = to;
            bolt.followFrom = followFrom;
            bolt.followTo = followTo;
            bolt.width = width;
            bolt.life = life;
            bolt.jag = Mathf.Clamp(Vector3.Distance(from, to) * 0.08f, 0.15f, 1.6f);
            bolt.Fork();
            if (light) StormFx.Flash(Vector3.Lerp(from, to, 0.7f), colour, 14f, 6f, life + 0.1f);
            return bolt;
        }

        private void Fork()
        {
            if (followFrom != null) from = followFrom.position;
            if (followTo != null) to = followTo.position;
            int n = Mathf.Clamp(Mathf.CeilToInt(Vector3.Distance(from, to) / 0.8f), 4, 40);
            line.positionCount = n + 1;
            Vector3 dir = (to - from).normalized;
            Vector3 side = Vector3.Cross(dir, Mathf.Abs(dir.y) > 0.9f ? Vector3.right : Vector3.up).normalized;
            Vector3 up = Vector3.Cross(side, dir);
            for (int i = 0; i <= n; i++)
            {
                float t = i / (float)n;
                Vector3 p = Vector3.Lerp(from, to, t);
                if (i > 0 && i < n)
                {
                    float k = Mathf.Sin(t * Mathf.PI) * jag;
                    p += side * Random.Range(-k, k) + up * Random.Range(-k, k);
                }
                line.SetPosition(i, p);
            }
        }

        private void Update()
        {
            age += Time.deltaTime;
            float w = width * Mathf.Clamp01(1f - age / life) * (0.6f + 0.4f * Random.value);
            line.startWidth = w;
            line.endWidth = w * 0.6f;
            if (Time.time >= nextFork)
            {
                nextFork = Time.time + 0.04f;
                Fork();
            }
            if (age >= life) Destroy(gameObject);
        }
    }

    /// <summary>
    /// Arc Slam: a ring of lightning racing out over the ground. Hurts once if it passes the player while they're on
    /// the ground (jump it), and lights the oil it crosses.
    /// </summary>
    public sealed class ArcRing : MonoBehaviour
    {
        private const int Points = 48;
        private LineRenderer line;
        private float radius, endRadius, speed, damage;
        private bool hit;
        private GameObject owner;

        public static ArcRing Spawn(Material arc, Color colour, Vector3 centre, float startRadius, float endRadius, float speed, float damage,
            GameObject owner)
        {
            var go = new GameObject("Arc Ring");
            go.transform.position = centre + Vector3.up * 0.25f;
            var ring = go.AddComponent<ArcRing>();
            ring.line = go.AddComponent<LineRenderer>();
            ring.line.sharedMaterial = StormFx.Tint(arc, colour);
            ring.line.useWorldSpace = false;
            ring.line.loop = true;
            ring.line.positionCount = Points;
            ring.line.shadowCastingMode = ShadowCastingMode.Off;
            ring.line.receiveShadows = false;
            ring.radius = startRadius;
            ring.endRadius = endRadius;
            ring.speed = speed;
            ring.damage = damage;
            ring.owner = owner;
            var glow = go.AddComponent<Light>();
            glow.type = LightType.Point;
            glow.color = colour;
            glow.range = startRadius * 2f + 6f;
            glow.intensity = 4f;
            glow.shadows = LightShadows.None;
            Sfx.PlayAt("electric_sizzle", centre, 1f, 0.6f, 50f);
            return ring;
        }

        private void Update()
        {
            radius += speed * Time.deltaTime;
            float fade = Mathf.Clamp01((endRadius - radius) / 3f);
            line.startWidth = line.endWidth = 0.35f * Mathf.Max(0.2f, fade) * (0.7f + 0.3f * Random.value);
            for (int i = 0; i < Points; i++)
            {
                float a = i * Mathf.PI * 2f / Points;
                float r = radius + Random.Range(-0.25f, 0.25f);
                line.SetPosition(i, new Vector3(Mathf.Cos(a) * r, Random.Range(0f, 0.6f), Mathf.Sin(a) * r));
            }
            if (TryGetComponent(out Light glow)) glow.range = radius * 2f + 6f;
            Vector3 centre = transform.position;
            foreach (FuelPool pool in new List<FuelPool>(FuelPool.All))
            {
                if (pool == null || pool.Burning) continue;
                Vector3 d = pool.transform.position - centre;
                d.y = 0f;
                if (Mathf.Abs(d.magnitude - radius) < pool.Radius + 0.5f) pool.Ignite(owner);
            }
            if (!hit && BossFx.PlayerGrounded && Mathf.Abs(BossFx.FlatDistanceToPlayer(centre) - radius) < 0.9f)
            {
                hit = BossFx.HurtPlayer(damage, owner);
                if (hit) SpikeRing.PlayerKnock(centre, 2f);
            }
            if (radius >= endRadius) Destroy(gameObject);
        }
    }

    /// <summary>
    /// A patch of ground crackling with current (the Thunder Charge's trail, Conduit's pools): little arcs jump about,
    /// it stings anyone standing in it and lights oil it touches.
    /// </summary>
    public sealed class ArcPatch : MonoBehaviour
    {
        private Material arc;
        private Color colour;
        private float radius, life, age, damage, nextSting, nextArc;
        private GameObject owner;

        public static ArcPatch Spawn(Material arc, Color colour, Vector3 ground, float radius, float life, float damage, GameObject owner)
        {
            var go = new GameObject("Arc Patch");
            go.transform.position = ground;
            var patch = go.AddComponent<ArcPatch>();
            patch.arc = arc;
            patch.colour = colour;
            patch.radius = radius;
            patch.life = life;
            patch.damage = damage;
            patch.owner = owner;
            StormFx.IgniteAt(ground, radius, owner);
            return patch;
        }

        private void Update()
        {
            age += Time.deltaTime;
            if (age >= life)
            {
                Destroy(gameObject);
                return;
            }
            Vector3 c = transform.position;
            if (Time.time >= nextArc)
            {
                nextArc = Time.time + Random.Range(0.08f, 0.2f);
                Vector3 a = c + (Vector3)(Random.insideUnitCircle * radius).XZ() + Vector3.up * 0.1f;
                Vector3 b = c + (Vector3)(Random.insideUnitCircle * radius).XZ() + Vector3.up * Random.Range(0.2f, 1.2f);
                LightningBolt.Strike(arc, colour, a, b, 0.08f, 0.12f, false);
            }
            if (Time.time >= nextSting && BossFx.PlayerGrounded && BossFx.FlatDistanceToPlayer(c) < radius
                && Mathf.Abs(BossFx.PlayerFeet.y - c.y) < 1.2f)
            {
                nextSting = Time.time + 0.6f;
                if (BossFx.HurtPlayer(damage, owner)) Sfx.PlayAt("electric_sizzle", c, 0.6f, 1.3f, 20f);
            }
        }
    }
}
