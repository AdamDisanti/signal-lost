using UnityEngine;

namespace SignalLost.Story
{
    // Save and load (12-07): the save-only parts of the desert's Act 2 pieces (Vrenn's Skimmer and the pest count).
    // The rest of each is in Story/Desert.

    public sealed partial class PitCrewTryout
    {
        /// <summary>
        /// Loading a save from after the repair passed: every part found, fitted and bolted down, quietly (no
        /// <see cref="Finished"/> event, no clock).
        /// </summary>
        public void RestoreBuilt()
        {
            Ready = false;
            Salvaging = false;
            foreach (KartPart p in parts) if (p != null && !p.Collected) { p.MarkCollected(); SignalOn(p, false); }
            foreach (Socket s in sockets)
            {
                if (s == null || s.part != null) continue;
                foreach (KartPart p in parts)
                    if (p != null && !p.Fitted && p.PartKind == s.kind) { Fit(p, s); break; }
            }
            foreach (Socket s in sockets)
                if (s?.part != null && s.part.IsWheel)
                    for (int i = 0; i < NutsPerWheel; i++) SetNut(s.part, i, true);
        }

        /// <summary>Loading a save from the salvage: these parts (by their place in <see cref="Parts"/>) are already on the tarp.</summary>
        public void RestoreCollected(System.Collections.Generic.IEnumerable<int> found)
        {
            foreach (int index in found)
                if (index >= 0 && index < parts.Length && parts[index] != null && !parts[index].Collected)
                {
                    parts[index].MarkCollected();
                    SignalOn(parts[index], false);
                }
        }
    }

    public sealed partial class TrackWaves
    {
        /// <summary>Loading a save after the count was called off: it picks up from this many pests.</summary>
        public void RestoreKills(int kills)
        {
            if (Running || Finished) return;
            Kills = Mathf.Clamp(kills, 0, Mathf.Max(0, killTarget - 1));
        }
    }
}

namespace SignalLost.Enemies.Desert
{
    public sealed partial class DesertStageExit
    {
        /// <summary>Loading a save from after the Core Worm: beaten, its core taken, the way out quiet.</summary>
        public void RestoreCleared()
        {
            StopAllCoroutines();
            stage = Stage.Cleared;
            if (worm != null) worm.gameObject.SetActive(false);
        }
    }
}
