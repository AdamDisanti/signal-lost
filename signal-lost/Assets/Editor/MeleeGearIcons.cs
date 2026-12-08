using System.Collections.Generic;
using SignalLost.Inventory;
using SignalLost.Melee;
using SignalLost.Mudlands;
using UnityEditor;
using UnityEngine;

namespace SignalLost.Editor
{
    /// <summary>
    /// The Moon Shoes' model and icon (12-07, Lawson), from the code-built shoe in <see cref="MeleeGearModels"/>. The
    /// catalog's model is one right shoe, which the pockets menu's mechanic wears on both feet (mirrored on the left);
    /// the icon is rendered from the pair. <see cref="UpgradeAssetBuilder"/> includes these; the menu item puts them into
    /// the existing ItemCatalog without rebuilding everything else.
    /// </summary>
    internal static class MeleeGearIcons
    {
        private const string Folder = UpgradeAssetBuilder.Folder + "/Melee";
        public const string MoonShoes = "moon_shoes";

        /// <summary>Builds the shoe, the pair and the icon; returns the catalog entries.</summary>
        public static List<ItemCatalog.Entry> Build()
        {
            var entries = new List<ItemCatalog.Entry>();
            if (UpgradeCatalog.Find(MoonShoes) == null) return entries;
            EnsureFolder(Folder + "/Materials");
            GameObject shoe = SavePrefab(MoonShoes, kit => MeleeGearModels.MoonShoe(kit, 1f));
            // The icon: a pair seen three-quarters from the side and a little above, so the glowing bands, the spring
            // and the opening show. The right shoe in front, the left a stride behind and beside it (they never overlap).
            GameObject pair = SavePrefab(MoonShoes + "_pair", kit =>
            {
                MeleeGearModels.MoonShoe(kit, 1f, new Vector3(0.15f, 0f, 0.2f));
                MeleeGearModels.MoonShoe(kit, -1f, new Vector3(-0.15f, 0f, -0.2f));
            });
            // Synchronous shader compilation: with the editor's async default, a URP material whose variant isn't
            // compiled yet draws with a stand-in, and the icon comes out one flat colour.
            bool async = ShaderUtil.allowAsyncCompilation;
            ShaderUtil.allowAsyncCompilation = false;
            Sprite icon;
            try
            {
                // Twice: the first render of a session still comes out one colour, so it only warms the shaders up.
                ItemIconRenderer.Render(pair, Folder + "/" + MoonShoes + ".png", new Vector3(12f, -72f, 0f), 256, 1.15f);
                icon = ItemIconRenderer.Render(pair, Folder + "/" + MoonShoes + ".png", new Vector3(12f, -72f, 0f), 256, 1.15f);
            }
            finally { ShaderUtil.allowAsyncCompilation = async; }
            entries.Add(new ItemCatalog.Entry { id = MoonShoes, model = shoe, icon = icon });
            return entries;
        }

        [MenuItem("Signal Lost/Items/Build Moon Shoes Model and Icon")]
        public static void MergeIntoCatalog()
        {
            List<ItemCatalog.Entry> built = Build();
            var catalog = AssetDatabase.LoadAssetAtPath<ItemCatalog>(UpgradeAssetBuilder.CatalogPath);
            if (catalog == null)
            {
                Debug.LogWarning("No ItemCatalog yet: run Signal Lost > Items > Build Upgrade Assets (it includes the Moon Shoes).");
                return;
            }
            var data = new SerializedObject(catalog);
            SerializedProperty list = data.FindProperty("entries");
            foreach (ItemCatalog.Entry entry in built)
            {
                int index = -1;
                for (int i = 0; i < list.arraySize; i++)
                    if (list.GetArrayElementAtIndex(i).FindPropertyRelative("id").stringValue == entry.id) { index = i; break; }
                if (index < 0) { index = list.arraySize; list.arraySize++; }
                SerializedProperty row = list.GetArrayElementAtIndex(index);
                row.FindPropertyRelative("id").stringValue = entry.id;
                row.FindPropertyRelative("model").objectReferenceValue = entry.model;
                row.FindPropertyRelative("icon").objectReferenceValue = entry.icon;
            }
            data.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.SaveAssets();
            Debug.Log("MOON_SHOES_ASSETS_BUILT " + built.Count);
        }

        private static GameObject SavePrefab(string name, System.Action<MeshKit> build)
        {
            var kit = new MeshKit();
            build(kit);
            Mesh mesh = kit.Build("Upgrade_" + name);
            string meshPath = Folder + "/" + name + "_mesh.asset";
            AssetDatabase.DeleteAsset(meshPath);
            AssetDatabase.CreateAsset(mesh, meshPath);
            var materials = new Material[kit.SubmeshCount];
            for (int i = 0; i < materials.Length; i++)
            {
                (Color color, float glow) = kit.SubmeshLook(i);
                materials[i] = SavedMaterial(color, glow);
            }
            var root = new GameObject(name);
            root.AddComponent<MeshFilter>().sharedMesh = mesh;
            root.AddComponent<MeshRenderer>().sharedMaterials = materials;
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, Folder + "/" + name + ".prefab");
            Object.DestroyImmediate(root);
            return prefab;
        }

        private static Material SavedMaterial(Color color, float glow)
        {
            string path = Folder + "/Materials/" + ColorUtility.ToHtmlStringRGB(color) + (glow > 0f ? "_glow" : "") + ".mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(material, path);
            }
            material.SetColor("_BaseColor", color);
            material.SetFloat("_Smoothness", glow > 0f ? 0.5f : 0.45f);
            material.SetFloat("_Metallic", 0f);
            if (glow > 0f)
            {
                material.EnableKeyword("_EMISSION");
                material.SetColor("_EmissionColor", color * glow);
            }
            EditorUtility.SetDirty(material);
            return material;
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            int slash = path.LastIndexOf('/');
            EnsureFolder(path.Substring(0, slash));
            AssetDatabase.CreateFolder(path.Substring(0, slash), path.Substring(slash + 1));
        }
    }
}
