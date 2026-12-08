using UnityEngine;

namespace SignalLost.Mudlands
{
    /// <summary>
    /// A glowing yellow arrow at the start of the Three Gongs stepping stones (Adam, 12-07), so the player starts the
    /// course at gong I and not from the far end. It hovers over the first stone (next to gong I), points on along the
    /// course and bobs. Made at run time by <see cref="MudlandsStory"/> while the Three Gongs job is on.
    /// </summary>
    public sealed class CourseStartArrow : MonoBehaviour
    {
        public static readonly Color Yellow = new Color(1f, 0.85f, 0.15f);

        private Vector3 home;
        private float shown, target;
        private Transform arrow;
        private Light glow;

        /// <summary>Puts the arrow at <paramref name="at"/> (ground height), pointing towards <paramref name="towards"/>.</summary>
        public static CourseStartArrow Create(Transform parent, Vector3 at, Vector3 towards)
        {
            var root = new GameObject("Course Start Arrow");
            root.transform.SetParent(parent, true);
            Vector3 flat = towards - at;
            flat.y = 0f;
            root.transform.SetPositionAndRotation(at, Quaternion.LookRotation(flat.sqrMagnitude > 0.01f ? flat : Vector3.forward));
            var made = root.AddComponent<CourseStartArrow>();
            made.Build();
            return made;
        }

        /// <summary>Show or hide (it fades).</summary>
        public bool Visible
        {
            get => target > 0.5f;
            set => target = value ? 1f : 0f;
        }

        private void Build()
        {
            arrow = new GameObject("Arrow").transform;
            arrow.SetParent(transform, false);
            // Tipped up 35 degrees so it reads from the ground as well as from above.
            arrow.localRotation = Quaternion.Euler(-35f, 0f, 0f);
            var filter = arrow.gameObject.AddComponent<MeshFilter>();
            filter.sharedMesh = ArrowMesh();
            var view = arrow.gameObject.AddComponent<MeshRenderer>();
            view.sharedMaterial = MudArt.Glow(Yellow, 1.6f);
            view.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            glow = new GameObject("Glow").AddComponent<Light>();
            glow.transform.SetParent(transform, false);
            glow.transform.localPosition = Vector3.up * 1.6f;
            glow.type = LightType.Point;
            glow.color = Yellow;
            glow.range = 9f;
            glow.intensity = 0f;
            home = Vector3.up * 2.4f;
            arrow.localPosition = home;
            arrow.localScale = Vector3.zero;
            target = 1f;
        }

        private void Update()
        {
            shown = Mathf.MoveTowards(shown, target, Time.deltaTime * 2f);
            float bob = Mathf.Sin(Time.time * 2.4f);
            arrow.localPosition = home + Vector3.up * (0.25f * bob) + Vector3.forward * (0.3f * Mathf.Sin(Time.time * 4.8f));
            arrow.localScale = Vector3.one * (1.5f * shown);
            glow.intensity = shown * (2.2f + 0.6f * bob);
            if (arrow.gameObject.activeSelf != shown > 0f) arrow.gameObject.SetActive(shown > 0f);
        }

        // A thick, flat arrow 2.6 m long pointing down +Z, closed on every side.
        private static Mesh ArrowMesh()
        {
            Vector2[] outline =
            {
                new Vector2(-0.28f, -1.3f), new Vector2(0.28f, -1.3f), new Vector2(0.28f, 0.2f), new Vector2(0.75f, 0.2f),
                new Vector2(0f, 1.3f), new Vector2(-0.75f, 0.2f), new Vector2(-0.28f, 0.2f)
            };
            const float half = 0.09f;
            var vertices = new System.Collections.Generic.List<Vector3>();
            var triangles = new System.Collections.Generic.List<int>();
            // Top and bottom: the shaft (two triangles) and the head (one; the shaft's top corners lie on its base).
            int[][] faces = { new[] { 0, 1, 2 }, new[] { 0, 2, 6 }, new[] { 3, 4, 5 } };
            foreach (float y in new[] { half, -half })
            {
                int start = vertices.Count;
                foreach (Vector2 p in outline) vertices.Add(new Vector3(p.x, y, p.y));
                foreach (int[] f in faces)
                {
                    if (y > 0f) { triangles.Add(start + f[0]); triangles.Add(start + f[2]); triangles.Add(start + f[1]); }
                    else { triangles.Add(start + f[0]); triangles.Add(start + f[1]); triangles.Add(start + f[2]); }
                }
            }
            // The edges.
            for (int i = 0; i < outline.Length; i++)
            {
                Vector2 a = outline[i], b = outline[(i + 1) % outline.Length];
                int start = vertices.Count;
                vertices.Add(new Vector3(a.x, half, a.y));
                vertices.Add(new Vector3(b.x, half, b.y));
                vertices.Add(new Vector3(b.x, -half, b.y));
                vertices.Add(new Vector3(a.x, -half, a.y));
                triangles.AddRange(new[] { start, start + 1, start + 2, start, start + 2, start + 3 });
            }
            var mesh = new Mesh { name = "Course Arrow" };
            mesh.SetVertices(vertices);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
