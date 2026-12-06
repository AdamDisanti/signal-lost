using System;
using System.Collections.Generic;
using UnityEngine;

namespace SignalLost.Mudlands
{
    /// <summary>
    /// The Mudlands characters rebuilt in Blender (12-05, tools/blender/mudlands_characters.py, docs/mudlands.md
    /// "Characters rebuilt in Blender"). Each character is one FBX in Resources/SignalLost/MudCharacters holding a mesh
    /// per <see cref="MudArt"/> mesh key ("otter_body", "otter_arm", ...), built in the frame of the part that shows it,
    /// with a palette json beside it naming each material's colour and glow. <see cref="MudArt.Cached"/> asks here
    /// first and builds the old code mesh when a key isn't here, so the models keep their pivots, names and code
    /// animation, characters can move over one at a time, and nothing breaks without the files.
    /// Materials come from <see cref="MudArt.Paint"/> and <see cref="MudArt.Glow"/>, so they light like the rest of
    /// the Mudlands (the FBX's own imported materials are only matched by name).
    /// </summary>
    public static class MudLibrary
    {
        public const string Folder = "SignalLost/MudCharacters";

        private static Dictionary<string, (Mesh mesh, Material[] materials)> meshes;
        private static bool enabled = true;

        /// <summary>Off: every model built from now on uses the code meshes again (the debug comparison).</summary>
        public static bool Enabled
        {
            get => enabled;
            set
            {
                if (enabled == value) return;
                enabled = value;
                MudArt.ForgetMeshes();
            }
        }

        /// <summary>How many Blender meshes were found (0 until the first lookup).</summary>
        public static int Count => meshes?.Count ?? 0;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            meshes = null;
            enabled = true;
        }

        [Serializable]
        private class Palette
        {
            public string character;
            public Entry[] materials;
        }

        [Serializable]
        private class Entry
        {
            public string name;
            public string key;
            public float[] color;
            public float glow;
        }

        /// <summary>The Blender mesh and materials for a mesh key, if a character model has one.</summary>
        public static bool TryGet(string key, out Mesh mesh, out Material[] materials)
        {
            mesh = null;
            materials = null;
            if (!enabled || string.IsNullOrEmpty(key)) return false;
            if (meshes == null) Load();
            if (!meshes.TryGetValue(key, out var found) || found.mesh == null) return false;
            mesh = found.mesh;
            materials = found.materials;
            return true;
        }

        private static void Load()
        {
            meshes = new Dictionary<string, (Mesh, Material[])>();
            foreach (GameObject model in Resources.LoadAll<GameObject>(Folder))
            {
                var looks = new Dictionary<string, Entry>();
                var palette = Resources.Load<TextAsset>(Folder + "/" + model.name + "Palette");
                if (palette != null)
                {
                    Palette parsed = JsonUtility.FromJson<Palette>(palette.text);
                    if (parsed?.materials != null)
                        foreach (Entry entry in parsed.materials)
                            if (entry != null && !string.IsNullOrEmpty(entry.name)) looks[entry.name] = entry;
                }
                else
                {
                    Debug.LogWarning($"Mudlands: {model.name} has no {model.name}Palette.json in Resources/{Folder}; using its imported materials.");
                }
                foreach (MeshFilter filter in model.GetComponentsInChildren<MeshFilter>(true))
                {
                    var renderer = filter.GetComponent<MeshRenderer>();
                    if (filter.sharedMesh == null || renderer == null) continue;
                    string key = filter.gameObject.name;
                    if (meshes.ContainsKey(key))
                    {
                        Debug.LogWarning($"Mudlands: mesh key '{key}' is in two Blender models; keeping the first.");
                        continue;
                    }
                    Material[] imported = renderer.sharedMaterials;
                    var materials = new Material[imported.Length];
                    for (int i = 0; i < imported.Length; i++) materials[i] = Look(imported[i], looks);
                    meshes[key] = (filter.sharedMesh, materials);
                }
            }
        }

        private static Material Look(Material imported, Dictionary<string, Entry> looks)
        {
            if (imported == null) return MudArt.Paint(Color.magenta);
            if (!looks.TryGetValue(imported.name, out Entry entry) || entry.color == null || entry.color.Length < 3) return imported;
            var color = new Color(entry.color[0], entry.color[1], entry.color[2]);
            return entry.glow > 0f ? MudArt.Glow(color, entry.glow) : MudArt.Paint(color);
        }
    }
}
