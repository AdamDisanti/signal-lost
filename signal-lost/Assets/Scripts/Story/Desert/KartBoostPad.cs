using UnityEngine;

namespace SignalLost.Story
{
    /// <summary>
    /// A boost pad on the Speedway's circuit (docs/desert-revamp.md, 12-05: "structural variety" on the track): glowing
    /// chevrons that kick a driven go-kart forward (along the pad's forward) and lift its top speed for a moment. A trigger
    /// box over the chevrons; the kart's rigidbody sets it off.
    /// </summary>
    [RequireComponent(typeof(BoxCollider))]
    public sealed class KartBoostPad : MonoBehaviour
    {
        [SerializeField, Min(0f)] private float kick = 9f;
        [SerializeField, Min(0.1f)] private float seconds = 1.6f;
        [Tooltip("The chevrons, flashed bright as a kart goes over.")]
        [SerializeField] private Renderer chevrons;

        private float flashUntil;
        private Material flash;
        private Color baseColour;

        public int Uses { get; private set; }

        private void Reset() => GetComponent<BoxCollider>().isTrigger = true;

        private void OnTriggerEnter(Collider other)
        {
            KartVehicle kart = other.GetComponentInParent<KartVehicle>();
            if (kart == null || !kart.Boost(transform.forward, kick, seconds)) return;
            Uses++;
            flashUntil = Time.time + 0.4f;
        }

        private void Update()
        {
            if (chevrons == null) return;
            if (flash == null)
            {
                // The glowing chevrons' material (the plate's others stay as they are).
                Material[] mats = chevrons.materials;
                foreach (Material m in mats) if (m.name.Contains("Boost")) flash = m;
                if (flash == null) { enabled = false; return; }
                baseColour = flash.color;
            }
            // A chase of light along the chevrons, white-hot just after a kart's been over.
            float k = Time.time < flashUntil ? 1f : 0.25f + 0.25f * Mathf.Sin(Time.time * 6f);
            Color c = Color.Lerp(baseColour, Color.white, k * 0.6f);
            flash.color = c;
            if (flash.HasProperty("_BaseColor")) flash.SetColor("_BaseColor", c);
        }

        /// <summary>Tests: as if the kart drove over it.</summary>
        public bool TriggerForTests(KartVehicle kart) => kart != null && kart.Boost(transform.forward, kick, seconds);
    }
}
