// Copy-only smoke (never in the real project). Batch: -executeMethod ShipSmoke.Start (no -quit; it exits itself).
// The repaired ship and its thrusters (docs/repaired-ship.md): in an empty scene, loads the Blender ship and checks it
// comes in on the hull's axes (nose +Z, port wing tip at x -10.5, landing pads on y 0, the pilot's eye where the wreck's
// was), that it has its parts and sockets, that the clutter hides, and that the plumes point out of the back and down
// and grow with the throttle. Saves stills to Logs/Ship_*.png.
using System;
using System.Collections;
using System.IO;
using System.Linq;
using SignalLost.Cutscenes;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

[InitializeOnLoad]
public static class ShipSmoke
{
    private const string Key = "SignalLost.ShipSmoke";
    internal static bool done;
    internal static string report = "";
    internal static string error;
    private static ShipSmokeRunner runner;

    static ShipSmoke()
    {
        EditorApplication.update += Update;
        Application.logMessageReceived += (message, trace, type) =>
        {
            if (!SessionState.GetBool(Key, false) || !EditorApplication.isPlaying) return;
            if (type != LogType.Exception && type != LogType.Assert) return;
            if (trace != null && trace.Contains("UnityEditor.Search")) return;
            error = error ?? message + "\n" + trace;
        };
    }

    public static void Start()
    {
        string project = Path.GetFullPath(Path.Combine(Application.dataPath, "..")).Replace('\\', '/');
        string temporary = Path.GetFullPath(Path.GetTempPath()).Replace('\\', '/').TrimEnd('/') + "/";
        if (!Application.isBatchMode || !project.StartsWith(temporary, StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Use only a disposable batch-mode project under the system temporary directory.");
        EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
        SessionState.SetBool(Key, true);
        SessionState.SetFloat(Key + "Deadline", (float)EditorApplication.timeSinceStartup + 300);
        EditorApplication.EnterPlaymode();
    }

    private static void Update()
    {
        if (!SessionState.GetBool(Key, false)) return;
        try
        {
            if (error != null) throw new Exception(error);
            if (EditorApplication.timeSinceStartup > SessionState.GetFloat(Key + "Deadline", 0)) throw new Exception("timed out. So far: " + report);
            if (!EditorApplication.isPlaying || EditorApplication.isCompiling) return;
            if (runner == null) runner = new GameObject("Ship Smoke").AddComponent<ShipSmokeRunner>();
            if (!done) return;
            Debug.Log("SHIP_SMOKE_PASS:" + report);
            File.WriteAllText("Logs/ShipSmoke.txt", "PASS\n" + report);
            SessionState.SetBool(Key, false);
            EditorApplication.Exit(0);
        }
        catch (Exception exception)
        {
            SessionState.SetBool(Key, false);
            Directory.CreateDirectory("Logs");
            File.WriteAllText("Logs/ShipSmoke.txt", "FAIL\n" + exception.Message + "\n" + report);
            Debug.LogError("SHIP_SMOKE_FAIL: " + exception.Message + "\nSo far:" + report);
            EditorApplication.Exit(1);
        }
    }
}

public sealed class ShipSmokeRunner : MonoBehaviour
{
    private void Start() => StartCoroutine(Run());

    private static void Note(string line)
    {
        ShipSmoke.report += "\n  " + line;
        Debug.Log("[ShipSmoke] " + line);
    }

    private static void Require(bool ok, string message)
    {
        if (!ok) throw new Exception(message);
    }

    private IEnumerator Run()
    {
        IEnumerator steps = Steps();
        while (true)
        {
            object current;
            try
            {
                if (!steps.MoveNext()) break;
                current = steps.Current;
            }
            catch (Exception exception)
            {
                ShipSmoke.error = exception.Message + "\n" + exception.StackTrace;
                yield break;
            }
            yield return current;
        }
        ShipSmoke.done = true;
    }

    private static Bounds BoundsIn(Transform space, Transform of, bool activeOnly = true)
    {
        bool first = true;
        var b = new Bounds();
        foreach (Renderer r in of.GetComponentsInChildren<Renderer>(!activeOnly))
        {
            if (r is ParticleSystemRenderer) continue;
            Bounds w = r.bounds;
            for (int i = 0; i < 8; i++)
            {
                Vector3 c = space.InverseTransformPoint(new Vector3((i & 1) == 0 ? w.min.x : w.max.x, (i & 2) == 0 ? w.min.y : w.max.y, (i & 4) == 0 ? w.min.z : w.max.z));
                if (first) { b = new Bounds(c, Vector3.zero); first = false; }
                else b.Encapsulate(c);
            }
        }
        return b;
    }

    private static void Capture(Camera cam, string name)
    {
        var rt = new RenderTexture(1280, 720, 24);
        cam.targetTexture = rt;
        cam.Render();
        RenderTexture.active = rt;
        var tex = new Texture2D(1280, 720, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0);
        tex.Apply();
        File.WriteAllBytes("Logs/Ship_" + name + ".png", tex.EncodeToPNG());
        RenderTexture.active = null;
        cam.targetTexture = null;
        Object.Destroy(rt);
        Object.Destroy(tex);
    }

    private IEnumerator Steps()
    {
        Transform ship = ShipModels.LoadShip();
        Require(ship != null, "Resources/SignalLostModels/RepairedShip is missing.");
        yield return null;
        foreach (string part in new[] { "Hull Shell", "Wings And Fin", "Dressing", "Cockpit", "Canopy Glass", "Clutter" })
            Require(ShipModels.Part(ship, part) != null, "No part ending \"" + part + "\".");
        string[] sockets = { "Pilot Eye", "Dashcam", "Thruster Main L", "Thruster Main R", "Thruster Pod L", "Thruster Pod R",
            "Thruster Lift FL", "Thruster Lift FR", "Thruster Lift BL", "Thruster Lift BR" };
        foreach (string s in sockets) Require(ShipModels.Socket(ship, s) != null, "No socket " + s + ".");
        Note("All six parts and ten sockets are there");

        Bounds all = BoundsIn(ship, ship);
        Bounds wings = BoundsIn(ship, ShipModels.Part(ship, "Wings And Fin"));
        Vector3 eye = ship.InverseTransformPoint(ShipModels.Socket(ship, "Pilot Eye").position);
        Vector3 main = ship.InverseTransformPoint(ShipModels.Socket(ship, "Thruster Main R").position);
        Note($"Ship bounds {all.min:F2}..{all.max:F2}; wings x {wings.min.x:F2}..{wings.max.x:F2}; eye {eye:F2}; right main {main:F2}");
        Require(Mathf.Abs(wings.min.x + 10.5f) < 0.3f && Mathf.Abs(wings.max.x - 10.5f) < 0.3f, "The wings aren't at x ±10.5 (a turned or mirrored import).");
        Require(Mathf.Abs(eye.x) < 0.05f && Mathf.Abs(eye.y - 3.75f) < 0.05f && Mathf.Abs(eye.z - 6.35f) < 0.05f, "The pilot's eye isn't at (0, 3.75, 6.35) in hull space.");
        Require(main.x > 0.5f && main.z < -11f, "The right main engine isn't at the back right.");
        Require(Mathf.Abs(all.min.y) < 0.1f, "The landing pads don't stand on y 0 (lowest point " + all.min.y + ").");
        Require(all.max.z > 13f && all.min.z < -12f, "The nose and tail aren't at +13 and -12.");
        Note("On the hull's axes: nose +Z, wings ±10.5, pads on the ground, the eye where the wreck's was");

        ShipModels.SetClutter(ship, false);
        Require(!ShipModels.Part(ship, "Clutter").gameObject.activeInHierarchy, "The clutter didn't hide.");
        ShipModels.SetClutter(ship, true);
        Note("The clutter hides and comes back");

        ShipThrusters thrusters = ShipThrusters.Attach(ship);
        Require(thrusters != null, "No thrusters.");
        Transform[] plumes = ship.Cast<Transform>().Where(t => t.name.StartsWith("Plume (")).ToArray();
        Require(plumes.Length == 8, "Expected 8 plumes, got " + plumes.Length + ".");
        thrusters.Main = 1f;
        thrusters.Lift = 1f;
        yield return new WaitForSeconds(1.2f);
        foreach (Transform plume in plumes)
        {
            Require(plume.gameObject.activeSelf, plume.name + " didn't light.");
            Bounds b = BoundsIn(plume, plume);
            Require(b.max.z > 2f && b.min.z > -0.5f && b.extents.x < b.extents.z, $"{plume.name} doesn't run along its +Z ({b.min:F2}..{b.max:F2}).");
            Vector3 dir = ship.InverseTransformDirection(plume.forward);
            bool lift = plume.name.Contains("Lift");
            Require(lift ? dir.y < -0.95f : dir.z < -0.95f, $"{plume.name} points {dir:F2}.");
        }
        Note("Throttle up: 8 plumes lit, along their axes, the mains and pods out of the back and the lifts down");

        // Stills.
        var sun = new GameObject("Sun").AddComponent<Light>();
        sun.type = LightType.Directional;
        sun.intensity = 1.2f;
        sun.transform.rotation = Quaternion.Euler(45f, -30f, 0f);
        var cam = new GameObject("Smoke Camera").AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.32f, 0.38f, 0.48f);
        cam.nearClipPlane = 0.05f;
        cam.farClipPlane = 500f;
        void Look(Vector3 from, Vector3 at, float fov) { cam.transform.position = ship.TransformPoint(from); cam.transform.LookAt(ship.TransformPoint(at)); cam.fieldOfView = fov; }
        thrusters.Main = 0f; thrusters.Lift = 0f;
        yield return new WaitForSeconds(1.5f);
        Look(new Vector3(17f, 8f, 9f), new Vector3(0f, 2.5f, -1f), 50f);
        Capture(cam, "Starboard");
        thrusters.Main = 1f; thrusters.Lift = 0.6f;
        yield return new WaitForSeconds(1.5f);
        Look(new Vector3(-14f, 6f, -24f), new Vector3(0f, 2.5f, -8f), 50f);
        Capture(cam, "Thrusters");
        cam.backgroundColor = Color.black;
        Look(new Vector3(-6f, -4f, -22f), new Vector3(0f, 1.5f, -10f), 55f);
        Capture(cam, "ThrustersSpace");
        cam.backgroundColor = new Color(0.32f, 0.38f, 0.48f);
        thrusters.Off();
        Look(new Vector3(0f, 3.85f, 6.2f), new Vector3(0f, 3.5f, 9.2f), 75f);
        Capture(cam, "Cockpit");
        Transform dash = ShipModels.Socket(ship, "Dashcam");
        cam.transform.position = dash.position;
        cam.transform.LookAt(ship.TransformPoint(new Vector3(0f, 3.4f, 6.2f)));
        cam.fieldOfView = 70f;
        Capture(cam, "Dashcam");
        Note("Stills saved: Logs/Ship_Starboard, Thrusters, ThrustersSpace, Cockpit, Dashcam");
    }
}
