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

        public static readonly Trophy[] All =
        {
            new Trophy { Id = "chief_toad_crown", Name = "Chief Toad's Crown", Boss = "Chief Toad", Level = CampLevel.Tutorial },
            // The desert (11-08): the Chop Shop's three, then the Core Worm's.
            new Trophy { Id = "old_buzzard_feathers", Name = "Old Buzzard's Tail Feathers", Boss = "Old Buzzard", Level = CampLevel.Desert },
            new Trophy { Id = "burnout_thorns", Name = "Burnout's Thorn Crest", Boss = "Burnout", Level = CampLevel.Desert },
            new Trophy { Id = "sludge_stinger", Name = "Sludge's Stinger", Boss = "Sludge", Level = CampLevel.Desert },
            new Trophy { Id = "core_worm_fang", Name = "Core Worm Fang", Boss = "Core Worm", Level = CampLevel.Desert },
            new Trophy { Id = "clutch_aviators", Name = "Clutch's Aviators", Boss = "Clutch McCheddar", Level = CampLevel.Mudlands },
            // The Crystal Caves' three mini-bosses, then the Cave Axolotl's (11-20).
            new Trophy { Id = "beetles_elytra", Name = "The Beetles' Elytra", Boss = "The Beetles", Level = CampLevel.Caves },
            new Trophy { Id = "shard_mole_hide", Name = "Shard Mole Hide", Boss = "Shard Mole", Level = CampLevel.Caves },
            new Trophy { Id = "geode_bear_claw", Name = "Geode Bear Claw", Boss = "Geode Bear", Level = CampLevel.Caves },
            new Trophy { Id = "cave_axolotl_gill", Name = "Cave Axolotl Gill Frond", Boss = "Cave Axolotl", Level = CampLevel.Caves },
            // The Mudlands' three mini-bosses (12-06): four Mudlands trophies like every other island. These were
            // Eugene's upgrade key items; the Ids are kept (the bosses drop them by these names), and the upgrades made
            // from them now go on sale once each is on a stand (MudlandsStory).
            new Trophy { Id = "kart_wheel", Name = "Kart Kong's Wheel", Boss = "Kart Kong", Level = CampLevel.Mudlands },
            new Trophy { Id = "mudstone_bead", Name = "Silt's Mudstone Bead", Boss = "Silt the Mudbender", Level = CampLevel.Mudlands },
            new Trophy { Id = "witch_ember", Name = "Granny Drowse's Ember", Boss = "Granny Drowse", Level = CampLevel.Mudlands }
        };

        public static Trophy Find(string id)
        {
            foreach (Trophy trophy in All) if (trophy.Id == id) return trophy;
            return null;
        }

        public GameObject LoadModel() => Resources.Load<GameObject>("SignalLost/Trophies/" + Id);
    }

    /// <summary>The levels whose trophies share a stand set (the order they are earned in).</summary>
    public enum CampLevel { Tutorial, Desert, Caves, Mudlands }

    /// <summary>
    /// What the base camp remembers between play sessions: which trophy sits on which stand. The camp is the same in
    /// every level, so every level's camp shows them. Saved as a small JSON file in the player's data folder; New Game
    /// clears it. This is the first thing that is really saved; the rest of the game's save is still to come.
    /// </summary>
    public static class CampSave
    {
        [Serializable]
        private sealed class Data
        {
            public List<string> trophies = new List<string>();
            public List<int> stands = new List<int>();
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

        /// <summary>Which level's stand set a stand belongs to. Matches BaseCampBuilder.StandAngles: 1 tutorial, 4 desert, 4 caves, 4 Mudlands (9-12).</summary>
        public static CampLevel LevelOfStand(int stand) =>
            stand == 0 ? CampLevel.Tutorial : stand <= 4 ? CampLevel.Desert : stand <= 8 ? CampLevel.Caves : CampLevel.Mudlands;

        public static void Place(string trophyId, int stand)
        {
            if (IsPlaced(trophyId) || TrophyOn(stand) != null) return;
            Current.trophies.Add(trophyId);
            Current.stands.Add(stand);
            Write();
            Changed?.Invoke();
        }

        /// <summary>New Game: forget every placed trophy.</summary>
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
