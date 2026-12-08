using System;
using System.Collections;
using SignalLost.Combat;
using SignalLost.Enemies;
using SignalLost.Enemies.Desert;
using SignalLost.Inventory;
using SignalLost.Player;
using SignalLost.Progression;
using SignalLost.UI;
using UnityEngine;

namespace SignalLost.SaveLoad
{
    /// <summary>
    /// Save and load for one island (12-07). Each island's story adds this to itself at Start
    /// (<see cref="Attach"/>, one line in the story's Start), so the story's own OnEnable, OnDisable and Update stay
    /// untouched. Everything the islands share is here; the story (an <see cref="ISaveableLevel"/>, in its
    /// <c>.Save.cs</c> half) only adds its own part.
    /// <list type="bullet">
    /// <item><b>Can it save?</b> Not while loading, sailing, knocked out, in a cutscene or a conversation, in a car, in
    /// mid-air, or in a fight (an enemy has you inside its fight radius, a boss is engaged, or combat touched you in the
    /// last 6 seconds); then the story's own rules (a timed task).</item>
    /// <item><b>What it keeps:</b> where you stood and faced, health and drinks, the pockets, the run's progress (parts,
    /// stages, trophies, flags), where you'd respawn, scrap and trophies lying on the ground, and the world's broken and
    /// finished things (<see cref="WorldSave"/>), then the story's step.</item>
    /// <item><b>Autosaves</b> when the story moves on (<see cref="Milestone"/>), after a purchase, picking up gear, a
    /// trophy picked up or set on a stand, a ship part picked up, and when the Mudlands' progress flags change. One that
    /// falls in a fight waits until it is over.</item>
    /// <item><b>Loading:</b> a black loading screen while it all goes back, then the mechanic comes to where they saved.</item>
    /// </list>
    /// </summary>
    [DisallowMultipleComponent]
    [AddComponentMenu("")] // added from code only
    public sealed class SaveLevel : MonoBehaviour
    {
        /// <summary>Being hit this recently counts as being in a fight, even with nothing inside its fight radius (a frog's goo).</summary>
        public const float HurtCombatSeconds = 6f;

        private static readonly string[] LoadMumble = { "Mmh... must've dozed off.", "...right. Where was I?" };

        private ISaveableLevel story;
        private PlayerLife player;
        private PlayerInventory pockets;
        private PlayerGear gear;
        private FirstPersonController movement;
        private CharacterController body;
        private float groundedAt = float.NegativeInfinity;
        private int lastParts = -1;
        private bool hooked;
        private int lastProgress;
        private float nextProgressCheck;

        /// <summary>
        /// Optional: a number that changes whenever the story moves on in a way that raises no event (a part handed
        /// over in a conversation, a counter inside a step). Checked four times a second; a change autosaves.
        /// </summary>
        public Func<int> Progress { get; set; }

        /// <summary>The island's save half (the story).</summary>
        public ISaveableLevel Story => story;

        /// <summary>True while a loaded save is being put back.</summary>
        public bool Restoring { get; private set; }

        /// <summary>The level open now, or null.</summary>
        public static SaveLevel Current { get; private set; }

        /// <summary>Raised when a loaded save has been put back and the player has control.</summary>
        public static event Action<SaveData> Restored;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Current = null;
            Restored = null;
        }

        /// <summary>
        /// Called once from the story's Start. Sets up saving, and if the scene was opened from a save (Continue or
        /// Load Game), starts putting it back and returns true (the story should skip its opening).
        /// </summary>
        public static bool Attach(MonoBehaviour storyBehaviour)
        {
            if (!(storyBehaviour is ISaveableLevel saveable)) return false;
            SaveLevel level = storyBehaviour.GetComponent<SaveLevel>();
            if (level == null) level = storyBehaviour.gameObject.AddComponent<SaveLevel>();
            level.story = saveable;
            level.Hook(true);
            if (level.Progress != null) level.lastProgress = level.Progress();
            SaveData save = SaveGame.TakePending();
            if (save == null) return false;
            level.Restoring = true;
            ScreenFade.Instance.SetCaption("Loading...", save.label ?? "");
            ScreenFade.Instance.Set(1f);
            level.StartCoroutine(level.Restore(save));
            return true;
        }

        private void Awake()
        {
            player = FindAnyObjectByType<PlayerLife>();
            if (player == null) return;
            pockets = player.GetComponent<PlayerInventory>();
            gear = player.GetComponent<PlayerGear>();
            movement = player.GetComponent<FirstPersonController>();
            body = player.GetComponent<CharacterController>();
        }

        private void OnEnable()
        {
            if (story != null) Hook(true);
        }

        private void OnDisable() => Hook(false);

        private void Hook(bool on)
        {
            if (on == hooked) return;
            hooked = on;
            if (on)
            {
                Current = this;
                SaveGame.Register(this);
                if (pockets != null) pockets.Purchased += OnPurchased;
                if (gear != null) gear.Collected += OnCollected;
                TrophyPickup.PickedUp += OnTrophy;
                TrophyStand.Placed += OnTrophy;
                StageProgress.MainPartRecovered += OnTrophy;
                SignalLost.Mudlands.MudlandsProgress.FlagSet += OnTrophy;
                SignalLost.World.IslandVoyage.Arrived += OnTrophy; // ashore on a new island
            }
            else
            {
                if (Current == this) Current = null;
                SaveGame.Unregister(this);
                if (pockets != null) pockets.Purchased -= OnPurchased;
                if (gear != null) gear.Collected -= OnCollected;
                TrophyPickup.PickedUp -= OnTrophy;
                TrophyStand.Placed -= OnTrophy;
                StageProgress.MainPartRecovered -= OnTrophy;
                SignalLost.Mudlands.MudlandsProgress.FlagSet -= OnTrophy;
                SignalLost.World.IslandVoyage.Arrived -= OnTrophy;
            }
        }

        private void Update()
        {
            // CharacterController.isGrounded only holds while the player moves into the ground, so it reads false
            // whenever the game is paused (time stops, the move is zero). Remember the last real touch instead.
            if (Time.deltaTime > 0f && body != null && body.enabled && body.isGrounded) groundedAt = Time.time;
            SaveGame.Tick(); // an autosave that fell during a fight happens once it is over
            // Ship parts are picked up by walking over them, which raises no event.
            int parts = ShipPartDrop.Recovered.Count;
            bool changed = lastParts >= 0 && parts != lastParts;
            lastParts = parts;
            if (changed) Milestone();
            if (Progress != null && !Restoring && Time.unscaledTime >= nextProgressCheck)
            {
                nextProgressCheck = Time.unscaledTime + 0.25f;
                int now = Progress();
                if (now != lastProgress) { lastProgress = now; Milestone(); }
            }
        }

        // ---------- Autosaves ----------

        /// <summary>The story moved on (or something worth keeping happened): autosave, once it's safe.</summary>
        public void Milestone()
        {
            if (Restoring) return;
            SaveGame.Autosave();
        }

        private void OnPurchased(Upgrade upgrade) => Milestone(); // keep what was just bought
        private void OnCollected(PlayerItem item) => Milestone();
        private void OnTrophy(string id) => Milestone();

        // ---------- Can it save? ----------

        public bool CanSave(out string reason)
        {
            reason = Why();
            if (reason == null && story != null && !story.CanSaveStep(out reason) && string.IsNullOrEmpty(reason))
                reason = "You can't save right now.";
            return reason == null;
        }

        private string Why()
        {
            if (Restoring || SaveGame.Pending != null) return "Still loading.";
            if (story == null || player == null) return "This area can't be saved.";
            if (SignalLost.World.IslandVoyage.InProgress) return "You can save once you're ashore.";
            if (player.IsRespawning || player.IsDead) return "You can't save while you're knocked out.";
            if (SignalLost.Cutscenes.CutscenePlayer.Playing || MechanicBriefing.Showing) return "You can't save during a cutscene.";
            if (DialogueUi.Current != null && DialogueUi.Current.PopupOpen) return "Finish the conversation first.";
            var driving = SignalLost.Mudlands.DrunkDriving.Instance;
            if (driving != null && (driving.InCar || driving.ChugActive)) return "Get out of the car first.";
            if (movement == null || !movement.enabled || (body != null && !body.enabled)) return "You can save once you're back on your feet.";
            if (Time.time - groundedAt > 0.25f) return "Land first, then save.";
            if (InFight()) return "You can't save with enemies nearby. Get clear of the fight first.";
            return null;
        }

        /// <summary>A fight is on: an enemy has the player inside its fight radius, a boss is engaged, or combat touched them lately.</summary>
        public bool InFight() =>
            Time.time - SaveRuntime.LastCombat < HurtCombatSeconds || CombatCheck.EnemyEngaging(player.transform.position);

        // ---------- Saving ----------

        public void Capture(SaveData data)
        {
            data.scene = gameObject.scene.name;
            data.place = story.Place;
            data.hasPosition = true;
            data.position = player.transform.position;
            data.yaw = player.transform.eulerAngles.y;
            if (player.TryGetComponent(out Health health)) data.health = health.Current;
            if (player.TryGetComponent(out PlayerFlask flask))
            {
                data.drinks = flask.DrunkStacks;
                data.drinkSecondsLeft = flask.StackSecondsLeft;
            }
            if (PlayerSpawnPoint.Current != null)
            {
                data.hasRespawn = true;
                data.respawnPosition = PlayerSpawnPoint.Current.transform.position;
                data.respawnYaw = PlayerSpawnPoint.Current.transform.eulerAngles.y;
            }
            SaveGame.CaptureRun(data);
            WorldSave.Capture(data);
            story.Capture(data);
            if (string.IsNullOrEmpty(data.label)) data.label = story.Place;
        }

        // ---------- Loading ----------

        private IEnumerator Restore(SaveData save)
        {
            Restoring = true;
            float volume = AudioListener.volume;
            AudioListener.volume = 0f; // the world going back together makes no noise
            if (player != null) player.Health.Guard(this);
            ScreenFade fade = ScreenFade.Instance;
            fade.Set(1f);
            yield return null; // every Start in the scene has run
            yield return null;
            try
            {
                // Pockets first, so upgrades, health and the gear in hand match the save.
                SaveGame.RestorePockets(save, pockets);
                if (gear != null) gear.Sync();
                if (player.TryGetComponent(out PlayerUpgrades upgrades)) upgrades.Apply();
                player.Health.Restore();
                if (save.hasRespawn && PlayerSpawnPoint.Current != null)
                    PlayerSpawnPoint.Current.transform.SetPositionAndRotation(save.respawnPosition, Quaternion.Euler(0f, save.respawnYaw, 0f));
                WorldSave.Restore(save);
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
            }

            // The story's own part (the world for the step, and the step itself).
            IEnumerator storyRestore = story.Restore(save);
            while (true)
            {
                object current;
                try
                {
                    if (!storyRestore.MoveNext()) break;
                    current = storyRestore.Current;
                }
                catch (Exception exception)
                {
                    Debug.LogException(exception);
                    break;
                }
                yield return current;
            }

            // Back where the game was saved, with the health and drinks they had.
            try
            {
                SaveGame.RestoreDroppedScrap(save);
                WorldSave.RestoreLying(save);
                if (save.hasPosition) Place(save.position, save.yaw);
                SaveGame.RestorePlayerState(save, pockets);
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
            }
            lastParts = ShipPartDrop.Recovered.Count;
            if (Progress != null) lastProgress = Progress();
            if (player != null) player.Health.Unguard(this);
            AudioListener.volume = volume;
            fade.SetCaption("");
            Restoring = false;

            // The mechanic comes to (the tutorial's wake-up: eyes opening, lying back, sitting up), with a mumble.
            var wake = player != null ? player.GetComponent<WakeUpSequence>() : null;
            if (wake != null)
            {
                fade.Set(0f);
                wake.Play(true, LoadMumble);
                while (wake.Playing) yield return null;
            }
            else yield return fade.FadeTo(0f, 0.8f);
            fade.Set(0f);
            Restored?.Invoke(save);
        }

        /// <summary>Puts the player at <paramref name="at"/> facing <paramref name="yaw"/>, looking level.</summary>
        public void Place(Vector3 at, float yaw)
        {
            if (player == null) return;
            bool was = body != null && body.enabled;
            if (body != null) body.enabled = false;
            player.transform.SetPositionAndRotation(at, Quaternion.Euler(0f, yaw, 0f));
            if (body != null) body.enabled = was || body.enabled;
            Physics.SyncTransforms();
            Camera eyes = player.GetComponentInChildren<Camera>(true);
            if (eyes != null && eyes.transform != player.transform) eyes.transform.localRotation = Quaternion.identity;
            if (movement != null) movement.ResetMotion();
            groundedAt = Time.time;
        }
    }
}
