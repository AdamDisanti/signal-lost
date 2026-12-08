// Install only in a disposable project's Assets/Editor; never in the real project.
// Batch: -executeMethod CrystalCavesStorySmoke.Start (no -quit; it exits itself).
// Plays CrystalCaves.unity through the whole story: welcome, the three jobs (tasks, boss, trophy on the rack, part
// handed to Cavendish), the Axolotl's gate (parts handed in, Disruptor), the fight with its chamber chameleons, the
// module, the homecoming and the boat; plus the scanner's route-chameleon override.
using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using SignalLost.Combat;
using SignalLost.Enemies.Caves;
using SignalLost.Enemies.Desert;
using SignalLost.Player;
using SignalLost.Progression;
using SignalLost.Scanner;
using SignalLost.Story;
using SignalLost.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

[InitializeOnLoad]
public static class CrystalCavesStorySmoke
{
    private const string Key = "SignalLost.CrystalCavesStorySmoke";
    private const string ScenePath = "Assets/Scenes/Large Areas/CrystalCaves.unity";
    internal static bool done;
    internal static string report = "";
    private static string error;
    private static string Backup => CampSave.FilePath + ".smoke-backup";

    // Puts the player's camp save back exactly as it was before the test.
    private static void RestoreSave()
    {
        if (SessionState.GetBool(Key + "HadSave", false) && File.Exists(Backup)) File.Copy(Backup, CampSave.FilePath, true);
        else File.Delete(CampSave.FilePath);
        File.Delete(Backup);
    }
    private static CrystalCavesStorySmokeRunner runner;

    static CrystalCavesStorySmoke()
    {
        EditorApplication.update += Update;
        Application.logMessageReceived += (message, trace, type) =>
        {
            if (!SessionState.GetBool(Key, false) || !EditorApplication.isPlaying) return;
            if (type != LogType.Error && type != LogType.Exception && type != LogType.Assert) return;
            if (message.StartsWith("ArgumentOutOfRangeException: Index was out of range.") && trace.Contains("UnityEditor.Search.SearchDatabase")) return;
            error = message + "\n" + trace;
        };
    }

    public static void Start()
    {
        string project = Path.GetFullPath(Path.Combine(Application.dataPath, "..")).Replace('\\', '/');
        string temporary = Path.GetFullPath(Path.GetTempPath()).Replace('\\', '/').TrimEnd('/') + "/";
        if (!Application.isBatchMode || !project.StartsWith(temporary, StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Use only a disposable batch-mode project under the system temporary directory.");
        // The camp save lives under the company/product name, shared with the real project: keep it out of the test.
        if (File.Exists(CampSave.FilePath)) File.Copy(CampSave.FilePath, Backup, true);
        else File.Delete(Backup);
        SessionState.SetBool(Key + "HadSave", File.Exists(CampSave.FilePath));
        File.Delete(CampSave.FilePath);
        EditorSceneManager.OpenScene(ScenePath);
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
            Require(EditorApplication.timeSinceStartup < SessionState.GetFloat(Key + "Deadline", 0), "Smoke timed out. So far: " + report);
            if (!EditorApplication.isPlaying || EditorApplication.isCompiling) return;
            if (runner == null) runner = new GameObject("Crystal Caves Story Smoke").AddComponent<CrystalCavesStorySmokeRunner>();
            if (!done) return;
            Debug.Log("CRYSTAL_CAVES_STORY_PLAY_MODE_PASS:" + report);
            SessionState.SetBool(Key, false);
            RestoreSave();
            EditorApplication.Exit(0);
        }
        catch (Exception exception)
        {
            SessionState.SetBool(Key, false);
            RestoreSave();
            Debug.LogException(exception);
            Debug.Log("CRYSTAL_CAVES_STORY_PLAY_MODE_FAIL after:" + report);
            EditorApplication.Exit(1);
        }
    }

    internal static void Require(bool ok, string message)
    {
        if (!ok) throw new InvalidOperationException(message);
    }
}

public sealed class CrystalCavesStorySmokeRunner : MonoBehaviour
{
    private const BindingFlags Any = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
    private CavesStory story;
    private CharacterController body;
    private Health hp;
    private PlayerInteractor interactor;
    private ScannerController scanner;
    private AxolotlLair lair;

    private static void Require(bool ok, string message) => CrystalCavesStorySmoke.Require(ok, message);
    private static void Note(string line) => CrystalCavesStorySmoke.report += " " + line + ";";
    private static T Field<T>(object owner, string name) => (T)owner.GetType().GetField(name, Any).GetValue(owner);

    private IEnumerator Start()
    {
        yield return new WaitForSeconds(2f);
        story = FindAnyObjectByType<CavesStory>();
        var player = FindAnyObjectByType<FirstPersonController>();
        body = player.GetComponent<CharacterController>();
        hp = player.GetComponentInChildren<Health>();
        interactor = player.GetComponentInChildren<PlayerInteractor>(true);
        scanner = player.GetComponentInChildren<ScannerController>(true);
        lair = FindAnyObjectByType<AxolotlLair>();
        Require(story != null && interactor != null && scanner != null && lair != null, "Missing the story, player interactor, scanner or lair.");
        PlayerSpawnPoint spawn = FindAnyObjectByType<PlayerSpawnPoint>();
        Require(Vector3.Distance(player.transform.position, spawn.transform.position) < 2f &&
                Vector3.Distance(spawn.transform.position, IslandDock.Find(IslandDock.Role.Arrival).Landing.position) < 2f, "The player doesn't start on the dock.");
        Require(story.Current == CavesStory.Stage.Welcome, "Expected the welcome first.");
        // Before Cavendish: the raised scanner has nothing at all (no beeps, empty bar).
        var toggle = scanner.GetComponentInParent<FirstPersonController>().GetComponentInChildren<ScannerToggle>(true);
        toggle.SetRaised(true);
        yield return new WaitForSeconds(1f);
        Require(scanner.Silenced && scanner.CurrentTarget == null && scanner.SignalStrength01 == 0f, $"The scanner found {scanner.CurrentTarget} before the first talk with Cavendish.");
        story.SkipToKnuckles();
        yield return new WaitForSeconds(1f);
        var forge = Field<ForgeBench>(story, "forge");
        var nodes = Field<ForgeNode[]>(story, "nodes");
        Require(story.Current == CavesStory.Stage.Knuckles, $"Expected Knuckle Down after the welcome, got {story.Current}.");
        Require(!scanner.Silenced && scanner.CurrentTarget != null && nodes.Any(n => scanner.CurrentTarget.gameObject == n.gameObject), "The scanner didn't lead to a forge node after Cavendish.");
        toggle.SetRaised(false);
        Note("silent until Cavendish");
        Require(Vector3.Distance(PlayerSpawnPoint.Current.transform.position, Field<Transform>(story, "campRespawn").position) < 0.1f, "The respawn didn't move to the camp.");
        Note("welcome");

        // Knuckle Down: bare fists before the forge (every player has them since 12-05); Knuckles I (no Moon Shoes) after;
        // the sealing crystals break only to punches.
        var gear = player.GetComponent<PlayerGear>();
        var bare = player.GetComponent<SignalLost.Melee.MeleeLoadout>();
        Require(bare != null && bare.KnuckleTier == 0, "Expected bare fists (no knuckles) before the forge.");

        // The forge mini-game: the forge waits for the parts; E on a node lends the hammer (the tools go away) and only
        // hammer hits work it; any 3 hits break it (no weak spot); the hammer goes back when the node breaks.
        var hammer = Field<ForgeHammer>(forge, "hammer");
        Require(forge.Interact(interactor) && !forge.Working && !hammer.InUse, "The forge should only say what's missing before the parts are in.");
        foreach (ForgeNode node in nodes)
        {
            Require(node.GetComponent<Health>() == null, node.name + " can be hurt by things other than the hammer.");
            Require(node.Interact(interactor) && hammer.InUse && gear.Holstered && !gear.Laser.enabled, node.name + " didn't lend the hammer and put the tools away.");
            Require(nodes.All(other => !other.CanInteract(interactor)) && !forge.CanInteract(interactor), "Something else could take the hammer while it was lent.");
            int hits = 0;
            var cracks = Field<GameObject[]>(node, "crackStages");
            Require(cracks.Length == 2 && cracks.All(c => !c.activeSelf), node.name + " should start with no cracks showing.");
            while (!node.IsBroken && hits < 10)
            {
                node.Strike(node.Centre + Vector3.up * 0.5f);
                hits++;
                if (!node.IsBroken) Require(cracks.Count(c => c.activeSelf) == hits, $"{node.name} shows {cracks.Count(c => c.activeSelf)} crack sets after {hits} hits.");
            }
            Require(node.IsBroken && hits == 3, $"{node.name} took {hits} hits; expected 3.");
            yield return null;
            Require(!hammer.InUse && !gear.Holstered, "The hammer wasn't taken back after " + node.name + " broke.");
        }
        Require(forge.Ready, "The forge isn't ready with all three parts in.");
        yield return new WaitForSeconds(1f);
        typeof(ScannerController).GetMethod("ScanForNearestTarget", Any).Invoke(scanner, null); // lowered above, so it isn't rescanning by itself
        Require(scanner.CurrentTarget != null && scanner.CurrentTarget.gameObject == forge.gameObject, "The scanner didn't lead to the forge once the parts were in.");
        Note("forge nodes");

        // The forge's focus-ring mini-game: E holds the player at the anvil (body still shown) with the cursor free; six
        // targets over three areas, two each, never the same twice running; the ring's size at the push is the grade, and
        // the grades fill the bar; short of 100 % the heat is gone until the bellows; a full bar forges the knuckles.
        var controller = player.GetComponent<FirstPersonController>();
        Require(forge.GradeFor(60f) == ForgeBench.Grade.Perfect && forge.GradeFor(90f) == ForgeBench.Grade.Great &&
                forge.GradeFor(140f) == ForgeBench.Grade.Good && forge.GradeFor(999f) == ForgeBench.Grade.Miss, "The circle grades are off.");
        Require(forge.GetComponentInChildren<ForgeBellows>().CanInteract(interactor) == false, "The bellows work before an attempt has failed.");
        Require(forge.Interact(interactor) && forge.Working && hammer.InUse && gear.Holstered && controller.enabled && controller.Held && Cursor.lockState != CursorLockMode.Locked,
            "The forge didn't start the mini-game (player held with the body shown, cursor free, hammer in hand).");
        Require(forge.Order.Count == forge.Circles && Enumerable.Range(0, 3).All(area => forge.Order.Count(o => o == area) == 2) &&
                Enumerable.Range(1, forge.Order.Count - 1).All(step => forge.Order[step] != forge.Order[step - 1]), "The circles aren't two per area, apart: " + string.Join(",", forge.Order));
        IEnumerator Circle(float ring, int expectBar)
        {
            int before = forge.Grades.Count;
            float until = Time.time + 8f;
            while (forge.Current != ForgeBench.Phase.Circle && Time.time < until) yield return null;
            forge.ResolveCircleForTests(ring);
            while (forge.Grades.Count == before && Time.time < until) yield return null;
            Require(forge.Bar == expectBar, $"The bar is at {forge.Bar} %; expected {expectBar} % (pushed in with the ring at {ring} px).");
        }
        // Attempt 1: misses until it can't be filled (after 3: 3 x 25 % left is under 100 %).
        for (int i = 0; i < 3; i++) yield return Circle(999f, 0);
        float waitEnd = Time.time + 6f;
        while (forge.Working && Time.time < waitEnd) yield return null;
        Require(!forge.Working && !forge.Forged && !forge.Heated && !hammer.InUse && !controller.Held, "A failed attempt didn't end cold with the player free.");
        Require(forge.Interact(interactor) && !forge.Working, "The cold forge started an attempt.");
        Require(forge.GetComponentInChildren<ForgeBellows>().Interact(interactor) && forge.Heated, "The bellows didn't heat the blank.");
        // Attempt 2: Good 15, Great 20, Perfect 25, then Perfects to 110.
        Require(forge.Interact(interactor) && forge.Working, "The forge didn't start again after the bellows.");
        yield return Circle(140f, 15);
        yield return Circle(90f, 35);
        yield return Circle(60f, 60);
        yield return Circle(55f, 85);
        yield return Circle(55f, 110);
        waitEnd = Time.time + 6f;
        while (!forge.Forged && Time.time < waitEnd) yield return null;
        Require(forge.Forged && !forge.IsDone && !forge.Working && !controller.Held, "A full bar didn't forge the knuckles and free the player.");
        Require(bare.KnuckleTier == 0, "The knuckles were equipped before the player took them from the bench.");
        Require(forge.Interact(interactor) && forge.IsDone, "E on the bench didn't equip the forged knuckles.");
        Require(!forge.Interact(interactor), "The forge could be used twice.");
        yield return null;
        Require(!hammer.InUse && !gear.Holstered, "The hammer wasn't taken back after the forge.");
        Note("forge");
        var melee = player.GetComponent<SignalLost.Melee.MeleeLoadout>();
        Require(melee != null && melee.KnuckleTier == 1 && melee.ShoeTier == 0 && gear.CanUseFists && !player.DoubleJump,
            "Expected Knuckles I and no Moon Shoes after the forge.");
        Require(SignalLost.Mudlands.MudlandsProgress.Has(SignalLost.Mudlands.MudlandsProgress.KnucklesFlag), "The knuckles flag wasn't set.");
        var posts = Field<SignalLost.Story.PunchPost[]>(story, "posts");
        // 12-07: the crystals stay whole, with no health bar, until Cavendish has been told about the knuckles.
        using (SignalLost.Melee.RageMeter.As(SignalLost.Melee.RageMeter.KillKind.Melee)) posts[0].GetComponent<Health>().TakeDamage(999f, player.gameObject);
        Require(!posts[0].IsBroken && !posts[0].Armed && posts[0].GetComponent<Health>().HideReadout, "A sealing crystal could be punched, or showed a health bar, before Cavendish was told.");
        Require(Field<Component>(story, "cavendish").GetComponent<QuestSignalSource>().enabled, "The scanner doesn't lead to Cavendish after the forge.");
        story.TellCavendishForTests();
        Require(posts[0].Armed && !posts[0].GetComponent<Health>().HideReadout, "Telling Cavendish didn't arm the crystals.");
        Note("crystals wait for Cavendish");
        Health first = posts[0].GetComponent<Health>();
        Require(!first.TakeDamage(999f, player.gameObject) && !posts[0].IsBroken, "A non-melee hit broke a post.");
        int scrapBefore = SignalLost.Inventory.PlayerInventory.Current.Scrap(SignalLost.Inventory.ScrapType.ScrapMetal);
        // One punch damages one crystal only, even where two meet (12-07: breaking one took a second with it).
        Health second = posts[1].GetComponent<Health>();
        float firstBefore = first.Normalized, secondBefore = second.Normalized;
        using (SignalLost.Melee.RageMeter.As(SignalLost.Melee.RageMeter.KillKind.Melee))
        {
            first.TakeDamage(1f, player.gameObject);
            second.TakeDamage(1f, player.gameObject);
        }
        Require(first.Normalized < firstBefore && Mathf.Approximately(second.Normalized, secondBefore), "One punch damaged two sealing crystals.");
        foreach (SignalLost.Story.PunchPost post in posts)
        {
            yield return null; // a punch a frame
            Require(story.Current == CavesStory.Stage.Knuckles, "Knuckle Down ended before every post was broken.");
            using (SignalLost.Melee.RageMeter.As(SignalLost.Melee.RageMeter.KillKind.Melee)) post.GetComponent<Health>().TakeDamage(999f, player.gameObject);
            Require(post.IsBroken, post.name + " didn't break to a punch.");
        }
        Require(story.Current == CavesStory.Stage.KnuckleReport, $"Expected the Knuckle Down report, got {story.Current}.");
        var cavendishSignal = Field<Component>(story, "cavendish").GetComponent<QuestSignalSource>();
        Require(cavendishSignal != null && cavendishSignal.enabled, "The scanner doesn't lead back to Cavendish after the stones.");
        story.SkipKnuckleReport();
        Require(SignalLost.Inventory.PlayerInventory.Current.Scrap(SignalLost.Inventory.ScrapType.ScrapMetal) > scrapBefore, "Knuckle Down's report didn't pay.");
        Require(story.Current == CavesStory.Stage.Tasks && story.JobIndex == 0, "Expected job 1's tasks after Knuckle Down.");
        Note("knuckle down");

        // The chamber refuses before any part is handed in.
        yield return Visit(lair.transform.position + Vector3.back * 5f, 2f);
        Require(!lair.InCutsceneOrFight, "The Axolotl started with no parts handed in.");
        Note("gate shut");

        Array jobs = Field<Array>(story, "jobs");
        for (int j = 0; j < 3; j++)
        {
            object job = jobs.GetValue(j);
            var group = Field<GameObject>(job, "group");
            var bosses = Field<DesertMiniBoss[]>(job, "bosses");
            var tasks = Field<QuestTask[]>(job, "tasks");
            Require(!group.activeSelf, $"Job {j + 1}: the boss is out before its tasks.");
            foreach (QuestTask task in tasks)
            {
                Require(task.Armed && task.GetComponent<QuestSignalSource>().enabled, $"{task.name} isn't armed with its signal on.");
                if (j == 0)
                {
                    var floating = task.GetComponentInChildren<SignalLost.Inventory.FloatingPickup>();
                    Require(floating != null && floating.Display != null && floating.Display.position.y - task.transform.position.y > 0.5f, $"{task.name} isn't floating.");
                }
                Require(task.Interact(interactor), $"{task.name} refused E.");
                if (j == 0) Require(task.GetComponentsInChildren<Collider>().All(c => !c.enabled || !c.gameObject.activeInHierarchy), $"{task.name} still blocks the way after pickup.");
            }
            Require(story.Current == CavesStory.Stage.Hunt && group.activeSelf, $"Job {j + 1}: no hunt after the tasks.");
            yield return Visit(bosses[0].transform.position + Vector3.back * 8f, 1f);
            float give = Time.time + 60f;
            while (bosses.Any(b => !b.IsDead) && Time.time < give)
            {
                hp.Heal(1000f);
                foreach (DesertMiniBoss boss in bosses)
                    if (!boss.IsDead) boss.GetComponent<Health>().TakeDamage(80f, body.gameObject);
                yield return new WaitForSeconds(0.25f);
            }
            Require(bosses.All(b => b.IsDead), $"Job {j + 1}: the boss didn't die.");
            yield return new WaitForSeconds(1.5f);
            Require(story.Current == CavesStory.Stage.Loot, $"Job {j + 1}: expected the loot stage, got {story.Current}.");

            ShipPartDrop part = FindObjectsByType<ShipPartDrop>().FirstOrDefault();
            Require(part != null, $"Job {j + 1}: no ship part dropped.");
            yield return Visit(Field<Transform>(part, "display").position, 1.5f);
            TrophyPickup trophy = FindAnyObjectByType<TrophyPickup>();
            Require(trophy != null && trophy.Interact(interactor), $"Job {j + 1}: no trophy to pick up.");
            yield return null;
            yield return null;
            // 12-07: picking it up sets it on the caves' rack by itself.
            TrophyStand[] rack = Field<TrophyStand[]>(story, "rack");
            Require(rack.Count(stand => !string.IsNullOrEmpty(stand.TrophyId)) == j + 1, $"Job {j + 1}: the trophy didn't go onto the caves' rack by itself.");
            Require(story.Current == CavesStory.Stage.Report, $"Job {j + 1}: expected the report, got {story.Current}.");
            story.SkipReport();
            Require(story.PartsHandedIn == j + 1, $"Job {j + 1}: the part wasn't handed in.");
            Note($"job {j + 1}");
        }

        // The finale: three parts handed in, but no Disruptor yet.
        Require(story.Current == CavesStory.Stage.Finale && Field<QuestSignalSource>(story, "chamberSignal").enabled, "Expected the finale with the chamber signal on.");
        Require(!scanner.DisruptsCamouflage, "The player shouldn't own the Disruptor yet.");
        yield return Visit(lair.transform.position + Vector3.back * 5f, 2f);
        Require(!lair.InCutsceneOrFight, "The Axolotl started without the Disruptor.");
        Note("gate needs disruptor");

        // The route-chameleon override (the chamber's quest signal is on).
        scanner.DisruptsCamouflage = true;
        CrystalChameleon routeChameleon = FindObjectsByType<CrystalChameleon>()
            .First(c => Field<float>(c, "questOverrideRadius") > 0f && !Field<bool>(c, "hideInWall"));
        MethodInfo scan = typeof(ScannerController).GetMethod("ScanForNearestTarget", Any);
        yield return Visit(routeChameleon.transform.position + routeChameleon.transform.forward * 12f, 0.5f);
        scan.Invoke(scanner, null);
        Require(scanner.CurrentTarget != null && scanner.CurrentTarget.GetComponentInParent<CrystalChameleon>() == routeChameleon,
            $"Within 20 m the scanner should follow {routeChameleon.name}, not {scanner.CurrentTarget}.");
        yield return Visit(routeChameleon.transform.position + routeChameleon.transform.forward * 40f, 0.5f);
        scan.Invoke(scanner, null);
        Require(scanner.CurrentTarget is QuestSignalSource, "Outside 20 m the quest signal should win.");
        Note("override");

        // The fight.
        yield return Visit(lair.transform.position + Vector3.back * 5f, 0.5f);
        float wait = Time.time + 30f;
        CaveAxolotl axolotl = Field<CaveAxolotl>(lair, "axolotl");
        while (!(lair.InCutsceneOrFight && axolotl.Engaged) && Time.time < wait) { hp.Heal(1000f); yield return null; }
        Require(axolotl.Engaged, "The Axolotl fight didn't start with parts and Disruptor.");
        yield return new WaitForSeconds(0.5f);
        Require(story.Current == CavesStory.Stage.FinaleFight && !Field<QuestSignalSource>(story, "chamberSignal").enabled, "Expected the finale fight with the chamber signal off.");
        CrystalChameleon[] chamber = Field<CrystalChameleon[]>(lair, "chamberChameleons");
        Require(chamber.All(c => c.IsDisguised), "Chamber chameleons rose too early.");
        Require(chamber.All(c => c.GetComponentsInChildren<EnemySignalSource>(true).All(s => !s.enabled)), "Chamber chameleons must have no scanner signal.");
        var axolotlHp = axolotl.GetComponent<Health>();
        wait = Time.time + 40f;
        while (axolotl.DuelPhase < 2 && Time.time < wait)
        {
            hp.Heal(1000f);
            axolotlHp.TakeDamage(40f, body.gameObject);
            yield return new WaitForSeconds(0.3f);
        }
        Require(axolotl.DuelPhase >= 2, "The Axolotl never reached phase 2.");
        wait = Time.time + 25f;
        while (chamber.Any(c => c.IsDisguised) && Time.time < wait) { hp.Heal(1000f); yield return null; }
        Require(chamber.All(c => !c.IsDisguised), "Not every chamber chameleon rose in phase 2.");
        Note($"{chamber.Length} chamber chameleons rose");
        foreach (CrystalChameleon c in chamber) c.GetComponent<Health>().TakeDamage(9999f, body.gameObject);
        wait = Time.time + 120f;
        while (!axolotl.IsDead && Time.time < wait)
        {
            hp.Heal(1000f);
            if (axolotl.IsDisguised) axolotl.Disrupt();
            axolotlHp.TakeDamage(40f, body.gameObject);
            yield return new WaitForSeconds(0.25f);
        }
        Require(axolotl.IsDead, "The Axolotl didn't die.");
        yield return new WaitForSeconds(1f);
        Require(story.Current == CavesStory.Stage.FinaleLoot, $"Expected the module to pick up, got {story.Current}.");
        wait = Time.time + 15f;
        EngineCorePickup module = null;
        while (module == null && Time.time < wait) { module = FindAnyObjectByType<EngineCorePickup>(); yield return null; }
        Require(module != null, "The Flight Control Module didn't drop.");
        TrophyPickup gill = FindAnyObjectByType<TrophyPickup>(); // the finale also waits on the Gill Frond (11-20)
        Require(gill != null && gill.Interact(interactor), "No Gill Frond to pick up after the Axolotl.");
        yield return new WaitForSeconds(1.2f);
        yield return Visit(Field<Transform>(module, "display").position, 1.5f);
        Require(story.Current == CavesStory.Stage.Homecoming, $"Expected the homecoming, got {story.Current}.");
        Require(StageProgress.IsCleared(CaveAxolotl.Stage), "The Crystal Caves weren't cleared.");
        // Cavendish's wrap-up (the gill on the rack and the talk are dialogue, not driven here): the boat opens and the
        // scanner leads to it, over any chameleons still hiding (Amanda, 12-07).
        typeof(CavesStory).GetMethod("EnterDone", Any).Invoke(story, null);
        IslandDock boat = IslandDock.Find(IslandDock.Role.Arrival);
        Require(story.Current == CavesStory.Stage.Done && boat.IsOpen, "The dock's boat should be able to sail now.");
        toggle.SetRaised(true);
        yield return new WaitForSeconds(0.5f);
        typeof(ScannerController).GetMethod("ScanForNearestTarget", Any).Invoke(scanner, null);
        Require(scanner.CurrentTarget != null && scanner.CurrentTarget.gameObject == boat.gameObject, $"The scanner leads to {scanner.CurrentTarget} at the end, not the boat.");
        toggle.SetRaised(false);
        Note("module, boat open and on the scanner");
        CrystalCavesStorySmoke.done = true;
    }

    private IEnumerator Visit(Vector3 at, float seconds)
    {
        body.enabled = false;
        body.transform.position = at + Vector3.up * 0.3f;
        body.enabled = true;
        float end = Time.time + seconds;
        while (Time.time < end) { hp.Heal(1000f); yield return null; }
    }
}
