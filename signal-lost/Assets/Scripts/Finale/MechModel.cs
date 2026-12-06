using System.Collections.Generic;
using SignalLost.Mudlands;
using UnityEngine;

namespace SignalLost.Finale
{
    /// <summary>
    /// Colours for the final level and Cavendish's mech. The mech's armour echoes Cavendish's own suit (off-white,
    /// orange trim, a teal panel) over a dark gunmetal frame; each stolen part keeps its own look from the island it
    /// came from.
    /// </summary>
    public static class FinalePalette
    {
        public static readonly Color Armour = new Color(0.86f, 0.84f, 0.78f);
        public static readonly Color ArmourShade = new Color(0.7f, 0.69f, 0.65f);
        public static readonly Color Trim = new Color(0.93f, 0.47f, 0.15f);
        public static readonly Color Frame = new Color(0.24f, 0.25f, 0.28f);
        public static readonly Color DarkFrame = new Color(0.13f, 0.13f, 0.15f);
        public static readonly Color Gunmetal = new Color(0.23f, 0.25f, 0.29f);
        public static readonly Color GunmetalDark = new Color(0.13f, 0.14f, 0.165f);
        public static readonly Color Steel = new Color(0.62f, 0.64f, 0.67f);
        public static readonly Color Rust = new Color(0.55f, 0.27f, 0.13f);
        public static readonly Color Teal = new Color(0.25f, 0.8f, 0.75f);
        public static readonly Color Hazard = new Color(0.98f, 0.8f, 0.15f);
        public static readonly Color Rubber = new Color(0.1f, 0.1f, 0.11f);
        public static readonly Color Fur = new Color(0.46f, 0.31f, 0.2f);
        public static readonly Color Coolant = new Color(0.35f, 0.8f, 1f);
        public static readonly Color EngineGlow = new Color(1f, 0.55f, 0.15f);
        public static readonly Color Reactor = new Color(0.75f, 1f, 0.3f);
        public static readonly Color Eye = new Color(1f, 0.3f, 0.15f);
        public static readonly Color Glass = new Color(0.6f, 0.9f, 1f, 0.22f);
        public static readonly Color Shield = new Color(0.3f, 0.95f, 0.9f, 0.16f);
        public static readonly Color Ice = new Color(0.7f, 0.92f, 1f, 0.75f);
        public static readonly Color Warning = new Color(1f, 0.3f, 0.15f, 0.32f);
        public static readonly Color FrostWarning = new Color(0.4f, 0.8f, 1f, 0.3f);
        public static readonly Color LaserWarning = new Color(0.8f, 1f, 0.3f, 0.3f);
    }

    /// <summary>The mech's joints and attachment points, filled in by <see cref="MechModel.Build"/> and animated by <see cref="CavendishMech"/>.</summary>
    public sealed class MechRig
    {
        public Transform Hips, Waist, Chest, Cockpit, PilotSeat, Pilot, Dish, Turbine;
        public Transform LegL, LegR, KneeL, KneeR, FootL, FootR;
        public Transform ShoulderL, ShoulderR, ElbowL, ElbowR;
        public Transform Reactor, ReactorGlow, ChestMuzzle, ChestDoorL, ChestDoorR;
        public Transform ThrusterL, ThrusterR, ThrusterExitL, ThrusterExitR;
        public Transform PodL, PodR, HatchL, HatchR, PodMuzzleL, PodMuzzleR;
        /// <summary>The Cooling System gauntlet's nozzle (left fist) and the scrap claw's tip (right).</summary>
        public Transform CoolantMuzzle, Claw;
    }

    /// <summary>
    /// Cavendish's mech, about 20.5 m tall: the Blender model (tools/blender/cavendish_mech.py, exported to
    /// Prefabs/Enviornment objects/Wasteland/Models/CavendishMech.fbx), a Pacific Rim / Decepticon war machine put
    /// together from the ship parts the player handed him "for safe keeping":
    /// <list type="bullet">
    /// <item>chest: the <b>Reactor Core</b> behind two armoured doors, its heart, weak spot and chest laser;</item>
    /// <item>shoulders: <b>Flight Control Module</b> rocket pods with hatches, over spiked pauldrons fringed with the
    /// desert's <b>wing panels</b>;</item>
    /// <item>left forearm: the <b>Cooling System</b> gauntlet; right: a scrap claw;</item>
    /// <item>back: the <b>Engine Core</b> turbine feeding two thrusters; hip: the desert's <b>fuel tank</b>;</item>
    /// <item>shins: the Mudlands' <b>Landing Gear</b> struts and wheels; head: the <b>Navigation Computer</b> dish;</item>
    /// <item>Cavendish himself in a glass canopy in the head.</item>
    /// </list>
    /// The model is rigid parts hanging on named pivots (empties), posed in code. Its materials are name keys
    /// ("MechArmour", "MechGlowReactor", ...) swapped here for the game's lit, glowing and see-through materials.
    /// The root stands on y = 0 facing +Z, mech-left at -X.
    /// </summary>
    public static class MechModel
    {
        /// <summary>Rest height of the hip joint; the legs are 4.4 m thigh and 4.2 m shin.</summary>
        public const float HipHeight = 10.2f;

        public static MechRig Build(Transform visual, GameObject model, GameObject pilotPrefab)
        {
            Transform root;
            if (model != null)
            {
                GameObject instance = Object.Instantiate(model, visual);
                instance.name = "Mech Model";
                root = instance.transform;
                root.localPosition = Vector3.zero;
                Straighten(root, visual.rotation);
                Repaint(root);
            }
            else
            {
                Debug.LogError("CavendishMech has no model: the mech is invisible (set it on the CavendishMech component).");
                root = new GameObject("Mech Model (missing)").transform;
                root.SetParent(visual, false);
            }

            var rig = new MechRig();
            var named = new Dictionary<string, Transform>();
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true)) named[t.name] = t;
            Transform P(string name)
            {
                if (named.TryGetValue(name, out Transform t)) return t;
                if (model != null) Debug.LogWarning($"Cavendish's mech model has no pivot '{name}'.");
                t = new GameObject(name).transform;
                t.SetParent(root, false);
                named[name] = t;
                return t;
            }

            rig.Hips = P("Hips");
            rig.LegL = P("LegL"); rig.KneeL = P("KneeL"); rig.FootL = P("FootL");
            rig.LegR = P("LegR"); rig.KneeR = P("KneeR"); rig.FootR = P("FootR");
            rig.Waist = P("Waist");
            rig.Chest = P("Chest");
            rig.Reactor = P("Reactor"); rig.ReactorGlow = P("ReactorGlow"); rig.ChestMuzzle = P("ChestMuzzle");
            rig.ChestDoorL = P("ChestDoorL"); rig.ChestDoorR = P("ChestDoorR");
            rig.Cockpit = P("Cockpit"); rig.PilotSeat = P("PilotSeat"); rig.Dish = P("Dish");
            rig.Turbine = P("Turbine");
            rig.ThrusterL = P("ThrusterL"); rig.ThrusterR = P("ThrusterR");
            rig.ThrusterExitL = P("ThrusterExitL"); rig.ThrusterExitR = P("ThrusterExitR");
            rig.PodL = P("PodL"); rig.PodR = P("PodR");
            rig.HatchL = P("HatchL"); rig.HatchR = P("HatchR");
            rig.PodMuzzleL = P("PodMuzzleL"); rig.PodMuzzleR = P("PodMuzzleR");
            rig.ShoulderL = P("ShoulderL"); rig.ShoulderR = P("ShoulderR");
            rig.ElbowL = P("ElbowL"); rig.ElbowR = P("ElbowR");
            rig.CoolantMuzzle = P("CoolantMuzzle"); rig.Claw = P("Claw");

            if (pilotPrefab != null) rig.Pilot = SeatPilot(rig.Cockpit, rig.PilotSeat, pilotPrefab);
            return rig;
        }

        // The FBX brings Blender's Z-up axes with it: the root is turned -90 degrees about X and every pivot inherits
        // that, so a pivot's local X/Y/Z aren't the mech's right/up/forward. Top down, each pivot (an empty: no mesh)
        // is turned to line up with the mech, keeping everything under it where it was; then a pivot's local
        // rotation is a plain joint angle (pitch about X swings a limb forward and back, yaw about Y turns it).
        private static void Straighten(Transform node, Quaternion upright)
        {
            if (node.GetComponent<MeshFilter>() != null) return;
            int count = node.childCount;
            var poses = new (Vector3 position, Quaternion rotation)[count];
            for (int i = 0; i < count; i++) poses[i] = (node.GetChild(i).position, node.GetChild(i).rotation);
            node.rotation = upright;
            for (int i = 0; i < count; i++) node.GetChild(i).SetPositionAndRotation(poses[i].position, poses[i].rotation);
            for (int i = 0; i < count; i++) Straighten(node.GetChild(i), upright);
        }

        // The model's material names are keys for the game's own materials (lit, glowing, see-through), so the mech
        // is lit and blooms like everything else in the level.
        private static void Repaint(Transform root)
        {
            foreach (MeshRenderer r in root.GetComponentsInChildren<MeshRenderer>(true))
            {
                Material[] materials = r.sharedMaterials;
                for (int i = 0; i < materials.Length; i++)
                    if (materials[i] != null) materials[i] = Material(materials[i].name) ?? materials[i];
                r.sharedMaterials = materials;
            }
        }

        private static Material Material(string key)
        {
            int cut = key.IndexOf(' ');
            if (cut > 0) key = key.Substring(0, cut); // "MechArmour (Instance)"
            switch (key)
            {
                case "MechGunmetal": return MudArt.Paint(FinalePalette.Gunmetal, 0.35f);
                case "MechGunmetalDark": return MudArt.Paint(FinalePalette.GunmetalDark, 0.3f);
                case "MechArmour": return MudArt.Paint(FinalePalette.Armour, 0.3f);
                case "MechTrim": return MudArt.Paint(FinalePalette.Trim, 0.25f);
                case "MechFrame": return MudArt.Paint(FinalePalette.Frame, 0.2f);
                case "MechSteel": return MudArt.Paint(FinalePalette.Steel, 0.45f);
                case "MechHazard": return MudArt.Paint(FinalePalette.Hazard);
                case "MechRust": return MudArt.Paint(FinalePalette.Rust);
                case "MechRubber": return MudArt.Paint(FinalePalette.Rubber, 0.05f);
                case "MechFur": return MudArt.Paint(FinalePalette.Fur, 0.05f);
                case "MechGlowTeal": return MudArt.Glow(FinalePalette.Teal, 1.6f);
                case "MechGlowReactor": return MudArt.Glow(FinalePalette.Reactor, 2.2f);
                case "MechGlowEngine": return MudArt.Glow(FinalePalette.EngineGlow, 1.8f);
                case "MechGlowCoolant": return MudArt.Glow(FinalePalette.Coolant, 1.6f);
                case "MechGlowEye": return MudArt.Glow(FinalePalette.Eye, 2.4f);
                case "MechGlass": return MudArt.Clear(FinalePalette.Glass, 0.15f);
                default: return null;
            }
        }

        // Cavendish in the canopy: the bubble is about 2 m wide, 1.7 m tall and 1.6 m deep, its floor just under the
        // seat. The four-legged capybara stands in it, scaled to fit, looking out; an upright model sits with his head
        // and shoulders filling it.
        private static Transform SeatPilot(Transform cockpit, Transform seat, GameObject prefab)
        {
            GameObject pilot = Object.Instantiate(prefab, cockpit);
            pilot.name = "Cavendish (pilot)";
            pilot.transform.localPosition = cockpit.InverseTransformPoint(seat.position);
            pilot.transform.localRotation = Quaternion.identity;
            foreach (Collider c in pilot.GetComponentsInChildren<Collider>(true))
            {
                if (Application.isPlaying) Object.Destroy(c);
                else Object.DestroyImmediate(c); // (the editor's check shots build the mech outside Play mode)
            }
            var pose = pilot.GetComponent<SignalLost.NPC.CavendishPose>();
            if (pose != null) pose.ApplyNow();
            foreach (MonoBehaviour b in pilot.GetComponentsInChildren<MonoBehaviour>(true)) b.enabled = false;
            Bounds bounds = Measure(pilot.transform);
            float scale = pose != null
                ? Mathf.Min(1.25f / Mathf.Max(0.01f, bounds.size.y), 1.35f / Mathf.Max(0.01f, bounds.size.z))
                : 1.5f / Mathf.Max(0.01f, bounds.size.y);
            pilot.transform.localScale = Vector3.one * scale;
            bounds = Measure(pilot.transform);
            Vector3 at = seat.position;
            pilot.transform.position += new Vector3(at.x - bounds.center.x, at.y - bounds.min.y, at.z - bounds.center.z);
            return pilot.transform;
        }

        private static Bounds Measure(Transform root)
        {
            Renderer[] renderers = root.GetComponentsInChildren<Renderer>(true);
            if (renderers.Length == 0) return new Bounds(root.position, Vector3.zero);
            Bounds bounds = renderers[0].bounds;
            foreach (Renderer r in renderers) bounds.Encapsulate(r.bounds);
            return bounds;
        }

        // ---------- The shield ----------

        /// <summary>The faceted energy dome raised while the boss is immune.</summary>
        public static Transform Shield(Transform parent, float radius)
        {
            Transform dome = MudArt.Part(parent, "Shield", new Vector3(0f, radius * 0.55f, 0f), Quaternion.identity, "mech_shield",
                k => k.Ball(Vector3.zero, new Vector3(1f, 1f, 1f), Quaternion.identity, FinalePalette.Shield, 2), false);
            dome.localScale = new Vector3(radius, radius * 1.15f, radius);
            dome.GetComponent<MeshRenderer>().sharedMaterial = MudArt.Clear(FinalePalette.Shield, 1.4f);
            return dome;
        }
    }
}
