using System;
using UnityEngine;
using NewHorizon.Ocean;

namespace NewHorizon.Survival
{
    public enum WeatherType
    {
        Clear = 0,
        Breezy = 1,
        Overcast = 2,
        Rain = 3,
        OceanStorm = 4
    }

    public class WeatherSystem : MonoBehaviour
    {
        public static WeatherSystem Instance { get; private set; }

        [Header("Cycle Timing")]
        [SerializeField] private float minWeatherDuration = 120f;
        [SerializeField] private float maxWeatherDuration = 260f;
        [SerializeField] private WeatherType currentWeather = WeatherType.Clear;

        private ParticleSystem _rainParticles;
        private Light _lightningFlashLight;
        private float _weatherTimer;
        private float _lightningTimer;
        private float _targetWaveScale = 1f;
        private float _targetFogDensity = 0.0045f;

        public WeatherType CurrentWeather => currentWeather;
        public bool IsRaining => currentWeather == WeatherType.Rain || currentWeather == WeatherType.OceanStorm;
        public bool IsStorm => currentWeather == WeatherType.OceanStorm;

        public event Action<WeatherType> OnWeatherChanged;

        private void Awake()
        {
            Instance = this;
            SetupWeatherEffects();
            ApplyWeatherTargets(currentWeather);
            _weatherTimer = UnityEngine.Random.Range(minWeatherDuration, maxWeatherDuration);
        }

        private void SetupWeatherEffects()
        {
            var rainGo = new GameObject("RainParticleSystem");
            rainGo.transform.SetParent(transform, false);
            _rainParticles = rainGo.AddComponent<ParticleSystem>();

            var main = _rainParticles.main;
            main.startLifetime = 1.4f;
            main.startSpeed = 22f;
            main.startSize = 0.06f;
            main.maxParticles = 1200;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startColor = new Color(0.75f, 0.88f, 0.96f, 0.45f);

            var emission = _rainParticles.emission;
            emission.rateOverTime = 0f;

            var shape = _rainParticles.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(36f, 1f, 36f);

            var renderer = rainGo.GetComponent<ParticleSystemRenderer>();
            Shader unlit = Shader.Find("Universal Render Pipeline/Particles/Unlit") ?? Shader.Find("Sprites/Default");
            if (unlit != null) renderer.sharedMaterial = new Material(unlit);

            var flashGo = new GameObject("StormLightningFlash");
            flashGo.transform.SetParent(transform, false);
            _lightningFlashLight = flashGo.AddComponent<Light>();
            _lightningFlashLight.type = LightType.Directional;
            _lightningFlashLight.color = new Color(0.78f, 0.88f, 1f);
            _lightningFlashLight.intensity = 0f;
            flashGo.transform.rotation = Quaternion.Euler(55f, 40f, 0f);
        }

        private void Update()
        {
            if (Camera.main != null && _rainParticles != null)
            {
                _rainParticles.transform.position = Camera.main.transform.position + Vector3.up * 16f;
            }

            _weatherTimer -= Time.deltaTime;
            if (_weatherTimer <= 0f)
            {
                WeatherType next = (WeatherType)UnityEngine.Random.Range(0, 5);
                SetWeather(next);
            }

            if (OceanSurface.Instance != null)
            {
                OceanSurface.Instance.WaveAmplitudeScale = Mathf.Lerp(
                    OceanSurface.Instance.WaveAmplitudeScale,
                    _targetWaveScale,
                    0.35f * Time.deltaTime
                );
            }

            RenderSettings.fogDensity = Mathf.Lerp(RenderSettings.fogDensity, _targetFogDensity, 0.35f * Time.deltaTime);

            if (IsStorm)
            {
                _lightningTimer -= Time.deltaTime;
                if (_lightningTimer <= 0f)
                {
                    _lightningFlashLight.intensity = 2.6f;
                    _lightningTimer = UnityEngine.Random.Range(8f, 22f);
                }
            }

            if (_lightningFlashLight != null && _lightningFlashLight.intensity > 0f)
            {
                _lightningFlashLight.intensity = Mathf.Max(0f, _lightningFlashLight.intensity - 9f * Time.deltaTime);
            }
        }

        public void SetWeather(WeatherType weather)
        {
            currentWeather = weather;
            _weatherTimer = UnityEngine.Random.Range(minWeatherDuration, maxWeatherDuration);
            ApplyWeatherTargets(weather);
            OnWeatherChanged?.Invoke(weather);
        }

        private void ApplyWeatherTargets(WeatherType weather)
        {
            var emission = _rainParticles.emission;
            switch (weather)
            {
                case WeatherType.Clear:
                    _targetWaveScale = 0.85f;
                    _targetFogDensity = 0.0038f;
                    emission.rateOverTime = 0f;
                    break;
                case WeatherType.Breezy:
                    _targetWaveScale = 1.10f;
                    _targetFogDensity = 0.0045f;
                    emission.rateOverTime = 0f;
                    break;
                case WeatherType.Overcast:
                    _targetWaveScale = 1.25f;
                    _targetFogDensity = 0.0068f;
                    emission.rateOverTime = 0f;
                    break;
                case WeatherType.Rain:
                    _targetWaveScale = 1.50f;
                    _targetFogDensity = 0.0095f;
                    emission.rateOverTime = 450f;
                    break;
                case WeatherType.OceanStorm:
                    _targetWaveScale = 2.15f;
                    _targetFogDensity = 0.0135f;
                    emission.rateOverTime = 900f;
                    _lightningTimer = 4f;
                    break;
            }
        }
    }
}
