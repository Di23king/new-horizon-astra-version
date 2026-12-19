Shader "NewHorizon/URP/OceanWater"
{
    Properties
    {
        _ShallowColor ("Shallow Color", Color) = (0.06, 0.42, 0.52, 0.92)
        _DeepColor ("Deep Color", Color) = (0.01, 0.11, 0.20, 0.98)
        _HorizonSkyColor ("Horizon Sky Tint", Color) = (0.55, 0.78, 0.92, 1.0)
        _FoamColor ("Crest Foam Color", Color) = (0.88, 0.95, 0.98, 1.0)
        _Smoothness ("Smoothness", Range(0.1, 0.98)) = 0.88
        _SpecularPower ("Specular Power", Range(8, 256)) = 96.0
        _FresnelPower ("Fresnel Power", Range(1.0, 8.0)) = 4.2
        _FoamThreshold ("Foam Crest Threshold", Range(0.05, 1.5)) = 0.42
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Transparent"
            "Queue" = "Transparent-50"
            "RenderPipeline" = "UniversalPipeline"
        }

        Pass
        {
            Name "OceanForward"
            Tags { "LightMode" = "UniversalForward" }

            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite On
            Cull Back

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float waveHeight : TEXCOORD2;
                float fogFactor : TEXCOORD3;
            };

            CBUFFER_START(UnityPerMaterial)
                half4 _ShallowColor;
                half4 _DeepColor;
                half4 _HorizonSkyColor;
                half4 _FoamColor;
                half _Smoothness;
                half _SpecularPower;
                half _FresnelPower;
                half _FoamThreshold;
            CBUFFER_END

            float _NH_OceanTime;
            float _NH_WaveScale;
            float4 _NH_Wave0;
            float4 _NH_Wave1;
            float4 _NH_Wave2;
            float4 _NH_Wave3;

            float3 GerstnerWaveOffset(float4 wave, float3 worldPos, float timeVal, float scale, inout float3 tangent, inout float3 binormal)
            {
                float steepness = wave.z;
                float wavelength = max(1.0, wave.w);
                if (steepness <= 0.0001) return float3(0, 0, 0);

                float2 d = normalize(wave.xy);
                float k = 6.2831853 / wavelength;
                float c = sqrt(9.81 / k);
                float a = (steepness / k) * scale;
                float f = k * (dot(d, worldPos.xz) - c * timeVal);

                float cosF = cos(f);
                float sinF = sin(f);

                tangent += float3(
                    -d.x * d.x * (steepness * scale * sinF),
                    d.x * (steepness * scale * cosF),
                    -d.x * d.y * (steepness * scale * sinF)
                );

                binormal += float3(
                    -d.x * d.y * (steepness * scale * sinF),
                    d.y * (steepness * scale * cosF),
                    -d.y * d.y * (steepness * scale * sinF)
                );

                return float3(
                    d.x * (a * cosF),
                    a * sinF,
                    d.y * (a * cosF)
                );
            }

            Varyings vert(Attributes input)
            {
                Varyings output;
                float3 worldPos = TransformObjectToWorld(input.positionOS.xyz);

                float3 tangent = float3(1, 0, 0);
                float3 binormal = float3(0, 0, 1);

                float t = _NH_OceanTime;
                float s = max(0.25, _NH_WaveScale);

                float3 offset = float3(0, 0, 0);
                offset += GerstnerWaveOffset(_NH_Wave0, worldPos, t, s, tangent, binormal);
                offset += GerstnerWaveOffset(_NH_Wave1, worldPos, t * 1.15, s, tangent, binormal);
                offset += GerstnerWaveOffset(_NH_Wave2, worldPos, t * 1.25, s, tangent, binormal);
                offset += GerstnerWaveOffset(_NH_Wave3, worldPos, t * 1.40, s, tangent, binormal);

                float3 displacedWS = worldPos + offset;
                float3 normalWS = normalize(cross(binormal, tangent));

                output.positionWS = displacedWS;
                output.normalWS = normalWS;
                output.waveHeight = offset.y;
                output.positionHCS = TransformWorldToHClip(displacedWS);
                output.fogFactor = ComputeFogFactor(output.positionHCS.z);
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                float3 N = normalize(input.normalWS);
                float3 V = normalize(GetWorldSpaceViewDir(input.positionWS));

                Light mainLight = GetMainLight();
                float3 L = normalize(mainLight.direction);
                float3 H = normalize(L + V);

                // Micro-ripple normal perturbation for crisp ocean detail
                float2 uv1 = input.positionWS.xz * 0.22 + float2(_NH_OceanTime * 0.08, _NH_OceanTime * 0.05);
                float2 uv2 = input.positionWS.xz * 0.47 - float2(_NH_OceanTime * 0.06, _NH_OceanTime * 0.09);
                float rippleX = sin(uv1.x * 6.28) * cos(uv2.y * 6.28) * 0.06;
                float rippleZ = cos(uv1.y * 6.28) * sin(uv2.x * 6.28) * 0.06;
                N = normalize(N + float3(rippleX, 0.0, rippleZ));

                float NdotL = saturate(dot(N, L));
                float fresnel = pow(1.0 - saturate(dot(N, V)), _FresnelPower);

                float heightFactor = saturate(input.waveHeight * 0.8 + 0.45);
                half3 waterBase = lerp(_DeepColor.rgb, _ShallowColor.rgb, heightFactor);

                half3 diffuse = waterBase * (mainLight.color * (0.35 + 0.65 * NdotL) + unity_AmbientSky.rgb * 0.45);

                float spec = pow(saturate(dot(N, H)), _SpecularPower) * _Smoothness;
                half3 specular = mainLight.color * spec * 1.35;

                float foamMask = smoothstep(_FoamThreshold, _FoamThreshold + 0.35, input.waveHeight);
                half3 skyReflect = lerp(mainLight.color * 0.35 + unity_AmbientSky.rgb, _HorizonSkyColor.rgb, 0.65);

                half3 color = lerp(diffuse, skyReflect, fresnel * 0.72) + specular;
                color = lerp(color, _FoamColor.rgb, foamMask * 0.45);

                color = MixFog(color, input.fogFactor);
                half alpha = lerp(_DeepColor.a, 0.98, fresnel * 0.5 + foamMask * 0.5);
                return half4(color, alpha);
            }
            ENDHLSL
        }
    }
}
