using System.Collections.Generic;

namespace SignalLost.UI
{
    // Save and load (12-07): the save-only part of MechanicBriefing. The rest is in UI/MechanicBriefing.cs.
    public sealed partial class MechanicBriefing
    {
        /// <summary>The "how it works" pop-ups already shown this run, into a save.</summary>
        public static void CaptureSeen(List<string> into) => into.AddRange(seen);

        /// <summary>Loading a save (or New Game, with null): exactly these count as already shown.</summary>
        public static void RestoreSeen(IEnumerable<string> keys)
        {
            seen.Clear();
            if (keys != null) foreach (string key in keys) if (!string.IsNullOrEmpty(key)) seen.Add(key);
        }
    }
}
