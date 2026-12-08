using System;
using SignalLost.Combat;
using SignalLost.Effects;
using SignalLost.Player;
using UnityEngine;

namespace SignalLost.Melee
{
    /// <summary>
    /// Rage stacks (Adam, 11-10: a reason to clear the adds). Since 12-07 (Adam's playtest: "2 hits = 1 stack") rage
    /// builds from hitting enemies, not from killing them: every <see cref="HitsPerStack"/> melee hits the player lands
    /// on any enemy (fists, knuckle chain lightning and bursts, the boss combo; bosses and their adds included) add a
    /// stack, up to <see cref="MaxStacks"/>. Since 12-07 (Lawson) the laser, bolts and the car build none.
    /// Kills give nothing extra. Each stack makes every hit the player deals harder and adds run speed, and the knuckles'
    /// chain lightning and shockwaves reach further and jump more with it. After <see cref="HoldSeconds"/> without a hit
    /// the stacks drain one at a time. Shown by <see cref="RageHud"/>.
    ///
    /// Added to every player at runtime by <see cref="MeleeLoadout"/> (from the tutorial on since 12-05). Numbers are provisional (not agreed balance).
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class RageMeter : MonoBehaviour
    {
        public enum KillKind { Any, Melee }

        public const int MaxStacks = 10;
        /// <summary>Extra damage per stack (10 stacks: +60%).</summary>
        public const float DamagePerStack = 0.06f;
        /// <summary>Extra run speed per stack (10 stacks: +30%).</summary>
        public const float SpeedPerStack = 0.03f;
        /// <summary>Seconds after the last hit before stacks start draining.</summary>
        public const float HoldSeconds = 6f;
        /// <summary>Hits on enemies per stack (12-07).</summary>
        public const int HitsPerStack = 2;
        /// <summary>
        /// The same enemy counts as hit again only after this long, so damage that ticks (a beam, burning ground, a
        /// poison) doesn't count as a flurry of hits; separate enemies caught in one blast each count.
        /// </summary>
        public const float SameTargetSeconds = 0.25f;
        /// <summary>Seconds per stack lost while draining.</summary>
        public const float DrainSeconds = 1.2f;

        private static KillKind context = KillKind.Any;

        private FirstPersonController movement;
        private PlayerLife life;
        private float lastKill = float.NegativeInfinity, nextDrain;
        private int hits;
        private readonly System.Collections.Generic.Dictionary<Health, float> lastHitOn = new System.Collections.Generic.Dictionary<Health, float>();

        /// <summary>Hits counted toward the next stack (0 .. <see cref="HitsPerStack"/> - 1).</summary>
        public int PendingHits => hits;

        public static RageMeter Instance { get; private set; }

        public int Stacks { get; private set; }
        public float DamageMultiplier => 1f + DamagePerStack * Stacks;
        public float SpeedMultiplier => 1f + SpeedPerStack * Stacks;
        /// <summary>How much further chain lightning and shockwaves reach (10 stacks: +50%).</summary>
        public float ReachMultiplier => 1f + 0.05f * Stacks;
        /// <summary>Extra chain lightning jumps (one per three stacks).</summary>
        public int ExtraJumps => Stacks / 3;
        public bool Maxed => Stacks >= MaxStacks;
        /// <summary>0-1: how long until the stacks start draining (1 just after a hit).</summary>
        public float HoldLeft => Stacks == 0 ? 0f : Mathf.Clamp01(1f - (Time.time - lastKill) / HoldSeconds);
        /// <summary>Time.time of the last gain, for HUD flashes.</summary>
        public float LastGain { get; private set; } = float.NegativeInfinity;
        /// <summary>Raised with the new stack count and how many were gained (negative when draining).</summary>
        public event Action<int, int> Changed;

        /// <summary>
        /// Marks the damage dealt inside a using block as melee (punches, pounds, smashes): <see cref="DealingMelee"/>.
        /// Since 12-07 (Lawson) only hits dealt in here, or in <see cref="KnuckleEffect"/>, build rage.
        /// </summary>
        public static IDisposable As(KillKind kind) => new Scope(kind);

        /// <summary>
        /// Hits inside this block give no rage (Adam, 12-06: the boss combo's landing slam used to refill the meter it had
        /// just spent by flattening the adds below).
        /// </summary>
        public static IDisposable NoGain() => new Muted(true);

        private static int muted;

        private readonly struct Muted : IDisposable
        {
            public Muted(bool _) => muted++;
            public void Dispose() => muted = Mathf.Max(0, muted - 1);
        }

        /// <summary>
        /// Hits inside this block build rage like melee without counting as melee otherwise (no life steal): the
        /// knuckles' chain lightning and overcharge bursts, which land after the punch that set them off (12-07).
        /// </summary>
        public static IDisposable KnuckleEffect() => new Knuckles(true);

        private static int knuckleEffect;

        private readonly struct Knuckles : IDisposable
        {
            public Knuckles(bool _) => knuckleEffect++;
            public void Dispose() => knuckleEffect = Mathf.Max(0, knuckleEffect - 1);
        }

        /// <summary>True while a punch, pound or smash is dealing its damage (inside <see cref="As"/>).</summary>
        public static bool DealingMelee => context != KillKind.Any;

        private readonly struct Scope : IDisposable
        {
            private readonly KillKind previous;
            public Scope(KillKind kind)
            {
                previous = context;
                context = kind;
            }
            public void Dispose() => context = previous;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            context = KillKind.Any;
            muted = 0;
            knuckleEffect = 0;
            Instance = null;
        }

        private void Awake()
        {
            movement = GetComponent<FirstPersonController>();
            life = GetComponent<PlayerLife>();
        }

        private void OnEnable()
        {
            Instance = this;
            Health.AnyDamaged += OnDamaged;
            Health.OutgoingModifier = Boost;
            if (life != null) life.RespawnStarted += ResetStacks;
            RageHud.Ensure(this);
        }

        private void OnDisable()
        {
            Health.AnyDamaged -= OnDamaged;
            if (Health.OutgoingModifier == (Func<float, GameObject, Health, float>)Boost) Health.OutgoingModifier = null;
            if (life != null) life.RespawnStarted -= ResetStacks;
            if (movement != null) movement.SetSpeedBonus(this, 1f);
            if (Instance == this) Instance = null;
        }

        private void Update()
        {
            if (Stacks == 0 || Time.time - lastKill < HoldSeconds || Time.time < nextDrain) return;
            nextDrain = Time.time + DrainSeconds;
            Set(Stacks - 1, -1);
        }

        /// <summary>Adds stacks directly (test arenas, scripted rewards).</summary>
        public void Add(int stacks)
        {
            lastKill = Time.time;
            nextDrain = Time.time + HoldSeconds;
            Set(Mathf.Min(MaxStacks, Stacks + stacks), stacks);
        }

        public void ResetStacks()
        {
            hits = 0;
            Set(0, -Stacks);
        }

        /// <summary>Holds the stacks where they are for now (no draining), as if something had just been hit: the boss combo keeps them up while the player climbs.</summary>
        public void KeepUp()
        {
            if (Stacks == 0) return;
            lastKill = Time.time;
            nextDrain = Time.time + HoldSeconds;
        }

        private void ResetStacks(string _) => ResetStacks();

        // A melee hit the player landed on an enemy: every second one is a stack (12-07). Each hit also holds off the drain.
        // Lawson, 12-07: "only build rage from melee stuff": punches, pounds, smashes, the boss combo and the knuckles'
        // chain lightning and overcharge bursts count; the laser, bolts, the car and anything else don't.
        private void OnDamaged(Health target, float amount, GameObject source)
        {
            if (muted > 0 || (!DealingMelee && knuckleEffect == 0) || amount <= 0f || source == null || !source.transform.IsChildOf(transform) || target == null ||
                target.transform.IsChildOf(transform) || !MeleeTargets.IsEnemy(target)) return;
            if (lastHitOn.TryGetValue(target, out float at) && Time.time - at < SameTargetSeconds) return;
            lastHitOn[target] = Time.time;
            if (lastHitOn.Count > 64) lastHitOn.Clear();
            KeepUp();
            if (++hits < HitsPerStack) return;
            hits = 0;
            if (Stacks < MaxStacks) Add(1);
        }

        // Every hit the player deals, on anything but themselves.
        private float Boost(float amount, GameObject source, Health target)
        {
            if (Stacks == 0 || source == null || !source.transform.IsChildOf(transform) || target.transform.IsChildOf(transform)) return amount;
            return amount * DamageMultiplier;
        }

        private void Set(int stacks, int change)
        {
            stacks = Mathf.Clamp(stacks, 0, MaxStacks);
            if (stacks == Stacks && change <= 0) return;
            bool reachedMax = stacks == MaxStacks && Stacks < MaxStacks;
            Stacks = stacks;
            if (change > 0) LastGain = Time.time;
            if (movement != null) movement.SetSpeedBonus(this, SpeedMultiplier);
            if (reachedMax)
            {
                CameraShake.Add(0.25f);
                Sfx("laser_charge_full", 0.8f, 0.7f);
            }
            Changed?.Invoke(Stacks, change);
        }

        private void Sfx(string clip, float volume, float pitch) => SignalLost.Audio.Sfx.PlayAt(clip, transform.position, volume, pitch, 30f);
    }
}
