using System.Collections;
using SignalLost.Progression;

namespace SignalLost.Finale
{
    // Save and load for the Wasteland (12-07). This is the save-only part of FinaleEncounter; the fight is in
    // Finale/FinaleEncounter.cs, which only calls SaveLevel.Attach at the end of Start.
    //
    // The Wasteland is the final fight. It saves on the way to it (where you stood, the pockets, everything carried),
    // not during it: the fight keeps its own phase checkpoints for a knock-out, and the ending plays straight through to
    // the credits.
    public sealed partial class FinaleEncounter : ISaveableLevel
    {
        public string Place => "The Wasteland";

        public bool CanSaveStep(out string reason)
        {
            reason = Current == State.Waiting ? null
                : Current == State.Won ? "The story's ending can't be saved. Enjoy it!"
                : "You can't save during the final fight.";
            return reason == null;
        }

        public void Capture(SaveData data)
        {
            data.stage = Current.ToString();
            data.label = "Safe Keeping";
        }

        public IEnumerator Restore(SaveData data)
        {
            yield break; // the fight waits for the player, as on arrival
        }
    }
}
