using SignalLost.Effects;
using UnityEngine;

namespace SignalLost.Story
{
    // Save and load (12-07): the save-only part of QuestTask. The rest is in Story/QuestTask.cs.
    public sealed partial class QuestTask
    {
        /// <summary>
        /// Loading a save: the task is already done, as Complete leaves it (its fires out, what it hides hidden, what it
        /// shows shown), but quietly: no dust puff and no <see cref="Done"/> event (the story counts it itself).
        /// </summary>
        public void RestoreDone()
        {
            if (IsDone) return;
            IsDone = true;
            foreach (FireEffect fire in GetComponentsInChildren<FireEffect>(true)) fire.Extinguish();
            foreach (ParticleSystem system in GetComponentsInChildren<ParticleSystem>(true))
                if (system.GetComponentInParent<FireEffect>() == null) system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            foreach (Light light in GetComponentsInChildren<Light>(true)) if (light.GetComponentInParent<FireEffect>() == null) light.enabled = false;
            foreach (GameObject item in hideWhenDone) if (item != null) item.SetActive(false);
            foreach (GameObject item in showWhenDone) if (item != null) item.SetActive(true);
            Refresh();
        }
    }
}
