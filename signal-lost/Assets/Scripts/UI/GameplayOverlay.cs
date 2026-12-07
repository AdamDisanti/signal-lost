using SignalLost.Core;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace SignalLost.UI
{
    /// <summary>
    /// Non-blocking gameplay UI in the theme of the dialogue screens: the top-right quest tracker and the
    /// "item acquired" cards that introduce new gear (scrap now lives in the <see cref="GameHud"/> status bar).
    /// Nothing here takes the cursor or pauses the game. Cards stay up until the player dismisses them (E or Enter,
    /// meeting notes 10-23: tutorial pop-ups are never on a timer); several cards queue up.
    /// Built in code on its own overlay canvas the first time it is used.
    /// </summary>
    public sealed class GameplayOverlay : MonoBehaviour
    {
        // Heights of the fixed lines above and below the wrapping body text, inside UiTheme.Pad on every side.
        private const float TrackerTop = 72f, CardTop = 80f, CardBottom = 42f;

        private static GameplayOverlay instance;

        private CanvasGroup trackerGroup;
        private RectTransform trackerPanel;
        private TextMeshProUGUI trackerHeader, trackerTitle, trackerBody;
        private string trackedKey;
        private float trackerChanged;

        private CanvasGroup cardGroup;
        private RectTransform cardPanel;
        private Image cardStripe;
        private TextMeshProUGUI cardKicker, cardTitle, cardBody, cardHint;
        private float cardShown, cardClosed = float.NegativeInfinity;
        private bool cardOpen;
        private readonly System.Collections.Generic.Queue<(string title, string body, Color color, string kicker)> cards =
            new System.Collections.Generic.Queue<(string, string, Color, string)>();

        /// <summary>
        /// How far down from the top of the screen (reference pixels) the quest tracker reaches, including its margin;
        /// 0 while it is hidden. Side panels (the finale's shield panel) sit under it.
        /// </summary>
        public static float TrackerBottom =>
            instance != null && instance.TrackerShown ? 36f + instance.trackerPanel.sizeDelta.y : 0f;

        private bool TrackerShown => !string.IsNullOrEmpty(trackedKey) && !trackedKey.StartsWith("|");

        /// <summary>True while a card waits to be dismissed.</summary>
        public bool CardOpen => cardOpen;

        private CanvasGroup rootGroup;

        /// <summary>The existing instance, or null. Use this in OnDisable/OnDestroy so nothing is created during unload.</summary>
        public static GameplayOverlay Current => instance;

        public static GameplayOverlay Instance
        {
            get
            {
                if (instance == null && Application.isPlaying)
                    instance = UiTheme.CreateCanvas("Gameplay Overlay", 40).gameObject.AddComponent<GameplayOverlay>();
                return instance;
            }
        }

        private void Awake()
        {
            if (instance != null && instance != this) { Destroy(gameObject); return; }
            instance = this;
            Build();
        }

        private void OnDestroy()
        {
            if (instance == this) instance = null;
        }

        /// <summary>Shows the quest tracker. Pass a null title to hide it. Changes make the panel bounce.</summary>
        public void SetQuest(string title, string objective, bool complete = false)
        {
            string key = title + "|" + objective + "|" + complete;
            if (key == trackedKey) return;
            trackedKey = key;
            trackerChanged = Time.unscaledTime;
            if (string.IsNullOrEmpty(title)) return;
            trackerHeader.text = complete ? "QUEST COMPLETE" : "ACTIVE QUEST";
            trackerHeader.color = complete ? UiTheme.Good : UiTheme.Accent;
            trackerTitle.text = title;
            trackerBody.text = objective ?? "";
            float height = 2f * UiTheme.Pad + TrackerTop + trackerBody.GetPreferredValues(trackerBody.text, 460f - 2f * UiTheme.Pad, 0f).y;
            trackerPanel.sizeDelta = new Vector2(460f, height);
        }

        /// <summary>
        /// A card at the left of the screen introducing a new item (or upgrade) and its controls. It stays until the
        /// player dismisses it; cards shown while one is open wait their turn.
        /// </summary>
        public void ShowItemCard(string title, string description, Color color, string kicker = "NEW GEAR")
        {
            cards.Enqueue((title, description, color, kicker));
            if (!cardOpen) NextCard();
        }

        /// <summary>Closes the current card (the next queued one follows). Returns false if none was open.</summary>
        public bool DismissCard()
        {
            if (!cardOpen) return false;
            cardOpen = false;
            cardClosed = Time.unscaledTime;
            if (cards.Count > 0) NextCard();
            return true;
        }

        private void NextCard()
        {
            (string title, string description, Color color, string kicker) = cards.Dequeue();
            cardKicker.text = kicker;
            cardTitle.text = title;
            cardTitle.color = color;
            cardStripe.color = color;
            cardBody.text = description;
            cardHint.text = cards.Count > 0 ? $"<b>{KeyBindings.Hint("interact")}</b>  Next ({cards.Count} more)" : $"<b>{KeyBindings.Hint("interact")}</b>  Got it";
            float height = 2f * UiTheme.Pad + CardTop + CardBottom + cardBody.GetPreferredValues(description, 540f - 2f * UiTheme.Pad, 0f).y;
            cardPanel.sizeDelta = new Vector2(540f, height);
            cardShown = Time.unscaledTime;
            cardOpen = true;
        }

        private void Update()
        {
            float now = Time.unscaledTime;
            // Full-screen menus (inventory, shop) get the whole screen; the HUD steps aside.
            rootGroup.alpha = Mathf.MoveTowards(rootGroup.alpha, UiMenus.FullScreenOpen ? 0f : 1f, Time.unscaledDeltaTime * 8f);
            bool trackerVisible = TrackerShown;
            trackerGroup.alpha = Mathf.MoveTowards(trackerGroup.alpha, trackerVisible ? 1f : 0f, Time.unscaledDeltaTime * 5f);
            trackerPanel.localScale = Vector3.one * Mathf.LerpUnclamped(0.92f, 1f, UiTheme.Pop((now - trackerChanged) / 0.35f));

            if (cardOpen && !UiMenus.AnyOpen && Keyboard.current != null &&
                (Keyboard.current.enterKey.wasPressedThisFrame || Keyboard.current.numpadEnterKey.wasPressedThisFrame))
                DismissCard();
            float cardIn = UiTheme.Pop((now - cardShown) / 0.35f);
            float cardOut = cardOpen ? 1f : 1f - Mathf.Clamp01((now - cardClosed) / 0.25f);
            // Popups and menus own the middle of the screen; the card steps aside while they are open.
            float cardTarget = UiMenus.AnyOpen ? 0f : Mathf.Min(Mathf.Clamp01((now - cardShown) / 0.15f), cardOut);
            cardGroup.alpha = UiMenus.AnyOpen ? Mathf.MoveTowards(cardGroup.alpha, 0f, Time.unscaledDeltaTime * 8f) : cardTarget;
            cardPanel.anchoredPosition = new Vector2(Mathf.LerpUnclamped(-620f, 36f, cardIn), 20f);
        }

        private void Build()
        {
            var root = (RectTransform)transform;
            rootGroup = gameObject.AddComponent<CanvasGroup>();
            rootGroup.blocksRaycasts = false;

            RectTransform tracker = UiTheme.Place(UiTheme.Rect("Quest Tracker", root),
                Vector2.one, Vector2.one, new Vector2(-36f, -36f), new Vector2(460f, 160f));
            trackerPanel = tracker;
            trackerGroup = tracker.gameObject.AddComponent<CanvasGroup>();
            trackerGroup.alpha = 0f;
            trackerGroup.blocksRaycasts = false;
            UiTheme.Stretch(UiTheme.Panel("Panel", tracker, UiTheme.PanelColor, UiTheme.Edge, 0.8f).rectTransform);
            trackerHeader = UiTheme.Label("Header", tracker, 22f, UiTheme.Accent, TextAlignmentOptions.TopLeft, FontStyles.Bold);
            UiTheme.Place(trackerHeader.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(UiTheme.Pad, -UiTheme.Pad), new Vector2(460f - 2f * UiTheme.Pad, 30f));
            trackerTitle = UiTheme.Label("Title", tracker, 32f, UiTheme.Text, TextAlignmentOptions.TopLeft, FontStyles.Bold);
            UiTheme.Place(trackerTitle.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(UiTheme.Pad, -UiTheme.Pad - 28f), new Vector2(460f - 2f * UiTheme.Pad, 42f));
            trackerBody = UiTheme.Label("Objective", tracker, 26f, UiTheme.Muted, TextAlignmentOptions.TopLeft);
            trackerBody.rectTransform.anchorMin = Vector2.zero;
            trackerBody.rectTransform.anchorMax = Vector2.one;
            trackerBody.rectTransform.offsetMin = new Vector2(UiTheme.Pad, UiTheme.Pad);
            trackerBody.rectTransform.offsetMax = new Vector2(-UiTheme.Pad, -(UiTheme.Pad + TrackerTop));

            // Left side: the held laser and scanner fill the lower right of the view.
            cardPanel = UiTheme.Place(UiTheme.Rect("Item Card", root),
                new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(-620f, 20f), new Vector2(540f, 200f));
            cardGroup = cardPanel.gameObject.AddComponent<CanvasGroup>();
            cardGroup.alpha = 0f;
            cardGroup.blocksRaycasts = false;
            UiTheme.Stretch(UiTheme.Panel("Panel", cardPanel, UiTheme.PanelColor, UiTheme.Edge, 1f).rectTransform);
            cardStripe = UiTheme.Panel("Stripe", cardPanel, UiTheme.Accent, null, 0.4f);
            cardStripe.rectTransform.anchorMin = new Vector2(0f, 0f);
            cardStripe.rectTransform.anchorMax = new Vector2(0f, 1f);
            cardStripe.rectTransform.pivot = new Vector2(0f, 0.5f);
            // The colour stripe sits inside the left padding, so the text keeps the same gap on every side.
            cardStripe.rectTransform.offsetMin = new Vector2(9f, UiTheme.Pad);
            cardStripe.rectTransform.offsetMax = new Vector2(16f, -UiTheme.Pad);
            cardKicker = UiTheme.Label("Kicker", cardPanel, 22f, UiTheme.Muted, TextAlignmentOptions.TopLeft, FontStyles.Bold);
            UiTheme.Place(cardKicker.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(UiTheme.Pad, -UiTheme.Pad), new Vector2(540f - 2f * UiTheme.Pad, 30f));
            cardTitle = UiTheme.Label("Title", cardPanel, 40f, UiTheme.Accent, TextAlignmentOptions.TopLeft, FontStyles.Bold);
            UiTheme.Place(cardTitle.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(UiTheme.Pad, -UiTheme.Pad - 28f), new Vector2(540f - 2f * UiTheme.Pad, 50f));
            // One line, shrinking to fit: a long name ("Gaussian Brass Knuckles") wrapped into the body below.
            cardTitle.textWrappingMode = TextWrappingModes.NoWrap;
            cardTitle.enableAutoSizing = true;
            cardTitle.fontSizeMin = 24f;
            cardTitle.fontSizeMax = 40f;
            cardBody = UiTheme.Label("Body", cardPanel, 26f, UiTheme.Text, TextAlignmentOptions.TopLeft);
            cardBody.rectTransform.anchorMin = Vector2.zero;
            cardBody.rectTransform.anchorMax = Vector2.one;
            cardBody.rectTransform.offsetMin = new Vector2(UiTheme.Pad, UiTheme.Pad + CardBottom);
            cardBody.rectTransform.offsetMax = new Vector2(-UiTheme.Pad, -(UiTheme.Pad + CardTop));
            cardHint = UiTheme.Label("Hint", cardPanel, 24f, UiTheme.Accent, TextAlignmentOptions.BottomRight);
            UiTheme.Place(cardHint.rectTransform, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-UiTheme.Pad, UiTheme.Pad), new Vector2(460f, 34f));
        }
    }
}
