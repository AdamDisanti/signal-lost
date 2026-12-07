using System.Collections.Generic;
using SignalLost.Effects;
using SignalLost.Mudlands;
using UnityEngine;

namespace SignalLost.Cutscenes
{
    /// <summary>
    /// The ending's set pieces (docs/cutscenes.md): the Blender sky whale and space casino
    /// (tools/blender/ending_props.py → Resources/SignalLostModels), with their named materials swapped for URP ones,
    /// and a code-built starfield and planet for the flight to space.
    /// </summary>
    public static class EndingProps
    {
        private static readonly Dictionary<string, Material> materials = new Dictionary<string, Material>();

        private static Material MaterialFor(string key)
        {
            int cut = key.IndexOf(' ');
            if (cut > 0) key = key.Substring(0, cut);
            if (materials.TryGetValue(key, out Material m) && m != null) return m;
            switch (key)
            {
                case "EP_WhaleBack": m = MudArt.Paint(new Color(0.15f, 0.29f, 0.38f), 0.35f); break;
                case "EP_WhaleBelly": m = MudArt.Paint(new Color(0.77f, 0.81f, 0.78f), 0.3f); break;
                case "EP_WhaleMouth": m = MudArt.Paint(new Color(0.47f, 0.16f, 0.23f), 0.4f); break;
                case "EP_WhaleTongue": m = MudArt.Paint(new Color(0.77f, 0.34f, 0.39f), 0.45f); break;
                case "EP_Baleen": m = MudArt.Paint(new Color(0.24f, 0.2f, 0.17f), 0.1f); break;
                case "EP_Glow": m = MudArt.Glow(new Color(0.35f, 0.94f, 0.9f), 2.4f); break;
                case "EP_Eye": m = MudArt.Paint(new Color(0.06f, 0.05f, 0.07f), 0.8f); break;
                case "EP_Barnacle": m = MudArt.Paint(new Color(0.59f, 0.57f, 0.5f), 0.05f); break;
                case "EP_Hull": m = MudArt.Paint(new Color(0.82f, 0.83f, 0.86f), 0.5f); break;
                case "EP_HullDark": m = MudArt.Paint(new Color(0.27f, 0.29f, 0.35f), 0.4f); break;
                case "EP_Gold": m = MudArt.Paint(new Color(0.91f, 0.71f, 0.27f), 0.7f); break;
                case "EP_NeonPink": m = MudArt.Glow(new Color(1f, 0.27f, 0.67f), 3f); break;
                case "EP_NeonCyan": m = MudArt.Glow(new Color(0.27f, 0.9f, 1f), 3f); break;
                case "EP_Glass": m = MudArt.Clear(new Color(0.47f, 0.75f, 0.9f, 0.5f), 0.3f); break;
                case "EP_Felt": m = MudArt.Paint(new Color(0.12f, 0.47f, 0.27f), 0.05f); break;
                case "EP_Pip": m = MudArt.Paint(new Color(0.08f, 0.08f, 0.09f), 0.3f); break;
                // The planet (tools/blender/planet.py).
                case "PL_Deep": m = PlanetPaint(new Color(0.09f, 0.24f, 0.44f), 0.7f); break;
                case "PL_Sea": m = PlanetPaint(new Color(0.12f, 0.34f, 0.55f), 0.7f); break;
                case "PL_Shallow": m = PlanetPaint(new Color(0.18f, 0.59f, 0.67f), 0.65f); break;
                case "PL_Reef": m = PlanetPaint(new Color(0.38f, 0.77f, 0.75f), 0.6f); break;
                case "PL_Sand": m = PlanetPaint(new Color(0.91f, 0.82f, 0.59f), 0.1f); break;
                case "PL_Grass": m = PlanetPaint(new Color(0.4f, 0.66f, 0.27f), 0.1f); break;
                case "PL_Forest": m = PlanetPaint(new Color(0.2f, 0.44f, 0.2f), 0.1f); break;
                case "PL_Pond": m = PlanetPaint(new Color(0.24f, 0.55f, 0.67f), 0.6f); break;
                case "PL_Dune": m = PlanetPaint(new Color(0.88f, 0.66f, 0.36f), 0.1f); break;
                case "PL_DuneDark": m = PlanetPaint(new Color(0.77f, 0.53f, 0.27f), 0.1f); break;
                case "PL_Mesa": m = PlanetPaint(new Color(0.69f, 0.32f, 0.2f), 0.1f); break;
                case "PL_Rock": m = PlanetPaint(new Color(0.43f, 0.47f, 0.59f), 0.25f); break;
                case "PL_RockDark": m = PlanetPaint(new Color(0.29f, 0.31f, 0.44f), 0.25f); break;
                case "PL_Crystal": m = MudArt.Glow(new Color(0.62f, 0.45f, 1f), 1.6f); break;
                case "PL_Mud": m = PlanetPaint(new Color(0.44f, 0.32f, 0.21f), 0.2f); break;
                case "PL_Swamp": m = PlanetPaint(new Color(0.38f, 0.43f, 0.2f), 0.2f); break;
                case "PL_Pool": m = PlanetPaint(new Color(0.17f, 0.23f, 0.16f), 0.6f); break;
                case "PL_MudShore": m = PlanetPaint(new Color(0.55f, 0.44f, 0.3f), 0.15f); break;
                case "PL_Rust": m = PlanetPaint(new Color(0.55f, 0.33f, 0.23f), 0.15f); break;
                case "PL_Ash": m = PlanetPaint(new Color(0.33f, 0.31f, 0.3f), 0.1f); break;
                case "PL_Scorch": m = PlanetPaint(new Color(0.16f, 0.13f, 0.13f), 0.1f); break;
                case "PL_Ember": m = MudArt.Glow(new Color(1f, 0.43f, 0.12f), 2f); break;
                case "PL_Ice": m = PlanetPaint(new Color(0.93f, 0.96f, 0.98f), 0.4f); break;
                case "PL_Cloud": m = MudArt.Clear(new Color(1f, 1f, 1f, 0.78f), 0.55f); break;
                default: return null;
            }
            materials[key] = m;
            return m;
        }

        /// <summary>
        /// A Blender prop from Resources/SignalLostModels, its materials swapped, under a root whose +Z is the prop's
        /// front (the whale's mouth). Null if the model is missing.
        /// </summary>
        public static Transform Load(string name)
        {
            var model = Resources.Load<GameObject>("SignalLostModels/" + name);
            if (model == null)
            {
                Debug.LogWarning($"[EndingProps] Resources/SignalLostModels/{name} is missing: run tools/blender/ending_props.py.");
                return null;
            }
            var root = new GameObject(name).transform;
            GameObject copy = Object.Instantiate(model, root);
            copy.name = name + " Model";
            foreach (Renderer r in copy.GetComponentsInChildren<Renderer>(true))
            {
                Material[] list = r.sharedMaterials;
                for (int i = 0; i < list.Length; i++)
                    if (list[i] != null) list[i] = MaterialFor(list[i].name) ?? list[i];
                r.sharedMaterials = list;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            }
            // The whale swims along Blender's +X: turn the model so its mouth (away from the tail) is the root's +Z.
            Transform tail = Find(copy.transform, "Tail");
            if (tail != null)
            {
                Vector3 nose = copy.transform.position - tail.position;
                nose.y = 0f;
                if (nose.sqrMagnitude > 0.01f) copy.transform.rotation = Quaternion.FromToRotation(nose.normalized, Vector3.forward) * copy.transform.rotation;
            }
            return root;
        }

        public static Transform Find(Transform root, string name)
        {
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
                if (t.name == name) return t;
            return null;
        }

        /// <summary>Stars all round a point: one particle system, still, emitted once.</summary>
        public static ParticleSystem Stars(Vector3 centre, float radius, int count)
        {
            var go = new GameObject("Stars");
            go.transform.position = centre;
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.loop = false;
            main.playOnAwake = false;
            main.startLifetime = 100000f;
            main.startSpeed = 0f;
            main.startSize = new ParticleSystem.MinMaxCurve(1.5f, 5f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(0.8f, 0.85f, 1f), new Color(1f, 0.95f, 0.8f));
            main.maxParticles = count;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var emission = ps.emission;
            emission.enabled = false;
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = radius;
            shape.radiusThickness = 0f;
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = EffectMaterials.Additive(EffectMaterials.Look.Glow);
            r.renderMode = ParticleSystemRenderMode.Billboard;
            ps.Emit(count);
            return ps;
        }

        /// <summary>
        /// The planet seen from space (Adam's 12-06 playtest: "our islands, stylised"): the Blender world from
        /// tools/blender/planet.py, with the five islands, ice caps and a drifting cloud layer, scaled to
        /// <paramref name="radius"/>, inside a thin glowing atmosphere. Turn an island toward the camera with
        /// <see cref="FaceIsland"/>. If the model is missing, the old code-built sphere stands in
        /// (<paramref name="sea"/> and <paramref name="land"/> colour it).
        /// </summary>
        public static Transform Planet(Vector3 centre, float radius, Color sea, Color land)
        {
            var model = Resources.Load<GameObject>("SignalLostModels/Planet");
            if (model == null)
            {
                Debug.LogWarning("[EndingProps] Resources/SignalLostModels/Planet is missing: run tools/blender/planet.py. Using the plain planet.");
                return PlainPlanet(centre, radius, sea, land);
            }
            var root = new GameObject("Planet").transform;
            root.position = centre;
            GameObject copy = Object.Instantiate(model, root);
            copy.name = "Planet Model";
            copy.transform.localPosition = Vector3.zero;
            // Radius 1 in Blender: measure the surface and scale it to the radius asked for.
            Transform surface = Find(copy.transform, "Surface");
            MeshFilter ground = surface != null ? surface.GetComponent<MeshFilter>() : null;
            float modelRadius = ground != null && ground.sharedMesh != null
                ? ground.sharedMesh.bounds.extents.x * surface.lossyScale.x / Mathf.Max(0.0001f, copy.transform.lossyScale.x) : 1f;
            copy.transform.localScale *= radius / Mathf.Max(0.0001f, modelRadius);

            var islands = root.gameObject.AddComponent<PlanetIslands>();
            foreach (MeshFilter filter in copy.GetComponentsInChildren<MeshFilter>(true))
            {
                if (!filter.name.StartsWith("Mark_") || filter.sharedMesh == null) continue;
                Vector3 at = filter.transform.TransformPoint(filter.sharedMesh.bounds.center);
                islands.Local[filter.name.Substring(5)] = root.InverseTransformDirection((at - root.position).normalized);
                filter.gameObject.SetActive(false);
            }
            islands.Clouds = Find(copy.transform, "Clouds");
            foreach (Renderer r in copy.GetComponentsInChildren<Renderer>(true))
            {
                Material[] list = r.sharedMaterials;
                for (int i = 0; i < list.Length; i++)
                    if (list[i] != null) list[i] = MaterialFor(list[i].name) ?? list[i];
                r.sharedMaterials = list;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; // a world this size would fill the shadow cascades
                r.receiveShadows = false;
            }
            // The atmosphere: a bright thin shell and a fainter wide one, drawn inside-out (back faces only), so they
            // glow round the limb without fogging the face of the planet.
            Atmosphere(root, radius * 2.04f, new Color(0.45f, 0.78f, 1f, 0.3f));
            Atmosphere(root, radius * 2.09f, new Color(0.5f, 0.8f, 1f, 0.12f));
            return root;
        }

        // Lit paint with a soft glow of its own, so the side of the planet facing away from the sun still reads (the
        // opening sees it from its night side).
        private static Material PlanetPaint(Color colour, float smoothness)
        {
            var m = new Material(MudArt.Paint(colour, smoothness)) { name = "Planet " + ColorUtility.ToHtmlStringRGB(colour), hideFlags = HideFlags.DontSave };
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", colour * 0.42f);
            return m;
        }

        private static void Atmosphere(Transform root, float across, Color colour)
        {
            GameObject air = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Object.Destroy(air.GetComponent<Collider>());
            air.name = "Atmosphere";
            air.transform.SetParent(root, false);
            air.transform.localScale = Vector3.one * across;
            Renderer r = air.GetComponent<Renderer>();
            var rim = new Material(MudArt.Clear(colour, 1.2f)) { name = "Planet Atmosphere", hideFlags = HideFlags.DontSave };
            rim.SetFloat("_Cull", (float)UnityEngine.Rendering.CullMode.Front);
            r.sharedMaterial = rim;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        /// <summary>
        /// Turns <paramref name="planet"/> so <paramref name="island"/> (Meadow, Desert, Caves, Mudlands, Wasteland)
        /// faces <paramref name="toViewer"/> (from the planet's centre), its poles kept upright, then turned
        /// <paramref name="spin"/> degrees on its axis (so it can roll into view). <paramref name="north"/>, if given, is
        /// the way the north pole should lean (seen from above, say, put it behind the camera). Does nothing for the
        /// plain planet.
        /// </summary>
        public static void FaceIsland(Transform planet, string island, Vector3 toViewer, float spin = 0f, Vector3? north = null)
        {
            var islands = planet != null ? planet.GetComponent<PlanetIslands>() : null;
            if (islands == null || !islands.Local.TryGetValue(island, out Vector3 local) || toViewer.sqrMagnitude < 1e-6f) return;
            Vector3 spun = Quaternion.AngleAxis(spin, Vector3.up) * local;
            Vector3 up = north ?? Vector3.up;
            if (Mathf.Abs(Vector3.Dot(toViewer.normalized, up.normalized)) > 0.98f) up = Vector3.Cross(toViewer, Vector3.right).sqrMagnitude > 0.01f ? Vector3.Cross(toViewer, Vector3.right) : Vector3.forward;
            planet.rotation = Quaternion.LookRotation(toViewer, up) * Quaternion.Inverse(Quaternion.LookRotation(spun, Vector3.up))
                * Quaternion.AngleAxis(spin, Vector3.up);
        }

        /// <summary>The planet before 12-06: a big sphere in ocean and land colours. Only used if the model is missing.</summary>
        private static Transform PlainPlanet(Vector3 centre, float radius, Color sea, Color land)
        {
            var root = new GameObject("Planet").transform;
            root.position = centre;
            GameObject ball = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Object.Destroy(ball.GetComponent<Collider>());
            ball.transform.SetParent(root, false);
            ball.transform.localScale = Vector3.one * radius * 2f;
            ball.GetComponent<Renderer>().sharedMaterial = MudArt.Paint(sea, 0.6f);
            var rng = new System.Random(1206);
            for (int i = 0; i < 14; i++)
            {
                GameObject patch = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                Object.Destroy(patch.GetComponent<Collider>());
                patch.transform.SetParent(root, false);
                Vector3 dir = new Vector3((float)rng.NextDouble() - 0.5f, (float)rng.NextDouble() * 0.8f, (float)rng.NextDouble() - 0.5f).normalized;
                // Flat continents lying on the sea (12-06: the round lumps stood up off it like hills seen from orbit).
                patch.transform.localPosition = dir * radius * 0.995f;
                patch.transform.localRotation = Quaternion.FromToRotation(Vector3.up, dir) * Quaternion.Euler(0f, (float)rng.NextDouble() * 360f, 0f);
                float across = radius * (0.35f + (float)rng.NextDouble() * 0.45f);
                patch.transform.localScale = new Vector3(across, radius * 0.025f, across * (0.5f + (float)rng.NextDouble() * 0.5f));
                patch.GetComponent<Renderer>().sharedMaterial = MudArt.Paint(land, 0.1f);
            }
            GameObject air = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Object.Destroy(air.GetComponent<Collider>());
            air.transform.SetParent(root, false);
            air.transform.localScale = Vector3.one * radius * 2.06f;
            air.GetComponent<Renderer>().sharedMaterial = MudArt.Clear(new Color(0.45f, 0.75f, 1f, 0.18f), 0.6f);
            return root;
        }
    }

    /// <summary>On the Blender planet: each island's direction from the centre (local), and the clouds, which drift.</summary>
    public sealed class PlanetIslands : MonoBehaviour
    {
        public readonly Dictionary<string, Vector3> Local = new Dictionary<string, Vector3>();
        public Transform Clouds;
        [Tooltip("Degrees a second the clouds turn about the poles, against the ground.")]
        public float CloudDrift = 0.35f;

        private void Update()
        {
            if (Clouds != null) Clouds.Rotate(Vector3.up, CloudDrift * Time.deltaTime, Space.Self);
        }
    }
}
