using SignalLost.Audio;
using SignalLost.Combat;
using SignalLost.Effects;
using SignalLost.Player;
using UnityEngine;
using UnityEngine.Rendering;

namespace SignalLost.Melee
{
    /// <summary>
    /// The knuckles' boss combo (Adam, 12-05, reworked 12-06; docs/melee-rage.md):
    /// <list type="number">
    /// <item>With Knuckles III and <see cref="RageNeeded"/>+ rage stacks (75%+), the magnet pull (right click) aimed at
    /// any boss or mini-boss (<see cref="IBossClimb"/>) within <see cref="startRange"/> m pulls the player onto it.</item>
    /// <item>Right click is the grip: hold it the whole way up. Each left click punches and hops the player round the
    /// boss (front, side, back, side) and higher. Let go of right click, or stop punching for <see cref="grace"/> s, and
    /// the player falls off, keeping their rage.</item>
    /// <item>After <see cref="PunchesNeeded"/> punches, holding left click too slams: the boss staggers, all rage is
    /// spent, and the player is thrown clear and lands in a ground slam (whose kills give no rage).</item>
    /// </list>
    /// Damage is a share of the boss's health whatever the knuckles or rage (8% of a stage boss's, 12% of a
    /// mini-boss's), two fifths in the punches and the rest in the slam, and never past the end of its current phase.
    /// The player can't be hurt from the pull until they land. On the boss the view goes third person
    /// (<see cref="BossComboView"/>). <see cref="BossComboHud"/> prompts every step. Added with the rest of melee by
    /// <see cref="MeleeLoadout"/>; input comes from <see cref="PlayerFists"/>, which also throws the punches.
    /// </summary>
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(200)] // after the boss animates (its LateUpdate), so the player sits on this frame's pose
    public sealed class BossCombo : MonoBehaviour
    {
        public enum Step { None, Pulling, Climbing, SlamReady, Falling }

        [Tooltip("Rage stacks needed to start a combo (Adam: above 75% of the meter).")]
        [SerializeField, Range(1, RageMeter.MaxStacks)] private int rageNeeded = 8;
        [Tooltip("Punches from the bottom of the climb to the top, before the slam.")]
        [SerializeField, Min(1)] private int punchesNeeded = 10;
        [Tooltip("How far from the boss's surface the player can be when the magnet pull starts the combo (Adam, 12-06: 45 m felt like a teleport).")]
        [SerializeField, Min(3f)] private float startRange = 12f;
        [Tooltip("Knuckle tier the combo unlocks at.")]
        [SerializeField, Range(1, 3)] private int tierNeeded = 3;
        [Tooltip("Degrees off the crosshair the boss's middle may be when the pull misses its body (12-06: 9 was hard on small, quick mini-bosses).")]
        [SerializeField, Min(1f)] private float aimCone = 14f;
        [Tooltip("Once a boss is selected (outlined in blue), it stays selected while its middle is within this many degrees of the crosshair.")]
        [SerializeField, Min(1f)] private float stickyCone = 28f;
        [SerializeField, Min(0.1f)] private float pullTime = 0.55f;
        [Tooltip("A whole combo's damage as a share of a stage boss's maximum health (no knuckle or rage bonus).")]
        [SerializeField, Range(0.01f, 0.5f)] private float bossShare = 0.08f;
        [Tooltip("A whole combo's damage as a share of a mini-boss's maximum health.")]
        [SerializeField, Range(0.01f, 0.5f)] private float miniBossShare = 0.12f;
        [Tooltip("How much of the combo's damage the punches deal between them (the slam deals the rest).")]
        [SerializeField, Range(0f, 0.9f)] private float punchesShare = 0.4f;
        [Tooltip("Every punch after the first is this much harder than the one before.")]
        [SerializeField, Min(0f)] private float punchRamp = 0.08f;
        [Tooltip("Degrees round the boss each punch hops the player (90: front, side, back, other side).")]
        [SerializeField] private float hopAngle = 90f;
        [Tooltip("Seconds without a punch before the player loses their grip.")]
        [SerializeField, Min(0.3f)] private float grace = 1.8f;
        [Tooltip("Seconds the slam waits to be held before the player loses their grip.")]
        [SerializeField, Min(0.5f)] private float slamGrace = 3.5f;
        [Tooltip("Seconds both buttons must be held to slam.")]
        [SerializeField, Min(0.05f)] private float slamHold = 0.35f;

        public static BossCombo Instance { get; private set; }

        public Step Current { get; private set; }
        public IBossClimb Target { get; private set; }
        public int Punches { get; private set; }
        public int PunchesNeeded => punchesNeeded;
        public int RageNeeded => rageNeeded;
        /// <summary>Pulled onto, climbing or about to slam a boss: the player is held there.</summary>
        public bool Holding => Current == Step.Pulling || Current == Step.Climbing || Current == Step.SlamReady;
        /// <summary>
        /// The boss a right click would start the combo on right now: the fists up, the rage and knuckles for it, and a
        /// climbable boss in range and in the crosshair. It is outlined in blue (<see cref="ComboTargetFx"/>) and the
        /// knuckles spark (Adam, 12-06). Null when there's none.
        /// </summary>
        public IBossClimb Selected { get; private set; }
        /// <summary>The blue outline on the selected boss.</summary>
        public ComboTargetFx TargetFx => targetFx;
        private ComboTargetFx targetFx;
        /// <summary>Share of the time left before the grip goes (1 just punched).</summary>
        public float GripLeft => Current == Step.Climbing ? Mathf.Clamp01(1f - (Time.time - lastPunch) / grace)
            : Current == Step.SlamReady ? Mathf.Clamp01(1f - (Time.time - lastPunch) / slamGrace) : 0f;
        /// <summary>The whole combo's damage, set when it starts (a share of the boss's health, capped at its phase).</summary>
        public float Budget { get; private set; }
        /// <summary>How far round the boss the player has hopped (degrees from where they started), eased.</summary>
        public float Around => climbShown * punchesNeeded * hopAngle;
        /// <summary>Climb progress shown (0-1), eased toward the punches landed.</summary>
        public float ClimbShown => climbShown;
        /// <summary>Where on the boss the player started: a flat direction in the boss's own space.</summary>
        public Vector3 StartSide => startSide;
        public float StartRange => startRange;
        public int TierNeeded => tierNeeded;
        /// <summary>For automated tests (no mouse): the grip counts as held.</summary>
        public bool AssumeGrip { get; set; }
        /// <summary>How far through holding both buttons for the slam (0-1).</summary>
        public float SlamCharge { get; private set; }
        /// <summary>When the last combo ended, how (true: slammed), and the damage it did.</summary>
        public float EndedAt { get; private set; } = float.NegativeInfinity;
        public bool LastFinished { get; private set; }
        public float LastDamage { get; private set; }
        public event System.Action<bool, float> Ended;

        private PlayerFists fists;
        private RageMeter rage;
        private FirstPersonController movement;
        private Health health;
        private Transform eye;
        private Vector3 pullFrom;
        private float stepStarted, lastPunch, climbShown, releasedAt, comboDamage;
        private bool queued, madeInvulnerable;
        private Vector3 startSide = Vector3.forward;
        private float punchUnit;
        private LineRenderer beam;

        // ---------- Setup ----------

        private void Awake()
        {
            fists = GetComponent<PlayerFists>();
            movement = GetComponent<FirstPersonController>();
            health = GetComponent<Health>();
            var laser = GetComponent<MiningLaser>();
            Camera view = GetComponentInChildren<Camera>(true);
            eye = laser != null && laser.AimOrigin != null ? laser.AimOrigin : view != null ? view.transform : transform;
        }

        private void Start() => rage = GetComponent<RageMeter>();

        private void OnEnable()
        {
            Instance = this;
            BossComboHud.Ensure();
            if (GetComponent<BossComboView>() == null) gameObject.AddComponent<BossComboView>();
        }

        private void OnDestroy()
        {
            if (targetFx != null) Destroy(targetFx.gameObject);
        }

        private void OnDisable()
        {
            Selected = null;
            if (targetFx != null) targetFx.Show(null);
            if (Holding) LetGo(false, Vector3.zero);
            EndFall();
            if (Instance == this) Instance = null;
        }

        // ---------- Starting ----------

        /// <summary>Whether a combo could start now if a boss were in the crosshair (the knuckles and the rage).</summary>
        public bool Ready => Current == Step.None && fists != null && fists.KnuckleTier >= tierNeeded && rage != null && rage.Stacks >= rageNeeded;

        /// <summary>
        /// The magnet pull asks first: if a climbable boss is in the crosshair and the player has the rage, the combo
        /// starts and the pull is used. Returns true if it started.
        /// </summary>
        public bool TryStart()
        {
            if (!Ready || movement == null) return false;
            IBossClimb boss = Selected != null && Selected.CanBeClimbed && InRange(Selected) ? Selected : Aimed();
            if (boss == null) return false;
            Begin(boss);
            return true;
        }

        /// <summary>Starts a combo on <paramref name="boss"/> regardless of aim (tests).</summary>
        public bool Begin(IBossClimb boss)
        {
            if (boss == null || !boss.CanBeClimbed || movement == null || Holding) return false;
            EndFall();
            Target = boss;
            Punches = 0;
            comboDamage = 0f;
            // The combo's damage: a share of the boss's health, never past the end of this phase.
            Health body = boss.Body;
            float share = boss.IsMiniBoss ? miniBossShare : bossShare;
            Budget = body != null ? Mathf.Min(share * body.Max, Mathf.Max(0f, body.Current - boss.PhaseFloor)) : 0f;
            float ramp = 0f;
            for (int i = 0; i < punchesNeeded; i++) ramp += 1f + punchRamp * i;
            punchUnit = Budget * punchesShare / Mathf.Max(1f, ramp);
            Transform root = (boss as Component)?.transform;
            Vector3 side = transform.position - boss.ClimbCentre;
            side.y = 0f;
            if (side.sqrMagnitude < 0.01f) side = -transform.forward;
            startSide = root != null ? root.InverseTransformDirection(side.normalized) : side.normalized;
            climbShown = 0f;
            SlamCharge = 0f;
            queued = false;
            pullFrom = transform.position;
            Current = Step.Pulling;
            stepStarted = Time.time;
            movement.Hold();
            MakeInvulnerable();
            rage?.KeepUp();
            boss.ComboStarted();
            SignalLost.Progression.CampSave.MarkComboUsed(); // its "ready" prompts stop after the first (Adam, 12-06)
            beam = BeamLine();
            ClimbPoint(0f, out Vector3 feet, out Vector3 outward);
            Face(outward);
            Sfx.PlayAt("chain_swish", transform.position, 0.9f, 0.6f, 25f);
            Sfx.PlayAt("hex_zap", transform.position, 0.8f, 0.7f, 25f);
            Sfx.PlayAt("laser_charge_full", transform.position, 0.6f, 1.2f, 25f);
            GaussFx.Bolt(eye.position + eye.forward * 0.5f - eye.up * 0.2f, feet + Vector3.up * 1.4f, 0.1f, 0.35f, true);
            CameraShake.Add(0.2f);
            return true;
        }

        // The boss under the crosshair (its body, if nothing solid is in front), or the one the crosshair is nearly on.
        private IBossClimb Aimed()
        {
            Vector3 from = eye.position, forward = eye.forward;
            RaycastHit[] hits = Physics.RaycastAll(from, forward, startRange + 2f, ~0, QueryTriggerInteraction.Ignore);
            System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));
            foreach (RaycastHit hit in hits)
            {
                if (hit.collider.transform.IsChildOf(transform)) continue;
                IBossClimb boss = BossClimbs.Of(hit.collider);
                if (boss != null) return boss.CanBeClimbed ? boss : null;
                if (hit.collider.GetComponentInParent<Health>() == null) break; // a wall: no aim-assist through it
            }
            IBossClimb best = null;
            float bestAngle = aimCone;
            foreach (IBossClimb boss in BossClimbs.Live)
            {
                if (!boss.CanBeClimbed) continue;
                Vector3 to = boss.ClimbCentre - from;
                if (!InRange(boss)) continue;
                float angle = Vector3.Angle(forward, to);
                if (angle >= bestAngle) continue;
                bestAngle = angle;
                best = boss;
            }
            return best;
        }

        /// <summary>
        /// Whether the player is close enough to start a combo on <paramref name="boss"/>: within <see cref="startRange"/>
        /// of the near side of its body (big bosses are measured from their surface, not their middle).
        /// </summary>
        public bool InRange(IBossClimb boss)
        {
            if (boss == null) return false;
            Vector3 side = transform.position - boss.ClimbCentre;
            side.y = 0f;
            boss.ClimbPoint(0.3f, side, out Vector3 feet, out _);
            Vector3 gap = feet - transform.position;
            gap.y *= 0.5f; // height matters less: a flier overhead is still in reach
            return gap.magnitude <= startRange;
        }

        /// <summary>The climb point at progress <paramref name="t"/>, hopping round the boss as the punches land.</summary>
        private void ClimbPoint(float t, out Vector3 feet, out Vector3 outward)
        {
            Transform root = (Target as Component)?.transform;
            Vector3 side = root != null ? root.TransformDirection(startSide) : startSide;
            side.y = 0f;
            side = Quaternion.AngleAxis(t * punchesNeeded * hopAngle, Vector3.up) * (side.sqrMagnitude > 0.001f ? side.normalized : Vector3.forward);
            Target.ClimbPoint(t, side, out feet, out outward);
        }

        // ---------- Input (from PlayerFists while holding) ----------

        /// <summary>Takes this frame's buttons while the player is on the boss.</summary>
        public void Drive(bool attackPressed, bool attackHeld, bool pullHeld)
        {
            // Right click is the grip (Adam, 12-06): let go of it before the slam and the player falls off.
            pullHeld |= AssumeGrip;
            if ((Current == Step.Climbing || Current == Step.SlamReady) && !pullHeld)
            {
                LetGo(false, Vector3.zero);
                return;
            }
            if (Current == Step.Climbing && attackPressed)
            {
                if (fists.IsBusy) queued = true;
                else fists.ComboPunch(Punches);
            }
            if (Current == Step.SlamReady)
            {
                SlamCharge = attackHeld && pullHeld ? SlamCharge + Time.deltaTime / slamHold : Mathf.MoveTowards(SlamCharge, 0f, Time.deltaTime * 3f);
                if (SlamCharge >= 1f) Slam();
            }
        }

        /// <summary>A combo punch lands (PlayerFists calls this at the strike).</summary>
        public void LandPunch()
        {
            if (Current != Step.Climbing || Target == null) return;
            Punches++;
            lastPunch = Time.time;
            Hit(punchUnit * (1f + punchRamp * (Punches - 1)), Punches == punchesNeeded);
            Target.ComboHit(Punches, punchesNeeded);
            if (Punches < punchesNeeded) return;
            Current = Step.SlamReady;
            stepStarted = Time.time;
            SlamCharge = 0f;
            Sfx.PlayAt("laser_charge_full", transform.position, 0.9f, 0.8f, 30f);
            GaussFx.Ring(Contact(), 2.5f, 0.5f, 0.3f);
        }

        // ---------- Every frame ----------

        private void Update()
        {
            // Which boss a right click would start on: shown on the boss and on the knuckles before the click.
            bool canPick = Ready && fists != null && fists.isActiveAndEnabled && movement != null && movement.enabled;
            IBossClimb pick = null;
            if (canPick)
            {
                // Sticky: once selected, a quick small boss stays selected while it's roughly in the crosshair.
                if (Selected != null && !(Selected is Component gone && gone == null) && Selected.CanBeClimbed && InRange(Selected)
                    && Vector3.Angle(eye.forward, Selected.ClimbCentre - eye.position) <= stickyCone)
                    pick = Selected;
                else pick = Aimed();
            }
            Selected = pick;
            if (targetFx == null && pick != null) targetFx = ComboTargetFx.Create();
            if (targetFx != null) targetFx.Show(pick);
        }

        private void LateUpdate()
        {
            if (Current == Step.Falling) { UpdateFall(); return; }
            if (!Holding) return;
            bool lost = Target == null || (Target is Component c && c == null) || !Target.CanBeClimbed || fists == null || !fists.isActiveAndEnabled;
            if (lost)
            {
                LetGo(false, Vector3.zero);
                return;
            }
            rage?.KeepUp();
            ClimbPoint(0f, out Vector3 start, out Vector3 outward);
            switch (Current)
            {
                case Step.Pulling:
                {
                    float k = Mathf.Clamp01((Time.time - stepStarted) / pullTime);
                    Vector3 at = Vector3.Lerp(pullFrom, start, Mathf.SmoothStep(0f, 1f, k)) + Vector3.up * Mathf.Sin(k * Mathf.PI) * 2.5f;
                    Place(at);
                    if (beam != null) Jag(beam, at + Vector3.up * 1.2f + outward * -0.3f, start + Vector3.up * 1.4f - outward * 1f);
                    if (k >= 1f)
                    {
                        Current = Step.Climbing;
                        lastPunch = Time.time;
                        if (beam != null) Destroy(beam.gameObject);
                        beam = null;
                        Sfx.PlayAt("laser_slam", transform.position, 0.8f, 1.3f, 25f);
                        GaussFx.Pop(Contact(), outward, 1f, 16);
                        CameraShake.Add(0.25f);
                    }
                    break;
                }
                case Step.Climbing:
                case Step.SlamReady:
                {
                    float want = Punches / (float)punchesNeeded;
                    climbShown = Mathf.MoveTowards(climbShown, want, Time.deltaTime * 0.55f); // a visible hop to the next point
                    ClimbPoint(climbShown, out Vector3 feet, out Vector3 facing);
                    Place(feet);
                    Face(facing);
                    if (queued && !fists.IsBusy && Current == Step.Climbing)
                    {
                        queued = false;
                        fists.ComboPunch(Punches);
                    }
                    float allowed = Current == Step.Climbing ? grace : slamGrace;
                    if (Time.time - lastPunch > allowed) LetGo(false, Vector3.zero);
                    break;
                }
            }
        }

        private void Place(Vector3 feet)
        {
            transform.position = feet;
            Physics.SyncTransforms();
        }

        private void Face(Vector3 outward)
        {
            Vector3 look = -outward;
            look.y = 0f;
            if (look.sqrMagnitude > 0.01f) transform.rotation = Quaternion.LookRotation(look);
        }

        // Where the fists meet the boss: just in front of the player's eyes, on its surface.
        private Vector3 Contact()
        {
            if (Target == null) return eye.position + eye.forward;
            ClimbPoint(climbShown, out Vector3 feet, out Vector3 outward);
            return feet + Vector3.up * 1.1f - outward * 0.5f;
        }

        private void Hit(float damage, bool heavy)
        {
            Vector3 point = Contact();
            ClimbPoint(climbShown, out _, out Vector3 outward);
            bool damaged;
            float before = Target.Body.Current;
            using (RageMeter.As(RageMeter.KillKind.Melee)) damaged = Target.Body.TakeExactDamage(damage, gameObject);
            comboDamage += Mathf.Max(0f, before - Target.Body.Current);
            HitFeedback.Melee(point, outward, damaged ? HitFeedback.Result.Damaged : HitFeedback.Result.NoDamage, heavy, GaussFx.Energy);
            GaussFx.Pop(point, outward, heavy ? 1.3f : 0.7f, heavy ? 18 : 9);
            if (Punches % 3 == 0)
                GaussFx.Bolt(point, point + Vector3.up * Random.Range(1.5f, 3f) + Random.insideUnitSphere * 1.5f, 0.06f, 0.2f);
            CameraShake.Add(heavy ? 0.3f : 0.12f);
            fists.MarkHit();
        }

        // ---------- The slam and letting go ----------

        private void Slam()
        {
            Vector3 point = Contact();
            ClimbPoint(climbShown, out Vector3 feet, out Vector3 outward);
            float before = Target.Body.Current;
            // The rest of the budget (a hair over, so a combo sized to the phase's end does end it).
            float slam = Mathf.Max(0f, Budget - comboDamage) + 0.01f;
            using (RageMeter.As(RageMeter.KillKind.Melee)) Target.Body.TakeExactDamage(slam, gameObject);
            comboDamage += Mathf.Max(0f, before - Target.Body.Current);
            Target.ComboSlammed();

            // A gauss detonation against the boss: rings, a flash, lightning crawling over its armour, a shower of sparks.
            ParticleBurst.Explosion(point, 3.2f);
            GaussFx.Ring(point, 6f, 0.6f, 0.9f);
            GaussFx.Ring(point, 3.5f, 0.45f, 0.6f);
            GaussFx.Pop(point, outward, 4f, 70);
            for (int i = 0; i < 8; i++)
                GaussFx.Bolt(point, point + Quaternion.AngleAxis(i * 45f, outward) * Vector3.up * Random.Range(3f, 6f), 0.1f, 0.45f, true);
            ParticleBurst.Spawn(ParticleBurst.Kind.Sparks, point, outward, 60, 0.1f, 14f, 50f, Color.Lerp(GaussFx.Energy, Color.white, 0.4f));
            Sfx.PlayAt("laser_blast", point, 1f, 0.6f, 60f);
            Sfx.PlayAt("bolt_impact", point, 1f, 0.5f, 60f);
            Sfx.PlayAt("car_explode", point, 0.7f, 0.9f, 60f);
            CameraShake.Add(1f);
            fists.MarkHit();
            rage?.ResetStacks(); // the combo spends the rage
            // Thrown clear, diving to the ground below for a ground slam.
            LetGo(true, outward * 7f + Vector3.down * 18f);
        }

        private void LetGo(bool finished, Vector3 velocity)
        {
            IBossClimb boss = Target;
            Vector3 outward = Vector3.zero;
            if (boss != null && !(boss is Component c && c == null)) ClimbPoint(climbShown, out _, out outward);
            if (beam != null) Destroy(beam.gameObject);
            beam = null;
            if (!finished)
            {
                velocity = outward * 5f + Vector3.up * 3f;
                Sfx.PlayAt("chain_swish", transform.position, 0.6f, 0.7f, 20f);
            }
            if (movement != null) movement.Release(velocity);
            Current = Step.Falling;
            releasedAt = Time.time;
            fallFrom = transform.position.y;
            slamOnLanding = finished;
            Target = null;
            queued = false;
            SlamCharge = 0f;
            if (boss != null && !(boss is Component d && d == null)) boss.ComboEnded();
            EndedAt = Time.time;
            LastFinished = finished;
            LastDamage = comboDamage;
            Ended?.Invoke(finished, comboDamage);
        }

        private float fallFrom;
        private bool slamOnLanding;

        // Still safe while falling; the finished combo lands in a ground slam.
        private void UpdateFall()
        {
            bool landed = movement == null || (Time.time - releasedAt > 0.15f && movement.IsGrounded);
            if (landed && slamOnLanding)
            {
                slamOnLanding = false;
                // The landing's kills give no rage: the combo just spent it (Adam, 12-06: it used to refill straight away).
                using (RageMeter.NoGain()) fists.ComboLanding(Mathf.Max(0f, fallFrom - transform.position.y));
            }
            if ((landed && Time.time - releasedAt > 0.5f) || Time.time - releasedAt > 6f) EndFall();
        }

        private void EndFall()
        {
            if (Current == Step.Falling) Current = Step.None;
            slamOnLanding = false;
            if (health != null) health.Unguard(this);
            madeInvulnerable = false;
        }

        private void MakeInvulnerable()
        {
            if (health == null) return;
            health.Guard(this); // its own claim (12-06): see Health.Guard
            madeInvulnerable = true;
        }

        // ---------- The magnet beam ----------

        private static LineRenderer BeamLine()
        {
            var line = new GameObject("Combo Magnet Beam").AddComponent<LineRenderer>();
            line.sharedMaterial = GaussFx.EnergyMaterial;
            line.useWorldSpace = true;
            line.positionCount = 12;
            line.widthMultiplier = 0.08f;
            line.shadowCastingMode = ShadowCastingMode.Off;
            line.receiveShadows = false;
            return line;
        }

        private static void Jag(LineRenderer line, Vector3 a, Vector3 b)
        {
            for (int i = 0; i < line.positionCount; i++)
            {
                float t = i / (float)(line.positionCount - 1);
                line.SetPosition(i, Vector3.Lerp(a, b, t) + Random.insideUnitSphere * 0.25f * Mathf.Sin(t * Mathf.PI));
            }
            line.widthMultiplier = 0.06f + 0.05f * Random.value;
        }
    }
}
