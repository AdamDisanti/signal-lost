using System.Collections.Generic;
using SignalLost.Combat;
using UnityEngine;

namespace SignalLost.Scanner
{
    /// <summary>
    /// An enemy that hides under the ground in its own way (not through <see cref="EnemySignalSource.IsBuried"/>), so
    /// the Croak Pulse can find it: the Snorkel Eel swimming under the sand.
    /// </summary>
    public interface ICroakRevealable
    {
        /// <summary>True while it's out of sight underground.</summary>
        bool IsHiddenUnderground { get; }
    }

    /// <summary>
    /// The Croak Pulse scanner upgrade (the Chief Toad's gland, docs/upgrades.md): each croak shows every buried
    /// creature within <see cref="Radius"/> for <see cref="RevealSeconds"/>, with a glowing ring on the sand above it
    /// that follows it, and a soft ping where it is. Buried means an <see cref="EnemySignalSource"/> marked buried
    /// (anything using BurrowEmerge) or an <see cref="ICroakRevealable"/> that's underground. Creatures disguised as
    /// crystals are the Crystal Disruptor's job and are left alone. <see cref="ScannerController"/> calls
    /// <see cref="Pulse"/>.
    /// </summary>
    public static class CroakPulse
    {
        public const float Radius = 40f;
        public const float RevealSeconds = 5f;

        /// <summary>Croaks from <paramref name="from"/>. Returns how many buried creatures it revealed.</summary>
        public static int Pulse(Vector3 from)
        {
            SignalLost.Audio.Sfx.Play("croak_pulse", 0.8f, Random.Range(0.97f, 1.03f));
            var found = new HashSet<Transform>();
            foreach (EnemySignalSource source in Object.FindObjectsByType<EnemySignalSource>())
            {
                if (!source.IsBuried || !source.IsActive || source.GetComponentInParent<IScannerDisruptable>() != null) continue;
                Health health = source.GetComponentInParent<Health>();
                if (health != null && health.IsDead) continue;
                Transform body = health != null ? health.transform : source.transform;
                if (Near(body, from)) found.Add(body);
            }
            foreach (MonoBehaviour behaviour in Object.FindObjectsByType<MonoBehaviour>())
                if (behaviour is ICroakRevealable hidden && hidden.IsHiddenUnderground && Near(behaviour.transform, from))
                    found.Add(behaviour.transform);
            foreach (Transform body in found) CroakMarker.Show(body);
            return found.Count;
        }

        private static bool Near(Transform body, Vector3 from) => (body.position - from).sqrMagnitude <= Radius * Radius;
    }

    /// <summary>The glowing ring the Croak Pulse puts on the ground above a buried creature. It follows it, then fades.</summary>
    public sealed class CroakMarker : MonoBehaviour
    {
        private static readonly Color Glow = new Color(0.45f, 0.95f, 0.45f, 0.85f); // the toad's green
        private static readonly Dictionary<Transform, CroakMarker> Shown = new Dictionary<Transform, CroakMarker>();

        private Transform body;
        private SignalLost.Finale.Telegraph ring;
        private float until;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Shown.Clear();

        public static void Show(Transform body)
        {
            if (body == null) return;
            if (!Shown.TryGetValue(body, out CroakMarker marker) || marker == null)
            {
                marker = new GameObject("Croak Marker").AddComponent<CroakMarker>();
                marker.body = body;
                marker.ring = SignalLost.Finale.Telegraph.Spawn(SignalLost.Finale.Telegraph.Shape.Disc, Ground(body.position),
                    Quaternion.identity, new Vector2(1.6f, 0f), Glow);
                marker.ring.transform.SetParent(marker.transform, true);
                Shown[body] = marker;
            }
            marker.until = Time.time + CroakPulse.RevealSeconds;
            SignalLost.Effects.ParticleBurst.Spawn(SignalLost.Effects.ParticleBurst.Kind.Sand, Ground(body.position) + Vector3.up * 0.2f,
                Vector3.up, 14, 0.5f, 3f, 40f);
            SignalLost.Audio.Sfx.PlayAt("scanner_ping", body.position + Vector3.up, 0.5f, 0.7f, CroakPulse.Radius + 10f);
        }

        private void Update()
        {
            if (body == null || Time.time >= until)
            {
                if (body != null && Shown.TryGetValue(body, out CroakMarker marker) && marker == this) Shown.Remove(body);
                Destroy(gameObject);
                return;
            }
            if (ring == null) return;
            ring.transform.position = Ground(body.position) + Vector3.up * 0.07f;
            ring.Progress = Mathf.Repeat(Time.time * 1.2f, 1f); // a ring pulsing outward, like sonar
        }

        private static Vector3 Ground(Vector3 point) =>
            Physics.Raycast(point + Vector3.up * 6f, Vector3.down, out RaycastHit hit, 20f, ~0, QueryTriggerInteraction.Ignore)
                ? hit.point : point;
    }
}
