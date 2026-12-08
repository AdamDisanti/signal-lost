// Copy-only smoke (never in the real project). Batch, without -nographics so it can take pictures:
//   -executeMethod DesertAct2Smoke.Start   (no -quit; it exits itself)
// Plays DesertDunes.unity and runs the desert chain up to Act 3 (docs/desert-revamp.md): Act 1 through
// DesertStory.CompleteCurrentForTests (the snatch skipped, Briarwing killed), then Act 2 for real where it can be:
// Vrenn's intro, the salvage of his wrecked Skimmer, a failed and a passed timed repair, the Main Event's waves on the ruins and
// killed (with a wave called off by leaving the track and rerun), the start lights, Cindermaw's entrance from the
// tunnel, its defeat, the Track Champion card, the report's pay and the move on to Act 3. Takes pictures of the
// Speedway's pieces into the folder given by the SMOKE_PICTURES environment variable.
using System;
using System.Collections;
using System.IO;
using System.Linq;
using SignalLost.Combat;
using SignalLost.Enemies.Desert;
using SignalLost.Inventory;
using SignalLost.Player;
using SignalLost.Progression;
using SignalLost.Story;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

[InitializeOnLoad]
public static class DesertAct2Smoke
{
    private const string Key = "SignalLost.DesertAct2Smoke";
    internal static bool done;
    internal static string report = "";
    private static string error;
    private static DesertAct2SmokeRunner runner;
    private static string Backup => CampSave.FilePath + ".smoke-backup";

    static DesertAct2Smoke()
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

    private static void Update()
    {
        if (!SessionState.GetBool(Key, false)) return;
        try
        {
            Require(error == null, error);
            Require(EditorApplication.timeSinceStartup < SessionState.GetFloat(Key + "Deadline", 0), "timed out. So far: " + report);
            if (!EditorApplication.isPlaying || EditorApplication.isCompiling) return;
            if (runner == null) runner = new GameObject("Desert Act 2 Smoke").AddComponent<DesertAct2SmokeRunner>();
            if (!done) return;
            Debug.Log("DESERT_ACT2_PLAY_MODE_PASS:" + report);
            SessionState.SetBool(Key, false);
            RestoreSave();
            EditorApplication.Exit(0);
        }
        catch (Exception exception)
        {
            SessionState.SetBool(Key, false);
            RestoreSave();
            Debug.LogException(exception);
            Debug.Log("DESERT_ACT2_PLAY_MODE_FAIL after:" + report);
            EditorApplication.Exit(1);
        }
    }

    internal static void Require(bool ok, string message)
    {
        if (!ok) throw new InvalidOperationException(message);
    }
}

public sealed class DesertAct2SmokeRunner : MonoBehaviour
{
    private static void Note(string line)
    {
        DesertAct2Smoke.report += " " + line + ";";
        Debug.Log("SMOKE " + line);
    }

    private static void Require(bool ok, string message) => DesertAct2Smoke.Require(ok, message);

    private DesertStory story;
    private PlayerLife player;

    private IEnumerator Start()
    {
        yield return new WaitForSeconds(2f);
        story = FindAnyObjectByType<DesertStory>();
        player = FindAnyObjectByType<PlayerLife>();
        Require(story != null && player != null, "no DesertStory or player");
        PlayerInventory pockets = PlayerInventory.Current;
        Require(pockets != null, "no pockets");
        player.Health.Invulnerable = true; // the smoke checks the story, not the player's survival

        // The "]" testing tool (12-05): Act 1 skipped, stood at Cavendish's camp as Act 2 starts.
        if (Environment.GetEnvironmentVariable("SMOKE_CHEAT") == "1")
        {
            yield return CheatRun();
            yield break;
        }

        // Act 1, quickly, but the fry-up for real (11-28: the physics pan).
        bool cooked = false;
        for (int i = 0; i < 12 && story.Current != DesertStory.Stage.Hunt && story.Current != DesertStory.Stage.Fight; i++)
        {
            if (story.Current == DesertStory.Stage.Cooking && !cooked)
            {
                cooked = true;
                yield return RealCook();
                continue;
            }
            Note(story.CompleteCurrentForTests());
            yield return new WaitForSeconds(0.5f);
        }
        Require(cooked, "Act 1 never reached the cooking");
        Require(story.JobIndex == 0 && (story.Current == DesertStory.Stage.Hunt || story.Current == DesertStory.Stage.Fight), "Act 1 didn't reach Briarwing: " + story.Current);
        yield return Kill(story.CurrentJob.boss);
        Require(story.Current == DesertStory.Stage.Loot, "Briarwing's kill didn't move to Loot: " + story.Current);
        Note(story.CompleteCurrentForTests());
        Require(story.Current == DesertStory.Stage.Report, "no report after Briarwing: " + story.Current);
        int metal = pockets.Scrap(ScrapType.ScrapMetal);
        Note(story.CompleteCurrentForTests());
        Require(pockets.Scrap(ScrapType.ScrapMetal) == metal + 12, "the Briarwing report didn't pay 12 scrap metal");
        Require(story.Current == DesertStory.Stage.Track && story.JobIndex == 1, "the report didn't send us to the Speedway: " + story.Current);
        Require(SignalOn(story.Vrenn), "Vrenn's scanner signal is off");

        // Smoke over the Ruins (12-05): Vrenn's wrecked Skimmer, its parts thrown round the crash site.
        yield return Pictures();
        PitCrewTryout tryout = story.Tryout;
        Require(tryout.Parts.Count == 8 && tryout.Parts.All(p => p.Scattered && !p.Collected), "the Skimmer's parts should start thrown round the crash site");
        float thrown = tryout.Parts.Min(p => Vector3.Distance(p.transform.position, p.RestPosition));
        Require(thrown > 3f, $"a part starts only {thrown:0.0} m from its tarp spot");
        Require(tryout.CanPickUp(tryout.Parts[0]) == false && tryout.Parts[0].Prompt == "", "a part could be used before the salvage");
        Note(story.CompleteCurrentForTests());
        Require(story.Current == DesertStory.Stage.Salvage && tryout.Salvaging && tryout.Parts.All(SignalOn), "the salvage didn't start with every part on the scanner");
        KartPart firstPart = tryout.Parts[0];
        Require(firstPart.Prompt.StartsWith("Salvage the ") && firstPart.Interact(null) && firstPart.Collected && !SignalOn(firstPart)
            && Vector3.Distance(firstPart.transform.position, firstPart.RestPosition) < 0.01f, "salvaging a part didn't lay it on the tarp");
        Require(story.Current == DesertStory.Stage.Salvage && tryout.CollectedCount == 1, "one part shouldn't finish the salvage");
        Note($"salvage: parts thrown {thrown:0.0}-{tryout.Parts.Max(p => Vector3.Distance(p.ScatterPosition, p.RestPosition)):0.0} m; '{firstPart.Label}' picked up and laid on the tarp");
        yield return Snap("act2_salvage", tryout.transform.position + tryout.transform.right * 6f + Vector3.up * 3f, tryout.transform.position);
        Note(story.CompleteCurrentForTests());
        Require(story.Current == DesertStory.Stage.Tryout && tryout.Ready && SignalOn(tryout), "the tryout isn't armed");
        float limits = tryout.BuildLimit + tryout.TorqueLimit;
        tryout.FinishForTests(limits + 5f);
        yield return null;
        Require(story.Current == DesertStory.Stage.Tryout && tryout.Ready, "a failed tryout should stay retryable");
        Note($"tryout failed at {limits + 5f:0} s and is ready again");
        Require(tryout.Grade(60f) == 10 && tryout.Grade(limits) == 1 && tryout.Grade(limits + 1f) == 0 && tryout.Grade(95f) >= 5 && tryout.Grade(95f) <= 6,
            $"grades: 60 s {tryout.Grade(60f)}, 95 s {tryout.Grade(95f)}, {limits:0} s {tryout.Grade(limits)}");
        // The real repair, standing at the hull, away from Vrenn (past the popup's 6 m range: the 11-27 soft-lock).
        Vector3 atKart = tryout.transform.position - tryout.transform.forward * 2.5f + Vector3.up;
        Teleport(atKart);
        yield return null;
        yield return RealTryout(tryout);
        Note($"tryout passed at the kart, {Vector3.Distance(atKart, story.Vrenn.transform.position):0.0} m from Vrenn");
        Require(story.Current == DesertStory.Stage.MainEvent, "the passed tryout didn't start the Main Event: " + story.Current);
        Require(SignalLost.UI.DialogueUi.Instance.Owner == story.Tryout.transform, "Vrenn's verdict should be open, anchored on the Skimmer");
        Teleport(atKart + Flat(atKart - story.Waves.transform.position).normalized * 10f); // walk off, away from the oval: the verdict closes, nothing lost
        for (int i = 0; i < 3; i++) yield return null;
        Require(SignalLost.UI.DialogueUi.Instance.Owner == null, "Vrenn's verdict stayed open after walking away");

        // The kart (12-02): off its stands and drivable once the tryout is passed. The Main Event is kart only.
        KartVehicle kart = tryout.Vehicle;
        Require(kart != null && kart.CanBoard, "the built kart isn't drivable after the tryout");
        TrackWaves waves = story.Waves;
        Require(waves.Armed && !waves.Running, "the waves aren't armed");
        Teleport(TrackPoint(waves, 20));
        yield return new WaitForSeconds(1f);
        Require(!waves.Running, "a wave started with the player on foot");
        Note("on foot on the circuit: no wave (kart only)");
        Teleport(atKart);
        yield return null;
        Require(kart.Board(player.gameObject) && kart.Driven && player.transform.IsChildOf(kart.transform), "couldn't get in the kart");
        Require(player.Health.Invulnerable, "the driver should be safe inside");
        kart.UseTestInput(true);
        // Drive: full throttle for a few seconds.
        Vector3 from = kart.transform.position;
        kart.SetInput(1f, 0.15f, false);
        yield return new WaitForSeconds(3f);
        float driven = Vector3.Distance(Flat(from), Flat(kart.transform.position));
        Note($"drove the kart {driven:0} m in 3 s (top {kart.Speed:0.0} m/s)");
        Require(driven > 10f, "the kart didn't drive");
        kart.SetInput(0f, 0f, true);
        yield return new WaitForSeconds(1.5f);
        // The gun heats up and locks; it cools.
        int shots = 0;
        for (float t = 0f; t < 6f && !kart.Overheated; t += Time.deltaTime) { if (kart.FireRapid()) shots++; yield return null; }
        Require(kart.Overheated, "rapid fire never overheated");
        Note($"rapid fire: {shots} bolts before it overheated");
        kart.CoolForTests(3f);
        Require(!kart.Overheated, "the gun didn't cool down");
        // Hits on the driver go to the armour.
        float armour = kart.Armour, life = player.Health.Current;
        player.Health.TakeDamage(20f);
        Require(Mathf.Approximately(kart.Armour, armour - 20f) && Mathf.Approximately(player.Health.Current, life), "a hit on the driver didn't go to the kart's armour");
        Note($"a 20-point hit took the kart's armour to {kart.Armour:0} / {kart.MaxArmour:0}, the driver untouched");

        // The Main Event on the circuit, from the kart (12-05: a kill count, not waves).
        // Boost pads first, driven over for real, both ways round (12-05: "the speed boosts dont currently work").
        Require(kart.GroundRescues == 0, $"the under-ground rescue fired {kart.GroundRescues} times on plain driving");
        var canRun = waves.CanRun;
        waves.CanRun = () => false; // the count waits till after the pads
        var pads = FindObjectsByType<KartBoostPad>(FindObjectsSortMode.None);
        Require(pads.Length >= 4, "no boost pads on the circuit and the infield");
        for (int way = 0; way < 2; way++)
        {
            KartBoostPad pad = pads.First(pd => pd.name == (way == 0 ? "Boost Glyph 1" : "Infield Boost Glyph"));
            Vector3 dir = pad.transform.forward * (way == 0 ? 1f : -1f);
            PlaceKart(kart, pad.transform.position - dir * 14f, Quaternion.LookRotation(Flat(dir)));
            yield return new WaitForSeconds(0.3f);
            kart.SetInput(1f, 0f, false);
            float give = Time.time + 4f;
            while (Time.time < give && pad.Uses == 0) yield return new WaitForFixedUpdate();
            float boosted = kart.Speed;
            yield return new WaitForSeconds(0.3f);
            Require(pad.Uses > 0 && kart.Boosting, $"driving over {pad.name} {(way == 0 ? "with" : "against")} its arrows didn't boost (uses {pad.Uses}, speed {kart.Speed:0.0})");
            Note($"{pad.name} driven over {(way == 0 ? "with" : "against")} its arrows: boosted, {kart.Speed:0.0} m/s (from {boosted:0.0})");
            kart.SetInput(0f, 0f, true);
            yield return new WaitForSeconds(1.5f);
        }
        Require(!waves.Running, "the count started during the boost test");
        waves.CanRun = canRun;
        Require(GameObject.Find("Tunnel Hill (Cindermaw's lair)") != null && GameObject.Find("Infield Paths") != null, "no tunnel hill or infield paths");
        // No road (12-05, second pass): the loop is the ground itself.
        Require(GameObject.Find("Causeway Surface") == null && GameObject.Find("Infield Path Surface") == null && GameObject.Find("Causeway Parapets") == null, "the road surface or its parapets are still there");
        foreach (string feature in new[] { "Sandstone Table (jump)", "Stone Ripples", "Tipped Causeway Slab (kicker)", "Fallen Column 1", "Fallen Ring Arch", "Sandstone Arch (over the gully)", "Corner Rocks", "Ruined Gate" })
            Require(GameObject.Find(feature) != null, "no " + feature + " on the causeway circuit");
        // Nothing floats (12-05): under each boost glyph's corners the ground is no more than its skirt (0.6 m) below it, and
        // the crash site has its coolant pool.
        foreach (string pad in new[] { "Boost Glyph 1", "Boost Glyph 2", "Boost Glyph 3", "Infield Boost Glyph" })
        {
            Transform glyph = GameObject.Find(pad).transform;
            foreach (Vector3 corner in new[] { new Vector3(-2.8f, 0f, -2.3f), new Vector3(2.8f, 0f, -2.3f), new Vector3(2.8f, 0f, 2.3f), new Vector3(-2.8f, 0f, 2.3f) })
            {
                Vector3 c = glyph.TransformPoint(corner);
                Require(Physics.Raycast(c + Vector3.up * 2f, Vector3.down, out RaycastHit under, 6f, ~0, QueryTriggerInteraction.Ignore) && c.y - under.point.y < 0.55f,
                    pad + " floats over the ground at a corner");
            }
        }
        Require(GameObject.Find("Coolant Pool") != null, "no coolant pool at the crash site");
        // The jump has a solid deck: a ray down onto it hits ~1.2 m above the track.
        Transform jump = GameObject.Find("Sandstone Table (jump)").transform;
        Require(Physics.Raycast(jump.position + jump.forward * 0.5f + Vector3.up * 5f, Vector3.down, out RaycastHit deck, 10f, ~0, QueryTriggerInteraction.Ignore)
            && deck.point.y - jump.position.y > 1f, "the jump has no deck to drive on");

        PlaceKart(kart, waves, 30);
        float until = Time.time + 25f;
        while (Time.time < until && !(waves.Running && waves.AliveCount > 0 && story.Current == DesertStory.Stage.MainEvent)) yield return null;
        yield return new WaitForSeconds(2.5f);
        Require(waves.AliveCount >= 6, $"the count's opening packs didn't come out ({waves.AliveCount}, running {waves.Running})");
        var spots = waves.AlivePositionsForTests();
        float mean = spots.Average(p => Vector3.Distance(p, kart.transform.position)), far = spots.Max(p => Vector3.Distance(p, kart.transform.position));
        Note($"the count's on: {waves.AliveCount} out ({waves.AliveKindsForTests()}), {mean:0} m from the kart on average, {far:0} at most; target {waves.KillTarget}");
        Require(mean < 45f, "the enemies came out too far from the kart");
        {
            Require(kart.LockedIn && !kart.Exit(), "the kart should be locked during a wave");
            // Shoot one: rapid fire at the nearest, then a full charge at the next.
            Health target = waves.GetComponentsInChildren<Health>().Where(h => !h.IsDead).OrderBy(h => Vector3.Distance(h.transform.position, kart.transform.position)).First();
            Vector3 tp = target.transform.position;
            PlaceKart(kart, tp - (tp - kart.transform.position).normalized * 12f, Quaternion.LookRotation(Flat(tp - kart.transform.position)));
            // Ticks leap onto the kart (where they can't be shot) now they come out close: count a bolt landing on any of them.
            float hp = target.Current;
            int rapidHits = 0;
            void RapidHit(Health h) { if (h != null) rapidHits++; }
            kart.BoltHit += RapidHit;
            for (float t = 0f; t < 2f && rapidHits == 0; t += Time.deltaTime)
            {
                Health aim = waves.GetComponentsInChildren<Health>().Where(h => !h.IsDead && Vector3.Distance(h.transform.position, kart.transform.position) > 3f)
                    .OrderBy(h => Vector3.Distance(h.transform.position, kart.transform.position)).FirstOrDefault();
                if (aim != null) { target = aim; kart.AimAt(aim.transform.position + Vector3.up * 0.3f); }
                kart.FireRapid();
                yield return null;
            }
            kart.BoltHit -= RapidHit;
            Require(rapidHits > 0, "rapid fire didn't hit a Spark Tick");
            Note("rapid fire hit a Spark Tick" + (target.IsDead ? " and killed it" : ""));
            kart.CoolForTests(5f);
            Health second = waves.GetComponentsInChildren<Health>().Where(h => !h.IsDead).OrderBy(h => Vector3.Distance(h.transform.position, kart.transform.position)).FirstOrDefault();
            if (second != null)
            {
                tp = second.transform.position;
                PlaceKart(kart, tp - (tp - kart.transform.position).normalized * 12f, Quaternion.LookRotation(Flat(tp - kart.transform.position)));
                for (float t = 0f; t < 0.35f; t += Time.deltaTime) { kart.AimAt(second.transform.position + Vector3.up * 0.3f); yield return null; }
                float before2 = WaveHealth(waves);
                int killsBefore2 = waves.Kills;
                int hits = 0;
                var hitNames = new System.Collections.Generic.List<string>();
                void Count(Health h) { hits++; hitNames.Add(h != null ? h.name : "blast"); }
                kart.BoltHit += Count;
                // The barrels point where it's aimed (12-02): at a fixed spot (the ticks leap about too fast to measure against).
                Vector3 spot = kart.transform.position + kart.transform.forward * 12f + kart.transform.right * 4f;
                for (float t = 0f; t < 0.35f; t += Time.deltaTime) { kart.AimAt(spot); yield return null; }
                float off = Vector3.Angle(kart.Turret.forward, spot - kart.Turret.position);
                Require(off < 6f, $"the turret doesn't point at its aim ({off:0} degrees off)");
                // The glow grows on the muzzle while charging and flashes at full (12-02).
                kart.BeginCharge();
                for (float t = 0f; t < 0.5f; t += Time.deltaTime) { if (!second.IsDead) kart.AimAt(second.transform.position + Vector3.up * 0.3f); yield return null; }
                float half = kart.ChargeGlowSize;
                for (float t = 0f; t < 0.9f; t += Time.deltaTime) { if (!second.IsDead) kart.AimAt(second.transform.position + Vector3.up * 0.3f); yield return null; }
                float fullGlow = kart.ChargeGlowSize;
                Require(half > 0.04f && fullGlow > half && kart.FullChargeShown, $"the charge glow didn't grow and flash (half {half:0.00}, full {fullGlow:0.00})");
                Note($"turret on its aim ({off:0.0} degrees); charge glow {half:0.00} m half-way, {fullGlow:0.00} m full, full-charge flash shown");
                yield return Snap("act2_kart_charging", kart.Turret.position + kart.transform.right * 1.6f + kart.transform.forward * 0.8f + Vector3.up * 0.6f, kart.Turret.position);
                // A tick that leapt on is clinging (can't be hit): let go at one still on the ground, 2.5 m or more off.
                // (12-05) The ticks swarm the Skimmer: back it off 10 m from one first, as for the rapid fire.
                Health onGround = waves.GetComponentsInChildren<Health>().Where(h => !h.IsDead && !(h.GetComponent<SparkTick>()?.IsLatched ?? false))
                    .OrderBy(h => Vector3.Distance(h.transform.position, kart.transform.position)).FirstOrDefault();
                if (onGround != null) second = onGround;
                Vector3 sp = second.transform.position;
                Vector3 away = Flat(kart.transform.position - sp).sqrMagnitude > 0.01f ? Flat(kart.transform.position - sp).normalized : -kart.transform.forward;
                PlaceKart(kart, sp + away * 10f, Quaternion.LookRotation(-away));
                for (float t = 0f; t < 0.35f; t += Time.deltaTime) { if (!second.IsDead) kart.AimAt(second.transform.position + Vector3.up * 0.3f); yield return null; }
                Require(kart.ReleaseCharge(), "a full charge didn't fire");
                yield return new WaitForSeconds(0.6f);
                Require(kart.ChargeGlowSize <= 0f, "the charge glow stayed on after firing");
                kart.BoltHit -= Count;
                float dealt = before2 - WaveHealth(waves);
                Note($"a full charge at a Spark Tick {Vector3.Distance(kart.transform.position, second.transform.position):0} m off: hit {string.Join("+", hitNames)}, {dealt:0} damage to the wave, {waves.Kills - killsBefore2} killed");
                Require(hits > 0 && (dealt > 0f || waves.Kills > killsBefore2), "a full charge didn't hurt anything"); // a kill can be topped straight back up by a new tick
            }
            yield return Snap("act2_kart_fight", kart.transform.position - kart.transform.forward * 7f + Vector3.up * 3.5f, kart.transform.position + kart.transform.forward * 6f);
            // Sit still among the ticks until some latch on, then buck them off (12-02: it must always be possible).
            kart.SetInput(0f, 0f, false);
            float latchWait = Time.time + 12f;
            while (Time.time < latchWait && SparkTick.LatchedCount == 0)
            {
                Health near = waves.GetComponentsInChildren<Health>().Where(h => !h.IsDead).OrderBy(h => Vector3.Distance(h.transform.position, kart.transform.position)).FirstOrDefault();
                if (near != null && Vector3.Distance(near.transform.position, kart.transform.position) > 6f)
                    PlaceKart(kart, near.transform.position + (kart.transform.position - near.transform.position).normalized * 4f, kart.transform.rotation);
                yield return new WaitForSeconds(0.5f);
            }
            if (SparkTick.LatchedCount > 0)
            {
                int latched = SparkTick.LatchedCount;
                var clinging = FindObjectsByType<SparkTick>(FindObjectsSortMode.None).Where(t => t.IsLatched).ToList();
                int shaken = kart.ShakeOffTicks(true);
                yield return null;
                // (12-05) Another tick close by can leap on in the very next frame: only the ones that were on must be off.
                int still = clinging.Count(t => t != null && t.IsLatched);
                Require(still == 0, $"{still} of the {clinging.Count} clinging ticks still on after the shake");
                Note($"{latched} Spark Tick(s) latched on; Space shook {shaken} off");
            }
            else Note("no Spark Tick latched on in 12 s (shake not exercised)");
                }
        // Kill up to the next tier: new kinds join in.
        until = Time.time + 40f;
        while (Time.time < until && waves.TierIndex < 1) { waves.KillAliveForTests(); yield return new WaitForSeconds(0.4f); }
        Require(waves.TierIndex == 1, $"no second tier after {waves.Kills} kills");
        yield return new WaitForSeconds(3f);
        Note($"tier 2 at {waves.Kills} kills: {waves.AliveCount} out ({waves.AliveKindsForTests()})");
        Require(waves.AliveKindsForTests().Contains("HubcapArmadillo"), "no armadillos in the second tier");
        // The infield paths are track: driving to the crossing keeps the count on, and packs come out along the path.
        Vector3 crossing = FindObjectsByType<KartShieldPickup>(FindObjectsSortMode.None).OrderBy(pk => Vector3.Distance(pk.transform.position, waves.transform.position)).First().transform.position;
        PlaceKart(kart, crossing + Vector3.forward * 6f, kart.transform.rotation);
        waves.KillAliveForTests();
        yield return new WaitForSeconds(4f);
        Require(waves.Running && waves.OnTrack(kart.transform.position), "the count stopped on the infield path");
        var pathSpots = waves.AlivePositionsForTests();
        Require(pathSpots.Count > 0, "nothing came out while on the infield path");
        Note($"on the infield crossing: count still on, {pathSpots.Count} out, {pathSpots.Average(q => Vector3.Distance(q, kart.transform.position)):0} m away on average");
        // Shield pickups put armour back, then respawn.
        var pickup = FindObjectsByType<KartShieldPickup>(FindObjectsSortMode.None).OrderBy(pk => Vector3.Distance(pk.transform.position, kart.transform.position)).First();
        kart.TakeHit(160f);
        float hurt = kart.Armour;
        PlaceKart(kart, pickup.transform.position, kart.transform.rotation);
        yield return new WaitForSeconds(0.3f);
        Require(!pickup.Ready && kart.Armour > hurt + 100f, $"the shield pickup didn't repair the kart ({hurt:0} -> {kart.Armour:0})");
        Note($"shield pickup: armour {hurt:0} -> {kart.Armour:0}; it respawns in {pickup.RespawnSeconds:0} s");
        PlaceKart(kart, pickup.transform.position + Vector3.forward * 8f, kart.transform.rotation); // off it, or it's taken again at once
        pickup.RespawnForTests();
        yield return null;
        yield return null;
        Require(pickup.Ready, "the shield pickup didn't come back");
        yield return Snap("act2_shield_pickup", pickup.transform.position + new Vector3(4f, 2.5f, 4f), pickup.transform.position + Vector3.up);
        // A swarm right round the kart: it mustn't be launched or pushed into the ground.
        PlaceKart(kart, waves, 90);
        kart.SetInput(0f, 0f, true);
        yield return new WaitForSeconds(2f);
        until = Time.time + 6f;
        while (Time.time < until && waves.AliveCount < 12) yield return null;
        int swarm = 0;
        foreach (Health h in waves.GetComponentsInChildren<Health>().Where(h => !h.IsDead))
        {
            Vector3 near = kart.transform.position + Quaternion.Euler(0f, swarm * 37f, 0f) * Vector3.forward * (1.2f + (swarm % 3) * 0.6f);
            var agent = h.GetComponentInParent<UnityEngine.AI.NavMeshAgent>();
            if (agent != null && agent.enabled && agent.isOnNavMesh) agent.Warp(near); else h.transform.position = near;
            swarm++;
        }
        float lowest = float.MaxValue, highest = float.MinValue, fastestUp = 0f;
        float floorY = waves.Line[90 % waves.Line.Count].y; // the track's own height there (a ray would hit the kart)
        for (float t = 0f; t < 5f; t += Time.fixedDeltaTime)
        {
            yield return new WaitForFixedUpdate();
            lowest = Mathf.Min(lowest, kart.transform.position.y - floorY);
            highest = Mathf.Max(highest, kart.transform.position.y - floorY);
            fastestUp = Mathf.Max(fastestUp, kart.Body.linearVelocity.y);
            kart.Repair(1000f); // the swarm is here to shove, not to wreck it
        }
        Note($"swarmed by {swarm} for 5 s: the kart stayed between {lowest:0.00} and {highest:0.00} m of the ground (rising at most {fastestUp:0.0} m/s; {kart.GroundRescues} ground rescues)");
        Require(lowest > -0.3f && highest < 3f && fastestUp <= 9.01f, "the swarm sank or launched the kart");
        // Wrecked: called off, the count drops back to the tier's start, the kart is rebuilt; back in and it picks up.
        waves.KillAliveForTests();
        yield return new WaitForSeconds(0.3f);
        int before = waves.Kills;
        int tierAtWreck = waves.TierIndex, tierStart = new[] { 0, 20, 40, 60 }[waves.TierIndex];
        kart.TakeHit(kart.Armour + 1f);
        yield return null;
        Require(!waves.Running && waves.AliveCount == 0 && !kart.Driven && player.transform.parent == null && !player.Health.Invulnerable,
            "a wrecked kart should call it off and throw the driver clear");
        Require(waves.Kills == tierStart, $"the count should drop back to the tier's start ({tierStart}), not {waves.Kills} (was {before})");
        Note($"kart wrecked at {before} kills: called off, back to {waves.Kills}, driver thrown clear");
        player.Health.Invulnerable = true;
        float rebuilt = Time.time + 6f;
        while (Time.time < rebuilt && !kart.CanBoard) yield return null;
        Require(kart.CanBoard && Mathf.Approximately(kart.Armour, kart.MaxArmour), "the kart wasn't rebuilt in the pit");
        Teleport(kart.transform.position - kart.transform.right * 2f + Vector3.up);
        yield return null;
        Require(kart.Board(player.gameObject), "couldn't get back in the rebuilt kart");
        kart.UseTestInput(true);
        PlaceKart(kart, waves, 60);
        until = Time.time + 25f;
        while (Time.time < until && !(waves.Running && waves.AliveCount > 0)) yield return null;
        Require(waves.AliveCount > 0 && waves.TierIndex == tierAtWreck, "it didn't pick up again in the same tier");
        Note("rebuilt in the pit, back in: picked up at " + waves.Kills);
        // On to the end, noting each tier's crowd.
        int seenTier = tierAtWreck;
        until = Time.time + 120f;
        while (Time.time < until && !waves.Finished)
        {
            if (waves.TierIndex > seenTier)
            {
                seenTier = waves.TierIndex;
                yield return new WaitForSeconds(3f);
                Note($"tier {seenTier + 1} at {waves.Kills} kills: {waves.AliveCount} out of {waves.MaxAlive} ({waves.AliveKindsForTests()})");
                if (seenTier == 3) yield return Snap("act2_count_last_tier", kart.transform.position - kart.transform.forward * 9f + Vector3.up * 5f, kart.transform.position + kart.transform.forward * 12f);
            }
            waves.KillAliveForTests();
            yield return new WaitForSeconds(0.4f);
        }
        Require(waves.Finished && seenTier == waves.TierCount - 1, $"the count didn't finish through every tier (kills {waves.Kills}, tier {waves.TierIndex})");
        Require(story.Current == DesertStory.Stage.Arrival || story.Current == DesertStory.Stage.Hunt || story.Current == DesertStory.Stage.Fight,
            "no Cindermaw arrival after the count: " + story.Current);
        yield return Entrance(kart);

        // Cindermaw tears out of the tunnel, and is fought from the kart.
        DesertMiniBoss cindermaw = story.CurrentJob.boss;
        Transform mouth = GameObject.Find("Tunnel Mouth (Cindermaw comes out here)")?.transform;
        Require(mouth != null, "no tunnel mouth");
        float wait = Time.time + 10f;
        while (Time.time < wait && !cindermaw.gameObject.activeInHierarchy) yield return null;
        Require(cindermaw.gameObject.activeInHierarchy, "Cindermaw never came on");
        yield return null;
        yield return null;
        float fromMouth = Vector3.Distance(Flat(cindermaw.transform.position), Flat(mouth.position));
        Note($"Cindermaw came on {fromMouth:0.0} m from the tunnel mouth, in its kart-fight mode (speed x{cindermaw.SpeedMultiplier:0.0})");
        Require(fromMouth < 14f, "Cindermaw didn't come out of the tunnel");
        Require(cindermaw.SpeedMultiplier > 1.5f, "Cindermaw isn't in its kart-fight mode");
        PlaceKart(kart, cindermaw.transform.position + (kart.transform.position - cindermaw.transform.position).normalized * 18f,
            Quaternion.LookRotation(Flat(cindermaw.transform.position - kart.transform.position)));
        wait = Time.time + 6f;
        while (Time.time < wait && !cindermaw.Engaged) yield return null;
        Require(cindermaw.Engaged, "Cindermaw isn't engaged");
        Require(story.Current == DesertStory.Stage.Fight, "the story isn't in the fight: " + story.Current);
        Require(kart.Driven && kart.LockedIn && !kart.Exit(), "the Cindermaw fight should be kart only");
        Transform hideout = story.VrennHideout;
        Require(hideout != null && Vector3.Distance(story.Vrenn.transform.position, hideout.position) < 0.1f, "Vrenn didn't take cover behind the colonnade");
        Note("Vrenn is in cover behind the colonnade; locked in the Skimmer for the fight");
        pockets.AddKeyItem(KeyItems.LearnersPermit); // so only the blocks can stop the car
        var driving = SignalLost.Mudlands.DrunkDriving.Ensure(player.gameObject);
        yield return null;
        Require(driving != null, "no DrunkDriving on the player");
        Require(!driving.CanStart(out string why) && why == "Not now.", "the car should be blocked during the fight");
        Note("car blocked in the fight: " + why);
        // A full charge on the boss itself.
        float bossHp = cindermaw.GetComponent<Health>().Current;
        var bossHits = new System.Collections.Generic.List<string>();
        void BossHit(Health h) => bossHits.Add(h != null ? h.name : "blast");
        kart.BoltHit += BossHit;
        Bounds body = new Bounds(cindermaw.transform.position, Vector3.zero);
        foreach (Collider c in cindermaw.GetComponentsInChildren<Collider>()) if (c.enabled && !c.isTrigger) body.Encapsulate(c.bounds);
        for (float t = 0f; t < 0.4f; t += Time.deltaTime) { kart.AimAt(body.center); yield return null; }
        kart.BeginCharge();
        kart.ReleaseCharge(1f);
        yield return new WaitForSeconds(0.8f);
        for (float t = 0f; t < 1.5f; t += Time.deltaTime) { kart.AimAt(cindermaw.GetComponentsInChildren<Collider>().Where(c => c.enabled && !c.isTrigger).Select(c => c.bounds.center).DefaultIfEmpty(body.center).First()); kart.FireRapid(); yield return null; }
        kart.BoltHit -= BossHit;
        float bossDealt = bossHp - cindermaw.GetComponent<Health>().Current;
        Note($"Cindermaw {Vector3.Distance(kart.transform.position, cindermaw.transform.position):0} m off took {bossDealt:0} from a full charge and 1.5 s of rapid fire (hits: {string.Join("+", bossHits.Distinct())})");
        Require(bossDealt > 0f, "the kart's lasers didn't hurt Cindermaw");
        // The lava burns the kart.
        var inferno = FindAnyObjectByType<CindermawInferno>();
        Vector3 pool = inferno.PoolCentre(0);
        PlaceKart(kart, pool, kart.transform.rotation);
        kart.SetInput(0f, 0f, true);
        float armourBefore = kart.Armour;
        yield return new WaitForSeconds(1f);
        Require(inferno.InLava(kart.transform.position) && kart.Armour < armourBefore - 5f, $"lava didn't burn the kart ({armourBefore:0} -> {kart.Armour:0})");
        Note($"a second in the lava: armour {armourBefore:0} -> {kart.Armour:0}");
        // His smoke (12-05): voxel blocks, three times the size in the kart fight.
        float smokeSize = (float)typeof(Cindermaw).GetProperty("SmokeSize", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).GetValue(cindermaw);
        Require(Mathf.Approximately(smokeSize, 3f), "Cindermaw's smoke should be 3x in the kart fight: " + smokeSize);
        Vector3 smokeAt = kart.transform.position + kart.transform.forward * 30f;
        if (Physics.Raycast(smokeAt + Vector3.up * 30f, Vector3.down, out RaycastHit smokeGround, 60f, ~0, QueryTriggerInteraction.Ignore)) smokeAt = smokeGround.point;
        SmokeCloud cloud = SmokeCloud.Spawn(smokeAt, 5.5f * smokeSize, 8f);
        var smokeRenderer = cloud.GetComponent<ParticleSystemRenderer>();
        Require(smokeRenderer.renderMode == ParticleSystemRenderMode.Mesh && smokeRenderer.sharedMaterial != null && smokeRenderer.sharedMaterial.shader.name == "Signal Lost/Voxel Smoke",
            $"the smoke should be voxel blocks ({smokeRenderer.renderMode}, {smokeRenderer.sharedMaterial?.shader.name})");
        yield return new WaitForSeconds(2.5f);
        Bounds smokeBounds = smokeRenderer.bounds;
        Note($"voxel smoke: {cloud.GetComponent<ParticleSystem>().particleCount} blocks, {smokeBounds.size.x:0} x {smokeBounds.size.y:0} x {smokeBounds.size.z:0} m");
        Require(smokeBounds.size.x > 20f, "the kart fight's smoke cloud is too small to see: " + smokeBounds.size);
        yield return Snap("act2_voxel_smoke", kart.transform.position - kart.transform.forward * 6f + Vector3.up * 5f, smokeAt + Vector3.up * 5f);
        yield return Snap("act2_voxel_smoke_close", smokeAt + (kart.transform.position - smokeAt).normalized * 24f + Vector3.up * 6f, smokeAt + Vector3.up * 6f);
        cloud.Clear();
        yield return Pictures("fight");
        yield return Kill(cindermaw);
        Require(!inferno.Active && inferno.Cooled, "the lava didn't cool when Cindermaw was beaten");
        float heatAtDeath = inferno.Heat;
        yield return new WaitForSeconds(4.5f);
        Require(inferno.Heat < 0.05f, $"the lava didn't crust over (heat {heatAtDeath:0.00} -> {inferno.Heat:0.00})");
        Note($"Cindermaw beaten: the lava crusts over (heat {heatAtDeath:0.00} -> {inferno.Heat:0.00})");
        yield return Snap("act2_lava_cooled", inferno.PoolCentre(0) + new Vector3(4f, 3f, 4f), inferno.PoolCentre(0));
        Require(story.Current == DesertStory.Stage.Loot, "Cindermaw's kill didn't move to Loot: " + story.Current);
        Require(pockets.HasKeyItem(KeyItems.TrackChampionCard), "no Track Champion card");
        Require(Vector3.Distance(story.Vrenn.transform.position, hideout.position) > 1f, "Vrenn stayed in cover");
        Note("Cindermaw beaten; Bounty Tag; Vrenn out of cover");
        // The Skimmer gave its all: thrown clear, smoking, and Vrenn signs it over.
        wait = Time.time + 6f;
        while (Time.time < wait && !kart.Damaged) yield return null;
        player.Health.Invulnerable = true;
        Require(kart.Damaged && !kart.Driven && !kart.CanBoard && player.transform.parent == null && pockets.HasKeyItem(KeyItems.KartTitle),
            "after the fight the kart should be left damaged, the driver out and the title handed over");
        Note("the kart is left damaged; Vrenn hands over the Skimmer Keycard");
        yield return Snap("act2_kart_damaged", kart.transform.position - kart.transform.forward * 4f + kart.transform.right * 3f + Vector3.up * 2.5f, kart.transform.position);
        driving.CanStart(out string after);
        Require(after != "Not now.", "the car is still blocked after the fight");
        Note("car free after the fight (" + (after ?? "can start") + ")");

        // Buy it from Eugene: it's towed off and parked, repaired, outside camp, ready to drive.
        Upgrade listing = UpgradeCatalog.Find(KartGarage.UpgradeId);
        Require(listing != null && listing.Region == UpgradeRegion.DesertDunes, "Eugene doesn't list the kart in the desert");
        foreach ((ScrapType type, int amount) in listing.Cost) pockets.AddScrap(type, amount);
        Require(pockets.Buy(listing), "couldn't buy Vrenn's Skimmer");
        wait = Time.time + 3f;
        while (Time.time < wait && KartGarage.Parked == null) yield return null;
        yield return null;
        KartVehicle owned = KartGarage.Parked;
        var camp = FindAnyObjectByType<SignalLost.World.IslandCamp>();
        Require(owned != null && owned.CanBoard && !kart.gameObject.activeInHierarchy, "the bought kart isn't parked at camp (or the wreck is still at the track)");
        Note($"bought: the wreck towed, the kart parked {Vector3.Distance(owned.transform.position, camp.transform.position):0} m from camp");
        Teleport(owned.transform.position - owned.transform.right * 2f + Vector3.up);
        yield return null;
        Require(owned.Board(player.gameObject), "couldn't get in the bought kart");
        owned.UseTestInput(true);
        from = owned.transform.position;
        owned.SetInput(1f, 0f, false);
        yield return new WaitForSeconds(2.5f);
        owned.SetInput(0f, 0f, true);
        Note($"drove the bought kart {Vector3.Distance(Flat(from), Flat(owned.transform.position)):0} m");
        Require(Vector3.Distance(Flat(from), Flat(owned.transform.position)) > 6f, "the bought kart didn't drive");
        yield return Snap("camp_kart", owned.transform.position - owned.transform.forward * 6f + Vector3.up * 3f, owned.transform.position);
        Require(owned.Exit() && player.transform.parent == null, "couldn't get out of the bought kart");
        player.Health.Invulnerable = true;
        Note(story.CompleteCurrentForTests());
        Require(story.Current == DesertStory.Stage.Report, "no report after Cindermaw: " + story.Current);
        int boards = pockets.Scrap(ScrapType.CircuitBoards);
        Note(story.CompleteCurrentForTests());
        Require(pockets.Scrap(ScrapType.CircuitBoards) == boards + 4, "the Cindermaw report didn't pay 4 circuit boards");
        Require(story.Current == DesertStory.Stage.Tasks && story.JobIndex == 2, "the report didn't give Act 3's job: " + story.Current);
        Note("on to Act 3: " + story.CurrentJob.title);
        DesertAct2Smoke.done = true;
    }

    private static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);

    // Cindermaw's entrance (12-05): letterboxed cutscene, lava spreading from the tunnel, a red sky; back to the kart.
    private IEnumerator Entrance(KartVehicle kart)
    {
        var inferno = FindAnyObjectByType<CindermawInferno>();
        Require(inferno != null, "no inferno");
        float wait = Time.time + 6f;
        Camera shot = null;
        while (Time.time < wait && (shot = GameObject.Find("Boss Entrance Camera")?.GetComponent<Camera>()) == null) yield return null;
        Require(shot != null && story.Current == DesertStory.Stage.Arrival, "no entrance cutscene camera: " + story.Current);
        Require(kart.ChaseCamera == null || !kart.ChaseCamera.enabled, "the kart's camera should be off during the cutscene");
        wait = Time.time + 6f;
        while (Time.time < wait && inferno.PoolsShowing < inferno.PoolCount / 2) yield return null;
        Require(inferno.Active && inferno.PoolsShowing > 0, "the lava didn't come out");
        Transform mouth = GameObject.Find("Tunnel Mouth (Cindermaw comes out here)").transform;
        yield return Snap("act2_entrance_lava", mouth.position + Vector3.up * 14f + (story.Waves.transform.position - mouth.position).normalized * 30f, mouth.position);
        wait = Time.time + 20f;
        while (Time.time < wait && story.Current == DesertStory.Stage.Arrival) yield return null;
        Require(story.Current == DesertStory.Stage.Hunt || story.Current == DesertStory.Stage.Fight, "the cutscene never ended: " + story.Current);
        Require(GameObject.Find("Boss Entrance Camera") == null && kart.ChaseCamera != null && kart.ChaseCamera.enabled && kart.Driven,
            "back from the cutscene: the kart's camera should be on, the player still driving");
        Require(!player.GetComponentInChildren<Camera>(true).enabled && !player.GetComponent<FirstPersonController>().enabled,
            "the player's own camera or controller came back on in the kart");
        Require(inferno.PoolsShowing == inferno.PoolCount && inferno.SkyRed, $"after the cutscene: {inferno.PoolsShowing}/{inferno.PoolCount} pools, sky red {inferno.SkyRed}");
        Note($"entrance cutscene played; {inferno.PoolCount} lava pools out, the sky red; back in the kart");
        // 12-05 third pass: more of the field burns than not, but a safe line runs through it nearly everywhere.
        {
            System.Collections.Generic.IReadOnlyList<Vector3> line = story.Waves.Line;
            int samples = 0, hot = 0, stations = 0, withLane = 0;
            for (int i = 0; i < line.Count; i += 2)
            {
                Vector3 a = line[i], b = line[(i + 1) % line.Count];
                Vector3 across = Vector3.Cross(Vector3.up, (b - a).normalized);
                int stationHot = 0, stationDry = 0, stationSamples = 0;
                for (float x = -13f; x <= 13.01f; x += 1f)
                {
                    Vector3 q = a + across * x;
                    if (Physics.Raycast(q + Vector3.up * 30f, Vector3.down, out RaycastHit ground, 60f, ~0, QueryTriggerInteraction.Ignore)) q = ground.point;
                    bool burns = inferno.InLava(q + Vector3.up * 0.3f);
                    samples++; stationSamples++;
                    if (burns) { hot++; stationHot++; }
                    else if (Mathf.Abs(x) <= 8f) stationDry++;
                }
                stations++;
                if (stationDry >= 3) withLane++;
            }
            float share = hot / (float)Mathf.Max(1, samples), lanes = withLane / (float)Mathf.Max(1, stations);
            Note($"the flood: {share:P0} of the track and its banks burn; a dry line on {lanes:P0} of the loop");
            Require(share > 0.5f, $"the lava should cover more than it leaves ({share:P0})");
            Require(lanes > 0.9f, $"the safe line through the lava is broken in places ({lanes:P0} of the loop)");
        }
        yield return Snap("act2_flood_overview", story.Waves.transform.position + new Vector3(-80f, 120f, -100f), story.Waves.transform.position);
        yield return Snap("act2_flood_low", kart.transform.position - kart.transform.forward * 14f + Vector3.up * 12f, kart.transform.position + kart.transform.forward * 30f);
        yield return Snap("act2_inferno", kart.transform.position - kart.transform.forward * 8f + Vector3.up * 4f, kart.transform.position + kart.transform.forward * 15f);
    }

    // The "]" tool from the very start: Act 1 skipped, at Cavendish's camp as Act 2 starts. Then (not on a key) the skip
    // from Act 2's start to Cindermaw's entrance.
    private IEnumerator CheatRun()
    {
        Require(story.Current == DesertStory.Stage.Welcome, "the cheat run starts at the Welcome: " + story.Current);
        int metal = PlayerInventory.Current.Scrap(ScrapType.ScrapMetal);
        float began = Time.time;
        story.BeginSkipToAct2();
        float wait = Time.time + 90f;
        while (Time.time < wait && !story.SkippedToAct2) yield return null;
        Require(story.SkippedToAct2 && story.Current == DesertStory.Stage.Track && story.JobIndex == 1, "] didn't reach Act 2: " + story.Current);
        var cavendish = FindObjectsByType<SignalLost.NPC.NpcActor>(FindObjectsSortMode.None).FirstOrDefault(n => n.name.Contains("Cavendish"));
        Require(cavendish != null, "no Cavendish");
        float from = Vector3.Distance(Flat(player.transform.position), Flat(cavendish.transform.position));
        Require(from < 5f, $"] left me {from:0} m from Cavendish");
        Require(PlayerInventory.Current.Scrap(ScrapType.ScrapMetal) >= metal + 12, "Act 1's pay (Briarwing's report) wasn't given");
        Require(player.GetComponent<FirstPersonController>().enabled && SignalLost.UI.DialogueUi.Instance.Owner == null, "controls not back after the skip");
        Note($"] : Act 1 skipped in {Time.time - began:0.0} s; at Cavendish's camp ({from:0.0} m from him), Act 2 started ({story.Current}), Briarwing's pay given");
        yield return Snap("act1_skip_cavendish", player.transform.position + Vector3.up * 1.6f - player.transform.forward * 1.5f, cavendish.transform.position + Vector3.up * 0.5f);
        string result = story.SkipToCindermaw();

        Note("skip to Cindermaw: " + result);
        Require(result == "skipped to Cindermaw", "the cheat refused: " + result);
        KartVehicle kart = story.Tryout.Vehicle;
        Require(kart.Driven && player.transform.IsChildOf(kart.transform) && story.Waves.OnTrack(kart.transform.position), "the cheat didn't put me in the kart on the track");
        Require(story.Tryout.AllCollected && story.Tryout.Parts.All(p => p.Fitted), "the cheat didn't salvage and build the Skimmer");
        kart.UseTestInput(true);
        yield return Entrance(kart);
        DesertMiniBoss boss = story.CurrentJob.boss;
        wait = Time.time + 8f;
        while (Time.time < wait && !boss.Engaged) yield return null;
        Require(boss.Engaged, "Cindermaw didn't engage after the cheat");
        Require(story.SkipToCindermaw() != "skipped to Cindermaw", "the cheat should refuse once he's out");
        Note("Cindermaw engaged after the skip; the key refuses now");
        DesertAct2Smoke.done = true;
    }

    // Everything left alive in the current wave, health summed (the dead count as nothing).
    private static float WaveHealth(TrackWaves waves) => waves.GetComponentsInChildren<Health>().Where(h => !h.IsDead).Sum(h => h.Current);

    private static Vector3 TrackPoint(TrackWaves waves, int index) => waves.Line[index % waves.Line.Count] + Vector3.up;

    // Sets the kart down somewhere (it keeps its driver).
    private static void PlaceKart(KartVehicle kart, Vector3 at, Quaternion facing)
    {
        if (Physics.Raycast(at + Vector3.up * 20f, Vector3.down, out RaycastHit ground, 40f, ~0, QueryTriggerInteraction.Ignore)) at = ground.point;
        kart.Body.linearVelocity = Vector3.zero;
        kart.Body.angularVelocity = Vector3.zero;
        kart.Body.position = at + Vector3.up * 0.2f;
        kart.Body.rotation = facing;
        kart.transform.SetPositionAndRotation(at + Vector3.up * 0.2f, facing);
        Physics.SyncTransforms();
    }

    private static void PlaceKart(KartVehicle kart, TrackWaves waves, int index)
    {
        Vector3 a = waves.Line[index % waves.Line.Count], b = waves.Line[(index + 1) % waves.Line.Count];
        PlaceKart(kart, a, Quaternion.LookRotation(Flat(b - a)));
    }

    // ---------- The fry-up, for real ----------

    private IEnumerator RealCook()
    {
        var stove = FindAnyObjectByType<CookingStation>();
        Require(stove != null && stove.Ready, "the cooking station isn't armed");
        stove.BeginForTests();
        yield return new WaitForSeconds(2.5f);
        Require(stove.Items.Count == CookingStation.Eggs && stove.Items.All(f => f.FoodKind == FoodItem.Kind.Egg && f.OnPan && !f.Dropped),
            $"expected {CookingStation.Eggs} egg resting in the pan: {stove.Items.Count}, on the pan {stove.Items.Count(f => f.OnPan)}");
        FoodItem egg = stove.Items[0];
        Require(egg.Current == FoodItem.Stage.Raw && Shown(egg) == "Raw", "a fresh egg should show its Raw shape");
        Require(egg.GetComponent<EggJelly>() != null, "the egg has no soft body (EggJelly)");
        Note("the egg landed in the pan, raw and soft");
        // Tilt: the egg slides, and stays in (12-06: it may only leave over the rim).
        Vector3 before = egg.transform.position;
        stove.TiltForTests(0f, 24f);
        yield return new WaitForSeconds(1f);
        float slid = Vector3.Distance(Flat(egg.transform.position), Flat(before));
        stove.TiltForTests(0f, -24f);
        yield return new WaitForSeconds(1.2f);
        stove.TiltForTests(24f, 0f);
        yield return new WaitForSeconds(1.2f);
        stove.TiltForTests(0f, 0f);
        yield return new WaitForSeconds(1.2f);
        Require(slid > 0.02f, $"tilting the pan didn't move the egg ({slid:0.000} m)");
        Require(!egg.Dropped && egg.OnPan, "the egg fell out on a full tilt (it should only leave over the rim)");
        Note($"tilted to the limit both ways: the egg slid {slid * 100f:0} cm and stayed in");
        // The underside cooks: about 10 s to set (12-07: quicker; 20 s before). Two seconds on the pan add about 0.2.
        float heatBefore = egg.Sides[0];
        yield return new WaitForSeconds(2f);
        float gained = egg.Sides[0] - heatBefore;
        Require(egg.OnPan && gained > 0.14f && gained < 0.26f, $"the underside should gain about 0.2 heat in 2 s, not {gained:0.00}");
        float until = Time.time + 12f;
        while (Time.time < until && egg.Current != FoodItem.Stage.Half) yield return null;
        Require(egg.Current == FoodItem.Stage.Half && egg.StageOf(0) == FoodItem.SideStage.Done && egg.StageOf(1) == FoodItem.SideStage.Raw && Shown(egg) == "Half",
            $"the egg's underside didn't cook to Half: {egg.Current}/{Shown(egg)} ({egg.Sides[0]:0.00})");
        Note($"underside set: Half shape, '{egg.Describe(0)}'");
        stove.Toss();
        yield return new WaitForSeconds(1.8f);
        Note($"tossed: the egg came down {(egg.DownSide() == 1 ? "turned over" : "the same way up")}, {stove.Dropped} dropped");
        Require(!egg.Dropped && egg.DownSide() == 1, "a toss should turn the egg over and keep it in the pan");
        egg.SetSideForTests(1, FoodItem.DoneAt + 0.1f);
        Require(egg.Current == FoodItem.Stage.Done && Shown(egg) == "Done" && egg.Describe(1) == "PERFECT", "an egg set on both sides should show Done and PERFECT");
        // 12-07: three eggs in the pan, and the score is their average; set the other two perfect as well.
        foreach (FoodItem other in stove.Items) { other.SetSideForTests(0, FoodItem.DoneAt + 0.1f); other.SetSideForTests(1, FoodItem.DoneAt + 0.1f); }
        int perfect = stove.Score();
        Require(perfect >= 9, $"three perfect eggs should score 9 or 10, not {perfect}");
        // One dropped egg (eaten anyway, worth 35 %) costs points but still scores.
        stove.Items[2].Dropped = true;
        int oneDropped = stove.Score();
        Require(oneDropped < perfect && oneDropped >= 6, $"one dropped perfect egg should cost points but still score (got {oneDropped}, perfect {perfect})");
        stove.Items[2].Dropped = false;
        // A burnt side: black, and the egg takes the Burnt shape.
        egg.SetSideForTests(0, FoodItem.BurntAt + 0.1f);
        Require(egg.Current == FoodItem.Stage.Burnt && Shown(egg) == "Burnt" && egg.StageOf(0) == FoodItem.SideStage.Burnt, "a burnt side didn't show as Burnt");
        Note($"perfect scored {perfect}; a burnt side turned the egg to its Burnt shape (now {stove.Score()})");
        egg.SetSideForTests(0, FoodItem.DoneAt + 0.2f);
        yield return Snap("act1_fryup", stove.PanBody.position - Flat(stove.PanBody.transform.forward).normalized * 0.62f + Vector3.up * 0.62f, stove.PanBody.position);
        string state = string.Join(", ", stove.Items.Select(f => f.FoodKind + ":" + f.Current + " " + f.Describe(0) + "/" + f.Describe(1)));
        stove.Finish();
        yield return null;
        Require(story.Current == DesertStory.Stage.Breakfast, "serving didn't move the story to breakfast: " + story.Current);
        Note($"served ({state}): {stove.LastScore} / 10");
    }

    private static string Shown(FoodItem f)
    {
        foreach (Transform child in f.transform) if (child.gameObject.activeSelf) return child.name;
        return "none";
    }

    // ---------- The Pit Crew Tryout, for real ----------

    private IEnumerator RealTryout(PitCrewTryout tryout)
    {
        // A real fail first (11-28 bug: after failing the wheels, the player could neither look nor use anything).
        CursorLockMode cursorAtStart = Cursor.lockState;
        tryout.BeginForTests(player.gameObject);
        yield return null;
        foreach (KartPart.Kind kind in new[] { KartPart.Kind.RearAxle, KartPart.Kind.Engine, KartPart.Kind.Seat, KartPart.Kind.Steering,
                     KartPart.Kind.FrontWheel, KartPart.Kind.FrontWheel, KartPart.Kind.RearWheel, KartPart.Kind.RearWheel })
        {
            KartPart part = tryout.Parts.First(p => p.PartKind == kind && !p.Fitted);
            tryout.PickUp(part, null);
            Vector3 socket = tryout.Sockets.First(sk => sk.kind == kind && sk.part == null).at.position;
            Require(tryout.TryFit(part, socket, out string refused), $"{part.Label} refused in order: {refused}");
        }
        float wait = Time.time + 5f;
        while (Time.time < wait && tryout.Current != PitCrewTryout.Phase.Torque) yield return null;
        var controller = player.GetComponent<FirstPersonController>();
        var interactor = player.GetComponent<PlayerInteractor>();
        Require(tryout.Current == PitCrewTryout.Phase.Torque && !controller.enabled, "the torque stage didn't freeze the player");
        tryout.RunOutClockForTests();
        wait = Time.time + 6f;
        while (Time.time < wait && tryout.Working) yield return null;
        yield return null;
        Require(!tryout.Working && tryout.Ready && story.Current == DesertStory.Stage.Tryout, "a failed tryout should end, ready to retry");
        Require(controller.enabled && interactor.enabled, "after a failed tryout the player's controls stayed off");
        // The controller's own capture flag is what the bug broke (the cursor was then left freed under it). A batch run has
        // no window, so the cursor itself stays as it was before the tryout.
        bool captured = (bool)typeof(FirstPersonController).GetField("captured", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).GetValue(controller);
        Require(captured, "after a failed tryout the controller doesn't hold the cursor");
        Require(Cursor.lockState == cursorAtStart, $"the tryout left the cursor {Cursor.lockState}; it was {cursorAtStart} before");
        Note($"failed on the wheels for real: controls back, cursor held by the controller ({Cursor.lockState}, as before the tryout), ready to retry");

        tryout.BeginForTests(player.gameObject);
        yield return null;
        yield return Snap("act2_kart_parts", tryout.transform.position + tryout.transform.right * 3.2f + tryout.transform.forward * 1.5f + Vector3.up * 2.6f,
            tryout.transform.position + tryout.transform.right * 1.2f);
        Require(tryout.Assembling && tryout.FittedCount == 0, "the build didn't start with the kart in pieces");
        KartPart Loose(KartPart.Kind kind) => tryout.Parts.First(p => p.PartKind == kind && !p.Fitted);
        Vector3 SocketAt(KartPart.Kind kind, int nth = 0) => tryout.Sockets.Where(s => s.kind == kind).ElementAt(nth).at.position;
        bool Fit(KartPart.Kind kind, int nth, out string why)
        {
            KartPart part = Loose(kind);
            tryout.PickUp(part, null);
            Require(tryout.Carried == part, "couldn't pick up the " + part.Label);
            return tryout.TryFit(part, SocketAt(kind, nth), out why);
        }
        // Wrong order: the engine before the axle.
        float clock = tryout.BuildTime;
        Require(!Fit(KartPart.Kind.Engine, 0, out string why), "the engine went in before the axle");
        Require(tryout.BuildTime >= clock + 2.9f, "a refused part cost no time");
        Note("engine before the axle refused (+3 s): " + why);
        tryout.DropCarried();
        Require(Fit(KartPart.Kind.RearAxle, 0, out why), "the rear axle didn't fit: " + why);
        // A front wheel on a rear hub, and on a front hub before the steering.
        KartPart front = Loose(KartPart.Kind.FrontWheel);
        tryout.PickUp(front, null);
        Require(!tryout.TryFit(front, SocketAt(KartPart.Kind.RearWheel), out why), "a front wheel went on a rear hub");
        Note("front wheel on a rear hub refused: " + why);
        Require(!tryout.TryFit(front, SocketAt(KartPart.Kind.FrontWheel), out why), "a front wheel went on before the steering");
        Note("front wheel before the steering refused: " + why);
        tryout.DropCarried();
        // The right order.
        Require(Fit(KartPart.Kind.Engine, 0, out why), "engine: " + why);
        Require(GameObject.Find("Power Conduits") != null, "the power conduits didn't show with the thruster and manifold in");
        Require(Fit(KartPart.Kind.Seat, 0, out why), "seat: " + why);
        Require(Fit(KartPart.Kind.Steering, 0, out why), "steering: " + why);
        Require(Fit(KartPart.Kind.FrontWheel, 0, out why) && Fit(KartPart.Kind.FrontWheel, 1, out why), "front wheels: " + why);
        Require(Fit(KartPart.Kind.RearWheel, 0, out why) && Fit(KartPart.Kind.RearWheel, 1, out why), "rear wheels: " + why);
        Note($"built in order: {tryout.FittedCount} / {tryout.PartCount} parts, build clock {tryout.BuildTime:0.0} s with penalties");
        float until = Time.time + 5f;
        while (Time.time < until && tryout.Current != PitCrewTryout.Phase.Torque) yield return null;
        Require(tryout.Current == PitCrewTryout.Phase.Torque, "the torque stage didn't start: " + tryout.Current);
        Require(tryout.Wrench != null && tryout.Wrench.gameObject.activeSelf, "no impact wrench in the torque stage");
        for (int wheel = 1; wheel <= 4; wheel++)
        {
            until = Time.time + 5f;
            while (Time.time < until && (tryout.WheelNumber != wheel || tryout.CurrentWheel == null)) yield return null;
            yield return new WaitForSeconds(0.5f); // the view swings round
            Require(tryout.WheelNumber == wheel, $"wheel {wheel} never came up");
            if (wheel == 1)
            {
                yield return Snap("act2_torque", Camera.main != null ? Camera.main.transform.position : player.transform.position + Vector3.up * 1.6f,
                    tryout.CurrentWheel.transform.position);
                // Any order (12-02: the star pattern was dropped): two neighbouring nuts one after the other both stay tight.
                tryout.TorqueForTests(0, 0.8f);
                tryout.TorqueForTests(1, 0.8f);
                Require(tryout.NutTight(0) && tryout.NutTight(1), "neighbouring nuts one after the other should both go tight");
                Note("nuts in any order: neighbours both went tight");
                tryout.TorqueForTests(2, 0.5f);
                Require(!tryout.NutTight(2), "an under-torqued nut went tight");
                tryout.TorqueForTests(2, 1.2f);
                Require(!tryout.NutTight(2), "an over-torqued nut went tight");
                Note("under and over the green both refused");
            }
            // A different order on each wheel.
            int[][] orders = { new[] { 2, 3, 4 }, new[] { 4, 3, 2, 1, 0 }, new[] { 1, 0, 3, 2, 4 }, new[] { 2, 4, 0, 3, 1 } };
            foreach (int nut in orders[wheel - 1])
            {
                tryout.TorqueForTests(nut, 0.8f);
                Require(tryout.NutTight(nut), $"wheel {wheel} nut {nut} didn't tighten");
            }
        }
        until = Time.time + 6f;
        while (Time.time < until && tryout.Working) yield return null;
        Require(!tryout.Working, "the tryout didn't end");
        Note($"torqued all four, a different order each: build {tryout.BuildTime:0.0} s + wheels {tryout.TorqueTime:0.0} s");
        yield return Snap("act2_kart_built", tryout.transform.position + tryout.transform.right * 2.6f + tryout.transform.forward * 2.2f + Vector3.up * 1.6f,
            tryout.transform.position + Vector3.up * 0.4f);
        yield return Snap("act2_engine", tryout.transform.position - tryout.transform.forward * 2.0f + tryout.transform.right * 0.9f + Vector3.up * 1.1f,
            tryout.transform.TransformPoint(new Vector3(0f, 0.55f, -0.8f)));
        Teleport(atKartFor(tryout));
        for (int i = 0; i < 5; i++) yield return null;
    }

    private static Vector3 atKartFor(PitCrewTryout tryout) => tryout.transform.position - tryout.transform.forward * 2.5f + Vector3.up;

    private IEnumerator Snap(string name, Vector3 eye, Vector3 at)
    {
        string folder = Environment.GetEnvironmentVariable("SMOKE_PICTURES");
        if (string.IsNullOrEmpty(folder)) yield break;
        Directory.CreateDirectory(folder);
        yield return null;
        var cam = new GameObject("Smoke Camera").AddComponent<Camera>();
        cam.fieldOfView = 55f;
        cam.nearClipPlane = 0.05f;
        cam.farClipPlane = 600f;
        var target = new RenderTexture(1280, 720, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
        cam.targetTexture = target;
        cam.transform.position = eye;
        cam.transform.LookAt(at);
        cam.Render();
        RenderTexture.active = target;
        var image = new Texture2D(target.width, target.height, TextureFormat.RGB24, false);
        image.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0);
        image.Apply();
        RenderTexture.active = null;
        File.WriteAllBytes(Path.Combine(folder, name + ".png"), image.EncodeToPNG());
        Destroy(image);
        Destroy(cam.gameObject);
        target.Release();
    }

    private void Teleport(Vector3 at)
    {
        var body = player.GetComponent<CharacterController>();
        if (body != null) body.enabled = false;
        player.transform.position = at;
        if (body != null) body.enabled = true;
        Physics.SyncTransforms();
    }

    private IEnumerator Kill(DesertMiniBoss boss)
    {
        Require(boss != null, "no boss to kill");
        // 12-06: a boss behind a gauntlet is held (invulnerable) until its waves are cleared.
        foreach (BossGauntlet gauntlet in FindObjectsByType<BossGauntlet>())
            if (gauntlet.Boss == boss && !gauntlet.Cleared)
            {
                gauntlet.ClearForTests();
                Note(boss.name + " gauntlet skipped");
            }
        for (int i = 0; i < 40 && boss.Held; i++) yield return new WaitForSeconds(0.25f);
        Require(!boss.Held, boss.name + " is still held after its gauntlet");
        var health = boss.GetComponent<Health>();
        for (int i = 0; i < 160 && !health.IsDead; i++)
        {
            health.TakeDamage(health.Max * 0.3f, player.gameObject);
            yield return new WaitForSeconds(0.15f);
        }
        Require(health.IsDead, boss.name + " didn't die");
        yield return new WaitForSeconds(0.5f);
        Note(boss.name + " killed");
    }

    private static bool SignalOn(Component owner) =>
        owner != null && owner.TryGetComponent(out SignalLost.Scanner.QuestSignalSource signal) && signal.enabled;

    // ---------- Pictures ----------

    private IEnumerator Pictures(string tag = "")
    {
        string folder = Environment.GetEnvironmentVariable("SMOKE_PICTURES");
        if (string.IsNullOrEmpty(folder)) yield break;
        Directory.CreateDirectory(folder);
        yield return null;
        var cam = new GameObject("Smoke Camera").AddComponent<Camera>();
        cam.fieldOfView = 55f;
        cam.farClipPlane = 600f;
        var target = new RenderTexture(1280, 720, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
        cam.targetTexture = target;
        void Shot(string name, Vector3 eye, Vector3 at)
        {
            cam.transform.position = eye;
            cam.transform.LookAt(at);
            cam.Render();
            RenderTexture.active = target;
            var image = new Texture2D(target.width, target.height, TextureFormat.RGB24, false);
            image.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0);
            image.Apply();
            RenderTexture.active = null;
            File.WriteAllBytes(Path.Combine(folder, name + ".png"), image.EncodeToPNG());
            Destroy(image);
        }
        Vector3 centre = story.Waves.transform.position;
        Transform kart = story.Tryout.transform, lights = GameObject.Find("Ruined Gate")?.transform, tower = null;
        Transform stand = GameObject.Find("Ruined Colonnade")?.transform, tunnel = GameObject.Find("Tunnel")?.transform, boom = story.Vrenn != null ? story.Vrenn.transform : null;
        if (tag == "fight")
        {
            Vector3 boss = story.CurrentJob.boss.transform.position;
            Shot("act2_fight", centre + (centre - boss).normalized * 18f + Vector3.up * 9f, boss);
            if (lights != null) Shot("act2_lights_red", lights.position - lights.forward * 12f + Vector3.up * 3f, lights.position + Vector3.up * 7.2f);
        }
        else
        {
            Shot("act2_overview", centre + new Vector3(-95f, 110f, -120f), centre);
            if (kart != null) Shot("act2_kart", kart.position + kart.right * 3.5f + kart.forward * 2f + Vector3.up * 2.2f, kart.position + Vector3.up * 0.4f);
            if (kart != null) Shot("act2_crash_site", kart.position + kart.right * 14f - kart.forward * 8f + Vector3.up * 7f, kart.position);
            if (lights != null) Shot("act2_gate", lights.position - lights.forward * 22f + Vector3.up * 4f, lights.position + Vector3.up * 4f);
            if (boom != null) Shot("act2_vrenn", boom.position + boom.forward * 2.6f + Vector3.up * 1.3f, boom.position + Vector3.up * 1.1f);
            if (tower != null) Shot("act2_tower", tower.position + tower.forward * 10f + Vector3.up * 4f, tower.position + Vector3.up * 4f);
            if (stand != null) Shot("act2_colonnade", stand.position + stand.forward * 18f + Vector3.up * 4f, stand.position + Vector3.up * 2f);
            if (tunnel != null) Shot("act2_tunnel", tunnel.position + tunnel.forward * 14f + Vector3.up * 3f, tunnel.position + Vector3.up * 2f);
            // The track's features (12-05) and the start line.
            foreach (string feature in new[] { "Sandstone Table (jump)", "Stone Ripples", "Tipped Causeway Slab (kicker)", "Fallen Column 2", "Fallen Ring Arch", "Sandstone Arch (over the gully)", "Boost Glyph 1", "Infield Boost Glyph", "Infield Paths", "Ruins and Rocks" })
            {
                Transform f = GameObject.Find(feature)?.transform;
                if (f != null) Shot("act2_feature_" + feature.Replace(" ", "_").ToLowerInvariant(), f.position - f.forward * 16f + f.right * 6f + Vector3.up * 5f, f.position + Vector3.up);
            }
            if (lights != null) Shot("act2_start_line", lights.position - lights.forward * 9f + lights.right * 7f + Vector3.up * 2f, lights.position + Vector3.up * 6f);
        }
        Destroy(cam.gameObject);
        target.Release();
        Note("pictures " + (tag == "" ? "of the Speedway" : tag));
    }
}
