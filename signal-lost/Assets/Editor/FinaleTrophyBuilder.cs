using System.IO;
using UnityEditor;
using UnityEngine;

namespace SignalLost.Editor
{
    /// <summary>
    /// Builds Cavendish's trophy for the camp stands (12-06, the ending rework; docs/trophy-stands.md): his white flag,
    /// planted at a jaunty angle in a little brass base, scorched at one corner. Saved to
    /// <c>Resources/SignalLost/Trophies/cavendish_white_flag.prefab</c>, where <c>Trophy.LoadModel</c> finds it.
    /// </summary>
    internal static class FinaleTrophyBuilder
    {
        private const string TrophyId = "cavendish_white_flag";
        private const string TrophyFolder = "Assets/Resources/SignalLost/Trophies";
        private const string MaterialFolder = "Assets/Prefabs/Items/Trophies/Materials";

        [MenuItem("Signal Lost/Finale/Build Cavendish's Flag Trophy")]
        public static void Build()
        {
            EnsureFolder(MaterialFolder);
            Material cloth = Lit("TrophyFlagCloth", new Color(0.95f, 0.94f, 0.9f), 0f, 0.15f);
            Material scorch = Lit("TrophyFlagScorch", new Color(0.16f, 0.13f, 0.11f), 0f, 0.1f);
            Material pole = Lit("TrophyFlagPole", new Color(0.45f, 0.32f, 0.2f), 0f, 0.3f);
            Material brass = Lit("TrophyFlagBrass", new Color(0.78f, 0.6f, 0.26f), 0.8f, 0.6f);

            var root = new GameObject(TrophyId);
            var model = new GameObject("Cavendish's White Flag").transform;
            model.SetParent(root.transform, false);

            Part(model, PrimitiveType.Cylinder, "Base", brass, new Vector3(0f, 0.02f, 0f), Quaternion.identity, new Vector3(0.22f, 0.02f, 0.22f));
            // The pole leans a little, as if stuck in the ground in a hurry.
            var lean = new GameObject("Pole").transform;
            lean.SetParent(model, false);
            lean.localPosition = new Vector3(0f, 0.04f, 0f);
            lean.localRotation = Quaternion.Euler(0f, 0f, -8f);
            Part(lean, PrimitiveType.Cylinder, "Shaft", pole, new Vector3(0f, 0.31f, 0f), Quaternion.identity, new Vector3(0.025f, 0.31f, 0.025f));
            Part(lean, PrimitiveType.Sphere, "Finial", brass, new Vector3(0f, 0.64f, 0f), Quaternion.identity, Vector3.one * 0.045f);
            // The cloth: three panels at angles, so it reads as flapping.
            float x = 0.015f;
            float[] turns = { 14f, -12f, 10f };
            for (int i = 0; i < turns.Length; i++)
            {
                const float width = 0.11f;
                var panel = new GameObject("Cloth " + (i + 1)).transform;
                panel.SetParent(lean, false);
                panel.localPosition = new Vector3(x, 0.5f - i * 0.006f, 0f);
                panel.localRotation = Quaternion.Euler(0f, turns[i], 0f);
                Part(panel, PrimitiveType.Cube, "Panel", cloth, new Vector3(width * 0.5f, 0f, 0f), Quaternion.identity, new Vector3(width, 0.2f - i * 0.012f, 0.006f));
                if (i == turns.Length - 1)
                    Part(panel, PrimitiveType.Cube, "Scorch", scorch, new Vector3(width * 0.72f, -0.05f, 0f), Quaternion.Euler(0f, 0f, 20f), new Vector3(0.05f, 0.06f, 0.008f));
                x += width * Mathf.Cos(turns[i] * Mathf.Deg2Rad);
            }
            model.localScale = Vector3.one * 1.3f;

            PrefabUtility.SaveAsPrefabAsset(root, TrophyFolder + "/" + TrophyId + ".prefab");
            Object.DestroyImmediate(root);
            AssetDatabase.SaveAssets();
            Debug.Log("Built " + TrophyFolder + "/" + TrophyId + ".prefab");
        }

        private static void Part(Transform parent, PrimitiveType shape, string name, Material material, Vector3 position, Quaternion rotation, Vector3 scale)
        {
            GameObject part = GameObject.CreatePrimitive(shape);
            Object.DestroyImmediate(part.GetComponent<Collider>());
            part.name = name;
            part.transform.SetParent(parent, false);
            part.transform.localPosition = position;
            part.transform.localRotation = rotation;
            part.transform.localScale = scale;
            part.GetComponent<MeshRenderer>().sharedMaterial = material;
        }

        private static Material Lit(string name, Color color, float metallic, float smoothness)
        {
            string path = MaterialFolder + "/" + name + ".mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = name };
                AssetDatabase.CreateAsset(material, path);
            }
            material.SetColor("_BaseColor", color);
            material.SetFloat("_Metallic", metallic);
            material.SetFloat("_Smoothness", smoothness);
            EditorUtility.SetDirty(material);
            return material;
        }

        private static void EnsureFolder(string folder)
        {
            if (AssetDatabase.IsValidFolder(folder)) return;
            string parent = Path.GetDirectoryName(folder)?.Replace('\\', '/');
            if (!string.IsNullOrEmpty(parent)) EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(folder));
        }
    }
}
