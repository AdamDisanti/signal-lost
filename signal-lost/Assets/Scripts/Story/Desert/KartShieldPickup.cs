using System;
using SignalLost.Audio;
using SignalLost.Effects;
using UnityEngine;

namespace SignalLost.Story
{
    /// <summary>
    /// A shield recovery pickup on the Speedway (docs/desert-revamp.md, 12-05; Lawson: "a shield recovery pickup on the
    /// track that periodically respawns"): a glowing shield cell spinning over a pad. Drive the kart through it and it
    /// puts armour back (not past full; at full it's left for later). Taken, the cell is gone until it respawns a while
    /// later with a flash. Only the kart can take it.
    /// </summary>
    public sealed class KartShieldPickup : MonoBehaviour
    {
        [Tooltip("The floating shield cell (hidden while it respawns).")]
        [SerializeField] private Transform cell;
        [SerializeField, Min(1f)] private float amount = 140f;
        [SerializeField, Min(1f)] private float respawnSeconds = 20f;
        [SerializeField, Min(0.5f)] private float reach = 2.4f;

        public bool Ready { get; private set; } = true;
        public int Taken { get; private set; }
        public float RespawnSeconds => respawnSeconds;
        public static event Action<KartShieldPickup, float> Collected;

        private float readyAt, nextFullWarning;
        private Vector3 cellHome;
        private Light glow;
        private static readonly Color Glow = new Color(0.35f, 0.9f, 1f);

        private void Start()
        {
            if (cell != null) cellHome = cell.localPosition;
            glow = new GameObject("Shield Glow").AddComponent<Light>();
            glow.transform.SetParent(transform, false);
            glow.transform.localPosition = cellHome + Vector3.up * 0.2f;
            glow.type = LightType.Point;
            glow.color = Glow;
            glow.range = 7f;
            glow.intensity = 2.5f;
            glow.shadows = LightShadows.None;
        }

        private void Update()
        {
            if (!Ready)
            {
                if (Time.time >= readyAt) Respawn();
                return;
            }
            if (cell != null)
            {
                cell.localPosition = cellHome + Vector3.up * (Mathf.Sin(Time.time * 2.2f) * 0.18f);
                cell.Rotate(Vector3.up, 90f * Time.deltaTime, Space.World);
            }
            if (glow != null) glow.intensity = 2.2f + Mathf.Sin(Time.time * 5f) * 0.5f;
            KartVehicle kart = KartVehicle.Driving;
            if (kart == null) return;
            Vector3 d = kart.transform.position - transform.position;
            if (Mathf.Abs(d.y) < 3f && new Vector2(d.x, d.z).magnitude < reach) TryCollect(kart);
        }

        /// <summary>The kart drives through: armour back (if it's not full). Returns how much.</summary>
        public float TryCollect(KartVehicle kart)
        {
            if (!Ready || kart == null) return 0f;
            if (kart.Armour >= kart.MaxArmour - 0.5f)
            {
                if (Time.time >= nextFullWarning)
                {
                    nextFullWarning = Time.time + 3f;
                    SignalLost.Enemies.Desert.MiniBossHud.Message("Shields full: save it for later", Glow, 1.2f);
                }
                return 0f;
            }
            float gained = kart.Repair(amount);
            Ready = false;
            Taken++;
            readyAt = Time.time + respawnSeconds;
            if (cell != null) cell.gameObject.SetActive(false);
            if (glow != null) glow.enabled = false;
            Vector3 at = transform.position + Vector3.up * 1.2f;
            ParticleBurst.Spawn(ParticleBurst.Kind.Sparks, at, Vector3.up, 30, 0.15f, 7f, 80f, Glow);
            Sfx.PlayAt("scanner_ping", at, 0.9f, 1.4f, 30f);
            SignalLost.Enemies.Desert.MiniBossHud.Message($"+{gained:0} SHIELD", Glow, 1.4f);
            Collected?.Invoke(this, gained);
            return gained;
        }

        private void Respawn()
        {
            Ready = true;
            if (cell != null) cell.gameObject.SetActive(true);
            if (glow != null) glow.enabled = true;
            ParticleBurst.Spawn(ParticleBurst.Kind.Sparks, transform.position + Vector3.up * 1.2f, Vector3.up, 16, 0.12f, 4f, 90f, Glow);
            Sfx.PlayAt("scanner_ping", transform.position, 0.5f, 1.8f, 25f);
        }

        /// <summary>Tests: respawn now.</summary>
        public void RespawnForTests() => readyAt = Time.time;
    }
}
