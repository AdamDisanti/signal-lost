using SignalLost.Player;
using UnityEngine;

namespace SignalLost.Story
{
    /// <summary>
    /// One loose part of Vrenn's wrecked Skimmer (docs/desert-revamp.md; the go-kart's parts until the 12-05 space rework).
    /// It starts where the crash threw it (<see cref="Scattered"/>): during the salvage stage the player picks it up (E) and
    /// it goes to its spot on the tarp by the hull (its rest pose). In the timed build the player carries it from there to
    /// the hull, where <see cref="PitCrewTryout"/> fits it to its socket. A lift pod carries its five bolts as children
    /// named "Nut". (The kinds keep the go-kart's names: FrontWheel is a bow pod, RearWheel a side thruster (12-07), RearAxle the
    /// thrust manifold, Engine the ion drive, Seat the saddle, Steering the control yoke.)
    /// </summary>
    public sealed class KartPart : MonoBehaviour, IInteractable
    {
        public enum Kind { RearAxle, Engine, Seat, Steering, FrontWheel, RearWheel }

        [SerializeField] private Kind kind;
        [SerializeField] private string label = "part";
        [SerializeField] private PitCrewTryout tryout;
        [Tooltip("Thrown round the crash site until it's collected (12-05).")]
        [SerializeField] private bool scattered;
        [SerializeField] private Vector3 scatterPosition;
        [SerializeField] private Quaternion scatterRotation = Quaternion.identity;

        public Kind PartKind => kind;
        public string Label => label;
        public bool IsWheel => kind == Kind.FrontWheel || kind == Kind.RearWheel;
        public bool Fitted { get; set; }
        /// <summary>Whether it starts out thrown round the crash site.</summary>
        public bool Scattered => scattered;
        /// <summary>Found and laid on the tarp (always true for a part that was never scattered).</summary>
        public bool Collected { get; private set; }
        public Vector3 RestPosition { get; private set; }
        public Quaternion RestRotation { get; private set; }
        public Vector3 ScatterPosition => scatterPosition;

        public string Prompt
        {
            get
            {
                if (tryout == null) return "";
                if (tryout.CanCollect(this)) return "Salvage the " + label;
                return tryout.CanPickUp(this) ? (tryout.Carried != null ? "Swap for the " : "Pick up the ") + label : "";
            }
        }

        public bool CanInteract(PlayerInteractor player) => tryout != null && (tryout.CanCollect(this) || tryout.CanPickUp(this));
        public bool Interact(PlayerInteractor player) => tryout != null && (tryout.CanCollect(this) ? tryout.Collect(this) : tryout.PickUp(this, player));

        public void Configure(Kind partKind, string partLabel, PitCrewTryout owner)
        {
            kind = partKind;
            label = partLabel;
            tryout = owner;
        }

        private void Awake()
        {
            RestPosition = transform.position;
            RestRotation = transform.rotation;
            Collected = !scattered;
            if (scattered) transform.SetPositionAndRotation(scatterPosition, scatterRotation);
        }

        /// <summary>Found: it goes to its spot on the tarp.</summary>
        public void MarkCollected()
        {
            Collected = true;
            if (!Fitted) transform.SetPositionAndRotation(RestPosition, RestRotation);
        }

        public void SetCollidable(bool on)
        {
            foreach (Collider c in GetComponentsInChildren<Collider>(true)) c.enabled = on;
        }
    }
}
