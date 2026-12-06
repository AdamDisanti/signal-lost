using System.Collections.Generic;
using SignalLost.Effects;
using UnityEngine;
using UnityEngine.Rendering;

namespace SignalLost.Melee
{
    /// <summary>
    /// The boss the combo would start on right now (<see cref="BossCombo.Selected"/>: in range, in the crosshair, with
    /// the rage and the knuckles; Adam, 12-06: "make it more clear when the player can select the boss"). A blue,
    /// clearly outlined column wraps the boss: bright rings at its feet and over its head joined by upright edges, a
    /// faint see-through wall between them, all pulsing, and big sparks of energy shooting outwards off the rings.
    /// One instance, owned by <see cref="BossCombo"/>, moved onto whichever boss is selected.
    /// </summary>
    public sealed class ComboTargetFx : MonoBehaviour
    {
        /// <summary>The outline's blue (bluer than the knuckles' cyan, so it reads as "selected", not "a hit").</summary>
        public static readonly Color Blue = new Color(0.25f, 0.55f, 1f);

        private const int RingPoints = 48, Edges = 8;

        private LineRenderer bottom, top, bottomGlow, topGlow;
        private readonly List<LineRenderer> edges = new List<LineRenderer>();
        private Transform wall;
        private Material wallMaterial;
        private IBossClimb target, wanted;
        private float shownAt, alpha;
        private readonly List<Renderer> renderers = new List<Renderer>();
        private float nextRescan;
        private Bounds bounds;

        /// <summary>The boss the outline is on (null while it's hidden).</summary>
        public IBossClimb Target => target;
        /// <summary>The outline's current size, for checks.</summary>
        public Bounds Area => bounds;
        public bool Showing => target != null && alpha > 0.01f;

        public static ComboTargetFx Create()
        {
            var fx = new GameObject("Boss Combo Target").AddComponent<ComboTargetFx>();
            fx.Build();
            return fx;
        }

        /// <summary>Puts the outline on <paramref name="boss"/>; null fades it out.</summary>
        public void Show(IBossClimb boss)
        {
            wanted = boss;
            if (boss == null || boss == target) return;
            target = boss;
            renderers.Clear();
            nextRescan = 0f;
            alpha = 0f;
            shownAt = Time.time;
            Measure();
            Burst(36); // a flash of sparks the moment it locks on
            SignalLost.Audio.Sfx.PlayAt("hex_zap", bounds.center, 0.6f, 1.4f, 30f);
        }

        private void Build()
        {
            Material line = GaussFx.EnergyMaterial;
            Material soft = GaussFx.SoftMaterial;
            bottom = Line("Ring Bottom", line, RingPoints, true);
            top = Line("Ring Top", line, RingPoints, true);
            bottomGlow = Line("Ring Bottom Glow", soft, RingPoints, true);
            topGlow = Line("Ring Top Glow", soft, RingPoints, true);
            for (int i = 0; i < Edges; i++) edges.Add(Line("Edge " + i, line, 2, false));

            // The see-through wall: an open cylinder (the primitive's caps would cover the boss).
            var go = new GameObject("Wall", typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(transform, false);
            go.GetComponent<MeshFilter>().sharedMesh = Tube();
            wallMaterial = new Material(EffectMaterials.Additive(EffectMaterials.Look.Glow)) { name = "Combo Target Wall (runtime)", hideFlags = HideFlags.DontSave };
            if (wallMaterial.HasProperty("_BaseMap")) wallMaterial.SetTexture("_BaseMap", Texture2D.whiteTexture);
            if (wallMaterial.HasProperty("_MainTex")) wallMaterial.SetTexture("_MainTex", Texture2D.whiteTexture);
            var renderer = go.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = wallMaterial;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            wall = go.transform;
        }

        private LineRenderer Line(string name, Material material, int points, bool loop)
        {
            var line = new GameObject(name).AddComponent<LineRenderer>();
            line.transform.SetParent(transform, false);
            line.sharedMaterial = material;
            line.useWorldSpace = true;
            line.loop = loop;
            line.positionCount = points;
            line.numCapVertices = 2;
            line.shadowCastingMode = ShadowCastingMode.Off;
            line.receiveShadows = false;
            return line;
        }

        private void OnDestroy()
        {
            if (wallMaterial != null) Destroy(wallMaterial);
        }

        private void LateUpdate()
        {
            bool exists = target is Component alive && alive != null;
            bool live = exists && wanted == target && target.CanBeClimbed;
            alpha = Mathf.MoveTowards(alpha, live ? 1f : 0f, Time.deltaTime * (live ? 8f : 5f));
            bool visible = exists && alpha > 0.01f;
            foreach (Transform child in transform)
                if (child.gameObject.activeSelf != visible) child.gameObject.SetActive(visible);
            if (!visible)
            {
                if (!live) target = null;
                return;
            }

            Measure();
            float radius = Mathf.Max(bounds.extents.x, bounds.extents.z) + 0.7f;
            float low = bounds.min.y + 0.1f, high = bounds.max.y + 0.4f;
            Vector3 centre = new Vector3(bounds.center.x, 0f, bounds.center.z);
            float t = Time.time - shownAt;
            float pulse = 0.75f + 0.25f * Mathf.Sin(Time.time * 9f);
            float grow = Mathf.Lerp(1.35f, 1f, Mathf.Clamp01(t / 0.25f)); // snaps in from wider when it locks on
            radius *= grow;
            float spin = Time.time * 40f;

            Ring(bottom, centre, low, radius, 0.16f * pulse, 1f);
            Ring(bottomGlow, centre, low, radius, 0.9f * pulse, 0.55f);
            Ring(top, centre, high, radius * 0.85f, 0.12f * pulse, 1f);
            Ring(topGlow, centre, high, radius * 0.85f, 0.7f * pulse, 0.5f);
            for (int i = 0; i < Edges; i++)
            {
                float a = (spin + i * 360f / Edges) * Mathf.Deg2Rad;
                var dir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                LineRenderer edge = edges[i];
                edge.SetPosition(0, centre + dir * radius + Vector3.up * low);
                edge.SetPosition(1, centre + dir * radius * 0.85f + Vector3.up * high);
                edge.widthMultiplier = 0.07f * pulse;
                edge.startColor = edge.endColor = new Color(Blue.r, Blue.g, Blue.b, alpha * 0.9f);
            }
            wall.position = centre + Vector3.up * low;
            wall.rotation = Quaternion.identity;
            wall.localScale = new Vector3(radius, high - low, radius);
            wallMaterial.SetColor("_BaseColor", new Color(Blue.r, Blue.g, Blue.b, 0.2f * alpha * pulse));

            // Massive sparks shooting out off both rings, all the time it's selected.
            int count = Mathf.CeilToInt(Time.deltaTime * 160f);
            for (int i = 0; i < count; i++)
            {
                float a = Random.value * Mathf.PI * 2f;
                var dir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                bool onTop = Random.value < 0.35f;
                Vector3 at = centre + dir * radius * (onTop ? 0.85f : 1f) + Vector3.up * (onTop ? high : low + Random.Range(0f, 0.4f));
                Vector3 fly = (dir + Vector3.up * Random.Range(0.3f, 1.2f)).normalized;
                ParticleBurst.Spawn(ParticleBurst.Kind.Sparks, at, fly, 1, Random.Range(0.12f, 0.24f), Random.Range(9f, 16f), 20f,
                    Color.Lerp(Blue, Color.white, Random.Range(0.1f, 0.5f)));
            }
            if (Random.value < Time.deltaTime * 6f)
            {
                // Now and then an arc crackles up the wall.
                float a = Random.value * Mathf.PI * 2f;
                var dir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                GaussFx.Bolt(centre + dir * radius + Vector3.up * low, centre + dir * radius * 0.85f + Vector3.up * high, 0.06f, 0.18f);
            }
        }

        private void Ring(LineRenderer line, Vector3 centre, float y, float radius, float width, float strength)
        {
            for (int i = 0; i < RingPoints; i++)
            {
                float a = i * Mathf.PI * 2f / RingPoints;
                line.SetPosition(i, centre + new Vector3(Mathf.Cos(a) * radius, y, Mathf.Sin(a) * radius));
            }
            line.widthMultiplier = width;
            Color c = Color.Lerp(Blue, Color.white, 0.25f);
            line.startColor = line.endColor = new Color(c.r, c.g, c.b, alpha * strength);
        }

        private void Burst(int count)
        {
            for (int i = 0; i < count; i++)
            {
                float a = Random.value * Mathf.PI * 2f;
                var dir = new Vector3(Mathf.Cos(a), Random.Range(0.2f, 0.9f), Mathf.Sin(a));
                ParticleBurst.Spawn(ParticleBurst.Kind.Sparks, new Vector3(bounds.center.x, bounds.min.y + 0.3f, bounds.center.z) + new Vector3(dir.x, 0f, dir.z) * Mathf.Max(bounds.extents.x, bounds.extents.z),
                    dir, 1, 0.25f, 18f, 15f, Color.Lerp(Blue, Color.white, 0.4f));
            }
        }

        // The boss's body as it stands: its renderers' bounds (rescanned now and then; bosses swap parts as they go).
        private void Measure()
        {
            var root = (target as Component)?.transform;
            if (root == null) return;
            if (Time.time >= nextRescan || renderers.Count == 0)
            {
                nextRescan = Time.time + 1f;
                renderers.Clear();
                foreach (Renderer r in root.GetComponentsInChildren<Renderer>())
                    if ((r is MeshRenderer || r is SkinnedMeshRenderer) && r.enabled && r.GetComponentInParent<SignalLost.Finale.RobotPart>() == null) renderers.Add(r);
            }
            bool any = false;
            Bounds b = default;
            foreach (Renderer r in renderers)
            {
                if (r == null || !r.enabled || !r.gameObject.activeInHierarchy) continue;
                if (!any) { b = r.bounds; any = true; }
                else b.Encapsulate(r.bounds);
            }
            if (!any) b = new Bounds(target.ClimbCentre, new Vector3(2f, 3f, 2f));
            // Never smaller than a person-sized target, so small bosses still get a clear column.
            b.size = new Vector3(Mathf.Max(b.size.x, 2.2f), Mathf.Max(b.size.y, 2.5f), Mathf.Max(b.size.z, 2.2f));
            bounds = b;
        }

        // An open tube of height 1 and radius 1 from y 0 up, double-sided (the inside shows from within the column).
        private static Mesh Tube()
        {
            const int sides = 32;
            var verts = new List<Vector3>();
            var colors = new List<Color>();
            var tris = new List<int>();
            for (int i = 0; i <= sides; i++)
            {
                float a = i * Mathf.PI * 2f / sides;
                var p = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                verts.Add(p);
                verts.Add(new Vector3(p.x * 0.85f, 1f, p.z * 0.85f));
                colors.Add(Color.white);
                colors.Add(new Color(1f, 1f, 1f, 0.25f)); // brightest at the feet, fading up
            }
            for (int i = 0; i < sides; i++)
            {
                int a = i * 2, b = a + 1, c = a + 2, d = a + 3;
                tris.AddRange(new[] { a, b, c, c, b, d, a, c, b, c, d, b });
            }
            var mesh = new Mesh { name = "Combo Target Tube" };
            mesh.SetVertices(verts);
            mesh.SetColors(colors);
            mesh.SetUVs(0, verts.ConvertAll(v => new Vector2(0.5f, 0.5f)));
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
