using UnityEngine;

namespace SignalLost.Enemies.Caves
{
    // Save and load (12-07): the save-only part of AxolotlLair. The rest is in Enemies/Caves/AxolotlLair.cs.
    public sealed partial class AxolotlLair
    {
        /// <summary>Loading a save from after the fight: the Axolotl is beaten and gone, the chamber quiet for good.</summary>
        public void RestoreCleared()
        {
            StopAllCoroutines();
            stage = Stage.Cleared;
            if (axolotl != null) Destroy(axolotl.gameObject);
            foreach (CrystalChameleon chameleon in chamberChameleons) if (chameleon != null) Destroy(chameleon.gameObject);
        }
    }
}
