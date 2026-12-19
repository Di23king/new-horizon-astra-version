using System;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace NewHorizon.Ocean
{
    /// <summary>Одна компонента волны Герстнера.</summary>
    [Serializable]
    public class GerstnerWave
    {
        [Tooltip("Направление волны (нормализуется автоматически)")]
        public Vector2 direction = Vector2.right;
        [Range(0f, 1f)] public float amplitude = 0.2f;
        [Min(0.5f)] public float wavelength = 12f;
        [Min(0.1f)] public float speed = 1f;
        [Range(0f, 1f)] public float steepness = 0.5f;
    }

    /// <summary>
    /// Источник правды по волнам океана: параметры + сэмплинг высоты/позиции/нормали.
    /// Один и тот же набор параметров используется:
    ///  - в шейдере воды (Этап 2, через общий HLSL-инклуд с теми же константами);
    ///  - здесь на CPU — для плавучести плота и тестового меша.
    /// Детерминированность по времени — задел под будущий кооператив.
    /// </summary>
    // partial обязателен: AutoStaticsCleanup требует partial для генерации кода сброса (иначе UAL0012/CS0260).
    public partial class OceanSimulation : MonoBehaviour
    {
        /// <summary>Активная симуляция в сцене (Stage 1 — singleton-доступ, позже — явная ссылка из World).</summary>
        // Session state: сбрасывается в null при входе в Play Mode; OnEnable() назначает актуальную симуляцию.
        [AutoStaticsCleanup]
        public static OceanSimulation Current { get; private set; }

        public GerstnerWave[] waves =
        {
            new GerstnerWave { direction = new Vector2(1f, 0.3f),  amplitude = 0.22f, wavelength = 18f,  speed = 1f,   steepness = 0.55f },
            new GerstnerWave { direction = new Vector2(-0.7f, 1f), amplitude = 0.12f, wavelength = 9f,   speed = 1.15f, steepness = 0.45f },
            new GerstnerWave { direction = new Vector2(0.2f, -1f), amplitude = 0.06f, wavelength = 4.5f, speed = 1.3f, steepness = 0.35f },
            new GerstnerWave { direction = new Vector2(1f, 1f),    amplitude = 0.03f, wavelength = 2.2f, speed = 1.5f, steepness = 0.25f }
        };

        [Tooltip("Множитель скорости течения времени волн")]
        public float timeScale = 1f;

        float _time;

        public float SimTime => _time;

        // ——— Этап 2: публикация волн в GPU-шейдер (NH_OceanWaves.hlsl) ———
        // Макет: _NH_WavesA = (dirX, dirY, amplitude, wavelength),
        //        _NH_WavesB = (speed, steepness, 0, 0).
        // GPU поддерживает до MaxShaderWaves волн — держите массив waves <= 4.
        public const int MaxShaderWaves = 4;

        static readonly int WavesAId = Shader.PropertyToID("_NH_WavesA");
        static readonly int WavesBId = Shader.PropertyToID("_NH_WavesB");
        static readonly int WaveCountId = Shader.PropertyToID("_NH_WaveCount");
        static readonly int OceanTimeId = Shader.PropertyToID("_NH_OceanTime");

        readonly Vector4[] _shaderWaveA = new Vector4[MaxShaderWaves];
        readonly Vector4[] _shaderWaveB = new Vector4[MaxShaderWaves];
        bool _warnedWaveLimit;

        void OnEnable() => Current = this;

        void OnDisable()
        {
            if (Current == this) Current = null;
        }

        void Update()
        {
            _time += Time.deltaTime * timeScale;
            PushShaderGlobals();
        }

        /// <summary>
        /// Публикует параметры волн глобальными шейдерными переменными.
        /// Вызывается каждый кадр из Update, а редактором (Stage2GraphicsSetup)
        /// — для превью волн в Edit Mode.
        /// </summary>
        public void PushShaderGlobals()
        {
            int count = 0;
            if (waves != null)
            {
                if (waves.Length > MaxShaderWaves && !_warnedWaveLimit)
                {
                    Debug.LogWarning($"[OceanSimulation] Волн: {waves.Length}, GPU-шейдер поддерживает " +
                                     $"первые {MaxShaderWaves} — остальные действуют только в CPU-семплинге.");
                    _warnedWaveLimit = true;
                }

                for (int i = 0; i < waves.Length && count < MaxShaderWaves; i++)
                {
                    var w = waves[i];
                    if (w == null) continue;

                    Vector2 dir = w.direction.sqrMagnitude > 0.0001f ? w.direction.normalized : Vector2.right;
                    _shaderWaveA[count] = new Vector4(dir.x, dir.y, w.amplitude, w.wavelength);
                    _shaderWaveB[count] = new Vector4(w.speed, w.steepness, 0f, 0f);
                    count++;
                }
            }

            for (int i = count; i < MaxShaderWaves; i++)
            {
                _shaderWaveA[i] = Vector4.zero;
                _shaderWaveB[i] = Vector4.zero;
            }

            Shader.SetGlobalVectorArray(WavesAId, _shaderWaveA);
            Shader.SetGlobalVectorArray(WavesBId, _shaderWaveB);
            Shader.SetGlobalFloat(WaveCountId, count);
            Shader.SetGlobalFloat(OceanTimeId, _time);
        }

        /// <summary>Высота поверхности (только Y) в мировой точке XZ.</summary>
        public float SampleHeight(Vector2 worldXZ)
        {
            float height = 0f;
            if (waves == null) return 0f;

            for (int i = 0; i < waves.Length; i++)
            {
                var w = waves[i];
                if (w == null) continue;

                Vector2 dir = w.direction.sqrMagnitude > 0.0001f ? w.direction.normalized : Vector2.right;
                float k = Mathf.PI * 2f / Mathf.Max(0.5f, w.wavelength);
                float omega = Mathf.Sqrt(9.81f * k) * w.speed;
                float phase = k * Vector2.Dot(dir, worldXZ) - omega * _time;
                height += w.amplitude * Mathf.Sin(phase);
            }

            return height;
        }

        /// <summary>
        /// Полная позиция точки поверхности с горизонтальным смещением (Герстнер).
        /// Для плавучести/взаимодействия на CPU.
        /// </summary>
        public Vector3 SampleDisplacedPosition(Vector3 worldPos)
        {
            Vector3 result = worldPos;
            if (waves == null) return result;

            float offsetX = 0f;
            float offsetZ = 0f;
            float height = 0f;

            for (int i = 0; i < waves.Length; i++)
            {
                var w = waves[i];
                if (w == null) continue;

                Vector2 dir = w.direction.sqrMagnitude > 0.0001f ? w.direction.normalized : Vector2.right;
                float k = Mathf.PI * 2f / Mathf.Max(0.5f, w.wavelength);
                float omega = Mathf.Sqrt(9.81f * k) * w.speed;
                float phase = k * Vector2.Dot(dir, new Vector2(worldPos.x, worldPos.z)) - omega * _time;

                float sin = Mathf.Sin(phase);
                float cos = Mathf.Cos(phase);

                height += w.amplitude * sin;
                float pull = w.steepness * w.amplitude * cos;
                offsetX -= dir.x * pull;
                offsetZ -= dir.y * pull;
            }

            result.x += offsetX;
            result.y = worldPos.y + height;
            result.z += offsetZ;
            return result;
        }

        /// <summary>Нормаль поверхности конечными разностями.</summary>
        public Vector3 SampleNormal(Vector2 worldXZ, float delta = 0.5f)
        {
            float hL = SampleHeight(worldXZ - Vector2.right * delta);
            float hR = SampleHeight(worldXZ + Vector2.right * delta);
            float hD = SampleHeight(worldXZ - Vector2.up * delta);
            float hU = SampleHeight(worldXZ + Vector2.up * delta);

            var normal = new Vector3(hL - hR, 2f * delta, hD - hU).normalized;
            return normal;
        }
    }
}
