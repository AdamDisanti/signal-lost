using System;
using System.Collections;
using SignalLost.Cutscenes;
using SignalLost.Enemies;
using SignalLost.Inventory;
using SignalLost.NPC;
using SignalLost.Player;
using SignalLost.Progression;
using SignalLost.Enemies.Desert;
using SignalLost.Scanner;
using SignalLost.UI;
using UnityEngine;
using UnityEngine.InputSystem;

namespace SignalLost.Story
{
    /// <summary>
    /// The tutorial's story (meeting notes 10-22), from the crash to the merchant's shop:
    /// <list type="number">
    /// <item>Opening: the mechanic comes to in the burning cockpit, blacks out, catches two glimpses of Cavendish
    /// dragging them across the meadow, and wakes by his campfire with Cavendish sitting across from them.</item>
    /// <item>Cavendish's greeting sends them to search the crash site for their tools. The mining laser and the
    /// scanner are hidden in the wreck; coming back early gets a "keep looking".</item>
    /// <item>With both found, Cavendish tells of a big crab that left the wreck hugging a massive bottle.</item>
    /// <item>The crab (the merchant) waits in a hidden hollow with its ten cousins. Once the crab surrenders and the
    /// cousins are down, it walks back to camp and introduces itself (Eugene) and its shop.</item>
    /// <item>The shop opens; once an upgrade is bought, Cavendish sends the player to clear 10 frogs at the pond (three
    /// growing waves, <see cref="FrogWaves"/>), then warns of the Chief Toad.</item>
    /// <item>The toad rises from the pond (<see cref="ChiefToadEncounter"/>); beaten, he leaves his crown in the loot.
    /// The player sets it on a trophy stand at camp, Cavendish wraps up, and the demo's end card appears
    /// (meeting notes 10-23).</item>
    /// </list>
    /// NPCs ask this story what to say (<see cref="INpcStory"/>); quest signals steer the scanner and the tracker
    /// shows the current objective. Space skips the opening.
    /// </summary>
    public sealed partial class TutorialStory : MonoBehaviour, INpcStory
    {
        public enum Stage { Opening, Greeting, SearchGear, Fight, MerchantComing, MerchantIntro, FirstUpgrade, ShowCavendish, Frogs, FrogsDone, ChiefToad,
            ToadFight, ToadBeaten, TrophyPlaced, DemoComplete }

        [Header("Cast")]
        [SerializeField] private NpcActor cavendish;
        [SerializeField] private MerchantCrab merchant;
        [SerializeField] private PlayerLife player;

        [Header("Opening")]
        [Tooltip("Off: start awake by the fire (handy while testing).")]
        [SerializeField] private bool playOpening = true;
        [Tooltip("On: the opening is drone footage (the cutscene system, like the finale's). Off: the older first-person version through the mechanic's eyes.")]
        [SerializeField] private bool droneOpening = true;
        [Tooltip("The mechanic's eyes in the pilot seat.")]
        [SerializeField] private Transform cockpitView;
        [Tooltip("The smashed cockpit window Cavendish hauls the mechanic out through (its forward points out of the ship).")]
        [SerializeField] private Transform cockpitWindow;
        [Tooltip("Where the two glimpses of being dragged start, each facing back toward the wreck.")]
        [SerializeField] private Transform[] dragGlimpses = Array.Empty<Transform>();
        [SerializeField, Min(0.1f)] private float dragSpeed = 1.4f;
        [Tooltip("How far Cavendish's model is sunk onto his log while sitting; he stands up for the drag.")]
        [SerializeField, Min(0f)] private float cavendishSitDrop;

        [Header("Objectives")]
        [SerializeField] private ItemPickup laserPickup;
        [SerializeField] private ItemPickup scannerPickup;
        [Tooltip("The pond frogs Cavendish sends the player after (10 in three waves).")]
        [SerializeField] private FrogWaves frogs;
        [Tooltip("The Chief Toad's fight at the pond, armed by Cavendish's last quest.")]
        [SerializeField] private ChiefToadEncounter toad;

        private const string SearchTitle = "Salvage Run";
        private const string CrabTitle = "The Big Crab";

        private static readonly string[] CampMumble = { "Ugh... where...?", "...Is that a capybara?" };
        private static readonly string[] Greeting =
        {
            "Ah! You're awake. Splendid. For a moment there I thought I'd dragged a very dramatic corpse across the meadow.",
            "Cavendish, at your service. Stranded capybara, astronaut and, as of this afternoon, your rescuer.",
            "Gleebinglorb Republic, Maintenance Corps, says your patch. A space mechanic! Now that is a stroke of luck.",
            "Bad news first: your ship came down hard. Good news: it didn't take you with it.",
            "Before we try anything clever we'll need your tools. Search the crash site. Just follow the smoke."
        };
        private static readonly string[] BigCrab =
        {
            "You found them both! Look at you, all tooled up.",
            "Now, I didn't want to worry you earlier, but while I was dragging you out of there...",
            "...a big crab scuttled out of your wreck hugging a massive bottle. Held it like a newborn.",
            "It went north-east, past the rocks. Raise your scanner (press 2) and it should sniff the creature out.",
            "Fetch that bottle back. And do mind the claws."
        };
        private static readonly string[] MerchantIntro =
        {
            "Right. Introductions. Name's Eugene, proprietor of Bucket & Barter, finest shop on this rock.",
            "The bottle's yours, I suppose. Finders keepers was more of a guideline.",
            "Here's the deal: you bring me scrap, I sell you upgrades. Bits of wreck, critter leftovers, whatever you knock loose.",
            "And by the look of your pockets, my cousins left you plenty. Enough for your first upgrade, I'd say.",
            "Have a browse. Pick something shiny, then go and show off to the capybara. Just... no more hitting."
        };
        private static readonly string[] PondLife =
        {
            "Ooh, look at that! Very shiny. Very... dangerous-looking.",
            "Now then. The frogs down at the pond have been lobbing goo at my tent all week.",
            "There's a whole colony of them. Ten at least, and they keep hopping in.",
            "The pond's due north of camp. Thin them out, would you? Your scanner will find them.",
            "Mind the goo. It does not come out of fur."
        };
        private static readonly string[] ChiefToadLines =
        {
            "Ten frogs! You're a menace, mechanic. A useful menace.",
            "But listen... hear that? That deep, rumbling croak, under everything?",
            "I'm afraid we've rather annoyed the Chief Toad. Enormous fellow. Lives somewhere past the pond.",
            "He'll come looking for whoever did this. Best we find him first. Get yourself ready."
        };
        // Lore: Cavendish keeps every main ship part the bosses drop... for "safe keeping".
        private static readonly string[] SafeKeeping =
        {
            "Is that the ship's cooling system? Well I never. Hand it here, mechanic.",
            "I'll hold on to that for... safe keeping.",
            "Fine work out there, mechanic. Truly."
        };
        private static readonly string[] WrapUp =
        {
            "You did it! The Chief Toad, beaten by a space mechanic with a rusty laser. Splendid.",
            "And that crown looks rather fetching on the stand. Every chief we topple goes up there, I say.",
            "That cooling system's a start on the ship, too. There are plenty more parts out there, mind.",
            "Rest up by the fire, mechanic. Tomorrow: the Crystal Caves. Mind your head."
        };
        private const string GearUpTitle = "Kitted Out";
        private const string PondTitle = "Pond Life";
        private const string ToadTitle = "The Chief Toad";

        private Stage stage;
        private PlayerGear gear;
        private PlayerInventory pockets;
        private WakeUpSequence wake;
        private FirstPersonController movement;
        private CharacterController body;
        private PlayerArms hands;
        private Transform view;
        private float eyes;
        private bool skipped;
        private int nextReminder;

        public Stage Current => stage;
        public NpcActor Cavendish => cavendish;
        public MerchantCrab Merchant => merchant;
        public ChiefToadEncounter Toad => toad;
        /// <summary>The laser and scanner are back (the search is over once Cavendish hears it).</summary>
        public bool GearFound => HasAllGear;
        /// <summary>Tutorial completion time, for playtests.</summary>
        public TutorialRunTimer Timer { get; } = new TutorialRunTimer();
        public event Action<Stage> StageChanged;

        private void Awake()
        {
            if (player == null) player = FindAnyObjectByType<PlayerLife>();
            gear = player.GetComponent<PlayerGear>();
            pockets = player.GetComponent<PlayerInventory>();
            wake = player.GetComponent<WakeUpSequence>();
            movement = player.GetComponent<FirstPersonController>();
            body = player.GetComponent<CharacterController>();
            hands = player.GetComponent<PlayerArms>();
            view = player.GetComponentInChildren<Camera>(true).transform;
        }

        private void OnEnable()
        {
            pockets.Purchased += OnPurchased;
            if (frogs != null) frogs.Cleared += OnFrogsCleared;
            if (toad != null) { toad.Started += OnToadFight; toad.Beaten += OnToadBeaten; }
            SignalLost.Progression.TrophyPickup.PickedUp += OnTrophyPickedUp;
            SignalLost.Progression.TrophyStand.Placed += OnTrophyPlaced;
            gear.Collected += OnCollected;
            player.Respawned += OnRespawned;
            merchant.ArrivedHome += OnMerchantHome;
        }

        private void OnDisable()
        {
            pockets.Purchased -= OnPurchased;
            if (frogs != null) frogs.Cleared -= OnFrogsCleared;
            if (toad != null) { toad.Started -= OnToadFight; toad.Beaten -= OnToadBeaten; }
            SignalLost.Progression.TrophyPickup.PickedUp -= OnTrophyPickedUp;
            SignalLost.Progression.TrophyStand.Placed -= OnTrophyPlaced;
            gear.Collected -= OnCollected;
            player.Respawned -= OnRespawned;
            merchant.ArrivedHome -= OnMerchantHome;
        }

        private void Start()
        {
            Signal(cavendish, false);
            Signal(merchant, false);
            Signal(laserPickup, false);
            Timer.Begin();
            if (LoadSaveInstead()) return; // save/load (SaveLoad/TutorialStory.Save.cs): a loaded save skips the opening
            if (playOpening && droneOpening) DroneOpening();
            else if (playOpening) StartCoroutine(Opening());
            else BeginGreeting();
        }

        private void Update()
        {
            if (stage == Stage.Fight)
            {
                // The crab only leads the way home once the flask is picked up (12-07).
                if (merchant.IsDefeated && merchant.CousinsDown && gear.Has(PlayerItem.Flask)) EnterMerchantComing();
                else UpdateFightObjective();
            }
            else if (stage == Stage.Frogs) UpdateFrogObjective();
            else if (stage == Stage.ToadBeaten && (ShipPartDrop.CountFor(StageProgress.Tutorial) > 0) != partSeen)
            {
                partSeen = !partSeen; // the part is picked up by walking over it
                UpdateLootObjective();
            }
        }

        // ---------- NPC conversations (INpcStory) ----------

        public bool TalkTo(NpcActor npc, PlayerInteractor talker)
        {
            if (npc == cavendish) return TalkToCavendish();
            if (npc.Merchant == merchant) return TalkToMerchant();
            return false;
        }

        private bool TalkToCavendish()
        {
            NpcDialogue bubble = cavendish.Dialogue;
            switch (stage)
            {
                case Stage.Opening:
                    return true;
                case Stage.Greeting:
                    Converse(cavendish.transform, "Cavendish", "A Rude Awakening", Greeting, EnterSearch);
                    return true;
                case Stage.SearchGear when HasAllGear:
                    Converse(cavendish.transform, "Cavendish", CrabTitle, BigCrab, EnterFight);
                    return true;
                case Stage.SearchGear:
                    return Remind(bubble, gear.Has(PlayerItem.Scanner)
                        ? new[] { "Ooh, a scanner! Splendid. Now find that laser of yours; let the scanner do the sniffing." }
                        : gear.Has(PlayerItem.MiningLaser)
                            ? new[] { "A laser! Excellent. But there's more in that wreck, I'm sure of it. Keep looking." }
                            : new[] { "Back already? Your tools are still out there. Have a proper rummage around the wreck.",
                                      "Keep looking, mechanic. Follow the smoke; the wreck won't search itself." });
                case Stage.Fight:
                    return Remind(bubble, new[] { "North-east, past the rocks. That crab can't have gone far with a bottle that size." });
                case Stage.MerchantComing:
                    return Remind(bubble, new[] { "Is that crab following you home? How marvellous. I'll put the kettle on." });
                case Stage.MerchantIntro:
                    return Remind(bubble, new[] { "Go on, say hello to our new friend. I'll be right here." });
                case Stage.FirstUpgrade:
                    return Remind(bubble, new[] { "Before anything else, see Eugene and get yourself kitted out. A mechanic's only as good as their gear." });
                case Stage.ShowCavendish:
                    Converse(cavendish.transform, "Cavendish", PondTitle, PondLife, EnterFrogs);
                    return true;
                case Stage.Frogs:
                    return Remind(bubble, new[] { "Still croaking out there. I can hear them from here. Due north, mechanic." });
                case Stage.FrogsDone:
                    Converse(cavendish.transform, "Cavendish", ToadTitle, ChiefToadLines, EnterChiefToad);
                    return true;
                case Stage.ChiefToad:
                    return Remind(bubble, new[] { "He'll be at the pond, I'd wager. Patch yourself up first, and mind his beam." });
                case Stage.ToadFight:
                    return Remind(bubble, new[] { "Why are you here? There's a giant toad at the pond!" });
                case Stage.ToadBeaten when CarryingPart:
                    Converse(cavendish.transform, "Cavendish", "Safe Keeping", SafeKeeping, OnPartGiven);
                    return true;
                case Stage.ToadBeaten:
                    return Remind(bubble, pockets.HasKeyItem("chief_toad_crown")
                        ? new[] { "Is that his crown? Magnificent! Put it on the trophy stand by the tent, go on." }
                        : !partGiven && ShipPartDrop.CountFor(StageProgress.Tutorial) == 0
                            ? new[] { "You beat him? Then fetch what he dropped: his crown, and that bit of the ship he was wearing." }
                            : new[] { "Now that crown. Every chief we topple goes on the trophy stand by the tent." });
                case Stage.TrophyPlaced:
                    Converse(cavendish.transform, "Cavendish", "Trophy Night", WrapUp, EnterDemoComplete);
                    return true;
                default:
                    return false; // his own small talk
            }
        }

        private bool TalkToMerchant()
        {
            if (stage == Stage.MerchantComing)
                return Remind(merchant.Dialogue, new[] { "Walk now, talk later. Camp first!" });
            if (stage != Stage.MerchantIntro || !merchant.IsHome) return false;
            Converse(merchant.transform, "Eugene", "Bucket & Barter", MerchantIntro, EnterFirstUpgrade);
            return true;
        }

        // Short overhead lines (E to continue); repeat visits cycle through the options.
        private bool Remind(NpcDialogue bubble, string[] options)
        {
            if (bubble == null) return false;
            if (bubble.AdvanceManual()) return true;
            bubble.SpeakManual(options[nextReminder++ % options.Length]);
            return true;
        }

        private static void Converse(Transform owner, string speaker, string title, string[] lines, Action done) =>
            DialogueUi.Instance.BeginConversation(owner, speaker, title, lines, done);

        // ---------- Stages ----------

        private void SetStage(Stage next)
        {
            stage = next;
            Timer.Mark(next);
            StageChanged?.Invoke(next);
        }

        private void BeginGreeting()
        {
            SetStage(Stage.Greeting);
            GameplayOverlay.Instance.SetQuest("A Rude Awakening", "Talk to Cavendish.");
            Signal(cavendish, true);
            Converse(cavendish.transform, "Cavendish", "A Rude Awakening", Greeting, EnterSearch);
        }

        private void EnterSearch()
        {
            SetStage(Stage.SearchGear);
            Signal(cavendish, false);
            UpdateSearchObjective();
        }

        private bool HasAllGear => gear.Has(PlayerItem.MiningLaser) && gear.Has(PlayerItem.Scanner);

        private void OnCollected(PlayerItem item)
        {
            if (stage == Stage.SearchGear) UpdateSearchObjective();
        }

        private void UpdateSearchObjective()
        {
            bool laser = gear.Has(PlayerItem.MiningLaser), scanner = gear.Has(PlayerItem.Scanner);
            if (laser && scanner)
            {
                GameplayOverlay.Instance.SetQuest(SearchTitle, "Got everything. Head back to Cavendish's camp.");
                Signal(laserPickup, false);
                Signal(cavendish, true);
                return;
            }
            GameplayOverlay.Instance.SetQuest(SearchTitle,
                "Search the crash site for your tools. Follow the smoke.\n" + Check(laser, "Mining laser") + "\n" + Check(scanner, "Scanner"));
            Signal(laserPickup, scanner && !laser); // once the scanner is back, it locks onto the laser
        }

        private static string Check(bool done, string label) =>
            done ? $"<color={UiTheme.Hex(UiTheme.Good)}>[x] {label}</color>" : "[  ] " + label;

        private void EnterFight()
        {
            SetStage(Stage.Fight);
            Signal(cavendish, false);
            Signal(merchant, true);
            // The crab and its cousins only turn up in the hollow now (meeting notes 10-23; its Spawn After Quest flag).
            merchant.SpawnForQuest();
            merchant.BeginQuest();
            UpdateFightObjective();
        }

        private void UpdateFightObjective()
        {
            int left = 0;
            foreach (var cousin in merchant.Cousins) if (cousin != null && !cousin.IsDown) left++;
            string crab = merchant.IsDefeated ? "[x] The big crab gave up" : "[  ] Get the bottle back from the big crab";
            string cousins = left > 0 ? $"[  ] Bucket Brothers still swinging: {left}" : "[x] Bucket Brothers";
            string text = $"Find the crab north-east of camp, past the rocks. Raise the scanner with {SignalLost.Core.KeyBindings.Display("swap")}.\n" + crab + "\n" + cousins;
            if (merchant.IsDefeated)
            {
                // The flask must be picked up before the crab leads the way home (12-07); the scanner points at it.
                bool flask = gear.Has(PlayerItem.Flask);
                text += "\n" + Check(flask, "Pick up your flask");
                var drop = merchant.FlaskDrop;
                if (!flask && drop != null && !drop.TryGetComponent(out QuestSignalSource _)) drop.gameObject.AddComponent<QuestSignalSource>();
                Signal(drop, !flask);
                Signal(merchant, flask);
            }
            GameplayOverlay.Instance.SetQuest(CrabTitle, text);
        }

        private void EnterMerchantComing()
        {
            SetStage(Stage.MerchantComing);
            Signal(merchant, false);
            GameplayOverlay.Instance.SetQuest(CrabTitle, gear.Has(PlayerItem.Flask)
                ? "Follow the crab back to camp."
                : "Grab your bottle, then follow the crab back to camp.");
        }

        private void OnMerchantHome()
        {
            if (stage != Stage.MerchantComing) return;
            SetStage(Stage.MerchantIntro);
            Signal(merchant, true);
            GameplayOverlay.Instance.SetQuest(CrabTitle, "Talk to the crab (Eugene) at camp.");
            if (Vector3.Distance(player.transform.position, merchant.transform.position) < 5.5f) TalkToMerchant();
        }

        // After the introduction the shop opens; the next quest waits until something is bought.
        private void EnterFirstUpgrade()
        {
            SetStage(Stage.FirstUpgrade);
            merchant.MarkGreeted();
            if (pockets.Upgrades.Count > 0) { EnterShowCavendish(); return; }
            Signal(merchant, true);
            GameplayOverlay.Instance.SetQuest(GearUpTitle, "Buy your first upgrade from Eugene at Bucket & Barter.");
            merchant.OpenShop(false);
        }

        private void OnPurchased(Upgrade upgrade)
        {
            if (stage == Stage.FirstUpgrade && upgrade.OneOff) EnterShowCavendish();
        }

        private void EnterShowCavendish()
        {
            SetStage(Stage.ShowCavendish);
            Signal(merchant, false);
            Signal(cavendish, true);
            GameplayOverlay.Instance.SetQuest(GearUpTitle, "Show Cavendish your new gear.");
        }

        private void EnterFrogs()
        {
            SetStage(Stage.Frogs);
            Signal(cavendish, false);
            if (frogs != null) frogs.Begin();
            UpdateFrogObjective();
        }

        private void UpdateFrogObjective()
        {
            if (frogs == null) return;
            GameplayOverlay.Instance.SetQuest(PondTitle,
                $"Clear out the frogs at the pond, due north of camp. The scanner beeps faster as you near one.\n" +
                $"Frogs: {frogs.Defeated} / {frogs.Total}   (wave {Mathf.Max(1, frogs.Wave)} of {frogs.WaveCount})");
        }

        private void OnFrogsCleared()
        {
            if (stage != Stage.Frogs) return;
            SetStage(Stage.FrogsDone);
            Signal(cavendish, true);
            GameplayOverlay.Instance.SetQuest(PondTitle, $"All {frogs.Total} frogs cleared. Report back to Cavendish.");
        }

        // The Chief Toad waits under the pond from now on (meeting notes 10-23: he only appears once the quest is given).
        private void EnterChiefToad()
        {
            SetStage(Stage.ChiefToad);
            Signal(cavendish, false);
            if (toad != null) toad.Arm();
            GameplayOverlay.Instance.SetQuest(ToadTitle, "Find the Chief Toad at the pond, due north of camp, and defeat him.");
        }

        private void OnToadFight()
        {
            SetStage(Stage.ToadFight);
            GameplayOverlay.Instance.SetQuest(ToadTitle, "Defeat the Chief Toad. Dodge the beam, jump the waves, and keep the frogs off you.");
        }

        // After the fight two jobs remain: the crown on a trophy stand, and the cooling system (the boss's ship part) to
        // Cavendish, who keeps the ship parts "for safe keeping". When both are done, his wrap-up ends the demo.
        private bool partGiven, crownPlaced, partSeen;

        private bool CarryingPart => !partGiven && ShipPartDrop.CountFor(StageProgress.Tutorial) > 0;

        private void OnToadBeaten()
        {
            SetStage(Stage.ToadBeaten);
            if (toad.Trophy != null && !toad.Trophy.TryGetComponent(out QuestSignalSource _)) toad.Trophy.gameObject.AddComponent<QuestSignalSource>();
            UpdateLootObjective();
        }

        private void UpdateLootObjective()
        {
            bool hasCrown = pockets.HasKeyItem("chief_toad_crown"), hasPart = ShipPartDrop.CountFor(StageProgress.Tutorial) > 0;
            string crown = crownPlaced ? "[x] Crown on a trophy stand" : hasCrown ? "[  ] Set the crown on a trophy stand by the tent" : "[  ] Pick up his crown from the loot";
            string part = partGiven ? "[x] Cooling system given to Cavendish" : hasPart ? "[  ] Give the cooling system to Cavendish" : "[  ] Pick up the cooling system from the loot";
            GameplayOverlay.Instance.SetQuest(ToadTitle, "The Chief Toad is beaten! Take the loot home to camp.\n" + crown + "\n" + part);
            foreach (var stand in FindObjectsByType<SignalLost.Progression.TrophyStand>()) Signal(stand, hasCrown && !crownPlaced);
            Signal(cavendish, CarryingPart);
        }

        private void OnTrophyPickedUp(string id)
        {
            if (stage == Stage.ToadBeaten) UpdateLootObjective();
        }

        private void OnTrophyPlaced(string id)
        {
            if (stage != Stage.ToadBeaten) return;
            crownPlaced = true;
            FinishLootOrUpdate();
        }

        private void OnPartGiven()
        {
            partGiven = true;
            FinishLootOrUpdate();
        }

        private void FinishLootOrUpdate()
        {
            if (!crownPlaced || !partGiven) { UpdateLootObjective(); return; }
            SetStage(Stage.TrophyPlaced);
            foreach (var stand in FindObjectsByType<SignalLost.Progression.TrophyStand>()) Signal(stand, false);
            Signal(cavendish, true);
            GameplayOverlay.Instance.SetQuest(ToadTitle, "The crown is on the stand and Cavendish has the cooling system. Talk to him.");
        }

        private void EnterDemoComplete()
        {
            SetStage(Stage.DemoComplete);
            Signal(cavendish, false);
            // The boat at the south-west dock sails to the next island, the Crystal Caves, from now on (islands 11-07; final order 12-05).
            SignalLost.Progression.StageProgress.ClearStage(SignalLost.Progression.StageProgress.Tutorial, SignalLost.Progression.StageProgress.CrystalCaves);
            float time = Timer.Finish(); // the playtest time is still saved (tutorial-times.csv)
            // 12-06: the "Thanks for playing" card only ends the two-scene demo build. In the full game (and in the
            // editor, where every island is in Build Settings) the story carries on by boat to the Crystal Caves.
            if (Application.CanStreamedLevelBeLoaded(SignalLost.Progression.StageProgress.CrystalCaves))
            {
                GameplayOverlay.Instance.SetQuest("Set Sail", "Chief Toad defeated! Take the boat at the dock past camp to the Crystal Caves.", true);
                return;
            }
            GameplayOverlay.Instance.SetQuest(ToadTitle, "Chief Toad defeated. Thanks for playing the demo! The boat at the dock past camp can take you to the next island.", true);
            DemoEndCard.Show(time, Timer.Deaths);
        }

        private void OnRespawned()
        {
            Timer.CountDeath();
            merchant.ResetAfterPlayerRespawn();
            if (stage == Stage.MerchantComing && merchant.IsHome) OnMerchantHome();
        }

        private static void Signal(Component owner, bool on)
        {
            if (owner != null && owner.TryGetComponent(out QuestSignalSource signal)) signal.enabled = on;
        }

        // ---------- Testing (the developer menu, docs/dev-menu.md) ----------

        /// <summary>
        /// Testing: finishes the current step as if played, through the story's own paths: conversations are taken as
        /// heard, the tools and the flask are picked up, the crab gives up and goes home, the first upgrade is bought
        /// (Padded Overalls I, with the scrap the cousins would have dropped), the frogs are cleared and the cooling system
        /// is handed over. The Chief Toad's fight is left to the caller (bring him down; his loot drops the usual way).
        /// Returns what it did.
        /// </summary>
        public string CompleteCurrentForTests()
        {
            DialogueUi.Instance.CloseAll();
            Stage before = stage;
            var interactor = player.GetComponent<PlayerInteractor>();
            switch (stage)
            {
                case Stage.Opening:
                    SkipOpening();
                    break;
                case Stage.Greeting:
                    EnterSearch();
                    break;
                case Stage.SearchGear when !HasAllGear:
                    foreach (ItemPickup pickup in new[] { scannerPickup, laserPickup })
                        if (pickup != null && !gear.Has(pickup.Gear))
                        {
                            if (interactor == null || !pickup.Interact(interactor)) gear.Collect(pickup.Gear);
                            pickup.gameObject.SetActive(false);
                        }
                    UpdateSearchObjective();
                    break;
                case Stage.SearchGear:
                    EnterFight();
                    break;
                case Stage.Fight:
                case Stage.MerchantComing:
                    merchant.SettleForTests();
                    if (!gear.Has(PlayerItem.Flask)) gear.Collect(PlayerItem.Flask);
                    if (stage == Stage.Fight) EnterMerchantComing();
                    if (stage == Stage.MerchantComing) OnMerchantHome();
                    DialogueUi.Instance.CloseAll();
                    break;
                case Stage.MerchantIntro:
                    EnterFirstUpgrade();
                    break;
                case Stage.FirstUpgrade:
                    Upgrade first = UpgradeCatalog.Find("padded_overalls");
                    if (first != null)
                    {
                        foreach ((ScrapType type, int amount) in first.Cost) pockets.AddScrap(type, amount);
                        if (!pockets.Buy(first)) EnterShowCavendish();
                    }
                    else EnterShowCavendish();
                    break;
                case Stage.ShowCavendish:
                    EnterFrogs();
                    break;
                case Stage.Frogs:
                    if (frogs != null) frogs.FinishForTests();
                    else OnFrogsCleared();
                    break;
                case Stage.FrogsDone:
                    EnterChiefToad();
                    break;
                case Stage.ToadBeaten when CarryingPart:
                    OnPartGiven();
                    break;
                case Stage.TrophyPlaced:
                    EnterDemoComplete();
                    break;
                default:
                    return "nothing to complete at " + stage;
            }
            return $"{before} -> {stage}";
        }

        // ---------- Opening ----------

        private IEnumerator Opening()
        {
            SetStage(Stage.Opening);
            Transform cav = cavendish.transform;
            Vector3 seat = cav.position;
            Transform cavVisual = cav.Find("Visual");
            Vector3 seated = cavVisual != null ? cavVisual.localPosition : Vector3.zero;
            if (cavVisual != null) cavVisual.localPosition = seated + Vector3.up * cavendishSitDrop; // standing to drag
            Quaternion seatFacing = cav.rotation;
            movement.enabled = false;
            body.enabled = false;
            ShowHands(false);
            skipped = false;
            eyes = 0f;
            wake.SetEyes(0f);
            wake.SetHint("SPACE  skip");
            DialogueUi ui = DialogueUi.Instance;

            // 1. The cockpit: alarms, sparks and smoke through half-open eyes.
            if (cockpitView != null)
            {
                PlaceEyes(cockpitView.position, cockpitView.rotation);
                yield return Wait(1f);
                Say(ui, "Mechanic", "...ngh...");
                yield return EyesTo(0.3f, 0.8f);
                yield return Wait(0.6f);
                yield return EyesTo(0.05f, 0.5f);
                Say(ui, "Mechanic", "Why is everything... on fire...?");
                yield return EyesTo(0.55f, 0.9f);
                yield return Wait(1.8f);
                if (cockpitWindow != null)
                {
                    yield return PulledOut();
                }
                else
                {
                    yield return EyesTo(0f, 1f);
                    yield return Wait(0.8f);
                    Say(ui, "Cavendish", "Good heavens. Right, out you come, mechanic. Upsy-daisy.");
                    yield return Wait(2.6f);
                }
            }

            // 2. Dragged across the meadow: heels first, watching the wreck smoke behind, then a glimpse straight up
            //    at Cavendish's face, upside down.
            for (int i = 0; i < dragGlimpses.Length && !skipped; i++)
            {
                Transform glimpse = dragGlimpses[i];
                bool lookUp = i == dragGlimpses.Length - 1;
                Vector3 back = glimpse.forward;
                back.y = 0f;
                back.Normalize();
                Coroutine drag = StartCoroutine(Drag(glimpse, back, lookUp));
                yield return EyesTo(lookUp ? 0.5f : 0.4f, 0.8f);
                if (lookUp)
                {
                    Say(ui, "Cavendish", "You're heavier than you look, you know.");
                    yield return Wait(2.4f);
                    Say(ui, "Mechanic", "...capybara...?");
                    yield return Wait(1.6f);
                    Say(ui, "Cavendish", "Shh. Nearly there. Have a little nap.");
                }
                else
                {
                    Say(ui, "Cavendish", "Hang on, mate. I've got you.");
                }
                yield return Wait(2.2f);
                yield return EyesTo(0f, 0.9f);
                StopCoroutine(drag);
                yield return Wait(0.9f);
            }

            // 3. Awake by the fire, Cavendish across from them.
            if (skipped) ui.ClearSubtitle();
            cav.SetPositionAndRotation(seat, seatFacing);
            if (cavVisual != null) cavVisual.localPosition = seated; // back on his log
            Transform spawn = PlayerSpawnPoint.Current != null ? PlayerSpawnPoint.Current.transform : player.transform;
            player.transform.SetPositionAndRotation(spawn.position, Quaternion.Euler(0f, spawn.eulerAngles.y, 0f));
            view.localRotation = Quaternion.identity;
            body.enabled = true;
            ShowHands(true);
            wake.HideEyes();
            wake.Play(true, CampMumble);
            yield return new WaitUntil(() => !wake.Playing);
            BeginGreeting();
        }

        // Cavendish's face rises into the smashed side window; he reaches in and hauls the mechanic out through it, the
        // view tumbling past the frame and down onto the grass beside the wreck, then the eyes close.
        private IEnumerator PulledOut()
        {
            Transform cav = cavendish.transform;
            DialogueUi ui = DialogueUi.Instance;
            Vector3 window = cockpitWindow.position;
            Vector3 outward = Vector3.ProjectOnPlane(cockpitWindow.forward, Vector3.up).normalized;
            float head = CavendishHeadHeight();
            float reach = SignalLost.NPC.CavendishPose.ReachOf(cavendish); // the capybara's face is well ahead of his feet
            Quaternion facingIn = Quaternion.LookRotation(-outward);

            // He clambers up outside the window and peers in; the mechanic's eyes drift toward him.
            Vector3 peek = window + outward * (reach > 0f ? reach + 0.15f : 0.8f) + Vector3.up * (0.1f - head);
            Vector3 below = peek + Vector3.down * 0.7f;
            Vector3 eyeStart = view.position;
            Quaternion lookStart = view.rotation;
            Quaternion lookAtWindow = Quaternion.LookRotation(window + Vector3.up * 0.1f - eyeStart);
            for (float t = 0f; t < 1f && !CheckSkip(); t += Time.deltaTime / 1.1f)
            {
                float k = Mathf.SmoothStep(0f, 1f, t);
                view.rotation = Quaternion.Slerp(lookStart, lookAtWindow, k * 0.85f);
                cav.SetPositionAndRotation(Vector3.Lerp(below, peek, k), facingIn);
                yield return null;
            }
            Say(ui, "Cavendish", "Good heavens. Right, out you come, mechanic. Upsy-daisy.");
            yield return Wait(1.9f);

            // Hauled out head first through the frame, over the sill and down to the ground, looking up past him at
            // the sky and the smoking wreck.
            Vector3 landing = window + outward * 2.8f;
            landing.y = GroundBelow(landing) + 0.55f;
            Vector3 over = window + outward * 0.7f + Vector3.up * 0.35f;
            Quaternion lookOut = Quaternion.LookRotation(Vector3.up * 1.2f - outward, outward);
            Vector3 standing = landing + outward * (0.9f + reach);
            standing.y = GroundBelow(standing);
            for (float t = 0f; t < 1f && !CheckSkip(); t += Time.deltaTime / 1.5f)
            {
                float k = t * t * (3f - 2f * t);
                Vector3 eye = (1f - k) * (1f - k) * eyeStart + 2f * (1f - k) * k * over + k * k * landing;
                float tumble = Mathf.Sin(t * Mathf.PI) * 18f;
                PlaceEyes(eye, Quaternion.Slerp(lookAtWindow, lookOut, k) * Quaternion.Euler(tumble * 0.4f, 0f, tumble));
                // He backs away from the window, pulling, and ends up standing over the mechanic.
                cav.SetPositionAndRotation(Vector3.Lerp(peek, standing, Mathf.SmoothStep(0f, 1f, t * 1.3f)), facingIn);
                yield return null;
            }
            Say(ui, "Mechanic", "...hhh...");
            yield return Wait(0.9f);
            yield return EyesTo(0f, 1f);
            yield return Wait(0.8f);
        }

        // Roughly how far Cavendish's head is above his feet (he has no rig), for lining his face up with the window.
        private float CavendishHeadHeight()
        {
            Transform cav = cavendish.transform;
            var bounds = new Bounds(cav.position, Vector3.zero);
            foreach (Renderer part in cavendish.GetComponentsInChildren<Renderer>()) bounds.Encapsulate(part.bounds);
            return Mathf.Clamp(bounds.max.y - cav.position.y - 0.15f, 0.8f, 2.5f);
        }

        // Moves the mechanic (lying down, eyes at the glimpse's height) away from the wreck at walking pace, with
        // Cavendish backing along just ahead, bobbing with each step.
        private IEnumerator Drag(Transform glimpse, Vector3 back, bool lookUp)
        {
            Transform cav = cavendish.transform;
            Quaternion look = lookUp ? Quaternion.LookRotation(back) * Quaternion.Euler(-122f, 0f, 0f) : glimpse.rotation;
            for (float travelled = 0f; ; travelled += dragSpeed * Time.deltaTime)
            {
                Vector3 eye = glimpse.position - back * travelled;
                eye.y = GroundBelow(eye) + 0.55f;
                float sway = Mathf.Sin(Time.time * 4.2f);
                PlaceEyes(eye, look * Quaternion.Euler(sway * 1.5f, 0f, sway * 2.5f));
                Vector3 at = eye - back * (0.95f + SignalLost.NPC.CavendishPose.ReachOf(cavendish) * 0.8f);
                at.y = GroundBelow(at) + Mathf.Abs(sway) * 0.06f;
                cav.SetPositionAndRotation(at, Quaternion.LookRotation(back) * Quaternion.Euler(12f, 0f, sway * 4f));
                yield return null;
            }
        }

        private void PlaceEyes(Vector3 eye, Quaternion look)
        {
            Transform root = player.transform;
            root.rotation = Quaternion.Euler(0f, look.eulerAngles.y, 0f);
            root.position += eye - view.position;
            view.rotation = look;
        }

        private static float GroundBelow(Vector3 point) =>
            Physics.Raycast(point + Vector3.up * 5f, Vector3.down, out RaycastHit hit, 20f, ~0, QueryTriggerInteraction.Ignore) &&
            hit.collider.GetComponentInParent<PlayerLife>() == null && hit.collider.GetComponentInParent<NpcActor>() == null
                ? hit.point.y
                : point.y - 0.55f;

        private void ShowHands(bool show)
        {
            if (hands == null) return;
            hands.Show(show);
        }

        private void Say(DialogueUi ui, string speaker, string line)
        {
            if (!skipped) ui.Subtitle(speaker, line, 3f);
        }

        private IEnumerator EyesTo(float open, float seconds)
        {
            float from = eyes;
            for (float t = 0f; t < seconds && !CheckSkip(); t += Time.deltaTime)
            {
                eyes = Mathf.Lerp(from, open, Mathf.SmoothStep(0f, 1f, t / seconds));
                wake.SetEyes(eyes);
                yield return null;
            }
            eyes = skipped ? 0f : open;
            wake.SetEyes(eyes);
        }

        private IEnumerator Wait(float seconds)
        {
            for (float t = 0f; t < seconds && !CheckSkip(); t += Time.deltaTime) yield return null;
        }

        private bool CheckSkip()
        {
            if (!skipped && Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame) skipped = true;
            return skipped;
        }

        /// <summary>Skips the opening (as if Space was held). For tests and debugging.</summary>
        public void SkipOpening()
        {
            skipped = true;
            if (openingCutscene != null) CutscenePlayer.SkipCurrent();
        }

        // ---------- Opening, as drone footage (12-06) ----------

        private CutscenePlayer openingCutscene;
        private int dragging = -1;

        /// <summary>
        /// The crash in the cutscene format the finale uses: a drone circling the burning wreck while the mechanic comes
        /// to inside; Cavendish climbing up to the smashed window and hauling them out; two shots of him dragging them
        /// across the meadow by the shoulders; black, then the old wake-up by the campfire.
        /// </summary>
        private CrashFall crashFall;
        // The mechanic hauled out and dragged (12-06 playtest): the rigged body, limp, its hands held in Cavendish's mouth.
        private CutsceneMechanic hauled;

        // Where Cavendish has hold of the mechanic's wrists: in his mouth, under the front of his helmet.
        private Vector3 CavendishGrip()
        {
            Transform cav = cavendish.transform;
            return cav.position + cav.forward * (SignalLost.NPC.CavendishPose.ReachOf(cavendish) * 0.9f) + Vector3.up * CavendishHeadHeight() * 0.5f;
        }

        // Lies the rigged mechanic in the cockpit, head out of the window, its hands pinned to Cavendish's grip from here
        // to the end of the drag (the old figure's hands floated well short of him).
        private void SpawnHauled(CutscenePlayer p, Vector3 window, Vector3 outward)
        {
            hauled = CutsceneMechanic.Spawn(p, window - outward * 1.2f, Quaternion.LookRotation(Vector3.up, outward), false, "Dragged");
            if (hauled == null) return;
            hauled.PinHands(CavendishGrip, () => cavendish.transform.position);
            if (p.Drone != null) p.Drone.FigureLean = 0f;
        }

        private void DroneOpening()
        {
            SetStage(Stage.Opening);
            Transform cav = cavendish.transform;
            Vector3 seat = cav.position;
            Quaternion seatFacing = cav.rotation;
            Transform cavVisual = cav.Find("Visual");
            Vector3 seated = cavVisual != null ? cavVisual.localPosition : Vector3.zero;
            if (cavVisual != null) cavVisual.localPosition = seated + Vector3.up * cavendishSitDrop; // standing to drag
            ShowHands(false);
            wake.HideEyes();
            ScreenFade.Instance.Set(1f);
            float reach = SignalLost.NPC.CavendishPose.ReachOf(cavendish);

            Vector3 window = cockpitWindow != null ? cockpitWindow.position : (cockpitView != null ? cockpitView.position : cav.position);
            Vector3 outward = cockpitWindow != null ? Vector3.ProjectOnPlane(cockpitWindow.forward, Vector3.up).normalized
                : (cockpitView != null ? -Vector3.ProjectOnPlane(cockpitView.forward, Vector3.up).normalized : Vector3.forward);
            Vector3 side = Vector3.Cross(Vector3.up, outward);
            // Shots look at points just outside the hull: a focus inside it would pull the drone in through the plating.
            Vector3 wreck = window + outward * 0.8f;
            Vector3 Root() => player.transform.position;

            // 0. After the Prologue's blackout (12-06): the ship falls burning out of the sky, breaks up and hits.
            Transform hull = cockpitWindow != null ? cockpitWindow.parent : (cockpitView != null ? cockpitView.parent : null);
            Cutscene fall = CrashFall.Make(hull, out crashFall);

            Cutscene scene = Cutscene.Make("Opening: the crash")
                .Add(p =>
                {
                    if (cockpitView != null) PlaceEyes(cockpitView.position, cockpitView.rotation);
                    return null;
                })
                .Then(fall)
                // 1. The wreck burning in the meadow; the mechanic inside, coming to.
                .Orbit(() => wreck + Vector3.up * 0.5f, 20f, 8f, 6f, Mathf.Atan2(outward.x + side.x, outward.z + side.z) * Mathf.Rad2Deg, 50f, false)
                .FadeIn(1.6f)
                .Wait(0.6f)
                .Say("Mechanic", "...ngh...", 2f)
                .Say("Mechanic", "Why is everything... on fire...?")
                // 2. Cavendish clambers up to the smashed window and peers in.
                .Shot(() => window + outward * 5f + side * 3.2f + Vector3.up * 0.6f, () => window + outward * 0.5f, 44f, showPlayer: false)
                .Run(p => ClimbToWindow(p, window, outward, reach))
                .Say("Cavendish", "Good heavens. Right, out you come, mechanic. Upsy-daisy.")
                // 3. Hauled out through the frame onto the grass.
                .Shot(() => window + outward * 6f + side * 8f + Vector3.up * 2f, () => window + outward * 3f - Vector3.up * 0.6f, 48f, showPlayer: false)
                .Add(p => { SpawnHauled(p, window, outward); return null; })
                .Run(p => HaulOut(p, window, outward, reach))
                .Line("Mechanic", "...hhh...", 2f)
                .Wait(1.2f);

            // 4. Dragged across the meadow by the shoulders, the wreck smoking behind.
            for (int i = 0; i < dragGlimpses.Length; i++)
            {
                Transform glimpse = dragGlimpses[i];
                if (glimpse == null) continue;
                int index = i;
                bool last = i == dragGlimpses.Length - 1;
                Vector3 back = Vector3.ProjectOnPlane(glimpse.forward, Vector3.up).normalized; // toward the wreck
                Vector3 across = Vector3.Cross(Vector3.up, back);
                scene.FadeOut(0.7f)
                    .Add(p =>
                    {
                        dragging = index;
                        p.Background(DragAlong(p, glimpse.position, back, reach, index));
                        return null;
                    });
                if (!last)
                    scene.Shot(() => Root() - back * 1.2f + across * 5.5f + Vector3.up * 1.3f, () => Root() - back * 1.2f + Vector3.up * 0.4f, 45f, showPlayer: false)
                        .FadeIn(0.7f)
                        .Say("Cavendish", "Hang on, mate. I've got you.")
                        .Wait(1.2f);
                else
                    scene.Shot(() => Root() - back * 1f + across * 1.5f + Vector3.up * 8f, () => Root() - back * 1.4f, 50f, showPlayer: false)
                        .FadeIn(0.7f)
                        .Say("Cavendish", "You're heavier than you look, you know.")
                        .Say("Mechanic", "...capybara...?", 2f)
                        .Say("Cavendish", "Shh. Nearly there. Have a little nap.");
            }
            scene.FadeOut(1.4f)
                .Add(p => { p.KeepBlackAtEnd(); return null; });

            openingCutscene = scene.Play(() =>
            {
                // 5. Awake by the fire, Cavendish across from them (the eyelids open on the camp).
                openingCutscene = null;
                hauled = null;
                crashFall?.Restore();
                crashFall = null;
                dragging = -1;
                DialogueUi.Instance?.ClearSubtitle();
                cav.SetPositionAndRotation(seat, seatFacing);
                if (cavVisual != null) cavVisual.localPosition = seated;
                Transform spawn = PlayerSpawnPoint.Current != null ? PlayerSpawnPoint.Current.transform : player.transform;
                body.enabled = false;
                player.transform.SetPositionAndRotation(spawn.position, Quaternion.Euler(0f, spawn.eulerAngles.y, 0f));
                view.localRotation = Quaternion.identity;
                body.enabled = true;
                ShowHands(true);
                wake.SetEyes(0f);
                ScreenFade.Instance.Set(0f);
                wake.Play(true, CampMumble);
                StartCoroutine(GreetAfterWaking());
            });
        }

        private IEnumerator GreetAfterWaking()
        {
            yield return null;
            yield return new WaitUntil(() => !wake.Playing);
            BeginGreeting();
        }

        // Up the side of the wreck to the window, facing in.
        private IEnumerator ClimbToWindow(CutscenePlayer p, Vector3 window, Vector3 outward, float reach)
        {
            Transform cav = cavendish.transform;
            float head = CavendishHeadHeight();
            Quaternion facingIn = Quaternion.LookRotation(-outward);
            Vector3 peek = window + outward * (reach > 0f ? reach + 0.15f : 0.8f) + Vector3.up * (0.1f - head);
            Vector3 below = peek + Vector3.down * 0.9f + outward * 0.4f;
            for (float t = 0f; t < 1.3f && !p.Skipping; t += Time.deltaTime)
            {
                float k = Mathf.SmoothStep(0f, 1f, t / 1.3f);
                cav.SetPositionAndRotation(Vector3.Lerp(below, peek, k) + Vector3.up * Mathf.Abs(Mathf.Sin(t * 8f)) * 0.05f, facingIn);
                yield return null;
            }
            cav.SetPositionAndRotation(peek, facingIn);
        }

        // Head first out of the frame and down onto the grass, laid on their back; he backs off pulling and ends up
        // standing at their head.
        private IEnumerator HaulOut(CutscenePlayer p, Vector3 window, Vector3 outward, float reach)
        {
            Transform cav = cavendish.transform;
            Transform root = player.transform;
            Quaternion facingIn = Quaternion.LookRotation(-outward);
            Vector3 inside = window - outward * 0.6f + Vector3.down * 1f;
            Vector3 landing = window + outward * 2.8f; // clear of the sloping hull, on the grass
            landing.y = GroundBelow(landing) + 0.25f;
            Vector3 over = window + outward * 1.2f + Vector3.up * 0.4f;
            Vector3 start = cav.position;
            Vector3 standing = landing + outward * (2f + reach);
            standing.y = GroundBelow(standing);
            root.rotation = facingIn; // feet toward the ship, head out (they lean back onto it)
            for (float t = 0f; t < 1.6f && !p.Skipping; t += Time.deltaTime)
            {
                float k = Mathf.SmoothStep(0f, 1f, t / 1.6f);
                root.position = (1f - k) * (1f - k) * inside + 2f * (1f - k) * k * over + k * k * landing;
                if (p.Drone != null) p.Drone.FigureLean = Mathf.Lerp(40f, 88f, k);
                cav.SetPositionAndRotation(Vector3.Lerp(start, standing, Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / 1.6f * 1.3f))), facingIn);
                yield return null;
            }
            root.position = landing;
            if (p.Drone != null) p.Drone.FigureLean = 88f;
            cav.SetPositionAndRotation(standing, facingIn);
        }

        // Dragged away from the wreck at walking pace, lying on their back, Cavendish backing along at their head.
        private IEnumerator DragAlong(CutscenePlayer p, Vector3 from, Vector3 back, float reach, int index)
        {
            Transform cav = cavendish.transform;
            Transform root = player.transform;
            for (float travelled = 0f; dragging == index; travelled += dragSpeed * Time.deltaTime)
            {
                Vector3 at = from - back * travelled;
                at.y = GroundBelow(at) + 0.25f;
                root.SetPositionAndRotation(at, Quaternion.LookRotation(back));
                if (p.Drone != null) p.Drone.FigureLean = 88f;
                float sway = Mathf.Sin(Time.time * 4.2f);
                Vector3 c = at - back * (2f + reach * 0.8f);
                c.y = GroundBelow(c) + Mathf.Abs(sway) * 0.06f;
                cav.SetPositionAndRotation(c, Quaternion.LookRotation(back) * Quaternion.Euler(12f, 0f, sway * 4f));
                yield return null;
            }
        }
    }
}
