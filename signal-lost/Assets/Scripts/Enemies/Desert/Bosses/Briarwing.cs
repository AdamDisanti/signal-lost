using System.Collections;
using SignalLost.Audio;
using SignalLost.Combat;
using SignalLost.Effects;
using UnityEngine;

namespace SignalLost.Enemies.Desert
{
    /// <summary>
    /// Briarwing, the Thorn Wyvern (the Wreck Field; docs/desert-bosses.md). Mostly grounded; it takes off only for its
    /// signature dives.
    ///
    /// Phase 1 (Briar): wing-claw swipes (left, right), tail lash when you're beside or behind it, the briar lunge (a
    /// biting lunge at range), and the thorn barrage (rears up, three volleys of five thorns that stick in the ground).
    /// Phase 2 (Bristling): its thorns glow; the swipes end in a delayed two-handed slam, the barrage tracks you, and the
    /// spinning dive (a hop, a hang, then a corkscrew dive along a line, trailing thorns) is added.
    /// Phase 3 (Thornstorm): the spike dive bomb (it climbs high, its shadow hunts you, it plunges and spikes burst out in
    /// two expanding rings) and longer combos.
    ///
    /// Openings: after the slam, the lunge, the spinning dive (it lands tangled) and the dive bomb (it's stuck in the
    /// sand). Its throat glow is a weak spot, doubly so while it barrages.
    ///
    /// Flight (11-22, the user: real flight, not a stiff, over-powered lift): the body rises on each wing's downstroke
    /// and barely on the folded upstroke (<see cref="BeatLift"/>, timed by the clips' "downstroke"/"upstroke" moments),
    /// it climbs at a heavy flyer's pace, it flies where it is heading and banks into its turns and pitches with its
    /// climb (<see cref="Lean"/>), it glides when it is up to speed and hovers when it holds still, it stoops with its
    /// wings folding, and if it loses its prey in the air it flares and lands (<see cref="Landing"/>).
    ///
    /// The bloom wyvern (12-06, Lawson: more visually interesting, more than its three main attacks, neon; see
    /// docs/desert-boss-rework.md). Neon veins run along its wing fingers and spine, green, then violet, then magenta,
    /// and its wingtips trail light in the air. Five more moves, all of which work the Roost: the Briar Wall (it drives
    /// its wings into the sand and roars hedges up round you: a corridor, then a cage), the Wing Gust (three huge beats
    /// that throw you back into the hedges; hedges and wrecks shelter you, and the gust blows its spores along), the
    /// Spore Bloom (phase 2+: pods that burst into stinging neon clouds and then into thorns; shoot them first), the
    /// Strafe Run (phase 2+: a low, fast pass along a line, raking thorns) and the Tail Spear (it turns its back and
    /// spears its tail out at you; from phase 2 a hedge grows along it). Its Roost blooms and withers with it
    /// (<see cref="BriarwingArena"/>). Before the fight it circles overhead while its brood is fought
    /// (<see cref="BossGauntlet"/>), then dives in.
    /// </summary>
    public sealed class Briarwing : DuelBoss
    {
        [Header("Briarwing")]
        [SerializeField] private Material thornMaterial;
        [Tooltip("The throat's hitbox (a weak spot).")]
        [SerializeField] private Health throat;
        [SerializeField, Min(0f)] private float swipeDamage = 22f;
        [SerializeField, Min(0f)] private float slamDamage = 32f;
        [SerializeField, Min(0f)] private float tailDamage = 24f;
        [SerializeField, Min(0f)] private float lungeDamage = 28f;
        [SerializeField, Min(0f)] private float thornDamage = 13f;
        [SerializeField, Min(0f)] private float diveDamage = 30f;
        [SerializeField, Min(0f)] private float bombDamage = 35f;
        [SerializeField, Min(0f)] private float spikeDamage = 22f;

        [Header("Flight")]
        [Tooltip("Metres a second it climbs on average while taking off (faster on the downstroke, slower on the upstroke).")]
        [SerializeField, Min(1f)] private float climbSpeed = 5.5f;
        [Tooltip("How high the dive bomb climbs above the ground, in metres.")]
        [SerializeField, Min(4f)] private float diveBombHeight = 13f;
        [Tooltip("Top speed while hunting from the air, metres a second.")]
        [SerializeField, Min(1f)] private float flySpeed = 9f;
        [Tooltip("Most it can bank in a turn, degrees.")]
        [SerializeField, Range(0f, 60f)] private float maxBank = 35f;

        [Header("Bloom (12-06)")]
        [Tooltip("Unlit, tinted at runtime: its wingtip trails, hedge vines and spore pods.")]
        [SerializeField] private Material neonLine;
        [SerializeField, Min(0f)] private float wallDamage = 10f;
        [SerializeField, Min(0f)] private float gustDamage = 10f;
        [Tooltip("Metres the strongest gust throws you back.")]
        [SerializeField, Min(0f)] private float gustShove = 7f;
        [SerializeField, Min(0f)] private float sporeDamage = 6f;
        [SerializeField, Min(0f)] private float sporeBurstDamage = 12f;
        [SerializeField, Min(0f)] private float strafeDamage = 28f;
        [SerializeField, Min(0f)] private float spearDamage = 30f;
        [Tooltip("How high it circles over the Roost while its brood fights (the gauntlet).")]
        [SerializeField, Min(4f)] private float circleHeight = 15f;

        private static readonly Color[] PhaseNeon = { new Color(0.3f, 1f, 0.45f), new Color(0.8f, 0.35f, 1f), new Color(1f, 0.2f, 0.7f) };
        private Material neonGlow;
        private Light throatLight;
        private TrailRenderer[] trails = new TrailRenderer[0];
        private BriarwingArena arena;
        private bool fromSky;
        private float neonFlare;
        private Color Neon => PhaseNeon[Mathf.Clamp(DuelPhase - 1, 0, PhaseNeon.Length - 1)];

        private Material thornGlow;
        private bool barraging;
        private Color glow;
        private Transform visual;
        private Vector3 bodyCentre;
        private float roll, pitch;

        protected override void OnBossStarted()
        {
            base.OnBossStarted();
            RelayPart(throat, 0);
            visual = transform.Find("Visual");
            // The body's middle (the spine), about which it banks and pitches in the air.
            bodyCentre = visual != null ? visual.parent.InverseTransformPoint(BonePosition("Spine")) : Vector3.up * 2.8f;
            foreach (Renderer r in GetComponentsInChildren<Renderer>())
                foreach (Material m in r.materials)
                    if (m.name.StartsWith("BriarwingThorn")) thornGlow = m;
            SetGlow(Color.black);
            foreach (Renderer r in GetComponentsInChildren<Renderer>())
                foreach (Material m in r.materials)
                    if (m.name.StartsWith("BriarwingNeon")) neonGlow = m;
            Transform mouth = Bone("Mouth");
            if (mouth != null)
            {
                var go = new GameObject("Throat Glow");
                go.transform.SetParent(mouth, false);
                throatLight = go.AddComponent<Light>();
                throatLight.type = LightType.Point;
                throatLight.range = 7f;
                throatLight.intensity = 2f;
                throatLight.shadows = LightShadows.None;
            }
            var made = new System.Collections.Generic.List<TrailRenderer>();
            // The 12-06 model has sockets at the finger tips (Finger3End) and a club bone (Tail6); older builds don't.
            foreach (string[] names in new[] { new[] { "Finger3EndL", "Finger3L" }, new[] { "Finger3EndR", "Finger3R" }, new[] { "Tail6", "Tail5" } })
            {
                string bone = names[1];
                Transform b = Bone(names[0]);
                if (b == null) b = Bone(names[1]);
                if (b == null || neonLine == null) continue;
                var go = new GameObject("Neon Trail");
                go.transform.SetParent(b, false);
                var trail = go.AddComponent<TrailRenderer>();
                trail.time = 0.45f;
                trail.minVertexDistance = 0.2f;
                trail.widthMultiplier = bone == "Tail5" ? 0.18f : 0.28f;
                trail.widthCurve = AnimationCurve.Linear(0f, 1f, 1f, 0f);
                trail.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                trail.receiveShadows = false;
                trail.emitting = false;
                made.Add(trail);
            }
            trails = made.ToArray();
            MakeThrusters();
            arena = BriarwingArena.Near(Home);
            if (arena != null) arena.Wake(gameObject);
            SetNeon(Neon);
        }

        protected override void DefineAttacks()
        {
            Attacks.Add(new Attack { Name = "Swipes", Run = Swipes, MaxRange = 7f, MaxAngle = 65f, Weight = 3f, Cooldown = 2.5f });
            Attacks.Add(new Attack { Name = "TailLash", Run = TailLash, MaxRange = 9f, MinAngle = 75f, Weight = 5f, Cooldown = 4f });
            Attacks.Add(new Attack { Name = "Lunge", Run = Lunge, MinRange = 5f, MaxRange = 15f, MaxAngle = 45f, Weight = 2.5f, Cooldown = 4f });
            Attacks.Add(new Attack { Name = "Barrage", Run = Barrage, MinRange = 9f, MaxRange = 32f, Weight = 2f, Cooldown = 10f, HyperArmor = true });
            Attacks.Add(new Attack { Name = "SpinDive", Run = SpinDive, MinRange = 7f, MaxRange = 26f, MinPhase = 2, Weight = 2.2f, Cooldown = 9f, HyperArmor = true });
            Attacks.Add(new Attack { Name = "DiveBomb", Run = DiveBomb, MinRange = 0f, MinPhase = 3, Weight = 2.5f, Cooldown = 15f, HyperArmor = true });
            // 12-06, the bloom wyvern.
            Attacks.Add(new Attack { Name = "BriarWall", Run = BriarWall, MinRange = 4f, MaxRange = 26f, Weight = 2.2f, Cooldown = 12f, HyperArmor = true,
                When = () => BriarHedge.All.Count < 40 });
            Attacks.Add(new Attack { Name = "Gust", Run = Gust, MaxRange = 15f, MaxAngle = 70f, Weight = 2.4f, Cooldown = 9f, HyperArmor = true });
            Attacks.Add(new Attack { Name = "TailSpear", Run = TailSpear, MinRange = 4f, MaxRange = 11f, MaxAngle = 40f, Weight = 2f, Cooldown = 7f });
            Attacks.Add(new Attack { Name = "SporeSpit", Run = SporeSpit, MinRange = 6f, MaxRange = 30f, MinPhase = 2, Weight = 2f, Cooldown = 11f });
            Attacks.Add(new Attack { Name = "Strafe", Run = StrafeRun, MinRange = 8f, MaxRange = 40f, MinPhase = 2, Weight = 2f, Cooldown = 13f, HyperArmor = true });
        }

        protected override void OnDuelPhase(int phase)
        {
            SetGlow(phase >= 3 ? new Color(0.6f, 1.6f, 0.35f) : phase == 2 ? new Color(0.3f, 0.8f, 0.18f) : Color.black);
            SetNeon(Neon);
            neonFlare = 1f;
            if (arena != null) arena.OnPhase(phase, gameObject);
        }

        protected override void OnDuelReset()
        {
            SetGlow(Color.black);
            Level();
            SetNeon(PhaseNeon[0]);
            if (arena != null) arena.ResetArena(gameObject);
        }

        protected override void OnDuelDeath()
        {
            if (arena != null) arena.Calm();
            SetNeon(Color.black);
            foreach (TrailRenderer t in trails)
                if (t != null) t.emitting = false;
            KillThrusters();
        }

        // ---------- Neon ----------

        private void SetNeon(Color colour)
        {
            if (neonGlow != null)
            {
                neonGlow.EnableKeyword("_EMISSION");
                neonGlow.SetColor("_EmissionColor", colour * 3f);
            }
            if (throatLight != null) throatLight.color = colour;
            Material line = neonLine != null ? StormFx.Tint(neonLine, colour) : null;
            foreach (TrailRenderer t in trails)
                if (t != null && line != null) t.sharedMaterial = line;
            for (int i = 0; i < 2; i++)
            {
                if (plumes[i] != null && line != null) plumes[i].sharedMaterial = line;
                if (plumeLights[i] != null) plumeLights[i].color = colour;
            }
        }

        protected override void AnimateBoss(float dt)
        {
            base.AnimateBoss(dt);
            if (IsDead) return;
            neonFlare = Mathf.MoveTowards(neonFlare, 0f, dt * 1.5f);
            float pulse = 0.8f + 0.2f * Mathf.Sin(Time.time * (DuelPhase >= 3 ? 9f : 4f)) + neonFlare * 2f;
            if (neonGlow != null) neonGlow.SetColor("_EmissionColor", Neon * (3f * pulse));
            if (throatLight != null) throatLight.intensity = (barraging ? 6f : 2f) * pulse;
            bool flying = Airborne || CurrentMove == "Circling" || CurrentMove == "Strafe";
            foreach (TrailRenderer t in trails)
                if (t != null) t.emitting = flying;
            AnimateThrusters(dt, flying);
        }

        // ---------- Wing thrusters (12-07) ----------

        // The salvaged ship parts on its wings are working thrusters now (Lawson, 12-07: "side thrusters on the wing that
        // offer improved mobility"). The model has a socket at each nacelle's nose and nozzle (ThrusterNose / Thruster,
        // riding the forearm bones), so the plume always comes out of the nozzle whatever the wing is doing. They idle in
        // the air, the outer one fires to whip it round a turn, both fire for the strafe pass and the lunge, and one
        // flares to throw it sideways (a juke) while it circles. The payoff: it turns harder, picks up speed faster and
        // reaches further than it did when the parts were only plating.
        private const int PlumePoints = 6;
        private const float ThrusterTurn = 1.35f, ThrusterAccel = 1.3f;
        private const float JukeDistance = 6f, JukeTime = 0.45f;
        private readonly Transform[] thrusterExit = new Transform[2], thrusterNose = new Transform[2];
        private readonly LineRenderer[] plumes = new LineRenderer[2];
        private readonly Light[] plumeLights = new Light[2];
        private readonly float[] throttle = new float[2], boost = new float[2];
        private float jukeBank;

        private void MakeThrusters()
        {
            string[] sides = { "L", "R" };
            for (int i = 0; i < 2; i++)
            {
                thrusterExit[i] = Bone("Thruster" + sides[i]);
                thrusterNose[i] = Bone("ThrusterNose" + sides[i]);
                // Builds from before 12-07 have plating there, not thrusters: no plumes.
                if (thrusterExit[i] == null || thrusterNose[i] == null || neonLine == null) continue;
                var go = new GameObject("Thruster Plume " + sides[i]);
                go.transform.SetParent(thrusterExit[i], false);
                var line = go.AddComponent<LineRenderer>();
                line.useWorldSpace = true;
                line.positionCount = PlumePoints;
                line.widthCurve = new AnimationCurve(new Keyframe(0f, 0.75f), new Keyframe(0.2f, 1f), new Keyframe(1f, 0f));
                line.numCapVertices = 3;
                line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                line.receiveShadows = false;
                line.enabled = false;
                plumes[i] = line;
                var light = go.AddComponent<Light>();
                light.type = LightType.Point;
                light.range = 5f;
                light.intensity = 0f;
                light.shadows = LightShadows.None;
                plumeLights[i] = light;
            }
        }

        /// <summary>Fires the thrusters (0 to 1 each, left then right) for a moment; they ease back down after.</summary>
        private void Thrust(float left, float right)
        {
            boost[0] = Mathf.Max(boost[0], left);
            boost[1] = Mathf.Max(boost[1], right);
        }

        private void AnimateThrusters(float dt, bool flying)
        {
            for (int i = 0; i < 2; i++)
            {
                float want = Mathf.Max(flying ? 0.25f : 0f, boost[i]);
                throttle[i] = Mathf.MoveTowards(throttle[i], want, dt * (want > throttle[i] ? 9f : 3f));
                boost[i] = Mathf.MoveTowards(boost[i], 0f, dt * 4f);
                LineRenderer line = plumes[i];
                if (line == null) continue;
                bool on = throttle[i] > 0.03f;
                line.enabled = on;
                float flicker = Random.Range(0.82f, 1.18f);
                if (plumeLights[i] != null) plumeLights[i].intensity = on ? throttle[i] * 4f * flicker : 0f;
                if (!on) continue;
                Vector3 exit = thrusterExit[i].position, nose = thrusterNose[i].position;
                // The nacelle is 1.9 m long in the model: size the plume to it, whatever the prefab's scale.
                float size = Vector3.Distance(exit, nose) / 1.9f;
                Vector3 dir = (exit - nose).normalized;
                float length = (0.5f + 3.4f * throttle[i]) * size * flicker;
                for (int k = 0; k < PlumePoints; k++)
                {
                    float u = k / (float)(PlumePoints - 1);
                    Vector3 p = exit + dir * (length * u);
                    if (k > 0) p += Random.insideUnitSphere * (0.07f * u * length);
                    line.SetPosition(k, p);
                }
                line.widthMultiplier = (0.38f + 0.3f * throttle[i]) * size * flicker;
            }
        }

        private void KillThrusters()
        {
            for (int i = 0; i < 2; i++)
            {
                throttle[i] = boost[i] = 0f;
                if (plumes[i] != null) plumes[i].enabled = false;
                if (plumeLights[i] != null) plumeLights[i].intensity = 0f;
            }
            jukeBank = 0f;
        }

        protected override void OnMoveEnded()
        {
            if (circling && !fromSky && !Airborne && Agent != null && !Agent.enabled)
            {
                // Circling was cut short (a reset, not the dive in): back down onto the NavMesh.
                circling = false;
                SetAirborne(true);
                SetAirborne(false);
            }
            barraging = false;
            jukeBank = 0f;
            SetGlow(glow);
            Level();
        }

        protected override float OnPartHit(int part, float amount, GameObject source) => amount * (barraging ? 2f : 1.25f);

        // ---------- Held: circling over its brood (the gauntlet), then the dive in ----------

        private bool circling;

        protected override void UpdateHeld(float dt)
        {
            if (!Busy && Table != null && !IsDead) Run(Circle(), "Circling", null);
        }

        protected override void OnHeldChanged(bool isHeld)
        {
            if (isHeld) return;
            fromSky = circling && transform.position.y > GroundBelow(transform.position).y + 3f;
            Engage();
        }

        /// <summary>
        /// Wide, slow circles high over the Roost while its brood fights, wingtips trailing neon, now and then spitting
        /// three thorns down at the player. Flown by hand with the agent off, but not "airborne": cutting it short for the
        /// dive in must not snap it to the ground (<see cref="OnMoveEnded"/> puts it down otherwise).
        /// </summary>
        private IEnumerator Circle()
        {
            circling = true;
            if (transform.position.y < GroundBelow(transform.position).y + 2f)
            {
                Play("Takeoff");
                yield return Until("launch", 0, () => Track(120f));
                Sfx.PlayAt("chain_swish", transform.position, 1f, 0.35f, 70f);
            }
            if (Agent != null && Agent.enabled)
            {
                if (AgentReady) Halt();
                Agent.enabled = false;
            }
            Play("Flap", 0.25f);
            string flight = "Flap";
            float radius = Mathf.Max(6f, Mathf.Min(14f, ArenaRadius - 4f));
            Vector3 from = transform.position - Home;
            float angle = Mathf.Atan2(from.z, from.x), speed = 2f, sinceSwitch = 0f, glideFor = 2.5f;
            float nextVolley = Time.time + Random.Range(6f, 9f);
            float nextJuke = Time.time + Random.Range(5f, 8f), juke = 0f, jukeSide = 1f;
            while (true)
            {
                float high = GroundBelow(Home).y + circleHeight;
                angle += flySpeed * 0.6f / radius * Time.deltaTime;
                Vector3 aim = Home + new Vector3(Mathf.Cos(angle + 0.6f), 0f, Mathf.Sin(angle + 0.6f)) * radius;
                sinceSwitch += Time.deltaTime;
                // 12-07 (Lawson: "he no longer flaps his wings"): at height it used to glide for the whole circle, wings
                // locked. Now a glide lasts a few seconds, sinking a little, and then it beats back up for a few strokes.
                string want;
                if (transform.position.y < high - 1.5f) want = "Flap";
                else if (flight == "Glide") want = sinceSwitch > glideFor ? "Flap" : "Glide";
                else want = sinceSwitch > 2.2f ? "Glide" : "Flap";
                if (want != flight && sinceSwitch > 1.2f)
                {
                    Play(want, 0.35f);
                    flight = want;
                    sinceSwitch = 0f;
                    glideFor = Random.Range(2f, 3.5f);
                }
                float climb = (high - transform.position.y) * 1.2f;
                // Gliding it sinks; flapping it rises (a little, if it's already up there), so the beats look like work.
                if (flight == "Glide") climb = Mathf.Min(climb, -0.6f);
                else climb = ((transform.position.y < high + 1f ? Mathf.Max(climb, 0.4f) : climb) + 0.3f) * BeatLift();
                // Now and then one thruster flares and throws it sideways off its line: hard to keep a bead on.
                if (Time.time >= nextJuke)
                {
                    nextJuke = Time.time + Random.Range(5f, 8f);
                    jukeSide = Random.value < 0.5f ? -1f : 1f;
                    juke = JukeTime;
                    Sfx.PlayAt("chain_swish", transform.position, 1.3f, 0.4f, 70f);
                }
                float jukeBell = 0f;
                if (juke > 0f)
                {
                    juke -= Time.deltaTime;
                    jukeBell = Mathf.Sin(Mathf.PI * Mathf.Clamp01(1f - juke / JukeTime));
                    // The bell's average is 2/pi of its peak: this peak covers JukeDistance in JukeTime.
                    transform.position += transform.right * (jukeSide * jukeBell * JukeDistance / (JukeTime * 0.637f) * Time.deltaTime);
                    // Thrown right by the left thruster, left by the right one.
                    if (jukeSide > 0f) Thrust(1f, 0f);
                    else Thrust(0f, 1f);
                }
                jukeBank = jukeSide * 160f * jukeBell;
                speed = Fly(aim, flySpeed * 0.6f, 4f, 70f, climb, speed);
                if (Time.time >= nextVolley)
                {
                    nextVolley = Time.time + Random.Range(9f, 13f);
                    if (Target != null && TargetAlive)
                    {
                        Vector3 mouth = BonePosition("Mouth");
                        Vector3 dir = (BossFx.PlayerChest - mouth).normalized;
                        for (int i = -1; i <= 1; i++)
                        {
                            Vector3 d = Quaternion.AngleAxis(i * 6f, Vector3.up) * dir;
                            Keep(ThornShot.Fire(spikeMesh, thornMaterial, mouth + d * 1.2f, d, 24f, thornDamage * 0.7f, gameObject, 4f));
                        }
                        Sfx.PlayAt("laser_shot_weak", mouth, 1f, 0.45f, 90f);
                    }
                }
                yield return null;
            }
        }

        /// <summary>
        /// The fight starts. Released from circling it glides in and stoops onto the sand near the player (its shadow
        /// marks where), spikes bursting from the impact, then roars; otherwise it just roars.
        /// </summary>
        protected override IEnumerator Intro()
        {
            if (!fromSky)
            {
                if (arena != null) arena.Land(transform.position, gameObject);
                yield return Roar(false);
                yield break;
            }
            fromSky = false;
            SetAirborne(true);
            Vector3 away = transform.position - (Target != null ? Target.position : Home);
            away.y = 0f;
            Vector3 land = ClampToArena(Target != null ? Target.position + away.normalized * 7f : Home, 4f);
            GroundMarker marker = Marker(land, 4.8f, true);
            Play("Glide", 0.3f);
            Sfx.PlayAt("magic_charge", transform.position, 1f, 0.5f, 120f);
            float speed = flySpeed * 0.6f, t = 0f;
            Vector3 flat = transform.position - land;
            flat.y = 0f;
            float start = Mathf.Max(1f, flat.magnitude);
            while (t < 4f)
            {
                flat = transform.position - land;
                flat.y = 0f;
                if (flat.magnitude < 1.5f) break;
                t += Time.deltaTime;
                float climb = (land.y + 7f - transform.position.y) * 0.8f;
                speed = Fly(land, flySpeed * 1.4f, 10f, 140f, climb, speed);
                marker.Progress = Mathf.Clamp01(1f - flat.magnitude / start) * 0.9f;
                yield return null;
            }
            Play("Plunge", 0.08f);
            Level();
            Vector3 ground = GroundBelow(transform.position);
            float fall = 4f;
            while (transform.position.y > ground.y + 0.05f)
            {
                fall = Mathf.Min(36f, fall + 55f * Time.deltaTime);
                transform.position = Vector3.MoveTowards(transform.position, ground, fall * Time.deltaTime);
                yield return null;
            }
            SetAirborne(false);
            circling = false;
            Sfx.PlayAt("car_explode", ground, 1f, 0.6f, 90f);
            Strike(ground + Vector3.up, 4.8f, bombDamage * 0.6f, 6f);
            Keep(SpikeRing.Spawn(spikeMesh, thornMaterial, ground, 3f, 12f, 9f, spikeDamage * 0.6f, gameObject));
            ParticleBurst.Spawn(ParticleBurst.Kind.Sand, ground + Vector3.up * 0.5f, Vector3.up, 30, 2.5f, 7f, 80f);
            Play("Impact", 0.05f);
            if (arena != null) arena.Land(ground, gameObject);
            yield return Seconds(0.6f / Tempo);
            yield return Roar(false);
        }

        private void SetGlow(Color color, bool remember = true)
        {
            if (remember) glow = color;
            if (thornGlow == null) return;
            thornGlow.EnableKeyword("_EMISSION");
            thornGlow.SetColor("_EmissionColor", color);
        }

        private bool Close(float range) => Target != null && FlatDistance(Target.position) <= range;

        // ---------- Wing-claw swipes, the delayed slam ----------

        private IEnumerator Swipes()
        {
            LookDuringMove(true);
            bool slam = DuelPhase >= 2;
            yield return Swipe("SwipeL", "WingHandL", false);
            if (!Close(8f)) yield break;
            yield return Swipe("SwipeR", "WingHandR", !slam);
            if (!slam) yield break;
            if (!Close(9f)) yield break;
            yield return Slam();
            if (DuelPhase >= 3 && Random.value < 0.45f && Target != null && FlatDistance(Target.position) > 6f)
                yield return SpinDive();
        }

        private IEnumerator Swipe(string clip, string hand, bool last)
        {
            Play(clip);
            float move = Moment("move"), hit = Moment("hit");
            yield return UntilTime(move, () => CloseIn(4.5f, 170f));
            Sfx.PlayAt("chain_swish", transform.position, 0.9f, 0.7f, 40f);
            yield return StrikeWindow(hit - 0.1f, hit + 0.12f, () => BonePosition(hand), 2.1f, swipeDamage, 2.5f, false, () => Lurch(5f));
            if (last) yield return Finish(() => Track(40f));
            else yield return UntilTime(hit + 0.3f, () => Track(60f));
        }

        private IEnumerator Slam()
        {
            Play("Slam");
            float move = Moment("move"), hit = Moment("hit");
            // The delay: it hangs at the top far longer than the swipes, to catch an early dodge.
            yield return UntilTime(move, () => Track(120f));
            yield return UntilTime(hit, () => Lurch(4f));
            Vector3 centre = (BonePosition("WingHandL") + BonePosition("WingHandR")) * 0.5f;
            Strike(centre, 3.2f, slamDamage, 4f);
            Sfx.PlayAt("laser_slam", centre, 1f, 0.6f, 50f);
            if (DuelPhase >= 3) Keep(SpikeRing.Spawn(spikeMesh, thornMaterial, GroundBelow(centre), 1.5f, 6f, 9f, spikeDamage * 0.7f, gameObject, 1.3f, 0.6f, 1.2f));
            yield return Finish();
        }

        // ---------- Tail lash ----------

        private IEnumerator TailLash()
        {
            Play("TailLash");
            float from = Moment("hit_start"), to = Moment("hit_end");
            yield return UntilTime(from - 0.1f);
            Sfx.PlayAt("chain_swish", transform.position, 1f, 0.5f, 40f);
            yield return StrikeWindow(from, to, ClosestTail, 2.4f, tailDamage, 5f, true);
            yield return Finish();
        }

        private Vector3 ClosestTail()
        {
            Vector3 best = BonePosition("Tail4");
            float d = BossFx.DistanceToPlayer(best);
            foreach (string bone in new[] { "Tail2", "Tail3", "Tail5" })
            {
                Vector3 p = BonePosition(bone);
                float pd = BossFx.DistanceToPlayer(p);
                if (pd < d)
                {
                    d = pd;
                    best = p;
                }
            }
            return best;
        }

        // ---------- Briar lunge ----------

        private IEnumerator Lunge()
        {
            LookDuringMove(true);
            Play("Lunge");
            float start = Moment("move_start"), end = Moment("move_end"), hit = Moment("hit");
            yield return UntilTime(start, () => Track(220f));
            LookDuringMove(false);
            Sfx.PlayAt("crab_snip", transform.position, 1f, 0.5f, 40f);
            // The wing thrusters fire for it (12-07): it reaches further than it could on its legs alone.
            float reach = Target != null ? Mathf.Clamp(FlatDistance(Target.position) - 3.6f, 1.5f, 11f) : 7f;
            var landed = new Ref<bool>();
            IEnumerator travel = Travel(transform.forward, reach, (end - start) * 1.1f);
            while (travel.MoveNext())
            {
                Thrust(1f, 1f);
                if (!landed.Value && ClipTime >= hit - 0.08f && Strike(BonePosition("Mouth"), 2.0f, lungeDamage, 3f)) landed.Value = true;
                yield return travel.Current;
            }
            yield return StrikeWindow(hit - 0.05f, hit + 0.15f, () => BonePosition("Mouth"), 2.0f, landed.Value ? 0f : lungeDamage, 3f);
            yield return Finish();
        }

        // ---------- Thorn barrage ----------

        private IEnumerator Barrage()
        {
            barraging = true;
            Play("Barrage");
            float flare = Moment("flare");
            yield return UntilTime(flare, () => Track(150f));
            SetGlow(new Color(1.2f, 2.4f, 0.6f), false);
            Sfx.PlayAt("magic_charge", transform.position, 0.9f, 0.7f, 50f);
            float[] volleys = Table.Times(Playing, "volley");
            for (int v = 0; v < volleys.Length; v++)
            {
                yield return UntilTime(volleys[v], () => Track(DuelPhase >= 2 ? 160f : 40f));
                Volley(v);
            }
            SetGlow(glow);
            yield return Finish();
        }

        private void Volley(int index)
        {
            if (Target == null) return;
            Vector3 from = BonePosition("Mouth");
            Vector3 aim = BossFx.PlayerChest;
            if (DuelPhase >= 2 && BossFx.PlayerBody != null) aim += BossFx.PlayerBody.velocity * 0.35f; // leads you
            Vector3 dir = (aim - from).normalized;
            int count = DuelPhase >= 3 ? 7 : 5;
            float spread = DuelPhase >= 3 ? 9f : 11f;
            float offset = index % 2 == 1 ? spread * 0.5f : 0f; // alternate volleys interleave
            for (int i = 0; i < count; i++)
            {
                float yaw = (i - (count - 1) * 0.5f) * spread + offset;
                Vector3 d = Quaternion.AngleAxis(yaw, Vector3.up) * dir;
                Keep(ThornShot.Fire(spikeMesh, thornMaterial, from + d * 1.2f, d, 28f, thornDamage, gameObject, DuelPhase >= 3 ? 6f : 4f));
            }
            Sfx.PlayAt("laser_shot_weak", from, 1f, 0.45f, 60f);
        }

        // ---------- Briar Wall (12-06) ----------

        // Rears, drives both wing-knuckles into the sand and roars hedges up round the player: in phase 1 a corridor that
        // funnels them back towards it, from phase 2 a cage with two ways out. They stand a while, sting, and can be shot down.
        private IEnumerator BriarWall()
        {
            LookDuringMove(false);
            Play("BriarCall");
            yield return Until("slam", 0, () => Track(160f));
            Vector3 knuckles = GroundBelow(transform.position + transform.forward * 2.6f);
            Strike(knuckles + Vector3.up, 3.2f, wallDamage * 1.5f, 4f);
            Sfx.PlayAt("laser_slam", knuckles, 1f, 0.5f, 60f);
            ParticleBurst.Spawn(ParticleBurst.Kind.Sand, knuckles + Vector3.up * 0.4f, Vector3.up, 30, 2.5f, 6f, 80f);
            yield return Until("roar");
            Sfx.PlayAt("kong_roar", transform.position, 1f, 1.15f, 90f);
            neonFlare = 1f;
            yield return Until("grow");
            Vector3 p = BossFx.PlayerFeet;
            Vector3 toward = p - transform.position;
            toward.y = 0f;
            if (toward.sqrMagnitude < 0.01f) toward = transform.forward;
            toward.Normalize();
            Vector3 side = Vector3.Cross(Vector3.up, toward);
            float life = DuelPhase >= 2 ? 15f : 12f;
            var walls = new System.Collections.Generic.List<(Vector3 centre, Vector3 along, float length)>();
            if (DuelPhase == 1)
            {
                walls.Add((p + side * 3.2f, toward, 10f));
                walls.Add((p - side * 3.2f, toward, 10f));
                walls.Add((p + toward * 4.5f, side, 7f));
            }
            else
            {
                int gapA = Random.Range(0, 6), gapB = (gapA + 3) % 6;
                for (int i = 0; i < 6; i++)
                {
                    if (i == gapA || i == gapB) continue;
                    float a = i * 60f + Random.Range(-6f, 6f);
                    Vector3 out_ = Quaternion.AngleAxis(a, Vector3.up) * toward;
                    walls.Add((p + out_ * 6.5f, Vector3.Cross(Vector3.up, out_), 6.2f));
                }
            }
            foreach ((Vector3 centre, Vector3 along, float length) in walls)
            {
                Keep(BriarHedge.Spawn(spikeMesh, thornMaterial, neonLine, Neon, GroundBelow(centre), along, length, life, wallDamage, 60f, gameObject));
                ParticleBurst.Spawn(ParticleBurst.Kind.Sparks, GroundBelow(centre) + Vector3.up, Vector3.up, 10, 1.5f, 3f, 90f, Neon);
                yield return Seconds(0.07f);
            }
            Sfx.PlayAt("wood_smash", p, 1f, 0.6f, 60f);
            yield return Finish(() => Track(60f));
            // Thornstorm: caged, then shot at.
            if (DuelPhase >= 3 && Random.value < 0.5f && Target != null && FlatDistance(Target.position) > 8f) yield return Barrage();
        }

        // ---------- Wing Gust (12-06) ----------

        // Rises into a hover and hammers the air forward three times. Each gust throws the player back (into the hedges,
        // ideally), stings up close and blows its spores along; from phase 2 it carries thorns. Anything solid between
        // you and it (a hedge, the skiff, a rock) shelters you.
        private IEnumerator Gust()
        {
            LookDuringMove(false);
            Play("Gust");
            yield return Until("launch", 0, () => Track(150f));
            Sfx.PlayAt("chain_swish", transform.position, 1f, 0.35f, 60f);
            float[] gusts = Table.Times(Playing, "gust");
            for (int i = 0; i < gusts.Length; i++)
            {
                yield return UntilTime(gusts[i], () => Track(70f));
                GustBeat(i, i == gusts.Length - 1);
            }
            yield return Finish();
        }

        private void GustBeat(int index, bool last)
        {
            Vector3 origin = transform.position + Vector3.up * 3f;
            Vector3 forward = transform.forward;
            Sfx.PlayAt("chain_swish", origin, 1f, 0.25f + index * 0.05f, 70f);
            for (int k = 1; k <= 3; k++)
                ParticleBurst.Spawn(ParticleBurst.Kind.Sand, GroundBelow(transform.position + forward * (k * 4f)) + Vector3.up * 0.6f, forward, 14, 1.8f, 14f, 30f);
            // Its spores ride the wind.
            foreach (SporeBloom bloom in FindObjectsByType<SporeBloom>(FindObjectsSortMode.None))
            {
                Vector3 d = bloom.transform.position - transform.position;
                d.y = 0f;
                if (d.magnitude < 18f && Vector3.Angle(forward, d) < 45f) bloom.transform.position = BossFx.Ground(bloom.transform.position + forward * 3f);
            }
            if (DuelPhase >= 2)
                for (int t = -2; t <= 2; t++)
                {
                    Vector3 d = Quaternion.AngleAxis(t * 9f + Random.Range(-3f, 3f), Vector3.up) * forward;
                    Keep(ThornShot.Fire(spikeMesh, thornMaterial, origin + d * 1.5f - Vector3.up * 1.6f, (d - Vector3.up * 0.04f).normalized, 24f, thornDamage * 0.8f, gameObject, 4f));
                }
            if (Target == null) return;
            Vector3 to = Target.position - transform.position;
            to.y = 0f;
            float distance = to.magnitude;
            if (distance > 18f || Vector3.Angle(forward, to) > 40f) return;
            if (Sheltered(origin, BossFx.PlayerChest))
            {
                MiniBossHud.Message("Sheltered from the gust", new Color(0.7f, 1f, 0.75f), 1f);
                return;
            }
            ShovePlayer(to, gustShove * Mathf.Clamp01(1.15f - distance / 20f) * (last && DuelPhase >= 3 ? 1.5f : 1f));
            if (distance < 7f) Hurt(gustDamage);
        }

        // True if something solid stands between the gust and the player.
        private bool Sheltered(Vector3 from, Vector3 to)
        {
            Vector3 d = to - from;
            foreach (RaycastHit hit in Physics.RaycastAll(from, d.normalized, d.magnitude - 0.6f, ~0, QueryTriggerInteraction.Ignore))
            {
                if (hit.collider.transform.IsChildOf(transform) || hit.collider is CharacterController) continue;
                if (hit.collider.GetComponentInParent<DesertFodder>() != null) continue;
                return true;
            }
            return false;
        }

        // ---------- Spore Bloom (12-06) ----------

        // The throat swells and three pods arc out: one at the player, two to their sides. Each bursts into a pulsing neon
        // cloud that stings, then bursts again into thorns. Shoot a cloud to pop it harmlessly.
        private IEnumerator SporeSpit()
        {
            LookDuringMove(true);
            Play("Spit");
            barraging = true; // the throat is open: its weak spot
            float[] spits = Table.Times(Playing, "spit");
            for (int i = 0; i < spits.Length; i++)
            {
                yield return UntilTime(spits[i], () => Track(120f));
                Vector3 aim = BossFx.PlayerFeet;
                if (BossFx.PlayerBody != null) aim += BossFx.PlayerBody.velocity * 0.6f;
                Vector3 side = Vector3.Cross(Vector3.up, (aim - transform.position).normalized);
                aim += side * (i == 1 ? 0f : i == 0 ? -3.5f : 3.5f) + (Vector3)(Random.insideUnitCircle * 1.2f).XZ();
                SpitPod(GroundBelow(aim));
            }
            barraging = false;
            yield return Finish();
        }

        private void SpitPod(Vector3 target)
        {
            Vector3 from = BonePosition("Mouth");
            const float gravity = 18f, time = 1f;
            Vector3 v = (target - from) / time + Vector3.up * (0.5f * gravity * time);
            Color colour = DuelPhase >= 3 ? PhaseNeon[2] : PhaseNeon[1];
            Material pod = neonLine != null ? StormFx.Tint(neonLine, colour) : thornMaterial;
            int thorns = DuelPhase >= 3 ? 10 : 7;
            Keep(BossPuff.Spawn(puffMesh, pod, from, v, 3f, 0.5f, 0.7f, gravity, landed =>
                SporeBloom.Spawn(puffMesh, neonLine != null ? neonLine : thornMaterial, spikeMesh, thornMaterial, colour, landed, 2.6f,
                    DuelPhase >= 3 ? 2.6f : 3.2f, sporeDamage, sporeBurstDamage, thorns, gameObject)));
            Sfx.PlayAt("flask_glug", from, 1f, 0.5f, 50f);
        }

        // ---------- Strafe Run (12-06) ----------

        // Takes off, climbs, then makes a low, fast pass along a line through the player (shown on the ground first),
        // raking thorns into the sand behind it. Twice in phase 3. Then it lands.
        private IEnumerator StrafeRun()
        {
            Play("Takeoff");
            yield return Until("launch", 0, () => Track(200f));
            SetAirborne(true);
            Sfx.PlayAt("chain_swish", transform.position, 1f, 0.35f, 70f);
            float high = GroundBelow(transform.position).y + 6.5f, speed = 2f, since = Time.time;
            bool flapping = false;
            while (transform.position.y < high - 0.4f && Time.time - since < 3f)
            {
                if (!flapping && ClipTime >= Table.Length("Takeoff") - 0.2f)
                {
                    Play("Flap", 0.25f);
                    flapping = true;
                }
                Vector3 away = Target != null ? transform.position + (transform.position - Target.position) : transform.position + transform.forward;
                speed = Fly(away, 4f, 3f, 60f, climbSpeed * Tempo * BeatLift(), speed);
                yield return null;
            }
            int passes = DuelPhase >= 3 ? 2 : 1;
            for (int pass = 0; pass < passes && Target != null; pass++)
            {
                // Line up: turn to face along the pass and show where it will rake.
                Vector3 p = BossFx.PlayerFeet;
                Vector3 along = p - transform.position;
                along.y = 0f;
                along.Normalize();
                Vector3 end = ClampToArena(p + along * 12f, 2f);
                LineRenderer line = Temp(new GameObject("Strafe Line").AddComponent<LineRenderer>());
                line.sharedMaterial = neonLine != null ? StormFx.Tint(neonLine, Neon) : markerMaterial;
                // A line of live current along the sand (12-07: it crackles like an arc instead of standing as a beam).
                Vector3 lineFrom = GroundBelow(transform.position) + Vector3.up * 0.15f, lineTo = end + Vector3.up * 0.15f;
                var strafePath = new Vector3[Mathf.Clamp(Mathf.CeilToInt(Vector3.Distance(lineFrom, lineTo) / 1.2f), 3, 24) + 1];
                for (int k = 0; k < strafePath.Length; k++) strafePath[k] = Vector3.Lerp(lineFrom, lineTo, k / (float)(strafePath.Length - 1));
                float nextCrackle = 0f;
                StormFx.Crackle(line, strafePath, 0.45f, true);
                line.widthMultiplier = 0.5f;
                line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                Play("Hover", 0.25f);
                Sfx.PlayAt("magic_charge", transform.position, 1f, 0.7f, 80f);
                yield return Seconds(0.6f / Tempo, () =>
                {
                    speed = Fly(transform.position + along, 0f, 10f, 200f, (high - transform.position.y) * 1.5f * BeatLift(), speed);
                    if (Time.time >= nextCrackle)
                    {
                        nextCrackle = Time.time + Random.Range(0.03f, 0.055f);
                        StormFx.Crackle(line, strafePath, 0.45f, true);
                        line.widthMultiplier = Random.Range(0.22f, 0.6f);
                    }
                });
                Play("Strafe", 0.1f);
                Sfx.PlayAt("kong_roar", transform.position, 0.8f, 1.3f, 80f);
                Vector3 from = transform.position;
                Vector3 to = end + Vector3.up * 2.2f;
                float length = Vector3.Distance(from, to), travelled = 0f, nextThorn = 2f, pace = 10f;
                bool hit = false;
                while (travelled < length)
                {
                    // Both thrusters at full: a faster pass than its wings alone could make (12-07).
                    pace = Mathf.Min(30f * Tempo, pace + 60f * Time.deltaTime);
                    Thrust(1f, 1f);
                    travelled = Mathf.Min(length, travelled + pace * Time.deltaTime);
                    transform.position = Vector3.Lerp(from, to, travelled / length);
                    Lean(0f, -3f);
                    if (!hit && Strike(transform.position + Vector3.down * 0.6f, 2.6f, strafeDamage, 5f)) hit = true;
                    if (travelled >= nextThorn)
                    {
                        nextThorn += 1.6f;
                        Vector3 g = GroundBelow(transform.position);
                        Keep(GroundThorn.Spawn(spikeMesh, thornMaterial, g + Vector3.up * 0.2f, (Vector3.down + Random.insideUnitSphere * 0.5f).normalized,
                            DuelPhase >= 3 ? 8f : 6f, 8f, gameObject, 1.3f));
                    }
                    yield return null;
                }
                if (line != null) Destroy(line.gameObject);
                if (pass + 1 < passes)
                {
                    // Bank round and climb back for the next pass.
                    Play("Flap", 0.25f);
                    float t = 0f;
                    while (t < 1.2f)
                    {
                        t += Time.deltaTime;
                        Vector3 round = Target != null ? Target.position + Vector3.Cross(Vector3.up, along) * 10f : Home;
                        speed = Fly(round, flySpeed * Tempo, 10f, 160f, (high - transform.position.y) * 2f * BeatLift(), speed);
                        yield return null;
                    }
                }
            }
            yield return Landing();
        }

        // ---------- Tail Spear (12-06) ----------

        // Faces you, swings round to put its back to you (the clip spins it), coils the tail up over its hips like a
        // scorpion and spears it straight out: long and narrow, so step aside. The tail sticks a beat (an opening); from
        // phase 2 a hedge grows along the spear's line.
        private IEnumerator TailSpear()
        {
            LookDuringMove(false);
            Play("TailSpear");
            yield return Until("turn", 0, () => Track(220f));
            Sfx.PlayAt("chain_swish", transform.position, 0.9f, 0.6f, 40f);
            float hit = Moment("hit");
            yield return UntilTime(hit - 0.05f, () => Track(25f));
            Sfx.PlayAt("crab_snip", transform.position, 1f, 0.4f, 50f);
            Vector3 dir = transform.forward;
            for (float d = 1.5f; d <= 10f; d += 1.1f)
                if (Strike(transform.position + dir * d + Vector3.up * 1.3f, 1.05f, spearDamage, 5f)) break;
            Vector3 tip = GroundBelow(transform.position + dir * 10f);
            ParticleBurst.Spawn(ParticleBurst.Kind.Sand, tip + Vector3.up * 0.3f, Vector3.up, 20, 1.2f, 5f, 70f);
            ParticleBurst.Spawn(ParticleBurst.Kind.Sparks, tip + Vector3.up * 0.5f, -dir, 12, 1f, 6f, 60f, Neon);
            Keep(GroundThorn.Spawn(spikeMesh, thornMaterial, tip + Vector3.up * 0.3f, (Vector3.down + dir * 0.3f).normalized, 6f, 10f, gameObject, 2f));
            if (DuelPhase >= 2)
                Keep(BriarHedge.Spawn(spikeMesh, thornMaterial, neonLine, Neon, GroundBelow(transform.position + dir * 6.5f), dir, 6f, 9f, wallDamage, 50f, gameObject));
            DamageTakenMultiplier = 1.3f;
            yield return Until("free");
            DamageTakenMultiplier = 1f;
            yield return Finish();
        }

        // ---------- Flight ----------

        /// <summary>
        /// How hard the wings are lifting right now, as a multiple of a steady climb: up to about 2 through a
        /// downstroke (shaped like the beat), about 0.4 on the folded upstroke, 1 when gliding, and 0 before the
        /// first beat of a takeoff. Read from the playing clip's "downstroke" and "upstroke" moments.
        /// </summary>
        private float BeatLift()
        {
            float[] downs = Table.Times(Playing, "downstroke"), ups = Table.Times(Playing, "upstroke");
            if (downs.Length == 0 || ups.Length == 0) return 1f;
            float t = ClipTime;
            if (Playing == "Flap" || Playing == "Hover") t %= Table.Length(Playing);
            float down = -1f, up = -1f, nextUp = -1f;
            foreach (float d in downs) if (d <= t) down = d;
            foreach (float u in ups)
            {
                if (u <= t) up = u;
                else if (nextUp < 0f && u > down) nextUp = u;
            }
            if (down < 0f) return 0f;
            if (up > down) return 0.4f;
            float length = (nextUp > 0f ? nextUp : down + 0.45f) - down;
            return 0.4f + 1.6f * Mathf.Sin(Mathf.PI * Mathf.Clamp01((t - down) / length));
        }

        /// <summary>Banks into a turn (degrees a second of yaw) and pitches with a climb (metres a second), about the body's middle.</summary>
        private void Lean(float yawRate, float climb)
        {
            float k = 1f - Mathf.Exp(-4f * Time.deltaTime);
            roll = Mathf.Lerp(roll, Mathf.Clamp(-yawRate * 0.32f, -maxBank, maxBank), k);
            pitch = Mathf.Lerp(pitch, Mathf.Clamp(-climb * 2.2f, -16f, 14f), k);
            ApplyLean();
        }

        private void Level()
        {
            roll = pitch = 0f;
            ApplyLean();
        }

        private void ApplyLean()
        {
            if (visual == null) return;
            Quaternion lean = Quaternion.Euler(pitch, 0f, roll);
            visual.localRotation = lean;
            visual.localPosition = bodyCentre - lean * bodyCentre;
        }

        /// <summary>
        /// One frame of flight towards a point: turns (at most <paramref name="turnRate"/> degrees a second) to head
        /// for it, flies the way it is heading at up to <paramref name="speed"/> (gaining at most
        /// <paramref name="accel"/>), climbs or sinks at <paramref name="climb"/> and banks and pitches to suit.
        /// Returns its new horizontal speed.
        /// </summary>
        private float Fly(Vector3 toward, float speed, float accel, float turnRate, float climb, float currentSpeed)
        {
            Vector3 to = toward - transform.position;
            to.y = 0f;
            // The wing thrusters (12-07) turn it harder and get it up to speed faster than wings alone.
            turnRate *= ThrusterTurn;
            accel *= ThrusterAccel;
            float before = transform.eulerAngles.y;
            if (to.sqrMagnitude > 0.25f)
                transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(to), turnRate * Time.deltaTime);
            float yawRate = Mathf.DeltaAngle(before, transform.eulerAngles.y) / Mathf.Max(Time.deltaTime, 1e-4f);
            float want = Mathf.Min(speed, to.magnitude * 1.2f);
            // The outer wing's thruster fires to swing it round a turn (yawing right, the left one); both fire to speed up.
            float turning = Mathf.Clamp01((Mathf.Abs(yawRate) - 8f) / 80f);
            if (yawRate > 0f) Thrust(turning, 0f);
            else Thrust(0f, turning);
            if (want > currentSpeed + 0.5f) Thrust(0.6f, 0.6f);
            currentSpeed = Mathf.MoveTowards(currentSpeed, want, accel * Time.deltaTime);
            Vector3 step = transform.forward * (currentSpeed * Time.deltaTime) + Vector3.up * (climb * Time.deltaTime);
            Vector3 next = transform.position + step;
            Vector3 fromHome = next - Home;
            fromHome.y = 0f;
            if (fromHome.magnitude > ArenaRadius) next -= fromHome.normalized * (fromHome.magnitude - ArenaRadius);
            transform.position = next;
            Lean(yawRate + jukeBank, climb);
            return currentSpeed;
        }

        /// <summary>Lost its prey in the air: flares, beats twice to brake and lands just ahead, then folds its wings.</summary>
        private IEnumerator Landing()
        {
            Play("Land", 0.25f);
            Vector3 from = transform.position;
            Vector3 ground = ClampToArena(from + transform.forward * 5f, 2f);
            float touch = Moment("touchdown");
            yield return UntilTime(touch, () =>
            {
                float u = Mathf.Clamp01(ClipTime / touch);
                float eased = 1f - (1f - u) * (1f - u); // fast at first, slowing as the flare bites
                float before = transform.position.y;
                transform.position = Vector3.Lerp(from, ground, eased);
                Lean(0f, (transform.position.y - before) / Mathf.Max(Time.deltaTime, 1e-4f) * 0.4f);
            });
            Level();
            SetAirborne(false);
            Sfx.PlayAt("laser_slam", transform.position, 0.5f, 0.5f, 50f); // the thump of a heavy landing
            yield return Finish();
        }

        // ---------- Spinning dive ----------

        private IEnumerator SpinDive()
        {
            Play("Hop");
            yield return Until("launch", 0, () => Track(220f));
            SetAirborne(true);
            Sfx.PlayAt("chain_swish", transform.position, 1f, 0.4f, 50f);
            Vector3 start = transform.position;
            Vector3 apex = start + Vector3.up * 5.5f - transform.forward * 1.5f;
            // The spring and one full downstroke carry it up; then it hovers, rising a little on each beat, and slows to a
            // hang at the top rather than stopping dead.
            void Rise(float most)
            {
                Vector3 p = transform.position;
                // A leap this high starts at about 10 m/s; the wings add to it on the downstroke, less on the upstroke.
                float climb = Mathf.Clamp((apex.y - p.y) * 3f, -1f, most) * (0.6f + 0.4f * BeatLift());
                Vector3 flat = Vector3.MoveTowards(new Vector3(p.x, 0f, p.z), new Vector3(apex.x, 0f, apex.z), 3f * Time.deltaTime);
                transform.position = new Vector3(flat.x, p.y + climb * Time.deltaTime, flat.z);
                Lean(0f, climb);
                Track(300f);
            }
            yield return UntilTime(Table.Length("Hop") - 0.08f, () => Rise(7f));
            Play("Hover", 0.15f);
            yield return Seconds(0.45f / Tempo, () => Rise(5f));
            // Hang: it locks on, then commits.
            Vector3 target = BossFx.PlayerFeet;
            GroundMarker marker = Marker(GroundBelow(target), 2.6f);
            yield return Seconds(0.4f / Tempo, () =>
            {
                Rise(3f);
                target = BossFx.PlayerFeet;
                marker.MoveTo(GroundBelow(target));
                marker.Progress += Time.deltaTime * 2f;
            });
            if (Target == null)
            {
                Destroy(marker.gameObject);
                yield return Landing();
                yield break;
            }
            Level(); // the corkscrew spins the body itself
            Vector3 flat = target - transform.position;
            flat.y = 0f;
            Vector3 end = ClampToArena(target + flat.normalized * 3f, 2f);
            Play("SpinDive", 0.08f);
            Sfx.PlayAt("chain_swish", transform.position, 1f, 0.3f, 60f);
            Vector3 from = transform.position;
            float length = Vector3.Distance(from, end), travelled = 0f, nextThorn = 1.5f, speed = 9f;
            bool hit = false;
            while (travelled < length)
            {
                speed = Mathf.Min(25f * Tempo, speed + 60f * Time.deltaTime); // it gathers speed into the dive
                travelled = Mathf.Min(length, travelled + speed * Time.deltaTime);
                transform.position = Vector3.Lerp(from, end, travelled / length);
                if (!hit && Strike(transform.position + Vector3.up * 2.4f, 2.8f, diveDamage, 5f)) hit = true;
                if (travelled >= nextThorn && transform.position.y - GroundBelow(transform.position).y < 3.5f)
                {
                    nextThorn += 1.8f;
                    Vector3 g = GroundBelow(transform.position);
                    Keep(GroundThorn.Spawn(spikeMesh, thornMaterial, g + Vector3.up * 0.2f, (Vector3.down + Random.insideUnitSphere * 0.4f).normalized,
                        DuelPhase >= 3 ? 5f : 3.5f, 8f, gameObject, 1.4f));
                }
                yield return null;
            }
            SetAirborne(false);
            Sfx.PlayAt("car_crash", transform.position, 0.8f, 0.7f, 60f);
            if (!hit) Strike(transform.position + Vector3.up, 3.5f, diveDamage * 0.7f, 5f);
            DamageTakenMultiplier = 1.35f;
            Play("SpinRecover", 0.1f);
            yield return Finish();
        }

        // ---------- Spike dive bomb ----------

        private IEnumerator DiveBomb()
        {
            Play("Takeoff");
            yield return Until("launch", 0, () => Track(200f));
            SetAirborne(true);
            Sfx.PlayAt("chain_swish", transform.position, 1f, 0.35f, 70f);
            float high = GroundBelow(transform.position).y + diveBombHeight;
            float speed = 2f, since = Time.time;
            bool flapping = false;
            // The climb: two takeoff beats, then steady flapping, each downstroke lifting it, while it circles out over
            // the arena towards the player, banking as it turns.
            while (transform.position.y < high - 0.4f && Time.time - since < 6f)
            {
                if (!flapping && ClipTime >= Table.Length("Takeoff") - 0.2f)
                {
                    Play("Flap", 0.25f);
                    flapping = true;
                }
                float left = high - transform.position.y;
                float climb = climbSpeed * Tempo * BeatLift() * Mathf.Clamp(left / 3f, 0.3f, 1f);
                Vector3 aim = Target != null ? Target.position + Target.right * 8f : Home;
                speed = Fly(aim, 5f, 3f, 50f, climb, speed);
                yield return null;
            }
            GroundMarker marker = Marker(GroundBelow(BossFx.PlayerFeet), 4.8f, true);
            float hunt = 2.4f / Tempo;
            float t = 0f, held = 0f;
            string flight = Playing;
            // Its shadow hunts the player, lagging a little: keep moving. It flaps to catch up, glides once it's up to
            // speed, and hovers when it's over you.
            yield return Seconds(hunt, () =>
            {
                t += Time.deltaTime;
                held += Time.deltaTime;
                Vector3 over = Target != null ? Target.position : transform.position + transform.forward;
                float gap = Vector3.Distance(new Vector3(over.x, 0f, over.z), new Vector3(transform.position.x, 0f, transform.position.z));
                string want = gap < 3f && speed < 3f ? "Hover" : speed < flySpeed * Tempo * 0.8f || transform.position.y < high - 1f ? "Flap" : "Glide";
                if (want != flight && held > 1.1f)
                {
                    Play(want, 0.3f);
                    flight = want;
                    held = 0f;
                }
                float climb = (high - transform.position.y) * 1.5f;
                climb = flight == "Glide" ? climb - 0.5f : (climb + 0.3f) * BeatLift();
                speed = Fly(over, flySpeed * Tempo, 7f, 110f, climb, speed);
                marker.MoveTo(GroundBelow(transform.position));
                marker.Progress = t / hunt * 0.8f;
            });
            if (Target == null)
            {
                Destroy(marker.gameObject);
                yield return Landing();
                yield break;
            }
            // Over its prey it stops and hangs on beating wings (a hover), then folds them and drops.
            Play("Hover", 0.25f);
            Sfx.PlayAt("magic_charge", transform.position, 1f, 0.5f, 80f);
            yield return Seconds(0.55f / Tempo, () =>
            {
                speed = Fly(transform.position + transform.forward, 0f, 12f, 0f, (high - transform.position.y) * 1.5f * BeatLift(), speed);
                marker.Progress = Mathf.Min(1f, marker.Progress + Time.deltaTime * 0.5f);
            });
            Play("Plunge", 0.08f);
            Level();
            Vector3 ground = GroundBelow(transform.position);
            float fall = 4f;
            // The stoop: it falls faster and faster as the wings fold (not a constant slide).
            while (transform.position.y > ground.y + 0.05f)
            {
                fall = Mathf.Min(36f, fall + 55f * Time.deltaTime);
                transform.position = Vector3.MoveTowards(transform.position, ground, fall * Time.deltaTime);
                yield return null;
            }
            SetAirborne(false);
            Sfx.PlayAt("car_explode", ground, 1f, 0.6f, 80f);
            Strike(ground + Vector3.up, 4.8f, bombDamage, 6f);
            Keep(SpikeRing.Spawn(spikeMesh, thornMaterial, ground, 3f, 15f, 11f, spikeDamage, gameObject));
            for (int i = 0; i < 10; i++)
            {
                float a = i * Mathf.PI * 0.2f;
                var d = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                Keep(GroundThorn.Spawn(spikeMesh, thornMaterial, ground + d * 2.2f + Vector3.up * 0.4f, (-Vector3.up - d * 0.5f).normalized, 4f, 10f,
                    gameObject, 2.2f));
            }
            DamageTakenMultiplier = 1.4f;
            Play("Impact", 0.05f);
            yield return Seconds(0.65f / Tempo);
            Keep(SpikeRing.Spawn(spikeMesh, thornMaterial, ground, 3f, 15f, 11f, spikeDamage, gameObject));
            yield return Finish();
        }
    }
}
