using UnityEngine;
using UnityEngine.Rendering;

namespace NewHorizon.World
{
    /// <summary>
    /// Цикл суток: вращение солнца, интенсивность/цвет света, цвет ambient и тумана.
    /// Полный день настраивается через dayLengthMinutes. Ночь — солнце гаснет,
    /// ambient уходит в тёмно-синий. Смена погоды появится на Этапе 6.
    /// </summary>
    public class DayNightCycle : MonoBehaviour
    {
        [SerializeField] Light sun;
        [Range(0f, 24f)] [SerializeField] float timeOfDay = 9f;
        [SerializeField] float dayLengthMinutes = 12f;
        [SerializeField] bool paused = false;

        [Tooltip("Цвет солнца по времени суток. Если пусто — создаётся дефолтный градиент.")]
        [SerializeField] Gradient sunColor;

        Gradient _ambientGradient;

        public float TimeOfDay => timeOfDay;
        public float NormalizedTime => timeOfDay / 24f;

        public Light Sun
        {
            get => sun;
            set => sun = value;
        }
        public bool Paused
        {
            get => paused;
            set => paused = value;
        }

        void Awake()
        {
            if (sun == null)
            {
                var lightInScene = FindAnyObjectByType<Light>();
                if (lightInScene != null && lightInScene.type == LightType.Directional)
                    sun = lightInScene;
            }

            if (sunColor == null || sunColor.colorKeys == null || sunColor.colorKeys.Length == 0)
                sunColor = BuildDefaultSunGradient();

            if (_ambientGradient == null)
                _ambientGradient = BuildDefaultAmbientGradient();

            if (RenderSettings.sun == null && sun != null)
                RenderSettings.sun = sun;
        }

        void Update()
        {
            if (paused) return;

            float dt = Time.deltaTime;
            if (dayLengthMinutes < 0.1f) dayLengthMinutes = 0.1f;
            timeOfDay += dt * 24f / (dayLengthMinutes * 60f);
            if (timeOfDay >= 24f) timeOfDay -= 24f;

            ApplyLighting();
        }

        /// <summary>
        /// Этап 2: публикует глобальные цвета неба/солнца для шейдеров
        /// NH_Sky и NH_Water (w=1 — «задано»). Вызывается из ApplyLighting
        /// каждый кадр и из Stage2GraphicsSetup для превью в Edit Mode.
        /// </summary>
        public void PushShaderGlobals()
        {
            float elevation = Mathf.Sin((timeOfDay - 6f) / 12f * Mathf.PI);
            float dayFactor = Mathf.Clamp01(elevation + 0.12f);
            PushShaderGlobals(elevation, dayFactor);
        }

        void PushShaderGlobals(float elevation, float dayFactor)
        {
            // Вектор К солнцу (для блика воды и диска неба).
            Vector3 toSun = sun != null
                ? -sun.transform.forward
                : new Vector3(0.42f, 0.55f, -0.32f).normalized;
            Shader.SetGlobalVector("_NH_SunDirWS", new Vector4(toSun.x, toSun.y, toSun.z, 1f));

            // Градиент неба: ночь -> день, плюс закатная подсветка горизонта.
            float sunsetGlow = Mathf.Clamp01(1f - Mathf.Abs(elevation) * 3.5f);

            Color zenith = Color.Lerp(
                new Color(0.012f, 0.02f, 0.055f),   // ночь
                new Color(0.16f, 0.38f, 0.72f),     // день
                dayFactor);
            zenith = Color.Lerp(zenith, new Color(0.22f, 0.18f, 0.34f), sunsetGlow * 0.45f);

            Color horizon = Color.Lerp(
                new Color(0.05f, 0.09f, 0.16f),     // ночь
                new Color(0.66f, 0.8f, 0.9f),       // день
                dayFactor);
            horizon = Color.Lerp(horizon, new Color(0.96f, 0.52f, 0.3f), sunsetGlow * 0.7f);

            float stars = Mathf.Clamp01(1f - dayFactor * 1.7f);
            Color sunTint = sun != null ? sun.color : new Color(1f, 0.95f, 0.86f);

            Shader.SetGlobalVector("_NH_SkyZenith", new Vector4(zenith.r, zenith.g, zenith.b, 1f));
            Shader.SetGlobalVector("_NH_SkyHorizon", new Vector4(horizon.r, horizon.g, horizon.b, 1f));
            Shader.SetGlobalVector("_NH_SunTint", new Vector4(sunTint.r, sunTint.g, sunTint.b, 1f));
            Shader.SetGlobalVector("_NH_Stars", new Vector4(stars, 0f, 0f, 1f));
        }

        void ApplyLighting()
        {
            // 6:00 — восход (свет горизонтально), 12:00 — зенит, 18:00 — закат.
            float sunAngle = (timeOfDay - 6f) / 12f * 180f;
            // Высота солнца: >0 днём, <=0 ночью.
            float elevation = Mathf.Sin((timeOfDay - 6f) / 12f * Mathf.PI);
            float dayFactor = Mathf.Clamp01(elevation + 0.12f);

            if (sun != null)
            {
                sun.transform.rotation = Quaternion.Euler(sunAngle, 35f, 0f);
                sun.intensity = Mathf.Max(0f, elevation) * 1.15f;
                sun.color = sunColor.Evaluate(Mathf.Clamp01(timeOfDay / 24f));
            }

            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = _ambientGradient.Evaluate(Mathf.Clamp01(timeOfDay / 24f));

            if (RenderSettings.fog)
                RenderSettings.fogColor = Color.Lerp(
                    new Color(0.043f, 0.082f, 0.141f), // ночная дымка
                    new Color(0.576f, 0.722f, 0.824f), // дневная дымка
                    dayFactor);

            // Этап 2: цвета для шейдеров неба и воды.
            PushShaderGlobals(elevation, dayFactor);
        }

        static Gradient BuildDefaultSunGradient()
        {
            var g = new Gradient();
            g.SetKeys(
                new[]
                {
                    new GradientColorKey(new Color(0.06f, 0.09f, 0.16f), 0f),    // ночь
                    new GradientColorKey(new Color(1f, 0.55f, 0.3f), 0.25f),     // рассвет
                    new GradientColorKey(new Color(1f, 0.97f, 0.9f), 0.5f),      // полдень
                    new GradientColorKey(new Color(1f, 0.5f, 0.25f), 0.75f),     // закат
                    new GradientColorKey(new Color(0.06f, 0.09f, 0.16f), 1f)     // ночь
                },
                new[]
                {
                    new GradientAlphaKey(1f, 0f),
                    new GradientAlphaKey(1f, 1f)
                });
            return g;
        }

        static Gradient BuildDefaultAmbientGradient()
        {
            var g = new Gradient();
            g.SetKeys(
                new[]
                {
                    new GradientColorKey(new Color(0.04f, 0.075f, 0.133f), 0f),   // ночь
                    new GradientColorKey(new Color(0.42f, 0.38f, 0.4f), 0.25f),   // сумерки
                    new GradientColorKey(new Color(0.56f, 0.66f, 0.76f), 0.5f),   // день
                    new GradientColorKey(new Color(0.42f, 0.36f, 0.38f), 0.75f),  // закат
                    new GradientColorKey(new Color(0.04f, 0.075f, 0.133f), 1f)    // ночь
                },
                new[]
                {
                    new GradientAlphaKey(1f, 0f),
                    new GradientAlphaKey(1f, 1f)
                });
            return g;
        }
    }
}
