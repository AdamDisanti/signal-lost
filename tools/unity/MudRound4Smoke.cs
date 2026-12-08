using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using SignalLost.Combat;
using SignalLost.Enemies.Desert;
using SignalLost.Inventory;
using SignalLost.Melee;
using SignalLost.Mudlands;
using SignalLost.Player;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Scratch-project-only smoke test (12-07, Adam's playtest round 4), in the Mudlands:
// 1. The bosses' health matches the Crystal Caves (Kong 880, Silt 1630, Granny 1850; Clutch 1100).
// 2. The car: the ride is 24 s; getting in raises health to 60%, and leaves it alone above that.
// 3. Three Gongs: near the gongs the hat won't fly (and a flight drops), away from them it does; a glowing arrow by
//    gong I points at the first stepping stone, and goes once gong I is rung.
// 4. Beating Clutch gives Knuckles II (item card, flag, the fists' tier).
// Writes Logs/MudRound4Smoke.txt and Logs/Gongs_Arrow.png.
[InitializeOnLoad]
public static class MudRound4Smoke
{
    const string Key = "SignalLost.MudRound4Smoke";
    static readonly StringBuilder log = new StringBuilder();
    static string Backup => SignalLost.Progression.CampSave.FilePath + ".mud-round4-backup";
    static IEnumerator<bool> run;
    static int errors;

    static MudRound4Smoke() { EditorApplication.update += Tick; }

    public static void Start()
    {
        string project = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
        string temp = Path.GetFullPath(Path.GetTempPath()).TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;
        if (!Application.isBatchMode || !project.StartsWith(temp, StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Run this test only in a disposable batch-mode project under the system temp directory.");
        SessionState.SetBool(Key + "HadSave", File.Exists(SignalLost.Progression.CampSave.FilePath));
        if (File.Exists(SignalLost.Progression.CampSave.FilePath)) File.Copy(SignalLost.Progression.CampSave.FilePath, Backup, true);
        File.Delete(SignalLost.Progression.CampSave.FilePath);
        EditorSceneManager.OpenScene("Assets/Scenes/Large Areas/Mudlands.unity");
        SessionState.SetInt(Key, 1);
        SessionState.SetFloat(Key + "Start", (float)EditorApplication.timeSinceStartup);
        EditorApplication.EnterPlaymode();
    }

    static void Tick()
    {
        int state = SessionState.GetInt(Key, 0);
        if (state == 0 || state == 3) return;
        if (EditorApplication.timeSinceStartup - SessionState.GetFloat(Key + "Start", 0) > 300) { Done(new Exception("Timed out.")); return; }
        if (!EditorApplication.isPlaying || EditorApplication.isCompiling) return;
        if (state == 1)
        {
            SessionState.SetInt(Key, 2);
            Application.logMessageReceived += (m, s, t) => { if (t == LogType.Exception && !(s ?? "").Contains("Search")) { errors++; log.AppendLine("ERROR: " + m + "\n" + s); } };
            run = Run();
        }
        try { if (run != null && !run.MoveNext()) { run = null; Done(null); } }
        catch (Exception error) { run = null; Done(error); }
    }

    static double until;
    static IEnumerable<bool> Wait(double seconds)
    {
        until = EditorApplication.timeSinceStartup + seconds;
        while (EditorApplication.timeSinceStartup < until) yield return true;
    }

    static void Check(bool ok, string what)
    {
        if (!ok) throw new Exception("FAILED: " + what);
        log.AppendLine(what);
    }

    static GameObject player;
    static void Place(Vector3 at)
    {
        var body = player.GetComponent<CharacterController>();
        body.enabled = false;
        player.transform.position = at + Vector3.up * 0.2f;
        body.enabled = true;
    }

    static IEnumerator<bool> Run()
    {
        foreach (bool _ in Wait(5)) yield return true;
        player = PlayerInventory.Current != null ? PlayerInventory.Current.gameObject : null;
        Check(player != null, "The Mudlands has a player.");
        var hp = player.GetComponent<Health>();
        var story = UnityEngine.Object.FindAnyObjectByType<MudlandsStory>();

        // 1. Boss health.
        var expected = new Dictionary<Type, float> { { typeof(KartKong), 880f }, { typeof(MudbenderOtter), 1630f }, { typeof(SlothWitch), 1850f }, { typeof(ClutchMcCheddar), 1100f } };
        foreach (var pair in expected)
        {
            var boss = (DesertMiniBoss)UnityEngine.Object.FindAnyObjectByType(pair.Key, FindObjectsInactive.Include);
            Check(boss != null && Mathf.Approximately(boss.GetComponent<Health>().Max, pair.Value), $"{pair.Key.Name}: {boss?.GetComponent<Health>().Max} health (want {pair.Value}).");
        }

        // 2. The car.
        var driving = DrunkDriving.Ensure(player);
        Check(Mathf.Approximately(driving.RideSeconds, 24f), $"A ride lasts {driving.RideSeconds} s (14 + 10).");
        hp.Invulnerable = false;
        hp.TakeDamage(hp.Current - hp.Max * 0.2f, null);
        Check(Mathf.Abs(hp.Normalized - 0.2f) < 0.01f, $"Hurt to {hp.Normalized:P0}.");
        { var sub = StartCar(driving); while (sub.MoveNext()) yield return true; }
        Check(hp.Normalized >= 0.599f && hp.Normalized < 0.61f, $"Getting in raised health to {hp.Normalized:P0} (60%).");
        driving.ForceEnd(false);
        foreach (bool _ in Wait(3)) yield return true;
        hp.Heal(hp.Max);
        hp.TakeDamage(hp.Max * 0.1f, null);
        float before = hp.Normalized;
        { var sub = StartCar(driving); while (sub.MoveNext()) yield return true; }
        Check(Mathf.Approximately(hp.Normalized, before), $"At {before:P0} getting in leaves health alone ({hp.Normalized:P0}).");
        driving.ForceEnd(false);
        foreach (bool _ in Wait(3)) yield return true;
        hp.Heal(hp.Max);

        // 3. Three Gongs.
        var stepField = typeof(MudlandsStory).GetField("step", BindingFlags.NonPublic | BindingFlags.Instance);
        stepField.SetValue(story, MudlandsStory.Step.Gongs);
        typeof(MudlandsStory).GetMethod("Setup", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(story, new object[] { MudlandsStory.Step.Gongs });
        PropellerHat.OwnedForTesting = true;
        var hat = player.GetComponent<PropellerHat>();
        Check(hat != null && hat.Owned, "The player has the propeller hat (testing).");
        var gongs = UnityEngine.Object.FindObjectsByType<SpiritGong>(FindObjectsInactive.Exclude).OrderBy(g => g.Order).ToArray();
        Check(gongs.Length == 3, "Three gongs.");
        Vector3 gongI = gongs[0].transform.position;
        Place(gongI + gongs[0].transform.forward * 3f);
        foreach (bool _ in Wait(1.5)) yield return true;
        Check(PropellerHat.Grounded, $"By gong I the hat is folded ({PropellerHat.GroundedReason}).");
        hat.ResetHat();
        Check(!hat.TryActivate(), "...and won't take off.");
        var arrow = story.CourseArrow;
        Check(arrow != null && arrow.Visible, "A glowing arrow shows by gong I.");
        var firstStone = UnityEngine.Object.FindObjectsByType<SinkingStone>(FindObjectsInactive.Exclude).OrderBy(s => Vector3.Distance(s.transform.position, gongI)).First();
        Vector3 pointing = arrow.transform.forward; pointing.y = 0f;
        Vector3 toStone = firstStone.transform.position - arrow.transform.position; toStone.y = 0f;
        float off = Vector3.Angle(pointing, toStone);
        Vector3 fromGong = firstStone.transform.position - gongI; fromGong.y = 0f;
        float along = Vector3.Angle(pointing, fromGong);
        float overStone = Vector2.Distance(new Vector2(arrow.transform.position.x, arrow.transform.position.z), new Vector2(firstStone.transform.position.x, firstStone.transform.position.z));
        Check(overStone < 0.5f && along < 10f, $"It hovers over the first stone ({overStone:0.0} m), pointing on along the course from gong I ({along:0} degrees off).");
        var renderer = arrow.GetComponentInChildren<MeshRenderer>();
        Check(renderer != null && renderer.sharedMaterial.GetColor("_EmissionColor").r > 1f && renderer.sharedMaterial.GetColor("_EmissionColor").b < 0.5f, "It glows yellow.");
        // Look at it for the still.
        Camera cam = Camera.main;
        Vector3 side = Vector3.Cross(Vector3.up, pointing.normalized);
        Vector3 eye = gongI - pointing.normalized * 3f + side * 2.5f;
        Place(eye);
        Vector3 look = arrow.transform.position - eye; look.y = 0f;
        player.transform.rotation = Quaternion.LookRotation(look);
        foreach (bool _ in Wait(1)) yield return true;
        Capture("Gongs_Arrow", cam);

        // Far from the gongs the hat flies; back near them it drops.
        Vector3 farAway = gongI + (gongI - gongs[2].transform.position).normalized * 80f;
        if (UnityEngine.AI.NavMesh.SamplePosition(farAway, out UnityEngine.AI.NavMeshHit far, 30f, UnityEngine.AI.NavMesh.AllAreas)) farAway = far.position;
        Place(farAway);
        foreach (bool _ in Wait(1)) yield return true;
        Check(!PropellerHat.Grounded, $"{Vector3.Distance(farAway, gongI):0} m from the gongs the hat isn't folded.");
        hat.ResetHat();
        Check(hat.TryActivate() && hat.Airborne, "...and it flies.");
        foreach (bool _ in Wait(0.5)) yield return true;
        Place(gongI + gongs[0].transform.forward * 3f + Vector3.up * 4f);
        foreach (bool _ in Wait(1)) yield return true;
        Check(!hat.Airborne, "Flying in to the gongs: the hat folds and the player drops.");
        hat.ResetHat();

        // Gong I rung: the arrow goes.
        Place(gongI + gongs[0].transform.forward * 2f);
        foreach (bool _ in Wait(0.5)) yield return true;
        gongs[0].Interact(UnityEngine.Object.FindAnyObjectByType<SignalLost.Player.PlayerInteractor>());
        foreach (bool _ in Wait(1.5)) yield return true;
        Check(gongs[0].Rung && !arrow.Visible, "Once gong I is rung the arrow fades away.");
        stepField.SetValue(story, MudlandsStory.Step.Dam);
        foreach (bool _ in Wait(0.5)) yield return true;
        Check(!PropellerHat.Grounded, "Off the Three Gongs job the hat flies anywhere again.");
        PropellerHat.OwnedForTesting = false;

        // 4. Clutch: Knuckles II.
        var unlock = player.GetComponent<KnuckleUnlock>();
        Check(unlock != null, "The player has the knuckle unlock.");
        unlock.Grant(1);
        var loadout = player.GetComponent<MeleeLoadout>();
        Check(loadout != null && loadout.KnuckleTier == 1, $"Knuckles I to start ({loadout?.KnuckleTier}).");
        var clutch = UnityEngine.Object.FindAnyObjectByType<ClutchMcCheddar>(FindObjectsInactive.Include);
        // Beaten: the same event the fight's end raises.
        var defeated = typeof(DesertMiniBoss).GetField("Defeated", BindingFlags.NonPublic | BindingFlags.Static).GetValue(null) as Action<DesertMiniBoss>;
        Check(defeated != null, "Something listens for beaten bosses.");
        defeated.Invoke(clutch);
        foreach (bool _ in Wait(0.5)) yield return true;
        Check(loadout.KnuckleTier == 2 && MudlandsProgress.Has(MudlandsProgress.KnucklesIIFlag), $"Beating Clutch gives Knuckles II (tier {loadout.KnuckleTier}, flag {MudlandsProgress.Has(MudlandsProgress.KnucklesIIFlag)}).");
        Check(errors == 0, "No exceptions.");
    }

    static IEnumerator<bool> StartCarRoutine(DrunkDriving driving)
    {
        bool started = false;
        for (int attempt = 0; attempt < 8 && !started; attempt++)
        {
            started = driving.TryStartFree();
            if (!started)
            {
                Place(player.transform.position + player.transform.forward * 25f + Vector3.up * 2f);
                foreach (bool _ in Wait(0.8)) yield return true;
            }
        }
        Check(started, "A car is on its way.");
        for (double t = EditorApplication.timeSinceStartup + 15; EditorApplication.timeSinceStartup < t && driving.Current != DrunkDriving.State.Driving;) yield return true;
        Check(driving.Current == DrunkDriving.State.Driving, "In the car.");
    }

    static IEnumerator<bool> StartCar(DrunkDriving driving) => StartCarRoutine(driving);

    static void Capture(string name, Camera camera)
    {
        if (camera == null) return;
        var rt = new RenderTexture(1280, 720, 24);
        camera.targetTexture = rt;
        camera.Render();
        camera.targetTexture = null;
        RenderTexture.active = rt;
        var tex = new Texture2D(1280, 720, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0);
        tex.Apply();
        RenderTexture.active = null;
        rt.Release();
        File.WriteAllBytes("Logs/" + name + ".png", tex.EncodeToPNG());
        log.AppendLine("  captured Logs/" + name + ".png");
    }

    static void Done(Exception error)
    {
        SessionState.SetInt(Key, 3);
        PropellerHat.OwnedForTesting = false;
        string path = SignalLost.Progression.CampSave.FilePath;
        if (SessionState.GetBool(Key + "HadSave", false) && File.Exists(Backup)) { File.Copy(Backup, path, true); File.Delete(Backup); }
        else if (File.Exists(path)) File.Delete(path);
        log.AppendLine(error == null ? "PASS" : "FAIL: " + error.Message);
        File.WriteAllText("Logs/MudRound4Smoke.txt", log.ToString());
        EditorApplication.Exit(error == null ? 0 : 1);
    }
}
