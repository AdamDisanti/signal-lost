using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using SignalLost.Combat;
using SignalLost.Enemies.Desert;
using SignalLost.Inventory;
using SignalLost.Player;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SignalLost.Progression
{
    /// <summary>
    /// Everything one save slot remembers. Stored as JSON (<see cref="JsonUtility"/>), so only public fields of simple
    /// types and lists. Enums are stored by name, so reordering an enum never scrambles old saves.
    /// Bump <see cref="CurrentVersion"/> when a change would make old saves load wrongly.
    /// </summary>
    [Serializable]
    public sealed class SaveData
    {
        /// <summary>2 (12-07): every island, the run's flags, the world's broken and finished things.</summary>
        public const int CurrentVersion = 2;

        public int version = CurrentVersion;
        /// <summary>When it was saved (UTC ticks), for the slot list and for Continue.</summary>
        public long savedTicks;

        // Where
        /// <summary>The scene to load (a level that implements <see cref="ISaveableLevel"/>).</summary>
        public string scene;
        /// <summary>The island's name for the slot list ("Crash Meadow").</summary>
        public string place;
        /// <summary>The level's own progress marker, e.g. a story stage name.</summary>
        public string stage;
        /// <summary>Shown in the slot list, e.g. the current quest's title.</summary>
        public string label;
        /// <summary>Level-specific yes/no facts, e.g. "partGiven".</summary>
        public List<string> flags = new List<string>();
        /// <summary>Progress inside the current step: names of enemies already beaten (the cousins).</summary>
        public List<string> downed = new List<string>();
        /// <summary>Progress inside the current step as a number (frogs beaten).</summary>
        public int count;
        /// <summary>The level's other numbers and words, by name (<see cref="Set(string,string)"/>).</summary>
        public List<string> keys = new List<string>();
        public List<string> values = new List<string>();

        // Player
        /// <summary>True when <see cref="position"/> holds where the player was standing.</summary>
        public bool hasPosition;
        public Vector3 position;
        /// <summary>Which way the player faced (degrees around the up axis).</summary>
        public float yaw;
        /// <summary>Health when saved; 0 in saves made before it was kept (those load at full health).</summary>
        public float health;
        /// <summary>Drinks in the system, and seconds until the current one wears off.</summary>
        public int drinks;
        public float drinkSecondsLeft;
        /// <summary>Where the player comes back after a knock-out (stories move it, e.g. to camp).</summary>
        public bool hasRespawn;
        public Vector3 respawnPosition;
        public float respawnYaw;

        // Lying on the ground, not yet picked up
        public List<string> droppedScrap = new List<string>();
        public List<Vector3> droppedAt = new List<Vector3>();
        public List<string> lyingTrophies = new List<string>();
        public List<Vector3> lyingTrophyAt = new List<Vector3>();

        // Run
        /// <summary>Time played over the whole run (every island).</summary>
        public float playSeconds;
        /// <summary>The tutorial's own playtest timer (tutorial-times.csv).</summary>
        public float tutorialSeconds;
        public int deaths;

        // Pockets
        public List<string> items = new List<string>();
        public List<int> scrap = new List<int>();
        public List<string> upgrades = new List<string>();
        public List<string> supplyIds = new List<string>();
        public List<int> supplyCounts = new List<int>();
        public List<string> keyItems = new List<string>();

        // Progress
        public List<string> partNames = new List<string>();
        public List<string> partStages = new List<string>();
        public List<string> clearedStages = new List<string>();
        public List<string> unlockedStages = new List<string>();
        public List<string> mainParts = new List<string>();
        public List<string> trophies = new List<string>();
        public List<int> stands = new List<int>();
        /// <summary>The camp save's other run facts (the propeller hat, prompts already shown).</summary>
        public bool propellerHat, hatOffered, comboUsed;
        /// <summary>The run's flags (<see cref="SignalLost.Mudlands.MudlandsProgress"/>: the permit, the knuckles' tiers, the Mudlands' steps).</summary>
        public List<string> runFlags = new List<string>();
        /// <summary>The Skimmer bought from Eugene this run (<see cref="SignalLost.Story.KartGarage"/>).</summary>
        public bool kartOwned;
        /// <summary>The "how it works" pop-ups already shown this run.</summary>
        public List<string> briefingsSeen = new List<string>();

        // The world
        /// <summary>Things in the level that changed for good: "kind|path" (a task done, a stone broken, a barrel smashed).</summary>
        public List<string> world = new List<string>();

        public bool HasFlag(string flag) => flags.Contains(flag);

        public void SetFlag(string flag, bool on)
        {
            if (on && !flags.Contains(flag)) flags.Add(flag);
            else if (!on) flags.Remove(flag);
        }

        public void Set(string key, string value)
        {
            int index = keys.IndexOf(key);
            if (index >= 0) values[index] = value;
            else
            {
                keys.Add(key);
                values.Add(value);
            }
        }

        public void Set(string key, int value) => Set(key, value.ToString(System.Globalization.CultureInfo.InvariantCulture));
        public void Set(string key, float value) => Set(key, value.ToString("R", System.Globalization.CultureInfo.InvariantCulture));

        public string Get(string key, string fallback = null)
        {
            int index = keys.IndexOf(key);
            return index >= 0 && index < values.Count ? values[index] : fallback;
        }

        public int GetInt(string key, int fallback = 0) =>
            int.TryParse(Get(key), System.Globalization.NumberStyles.Integer, System.Globalization.CultureInfo.InvariantCulture, out int value) ? value : fallback;

        public float GetFloat(string key, float fallback = 0f) =>
            float.TryParse(Get(key), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float value) ? value : fallback;

        public DateTime SavedLocal => new DateTime(Math.Max(0L, savedTicks), DateTimeKind.Utc).ToLocalTime();
    }

    /// <summary>
    /// A playable level that can be saved and restored: each island's story (Crash Meadow, the Crystal Caves, the
    /// Mudlands, the Desert Dunes, the Wasteland). The story adds a <see cref="SignalLost.SaveLoad.SaveLevel"/> to itself
    /// at Start, which does everything every island shares (the pockets, health, where you stood, the run's progress,
    /// the world's broken and finished things, autosaves, the fight check); the story only adds its own part.
    /// </summary>
    public interface ISaveableLevel
    {
        /// <summary>The island's name for the slot list ("Crash Meadow").</summary>
        string Place { get; }

        /// <summary>False (with a reason for the player) while this step can't be saved, e.g. a cutscene or a timed task.</summary>
        bool CanSaveStep(out string reason);

        /// <summary>Fills in the story's part of a save: stage, label, and its progress inside the step.</summary>
        void Capture(SaveData data);

        /// <summary>
        /// Puts the story's part back, behind the loading screen: the world for the saved step and the step itself.
        /// Runs after the pockets, the run's progress and the world's broken and finished things are back; the player
        /// is put where they stood afterwards.
        /// </summary>
        IEnumerator Restore(SaveData data);
    }

    /// <summary>
    /// Save and load (10-24; the whole game 12-07): three save slots, autosaves at quest milestones, purchases and
    /// pickups, and manual saves from the pause menu anywhere outside combat. A save keeps where the player stood, the
    /// pockets, and progress inside the current step (enemies already beaten stay beaten), so loading never hands out the
    /// same loot twice. A fight in progress cannot be saved; an autosave that falls during one waits until it is over
    /// (<see cref="Tick"/>). Slots are JSON files in the player's data folder (<c>signal_lost_save_1.json</c> to <c>_3</c>).
    /// The camp's trophies (<see cref="CampSave"/>), the recovered ship parts and stage progress are part of each slot.
    ///
    /// Between islands (12-07) the pockets go along on the boat (<see cref="SignalLost.SaveLoad.SaveRuntime"/>).
    /// </summary>
    public static class SaveGame
    {
        public const int SlotCount = 3;

        private static SignalLost.SaveLoad.SaveLevel level;
        private static SaveData pending;
        private static bool autosaveWaiting;
        private static float nextWaitingCheck;
        private static readonly SaveData[] cache = new SaveData[SlotCount + 1];
        private static readonly bool[] cached = new bool[SlotCount + 1];

        /// <summary>The slot this play session saves into (1-3), or 0 if none was chosen yet (e.g. Play pressed in a level).</summary>
        public static int ActiveSlot { get; private set; }

        /// <summary>Raised after a save is written. Arguments: slot, whether it was an autosave.</summary>
        public static event Action<int, bool> Saved;

        /// <summary>True from Continue / Load Game until the loaded level has put the save back.</summary>
        public static bool Loading => pending != null || (level != null && level.Restoring);

        /// <summary>A level that can be saved is open (an island, not the title screen or a test scene).</summary>
        public static bool HasLevel => level != null;

        public static string PathFor(int slot) => Path.Combine(Application.persistentDataPath, $"signal_lost_save_{slot}.json");

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            level = null;
            pending = null;
            autosaveWaiting = false;
            nextWaitingCheck = 0f;
            ActiveSlot = 0;
            Saved = null;
            Array.Clear(cache, 0, cache.Length);
            Array.Clear(cached, 0, cached.Length);
        }

        // ---------- Levels ----------

        public static void Register(SignalLost.SaveLoad.SaveLevel saveable)
        {
            level = saveable;
            autosaveWaiting = false;
        }

        public static void Unregister(SignalLost.SaveLoad.SaveLevel saveable)
        {
            if (level != saveable) return;
            level = null;
            autosaveWaiting = false;
        }

        /// <summary>Whether the pause menu's Save Game can save right now, and if not, why.</summary>
        public static bool CanSaveNow(out string reason)
        {
            if (level == null)
            {
                reason = "This area can't be saved.";
                return false;
            }
            return level.CanSave(out reason);
        }

        /// <summary>
        /// The save to restore, if the scene was loaded from one (Continue or Load Game), and only once. Levels call
        /// this in Start; a null result means start the level fresh.
        /// </summary>
        public static SaveData TakePending()
        {
            SaveData data = pending;
            if (data == null || data.scene != SceneManager.GetActiveScene().name) return null;
            pending = null;
            return data;
        }

        /// <summary>The save that is about to be put back, without taking it (the boat-carry skips its pockets).</summary>
        public static SaveData Pending => pending;

        /// <summary>Drops a load nobody took (its scene had no saveable level).</summary>
        public static void DropPending() => pending = null;

        // ---------- Slots ----------

        /// <summary>The save in a slot, or null if it is empty or unreadable.</summary>
        public static SaveData Peek(int slot)
        {
            if (slot < 1 || slot > SlotCount) return null;
            if (cached[slot]) return cache[slot];
            cached[slot] = true;
            cache[slot] = null;
            try
            {
                string path = PathFor(slot);
                if (File.Exists(path))
                {
                    SaveData data = JsonUtility.FromJson<SaveData>(File.ReadAllText(path));
                    if (data != null && !string.IsNullOrEmpty(data.scene)) cache[slot] = data;
                }
            }
            catch (Exception exception)
            {
                Debug.LogWarning($"Could not read save slot {slot}. " + exception.Message);
            }
            return cache[slot];
        }

        public static bool HasSave(int slot) => Peek(slot) != null;

        /// <summary>The most recently saved slot (for Continue), or 0 if there are no saves.</summary>
        public static int MostRecentSlot
        {
            get
            {
                int best = 0;
                long bestTicks = long.MinValue;
                for (int slot = 1; slot <= SlotCount; slot++)
                {
                    SaveData data = Peek(slot);
                    if (data == null || data.savedTicks <= bestTicks) continue;
                    best = slot;
                    bestTicks = data.savedTicks;
                }
                return best;
            }
        }

        public static void Delete(int slot)
        {
            if (slot < 1 || slot > SlotCount) return;
            try { if (File.Exists(PathFor(slot))) File.Delete(PathFor(slot)); }
            catch (Exception exception) { Debug.LogWarning($"Could not delete save slot {slot}. " + exception.Message); }
            cached[slot] = true;
            cache[slot] = null;
        }

        /// <summary>Forgets the cached copies, so the next <see cref="Peek"/> reads the files again (tests).</summary>
        public static void Reread()
        {
            Array.Clear(cache, 0, cache.Length);
            Array.Clear(cached, 0, cached.Length);
        }

        // ---------- Saving ----------

        /// <summary>Saves the current game into a slot, which becomes the active slot. Returns false if it could not.</summary>
        public static bool SaveTo(int slot, bool autosave = false)
        {
            if (slot < 1 || slot > SlotCount || level == null) return false;
            if (!level.CanSave(out _)) return false;
            SaveData data = Capture();
            if (data == null) return false;
            if (slot == ActiveSlot || ActiveSlot == 0) autosaveWaiting = false; // this save covers it
            if (!Write(slot, data)) return false;
            ActiveSlot = slot;
            Saved?.Invoke(slot, autosave);
            return true;
        }

        /// <summary>What a save made right now would hold (null where there's no level). Tests compare these.</summary>
        public static SaveData Capture()
        {
            if (level == null) return null;
            var data = new SaveData { savedTicks = DateTime.UtcNow.Ticks };
            level.Capture(data);
            if (string.IsNullOrEmpty(data.scene)) data.scene = SceneManager.GetActiveScene().name;
            return data;
        }

        private static bool Write(int slot, SaveData data)
        {
            try
            {
                // Write to a temporary file first, so a crash mid-write never leaves a broken slot.
                string path = PathFor(slot), temporary = path + ".tmp";
                File.WriteAllText(temporary, JsonUtility.ToJson(data, true));
                if (File.Exists(path)) File.Delete(path);
                File.Move(temporary, path);
            }
            catch (Exception exception)
            {
                Debug.LogWarning($"Could not write save slot {slot}. " + exception.Message);
                return false;
            }
            cached[slot] = true;
            cache[slot] = data;
            return true;
        }

        /// <summary>
        /// Saves into the active slot, if there is one. If the level can't save right now (a fight, mid-jump), the
        /// autosave waits and happens as soon as it can (<see cref="Tick"/>).
        /// </summary>
        public static void Autosave()
        {
            if (ActiveSlot <= 0 || level == null || level.Restoring) return;
            if (level.CanSave(out _)) { autosaveWaiting = false; SaveTo(ActiveSlot, true); }
            else autosaveWaiting = true;
        }

        /// <summary>True while an autosave is waiting for a fight to end.</summary>
        public static bool AutosaveWaiting => autosaveWaiting;

        /// <summary>Levels call this every frame: it writes a waiting autosave once saving is allowed again.</summary>
        public static void Tick()
        {
            if (!autosaveWaiting || level == null || Time.unscaledTime < nextWaitingCheck) return;
            nextWaitingCheck = Time.unscaledTime + 0.5f; // the combat check looks through the scene
            if (!level.CanSave(out _)) return;
            autosaveWaiting = false;
            SaveTo(ActiveSlot, true);
        }

        /// <summary>The run's progress that lives outside the level (the same on every island).</summary>
        internal static void CaptureRun(SaveData data)
        {
            PlayerInventory inventory = PlayerInventory.Current;
            if (inventory != null) CapturePockets(data, inventory);
            ShipPartDrop.CaptureRecovered(data.partNames, data.partStages);
            StageProgress.Capture(data.clearedStages, data.unlockedStages, data.mainParts);
            CampSave.Capture(data);
            data.runFlags.AddRange(SignalLost.Mudlands.MudlandsProgress.CaptureFlags());
            data.kartOwned = SignalLost.Story.KartGarage.OwnedThisSession;
            SignalLost.UI.MechanicBriefing.CaptureSeen(data.briefingsSeen);
            data.playSeconds = SignalLost.SaveLoad.SaveRuntime.PlaySeconds;
        }

        internal static void CapturePockets(SaveData data, PlayerInventory inventory)
        {
            data.items.Clear();
            data.scrap.Clear();
            data.upgrades.Clear();
            data.supplyIds.Clear();
            data.supplyCounts.Clear();
            data.keyItems.Clear();
            foreach (PlayerItem item in inventory.Items) data.items.Add(item.ToString());
            foreach (ScrapType type in ScrapInfo.All) data.scrap.Add(inventory.Scrap(type));
            data.upgrades.AddRange(inventory.Upgrades);
            foreach (KeyValuePair<string, int> supply in inventory.Supplies)
            {
                if (supply.Value <= 0) continue;
                data.supplyIds.Add(supply.Key);
                data.supplyCounts.Add(supply.Value);
            }
            data.keyItems.AddRange(inventory.KeyItems);
        }

        // ---------- Starting and loading ----------

        /// <summary>
        /// New Game in a slot: clears that slot and everything carried between scenes, then plays the opening (the
        /// Prologue, which loads the first level). The first autosave fills the slot again.
        /// </summary>
        public static void StartNew(int slot)
        {
            Delete(slot);
            ActiveSlot = slot;
            pending = null;
            ResetRun();
            string first = Application.CanStreamedLevelBeLoaded(SignalLost.Core.SceneNames.Prologue)
                ? SignalLost.Core.SceneNames.Prologue : SignalLost.Core.SceneNames.FirstLevel;
            Time.timeScale = 1f;
            SceneManager.LoadScene(first);
        }

        /// <summary>Loads a slot: restores the progress carried between scenes, then the saved scene, which restores the rest.</summary>
        public static bool Load(int slot)
        {
            SaveData data = Peek(slot);
            if (data == null) return false;
            if (data.version > SaveData.CurrentVersion)
                Debug.LogWarning($"Save slot {slot} is from a newer version of the game; loading it anyway.");
            if (!Application.CanStreamedLevelBeLoaded(data.scene))
            {
                Debug.LogWarning($"Save slot {slot} is in the scene \"{data.scene}\", which isn't in the build.");
                return false;
            }
            ActiveSlot = slot;
            pending = data;
            RestoreRun(data);
            Time.timeScale = 1f;
            // Black until the level has put the save back (SaveLevel fades in).
            SignalLost.UI.ScreenFade.Instance.SetCaption("Loading...", SignalLost.UI.SaveSlotPanel.Describe(data));
            SignalLost.UI.ScreenFade.Instance.Set(1f);
            SceneManager.LoadScene(data.scene);
            return true;
        }

        /// <summary>The run's progress back as the save had it (before its scene loads).</summary>
        private static void RestoreRun(SaveData data)
        {
            SignalLost.SaveLoad.SaveRuntime.ForgetCarried();
            ShipPartDrop.RestoreRecovered(data.partNames, data.partStages);
            StageProgress.Restore(data.clearedStages, data.unlockedStages, data.mainParts);
            CampSave.Restore(data);
            SignalLost.Mudlands.MudlandsProgress.RestoreFlags(data.runFlags);
            SignalLost.Story.KartGarage.OwnedThisSession = data.kartOwned;
            SignalLost.UI.MechanicBriefing.RestoreSeen(data.briefingsSeen);
            SignalLost.SaveLoad.SaveRuntime.PlaySeconds = Mathf.Max(data.playSeconds, data.tutorialSeconds);
        }

        /// <summary>A fresh run: no parts, no stages, an empty camp, nothing carried.</summary>
        public static void ResetRun()
        {
            ShipPartDrop.RestoreRecovered(null, null);
            StageProgress.Restore(null, null, null);
            CampSave.Clear();
            SignalLost.Mudlands.MudlandsProgress.RestoreFlags(null);
            SignalLost.Story.KartGarage.OwnedThisSession = false;
            SignalLost.UI.MechanicBriefing.RestoreSeen(null);
            SignalLost.SaveLoad.SaveRuntime.ForgetCarried();
            SignalLost.SaveLoad.SaveRuntime.PlaySeconds = 0f;
        }

        /// <summary>
        /// Puts the player's health and drinks back as they were (call after upgrades are applied, since they change
        /// max health and how many drinks fit). Saves from before these were kept leave the player fresh.
        /// </summary>
        public static void RestorePlayerState(SaveData data, PlayerInventory inventory)
        {
            if (data == null || inventory == null) return;
            if (data.health > 0f && inventory.TryGetComponent(out Health playerHealth)) playerHealth.SetCurrent(data.health);
            if (inventory.TryGetComponent(out PlayerFlask flask)) flask.RestoreStacks(data.drinks, data.drinkSecondsLeft);
        }

        /// <summary>Puts back the scrap that was lying on the ground, where it lay (it drops into place).</summary>
        public static void RestoreDroppedScrap(SaveData data)
        {
            if (data == null) return;
            for (int i = 0; i < data.droppedScrap.Count && i < data.droppedAt.Count; i++)
                if (Enum.TryParse(data.droppedScrap[i], out ScrapType type))
                    ScrapPickup.Spawn(type, data.droppedAt[i] + Vector3.up * 0.2f, Vector3.zero);
        }

        /// <summary>
        /// Puts a save's pockets back on the player: gear, scrap, upgrades, supplies and key items. The level then
        /// re-applies upgrades and refreshes the gear in hand.
        /// </summary>
        public static void RestorePockets(SaveData data, PlayerInventory inventory)
        {
            if (data == null || inventory == null) return;
            var items = new List<PlayerItem>();
            foreach (string name in data.items)
                if (Enum.TryParse(name, out PlayerItem item)) items.Add(item);
            var supplies = new Dictionary<string, int>();
            for (int i = 0; i < data.supplyIds.Count && i < data.supplyCounts.Count; i++) supplies[data.supplyIds[i]] = data.supplyCounts[i];
            inventory.Restore(items, data.scrap, data.upgrades, supplies, data.keyItems);
        }
    }
}
