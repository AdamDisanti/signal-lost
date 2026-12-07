using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using SignalLost.Inventory;
using SignalLost.Player;
using SignalLost.Progression;
using SignalLost.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// Scratch-project-only smoke test (12-06): the propeller hat sold by Eugene. Not shipped in the user's Assets.
// Since 12-07 it's on the tutorial's shelf once the Chief Toad is beaten: checks that, Eugene's pitch, buying it, then
// loads the Mudlands and checks it is still worn there and gone from the shop.
[InitializeOnLoad]
public static class HatShopSmoke
{
    const string Key = "SignalLost.HatShopSmoke";
    static readonly StringBuilder log = new StringBuilder();
    static string Backup => CampSave.FilePath + ".smoke-backup";

    static HatShopSmoke() { EditorApplication.update += Tick; }

    public static void Start()
    {
        string project = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
        string temp = Path.GetFullPath(Path.GetTempPath()).TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;
        if (!Application.isBatchMode || !project.StartsWith(temp, StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Run this test only in a disposable batch-mode project under the system temp directory.");
        SessionState.SetBool(Key + "HadSave", File.Exists(CampSave.FilePath));
        if (File.Exists(CampSave.FilePath)) File.Copy(CampSave.FilePath, Backup, true);
        CampSave.Clear();
        EditorSceneManager.OpenScene("Assets/Scenes/Tutorial/Tutorial Demo.unity");
        SessionState.SetInt(Key, 1);
        SessionState.SetFloat(Key + "Start", (float)EditorApplication.timeSinceStartup);
        EditorApplication.EnterPlaymode();
    }

    static IEnumerator run;
    static void Tick()
    {
        int state = SessionState.GetInt(Key, 0);
        if (state == 0 || state == 3) return;
        if (EditorApplication.timeSinceStartup - SessionState.GetFloat(Key + "Start", 0) > 240) { Fail(new Exception("Timed out.")); return; }
        if (!EditorApplication.isPlaying || EditorApplication.isCompiling) return;
        if (state == 1) { SessionState.SetInt(Key, 2); run = Run(); }
        try { if (run != null && !run.MoveNext()) { run = null; Finish(); } }
        catch (Exception error) { run = null; Fail(error); }
    }

    static double waitUntil;
    static IEnumerable<bool> Wait(double seconds)
    {
        waitUntil = EditorApplication.timeSinceStartup + seconds;
        while (EditorApplication.timeSinceStartup < waitUntil) yield return true;
    }

    static void Check(bool ok, string what)
    {
        if (!ok) throw new Exception("FAILED: " + what);
        log.AppendLine(what);
    }

    static GameObject Player() => PlayerInventory.Current != null ? PlayerInventory.Current.gameObject : null;

    static bool HatShown(GameObject player)
    {
        var body = player.GetComponent<PlayerBody>();
        if (body == null) return false;
        var field = typeof(PlayerBody).GetField("hatModel", BindingFlags.NonPublic | BindingFlags.Instance);
        var hat = field != null ? field.GetValue(body) as Transform : null;
        return hat != null && hat.gameObject.activeSelf;
    }

    static List<Upgrade> SuitListings(UpgradeRegion region)
    {
        MerchantMenuUi shop = MerchantMenuUi.Instance;
        shop.Region = region;
        var filters = (Array)typeof(MerchantMenuUi).GetField("Filters", BindingFlags.NonPublic | BindingFlags.Static).GetValue(null);
        int suit = -1;
        for (int i = 0; i < filters.Length; i++)
        {
            object f = filters.GetValue(i);
            if ((UpgradeSlot)f.GetType().GetField("Item2").GetValue(f) == UpgradeSlot.Suit) suit = i;
        }
        typeof(MerchantMenuUi).GetField("tab", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(shop, suit);
        var listings = typeof(MerchantMenuUi).GetMethod("Listings", BindingFlags.NonPublic | BindingFlags.Instance);
        return ((IEnumerable<Upgrade>)listings.Invoke(shop, new object[] { PlayerInventory.Current, true })).ToList();
    }

    static IEnumerator Run()
    {
        foreach (bool _ in Wait(3)) yield return null;
        Upgrade hat = UpgradeCatalog.Find("propeller_hat");
        Check(hat != null && hat.PropellerHat && hat.Region == UpgradeRegion.Tutorial && hat.Slot == UpgradeSlot.Suit, "The catalog has the Propeller Hat (Suit, the tutorial's shop).");
        Check(hat.Description == "A propeller hat...?" && hat.Description.IndexOf("fl", StringComparison.OrdinalIgnoreCase) < 0,
            "Its description is just \"A propeller hat...?\" (no mention of flying).");
        Check(hat.Cost.Length == 1 && hat.Cost[0].Item1 == ScrapType.ScrapMetal && hat.Cost[0].Item2 == 5, "It costs 5 scrap metal.");
        Check(ItemCatalog.Icon(hat.Id) != null, "It has an icon (the HUD's pixel-art hat).");

        GameObject player = Player();
        Check(player != null, "The Tutorial has a player.");
        PropellerHat worn = player.GetComponent<PropellerHat>();
        Check(worn != null && !worn.Owned && !PropellerHat.PlayerOwns, "A new game starts without the hat.");
        foreach (bool _ in Wait(0.5)) yield return null;
        Check(!HatShown(player), "The body wears the orange cap, not the hat.");

        var story = UnityEngine.Object.FindAnyObjectByType<SignalLost.Story.TutorialStory>();
        Check(story != null && story.Current < SignalLost.Story.TutorialStory.Stage.ToadBeaten && !MerchantMenuUi.HatOnSale && !SuitListings(UpgradeRegion.Tutorial).Contains(hat),
            "Before the Chief Toad is beaten, the tutorial's shop doesn't sell it.");
        MerchantMenuUi shop = MerchantMenuUi.Instance;
        shop.Region = UpgradeRegion.Tutorial;
        shop.Open(player.transform, player.transform);
        foreach (bool _ in Wait(0.3)) yield return null;
        Check(!CampSave.HatOffered, "...and Eugene doesn't pitch it yet.");
        shop.Close();
        // The Chief Toad beaten (the stage only: the fight has its own smoke).
        typeof(SignalLost.Story.TutorialStory).GetField("stage", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(story, SignalLost.Story.TutorialStory.Stage.ToadBeaten);
        Check(MerchantMenuUi.HatOnSale, "The Chief Toad beaten: the hat goes on sale.");
        foreach (UpgradeRegion region in Enum.GetValues(typeof(UpgradeRegion)))
            Check(SuitListings(region).Contains(hat) == (region == UpgradeRegion.Tutorial),
                region == UpgradeRegion.Tutorial ? "The tutorial's shop stocks it." : $"The {region} shop doesn't.");

        // The first time the shop opens after the fight, Eugene points it out and the shop opens on it.
        shop.Region = UpgradeRegion.Tutorial;
        shop.Open(player.transform, player.transform);
        foreach (bool _ in Wait(0.3)) yield return null;
        var selected = typeof(MerchantMenuUi).GetField("selected", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(shop) as Upgrade;
        var note = typeof(MerchantMenuUi).GetField("note", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(shop) as TMPro.TextMeshProUGUI;
        Check(selected == hat && note != null && note.text.Contains("A propeller hat...?") && note.text.StartsWith("Eugene"),
            $"First visit after the toad: the shop opens on the hat, selected, and Eugene says \"A propeller hat...?\" ({note?.text}).");
        Check(CampSave.HatOffered, "...once per run (saved).");
        shop.Close();
        shop.Open(player.transform, player.transform);
        selected = typeof(MerchantMenuUi).GetField("selected", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(shop) as Upgrade;
        Check(selected == null && !note.text.Contains("propeller"), "Opened again: no pitch.");
        shop.Close();

        var pockets = PlayerInventory.Current;
        pockets.AddScrap(ScrapType.ScrapMetal, 5);
        Check(pockets.Buy(hat), "Buying it with 5 scrap metal works.");
        Check(pockets.Scrap(ScrapType.ScrapMetal) == 0, "It took the 5 scrap metal.");
        Check(CampSave.HasPropellerHat, "The purchase is saved.");
        foreach (bool _ in Wait(0.5)) yield return null;
        Check(worn.Owned && PropellerHat.PlayerOwns, "The player owns the hat.");
        Check(HatShown(player), "The body wears the hat in place of the cap.");
        Check(Mathf.Approximately(worn.FlightSeconds, 8f) && Mathf.Approximately(worn.CooldownSeconds, 60f), "8 s of flight, a 60 s cooldown (12-06).");
        var hatField = typeof(PlayerBody).GetField("hatModel", BindingFlags.NonPublic | BindingFlags.Instance);
        var hatModel = (Transform)hatField.GetValue(player.GetComponent<PlayerBody>());
        Check(!PlayerBody.ThirdPerson && hatModel.GetComponentsInChildren<Renderer>().All(r => r.shadowCastingMode == UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly),
            "In first person the hat, propeller included, only casts its shadow (not seen looking up).");
        Check(!SuitListings(UpgradeRegion.Tutorial).Contains(hat), "It's gone from the shop.");

        // A later island: the pockets start empty there, but the hat stays.
        EditorSceneManager.LoadSceneInPlayMode("Assets/Scenes/Large Areas/Mudlands.unity", new LoadSceneParameters(LoadSceneMode.Single));
        foreach (bool _ in Wait(5)) yield return null;
        player = Player();
        Check(player != null && player.scene.name == "Mudlands", "The Mudlands loaded with a player.");
        worn = player.GetComponent<PropellerHat>();
        Check(worn != null && worn.Owned && PropellerHat.PlayerOwns, "In the Mudlands the player still owns the hat.");
        Check(HatShown(player), "In the Mudlands the body still wears it.");
        Check(!SuitListings(UpgradeRegion.Mudlands).Contains(hat), "The Mudlands shop doesn't sell it again.");

        // The drone-cam stand-in (cutscenes that show the player) wears it too.
        var root = new GameObject("Hat Smoke Figure").transform;
        MechanicModel.Figure figure = MechanicModel.BuildFigure(root, SignalLost.World.Outfits.Paint, Vector3.zero, Vector3.zero, 1f, 1f,
            SignalLost.World.Outfits.Mechanic(SignalLost.World.StageTheme.Current));
        Check(MechanicModel.WearPropellerHat(figure, PropellerHat.PlayerOwns) != null, "A cutscene figure wears the hat.");

        CampSave.Clear();
        Check(!PropellerHat.OwnedWith(null), "New Game (clearing the save) takes it away again.");
    }

    static void Finish()
    {
        Restore();
        log.AppendLine("PASS");
        File.WriteAllText("Logs/HatShopSmoke.txt", log.ToString());
        EditorApplication.Exit(0);
    }

    static void Restore()
    {
        if (SessionState.GetBool(Key + "HadSave", false) && File.Exists(Backup)) { File.Copy(Backup, CampSave.FilePath, true); File.Delete(Backup); }
        else if (File.Exists(CampSave.FilePath)) File.Delete(CampSave.FilePath);
    }

    static void Fail(Exception error)
    {
        SessionState.SetInt(Key, 3);
        Restore();
        log.AppendLine("FAIL: " + error);
        File.WriteAllText("Logs/HatShopSmoke.txt", log.ToString());
        Debug.LogException(error);
        EditorApplication.Exit(1);
    }
}
