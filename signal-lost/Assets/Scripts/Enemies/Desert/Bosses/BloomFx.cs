using System.Collections.Generic;
using SignalLost.Audio;
using SignalLost.Combat;
using SignalLost.Effects;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;

namespace SignalLost.Enemies.Desert
{
    /// <summary>
    /// A briar hedge (Briarwing, the bloom wyvern; docs/desert-boss-rework.md, 12-06): a line of thorns grown out of the
    /// sand with a neon vine along its top. It blocks the way (players and the boss's NavMesh), stings anyone who
    /// brushes it, and can be shot or burnt down. Its briar call grows hedges for a while; the Roost's own hedges stay,
    /// bloom into a maze in phase 2 and wither into thorn fields (low, stinging, no longer in the way) in phase 3.
    /// </summary>
    public sealed class BriarHedge : MonoBehaviour
    {
        private static readonly List<BriarHedge> Active = new List<BriarHedge>();

        private readonly List<Transform> thorns = new List<Transform>();
        private readonly List<Vector3> thornScale = new List<Vector3>();
        private LineRenderer vine;
        private Vector3[] vinePath;
        private float nextCrackle;
        private BoxCollider box;
        private NavMeshObstacle obstacle;
        private Health health;
        private GameObject owner;
        private Color neon;
        private float length, life, age, grow = 1f, nextSting, damage;
        private bool withered, dying;

        public static IReadOnlyList<BriarHedge> All => Active;
        public bool Withered => withered;
        public float Length => length;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Active.Clear();

        /// <summary>
        /// Grows a hedge <paramref name="length"/> metres long through <paramref name="centre"/> (on the ground) along
        /// <paramref name="along"/>. Life 0 keeps it until it's cut down or withers.
        /// </summary>
        public static BriarHedge Spawn(Mesh spike, Material thorn, Material neonMaterial, Color neon, Vector3 centre, Vector3 along, float length,
            float life, float damage, float toughness, GameObject owner, Transform parent = null)
        {
            along.y = 0f;
            if (along.sqrMagnitude < 0.001f) along = Vector3.right;
            var go = new GameObject("Briar Hedge");
            if (parent != null) go.transform.SetParent(parent, true);
            go.transform.SetPositionAndRotation(centre, Quaternion.LookRotation(Vector3.Cross(along.normalized, Vector3.up), Vector3.up));
            var hedge = go.AddComponent<BriarHedge>();
            hedge.length = length;
            hedge.life = life;
            hedge.damage = damage;
            hedge.owner = owner;
            hedge.neon = neon;
            hedge.Build(spike, thorn, neonMaterial, toughness);
            return hedge;
        }

        private void Build(Mesh spike, Material thorn, Material neonMaterial, float toughness)
        {
            // Local X runs along the hedge, Z across it.
            int count = Mathf.Max(3, Mathf.RoundToInt(length / 0.55f));
            for (int i = 0; i < count; i++)
            {
                float x = Mathf.Lerp(-length * 0.5f, length * 0.5f, (i + Random.value * 0.6f) / count);
                Vector3 lean = new Vector3(Random.Range(-0.5f, 0.5f), 1f, Random.Range(-0.6f, 0.6f)).normalized;
                Vector3 scale = new Vector3(0.32f, 0.32f, Random.Range(1.4f, 2.3f));
                GameObject t = BossFx.Prop("Briar", spike, thorn, Vector3.zero, Quaternion.identity, scale, true, transform);
                t.transform.localPosition = new Vector3(x, -0.2f, Random.Range(-0.3f, 0.3f));
                t.transform.localRotation = Quaternion.LookRotation(lean);
                thorns.Add(t.transform);
                thornScale.Add(scale);
            }
            // Low stems lying along it, so it reads as a hedge rather than a row of spikes.
            for (float x = -length * 0.5f; x < length * 0.5f; x += 1.3f)
            {
                Vector3 scale = new Vector3(0.45f, 0.45f, 1.9f);
                GameObject t = BossFx.Prop("Briar Stem", spike, thorn, Vector3.zero, Quaternion.identity, scale, true, transform);
                t.transform.localPosition = new Vector3(x + 0.6f, 0.35f, Random.Range(-0.2f, 0.2f));
                t.transform.localRotation = Quaternion.LookRotation(new Vector3(Random.value < 0.5f ? -1f : 1f, Random.Range(-0.1f, 0.25f), Random.Range(-0.2f, 0.2f)));
                thorns.Add(t.transform);
                thornScale.Add(scale);
            }
            if (neonMaterial != null)
            {
                vine = gameObject.AddComponent<LineRenderer>();
                vine.sharedMaterial = StormFx.Tint(neonMaterial, neon);
                vine.useWorldSpace = false;
                vine.shadowCastingMode = ShadowCastingMode.Off;
                vine.receiveShadows = false;
                vine.widthMultiplier = 0.09f;
                int n = Mathf.Max(4, Mathf.RoundToInt(length / 0.4f));
                vinePath = new Vector3[n + 1];
                for (int i = 0; i <= n; i++)
                {
                    float x = Mathf.Lerp(-length * 0.5f, length * 0.5f, i / (float)n);
                    vinePath[i] = new Vector3(x, 1.1f + Mathf.Sin(i * 1.7f) * 0.3f, Mathf.Sin(i * 2.3f) * 0.3f);
                }
                StormFx.Crackle(vine, vinePath, 0.14f);
            }
            box = gameObject.AddComponent<BoxCollider>();
            box.center = new Vector3(0f, 0.9f, 0f);
            box.size = new Vector3(length, 1.8f, 0.9f);
            obstacle = gameObject.AddComponent<NavMeshObstacle>();
            obstacle.shape = NavMeshObstacleShape.Box;
            obstacle.center = box.center;
            obstacle.size = box.size;
            obstacle.carving = true;
            health = gameObject.AddComponent<Health>();
            health.SetMax(Mathf.Max(1f, toughness));
            health.HideReadout = true;
            health.Died += OnCut;
            grow = 0f;
            Apply();
        }

        private void OnEnable() => Active.Add(this);

        private void OnDisable() => Active.Remove(this);

        private void OnDestroy()
        {
            if (health != null) health.Died -= OnCut;
        }

        /// <summary>Withers into a thorn field: no longer in the way, still stinging underfoot.</summary>
        public void Wither()
        {
            if (withered || dying) return;
            withered = true;
            if (box != null) box.enabled = false;
            if (obstacle != null) obstacle.enabled = false;
            if (vine != null) vine.enabled = false;
            if (health != null) health.Invulnerable = true;
            for (int i = 0; i < thorns.Count; i++)
                if (thorns[i] != null) thorns[i].localRotation = Quaternion.LookRotation(new Vector3(Random.Range(-1f, 1f), 0.25f, Random.Range(-1f, 1f)));
            ParticleBurst.Spawn(ParticleBurst.Kind.Sand, transform.position + Vector3.up * 0.5f, Vector3.up, 14, 1.2f, 2f, 80f);
        }

        /// <summary>Cut down (shot, burnt) or simply gone: crumbles.</summary>
        public void Crumble()
        {
            if (dying) return;
            dying = true;
            if (box != null) box.enabled = false;
            if (obstacle != null) obstacle.enabled = false;
            ParticleBurst.Spawn(ParticleBurst.Kind.Sparks, transform.position + Vector3.up, Vector3.up, 16, 1.5f, 4f, 90f, neon);
            ParticleBurst.Spawn(ParticleBurst.Kind.Sand, transform.position + Vector3.up * 0.5f, Vector3.up, 18, 1.5f, 3f, 80f);
            Sfx.PlayAt("wood_smash", transform.position, 0.6f, 1.2f, 40f);
            age = 0f;
            life = 0.35f;
        }

        private void OnCut(Health _) => Crumble();

        private void Apply()
        {
            float h = withered ? 0.35f : 1f;
            for (int i = 0; i < thorns.Count; i++)
                if (thorns[i] != null) thorns[i].localScale = new Vector3(thornScale[i].x, thornScale[i].y, thornScale[i].z * grow * h);
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            age += dt;
            if (dying)
            {
                grow = Mathf.Clamp01(1f - age / life);
                Apply();
                if (age >= life) Destroy(gameObject);
                return;
            }
            if (grow < 1f)
            {
                grow = Mathf.Min(1f, grow + dt / 0.45f);
                Apply();
            }
            else if (withered) Apply();
            if (life > 0f && age >= life)
            {
                Crumble();
                return;
            }
            // The vine is live current (12-07): it crackles along the thorns rather than glowing still.
            if (vine != null && vine.enabled && Time.time >= nextCrackle)
            {
                nextCrackle = Time.time + Random.Range(0.03f, 0.06f);
                StormFx.Crackle(vine, vinePath, 0.14f);
                vine.widthMultiplier = Random.Range(0.05f, 0.11f);
            }
            if (Time.time < nextSting || !BossFx.PlayerAlive) return;
            // Brushing it stings; a withered field stings anyone walking through.
            Vector3 local = transform.InverseTransformPoint(BossFx.PlayerFeet);
            float reachX = length * 0.5f + 0.4f, reachZ = withered ? 0.9f : 0.85f;
            if (Mathf.Abs(local.x) < reachX && Mathf.Abs(local.z) < reachZ && local.y < (withered ? 0.8f : 2.1f) && local.y > -0.6f)
            {
                nextSting = Time.time + (withered ? 0.7f : 0.8f);
                if (BossFx.HurtPlayer(withered ? damage * 0.6f : damage, owner) && !withered)
                    SpikeRing.PlayerKnock(transform.position - transform.forward * Mathf.Sign(local.z) * 2f, 1.2f);
            }
        }
    }

    /// <summary>
    /// Spore Bloom (phase 2+): a pod spat in an arc that bursts into a pulsing neon cloud. Standing in it stings; after
    /// a few seconds it bursts, flinging thorns out flat. Shoot it first and it pops harmlessly.
    /// </summary>
    public sealed class SporeBloom : MonoBehaviour
    {
        private readonly List<Transform> blobs = new List<Transform>();
        private Mesh spike;
        private Material thorn;
        private Light glow;
        private Health health;
        private GameObject owner;
        private Color colour;
        private float radius, fuse, age, damage, burstDamage, nextSting;
        private int burstThorns;
        private bool done;

        public static SporeBloom Spawn(Mesh puff, Material puffMaterial, Mesh spike, Material thorn, Color colour, Vector3 ground, float radius, float fuse,
            float damage, float burstDamage, int burstThorns, GameObject owner)
        {
            var go = new GameObject("Spore Bloom");
            go.transform.position = ground;
            var bloom = go.AddComponent<SporeBloom>();
            bloom.spike = spike;
            bloom.thorn = thorn;
            bloom.colour = colour;
            bloom.radius = radius;
            bloom.fuse = fuse;
            bloom.damage = damage;
            bloom.burstDamage = burstDamage;
            bloom.burstThorns = burstThorns;
            bloom.owner = owner;
            Material tinted = StormFx.Tint(puffMaterial, colour);
            for (int i = 0; i < 7; i++)
            {
                Vector2 r = Random.insideUnitCircle * radius * 0.6f;
                GameObject b = BossFx.Prop("Spore", puff, tinted, ground + new Vector3(r.x, Random.Range(0.3f, 1.2f), r.y), Random.rotation,
                    Vector3.one * Random.Range(0.6f, 1.1f), false, go.transform);
                bloom.blobs.Add(b.transform);
            }
            bloom.glow = go.AddComponent<Light>();
            bloom.glow.type = LightType.Point;
            bloom.glow.color = colour;
            bloom.glow.range = radius * 3f;
            bloom.glow.intensity = 2.5f;
            bloom.glow.shadows = LightShadows.None;
            var hitbox = go.AddComponent<SphereCollider>();
            hitbox.center = Vector3.up * 0.8f;
            hitbox.radius = radius * 0.55f;
            bloom.health = go.AddComponent<Health>();
            bloom.health.SetMax(25f);
            bloom.health.HideReadout = true;
            bloom.health.Died += bloom.OnPopped;
            ParticleBurst.Spawn(ParticleBurst.Kind.Mist, ground + Vector3.up * 0.5f, Vector3.up, 20, radius, 2f, 90f, colour);
            Sfx.PlayAt("flask_glug", ground, 0.8f, 0.5f, 40f);
            return bloom;
        }

        private void OnPopped(Health _)
        {
            if (done) return;
            done = true;
            ParticleBurst.Spawn(ParticleBurst.Kind.Mist, transform.position + Vector3.up, Vector3.up, 24, radius, 3f, 120f, colour);
            Sfx.PlayAt("flask_burp", transform.position, 0.8f, 1.4f, 40f);
            Destroy(gameObject);
        }

        private void OnDestroy()
        {
            if (health != null) health.Died -= OnPopped;
        }

        private void Update()
        {
            if (done) return;
            age += Time.deltaTime;
            float k = age / fuse;
            float pulse = 1f + Mathf.Sin(Time.time * Mathf.Lerp(4f, 18f, k)) * 0.12f;
            foreach (Transform b in blobs)
                if (b != null)
                {
                    b.Rotate(Vector3.up, 40f * Time.deltaTime, Space.World);
                    b.localScale = Vector3.one * (0.8f + k * 0.6f) * pulse;
                }
            glow.intensity = Mathf.Lerp(2f, 6f, k) * pulse;
            if (Time.time >= nextSting && BossFx.FlatDistanceToPlayer(transform.position) < radius && Mathf.Abs(BossFx.PlayerFeet.y - transform.position.y) < 2.5f)
            {
                nextSting = Time.time + 0.5f;
                BossFx.HurtPlayer(damage, owner);
            }
            if (age < fuse) return;
            done = true;
            Vector3 c = transform.position + Vector3.up * 0.9f;
            for (int i = 0; i < burstThorns; i++)
            {
                float a = (i + Random.value * 0.3f) * Mathf.PI * 2f / burstThorns;
                var d = new Vector3(Mathf.Cos(a), 0.04f, Mathf.Sin(a));
                ThornShot.Fire(spike, thorn, c + d * 0.8f, d, 20f, burstDamage, owner, 3f);
            }
            ParticleBurst.Spawn(ParticleBurst.Kind.Mist, c, Vector3.up, 30, radius * 1.4f, 5f, 160f, colour);
            StormFx.Flash(c, colour, radius * 5f, 6f, 0.3f);
            Sfx.PlayAt("car_explode", c, 0.5f, 1.4f, 50f);
            Destroy(gameObject);
        }
    }
}
