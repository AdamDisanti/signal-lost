using UnityEngine;

namespace SignalLost.Enemies.Desert
{
    /// <summary>
    /// Turns the sky for a boss fight (12-06, after Cindermaw's red sky in <c>CindermawInferno</c>): the sun's colour,
    /// the ambient light and a haze ease towards the fight's colours, and back when it ends. Pitchclaw's storm and
    /// Briarwing's thornstorm use it.
    /// </summary>
    public sealed class ArenaSky : MonoBehaviour
    {
        [SerializeField] private Color sunTint = new Color(0.55f, 0.45f, 1f);
        [SerializeField] private Color fogTint = new Color(0.18f, 0.12f, 0.3f);
        [SerializeField] private Color ambientTint = new Color(0.3f, 0.25f, 0.5f);
        [SerializeField, Range(0f, 1f)] private float sunDim = 0.55f;
        [SerializeField, Min(0f)] private float haze = 0.012f;
        [SerializeField, Min(0.1f)] private float fadeSeconds = 3f;

        private Light sun;
        private Color sunColour, fogColour, ambientColour;
        private float sunIntensity, fogDensity;
        private bool fogOn, saved;
        private FogMode fogMode;
        private float k, target;

        public float Amount => k;

        public void Configure(Color sunColour, Color fogColour, Color ambientColour, float dim, float fogDensity)
        {
            sunTint = sunColour;
            fogTint = fogColour;
            ambientTint = ambientColour;
            sunDim = dim;
            haze = fogDensity;
        }

        /// <summary>Eases the sky to the fight's colours (1) or back to normal (0).</summary>
        public void Set(float amount)
        {
            if (amount > 0f) Save();
            target = Mathf.Clamp01(amount);
        }

        /// <summary>Back to normal at once.</summary>
        public void Clear()
        {
            target = 0f;
            if (saved && k > 0f)
            {
                k = 0f;
                Apply();
            }
        }

        private void OnDisable() => Clear();

        private void Save()
        {
            if (saved) return;
            saved = true;
            sun = RenderSettings.sun;
            if (sun == null)
                foreach (Light light in FindObjectsByType<Light>(FindObjectsSortMode.None))
                    if (light.type == LightType.Directional && (sun == null || light.intensity > sun.intensity)) sun = light;
            if (sun != null)
            {
                sunColour = sun.color;
                sunIntensity = sun.intensity;
            }
            fogOn = RenderSettings.fog;
            fogColour = RenderSettings.fogColor;
            fogDensity = RenderSettings.fogDensity;
            fogMode = RenderSettings.fogMode;
            ambientColour = RenderSettings.ambientLight;
        }

        private void Update()
        {
            if (!saved || Mathf.Approximately(k, target)) return;
            k = Mathf.MoveTowards(k, target, Time.deltaTime / fadeSeconds);
            Apply();
        }

        private void Apply()
        {
            if (sun != null)
            {
                sun.color = Color.Lerp(sunColour, sunTint, k);
                sun.intensity = Mathf.Lerp(sunIntensity, sunIntensity * sunDim, k);
            }
            RenderSettings.ambientLight = Color.Lerp(ambientColour, ambientTint, k);
            if (k > 0.001f)
            {
                RenderSettings.fog = true;
                if (!fogOn) RenderSettings.fogMode = FogMode.ExponentialSquared;
                RenderSettings.fogColor = Color.Lerp(fogOn ? fogColour : fogTint, fogTint, k);
                RenderSettings.fogDensity = Mathf.Lerp(fogOn ? fogDensity : 0f, Mathf.Max(fogDensity, haze), k);
            }
            else
            {
                RenderSettings.fog = fogOn;
                RenderSettings.fogMode = fogMode;
                RenderSettings.fogColor = fogColour;
                RenderSettings.fogDensity = fogDensity;
            }
        }
    }
}
