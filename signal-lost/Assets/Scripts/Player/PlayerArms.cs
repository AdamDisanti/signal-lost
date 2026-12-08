using UnityEngine;

namespace SignalLost.Player
{
    /// <summary>
    /// What the player's arms do (Lawson, 12-06: no more hands-only view; the rigged body does everything). The
    /// first-person hands used to be separate gloves built on the camera. Now the arms of <see cref="PlayerBody"/> do
    /// it all with Blender clips (tools/blender/player_arms.py), recorded from the old hand poses, so every swing, punch
    /// and swig keeps its tuned shape and timing. This picks, each frame, the clip and the point in it for each arm:
    /// <list type="bullet">
    /// <item>Right arm: the mining laser (held, charging, the jab, bash and slam, the smash dive and landing, carried at
    /// a sprint), the scanner held up, the fists (guard, cross, pound, finisher), or empty (at rest, or swinging with
    /// the run).</item>
    /// <item>Left arm: the flask (the timed swig, the Mudlands chug), the fists (guard, jab, hook, the magnet pull), or
    /// empty.</item>
    /// </list>
    /// <see cref="PlayerBody"/> plays them and, in first person, moves each arm to the camera, so the arms are in view
    /// where the old hands were. The held tools follow the hand (<see cref="PlayerBody"/>), and the flask sits in the
    /// left hand. The head still tips back for a swig.
    /// As the old hands did (Lawson 12-06: the arms felt stiffer): running eases the run swing in and out
    /// (<see cref="RunWeight"/>) rather than switching clips; the fist guard breathes and pumps with the run; the pound
    /// and the finisher move both fists.
    /// Kept the old script's file GUID (it was FirstPersonHands), so the player prefab's flask reference survives.
    /// </summary>
    [RequireComponent(typeof(PlayerGear))]
    [DefaultExecutionOrder(150)] // after the laser, the fists and the flask have moved on this frame; before PlayerBody
    public sealed class PlayerArms : MonoBehaviour
    {
        [Tooltip("Model shown in the left hand while drinking (the AlcoholFlask prefab). Its colliders are removed.")]
        [SerializeField] private GameObject flaskModel;
        [Tooltip("How far the head tips back (degrees) at the height of a swig. 0 turns it off.")]
        [SerializeField, Range(0f, 25f)] private float swigHeadTilt = 10f;

        // The sip's timeline (fractions of PlayerFlask.DrinkProgress), as the old hands had it: the flask is in the hand
        // from the end of the reach to the hip until it is put away again. The FlaskSwig clip was recorded over all of it.
        private const float ReachEnd = 0.15f, RaiseEnd = 0.38f, SwigEnd = 0.8f, LowerEnd = 0.92f;
        // The old hands' run ease (per second, in and out) and the fists' breathing (radians per second, the left a
        // little behind), as FirstPersonHands and PlayerFists.GetPose had them.
        private const float RunIn = 4f, RunOut = 7f, Breath = 2.2f, LeftBreath = 1.4f;

        private PlayerGear gear;
        private PlayerFlask flask;
        private FirstPersonController runner;
        private SignalLost.Mudlands.DrunkDriving driving;
        private Transform view;
        private Quaternion tiltedView, untiltedView;
        private bool viewTilted;

        /// <summary>The right arm's clip this frame (a PlayerBody arm clip name) and how far into it (0-1).</summary>
        public string RightClip { get; private set; } = "RestR";
        public float RightTime { get; private set; }
        /// <summary>The left arm's clip this frame and how far into it (0-1).</summary>
        public string LeftClip { get; private set; } = "RestL";
        public float LeftTime { get; private set; }
        /// <summary>How much the run swing is in (0-1, eased as the old hands eased it).</summary>
        public float RunWeight { get; private set; }
        private float runWeight;
        // The clip blended over each arm's clip by RunWeight (the run swing), and how far into it; null for none.
        private readonly string[] runClip = new string[2];
        private readonly float[] runTime = new float[2], runBlend = new float[2];
        /// <summary>True while the flask is in the left hand.</summary>
        public bool HoldingFlask { get; private set; }
        /// <summary>False hides the arms (the tutorial's wake-up).</summary>
        public bool Visible { get; private set; } = true;

        /// <summary>The flask model prefab (the pockets menu shows a copy, and the left hand holds one).</summary>
        public GameObject FlaskModel => flaskModel;
        /// <summary>The right hand's grip (the frame the old hands were built in; null until the body has loaded).</summary>
        public Transform RightHand => body != null ? body.RightGrip : null;
        /// <summary>The left hand's grip (null until the body has loaded).</summary>
        public Transform LeftHand => body != null ? body.LeftGrip : null;

        private PlayerBody body;

        private void Awake()
        {
            gear = GetComponent<PlayerGear>();
            flask = GetComponent<PlayerFlask>();
            runner = GetComponentInParent<FirstPersonController>();
            Camera camera = GetComponentInChildren<Camera>();
            view = camera != null ? camera.transform : transform;
        }

        /// <summary>
        /// The run swing blended over an arm's clip (side 0 right, 1 left): the clip, how far into it, and its weight
        /// (0 when there is none).
        /// </summary>
        public float RunBlend(int side, out string clip, out float time)
        {
            clip = runClip[side];
            time = runTime[side];
            return clip != null ? runBlend[side] : 0f;
        }

        /// <summary>Shows or hides the arms (and what they hold).</summary>
        public void Show(bool show) => Visible = show;

        private string heldClip;
        private float heldTime;

        /// <summary>
        /// Poses the right arm with <paramref name="clip"/> (a PlayerBody arm clip) this frame, over what the gear has
        /// out: for a borrowed tool that isn't gear, such as the forge hammer. Call it every frame it's held.
        /// </summary>
        public void HoldRight(string clip, float t)
        {
            heldClip = clip;
            heldTime = t;
        }

        private void LateUpdate()
        {
            if (body == null) body = GetComponent<PlayerBody>();
            if (driving == null) driving = GetComponent<SignalLost.Mudlands.DrunkDriving>(); // added at runtime
            float phase = runner != null ? Mathf.Repeat(runner.StridePhase / (2f * Mathf.PI), 1f) : 0f;
            var laser = gear.InHand == PlayerGear.Held.Laser ? gear.Laser : null;
            var fists = gear.InHand == PlayerGear.Held.Fists ? gear.Fists : null;
            // Sprinting pumps the arms, except with the scanner up, the laser charging or swinging, or a punch going
            // (the old hands' rule); it eases in and out rather than snapping.
            bool running = runner != null && runner.IsRunning && gear.InHand != PlayerGear.Held.Scanner &&
                           (laser == null || (!laser.IsCharging && !laser.IsSwinging)) && (fists == null || !fists.IsBusy);
            runWeight = Mathf.MoveTowards(runWeight, running ? 1f : 0f, Time.deltaTime * (running ? RunIn : RunOut));
            RunWeight = Mathf.SmoothStep(0f, 1f, runWeight);
            bool fistsBusy = fists != null && fists.IsBusy;
            float breath = Time.time * Breath / (2f * Mathf.PI);
            runClip[0] = runClip[1] = null;

            // ---- Left arm: the flask first, then the fists, then empty.
            bool chugging = driving != null && driving.ChugActive;
            float sip = flask != null ? flask.DrinkProgress : 0f;
            bool sipping = sip > 0f && sip < 1f;
            float swig = 0f;
            HoldingFlask = false;
            if (chugging)
            {
                HoldingFlask = true;
                float raise = driving.ChugRaise;
                if (raise < 1f) SetLeft("FlaskChug", raise);
                else SetLeft("FlaskGulp", Mathf.Repeat(driving.ChugGulps, 1f));
                swig = SwigTilt(raise);
            }
            else if (sipping)
            {
                SetLeft("FlaskSwig", sip);
                HoldingFlask = sip >= ReachEnd && sip < LowerEnd;
                swig = HoldingFlask ? SwigTilt(Raise(sip)) : 0f;
            }
            else if (fists != null)
            {
                if (fists.ArmMove(-1f, out string clip, out float t)) SetLeft(clip, t);
                else
                {
                    SetLeft("GuardL", Mathf.Repeat(breath + LeftBreath / (2f * Mathf.PI), 1f));
                    if (!fistsBusy) SetRun(1, "GuardRunL", phase);
                }
            }
            else
            {
                SetLeft("RestL", 0f);
                SetRun(1, "RunL", phase);
            }
            TiltHead(swig * (chugging ? swigHeadTilt * 2.2f : swigHeadTilt));

            // ---- Right arm: a borrowed tool, else what PlayerGear has out.
            if (heldClip != null)
            {
                SetRight(heldClip, heldTime);
                heldClip = null;
            }
            else if (fists != null)
            {
                if (fists.ArmMove(1f, out string clip, out float t)) SetRight(clip, t);
                else
                {
                    SetRight("GuardR", Mathf.Repeat(breath, 1f));
                    if (!fistsBusy) SetRun(0, "GuardRunR", phase);
                }
            }
            else if (laser != null && laser.HeldTool != null)
            {
                if (laser.IsSwinging) SetRight("Laser" + laser.StrikeName, laser.SwingProgress);
                else if (laser.SmashLanding >= 0f) SetRight("LaserSmashLand", laser.SmashLanding);
                else if (laser.SmashRaised) SetRight("LaserSmashRaised", 0f);
                else if (laser.IsCharging) SetRight("LaserCharge", laser.Charge01);
                else
                {
                    // The laser keeps its own run ease (MiningLaser.RunWeight).
                    SetRight("LaserHold", 0f);
                    runClip[0] = "LaserRun";
                    runTime[0] = phase;
                    runBlend[0] = Mathf.Clamp01(laser.RunWeight);
                }
            }
            else if (gear.InHand == PlayerGear.Held.Scanner && gear.Scanner != null && gear.Scanner.Visual != null)
                SetRight("ScannerHold", 0f);
            else
            {
                SetRight("RestR", 0f);
                SetRun(0, "RunR", phase);
            }
        }

        private void SetRun(int side, string clip, float phase)
        {
            runClip[side] = clip;
            runTime[side] = phase;
            runBlend[side] = RunWeight;
        }

        private void SetRight(string clip, float t) { RightClip = clip; RightTime = Mathf.Clamp01(t); }
        private void SetLeft(string clip, float t) { LeftClip = clip; LeftTime = Mathf.Clamp01(t); }

        // How far the flask is raised (0 at the hip, 1 at the mouth) at a point in the timed sip.
        private static float Raise(float t)
        {
            if (t < RaiseEnd) return (t - ReachEnd) / (RaiseEnd - ReachEnd);
            if (t < SwigEnd) return 1f;
            return 1f - (t - SwigEnd) / (LowerEnd - SwigEnd);
        }

        // How far into the swig the drinker is (0-1), for the head tilt: the last part of the raise.
        private static float SwigTilt(float raise) => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.7f, 1f, raise));

        // Tips the camera back by 'degrees' on top of wherever the player is looking, and takes it off again
        // afterwards (only if nothing else has turned the camera in between, so mouse look is never fought).
        private void TiltHead(float degrees)
        {
            if (viewTilted && view.localRotation == tiltedView) view.localRotation = untiltedView;
            viewTilted = degrees > 0.01f && view != transform;
            if (!viewTilted) return;
            untiltedView = view.localRotation;
            tiltedView = untiltedView * Quaternion.Euler(-degrees, 0f, 0f);
            view.localRotation = tiltedView;
        }
    }
}
