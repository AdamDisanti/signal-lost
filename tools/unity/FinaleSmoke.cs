using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using SignalLost.Combat;
using SignalLost.Finale;
using SignalLost.Inventory;
using SignalLost.Mudlands;
using SignalLost.Player;
using SignalLost.Progression;
using SignalLost.Scanner;
using SignalLost.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Batch Play-mode check of the final boss slice (docs/final-boss.md) in the Wasteland scene: the playtest loadout,
// the intro, the mech's attacks, the shields' tasks (motes, the light beam) and the overload wipe, the boss combo, the crew call-in, a death and phase retry, the car
// blast, the phase 2 placeholder task, phase 3 and the end. Copy into an Editor folder of a disposable project copy:
//   Unity -batchmode -projectPath <temp-project> -executeMethod FinaleSmoke.Start -logFile <log>
// Omit -quit. Add -finaleRender (without -nographics) to save captures to Logs/Finale_*.png. Not a physical-input test.
[InitializeOnLoad]
public static class FinaleSmoke
{
    private const string Key = "FinaleSmoke";
    private const string Scene = "Assets/Scenes/Large Areas/Wasteland.unity";
    private static readonly List<string> report = new List<string>();
    private static readonly Stack<IEnumerator> steps = new Stack<IEnumerator>();
    private static double resume;
    private static bool started;

    static FinaleSmoke() { EditorApplication.update += Tick; }

    // The camp save is shared with the real game (same data folder): set aside here, put back on exit (12-06: the boss
    // combo now remembers it has been used, in the save).
    private static string Backup => CampSave.FilePath + ".finale-smoke-backup";

    private static void RestoreSave()
    {
        if (SessionState.GetBool(Key + "HadSave", false) && File.Exists(Backup)) File.Copy(Backup, CampSave.FilePath, true);
        else File.Delete(CampSave.FilePath);
        File.Delete(Backup);
    }

    public static void Start()
    {
        if (File.Exists(CampSave.FilePath)) File.Copy(CampSave.FilePath, Backup, true);
        SessionState.SetBool(Key + "HadSave", File.Exists(CampSave.FilePath));
        File.Delete(CampSave.FilePath);
        EditorSceneManager.OpenScene(Scene);
        SessionState.SetBool(Key, true);
        SessionState.SetFloat(Key + "Time", (float)EditorApplication.timeSinceStartup);
        EditorApplication.EnterPlaymode();
    }

    private static void Tick()
    {
        if (!SessionState.GetBool(Key, false)) return;
        if (EditorApplication.timeSinceStartup - SessionState.GetFloat(Key + "Time", 0) > 600) { Fail(new Exception("Timed out.")); return; }
        if (!EditorApplication.isPlaying || EditorApplication.isCompiling || EditorApplication.timeSinceStartup < resume) return;
        try
        {
            if (!started) { started = true; steps.Push(Run()); }
            while (steps.Count > 0)
            {
                IEnumerator top = steps.Peek();
                if (!top.MoveNext()) { steps.Pop(); continue; }
                if (top.Current is IEnumerator nested) { steps.Push(nested); continue; }
                resume = EditorApplication.timeSinceStartup + (top.Current is float seconds ? seconds : 0);
                return;
            }
            SessionState.SetBool(Key, false);
            Directory.CreateDirectory("Logs");
            File.WriteAllLines("Logs/FinaleSmoke.txt", report);
            Debug.Log("FINALE_SMOKE_PASS\n" + string.Join("\n", report));
            RestoreSave();
            EditorApplication.Exit(0);
        }
        catch (Exception ex) { Fail(ex); }
    }

    private static readonly List<string> errors = new List<string>();

    private static IEnumerator Run()
    {
        Application.logMessageReceived += (message, stack, type) =>
        {
            if ((type == LogType.Exception || type == LogType.Error) && !(message + stack).Contains("SearchDatabase")) errors.Add(message + "\n" + stack);
        };
        SignalLost.UI.MechanicBriefing.Suppressed = true; // switched back on where the briefings are tested
        yield return 3f;
        var life = UnityEngine.Object.FindAnyObjectByType<PlayerLife>();
        var pockets = life.GetComponent<PlayerInventory>();
        var encounter = UnityEngine.Object.FindAnyObjectByType<FinaleEncounter>();
        CavendishMech mech = encounter.Mech;
        Camera view = life.GetComponentInChildren<Camera>();

        // ---------- The playtest loadout ----------
        Check(pockets.Has(PlayerItem.MiningLaser) && pockets.Has(PlayerItem.Scanner) && pockets.Has(PlayerItem.Flask), "The player arrives with the laser, scanner and flask.");
        int lines = UpgradeCatalog.All.Count(u => u.OneOff);
        Check(UpgradeCatalog.All.Where(u => u.OneOff).All(u => pockets.Owns(u.Id)), $"Every upgrade tier that exists is installed ({lines}).");
        Check(life.GetComponent<PropellerHat>() != null && life.GetComponent<PropellerHat>().Owned, "Skipping to the final boss, the player has the propeller hat (12-06).");
        Check(Mathf.Approximately(life.Health.Max, 130f) && Mathf.Approximately(life.Health.Current, 130f), $"End-game health: {life.Health.Current:0} / {life.Health.Max:0}.");
        Check(pockets.HasKeyItem(KeyItems.LearnersPermit), "The Learner's Permit is in the pockets (Drunk Driving works here).");
        Check(mech.Current == CavendishMech.State.Dormant && mech.Health.Invulnerable && Mathf.Approximately(mech.Health.Max, 6000f), "The mech (6000 health) kneels by the wreck, powered down.");

        // ---------- Gear keys (12-06: 1 laser, 2 scanner, 3 fists, the wheel cycles) ----------
        var gear = life.GetComponent<PlayerGear>();
        Check(gear.Select(PlayerGear.Held.Scanner) && gear.InHand == PlayerGear.Held.Scanner, "2: the scanner comes out.");
        Check(gear.Select(PlayerGear.Held.Fists) && gear.InHand == PlayerGear.Held.Fists, "3: the fists come out.");
        Check(gear.Select(PlayerGear.Held.Laser) && gear.InHand == PlayerGear.Held.Laser, "1: the laser comes out.");
        System.Reflection.MethodInfo wheelStep = typeof(PlayerGear).GetMethod("Step", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        wheelStep.Invoke(gear, new object[] { 1 });
        PlayerGear.Held afterDown = gear.InHand;
        wheelStep.Invoke(gear, new object[] { 1 });
        PlayerGear.Held afterTwo = gear.InHand;
        wheelStep.Invoke(gear, new object[] { -1 });
        Check(afterDown == PlayerGear.Held.Scanner && afterTwo == PlayerGear.Held.Fists && gear.InHand == PlayerGear.Held.Scanner,
            $"The wheel cycles laser, scanner, fists and back ({afterDown}, {afterTwo}, {gear.InHand}).");
        gear.Select(PlayerGear.Held.Laser);

        // ---------- God mode (End): no damage at all ----------
        SignalLost.Core.CheatMode.Set(true);
        float godBefore = life.Health.Current;
        bool godHurt = life.Health.TakeDamage(50f, mech.gameObject) | life.Health.TakeExactDamage(50f) | life.Health.TakeUnblockableDamage(500f);
        SignalLost.Core.CheatMode.Set(false);
        Check(!godHurt && Mathf.Approximately(life.Health.Current, godBefore), "God mode (End) blocks every kind of damage, even the overload's.");
        yield return Capture("Arrival", view);

        // ---------- The intro ----------
        Teleport(life, encounter.transform.position + (life.transform.position - encounter.transform.position).normalized * 25f);
        yield return WaitFor(() => encounter.Current == FinaleEncounter.State.Intro, 3f, "Walking into the arena starts the intro.");
        // The intro cutscene (12-06): drone footage, Eugene at the player's side, the HUD hidden, the player held.
        yield return 1.5f;
        var introDrone = DroneCam.For(life);
        Check(SignalLost.Cutscenes.CutscenePlayer.Playing && introDrone.Showing && introDrone.Figure != null && introDrone.Figure.gameObject.activeSelf,
            "The intro is drone footage with the mechanic in shot.");
        Check(GameObject.Find("Eugene (cutscene)") != null, "Eugene stands with the player for the talk.");
        Check(!life.GetComponent<CharacterController>().enabled && life.GetComponent<FirstPersonController>().Held && life.Health.IsGuardedBy(SignalLost.Cutscenes.CutscenePlayer.Current),
            "The player is held and can't be hurt while it plays.");
        Check(UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None).All(c => !c.isRootCanvas || !c.enabled || c.sortingOrder >= SignalLost.Cutscenes.CutsceneUi.Order || c.renderMode != RenderMode.ScreenSpaceOverlay),
            "The HUD hides behind the letterbox.");
        yield return CaptureUi("Intro_Wide", introDrone.Camera);
        yield return 6f;
        yield return CaptureUi("Intro_Cockpit", introDrone.Camera);
        SignalLost.Cutscenes.CutscenePlayer.SkipCurrent();
        yield return WaitFor(() => !SignalLost.Cutscenes.CutscenePlayer.Playing && encounter.Current == FinaleEncounter.State.Fighting, 6f, "Holding Space skips the rest; the fight begins.");
        Check(encounter.Crew.Active && GameObject.Find("Eugene (cutscene)") == null, "Eugene sends the cousins in at the start (the usual call-in), and his cutscene stand-in is gone.");
        Check(!introDrone.Showing && life.GetComponent<CharacterController>().enabled && !life.GetComponent<FirstPersonController>().Held,
            "Back in first person, free to move.");
        encounter.Crew.ResetCall(); // the call-in checks below start fresh
        yield return WaitFor(() => mech.Current == CavendishMech.State.Fighting, 5f, "The mech stands up and the fight begins.");
        life.Health.Invulnerable = true;
        {
            Transform m = mech.transform;
            yield return CaptureFrom("Mech_Front", m.position + m.forward * 34f + m.right * 6f + Vector3.up * 5f, m.position + Vector3.up * 10f);
            yield return CaptureFrom("Mech_Back", m.position - m.forward * 28f + m.right * 14f + Vector3.up * 9f, m.position + Vector3.up * 11f);
            Vector3 c = mech.Rig.Cockpit.position;
            yield return CaptureFrom("Mech_Cockpit", c + m.forward * 6f + m.right * 2f + Vector3.up * 1.2f, c + Vector3.up * 0.8f + m.forward * 0.8f);
        }

        // ---------- The scrap magnet (phase 2's, checked first while the arena is still clear) ----------
        Teleport(life, mech.transform.position + mech.transform.forward * 18f);
        yield return 0.3f;
        bool forced = false;
        for (int tries = 0; tries < 200 && !forced; tries++) { forced = mech.ForceAttack("Scrap magnet"); if (!forced) yield return 0.05f; }
        float before = Vector3.Distance(life.transform.position, mech.transform.position), closest = before;
        for (float t = 0f; t < 12f && mech.AttackName == "Scrap magnet"; t += 0.05f)
        {
            closest = Mathf.Min(closest, Vector3.Distance(life.transform.position, mech.transform.position));
            yield return 0.05f;
        }
        Check(forced && closest < before - 6f, $"The scrap magnet drags a player who stands still in ({before:0} m -> {closest:0} m).");

        // ---------- Phase 1: each attack, aimed at a player standing still ----------
        // (The player can only be hurt while an attack is being measured, so the robots can't end the test early.)
        foreach (string attack in new[] { "Rocket barrage", "Chest laser", "Thruster charge" })
            yield return Attack(mech, life, attack, view);
        Check(UnityEngine.Object.FindObjectsByType<SignalLost.Enemies.Desert.FireZone>().Length >= 6,
            $"Fire stays on the field ({UnityEngine.Object.FindObjectsByType<SignalLost.Enemies.Desert.FireZone>().Length} patches burning).");

        // ---------- The new mech (12-05): model, pacing, hitboxes ----------
        Bounds body = RenderBounds(mech.Rig.Hips.parent);
        Check(body.size.y > 18f && body.size.y < 23f, $"The Blender mech stands {body.size.y:0.0} m tall (the old one was 15.5 m).");
        Check(mech.Rig.Pilot != null && mech.Rig.Pilot.GetComponentInChildren<Renderer>() != null && mech.Rig.Pilot.position.y > 16f, "Cavendish stands in the canopy in the mech's head.");
        float[] tempos = Private<float[]>(mech, "tempo");
        Check(Private<float>(mech, "windupScale") >= 1.7f && Private<float>(mech, "cooldownScale") >= 1.7f && Private<float>(mech, "attackGap") <= 3.01f && tempos[2] <= 1.25f,
            $"Harder-but-fair pacing (12-06: breather 3 s): wind-ups x{Private<float>(mech, "windupScale")}, cooldowns x{Private<float>(mech, "cooldownScale")}, a {Private<float>(mech, "attackGap")} s breather, tempo {string.Join("/", tempos)}.");
        Check(MiningLaser.MaxShotRange >= 500f, $"Laser bolts fly until they hit something (safety cap {MiningLaser.MaxShotRange:0} m).");
        Physics.SyncTransforms();
        var parts = new (string name, Transform on, Vector3 at)[]
        {
            ("head", mech.Rig.Cockpit, new Vector3(0f, 1.3f, 0f)), ("left forearm", mech.Rig.ElbowL, new Vector3(0f, -2f, 0f)),
            ("right forearm", mech.Rig.ElbowR, new Vector3(0f, -2f, 0f)), ("left pauldron", mech.Rig.ShoulderL, new Vector3(-1.4f, 1.2f, 0f)),
            ("right shoulder pod", mech.Rig.PodR, Vector3.zero), ("left thigh", mech.Rig.LegL, new Vector3(0f, -2f, 0f)),
            ("right shin", mech.Rig.KneeR, new Vector3(0f, -2f, 0f)), ("reactor", mech.Rig.Reactor, Vector3.zero), ("left foot", mech.Rig.FootL, new Vector3(0f, -0.8f, 1.5f)),
        };
        var missed = new List<string>();
        Vector3 shooter = mech.transform.position + mech.transform.forward * 30f + Vector3.up * 9f;
        foreach (var part in parts)
        {
            Vector3 aim = part.on.TransformPoint(part.at);
            RaycastHit[] rays = Physics.RaycastAll(shooter, (aim - shooter).normalized, 80f, ~0, QueryTriggerInteraction.Ignore);
            Array.Sort(rays, (a, b) => a.distance.CompareTo(b.distance));
            RaycastHit nearest = rays.FirstOrDefault(r => !(r.collider is CharacterController));
            if (nearest.collider == null || !nearest.collider.transform.IsChildOf(mech.transform) || nearest.collider.GetComponentInParent<Health>() == null) missed.Add(part.name + (nearest.collider != null ? " (hit " + nearest.collider.name + ")" : ""));
        }
        Check(missed.Count == 0, missed.Count == 0 ? $"Shots at the head, arms, pauldrons, pods, thighs, shins, feet and reactor all hit the mech ({parts.Length} parts)." : "Shots that miss the mech's hitboxes: " + string.Join(", ", missed));

        // ---------- The boss combo (12-06: grip, 12 m, Knuckles III, a share of health, third person) ----------
        yield return WaitFor(() => string.IsNullOrEmpty(mech.AttackName), 15f, "The mech finishes its attack.");
        var combo = life.GetComponent<SignalLost.Melee.BossCombo>();
        var comboView = life.GetComponent<SignalLost.Melee.BossComboView>();
        var rageMeter = life.GetComponent<SignalLost.Melee.RageMeter>();
        var knuckles = life.GetComponent<SignalLost.Melee.PlayerFists>();
        Camera firstPersonCam = Camera.main;
        void Aim()
        {
            Vector3 lookAt = mech.ClimbCentre - view.transform.position;
            life.transform.rotation = Quaternion.LookRotation(new Vector3(lookAt.x, 0f, lookAt.z));
            for (Transform t = view.transform; t != null && t != life.transform; t = t.parent) t.localRotation = Quaternion.identity;
            view.transform.rotation = Quaternion.LookRotation(mech.ClimbCentre - view.transform.position);
            Physics.SyncTransforms();
        }
        life.GetComponent<PlayerGear>().SetFistsOut(true);
        rageMeter.ResetStacks();
        rageMeter.Add(7);
        Teleport(life, mech.transform.position + mech.transform.forward * 10f);
        yield return 0.3f;
        Check(!combo.Ready, $"At 7 of 10 rage there's no boss combo yet (it takes {combo.RageNeeded}).");
        rageMeter.Add(3);
        knuckles.KnuckleTier = 2;
        Check(!combo.Ready, "Knuckles II isn't enough: the boss combo unlocks at Knuckles III.");
        knuckles.KnuckleTier = 3;
        Check(combo.Ready && combo.TierNeeded == 3, $"With Knuckles III and {rageMeter.Stacks} rage, a boss combo is ready.");
        Teleport(life, mech.transform.position + mech.transform.forward * 40f);
        yield return 0.2f;
        Aim();
        Check(!combo.InRange(mech) && !combo.TryStart(), $"From 40 m away the pull doesn't reach (range {combo.StartRange:0} m from its body).");
        Teleport(life, mech.transform.position + mech.transform.forward * 10f);
        yield return 0.2f;
        Aim();
        Check(combo.InRange(mech), "From 10 m it's in range.");
        // (12-06) In range and in the crosshair, the boss is selected: outlined in blue, sparks flying, knuckles crackling.
        yield return 0.15f;
        Aim();
        yield return 0.15f;
        Check(combo.Selected == (SignalLost.Melee.IBossClimb)mech && combo.TargetFx != null && combo.TargetFx.Showing && knuckles.KnucklesSparking,
            $"Aimed at from 10 m, the mech is selected for the combo: outlined in blue ({combo.TargetFx?.Area.size}) with the knuckles sparking.");
        yield return CaptureFrom("Combo_Selected", mech.transform.position + mech.transform.forward * 26f + mech.transform.right * 10f + Vector3.up * 9f, mech.ClimbCentre - Vector3.up * 3f);
        Vector3 aside = Quaternion.Euler(0f, 70f, 0f) * (mech.ClimbCentre - view.transform.position);
        view.transform.rotation = Quaternion.LookRotation(aside);
        life.transform.rotation = Quaternion.LookRotation(new Vector3(aside.x, 0f, aside.z));
        for (Transform t = view.transform.parent; t != null && t != life.transform; t = t.parent) t.localRotation = Quaternion.identity;
        yield return 0.15f;
        Check(combo.Selected == null && !knuckles.KnucklesSparking, "Looking well away from it, nothing is selected and the knuckles calm down.");
        Aim();
        yield return 0.15f;

        // Letting go of the grip (right click) drops the player, rage kept.
        life.Health.Invulnerable = false; // as in play
        combo.AssumeGrip = true; // right click held (batch mode has no mouse)
        Check(combo.TryStart(), "Aiming the magnet pull (right click) at the mech starts the combo.");
        yield return WaitFor(() => combo.Current == SignalLost.Melee.BossCombo.Step.Climbing, 3f, "The pull carries the player onto the mech.");
        Check(comboView.Showing && Camera.main == comboView.Drone && comboView.Figure != null && comboView.Figure.GetComponentsInChildren<Renderer>().Length > 20,
            "On the boss the view goes third person: a drone camera and the mechanic's body.");
        Check(!firstPersonCam.enabled && life.GetComponentsInChildren<Renderer>().All(r => !r.enabled), "The first-person camera and hands are hidden meanwhile.");
        for (int i = 0; i < 2; i++) { combo.Drive(true, false, true); yield return 0.3f; }
        int rageKept = rageMeter.Stacks;
        combo.AssumeGrip = false;
        combo.Drive(false, false, false);
        Check(combo.Current == SignalLost.Melee.BossCombo.Step.Falling && !combo.LastFinished, "Letting go of right click mid-climb drops the player off.");
        yield return WaitFor(() => combo.Current == SignalLost.Melee.BossCombo.Step.None && life.GetComponent<CharacterController>().isGrounded, 8f, "They land.");
        Check(rageMeter.Stacks >= rageKept - 1 && !comboView.Showing && Camera.main == firstPersonCam && firstPersonCam.enabled,
            $"Rage is kept ({rageMeter.Stacks}) and the view is back in first person.");
        yield return WaitFor(() => mech.Current == CavendishMech.State.Fighting && string.IsNullOrEmpty(mech.AttackName), 10f, "The mech is ready again.");

        // The full combo.
        rageMeter.Add(10);
        Teleport(life, mech.transform.position + mech.transform.forward * 10f);
        yield return 0.2f;
        Aim();
        float mechBefore = mech.Health.Current, groundY = life.transform.position.y;
        combo.AssumeGrip = true;
        Check(combo.TryStart(), "A second pull starts a new combo.");
        float budget = combo.Budget, expected = Mathf.Min(0.08f * mech.Health.Max, mechBefore - 0.66f * mech.Health.Max);
        Check(Mathf.Abs(budget - expected) < 0.5f, $"The combo will deal 8% of the mech's health, capped at the phase: {budget:0} ({expected:0} expected, of {mech.Health.Max:0}).");
        yield return WaitFor(() => combo.Current == SignalLost.Melee.BossCombo.Step.Climbing, 3f, "Onto the mech.");
        float startY = life.transform.position.y;
        Vector3 Side() { Vector3 d = life.transform.position - mech.ClimbCentre; d.y = 0f; return d; }
        Vector3 side0 = Side(), side2 = side0;
        Check(mech.Climbed && string.IsNullOrEmpty(mech.AttackName), "The mech stops attacking and struggles while the player is on it.");
        float safeHp = life.Health.Current;
        life.Health.TakeDamage(25f, mech.gameObject);
        Check(Mathf.Approximately(life.Health.Current, safeHp), "The player can't be hurt while climbing.");
        float halfwayY = startY;
        for (int i = 0; i < 60 && combo.Current == SignalLost.Melee.BossCombo.Step.Climbing; i++)
        {
            combo.Drive(true, false, true);
            yield return 0.3f;
            if (combo.Punches == 2 && side2 == side0) { yield return 0.2f; side2 = Side(); }
            if (combo.Punches == 5) halfwayY = life.transform.position.y;
            if (combo.Punches == 4 && i < 8) yield return CaptureDrone("Combo_ThirdPerson", comboView);
        }
        yield return 0.8f;
        float topY = life.transform.position.y;
        Check(combo.Current == SignalLost.Melee.BossCombo.Step.SlamReady && combo.Punches == combo.PunchesNeeded,
            $"Ten punches with the grip held climb to the top ({combo.Punches} / {combo.PunchesNeeded}, {combo.Current}).");
        Check(topY > halfwayY + 3f && halfwayY > startY + 3f, $"Each punch climbs higher: {startY - groundY:0.0} m, {halfwayY - groundY:0.0} m at 5, {topY - groundY:0.0} m at 10.");
        // (Over 100: the hop is eased per frame, so a slow batch run lands a little short of the ~160 seen in play.)
        Check(Vector3.Angle(side0, side2) > 100f, $"The punches hop the player round the mech ({Vector3.Angle(side0, side2):0} degrees round after two).");
        yield return CaptureDrone("Combo_Top", comboView);
        // (No horde robots under the drop: a kill there would give rage and spoil the "landing gives none" check.)
        foreach (FinaleEncounter.Add add in FinaleEncounter.Adds.ToArray()) if (add.Go != null) UnityEngine.Object.Destroy(add.Go);
        combo.Drive(false, true, true);
        Check(combo.SlamCharge > 0f, "Holding left and right click together charges the slam.");
        typeof(SignalLost.Melee.BossCombo).GetMethod("Slam", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).Invoke(combo, null);
        // Both buttons still held as the player drops off: the fists start their own slam dive mid-fall. That used to
        // save "immune" (the combo's) and put it back after the combo cleared it, leaving the player immune (12-06 bug).
        var fistsAfter = life.GetComponent<SignalLost.Melee.PlayerFists>();
        if (fistsAfter != null && fistsAfter.enabled)
            typeof(SignalLost.Melee.PlayerFists).GetMethod("StartSlam", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).Invoke(fistsAfter, null);
        Check(!combo.Holding && combo.LastFinished && rageMeter.Stacks == 0, $"The slam ends the combo and spends the rage ({rageMeter.Stacks} left).");
        combo.AssumeGrip = false;
        float dealt = mechBefore - mech.Health.Current;
        Check(Mathf.Abs(combo.LastDamage - budget) < 1f && mech.HealthFraction >= 0.66f - 0.001f,
            $"The combo did {combo.LastDamage:0} ({combo.LastDamage / mech.Health.Max:P1} of the mech; {dealt:0} with the fires and adds meanwhile), no knuckle or rage bonus, and not past the shield.");
        Check(mech.Current == CavendishMech.State.Staggered && !mech.Climbed, "The slam staggers the mech.");
        yield return WaitFor(() => combo.Current == SignalLost.Melee.BossCombo.Step.None && life.GetComponent<CharacterController>().isGrounded, 8f, "The player falls off and lands.");
        yield return 1f; // the fists' slam ends too
        Check(!life.Health.Invulnerable && rageMeter.Stacks == 0, $"Once down, the player can be hurt again, and the landing gave no rage ({rageMeter.Stacks}).");
        Health victim = FinaleEncounter.Adds.Select(a => a.Health).FirstOrDefault(h => h != null && !h.IsDead);
        if (victim != null)
        {
            using (SignalLost.Melee.RageMeter.NoGain()) victim.TakeDamage(victim.Max * 10f, life.gameObject);
            Check(rageMeter.Stacks == 0, "Kills inside the landing's no-rage scope give no rage.");
        }
        yield return WaitFor(() => mech.Current == CavendishMech.State.Fighting, 6f, "The mech recovers and fights on.");
        life.Health.Invulnerable = true;
        life.GetComponent<PlayerGear>().SetFistsOut(false);

        // ---------- The horde ----------
        yield return WaitFor(() => FinaleEncounter.Adds.Count >= 2, 16f, "Robot creatures keep spawning during the fight.");
        var pick = typeof(FinaleEncounter).GetMethod("PickAdd", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        var capField = typeof(FinaleEncounter).GetField("maxTicks", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        int CountTicks(int picks)
        {
            int n = 0;
            for (int i = 0; i < picks; i++) if (((GameObject)pick.Invoke(encounter, null)).GetComponentInChildren<SignalLost.Enemies.Desert.SparkTick>(true) != null) n++;
            return n;
        }
        int cap = (int)capField.GetValue(encounter), live = FinaleEncounter.LiveTicks();
        capField.SetValue(encounter, live);
        int atCap = CountTicks(200);
        capField.SetValue(encounter, 1000);
        int ticks = CountTicks(1200);
        capField.SetValue(encounter, cap);
        Check(cap == 2 && atCap == 0 && ticks > 40 && ticks < 170,
            $"Spark Ticks are rare: {ticks} of 1200 picks ({ticks / 1200f:P0}, aiming for 1 in 12), and none once {cap} are alive ({live} now, {atCap} picked at the cap).");
        Check(FinaleEncounter.Adds.All(a => a.Go.GetComponent<Robotify>() != null), "They are Cavendish's robot versions.");
        // (12-06) Nothing in the final fight drops scrap: only the shield tasks' motes.
        int scrapBefore = UnityEngine.Object.FindObjectsByType<SignalLost.Inventory.ScrapPickup>().Length;
        FinaleEncounter.Add scrapVictim = FinaleEncounter.Adds.FirstOrDefault(a => a.Health != null && a.Go.GetComponent<SignalLost.Inventory.ScrapDropper>() != null);
        if (scrapVictim.Health != null) scrapVictim.Health.TakeDamage(scrapVictim.Health.Max * 10f, life.gameObject);
        yield return 0.5f;
        int scrapAfter = UnityEngine.Object.FindObjectsByType<SignalLost.Inventory.ScrapPickup>().Length;
        Check(SignalLost.Inventory.ScrapPickup.Blocked && SignalLost.Inventory.ScrapPickup.Spawn(SignalLost.Inventory.ScrapType.ScrapMetal, life.transform.position, Vector3.up) == null && scrapAfter == scrapBefore,
            $"Enemies in the final fight drop no scrap ({(scrapVictim.Health != null ? scrapVictim.Go.name : "no scrap dropper in the horde")}: {scrapBefore} -> {scrapAfter} chunks on the ground).");
        int earlyCap = encounter.HordeCap;
        yield return CaptureFrom("Horde", life.transform.position + Vector3.up * 6f - life.transform.forward * 6f, FinaleEncounter.Adds[0].Go.transform.position);

        // ---------- First repair: Witch-Bot alone (12-07), and the motes ----------
        SignalLost.UI.MechanicBriefing.Suppressed = false;
        SignalLost.UI.MechanicBriefing.ForgetSeen();
        life.Health.Invulnerable = false;
        mech.Health.TakeDamage(mech.Health.Max, life.gameObject);
        // The instructions (12-06): the robots, then the motes; slowed world, immune player, paused clock, 12 s lock.
        Check(SignalLost.UI.MechanicBriefing.Showing && Mathf.Abs(Time.timeScale - SignalLost.UI.MechanicBriefing.SlowScale) < 0.001f && life.Health.Invulnerable,
            $"The shield's instructions open in the middle of the screen: the game at {Time.timeScale:P0} speed and the player immune.");
        var briefingView = UnityEngine.Object.FindFirstObjectByType<SignalLost.Player.BriefingCamera>();
        Check(briefingView != null && !briefingView.transform.IsChildOf(life.transform) && briefingView.GetComponent<Camera>().depth > (Camera.main != null ? Camera.main.depth : 0f),
            "Behind it, a wide view on a camera of its own, not attached to the player, drawn over the player's camera (12-06: no combo camera glitches).");
        float clockAtOpen = encounter.WipeLeft;
        yield return CaptureUi("Briefing_Robots", view);
        yield return 2f;
        Check(Mathf.Abs(encounter.WipeLeft - clockAtOpen) < 0.05f, $"The overload clock is paused meanwhile ({clockAtOpen:0.0} s -> {encounter.WipeLeft:0.0} s).");
        Check(!SignalLost.UI.MechanicBriefing.TryClose() && SignalLost.UI.MechanicBriefing.LockLeft > 8f, $"It can't be closed before 12 s ({SignalLost.UI.MechanicBriefing.LockLeft:0.0} s left).");
        yield return SignalLost.UI.MechanicBriefing.LockLeft + 0.3f;
        Check(SignalLost.UI.MechanicBriefing.Showing, "It doesn't close by itself after 12 s.");
        Check(SignalLost.UI.MechanicBriefing.TryClose() && SignalLost.UI.MechanicBriefing.Showing, "After 12 s, E moves on to the next one (the motes).");
        yield return CaptureUi("Briefing_Motes", view);
        Check(!SignalLost.UI.MechanicBriefing.TryClose(), "The next one is locked for its own 12 s.");
        yield return SignalLost.UI.MechanicBriefing.LockLeft + 0.3f;
        Check(SignalLost.UI.MechanicBriefing.TryClose() && !SignalLost.UI.MechanicBriefing.Showing && Mathf.Approximately(Time.timeScale, 1f) && !life.Health.Invulnerable,
            "Closed with E: full speed again and the player can be hurt.");
        yield return 0.1f;
        Check(UnityEngine.Object.FindFirstObjectByType<SignalLost.Player.BriefingCamera>() == null && !SignalLost.Player.PlayerBody.ThirdPerson,
            "Its camera is gone and the player's own view is back (first person).");
        SignalLost.UI.MechanicBriefing.Suppressed = true;
        life.Health.Invulnerable = true;
        Check(mech.Shielded && Mathf.Abs(mech.HealthFraction - 0.66f) < 0.005f && mech.Health.Invulnerable, "At 66% the shield goes up and the mech is immune.");
        Check(encounter.Motes != null && encounter.Beam == null && Mathf.Abs(encounter.WipeLeft - encounter.WipeSeconds) < 1f && encounter.WipeSeconds >= 140f,
            $"The first shield's task is the motes, with {encounter.WipeLeft:0} s before the reactor overloads.");
        Check(encounter.HordeCap > earlyCap, $"The horde keeps coming, faster while it repairs (cap {earlyCap} -> {encounter.HordeCap}).");
        Vector3 kneelAt = mech.transform.position;
        yield return 3f;
        Check(Vector3.Distance(mech.transform.position, kneelAt) < 0.5f && (mech.AttackName == "" || mech.AttackName == "Rocket volley"),
            $"It kneels in place to repair, only sending the odd light rocket volley (moved {Vector3.Distance(mech.transform.position, kneelAt):0.00} m, attack '{mech.AttackName}').");
        string[] first = encounter.Robots.Select(r => r.Name).ToArray();
        Check(first.SequenceEqual(new[] { "Witch-Bot" }) && encounter.Robots.All(r => r.Alive && r.Go.GetComponent<Robotify>() != null),
            "Witch-Bot alone comes in (no Burn-Bot), in a robot skin: " + string.Join(", ", first) + ".");
        Check(encounter.Robots.All(r => r.MiniBoss == null || !BarShown(r.MiniBoss)), "Their own boss bars stay hidden (the finale HUD lists them).");
        {
            Transform shieldPanel = UnityEngine.Object.FindObjectsByType<RectTransform>(FindObjectsInactive.Exclude).FirstOrDefault(t => t.name == "Shield Panel");
            Check(shieldPanel != null && shieldPanel.GetComponentsInChildren<TMPro.TextMeshProUGUI>().Any(t => t.text.Contains("Bank light motes")),
                "The shield's checklist (overload clock, robots, motes) shows in the panel at the right.");
            yield return CaptureUi("ShieldPanel", view);
        }
        life.Health.Invulnerable = false;
        float hp = life.Health.Current;
        life.Health.TakeDamage(20f, encounter.Robots[0].Go);
        Check(Mathf.Abs(hp - life.Health.Current - 14f) < 0.01f, $"The robots hit the player at 70% (a 20 hit took {hp - life.Health.Current:0.#}).");
        hp = life.Health.Current;
        life.Health.TakeDamage(20f, mech.gameObject);
        Check(Mathf.Abs(hp - life.Health.Current - 17f) < 0.01f, $"The mech hits the player 15% softer (12-06, was 30%: a 20 hit took {hp - life.Health.Current:0.#}).");
        life.Health.Invulnerable = true;
        life.Health.Restore();
        yield return 4f;
        foreach (FinaleRobots.Robot robot in encounter.Robots)
            yield return CaptureFrom("Robot_" + robot.Name, robot.Go.transform.position + robot.Go.transform.forward * 9f + Vector3.up * 4f, robot.Go.transform.position + Vector3.up * 1.5f);
        Check(encounter.Robots.Any(r => r.Alive), "They fight on.");
        yield return CaptureFrom("Repairing", mech.transform.position + mech.transform.forward * 16f + Vector3.up * 5f, mech.transform.position + Vector3.up * 5f);

        // ---------- The whole crew ----------
        Check(encounter.Crew.Ready && encounter.Crew.Call() && AllyCrab.Live.Count == 11, $"G calls in Eugene and all ten cousins ({AllyCrab.Live.Count}).");
        yield return 2.5f;
        yield return Capture("Crew", view);

        // The motes: Charged robots drop them, the player picks them up, they fade, and they're dunked at the bank.
        MoteTask motes = encounter.Motes;
        yield return WaitFor(() => Carriers(TaskCarrier.Kind.Charged).Any(), 8f, "Charged (gold) robots join the horde.");
        Health charged = Carriers(TaskCarrier.Kind.Charged).First();
        Vector3 chargedAt = charged.transform.position;
        charged.TakeDamage(charged.Max * 10f, life.gameObject);
        yield return 0.2f;
        Check(motes.OnGround + motes.Carried >= MoteTask.PerKill, $"A Charged robot drops {MoteTask.PerKill} motes ({motes.OnGround} on the ground, {motes.Carried} already picked up).");
        yield return CaptureFrom("Motes_Dropped", chargedAt + Vector3.up * 4f + (life.transform.position - chargedAt).normalized * 5f, chargedAt);
        Teleport(life, chargedAt);
        yield return 0.4f;
        Check(motes.Carried >= MoteTask.PerKill - 1, $"Walking over them picks them up ({motes.Carried} carried).");
        int carried = motes.Carried;
        typeof(MoteTask).GetField("decayAt", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).SetValue(motes, Time.time);
        yield return 0.1f;
        Check(motes.Carried == carried - 1, $"Carried motes fade one at a time ({carried} -> {motes.Carried}).");
        carried = motes.Carried;
        PlaceAt(life, motes.BankPosition); // straight onto the bank (a drop from above can land on the kneeling mech)
        yield return WaitFor(() => motes.Banked == carried && motes.Carried == 0, 2f, "(dunking)");
        Check(motes.Banked == carried && motes.Carried == 0, $"Stepping onto the bank at the mech's feet dunks them ({motes.Banked} / {MoteTask.Needed}).");
        yield return CaptureFrom("Motes_Bank", motes.BankPosition + (encounter.transform.position - motes.BankPosition).normalized * 9f + Vector3.up * 5f, motes.BankPosition + Vector3.up * 0.5f);
        Teleport(life, motes.BankPosition + (encounter.transform.position - motes.BankPosition).normalized * 8f);
        yield return 0.2f;
        for (int tries = 0; tries < 8 && !motes.Done; tries++)
        {
            Teleport(life, motes.BankPosition + (encounter.transform.position - motes.BankPosition).normalized * 8f);
            yield return 0.2f;
            motes.Drop(life.transform.position, MoteTask.Needed - motes.Banked);
            yield return 0.4f;
            PlaceAt(life, motes.BankPosition); // straight onto the bank (a drop from above can land on the kneeling mech)
            yield return 0.3f;
        }
        Check(motes.Done, $"Fifteen dunked: the task is done ({motes.Banked}).");
        yield return 0.5f;
        Check(mech.Shielded && mech.Phase == 1, "The motes aren't enough while a robot still stands.");
        // Smash one robot with the knuckles (the end-game loadout has Knuckles III), then beat any left the plain way.
        FinaleRobots.Robot finished = encounter.Robots.FirstOrDefault(r => r.Alive && r.Name == "Witch-Bot") ?? encounter.Robots.First(r => r.Alive);
        var fists = life.GetComponent<SignalLost.Melee.PlayerFists>();
        life.GetComponent<PlayerGear>().SetFistsOut(true);
        finished.Health.TakeDamage(finished.Health.Current - finished.Health.Max * 0.2f);
        // (Up to three tries: in a slow batch run the robot can wander off between the step and the smash.)
        float robotHp = finished.Health.Current;
        bool smashed = false;
        for (int attempt = 0; attempt < 3 && finished.Alive && finished.Health.Current >= robotHp; attempt++)
        {
            Vector3 robotAt = finished.Go.transform.position;
            Teleport(life, robotAt + (life.transform.position - robotAt).normalized * 2.5f);
            Vector3 toRobot = robotAt - life.transform.position;
            toRobot.y = 0f;
            life.transform.rotation = Quaternion.LookRotation(toRobot);
            for (Transform t = view.transform; t != null && t != life.transform; t = t.parent) t.localRotation = Quaternion.identity;
            yield return 0.3f;
            robotHp = finished.Health.Current;
            smashed |= fists.TrySmash();
            for (float t = 0f; t < 1.5f && finished.Alive && finished.Health.Current >= robotHp; t += 0.1f) yield return 0.1f;
        }
        Check(smashed, "Left and right click together: a ground smash.");
        yield return WaitFor(() => !finished.Alive || finished.Health.Current < robotHp, 3f, $"The smash hits {finished.Name}.");
        life.GetComponent<PlayerGear>().SetFistsOut(false);
        foreach (FinaleRobots.Robot robot in encounter.Robots) if (robot.Alive) robot.Health.TakeDamage(robot.Health.Max * 10f, life.gameObject);
        for (float t = 0f; t < 10f && !(mech.Phase == 2 && mech.Current == CavendishMech.State.Fighting); t += 0.1f) yield return 0.1f;
        Check(mech.Phase == 2 && mech.Current == CavendishMech.State.Fighting,
            $"With Witch-Bot beaten and the motes dunked, phase 2 starts (phase {mech.Phase}, {mech.Current}, shielded {mech.Shielded}, robots left {encounter.RobotsLeft}, task left {encounter.Motes != null}).");

        // ---------- Phase 2 attacks ----------
        yield return Attack(mech, life, "Coolant tidal wave", view);
        // ---------- A death retries the phase ----------
        life.Health.Invulnerable = false;
        life.Health.TakeDamage(9999f, null);
        yield return WaitFor(() => !life.IsRespawning && mech.Current == CavendishMech.State.Staggered, 12f, "The player respawns at the arena edge.");
        Check(mech.Phase == 2 && Mathf.Abs(mech.HealthFraction - 0.66f) < 0.005f && encounter.Robots.Count == 0 && FinaleEncounter.Adds.Count == 0 && AllyCrab.Live.Count == 0,
            "Dying restarts phase 2: the robots, the horde and the crew are cleared.");
        yield return WaitFor(() => mech.Current == CavendishMech.State.Fighting, 6f, "The fight resumes.");
        life.Health.Invulnerable = true;

        // ---------- The car: it hurts, it never stuns ----------
        before = mech.Health.Current;
        CarBlast.Explode(mech.transform.position + mech.transform.forward * 3f + Vector3.up, 6f, 80f, 3f, life.gameObject, mech.Health);
        Check(mech.Health.Current < before && mech.Current == CavendishMech.State.Fighting, $"A car ram hurts the mech ({before - mech.Health.Current:0}) and doesn't stun it.");

        // ---------- Second repair: Mecha-Worm and Mecha-Buzzard ----------
        mech.Health.TakeDamage(mech.Health.Max, life.gameObject);
        Check(mech.Shielded && Mathf.Abs(mech.HealthFraction - 0.33f) < 0.005f, "At 33% the shield goes up again.");
        // The overload: out of time, the reactor wipes the player and the phase restarts.
        life.Health.Invulnerable = false;
        typeof(FinaleEncounter).GetField("wipeAt", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).SetValue(encounter, Time.time);
        yield return 0.3f;
        Check(life.Health.IsDead || life.IsRespawning, "When the overload timer runs out, the reactor wipes the player.");
        yield return WaitFor(() => !life.IsRespawning && mech.Current == CavendishMech.State.Staggered, 12f, "The player respawns.");
        Check(mech.Phase == 2 && !mech.Shielded && Mathf.Abs(mech.HealthFraction - 0.66f) < 0.005f && encounter.Beam == null && encounter.WipeLeft < 0f,
            "The wipe restarts phase 2 (shield and task cleared).");
        yield return WaitFor(() => mech.Current == CavendishMech.State.Fighting, 6f, "The fight resumes.");
        life.Health.Invulnerable = true;
        mech.Health.TakeDamage(mech.Health.Max, life.gameObject);
        Check(mech.Shielded && Mathf.Abs(mech.HealthFraction - 0.33f) < 0.005f && encounter.Beam != null, "Back to 33%: the shield and the beam task again.");
        yield return 4f;
        string[] second = encounter.Robots.Skip(Mathf.Max(0, encounter.Robots.Count - 2)).Select(r => r.Name).ToArray();
        Check(second.SequenceEqual(new[] { "Mecha-Worm", "Mecha-Buzzard" }), "Mecha-Worm and Mecha-Buzzard come in: " + string.Join(", ", second) + ".");
        yield return 5f;
        Check(encounter.Robots.All(r => r.Go != null), "Both are still in the fight a few seconds later.");
        foreach (FinaleRobots.Robot robot in encounter.Robots.Where(r => r.Go != null))
        {
            Vector3 at = robot.Go.transform.position;
            yield return CaptureFrom("Robot_" + robot.Name, at + (life.transform.position - at).normalized * 10f + Vector3.up * 5f, at + Vector3.up * 1.5f);
        }
        // ---------- The Sand Worm's grab (12-06), on the Mecha-Worm (the same Coreworm as the desert's) ----------
        var wormGo = encounter.Robots.FirstOrDefault(r => r.Name == "Mecha-Worm" && r.Go != null).Go;
        var worm = wormGo != null ? wormGo.GetComponent<SignalLost.Enemies.Desert.Coreworm>() : null;
        var grabAnim = SignalLost.Enemies.Desert.WormGrabAnimation.Shared;
        Check(worm != null && grabAnim.Loaded && grabAnim.Length("Bite") > 0.5f && grabAnim.Length("Spit") > 0.5f,
            $"The grab's Blender clips load ({string.Join(", ", grabAnim.ClipNames)}; Bite {grabAnim.Length("Bite"):0.00} s).");
        var bitePose = grabAnim.Sample("Bite", 7f / 24f);
        Check(bitePose.Lift > 2f && bitePose.Jaw > 60f && bitePose.Pitch > 20f, $"Mid-bite the clip rears the head {bitePose.Lift:0.0} m up, tipped back {bitePose.Pitch:0} degrees, jaws {bitePose.Jaw:0} degrees wide.");
        foreach (FinaleEncounter.Add add in FinaleEncounter.Adds.ToArray()) if (add.Go != null) UnityEngine.Object.Destroy(add.Go);
        foreach (FinaleRobots.Robot robot in encounter.Robots.Where(r => r.Go != null && r.Name != "Mecha-Worm")) robot.Go.SetActive(false); // the Buzzard sits this one out
        Teleport(life, encounter.transform.position + (encounter.transform.position - mech.transform.position).normalized * 10f);
        life.Health.Invulnerable = false;
        life.Health.Restore();
        var droneView = life.GetComponent<DroneCam>() ?? DroneCam.For(life);
        Check(worm.ForceGrab(), "The worm goes for a grab...");
        yield return WaitFor(() => worm.Grabbing, 12f, "...races under the sand and snaps up a player who stands still.");
        float grabbedAt = Time.time;
        yield return 0.6f;
        float sandY = (float)typeof(SignalLost.Enemies.Desert.Coreworm).GetProperty("GroundY", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).GetValue(worm);
        Check(droneView.Showing && droneView.Camera != null && droneView.Camera.transform.position.y > sandY + 1f && droneView.Figure != null && !droneView.Figure.gameObject.activeSelf,
            $"Swallowed: the camera goes to the drone view, above the sand ({droneView.Camera?.transform.position.y - sandY:0.0} m up), with no mechanic in shot.");
        Check(SignalLost.Enemies.Desert.WormGrabHud.Showing, "The punch-out prompt is up.");
        yield return WaitFor(() => life.transform.position.y < sandY, 5f, "It snaps shut and dives: the player is dragged under the sand.");
        grabbedAt = Time.time; // the chewing (and its damage) starts once they're under
        yield return 2f;
        yield return CaptureUi("WormGrab_Drag", droneView.Camera);
        float inside = Time.time - grabbedAt;
        Check(worm.GrabDamageShare > 0.006f * inside && worm.GrabDamageShare < 0.012f * inside + 0.012f,
            $"Inside, it takes about 1% of the player's health a second ({worm.GrabDamageShare:P1} in {inside:0.0} s).");
        for (int i = 0; i < SignalLost.Enemies.Desert.Coreworm.GrabPunchesNeeded && worm.Grabbing; i++) { worm.Punch(); yield return 0.03f; }
        Check(worm.GrabPunches >= SignalLost.Enemies.Desert.Coreworm.GrabPunchesNeeded, $"Thirty punches from inside ({worm.GrabPunches}).");
        yield return WaitFor(() => !worm.Grabbing, 6f, "It surfaces and spits the player out.");
        Check(worm.LastGrabEscaped && worm.GrabDamageShare <= SignalLost.Enemies.Desert.Coreworm.GrabMaxDamageShare + 0.0001f && life.transform.position.y > sandY - 0.5f && !life.Health.IsDead,
            $"Punched out: thrown clear above the sand, having lost {worm.GrabDamageShare:P1} (never more than 10%).");
        yield return 0.4f;
        yield return CaptureFrom("WormGrab_Spit", worm.Head.position + Vector3.up * 4f - worm.Head.forward * 14f, worm.Head.position);
        yield return WaitFor(() => !droneView.Showing, 8f, "Feet on the ground: back to first person.");
        Check(life.GetComponent<CharacterController>().enabled && !life.GetComponent<FirstPersonController>().Held, "The player can move again.");
        // The knuckles' combo stun-locks it above the sand.
        var wormClimb = worm.GetComponent<SignalLost.Melee.BossClimbTarget>();
        yield return WaitFor(() => wormClimb.CanBeClimbed, 20f, "It comes up out of the sand again (only then can the combo start on it).");
        rageMeter.Add(10);
        knuckles.KnuckleTier = 3;
        combo.AssumeGrip = true;
        life.GetComponent<PlayerGear>().SetFistsOut(true);
        Teleport(life, new Vector3(worm.Head.position.x, sandY + 1f, worm.Head.position.z) - Vector3.ProjectOnPlane(worm.Head.forward, Vector3.up).normalized * 4f);
        yield return 0.2f;
        Check(combo.Begin(wormClimb), "A boss combo starts on the Mecha-Worm while its head is up.");
        string comboWhy = "";
        for (int i = 0; i < 6; i++) { comboWhy += $"{combo.Current}/{wormClimb.CanBeClimbed}/{life.GetComponent<SignalLost.Melee.PlayerFists>().isActiveAndEnabled} "; yield return 0.05f; }
        Check(worm.ComboLocked, "It's stun-locked at once.");
        float lowest = float.MaxValue;
        var lockTrace = new System.Text.StringBuilder();
        for (float t = 0f; t < 3f; t += 0.1f)
        {
            lowest = Mathf.Min(lowest, worm.Head.position.y);
            lockTrace.Append($"{combo.Current}/{worm.ComboLocked}/{worm.AttackName}/{worm.Head.position.y - sandY:0.0} ");
            if (combo.Current == SignalLost.Melee.BossCombo.Step.Climbing) combo.Drive(true, false, true);
            yield return 0.1f;
        }
        Check(lowest > sandY + 0.5f, $"Held in the combo, it never dives: its head stays {lowest - sandY:0.0} m or more above the sand." + (lowest > sandY + 0.5f ? "" : " Start: " + comboWhy + " Trace: " + lockTrace));
        combo.AssumeGrip = false;
        yield return WaitFor(() => combo.Current == SignalLost.Melee.BossCombo.Step.None, 8f, "Let go: the player drops off.");
        yield return WaitFor(() => !worm.ComboLocked, 6f, "A moment later it's free to dive again.");
        foreach (FinaleRobots.Robot robot in encounter.Robots.Where(r => r.Go != null && !r.Go.activeSelf)) robot.Go.SetActive(true);
        life.Health.Invulnerable = true;

        // The light beam: a Prism-Bot makes a Lightbearer, who turns the three mirrors to carry the beam into the shield.
        BeamTask beam = encounter.Beam;
        Check(beam != null && encounter.Motes == null && beam.Mirrors.Count == 3 && !beam.OnShield, "The second shield's task is the light beam: a sun lens and three mirror pylons.");
        var hands = life.GetComponent<PlayerInteractor>();
        Check(!Lightbearer.Active && !beam.Mirrors[0].Interact(hands), "Without the Lightbearer buff the mirrors won't turn.");
        yield return WaitFor(() => Carriers(TaskCarrier.Kind.Prism).Any(), 8f, "Prism-Bots (violet) join the horde.");
        Health prism = Carriers(TaskCarrier.Kind.Prism).First();
        yield return CaptureFrom("PrismBot", prism.transform.position + prism.transform.forward * 4f + Vector3.up * 2f, prism.transform.position + Vector3.up);
        prism.TakeDamage(prism.Max * 10f, life.gameObject);
        yield return 0.2f;
        Check(Lightbearer.Active && Lightbearer.Left > 25f, $"Destroying a Prism-Bot makes the player a Lightbearer ({Lightbearer.Left:0} s).");
        foreach (MirrorPylon mirror in beam.Mirrors)
            for (int turns = 0; turns < 4 && mirror.Facing != 0; turns++) mirror.Interact(hands);
        Check(beam.Mirrors.All(m => m.Locked && m.Facing == 0) && !beam.Mirrors[0].Interact(hands) && beam.Mirrors[0].Facing == 0,
            "Each mirror locks once it's turned onto its target, and won't turn again.");
        yield return 0.2f;
        Check(beam.OnShield && beam.Reached == 3, $"Turned right, the mirrors carry the beam into the shield ({beam.Reached} mirrors).");
        Vector3 middle = encounter.transform.position;
        yield return CaptureFrom("Beam_Wide", middle + (middle - mech.transform.position).normalized * 30f + Vector3.up * 26f, middle + Vector3.up * 3f);
        yield return BeamTask.HoldSeconds + 0.5f;
        Check(beam.Done && mech.Shielded, "Held on the shield, the beam breaks its power; the robots must still be beaten.");
        foreach (FinaleRobots.Robot robot in encounter.Robots) if (robot.Alive) robot.Health.TakeDamage(robot.Health.Max * 10f, life.gameObject);
        yield return WaitFor(() => mech.Phase == 3 && mech.Current == CavendishMech.State.Fighting, 8f, "With both beaten and the beam on the shield, phase 3 starts.");

        // ---------- Phase 3: the barrage gets an extra volley ----------
        // (The robots are checked; clear them so they can't knock the "standing still" player off the line.)
        foreach (FinaleRobots.Robot robot in encounter.Robots) if (robot.Go != null) UnityEngine.Object.Destroy(robot.Go);
        foreach (FinaleEncounter.Add add in FinaleEncounter.Adds.ToArray()) if (add.Go != null) UnityEngine.Object.Destroy(add.Go);
        // Old fires out first: craters landing on a burning patch merge into it, which made the count depend on luck.
        foreach (var old in UnityEngine.Object.FindObjectsByType<SignalLost.Enemies.Desert.FireZone>()) UnityEngine.Object.Destroy(old.gameObject);
        yield return 0.2f;
        int fires = UnityEngine.Object.FindObjectsByType<SignalLost.Enemies.Desert.FireZone>().Length;
        yield return Attack(mech, life, "Rocket barrage", view);
        int burning = UnityEngine.Object.FindObjectsByType<SignalLost.Enemies.Desert.FireZone>().Length;
        Check(burning >= fires + 6, $"Three volleys leave burning craters ({fires} -> {burning} patches).");
        var legs = mech.GetComponent<UnityEngine.AI.NavMeshAgent>();
        Check(legs.enabled && legs.isOnNavMesh, "The mech lands back on the NavMesh, free to move.");

        // ---------- The last stand beam (12-06): phase 3's wipe ----------
        Vector3 circleAt = Vector3.zero;
        float circleRadius = 0f;
        mech.LastStandWarned += (o, r, sec) => { circleAt = o; circleRadius = r; };
        yield return WaitFor(() => string.IsNullOrEmpty(mech.AttackName), 15f, "The mech finishes its attack.");
        life.Health.Invulnerable = false;
        Teleport(life, mech.transform.position + mech.transform.forward * 16f);
        yield return 0.3f;
        mech.Health.TakeDamage(mech.Health.Current - mech.Health.Max * 0.24f, life.gameObject);
        yield return WaitFor(() => mech.LastStanding, 6f, "Past a quarter of its health in phase 3, it starts the last stand beam.");
        yield return 0.05f;
        var droneCam = life.GetComponent<DroneCam>();
        Check(encounter.LastStandZoom && Mathf.Abs(Time.timeScale - FinaleEncounter.LastStandSlow) < 0.001f && life.Health.Invulnerable && droneCam != null && droneCam.Showing,
            $"The moment it charges: slow motion ({Time.timeScale:P0}), the drone zooms out over the arena, the player can't be hurt meanwhile.");
        Check(circleRadius >= 30f && CavendishMech.InCircle(life.transform.position, circleAt, circleRadius),
            $"A huge red circle on the ground ({circleRadius:0} m round the mech, about half the island) with the player in it.");
        yield return 1f; // about a second into the 3 s zoom-out
        yield return CaptureUi("LastStand_Zoom", droneCam.Camera);
        yield return WaitFor(() => !encounter.LastStandZoom, 6f, "After about 3 s it's back to full speed.");
        Check(Mathf.Approximately(Time.timeScale, 1f) && !life.Health.Invulnerable, "Full speed again, and the player can be hurt.");
        // Run out of the circle: the blast misses. (The horde is cleared first, so only the beam counts.)
        foreach (FinaleEncounter.Add add in FinaleEncounter.Adds.ToArray()) if (add.Go != null) UnityEngine.Object.Destroy(add.Go);
        life.Health.Restore();
        Vector3 outward = life.transform.position - circleAt;
        outward.y = 0f;
        Teleport(life, circleAt + outward.normalized * (circleRadius + 4f));
        yield return WaitFor(() => !droneCam.Showing, 3f, "Feet on the ground: back to first person.");
        yield return WaitFor(() => !mech.LastStanding, 10f, "The beam fires and the mech recovers.");
        Check(!life.Health.IsDead && !life.IsRespawning && mech.LastStandsFired == 1, $"Out of the red zone, the player survives the beam ({life.Health.Current:0} health).");
        // Inside the circle it's a wipe: the phase restarts.
        Teleport(life, mech.transform.position + mech.transform.forward * 16f);
        yield return WaitFor(() => string.IsNullOrEmpty(mech.AttackName), 15f, "The mech finishes its attack.");
        Check(mech.ForceLastStand(), "Forced again with the player standing in it...");
        yield return WaitFor(() => !encounter.LastStandZoom, 6f, "(the zoom-out passes)");
        yield return WaitFor(() => life.Health.IsDead || life.IsRespawning, 10f, "...the beam wipes the player.");
        yield return WaitFor(() => mech.Current == CavendishMech.State.Fighting && mech.Phase == 3 && !life.IsRespawning, 15f, "The phase restarts through the usual retry.");
        Check(mech.LastStandsFired == 0 && !mech.LastStanding, "Back at phase 3's start, its last stand beams will come again.");
        yield return 1f;

        mech.Health.TakeDamage(mech.Health.Max, life.gameObject);
        yield return WaitFor(() => encounter.Current == FinaleEncounter.State.Won, 3f, "Phase 3 fights to zero: the mech goes down.");
        yield return 1f;
        Check(FinaleEncounter.Adds.Count == 0 && encounter.Robots.All(r => !r.Alive), "With Cavendish down, his robots power off (the horde and any robot mini-bosses).");
        Check(StageProgress.HasMainPart("Reactor Core") && StageProgress.IsCleared(StageProgress.Finale), "The Reactor Core is recovered and the finale counts as cleared.");
        Check(errors.Count == 0, errors.Count == 0 ? "No errors or exceptions during the fight." : "Errors during the fight:\n" + string.Join("\n---\n", errors.Take(5)));

        // ---------- The ending (12-06): spare Cavendish, the whale, the rebuild, goodbyes, the flight ----------
        {
            life.Health.Invulnerable = true;
            FinaleEnding ending = encounter.Ending;
            Check(ending != null, "Beating the mech starts the ending.");
            yield return WaitFor(() => SignalLost.Cutscenes.CutscenePlayer.Playing && ScreenFade.Instance.Alpha < 0.5f, 8f, "It fades into the ending cutscene.");
            Camera Cam() => Camera.main;
            yield return 1.2f;
            yield return CaptureUi("Ending_Fall", Cam());
            yield return WaitFor(() => !mech.gameObject.activeSelf, 10f, "The mech hits the ground and blows apart.");
            yield return 0.4f;
            yield return CaptureUi("Ending_Explosion", Cam());
            yield return WaitFor(() => SignalLost.Cutscenes.CutscenePlayer.Current != null && SignalLost.Cutscenes.CutscenePlayer.Current.ChoiceShowing != null, 30f,
                "Cavendish crawls out, waving a white flag, and the player has to choose.");
            Check(GameObject.Find("Cavendish (cutscene)") != null && GameObject.Find("White Flag") != null, "Cavendish surrenders (white flag and all).");
            yield return CaptureUi("Ending_Choice", Cam());
            Check(SignalLost.Cutscenes.CutscenePlayer.ChooseCurrent(0), "Pressing 1...");
            yield return WaitFor(() => ending.Verdict == 0, 2f, "...spares him.");
            yield return WaitFor(() => ending.Whale != null && ending.Whale.gameObject.activeSelf, 30f, "He sails off on the raft... and the sky whale bursts out of the sea.");
            yield return 2.2f;
            yield return CaptureUi("Ending_Whale", Cam());
            yield return WaitFor(() => ending.CavendishGone, 10f, "It swallows Cavendish and the raft whole.");
            yield return WaitFor(() => ending.Current == FinaleEnding.Stage.Rebuild && SignalLost.Cutscenes.CutscenePlayer.Playing, 25f, "Karma is a beach. On to the rebuild.");
            yield return 5.5f;
            yield return CaptureUi("Ending_Timelapse", Cam());
            yield return WaitFor(() => ending.Rebuilt, 25f, "Three days and nights later the ship is rebuilt.");
            yield return 1f;
            yield return CaptureUi("Ending_Rebuilt", Cam());
            yield return WaitFor(() => ending.Current == FinaleEnding.Stage.Goodbyes && !SignalLost.Cutscenes.CutscenePlayer.Playing, 25f, "Back in play: thank Eugene and the cousins.");
            // First Cavendish's flag, the last trophy, goes on the new stand (12-06); then Eugene can be thanked.
            if (ending.FlagStand != null)
            {
                var interactor = life.GetComponentInChildren<PlayerInteractor>();
                Check(PlayerInventory.Current.HasKeyItem(FinaleEnding.FlagTrophy) && ending.Eugene.GetComponent<EndingInteraction>() == null,
                    "Eugene hands over Cavendish's White Flag first: set it on the new stand before the goodbyes.");
                Check(interactor != null && ending.FlagStand.Interact(interactor), "E on the stand: the flag is placed.");
                yield return 0.5f;
            }
            var thank = ending.Eugene != null ? ending.Eugene.GetComponent<EndingInteraction>() : null;
            Check(thank != null && thank.Prompt.Contains("Thank") && life.GetComponent<CharacterController>().enabled, "Eugene waits by the ship to be thanked (E), the player free to walk up.");
            yield return CaptureUi("Ending_Goodbyes", Cam());
            Check(thank != null && thank.Interact(null), "E on Eugene: the goodbyes.");
            yield return 3f;
            SignalLost.Cutscenes.CutscenePlayer.SkipCurrent();
            yield return WaitFor(() => ending.Current == FinaleEnding.Stage.Board && !SignalLost.Cutscenes.CutscenePlayer.Playing, 10f, "Goodbyes said: board the ship.");
            var board = ending.Ship != null ? ending.Ship.GetComponent<EndingInteraction>() : null;
            Check(board != null && board.Prompt.Contains("Board") && board.Interact(null), "E on the ship: aboard.");
            yield return 4.5f;
            yield return CaptureUi("Ending_Cockpit", Cam());
            yield return 7.5f;
            yield return CaptureUi("Ending_TakeOff", Cam());
            // The whole flight (EndingSmoke checks it beat by beat): lift-off, camp, whale, clouds, junk, sunrise, then the nav.
            yield return WaitFor(() => GameObject.Find("Nav Computer") != null, 150f, "Out in space, the mechanic plots a course.");
            yield return 2.4f;
            yield return CaptureUi("Ending_Nav", Cam());
            yield return WaitFor(() => GameObject.Find("SpaceCasino") != null, 45f, "Warp: the space casino comes into view.");
            yield return 2.5f;
            yield return CaptureUi("Ending_Casino", Cam());
            yield return WaitFor(() => ending.ReceiptWaiting, 40f, "The bar tab, waiting for a key (12-06)...");
            ending.ContinueFromReceipt();
            yield return WaitFor(() => ending.Current == FinaleEnding.Stage.Credits, 5f, "...a key: on to the credits.");
            yield return WaitFor(() => ending.CreditsRolling, 10f, "...fade to black, and the credits roll (12-07).");
            yield return 4f;
            Check(ScreenFade.Instance.Alpha > 0.99f && GameObject.Find("Credits") != null, "...over black, team first.");
            yield return CaptureUi("Ending_Credits", Cam());
            ending.SkipCredits();
            yield return WaitFor(() => !ending.CreditsRolling, 3f, "A key skips to the end of the credits...");
            yield return 0.5f;
            Check(ScreenFade.Instance.Alpha > 0.99f && GameObject.Find("Credits") == null, "...and \"Thanks for playing\" waits on black.");
            yield return CaptureUi("Ending_Thanks", Cam());
            Check(errors.Count == 0, errors.Count == 0 ? "No errors in the ending." : "Errors in the ending:\n" + string.Join("\n---\n", errors.Take(5)));
            ScreenFade.Instance.Set(0f);
            ScreenFade.Instance.SetCaption("");
        }

        // ---------- The other two instruction windows, for the record ----------
        SignalLost.UI.MechanicBriefing.Suppressed = false;
        SignalLost.UI.MechanicBriefing.Show(SignalLost.UI.BossBriefings.Mirrors());
        SignalLost.UI.MechanicBriefing.Show(SignalLost.UI.BossBriefings.Combo(12f, 8, 10));
        yield return 0.5f;
        yield return CaptureUi("Briefing_Mirrors", view);
        yield return SignalLost.UI.MechanicBriefing.LockLeft + 0.3f;
        Check(SignalLost.UI.MechanicBriefing.TryClose() && SignalLost.UI.MechanicBriefing.Showing, "The mirrors' window closes onto the combo's.");
        yield return 0.5f;
        yield return CaptureUi("Briefing_Combo", view);
    }

    // A spot this far from the mech with nothing solid in between (the magnet test needs a straight pull).
    private static Vector3 ClearSpot(CavendishMech mech, float distance)
    {
        Vector3 centre = UnityEngine.Object.FindAnyObjectByType<FinaleEncounter>().transform.position;
        for (int a = 0; a < 360; a += 15)
        {
            Vector3 dir = Quaternion.Euler(0f, a, 0f) * mech.transform.forward;
            Vector3 spot = mech.transform.position + dir * distance;
            Vector3 fromCentre = spot - centre;
            fromCentre.y = 0f;
            if (fromCentre.magnitude > 34f) continue; // on the levelled arena, not the hills round it
            bool blocked = false;
            foreach (RaycastHit hit in Physics.RaycastAll(spot + Vector3.up * 0.8f, -dir, distance - 5f, ~0, QueryTriggerInteraction.Ignore))
                if (!hit.collider.transform.IsChildOf(mech.transform) && hit.collider.GetComponentInParent<Health>() == null && !(hit.collider is CharacterController)) blocked = true;
            if (!blocked) return spot;
        }
        return mech.transform.position + mech.transform.forward * distance;
    }

    private static bool BarShown(SignalLost.Enemies.Desert.DesertMiniBoss boss)
    {
        var list = typeof(SignalLost.Enemies.Desert.MiniBossHud).GetField("Engaged", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static)
            ?.GetValue(null) as System.Collections.IList;
        return list != null && list.Contains(boss);
    }

    // Forces one attack at a player standing still (healed between attacks), and checks it lands.
    private static IEnumerator Attack(CavendishMech mech, PlayerLife life, string attack, Camera view)
    {
        // On the arena side of the mech (its leaps and flyovers stay inside the arena).
        Vector3 centre = UnityEngine.Object.FindAnyObjectByType<FinaleEncounter>().transform.position;
        Vector3 inward = centre - mech.transform.position;
        inward.y = 0f;
        Vector3 front = mech.transform.position + (inward.magnitude > 6f ? inward.normalized : mech.transform.forward) * 16f;
        Teleport(life, front);
        view.transform.rotation = Quaternion.LookRotation(mech.transform.position + Vector3.up * 6f - view.transform.position);
        life.Health.Restore();
        life.Health.Invulnerable = false;
        yield return 0.2f;
        int hits = 0;
        Action<Health, float, GameObject> count = (h, a, src) => { if (src == mech.gameObject) hits++; };
        life.Health.Damaged += count;
        int blocked = 0;
        Action<Health, float, GameObject> block = (h, a, src) => blocked++;
        life.Health.Blocked += block;
        bool immuneAtStart = life.Health.Invulnerable;
        for (int tries = 0; tries < 40 && !mech.ForceAttack(attack); tries++) yield return 0.1f;
        bool captured = false;
        for (float t = 0f; t < 14f && !string.IsNullOrEmpty(mech.AttackName); t += 0.1f)
        {
            if (life.Health.Current < 40f) life.Health.Restore();
            float at = attack == "Chest laser" ? 3.1f : attack == "Rocket barrage" ? 1.5f : attack == "Thruster charge" ? 2.2f : attack == "Coolant tidal wave" ? 1.3f : 0.6f;
            bool ready = t > at;
            if (!captured && ready)
            {
                captured = true;
                Transform m = mech.transform;
                yield return CaptureFrom("Attack_" + attack.Replace(" ", ""), m.position + m.right * 24f + m.forward * 26f + Vector3.up * 9f, m.position + m.forward * 8f + Vector3.up * 9f);
                if (attack == "Coolant tidal wave")
                {
                    for (float w = 0f; w < 4f && GameObject.Find("Coolant Wave") == null; w += 0.1f) yield return 0.1f;
                    yield return 0.6f;
                    yield return CaptureFrom("Attack_CoolantWaveRing", m.position + m.right * 22f + m.forward * 10f + Vector3.up * 10f, m.position + m.forward * 10f);
                }
            }
            yield return 0.1f;
        }
        life.Health.Damaged -= count;
        life.Health.Blocked -= block;
        float apart = Vector3.Distance(life.transform.position, mech.transform.position);
        life.Health.Invulnerable = true;
        Check(hits > 0, $"{attack}: it lands on a player who stands still ({hits} hits; blocked {blocked}, immune at start {immuneAtStart}, {apart:0} m from the mech, timescale {Time.timeScale}).");
        life.Health.Restore();
    }

    // ---------- Helpers ----------

    private static T Private<T>(object target, string field) =>
        (T)target.GetType().GetField(field, System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).GetValue(target);

    private static Bounds RenderBounds(Transform root)
    {
        Renderer[] renderers = root.GetComponentsInChildren<Renderer>();
        Bounds b = renderers[0].bounds;
        foreach (Renderer r in renderers) b.Encapsulate(r.bounds);
        return b;
    }

    private static void PlaceAt(PlayerLife life, Vector3 point)
    {
        var body = life.GetComponent<CharacterController>();
        body.enabled = false;
        life.transform.position = point + Vector3.up * 0.1f;
        body.enabled = true;
    }

    private static void Teleport(PlayerLife life, Vector3 point)
    {
        var body = life.GetComponent<CharacterController>();
        body.enabled = false;
        if (Physics.Raycast(point + Vector3.up * 30f, Vector3.down, out RaycastHit hit, 80f, ~0, QueryTriggerInteraction.Ignore)) point = hit.point;
        life.transform.position = point + Vector3.up * 0.1f;
        body.enabled = true;
    }

    private static IEnumerator WaitFor(Func<bool> condition, float seconds, string message)
    {
        for (float t = 0f; t < seconds && !condition(); t += 0.1f) yield return 0.1f;
        Check(condition(), message);
    }

    // Live horde robots carrying a shield task's motes or prism.
    private static IEnumerable<Health> Carriers(TaskCarrier.Kind kind) =>
        FinaleEncounter.Adds.Where(a => a.Go != null && a.Health != null && !a.Health.IsDead && a.Go.TryGetComponent(out TaskCarrier c) && c.What == kind).Select(a => a.Health);

    // A frame from the boss combo's drone camera.
    private static IEnumerator CaptureDrone(string name, SignalLost.Melee.BossComboView comboView)
    {
        if (comboView.Drone == null) yield break;
        yield return Capture(name, comboView.Drone);
    }

    private static IEnumerator CaptureFrom(string name, Vector3 at, Vector3 target)
    {
        if (Array.IndexOf(Environment.GetCommandLineArgs(), "-finaleRender") < 0) yield break;
        var go = new GameObject("Capture Camera");
        var cam = go.AddComponent<Camera>();
        Camera main = Camera.main;
        if (main != null) cam.CopyFrom(main);
        cam.fieldOfView = 55f;
        go.transform.position = at;
        go.transform.LookAt(target);
        yield return Capture(name, cam);
        UnityEngine.Object.Destroy(go);
    }

    // Renders through the camera with the HUD canvases drawn into it (the same trick as CoreSystemsSmoke).
    // A capture with the screen-space HUD in it: overlay canvases are drawn by this camera for the shot.
    private static IEnumerator CaptureUi(string name, Camera cam)
    {
        // The instruction pop-ups' view is a camera of its own (12-06): film from it while one is open.
        var briefing = UnityEngine.Object.FindFirstObjectByType<SignalLost.Player.BriefingCamera>();
        Camera shot = briefing != null ? briefing.GetComponent<Camera>() : Camera.main != null ? Camera.main : cam;
        var switched = new List<Canvas>();
        foreach (Canvas canvas in UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsInactive.Exclude))
        {
            if (!canvas.isRootCanvas || canvas.renderMode != RenderMode.ScreenSpaceOverlay) continue;
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = shot;
            // Right at the near plane, so the world can't cover it (higher sorting orders nearer).
            canvas.planeDistance = shot.nearClipPlane + 0.002f + 0.0005f * (100 - Mathf.Clamp(canvas.sortingOrder, 0, 99));
            switched.Add(canvas);
        }
        yield return Capture(name, shot);
        foreach (Canvas canvas in switched) if (canvas != null) canvas.renderMode = RenderMode.ScreenSpaceOverlay;
    }

    private static IEnumerator Capture(string name, Camera cam)
    {
        if (Array.IndexOf(Environment.GetCommandLineArgs(), "-finaleRender") < 0) yield break;
        ShaderUtil.allowAsyncCompilation = false;
        const int width = 1600, height = 900;
        var texture = new RenderTexture(width, height, 24);
        texture.Create();
        var overlays = UnityEngine.Object.FindObjectsByType<Canvas>().Where(c => c.isRootCanvas && c.renderMode == RenderMode.ScreenSpaceOverlay).ToArray();
        RenderTexture old = cam.targetTexture;
        cam.targetTexture = texture;
        foreach (Canvas canvas in overlays) { canvas.renderMode = RenderMode.ScreenSpaceCamera; canvas.worldCamera = cam; canvas.planeDistance = cam.nearClipPlane + 0.02f; }
        yield return null;
        yield return null;
        Canvas.ForceUpdateCanvases();
        UnityEngine.Rendering.RenderPipeline.SubmitRenderRequest(cam, new UnityEngine.Rendering.RenderPipeline.StandardRequest { destination = texture });
        RenderTexture active = RenderTexture.active;
        RenderTexture.active = texture;
        var image = new Texture2D(width, height, TextureFormat.RGB24, false);
        image.ReadPixels(new Rect(0, 0, width, height), 0, 0);
        image.Apply();
        Directory.CreateDirectory("Logs");
        File.WriteAllBytes("Logs/Finale_" + name + ".png", image.EncodeToPNG());
        RenderTexture.active = active;
        foreach (Canvas canvas in overlays) { canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.worldCamera = null; }
        cam.targetTexture = old;
        UnityEngine.Object.Destroy(texture);
        UnityEngine.Object.Destroy(image);
    }

    private static void Check(bool condition, string message)
    {
        if (!condition) throw new Exception(message);
        report.Add(message);
    }

    private static void Fail(Exception ex)
    {
        SessionState.SetBool(Key, false);
        Directory.CreateDirectory("Logs");
        File.WriteAllLines("Logs/FinaleSmoke.txt", report.Concat(new[] { "FAILED: " + ex.Message }));
        Debug.LogError("FINALE_SMOKE_FAIL " + ex + "\n" + string.Join("\n", report));
        RestoreSave();
        EditorApplication.Exit(1);
    }
}
