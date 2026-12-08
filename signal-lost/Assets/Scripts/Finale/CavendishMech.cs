using System;
using System.Collections;
using System.Collections.Generic;
using SignalLost.Combat;
using SignalLost.Effects;
using SignalLost.Enemies.Desert;
using SignalLost.Melee;
using SignalLost.Mudlands;
using SignalLost.Player;
using UnityEngine;
using UnityEngine.AI;
using Random = UnityEngine.Random;

namespace SignalLost.Finale
{
    /// <summary>
    /// The final boss (docs/final-boss.md): Cavendish piloting a 20 m mech (<see cref="MechModel"/>) built from the ship
    /// parts the player handed him. Three phases, raid style:
    /// <list type="bullet">
    /// <item>each phase is a damage window; at its threshold (66%, then 33%) a shield goes up and the mech kneels,
    /// hunched over, to <b>repair</b> itself (Adam, 11-10): immune and stationary, welding, sending only an occasional
    /// light rocket volley, while the player fights the robot mini-bosses it sent in and breaks the conduits
    /// (<see cref="FinaleEncounter"/> runs that and calls <see cref="BreakShield"/>);</item>
    /// <item>the next phase is a little faster and adds weapons;</item>
    /// <item>dying restarts the current phase (<see cref="ResetToPhase"/>), not the fight.</item>
    /// </list>
    /// Six attacks (Adam, 12-05): the <b>chest laser</b> sweep from the reactor, the shoulder pods' <b>rocket
    /// barrage</b>, a <b>stomp</b> if you stand under it and the <b>thruster charge</b>; phase 2 adds the Cooling
    /// System's <b>tidal wave</b> and the reactor's <b>scrap magnet</b>. Every attack is telegraphed on the ground,
    /// and the mech takes a breather after each (tuned "hard but fair": about 2-3 deaths for a new player).
    /// The glowing <b>Reactor Core</b> on the chest takes extra damage. Hitboxes cover the whole body, so every bolt
    /// that touches it counts. With the knuckles and enough rage the player can climb it in a <b>boss combo</b>
    /// (<see cref="IBossClimb"/>): it stops attacking and struggles while they punch their way up to the canopy.
    /// The Drunk Driving car always blows up on it; the blast hurts (not while shielded) but never stuns it.
    /// </summary>
    [RequireComponent(typeof(Health), typeof(NavMeshAgent))]
    public sealed class CavendishMech : MonoBehaviour, IVehicleReactive, ICarBlastReactive, IBossClimb
    {
        public enum State { Dormant, Waking, Fighting, Staggered, Defeated }

        private const float ShieldRadius = 12.5f;

        [SerializeField] private string displayName = "Cavendish";
        [Tooltip("The mech's model (Prefabs/Enviornment objects/Wasteland/Models/CavendishMech.fbx).")]
        [SerializeField] private GameObject model;
        [Tooltip("Cavendish's model, standing in the canopy.")]
        [SerializeField] private GameObject pilotPrefab;

        [Header("Phases")]
        [Tooltip("Health fractions where the shield goes up (end of phase 1, end of phase 2).")]
        [SerializeField] private float[] shieldAt = { 0.66f, 0.33f };
        [Tooltip("Attack speed per phase (1, 2, 3).")]
        [SerializeField] private float[] tempo = { 1f, 1.1f, 1.2f };
        [Tooltip("Attack speed while shielded, so the player has room to do the task.")]
        [SerializeField, Range(0.3f, 1f)] private float shieldedTempo = 0.7f;
        [SerializeField, Min(1f)] private float reactorMultiplier = 1.5f;

        [Header("Pacing (Adam, 12-05: hard but fair, 2-3 deaths for a new player)")]
        [Tooltip("Every attack's wind-up and warning lasts this much longer, so its telegraph is easier to read and dodge.")]
        [SerializeField, Range(1f, 3f)] private float windupScale = 1.8f;
        [Tooltip("Every attack's cooldown lasts this much longer, so it attacks less often.")]
        [SerializeField, Range(1f, 3f)] private float cooldownScale = 1.8f;
        [Tooltip("The breather after every attack (seconds at phase 1's tempo) before it can start another.")]
        [SerializeField, Min(0f)] private float attackGap = 3f; // (12-06: 4.5 s made it too easy)

        [Header("Movement")]
        [SerializeField, Min(0.5f)] private float walkSpeed = 5f;
        [SerializeField, Min(4f)] private float preferredRange = 16f;
        [SerializeField, Min(10f)] private float turnRate = 90f;

        [Header("Reactor: chest laser sweep")]
        [SerializeField] private float laserWindup = 1.3f, laserTime = 2.2f, laserRange = 34f, laserHalfAngle = 50f, laserCooldown = 6f;
        [SerializeField] private float laserDamage = 10f, laserTick = 0.15f, laserWidth = 2.6f;
        [SerializeField] private FireStyle scorch = new FireStyle { damage = 6f, interval = 0.5f, duration = 4f, smoke = 0.4f, fierceness = 0.5f };

        [Header("Engine Core: thruster charge")]
        [SerializeField] private float chargeWindup = 1f, chargeSpeed = 26f, chargeMaxLength = 42f, chargeWidth = 9f, chargeCooldown = 7f;
        [SerializeField] private float chargeDamage = 35f, chargeShove = 9f;
        [SerializeField] private FireStyle fireTrail = new FireStyle { damage = 8f, interval = 0.5f, duration = 12f, smoke = 0.5f, fierceness = 0.7f };

        [Header("Stomp")]
        [SerializeField] private float stompWindup = 0.8f, stompRadius = 12.5f, stompDamage = 32f, stompShove = 7f, stompCooldown = 4f;

        [Header("Flight Control Module: shoulder rocket barrage")]
        [SerializeField, Range(1, 4)] private int barrageVolleys = 2;
        [SerializeField, Range(1, 16)] private int barrageMissiles = 6;
        [SerializeField] private float barrageSpread = 9f, barrageRadius = 3.6f, barrageDamage = 22f, barrageWarning = 1.3f, barrageCooldown = 10f;
        [SerializeField] private FireStyle craterFire = new FireStyle { damage = 6f, interval = 0.5f, duration = 6f, smoke = 0.6f, fierceness = 0.6f };

        [Header("Cooling System: tidal wave (phase 2+)")]
        [SerializeField] private float waveWindup = 1f, waveSpeed = 13f, waveReach = 48f, waveDamage = 28f, waveCooldown = 12f;

        [Header("Reactor: scrap magnet (phase 2+)")]
        [SerializeField] private float magnetTime = 2.2f, magnetPull = 4.8f, magnetRange = 45f, magnetCooldown = 14f;
        [SerializeField] private float slamRadius = 12.5f, slamDamage = 36f;

        [Header("Last stand beam (phase 3; Adam, 12-06: a wipe mechanic)")]
        [Tooltip("Health fractions in phase 3 where it fires the last stand beam (once each).")]
        [SerializeField] private float[] lastStandAt = { 0.25f, 0.12f };
        [Tooltip("Seconds of warning (the red zone on the ground) before it fires; the slow-motion zoom-out comes first.")]
        [SerializeField, Min(2f)] private float lastStandWindup = 5f;
        [Tooltip("Radius of the red circle round the mech that the blast wipes (Adam, 12-06: about half the island, so a " +
                 "player fighting up close has to run far away).")]
        [SerializeField, Min(6f)] private float lastStandRadius = 32f;
        [SerializeField, Min(0.3f)] private float lastStandFire = 1.8f;

        [Header("Repairing (while shielded)")]
        [Tooltip("Seconds between the light rocket volleys it sends while it repairs.")]
        [SerializeField, Min(2f)] private float repairVolleyEvery = 12f;
        [SerializeField, Range(1, 12)] private int repairVolleyMissiles = 4;

        [Header("Boss combo (the player climbing it)")]
        [Tooltip("Seconds it reels, kneeling, after the combo's finishing slam.")]
        [SerializeField, Min(0.5f)] private float comboStagger = 3f;

        public event Action<int> ShieldRaised;
        public event Action<int> PhaseStarted;
        public event Action Beaten;
        /// <summary>Cavendish himself (the capybara prefab in the cockpit), for the cutscenes.</summary>
        public GameObject PilotPrefab => pilotPrefab;
        /// <summary>
        /// The last stand beam is charging (phase 3): the zone's start on the ground, its direction, length and width,
        /// and the seconds until it fires. The encounter shows the slow-motion zoom-out.
        /// </summary>
        /// <summary>The last stand's warning: the circle's centre, its radius and the seconds until it fires.</summary>
        public event Action<Vector3, float, float> LastStandWarned;
        public float LastStandRadius => lastStandRadius;
        /// <summary>The last stand beam is charging or firing.</summary>
        public bool LastStanding { get; private set; }
        /// <summary>Last stand beams fired since phase 3 started (for tests).</summary>
        public int LastStandsFired => lastStandsDone;
        private int lastStandsDone;

        public string DisplayName => displayName;
        public State Current { get; private set; } = State.Dormant;
        public int Phase { get; private set; } = 1;
        public bool Shielded { get; private set; }
        public Health Health { get; private set; }
        public float HealthFraction => Health != null ? Health.Normalized : 1f;
        public IReadOnlyList<float> ShieldThresholds => shieldAt;
        /// <summary>Health fraction the current phase started at (where a retry puts it back).</summary>
        public float PhaseStart => Phase <= 1 ? 1f : shieldAt[Mathf.Min(Phase - 2, shieldAt.Length - 1)];
        public string AttackName { get; private set; } = "";
        public MechRig Rig { get; private set; }
        public Vector3 Home { get; private set; }
        /// <summary>The player is climbing it in a boss combo.</summary>
        public bool Climbed { get; private set; }

        /// <summary>The arena the barrage stays inside (set by the encounter).</summary>
        public void SetArena(Vector3 centre, float radius)
        {
            arenaCentre = centre;
            arenaRadius = radius;
        }

        private NavMeshAgent agent;
        private PlayerLife player;
        private Health playerHealth;
        private CharacterController playerBody;
        private Transform shield;
        private Light reactorLight, laserLight, coolantLight, weldLight;
        private FireEffect jetL, jetR;
        private Transform beam, beamFlare, beamSplash;
        // The laser's three layers (12-07, the Core Worm's core beam in the reactor's colour): glow, beam, white-hot core.
        private LineRenderer beamHalo, beamBody, beamCore;
        private const int BeamPoints = 14;
        // Widths at scale 1, as the old solid laser: its shaft was 1.9 m across with a 0.8 m core.
        private const float BeamWidth = 1.9f, BeamCoreWidth = 0.8f, BeamHaloWidth = 5.2f;
        private Coroutine attack;
        private readonly List<Telegraph> telegraphs = new List<Telegraph>();
        private readonly List<FireZone> fires = new List<FireZone>();
        private readonly List<GameObject> temporaries = new List<GameObject>(); // missiles, waves and shockwaves in flight
        private float nextAttack, laserReady, chargeReady, stompReady, barrageReady, waveReady, magnetReady, closeSince = -1f;
        private string lastAttack = "";
        private Vector3 arenaCentre;
        private float arenaRadius = 40f;
        private bool settingHealth;
        private int lastBodyHitFrame = -1;
        private Vector3 hipsRest;

        // Pose targets, eased toward each frame.
        private float crouch, lean, liftR, kneel, stride, walkWeight, thrusterHeat, doors, hatches, armsWide, raiseL, smashL;
        private float crouchNow, leanNow, liftNow, kneelNow = 1f, deadNow, waistYaw, nextSmoke, reactorBoost, hunchNow;
        private float doorsNow, hatchesNow, wideNow, raiseNow, smashNow, struggleNow, flinch, headYaw, headPitch;
        private float nextRepairVolley, nextWeld;
        private Vector3 shoveDirection;
        private float shoveRemaining;

        // ---------- Unity ----------

        private void Awake()
        {
            Health = GetComponent<Health>();
            agent = GetComponent<NavMeshAgent>();
            agent.updateRotation = false;
            agent.avoidancePriority = 0; // the horde walks round it; it is never shoved aside (12-06)
            agent.speed = walkSpeed;
            Transform visual = transform.Find("Visual");
            if (visual == null)
            {
                visual = new GameObject("Visual").transform;
                visual.SetParent(transform, false);
            }
            Rig = MechModel.Build(visual, model, pilotPrefab);
            hipsRest = Rig.Hips.localPosition;
            shield = MechModel.Shield(transform, ShieldRadius);
            shield.gameObject.SetActive(false);
            reactorLight = AddLight(Rig.Reactor, FinalePalette.Reactor, 12f, 2.2f);
            reactorLight.transform.localPosition = new Vector3(0f, 0f, 1.2f);
            laserLight = AddLight(Rig.ChestMuzzle, FinalePalette.Reactor, 16f, 0f);
            coolantLight = AddLight(Rig.CoolantMuzzle, FinalePalette.Coolant, 10f, 0f);
            weldLight = AddLight(Rig.Chest, new Color(0.75f, 0.9f, 1f), 14f, 0f);
            weldLight.transform.localPosition = new Vector3(0f, 3.6f, 3.6f);
            // The thrusters point down and back.
            Quaternion exhaust = Quaternion.LookRotation(new Vector3(0f, -0.9f, -0.45f));
            jetL = FireEffect.SpawnJet(Rig.ThrusterExitL, Vector3.zero, exhaust, 0.7f, 4.5f);
            jetR = FireEffect.SpawnJet(Rig.ThrusterExitR, Vector3.zero, exhaust, 0.7f, 4.5f);
            jetL.Strength = jetR.Strength = 0f;
            AddWeakSpot();
            AddBodyColliders();
            kneel = 1f; // dormant: kneeling by the wreck, powered down, until Wake
            Health.Invulnerable = true;
            SetUpSound();
        }

        private void OnEnable()
        {
            Health.Damaged += OnDamaged;
            Health.Died += OnDied;
            BossClimbs.Add(this);
        }

        private void OnDisable()
        {
            Health.Damaged -= OnDamaged;
            Health.Died -= OnDied;
            BossClimbs.Remove(this);
        }

        private void Start()
        {
            player = FindAnyObjectByType<PlayerLife>();
            if (player != null)
            {
                playerHealth = player.Health;
                playerBody = player.GetComponent<CharacterController>();
            }
            Home = transform.position;
            if (NavMesh.SamplePosition(transform.position, out NavMeshHit hit, 6f, NavMesh.AllAreas))
            {
                agent.enabled = true;
                agent.Warp(hit.position);
                Home = hit.position;
            }
            agent.isStopped = true;
            if (arenaCentre == Vector3.zero) arenaCentre = Home;
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            UpdateShove(dt);
            if (Climbed && (BossCombo.Instance == null || !BossCombo.Instance.Holding)) Climbed = false; // (a combo cut off without ending)
            if (Current == State.Fighting) Think(dt);
            UpdateWelding();
            if (Current == State.Defeated && Time.time >= nextSmoke)
            {
                nextSmoke = Time.time + Random.Range(0.3f, 0.8f);
                ParticleBurst.Spawn(ParticleBurst.Kind.Smoke, Rig.Reactor.position, Vector3.up, 8, 1.8f, 2.5f);
                if (Random.value < 0.4f) ParticleBurst.Spawn(ParticleBurst.Kind.Sparks, Rig.Reactor.position, Random.onUnitSphere, 14, 0.15f, 7f);
            }
            if (agent.enabled && agent.isOnNavMesh && agent.isStopped == false && Current != State.Fighting) agent.isStopped = true;
        }

        private void LateUpdate() => Animate(Time.deltaTime);

        // ---------- The fight's flow (called by FinaleEncounter) ----------

        /// <summary>The intro: the mech stands up from its kneel and powers on, then the fight begins.</summary>
        public void Wake()
        {
            if (Current != State.Dormant) return;
            StartCoroutine(Waking());
        }

        private IEnumerator Waking()
        {
            Current = State.Waking;
            kneel = 0f;
            PhaseRoar(); // powering on
            ParticleBurst.Spawn(ParticleBurst.Kind.Smoke, transform.position + Vector3.up * 1f, Vector3.up, 80, 3f, 4f);
            CameraShake.Add(0.4f);
            yield return new WaitForSeconds(2.4f);
            Health.Invulnerable = false;
            Current = State.Fighting;
            nextAttack = Time.time + 2.5f;
            PhaseStarted?.Invoke(Phase);
        }

        /// <summary>The task is done: the shield breaks, the mech staggers, and the next phase starts.</summary>
        public void BreakShield()
        {
            if (!Shielded) return;
            StopAttack();
            // The next phase begins now, not after the stagger: hits during the stagger (the player punishing it, the
            // crew) must not count against the threshold just passed and raise the same shield again.
            Phase = Mathf.Min(3, Phase + 1);
            Shielded = false;
            Health.Invulnerable = false;
            shield.gameObject.SetActive(false);
            ParticleBurst.Spawn(ParticleBurst.Kind.Sparks, shield.position, Vector3.up, 120, 0.25f, 14f);
            CameraShake.Add(0.5f);
            SignalLost.Audio.Sfx.PlayAt("shield_shatter", shield.position, 1f, 1f, 120f);
            StartCoroutine(Stagger(3f, true));
        }

        // Reeling, kneeling: after the shield breaks (then the next phase roars in) or after a boss combo's slam.
        private IEnumerator Stagger(float seconds, bool newPhase)
        {
            Current = State.Staggered;
            kneel = newPhase ? 0.6f : 0.55f;
            yield return new WaitForSeconds(seconds);
            kneel = 0f;
            Current = State.Fighting;
            nextAttack = Time.time + (newPhase ? 1.5f : 2f);
            if (!newPhase) yield break;
            PhaseRoar(); // the next phase begins
            PhaseStarted?.Invoke(Phase);
        }

        /// <summary>
        /// A retry after the player dies: back to the start of <paramref name="phase"/> (its health, no shield, at home,
        /// hazards cleared). It waits, kneeling, until <see cref="Resume"/>.
        /// </summary>
        public void ResetToPhase(int phase)
        {
            StopAllCoroutines();
            StopAttack();
            foreach (FireZone fire in fires)
                if (fire != null) Destroy(fire.gameObject);
            fires.Clear();
            IcePatch.ClearAll();
            Phase = Mathf.Clamp(phase, 1, 3);
            lastStandsDone = 0; // back to the phase's start: its beams come again
            LastStanding = false;
            Shielded = false;
            shield.gameObject.SetActive(false);
            SetHealthFraction(PhaseStart);
            Health.Invulnerable = true; // until it resumes
            if (agent.enabled && agent.isOnNavMesh)
            {
                agent.Warp(Home);
                agent.isStopped = true;
            }
            shoveRemaining = 0f;
            Current = State.Staggered;
            kneel = 0.4f;
        }

        /// <summary>Starts fighting again after <see cref="ResetToPhase"/>.</summary>
        public void Resume()
        {
            if (Current == State.Defeated) return;
            Health.Invulnerable = false;
            kneel = 0f;
            Current = State.Fighting;
            nextAttack = Time.time + 3f;
            PhaseStarted?.Invoke(Phase);
        }

        // ---------- Damage ----------

        private void OnDamaged(Health health, float amount, GameObject source)
        {
            if (settingHealth) return;
            lastBodyHitFrame = Time.frameCount;
            if (Phase > shieldAt.Length || Shielded) return;
            float threshold = shieldAt[Phase - 1];
            if (health.Normalized > threshold) return;
            // The threshold holds: the rest of the hit is lost, and the shield goes up.
            SetHealthFraction(threshold);
            RaiseShield();
        }

        private void RaiseShield()
        {
            StopAttack(); // whatever it was doing (a stagger too), it stops to repair, dead still
            if (Current == State.Staggered) Current = State.Fighting;
            Halt();
            if (agent.enabled && agent.isOnNavMesh)
            {
                agent.ResetPath();
                agent.velocity = Vector3.zero;
            }
            kneel = 0.75f;
            nextRepairVolley = Time.time + repairVolleyEvery * 0.6f;
            Shielded = true;
            Health.Invulnerable = true;
            shield.gameObject.SetActive(true);
            ParticleBurst.Spawn(ParticleBurst.Kind.Sparks, shield.position, Vector3.up, 80, 0.2f, 8f);
            SignalLost.Audio.Sfx.PlayAt("magic_charge", shield.position, 1f, 0.7f, 120f);
            SignalLost.Audio.Sfx.PlayAt("stone_rise", transform.position, 1f, 0.6f, 90f); // kneeling down
            ShieldRaised?.Invoke(Phase);
        }

        private void SetHealthFraction(float fraction)
        {
            settingHealth = true;
            bool wasInvulnerable = Health.Invulnerable;
            Health.Invulnerable = false;
            Health.Restore();
            if (fraction < 0.999f) Health.TakeDamage(Health.Max * (1f - fraction), null);
            Health.Invulnerable = wasInvulnerable;
            settingHealth = false;
        }

        private void OnDied(Health _)
        {
            StopAllCoroutines();
            StopAttack();
            Current = State.Defeated;
            Shielded = false;
            shield.gameObject.SetActive(false);
            if (agent.enabled && agent.isOnNavMesh) agent.isStopped = true;
            kneel = 1f;
            doors = 0.7f; // blown open
            ParticleBurst.Explosion(Rig.Reactor.position, 7f);
            CameraShake.Add(0.8f);
            StartCoroutine(DefeatSound());
            Beaten?.Invoke();
        }

        // The Reactor Core on the chest: a weak spot that passes hits on to the body, bigger. It stands proud of the
        // chest armour, so a shot at the reactor meets it first.
        private void AddWeakSpot()
        {
            var sphere = Rig.Reactor.gameObject.AddComponent<SphereCollider>();
            sphere.radius = 1.3f;
            var core = Rig.Reactor.gameObject.AddComponent<Health>();
            core.SetMax(100000f);
            core.Damaged += (h, amount, source) =>
            {
                h.Restore();
                if (Current == State.Defeated) return;
                // A swing that also hit the body this frame only adds the bonus.
                float bonus = lastBodyHitFrame == Time.frameCount ? reactorMultiplier - 1f : reactorMultiplier;
                Health.TakeDamage(amount * bonus, source);
            };
        }

        // Hitboxes over the whole body, on the joints so they move with it (Adam, 12-05: shots at the boss that
        // didn't register hit its arms, head, shoulders or thighs, which had none).
        private void AddBodyColliders()
        {
            Box(Rig.Hips, new Vector3(0f, 0.1f, 0f), new Vector3(4.8f, 2f, 3f));
            Box(Rig.Chest, new Vector3(0f, 1.6f, 0f), new Vector3(3f, 2.4f, 2.4f));                  // abs
            Box(Rig.Chest, new Vector3(0f, 3.9f, -0.1f), new Vector3(6.8f, 3.6f, 3.6f));             // chest
            Box(Rig.Chest, new Vector3(0f, 5.6f, -0.4f), new Vector3(8.6f, 1f, 2.6f));               // shoulder bridge
            Box(Rig.Chest, new Vector3(0f, 3.2f, -3.4f), new Vector3(3.6f, 3.6f, 3.2f));             // engine backpack
            Box(Rig.Cockpit, new Vector3(0f, 1.1f, -0.1f), new Vector3(3f, 2.7f, 3.3f));             // head
            foreach (Transform pod in new[] { Rig.PodL, Rig.PodR }) Box(pod, new Vector3(0f, 0.15f, 0f), new Vector3(2.4f, 1.7f, 2.9f));
            for (int side = -1; side <= 1; side += 2)
            {
                bool left = side < 0;
                Capsule(left ? Rig.LegL : Rig.LegR, new Vector3(0f, -2.1f, 0f), 5.2f, 1.2f);                   // thigh
                Capsule(left ? Rig.KneeL : Rig.KneeR, new Vector3(0f, -2.1f, 0f), 5f, 1.25f);                  // shin
                Box(left ? Rig.FootL : Rig.FootR, new Vector3(0f, -0.85f, 0.6f), new Vector3(2.6f, 1.1f, 4.4f)); // foot
                Transform shoulder = left ? Rig.ShoulderL : Rig.ShoulderR;
                Capsule(shoulder, new Vector3(0.3f * side, -1.6f, 0f), 4.6f, 1.15f);                           // upper arm
                Box(shoulder, new Vector3(0.6f * side, 0.8f, 0f), new Vector3(4.2f, 2.4f, 4.2f));              // pauldron
                Capsule(left ? Rig.ElbowL : Rig.ElbowR, new Vector3(0f, -2.3f, 0f), 5.4f, 1.2f);               // forearm and fist
            }
        }

        private static void Box(Transform on, Vector3 centre, Vector3 size)
        {
            var box = on.gameObject.AddComponent<BoxCollider>();
            box.center = centre;
            box.size = size;
        }

        private static void Capsule(Transform on, Vector3 centre, float height, float radius)
        {
            var capsule = on.gameObject.AddComponent<CapsuleCollider>();
            capsule.center = centre;
            capsule.height = height;
            capsule.radius = radius;
        }

        // ---------- The Drunk Driving car ----------

        public VehicleResponse OnVehicleHit(VehicleHit hit) => VehicleResponse.Explode; // far too big to run over

        public void OnCarApproaching(DrunkCar car, float secondsAway) { }

        public float OnCarBlast(CarBlastInfo blast) => Shielded || Current == State.Dormant ? 0f : blast.Damage * (blast.Rammed ? 1.5f : 1f); // hurts; never stuns

        // ---------- The boss combo (IBossClimb) ----------

        public Health Body => Health;
        public string ClimbName => displayName;
        public bool CanBeClimbed => Health != null && !Health.IsDead && !Health.Invulnerable && !Shielded && !LastStanding
                                    && (Current == State.Fighting || Current == State.Staggered);
        public Vector3 ClimbCentre => Rig.Chest.position + Vector3.up * 3.5f;
        public bool IsMiniBoss => false;
        /// <summary>The next shield threshold: a combo never takes it past one (the shield must go up).</summary>
        public float PhaseFloor => BossClimbs.FloorFromMarks(Health, shieldAt);

        private readonly List<Renderer> climbRenderers = new List<Renderer>();

        /// <summary>
        /// Round and up the mech (12-06: the player hops front, side, back, side as they punch): from the shins to the
        /// collar, face to face with Cavendish in the canopy. Measured from its pose each frame, so it follows its struggling.
        /// </summary>
        public void ClimbPoint(float t, Vector3 side, out Vector3 feet, out Vector3 outward)
        {
            if (climbRenderers.Count == 0)
                foreach (Renderer r in GetComponentsInChildren<Renderer>())
                    if (r is MeshRenderer && (shield == null || !r.transform.IsChildOf(shield))) climbRenderers.Add(r);
            Bounds bounds = BossClimbs.Measure(transform, climbRenderers);
            // Not on top of the canopy: the climb ends at the collar.
            float collar = Rig.Chest.TransformPoint(new Vector3(0f, 5.3f, 0f)).y + 1.6f;
            if (bounds.max.y > collar) bounds.SetMinMax(bounds.min, new Vector3(bounds.max.x, collar, bounds.max.z));
            BossClimbs.Surface(transform, bounds, t, side, out feet, out outward);
        }

        public void ComboStarted()
        {
            Climbed = true;
            if (Current == State.Fighting) StopAttack(); // (a stagger runs on: it ends by itself)
            Halt();
            if (agent.enabled && agent.isOnNavMesh) agent.velocity = Vector3.zero;
            SignalLost.Audio.Sfx.PlayAt("kong_roar", Rig.Chest.position, 0.8f, 0.75f, 120f);
        }

        public void ComboHit(int hit, int of)
        {
            flinch = 1f;
            if (hit % 3 == 0) SignalLost.Audio.Sfx.PlayAt("car_engine", Rig.Chest.position, 0.5f, Random.Range(0.6f, 0.75f), 80f); // a servo groan
            if (Random.value < 0.5f) ParticleBurst.Spawn(ParticleBurst.Kind.Sparks, Rig.Reactor.position + Random.insideUnitSphere * 1.5f, Rig.Chest.forward, 10, 0.12f, 6f);
        }

        public void ComboSlammed()
        {
            if (Current == State.Defeated || Shielded) return; // the slam finished it, or broke it into repairing
            flinch = 1.6f;
            ParticleBurst.Spawn(ParticleBurst.Kind.Smoke, Rig.Reactor.position, Vector3.up, 40, 2f, 3f);
            ParticleBurst.Spawn(ParticleBurst.Kind.Sparks, Rig.Reactor.position, Rig.Chest.forward, 50, 0.2f, 10f);
            SignalLost.Audio.Sfx.PlayAt("kong_roar", Rig.Chest.position, 1f, 0.6f, 120f);
            if (Current != State.Fighting) return; // already reeling (the shield just broke): that stagger runs on
            StopAttack();
            StartCoroutine(Stagger(comboStagger, false));
        }

        public void ComboEnded()
        {
            Climbed = false;
            if (Current == State.Fighting) nextAttack = Mathf.Max(nextAttack, Time.time + 2.5f / Tempo);
        }

        // ---------- Thinking ----------

        private float Tempo => Shielded ? tempo[Phase - 1] * shieldedTempo : tempo[Mathf.Clamp(Phase - 1, 0, tempo.Length - 1)];

        private void Think(float dt)
        {
            if (player == null || player.IsRespawning || playerHealth == null || playerHealth.IsDead) { Halt(); return; }
            if (Climbed) { Halt(); return; } // struggling with the player on it
            if (Shielded)
            {
                // Repairing: it stays put, and only now and then sends a light volley.
                Halt();
                if (agent.enabled && agent.isOnNavMesh) agent.velocity = Vector3.zero;
                if (attack == null && Time.time >= nextRepairVolley)
                {
                    nextRepairVolley = Time.time + repairVolleyEvery;
                    attack = StartCoroutine(Run(RepairVolley()));
                }
                return;
            }
            if (attack != null) return;
            // Phase 3's last stand: the moment its health passes each mark, before anything else.
            if (Phase >= 3 && lastStandsDone < lastStandAt.Length && HealthFraction <= lastStandAt[lastStandsDone])
            {
                lastStandsDone++;
                Halt();
                attack = StartCoroutine(Run(LastStand()));
                return;
            }
            Transform target = PickTarget(false);
            float distance = Flat(target.position - transform.position);
            if (distance < stompRadius - 1f) { if (closeSince < 0f) closeSince = Time.time; }
            else closeSince = -1f;

            if (Time.time >= nextAttack)
            {
                IEnumerator next = ChooseAttack(distance);
                if (next != null)
                {
                    Halt();
                    attack = StartCoroutine(Run(next));
                    return;
                }
            }
            // Keep at a comfortable range, facing the target.
            Face(target.position, dt);
            if (!agent.enabled || !agent.isOnNavMesh) return;
            if (Mathf.Abs(distance - preferredRange) > 3f)
            {
                Vector3 away = transform.position - target.position;
                away.y = 0f;
                Vector3 spot = target.position + (away.sqrMagnitude > 0.01f ? away.normalized : -transform.forward) * preferredRange;
                if (NavMesh.SamplePosition(spot, out NavMeshHit hit, 6f, NavMesh.AllAreas))
                {
                    agent.isStopped = false;
                    agent.speed = walkSpeed * Mathf.Lerp(1f, Tempo, 0.5f);
                    agent.SetDestination(hit.position);
                }
            }
            else Halt();
        }

        // Phase 1: chest laser, thruster charge, rocket barrage (and the stomp up close). Phase 2 adds the tidal wave and
        // the scrap magnet; phase 3 is a little faster, with an extra rocket volley and a double wave. It never uses
        // the same attack twice running.
        private IEnumerator ChooseAttack(float distance)
        {
            float now = Time.time;
            if (closeSince >= 0f && now - closeSince > 1.2f && now >= stompReady) return Named("Stomp");
            var options = new List<string>();
            void Offer(string name, float ready, bool fits) { if (now >= ready && fits && name != lastAttack) options.Add(name); }
            Offer("Chest laser", laserReady, distance < laserRange + 4f);
            Offer("Thruster charge", chargeReady, distance > 10f);
            Offer("Rocket barrage", barrageReady, true);
            if (Phase >= 2)
            {
                Offer("Coolant tidal wave", waveReady, distance < waveReach - 6f);
                Offer("Scrap magnet", magnetReady, distance > 10f && distance < magnetRange);
            }
            if (options.Count == 0) return now >= stompReady && distance < stompRadius + 2f ? Named("Stomp") : null;
            return Named(options[Random.Range(0, options.Count)]);
        }

        private IEnumerator Named(string attack)
        {
            lastAttack = attack;
            return attack switch
            {
                "Chest laser" => ChestLaser(),
                "Thruster charge" => Charge(),
                "Rocket barrage" => Barrage(),
                "Coolant tidal wave" => TidalWave(),
                "Scrap magnet" => Magnet(),
                _ => Stomp()
            };
        }

        /// <summary>Fires the last stand beam now (for tests). Returns false if it's busy or not fighting.</summary>
        public bool ForceLastStand()
        {
            if (Current != State.Fighting || attack != null || Climbed) return false;
            Halt();
            attack = StartCoroutine(Run(LastStand()));
            return true;
        }

        /// <summary>Starts a named attack straight away (for tests). Returns false if it's busy or not fighting.</summary>
        public bool ForceAttack(string name)
        {
            if (Current != State.Fighting || attack != null || Climbed) return false;
            Halt();
            attack = StartCoroutine(Run(Named(name)));
            return true;
        }

        // While Eugene's crew is in, some attacks go after them instead.
        private Transform PickTarget(bool forAttack)
        {
            if (forAttack && AllyCrab.Live.Count > 0 && Random.value < 0.45f)
                return AllyCrab.Live[Random.Range(0, AllyCrab.Live.Count)].transform;
            return player.transform;
        }

        private IEnumerator Run(IEnumerator body)
        {
            yield return body;
            attack = null;
            AttackName = "";
            nextAttack = Time.time + attackGap / Tempo; // a breather before the next
        }

        private float Cooldown(float seconds) => seconds * cooldownScale / Tempo;
        private float Windup(float seconds) => seconds * windupScale / Tempo;

        // Everything in progress stops: the attack, and any missiles or waves it already sent (they live in their own
        // coroutines).
        private void StopAttack()
        {
            StopAllCoroutines();
            attack = null;
            LastStanding = false;
            AttackName = "";
            foreach (Telegraph t in telegraphs)
                if (t != null) t.Clear();
            telegraphs.Clear();
            if (beam != null) beam.gameObject.SetActive(false);
            foreach (GameObject temporary in temporaries)
                if (temporary != null) Destroy(temporary);
            temporaries.Clear();
            reactorBoost = 0f;
            if (laserLight != null) laserLight.intensity = 0f;
            if (coolantLight != null) coolantLight.intensity = 0f;
            crouch = lean = liftR = 0f;
            doors = hatches = armsWide = raiseL = smashL = 0f;
            thrusterHeat = 0f;
        }

        private Telegraph Paint(Telegraph.Shape shape, Vector3 origin, Quaternion facing, Vector2 size, Color color)
        {
            // Every attack paints its warning first: that's the moment the weapon charges (once per volley).
            if (Time.time >= nextChargeSound)
            {
                nextChargeSound = Time.time + 0.8f;
                SignalLost.Audio.Sfx.PlayAt("laser_charge", Rig.ChestMuzzle.position, 1f, 0.55f, 100f);
            }
            Telegraph t = Telegraph.Spawn(shape, origin, facing, size, color);
            telegraphs.Add(t);
            return t;
        }

        private void Unpaint(Telegraph t)
        {
            telegraphs.Remove(t);
            if (t != null) t.Clear();
        }

        // ---------- Reactor: the chest laser ----------

        // The chest doors swing open and the reactor charges, flaring brighter, while a wedge lights up on the ground;
        // then a thick beam from the reactor sweeps across the wedge, scorching the ground. Cover blocks it.
        private IEnumerator ChestLaser()
        {
            AttackName = "Chest laser";
            Transform target = PickTarget(true);
            Vector3 origin = Ground(transform.position);
            Vector3 toward = Flat3(target.position - origin);
            Quaternion facing = Quaternion.LookRotation(toward.sqrMagnitude > 0.01f ? toward : transform.forward);
            float half = laserHalfAngle + (Phase - 1) * 8f;
            Telegraph wedge = Paint(Telegraph.Shape.Wedge, origin, facing, new Vector2(laserRange, half), FinalePalette.LaserWarning);
            float windup = Windup(laserWindup);
            doors = 1f;
            armsWide = 1f;
            lean = -0.2f;
            SignalLost.Audio.Sfx.PlayAt("laser_charge_full", Rig.ChestMuzzle.position, 1f, 0.45f, 120f);
            for (float t = 0f; t < windup; t += Time.deltaTime)
            {
                float k = t / windup;
                Face(origin + facing * Vector3.forward * 10f, Time.deltaTime, 3f);
                wedge.Progress = k;
                reactorBoost = k;
                laserLight.intensity = Mathf.Lerp(0f, 10f, k);
                if (Random.value < 0.35f) // sparks drawn into the reactor
                {
                    Vector3 from = Rig.ChestMuzzle.position + Random.onUnitSphere * 2.5f;
                    ParticleBurst.Spawn(ParticleBurst.Kind.Sparks, from, Rig.ChestMuzzle.position - from, 3, 0.1f, 6f, 0f, FinalePalette.Reactor);
                }
                yield return null;
            }
            Unpaint(wedge);

            // Sweep the beam across the wedge, left to right or right to left.
            float from0 = Random.value < 0.5f ? -half : half;
            float duration = laserTime / Mathf.Lerp(1f, Tempo, 0.5f);
            float nextTick = 0f, nextScorch = 0f;
            Transform beamTransform = Beam();
            beamTransform.gameObject.SetActive(true);
            SignalLost.Audio.Sfx.PlayAt("laser_blast", Rig.ChestMuzzle.position, 1f, 0.4f, 140f);
            SignalLost.Audio.Sfx.PlayAt("electric_sizzle", Rig.ChestMuzzle.position, 1f, 0.5f, 100f);
            CameraShake.Add(0.3f);
            for (float t = 0f; t < duration; t += Time.deltaTime)
            {
                float angle = Mathf.Lerp(from0, -from0, t / duration);
                Vector3 direction = facing * Quaternion.Euler(0f, angle, 0f) * Vector3.forward;
                Face(origin + direction * 10f, Time.deltaTime, 8f);
                Vector3 muzzle = Rig.ChestMuzzle.position;
                Vector3 end = origin + direction * laserRange + Vector3.up * 0.4f;
                end = Clip(muzzle, end, out bool _);
                PlaceBeam(muzzle, end);
                reactorBoost = 1f;
                laserLight.intensity = 9f + Random.Range(-1.5f, 1.5f);
                if (Random.value < 0.6f) ParticleBurst.Spawn(ParticleBurst.Kind.Sparks, end, Vector3.up + Random.insideUnitSphere * 0.5f, 6, 0.12f, 8f, 0f, FinalePalette.Reactor);
                if (Random.value < 0.3f) ParticleBurst.Spawn(ParticleBurst.Kind.Smoke, end, Vector3.up, 3, 1.2f, 2f);
                if (Time.time >= nextTick)
                {
                    nextTick = Time.time + laserTick;
                    HitAlongBeam(muzzle, origin, end, laserDamage);
                }
                if (Time.time >= nextScorch)
                {
                    nextScorch = Time.time + 0.4f;
                    Burn(scorch, end, 1.8f, scorch.duration);
                }
                yield return null;
            }
            beamTransform.gameObject.SetActive(false);
            laserLight.intensity = 0f;
            reactorBoost = 0f;
            yield return new WaitForSeconds(0.4f);
            doors = 0f;
            armsWide = 0f;
            lean = 0f;
            laserReady = Time.time + Cooldown(laserCooldown);
            yield return new WaitForSeconds(0.5f);
        }

        // ---------- Reactor: the last stand beam (phase 3) ----------

        // Everything into the reactor: a huge strip lights up red on the ground from its feet, through where the player
        // stands, to the arena's far side. The encounter freezes the moment in a slow-motion zoom-out so the player sees
        // it coming; then the reactor charges for a few seconds, and a beam many times the chest laser's size fires
        // down the strip, the ground erupting along it. Anyone still inside is wiped (cover doesn't help; god mode does).
        private IEnumerator LastStand()
        {
            AttackName = "Last stand beam";
            LastStanding = true;
            Vector3 origin = Ground(transform.position);
            Vector3 toward = Flat3(player.transform.position - origin);
            Vector3 direction = toward.sqrMagnitude > 0.01f ? toward.normalized : Flat3(transform.forward).normalized;
            Quaternion facing = Quaternion.LookRotation(direction);
            var warning = new Color(1f, 0.12f, 0.08f, 0.6f);
            // A circle round the mech (Adam, 12-06): everything within lastStandRadius is wiped, so run far away.
            Telegraph zone = Paint(Telegraph.Shape.Disc, origin, facing, new Vector2(lastStandRadius, lastStandRadius), warning);
            // The flat paint sinks under the hills past the levelled arena: a glowing rim drawn over the ground shows it all.
            GameObject edges = RingEdge(origin, lastStandRadius);
            temporaries.Add(edges);
            LastStandWarned?.Invoke(origin, lastStandRadius, lastStandWindup);
            doors = 1f;
            armsWide = 1f;
            crouch = 0.5f;
            lean = -0.25f;
            SignalLost.Audio.Sfx.PlayAt("laser_charge_full", Rig.ChestMuzzle.position, 1f, 0.3f, 300f);
            float nextSiren = 0f;
            for (float t = 0f; t < lastStandWindup; t += Time.deltaTime)
            {
                float k = t / lastStandWindup;
                if (player != null) Face(player.transform.position, Time.deltaTime, 3f);
                zone.Progress = k;
                reactorBoost = 1f + k;
                laserLight.intensity = Mathf.Lerp(4f, 28f, k);
                if (Time.time >= nextSiren)
                {
                    nextSiren = Time.time + Mathf.Lerp(0.8f, 0.25f, k);
                    SignalLost.Audio.Sfx.PlayAt("laser_charge", Rig.ChestMuzzle.position, 1f, Mathf.Lerp(0.5f, 1.2f, k), 300f);
                }
                if (Random.value < 0.8f) // the arena's energy drawn into the reactor
                {
                    Vector3 from = Rig.ChestMuzzle.position + Random.onUnitSphere * Mathf.Lerp(9f, 3f, k);
                    ParticleBurst.Spawn(ParticleBurst.Kind.Sparks, from, Rig.ChestMuzzle.position - from, 4, 0.18f, 10f, 0f, FinalePalette.Reactor);
                }
                CameraShake.Add(Time.deltaTime * 0.25f * k);
                yield return null;
            }
            Unpaint(zone);
            temporaries.Remove(edges);
            Destroy(edges);

            // Fire: the reactor dumps into the ground at its feet, and the blast rolls out across the whole circle.
            Transform beamTransform = Beam();
            beamTransform.gameObject.SetActive(true);
            SignalLost.Audio.Sfx.PlayAt("laser_blast", Rig.ChestMuzzle.position, 1f, 0.25f, 400f);
            SignalLost.Audio.Sfx.PlayAt("car_explode", Rig.ChestMuzzle.position, 1f, 0.4f, 400f);
            CameraShake.Add(1f);
            Vector3 end = origin + Flat3(transform.forward).normalized * 5f + Vector3.up * 0.4f;
            ExpandingRing.Spawn(EffectMaterials.Additive(EffectMaterials.Look.Glow), origin + Vector3.up * 0.5f, lastStandRadius, lastStandFire * 0.6f, 1.2f);
            float nextBlast = 0f, nextCheck = 0f;
            for (float t = 0f; t < lastStandFire; t += Time.deltaTime)
            {
                Vector3 muzzle = Rig.ChestMuzzle.position;
                PlaceBeam(muzzle, end, 5f);
                laserLight.intensity = 30f + Random.Range(-4f, 4f);
                float reach = lastStandRadius * Mathf.Clamp01(t / (lastStandFire * 0.6f));
                if (Time.time >= nextBlast)
                {
                    // The ground erupts across the circle, rolling outward with the blast.
                    nextBlast = Time.time + 0.04f;
                    Vector2 spot = Random.insideUnitCircle.normalized * Random.Range(Mathf.Max(3f, reach - 8f), Mathf.Max(4f, reach));
                    ParticleBurst.Explosion(Ground(origin + new Vector3(spot.x, 0f, spot.y)), Random.Range(3f, 5.5f));
                }
                if (Time.time >= nextCheck)
                {
                    nextCheck = Time.time + 0.1f;
                    if (player != null && !player.IsRespawning && InCircle(player.transform.position, origin, lastStandRadius))
                        playerHealth.TakeUnblockableDamage(playerHealth.Max * 50f, gameObject);
                    foreach (AllyCrab crab in AllyCrab.Live)
                        if (crab != null && InCircle(crab.transform.position, origin, lastStandRadius)) crab.Knock(Flat3(crab.transform.position - origin));
                }
                yield return null;
            }
            beamTransform.gameObject.SetActive(false);
            laserLight.intensity = 0f;
            reactorBoost = 0f;
            yield return new WaitForSeconds(0.6f);
            doors = 0f;
            armsWide = 0f;
            crouch = 0f;
            lean = 0f;
            LastStanding = false;
            yield return new WaitForSeconds(1f);
        }

        // The circle's rim over the real ground, red and glowing, a little above it (it rides up the hills past the arena).
        private GameObject RingEdge(Vector3 origin, float radius)
        {
            var root = new GameObject("Last Stand Zone Edge");
            var line = new GameObject("Rim").AddComponent<LineRenderer>();
            line.transform.SetParent(root.transform, false);
            line.sharedMaterial = SignalLost.Melee.GaussFx.SoftMaterial;
            line.useWorldSpace = true;
            line.loop = true;
            line.widthMultiplier = 0.9f;
            line.startColor = line.endColor = new Color(1f, 0.15f, 0.1f, 0.95f);
            line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            int points = Mathf.Clamp(Mathf.CeilToInt(radius * Mathf.PI * 2f / 2.5f), 24, 120);
            line.positionCount = points;
            for (int i = 0; i < points; i++)
            {
                float a = i / (float)points * Mathf.PI * 2f;
                line.SetPosition(i, HighGround(origin + new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a)) * radius) + Vector3.up * 0.35f);
            }
            return root;
        }

        // The ground under a point, even on a hill well above the arena's floor (scenery only).
        private Vector3 HighGround(Vector3 point)
        {
            float best = float.NegativeInfinity;
            foreach (RaycastHit hit in Physics.RaycastAll(point + Vector3.up * 40f, Vector3.down, 80f, ~0, QueryTriggerInteraction.Ignore))
            {
                if (hit.collider.transform.IsChildOf(transform) || hit.collider is CharacterController || hit.collider.GetComponentInParent<Health>() != null) continue;
                if (hit.collider.GetComponentInParent<AllyCrab>() != null) continue;
                best = Mathf.Max(best, hit.point.y); // (RaycastAll's hits come in no order: the top one is the ground)
            }
            return new Vector3(point.x, float.IsNegativeInfinity(best) ? Home.y : best, point.z);
        }

        /// <summary>Whether <paramref name="point"/> is inside the last stand's circle on the ground.</summary>
        public static bool InCircle(Vector3 point, Vector3 origin, float radius) => Flat3(point - origin).magnitude <= radius;

        // The beam floods the ground along its line, from the mech's feet to where it lands: the player (or a crab)
        // standing on that line is hit, unless something solid is between them and the reactor.
        private void HitAlongBeam(Vector3 muzzle, Vector3 groundFrom, Vector3 end, float damage)
        {
            Vector3 a = Flat3(groundFrom), b = Flat3(end);
            if (player != null && !player.IsRespawning)
            {
                Vector3 p = player.transform.position;
                if (DistanceToSegment(Flat3(p), a, b) < laserWidth && p.y - groundFrom.y < 3.5f && !Covered(muzzle, p + Vector3.up * 0.9f))
                {
                    playerHealth.TakeDamage(damage, gameObject);
                    Shove(b - a, 0.35f);
                }
            }
            foreach (AllyCrab crab in AllyCrab.Live)
                if (crab != null && DistanceToSegment(Flat3(crab.transform.position), a, b) < laserWidth + 0.5f) crab.Knock(b - a);
        }

        private bool Covered(Vector3 from, Vector3 to)
        {
            Clip(from, to, out bool blocked);
            return blocked;
        }

        // The laser (12-07, Lawson: "more similar in style to the core worms laser but with the current color ... and
        // size"): the Core Worm's beam of three crackling additive layers (a wide glow, the reactor-green beam, a white-hot
        // core) that flicker and writhe along their length, with a flare at the chest and a splash where it lands.
        private Transform Beam()
        {
            if (beam != null) return beam;
            beam = new GameObject("Chest Laser").transform;
            Color reactor = FinalePalette.Reactor;
            beamHalo = BeamLayer("Laser Glow", new Color(reactor.r, reactor.g, reactor.b, 0.35f), new Color(reactor.r * 0.8f, reactor.g, reactor.b * 0.6f, 0.2f), 2);
            beamBody = BeamLayer("Laser Beam", Color.Lerp(reactor, Color.white, 0.3f), new Color(reactor.r, reactor.g, reactor.b, 0.95f), 3);
            beamCore = BeamLayer("Laser Heart", new Color(0.96f, 1f, 0.92f, 1f), new Color(0.92f, 1f, 0.8f, 1f), 4);
            beamFlare = MudArt.Part(beam, "Flare", Vector3.zero, Quaternion.identity, "finale_laserflare", k => { k.Smooth = true; k.Ball(Vector3.zero, 1.5f, FinalePalette.Reactor, 2, 2.4f); }, false);
            beamSplash = MudArt.Part(beam, "Splash", Vector3.zero, Quaternion.identity, "finale_lasersplash", k => { k.Smooth = true; k.Ball(Vector3.zero, new Vector3(2.2f, 0.9f, 2.2f), Quaternion.identity, new Color(0.95f, 1f, 0.7f), 2, 2.2f); }, false);
            foreach (Renderer r in beam.GetComponentsInChildren<Renderer>(true)) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return beam;
        }

        private LineRenderer BeamLayer(string name, Color start, Color end, int order)
        {
            var go = new GameObject(name);
            go.transform.SetParent(beam, false);
            var line = go.AddComponent<LineRenderer>();
            line.sharedMaterial = EffectMaterials.Additive(EffectMaterials.Look.Beam);
            line.positionCount = BeamPoints;
            line.useWorldSpace = true;
            line.numCapVertices = 6;
            line.textureMode = LineTextureMode.Stretch;
            line.startColor = start;
            line.endColor = end;
            line.sortingOrder = order;
            line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            line.receiveShadows = false;
            return line;
        }

        /// <param name="scale">How many times the chest laser's width (the last stand beam is five).</param>
        private void PlaceBeam(Vector3 from, Vector3 to, float scale = 1f)
        {
            Vector3 along = to - from;
            beam.position = from;
            beam.rotation = Quaternion.LookRotation(along.sqrMagnitude > 0.001f ? along : Vector3.forward);
            DrawBeamLayer(beamHalo, from, to, BeamHaloWidth * scale, 0.2f * scale);
            DrawBeamLayer(beamBody, from, to, BeamWidth * scale, 0.32f * scale);
            DrawBeamLayer(beamCore, from, to, BeamCoreWidth * scale, 0.1f * scale);
            beamFlare.localScale = Vector3.one * (0.9f + Random.Range(0f, 0.25f)) * Mathf.Sqrt(scale);
            beamSplash.position = to;
            beamSplash.rotation = Quaternion.identity;
            beamSplash.localScale = Vector3.one * (0.8f + Random.Range(0f, 0.4f));
        }

        // As the Core Worm's: from the chest to its end, crackling sideways (most in the middle) by up to crackle m, and
        // flickering in width, flaring a little where it lands.
        private static void DrawBeamLayer(LineRenderer line, Vector3 from, Vector3 to, float width, float crackle)
        {
            if (line == null) return;
            Vector3 along = to - from;
            Vector3 side = Vector3.Cross(along, Vector3.up);
            if (side.sqrMagnitude < 0.0001f) side = Vector3.right;
            side.Normalize();
            Vector3 lift = Vector3.Cross(side, along).normalized;
            line.positionCount = BeamPoints;
            for (int i = 0; i < BeamPoints; i++)
            {
                float k = i / (float)(BeamPoints - 1);
                float envelope = Mathf.Sin(k * Mathf.PI);
                float n = Time.time * 30f + i * 1.7f;
                Vector3 jitter = (side * (Mathf.PerlinNoise(n, 0.3f) - 0.5f) + lift * (Mathf.PerlinNoise(0.7f, n) - 0.5f)) * 2f * crackle * envelope;
                line.SetPosition(i, from + along * k + jitter);
            }
            float flicker = 1f + 0.18f * Mathf.Sin(Time.time * 47f) + 0.12f * Mathf.Sin(Time.time * 73f);
            line.startWidth = width * flicker;
            line.endWidth = width * flicker * 1.15f;
        }

        // ---------- Engine Core: the thruster charge ----------

        private IEnumerator Charge()
        {
            AttackName = "Thruster charge";
            Transform target = PickTarget(true);
            Vector3 start = transform.position;
            Vector3 toward = Flat3(target.position - start);
            if (toward.sqrMagnitude < 0.01f) toward = transform.forward;
            Vector3 direction = toward.normalized;
            float length = Mathf.Min(toward.magnitude + 8f, chargeMaxLength);
            Vector3 end = start + direction * length;
            if (agent.enabled && NavMesh.Raycast(start, end, out NavMeshHit edge, NavMesh.AllAreas)) end = edge.position;
            length = Flat(end - start);
            Telegraph strip = Paint(Telegraph.Shape.Strip, Ground(start), Quaternion.LookRotation(direction), new Vector2(chargeWidth, length + 2f), FinalePalette.Warning);
            float windup = Windup(chargeWindup);
            for (float t = 0f; t < windup; t += Time.deltaTime)
            {
                Face(end, Time.deltaTime, 6f);
                strip.Progress = t / windup;
                crouch = 1f;
                lean = 0.6f;
                thrusterHeat = Mathf.Lerp(0.2f, 0.7f, t / windup);
                yield return null;
            }
            Unpaint(strip);

            // The dash: fire roars out of the thrusters and it scrapes along the strip, leaving burning ground.
            thrusterHeat = 1f;
            lean = 1f;
            CameraShake.Add(0.25f);
            SignalLost.Audio.Sfx.PlayAt("car_engine", transform.position, 1f, 0.45f, 120f);
            bool hitPlayer = false;
            float travelled = 0f, nextFire = 0f;
            while (travelled < length)
            {
                float step = Mathf.Min(chargeSpeed * Time.deltaTime, length - travelled);
                if (agent.enabled && agent.isOnNavMesh) agent.Move(direction * step);
                else transform.position += direction * step;
                travelled += step;
                if (travelled >= nextFire)
                {
                    nextFire = travelled + 2.8f;
                    FireZone fire = FireZone.Spawn(fireTrail, Ground(transform.position - direction * 3f), 2.8f, gameObject, transform, fireTrail.duration);
                    if (fire != null) fires.Add(fire);
                    ParticleBurst.Spawn(ParticleBurst.Kind.Sand, transform.position, -direction + Vector3.up, 24, 0.8f, 7f);
                }
                if (!hitPlayer && player != null && !player.IsRespawning && Flat(player.transform.position - transform.position) < chargeWidth * 0.5f + 1.2f)
                {
                    hitPlayer = true;
                    playerHealth.TakeDamage(chargeDamage, gameObject);
                    Vector3 side = Vector3.Cross(Vector3.up, direction);
                    if (Vector3.Dot(player.transform.position - transform.position, side) < 0f) side = -side;
                    Shove(direction + side, chargeShove);
                    CameraShake.Add(0.5f);
                }
                foreach (AllyCrab crab in AllyCrab.Live)
                    if (crab != null && Flat(crab.transform.position - transform.position) < chargeWidth * 0.5f + 1f) crab.Knock(direction);
                yield return null;
            }
            fires.RemoveAll(f => f == null);
            CameraShake.Add(0.35f);
            ParticleBurst.Spawn(ParticleBurst.Kind.Smoke, transform.position + direction * 2f, Vector3.up, 50, 2f, 3f);
            thrusterHeat = 0.15f;
            lean = 0f;
            yield return new WaitForSeconds(1.1f / Tempo);
            crouch = 0f;
            chargeReady = Time.time + Cooldown(chargeCooldown);
        }

        // ---------- Stomp ----------

        private IEnumerator Stomp()
        {
            AttackName = "Stomp";
            Vector3 centre = Ground(transform.position + transform.forward * 2f);
            Telegraph disc = Paint(Telegraph.Shape.Disc, centre, Quaternion.identity, new Vector2(stompRadius, 0f), FinalePalette.Warning);
            float windup = Windup(stompWindup);
            for (float t = 0f; t < windup; t += Time.deltaTime)
            {
                disc.Progress = t / windup;
                liftR = Mathf.SmoothStep(0f, 1f, t / windup);
                yield return null;
            }
            Unpaint(disc);
            liftR = 0f;
            CameraShake.Add(0.6f);
            SignalLost.Audio.Sfx.PlayAt("laser_slam", centre, 1f, 0.35f, 120f);
            ParticleBurst.Spawn(ParticleBurst.Kind.Sand, centre, Vector3.up, 110, 1f, 10f);
            ParticleBurst.Spawn(ParticleBurst.Kind.Smoke, centre, Vector3.up, 36, 2.4f, 3f);
            StartCoroutine(Shockwave(centre, stompRadius, new Color(0.85f, 0.72f, 0.55f), 0.4f));
            if (player != null && !player.IsRespawning)
            {
                float distance = Flat(player.transform.position - centre);
                if (distance < stompRadius && player.transform.position.y - centre.y < 4f)
                {
                    playerHealth.TakeDamage(stompDamage * Mathf.Lerp(1f, 0.5f, distance / stompRadius), gameObject);
                    Shove(player.transform.position - centre, stompShove);
                }
            }
            foreach (AllyCrab crab in AllyCrab.Live)
                if (crab != null && Flat(crab.transform.position - centre) < stompRadius) crab.Knock(crab.transform.position - centre);
            closeSince = -1f;
            stompReady = Time.time + Cooldown(stompCooldown);
            yield return new WaitForSeconds(0.8f);
        }

        // A ring of dust racing out across the ground from an impact, as far as the blast reached.
        private IEnumerator Shockwave(Vector3 centre, float radius, Color color, float seconds)
        {
            Transform ring = MudArt.Part(null, "Shockwave", centre + Vector3.up * 0.1f, Quaternion.identity, "finale_shockwave", k =>
            {
                k.Lathe(Vector3.zero, Quaternion.identity, new[] { new Vector2(0.9f, 0f), new Vector2(0.97f, 0.55f), new Vector2(1.03f, 0.35f), new Vector2(1.06f, 0f) }, 32, Color.white);
            }, false);
            ring.GetComponent<MeshRenderer>().sharedMaterial = MudArt.Clear(new Color(color.r, color.g, color.b, 0.55f), 0.3f);
            ring.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            temporaries.Add(ring.gameObject);
            for (float t = 0f; t < seconds; t += Time.deltaTime)
            {
                float k = t / seconds;
                float r = Mathf.Lerp(1.5f, radius, 1f - (1f - k) * (1f - k));
                ring.localScale = new Vector3(r, Mathf.Lerp(2.4f, 0.4f, k), r);
                yield return null;
            }
            Destroy(ring.gameObject);
        }

        // ---------- Repairing ----------

        // One light volley from the shoulder pods while it kneels: a few missiles round the player.
        private IEnumerator RepairVolley()
        {
            AttackName = "Rocket volley";
            Transform target = PickTarget(true);
            hatches = 1f;
            yield return new WaitForSeconds(0.6f);
            float flight = barrageWarning * windupScale * 1.2f;
            for (int i = 0; i < repairVolleyMissiles; i++)
            {
                Vector3 spot = i == 0 ? Lead(target, flight * 0.5f) : target.position + Flat3(Random.insideUnitSphere) * barrageSpread;
                Launch(i, ClampArena(Ground(spot)), flight);
                yield return new WaitForSeconds(0.15f);
            }
            yield return new WaitForSeconds(0.5f);
            hatches = 0f;
            yield return new WaitForSeconds(flight);
        }

        // Welding sparks and blue-white flashes from the arms working on its own chest.
        private void UpdateWelding()
        {
            bool welding = Shielded && Current == State.Fighting;
            if (weldLight != null) weldLight.intensity = welding && Random.value < 0.5f ? Random.Range(2f, 6f) : 0f;
            if (!welding || Time.time < nextWeld) return;
            nextWeld = Time.time + Random.Range(0.08f, 0.2f);
            Vector3 at = Rig.Chest.TransformPoint(new Vector3(Random.Range(-2.2f, 2.2f), Random.Range(2.4f, 5f), 2.6f));
            ParticleBurst.Spawn(ParticleBurst.Kind.Sparks, at, Rig.Chest.forward + Random.onUnitSphere * 0.6f, 10, 0.12f, 6f);
            if (Random.value < 0.15f) ParticleBurst.Spawn(ParticleBurst.Kind.Smoke, at, Vector3.up, 3, 0.8f, 1.5f);
        }

        // ---------- Flight Control Module: the shoulder rocket barrage ----------

        // The hatches on the shoulder pods flip open and missiles streak up out of them, then rain down in big circles
        // round you; then another volley where you went (one more in phase 3). Each blast leaves a burning crater.
        private IEnumerator Barrage()
        {
            AttackName = "Rocket barrage";
            hatches = 1f;
            crouch = 0.3f;
            SignalLost.Audio.Sfx.PlayAt("stone_rise", Rig.Chest.position, 0.7f, 1.3f, 90f); // hatches grinding open
            yield return new WaitForSeconds(Windup(0.5f));
            int volleys = barrageVolleys + (Phase >= 3 ? 1 : 0);
            float flight = barrageWarning * windupScale / Mathf.Lerp(1f, Tempo, 0.5f);
            for (int volley = 0; volley < volleys; volley++)
            {
                Transform target = PickTarget(true);
                for (int i = 0; i < barrageMissiles; i++)
                {
                    Vector3 spot = i == 0 ? Lead(target, flight * 0.5f) : target.position + Flat3(Random.insideUnitSphere) * barrageSpread;
                    Launch(i, ClampArena(Ground(spot)), flight);
                    yield return new WaitForSeconds(0.1f);
                }
                yield return new WaitForSeconds(1.6f / Tempo);
            }
            hatches = 0f;
            crouch = 0f;
            barrageReady = Time.time + Cooldown(barrageCooldown);
        }

        private void Launch(int i, Vector3 to, float flight)
        {
            Transform muzzle = i % 2 == 0 ? Rig.PodMuzzleL : Rig.PodMuzzleR;
            Vector3 from = muzzle.position + Random.insideUnitSphere * 0.4f;
            ParticleBurst.Spawn(ParticleBurst.Kind.Smoke, from, Vector3.up, 8, 1f, 3f);
            ParticleBurst.Spawn(ParticleBurst.Kind.Fireball, from, Vector3.up, 3, 0.5f, 3f);
            StartCoroutine(Missile(from, to, flight));
        }

        private IEnumerator Missile(Vector3 from, Vector3 to, float flight)
        {
            if (Time.time >= nextLaunchSound) // a volley launches together: one whoosh every 0.12 s, not a wall of them
            {
                nextLaunchSound = Time.time + 0.12f;
                SignalLost.Audio.Sfx.PlayAt("laser_shot_weak", from, 0.75f, Random.Range(0.5f, 0.65f), 90f);
            }
            Telegraph circle = Paint(Telegraph.Shape.Disc, to, Quaternion.identity, new Vector2(barrageRadius, 0f), FinalePalette.Warning);
            Transform rocket = MudArt.Part(null, "Missile", from, Quaternion.identity, "finale_rocket", k =>
            {
                k.Prism(new Vector3(0f, -0.5f, 0f), Quaternion.identity, 0.22f, 0.22f, 1.1f, 8, FinalePalette.Steel);
                k.Prism(new Vector3(0f, 0.1f, 0f), Quaternion.identity, 0.23f, 0.23f, 0.12f, 8, FinalePalette.Hazard);
                k.Cone(new Vector3(0f, 0.45f, 0f), Quaternion.identity, 0.22f, 0.5f, 8, FinalePalette.Trim);
                for (int f = 0; f < 4; f++)
                    k.Box(Quaternion.Euler(0f, f * 90f, 0f) * new Vector3(0.24f, -0.9f, 0f), new Vector3(0.22f, 0.4f, 0.04f), Quaternion.Euler(0f, f * 90f, 0f), FinalePalette.Gunmetal);
                k.Prism(new Vector3(0f, -1.1f, 0f), Quaternion.identity, 0.16f, 0.2f, 0.16f, 8, FinalePalette.EngineGlow, 2.4f);
            }, false);
            temporaries.Add(rocket.gameObject);
            // Up out of the pod first, then over in an arc onto the circle.
            Vector3 rise = from + Vector3.up * 6f;
            Vector3 peak = Vector3.Lerp(rise, to, 0.45f) + Vector3.up * 16f;
            Vector3 last = from;
            for (float t = 0f; t < flight; t += Time.deltaTime)
            {
                float k = t / flight;
                if (circle != null) circle.Progress = k;
                Vector3 a = Vector3.Lerp(from, rise, k), b = Vector3.Lerp(rise, peak, k), c = Vector3.Lerp(peak, to, k);
                Vector3 p = Vector3.Lerp(Vector3.Lerp(a, b, k), Vector3.Lerp(b, c, k), k);
                if (rocket != null)
                {
                    rocket.position = p;
                    if ((p - last).sqrMagnitude > 0.0001f) rocket.rotation = Quaternion.FromToRotation(Vector3.up, p - last);
                }
                last = p;
                if (Random.value < 0.8f) ParticleBurst.Spawn(ParticleBurst.Kind.Smoke, p, Vector3.up, 2, 0.6f, 0.4f); // the trail
                if (Random.value < 0.3f) ParticleBurst.Spawn(ParticleBurst.Kind.Fireball, p, -rocket.up, 1, 0.25f, 2f);
                yield return null;
            }
            if (rocket != null) Destroy(rocket.gameObject);
            Unpaint(circle);
            ParticleBurst.Explosion(to, barrageRadius * 0.7f);
            CameraShake.Add(0.15f);
            Blast(to, barrageRadius, barrageDamage, 3f);
            Burn(craterFire, to, 2.2f, craterFire.duration);
        }

        // ---------- Cooling System: the tidal wave ----------

        // It raises the Cooling System gauntlet high, frost pouring off it, and drives it into the ground: a wall of
        // freezing coolant races out across the whole arena. Jump it. Phase 3 sends two, close together.
        private IEnumerator TidalWave()
        {
            AttackName = "Coolant tidal wave";
            Vector3 centre = Ground(transform.TransformPoint(new Vector3(-4.6f, 0f, 4.5f)));
            Telegraph warning = Paint(Telegraph.Shape.Disc, centre, Quaternion.identity, new Vector2(7f, 0f), FinalePalette.FrostWarning);
            float windup = Windup(waveWindup);
            raiseL = 1f;
            for (float t = 0f; t < windup; t += Time.deltaTime)
            {
                warning.Progress = t / windup;
                coolantLight.intensity = Mathf.Lerp(0f, 7f, t / windup);
                if (Random.value < 0.4f) ParticleBurst.Spawn(ParticleBurst.Kind.Mist, Rig.CoolantMuzzle.position, Vector3.down, 5, 0.8f, 2f);
                yield return null;
            }
            Unpaint(warning);
            // The punch down.
            raiseL = 0f;
            smashL = 1f;
            crouch = 1f;
            lean = 0.7f;
            yield return new WaitForSeconds(0.25f);
            coolantLight.intensity = 0f;
            CameraShake.Add(0.6f);
            SignalLost.Audio.Sfx.PlayAt("laser_slam", centre, 1f, 0.4f, 120f);
            ParticleBurst.Spawn(ParticleBurst.Kind.Water, centre, Vector3.up, 150, 0.6f, 13f);
            ParticleBurst.Spawn(ParticleBurst.Kind.Mist, centre, Vector3.up, 40, 2f, 4f);
            StartCoroutine(Shockwave(centre, 9f, FinalePalette.Coolant, 0.35f));
            int waves = Phase >= 3 ? 2 : 1;
            for (int i = 0; i < waves; i++)
            {
                StartCoroutine(Wave(centre));
                yield return new WaitForSeconds(1.1f);
            }
            smashL = 0f;
            crouch = 0f;
            lean = 0f;
            yield return new WaitForSeconds(waveReach / waveSpeed * 0.5f);
            waveReady = Time.time + Cooldown(waveCooldown);
        }

        private IEnumerator Wave(Vector3 centre)
        {
            const int segments = 72;
            var ring = new Transform[segments];
            var root = new GameObject("Coolant Wave").transform;
            temporaries.Add(root.gameObject);
            root.position = centre;
            for (int i = 0; i < segments; i++)
            {
                ring[i] = MudArt.Part(root, "Crest", Vector3.zero, Quaternion.identity, "finale_wave", k =>
                {
                    k.Box(new Vector3(0f, 0.45f, 0f), new Vector3(1f, 0.9f, 0.7f), new Color(0.55f, 0.88f, 1f), 1.1f);
                    k.Box(new Vector3(0f, 1.05f, -0.1f), new Vector3(1f, 0.35f, 0.4f), new Color(0.85f, 0.97f, 1f), 1.4f);
                }, false);
            }
            bool hitPlayer = false;
            for (float r = 1f; r < waveReach; r += waveSpeed * Time.deltaTime)
            {
                if (root == null) yield break;
                float width = 2f * Mathf.PI * r / segments * 1.08f;
                for (int i = 0; i < segments; i++)
                {
                    float a = i * Mathf.PI * 2f / segments;
                    Vector3 offset = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * r;
                    ring[i].position = centre + offset + Vector3.up * 0.05f; // the arena is level
                    ring[i].rotation = Quaternion.LookRotation(offset);
                    ring[i].localScale = new Vector3(width, 1f, 1f);
                }
                if (!hitPlayer && player != null && !player.IsRespawning && playerBody != null)
                {
                    float d = Flat(player.transform.position - centre);
                    if (Mathf.Abs(d - r) < 1.1f && playerBody.isGrounded)
                    {
                        hitPlayer = true;
                        playerHealth.TakeDamage(waveDamage, gameObject);
                        Shove(player.transform.position - centre, 6f);
                        IcePatch.Spawn(Ground(player.transform.position), 2f, 2.5f, 0.6f);
                    }
                }
                foreach (AllyCrab crab in AllyCrab.Live)
                    if (crab != null && Mathf.Abs(Flat(crab.transform.position - centre) - r) < 1.1f) crab.Knock(crab.transform.position - centre);
                yield return null;
            }
            Destroy(root.gameObject);
        }

        // ---------- Reactor: the scrap magnet ----------

        // The chest doors open and the reactor drags everything toward it for a couple of seconds; sprint against it.
        // Anyone still close when it lets go gets a ground stomp.
        private IEnumerator Magnet()
        {
            AttackName = "Scrap magnet";
            Halt();
            doors = 1f;
            armsWide = 1f;
            SignalLost.Audio.Sfx.PlayAt("magic_charge", Rig.Reactor.position, 1f, 0.5f, 120f);
            for (float t = 0f; t < magnetTime; t += Time.deltaTime)
            {
                lean = -0.35f;
                reactorBoost = 1f;
                if (player != null && !player.IsRespawning && playerBody != null && playerBody.enabled)
                {
                    Vector3 pull = transform.position - player.transform.position;
                    pull.y = 0f;
                    if (pull.magnitude < magnetRange && pull.magnitude > 5f) playerBody.MoveIfActive(pull.normalized * magnetPull * Time.deltaTime);
                    if (Random.value < 0.6f) ParticleBurst.Spawn(ParticleBurst.Kind.Sparks, player.transform.position + Vector3.up, pull.normalized, 4, 0.12f, 9f);
                }
                if (Random.value < 0.5f)
                {
                    Vector3 from = Rig.Reactor.position + Random.onUnitSphere * 6f;
                    ParticleBurst.Spawn(ParticleBurst.Kind.Sparks, from, Rig.Reactor.position - from, 4, 0.12f, 10f, 0f, FinalePalette.Reactor);
                }
                foreach (AllyCrab crab in AllyCrab.Live)
                    if (crab != null && Flat(crab.transform.position - transform.position) < magnetRange) crab.Knock(transform.position - crab.transform.position);
                yield return null;
            }
            lean = 0f;
            reactorBoost = 0f;
            doors = 0f;
            armsWide = 0f;
            if (player != null && Flat(player.transform.position - transform.position) < slamRadius + 1f)
            {
                Vector3 centre = Ground(transform.position + transform.forward * 2f);
                Telegraph disc = Paint(Telegraph.Shape.Disc, centre, Quaternion.identity, new Vector2(slamRadius, 0f), FinalePalette.Warning);
                float slamWindup = 0.6f * windupScale;
                for (float t = 0f; t < slamWindup; t += Time.deltaTime)
                {
                    disc.Progress = t / slamWindup;
                    crouch = 0.5f;
                    liftR = t / slamWindup;
                    yield return null;
                }
                Unpaint(disc);
                liftR = 0f;
                crouch = 0f;
                Blast(centre, slamRadius, slamDamage, 8f);
                StartCoroutine(Shockwave(centre, slamRadius, new Color(0.85f, 0.72f, 0.55f), 0.4f));
            }
            magnetReady = Time.time + Cooldown(magnetCooldown);
            yield return new WaitForSeconds(0.5f);
        }

        // ---------- Shared bits ----------

        // Where a target will be in a moment (it leads a running player).
        private Vector3 Lead(Transform target, float seconds)
        {
            Vector3 velocity = Vector3.zero;
            if (player != null && target == player.transform && playerBody != null) velocity = playerBody.velocity;
            velocity.y = 0f;
            return target.position + velocity * seconds;
        }

        private Vector3 ClampArena(Vector3 point)
        {
            Vector3 offset = Flat3(point - arenaCentre);
            if (offset.magnitude > arenaRadius - 3f) offset = offset.normalized * (arenaRadius - 3f);
            Vector3 p = arenaCentre + offset;
            return new Vector3(p.x, point.y, p.z);
        }

        // Damage falling off to 60% at the edge, a shove, a dust ring, and the crew bowled over.
        private void Blast(Vector3 centre, float radius, float damage, float shove)
        {
            CameraShake.Add(0.45f);
            SignalLost.Audio.Sfx.PlayAt("car_explode", centre, 0.85f, Random.Range(0.72f, 0.82f), 90f);
            ParticleBurst.Spawn(ParticleBurst.Kind.Sand, centre, Vector3.up, 90, 0.8f, 10f);
            ParticleBurst.Spawn(ParticleBurst.Kind.Smoke, centre, Vector3.up, 30, 2f, 3f);
            if (player != null && !player.IsRespawning)
            {
                float distance = Flat(player.transform.position - centre);
                if (distance < radius && player.transform.position.y - centre.y < 4f)
                {
                    playerHealth.TakeDamage(damage * Mathf.Lerp(1f, 0.6f, distance / radius), gameObject);
                    Shove(player.transform.position - centre, shove);
                }
            }
            foreach (AllyCrab crab in AllyCrab.Live)
                if (crab != null && Flat(crab.transform.position - centre) < radius) crab.Knock(crab.transform.position - centre);
        }

        private void Burn(FireStyle style, Vector3 at, float radius, float seconds)
        {
            FireZone fire = FireZone.Spawn(style, Ground(at), radius, gameObject, transform, seconds);
            if (fire != null) fires.Add(fire);
            fires.RemoveAll(f => f == null);
        }

        // ---------- Helpers ----------

        private void Halt()
        {
            if (agent.enabled && agent.isOnNavMesh) agent.isStopped = true;
        }

        private void Face(Vector3 point, float dt, float speedScale = 1f)
        {
            Vector3 toward = Flat3(point - transform.position);
            if (toward.sqrMagnitude < 0.01f) return;
            Quaternion want = Quaternion.LookRotation(toward);
            transform.rotation = Quaternion.RotateTowards(transform.rotation, want, turnRate * speedScale * dt);
        }

        private void Shove(Vector3 direction, float distance)
        {
            direction.y = 0f;
            if (direction.sqrMagnitude < 0.0001f || playerBody == null) return;
            shoveDirection = direction.normalized;
            shoveRemaining = distance;
        }

        private void UpdateShove(float dt)
        {
            if (shoveRemaining <= 0f || playerBody == null || !playerBody.enabled) return;
            float step = Mathf.Min(shoveRemaining, 12f * dt);
            playerBody.MoveIfActive(shoveDirection * step);
            shoveRemaining -= step;
        }

        // The first solid thing between two points (not the mech, not anything alive), or the end point.
        private Vector3 Clip(Vector3 from, Vector3 to, out bool blocked)
        {
            blocked = false;
            Vector3 along = to - from;
            float best = along.magnitude;
            foreach (RaycastHit hit in Physics.RaycastAll(from, along.normalized, best, ~0, QueryTriggerInteraction.Ignore))
            {
                if (hit.collider.transform.IsChildOf(transform) || hit.collider is CharacterController) continue;
                if (hit.collider.GetComponentInParent<Health>() != null || hit.collider.GetComponentInParent<AllyCrab>() != null) continue;
                if (hit.distance < best)
                {
                    best = hit.distance;
                    blocked = true;
                }
            }
            return from + along.normalized * best;
        }

        private Vector3 Ground(Vector3 point)
        {
            foreach (RaycastHit hit in Physics.RaycastAll(point + Vector3.up * 6f, Vector3.down, 30f, ~0, QueryTriggerInteraction.Ignore))
            {
                if (hit.collider.transform.IsChildOf(transform) || hit.collider is CharacterController || hit.collider.GetComponentInParent<Health>() != null) continue;
                if (hit.collider.GetComponentInParent<AllyCrab>() != null) continue;
                return hit.point;
            }
            return new Vector3(point.x, Home.y, point.z);
        }

        private static float DistanceToSegment(Vector3 p, Vector3 a, Vector3 b)
        {
            Vector3 ab = b - a;
            float t = ab.sqrMagnitude > 0f ? Mathf.Clamp01(Vector3.Dot(p - a, ab) / ab.sqrMagnitude) : 0f;
            return Vector3.Distance(p, a + ab * t);
        }

        private static float Flat(Vector3 v) => new Vector2(v.x, v.z).magnitude;
        private static Vector3 Flat3(Vector3 v) => new Vector3(v.x, 0f, v.z);

        private static Light AddLight(Transform parent, Color color, float range, float intensity)
        {
            var light = new GameObject("Glow").AddComponent<Light>();
            light.transform.SetParent(parent, false);
            light.type = LightType.Point;
            light.color = color;
            light.range = range;
            light.intensity = intensity;
            light.shadows = LightShadows.None;
            return light;
        }

        // ---------- Sound ----------
        // A heavy stomp per footfall, a servo whine while it walks and turns, its weapon charging at every warning, a
        // welding crackle while it kneels to repair, and a roar (with an engine groan) as each phase begins.

        private SignalLost.Audio.SfxLoop servo, welding;
        private float nextChargeSound, nextLaunchSound, lastYaw;

        private void SetUpSound()
        {
            servo = SignalLost.Audio.Sfx.AddLoop(gameObject, "car_engine", 0.35f, true, 6f, 60f, childName: "Servo Sound");
            welding = SignalLost.Audio.Sfx.AddLoop(gameObject, "electric_sizzle", 0.6f, true, 6f, 60f, childName: "Repair Sound");
            if (servo != null) { servo.Level = 0f; servo.Source.pitch = 1.6f; }
            if (welding != null) { welding.Level = 0f; welding.Source.pitch = 0.6f; }
            lastYaw = transform.eulerAngles.y;
        }

        private void UpdateSound(float strideBefore, float dt)
        {
            bool alive = Current == State.Fighting || Current == State.Staggered || Current == State.Waking;
            // A footfall every half stride (each foot), once it's really walking.
            if (alive && walkWeight > 0.3f && Mathf.Floor(stride / Mathf.PI) != Mathf.Floor(strideBefore / Mathf.PI))
            {
                SignalLost.Audio.Sfx.PlayAt("laser_slam", transform.position, 0.75f, Random.Range(0.38f, 0.45f), 100f);
                CameraShake.Add(0.06f);
            }
            float turning = dt > 0f ? Mathf.Abs(Mathf.DeltaAngle(lastYaw, transform.eulerAngles.y)) / dt : 0f;
            lastYaw = transform.eulerAngles.y;
            if (servo != null) servo.Level = alive ? Mathf.Clamp01(walkWeight * 0.6f + turning / 90f + struggleNow * 0.5f) : 0f;
            if (welding != null) welding.Level = Shielded && Current == State.Fighting ? 1f : 0f;
        }

        private void PhaseRoar()
        {
            SignalLost.Audio.Sfx.PlayAt("kong_roar", Rig.Chest.position, 1f, 0.45f, 140f);
            SignalLost.Audio.Sfx.PlayAt("car_engine", Rig.Chest.position, 0.8f, 0.45f, 110f); // the mechanical groan under it
        }

        private IEnumerator DefeatSound()
        {
            if (servo != null) servo.Level = 0f;
            if (welding != null) welding.Level = 0f;
            SignalLost.Audio.Sfx.PlayAt("kong_roar", Rig.Chest.position, 1f, 0.35f, 150f);
            for (int i = 0; i < 3; i++)
            {
                SignalLost.Audio.Sfx.PlayAt("car_explode", Rig.Reactor.position + Random.insideUnitSphere * 2.5f, 1f, Random.Range(0.5f, 0.7f), 150f);
                yield return new WaitForSeconds(0.45f);
            }
            yield return new WaitForSeconds(1f);
            SignalLost.Audio.Sfx.Play("part_fanfare", 0.85f, 1f, SignalLost.Audio.SoundBus.Interface);
        }

        // ---------- Animation ----------
        // Every pivot's local rotation is a plain joint angle (MechModel straightens them): pitch about X swings a limb
        // forward (negative) or back, roll about Z swings an arm out, yaw about Y turns it.

        private void Animate(float dt)
        {
            float ease = 1f - Mathf.Exp(-6f * dt);
            float quick = 1f - Mathf.Exp(-10f * dt);
            crouchNow = Mathf.Lerp(crouchNow, crouch, ease);
            leanNow = Mathf.Lerp(leanNow, lean, ease);
            liftNow = Mathf.Lerp(liftNow, liftR, 1f - Mathf.Exp(-12f * dt));
            kneelNow = Mathf.Lerp(kneelNow, kneel, 1f - Mathf.Exp(-2.5f * dt));
            deadNow = Mathf.Lerp(deadNow, Current == State.Defeated ? 1f : 0f, 1f - Mathf.Exp(-1.5f * dt));
            hunchNow = Mathf.Lerp(hunchNow, Shielded && Current == State.Fighting ? 1f : 0f, 1f - Mathf.Exp(-3f * dt));
            doorsNow = Mathf.Lerp(doorsNow, doors, 1f - Mathf.Exp(-5f * dt));
            hatchesNow = Mathf.Lerp(hatchesNow, hatches, 1f - Mathf.Exp(-7f * dt));
            wideNow = Mathf.Lerp(wideNow, armsWide, ease);
            raiseNow = Mathf.Lerp(raiseNow, raiseL, 1f - Mathf.Exp(-4f * dt));
            smashNow = Mathf.Lerp(smashNow, smashL, 1f - Mathf.Exp(-18f * dt));
            struggleNow = Mathf.Lerp(struggleNow, Climbed ? 1f : 0f, quick);
            flinch = Mathf.MoveTowards(flinch, 0f, dt * 4f);

            float speed = agent.enabled ? new Vector2(agent.velocity.x, agent.velocity.z).magnitude : 0f;
            walkWeight = Mathf.Lerp(walkWeight, Mathf.Clamp01(speed / 2f), ease);
            float strideBefore = stride;
            stride += speed * dt / 6.2f * Mathf.PI * 2f;
            UpdateSound(strideBefore, dt);
            float swing = Mathf.Sin(stride) * 24f * walkWeight;
            float lift = Mathf.Max(0f, Mathf.Cos(stride)) * walkWeight;
            float bob = Mathf.Abs(Mathf.Sin(stride)) * 0.35f * walkWeight;
            float breathe = Mathf.Sin(Time.time * 1.4f) * 0.08f;
            float shake = Mathf.Sin(Time.time * 23f) * struggleNow + flinch * 0.6f;

            // Legs: walking, crouching, kneeling (the hips drop and the knees fold).
            float kneelAll = Mathf.Max(kneelNow, smashNow * 0.5f);
            float drop = crouchNow * 1.25f + kneelAll * 4.1f;
            Rig.Hips.localPosition = hipsRest + new Vector3(0f, -drop + bob + breathe, -kneelAll * 0.8f);
            Rig.Hips.localRotation = Quaternion.Euler(kneelAll * 8f, 0f, 0f);
            float bend = crouchNow * 30f + kneelAll * 55f;
            Rig.LegL.localRotation = Quaternion.Euler(-swing - bend, 0f, 0f);
            Rig.KneeL.localRotation = Quaternion.Euler(lift * 35f + bend * 1.9f, 0f, 0f);
            Rig.FootL.localRotation = Quaternion.Euler(-bend * 0.9f + swing * 0.3f, 0f, 0f);
            float stompLift = liftNow * 60f;
            Rig.LegR.localRotation = Quaternion.Euler(swing - bend - stompLift, 0f, 0f);
            Rig.KneeR.localRotation = Quaternion.Euler(Mathf.Max(0f, -Mathf.Cos(stride)) * walkWeight * 35f + bend * 1.9f + stompLift * 1.2f, 0f, 0f);
            Rig.FootR.localRotation = Quaternion.Euler(-bend * 0.9f - swing * 0.3f, 0f, 0f);

            // The torso leans into a charge, rears back to fire the chest laser, slumps when kneeling or beaten, twists a
            // little with the stride, and bucks about with the player climbing it.
            waistYaw = Mathf.Sin(stride) * 4f * walkWeight + Mathf.Sin(Time.time * 3.1f) * 8f * struggleNow;
            float pitch = leanNow * 22f + kneelNow * 18f + deadNow * 22f + hunchNow * 26f + breathe * 20f * (1f - deadNow)
                          + smashNow * 14f - flinch * 6f + shake * 2f;
            Rig.Waist.localRotation = Quaternion.Euler(pitch, waistYaw, deadNow * 14f + shake * 3f);

            // Arms: swinging with the walk; spread wide for the laser and the magnet; the Cooling System gauntlet raised
            // high and then driven down for the tidal wave; reaching in to weld; swatting at a climbing player.
            float armSwing = swing * 0.6f + deadNow * 25f;
            Quaternion shoulderL = Quaternion.Euler(armSwing - kneelNow * 10f - wideNow * 20f, 0f, -8f - wideNow * 38f);
            Quaternion shoulderR = Quaternion.Euler(-armSwing - crouchNow * 25f - kneelNow * 10f - wideNow * 20f, 0f, 8f + crouchNow * 10f + wideNow * 38f);
            Quaternion elbowL = Quaternion.Euler(-12f - wideNow * 35f, 0f, 0f);
            Quaternion elbowR = Quaternion.Euler(-20f - crouchNow * 40f - wideNow * 35f, 0f, 0f);
            if (raiseNow > 0.01f)
            {
                float tremble = Mathf.Sin(Time.time * 30f) * 2f;
                shoulderL = Quaternion.Slerp(shoulderL, Quaternion.Euler(-165f + tremble, 0f, -12f), raiseNow);
                elbowL = Quaternion.Slerp(elbowL, Quaternion.Euler(-25f, 0f, 0f), raiseNow);
            }
            if (smashNow > 0.01f)
            {
                shoulderL = Quaternion.Slerp(shoulderL, Quaternion.Euler(-30f, 0f, -6f), smashNow);
                elbowL = Quaternion.Slerp(elbowL, Quaternion.Euler(0f, 0f, 0f), smashNow);
            }
            if (hunchNow > 0.01f)
            {
                // Repairing: both arms reach in to the chest and work at it.
                float work = Mathf.Sin(Time.time * 7f) * 8f;
                shoulderL = Quaternion.Slerp(shoulderL, Quaternion.Euler(-62f + work, 0f, 30f), hunchNow);
                shoulderR = Quaternion.Slerp(shoulderR, Quaternion.Euler(-58f - work, 0f, -30f), hunchNow);
                elbowL = Quaternion.Slerp(elbowL, Quaternion.Euler(-70f, 0f, 0f), hunchNow);
                elbowR = Quaternion.Slerp(elbowR, Quaternion.Euler(-72f, 0f, 0f), hunchNow);
            }
            if (struggleNow > 0.01f)
            {
                // The player is on it: it claws at its own chest trying to swat them off.
                float swat = Mathf.Sin(Time.time * 4.2f), swatL = Mathf.Sin(Time.time * 3.6f + 1.7f);
                shoulderR = Quaternion.Slerp(shoulderR, Quaternion.Euler(-80f + swat * 22f, 0f, -22f + swat * 10f), struggleNow);
                elbowR = Quaternion.Slerp(elbowR, Quaternion.Euler(-65f + swat * 25f, 0f, 0f), struggleNow);
                shoulderL = Quaternion.Slerp(shoulderL, Quaternion.Euler(-60f + swatL * 18f, 0f, 18f + swatL * 8f), struggleNow);
                elbowL = Quaternion.Slerp(elbowL, Quaternion.Euler(-55f + swatL * 20f, 0f, 0f), struggleNow);
            }
            Rig.ShoulderL.localRotation = shoulderL;
            Rig.ShoulderR.localRotation = shoulderR;
            Rig.ElbowL.localRotation = elbowL;
            Rig.ElbowR.localRotation = elbowR;

            // The head tracks the player (looking down at them when they climb), and droops when beaten.
            float yawWant = 0f, pitchWant = 0f;
            if (player != null && Current != State.Defeated && Current != State.Dormant)
            {
                Vector3 local = Rig.Chest.InverseTransformPoint(player.transform.position + Vector3.up * 1.5f) - Rig.Cockpit.localPosition;
                yawWant = Mathf.Clamp(Mathf.Atan2(local.x, local.z) * Mathf.Rad2Deg, -45f, 45f);
                pitchWant = Mathf.Clamp(-Mathf.Atan2(local.y, new Vector2(local.x, local.z).magnitude) * Mathf.Rad2Deg, -15f, 40f);
                if (local.z < 0f) yawWant = 0f;
            }
            if (Current == State.Dormant) pitchWant = 25f;
            pitchWant += deadNow * 35f;
            headYaw = Mathf.Lerp(headYaw, yawWant, 1f - Mathf.Exp(-3f * dt));
            headPitch = Mathf.Lerp(headPitch, pitchWant, 1f - Mathf.Exp(-3f * dt));
            Rig.Cockpit.localRotation = Quaternion.Euler(headPitch + shake * 2f, headYaw, deadNow * 12f);

            // Chest doors swing open round their outer edges; the pod hatches flip up and the pods tilt to fire.
            Rig.ChestDoorL.localRotation = Quaternion.Euler(0f, -105f * doorsNow, 0f);
            Rig.ChestDoorR.localRotation = Quaternion.Euler(0f, 105f * doorsNow, 0f);
            Rig.HatchL.localRotation = Rig.HatchR.localRotation = Quaternion.Euler(-115f * hatchesNow, 0f, 0f);
            Rig.PodL.localRotation = Rig.PodR.localRotation = Quaternion.Euler(-12f * hatchesNow, 0f, 0f);

            // The reactor throbs (faster when hurt, blazing as it charges), the dish turns, the turbine spins with the
            // thrusters.
            float hurt = 1f - HealthFraction;
            float pulse = 0.5f + 0.5f * Mathf.Sin(Time.time * (3f + hurt * 6f));
            bool alive = Current != State.Defeated;
            Rig.ReactorGlow.localScale = Vector3.one * (alive ? 0.92f + pulse * 0.16f + reactorBoost * 0.35f : 0.6f);
            reactorLight.intensity = alive ? (Current == State.Dormant ? 0.4f : 1.6f + pulse * 1.6f + reactorBoost * 8f) : 0f;
            Rig.Dish.localRotation = Quaternion.Euler(0f, Time.time * 90f, 0f);
            Rig.Turbine.localRotation *= Quaternion.Euler(0f, 0f, (200f + thrusterHeat * 1400f) * dt);
            jetL.Strength = jetR.Strength = alive ? Mathf.Lerp(jetL.Strength, thrusterHeat, ease) : 0f;
            if (Shielded) shield.localScale = new Vector3(ShieldRadius, ShieldRadius * 1.15f, ShieldRadius) * (1f + Mathf.Sin(Time.time * 3f) * 0.015f);
        }
    }
}
