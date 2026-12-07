using System;
using System.Collections;
using System.IO;
using SignalLost.Effects;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

// Scratch-project-only smoke test (12-06): the voxel fire. Lines up every kind of fire in an empty dusk scene with bloom
// and saves stills (Logs/Fire_*.png): small and big ground fires, a jet, the Meadow's Campfire and ElectricalFire
// prefabs, a Fire prefab, and an explosion. Checks the fire systems draw cubes on the Voxel Fire material, and no errors.
[InitializeOnLoad]
public static class FireLookSmoke
{
    const string Key = "SignalLost.FireLookSmoke";
    static readonly System.Text.StringBuilder log = new System.Text.StringBuilder();
    static IEnumerator run;
    static int errors;

    static FireLookSmoke() { EditorApplication.update += Tick; }

    public static void Start()
    {
        string project = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
        string temp = Path.GetFullPath(Path.GetTempPath()).TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;
        if (!Application.isBatchMode || !project.StartsWith(temp, StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Run this test only in a disposable batch-mode project under the system temp directory.");
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene(), "Assets/FireLookSmoke.unity");
        SessionState.SetInt(Key, 1);
        SessionState.SetFloat(Key + "Start", (float)EditorApplication.timeSinceStartup);
        EditorApplication.EnterPlaymode();
    }

    static void Tick()
    {
        int state = SessionState.GetInt(Key, 0);
        if (state == 0 || state == 3) return;
        if (EditorApplication.timeSinceStartup - SessionState.GetFloat(Key + "Start", 0) > 180) { Fail(new Exception("Timed out.")); return; }
        if (!EditorApplication.isPlaying || EditorApplication.isCompiling) return;
        if (state == 1)
        {
            SessionState.SetInt(Key, 2);
            Application.logMessageReceived += (m, s, t) => { if (t == LogType.Error || t == LogType.Exception) { errors++; log.AppendLine("ERROR: " + m); } };
            run = Run();
        }
        try { if (run != null && !run.MoveNext()) { run = null; Finish(); } }
        catch (Exception error) { run = null; Fail(error); }
    }

    static double waitUntil;
    static IEnumerable Wait(double seconds)
    {
        waitUntil = EditorApplication.timeSinceStartup + seconds;
        while (EditorApplication.timeSinceStartup < waitUntil) yield return null;
    }

    static Camera camera;

    static IEnumerator Run()
    {
        // Dusk: a low warm sun, a dark ground, bloom.
        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.18f, 0.2f, 0.26f);
        var sun = new GameObject("Sun").AddComponent<Light>();
        sun.type = LightType.Directional;
        sun.intensity = 0.35f;
        sun.color = new Color(0.6f, 0.65f, 0.85f);
        sun.transform.rotation = Quaternion.Euler(20f, -40f, 0f);
        GameObject ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
        ground.transform.localScale = Vector3.one * 6f;
        var groundMaterial = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        groundMaterial.SetColor("_BaseColor", new Color(0.22f, 0.24f, 0.2f));
        ground.GetComponent<Renderer>().sharedMaterial = groundMaterial;

        var volume = new GameObject("Bloom").AddComponent<Volume>();
        volume.isGlobal = true;
        var profile = ScriptableObject.CreateInstance<VolumeProfile>();
        Bloom bloom = profile.Add<Bloom>(true);
        bloom.intensity.Override(1.1f);
        bloom.threshold.Override(1f);
        Tonemapping tone = profile.Add<Tonemapping>(true);
        tone.mode.Override(TonemappingMode.ACES);
        volume.sharedProfile = profile;

        camera = new GameObject("Camera").AddComponent<Camera>();
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = new Color(0.08f, 0.09f, 0.14f);
        camera.fieldOfView = 45f;
        camera.allowHDR = true;
        camera.GetUniversalAdditionalCameraData().renderPostProcessing = true;

        FireEffect small = FireEffect.Spawn(new Vector3(-6f, 0f, 0f), 0.4f);
        FireEffect big = FireEffect.Spawn(new Vector3(0f, 0f, 0f), 1.6f);
        var jetHolder = new GameObject("Jet Holder").transform;
        jetHolder.position = new Vector3(6f, 1.2f, 0f);
        FireEffect jet = FireEffect.SpawnJet(jetHolder, Vector3.zero, Quaternion.Euler(0f, -90f, 0f), 0.3f, 2.5f);
        GameObject camp = Place("Assets/Prefabs/Enviornment objects/TutorialMeadow/Effects/Campfire.prefab", new Vector3(-6f, 0f, 8f));
        GameObject electrical = Place("Assets/Prefabs/Enviornment objects/TutorialMeadow/Effects/ElectricalFire.prefab", new Vector3(0f, 0f, 8f));
        GameObject prefab = Place("Assets/Prefabs/Effects/Fire.prefab", new Vector3(6f, 0f, 8f));
        foreach (object _ in Wait(3)) yield return null;

        Check(Voxel(small.gameObject) && Voxel(big.gameObject) && Voxel(jet.gameObject), "Spawned ground fires and the jet draw voxel cubes.");
        Check(camp != null && Voxel(camp), "The Campfire prefab's flames are voxel cubes.");
        Check(electrical != null && Voxel(electrical), "The ElectricalFire prefab's flames are voxel cubes.");
        Check(prefab != null && Voxel(prefab), "The Fire prefab burns in voxels.");
        int alive = 0;
        foreach (ParticleSystem ps in big.GetComponentsInChildren<ParticleSystem>()) alive += ps.particleCount;
        Check(alive > 150, $"The big fire has plenty of cubes alive ({alive}).");

        Shoot(new Vector3(0f, 4f, -13f), new Vector3(0f, 1.2f, 2f), "Fire_Row");
        Shoot(new Vector3(0f, 2.6f, -7.5f), new Vector3(0f, 1.6f, 0f), "Fire_Big");
        Shoot(new Vector3(-6f, 1.3f, 5.6f), new Vector3(-6f, 0.5f, 8f), "Fire_Campfire");
        Shoot(new Vector3(0f, 1.6f, 5.2f), new Vector3(0f, 0.6f, 8f), "Fire_Electrical");
        Shoot(new Vector3(6f, 1.6f, -3f), new Vector3(5f, 1.2f, 0f), "Fire_Jet");

        ParticleBurst.Explosion(new Vector3(0f, 1.5f, -4f), 2.5f);
        foreach (object _ in Wait(0.12)) yield return null;
        var bursts = GameObject.Find("Fireball Bursts");
        Check(bursts != null && bursts.GetComponent<ParticleSystemRenderer>().renderMode == ParticleSystemRenderMode.Mesh &&
              bursts.GetComponent<ParticleSystem>().particleCount > 60, "An explosion's fireball is a burst of voxel cubes.");
        Shoot(new Vector3(0f, 3f, -12f), new Vector3(0f, 1.6f, -4f), "Fire_Explosion");
    }

    static GameObject Place(string path, Vector3 at)
    {
        var asset = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (asset == null) { log.AppendLine("missing " + path); return null; }
        var go = UnityEngine.Object.Instantiate(asset, at, Quaternion.identity);
        foreach (ParticleSystem ps in go.GetComponentsInChildren<ParticleSystem>()) ps.Play();
        return go;
    }

    // At least one of its fire systems draws cubes on the Voxel Fire material.
    static bool Voxel(GameObject go)
    {
        foreach (ParticleSystemRenderer r in go.GetComponentsInChildren<ParticleSystemRenderer>(true))
            if (r.renderMode == ParticleSystemRenderMode.Mesh && r.sharedMaterial != null && r.sharedMaterial.shader != null &&
                r.sharedMaterial.shader.name == "Signal Lost/Voxel Fire" && r.GetComponent<ParticleSystem>().particleCount > 0)
                return true;
        return false;
    }

    static void Shoot(Vector3 from, Vector3 at, string name)
    {
        camera.transform.position = from;
        camera.transform.LookAt(at);
        var rt = new RenderTexture(1280, 720, 24, RenderTextureFormat.ARGB32);
        camera.targetTexture = rt;
        camera.Render();
        RenderTexture.active = rt;
        var tex = new Texture2D(1280, 720, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0);
        tex.Apply();
        File.WriteAllBytes("Logs/" + name + ".png", tex.EncodeToPNG());
        RenderTexture.active = null;
        camera.targetTexture = null;
        rt.Release();
        log.AppendLine("Captured Logs/" + name + ".png");
    }

    static void Check(bool ok, string what)
    {
        if (!ok) throw new Exception("FAILED: " + what);
        log.AppendLine(what);
    }

    static void Finish()
    {
        if (errors > 0) { Fail(new Exception(errors + " errors logged.")); return; }
        log.AppendLine("PASS");
        File.WriteAllText("Logs/FireLookSmoke.txt", log.ToString());
        EditorApplication.Exit(0);
    }

    static void Fail(Exception error)
    {
        SessionState.SetInt(Key, 3);
        log.AppendLine("FAIL: " + error);
        File.WriteAllText("Logs/FireLookSmoke.txt", log.ToString());
        Debug.LogException(error);
        EditorApplication.Exit(1);
    }
}
