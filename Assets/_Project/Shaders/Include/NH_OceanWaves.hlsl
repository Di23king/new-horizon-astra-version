#ifndef NH_OCEAN_WAVES_INCLUDED
#define NH_OCEAN_WAVES_INCLUDED

// ============================================================================
// NH_OceanWaves.hlsl — единый источник математики волн Герстнера для GPU.
//
// ВАЖНО: формулы обязаны совпадать с CPU-семплингом в OceanSimulation.cs
// (SampleHeight / SampleDisplacedPosition / SampleNormal), иначе плавучесть
// плота разойдётся с визуалом. При правке — править оба места.
//
// Макет данных публикует OceanSimulation.PushShaderGlobals():
//   _NH_WavesA[i] = (dirX, dirY, amplitude, wavelength)
//   _NH_WavesB[i] = (speed, steepness, 0, 0)
//   _NH_WaveCount — фактическое число волн (<= NH_MAX_WAVES)
//   _NH_OceanTime — общее время симуляции (та же шкала, что на CPU)
// ============================================================================

#define NH_MAX_WAVES 4

float4 _NH_WavesA[NH_MAX_WAVES];
float4 _NH_WavesB[NH_MAX_WAVES];
float  _NH_WaveCount;
float  _NH_OceanTime;

float2 NH_WaveDir(float4 a)
{
    // Зеркало CPU: direction.sqrMagnitude > 0.0001 ? normalized : Vector2.right
    float2 d = a.xy;
    return (dot(d, d) > 0.0001) ? normalize(d) : float2(1.0, 0.0);
}

// Высота поверхности (только Y) в мировой точке XZ — зеркало OceanSimulation.SampleHeight.
float NH_WaveHeight(float2 worldXZ)
{
    float h = 0.0;
    int count = (int)_NH_WaveCount;
    for (int i = 0; i < count; i++)
    {
        float4 a = _NH_WavesA[i];
        float4 b = _NH_WavesB[i];
        float2 dir = NH_WaveDir(a);
        float k = 6.28318530718 / max(0.5, a.w);          // 2*PI / wavelength
        float omega = sqrt(9.81 * k) * b.x;               // глубоководная дисперсия * speed
        float phase = k * dot(dir, worldXZ) - omega * _NH_OceanTime;
        h += a.z * sin(phase);
    }
    return h;
}

// Полная позиция поверхности (Герстнер: вертикаль + горизонтальный «pull»),
// нормаль конечными разностями (delta = 0.5, как на CPU) и нормализованный
// гребень [-1..1] для пены.
void NH_WaveDisplace(float2 worldXZ, out float3 displacedWS, out float3 normalWS, out float crest)
{
    float offsetX = 0.0;
    float offsetZ = 0.0;
    float height = 0.0;
    float sumAmp = 0.0;

    int count = (int)_NH_WaveCount;
    for (int i = 0; i < count; i++)
    {
        float4 a = _NH_WavesA[i];
        float4 b = _NH_WavesB[i];
        float2 dir = NH_WaveDir(a);
        float k = 6.28318530718 / max(0.5, a.w);
        float omega = sqrt(9.81 * k) * b.x;
        float phase = k * dot(dir, worldXZ) - omega * _NH_OceanTime;

        float s = sin(phase);
        float c = cos(phase);

        height += a.z * s;
        float pull = b.y * a.z * c;   // steepness * amplitude * cos(phase)
        offsetX -= dir.x * pull;
        offsetZ -= dir.y * pull;
        sumAmp += abs(a.z);
    }

    displacedWS = float3(worldXZ.x + offsetX, height, worldXZ.y + offsetZ);

    // Нормаль по тем же конечным разностям, что OceanSimulation.SampleNormal(delta=0.5).
    const float delta = 0.5;
    float hL = NH_WaveHeight(worldXZ - float2(delta, 0.0));
    float hR = NH_WaveHeight(worldXZ + float2(delta, 0.0));
    float hD = NH_WaveHeight(worldXZ - float2(0.0, delta));
    float hU = NH_WaveHeight(worldXZ + float2(0.0, delta));
    normalWS = normalize(float3(hL - hR, 2.0 * delta, hD - hU));

    crest = sumAmp > 0.0001 ? saturate(height / sumAmp) : 0.0;
}

#endif // NH_OCEAN_WAVES_INCLUDED
