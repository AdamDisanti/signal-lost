using System;
using SignalLost.Audio;
using SignalLost.Combat;
using SignalLost.Effects;
using SignalLost.Player;
using TMPro;
using UnityEngine;
using Random = UnityEngine.Random;

namespace SignalLost.Mudlands
{
    /// <summary>
    /// Quest "Three Gongs": a spirit gong on an island in Sinkmire Bog, its number (I, II, III) inscribed on the gong's
    /// face. E rings it (a long, deep note and a ripple) and wakes its guards (a group switched on when it rings); the
    /// story raises a section of the Spirit Road for each one. They ring in order. Out of turn, the gong only gives a
    /// dead thud and the story drops the road back into the bog: start again at I.
    /// 12-05: no light pillar over it any more. While the quest is on, the inscribed numeral glows softly (a slow
    /// breath until it's rung, steady after) with a small light on the gong's face; once the quest is over the numeral
    /// is just carved bronze.
    /// </summary>
    public sealed partial class SpiritGong : MonoBehaviour, IInteractable
    {
        [SerializeField] private GameObject guards;
        [SerializeField] private Transform disc;
        [Tooltip("Its number, 1-3: the gongs ring in this order.")]
        [SerializeField, Range(1, 3)] private int order = 1;
        private float rungAt = -10f, wobble = 12f;
        private TextMeshPro[] numerals = Array.Empty<TextMeshPro>();
        private Light glow;
        private float dim; // 1 right after a wrong ring, fading: the numeral gutters out for a moment

        // The disc in the disc part's space (MudProp's gong_disc): its centre 1.2 m under the pivot, its faces at z -0.04 and
        // +0.04, the boss on the +Z face out to z 0.065.
        private static readonly Vector3 DiscCentre = new Vector3(0f, -1.2f, 0f);
        private static readonly Color Carved = new Color(0.3f, 0.2f, 0.09f);

        /// <summary>Its quest is on (the story sets it).</summary>
        public bool Ready { get; set; }
        /// <summary>It's the one to ring now (the story sets it).</summary>
        public bool Next { get; set; }
        public bool Rung { get; private set; }
        public int Order => order;
        public event Action<SpiritGong> RungEvent;
        /// <summary>Rung out of turn.</summary>
        public event Action<SpiritGong> Missed;

        public void Configure(GameObject guardGroup, Transform gongDisc, int number = 1)
        {
            guards = guardGroup;
            disc = gongDisc;
            order = Mathf.Clamp(number, 1, 3);
            if (guards != null) guards.SetActive(false);
        }

        public static string Numeral(int number) => number == 1 ? "I" : number == 2 ? "II" : "III";

        public string Prompt => !Ready || Rung ? "" : "Ring the gong";
        public bool CanInteract(PlayerInteractor player) => isActiveAndEnabled && Ready && !Rung;

        public bool Interact(PlayerInteractor player)
        {
            if (!CanInteract(player)) return false;
            if (!Next)
            {
                // Out of turn: a dull, dead thud, the gong barely stirs, its numeral gutters. No words.
                rungAt = Time.time;
                wobble = 3f;
                dim = 1f;
                Sfx.PlayAt("crab_block", transform.position, 0.7f, 0.42f, 35f);
                Missed?.Invoke(this);
                return true;
            }
            Rung = true;
            rungAt = Time.time;
            wobble = 12f;
            Sfx.PlayAt("gong", transform.position, 1f, 1.1f - order * 0.08f, 160f); // each one a little lower
            ExpandingRing.Spawn(EffectMaterials.Additive(EffectMaterials.Look.Glow), transform.position + Vector3.up * 0.3f, 14f, 1.2f, 0.4f);
            ParticleBurst.Spawn(ParticleBurst.Kind.Sparks, DiscWorld + transform.forward * 0.1f, transform.forward, 18, 0.06f, 2.5f, 70f, SpiritRoad.Spirit);
            CameraShake.Add(0.2f);
            if (guards != null) guards.SetActive(true);
            RungEvent?.Invoke(this);
            return true;
        }

        /// <summary>Unrung again (the road fell back into the bog): ring them from I once more.</summary>
        public void Unring()
        {
            if (!Rung) return;
            Rung = false;
            dim = 1f;
        }

        private Vector3 DiscWorld => disc != null ? disc.TransformPoint(DiscCentre) : transform.position + Vector3.up * 1.75f;

        private void Start()
        {
            // The numeral, inscribed on both faces of the disc (on the disc, so it swings with it), above the boss.
            Transform holder = disc != null ? disc : transform;
            Vector3 face = disc != null ? DiscCentre + Vector3.up * 0.5f : new Vector3(0f, 2.25f, 0f);
            numerals = new TextMeshPro[2];
            for (int side = 0; side < 2; side++)
            {
                var go = new GameObject("Inscription") { hideFlags = HideFlags.DontSave };
                go.transform.SetParent(holder, false);
                go.transform.localPosition = face + new Vector3(0f, 0f, side == 0 ? 0.052f : -0.052f); // just proud of each face
                go.transform.localRotation = Quaternion.Euler(0f, side == 0 ? 180f : 0f, 0f);
                TextMeshPro text = go.AddComponent<TextMeshPro>();
                text.text = Numeral(order);
                text.fontSize = 4.6f;
                text.fontStyle = FontStyles.Bold;
                text.characterSpacing = 8f;
                text.alignment = TextAlignmentOptions.Center;
                text.rectTransform.sizeDelta = new Vector2(1f, 0.5f);
                text.color = Carved;
                numerals[side] = text;
            }
            glow = new GameObject("Gong Glow") { hideFlags = HideFlags.DontSave }.AddComponent<Light>();
            glow.transform.SetParent(holder, false);
            glow.transform.localPosition = face + Vector3.forward * 0.45f;
            glow.type = LightType.Point;
            glow.color = SpiritRoad.Spirit;
            glow.range = 2.6f;
            glow.intensity = 0f;
            glow.shadows = LightShadows.None;
        }

        private void Update()
        {
            float t = Time.time - rungAt;
            if (disc != null) disc.localRotation = Quaternion.Euler(Mathf.Sin(t * 18f) * wobble * Mathf.Exp(-t * 1.5f), 0f, 0f);
            dim = Mathf.MoveTowards(dim, 0f, Time.deltaTime * 0.7f);
            // Only while the quest is on: a slow breath before it's rung, steady once it is.
            float lit = !Ready ? 0f : Rung ? 0.75f : 0.3f + 0.2f * Mathf.Sin(Time.time * 1.6f + order);
            lit *= 1f - dim;
            Color color = Color.Lerp(Carved, SpiritRoad.Spirit, lit);
            foreach (TextMeshPro text in numerals) if (text != null) text.color = color;
            if (glow != null) glow.intensity = Mathf.MoveTowards(glow.intensity, lit * 0.35f, Time.deltaTime * 2f);
        }
    }
}
