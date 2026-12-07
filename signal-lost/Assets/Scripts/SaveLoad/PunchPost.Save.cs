using UnityEngine;

namespace SignalLost.Story
{
    // Save and load (12-07): the save-only part of PunchPost. The rest is in Story/PunchPost.cs.
    public sealed partial class PunchPost
    {
        /// <summary>Loading a save: the stone is already punched away (no dust, no rumble, no <see cref="Broken"/> event).</summary>
        public void RestoreBroken()
        {
            if (health == null) health = GetComponent<SignalLost.Combat.Health>();
            if (IsBroken) return;
            health.RestoreDead();
            if (model != null) model.SetActive(false);
            foreach (Collider part in GetComponentsInChildren<Collider>()) part.enabled = false;
            Armed = armed; // signal off
        }
    }
}
