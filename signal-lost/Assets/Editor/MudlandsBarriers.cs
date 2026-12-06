using System.Collections.Generic;
using SignalLost.Mudlands;
using UnityEngine;

namespace SignalLost.Editor
{
    /// <summary>
    /// Natural barriers (12-04): the ground itself makes the road blocks real, so nothing needs a sign or a hint.
    /// <list type="bullet">
    /// <item><b>The Bluffs:</b> a rocky, wooded ridge from the ring (south-west) to the Flats road. Between the camp road
    /// and Rotwood the only ways across are round by the Flats or up the Logging Chute, a narrow cutting through the
    /// ridge that the log jam fills wall to wall.</item>
    /// <item><b>The Haul Cut:</b> the haul road runs down a cutting from the edge of Rotwood to a hollow round the still,
    /// so its barricades close the road from bank to bank.</item>
    /// </list>
    /// Both are steep, cliff-faced terrain. The character controller can hop up slopes steeper than its limit, so each
    /// top edge (lip) has a line of trees and rocks with a low invisible fence through them: you can't climb out of the
    /// cutting, or onto the ridge, and walk round a block.
    /// </summary>
    internal static partial class MudlandsBuilder
    {
        // ---------- The Bluffs and the Logging Chute ----------

        private static readonly Vector2[] Bluffs =
        {
            new Vector2(-116f, -150f), new Vector2(-84f, -130f), new Vector2(-54f, -113f), new Vector2(-35f, -97f),
            new Vector2(-26f, -82f), new Vector2(-24.5f, -77f)
        };
        private const float BluffHeight = 8f, BluffCrest = 5f, BluffFlank = 3.5f;
        // The chute's floor (half width) and the run of its walls.
        private const float ChuteFloor = 3.8f, ChuteWall = 2.2f;

        // The ridge's height before the chute is cut through it.
        private static float BluffRaw(Vector2 p)
        {
            float d = DistanceToPath(p, Bluffs);
            float reach = BluffCrest + BluffFlank;
            if (d >= reach) return 0f;
            float profile = d <= BluffCrest ? 1f : 1f - (d - BluffCrest) / BluffFlank;
            return BluffHeight * (1f + 0.18f * Noise(p.x, p.y, 11f, 17f)) * profile;
        }

        // The ridge with the chute cut through it.
        private static float BluffAt(Vector2 p)
        {
            float raw = BluffRaw(p);
            if (raw <= 0f) return 0f;
            float chute = DistanceToPath(p, Shortcuts[0]);
            return raw * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(ChuteFloor, ChuteFloor + ChuteWall, chute));
        }

        // ---------- The Haul Cut ----------

        private static Vector2[] HaulRoad => Roads[7]; // Rotwood, the bend, the bend, the still
        // Where the cutting starts, in metres along the haul road (4 m before the first barricade).
        private const float HaulCutStart = 7f;
        private const float HaulFloor = 4.5f, HaulWall = 2.2f, HaulCrest = 2.4f, HaulOuter = 5f, HaulBank = 5.5f;
        // The hollow round the still at the bottom of the cut.
        private const float HollowRadius = 11f;

        // Distance from p to the path, and how far along the path its closest point is.
        private static float DistanceAlongPath(Vector2 p, Vector2[] path, out float along)
        {
            float best = float.MaxValue, run = 0f;
            along = 0f;
            for (int i = 0; i < path.Length - 1; i++)
            {
                Vector2 a = path[i], b = path[i + 1], ab = b - a;
                float length = ab.magnitude;
                float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / Mathf.Max(0.0001f, ab.sqrMagnitude));
                float d = Vector2.Distance(p, a + ab * t);
                if (d < best) { best = d; along = run + t * length; }
                run += length;
            }
            return best;
        }

        // How far p is beyond the cut's floor (the lane and the hollow), in metres; negative on the floor.
        private static float HaulFloorDistance(Vector2 p, out float along)
        {
            float d = DistanceAlongPath(p, HaulRoad, out along);
            return Mathf.Min(d - HaulFloor, Vector2.Distance(p, HaulEnd) - HollowRadius);
        }

        private static float HaulBankAt(Vector2 p)
        {
            float f = HaulFloorDistance(p, out float along);
            if (f <= 0f || f >= HaulWall + HaulCrest + HaulOuter) return 0f;
            // Beyond the hollow the bank stays; before the start it ends in a steep face.
            float start = Vector2.Distance(p, HaulEnd) < HollowRadius + HaulWall + HaulCrest + HaulOuter ? 1f
                : Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(HaulCutStart - 2.5f, HaulCutStart, along));
            if (start <= 0f) return 0f;
            float profile = f < HaulWall ? f / HaulWall
                : f < HaulWall + HaulCrest ? 1f
                : 1f - Mathf.SmoothStep(0f, 1f, (f - HaulWall - HaulCrest) / HaulOuter);
            return HaulBank * (1f + 0.15f * Noise(p.x, p.y, 9f, 41f)) * profile * start;
        }

        /// <summary>What the barriers add to the ground at p (Height adds it after the roads are smoothed in).</summary>
        private static float BarrierHeight(Vector2 p) => BluffAt(p) + HaulBankAt(p);

        // Fine 2 m terrain cells over the ridge, so its cliffs are sharp.
        private static bool NearBarriers(Vector2 c) => DistanceToPath(c, Bluffs) < BluffCrest + BluffFlank + 3f;

        // ---------- Dressing: lips, talus, trees on top ----------

#if !BARRIER_PREVIEW
        private static void BuildBarrierScenery(MudScenery scenery, Transform parent)
        {
            var random = new System.Random(20261204);
            float R(float a, float b) => a + (float)random.NextDouble() * (b - a);
            var fences = new GameObject("Barrier Fences").transform;
            fences.SetParent(parent, false);
            int ignoreRaycast = LayerMask.NameToLayer("Ignore Raycast");

            void Thing(MudModels.Kind kind, Vector2 p, float scale, bool collide = true)
            {
                (Vector3 at, Vector2 slope) = Footing(kind, p, scale);
                scenery.Place(kind, random.Next(4), at, R(0f, 360f), scale, slope);
                if (!collide) return;
                foreach ((Vector3 centre, Vector3 size) in MudModels.Colliders(kind))
                {
                    var go = new GameObject(kind + " Collider");
                    go.transform.SetParent(parent, false);
                    go.transform.position = at;
                    go.transform.localScale = Vector3.one * scale;
                    var box = go.AddComponent<BoxCollider>();
                    box.center = centre;
                    box.size = size;
                }
            }

            // A lip: points along a top edge (NaN marks a gap), each with a tree or rock now and then and a low fence to the next.
            void Lip(List<Vector2> points)
            {
                for (int i = 0; i < points.Count; i++)
                {
                    Vector2 p = points[i];
                    if (float.IsNaN(p.x)) continue; // a gap in the line (the chute, the lane's mouth, the ring)
                    if (i % 2 == 0)
                    {
                        float roll = (float)random.NextDouble();
                        MudModels.Kind kind = roll < 0.35f ? MudModels.Kind.DeadTree : roll < 0.6f ? MudModels.Kind.Cypress
                            : roll < 0.8f ? MudModels.Kind.Boulder : MudModels.Kind.Rock;
                        Thing(kind, p + new Vector2(R(-0.4f, 0.4f), R(-0.4f, 0.4f)), kind == MudModels.Kind.Rock ? R(1.1f, 1.5f) : R(0.8f, 1.15f));
                    }
                    if (i + 1 >= points.Count) continue;
                    Vector2 q = points[i + 1];
                    float length = Vector2.Distance(p, q);
                    if (float.IsNaN(q.x) || length > 5f) continue;
                    Vector3 a = GroundAt(p), b = GroundAt(q);
                    var fence = new GameObject("Lip Fence");
                    fence.transform.SetParent(fences, false);
                    if (ignoreRaycast >= 0) fence.layer = ignoreRaycast; // shots and aim rays pass; you and the car don't
                    fence.transform.SetPositionAndRotation((a + b) * 0.5f + Vector3.up * 1.6f, Quaternion.LookRotation(new Vector3(q.x - p.x, 0f, q.y - p.y)));
                    fence.AddComponent<BoxCollider>().size = new Vector3(0.5f, 3.2f + Mathf.Abs(a.y - b.y), length + 0.6f);
                }
            }

            bool Inside(Vector2 p) => p.magnitude < PlayRadius - 1f;

            // The Bluffs: both crest edges, round the north-east end, and both edges of the chute's cutting.
            for (int side = -1; side <= 1; side += 2)
            {
                var line = new List<Vector2>();
                for (int i = 0; i < Bluffs.Length - 1; i++)
                {
                    Vector2 a = Bluffs[i], b = Bluffs[i + 1], dir = (b - a).normalized, normal = new Vector2(-dir.y, dir.x) * side;
                    float length = Vector2.Distance(a, b);
                    for (float d = 0f, step = length / Mathf.Ceil(length / 2.6f); d < length + 0.01f; d += step)
                    {
                        Vector2 p = a + dir * d + normal * (BluffCrest - 0.3f);
                        if (!Inside(p) || DistanceToPath(p, Shortcuts[0]) < ChuteFloor + ChuteWall + 0.6f) { line.Add(new Vector2(float.NaN, 0f)); continue; }
                        line.Add(p);
                    }
                }
                Lip(line);
            }
            {
                Vector2 end = Bluffs[Bluffs.Length - 1], dir = (end - Bluffs[Bluffs.Length - 2]).normalized;
                var cap = new List<Vector2>();
                for (float a = -90f; a <= 90f; a += 30f)
                {
                    float r = a * Mathf.Deg2Rad;
                    Vector2 out1 = dir * Mathf.Cos(r) + new Vector2(-dir.y, dir.x) * Mathf.Sin(r);
                    cap.Add(end + out1 * (BluffCrest - 0.3f));
                }
                Lip(cap);
            }
            for (int side = -1; side <= 1; side += 2)
            {
                var line = new List<Vector2>();
                Vector2[] chute = Shortcuts[0];
                for (int i = 0; i < chute.Length - 1; i++)
                {
                    Vector2 a = chute[i], b = chute[i + 1], dir = (b - a).normalized, normal = new Vector2(-dir.y, dir.x) * side;
                    float length = Vector2.Distance(a, b);
                    for (float d = 0f, step = length / Mathf.Ceil(length / 2.2f); d < length + 0.01f; d += step)
                    {
                        Vector2 p = a + dir * d + normal * (ChuteFloor + ChuteWall + 0.3f);
                        line.Add(DistanceToPath(p, Bluffs) < BluffCrest + 0.6f ? p : new Vector2(float.NaN, 0f));
                    }
                }
                Lip(line);
            }
            // Talus at the foot of the cliffs and a few trees up top.
            for (int i = 0; i < Bluffs.Length - 1; i++)
            {
                Vector2 a = Bluffs[i], b = Bluffs[i + 1], dir = (b - a).normalized, normal = new Vector2(-dir.y, dir.x);
                float length = Vector2.Distance(a, b);
                for (float d = R(0f, 3f); d < length; d += R(4f, 7f))
                {
                    Vector2 foot = a + dir * d + normal * (random.NextDouble() < 0.5 ? -1f : 1f) * (BluffCrest + BluffFlank + R(0.3f, 2.2f));
                    if (Inside(foot) && !QuestBlocked(foot) && DistanceToAnyRoad(foot) > 6f)
                        Thing(random.NextDouble() < 0.4 ? MudModels.Kind.Boulder : MudModels.Kind.Rock, foot, R(0.8f, 1.4f));
                    if (random.NextDouble() < 0.45)
                    {
                        Vector2 top = a + dir * d + normal * R(-BluffCrest + 1.6f, BluffCrest - 1.6f);
                        if (Inside(top) && BluffAt(top) > BluffHeight * 0.7f)
                            Thing(random.NextDouble() < 0.6 ? MudModels.Kind.Cypress : MudModels.Kind.Willow, top, R(0.85f, 1.2f));
                    }
                }
            }

            // The Haul Cut: both inner lips down the lane, then round the hollow.
            for (int side = -1; side <= 1; side += 2)
            {
                var line = new List<Vector2>();
                Vector2[] road = HaulRoad;
                float run = 0f;
                for (int i = 0; i < road.Length - 1; i++)
                {
                    Vector2 a = road[i], b = road[i + 1], dir = (b - a).normalized, normal = new Vector2(-dir.y, dir.x) * side;
                    float length = Vector2.Distance(a, b);
                    for (float d = 0f, step = length / Mathf.Ceil(length / 2.4f); d < length + 0.01f; d += step)
                    {
                        Vector2 p = a + dir * d + normal * (HaulFloor + HaulWall + 0.3f);
                        bool keep = run + d >= HaulCutStart - 1f && Vector2.Distance(p, HaulEnd) > HollowRadius + HaulWall - 1f
                                    && HaulFloorDistance(p, out _) > HaulWall - 0.6f && Inside(p);
                        line.Add(keep ? p : new Vector2(float.NaN, 0f));
                    }
                    run += length;
                }
                Lip(line);
            }
            {
                var ring = new List<Vector2>();
                float radius = HollowRadius + HaulWall + 0.3f;
                for (float a = 0f; a < 360f; a += 2.4f / radius * Mathf.Rad2Deg)
                {
                    Vector2 p = HaulEnd + new Vector2(Mathf.Sin(a * Mathf.Deg2Rad), Mathf.Cos(a * Mathf.Deg2Rad)) * radius;
                    bool keep = DistanceToPath(p, HaulRoad) > HaulFloor + HaulWall - 1f && Inside(p);
                    ring.Add(keep ? p : new Vector2(float.NaN, 0f));
                }
                // Start the ring after a gap, so the line doesn't join across the lane's mouth.
                int first = ring.FindIndex(p => float.IsNaN(p.x));
                if (first > 0) { var turned = ring.GetRange(first, ring.Count - first); turned.AddRange(ring.GetRange(0, first)); ring = turned; }
                Lip(ring);
            }
        }

#endif
    }
}
