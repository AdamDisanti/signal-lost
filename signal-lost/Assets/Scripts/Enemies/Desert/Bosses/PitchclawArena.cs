using System.Collections;
using System.Collections.Generic;
using SignalLost.Audio;
using SignalLost.Combat;
using SignalLost.Effects;
using UnityEngine;

namespace SignalLost.Enemies.Desert
{
    /// <summary>
    /// The Buried Hull sump as Pitchclaw's storm forge changes it (docs/desert-boss-rework.md, 12-06; the oil field and
    /// the burning phases 12-06 evening, docs/design.md). Built by DesertDunesStory.BuildFuelSump; Pitchclaw finds it with
    /// <see cref="Near"/>.
    /// <list type="bullet">
    /// <item><b>Its entrance</b>: the wells burst. Oil gushes up and floods the sump out from the buried tank (an
    /// <see cref="OilField"/> of touching cells, leaving dry lanes), the storm clouds roll in, and lightning starts
    /// striking the rim, lighting the oil it lands in.</item>
    /// <item><b>Hull plates</b> in the sand conduct: Overcharge lights them up, then shocks anyone standing on one.</item>
    /// <item><b>Lightning rods</b> (<see cref="LightningRod"/>) soak up the boss's lightning; shoot a charged one while the
    /// boss is close and the bolt hits it instead.</item>
    /// <item><b>Phase 2</b>: the tank bursts (more oil) and a great bolt sets the flood alight: the fire runs through
    /// every touching cell. <b>Phase 3</b>: lightning fells the derrick, which lands as a ramp up to the far catwalk
    /// and ruptures a burning gusher where it falls. <b>Phase 4</b>: full storm, and waves of fire keep running out
    /// through the oil from under the boss. Burnt oil wells back while the fight lasts; on its death the fires die.</item>
    /// </list>
    /// </summary>
    public sealed class PitchclawArena : MonoBehaviour
    {
        private static readonly List<PitchclawArena> Active = new List<PitchclawArena>();

        [SerializeField] private Transform centre;
        [SerializeField] private Renderer[] plates = System.Array.Empty<Renderer>();
        [SerializeField] private LightningRod[] rods = System.Array.Empty<LightningRod>();
        [Tooltip("Pivots at the derrick's foot: phase 3 swings it down about its local X by fallAngle.")]
        [SerializeField] private Transform derrick;
        [SerializeField] private float fallAngle = 82f;
        [SerializeField] private Transform tank;
        [Tooltip("The oil wells: geysers spout here as the sump floods.")]
        [SerializeField] private Transform[] floodSpots = System.Array.Empty<Transform>();
        [SerializeField] private Material poolMaterial;
        [SerializeField] private Material arcMaterial;
        [SerializeField] private FireStyle fire = new FireStyle { damage = 8f, duration = 6f, smoke = 0.6f };
        [SerializeField] private ArenaSky sky;
        [Header("Oil field (12-06 evening)")]
        [Tooltip("The scene's oil puddles (they start as oil). Empty: the sibling group named Oil is used.")]
        [SerializeField] private Renderer[] puddles = System.Array.Empty<Renderer>();
        [SerializeField, Min(0)] private int oilCells = 70;
        [SerializeField, Min(5f)] private float oilRadius = 22f;
        [Tooltip("Seconds the opening flood takes to cover the sump.")]
        [SerializeField, Min(1f)] private float floodSeconds = 7f;

        private OilField oil;
        private FireEffect gusher;
        private Material plateGlow;
        private Color plateBase;
        private Quaternion derrickRest;
        private int phaseShown = 1;
        private bool begun, storming;
        private float nextStrike, nextWave;
        private GameObject boss;

        public static PitchclawArena Near(Vector3 point)
        {
            foreach (PitchclawArena a in Active)
                if (a != null && (a.Centre - point).sqrMagnitude < 60f * 60f) return a;
            return null;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Active.Clear();

        public Vector3 Centre => centre != null ? centre.position : transform.position;
        public IReadOnlyList<LightningRod> Rods => rods;
        public bool DerrickDown { get; private set; }

        private void Awake()
        {
            if (derrick != null) derrickRest = derrick.localRotation;
            foreach (Renderer plate in plates)
            {
                if (plate == null) continue;
                if (plateGlow == null)
                {
                    plateGlow = new Material(plate.sharedMaterial) { name = "Hull Plate (charged)" };
                    plateGlow.EnableKeyword("_EMISSION");
                    plateBase = plateGlow.HasProperty("_EmissionColor") ? plateGlow.GetColor("_EmissionColor") : Color.black;
                }
                plate.sharedMaterial = plateGlow;
            }
        }

        private void OnEnable() => Active.Add(this);
        private void OnDisable() => Active.Remove(this);

        /// <summary>The plates' charge, 0 (dead) to 1 (about to shock).</summary>
        public void SetPlateCharge(float charge, Color colour)
        {
            if (plateGlow == null) return;
            float flicker = charge > 0f ? 0.75f + 0.25f * Random.value : 1f;
            plateGlow.SetColor("_EmissionColor", Color.Lerp(plateBase, colour * 4f, charge * flicker));
        }

        /// <summary>True if the player stands on a hull plate.</summary>
        public bool PlayerOnPlate()
        {
            if (!BossFx.PlayerGrounded) return false;
            Vector3 feet = BossFx.PlayerFeet;
            foreach (Renderer plate in plates)
            {
                if (plate == null) continue;
                Bounds b = plate.bounds;
                if (feet.x > b.min.x && feet.x < b.max.x && feet.z > b.min.z && feet.z < b.max.z && Mathf.Abs(feet.y - b.max.y) < 0.6f) return true;
            }
            return false;
        }

        /// <summary>Shocks the plates: a few arcs jump from each.</summary>
        public void ShockPlates(Color colour)
        {
            foreach (Renderer plate in plates)
            {
                if (plate == null) continue;
                Bounds b = plate.bounds;
                for (int i = 0; i < 2; i++)
                {
                    Vector3 a = new Vector3(Random.Range(b.min.x, b.max.x), b.max.y + 0.05f, Random.Range(b.min.z, b.max.z));
                    LightningBolt.Strike(arcMaterial, colour, a, a + Random.insideUnitSphere * 1.2f + Vector3.up * 1.2f, 0.12f, 0.25f, i == 0);
                }
            }
            Sfx.PlayAt("electric_sizzle", Centre, 1f, 0.5f, 70f);
        }

        /// <summary>Lightning landed at a point: rods near it soak up charge.</summary>
        public void Struck(Vector3 point)
        {
            foreach (LightningRod rod in rods)
                if (rod != null && (rod.Tip - point).sqrMagnitude < 14f * 14f) rod.Charge();
        }

        /// <summary>The oil field (laid the first time it's asked for).</summary>
        public OilField Oil
        {
            get
            {
                if (oil != null) return oil;
                var go = new GameObject("Oil Field");
                go.transform.SetParent(transform, false);
                oil = go.AddComponent<OilField>();
                var found = new List<Renderer>(puddles);
                found.RemoveAll(r => r == null);
                if (found.Count == 0 && transform.parent != null && transform.parent.Find("Oil") is Transform group)
                    foreach (Renderer r in group.GetComponentsInChildren<Renderer>())
                        if (r.name.Contains("Oil Pool") || r.name.Contains("Tank Spill")) found.Add(r);
                Material material = found.Count > 0 ? found[0].sharedMaterial : poolMaterial;
                var wells = new List<Vector3>();
                foreach (Transform spot in floodSpots)
                    if (spot != null) wells.Add(spot.position);
                if (tank != null) wells.Add(Vector3.Lerp(tank.position, Centre, 0.3f));
                // Three dry lanes out from the middle (a third of the way round from the tank each): ways across.
                float tankAngle = 0f;
                if (tank != null)
                {
                    Vector3 d = tank.position - Centre;
                    tankAngle = Mathf.Atan2(d.z, d.x) * Mathf.Rad2Deg;
                }
                var lanes = new[] { tankAngle + 60f, tankAngle + 180f, tankAngle + 300f };
                oil.Lay(material, Centre, oilRadius, oilCells, found, wells, lanes, 2.6f, Mathf.RoundToInt(Centre.x * 7f + Centre.z * 13f));
                oil.RefillSeconds = 10f;
                return oil;
            }
        }

        /// <summary>Pitchclaw comes out: the wells burst and oil floods the sump, and the storm gathers.</summary>
        public void Begin(GameObject owner)
        {
            if (begun) return;
            begun = true;
            boss = owner;
            Oil.Owner = owner;
            Oil.Flowing = true;
            Vector3 from = tank != null ? Vector3.Lerp(tank.position, Centre, 0.3f) : Centre;
            Oil.Erupt(from, floodSeconds);
            StartCoroutine(Geysers(floodSeconds + 1f));
            MiniBossHud.Message("The wells burst! Oil floods the sump.", new Color(0.9f, 0.8f, 1f), 2.5f);
            Sfx.PlayAt("car_explode", from, 1f, 0.45f, 90f);
            CameraShake.Add(0.5f);
            if (sky != null) sky.Set(0.45f);
            storming = true;
            nextStrike = Time.time + 3f;
        }

        public void OnPhase(int phase, GameObject owner)
        {
            if (phase <= phaseShown) return;
            if (!begun) Begin(owner);
            for (int p = phaseShown + 1; p <= phase; p++)
            {
                if (p == 2) StartCoroutine(Ablaze(owner));
                else if (p == 3) StartCoroutine(Topple(owner));
                else if (p == 4) Storm(owner);
            }
            phaseShown = phase;
        }

        public void ResetArena()
        {
            StopAllCoroutines();
            phaseShown = 1;
            begun = false;
            storming = false;
            DerrickDown = false;
            if (derrick != null) derrick.localRotation = derrickRest;
            if (oil != null) oil.ResetField();
            if (gusher != null) Destroy(gusher.gameObject);
            SetPlateCharge(0f, Color.white);
            foreach (LightningRod rod in rods)
                if (rod != null) rod.Drain();
            if (sky != null) sky.Set(0f);
        }

        /// <summary>The boss is beaten: the storm clears and the fires die down (the felled derrick stays down).</summary>
        public void Calm()
        {
            StopAllCoroutines();
            storming = false;
            if (sky != null) sky.Set(0f);
            SetPlateCharge(0f, Color.white);
            if (oil != null) oil.DieOut();
            if (gusher != null) gusher.Extinguish();
        }

        /// <summary>Oil spouting from the wells while the sump floods.</summary>
        private IEnumerator Geysers(float seconds)
        {
            float end = Time.time + seconds;
            var oilColour = new Color(0.04f, 0.035f, 0.04f, 0.9f);
            while (Time.time < end)
            {
                foreach (Transform spot in floodSpots)
                {
                    if (spot == null || Random.value < 0.5f) continue;
                    Vector3 at = BossFx.Ground(spot.position);
                    ParticleBurst.Spawn(ParticleBurst.Kind.Mist, at + Vector3.up * 0.2f, Vector3.up, 14, 0.9f, 11f, 12f, oilColour);
                    if (Random.value < 0.3f) Sfx.PlayAt("mud_splat", at, 0.8f, 0.5f, 40f);
                }
                yield return new WaitForSeconds(0.18f);
            }
        }

        /// <summary>Phase 2: the tank bursts and a great bolt sets the flood alight.</summary>
        private IEnumerator Ablaze(GameObject owner)
        {
            Vector3 at = tank != null ? tank.position : Centre;
            MiniBossHud.Message("The tank bursts and the storm lights the oil!", new Color(1f, 0.75f, 0.5f), 2.5f);
            Sfx.PlayAt("car_explode", at, 1f, 0.6f, 80f);
            ParticleBurst.Explosion(at + Vector3.up, 2f);
            Oil.Gush(Vector3.Lerp(at, Centre, 0.35f), 9f, false, owner);
            if (sky != null) sky.Set(0.75f);
            yield return new WaitForSeconds(1.2f);
            // The bolt lands on oil near the middle, away from the player if it can.
            Vector3 aim = Oil.NearestOil(Centre + (Centre - BossFx.PlayerFeet).normalized * 6f) ?? Centre;
            LightningBolt.Strike(arcMaterial, new Color(1f, 0.6f, 0.95f), aim + Vector3.up * 50f, aim, 1.1f, 0.6f);
            StormFx.Flash(aim + Vector3.up * 15f, new Color(1f, 0.75f, 0.9f), 90f, 6f, 0.5f);
            Sfx.PlayAt("car_explode", aim, 1f, 0.4f, 120f);
            CameraShake.Add(0.6f);
            StormFx.IgniteAt(aim, 2.5f, owner);
            Struck(aim);
        }

        private IEnumerator Topple(GameObject owner)
        {
            if (derrick == null) yield break;
            Vector3 top = derrick.position + derrick.up * 12f;
            LightningBolt.Strike(arcMaterial, new Color(1f, 0.4f, 1f), top + Vector3.up * 40f, top, 0.9f, 0.5f);
            Sfx.PlayAt("car_explode", top, 1f, 0.5f, 100f);
            MiniBossHud.Message("Lightning fells the derrick!", new Color(0.9f, 0.8f, 1f), 2.5f);
            yield return new WaitForSeconds(0.4f);
            Sfx.PlayAt("wood_smash", derrick.position, 1f, 0.4f, 80f);
            Quaternion down = derrickRest * Quaternion.Euler(fallAngle, 0f, 0f);
            float t = 0f;
            while (t < 1f)
            {
                t = Mathf.Min(1f, t + Time.deltaTime / 1.6f);
                derrick.localRotation = Quaternion.Slerp(derrickRest, down, t * t);
                yield return null;
            }
            DerrickDown = true;
            Vector3 landed = derrick.position + derrick.up * 10f;
            Sfx.PlayAt("car_crash", landed, 1f, 0.5f, 90f);
            ParticleBurst.Spawn(ParticleBurst.Kind.Sand, landed, Vector3.up, 40, 3f, 6f, 80f);
            CameraShake.Add(0.7f);
            if (BossFx.FlatDistanceToPlayer(landed) < 4f) BossFx.HurtPlayer(20f, owner);
            // The rig's wellhead ruptures where it fell: a pillar of burning oil that keeps feeding the fire.
            Vector3 well = BossFx.Ground(derrick.position + derrick.up * 4f);
            MiniBossHud.Message("The wellhead ruptures: a burning gusher!", new Color(1f, 0.6f, 0.3f), 2.5f);
            if (gusher != null) Destroy(gusher.gameObject);
            gusher = FireEffect.Spawn(well, 1.6f, 9f, 0f, transform, null, 0.8f, 1.4f);
            Oil.Gush(well, 8f, true, owner);
            Oil.RefillSeconds = 7f;
            StartCoroutine(Gushing(well, owner));
        }

        /// <summary>The burning gusher: spouts of flame, and burning oil raining round it that re-lights the cells it lands on.</summary>
        private IEnumerator Gushing(Vector3 well, GameObject owner)
        {
            while (gusher != null)
            {
                ParticleBurst.Spawn(ParticleBurst.Kind.Fireball, well + Vector3.up * 1.5f, Vector3.up, 6, 1.4f, 10f, 15f);
                if (Random.value < 0.4f)
                {
                    Vector3 drop = BossFx.Ground(well + (Vector3)(Random.insideUnitCircle * 9f).XZ());
                    ParticleBurst.Spawn(ParticleBurst.Kind.Fireball, drop + Vector3.up * 0.3f, Vector3.up, 4, 0.8f, 3f, 40f);
                    StormFx.IgniteAt(drop, 1f, owner);
                    if (BossFx.FlatDistanceToPlayer(drop) < 1.5f) BossFx.HurtPlayer(8f, owner);
                }
                if (BossFx.FlatDistanceToPlayer(well) < 2.2f) BossFx.HurtPlayer(6f, owner);
                yield return new WaitForSeconds(0.35f);
            }
        }

        private void Storm(GameObject owner)
        {
            storming = true;
            if (sky != null) sky.Set(1f);
            Oil.RefillSeconds = 5f;
            nextWave = Time.time + 2f;
            MiniBossHud.Message("The storm breaks over the sump! Fire races through the oil.", new Color(0.9f, 0.7f, 1f), 2.5f);
            foreach (FuelPool pool in new List<FuelPool>(FuelPool.All))
                if (pool != null && (pool.transform.position - Centre).sqrMagnitude < 40f * 40f) pool.Ignite(owner);
        }

        private void Update()
        {
            if (!storming) return;
            // Phase 4: a wave of fire runs out through the oil from under the boss every few seconds.
            if (phaseShown >= 4 && boss != null && Time.time >= nextWave && oil != null)
            {
                nextWave = Time.time + Random.Range(6f, 9f);
                if (oil.NearestOil(boss.transform.position, 10f) is Vector3 under)
                {
                    ParticleBurst.Spawn(ParticleBurst.Kind.Fireball, under + Vector3.up * 0.5f, Vector3.up, 12, 1.4f, 6f, 40f);
                    Sfx.PlayAt("fire_crackle", under, 1f, 0.8f, 60f);
                    StormFx.IgniteAt(under, 1.5f, boss);
                }
            }
            if (Time.time < nextStrike) return;
            // Ambient lightning, more often each phase: strikes the rim of the arena (lighting the oil it lands in), now and
            // then a rod (charging it).
            nextStrike = Time.time + (phaseShown >= 4 ? Random.Range(1.2f, 3f) : phaseShown >= 2 ? Random.Range(2.5f, 5f) : Random.Range(4.5f, 8f));
            Vector3 at;
            if (rods.Length > 0 && Random.value < 0.3f && rods[Random.Range(0, rods.Length)] is LightningRod rod && rod != null) at = rod.Tip;
            else
            {
                Vector2 r = Random.insideUnitCircle.normalized * Random.Range(12f, 24f);
                at = BossFx.Ground(Centre + new Vector3(r.x, 0f, r.y));
                // Never right on the player.
                if (BossFx.FlatDistanceToPlayer(at) < 4f) at = BossFx.Ground(Centre - new Vector3(r.x, 0f, r.y));
            }
            Color c = phaseShown >= 4 ? new Color(0.85f, 0.9f, 1f) : new Color(0.75f, 0.6f, 1f);
            LightningBolt.Strike(arcMaterial, c, at + Vector3.up * 45f + Random.insideUnitSphere * 6f, at, 0.7f, 0.4f);
            StormFx.Flash(at + Vector3.up * 20f, c, 80f, 3f, 0.3f);
            Sfx.PlayAt("car_explode", at, 0.5f, 0.35f, 120f);
            StormFx.IgniteAt(at, 1.5f, boss);
            Struck(at);
        }
    }
}
