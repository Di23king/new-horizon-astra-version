// ============================================================================
// NH_Water.shader — GPU-вода океана (Этап 2).
//  - вершинное смещение Герстнера из общего инклуда NH_OceanWaves.hlsl
//    (математика зеркалит OceanSimulation — плавучесть = визуал);
//  - цвет по глубине (CameraDepthTexture, требует Depth Texture в URP-ассете);
//  - fresnel-отражение неба (глобальные цвета от DayNightCycle), солнечный
//    блик, пенa на гребнях и у мелководья, дальний туман сцены.
// Два-sided (Cull Off): камера под водой видит поверхность, а не дыру.
// Тени на воде намеренно не принимаются (см. Docs/02, «Известные ограничения»).
// ============================================================================
Shader "NewHorizon/Ocean Water"
{
    Properties
    {
        [Header(Water Colors)]
        _ShallowColor ("Shallow Color", Color) = (0.09, 0.42, 0.47, 1)
        _DeepColor ("Deep Color", Color) = (0.012, 0.06, 0.13, 1)
        _FoamColor ("Foam Color", Color) = (0.93, 0.97, 1, 1)

        [Header(Surface)]
        _Smoothness ("Smoothness", Range(0, 1)) = 0.92
        _FresnelPower ("Fresnel Power", Range(0.5, 8)) = 4
        _SpecularPower ("Sun Specular Power", Range(8, 512)) = 220
        _FoamThreshold ("Crest Foam Threshold", Range(0, 1)) = 0.55
        _ShoreFoamDistance ("Shore Foam Distance", Range(0.1, 8)) = 2
        _DetailStrength ("Detail Ripple Strength", Range(0, 1)) = 0.35
        _DepthFadeDistance ("Depth Fade Distance", Range(1, 40)) = 12

        [Header(Sky Fallback (edit mode))]
        _SkyZenith ("Sky Zenith Fallback", Color) = (0.16, 0.38, 0.72, 1)
        _SkyHorizon ("Sky Horizon Fallback", Color) = (0.66, 0.8, 0.9, 1)
    }

    SubShader
    {
        Tags
        {
            "Queue" = "Transparent"
            "RenderType" = "Transparent"
            "RenderPipeline" = "UniversalPipeline"
            "IgnoreProjector" = "True"
        }

        Pass
        {
            Name "ForwardWater"
            Tags { "LightMode" = "UniversalForward" }

            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Fog.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            #include "Assets/_Project/Shaders/Include/NH_OceanWaves.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _ShallowColor;
                half4 _DeepColor;
                half4 _FoamColor;
                half  _Smoothness;
                half  _FresnelPower;
                half  _SpecularPower;
                half  _FoamThreshold;
                half  _ShoreFoamDistance;
                half  _DetailStrength;
                half  _DepthFadeDistance;
                half4 _SkyZenith;
                half4 _SkyHorizon;
            CBUFFER_END

            // Глобальные параметры неба/солнца (устанавливает DayNightCycle, w=1 — «задано»).
            float4 _NH_SkyZenith;
            float4 _NH_SkyHorizon;
            float4 _NH_SunDirWS;   // единичный вектор К солнцу
            float4 _NH_SunTint;    // rgb — цвет солнца (глобальный, включая интенсивность)

            struct Attributes
            {
                float4 positionOS : POSITION;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float  eyeDepth   : TEXCOORD1;
                float  crest      : TEXCOORD2;
                float  fogFactor  : TEXCOORD3;
                float3 normalWS   : TEXCOORD4;
            };

            Varyings vert(Attributes IN)
            {
                Varyings OUT;

                float3 ws = TransformObjectToWorld(IN.positionOS.xyz);
                float3 displaced;
                float3 normalWS;
                float crest;
                NH_WaveDisplace(ws.xz, displaced, normalWS, crest);

                OUT.positionWS = displaced;
                OUT.positionCS = TransformWorldToHClip(displaced);
                OUT.eyeDepth = -TransformWorldToView(displaced).z;
                OUT.crest = crest;
                OUT.normalWS = normalWS;
                OUT.fogFactor = ComputeFogFactor(OUT.positionCS.z);
                return OUT;
            }

            // ---- дешёвый value-noise для разбивки пены ----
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

            half4 frag(Varyings IN) : SV_Target
            {
                float3 viewWS = GetWorldSpaceNormalizeViewDir(IN.positionWS);

                // ---- глубина сцены под поверхностью ----
                float2 screenUV = GetNormalizedScreenSpaceUV(IN.positionCS);
                float rawDepth = SampleSceneDepth(screenUV);
                float sceneEyeDepth = LinearEyeDepth(rawDepth, _ZBufferParams);
                float waterDepth = max(0.0, sceneEyeDepth - IN.eyeDepth);
                float depthT = saturate(waterDepth / max(0.1, _DepthFadeDistance));

                // ---- нормаль: волна (из вершины) + микрорябь ----
                float3 normalWS = normalize(IN.normalWS);

                float distToCam = length(IN.positionWS - _WorldSpaceCameraPos);
                float detailFade = saturate(1.0 - distToCam / 120.0);
                if (detailFade > 0.001 && _DetailStrength > 0.001)
                {
                    float2 p = IN.positionWS.xz;
                    float t = _Time.y;
                    float nx = sin(p.x * 1.7 + t * 1.4) * sin(p.y * 1.3 - t * 1.1);
                    float nz = sin(p.x * 1.1 - t * 1.2) * sin(p.y * 1.9 + t * 1.5);
                    normalWS = normalize(normalWS + float3(nx, 0.0, nz) * (_DetailStrength * detailFade * 0.35));
                }

                // двусторонняя поверхность: из-под воды нормаль смотрит на нас
                if (dot(normalWS, viewWS) < 0.0)
                    normalWS = -normalWS;

                // ---- цвет по глубине ----
                half3 body = lerp(_ShallowColor.rgb, _DeepColor.rgb, depthT);

                // ---- небо: глобальные цвета DayNight, иначе fallback материала ----
                float3 skyZenith = _NH_SkyZenith.w > 0.5 ? _NH_SkyZenith.rgb : _SkyZenith.rgb;
                float3 skyHorizon = _NH_SkyHorizon.w > 0.5 ? _NH_SkyHorizon.rgb : _SkyHorizon.rgb;

                float3 sunDir = _NH_SunDirWS.w > 0.5 ? normalize(_NH_SunDirWS.xyz) : normalize(float3(0.42, 0.55, -0.32));
                float sunUp = smoothstep(-0.03, 0.06, sunDir.y);
                half3 sunTint = _NH_SunTint.w > 0.5 ? _NH_SunTint.rgb : _MainLightColor.rgb;

                Light mainLight = GetMainLight();

                // ---- diffuse (мягкий wrap) ----
                float ndl = saturate((dot(normalWS, sunDir) + 0.35) / 1.35);
                body *= (0.55 + 0.45 * ndl) * mainLight.color;

                // ---- fresnel -> отражение неба ----
                float fresnel = pow(1.0 - saturate(dot(normalWS, viewWS)), _FresnelPower);
                float3 reflectWS = reflect(-viewWS, normalWS);
                float3 sky_refl = lerp(skyHorizon, skyZenith, saturate(reflectWS.y));
                half3 color = lerp(body, sky_refl, saturate(fresnel * 0.9));

                // ---- солнечный блик ----
                float3 halfDir = normalize(sunDir + viewWS);
                float spec = pow(saturate(dot(normalWS, halfDir)), _SpecularPower);
                color += sunTint * spec * sunUp * _Smoothness;

                // ---- пена: гребни + мелководье ----
                float noise = NH_ValueNoise(IN.positionWS.xz * 0.6 + _Time.y * 0.15);
                float ft = min(saturate(_FoamThreshold), 0.95h); // edge0 < edge1 гарантированно
                float crestFoam = smoothstep(ft, min(ft + 0.3h, 0.999h), IN.crest);
                crestFoam = saturate(crestFoam + (noise - 0.5) * 0.4);
                float shoreFoam = (1.0 - smoothstep(0.0, _ShoreFoamDistance, waterDepth))
                                * saturate(0.55 + (noise - 0.5) * 0.9);
                float foam = saturate(max(crestFoam, shoreFoam * 0.9));
                color = lerp(color, _FoamColor.rgb, foam);

                // ---- альфа: мелководье прозрачнее, пена непрозрачна ----
                half alpha = lerp(0.78h, 0.985h, depthT);
                alpha = max(alpha, (half)foam);

                // ---- туман сцены ----
                color = MixFog(color, IN.fogFactor);

                return half4(color, alpha);
            }
            ENDHLSL
        }
    }
    Fallback Off
}
