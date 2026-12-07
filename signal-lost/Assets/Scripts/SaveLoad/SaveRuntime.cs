using SignalLost.Combat;
using SignalLost.Inventory;
using SignalLost.Player;
using SignalLost.Progression;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SignalLost.SaveLoad
{
    /// <summary>
    /// Save and load's helper that lives for the whole run (12-07). It sets itself up when the game starts; nothing to
    /// put in a scene.
    /// <list type="bullet">
    /// <item><b>The pockets go along on the boat:</b> it keeps a copy of the player's pockets (gear, scrap, upgrades,
    /// supplies, key items) up to date, and when the next island's scene loads (the voyage, the worm's lair, any scene
    /// change that isn't a loaded save or the title screen) it puts them on that island's player. New Game, the title
    /// screen, a loaded save and the developer menu's jumps start from empty pockets instead.</item>
    /// <item><b>Time played</b> over the whole run, for the slot list.</item>
    /// <item><b>The last moment of combat:</b> the player hit by an enemy, or a creature near the player hit, so a save
    /// can wait until a fight is really over.</item>
    /// </list>
    /// </summary>
    [AddComponentMenu("")]
    public sealed class SaveRuntime : MonoBehaviour
    {
        /// <summary>A hit this close to the player counts as a fight going on.</summary>
        public const float FightRadius = 30f;

        private static SaveRuntime instance;
        private static SaveData carried;
        private static string carriedFrom;
        private static bool dirty, wasLoading;
        private static PlayerInventory watched;

        /// <summary>Seconds played over the whole run (every island), counted while a level can be saved and the game isn't paused.</summary>
        public static float PlaySeconds { get; set; }

        /// <summary>When combat last touched the player (Time.time), or -infinity.</summary>
        public static float LastCombat { get; private set; } = float.NegativeInfinity;

        /// <summary>True when the next island will get the pockets of the one before (tests).</summary>
        public static bool Carrying => carried != null;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            instance = null;
            carried = null;
            carriedFrom = null;
            dirty = wasLoading = false;
            watched = null;
            PlaySeconds = 0f;
            LastCombat = float.NegativeInfinity;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Install()
        {
            if (instance != null) return;
            instance = new GameObject("Save Runtime").AddComponent<SaveRuntime>();
            DontDestroyOnLoad(instance.gameObject);
        }

        /// <summary>Nothing goes along to the next scene (New Game, a loaded save, the developer menu's jumps).</summary>
        public static void ForgetCarried()
        {
            carried = null;
            carriedFrom = null;
            dirty = false;
        }

        /// <summary>Counts a fight as going on right now (the level's own checks can add to the combat clock).</summary>
        public static void MarkCombat() => LastCombat = Time.time;

        private void OnEnable()
        {
            SceneManager.sceneLoaded += OnSceneLoaded;
            Health.AnyDamaged += OnAnyDamaged;
        }

        private void OnDisable()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            Health.AnyDamaged -= OnAnyDamaged;
            Watch(null);
        }

        private void Update()
        {
            if (Time.timeScale > 0f && SaveGame.HasLevel && !SaveGame.Loading) PlaySeconds += Time.unscaledDeltaTime;
            if (PlayerInventory.Current != watched) Watch(PlayerInventory.Current);
        }

        private void LateUpdate()
        {
            // While a save is being put back the pockets aren't play's; once it's back, they are the run's again.
            if (SaveGame.Loading) { wasLoading = true; return; }
            if (wasLoading) { wasLoading = false; dirty = true; }
            if (!dirty || watched == null) return;
            dirty = false;
            carried ??= new SaveData();
            SaveGame.CapturePockets(carried, watched);
            carriedFrom = watched.gameObject.scene.name;
        }

        // ---------- The pockets on the boat ----------

        private static void Watch(PlayerInventory pockets)
        {
            if (watched != null)
            {
                watched.Changed -= MarkDirty;
                watched.ScrapChanged -= OnScrap;
                watched.ItemAdded -= OnItem;
            }
            watched = pockets;
            if (watched == null) return;
            watched.Changed += MarkDirty;
            watched.ScrapChanged += OnScrap;
            watched.ItemAdded += OnItem;
            dirty = true;
        }

        private static void MarkDirty() => dirty = true;
        private static void OnScrap(ScrapType type, int change, int total) => dirty = true;
        private static void OnItem(PlayerItem item) => dirty = true;

        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (mode != LoadSceneMode.Single) return;
            if (SaveGame.Pending != null && SaveGame.Pending.scene != scene.name) SaveGame.DropPending();
            if (scene.name == SignalLost.Core.SceneNames.MainMenu)
            {
                ForgetCarried();
                return;
            }
            PlayerInventory pockets = FindPockets(scene);
            if (watched != null && watched != pockets) Watch(null);
            if (SaveGame.Pending != null && SaveGame.Pending.scene == scene.name)
            {
                instance.StartCoroutine(instance.Watchdog(scene.name)); // the save brings its own pockets
                return;
            }
            // Only island to island (test scenes keep their own set-ups).
            if (carried == null || pockets == null || StageSkip.IndexOfScene(scene.name) < 0 || StageSkip.IndexOfScene(carriedFrom) < 0) return;
            SaveData bring = carried;
            SaveGame.RestorePockets(bring, pockets);
            // Upgrades and gear in hand, and a fresh start on health after the crossing.
            if (pockets.TryGetComponent(out PlayerUpgrades upgrades)) upgrades.Apply();
            if (pockets.TryGetComponent(out PlayerGear gear)) gear.Sync();
            if (pockets.TryGetComponent(out Health health)) health.Restore();
            Watch(pockets);
        }

        // A save whose scene has no saveable level (a story missing from it): don't stay black and "loading" for ever.
        private System.Collections.IEnumerator Watchdog(string scene)
        {
            for (int i = 0; i < 10; i++) yield return null;
            if (SaveGame.Pending == null || SaveGame.Pending.scene != scene) yield break;
            Debug.LogWarning($"The save for \"{scene}\" wasn't put back: the scene has no saveable story. Starting it fresh.");
            SaveGame.DropPending();
            SignalLost.UI.ScreenFade.Instance.SetCaption("");
            SignalLost.UI.ScreenFade.Instance.Set(0f);
        }

        private static PlayerInventory FindPockets(Scene scene)
        {
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                PlayerInventory found = root.GetComponentInChildren<PlayerInventory>(true);
                if (found != null && found.GetComponent<PlayerLife>() != null) return found;
            }
            return null;
        }

        // ---------- Combat ----------

        private static void OnAnyDamaged(Health victim, float amount, GameObject source)
        {
            if (amount <= 0f || victim == null) return;
            PlayerLife player = PlayerInventory.Current != null ? PlayerInventory.Current.GetComponent<PlayerLife>() : null;
            if (player == null) return;
            if (victim.transform == player.transform || victim.transform.IsChildOf(player.transform))
            {
                // Campfires, drowning and the worm lair's crush aren't fights.
                if (source == null || source.GetComponentInParent<PlayerDamageZone>() != null ||
                    source.GetComponentInParent<SignalLost.World.Ocean>() != null ||
                    source.GetComponentInParent<SignalLost.World.WormLair>() != null) return;
                LastCombat = Time.time;
                return;
            }
            // Smashing barrels and crates, the training dummy and the cracked stones aren't fights either.
            if (victim.GetComponentInParent<SignalLost.Mudlands.Destructible>() != null ||
                victim.GetComponentInParent<TrainingDummy>() != null ||
                victim.GetComponentInParent<SignalLost.Story.PunchPost>() != null) return;
            if (Vector3.Distance(victim.transform.position, player.transform.position) < FightRadius) LastCombat = Time.time;
        }
    }
}
