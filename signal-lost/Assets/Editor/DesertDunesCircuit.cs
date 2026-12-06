using System.Collections.Generic;
using UnityEngine;
using Random = System.Random;

namespace SignalLost.Editor
{
    /// <summary>
    /// The Causeway Ruins' loop (docs/desert-revamp.md, 12-05 space rework; it replaces the Dustbowl Speedway's go-kart
    /// circuit). Lawson: "entirely redesign the track while keeping its play functionality ... The track should be entirely
    /// replaced with natural structures or sci fi ruins ... i want more variety in the terrain". It plays as the circuit did:
    /// a closed loop 16 m wide and about 455 m round the salt flat, two paths crossing the infield, boost glyphs, a jump,
    /// ripples, a kicker, a chicane, shield pickups and the kill count along it. But it is an ancient alien causeway now:
    /// <list type="bullet">
    /// <item><b>The south straight</b> (the start, under a ruined gate whose glyph crystals count you in), past Vrenn's crash
    /// site and a ruined colonnade, at the salt flat's level.</item>
    /// <item><b>The High Causeway</b> up the east side: the road climbs onto a paved embankment 5 m up, lined with broken
    /// parapets, under a fallen ring arch, with the tabletop rock on its top, and winds down to the north-east bend.</item>
    /// <item><b>The north side</b> doubles back round a point in the infield (the V), past Cindermaw's hill.</item>
    /// <item><b>The Gully</b> down the west side: the road sinks 3.5 m into a rock-walled channel with fallen columns as its
    /// chicane, a natural sandstone arch over it and rock fins and hoodoos on its banks.</item>
    /// </list>
    /// No painted lines, checkers, kerbs or skid marks: worn stone edges and rubble instead.
    /// </summary>
    public static partial class DesertDunesBuilder
    {
        /// <summary>The loop's control points, anticlockwise seen from above, starting on the south straight.</summary>
        private static readonly Vector2[] CircuitControl =
        {
            new Vector2(55f, -102f), new Vector2(92f, -112f), new Vector2(128f, -106f), new Vector2(152f, -92f), // south straight
            new Vector2(160f, -70f), new Vector2(146f, -54f), new Vector2(158f, -36f), new Vector2(166f, -14f),   // the High Causeway
            new Vector2(150f, 0f), new Vector2(124f, -6f), new Vector2(108f, -28f), new Vector2(90f, -10f),       // the north and its V
            new Vector2(64f, 0f), new Vector2(44f, -14f), new Vector2(36f, -42f), new Vector2(48f, -62f), new Vector2(38f, -84f), // the Gully
        };
        /// <summary>The road's height over the salt flat at each control point (m): up onto the causeway, down into the gully.</summary>
        private static readonly float[] CircuitControlRise = { 0f, 0f, 0f, 1.5f, 4.5f, 5f, 5f, 4f, 1.5f, 0f, 0f, 0f, -1f, -3.5f, -3.5f, -2f, -0.5f };
        public const float CircuitHalfWidth = 8f, CircuitShoulder = 10f;
        /// <summary>Where the ruined gate (the count-in crystals) spans the south straight, Vrenn's crash site beside it.</summary>
        private const float StartAlong = 0.045f;
        /// <summary>Where Cindermaw's tunnel opens onto the track (the north side, its hill outside the loop).</summary>
        private const float TunnelAlong = 0.545f;
        /// <summary>Cindermaw's home and the infield's middle (the salt flat).</summary>
        public static readonly Vector2 CircuitCentre = new Vector2(112f, -52f);

        private static Vector2[] circuitLine;
        private static float[] circuitRise;

        /// <summary>The centreline, densely sampled (about every 2 m), closed (the last point joins the first).</summary>
        public static Vector2[] CircuitLine { get { if (circuitLine == null) BuildCircuitLine(); return circuitLine; } }

        /// <summary>The road's height over the salt flat at each sample of <see cref="CircuitLine"/>.</summary>
        private static float[] CircuitRiseLine { get { if (circuitRise == null) BuildCircuitLine(); return circuitRise; } }

        private static void BuildCircuitLine()
        {
            var points = new List<Vector2>();
            var rise = new List<float>();
            int n = CircuitControl.Length;
            for (int i = 0; i < n; i++)
            {
                Vector2 p0 = CircuitControl[(i - 1 + n) % n], p1 = CircuitControl[i], p2 = CircuitControl[(i + 1) % n], p3 = CircuitControl[(i + 2) % n];
                float r0 = CircuitControlRise[(i - 1 + n) % n], r1 = CircuitControlRise[i], r2 = CircuitControlRise[(i + 1) % n], r3 = CircuitControlRise[(i + 2) % n];
                int steps = Mathf.Max(4, Mathf.CeilToInt(Vector2.Distance(p1, p2) / 2f));
                for (int s = 0; s < steps; s++)
                {
                    float t = s / (float)steps, t2 = t * t, t3 = t2 * t;
                    points.Add(0.5f * (2f * p1 + (-p0 + p2) * t + (2f * p0 - 5f * p1 + 4f * p2 - p3) * t2 + (-p0 + 3f * p1 - 3f * p2 + p3) * t3));
                    rise.Add(0.5f * (2f * r1 + (-r0 + r2) * t + (2f * r0 - 5f * r1 + 4f * r2 - r3) * t2 + (-r0 + 3f * r1 - 3f * r2 + r3) * t3));
                }
            }
            circuitLine = points.ToArray();
            circuitRise = rise.ToArray();
        }

        /// <summary>The road's height over the salt flat a fraction of the way round.</summary>
        private static float CircuitRise(float along)
        {
            float[] rise = CircuitRiseLine;
            float f = Mathf.Repeat(along, 1f) * rise.Length;
            int i = Mathf.FloorToInt(f) % rise.Length;
            return Mathf.Lerp(rise[i], rise[(i + 1) % rise.Length], f - Mathf.Floor(f));
        }

        /// <summary>Metres from the centreline, with the nearest sample's index.</summary>
        public static float CircuitDistance(Vector2 p, out int index)
        {
            Vector2[] line = CircuitLine;
            float best = float.MaxValue;
            index = 0;
            for (int i = 0; i < line.Length; i++)
            {
                Vector2 a = line[i], b = line[(i + 1) % line.Length];
                Vector2 ab = b - a;
                float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / Mathf.Max(1e-6f, ab.sqrMagnitude));
                float d = (p - (a + ab * t)).sqrMagnitude;
                if (d < best) { best = d; index = i; }
            }
            return Mathf.Sqrt(best);
        }

        /// <summary>A point a fraction of the way round, with its direction of travel.</summary>
        private static Vector2 CircuitAt(float along, out Vector2 tangent)
        {
            Vector2[] line = CircuitLine;
            float f = Mathf.Repeat(along, 1f) * line.Length;
            int i = Mathf.FloorToInt(f) % line.Length;
            Vector2 a = line[i], b = line[(i + 1) % line.Length];
            tangent = (b - a).normalized;
            return Vector2.Lerp(a, b, f - Mathf.Floor(f));
        }

        /// <summary>The way out of the infield at a sample (to the right of travel: the loop runs anticlockwise).</summary>
        private static Vector2 CircuitOutward(Vector2 tangent) => new Vector2(tangent.y, -tangent.x);

        // Presses the road (and its shoulders, blending back into the dunes) to its own height (the salt flat's level, up on
        // the causeway or down in the gully), the infield paths to theirs, and the pads the buildings stand on with it.
        private static float Circuit(float x, float z, float h)
        {
            Vector2 p = new Vector2(x, z);
            // A cheap reject: nothing farther than the loop's reach from its middle.
            if ((p - CircuitCentre).sqrMagnitude > 135f * 135f) return h;
            float d = CircuitDistance(p, out int index);
            // The flat's edge wanders and its banks are sometimes steep, sometimes long (natural ground, not a road's
            // even verge: 12-05). Never narrower than the drivable half-width.
            float wander = Mathf.PerlinNoise(index * 0.045f, 3.7f), bank = Mathf.PerlinNoise(index * 0.03f, 11.2f);
            float edge = CircuitHalfWidth + 3.5f * wander, shoulder = CircuitShoulder * (0.55f + 0.9f * bank);
            float wc = 1f - SmoothStep01(edge, edge + shoulder, d);
            float wp = 1f - SmoothStep01(PathHalfWidth, PathHalfWidth + 6f, PathDistance(p, out float pathRise));
            float weight = wc + wp, target = wc * (SaltLevel + CircuitRiseLine[index]) + wp * (SaltLevel + pathRise), flat = Mathf.Max(wc, wp);
            foreach ((Vector2 centre, float radius, float rise) in SpeedwayPads)
            {
                float wpad = 1f - SmoothStep01(radius, radius + 9f, Vector2.Distance(p, centre));
                weight += wpad;
                target += wpad * (SaltLevel + rise);
                flat = Mathf.Max(flat, wpad);
            }
            return flat <= 0f || weight <= 0f ? h : Mathf.Lerp(h, target / weight, flat);
        }

        private static bool OnCircuit(Vector2 p, float margin)
        {
            if ((p - CircuitCentre).sqrMagnitude > 145f * 145f) return false;
            if (CircuitDistance(p, out _) < CircuitHalfWidth + 4f + margin) return true;
            if (PathDistance(p) < PathHalfWidth + 3f + margin) return true;
            foreach ((Vector2 centre, float radius, float _) in SpeedwayPads)
                if (Vector2.Distance(p, centre) < radius + 6f + margin) return true;
            return false;
        }

        private static (Vector2 centre, float radius, float rise)[] speedwayPads;

        /// <summary>
        /// Level ground beside the road for Vrenn's crash site (the wreck, its scattered parts, Vrenn), the ruined colonnade
        /// and Cindermaw's tunnel, each at the road's height beside it. Scatter keeps off them too.
        /// </summary>
        private static (Vector2 centre, float radius, float rise)[] SpeedwayPads
        {
            get
            {
                if (speedwayPads != null) return speedwayPads;
                Vector2 gate = CircuitAt(StartAlong, out Vector2 t), o = CircuitOutward(t);
                Vector2 far = CircuitAt(TunnelAlong, out Vector2 farT);
                float w = CircuitHalfWidth;
                speedwayPads = new[]
                {
                    (CrashSiteCentre, 20f, CircuitRise(StartAlong)),                    // Vrenn's crash site
                    (gate + o * (w + 13f) + t * 46f, 15f, CircuitRise(StartAlong + 0.1f)), // the colonnade
                    (far + CircuitOutward(farT) * (w + 6f), 9f, CircuitRise(TunnelAlong)),  // the tunnel
                };
                return speedwayPads;
            }
        }

        /// <summary>The middle of Vrenn's crash site, outside the south straight just past the gate.</summary>
        private static Vector2 CrashSiteCentre
        {
            get
            {
                Vector2 gate = CircuitAt(StartAlong, out Vector2 t);
                return gate + CircuitOutward(t) * (CircuitHalfWidth + 17f) + t * 6f;
            }
        }

        // ---------- The road and its dressing ----------

        private static void BuildCircuit(Transform parent, Random rng)
        {
            Vector2[] line = CircuitLine;
            int n = line.Length;
            var tangents = new Vector2[n];
            var turn = new float[n];
            for (int i = 0; i < n; i++) tangents[i] = (line[(i + 1) % n] - line[(i - 1 + n) % n]).normalized;
            for (int i = 0; i < n; i++) turn[i] = Vector2.SignedAngle(tangents[(i - 3 + n) % n], tangents[(i + 3) % n]); // + is left (anticlockwise)

            // No road (Lawson, 12-05: "I want to entirely remove the track as it currently reads very much like a road. I
            // want it to be made of normal environmental structures"): the loop is the ground itself, which Circuit() presses
            // into a wash on the flat, a ridge up the causeway and a gully, its line kept by rock and ruins alone. Its
            // centreline still steers TrackWaves (invisible data). On some bends, a ruin block off the inside; on the
            // outside of the tight ones, a rock fin or two.
            Transform rubble = Group("Corner Rubble", parent), banks = Group("Corner Rocks", parent);
            for (int i = 0; i < n; i += 3)
            {
                float bend = turn[i];
                if (Mathf.Abs(bend) < 12f || OnFeature(i / (float)n, 0.005f)) continue;
                Vector2 t = tangents[i], outward = CircuitOutward(t) * Mathf.Sign(bend) * -1f; // the outside of this bend
                if (rng.NextDouble() < 0.45)
                {
                    Vector2 inside = line[i] - outward * (CircuitHalfWidth + Range(rng, 1.5f, 4f)) + t * Range(rng, -2f, 2f);
                    if (PathDistance(inside) >= PathHalfWidth + 2f)
                        Prop("DesertRuinBlocks", "Ruin Blocks", rubble, OnGround(inside.x, inside.y, 0.15f), Quaternion.Euler(0f, Range(rng, 0f, 360f), 0f), Collision.Mesh);
                }
                if (Mathf.Abs(bend) < 18f || rng.NextDouble() < 0.4) continue;
                Vector2 outer = line[i] + outward * (CircuitHalfWidth + Range(rng, 3f, 6f)) + t * Range(rng, -2.5f, 2.5f);
                if (PathDistance(outer) < PathHalfWidth + 3f) continue;
                Quaternion lie = Quaternion.LookRotation(new Vector3(t.x, 0f, t.y)) * Quaternion.Euler(0f, Range(rng, -25f, 25f), 0f);
                Scenery("DesertRockFin", "Rock Fin", banks, OnGround(outer.x, outer.y, 0.4f), lie, Vector3.one * Range(rng, 0.55f, 0.85f), Collision.Mesh);
            }

            BuildTrackFeatures(parent);
            BuildInfieldPaths(parent);
            BuildRuinsAndRocks(parent, rng);
        }

        // ---------- The track's features ----------
        // The go-kart features' jobs, as ruins and rock (12-05 space rework): glyph boosters, the tabletop as a sandstone
        // table up on the causeway, ripples of stone on the north side, a tipped causeway slab as the kicker on the south
        // straight's outside lane, fallen columns as the chicane down the gully, a fallen ring arch over the causeway and a
        // natural sandstone arch over the gully.
        private const float JumpAlong = 0.402f, WhoopsAlong = 0.627f, KickerAlong = 0.14f, ArchAlong = 0.745f, GantryAlong = 0.3f;
        private static readonly float[] ChicaneAlong = { 0.788f, 0.808f, 0.828f, 0.848f };
        private static readonly float[] BoostAlong = { 0.105f, 0.205f, 0.912f };
        /// <summary>Where the shield pickups stand round the loop (the story installs them).</summary>
        private static readonly float[] ShieldAlong = { 0.175f, 0.47f, 0.87f };

        /// <summary>A spot a fraction of the way round, <paramref name="across"/> metres out of the infield, facing along.</summary>
        private static Vector2 CircuitSpot(float along, float across, out Quaternion facing)
        {
            Vector2 p = CircuitAt(along, out Vector2 t);
            facing = Quaternion.LookRotation(new Vector3(t.x, 0f, t.y));
            return p + CircuitOutward(t) * across;
        }

        /// <summary>Whether a fraction of the way round is on one of the track's features (no lava or rubble there).</summary>
        private static bool OnFeature(float along, float margin)
        {
            float Near(float a, float b) => Mathf.Abs(Mathf.DeltaAngle(a * 360f, b * 360f)) / 360f;
            if (Near(along, JumpAlong) < 0.024f + margin || Near(along, WhoopsAlong) < 0.022f + margin || Near(along, KickerAlong) < 0.012f + margin) return true;
            foreach (float b in BoostAlong) if (Near(along, b) < 0.01f + margin) return true;
            foreach (float b in ShieldAlong) if (Near(along, b) < 0.006f + margin) return true;
            foreach (float b in ChicaneAlong) if (Near(along, b) < 0.004f + margin) return true;
            return false;
        }

        private static void BuildTrackFeatures(Transform parent)
        {
            Transform group = Group("Track Features", parent);
            Vector2 at = CircuitSpot(JumpAlong, 0f, out Quaternion facing);
            Seated("DesertRockTable", "Sandstone Table (jump)", group, at, facing, 7.5f, 8.5f, Collision.Mesh);
            at = CircuitSpot(WhoopsAlong, 0f, out facing);
            Seated("DesertStoneRipples", "Stone Ripples", group, at, facing, 7.6f, 8f, Collision.Mesh);
            at = CircuitSpot(KickerAlong, CircuitHalfWidth - 4.1f, out facing);
            Seated("DesertTiltedSlab", "Tipped Causeway Slab (kicker)", group, at, facing, 3.3f, 3.2f, Collision.Mesh);
            for (int i = 0; i < ChicaneAlong.Length; i++)
            {
                // Alternate sides, each 6 m in from its edge; the broken end (the model's +X) points at the gap.
                float side = i % 2 == 0 ? -1f : 1f;
                at = CircuitSpot(ChicaneAlong[i], side * (CircuitHalfWidth - 3.1f), out facing);
                Transform column = Seated("DesertFallenColumn", $"Fallen Column {i + 1}", group, at, facing, 3.3f, 1f, Collision.Mesh);
                if (side > 0f) column.localScale = new Vector3(-1f, 1f, 1f);
            }
            at = CircuitSpot(GantryAlong, 0f, out facing);
            Prop("DesertRuinArch", "Fallen Ring Arch", group, OnGround(at.x, at.y, 0.2f), facing, Collision.Mesh);
            at = CircuitSpot(ArchAlong, 0f, out facing);
            Prop("DesertSandArch", "Sandstone Arch (over the gully)", group, OnGround(at.x, at.y, 0.3f), facing, Collision.Mesh);
            for (int i = 0; i < BoostAlong.Length; i++)
            {
                at = CircuitSpot(BoostAlong[i], 0f, out facing);
                BoostPad($"Boost Glyph {i + 1}", group, at, facing);
            }
        }

        // A boost glyph: the stone slab a hair over the highest ground under it, a tall trigger over it.
        private static void BoostPad(string name, Transform group, Vector2 at, Quaternion facing)
        {
            Transform pad = Seated("DesertGlyphBooster", name, group, at, facing, 3f, 2.6f, Collision.None, true);
            var box = pad.gameObject.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.center = new Vector3(0f, 1.2f, 0f);
            box.size = new Vector3(6f, 2.4f, 5f);
            var boost = pad.gameObject.AddComponent<SignalLost.Story.KartBoostPad>();
            var data = new UnityEditor.SerializedObject(boost);
            data.FindProperty("chevrons").objectReferenceValue = pad.GetComponentInChildren<MeshRenderer>();
            data.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>
        /// Stands a ground feature on the ground under it (Lawson, 12-05: pads and slabs floated over dips). A plane is fitted
        /// to the ground over its footprint (half-sizes across and along); the feature stands at the plane's height at its
        /// middle, a touch sunk, tilted to the plane. The rock features' sides run 0.6 m below their origins
        /// (tools/blender/desert_ruins.py), so the ground's own bumps under the plane never leave a gap.
        /// </summary>
        private static Transform Seated(string model, string name, Transform group, Vector2 at, Quaternion facing, float halfAcross, float halfAlong,
            Collision collision, bool moves = false)
        {
            Vector3 position = GroundFit(at, facing, halfAcross, halfAlong, out Quaternion tilted, out float below);
            float sink = 0.04f + Mathf.Max(0f, below - 0.45f);
            return Prop(model, name, group, position + Vector3.down * sink, tilted, collision, moves);
        }

        /// <summary>
        /// A puddle laid on the ground (12-05): one of the domed DesertLavaPuddle meshes, tilted to the ground's slope over
        /// its footprint and just above it, with the given material on every slot. <paramref name="scale"/> is its radius
        /// across, its height scale and its radius along (the mesh's radius is about 1).
        /// </summary>
        private static Renderer Puddle(string model, string name, Transform group, Vector2 at, Quaternion facing, Vector3 scale, Material material,
            float lift = 0.03f)
        {
            Vector3 position = GroundFit(at, facing, scale.x * 0.8f, scale.z * 0.8f, out Quaternion tilted, out _);
            Transform pool = Prop(model, name, group, position + Vector3.up * lift, tilted, Collision.None, true);
            pool.localScale = scale;
            var renderer = pool.GetComponentInChildren<Renderer>();
            var mats = new Material[renderer.sharedMaterials.Length];
            for (int i = 0; i < mats.Length; i++) mats[i] = material;
            renderer.sharedMaterials = mats;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return renderer;
        }

        /// <summary>
        /// The plane that best fits the ground over a footprint (half-sizes across and along): its height at the middle,
        /// the rotation that tilts <paramref name="facing"/> onto it, and how far the ground dips below it at most.
        /// </summary>
        private static Vector3 GroundFit(Vector2 at, Quaternion facing, float halfAcross, float halfAlong, out Quaternion tilted, out float below)
        {
            Vector3 right = facing * Vector3.right, forward = facing * Vector3.forward;
            float sum = 0f, su = 0f, sv = 0f, uu = 0f, vv = 0f;
            below = 0f;
            var heights = new float[5, 5];
            for (int i = -2; i <= 2; i++)
                for (int j = -2; j <= 2; j++)
                {
                    float u = halfAcross * i / 2f, v = halfAlong * j / 2f;
                    Vector3 q = new Vector3(at.x, 0f, at.y) + right * u + forward * v;
                    float h = Ground(q.x, q.z);
                    heights[i + 2, j + 2] = h;
                    sum += h; su += h * u; sv += h * v; uu += u * u; vv += v * v;
                }
            float mid = sum / 25f, slopeAcross = su / uu, slopeAlong = sv / vv;
            // How far the ground dips under the plane (the most the skirt has to hide), so a hollow can pull the feature down.
            for (int i = -2; i <= 2; i++)
                for (int j = -2; j <= 2; j++)
                    below = Mathf.Max(below, mid + slopeAcross * halfAcross * i / 2f + slopeAlong * halfAlong * j / 2f - heights[i + 2, j + 2]);
            Vector3 normal = (Vector3.up - right * slopeAcross - forward * slopeAlong).normalized;
            tilted = Quaternion.FromToRotation(Vector3.up, normal) * facing;
            return new Vector3(at.x, mid, at.y);
        }

        /// <summary>
        /// Where to lay a puddle: the ground's average over its footprint (half-sizes across and along), a touch up. Not
        /// its highest point, which floated it over dips (12-05); a puddle's thin rim may dip under a bump instead.
        /// </summary>
        private static Vector3 OnTop(Vector2 at, Quaternion facing, float halfAcross, float halfAlong)
        {
            Vector3 right = facing * Vector3.right, forward = facing * Vector3.forward;
            float sum = 0f;
            for (int i = -2; i <= 2; i++)
                for (int j = -2; j <= 2; j++)
                {
                    Vector3 q = new Vector3(at.x, 0f, at.y) + right * (halfAcross * i / 2f) + forward * (halfAlong * j / 2f);
                    sum += Ground(q.x, q.z);
                }
            return new Vector3(at.x, sum / 25f + 0.01f, at.y);
        }

        // Natural structures and more ruins round the loop (Lawson: "more variety in the terrain"): obelisks in the infield's
        // quarters and beside the causeway, rock fins, boulders and dead trees on the gully's banks, hoodoos outside its
        // bend, balanced rocks and spindle trees on the dunes round the outside.
        private static void BuildRuinsAndRocks(Transform parent, Random rng)
        {
            Transform group = Group("Ruins and Rocks", parent);
            bool Clear(Vector2 p, float margin) => CircuitDistance(p, out _) > CircuitHalfWidth + margin && PathDistance(p) > PathHalfWidth + margin &&
                                                   Vector2.Distance(p, CrashSiteCentre) > 24f;
            // Obelisks in the infield's four quarters (dodge round them).
            foreach (Vector2 at in new[] { new Vector2(126f, -32f), new Vector2(128f, -80f), new Vector2(74f, -76f), new Vector2(72f, -36f) })
                if (Clear(at, 6f))
                    Prop("DesertRuinObelisk", "Obelisk", group, OnGround(at.x, at.y, 0.3f), Quaternion.Euler(0f, Range(rng, 0f, 360f), 0f), Collision.Mesh);
            // Along the outside: something every so often, by section.
            Vector2[] line = CircuitLine;
            int n = line.Length;
            for (int i = 0; i < n; i += 5)
            {
                float along = i / (float)n, rise = CircuitRiseLine[i];
                Vector2 t = (line[(i + 1) % n] - line[(i - 1 + n) % n]).normalized, o = CircuitOutward(t);
                float side = rng.NextDouble() < 0.7 ? 1f : -1f; // mostly outside
                Vector2 at = line[i] + o * side * (CircuitHalfWidth + Range(rng, 5f, 12f));
                if (!Clear(at, 3.5f) || OnFeature(along, 0.01f)) continue;
                Quaternion spin = Quaternion.Euler(0f, Range(rng, 0f, 360f), 0f);
                double roll = rng.NextDouble();
                if (rise < -1f)
                {
                    // The gully's banks: rock fins and boulders, the odd dead tree.
                    if (roll < 0.5) Scenery("DesertRockFin", "Gully Rock Fin", group, OnGround(at.x, at.y, 0.4f), spin, Vector3.one * Range(rng, 0.7f, 1.1f), Collision.Mesh);
                    else if (roll < 0.75) Scenery("DesertDeadTree" + (rng.NextDouble() < 0.5 ? "A" : "B"), "Dead Tree", group, OnGround(at.x, at.y, 0.1f), spin, Vector3.one * Range(rng, 0.8f, 1.1f), Collision.Trunk);
                    else Scenery("DesertBalancedRock", "Gully Boulder", group, OnGround(at.x, at.y, 0.6f), spin, Vector3.one * Range(rng, 0.45f, 0.7f), Collision.Mesh);
                }
                else if (rise > 2.4f)
                {
                    // Beside the causeway: fallen blocks and obelisks below its walls.
                    if (side < 0f) continue;
                    Vector2 below = line[i] + o * (CircuitHalfWidth + Range(rng, 12f, 18f));
                    if (!Clear(below, 4f)) continue;
                    if (roll < 0.35) Prop("DesertRuinObelisk", "Obelisk", group, OnGround(below.x, below.y, 0.4f), spin, Collision.Mesh);
                    else Prop("DesertRuinBlocks", "Fallen Blocks", group, OnGround(below.x, below.y, 0.1f), spin, Collision.Mesh);
                }
                else
                {
                    if (roll < 0.3) Scenery("DesertBalancedRock", "Balanced Rock", group, OnGround(at.x, at.y, 0.5f), spin, Vector3.one * Range(rng, 0.6f, 0.9f), Collision.Mesh);
                    else if (roll < 0.55) Scenery("DesertSpindleTree" + (rng.NextDouble() < 0.5 ? "A" : "B"), "Spindle Tree", group, OnGround(at.x, at.y, 0.1f), spin, Vector3.one, Collision.Trunk);
                    else if (roll < 0.75) Prop("DesertRuinBlocks", "Ruin Blocks", group, OnGround(at.x, at.y, 0.1f), spin, Collision.Mesh);
                }
            }
            // Hoodoos standing outside the gully's bend, and two more by the north-east bend.
            foreach ((Vector2 at, string model) in new[] { (new Vector2(18f, -30f), "DesertHoodooA"), (new Vector2(22f, -52f), "DesertHoodooB"), (new Vector2(30f, 6f), "DesertHoodooC"),
                         (new Vector2(184f, -6f), "DesertHoodooB"), (new Vector2(178f, 16f), "DesertHoodooA") })
                if (Clear(at, 8f))
                    Scenery(model, "Hoodoo", group, OnGround(at.x, at.y, 0.5f), Quaternion.Euler(0f, Range(rng, 0f, 360f), 0f), Vector3.one * Range(rng, 0.8f, 1f), Collision.Mesh);
        }

        // ---------- Paths through the infield ----------
        // Two packed-earth paths cross the infield in an X: one from the south straight to the V on the north side, one
        // from the High Causeway's kink down to the gully's. Each ramps from the loop's height at its ends to the salt flat.
        // A tipped slab (kicker) on the north-south one, a boost glyph on the east-west one, a shield pickup where they cross.
        public const float PathHalfWidth = 5f;
        public static readonly Vector2 PathCrossing = new Vector2(100f, -54f);
        private static Vector2[][] infieldPaths;
        private static float[][] infieldPathRise;

        /// <summary>The infield paths' centrelines (open, ends on the loop's centreline), sampled about every 2 m.</summary>
        public static Vector2[][] InfieldPaths { get { if (infieldPaths == null) BuildInfieldPathLines(); return infieldPaths; } }

        private static void BuildInfieldPathLines()
        {
            // The ends are control points (on the line): the south straight, the V's point; the causeway's kink, the gully's.
            (int from, int to, Vector2 a, Vector2 b)[] routes =
            {
                (1, 10, new Vector2(97f, -84f), new Vector2(104f, -38f)),
                (5, 15, new Vector2(124f, -56f), new Vector2(72f, -56f)),
            };
            infieldPaths = new Vector2[routes.Length][];
            infieldPathRise = new float[routes.Length][];
            for (int r = 0; r < routes.Length; r++)
            {
                (int from, int to, Vector2 a, Vector2 b) = routes[r];
                Vector2[] path = OpenSpline(new[] { CircuitControl[from], a, PathCrossing, b, CircuitControl[to] });
                float r0 = CircuitControlRise[from], r1 = CircuitControlRise[to];
                var rise = new float[path.Length];
                for (int i = 0; i < path.Length; i++)
                {
                    float t = i / (float)(path.Length - 1);
                    rise[i] = r0 * (1f - Mathf.SmoothStep(0f, 1f, t / 0.38f)) + r1 * Mathf.SmoothStep(0f, 1f, (t - 0.62f) / 0.38f);
                }
                infieldPaths[r] = path;
                infieldPathRise[r] = rise;
            }
        }

        private static Vector2[] OpenSpline(Vector2[] control)
        {
            var points = new List<Vector2>();
            int n = control.Length;
            for (int i = 0; i < n - 1; i++)
            {
                Vector2 p0 = control[Mathf.Max(0, i - 1)], p1 = control[i], p2 = control[i + 1], p3 = control[Mathf.Min(n - 1, i + 2)];
                int steps = Mathf.Max(4, Mathf.CeilToInt(Vector2.Distance(p1, p2) / 2f));
                for (int st = 0; st < steps; st++)
                {
                    float t = st / (float)steps, t2 = t * t, t3 = t2 * t;
                    points.Add(0.5f * (2f * p1 + (-p0 + p2) * t + (2f * p0 - 5f * p1 + 4f * p2 - p3) * t2 + (-p0 + 3f * p1 - 3f * p2 + p3) * t3));
                }
            }
            points.Add(control[n - 1]);
            return points.ToArray();
        }

        /// <summary>Metres from the nearest infield path's centreline.</summary>
        private static float PathDistance(Vector2 p) => PathDistance(p, out _);

        /// <summary>Metres from the nearest infield path's centreline, and that path's height over the salt flat there.</summary>
        private static float PathDistance(Vector2 p, out float rise)
        {
            float best = float.MaxValue;
            rise = 0f;
            Vector2[][] paths = InfieldPaths;
            for (int r = 0; r < paths.Length; r++)
            {
                Vector2[] path = paths[r];
                for (int i = 0; i < path.Length - 1; i++)
                {
                    Vector2 a = path[i], ab = path[i + 1] - a;
                    float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / Mathf.Max(1e-6f, ab.sqrMagnitude));
                    float d = (p - (a + ab * t)).sqrMagnitude;
                    if (d < best) { best = d; rise = Mathf.Lerp(infieldPathRise[r][i], infieldPathRise[r][i + 1], t); }
                }
            }
            return Mathf.Sqrt(best);
        }

        /// <summary>A point a fraction of the way along an infield path, with its direction.</summary>
        private static Vector2 PathAt(Vector2[] path, float along, out Vector2 tangent)
        {
            float f = Mathf.Clamp01(along) * (path.Length - 1);
            int i = Mathf.Min(Mathf.FloorToInt(f), path.Length - 2);
            tangent = (path[i + 1] - path[i]).normalized;
            return Vector2.Lerp(path[i], path[i + 1], f - i);
        }

        private static void BuildInfieldPaths(Transform parent)
        {
            Transform group = Group("Infield Paths", parent);
            // No surface: the paths are pressed into the ground like the loop.
            // A kicker slab on the north-south path (north of the crossing), a boost glyph on the east-west one (east of it).
            // The slab fills one side only: the paths are two-way and its back is a drop, so there's a lane past it.
            Vector2 at = PathAt(InfieldPaths[0], 0.72f, out Vector2 t);
            at += CircuitOutward(t) * (PathHalfWidth - 3.4f);
            Quaternion facing = Quaternion.LookRotation(new Vector3(t.x, 0f, t.y));
            Seated("DesertTiltedSlab", "Infield Tipped Slab", group, at, facing, 3.3f, 3.2f, Collision.Mesh);
            at = PathAt(InfieldPaths[1], 0.32f, out t);
            BoostPad("Infield Boost Glyph", group, at, Quaternion.LookRotation(new Vector3(t.x, 0f, t.y)));
        }

        /// <summary>The infield paths in the world (for TrackWaves), on the ground.</summary>
        private static Vector3[][] InfieldPathsWorld()
        {
            var world = new Vector3[InfieldPaths.Length][];
            for (int p = 0; p < InfieldPaths.Length; p++)
            {
                world[p] = new Vector3[InfieldPaths[p].Length];
                for (int i = 0; i < InfieldPaths[p].Length; i++) world[p][i] = OnGround(InfieldPaths[p][i].x, InfieldPaths[p][i].y);
            }
            return world;
        }

        /// <summary>The loop's centreline in the world (for TrackWaves), on the ground.</summary>
        private static Vector3[] CircuitWorldLine()
        {
            Vector2[] line = CircuitLine;
            var world = new Vector3[line.Length];
            for (int i = 0; i < line.Length; i++) world[i] = OnGround(line[i].x, line[i].y);
            return world;
        }
    }
}
