using System;
using System.Collections.Generic;
using UnityEngine;
using SignalLost.Combat;

namespace SignalLost.Scanner
{
    public sealed class ScannerController : MonoBehaviour
    {
        [SerializeField] private ScannerToggle scannerToggle;
        [SerializeField] private ScannerConfig config;
        [SerializeField] private Transform scanOrigin;
        [SerializeField, Min(0f)] private float targetReachedDistance = 2.5f;
        [SerializeField, Min(0f)] private float levelRangeOverride;

        [Header("Crystal Disruptor upgrade")]
        [Tooltip("The scanner model shown without the upgrade (under the visual root). Leave empty to never swap.")]
        [SerializeField] private GameObject standardModel;
        [Tooltip("The upgraded scanner model, shown once the upgrade is owned. Leave empty to keep the standard model.")]
        [SerializeField] private GameObject upgradedModel;

        [Header("Runtime")]
        [SerializeField] private TrackableTarget currentTarget;
        [SerializeField, Range(0f, 1f)] private float signalStrength01;
        [SerializeField] private Vector3 directionToTarget;

        private float nextScanTime;
        private bool reachedCurrentTarget;

        public TrackableTarget CurrentTarget => currentTarget;
        public float SignalStrength01 => signalStrength01;
        public Vector3 DirectionToTarget => directionToTarget;
        /// <summary>How far away creatures are detected (quest objectives are tracked at any distance).</summary>
        public float Range => config != null ? (levelRangeOverride > 0f ? levelRangeOverride * config.RangeUpgradeMultiplier : config.MaxRange) + RangeBonus : 0f;

        /// <summary>Extra critter range from upgrades (Long-Nose Antenna).</summary>
        public float RangeBonus { get; set; }

        /// <summary>Crystal Disruptor owned: disguised enemies show up, and get revealed when the raised scanner is near.</summary>
        public bool DisruptsCamouflage
        {
            get => disruptsCamouflage;
            set
            {
                disruptsCamouflage = value;
                if (upgradedModel == null) return;
                upgradedModel.SetActive(value);
                if (standardModel != null) standardModel.SetActive(!value);
            }
        }
        private bool disruptsCamouflage;

        /// <summary>Croak Pulse owned: raising the scanner croaks, showing buried creatures nearby (<see cref="SignalLost.Scanner.CroakPulse"/>).</summary>
        public bool CroakPulse { get; set; }

        /// <summary>True while the scanner is up.</summary>
        public bool IsRaised => scannerToggle != null && scannerToggle.IsRaised;

        // Croak Pulse: a croak each time it's raised (at most every 3 s), then every 8 s while it's held up.
        private const float CroakOnRaiseCooldown = 3f, CroakRepeat = 8f;
        private float lastCroak = float.NegativeInfinity;
        private bool wasRaised;
        private static bool disruptorHintShown, croakHintShown;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetHints() => disruptorHintShown = croakHintShown = false;

        /// <summary>No signals at all while set (raised, it stays silent with an empty bar). The Crystal Caves story sets it
        /// until the first talk with Cavendish.</summary>
        public bool Silenced { get; set; }

        public event Action<TrackableTarget> OnTargetReached;

        public void Awake()
        {
            if (scannerToggle == null || config == null || scanOrigin == null)
            {
                Debug.LogError("ScannerController requires a toggle, config, and scan origin.", this);
                enabled = false;
            }
        }

        /// <summary>
        /// Scans with the scanner lowered, for a HUD readout (12-07: the car's scanner panel, <see cref="CarScannerHud"/>).
        /// Only the target, direction and strength update: no croak, no disruptor, and the audio stays quiet (it only
        /// plays while the scanner is raised).
        /// </summary>
        public bool HudScan { get; set; }

        private void Update()
        {
            bool raised = scannerToggle.IsRaised && !Silenced;
            if (raised && CroakPulse && ((!wasRaised && Time.time - lastCroak >= CroakOnRaiseCooldown) || Time.time - lastCroak >= CroakRepeat))
                Croak();
            wasRaised = raised;
            if ((!scannerToggle.IsRaised && !HudScan) || Silenced)
            {
                SetCurrentTarget(null);
                signalStrength01 = 0f;
                directionToTarget = Vector3.zero;
                return;
            }

            if (Time.time >= nextScanTime)
            {
                nextScanTime = Time.time + config.UpdateInterval;
                if (disruptsCamouflage && scannerToggle.IsRaised) DisruptNearby();
                ScanForNearestTarget();
            }

            UpdateSignal();
        }

        private static bool IsDefeated(EnemySignalSource enemy)
        {
            Health health = enemy.GetComponentInParent<Health>();
            return health != null && health.IsDead;
        }

        private static IScannerDisruptable Disguised(EnemySignalSource enemy)
        {
            IScannerDisruptable hider = enemy.GetComponentInParent<IScannerDisruptable>();
            return hider != null && hider.IsDisguised ? hider : null;
        }

        // Every disguised enemy whose fake crystal is within its reveal radius of the raised scanner drops the act.
        private void DisruptNearby()
        {
            // Backwards by index: a disrupted enemy may switch its source off, which takes it out of the list.
            IReadOnlyList<EnemySignalSource> live = EnemySignalSource.Live;
            for (int i = live.Count - 1; i >= 0; i--)
            {
                if (i >= live.Count) continue;
                EnemySignalSource candidate = live[i];
                IScannerDisruptable hider = Disguised(candidate);
                if (hider != null && candidate.IsActive && !IsDefeated(candidate) &&
                    (hider.DisguisePosition - scanOrigin.position).sqrMagnitude <= hider.RevealRadius * hider.RevealRadius)
                {
                    hider.Disrupt();
                    SignalLost.Audio.Sfx.Play("disruptor_zap", 0.7f); // the scanner shaking it loose
                }
            }
        }
        /// <summary>Hidden route chameleons close by may outrank the quest signal (off once a level's story is over).</summary>
        public bool QuestOverrides { get; set; } = true;

        /// <summary>
        /// A boss that outranks quest signals while it is hiding mid-fight (Adam, 12-07: the Cave Axolotl's hide sent
        /// the scanner after a quest marker out of the arena, and the fight reset). Return null when it doesn't.
        /// </summary>
        public interface IPriority
        {
            EnemySignalSource PrioritySignal { get; }
        }

        private static readonly System.Collections.Generic.List<IPriority> priorities = new System.Collections.Generic.List<IPriority>();

        public static void AddPriority(IPriority source) { if (source != null && !priorities.Contains(source)) priorities.Add(source); }
        public static void RemovePriority(IPriority source) => priorities.Remove(source);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetPriorities() => priorities.Clear();

        private void ScanForNearestTarget()
        {
            // A hiding boss mid-fight comes first: it is what the player is looking for.
            foreach (IPriority priority in priorities)
            {
                EnemySignalSource signal = priority?.PrioritySignal;
                if (signal != null && signal.isActiveAndEnabled) { SetCurrentTarget(signal); return; }
            }
            // Quest objectives outrank creatures and are tracked at any distance (meeting notes 2026-10-20).
            QuestSignalSource quest = QuestSignalSource.Nearest(scanOrigin.position);
            if (quest != null)
            {
                // Except a hidden route chameleon close by, once the Crystal Disruptor is owned (no tell: same beeps).
                SetCurrentTarget(disruptsCamouflage && QuestOverrides ? (TrackableTarget)NearestQuestOverride() ?? quest : quest);
                return;
            }

            EnemySignalSource bestTarget = null;
            float maxRange = Range;
            float nearestDistanceSquared = maxRange * maxRange;

            foreach (EnemySignalSource candidate in EnemySignalSource.Live)
            {
                if (!candidate.IsActive || IsDefeated(candidate) || (!disruptsCamouflage && Disguised(candidate) != null))
                {
                    continue;
                }

                if(candidate.IsBuried && candidate.SignalType != SignalType.UnderGround)
                {
                    continue;
                }

                if(!candidate.IsBuried && candidate.SignalType != SignalType.AboveGround && candidate.SignalType != SignalType.UnderGround)
                {
                    continue;
                }

                float distanceSquared = (candidate.transform.position - scanOrigin.position).sqrMagnitude;

                if (distanceSquared <= nearestDistanceSquared)
                {
                    nearestDistanceSquared = distanceSquared;
                    bestTarget = candidate;
                }
            }

            // The Crystal Disruptor locking onto a creature hiding as a crystal: a crystal ping (and, the first time, a hint).
            // Not for the route chameleons a quest leads past: those stay a surprise (the quest branch above).
            bool lockOn = bestTarget != null && bestTarget != currentTarget && Disguised(bestTarget) != null;
            SetCurrentTarget(bestTarget);
            if (lockOn) DisruptorLock();
        }

        private void DisruptorLock()
        {
            SignalLost.Audio.Sfx.Play("disruptor_lock", 0.6f);
            if (disruptorHintShown) return;
            disruptorHintShown = true;
            SignalLost.UI.DialogueUi.Instance?.Subtitle("Scanner", "Crystal signal! Something's hiding as a crystal. Get close with the scanner up to shake it loose.", 4f);
        }

        private void Croak()
        {
            lastCroak = Time.time;
            int revealed = SignalLost.Scanner.CroakPulse.Pulse(scanOrigin.position);
            if (revealed == 0 || croakHintShown) return;
            croakHintShown = true;
            SignalLost.UI.DialogueUi.Instance?.Subtitle("Scanner", "Something's moving under the sand!", 3f);
        }

        private EnemySignalSource NearestQuestOverride()
        {
            EnemySignalSource best = null;
            float bestSquared = float.MaxValue;
            foreach (EnemySignalSource candidate in EnemySignalSource.Live)
            {
                IScannerDisruptable hider = Disguised(candidate);
                if (hider == null || hider.QuestOverrideRadius <= 0f || !candidate.IsActive || IsDefeated(candidate)) continue;
                float squared = (hider.DisguisePosition - scanOrigin.position).sqrMagnitude;
                if (squared <= hider.QuestOverrideRadius * hider.QuestOverrideRadius && squared < bestSquared)
                {
                    bestSquared = squared;
                    best = candidate;
                }
            }
            return best;
        }

        private void UpdateSignal()
        {
            EnemySignalSource currentEnemy = currentTarget as EnemySignalSource;
            if (currentEnemy != null && IsDefeated(currentEnemy))
            {
                ScanForNearestTarget();
            }

            if (currentTarget == null || !currentTarget.IsActive)
            {
                SetCurrentTarget(null);
                signalStrength01 = 0f;
                directionToTarget = Vector3.zero;
                return;
            }

            Vector3 offset = currentTarget.transform.position - scanOrigin.position;
            float distance = offset.magnitude;
            float maxRange = Range;

            if (distance > maxRange && !(currentTarget is QuestSignalSource))
            {
                SetCurrentTarget(null);
                signalStrength01 = 0f;
                directionToTarget = Vector3.zero;
                return;
            }

            directionToTarget = offset.normalized;
            if (distance > 0f)
            {
                directionToTarget = offset / distance;
            }
            else
            {
                directionToTarget = Vector3.zero;
            }

            signalStrength01 = Mathf.Clamp01(1f - (distance / maxRange) * currentTarget.SignalStrengthMultiplier * config.StrengthUpgradeMultiplier);

            if (distance <= targetReachedDistance && !reachedCurrentTarget)
            {
                reachedCurrentTarget = true;
                OnTargetReached?.Invoke(currentTarget);
            }
            else if (distance > targetReachedDistance)
            {
                reachedCurrentTarget = false;
            }
        }

        private void SetCurrentTarget(TrackableTarget target)
        {
            if (currentTarget == target)
            {
                return;
            }

            if (currentTarget != null)
            {
                currentTarget.SetDetected(false);
            }

            currentTarget = target;
            reachedCurrentTarget = false;

            if (currentTarget != null)
            {
                currentTarget.SetDetected(true);
            }
        }

        private void OnDisable()
        {
            SetCurrentTarget(null);
        }
    }
}