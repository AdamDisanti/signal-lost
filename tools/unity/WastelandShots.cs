using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Batch-mode stills of the Wasteland's scenery (12-06): opens the scene and renders a few views to Logs/Wasteland_*.png.
/// Copy into Assets/Editor and run: Unity -batchmode -projectPath signal-lost -executeMethod WastelandShots.Run -quit
/// (not -nographics: it renders).
/// </summary>
public static class WastelandShots
{
    public static void Run()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/Large Areas/Wasteland.unity");
        var go = new GameObject("Shot Camera");
        var cam = go.AddComponent<Camera>();
        cam.fieldOfView = 55f;
        cam.farClipPlane = 1500f;
        Shot(cam, "Overview", new Vector3(-20f, 150f, -190f), new Vector3(10f, 0f, 10f));
        Shot(cam, "North", new Vector3(10f, 22f, 20f), new Vector3(20f, 8f, 90f));
        Shot(cam, "Camp", new Vector3(-30f, 14f, -40f), new Vector3(-70f, 4f, -50f));
        Shot(cam, "East", new Vector3(30f, 12f, -10f), new Vector3(80f, 5f, 15f));
        Shot(cam, "Ground", new Vector3(0f, 9f, -40f), new Vector3(8f, 0f, -22f));
        Shot(cam, "West", new Vector3(-20f, 16f, 10f), new Vector3(-90f, 4f, 30f));
        Debug.Log("WASTELAND_SHOTS_DONE");
    }

    private static void Shot(Camera cam, string name, Vector3 from, Vector3 at)
    {
        if (Physics.Raycast(new Vector3(from.x, 500f, from.z), Vector3.down, out RaycastHit hit, 1000f))
            from.y = Mathf.Max(from.y, hit.point.y + from.y * 0.5f);
        if (Physics.Raycast(new Vector3(at.x, 500f, at.z), Vector3.down, out RaycastHit hit2, 1000f)) at.y += hit2.point.y;
        cam.transform.position = from;
        cam.transform.LookAt(at);
        var rt = new RenderTexture(1600, 900, 24);
        cam.targetTexture = rt;
        cam.Render();
        RenderTexture.active = rt;
        var tex = new Texture2D(1600, 900, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, 1600, 900), 0, 0);
        tex.Apply();
        File.WriteAllBytes(Path.Combine("Logs", "Wasteland_" + name + ".png"), tex.EncodeToPNG());
        RenderTexture.active = null;
        cam.targetTexture = null;
        Object.DestroyImmediate(rt);
    }
}
