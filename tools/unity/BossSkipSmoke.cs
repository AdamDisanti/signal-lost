// Copy-only smoke (never in the real project). Batch, without -nographics so it can take pictures:
//   -executeMethod BossSkipSmoke.Start   (no -quit; it exits itself)
// Plays DesertDunes.unity from the start and tries the 12-06 boss skips (Progression.BossSkip):
// The dev menu's skip to Pitchclaw (was Page Down) from Act 1's welcome (Act 1, Act 2 and Cindermaw run through), then the skip (was Page Up) to
// Briarwing from there (Briarwing is beaten by then, so the desert reloads first). Each time it checks the boss is out
// with its gauntlet cleared and the player near it, then renders the player's own camera looking at the boss and
// checks the boss's skinned meshes match their bind poses and draw. Also checks the hat's propeller is shadow-only in
// first person. Writes boss_skip.txt and boss_skip_*.png to STAGE_SMOKE_OUT.
using System;
using System.Collections;
using System.IO;
using SignalLost.Enemies.Desert;
using SignalLost.Player;
using SignalLost.Progression;
using SignalLost.Story;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

[InitializeOnLoad]
public static class BossSkipSmoke
{
    private const string Key = "SignalLost.BossSkipSmoke";
    internal static bool done;
    internal static string report = "";
    internal static string error;
    private static BossSkipSmokeRunner runner;
    private static string Backup => CampSave.FilePath + ".smoke-backup";

    static BossSkipSmoke()
    {
        EditorApplication.update += Update;
        Application.logMessageReceived += (message, trace, type) =>
        {
            if (!SessionState.GetBool(Key, false) || !EditorApplication.isPlaying) return;
            if (type != LogType.Error && type != LogType.Exception && type != LogType.Assert) return;
            if (trace != null && trace.Contains("UnityEditor.Search")) return;
            error = message + "\n" + trace;
        };
    }

    private static void RestoreSave()
    {
        if (SessionState.GetBool(Key + "HadSave", false) && File.Exists(Backup)) File.Copy(Backup, CampSave.FilePath, true);
        else File.Delete(CampSave.FilePath);
        File.Delete(Backup);
    }

    public static void Start()
    {
        string project = Path.GetFullPath(Path.Combine(Application.dataPath, "..")).Replace('\\', '/');
        string temporary = Path.GetFullPath(Path.GetTempPath()).Replace('\\', '/').TrimEnd('/') + "/";
        if (!Application.isBatchMode || !project.StartsWith(temporary, StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Use only a disposable batch-mode project under the system temporary directory.");
        if (File.Exists(CampSave.FilePath)) File.Copy(CampSave.FilePath, Backup, true);
        else File.Delete(Backup);
        SessionState.SetBool(Key + "HadSave", File.Exists(CampSave.FilePath));
        File.Delete(CampSave.FilePath);
        EditorSceneManager.OpenScene("Assets/Scenes/Large Areas/DesertDunes.unity");
        SessionState.SetBool(Key, true);
        SessionState.SetFloat(Key + "Deadline", (float)EditorApplication.timeSinceStartup + 900);
        EditorApplication.EnterPlaymode();
    }

    internal static string Out => Environment.GetEnvironmentVariable("STAGE_SMOKE_OUT") ?? Path.GetTempPath();

    private static void Finish(bool pass, string message)
    {
        File.WriteAllText(Path.Combine(Out, "boss_skip.txt"), (pass ? "BOSS_SKIP_PASS: " : "BOSS_SKIP_FAIL: ") + message + "\n" + report);
        Debug.Log((pass ? "BOSS_SKIP_PASS: " : "BOSS_SKIP_FAIL: ") + message + "\n" + report);
        SessionState.SetBool(Key, false);
        RestoreSave();
        EditorApplication.Exit(pass ? 0 : 1);
    }

    private static void Update()
    {
        if (!SessionState.GetBool(Key, false)) return;
        try
        {
            if (error != null) throw new Exception(error);
            if (EditorApplication.timeSinceStartup > SessionState.GetFloat(Key + "Deadline", 0)) throw new Exception("timed out. So far: " + report);
            if (!EditorApplication.isPlaying || EditorApplication.isCompiling) return;
            if (runner == null && !done)
            {
                runner = new GameObject("Boss Skip Smoke").AddComponent<BossSkipSmokeRunner>();
                UnityEngine.Object.DontDestroyOnLoad(runner.gameObject);
            }
            if (done) Finish(true, "ok");
        }
        catch (Exception e)
        {
            Finish(false, e.Message);
        }
    }
}

public sealed class BossSkipSmokeRunner : MonoBehaviour
{
    private IEnumerator Start()
    {
        yield return new WaitForSeconds(2f);
        yield return Skip(BossSkip.Boss.Pitchclaw, DesertStory.PitchclawJob, false);
        yield return Skip(BossSkip.Boss.Briarwing, DesertStory.BriarwingJob, true);
        BossSkipSmoke.done = true;
    }

    private static void Note(string line)
    {
        BossSkipSmoke.report += line + "\n";
        Debug.Log("BOSS_SKIP: " + line);
    }

    private IEnumerator Skip(BossSkip.Boss boss, int job, bool reloads)
    {
        DesertStory before = FindAnyObjectByType<DesertStory>();
        float t0 = Time.time;
        BossSkip.Go(boss);
        if (reloads)
        {
            for (float t = 0f; t < 30f && FindAnyObjectByType<DesertStory>() == before; t += Time.unscaledDeltaTime) yield return null;
            if (FindAnyObjectByType<DesertStory>() == before) throw new Exception(boss + ": the desert didn't reload");
            Note(boss + ": the desert reloaded");
        }
        yield return new WaitForSeconds(1f);
        DesertStory story = FindAnyObjectByType<DesertStory>();
        for (float t = 0f; t < 400f && story != null && story.Skipping; t += Time.unscaledDeltaTime) yield return null;
        var jobs = (DesertStory.Job[])typeof(DesertStory).GetField("jobs", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).GetValue(story);
        int at = (int)typeof(DesertStory).GetField("job", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).GetValue(story);
        DesertMiniBoss target = jobs[job].boss;
        Note($"{boss}: skip took {Time.time - t0:0.0} s; job {at}, stage {story.Current}, gauntlet cleared {(jobs[job].gauntlet == null || jobs[job].gauntlet.Cleared)}, boss active {target.gameObject.activeInHierarchy}");
        if (at != job || (story.Current != DesertStory.Stage.Hunt && story.Current != DesertStory.Stage.Fight))
            throw new Exception(boss + ": not at the boss (job " + at + ", " + story.Current + ")");

        // Let it come in (Briarwing dives and lands), then look at it through the player's own camera.
        var player = FindAnyObjectByType<FirstPersonController>();
        // Stood idle in the fight, the player gets killed and respawns at camp: keep them alive for the checks.
        if (player.TryGetComponent(out SignalLost.Combat.Health keepAlive)) keepAlive.Invulnerable = true;
        string track = "";
        for (int s = 0; s < 9; s++)
        {
            var hp = player.GetComponent<SignalLost.Combat.Health>();
            track += $"{Vector3.Distance(player.transform.position, target.transform.position):0}m/{(hp != null ? hp.Current : -1):0}hp ";
            yield return new WaitForSeconds(1f);
        }
        Note($"{boss}: player each second (distance/health): {track}");
        Camera view = player.GetComponentInChildren<Camera>();
        float distance = Vector3.Distance(player.transform.position, target.transform.position);
        Note($"{boss}: player {distance:0.0} m from it, stage {story.Current}");
        if (distance > 80f) throw new Exception(boss + ": the player is " + distance + " m away");

        // 12-07: is it fighting (bar up), animating (wings actually moving) and not held? Give it up to 10 s to engage.
        for (float t = 0f; t < 10f && !target.Engaged; t += Time.deltaTime) yield return null;
        var engagedList = (System.Collections.IList)typeof(MiniBossHud).GetField("Engaged", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static).GetValue(null);
        Animator anim = target.GetComponentInChildren<Animator>();
        Transform wing = null;
        foreach (Transform t in target.GetComponentsInChildren<Transform>(true)) if (t.name == "WingForeL") { wing = t; break; }
        float wingTravel = 0f, moved = 0f;
        Quaternion lastWing = wing != null ? wing.localRotation : Quaternion.identity;
        Vector3 lastPos = target.transform.position;
        string states = "";
        for (float t = 0f; t < 6f; t += Time.deltaTime)
        {
            yield return null;
            if (wing != null) { wingTravel += Quaternion.Angle(lastWing, wing.localRotation); lastWing = wing.localRotation; }
            moved += Vector3.Distance(lastPos, target.transform.position); lastPos = target.transform.position;
            if (anim != null && anim.isActiveAndEnabled && Time.frameCount % 30 == 0)
            {
                var clips = anim.GetCurrentAnimatorClipInfo(0);
                states += (clips.Length > 0 ? clips[0].clip.name : "-") + "/" + ((target as DuelBoss) != null ? ((DuelBoss)target).CurrentMove : "") + " ";
            }
        }
        Note($"{boss}: engaged {target.Engaged}, held {target.Held}, bar up {engagedList.Contains(target)}, animator {(anim != null ? anim.isActiveAndEnabled + " ctrl " + (anim.runtimeAnimatorController != null ? anim.runtimeAnimatorController.name : "none") + " avatar " + (anim.avatar != null) : "none")}, wing turned {wingTravel:0} deg, body moved {moved:0.0} m in 6 s");
        Note($"{boss}: clips/moves: {states}");
        {
            var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.FlattenHierarchy;
            object fromHome = typeof(DesertMiniBoss).GetMethod("PlayerDistanceFromHome", flags)?.Invoke(target, null);
            object alive = null, tgt = null, home = null;
            for (Type ty = target.GetType(); ty != null; ty = ty.BaseType)
            {
                alive ??= ty.GetProperty("TargetAlive", flags | System.Reflection.BindingFlags.DeclaredOnly)?.GetValue(target);
                tgt ??= ty.GetProperty("Target", flags | System.Reflection.BindingFlags.DeclaredOnly)?.GetValue(target);
                home ??= ty.GetProperty("Home", flags | System.Reflection.BindingFlags.DeclaredOnly)?.GetValue(target);
            }
            Note($"{boss}: player from home {fromHome}, home {home}, boss at {target.transform.position}, target {(tgt as Component)?.name ?? "null"}, alive {alive}, dead {target.IsDead}, active {target.isActiveAndEnabled}");
        }
        if (!engagedList.Contains(target)) throw new Exception(boss + ": no health bar");
        if (wing != null && wingTravel < 20f) throw new Exception(boss + ": the wings aren't moving");

        foreach (SkinnedMeshRenderer skin in target.GetComponentsInChildren<SkinnedMeshRenderer>(true))
        {
            int poses = skin.sharedMesh != null ? skin.sharedMesh.bindposeCount : -1;
            int nulls = 0;
            foreach (Transform b in skin.bones) if (b == null) nulls++;
            Note($"{boss}: skin {skin.name}: bones {skin.bones.Length}, bind poses {poses}, missing {nulls}, enabled {skin.enabled && skin.gameObject.activeInHierarchy}");
            if (skin.bones.Length != poses || nulls > 0) throw new Exception(boss + ": " + skin.name + " doesn't match its bind poses: it won't draw");
        }

        Quaternion was = view.transform.rotation;
        Vector3 centre = target.transform.position + Vector3.up * 2f;
        foreach (Renderer r in target.GetComponentsInChildren<Renderer>()) { centre = r.bounds.center; break; }
        view.transform.LookAt(centre);
        var shot = new RenderTexture(640, 400, 24);
        RenderTexture keep = view.targetTexture;
        view.targetTexture = shot;
        yield return null;
        view.transform.LookAt(centre);
        view.Render();
        RenderTexture.active = shot;
        var picture = new Texture2D(640, 400, TextureFormat.RGB24, false);
        picture.ReadPixels(new Rect(0, 0, 640, 400), 0, 0);
        picture.Apply();
        RenderTexture.active = null;
        view.targetTexture = keep;
        view.transform.rotation = was;
        File.WriteAllBytes(Path.Combine(BossSkipSmoke.Out, "boss_skip_" + boss + ".png"), picture.EncodeToPNG());
        bool seen = false;
        foreach (Renderer r in target.GetComponentsInChildren<Renderer>()) seen |= r.isVisible;
        Note($"{boss}: drawn in the player's view: {seen}");
        if (!seen) throw new Exception(boss + ": not drawn by the player's camera");

        // The propeller hat: shadow only in first person.
        var body = player.GetComponent<PlayerBody>();
        Transform hat = body != null ? body.HatModel : null;
        if (hat != null && !PlayerBody.ThirdPerson)
        {
            Transform prop = hat.Find("Propeller");
            foreach (Renderer r in (prop != null ? prop : hat).GetComponentsInChildren<Renderer>())
                if (r.shadowCastingMode != ShadowCastingMode.ShadowsOnly) throw new Exception("the propeller draws in first person: " + r.name);
            Note("propeller: shadow only in first person");
        }
        else Note("propeller: no hat on (or third person), not checked");
    }
}
