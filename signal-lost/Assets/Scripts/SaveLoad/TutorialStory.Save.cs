using System;
using System.Collections;
using SignalLost.Enemies.Desert;
using SignalLost.Inventory;
using SignalLost.Progression;
using SignalLost.SaveLoad;
using SignalLost.UI;
using UnityEngine;

namespace SignalLost.Story
{
    // Save and load for Crash Meadow (Christian, 10-27; on the shared SaveLevel 12-07). This is the save-only part of
    // TutorialStory; the story itself is in Story/TutorialStory.cs, which only calls LoadSaveInstead() from Start.
    //
    // It autosaves at every stage, purchase and pickup (SaveLevel), and the pause menu saves anywhere outside combat. A
    // loaded save puts the mechanic back where they stood, in the saved stage, with the enemies already beaten in it
    // still beaten.
    public sealed partial class TutorialStory : ISaveableLevel
    {
        private const string PartGivenFlag = "partGiven";
        private const string CrabGaveUpFlag = "crabGaveUp";
        private const string SaveCrownId = "chief_toad_crown";

        public string Place => "Crash Meadow";

        /// <summary>
        /// Called once from Start. Sets up saving, and if the scene was opened from a save (Continue or Load Game),
        /// restores it and returns true so Start skips the opening.
        /// </summary>
        private bool LoadSaveInstead()
        {
            StageChanged -= AutosaveOnStage;
            StageChanged += AutosaveOnStage;
            SaveLevel level = GetComponent<SaveLevel>() ?? gameObject.AddComponent<SaveLevel>();
            // Handing the cooling system to Cavendish happens in a conversation and raises no event.
            level.Progress = () => partGiven ? 1 : 0;
            return SaveLevel.Attach(this);
        }

        private void AutosaveOnStage(Stage next)
        {
            if (next != Stage.Opening) GetComponent<SaveLevel>()?.Milestone();
        }

        // ---------- ISaveableLevel ----------

        public bool CanSaveStep(out string reason)
        {
            reason = null;
            if (stage == Stage.Opening) reason = "You can save once you're up and about.";
            else if (toad != null && toad.Current == ChiefToadEncounter.State.Cutscene) reason = "You can't save during a cutscene.";
            else if (merchant != null && merchant.AmbushActive) reason = "You can't save with enemies nearby. Get clear of the fight first.";
            return reason == null;
        }

        public void Capture(SaveData data)
        {
            data.stage = stage.ToString();
            data.label = QuestLabel(stage);
            data.SetFlag(PartGivenFlag, partGiven);
            data.tutorialSeconds = Timer.Elapsed;
            data.deaths = Timer.Deaths;
            // Progress inside the step, so a load never brings back (and re-drops) what was already beaten.
            if (stage == Stage.Fight)
            {
                foreach (var cousin in merchant.Cousins) if (cousin != null && cousin.IsDown) data.downed.Add(cousin.name);
                data.SetFlag(CrabGaveUpFlag, merchant.IsDefeated);
            }
            if (stage == Stage.Frogs && frogs != null) data.count = frogs.Defeated;
        }

        private static string QuestLabel(Stage at)
        {
            switch (at)
            {
                case Stage.Opening:
                case Stage.Greeting: return "A Rude Awakening";
                case Stage.SearchGear: return SearchTitle;
                case Stage.Fight:
                case Stage.MerchantComing:
                case Stage.MerchantIntro: return CrabTitle;
                case Stage.FirstUpgrade:
                case Stage.ShowCavendish: return GearUpTitle;
                case Stage.Frogs:
                case Stage.FrogsDone: return PondTitle;
                case Stage.DemoComplete: return "Set Sail";
                default: return ToadTitle;
            }
        }

        // Steps that can't be picked up halfway: the crab's walk home ends with it already home, and the Chief Toad
        // (who resets when the player leaves) waits under the pond again.
        private static Stage ResumeStage(Stage saved)
        {
            switch (saved)
            {
                case Stage.Opening: return Stage.Greeting;
                case Stage.MerchantComing: return Stage.MerchantIntro;
                case Stage.ToadFight: return Stage.ChiefToad;
                default: return saved;
            }
        }

        // ---------- Loading ----------

        /// <summary>
        /// Puts a loaded save's story back: the run timer, the world for the saved quest step (the crab friendly at camp,
        /// the toad beaten, and so on) with the enemies already beaten in it still beaten. The pockets, health, where the
        /// mechanic stood and the scrap and crown lying about are put back by <see cref="SaveLevel"/>. The cooling system,
        /// if never picked up, comes back in the pockets.
        /// </summary>
        public IEnumerator Restore(SaveData save)
        {
            if (!Enum.TryParse(save.stage, out Stage saved)) saved = Stage.Greeting;
            Stage resume = ResumeStage(saved);
            skipped = true;

            // The opening's leftovers: the mechanic is up, hands showing, eyes open (the wake-up plays after the load).
            ShowHands(true);
            if (resume >= Stage.MerchantIntro && !pockets.Has(PlayerItem.Flask))
            {
                pockets.Add(PlayerItem.Flask); // the crab hands it over before the shop
                gear.Sync();
            }
            Timer.Resume(save.tutorialSeconds > 0f ? save.tutorialSeconds : save.playSeconds, save.deaths);
            partGiven = save.HasFlag(PartGivenFlag);
            crownPlaced = CampSave.IsPlaced(SaveCrownId);

            // The tools already found are gone from the wreck.
            if (laserPickup != null && gear.Has(PlayerItem.MiningLaser)) laserPickup.gameObject.SetActive(false);
            if (scannerPickup != null && gear.Has(PlayerItem.Scanner)) scannerPickup.gameObject.SetActive(false);

            // The world for that step.
            if (resume >= Stage.MerchantIntro) merchant.RestoreFriendly(resume > Stage.MerchantIntro);
            if (resume >= Stage.ToadBeaten && toad != null) toad.RestoreDefeated();
            yield return null;

            switch (resume)
            {
                case Stage.Greeting:
                    SetStage(Stage.Greeting);
                    GameplayOverlay.Instance.SetQuest("A Rude Awakening", "Talk to Cavendish.");
                    Signal(cavendish, true);
                    break;
                case Stage.SearchGear:
                    EnterSearch();
                    break;
                case Stage.Fight:
                    EnterFight();
                    yield return null; // the crab and its cousins have woken up
                    // Cousins already beaten stay gone; a crab that already gave up waits for the rest of the brawl.
                    foreach (var cousin in merchant.Cousins)
                        if (cousin != null && save.downed.Contains(cousin.name)) cousin.Despawn();
                    if (save.HasFlag(CrabGaveUpFlag)) merchant.RestoreSurrendered(gear.Has(PlayerItem.Flask));
                    UpdateFightObjective();
                    break;
                case Stage.MerchantIntro:
                    SetStage(Stage.MerchantIntro);
                    Signal(merchant, true);
                    GameplayOverlay.Instance.SetQuest(CrabTitle, "Talk to the crab (Eugene) at camp.");
                    break;
                case Stage.FirstUpgrade when pockets.Upgrades.Count > 0:
                case Stage.ShowCavendish:
                    merchant.MarkGreeted();
                    EnterShowCavendish();
                    break;
                case Stage.FirstUpgrade:
                    SetStage(Stage.FirstUpgrade);
                    merchant.MarkGreeted();
                    Signal(merchant, true);
                    GameplayOverlay.Instance.SetQuest(GearUpTitle, "Buy your first upgrade from Eugene at Bucket & Barter.");
                    break;
                case Stage.Frogs:
                    // Same as EnterFrogs, but the waves carry on from the frogs already beaten.
                    SetStage(Stage.Frogs);
                    Signal(cavendish, false);
                    if (frogs != null)
                    {
                        if (saved == Stage.Frogs && save.count > 0) frogs.Resume(save.count);
                        else frogs.Begin();
                    }
                    UpdateFrogObjective();
                    break;
                case Stage.FrogsDone:
                    SetStage(Stage.FrogsDone);
                    Signal(cavendish, true);
                    GameplayOverlay.Instance.SetQuest(PondTitle, $"All {(frogs != null ? frogs.Total : 10)} frogs cleared. Report back to Cavendish.");
                    break;
                case Stage.ChiefToad:
                    EnterChiefToad();
                    break;
                case Stage.ToadBeaten:
                case Stage.TrophyPlaced:
                    // The cooling system, if it was never picked up, is in the pockets (it can't be dropped again).
                    if (!partGiven && ShipPartDrop.CountFor(StageProgress.Tutorial) == 0)
                        ShipPartDrop.RecordRecovered(toad != null && toad.Toad != null ? toad.Toad.PartName : "Cooling system", StageProgress.Tutorial);
                    partSeen = ShipPartDrop.CountFor(StageProgress.Tutorial) > 0;
                    SetStage(Stage.ToadBeaten);
                    FinishLootOrUpdate(); // moves on to TrophyPlaced when both jobs were done
                    break;
                case Stage.DemoComplete:
                    SetStage(Stage.DemoComplete);
                    Signal(cavendish, false);
                    GameplayOverlay.Instance.SetQuest("Set Sail", "Chief Toad defeated! Take the boat at the dock past camp to the Crystal Caves.", true);
                    break;
                default:
                    SetStage(Stage.Greeting);
                    Signal(cavendish, true);
                    break;
            }
        }
    }
}
