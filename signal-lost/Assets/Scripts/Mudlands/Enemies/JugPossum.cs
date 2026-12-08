using System.Collections.Generic;
using SignalLost.Audio;
using SignalLost.Combat;
using SignalLost.Effects;
using SignalLost.Enemies.Desert;
using SignalLost.Inventory;
using UnityEngine;
using Random = UnityEngine.Random;

namespace SignalLost.Mudlands
{
    /// <summary>
    /// Ranged enemy that uses buildings: an alien possum (slate-blue fur, two tails) in a straw hat, sitting on porches
    /// and roofs, swigging from a dented fuel canister off the crashed ship, then leaning back and lobbing flaming
    /// canisters in an arc (12 and a short fire) at where you are
    /// going. It ducks behind the roof ridge while you aim a charged bolt at it. A good hit makes it play dead: it
    /// keels over (off the roof, if it is on one) and lies still with its tongue out for 2.5 s, taking extra damage,
    /// then scurries off. On the ground it keeps its distance. Cars: it plays dead and is too flat to hit.
    /// Readability (11-20): the canister's fuse flares (a bright light) while it winds up, the thrown canister leaves a
    /// fire trail and a lingering smoke line back to the thrower, and <see cref="CritterOverlay"/> marks every possum
    /// that is after you (an edge arrow when it's off-screen), bright and pulsing while it winds up.
    /// 45 HP.
    /// </summary>
    public sealed class JugPossum : MudCritter
    {
        public static readonly CritterSpec Defaults = new CritterSpec("Jug Possum", 45f, 0.35f, 0.9f, 3.2f, 22f,
            (ScrapType.Wiring, 1, 2), (ScrapType.CircuitBoards, 0, 1));

        private enum State { Idle, Aim, Throw, Duck, PlayDead, Scurry, Stunned }

        // Alien colours: slate-blue fur, a pale lavender face, and a lime nose, paws and tails.
        private static readonly Color Fur = new Color(0.45f, 0.53f, 0.72f), Face = new Color(0.9f, 0.88f, 0.98f),
            Nose = new Color(0.62f, 0.9f, 0.38f), Straw = new Color(0.86f, 0.74f, 0.4f);

        [Tooltip("Sits where it was placed (a roof or porch) instead of walking the NavMesh, until knocked off.")]
        [SerializeField] private bool perch;

        private State state = State.Idle;
        private Vector3 placed;
        private float stateTime, nextThrow, deadFor;
        private bool perched, bonusHit;
        private Transform torso, armR, jug, tail, tongue, hat, fuse;
        private Light fuseLight;
        private float nextFuseSpark;

        private static readonly List<JugPossum> Active = new List<JugPossum>();
        /// <summary>Every possum in the scene (for the on-screen markers).</summary>
        public static IReadOnlyList<JugPossum> All => Active;
        /// <summary>Alive, has spotted you and is in the fight (not hiding, faking or fleeing).</summary>
        public bool Hunting => !IsDead && Spotted && TargetAlive && !ReturningHome && state != State.PlayDead && state != State.Scurry;
        /// <summary>Winding up or letting go of a throw right now.</summary>
        public bool WindingUp => !IsDead && (state == State.Aim || state == State.Throw);
        /// <summary>Where its marker floats.</summary>
        public Vector3 MarkerPoint => transform.position + Vector3.up * (emoteHeight + 0.35f);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetActive() => Active.Clear();

        protected override void OnEnable()
        {
            base.OnEnable();
            Active.Add(this);
        }

        protected override void OnDisable()
        {
            base.OnDisable();
            Active.Remove(this);
        }
        private static readonly FireStyle JugFire = new FireStyle { damage = 5f, duration = 2.5f, tint = new Color(1f, 0.85f, 0.5f) };

        protected override void BuildModel(Transform visual)
        {
            torso = MudArt.Pivot(visual, "Torso", new Vector3(0f, 0.35f, 0f));
            MudArt.Part(torso, "Body", Vector3.zero, Quaternion.identity, "possum_body", k =>
            {
                k.Ball(new Vector3(0f, 0.05f, 0f), new Vector3(0.28f, 0.3f, 0.3f), Quaternion.identity, Fur, 1);
                k.Ball(new Vector3(0f, 0.02f, 0.12f), new Vector3(0.2f, 0.22f, 0.18f), Quaternion.identity, Face, 1);
                foreach (float x in new[] { -0.15f, 0.15f })
                    k.Ball(new Vector3(x, -0.3f, 0.08f), new Vector3(0.09f, 0.06f, 0.14f), Quaternion.identity, Nose, 0);
            });
            Head = MudArt.Pivot(torso, "Head", new Vector3(0f, 0.38f, 0.05f));
            MudArt.Part(Head, "Face", Vector3.zero, Quaternion.identity, "possum_head", k =>
            {
                k.Ball(Vector3.zero, new Vector3(0.2f, 0.18f, 0.2f), Quaternion.identity, Face, 1);
                k.Cone(new Vector3(0f, -0.03f, 0.12f), Quaternion.Euler(90f, 0f, 0f), 0.1f, 0.2f, 6, Face);
                k.Ball(new Vector3(0f, -0.03f, 0.33f), 0.035f, Nose, 0);
                k.Ball(new Vector3(-0.15f, 0.13f, -0.02f), new Vector3(0.08f, 0.1f, 0.03f), Quaternion.identity, MudPalette.Black, 0);
                k.Ball(new Vector3(0.15f, 0.13f, -0.02f), new Vector3(0.08f, 0.1f, 0.03f), Quaternion.identity, MudPalette.Black, 0);
            });
            // Dark faceted beads set half into the head, above the muzzle (12-06).
            (Transform l, Transform r) = MudArt.BeadEyes(Head, new Vector3(0f, 0.067f, 0.16f), 0.077f, new Vector3(0.03f, 0.027f, 0.022f), MudPalette.Black, "possum_bead");
            EyeL = l;
            EyeR = r;
            tongue = MudArt.Part(Head, "Tongue", new Vector3(0.02f, -0.08f, 0.3f), Quaternion.Euler(50f, 0f, 0f), "possum_tongue",
                k => k.Box(new Vector3(0f, 0f, 0.04f), new Vector3(0.04f, 0.01f, 0.09f), Quaternion.identity, Nose));
            tongue.gameObject.SetActive(false);
            hat = MudArt.Part(Head, "Straw Hat", new Vector3(0f, 0.15f, 0f), Quaternion.Euler(-8f, 0f, 6f), "possum_hat", k =>
            {
                k.Prism(Vector3.zero, Quaternion.identity, 0.32f, 0.3f, 0.03f, 10, Straw);
                k.Prism(new Vector3(0f, 0.03f, 0f), Quaternion.identity, 0.16f, 0.13f, 0.14f, 10, Straw);
                k.Prism(new Vector3(0f, 0.04f, 0f), Quaternion.identity, 0.165f, 0.165f, 0.04f, 10, new Color(0.6f, 0.15f, 0.12f));
            });
            armR = MudArt.Pivot(torso, "Arm R", new Vector3(0.24f, 0.15f, 0.05f));
            MudArt.Part(armR, "Arm", Vector3.zero, Quaternion.identity, "possum_arm", k => k.Rod(Vector3.zero, new Vector3(0f, -0.25f, 0.05f), 0.05f, 5, Fur));
            jug = MudArt.Part(armR, "Jug", new Vector3(0f, -0.32f, 0.08f), Quaternion.identity, "fuel_canister", JugMesh);
            MudArt.Part(torso, "Arm L", new Vector3(-0.24f, 0.1f, 0.05f), Quaternion.Euler(-30f, 0f, -20f), "possum_arm", k => k.Rod(Vector3.zero, new Vector3(0f, -0.25f, 0.05f), 0.05f, 5, Fur));
            tail = MudArt.Part(visual, "Tail", new Vector3(0f, 0.15f, -0.25f), Quaternion.identity, "possum_tail",
                k =>
                {
                    // Two tails, curling out to either side.
                    k.Tube(new[] { Vector3.zero, new Vector3(0.03f, -0.05f, -0.25f), new Vector3(0.12f, 0.05f, -0.45f), new Vector3(0.2f, 0.2f, -0.5f) }, 0.03f, 5, Nose);
                    k.Tube(new[] { Vector3.zero, new Vector3(-0.03f, -0.04f, -0.22f), new Vector3(-0.11f, 0.08f, -0.38f), new Vector3(-0.17f, 0.24f, -0.4f) }, 0.028f, 5, Nose);
                });
        }

        /// <summary>A dented fuel canister from the ship's wreck: hull-white with the orange stripe, a nozzle, a carry
        /// handle and "XXX" scratched on. Same size as the old moonshine jug.</summary>
        public static void JugMesh(MeshKit k)
        {
            k.Lathe(Vector3.zero, Quaternion.identity, new[]
            {
                new Vector2(0.0001f, -0.1f), new Vector2(0.095f, -0.1f), new Vector2(0.1f, -0.08f), new Vector2(0.1f, 0.08f),
                new Vector2(0.06f, 0.12f), new Vector2(0.0001f, 0.12f)
            }, 9, MudPalette.Hull);
            k.Prism(new Vector3(0f, -0.04f, 0f), Quaternion.identity, 0.103f, 0.103f, 0.05f, 9, MudPalette.HullStripe);
            k.Rod(new Vector3(0.03f, 0.11f, 0f), new Vector3(0.04f, 0.17f, 0f), 0.022f, 6, MudPalette.HullDark); // the nozzle
            k.Tube(new[] { new Vector3(-0.06f, 0.1f, 0f), new Vector3(-0.05f, 0.16f, 0f), new Vector3(-0.01f, 0.16f, 0f), new Vector3(0f, 0.12f, 0f) }, 0.011f, 4, MudPalette.HullDark);
            k.Ball(new Vector3(-0.07f, 0.03f, 0.06f), new Vector3(0.045f, 0.05f, 0.012f), Quaternion.Euler(0f, -50f, 0f), MudPalette.HullDark, 0); // a dent
            k.Box(new Vector3(0f, 0.035f, 0.1f), new Vector3(0.08f, 0.022f, 0.01f), MudPalette.Black);
        }

        /// <summary>
        /// The top of anything solid over <paramref name="at"/> (up to 4 m), so a perch inside a rock becomes the rock's
        /// top. Its own colliders, triggers, the terrain and other creatures don't count.
        /// </summary>
        public Vector3 OnTop(Vector3 at)
        {
            float top = at.y;
            foreach (RaycastHit hit in Physics.RaycastAll(at + Vector3.up * 4f, Vector3.down, 4f, ~0, QueryTriggerInteraction.Ignore))
            {
                if (hit.collider is TerrainCollider || hit.collider.transform.IsChildOf(transform)) continue;
                if (hit.collider.GetComponentInParent<MudCritter>() != null || hit.collider.GetComponentInParent<CharacterController>() != null) continue;
                if (hit.point.y > top) top = hit.point.y;
            }
            return new Vector3(at.x, top + (top > at.y ? 0.02f : 0f), at.z);
        }

        /// <summary>Set by the level builder for possums on roofs and porches.</summary>
        public void SetPerch(bool on) => perch = on;

        protected override void Awake()
        {
            base.Awake();
            placed = transform.position;
        }

        protected override void OnCritterStarted()
        {
            if (perch)
            {
                // Sit on top of whatever it was placed in or under (Adam, 12-07: the bank-top possums were placed at
                // ground height and came out inside boulders).
                placed = OnTop(placed);
                if (Agent != null) Agent.enabled = false; // Start() snapped it to the NavMesh; put it back on its perch
                transform.position = placed;
                Home = placed;
                Territory.SetHome(placed);
            }
            perched = perch || !AgentReady;
            Enter(State.Idle);
            nextThrow = Time.time + Random.Range(0.5f, 1.5f);
            if (jug != null)
            {
                fuse = MudArt.Part(jug, "Fuse Flame", new Vector3(0.04f, 0.2f, 0f), Quaternion.identity, "possum_fuse", FuseMesh);
                fuseLight = fuse.gameObject.AddComponent<Light>();
                fuseLight.type = LightType.Point;
                fuseLight.color = new Color(1f, 0.55f, 0.15f);
                fuseLight.range = 7f;
                fuseLight.shadows = LightShadows.None;
                fuse.gameObject.SetActive(false);
            }
            CritterOverlay.Ensure();
        }

        // A lit rag in the canister's nozzle: a hot core in an orange flame.
        private static void FuseMesh(MeshKit k)
        {
            k.Ball(Vector3.zero, new Vector3(0.06f, 0.09f, 0.06f), Quaternion.identity, new Color(1f, 0.5f, 0.12f), 1, 4f);
            k.Ball(new Vector3(0f, 0.02f, 0f), 0.035f, new Color(1f, 0.95f, 0.65f), 0, 6f);
        }

        private void Enter(State next)
        {
            state = next;
            stateTime = 0f;
            tongue.gameObject.SetActive(next == State.PlayDead);
            SetColliders(next != State.Duck);
        }

        // ---------- Brain ----------

        protected override void Think(float dt)
        {
            stateTime += dt;
            bool aimedAt = TargetLaser != null && TargetLaser.IsCharging && TargetView != null &&
                           Vector3.Dot(TargetView.forward, (transform.position + Vector3.up * 0.5f - TargetView.position).normalized) > 0.97f &&
                           PlayerDistance < 35f;
            switch (state)
            {
                case State.Idle:
                    Halt();
                    if (IdleEmoteDue()) Say("*hic*", new Color(1f, 0.8f, 0.5f), 1f, 2.5f);
                    if (!Notices()) break;
                    TurnToward(PlayerPosition, 360f * dt);
                    if (aimedAt && Random.value < 0.7f) { Duck(); break; }
                    if (!perched) KeepDistance();
                    if (Time.time >= nextThrow && CanSee(28f)) Enter(State.Aim);
                    break;
                case State.Aim:
                    Halt();
                    TurnToward(PlayerPosition, 360f * dt);
                    if (aimedAt && stateTime < 0.4f) { Duck(); break; }
                    if (stateTime >= 0.7f) Throw();
                    break;
                case State.Throw:
                    if (stateTime >= 0.35f) { Enter(State.Idle); nextThrow = Time.time + Random.Range(2.2f, 3.4f); }
                    break;
                case State.Duck:
                    if (!aimedAt && stateTime > 0.5f)
                    {
                        Enter(State.Idle);
                        Say("heh", new Color(1f, 0.85f, 0.6f), 0.8f, 2.5f);
                        nextThrow = Mathf.Min(nextThrow, Time.time + 0.3f); // pops up and throws straight away
                    }
                    break;
                case State.PlayDead:
                    Halt();
                    if (stateTime >= deadFor)
                    {
                        Enter(State.Scurry);
                        Say("!", new Color(1f, 0.85f, 0.3f));
                    }
                    break;
                case State.Scurry:
                    KeepDistance(6f);
                    if (stateTime > 1.2f) Enter(State.Idle);
                    break;
            }
            if (state == State.Idle || state == State.Aim) WatchPlayer(70f);
        }

        private void KeepDistance(float speed = 3.2f)
        {
            if (!AgentReady || Target == null) return;
            float distance = PlayerDistance;
            if (distance > 9f && distance < 18f) { Halt(); return; }
            Vector3 away = transform.position - PlayerPosition;
            away.y = 0f;
            Vector3 goal = distance <= 9f ? transform.position + away.normalized * 4f : PlayerPosition + away.normalized * 13f;
            MoveTo(goal, speed);
        }

        private void Duck()
        {
            Enter(State.Duck);
            Say("!", new Color(1f, 0.9f, 0.4f), 0.6f);
        }

        private void Throw()
        {
            Enter(State.Throw);
            Squash(-0.25f);
            Vector3 from = jug.position + Vector3.up * 0.2f;
            Vector3 lead = Vector3.zero;
            if (TargetBody != null) lead = TargetBody.velocity * 0.6f;
            lead.y = 0f;
            Vector3 aim = PlayerPosition + lead + Random.insideUnitSphere.Flat() * 0.8f;
            float distance = Vector3.Distance(from, aim);
            var model = MudArt.Part(null, "Thrown Jug", Vector3.zero, Quaternion.identity, "fuel_canister", JugMesh);
            // Burning in flight: its fuse, a glow, a fire streak and a smoke line that hangs in the air for a couple of
            // seconds, pointing back at whoever threw it.
            MudArt.Part(model, "Fuse Flame", new Vector3(0.04f, 0.2f, 0f), Quaternion.identity, "possum_fuse", FuseMesh);
            var glow = model.gameObject.AddComponent<Light>();
            glow.type = LightType.Point;
            glow.color = new Color(1f, 0.55f, 0.15f);
            glow.range = 6f;
            glow.intensity = 3f;
            glow.shadows = LightShadows.None;
            Transform fireTrail = FireEffect.Trail(model, 0.07f, 140f).transform; // voxel fire, like every fire (12-06)
            Transform smokeTrail = SmokeTrail(model, new Color(0.35f, 0.33f, 0.3f, 0.55f));
            ParticleBurst.Spawn(ParticleBurst.Kind.Fireball, from, Vector3.up, 3, 0.2f, 0.5f);
            Say(Random.value < 0.5f ? "CATCH!" : "HUP!", new Color(1f, 0.7f, 0.3f), 0.8f, 3.2f);
            GameObject owner = gameObject;
            Lob.Throw(model, from, aim, Mathf.Clamp(distance / 14f, 0.7f, 1.4f), 2.5f + distance * 0.12f, at =>
            {
                LetTrailFade(fireTrail);
                LetTrailFade(smokeTrail);
                Sfx.PlayAt("bottle_smash", at, 0.8f, Random.Range(0.8f, 0.95f), 35f);
                ParticleBurst.Spawn(ParticleBurst.Kind.Fireball, at, Vector3.up, 18, 0.7f, 3f, 70f);
                foreach (Collider hit in Physics.OverlapSphere(at, 1.6f, ~0, QueryTriggerInteraction.Ignore))
                {
                    Health target = hit.GetComponentInParent<Health>();
                    if (target == null || target.IsDead || !SignalLost.Enemies.EnemyAllegiance.CanHurt(owner, target)) continue;
                    target.TakeDamage(12f, owner);
                    break;
                }
                FireZone.Spawn(JugFire, at, 1.4f, owner, null);
            }, 1.6f, new Color(1f, 0.55f, 0.15f, 0.5f), 1f);
            Sfx.PlayAt("chain_swish", from, 0.4f, 0.8f, 25f);
        }

        // Voxel smoke puffing off the flying canister (12-05: blocks, like all the game's smoke), left behind in the air.
        private static Transform SmokeTrail(Transform parent, Color colour)
        {
            var holder = new GameObject("Smoke Trail").transform;
            holder.SetParent(parent, false);
            var smoke = holder.gameObject.AddComponent<ParticleSystem>();
            smoke.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = smoke.main;
            main.loop = true;
            main.playOnAwake = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startLifetime = new ParticleSystem.MinMaxCurve(1f, 1.6f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.1f, 0.4f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.2f, 0.36f);
            main.startRotation = 0f;
            main.startColor = EffectMaterials.VoxelSmokeColour(colour);
            main.gravityModifier = -0.05f;
            main.maxParticles = 120;
            var emission = smoke.emission;
            emission.rateOverTime = 0f;
            emission.rateOverDistance = 4f;
            var shape = smoke.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.08f;
            var size = smoke.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, EffectMaterials.VoxelSmokeSize(1.6f));
            var age = smoke.colorOverLifetime;
            age.enabled = true;
            age.color = EffectMaterials.VoxelSmokeAge();
            EffectMaterials.MakeVoxelSmoke(holder.GetComponent<ParticleSystemRenderer>());
            smoke.Play();
            return holder;
        }

        // The canister is gone; its trails stay where they are and fade out (the smoke blocks shrink away).
        private static void LetTrailFade(Transform holder)
        {
            if (holder == null) return;
            holder.SetParent(null, true);
            var trail = holder.GetComponent<TrailRenderer>();
            if (trail != null) trail.emitting = false;
            var smoke = holder.GetComponent<ParticleSystem>();
            if (smoke != null) smoke.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            float linger = trail != null ? trail.time : smoke != null ? smoke.main.startLifetime.constantMax : 0f;
            Destroy(holder.gameObject, linger + 0.1f);
        }

        // ---------- Reactions ----------

        protected override void OnSpotted()
        {
            Say("!", new Color(1f, 0.85f, 0.3f));
            Squash(-0.3f);
        }

        protected override void OnHit(float amount, GameObject source, Vector3 away)
        {
            if (state == State.PlayDead && !bonusHit)
            {
                bonusHit = true;
                Health.TakeDamage(amount * 0.3f, source); // not as dead as it looks
                bonusHit = false;
                return;
            }
            if (amount >= 10f || Random.value < 0.3f) PlayDead(away);
        }

        private void PlayDead(Vector3 away)
        {
            deadFor = 2.5f;
            Enter(State.PlayDead);
            Say("x_x", new Color(0.85f, 0.85f, 0.85f), 1.3f, 3f);
            if (perched)
            {
                // Keels over off the roof.
                perched = false;
                Launch(away * 2.5f + Vector3.up * 2f, 200f);
            }
        }

        protected override void OnLanded()
        {
            perched = !AgentReady;
            if (!IsDead) { Enter(State.PlayDead); deadFor = 2f; }
        }

        protected override void OnAllyDied(MudCritter ally) => Say("*gulp*", new Color(0.8f, 0.9f, 1f), 1f, 2.5f);

        public override void OnCarApproaching(DrunkCar car, float secondsAway)
        {
            if (perched || state == State.PlayDead || secondsAway > 1.5f) return;
            deadFor = 2f;
            Enter(State.PlayDead);
            Say("*plays dead*", new Color(0.85f, 0.85f, 0.85f), 1.3f, 2.5f);
        }

        public override VehicleResponse OnVehicleHit(VehicleHit hit)
        {
            if (state == State.PlayDead) return VehicleResponse.Ignore; // too flat to hit
            return base.OnVehicleHit(hit);
        }

        // ---------- Animation ----------

        protected override void Animate(float dt)
        {
            if (IsStunned || Airborne) return;
            float t = Time.time;
            Quaternion body = Quaternion.identity, arm = Quaternion.Euler(-20f, 0f, 15f);
            float sink = 0f;
            switch (state)
            {
                case State.Idle:
                    body = Quaternion.Euler(0f, 0f, Mathf.Sin(t * 1.3f) * 8f); // a tipsy sway
                    float swig = Mathf.Repeat(t * 0.2f + Seed, 1f);
                    if (swig > 0.85f) arm = Quaternion.Euler(-150f, 0f, -20f);
                    break;
                case State.Aim:
                    float back = Mathf.SmoothStep(0f, 1f, stateTime / 0.6f);
                    body = Quaternion.Euler(-22f * back, 0f, 0f);
                    arm = Quaternion.Euler(Mathf.Lerp(-20f, -200f, back), 0f, 10f);
                    break;
                case State.Throw:
                    body = Quaternion.Euler(18f, 0f, 0f);
                    arm = Quaternion.Euler(-60f, 0f, 10f);
                    break;
                case State.Duck:
                    sink = -0.55f;
                    body = Quaternion.Euler(30f, 0f, 0f);
                    break;
                case State.PlayDead:
                    body = Quaternion.Euler(0f, 0f, 85f);
                    arm = Quaternion.Euler(-90f + Mathf.Sin(t * 25f) * (stateTime > deadFor - 0.6f ? 15f : 0f), 0f, 0f);
                    break;
                case State.Scurry:
                    body = Quaternion.Euler(25f, 0f, Mathf.Sin(t * 30f) * 8f);
                    break;
            }
            torso.localRotation = Quaternion.Slerp(torso.localRotation, body, dt * 10f);
            armR.localRotation = Quaternion.Slerp(armR.localRotation, arm, dt * 14f);
            Visual.localPosition = Vector3.Lerp(Visual.localPosition, VisualRest + Vector3.up * sink, dt * 12f);
            jug.gameObject.SetActive(state != State.Throw);
            // The fuse is lit while it winds up: a flaring light over its head you can see across the swamp.
            bool lit = state == State.Aim;
            if (fuse != null && fuse.gameObject.activeSelf != lit) fuse.gameObject.SetActive(lit);
            if (lit && fuse != null)
            {
                float flicker = 1f + Mathf.Sin(t * 37f) * 0.15f + Mathf.Sin(t * 23f) * 0.1f;
                fuse.localScale = Vector3.one * flicker * Mathf.Lerp(0.6f, 1.3f, Mathf.Clamp01(stateTime / 0.5f));
                if (fuseLight != null) fuseLight.intensity = 4f * flicker;
                if (Time.time >= nextFuseSpark)
                {
                    nextFuseSpark = Time.time + 0.08f;
                    ParticleBurst.Spawn(ParticleBurst.Kind.Sparks, fuse.position, Vector3.up, 3, 0.05f, 1.5f, 60f, new Color(1f, 0.7f, 0.3f));
                }
            }
            if (tail != null) tail.localRotation = Quaternion.Euler(0f, Mathf.Sin(t * 2f) * 20f, 0f);
            if (hat != null) hat.localRotation = Quaternion.Euler(-8f, 0f, 6f + Mathf.Sin(t * 1.3f) * 5f);
        }

        protected override void DeathPose(float t)
        {
            // Plays dead one last time, for real: keels over, a leg twitches, then it sinks away.
            torso.localRotation = Quaternion.Euler(0f, 0f, 90f * Mathf.Clamp01(t / 0.3f));
            tongue.gameObject.SetActive(true);
            armR.localRotation = Quaternion.Euler(-90f + (t > 0.8f && t < 1.6f ? Mathf.Sin(t * 30f) * 20f : 0f), 0f, 0f);
            Visual.localPosition = VisualRest + Vector3.down * 0.5f * Mathf.Clamp01((t - 2f) / 1f);
        }
    }

    internal static class MudVectors
    {
        public static Vector3 Flat(this Vector3 v) => new Vector3(v.x, 0f, v.z);
    }
}
