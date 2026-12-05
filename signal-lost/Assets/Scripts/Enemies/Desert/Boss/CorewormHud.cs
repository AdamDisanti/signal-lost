using UnityEngine;

namespace SignalLost.Enemies.Desert
{
    /// <summary>
    /// PLACEHOLDER IMGUI for the desert stage boss: the boss's name card, subtitles and full-screen fades for the
    /// cutscene. Its health bar and banners go through <see cref="MiniBossHud"/> (since 12-04 every boss but the final
    /// one shares that bar, which was restyled after this worm's own).
    /// The shared HUD prefab is untouched.
    /// </summary>
    public sealed class CorewormHud : MonoBehaviour
    {
        private static CorewormHud instance;
        private static WormBar bar;
        private static float fade, fadeFrom, fadeTo, fadeStart, fadeLength;
        private static Color fadeColor = Color.black;
        private static string cardTitle, cardSubtitle, subtitle;
        private static float cardStart, cardUntil, subtitleUntil;

        private Texture2D white;
        private GUIStyle titleStyle, subStyle, subtitleStyle;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            instance = null;
            bar = null;
            fade = fadeFrom = fadeTo = 0f;
            fadeLength = 0f;
            cardUntil = subtitleUntil = 0f;
        }

        public static void Ensure()
        {
            if (instance != null) return;
            instance = new GameObject("Coreworm HUD").AddComponent<CorewormHud>();
        }

        /// <summary>Shows the boss bar for this boss (null hides it).</summary>
        public static void ShowBoss(Coreworm worm)
        {
            Ensure();
            if (bar != null) MiniBossHud.Unregister(bar);
            bar = worm != null ? new WormBar(worm) : null;
            if (bar != null) MiniBossHud.Register(bar);
            // Its big bar is up: no second readout on the crosshair (12-05).
            if (worm != null)
                foreach (SignalLost.Combat.Health health in worm.GetComponentsInChildren<SignalLost.Combat.Health>(true)) health.HideReadout = true;
        }

        /// <summary>The worm as seen by the shared boss bar: its name, phase, health and phase notches.</summary>
        private sealed class WormBar : IBossBar
        {
            private const float ShiftFlash = 1f; // seconds the bar flashes white when a new phase starts

            public readonly Coreworm Worm;
            private readonly float[] marks;
            private int lastPhase;
            private float shiftUntil = float.NegativeInfinity;

            public WormBar(Coreworm worm)
            {
                Worm = worm;
                var thresholds = worm.PhaseThresholds;
                marks = new float[thresholds != null ? thresholds.Count : 0];
                for (int i = 0; i < marks.Length; i++) marks[i] = thresholds[i];
                lastPhase = worm.Phase;
            }

            /// <summary>Gone: destroyed or beaten.</summary>
            public bool Over => Worm == null || Worm.IsDefeated;

            public void Tick()
            {
                if (Worm == null) return;
                if (Worm.Phase != lastPhase)
                {
                    if (Worm.Phase > lastPhase) shiftUntil = Time.time + ShiftFlash;
                    lastPhase = Worm.Phase;
                }
            }

            // The bar shows only the name (no phase names, 12-04), plus "(invulnerable)" while it can't be hurt.
            public string DisplayName => Worm == null ? "" : Worm.Invulnerable ? Worm.DisplayName + "   (invulnerable)" : Worm.DisplayName;
            public int DisplayPhase => Worm != null ? Worm.Phase : 1;
            public string PhaseTitle => Worm == null ? "" : Worm.Invulnerable ? Worm.PhaseName + "   (invulnerable)" : Worm.PhaseName;
            public float HealthFraction => Worm != null ? Worm.HealthFraction : 0f;
            public float[] PhaseMarks => marks;
            public bool InPhaseShift => Time.time < shiftUntil;
            public bool Regenerating => false;
        }

        /// <summary>Fades the screen to <paramref name="alpha"/> (1 is solid) over some seconds.</summary>
        public static void FadeTo(float alpha, float seconds, Color? color = null)
        {
            Ensure();
            if (color.HasValue) fadeColor = color.Value;
            fadeFrom = fade;
            fadeTo = Mathf.Clamp01(alpha);
            fadeStart = Time.time;
            fadeLength = Mathf.Max(0.01f, seconds);
        }

        public static void NameCard(string title, string sub, float seconds)
        {
            Ensure();
            cardTitle = title;
            cardSubtitle = sub;
            cardStart = Time.time;
            cardUntil = Time.time + seconds;
        }

        /// <summary>A line of narration at the bottom of the screen.</summary>
        public static void Subtitle(string text, float seconds)
        {
            Ensure();
            subtitle = text;
            subtitleUntil = Time.time + seconds;
        }

        private void OnDestroy()
        {
            if (instance == this) instance = null;
            // Leaving the scene mid-fight: take the worm's bar off the shared list so the next scene doesn't show it.
            if (bar != null)
            {
                MiniBossHud.Unregister(bar);
                bar = null;
            }
        }

        private void Update()
        {
            if (bar != null)
            {
                bar.Tick();
                if (bar.Over) ShowBoss(null);
            }
            float k = fadeLength > 0f ? Mathf.Clamp01((Time.time - fadeStart) / fadeLength) : 1f;
            fade = Mathf.Lerp(fadeFrom, fadeTo, k);
        }

        private void OnGUI()
        {
            if (white == null)
            {
                white = Texture2D.whiteTexture;
                titleStyle = new GUIStyle(GUI.skin.label) { fontSize = 54, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
                subStyle = new GUIStyle(GUI.skin.label) { fontSize = 22, fontStyle = FontStyle.Italic, alignment = TextAnchor.MiddleCenter };
                subtitleStyle = new GUIStyle(GUI.skin.label) { fontSize = 22, alignment = TextAnchor.MiddleCenter, wordWrap = true };
            }
            GUI.depth = -10;

            if (Time.time < cardUntil)
            {
                float t = Time.time - cardStart, left = cardUntil - Time.time;
                float a = Mathf.Clamp01(t / 0.5f) * Mathf.Clamp01(left / 0.6f);
                Rect band = new Rect(0f, Screen.height * 0.3f, Screen.width, 130f);
                GUI.color = new Color(0f, 0f, 0f, 0.55f * a);
                GUI.DrawTexture(band, white);
                Shadowed(new Rect(0f, band.y + 10f, Screen.width, 70f), cardTitle, titleStyle, new Color(1f, 0.62f, 0.2f, a));
                Shadowed(new Rect(0f, band.y + 78f, Screen.width, 40f), cardSubtitle, subStyle, new Color(1f, 0.9f, 0.75f, a));
            }

            if (fade > 0.001f)
            {
                GUI.color = new Color(fadeColor.r, fadeColor.g, fadeColor.b, fade);
                GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), white);
            }

            if (Time.time < subtitleUntil && !string.IsNullOrEmpty(subtitle))
            {
                float a = Mathf.Clamp01((subtitleUntil - Time.time) / 0.4f);
                Shadowed(new Rect(Screen.width * 0.15f, Screen.height - 150f, Screen.width * 0.7f, 60f), subtitle, subtitleStyle, new Color(1f, 1f, 1f, a));
            }
            GUI.color = Color.white;
        }

        private static void Shadowed(Rect rect, string text, GUIStyle style, Color color)
        {
            GUI.color = new Color(0f, 0f, 0f, color.a * 0.8f);
            GUI.Label(new Rect(rect.x + 2f, rect.y + 2f, rect.width, rect.height), text, style);
            GUI.color = color;
            GUI.Label(rect, text, style);
        }
    }
}
