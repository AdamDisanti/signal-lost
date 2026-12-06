using SignalLost.Core;
using SignalLost.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SignalLost.Finale
{
    /// <summary>
    /// The final fight's HUD, in the game's UI style: Cavendish's boss bar at the top (name, phase, notches where the
    /// shield goes up, and a teal "SHIELDED" cover while he is immune), the shield panel at the right under the quest
    /// tracker while the shield is up (Adam, 12-06: the overload timer, the robots with their health, and the task's
    /// progress, as a checklist), and the crew call-in at the lower right (ready, in the fight, or cooling down).
    /// Created by <see cref="FinaleEncounter"/>; hidden behind full-screen menus.
    /// </summary>
    public sealed class FinaleHud : MonoBehaviour
    {
        private static readonly Color Fill = new Color(0.95f, 0.36f, 0.14f), ShieldColor = new Color(0.3f, 0.95f, 0.9f, 0.85f);

        private FinaleEncounter encounter;
        private GameObject boss, crew;
        private RectTransform bar, crewBar;
        private Image fill, shieldCover, crewFill;
        private TextMeshProUGUI phase, shieldLabel, attack, crewLabel;
        private float shown;
        private readonly RobotRow[] robotRows = new RobotRow[6];

        // The shield panel (right side, under the quest tracker).
        private const float SideWidth = 460f, RowHeight = 40f;
        private RectTransform side, clockBar, taskBar;
        private Image clockFill, taskFill;
        private TextMeshProUGUI sideHeader, sideClock, robotsLine, taskLine, taskDetail, footer;

        private sealed class RobotRow
        {
            public GameObject Root;
            public TextMeshProUGUI Name;
            public Image Fill;
        }

        public static FinaleHud Ensure(FinaleEncounter encounter)
        {
            var hud = UiTheme.CreateCanvas("Finale HUD", 20).gameObject.AddComponent<FinaleHud>();
            hud.encounter = encounter;
            return hud;
        }

        private void Awake() => Build();

        private void Build()
        {
            var root = (RectTransform)transform;
            Image panel = UiTheme.Panel("Boss", root, UiTheme.PanelColor, UiTheme.Edge, 1f);
            RectTransform p = UiTheme.Place(panel.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -16f - HudCompass.TopInset), new Vector2(820f, 112f));
            boss = panel.gameObject;
            TextMeshProUGUI name = UiTheme.Label("Name", p, 30f, UiTheme.Accent, TextAlignmentOptions.MidlineLeft, FontStyles.Bold);
            UiTheme.Place(name.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(24f, -10f), new Vector2(520f, 40f));
            name.text = "CAVENDISH  <size=70%><color=#A9B4CC>in THE SAFEKEEPER</color></size>";
            phase = UiTheme.Label("Phase", p, 24f, UiTheme.Text, TextAlignmentOptions.MidlineRight, FontStyles.Bold);
            UiTheme.Place(phase.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-24f, -12f), new Vector2(260f, 36f));

            Image back = UiTheme.Panel("Bar", p, new Color(0f, 0f, 0f, 0.6f), null, 0.4f);
            bar = UiTheme.Place(back.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 30f), new Vector2(770f, 26f));
            fill = UiTheme.Panel("Fill", bar, Fill, null, 0.4f);
            fill.rectTransform.anchorMin = Vector2.zero;
            fill.rectTransform.anchorMax = Vector2.one;
            fill.rectTransform.offsetMin = new Vector2(3f, 3f);
            fill.rectTransform.offsetMax = new Vector2(-3f, -3f);
            shieldCover = UiTheme.Panel("Shield", bar, ShieldColor, null, 0.4f);
            UiTheme.Stretch(shieldCover.rectTransform);
            shieldLabel = UiTheme.Label("Shielded", bar, 18f, new Color(0.05f, 0.15f, 0.15f), TextAlignmentOptions.Center, FontStyles.Bold);
            shieldLabel.enableAutoSizing = true; // the task line can run long
            shieldLabel.fontSizeMin = 11f;
            shieldLabel.fontSizeMax = 18f;
            UiTheme.Stretch(shieldLabel.rectTransform);
            shieldLabel.text = "REPAIRING";
            attack = UiTheme.Label("Attack", p, 18f, UiTheme.Muted, TextAlignmentOptions.MidlineLeft, FontStyles.Italic);
            UiTheme.Place(attack.rectTransform, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(26f, 4f), new Vector2(500f, 24f));

            Image crewPanel = UiTheme.Panel("Crew", root, UiTheme.PanelColor, UiTheme.Edge, 0.8f);
            RectTransform c = UiTheme.Place(crewPanel.rectTransform, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-24f, 190f), new Vector2(330f, 74f));
            crew = crewPanel.gameObject;
            crewLabel = UiTheme.Label("Label", c, 20f, UiTheme.Text, TextAlignmentOptions.MidlineLeft, FontStyles.Bold);
            UiTheme.Place(crewLabel.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(16f, -6f), new Vector2(300f, 32f));
            Image crewBack = UiTheme.Panel("Bar", c, new Color(0f, 0f, 0f, 0.55f), null, 0.4f);
            crewBar = UiTheme.Place(crewBack.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 12f), new Vector2(296f, 16f));
            crewFill = UiTheme.Panel("Fill", crewBar, UiTheme.Good, null, 0.4f);
            crewFill.rectTransform.anchorMin = Vector2.zero;
            crewFill.rectTransform.anchorMax = Vector2.one;
            crewFill.rectTransform.offsetMin = new Vector2(2f, 2f);
            crewFill.rectTransform.offsetMax = new Vector2(-2f, -2f);
            BuildSide(root);
            boss.SetActive(false);
            crew.SetActive(false);
        }

        private void BuildSide(RectTransform root)
        {
            Image back = UiTheme.Panel("Shield Panel", root, UiTheme.PanelColor, ShieldColor, 0.8f);
            side = UiTheme.Place(back.rectTransform, Vector2.one, Vector2.one, new Vector2(-36f, -36f), new Vector2(SideWidth, 300f));
            sideHeader = SideLabel("Header", 24f, ShieldColor, FontStyles.Bold);
            sideClock = SideLabel("Clock", 26f, UiTheme.Text, FontStyles.Bold, TextAlignmentOptions.TopRight);
            clockBar = Bar("Clock Bar", 10f, out clockFill);
            robotsLine = SideLabel("Robots", 24f, UiTheme.Text, FontStyles.Bold);
            for (int i = 0; i < robotRows.Length; i++)
            {
                RectTransform r = UiTheme.Place(UiTheme.Rect("Robot " + i, side), new Vector2(0f, 1f), new Vector2(0f, 1f), Vector2.zero,
                    new Vector2(SideWidth - 2f * UiTheme.Pad - 30f, 32f));
                TextMeshProUGUI label = UiTheme.Label("Name", r, 18f, UiTheme.Muted, TextAlignmentOptions.MidlineLeft, FontStyles.Bold);
                UiTheme.Place(label.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), Vector2.zero, new Vector2(SideWidth - 2f * UiTheme.Pad - 30f, 20f));
                Image barBack = UiTheme.Panel("Bar", r, new Color(0f, 0f, 0f, 0.55f), null, 0.3f);
                RectTransform b = UiTheme.Place(barBack.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, -22f), new Vector2(SideWidth - 2f * UiTheme.Pad - 30f, 10f));
                Image f = UiTheme.Panel("Fill", b, new Color(0.95f, 0.35f, 0.25f), null, 0.3f);
                f.rectTransform.anchorMin = Vector2.zero;
                f.rectTransform.anchorMax = Vector2.one;
                f.rectTransform.offsetMin = new Vector2(1f, 1f);
                f.rectTransform.offsetMax = new Vector2(-1f, -1f);
                robotRows[i] = new RobotRow { Root = r.gameObject, Name = label, Fill = f };
            }
            taskLine = SideLabel("Task", 24f, UiTheme.Text, FontStyles.Bold);
            taskBar = Bar("Task Bar", 14f, out taskFill);
            taskDetail = SideLabel("Detail", 20f, UiTheme.Muted, FontStyles.Normal);
            footer = SideLabel("Footer", 18f, UiTheme.Muted, FontStyles.Italic);
            footer.text = "Both done: the shield breaks";
            side.gameObject.SetActive(false);
        }

        private TextMeshProUGUI SideLabel(string name, float size, Color color, FontStyles style, TextAlignmentOptions align = TextAlignmentOptions.TopLeft)
        {
            TextMeshProUGUI label = UiTheme.Label(name, side, size, color, align, style);
            UiTheme.Place(label.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), Vector2.zero, new Vector2(SideWidth - 2f * UiTheme.Pad, size * 1.3f));
            return label;
        }

        private RectTransform Bar(string name, float height, out Image fillImage)
        {
            Image back = UiTheme.Panel(name, side, new Color(0f, 0f, 0f, 0.55f), null, 0.3f);
            RectTransform b = UiTheme.Place(back.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), Vector2.zero, new Vector2(SideWidth - 2f * UiTheme.Pad, height));
            fillImage = UiTheme.Panel("Fill", b, UiTheme.Good, null, 0.3f);
            fillImage.rectTransform.anchorMin = Vector2.zero;
            fillImage.rectTransform.anchorMax = Vector2.one;
            fillImage.rectTransform.offsetMin = new Vector2(1f, 1f);
            fillImage.rectTransform.offsetMax = new Vector2(-1f, -1f);
            return b;
        }

        // Lays a row out at y (from the panel's top) and returns the y under it.
        private static float Row(RectTransform rect, float x, float y, float height, float gap = 8f)
        {
            rect.anchoredPosition = new Vector2(x, -y);
            return y + height + gap;
        }

        // A checklist number, or DONE in green (the UI font has no tick glyph).
        private static string Tick(bool done, int number) => done ? "<color=#8FE6A8>DONE</color>" : $"<color=#FF9E38>{number}.</color>";

        private void UpdateSide(bool show)
        {
            side.gameObject.SetActive(show);
            if (!show) return;
            side.anchoredPosition = new Vector2(-36f, -(GameplayOverlay.TrackerBottom > 0f ? GameplayOverlay.TrackerBottom + 14f : 36f));
            float pad = UiTheme.Pad, y = pad;

            // The overload clock.
            float wipe = encounter.WipeLeft, total = Mathf.Max(1f, encounter.WipeSeconds);
            bool urgent = wipe >= 0f && wipe < 30f;
            bool paused = SignalLost.UI.MechanicBriefing.Showing;
            sideHeader.text = "SHIELD UP";
            sideClock.text = wipe >= 0f ? $"<size=70%><color=#A9B4CC>OVERLOAD</color></size> {Mathf.FloorToInt(wipe / 60f)}:{Mathf.FloorToInt(wipe % 60f):00}" + "" : "";
            // Grey while an instruction window holds the clock.
            sideClock.color = paused ? UiTheme.Muted : urgent && Mathf.Repeat(Time.unscaledTime, 0.8f) < 0.4f ? UiTheme.Warning : UiTheme.Text;
            Row(sideHeader.rectTransform, pad, y, 30f, 0f);
            y = Row(sideClock.rectTransform, pad, y, 30f);
            clockFill.rectTransform.anchorMax = new Vector2(wipe >= 0f ? Mathf.Clamp01(wipe / total) : 0f, 1f);
            clockFill.color = urgent ? UiTheme.Warning : wipe / total < 0.5f ? UiTheme.Accent : UiTheme.Good;
            y = Row(clockBar, pad, y, 10f, 16f);

            // 1. The robots, each with its health.
            int left = encounter.RobotsLeft, all = encounter.RobotsTotal;
            robotsLine.text = $"{Tick(left == 0 && all > 0, 1)}  Defeat the robots   <color=#A9B4CC>{all - left} / {all}</color>";
            y = Row(robotsLine.rectTransform, pad, y, 30f, 4f);
            int shownRows = 0;
            foreach (FinaleRobots.Robot robot in encounter.Robots)
            {
                if (!robot.Alive || shownRows >= robotRows.Length) continue;
                RobotRow row = robotRows[shownRows++];
                row.Root.SetActive(true);
                row.Name.text = robot.Name.ToUpperInvariant();
                row.Fill.rectTransform.anchorMax = new Vector2(Mathf.Clamp01(robot.Health.Normalized), 1f);
                y = Row((RectTransform)row.Root.transform, pad + 30f, y, 32f, 6f);
            }
            for (int i = shownRows; i < robotRows.Length; i++) robotRows[i].Root.SetActive(false);
            y += 8f;

            // 2. The task, its progress, and what to do next.
            float progress = 0f;
            string detail = "";
            MoteTask motes = encounter.Motes;
            BeamTask beam = encounter.Beam;
            if (motes != null)
            {
                taskLine.text = $"{Tick(motes.Done, 2)}  Bank light motes   <color=#A9B4CC>{motes.Banked} / {MoteTask.Needed}</color>";
                progress = motes.Banked / (float)MoteTask.Needed;
                taskFill.color = TaskCarrier.ChargedGold;
                detail = motes.Done ? "Done!"
                    : motes.Carried > 0 ? $"Carrying <b>{motes.Carried}</b>: next fades in {motes.DecayLeft * MoteTask.DecaySeconds:0} s. Bank them!"
                    : motes.OnGround > 0 ? $"<b>{motes.OnGround}</b> motes on the ground: pick them up"
                    : "Destroy <color=#FFC640>gold Charged robots</color> for motes";
            }
            else if (beam != null)
            {
                int locked = 0;
                foreach (MirrorPylon mirror in beam.Mirrors) if (mirror != null && mirror.Locked) locked++;
                taskLine.text = $"{Tick(beam.Done, 2)}  Bend the light beam   <color=#A9B4CC>{locked} / 3 locked</color>";
                progress = beam.Done ? 1f : locked / 3f;
                taskFill.color = TaskCarrier.PrismViolet;
                string next = beam.Reached <= 3 && !beam.OnShield ? $"The beam stops at <b>mirror {beam.Reached}</b>. " : "";
                detail = beam.Done ? "Done!"
                    : beam.OnShield ? "The beam is burning the shield!"
                    : Lightbearer.Active ? next + $"<color=#CC73FF>LIGHTBEARER {Lightbearer.Left:0} s</color>: turn it with {KeyBindings.Hint("interact")}"
                    : next + "Destroy a <color=#CC73FF>violet Prism-Bot</color> to turn mirrors";
            }
            else taskLine.text = "";
            y = Row(taskLine.rectTransform, pad, y, 30f, 4f);
            taskFill.rectTransform.anchorMax = new Vector2(Mathf.Clamp01(progress), 1f);
            y = Row(taskBar, pad, y, 14f, 6f);
            taskDetail.text = detail;
            float detailHeight = taskDetail.GetPreferredValues(detail, SideWidth - 2f * pad, 0f).y;
            taskDetail.rectTransform.sizeDelta = new Vector2(SideWidth - 2f * pad, detailHeight);
            y = Row(taskDetail.rectTransform, pad, y, detailHeight, 10f);
            y = Row(footer.rectTransform, pad, y, 24f, 0f);
            side.sizeDelta = new Vector2(SideWidth, y + pad);
        }

        private bool notched;

        private void AddNotches()
        {
            notched = true;
            foreach (float at in encounter.Mech.ShieldThresholds)
            {
                Image notch = UiTheme.Block("Notch", bar, new Color(1f, 1f, 1f, 0.85f));
                notch.rectTransform.anchorMin = new Vector2(at, 0f);
                notch.rectTransform.anchorMax = new Vector2(at, 1f);
                notch.rectTransform.sizeDelta = new Vector2(3f, 8f);
                notch.rectTransform.anchoredPosition = Vector2.zero;
            }
            shieldCover.transform.SetAsLastSibling();
            shieldLabel.transform.SetAsLastSibling();
        }

        private void Update()
        {
            if (encounter == null) { Destroy(gameObject); return; }
            CavendishMech mech = encounter.Mech;
            bool fight = encounter.Current == FinaleEncounter.State.Fighting && mech.Current != CavendishMech.State.Dormant;
            bool visible = !UiMenus.FullScreenOpen;
            boss.SetActive(visible && (fight || (encounter.Current == FinaleEncounter.State.Won && Time.time - shown < 4f)));
            if (fight) shown = Time.time;
            if (boss.activeSelf)
            {
                if (!notched) AddNotches();
                fill.rectTransform.anchorMax = new Vector2(Mathf.Clamp01(mech.HealthFraction), 1f);
                fill.color = mech.Phase >= 3 ? new Color(0.9f, 0.12f, 0.12f) : mech.Phase == 2 ? new Color(1f, 0.25f, 0.12f) : Fill;
                bool shielded = mech.Shielded;
                shieldCover.gameObject.SetActive(shielded);
                shieldLabel.gameObject.SetActive(shielded);
                if (shielded)
                {
                    shieldCover.color = new Color(ShieldColor.r, ShieldColor.g, ShieldColor.b, 0.55f + 0.25f * Mathf.Sin(Time.time * 5f));
                    shieldLabel.text = "SHIELDED: break it (see the right)";
                    shieldLabel.color = new Color(0.05f, 0.15f, 0.15f);
                }
                phase.text = mech.Current == CavendishMech.State.Defeated ? "DOWN!" : $"PHASE {mech.Phase} / 3";
                attack.text = string.IsNullOrEmpty(mech.AttackName) ? "" : mech.AttackName + "!";
            }

            UpdateSide(boss.activeSelf && mech.Shielded && (encounter.Motes != null || encounter.Beam != null || encounter.RobotsTotal > 0));

            CrewCallIn call = encounter.Crew;
            crew.SetActive(visible && call != null && call.Enabled);
            if (!crew.activeSelf) return;
            string key = KeyBindings.Hint("call_crew");
            if (call.Active)
            {
                crewLabel.text = $"Eugene's crew: in the fight  <color=#A9B4CC>{call.ActiveRemaining:0} s</color>";
                crewFill.color = UiTheme.Accent;
                crewFill.rectTransform.anchorMax = new Vector2(call.ActiveRemaining / CrewCallIn.Duration, 1f);
            }
            else if (call.CooldownRemaining > 0f)
            {
                crewLabel.text = $"<color=#A9B4CC>{key} Eugene's crew  {call.CooldownRemaining:0} s</color>";
                crewFill.color = UiTheme.Muted;
                crewFill.rectTransform.anchorMax = new Vector2(1f - call.CooldownRemaining / CrewCallIn.Cooldown, 1f);
            }
            else
            {
                crewLabel.text = $"{key} Call Eugene's crew!";
                crewFill.color = UiTheme.Good;
                crewFill.rectTransform.anchorMax = Vector2.one;
            }
        }
    }
}
