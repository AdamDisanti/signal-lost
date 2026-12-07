using System.Collections;
using UnityEngine;

namespace SignalLost.DevTools
{
    /// <summary>
    /// TESTING TOOL (the developer menu, docs/dev-menu.md): one island's quests, as the developer menu's table of
    /// contents lists them, and how to play the current one through. Each island's story has its own adapter
    /// (<see cref="TutorialQuests"/>, <see cref="CavesQuests"/>, <see cref="MudlandsQuests"/>, <see cref="DesertQuests"/>,
    /// <see cref="FinaleQuests"/>).
    ///
    /// A quest "starts" with its quest-giver ready to hand it over (so the briefing and any cutscene still play), and
    /// everything before it done. Fast-forwarding plays each quest through the game's own paths (<see cref="DevAutoplay"/>):
    /// conversations taken, tasks done, bosses brought down for real, loot picked up and trophies set on stands, so
    /// whatever a quest changes on the map changes.
    /// </summary>
    public abstract class DevQuestLine
    {
        /// <summary>The quests in order. Quest 0 is the island's arrival.</summary>
        public abstract string[] Quests { get; }

        /// <summary>The quest in progress (or waiting to be handed over); <c>Quests.Length</c> once the island is done.</summary>
        public abstract int Current { get; }

        /// <summary>
        /// True if the last quest ends by boarding the boat (Crash Meadow's "Set Sail"): the story has no stage after it, so
        /// a fast-forward stops with that quest ready, and completing it sails to the next island.
        /// </summary>
        public virtual bool EndsBySailing => false;

        /// <summary>False until the story has set itself up (its Start has run).</summary>
        public virtual bool Ready => true;

        /// <summary>One go at moving the current quest on (a talk taken, a task done, a boss beaten). Called until it does.</summary>
        protected abstract IEnumerator Step(DevAutoplay play);

        /// <summary>Puts the player where quest <see cref="Current"/> starts (in front of its quest-giver).</summary>
        public abstract void PlaceAtStart(DevAutoplay play);

        /// <summary>Why the last <see cref="CompleteCurrent"/> stopped short, or null.</summary>
        public string Problem { get; protected set; }

        /// <summary>Plays the current quest through until the next one is waiting. False if it got stuck.</summary>
        public IEnumerator CompleteCurrent(DevAutoplay play, float giveUp = 240f)
        {
            Problem = null;
            int from = Current;
            if (from >= Quests.Length) yield break;
            float until = Time.time + giveUp;
            while (Current == from && Time.time < until)
            {
                play.CloseTalk();
                play.SkipCutscene();
                play.TopUp();
                yield return Step(play);
                yield return null;
            }
            if (Current == from) Problem = $"stuck in \"{Quests[from]}\" ({Detail})";
        }

        /// <summary>The story's own step name, for messages.</summary>
        public abstract string Detail { get; }

        // ---------- The islands ----------

        /// <summary>The quest names of each island, in sailing order (for the table of contents, before any scene loads).</summary>
        public static string[] NamesFor(int island) => island switch
        {
            0 => TutorialQuests.Names,
            1 => CavesQuests.Names,
            2 => MudlandsQuests.Names,
            3 => DesertQuests.Names,
            4 => FinaleQuests.Names,
            _ => new string[0]
        };

        /// <summary>The open scene's quest line, or null (the menu, a test scene, or its story isn't there).</summary>
        public static DevQuestLine ForOpenScene() => SignalLost.Progression.StageSkip.CurrentIndex switch
        {
            0 => TutorialQuests.Find(),
            1 => CavesQuests.Find(),
            2 => MudlandsQuests.Find(),
            3 => DesertQuests.Find(),
            4 => FinaleQuests.Find(),
            _ => null
        };
    }
}
