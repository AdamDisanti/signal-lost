using SignalLost.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SignalLost.Scanner
{
    /// <summary>
    /// The scanner while driving (Adam, 12-07): the in-hand scanner is put away in the car, so a small panel at the bottom
    /// right of the HUD shows what it would: an arrow to the current target (the quest first, else the nearest creature)
    /// and the signal-strength bar. No beeps (the scanner's audio only plays while it's raised). Shown by
    /// <see cref="SignalLost.Mudlands.DrunkDriving"/> from getting in to getting out.
    /// </summary>
    public sealed class CarScannerHud : MonoBehaviour
    {
        private static CarScannerHud instance;
        private static Sprite arrowSprite;

        private ScannerController scanner;
        private CanvasGroup group;
        private RectTransform arrow;
        private Image fill;
        private TextMeshProUGUI status;

        /// <summary>The panel is up (tests).</summary>
        public static bool Showing => instance != null && instance.scanner != null && instance.group.alpha > 0.5f;
        /// <summary>The arrow's turn, degrees clockwise from straight up (tests).</summary>
        public static float ArrowAngle => instance != null && instance.arrow != null ? -instance.arrow.localEulerAngles.z : 0f;

        public static void Show(ScannerController scanner)
        {
            if (scanner == null) return;
            if (instance == null)
            {
                Canvas canvas = UiTheme.CreateCanvas("Car Scanner HUD", 32);
                DontDestroyOnLoad(canvas.gameObject);
                instance = canvas.gameObject.AddComponent<CarScannerHud>();
                instance.Build((RectTransform)canvas.transform);
            }
            if (instance.scanner != null && instance.scanner != scanner) instance.scanner.HudScan = false;
            instance.scanner = scanner;
            scanner.HudScan = true;
            instance.group.alpha = 1f;
        }

        public static void Hide()
        {
            if (instance == null) return;
            if (instance.scanner != null) instance.scanner.HudScan = false;
            instance.scanner = null;
            instance.group.alpha = 0f;
        }

        private void Build(RectTransform root)
        {
            Image panel = UiTheme.Panel("Scanner", root, UiTheme.PanelColor, UiTheme.Edge, 1.2f);
            RectTransform box = UiTheme.Place(panel.rectTransform, new Vector2(1f, 0f), new Vector2(1f, 0f),
                new Vector2(-28f, GameHud.BottomReserved + 12f), new Vector2(230f, 176f));
            group = panel.gameObject.AddComponent<CanvasGroup>();
            group.alpha = 0f;
            group.interactable = false;
            group.blocksRaycasts = false;

            TextMeshProUGUI title = UiTheme.Label("Title", box, 20f, UiTheme.Accent, TextAlignmentOptions.Center, FontStyles.Bold);
            UiTheme.Place(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -8f), new Vector2(210f, 26f));
            title.text = "SCANNER";

            // The arrow on top, the bar under it, like the one in the hand.
            var arrowImage = UiTheme.Rect("Arrow", box).gameObject.AddComponent<Image>();
            arrowImage.sprite = ArrowSprite();
            arrowImage.color = new Color(0.45f, 0.95f, 0.9f);
            arrowImage.raycastTarget = false;
            arrow = UiTheme.Place(arrowImage.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f), new Vector2(0f, -76f), new Vector2(76f, 76f));

            Image track = UiTheme.Panel("Bar", box, new Color(0f, 0f, 0f, 0.55f), null, 0.6f);
            UiTheme.Place(track.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 38f), new Vector2(190f, 16f));
            fill = UiTheme.Panel("Fill", track.rectTransform, new Color(0.45f, 0.95f, 0.9f), null, 0.6f);
            fill.rectTransform.anchorMin = Vector2.zero;
            fill.rectTransform.anchorMax = new Vector2(0f, 1f);
            fill.rectTransform.pivot = new Vector2(0f, 0.5f);
            fill.rectTransform.offsetMin = Vector2.zero;
            fill.rectTransform.offsetMax = Vector2.zero;

            status = UiTheme.Label("Status", box, 16f, UiTheme.Muted, TextAlignmentOptions.Center, FontStyles.Italic);
            UiTheme.Place(status.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 8f), new Vector2(210f, 24f));
        }

        private void LateUpdate()
        {
            if (scanner == null)
            {
                if (group.alpha > 0f) group.alpha = 0f;
                return;
            }
            bool jammed = !scanner.enabled;
            bool target = !jammed && scanner.CurrentTarget != null;
            float strength = target ? scanner.SignalStrength01 : 0f;
            if (jammed) strength = Random.value * 0.4f;
            fill.rectTransform.anchorMax = new Vector2(Mathf.Clamp01(strength), 1f);
            status.text = jammed ? "Jammed!" : target ? (scanner.CurrentTarget is QuestSignalSource ? "Quest signal" : "Creature signal") : "No signal";

            Camera view = Camera.main;
            Vector3 forward = view != null ? Vector3.ProjectOnPlane(view.transform.forward, Vector3.up) : Vector3.zero;
            Vector3 toward = Vector3.ProjectOnPlane(scanner.DirectionToTarget, Vector3.up);
            bool point = target && forward.sqrMagnitude > 0.001f && toward.sqrMagnitude > 0.001f;
            arrow.gameObject.SetActive(point);
            if (point) arrow.localRotation = Quaternion.Euler(0f, 0f, -Vector3.SignedAngle(forward, toward, Vector3.up));
        }

        // A chunky arrow pointing up, drawn once.
        private static Sprite ArrowSprite()
        {
            if (arrowSprite != null) return arrowSprite;
            const int size = 64;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float u = (x + 0.5f) / size - 0.5f, v = (y + 0.5f) / size;
                bool head = v >= 0.48f && v <= 0.96f && Mathf.Abs(u) <= (0.96f - v) * 0.95f;
                bool stem = v >= 0.06f && v < 0.5f && Mathf.Abs(u) <= 0.13f;
                pixels[y * size + x] = head || stem ? new Color32(255, 255, 255, 255) : new Color32(255, 255, 255, 0);
            }
            texture.SetPixels32(pixels);
            texture.Apply();
            arrowSprite = Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
            return arrowSprite;
        }

        private void OnDestroy()
        {
            if (instance == this) instance = null;
        }
    }
}
