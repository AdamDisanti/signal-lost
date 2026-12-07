using System.Collections.Generic;
using UnityEngine;

namespace SignalLost.Mudlands
{
    /// <summary>
    /// The car's HUD icon (Christian 12-06: the car's panel should look like the propeller hat's): a 48 px pixel-art
    /// drawing of the island's car (<see cref="CarModel"/>), made the way tools/blender/propeller_hat.py makes the hat's
    /// icon. Each pixel takes the exact colour of the part under it, at one of three shades from a fixed light, with a
    /// dark outline round the silhouette, drawn with hard pixel edges.
    /// <para>
    /// The car is code-built, so the drawing is made at run time, once per style: the car is built inactive (no
    /// lights, nothing runs), its meshes are drawn by a tiny rasteriser here (no camera, layer or scene lighting, so it
    /// looks the same on every island), then it is thrown away.
    /// </para>
    /// </summary>
    public static class CarIcon
    {
        public const int Size = 48;

        private static readonly Dictionary<CarModel.Style, Sprite> Made = new Dictionary<CarModel.Style, Sprite>();

        // As the hat's icon: three shades and its outline colour.
        private static readonly float[] Shades = { 0.68f, 0.88f, 1.08f };
        private static readonly Color32 Outline = new Color(0.1f, 0.09f, 0.16f, 1f);
        // Seen from the front left and above; lit from above, front left.
        private static readonly Quaternion View = Quaternion.LookRotation(new Vector3(0.62f, -0.42f, -0.66f), Vector3.up);
        private static readonly Vector3 Light = new Vector3(-0.45f, 0.8f, 0.4f).normalized;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Made.Clear();

        /// <summary>The icon for a car style (made the first time it is asked for), or null if it can't be drawn.</summary>
        public static Sprite For(CarModel.Style style)
        {
            if (Made.TryGetValue(style, out Sprite sprite) && sprite != null) return sprite;
            Texture2D texture = null;
            try { texture = Draw(style); }
            catch (System.Exception e) { Debug.LogWarning("CarIcon: couldn't draw the " + style + " car's icon: " + e.Message); }
            if (texture == null) return null;
            sprite = Sprite.Create(texture, new Rect(0f, 0f, Size, Size), new Vector2(0.5f, 0.5f), 100f);
            sprite.name = "Car Icon " + style;
            Made[style] = sprite;
            return sprite;
        }

        private struct Tri
        {
            public Vector3 A, B, C;  // view space: x right, y up, z away from the eye
            public Color Color;
            public float Shade;
        }

        private static Texture2D Draw(CarModel.Style style)
        {
            // The car as DrunkCar builds it: the body on its pivot just above the axles, a wheel on each wheel spot.
            var root = new GameObject("Car Icon (drawing)");
            root.SetActive(false);
            var tris = new List<Tri>();
            try
            {
                Transform body = MudArt.Pivot(root.transform, "Body", new Vector3(0f, 0.55f, 0f));
                CarModel.BuildBody(body, style);
                for (int i = 0; i < DrunkCar.WheelSpots.Length; i++)
                    CarModel.Wheel(root.transform, "Wheel " + i, DrunkCar.WheelSpots[i], DrunkCar.WheelSpots[i].x < 0f, style);
                Collect(root.transform, tris);
            }
            finally
            {
                Object.Destroy(root);
            }
            if (tris.Count == 0) return null;

            // Fit the drawing in the square, a pixel clear all round for the outline.
            Vector2 min = new Vector2(float.MaxValue, float.MaxValue), max = new Vector2(float.MinValue, float.MinValue);
            foreach (Tri t in tris)
            {
                min = Vector2.Min(min, Vector2.Min(t.A, Vector2.Min(t.B, t.C)));
                max = Vector2.Max(max, Vector2.Max(t.A, Vector2.Max(t.B, t.C)));
            }
            const float Room = Size - 4f;
            float scale = Room / Mathf.Max(max.x - min.x, max.y - min.y, 0.001f);
            Vector2 offset = new Vector2(Size, Size) * 0.5f - (min + max) * 0.5f * scale;

            var colour = new Color32[Size * Size];
            var depth = new float[Size * Size];
            for (int i = 0; i < depth.Length; i++) depth[i] = float.MaxValue;
            var solid = new bool[Size * Size];
            foreach (Tri t in tris) Fill(t, scale, offset, colour, depth, solid);

            // Drop lone pixels (a thin part seen edge on), then outline the silhouette.
            var keep = new bool[solid.Length];
            for (int y = 0; y < Size; y++)
                for (int x = 0; x < Size; x++)
                    keep[y * Size + x] = solid[y * Size + x] &&
                        (Solid(solid, x - 1, y) || Solid(solid, x + 1, y) || Solid(solid, x, y - 1) || Solid(solid, x, y + 1));
            var pixels = new Color32[Size * Size];
            for (int y = 0; y < Size; y++)
                for (int x = 0; x < Size; x++)
                {
                    int i = y * Size + x;
                    if (keep[i]) pixels[i] = colour[i];
                    else if (Solid(keep, x - 1, y) || Solid(keep, x + 1, y) || Solid(keep, x, y - 1) || Solid(keep, x, y + 1)) pixels[i] = Outline;
                    else pixels[i] = new Color32(0, 0, 0, 0);
                }

            var texture = new Texture2D(Size, Size, TextureFormat.RGBA32, false)
            {
                name = "Car Icon " + style,
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp
            };
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            return texture;
        }

        private static bool Solid(bool[] solid, int x, int y) => x >= 0 && y >= 0 && x < Size && y < Size && solid[y * Size + x];

        // Every opaque mesh under the car, in view space, with its part's colour and the shade its face gets.
        private static void Collect(Transform root, List<Tri> tris)
        {
            Matrix4x4 toView = Matrix4x4.Rotate(Quaternion.Inverse(View)) * root.worldToLocalMatrix;
            foreach (MeshFilter filter in root.GetComponentsInChildren<MeshFilter>(true))
            {
                Mesh mesh = filter.sharedMesh;
                if (mesh == null || !mesh.isReadable || !filter.TryGetComponent(out MeshRenderer renderer)) continue;
                Material[] materials = renderer.sharedMaterials;
                Matrix4x4 toRoot = root.worldToLocalMatrix * filter.transform.localToWorldMatrix;
                Matrix4x4 local = toView * filter.transform.localToWorldMatrix;
                Vector3[] vertices = mesh.vertices;
                for (int sub = 0; sub < mesh.subMeshCount; sub++)
                {
                    Material material = sub < materials.Length ? materials[sub] : null;
                    if (material == null || material.renderQueue >= 3000) continue; // glass and the like
                    Color color = material.HasProperty("_BaseColor") ? material.GetColor("_BaseColor") : material.color;
                    color.a = 1f;
                    int[] indices = mesh.GetTriangles(sub);
                    for (int i = 0; i + 2 < indices.Length; i += 3)
                    {
                        Vector3 a = vertices[indices[i]], b = vertices[indices[i + 1]], c = vertices[indices[i + 2]];
                        Vector3 normal = toRoot.MultiplyVector(Vector3.Cross(b - a, c - a));
                        if (normal.sqrMagnitude < 1e-12f) continue;
                        normal.Normalize();
                        // Faces turned away still show (some parts are single-sided from inside); light the side we see.
                        if (Vector3.Dot(normal, View * Vector3.forward) > 0f) normal = -normal;
                        float lit = Vector3.Dot(normal, Light);
                        float shade = lit > 0.55f ? Shades[2] : lit > 0.05f ? Shades[1] : Shades[0];
                        tris.Add(new Tri
                        {
                            A = local.MultiplyPoint3x4(a), B = local.MultiplyPoint3x4(b), C = local.MultiplyPoint3x4(c),
                            Color = color, Shade = shade
                        });
                    }
                }
            }
        }

        // Draws one triangle with a depth test, sampling at pixel centres.
        private static void Fill(Tri t, float scale, Vector2 offset, Color32[] colour, float[] depth, bool[] solid)
        {
            Vector2 a = (Vector2)t.A * scale + offset, b = (Vector2)t.B * scale + offset, c = (Vector2)t.C * scale + offset;
            float area = (b.x - a.x) * (c.y - a.y) - (b.y - a.y) * (c.x - a.x);
            if (Mathf.Abs(area) < 1e-6f) return;
            int x0 = Mathf.Max(0, Mathf.FloorToInt(Mathf.Min(a.x, Mathf.Min(b.x, c.x))));
            int x1 = Mathf.Min(Size - 1, Mathf.CeilToInt(Mathf.Max(a.x, Mathf.Max(b.x, c.x))));
            int y0 = Mathf.Max(0, Mathf.FloorToInt(Mathf.Min(a.y, Mathf.Min(b.y, c.y))));
            int y1 = Mathf.Min(Size - 1, Mathf.CeilToInt(Mathf.Max(a.y, Mathf.Max(b.y, c.y))));
            Color shaded = t.Color * t.Shade;
            var pixel = (Color32)new Color(Mathf.Clamp01(shaded.r), Mathf.Clamp01(shaded.g), Mathf.Clamp01(shaded.b), 1f);
            for (int y = y0; y <= y1; y++)
                for (int x = x0; x <= x1; x++)
                {
                    var p = new Vector2(x + 0.5f, y + 0.5f);
                    float wa = ((b.x - p.x) * (c.y - p.y) - (b.y - p.y) * (c.x - p.x)) / area;
                    float wb = ((c.x - p.x) * (a.y - p.y) - (c.y - p.y) * (a.x - p.x)) / area;
                    float wc = 1f - wa - wb;
                    if (wa < 0f || wb < 0f || wc < 0f) continue;
                    float z = wa * t.A.z + wb * t.B.z + wc * t.C.z;
                    int i = y * Size + x;
                    if (z >= depth[i]) continue;
                    depth[i] = z;
                    colour[i] = pixel;
                    solid[i] = true;
                }
        }
    }
}
