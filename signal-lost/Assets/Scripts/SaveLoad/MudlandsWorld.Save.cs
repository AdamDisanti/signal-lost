using UnityEngine;

namespace SignalLost.Mudlands
{
    // Save and load (12-07): the save-only parts of the Mudlands' quest pieces (the gongs, the lanterns, the boss
    // encounters). The rest of each is in Mudlands/Story and Mudlands/Bosses.

    public sealed partial class SpiritGong
    {
        /// <summary>Loading a save: already rung (no note, no ripple). Its guards were woken when it rang.</summary>
        public void RestoreRung()
        {
            if (Rung) return;
            Rung = true;
            rungAt = -100f;
            wobble = 0f;
            if (guards != null) guards.SetActive(true);
        }
    }

    public sealed partial class CursedLantern
    {
        /// <summary>Loading a save: the curse has already jumped up here (a hex lantern burning on its roof), quietly.</summary>
        public void RestoreRevealed()
        {
            if (Out) return;
            gameObject.SetActive(true);
            Beacon = true;
            if (released != null) released.SetActive(true);
        }
    }

    public sealed partial class MudBossEncounter
    {
        /// <summary>Loading a save from after this fight: the boss is beaten and gone.</summary>
        public void RestoreDefeated()
        {
            StopAllCoroutines();
            Current = State.Defeated;
            if (boss != null) boss.gameObject.SetActive(false);
            Signal(false);
        }
    }
}

namespace SignalLost.Enemies.Desert
{
    public abstract partial class DesertMiniBoss
    {
        /// <summary>The stolen ship part it carries (or null once dropped): save and load rebuilds the camp's pile from it.</summary>
        public Transform CarriedPart => shipPart;
    }
}

namespace SignalLost.Mudlands
{
    public sealed partial class CritterGroup
    {
        /// <summary>Whether it has been out (a hidden group that has sprung up), and which of its creatures are down, for a save.</summary>
        public bool WasShown => shown;

        /// <summary>The places in <see cref="Members"/> of the creatures already beaten.</summary>
        public System.Collections.Generic.IEnumerable<int> Downed()
        {
            for (int i = 0; i < members.Count; i++) if (members[i] == null || members[i].IsDead) yield return i;
        }

        /// <summary>
        /// Loading a save: a hidden group that had sprung up is out (quietly, where it stands), and the creatures already
        /// beaten are gone (a lantern's lamplighters, the moonshiners), so what they held together stays breakable.
        /// </summary>
        public void RestoreState(bool wasShown, System.Collections.Generic.IEnumerable<int> downed)
        {
            if (wasShown && !shown)
            {
                shown = true;
                held = false;
                foreach (MudCritter m in members) if (m != null) m.gameObject.SetActive(true);
            }
            foreach (int i in downed)
                if (i >= 0 && i < members.Count && members[i] != null) Destroy(members[i].gameObject);
        }
    }
}
