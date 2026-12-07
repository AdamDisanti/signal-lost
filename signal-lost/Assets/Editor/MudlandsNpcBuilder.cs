using System.Collections.Generic;
using System.Linq;
using SignalLost.NPC;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace SignalLost.Editor
{
    /// <summary>
    /// Prefabs for the Mudlands' locals (12-06): Speedy, the chimpanzee clerk at the Bayou DMV who takes the written test.
    /// His model comes from tools/blender/mud_speedy.py (built in Blender through the Blender MCP), split into the parts
    /// that move; built the same way as the desert locals (<see cref="DesertNpcBuilder"/>): faced to +Z, stood on his
    /// feet, the project's own URP materials by name, <see cref="NpcActor"/> (<see cref="NpcActor.Role.Local"/>), a speech
    /// bubble and <see cref="LocalIdle"/>. MudlandsBuilder builds him when it rebuilds the level.
    /// </summary>
    public static class MudlandsNpcBuilder
    {
        public const string Folder = "Assets/Prefabs/NPC/Mudlands";
        private const string MaterialFolder = Folder + "/Materials";

        public sealed class Spec
        {
            public string Key, Name;
            public string[] SmallTalk;
        }

        public static readonly Spec Speedy = new Spec
        {
            Key = "Speedy", Name = "Speedy",
            SmallTalk = new[]
            {
                "We're closed. We're always closed. Except when we're open.",
                "Take a number. No, not that one. Different number.",
                "Twenty-two years at this window. They call me Speedy. Nobody remembers why."
            }
        };

        public static string PrefabPath(Spec spec) => $"{Folder}/Mud{spec.Key}.prefab";

        private static readonly Dictionary<string, (Color colour, float smooth, float metal, float glow)> Looks = new Dictionary<string, (Color, float, float, float)>
        {
            ["SpeedyFur"] = (Rgb(58, 44, 38), 0.15f, 0f, 0f), ["SpeedyFurDark"] = (Rgb(36, 28, 26), 0.15f, 0f, 0f),
            ["SpeedySkin"] = (Rgb(218, 172, 136), 0.2f, 0f, 0f), ["SpeedySkinDark"] = (Rgb(168, 120, 92), 0.2f, 0f, 0f),
            ["SpeedyShirt"] = (Rgb(232, 232, 220), 0.15f, 0f, 0f), ["SpeedyTie"] = (Rgb(156, 44, 48), 0.3f, 0f, 0f),
            ["SpeedyPants"] = (Rgb(58, 66, 96), 0.15f, 0f, 0f), ["SpeedyBelt"] = (Rgb(40, 32, 28), 0.35f, 0f, 0f),
            ["SpeedyVisor"] = (Rgb(70, 190, 110), 0.7f, 0f, 0.25f), ["SpeedyVisorBand"] = (Rgb(36, 96, 60), 0.3f, 0f, 0f),
            ["SpeedyBadge"] = (Rgb(232, 192, 70), 0.65f, 0.6f, 0f), ["SpeedyStamp"] = (Rgb(132, 88, 56), 0.25f, 0f, 0f),
            ["SpeedyInk"] = (Rgb(150, 36, 46), 0.4f, 0f, 0f), ["SpeedyPencil"] = (Rgb(246, 196, 50), 0.3f, 0f, 0f),
            ["NpcEye"] = (Rgb(16, 14, 14), 0.85f, 0f, 0f), ["NpcShine"] = (Rgb(255, 255, 255), 0.9f, 0f, 1.2f),
        };

        private static Color Rgb(int r, int g, int b) => new Color(r / 255f, g / 255f, b / 255f, 1f);

        [MenuItem("Signal Lost/NPC/Build Mudlands Locals")]
        public static void BuildAll()
        {
            Build(Speedy);
            AssetDatabase.SaveAssets();
        }

        public static GameObject Build(Spec spec)
        {
            string modelPath = $"{Folder}/Models/Mud{spec.Key}.fbx";
            var importer = (ModelImporter)AssetImporter.GetAtPath(modelPath);
            if (importer == null) throw new System.Exception("Missing " + modelPath + ": run tools/blender/mud_speedy.py in Blender first.");
            if (importer.importAnimation || importer.animationType != ModelImporterAnimationType.None)
            {
                importer.importAnimation = false;
                importer.importCameras = false;
                importer.importLights = false;
                importer.animationType = ModelImporterAnimationType.None;
                importer.SaveAndReimport();
            }

            var model = AssetDatabase.LoadAssetAtPath<GameObject>(modelPath);
            var root = new GameObject(spec.Name);
            var body = new GameObject("Model").transform;
            body.SetParent(root.transform, false);
            foreach (MeshRenderer source in model.GetComponentsInChildren<MeshRenderer>(true))
            {
                var piece = new GameObject(source.name).transform;
                piece.SetParent(body, false);
                piece.localPosition = source.transform.localPosition;
                piece.localRotation = source.transform.localRotation;
                piece.localScale = source.transform.localScale;
                piece.gameObject.AddComponent<MeshFilter>().sharedMesh = source.GetComponent<MeshFilter>().sharedMesh;
                var renderer = piece.gameObject.AddComponent<MeshRenderer>();
                renderer.sharedMaterials = source.sharedMaterials.Select(m => Material(m != null ? m.name : "NpcEye")).ToArray();
                renderer.shadowCastingMode = ShadowCastingMode.On;
            }
            Transform Part(string suffix) => body.Find(spec.Key + suffix);

            // Face +Z, stand on the ground, centred. The front is where the face sticks out from the neck (the head's
            // pivot): Speedy's clipboard and stamp stick out in front too, so the whole body's centre isn't reliable.
            Transform head = Part("Head") ?? throw new System.Exception(spec.Key + " has no head part.");
            Vector3 forward = Vector3.ProjectOnPlane(head.GetComponent<MeshRenderer>().bounds.center - head.position, Vector3.up);
            if (forward.sqrMagnitude < 1e-4f) forward = Vector3.forward;
            body.localRotation = Quaternion.FromToRotation(forward.normalized, Vector3.forward) * body.localRotation;
            Bounds bounds = Bounds(body);
            body.localPosition = new Vector3(-bounds.center.x, -bounds.min.y, -bounds.center.z);
            bounds = Bounds(body);

            var idle = new SerializedObject(root.AddComponent<LocalIdle>());
            idle.FindProperty("head").objectReferenceValue = head;
            idle.FindProperty("body").objectReferenceValue = Part("Body");
            idle.FindProperty("wings").boolValue = false;
            var limbs = new List<Transform>();
            foreach (string limb in new[] { "ArmL", "ArmR" })
                if (Part(limb) != null) limbs.Add(Part(limb));
            SerializedProperty limbList = idle.FindProperty("limbs");
            limbList.arraySize = limbs.Count;
            for (int i = 0; i < limbs.Count; i++) limbList.GetArrayElementAtIndex(i).objectReferenceValue = limbs[i];
            idle.ApplyModifiedPropertiesWithoutUndo();

            var collider = root.AddComponent<CapsuleCollider>();
            collider.center = bounds.center;
            collider.height = bounds.size.y;
            collider.radius = Mathf.Max(0.3f, Mathf.Min(bounds.size.x, bounds.size.z) * 0.45f);

            var actor = new SerializedObject(root.AddComponent<NpcActor>());
            actor.FindProperty("role").enumValueIndex = (int)NpcActor.Role.Local;
            actor.FindProperty("displayName").stringValue = spec.Name;
            SerializedProperty talk = actor.FindProperty("smallTalk");
            talk.arraySize = spec.SmallTalk.Length;
            for (int i = 0; i < spec.SmallTalk.Length; i++) talk.GetArrayElementAtIndex(i).stringValue = spec.SmallTalk[i];
            actor.ApplyModifiedPropertiesWithoutUndo();

            var voice = new GameObject(spec.Name + " Dialogue");
            voice.transform.SetParent(root.transform, false);
            voice.transform.localPosition = new Vector3(0f, bounds.max.y + 0.4f, 0f);
            var dialogue = new SerializedObject(voice.AddComponent<NpcDialogue>());
            dialogue.FindProperty("speaker").stringValue = spec.Name;
            dialogue.ApplyModifiedPropertiesWithoutUndo();
            root.AddComponent<Scanner.QuestSignalSource>().enabled = false;

            EnsureFolder(Folder);
            GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath(spec));
            Object.DestroyImmediate(root);
            Debug.Log($"MUDLANDS_NPC built {PrefabPath(spec)}: {bounds.size.x:0.00} x {bounds.size.y:0.00} x {bounds.size.z:0.00} m");
            return saved;
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = System.IO.Path.GetDirectoryName(path).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, System.IO.Path.GetFileName(path));
        }

        private static Bounds Bounds(Transform root)
        {
            var renderers = root.GetComponentsInChildren<MeshRenderer>();
            Bounds b = renderers[0].bounds;
            foreach (MeshRenderer r in renderers) b.Encapsulate(r.bounds);
            return b;
        }

        private static Material Material(string name)
        {
            if (!Looks.TryGetValue(name, out var look)) look = (Color.magenta, 0f, 0f, 0f);
            EnsureFolder(MaterialFolder);
            string path = $"{MaterialFolder}/{name}.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(material, path);
            }
            material.SetColor("_BaseColor", look.colour);
            material.SetFloat("_Smoothness", look.smooth);
            material.SetFloat("_Metallic", look.metal);
            if (look.glow > 0f)
            {
                material.EnableKeyword("_EMISSION");
                material.SetColor("_EmissionColor", look.colour * look.glow);
                material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            }
            EditorUtility.SetDirty(material);
            return material;
        }
    }
}
