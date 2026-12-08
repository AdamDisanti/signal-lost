using System.Collections.Generic;

namespace SignalLost.Progression
{
    // Save and load (Christian, 10-27; 12-07: the hat and the once-per-run prompts too): the save-only part of
    // CampSave. The rest is in Progression/CampSave.cs.
    // Each save slot keeps its own copy of the camp; loading a slot puts that copy back.
    public static partial class CampSave
    {
        /// <summary>Copies the camp (placed trophies, the propeller hat, the once-per-run prompts) into a save.</summary>
        public static void Capture(SaveData save)
        {
            save.trophies.AddRange(Current.trophies);
            save.stands.AddRange(Current.stands);
            save.propellerHat = Current.propellerHat;
            save.hatOffered = Current.hatOffered;
            save.comboUsed = Current.comboUsed;
        }

        /// <summary>Loading a save slot: the camp shows exactly that slot's trophies, and the hat and prompts are as they were.</summary>
        public static void Restore(SaveData save)
        {
            data = new Data();
            if (save != null)
            {
                for (int i = 0; i < save.trophies.Count && i < save.stands.Count; i++)
                {
                    if (string.IsNullOrEmpty(save.trophies[i]) || data.trophies.Contains(save.trophies[i]) || data.stands.Contains(save.stands[i])) continue;
                    data.trophies.Add(save.trophies[i]);
                    data.stands.Add(save.stands[i]);
                }
                data.propellerHat = save.propellerHat;
                data.hatOffered = save.hatOffered;
                data.comboUsed = save.comboUsed;
            }
            Write();
            Changed?.Invoke();
        }
    }
}
