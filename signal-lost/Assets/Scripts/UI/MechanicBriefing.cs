using System;
using System.Collections.Generic;
using SignalLost.Combat;
using SignalLost.Core;
using SignalLost.Player;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SignalLost.UI
{
    /// <summary>
    /// A boss mechanic's instructions (Adam, 12-06): a window in the middle of the screen with a drawn diagram and the
    /// steps, shown the first time each mechanic comes up in a run. While it is open the game runs at 5% speed, the
    /// player can't be hurt, and <see cref="Showing"/> lets timers pause (the finale's overload). It can't be skipped
    /// for <see cref="LockSeconds"/>; after that the interact key closes it. It never closes by itself.
    /// Several briefings that come up together are shown one after another.
    /// </summary>
    public sealed partial class MechanicBriefing : MonoBehaviour
    {
        public const float LockSeconds = 12f;
        public const float SlowScale = 0.05f;
        private const float Width = 1240f, Height = 600f, DiagramWidth = 600f, DiagramHeight = 420f;

        /// <summary>What a briefing shows: a heading, the steps, and a diagram drawn into a 600 x 420 area (origin in the middle).</summary>
        public sealed class Content
        {
            public string Kicker = "BOSS MECHANIC";
            public string Title;
            public string Steps;
            public Color Color = UiTheme.Accent;
            public Action<Diagram> Draw;
            /// <summary>What the zoomed-out drone view looks at while it's open (default: the player).</summary>
            public Func<Vector3> Focus;
        }

        private static MechanicBriefing instance;
        private static readonly HashSet<string> seen = new HashSet<string>();
        private static readonly Queue<Content> queue = new Queue<Content>();

        /// <summary>True while a briefing is open (timers that should stop meanwhile check this).</summary>
        public static bool Showing => instance != null && instance.open;
        /// <summary>Test hook: no briefings at all (the batch smoke tests turn this on, except where they test it).</summary>
        public static bool Suppressed { get; set; }
        /// <summary>Raised when a briefing opens (true) or the last one closes (false).</summary>
        public static event Action<bool> ShowingChanged;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            seen.Clear();
            queue.Clear();
            Suppressed = false;
            ShowingChanged = null;
        }

        /// <summary>Shows <paramref name="content"/> unless the one with this <paramref name="key"/> was already shown this run.</summary>
        public static bool ShowOnce(string key, Func<Content> content)
        {
            if (Suppressed || !Application.isPlaying || seen.Contains(key)) return false;
            seen.Add(key);
            Show(content());
            return true;
        }

        /// <summary>Shows a briefing now, or after the open one.</summary>
        public static void Show(Content content)
        {
            if (content == null) return;
            if (instance == null) instance = UiTheme.CreateCanvas("Mechanic Briefing", 60).gameObject.AddComponent<MechanicBriefing>();
            queue.Enqueue(content);
            if (!instance.open) instance.Next();
        }

        /// <summary>Test hook: forget which briefings were shown.</summary>
        public static void ForgetSeen() => seen.Clear();

        /// <summary>Seconds left before the open briefing can be closed (0 once it can).</summary>
        public static float LockLeft => instance != null && instance.open ? Mathf.Max(0f, LockSeconds - instance.readFor) : 0f;

        /// <summary>Closes the open briefing if its lock has run out (what the interact key does). Returns whether it closed.</summary>
        public static bool TryClose() => instance != null && instance.open && instance.Close();

        private RectTransform panel, diagramArea;
        private Image stripe, lockFill;
        private TextMeshProUGUI kicker, title, steps, hint;
        private CanvasGroup group;
        private bool open;
        private float readFor, shownAt;
        private float normalFixedStep = -1f;
        private Health guarded;
        private BriefingCamera view;

        private void Awake()
        {
            instance = this;
            DontDestroyOnLoad(gameObject);
            Build();
        }

        private void OnDestroy()
        {
            if (open) Release();
            if (instance == this) instance = null;
        }

        private void Next()
        {
            Content content = queue.Dequeue();
            kicker.text = content.Kicker;
            title.text = content.Title;
            title.color = content.Color;
            stripe.color = content.Color;
            steps.text = content.Steps;
            for (int i = diagramArea.childCount - 1; i >= 0; i--) Destroy(diagramArea.GetChild(i).gameObject);
            content.Draw?.Invoke(new Diagram(diagramArea, content.Color));
            readFor = 0f;
            shownAt = Time.unscaledTime;
            if (!open)
            {
                open = true;
                Hold();
                ShowingChanged?.Invoke(true);
            }
            // The big zoomed-out view behind the window, on a camera of its own (Adam, 12-06: the first-person camera
            // bounced about depending on when the phase started, mid-jump or mid-combo, and the player's drone camera
            // glitched badly when a boss combo ended the phase).
            var life = FindFirstObjectByType<PlayerLife>();
            view = BriefingCamera.Open(view, life != null ? life.transform : null, content.Focus);
        }

        // Slow the world, protect the player, free the cursor.
        private void Hold()
        {
            if (normalFixedStep < 0f) normalFixedStep = Time.fixedDeltaTime;
            if (Time.timeScale > 0f) Time.timeScale = SlowScale;
            Time.fixedDeltaTime = normalFixedStep * SlowScale;
            var life = FindFirstObjectByType<PlayerLife>();
            guarded = life != null ? life.GetComponent<Health>() : null;
            if (guarded != null) guarded.Guard(this);
            UiMenus.Open(this);
        }

        private void Release()
        {
            if (Time.timeScale > 0f) Time.timeScale = 1f;
            if (normalFixedStep > 0f) Time.fixedDeltaTime = normalFixedStep;
            if (guarded != null) guarded.Unguard(this);
            guarded = null;
            // Back to the player's own camera, whatever it was doing.
            if (view != null) view.Close();
            view = null;
            UiMenus.Close(this);
        }

        private bool Close()
        {
            if (readFor < LockSeconds) return false;
            if (queue.Count > 0)
            {
                Next();
                return true;
            }
            open = false;
            Release();
            ShowingChanged?.Invoke(false);
            return true;
        }

        private void Update()
        {
            group.alpha = Mathf.MoveTowards(group.alpha, open ? 1f : 0f, Time.unscaledDeltaTime * 6f);
            group.blocksRaycasts = false;
            if (!open) return;
            // The pause menu stops the clock (and sets the time scale to 0); resuming sets it to 1, so slow it again.
            if (Time.timeScale > 0f)
            {
                if (!Mathf.Approximately(Time.timeScale, SlowScale)) Time.timeScale = SlowScale;
                readFor += Time.unscaledDeltaTime;
            }
            panel.localScale = Vector3.one * Mathf.LerpUnclamped(0.9f, 1f, UiTheme.Pop((Time.unscaledTime - shownAt) / 0.35f));
            float left = LockSeconds - readFor;
            lockFill.rectTransform.anchorMax = new Vector2(Mathf.Clamp01(readFor / LockSeconds), 1f);
            string more = queue.Count > 0 ? $"  ({queue.Count} more)" : "";
            if (left > 0f)
            {
                hint.text = $"<color=#A9B4CC>Read how it works  {Mathf.CeilToInt(left)}</color>";
                lockFill.color = UiTheme.Muted;
            }
            else
            {
                hint.text = $"<b>{KeyBindings.Hint("interact")}</b>  {(queue.Count > 0 ? "Next" : "Got it, back to the fight")}{more}";
                lockFill.color = UiTheme.Good;
                if (KeyBindings.WasPressed("interact")) Close();
            }
        }

        private void Build()
        {
            var root = (RectTransform)transform;
            group = gameObject.AddComponent<CanvasGroup>();
            group.alpha = 0f;
            group.blocksRaycasts = false;
            Image dim = UiTheme.Block("Dim", root, new Color(0f, 0f, 0f, 0.45f));
            UiTheme.Stretch(dim.rectTransform);

            panel = UiTheme.Place(UiTheme.Rect("Briefing", root), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(Width, Height));
            UiTheme.Stretch(UiTheme.Panel("Panel", panel, new Color(0.05f, 0.07f, 0.15f, 0.96f), UiTheme.Edge, 1f).rectTransform);
            stripe = UiTheme.Panel("Stripe", panel, UiTheme.Accent, null, 0.4f);
            UiTheme.Place(stripe.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(UiTheme.Pad, -UiTheme.Pad), new Vector2(Width - 2f * UiTheme.Pad, 6f));
            kicker = UiTheme.Label("Kicker", panel, 22f, UiTheme.Muted, TextAlignmentOptions.TopLeft, FontStyles.Bold);
            UiTheme.Place(kicker.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(UiTheme.Pad, -UiTheme.Pad - 14f), new Vector2(Width - 2f * UiTheme.Pad, 30f));
            title = UiTheme.Label("Title", panel, 44f, UiTheme.Accent, TextAlignmentOptions.TopLeft, FontStyles.Bold);
            UiTheme.Place(title.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(UiTheme.Pad, -UiTheme.Pad - 42f), new Vector2(Width - 2f * UiTheme.Pad, 56f));

            // Left: the diagram on a darker card. Right: the steps.
            Image card = UiTheme.Panel("Diagram Card", panel, new Color(0f, 0f, 0f, 0.35f), null, 0.6f);
            UiTheme.Place(card.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(UiTheme.Pad, -112f), new Vector2(DiagramWidth, DiagramHeight));
            diagramArea = UiTheme.Rect("Diagram", card.rectTransform);
            UiTheme.Place(diagramArea, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(DiagramWidth, DiagramHeight));
            float stepsX = UiTheme.Pad + DiagramWidth + 30f;
            steps = UiTheme.Label("Steps", panel, 27f, UiTheme.Text, TextAlignmentOptions.TopLeft);
            UiTheme.Place(steps.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(stepsX, -112f), new Vector2(Width - stepsX - UiTheme.Pad, DiagramHeight));
            steps.enableAutoSizing = true;
            steps.fontSizeMin = 18f;
            steps.fontSizeMax = 27f;
            steps.lineSpacing = 8f;

            hint = UiTheme.Label("Hint", panel, 28f, UiTheme.Accent, TextAlignmentOptions.BottomRight, FontStyles.Bold);
            UiTheme.Place(hint.rectTransform, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-UiTheme.Pad, UiTheme.Pad + 14f), new Vector2(700f, 40f));
            Image lockBack = UiTheme.Panel("Lock Bar", panel, new Color(0f, 0f, 0f, 0.55f), null, 0.3f);
            RectTransform lockBar = UiTheme.Place(lockBack.rectTransform, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-UiTheme.Pad, UiTheme.Pad), new Vector2(420f, 8f));
            lockFill = UiTheme.Panel("Fill", lockBar, UiTheme.Muted, null, 0.3f);
            lockFill.rectTransform.anchorMin = Vector2.zero;
            lockFill.rectTransform.anchorMax = new Vector2(0f, 1f);
            lockFill.rectTransform.offsetMin = Vector2.zero;
            lockFill.rectTransform.offsetMax = Vector2.zero;
        }

        /// <summary>Simple shapes for a briefing's diagram, in its 600 x 420 area with the origin in the middle.</summary>
        public readonly struct Diagram
        {
            public readonly RectTransform Area;
            public readonly Color Theme;

            public Diagram(RectTransform area, Color theme)
            {
                Area = area;
                Theme = theme;
            }

            /// <summary>A filled circle, with an optional label under it.</summary>
            public Image Dot(Vector2 at, float size, Color color, string label = null, float labelSize = 18f, bool soft = false)
            {
                Image dot = UiTheme.Circle("Dot", Area, color, soft);
                UiTheme.Place(dot.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), at, new Vector2(size, size));
                if (!string.IsNullOrEmpty(label)) Text(at + new Vector2(0f, -size * 0.5f - 14f), label, labelSize, UiTheme.Text);
                return dot;
            }

            /// <summary>A ring: a circle with its middle cut out.</summary>
            public void Ring(Vector2 at, float size, float thickness, Color color)
            {
                Dot(at, size, color);
                Dot(at, size - 2f * thickness, new Color(0.02f, 0.03f, 0.07f, 1f));
            }

            /// <summary>A rectangle, turned by <paramref name="degrees"/>.</summary>
            public Image Box(Vector2 at, Vector2 size, Color color, float degrees = 0f, string label = null)
            {
                Image box = UiTheme.Panel("Box", Area, color, null, 0.3f);
                UiTheme.Place(box.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), at, size);
                box.rectTransform.localRotation = Quaternion.Euler(0f, 0f, degrees);
                if (!string.IsNullOrEmpty(label)) Text(at, label, 18f, UiTheme.Text);
                return box;
            }

            public void Line(Vector2 a, Vector2 b, Color color, float width = 4f)
            {
                Vector2 d = b - a;
                Image line = UiTheme.Block("Line", Area, color);
                UiTheme.Place(line.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), (a + b) * 0.5f, new Vector2(d.magnitude, width));
                line.rectTransform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg);
            }

            /// <summary>A line from <paramref name="a"/> to <paramref name="b"/> with a head at <paramref name="b"/>, stopping <paramref name="gap"/> short of both ends.</summary>
            public void Arrow(Vector2 a, Vector2 b, Color color, float width = 4f, float gap = 0f)
            {
                Vector2 dir = (b - a).normalized;
                a += dir * gap;
                b -= dir * gap;
                Line(a, b, color, width);
                Vector2 side = new Vector2(-dir.y, dir.x);
                Line(b, b - dir * 16f + side * 10f, color, width);
                Line(b, b - dir * 16f - side * 10f, color, width);
            }

            public TextMeshProUGUI Text(Vector2 at, string text, float size, Color color, float width = 220f)
            {
                TextMeshProUGUI label = UiTheme.Label("Text", Area, size, color, TextAlignmentOptions.Center, FontStyles.Bold);
                UiTheme.Place(label.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), at, new Vector2(width, size * 2.6f));
                label.text = text;
                return label;
            }
        }
    }
}
