using System;
using System.Collections;
using SignalLost.Enemies.Desert;
using SignalLost.Progression;
using SignalLost.SaveLoad;
using SignalLost.Scanner;
using UnityEngine;

namespace SignalLost.Story
{
    // Save and load for the Desert Dunes (12-07). This is the save-only part of DesertStory; the story itself is in
    // Story/DesertStory.cs, which only calls AttachSave() at the end of Start.
    //
    // A save keeps the step, the job, the loot jobs' progress, the eggs and leaks done (WorldSave), the Skimmer parts
    // salvaged, the repair's grade and the pests counted. Some stretches can't be saved, because they can't be stopped
    // halfway: the breakfast and Briarwing's snatch, the timed repair, flying the Skimmer, Cindermaw's entrance and fight,
    // and the Core Worm's lair (its fight, the loot down there, the cave-in and the climb out). An autosave that falls in
    // one of them waits until it's over.
    public sealed partial class DesertStory : ISaveableLevel
    {
        public string Place => "Desert Dunes";

        private void AttachSave()
        {
            StageChanged -= AutosaveOnStage;
            StageChanged += AutosaveOnStage;
            SaveLevel level = GetComponent<SaveLevel>() ?? gameObject.AddComponent<SaveLevel>();
            // Skimmer parts salvaged and the repair's result raise no story stage.
            level.Progress = () => (tryout != null ? tryout.CollectedCount : 0) * 31 + tryoutScore;
            SaveLevel.Attach(this);
        }

        private void AutosaveOnStage(Stage next) => GetComponent<SaveLevel>()?.Milestone();

        public bool CanSaveStep(out string reason)
        {
            reason = null;
            KartVehicle kart = Kart;
            if (kart != null && kart.Driven) reason = "Get off the Skimmer first.";
            else if (stage == Stage.Breakfast || (snatch != null && snatch.Running)) reason = "You can't save during a cutscene.";
            else if (stove != null && stove.Cooking) reason = "Finish cooking first.";
            else if (tryout != null && tryout.Working) reason = "Finish the repair first.";
            else if (stage == Stage.MainEvent && waves != null && waves.Running) reason = "You can't save while the count is running.";
            else if (stage == Stage.Arrival || ((stage == Stage.Hunt || stage == Stage.Fight) && job == SpeedwayJob))
                reason = "Finish the fight with Cindermaw first.";
            else if (stage == Stage.WormFight || stage == Stage.WormLoot || stage == Stage.Collapse || stage == Stage.Climb ||
                     (wormAmbush != null && wormAmbush.InCutsceneOrFight))
                reason = "You can save once you're out of the worm's lair.";
            else if (CurrentJob != null && CurrentJob.gauntlet != null && CurrentJob.gauntlet.Running)
                reason = "You can't save with enemies nearby. Get clear of the fight first.";
            return reason == null;
        }

        public void Capture(SaveData data)
        {
            data.stage = stage.ToString();
            data.label = Label(stage);
            data.Set("job", job);
            if (stage == Stage.Tasks || stage == Stage.Hunt || stage == Stage.Fight || stage == Stage.Loot || stage == Stage.Report)
                data.Set("partsAtStart", partsAtStart);
            data.Set("tryoutScore", tryoutScore);
            data.Set("tryoutTime", tryoutTime);
            if (stage == Stage.Loot || stage == Stage.Report) data.SetFlag("trophyPlaced", trophyPlaced);
            if (stage == Stage.Homecoming || stage == Stage.Done)
            {
                data.SetFlag("coreTaken", coreTaken);
                data.SetFlag("fangPlaced", fangPlaced);
            }
            data.SetFlag("championed", championed);
            data.SetFlag("breakfastDone", breakfastDone);
            if (CurrentJob != null && CurrentJob.gauntlet != null) data.SetFlag("gauntletCleared", CurrentJob.gauntlet.Cleared);
            if (waves != null && stage == Stage.MainEvent) data.Set("kills", waves.Kills);
            if (tryout != null)
                for (int i = 0; i < tryout.Parts.Count; i++)
                    if (tryout.Parts[i] != null && tryout.Parts[i].Collected) data.downed.Add("part" + i);
            KartVehicle kart = Kart;
            if (kart != null)
            {
                data.Set("kartX", kart.transform.position.x);
                data.Set("kartY", kart.transform.position.y);
                data.Set("kartZ", kart.transform.position.z);
                data.Set("kartYaw", kart.transform.eulerAngles.y);
            }
        }

        private string Label(Stage at)
        {
            switch (at)
            {
                case Stage.Welcome:
                case Stage.Eggs:
                case Stage.ReportEggs: return "Breakfast Run";
                case Stage.Cooking:
                case Stage.Breakfast: return "Fry-Up du Jour";
                case Stage.Track:
                case Stage.Salvage:
                case Stage.Tryout: return TrackTitle;
                case Stage.MainEvent:
                case Stage.Arrival: return MainEventTitle;
                case Stage.WormWaiting:
                case Stage.WormFight:
                case Stage.WormLoot:
                case Stage.Collapse: return WormTitle;
                case Stage.Climb:
                case Stage.Homecoming:
                case Stage.Done: return HomeTitle;
                default: return CurrentJob != null ? CurrentJob.title : "Desert Dunes";
            }
        }

        // Steps that can't be saved come only from older saves: pick them up from the step before.
        private Stage ResumeStage(Stage saved, int savedJob)
        {
            switch (saved)
            {
                case Stage.Breakfast: return Stage.Cooking;
                case Stage.Arrival: return Stage.MainEvent;
                case Stage.Hunt when savedJob == SpeedwayJob:
                case Stage.Fight when savedJob == SpeedwayJob: return Stage.MainEvent;
                case Stage.Fight: return Stage.Hunt;
                case Stage.WormFight:
                case Stage.WormLoot:
                case Stage.Collapse: return Stage.WormWaiting;
                case Stage.Climb: return Stage.Homecoming;
                default: return saved;
            }
        }

        public IEnumerator Restore(SaveData save)
        {
            if (!Enum.TryParse(save.stage, out Stage saved)) saved = Stage.Welcome;
            int savedJob = Mathf.Clamp(save.GetInt("job"), 0, Mathf.Max(0, jobs.Length - 1));
            Stage resume = ResumeStage(saved, savedJob);
            if (resume == Stage.Welcome) yield break; // Start has set it up already

            breakfastDone = save.HasFlag("breakfastDone");
            tryoutScore = save.GetInt("tryoutScore");
            tryoutTime = save.GetFloat("tryoutTime");
            bool pastAct1 = savedJob >= SpeedwayJob || resume == Stage.Track || resume == Stage.Salvage || resume == Stage.Tryout || resume == Stage.MainEvent;
            bool pastAct2 = savedJob > SpeedwayJob || resume >= Stage.WormWaiting && resume <= Stage.Done;
            bool speedwayBeaten = pastAct2 || (savedJob == SpeedwayJob && (resume == Stage.Loot || resume == Stage.Report));
            if (pastAct1) breakfastDone = true;

            // Act 2's Skimmer: rebuilt once the repair passed; left wrecked once Cindermaw is beaten.
            KartVehicle kart = Kart;
            bool built = resume == Stage.MainEvent || speedwayBeaten;
            if (built && tryout != null) tryout.RestoreBuilt();
            if (speedwayBeaten)
            {
                championed = true;
                if (kart != null)
                {
                    kart.MakeDrivable();
                    PlaceKart(kart, save);
                    kart.SetDamaged();
                }
                if (inferno != null)
                {
                    inferno.Erupt(tunnel != null ? tunnel.position : transform.position, 0.05f);
                    inferno.Complete();
                    inferno.Cool();
                }
            }
            yield return null;

            switch (resume)
            {
                case Stage.Eggs:
                    BeginEggs();
                    break;
                case Stage.ReportEggs:
                    SetStage(Stage.ReportEggs);
                    Signal(cavendish, true);
                    Quest("Breakfast Run", "Four eggs! Take them back to Cavendish at camp.");
                    break;
                case Stage.Cooking:
                    BeginCooking();
                    break;

                case Stage.Track:
                case Stage.Salvage:
                case Stage.Tryout:
                case Stage.MainEvent:
                    BeginTrack();
                    if (resume == Stage.Track) break;
                    if (tryout != null)
                    {
                        var found = new System.Collections.Generic.List<int>();
                        for (int i = 0; i < tryout.PartCount; i++) if (save.downed.Contains("part" + i)) found.Add(i);
                        tryout.RestoreCollected(found);
                    }
                    if (resume == Stage.Salvage) { BeginSalvage(); break; }
                    if (resume == Stage.Tryout) { Signal(vrenn, false); BeginTryout(); break; }
                    // The count: the Skimmer off its cradle, where it was left, and the pests already counted.
                    SetStage(Stage.Tryout);
                    BeginMainEvent();
                    if (kart != null) PlaceKart(kart, save);
                    if (waves != null)
                    {
                        waves.RestoreKills(save.GetInt("kills"));
                        if (waves.Kills > 0)
                            Quest(MainEventTitle, "Fly back onto the causeway on the Skimmer to pick up where you left off.\n" + KillLine);
                    }
                    break;

                case Stage.Tasks:
                    job = savedJob;
                    BeginJob(job); // arms the job's tasks; the ones already done stay done
                    partsAtStart = save.GetInt("partsAtStart", partsAtStart);
                    break;

                case Stage.Hunt:
                {
                    job = savedJob;
                    Job current = jobs[job];
                    foreach (QuestTask task in current.tasks) if (task != null) task.Armed = true;
                    trophyPlaced = partHandled = false;
                    droppedTrophy = null;
                    partsAtStart = save.GetInt("partsAtStart", ShipPartDrop.CountFor(StageProgress.Desert));
                    // Its waves (if any) already cleared: the boss is out.
                    if (current.gauntlet != null && save.HasFlag("gauntletCleared") && !current.gauntlet.Cleared) current.gauntlet.ClearForTests();
                    gauntletAppear = true;
                    EnterHunt(true);
                    break;
                }

                case Stage.Loot:
                case Stage.Report:
                {
                    job = savedJob;
                    Job current = jobs[job];
                    partsAtStart = save.GetInt("partsAtStart", ShipPartDrop.CountFor(StageProgress.Desert) - 1);
                    // Its part, if never picked up, is in the pockets (it can't be dropped again).
                    if (!PartRecovered && current.boss != null) ShipPartDrop.RecordRecovered(current.boss.PartName, StageProgress.Desert);
                    SetStage(Stage.Loot);
                    partHandled = PartRecovered;
                    trophyPlaced = save.HasFlag("trophyPlaced") || CampSave.IsPlaced(current.trophyId);
                    int lying = save.lyingTrophies.IndexOf(current.trophyId);
                    if (!trophyPlaced && lying >= 0 && lying < save.lyingTrophyAt.Count && !HasTrophy)
                    {
                        droppedTrophy = TrophyPickup.Create(current.trophyId, save.lyingTrophyAt[lying]);
                        droppedTrophy.gameObject.AddComponent<QuestSignalSource>();
                    }
                    if (trophyPlaced) OnTrophyHome(); // on to the report
                    else UpdateLoot();
                    break;
                }

                case Stage.WormWaiting:
                    job = jobs.Length - 1;
                    EnterWormWaiting(true);
                    break;

                case Stage.Homecoming:
                case Stage.Done:
                    job = jobs.Length - 1;
                    yield return AfterTheWorm(save, resume);
                    break;
            }
        }

        // The Core Worm is beaten and its lair has caved in (the bowl near the north dock): the cave-in is played back
        // fast behind the loading screen, so the rubble lies exactly as it fell.
        private IEnumerator AfterTheWorm(SaveData save, Stage resume)
        {
            if (wormAmbush != null) wormAmbush.RestoreCleared();
            coreTaken = true;
            if (!StageProgress.HasMainPart("Engine Core"))
                EngineCorePickup.RecoverQuietly("Engine Core", StageProgress.Desert, StageProgress.Finale);
            fangTaken = true;
            fangPlaced = save.HasFlag("fangPlaced") || CampSave.IsPlaced(wormTrophyId);
            if (lair != null && !lair.IsOpen)
            {
                float speed = Time.timeScale;
                Time.timeScale = 8f;
                lair.BeginCollapse();
                for (float t = 0f; !lair.IsOpen && t < 6f; t += Time.unscaledDeltaTime) yield return null;
                Time.timeScale = speed;
                yield return null; // the lair notices the player is up in the daylight
                yield return null;
            }
            if (resume == Stage.Done)
            {
                EnterDone();
                yield break;
            }
            SetStage(Stage.Homecoming); // Cavendish is away from camp by now; UpdateHomecoming radios him (12-07)
            UpdateHomecoming();
        }

        private static void PlaceKart(KartVehicle kart, SaveData save)
        {
            if (save.Get("kartX") == null) return;
            var at = new Vector3(save.GetFloat("kartX"), save.GetFloat("kartY"), save.GetFloat("kartZ"));
            Quaternion facing = Quaternion.Euler(0f, save.GetFloat("kartYaw"), 0f);
            if (kart.Body != null)
            {
                kart.Body.linearVelocity = Vector3.zero;
                kart.Body.angularVelocity = Vector3.zero;
                kart.Body.position = at;
                kart.Body.rotation = facing;
            }
            kart.transform.SetPositionAndRotation(at, facing);
        }
    }
}
