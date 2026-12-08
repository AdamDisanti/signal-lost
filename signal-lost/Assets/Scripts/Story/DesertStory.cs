using System;
using SignalLost.Enemies.Desert;
using SignalLost.Inventory;
using SignalLost.NPC;
using SignalLost.Player;
using SignalLost.Progression;
using SignalLost.Scanner;
using SignalLost.UI;
using SignalLost.World;
using UnityEngine;

namespace SignalLost.Story
{
    /// <summary>
    /// The Desert Dunes' story. Being revamped act by act (docs/desert-revamp.md, 11-22); built so far: <b>Act 1,
    /// Breakfast</b> and <b>Act 2, the Speedway</b>. Cavendish is starving and sends the player round the desert's nests for three big speckled eggs
    /// ("abandoned, I'm sure"); Doris down in the Dry Wash knows exactly whose they are. Back at camp they cook a fry-up
    /// together (<see cref="CookingStation"/>), and mid-breakfast Briarwing snatches the player off their seat and carries
    /// them to its Roost (<see cref="WyvernSnatch"/>): the fight.
    /// Act 2 (11-23; reworked 12-05 from a go-kart speedway into space): Cavendish sends the player east to the smoke over
    /// the Causeway Ruins. There Vrenn, an alien bounty hunter, sits by the wreck of his Skimmer: he went after Cindermaw and
    /// lost. Its parts are thrown round the crash site; the player salvages them, then rebuilds it against the clock
    /// (<see cref="PitCrewTryout"/>), and flies it round the ruined causeway thinning out the pests until the smell of the
    /// kill brings Cindermaw out of his hill (<see cref="TrackWaves"/>). Beaten, Vrenn grudgingly hands over the bounty tag.
    /// Act 3 still runs as the old job below (seal the leaks, then Pitchclaw), until it is rebuilt.
    ///
    /// The original flow (11-08): Cavendish's three jobs against the Chop Shop, then the Core Worm.
    /// <list type="number">
    /// <item>Cavendish (at his camp by the arrival dock) explains that three thieves took the parts bolted round the
    /// Engine Core, and that he has put up a rack for a trophy from each.</item>
    /// <item>Each job is a small task (three <see cref="QuestTask"/>s: pick up Old Buzzard's feathers, put out
    /// Burnout's fires, seal the leaks round Sludge's sump), then its mini-boss in its own themed arena. The boss only
    /// appears once the task is done. Beaten, it drops its ship part and a trophy; the trophy goes on the rack, then
    /// Cavendish takes the part "for safe keeping" and gives the next job.</item>
    /// <item>Setting the last of the three trophies on the rack springs the Core Worm: it bursts out beside the camp,
    /// swallows the player and drags them into its lair under the desert (<see cref="DesertStageExit"/> armed at the
    /// rack, <see cref="WormLair"/>). Dying sends the player back to the surface with the worm lurking at the rack again.</item>
    /// <item>Beaten, it leaves the Engine Core and a fang. Once both are picked up the cavern roof caves in, and the
    /// player climbs the rubble into daylight in the worm's old sand bowl, near the north dock.</item>
    /// <item>Back at camp: the fang goes on a stand and Cavendish wraps up. The boat on to the next island is open.</item>
    /// </list>
    /// Like the tutorial's story, NPCs ask this what to say (<see cref="INpcStory"/>), quest signals steer the scanner
    /// and the tracker shows the current objective. Progress is for the current Play session only (there is no save
    /// system yet), apart from the trophies, which the camp remembers.
    /// </summary>
    public sealed partial class DesertStory : MonoBehaviour, INpcStory
    {
        public enum Stage { Welcome, Tasks, Hunt, Fight, Loot, Report, WormWaiting, WormFight, WormLoot, Collapse, Climb, Homecoming, Done,
            Eggs, ReportEggs, Cooking, Breakfast,
            Track, Tryout, MainEvent, Arrival, Salvage }

        /// <summary>One of Cavendish's jobs: a task, then a mini-boss.</summary>
        [Serializable]
        public sealed class Job
        {
            public string title = "Job";
            public DesertMiniBoss boss;
            public string trophyId = "";
            [Tooltip("Where the boss's arena is, for the objective (e.g. \"the Wreck Field, west of camp\").")]
            public string where = "";
            public QuestTask[] tasks = Array.Empty<QuestTask>();
            [Tooltip("The objective while the tasks are being done.")]
            [TextArea] public string taskObjective = "";
            [Tooltip("Shown with the task count, e.g. \"Feathers\".")]
            public string taskLabel = "Done";
            [Tooltip("The objective once the boss is out.")]
            [TextArea] public string huntObjective = "";
            [Tooltip("The objective during the fight.")]
            [TextArea] public string fightObjective = "";
            [Tooltip("12-06: the waves to clear before the boss comes (docs/desert-boss-rework.md). Optional.")]
            public BossGauntlet gauntlet;
        }

        [Header("Cast")]
        [SerializeField] private NpcActor cavendish;
        [SerializeField] private PlayerLife player;

        [Header("Act 1: Breakfast")]
        [Tooltip("The three nests' eggs (E to take one).")]
        [SerializeField] private QuestTask[] eggs = Array.Empty<QuestTask>();
        [SerializeField] private NpcActor doris;
        [SerializeField] private CookingStation stove;
        [SerializeField] private WyvernSnatch snatch;

        [Header("Act 2: The Causeway Ruins")]
        [Tooltip("The bounty hunter who lost to Cindermaw (12-05; he replaced Marshal Mo).")]
        [SerializeField] private NpcActor vrenn;
        [Tooltip("Rebuilding his wrecked Skimmer: the salvage, then the timed build and bolts.")]
        [SerializeField] private PitCrewTryout tryout;
        [SerializeField] private TrackWaves waves;
        [Tooltip("Where Cindermaw comes onto the track (the tunnel's mouth).")]
        [SerializeField] private Transform tunnel;
        [Tooltip("Where Vrenn takes cover when Cindermaw turns up (behind the ruined colonnade).")]
        [SerializeField] private Transform vrennHideout;
        [Tooltip("The lava, fire and red sky Cindermaw brings onto the circuit (12-05).")]
        [SerializeField] private CindermawInferno inferno;

        [Header("The Chop Shop")]
        [SerializeField] private Job[] jobs = Array.Empty<Job>();
        [Tooltip("The camp's rack for the three trophies (the scanner points here while one is carried).")]
        [SerializeField] private TrophyStand[] rack = Array.Empty<TrophyStand>();

        [Header("The Core Worm")]
        [SerializeField] private DesertStageExit wormAmbush;
        [SerializeField] private WormLair lair;
        [SerializeField] private string wormTrophyId = "core_worm_fang";

        private const string WormTitle = "Something Big";
        private const string HomeTitle = "Daylight";

        private static readonly string[] Welcome =
        {
            "Ah, mechanic! Found your feet? Splendid. I had a little wander while you were sleeping off the crossing.",
            "The Engine Core's out here somewhere, and bits of the ship with it. The local wildlife has been... collecting them.",
            "But first things first. I am STARVING. A capybara cannot think on an empty stomach. Science.",
            "I've seen nests all over the place. Big ones. With big speckled eggs in them. Abandoned, I'm sure.",
            "Bring me three and I'll make us a fry-up. There's one up on the hoodoos out west, one on that great stone arch over the canyon...",
            "...and one in a dead tree along the dry riverbed. Your scanner will find them. Chop chop!"
        };
        private static readonly string[] EggReport =
        {
            "Three eggs! Look at the size of them. Whatever laid these must be enormous. And very far away. Abandoned, as I said.",
            "Right. I'll do the talking, you do the cooking. I've got a pan on the fire.",
            "Crack, whisk, flip. How hard can it be? Come on, over to the fire."
        };
        private static readonly string[] DorisEggLines =
        {
            "Oh, those aren't mine, dear. Mine are the small ones. Those are... well. Enjoy your breakfast.",
            "Mm. Big egg. Big nest. Big... never mind. Off you go.",
            "You'll want to eat that quickly, I think."
        };
        private static readonly string[] DorisLines =
        {
            "Welcome to the Dry Wash, dear. A mud bath, minus the mud. And the bath. The view is lovely, though.",
            "I've lived down this riverbed for ninety years. Nothing ever happens. Nothing nice, anyway.",
            "Don't mind the hoodoos. They creak at night. It's the wind. Mostly."
        };
        private static readonly string[] DorisAfterLines =
        {
            "I did try to tell you, dear. Big egg, big nest, big mother.",
            "Briarwing's not one to forgive a missing egg. Still, you're alive. That's a good spa day.",
            "Cucumber slice? For the nerves."
        };
        private static readonly string[][] Reports =
        {
            new[]
            {
                "You're alive! I saw the whole thing. Well, the first bit. Then you were a dot.",
                "Its eggs? Briarwing's? I'd never have guessed. Ostrich, I'd have said. Doris did look at me funny.",
                "The crabs just hung the tail feathers on the rack. And a wing panel off your ship, woven into its wing! Bring it by the camp; I'll keep it safe.",
                "Now. While you were up there, did you see the smoke out east? Something came down hard, over by the old ruins.",
                "Great stone causeway on the salt flat, older than anything. Something burning in the middle of it.",
                "Go and have a look. Take the car. If something crashed, there might be parts. If there's parts, there might be OUR parts."
            },
            new[]
            {
                "That crest just went up on the rack! It goes beautifully with the feathers. And your thruster, only slightly singed. Bring it by; safe keeping.",
                "A bounty tag? From a bounty hunter? He just... gave it to you? Remarkable. Nobody gives me anything.",
                "Last of the Chop Shop: Pitchclaw. A scorpion of living rock with your fuel tank sunk in its back.",
                "It's been draining a buried hull north-west of here into a filthy great sump, and the pipes are leaking everywhere.",
                "Seal the three leaks round the sump. That'll bring it out. And mind its claws: when they spark, get out of the fuel."
            }
        };
        private static readonly string[] WrapUp =
        {
            "You're alive! The ground swallowed you whole and I thought, well, there goes another mechanic.",
            "Is that the Engine Core? Marvellous. Hang on to it for me... for safe keeping.",
            "And a fang on the stand! The Chop Shop and their big friend, all in one trip. I'm rather proud of you.",
            "I've popped off ahead, so don't wait up for me at camp. The boat's waiting at the north dock whenever you're ready."
        };

        private static readonly string[] VrennIntro =
        {
            "Stop right there. Hand off the blaster... ah. Not one of his. Good. You've got the look of a mechanic, rookie.",
            "Vrenn. Bounty hunter. Forty-three bounties. Well. Forty-two and a half. This one was going to make it forty-three.",
            "Cindermaw. Lives in that hill by the causeway. I flew in on my Skimmer, cannon hot, and he... had a better day than me.",
            "Took my left arm out of action and blew my Skimmer to bits. The bits are all over the place. Some of them are still warm.",
            "Here's the deal. Find the pieces, all eight, and drop them by the hull. Your scanner will pick them up. Then we rebuild it.",
            "And then YOU fly it, because I can't hold a yoke one-handed. Go on. I'll... supervise."
        };
        private static readonly string[] VrennSalvageLines =
        {
            "Eight pieces, rookie. Pods, the manifold, the thruster, the saddle, the yoke. Scanner's your friend.",
            "One of those pods landed in a scorch mark. Mind, it'll still be hot. Probably.",
            "I'd help, but I'm busy. Resting. Tactically."
        };
        private static readonly string[] VrennRepairBrief =
        {
            "That's all of it. Right. Now put her back together, and quick: he gets restless at dusk, and I want him out in daylight.",
            "Manifold first, then the drive and the two side thrusters hang off it. Saddle goes on after the drive. Yoke before the bow pods. Little pods under the nose, thrusters on the manifold's ends.",
            "Then bolt the pods and the thrusters down with my driver. Hold the key on a bolt and let go in the green. Any order, but every one of them.",
            "Ninety seconds for the build, forty for the bolts. I timed my old crew. They were rubbish. Beat them."
        };
        private static readonly string[] VrennTryoutLines =
        {
            "The hull won't fix itself, rookie. Start at the tarp.",
            "Manifold, drive, saddle. Yoke, then the little pods. Thrusters hang off the manifold, intakes forward. It's not rocket science. Well. It is a bit.",
            "Hold the key, let go in the green. Too soon, it's loose. Too late, you strip it. Don't strip my bolts.",
            "I once fixed this thing in the middle of a firefight. With one arm. The other one. Long story."
        };
        private static readonly string[] VrennFailLines =
        {
            "Out of time. Nought out of ten. My old crew would've laughed, and they were rubbish. Again!",
            "Did you nod off? Have another go. I'm not going anywhere. Literally. My Skimmer's in bits.",
            "Fail! But you look like you're learning. Back at it."
        };
        private static readonly string[] VrennMainEventLines =
        {
            "On the Skimmer and out on the causeway, rookie. Watch the old gate's crystals. I'll call it on the comms.",
            "Left click sprays, right click charges. Overheat it and it sulks. It gets that from me.",
            "The pests won't thin themselves out. Go and make him hungry."
        };
        private static readonly string[] VrennChampionLines =
        {
            "You took my bounty. MY bounty. ...It was a good shot, though. Don't tell anyone I said that.",
            "Forty-two and a half bounties. Still. One day I'll get to forty-three.",
            "Look after the Skimmer, rookie. She likes you. She never liked me."
        };
        private static readonly string[] VrennIdleLines =
        {
            "Cindermaw's in that hill. I can hear him snoring. Or digesting.",
            "That drake owes me a Skimmer and a left arm. Mostly the Skimmer.",
            "Rookie. Don't touch the blaster."
        };

        private Stage stage;
        private int job;
        private bool trophyPlaced, partHandled;
        private bool coreTaken, fangTaken, fangPlaced;
        private TrophyPickup droppedTrophy;
        private int nextReminder, nextDoris, nextVrenn;
        private int tryoutScore;
        private float tryoutTime;
        private bool championed;
        private bool breakfastDone;
        private int partsAtStart;

        public Stage Current => stage;
        public int JobIndex => job;
        public Job CurrentJob => job < jobs.Length ? jobs[job] : null;
        public NpcActor Cavendish => cavendish;
        /// <summary>The Core Worm's ambush at the rack, and its lair under the desert (the developer menu's fast-forward).</summary>
        public DesertStageExit WormAmbush => wormAmbush;
        public WormLair Lair => lair;
        public event Action<Stage> StageChanged;

        private void Awake()
        {
            if (player == null) player = FindAnyObjectByType<PlayerLife>();
            foreach (Job item in jobs)
            {
                if (item.boss != null) item.boss.gameObject.SetActive(false); // each appears once its task is done
                foreach (QuestTask task in item.tasks) if (task != null) task.Armed = false;
            }
            foreach (QuestTask egg in eggs) if (egg != null) egg.Armed = false;
        }

        private void OnEnable()
        {
            foreach (Job item in jobs)
                foreach (QuestTask task in item.tasks)
                    if (task != null) task.Done += OnTaskDone;
            foreach (QuestTask egg in eggs) if (egg != null) egg.Done += OnEggTaken;
            if (stove != null) stove.Cooked += OnCooked;
            if (snatch != null) snatch.Landed += OnSnatchLanded;
            foreach (Job item in jobs)
                if (item.gauntlet != null)
                {
                    item.gauntlet.Released += OnGauntletReleased;
                    item.gauntlet.Changed += OnGauntletChanged;
                }
            if (tryout != null)
            {
                tryout.Finished += OnTryoutFinished;
                tryout.Heckle += OnVrennHeckle;
                tryout.Salvaged += OnPartSalvaged;
                if (tryout.Vehicle != null) tryout.Vehicle.Wrecked += OnKartWrecked;
            }
            if (waves != null)
            {
                waves.Started += OnWavesStarted;
                waves.TierReached += OnTierReached;
                waves.KillsChanged += OnKillsChanged;
                waves.CalledOff += OnWavesCalledOff;
                waves.AllCleared += OnWavesCleared;
                waves.NeedsKart += OnWavesNeedKart;
            }
            DesertMiniBoss.Defeated += OnBossDefeated;
            TrophyPickup.PickedUp += OnTrophyPickedUp;
            TrophyStand.Placed += OnTrophyPlaced;
            EngineCorePickup.Recovered += OnCoreRecovered;
            if (wormAmbush != null)
            {
                wormAmbush.FightStarted += OnWormFight;
                wormAmbush.FightLost += OnWormLost;
                if (wormAmbush.Worm != null) wormAmbush.Worm.Defeated += OnWormDefeated;
            }
            if (lair != null)
            {
                lair.Collapsed += OnLairOpen;
                lair.Emerged += OnEmerged;
            }
        }

        private void OnDisable()
        {
            foreach (Job item in jobs)
                foreach (QuestTask task in item.tasks)
                    if (task != null) task.Done -= OnTaskDone;
            foreach (QuestTask egg in eggs) if (egg != null) egg.Done -= OnEggTaken;
            if (stove != null) stove.Cooked -= OnCooked;
            if (snatch != null) snatch.Landed -= OnSnatchLanded;
            foreach (Job item in jobs)
                if (item.gauntlet != null)
                {
                    item.gauntlet.Released -= OnGauntletReleased;
                    item.gauntlet.Changed -= OnGauntletChanged;
                }
            if (tryout != null)
            {
                tryout.Finished -= OnTryoutFinished;
                tryout.Heckle -= OnVrennHeckle;
                tryout.Salvaged -= OnPartSalvaged;
                if (tryout.Vehicle != null) tryout.Vehicle.Wrecked -= OnKartWrecked;
            }
            if (waves != null)
            {
                waves.Started -= OnWavesStarted;
                waves.TierReached -= OnTierReached;
                waves.KillsChanged -= OnKillsChanged;
                waves.CalledOff -= OnWavesCalledOff;
                waves.AllCleared -= OnWavesCleared;
                waves.NeedsKart -= OnWavesNeedKart;
            }
            DesertMiniBoss.Defeated -= OnBossDefeated;
            TrophyPickup.PickedUp -= OnTrophyPickedUp;
            TrophyStand.Placed -= OnTrophyPlaced;
            EngineCorePickup.Recovered -= OnCoreRecovered;
            if (wormAmbush != null)
            {
                wormAmbush.FightStarted -= OnWormFight;
                wormAmbush.FightLost -= OnWormLost;
                if (wormAmbush.Worm != null) wormAmbush.Worm.Defeated -= OnWormDefeated;
            }
            if (lair != null)
            {
                lair.Collapsed -= OnLairOpen;
                lair.Emerged -= OnEmerged;
            }
        }

        private void Start()
        {
            if (vrenn != null)
            {
                vrennHome = vrenn.transform.position;
                vrennHomeRotation = vrenn.transform.rotation;
            }
            if (Kart != null)
            {
                kartPit = Kart.transform.position;
                kartPitRotation = Kart.transform.rotation;
            }
            foreach (TrophyStand stand in FindObjectsByType<TrophyStand>()) Signal(stand, false);
            SetStage(Stage.Welcome);
            Signal(cavendish, true);
            Quest("Breakfast", "Talk to Cavendish at his camp by the dock.");
            AttachSave(); // save/load (SaveLoad/DesertStory.Save.cs): autosaves, and a loaded save is put back
        }

        private void Update()
        {
            // (12-06: the "]" skip to Act 2 is now Settings > Developer's quest list; BeginSkipToAct2 stays for the tests.)
            // The ruins' fights are Skimmer only (12-02): once the count is running, and through Cindermaw, no getting out.
            KartVehicle kart = Kart;
            if (kart != null)
                kart.LockedIn = job == SpeedwayJob && ((stage == Stage.MainEvent && waves != null && waves.Running) ||
                                                     stage == Stage.Arrival || stage == Stage.Hunt || stage == Stage.Fight);
            // Bought from Eugene (12-02): the wreck is towed away; the repaired kart waits at camp (KartGarage).
            if (kart != null && kart.Damaged && kart.gameObject.activeSelf && KartGarage.Owned) kart.Tow();
            // No Drunk Driving car on the Speedway while Cindermaw is on (11-23).
            var driving = SignalLost.Mudlands.DrunkDriving.Instance;
            if (driving != null)
            {
                bool onFoot = job == SpeedwayJob && (stage == Stage.Arrival || stage == Stage.Fight);
                if (onFoot) driving.Block(this);
                else driving.Unblock(this);
            }
            // The wrap-up after the Core Worm, over the radio (Cavendish has left camp, 12-07).
            if (stage == Stage.Homecoming && wrapUpPending && !DialogueUi.Instance.PopupOpen && !SignalLost.Cutscenes.CutscenePlayer.Playing)
                RadioWrapUp();
            Job current = CurrentJob;
            if (current == null || current.boss == null) return;
            if (stage == Stage.Hunt && current.boss.Engaged) EnterFight();
            else if (stage == Stage.Fight && !current.boss.Engaged && !current.boss.IsDead) EnterHunt(false);
            else if (stage == Stage.Loot && PartRecovered != partHandled)
            {
                partHandled = PartRecovered; // the part is picked up by walking over it
                UpdateLoot();
                if (trophyPlaced && partHandled) OnTrophyHome();
            }
            // A radio report that got cut off (another conversation opened over it) calls back a little later.
            else if (stage == Stage.Report && radioPending && !DialogueUi.Instance.PopupOpen && Time.time >= nextRadio)
                RadioReport();
        }

        // ---------- Cavendish on the radio (12-07) ----------

        // Lawson, 12-07: "have cavendish do quests over the radio unless they need to be actually at the camp to perform
        // the quest like for the egg". The job reports (and the call home before the Core Worm) come over the radio, so
        // a job's loot no longer means a walk back to camp. The eggs, the fry-up and the Engine Core stay at camp.
        private bool radioPending;
        private float nextRadio;

        private void Radio(string title, string[] lines, Action done)
        {
            SignalLost.Audio.Sfx.Play("scanner_ping", 0.5f, 0.7f);
            DialogueUi.Instance.BeginConversation(null, "Cavendish", "Radio: " + title, lines, done, "Over and out");
        }

        private void RadioReport()
        {
            radioPending = true;
            nextRadio = Time.time + 6f;
            Job current = CurrentJob;
            Radio(current.title, Reports[Mathf.Min(job, Reports.Length - 1)], () =>
            {
                radioPending = false;
                if (stage == Stage.Report) AfterReport();
            });
        }

        // ---------- NPC conversations (INpcStory) ----------

        public bool TalkTo(NpcActor npc, PlayerInteractor talker)
        {
            if (npc != null && npc == doris) return TalkToDoris();
            if (npc != null && npc == vrenn) return TalkToVrenn();
            if (npc != cavendish) return false;
            NpcDialogue bubble = cavendish.Dialogue;
            Job current = CurrentJob;
            switch (stage)
            {
                case Stage.Welcome:
                    Converse("Breakfast Run", Welcome, BeginEggs);
                    return true;
                case Stage.Eggs:
                    return Remind(bubble, new[]
                    {
                        "Three eggs, mechanic. My stomach is making noises a capybara should never make.",
                        "Hoodoos out west, the big stone arch over the canyon, and a dead tree in the dry riverbed.",
                        "Use your scanner. It's very good at eggs. I assume."
                    });
                case Stage.ReportEggs:
                    Converse("Breakfast Run", EggReport, AfterEggReport);
                    return true;
                case Stage.Cooking:
                    return Remind(bubble, new[] { "The pan's on the fire. Go on, chef. I'll supervise. Loudly." });
                case Stage.Breakfast:
                    return Remind(bubble, new[] { "Mmf. Don't talk with your mouth full. Or with mine." });
                case Stage.Track:
                case Stage.Salvage:
                case Stage.Tryout:
                case Stage.MainEvent:
                case Stage.Arrival:
                    return Remind(bubble, new[]
                    {
                        "East, mechanic, to the old causeway on the salt flat. Follow the smoke.",
                        "Something crashed out there. Where there's a crash, there's someone who needs a mechanic.",
                        "If they want a mechanic, you're a mechanic. Go and be one."
                    });
                case Stage.Tasks:
                    return Remind(bubble, job == 0
                        ? new[] { "West, mechanic. Follow the feathers. Big grey ones; you can't miss them." }
                        : job == 1
                            ? new[] { "East, toward the Mesa Pass. Follow the smoke and smother those fires." }
                            : new[] { "North-west, to the sump. Seal those leaks and Pitchclaw will come to you." });
                case Stage.Hunt:
                case Stage.Fight:
                    return Remind(bubble, new[] { $"{current.boss.DisplayName} is out there in {current.where}. Off you go!" });
                case Stage.Loot:
                    return Remind(bubble, trophyPlaced
                        ? new[] { $"It's on the rack already, pride of place. Now grab the {current.boss.PartName.ToLowerInvariant()} it dropped, and I'll radio you." }
                        : new[] { $"Did {current.boss.DisplayName} leave anything behind? Pick it up and the crabs will have it on the rack before you're home." });
                case Stage.Report:
                    Converse(current.title, Reports[Mathf.Min(job, Reports.Length - 1)], AfterReport);
                    return true;
                case Stage.WormWaiting:
                    return Remind(bubble, new[] { "Something's down there, under the rack. I can feel it in my whiskers. Go carefully." });
                case Stage.Homecoming when fangPlaced:
                    Converse("Safe Keeping", WrapUp, EnterDone);
                    return true;
                case Stage.Homecoming:
                    return Remind(bubble, new[] { "You're back! What's that you've got? A fang? Put it on a stand, quick, before I faint." });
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

        // ---------- Act 1: Breakfast ----------

        private bool TalkToDoris()
        {
            NpcDialogue bubble = doris.Dialogue;
            if (bubble == null) return false;
            if (bubble.AdvanceManual()) return true;
            string[] lines = breakfastDone ? DorisAfterLines : stage == Stage.Eggs ? DorisEggLines : DorisLines;
            bubble.SpeakManual(lines[nextDoris++ % lines.Length]);
            return true;
        }

        private void BeginEggs()
        {
            Signal(cavendish, false);
            SetStage(Stage.Eggs);
            foreach (QuestTask egg in eggs) if (egg != null) { egg.Armed = !egg.IsDone; Signal(egg, !egg.IsDone); }
            UpdateEggs();
        }

        private int EggsTaken
        {
            get
            {
                int taken = 0;
                foreach (QuestTask egg in eggs) if (egg != null && egg.IsDone) taken++;
                return taken;
            }
        }

        private void UpdateEggs() =>
            Quest("Breakfast Run", "Cavendish wants three big speckled eggs from the nests he's seen. \"Abandoned, I'm sure.\"\n" +
                $"Eggs: {EggsTaken} / {eggs.Length}");

        private void OnEggTaken(QuestTask egg)
        {
            Signal(egg, false);
            if (stage != Stage.Eggs) return;
            MiniBossHud.Message($"EGG {EggsTaken} / {eggs.Length}", new Color(1f, 0.92f, 0.7f), 2f);
            // Doris sees you take the one in the Wash.
            if (doris != null && doris.Dialogue != null && Vector3.Distance(doris.transform.position, egg.transform.position) < 40f)
                doris.Dialogue.Speak(DorisEggLines[0]);
            if (EggsTaken < eggs.Length) { UpdateEggs(); return; }
            SetStage(Stage.ReportEggs);
            Signal(cavendish, true);
            Quest("Breakfast Run", "Three eggs! Take them back to Cavendish at camp.");
        }

        private void BeginCooking()
        {
            Signal(cavendish, false);
            SetStage(Stage.Cooking);
            if (stove != null)
            {
                stove.Ready = true;
                Signal(stove, true);
            }
            Quest("Fry-Up du Jour", "Cook Cavendish's fry-up at the camp fire: all three eggs at once, golden on both sides. Flick the mouse up to flip them, keep them in the pan, then serve (E). The better they're cooked, the better he pays.");
        }

        private void OnCooked(int score)
        {
            if (stage != Stage.Cooking) return;
            Signal(stove, false);
            SetStage(Stage.Breakfast);
            StartCoroutine(Breakfast(score));
        }

        // Cavendish rates it, you eat... and Briarwing comes for its eggs.
        private System.Collections.IEnumerator Breakfast(int score)
        {
            int dropped = stove != null ? stove.Dropped : 0;
            string verdict = score >= 9 ? $"A {score}. Magnificent. I may weep." :
                score >= 6 ? $"A {score}. The shell is a bold choice, but it works." :
                score >= 3 ? $"A {score}. It's... rustic. Like a campfire. Literally, some of it is campfire." :
                $"A {score}. I've eaten worse. Not recently. Not willingly.";
            if (dropped > 0) verdict += dropped == 1 ? " The one off the floor was crunchy. I ate it anyway." : $" {dropped} off the floor. Crunchy. I ate them anyway.";
            Quest("Fry-Up du Jour", $"Breakfast is served. Cavendish gives it {score} / 10.");
            PayForBreakfast(score);
            NpcDialogue bubble = cavendish != null ? cavendish.Dialogue : null;
            if (bubble != null) bubble.Speak(4f, verdict, "Mmf. Mmmf. Eat up, mechanic. Big day.", "...Mechanic. Don't look up.");
            // Space (Jump) skips ahead to the snatch (which can be skipped in turn).
            DialogueUi.Instance.Subtitle("", $"{SignalLost.Core.KeyBindings.Display("jump")} to skip", 3f);
            bool skipped = false;
            System.Collections.IEnumerator Wait(float seconds)
            {
                for (float t = 0f; t < seconds && !skipped; t += Time.deltaTime)
                {
                    if (t > 0.1f && SignalLost.Core.KeyBindings.WasPressed("jump")) skipped = true;
                    yield return null;
                }
            }
            for (int bite = 0; bite < 3 && !skipped; bite++)
            {
                yield return Wait(1.5f);
                if (skipped) break;
                SignalLost.Audio.Sfx.Play(bite == 2 ? "flask_burp" : "flask_glug", 0.6f, 1.3f);
                MiniBossHud.Message(bite == 0 ? "*nom*" : bite == 1 ? "*nom nom*" : "*burp*", new Color(1f, 0.9f, 0.7f), 1.2f);
            }
            yield return Wait(3.5f);
            yield return null; // so the same press doesn't also skip the snatch
            if (snatch != null && player != null) snatch.Begin(player.gameObject);
            else OnSnatchLanded();
        }

        private void OnSnatchLanded()
        {
            if (stage != Stage.Breakfast) return;
            breakfastDone = true;
            job = 0;
            trophyPlaced = partHandled = false;
            droppedTrophy = null;
            partsAtStart = ShipPartDrop.CountFor(StageProgress.Desert);
            EnterHunt(false);
        }

        // 12-07 (Lawson: "the better the eggs are cooked the more currency he gives you"): the egg run pays after the
        // fry-up, by its score, rather than when the eggs are handed over.
        private void AfterEggReport() => BeginCooking();

        private static void PayForBreakfast(int score)
        {
            int metal = 2 + score;                                  // 3 to 12
            int wiring = score >= 9 ? 3 : score >= 6 ? 2 : score >= 3 ? 1 : 0;
            if (score >= 9) Pay("Fry-Up du Jour", (ScrapType.ScrapMetal, metal), (ScrapType.Wiring, wiring), (ScrapType.FuelCells, 1));
            else if (wiring > 0) Pay("Fry-Up du Jour", (ScrapType.ScrapMetal, metal), (ScrapType.Wiring, wiring));
            else Pay("Fry-Up du Jour", (ScrapType.ScrapMetal, metal));
        }

        // Each report pays (Lawson, 11-23: scrap now, the desert upgrades later), then gives the next job.
        private void AfterReport()
        {
            radioPending = false;
            if (job == 0)
            {
                Pay("Briarwing", (ScrapType.ScrapMetal, 12), (ScrapType.Wiring, 4), (ScrapType.FuelCells, 2));
                BeginTrack();
                return;
            }
            if (job == SpeedwayJob)
            {
                if (tryoutScore >= 8) Pay("Cindermaw", (ScrapType.ScrapMetal, 12), (ScrapType.CircuitBoards, 4), (ScrapType.FuelCells, 2), (ScrapType.Wiring, 2));
                else Pay("Cindermaw", (ScrapType.ScrapMetal, 12), (ScrapType.CircuitBoards, 4), (ScrapType.FuelCells, 2));
            }
            BeginJob(job + 1);
        }

        private static void Pay(string what, params (ScrapType type, int amount)[] scrap)
        {
            PlayerInventory pockets = PlayerInventory.Current;
            if (pockets == null) return;
            var parts = new System.Collections.Generic.List<string>();
            foreach ((ScrapType type, int amount) in scrap)
            {
                pockets.AddScrap(type, amount);
                parts.Add($"+{amount} {ScrapInfo.Name(type)}");
            }
            SignalLost.Audio.Sfx.Play("scrap_vacuum", 0.8f);
            MiniBossHud.Message("Cavendish pays: " + string.Join(", ", parts), new Color(0.75f, 1f, 0.75f), 3.5f);
        }

        // ---------- Act 2: The Causeway Ruins ----------

        /// <summary>Cindermaw's place in <see cref="jobs"/>.</summary>
        private const int SpeedwayJob = 1;
        private const string TrackTitle = "Smoke over the Ruins";
        private const string MainEventTitle = "Smoke Him Out";

        private void BeginTrack()
        {
            Signal(cavendish, false);
            job = SpeedwayJob;
            SetStage(Stage.Track);
            Signal(vrenn, true);
            Quest(TrackTitle, "Smoke to the east, over the old causeway ruins on the salt flat. Something came down hard. Go and see.");
        }

        private bool TalkToVrenn()
        {
            NpcDialogue bubble = vrenn.Dialogue;
            switch (stage)
            {
                case Stage.Track:
                    DialogueUi.Instance.BeginConversation(vrenn.transform, "Vrenn", TrackTitle, VrennIntro, BeginSalvage);
                    return true;
                case Stage.Salvage:
                    return VrennSays(bubble, VrennSalvageLines);
                case Stage.Tryout:
                    if (tryoutScore > 0) { BeginMainEvent(); return true; } // passed but never moved on: catch up
                    return VrennSays(bubble, VrennTryoutLines);
                case Stage.MainEvent:
                    return VrennSays(bubble, VrennMainEventLines);
                case Stage.Arrival:
                case Stage.Hunt when job == SpeedwayJob:
                case Stage.Fight when job == SpeedwayJob:
                    return VrennSays(bubble, new[] { "I'm covering you! From here! It's a tactical position!" });
                default:
                    return VrennSays(bubble, championed ? VrennChampionLines : VrennIdleLines);
            }
        }

        private bool VrennSays(NpcDialogue bubble, string[] lines)
        {
            if (bubble == null) return false;
            if (bubble.AdvanceManual()) return true;
            bubble.SpeakManual(lines[nextVrenn++ % lines.Length]);
            return true;
        }

        // 12-05 (Lawson: "its scattered slightly with the player collecting them then puting them together"): the crash
        // threw the Skimmer's eight parts round the site. Each has a scanner signal; picked up, it goes on the tarp.
        private void BeginSalvage()
        {
            if (stage != Stage.Track) return;
            Signal(vrenn, false);
            SetStage(Stage.Salvage);
            if (tryout != null) tryout.BeginSalvage();
            if (tryout == null || tryout.AllCollected) { BeginTryout(); return; }
            Quest(TrackTitle, SalvageLine);
        }

        private string SalvageLine => tryout == null ? "" :
            $"Vrenn's Skimmer was blown to bits. Find its parts round the crash site (your scanner points to them) and pick them up.\nParts salvaged: {tryout.CollectedCount} / {tryout.PartCount}";

        private void OnPartSalvaged(int found, int total)
        {
            if (stage != Stage.Salvage) return;
            if (found < total)
            {
                Quest(TrackTitle, SalvageLine);
                if (found == 1 || found == total - 2) OnVrennHeckle(found == 1 ? "That's one. Seven to go. Chop chop." : "Two more, rookie. Nearly there.");
                return;
            }
            BeginTryout();
            // Vrenn's brief for the repair, anchored on the hull (where the player is heading) so walking over keeps it.
            DialogueUi.Instance.BeginConversation(tryout != null ? tryout.transform : vrenn.transform, "Vrenn", TrackTitle, VrennRepairBrief);
        }

        private void BeginTryout()
        {
            Signal(vrenn, false);
            SetStage(Stage.Tryout);
            if (tryout != null)
            {
                tryout.Ready = true;
                Signal(tryout, true);
            }
            Quest(TrackTitle, "Rebuild Vrenn's Skimmer against the clock (E at the hull to start).\n" +
                "Fit the parts from the tarp in the right order, then bolt down the bow pods and side thrusters with the bolt driver.");
        }

        // Vrenn shouts during the salvage and the repair (a refused part, a stripped bolt).
        private void OnVrennHeckle(string line)
        {
            if (vrenn != null && vrenn.Dialogue != null) vrenn.Dialogue.Speak(line);
            else DialogueUi.Instance.Subtitle("Vrenn", line, 3f);
        }

        private void OnTryoutFinished(bool passed, float seconds, int score)
        {
            if (stage != Stage.Tryout) return;
            if (!passed)
            {
                if (vrenn != null && vrenn.Dialogue != null) vrenn.Dialogue.Speak(VrennFailLines[nextVrenn++ % VrennFailLines.Length]);
                Quest(TrackTitle, "Failed! Start the repair again at the Skimmer's hull.\n" +
                    "Fit the parts in order, then bolt every pod down, letting go in the green.");
                return;
            }
            tryoutScore = score;
            tryoutTime = seconds;
            Signal(tryout, false);
            string verdict = score >= 9 ? $"{seconds:0.0} seconds. {score} out of ten. Huh. You've done this before."
                : score >= 6 ? $"{seconds:0.0} seconds. {score} out of ten. Not bad, rookie. Not bad at all."
                : $"{seconds:0.0} seconds. {score} out of ten. My old crew were quicker, and they were rubbish. But she'll fly.";
            // The pass moves the story on at once; Vrenn's lines are only flavour, anchored on the Skimmer, where the
            // player stands (11-27: a conversation anchored far away closed at once and lost its callback).
            BeginMainEvent();
            DialogueUi.Instance.BeginConversation(tryout != null ? tryout.transform : null, "Vrenn", MainEventTitle, new[]
            {
                verdict,
                "Now. Cindermaw only comes out when he's hungry, or when somebody's eating his dinner. The pests round the ruins ARE his dinner.",
                "So we thin them out until he smells it. Ticks on the causeway, armadillos in the gully, worse the more you bag.",
                "She's got a cannon on the nose: hold left click to spray, right click to charge a big one. Glowing glyphs on the road kick you forward; shield cells top up her armour.",
                $"Get on, fly out onto the causeway and watch the old gate's crystals. {(waves != null ? waves.KillTarget : 80)} pests should do it. Skimmer only, no getting off. I'll call it on the comms."
            });
        }

        private void BeginMainEvent()
        {
            if (stage != Stage.Tryout) return;
            SetStage(Stage.MainEvent);
            // The Skimmer lifts off its cradle: the hunt is fought from it.
            if (Kart != null) Kart.MakeDrivable();
            if (waves != null)
            {
                waves.CanRun = () => Kart == null || Kart.Driven;
                waves.Arm();
                Signal(waves, true);
            }
            Quest(MainEventTitle, "Thin out the pests round the Causeway Ruins from the Skimmer until Cindermaw smells it. Get on (E), fly out onto the causeway and watch the old gate's crystals.");
        }

        // The kill count (12-05: no waves; kill so many, and new kinds join in as the count climbs).
        private string KillLine => waves == null ? "" : $"Pests cleared: {waves.Kills} / {waves.KillTarget}";

        private void OnWavesStarted()
        {
            if (stage != Stage.MainEvent) return;
            Signal(waves, false);
            Quest(MainEventTitle, "Thin them out from the Skimmer! Rapid fire (left click), charge shots (right click), or run them down. Keep moving!\n" + KillLine);
        }

        private void OnKillsChanged(int kills)
        {
            if (stage != Stage.MainEvent || waves == null || !waves.Running) return;
            Quest(MainEventTitle, "Thin them out from the Skimmer! Rapid fire (left click), charge shots (right click), or run them down. Keep moving!\n" + KillLine);
        }

        private void OnTierReached(int tier)
        {
            if (stage != Stage.MainEvent) return;
            OnKillsChanged(waves.Kills);
        }

        private void OnWavesCalledOff()
        {
            if (stage != Stage.MainEvent) return;
            Signal(waves, true);
            Quest(MainEventTitle, "Vrenn called it off. Fly back onto the causeway on the Skimmer to pick up where you left off.\n" + KillLine);
        }

        private void OnWavesCleared()
        {
            if (stage != Stage.MainEvent) return;
            Signal(waves, false);
            SetStage(Stage.Arrival);
            StartCoroutine(CindermawArrives());
        }

        // The crystals go red, a rocket roar from the tunnel, and Cindermaw tears onto the causeway: he smelled it.
        // 12-05 (Lawson: "give him a spawning cutscene", "make the environment reflect that"): a letterboxed entrance.
        // The tunnel rumbles and smokes; lava pours out of it and spreads down the track as the fires catch and the sky
        // goes red; Cindermaw bursts out on its thruster, rears up and roars fire; its name card; back to the kart.
        // Space skips (to the end of it: the lava is out and Cindermaw on the track).
        private System.Collections.IEnumerator CindermawArrives()
        {
            Quest(MainEventTitle, "The pests are thinned out. Something in the hill is waking up...");
            if (waves != null) waves.RedLights();
            DialogueUi.Instance.Subtitle("Vrenn", "That's the rumble, rookie. He smelled it. He's coming. MY BOUNTY is coming!", 3f);
            SignalLost.Mudlands.DrunkDriving.Instance?.ForceEnd(false);
            yield return new WaitForSeconds(1.6f);

            Job current = CurrentJob;
            DesertMiniBoss boss = current.boss;
            Vector3 mouth = tunnel != null ? tunnel.position : (boss != null ? boss.transform.position : transform.position);
            // Out of the tunnel, onto the track: the way from the mouth to the nearest bit of track.
            Vector3 onto = -Vector3.forward;
            if (waves != null && waves.Line.Count > 1)
            {
                waves.TrackDistance(mouth, out int nearest);
                onto = waves.Line[nearest] - mouth;
                onto.y = 0f;
                if (onto.sqrMagnitude < 0.01f) onto = -Vector3.forward;
            }
            onto.Normalize();
            Vector3 inside = mouth - onto * 7f, outside = GroundBelow(mouth + onto * 10f);

            // The kart stops where it is; the boss waits in the tunnel, its own script off until the cutscene's done.
            KartVehicle kart = Kart;
            if (kart != null && kart.Body != null && !kart.Body.isKinematic) { kart.Body.linearVelocity = Vector3.zero; kart.Body.angularVelocity = Vector3.zero; }
            Camera chase = kart != null ? kart.ChaseCamera : null;
            bool chaseWasOn = chase != null && chase.enabled;
            Vector3 viewFrom = chase != null ? chase.transform.position : (player != null ? player.transform.position + Vector3.up * 2f : mouth + onto * 30f);
            Quaternion viewRotation = chase != null ? chase.transform.rotation : Quaternion.LookRotation(mouth - viewFrom);
            if (boss != null)
            {
                boss.enabled = false;
                var agent = boss.GetComponent<UnityEngine.AI.NavMeshAgent>();
                if (agent != null) agent.enabled = false;
                boss.transform.SetPositionAndRotation(inside, Quaternion.LookRotation(onto));
                boss.gameObject.SetActive(true);
            }
            if (vrenn != null && vrennHideout != null) vrenn.transform.SetPositionAndRotation(vrennHideout.position, vrennHideout.rotation);

            var shot = new SignalLost.Mudlands.BossEntrance(this);
            shot.Begin();
            if (chase != null) chase.enabled = false;
            Vector3 side = Vector3.Cross(Vector3.up, onto);

            // 1. The tunnel rumbles: a wide shot from the infield.
            shot.Cut(mouth + onto * 34f + side * 12f + Vector3.up * 9f, mouth + Vector3.up * 2f);
            SignalLost.Audio.Sfx.PlayAt("kong_roar", mouth, 0.7f, 0.55f, 160f);
            for (float t = 0f; t < 1.8f && !shot.Tick(); t += Time.deltaTime)
            {
                if (UnityEngine.Random.value < Time.deltaTime * 8f)
                    SignalLost.Effects.ParticleBurst.Spawn(SignalLost.Effects.ParticleBurst.Kind.Smoke, mouth + Vector3.up * UnityEngine.Random.Range(1f, 4f), onto + Vector3.up, 6, 2.5f, 3f, 60f, new Color(0.2f, 0.15f, 0.12f, 0.8f));
                SignalLost.Effects.CameraShake.Add(Time.deltaTime * 0.6f);
                yield return null;
            }
            DialogueUi.Instance.Subtitle("Vrenn", "Is the hill... GLOWING?", 2.5f);

            // 2. Lava pours out and runs down the track; the fires catch and the sky goes red.
            if (inferno != null) inferno.Erupt(mouth, 3.2f);
            SignalLost.Effects.ParticleBurst.Spawn(SignalLost.Effects.ParticleBurst.Kind.Fireball, mouth + Vector3.up * 2f, onto + Vector3.up * 0.3f, 40, 2.6f, 14f, 35f);
            SignalLost.Audio.Sfx.PlayAt("fire_crackle", mouth, 1f, 0.6f, 160f);
            if (!shot.Skipped)
            {
                shot.Cut(mouth + onto * 16f + side * 9f + Vector3.up * 3.5f, mouth + onto * 6f);
                yield return shot.Move(mouth + onto * 26f + side * 14f + Vector3.up * 6f, mouth + onto * 12f, 2.6f);
            }

            // 3. Cindermaw bursts out on its thruster.
            if (boss != null && !shot.Skipped)
            {
                shot.Cut(mouth + onto * 13f - side * 7f + Vector3.up * 1.6f, mouth + Vector3.up * 2f);
                shot.LookAt(boss.transform, Vector3.up * 2.5f);
                SignalLost.Audio.Sfx.PlayAt("rev", mouth, 1f, 0.5f, 160f);
                for (float t = 0f; t < 0.9f && !shot.Tick(); t += Time.deltaTime)
                {
                    float k = Mathf.SmoothStep(0f, 1f, t / 0.9f);
                    boss.transform.position = Vector3.Lerp(inside, outside, k);
                    SignalLost.Effects.ParticleBurst.Spawn(SignalLost.Effects.ParticleBurst.Kind.Fireball, boss.transform.position + Vector3.up * 2.5f - onto * 3f, -onto, 3, 1.2f, 10f, 15f);
                    yield return null;
                }
                boss.transform.position = outside;
                SignalLost.Effects.ParticleBurst.Spawn(SignalLost.Effects.ParticleBurst.Kind.Sand, outside + Vector3.up * 0.5f, Vector3.up, 40, 2f, 6f, 80f);
                SignalLost.Effects.CameraShake.Add(0.6f);
            }

            // 4. It rears, roars fire at the sky, and slams down: the name card.
            if (boss != null && !shot.Skipped)
            {
                SignalLost.Audio.Sfx.PlayAt("kong_roar", outside, 1f, 0.7f, 160f);
                SignalLost.Mudlands.MudHud.Title("CINDERMAW", "the Ash Drake: Vrenn's bounty", 3.2f);
                Quaternion level = Quaternion.LookRotation(onto);
                for (float t = 0f; t < 2.2f && !shot.Tick(); t += Time.deltaTime)
                {
                    float rear = t < 1.5f ? Mathf.Sin(Mathf.Clamp01(t / 0.5f) * Mathf.PI * 0.5f) : 1f - Mathf.Clamp01((t - 1.5f) / 0.25f);
                    boss.transform.rotation = level * Quaternion.Euler(-28f * rear, 0f, 0f);
                    if (t > 0.4f && t < 1.5f && UnityEngine.Random.value < Time.deltaTime * 30f)
                        SignalLost.Effects.ParticleBurst.Spawn(SignalLost.Effects.ParticleBurst.Kind.Fireball, boss.transform.position + Vector3.up * 4.5f + onto * 2.5f, onto + Vector3.up * 1.4f, 6, 1.4f, 16f, 18f);
                    if (t >= 1.75f && t - Time.deltaTime < 1.75f)
                    {
                        SignalLost.Effects.ParticleBurst.Spawn(SignalLost.Effects.ParticleBurst.Kind.Sand, outside + Vector3.up * 0.3f, Vector3.up, 50, 2.5f, 7f, 85f);
                        SignalLost.Effects.CameraShake.Add(0.8f);
                    }
                    yield return null;
                }
                boss.transform.rotation = level;
            }

            // 5. Back to the kart.
            if (!shot.Skipped) yield return shot.Move(viewFrom, viewFrom + viewRotation * Vector3.forward * 10f, 1f);
            if (inferno != null) inferno.Complete();
            shot.End();
            if (chase != null) chase.enabled = chaseWasOn;
            DialogueUi.Instance.Subtitle("Vrenn", "THERE HE IS! CINDERMAW! MIND THE LAVA! I'll... cover you from behind the columns!", 3.5f, true);

            trophyPlaced = partHandled = false;
            droppedTrophy = null;
            partsAtStart = ShipPartDrop.CountFor(StageProgress.Desert);
            if (boss != null)
            {
                boss.transform.rotation = Quaternion.LookRotation(onto);
                var agent = boss.GetComponent<UnityEngine.AI.NavMeshAgent>();
                if (agent != null) agent.enabled = true;
                boss.enabled = true;
                if (boss is Cindermaw drake) drake.SetKartFight(true);
                boss.ArriveFrom(shot.Skipped ? outside : boss.transform.position);
                MiniBossHud.Message("CINDERMAW HAS COME OUT!", new Color(1f, 0.55f, 0.25f), 3f);
            }
            SetStage(Stage.Hunt);
            Signal(boss, true);
            Quest(current.title, current.huntObjective + "\nMind the lava: it burns through the Skimmer's armour.");
        }

        /// <summary>Whether Cindermaw's entrance cutscene is playing (tests).</summary>
        public bool InCindermawEntrance => stage == Stage.Arrival;

        // ---------- Testing tools (12-05) ----------

        private bool skippingToAct2;

        // The skip runs on its own object: skipping the snatch stops every coroutine on the story, this one included.
        private sealed class SkipRunner : MonoBehaviour { }

        /// <summary>Starts the "]" skip (see <see cref="SkipToAct2"/>).</summary>
        public void BeginSkipToAct2()
        {
            if (skippingToAct2 || job != 0) return;
            var host = new GameObject("Testing tool: skip to Act 2").AddComponent<SkipRunner>();
            host.StartCoroutine(RunSkip(host.gameObject));
        }

        private System.Collections.IEnumerator RunSkip(GameObject host)
        {
            yield return SkipToAct2();
            Destroy(host);
        }
        /// <summary>The "]" skip has run and left you at Cavendish's camp (tests).</summary>
        public bool SkippedToAct2 { get; private set; }

        /// <summary>
        /// The "]" testing tool (Lawson, 12-05: "automatically brings me to cavendish immediately after starting act 2"): from
        /// anywhere in Act 1, everything is done as if played (the eggs, the fry-up, Briarwing beaten, the trophy home, the
        /// report and its pay), then you're stood at Cavendish's camp, facing him, with Act 2 (the Speedway) just begun.
        /// </summary>
        private System.Collections.IEnumerator SkipToAct2()
        {
            if (skippingToAct2 || job != 0) yield break;
            skippingToAct2 = true;
            MiniBossHud.Message("TESTING TOOL: SKIPPING ACT 1...", new Color(1f, 0.85f, 0.3f), 2f);
            SignalLost.Mudlands.DrunkDriving.Instance?.ForceEnd(false);
            // Time-boxed, not step-counted: some steps (the fry-up's verdict, the snatch) take a few seconds to play out.
            float giveUp = Time.time + 120f;
            while (Time.time < giveUp && !(job == SpeedwayJob && stage == Stage.Track))
            {
                DialogueUi.Instance.CloseAll();
                if ((stage == Stage.Hunt || stage == Stage.Fight) && CurrentJob.boss != null)
                {
                    // Briarwing: brought down for real, so its defeat runs the usual way (trophy, part, loot).
                    DesertMiniBoss boss = CurrentJob.boss;
                    if (CurrentJob.gauntlet != null && !CurrentJob.gauntlet.Cleared) CurrentJob.gauntlet.ClearForTests();
                    if (!boss.gameObject.activeSelf) boss.gameObject.SetActive(true);
                    yield return new WaitForSeconds(1f); // let it wake up properly first
                    var health = boss.GetComponent<SignalLost.Combat.Health>();
                    for (int i = 0; i < 200 && health != null && !health.IsDead; i++)
                    {
                        health.TakeDamage(health.Max * 0.3f, player != null ? player.gameObject : null);
                        yield return new WaitForSeconds(0.1f);
                    }
                    yield return new WaitForSeconds(0.3f);
                    continue;
                }
                Stage before = stage;
                CompleteCurrentForTests(); // Welcome, eggs, cooking, the snatch, the loot and the report
                for (float t = 0f; t < 6f && stage == before; t += Time.deltaTime) yield return null;
            }
            DialogueUi.Instance.CloseAll();
            // Stood at the camp, facing Cavendish.
            if (player != null && cavendish != null)
            {
                Vector3 him = cavendish.transform.position;
                Vector3 back = cavendish.transform.forward;
                back.y = 0f;
                if (back.sqrMagnitude < 0.01f) back = Vector3.forward;
                Vector3 at = GroundBelow(him + back.normalized * 3f) + Vector3.up * 0.1f;
                var body = player.GetComponent<CharacterController>();
                if (body != null) body.enabled = false;
                Vector3 look = him - at;
                look.y = 0f;
                player.transform.SetPositionAndRotation(at, Quaternion.LookRotation(look.sqrMagnitude > 0.01f ? look : Vector3.forward));
                if (body != null) body.enabled = true;
                Physics.SyncTransforms();
                player.GetComponent<FirstPersonController>()?.ResetMotion();
            }
            skippingToAct2 = false;
            SkippedToAct2 = job == SpeedwayJob && stage == Stage.Track;
            MiniBossHud.Message(SkippedToAct2 ? "TESTING TOOL: ACT 1 SKIPPED. Act 2: the Causeway Ruins" : "TESTING TOOL: couldn't finish Act 1 (" + stage + ")",
                new Color(1f, 0.85f, 0.3f), 3f);
        }

        /// <summary>
        /// Testing (12-05, not bound to a key): from anywhere in Act 2 (the Causeway Ruins) before Cindermaw, skip straight to
        /// his entrance: the parts are salvaged, the repair passes, the Skimmer is put on the road by the tunnel with you on
        /// it, the kill count is skipped and the cutscene plays.
        /// </summary>
        public string SkipToCindermaw()
        {
            if (job != SpeedwayJob || (stage != Stage.Track && stage != Stage.Salvage && stage != Stage.Tryout && stage != Stage.MainEvent))
                return "Skip to Cindermaw works in Act 2 (the Causeway Ruins), before he turns up.";
            DialogueUi.Instance.CloseAll();
            if (stage == Stage.Track) BeginSalvage();
            if (stage == Stage.Salvage && tryout != null) tryout.CollectAllForTests();
            if (stage == Stage.Tryout)
            {
                if (tryout != null) tryout.FinishForTests(30f);
                if (stage == Stage.Tryout) { tryoutScore = Mathf.Max(tryoutScore, 7); BeginMainEvent(); }
                DialogueUi.Instance.CloseAll();
            }
            if (stage != Stage.MainEvent) return "couldn't reach the Main Event";
            KartVehicle kart = Kart;
            if (kart != null && player != null && waves != null && waves.Line.Count > 1)
            {
                // On the track, a little way short of the tunnel and facing it.
                Vector3 mouth = tunnel != null ? tunnel.position : waves.transform.position;
                waves.TrackDistance(mouth, out int at);
                int from = (at - 30 + waves.Line.Count) % waves.Line.Count;
                Vector3 a = waves.Line[from], b = waves.Line[(from + 1) % waves.Line.Count];
                Vector3 forward = b - a;
                forward.y = 0f;
                if (!kart.Driven)
                {
                    kart.Rebuild(GroundBelow(a) + Vector3.up * 0.4f, Quaternion.LookRotation(forward));
                    kart.Board(player.gameObject);
                }
            }
            if (waves != null) waves.CompleteForTests();
            MiniBossHud.Message("TESTING TOOL: SKIPPED TO CINDERMAW", new Color(1f, 0.85f, 0.3f), 2.5f);
            return "skipped to Cindermaw";
        }

        // ---------- Testing tools (12-06): skip to a boss ----------

        /// <summary>Briarwing's and Pitchclaw's places in <see cref="jobs"/> (for <see cref="BeginSkipToBoss"/>).</summary>
        public const int BriarwingJob = 0, PitchclawJob = 2;

        private bool skippingToBoss;

        /// <summary>A skip (to Act 2 or to a boss) is running.</summary>
        public bool Skipping => skippingToAct2 || skippingToBoss;

        /// <summary>
        /// Whether the boss of job <paramref name="target"/> is still ahead of the story, or being fought, so
        /// <see cref="BeginSkipToBoss"/> can reach it from here. Once it's beaten the desert has to start over
        /// (<see cref="SignalLost.Progression.BossSkip"/> reloads it).
        /// </summary>
        public bool CanSkipToBoss(int target)
        {
            if (target < 0 || target >= jobs.Length || jobs[target].boss == null) return false;
            if (job != target) return job < target;
            switch (stage)
            {
                case Stage.Welcome: case Stage.Eggs: case Stage.ReportEggs: case Stage.Cooking: case Stage.Breakfast:
                case Stage.Tasks: case Stage.Hunt: case Stage.Fight:
                    return true;
                default:
                    return false;
            }
        }

        /// <summary>The boss of job <paramref name="target"/> is out and its gauntlet (if any) cleared.</summary>
        private bool AtBoss(int target) => job == target && (stage == Stage.Hunt || stage == Stage.Fight) &&
                                           (jobs[target].gauntlet == null || jobs[target].gauntlet.Cleared);

        /// <summary>
        /// The boss-skip testing tools (Settings > Developer; at first Page Up / Page Down) (Lawson, 12-06: "skip directly to the scorpion and wyvern boss"): from
        /// anywhere before the boss of job <paramref name="target"/>, everything before it is done as if played (the
        /// same steps as the "]" skip: conversations heard, the fry-up cooked, the snatch skipped, Act 2 run through and
        /// Cindermaw brought down for real, the leaks sealed), the boss's gauntlet is cleared, and you're stood near it
        /// with the fight about to start.
        /// </summary>
        public void BeginSkipToBoss(int target)
        {
            if (Skipping || !CanSkipToBoss(target)) return;
            skippingToBoss = true;
            var host = new GameObject("Testing tool: skip to " + jobs[target].boss.DisplayName).AddComponent<SkipRunner>();
            host.StartCoroutine(RunBossSkip(host.gameObject, target));
        }

        private System.Collections.IEnumerator RunBossSkip(GameObject host, int target)
        {
            yield return SkipToBoss(target);
            skippingToBoss = false;
            Destroy(host);
        }

        private System.Collections.IEnumerator SkipToBoss(int target)
        {
            var yellow = new Color(1f, 0.85f, 0.3f);
            string name = jobs[target].boss.DisplayName;
            MiniBossHud.Message($"TESTING TOOL: SKIPPING TO {name.ToUpperInvariant()}...", yellow, 2f);
            SignalLost.Mudlands.DrunkDriving.Instance?.ForceEnd(false);
            // Time-boxed, not step-counted: the fry-up's verdict, the snatch and Cindermaw's entrance take a while.
            float giveUp = Time.time + 180f;
            while (Time.time < giveUp && !AtBoss(target))
            {
                DialogueUi.Instance.CloseAll();
                Stage before = stage;
                int jobBefore = job;
                if ((stage == Stage.Hunt || stage == Stage.Fight) && job < target && CurrentJob.boss != null)
                {
                    // An earlier boss: brought down for real, so its defeat runs the usual way (trophy, part, loot).
                    Job earlier = CurrentJob;
                    // Switched on and started before its gauntlet lets it go: released first, it would engage unstarted.
                    if (!earlier.boss.gameObject.activeSelf) earlier.boss.gameObject.SetActive(true);
                    yield return null;
                    if (earlier.gauntlet != null && !earlier.gauntlet.Cleared) earlier.gauntlet.ClearForTests();
                    yield return new WaitForSeconds(1f); // let it wake up properly first
                    var health = earlier.boss.GetComponent<SignalLost.Combat.Health>();
                    for (int i = 0; i < 200 && health != null && !health.IsDead; i++)
                    {
                        health.TakeUnblockableDamage(health.Max * 0.3f, player != null ? player.gameObject : null);
                        yield return new WaitForSeconds(0.1f);
                    }
                    yield return new WaitForSeconds(0.3f);
                    continue;
                }
                if (stage == Stage.Tasks)
                {
                    foreach (QuestTask task in jobs[job].tasks) if (task != null && !task.IsDone) task.Complete();
                }
                else if (stage == Stage.MainEvent) SkipToCindermaw(); // on the Skimmer by the tunnel, the count skipped
                else if (stage != Stage.Arrival) CompleteCurrentForTests(); // Arrival: Cindermaw's entrance plays out
                for (float t = 0f; t < 12f && stage == before && job == jobBefore && !AtBoss(target); t += Time.deltaTime) yield return null;
            }
            DialogueUi.Instance.CloseAll();
            bool there = AtBoss(target);
            if (there)
            {
                Job goal = jobs[target];
                if (!goal.boss.gameObject.activeSelf) goal.boss.gameObject.SetActive(true);
                yield return null;
                PlaceNear(goal.boss);
            }
            MiniBossHud.Message(there ? $"TESTING TOOL: SKIPPED TO {name.ToUpperInvariant()}" : $"TESTING TOOL: couldn't reach {name} ({stage})",
                yellow, 3f);
        }

        /// <summary>Off the Skimmer and, if the boss is far off, stood on the ground 12 m from it, facing it.</summary>
        private void PlaceNear(DesertMiniBoss boss)
        {
            if (player == null || boss == null) return;
            KartVehicle kart = Kart;
            if (kart != null && kart.Driven) kart.Exit(true);
            Vector3 at = boss.transform.position;
            Vector3 away = player.transform.position - at;
            away.y = 0f;
            if (away.magnitude < 60f) return; // already there (the snatch drops you at the Roost)
            if (away.sqrMagnitude < 0.01f) away = Vector3.forward;
            Vector3 spot = GroundBelow(new Vector3(at.x, Mathf.Max(at.y, player.transform.position.y), at.z) + away.normalized * 12f) + Vector3.up * 0.1f; // well inside its 24 m arena, even if it has wandered off home
            var body = player.GetComponent<CharacterController>();
            if (body != null) body.enabled = false;
            Vector3 look = at - spot;
            look.y = 0f;
            player.transform.SetPositionAndRotation(spot, Quaternion.LookRotation(look.sqrMagnitude > 0.01f ? look : Vector3.forward));
            if (body != null) body.enabled = true;
            Physics.SyncTransforms();
            player.GetComponent<FirstPersonController>()?.ResetMotion();
        }

        private void Championed()
        {
            if (championed) return;
            championed = true;
            if (vrenn != null && vrennHideout != null && vrenn.transform.position == vrennHideout.position)
                vrenn.transform.SetPositionAndRotation(vrennHome, vrennHomeRotation);
            if (inferno != null) inferno.Cool();
            PlayerInventory.Current?.AddKeyItem(KeyItems.TrackChampionCard);
            MiniBossHud.Message("CINDERMAW'S BOUNTY TAG", new Color(1f, 0.92f, 0.6f), 3f);
            DialogueUi.Instance.Subtitle("Vrenn", "You... got him. MY bounty. ...Fine. Fair's fair. Take the tag, rookie. You earned it.", 4.5f);
            // The Skimmer gave its all: left smoking at the crash site; Vrenn signs it over and Eugene can fix it, for a price.
            StartCoroutine(KartRetires());
        }

        private Vector3 vrennHome;
        private Quaternion vrennHomeRotation;
        private Vector3 kartPit;
        private Quaternion kartPitRotation;

        /// <summary>Vrenn's Skimmer, as a vehicle (once rebuilt).</summary>
        private KartVehicle Kart => tryout != null ? tryout.Vehicle : null;

        private void OnWavesNeedKart()
        {
            if (stage != Stage.MainEvent) return;
            OnVrennHeckle("Not on foot, rookie! They'll eat you. Get on the Skimmer (E).");
        }

        // A downed Skimmer calls the count off, or resets Cindermaw; Vrenn patches it up back at the crash site.
        private void OnKartWrecked(KartVehicle kart)
        {
            if (job != SpeedwayJob) return;
            if (stage == Stage.MainEvent && waves != null) waves.CallOffWrecked();
            if ((stage == Stage.Hunt || stage == Stage.Fight) && CurrentJob.boss != null) CurrentJob.boss.ResetFight("kart wrecked");
            StartCoroutine(RebuildKart(kart));
        }

        private System.Collections.IEnumerator RebuildKart(KartVehicle kart)
        {
            DialogueUi.Instance.Subtitle("Vrenn", "SKIMMER DOWN! Get it back here, I'll patch it one-handed. Two out of ten for flying.", 3f);
            yield return new WaitForSeconds(3f);
            if (kart == null || kart.Damaged || championed) yield break;
            kart.Rebuild(kartPit, kartPitRotation);
            MiniBossHud.Message("SKIMMER PATCHED UP at the crash site", new Color(0.6f, 1f, 0.7f), 2.5f);
            Quest(stage == Stage.MainEvent ? MainEventTitle : CurrentJob.title, "Vrenn patched the Skimmer up at the crash site. Get back on (E) and back out there.");
        }

        private System.Collections.IEnumerator KartRetires()
        {
            KartVehicle kart = Kart;
            if (kart == null) yield break;
            yield return new WaitForSeconds(2.5f);
            kart.Exit(true);
            kart.SetDamaged();
            SignalLost.Effects.ParticleBurst.Spawn(SignalLost.Effects.ParticleBurst.Kind.Smoke, kart.transform.position + Vector3.up, Vector3.up, 30, 1f, 2f, 60f);
            SignalLost.Audio.Sfx.PlayAt("car_crash", kart.transform.position, 0.8f, 0.8f, 40f);
            PlayerInventory.Current?.AddKeyItem(KeyItems.KartTitle);
            DialogueUi.Instance.Subtitle("Vrenn", "Ah. She's had it. Again. Keep her, rookie: she's bad luck for me anyway. Here's her keycard. That crab at your camp fixes anything, for a price.", 5f);
            MiniBossHud.Message("SKIMMER KEYCARD (Eugene can repair the Skimmer)", new Color(1f, 0.92f, 0.6f), 3.5f);
        }

        // ---------- The Chop Shop ----------

        private void BeginJob(int index)
        {
            Signal(cavendish, false);
            if (index >= jobs.Length) return;
            job = index;
            trophyPlaced = partHandled = false;
            droppedTrophy = null;
            partsAtStart = ShipPartDrop.CountFor(StageProgress.Desert);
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
            // 12-06: each leak sealed draws a few fodder (the gauntlet's skirmish), before the waves proper.
            if (jobs[job].gauntlet != null) jobs[job].gauntlet.Skirmish(task.transform.position);
            if (TasksDone < jobs[job].tasks.Length) { UpdateTasks(); return; }
            EnterHunt(true);
        }

        // The boss turns up once its task is done (in a puff of sand, if anyone is watching). 12-06: if its job has a
        // gauntlet, the waves come first and the boss is held back until they're cleared (OnGauntletReleased).
        private void EnterHunt(bool appear)
        {
            Job current = jobs[job];
            SetStage(Stage.Hunt);
            if (current.gauntlet != null && !current.gauntlet.Cleared)
            {
                gauntletAppear = appear;
                current.gauntlet.Arm();
                if (!current.gauntlet.Cleared)
                {
                    Signal(current.boss, false);
                    Signal(current.gauntlet, true);
                    Quest(current.title, current.gauntlet.Objective);
                    return;
                }
            }
            Signal(current.gauntlet, false);
            if (appear && current.boss != null)
            {
                current.boss.gameObject.SetActive(true);
                Vector3 at = current.boss.transform.position;
                SignalLost.Effects.ParticleBurst.Spawn(SignalLost.Effects.ParticleBurst.Kind.Sand, at + Vector3.up, Vector3.up, 40, 2f, 6f, 70f);
                SignalLost.Effects.ParticleBurst.Spawn(SignalLost.Effects.ParticleBurst.Kind.Smoke, at + Vector3.up, Vector3.up, 16, 2f, 2f, 80f);
                MiniBossHud.Message($"{current.boss.DisplayName.ToUpperInvariant()} IS OUT THERE", new Color(1f, 0.75f, 0.4f), 3f);
            }
            Signal(current.boss, true);
            Quest(current.title, current.huntObjective);
        }

        private bool gauntletAppear;

        private void OnGauntletReleased(BossGauntlet gauntlet)
        {
            Job current = CurrentJob;
            if (stage != Stage.Hunt || current == null || current.gauntlet != gauntlet) return;
            EnterHunt(gauntletAppear && gauntlet.HidesBoss);
        }

        private void OnGauntletChanged(BossGauntlet gauntlet)
        {
            Job current = CurrentJob;
            if (stage == Stage.Hunt && current != null && current.gauntlet == gauntlet && !gauntlet.Cleared) Quest(current.title, gauntlet.Objective);
        }

        private void EnterFight()
        {
            SetStage(Stage.Fight);
            Signal(CurrentJob.boss, false);
            Quest(CurrentJob.title, CurrentJob.fightObjective);
        }

        private void OnBossDefeated(DesertMiniBoss boss)
        {
            Job current = CurrentJob;
            if (current == null || boss != current.boss) return;
            SetStage(Stage.Loot);
            Signal(boss, false);
            if (job == SpeedwayJob) Championed();
            if (CampSave.IsPlaced(current.trophyId))
            {
                // Already on the rack from an earlier session: nothing new to carry home.
                trophyPlaced = true;
                OnTrophyHome();
                return;
            }
            Vector3 at = GroundBelow(boss.transform.position + boss.transform.right * 2.5f) + Vector3.up * 0.2f;
            droppedTrophy = TrophyPickup.Create(current.trophyId, at);
            droppedTrophy.gameObject.AddComponent<QuestSignalSource>();
            UpdateLoot();
        }

        private bool HasTrophy => CurrentJob != null && PlayerInventory.Current != null && PlayerInventory.Current.HasKeyItem(CurrentJob.trophyId);
        private bool PartRecovered => ShipPartDrop.CountFor(StageProgress.Desert) > partsAtStart;

        private void UpdateLoot()
        {
            Job current = CurrentJob;
            // Round 3 (12-07): picking the trophy up is enough to carry on; it goes on the rack whenever the player is
            // back at camp (the boat won't sail with a trophy still in the pockets).
            if (HasTrophy && !trophyPlaced)
            {
                OnTrophyHome();
                return;
            }
            Trophy trophy = Trophy.Find(current.trophyId);
            string name = trophy != null ? trophy.Name : "trophy";
            string trophyLine = trophyPlaced ? $"[x] {name} on the rack"
                : HasTrophy ? $"[  ] Set the {name.ToLowerInvariant()} on the new rack at camp"
                : $"[  ] Pick up {name.ToLowerInvariant()}";
            string partLine = PartRecovered ? $"[x] {current.boss.PartName}" : $"[  ] Grab the {current.boss.PartName.ToLowerInvariant()} it dropped";
            Quest(current.title, $"{current.boss.DisplayName} is beaten! Take the loot home.\n{trophyLine}\n{partLine}");
            bool carrying = HasTrophy && !trophyPlaced;
            foreach (TrophyStand stand in rack) Signal(stand, carrying && stand.TrophyId == null);
        }

        private void OnTrophyPickedUp(string id)
        {
            if (stage == Stage.Loot && CurrentJob != null && id == CurrentJob.trophyId) UpdateLoot();
            else if (stage == Stage.WormLoot && id == wormTrophyId)
            {
                fangTaken = true;
                UpdateWormLoot();
            }
        }

        private void OnTrophyPlaced(string id)
        {
            if ((stage == Stage.Loot || stage == Stage.Report) && CurrentJob != null && id == CurrentJob.trophyId)
            {
                trophyPlaced = true;
                OnTrophyHome();
            }
            else if (id == wormTrophyId)
            {
                // 12-07: the fang goes onto its stand by itself, straight from the lair.
                fangPlaced = true;
                if (stage == Stage.Homecoming) UpdateHomecoming();
            }
        }

        private void OnTrophyHome(bool force = false)
        {
            // 12-07: the trophy goes onto the rack by itself when picked up (TrophyPickup); the job moves on once the
            // part's in hand too. Merge 12-07: the report itself goes over main's R radio (CavendishRadio).
            if (stage != Stage.Loot || !trophyPlaced || (!PartRecovered && !force)) return;
            partHandled = true;
            foreach (TrophyStand stand in rack) Signal(stand, false);
            if (job >= jobs.Length - 1)
            {
                EnterWormWaiting(true);
                return;
            }
            SetStage(Stage.Report);
            Signal(cavendish, true);
            string name = Trophy.Find(CurrentJob.trophyId)?.Name.ToLowerInvariant() ?? "trophy";
            Quest(CurrentJob.title, $"The {name} is on the rack at camp. Report to Cavendish ({CavendishRadio.Hint}).");
        }

        // ---------- The Core Worm ----------

        // The last trophy is on the rack: the worm bursts out beside it (the player is standing right there).
        // 12-07: the trophies go on the rack by themselves, so Cavendish radios the player home for this one (the worm
        // still bursts out beside the rack, where the player has to stand).
        private void EnterWormWaiting(bool first)
        {
            SetStage(Stage.WormWaiting);
            if (wormAmbush != null) wormAmbush.Arm();
            foreach (TrophyStand stand in rack) Signal(stand, true);
            Quest(WormTitle, first
                ? (CampSave.IsPlaced(jobs[jobs.Length - 1].trophyId)
                    ? "All three trophies are on the rack, and something is shaking the ground under camp. Get back to the trophy rack."
                    : "The Chop Shop is beaten. Take the last trophy to the rack at camp.")
                : "The Core Worm is lurking under the camp again. Go back to the trophy rack when you're ready.");
            if (first) Radio(WormTitle, WormCall, null);
        }

        private static readonly string[] WormCall =
        {
            "Mechanic? Cavendish. That's all three on the rack. Lovely. Very shiny. Hand me that part when you're back... for safe keeping.",
            "Only, the rack's rattling. And the tent. And me. Something big is moving under the camp.",
            "Come home, would you? Carefully. I'll be... over here. Supervising."
        };

        private void OnWormFight()
        {
            foreach (TrophyStand stand in rack) Signal(stand, false);
            SetStage(Stage.WormFight);
            Quest(WormTitle, "Defeat the Core Worm. Hit the glowing blisters and its open mouth; hide behind a pillar when the core overloads.");
        }

        private void OnWormLost()
        {
            if (stage == Stage.WormFight) EnterWormWaiting(false);
        }

        private void OnWormDefeated()
        {
            SetStage(Stage.WormLoot);
            coreTaken = StageProgress.HasMainPart("Engine Core");
            fangTaken = false;
            if (CampSave.IsPlaced(wormTrophyId)) fangTaken = fangPlaced = true;
            else StartCoroutine(DropFang());
            UpdateWormLoot();
        }

        private System.Collections.IEnumerator DropFang()
        {
            // After the death throes, when the core floats free.
            yield return new WaitForSeconds(4f);
            CorewormArena arena = wormAmbush != null ? wormAmbush.Arena : null;
            Vector3 at = arena != null ? arena.Centre + Vector3.right * 3f : player.transform.position + player.transform.forward * 3f;
            if (arena != null) at = arena.NearestSolid(at);
            var fang = TrophyPickup.Create(wormTrophyId, at + Vector3.up * 0.2f);
            fang.gameObject.AddComponent<QuestSignalSource>();
        }

        private void OnCoreRecovered(string part)
        {
            coreTaken = true;
            if (stage == Stage.WormLoot) UpdateWormLoot();
        }

        private void UpdateWormLoot()
        {
            if (coreTaken && fangTaken)
            {
                SetStage(Stage.Collapse);
                Quest(WormTitle, "The roof is coming down! Get out of the red zone before the rubble lands.");
                if (lair != null) lair.BeginCollapse();
                else OnEmerged();
                return;
            }
            Quest(WormTitle, "The Core Worm is beaten! Grab the loot.\n" +
                (coreTaken ? "[x] Engine Core" : "[  ] Engine Core") + "\n" +
                (fangTaken ? "[x] Core Worm Fang" : "[  ] Core Worm Fang"));
        }

        private void OnLairOpen()
        {
            if (stage != Stage.Collapse) return;
            SetStage(Stage.Climb);
            if (lair.ExitPoint != null)
            {
                if (!lair.ExitPoint.TryGetComponent(out QuestSignalSource signal)) signal = lair.ExitPoint.gameObject.AddComponent<QuestSignalSource>();
                signal.enabled = true;
            }
            Quest(HomeTitle, "Climb the ledge round the rubble heap up into the daylight.");
        }

        private void OnEmerged()
        {
            if (stage != Stage.Climb && stage != Stage.Collapse) return;
            if (lair != null && lair.ExitPoint != null) Signal(lair.ExitPoint, false);
            SetStage(Stage.Homecoming);
            UpdateHomecoming();
        }

        // Lawson, 12-07: "After you beat the boss in the desert have cavendish no longer be at the camp." From the Core
        // Worm's defeat he is gone from camp (unseen, nothing to walk up to); his wrap-up comes over the radio once the
        // fang is on its stand, and after it he has left the island altogether (so he doesn't board the boat either).
        private void UpdateHomecoming()
        {
            bool carrying = PlayerInventory.Current != null && PlayerInventory.Current.HasKeyItem(wormTrophyId);
            foreach (TrophyStand stand in rack) Signal(stand, carrying && !fangPlaced && stand.TrophyId == null); // the desert's own stands
            if (fangPlaced)
            {
                Quest(HomeTitle, "Out in the open air again, in the Core Worm's old sand bowl. Cavendish is on the radio.");
                wrapUpPending = true; // Update makes the call once no other conversation is open
                return;
            }
            Quest(HomeTitle, "Out in the open air again, in the Core Worm's old sand bowl. Head back to camp.\n" +
                "[  ] Set the Core Worm Fang on a trophy stand");
        }

        private bool wrapUpPending;

        private void RadioWrapUp()
        {
            wrapUpPending = false;
            Radio("Safe Keeping", WrapUp, () => { if (stage == Stage.Homecoming) EnterDone(); });
        }

        private void EnterDone()
        {
            wrapUpPending = false;
            Signal(cavendish, false);
            SetStage(Stage.Done);
            Quest(HomeTitle, "The desert is cleared! The boat at the north dock can take you on to the next island.", true);
        }

        private readonly System.Collections.Generic.List<Renderer> hiddenCavendish = new System.Collections.Generic.List<Renderer>();
        private readonly System.Collections.Generic.List<Collider> shutCavendish = new System.Collections.Generic.List<Collider>();

        // Cavendish's presence at camp follows the story: there until the Core Worm is beaten, then out of sight (still
        // on the radio), then, once the desert is done, gone.
        private void UpdateCavendishAtCamp(Stage next)
        {
            if (cavendish == null) return;
            bool away = next >= Stage.WormLoot && next <= Stage.Done;
            if (away && hiddenCavendish.Count == 0 && shutCavendish.Count == 0)
            {
                foreach (Renderer part in cavendish.GetComponentsInChildren<Renderer>(false))
                    if (part.enabled) { part.enabled = false; hiddenCavendish.Add(part); }
                foreach (Collider part in cavendish.GetComponentsInChildren<Collider>(false))
                    if (part.enabled) { part.enabled = false; shutCavendish.Add(part); }
            }
            else if (!away)
            {
                foreach (Renderer part in hiddenCavendish) if (part != null) part.enabled = true;
                foreach (Collider part in shutCavendish) if (part != null) part.enabled = true;
                hiddenCavendish.Clear();
                shutCavendish.Clear();
            }
            if (next == Stage.Done) cavendish.gameObject.SetActive(false);
            else if (!cavendish.gameObject.activeSelf) cavendish.gameObject.SetActive(true);
        }

        // 12-07 (Lawson: "add smoke over the cindermaw area as the dialogue says there's smoke when there isnt any"): from
        // Cavendish's Briarwing report ("did you see the smoke out east?") until Cindermaw is beaten, a column of smoke
        // climbs out of Cindermaw's hill at the Causeway Ruins, where the player is told to follow it.
        private SignalLost.Effects.SmokeColumn ruinsSmoke;

        /// <summary>Is the smoke over the ruins rising (for tests)?</summary>
        public bool RuinsSmokeShowing => ruinsSmoke != null && ruinsSmoke.Showing;

        private bool RuinsSmokeWanted(Stage at)
        {
            switch (at)
            {
                case Stage.Report: return job == 0;
                case Stage.Track:
                case Stage.Salvage:
                case Stage.Tryout:
                case Stage.MainEvent:
                case Stage.Arrival: return true;
                case Stage.Tasks:
                case Stage.Hunt:
                case Stage.Fight: return job == SpeedwayJob;
                default: return false;
            }
        }

        private void UpdateRuinsSmoke(Stage next)
        {
            bool wanted = RuinsSmokeWanted(next);
            if (ruinsSmoke == null)
            {
                if (!wanted) return;
                // Out of Cindermaw's hill, above the tunnel mouth: off the track and clear of the Skimmer's build.
                Transform site = tunnel != null ? tunnel : tryout != null ? tryout.transform : null;
                if (site == null) return;
                ruinsSmoke = SignalLost.Effects.SmokeColumn.Create(site.position + Vector3.up * 7f, 75f, transform);
            }
            ruinsSmoke.Show(wanted);
        }

        // ---------- Helpers ----------

        private void SetStage(Stage next)
        {
            stage = next;
            UpdateCavendishAtCamp(next);
            UpdateRuinsSmoke(next);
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

        /// <summary>Skips Cavendish's welcome and starts the egg hunt (tests and debugging).</summary>
        public void SkipWelcome()
        {
            if (stage == Stage.Welcome) BeginEggs();
        }

        /// <summary>Tests: takes every egg, hears the report and cooks (scoring <paramref name="score"/>), up to breakfast.</summary>
        public void SkipToBreakfastForTests(int score)
        {
            if (stage == Stage.Welcome) BeginEggs();
            foreach (QuestTask egg in eggs) if (egg != null && !egg.IsDone) egg.Complete();
            if (stage == Stage.ReportEggs) BeginCooking();
            if (stage == Stage.Cooking && stove != null) stove.CookForTests(score);
        }

        /// <summary>Tests: skips the snatch's flight (drops the player at the Roost and wakes Briarwing).</summary>
        public void SkipSnatchForTests()
        {
            if (stage != Stage.Breakfast || snatch == null || player == null) return;
            StopAllCoroutines();
            snatch.SkipForTests(player.gameObject);
        }

        /// <summary>Takes the report as if Cavendish had been talked to (tests and debugging).</summary>
        public void SkipReport()
        {
            if (stage == Stage.Report) AfterReport();
        }

        public PitCrewTryout Tryout => tryout;
        public TrackWaves Waves => waves;
        public NpcActor Vrenn => vrenn;
        public Transform VrennHideout => vrennHideout;

        /// <summary>
        /// Testing (like the Mudlands' story): finishes the current step as if the player had done it, through the same
        /// paths the game uses: conversations are taken as heard, the tryout passes in <paramref name="tryoutSeconds"/>,
        /// the waves are skipped and the trophy goes on the rack. Fights are left to the caller (kill the boss); the
        /// Breakfast snatch is skipped. Returns what it did.
        /// </summary>
        public string CompleteCurrentForTests(float tryoutSeconds = 20f)
        {
            Stage before = stage;
            switch (stage)
            {
                case Stage.Welcome: DialogueUi.Instance.CloseAll(); BeginEggs(); break;
                case Stage.Eggs: foreach (QuestTask egg in eggs) if (egg != null && !egg.IsDone) egg.Complete(); break;
                case Stage.ReportEggs: DialogueUi.Instance.CloseAll(); AfterEggReport(); break;
                case Stage.Cooking: if (stove != null) stove.CookForTests(7); break;
                case Stage.Breakfast: SkipSnatchForTests(); break;
                case Stage.Report: DialogueUi.Instance.CloseAll(); AfterReport(); break;
                case Stage.Track: DialogueUi.Instance.CloseAll(); BeginSalvage(); break;
                case Stage.Salvage: DialogueUi.Instance.CloseAll(); if (tryout != null) tryout.CollectAllForTests(); DialogueUi.Instance.CloseAll(); break;
                case Stage.Tryout:
                    if (tryout != null) tryout.FinishForTests(tryoutSeconds);
                    if (stage == Stage.Tryout && tryoutScore > 0) { DialogueUi.Instance.CloseAll(); BeginMainEvent(); }
                    break;
                case Stage.MainEvent: if (waves != null) waves.CompleteForTests(); break;
                case Stage.Hunt when CurrentJob != null && CurrentJob.gauntlet != null && !CurrentJob.gauntlet.Cleared:
                    CurrentJob.gauntlet.ClearForTests();
                    break;
                case Stage.Loot:
                    trophyPlaced = true;
                    OnTrophyHome(true);
                    break;
                case Stage.Tasks when CurrentJob != null:
                    foreach (QuestTask task in CurrentJob.tasks) if (task != null && !task.IsDone) task.Complete();
                    break;
                case Stage.Homecoming when fangPlaced:
                    DialogueUi.Instance.CloseAll();
                    EnterDone();
                    break;
                default:
                    return "nothing to complete at " + stage;
            }
            return $"{before} -> {stage}";
        }
    }
}
