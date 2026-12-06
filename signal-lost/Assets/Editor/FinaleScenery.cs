using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace SignalLost.Editor
{
    /// <summary>
    /// The Wasteland's look, part two (Adam, 12-06 overnight: "retexture the ground ... add rocks and structures for
    /// more character"). Made in Blender by tools/blender/wasteland_kit.py:
    /// <list type="bullet">
    /// <item>Ground textures: tileable grey detail maps (ash, cracked earth, scorch, rock strata, sand ripples, dead
    /// grass) multiplied with each ground colour, on world-space UVs so they line up across the island.</item>
    /// <item>Landmarks: rock spires, a mesa, a snapped arch, boulder piles, and the ruins of whoever lived here: a bent
    /// radio mast, a blown-in bunker, a line of snapped pylons, a burnt shack, ruptured fuel tanks, and the bleached
    /// ribs of something huge washed up on the beach. All placed clear of the arena, the wreck, the camp, the dock
    /// and the walk between them.</item>
    /// </list>
    /// </summary>
    internal static partial class FinaleBuilder
    {
        private const string ModelFolder = Folder + "/Models";
        private const string TextureFolder = Folder + "/Textures";
        /// <summary>Metres of ground one repeat of a ground texture covers.</summary>
        private const float TextureMetres = 9f;

        // ---------- Ground textures ----------

        /// <summary>The Blender detail map for a ground colour, and its average brightness (the colour is lifted by it).</summary>
        private static (string name, float mean) GroundTexture(Color color)
        {
            if (color == Ash || color == AshDark) return ("Ash", 0.8f);
            if (color == Cracked) return ("Cracked", 0.82f);
            if (color == DeadGrass) return ("Grass", 0.78f);
            if (color == Scorched) return ("Scorch", 0.66f);
            if (color == Rock) return ("Rock", 0.79f);
            if (color == Sand || color == Seabed) return ("Sand", 0.86f);
            return (null, 1f);
        }

        /// <summary>Puts the detail map on a ground material (keeping its colour, on average, what it was).</summary>
        private static void TextureGround(Material material, Color color)
        {
            (string name, float mean) = GroundTexture(color);
            if (name == null) return;
            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(TextureFolder + "/WastelandGround_" + name + ".png");
            if (texture == null)
            {
                Debug.LogWarning($"[FinaleBuilder] {TextureFolder}/WastelandGround_{name}.png is missing: run tools/blender/wasteland_kit.py.");
                return;
            }
            material.SetTexture("_BaseMap", texture);
            material.SetTextureScale("_BaseMap", Vector2.one / TextureMetres);
            material.mainTexture = texture;
            material.mainTextureScale = Vector2.one / TextureMetres;
            material.SetColor("_BaseColor", new Color(Mathf.Min(1f, color.r / mean), Mathf.Min(1f, color.g / mean), Mathf.Min(1f, color.b / mean)));
        }

        /// <summary>World-space UVs (metres; the material scales them), so the ground textures run on across facets.</summary>
        private static Mesh WithGroundUvs(Mesh mesh)
        {
            Vector3[] vertices = mesh.vertices;
            var uvs = new Vector2[vertices.Length];
            for (int i = 0; i < vertices.Length; i++) uvs[i] = new Vector2(vertices[i].x, vertices[i].z);
            mesh.uv = uvs;
            return mesh;
        }

        // ---------- Landmarks ----------

        private static readonly Dictionary<string, (Color color, float smoothness)> LandmarkColours = new Dictionary<string, (Color, float)>
        {
            ["WL_Rock"] = (new Color(0.46f, 0.44f, 0.41f), 0.05f),
            ["WL_RockDark"] = (new Color(0.32f, 0.3f, 0.29f), 0.05f),
            ["WL_RockBand"] = (new Color(0.59f, 0.5f, 0.4f), 0.05f),
            ["WL_Char"] = (new Color(0.16f, 0.14f, 0.13f), 0.05f),
            ["WL_Concrete"] = (new Color(0.59f, 0.57f, 0.54f), 0.05f),
            ["WL_ConcreteDark"] = (new Color(0.39f, 0.38f, 0.36f), 0.05f),
            ["WL_Rust"] = (new Color(0.55f, 0.29f, 0.16f), 0.2f),
            ["WL_Metal"] = (new Color(0.38f, 0.39f, 0.41f), 0.35f),
            ["WL_Plank"] = (new Color(0.36f, 0.27f, 0.2f), 0.05f),
            ["WL_Bone"] = (new Color(0.84f, 0.8f, 0.7f), 0.15f),
            ["WL_Ember"] = (new Color(1f, 0.47f, 0.16f), 0.3f),
            ["WL_Paint"] = (new Color(0.75f, 0.59f, 0.24f), 0.15f),
        };

        private static readonly Dictionary<string, Material> landmarkMaterials = new Dictionary<string, Material>();

        private static Material LandmarkMaterial(string key)
        {
            if (landmarkMaterials.TryGetValue(key, out Material cached) && cached != null) return cached;
            (Color color, float smoothness) look = LandmarkColours.TryGetValue(key, out var found) ? found : (Color.magenta, 0f);
            string path = Folder + "/Materials/" + key.Replace("WL_", "Wasteland") + ".mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(material, path);
            }
            material.SetColor("_BaseColor", look.color);
            material.SetFloat("_Smoothness", look.smoothness);
            material.SetFloat("_Cull", 0f); // both sides: thin pieces (planks, petals, the dish) show from behind
            material.doubleSidedGI = true;
            if (key == "WL_Ember")
            {
                material.EnableKeyword("_EMISSION");
                material.SetColor("_EmissionColor", look.color * 2.5f);
                material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            }
            EditorUtility.SetDirty(material);
            landmarkMaterials[key] = material;
            return material;
        }

        /// <summary>Places one Blender landmark, origin at the middle of its footprint, sunk a little so it sits in the ground.</summary>
        private static GameObject Landmark(string model, Transform parent, Vector2 at, float yaw, float scale, float sink = 0.3f)
        {
            string path = ModelFolder + "/" + model + ".fbx";
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (asset == null) throw new InvalidOperationException($"{path} is missing. Run tools/blender/wasteland_kit.py.");
            var filter = asset.GetComponentInChildren<MeshFilter>();
            Material[] source = asset.GetComponentInChildren<MeshRenderer>().sharedMaterials;
            var materials = new Material[source.Length];
            for (int i = 0; i < source.Length; i++) materials[i] = LandmarkMaterial(source[i] != null ? source[i].name : "WL_Rock");

            // Sit it on the lowest ground under its footprint, so no edge floats on a slope.
            Bounds b = filter.sharedMesh.bounds;
            float lowest = Height(at.x, at.y);
            Quaternion turn = Quaternion.Euler(0f, yaw, 0f);
            for (int i = 0; i < 4; i++)
            {
                Vector3 corner = turn * new Vector3((i & 1) == 0 ? b.min.x : b.max.x, 0f, (i & 2) == 0 ? b.min.z : b.max.z) * scale;
                lowest = Mathf.Min(lowest, Height(at.x + corner.x, at.y + corner.z));
            }
            var go = new GameObject(model.Replace("Wasteland", ""));
            go.transform.SetParent(parent, false);
            go.transform.SetPositionAndRotation(new Vector3(at.x, lowest - sink, at.y), turn);
            go.transform.localScale = Vector3.one * scale;
            go.AddComponent<MeshFilter>().sharedMesh = filter.sharedMesh;
            go.AddComponent<MeshRenderer>().sharedMaterials = materials;
            go.AddComponent<MeshCollider>().sharedMesh = filter.sharedMesh;
            go.isStatic = true;
            return go;
        }

        /// <summary>
        /// Finds a free spot near a wanted bearing and distance from the island's middle: on land, off the paths, clear of
        /// what's already placed, and not too steep. Tries further round and in and out until one fits.
        /// </summary>
        private static bool FreeSpot(float bearing, float distance, float radius, List<Vector3> clear, out Vector2 spot)
        {
            for (int ring = 0; ring < 6; ring++)
                for (int k = 0; k < 12; k++)
                {
                    float a = (bearing + (k % 2 == 0 ? 1 : -1) * (k / 2) * 6f) * Mathf.Deg2Rad;
                    float r = distance + (ring % 2 == 0 ? 1 : -1) * (ring / 2) * 7f;
                    Vector2 p = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r;
                    if (p.magnitude > TutorialLevelBuilder.PlayRadius - radius * 0.5f) continue;
                    if (BlockedBy(p, radius, clear) || OnWalk(p, radius)) continue;
                    float h = Height(p.x, p.y);
                    if (h < SeaLevel + 1.2f) continue;
                    float rise = 0f;
                    for (int i = 0; i < 4; i++)
                    {
                        float ang = i * Mathf.PI * 0.5f;
                        rise = Mathf.Max(rise, Mathf.Abs(Height(p.x + Mathf.Cos(ang) * radius, p.y + Mathf.Sin(ang) * radius) - h));
                    }
                    if (rise > radius * 0.6f + 1.5f) continue;
                    spot = p;
                    return true;
                }
            spot = default;
            return false;
        }

        private static bool BlockedBy(Vector2 p, float radius, List<Vector3> clear)
        {
            foreach (Vector3 c in clear)
                if (Vector2.Distance(p, new Vector2(c.x, c.y)) < c.z + radius) return true;
            return false;
        }

        /// <summary>The walk the story takes: dock, camp, arena and wreck (kept open, landmarks or no).</summary>
        private static bool OnWalk(Vector2 p, float radius)
        {
            Vector2[] walk = { TutorialLevelBuilder.DockStart, TutorialLevelBuilder.Camp, PlayerStart, ArenaCentre, TutorialLevelBuilder.Ship };
            for (int i = 0; i < walk.Length - 1; i++)
            {
                Vector2 a = walk[i], b = walk[i + 1], ab = b - a;
                float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / Mathf.Max(0.01f, ab.sqrMagnitude));
                if (Vector2.Distance(p, a + ab * t) < radius + 7f) return true;
            }
            return false;
        }

        private static void BuildLandmarks(Transform level, List<Vector3> clear, System.Random random)
        {
            var root = new GameObject("Landmarks").transform;
            root.SetParent(level, false);
            // (model, bearing in degrees from +X counter-clockwise, distance from the middle, footprint radius, scale)
            (string model, float bearing, float distance, float radius, float scale)[] plan =
            {
                // Rock: the spire field on the north side, the mesa to the north-west, the snapped arch to the east.
                ("WastelandMesa", 128f, 82f, 10f, 1.2f),
                ("WastelandSpireA", 70f, 88f, 4f, 1.3f), ("WastelandSpireB", 78f, 80f, 3.5f, 1.1f), ("WastelandSpireA", 86f, 94f, 4f, 0.9f),
                ("WastelandSpireB", 96f, 86f, 3.5f, 1.4f), ("WastelandSpireA", 160f, 70f, 4f, 1.1f), ("WastelandSpireB", 300f, 92f, 3.5f, 1.2f),
                ("WastelandArch", 8f, 80f, 7f, 1.25f),
                ("WastelandBoulders", 40f, 60f, 4f, 1f), ("WastelandBoulders", 150f, 52f, 4f, 1.2f), ("WastelandBoulders", 250f, 70f, 4f, 1.1f),
                ("WastelandBoulders", 330f, 66f, 4f, 0.9f), ("WastelandBoulders", 205f, 96f, 4f, 1.3f),
                // The ruins: the radio mast and shack were the camp's neighbours, the bunker looks out west, the pylons
                // march across the north-east, the tanks sit east of the wreck, and the ribs lie on the north beach.
                ("WastelandRadioMast", 232f, 58f, 4f, 1f), ("WastelandShack", 248f, 74f, 4f, 1f),
                ("WastelandBunker", 180f, 88f, 7f, 1f),
                ("WastelandPylon", 35f, 96f, 5f, 1f), ("WastelandPylon", 48f, 78f, 5f, 1f), ("WastelandPylon", 58f, 60f, 5f, 1f),
                ("WastelandFuelTanks", 18f, 50f, 5f, 1f),
                ("WastelandRibcage", 318f, 84f, 9f, 1.1f),
            };
            int placed = 0;
            foreach ((string model, float bearing, float distance, float radius, float scale) in plan)
            {
                if (!FreeSpot(bearing, distance, radius * scale, clear, out Vector2 at))
                {
                    Debug.LogWarning($"[FinaleBuilder] No room for {model} near {bearing} degrees, {distance} m.");
                    continue;
                }
                float yaw = model == "WastelandPylon" ? 128f + Range(random, -6f, 6f) : Range(random, 0f, 360f);
                if (model == "WastelandRibcage") yaw = -bearing; // lying along the shore
                Landmark(model, root, at, yaw, scale, model.Contains("Spire") || model.Contains("Mesa") || model.Contains("Arch") ? 0.6f : 0.25f);
                clear.Add(new Vector3(at.x, at.y, radius * scale + 1.5f));
                placed++;
            }
            Debug.Log($"[FinaleBuilder] Placed {placed} / {plan.Length} landmarks.");
        }
    }
}
