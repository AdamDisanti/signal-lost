using System;
using System.Collections.Generic;
using SignalLost.Combat;
using SignalLost.Enemies;
using SignalLost.NPC;
using SignalLost.Player;
using SignalLost.Scanner;
using SignalLost.UI;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;
using Random = System.Random;

namespace SignalLost.Editor
{
    /// <summary>
    /// Generates the first biome, Desert / Dunes (design doc: "open terrain with scattered wreckage", open exploration,
    /// three mini encounters before the boss, Technology-Enhanced Hermit Crab boss, Engine Core reward,
    /// respawn at the biome entrance, Cavendish as a passive NPC).
    ///
    /// Creates DesertEnvironment.prefab (terrain, perimeter dunes, rocks, mesas, alien plants, wreckage) and
    /// DesertDunes.unity (environment, lighting, player with laser/scanner/HUD, hermit crabs at three encounter sites,
    /// an empty boss arena). Like the other builders it refuses to overwrite the scene; edit it in Unity afterwards.
    /// Layout is generated from a fixed seed, so rebuilding gives the same level.
    /// </summary>
    public static partial class DesertDunesBuilder
    {
        public const string ScenePath = "Assets/Scenes/Large Areas/DesertDunes.unity";
        private const string Root = "Assets/Prefabs/Enviornment objects/DesertDunes";
        private const string MeshFolder = Root + "/Meshes";
        private const string MaterialFolder = Root + "/Materials";
        public const string EnvironmentPrefabPath = Root + "/DesertEnvironment.prefab";

        private const string ScannerRigPath = "Assets/Prefabs/Player/Scanner/ScannerRig.prefab";
        private const string HudPrefabPath = "Assets/Prefabs/UI/PlayerHUD.prefab";
        private const string CapybaraPath = "Assets/Prefabs/Enviornment objects/GrayboxProps/CapybaraAstronaut.prefab";
        private const string MerchantPath = "Assets/Prefabs/NPC/MerchantCrab.prefab";
        private const string RocketEnginePath = "Assets/Prefabs/Enviornment objects/TutorialCrashSite/Upgrades/RocketEngine.prefab";
        private const string ShipPanelMeshPath = "Assets/Prefabs/Enviornment objects/TutorialCrashSite/Meshes/BentShipPanel.asset";
        private const string HullMaterialPath = "Assets/Prefabs/Enviornment objects/TutorialCrashSite/Materials/DamagedRocketHull.mat";
        private const string BurntMetalPath = "Assets/Prefabs/Enviornment objects/TutorialCrashSite/Materials/BurntMetal.mat";
        private const string ScorchedHullPath = "Assets/Prefabs/Enviornment objects/TutorialCrashSite/Materials/ScorchedHull.mat";

        // ---------- Layout (meters; +Z is north) ----------

        private const float MapSize = 440f;   // (11-22, the revamp) grown from 320 m; the 4 m grid lines up with the old one
        private const int Cells = 110;        // 4 m facets
        private const float PlayableRadius = 188f;
        /// <summary>The sea round the island (11-07: the perimeter dune wall became a beach; see IslandKit).</summary>
        public const float SeaLevel = -0.5f;

        private static readonly Vector3 SpawnPoint = new Vector3(0f, 0f, -192f); // on the new south beach (11-22)

        private struct Site
        {
            public string Name;
            public Vector2 Center;
            public float Radius;
            public Site(string name, float x, float z, float radius) { Name = name; Center = new Vector2(x, z); Radius = radius; }
        }

        private static readonly Site Entrance = new Site("Biome Entrance", 0f, -182f, 14f);
        // The three mini-boss arenas (11-08: each themed on its boss; they were 16 m hermit-crab sites).
        private static readonly Site[] Encounters =
        {
            new Site("Encounter 1 - Wreck Field", -62f, -62f, ArenaSiteRadius),
            new Site("Encounter 2 - Mesa Pass", 112f, -52f, ArenaSiteRadius), // the Speedway circuit's infield (12-02; was 78, -18)
            new Site("Encounter 3 - Buried Hull", -58f, 62f, ArenaSiteRadius),
        };
        private const float ArenaSiteRadius = 24f;
        /// <summary>Sludge's fuel sump: a dip in the Buried Hull arena.</summary>
        private const float SumpRadius = 16f, SumpDepth = 1.4f;
        private static readonly Site BossArena = new Site("Boss Arena", 38f, 92f, 26f);
        /// <summary>Cavendish's camp (its fire), just inland of the arrival dock, beside the biome entrance.</summary>
        private static readonly Vector2 CampOrigin = new Vector2(9f, -176f);
        private const string CampName = "Cavendish's Camp";

        // Crash streak: debris was flung from the south-west toward the boss arena.
        private static readonly Vector2 StreakStart = new Vector2(-30f, -105f);
        private static readonly Vector2 StreakEnd = new Vector2(38f, 92f);
        private static readonly Vector2 RibcageCenter = new Vector2(22f, -48f);

        // ---------- Colors ----------

        private static readonly Color Sand = new Color(0.87f, 0.71f, 0.48f);
        private static readonly Color DuneShade = new Color(0.78f, 0.58f, 0.38f);
        private static readonly Color Sandstone = new Color(0.69f, 0.42f, 0.29f);
        private static readonly Color RockLight = new Color(0.76f, 0.52f, 0.36f);
        private static readonly Color RockDark = new Color(0.52f, 0.33f, 0.25f);
        private static readonly Color CactusColor = new Color(0.27f, 0.66f, 0.56f);
        private static readonly Color BulbColor = new Color(0.96f, 0.46f, 0.62f);
        private static readonly Color BoneColor = new Color(0.93f, 0.9f, 0.82f);

        [MenuItem("Signal Lost/Create Desert Dunes Level")]
        public static void Create()
        {
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) != null)
                throw new InvalidOperationException("Desert Dunes scene already exists. Edit it in Unity instead.");
            var playerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(EnemyTestBuilder.PlayerPrefabPath);
            var input = AssetDatabase.LoadAssetAtPath<InputActionAsset>(EnemyTestBuilder.InputPath);
            var beam = AssetDatabase.LoadAssetAtPath<Material>(EnemyTestBuilder.BeamMaterialPath);
            var crab = AssetDatabase.LoadAssetAtPath<GameObject>(EnemyTestBuilder.CrabPrefabPath);
            var scannerRig = AssetDatabase.LoadAssetAtPath<GameObject>(ScannerRigPath);
            var hudPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(HudPrefabPath);
            if (playerPrefab == null || input == null || beam == null || crab == null || scannerRig == null || hudPrefab == null)
                throw new InvalidOperationException("Player, input actions, laser beam, hermit crab, ScannerRig or PlayerHUD prefab missing. Is your branch up to date with main?");
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            GameObject environmentPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(EnvironmentPrefabPath) ?? BuildEnvironmentPrefab();
            PrefabUtility.InstantiatePrefab(environmentPrefab);

            BuildLighting();
            BuildPlayer(playerPrefab, input, beam, scannerRig, hudPrefab);
            BuildEncounters(crab);
            BuildMarkers();

            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.SaveAssets();
            Validate();
            Debug.Log("DESERT_DUNES_CREATED_AND_VALIDATED");
        }

        [MenuItem("Signal Lost/Rebuild Desert Environment Prefab")]
        public static void RebuildEnvironment()
        {
            if (!Application.isBatchMode && !EditorUtility.DisplayDialog("Rebuild desert environment",
                    "This regenerates DesertEnvironment.prefab, its terrain mesh and materials from the builder script, " +
                    "replacing any edits made to them in Unity. The scene keeps its instance. Continue?", "Rebuild", "Cancel"))
                return;
            BuildEnvironmentPrefab();
            AssetDatabase.SaveAssets();
            Debug.Log("DESERT_ENVIRONMENT_REBUILT");
        }

        /// <summary>
        /// Turns the existing desert into an island (11-07) without rebuilding the scene: regenerates the environment
        /// prefab (beach instead of the perimeter dunes, the sea floor, the sea, both docks and the far islands), then
        /// puts the scene's player and placeholder markers back on the new ground and saves the scene.
        /// </summary>
        [MenuItem("Signal Lost/Make Desert An Island")]
        public static void ConvertToIsland()
        {
            if (!Application.isBatchMode && !EditorUtility.DisplayDialog("Make the desert an island",
                    "This regenerates DesertEnvironment.prefab (replacing edits made to it in Unity) and moves the player and " +
                    "the placeholder markers onto the new ground in DesertDunes.unity. Continue?", "Convert", "Cancel"))
                return;
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            BuildEnvironmentPrefab();
            AssetDatabase.SaveAssets();
            Scene scene = EditorSceneManager.OpenScene(ScenePath);
            foreach (FirstPersonController player in Object.FindObjectsByType<FirstPersonController>())
            {
                Snap(player.transform, 0.1f);
                // The sky over the sea, not the shared player's flat clear colour (as the tutorial does).
                Camera eyes = player.GetComponentInChildren<Camera>(true);
                if (eyes != null) eyes.clearFlags = CameraClearFlags.Skybox;
            }
            GameObject markers = GameObject.Find("Level Markers (placeholders)");
            if (markers != null) foreach (Transform marker in markers.transform) Snap(marker, 0f);
            InstallCamp();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            // (Validate() predates the shared HUD and fails on today's scene, so check just what this changed.)
            EnemyTestBuilder.Require(EnemyTestBuilder.Count<SignalLost.World.Ocean>() == 1 && EnemyTestBuilder.Count<SignalLost.World.IslandDock>() == 2,
                "Expected the sea and two docks in the desert.");
            ValidateCamp();
            Debug.Log("DESERT_ISLAND_CONVERTED");
        }

        /// <summary>
        /// Rebuilds the desert camp prefab and (re)installs it in DesertDunes.unity with Cavendish and Eugene, without
        /// regenerating the island. ConvertToIsland does this too.
        /// </summary>
        [MenuItem("Signal Lost/Desert/Install Cavendish's Camp")]
        public static void InstallCampMenu()
        {
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            BaseCampBuilder.BuildDesert();
            Scene scene = EditorSceneManager.OpenScene(ScenePath);
            InstallCamp();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            ValidateCamp();
            Debug.Log("DESERT_CAMP_INSTALLED");
        }

        /// <summary>
        /// Cavendish's camp beside the arrival dock (11-08): the desert camp prefab, Cavendish sitting on his log under the
        /// sun shade and Eugene (a friendly trader from the start here) on the other log, and the scene's
        /// <see cref="SignalLost.World.StageTheme"/>, which dresses everyone for the desert. Replaces an earlier install
        /// and the old "Cavendish (quest giver)" and merchant-spot placeholders, which this camp stands in for.
        /// </summary>
        private static void InstallCamp()
        {
            foreach (string old in new[] { CampName, "Cavendish (quest giver)", "Merchant Spot (hermit crab merchant goes here)", "Stage Theme" })
                for (GameObject found = GameObject.Find(old); found != null; found = GameObject.Find(old)) Object.DestroyImmediate(found);

            var campAsset = AssetDatabase.LoadAssetAtPath<GameObject>(BaseCampBuilder.DesertPrefabPath);
            if (campAsset == null)
            {
                BaseCampBuilder.BuildDesert();
                campAsset = AssetDatabase.LoadAssetAtPath<GameObject>(BaseCampBuilder.DesertPrefabPath);
            }
            var camp = (GameObject)PrefabUtility.InstantiatePrefab(campAsset);
            camp.name = CampName;
            camp.transform.SetPositionAndRotation(OnGround(CampOrigin.x, CampOrigin.y), Quaternion.identity);
            var island = camp.GetComponent<SignalLost.World.IslandCamp>();
            var residents = new GameObject("Residents").transform;
            residents.SetParent(camp.transform, false);

            var cavendish = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(CapybaraPath), residents);
            cavendish.name = "Cavendish";
            SignalLost.World.IslandCamp.SitCavendish(cavendish.transform, island.CavendishSeat);
            var actor = new SerializedObject(cavendish.AddComponent<NpcActor>());
            actor.FindProperty("role").enumValueIndex = (int)NpcActor.Role.Cavendish;
            SerializedProperty talk = actor.FindProperty("smallTalk");
            string[] lines =
            {
                "Sand. In the suit. In places a capybara should never have sand.",
                "The Engine Core is out here somewhere. Your scanner will find it.",
                "Eugene is selling sunscreen. I'd ask what's in it before you buy.",
                "Lovely spot for a camp, isn't it? Hot. But lovely."
            };
            talk.arraySize = lines.Length;
            for (int i = 0; i < lines.Length; i++) talk.GetArrayElementAtIndex(i).stringValue = lines[i];
            actor.ApplyModifiedPropertiesWithoutUndo();
            var voice = new GameObject("Cavendish Dialogue");
            voice.transform.SetParent(cavendish.transform, false);
            // Just over his helmet, where Cavendish Everywhere puts it (the prefab's DialogueAnchor).
            Transform anchor = cavendish.transform.Find("DialogueAnchor");
            voice.transform.localPosition = anchor != null ? anchor.localPosition : new Vector3(0f, 2.45f, 0f);
            var dialogue = new SerializedObject(voice.AddComponent<NpcDialogue>());
            dialogue.FindProperty("speaker").stringValue = "Cavendish";
            dialogue.ApplyModifiedPropertiesWithoutUndo();

            var eugene = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(MerchantPath), residents);
            eugene.name = "Eugene";
            eugene.transform.SetPositionAndRotation(island.MerchantSeat.position, island.MerchantSeat.rotation);
            var merchant = new SerializedObject(eugene.GetComponent<MerchantCrab>());
            merchant.FindProperty("startFriendly").boolValue = true;
            merchant.FindProperty("spawnAfterQuest").boolValue = false;
            merchant.FindProperty("seat").objectReferenceValue = island.MerchantSeat;
            merchant.FindProperty("returnPoint").objectReferenceValue = island.MerchantStand;
            merchant.FindProperty("cousins").arraySize = 0;
            merchant.ApplyModifiedPropertiesWithoutUndo();

            var links = new SerializedObject(island);
            links.FindProperty("cavendish").objectReferenceValue = cavendish.GetComponent<NpcActor>();
            links.FindProperty("merchant").objectReferenceValue = eugene.GetComponent<NpcActor>();
            links.ApplyModifiedPropertiesWithoutUndo();

            var theme = new GameObject("Stage Theme");
            var look = new SerializedObject(theme.AddComponent<SignalLost.World.StageTheme>());
            look.FindProperty("look").enumValueIndex = (int)SignalLost.World.IslandLook.Desert;
            look.ApplyModifiedPropertiesWithoutUndo();
            SettleStands(camp.transform);
        }

        /// <summary>
        /// Stands each trophy stand in the camp on the sand (Lawson, 12-07: the caves' and Mudlands' stands, south of the
        /// fire, were up to half a metre under the dune, because the camp prefab builds every stand on its flat floor). Each
        /// stand goes to the highest ground under its base, so no side of it is buried. Saved as overrides on the camp in the scene.
        /// </summary>
        private static int SettleStands(Transform camp)
        {
            int moved = 0;
            foreach (SignalLost.Progression.TrophyStand stand in camp.GetComponentsInChildren<SignalLost.Progression.TrophyStand>(true))
            {
                Vector3 p = stand.transform.position;
                float high = Ground(p.x, p.z);
                for (int k = 0; k < 8; k++)
                {
                    float a = k * Mathf.PI / 4f;
                    high = Mathf.Max(high, Ground(p.x + Mathf.Cos(a) * 0.4f, p.z + Mathf.Sin(a) * 0.4f));
                }
                if (Mathf.Abs(high - p.y) < 0.005f) continue;
                stand.transform.position = new Vector3(p.x, high, p.z);
                PrefabUtility.RecordPrefabInstancePropertyModifications(stand.transform);
                moved++;
            }
            return moved;
        }

        /// <summary>Settles the installed camp's trophy stands on the sand (see SettleStands) without reinstalling the camp.</summary>
        [MenuItem("Signal Lost/Desert/Settle Camp Trophy Stands")]
        public static void SettleCampStands()
        {
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            Scene scene = EditorSceneManager.OpenScene(ScenePath);
            var camp = Object.FindAnyObjectByType<SignalLost.World.IslandCamp>();
            EnemyTestBuilder.Require(camp != null, "Expected the desert camp in the scene.");
            int moved = SettleStands(camp.transform);
            if (moved > 0)
            {
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
            }
            Debug.Log("DESERT_STANDS_SETTLED " + moved);
        }

        private static void ValidateCamp()
        {
            EnemyTestBuilder.Require(EnemyTestBuilder.Count<SignalLost.World.IslandCamp>() == 1, "Expected one camp in the desert.");
            EnemyTestBuilder.Require(EnemyTestBuilder.Count<SignalLost.World.StageTheme>() == 1, "Expected one stage theme in the desert.");
            EnemyTestBuilder.Require(EnemyTestBuilder.All<NpcActor>().FindAll(n => n.Kind != NpcActor.Role.Local).Count == 2, "Expected Cavendish and Eugene in the desert.");
            var camp = Object.FindAnyObjectByType<SignalLost.World.IslandCamp>();
            EnemyTestBuilder.Require(camp.Cavendish != null && camp.Merchant != null && camp.CavendishSeat != null && camp.MerchantSeat != null,
                "The desert camp is missing its residents or seats.");
        }

        private static void Snap(Transform item, float lift)
        {
            Vector3 p = item.position;
            item.position = new Vector3(p.x, Ground(p.x, p.z) + lift, p.z);
        }

        /// <summary>
        /// Adds ScannerLaserSwap to the player of an already-created DesertDunes scene and saves it.
        /// Scenes built after this script change already have it.
        /// </summary>
        [MenuItem("Signal Lost/Add Scanner Laser Swap To Desert Scene")]
        public static void AddScannerLaserSwap()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                EditorUtility.DisplayDialog("Stop Play mode first", "Changes made in Play mode are thrown away. Press Stop, then run this again.", "OK");
                return;
            }
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) == null)
                throw new InvalidOperationException("DesertDunes scene not found. Create it with Signal Lost > Create Desert Dunes Level.");
            if (SceneManager.GetActiveScene().path != ScenePath)
            {
                if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
                EditorSceneManager.OpenScene(ScenePath);
            }

            MiningLaser laser = Object.FindAnyObjectByType<MiningLaser>();
            if (laser == null) throw new InvalidOperationException("No player with a MiningLaser in the DesertDunes scene.");
            GameObject player = laser.gameObject;
            if (player.GetComponent<ScannerLaserSwap>() == null) Undo.AddComponent<ScannerLaserSwap>(player);
            EditorSceneManager.MarkSceneDirty(player.scene);
            EditorSceneManager.SaveScene(player.scene);
            Selection.activeGameObject = player;
            Debug.Log("SCANNER_LASER_SWAP_ADDED to " + player.name + " in " + ScenePath);
        }

        public static void Validate()
        {
            EditorSceneManager.OpenScene(ScenePath);
            EnemyTestBuilder.Require(EnemyTestBuilder.Count<FirstPersonController>() == 1, "Expected one player.");
            EnemyTestBuilder.Require(EnemyTestBuilder.Count<MiningLaser>() == 1, "Expected one mining laser.");
            EnemyTestBuilder.Require(EnemyTestBuilder.Count<PlayerHud>() == 1, "Expected one PlayerHud.");
            EnemyTestBuilder.Require(EnemyTestBuilder.Count<CombatDebugHud>() == 0, "Debug HUD should be removed.");
            EnemyTestBuilder.Require(EnemyTestBuilder.Count<ScannerController>() == 1, "Expected one scanner.");
            EnemyTestBuilder.Require(EnemyTestBuilder.Count<ScannerLaserSwap>() == 1, "Expected one ScannerLaserSwap on the player.");
            // (The five hermit crabs a fresh level starts with make way for the mini-bosses when the story is installed.)
            foreach (HermitCrab crab in EnemyTestBuilder.All<HermitCrab>())
                EnemyTestBuilder.Require(crab.GetComponent<EnemySignalSource>() != null, crab.name + " has no EnemySignalSource.");
            EnemyTestBuilder.Require(EnemyTestBuilder.Count<NavMeshSurface>() == 1 && EnemyTestBuilder.Count<NavMeshBaker>() == 1,
                "Expected one NavMeshSurface with a NavMeshBaker.");
            EnemyTestBuilder.Require(EnemyTestBuilder.Count<Camera>() == 1 && EnemyTestBuilder.Count<AudioListener>() == 1,
                "Expected one camera and listener.");
            foreach (GameObject root in SceneManager.GetActiveScene().GetRootGameObjects())
                foreach (Transform item in root.GetComponentsInChildren<Transform>(true))
                    EnemyTestBuilder.Require(GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(item.gameObject) == 0, "Missing script: " + item.name);
            Debug.Log("DESERT_DUNES_VALIDATED");
        }

        // =====================================================================
        // Height field
        // =====================================================================

        private static float SmoothStep01(float edge0, float edge1, float x)
        {
            float t = Mathf.Clamp01((x - edge0) / (edge1 - edge0));
            return t * t * (3f - 2f * t);
        }

        private static float Noise(float x, float z, float scale, float ox, float oz) =>
            (Mathf.PerlinNoise(x / scale + ox, z / scale + oz) - 0.5f) * 2f;

        /// <summary>Rolling dunes before sites and borders are applied.</summary>
        private static float DuneHeight(float x, float z)
        {
            // Crests run roughly north-west to south-east, wobbling so they don't look ruled.
            float u = x * 0.8f + z * 0.6f, v = -x * 0.6f + z * 0.8f;
            float wave = 0.5f + 0.5f * Mathf.Sin(u * (Mathf.PI * 2f / 44f) + 1.4f * Mathf.Sin(v / 31f));
            float dunes = 3.2f * Mathf.Pow(wave, 1.7f);
            float swell = 3.5f * Noise(x, z, 95f, 11.3f, 7.1f);
            float ripple = 0.7f * Noise(x, z, 17f, 3.7f, 5.9f);
            return dunes + swell + ripple;
        }

        private static float Height(float x, float z)
        {
            float h = DuneHeight(x, z);

            // The revamp's canyon, plateau, wash, oasis, mesa, lookout and salt flat (11-22, DesertDunesLandforms.cs).
            h = Landforms(x, z, h);

            // Flatten gameplay spaces so fights and spawns happen on fair ground.
            foreach (Site site in AllSites())
            {
                float d = Vector2.Distance(new Vector2(x, z), site.Center);
                float flat = DuneHeight(site.Center.x, site.Center.y);
                h = Mathf.Lerp(h, flat, 1f - SmoothStep01(site.Radius, site.Radius + 14f, d));
            }

            // Cavendish's camp, up the beach from the arrival dock (11-08): levelled to the entrance's height.
            float pad = Vector2.Distance(new Vector2(x, z), CampOrigin + new Vector2(-0.5f, 2f));
            h = Mathf.Lerp(h, DuneHeight(Entrance.Center.x, Entrance.Center.y), 1f - SmoothStep01(9f, 15f, pad));

            // Sludge's fuel sump (11-08): a shallow dip in the middle of the Buried Hull arena.
            float sump = Vector2.Distance(new Vector2(x, z), Encounters[2].Center);
            if (sump < SumpRadius) h -= SumpDepth * (1f - (sump / SumpRadius) * (sump / SumpRadius));

            // Boss arena: shallow sand bowl with a raised rim.
            float boss = Vector2.Distance(new Vector2(x, z), BossArena.Center);
            if (boss < BossArena.Radius) h -= 2.2f * (1f - (boss / BossArena.Radius) * (boss / BossArena.Radius));
            h += 1.6f * Mathf.Exp(-Mathf.Pow((boss - BossArena.Radius - 3f) / 4f, 2f));

            // The Causeway Ruins loop (12-05; the Speedway circuit from 12-02): the road pressed to its own height.
            h = Circuit(x, z, h);

            // The island's edge (11-07, replacing the towering perimeter dunes and the entrance canyon): a beach down into
            // the sea all round a rounded square. The arrival dock is on the south beach by the entrance; the departure
            // dock is on the north beach past the biome exit.
            return IslandKit.Shore(h, ShoreDistance(x, z), SeaLevel);
        }

        /// <summary>Metres past the coastline (negative inland), round a rounded square with a wavy coast.</summary>
        private static float ShoreDistance(float x, float z)
        {
            float edge = Mathf.Pow(Mathf.Pow(Mathf.Abs(x), 4f) + Mathf.Pow(Mathf.Abs(z), 4f), 0.25f);
            float angle = Mathf.Atan2(z, x);
            float coast = PlayableRadius + 4f + 7f * Noise(Mathf.Cos(angle) * 40f, Mathf.Sin(angle) * 40f, 13f, 2.2f, 8.4f);
            return edge - coast;
        }

        private static IEnumerable<Site> AllSites()
        {
            yield return Entrance;
            foreach (Site site in Encounters) yield return site;
            yield return BossArena;
        }

        private static float[,] heightGrid;

        private static void EnsureGrid()
        {
            if (heightGrid != null) return;
            float step = MapSize / Cells, origin = -MapSize * 0.5f;
            heightGrid = new float[Cells + 1, Cells + 1];
            for (int i = 0; i <= Cells; i++)
                for (int j = 0; j <= Cells; j++)
                    heightGrid[i, j] = Height(origin + i * step, origin + j * step);
        }

        private static bool FlipDiagonal(int i, int j) => ((i + j) & 1) == 0;

        /// <summary>Exact surface height of the generated terrain mesh (same triangles), for placing props.</summary>
        private static float Ground(float x, float z)
        {
            EnsureGrid();
            float step = MapSize / Cells, origin = -MapSize * 0.5f;
            float fx = Mathf.Clamp((x - origin) / step, 0f, Cells - 0.0001f), fz = Mathf.Clamp((z - origin) / step, 0f, Cells - 0.0001f);
            int i = (int)fx, j = (int)fz;
            float u = fx - i, v = fz - j;
            float h00 = heightGrid[i, j], h10 = heightGrid[i + 1, j], h01 = heightGrid[i, j + 1], h11 = heightGrid[i + 1, j + 1];
            if (FlipDiagonal(i, j))
                // Diagonal from (0,0) to (1,1).
                return u >= v ? h00 + u * (h10 - h00) + v * (h11 - h10) : h00 + v * (h01 - h00) + u * (h11 - h01);
            // Diagonal from (1,0) to (0,1).
            return u + v <= 1f ? h00 + u * (h10 - h00) + v * (h01 - h00) : h11 + (1f - u) * (h01 - h11) + (1f - v) * (h10 - h11);
        }

        private static Vector3 OnGround(float x, float z, float sink = 0f) => new Vector3(x, Ground(x, z) - sink, z);

        /// <summary>
        /// Like OnGround, but from the lowest ground within <paramref name="radius"/> of the spot (the middle and eight
        /// points round it), so a rock on a slope has no gap under its downhill side (Lawson, 12-05: floating rocks).
        /// </summary>
        private static Vector3 Settled(float x, float z, float radius, float sink = 0f)
        {
            float low = Ground(x, z);
            for (int k = 0; k < 8; k++)
            {
                float a = k * Mathf.PI / 4f;
                low = Mathf.Min(low, Ground(x + Mathf.Cos(a) * radius, z + Mathf.Sin(a) * radius));
            }
            return new Vector3(x, low - sink, z);
        }

        // The hole over the lair (11-10). The dunes are cut exactly along the gash's outline, grown by CutGrow, so the
        // hole's edge follows the gash smoothly instead of the terrain's 4 m triangles; triangles near it are split finely
        // first. The gash's walls (BuildShaft) start on that very edge, so nothing shows through between them.
        private const float CutGrow = 0.6f;
        private const int CutSplits = 8;

        /// <summary>Below zero inside the hole's edge: metres from it.</summary>
        private static float CutField(Vector3 p) => GashDistance(new Vector2(p.x, p.z) - LairCentre) - (GashHalf + CutGrow);

        /// <summary>Is the dunes' sand at this point part of the sinkhole lid (the sand over the gash, which drops away)?</summary>
        private static bool InLid(float x, float z) => CutField(new Vector3(x, 0f, z)) < 0f;

        /// <summary>
        /// One triangle of the dunes, split along the hole's edge: the pieces outside go to <paramref name="keep"/>, the ones
        /// inside to <paramref name="drop"/>, and each stretch of the edge to <paramref name="edge"/> (world points).
        /// </summary>
        private static void CutTriangle(Vector3 a, Vector3 b, Vector3 c, Action<Vector3, Vector3, Vector3> keep, Action<Vector3, Vector3, Vector3> drop,
            List<(Vector3, Vector3)> edge)
        {
            float fa = CutField(a), fb = CutField(b), fc = CutField(c), near = MapSize / Cells * 1.5f;
            if (Mathf.Min(fa, Mathf.Min(fb, fc)) > near) { keep(a, b, c); return; }
            if (Mathf.Max(fa, Mathf.Max(fb, fc)) < -near) { drop(a, b, c); return; }
            const int n = CutSplits;
            Vector3 P(int i, int j) => a + (b - a) * (i / (float)n) + (c - a) * (j / (float)n);
            for (int i = 0; i < n; i++)
                for (int j = 0; j < n - i; j++)
                {
                    ClipToCut(P(i, j), P(i + 1, j), P(i, j + 1), keep, drop, edge);
                    if (i + j < n - 1) ClipToCut(P(i + 1, j), P(i + 1, j + 1), P(i, j + 1), keep, drop, edge);
                }
        }

        private static void ClipToCut(Vector3 a, Vector3 b, Vector3 c, Action<Vector3, Vector3, Vector3> keep, Action<Vector3, Vector3, Vector3> drop,
            List<(Vector3, Vector3)> edge)
        {
            float fa = CutField(a), fb = CutField(b), fc = CutField(c);
            bool ia = fa < 0f, ib = fb < 0f, ic = fc < 0f;
            if (ia == ib && ib == ic) { (ia ? drop : keep)(a, b, c); return; }
            // Turn it so a is the corner on its own side.
            if (ia == ib) { (a, b, c) = (c, a, b); (fa, fb, fc) = (fc, fa, fb); }
            else if (ia == ic) { (a, b, c) = (b, c, a); (fa, fb, fc) = (fb, fc, fa); }
            bool inside = fa < 0f;
            Vector3 ab = Crossing(a, b, fa, fb), ac = Crossing(a, c, fa, fc);
            (inside ? drop : keep)(a, ab, ac);
            (inside ? keep : drop)(ab, b, c);
            (inside ? keep : drop)(ab, c, ac);
            edge.Add((ab, ac));
        }

        // Where the hole's edge crosses a triangle's side: the same point whichever way round the side is walked, so the
        // pieces either side (and the wall built on the edge) meet exactly.
        private static Vector3 Crossing(Vector3 p, Vector3 q, float fp, float fq)
        {
            if (p.x > q.x || (p.x == q.x && p.z > q.z)) { (p, q) = (q, p); (fp, fq) = (fq, fp); }
            return Vector3.Lerp(p, q, fp / (fp - fq));
        }

        /// <summary>The hole's edge as the dunes are cut: every stretch of it, in world points on the sand's surface.</summary>
        private static List<(Vector3, Vector3)> HoleEdge()
        {
            EnsureGrid();
            var edge = new List<(Vector3, Vector3)>();
            float step = MapSize / Cells, origin = -MapSize * 0.5f;
            Action<Vector3, Vector3, Vector3> none = (x, y, z) => { };
            for (int i = 0; i < Cells; i++)
                for (int j = 0; j < Cells; j++)
                {
                    Vector3 p00 = new Vector3(origin + i * step, heightGrid[i, j], origin + j * step);
                    Vector3 p10 = new Vector3(origin + (i + 1) * step, heightGrid[i + 1, j], origin + j * step);
                    Vector3 p01 = new Vector3(origin + i * step, heightGrid[i, j + 1], origin + (j + 1) * step);
                    Vector3 p11 = new Vector3(origin + (i + 1) * step, heightGrid[i + 1, j + 1], origin + (j + 1) * step);
                    if (Mathf.Min(Mathf.Min(CutField(p00), CutField(p10)), Mathf.Min(CutField(p01), CutField(p11))) > step * 3f) continue;
                    if (FlipDiagonal(i, j)) { CutTriangle(p00, p11, p10, none, none, edge); CutTriangle(p00, p01, p11, none, none, edge); }
                    else { CutTriangle(p00, p01, p10, none, none, edge); CutTriangle(p10, p01, p11, none, none, edge); }
                }
            return edge;
        }

        // =====================================================================
        // Environment prefab
        // =====================================================================

        private static GameObject BuildEnvironmentPrefab()
        {
            heightGrid = null;
            EnsureFolder("Assets/Prefabs");
            EnsureFolder("Assets/Prefabs/Enviornment objects");
            EnsureFolder(Root);
            EnsureFolder(MeshFolder);
            EnsureFolder(MaterialFolder);

            var mats = new Dictionary<string, Material>
            {
                ["Sand"] = MakeMaterial("DesertSand", Sand, 0.08f),
                ["Shade"] = MakeMaterial("DuneShade", DuneShade, 0.06f),
                ["Sandstone"] = MakeMaterial("Sandstone", Sandstone, 0.05f),
                ["RockLight"] = MakeMaterial("MesaRockLight", RockLight, 0.05f),
                ["RockDark"] = MakeMaterial("MesaRockDark", RockDark, 0.05f),
                ["Cactus"] = MakeMaterial("AlienCactus", CactusColor, 0.25f),
                ["Bulb"] = MakeMaterial("AlienBulb", BulbColor, 0.45f),
                ["Bone"] = MakeMaterial("BleachedBone", BoneColor, 0.2f),
            };
            Material[] wreckMats =
            {
                AssetDatabase.LoadAssetAtPath<Material>(HullMaterialPath) ?? mats["RockDark"],
                AssetDatabase.LoadAssetAtPath<Material>(BurntMetalPath) ?? mats["RockDark"],
                AssetDatabase.LoadAssetAtPath<Material>(ScorchedHullPath) ?? mats["RockDark"],
            };

            Mesh terrain = SaveMesh(BuildTerrainMesh(out Mesh seabedMesh, out Mesh lidMesh));
            seabedMesh = SaveMesh(seabedMesh);
            lidMesh = SaveMesh(lidMesh);
            Mesh boulder = SaveMesh(LowPolyMesh.Icosphere("DesertBoulder", 0));
            Mesh pebble = SaveMesh(LowPolyMesh.Icosphere("DesertRoundRock", 1));
            Mesh spire = SaveMesh(LowPolyMesh.TaperedPrism("DesertSpire", 5, 0.35f));
            Mesh rib = SaveMesh(LowPolyMesh.TaperedPrism("DesertRib", 5, 0.15f));
            Mesh panel = AssetDatabase.LoadAssetAtPath<Mesh>(ShipPanelMeshPath);

            var rng = new Random(20261018);
            var root = new GameObject("Desert Environment");
            var surface = root.AddComponent<NavMeshSurface>();
            surface.collectObjects = CollectObjects.Children;
            surface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
            surface.overrideVoxelSize = true;
            surface.voxelSize = 0.3f; // coarser than default so the big level bakes quickly at startup
            root.AddComponent<NavMeshBaker>();

            // Terrain
            var ground = new GameObject("Dune Terrain");
            ground.transform.SetParent(root.transform, false);
            ground.AddComponent<MeshFilter>().sharedMesh = terrain;
            ground.AddComponent<MeshRenderer>().sharedMaterials = new[] { mats["Sand"], mats["Shade"], mats["Sandstone"] };
            ground.AddComponent<MeshCollider>().sharedMesh = terrain;
            GameObjectUtility.SetStaticEditorFlags(ground, StaticEditorFlags.BatchingStatic);

            // The sand over the Core Worm's lair (11-08). It looks and walks like the rest of the dunes until the cavern
            // roof caves in under it (WormLair), and isn't static so it can fall.
            var lid = new GameObject(SinkholeLidName);
            lid.transform.SetParent(root.transform, false);
            lid.AddComponent<MeshFilter>().sharedMesh = lidMesh;
            lid.AddComponent<MeshRenderer>().sharedMaterials = new[] { mats["Sand"], mats["Shade"], mats["Sandstone"] };
            lid.AddComponent<MeshCollider>().sharedMesh = lidMesh;

            // The sea floor is its own object so the NavMesh leaves it out; then the sea, the docks and the islands around.
            var seabed = new GameObject("Seabed");
            seabed.transform.SetParent(root.transform, false);
            seabed.AddComponent<MeshFilter>().sharedMesh = seabedMesh;
            seabed.AddComponent<MeshRenderer>().sharedMaterial = MakeMaterial("DesertSeabed", new Color(0.84f, 0.74f, 0.55f), 0.05f);
            seabed.AddComponent<MeshCollider>().sharedMesh = seabedMesh;
            IslandKit.NoWalk(seabed);
            GameObjectUtility.SetStaticEditorFlags(seabed, StaticEditorFlags.BatchingStatic);
            BuildShore(root.transform);

            var placed = new List<Vector3>();

            // Mesas: big flat-topped landmarks, visible from far away.
            Transform mesas = Group("Mesas", root.transform);
            for (int n = 0, tries = 0; n < 18 && tries < 800; tries++)
            {
                Vector2 p = RandomPoint(rng, 172f);
                if (!Clear(p, 22f, placed, 30f)) continue;
                if (OnCircuit(p, 12f)) continue; // (12-02) buttes are ~11 m across: well clear of the track and the Speedway's pads
                // (11-22) Eroded Blender buttes in place of the hexagonal prisms (Lawson: "pretty blocky").
                float across = Range(rng, 0.55f, 1.05f), tall = Range(rng, 0.7f, 1.2f);
                Scenery(n % 3 == 0 ? "DesertButteA" : n % 3 == 1 ? "DesertButteB" : "DesertButteC", "Mesa " + (n + 1), mesas, OnGround(p.x, p.y, 0.9f),
                    Quaternion.Euler(0f, Range(rng, 0f, 360f), 0f), new Vector3(across, tall, across * Range(rng, 0.85f, 1.15f)), Collision.Mesh);
                placed.Add(new Vector3(p.x, 0f, p.y));
                n++;
            }

            // Boulders: cover and scatter.
            Transform rocks = Group("Rocks", root.transform);
            for (int n = 0, tries = 0; n < 110 && tries < 3000; tries++)
            {
                Vector2 p = RandomPoint(rng, 180f);
                if (!Clear(p, 6f, placed, 4f)) continue;
                float s = Range(rng, 0.6f, 2.8f);
                bool round = rng.NextDouble() < 0.4;
                Solid(round ? pebble : boulder, "Rock " + (n + 1), rocks, Settled(p.x, p.y, s * 0.75f, s * 0.35f),
                    Quaternion.Euler(Range(rng, 0f, 360f), Range(rng, 0f, 360f), Range(rng, 0f, 360f)),
                    new Vector3(s * Range(rng, 0.9f, 1.5f), s * Range(rng, 0.5f, 0.9f), s * Range(rng, 0.9f, 1.4f)),
                    rng.NextDouble() < 0.6 ? mats["RockLight"] : mats["RockDark"], s > 1.1f);
                placed.Add(new Vector3(p.x, 0f, p.y));
                n++;
            }

            // Goofy alien cacti: teal stems with pink bulbs.
            Transform plants = Group("Alien Plants", root.transform);
            for (int n = 0, tries = 0; n < 52 && tries < 3000; tries++)
            {
                Vector2 p = RandomPoint(rng, 178f);
                if (!Clear(p, 5f, placed, 3f)) continue;
                Cactus(rng, "Alien Cactus " + (n + 1), plants, p, mats["Cactus"], mats["Bulb"]);
                placed.Add(new Vector3(p.x, 0f, p.y));
                n++;
            }

            // Wreckage: a streak of ship parts from the crash. (The encounter sites' piles became the themed mini-boss
            // arenas below, 11-08.)
            Transform wreckage = Group("Wreckage", root.transform);
            if (panel != null)
            {
                for (int n = 0; n < 48; n++)
                {
                    float t = (float)rng.NextDouble();
                    Vector2 along = Vector2.Lerp(StreakStart, StreakEnd, t);
                    Vector2 side = new Vector2(-(StreakEnd - StreakStart).y, (StreakEnd - StreakStart).x).normalized;
                    Vector2 p = along + side * Range(rng, -22f, 22f) * (0.4f + t);
                    if (InsideAnySite(p, 2f) || !InsidePlayable(p, 6f)) continue;
                    float s = Range(rng, 0.8f, 3.2f);
                    Panel(panel, "Debris " + (n + 1), wreckage, p, s, rng, wreckMats);
                }
            }
            BuildMiniBossArenas(root.transform, mats, wreckMats, panel);
            BuildLandforms(root.transform);

            // Bones of something big: ribs arching out of the sand near the middle of the map.
            Transform bones = Group("Giant Ribcage", root.transform);
            Vector2 cage = RibcageCenter;
            for (int n = 0; n < 7; n++)
            {
                float offset = (n - 3) * 3.2f;
                for (int sideSign = -1; sideSign <= 1; sideSign += 2)
                {
                    Vector2 p = cage + new Vector2(offset, sideSign * 3.5f);
                    float height = 7.5f - Mathf.Abs(n - 3) * 1.1f;
                    Solid(rib, $"Rib {n + 1}{(sideSign < 0 ? "L" : "R")}", bones, OnGround(p.x, p.y, 0.8f),
                        Quaternion.Euler(-90f - sideSign * 28f, 0f, 0f), new Vector3(0.45f, 0.45f, height), mats["Bone"], true);
                }
            }

            // Boss arena ring: tall spires around the bowl, with openings to the south and west.
            Transform arena = Group("Boss Arena Spires", root.transform);
            rng = new Random(20261108); // (11-22) their own seed, so the bowl stays put whatever is scattered before it
            for (int n = 0; n < 16; n++)
            {
                float a = n * Mathf.PI * 2f / 16f;
                float deg = a * Mathf.Rad2Deg;
                if (Mathf.Abs(Mathf.DeltaAngle(deg, 270f)) < 25f || Mathf.Abs(Mathf.DeltaAngle(deg, 180f)) < 20f) continue;                Vector2 p = BossArena.Center + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * (BossArena.Radius + Range(rng, 3f, 6f));
                if (GashDistance(p - LairCentre) < 13f) continue; // (11-08) clear of the gash the lair's debris climbs out of
                float r = Range(rng, 2.2f, 3.6f);
                Solid(spire, "Spire " + (n + 1), arena, OnGround(p.x, p.y, 1f),
                    Quaternion.Euler(-90f + Range(rng, -6f, 6f), Range(rng, 0f, 360f), Range(rng, -6f, 6f)),
                    new Vector3(r, r, Range(rng, 10f, 17f)), rng.NextDouble() < 0.5 ? mats["RockLight"] : mats["RockDark"], true);
            }

            // Engine wreck in the middle of the arena: a ship engine half-swallowed by sand.
            var enginePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(RocketEnginePath);
            if (enginePrefab != null)
            {
                var engine = (GameObject)PrefabUtility.InstantiatePrefab(enginePrefab);
                engine.name = "Engine Wreck";
                engine.transform.SetParent(root.transform, false);
                engine.transform.SetPositionAndRotation(OnGround(BossArena.Center.x + 6f, BossArena.Center.y + 8f, 0.6f), Quaternion.Euler(28f, 140f, 12f));
                engine.transform.localScale = Vector3.one * 2.2f;
                // (11-11) The bowl's sand had swallowed it almost whole, leaving grey slivers poking out that read as stray
                // geometry: lift it so its middle sits at the sand and a clear half of the engine shows.
                var wreckBounds = new Bounds(engine.transform.position, Vector3.zero);
                foreach (Renderer part in engine.GetComponentsInChildren<Renderer>()) wreckBounds.Encapsulate(part.bounds);
                float sand = Ground(wreckBounds.center.x, wreckBounds.center.z);
                engine.transform.position += Vector3.up * (sand + wreckBounds.size.y * 0.08f - wreckBounds.center.y);
            }

            return EnemyTestBuilder.SavePrefab(root, EnvironmentPrefabPath);
        }

        // The land (three submeshes by slope) and, separately, the sea floor (one), so the floor can be left off the NavMesh.
        // The patch of sand over the Core Worm's lair (11-08) is a separate lid with the same three submeshes, so it can
        // fall through when the cavern roof caves in.
        private static Mesh BuildTerrainMesh(out Mesh seabed, out Mesh lid)
        {
            EnsureGrid();
            float step = MapSize / Cells, origin = -MapSize * 0.5f;
            var vertices = new List<Vector3>();
            var normals = new List<Vector3>();
            var sub = new[] { new List<int>(), new List<int>(), new List<int>() }; // flat sand, slopes, cliffs
            var floorVertices = new List<Vector3>();
            var floorNormals = new List<Vector3>();
            var floor = new List<int>();
            var lidVertices = new List<Vector3>();
            var lidNormals = new List<Vector3>();
            var lidSub = new[] { new List<int>(), new List<int>(), new List<int>() };
            bool under = false;

            // A whole terrain triangle; near the hole it is cut along the hole's edge, its pieces keeping its own normal (and
            // so its colour) whatever their size.
            var unused = new List<(Vector3, Vector3)>();
            void Tri(Vector3 a, Vector3 b, Vector3 c)
            {
                Vector3 n = Vector3.Cross(b - a, c - a).normalized;
                if (n.y < 0f) n = -n;
                float slope = Mathf.Acos(Mathf.Clamp01(n.y)) * Mathf.Rad2Deg;
                int kind = slope < 16f ? 0 : slope < 38f ? 1 : 2;
                void Emit(Vector3 x, Vector3 y, Vector3 z, bool overLair)
                {
                    if (Vector3.Cross(y - x, z - x).sqrMagnitude < 1e-10f) return;
                    if (Vector3.Dot(Vector3.Cross(y - x, z - x), n) < 0f) (y, z) = (z, y);
                    List<int> target = under ? floor : overLair ? lidSub[kind] : sub[kind];
                    List<Vector3> v = under ? floorVertices : overLair ? lidVertices : vertices, nn = under ? floorNormals : overLair ? lidNormals : normals;
                    int start = v.Count;
                    v.Add(x); v.Add(y); v.Add(z);
                    nn.Add(n); nn.Add(n); nn.Add(n);
                    target.Add(start); target.Add(start + 1); target.Add(start + 2);
                }
                if (under) Emit(a, b, c, false);
                else CutTriangle(a, b, c, (x, y, z) => Emit(x, y, z, false), (x, y, z) => Emit(x, y, z, true), unused);
            }

            for (int i = 0; i < Cells; i++)
                for (int j = 0; j < Cells; j++)
                {
                    Vector3 p00 = new Vector3(origin + i * step, heightGrid[i, j], origin + j * step);
                    Vector3 p10 = new Vector3(origin + (i + 1) * step, heightGrid[i + 1, j], origin + j * step);
                    Vector3 p01 = new Vector3(origin + i * step, heightGrid[i, j + 1], origin + (j + 1) * step);
                    Vector3 p11 = new Vector3(origin + (i + 1) * step, heightGrid[i + 1, j + 1], origin + (j + 1) * step);
                    // Sea floor only past the coastline; inland troughs below sea level stay walkable ground.
                    under = Mathf.Max(Mathf.Max(p00.y, p10.y), Mathf.Max(p01.y, p11.y)) < SeaLevel - 0.6f &&
                            ShoreDistance(origin + (i + 0.5f) * step, origin + (j + 0.5f) * step) > 0f;
                    if (FlipDiagonal(i, j)) { Tri(p00, p11, p10); Tri(p00, p01, p11); }
                    else { Tri(p00, p01, p10); Tri(p10, p01, p11); }
                }

            var mesh = new Mesh { name = "DesertDunesTerrain", indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            mesh.subMeshCount = 3;
            for (int s = 0; s < 3; s++) mesh.SetTriangles(sub[s], s);
            mesh.RecalculateBounds();

            seabed = new Mesh { name = "DesertSeabed" };
            seabed.SetVertices(floorVertices);
            seabed.SetNormals(floorNormals);
            seabed.SetTriangles(floor, 0);
            seabed.RecalculateBounds();

            lid = new Mesh { name = "DesertSinkholeLid" };
            lid.SetVertices(lidVertices);
            lid.SetNormals(lidNormals);
            lid.subMeshCount = 3;
            for (int s = 0; s < 3; s++) lid.SetTriangles(lidSub[s], s);
            lid.RecalculateBounds();
            return mesh;
        }

        // The sea, the arrival dock on the south beach where the player starts, the departure dock on the north beach
        // past the biome exit (its boat waits for the Engine Core, then sails on to the Crystal Caves: the stage order of
        // 11-22, tutorial, Mudlands, desert, caves), and the islands on
        // the horizon: the forest ahead, the meadow behind.
        private static void BuildShore(Transform root)
        {
            Transform shore = Group("Shore", root);
            IslandKit.BuildOcean(shore, SeaLevel, Vector2.zero, MapSize * 0.5f, 2f, Ground, Vector3.zero, "DesertOcean");

            Vector2 arrival = IslandKit.ShoreStart(new Vector2(SpawnPoint.x, SpawnPoint.z + 8f), Vector2.down, Ground, SeaLevel);
            IslandKit.BuildDock(shore, new IslandKit.DockSpec
            {
                Name = "DesertArrivalDock", Start = arrival, Seaward = Vector2.down, Length = 16f,
                Role = SignalLost.World.IslandDock.Role.Arrival, IslandName = "The Desert Dunes"
            }, SeaLevel, Ground, 20261109);

            Vector2 exit = new Vector2(BossArena.Center.x - 40f, BossArena.Center.y + 58f); // (11-22) out to the new north beach
            Vector2 departure = IslandKit.ShoreStart(exit, Vector2.up, Ground, SeaLevel);
            IslandKit.BuildDock(shore, new IslandKit.DockSpec
            {
                Name = "DesertDepartureDock", Start = departure, Seaward = Vector2.up, Length = 16f,
                Role = SignalLost.World.IslandDock.Role.Departure, IslandName = "The Desert Dunes",
                DestinationScene = StageOrderLinker.WastelandScene, DestinationName = StageOrderLinker.WastelandName, RequiredStage = SignalLost.Progression.StageProgress.Desert, // the last island before the finale (12-05)
                LockedMessage = "Recover the Engine Core before you set sail."
            }, SeaLevel, Ground, 20261110);

            IslandKit.DistantIsland(shore, "ForestIslandSilhouette", new Vector3(departure.x + 60f, SeaLevel, departure.y + 720f), 160f, 46f, true, 20261111);
            IslandKit.DistantIsland(shore, "MeadowIslandSilhouette", new Vector3(arrival.x - 90f, SeaLevel, arrival.y - 760f), 140f, 28f, true, 20261112);
        }

        // =====================================================================
        // Scene contents
        // =====================================================================

        private static void BuildLighting()
        {
            var light = new GameObject("Desert Sun").AddComponent<Light>();
            light.type = LightType.Directional;
            light.color = new Color(1f, 0.9f, 0.74f);
            light.intensity = 1.6f;
            light.shadows = LightShadows.Soft;
            light.transform.rotation = Quaternion.Euler(42f, -35f, 0f);
            light.gameObject.AddComponent<UniversalAdditionalLightData>();

            Shader skyShader = Shader.Find("Skybox/Procedural");
            if (skyShader == null) throw new InvalidOperationException("Skybox/Procedural shader missing.");
            var sky = new Material(skyShader) { name = "DesertSky" };
            sky.SetFloat("_SunSize", 0.05f);
            sky.SetFloat("_AtmosphereThickness", 1.35f);
            sky.SetColor("_SkyTint", new Color(0.9f, 0.68f, 0.5f));
            sky.SetColor("_GroundColor", new Color(0.78f, 0.62f, 0.46f));
            sky.SetFloat("_Exposure", 1.25f);
            string skyPath = MaterialFolder + "/DesertSky.mat";
            var existingSky = AssetDatabase.LoadAssetAtPath<Material>(skyPath);
            if (existingSky == null) AssetDatabase.CreateAsset(sky, skyPath); else { EditorUtility.CopySerialized(sky, existingSky); sky = existingSky; }
            RenderSettings.skybox = sky;
            RenderSettings.sun = light;

            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.78f, 0.7f, 0.62f);
            RenderSettings.ambientEquatorColor = new Color(0.72f, 0.58f, 0.45f);
            RenderSettings.ambientGroundColor = new Color(0.46f, 0.35f, 0.27f);

            // Warm haze: the far edge of the map fades into dust.
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = new Color(0.91f, 0.79f, 0.63f);
            RenderSettings.fogStartDistance = 45f;
            RenderSettings.fogEndDistance = 300f;
        }

        private static void BuildPlayer(GameObject playerPrefab, InputActionAsset input, Material beam, GameObject scannerRig, GameObject hudPrefab)
        {
            // Same laser/health/respawn setup as the enemy test, so the desert plays like the tested prototypes.
            EnemyTestBuilder.BuildPlayer(playerPrefab, input, beam);
            MiningLaser laser = Object.FindAnyObjectByType<MiningLaser>();
            GameObject player = laser.gameObject;
            player.name = "Player";
            // PlaceholderRespawn returns the player here: the biome entrance, as the design doc describes.
            player.transform.SetPositionAndRotation(OnGround(SpawnPoint.x, SpawnPoint.z) + Vector3.up * 0.1f, Quaternion.identity);

            var debugHud = player.GetComponent<CombatDebugHud>();
            if (debugHud != null) Object.DestroyImmediate(debugHud);

            Camera camera = player.GetComponentInChildren<Camera>();
            camera.farClipPlane = 600f;
            PrefabUtility.InstantiatePrefab(scannerRig, camera.transform);
            // Put the laser away while the scanner is raised so the scanner display can be seen.
            player.AddComponent<ScannerLaserSwap>();

            var hud = (GameObject)PrefabUtility.InstantiatePrefab(hudPrefab);
            var hudData = new SerializedObject(hud.GetComponent<PlayerHud>());
            hudData.FindProperty("playerHealth").objectReferenceValue = player.GetComponent<Health>();
            hudData.FindProperty("laser").objectReferenceValue = laser;
            hudData.FindProperty("viewpoint").objectReferenceValue = camera.transform;
            hudData.ApplyModifiedPropertiesWithoutUndo();

            // Amanda's scanner shows its own arrow and meter on the device (Q), so the HUD copy is hidden here
            // until the team decides where the scanner display lives.
            Transform hudScanner = hud.transform.Find("Scanner");
            if (hudScanner != null) hudScanner.gameObject.SetActive(false);
            Text objective = hud.transform.Find("Objective/Text")?.GetComponent<Text>();
            if (objective != null) objective.text = "Scan for creatures (press Q)";
        }

        private static void BuildEncounters(GameObject crabPrefab)
        {
            var group = new GameObject("Encounters").transform;
            int[] crabsPerSite = { 1, 2, 2 };
            for (int s = 0; s < Encounters.Length; s++)
            {
                Site site = Encounters[s];
                var siteRoot = new GameObject(site.Name).transform;
                siteRoot.SetParent(group, false);
                siteRoot.position = OnGround(site.Center.x, site.Center.y);
                for (int c = 0; c < crabsPerSite[s]; c++)
                {
                    var crab = (GameObject)PrefabUtility.InstantiatePrefab(crabPrefab, siteRoot);
                    crab.name = $"Hermit Crab {s + 1}{(char)('A' + c)}";
                    Vector2 p = site.Center + new Vector2(c == 0 ? -2.5f : 2.5f, crabsPerSite[s] == 1 ? 0f : 1.5f);
                    crab.transform.SetPositionAndRotation(OnGround(p.x, p.y), Quaternion.Euler(0f, 180f + c * 40f, 0f));
                    // Lets Amanda's scanner find this creature. Crabs keep their prefab default of staying dead.
                    crab.AddComponent<EnemySignalSource>();
                }
            }
        }

        private static void BuildMarkers()
        {
            var markers = new GameObject("Level Markers (placeholders)").transform;

            // Cavendish, the capybara quest giver, waits at the entrance (passive NPC; no quest logic yet).
            var capybaraPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(CapybaraPath);
            if (capybaraPrefab != null)
            {
                var capybara = (GameObject)PrefabUtility.InstantiatePrefab(capybaraPrefab, markers);
                capybara.name = "Cavendish (quest giver)";
                capybara.transform.SetPositionAndRotation(OnGround(Entrance.Center.x + 5f, Entrance.Center.y), Quaternion.Euler(0f, 210f, 0f));
            }

            Marker("Merchant Spot (hermit crab merchant goes here)", markers, OnGround(Entrance.Center.x - 6f, Entrance.Center.y + 2f));
            Marker("Boss Spawn (Tech-Enhanced Hermit Crab goes here)", markers, OnGround(BossArena.Center.x, BossArena.Center.y));
            Marker("Engine Core Drop (boss reward)", markers, OnGround(BossArena.Center.x, BossArena.Center.y - 4f));
            Marker("Biome Exit (to Fog Forest, not built)", markers, OnGround(BossArena.Center.x - 40f, BossArena.Center.y + 18f));
        }

        // =====================================================================
        // Helpers
        // =====================================================================

        private static void Cactus(Random rng, string name, Transform parent, Vector2 p, Material stemMat, Material bulbMat)
        {
            var root = new GameObject(name).transform;
            root.SetParent(parent, false);
            root.position = OnGround(p.x, p.y, 0.2f);
            root.rotation = Quaternion.Euler(0f, Range(rng, 0f, 360f), 0f);
            float height = Range(rng, 1.6f, 3.4f);

            GameObject stem = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            stem.name = "Stem";
            stem.transform.SetParent(root, false);
            stem.transform.localPosition = Vector3.up * height * 0.5f;
            stem.transform.localScale = new Vector3(0.55f, height * 0.5f, 0.55f);
            stem.GetComponent<Renderer>().sharedMaterial = stemMat;

            int arms = rng.Next(0, 3);
            for (int a = 0; a < arms; a++)
            {
                GameObject arm = GameObject.CreatePrimitive(PrimitiveType.Capsule);
                arm.name = "Arm " + (a + 1);
                Object.DestroyImmediate(arm.GetComponent<Collider>());
                arm.transform.SetParent(root, false);
                float side = a == 0 ? 1f : -1f;
                arm.transform.localPosition = new Vector3(side * 0.45f, height * Range(rng, 0.45f, 0.7f), 0f);
                arm.transform.localRotation = Quaternion.Euler(0f, 0f, -side * 35f);
                arm.transform.localScale = new Vector3(0.32f, 0.45f, 0.32f);
                arm.GetComponent<Renderer>().sharedMaterial = stemMat;
            }

            int bulbs = rng.Next(1, 4);
            for (int b = 0; b < bulbs; b++)
            {
                GameObject bulb = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                bulb.name = "Bulb " + (b + 1);
                Object.DestroyImmediate(bulb.GetComponent<Collider>());
                bulb.transform.SetParent(root, false);
                float a = b * 2.1f;
                bulb.transform.localPosition = new Vector3(Mathf.Cos(a) * 0.18f * b, height + 0.05f + 0.12f * b, Mathf.Sin(a) * 0.18f * b);
                bulb.transform.localScale = Vector3.one * Range(rng, 0.3f, 0.5f);
                bulb.GetComponent<Renderer>().sharedMaterial = bulbMat;
            }
        }

        private static void Panel(Mesh mesh, string name, Transform parent, Vector2 p, float scale, Random rng, Material[] materials)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.SetPositionAndRotation(OnGround(p.x, p.y, 0.15f * scale),
                Quaternion.Euler(Range(rng, -35f, 35f), Range(rng, 0f, 360f), Range(rng, -35f, 35f)));
            go.transform.localScale = Vector3.one * scale;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = materials[rng.Next(materials.Length)];
            if (scale >= 1.5f) go.AddComponent<MeshCollider>().convex = true; // small chips are decoration only
        }

        private static GameObject Solid(Mesh mesh, string name, Transform parent, Vector3 position, Quaternion rotation, Vector3 scale, Material material, bool convex)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.SetPositionAndRotation(position, rotation);
            go.transform.localScale = scale;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = material;
            var collider = go.AddComponent<MeshCollider>();
            collider.sharedMesh = mesh;
            collider.convex = convex;
            GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic);
            return go;
        }

        private static void Marker(string name, Transform parent, Vector3 position)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = position;
        }

        private static Transform Group(string name, Transform parent)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            return go.transform;
        }

        private static Vector2 RandomPoint(Random rng, float radius) =>
            new Vector2(Range(rng, -radius, radius), Range(rng, -radius, radius));

        private static float Range(Random rng, float min, float max) => min + (float)rng.NextDouble() * (max - min);

        private static bool InsideAnySite(Vector2 p, float margin)
        {
            foreach (Site site in AllSites())
                if (Vector2.Distance(p, site.Center) < site.Radius + margin) return true;
            return false;
        }

        private static bool InsidePlayable(Vector2 p, float margin) =>
            Mathf.Pow(Mathf.Pow(Mathf.Abs(p.x), 4f) + Mathf.Pow(Mathf.Abs(p.y), 4f), 0.25f) < PlayableRadius - margin;

        /// <summary>Keeps scatter out of gameplay spaces, the entrance path and away from other big pieces.</summary>
        private static bool Clear(Vector2 p, float siteMargin, List<Vector3> placed, float spacing)
        {
            if (InsideAnySite(p, siteMargin)) return false;
            if (Mathf.Abs(p.x) < 8f && p.y < Entrance.Center.y + 20f) return false; // the way up from the dock
            if (InLandform(p, 2f)) return false;                   // (11-22) the canyon, plateau, oasis and the rest
            if (!InsidePlayable(p, 8f)) return false;              // not up on the perimeter wall
            if (Vector2.Distance(p, RibcageCenter) < 14f) return false;
            foreach (Vector3 other in placed)
                if ((new Vector2(other.x, other.z) - p).sqrMagnitude < spacing * spacing) return false;
            return true;
        }

        private static Material MakeMaterial(string name, Color color, float smoothness)
        {
            string path = MaterialFolder + "/" + name + ".mat";
            var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (existing != null) return existing;
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) throw new InvalidOperationException("URP Lit shader missing.");
            var material = new Material(shader) { name = name };
            material.SetColor("_BaseColor", color);
            material.SetFloat("_Smoothness", smoothness);
            AssetDatabase.CreateAsset(material, path);
            return material;
        }

        private static Mesh SaveMesh(Mesh mesh)
        {
            string path = MeshFolder + "/" + mesh.name + ".asset";
            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (existing == null)
            {
                AssetDatabase.CreateAsset(mesh, path);
                return mesh;
            }
            EditorUtility.CopySerialized(mesh, existing);
            Object.DestroyImmediate(mesh);
            EditorUtility.SetDirty(existing);
            return existing;
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            int slash = path.LastIndexOf('/');
            AssetDatabase.CreateFolder(path.Substring(0, slash), path.Substring(slash + 1));
        }
    }
}
