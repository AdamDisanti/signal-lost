using SignalLost.Progression;

namespace SignalLost.Enemies.Desert
{
    // Save and load (12-07): the save-only part of EngineCorePickup. The rest is in Enemies/Desert/Boss/EngineCorePickup.cs.
    public sealed partial class EngineCorePickup
    {
        /// <summary>
        /// Loading a save in which a main ship part was dropped but never picked up: it is recovered as if walked over
        /// (its stage cleared, the next one open, <see cref="Recovered"/> raised so the chamber and the story see it),
        /// without the fanfare. It can't be dropped again: its boss is gone.
        /// </summary>
        public static void RecoverQuietly(string partName, string clearsStage, string unlocksStage)
        {
            if (!StageProgress.HasMainPart(partName)) StageProgress.RecoverMainPart(partName);
            StageProgress.ClearStage(clearsStage, unlocksStage);
            Recovered?.Invoke(partName);
        }
    }
}
