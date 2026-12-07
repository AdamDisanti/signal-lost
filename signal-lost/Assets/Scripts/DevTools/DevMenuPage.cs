using System.Collections.Generic;
using SignalLost.Core;
using SignalLost.Progression;
using SignalLost.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SignalLost.DevTools
{
    /// <summary>
    /// TESTING TOOL: Settings &gt; Developer (Adam, 12-06; docs/dev-menu.md), on the title screen and in the pause menu.
    /// A table of contents of the whole game: the islands down the left, the chosen island's quests on the right. Go on
    /// an island's first quest starts the island from its arrival; Go on a later quest fast-forwards to it. Underneath:
    /// complete the quest you're on, god mode, and the previous / next island. These replaced the old testing keys
    /// (End, the arrow keys, ]), so players can't set them off by accident.
    /// </summary>
    public sealed class DevMenuPage : MonoBehaviour
    {
        private const float IslandWidth = 270f, RowHeight = 46f, RowGap = 6f, Footer = 52f;

        private readonly List<Button> islandButtons = new List<Button>();
        private RectTransform questList;
        private TextMeshProUGUI questHeading, status, godLabel;
        private Button completeButton, previousButton, nextButton;
        private int shown = -1, shownCurrent = -2;
        private float nextRefresh;
        private string lastMessage;

        public static DevMenuPage Build(RectTransform page, Vector2 size)
        {
            var menu = page.gameObject.AddComponent<DevMenuPage>();
            menu.Create(page, size);
            return menu;
        }

        private void Create(RectTransform page, Vector2 size)
        {
            float listHeight = size.y - Footer - 40f - 2f * UiTheme.PadSmall;

            // The islands, in sailing order.
            TextMeshProUGUI islands = UiTheme.Label("Islands Heading", page, 22f, UiTheme.Muted, TextAlignmentOptions.MidlineLeft, FontStyles.Bold);
            UiTheme.Place(islands.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), Vector2.zero, new Vector2(IslandWidth, 30f));
            islands.text = "ISLANDS";
            for (int i = 0; i < StageSkip.StageCount; i++)
            {
                int island = i;
                Button button = UiTheme.Button("Island " + i, page, $"{i + 1}. {DevJump.IslandName(i)}", 22f);
                UiTheme.Place((RectTransform)button.transform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, -38f - i * (RowHeight + RowGap)),
                    new Vector2(IslandWidth, RowHeight));
                button.GetComponentInChildren<TextMeshProUGUI>().alignment = TextAlignmentOptions.MidlineLeft;
                button.GetComponentInChildren<TextMeshProUGUI>().margin = new Vector4(14f, 0f, 8f, 0f);
                button.onClick.AddListener(() => ShowIsland(island));
                islandButtons.Add(button);
            }
            TextMeshProUGUI how = UiTheme.Label("How", page, 18f, UiTheme.Muted, TextAlignmentOptions.TopLeft, FontStyles.Italic);
            UiTheme.Place(how.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, -46f - StageSkip.StageCount * (RowHeight + RowGap)),
                new Vector2(IslandWidth, listHeight - StageSkip.StageCount * (RowHeight + RowGap) - 8f));
            how.textWrappingMode = TextWrappingModes.Normal;
            how.text = "Pick an island, then Go on a quest. Its first quest starts the island from its arrival, cutscenes and all. " +
                       "Later quests fast-forward: everything before is played for you, with the loot, gear and map changes.";

            // The chosen island's quests.
            float right = IslandWidth + UiTheme.Pad;
            questHeading = UiTheme.Label("Quests Heading", page, 22f, UiTheme.Muted, TextAlignmentOptions.MidlineLeft, FontStyles.Bold);
            UiTheme.Place(questHeading.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(right, 0f), new Vector2(size.x - right, 30f));
            RectTransform area = UiTheme.Place(UiTheme.Rect("Quests", page), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(right, -38f),
                new Vector2(size.x - right - 18f, listHeight));
            questList = UiTheme.ScrollList(area);

            // The footer: the quest you're on, god mode, the next and previous island; a status line above it.
            status = UiTheme.Label("Status", page, 19f, UiTheme.Muted, TextAlignmentOptions.MidlineLeft, FontStyles.Italic);
            UiTheme.Place(status.rectTransform, Vector2.zero, Vector2.zero, new Vector2(0f, Footer + 4f), new Vector2(size.x, 30f));
            float x = 0f;
            completeButton = FooterButton(page, "Complete current quest", 260f, ref x, () => Report(DevJump.CompleteCurrentQuest()));
            Button god = FooterButton(page, "", 180f, ref x, () => { CheatMode.Toggle(); Refresh(); });
            godLabel = god.GetComponentInChildren<TextMeshProUGUI>();
            previousButton = FooterButton(page, "< Previous island", 165f, ref x, () => Report(DevJump.ToIsland(StageSkip.CurrentIndex - 1)));
            nextButton = FooterButton(page, "Next island >", 165f, ref x, () => Report(DevJump.ToIsland(StageSkip.CurrentIndex + 1)));

            DevJump.Finished += OnFinished;
            ShowIsland(Mathf.Max(0, StageSkip.CurrentIndex));
        }

        private static Button FooterButton(RectTransform page, string label, float width, ref float x, UnityEngine.Events.UnityAction clicked)
        {
            Button button = UiTheme.Button(label, page, label, 20f);
            UiTheme.Place((RectTransform)button.transform, Vector2.zero, Vector2.zero, new Vector2(x, 0f), new Vector2(width, Footer));
            button.onClick.AddListener(clicked);
            x += width + 10f;
            return button;
        }

        private void OnDestroy() => DevJump.Finished -= OnFinished;

        private void OnFinished(string message) => lastMessage = message;

        private void Report(bool started)
        {
            lastMessage = started ? "Working on it..." : "Busy: wait for the current jump (or voyage) to finish.";
            Refresh();
        }

        private void OnEnable()
        {
            shown = -1;
            ShowIsland(Mathf.Max(0, StageSkip.CurrentIndex));
        }

        private void Update()
        {
            if (Time.unscaledTime < nextRefresh) return;
            nextRefresh = Time.unscaledTime + 0.5f;
            Refresh();
        }

        // ---------- The quest list ----------

        private void ShowIsland(int island)
        {
            if (questList == null) return;
            shown = island;
            for (int i = 0; i < islandButtons.Count; i++)
            {
                bool selected = i == island;
                islandButtons[i].GetComponent<Image>().color = selected ? UiTheme.Accent : UiTheme.PanelLight;
                islandButtons[i].GetComponentInChildren<TextMeshProUGUI>().color = selected ? new Color(0.08f, 0.08f, 0.12f) : UiTheme.Text;
            }
            foreach (Transform row in questList) Destroy(row.gameObject);
            string[] quests = DevQuestLine.NamesFor(island);
            int current = CurrentQuestHere(island);
            shownCurrent = current;
            for (int q = 0; q < quests.Length; q++)
            {
                int quest = q;
                bool done = current >= 0 && q < current, now = q == current;
                Image back = UiTheme.Panel("Quest " + q, questList, q % 2 == 0 ? UiTheme.PanelLight : new Color(1f, 1f, 1f, 0.03f), now ? UiTheme.Edge : null, 0.5f);
                RectTransform row = back.rectTransform;
                row.anchorMin = new Vector2(0f, 1f);
                row.anchorMax = new Vector2(1f, 1f);
                row.pivot = new Vector2(0.5f, 1f);
                row.anchoredPosition = new Vector2(0f, -q * (RowHeight + RowGap));
                row.sizeDelta = new Vector2(0f, RowHeight);
                TextMeshProUGUI label = UiTheme.Label("Label", row, 21f, done ? UiTheme.Good : UiTheme.Text, TextAlignmentOptions.MidlineLeft);
                UiTheme.Stretch(label.rectTransform);
                label.rectTransform.offsetMin = new Vector2(UiTheme.PadSmall, 2f);
                label.rectTransform.offsetMax = new Vector2(-150f, -2f);
                label.enableAutoSizing = true;
                label.fontSizeMin = 14f;
                label.fontSizeMax = 21f;
                label.text = $"{(done ? "[x]" : now ? "<color=#FF9E38>></color>" : "   ")} {q + 1}. {quests[q]}{(now ? "  <i>(now)</i>" : "")}";
                Button go = UiTheme.Button("Go", row, q == 0 ? "From the start" : "Go", 19f);
                UiTheme.Place((RectTransform)go.transform, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-6f, 0f), new Vector2(136f, RowHeight - 8f));
                go.onClick.AddListener(() => Report(quest == 0 ? DevJump.ToIsland(island) : DevJump.ToQuest(island, quest)));
            }
            // The desert's boss skips (Lawson's Page Up / Page Down keys, moved here with the other testing tools, 12-06):
            // stood by Briarwing or Pitchclaw, everything before it done and its gauntlet cleared.
            int rows = quests.Length;
            if (island == StageSkip.IndexOfScene("DesertDunes"))
                foreach (BossSkip.Boss boss in new[] { BossSkip.Boss.Briarwing, BossSkip.Boss.Pitchclaw })
                    BossSkipRow(rows++, boss);
            questList.sizeDelta = new Vector2(0f, rows * (RowHeight + RowGap));
            questHeading.text = $"QUESTS: {DevJump.IslandName(island).ToUpperInvariant()}";
            Refresh();
        }

        private void BossSkipRow(int index, BossSkip.Boss boss)
        {
            Image back = UiTheme.Panel("Boss skip " + boss, questList, index % 2 == 0 ? UiTheme.PanelLight : new Color(1f, 1f, 1f, 0.03f), null, 0.5f);
            RectTransform row = back.rectTransform;
            row.anchorMin = new Vector2(0f, 1f);
            row.anchorMax = new Vector2(1f, 1f);
            row.pivot = new Vector2(0.5f, 1f);
            row.anchoredPosition = new Vector2(0f, -index * (RowHeight + RowGap));
            row.sizeDelta = new Vector2(0f, RowHeight);
            TextMeshProUGUI label = UiTheme.Label("Label", row, 21f, UiTheme.Muted, TextAlignmentOptions.MidlineLeft, FontStyles.Italic);
            UiTheme.Stretch(label.rectTransform);
            label.rectTransform.offsetMin = new Vector2(UiTheme.PadSmall, 2f);
            label.rectTransform.offsetMax = new Vector2(-150f, -2f);
            label.enableAutoSizing = true;
            label.fontSizeMin = 14f;
            label.fontSizeMax = 21f;
            label.text = $"    Boss skip: straight to {boss}";
            Button go = UiTheme.Button("Go", row, "Skip", 19f);
            UiTheme.Place((RectTransform)go.transform, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-6f, 0f), new Vector2(136f, RowHeight - 8f));
            go.onClick.AddListener(() =>
            {
                if (DevJump.Busy || StageSkip.CurrentIndex < 0)
                {
                    lastMessage = DevJump.Busy ? "Busy: wait for the current jump (or voyage) to finish." : "Boss skips work from a stage: start any island first.";
                    Refresh();
                    return;
                }
                PauseMenu.Current?.Resume();
                BossSkip.Go(boss);
            });
        }

        // The quest in progress if you're on that island now, else -1.
        private static int CurrentQuestHere(int island)
        {
            if (StageSkip.CurrentIndex != island) return -1;
            DevQuestLine line = DevQuestLine.ForOpenScene();
            return line != null ? line.Current : -1;
        }

        private void Refresh()
        {
            if (shown >= 0 && CurrentQuestHere(shown) != shownCurrent) { ShowIsland(shown); return; }
            int here = StageSkip.CurrentIndex;
            bool busy = DevJump.Busy;
            completeButton.interactable = !busy && here >= 0;
            previousButton.interactable = !busy && here > 0;
            nextButton.interactable = !busy && here >= 0 && here < StageSkip.StageCount - 1;
            godLabel.text = CheatMode.Enabled ? "God mode: ON" : "God mode: OFF";
            status.text = busy ? "Jumping..." : lastMessage ?? (here >= 0
                ? $"You're on {DevJump.IslandName(here)}. Testing tools: please say in your report if you used one."
                : "On the title screen: pick an island to start there. Testing tools: please say in your report if you used one.");
        }
    }
}
