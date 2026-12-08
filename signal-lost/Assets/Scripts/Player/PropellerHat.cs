using SignalLost.Audio;
using SignalLost.Core;
using UnityEngine;

namespace SignalLost.Player
{
    /// <summary>
    /// The propeller hat (docs/propeller-hat.md, Lawson 12-06): press the hat key (H by default) when it is ready to
    /// fly. The propeller lifts the player into the air; the movement keys steer, Jump climbs and Crouch sinks. After
    /// <see cref="FlightSeconds"/> (or a second press of the key) the hat runs out of puff and the player glides down
    /// slowly, still steering, with no hard landing. Touching the ground ends the glide and starts the
    /// <see cref="CooldownSeconds"/> recharge. The hat itself is worn on <see cref="PlayerBody"/>'s head whenever it
    /// is owned (strapped on, in place of the cap); this component spins its propeller, fast in flight and lazily while
    /// gliding (<see cref="PropellerAngle"/>).
    /// <para>
    /// The movement itself lives in <see cref="FirstPersonController"/> (it owns the CharacterController and the input);
    /// this component owns the state, timers, ownership and the propeller's spin. Added to the player by the controller at start-up,
    /// like <see cref="PlayerDodge"/>, so no scene or prefab needs wiring.
    /// </para>
    /// <para>
    /// <b>Owned from the start</b> (12-07, Lawson): it used to be the <c>propeller_hat</c> upgrade in the desert's shop.
    /// <see cref="PlayerUpgrades"/> grants the hat for any owned upgrade with <c>Upgrade.PropellerHat</c>, and the
    /// purchase is kept in <see cref="SignalLost.Progression.CampSave"/> so the hat stays on in later islands and
    /// cutscenes (<see cref="PlayerOwns"/>).
    /// </para>
    /// </summary>
    public sealed class PropellerHat : MonoBehaviour
    {
        public enum Phase { Ready, Flying, Gliding, Cooldown }

        /// <summary>
        /// TESTING: set true (in code or by a test) to give every player the hat without buying it. Off since the hat
        /// went on sale (12-06).
        /// </summary>
        public static bool OwnedForTesting = false;

        private static readonly System.Collections.Generic.HashSet<object> noFly = new System.Collections.Generic.HashSet<object>();
        private static string noFlyReason = "";

        /// <summary>
        /// Somewhere the hat must stay folded (Adam, 12-07: the Three Gongs stepping stones, so they can't be flown
        /// over). While any owner forbids it the hat won't take off, and a flight or glide already going drops out of
        /// the sky. <see cref="Allow"/> with the same owner lifts it.
        /// </summary>
        public static void Forbid(object owner, string reason)
        {
            if (owner == null) return;
            noFly.Add(owner);
            noFlyReason = reason ?? "";
        }

        public static void Allow(object owner)
        {
            if (owner != null) noFly.Remove(owner);
        }

        /// <summary>Flying is forbidden here and now.</summary>
        public static bool Grounded => noFly.Count > 0;

        /// <summary>Why (for the HUD).</summary>
        public static string GroundedReason => noFlyReason;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => noFly.Clear();

        [Header("Timing")]
        [Tooltip("Seconds of powered flight before the hat runs out and the player glides down.")]
        [SerializeField, Min(0.5f)] private float flightSeconds = 8f; // Adam, 12-06 (was 10)
        [Tooltip("Seconds to recharge, counted from landing after the glide.")]
        [SerializeField, Min(0f)] private float cooldownSeconds = 60f; // Adam, 12-06 (was 40)

        [Header("Flight")]
        [Tooltip("Horizontal speed while flying (m/s). Sprint multiplies it by Sprint Scale.")]
        [SerializeField, Min(0.5f)] private float flySpeed = 7f;
        [SerializeField, Min(1f)] private float sprintScale = 1.35f;
        [Tooltip("Climb and sink speed while flying (m/s).")]
        [SerializeField, Min(0.5f)] private float climbSpeed = 2.5f;
        [Tooltip("Upward speed the moment the hat starts (m/s), so it lifts off even without holding Jump.")]
        [SerializeField, Min(0f)] private float liftOffSpeed = 4f;
        [Tooltip("Hard limit: how far above the take-off point a flight can climb (m). Reachable in about 5 s of climbing.")]
        [SerializeField, Min(1f)] private float maxHeight = 12f;
        [Tooltip("How quickly horizontal speed follows the keys (m/s per second). Lower is floatier.")]
        [SerializeField, Min(1f)] private float acceleration = 14f;
        [Tooltip("How quickly climbing and sinking follow Jump and Crouch (m/s per second). Lower is lazier.")]
        [SerializeField, Min(0.5f)] private float verticalAcceleration = 4f;

        [Header("Glide")]
        [Tooltip("Steady sink speed while gliding down (m/s).")]
        [SerializeField, Min(0.2f)] private float glideFallSpeed = 2.2f;
        [Tooltip("Horizontal speed while gliding (m/s).")]
        [SerializeField, Min(0f)] private float glideSpeed = 5f;

        [Header("Propeller")]
        [Tooltip("Propeller turns per second while flying, and while gliding.")]
        [SerializeField, Min(0f)] private float flySpin = 9f, glideSpin = 2.5f;

        private const string ModelPath = "SignalLost/PropellerHat";
        private FirstPersonController controller;
        private PlayerLife life;
        private float flightLeft, cooldownLeft, spinSpeed;
        private bool grantedByUpgrade;

        public Phase State { get; private set; } = Phase.Ready;
        public float FlightSeconds => flightSeconds;
        public float CooldownSeconds => cooldownSeconds;
        public float FlySpeed => flySpeed;
        public float SprintScale => sprintScale;
        public float ClimbSpeed => climbSpeed;
        public float MaxHeight => maxHeight;
        public float Acceleration => acceleration;
        public float VerticalAcceleration => verticalAcceleration;
        public float GlideFallSpeed => glideFallSpeed;
        public float GlideSpeed => glideSpeed;
        /// <summary>Seconds of powered flight left (Flying only).</summary>
        public float FlightLeft => State == Phase.Flying ? flightLeft : 0f;
        /// <summary>Seconds until the hat is ready again (Cooldown only).</summary>
        public float CooldownLeft => State == Phase.Cooldown ? cooldownLeft : 0f;
        /// <summary>Flying or gliding: the controller hands movement to the hat's flight.</summary>
        public bool Airborne => State == Phase.Flying || State == Phase.Gliding;
        /// <summary>True while the propeller still lifts (Jump climbs).</summary>
        public bool Powered => State == Phase.Flying;
        public bool Owned => OwnedForTesting || grantedByUpgrade || SignalLost.Progression.CampSave.HasPropellerHat;

        /// <summary>
        /// Whether the player has the hat right now (for cutscene figures and menus): bought on this run, or in the
        /// current pockets.
        /// </summary>
        public static bool PlayerOwns =>
            OwnedWith(SignalLost.Inventory.PlayerInventory.Current != null ? SignalLost.Inventory.PlayerInventory.Current.Upgrades : null);
        /// <summary>The spinning propeller (for the HUD's little icon): its current angle in degrees.</summary>
        public float PropellerAngle { get; private set; }

        /// <summary>Raised when flight starts, when the glide starts, and when the hat lands and starts recharging.</summary>
        public event System.Action<Phase> PhaseChanged;

        private static GameObject loadedModel;
        private static bool modelLoaded;

        /// <summary>The hat model (Resources/SignalLost/PropellerHat: a <c>Cap</c> and a <c>Propeller</c>), or null if missing.</summary>
        public static GameObject LoadModel()
        {
            if (!modelLoaded)
            {
                loadedModel = Resources.Load<GameObject>(ModelPath);
                modelLoaded = true;
                if (loadedModel == null) Debug.LogWarning("PropellerHat: no model at Resources/" + ModelPath + "; the hat is invisible.");
            }
            return loadedModel;
        }

        /// <summary>
        /// Whether a player with these upgrades owns the hat (for figures that show what the player has, such as the
        /// pockets menu and the voyage): the testing flag, or any owned upgrade that grants it.
        /// </summary>
        public static bool OwnedWith(System.Collections.Generic.IEnumerable<string> upgrades)
        {
            if (OwnedForTesting || SignalLost.Progression.CampSave.HasPropellerHat) return true;
            if (upgrades == null) return false;
            foreach (string id in upgrades)
                if (SignalLost.Inventory.UpgradeCatalog.Find(id) is SignalLost.Inventory.Upgrade upgrade && upgrade.PropellerHat) return true;
            return false;
        }

        /// <summary>Set by <see cref="PlayerUpgrades"/> from the owned upgrades.</summary>
        public void SetGrantedByUpgrade(bool granted) => grantedByUpgrade = granted;

        private void Awake()
        {
            controller = GetComponent<FirstPersonController>();
            life = GetComponent<PlayerLife>();
        }

        // PlayerUpgrades may have applied the owned upgrades before the controller added this component.
        private void Start()
        {
            if (TryGetComponent(out PlayerUpgrades upgrades) && upgrades.isActiveAndEnabled) upgrades.Apply();
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            // Kept flying while the controller runs normally; cheat flight, a car or a cutscene ends it.
            bool usable = controller != null && controller.isActiveAndEnabled && !CheatMode.Enabled;
            switch (State)
            {
                case Phase.Ready:
                    if (Owned && usable && controller.HasControl && KeyBindings.WasPressed("propeller_hat"))
                    {
                        if (Grounded) Sfx.Play("ui_close", 0.5f, 0.7f);
                        else TryActivate();
                    }
                    break;
                case Phase.Flying:
                    flightLeft -= dt;
                    if (flightLeft <= 0f || (controller.HasControl && KeyBindings.WasPressed("propeller_hat"))) StartGlide();
                    break;
                case Phase.Cooldown:
                    cooldownLeft -= dt;
                    if (cooldownLeft <= 0f) Set(Phase.Ready);
                    break;
            }
            // Something else took the player over (a car, a cutscene, death): drop out of the sky into the recharge.
            if (Airborne && (!usable || (life != null && life.IsDead))) Land();
            // A no-fly spot (12-07): the hat folds and the player drops.
            else if (Airborne && Grounded) Land();
            UpdateSpin(dt);
        }

        /// <summary>Starts flying if the hat is owned, ready and the player is free to move. Returns true if it did.</summary>
        public bool TryActivate()
        {
            if (State != Phase.Ready || !Owned || Grounded || controller == null || !controller.isActiveAndEnabled || !controller.CanStartHat) return false;
            flightLeft = flightSeconds;
            controller.BeginHatFlight(liftOffSpeed, maxHeight);
            Set(Phase.Flying);
            Sfx.Play("chain_swish", 0.4f, 0.7f);
            return true;
        }

        /// <summary>Ends powered flight early; the player glides down.</summary>
        public void StartGlide()
        {
            if (State != Phase.Flying) return;
            Set(Phase.Gliding);
        }

        /// <summary>Called by the controller when a glide (or a flight) touches down: the recharge starts.</summary>
        public void Land()
        {
            if (!Airborne) return;
            cooldownLeft = cooldownSeconds;
            Set(cooldownSeconds > 0f ? Phase.Cooldown : Phase.Ready);
        }

        /// <summary>Back to ready with no recharge (respawns, stage resets, tests).</summary>
        public void ResetHat()
        {
            flightLeft = cooldownLeft = 0f;
            Set(Phase.Ready);
        }

        private void Set(Phase phase)
        {
            if (State == phase) return;
            State = phase;
            PhaseChanged?.Invoke(phase);
        }

        // ---------- The propeller (the hat model is on PlayerBody's head) ----------

        private void UpdateSpin(float dt)
        {
            float targetSpin = State == Phase.Flying ? flySpin : State == Phase.Gliding ? glideSpin : 0f;
            spinSpeed = Mathf.MoveTowards(spinSpeed, targetSpin, dt * 12f);
            PropellerAngle = Mathf.Repeat(PropellerAngle + spinSpeed * 360f * dt, 360f);
        }
    }
}
