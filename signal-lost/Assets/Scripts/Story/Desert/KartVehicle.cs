using System;
using System.Collections.Generic;
using SignalLost.Audio;
using SignalLost.Combat;
using SignalLost.Effects;
using SignalLost.Player;
using SignalLost.UI;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering.Universal;
using Random = UnityEngine.Random;

namespace SignalLost.Story
{
    /// <summary>
    /// Vrenn's Skimmer, rebuilt and armed (docs/desert-revamp.md; the go-kart until the 12-05 space rework, when Lawson
    /// asked for "a floating alien tank ... a lighter design"): once the repair is passed it lifts off its cradle and can be
    /// flown. The player fights the kill count and Cindermaw from it.
    /// <list type="bullet">
    /// <item><b>Flying:</b> W/S thrust and brake, A/D steer, Space air-brake; E gets on and off (not while the story has it
    /// locked: the fights are Skimmer only). It floats on its two bow pods and two side thrusters: each holds its corner about 0.75 m over the
    /// ground on a damped spring (a raycast down from the pod), so it rides over bumps and lands off jumps.</item>
    /// <item><b>The view:</b> a chase camera behind and above; the mouse swings it round, and the cannon on the nose
    /// follows wherever the crosshair points, so you can drive one way and shoot another.</item>
    /// <item><b>Rapid fire</b> (hold left click): small fast bolts from the two barrels, about eleven a second. They heat the
    /// gun; overheated, it locks until it cools.</item>
    /// <item><b>Charge shot</b> (hold right click, release): a big bolt from the charge coil that bursts on impact; a full
    /// charge does heavy damage over a wide blast.</item>
    /// <item><b>Armour:</b> the driver is safe; hits go to the kart's armour. At zero it's wrecked: it bursts, the driver is
    /// thrown clear and <see cref="Wrecked"/> lets the story reset the fight and rebuild it.</item>
    /// <item><b>Ramming:</b> driving into a creature hurts it.</item>
    /// </list>
    /// </summary>
    public sealed class KartVehicle : MonoBehaviour
    {
        public enum State { Parked, Ready, Driven, Wrecked }

        [Header("Parts (set by the installer)")]
        [SerializeField] private Transform seat;
        [SerializeField] private Transform turret;
        [SerializeField] private Transform[] muzzles = Array.Empty<Transform>();
        [SerializeField] private Transform chargeMuzzle;
        [Tooltip("What it rests on while wrecked (the ruin slabs): hidden once it flies.")]
        [SerializeField] private GameObject stands;
        [Tooltip("Lift pod mounts, bow left, bow right, stern left, stern right.")]
        [SerializeField] private Transform[] hubs = new Transform[4];

        [Header("Handling")]
        [SerializeField] private float mass = 220f;
        [SerializeField] private float topSpeed = 24f, accel = 15f, reverseSpeed = 8f, brake = 22f;
        [SerializeField] private float maxYawRate = 150f, grip = 10f;
        [Tooltip("How high each lift pod floats over the ground (m), how far below that it still feels the ground, and its spring.")]
        [SerializeField] private float hoverHeight = 0.75f, hoverReach = 0.7f, spring = 5000f, damper = 700f;
        [Tooltip("The craft's scale over its modelled size (12-05: Lawson found it small). Its body is scaled, not this root " +
                 "(the rider sits under the root); the hull box, balance and hover height scale with it.")]
        [SerializeField] private float size = 1f;

        /// <summary>The craft's scale over its modelled size (see the field); the installer sets it.</summary>
        public float Size { get => size; set => size = Mathf.Max(0.1f, value); }
        private float Hover => hoverHeight * size;

        [Header("Weapons")]
        [SerializeField] private float rapidInterval = 0.09f, rapidDamage = 7f, rapidSpeed = 95f, rapidRadius = 0.05f, rapidSpread = 0.6f;
        [Tooltip("Heat each rapid shot adds; the gun cools at heatCool a second and locks at 1 until it is back under 0.35.")]
        [SerializeField] private float heatPerShot = 0.035f, heatCool = 0.45f;
        [SerializeField] private float chargeTime = 1.2f, chargeMinDamage = 35f, chargeMaxDamage = 160f, chargeCooldown = 0.8f;
        [SerializeField] private float chargeBlastRadius = 4.5f;
        [SerializeField] private float range = 110f;

        [Header("Armour")]
        [SerializeField] private float maxArmour = 400f;
        [SerializeField] private float ramMinSpeed = 6f, ramDamagePerSpeed = 4f;

        public State Current { get; private set; } = State.Parked;
        public float Armour { get; private set; }
        public float MaxArmour => maxArmour;
        public float Armour01 => Armour / Mathf.Max(1f, maxArmour);
        public float Heat01 => heat;
        public bool Overheated => overheated;
        public float Charge01 => charging ? Mathf.Clamp01((Time.time - chargeStart) / chargeTime) : 0f;
        public float Speed => body != null ? body.linearVelocity.magnitude : 0f;
        public Rigidbody Body => body;
        public GameObject Driver => driver;
        public bool Driven => Current == State.Driven;
        /// <summary>While true the driver can't get out (the story's kart-only fights).</summary>
        public bool LockedIn { get; set; }
        public Transform Turret => turret;
        public Vector3 AimPoint { get; private set; }

        /// <summary>The kart was wrecked (the driver has been thrown clear).</summary>
        public event Action<KartVehicle> Wrecked;
        public event Action<KartVehicle> Boarded, Exited;
        /// <summary>A kart bolt hit something: the creature (null for a blast that caught something).</summary>
        public event Action<Health> BoltHit;
        public static KartVehicle Driving { get; private set; }
        /// <summary>The chase camera while someone's driving (null otherwise).</summary>
        public Camera ChaseCamera => chase != null ? chase.Cam : null;
        /// <summary>A boost pad's kick is on (a higher top speed and flames out the back).</summary>
        public bool Boosting => Time.time < boostUntil;
        private float boostUntil;

        private Rigidbody body;
        private BoxCollider hull;
        private GameObject driver;
        private Health driverHealth;
        private readonly List<Behaviour> disabled = new List<Behaviour>();
        private readonly List<Renderer> hidden = new List<Renderer>();
        private CharacterController driverBody;
        private Camera playerView;
        private KartCamera chase;
        private Vector3[] hubRest = new Vector3[4];
        private readonly bool[] contact = new bool[4];
        private readonly RaycastHit[] hits = new RaycastHit[8];
        private float throttle, steer;
        private bool handbrake, wasGrounded;
        private float nextShot, heat, chargeStart, chargeReadyAt;
        private bool overheated, charging;
        private int barrel;
        private Material boltMaterial;
        private SfxLoop engine;
        private readonly Dictionary<Health, float> rammedAt = new Dictionary<Health, float>();
        private Vector3 lastVelocity;
        private bool usingTestInput;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Driving = null;

        // ---------------------------------------------------------------- setup

        public void Configure(Transform seatPoint, Transform turretPivot, Transform[] barrels, Transform coil, GameObject jackStands, Transform[] wheelHubs)
        {
            seat = seatPoint;
            turret = turretPivot;
            muzzles = barrels;
            chargeMuzzle = coil;
            stands = jackStands;
            hubs = wheelHubs;
        }

        /// <summary>Off the stands and ready to drive (the tryout is passed, or the kart was bought).</summary>
        public void MakeDrivable()
        {
            if (Current != State.Parked && Current != State.Wrecked) return;
            if (stands != null) stands.SetActive(false);
            if (body == null)
            {
                body = GetComponent<Rigidbody>();
                if (body == null) body = gameObject.AddComponent<Rigidbody>();
            }
            body.isKinematic = false;
            body.mass = mass;
            body.interpolation = RigidbodyInterpolation.Interpolate;
            body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            body.angularDamping = 1.5f;
            body.centerOfMass = new Vector3(0f, 0.42f, 0.05f) * size;
            // 12-05 (Lawson: a crowd of enemies round the kart made it "clip through the floor or bounce very high"): the
            // enemies are moved by their NavMesh agents, so they shove like walls; push the kart out of them gently.
            body.maxDepenetrationVelocity = 2f;
            hull = GetComponent<BoxCollider>();
            if (hull != null)
            {
                // Clear of the ground (the pods float it), the hull and its strakes, the pods and thrusters inside it for walls.
                hull.center = new Vector3(0f, 0.48f, 0.2f) * size;
                hull.size = new Vector3(1.4f, 0.5f, 3.0f) * size;
                hull.sharedMaterial = new PhysicsMaterial("Skimmer") { dynamicFriction = 0.1f, staticFriction = 0.1f, bounciness = 0.15f,
                    frictionCombine = PhysicsMaterialCombine.Minimum };
            }
            for (int i = 0; i < hubs.Length && i < 4; i++) if (hubs[i] != null) hubRest[i] = transform.InverseTransformPoint(hubs[i].position);
            Armour = maxArmour;
            Current = State.Ready;
            if (engine == null) engine = Sfx.AddLoop(gameObject, "bike_engine", 0.45f, true, 3f, 40f, childName: "Skimmer Thruster");
            if (engine != null) engine.Level = 0f;
        }

        /// <summary>Back to parked and still (not drivable), e.g. left wrecked after the fight.</summary>
        public void Park()
        {
            if (Driven) Exit(true);
            if (body != null) { body.linearVelocity = Vector3.zero; body.angularVelocity = Vector3.zero; body.isKinematic = true; }
            if (engine != null) engine.Level = 0f;
            Current = State.Parked;
        }

        public bool Damaged { get; private set; }
        private Transform looseWheel;

        /// <summary>Towed away (bought and repaired: the kart now waits at camp instead).</summary>
        public void Tow()
        {
            if (looseWheel != null) looseWheel.gameObject.SetActive(false);
            gameObject.SetActive(false);
        }

        /// <summary>
        /// Left wrecked after the Cindermaw fight: parked, smoking, a bow pod knocked off and the cannon drooping.
        /// Not drivable; Eugene sells it repaired (<see cref="KartGarage"/>).
        /// </summary>
        public void SetDamaged()
        {
            Park();
            Damaged = true;
            if (hubs.Length > 0 && hubs[0] != null && hubs[0].childCount > 0)
            {
                Transform wheel = hubs[0].GetChild(0);
                looseWheel = wheel;
                wheel.SetParent(transform.parent, true);
                Vector3 beside = transform.position + (-transform.right * 1.6f + transform.forward * 1.4f) * size;
                float floor = Physics.Raycast(beside + Vector3.up * 3f, Vector3.down, out RaycastHit ground, 8f, ~0, QueryTriggerInteraction.Ignore) ? ground.point.y : transform.position.y;
                wheel.SetPositionAndRotation(new Vector3(beside.x, floor + 0.16f, beside.z), Quaternion.Euler(0f, 0f, 70f) * transform.rotation);
            }
            if (turret != null) turret.localRotation = Quaternion.Euler(28f, -35f, 0f);
            transform.rotation = transform.rotation * Quaternion.Euler(0f, 0f, 6f);
            StartCoroutine(Smoulder());
        }

        private System.Collections.IEnumerator Smoulder()
        {
            while (Damaged && isActiveAndEnabled)
            {
                ParticleBurst.Spawn(ParticleBurst.Kind.Smoke, transform.TransformPoint(new Vector3(0f, 0.8f, -0.8f) * size), Vector3.up, 4, 0.3f, 1.2f, 25f);
                yield return new WaitForSeconds(0.9f);
            }
        }

        /// <summary>Repaired (full armour) and set down at a spot, ready to drive.</summary>
        public void Rebuild(Vector3 position, Quaternion rotation)
        {
            if (Driven) Exit(true);
            if (body != null)
            {
                body.isKinematic = true;
                body.position = position;
                body.rotation = rotation;
            }
            transform.SetPositionAndRotation(position, rotation);
            Physics.SyncTransforms();
            Current = State.Wrecked; // so MakeDrivable runs again
            MakeDrivable();
            if (body != null) { body.linearVelocity = Vector3.zero; body.angularVelocity = Vector3.zero; }
        }

        private void Awake()
        {
            if (boltMaterial == null)
            {
                Shader shader = Shader.Find("Universal Render Pipeline/Unlit");
                if (shader != null)
                {
                    boltMaterial = new Material(shader) { name = "Kart Bolt" };
                    boltMaterial.color = new Color(0.35f, 0.95f, 1f);
                    if (boltMaterial.HasProperty("_BaseColor")) boltMaterial.SetColor("_BaseColor", new Color(0.35f, 0.95f, 1f));
                }
            }
        }

        // ---------------------------------------------------------------- getting in and out

        public bool CanBoard => Current == State.Ready && driver == null;

        public bool Board(GameObject who)
        {
            if (!CanBoard || who == null) return false;
            driver = who;
            driverHealth = who.GetComponentInParent<Health>();
            driverBody = who.GetComponent<CharacterController>();
            disabled.Clear();
            foreach (Behaviour b in new Behaviour[] { who.GetComponent<FirstPersonController>(), who.GetComponent<PlayerInteractor>(),
                         who.GetComponent<MiningLaser>(), who.GetComponent<PlayerFlask>() })
                if (b != null && b.enabled) { b.enabled = false; disabled.Add(b); }
            if (driverBody != null) driverBody.enabled = false;
            who.GetComponent<PlayerGear>()?.Holster(this);
            var laser = who.GetComponent<MiningLaser>();
            if (laser != null && laser.EnergyMaterial != null) boltMaterial = laser.EnergyMaterial;
            SignalLost.Mudlands.DrunkDriving.Instance?.Block(this);
            if (driverHealth != null)
            {
                driverHealth.Invulnerable = true;
                driverHealth.Blocked += OnDriverHit;
            }
            who.transform.SetParent(seat != null ? seat : transform, false);
            who.transform.localPosition = Vector3.zero;
            who.transform.localRotation = Quaternion.identity;
            hidden.Clear();
            foreach (Renderer r in who.GetComponentsInChildren<Renderer>())
                if (r.enabled) { r.enabled = false; hidden.Add(r); }
            playerView = who.GetComponentInChildren<Camera>();
            if (playerView != null)
            {
                chase = KartCamera.Create(playerView, this);
                playerView.enabled = false;
            }
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
            Current = State.Driven;
            Driving = this;
            Sfx.PlayAt("rev", transform.position, 0.8f, 1.4f, 30f);
            Boarded?.Invoke(this);
            return true;
        }

        /// <summary>Gets out (beside the kart). Refused while <see cref="LockedIn"/>, unless forced.</summary>
        public bool Exit(bool force = false)
        {
            if (driver == null || (LockedIn && !force)) return false;
            GameObject who = driver;
            driver = null;
            if (driverHealth != null)
            {
                driverHealth.Blocked -= OnDriverHit;
                driverHealth.Invulnerable = false;
            }
            who.transform.SetParent(null, true);
            Vector3 beside = transform.position - transform.right * 1.8f + Vector3.up * 0.3f;
            if (Physics.Raycast(beside + Vector3.up * 3f, Vector3.down, out RaycastHit ground, 8f, ~0, QueryTriggerInteraction.Ignore)) beside = ground.point + Vector3.up * 0.05f;
            who.transform.SetPositionAndRotation(beside, Quaternion.Euler(0f, transform.eulerAngles.y, 0f));
            foreach (Renderer r in hidden) if (r != null) r.enabled = true;
            hidden.Clear();
            if (driverBody != null) driverBody.enabled = true;
            foreach (Behaviour b in disabled) if (b != null) b.enabled = true; // the controller captures the cursor again
            disabled.Clear();
            who.GetComponent<PlayerGear>()?.Unholster(this);
            SignalLost.Mudlands.DrunkDriving.Instance?.Unblock(this);
            if (chase != null) chase.Release();
            chase = null;
            if (playerView != null) playerView.enabled = true;
            charging = false;
            if (Current == State.Driven) Current = State.Ready;
            if (Driving == this) Driving = null;
            Exited?.Invoke(this);
            return true;
        }

        private void OnDriverHit(Health _, float amount, GameObject source) => TakeHit(amount);

        /// <summary>Damage to the kart's armour (hits on the driver come here while driving).</summary>
        public void TakeHit(float amount)
        {
            if (Current != State.Driven && Current != State.Ready || amount <= 0f) return;
            Armour = Mathf.Max(0f, Armour - amount);
            CameraShake.Add(Mathf.Clamp(amount / 60f, 0.05f, 0.4f));
            Sfx.PlayAt("scrap_clink_" + Random.Range(1, 4), transform.position, 0.7f, 0.7f, 30f);
            if (Armour <= 0f) Wreck();
        }

        /// <summary>A shield pickup (12-05): armour back, up to full. Returns how much it restored.</summary>
        public float Repair(float amount)
        {
            if (Current != State.Driven && Current != State.Ready || amount <= 0f) return 0f;
            float before = Armour;
            Armour = Mathf.Min(maxArmour, Armour + amount);
            return Armour - before;
        }

        private void Wreck()
        {
            ParticleBurst.Spawn(ParticleBurst.Kind.Smoke, transform.position + Vector3.up, Vector3.up, 40, 1.5f, 3f, 80f);
            ParticleBurst.Spawn(ParticleBurst.Kind.Sparks, transform.position + Vector3.up * 0.6f, Vector3.up, 40, 0.8f, 8f, 80f, new Color(1f, 0.6f, 0.2f));
            Sfx.PlayAt("car_explode", transform.position, 1f, 1.1f, 60f);
            CameraShake.Add(0.6f);
            MiniBossHudMessage("SKIMMER DOWN!", new Color(1f, 0.5f, 0.35f));
            if (driver != null) Exit(true);
            if (body != null) { body.linearVelocity *= 0.2f; }
            if (engine != null) engine.Level = 0f;
            Current = State.Wrecked;
            Wrecked?.Invoke(this);
        }

        private static void MiniBossHudMessage(string text, Color colour) => SignalLost.Enemies.Desert.MiniBossHud.Message(text, colour, 2.5f);

        // The walking player rides along at the seat and must not show (their arms and tools hang in front of the eye):
        // hidden on boarding, and re-hidden while driving, since the holster can show a tool again after the first pass.
        private float nextHide;
        private void LateUpdate()
        {
            UpdateChargeGlow();
            if (!Driven || driver == null || Time.time < nextHide) return;
            nextHide = Time.time + 0.2f;
            foreach (Renderer r in driver.GetComponentsInChildren<Renderer>())
                if (r.enabled) { r.enabled = false; hidden.Add(r); }
        }

        // ---------------------------------------------------------------- the charge glow
        // (12-02, Lawson: the charge "isnt visually communicated") The charge coil's muzzle glows as it charges: a hot ball
        // and a light that grow and brighten; at full charge it flashes, sparks and then pulses, with a sound, so you know
        // to let go.
        private Transform glow;
        private Light glowLight;
        private bool fullShown;

        private void UpdateChargeGlow()
        {
            float c = Charge01;
            if (!charging)
            {
                if (glow != null && glow.gameObject.activeSelf) glow.gameObject.SetActive(false);
                fullShown = false;
                return;
            }
            if (glow == null) BuildGlow();
            if (glow == null) return;
            if (!glow.gameObject.activeSelf) glow.gameObject.SetActive(true);
            bool full = c >= 1f;
            if (full && !fullShown)
            {
                fullShown = true;
                Transform at = chargeMuzzle != null ? chargeMuzzle : turret;
                ParticleBurst.Spawn(ParticleBurst.Kind.Sparks, at.position, at.forward, 24, 0.15f, 5f, 80f, new Color(0.6f, 1f, 1f));
                Sfx.PlayAt("laser_charge_full", at.position, 0.9f, 1.1f, 40f);
                Say("FULL CHARGE! Let go!");
            }
            float pulse = full ? 1f + 0.25f * Mathf.Sin(Time.time * 18f) : 1f;
            glow.localScale = Vector3.one * Mathf.Lerp(0.04f, 0.22f, c) * pulse;
            if (glowLight != null)
            {
                glowLight.intensity = Mathf.Lerp(0.5f, 6f, c) * pulse;
                glowLight.range = Mathf.Lerp(1.5f, 5f, c);
            }
        }

        private void BuildGlow()
        {
            Transform at = chargeMuzzle != null ? chargeMuzzle : turret;
            if (at == null) return;
            GameObject ball = MiningLaser.VisualPrimitive(PrimitiveType.Sphere, "Charge Glow", boltMaterial);
            glow = ball.transform;
            glow.SetParent(at, false);
            glow.localPosition = Vector3.forward * 0.04f;
            var lightObject = new GameObject("Charge Light");
            lightObject.transform.SetParent(glow, false);
            glowLight = lightObject.AddComponent<Light>();
            glowLight.type = LightType.Point;
            glowLight.shadows = LightShadows.None;
            glowLight.color = boltMaterial != null && boltMaterial.HasProperty("_BaseColor") ? boltMaterial.GetColor("_BaseColor") : new Color(0.4f, 0.95f, 1f);
            glow.gameObject.SetActive(false);
        }

        /// <summary>The glow's size on the muzzle now (0 when hidden); for tests.</summary>
        public float ChargeGlowSize => glow != null && glow.gameObject.activeSelf ? glow.localScale.x : 0f;
        public bool FullChargeShown => fullShown;

        // ---------------------------------------------------------------- Spark Ticks
        /// <summary>
        /// Bucks clinging Spark Ticks off (12-02, Lawson: "impossible to shake the bugs off ... ensure that it is always
        /// possible"). In the kart you can't swing or jump, so Space (the handbrake) gives the kart a jolt that throws
        /// them all off, and every charge shot zaps them off too. Returns how many came off.
        /// </summary>
        public int ShakeOffTicks(bool jolt)
        {
            int count = SignalLost.Enemies.Desert.SparkTick.ShakeOffAll();
            if (count == 0) return 0;
            if (jolt && body != null) body.AddForce(Vector3.up * 2.5f, ForceMode.VelocityChange);
            CameraShake.Add(0.2f);
            Sfx.PlayAt("crab_block", transform.position, 0.7f, 1.4f, 30f);
            Say(count == 1 ? "Shook it off!" : $"Shook {count} off!");
            return count;
        }

        // ---------------------------------------------------------------- input

        private void Update()
        {
            if (Current != State.Driven || driver == null) return;
            if (usingTestInput) return;
            Keyboard k = Keyboard.current;
            Mouse m = Mouse.current;
            bool menu = UiMenus.AnyOpen;
            float t = 0f, s = 0f;
            if (k != null && !menu)
            {
                if (k.wKey.isPressed || k.upArrowKey.isPressed) t += 1f;
                if (k.sKey.isPressed || k.downArrowKey.isPressed) t -= 1f;
                if (k.dKey.isPressed || k.rightArrowKey.isPressed) s += 1f;
                if (k.aKey.isPressed || k.leftArrowKey.isPressed) s -= 1f;
            }
            SetInput(t, s, k != null && !menu && k.spaceKey.isPressed);
            if (k != null && !menu && k.spaceKey.wasPressedThisFrame && SignalLost.Enemies.Desert.SparkTick.LatchedCount > 0) ShakeOffTicks(true);
            if (!menu && SignalLost.Core.KeyBindings.WasPressed("interact"))
            {
                if (!Exit()) Say("Skimmer only! Vrenn's orders.");
                return;
            }
            UpdateAim();
            if (m != null && !menu)
            {
                if (m.leftButton.isPressed) FireRapid();
                if (m.rightButton.wasPressedThisFrame) BeginCharge();
                if (m.rightButton.wasReleasedThisFrame) ReleaseCharge();
            }
            CoolDown(Time.deltaTime);
        }

        public void SetInput(float throttleInput, float steerInput, bool handbrakeInput)
        {
            throttle = Mathf.Clamp(throttleInput, -1f, 1f);
            steer = Mathf.Clamp(steerInput, -1f, 1f);
            handbrake = handbrakeInput;
        }

        /// <summary>Tests: drive and shoot by code (the keyboard and mouse are ignored while on).</summary>
        public void UseTestInput(bool on) => usingTestInput = on;

        // ---------------------------------------------------------------- the turret

        private void UpdateAim()
        {
            Camera cam = chase != null ? chase.Cam : null;
            if (cam == null) return;
            Ray ray = cam.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
            AimAt(FirstHit(ray.origin, ray.direction, range, out RaycastHit hit) ? hit.point : ray.origin + ray.direction * range);
        }

        /// <summary>Turns the turret toward a point (within its arcs).</summary>
        public void AimAt(Vector3 point)
        {
            AimPoint = point;
            if (turret == null) return;
            Vector3 local = transform.InverseTransformDirection(point - turret.position);
            // (12-02) It turns all the way round and well up and down, quickly, so the barrels always point where you shoot.
            float yaw = Mathf.Atan2(local.x, local.z) * Mathf.Rad2Deg;
            float flat = new Vector2(local.x, local.z).magnitude;
            float pitch = Mathf.Clamp(-Mathf.Atan2(local.y, flat) * Mathf.Rad2Deg, -50f, 25f);
            Quaternion want = Quaternion.Euler(pitch, yaw, 0f);
            turret.localRotation = Quaternion.RotateTowards(turret.localRotation, want, 900f * Time.deltaTime);
        }

        public bool FireRapid()
        {
            if (Time.time < nextShot || overheated || charging) return false;
            nextShot = Time.time + rapidInterval;
            Transform muzzle = muzzles.Length > 0 ? muzzles[barrel++ % muzzles.Length] : turret;
            if (muzzle == null) return false;
            // Along the barrel, so the bolts visibly leave the way the gun points (the turret tracks the crosshair).
            Vector3 dir = muzzle.forward;
            dir = Quaternion.Euler(Random.Range(-rapidSpread, rapidSpread), Random.Range(-rapidSpread, rapidSpread), 0f) * dir;
            LaserBolt.Spawn(boltMaterial, muzzle.position, dir, muzzle.position - dir * 0.3f, rapidDamage, rapidSpeed, rapidRadius, range, ~0, transform, h => BoltHit?.Invoke(h));
            Sfx.PlayAt("laser_shot_weak", muzzle.position, 0.35f, Random.Range(1.35f, 1.55f), 40f);
            heat += heatPerShot;
            if (heat >= 1f)
            {
                heat = 1f;
                overheated = true;
                Sfx.PlayAt("laser_fizzle", transform.position, 0.8f, 1f, 30f);
                Say("Overheated! Let it cool.");
            }
            return true;
        }

        private void CoolDown(float dt)
        {
            heat = Mathf.Max(0f, heat - heatCool * dt);
            if (overheated && heat < 0.35f) overheated = false;
        }

        /// <summary>Tests: cools the gun by dt seconds.</summary>
        public void CoolForTests(float dt) => CoolDown(dt);

        public void BeginCharge()
        {
            if (charging || Time.time < chargeReadyAt) return;
            charging = true;
            chargeStart = Time.time;
            Sfx.PlayAt("laser_charge", transform.position, 0.6f, 1.1f, 30f);
        }

        /// <summary>Lets the charge go: a weak tap fizzles, otherwise a big bolt that bursts on impact.</summary>
        public bool ReleaseCharge(float forceCharge = -1f)
        {
            if (!charging) return false;
            float c = forceCharge >= 0f ? Mathf.Clamp01(forceCharge) : Charge01;
            charging = false;
            if (c < 0.2f)
            {
                Sfx.PlayAt("laser_fizzle", transform.position, 0.5f, 1.2f, 30f);
                return false;
            }
            Transform muzzle = chargeMuzzle != null ? chargeMuzzle : turret;
            Vector3 dir = muzzle.forward;
            float damage = Mathf.Lerp(chargeMinDamage, chargeMaxDamage, c);
            LaserBolt bolt = LaserBolt.Spawn(boltMaterial, muzzle.position, dir, muzzle.position - dir * 0.3f, damage, Mathf.Lerp(55f, 75f, c),
                Mathf.Lerp(0.14f, 0.35f, c), range, ~0, transform, h => BoltHit?.Invoke(h));
            bolt.SetBlast(Mathf.Lerp(1.5f, chargeBlastRadius, c), 0.4f, Mathf.Lerp(2f, 8f, c));
            Sfx.PlayAt(c >= 1f ? "laser_shot_strong" : "laser_blast", muzzle.position, 0.9f, 0.9f, 50f);
            CameraShake.Add(0.1f + 0.2f * c);
            if (body != null) body.AddForce(-dir * 2.5f * c, ForceMode.VelocityChange);
            chargeReadyAt = Time.time + chargeCooldown;
            ShakeOffTicks(false); // the discharge zaps clinging ticks off
            return true;
        }

        private bool FirstHit(Vector3 from, Vector3 dir, float length, out RaycastHit best)
        {
            best = default;
            int n = Physics.RaycastNonAlloc(from, dir, hits, length, ~0, QueryTriggerInteraction.Ignore);
            float nearest = float.MaxValue;
            bool found = false;
            for (int i = 0; i < n; i++)
            {
                if (hits[i].collider.transform.IsChildOf(transform)) continue;
                if (hits[i].distance < nearest) { nearest = hits[i].distance; best = hits[i]; found = true; }
            }
            return found;
        }

        // ---------------------------------------------------------------- driving

        private void FixedUpdate()
        {
            if (body == null || body.isKinematic || Current == State.Parked) return;
            float dt = Time.fixedDeltaTime;
            bool driven = Current == State.Driven;
            Vector3 up = transform.up;
            int grounded = 0;
            Vector3 normal = Vector3.zero;
            float load = mass * -Physics.gravity.y / 4f, bob = 0.03f * Mathf.Sin(Time.time * 2.6f);
            for (int i = 0; i < 4 && i < hubs.Length; i++)
            {
                // Each lift pod floats its corner: a spring toward hoverHeight over the ground under it, damped.
                Vector3 pod = transform.TransformPoint(hubRest[i]);
                Vector3 from = pod + up * 0.25f;
                contact[i] = Cast(from, -up, 0.25f + Hover + hoverReach, out RaycastHit hit);
                if (!contact[i]) continue;
                grounded++;
                normal += hit.normal;
                float gap = hit.distance - 0.25f;
                float force = load + (Hover + bob * (i < 2 ? 1f : -1f) - gap) * spring - Vector3.Dot(body.GetPointVelocity(pod), up) * damper;
                force *= Mathf.Clamp01((Hover + hoverReach - gap) / hoverReach * 2f);
                body.AddForceAtPosition(up * Mathf.Max(0f, force), pod);
                if (driven && Random.value < 0.06f * Mathf.Clamp01(Speed / 6f + 0.3f))
                    ParticleBurst.Spawn(ParticleBurst.Kind.Sand, hit.point + Vector3.up * 0.05f, Vector3.up * 0.3f - transform.forward, 1, 0.35f, 2f, 70f, new Color(0.62f, 0.5f, 0.36f, 0.4f));
            }
            Vector3 velocity = body.linearVelocity;
            if (grounded >= 2)
            {
                normal.Normalize();
                Vector3 forward = Vector3.ProjectOnPlane(transform.forward, normal).normalized;
                Vector3 right = Vector3.Cross(normal, forward);
                float fwd = Vector3.Dot(velocity, forward), side = Vector3.Dot(velocity, right);
                float t = driven ? throttle : 0f, s = driven ? steer : 0f;
                bool hb = driven && handbrake;
                float drive = 0f;
                float top = topSpeed * (Boosting ? 1.45f : 1f);
                if (t > 0.05f) drive = fwd < -0.5f ? brake : accel * t * Mathf.Sqrt(Mathf.Clamp01(1f - fwd / top));
                else if (t < -0.05f) drive = fwd > 0.5f ? -brake : -accel * 0.7f * -t * Mathf.Clamp01(1f + fwd / reverseSpeed);
                if (hb || !driven) drive -= Mathf.Sign(fwd) * Mathf.Min(Mathf.Abs(fwd) / dt, hb ? 6f : 3f);
                body.AddForce(forward * drive, ForceMode.Acceleration);
                float drag = 0.6f + (Mathf.Abs(t) < 0.05f ? 1.6f : 0f);
                body.AddForce(-forward * Mathf.Min(Mathf.Abs(fwd), drag * dt) * Mathf.Sign(fwd), ForceMode.VelocityChange);
                float g = hb ? 1.6f : grip;
                body.AddForce(-right * side * Mathf.Clamp01(g * dt), ForceMode.VelocityChange);
                float speedFactor = Mathf.Clamp01(Mathf.Abs(fwd) / 4f) / (1f + Mathf.Abs(fwd) / 45f);
                float yaw = s * maxYawRate * speedFactor * Mathf.Sign(fwd == 0f ? 1f : fwd) * (hb ? 1.5f : 1f);
                Vector3 local = transform.InverseTransformDirection(body.angularVelocity);
                local.y = Mathf.MoveTowards(local.y, yaw * Mathf.Deg2Rad, (hb ? 10f : 7f) * dt);
                local.x *= 1f - 4f * dt;
                local.z *= 1f - 4f * dt;
                body.angularVelocity = transform.TransformDirection(local);
                // Leaning into turns, like a bike.
                body.AddTorque(transform.forward * (-s * Mathf.Clamp01(Mathf.Abs(fwd) / 12f) * 2.2f), ForceMode.Acceleration);
                if (!wasGrounded && lastVelocity.y < -4f) CameraShake.Add(0.15f);
            }
            else
            {
                // In the air: level out so jumps land on the pods.
                body.AddTorque(Vector3.Cross(transform.up, Vector3.up) * 8f, ForceMode.Acceleration);
            }
            wasGrounded = grounded >= 2;
            body.AddForce(-velocity * velocity.magnitude * 0.004f, ForceMode.Acceleration);
            // Flipped and stuck: set it back the right way up.
            if (Vector3.Dot(transform.up, Vector3.up) < 0.2f && Speed < 1f)
            {
                body.MoveRotation(Quaternion.Euler(0f, transform.eulerAngles.y, 0f));
                body.MovePosition(body.position + Vector3.up * 0.6f);
            }
            KeepOnTheGround();
            if (driven) PassThroughSmallFry();
            lastVelocity = velocity;
            if (engine != null) engine.Level = driven ? 0.4f + 0.6f * Mathf.Clamp01(Speed / topSpeed) : 0f;
            if (engine != null && engine.Source != null) engine.Source.pitch = 0.8f + Mathf.Clamp01(Speed / topSpeed) * 0.9f;
            TrimPods();
        }

        private Collider[] ownColliders;
        private readonly Collider[] nearby = new Collider[32];
        private readonly HashSet<Collider> ignoring = new HashSet<Collider>();

        // Small enemies (not bosses) don't push the kart about at all (12-05: a crowd of NavMesh-driven enemies shoved it
        // into the ground or launched it). They go through its body instead; driving into one at speed still rams it.
        private void PassThroughSmallFry()
        {
            if (ownColliders == null) ownColliders = GetComponentsInChildren<Collider>();
            int n = Physics.OverlapBoxNonAlloc(transform.TransformPoint(new Vector3(0f, 0.6f, 0f) * size), new Vector3(1.4f, 0.9f, 1.6f) * size, nearby, transform.rotation, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
            {
                Collider c = nearby[i];
                if (c == null || c.transform.IsChildOf(transform)) continue;
                Health target = c.GetComponentInParent<Health>();
                if (target == null || target == driverHealth || target.GetComponentInParent<SignalLost.Enemies.Desert.DesertMiniBoss>() != null) continue;
                if (ignoring.Add(c))
                    foreach (Collider own in ownColliders) if (own != null && !own.isTrigger) Physics.IgnoreCollision(own, c, true);
                // A ram (what OnCollisionEnter did before they stopped colliding).
                if (target.IsDead || Speed < ramMinSpeed) continue;
                if (rammedAt.TryGetValue(target, out float at) && Time.time - at < 0.6f) continue;
                Vector3 to = c.bounds.center - transform.position;
                if (Vector3.Dot(to, body.linearVelocity) <= 0f) continue; // only what it's driving into
                rammedAt[target] = Time.time;
                target.TakeDamage(Speed * ramDamagePerSpeed, driver);
                Sfx.PlayAt("car_crash", c.bounds.center, 0.7f, 1.2f, 40f);
                TakeHit(Speed * 0.6f);
            }
            ignoring.RemoveWhere(c => c == null);
        }

        /// <summary>How high the kart may rise, m/s: the jumps and the kicker at a boosted top speed stay under it.</summary>
        private const float MaxRise = 9f;
        public int GroundRescues { get; private set; }

        // A swarm pressing on the kart can launch it or shove it into the ground: cap how fast it rises, and if it has sunk
        // under the ground, lift it back on top.
        private void KeepOnTheGround()
        {
            Vector3 v = body.linearVelocity;
            if (v.y > MaxRise) body.linearVelocity = new Vector3(v.x, MaxRise, v.z);
            Vector3 origin = body.position;
            if (Cast(origin + Vector3.up * 2.5f, Vector3.down, 2.5f, out RaycastHit ground) && ground.point.y > origin.y + 0.3f && ground.normal.y > 0.5f)
            {
                body.position = new Vector3(origin.x, ground.point.y + 0.35f, origin.z);
                if (body.linearVelocity.y < 0f) body.linearVelocity = new Vector3(body.linearVelocity.x, 0f, body.linearVelocity.z);
                GroundRescues++;
            }
        }

        private bool Cast(Vector3 from, Vector3 dir, float length, out RaycastHit best)
        {
            best = default;
            int n = Physics.RaycastNonAlloc(from, dir, hits, length, ~0, QueryTriggerInteraction.Ignore);
            float nearest = float.MaxValue;
            bool found = false;
            for (int i = 0; i < n; i++)
            {
                Collider c = hits[i].collider;
                if (c.transform.IsChildOf(transform)) continue;
                if (c.GetComponentInParent<Health>() != null) continue; // creatures are not road
                if (hits[i].distance < nearest) { nearest = hits[i].distance; best = hits[i]; found = true; }
            }
            return found;
        }

        // The bow pods trim into the turn (they used to be the steered wheels).
        private void TrimPods()
        {
            for (int i = 0; i < 2 && i < hubs.Length; i++)
            {
                if (hubs[i] == null) continue;
                float baseYaw = i == 0 ? 180f : 0f;
                hubs[i].localRotation = Quaternion.Euler(0f, baseYaw + (Driven ? steer * 14f : 0f), Driven ? steer * 6f : 0f);
            }
        }

        /// <summary>
        /// A boost pad (12-05): a kick of speed along <paramref name="direction"/> and a higher top speed for a moment.
        /// Only while driven and on the ground.
        /// </summary>
        public bool Boost(Vector3 direction, float kick, float seconds)
        {
            if (!Driven || body == null || body.isKinematic) return false;
            // Either way over it (12-05, Lawson: "the speed boosts dont currently work": they refused anyone driving the
            // other way round): the kick goes the way the kart is pointing along the pad.
            Vector3 along = Vector3.ProjectOnPlane(direction, Vector3.up).normalized;
            float facing = Vector3.Dot(Vector3.ProjectOnPlane(transform.forward, Vector3.up).normalized, along);
            if (Mathf.Abs(facing) < 0.3f) return false; // across it, sideways
            if (facing < 0f) along = -along;
            float now = Vector3.Dot(body.linearVelocity, along);
            float want = topSpeed * 1.45f;
            body.AddForce(along * Mathf.Clamp(want - now, 0f, kick), ForceMode.VelocityChange);
            boostUntil = Time.time + seconds;
            StartCoroutine(BoostFlames());
            Sfx.PlayAt("rev", transform.position, 0.9f, 1.6f, 30f);
            CameraShake.Add(0.12f);
            return true;
        }

        private System.Collections.IEnumerator BoostFlames()
        {
            while (Boosting)
            {
                ParticleBurst.Spawn(ParticleBurst.Kind.Fireball, transform.TransformPoint(new Vector3(Random.value < 0.5f ? -0.1f : 0.1f, 0.46f, -1.5f) * size), -transform.forward, 2, 0.3f, 6f, 10f,
                    new Color(0.5f, 1f, 0.95f));
                yield return new WaitForSeconds(0.04f);
            }
        }

        // ---------------------------------------------------------------- ramming

        private void OnCollisionEnter(Collision collision)
        {
            if (!Driven) return;
            float speed = collision.relativeVelocity.magnitude;
            Health target = collision.collider.GetComponentInParent<Health>();
            if (target == null || target == driverHealth || target.IsDead) return;
            if (speed < ramMinSpeed) return;
            if (rammedAt.TryGetValue(target, out float at) && Time.time - at < 0.6f) return;
            rammedAt[target] = Time.time;
            target.TakeDamage(speed * ramDamagePerSpeed, driver);
            Sfx.PlayAt("car_crash", collision.GetContact(0).point, 0.7f, 1.2f, 40f);
            TakeHit(speed * 0.6f);
        }

        // ---------------------------------------------------------------- HUD

        private string say = "";
        private float sayUntil;
        private void Say(string text)
        {
            say = text;
            sayUntil = Time.time + 1.6f;
        }

        private GUIStyle label;

        private void OnGUI()
        {
            if (!Driven) return;
            float s = Screen.height / 1080f;
            label ??= new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleLeft, fontStyle = FontStyle.Bold };
            label.fontSize = Mathf.RoundToInt(20 * s);
            // Crosshair.
            float cx = Screen.width * 0.5f, cy = Screen.height * 0.5f;
            Fill(new Rect(cx - 10f * s, cy - 1f * s, 20f * s, 2f * s), new Color(1f, 1f, 1f, 0.85f));
            Fill(new Rect(cx - 1f * s, cy - 10f * s, 2f * s, 20f * s), new Color(1f, 1f, 1f, 0.85f));
            // Bars, bottom left: armour, heat, charge.
            float x = 40f * s, y = Screen.height - 150f * s, w = 300f * s, h = 18f * s;
            Bar(x, y, w, h, "ARMOUR", Armour01, Color.Lerp(new Color(0.9f, 0.25f, 0.2f), new Color(0.4f, 0.85f, 0.45f), Armour01), s);
            Bar(x, y + 34f * s, w, h, overheated ? "OVERHEATED" : "HEAT", heat, overheated ? new Color(1f, 0.3f, 0.2f) : new Color(1f, 0.7f, 0.25f), s);
            Bar(x, y + 68f * s, w, h, "CHARGE", Charge01, new Color(0.4f, 0.95f, 1f), s);
            GUI.Label(new Rect(x, y - 34f * s, 700f * s, 26f * s), $"W/S thrust  A/D steer  Space air-brake  LMB rapid fire  RMB charge{(LockedIn ? "" : "  E get off")}", label);
            if (Time.time < sayUntil)
            {
                GUI.color = new Color(1f, 0.75f, 0.5f);
                GUI.Label(new Rect(cx - 200f * s, cy + 60f * s, 400f * s, 30f * s), say, label);
                GUI.color = Color.white;
            }
        }

        private void Bar(float x, float y, float w, float h, string name, float v, Color c, float s)
        {
            Fill(new Rect(x, y, w, h), new Color(0f, 0f, 0f, 0.55f));
            Fill(new Rect(x, y, w * Mathf.Clamp01(v), h), c);
            GUI.Label(new Rect(x + w + 10f * s, y - 4f * s, 200f * s, h + 8f * s), name, label);
        }

        private static void Fill(Rect r, Color c)
        {
            Color before = GUI.color;
            GUI.color = c;
            GUI.DrawTexture(r, Texture2D.whiteTexture);
            GUI.color = before;
        }
    }

    /// <summary>
    /// The kart's chase camera: behind and above, swung round by the mouse (that's how you aim the turret), following
    /// the kart smoothly. It is the main camera while it exists.
    /// </summary>
    public sealed class KartCamera : MonoBehaviour
    {
        public Camera Cam { get; private set; }
        private KartVehicle kart;
        private float yaw, pitch = 14f, baseFov;

        public static KartCamera Create(Camera playerView, KartVehicle kart)
        {
            var go = new GameObject("Kart Camera");
            var chase = go.AddComponent<KartCamera>();
            chase.Cam = go.AddComponent<Camera>();
            chase.Cam.CopyFrom(playerView);
            chase.Cam.nearClipPlane = 0.1f;
            go.tag = "MainCamera";
            var data = chase.Cam.GetUniversalAdditionalCameraData();
            var source = playerView.GetUniversalAdditionalCameraData();
            if (data != null && source != null) data.renderPostProcessing = source.renderPostProcessing;
            chase.kart = kart;
            chase.baseFov = playerView.fieldOfView;
            chase.yaw = kart.transform.eulerAngles.y;
            go.transform.SetPositionAndRotation(playerView.transform.position, playerView.transform.rotation);
            return chase;
        }

        public void Release() => Destroy(gameObject);

        /// <summary>Tests: points the view (and so the turret's aim) at a yaw and pitch.</summary>
        public void LookForTests(float worldYaw, float downPitch)
        {
            yaw = worldYaw;
            pitch = downPitch;
        }

        private void LateUpdate()
        {
            if (kart == null) { Destroy(gameObject); return; }
            Mouse m = Mouse.current;
            if (m != null && !UiMenus.AnyOpen && Cursor.lockState == CursorLockMode.Locked)
            {
                Vector2 d = m.delta.ReadValue();
                float sens = 0.12f * FirstPersonController.SensitivityScale;
                yaw += d.x * sens;
                pitch = Mathf.Clamp(pitch - d.y * sens, -5f, 40f);
            }
            Quaternion look = Quaternion.Euler(pitch, yaw, 0f);
            Vector3 pivot = kart.transform.position + Vector3.up * 1.4f;
            Vector3 want = pivot - look * Vector3.forward * 6.2f;
            // Don't sink into the ground.
            if (Physics.Raycast(pivot, want - pivot, out RaycastHit hit, (want - pivot).magnitude, ~0, QueryTriggerInteraction.Ignore) && !hit.collider.transform.IsChildOf(kart.transform))
                want = hit.point + hit.normal * 0.3f;
            transform.position = Vector3.Lerp(transform.position, want, 1f - Mathf.Exp(-12f * Time.deltaTime));
            transform.rotation = Quaternion.Slerp(transform.rotation, look, 1f - Mathf.Exp(-18f * Time.deltaTime));
            Cam.fieldOfView = Mathf.Lerp(Cam.fieldOfView, baseFov + Mathf.Clamp01(kart.Speed / 24f) * 10f, 4f * Time.deltaTime);
        }
    }
}
