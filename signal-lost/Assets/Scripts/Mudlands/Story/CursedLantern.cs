using System;
using SignalLost.Audio;
using SignalLost.Combat;
using SignalLost.Effects;
using UnityEngine;
using Random = UnityEngine.Random;

namespace SignalLost.Mudlands
{
    /// <summary>
    /// Quests "Lights Out": a cursed lantern burning green. The road ones stand on poles: shoot them out, or ram the
    /// pole with the car. The hex lanterns (the second quest) burn on rooftops and the windmill, out of the car's reach:
    /// they only appear when the curse jumps to them (<see cref="Reveal"/>), and have to be shot down. Its glow is the
    /// lantern's own: a small green flame in an iron cage that flickers (12-05; it used to throw a tall beam over the
    /// trees while its quest was on). It breaks with a shriek and releases the creatures it was holding (a group switched
    /// on); a hex lantern's guards turn up with it instead.
    /// </summary>
    [RequireComponent(typeof(Destructible))]
    public sealed partial class CursedLantern : MonoBehaviour
    {
        [SerializeField] private GameObject released;
        [Tooltip("A rooftop hex lantern: hidden until revealed, bigger beam.")]
        [SerializeField] private bool hex;
        [Tooltip("Height of the flame above the pivot (the pole lantern's is 3.8 m).")]
        [SerializeField] private float flameHeight = 3.8f;
        private Destructible pole;
        private Light flame;
        private float flameIntensity, flameRange, flicker, nextWisp;

        public bool Ready { get; set; }
        public bool Out { get; private set; }
        public bool Hex => hex;
        /// <summary>Its quest is on: the flame burns a little brighter.</summary>
        public bool Beacon { get; set; }
        public event Action<CursedLantern> PutOut;

        public void Configure(GameObject group, bool rooftop = false, float flame = 3.8f)
        {
            released = group;
            hex = rooftop;
            flameHeight = flame;
            if (released != null) released.SetActive(false);
        }

        private void Awake()
        {
            pole = GetComponent<Destructible>();
            pole.Broken += OnBroken;
        }

        private void Start() => flicker = Random.value * 10f;

        private Vector3 Flame => transform.position + transform.up * flameHeight * transform.lossyScale.y;

        /// <summary>The curse jumps here (a hex lantern appears, burning).</summary>
        public void Reveal()
        {
            if (Out) return;
            gameObject.SetActive(true);
            Beacon = true;
            if (released != null) released.SetActive(true); // its guards turn up with it
            ParticleBurst.Spawn(ParticleBurst.Kind.Mist, Flame, Vector3.up, 60, 1.4f, 6f, 80f, new Color(0.5f, 1f, 0.4f, 0.8f));
            ParticleBurst.Spawn(ParticleBurst.Kind.Sparks, Flame, Vector3.up, 50, 0.12f, 8f, 80f, MudPalette.Curse);
            Sfx.PlayAt("cackle", Flame, 1f, 1.2f, 200f);
        }

        private float dousedUntil;

        /// <summary>
        /// 12-06: put out for a moment but not broken (its lamplighter is still about, <see cref="Keepers"/>): the flame
        /// dies in a hiss of green smoke and flickers back after <paramref name="seconds"/>.
        /// </summary>
        public void Douse(float seconds)
        {
            if (Out) return;
            dousedUntil = Time.time + seconds;
            ParticleBurst.Spawn(ParticleBurst.Kind.Mist, Flame, Vector3.up, 24, 0.6f, 3f, 70f, new Color(0.45f, 0.7f, 0.4f, 0.7f));
            Sfx.PlayAt("electric_sizzle", Flame, 0.6f, 0.7f, 40f);
        }

        private bool Doused => Time.time < dousedUntil;

        private void OnBroken(Destructible _)
        {
            if (Out) return;
            Out = true;
            Vector3 top = Flame;
            ParticleBurst.Spawn(ParticleBurst.Kind.Mist, top, Vector3.zero, 50, 1f, 5f, 80f, new Color(0.5f, 1f, 0.4f, 0.8f));
            ParticleBurst.Spawn(ParticleBurst.Kind.Sparks, top, Vector3.zero, 30, 0.1f, 6f, 80f, new Color(0.5f, 1f, 0.4f));
            Sfx.PlayAt("cackle", top, 1f, 1.6f, 60f);
            if (flame != null) flame.enabled = false;
            if (released != null && !hex)
            {
                released.SetActive(true);
                StartCoroutine(Burst());
            }
            PutOut?.Invoke(this);
        }

        // The freed creatures spring out of the ground in a puff of green, a frame after waking (once they have started).
        private System.Collections.IEnumerator Burst()
        {
            yield return null;
            foreach (MudCritter critter in released.GetComponentsInChildren<MudCritter>())
            {
                Vector3 away = critter.transform.position - transform.position;
                away.y = 0f;
                ParticleBurst.Spawn(ParticleBurst.Kind.Mist, critter.transform.position, Vector3.up, 14, 0.8f, 3f, 70f, new Color(0.5f, 1f, 0.4f, 0.6f));
                critter.Launch(away.normalized * 2.5f + Vector3.up * 6f, Random.Range(-360f, 360f));
            }
        }

        private void Update()
        {
            if (Out) return;
            if (flame == null)
            {
                // The prop builds its model (and the lamp in it) when it wakes; pick the lamp up once it's there.
                flame = GetComponentInChildren<Light>(true);
                if (flame != null) { flameIntensity = flame.intensity; flameRange = flame.range; }
            }
            if (flame != null)
            {
                // A guttering flame: two slow waves and a quick shiver, never quite steady.
                float t = Time.time + flicker;
                float wave = 0.82f + 0.1f * Mathf.Sin(t * 2.3f) + 0.06f * Mathf.Sin(t * 5.7f) + 0.05f * (Mathf.PerlinNoise(t * 9f, flicker) - 0.5f);
                // 12-06 (Christian: "make them obvious"): while its quest is on it burns big and bright green.
                flame.intensity = flameIntensity * wave * (Beacon ? 2.6f : 0.75f);
                flame.range = Beacon ? Mathf.Max(flameRange, 12f) : flameRange;
                flame.enabled = !Doused;
            }
            if (Beacon && !Doused && Time.time >= nextWisp)
            {
                // A plume of green curse-smoke rising off the cage, seen from down the road.
                nextWisp = Time.time + 0.18f;
                ParticleBurst.Spawn(ParticleBurst.Kind.Mist, Flame + Vector3.up * 0.2f, Vector3.up, 2, 0.55f, 1.6f, 20f, new Color(0.45f, 1f, 0.35f, 0.55f));
                ParticleBurst.Spawn(ParticleBurst.Kind.Sparks, Flame, Vector3.up, 2, 0.06f, 1.2f, 50f, new Color(0.55f, 1f, 0.4f));
            }
            if (Doused || Random.value > (hex ? 0.06f : 0.03f)) return;
            ParticleBurst.Spawn(ParticleBurst.Kind.Sparks, Flame + Vector3.up * 0.15f, Vector3.up, 1, 0.04f, 0.4f, 30f, new Color(0.5f, 1f, 0.4f));
        }
    }
}
