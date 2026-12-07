using System;
using System.IO;
using SignalLost.Editor;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;

// Scratch-project-only build step (12-07): rebuilds the Crystal Caves for the cut-down ledge (Adam's playtest round 3).
// 1. Regenerates the environment prefab and its meshes from the builder scripts (the ledge oval, its cliff and the
//    invisible wall), 2. re-bakes the scene's NavMesh into the existing NavMesh asset (keeping its GUID), 3. re-installs
//    the story (jobs, tasks, bosses, chamber, fodder, Knuckle Down), which validates the level and the story.
// Run in batch mode in a disposable copy of the project; copy the changed assets back by hand.
public static class CavesShrinkBuild
{
    const string NavMeshPath = "Assets/Scenes/Large Areas/CrystalCavesNavMesh.asset";

    public static void Start()
    {
        string project = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
        string temp = Path.GetFullPath(Path.GetTempPath()).TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;
        if (!Application.isBatchMode || !project.StartsWith(temp, StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Run this only in a disposable batch-mode project under the system temp directory.");
        try
        {
            CrystalCavesBuilder.RebuildEnvironment();
            Debug.Log("CAVES_SHRINK: environment rebuilt");

            EditorSceneManager.OpenScene(CrystalCavesBuilder.ScenePath);
            NavMeshSurface surface = UnityEngine.Object.FindAnyObjectByType<NavMeshSurface>();
            if (surface == null) throw new InvalidOperationException("No NavMeshSurface in the Crystal Caves.");
            // The story's walkers would punch holes in the bake: bake with them out of the way, as the level's creation did.
            GameObject story = GameObject.Find("Crystal Caves Story");
            if (story != null) UnityEngine.Object.DestroyImmediate(story);
            GameObject hud = GameObject.Find("Mini-Boss HUD");
            if (hud != null) UnityEngine.Object.DestroyImmediate(hud);
            Physics.SyncTransforms();
            NavMeshData existing = AssetDatabase.LoadAssetAtPath<NavMeshData>(NavMeshPath);
            surface.BuildNavMesh();
            if (existing != null)
            {
                EditorUtility.CopySerialized(surface.navMeshData, existing);
                surface.navMeshData = existing;
                EditorUtility.SetDirty(existing);
            }
            else AssetDatabase.CreateAsset(surface.navMeshData, NavMeshPath);
            EditorUtility.SetDirty(surface);
            EditorSceneManager.MarkSceneDirty(surface.gameObject.scene);
            EditorSceneManager.SaveScene(surface.gameObject.scene);
            AssetDatabase.SaveAssets();
            Debug.Log("CAVES_SHRINK: NavMesh baked");

            CrystalCavesBuilder.InstallStory();
            AssetDatabase.SaveAssets();
            Debug.Log("CAVES_SHRINK_DONE");
            EditorApplication.Exit(0);
        }
        catch (Exception error)
        {
            Debug.LogException(error);
            Debug.Log("CAVES_SHRINK_FAILED");
            EditorApplication.Exit(1);
        }
    }
}
