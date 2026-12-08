using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using SignalLost.Combat;
using SignalLost.Core;
using SignalLost.Inventory;
using SignalLost.Player;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Scratch-project-only smoke test (12-07, Adam): the supplies on keys, in the Mudlands (where the drink key also chugs).
// 1. Controls: "Take a Hangover Pill" is rebindable, 4 by default; the drink key's label mentions the snacks.
// 2. Mystery Snack heals 50. With snacks and missing health the drink key eats a snack instead of a sip (no drink
//    added); at full health or with none left it sips as before.
// 3. The car's hold-to-chug takes back a snack still on its way (none eaten).
// 4. The pills key's action takes a pill only when there's a drink to wear off, and wears off one.
// Writes Logs/SupplyKeysSmoke.txt.
[InitializeOnLoad]
public static class SupplyKeysSmoke
{
    const string Key = "SignalLost.SupplyKeysSmoke";
    static readonly StringBuilder log = new StringBuilder();
    static string Backup => SignalLost.Progression.CampSave.FilePath + ".supply-keys-backup";
    static IEnumerator<bool> run;

    static SupplyKeysSmoke() { EditorApplication.update += Tick; }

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
        if (EditorApplication.timeSinceStartup - SessionState.GetFloat(Key + "Start", 0) > 240) { Done(new Exception("Timed out.")); return; }
        if (!EditorApplication.isPlaying || EditorApplication.isCompiling) return;
        if (state == 1) { SessionState.SetInt(Key, 2); run = Run(); }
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

    static IEnumerator<bool> Run()
    {
        foreach (bool _ in Wait(4)) yield return true;
        PlayerInventory pockets = PlayerInventory.Current;
        Check(pockets != null, "The Mudlands has a player.");
        var flask = pockets.GetComponent<PlayerFlask>();
        var hp = pockets.GetComponent<Health>();
        hp.Invulnerable = false;
        pockets.Add(PlayerItem.Flask);

        // 1. Controls.
        KeyBindings.Binding pills = KeyBindings.All.FirstOrDefault(b => b.Id == "hangover_pills");
        Check(pills != null && pills.Default == "<Keyboard>/4" && pills.Path == "<Keyboard>/4" && pills.Label.Contains("Hangover Pill"),
            "Controls: \"Take a Hangover Pill\" is a rebindable key, 4 by default.");
        Check(KeyBindings.All.Count(b => b.Default == "<Keyboard>/4") == 1, "Nothing else defaults to 4.");
        Check(KeyBindings.All.First(b => b.Id == "drink").Label.Contains("Snack"), "The drink key's label says snacks come first.");

        // 2. Snacks first on the drink key.
        Upgrade snack = UpgradeCatalog.Find(PlayerFlask.SnackId);
        Check(snack != null && Mathf.Approximately(snack.Heal, 50f) && snack.Description.Contains("50"), "A Mystery Snack heals 50.");
        pockets.AddScrap(ScrapType.FuelCells, 2);
        pockets.AddScrap(ScrapType.Wiring, 3);
        Check(pockets.Buy(snack) && pockets.Buy(snack) && pockets.Buy(UpgradeCatalog.Find(PlayerFlask.PillsId)) && flask.Snacks == 2 && flask.Pills == 1,
            "Bought two snacks and a pill.");

        Check(!flask.TrySnack(), "At full health the drink key doesn't spend a snack (it sips).");
        hp.TakeDamage(70f, null);
        float before = hp.Current;
        int drinks = flask.DrunkStacks;
        Check(flask.TrySnack() && flask.SnackPending && !flask.IsDrinking, "Hurt, the drink key queues a snack instead of a sip.");
        foreach (bool _ in Wait(PlayerFlask.SnackDelay + 0.3f)) yield return true;
        Check(!flask.SnackPending && flask.Snacks == 1 && Mathf.Abs(hp.Current - Mathf.Min(hp.Max, before + 50f)) < 0.01f && flask.DrunkStacks == drinks,
            $"...which heals 50 ({before:0} -> {hp.Current:0}) and adds no drink.");

        // 3. The chug takes a queued snack back.
        hp.TakeDamage(60f, null);
        foreach (bool _ in Wait(1.2)) yield return true;
        Check(flask.TrySnack() && flask.CancelSip(), "The car's chug takes back a snack still on its way...");
        foreach (bool _ in Wait(PlayerFlask.SnackDelay + 0.3f)) yield return true;
        Check(flask.Snacks == 1 && !flask.SnackPending, "...and it isn't eaten.");

        // Eat the last one, then the key drinks again.
        Check(flask.TrySnack(), "The last snack...");
        foreach (bool _ in Wait(PlayerFlask.SnackDelay + 0.5f)) yield return true;
        Check(flask.Snacks == 0, "...is eaten.");
        hp.TakeDamage(30f, null);
        foreach (bool _ in Wait(1.0)) yield return true;
        Check(!flask.TrySnack() && flask.TryDrink(), "Out of snacks, the drink key sips again.");
        foreach (bool _ in Wait(1.2)) yield return true;
        Check(flask.DrunkStacks == drinks + 1, "The sip added a drink.");

        // 4. Pills.
        int drunk = flask.DrunkStacks;
        Check(flask.TakePills() && flask.DrunkStacks == drunk - 1 && flask.Pills == 0, "The pills key takes a pill and wears off a drink.");
        Check(!flask.TakePills(), "With none left it does nothing.");
        pockets.AddScrap(ScrapType.Wiring, 3);
        pockets.Buy(UpgradeCatalog.Find(PlayerFlask.PillsId));
        flask.SoberBy(10);
        Check(!flask.TakePills() && flask.Pills == 1, "Sober, it doesn't waste a pill.");
    }

    static void Done(Exception error)
    {
        SessionState.SetInt(Key, 3);
        string path = SignalLost.Progression.CampSave.FilePath;
        if (SessionState.GetBool(Key + "HadSave", false) && File.Exists(Backup)) { File.Copy(Backup, path, true); File.Delete(Backup); }
        else if (File.Exists(path)) File.Delete(path);
        log.AppendLine(error == null ? "PASS" : "FAIL: " + error.Message);
        File.WriteAllText("Logs/SupplyKeysSmoke.txt", log.ToString());
        EditorApplication.Exit(error == null ? 0 : 1);
    }
}
