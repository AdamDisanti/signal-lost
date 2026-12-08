using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace SignalLost.Progression
{
    /// <summary>
    /// A boss trophy (meeting notes 10-23): a recognisable piece of a beaten boss that the player carries home and
    /// sets on a stand at camp. The model is loaded from <c>Resources/SignalLost/Trophies/&lt;Id&gt;</c>.
    /// Append new bosses' trophies here; never reuse an Id (the save file stores them).
    /// </summary>
    public sealed class Trophy
    {
        public string Id, Name, Boss;
        /// <summary>The level whose stands take it (its own level's camp ring, and every later level's camp).</summary>
        public CampLevel Level;
        /// <summary>Where it was won, for the hover pop-up on a stand ("The Chief Toad, Crash Meadow's pond").</summary>
        public string From;
        /// <summary>The hover pop-up's remembrance line, in the game's voice.</summary>
        public string Line;

        // Names and Ids: the Ids never change (the save file stores them). The desert's three were won from the old Chop
        // Shop bosses; their fights were rebuilt as Briarwing, Cindermaw and Pitchclaw (desert-bosses.md), so the names
        // now say who drops them (12-06, with the hover pop-ups).
        public static readonly Trophy[] All =
        {
            new Trophy { Id = "chief_toad_crown", Name = "Chief Toad's Crown", Boss = "Chief Toad", Level = CampLevel.Tutorial,
                From = "the Chief Toad, Crash Meadow's pond",
                Line = "He ruled one pond and a few dozen frogs. Now you've got the crown and rule nothing at all. Classic coup." },
            // The desert (11-08): the three jobs' bosses, then the Core Worm's.
            new Trophy { Id = "old_buzzard_feathers", Name = "Briarwing's Tail Feathers", Boss = "Briarwing", Level = CampLevel.Desert,
                From = "Briarwing, the Thorn Wyvern of the Wreck Field",
                Line = "Thorns at one end, feathers at the other. You went home with the friendly end. Still laid the best eggs on the island." },
            new Trophy { Id = "burnout_thorns", Name = "Cindermaw's Thorn Crest", Boss = "Cindermaw", Level = CampLevel.Desert,
                From = "Cindermaw, the Ash Drake of the Mesa Pass",
                Line = "Still warm. Lost the race and the crest in one afternoon. Don't rest your drink on it; ask the last guy who did." },
            new Trophy { Id = "sludge_stinger", Name = "Pitchclaw's Stinger", Boss = "Pitchclaw", Level = CampLevel.Desert,
                From = "Pitchclaw, the Oilstone Scorpion of the Buried Hull",
                Line = "Drips oil if you so much as look at it. Fits right in with the rest of the ship." },
            new Trophy { Id = "core_worm_fang", Name = "Core Worm Fang", Boss = "Core Worm", Level = CampLevel.Desert,
                From = "the Core Worm, under the dunes",
                Line = "It ate half a desert to get that big, and it still couldn't swallow you. Must be the scotch. Nobody wants that aftertaste." },
            new Trophy { Id = "clutch_aviators", Name = "Clutch's Aviators", Boss = "Clutch McCheddar", Level = CampLevel.Mudlands,
                From = "Clutch McCheddar, the Mudlands roadhouse",
                Line = "Clutch never took them off. Not at night, not indoors, not in the bath. Especially not in the bath." },
            // The Crystal Caves' three mini-bosses, then the Cave Axolotl's (11-20).
            new Trophy { Id = "beetles_elytra", Name = "The Beetles' Elytra", Boss = "The Beetles", Level = CampLevel.Caves,
                From = "the Beetles, the Crystal Caves (job 1)",
                Line = "Three beetles, one shell left between them. They never did agree on who got the window seat." },
            new Trophy { Id = "shard_mole_hide", Name = "Shard Mole Hide", Boss = "Shard Mole", Level = CampLevel.Caves,
                From = "the Shard Mole, the Crystal Caves (job 2)",
                Line = "Spent its whole life digging. You'd think it would've seen you coming. You'd be wrong: moles." },
            new Trophy { Id = "geode_bear_claw", Name = "Geode Bear Claw", Boss = "Geode Bear", Level = CampLevel.Caves,
                From = "the Geode Bear, the Crystal Caves (job 3)",
                Line = "Rough on the outside, sparkly on the inside. The claw too. Mostly the claw." },
            new Trophy { Id = "cave_axolotl_gill", Name = "Cave Axolotl Gill Frond", Boss = "Cave Axolotl", Level = CampLevel.Caves,
                From = "the Cave Axolotl, the deep chamber",
                Line = "It smiled the whole fight. Still smiling, in a way. Keep it damp and don't make eye contact." },
            // The Mudlands' three mini-bosses (12-06): four Mudlands trophies like every other island. These were
            // Eugene's upgrade key items; the Ids are kept (the bosses drop them by these names), and the upgrades made
            // from them now go on sale once each is on a stand (MudlandsStory).
            new Trophy { Id = "kart_wheel", Name = "Kart Kong's Wheel", Boss = "Kart Kong", Level = CampLevel.Mudlands,
                From = "Kart Kong, the Banana Speedway",
                Line = "Off the go-kart he loved more than bananas. Nearly. He still honks the horn at night, just to feel something." },
            new Trophy { Id = "mudstone_bead", Name = "Silt's Mudstone Bead", Boss = "Silt the Mudbender", Level = CampLevel.Mudlands,
                From = "Silt the Mudbender, the Still Water Dojo",
                Line = "He said it listens to the earth. It mostly listens to Eugene asking if he can borrow it." },
            new Trophy { Id = "witch_ember", Name = "Granny Drowse's Ember", Boss = "Granny Drowse", Level = CampLevel.Mudlands,
                From = "Granny Drowse, Hag's Clearing",
                Line = "Still green, still warm, still cursed. Only a little. Don't toast marshmallows on it." },
            // The Wasteland (12-06): what Cavendish left behind, whichever way it went. Eugene hands it over after the
            // rebuild, for the stand the crabs add to the ending's camp.
            new Trophy { Id = "cavendish_white_flag", Name = "Cavendish's White Flag", Boss = "Cavendish", Level = CampLevel.Finale,
                From = "Cavendish (and his mech), the Wasteland",
                Line = "The only thing he ever truly surrendered. Smells of capybara, engine grease and betrayal. Hand wash only." }
        };

        public static Trophy Find(string id)
        {
            foreach (Trophy trophy in All) if (trophy.Id == id) return trophy;
            return null;
        }

        public GameObject LoadModel() => Resources.Load<GameObject>("SignalLost/Trophies/" + Id);
    }

    /// <summary>The levels whose trophies share a stand set (the order they are earned in).</summary>
    public enum CampLevel { Tutorial, Desert, Caves, Mudlands, Finale }

    /// <summary>
    /// What the base camp remembers between play sessions: which trophy sits on which stand. The camp is the same in
    /// every level, so every level's camp shows them. Saved as a small JSON file in the player's data folder; New Game
    /// clears it. This is the first thing that is really saved; the rest of the game's save is still to come.
    /// </summary>
    public static partial class CampSave
    {
        [Serializable]
        private sealed class Data
        {
            public List<string> trophies = new List<string>();
            public List<int> stands = new List<int>();
            /// <summary>Bought from Eugene: worn in place of the cap for the rest of the run (12-06).</summary>
            public bool propellerHat;
            /// <summary>Eugene has pointed the hat out in the desert's shop (once per run).</summary>
            public bool hatOffered;
            /// <summary>A boss combo has been started: its "ready" prompts stop (once per run, 12-06).</summary>
            public bool comboUsed;
        }

        private static Data data;

        /// <summary>Raised after a trophy is placed or the save is cleared.</summary>
        public static event Action Changed;

        public static string FilePath => Path.Combine(Application.persistentDataPath, "signal_lost_camp.json");

        private static Data Current
        {
            get
            {
                if (data != null) return data;
                data = new Data();
                try
                {
                    if (File.Exists(FilePath)) data = JsonUtility.FromJson<Data>(File.ReadAllText(FilePath)) ?? new Data();
                }
                catch (Exception exception)
                {
                    Debug.LogWarning("Could not read the camp save; starting fresh. " + exception.Message);
                }
                return data;
            }
        }

        /// <summary>The trophy on this stand, or null if it is empty.</summary>
        public static string TrophyOn(int stand)
        {
            int index = Current.stands.IndexOf(stand);
            return index >= 0 ? Current.trophies[index] : null;
        }

        public static bool IsPlaced(string trophyId) => Current.trophies.Contains(trophyId);

        /// <summary>
        /// Which level's stand set a stand belongs to. Matches BaseCampBuilder.StandAngles: 1 tutorial, 4 desert, 4 caves,
        /// 4 Mudlands (9-12, since 12-06). <see cref="FinaleStand"/> and up are the ending's (Cavendish's flag, on the
        /// stand added to the Wasteland's camp).
        /// </summary>
        public static CampLevel LevelOfStand(int stand) =>
            stand == 0 ? CampLevel.Tutorial : stand <= 4 ? CampLevel.Desert : stand <= 8 ? CampLevel.Caves : stand <= 12 ? CampLevel.Mudlands : CampLevel.Finale;

        /// <summary>The ending's stand (Cavendish's flag).</summary>
        public const int FinaleStand = 13; // was 10 until the Mudlands got four stands (12-06)

        /// <summary>The first empty stand in a level's set, or -1 if they are all taken.</summary>
        public static int FreeStand(CampLevel level)
        {
            for (int stand = 0; stand <= FinaleStand; stand++)
                if (LevelOfStand(stand) == level && TrophyOn(stand) == null) return stand;
            return -1;
        }

        public static void Place(string trophyId, int stand)
        {
            if (IsPlaced(trophyId) || TrophyOn(stand) != null) return;
            Current.trophies.Add(trophyId);
            Current.stands.Add(stand);
            Write();
            Changed?.Invoke();
        }

        /// <summary>
        /// Whether the player has the propeller hat. Always, since 12-07 (Lawson: "make the propeller hat always available
        /// from the start of the game instead of being a shop item"): it is no longer sold. The saved flag is kept so old
        /// saves still load.
        /// </summary>
        public static bool HasPropellerHat => true;

        /// <summary>Remembers that the propeller hat was bought (from the shop's purchase).</summary>
        public static void KeepPropellerHat()
        {
            if (Current.propellerHat) return;
            Current.propellerHat = true;
            Write();
            Changed?.Invoke();
        }

        public static bool HatOffered => Current.hatOffered;

        public static void MarkHatOffered()
        {
            if (Current.hatOffered) return;
            Current.hatOffered = true;
            Write();
        }

        /// <summary>Whether a boss combo has been started this run (its "ready" prompts stop after the first).</summary>
        public static bool ComboUsed => Current.comboUsed;

        public static void MarkComboUsed()
        {
            if (Current.comboUsed) return;
            Current.comboUsed = true;
            Write();
        }

        /// <summary>New Game: forget every placed trophy, the propeller hat and the once-per-run prompts.</summary>
        public static void Clear()
        {
            data = new Data();
            try { if (File.Exists(FilePath)) File.Delete(FilePath); }
            catch (Exception exception) { Debug.LogWarning("Could not clear the camp save. " + exception.Message); }
            Changed?.Invoke();
        }

        private static void Write()
        {
            try { File.WriteAllText(FilePath, JsonUtility.ToJson(Current, true)); }
            catch (Exception exception) { Debug.LogWarning("Could not write the camp save. " + exception.Message); }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            data = null;
            Changed = null;
        }
    }
}
