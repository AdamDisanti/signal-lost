using SignalLost.Core;
using SignalLost.Finale;
using UnityEngine;

namespace SignalLost.UI
{
    /// <summary>
    /// The boss mechanics' instruction windows (<see cref="MechanicBriefing"/>, Adam, 12-06): the finale's shield
    /// (robots), its two shield tasks (motes, mirrors) and the knuckles' boss combo, each with a diagram.
    /// </summary>
    public static class BossBriefings
    {
        public const string RobotsKey = "finale_robots", MotesKey = "finale_motes", MirrorsKey = "finale_mirrors", ComboKey = "boss_combo";

        private static readonly Color Shield = new Color(0.3f, 0.95f, 0.9f);
        private static readonly Color MechColor = new Color(0.22f, 0.24f, 0.3f);
        private static readonly Color RobotColor = new Color(0.95f, 0.35f, 0.25f);
        private static readonly Color Beam = new Color(1f, 0.92f, 0.6f);
        private static readonly Color PlayerColor = new Color(0.95f, 0.97f, 1f);
        private static readonly Color Gauss = new Color(0.45f, 0.9f, 1f);
        private static readonly Color Faint = new Color(0.74f, 0.79f, 0.9f);

        private static string Key(string id) => "<b>" + KeyBindings.Hint(id) + "</b>";

        private static string Clock(float seconds) => $"{Mathf.FloorToInt(seconds / 60f)}:{Mathf.FloorToInt(seconds % 60f):00}";

        public static MechanicBriefing.Content Robots(float wipeSeconds) => new MechanicBriefing.Content
        {
            Kicker = "FINAL BOSS: THE SHIELD",
            Title = "Break Cavendish's shield",
            Color = Shield,
            Steps =
                "Cavendish <b>can't be hurt</b> while his shield is up.\n" +
                "<color=#FF6A50>1.</color> Defeat <b>every robot mini-boss</b> he sends in.\n" +
                "<color=#FF6A50>2.</color> Finish the <b>shield task</b> (explained next).\n" +
                "Do both and the shield breaks.\n" +
                $"You have <b>{Clock(wipeSeconds)}</b> before his reactor <color=#FF4A3A><b>overloads and wipes you</b></color>.\n" +
                "<size=85%><color=#A9B4CC>Robots, task and timer are listed on the right, under your quest.</color></size>",
            Draw = d =>
            {
                d.Dot(new Vector2(0f, 60f), 250f, new Color(Shield.r, Shield.g, Shield.b, 0.35f), soft: true);
                d.Ring(new Vector2(0f, 60f), 210f, 6f, Shield);
                d.Box(new Vector2(0f, 60f), new Vector2(70f, 140f), MechColor, 0f, "MECH");
                d.Text(new Vector2(0f, 180f), "SHIELD", 20f, Shield);
                Vector2[] robots = { new Vector2(-210f, -120f), new Vector2(0f, -150f), new Vector2(210f, -120f) };
                foreach (Vector2 r in robots)
                {
                    d.Dot(r, 56f, RobotColor);
                    d.Box(r + new Vector2(0f, 44f), new Vector2(64f, 8f), new Color(0.3f, 0.95f, 0.9f));
                    d.Text(r + new Vector2(0f, -48f), "ROBOT", 18f, UiTheme.Text);
                    d.Arrow(r, new Vector2(0f, 60f) + (r - new Vector2(0f, 60f)).normalized * 112f, RobotColor, 4f, 34f);
                }
                d.Text(new Vector2(-200f, 150f), "+ SHIELD TASK", 20f, UiTheme.Accent);
            }
        };

        public static MechanicBriefing.Content Motes() => new MechanicBriefing.Content
        {
            Kicker = "SHIELD TASK 1",
            Title = "Light motes",
            Color = TaskCarrier.ChargedGold,
            Steps =
                "<color=#FFC640>1.</color> Destroy <b>gold Charged robots</b> (gold marker overhead). Each drops <b>3 motes</b>.\n" +
                "<color=#FFC640>2.</color> Walk over motes to <b>carry</b> them (up to 15).\n" +
                "<color=#FFC640>3.</color> Carried motes <b>fade one every 10 s</b>, so keep moving.\n" +
                "<color=#FFC640>4.</color> <b>Bank 15</b> at the ring of lamps by the mech.\n" +
                "<size=85%><color=#A9B4CC>Motes left on the ground fade after 25 s.</color></size>",
            Draw = d =>
            {
                Color gold = TaskCarrier.ChargedGold;
                Vector2 robot = new Vector2(-230f, 70f), motes = new Vector2(-85f, 70f), you = new Vector2(55f, 70f), bank = new Vector2(205f, 70f);
                d.Dot(robot, 62f, gold, "CHARGED\nROBOT");
                d.Dot(robot + new Vector2(0f, 50f), 20f, gold, soft: true);
                for (int i = 0; i < 3; i++) d.Dot(motes + new Vector2((i - 1) * 24f, (i == 1 ? 14f : 0f)), 20f, gold);
                d.Text(motes + new Vector2(0f, -40f), "3 MOTES", 18f, UiTheme.Text);
                d.Dot(you, 50f, PlayerColor, "YOU\n(carry 15)");
                for (int i = 0; i < 3; i++) d.Dot(you + new Vector2(-18f + i * 18f, 40f), 12f, gold);
                for (int i = 0; i < 15; i++)
                {
                    float a = i / 15f * Mathf.PI * 2f;
                    d.Dot(bank + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 46f, 12f, gold);
                }
                d.Dot(bank, 40f, new Color(gold.r, gold.g, gold.b, 0.4f), soft: true);
                d.Text(bank + new Vector2(0f, -78f), "BANK 15", 20f, gold);
                d.Arrow(robot, motes, gold, 4f, 44f);
                d.Arrow(motes, you, gold, 4f, 44f);
                d.Arrow(you, bank, gold, 4f, 52f);
                // The decay: a clock and a fading mote.
                d.Ring(new Vector2(-120f, -110f), 56f, 4f, Faint);
                d.Line(new Vector2(-120f, -110f), new Vector2(-120f, -92f), Faint, 4f);
                d.Line(new Vector2(-120f, -110f), new Vector2(-106f, -110f), Faint, 4f);
                d.Dot(new Vector2(-50f, -110f), 22f, gold);
                d.Arrow(new Vector2(-30f, -110f), new Vector2(20f, -110f), Faint, 3f);
                d.Dot(new Vector2(45f, -110f), 22f, new Color(gold.r, gold.g, gold.b, 0.25f));
                d.Text(new Vector2(-40f, -160f), "carried motes fade: 1 every 10 s", 18f, Faint, 420f);
            }
        };

        public static MechanicBriefing.Content Mirrors() => new MechanicBriefing.Content
        {
            Kicker = "SHIELD TASK 2",
            Title = "Bend the light beam",
            Color = TaskCarrier.PrismViolet,
            Steps =
                "The <b>sun lens</b> shines at mirror 1. The beam must go <b>lens, 1, 2, 3, then the mech</b>.\n" +
                "<color=#CC73FF>1.</color> Destroy a <b>violet Prism-Bot</b>: you become a <b>Lightbearer</b> for 30 s. Only Lightbearers can turn mirrors.\n" +
                "<color=#CC73FF>2.</color> Follow the beam to the mirror that sends it <b>the wrong way</b>.\n" +
                $"<color=#CC73FF>3.</color> {Key("interact")} turns it a quarter turn. When it points at the next mirror it <b>locks</b>.\n" +
                "<color=#CC73FF>4.</color> Lock all three and the beam burns through the shield.",
            Draw = d =>
            {
                Color violet = TaskCarrier.PrismViolet;
                Vector2 lens = new Vector2(-10f, -165f), m1 = new Vector2(-225f, -35f), m2 = new Vector2(215f, 0f), m3 = new Vector2(-95f, 105f), mech = new Vector2(85f, 150f);
                d.Line(lens, m1, Beam, 7f);
                d.Line(m1, m2, Beam, 7f);
                d.Line(m2, m3, Beam, 7f);
                d.Arrow(m3, mech, Beam, 7f, 0f);
                d.Dot(lens, 70f, new Color(1f, 0.85f, 0.4f, 0.5f), soft: true);
                d.Dot(lens, 40f, new Color(1f, 0.9f, 0.55f));
                d.Text(lens + new Vector2(-105f, 0f), "SUN LENS", 18f, UiTheme.Text);
                Mirror(d, m1, "1", Bisect(lens, m1, m2));
                Mirror(d, m2, "2", Bisect(m1, m2, m3));
                Mirror(d, m3, "3", Bisect(m2, m3, mech));
                d.Ring(mech + new Vector2(0f, 12f), 104f, 4f, Shield);
                d.Box(mech + new Vector2(0f, 12f), new Vector2(54f, 70f), MechColor, 0f, "MECH");
                // How to turn one.
                d.Text(new Vector2(-185f, 165f), $"{KeyBindings.Hint("interact")}: turn 90°\nlocks on target", 18f, violet, 240f);
                // The Lightbearer: Prism-Bot to the buff.
                Vector2 bot = new Vector2(160f, -150f);
                d.Dot(bot, 44f, violet, "PRISM-BOT");
                d.Arrow(bot + new Vector2(28f, 0f), bot + new Vector2(80f, 0f), violet, 3f);
                d.Text(bot + new Vector2(124f, 0f), "LIGHT-\nBEARER\n30 s", 16f, violet, 90f);
            }
        };

        private static float Bisect(Vector2 from, Vector2 at, Vector2 to)
        {
            Vector2 normal = ((to - at).normalized + (from - at).normalized).normalized;
            return Mathf.Atan2(normal.y, normal.x) * Mathf.Rad2Deg + 90f;
        }

        private static void Mirror(MechanicBriefing.Diagram d, Vector2 at, string number, float degrees)
        {
            d.Dot(at, 30f, new Color(0.3f, 0.3f, 0.36f));
            d.Box(at, new Vector2(60f, 12f), new Color(0.85f, 0.92f, 1f), degrees);
            d.Text(at + new Vector2(0f, -36f), "MIRROR " + number, 16f, UiTheme.Text);
        }

        public static MechanicBriefing.Content Combo(float startRange, int rageNeeded, int punches) => new MechanicBriefing.Content
        {
            Kicker = "KNUCKLES III",
            Title = "Boss combo",
            Color = Gauss,
            Steps =
                $"<color=#73E6FF>1.</color> Fists out ({Key("fists")}), <b>{rageNeeded}+ rage</b>, within <b>{startRange:0} m</b> of the boss.\n" +
                $"<color=#73E6FF>2.</color> Aim at it until it's <b><color=#5A8CFF>outlined in blue</color></b> and your knuckles spark, then <b>hold</b> {Key("charge")}: the magnet pulls you on.\n" +
                $"<color=#73E6FF>3.</color> <b>Keep holding</b> {Key("charge")} and press {Key("attack")} <b>{punches} times</b>: each punch hops you round and up.\n" +
                $"<color=#73E6FF>4.</color> At the top, hold <b>both</b> buttons to <b>SLAM</b>.\n" +
                $"<size=85%><color=#A9B4CC>Let go of {KeyBindings.Hint("charge")} and you fall off (rage kept). You can't be hurt while climbing.</color></size>",
            Draw = d =>
            {
                d.Ring(new Vector2(0f, -10f), 330f, 3f, new Color(0.35f, 0.6f, 1f, 0.8f)); // the blue outline: selected
                d.Box(new Vector2(0f, -10f), new Vector2(120f, 300f), MechColor, 0f, "BOSS");
                Vector2 prev = Vector2.zero;
                for (int i = 0; i < punches; i++)
                {
                    float a = i * Mathf.PI * 0.5f;
                    bool behind = Mathf.Cos(a) < -0.5f;
                    var at = new Vector2(Mathf.Sin(a) * 95f, -140f + i * 27f);
                    if (i > 0) d.Line(prev, at, new Color(Gauss.r, Gauss.g, Gauss.b, 0.5f), 3f);
                    d.Dot(at, 24f, behind ? new Color(Gauss.r, Gauss.g, Gauss.b, 0.35f) : Gauss);
                    d.Text(at + new Vector2(Mathf.Sin(a) >= 0f ? 26f : -26f, 0f), (i + 1).ToString(), 15f, UiTheme.Text, 40f);
                    prev = at;
                }
                d.Dot(new Vector2(0f, 168f), 70f, new Color(1f, 0.6f, 0.2f, 0.6f), soft: true);
                d.Text(new Vector2(0f, 168f), "SLAM!", 24f, UiTheme.Accent);
                d.Text(new Vector2(-215f, 90f), $"HOLD\n{KeyBindings.Hint("charge")}", 20f, Gauss, 150f);
                d.Text(new Vector2(-215f, -40f), $"{KeyBindings.Hint("attack")}\nx {punches}", 20f, Gauss, 150f);
                d.Text(new Vector2(215f, 150f), "BOTH\nBUTTONS", 20f, UiTheme.Accent, 150f);
                d.Arrow(new Vector2(160f, 150f), new Vector2(60f, 168f), UiTheme.Accent, 3f);
            }
        };
    }
}
