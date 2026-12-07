using UnityEngine;
using UnityEngine.UI;

namespace SignalLost.Scanner
{
    /// <summary>
    /// The in-hand scanner's display: the signal-strength bar, and above it the arrow pointing at the current target
    /// (a quest signal first, else the nearest creature). The arrow was taken off on 10-23; Adam's playtest (12-07) put
    /// it back on top of the scanner, with the bar kept as it was.
    /// </summary>
    public sealed class ScannerHud : MonoBehaviour
    {
        [SerializeField] private ScannerController scanner;
        [SerializeField] private ScannerToggle scannerToggle;
        [Tooltip("What 'ahead' is for the arrow (the scanner's own transform).")]
        [SerializeField] private Transform compassReference;
        [SerializeField] private CanvasGroup hud;
        [Tooltip("The arrow on top of the scanner, turned to point at the target.")]
        [SerializeField] private RectTransform directionArrow;
        [SerializeField] private Slider strengthMeter;

        private void Update()
        {
            bool scannerRaised = scannerToggle != null && scannerToggle.IsRaised;

            hud.alpha = scannerRaised ? 1f : 0f;
            hud.interactable = scannerRaised;
            hud.blocksRaycasts = scannerRaised;

            if (!scannerRaised)
            {
                if (directionArrow != null) directionArrow.gameObject.SetActive(false);
                strengthMeter.value = 0f;
                return;
            }

            strengthMeter.value = scanner.SignalStrength01;
            UpdateArrow();
        }

        private void UpdateArrow()
        {
            if (directionArrow == null) return;
            Transform ahead = compassReference != null ? compassReference : transform;
            Vector3 forward = Vector3.ProjectOnPlane(ahead.forward, Vector3.up);
            Vector3 targetDirection = Vector3.ProjectOnPlane(scanner.DirectionToTarget, Vector3.up);
            bool show = scanner.CurrentTarget != null && scanner.enabled && forward.sqrMagnitude > 0.001f && targetDirection.sqrMagnitude > 0.001f;
            directionArrow.gameObject.SetActive(show);
            if (!show) return;
            float angle = Vector3.SignedAngle(forward, targetDirection, Vector3.up);
            directionArrow.localRotation = Quaternion.Euler(0f, 0f, -angle);
        }
    }
}
