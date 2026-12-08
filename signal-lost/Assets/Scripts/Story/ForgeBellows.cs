using SignalLost.Player;
using UnityEngine;

namespace SignalLost.Story
{
    /// <summary>The gauss forge's bellows: after an attempt falls short, E heats the blank again (<see cref="ForgeBench.Reheat"/>).</summary>
    public sealed class ForgeBellows : MonoBehaviour, IInteractable
    {
        [SerializeField] private ForgeBench bench;
        [Tooltip("The leather bag, squashed for a moment on each pump.")]
        [SerializeField] private Transform bag;

        private Vector3 bagScale;
        private float squash;

        public string Prompt => CanInteract(null) ? "Pump the bellows" : "";

        private void Awake()
        {
            if (bag != null) bagScale = bag.localScale;
        }

        public bool CanInteract(PlayerInteractor player) => isActiveAndEnabled && bench != null && bench.NeedsHeat;

        public bool Interact(PlayerInteractor player)
        {
            if (!CanInteract(player)) return false;
            bench.Reheat();
            squash = 0.3f;
            return true;
        }

        private void Update()
        {
            if (bag == null || squash <= 0f) return;
            squash = Mathf.Max(0f, squash - Time.deltaTime);
            bag.localScale = Vector3.Scale(bagScale, new Vector3(1f, 1f - squash * 1.5f, 1f));
        }
    }
}
