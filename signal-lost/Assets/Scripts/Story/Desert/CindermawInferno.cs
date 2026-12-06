using System.Collections;
using System.Collections.Generic;
using SignalLost.Audio;
using SignalLost.Combat;
using SignalLost.Effects;
using SignalLost.Player;
using UnityEngine;

namespace SignalLost.Story
{
    /// <summary>
    /// The Causeway Ruins on fire (docs/desert-revamp.md, 12-05; Lawson: "when cinder maw spawns make the environment
    /// reflect that. add fire effects and lava over the track", then "this lava looks horrible. I want it replaced with a
    /// proper fluid looking puddle"). Built hidden over the loop: puddles of molten lava on the road (domed puddle meshes
    /// with the Molten Lava shader: churning, crust plates, glowing cracks; leaving lanes between them, and two runs right
    /// across it by the tunnel) and fire points along the road's ruins, ramps and banks. <see cref="Erupt"/> (in Cindermaw's entrance) spills the lava out from the tunnel down the track, sets the
    /// fire points burning and turns the sky red: the sun goes low and orange, ash haze rolls in. Lava burns whatever drives
    /// or walks through it (the kart's armour in the kart). <see cref="Cool"/> (Cindermaw beaten) lets it crust over black
    /// and the sky clear.
    /// </summary>
    public sealed class CindermawInferno : MonoBehaviour
    {
        [Tooltip("The lava pools flooding the track (all but a weaving safe line), hidden until the eruption.")]
        [SerializeField] private Renderer[] pools = System.Array.Empty<Renderer>();
        [Tooltip("Spots that burn while it's on (the tyre walls, ramps, berms).")]
        [SerializeField] private Transform[] firePoints = System.Array.Empty<Transform>();
        [SerializeField, Min(0f)] private float damagePerSecond = 14f;
        [Tooltip("The Molten Lava material every puddle shares (a copy is made at runtime, then cooled).")]
        [SerializeField] private Material lavaMaterial;
        [SerializeField] private Color lavaHot = new Color(1f, 0.42f, 0.08f), lavaBright = new Color(1f, 0.78f, 0.25f), crust = new Color(0.13f, 0.08f, 0.06f);
        [SerializeField] private Color skySun = new Color(1f, 0.45f, 0.25f), skyFog = new Color(0.45f, 0.16f, 0.08f), skyAmbient = new Color(0.55f, 0.25f, 0.18f);

        public bool Active { get; private set; }
        public bool Cooled { get; private set; }
        public int PoolCount => pools.Length;
        public event System.Action Erupted;

        private Material lava;
        private readonly List<Vector3> fullScale = new List<Vector3>();
        private readonly List<Light> glows = new List<Light>();
        private Light sun;
        private Color sunColour, fogColour, ambientColour;
        private float sunIntensity, fogDensity;
        private bool fogOn, saved;
        private FogMode fogMode;
        private float sky; // 0 clear, 1 inferno
        private float skyTarget;
        private float nextFire, nextBurnWarn;
        private PlayerLife player;

        private void Awake()
        {
            foreach (Renderer pool in pools)
            {
                fullScale.Add(pool != null ? pool.transform.localScale : Vector3.one);
                if (pool != null) pool.gameObject.SetActive(false);
            }
        }

        /// <summary>The lava pours out from <paramref name="source"/> along the track over <paramref name="seconds"/>.</summary>
        public void Erupt(Vector3 source, float seconds)
        {
            if (Active) return;
            Active = true;
            Cooled = false;
            SaveSky();
            skyTarget = 1f;
            PrepareLava();
            StartCoroutine(Spread(source, seconds));
            Erupted?.Invoke();
        }

        /// <summary>Finishes the eruption at once (a skipped cutscene).</summary>
        public void Complete()
        {
            if (!Active) return;
            StopAllCoroutines();
            for (int i = 0; i < pools.Length; i++)
            {
                if (pools[i] == null) continue;
                pools[i].gameObject.SetActive(true);
                pools[i].transform.localScale = fullScale[i];
            }
        }

        /// <summary>Cindermaw is beaten: the lava crusts over, the fires die, the sky clears.</summary>
        public void Cool()
        {
            if (!Active) return;
            Active = false;
            Cooled = true;
            StopAllCoroutines();
            skyTarget = 0f;
            StartCoroutine(Crust());
        }

        private void PrepareLava()
        {
            if (lava != null) return;
            // One shared copy of the lava material for every puddle (both its molten middle and its rim: the shader crusts
            // the rim itself), pulsed while it's on and cooled when it's over.
            if (lavaMaterial != null) lava = new Material(lavaMaterial) { name = "Inferno Lava" };
            foreach (Renderer pool in pools)
            {
                if (pool == null) continue;
                Material[] mats = pool.sharedMaterials;
                for (int i = 0; i < mats.Length; i++)
                {
                    if (lava == null && mats[i] != null && IsLava(mats[i])) lava = new Material(mats[i]) { name = "Inferno Lava" };
                    if (lava != null && (lavaMaterial != null || (mats[i] != null && IsLava(mats[i])))) mats[i] = lava;
                }
                pool.sharedMaterials = mats;
            }
            SetHeat(1f);
            SetLava(lavaHot);
        }

        private IEnumerator Spread(Vector3 source, float seconds)
        {
            var order = new List<int>();
            for (int i = 0; i < pools.Length; i++) if (pools[i] != null) order.Add(i);
            order.Sort((a, b) => Flat(pools[a].transform.position - source).sqrMagnitude.CompareTo(Flat(pools[b].transform.position - source).sqrMagnitude));
            float far = order.Count > 0 ? Flat(pools[order[order.Count - 1]].transform.position - source).magnitude : 1f;
            float start = Time.time;
            int next = 0;
            while (next < order.Count)
            {
                float reach = (Time.time - start) / Mathf.Max(0.01f, seconds) * far;
                while (next < order.Count && Flat(pools[order[next]].transform.position - source).magnitude <= reach)
                {
                    StartCoroutine(Swell(order[next]));
                    next++;
                }
                yield return null;
            }
        }

        private IEnumerator Swell(int index)
        {
            Renderer pool = pools[index];
            pool.gameObject.SetActive(true);
            Vector3 full = fullScale[index];
            // The flood is well over a hundred pools (12-05): a burst on every third, a crackle on every sixth.
            if (index % 3 == 0)
            {
                ParticleBurst.Spawn(ParticleBurst.Kind.Fireball, pool.transform.position + Vector3.up * 0.3f, Vector3.up, 10, 1.6f, 7f, 40f);
                ParticleBurst.Spawn(ParticleBurst.Kind.Smoke, pool.transform.position + Vector3.up * 0.5f, Vector3.up, 6, 2.2f, 2.5f, 50f);
            }
            if (index % 6 == 0) Sfx.PlayAt("fire_crackle", pool.transform.position, 0.6f, Random.Range(0.8f, 1.1f), 60f);
            for (float t = 0f; t < 0.7f; t += Time.deltaTime)
            {
                float k = Mathf.SmoothStep(0f, 1f, t / 0.7f);
                pool.transform.localScale = new Vector3(full.x * k, full.y, full.z * k);
                yield return null;
            }
            pool.transform.localScale = full;
        }

        private IEnumerator Crust()
        {
            for (float t = 0f; t < 4f; t += Time.deltaTime)
            {
                SetHeat(1f - t / 4f);
                if (!HasHeat) SetLava(Color.Lerp(lavaHot, crust, t / 4f));
                yield return null;
            }
            SetHeat(0f);
            if (!HasHeat) SetLava(crust);
            foreach (Light glow in glows) if (glow != null) Destroy(glow.gameObject);
            glows.Clear();
        }

        private void Update()
        {
            // The sky follows (both ways, over a few seconds).
            if (saved && !Mathf.Approximately(sky, skyTarget))
            {
                sky = Mathf.MoveTowards(sky, skyTarget, Time.deltaTime / 3f);
                ApplySky(sky);
            }
            if (!Active) return;

            // The lava seethes.
            float pulse = 0.5f + 0.5f * Mathf.Sin(Time.time * 2.3f);
            if (HasHeat) lava.SetFloat("_Glow", 1.6f + pulse * 0.5f);
            else SetLava(Color.Lerp(lavaHot, lavaBright, pulse * 0.6f));
            for (int g = 0; g < glows.Count; g++) if (glows[g] != null) glows[g].intensity = 3.2f + Mathf.PerlinNoise(Time.time * 4f, g * 7.3f) * 2.5f;

            // Fire: flames off the lava and the burning barriers, sparks and smoke.
            if (Time.time >= nextFire)
            {
                nextFire = Time.time + 0.06f;
                if (Random.value < 0.55f && pools.Length > 0)
                {
                    Renderer pool = pools[Random.Range(0, pools.Length)];
                    if (pool != null && pool.gameObject.activeSelf)
                    {
                        Bounds b = pool.bounds;
                        Vector3 at = new Vector3(Random.Range(b.min.x, b.max.x), b.max.y + 0.1f, Random.Range(b.min.z, b.max.z));
                        ParticleBurst.Spawn(ParticleBurst.Kind.Fireball, at, Vector3.up, 2, Random.Range(0.5f, 1.1f), 3.5f, 20f);
                        if (Random.value < 0.15f) ParticleBurst.Spawn(ParticleBurst.Kind.Smoke, at + Vector3.up, Vector3.up, 1, 2.5f, 2f, 30f, new Color(0.15f, 0.1f, 0.08f, 0.6f));
                    }
                }
                else if (firePoints.Length > 0)
                {
                    Transform point = firePoints[Random.Range(0, firePoints.Length)];
                    if (point != null)
                    {
                        Vector3 at = point.position + new Vector3(Random.Range(-1f, 1f), 0.6f, Random.Range(-1f, 1f));
                        ParticleBurst.Spawn(ParticleBurst.Kind.Fireball, at, Vector3.up, 3, Random.Range(0.6f, 1.3f), 4.5f, 18f);
                        if (Random.value < 0.3f) ParticleBurst.Spawn(ParticleBurst.Kind.Sparks, at + Vector3.up, Vector3.up, 4, 0.12f, 6f, 40f, new Color(1f, 0.6f, 0.2f));
                    }
                }
            }
            Burn(Time.deltaTime);
        }

        // Lava burns the kart (its armour) or a player on foot.
        private void Burn(float dt)
        {
            if (damagePerSecond <= 0f) return;
            KartVehicle kart = KartVehicle.Driving;
            Vector3 at;
            if (kart != null) at = kart.transform.position;
            else
            {
                if (player == null) player = FindAnyObjectByType<PlayerLife>();
                if (player == null) return;
                at = player.transform.position;
            }
            if (!InLava(at)) return;
            if (kart != null) kart.TakeHit(damagePerSecond * dt);
            else player.Health.TakeDamage(damagePerSecond * dt, gameObject);
            if (Random.value < dt * 12f) ParticleBurst.Spawn(ParticleBurst.Kind.Fireball, at + Vector3.up * 0.4f, Vector3.up, 2, 0.5f, 3f, 30f);
            if (Time.time >= nextBurnWarn)
            {
                nextBurnWarn = Time.time + 2.5f;
                Sfx.PlayAt("fire_crackle", at, 0.7f, 1.3f, 20f);
                SignalLost.Enemies.Desert.MiniBossHud.Message("LAVA! Get off it!", new Color(1f, 0.5f, 0.2f), 1.2f);
            }
        }

        /// <summary>Whether a point is over a lava pool (each pool is a blob about its scale's size).</summary>
        public bool InLava(Vector3 point)
        {
            if (!Active) return false;
            foreach (Renderer pool in pools)
            {
                if (pool == null || !pool.gameObject.activeSelf) continue;
                Transform t = pool.transform;
                Vector3 local = t.InverseTransformPoint(point);
                if (Mathf.Abs(local.y) > 2.5f / Mathf.Max(0.01f, t.lossyScale.y)) continue;
                if (local.x * local.x + local.z * local.z <= 0.8f) return true; // the blob's radius is about 1 (local)
            }
            return false;
        }

        // ---------- The sky ----------

        private void SaveSky()
        {
            if (saved) return;
            saved = true;
            sun = RenderSettings.sun;
            if (sun == null)
                foreach (Light light in FindObjectsByType<Light>(FindObjectsSortMode.None))
                    if (light.type == LightType.Directional && (sun == null || light.intensity > sun.intensity)) sun = light;
            if (sun != null)
            {
                sunColour = sun.color;
                sunIntensity = sun.intensity;
            }
            fogOn = RenderSettings.fog;
            fogColour = RenderSettings.fogColor;
            fogDensity = RenderSettings.fogDensity;
            fogMode = RenderSettings.fogMode;
            ambientColour = RenderSettings.ambientLight;
            // A few glowing lights over the biggest pools.
            var biggest = new List<Renderer>(pools);
            biggest.RemoveAll(p => p == null);
            biggest.Sort((a, b) => b.transform.localScale.x.CompareTo(a.transform.localScale.x));
            for (int i = 0; i < biggest.Count && i < 8; i++)
            {
                var glow = new GameObject("Lava Glow").AddComponent<Light>();
                glow.transform.SetParent(transform, false);
                glow.transform.position = biggest[i].transform.position + Vector3.up * 2f;
                glow.type = LightType.Point;
                glow.color = new Color(1f, 0.45f, 0.15f);
                glow.range = 16f;
                glow.intensity = 0f;
                glow.shadows = LightShadows.None;
                glows.Add(glow);
            }
        }

        private void ApplySky(float k)
        {
            if (sun != null)
            {
                sun.color = Color.Lerp(sunColour, skySun, k);
                sun.intensity = Mathf.Lerp(sunIntensity, sunIntensity * 0.75f, k);
            }
            RenderSettings.ambientLight = Color.Lerp(ambientColour, skyAmbient, k);
            if (k > 0.001f)
            {
                RenderSettings.fog = true;
                if (!fogOn) RenderSettings.fogMode = FogMode.ExponentialSquared;
                RenderSettings.fogColor = Color.Lerp(fogOn ? fogColour : skyFog, skyFog, k);
                RenderSettings.fogDensity = Mathf.Lerp(fogOn ? fogDensity : 0f, Mathf.Max(fogDensity, 0.009f), k);
            }
            else
            {
                RenderSettings.fog = fogOn;
                RenderSettings.fogMode = fogMode;
                RenderSettings.fogColor = fogColour;
                RenderSettings.fogDensity = fogDensity;
            }
            if (!Active) foreach (Light glow in glows) if (glow != null) glow.intensity *= k;
        }

        private bool HasHeat => lava != null && lava.HasProperty("_Heat");

        /// <summary>The lava's heat now (1 molten, 0 crusted over); for tests.</summary>
        public float Heat => HasHeat ? lava.GetFloat("_Heat") : (Cooled ? 0f : 1f);

        private void SetHeat(float heat)
        {
            if (HasHeat) lava.SetFloat("_Heat", Mathf.Clamp01(heat));
        }

        private void SetLava(Color colour)
        {
            if (HasHeat) return;
            if (lava == null) return;
            lava.color = colour;
            if (lava.HasProperty("_BaseColor")) lava.SetColor("_BaseColor", colour);
        }

        private static bool IsLava(Material m) => m.name.Contains("Lava") && !m.name.Contains("Crust");

        private static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);

        private void OnDestroy()
        {
            // Leave the scene's sky as it was (play mode ending mid-fight).
            if (saved && sky > 0f) ApplySky(0f);
        }

        // ---------- For tests ----------

        public bool SkyRed => saved && sky > 0.5f;
        public int PoolsShowing { get { int n = 0; foreach (Renderer p in pools) if (p != null && p.gameObject.activeSelf) n++; return n; } }
        public Vector3 PoolCentre(int index) => pools[index].transform.position;
    }
}
