using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using SignalLost.Audio;
using SignalLost.Combat;
using SignalLost.Effects;
using SignalLost.Enemies;
using SignalLost.Inventory;
using SignalLost.Player;
using SignalLost.UI;
using UnityEngine;
using Random = UnityEngine.Random;

namespace SignalLost.Mudlands
{
    /// <summary>
    /// The line at the Bayou DMV (quest "The Written Test", 12-06, docs/mudlands.md section 4). A long queue of the
    /// locals stands in front of Speedy's window, and it never moves. Walk up to the window past them (or hit one, or
    /// drive into them) and the whole line turns on you: "NO CUTTING!". Beat them all and the window is yours. Fail the
    /// test and Speedy throws you to the back (<see cref="ThrowToBack"/>), and the line comes running back out of the
    /// school to form up again (<see cref="Form"/>), so it's another fight before the retake. The ones who come back
    /// drop no scrap, so the line can't be farmed. Walk away mid-fight and they go back to their places and wait.
    /// </summary>
    public sealed class DmvLine : MonoBehaviour
    {
        [Tooltip("Who stands in line, front to back (creature prefabs).")]
        [SerializeField] private GameObject[] members = Array.Empty<GameObject>();
        [Tooltip("Their places, front to back (same length).")]
        [SerializeField] private Transform[] spots = Array.Empty<Transform>();
        [Tooltip("The window: walking up to it past the line is cutting.")]
        [SerializeField] private Transform window;
        [Tooltip("Where Speedy throws you when you fail.")]
        [SerializeField] private Transform back;
        [Tooltip("The school's door: the line runs back out of it after you fail.")]
        [SerializeField] private Transform door;
        [SerializeField] private CombatZone zone;
        [SerializeField, Min(0.5f)] private float cutRadius = 3f;

        private static readonly string[] Waiting = { "...", "ugh", "zzz", "*sigh*", "#47", "#212", "#9", "hmph", "any day now", "~hum~" };
        private static readonly string[] Angry = { "HEY!", "NO CUTTING!", "BACK OF THE LINE!", "WE WAS HERE FIRST!", "!!" };

        private readonly List<MudCritter> line = new List<MudCritter>();
        private bool held, forming;
        private float nextCheck;
        private Transform player;

        /// <summary>Someone is still in line (alive).</summary>
        public bool Standing => line.Any(m => m != null && !m.IsDead);
        /// <summary>Nobody's left: the window is free.</summary>
        public bool Clear => !forming && !Standing;
        public int Count => line.Count(m => m != null && !m.IsDead);
        /// <summary>The line turned on the player (cut, or hit).</summary>
        public event Action Cut;
        /// <summary>The last of them is down.</summary>
        public event Action Cleared;

        public void Configure(GameObject[] who, Transform[] places, Transform frontWindow, Transform backOfLine, Transform schoolDoor, CombatZone fight)
        {
            members = who;
            spots = places;
            window = frontWindow;
            back = backOfLine;
            door = schoolDoor;
            zone = fight;
        }

        private void Start() => Form(false);

        /// <summary>
        /// Lines everyone up: on the spot (the start), or out of the school's door, running to their places, one after
        /// another (after a fail; these drop no scrap).
        /// </summary>
        public void Form(bool fromDoor)
        {
            if (forming) return;
            StartCoroutine(FormRoutine(fromDoor));
        }

        private IEnumerator FormRoutine(bool fromDoor)
        {
            forming = true;
            line.RemoveAll(m => m == null || m.IsDead);
            held = true;
            for (int i = 0; i < Mathf.Min(members.Length, spots.Length); i++)
            {
                if (members[i] == null || spots[i] == null) continue;
                Vector3 from = fromDoor && door != null ? door.position + new Vector3(Random.Range(-0.6f, 0.6f), 0f, Random.Range(-0.6f, 0.6f)) : spots[i].position;
                Vector3 facing = window != null ? window.position - spots[i].position : spots[i].forward;
                if (i > 0) facing = spots[i - 1].position - spots[i].position; // each faces the back of the one in front
                GameObject go = Instantiate(members[i], from, Quaternion.LookRotation(Flat(fromDoor ? spots[i].position - from : facing)), transform);
                go.name = members[i].name;
                var critter = go.GetComponent<MudCritter>();
                if (critter == null) { Destroy(go); continue; }
                if (zone != null) critter.Territory.Zone = zone;
                if (fromDoor && go.TryGetComponent(out ScrapDropper scrap)) scrap.enabled = false; // the line can't be farmed
                critter.Hold(spots[i].position, facing, Waiting, new Color(0.8f, 0.82f, 0.85f));
                critter.Disturbed += OnDisturbed;
                line.Add(critter);
                if (fromDoor)
                {
                    ParticleBurst.Spawn(ParticleBurst.Kind.Smoke, from + Vector3.up * 0.5f, Vector3.up, 6, 0.4f, 2f, 50f, new Color(0.5f, 0.45f, 0.4f, 0.6f));
                    yield return new WaitForSeconds(0.12f);
                }
            }
            forming = false;
        }

        private static Vector3 Flat(Vector3 v)
        {
            v.y = 0f;
            return v.sqrMagnitude > 0.001f ? v.normalized : Vector3.forward;
        }

        private void OnDisturbed(MudCritter _) => TurnOnPlayer();

        /// <summary>Everyone in line lets go and comes for the player.</summary>
        public void TurnOnPlayer()
        {
            if (!held) return;
            held = false;
            foreach (MudCritter m in line)
            {
                if (m == null || m.IsDead) continue;
                m.Release();
                Emote.Show(m.transform, Angry[Random.Range(0, Angry.Length)], new Color(1f, 0.45f, 0.35f), 1.7f, 1.6f, 4f);
            }
            Sfx.EnemyAlert(window != null ? window.position : transform.position);
            Cut?.Invoke();
        }

        private void Update()
        {
            if (Time.time < nextCheck) return;
            nextCheck = Time.time + 0.2f;
            if (forming) return;
            if (!Standing)
            {
                if (line.Count > 0)
                {
                    line.Clear();
                    Cleared?.Invoke();
                }
                return;
            }
            if (player == null)
            {
                var found = FindAnyObjectByType<FirstPersonController>();
                if (found == null) return;
                player = found.transform;
            }
            if (held)
            {
                if (window != null && FlatDistance(player.position, window.position) <= cutRadius) TurnOnPlayer();
                return;
            }
            // Walked off mid-fight: once they're all back in their places, they wait again.
            float far = zone != null ? zone.Radius * 2.2f : 30f;
            if (FlatDistance(player.position, transform.position) > far && line.All(m => m == null || m.IsDead || m.Settled))
            {
                held = true;
                for (int i = 0; i < line.Count; i++)
                {
                    MudCritter m = line[i];
                    if (m == null || m.IsDead) continue;
                    m.Hold(m.HoldSpot, window != null ? window.position - m.HoldSpot : m.transform.forward, Waiting, new Color(0.8f, 0.82f, 0.85f));
                }
            }
        }

        private static float FlatDistance(Vector3 a, Vector3 b)
        {
            Vector3 d = a - b;
            d.y = 0f;
            return d.magnitude;
        }

        /// <summary>Speedy throws the player to the back of the line: an arc through the air, landing facing the window.</summary>
        public void ThrowToBack(Transform who)
        {
            if (who == null || back == null) return;
            StartCoroutine(Throw(who));
        }

        private IEnumerator Throw(Transform who)
        {
            var walker = who.GetComponent<FirstPersonController>();
            var body = who.GetComponent<CharacterController>();
            DialogueUi.Current?.CloseAll();
            if (walker != null) walker.enabled = false;
            if (body != null) body.enabled = false;
            Vector3 from = who.position, to = back.position;
            float apex = Mathf.Max(from.y, to.y) + 4f;
            Sfx.PlayAt("chain_swish", from, 1f, 0.8f, 30f);
            CameraShake.Add(0.3f);
            // The view turns to face the window and levels out during the flight, so nothing snaps on landing (12-06).
            Quaternion turnFrom = who.rotation;
            Quaternion turnTo = window != null ? Quaternion.LookRotation(Flat(window.position - to)) : turnFrom;
            float pitchFrom = walker != null ? walker.Pitch : 0f;
            const float time = 1.1f;
            for (float t = 0f; t < time; t += Time.deltaTime)
            {
                float k = t / time;
                Vector3 p = Vector3.Lerp(from, to, k);
                p.y = Mathf.Lerp(from.y, to.y, k) + (apex - Mathf.Max(from.y, to.y)) * 4f * k * (1f - k);
                who.position = p;
                float ease = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(k / 0.85f));
                who.rotation = Quaternion.Slerp(turnFrom, turnTo, ease);
                if (walker != null) walker.Pitch = Mathf.Lerp(pitchFrom, 0f, ease);
                yield return null;
            }
            who.position = to;
            who.rotation = turnTo;
            if (walker != null) walker.Pitch = 0f;
            ParticleBurst.Spawn(ParticleBurst.Kind.Sand, to, Vector3.up, 24, 0.6f, 3f, 70f, new Color(0.35f, 0.27f, 0.2f, 0.8f));
            Sfx.PlayAt("mud_splat", to, 1f, 0.8f, 30f);
            CameraShake.Add(0.25f);
            if (body != null) body.enabled = true;
            if (walker != null)
            {
                walker.ResetMotion();
                walker.enabled = true;
            }
        }
    }
}
