using SignalLost.Audio;
using SignalLost.Player;
using SignalLost.UI;
using UnityEngine;
using UnityEngine.InputSystem;

namespace SignalLost.Story
{
    /// <summary>
    /// The forge hammer of the Crystal Caves' forge mini-game (docs/caves-knuckle-quest.md). It is never part of the
    /// player's gear: a gather node (<see cref="ForgeNode"/>) or the forge (<see cref="ForgeBench"/>) lends it with E, and
    /// only while it is lent are the player's tools put away (<see cref="PlayerGear.Holster"/>) and left click swings it,
    /// at that one target. It goes back when the target is finished, the player walks off or dies.
    /// It sits in the right fist, held a little up the handle from its end (Amanda, 12-06: it was held by
    /// the very end), and the arm swings it with the laser's overhead slam (<see cref="PlayerArms.HoldRight"/>).
    /// </summary>
    [DefaultExecutionOrder(210)] // LateUpdate after PlayerBody has posed the arms, so the hammer follows the hand
    public sealed class ForgeHammer : MonoBehaviour
    {
        /// <summary>What the hammer can be lent for.</summary>
        public interface ITarget
        {
            Vector3 Centre { get; }
            bool Finished { get; }
            /// <summary>The hammer landed on the target at <paramref name="point"/>.</summary>
            void Strike(Vector3 point);
        }

        [Tooltip("The hammer's model, hidden until lent; then held in front of the camera.")]
        [SerializeField] private Transform model;
        [SerializeField] private Vector3 holdPosition = new Vector3(0.34f, -0.36f, 0.62f);
        [SerializeField] private Vector3 holdRotation = new Vector3(-12f, -18f, 8f);
        [SerializeField, Min(1f)] private float reach = 3.2f;
        [SerializeField, Min(0.1f)] private float swingTime = 0.6f;
        [Tooltip("Where the fist closes on the handle: its height up the model (the handle's end is at 0).")]
        [SerializeField] private float gripAt = 0.1f;
        [Tooltip("Walk further than this from the target and the hammer goes back.")]
        [SerializeField, Min(2f)] private float leaveDistance = 6f;

        private ITarget target;
        private PlayerGear gear;
        private PlayerLife life;
        private Transform eye;
        private InputActionAsset actions;
        private InputAction attack;
        private float swingStarted = -1f;
        private bool struck;
        private PlayerArms arms;

        // The slam clip's moment of impact (MiningLaser's Slam lands at 0.55 of its swing).
        private const float HitAt = 0.55f;
        // Turns the model's head so its striking face (the model's X) leads the swing, not its side (Amanda, 12-06).
        private static readonly Quaternion FaceForward = Quaternion.Euler(0f, -90f, 0f);

        public bool InUse => target != null;
        public ITarget Target => target;

        private void Awake()
        {
            if (model != null) model.gameObject.SetActive(false);
        }

        private void OnDisable() => Return();

        private void OnDestroy()
        {
            if (actions != null) Destroy(actions);
        }

        /// <summary>Puts the hammer in the player's hand for <paramref name="to"/>. False if it is already lent.</summary>
        public bool Lend(ITarget to, PlayerInteractor player)
        {
            if (target != null || to == null || player == null || player.Gear == null || model == null) return false;
            Camera view = player.Gear.GetComponentInChildren<Camera>();
            if (view == null || !Bind(player.Gear)) return false;
            target = to;
            gear = player.Gear;
            life = player.Life;
            eye = view.transform;
            arms = gear.GetComponent<PlayerArms>();
            gear.Holster(this);
            model.SetParent(eye, false);
            model.SetLocalPositionAndRotation(holdPosition, Quaternion.Euler(holdRotation) * FaceForward);
            model.gameObject.SetActive(true);
            attack.actionMap.Enable();
            swingStarted = -1f;
            return true;
        }

        /// <summary>Takes the hammer back and gives the player their tools again.</summary>
        public void Return()
        {
            if (target == null) return;
            target = null;
            attack?.actionMap.Disable();
            if (gear != null) gear.Unholster(this);
            gear = null;
            if (model != null)
            {
                model.gameObject.SetActive(false);
                model.SetParent(transform, false);
            }
        }

        // The swing reads the same Attack action as the laser and the fists, from its own copy of the player's actions.
        private bool Bind(PlayerGear owner)
        {
            if (attack != null) return true;
            InputActionAsset source = owner.Laser != null ? owner.Laser.InputActions : null;
            if (source == null) return false;
            actions = Instantiate(source);
            SignalLost.Core.KeyBindings.Register(actions);
            InputActionMap map = actions.FindActionMap("Player", true);
            map.bindingMask = InputBinding.MaskByGroups("Keyboard&Mouse", "Gamepad");
            attack = map.FindAction("Attack", true);
            map.Disable();
            return true;
        }

        private void Update()
        {
            if (target == null) return;
            Vector3 offset = target.Centre - gear.transform.position;
            offset.y = 0f;
            if (target.Finished || (life != null && (life.IsDead || life.IsRespawning)) || offset.magnitude > leaveDistance)
            {
                Return();
                return;
            }
            bool controllable = Application.isFocused && Cursor.lockState == CursorLockMode.Locked && !UiMenus.AnyOpen;
            if (swingStarted < 0f && controllable && attack.WasPressedThisFrame()) Swing();
            float t = swingStarted < 0f ? 0f : (Time.time - swingStarted) / swingTime;
            if (arms != null) arms.HoldRight(swingStarted < 0f ? "LaserHold" : "LaserSlam", t);
            else if (swingStarted >= 0f)
            {
                // No arms to swing it (no body loaded): back, down hard, then up again, on the camera.
                float pitch = t < 0.3f ? Mathf.Lerp(0f, -45f, t / 0.3f) : t < HitAt ? Mathf.Lerp(-45f, 75f, (t - 0.3f) / (HitAt - 0.3f)) : Mathf.Lerp(75f, 0f, (t - HitAt) / (1f - HitAt));
                model.localRotation = Quaternion.Euler(holdRotation) * Quaternion.Euler(pitch, 0f, 0f) * FaceForward;
            }
            if (swingStarted < 0f) return;
            if (!struck && t >= HitAt)
            {
                struck = true;
                Land();
            }
            if (t >= 1f) swingStarted = -1f;
        }

        // In the fist as the laser's pistol grip is (MechanicModel.LaserHold, as PlayerBody.Hold seats it): the handle up
        // through the fist along the grip, the head above it, its face (the model's X) the way the muzzle points.
        private void LateUpdate()
        {
            Transform grip = target != null && arms != null ? arms.RightHand : null;
            if (grip == null) return; // stays where Lend put it, on the camera
            MechanicModel.ToolHold hold = MechanicModel.LaserHold;
            Quaternion back = Quaternion.Inverse(hold.HandRotation);
            Vector3 pivot = grip.TransformPoint(-(back * hold.HandPosition) / hold.HandScale);
            Quaternion turn = grip.rotation * back * FaceForward;
            model.SetPositionAndRotation(pivot - turn * (Vector3.up * gripAt * model.lossyScale.y), turn);
        }

        /// <summary>Starts a swing now (also used by tests).</summary>
        public void Swing()
        {
            if (target == null || swingStarted >= 0f) return;
            swingStarted = Time.time;
            struck = false;
            Sfx.PlayAt("chain_swish", eye.position, 0.5f, 1.3f, 15f);
        }

        // Only the target can be hit: anything else under the crosshair is a miss.
        private void Land()
        {
            if (!Physics.Raycast(eye.position, eye.forward, out RaycastHit hit, reach, ~0, QueryTriggerInteraction.Ignore)) return;
            if (!ReferenceEquals(hit.collider.GetComponentInParent<ITarget>(), target)) return;
            target.Strike(hit.point);
        }
    }
}
