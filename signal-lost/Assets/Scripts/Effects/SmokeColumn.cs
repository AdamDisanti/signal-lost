using UnityEngine;

namespace SignalLost.Effects
{
    /// <summary>
    /// A tall column of dark voxel smoke that can be seen from across a map (12-07; Lawson: the desert's dialogue says
    /// "follow the smoke" to the Causeway Ruins, but there was none). Blocks rise from a burning patch, swell, lean with
    /// the wind and thin out high up. <see cref="Show"/> fades it in and out: it stops emitting and lets the last blocks
    /// rise away rather than vanishing.
    /// </summary>
    public sealed class SmokeColumn : MonoBehaviour
    {
        private ParticleSystem system;
        private bool showing;

        /// <summary>Is it emitting (for tests)?</summary>
        public bool Showing => showing;

        /// <summary>A column at <paramref name="position"/> (its base); hidden until <see cref="Show"/>.</summary>
        /// <param name="height">Roughly how high it climbs before the blocks are gone.</param>
        public static SmokeColumn Create(Vector3 position, float height = 70f, Transform parent = null)
        {
            var go = new GameObject("Smoke Column");
            go.transform.SetParent(parent, false);
            go.transform.position = position;
            var column = go.AddComponent<SmokeColumn>();
            column.Build(Mathf.Max(10f, height));
            return column;
        }

        private void Build(float height)
        {
            system = gameObject.AddComponent<ParticleSystem>();
            system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            const float lifetime = 16f;
            float rise = height / lifetime;
            var main = system.main;
            main.playOnAwake = false;
            main.loop = true;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startLifetime = new ParticleSystem.MinMaxCurve(lifetime * 0.75f, lifetime);
            main.startSpeed = new ParticleSystem.MinMaxCurve(rise * 0.8f, rise * 1.2f);
            main.startSize = new ParticleSystem.MinMaxCurve(2.5f, 4.5f);
            main.startRotation = 0f;
            main.startColor = EffectMaterials.VoxelSmokeColour(new Color(0.16f, 0.13f, 0.12f, 0.85f));
            main.maxParticles = 400;
            main.cullingMode = ParticleSystemCullingMode.AlwaysSimulate; // seen from far off, so keep it going
            var emission = system.emission;
            emission.rateOverTime = 18f;
            var shape = system.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 8f;
            shape.radius = 2.5f;
            shape.rotation = new Vector3(-90f, 0f, 0f); // up
            // The wind leans it over as it climbs.
            var velocity = system.velocityOverLifetime;
            velocity.enabled = true;
            velocity.space = ParticleSystemSimulationSpace.World;
            // (Unity wants all three axes in the same mode, so y is a flat curve.)
            var lean = new AnimationCurve(new Keyframe(0f, 0f), new Keyframe(1f, 1f));
            velocity.x = new ParticleSystem.MinMaxCurve(1.5f, lean);
            velocity.y = new ParticleSystem.MinMaxCurve(0f, new AnimationCurve(new Keyframe(0f, 0f), new Keyframe(1f, 0f)));
            velocity.z = new ParticleSystem.MinMaxCurve(0.6f, lean);
            var noise = system.noise;
            noise.enabled = true;
            noise.strength = 1.2f;
            noise.frequency = 0.15f;
            noise.scrollSpeed = 0.2f;
            var size = system.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, EffectMaterials.VoxelSmokeSize(2.4f));
            var colour = system.colorOverLifetime;
            colour.enabled = true;
            colour.color = EffectMaterials.VoxelSmokeAge();
            EffectMaterials.MakeVoxelSmoke(GetComponent<ParticleSystemRenderer>());
        }

        /// <summary>Starts or stops the smoke. Started, it fills the sky at once, as if it had been burning a while.</summary>
        public void Show(bool on)
        {
            if (system == null || on == showing) return;
            showing = on;
            if (on)
            {
                system.Play(false);
                system.Simulate(12f, false, false, true);
                system.Play(false);
            }
            else system.Stop(false, ParticleSystemStopBehavior.StopEmitting);
        }
    }
}
