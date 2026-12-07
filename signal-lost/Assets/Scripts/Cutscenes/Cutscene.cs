using System;
using System.Collections;
using System.Collections.Generic;
using SignalLost.Player;
using UnityEngine;

namespace SignalLost.Cutscenes
{
    /// <summary>
    /// A cutscene written as a list of steps (Adam, 12-06: "a system where you can create cutscenes ... more straight
    /// forward and in a reusable fashion"). Build one with <see cref="Make"/> and chain steps, then <see cref="Play"/> it:
    /// <code>
    /// Cutscene.Make("Boss intro")
    ///     .Shot(() => wide, () => mech.Chest)          // drone footage: from, looking at
    ///     .Say("Cavendish", "Right on time.")          // subtitle, waits long enough to read
    ///     .Move(() => eugene, () => spot, 1.5f)        // walk an actor (hops for crabs)
    ///     .Choice("What now?", new[] { "Spare", "Execute" }, i => spared = i == 0)
    ///     .FirstPerson()                               // back to the player's eyes
    ///     .Play(() => BeginFight());
    /// </code>
    /// While one plays (<see cref="CutscenePlayer"/>): the letterbox is up, the player can't move or be hurt, the HUD is
    /// hidden, holding Space skips to the next choice or the end, and the third-person camera is the shared
    /// <see cref="DroneCam"/> (with the mechanic figure standing in for the player). Every step works when skipped:
    /// waits and moves finish at once and <see cref="Do"/> still runs, so the world ends up where the scene leaves it.
    /// See docs/cutscenes.md.
    /// </summary>
    public sealed class Cutscene
    {
        public delegate IEnumerator Step(CutscenePlayer player);

        private readonly List<Step> steps = new List<Step>();

        public string Name { get; }
        public IReadOnlyList<Step> Steps => steps;

        private Cutscene(string name) => Name = name;

        public static Cutscene Make(string name) => new Cutscene(name);

        /// <summary>Plays it (one at a time: a running cutscene is stopped first). <paramref name="done"/> runs at the end, skipped or not.</summary>
        public CutscenePlayer Play(Action done = null) => CutscenePlayer.Begin(this, done);

        /// <summary>Any step written as a coroutine (it should honour <see cref="CutscenePlayer.Skipping"/>).</summary>
        public Cutscene Add(Step step)
        {
            steps.Add(step);
            return this;
        }

        /// <summary>Appends another cutscene's steps.</summary>
        public Cutscene Then(Cutscene other)
        {
            if (other != null) steps.AddRange(other.steps);
            return this;
        }

        // ---------- Camera ----------

        /// <summary>
        /// Drone footage from <paramref name="from"/> looking at <paramref name="at"/> (both followed every frame, so a
        /// shot can track something moving). Cuts by default; <paramref name="glide"/> flies there from the last shot.
        /// </summary>
        public Cutscene Shot(Func<Vector3> from, Func<Vector3> at, float fieldOfView = 50f, bool glide = false, bool showPlayer = true, float follow = 3f) =>
            Add(p =>
            {
                p.Camera(new DroneCam.Shot
                {
                    Position = from, Focus = at, FieldOfView = fieldOfView, Cut = !glide || p.Skipping, Follow = glide ? 1.2f : follow,
                    ShowFigure = showPlayer, KeepAboveGround = true, Unscaled = false, Orbit = 0f,
                });
                return null;
            });

        public Cutscene Shot(Vector3 from, Vector3 at, float fieldOfView = 50f, bool glide = false, bool showPlayer = true) =>
            Shot(() => from, () => at, fieldOfView, glide, showPlayer);

        /// <summary>
        /// A camera inside something (a cockpit, a dashcam): locked where it's put, not lifted over the roof or pulled in
        /// front of the walls the way an outdoor <see cref="Shot(Func{Vector3}, Func{Vector3}, float, bool, bool, float)"/> is.
        /// </summary>
        public Cutscene Inside(Func<Vector3> from, Func<Vector3> at, float fieldOfView = 60f, bool showPlayer = true) =>
            Add(p =>
            {
                p.Camera(new DroneCam.Shot
                {
                    Position = from, Focus = at, FieldOfView = fieldOfView, Cut = true, Follow = 0f,
                    ShowFigure = showPlayer, KeepAboveGround = false, Unscaled = false, Orbit = 0f,
                });
                return null;
            });

        /// <summary>Circles <paramref name="focus"/> at a distance and height, <paramref name="degreesPerSecond"/> round.</summary>
        public Cutscene Orbit(Func<Vector3> focus, float distance, float height, float degreesPerSecond, float? startYaw = null, float fieldOfView = 50f, bool showPlayer = true) =>
            Add(p =>
            {
                p.Camera(new DroneCam.Shot
                {
                    Focus = focus, Distance = distance, Height = height, Orbit = degreesPerSecond, StartYaw = startYaw, FieldOfView = fieldOfView,
                    Cut = true, Follow = 4f, ShowFigure = showPlayer, KeepAboveGround = true, Unscaled = false,
                });
                return null;
            });

        /// <summary>Back to the player's own eyes (until the next shot).</summary>
        public Cutscene FirstPerson() => Add(p => { p.ReleaseCamera(); return null; });

        // ---------- Words ----------

        /// <summary>A subtitle, then a wait long enough to read it (or <paramref name="seconds"/>).</summary>
        public Cutscene Say(string speaker, string line, float seconds = 0f) => Add(p => p.Say(speaker, line, seconds, true));

        /// <summary>A subtitle that stays up while the next steps run.</summary>
        public Cutscene Line(string speaker, string line, float seconds = 0f) => Add(p => p.Say(speaker, line, seconds, false));

        /// <summary>A card on black (fade out first): a heading and a line under it.</summary>
        public Cutscene Card(string heading, string sub = "", float seconds = 2.5f) => Add(p => p.CardStep(heading, sub, seconds));

        /// <summary>
        /// Asks the player to pick (keys 1, 2, ... or a click). Skipping stops here: a choice is always made by hand.
        /// The pick is also kept in <see cref="CutscenePlayer.LastChoice"/>.
        /// </summary>
        public Cutscene Choice(string prompt, string[] options, Action<int> chosen) => Add(p => p.ChoiceStep(prompt, options, chosen));

        // ---------- Time and the world ----------

        public Cutscene Wait(float seconds) => Add(p => p.WaitStep(seconds));

        /// <summary>Runs some code (always, even when skipping).</summary>
        public Cutscene Do(Action action) => Add(p => { action?.Invoke(); return null; });

        /// <summary>Runs a coroutine to the end before the next step.</summary>
        public Cutscene Run(Func<CutscenePlayer, IEnumerator> routine) => Add(p => routine(p));

        /// <summary>Starts a coroutine alongside the next steps (stopped when the cutscene ends).</summary>
        public Cutscene Together(Func<CutscenePlayer, IEnumerator> routine) => Add(p => { p.Background(routine(p)); return null; });

        /// <summary>Runs <paramref name="yes"/>'s steps if the test passes when this step is reached, else <paramref name="no"/>'s.</summary>
        public Cutscene Branch(Func<bool> test, Cutscene yes, Cutscene no = null) =>
            Add(p => p.Steps(test() ? yes : no));

        public Cutscene FadeOut(float seconds = 0.8f) => Add(p => p.FadeStep(1f, seconds));

        public Cutscene FadeIn(float seconds = 0.8f) => Add(p => p.FadeStep(0f, seconds));

        // ---------- Actors ----------

        /// <summary>Walks an actor (or the player) to a spot over the ground, facing where it goes; crabs and capybaras hop.</summary>
        public Cutscene Move(Func<Transform> actor, Func<Vector3> to, float seconds, bool hop = false, bool wait = true) =>
            Add(p =>
            {
                IEnumerator move = CutsceneActor.Walk(p, actor(), to(), seconds, hop);
                if (wait) return move;
                p.Background(move);
                return null;
            });

        /// <summary>Turns an actor (or the player) to look at a point.</summary>
        public Cutscene Face(Func<Transform> actor, Func<Vector3> target) =>
            Add(p => { CutsceneActor.Face(actor(), target()); return null; });
    }
}
