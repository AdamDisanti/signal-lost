using SignalLost.Enemies.Desert;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SignalLost.Progression
{
    /// <summary>
    /// TESTING TOOL (Lawson, 11-08): jump to the next stage or the one before (12-06: from Settings &gt; Developer, no longer
    /// the arrow keys, so players can't set it off by accident; docs/dev-menu.md) in the order the islands are sailed (final order, Adam 12-05): Crash Meadow (the tutorial),
    /// the Crystal Caves, the Mudlands, the Desert Dunes, then the Wasteland (the finale, always last; Adam, 11-09). Arriving
    /// this way counts every stage before the one you land in as finished, the way playing it through would have left things:
    /// <list type="bullet">
    /// <item>the stage is cleared, unlocking the next (so its boat sails);</item>
    /// <item>its bosses' ship parts are recovered, and its main ship part (the desert's Engine Core);</item>
    /// <item>its bosses' trophies are on the camp's stands (the camp save remembers these, like real ones);</item>
    /// <item>the Gaussian Brass Knuckles tier each stage earns: I past the Crystal Caves, II past the Mudlands, III past the desert;</item>
    /// <item>past the Mudlands, the Learner's Permit counts as earned, so Drunk Driving works.</item>
    /// </list>
    /// The stage you land in starts fresh, with its own quests from the beginning. Going back to the tutorial has nothing
    /// before it to finish. Past the last stage (the ending isn't built) gives a message instead. The upgrades and
    /// pockets don't carry between scenes yet for anyone (the save system's job), so the tool doesn't add them either.
    /// </summary>
    public static class StageSkip
    {
        private sealed class StageInfo
        {
            public string Id, Scene, Name, Unlocks, MainPart;
            /// <summary>Other stage flags the stage's ending clears (the caves' dock waits for "CrystalCavesHome").</summary>
            public string[] AlsoClears = new string[0];
            /// <summary>Finishing it earns the Learner's Permit (the Mudlands).</summary>
            public bool Permit;
            /// <summary>The Gaussian Brass Knuckles tier finishing it earns (the caves' Knuckle Down quest I, Clutch II, Briarwing III).</summary>
            public int Knuckles;
            public (string part, string stage)[] Parts;
            public string[] Trophies;
            /// <summary>Stands to prefer for the trophies (save slots: the tutorial's is 0, the desert's 1-4, the caves' 5-8, the Mudlands' 9-12).</summary>
            public int[] Stands;
        }

        private static readonly StageInfo[] Stages =
        {
            new StageInfo
            {
                Id = StageProgress.Tutorial, Scene = Core.SceneNames.FirstLevel, Name = "Crash Meadow", Unlocks = StageProgress.CrystalCaves,
                Parts = new[] { ("Cooling system", StageProgress.Tutorial) },
                Trophies = new[] { "chief_toad_crown" }, Stands = new[] { 0 }
            },
            new StageInfo
            {
                Id = StageProgress.CrystalCaves, Scene = "CrystalCaves", Name = "the Crystal Caves", Unlocks = StageProgress.Mudlands, MainPart = "Flight Control Module",
                AlsoClears = new[] { "CrystalCavesHome" },
                Parts = new[] { ("Signal amplifier", StageProgress.CrystalCaves), ("Antenna array", StageProgress.CrystalCaves), ("Power cell", StageProgress.CrystalCaves) },
                Trophies = new[] { "beetles_elytra", "shard_mole_hide", "geode_bear_claw", "cave_axolotl_gill" }, Stands = new[] { 5, 6, 7, 8 }, Knuckles = 1
            },
            new StageInfo
            {
                Id = StageProgress.Mudlands, Scene = "Mudlands", Name = "the Mudlands", Unlocks = StageProgress.Desert, MainPart = "Landing Gear",
                Parts = new[] { ("Auxiliary Starter Motor", StageProgress.Mudlands), ("Gyro Stabilizer", StageProgress.Mudlands), ("Antigrav Coil", StageProgress.Mudlands) },
                Trophies = new[] { "kart_wheel", "mudstone_bead", "witch_ember", "clutch_aviators" }, Stands = new[] { 10, 11, 12, 9 }, Permit = true, Knuckles = 2
            },
            new StageInfo
            {
                Id = StageProgress.Desert, Scene = "DesertDunes", Name = "the Desert Dunes", Unlocks = StageProgress.Finale, MainPart = "Engine Core",
                Parts = new[] { ("Wing panels", StageProgress.Desert), ("Rocket thruster", StageProgress.Desert), ("Fuel tank", StageProgress.Desert) },
                Trophies = new[] { "old_buzzard_feathers", "burnout_thorns", "sludge_stinger", "core_worm_fang" }, Stands = new[] { 1, 2, 3, 4 }, Knuckles = 3
            },
            // The finale stays last (Adam, 11-09).
            new StageInfo
            {
                Id = StageProgress.Finale, Scene = "Wasteland", Name = "the Wasteland (finale)",
                Parts = new (string, string)[0], Trophies = new string[0], Stands = new int[0]
            },
        };

        /// <summary>How many stages there are (the Wasteland last).</summary>
        public static int StageCount => Stages.Length;
        /// <summary>The scene stage <paramref name="index"/> is played in.</summary>
        public static string SceneOf(int index) => Stages[index].Scene;
        /// <summary>The stage's name for messages ("the Crystal Caves").</summary>
        public static string NameOf(int index) => Stages[index].Name;

        /// <summary>
        /// The developer menu's jumps: forgets the whole run's progress (stages, parts, flags, the trophies on the camp's
        /// stands) and then counts every stage before <paramref name="target"/> as finished, so the state is what playing
        /// through to it would have left, whichever way the jump goes.
        /// </summary>
        public static void ResetTo(int target)
        {
            SignalLost.SaveLoad.SaveRuntime.ForgetCarried(); // save/load: the pockets don't come along on a jump (DevLoadout fills them)
            StageProgress.ResetAll();
            ShipPartDrop.ForgetAll();
            SignalLost.Mudlands.MudlandsProgress.RestoreFlags(null);
            CampSave.Clear();
            FinishUpTo(target);
        }

        private const string NotBuilt = "the ending";
        private static bool loading;

        /// <summary>The stage the open scene belongs to, or -1 (the menu, a test scene).</summary>
        public static int CurrentIndex
        {
            get
            {
                string scene = SceneManager.GetActiveScene().name;
                for (int i = 0; i < Stages.Length; i++) if (Stages[i].Scene == scene) return i;
                return -1;
            }
        }

        /// <summary>The stage order's index of <paramref name="scene"/>, or -1 (for <see cref="BossSkip"/>).</summary>
        public static int IndexOfScene(string scene)
        {
            for (int i = 0; i < Stages.Length; i++) if (Stages[i].Scene == scene) return i;
            return -1;
        }

        /// <summary>Goes to the next stage (+1) or the previous one (-1).</summary>
        public static void Go(int step)
        {
            if (loading) return;
            int current = CurrentIndex;
            if (current < 0)
            {
                MiniBossHud.Message("TESTING TOOL: stage skip only works in a stage scene (Crash Meadow, the Crystal Caves, the Mudlands, the Desert Dunes, the Wasteland).", new Color(1f, 0.85f, 0.3f), 3f);
                return;
            }
            int target = current + step;
            if (target < 0)
            {
                MiniBossHud.Message("TESTING TOOL: this is the first stage.", new Color(1f, 0.85f, 0.3f), 3f);
                return;
            }
            if (target >= Stages.Length)
            {
                FinishUpTo(Stages.Length); // the stage you're leaving counts as done all the same
                MiniBossHud.Message($"TESTING TOOL: {NotBuilt} isn't built yet. {Stages[current].Name} counts as finished.", new Color(1f, 0.85f, 0.3f), 4f);
                return;
            }
            FinishUpTo(target);
            if (!Application.CanStreamedLevelBeLoaded(Stages[target].Scene))
            {
                MiniBossHud.Message($"TESTING TOOL: {Stages[target].Scene} isn't in the build's scene list.", new Color(1f, 0.5f, 0.4f), 4f);
                return;
            }
            loading = true;
            arriving = target;
            Time.timeScale = 1f;
            SceneManager.sceneLoaded += Loaded;
            SceneManager.LoadScene(Stages[target].Scene);
        }

        private static int arriving;

        private static void Loaded(Scene scene, LoadSceneMode mode)
        {
            SceneManager.sceneLoaded -= Loaded;
            loading = false;
            MiniBossHud.Message(arriving == 0
                    ? $"TESTING TOOL: back to {Stages[0].Name}, from the start."
                    : $"TESTING TOOL: skipped to {Stages[arriving].Name}. Earlier stages count as finished.",
                new Color(1f, 0.85f, 0.3f), 4f);
        }

        /// <summary>Counts every stage before <paramref name="target"/> as finished (see the class summary).</summary>
        public static void FinishUpTo(int target)
        {
            for (int i = 0; i < target && i < Stages.Length; i++)
            {
                StageInfo stage = Stages[i];
                foreach ((string part, string partStage) in stage.Parts) ShipPartDrop.Record(part, partStage);
                if (!string.IsNullOrEmpty(stage.MainPart)) StageProgress.RecoverMainPart(stage.MainPart);
                StageProgress.ClearStage(stage.Id, stage.Unlocks);
                foreach (string also in stage.AlsoClears) StageProgress.ClearStage(also, null);
                if (stage.Permit) SignalLost.Mudlands.MudlandsProgress.Set(SignalLost.Mudlands.MudlandsProgress.PermitFlag);
                if (stage.Knuckles >= 1) SignalLost.Mudlands.MudlandsProgress.Set(SignalLost.Mudlands.MudlandsProgress.KnucklesFlag);
                if (stage.Knuckles >= 2) SignalLost.Mudlands.MudlandsProgress.Set(SignalLost.Mudlands.MudlandsProgress.KnucklesIIFlag);
                if (stage.Knuckles >= 3) SignalLost.Mudlands.MudlandsProgress.Set(SignalLost.Mudlands.MudlandsProgress.KnucklesIIIFlag);
                for (int t = 0; t < stage.Trophies.Length; t++) PlaceTrophy(stage.Trophies[t], t < stage.Stands.Length ? stage.Stands[t] : 0);
            }
        }

        // On its own stand if that's free, otherwise the first free one of the ten in the trophy's level.
        private static void PlaceTrophy(string id, int preferred)
        {
            if (CampSave.IsPlaced(id)) return;
            if (CampSave.TrophyOn(preferred) == null)
            {
                CampSave.Place(id, preferred);
                return;
            }
            for (int stand = 0; stand < 13; stand++) // every stand slot (BaseCampBuilder.StandAngles)
                if (CampSave.TrophyOn(stand) == null && CampSave.LevelOfStand(stand) == Trophy.Find(id)?.Level)
                {
                    CampSave.Place(id, stand);
                    return;
                }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => loading = false;
    }
}
