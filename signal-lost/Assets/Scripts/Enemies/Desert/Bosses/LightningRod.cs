using System.Collections;
using System.Collections.Generic;
using SignalLost.Audio;
using SignalLost.Combat;
using SignalLost.Effects;
using UnityEngine;

namespace SignalLost.Enemies.Desert
{
    /// <summary>
    /// A derrick pylon with a capacitor on top (docs/desert-boss-rework.md): Pitchclaw's lightning charges it. Shoot the
    /// capacitor while it glows and the boss is within reach, and the stored bolt hits the boss: heavy damage and a stagger.
    /// </summary>
    public sealed class LightningRod : MonoBehaviour
    {
        [SerializeField] private Transform tip;
        [SerializeField] private Health capacitor;
        [SerializeField] private Renderer glow;
        [SerializeField] private Material arcMaterial;
        [SerializeField, Min(1f)] private float reach = 14f;
        [SerializeField, Min(0f)] private float boltDamage = 90f;
        [SerializeField] private Color charged = new Color(0.35f, 0.95f, 1f);

        private Material glowMat;
        private float nextIdleArc;

        public bool Charged { get; private set; }
        public Vector3 Tip => tip != null ? tip.position : transform.position + Vector3.up * 8f;

        private void Awake()
        {
            if (glow != null)
            {
                glowMat = new Material(glow.sharedMaterial) { name = "Capacitor (live)" };
                glowMat.EnableKeyword("_EMISSION");
                glow.sharedMaterial = glowMat;
            }
            if (capacitor != null)
            {
                capacitor.HideReadout = true;
                capacitor.Invulnerable = true; // never breaks: a hit only triggers it (Blocked reports it)
                capacitor.Blocked += OnShot;
            }
            Show();
        }

        public void Charge()
        {
            if (Charged) return;
            Charged = true;
            Show();
            Sfx.PlayAt("magic_charge", Tip, 0.8f, 1.4f, 40f);
        }

        public void Drain()
        {
            Charged = false;
            Show();
        }

        private void Show()
        {
            if (glowMat == null) return;
            // Dark iron until charged (12-07: no idle glow, it read as a stray blue ball).
            glowMat.SetColor("_EmissionColor", Charged ? charged * 5f : Color.black);
        }

        private void OnShot(Health _, float amount, GameObject source)
        {
            if (!Charged || source == null || source.GetComponentInParent<DuelBoss>() != null) return;
            Pitchclaw boss = null;
            foreach (Pitchclaw p in FindObjectsByType<Pitchclaw>(FindObjectsSortMode.None))
                if (!p.IsDead && Vector3.Distance(p.transform.position, transform.position) < reach + 6f) boss = p;
            Drain();
            if (boss == null || Vector3.Distance(boss.transform.position, transform.position) > reach)
            {
                // Wasted: it earths into the sand.
                LightningBolt.Strike(arcMaterial, charged, Tip, BossFx.Ground(transform.position + Random.insideUnitSphere * 3f), 0.5f, 0.3f);
                MiniBossHud.Message("Too far: get Pitchclaw near the rod first.", new Color(0.7f, 0.9f, 1f), 2f);
                return;
            }
            LightningBolt.Strike(arcMaterial, charged, Tip, boss.transform.position + Vector3.up * 2.5f, 0.9f, 0.45f);
            Sfx.PlayAt("car_explode", boss.transform.position, 1f, 0.7f, 80f);
            boss.RodStrike(boltDamage, source);
        }

        private void Update()
        {
            if (!Charged || Time.time < nextIdleArc) return;
            nextIdleArc = Time.time + Random.Range(0.15f, 0.4f);
            LightningBolt.Strike(arcMaterial, charged, Tip, Tip + Random.insideUnitSphere * 1.3f, 0.07f, 0.12f, false);
        }
    }
}
