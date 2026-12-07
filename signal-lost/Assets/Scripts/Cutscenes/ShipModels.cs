using System.Collections.Generic;
using SignalLost.Mudlands;
using UnityEngine;

namespace SignalLost.Cutscenes
{
    /// <summary>
    /// The repaired GRS Rusty Wrench and its thruster plume, made in Blender (tools/blender/repaired_ship.py →
    /// Resources/SignalLostModels; 12-06, docs/repaired-ship.md). The ship's parts keep the wreck's names
    /// ("Hull Shell", "Wings And Fin", "Dressing") for the ending's staged repair, and add "Cockpit", "Canopy Glass" and
    /// "Clutter" (the bottles and fast food: <see cref="SetClutter"/>). Empties mark the thrusters ("Thruster ...")
    /// and the cameras ("Pilot Eye", "Dashcam"). Its materials, named RS_ and TH_ in Blender, are swapped for URP ones here.
    /// </summary>
    public static class ShipModels
    {
        public const string ShipName = "RepairedShip", ThrusterName = "ShipThruster";
        /// <summary>The name <see cref="LoadShip"/> gives its root (and the ending gives it under the wreck's Hull).</summary>
        public const string RootName = "Model (Repaired)";
        // The ship FBX (meshes under an empty root) comes in a quarter turn back about X from the hull's axes, as the
        // wreck's does (CrashSiteWreckBuilder.ModelTurn); the plume's loose meshes come in upright.
        private static readonly Quaternion ModelTurn = Quaternion.Euler(-90f, 0f, 0f);
        private static readonly Dictionary<string, Material> materials = new Dictionary<string, Material>();

        private static Material MaterialFor(string key)
        {
            int cut = key.IndexOf(' ');
            if (cut > 0) key = key.Substring(0, cut);
            if (materials.TryGetValue(key, out Material m) && m != null) return m;
            switch (key)
            {
                case "RS_Hull": m = MudArt.Paint(new Color(0.9f, 0.88f, 0.83f), 0.4f); break;
                case "RS_Stripe": m = MudArt.Paint(new Color(0.95f, 0.47f, 0.13f), 0.45f); break;
                case "RS_Seam": m = MudArt.Paint(new Color(0.3f, 0.29f, 0.27f), 0.2f); break;
                case "RS_Metal": m = MudArt.Paint(new Color(0.46f, 0.48f, 0.52f), 0.55f); break;
                case "RS_Dark": m = MudArt.Paint(new Color(0.13f, 0.13f, 0.15f), 0.2f); break;
                case "RS_Black": m = MudArt.Paint(new Color(0.05f, 0.05f, 0.06f), 0.4f); break;
                case "RS_Yellow": m = MudArt.Paint(new Color(0.98f, 0.78f, 0.12f), 0.35f); break;
                case "RS_Wall": m = MudArt.Paint(new Color(0.36f, 0.37f, 0.4f), 0.3f); break;
                case "RS_Seat": m = MudArt.Paint(new Color(0.42f, 0.24f, 0.14f), 0.3f); break;
                case "RS_Dial": m = MudArt.Paint(new Color(0.9f, 0.9f, 0.85f), 0.5f); break;
                case "RS_NavGreen": m = MudArt.Glow(new Color(0.2f, 1f, 0.45f), 2.5f); break;
                case "RS_NavRed": m = MudArt.Glow(new Color(1f, 0.12f, 0.08f), 2.5f); break;
                case "RS_Thrust": m = MudArt.Glow(ShipThrusters.Energy, 2.5f); break;
                case "RS_Screen": m = MudArt.Glow(new Color(0.25f, 0.85f, 0.75f), 1.4f); break;
                case "RS_ScreenAmber": m = MudArt.Glow(new Color(1f, 0.65f, 0.2f), 1.4f); break;
                case "RS_Glass": m = MudArt.Clear(new Color(0.47f, 0.75f, 0.9f, 0.28f)); break;
                case "RS_BottleGreen": m = MudArt.Paint(new Color(0.16f, 0.45f, 0.22f), 0.8f); break;
                case "RS_BottleBrown": m = MudArt.Paint(new Color(0.45f, 0.25f, 0.08f), 0.8f); break;
                case "RS_Scotch": m = MudArt.Paint(new Color(0.78f, 0.47f, 0.12f), 0.85f); break;
                case "RS_Label": m = MudArt.Paint(new Color(0.93f, 0.88f, 0.74f), 0.1f); break;
                case "RS_Bun": m = MudArt.Paint(new Color(0.86f, 0.6f, 0.3f), 0.2f); break;
                case "RS_Patty": m = MudArt.Paint(new Color(0.3f, 0.17f, 0.1f), 0.2f); break;
                case "RS_Lettuce": m = MudArt.Paint(new Color(0.42f, 0.72f, 0.2f), 0.3f); break;
                case "RS_Cheese": m = MudArt.Paint(new Color(1f, 0.8f, 0.2f), 0.4f); break;
                case "RS_Paper": m = MudArt.Paint(new Color(0.93f, 0.9f, 0.82f), 0.1f); break;
                case "RS_FastRed": m = MudArt.Paint(new Color(0.86f, 0.15f, 0.12f), 0.3f); break;
                case "RS_Fry": m = MudArt.Paint(new Color(0.98f, 0.82f, 0.35f), 0.2f); break;
                case "RS_Can": m = MudArt.Paint(new Color(0.72f, 0.74f, 0.77f), 0.7f); break;
                case "RS_Cardboard": m = MudArt.Paint(new Color(0.72f, 0.55f, 0.35f), 0.05f); break;
                // The plume: see-through glows over a solid crackle, the laser's cyan.
                case "TH_Outer": m = MudArt.Clear(new Color(0.15f, 0.55f, 1f, 0.28f), 1.5f); break;
                case "TH_Core": m = MudArt.Clear(new Color(0.45f, 0.88f, 1f, 0.8f), 2.2f); break;
                case "TH_Diamond": m = MudArt.Clear(new Color(0.3f, 0.8f, 1f, 0.5f), 2f); break;
                case "TH_Flare": m = MudArt.Clear(new Color(0.3f, 0.8f, 1f, 0.55f), 2f); break;
                case "TH_Arc": m = MudArt.Glow(new Color(0.55f, 0.95f, 1f), 3.5f); break;
                default: return null;
            }
            materials[key] = m;
            return m;
        }

        /// <summary>
        /// The repaired ship under a root named <see cref="RootName"/> whose axes are the hull's (x starboard, y up,
        /// z the nose; its origin the wreck's Hull origin), under <paramref name="parent"/> if given. Clutter on.
        /// Null if the model is missing.
        /// </summary>
        public static Transform LoadShip(Transform parent = null)
        {
            Transform root = Load(ShipName, parent, ModelTurn);
            if (root != null) root.name = RootName;
            return root;
        }

        /// <summary>One thruster plume: +Z out of the nozzle, 1 m across, 4 m long. Null if the model is missing.</summary>
        public static Transform LoadPlume(Transform parent = null)
        {
            Transform root = Load(ThrusterName, parent, Quaternion.identity);
            if (root == null) return null;
            foreach (Renderer r in root.GetComponentsInChildren<Renderer>(true))
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return root;
        }

        private static Transform Load(string name, Transform parent, Quaternion turn)
        {
            var model = Resources.Load<GameObject>("SignalLostModels/" + name);
            if (model == null)
            {
                Debug.LogWarning($"[ShipModels] Resources/SignalLostModels/{name} is missing: run tools/blender/repaired_ship.py.");
                return null;
            }
            var root = new GameObject(name).transform;
            if (parent != null) root.SetParent(parent, false);
            GameObject copy = Object.Instantiate(model, root);
            copy.name = name + " Model";
            copy.transform.localPosition = Vector3.zero;
            copy.transform.localRotation = turn;
            copy.transform.localScale = Vector3.one;
            foreach (Renderer r in copy.GetComponentsInChildren<Renderer>(true))
            {
                Material[] list = r.sharedMaterials;
                for (int i = 0; i < list.Length; i++)
                    if (list[i] != null) list[i] = MaterialFor(list[i].name) ?? list[i];
                r.sharedMaterials = list;
            }
            return root;
        }

        /// <summary>Shows or hides the bottles and fast food (the opening's mess; gone after the crabs' clean-up).</summary>
        public static void SetClutter(Transform ship, bool on)
        {
            Transform clutter = Part(ship, "Clutter");
            if (clutter != null) clutter.gameObject.SetActive(on);
        }

        /// <summary>One of the ship's parts by its Blender name ("Hull Shell", "Cockpit", "Clutter", ...).</summary>
        public static Transform Part(Transform ship, string part)
        {
            if (ship == null) return null;
            foreach (Transform t in ship.GetComponentsInChildren<Transform>(true))
                if (t.name.EndsWith(" " + part)) return t;
            return null;
        }

        /// <summary>A named empty on the ship ("Pilot Eye", "Dashcam", "Thruster Main L", ...), or null.</summary>
        public static Transform Socket(Transform ship, string name)
        {
            if (ship == null) return null;
            foreach (Transform t in ship.GetComponentsInChildren<Transform>(true))
                if (t.name == name) return t;
            return null;
        }

        /// <summary>
        /// The cab camera's spot (12-06 playtest: the dashcam up on the canopy looked down past the hat brim and was too
        /// tight): just over the dash, level with the face of someone standing at the controls, off to the left.
        /// </summary>
        public static Vector3 CabCamera(Transform ship) =>
            ship != null ? ship.TransformPoint(new Vector3(-0.42f, 3.72f, 8.2f)) : Vector3.zero;

        /// <summary>The repaired ship somewhere under <paramref name="any"/> (a ship prefab, a flying copy), or null.</summary>
        public static Transform Find(Transform any)
        {
            if (any == null) return null;
            if (any.name == RootName) return any;
            foreach (Transform t in any.GetComponentsInChildren<Transform>(true))
                if (t.name == RootName) return t;
            return null;
        }
    }
}
