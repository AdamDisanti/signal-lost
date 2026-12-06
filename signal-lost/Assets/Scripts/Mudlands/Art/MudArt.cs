using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace SignalLost.Mudlands
{
    /// <summary>
    /// A flat-shaded low-poly mesh builder that works at runtime (the editor's FlatMeshKit is editor-only). Every face
    /// gets its own vertices and face normal, so shapes read as facets like the rest of the game. One submesh per
    /// colour; <see cref="MudArt.Paint"/> supplies the matching materials. Shapes: boxes, prisms and cones, balls
    /// (icospheres), lathes and tubes, each placed with a position, rotation and (for balls) per-axis radii.
    /// With <see cref="Smooth"/> on, round shapes (balls, prism and rod sides, lathes) are built finer and shaded
    /// smooth, for characters; boxes and caps stay crisp.
    /// </summary>
    public sealed class MeshKit
    {
        private readonly List<Vector3> vertices = new List<Vector3>();
        private readonly List<Vector3> normals = new List<Vector3>();
        private readonly List<List<int>> triangles = new List<List<int>>();
        private readonly List<Color> colors = new List<Color>();
        private readonly List<float> glows = new List<float>();
        private readonly List<int> groups = new List<int>(); // per vertex: 0 = flat, else a smoothing group
        private int group, nextGroup = 1;

        private bool smooth;

        /// <summary>
        /// Round shapes added while this is on are finer and smooth-shaded (characters); off: faceted. Always off while
        /// <see cref="Faceted"/> is set.
        /// </summary>
        public bool Smooth { get => smooth && !Faceted; set => smooth = value; }

        /// <summary>
        /// The low-poly budget of the desert bosses (11-19): never smooth, and round shapes capped by size (balls at 80
        /// faces, 20 for small ones; prisms, rods and lathes at 4-8 sides) whatever the builder asks for.
        /// </summary>
        public bool Faceted { get; set; }

        // Faceted: the most sides a round shape of this radius gets.
        private static int SideCap(float radius) => radius < 0.03f ? 4 : radius < 0.1f ? 5 : radius < 0.3f ? 6 : 8;

        private void BeginShape(bool round) => group = round && Smooth ? nextGroup++ : 0;
        private void EndShape() => group = 0;

        public int VertexCount => vertices.Count;
        public int SubmeshCount => colors.Count;
        /// <summary>The colour (and glow) of a submesh, for code that makes its own materials (the level builder).</summary>
        public (Color color, float glow) SubmeshLook(int index) => (colors[index], glows[index]);

        private int Sub(Color color, float glow)
        {
            for (int i = 0; i < colors.Count; i++)
                if (colors[i] == color && Mathf.Approximately(glows[i], glow)) return i;
            colors.Add(color);
            glows.Add(glow);
            triangles.Add(new List<int>());
            return colors.Count - 1;
        }

        /// <summary>One flat triangle, wound so its normal faces away from <paramref name="outward"/>'s opposite.</summary>
        public void Tri(Vector3 a, Vector3 b, Vector3 c, Color color, float glow = 0f)
        {
            Vector3 normal = Vector3.Cross(b - a, c - a);
            // Divide by the length ourselves: Vector3.Normalize returns ZERO for anything shorter than 1e-5, which is
            // every triangle under ~4 mm across (rivets, studs, whiskers, an earring). A zero normal makes the shader
            // write NaN pixels, which the unclamped bloom smears into a white flash as the camera moves.
            float length = normal.magnitude;
            if (length < 1e-12f) return;
            normal /= length;
            List<int> list = triangles[Sub(color, glow)];
            int start = vertices.Count;
            vertices.Add(a); vertices.Add(b); vertices.Add(c);
            normals.Add(normal); normals.Add(normal); normals.Add(normal);
            groups.Add(group); groups.Add(group); groups.Add(group);
            list.Add(start); list.Add(start + 1); list.Add(start + 2);
        }

        public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color color, float glow = 0f)
        {
            Tri(a, b, c, color, glow);
            Tri(a, c, d, color, glow);
        }

        public void Box(Vector3 centre, Vector3 size, Quaternion rotation, Color color, float glow = 0f)
        {
            EndShape();
            Vector3 h = size * 0.5f;
            Vector3 P(float x, float y, float z) => centre + rotation * new Vector3(x * h.x, y * h.y, z * h.z);
            Quad(P(-1, -1, 1), P(1, -1, 1), P(1, 1, 1), P(-1, 1, 1), color, glow);      // front +Z
            Quad(P(1, -1, -1), P(-1, -1, -1), P(-1, 1, -1), P(1, 1, -1), color, glow);  // back
            Quad(P(1, -1, 1), P(1, -1, -1), P(1, 1, -1), P(1, 1, 1), color, glow);      // right
            Quad(P(-1, -1, -1), P(-1, -1, 1), P(-1, 1, 1), P(-1, 1, -1), color, glow);  // left
            Quad(P(-1, 1, 1), P(1, 1, 1), P(1, 1, -1), P(-1, 1, -1), color, glow);      // top
            Quad(P(-1, -1, -1), P(1, -1, -1), P(1, -1, 1), P(-1, -1, 1), color, glow);  // bottom
        }

        public void Box(Vector3 centre, Vector3 size, Color color, float glow = 0f) => Box(centre, size, Quaternion.identity, color, glow);

        /// <summary>A prism or frustum along local +Y from <paramref name="baseCentre"/>, capped at both ends.</summary>
        public void Prism(Vector3 baseCentre, Quaternion rotation, float bottomRadius, float topRadius, float height, int sides, Color color,
            float glow = 0f, float twist = 0f)
        {
            sides = Mathf.Max(3, sides);
            if (Smooth && sides >= 6) sides = Mathf.Max(sides, 16);
            if (Faceted) sides = Mathf.Max(3, Mathf.Min(sides, SideCap(Mathf.Max(bottomRadius, topRadius))));
            var bottom = new Vector3[sides];
            var top = new Vector3[sides];
            for (int i = 0; i < sides; i++)
            {
                float a = (i + 0.5f) * Mathf.PI * 2f / sides + twist;
                var dir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                bottom[i] = baseCentre + rotation * (dir * bottomRadius);
                top[i] = baseCentre + rotation * (dir * topRadius + Vector3.up * height);
            }
            Vector3 b0 = baseCentre, t0 = baseCentre + rotation * (Vector3.up * height);
            bool round = sides >= 6;
            BeginShape(round);
            for (int i = 0; i < sides; i++)
            {
                int j = (i + 1) % sides;
                if (topRadius > 0.0001f) Quad(bottom[i], top[i], top[j], bottom[j], color, glow);
                else Tri(bottom[i], t0, bottom[j], color, glow);
            }
            EndShape(); // the caps stay flat
            for (int i = 0; i < sides; i++)
            {
                int j = (i + 1) % sides;
                if (bottomRadius > 0.0001f) Tri(b0, bottom[i], bottom[j], color, glow);
                if (topRadius > 0.0001f) Tri(t0, top[j], top[i], color, glow);
            }
        }

        public void Cone(Vector3 baseCentre, Quaternion rotation, float radius, float height, int sides, Color color, float glow = 0f) =>
            Prism(baseCentre, rotation, radius, 0f, height, sides, color, glow);

        /// <summary>A cylinder between two points.</summary>
        public void Rod(Vector3 from, Vector3 to, float radius, int sides, Color color, float glow = 0f, float endRadius = -1f)
        {
            Vector3 along = to - from;
            if (along.sqrMagnitude < 1e-8f) return;
            Prism(from, Quaternion.FromToRotation(Vector3.up, along), radius, endRadius < 0f ? radius : endRadius, along.magnitude, sides, color, glow);
        }

        /// <summary>A faceted ball (icosphere, detail 0 = 20 faces, 1 = 80, 2 = 320, 3 = 1280) with per-axis radii.</summary>
        public void Ball(Vector3 centre, Vector3 radii, Quaternion rotation, Color color, int detail = 1, float glow = 0f)
        {
            if (Smooth) detail = Mathf.Max(detail + 1, 2);
            if (Faceted) detail = Mathf.Min(detail, Mathf.Max(radii.x, Mathf.Max(radii.y, radii.z)) < 0.08f ? 0 : 1);
            (Vector3[] points, int[] tris) = Icosphere(Mathf.Clamp(detail, 0, 3));
            BeginShape(true);
            for (int i = 0; i < tris.Length; i += 3)
            {
                Vector3 a = points[tris[i]], b = points[tris[i + 1]], c = points[tris[i + 2]];
                Tri(centre + rotation * Vector3.Scale(a, radii), centre + rotation * Vector3.Scale(b, radii),
                    centre + rotation * Vector3.Scale(c, radii), color, glow);
            }
            EndShape();
        }

        public void Ball(Vector3 centre, float radius, Color color, int detail = 1, float glow = 0f) =>
            Ball(centre, Vector3.one * radius, Quaternion.identity, color, detail, glow);

        /// <summary>A surface of revolution about local +Y; profile points are (radius, height), bottom to top.</summary>
        public void Lathe(Vector3 centre, Quaternion rotation, Vector2[] profile, int sides, Color color, float glow = 0f)
        {
            if (Smooth) sides = Mathf.Max(sides, 20);
            if (Faceted)
            {
                float widest = 0f;
                foreach (Vector2 p in profile) widest = Mathf.Max(widest, p.x);
                sides = Mathf.Max(3, Mathf.Min(sides, SideCap(widest)));
            }
            BeginShape(true);
            for (int k = 0; k < profile.Length - 1; k++)
                for (int i = 0; i < sides; i++)
                {
                    float a0 = i * Mathf.PI * 2f / sides, a1 = (i + 1) * Mathf.PI * 2f / sides;
                    Vector3 P(Vector2 p, float a) => centre + rotation * new Vector3(Mathf.Cos(a) * p.x, p.y, Mathf.Sin(a) * p.x);
                    Vector3 p00 = P(profile[k], a0), p01 = P(profile[k], a1), p10 = P(profile[k + 1], a0), p11 = P(profile[k + 1], a1);
                    // A ring this small is the axis: close it with one triangle. A quad there is a sliver the GPU can't
                    // interpolate across; it writes NaN pixels that the bloom smears into a blinding white flash as the
                    // camera moves (the glowing mushrooms' caps).
                    if (profile[k].x < 0.002f) Tri(p00, p10, p11, color, glow);
                    else if (profile[k + 1].x < 0.002f) Tri(p00, p10, p01, color, glow);
                    else Quad(p00, p10, p11, p01, color, glow);
                }
            EndShape();
        }

        /// <summary>
        /// A lofted body (the desert bosses' way of building a torso or a limb): one continuous faceted shape through a
        /// row of rounded-rectangle sections (superellipses, <paramref name="power"/> 2 = ellipse, higher = boxier),
        /// each <c>sizes[i].x</c> wide along the side axis and <c>sizes[i].y</c> tall along the up axis. The side axis
        /// is <paramref name="up"/> × the loft direction; for a loft running up Y pass <c>Vector3.forward</c> as
        /// <paramref name="up"/> (then x is the width along X and y the depth along Z). <paramref name="paint"/> colours
        /// each face from its section band and where it sits round the ring (x, y in -1..1; y = +1 is the up side).
        /// </summary>
        public void Loft(Vector3[] centres, Vector2[] sizes, Vector3 up, int sides, Func<int, Vector2, Color> paint, float power = 2.4f,
            bool capStart = true, bool capEnd = true)
        {
            int n = centres.Length;
            if (n < 2) return;
            sides = Mathf.Max(3, sides);
            EndShape();
            var rings = new Vector3[n][];
            var axes = new Vector3[n];
            for (int k = 0; k < n; k++)
            {
                Vector3 t = (centres[Mathf.Min(k + 1, n - 1)] - centres[Mathf.Max(k - 1, 0)]).normalized;
                Vector3 u = Vector3.Cross(up, t);
                if (u.sqrMagnitude < 1e-6f) u = Vector3.Cross(Vector3.right, t);
                u.Normalize();
                Vector3 v = Vector3.Cross(t, u).normalized;
                axes[k] = t;
                rings[k] = new Vector3[sides];
                for (int i = 0; i < sides; i++)
                {
                    float a = (i + 0.5f) * Mathf.PI * 2f / sides, c = Mathf.Cos(a), s = Mathf.Sin(a);
                    float x = Mathf.Sign(c) * Mathf.Pow(Mathf.Abs(c), 2f / power), y = Mathf.Sign(s) * Mathf.Pow(Mathf.Abs(s), 2f / power);
                    rings[k][i] = centres[k] + u * (x * sizes[k].x * 0.5f) + v * (y * sizes[k].y * 0.5f);
                }
            }
            for (int k = 0; k < n - 1; k++)
            {
                Vector3 mid = (centres[k] + centres[k + 1]) * 0.5f;
                for (int i = 0; i < sides; i++)
                {
                    int j = (i + 1) % sides;
                    float a = (i + 1f) * Mathf.PI * 2f / sides;
                    Color color = paint(k, new Vector2(Mathf.Cos(a), Mathf.Sin(a)));
                    Vector3 p0 = rings[k][i], p1 = rings[k][j], p2 = rings[k + 1][j], p3 = rings[k + 1][i];
                    Vector3 outward = (p0 + p1 + p2 + p3) * 0.25f - mid;
                    if (Vector3.Dot(Vector3.Cross(p1 - p0, p2 - p0), outward) >= 0f) Quad(p0, p1, p2, p3, color);
                    else Quad(p3, p2, p1, p0, color);
                }
            }
            void Cap(int k, Vector3 outward)
            {
                for (int i = 0; i < sides; i++)
                {
                    int j = (i + 1) % sides;
                    Color color = paint(k, Vector2.zero);
                    Vector3 a = centres[k], b = rings[k][i], c = rings[k][j];
                    if (Vector3.Dot(Vector3.Cross(b - a, c - a), outward) >= 0f) Tri(a, b, c, color);
                    else Tri(a, c, b, color);
                }
            }
            if (capStart) Cap(0, -axes[0]);
            if (capEnd) Cap(n - 1, axes[n - 1]);
        }

        /// <summary>A lofted body in one colour.</summary>
        public void Loft(Vector3[] centres, Vector2[] sizes, Vector3 up, int sides, Color color, float power = 2.4f) =>
            Loft(centres, sizes, up, sides, (k, at) => color, power);

        /// <summary>A tube following a path (open ends capped with fans).</summary>
        public void Tube(Vector3[] path, float radius, int sides, Color color, float glow = 0f)
        {
            for (int i = 0; i < path.Length - 1; i++) Rod(path[i], path[i + 1], radius, sides, color, glow);
            for (int i = 1; i < path.Length - 1; i++) Ball(path[i], radius, color, 0, glow);
        }

        /// <summary>A flat plank (box) between two points, of the given width and thickness.</summary>
        public void Plank(Vector3 from, Vector3 to, float width, float thickness, Color color, Vector3 up = default)
        {
            Vector3 along = to - from;
            if (along.sqrMagnitude < 1e-8f) return;
            Quaternion r = Quaternion.LookRotation(along, up == default ? Vector3.up : up);
            Box((from + to) * 0.5f, new Vector3(width, thickness, along.magnitude), r, color);
        }

        /// <summary>
        /// A piece of the crashed ship's hull: a panel facing local +Z with an orange stripe and a rivet in each corner.
        /// Whatever metal a Mudlands creature or building uses is salvage from the wreck, so it uses this.
        /// </summary>
        public void ScrapPanel(Vector3 centre, Vector3 size, Quaternion rotation, Color color, bool stripe = true)
        {
            Box(centre, size, rotation, color);
            float face = size.z * 0.5f;
            if (stripe)
                Box(centre + rotation * new Vector3(0f, size.y * 0.27f, face), new Vector3(size.x * 1.002f, size.y * 0.16f, 0.012f), rotation, MudPalette.HullStripe);
            float rivet = Mathf.Clamp(Mathf.Min(size.x, size.y) * 0.05f, 0.012f, 0.05f);
            for (int i = 0; i < 4; i++)
            {
                var corner = new Vector3((i % 2 == 0 ? -1f : 1f) * (size.x * 0.5f - rivet * 2f), (i < 2 ? -1f : 1f) * (size.y * 0.5f - rivet * 2f), face);
                Ball(centre + rotation * corner, rivet, MudPalette.HullDark, 0);
            }
        }

        public Mesh Build(string name)
        {
            var mesh = new Mesh { name = name };
            if (vertices.Count > 65000) mesh.indexFormat = IndexFormat.UInt32;
            mesh.SetVertices(vertices);
            mesh.SetNormals(SmoothedNormals());
            mesh.subMeshCount = triangles.Count;
            for (int i = 0; i < triangles.Count; i++) mesh.SetTriangles(triangles[i], i);
            mesh.RecalculateBounds();
            return mesh;
        }

        // Smooth groups: every vertex of a group at the same spot takes the average of its faces' normals.
        private List<Vector3> SmoothedNormals()
        {
            if (nextGroup == 1) return normals;
            var sums = new Dictionary<(int, int, int, int), Vector3>();
            (int, int, int, int) Key(int i)
            {
                Vector3 p = vertices[i] * 2000f;
                return (groups[i], Mathf.RoundToInt(p.x), Mathf.RoundToInt(p.y), Mathf.RoundToInt(p.z));
            }
            for (int i = 0; i < vertices.Count; i++)
            {
                if (groups[i] == 0) continue;
                var key = Key(i);
                sums[key] = sums.TryGetValue(key, out Vector3 sum) ? sum + normals[i] : normals[i];
            }
            var result = new List<Vector3>(normals);
            for (int i = 0; i < vertices.Count; i++)
                if (groups[i] != 0)
                {
                    Vector3 sum = sums[Key(i)];
                    float length = sum.magnitude;
                    result[i] = length > 1e-6f ? sum / length : normals[i]; // never a zero normal (see Tri)
                }
            return result;
        }

        public Material[] Materials()
        {
            var result = new Material[colors.Count];
            for (int i = 0; i < colors.Count; i++) result[i] = glows[i] > 0f ? MudArt.Glow(colors[i], glows[i]) : MudArt.Paint(colors[i]);
            return result;
        }

        // ---------- Icospheres ----------

        private static readonly (Vector3[], int[])[] Spheres = new (Vector3[], int[])[4];

        private static (Vector3[], int[]) Icosphere(int detail)
        {
            if (Spheres[detail].Item1 != null) return Spheres[detail];
            float t = (1f + Mathf.Sqrt(5f)) * 0.5f;
            var points = new List<Vector3>
            {
                new Vector3(-1, t, 0), new Vector3(1, t, 0), new Vector3(-1, -t, 0), new Vector3(1, -t, 0),
                new Vector3(0, -1, t), new Vector3(0, 1, t), new Vector3(0, -1, -t), new Vector3(0, 1, -t),
                new Vector3(t, 0, -1), new Vector3(t, 0, 1), new Vector3(-t, 0, -1), new Vector3(-t, 0, 1)
            };
            for (int i = 0; i < points.Count; i++) points[i] = points[i].normalized;
            var tris = new List<int> { 0,11,5, 0,5,1, 0,1,7, 0,7,10, 0,10,11, 1,5,9, 5,11,4, 11,10,2, 10,7,6, 7,1,8,
                3,9,4, 3,4,2, 3,2,6, 3,6,8, 3,8,9, 4,9,5, 2,4,11, 6,2,10, 8,6,7, 9,8,1 };
            for (int d = 0; d < detail; d++)
            {
                var cache = new Dictionary<long, int>();
                int Mid(int a, int b)
                {
                    long key = a < b ? ((long)a << 32) + b : ((long)b << 32) + a;
                    if (cache.TryGetValue(key, out int found)) return found;
                    points.Add(((points[a] + points[b]) * 0.5f).normalized);
                    cache[key] = points.Count - 1;
                    return points.Count - 1;
                }
                var next = new List<int>();
                for (int i = 0; i < tris.Count; i += 3)
                {
                    int a = tris[i], b = tris[i + 1], c = tris[i + 2];
                    int ab = Mid(a, b), bc = Mid(b, c), ca = Mid(c, a);
                    next.AddRange(new[] { a, ab, ca, b, bc, ab, c, ca, bc, ab, bc, ca });
                }
                tris = next;
            }
            // This winding gives cross(b - a, c - a) pointing outward, which is Unity's front face (MeshKit.Tri).
            Spheres[detail] = (points.ToArray(), tris.ToArray());
            return Spheres[detail];
        }
    }

    /// <summary>
    /// Materials and model parts for the Mudlands' code-built art. Materials are cached by colour (URP Lit, low
    /// smoothness, the same look as the generated meadow and desert); meshes are cached by key so twenty Mudpuppies
    /// share one set. A part is a child GameObject with a mesh, placed under a parent, ready to animate.
    /// </summary>
    public static class MudArt
    {
        private static readonly Dictionary<string, Material> Materials = new Dictionary<string, Material>();
        private static readonly Dictionary<string, (Mesh mesh, Material[] materials)> Meshes = new Dictionary<string, (Mesh, Material[])>();
        private static Shader lit;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Materials.Clear();
            Meshes.Clear();
        }

        private static Material NewLit(string template = "SignalLost/MudlandsLit")
        {
            // Lit materials in Resources (made by the Mudlands builder) keep the shader and its variants (plain, glowing,
            // see-through) in builds; Shader.Find is the fallback.
            var source = Resources.Load<Material>(template);
            if (source != null) return new Material(source);
            var template0 = Resources.Load<Material>("SignalLost/MudlandsLit");
            if (template0 != null) return new Material(template0);
            if (lit == null) lit = Shader.Find("Universal Render Pipeline/Lit");
            return new Material(lit != null ? lit : Shader.Find("Standard"));
        }

        /// <summary>A flat colour material (shared).</summary>
        public static Material Paint(Color color, float smoothness = 0.12f)
        {
            string key = "p" + ColorUtility.ToHtmlStringRGBA(color) + smoothness.ToString("0.00");
            if (Materials.TryGetValue(key, out Material found) && found != null) return found;
            Material material = NewLit();
            material.name = "Mud " + ColorUtility.ToHtmlStringRGB(color);
            material.SetColor("_BaseColor", color);
            material.SetFloat("_Smoothness", smoothness);
            material.hideFlags = HideFlags.DontSave;
            Materials[key] = material;
            return material;
        }

        /// <summary>A glowing material (lanterns, headlights, magic).</summary>
        public static Material Glow(Color color, float intensity = 2f)
        {
            string key = "g" + ColorUtility.ToHtmlStringRGBA(color) + intensity.ToString("0.0");
            if (Materials.TryGetValue(key, out Material found) && found != null) return found;
            Material material = NewLit("SignalLost/MudlandsGlow");
            material.name = "Mud Glow " + ColorUtility.ToHtmlStringRGB(color);
            material.SetColor("_BaseColor", color);
            material.EnableKeyword("_EMISSION");
            material.SetColor("_EmissionColor", color * intensity);
            // Matte, with no specular highlight. The template is URP Lit's default smoothness 0.5, whose sharp moon
            // highlight is many times brighter than the screen and goes through the project's unclamped bloom as a
            // blinding white flash that blinks on and off as the camera moves (the glowing mushrooms).
            material.SetFloat("_Smoothness", 0f);
            material.SetFloat("_SpecularHighlights", 0f);
            material.EnableKeyword("_SPECULARHIGHLIGHTS_OFF");
            material.SetFloat("_EnvironmentReflections", 0f);
            material.EnableKeyword("_ENVIRONMENTREFLECTIONS_OFF");
            material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            material.hideFlags = HideFlags.DontSave;
            Materials[key] = material;
            return material;
        }

        /// <summary>A see-through material (magic clones, spore clouds, water).</summary>
        public static Material Clear(Color color, float glow = 0f)
        {
            string key = "c" + ColorUtility.ToHtmlStringRGBA(color) + glow.ToString("0.0");
            if (Materials.TryGetValue(key, out Material found) && found != null) return found;
            Material material = NewLit("SignalLost/MudlandsClear");
            material.name = "Mud Clear " + ColorUtility.ToHtmlStringRGB(color);
            material.SetFloat("_Surface", 1f);
            material.SetFloat("_Blend", 0f);
            material.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            material.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            material.SetFloat("_ZWrite", 0f);
            material.SetOverrideTag("RenderType", "Transparent");
            material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            material.renderQueue = (int)RenderQueue.Transparent;
            material.SetColor("_BaseColor", color);
            material.SetFloat("_Smoothness", 0.15f); // the template's 0.5 throws blinding moon glints through the bloom
            if (glow > 0f)
            {
                material.EnableKeyword("_EMISSION");
                material.SetColor("_EmissionColor", new Color(color.r, color.g, color.b) * glow);
            }
            material.hideFlags = HideFlags.DontSave;
            Materials[key] = material;
            return material;
        }

        /// <summary>
        /// Mesh key prefixes built to the <see cref="MeshKit.Faceted"/> low-poly budget even where their builders ask for
        /// smooth shading or finer shapes: the bosses brought in line with the desert bosses (11-19). Kart Kong (kong*),
        /// Clutch McCheddar with his hovercycle (clutch*) and the Sloth Witch (witch*).
        /// </summary>
        public static readonly string[] FacetedKeys = { "kong", "clutch", "witch" };

        private static bool IsFaceted(string key)
        {
            foreach (string prefix in FacetedKeys)
                if (key.StartsWith(prefix, StringComparison.Ordinal)) return true;
            return false;
        }

        /// <summary>
        /// The mesh for <paramref name="key"/>: the Blender model's mesh of that key when there is one
        /// (<see cref="MudLibrary"/>, 12-05), else the one <paramref name="build"/> makes. Either is made once per session.
        /// </summary>
        public static (Mesh mesh, Material[] materials) Cached(string key, Action<MeshKit> build)
        {
            if (Meshes.TryGetValue(key, out var found) && found.mesh != null) return found;
            if (MudLibrary.TryGet(key, out Mesh blenderMesh, out Material[] blenderMaterials))
            {
                found = (blenderMesh, blenderMaterials);
                Meshes[key] = found;
                return found;
            }
            var kit = new MeshKit { Faceted = IsFaceted(key) };
            build(kit);
            found = (kit.Build(key), kit.Materials());
            found.mesh.hideFlags = HideFlags.DontSave;
            Meshes[key] = found;
            return found;
        }

        /// <summary>A child part with a cached mesh. Returns its transform.</summary>
        public static Transform Part(Transform parent, string name, Vector3 position, Quaternion rotation, string meshKey, Action<MeshKit> build,
            bool castShadows = true)
        {
            var part = new GameObject(name).transform;
            part.SetParent(parent, false);
            part.localPosition = position;
            part.localRotation = rotation;
            (Mesh mesh, Material[] materials) = Cached(meshKey, build);
            part.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = part.gameObject.AddComponent<MeshRenderer>();
            renderer.sharedMaterials = materials;
            renderer.shadowCastingMode = castShadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
            return part;
        }

        /// <summary>Forgets every cached mesh, so models built after this pick their meshes again (the debug toggle
        /// between the Blender and the code models).</summary>
        public static void ForgetMeshes() => Meshes.Clear();

        public static Transform Part(Transform parent, string name, Vector3 position, string meshKey, Action<MeshKit> build) =>
            Part(parent, name, position, Quaternion.identity, meshKey, build);

        /// <summary>An empty joint to animate other parts under.</summary>
        public static Transform Pivot(Transform parent, string name, Vector3 position, Quaternion rotation = default)
        {
            var pivot = new GameObject(name).transform;
            pivot.SetParent(parent, false);
            pivot.localPosition = position;
            pivot.localRotation = rotation == default ? Quaternion.identity : rotation;
            return pivot;
        }

        /// <summary>Recolours every renderer under <paramref name="root"/> with one see-through material (clones, ghosts).</summary>
        public static void Ghost(Transform root, Material material)
        {
            foreach (Renderer renderer in root.GetComponentsInChildren<Renderer>(true))
            {
                var mats = new Material[renderer.sharedMaterials.Length];
                for (int i = 0; i < mats.Length; i++) mats[i] = material;
                renderer.sharedMaterials = mats;
                renderer.shadowCastingMode = ShadowCastingMode.Off;
            }
        }

        // ---------- Shared bits ----------

        /// <summary>A pair of cartoon eyes (white ball, dark pupil) on a head, facing +Z. Returns the two eye pivots.</summary>
        public static (Transform left, Transform right) Eyes(Transform head, Vector3 centre, float spacing, float size, Color white, Color pupil,
            string key)
        {
            Transform Eye(float side)
            {
                Transform pivot = Pivot(head, side < 0 ? "Eye L" : "Eye R", centre + new Vector3(spacing * side, 0f, 0f));
                Part(pivot, "White", Vector3.zero, Quaternion.identity, key + "_eyewhite", k => k.Ball(Vector3.zero, size, white, 1));
                Part(pivot, "Pupil", new Vector3(0f, 0f, size * 0.72f), Quaternion.identity, key + "_pupil",
                    k => k.Ball(Vector3.zero, new Vector3(size * 0.5f, size * 0.55f, size * 0.35f), Quaternion.identity, pupil, 1));
                return pivot;
            }
            return (Eye(-1f), Eye(1f));
        }

        /// <summary>
        /// A pair of simple bead eyes (12-05 b3, like the cave and desert bosses': a small dark faceted bead set into the
        /// head, no white or pupil) on their own pivots, so <see cref="BossFace"/> can squash them to blink. The Blender
        /// mesh for <paramref name="key"/> replaces the code bead.
        /// </summary>
        public static (Transform left, Transform right) BeadEyes(Transform head, Vector3 centre, float spacing, Vector3 radii, Color color,
            string key)
        {
            Transform Eye(float side)
            {
                Transform pivot = Pivot(head, side < 0 ? "Eye L" : "Eye R", centre + new Vector3(spacing * side, 0f, 0f));
                Part(pivot, "Bead", Vector3.zero, Quaternion.identity, key, k => k.Ball(Vector3.zero, radii, Quaternion.identity, color, 0));
                return pivot;
            }
            return (Eye(-1f), Eye(1f));
        }
    }

    /// <summary>
    /// Colours for the Mudlands, picked to sit between the meadow's warmth and the references' teal dusk. Plants are
    /// alien teal and violet (like the desert's teal cacti), and metal is the ship's off-white hull with its orange
    /// stripe.
    /// </summary>
    public static class MudPalette
    {
        public static readonly Color Mud = new Color(0.33f, 0.24f, 0.16f);
        public static readonly Color WetMud = new Color(0.22f, 0.16f, 0.11f);
        public static readonly Color Road = new Color(0.47f, 0.35f, 0.22f);
        public static readonly Color Grass = new Color(0.2f, 0.42f, 0.4f);
        public static readonly Color DarkGrass = new Color(0.13f, 0.27f, 0.31f);
        public static readonly Color Moss = new Color(0.4f, 0.32f, 0.54f);
        // Salvage from the crashed ship.
        public static readonly Color Hull = new Color(0.8f, 0.79f, 0.74f);
        public static readonly Color HullDark = new Color(0.4f, 0.43f, 0.47f);
        public static readonly Color HullStripe = new Color(0.93f, 0.45f, 0.12f);
        public static readonly Color ShipGlow = new Color(0.3f, 0.95f, 0.85f);
        // The mint glow of the swamp folk's windows and house lamps.
        public static readonly Color Pod = new Color(0.5f, 1f, 0.75f);
        public static readonly Color Wood = new Color(0.45f, 0.33f, 0.22f);
        public static readonly Color DarkWood = new Color(0.27f, 0.2f, 0.15f);
        public static readonly Color GreyWood = new Color(0.42f, 0.42f, 0.4f);
        public static readonly Color Bark = new Color(0.25f, 0.22f, 0.2f);
        public static readonly Color Stone = new Color(0.45f, 0.48f, 0.47f);
        public static readonly Color Rust = new Color(0.55f, 0.27f, 0.13f);
        public static readonly Color Metal = new Color(0.55f, 0.57f, 0.6f);
        public static readonly Color DarkMetal = new Color(0.2f, 0.21f, 0.23f);
        public static readonly Color Rubber = new Color(0.11f, 0.11f, 0.12f);
        public static readonly Color White = new Color(0.95f, 0.94f, 0.9f);
        public static readonly Color Black = new Color(0.06f, 0.06f, 0.07f);
        public static readonly Color Cream = new Color(0.93f, 0.86f, 0.68f);
        public static readonly Color Fire = new Color(1f, 0.62f, 0.2f);
        public static readonly Color Lantern = new Color(1f, 0.78f, 0.38f);
        public static readonly Color Curse = new Color(0.45f, 1f, 0.35f);
        public static readonly Color Magic = new Color(0.62f, 0.35f, 1f);
        public static readonly Color Lily = new Color(0.78f, 0.45f, 0.9f);
        public static readonly Color Scotch = new Color(0.78f, 0.45f, 0.12f);
        public static readonly Color Water = new Color(0.12f, 0.3f, 0.32f);
    }
}
