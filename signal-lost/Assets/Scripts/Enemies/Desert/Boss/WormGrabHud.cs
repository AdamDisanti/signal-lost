using SignalLost.Core;
using SignalLost.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SignalLost.Enemies.Desert
{
    /// <summary>
    /// The quick-time prompt while the Sand Worm has the player (Adam, 12-06): "SWALLOWED!", mash the attack button to
    /// punch out from inside, a count to <see cref="Coreworm.GrabPunchesNeeded"/> with a bar that jumps on each punch,
    /// and the damage taken so far against the 10% it can take. Shown in the middle of the screen over the drone view.
    /// </summary>
    public sealed class WormGrabHud : MonoBehaviour
    {
        private static WormGrabHud instance;

        private CanvasGroup group;
        private RectTransform panel;
        private TextMeshProUGUI title, line, count;
        private Image fill, hurt;
        private float shown, kick;
        private Coreworm worm;

        public static WormGrabHud Show(Coreworm worm)
        {
            if (instance == null) instance = UiTheme.CreateCanvas("Worm Grab HUD", 46).gameObject.AddComponent<WormGrabHud>();
            instance.worm = worm;
            return instance;
        }

        public static void Hide(Coreworm worm)
        {
            if (instance != null && instance.worm == worm) instance.worm = null;
        }

        /// <summary>One punch landed: the panel jolts.</summary>
        public static void Punched() { if (instance != null) instance.kick = 1f; }

        /// <summary>True while it's up (for checks).</summary>
        public static bool Showing => instance != null && instance.worm != null;

        private void Awake() => Build();

        private void OnDestroy() { if (instance == this) instance = null; }

        private void Update()
        {
            bool on = worm != null && worm.Grabbing;
            shown = Mathf.MoveTowards(shown, on ? 1f : 0f, Time.unscaledDeltaTime * 8f);
            group.alpha = shown;
            if (!on) return;
            kick = Mathf.MoveTowards(kick, 0f, Time.unscaledDeltaTime * 6f);
            float pulse = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 14f);
            panel.localScale = Vector3.one * (1f + 0.08f * kick);
            panel.anchoredPosition = new Vector2(Random.Range(-6f, 6f) * kick, -150f + Random.Range(-6f, 6f) * kick);
            title.color = Color.Lerp(UiTheme.Warning, Color.white, pulse * 0.4f);
            int punches = worm.GrabPunches, needed = Coreworm.GrabPunchesNeeded;
            count.text = $"{punches} / {needed}";
            line.text = $"Mash <b>{KeyBindings.Hint("attack")}</b> to punch your way out!";
            fill.rectTransform.anchorMax = new Vector2(Mathf.Clamp01(punches / (float)needed), 1f);
            hurt.rectTransform.anchorMax = new Vector2(Mathf.Clamp01(worm.GrabDamageShare / Coreworm.GrabMaxDamageShare), 1f);
        }

        private void Build()
        {
            var root = (RectTransform)transform;
            group = gameObject.AddComponent<CanvasGroup>();
            group.alpha = 0f;
            group.blocksRaycasts = false;
            panel = UiTheme.Place(UiTheme.Rect("Grab", root), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -150f), new Vector2(640f, 210f));
            UiTheme.Stretch(UiTheme.Panel("Panel", panel, UiTheme.WarningPanel, UiTheme.Warning, 1f).rectTransform);
            title = UiTheme.Label("Title", panel, 52f, UiTheme.Warning, TextAlignmentOptions.Center, FontStyles.Bold);
            title.text = "SWALLOWED!";
            UiTheme.Place(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -14f), new Vector2(600f, 60f));
            line = UiTheme.Label("Line", panel, 28f, UiTheme.Text, TextAlignmentOptions.Center);
            UiTheme.Place(line.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -74f), new Vector2(600f, 36f));
            count = UiTheme.Label("Count", panel, 34f, UiTheme.Accent, TextAlignmentOptions.Center, FontStyles.Bold);
            UiTheme.Place(count.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 52f), new Vector2(300f, 40f));

            RectTransform bar = UiTheme.Place(UiTheme.Rect("Bar", panel), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 30f), new Vector2(560f, 18f));
            UiTheme.Stretch(UiTheme.Panel("Back", bar, new Color(0f, 0f, 0f, 0.55f), null, 0.4f).rectTransform);
            fill = UiTheme.Panel("Fill", bar, UiTheme.Accent, null, 0.4f);
            fill.rectTransform.anchorMin = Vector2.zero;
            fill.rectTransform.anchorMax = new Vector2(0f, 1f);
            fill.rectTransform.offsetMin = fill.rectTransform.offsetMax = Vector2.zero;

            // The damage it can still do, as a thin red strip under the bar.
            RectTransform hurtBar = UiTheme.Place(UiTheme.Rect("Hurt", panel), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 16f), new Vector2(560f, 6f));
            UiTheme.Stretch(UiTheme.Panel("Back", hurtBar, new Color(0f, 0f, 0f, 0.4f), null, 0.2f).rectTransform);
            hurt = UiTheme.Panel("Fill", hurtBar, UiTheme.Warning, null, 0.2f);
            hurt.rectTransform.anchorMin = Vector2.zero;
            hurt.rectTransform.anchorMax = new Vector2(0f, 1f);
            hurt.rectTransform.offsetMin = hurt.rectTransform.offsetMax = Vector2.zero;
        }
    }
}
