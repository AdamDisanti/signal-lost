using System;
using System.Collections;
using SignalLost.Enemies.Caves;
using SignalLost.Enemies.Desert;
using SignalLost.Progression;
using SignalLost.SaveLoad;
using UnityEngine;

namespace SignalLost.Story
{
    // Save and load for the Crystal Caves (12-07). This is the save-only part of CavesStory; the story itself is in
    // Story/CavesStory.cs, which only calls AttachSave() at the end of Start.
    //
    // A save keeps the step, the job, the parts handed to Cavendish and the loot jobs' progress. The forge, the cracked
    // stones and every task done are kept by SaveLevel (WorldSave); a boss band partly beaten (the Beetles) comes back
    // with only the members still standing.
    public sealed partial class CavesStory : ISaveableLevel
    {
        public string Place => "Crystal Caves";

        private void AttachSave()
        {
            StageChanged -= AutosaveOnStage;
            StageChanged += AutosaveOnStage;
            SaveLevel.Attach(this);
        }

        private void AutosaveOnStage(Stage next) => GetComponent<SaveLevel>()?.Milestone();

        public bool CanSaveStep(out string reason)
        {
            reason = null;
            if (stage == Stage.FinaleFight || (lair != null && lair.InCutsceneOrFight))
                reason = "You can't save with enemies nearby. Get clear of the fight first.";
            return reason == null;
        }

        public void Capture(SaveData data)
        {
            data.stage = stage.ToString();
            data.label = Label(stage);
            data.Set("job", job);
            data.Set("handedIn", partsHandedIn);
            if (stage >= Stage.FinaleLoot) data.SetFlag("moduleTaken", moduleTaken);
            if (stage == Stage.Knuckles || stage == Stage.KnuckleReport) data.SetFlag("postsArmed", postsArmed || stage == Stage.KnuckleReport);
            bool onJob = stage == Stage.Tasks || stage == Stage.Hunt || stage == Stage.Fight || stage == Stage.Loot || stage == Stage.Report;
            if (!onJob) return;
            data.Set("partsAtStart", partsAtStart);
            data.SetFlag("trophyPlaced", trophyPlaced);
            data.SetFlag("partRecovered", partRecovered);
            // The members of the job's boss band already beaten (the Beetles are four), while it's out.
            if ((stage == Stage.Hunt || stage == Stage.Fight) && CurrentJob != null)
                for (int i = 0; i < CurrentJob.bosses.Length; i++)
                    if (CurrentJob.bosses[i] == null || CurrentJob.bosses[i].IsDead) data.downed.Add(i.ToString());
        }

        private string Label(Stage at)
        {
            switch (at)
            {
                case Stage.Welcome: return StoryTitle;
                case Stage.Knuckles:
                case Stage.KnuckleReport: return KnuckleTitle;
                case Stage.Finale:
                case Stage.FinaleFight:
                case Stage.FinaleLoot: return FinaleTitle;
                case Stage.Homecoming:
                case Stage.Done: return HomeTitle;
                default: return CurrentJob != null ? CurrentJob.title : StoryTitle;
            }
        }

        public IEnumerator Restore(SaveData save)
        {
            if (!Enum.TryParse(save.stage, out Stage saved)) saved = Stage.Welcome;
            // A fight can't be saved: one that was on when an autosave was due waits for it to end, so these only come
            // from older saves. Pick them up before the fight.
            if (saved == Stage.Fight) saved = Stage.Hunt;
            if (saved == Stage.FinaleFight) saved = Stage.Finale;
            if (saved == Stage.Welcome) yield break; // Start has set it up already

            if (scanner != null) scanner.Silenced = false;
            job = Mathf.Clamp(save.GetInt("job"), 0, Mathf.Max(0, jobs.Length - 1));
            partsHandedIn = save.GetInt("handedIn");

            switch (saved)
            {
                case Stage.Knuckles:
                case Stage.KnuckleReport:
                    BeginKnuckles();
                    if (forge != null && forge.IsDone)
                    {
                        // Cavendish already told (12-07): the crystals can be punched; else he's still to be told.
                        if (save.HasFlag("postsArmed") || saved == Stage.KnuckleReport) ArmPosts();
                        else UpdatePosts();
                    }
                    break;

                case Stage.Tasks:
                case Stage.Hunt:
                case Stage.Loot:
                case Stage.Report:
                {
                    BeginJob(job); // arms the job's tasks; the ones already done stay done
                    partsAtStart = save.GetInt("partsAtStart", partsAtStart);
                    Job current = jobs[job];
                    if (saved == Stage.Tasks) { UpdateTasks(); break; }
                    if (saved == Stage.Hunt)
                    {
                        // The band is out, minus the members already beaten.
                        if (current.group != null) current.group.SetActive(true);
                        yield return null;
                        for (int i = 0; i < current.bosses.Length; i++)
                            if (current.bosses[i] != null && save.downed.Contains(i.ToString())) Destroy(current.bosses[i].gameObject);
                        yield return null;
                        EnterHunt(false);
                        break;
                    }
                    // Beaten: the loot. A part never picked up is in the pockets (it can't be dropped again).
                    if (!save.HasFlag("partRecovered") && !PartRecovered) ShipPartDrop.RecordRecovered(current.partName, ShardMole.Stage);
                    SetStage(Stage.Loot);
                    trophyPlaced = save.HasFlag("trophyPlaced") || CampSave.IsPlaced(current.trophyId);
                    partRecovered = PartRecovered;
                    UpdateLoot(); // both done: on to the report
                    break;
                }

                case Stage.Finale:
                    EnterFinale();
                    break;

                case Stage.FinaleLoot:
                case Stage.Homecoming:
                case Stage.Done:
                    if (lair != null) lair.RestoreCleared();
                    Signal(cavendish, false);
                    if (chamberSignal != null) chamberSignal.enabled = false;
                    SetStage(Stage.FinaleLoot);
                    if (!StageProgress.HasMainPart(CaveAxolotl.MainPart))
                        EngineCorePickup.RecoverQuietly(CaveAxolotl.MainPart, CaveAxolotl.Stage, StageProgress.Mudlands);
                    moduleTaken = true;
                    if (saved == Stage.Done) { EnterDone(); break; }
                    UpdateFinaleLoot(); // the gill carried or home: on to the homecoming
                    break;
            }
        }
    }
}
