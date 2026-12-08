using System.Linq;
using SignalLost.Core;
using SignalLost.Cutscenes;
using SignalLost.Player;
using SignalLost.Scanner;
using SignalLost.Story;
using SignalLost.UI;
using SignalLost.World;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace SignalLost.NPC
{
    /// <summary>
    /// Talking to Cavendish from anywhere (Adam's playtest, 12-07): R (rebindable, "radio") does what E on Cavendish
    /// does, over the radio. Quest popups stay open at any distance and his short lines come as subtitles. A hint at the
    /// right of the HUD shows the key, and says when he has news (his quest signal is on). Walking up to him still works.
    /// Cavendish never hands over anything physical, so every talk works by radio; the boat still needs a visit.
    /// Made on every scene load; it hides itself where there is no Cavendish (menus, cutscene scenes).
    /// </summary>
    public sealed class CavendishRadio : MonoBehaviour
    {
        private static CavendishRadio instance;

        private NpcActor cavendish;
        private QuestSignalSource news;
        private PlayerInteractor player;
        private CanvasGroup group;
        private TextMeshProUGUI label;
        private float nextLook;
        private int shownVersion = -1;
        private bool shownNews, hadNews;
        private float newsSince = -1f;

        /// <summary>How many times the "radio him" pop-up has shown this session (tests).</summary>
        public static int PopupsShown { get; private set; }

        /// <summary>"walk up, or press [R] to radio him": for quest texts that send the player to Cavendish.</summary>
        public static string Hint => $"walk up, or press {KeyBindings.Hint("radio")} to radio him";

        /// <summary>The scene's Cavendish, when the radio can reach him now (tests).</summary>
        public static NpcActor Reachable => instance != null && instance.CanCall() ? instance.cavendish : null;

        /// <summary>The hint shows (tests).</summary>
        public static bool HintShowing => instance != null && instance.group.alpha > 0.5f;

        /// <summary>The hint is saying Cavendish has news (tests).</summary>
        public static bool NewsShowing => HintShowing && instance.shownNews;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Boot()
        {
            if (instance != null) return;
            Canvas canvas = UiTheme.CreateCanvas("Cavendish Radio", 31);
            DontDestroyOnLoad(canvas.gameObject);
            instance = canvas.gameObject.AddComponent<CavendishRadio>();
            instance.Build((RectTransform)canvas.transform);
            SceneManager.sceneLoaded += (_, _) => { if (instance != null) { instance.nextLook = 0f; instance.hadNews = false; instance.newsSince = -1f; } };
        }

        /// <summary>Calls Cavendish, as pressing the radio key does. False when he can't be reached now.</summary>
        public static bool Call()
        {
            if (instance == null || !instance.CanCall()) return false;
            return instance.Radio();
        }

        private void Build(RectTransform root)
        {
            Image panel = UiTheme.Panel("Radio", root, UiTheme.PanelColor, UiTheme.Edge, 1f);
            UiTheme.Place(panel.rectTransform, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-28f, GameHud.BottomReserved + 200f), new Vector2(330f, 44f));
            group = panel.gameObject.AddComponent<CanvasGroup>();
            group.alpha = 0f;
            group.interactable = false;
            group.blocksRaycasts = false;
            label = UiTheme.Label("Text", panel.rectTransform, 22f, UiTheme.Text, TextAlignmentOptions.Center);
            UiTheme.Stretch(label.rectTransform, 6f);
        }

        private void Update()
        {
            if (Time.unscaledTime >= nextLook || cavendish == null || player == null) Look();
            bool can = CanCall();
            bool hasNews = can && news != null && news.enabled;
            NewsPopup(news != null && news.enabled && cavendish != null);
            float alpha = can && !UiMenus.AnyOpen ? 1f : 0f;
            if (group.alpha != alpha) group.alpha = alpha;
            if (alpha > 0f && (shownVersion != KeyBindings.Version || shownNews != hasNews))
            {
                shownVersion = KeyBindings.Version;
                shownNews = hasNews;
                label.text = hasNews
                    ? $"<b>{KeyBindings.Hint("radio")}</b>  <color={UiTheme.Hex(UiTheme.Accent)}>Cavendish has news!</color>"
                    : $"<b>{KeyBindings.Hint("radio")}</b>  <color={UiTheme.Hex(UiTheme.Muted)}>Radio Cavendish</color>";
            }
            if (hasNews) label.alpha = 0.75f + 0.25f * Mathf.Sin(Time.unscaledTime * 5f);
            else if (label.alpha != 1f) label.alpha = 1f;

            if (can && !UiMenus.AnyOpen && !KeyBindings.Listening && KeyBindings.WasPressed("radio")) Radio();
        }

        // When Cavendish gets news (a job done, a report due), a pop-up says to radio him rather than walk back
        // (Adam, 12-07). It waits until the radio can reach him and no menu or cutscene is up, so it isn't missed.
        private void NewsPopup(bool newsNow)
        {
            if (!newsNow) { hadNews = false; newsSince = -1f; return; }
            if (hadNews) return;
            if (newsSince < 0f) newsSince = Time.unscaledTime;
            if (Time.unscaledTime - newsSince < 1.5f || !CanCall() || UiMenus.AnyOpen || DialogueUi.Instance == null || DialogueUi.Instance.PopupOpen) return;
            hadNews = true;
            PopupsShown++;
            SignalLost.Enemies.Desert.MiniBossHud.Message("Cavendish has news", new Color(1f, 0.85f, 0.35f), 4f,
                $"Press {KeyBindings.Hint("radio")} to radio him - no need to walk back");
        }

        private void Look()
        {
            nextLook = Time.unscaledTime + 1f;
            cavendish = FindObjectsByType<NpcActor>(FindObjectsInactive.Exclude)
                .FirstOrDefault(npc => npc.Kind == NpcActor.Role.Cavendish && npc.isActiveAndEnabled);
            news = cavendish != null ? cavendish.GetComponent<QuestSignalSource>() : null;
            player = FindAnyObjectByType<PlayerInteractor>();
        }

        private bool CanCall()
        {
            if (cavendish == null || !cavendish.isActiveAndEnabled || player == null || !player.isActiveAndEnabled) return false;
            if (CutscenePlayer.Playing || IslandVoyage.InProgress) return false;
            if (player.Life != null && player.Life.IsDead) return false;
            // The tutorial: not before the mechanic has met him (he's the one who hands over the radio's twin, the scanner).
            var tutorial = FindAnyObjectByType<TutorialStory>();
            if (tutorial != null && tutorial.Current < TutorialStory.Stage.SearchGear) return false;
            return cavendish.CanInteract(player);
        }

        private bool Radio()
        {
            DialogueUi ui = DialogueUi.Instance;
            NpcDialogue bubble = cavendish.Dialogue;
            if (bubble != null) bubble.Radio = true;
            ui.ExpectRadio(cavendish.transform);
            bool talked;
            try { talked = cavendish.Interact(player); }
            finally { ui.ExpectRadio(null); }
            if (bubble != null && !bubble.IsManual) bubble.Radio = false;
            if (!talked) ui.Subtitle("Cavendish (radio)", "Nothing new, mechanic. Carry on.", 3f);
            SignalLost.Audio.Sfx.Play("ui_click", 0.6f);
            return true;
        }

        private void OnDestroy()
        {
            if (instance == this) instance = null;
        }
    }
}
