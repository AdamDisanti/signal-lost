using System.Collections.Generic;
using SignalLost.Combat;
using SignalLost.Core;
using SignalLost.Effects;
using SignalLost.Enemies;
using SignalLost.Enemies.Meadow;
using SignalLost.NPC;
using SignalLost.Player;
using SignalLost.Progression;
using SignalLost.Scanner;
using SignalLost.Story;
using SignalLost.UI;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace SignalLost.Audio
{
    /// <summary>
    /// Starts itself when the game runs (no scene setup needed) and adds sound to whatever is in the current scene:
    /// <list type="bullet">
    /// <item>a background ambience loop chosen by scene name, and the title screen's music (looping seamlessly);</item>
    /// <item>quiet camp music near Cavendish (at each camp and on the boat), which fades out in fights;</item>
    /// <item>fight music while enemies are after the player or a boss is engaged, and the final boss music in the Wasteland
    /// fight (it replaces the fight music there);</item>
    /// <item><see cref="PlayerAudio"/> on the player and <see cref="CreatureAudio"/> on every hermit crab;</item>
    /// <item>crackling loops on fires, a fizzing loop on electrical fires and sparks, lapping water at the pond;</item>
    /// <item>hover/click sounds on every UI button, open/close sounds for menus, a cha-ching when the shop opens;</item>
    /// <item>a quest chime on each tutorial stage and a fanfare when a main ship part is recovered;</item>
    /// <item>a nicer ping for the scanner's beeps.</item>
    /// </list>
    /// Scenes are re-checked every second, so things spawned later (cousins, buttons, fires) get sound too.
    /// Doesn't run in batch mode, so automated smoke tests are unaffected.
    /// </summary>
    [DefaultExecutionOrder(1000)]
    public sealed class SoundDirector : MonoBehaviour
    {
        public static SoundDirector Instance { get; private set; }

        private const float AmbienceVolume = 0.22f;
        private const float MusicLevel = 0.8f;

        // Camp music: plays quietly while the player is near Cavendish (he's at every camp, and rides the boat), never in a fight.
        private const string CampTrack = "signal_lost_campgrounds";
        /// <summary>Camp music volume before the Music slider. Kept low so it sits in the background.</summary>
        private const float CampMusicLevel = 0.3f;
        /// <summary>Full volume within CampNear metres of Cavendish, fading to silent at CampFar.</summary>
        private const float CampNear = 18f, CampFar = 30f;
        /// <summary>Seconds to fade out (quick, so a fight cuts it) and back in (slow, so it drifts back).</summary>
        private const float CampFadeOut = 1.5f, CampFadeIn = 5f;

        // Fight music: plays while an enemy is after the player (they're inside its attack range), a boss is engaged, or
        // there was real combat damage a moment ago. The final boss track replaces it during the Wasteland fight.
        private const string FightTrack = "signal_lost_fight";
        private const string BossTrack = "signal_lost_final_boss";
        /// <summary>Volume before the Music slider. Louder than the camp music, but still under the game's sounds.</summary>
        private const float FightMusicLevel = 0.5f, BossMusicLevel = 0.6f;
        /// <summary>Combat damage to the player, or to a creature this close to them, counts as fighting.</summary>
        private const float FightRadius = 30f;
        /// <summary>A hit keeps the fight going this long, even with no enemy chasing.</summary>
        private const float HitCounts = 3f;
        /// <summary>The fight music stays this long after the fight seems over (so a short lull doesn't cut it).</summary>
        private const float FightHold = 5f;
        private const float FightFadeIn = 0.8f, FightFadeOut = 3f, BossFadeIn = 1.5f, BossFadeOut = 4f;
        /// <summary>After this long silent, the fight tracks start from the top again; a shorter break resumes them.</summary>
        private const float FightRestartAfter = 20f;

        private SfxLoop ambience;
        // The boat: water against the hull and the odd creak for the whole voyage, boarding to landing.
        private SfxLoop boatWater;
        private float nextCreak;
        private AudioSource music;
        private MusicLayer camp, fight, boss;
        private float lastHit = float.NegativeInfinity, lastFightSeen = float.NegativeInfinity;
        private Transform player;
        private readonly List<Component> enemies = new List<Component>();
        private SignalLost.Enemies.Desert.Coreworm coreworm;
        private SignalLost.Finale.FinaleEncounter finale;
        private readonly List<Transform> cavendishes = new List<Transform>();
        private float sceneStarted, nextScan;
        private bool menusWereOpen, shopWasOpen;
        private TutorialStory story;
        private readonly HashSet<Object> hooked = new HashSet<Object>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Boot()
        {
            if (Application.isBatchMode || Instance != null) return;
            var go = new GameObject("Signal Lost Audio");
            DontDestroyOnLoad(go);
            go.AddComponent<SoundDirector>();
        }

        private void Awake()
        {
            Instance = this;
            Sfx.SetRoot(transform);
            ambience = Sfx.AddLoop(gameObject, "amb_meadow", AmbienceVolume, false, bus: SoundBus.Ambience, childName: "Ambience");
            boatWater = Sfx.AddLoop(gameObject, "water_lap", 0.4f, false, childName: "Boat Water");
            if (boatWater != null) boatWater.Level = 0f;
            // Music: one 2D track, looped sample-accurately (the clip is imported uncompressed so the loop has no gap).
            music = new GameObject("Music").AddComponent<AudioSource>();
            music.transform.SetParent(transform, false);
            music.loop = true;
            music.playOnAwake = false;
            music.spatialBlend = 0f;
            music.ignoreListenerPause = true;
            // Music always keeps its voice. At the default priority (128, the same as every world sound) Unity drops it
            // first when the scene runs short of voices, because it's quiet, and it came and went with the scanner's
            // beeps (12-07).
            music.priority = MusicLayer.Priority;
            // Camp, fight and final boss music: more 2D loops that fade in and out. The camp music always picks up where it
            // left off; the fight tracks start from the top again after a long break.
            camp = new MusicLayer(transform, "Camp Music", CampTrack, CampMusicLevel, float.PositiveInfinity);
            fight = new MusicLayer(transform, "Fight Music", FightTrack, FightMusicLevel, FightRestartAfter);
            boss = new MusicLayer(transform, "Final Boss Music", BossTrack, BossMusicLevel, FightRestartAfter);
            Health.AnyDamaged += OnAnyDamaged;
            SceneManager.sceneLoaded += OnSceneLoaded;
            StageProgress.MainPartRecovered += OnMainPartRecovered;
            SetUpScene(SceneManager.GetActiveScene());
        }

        private void OnDestroy()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            StageProgress.MainPartRecovered -= OnMainPartRecovered;
            Health.AnyDamaged -= OnAnyDamaged;
            if (story != null) story.StageChanged -= OnStageChanged;
            if (Instance == this) Instance = null;
        }

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (mode == LoadSceneMode.Single) SetUpScene(scene);
        }

        private void SetUpScene(Scene scene)
        {
            sceneStarted = Time.unscaledTime;
            nextScan = 0f;
            hooked.Clear();
            if (story != null) story.StageChanged -= OnStageChanged;
            story = null;
            player = null;
            cavendishes.Clear();
            enemies.Clear();
            coreworm = null;
            finale = null;
            lastHit = lastFightSeen = float.NegativeInfinity;
            camp.Cut();
            fight.Cut();
            boss.Cut();

            string track = MusicFor(scene.name);
            AudioClip clip = track != null ? Sfx.Clip(track) : null;
            if (clip != music.clip || (clip != null && !music.isPlaying))
            {
                music.Stop();
                music.clip = clip;
                if (clip != null) music.Play();
            }

            string bed = AmbienceFor(scene.name);
            if (ambience != null)
            {
                ambience.gameObject.SetActive(bed != null);
                if (bed != null) ambience.SetClip(bed);
                ambience.Level = 0f; // fades in
            }
        }

        /// <summary>Music per scene (follows the Music slider). Only the title screen has a track so far.</summary>
        private static string MusicFor(string sceneName) =>
            sceneName.ToLowerInvariant().Contains("mainmenu") ? "Signal lost main menu music" : null;

        /// <summary>Background loop per scene. Add a line here for new levels; test scenes stay quiet.</summary>
        private static string AmbienceFor(string sceneName)
        {
            string name = sceneName.ToLowerInvariant();
            if (name.Contains("desert")) return "amb_desert";
            if (name.Contains("mudlands")) return "amb_swamp";
            if (name.Contains("crystalcaves")) return "amb_cave";
            if (name.Contains("wasteland")) return "amb_wasteland";
            if (name.Contains("tutorial")) return "amb_meadow"; // the title screen has music instead
            if (name.Contains("sandbox")) return "amb_wind";
            return null;
        }

        private void Update()
        {
            if (ambience != null) ambience.Level = Mathf.MoveTowards(ambience.Level, 1f, Time.unscaledDeltaTime / 2.5f);
            if (music != null) music.volume = MusicLevel * GameSettings.MusicVolume;
            UpdateGameMusic();
            UpdateBoat();
            if (Time.unscaledTime >= nextScan)
            {
                // Every second at first, then every 3 s (scanning is cheap but not free in big scenes).
                nextScan = Time.unscaledTime + (Time.unscaledTime - sceneStarted < 6f ? 1f : 3f);
                Scan();
            }
            UpdateMenus();
        }

        // ---------- Finding things to add sound to ----------

        private int scans;

        private void Scan()
        {
            // 12-06 optimisation pass: the sweeps over every renderer and particle system only add sound to
            // scenery that has newly appeared, so after a scene's first seconds they run on every fourth scan (~12 s),
            // not every 3 s, where they were a regular hitch in the big scenes.
            bool sweep = Time.unscaledTime - sceneStarted < 6f || scans++ % 4 == 0;
            var fps = FindAnyObjectByType<FirstPersonController>();
            if (fps != null && fps.GetComponent<PlayerAudio>() == null) fps.gameObject.AddComponent<PlayerAudio>();
            player = fps != null ? fps.transform : null;

            cavendishes.Clear();
            foreach (NpcActor npc in FindObjectsByType<NpcActor>())
                if (npc.Kind == NpcActor.Role.Cavendish) cavendishes.Add(npc.transform);

            // Enemies that attack anyone inside their territory (for the fight music).
            enemies.Clear();
            enemies.AddRange(FindObjectsByType<SignalLost.Enemies.Desert.DesertFodder>()); // also every boss and mini-boss
            enemies.AddRange(FindObjectsByType<HermitCrab>());
            enemies.AddRange(FindObjectsByType<MortarFrog>());
            coreworm = FindAnyObjectByType<SignalLost.Enemies.Desert.Coreworm>();
            finale = FindAnyObjectByType<SignalLost.Finale.FinaleEncounter>();

            foreach (HermitCrab crab in FindObjectsByType<HermitCrab>(FindObjectsInactive.Include))
                if (crab.GetComponent<CreatureAudio>() == null) crab.gameObject.AddComponent<CreatureAudio>();

            foreach (ChiefToad toad in FindObjectsByType<ChiefToad>(FindObjectsInactive.Include))
                if (toad.GetComponent<ToadAudio>() == null) toad.gameObject.AddComponent<ToadAudio>();

            foreach (MerchantCrab merchant in FindObjectsByType<MerchantCrab>(FindObjectsInactive.Include))
                if (Hook(merchant)) merchant.ArrivedHome += () => Sfx.PlayAt("shop_bell", merchant.transform.position, 0.7f, 1f, 30f);

            if (story == null)
            {
                story = FindAnyObjectByType<TutorialStory>();
                if (story != null) story.StageChanged += OnStageChanged;
            }

            AddFireSounds(sweep);
            if (sweep) AddWaterSounds();

            // The scanner's own beep is a plain generated tone; swap in the ping. Its timing, pitch and volume logic stay.
            foreach (ScannerAudioFeedback feedback in FindObjectsByType<ScannerAudioFeedback>(FindObjectsInactive.Include))
            {
                var source = feedback.GetComponent<AudioSource>();
                if (source != null && source.clip != null && source.clip.name == "ScannerBeep") source.clip = Sfx.Clip("scanner_ping");
            }

            foreach (Selectable selectable in FindObjectsByType<Selectable>(FindObjectsInactive.Include))
                if (selectable.GetComponent<UiSoundHook>() == null) selectable.gameObject.AddComponent<UiSoundHook>();
        }

        /// <summary>True the first time an object is seen this scene.</summary>
        private bool Hook(Object target) => target != null && hooked.Add(target);

        private void AddFireSounds(bool sweep)
        {
            // Particle fires placed by the level builders: "Campfire", "Reactor Bay Fire", "Trench Fire 3", "Cockpit Sparks"...
            ParticleSystem[] all = sweep ? FindObjectsByType<ParticleSystem>() : System.Array.Empty<ParticleSystem>();
            foreach (ParticleSystem particles in all)
            {
                Transform effect = particles.transform.parent;
                if (effect == null) continue;
                string name = effect.name;
                if (effect.GetComponent<FireEffect>() != null) continue; // handled below
                bool fire = name.Contains("Fire") || name.Contains("fire");
                bool sparks = name.Contains("Spark");
                if ((!fire && !sparks) || !Hook(effect)) continue;

                bool campfire = name.Contains("Campfire");
                bool small = name.Contains("Trench"); // the little fires along the crash trench
                // Only the main fires fizz, so a cluster of fires doesn't stack into a wall of zaps.
                bool fizz = sparks || name.Contains("Bay");
                if (!sparks)
                    Sfx.AddLoop(effect.gameObject, "fire_crackle", campfire ? 0.5f : small ? 0.25f : 0.4f, true, 1f,
                        campfire ? 20f : small ? 18f : 32f, childName: "Fire Sound");
                if (fizz) Sfx.AddLoop(effect.gameObject, "electric_sizzle", 0.18f, true, 1f, 18f, childName: "Sizzle Sound");
            }

            // Fires spawned in fights (Burnout's thruster trails, Sludge's burning oil).
            foreach (FireEffect fire in FindObjectsByType<FireEffect>())
                if (Hook(fire) && fire.transform.Find("Fire Sound") == null) Sfx.AddLoop(fire.gameObject, "fire_crackle", 0.45f, true, 1f, Mathf.Max(14f, fire.Radius * 6f), childName: "Fire Sound");
        }

        private void AddWaterSounds()
        {
            foreach (Renderer renderer in FindObjectsByType<Renderer>())
            {
                if (!renderer.name.Contains("Pond Water") || !Hook(renderer)) continue;
                var anchor = new GameObject("Water Sound");
                anchor.transform.SetParent(renderer.transform, true);
                anchor.transform.position = renderer.bounds.center;
                float reach = Mathf.Max(renderer.bounds.extents.x, renderer.bounds.extents.z);
                Sfx.AddLoop(anchor, "water_lap", 0.5f, true, reach * 0.6f, reach + 25f, childName: "Lapping");
            }
        }

        // ---------- Music: camp, fights, final boss ----------

        private void UpdateGameMusic()
        {
            bool title = music != null && music.clip != null; // the title screen has its own track
            bool bossFight = !title && BossFightOn();
            bool fighting = !title && !bossFight && player != null && InFight();

            float near = 0f;
            if (!title && player != null)
            {
                float nearest = float.PositiveInfinity;
                foreach (Transform cavendish in cavendishes)
                    if (cavendish != null) nearest = Mathf.Min(nearest, Vector3.Distance(player.position, cavendish.position));
                near = Mathf.InverseLerp(CampFar, CampNear, nearest);
            }

            boss.Tick(bossFight ? 1f : 0f, BossFadeIn, BossFadeOut);
            fight.Tick(fighting ? 1f : 0f, FightFadeIn, FightFadeOut);
            camp.Tick(bossFight || fighting ? 0f : near, CampFadeIn, CampFadeOut);
        }

        /// <summary>The Wasteland final fight, from its intro until it's won.</summary>
        private bool BossFightOn() =>
            finale != null && (finale.Current == SignalLost.Finale.FinaleEncounter.State.Intro ||
                               finale.Current == SignalLost.Finale.FinaleEncounter.State.Fighting);

        /// <summary>An enemy is after the player, a boss is engaged, or there was combat damage a moment ago; held a few seconds.</summary>
        private bool InFight()
        {
            bool now = EnemyOnPlayer() || SignalLost.Enemies.Desert.MiniBossHud.AnyEngaged ||
                       (coreworm != null && coreworm.isActiveAndEnabled && coreworm.Fighting) || Time.time - lastHit < HitCounts;
            if (now) lastFightSeen = Time.time;
            return Time.time - lastFightSeen < FightHold;
        }

        /// <summary>True if the player is inside the territory of a living enemy (enemies attack anyone inside it).</summary>
        private bool EnemyOnPlayer()
        {
            Vector3 at = player.position;
            foreach (Component enemy in enemies)
            {
                if (enemy == null || !((Behaviour)enemy).isActiveAndEnabled) continue;
                Territory territory;
                switch (enemy)
                {
                    case SignalLost.Enemies.Desert.DesertFodder f when !f.IsDead: territory = f.Territory; break;
                    case HermitCrab c when !c.IsDead: territory = c.Territory; break;
                    case MortarFrog m when !m.IsDead: territory = m.Territory; break;
                    default: continue;
                }
                if (territory != null && territory.Contains(at)) return true;
            }
            return false;
        }

        /// <summary>Notes combat damage: to the player from anything but a hazard, or to a creature near them.</summary>
        private void OnAnyDamaged(Health victim, float amount, GameObject source)
        {
            if (amount <= 0f || victim == null || player == null) return;
            if (victim.transform == player || victim.transform.IsChildOf(player))
            {
                // Campfires, drowning and the worm lair's crush aren't fights.
                if (source == null || source.GetComponentInParent<PlayerDamageZone>() != null ||
                    source.GetComponentInParent<SignalLost.World.Ocean>() != null ||
                    source.GetComponentInParent<SignalLost.World.WormLair>() != null) return;
                lastHit = Time.time;
                return;
            }
            // Smashing barrels and crates and the training dummy aren't fights either.
            if (victim.GetComponentInParent<SignalLost.Mudlands.Destructible>() != null ||
                victim.GetComponentInParent<TrainingDummy>() != null) return;
            if (Vector3.Distance(victim.transform.position, player.position) < FightRadius) lastHit = Time.time;
        }

        // ---------- The boat ----------

        private void UpdateBoat()
        {
            bool sailing = SignalLost.World.IslandVoyage.InProgress;
            if (boatWater != null)
            {
                boatWater.Level = Mathf.MoveTowards(boatWater.Level, sailing ? 1f : 0f, Time.unscaledDeltaTime / 2f);
                if (boatWater.Source != null) boatWater.Source.pitch = 0.85f; // lower and steadier than the pond
            }
            if (!sailing || Time.timeScale == 0f)
            {
                nextCreak = Time.unscaledTime + Random.Range(1.5f, 3f);
                return;
            }
            if (Time.unscaledTime < nextCreak) return;
            nextCreak = Time.unscaledTime + Random.Range(3.5f, 7f);
            Sfx.Play(Random.value < 0.5f ? "boat_creak_1" : "boat_creak_2", 0.35f, Random.Range(0.9f, 1.1f));
        }

        // ---------- Menus ----------

        private void UpdateMenus()
        {
            bool shop = MerchantMenuUi.Current != null && MerchantMenuUi.Current.IsOpen;
            if (shop && !shopWasOpen) Sfx.Play("shop_chaching", 0.7f, 1f, SoundBus.Interface);
            shopWasOpen = shop;

            bool menus = UiMenus.AnyOpen;
            if (menus != menusWereOpen && Time.unscaledTime - sceneStarted > 0.5f && !(shop && menus))
                Sfx.Play(menus ? "ui_open" : "ui_close", 0.45f, 1f, SoundBus.Interface);
            menusWereOpen = menus;
        }

        // ---------- Story ----------

        private void OnStageChanged(TutorialStory.Stage stage)
        {
            if (Time.unscaledTime - sceneStarted > 2f) Sfx.Play("quest_chime", 0.6f, 1f, SoundBus.Interface);
        }

        private void OnMainPartRecovered(string part) => Sfx.Play("part_fanfare", 0.85f, 1f, SoundBus.Interface);
    }
}
