using System;
using SignalLost.Enemies.Caves;
using SignalLost.Enemies.Desert;
using SignalLost.Inventory;
using SignalLost.NPC;
using SignalLost.Player;
using SignalLost.Progression;
using SignalLost.Scanner;
using SignalLost.UI;
using UnityEngine;

namespace SignalLost.Story
{
    /// <summary>
    /// The Crystal Caves' story (docs/crystal-caves-flow.md), the caves' version of <see cref="DesertStory"/>.
    /// <list type="number">
    /// <item>Cavendish, at camp, gives three jobs in a fixed order. Each: three <see cref="QuestTask"/>s (all armed at
    /// once), then its mini-boss (hidden until the tasks are done), which drops its ship part and a trophy.</item>
    /// <item>The trophy goes on the caves' rack at camp; then a talk with Cavendish hands him the part, which he keeps.
    /// Only parts handed to him count toward the Axolotl's gate (<see cref="AxolotlLair.PartCount"/>).</item>
    /// <item>With all three handed in and the Crystal Disruptor owned, the deep chamber's <see cref="AxolotlLair"/> lets
    /// the fight start. The Axolotl drops the Flight Control Module and its trophy, a gill frond.</item>
    /// <item>The player walks back to camp and sets the gill frond on the rack; then Cavendish wraps up and the boat at
    /// the dock can depart (<see cref="HomeStage"/>).</item>
    /// </list>
    /// Progress is for the current Play session only, apart from the trophies, which the camp remembers.
    /// </summary>
    public sealed partial class CavesStory : MonoBehaviour, INpcStory
    {
        /// <summary>The Cave Axolotl's trophy (dropped by this story, like the mini-bosses').</summary>
        public const string AxolotlTrophyId = "cave_axolotl_gill";
        /// <summary>Cleared once Cavendish wraps up (the axolotl's trophy is on the rack): the dock's boat sails after it.</summary>
        public const string HomeStage = "CrystalCavesHome";

        public enum Stage { Welcome, Knuckles, KnuckleReport, Tasks, Hunt, Fight, Loot, Report, Finale, FinaleFight, FinaleLoot, Homecoming, Done }

        /// <summary>One of Cavendish's jobs: three tasks, then a mini-boss (the Beetles are four).</summary>
        [Serializable]
        public sealed class Job
        {
            public string title = "Job";
            [Tooltip("Hidden until the tasks are done (the boss, or the Beetles' band with its members inside).")]
            public GameObject group;
            [Tooltip("Every boss in the fight. The job's boss is beaten when all are dead.")]
            public DesertMiniBoss[] bosses = Array.Empty<DesertMiniBoss>();
            public string bossName = "";
            public string partName = "";
            public string trophyId = "";
            public QuestTask[] tasks = Array.Empty<QuestTask>();
            [TextArea] public string taskObjective = "";
            public string taskLabel = "Done";
            [TextArea] public string huntObjective = "";
            [TextArea] public string fightObjective = "";
            [Tooltip("Cavendish's reminders while the tasks are being done.")]
            public string[] taskReminders = Array.Empty<string>();
        }

        [Header("Cast")]
        [SerializeField] private NpcActor cavendish;
        [Tooltip("The respawn point moves here (by the camp fire) after the first talk with Cavendish. Until then it is at the dock.")]
        [SerializeField] private Transform campRespawn;

        [Header("Knuckle Down (before the jobs)")]
        [Tooltip("The gauss forge: its mini-game makes the Gaussian Brass Knuckles. Empty: the welcome goes straight to job 1.")]
        [SerializeField] private ForgeBench forge;
        [Tooltip("The gather nodes on the ledge whose parts the forge needs, worked with the forge hammer.")]
        [SerializeField] private ForgeNode[] nodes = Array.Empty<ForgeNode>();
        [Tooltip("The crystals sealing the cave mouth, broken only by punches.")]
        [SerializeField] private PunchPost[] posts = Array.Empty<PunchPost>();

        [Header("Jobs")]
        [SerializeField] private Job[] jobs = Array.Empty<Job>();
        [Tooltip("The caves' trophy stands at camp (the scanner points here while a trophy is carried).")]
        [SerializeField] private TrophyStand[] rack = Array.Empty<TrophyStand>();

        [Header("Finale")]
        [SerializeField] private AxolotlLair lair;
        [Tooltip("Where the scanner leads for the finale (the chamber).")]
        [SerializeField] private QuestSignalSource chamberSignal;

        private const string StoryTitle = "Crystal Clear";
        private const string KnuckleTitle = "Knuckle Down";
        private const string FinaleTitle = "The Deep Chamber";
        private const string HomeTitle = "All Packed";

        private static readonly string[] Welcome =
        {
            "Ah, there you are! Mind your step. The rocks are slippery and I've already lost a biscuit to the sea.",
            "Splendid news: the Flight Control Module is in that cave. My whiskers are quite certain of it.",
            "Less splendid news: something big is curled up in a chamber at the end of the ledge, sitting on it like an egg.",
            "And three smaller bits of your ship have wandered off with the locals: a signal amplifier, an antenna array and a power cell.",
            "Bring them to me one at a time, and a little something from each thief for the trophy stands. I'll keep the parts safe.",
            "Before anything else: crystal has grown right across the cave mouth, and you can't punch through that with bare hands.",
            "I've set a gauss forge up on the flat bit below the camp, to the west. The makings are lying about the ledge: brass scrap, gauss ore, an old machine casing.",
            "Take the forge hammer to them, then forge yourself something to put on those fists."
        };
        private static readonly string[] KnuckleReport =
        {
            "Look at you, all brass and sparks! And the cave mouth's clear. Those will do nicely on the cave's rougher residents.",
            "Here, a little scrap for the trouble. Don't spend it all on Eugene.",
            "Now, the Beetles. A band, apparently, rehearsing at the far end of the ledge, south-west of the way in. They've dropped concert tickets all over the place. Your scanner will find them."
        };
        private const int KnuckleScrapPay = 5;
        // Telling Cavendish about the knuckles (in person or by radio) is what lets them at the crystals (Adam, 12-07:
        // the sealing crystals had a health bar and could be punched before the quest got there).
        private static readonly string[] KnucklesShown =
        {
            "Brass knuckles! Proper ones, coil and all. You look positively dangerous.",
            "Now, those crystals sealing the cave mouth. Bolts bounce off them, but a good thump should do it.",
            "Fists up, and punch your way in."
        };
        private bool postsArmed;
        private static readonly string[][] Reports =
        {
            new[]
            {
                "The signal amplifier! And a wing case, up on the rack already. Very shiny. Hand the amplifier here; I'll keep it safe.",
                "Next: the Shard Mole. It's been tunnelling under the south end of the ledge and knocking the cave's crystals loose.",
                "Raise your scanner to find the red crystals, and put them back in their sockets. The digging should lead you right to it.",
                "And don't go near the edge. That drop goes a long way down."
            },
            new[]
            {
                "The antenna array! A bit muddy, but aren't we all. And a hide on the rack! I shall use it as a rug. Safe keeping, as ever.",
                "Last of the three: the Geode Bear. Big, sleepy, made of rock and very grumpy about it.",
                "It's curled up on your power cell at the north-east end of the ledge, just inside the way in, and it drained the old power nodes round about.",
                "Get those nodes running again and it'll come stomping. And if it yawns, look away. Trust me."
            },
            new[]
            {
                "The power cell! That's all three. I'll hang on to them. They're quite safe in my pockets. Mostly.",
                "Now for the big one. At the north-west end of the ledge is a chamber, and in it the Cave Axolotl, sitting on your Flight Control Module.",
                "It hides as a crystal. A perfectly ordinary-looking crystal. Your scanner won't see through it without the Crystal Disruptor.",
                "Eugene sells one, if you've the scrap. Then walk in, and go for the gills. That's where it's soft."
            }
        };
        private static readonly string[] WrapUp =
        {
            "You're back, and in one piece! Roughly one piece. Is that the Flight Control Module?",
            "Marvellous. That's everything the caves had of ours: three parts, a module and a rack full of souvenirs.",
            "We're done with the caves. The boat's waiting at the dock whenever you're ready.",
            "There are still bits of your ship out there somewhere. Let's go and find them."
        };

        private Stage stage;
        private int job;
        private int partsHandedIn;
        private bool trophyPlaced, partRecovered;
        private bool moduleTaken;
        private int partsAtStart;
        private int nextReminder;
        private bool hadDisruptor;
        private ScannerController scanner;

        public Stage Current => stage;
        public NpcActor Cavendish => cavendish;
        public AxolotlLair Lair => lair;
        /// <summary>The current job's bosses (the Beetles are four), or none.</summary>
        public DesertMiniBoss[] CurrentBosses => CurrentJob != null ? CurrentJob.bosses : Array.Empty<DesertMiniBoss>();
        /// <summary>Whether the Crystal Disruptor is installed (the Axolotl's chamber needs it).</summary>
        public bool CanSeeAxolotl => HasDisruptor;
        public int JobIndex => job;
        public int PartsHandedIn => partsHandedIn;
        public event Action<Stage> StageChanged;

        private Job CurrentJob => job < jobs.Length ? jobs[job] : null;
        private bool HasDisruptor => scanner != null && scanner.DisruptsCamouflage;
        // Read from the camp and inventory, so it holds whichever order the loot is picked up and placed in.
        private static bool GillHome => CampSave.IsPlaced(AxolotlTrophyId);
        private static bool GillCarried => PlayerInventory.Current != null && PlayerInventory.Current.HasKeyItem(AxolotlTrophyId);

        private void Awake()
        {
            foreach (Job item in jobs)
            {
                if (item.group != null) item.group.SetActive(false); // each appears once its tasks are done
                foreach (QuestTask task in item.tasks) if (task != null) task.Armed = false;
            }
            if (lair != null) lair.PartCount = () => partsHandedIn;
            if (chamberSignal != null) chamberSignal.enabled = false;
            if (forge != null) forge.Armed = false;
            foreach (ForgeNode node in nodes) if (node != null) node.Armed = false;
            foreach (PunchPost post in posts) if (post != null) post.Armed = false;
            // The caves' Cavendish has no signal of his own; without it "head back to Cavendish" left the scanner on creatures.
            if (cavendish != null && !cavendish.TryGetComponent(out QuestSignalSource _)) cavendish.gameObject.AddComponent<QuestSignalSource>().enabled = false;
            // Nor has the dock: without it the last quest ("board the boat") left the scanner on leftover chameleons.
            dock = FindAnyObjectByType<SignalLost.World.IslandDock>(); // the caves' one dock
            if (dock != null && !dock.TryGetComponent(out QuestSignalSource _)) dock.gameObject.AddComponent<QuestSignalSource>().enabled = false;
        }

        private SignalLost.World.IslandDock dock;

        private void OnEnable()
        {
            if (forge != null)
            {
                forge.Done += OnForgeDone;
                forge.Changed += OnForgeChanged;
            }
            foreach (ForgeNode node in nodes) if (node != null) node.Broken += OnNodeBroken;
            foreach (PunchPost post in posts) if (post != null) post.Broken += OnPostBroken;
            foreach (Job item in jobs)
                foreach (QuestTask task in item.tasks)
                    if (task != null) task.Done += OnTaskDone;
            DesertMiniBoss.Defeated += OnBossDefeated;
            TrophyPickup.PickedUp += OnTrophyPickedUp;
            TrophyStand.Placed += OnTrophyPlaced;
            EngineCorePickup.Recovered += OnModuleRecovered;
        }

        private void OnDisable()
        {
            if (forge != null)
            {
                forge.Done -= OnForgeDone;
                forge.Changed -= OnForgeChanged;
            }
            foreach (ForgeNode node in nodes) if (node != null) node.Broken -= OnNodeBroken;
            foreach (PunchPost post in posts) if (post != null) post.Broken -= OnPostBroken;
            foreach (Job item in jobs)
                foreach (QuestTask task in item.tasks)
                    if (task != null) task.Done -= OnTaskDone;
            DesertMiniBoss.Defeated -= OnBossDefeated;
            TrophyPickup.PickedUp -= OnTrophyPickedUp;
            TrophyStand.Placed -= OnTrophyPlaced;
            EngineCorePickup.Recovered -= OnModuleRecovered;
        }

        private void Start()
        {
            var controller = FindAnyObjectByType<FirstPersonController>();
            if (controller != null) scanner = controller.GetComponentInChildren<ScannerController>(true);
            if (scanner != null) scanner.Silenced = true; // nothing to find until Cavendish has given the first job
            foreach (TrophyStand stand in FindObjectsByType<TrophyStand>()) Signal(stand, false);
            SetStage(Stage.Welcome);
            Signal(cavendish, true);
            Quest(StoryTitle, "Talk to Cavendish at his camp by the dock.");
            AttachSave(); // save/load (SaveLoad/CavesStory.Save.cs): autosaves, and a loaded save is put back
        }

        private void Update()
        {
            switch (stage)
            {
                case Stage.Hunt when AnyEngaged(CurrentJob):
                    EnterFight();
                    break;
                case Stage.Fight when !AnyEngaged(CurrentJob) && !AllDead(CurrentJob):
                    EnterHunt(false);
                    break;
                case Stage.Loot when PartRecovered != partRecovered:
                    partRecovered = PartRecovered; // picked up by walking over it
                    UpdateLoot();
                    break;
                case Stage.Report when radioPending && !DialogueUi.Instance.PopupOpen && Time.time >= nextRadio:
                    RadioReport(); // cut off by another conversation: he calls back
                    break;
                case Stage.Finale when lair != null && lair.InCutsceneOrFight:
                    SetStage(Stage.FinaleFight);
                    if (chamberSignal != null) chamberSignal.enabled = false; // the scanner points only at the Axolotl now
                    Quest(FinaleTitle, "Defeat the Cave Axolotl. Roll it into a wall to expose its gills. When it hides, raise your scanner near the crystals to find it.");
                    break;
                case Stage.Finale when HasDisruptor != hadDisruptor:
                    UpdateFinale();
                    break;
                case Stage.FinaleFight when lair != null && !lair.InCutsceneOrFight && !lair.Cleared:
                    EnterFinale(); // it reset: the player died or left the chamber
                    break;
            }
        }

        // ---------- NPC conversations (INpcStory) ----------

        public bool TalkTo(NpcActor npc, PlayerInteractor talker)
        {
            if (npc != cavendish) return false;
            NpcDialogue bubble = cavendish.Dialogue;
            Job current = CurrentJob;
            switch (stage)
            {
                case Stage.Welcome:
                    Converse(StoryTitle, Welcome, HasKnuckleQuest ? BeginKnuckles : () => BeginJob(0));
                    return true;
                case Stage.Knuckles when forge.IsDone && !postsArmed:
                    Converse(KnuckleTitle, KnucklesShown, ArmPosts);
                    return true;
                case Stage.Knuckles:
                    return Remind(bubble, !forge.Ready
                        ? new[] { "Brass scrap, gauss ore, an old machine casing. They're lying about the ledge. Your scanner will find them. Take the forge hammer to them.",
                                  "Three good knocks and it comes apart. Mind your fingers." }
                        : forge.Forged && !forge.IsDone
                            ? new[] { "Don't leave them lying on the bench! Go on, put them on." }
                        : !forge.IsDone
                            ? new[] { "You've got the makings. The forge is on the flat bit below the camp, to the west.",
                                      "Wait for the ring to meet the dashed lines, then in you go. Timing is everything." }
                            : new[] { "That crystal across the cave mouth won't mind bolts. Fists up and give it a good thump.",
                                      "Swap to your fists and punch through those crystals. It's very therapeutic." });
                case Stage.KnuckleReport:
                    Converse(KnuckleTitle, KnuckleReport, FinishKnuckles);
                    return true;
                case Stage.Tasks:
                    return Remind(bubble, current.taskReminders.Length > 0 ? current.taskReminders : new[] { current.taskObjective });
                case Stage.Hunt:
                case Stage.Fight:
                    return Remind(bubble, new[] { $"{current.bossName} {Is(current)} waiting for you in there. Off you go!" });
                case Stage.Loot:
                    return Remind(bubble, !partRecovered
                        ? new[] { $"Did {current.bossName} drop the {current.partName.ToLowerInvariant()}? Don't come back without it." }
                        : trophyPlaced
                            ? new[] { "Lovely. Now, what have you got for me?" }
                            : new[] { $"Did {current.bossName} leave anything behind? Pick it up and the crabs will have it on the rack before you're home." });
                case Stage.Report:
                    Converse(current.title, Reports[Mathf.Min(job, Reports.Length - 1)], HandIn);
                    return true;
                case Stage.Finale:
                case Stage.FinaleFight:
                    return Remind(bubble, HasDisruptor
                        ? new[] { "The chamber's at the north-west end of the ledge. Go for the gills.", "If a crystal looks at you funny, raise your scanner." }
                        : new[] { "Eugene sells the Crystal Disruptor. Without it, that axolotl is just another crystal.", "Scrap for Eugene, Disruptor for you, axolotl for nobody." });
                case Stage.FinaleLoot:
                    return Remind(bubble, new[] { moduleTaken
                        ? "The module, lovely! But didn't it leave anything for the rack? Go and look."
                        : "You beat it? Then where's the module? Go and fetch it!" });
                case Stage.Homecoming when GillHome:
                    Converse(HomeTitle, WrapUp, EnterDone);
                    return true;
                case Stage.Homecoming:
                    return Remind(bubble, new[] { "Is that a gill? Goodness. Put it on the rack by the fire first, then we'll talk." });
                default:
                    return false; // his own small talk
            }
        }

        private bool Remind(NpcDialogue bubble, string[] options)
        {
            if (bubble == null) return false;
            if (bubble.AdvanceManual()) return true;
            bubble.SpeakManual(options[nextReminder++ % options.Length]);
            return true;
        }

        private void Converse(string title, string[] lines, Action done) =>
            DialogueUi.Instance.BeginConversation(cavendish.transform, "Cavendish", title, lines, done);

        // ---------- Knuckle Down (the Gaussian Brass Knuckles, before the jobs) ----------

        private bool HasKnuckleQuest => forge != null && posts.Length > 0;

        private int PostsBroken
        {
            get
            {
                int broken = 0;
                foreach (PunchPost post in posts) if (post != null && post.IsBroken) broken++;
                return broken;
            }
        }

        private void BeginKnuckles()
        {
            Signal(cavendish, false);
            if (scanner != null) scanner.Silenced = false;
            if (campRespawn != null && PlayerSpawnPoint.Current != null)
                PlayerSpawnPoint.Current.transform.SetPositionAndRotation(campRespawn.position, campRespawn.rotation);
            SetStage(Stage.Knuckles);
            forge.Armed = true;
            foreach (ForgeNode node in nodes) if (node != null) node.Armed = true;
            UpdateParts();
        }

        // The forge mini-game (docs/caves-knuckle-quest.md): the parts first, then the forge.
        private void UpdateParts()
        {
            var missing = new System.Collections.Generic.List<string>();
            foreach (ForgeNode node in nodes) if (node != null && !node.IsBroken) missing.Add(node.PartName.ToLowerInvariant());
            forge.MissingParts = string.Join(", ", missing);
            forge.Ready = missing.Count == 0;
            if (!forge.Ready)
                Quest(KnuckleTitle, $"Raise your scanner ({SignalLost.Core.KeyBindings.Hint("swap")}) to find the mining spots around the ledge: it points at the nearest. " +
                                    $"At each one, E takes up the forge hammer and left click swings: break it open for a part.\nParts: {nodes.Length - missing.Count} / {nodes.Length}");
            else
                Quest(KnuckleTitle, "Forge the Gaussian Brass Knuckles at the gauss forge below the camp, to the west.");
        }

        private void OnNodeBroken(ForgeNode _)
        {
            if (stage == Stage.Knuckles) UpdateParts();
        }

        private void OnForgeChanged(ForgeBench _)
        {
            if (stage != Stage.Knuckles || forge.IsDone) return;
            Quest(KnuckleTitle, forge.Forged ? "The knuckles are ready on the forge's bench. Equip them (E)."
                : forge.Working ?$"Push the dot in while the ring is between the dashed circles.\nHeat: {Mathf.Min(forge.Bar, 100)} / 100 %"
                : forge.Heated ? "Forge the Gaussian Brass Knuckles at the gauss forge below the camp, to the west."
                : "The blank's gone cold. Pump the bellows (E), then try the anvil again.");
        }

        private void OnForgeDone(ForgeBench _)
        {
            if (stage != Stage.Knuckles) return;
            var pockets = PlayerInventory.Current;
            if (pockets != null && !pockets.HasKeyItem(KeyItems.GaussKnuckles)) pockets.AddKeyItem(KeyItems.GaussKnuckles); // KnuckleUnlock raises the fists to Knuckles I
            GameplayOverlay.Instance.ShowItemCard("Gaussian Brass Knuckles",
                "Brass dusters with a gauss coil on the back of the hand: your fists hit harder, and every melee hit heals a little.\n" +
                $"<b>{SignalLost.Core.KeyBindings.Hint("fists")}</b>  fists (<b>{SignalLost.Core.KeyBindings.Hint("laser")}</b>  laser, <b>{SignalLost.Core.KeyBindings.Hint("swap")}</b>  scanner, or the mouse wheel).\n" +
                "Punch an enemy in your sights up to 9 m away and the coil flings you onto it.\n" +
                $"<b>{SignalLost.Core.KeyBindings.Hint("attack")} + {SignalLost.Core.KeyBindings.Hint("charge")}</b>  ground smash: hits everything around you.",
                new Color(0.45f, 0.9f, 1f), "NEW GEAR: KNUCKLES");
            UpdatePosts();
        }

        // Cavendish has heard about the knuckles: the crystals can be punched now.
        private void ArmPosts()
        {
            postsArmed = true;
            Signal(cavendish, false);
            foreach (PunchPost post in posts) if (post != null) post.Armed = true;
            UpdatePosts();
        }

        private void OnPostBroken(PunchPost _)
        {
            if (stage == Stage.Knuckles && forge.IsDone) UpdatePosts();
        }

        private void UpdatePosts()
        {
            if (!postsArmed)
            {
                Signal(cavendish, true);
                Quest(KnuckleTitle, "Knuckles on! Tell Cavendish (talk to him, or radio him).");
                return;
            }
            if (PostsBroken < posts.Length)
            {
                Quest(KnuckleTitle, $"Punch through the crystals sealing the cave mouth. Fists up ({SignalLost.Core.KeyBindings.Hint("fists")}).\nCrystals: {PostsBroken} / {posts.Length}");
                return;
            }
            SetStage(Stage.KnuckleReport);
            Signal(cavendish, true);
            Quest(KnuckleTitle, "Head back to Cavendish.");
        }

        private void FinishKnuckles()
        {
            if (PlayerInventory.Current != null) PlayerInventory.Current.AddScrap(ScrapType.ScrapMetal, KnuckleScrapPay);
            MiniBossHud.Message($"+{KnuckleScrapPay} scrap metal", new Color(1f, 0.85f, 0.35f), 2.5f);
            BeginJob(0);
        }

        // ---------- The jobs ----------

        private void BeginJob(int index)
        {
            Signal(cavendish, false);
            if (index == 0 && scanner != null) scanner.Silenced = false;
            if (index == 0 && campRespawn != null && PlayerSpawnPoint.Current != null)
                PlayerSpawnPoint.Current.transform.SetPositionAndRotation(campRespawn.position, campRespawn.rotation);
            job = index;
            trophyPlaced = partRecovered = false;
            partsAtStart = ShipPartDrop.CountFor(ShardMole.Stage);
            SetStage(Stage.Tasks);
            foreach (QuestTask task in jobs[job].tasks) if (task != null) task.Armed = true;
            UpdateTasks();
        }

        private int TasksDone
        {
            get
            {
                int done = 0;
                foreach (QuestTask task in jobs[job].tasks) if (task != null && task.IsDone) done++;
                return done;
            }
        }

        private void UpdateTasks()
        {
            Job current = jobs[job];
            Quest(current.title, $"{current.taskObjective}\n{current.taskLabel}: {TasksDone} / {current.tasks.Length}");
        }

        private void OnTaskDone(QuestTask task)
        {
            if (stage != Stage.Tasks || Array.IndexOf(jobs[job].tasks, task) < 0) return;
            if (!string.IsNullOrEmpty(task.DoneMessage)) MiniBossHud.Message(task.DoneMessage, new Color(1f, 0.9f, 0.6f), 2.5f);
            if (TasksDone < jobs[job].tasks.Length) { UpdateTasks(); return; }
            EnterHunt(true);
        }

        private void EnterHunt(bool appear)
        {
            Job current = jobs[job];
            SetStage(Stage.Hunt);
            if (appear && current.group != null)
            {
                current.group.SetActive(true);
                MiniBossHud.Message($"{current.bossName.ToUpperInvariant()} {Is(current).ToUpperInvariant()} WAITING IN THE CAVE", new Color(0.7f, 0.85f, 1f), 3f);
            }
            SignalBosses(current, true);
            Quest(current.title, current.huntObjective);
        }

        private void EnterFight()
        {
            SetStage(Stage.Fight);
            SignalBosses(CurrentJob, false);
            Quest(CurrentJob.title, CurrentJob.fightObjective);
        }

        private void OnBossDefeated(DesertMiniBoss boss)
        {
            if (boss is CaveAxolotl)
            {
                if (stage == Stage.FinaleFight) OnAxolotlDefeated(boss);
                return;
            }
            Job current = CurrentJob;
            if (current == null || (stage != Stage.Fight && stage != Stage.Hunt) || Array.IndexOf(current.bosses, boss) < 0 || !AllDead(current)) return;
            SetStage(Stage.Loot);
            SignalBosses(current, false);
            if (CampSave.IsPlaced(current.trophyId))
            {
                trophyPlaced = true; // already on the rack from an earlier session
            }
            else
            {
                Vector3 at = GroundBelow(boss.transform.position + boss.transform.right * 2.5f) + Vector3.up * 0.2f;
                TrophyPickup.Create(current.trophyId, at).gameObject.AddComponent<QuestSignalSource>();
            }
            UpdateLoot();
        }

        private bool HasTrophy => CurrentJob != null && PlayerInventory.Current != null && PlayerInventory.Current.HasKeyItem(CurrentJob.trophyId);
        private bool PartRecovered => ShipPartDrop.CountFor(ShardMole.Stage) > partsAtStart;

        private void UpdateLoot()
        {
            Job current = CurrentJob;
            // Round 3 (12-07): picking the trophy up is enough to carry on; it goes on the rack whenever the player is
            // back at camp (the boat won't sail with a trophy still in the pockets).
            if ((trophyPlaced || HasTrophy) && partRecovered)
            {
                // Merge 12-07: the trophy goes on the rack by itself (TrophyPickup), and the report goes over main's R radio
                // (CavendishRadio) rather than a radio popup of its own.
                foreach (TrophyStand stand in rack) Signal(stand, HasTrophy && !trophyPlaced && stand.TrophyId == null);
                SetStage(Stage.Report);
                Signal(cavendish, true);
                Quest(current.title, $"Tell Cavendish you have the {current.partName.ToLowerInvariant()} ({CavendishRadio.Hint})."
                    + (trophyPlaced ? "" : $"\nPut the {(Trophy.Find(current.trophyId)?.Name ?? "trophy").ToLowerInvariant()} on the rack at camp any time."));
                return;
            }
            string name = Trophy.Find(current.trophyId)?.Name ?? "trophy";
            string trophyLine = trophyPlaced ? $"[x] {name} on the rack"
                : HasTrophy ? $"[  ] Set the {name.ToLowerInvariant()} on the rack at camp"
                : $"[  ] Pick up the {name.ToLowerInvariant()}";
            string partLine = partRecovered ? $"[x] {current.partName}" : $"[  ] Grab the {current.partName.ToLowerInvariant()}";
            Quest(current.title, $"{current.bossName} {Is(current)} beaten! Take the loot home.\n{trophyLine}\n{partLine}");
            bool carrying = HasTrophy && !trophyPlaced;
            foreach (TrophyStand stand in rack) Signal(stand, carrying && stand.TrophyId == null);
        }

        private void OnTrophyPickedUp(string id)
        {
            if (stage == Stage.Loot && CurrentJob != null && id == CurrentJob.trophyId) UpdateLoot();
            else if (stage == Stage.FinaleLoot && id == AxolotlTrophyId) UpdateFinaleLoot();
        }

        private void OnTrophyPlaced(string id)
        {
            if (id == AxolotlTrophyId)
            {
                if (stage == Stage.FinaleLoot) UpdateFinaleLoot();
                else if (stage == Stage.Homecoming) UpdateHomecoming();
                return;
            }
            if ((stage != Stage.Loot && stage != Stage.Report) || CurrentJob == null || id != CurrentJob.trophyId) return;
            trophyPlaced = true;
            UpdateLoot();
        }

        private bool radioPending;
        private float nextRadio;

        private void RadioReport()
        {
            radioPending = true;
            nextRadio = Time.time + 6f;
            SignalLost.Audio.Sfx.Play("scanner_ping", 0.5f, 0.7f);
            DialogueUi.Instance.BeginConversation(null, "Cavendish", "Radio: " + CurrentJob.title, Reports[Mathf.Min(job, Reports.Length - 1)],
                () => { if (stage == Stage.Report) HandIn(); }, "Over and out");
        }

        // Cavendish takes the part and keeps it; only these count at the Axolotl's chamber.
        private void HandIn()
        {
            radioPending = false;
            partsHandedIn++;
            MiniBossHud.Message($"Reported the {CurrentJob.partName.ToLowerInvariant()} to Cavendish ({partsHandedIn}/{jobs.Length})", new Color(1f, 0.85f, 0.35f), 3f);
            if (job + 1 < jobs.Length) BeginJob(job + 1);
            else EnterFinale();
        }

        // ---------- The Cave Axolotl ----------

        private void EnterFinale()
        {
            Signal(cavendish, false);
            SetStage(Stage.Finale);
            if (chamberSignal != null) chamberSignal.enabled = true;
            UpdateFinale();
        }

        private void UpdateFinale()
        {
            hadDisruptor = HasDisruptor;
            Quest(FinaleTitle, hadDisruptor
                ? "Go to the chamber at the north-west end of the ledge and face the Cave Axolotl."
                : "Buy the Crystal Disruptor from Eugene at camp, then go to the chamber at the north-west end of the ledge.");
        }

        private void OnAxolotlDefeated(DesertMiniBoss boss)
        {
            SetStage(Stage.FinaleLoot);
            moduleTaken = StageProgress.HasMainPart(CaveAxolotl.MainPart);
            if (!GillHome && !GillCarried)
            {
                Vector3 at = GroundBelow(boss.transform.position - boss.transform.right * 3f) + Vector3.up * 0.2f; // the module drops in front
                TrophyPickup.Create(AxolotlTrophyId, at).gameObject.AddComponent<QuestSignalSource>();
            }
            UpdateFinaleLoot();
        }

        private void OnModuleRecovered(string part)
        {
            if (part != CaveAxolotl.MainPart) return;
            moduleTaken = true;
            if (stage == Stage.FinaleLoot) UpdateFinaleLoot();
        }

        private void UpdateFinaleLoot()
        {
            bool gillTaken = GillHome || GillCarried;
            if (moduleTaken && gillTaken)
            {
                SetStage(Stage.Homecoming);
                Signal(cavendish, true);
                UpdateHomecoming();
                return;
            }
            Quest(FinaleTitle, "The Cave Axolotl is beaten! Grab the loot.\n" +
                (moduleTaken ? "[x] Flight Control Module" : "[  ] Flight Control Module") + "\n" +
                (gillTaken ? "[x] Cave Axolotl Gill Frond" : "[  ] Cave Axolotl Gill Frond"));
        }

        private void UpdateHomecoming()
        {
            foreach (TrophyStand stand in rack) Signal(stand, GillCarried && !GillHome && stand.TrophyId == null);
            Quest(HomeTitle, "Walk back out of the cave to camp.\n" +
                (GillHome ? "[x] Gill frond on the rack" : "[  ] Set the gill frond on the rack at camp") + "\n" +
                "[  ] Show Cavendish the Flight Control Module");
        }

        private void EnterDone()
        {
            SetStage(Stage.Done);
            Signal(cavendish, false);
            foreach (TrophyStand stand in rack) Signal(stand, false);
            StageProgress.ClearStage(HomeStage, null);
            // The scanner leads to the boat now, whatever chameleons are left hiding (Amanda, 12-07).
            Signal(dock, true);
            if (scanner != null) scanner.QuestOverrides = false;
            Quest(HomeTitle, "The Crystal Caves are cleared! Board the boat at the dock to keep searching for the rest of the ship.", true);
        }

        // ---------- Helpers ----------

        // "The Beetles are", "The Shard Mole is".
        private static string Is(Job item) => item.bosses.Length > 1 ? "are" : "is";

        private static bool AnyEngaged(Job item)
        {
            if (item == null) return false;
            foreach (DesertMiniBoss boss in item.bosses) if (boss != null && boss.Engaged) return true;
            return false;
        }

        private static bool AllDead(Job item)
        {
            if (item == null) return false;
            foreach (DesertMiniBoss boss in item.bosses) if (boss != null && !boss.IsDead) return false;
            return true;
        }

        private static void SignalBosses(Job item, bool on)
        {
            foreach (DesertMiniBoss boss in item.bosses) Signal(boss, on && !boss.IsDead);
        }

        private void SetStage(Stage next)
        {
            stage = next;
            StageChanged?.Invoke(next);
        }

        private static void Quest(string title, string objective, bool complete = false) =>
            GameplayOverlay.Instance.SetQuest(title, objective, complete);

        private static void Signal(Component owner, bool on)
        {
            if (owner != null && owner.TryGetComponent(out QuestSignalSource signal)) signal.enabled = on;
        }

        private static Vector3 GroundBelow(Vector3 point)
        {
            RaycastHit[] hits = Physics.RaycastAll(point + Vector3.up * 3f, Vector3.down, 40f, ~0, QueryTriggerInteraction.Ignore);
            float best = float.MaxValue;
            Vector3 ground = point;
            foreach (RaycastHit hit in hits)
            {
                if (hit.collider is CharacterController || hit.collider.GetComponentInParent<SignalLost.Combat.Health>() != null) continue;
                if (hit.distance >= best) continue;
                best = hit.distance;
                ground = hit.point;
            }
            return ground;
        }

        // ---------- For tests ----------

        /// <summary>Skips Cavendish's welcome (and Knuckle Down) and starts the first job (tests and debugging).</summary>
        public void SkipWelcome()
        {
            if (stage != Stage.Welcome) return;
            foreach (PunchPost post in posts) if (post != null) post.gameObject.SetActive(false); // the crystals would seal the cave
            BeginJob(0);
        }

        /// <summary>Ends Cavendish's welcome as if it had been talked through: Knuckle Down starts (tests and debugging).</summary>
        public void SkipToKnuckles()
        {
            if (stage == Stage.Welcome && HasKnuckleQuest) BeginKnuckles();
        }

        /// <summary>Talks the Knuckle Down report through: pay, then job 1 (tests and debugging).</summary>
        /// <summary>Tells Cavendish about the knuckles as if talked to (tests): the sealing crystals can be punched.</summary>
        public void TellCavendishForTests()
        {
            if (stage == Stage.Knuckles && forge.IsDone && !postsArmed) ArmPosts();
        }

        public void SkipKnuckleReport()
        {
            if (stage == Stage.KnuckleReport) FinishKnuckles();
        }

        /// <summary>
        /// Testing (the developer menu, docs/dev-menu.md): finishes the current step as if played, through the story's own
        /// paths: conversations taken as heard, the forge used, the cracked stones punched, a job's tasks done, the parts
        /// handed in and the wrap-up heard. Fights and their loot are left to the caller. Returns what it did.
        /// </summary>
        public string CompleteCurrentForTests(PlayerInteractor interactor)
        {
            DialogueUi.Instance.CloseAll();
            Stage before = stage;
            switch (stage)
            {
                case Stage.Welcome:
                    if (HasKnuckleQuest) BeginKnuckles();
                    else BeginJob(0);
                    break;
                case Stage.Knuckles:
                    if (!forge.IsDone) { forge.Complete(); forge.Equip(); } // forged straight onto the bench, then picked up
                    if (!postsArmed) ArmPosts(); // Cavendish told
                    foreach (PunchPost post in posts)
                        if (post != null && !post.IsBroken)
                            using (SignalLost.Melee.RageMeter.As(SignalLost.Melee.RageMeter.KillKind.Melee))
                                post.GetComponent<SignalLost.Combat.Health>().TakeDamage(9999f, interactor != null ? interactor.gameObject : null);
                    break;
                case Stage.KnuckleReport:
                    FinishKnuckles();
                    break;
                case Stage.Tasks:
                    foreach (QuestTask task in jobs[job].tasks) if (task != null && !task.IsDone) task.Complete();
                    break;
                case Stage.Report:
                    HandIn();
                    break;
                case Stage.Homecoming when GillHome:
                    EnterDone();
                    break;
                default:
                    return "nothing to complete at " + stage;
            }
            return $"{before} -> {stage}";
        }

        /// <summary>Hands in the part as if Cavendish had been talked to (tests and debugging).</summary>
        public void SkipReport()
        {
            if (stage == Stage.Report) HandIn();
        }
    }
}
