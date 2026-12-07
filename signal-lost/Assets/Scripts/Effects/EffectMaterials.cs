using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace SignalLost.Effects
{
    /// <summary>
    /// Shared particle textures and materials for the code-built effects (<see cref="FireEffect"/>,
    /// <see cref="ParticleBurst"/>). The textures (a flame tongue, a soft glow, a smoke puff) are drawn in code, so
    /// there are no image files. The materials start from the two URP particle materials in
    /// Resources/SignalLostEffects so their shader variants are included in builds; if those are missing they are made
    /// from the URP particle shader directly (fine in the Editor).
    /// </summary>
    public static class EffectMaterials
    {
        public enum Look { Flame, Glow, Smoke, Beam }

        private const string AdditivePath = "SignalLostEffects/ParticleAdditive";
        private const string AlphaPath = "SignalLostEffects/ParticleAlpha";

        private static readonly Dictionary<int, Material> Cache = new Dictionary<int, Material>();
        private static Texture2D flame, glow, smoke, beam;

        /// <summary>Glowing, added on top of what is behind it: flames, embers, sparks, glows.</summary>
        public static Material Additive(Look look) => Get(look, true);

        /// <summary>Ordinary see-through: smoke, dust, sand.</summary>
        public static Material AlphaBlended(Look look) => Get(look, false);

        private static Material voxelSmoke;

        /// <summary>
        /// Blocky smoke for cube mesh particles (12-05; the "Signal Lost/Voxel Smoke" shader, saved in Resources so builds
        /// keep it): each face lit flat, a warm glow under. Falls back to the soft smoke if the shader is missing.
        /// </summary>
        public static Material VoxelSmoke()
        {
            if (voxelSmoke != null) return voxelSmoke;
            var template = Resources.Load<Material>("SignalLostEffects/VoxelSmoke");
            if (template != null && template.shader != null && template.shader.isSupported) return voxelSmoke = template;
            Shader shader = Shader.Find("Signal Lost/Voxel Smoke");
            if (shader != null && shader.isSupported) return voxelSmoke = new Material(shader) { name = "Voxel Smoke", hideFlags = HideFlags.DontSave };
            return AlphaBlended(Look.Smoke);
        }

        private static Material plainVoxelSmoke;

        /// <summary>Under-glow strength of <see cref="PlainVoxelSmoke"/>: none; ordinary smoke has no lava under it (the warm faces read as orange stripes).</summary>
        public const float PlainUnderGlow = 0f;

        /// <summary>
        /// The Voxel Smoke material without the under-glow, for ordinary smoke (fires, bursts, wrecks). The full warm
        /// glow of <see cref="VoxelSmoke"/> is for Cindermaw's clouds over the lava.
        /// </summary>
        public static Material PlainVoxelSmoke()
        {
            if (plainVoxelSmoke != null) return plainVoxelSmoke;
            Material source = VoxelSmoke();
            if (!source.HasProperty("_UnderGlowStrength")) return plainVoxelSmoke = source;
            plainVoxelSmoke = new Material(source) { name = "Voxel Smoke (plain)", hideFlags = HideFlags.DontSave };
            plainVoxelSmoke.SetFloat("_UnderGlowStrength", PlainUnderGlow);
            return plainVoxelSmoke;
        }

        private static Mesh voxelCube;

        /// <summary>The cube every voxel smoke particle is drawn with (Unity's built-in one, so builds keep it).</summary>
        public static Mesh VoxelCube => voxelCube != null ? voxelCube : voxelCube = Resources.GetBuiltinResource<Mesh>("Cube.fbx");

        /// <summary>
        /// Turns a particle renderer into voxel smoke (12-05; Lawson: "update all smoke effects in the game to also be in
        /// the voxel style"): world-aligned cubes on the Voxel Smoke material, sorted by distance, no shadows. Pair it with
        /// <see cref="VoxelSmokeSize"/>, <see cref="VoxelSmokeAge"/> and <see cref="VoxelSmokeColour"/>, and start the
        /// particles unrotated, so the blocks line up like voxels.
        /// </summary>
        public static ParticleSystemRenderer MakeVoxelSmoke(ParticleSystemRenderer renderer, Material material = null)
        {
            renderer.renderMode = ParticleSystemRenderMode.Mesh;
            renderer.mesh = VoxelCube;
            renderer.alignment = ParticleSystemRenderSpace.World;
            renderer.sharedMaterial = material != null ? material : PlainVoxelSmoke();
            renderer.sortMode = ParticleSystemSortMode.Distance;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.lightProbeUsage = LightProbeUsage.Off;
            renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
            return renderer;
        }

        // ---------- Voxel fire (Adam's 12-06 playtest: "small voxels in high quantity", like the voxel smoke) ----------

        private static Material voxelFire;

        /// <summary>
        /// Glowing cubes for fire (the "Signal Lost/Voxel Fire" shader, saved in Resources so builds keep it): each block
        /// lights itself in its particle colour, brighter than white for the bloom. Falls back to the additive glow if the
        /// shader is missing.
        /// </summary>
        public static Material VoxelFire()
        {
            if (voxelFire != null) return voxelFire;
            var template = Resources.Load<Material>("SignalLostEffects/VoxelFire");
            if (template != null && template.shader != null && template.shader.isSupported) return voxelFire = template;
            Shader shader = Shader.Find("Signal Lost/Voxel Fire");
            if (shader != null && shader.isSupported) return voxelFire = new Material(shader) { name = "Voxel Fire", hideFlags = HideFlags.DontSave };
            return Additive(Look.Glow);
        }

        /// <summary>
        /// Turns a particle renderer into voxel fire: world-aligned cubes on the Voxel Fire material, sorted by distance,
        /// no shadows. Pair it with <see cref="VoxelFireAge"/> and <see cref="VoxelFireSize"/>, start the particles
        /// unrotated, and use many small blocks rather than a few big ones.
        /// </summary>
        public static ParticleSystemRenderer MakeVoxelFire(ParticleSystemRenderer renderer)
        {
            MakeVoxelSmoke(renderer, VoxelFire());
            renderer.maxParticleSize = 3f;
            return renderer;
        }

        /// <summary>
        /// Colour over a fire block's life: white-hot, then yellow, orange, red, and a dark ember red as it dies. Solid
        /// throughout: blocks shrink away (<see cref="VoxelFireSize"/>) rather than fade.
        /// </summary>
        public static Gradient VoxelFireAge()
        {
            var gradient = new Gradient();
            gradient.SetKeys(new[]
                {
                    new GradientColorKey(new Color(1f, 0.97f, 0.82f), 0f),
                    new GradientColorKey(new Color(1f, 0.84f, 0.26f), 0.18f),
                    new GradientColorKey(new Color(1f, 0.5f, 0.08f), 0.42f),
                    new GradientColorKey(new Color(0.86f, 0.18f, 0.04f), 0.72f),
                    new GradientColorKey(new Color(0.32f, 0.06f, 0.03f), 1f),
                },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 0.8f), new GradientAlphaKey(0.85f, 1f) });
            return gradient;
        }

        /// <summary>Size over a fire block's life: it pops in, holds while it's hot, then dwindles to nothing as it cools.</summary>
        public static AnimationCurve VoxelFireSize(float swell = 1f) => new AnimationCurve(
            new Keyframe(0f, 0.55f), new Keyframe(0.12f, swell), new Keyframe(0.55f, swell * 0.85f), new Keyframe(1f, 0f));

        /// <summary>Size over a voxel smoke block's life: it pops in, swells as it rises, then shrinks away to nothing
        /// (blocks dwindle rather than fade).</summary>
        public static AnimationCurve VoxelSmokeSize(float swell = 1.35f) => new AnimationCurve(
            new Keyframe(0f, 0.3f), new Keyframe(0.12f, 1f), new Keyframe(0.6f, swell), new Keyframe(0.85f, swell * 0.7f), new Keyframe(1f, 0f));

        /// <summary>Colour over a voxel smoke block's life: darkest when fresh, paling as it ages; it stays solid.</summary>
        public static Gradient VoxelSmokeAge()
        {
            var gradient = new Gradient();
            gradient.SetKeys(new[] { new GradientColorKey(new Color(0.75f, 0.72f, 0.7f), 0f), new GradientColorKey(Color.white, 0.5f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 1f) });
            return gradient;
        }

        /// <summary>
        /// A smoke colour made for soft sprites, made for blocks: lifted towards a mid grey (solid faces read much darker
        /// than soft puffs, so the old dark greys came out nearly black) and most of the way to opaque.
        /// </summary>
        public static Color VoxelSmokeColour(Color soft)
        {
            Color grey = Color.Lerp(soft, new Color(0.62f, 0.6f, 0.58f), 0.6f);
            return new Color(grey.r, grey.g, grey.b, Mathf.Lerp(soft.a, 1f, 0.75f));
        }

        public static Texture2D Texture(Look look)
        {
            switch (look)
            {
                case Look.Flame: return flame != null ? flame : flame = Draw("Fire Tongue", FlameAlpha);
                case Look.Smoke: return smoke != null ? smoke : smoke = Draw("Smoke Puff", SmokeAlpha);
                case Look.Beam: return beam != null ? beam : beam = Draw("Beam Band", BeamAlpha);
                default: return glow != null ? glow : glow = Draw("Soft Glow", GlowAlpha);
            }
        }

        private static Material Get(Look look, bool additive)
        {
            int key = (int)look * 2 + (additive ? 1 : 0);
            if (Cache.TryGetValue(key, out Material cached) && cached != null) return cached;

            Material material;
            var template = Resources.Load<Material>(additive ? AdditivePath : AlphaPath);
            if (template != null) material = new Material(template);
            else
            {
                Shader shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
                if (shader == null) shader = Shader.Find("Sprites/Default");
                material = new Material(shader);
                Configure(material, additive);
            }
            material.name = (additive ? "Additive " : "Alpha ") + look;
            material.hideFlags = HideFlags.DontSave; // shared across scenes; never written to disk
            Texture2D texture = Texture(look);
            if (material.HasProperty("_BaseMap")) material.SetTexture("_BaseMap", texture);
            if (material.HasProperty("_MainTex")) material.SetTexture("_MainTex", texture);
            if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", Color.white);
            Cache[key] = material;
            return material;
        }

        /// <summary>The same settings the Resources materials are saved with.</summary>
        private static void Configure(Material material, bool additive)
        {
            material.SetFloat("_Surface", 1f);
            material.SetFloat("_Blend", additive ? 2f : 0f);
            material.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            material.SetFloat("_DstBlend", (float)(additive ? BlendMode.One : BlendMode.OneMinusSrcAlpha));
            material.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
            material.SetFloat("_DstBlendAlpha", (float)(additive ? BlendMode.One : BlendMode.OneMinusSrcAlpha));
            material.SetFloat("_ZWrite", 0f);
            material.SetFloat("_Cull", 0f);
            material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            material.SetOverrideTag("RenderType", "Transparent");
            material.renderQueue = (int)RenderQueue.Transparent;
        }

        // ---------- Textures ----------

        private delegate float Alpha(float x, float y);

        private static Texture2D Draw(string name, Alpha alpha)
        {
            const int size = 64;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, true)
            {
                name = name,
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
                hideFlags = HideFlags.DontSave,
            };
            var pixels = new Color32[size * size];
            for (int j = 0; j < size; j++)
                for (int i = 0; i < size; i++)
                {
                    // x from -1 (left) to 1 (right), y from -1 (bottom) to 1 (top).
                    float x = (i + 0.5f) / size * 2f - 1f;
                    float y = (j + 0.5f) / size * 2f - 1f;
                    byte a = (byte)Mathf.RoundToInt(Mathf.Clamp01(alpha(x, y)) * 255f);
                    pixels[j * size + i] = new Color32(255, 255, 255, a);
                }
            texture.SetPixels32(pixels);
            texture.Apply(true, true);
            return texture;
        }

        // A tongue of flame: round at the bottom, drawn out into a point at the top.
        private static float FlameAlpha(float x, float y)
        {
            float v = (y + 1f) * 0.5f;                       // 0 at the bottom, 1 at the top
            float width = 0.62f * Mathf.Pow(1f - v, 0.55f) * Mathf.Clamp01(v * 3.2f + 0.25f);
            if (width <= 0.001f) return 0f;
            float dx = x / width;
            float dy = v < 0.28f ? (0.28f - v) / 0.3f : 0f;   // rounded base
            float d = dx * dx + dy * dy;
            float body = Mathf.Clamp01(1f - d);
            return body * body * Mathf.Clamp01((1f - v) * 4f);
        }

        // A band of light for beams and lasers: solid along its length, soft across it (lines stretch it lengthwise).
        private static float BeamAlpha(float x, float y)
        {
            float k = 1f - Mathf.Clamp01(Mathf.Abs(y));
            return k * k * (0.5f + 0.5f * k);
        }

        // A soft round glow, bright in the middle.
        private static float GlowAlpha(float x, float y)
        {
            float d = Mathf.Clamp01(Mathf.Sqrt(x * x + y * y));
            float k = 1f - d;
            return k * k * (0.6f + 0.4f * k);
        }

        // A lumpy puff of smoke.
        private static float SmokeAlpha(float x, float y)
        {
            float d = Mathf.Sqrt(x * x + y * y);
            float lumps = 0.75f + 0.25f * Mathf.PerlinNoise(x * 2.3f + 7.1f, y * 2.3f + 3.4f)
                                 + 0.15f * Mathf.PerlinNoise(x * 5.1f + 1.3f, y * 5.1f + 9.2f);
            float k = Mathf.Clamp01(1f - d / Mathf.Max(0.3f, lumps * 0.95f));
            return k * k * 0.9f;
        }
    }
}
