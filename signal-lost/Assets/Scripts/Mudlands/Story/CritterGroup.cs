using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using SignalLost.Combat;
using SignalLost.Effects;
using SignalLost.Player;
using UnityEngine;
using Random = UnityEngine.Random;

namespace SignalLost.Mudlands
{
    /// <summary>
    /// A bunch of Mudlands creatures that belong to one quest (12-06, docs/mudlands.md section 5, "Quest crowds"): the
    /// grandstand fans at the Speedway, the lamplighters, Silt's students at his gate, the sleepwalkers on the witch's
    /// roads. Its creatures are its children; the Mudlands has no stage reset, so the dead stay dead. It can start:
    /// <list type="bullet">
    /// <item><b>Awake:</b> ordinary creatures (they fight when you come into their fight radius);</item>
    /// <item><b>Held:</b> each stays on its spot ignoring you (<see cref="MudCritter.Hold"/>), with an emote now and then,
    /// until the group is woken: by the story (<see cref="Wake"/>), by hitting one of them, by coming within
    /// <see cref="wakeRadius"/>, or by being loud within <see cref="hearRadius"/> (sprinting, jumping, the laser, the
    /// car). With <see cref="settle"/> they go back to being held once they are all home and you are gone;</item>
    /// <item><b>Hidden:</b> not there until <see cref="Appear"/> (they spring out of the ground, awake).</item>
    /// </list>
    /// </summary>
    public sealed partial class CritterGroup : MonoBehaviour
    {
        public enum StartAs { Awake, Held, Hidden }

        [SerializeField] private StartAs startAs = StartAs.Held;
        [Tooltip("Shown over held creatures now and then (one at random).")]
        [SerializeField] private string[] heldEmotes = Array.Empty<string>();
        [SerializeField] private Color emoteColor = new Color(0.85f, 0.85f, 0.8f);
        [Tooltip("Shown by each creature when the group wakes.")]
        [SerializeField] private string wakeEmote = "!";
        [Tooltip("Held: the player coming this close wakes them (0: never).")]
        [SerializeField, Min(0f)] private float wakeRadius;
        [Tooltip("Held: the player being loud this close wakes them (0: never).")]
        [SerializeField, Min(0f)] private float hearRadius;
        [Tooltip("Held again once everyone is home and the player has gone.")]
        [SerializeField] private bool settle;

        private readonly List<MudCritter> members = new List<MudCritter>();
        private readonly Dictionary<MudCritter, (Vector3 spot, Vector3 facing)> spots = new Dictionary<MudCritter, (Vector3, Vector3)>();
        private bool held, shown, cleared;
        private float nextCheck;
        private Transform player;

        public bool IsHeld => held;
        public bool Shown => shown;
        /// <summary>Every creature in it is dead (or gone).</summary>
        public bool AllDown => members.All(m => m == null || m.IsDead);
        public int Alive => members.Count(m => m != null && !m.IsDead);
        public IReadOnlyList<MudCritter> Members => members;
        public event Action<CritterGroup> Woken, Cleared;

        public void Configure(StartAs how, string[] emotes, float wake, float hear, bool settleAgain, string wakeWith = "!")
        {
            startAs = how;
            heldEmotes = emotes ?? Array.Empty<string>();
            wakeRadius = wake;
            hearRadius = hear;
            settle = settleAgain;
            wakeEmote = wakeWith;
        }

        private void Awake()
        {
            members.AddRange(GetComponentsInChildren<MudCritter>(true));
            foreach (MudCritter m in members)
            {
                spots[m] = (m.transform.position, m.transform.forward);
                m.Disturbed += OnDisturbed;
            }
            shown = startAs != StartAs.Hidden;
            if (!shown) foreach (MudCritter m in members) m.gameObject.SetActive(false);
            if (startAs == StartAs.Held) HoldAll();
        }

        private void OnDestroy()
        {
            foreach (MudCritter m in members) if (m != null) m.Disturbed -= OnDisturbed;
        }

        private void HoldAll()
        {
            held = true;
            foreach (MudCritter m in members)
                if (m != null && !m.IsDead) m.Hold(spots[m].spot, spots[m].facing, heldEmotes, emoteColor);
        }

        /// <summary>Lets every creature go at once (they fight if you're in reach).</summary>
        public void Wake()
        {
            if (!shown) { Appear(); return; }
            if (!held) return;
            held = false;
            foreach (MudCritter m in members)
            {
                if (m == null || m.IsDead) continue;
                m.Release();
                if (!string.IsNullOrEmpty(wakeEmote)) Emote.Show(m.transform, wakeEmote, new Color(1f, 0.55f, 0.35f), 1.6f, 1.2f, 4.5f);
            }
            Woken?.Invoke(this);
        }

        /// <summary>A hidden group springs out of the ground, awake.</summary>
        public void Appear()
        {
            if (shown) return;
            shown = true;
            held = false;
            foreach (MudCritter m in members) if (m != null) m.gameObject.SetActive(true);
            StartCoroutine(Burst());
            Woken?.Invoke(this);
        }

        // Out of the ground in a puff of mud, a frame after waking (once they have started).
        private IEnumerator Burst()
        {
            yield return null;
            foreach (MudCritter m in members)
            {
                if (m == null || m.IsDead) continue;
                ParticleBurst.Spawn(ParticleBurst.Kind.Sand, m.transform.position, Vector3.up, 16, 0.6f, 3f, 70f, new Color(0.35f, 0.27f, 0.2f, 0.8f));
                m.Launch(Random.insideUnitSphere * 1.5f + Vector3.up * 5.5f, Random.Range(-300f, 300f));
            }
        }

        private void OnDisturbed(MudCritter _) => Wake();

        private void Update()
        {
            if (Time.time < nextCheck) return;
            nextCheck = Time.time + 0.25f;
            if (!cleared && shown && AllDown)
            {
                cleared = true;
                Cleared?.Invoke(this);
                return;
            }
            if (!shown || cleared) return;
            if (player == null)
            {
                var found = FindAnyObjectByType<FirstPersonController>();
                if (found == null) return;
                player = found.transform;
            }
            if (held)
            {
                float near = Nearest(player.position);
                if ((wakeRadius > 0f && near <= wakeRadius) || (hearRadius > 0f && near <= hearRadius && PlayerNoise.Loud)) Wake();
            }
            else if (settle && members.All(m => m == null || m.IsDead || m.Settled) && Nearest(player.position) > 30f) HoldAll();
        }

        private float Nearest(Vector3 point)
        {
            float best = float.MaxValue;
            foreach (MudCritter m in members)
            {
                if (m == null || m.IsDead || !m.gameObject.activeInHierarchy) continue;
                Vector3 d = m.transform.position - point;
                d.y = 0f;
                best = Mathf.Min(best, d.magnitude);
            }
            return best;
        }
    }

    /// <summary>
    /// Is the player loud right now? Driving, swinging or charging the laser, sprinting or in the air. The same idea as
    /// Silt's hearing (MudbenderOtter.Listen), for creatures that wake to noise.
    /// </summary>
    public static class PlayerNoise
    {
        private static FirstPersonController walker;
        private static CharacterController body;
        private static MiningLaser laser;

        public static bool Loud
        {
            get
            {
                if (DrunkDriving.Instance != null && DrunkDriving.Instance.InCar) return true;
                if (walker == null)
                {
                    walker = UnityEngine.Object.FindAnyObjectByType<FirstPersonController>();
                    if (walker == null) return false;
                    body = walker.GetComponent<CharacterController>();
                    laser = walker.GetComponentInChildren<MiningLaser>(true);
                }
                if (laser != null && (laser.IsSwinging || laser.IsCharging)) return true;
                if (walker.IsCrouched) return false;
                if (body == null) return false;
                Vector3 v = body.velocity;
                v.y = 0f;
                return v.magnitude > 5.5f || !body.isGrounded;
            }
        }
    }
}
