using System;
using System.Collections.Generic;
using System.Linq;
using SignalLost.Player;
using SignalLost.Story;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace SignalLost.Editor
{
    /// <summary>
    /// Builds Scenes/Prologue.unity (12-06, docs/cutscenes.md): the night before the crash, which New Game plays before
    /// the Tutorial. The scene is only the shared Player and GameSystems prefabs (the cutscene's camera needs the
    /// player), a sun, and the <see cref="Prologue"/> director, which builds space and the ship at runtime. Also puts the
    /// scene in the build list straight after the title screen.
    /// Menu: Signal Lost > Scenes > Build Prologue. Batch: -executeMethod SignalLost.Editor.PrologueBuilder.BuildBatch.
    /// </summary>
    internal static class PrologueBuilder
    {
        public const string ScenePath = "Assets/Scenes/Prologue.unity";
        // Where the player waits for the first frame, on a hidden floor well away from the ship.
        private static readonly Vector3 Waiting = new Vector3(0f, -1000f, 0f);

        [MenuItem("Signal Lost/Scenes/Build Prologue")]
        public static void Build()
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            RenderSettings.skybox = null;
            RenderSettings.fog = false;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.16f, 0.18f, 0.24f);

            var sun = new GameObject("Sun").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = new Color(1f, 0.96f, 0.88f);
            sun.intensity = 1.4f;
            sun.shadows = LightShadows.Soft;
            sun.transform.rotation = Quaternion.Euler(24f, 130f, 0f); // from ahead, high and to port
            RenderSettings.sun = sun;

            var floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            floor.name = "Waiting Floor (hidden)";
            floor.transform.position = Waiting + Vector3.down * 0.5f;
            floor.transform.localScale = new Vector3(10f, 1f, 10f);
            UnityEngine.Object.DestroyImmediate(floor.GetComponent<MeshRenderer>());

            var player = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(CorePrefabBuilder.PlayerPath), scene);
            player.transform.SetPositionAndRotation(Waiting + Vector3.up * 0.05f, Quaternion.identity);
            var gear = new SerializedObject(player.GetComponent<PlayerGear>());
            gear.FindProperty("startingItems").arraySize = 0; // nothing in hand: the scotch is the cutscene's own
            gear.ApplyModifiedPropertiesWithoutUndo();
            var spawn = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(CorePrefabBuilder.SpawnPath), scene);
            spawn.transform.SetPositionAndRotation(Waiting, Quaternion.identity);
            PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(CorePrefabBuilder.SystemsPath), scene);

            new GameObject("Prologue").AddComponent<Prologue>();

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
            AddToBuild();
            Debug.Log("PROLOGUE_BUILT");
        }

        /// <summary>Puts the Prologue straight after the title screen in the build list (once).</summary>
        public static void AddToBuild()
        {
            List<EditorBuildSettingsScene> scenes = EditorBuildSettings.scenes.Where(s => s.path != ScenePath).ToList();
            int menu = scenes.FindIndex(s => s.path == CoreSceneSetup.MainMenuPath);
            scenes.Insert(menu >= 0 ? menu + 1 : 0, new EditorBuildSettingsScene(ScenePath, true));
            EditorBuildSettings.scenes = scenes.ToArray();
        }

        public static void BuildBatch()
        {
            try
            {
                Build();
                AssetDatabase.SaveAssets();
                EditorApplication.Exit(0);
            }
            catch (Exception exception)
            {
                Debug.LogError("PROLOGUE_BUILD_FAILED: " + exception);
                EditorApplication.Exit(1);
            }
        }
    }
}
