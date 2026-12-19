using UnityEngine;

namespace NewHorizon.Survival
{
    public class DayNightCycle : MonoBehaviour
    {
        [Header("Cycle Timing")]
        [SerializeField] private float fullDayDurationSeconds = 900f;
        [SerializeField, Range(0f, 1f)] private float normalizedTimeOfDay = 0.34f; // ~08:10 AM
        [SerializeField] private int currentDay = 1;

        [Header("References")]
        [SerializeField] private Light sunLight;

        [Header("Atmospheric Colors")]
        [SerializeField] private Color nightFogColor = new Color(0.03f, 0.06f, 0.11f);
        [SerializeField] private Color dawnFogColor = new Color(0.84f, 0.52f, 0.36f);
        [SerializeField] private Color dayFogColor = new Color(0.56f, 0.77f, 0.90f);
        [SerializeField] private Color duskFogColor = new Color(0.85f, 0.43f, 0.25f);

        public float NormalizedTimeOfDay => normalizedTimeOfDay;
        public int CurrentDay => currentDay;

        public string FormattedClock
        {
            get
            {
                float totalHours = normalizedTimeOfDay * 24f;
                int hours = Mathf.FloorToInt(totalHours) % 24;
                int minutes = Mathf.FloorToInt((totalHours - Mathf.Floor(totalHours)) * 60f);
                return $"{hours:00}:{minutes:00}";
            }
        }

        private void Awake()
        {
            if (sunLight == null)
            {
                sunLight = FindFirstObjectByType<Light>();
            }
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogDensity = 0.0045f;
            ApplyAtmosphere();
        }

        private void Update()
        {
            if (fullDayDurationSeconds <= 1f) return;

            normalizedTimeOfDay += Time.deltaTime / fullDayDurationSeconds;
            if (normalizedTimeOfDay >= 1f)
            {
                normalizedTimeOfDay -= 1f;
                currentDay++;
            }

            ApplyAtmosphere();
        }

        private void ApplyAtmosphere()
        {
            float sunAngle = normalizedTimeOfDay * 360f - 90f;
            if (sunLight != null)
            {
                sunLight.transform.rotation = Quaternion.Euler(sunAngle, 145f, 0f);
            }

            // Sun elevation in [-1, 1]
            float elevation = Mathf.Sin((normalizedTimeOfDay - 0.25f) * Mathf.PI * 2f);
            float dayWeight = Mathf.Clamp01(elevation * 1.4f + 0.15f);
            float horizonBand = Mathf.Clamp01(1f - Mathf.Abs(elevation) * 4.0f);

            Color sunColor;
            float sunIntensity;

            if (elevation >= 0f)
            {
                Color warmSun = new Color(1.0f, 0.62f, 0.32f);
                Color noonSun = new Color(1.0f, 0.97f, 0.91f);
                sunColor = Color.Lerp(warmSun, noonSun, Mathf.Clamp01(elevation * 2f));
                sunIntensity = Mathf.Lerp(0.45f, 1.35f, Mathf.Clamp01(elevation * 1.6f));
            }
            else
            {
                // Moonlight tint
                sunColor = new Color(0.42f, 0.56f, 0.80f);
                sunIntensity = Mathf.Lerp(0.18f, 0.4f, 1f - Mathf.Clamp01(-elevation * 2f));
            }

            if (sunLight != null)
            {
                sunLight.color = sunColor;
                sunLight.intensity = sunIntensity;
            }

            Color dawnOrDusk = normalizedTimeOfDay < 0.5f ? dawnFogColor : duskFogColor;
            Color skyFog = Color.Lerp(nightFogColor, dayFogColor, dayWeight);
            skyFog = Color.Lerp(skyFog, dawnOrDusk, horizonBand * 0.72f);

            RenderSettings.fogColor = skyFog;
            RenderSettings.ambientLight = Color.Lerp(new Color(0.08f, 0.12f, 0.19f), new Color(0.36f, 0.44f, 0.52f), dayWeight);

            if (Camera.main != null && Camera.main.clearFlags == CameraClearFlags.SolidColor)
            {
                Camera.main.backgroundColor = skyFog;
            }
        }
    }
}
