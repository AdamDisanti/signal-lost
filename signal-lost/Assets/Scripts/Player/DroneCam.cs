using System;
using System.Collections.Generic;
using SignalLost.Combat;
using SignalLost.Effects;
using SignalLost.World;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace SignalLost.Player
{
    /// <summary>
    /// The shared third-person "drone" view (12-06): a camera that leaves the player's eyes and hovers out in the world,
    /// with the mechanic's own body (<see cref="MechanicModel"/>) standing in for the first-person hands. Anything can
    /// claim it with a <see cref="Shot"/> (where to look, where to hover, or a slow orbit); the newest claim drives it,
    /// and first person comes back once every claim is released. Used by the instruction pop-ups (a steady zoomed-out
    /// view instead of a camera bouncing about mid-jump), the final boss's last-stand beam warning, the Sand Worm's grab
    /// (the drone follows the worm from above ground) and the cutscenes. <see cref="ReleaseWhenGrounded"/> keeps the
    /// view until the player's feet are on the ground (Adam: "once the player's feet hit the ground, send the 3rd person
    /// camera back to first person"). Its moves run on unscaled time by default, so it glides even in slow motion.
    /// The boss combo has its own drone (<c>BossComboView</c>); while that one is up, this one waits.
    /// </summary>
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(260)] // after the player, the boss combo's view and anything that moves what we film
    public sealed class DroneCam : MonoBehaviour
    {
        /// <summary>What a claim wants the camera to do.</summary>
        public sealed class Shot
        {
            /// <summary>What to look at (default: the player's chest).</summary>
            public Func<Vector3> Focus;
            /// <summary>Exactly where to hover. Null: orbit <see cref="Focus"/> at <see cref="Distance"/> and <see cref="Height"/>.</summary>
            public Func<Vector3> Position;
            public float Distance = 14f, Height = 7f;
            /// <summary>Degrees a second the orbit turns.</summary>
            public float Orbit = 5f;
            /// <summary>Orbit start, degrees round the focus (0 = from the north). Null: from behind the player's view.</summary>
            public float? StartYaw;
            public float FieldOfView = 55f;
            /// <summary>How quickly the camera eases to where it wants to be (per second); 0 snaps.</summary>
            public float Follow = 3f;
            /// <summary>Glide on unscaled time (true) so slow motion doesn't slow the camera too.</summary>
            public bool Unscaled = true;
            /// <summary>Show the mechanic's body where the player is.</summary>
            public bool ShowFigure = true;
            /// <summary>Never dip under the ground or into scenery.</summary>
            public bool KeepAboveGround = true;
            /// <summary>Snap straight to the first frame instead of flying out from the player's eyes.</summary>
            public bool Cut;
        }

        private sealed class Claim
        {
            public object Owner;
            public Shot Shot;
            public bool UntilGrounded;
        }

        private readonly List<Claim> claims = new List<Claim>();
        private Camera firstPerson, drone;
        private string firstPersonTag;
        private readonly List<Renderer> hidden = new List<Renderer>();
        private Transform figureRoot;
        private MechanicModel.Figure figure;
        private Quaternion restR, restL, restKneeL, restKneeR;
        private FirstPersonController movement;
        private Shot current;
        private float yaw;
        private Vector3 look;
        private bool on;

        /// <summary>True while the drone view is up.</summary>
        public bool Showing => on;
        public Camera Camera => drone;
        /// <summary>The mechanic's stand-in body while the view is up (null otherwise).</summary>
        public Transform Figure => figureRoot;

        /// <summary>
        /// Cutscene control of the third-person mechanic (the <see cref="SignalLost.Cutscenes.Cutscene"/> system, 12-06):
        /// walk in place (the cutscene moves the player), lie back (degrees: 90 is flat on their back), raise the right
        /// arm (degrees, for a swig or a wave) and both arms (surrender, cheering).
        /// </summary>
        public bool FigureWalking { get; set; }
        public float FigureLean { get; set; }
        public float FigureArmRaise { get; set; }
        public float FigureArmsUp { get; set; }
        /// <summary>The figure's right arm (cutscenes hang props on it: the flask).</summary>
        public Transform FigureArm => figure != null ? figure.ArmR : null;

        /// <summary>Puts the figure back to plain following.</summary>
        public void ResetFigurePose()
        {
            FigureWalking = false;
            FigureLean = FigureArmRaise = FigureArmsUp = 0f;
        }
        /// <summary>The owner of the claim driving the view now, or null.</summary>
        public object Driver => claims.Count > 0 ? claims[claims.Count - 1].Owner : null;

        /// <summary>The player's drone camera (added on first use).</summary>
        public static DroneCam For(Component player)
        {
            if (player == null) return null;
            GameObject go = player.gameObject;
            var life = go.GetComponentInParent<PlayerLife>();
            if (life != null) go = life.gameObject;
            return go.TryGetComponent(out DroneCam cam) ? cam : go.AddComponent<DroneCam>();
        }

        /// <summary>The player's drone camera, or null if there's no player.</summary>
        public static DroneCam ForPlayer()
        {
            var life = FindAnyObjectByType<PlayerLife>();
            return life != null ? For(life) : null;
        }

        private void Awake() => movement = GetComponent<FirstPersonController>();

        /// <summary>Takes the view with <paramref name="shot"/> (replacing <paramref name="owner"/>'s earlier claim).</summary>
        public void Take(object owner, Shot shot)
        {
            if (owner == null || shot == null) return;
            claims.RemoveAll(c => c.Owner == owner);
            claims.Add(new Claim { Owner = owner, Shot = shot });
            if (!on) Begin(shot);
            else if (shot != current) Switch(shot);
        }

        /// <summary>Gives the view back now.</summary>
        public void Release(object owner)
        {
            claims.RemoveAll(c => c.Owner == owner);
            AfterRelease();
        }

        /// <summary>
        /// Gives the view back once the player is standing on the ground. Until then the camera follows from behind and
        /// the player can move as usual. <paramref name="chase"/> replaces the claim's shot meanwhile (default: a chase view).
        /// </summary>
        public void ReleaseWhenGrounded(object owner, Shot chase = null)
        {
            Claim claim = claims.Find(c => c.Owner == owner);
            if (claim == null) return;
            if (Grounded()) { Release(owner); return; }
            claim.UntilGrounded = true;
            claim.Shot = chase ?? ChaseShot();
            if (claims[claims.Count - 1] == claim) Switch(claim.Shot);
        }

        /// <summary>Whether <paramref name="owner"/> holds a claim.</summary>
        public bool Holds(object owner) => claims.Exists(c => c.Owner == owner);

        /// <summary>A view from behind and above the player, looking where they look: for moving in third person.</summary>
        public Shot ChaseShot() => new Shot
        {
            Position = () => transform.position - Flat(transform.forward) * 7f + Vector3.up * 3.6f,
            Focus = () => transform.position + Vector3.up * 1.4f + Flat(transform.forward) * 4f,
            Follow = 5f,
            Unscaled = false,
        };

        /// <summary>A steady, zoomed-out view of the player (and <paramref name="also"/>, if given) slowly circling.</summary>
        public Shot WideShot(Func<Vector3> also = null, float distance = 16f, float height = 9f) => new Shot
        {
            Focus = also == null ? (Func<Vector3>)(() => transform.position + Vector3.up * 1.2f)
                : () => Vector3.Lerp(transform.position + Vector3.up * 1.2f, also(), 0.4f),
            Distance = distance,
            Height = height,
            Orbit = 4f,
        };

        private static Vector3 Flat(Vector3 v)
        {
            v.y = 0f;
            return v.sqrMagnitude > 0.0001f ? v.normalized : Vector3.forward;
        }

        private bool Grounded() => movement == null || movement.IsGrounded || !movement.enabled && !movement.Held;

        private void AfterRelease()
        {
            if (claims.Count == 0) { Stop(); return; }
            Switch(claims[claims.Count - 1].Shot);
        }

        private void OnDisable()
        {
            claims.Clear();
            Stop();
        }

        // ---------- Switching views ----------

        private void Begin(Shot shot)
        {
            firstPerson = GetComponentInChildren<Camera>(true);
            if (firstPerson == null) return;
            on = true;
            drone = new GameObject("Drone Camera").AddComponent<Camera>();
            drone.CopyFrom(firstPerson);
            drone.nearClipPlane = 0.2f;
            var from = firstPerson.GetUniversalAdditionalCameraData();
            var to = drone.GetUniversalAdditionalCameraData();
            to.renderPostProcessing = from.renderPostProcessing;
            to.antialiasing = from.antialiasing;
            to.renderShadows = from.renderShadows;
            firstPersonTag = firstPerson.CompareTag("MainCamera") ? "MainCamera" : firstPerson.tag;
            firstPerson.enabled = false; // its audio listener stays: the world is heard from where the player is
            firstPerson.tag = "Untagged";
            drone.tag = "MainCamera";
            drone.transform.SetPositionAndRotation(firstPerson.transform.position, firstPerson.transform.rotation);
            look = firstPerson.transform.position + firstPerson.transform.forward * 5f;

            hidden.Clear();
            foreach (Renderer r in GetComponentsInChildren<Renderer>())
                if (r.enabled) { r.enabled = false; hidden.Add(r); }
            BuildFigure();
            Switch(shot);
        }

        private void Switch(Shot shot)
        {
            current = shot;
            if (drone == null) return;
            Vector3 focus = FocusOf(shot);
            if (shot.StartYaw.HasValue) yaw = shot.StartYaw.Value;
            else
            {
                // From behind where the player is looking, so the cut keeps their sense of direction.
                Vector3 back = -Flat(firstPerson != null ? firstPerson.transform.forward : transform.forward);
                yaw = Mathf.Atan2(back.x, back.z) * Mathf.Rad2Deg;
            }
            drone.fieldOfView = shot.FieldOfView;
            if (shot.Cut)
            {
                drone.transform.position = Want(shot, focus);
                look = focus;
                drone.transform.rotation = Quaternion.LookRotation(look - drone.transform.position);
            }
        }

        private void Stop()
        {
            if (!on) return;
            on = false;
            current = null;
            foreach (Renderer r in hidden) if (r != null) r.enabled = true;
            hidden.Clear();
            if (firstPerson != null)
            {
                firstPerson.enabled = true;
                firstPerson.tag = string.IsNullOrEmpty(firstPersonTag) || firstPersonTag == "Untagged" ? "MainCamera" : firstPersonTag;
            }
            if (drone != null) Destroy(drone.gameObject);
            if (figureRoot != null) Destroy(figureRoot.gameObject);
            drone = null;
            figureRoot = null;
            figure = null;
            ResetFigurePose();
        }

        // ---------- Every frame ----------

        private void LateUpdate()
        {
            if (!on) return;
            claims.RemoveAll(c => c.Owner is UnityEngine.Object o && o == null); // a destroyed owner lets go
            for (int i = claims.Count - 1; i >= 0; i--)
                if (claims[i].UntilGrounded && Grounded()) claims.RemoveAt(i);
            if (claims.Count == 0) { Stop(); return; }
            Shot shot = claims[claims.Count - 1].Shot;
            if (shot != current) Switch(shot);

            // The boss combo's own drone is up: it has the screen.
            var comboView = GetComponent("BossComboView") as Behaviour;
            bool comboShowing = comboView != null && (bool)(comboView.GetType().GetProperty("Showing")?.GetValue(comboView) ?? false);
            drone.enabled = !comboShowing;
            if (!comboShowing)
            {
                firstPerson.enabled = false;
                drone.tag = "MainCamera";
            }
            if (figureRoot != null) figureRoot.gameObject.SetActive(shot.ShowFigure && !comboShowing);
            PoseFigure();
            Fly(shot);
        }

        private Vector3 FocusOf(Shot shot) => shot.Focus != null ? shot.Focus() : transform.position + Vector3.up * 1.2f;

        private Vector3 Want(Shot shot, Vector3 focus)
        {
            if (shot.Position != null) return shot.Position();
            var round = new Vector3(Mathf.Sin(yaw * Mathf.Deg2Rad), 0f, Mathf.Cos(yaw * Mathf.Deg2Rad));
            return focus + round * shot.Distance + Vector3.up * shot.Height;
        }

        private void Fly(Shot shot)
        {
            float dt = shot.Unscaled ? Time.unscaledDeltaTime : Time.deltaTime;
            yaw += shot.Orbit * dt;
            Vector3 focus = FocusOf(shot);
            Vector3 at = Want(shot, focus);
            if (shot.KeepAboveGround) at = KeepClear(at, focus);
            float k = shot.Follow <= 0f ? 1f : 1f - Mathf.Exp(-shot.Follow * dt);
            drone.transform.position = Vector3.Lerp(drone.transform.position, at, k);
            look = Vector3.Lerp(look, focus, shot.Follow <= 0f ? 1f : 1f - Mathf.Exp(-shot.Follow * 2f * dt));
            Vector3 view = look - drone.transform.position;
            if (view.sqrMagnitude > 0.0001f) drone.transform.rotation = Quaternion.LookRotation(view);
            drone.fieldOfView = Mathf.Lerp(drone.fieldOfView, shot.FieldOfView, k);
            float trauma = CameraShake.Trauma;
            if (trauma > 0f)
            {
                float t = Time.unscaledTime * 25f;
                drone.transform.position += drone.transform.rotation * new Vector3(Mathf.PerlinNoise(t, 0.1f) - 0.5f, Mathf.PerlinNoise(0.3f, t) - 0.5f, 0f) * trauma * trauma;
            }
        }

        /// <summary>The ground height under <paramref name="at"/> (scenery only: no creatures, no player), or -infinity.</summary>
        public static float GroundUnder(Vector3 at)
        {
            float best = float.MaxValue, groundY = float.NegativeInfinity;
            foreach (RaycastHit hit in Physics.RaycastAll(at + Vector3.up * 80f, Vector3.down, 200f, ~0, QueryTriggerInteraction.Ignore))
            {
                if (hit.distance >= best || hit.collider is CharacterController || hit.collider.GetComponentInParent<Health>() != null) continue;
                best = hit.distance;
                groundY = hit.point.y;
            }
            return groundY;
        }

        // Above the ground, and pulled in front of any wall between the focus and the camera.
        private static Vector3 KeepClear(Vector3 at, Vector3 focus)
        {
            float ground = GroundUnder(at);
            if (ground > at.y - 1.5f) at.y = ground + 1.5f;
            Vector3 toCam = at - focus;
            if (toCam.sqrMagnitude > 0.01f &&
                Physics.SphereCast(focus, 0.3f, toCam.normalized, out RaycastHit block, toCam.magnitude, ~0, QueryTriggerInteraction.Ignore) &&
                !(block.collider is CharacterController) && block.collider.GetComponentInParent<Health>() == null)
                at = focus + toCam.normalized * Mathf.Max(1.5f, block.distance - 0.3f);
            return at;
        }

        // ---------- The mechanic's stand-in ----------

        private void BuildFigure()
        {
            figureRoot = new GameObject("Drone View Mechanic").transform;
            var body = new GameObject("Body").transform;
            body.SetParent(figureRoot, false);
            figure = MechanicModel.BuildFigure(body, Outfits.Paint, new Vector3(0f, 0f, 10f), new Vector3(0f, 0f, -10f), 1f, 1f,
                Outfits.Mechanic(StageTheme.Current));
            MechanicModel.WearPropellerHat(figure, SignalLost.Player.PropellerHat.PlayerOwns);
            foreach (Renderer r in figureRoot.GetComponentsInChildren<Renderer>(true))
            {
                r.shadowCastingMode = ShadowCastingMode.On;
                r.receiveShadows = true;
            }
            restR = figure.ArmR.localRotation;
            restL = figure.ArmL.localRotation;
            if (figure.KneeL != null) restKneeL = figure.KneeL.localRotation;
            if (figure.KneeR != null) restKneeR = figure.KneeR.localRotation;
            figureRoot.SetPositionAndRotation(transform.position, Quaternion.LookRotation(Flat(transform.forward)));
        }

        // Stands where the player is, faces their way, and swings arms and legs while they run.
        private void PoseFigure()
        {
            if (figureRoot == null || figure == null) return;
            figureRoot.position = transform.position;
            Quaternion facing = Quaternion.LookRotation(Flat(transform.forward)) * Quaternion.Euler(-FigureLean, 0f, 0f);
            figureRoot.rotation = Quaternion.Slerp(figureRoot.rotation, facing, 1f - Mathf.Exp(-12f * Time.unscaledDeltaTime));
            bool running = movement != null && movement.IsRunning && movement.IsGrounded;
            float swing = running ? Mathf.Sin(movement.StridePhase * Mathf.PI * 2f) * 35f : FigureWalking ? Mathf.Sin(Time.time * 7f) * 30f : 0f;
            float air = movement != null && !movement.IsGrounded && !movement.Held ? 1f : 0f;
            float up = FigureArmsUp;
            figure.ArmR.localRotation = restR * Quaternion.Euler(swing - 20f * air - Mathf.Max(FigureArmRaise, up), 0f, 0f);
            figure.ArmL.localRotation = restL * Quaternion.Euler(-swing - 20f * air - up, 0f, 0f);
            if (figure.KneeL != null) figure.KneeL.localRotation = restKneeL * Quaternion.Euler(-swing * 0.8f + 25f * air, 0f, 0f);
            if (figure.KneeR != null) figure.KneeR.localRotation = restKneeR * Quaternion.Euler(swing * 0.8f + 25f * air, 0f, 0f);
        }
    }
}
