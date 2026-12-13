Shader "CG/Final_MoonJelly"
{
    Properties
    {
        _Bell ("Bell", Color) = (0.58,0.61,1.0,1)
        [HDR] _Rim ("Pearl Rim", Color) = (0.79,0.94,1.15,1)
        [HDR] _Vein ("Rose Canals", Color) = (1.0,0.63,0.89,1)
        _RimPower ("Rim Power", Range(1,6)) = 2.7
        _Opacity ("Opacity", Range(0.35,1)) = 0.91
        _GlassZ ("Front Glass Z", Float) = 8.6
    }

    SubShader
    {
        // 수조 물을 그린 다음, 불투명 벽의 깊이를 보존하면서 반투명 조직을 겹친다.
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" }
        Pass
        {
            Tags { "LightMode"="UniversalForwardOnly" }
            Cull Off
            ZWrite Off
            Blend SrcAlpha OneMinusSrcAlpha, Zero One

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Bell, _Rim, _Vein;
                half _RimPower, _Opacity;
                float _GlassZ;
            CBUFFER_END

            struct Attributes
            {
                float3 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
                float2 part : TEXCOORD1;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                half3 normalWS : TEXCOORD1;
                float3 data : TEXCOORD2;
                half coverage : TEXCOORD3;
            };

            Varyings Vert(Attributes v)
            {
                Varyings o;
                o.positionWS = TransformObjectToWorld(v.positionOS);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.coverage = 1.0h;
                if (v.part.x > 1.5)
                {
                    // 4각 단면 촉수가 한 픽셀보다 가늘면 실선이 깜빡인다.
                    // 화면상의 반경을 확보하고 넓어진 비율만큼 투명하게 만든다.
                    float angle = v.uv.x * 4.712389;
                    float3 radial = float3(cos(angle), 0.0, sin(angle));
                    float3 dirWS = mul((float3x3)GetObjectToWorldMatrix(), radial);
                    float radius = length(dirWS) * 0.0054 * (1.0 - 0.77 * v.uv.y);
                    float pixel = 2.0 * abs(o.positionCS.w) / max(1.0, _ScaledScreenParams.y * abs(UNITY_MATRIX_P._m11));
                    float extra = clamp(0.95 * pixel - radius, 0.0, 0.013);
                    o.positionWS += SafeNormalize(dirWS) * extra;
                    o.positionCS = TransformWorldToHClip(o.positionWS);
                    o.coverage = sqrt(radius / max(1e-5, radius + extra));
                }
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                o.data = float3(v.uv, v.part.x);
                return o;
            }

            // 얇은 조직을 비추는 역광과 Blinn-Phong 하이라이트를 따로 계산한다.
            half3 TissueLight(Light lamp, half3 N, half3 V)
            {
                half3 L = lamp.direction;
                half3 H = SafeNormalize(V + L);
                half spec = pow(saturate(dot(N, H)), 36.0h);
                half through = saturate(-dot(N, L)) * (0.28h + 0.72h * saturate(-dot(L, V)));
                half strength = min(1.5h, lamp.distanceAttenuation * lamp.shadowAttenuation);
                return lamp.color * strength * (0.60h * spec + _Vein.rgb * 0.55h * through);
            }

            half4 Frag(Varyings i) : SV_Target
            {
                half3 V = GetWorldSpaceNormalizeViewDir(i.positionWS);
                half3 N = normalize(i.normalWS);
                if (dot(N, V) < 0) N = -N;
                half fresnel = pow(1.0h - saturate(dot(N, V)), _RimPower);
                half3 light = TissueLight(GetMainLight(), N, V);
                #if defined(_ADDITIONAL_LIGHTS)
                    InputData inputData = (InputData)0;
                    inputData.positionWS = i.positionWS;
                    inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.positionCS);
                    uint count = GetAdditionalLightsCount();
                    LIGHT_LOOP_BEGIN(count)
                        light += TissueLight(GetAdditionalLight(lightIndex, i.positionWS), N, V);
                    LIGHT_LOOP_END
                #endif

                float2 uv = i.data.xy;
                half3 color;
                half alpha;
                if (i.data.z < 0.5)
                {
                    // 우산의 UV는 중심에서 가장자리까지의 단위 원판이다.
                    float t = length(uv);
                    float a = atan2(uv.y, uv.x + 1e-6);
                    float canalDistance = abs(sin(8.0 * a + 0.26 * sin(11.0 * t + 4.0 * a)));
                    float aa = clamp(fwidth(canalDistance), 0.01, 0.4);
                    half canals = (1.0 - smoothstep(0.02, 0.07 + aa, canalDistance)) * smoothstep(0.23, 0.54, t);
                    float petal = abs(length(abs(uv) - float2(0.18,0.18)) - 0.126);
                    half clover = 1.0 - smoothstep(0.012, 0.039 + fwidth(t), petal);
                    half hem = smoothstep(0.93, 0.995, t);
                    half pearl = saturate(fresnel + 0.86h * hem);
                    color = lerp(_Bell.rgb, _Rim.rgb, pearl) + light;
                    color += _Vein.rgb * (0.34h * canals + 0.66h * clover);
                    alpha = 0.22h + 0.55h * pearl + 0.14h * canals + 0.34h * clover;
                }
                else if (i.data.z < 1.5)
                {
                    half lace = smoothstep(0.25h, 0.5h, abs(uv.x - 0.5h));
                    color = lerp(_Vein.rgb, _Rim.rgb, 0.34h + 0.56h * lace) + light;
                    alpha = (0.31h + 0.23h * lace + 0.18h * fresnel) * (1.0h - 0.63h * uv.y);
                }
                else
                {
                    color = lerp(_Rim.rgb, _Vein.rgb, uv.y) + 0.35h * light;
                    alpha = 0.56h * (1.0h - 0.52h * uv.y) * i.coverage;
                }

                // 유리와 멀어질수록 물속에서 윤곽이 옅어지게 한다.
                float path = max(0.0, i.positionWS.z - _GlassZ) / max(0.45, abs(V.z));
                return half4(color, saturate(alpha * _Opacity) * exp(-0.29 * path));
            }
            ENDHLSL
        }
    }
}
