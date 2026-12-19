using System;
using UnityEngine;

namespace NewHorizon.Ocean
{
    [Serializable]
    public struct GerstnerWave
    {
        public Vector2 direction;
        [Range(0.01f, 0.45f)] public float steepness;
        [Min(1f)] public float wavelength;
        [Min(0.1f)] public float speedMultiplier;
    }

    [ExecuteAlways]
    public class OceanSurface : MonoBehaviour
    {
        public static OceanSurface Instance { get; private set; }

        [Header("Ocean Mesh Tracking")]
        [SerializeField] private Transform followTarget;
        [SerializeField] private float gridSnapSize = 4f;
        [SerializeField] private float baseWaterLevel = 0f;

        [Header("Gerstner Wave Set")]
        [SerializeField] private GerstnerWave[] waves = new GerstnerWave[]
        {
            new GerstnerWave { direction = new Vector2(1.0f, 0.35f), steepness = 0.14f, wavelength = 24f, speedMultiplier = 1.0f },
            new GerstnerWave { direction = new Vector2(0.45f, 0.90f), steepness = 0.11f, wavelength = 15f, speedMultiplier = 1.15f },
            new GerstnerWave { direction = new Vector2(-0.6f, 0.55f), steepness = 0.08f, wavelength = 9f, speedMultiplier = 1.25f },
            new GerstnerWave { direction = new Vector2(0.85f, -0.45f), steepness = 0.06f, wavelength = 5.5f, speedMultiplier = 1.4f }
        };

        [Header("Weather Wave Scale")]
        [Range(0.25f, 2.5f)]
        [SerializeField] private float waveAmplitudeScale = 1.0f;

        private static readonly int OceanTimeId = Shader.PropertyToID("_NH_OceanTime");
        private static readonly int WaveScaleId = Shader.PropertyToID("_NH_WaveScale");
        private static readonly int[] WaveIds = new int[]
        {
            Shader.PropertyToID("_NH_Wave0"),
            Shader.PropertyToID("_NH_Wave1"),
            Shader.PropertyToID("_NH_Wave2"),
            Shader.PropertyToID("_NH_Wave3")
        };

        public float BaseWaterLevel => baseWaterLevel;
        public float WaveAmplitudeScale
        {
            get => waveAmplitudeScale;
            set => waveAmplitudeScale = Mathf.Clamp(value, 0.25f, 2.5f);
        }

        private float _oceanTime;

        private void OnEnable()
        {
            Instance = this;
            PushShaderGlobals();
        }

        private void OnDisable()
        {
            if (Instance == this) Instance = null;
        }

        private void Update()
        {
            _oceanTime = Application.isPlaying ? Time.time : Time.realtimeSinceStartup;
            FollowPlayerGrid();
            PushShaderGlobals();
        }

        private void FollowPlayerGrid()
        {
            Transform target = followTarget;
            if (target == null && Camera.main != null)
            {
                target = Camera.main.transform;
            }
            if (target == null) return;

            float snap = Mathf.Max(0.5f, gridSnapSize);
            float sx = Mathf.Round(target.position.x / snap) * snap;
            float sz = Mathf.Round(target.position.z / snap) * snap;
            transform.position = new Vector3(sx, baseWaterLevel, sz);
        }

        private void PushShaderGlobals()
        {
            Shader.SetGlobalFloat(OceanTimeId, _oceanTime);
            Shader.SetGlobalFloat(WaveScaleId, waveAmplitudeScale);

            for (int i = 0; i < 4; i++)
            {
                if (waves != null && i < waves.Length)
                {
                    Vector2 dir = waves[i].direction.sqrMagnitude > 0.0001f
                        ? waves[i].direction.normalized
                        : Vector2.right;

                    Shader.SetGlobalVector(WaveIds[i], new Vector4(
                        dir.x,
                        dir.y,
                        waves[i].steepness,
                        Mathf.Max(1f, waves[i].wavelength)
                    ));
                }
                else
                {
                    Shader.SetGlobalVector(WaveIds[i], new Vector4(1f, 0f, 0f, 10f));
                }
            }
        }

        public Vector3 GetWaveDisplacement(Vector3 worldPos)
        {
            Vector3 displacement = Vector3.zero;
            if (waves == null) return displacement;

            int count = Mathf.Min(4, waves.Length);
            for (int i = 0; i < count; i++)
            {
                GerstnerWave w = waves[i];
                if (w.steepness <= 0.0001f || w.wavelength <= 0.1f) continue;

                Vector2 dir = w.direction.sqrMagnitude > 0.0001f ? w.direction.normalized : Vector2.right;
                float k = 2f * Mathf.PI / w.wavelength;
                float c = Mathf.Sqrt(9.81f / k) * Mathf.Max(0.1f, w.speedMultiplier);
                float a = (w.steepness / k) * waveAmplitudeScale;
                float f = k * (Vector2.Dot(dir, new Vector2(worldPos.x, worldPos.z)) - c * _oceanTime);

                float cosF = Mathf.Cos(f);
                float sinF = Mathf.Sin(f);

                displacement.x += dir.x * (a * cosF);
                displacement.y += a * sinF;
                displacement.z += dir.y * (a * cosF);
            }

            return displacement;
        }

        public float GetWaveHeight(Vector3 worldPos)
        {
            // Two-step fixed-point approximation for horizontal Gerstner offset accuracy
            Vector3 first = GetWaveDisplacement(worldPos);
            Vector3 shifted = new Vector3(worldPos.x - first.x, worldPos.y, worldPos.z - first.z);
            return baseWaterLevel + GetWaveDisplacement(shifted).y;
        }

        public Vector3 GetWaveNormal(Vector3 worldPos)
        {
            const float eps = 0.35f;
            float hL = GetWaveHeight(worldPos + new Vector3(-eps, 0f, 0f));
            float hR = GetWaveHeight(worldPos + new Vector3(eps, 0f, 0f));
            float hD = GetWaveHeight(worldPos + new Vector3(0f, 0f, -eps));
            float hU = GetWaveHeight(worldPos + new Vector3(0f, 0f, eps));

            return new Vector3(hL - hR, 2f * eps, hD - hU).normalized;
        }
    }
}
