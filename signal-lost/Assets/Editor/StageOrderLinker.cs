using System;
using System.Collections.Generic;
using System.Linq;
using SignalLost.Enemies.Desert;
using SignalLost.Progression;
using SignalLost.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace SignalLost.Editor
{
    /// <summary>
    /// The order the islands are sailed (final order, Adam 12-05): Crash Meadow (the tutorial), the Crystal Caves (where
    /// the Gaussian Brass Knuckles are earned), the Mudlands (the car), the Desert Dunes, then the Wasteland (the finale).
    /// Before that (11-22) it was the tutorial, the Mudlands, the desert, then the caves.
    ///
    /// The level builders put these links in when they build. This links the scenes and prefabs as they stand without
    /// rebuilding them: each boat's destination, the stage it waits for, the desert's stage exit, and which islands'
    /// trophy stands each camp shows (every island sailed before it, then its own). Only values that differ are written,
    /// so running it again changes nothing. Menu: Signal Lost &gt; Islands &gt; Link Stage Order, and Validate Stage Order
    /// to check them.
    /// </summary>
    internal static class StageOrderLinker
    {
        public const string MudlandsScene = "Mudlands", DesertScene = "DesertDunes", CavesScene = "CrystalCaves", WastelandScene = "Wasteland";
        public const string MudlandsName = "the Mudlands", DesertName = "the Desert Dunes", CavesName = "the Crystal Caves", WastelandName = "the Wasteland";
        public const string MudlandsLocked = "Cavendish won't sail until the Mudlands gives back the landing gear.";
        /// <summary>The island on the tutorial's horizon, past its dock. The name is kept from the 11-22 order (it is only a silhouette).</summary>
        public const string TutorialHorizonIsland = "MudlandsIslandSilhouette";
        private const string OldTutorialHorizonIsland = "DesertIslandSilhouette";

        private struct Link
        {
            public string Destination, Name, Required, Locked;
            public bool AlsoDeparts;
        }

        private static readonly Link TutorialBoat = new Link
        {
            Destination = CavesScene, Name = CavesName, Required = StageProgress.Tutorial,
            Locked = "Cavendish still needs you here before you can sail."
        };
        private static readonly Link CavesBoat = new Link
        {
            Destination = MudlandsScene, Name = MudlandsName, Required = SignalLost.Story.CavesStory.HomeStage,
            Locked = "Cavendish won't sail until the caves give back what they took.", AlsoDeparts = true
        };
        private static readonly Link MudlandsBoat = new Link
        {
            Destination = DesertScene, Name = DesertName, Required = StageProgress.Mudlands, Locked = MudlandsLocked, AlsoDeparts = true
        };
        private static readonly Link DesertBoat = new Link
        {
            Destination = WastelandScene, Name = WastelandName, Required = StageProgress.Desert, Locked = "Recover the Engine Core before you set sail."
        };

        [MenuItem("Signal Lost/Islands/Link Stage Order")]
        public static void LinkAll()
        {
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var log = new List<string>();

            // The desert's departure dock and camp live in prefabs; set them there first so the scene keeps no override.
            GameObject environment = PrefabUtility.LoadPrefabContents(DesertDunesBuilder.EnvironmentPrefabPath);
            try
            {
                int changed = 0;
                foreach (IslandDock dock in environment.GetComponentsInChildren<IslandDock>(true))
                    if (dock.DockRole == IslandDock.Role.Departure) changed += Apply(dock, DesertBoat);
                if (changed > 0) PrefabUtility.SaveAsPrefabAsset(environment, DesertDunesBuilder.EnvironmentPrefabPath);
                log.Add($"desert environment prefab: {changed} change(s)");
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(environment);
            }
            log.Add("desert camp prefab: " + LinkCampPrefab(BaseCampBuilder.DesertPrefabPath, BaseCampBuilder.StandSet.Desert) + " change(s)");
            log.Add("caves camp prefab: " + LinkCampPrefab(CrystalCavesBuilder.CampPrefabPath, BaseCampBuilder.StandSet.Caves) + " change(s)");

            log.Add(LinkScene(TutorialLevelBuilder.ScenePath, () =>
            {
                int changed = 0;
                foreach (IslandDock dock in Docks()) if (dock.DockRole == IslandDock.Role.Departure) changed += Apply(dock, TutorialBoat);
                GameObject horizon = GameObject.Find(OldTutorialHorizonIsland);
                if (horizon != null)
                {
                    horizon.name = TutorialHorizonIsland;
                    changed++;
                }
                return changed;
            }));
            log.Add(LinkScene(CrystalCavesBuilder.ScenePath, () =>
            {
                int changed = 0;
                foreach (IslandDock dock in Docks()) changed += Apply(dock, CavesBoat);
                return changed;
            }));
            log.Add(LinkScene(MudlandsBuilder.ScenePath, () =>
            {
                int changed = 0;
                foreach (IslandDock dock in Docks()) changed += Apply(dock, MudlandsBoat);
                // The Mudlands' camp is the base camp placed in the scene, its later stands added by the builder.
                Transform camp = SceneCamp();
                if (camp != null) changed += SyncStands(camp, BaseCampBuilder.StandSet.Mudlands, camp.GetComponent<IslandCamp>());
                return changed;
            }));
            log.Add(LinkScene(CoreSceneSetup.DesertPath, () =>
            {
                int changed = 0;
                foreach (IslandDock dock in Docks()) if (dock.DockRole == IslandDock.Role.Departure) changed += Apply(dock, DesertBoat);
                foreach (DesertStageExit exit in Object.FindObjectsByType<DesertStageExit>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                {
                    var data = new SerializedObject(exit);
                    changed += Set(data, "nextStageScene", WastelandScene) + Set(data, "nextStageName", WastelandName);
                    data.ApplyModifiedPropertiesWithoutUndo();
                }
                return changed;
            }));
            Debug.Log("STAGE_ORDER_LINKED " + string.Join("; ", log));
        }

        [MenuItem("Signal Lost/Islands/Validate Stage Order")]
        public static void ValidateAll()
        {
            var problems = new List<string>();
            void Check(string where, IslandDock dock, Link link)
            {
                if (dock == null) { problems.Add(where + ": no dock"); return; }
                var data = new SerializedObject(dock);
                if (data.FindProperty("destinationScene").stringValue != link.Destination) problems.Add($"{where}: sails to '{data.FindProperty("destinationScene").stringValue}', expected '{link.Destination}'");
                if (data.FindProperty("requiredStage").stringValue != link.Required) problems.Add($"{where}: waits for '{data.FindProperty("requiredStage").stringValue}', expected '{link.Required}'");
                if (data.FindProperty("destinationName").stringValue != link.Name) problems.Add($"{where}: named '{data.FindProperty("destinationName").stringValue}', expected '{link.Name}'");
                if (!dock.Departs) problems.Add(where + ": its boat doesn't depart");
            }
            IslandDock Find(IslandDock.Role role)
            {
                foreach (IslandDock dock in Docks()) if (dock.DockRole == role) return dock;
                return null;
            }
            void Stands(string where, BaseCampBuilder.StandSet level)
            {
                int[] expected = Expected(level);
                int[] found = Object.FindObjectsByType<TrophyStand>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                    .Select(stand => stand.Index).OrderBy(i => i).ToArray();
                if (!found.SequenceEqual(expected))
                    problems.Add($"{where}: camp stands {string.Join(",", found)}, expected {string.Join(",", expected)}");
            }

            EditorSceneManager.OpenScene(TutorialLevelBuilder.ScenePath, OpenSceneMode.Single);
            Check("Crash Meadow", Find(IslandDock.Role.Departure), TutorialBoat);
            if (GameObject.Find(TutorialHorizonIsland) == null) problems.Add("Crash Meadow: no " + TutorialHorizonIsland);

            EditorSceneManager.OpenScene(CrystalCavesBuilder.ScenePath, OpenSceneMode.Single);
            Check("the Crystal Caves", Find(IslandDock.Role.Arrival), CavesBoat);
            Stands("the Crystal Caves", BaseCampBuilder.StandSet.Caves);

            EditorSceneManager.OpenScene(MudlandsBuilder.ScenePath, OpenSceneMode.Single);
            Check("the Mudlands", Find(IslandDock.Role.Arrival), MudlandsBoat);
            Stands("the Mudlands", BaseCampBuilder.StandSet.Mudlands);

            EditorSceneManager.OpenScene(CoreSceneSetup.DesertPath, OpenSceneMode.Single);
            if (Find(IslandDock.Role.Arrival) == null) problems.Add("the Desert Dunes: no arrival dock");
            Check("the Desert Dunes", Find(IslandDock.Role.Departure), DesertBoat);
            Stands("the Desert Dunes", BaseCampBuilder.StandSet.Desert);
            foreach (DesertStageExit exit in Object.FindObjectsByType<DesertStageExit>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (new SerializedObject(exit).FindProperty("nextStageScene").stringValue != WastelandScene) problems.Add("the Desert Dunes: the stage exit doesn't lead to the Wasteland");

            EditorSceneManager.OpenScene(FinaleBuilder.ScenePath, OpenSceneMode.Single);
            if (Find(IslandDock.Role.Arrival) == null) problems.Add("the Wasteland: no arrival dock");

            foreach (string scene in new[] { CavesScene, MudlandsScene, DesertScene, WastelandScene })
            {
                bool listed = false;
                foreach (EditorBuildSettingsScene entry in EditorBuildSettings.scenes)
                    if (entry.enabled && System.IO.Path.GetFileNameWithoutExtension(entry.path) == scene) listed = true;
                if (!listed) problems.Add(scene + " is not in the build's scene list");
            }

            if (problems.Count > 0) throw new InvalidOperationException("Stage order problems:\n" + string.Join("\n", problems));
            Debug.Log("STAGE_ORDER_VALID tutorial -> caves -> Mudlands -> desert -> Wasteland");
        }

        public static void LinkBatch() => Batch(LinkAll);
        public static void ValidateBatch() => Batch(ValidateAll);

        private static void Batch(Action action)
        {
            try
            {
                action();
                EditorApplication.Exit(0);
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
                EditorApplication.Exit(1);
            }
        }

        // ---------- Camps ----------

        /// <summary>The stand save slots a level's camp shows: the tutorial's, then every level sailed up to and including it.</summary>
        public static int[] Expected(BaseCampBuilder.StandSet level) =>
            new[] { BaseCampBuilder.StandSet.Tutorial }.Concat(BaseCampBuilder.SetsUpTo(level))
                .SelectMany(set => Enumerable.Range(BaseCampBuilder.FirstStandIndex(set), BaseCampBuilder.StandCount(set)))
                .OrderBy(i => i).ToArray();

        private static int LinkCampPrefab(string path, BaseCampBuilder.StandSet level)
        {
            GameObject root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                int changed = SyncStands(root.transform, level, root.GetComponent<IslandCamp>());
                if (changed > 0) PrefabUtility.SaveAsPrefabAsset(root, path);
                return changed;
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        // The base camp in the open scene: the parent of the tutorial's stand group.
        private static Transform SceneCamp()
        {
            foreach (TrophyStand stand in Object.FindObjectsByType<TrophyStand>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (stand.Index == 0 && stand.transform.parent != null) return stand.transform.parent.parent;
            return null;
        }

        /// <summary>
        /// Gives a camp the stand groups of every level sailed before <paramref name="level"/> and its own, adding missing
        /// groups (in that level's style, at its usual angles) and removing ones sailed later. With an
        /// <see cref="IslandCamp"/>, added groups also go up with the camp's pieces, before the campfire.
        /// </summary>
        private static int SyncStands(Transform camp, BaseCampBuilder.StandSet level, IslandCamp island)
        {
            var wanted = new HashSet<BaseCampBuilder.StandSet>(BaseCampBuilder.SetsUpTo(level)) { BaseCampBuilder.StandSet.Tutorial };
            int changed = 0;
            var removed = new List<Transform>();
            var added = new List<Transform>();
            foreach (BaseCampBuilder.StandSet set in Enum.GetValues(typeof(BaseCampBuilder.StandSet)))
            {
                if (set == BaseCampBuilder.StandSet.Tutorial) continue; // comes with the base camp
                Transform group = camp.Find(BaseCampBuilder.StandGroupName(set));
                if (wanted.Contains(set) && group == null)
                {
                    added.Add(BaseCampBuilder.AddStands(camp, set));
                    changed++;
                }
                // A set whose size changed (12-06: the Mudlands went from 1 stand to 4): rebuilt at its new angles.
                else if (wanted.Contains(set) && group.GetComponentsInChildren<TrophyStand>(true).Length != BaseCampBuilder.StandCount(set))
                {
                    removed.Add(group);
                    group.name += " (old)";
                    added.Add(BaseCampBuilder.AddStands(camp, set));
                    changed++;
                }
                else if (!wanted.Contains(set) && group != null)
                {
                    removed.Add(group);
                    changed++;
                }
            }
            if (island != null && changed > 0)
            {
                var data = new SerializedObject(island);
                SerializedProperty list = data.FindProperty("pieces");
                var pieces = new List<Transform>();
                for (int i = 0; i < list.arraySize; i++)
                    if (list.GetArrayElementAtIndex(i).objectReferenceValue is Transform piece && piece != null && !removed.Contains(piece)) pieces.Add(piece);
                int fire = pieces.FindIndex(piece => piece.name == "Campfire");
                pieces.InsertRange(fire < 0 ? pieces.Count : fire, added);
                list.arraySize = pieces.Count;
                for (int i = 0; i < pieces.Count; i++) list.GetArrayElementAtIndex(i).objectReferenceValue = pieces[i];
                data.ApplyModifiedPropertiesWithoutUndo();
            }
            foreach (Transform group in removed) Object.DestroyImmediate(group.gameObject);
            return changed;
        }

        // ---------- Helpers ----------

        private static IEnumerable<IslandDock> Docks() =>
            Object.FindObjectsByType<IslandDock>(FindObjectsInactive.Include, FindObjectsSortMode.None);

        private static string LinkScene(string path, Func<int> link)
        {
            Scene scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
            int changed = link();
            if (changed > 0)
            {
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
            }
            return $"{scene.name}: {changed} change(s)";
        }

        private static int Apply(IslandDock dock, Link link)
        {
            var data = new SerializedObject(dock);
            int changed = Set(data, "destinationScene", link.Destination) + Set(data, "destinationName", link.Name)
                + Set(data, "requiredStage", link.Required) + Set(data, "lockedMessage", link.Locked);
            if (dock.DockRole == IslandDock.Role.Arrival && data.FindProperty("alsoDeparts").boolValue != link.AlsoDeparts)
            {
                data.FindProperty("alsoDeparts").boolValue = link.AlsoDeparts;
                changed++;
            }
            data.ApplyModifiedPropertiesWithoutUndo();
            return changed;
        }

        private static int Set(SerializedObject data, string property, string value)
        {
            SerializedProperty field = data.FindProperty(property);
            if (field.stringValue == value) return 0;
            field.stringValue = value;
            return 1;
        }
    }
}
