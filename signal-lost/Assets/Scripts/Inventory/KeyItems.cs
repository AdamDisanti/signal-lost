using System.Collections.Generic;

namespace SignalLost.Inventory
{
    /// <summary>
    /// Display names for key items (pockets ids such as "learners_permit"). Trophies have their own names
    /// (<see cref="SignalLost.Progression.Trophy"/>); anything unknown shows its id.
    /// </summary>
    public static class KeyItems
    {
        public const string LearnersPermit = "learners_permit";
        // 12-06: these three are Mudlands trophies now (Progression.Trophy, which also names them); the Ids stay.
        public const string KartWheel = "kart_wheel";
        public const string MudstoneBead = "mudstone_bead";
        public const string WitchEmber = "witch_ember";
        /// <summary>Desert, Act 2 (retired 12-05 with Marshal Mo and his boom; kept so old saves still read): the Pit Pass.</summary>
        public const string PitPass = "pit_pass";
        /// <summary>Desert, Act 2: Cindermaw's bounty tag, which Vrenn grudgingly hands over (after Cindermaw; 12-05 space rework).</summary>
        public const string TrackChampionCard = "track_champion_card";
        /// <summary>Desert, after Cindermaw: Vrenn signs his wrecked Skimmer over with its keycard; Eugene repairs it for this and scrap.</summary>
        public const string KartTitle = "kart_title";
        public const string GaussKnuckles = "gauss_knuckles";
        public const string ToadGland = "toad_gland"; // the Chief Toad's drop: unlocks the Croak Pulse

        private static readonly Dictionary<string, string> Names = new Dictionary<string, string>
        {
            [LearnersPermit] = "Learner's Permit",
            [PitPass] = "Pit Pass",
            [TrackChampionCard] = "Cindermaw's Bounty Tag",
            [KartTitle] = "Skimmer Keycard",
            [GaussKnuckles] = "Gaussian Brass Knuckles",
            [ToadGland] = "Toad Gland"
        };

        public static string Name(string id)
        {
            if (id == null) return "";
            if (Names.TryGetValue(id, out string name)) return name;
            return SignalLost.Progression.Trophy.Find(id)?.Name ?? id;
        }
    }
}
