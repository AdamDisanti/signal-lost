using System.Collections.Generic;
using UnityEngine;

namespace SignalLost.Enemies.Desert
{
    /// <summary>Anything with a boss bar: a mini-boss, or a group sharing one bar (the cave beetle band).</summary>
    public interface IBossBar
    {
        string DisplayName { get; }
        int DisplayPhase { get; }
        string PhaseTitle { get; }
        float HealthFraction { get; }
        float[] PhaseMarks { get; }
        bool InPhaseShift { get; }
        bool Regenerating { get; }
    }

    /// <summary>
    /// PLACEHOLDER mini-boss UI, drawn with IMGUI so the shared PlayerHUD prefab is untouched:
    /// - the boss health bar at the top while a boss is engaged (every boss but the final one uses it, the Core Worm too;
    ///   see "Boss bars" below);
    /// - short centre-screen messages (part damaged, defeated, part recovered);
    /// - the sand-blind overlay from Old Buzzard's wing gust.
    /// Created automatically when needed; one per scene. Replace with real HUD elements during the UI pass.
    /// </summary>
    public sealed class MiniBossHud : MonoBehaviour
    {
        private static MiniBossHud instance;
        private static readonly List<IBossBar> Engaged = new List<IBossBar>();
        private static string message, messageBelow;
        private static Color messageColor;
        private static float messageUntil = float.NegativeInfinity;
        private static float sandUntil = float.NegativeInfinity, sandLength = 1f;

        private GUIStyle banner;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            instance = null;
            Engaged.Clear();
            messageUntil = sandUntil = float.NegativeInfinity;
        }

        public static void Ensure()
        {
            if (instance != null) return;
            instance = FindAnyObjectByType<MiniBossHud>();
            if (instance == null) instance = new GameObject("Mini-Boss HUD").AddComponent<MiniBossHud>();
        }

        public static void Register(IBossBar boss)
        {
            Ensure();
            if (boss != null && !Engaged.Contains(boss)) Engaged.Add(boss);
            // The big bar says it all: no second, smaller readout on the crosshair when you aim at it (12-05).
            if (boss is Component part)
                foreach (SignalLost.Combat.Health health in part.GetComponentsInChildren<SignalLost.Combat.Health>(true)) health.HideReadout = true;
        }

        public static void Unregister(IBossBar boss) => Engaged.Remove(boss);

        /// <summary>True while any boss with a health bar is fighting the player (the camp music stays out of fights).</summary>
        public static bool AnyEngaged => Engaged.Count > 0;

        /// <param name="below">Optional extra line in its own box under the message, so long text doesn't clip.</param>
        public static void Message(string text, Color color, float seconds = 3f, string below = null)
        {
            Ensure();
            message = text;
            messageBelow = below;
            messageColor = color;
            messageUntil = Time.time + seconds;
        }

        /// <summary>Sand in the eyes: a tan haze over the screen that fades over <paramref name="seconds"/>.</summary>
        public static void SandBlind(float seconds)
        {
            Ensure();
            sandLength = Mathf.Max(0.1f, seconds);
            sandUntil = Mathf.Max(sandUntil, Time.time + seconds);
            hazeColor = SandColor;
        }

        /// <summary>
        /// Clouds the screen like <see cref="SandBlind"/> but in any colour, for as long as it's called (Cindermaw's smoke
        /// while the player stands in it: call it every frame with a short duration).
        /// </summary>
        public static void Haze(Color color, float seconds)
        {
            Ensure();
            sandLength = Mathf.Max(0.1f, seconds);
            sandUntil = Mathf.Max(sandUntil, Time.time + seconds);
            hazeColor = color;
        }

        private static readonly Color SandColor = new Color(0.86f, 0.72f, 0.5f, 0.92f);
        private static Color hazeColor = SandColor;

        private void Awake()
        {
            if (instance != null && instance != this)
            {
                Destroy(this);
                return;
            }
            instance = this;
        }

        private void OnDestroy()
        {
            if (instance == this) instance = null;
        }

        private void OnGUI()
        {
            if (banner == null)
                banner = new GUIStyle(GUI.skin.label) { fontSize = 26, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter, wordWrap = true };

            // Sand haze first, so the bars and messages stay readable on top of it.
            float sand = Mathf.Clamp01((sandUntil - Time.time) / sandLength);
            if (sand > 0f)
            {
                Fill(new Rect(0, 0, Screen.width, Screen.height), new Color(hazeColor.r, hazeColor.g, hazeColor.b, hazeColor.a * Mathf.Sqrt(sand)));
                for (int i = 0; i < 40; i++) // drifting grit
                {
                    float x = Mathf.Repeat(i * 97.3f + Time.time * (60f + i * 7f), Screen.width);
                    float y = Mathf.Repeat(i * 53.1f + Mathf.Sin(Time.time * 2f + i) * 30f, Screen.height);
                    Fill(new Rect(x, y, 4f, 3f), new Color(0.55f, 0.4f, 0.25f, 0.8f * sand));
                }
            }

            float cx = Screen.width * 0.5f;
            for (int i = Engaged.Count - 1; i >= 0; i--)
                if (Engaged[i] == null || (Engaged[i] is Object gone && gone == null)) Engaged.RemoveAt(i); // destroyed
            DrawBossBars();

            if (Time.time < messageUntil && !string.IsNullOrEmpty(message))
            {
                float alpha = Mathf.Clamp01((messageUntil - Time.time) / 0.5f);
                Label(new Rect(cx - 360f, Screen.height * 0.3f, 720f, 70f), message, banner,
                    new Color(messageColor.r, messageColor.g, messageColor.b, alpha));
                if (!string.IsNullOrEmpty(messageBelow))
                    Label(new Rect(cx - 360f, Screen.height * 0.3f + 80f, 720f, 40f), messageBelow, banner,
                        new Color(messageColor.r, messageColor.g, messageColor.b, alpha));
            }
        }

        // ---------- Boss bars ----------
        // One look for every boss except the final one (12-04: the Core Worm's bar, chosen for all bosses): a wide, thick
        // bar on a dark-red track behind a black frame, black notches where each new phase starts, and the boss's name
        // under it. It keeps the old mini-boss bar's behaviour: the fill turns amber > orange > red > crimson by phase,
        // pulses green while the boss heals, flashes white during a phase change, and several engaged bosses stack.
        // Sizes follow the game's canvas scale (1920x1080 reference, match 0.5) so the bar is the same size on screen at
        // any resolution, and its width leaves room for the quest tracker in the top-right corner.

        private const float BarWidth = 900f, BarHeight = 22f, BarTop = 22f + SignalLost.UI.HudCompass.TopInset, BarFrame = 3f, BarLabel = 26f, BarGap = 12f;
        private const float TrackerReserve = 460f + 36f + 16f; // the quest tracker's width and margin, plus a gap
        private static readonly Color BarFrameColor = new Color(0f, 0f, 0f, 0.7f);
        private static readonly Color BarTrack = new Color(0.25f, 0.08f, 0.04f, 0.9f);
        private static readonly Color NotchColor = new Color(0f, 0f, 0f, 0.85f);
        private static readonly Color HealGreen = new Color(0.2f, 0.95f, 0.4f);

        private GUIStyle barName;

        /// <summary>The scale the game's UI canvases use at this screen size (CanvasScaler, 1920x1080, match 0.5).</summary>
        private static float UiScale() =>
            Mathf.Max(0.5f, Mathf.Sqrt(Screen.width / 1920f * (Screen.height / 1080f)));

        /// <summary>The bar's fill by phase: amber, orange, red, then crimson from phase 4.</summary>
        public static Color PhaseColor(int phase) =>
            phase >= 4 ? new Color(0.75f, 0.08f, 0.2f) : phase == 3 ? new Color(0.9f, 0.12f, 0.12f)
            : phase == 2 ? new Color(1f, 0.35f, 0.15f) : new Color(0.9f, 0.6f, 0.15f);

        private void DrawBossBars()
        {
            if (Engaged.Count == 0) return;
            if (barName == null)
                barName = new GUIStyle(GUI.skin.label) { fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleLeft, clipping = TextClipping.Clip };

            float s = UiScale();
            float width = Mathf.Min(BarWidth * s, Screen.width * 0.7f, Screen.width - 2f * TrackerReserve * s);
            width = Mathf.Max(width, Screen.width * 0.3f); // tiny windows: overlap the tracker rather than vanish
            float height = BarHeight * s, frame = BarFrame * s, y = BarTop * s;
            barName.fontSize = Mathf.Max(11, Mathf.RoundToInt(20f * s));

            foreach (IBossBar boss in Engaged)
            {
                var track = new Rect((Screen.width - width) * 0.5f, y, width, height);
                Fill(new Rect(track.x - frame, track.y - frame, track.width + 2f * frame, track.height + 2f * frame), BarFrameColor);
                Fill(track, BarTrack);

                Color fill = PhaseColor(boss.DisplayPhase);
                if (boss.Regenerating) fill = Color.Lerp(fill, HealGreen, 0.5f + 0.5f * Mathf.Sin(Time.time * 6f));
                if (boss.InPhaseShift && Mathf.Sin(Time.time * 30f) > 0f) fill = Color.white;
                Fill(new Rect(track.x, track.y, track.width * Mathf.Clamp01(boss.HealthFraction), track.height), fill);

                float[] marks = boss.PhaseMarks;
                if (marks != null)
                    foreach (float mark in marks)
                        if (mark > 0f && mark < 1f)
                            Fill(new Rect(track.x + track.width * mark - 1.5f * s, track.y - frame, 3f * s, track.height + 2f * frame), NotchColor);

                // Just the name: no phase names on the bar (Christian, 12-04).
                Label(new Rect(track.x, track.yMax + 4f * s, track.width, BarLabel * s), boss.DisplayName, barName, Color.white);

                y += height + (4f + BarLabel + BarGap) * s;
            }
        }

        private static void Label(Rect rect, string text, GUIStyle style, Color color)
        {
            Color previous = GUI.color;
            GUI.color = new Color(0f, 0f, 0f, 0.75f * color.a);
            GUI.Label(new Rect(rect.x + 2f, rect.y + 2f, rect.width, rect.height), text, style);
            GUI.color = color;
            GUI.Label(rect, text, style);
            GUI.color = previous;
        }

        private static void Fill(Rect rect, Color color)
        {
            Color previous = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(rect, Texture2D.whiteTexture);
            GUI.color = previous;
        }
    }
}
