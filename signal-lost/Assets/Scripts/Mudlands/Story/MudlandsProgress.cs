using System;
using System.Collections.Generic;
using UnityEngine;

namespace SignalLost.Mudlands
{
    /// <summary>
    /// The Mudlands' progress as a set of flags ("line1.permit", "kong.beaten"...), the shape the save branch's
    /// <c>SaveData.flags</c> stores, so a save hook only has to copy them (docs/mudlands.md, Saving). Session-only on
    /// main, like the rest of main's progress (StageProgress).
    /// </summary>
    public static class MudlandsProgress
    {
        /// <summary>The stage name ship parts are counted under.</summary>
        public const string Stage = "Mudlands";
        /// <summary>The stage's main ship part (from the stage boss).</summary>
        public const string MainPart = "Landing Gear";
        /// <summary>The stage the Mudlands' boat sails on to (final order 12-05: the Mudlands is the third stage, then the desert).</summary>
        public const string NextStage = SignalLost.Progression.StageProgress.Desert;
        /// <summary>
        /// Set once the Learner's Permit has been earned. The pockets don't carry between scenes yet (the save system's
        /// job), so this flag is what keeps Drunk Driving unlocked on every stage after the Mudlands in the same session.
        /// </summary>
        public const string PermitFlag = "permit";
        /// <summary>
        /// Set once the Gaussian Brass Knuckles are earned in the Crystal Caves (<see cref="SignalLost.Melee.KnuckleUnlock"/>):
        /// keeps them on every later stage of the session, as <see cref="PermitFlag"/> does for the car.
        /// </summary>
        public const string KnucklesFlag = "knuckles";
        /// <summary>Knuckles II, earned by beating Clutch McCheddar in the Mudlands (Adam, 12-05).</summary>
        public const string KnucklesIIFlag = "knuckles2";
        /// <summary>Knuckles III, earned by beating Briarwing early in the Desert Dunes (Adam, 12-05).</summary>
        public const string KnucklesIIIFlag = "knuckles3";

        private static readonly HashSet<string> Flags = new HashSet<string>();

        public static event Action<string> FlagSet;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Flags.Clear();
            FlagSet = null;
        }

        public static bool Has(string flag) => Flags.Contains(flag);

        public static void Set(string flag)
        {
            if (Flags.Add(flag)) FlagSet?.Invoke(flag);
        }

        /// <summary>Every flag, for a save.</summary>
        public static List<string> CaptureFlags() => new List<string>(Flags);

        /// <summary>Puts saved flags back (call before the story starts).</summary>
        public static void RestoreFlags(IEnumerable<string> saved)
        {
            Flags.Clear();
            if (saved != null) foreach (string flag in saved) Flags.Add(flag);
        }
    }
}
