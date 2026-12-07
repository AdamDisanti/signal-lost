using System.Collections;
using System.Collections.Generic;
using SignalLost.Combat;
using SignalLost.Effects;
using SignalLost.Enemies;
using SignalLost.Enemies.Desert;
using SignalLost.Player;
using SignalLost.Inventory;
using SignalLost.Progression;
using SignalLost.UI;
using UnityEngine;

namespace SignalLost.Finale
{
    /// <summary>
    /// Runs the final fight (docs/final-boss.md): the intro when the player walks into the arena, the shield tasks
    /// between phases, the adds, the phase checkpoint when the player dies, and the end.
    /// <list type="bullet">
    /// <item><b>The horde (11-09):</b> Cavendish's robot creatures pour in for the whole fight, faster and more of them
    /// the longer it goes, the later the phase, and while the shield is up.</item>
    /// <item><b>Repair stages (11-10):</b> when the shield goes up the mech kneels to repair itself, immune, and sends
    /// in two robot copies of earlier bosses (<see cref="FinaleRobots"/>): Burn-Bot and Witch-Bot, then Mecha-Worm and
    /// Mecha-Buzzard, at half health and hitting the player at 70%. The next phase starts once both are beaten and
    /// the shield's task is done (12-06: the conduits are gone; one raid-style task per shield):</item>
    /// <item><b>First shield, motes (<see cref="MoteTask"/>):</b> Charged robots in the horde drop motes; carry them
    /// (they fade one every 10 s) to the bank at the mech's feet and dunk 15.</item>
    /// <item><b>Second shield, the light beam (<see cref="BeamTask"/>):</b> a Prism-Bot's kill makes the player a
    /// Lightbearer for 30 s, who can turn the three mirror pylons to carry the sun lens's beam into the shield.</item>
    /// <item><b>The overload (a hard wipe):</b> each shield gives <see cref="wipeSeconds"/> s. When it runs out the
    /// reactor overloads, the player dies, and the phase restarts through the usual retry.</item>
    /// <item><b>Phase 3:</b> the planned "ground the mech on the launch clamps" and the Reactor Core finale aren't built;
    /// phase 3 just fights to zero.</item>
    /// <item><b>The intro and the end (12-06):</b> cutscenes (<see cref="FinaleCutscenes"/>, <see cref="FinaleEnding"/>).</item>
    /// </list>
    /// </summary>
    public sealed partial class FinaleEncounter : MonoBehaviour
    {
        public struct Add
        {
            public GameObject Go;
            public Health Health;
        }

        public enum State { Waiting, Intro, Fighting, Won }

        /// <summary>The adds in the arena right now (Eugene's crew goes after these first).</summary>
        public static readonly List<Add> Adds = new List<Add>();

        [SerializeField] private CavendishMech mech;
        [SerializeField] private CombatZone arena;
        [Tooltip("Seconds each shield gives before the reactor overloads and wipes the player (Adam, 12-06: about 2:30).")]
        [SerializeField, Min(20f)] private float wipeSeconds = 150f;
        [Tooltip("Most Charged robots (first shield) or Prism-Bots (second) alive at once.")]
        [SerializeField, Min(1)] private int maxCarriers = 3;
        [Tooltip("The fight starts when the player is this close to the arena's middle.")]
        [SerializeField, Min(5f)] private float triggerRadius = 34f;
        [Tooltip("The horde: creatures Cavendish rebuilt as robots, sent in all fight (any enemy prefab; swap in each island's own as they're built).")]
        [SerializeField] private GameObject[] addPrefabs = new GameObject[0];
        [Tooltip("Seconds between horde spawns at the start, and the shortest it gets (Adam, 12-05: more fodder to build rage on).")]
        [SerializeField, Min(0.5f)] private float hordeInterval = 3.5f, hordeFastest = 1f;
        [Tooltip("Most horde creatures alive at once at the start, and the most ever.")]
        [SerializeField, Min(1)] private int hordeCap = 10, hordeMaxCap = 26;
        [Tooltip("Share of horde spawns that may be Spark Ticks, the ones that latch onto your face (Adam, 12-05: fewer of them).")]
        [SerializeField, Range(0f, 1f)] private float tickShare = 1f / 12f;
        [Tooltip("Most Spark Ticks alive at once.")]
        [SerializeField, Min(0)] private int maxTicks = 2;
        [Tooltip("The bosses the robot mini-bosses are copied from.")]
        [SerializeField] private FinaleRobots.Sources robotSources = new FinaleRobots.Sources();
        [Tooltip("Robot mini-bosses' health, as a share of the original's (two come at once).")]
        [SerializeField, Range(0.2f, 1.5f)] private float robotHealth = 0.5f;
        [Tooltip("How hard the robot mini-bosses hit the player, as a share of the original's damage.")]
        [SerializeField, Range(0.1f, 1.5f)] private float robotDamage = 0.7f;
        [Tooltip("How hard the mech hits the player (its weapons, missiles, fire), as a share of its listed damage (Adam, 12-05: 30% less; 12-06: harder again, 15% less).")]
        [SerializeField, Range(0.1f, 1.5f)] private float mechDamage = 0.85f;
        [Tooltip("Eugene first, then his cousins: who answers the call-in.")]
        [SerializeField] private GameObject[] crewPrefabs = new GameObject[0];
        [Tooltip("The camp the crabs put up during the ending's rebuild, with every level's trophy stands (DesertCamp).")]
        [SerializeField] private GameObject campPrefab;

        private static readonly string[] ShieldLines =
        {
            "Cavendish: You dented my reactor! Shields up, I need a moment. Burn-Bot, Witch-Bot: keep the mechanic busy!",
            "Cavendish: Not again! Hold still while I patch this... Worm, Buzzard, sic 'em!"
        };
        private static readonly string[] PhaseLines =
        {
            "",
            "Cavendish: You broke my shield?! Fine. FULL THROTTLE!",
            "Cavendish: Enough! Every system, everything you gave me, all at once!"
        };
        private static readonly string[] RetryLines =
        {
            "Cavendish: Up again? How very dependable of you.",
            "Cavendish: Shall we try that again, mechanic?",
            "Eugene: Don't give up! He's just a big rat in a can!"
        };

        public State Current { get; private set; } = State.Waiting;
        /// <summary>The ending, once the mech is down.</summary>
        public FinaleEnding Ending { get; private set; }
        /// <summary>True while a final fight is running (the knuckles' life steal is halved in boss fights).</summary>
        public static bool Fighting => running != null && running.Current == State.Fighting;
        private static FinaleEncounter running;
        public CavendishMech Mech => mech;
        public GameObject[] CrewPrefabs => crewPrefabs;
        public GameObject CampPrefab => campPrefab;
        public CrewCallIn Crew { get; private set; }
        public int Retries { get; private set; }
        /// <summary>The first shield's mote task while it runs.</summary>
        public MoteTask Motes { get; private set; }
        /// <summary>The second shield's light-beam task while it runs.</summary>
        public BeamTask Beam { get; private set; }
        /// <summary>Seconds until the reactor overloads (while a shield is up), or -1.</summary>
        public float WipeLeft => wipeAt > 0f ? Mathf.Max(0f, wipeAt - Time.time) : -1f;
        public float WipeSeconds => wipeSeconds;
        public bool TaskDone => (Motes != null && Motes.Done) || (Beam != null && Beam.Done);
        /// <summary>The current shield task's progress for the HUD ("" when none).</summary>
        public string TaskText =>
            Motes != null ? $"MOTES {Motes.Banked} / {MoteTask.Needed}" + (Motes.Carried > 0 ? $" (CARRYING {Motes.Carried})" : "")
            : Beam != null ? (Beam.Done ? "BEAM: SHIELD BROKEN" : Beam.OnShield ? "BEAM ON THE SHIELD!" : $"BEAM: {Beam.Reached} / 3 MIRRORS")
            : "";
        /// <summary>The robot mini-bosses sent in so far (alive or not).</summary>
        public IReadOnlyList<FinaleRobots.Robot> Robots => robots;
        /// <summary>Seconds of fighting so far (the horde grows with it).</summary>
        public float FightTime => Current == State.Fighting ? Time.time - fightStart : 0f;
        /// <summary>How many horde creatures may be alive right now (it grows with time, phase and the shield).</summary>
        /// <summary>Robot mini-bosses of the current repair still standing.</summary>
        public int RobotsLeft => repairRobots.FindAll(r => r.Alive).Count;
        public int RobotsTotal => repairRobots.Count;
        public int HordeCap => Mathf.Min(hordeMaxCap, hordeCap + 3 * (mech.Phase - 1) + Mathf.FloorToInt(FightTime / 60f * 2f) + (mech.Shielded ? 4 : 0));

        private PlayerLife player;
        private float wipeAt = -1f;
        private Coroutine adds;
        private int retryLine;
        private float fightStart;
        private readonly List<FinaleRobots.Robot> robots = new List<FinaleRobots.Robot>();
        private readonly List<FinaleRobots.Robot> repairRobots = new List<FinaleRobots.Robot>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Adds.Clear();
            running = null;
        }

        private void Start()
        {
            running = this;
            player = FindAnyObjectByType<PlayerLife>();
            if (player != null)
            {
                Crew = CrewCallIn.Ensure(player.gameObject, this);
                player.Health.Died += OnPlayerDied;
                player.Respawned += OnPlayerRespawned;
                player.Health.DamageModifier = (amount, source) => FromMech(source) ? amount * mechDamage : FromRobot(source) ? amount * robotDamage : amount;
            }
            mech.ShieldRaised += OnShieldRaised;
            mech.PhaseStarted += OnPhaseStarted;
            mech.Beaten += OnBeaten;
            mech.LastStandWarned += OnLastStand;
            FinaleHud.Ensure(this);
            if (arena != null) mech.SetArena(transform.position, arena.Radius - 4f);
            GameplayOverlay.Instance.SetQuest("Safe Keeping", "Cavendish is waiting at the wreck.");
            SignalLost.SaveLoad.SaveLevel.Attach(this); // save/load (SaveLoad/FinaleEncounter.Save.cs): saves before the fight
        }

        private void OnDestroy()
        {
            if (running == this) running = null;
            ScrapPickup.Unblock(this);
            if (mech != null) mech.LastStandWarned -= OnLastStand;
            if (LastStandZoom) { Time.timeScale = 1f; Time.fixedDeltaTime = 0.02f; }
            if (player != null)
            {
                player.Health.DamageModifier = null;
                player.Health.Died -= OnPlayerDied;
                player.Respawned -= OnPlayerRespawned;
            }
        }

        private void Update()
        {
            if (Current == State.Waiting && player != null && !player.IsRespawning)
            {
                Vector3 offset = player.transform.position - transform.position;
                offset.y = 0f;
                if (offset.magnitude <= triggerRadius) StartCoroutine(Intro());
            }
            Adds.RemoveAll(a => a.Go == null || a.Health == null || a.Health.IsDead);
            // The robot mini-bosses' own top-of-screen bars stay hidden; the finale HUD lists them.
            foreach (FinaleRobots.Robot robot in robots)
                if (robot.MiniBoss != null) MiniBossHud.Unregister(robot.MiniBoss);
            if (Current != State.Fighting) return;
            if (mech.Shielded && (Motes != null || Beam != null))
            {
                if (TaskDone) TryEndRepair();
                // An instruction window is open: the overload clock waits (Adam, 12-06).
                if (MechanicBriefing.Showing && wipeAt > 0f) wipeAt += Time.deltaTime;
                // The overload: the clock runs while the player is up.
                if (wipeAt > 0f && player != null && !player.IsRespawning && !player.Health.IsDead && Time.time >= wipeAt) Overload();
            }
        }

        // ---------- Intro ----------

        private IEnumerator Intro()
        {
            Current = State.Intro;
            // From here on nothing drops scrap: only the shield tasks' motes (Adam, 12-06).
            ScrapPickup.Block(this);
            GameplayOverlay.Instance.SetQuest("Safe Keeping", "...");
            // Drone footage of the player and Eugene facing Cavendish (12-06: the cutscene system, FinaleCutscenes.Intro).
            bool woke = false, done = false;
            introCutscene = FinaleCutscenes.Intro(this, () => { woke = true; mech.Wake(); }).Play(() => done = true);
            yield return new WaitUntil(() => done);
            introCutscene = null;
            if (!woke) mech.Wake();
            BeginFighting();
            // Eugene sends the cousins in straight away (the usual call-in: they leave after it, and G calls them again).
            Crew.Call();
        }

        private SignalLost.Cutscenes.CutscenePlayer introCutscene;

        private void BeginFighting()
        {
            Current = State.Fighting;
            Crew.Enabled = true;
            fightStart = Time.time;
            if (adds != null) StopCoroutine(adds);
            adds = StartCoroutine(Horde());
        }

        /// <summary>Skips the intro's dialogue (for tests).</summary>
        public void SkipIntro()
        {
            if (Current != State.Waiting && Current != State.Intro) return;
            StopAllCoroutines();
            if (introCutscene != null) { var cut = introCutscene; introCutscene = null; cut.Stop(); }
            ScrapPickup.Block(this);
            mech.Wake();
            BeginFighting();
        }

        private static void Say(string line, float seconds)
        {
            int colon = line.IndexOf(':');
            string speaker = colon > 0 ? line.Substring(0, colon) : "";
            DialogueUi.Instance?.Subtitle(speaker, colon > 0 ? line.Substring(colon + 1).Trim() : line, seconds);
        }

        // ---------- Phases and shield tasks ----------

        private void OnPhaseStarted(int phase)
        {
            if (phase - 1 < PhaseLines.Length && PhaseLines[phase - 1].Length > 0) Say(PhaseLines[phase - 1], 3.5f);
            GameplayOverlay.Instance.SetQuest("Safe Keeping", $"Phase {phase} of 3: wreck Cavendish's mech. The glowing Reactor Core on its chest takes extra damage.\n" +
                $"{SignalLost.Core.KeyBindings.Hint("call_crew")} Call Eugene's crew.");
        }

        private void OnShieldRaised(int phase)
        {
            Say(ShieldLines[Mathf.Clamp(phase - 1, 0, ShieldLines.Length - 1)], 3.5f);
            EndTasks();
            if (phase == 1)
            {
                // The bank at the mech's feet, on the side facing the arena.
                Vector3 toArena = transform.position - mech.transform.position;
                toArena.y = 0f;
                Vector3 front = toArena.sqrMagnitude > 1f ? toArena.normalized : mech.transform.forward;
                Vector3 want = mech.transform.position + front * 9f;
                Vector3 at = SpawnSafety.TryPlace(want, 4f, out Vector3 safe) ? safe : want;
                Motes = MoteTask.Begin(player != null ? player.transform : null, at);
            }
            else
            {
                float radius = arena != null ? arena.Radius - 6f : 34f;
                Beam = BeamTask.Begin(transform.position, radius, mech.transform.position, () => mech.transform.position + Vector3.up * 7f);
            }
            wipeAt = Time.time + wipeSeconds;
            repairRobots.Clear();
            SendRobots(phase == 1 ? FinaleRobots.FirstShield : FinaleRobots.SecondShield);
            // A couple of carriers straight away, so the task can start at once.
            for (int i = 0; i < 2; i++) SpawnAdd(true);
            UpdateTaskText();
            ShowShieldBriefings(phase);
            TryEndRepair();
        }

        /// <summary>
        /// How a shield works, the first time each comes up this run (Adam, 12-06): the robots, then the task. The drone
        /// view behind each one looks at what it's about: the kneeling mech, the bank, the arena's mirrors. Public for
        /// the developer menu, which shows them again once a jump to a shield has fast-forwarded past its rising.
        /// </summary>
        public void ShowShieldBriefings(int phase)
        {
            Vector3 MechChest() => mech != null ? mech.transform.position + Vector3.up * 6f : transform.position;
            MechanicBriefing.ShowOnce(BossBriefings.RobotsKey, () => Focused(BossBriefings.Robots(wipeSeconds), MechChest));
            if (phase == 1)
            {
                Vector3 bank = Motes != null ? Motes.transform.position + Vector3.up : MechChest();
                MechanicBriefing.ShowOnce(BossBriefings.MotesKey, () => Focused(BossBriefings.Motes(), () => bank));
            }
            else MechanicBriefing.ShowOnce(BossBriefings.MirrorsKey, () => Focused(BossBriefings.Mirrors(), () => transform.position + Vector3.up * 3f));
        }

        /// <summary>
        /// Testing tool (the developer menu's fast-forward, docs/dev-menu.md): the current shield's repair as if played:
        /// its two robots beaten, its task done, and the shield broken, so the next phase starts the usual way.
        /// </summary>
        public void FinishRepairForTests()
        {
            if (!mech.Shielded) return;
            foreach (FinaleRobots.Robot robot in repairRobots)
                if (robot.Alive) robot.Health.TakeUnblockableDamage(robot.Health.Max * 10f, player != null ? player.gameObject : null);
            Say("Cavendish: No, no, NO! My repairs!", 2.5f);
            EndTasks();
            mech.BreakShield();
        }

        private static MechanicBriefing.Content Focused(MechanicBriefing.Content content, System.Func<Vector3> focus)
        {
            content.Focus = focus;
            return content;
        }

        // The repair is over once both robots are beaten and the task is done.
        private void TryEndRepair()
        {
            if (!mech.Shielded || !TaskDone || RobotsLeft > 0) return;
            Say("Cavendish: No, no, NO! My repairs!", 2.5f);
            EndTasks();
            mech.BreakShield();
        }

        private void EndTasks()
        {
            if (Motes != null) Destroy(Motes.gameObject);
            if (Beam != null) Destroy(Beam.gameObject);
            Motes = null;
            Beam = null;
            wipeAt = -1f;
            Lightbearer.Clear();
        }

        // Out of time: the reactor overloads and wipes the player; the phase restarts through the retry.
        private void Overload()
        {
            wipeAt = -1f;
            Vector3 reactor = mech.Rig.Reactor.position;
            ParticleBurst.Explosion(reactor, 8f);
            ParticleBurst.Spawn(ParticleBurst.Kind.Sparks, reactor, Vector3.up, 200, 0.3f, 30f);
            CameraShake.Add(1f);
            SignalLost.Audio.Sfx.PlayAt("car_explode", reactor, 1f, 0.5f, 300f);
            SignalLost.Audio.Sfx.PlayAt("laser_blast", reactor, 1f, 0.4f, 300f);
            MiniBossHud.Message("REACTOR OVERLOAD!", new Color(1f, 0.35f, 0.2f), 4f, "Finish the task and beat the robots before the timer runs out.");
            Say("Cavendish: Too slow, mechanic! Reactor at FULL!", 3f);
            player.Health.TakeUnblockableDamage(player.Health.Max * 50f, mech.gameObject);
        }

        private bool FromMech(GameObject source) => source != null && mech != null && source.transform.IsChildOf(mech.transform);

        private bool FromRobot(GameObject source)
        {
            if (source == null) return false;
            foreach (FinaleRobots.Robot robot in robots)
                if (robot.Go != null && source.transform.IsChildOf(robot.Go.transform)) return true;
            return false;
        }

        // Three robot mini-bosses, spread round the arena on the far side from the player.
        private void SendRobots(FinaleRobots.Kind[] kinds)
        {
            Vector3 centre = transform.position;
            Vector3 fromPlayer = player != null ? centre - player.transform.position : Vector3.forward;
            fromPlayer.y = 0f;
            float baseAngle = Mathf.Atan2(fromPlayer.z, fromPlayer.x);
            for (int i = 0; i < kinds.Length; i++)
            {
                float a = baseAngle + (i - 1) * 1.1f;
                Vector3 desired = centre + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * 20f;
                Vector3 point = SpawnSafety.TryPlace(desired, 8f, out Vector3 safe, 24) ? safe : desired;
                Vector3 face = player != null ? player.transform.position - point : -fromPlayer;
                face.y = 0f;
                FinaleRobots.Robot robot = FinaleRobots.Spawn(kinds[i], robotSources, point, Quaternion.LookRotation(face.sqrMagnitude > 0.01f ? face : Vector3.forward), robotHealth);
                if (robot == null) continue;
                robots.Add(robot);
                repairRobots.Add(robot);
                if (robot.Health != null) robot.Health.Died += _ =>
                {
                    UpdateTaskText();
                    TryEndRepair();
                };
                ParticleBurst.Spawn(ParticleBurst.Kind.Sparks, point + Vector3.up, Vector3.up, 80, 0.2f, 10f);
                ParticleBurst.Spawn(ParticleBurst.Kind.Smoke, point, Vector3.up, 40, 2f, 3f);
                SignalLost.Audio.Sfx.PlayAt("warp_in", point + Vector3.up, 1f, 0.7f, 80f); // a robot boss arrives: a bigger, deeper warp
            }
        }

        private void UpdateTaskText()
        {
            string names = string.Join(" and ", repairRobots.ConvertAll(r => r.Name));
            string robotsPart = $"Beat {names} ({RobotsTotal - RobotsLeft} / {RobotsTotal})";
            string task = Motes != null
                ? $"and dunk {MoteTask.Needed} motes at the bank at its feet: Charged (gold) robots drop them, and carried motes fade, one every {MoteTask.DecaySeconds:0} s"
                : $"and carry the sun lens's beam into the shield: destroy a Prism-Bot (violet) to become a Lightbearer for {Lightbearer.Seconds:0} s, then turn the three mirror pylons ({SignalLost.Core.KeyBindings.Hint("interact")})";
            GameplayOverlay.Instance.SetQuest("Repairs!", $"Cavendish is repairing his mech and can't be hurt. {robotsPart}, {task}, before the reactor overloads.");
        }

        // Robot creatures all fight long: the gap between spawns shrinks and the cap on how many are alive grows with
        // the minutes fought and the phase, and both jump while the shield is up.
        private IEnumerator Horde()
        {
            while (Current == State.Fighting)
            {
                float minutes = FightTime / 60f;
                int phase = mech.Phase;
                bool shielded = mech.Shielded;
                float gap = Mathf.Max(hordeFastest, hordeInterval - minutes * 0.5f - (phase - 1) - (shielded ? 1f : 0f));
                int batch = Mathf.Clamp(1 + Mathf.FloorToInt(minutes / 2f) + (shielded ? 1 : 0), 1, 4);
                for (int i = 0; i < batch && Adds.Count < HordeCap; i++) SpawnAdd(false);
                yield return new WaitForSeconds(gap);
            }
        }

        private void SpawnAdd(bool carrier)
        {
            if (addPrefabs.Length == 0 || player == null) return;
            // While a shield task runs, some of the horde carry its motes or prisms.
            TaskCarrier.Kind? carries = null;
            if (Motes != null || Beam != null)
            {
                TaskCarrier.Kind kind = Motes != null ? TaskCarrier.Kind.Charged : TaskCarrier.Kind.Prism;
                int alive = LiveCarriers(kind);
                if (alive < maxCarriers && (carrier || alive == 0 || Random.value < (kind == TaskCarrier.Kind.Charged ? 0.45f : 0.3f))) carries = kind;
            }
            GameObject prefab = carries != null ? PickFodder() : PickAdd();
            if (prefab == null) return;
            Vector3 centre = transform.position;
            Vector3 fromCentre = player.transform.position - centre;
            fromCentre.y = 0f;
            float angle = Mathf.Atan2(fromCentre.z, fromCentre.x) + Random.Range(-1.2f, 1.2f);
            // Close enough that they're on you in seconds: the horde is there to be brawled through for rage (11-10).
            Vector3 desired = centre + new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * Random.Range(12f, 22f);
            if (!SpawnSafety.TryPlace(desired, 6f, out Vector3 point)) return;
            Vector3 face = player.transform.position - point;
            face.y = 0f;
            GameObject spawned = Instantiate(prefab, point, Quaternion.LookRotation(face.sqrMagnitude > 0.01f ? face : Vector3.forward));
            spawned.name = "Robo " + prefab.name;
            spawned.AddComponent<Robotify>().addParts = spawned.GetComponentInChildren<Renderer>() != null;
            if (carries != null) TaskCarrier.Make(spawned, carries.Value);
            if (arena != null)
                foreach (ITerritorial enemy in spawned.GetComponentsInChildren<ITerritorial>()) enemy.Territory.Zone = arena;
            ParticleBurst.Spawn(ParticleBurst.Kind.Sand, point, Vector3.up, 30, 0.6f, 5f);
            SignalLost.Audio.Sfx.PlayAt("warp_in", point + Vector3.up, 0.6f, UnityEngine.Random.Range(0.95f, 1.1f), 40f);
            Adds.Add(new Add { Go = spawned, Health = spawned.GetComponent<Health>() });
        }

        // Mostly brawlable fodder to build rage on (Adam, 12-05: more fodder, fewer face-latchers). Spark Ticks only now
        // and then, and never more than a couple at once.
        private GameObject PickAdd()
        {
            var ticks = new List<GameObject>();
            var fodder = new List<GameObject>();
            foreach (GameObject prefab in addPrefabs)
                if (prefab != null) (IsTick(prefab) ? ticks : fodder).Add(prefab);
            int liveTicks = 0;
            foreach (Add add in Adds)
                if (add.Go != null && IsTick(add.Go)) liveTicks++;
            bool tick = ticks.Count > 0 && liveTicks < maxTicks && (fodder.Count == 0 || Random.value < tickShare);
            List<GameObject> from = tick ? ticks : fodder;
            return from.Count > 0 ? from[Random.Range(0, from.Count)] : null;
        }

        private static bool IsTick(GameObject go) => go.GetComponentInChildren<SparkTick>(true) != null;

        // Carriers are always brawlable fodder, never Spark Ticks.
        private GameObject PickFodder()
        {
            var fodder = new List<GameObject>();
            foreach (GameObject prefab in addPrefabs)
                if (prefab != null && !IsTick(prefab)) fodder.Add(prefab);
            return fodder.Count > 0 ? fodder[Random.Range(0, fodder.Count)] : PickAdd();
        }

        private static int LiveCarriers(TaskCarrier.Kind kind)
        {
            int count = 0;
            foreach (Add add in Adds)
                if (add.Go != null && add.Health != null && !add.Health.IsDead && add.Go.TryGetComponent(out TaskCarrier c) && c.What == kind) count++;
            return count;
        }

        /// <summary>How many Spark Ticks are in the arena now (for tests).</summary>
        public static int LiveTicks()
        {
            int count = 0;
            foreach (Add add in Adds)
                if (add.Go != null && add.Health != null && !add.Health.IsDead && IsTick(add.Go)) count++;
            return count;
        }

        // ---------- The last stand beam (phase 3) ----------

        /// <summary>Seconds of real time the slow-motion zoom-out lasts when the last stand beam starts charging.</summary>
        public const float LastStandZoomSeconds = 3f;
        /// <summary>The game's speed during that zoom-out.</summary>
        public const float LastStandSlow = 0.1f;
        /// <summary>True while the last stand beam's slow-motion zoom-out is showing.</summary>
        public bool LastStandZoom { get; private set; }

        private void OnLastStand(Vector3 origin, float radius, float seconds)
        {
            Say("Cavendish: If I can't leave this rock, NEITHER CAN YOU! Everything into the reactor!", 4f);
            StartCoroutine(LastStandZoomOut(origin, radius));
        }

        // Adam, 12-06: "a quick time 3rd person zoom out slow motion view telling the player what is about to happen":
        // the game drops to a tenth of its speed, the drone climbs high over the arena to show the whole red circle and
        // where the player stands in it, and the warning says to get out. The player can't be hurt meanwhile. Then full
        // speed, first person (once their feet are down), and a few seconds to run clear of the circle.
        private IEnumerator LastStandZoomOut(Vector3 origin, float radius)
        {
            if (player == null) yield break;
            LastStandZoom = true;
            // Behind the player, looking back across the circle at the mech, high enough to see the whole rim.
            Vector3 away = player.transform.position - origin;
            away.y = 0f;
            away = away.sqrMagnitude > 1f ? away.normalized : Vector3.forward;
            Vector3 middle = origin + away * radius * 0.3f;
            DroneCam drone = DroneCam.For(player);
            drone.Take(this, new DroneCam.Shot
            {
                Focus = () => Vector3.Lerp(middle, player.transform.position, 0.3f),
                Position = () => origin + away * radius * 1.55f + Vector3.up * radius * 1.25f,
                FieldOfView = 60f,
                Follow = 2.2f,
            });
            player.Health.Guard(this);
            float normalFixed = Time.fixedDeltaTime;
            MiniBossHud.Message("LAST STAND BEAM!", new Color(1f, 0.25f, 0.2f), LastStandZoomSeconds * LastStandSlow + 3f,
                "Run! Get out of the red circle before it fires!");
            for (float t = 0f; t < LastStandZoomSeconds; )
            {
                // (The pause menu sets the speed to 0; the clock waits for it.)
                if (Time.timeScale > 0f)
                {
                    Time.timeScale = LastStandSlow;
                    Time.fixedDeltaTime = normalFixed * LastStandSlow;
                    t += Time.unscaledDeltaTime;
                }
                yield return null;
            }
            if (Time.timeScale > 0f) Time.timeScale = 1f;
            Time.fixedDeltaTime = normalFixed;
            player.Health.Unguard(this);
            drone.ReleaseWhenGrounded(this);
            LastStandZoom = false;
        }

        // ---------- Retries ----------

        private int retryPhase;

        private void OnPlayerDied(Health _)
        {
            if (Current != State.Fighting) return;
            retryPhase = mech.Phase;
        }

        private void OnPlayerRespawned()
        {
            if (Current != State.Fighting) return;
            Retries++;
            if (adds != null) StopCoroutine(adds);
            foreach (Add add in Adds)
                if (add.Go != null) Destroy(add.Go);
            Adds.Clear();
            Crew.ResetCall();
            foreach (FinaleRobots.Robot robot in robots)
                if (robot.Go != null) Destroy(robot.Go);
            robots.Clear();
            repairRobots.Clear();
            EndTasks();
            mech.ResetToPhase(retryPhase);
            Say(RetryLines[retryLine++ % RetryLines.Length], 3f);
            GameplayOverlay.Instance.SetQuest("Safe Keeping", $"Back to phase {retryPhase}. Catch your breath; the fight resumes in a moment.");
            StartCoroutine(ResumeSoon());
        }

        private IEnumerator ResumeSoon()
        {
            yield return new WaitForSeconds(3f);
            mech.Resume();
            fightStart = Time.time; // the horde builds up again from the retry
            adds = StartCoroutine(Horde());
        }

        // ---------- The end ----------

        private void OnBeaten()
        {
            Current = State.Won;
            if (adds != null) StopCoroutine(adds);
            // With their maker down, his robots power off.
            foreach (Add add in Adds)
                if (add.Health != null && !add.Health.IsDead) add.Health.TakeDamage(add.Health.Max * 10f, gameObject);
            foreach (FinaleRobots.Robot robot in robots)
                if (robot.Alive) robot.Health.TakeDamage(robot.Health.Max * 10f, gameObject);
            Crew.Enabled = false;
            EndTasks();
            StageProgress.RecoverMainPart("Reactor Core");
            StageProgress.ClearStage(StageProgress.Finale, null);
            Say("Cavendish: No... my ship... my beautiful ship...", 4f);
            GameplayOverlay.Instance.SetQuest("Safe Keeping", "Cavendish's mech is down!", true);
            MiniBossHud.Message("THE SAFEKEEPER IS DOWN!", new Color(1f, 0.85f, 0.35f), 5f);
            // The ending (12-06): the fall, Cavendish's fate, the rebuild, goodbyes and the flight to the space casino.
            Ending = FinaleEnding.Begin(this);
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(1f, 0.6f, 0.2f, 0.8f);
            Gizmos.DrawWireSphere(transform.position, triggerRadius);
        }
    }
}
