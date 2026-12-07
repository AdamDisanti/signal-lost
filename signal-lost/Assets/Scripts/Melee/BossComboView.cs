using System.Collections.Generic;
using SignalLost.Effects;
using SignalLost.Player;
using SignalLost.World;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace SignalLost.Melee
{
    /// <summary>
    /// The boss combo's third-person view (Adam, 12-06: "a zoomed out third person animation view that shows the player
    /// bouncing around the robot working their way up ... drone style view hovering around the boss very slowly spinning").
    /// From the magnet pull until the player lands, a drone camera hovers well back from the boss and slowly circles it,
    /// and the mechanic's own body (<see cref="MechanicModel"/>, knuckles on) stands in for the first-person hands: it
    /// flies in on the pull, hops round and up the boss as the punches land, swings each punch, raises both fists for the
    /// slam and drops with the player. Back to first person on landing. Added with <see cref="BossCombo"/>.
    /// </summary>
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(250)] // after BossCombo has placed the player this frame
    public sealed class BossComboView : MonoBehaviour
    {
        [Tooltip("Degrees a second the drone circles the boss.")]
        [SerializeField] private float spin = 9f;
        [Tooltip("How far back the drone hovers, in boss sizes (plus a fixed few metres), and the nearest and furthest it goes.")]
        [SerializeField, Min(0.2f)] private float distance = 0.85f;
        [SerializeField] private Vector2 distanceLimits = new Vector2(9f, 26f);
        [SerializeField, Range(30f, 90f)] private float fieldOfView = 55f;

        private BossCombo combo;
        private PlayerFists fists;
        private Camera firstPerson, drone;
        private string firstPersonTag;
        private readonly List<Renderer> hidden = new List<Renderer>();
        private Transform body, figureRoot;
        private MechanicModel.Figure figure;
        private Quaternion restR, restL;
        private float angle, hopFrom, lastShown, punchSide = 1f, slamDrop;
        private int lastPunches;
        private Vector3 lastCentre, lastLook;
        private float lastSize = 4f;
        private bool on;

        /// <summary>True while the combo is shown in third person.</summary>
        public bool Showing => on;
        public Camera Drone => drone;
        public Transform Figure => figureRoot;

        private void Awake()
        {
            combo = GetComponent<BossCombo>();
            fists = GetComponent<PlayerFists>();
        }

        private void OnDisable() => Stop();

        private void LateUpdate()
        {
            bool want = combo != null && combo.isActiveAndEnabled && combo.Current != BossCombo.Step.None;
            if (want && !on) Begin();
            else if (!want && on) Stop();
            if (!on) return;
            Pose();
            Fly();
        }

        // ---------- Switching views ----------

        private void Begin()
        {
            firstPerson = Camera.main;
            if (firstPerson == null || !firstPerson.transform.IsChildOf(transform)) firstPerson = GetComponentInChildren<Camera>();
            if (firstPerson == null) return;
            on = true;

            drone = new GameObject("Boss Combo Drone Camera").AddComponent<Camera>();
            drone.CopyFrom(firstPerson);
            drone.fieldOfView = fieldOfView;
            drone.nearClipPlane = 0.2f;
            var from = firstPerson.GetUniversalAdditionalCameraData();
            var to = drone.GetUniversalAdditionalCameraData();
            to.renderPostProcessing = from.renderPostProcessing;
            to.antialiasing = from.antialiasing;
            to.renderShadows = from.renderShadows;
            firstPersonTag = firstPerson.tag;
            firstPerson.enabled = false; // (its audio listener stays: the fight is heard from where the player is)
            firstPerson.tag = "Untagged";
            drone.tag = "MainCamera";

            // The first-person hands and gear would float in shot: hidden until landing.
            hidden.Clear();
            foreach (Renderer r in GetComponentsInChildren<Renderer>())
                if (r.enabled) { r.enabled = false; hidden.Add(r); }

            BuildFigure();
            IBossClimb boss = combo.Target;
            Vector3 centre = boss != null ? boss.ClimbCentre : transform.position;
            Vector3 side = transform.position - centre;
            // Start off to one side of the player, so they and the boss are both in shot.
            angle = Mathf.Atan2(side.z, side.x) * Mathf.Rad2Deg + 35f;
            lastCentre = centre;
            lastLook = Vector3.Lerp(centre, transform.position, 0.4f);
            lastPunches = 0;
            lastShown = 0f;
            slamDrop = 0f;
            Fly(true);
        }

        private void Stop()
        {
            if (!on) return;
            on = false;
            foreach (Renderer r in hidden) if (r != null) r.enabled = true;
            hidden.Clear();
            if (firstPerson != null)
            {
                firstPerson.enabled = true;
                firstPerson.tag = string.IsNullOrEmpty(firstPersonTag) ? "MainCamera" : firstPersonTag;
            }
            if (drone != null) Destroy(drone.gameObject);
            if (figureRoot != null) Destroy(figureRoot.gameObject);
            drone = null;
            figureRoot = null;
            figure = null;
        }

        // ---------- The mechanic ----------

        private void BuildFigure()
        {
            figureRoot = new GameObject("Boss Combo Mechanic").transform;
            body = new GameObject("Body").transform;
            body.SetParent(figureRoot, false);
            figure = MechanicModel.BuildFigure(body, Outfits.Paint, new Vector3(0f, 0f, 10f), new Vector3(0f, 0f, -10f), 1f, 1f,
                Outfits.Mechanic(StageTheme.Current));
            MechanicModel.WearPropellerHat(figure, SignalLost.Player.PropellerHat.PlayerOwns);
            if (fists != null && fists.KnuckleTier >= 1)
            {
                MeleeGearModels.FitKnuckles(figure.HandR.Root, 1f, true);
                MeleeGearModels.FitKnuckles(figure.HandL.Root, -1f, true);
            }
            foreach (Renderer r in figureRoot.GetComponentsInChildren<Renderer>(true))
            {
                r.shadowCastingMode = ShadowCastingMode.On;
                r.receiveShadows = true;
            }
            restR = figure.ArmR.localRotation;
            restL = figure.ArmL.localRotation;
            figureRoot.SetPositionAndRotation(transform.position, transform.rotation);
        }

        // Where the player is, how they're moving, and what the arms do.
        private void Pose()
        {
            if (figureRoot == null) return;
            IBossClimb boss = combo.Target;
            if (boss != null && !(boss is Component c && c == null)) lastCentre = boss.ClimbCentre;
            Vector3 toBoss = lastCentre - transform.position;
            toBoss.y = 0f;
            Quaternion facing = toBoss.sqrMagnitude > 0.01f ? Quaternion.LookRotation(toBoss) : figureRoot.rotation;

            // A hop between climb points: an arc up and over, tucked, while the climb eases to the next point.
            float shown = combo.ClimbShown * combo.PunchesNeeded;
            float hop = 0f;
            if (combo.Current == BossCombo.Step.Climbing || combo.Current == BossCombo.Step.SlamReady)
            {
                if (combo.Punches != lastPunches)
                {
                    hopFrom = lastShown;
                    lastPunches = combo.Punches;
                    punchSide = -punchSide;
                }
                float span = Mathf.Max(0.01f, combo.Punches - hopFrom);
                float k = Mathf.Clamp01((shown - hopFrom) / span);
                if (combo.Punches > hopFrom && k < 1f) hop = Mathf.Sin(k * Mathf.PI);
            }
            lastShown = shown;
            float pull = combo.Current == BossCombo.Step.Pulling ? 1f : 0f;
            float falling = combo.Current == BossCombo.Step.Falling ? 1f : 0f;

            figureRoot.position = transform.position + Vector3.up * hop * 0.9f;
            float lean = -12f * hop + 25f * pull - 15f * falling;
            figureRoot.rotation = Quaternion.Slerp(figureRoot.rotation, facing * Quaternion.Euler(lean, 0f, 0f), 1f - Mathf.Exp(-14f * Time.deltaTime));
            body.localScale = new Vector3(1f + 0.08f * hop, 1f - 0.1f * hop, 1f + 0.08f * hop);

            // Arms: a punch thrown for a moment after each hit; both up for the slam; reaching ahead on the pull and the fall.
            float sincePunch = fists != null ? Time.time - fists.LastHitTime : 9f;
            float strike = sincePunch < 0.22f ? Mathf.Sin(Mathf.Clamp01(sincePunch / 0.22f) * Mathf.PI) : 0f;
            Quaternion guard = Quaternion.Euler(-65f, 0f, 0f);
            Quaternion jab = Quaternion.Euler(-92f, 0f, 0f);
            Quaternion overhead = Quaternion.Euler(-170f, 0f, 0f);
            Quaternion targetR = guard, targetL = guard;
            switch (combo.Current)
            {
                case BossCombo.Step.Pulling:
                    targetR = targetL = jab;
                    break;
                case BossCombo.Step.Climbing:
                    if (punchSide > 0f) targetR = Quaternion.Slerp(guard, jab, strike);
                    else targetL = Quaternion.Slerp(guard, jab, strike);
                    if (hop > 0f) { targetR = Quaternion.Slerp(targetR, overhead, hop * 0.6f); targetL = Quaternion.Slerp(targetL, overhead, hop * 0.6f); }
                    break;
                case BossCombo.Step.SlamReady:
                    targetR = targetL = Quaternion.Slerp(guard, overhead, 0.5f + 0.5f * combo.SlamCharge);
                    slamDrop = 1f;
                    break;
                case BossCombo.Step.Falling:
                    slamDrop = Mathf.MoveTowards(slamDrop, 0f, Time.deltaTime * 2f);
                    targetR = targetL = Quaternion.Slerp(Quaternion.Euler(-20f, 0f, 0f), overhead, slamDrop);
                    break;
            }
            float ease = 1f - Mathf.Exp(-22f * Time.deltaTime);
            figure.ArmR.localRotation = Quaternion.Slerp(figure.ArmR.localRotation, restR * targetR, ease);
            figure.ArmL.localRotation = Quaternion.Slerp(figure.ArmL.localRotation, restL * targetL, ease);
        }

        // ---------- The drone ----------

        private void Fly(bool snap = false)
        {
            if (drone == null) return;
            IBossClimb boss = combo.Target;
            if (boss != null && !(boss is Component c && c == null))
            {
                lastCentre = boss.ClimbCentre;
                if (boss is Component part)
                {
                    Bounds b = BossClimbs.Measure(part.transform);
                    if (b.size.y > 0.3f) lastSize = Mathf.Max(b.size.y, b.size.x * 0.6f, b.size.z * 0.6f);
                }
            }
            Vector3 player = (figureRoot != null ? figureRoot.position : transform.position) + Vector3.up * 0.9f;
            angle += spin * Time.deltaTime;
            float radius = Mathf.Clamp(lastSize * distance + 6f, distanceLimits.x, distanceLimits.y);
            Vector3 round = new Vector3(Mathf.Cos(angle * Mathf.Deg2Rad), 0f, Mathf.Sin(angle * Mathf.Deg2Rad));
            float hover = Mathf.Sin(Time.time * 0.7f) * 0.6f;
            // Hovering about level with the player, a little above, so the climb reads as going up.
            float height = player.y + 2.5f + lastSize * 0.08f + hover;
            Vector3 at = new Vector3(lastCentre.x, height, lastCentre.z) + round * radius;
            at = KeepClear(at);
            Vector3 look = Vector3.Lerp(lastCentre, player, 0.7f);
            float k = snap ? 1f : 1f - Mathf.Exp(-3f * Time.deltaTime);
            drone.transform.position = Vector3.Lerp(drone.transform.position, at, k);
            lastLook = Vector3.Lerp(lastLook, look, snap ? 1f : 1f - Mathf.Exp(-6f * Time.deltaTime));
            drone.transform.rotation = Quaternion.LookRotation(lastLook - drone.transform.position);
            // Its own shake (CameraShake moves the camera before this sets it).
            float trauma = CameraShake.Trauma;
            if (trauma > 0f)
            {
                float t = Time.time * 25f;
                drone.transform.position += drone.transform.rotation * new Vector3(Mathf.PerlinNoise(t, 0.1f) - 0.5f, Mathf.PerlinNoise(0.3f, t) - 0.5f, 0f) * trauma * trauma;
            }
        }

        // Above the ground and out of walls.
        private Vector3 KeepClear(Vector3 at)
        {
            float best = float.MaxValue, groundY = float.NegativeInfinity;
            foreach (RaycastHit hit in Physics.RaycastAll(at + Vector3.up * 60f, Vector3.down, 120f, ~0, QueryTriggerInteraction.Ignore))
            {
                // The ground and scenery, not the boss, the adds or the player.
                if (hit.distance >= best || hit.collider is CharacterController || hit.collider.GetComponentInParent<SignalLost.Combat.Health>() != null) continue;
                best = hit.distance;
                groundY = hit.point.y;
            }
            if (groundY > at.y - 2f) at.y = groundY + 2f;
            return at;
        }
    }
}
