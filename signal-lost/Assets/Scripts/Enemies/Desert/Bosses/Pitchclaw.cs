using System.Collections;
using System.Collections.Generic;
using SignalLost.Audio;
using SignalLost.Combat;
using SignalLost.Effects;
using SignalLost.Player;
using UnityEngine;

namespace SignalLost.Enemies.Desert
{
    /// <summary>
    /// Pitchclaw, the Oilstone Scorpion (the Buried Hull; docs/desert-bosses.md). Reworked 11-10 after Lawson's first
    /// look: armoured all over in rock with fuel flowing in the cracks, a ten-metre tail it uses like a third arm, real
    /// liquid fuel (<see cref="FuelDrop"/>, <see cref="FuelPool"/>) and a far bigger moveset.
    ///
    /// Phase 1 (Stone): the nearer claw snaps; the pincer combo (left, right, a held-back left, a scissor of both); the
    /// tail lash (low and wide round its side, jump it); the stab (cocks, holds, throws the stinger over its head and
    /// sticks); the fuel spew (a stream of fuel that splashes, runs down walls and pools).
    /// Phase 2 (Spark): the stinger barrage (three fast tracking stabs); the tail snare (flings the tail out ten
    /// metres to hook you; caught, you're held up and crushed by both claws, then flung); the spark scrape (lights any
    /// fuel near its claws); the burrow (it sinks into the sand, a trail of churning sand hunts you, and it erupts
    /// claws-first under the marked spot).
    /// Phase 3 (Cracked): the leaping crush (springs across the arena onto you, splashing fuel round where it lands)
    /// and the fuel rain (sprays fuel high into the air to rain down round it). The pincer combo ends in a stab.
    /// Phase 4 (Pyre): its fuel burns: the spew is a flamethrower, every pool it makes is on fire, standing close
    /// burns; the inferno spin (two turns with the tail out, flinging burning fuel).
    ///
    /// Weak spot: the fuel tank on its back (extra damage; a charged shot backfires it into a long stagger). Burning
    /// pools hurt it too when the player lit them.
    ///
    /// The storm forge (12-06, docs/desert-boss-rework.md; Lawson: "in all phases it makes use of it lighting
    /// capabilities", "give it more attacks with detailed interesting animations", "Neon lights and effects"): its cracks
    /// and conductor spines glow neon by phase (cyan, violet, magenta, then white-hot), arcs crackle between its claws,
    /// and lightning lights its oil from the first phase. New moves: the arc slam (a jumpable ring of lightning), the static
    /// lance (a bolt down a marked line), the conduit (current through every pool of oil nearby, then they all go up), the
    /// thunder charge (phase 2+, a charge leaving a crackling trail), the overcharge (phase 2+, the arena's hull plates
    /// shock) and the storm call (phase 3+, lightning on marked circles; lightning rods nearby draw it). The spark scrape
    /// works from phase 1. Its arena (<see cref="PitchclawArena"/>) floods, loses its derrick and storms as the phases go.
    /// </summary>
    public sealed class Pitchclaw : DuelBoss
    {
        [Header("Pitchclaw")]
        [Tooltip("The droplets (glossy black).")]
        [SerializeField] private Material oilMaterial;
        [Tooltip("The pools on the ground (the flowing-oil shader).")]
        [SerializeField] private Material poolMaterial;
        [SerializeField] private Material flameMaterial;
        [SerializeField] private Material sparkMaterial;
        [SerializeField] private Material rockMaterial;
        [Tooltip("The fuel tank's hitbox (a weak spot).")]
        [SerializeField] private Health tank;
        [SerializeField] private FireStyle fire = new FireStyle { damage = 9f, duration = 5f, smoke = 0.7f };
        [SerializeField, Min(0f)] private float snapDamage = 22f;
        [SerializeField, Min(0f)] private float comboDamage = 18f;
        [SerializeField, Min(0f)] private float scissorDamage = 30f;
        [SerializeField, Min(0f)] private float lashDamage = 24f;
        [SerializeField, Min(0f)] private float stabDamage = 28f;
        [SerializeField, Min(0f)] private float dropDamage = 4f;
        [SerializeField, Min(0f)] private float snareDamage = 8f;
        [SerializeField, Min(0f)] private float crushDamage = 12f;
        [SerializeField, Min(0f)] private float throwDamage = 14f;
        [SerializeField, Min(0f)] private float eruptDamage = 30f;
        [SerializeField, Min(0f)] private float leapDamage = 32f;
        [SerializeField, Min(0f)] private float spinDamage = 26f;
        [SerializeField, Min(0f)] private float auraTick = 5f;
        [Header("Storm forge (12-06)")]
        [Tooltip("The arcs and bolts (unlit; tinted per phase).")]
        [SerializeField] private Material arcMaterial;
        [SerializeField, Min(0f)] private float arcRingDamage = 20f;
        [SerializeField, Min(0f)] private float slamDamage = 26f;
        [SerializeField, Min(0f)] private float lanceDamage = 26f;
        [SerializeField, Min(0f)] private float conduitDamage = 9f;
        [SerializeField, Min(0f)] private float chargeDamage = 30f;
        [SerializeField, Min(0f)] private float trailDamage = 6f;
        [SerializeField, Min(0f)] private float stormDamage = 22f;
        [SerializeField, Min(0f)] private float overchargeDamage = 24f;
        [Tooltip("How far in front of it the stinger lands: it shuffles to put you there before it stabs.")]
        [SerializeField, Min(1f)] private float stabReach = 5.4f;

        private Material oilGlow;
        private readonly List<Material> neon = new List<Material>();
        private Light stingLight;
        private PitchclawArena arena;
        private float nextAura, nextArc;
        /// <summary>Burning fuel (drops, the stinger's fire, the aura): from phase 3. 12-06 evening, Lawson: it barely used fire;
        /// now the Napalm Mortar and the lit Spew burn from phase 1 and the stinger and tail from phase 2.</summary>
        private bool Burning => DuelPhase >= 3;
        private bool FieryTail => DuelPhase >= 2;

        /// <summary>The neon of each phase: electric cyan, violet, magenta, then white-hot.</summary>
        private static readonly Color[] PhaseColours =
        {
            new Color(0.2f, 0.95f, 1f), new Color(0.62f, 0.32f, 1f), new Color(1f, 0.25f, 0.85f), new Color(1f, 0.62f, 0.3f),
        };
        private Color Neon => PhaseColours[Mathf.Clamp(DuelPhase - 1, 0, PhaseColours.Length - 1)];
        /// <summary>The lightning itself: the phase colour, paled toward white in the last phase.</summary>
        private Color ArcColour => DuelPhase >= 4 ? new Color(0.85f, 0.92f, 1f) : Neon;

        protected override void OnBossStarted()
        {
            base.OnBossStarted();
            RelayPart(tank, 0);
            foreach (Renderer r in GetComponentsInChildren<Renderer>())
                foreach (Material m in r.materials)
                {
                    if (m.name.StartsWith("PitchclawOil")) oilGlow = m;
                    else if (m.name.StartsWith("PitchclawNeon")) neon.Add(m);
                }
            Transform sting = Bone("StingTip");
            if (sting != null)
            {
                stingLight = new GameObject("Stinger Glow").AddComponent<Light>();
                stingLight.transform.SetParent(sting, false);
                stingLight.type = LightType.Point;
                stingLight.range = 9f;
                stingLight.intensity = 2.5f;
                stingLight.shadows = LightShadows.None;
            }
            arena = PitchclawArena.Near(Home);
            Glow(1f);
        }

        /// <summary>A charged lightning rod discharged into it (<see cref="LightningRod"/>).</summary>
        public void RodStrike(float damage, GameObject source)
        {
            if (IsDead) return;
            MiniBossHud.Message("The rod's bolt hits Pitchclaw!", new Color(0.6f, 0.95f, 1f), 2f);
            Health.TakeDamage(damage, source);
            if (!IsDead) ForceStagger(2.5f);
        }

        protected override void DefineAttacks()
        {
            Attacks.Add(new Attack { Name = "Snap", Run = Snap, MaxRange = 7.5f, MaxAngle = 65f, Weight = 2.5f, Cooldown = 2f });
            Attacks.Add(new Attack { Name = "PincerCombo", Run = PincerCombo, MaxRange = 8f, MaxAngle = 55f, Weight = 3f, Cooldown = 5f });
            Attacks.Add(new Attack { Name = "TailLash", Run = TailLash, MaxRange = 11f, MinAngle = 60f, Weight = 5f, Cooldown = 4f });
            Attacks.Add(new Attack { Name = "Stab", Run = Stab, MinRange = 2f, MaxRange = 8f, MaxAngle = 70f, Weight = 2.5f, Cooldown = 4f });
            Attacks.Add(new Attack { Name = "Spew", Run = Spew, MinRange = 6f, MaxRange = 18f, MaxAngle = 50f, Weight = 2.5f, Cooldown = 8f });
            Attacks.Add(new Attack { Name = "StingerBarrage", Run = StingerBarrage, MinRange = 3f, MaxRange = 10f, MaxAngle = 70f, MinPhase = 2, Weight = 2.5f, Cooldown = 7f, HyperArmor = true });
            Attacks.Add(new Attack { Name = "TailSnare", Run = TailSnare, MinRange = 5f, MaxRange = 11f, MaxAngle = 35f, MinPhase = 2, Weight = 2.5f, Cooldown = 10f, HyperArmor = true });
            Attacks.Add(new Attack { Name = "Scrape", Run = Scrape, MaxRange = 11f, Weight = 3f, Cooldown = 7f, When = FuelNearby });
            Attacks.Add(new Attack { Name = "Burrow", Run = Burrow, MinRange = 7f, MinPhase = 2, Weight = 2f, Cooldown = 14f, HyperArmor = true });
            Attacks.Add(new Attack { Name = "LeapCrush", Run = LeapCrush, MinRange = 8f, MaxRange = 22f, MinPhase = 3, Weight = 2.5f, Cooldown = 9f, HyperArmor = true });
            Attacks.Add(new Attack { Name = "FuelRain", Run = FuelRain, MinPhase = 3, Weight = 2f, Cooldown = 12f });
            Attacks.Add(new Attack { Name = "NapalmMortar", Run = NapalmMortar, MinRange = 5f, MaxRange = 26f, Weight = 3f, Cooldown = 9f });
            Attacks.Add(new Attack { Name = "ArcSlam", Run = ArcSlam, MaxRange = 12f, Weight = 3f, Cooldown = 7f, HyperArmor = true });
            Attacks.Add(new Attack { Name = "StaticLance", Run = StaticLance, MinRange = 6f, MaxRange = 22f, MaxAngle = 70f, Weight = 3f, Cooldown = 6f });
            Attacks.Add(new Attack { Name = "Conduit", Run = Conduit, MaxRange = 20f, Weight = 3.5f, Cooldown = 10f, When = OilToConduct, HyperArmor = true });
            Attacks.Add(new Attack { Name = "ThunderCharge", Run = ThunderCharge, MinRange = 7f, MaxRange = 24f, MaxAngle = 80f, MinPhase = 2, Weight = 2.5f, Cooldown = 9f, HyperArmor = true });
            Attacks.Add(new Attack { Name = "Overcharge", Run = Overcharge, MinPhase = 2, Weight = 2f, Cooldown = 16f, When = () => arena != null });
            Attacks.Add(new Attack { Name = "StormCall", Run = StormCall, MinPhase = 3, Weight = 2.5f, Cooldown = 13f, HyperArmor = true });
            Attacks.Add(new Attack { Name = "InfernoSpin", Run = InfernoSpin, MaxRange = 10f, MinPhase = 3, Weight = 3f, Cooldown = 10f, HyperArmor = true });
        }

        /// <summary>As it comes out the sump's wells burst and the oil floods in (<see cref="PitchclawArena.Begin"/>).</summary>
        protected override IEnumerator Intro()
        {
            if (arena != null) arena.Begin(gameObject);
            yield return base.Intro();
        }

        protected override void OnDuelPhase(int phase)
        {
            if (phase == 3) Crumble();
            Glow(phase >= 4 ? 3.5f : phase == 3 ? 2f : phase == 2 ? 1.4f : 1f);
            if (arena != null) arena.OnPhase(phase, gameObject);
        }

        protected override void OnDuelReset()
        {
            Glow(1f);
            if (arena != null) arena.ResetArena();
        }

        protected override void OnDuelDeath()
        {
            if (arena != null) arena.Calm();
            if (stingLight != null) stingLight.enabled = false;
            foreach (Material m in neon) m.SetColor("_EmissionColor", Color.black);
        }

        protected override float OnPartHit(int part, float amount, GameObject source)
        {
            if (amount >= HeavyHit && !Staggered)
            {
                MiniBossHud.Message("The fuel tank backfired!", new Color(1f, 0.7f, 0.3f), 2f);
                Sfx.PlayAt("car_explode", BonePosition("Abdomen"), 0.8f, 1.2f, 50f);
                ParticleBurst.Explosion(BonePosition("Abdomen") + Vector3.up, 1.6f);
                ForceStagger(2.5f);
            }
            return amount * 1.5f;
        }

        protected override void TickCombat(float dt)
        {
            base.TickCombat(dt);
            if (!Burning || Time.time < nextAura) return;
            nextAura = Time.time + 0.5f;
            Vector3 body = BonePosition("Body");
            if (BossFx.FlatDistanceToPlayer(body) < 5f) Hurt(auraTick);
            ParticleBurst.Spawn(ParticleBurst.Kind.Fireball, body + Random.insideUnitSphere * 1.5f + Vector3.up, Vector3.up, 2, 0.8f, 2f, 30f);
        }

        protected override void AnimateBoss(float dt)
        {
            base.AnimateBoss(dt);
            if (IsDead) return;
            if (oilGlow != null && Burning) oilGlow.SetFloat("_Glow", 3.5f + 1.2f * Mathf.Sin(Time.time * 5f));
            // Neon flicker, and arcs crackling between its claw tips and round the stinger, in every phase.
            float pulse = 0.8f + 0.2f * Mathf.Sin(Time.time * 7f) + 0.15f * Random.value;
            foreach (Material m in neon) m.SetColor("_EmissionColor", Neon * (3f + DuelPhase * 0.8f) * pulse);
            if (stingLight != null)
            {
                stingLight.color = ArcColour;
                stingLight.intensity = (2f + DuelPhase * 0.6f) * pulse;
            }
            if (Time.time >= nextArc && arcMaterial != null)
            {
                nextArc = Time.time + Random.Range(0.6f, 1.3f) / Mathf.Max(1f, DuelPhase * 0.4f);
                string side = Random.value < 0.5f ? "L" : "R";
                if (Random.value < 0.6f)
                    LightningBolt.Strike(arcMaterial, ArcColour, BonePosition("Claw" + side), BonePosition("Finger" + side), 0.06f, 0.18f, false, null, null, false);
                else
                {
                    Vector3 tip = BonePosition("StingTip");
                    LightningBolt.Strike(arcMaterial, ArcColour, tip, tip + Random.insideUnitSphere * 1.2f, 0.05f, 0.16f, false, null, null, false);
                }
            }
        }

        private void Glow(float strength)
        {
            if (oilGlow == null) return;
            oilGlow.SetFloat("_Glow", strength * 1.3f);
            oilGlow.SetColor("_GlowColor", Neon);
            oilGlow.SetFloat("_FlowSpeed", 2.2f + strength * 0.6f);
        }

        /// <summary>A bolt of its lightning: lights oil where it lands and charges the arena's rods.</summary>
        private void Bolt(Vector3 from, Vector3 to, float width = 0.35f, float igniteRadius = 1.5f)
        {
            if (arcMaterial != null) LightningBolt.Strike(arcMaterial, ArcColour, from, to, width, 0.3f);
            StormFx.IgniteAt(to, igniteRadius, gameObject);
            if (arena != null) arena.Struck(to);
        }

        private Vector3 Ground(Vector3 p) => GroundBelow(p);

        /// <summary>Phase 3: rock breaks off its back and claws.</summary>
        private void Crumble()
        {
            Sfx.PlayAt("wood_smash", transform.position, 1f, 0.5f, 60f);
            foreach (string bone in new[] { "Body", "Abdomen", "ClawL", "ClawR", "Tail3", "Tail7" })
                for (int i = 0; i < 3; i++)
                    BossPuff.Spawn(puffMesh, rockMaterial, BonePosition(bone) + Random.insideUnitSphere * 0.6f,
                        Random.onUnitSphere * 4f + Vector3.up * 6f, 2.4f, Random.Range(0.35f, 0.7f), 0.2f, 18f);
        }

        private bool FuelNearby()
        {
            if (Burning) return true;
            foreach (FuelPool pool in FuelPool.All)
                if (pool != null && !pool.Burning && Flat(pool.transform.position - transform.position) < 12f) return true;
            return false;
        }

        private Vector3 ClawTip(string side) => BonePosition("Claw" + side) * 0.4f + BonePosition("Finger" + side) * 0.6f;
        private Vector3 Jaws => (ClawTip("L") + ClawTip("R")) * 0.5f;

        /// <summary>Throws one drop of fuel (burning in the last phase).</summary>
        private void Drop(Vector3 from, Vector3 velocity, float volume)
        {
            Keep(FuelDrop.Throw(puffMesh, Burning ? flameMaterial : oilMaterial, poolMaterial, fire, from, velocity, volume, dropDamage,
                Burning, gameObject));
        }

        // ---------- Pincers ----------

        private IEnumerator Snap()
        {
            LookDuringMove(true);
            // The claw nearer the player.
            Vector3 feet = BossFx.PlayerFeet;
            string side = (ClawTip("L") - feet).sqrMagnitude < (ClawTip("R") - feet).sqrMagnitude ? "L" : "R";
            Play("Snap" + side);
            float move = Moment("move"), hit = Moment("hit");
            yield return UntilTime(move, () => CloseIn(5f, 180f));
            Sfx.PlayAt("crab_snip", transform.position, 1f, 0.5f, 40f);
            yield return StrikeWindow(hit - 0.1f, hit + 0.12f, () => ClawTip(side), 2.1f, snapDamage, 3f, false, () => Lurch(6f));
            yield return Finish(() => Track(40f));
        }

        private IEnumerator PincerCombo()
        {
            LookDuringMove(true);
            Play("PincerCombo");
            float[] hits = Table.Times(Playing, "hit"), moves = Table.Times(Playing, "move");
            for (int i = 0; i < hits.Length; i++)
            {
                bool scissor = i == 3, held = i == 2;
                yield return UntilTime(moves[i], () => CloseIn(5f, held ? 90f : 160f));
                Sfx.PlayAt(scissor ? "laser_slam" : "crab_snip", transform.position, 1f, scissor ? 0.6f : 0.5f, 50f);
                int index = i;
                yield return StrikeWindow(hits[i] - 0.1f, hits[i] + 0.12f,
                    () => index == 3 ? Jaws : index == 1 ? ClawTip("R") : ClawTip("L"),
                    scissor ? 2.8f : 2.1f, scissor ? scissorDamage : comboDamage, scissor ? 4f : 0.8f, false, () => Lurch(scissor ? 3f : 4f));
            }
            if (DuelPhase >= 3 && Target != null && FlatDistance(Target.position) < 8f)
            {
                yield return UntilTime(Table.Length(Playing) - 0.5f);
                yield return Stab();
                yield break;
            }
            yield return Finish();
        }

        // ---------- The tail ----------

        private IEnumerator TailLash()
        {
            Play("TailLash");
            float from = Moment("hit_start"), to = Moment("hit_end");
            yield return UntilTime(from - 0.12f, () => Track(60f));
            Sfx.PlayAt("chain_swish", transform.position, 1f, 0.4f, 50f);
            float nextFlame = 0f;
            yield return StrikeWindow(from, to, ClosestTail, 2.3f, lashDamage, 6f, true, () =>
            {
                // Phase 2 on: the stinger drips burning fuel as it sweeps, leaving an arc of fire on the ground.
                if (!FieryTail || ClipTime < from || Time.time < nextFlame) return;
                nextFlame = Time.time + 0.09f;
                Vector3 ground = GroundBelow(BonePosition("StingTip"));
                Keep(FireZone.Spawn(fire, ground, 1.1f, gameObject, transform, 4f));
                StormFx.IgniteAt(ground, 1f, gameObject);
            });
            yield return Finish();
        }

        private Vector3 ClosestTail()
        {
            Vector3 best = BonePosition("Stinger");
            float d = BossFx.DistanceToPlayer(best);
            for (int i = 3; i <= 12; i += 3)
            {
                Vector3 p = BonePosition("Tail" + i);
                float pd = BossFx.DistanceToPlayer(p);
                if (pd < d)
                {
                    d = pd;
                    best = p;
                }
            }
            return best;
        }

        /// <summary>Shuffles to put the player where the stinger lands.</summary>
        private void Line(float rate)
        {
            Track(rate);
            if (Target == null) return;
            float d = FlatDistance(Target.position);
            if (d > stabReach + 0.6f) Lurch(3.5f);
            else if (d < stabReach - 1.2f) Lurch(-3f);
        }

        private IEnumerator Stab()
        {
            Play("Stab");
            float hit = Moment("hit");
            yield return UntilTime(hit - 0.3f, () => Line(150f));
            yield return UntilTime(hit);
            StingHit();
            DamageTakenMultiplier = 1.3f; // the stinger is stuck: your opening
            yield return Until("free", 0);
            DamageTakenMultiplier = 1f;
            yield return Finish();
        }

        private void StingHit()
        {
            Vector3 tip = BonePosition("StingTip");
            Strike(tip, 1.9f, stabDamage, 3f);
            Sfx.PlayAt("crab_snip", tip, 1f, 0.35f, 50f);
            ParticleBurst.Spawn(ParticleBurst.Kind.Sand, GroundBelow(tip) + Vector3.up * 0.2f, Vector3.up, 8, 0.6f, 4f, 40f);
            if (FieryTail)
            {
                Keep(FireZone.Spawn(fire, GroundBelow(tip), 1.6f, gameObject, transform, 3f));
                StormFx.IgniteAt(GroundBelow(tip), 1.6f, gameObject);
            }
        }

        private IEnumerator StingerBarrage()
        {
            Play("StingerBarrage");
            float[] hits = Table.Times(Playing, "hit");
            Sfx.PlayAt("magic_charge", transform.position, 0.8f, 0.8f, 40f);
            foreach (float hit in hits)
            {
                yield return UntilTime(hit - 0.2f, () => Line(220f));
                yield return UntilTime(hit);
                StingHit();
            }
            DamageTakenMultiplier = 1.3f;
            yield return Until("free", 0);
            DamageTakenMultiplier = 1f;
            yield return Finish();
        }

        /// <summary>The tail flung out ten metres: if the hook catches the player, they're held up and crushed.</summary>
        private IEnumerator TailSnare()
        {
            Play("TailSnare");
            float hit = Moment("hit");
            yield return UntilTime(hit - 0.25f, () => Track(200f));
            Sfx.PlayAt("chain_swish", transform.position, 1f, 0.35f, 60f);
            bool caught = false;
            yield return UntilTime(hit + 0.15f, () =>
            {
                if (caught || ClipTime < hit - 0.1f) return;
                caught = BossFx.DistanceToPlayer(BonePosition("StingTip")) < 1.9f && Hurt(snareDamage);
            });
            if (!caught)
            {
                DamageTakenMultiplier = 1.25f; // the whiff leaves its tail out: punish it
                yield return Finish();
                yield break;
            }
            MiniBossHud.Message("Caught by the tail!", new Color(1f, 0.6f, 0.3f), 1.5f);
            yield return Crush();
        }

        private IEnumerator Crush()
        {
            Play("SnareCrush", 0.05f);
            float length = Table.Length("SnareCrush");
            if (BossFx.Player != null) PlayerStun.Apply(BossFx.Player, length / Tempo);
            float[] crushes = Table.Times(Playing, "crush");
            float toss = Moment("throw");
            int next = 0;
            yield return UntilTime(toss, () =>
            {
                Hold(BonePosition("StingTip") - Vector3.up * 1.2f);
                if (next < crushes.Length && ClipTime >= crushes[next])
                {
                    next++;
                    Hurt(crushDamage);
                    Sfx.PlayAt("crab_snip", Jaws, 1f, 0.4f, 50f);
                }
            });
            Hurt(throwDamage);
            ShovePlayer(Quaternion.AngleAxis(-50f, Vector3.up) * (BossFx.PlayerFeet - transform.position), 10f);
            yield return Finish();
        }

        private static void Hold(Vector3 at)
        {
            if (BossFx.PlayerBody == null) return;
            Vector3 held = at - BossFx.PlayerBody.transform.position;
            BossFx.PlayerBody.MoveIfActive(held * Mathf.Min(1f, 12f * Time.deltaTime));
        }

        // ---------- Fuel ----------

        private IEnumerator Spew()
        {
            LookDuringMove(false);
            Play("Spew");
            float start = Moment("spew_start"), end = Moment("spew_end");
            yield return UntilTime(start - 0.35f, () => Track(130f));
            Sfx.PlayAt("mud_splat", transform.position, 1f, 0.5f, 50f);
            yield return UntilTime(start);
            if (Burning) Sfx.PlayAt("fire_crackle", transform.position, 1f, 0.6f, 60f);
            Vector3 aim = transform.position;
            yield return UntilTime(end, () =>
            {
                Vector3 mouth = BonePosition("Mouth");
                Vector3 dir = mouth - BonePosition("Body");
                dir.y = 0f;
                aim = GroundBelow(mouth + dir.normalized * 9f);
                dir = (dir.normalized + Vector3.up * 0.28f).normalized;
                for (int i = Emit("spew", 45f); i > 0; i--)
                    Drop(mouth, (dir + Random.insideUnitSphere * 0.06f) * Random.Range(11f, 14f), 0.022f);
            });
            // In every phase: a beat later the stinger cracks a bolt into the spill and it goes up, the fire running
            // back along the stream through every pool it touches.
            yield return Seconds(0.45f / Tempo, () => Track(60f));
            Sfx.PlayAt("magic_charge", BonePosition("StingTip"), 0.8f, 1.3f, 40f);
            Bolt(BonePosition("StingTip"), aim, 0.3f, 3.5f);
            yield return Finish();
        }

        private IEnumerator FuelRain()
        {
            Play("FuelRain");
            float start = Moment("rain_start"), end = Moment("rain_end");
            yield return UntilTime(start, () => Track(100f));
            Sfx.PlayAt("mud_splat", transform.position, 1f, 0.4f, 60f);
            // Marks where the heaviest rain will fall: round the player.
            Vector3 aim = BossFx.PlayerFeet;
            GroundMarker marker = Marker(GroundBelow(aim), 4f);
            yield return UntilTime(end, () =>
            {
                Vector3 tip = BonePosition("StingTip");
                for (int i = Emit("rain", 35f); i > 0; i--)
                {
                    // Half the drops come down around the marked spot, half anywhere near.
                    Vector3 goal = Random.value < 0.5f ? aim + (Vector3)(Random.insideUnitCircle * 4f).XZ()
                        : transform.position + (Vector3)(Random.insideUnitCircle * 13f).XZ();
                    Drop(tip, Ballistic(tip, goal, 1.3f + Random.value * 0.4f), 0.03f);
                }
                marker.Progress += Time.deltaTime;
            });
            yield return Finish();
        }

        /// <summary>
        /// Napalm Mortar (12-06 evening; every phase): arches its tail and lobs globs of burning fuel at marked spots
        /// round the player, which burst into fire pools (and light any oil there). Three globs, five from phase 3.
        /// </summary>
        private IEnumerator NapalmMortar()
        {
            Play("FuelRain");
            float start = Moment("rain_start"), end = Moment("rain_end");
            int count = DuelPhase >= 3 ? 5 : 3;
            var spots = new List<Vector3>();
            var markers = new List<GroundMarker>();
            Vector3 feet = BossFx.PlayerFeet;
            for (int i = 0; i < count; i++)
            {
                Vector3 spot = i == 0 ? feet : feet + (Vector3)(Random.insideUnitCircle.normalized * Random.Range(3.5f, 6.5f)).XZ();
                spot = GroundBelow(ClampToArena(spot, 2f));
                spots.Add(spot);
                markers.Add(Marker(spot, 2.4f));
            }
            Sfx.PlayAt("fire_crackle", transform.position, 1f, 0.8f, 60f);
            yield return UntilTime(start, () =>
            {
                Track(100f);
                foreach (GroundMarker m in markers) m.Progress += Time.deltaTime * 0.5f;
            });
            float gap = Mathf.Max(0.1f, (end - start) / count);
            for (int i = 0; i < count; i++)
            {
                Vector3 tip = BonePosition("StingTip");
                Sfx.PlayAt("mud_splat", tip, 1f, 0.7f, 50f);
                // One big burning glob and a few small ones round it, all landing on the mark together.
                Keep(FuelDrop.Throw(puffMesh, flameMaterial, poolMaterial, fire, tip, Ballistic(tip, spots[i], 1.1f), 0.16f, dropDamage * 2f, true, gameObject));
                for (int k = 0; k < 4; k++)
                    Keep(FuelDrop.Throw(puffMesh, flameMaterial, poolMaterial, fire, tip,
                        Ballistic(tip, spots[i] + (Vector3)(Random.insideUnitCircle * 1.6f).XZ(), 1.1f + Random.value * 0.1f), 0.04f, dropDamage, true, gameObject));
                StartCoroutine(Kindle(spots[i], 1.15f));
                yield return UntilTime(start + gap * (i + 1), () =>
                {
                    foreach (GroundMarker m in markers) if (m != null) m.Progress += Time.deltaTime;
                });
            }
            yield return Finish();
        }

        /// <summary>Lights the oil where a glob lands (and a burst of flame) once it has landed.</summary>
        private IEnumerator Kindle(Vector3 spot, float after)
        {
            yield return new WaitForSeconds(after);
            if (IsDead) yield break;
            ParticleBurst.Spawn(ParticleBurst.Kind.Fireball, spot + Vector3.up * 0.4f, Vector3.up, 10, 1.2f, 4f, 50f);
            StormFx.IgniteAt(spot, 2.2f, gameObject);
        }

        /// <summary>The launch velocity that lands a drop on a point after a given flight time (drops fall at 14 m/s²).</summary>
        private static Vector3 Ballistic(Vector3 from, Vector3 to, float time)
        {
            Vector3 d = to - from;
            return new Vector3(d.x / time, d.y / time + 0.5f * 14f * time, d.z / time);
        }

        private IEnumerator Scrape()
        {
            Play("Scrape");
            float start = Moment("sparks_start"), end = Moment("sparks_end");
            yield return UntilTime(start, () => Track(120f));
            Sfx.PlayAt("electric_sizzle", transform.position, 1f, 0.8f, 50f);
            bool hit = false;
            float nextBolt = 0f;
            yield return UntilTime(end, () =>
            {
                foreach (string side in new[] { "L", "R" })
                {
                    Vector3 tip = ClawTip(side);
                    if (Emit("sparks" + side, 20f) > 0)
                        ParticleBurst.Spawn(ParticleBurst.Kind.Sparks, tip, Vector3.up + Random.insideUnitSphere, 6, 0.25f, 6f, 60f);
                    if (Time.time >= nextBolt)
                    {
                        // Short forks of lightning leap from the scraping claws to the ground round them.
                        nextBolt = Time.time + 0.12f;
                        Vector3 to = Ground(tip + (Vector3)(Random.insideUnitCircle * 3f).XZ());
                        Bolt(tip, to, 0.12f, 1f);
                    }
                    foreach (FuelPool pool in new List<FuelPool>(FuelPool.All))
                        if (pool != null && Flat(pool.transform.position - tip) < pool.Radius + 1.5f) pool.Ignite(gameObject);
                    if (!hit && Strike(tip, 1.9f, comboDamage * 0.8f, 2f)) hit = true;
                }
            });
            yield return Finish();
        }

        // ---------- The storm forge (12-06) ----------

        /// <summary>Rears up with crackling claws and slams them down: a ring of lightning runs out (jump it).</summary>
        private IEnumerator ArcSlam()
        {
            LookDuringMove(true);
            Play("ArcSlam");
            yield return Until("charge", 0, () => Track(120f));
            Sfx.PlayAt("magic_charge", transform.position, 1f, 0.7f, 50f);
            yield return Until("slam", 0, () =>
            {
                Track(60f);
                if (Emit("slamArcs", 14f) > 0 && arcMaterial != null)
                    LightningBolt.Strike(arcMaterial, ArcColour, ClawTip("L"), ClawTip("R"), 0.16f, 0.1f, false);
            });
            Vector3 at = Ground(Jaws);
            Sfx.PlayAt("car_explode", at, 1f, 0.6f, 70f);
            ParticleBurst.Spawn(ParticleBurst.Kind.Sand, at + Vector3.up * 0.3f, Vector3.up, 24, 1.6f, 6f, 70f);
            Strike(at + Vector3.up, 3f, slamDamage, 4f);
            Bolt(BonePosition("Body") + Vector3.up * 2f, at, 0.5f, 3f);
            Keep(ArcRing.Spawn(arcMaterial, ArcColour, at, 1.5f, DuelPhase >= 3 ? 20f : 16f, 11f * Tempo, arcRingDamage, gameObject));
            if (DuelPhase >= 3)
            {
                // A second ring on its heels: jump twice.
                yield return Seconds(0.55f / Tempo);
                Keep(ArcRing.Spawn(arcMaterial, ArcColour, at, 1.5f, 20f, 11f * Tempo, arcRingDamage, gameObject));
            }
            yield return Until("free", 0);
            DamageTakenMultiplier = 1.25f; // claws buried: hit it
            yield return Finish();
            DamageTakenMultiplier = 1f;
        }

        /// <summary>Charges the stinger, then fires a bolt down a line marked on the ground. Oil on the line catches.</summary>
        private IEnumerator StaticLance()
        {
            LookDuringMove(false);
            Play("StaticLance");
            float charge = Moment("charge"), fire = Moment("fire");
            yield return UntilTime(charge, () => Track(160f));
            Sfx.PlayAt("magic_charge", transform.position, 1f, 1f, 50f);
            const float Length = 24f;
            var marks = new List<GroundMarker>();
            Vector3 dir = transform.forward;
            Vector3 Start() => transform.position + transform.forward * 3f;
            for (float d = 2f; d <= Length; d += 2.4f) marks.Add(Marker(Ground(Start() + dir * d), 0.9f));
            yield return UntilTime(fire, () =>
            {
                // It keeps aiming until a moment before it fires.
                if (ClipTime < fire - 0.35f) Track(70f);
                dir = transform.forward;
                for (int i = 0; i < marks.Count; i++)
                {
                    marks[i].MoveTo(Ground(Start() + dir * (2f + i * 2.4f)));
                    marks[i].Progress = Mathf.InverseLerp(charge, fire, ClipTime);
                }
                if (Emit("lanceArcs", 18f) > 0 && arcMaterial != null)
                {
                    Vector3 tip = BonePosition("StingTip");
                    LightningBolt.Strike(arcMaterial, ArcColour, tip, tip + Random.insideUnitSphere * 1.6f, 0.08f, 0.1f, false);
                }
            });
            // The bolt leaves the stinger, strikes the first mark and runs along the marked line on the ground: what is
            // marked is what it hits (12-06 evening: it used to cut diagonally through the air above the marks).
            Vector3 from = BonePosition("StingTip");
            var path = new List<Vector3>();
            for (float d = 2f; d <= Length + 0.01f; d += 2.4f) path.Add(Ground(Start() + dir * d) + Vector3.up * 0.25f);
            Vector3 end = path[path.Count - 1];
            Sfx.PlayAt("car_explode", from, 1f, 0.9f, 70f);
            if (arcMaterial != null)
            {
                LightningBolt.Strike(arcMaterial, ArcColour, from, path[0], 0.55f, 0.4f);
                for (int i = 1; i < path.Count; i++)
                    LightningBolt.Strike(arcMaterial, ArcColour, path[i - 1], path[i], 0.45f, 0.35f + i * 0.02f, i % 3 == 0, null, null, false);
            }
            foreach (Vector3 p in path) StormFx.IgniteAt(p, 1.3f, gameObject);
            if (arena != null) arena.Struck(end);
            // Hurts on the marked line (it runs along the ground: jumping doesn't clear it, stepping off the line does).
            Vector3 feet = BossFx.PlayerFeet;
            Vector3 a0 = path[0], flatDir = dir;
            flatDir.y = 0f;
            flatDir.Normalize();
            Vector3 rel = feet - a0;
            rel.y = 0f;
            float along = Vector3.Dot(rel, flatDir);
            float off = (rel - flatDir * along).magnitude;
            if (along > -1f && along < Length && off < 1.3f && feet.y - Ground(feet).y < 2.5f && Hurt(lanceDamage))
                ShovePlayer(Vector3.Cross(Vector3.up, flatDir) * Mathf.Sign(Vector3.Dot(rel, Vector3.Cross(Vector3.up, flatDir)) + 0.01f), 3f);
            yield return Until("free", 0);
            yield return Finish();
        }

        /// <summary>Every patch of unlit oil within reach: fuel pools and the arena's oil cells (middle, radius).</summary>
        private List<(Vector3 at, float radius)> OilSpots(float within)
        {
            List<(Vector3 at, float radius)> spots = OilField.OilNear(transform.position, within);
            foreach (FuelPool pool in FuelPool.All)
                if (pool != null && !pool.Burning && Flat(pool.transform.position - transform.position) <= within)
                    spots.Add((pool.transform.position, pool.Radius));
            return spots;
        }

        /// <summary>The oil to plunge into: the patch nearest the player, within 20 m of it.</summary>
        private Vector3? ConduitTarget()
        {
            Vector3? best = null;
            float bestScore = float.MaxValue;
            foreach ((Vector3 at, float _) in OilSpots(20f))
            {
                float score = BossFx.FlatDistanceToPlayer(at) + Flat(at - transform.position) * 0.3f;
                if (score < bestScore)
                {
                    bestScore = score;
                    best = at;
                }
            }
            return best;
        }

        private bool OilToConduct() => ConduitTarget() != null;

        /// <summary>
        /// Drives its stinger into the oil: on each pulse the current jumps on to every patch of oil touching a charged
        /// one (each lit with a crackling glow), shocking anyone standing in oil; then the whole charged spill goes up.
        /// </summary>
        private IEnumerator Conduit()
        {
            if (!(ConduitTarget() is Vector3 first)) yield break;
            LookDuringMove(false);
            Play("Conduit");
            float plunge = Moment("plunge");
            yield return UntilTime(plunge, () =>
            {
                Vector3 to = first - transform.position;
                to.y = 0f;
                if (to.sqrMagnitude > 0.01f)
                    transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(to), 200f * Time.deltaTime);
            });
            Sfx.PlayAt("electric_sizzle", transform.position, 1f, 0.5f, 70f);
            List<(Vector3 at, float radius)> oil = OilSpots(26f);
            var charged = new List<int>();
            int start = -1;
            for (int i = 0; i < oil.Count; i++)
                if (start < 0 || Flat(oil[i].at - first) < Flat(oil[start].at - first)) start = i;
            if (start >= 0) charged.Add(start);
            if (arcMaterial != null) LightningBolt.Strike(arcMaterial, ArcColour, BonePosition("StingTip"), first + Vector3.up * 0.1f, 0.4f, 0.35f);
            if (arena != null) arena.Struck(first);
            float[] pulses = Table.Times(Playing, "pulse");
            foreach (float pulse in pulses)
            {
                yield return UntilTime(pulse);
                // Spread: each charged patch arcs to the patches touching it.
                int before = charged.Count;
                for (int i = 0; i < oil.Count; i++)
                {
                    if (charged.Contains(i)) continue;
                    for (int k = 0; k < before; k++)
                    {
                        (Vector3 at, float r) from = oil[charged[k]];
                        if (Flat(from.at - oil[i].at) > from.r + oil[i].radius + 1.5f) continue;
                        if (arcMaterial != null)
                            LightningBolt.Strike(arcMaterial, ArcColour, from.at + Vector3.up * 0.15f, oil[i].at + Vector3.up * 0.15f, 0.18f, 0.35f, false, null, null, false);
                        charged.Add(i);
                        break;
                    }
                }
                for (int k = 0; k < charged.Count; k++)
                {
                    (Vector3 at, float r) spot = oil[charged[k]];
                    // New patches glow; ones already lit just pulse (the glow is a timed decal).
                    if (k >= before || pulse == pulses[0]) Keep(ArcPatch.Spawn(arcMaterial, ArcColour, spot.at, Mathf.Max(1f, spot.r * 0.9f), 2.2f, 0f, gameObject));
                }
                Sfx.PlayAt("electric_sizzle", transform.position, 0.9f, 0.7f, 60f);
                if (StormFx.PlayerInOil()) Hurt(conduitDamage);
            }
            yield return Until("release", 0);
            foreach (int i in charged) StormFx.IgniteAt(oil[i].at, oil[i].radius * 0.5f, gameObject);
            if (charged.Count > 0) Sfx.PlayAt("fire_crackle", oil[charged[0]].at, 1f, 0.6f, 70f);
            DamageTakenMultiplier = 1.2f;
            yield return Finish();
            DamageTakenMultiplier = 1f;
        }

        /// <summary>Lowers its head, scrapes, and charges in a straight line, leaving a crackling trail; skids to a stop.</summary>
        private IEnumerator ThunderCharge()
        {
            LookDuringMove(false);
            Play("ChargeWind");
            float go = Moment("go");
            Vector3 aim = transform.forward;
            GroundMarker[] marks = new GroundMarker[6];
            for (int i = 0; i < marks.Length; i++) marks[i] = Marker(Ground(transform.position + aim * (4f + i * 3.5f)), 1.6f);
            yield return UntilTime(go, () =>
            {
                if (ClipTime < go - 0.3f) Track(140f);
                aim = transform.forward;
                for (int i = 0; i < marks.Length; i++)
                {
                    marks[i].MoveTo(Ground(transform.position + aim * (4f + i * 3.5f)));
                    marks[i].Progress = ClipTime / go;
                }
                if (Emit("hooves", 8f) > 0)
                    ParticleBurst.Spawn(ParticleBurst.Kind.Sand, transform.position + Vector3.up * 0.3f, -aim + Vector3.up, 6, 0.8f, 3f, 40f);
            });
            Play("Run", 0.05f, false);
            Sfx.PlayAt("electric_sizzle", transform.position, 1f, 0.6f, 60f);
            bool hit = false;
            Vector3 lastPatch = transform.position;
            var blocked = new Ref<bool>();
            yield return Travel(aim, 22f, 1.3f, t =>
            {
                Vector3 body = BonePosition("Body");
                if (!hit && Strike(body, 2.8f, chargeDamage, 8f)) hit = true;
                if (Flat(transform.position - lastPatch) > 1.8f)
                {
                    lastPatch = transform.position;
                    Keep(ArcPatch.Spawn(arcMaterial, ArcColour, Ground(transform.position), 1.4f, 2.6f, trailDamage, gameObject));
                }
            }, blocked, false);
            Play("ChargeSkid", 0.06f);
            Sfx.PlayAt(blocked.Value ? "car_crash" : "chain_swish", transform.position, 1f, 0.5f, 60f);
            if (blocked.Value) ParticleBurst.Spawn(ParticleBurst.Kind.Sand, BonePosition("Body"), Vector3.up, 20, 1.5f, 5f, 60f);
            DamageTakenMultiplier = blocked.Value ? 1.5f : 1.3f; // skidding (or stunned against a wall): your opening
            yield return Until("free", 0);
            DamageTakenMultiplier = 1f;
            yield return Finish();
        }

        /// <summary>
        /// Flattens itself and pours current into the arena's hull plates: they glow brighter and brighter, then shock
        /// anyone standing on one. Sand, rubble and the catwalks are safe.
        /// </summary>
        private IEnumerator Overcharge()
        {
            if (arena == null) yield break;
            LookDuringMove(false);
            Play("Overcharge");
            float charge = Moment("charge"), shock = Moment("shock");
            yield return UntilTime(charge, () => Track(90f));
            MiniBossHud.Message("The hull plates are charging: get off them!", new Color(0.6f, 0.95f, 1f), 2f);
            Sfx.PlayAt("magic_charge", transform.position, 1f, 0.5f, 80f);
            DamageTakenMultiplier = 1.2f;
            yield return UntilTime(shock, () =>
            {
                arena.SetPlateCharge(Mathf.InverseLerp(charge, shock, ClipTime), ArcColour);
                if (Emit("overArcs", 10f) > 0 && arcMaterial != null)
                    LightningBolt.Strike(arcMaterial, ArcColour, BonePosition("Body") + Vector3.up, Ground(transform.position + Random.insideUnitSphere * 5f), 0.15f, 0.15f, false);
            });
            arena.ShockPlates(ArcColour);
            if (arena.PlayerOnPlate() && Hurt(overchargeDamage))
            {
                ShovePlayer(Vector3.up + Random.insideUnitSphere, 2f);
                if (BossFx.Player != null) PlayerStun.Apply(BossFx.Player, 0.5f);
            }
            Strike(BonePosition("Body"), 4.5f, overchargeDamage * 0.7f, 5f);
            arena.SetPlateCharge(0f, ArcColour);
            DamageTakenMultiplier = 1f;
            yield return Finish();
        }

        /// <summary>
        /// Raises its tail as a lightning rod: three waves of lightning on marked circles round the player. A strike
        /// marked near one of the arena's rods jumps to the rod instead (charging it).
        /// </summary>
        private IEnumerator StormCall()
        {
            LookDuringMove(false);
            Play("StormCall");
            yield return Until("raise", 0, () => Track(90f));
            Vector3 sky = BonePosition("StingTip") + Vector3.up * 40f;
            Bolt(sky, BonePosition("StingTip"), 0.6f, 0f);
            Sfx.PlayAt("car_explode", transform.position, 0.8f, 0.4f, 100f);
            if (arena == null) StormFx.Flash(transform.position + Vector3.up * 20f, ArcColour, 60f, 2f, 0.4f);
            float[] strikes = Table.Times(Playing, "strike");
            foreach (float strike in strikes)
            {
                yield return UntilTime(Mathf.Max(ClipTime, strike - 0.9f / Tempo));
                var spots = new List<Vector3>();
                Vector3 lead = BossFx.PlayerFeet;
                if (BossFx.PlayerBody != null) lead += BossFx.PlayerBody.velocity * 0.5f;
                spots.Add(ClampToArena(lead, 1f));
                for (int i = 0; i < 3; i++) spots.Add(ClampToArena(BossFx.PlayerFeet + (Vector3)(Random.insideUnitCircle * 7f).XZ(), 1f));
                var marks = new List<GroundMarker>();
                foreach (Vector3 s in spots) marks.Add(Marker(s, 2.2f));
                yield return UntilTime(strike, () =>
                {
                    foreach (GroundMarker m in marks) m.Progress += Time.deltaTime / 0.9f;
                });
                foreach (Vector3 s in spots)
                {
                    Vector3 hitAt = s;
                    LightningRod drawn = null;
                    if (arena != null)
                        foreach (LightningRod rod in arena.Rods)
                            if (rod != null && Flat(rod.transform.position - s) < 8f) drawn = rod;
                    if (drawn != null)
                    {
                        hitAt = drawn.Tip;
                        drawn.Charge();
                    }
                    Bolt(hitAt + Vector3.up * 40f + Random.insideUnitSphere * 4f, hitAt, 0.7f, drawn != null ? 0f : 2f);
                    if (drawn == null && BossFx.FlatDistanceToPlayer(s) < 2.2f && Hurt(stormDamage)) ShovePlayer(BossFx.PlayerFeet - s, 3f);
                    ParticleBurst.Spawn(ParticleBurst.Kind.Sparks, hitAt + Vector3.up * 0.3f, Vector3.up, 12, 0.4f, 6f, 70f, ArcColour);
                }
                foreach (GroundMarker m in marks)
                    if (m != null) Destroy(m.gameObject);
                Sfx.PlayAt("car_explode", spots[0], 0.8f, 0.6f, 90f);
            }
            yield return Until("free", 0);
            yield return Finish();
        }

        // ---------- Burrow, leap, spin ----------

        private IEnumerator Burrow()
        {
            Play("BurrowIn");
            Sfx.PlayAt("wood_smash", transform.position, 0.8f, 0.4f, 50f);
            yield return Until("under", 0, () =>
            {
                if (Emit("dig", 18f) > 0)
                    ParticleBurst.Spawn(ParticleBurst.Kind.Sand, transform.position + Random.insideUnitSphere * 2f, Vector3.up, 6, 1.2f, 4f, 40f);
            });
            SetColliders(false);
            SetRenderersVisible(false);
            // Underground: a trail of churning sand hunts the player, then stops and marks where it will burst out.
            float hunt = 2.6f / Tempo, t = 0f;
            yield return Seconds(hunt, () =>
            {
                t += Time.deltaTime;
                Vector3 toward = BossFx.PlayerFeet - transform.position;
                toward.y = 0f;
                if (toward.sqrMagnitude > 0.25f && AgentReady) Agent.Move(toward.normalized * Mathf.Min(toward.magnitude, 9f * Time.deltaTime));
                if (Emit("trail", 16f) > 0)
                    ParticleBurst.Spawn(ParticleBurst.Kind.Sand, GroundBelow(transform.position) + Vector3.up * 0.2f, Vector3.up, 4, 1f, 3f, 50f);
            });
            Vector3 spot = GroundBelow(transform.position);
            GroundMarker marker = Marker(spot, 3.6f);
            Sfx.PlayAt("stone_rise", spot, 1f, 0.5f, 60f);
            yield return Seconds(0.75f / Tempo, () =>
            {
                marker.Progress += Time.deltaTime * 1.4f;
                ParticleBurst.Spawn(ParticleBurst.Kind.Sand, spot + Random.insideUnitSphere * 2f, Vector3.up, 2, 0.8f, 5f, 40f);
            });
            Vector3 face = BossFx.PlayerFeet - transform.position;
            face.y = 0f;
            if (face.sqrMagnitude > 0.01f) transform.rotation = Quaternion.LookRotation(face);
            SetRenderersVisible(true);
            SetColliders(true);
            DamageTakenMultiplier = 1f;
            Play("BurrowOut", 0.02f);
            yield return Until("erupt", 0);
            Sfx.PlayAt("car_explode", spot, 1f, 0.5f, 70f);
            ParticleBurst.Spawn(ParticleBurst.Kind.Sand, spot + Vector3.up * 0.5f, Vector3.up, 30, 2f, 9f, 45f);
            Strike(spot + Vector3.up, 3.8f, eruptDamage, 5f);
            yield return Until("slam", 0);
            Strike(Jaws, 2.6f, eruptDamage * 0.6f, 3f);
            DamageTakenMultiplier = 1.3f;
            yield return Finish();
        }

        private IEnumerator LeapCrush()
        {
            Play("LeapCrush");
            float launch = Moment("launch"), land = Moment("land");
            yield return UntilTime(launch, () => Track(220f));
            // Aims where the player will be, a little ahead of them.
            Vector3 target = BossFx.PlayerFeet;
            if (BossFx.PlayerBody != null) target += BossFx.PlayerBody.velocity * 0.35f;
            target = ClampToArena(target - FlatDirectionTo(target) * 2.5f, 3f);
            GroundMarker marker = Marker(target, 4f, true);
            SetAirborne(true);
            Sfx.PlayAt("chain_swish", transform.position, 1f, 0.35f, 60f);
            Vector3 from = transform.position;
            float flight = (land - launch) / Tempo, t = 0f;
            float height = 4f + Vector3.Distance(from, target) * 0.12f;
            while (t < 1f)
            {
                t = Mathf.Min(1f, t + Time.deltaTime / flight);
                Vector3 p = Vector3.Lerp(from, target, t);
                p.y += Mathf.Sin(t * Mathf.PI) * height;
                transform.position = p;
                marker.Progress = t;
                yield return null;
            }
            SetAirborne(false);
            Sfx.PlayAt("car_explode", target, 1f, 0.55f, 70f);
            Strike(target + Vector3.up, 3.8f, leapDamage, 6f);
            ParticleBurst.Spawn(ParticleBurst.Kind.Sand, target + Vector3.up * 0.3f, Vector3.up, 24, 1.6f, 7f, 70f);
            // Fuel sloshes out of its cracks round where it lands.
            for (int i = 0; i < 18; i++)
            {
                float a = i * Mathf.PI * 2f / 18f;
                var d = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                Drop(BonePosition("Body") + Vector3.up * 0.5f, d * Random.Range(4f, 7f) + Vector3.up * 4f, 0.04f);
            }
            DamageTakenMultiplier = 1.25f;
            yield return Finish();
        }

        private IEnumerator InfernoSpin()
        {
            Play("InfernoSpin");
            float from = Moment("hit_start"), to = Moment("hit_end");
            yield return UntilTime(from - 0.1f, () => Track(90f));
            Sfx.PlayAt("fire_crackle", transform.position, 1f, 0.5f, 60f);
            float nextHit = 0f;
            yield return UntilTime(to, () =>
            {
                if (Time.time >= nextHit && BossFx.DistanceToPlayer(ClosestTail()) < 2.4f && BossFx.PlayerGrounded && Hurt(spinDamage))
                    nextHit = Time.time + 0.8f;
                Vector3 tip = BonePosition("StingTip");
                Vector3 out_ = tip - transform.position;
                out_.y = 0f;
                for (int i = Emit("spin", 18f); i > 0; i--)
                    Drop(tip, out_.normalized * Random.Range(5f, 9f) + Vector3.up * 3f, 0.025f);
            });
            DamageTakenMultiplier = 1.3f; // dizzy
            yield return Finish();
        }
    }

    internal static class VectorXZ
    {
        /// <summary>A Vector2 on the ground plane (x, y) as a Vector3 (x, 0, y).</summary>
        public static Vector3 XZ(this Vector3 v) => new Vector3(v.x, 0f, v.y);

        /// <summary>A Vector2 on the ground plane as a Vector3 (x, 0, y).</summary>
        public static Vector3 XZ(this Vector2 v) => new Vector3(v.x, 0f, v.y);
    }
}
