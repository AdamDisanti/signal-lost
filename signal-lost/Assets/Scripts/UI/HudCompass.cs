using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SignalLost.UI
{
    /// <summary>
    /// The heading strip across the top of the screen (12-06: quests say "north-east of camp", "due north", so the
    /// player needs a compass). North is world +Z and east is +X in every level (the Mudlands' Rotwood, "north-west of
    /// camp", sits at -X +Z from the camp). Cardinal letters, intercardinals and a tick every 15 degrees slide past a
    /// fixed orange notch; the heading in degrees sits under it. Built by <see cref="GameHud"/>, which fades it with
    /// the status bar (no player, full-screen menus, cutscenes). Boss bars start below <see cref="TopInset"/>.
    /// </summary>
    public sealed class HudCompass : MonoBehaviour
    {
        /// <summary>Reference pixels the compass takes at the top of the screen; top-centred bars sit below this.</summary>
        public const float TopInset = 58f;

        private const float Width = 640f, Height = 44f, Top = 8f, Span = 180f; // degrees visible across the strip

        private static readonly string[] Points = { "N", "NE", "E", "SE", "S", "SW", "W", "NW" };

        private CanvasGroup group;
        private RectTransform strip;
        private TextMeshProUGUI[] letters;
        private RectTransform[] ticks;
        private TextMeshProUGUI readout;
        private readonly System.Collections.Generic.Dictionary<Graphic, Color> baseColors = new System.Collections.Generic.Dictionary<Graphic, Color>();

        /// <summary>The camera's heading in degrees (0 = north, 90 = east), or -1 when there is no camera.</summary>
        public float Heading { get; private set; } = -1f;

        /// <summary>The compass point nearest the current heading ("N", "NE" ...), for checks and debugging.</summary>
        public string Facing => Heading < 0f ? "" : Points[Mathf.RoundToInt(Heading / 45f) % 8];

        public static HudCompass Create(RectTransform parent)
        {
            RectTransform root = UiTheme.Place(UiTheme.Rect("Compass", parent),
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -Top), new Vector2(Width, Height));
            var compass = root.gameObject.AddComponent<HudCompass>();
            compass.Build(root);
            return compass;
        }

        /// <summary>World heading of a direction: 0 north (+Z), 90 east (+X).</summary>
        public static float HeadingOf(Vector3 direction) =>
            Mathf.Repeat(Mathf.Atan2(direction.x, direction.z) * Mathf.Rad2Deg, 360f);

        public void SetAlpha(float alpha) => group.alpha = alpha;

        private void Build(RectTransform root)
        {
            group = root.gameObject.AddComponent<CanvasGroup>();
            group.blocksRaycasts = false;
            group.alpha = 0f;
            UiTheme.Stretch(UiTheme.Panel("Panel", root, UiTheme.PanelColor, UiTheme.Edge, 0.6f).rectTransform);

            // No mask (TextMeshPro letters and a soft RectMask2D don't mix): items fade out towards the ends instead.
            strip = UiTheme.Stretch(UiTheme.Rect("Strip", root), 3f);

            ticks = new RectTransform[24];
            for (int i = 0; i < ticks.Length; i++)
            {
                bool major = i % 3 == 0;
                Image tick = UiTheme.Block("Tick " + i * 15, strip, new Color(1f, 1f, 1f, major ? 0.55f : 0.3f));
                ticks[i] = UiTheme.Place(tick.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), Vector2.zero, new Vector2(2f, major ? 9f : 6f));
            }

            letters = new TextMeshProUGUI[Points.Length];
            for (int i = 0; i < Points.Length; i++)
            {
                bool cardinal = i % 2 == 0;
                letters[i] = UiTheme.Label(Points[i], strip, cardinal ? 26f : 19f,
                    i == 0 ? UiTheme.Warning : cardinal ? UiTheme.Text : UiTheme.Muted, TextAlignmentOptions.Center, FontStyles.Bold);
                letters[i].text = Points[i];
                letters[i].textWrappingMode = TextWrappingModes.NoWrap;
                UiTheme.Place(letters[i].rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 4f), new Vector2(60f, 30f));
            }

            // The fixed notch in the middle, and the heading under the strip.
            Image notch = UiTheme.Block("Notch", root, UiTheme.Accent);
            UiTheme.Place(notch.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, 2f), new Vector2(4f, 14f));
            Image notchLow = UiTheme.Block("Notch Low", root, UiTheme.Accent);
            UiTheme.Place(notchLow.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, -2f), new Vector2(4f, 12f));
            readout = UiTheme.Label("Heading", root, 15f, UiTheme.Accent, TextAlignmentOptions.Center, FontStyles.Bold);
            UiTheme.Place(readout.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 1f), new Vector2(0f, -3f), new Vector2(80f, 18f));
        }

        private void LateUpdate()
        {
            Camera cam = Camera.main;
            if (cam == null) { Heading = -1f; return; }
            Vector3 forward = cam.transform.forward;
            // Looking straight up or down: the camera's up vector shows which way the head is turned.
            if (new Vector2(forward.x, forward.z).sqrMagnitude < 0.0004f) forward = forward.y > 0f ? -cam.transform.up : cam.transform.up;
            Heading = HeadingOf(forward);

            float perDegree = (Width - 6f) / Span;
            for (int i = 0; i < letters.Length; i++) Slide(letters[i].rectTransform, i * 45f, perDegree, 4f);
            for (int i = 0; i < ticks.Length; i++)
            {
                // Ticks under the letters would cross them; only the 15s between letters show.
                bool underLetter = i % 3 == 0;
                ticks[i].gameObject.SetActive(!underLetter);
                if (!underLetter) Slide(ticks[i], i * 15f, perDegree, 0f);
            }
            readout.text = (Mathf.RoundToInt(Heading) % 360).ToString("000"); // the font has no degree sign
        }

        private void Slide(RectTransform item, float angle, float perDegree, float y)
        {
            float offset = Mathf.DeltaAngle(Heading, angle);
            float edge = Mathf.Abs(offset) / (Span * 0.5f - 6f); // 0 in the middle, 1 at the strip's ends
            bool shown = edge < 1f;
            if (item.gameObject.activeSelf != shown) item.gameObject.SetActive(shown);
            if (!shown) return;
            item.anchoredPosition = new Vector2(offset * perDegree, y);
            var graphic = item.GetComponent<Graphic>();
            if (graphic == null) return;
            if (!baseColors.TryGetValue(graphic, out Color c)) baseColors[graphic] = c = graphic.color;
            c.a *= 1f - Mathf.SmoothStep(0f, 1f, (edge - 0.6f) / 0.4f);
            graphic.color = c;
        }
    }
}
