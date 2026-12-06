Shader "RiftHunter/WallCutout"
{
    Properties
    {
        _BaseMap ("Base Map", 2D) = "white" {}
        _BaseColor ("Base Color", Color) = (1, 1, 1, 1)
        _Radius ("Circle Radius (fraction of screen height)", Range(0.01, 1)) = 0.15
        _Softness ("Edge Softness", Range(0.01, 1)) = 0.4
        _InnerAlpha ("Alpha In Circle", Range(0, 1)) = 0.5
        _Margin ("Depth Margin", Float) = 1
        _ConeSpread ("Cone Spread (screen height per unit of depth)", Range(0, 0.2)) = 0.02
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }

            Cull Back
            ZWrite On

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.5

            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                half4 _BaseColor;
                float _Radius;
                float _Softness;
                float _InnerAlpha;
                float _Margin;
                float _ConeSpread;
            CBUFFER_END

            // globální, nastavuje skript kamery (Shader.SetGlobal...)
            float4 _PlayerScreenPos;
            float _PlayerDepth;

            static const float4x4 BAYER = float4x4(
                 0,  8,  2, 10,
                12,  4, 14,  6,
                 3, 11,  1,  9,
                15,  7, 13,  5);

            float Dither(float2 pixel)
            {
                uint2 p = uint2(pixel) & 3;
                return (BAYER[p.y][p.x] + 0.5) / 16.0;
            }

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                float2 uv         : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv         : TEXCOORD0;
                float3 normalWS   : TEXCOORD1;
                float3 positionWS : TEXCOORD2;
                float4 screenPos  : TEXCOORD3;
                float  eyeDepth   : TEXCOORD4;
            };

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                VertexPositionInputs vpi = GetVertexPositionInputs(IN.positionOS.xyz);
                VertexNormalInputs vni = GetVertexNormalInputs(IN.normalOS);

                OUT.positionCS = vpi.positionCS;
                OUT.positionWS = vpi.positionWS;
                OUT.normalWS = vni.normalWS;
                OUT.uv = TRANSFORM_TEX(IN.uv, _BaseMap);
                OUT.screenPos = vpi.positionNDC;
                OUT.eyeDepth = -vpi.positionVS.z;
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                // pozice pixelu na obrazovce (0-1, počátek vlevo dole jako viewport)
                float2 screenUV = IN.screenPos.xy / IN.screenPos.w;

                // vzdálenost od hráče na obrazovce, s opravou poměru stran (kruh, ne elipsa)
                float2 delta = screenUV - _PlayerScreenPos.xy;
                delta.x *= _ScreenParams.x / _ScreenParams.y;
                float dist = length(delta);

                // kužel: čím blíž ke kameře než hráč, tím větší kruh
                float depthDiff = max(0.0, _PlayerDepth - IN.eyeDepth);
                float radius = min(_Radius + _ConeSpread * depthDiff, 1.0);

                // 0 uprostřed kruhu, 1 mimo něj
                float t = smoothstep(radius * (1.0 - _Softness), radius, dist);
                float alpha = lerp(_InnerAlpha, 1.0, t);

                // výřez jen u povrchů, které jsou blíž ke kameře než hráč
                if (IN.eyeDepth >= _PlayerDepth - _Margin)
                {
                    alpha = 1.0;
                }

                // dither: pixel se zahodí, když je alfa nižší než práh
                clip(alpha - Dither(IN.positionCS.xy));

                half4 albedo = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, IN.uv) * _BaseColor;

                half3 normalWS = normalize(IN.normalWS);
                float4 shadowCoord = TransformWorldToShadowCoord(IN.positionWS);
                Light mainLight = GetMainLight(shadowCoord);

                half3 diffuse = mainLight.color * (saturate(dot(normalWS, mainLight.direction)) * mainLight.shadowAttenuation);
                half3 ambient = SampleSH(normalWS);

                return half4(albedo.rgb * (diffuse + ambient), 1.0);
            }
            ENDHLSL
        }

        // stíny (zeď vrhá stín celá, výřez se týká jen pohledu kamery)
        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }

            ZWrite On
            ZTest LEqual
            ColorMask 0
            Cull Back

            HLSLPROGRAM
            #pragma vertex ShadowVert
            #pragma fragment ShadowFrag
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"

            // musí být stejné a ve stejném pořadí jako v ForwardLit (kvůli SRP Batcheru)
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                half4 _BaseColor;
                float _Radius;
                float _Softness;
                float _InnerAlpha;
                float _Margin;
                float _ConeSpread;
            CBUFFER_END

            float3 _LightDirection;
            float3 _LightPosition;

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
            };

            Varyings ShadowVert(Attributes IN)
            {
                Varyings OUT;
                float3 positionWS = TransformObjectToWorld(IN.positionOS.xyz);
                float3 normalWS = TransformObjectToWorldNormal(IN.normalOS);

            #if _CASTING_PUNCTUAL_LIGHT_SHADOW
                float3 lightDirectionWS = normalize(_LightPosition - positionWS);
            #else
                float3 lightDirectionWS = _LightDirection;
            #endif

                float4 positionCS = TransformWorldToHClip(ApplyShadowBias(positionWS, normalWS, lightDirectionWS));

            #if UNITY_REVERSED_Z
                positionCS.z = min(positionCS.z, UNITY_NEAR_CLIP_VALUE);
            #else
                positionCS.z = max(positionCS.z, UNITY_NEAR_CLIP_VALUE);
            #endif

                OUT.positionCS = positionCS;
                return OUT;
            }

            half4 ShadowFrag(Varyings IN) : SV_Target
            {
                return 0;
            }
            ENDHLSL
        }
    }
}