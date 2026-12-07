using SignalLost.Core;
using SignalLost.Player;
using SignalLost.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SignalLost.Melee
{
    /// <summary>
    /// The boss combo's prompts (<see cref="BossCombo"/>), under the crosshair, in the game's UI style:
    /// <list type="bullet">
    /// <item>near a boss with Knuckles III: how much rage it takes, then "BOSS COMBO READY", how close to get and the
    /// key to pull onto it;</item>
    /// <item>on the boss: the punch count, hold the grip and press to punch, and a bar running down to when the grip goes;</item>
    /// <item>at the top: hold both buttons to slam, with a bar filling as they're held;</item>
    /// <item>after: the damage the combo did, or that the grip went.</item>
    /// </list>
    /// Hidden behind menus.
    /// </summary>
    public sealed class BossComboHud : MonoBehaviour
    {
        private const float PromptRange = 70f;

        private static BossComboHud instance;

        private CanvasGroup group;
        private RectTransform placed;
        private Image panel, barBack, bar;
        private TextMeshProUGUI title, line;
        private float shown;

        public static void Ensure()
        {
            if (instance == null) instance = UiTheme.CreateCanvas("Boss Combo HUD", 32).gameObject.AddComponent<BossComboHud>();
        }

        private void Awake() => Build();

        private void OnDestroy()
        {
            if (instance == this) instance = null;
        }

        private void Build()
        {
            var root = (RectTransform)transform;
            panel = UiTheme.Panel("Combo", root, UiTheme.PanelColor, new Color(RageHud.Gauss.r, RageHud.Gauss.g, RageHud.Gauss.b, 0.9f), 0.8f);
            RectTransform p = UiTheme.Place(panel.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 1f), new Vector2(0f, -70f), new Vector2(560f, 104f));
            placed = p;
            group = panel.gameObject.AddComponent<CanvasGroup>();
            group.blocksRaycasts = false;
            title = UiTheme.Label("Title", p, 34f, RageHud.Gauss, TextAlignmentOptions.Center, FontStyles.Bold);
            UiTheme.Place(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -6f), new Vector2(540f, 42f));
            title.textWrappingMode = TextWrappingModes.NoWrap;
            title.enableAutoSizing = true;
            title.fontSizeMin = 20f;
            title.fontSizeMax = 34f;
            line = UiTheme.Label("Line", p, 22f, UiTheme.Text, TextAlignmentOptions.Center);
            UiTheme.Place(line.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -48f), new Vector2(540f, 30f));
            line.textWrappingMode = TextWrappingModes.NoWrap;
            line.enableAutoSizing = true;
            line.fontSizeMin = 14f;
            line.fontSizeMax = 22f;
            barBack = UiTheme.Panel("Bar", p, new Color(0f, 0f, 0f, 0.5f), null, 0.3f);
            RectTransform b = UiTheme.Place(barBack.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 10f), new Vector2(500f, 9f));
            bar = UiTheme.Panel("Fill", b, RageHud.Gauss, null, 0.3f);
            bar.rectTransform.anchorMin = Vector2.zero;
            bar.rectTransform.anchorMax = Vector2.one;
            bar.rectTransform.offsetMin = bar.rectTransform.offsetMax = Vector2.zero;
        }

        private void Update()
        {
            BossCombo combo = BossCombo.Instance;
            bool show = combo != null && !UiMenus.FullScreenOpen && !UiMenus.AnyOpen && Fill(combo);
            shown = Mathf.MoveTowards(shown, show ? 1f : 0f, Time.unscaledDeltaTime * 6f);
            // Under the crosshair in first person; up out of the way of the climb in the third-person view.
            var view = combo != null ? combo.GetComponent<BossComboView>() : null;
            placed.anchoredPosition = new Vector2(0f, view != null && view.Showing ? 330f : -70f);
            group.alpha = shown;
        }

        // Sets the texts for what the player can do now; false when there's nothing to say.
        private bool Fill(BossCombo combo)
        {
            string punch = KeyBindings.Hint("attack"), magnet = KeyBindings.Hint("charge");
            float pulse = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 8f);
            switch (combo.Current)
            {
                case BossCombo.Step.Pulling:
                    Set("MAGNET LOCK", "Hold on!", RageHud.Gauss, 1f, RageHud.Gauss);
                    return true;
                case BossCombo.Step.Climbing:
                    Set($"BOSS COMBO  {combo.Punches} / {combo.PunchesNeeded}",
                        $"Hold <b>{magnet}</b> to grip, <b>{punch}</b> to punch higher!", RageHud.Gauss, combo.GripLeft,
                        combo.GripLeft > 0.35f ? RageHud.Gauss : UiTheme.Warning);
                    return true;
                case BossCombo.Step.SlamReady:
                    Set("SLAM!", $"Hold <b>{punch} + {magnet}</b> together", Color.Lerp(UiTheme.Accent, Color.white, pulse * 0.5f),
                        Mathf.Max(combo.SlamCharge, 0.02f), UiTheme.Accent);
                    return true;
            }

            // Just ended: how it went.
            float since = Time.time - combo.EndedAt;
            if (since < 2.2f)
            {
                if (combo.LastFinished) Set("COMBO SLAM!", $"{combo.LastDamage:0} damage", UiTheme.Accent, 0f, UiTheme.Accent);
                else Set("LOST YOUR GRIP", $"Keep holding <b>{magnet}</b> and keep punching to stay on", UiTheme.Warning, 0f, UiTheme.Warning);
                return true;
            }
            if (combo.Current != BossCombo.Step.None) return false;

            // Once the player has done a boss combo, stop telling them to use it (Adam, 12-06): no "ready" or "selected"
            // boxes for the rest of the run. The rage counter and the prompts during a combo stay.
            bool learned = SignalLost.Progression.CampSave.ComboUsed;

            // A boss is outlined in blue: one click away (Adam, 12-06).
            if (combo.Selected != null && !learned)
            {
                Set($"{combo.Selected.ClimbName.ToUpperInvariant()} SELECTED", $"<b>{magnet}</b>  Start the boss combo!",
                    Color.Lerp(ComboTargetFx.Blue, Color.white, 0.3f + pulse * 0.4f), 1f, ComboTargetFx.Blue);
                MechanicBriefing.ShowOnce(BossBriefings.ComboKey, () => BossBriefings.Combo(combo.StartRange, combo.RageNeeded, combo.PunchesNeeded));
                return true;
            }

            // Near a boss you could climb: what it takes, or that it's ready.
            PlayerFists fists = combo.GetComponent<PlayerFists>();
            RageMeter rage = combo.GetComponent<RageMeter>();
            if (fists == null || fists.KnuckleTier < combo.TierNeeded || rage == null) return false;
            IBossClimb boss = BossClimbs.Nearest(combo.transform.position, PromptRange);
            if (boss == null || !boss.CanBeClimbed) return false;
            if (rage.Stacks >= combo.RageNeeded && !learned)
            {
                var gear = combo.GetComponent<PlayerGear>();
                bool fistsOut = gear == null || gear.InHand == PlayerGear.Held.Fists;
                string how = !fistsOut ? $"<b>{KeyBindings.Hint("fists")}</b> fists, then hold <b>{magnet}</b> at {boss.ClimbName}"
                    : combo.InRange(boss) ? $"Aim at {boss.ClimbName} until it's outlined in blue"
                    : $"Get within {combo.StartRange:0} m of {boss.ClimbName}";
                Set("BOSS COMBO READY", how, Color.Lerp(RageHud.Gauss, Color.white, pulse * 0.5f), 1f, RageHud.Gauss);
                // The first time it's ready this run: how it works (Adam, 12-06).
                MechanicBriefing.ShowOnce(BossBriefings.ComboKey, () => BossBriefings.Combo(combo.StartRange, combo.RageNeeded, combo.PunchesNeeded));
                return true;
            }
            if (rage.Stacks == 0) return false;
            Set($"RAGE {Mathf.Min(rage.Stacks, combo.RageNeeded)} / {combo.RageNeeded}",
                rage.Stacks >= combo.RageNeeded ? "Rage full" : "Defeat enemies to build rage for a boss combo",
                new Color(RageHud.Gauss.r, RageHud.Gauss.g, RageHud.Gauss.b, 0.8f), rage.Stacks / (float)combo.RageNeeded,
                new Color(0.45f, 0.55f, 0.7f));
            return true;
        }

        private void Set(string heading, string text, Color headingColor, float fill, Color barColor)
        {
            title.text = heading;
            title.color = headingColor;
            line.text = text;
            barBack.gameObject.SetActive(fill > 0f);
            bar.rectTransform.anchorMax = new Vector2(Mathf.Clamp01(fill), 1f);
            bar.color = barColor;
        }
    }
}
