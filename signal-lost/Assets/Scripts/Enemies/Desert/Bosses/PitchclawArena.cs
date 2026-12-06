using System.Collections;
using System.Collections.Generic;
using SignalLost.Audio;
using SignalLost.Combat;
using SignalLost.Effects;
using UnityEngine;

namespace SignalLost.Enemies.Desert
{
    /// <summary>
    /// The Buried Hull sump as Pitchclaw's storm forge changes it (docs/desert-boss-rework.md, 12-06). Built by
    /// DesertDunesStory.BuildFuelSump; Pitchclaw finds it with <see cref="Near"/>.
    /// <list type="bullet">
    /// <item><b>Hull plates</b> in the sand conduct: Overcharge lights them up, then shocks anyone standing on one.</item>
    /// <item><b>Lightning rods</b> (<see cref="LightningRod"/>) soak up the boss's lightning; shoot a charged one while the
    /// boss is close and the bolt hits it instead.</item>
    /// <item><b>Phase 2</b> bursts the old tank: oil floods the low ring in pools. <b>Phase 3</b>: lightning fells the
    /// derrick, which lands as a ramp up to the far catwalk. <b>Phase 4</b>: storm sky, lightning across the arena,
    /// every pool alight.</item>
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
        [Tooltip("Where the burst tank's oil pools (the low ring).")]
        [SerializeField] private Transform[] floodSpots = System.Array.Empty<Transform>();
        [SerializeField] private Material poolMaterial;
        [SerializeField] private Material arcMaterial;
        [SerializeField] private FireStyle fire = new FireStyle { damage = 8f, duration = 6f, smoke = 0.6f };
        [SerializeField] private ArenaSky sky;

        private readonly List<FuelPool> flood = new List<FuelPool>();
        private Material plateGlow;
        private Color plateBase;
        private Quaternion derrickRest;
        private int phaseShown = 1;
        private bool storming;
        private float nextStrike;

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

        public void OnPhase(int phase, GameObject boss)
        {
            if (phase <= phaseShown) return;
            for (int p = phaseShown + 1; p <= phase; p++)
            {
                if (p == 2) StartCoroutine(Flood(boss));
                else if (p == 3) StartCoroutine(Topple(boss));
                else if (p == 4) Storm(boss);
            }
            phaseShown = phase;
        }

        public void ResetArena()
        {
            StopAllCoroutines();
            phaseShown = 1;
            storming = false;
            DerrickDown = false;
            if (derrick != null) derrick.localRotation = derrickRest;
            foreach (FuelPool pool in flood)
                if (pool != null) Destroy(pool.gameObject);
            flood.Clear();
            SetPlateCharge(0f, Color.white);
            foreach (LightningRod rod in rods)
                if (rod != null) rod.Drain();
            if (sky != null) sky.Set(0f);
        }

        /// <summary>The boss is beaten: the storm clears (the felled derrick stays down).</summary>
        public void Calm()
        {
            storming = false;
            if (sky != null) sky.Set(0f);
            SetPlateCharge(0f, Color.white);
        }

        private IEnumerator Flood(GameObject boss)
        {
            Vector3 at = tank != null ? tank.position : Centre;
            MiniBossHud.Message("The old tank bursts! Oil floods the sump.", new Color(0.9f, 0.8f, 1f), 2.5f);
            Sfx.PlayAt("car_explode", at, 1f, 0.6f, 80f);
            ParticleBurst.Explosion(at + Vector3.up, 2f);
            ParticleBurst.Spawn(ParticleBurst.Kind.Smoke, at + Vector3.up * 2f, Vector3.up, 30, 2f, 3f, 70f);
            foreach (Transform spot in floodSpots)
            {
                if (spot == null) continue;
                for (int i = 0; i < 3; i++)
                {
                    FuelPool pool = FuelPool.Deposit(poolMaterial, fire, BossFx.Ground(spot.position + (Vector3)(Random.insideUnitCircle * 1.2f).XZ()),
                        0.9f, boss);
                    if (pool != null && !flood.Contains(pool)) flood.Add(pool);
                }
                yield return new WaitForSeconds(0.12f);
            }
        }

        private IEnumerator Topple(GameObject boss)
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
            if (BossFx.FlatDistanceToPlayer(landed) < 4f) BossFx.HurtPlayer(20f, boss);
        }

        private void Storm(GameObject boss)
        {
            storming = true;
            if (sky != null) sky.Set(1f);
            MiniBossHud.Message("The storm breaks over the sump!", new Color(0.9f, 0.7f, 1f), 2.5f);
            foreach (FuelPool pool in new List<FuelPool>(FuelPool.All))
                if (pool != null && (pool.transform.position - Centre).sqrMagnitude < 40f * 40f) pool.Ignite(boss);
        }

        private void Update()
        {
            if (!storming || Time.time < nextStrike) return;
            // Ambient lightning: strikes the rim of the arena, now and then a rod (charging it).
            nextStrike = Time.time + Random.Range(1.2f, 3f);
            Vector3 at;
            if (rods.Length > 0 && Random.value < 0.3f && rods[Random.Range(0, rods.Length)] is LightningRod rod && rod != null) at = rod.Tip;
            else
            {
                Vector2 r = Random.insideUnitCircle.normalized * Random.Range(18f, 30f);
                at = BossFx.Ground(Centre + new Vector3(r.x, 0f, r.y));
            }
            LightningBolt.Strike(arcMaterial, new Color(0.75f, 0.6f, 1f), at + Vector3.up * 45f + Random.insideUnitSphere * 6f, at, 0.7f, 0.35f);
            StormFx.Flash(at + Vector3.up * 20f, new Color(0.8f, 0.7f, 1f), 80f, 3f, 0.25f);
            Sfx.PlayAt("car_explode", at, 0.5f, 0.35f, 120f);
            Struck(at);
        }
    }
}
