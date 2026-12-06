using System;
using System.Collections;
using System.Collections.Generic;
using SignalLost.Combat;
using SignalLost.Player;
using SignalLost.UI;
using UnityEngine;
using UnityEngine.InputSystem;

namespace SignalLost.Cutscenes
{
    /// <summary>
    /// Runs one <see cref="Cutscene"/>: locks the player (no moving, no damage), hides the HUD, puts up the letterbox,
    /// drives the shared <see cref="DroneCam"/>, shows subtitles and choices, and puts everything back at the end.
    /// Holding Space for half a second skips to the next choice (or the end). One plays at a time.
    /// </summary>
    public sealed class CutscenePlayer : MonoBehaviour
    {
        /// <summary>How long Space is held to skip.</summary>
        public const float SkipHold = 0.5f;

        private Cutscene cutscene;
        private Action done;
        private readonly List<Coroutine> background = new List<Coroutine>();
        private readonly List<Canvas> hiddenCanvases = new List<Canvas>();
        private readonly List<GameObject> actors = new List<GameObject>();
        private CutsceneUi ui;
        private FirstPersonController movement;
        private CharacterController body;
        private bool bodyWasEnabled;
        private float skipHeld;
        private bool finished;

        public static CutscenePlayer Current { get; private set; }
        /// <summary>True while any cutscene plays.</summary>
        public static bool Playing => Current != null && !Current.finished;

        public Cutscene Cutscene => cutscene;
        public PlayerLife Player { get; private set; }
        public DroneCam Drone { get; private set; }
        /// <summary>True while skipping: waits and moves finish at once.</summary>
        public bool Skipping { get; private set; }
        public int LastChoice { get; private set; } = -1;
        /// <summary>The choice on screen right now (for tests), or null.</summary>
        public string[] ChoiceShowing => ui != null ? ui.Options : null;
        /// <summary>Index of the step running now.</summary>
        public int StepIndex { get; private set; }

        public static CutscenePlayer Begin(Cutscene cutscene, Action done)
        {
            if (Current != null) Current.Stop();
            var go = new GameObject("Cutscene: " + cutscene.Name);
            var player = go.AddComponent<CutscenePlayer>();
            player.cutscene = cutscene;
            player.done = done;
            Current = player;
            player.Setup();
            player.StartCoroutine(player.Main());
            return player;
        }

        /// <summary>Skips the cutscene playing now to its next choice or its end (for tests and the Space key).</summary>
        public static void SkipCurrent()
        {
            if (Current != null) Current.Skipping = true;
        }

        /// <summary>Answers the choice on screen (for tests).</summary>
        public static bool ChooseCurrent(int option) => Current != null && Current.ui != null && Current.ui.Pick(option);

        // ---------- Setup and teardown ----------

        private void Setup()
        {
            Player = FindFirstObjectByType<PlayerLife>();
            if (Player != null)
            {
                movement = Player.GetComponent<FirstPersonController>();
                body = Player.GetComponent<CharacterController>();
                Drone = DroneCam.For(Player);
                if (movement != null) movement.Hold();
                if (body != null)
                {
                    bodyWasEnabled = body.enabled;
                    body.enabled = false; // the cutscene places the player
                }
                Player.Health.Guard(this);
            }
            DialogueUi.Instance?.CloseAll();
            ui = CutsceneUi.Create(transform);
            HideHud();
        }

        // Every overlay HUD below the cutscene's own layers hides for the scene (boss bars, the status bar, quest panels).
        private void HideHud()
        {
            foreach (Canvas canvas in FindObjectsByType<Canvas>(FindObjectsSortMode.None))
                if (canvas.isRootCanvas && canvas.enabled && canvas.renderMode == RenderMode.ScreenSpaceOverlay &&
                    canvas.sortingOrder < CutsceneUi.Order && !canvas.transform.IsChildOf(transform))
                {
                    canvas.enabled = false;
                    hiddenCanvases.Add(canvas);
                }
        }

        /// <summary>Ends it now (as if it finished): cleans up and calls the done callback.</summary>
        public void Stop()
        {
            if (finished) return;
            finished = true;
            StopAllCoroutines();
            foreach (Coroutine c in background) if (c != null) StopCoroutine(c);
            background.Clear();
            foreach (Canvas canvas in hiddenCanvases) if (canvas != null) canvas.enabled = true;
            hiddenCanvases.Clear();
            foreach (GameObject actor in actors) if (actor != null) Destroy(actor);
            actors.Clear();
            ReleaseCamera();
            if (Player != null)
            {
                if (body != null) body.enabled = bodyWasEnabled || body.enabled;
                if (movement != null && movement.Held) movement.Release(Vector3.zero);
                Player.Health.Unguard(this);
            }
            DialogueUi.Instance?.ClearSubtitle();
            if (ScreenFade.Instance.Alpha > 0.001f && !keepBlack) ScreenFade.Instance.Set(0f);
            if (Current == this) Current = null;
            Destroy(gameObject);
            Action callback = done;
            done = null;
            callback?.Invoke();
        }

        private bool keepBlack;

        /// <summary>Leaves the screen black when it ends (for a scene that fades into another).</summary>
        public void KeepBlackAtEnd() => keepBlack = true;

        private void OnDestroy()
        {
            if (!finished)
            {
                finished = true;
                foreach (Canvas canvas in hiddenCanvases) if (canvas != null) canvas.enabled = true;
                if (Player != null) Player.Health.Unguard(this);
            }
            if (Current == this) Current = null;
        }

        /// <summary>An object that belongs to this cutscene (destroyed when it ends).</summary>
        public T Own<T>(T thing) where T : UnityEngine.Object
        {
            GameObject go = thing is GameObject g ? g : thing is Component c ? c.gameObject : null;
            if (go != null) actors.Add(go);
            return thing;
        }

        /// <summary>Lets an owned object outlive the cutscene.</summary>
        public void Keep(GameObject go) => actors.Remove(go);

        // ---------- Running ----------

        private IEnumerator Main()
        {
            yield return Steps(cutscene);
            Stop();
        }

        /// <summary>Runs another cutscene's steps inside this one (branches).</summary>
        public IEnumerator Steps(Cutscene part)
        {
            if (part == null) yield break;
            for (int i = 0; i < part.Steps.Count; i++)
            {
                if (part == cutscene) StepIndex = i;
                IEnumerator step = part.Steps[i](this);
                if (step != null) yield return step;
            }
        }

        public void Background(IEnumerator routine)
        {
            if (routine != null) background.Add(StartCoroutine(routine));
        }

        private void Update()
        {
            if (finished) return;
            bool held = Keyboard.current != null && Keyboard.current.spaceKey.isPressed;
            skipHeld = held ? skipHeld + Time.unscaledDeltaTime : 0f;
            if (skipHeld >= SkipHold && !Skipping && !ui.Choosing) Skipping = true;
            ui.SetSkip(Skipping ? 1f : skipHeld / SkipHold, !ui.Choosing);
            // A HUD that showed up during the scene hides too.
            if (Time.frameCount % 15 == 0) HideHud();
        }

        // ---------- Steps ----------

        public void Camera(DroneCam.Shot shot)
        {
            if (Drone != null) Drone.Take(this, shot);
        }

        public void ReleaseCamera()
        {
            if (Drone == null) return;
            Drone.Release(this);
            Drone.ResetFigurePose();
        }

        public IEnumerator WaitStep(float seconds)
        {
            for (float t = 0f; t < seconds && !Skipping; t += Time.deltaTime) yield return null;
        }

        public IEnumerator Say(string speaker, string line, float seconds, bool wait)
        {
            if (seconds <= 0f) seconds = Mathf.Clamp(1.2f + line.Split(' ').Length * 0.32f, 2.2f, 6f);
            if (!Skipping) DialogueUi.Instance?.Subtitle(speaker, line, seconds);
            if (wait) yield return WaitStep(seconds);
        }

        public IEnumerator FadeStep(float alpha, float seconds)
        {
            if (Skipping) { ScreenFade.Instance.Set(alpha); yield break; }
            yield return ScreenFade.Instance.FadeTo(alpha, seconds);
        }

        public IEnumerator CardStep(string heading, string sub, float seconds)
        {
            ScreenFade fade = ScreenFade.Instance;
            if (fade.Alpha < 0.99f) yield return FadeStep(1f, 0.8f);
            fade.SetCaption(heading, sub);
            yield return WaitStep(seconds);
            fade.SetCaption("");
        }

        public IEnumerator ChoiceStep(string prompt, string[] options, Action<int> chosen)
        {
            Skipping = false; // a choice is always made by hand
            DialogueUi.Instance?.ClearSubtitle();
            int pick = -1;
            ui.ShowChoice(prompt, options, i => pick = i);
            while (pick < 0) yield return null;
            ui.HideChoice();
            LastChoice = pick;
            chosen?.Invoke(pick);
        }
    }
}
