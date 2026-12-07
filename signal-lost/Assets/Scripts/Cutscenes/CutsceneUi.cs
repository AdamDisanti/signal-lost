using System;
using SignalLost.UI;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace SignalLost.Cutscenes
{
    /// <summary>
    /// A cutscene's own screen: the letterbox bars sliding in, the "hold SPACE to skip" hint with its fill, and the
    /// choice panel (numbered options, keys or clicks). Subtitles are the game's usual ones (<see cref="DialogueUi"/>,
    /// drawn above this), and fades and cards are <see cref="ScreenFade"/>'s.
    /// </summary>
    public sealed class CutsceneUi : MonoBehaviour
    {
        /// <summary>Canvas order: above the HUDs it hides, under subtitles (50) and fades (82).</summary>
        public const int Order = 47;
        private const float Bar = 120f;

        private RectTransform top, bottom, choicePanel;
        private TextMeshProUGUI skipLabel, prompt;
        private Image skipFill;
        private TextMeshProUGUI[] optionLabels = new TextMeshProUGUI[0];
        private Button[] optionButtons = new Button[0];
        private Action<int> onPick;
        private float shown;
        private CursorLockMode cursorWas;
        private bool cursorVisibleWas;

        public bool Choosing => onPick != null;
        public string[] Options { get; private set; }

        public static CutsceneUi Create(Transform owner)
        {
            Canvas canvas = UiTheme.CreateCanvas("Cutscene UI", Order);
            canvas.transform.SetParent(owner, false);
            var ui = canvas.gameObject.AddComponent<CutsceneUi>();
            ui.Build((RectTransform)canvas.transform);
            return ui;
        }

        private void Build(RectTransform root)
        {
            top = UiTheme.Place(UiTheme.Block("Top Bar", root, Color.black).rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 0f), Vector2.zero, new Vector2(4000f, Bar));
            bottom = UiTheme.Place(UiTheme.Block("Bottom Bar", root, Color.black).rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(4000f, Bar));
            foreach (Image image in GetComponentsInChildren<Image>()) image.raycastTarget = false;

            RectTransform skip = UiTheme.Place(UiTheme.Rect("Skip", root), new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-40f, 34f), new Vector2(300f, 30f));
            skipLabel = UiTheme.Label("Label", skip, 20f, UiTheme.Muted, TextAlignmentOptions.Right);
            skipLabel.text = "Hold SPACE to skip";
            UiTheme.Stretch(skipLabel.rectTransform);
            skipFill = UiTheme.Block("Fill", skip, UiTheme.Accent);
            skipFill.raycastTarget = false;
            UiTheme.Place(skipFill.rectTransform, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(0f, -6f), new Vector2(0f, 3f));

            choicePanel = UiTheme.Place(UiTheme.Rect("Choice", root), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 150f), new Vector2(980f, 260f));
            UiTheme.Stretch(UiTheme.Panel("Panel", choicePanel, UiTheme.PanelColor, UiTheme.Edge, 1f).rectTransform);
            prompt = UiTheme.Label("Prompt", choicePanel, 32f, UiTheme.Accent, TextAlignmentOptions.Center, FontStyles.Bold);
            UiTheme.Place(prompt.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -18f), new Vector2(920f, 44f));
            choicePanel.gameObject.SetActive(false);
        }

        public void SetSkip(float fill, bool show)
        {
            skipLabel.gameObject.SetActive(show);
            skipFill.gameObject.SetActive(show && fill > 0f);
            skipFill.rectTransform.sizeDelta = new Vector2(300f * Mathf.Clamp01(fill), 3f);
        }

        public void ShowChoice(string question, string[] options, Action<int> pick)
        {
            Options = options;
            onPick = pick;
            prompt.text = question;
            foreach (Button b in optionButtons) if (b != null) Destroy(b.gameObject);
            UiTheme.EnsureEventSystem();
            optionButtons = new Button[options.Length];
            optionLabels = new TextMeshProUGUI[options.Length];
            float width = 900f / options.Length - 20f;
            for (int i = 0; i < options.Length; i++)
            {
                int index = i;
                Button button = UiTheme.Button("Option " + (i + 1), choicePanel, $"<b>[{i + 1}]</b>  {options[i]}", 26f);
                UiTheme.Place((RectTransform)button.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                    new Vector2((i - (options.Length - 1) * 0.5f) * (width + 20f), 40f), new Vector2(width, 120f));
                button.onClick.AddListener(() => Pick(index));
                optionButtons[i] = button;
                optionLabels[i] = button.GetComponentInChildren<TextMeshProUGUI>();
                if (optionLabels[i] != null) optionLabels[i].textWrappingMode = TextWrappingModes.Normal;
            }
            choicePanel.gameObject.SetActive(true);
            cursorWas = Cursor.lockState;
            cursorVisibleWas = Cursor.visible;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        public bool Pick(int option)
        {
            if (onPick == null || Options == null || option < 0 || option >= Options.Length) return false;
            Action<int> pick = onPick;
            onPick = null;
            SignalLost.Audio.Sfx.Play("ui_click", 0.8f);
            pick(option);
            return true;
        }

        public void HideChoice()
        {
            choicePanel.gameObject.SetActive(false);
            Options = null;
            onPick = null;
            Cursor.lockState = cursorWas;
            Cursor.visible = cursorVisibleWas;
        }

        private void Update()
        {
            shown = Mathf.MoveTowards(shown, 1f, Time.unscaledDeltaTime * 2.5f);
            float k = Mathf.SmoothStep(0f, 1f, shown);
            top.anchoredPosition = new Vector2(0f, -Bar * k);
            bottom.anchoredPosition = new Vector2(0f, Bar * k);
            if (onPick == null || Keyboard.current == null) return;
            for (int i = 0; i < Options.Length && i < 9; i++)
            {
                var key = (UnityEngine.InputSystem.Controls.KeyControl)Keyboard.current[(Key)((int)Key.Digit1 + i)];
                var pad = (UnityEngine.InputSystem.Controls.KeyControl)Keyboard.current[(Key)((int)Key.Numpad1 + i)];
                if ((key != null && key.wasPressedThisFrame) || (pad != null && pad.wasPressedThisFrame)) { Pick(i); break; }
            }
        }
    }
}
