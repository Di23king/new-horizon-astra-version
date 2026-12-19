// ============================================================================
// NH_Sky.shader — процедурное небо (Этап 2): градиент зенит/горизонт,
// солнечный диск с ореолом, звёзды ночью, дешёвые облака (fbm, 3 октавы).
// Цвета неба динамически задаёт DayNightCycle через глобальные переменные
// (_NH_SkyZenith/_NH_SkyHorizon/_NH_SunTint/_NH_SunDirWS/_NH_Stars, w=1 —
// «задано»); до первого кадра Play Mode используются свойства материала.
// ============================================================================
Shader "NewHorizon/Sky"
{
    Properties
    {
        _ZenithColor ("Zenith Color", Color) = (0.16, 0.38, 0.72, 1)
        _HorizonColor ("Horizon Color", Color) = (0.66, 0.8, 0.9, 1)
        _SunTint ("Sun Tint", Color) = (1, 0.95, 0.86, 1)
        _SunSize ("Sun Size", Range(0.0005, 0.02)) = 0.004
        _SunGlow ("Sun Glow", Range(0, 1)) = 0.4
        _StarAmount ("Star Amount", Range(0, 1)) = 0
        _CloudAmount ("Cloud Amount", Range(0, 1)) = 0.55
        _CloudColor ("Cloud Color", Color) = (1, 1, 1, 1)
        _CloudSharpness ("Cloud Sharpness", Range(0.1, 1)) = 0.45
    }

    SubShader
    {
        Tags
        {
            "Queue" = "Background"
            "RenderType" = "Background"
            "PreviewType" = "Skybox"
            "RenderPipeline" = "UniversalPipeline"
        }

        Cull Off
        ZWrite Off

        Pass
        {
            Name "SkyPass"

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _ZenithColor;
                half4 _HorizonColor;
                half4 _SunTint;
                half  _SunSize;
                half  _SunGlow;
                half  _StarAmount;
                half  _CloudAmount;
                half4 _CloudColor;
                half  _CloudSharpness;
            CBUFFER_END

            // Глобальные параметры от DayNightCycle (w=1 — «задано динамически»).
            float4 _NH_SkyZenith;
            float4 _NH_SkyHorizon;
            float4 _NH_SunTint;
            float4 _NH_SunDirWS;
            float4 _NH_Stars;

            struct Attributes
            {
                float4 positionOS : POSITION;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 direction  : TEXCOORD0;
            };

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                // Меш-сфера/куб неба: объектные координаты = направление.
                OUT.positionCS = TransformObjectToHClip(IN.positionOS.xyz);
                OUT.direction = IN.positionOS.xyz;
                return OUT;
            }

            // ---- дешёвые шумы ----
            float NH_Hash21(float2 p)
            {
                p = frac(p * float2(123.34, 456.21));
                p += dot(p, p + 45.32);
                return frac(p.x * p.y);
            }

            float NH_ValueNoise(float2 p)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                f = f * f * (3.0 - 2.0 * f);
                float a = NH_Hash21(i);
                float b = NH_Hash21(i + float2(1.0, 0.0));
                float c = NH_Hash21(i + float2(0.0, 1.0));
                float d = NH_Hash21(i + float2(1.0, 1.0));
                return lerp(lerp(a, b, f.x), lerp(c, d, f.x), f.y);
            }

            float NH_Fbm(float2 p)
            {
                float v = 0.0;
                float amp = 0.5;
                for (int i = 0; i < 3; i++)
                {
                    v += NH_ValueNoise(p) * amp;
                    p = p * 2.02 + float2(17.3, 9.1);
                    amp *= 0.5;
                }
                return v;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float3 dir = normalize(IN.direction);

                // ---- базовый градиент ----
                float3 zenith = _NH_SkyZenith.w > 0.5 ? _NH_SkyZenith.rgb : _ZenithColor.rgb;
                float3 horizon = _NH_SkyHorizon.w > 0.5 ? _NH_SkyHorizon.rgb : _HorizonColor.rgb;
                float grad = pow(saturate(dir.y * 0.5 + 0.5), 1.35);
                float3 sky = lerp(horizon, zenith, grad);

                // ---- солнце ----
                float3 sunDir = _NH_SunDirWS.w > 0.5 ? normalize(_NH_SunDirWS.xyz) : normalize(float3(0.42, 0.55, -0.32));
                float3 sunTint = _NH_SunTint.w > 0.5 ? _NH_SunTint.rgb : _SunTint.rgb;
                float sunUp = smoothstep(-0.04, 0.05, sunDir.y); // ночью диск не светит
                float sd = dot(dir, sunDir);
                float disk = smoothstep(1.0 - _SunSize, 1.0 - _SunSize * 0.35, sd);
                float glow = pow(saturate(sd), 40.0) * _SunGlow
                           + pow(saturate(sd), 8.0) * _SunGlow * 0.25;
                sky += sunTint * (disk * 1.6 + glow) * sunUp;

                // ---- звёзды (только ночью и выше горизонта) ----
                float stars = _NH_Stars.w > 0.5 ? _NH_Stars.x : _StarAmount;
                if (stars > 0.002 && dir.y > 0.02)
                {
                    float3 sp = dir * 260.0;
                    float3 cell = floor(sp);
                    float3 f = frac(sp) - 0.5;
                    float h = NH_Hash21(cell.xy + cell.z * 37.7);
                    float star = (1.0 - smoothstep(0.0, 0.14, length(f))) * step(0.9915, h);
                    float twinkle = 0.65 + 0.35 * sin(_Time.y * 2.5 + h * 40.0);
                    sky += star * twinkle * stars * smoothstep(0.02, 0.2, dir.y);
                }

                // ---- облака (проекция на плоскость, скролл ветром) ----
                if (dir.y > 0.015 && _CloudAmount > 0.002)
                {
                    float2 uv = dir.xz / (dir.y + 0.14) * 0.32;
                    uv += float2(_Time.y * 0.0045, _Time.y * 0.0016);
                    float n = NH_Fbm(uv);
                    float cover = smoothstep(0.62 - _CloudSharpness * 0.25, 0.78, n)
                                * _CloudAmount
                                * smoothstep(0.015, 0.22, dir.y);
                    // облако подсвечено солнцем с подветренной стороны
                    float lit = 0.72 + 0.28 * saturate(sd);
                    float3 cloudCol = _CloudColor.rgb * lit;
                    // утолщение к центру — лёгкая тень снизу
                    cloudCol *= 1.0 - 0.18 * smoothstep(0.7, 0.95, n);
                    sky = lerp(sky, cloudCol, saturate(cover));
                }

                return half4(sky, 1.0);
            }
            ENDHLSL
        }
    }
    Fallback Off
}
