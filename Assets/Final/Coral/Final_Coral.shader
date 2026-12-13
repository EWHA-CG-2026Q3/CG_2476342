Shader "CG/Final_Coral"
{
    Properties
    {
        [MainTexture] _BaseMap ("Base Map", 2D) = "white" {}
        [Normal][NoScaleOffset] _BumpMap ("Normal Map", 2D) = "bump" {}
        [NoScaleOffset] _OcclusionMap ("Occlusion Map", 2D) = "white" {}
        _BumpScale ("Normal Strength", Range(0, 1.5)) = 0.64
        _OcclusionStrength ("Occlusion Strength", Range(0, 1)) = 0.82
        _RootColor ("Root", Color) = (0.56, 0.095, 0.16, 1)
        _BranchColor ("Branches", Color) = (1.0, 0.37, 0.21, 1)
        _TipColor ("Growing Tips", Color) = (1.0, 0.81, 0.56, 1)
    }

    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }

        Pass
        {
            Name "Coral"
            Tags { "LightMode"="UniversalForwardOnly" }
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            TEXTURE2D(_BumpMap); SAMPLER(sampler_BumpMap);
            TEXTURE2D(_OcclusionMap); SAMPLER(sampler_OcclusionMap);
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                half4 _RootColor, _BranchColor, _TipColor;
                half _BumpScale, _OcclusionStrength;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float4 tangentOS : TANGENT;
                float2 uv : TEXCOORD0;
                half4 growth : COLOR;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                half3 normalWS : TEXCOORD1;
                half4 tangentWS : TEXCOORD2;
                float2 uv : TEXCOORD3;
                half2 growth : TEXCOORD4;
                float4 shadowCoord : TEXCOORD5;
            };

            Varyings Vert(Attributes v)
            {
                Varyings o;
                VertexPositionInputs p = GetVertexPositionInputs(v.positionOS.xyz);
                VertexNormalInputs n = GetVertexNormalInputs(v.normalOS, v.tangentOS);
                o.positionCS = p.positionCS;
                o.positionWS = p.positionWS;
                o.normalWS = n.normalWS;
                o.tangentWS = half4(n.tangentWS, v.tangentOS.w * GetOddNegativeScale());
                o.uv = TRANSFORM_TEX(v.uv, _BaseMap);
                o.growth = v.growth.rg;
                o.shadowCoord = GetShadowCoord(p);
                return o;
            }

            // Half Lambert로 그늘을 부드럽게 한 뒤, 흰빛을 받는 면은 따뜻하게,
            // 빛의 반대편은 물속의 차가운 색에 가깝게 옮긴다.
            half3 CoralLight(Light light, half3 N)
            {
                half wrapped = saturate(0.55h + 0.45h * dot(N, light.direction));
                half3 tint = lerp(half3(0.47h, 0.60h, 0.90h), half3(1.20h, 1.02h, 0.85h), wrapped);
                return tint * (wrapped * wrapped) * light.color
                    * (light.distanceAttenuation * light.shadowAttenuation);
            }

            half4 Frag(Varyings i) : SV_Target
            {
                half3 baseMap = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).rgb;
                half ao = SAMPLE_TEXTURE2D(_OcclusionMap, sampler_OcclusionMap, i.uv).g;
                half3 normalTS = UnpackNormalScale(SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, i.uv), _BumpScale);
                half3 N = normalize(i.normalWS);
                half3 T = normalize(i.tangentWS.xyz);
                half3 B = cross(N, T) * i.tangentWS.w;
                N = normalize(normalTS.x * T + normalTS.y * B + normalTS.z * N);

                // 암석의 입자감은 남기고 줄기에서 끝으로 갈수록 색을 밝힌다.
                half3 pigment = lerp(_RootColor.rgb, _BranchColor.rgb, smoothstep(0.0h, 0.78h, i.growth.x));
                pigment = lerp(pigment, _TipColor.rgb, i.growth.y);
                half3 albedo = pigment * (0.63h + 1.65h * baseMap);
                // 위로 갈수록 산란광이 잘 닿고, 가는 끝에서는 역광도 약하게 통과한다.
                Light sun = GetMainLight(i.shadowCoord);
                half3 fill = lerp(half3(0.27h, 0.22h, 0.28h), half3(0.51h, 0.41h, 0.31h), i.growth.x);
                half back = saturate(-dot(N, sun.direction)) * i.growth.y;
                half3 lighting = fill + CoralLight(sun, N) + back * sun.color * 0.4h;

                #if defined(_ADDITIONAL_LIGHTS)
                    InputData inputData = (InputData)0;
                    inputData.positionWS = i.positionWS;
                    inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.positionCS);
                    uint count = GetAdditionalLightsCount();
                    LIGHT_LOOP_BEGIN(count)
                        lighting += CoralLight(GetAdditionalLight(lightIndex, i.positionWS), N);
                    LIGHT_LOOP_END
                #endif

                return half4(albedo * lighting * lerp(1.0h, ao, _OcclusionStrength), 1.0h);
            }
            ENDHLSL
        }

        // 큰 수조의 물 셰이더가 산호 표면까지의 깊이를 읽을 수 있게 한다.
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
    }
}
