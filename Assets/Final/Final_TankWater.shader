Shader "CG/Final_TankWater"
{
    Properties
    {
        _ShallowColor ("Upper Water", Color) = (0.14, 0.62, 0.69, 1)
        _DeepColor ("Lower Water", Color) = (0.025, 0.21, 0.31, 1)
        _Density ("Density", Range(0, 0.5)) = 0.155
        _RedAbsorption ("Extra Red Absorption", Range(0, 2)) = 1.15
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent"
               "Queue"="Transparent-50" "DisableBatching"="True" }
        Pass
        {
            Name "TankWater"
            Tags { "LightMode"="SRPDefaultUnlit" }
            // 큐브의 뒷면에서 한 번만 계산한다. 물고기나 벽의 깊이는 그대로 둔다.
            Cull Front
            ZWrite Off
            ZTest Always
            Blend One OneMinusSrcAlpha, Zero One

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareOpaqueTexture.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _ShallowColor;
                float4 _DeepColor;
                float _Density;
                float _RedAbsorption;
            CBUFFER_END

            struct Attributes { float3 positionOS : POSITION; };
            struct Varyings { float4 positionCS : SV_POSITION; };

            Varyings Vert(Attributes v)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(v.positionOS);
                return o;
            }

            // 시선의 시작부터 첫 불투명 표면까지를 0~1로 놓고
            // Unity 기본 Cube(-0.5~0.5) 안을 지나는 구간만 반환한다.
            float2 WaterInterval(float3 startOS, float3 deltaOS)
            {
                float3 dirSign = step(0.0, deltaOS) * 2.0 - 1.0;
                float3 inv = dirSign / max(abs(deltaOS), 1e-7);
                float3 a = (-0.5 - startOS) * inv;
                float3 b = ( 0.5 - startOS) * inv;
                float3 lo = min(a, b);
                float3 hi = max(a, b);
                float enter = max(0.0, max(lo.x, max(lo.y, lo.z)));
                float leave = min(1.0, min(hi.x, min(hi.y, hi.z)));
                return float2(enter, leave);
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float2 uv = GetNormalizedScreenSpaceUV(i.positionCS);
                float depth = SampleSceneDepth(uv);
                #if !UNITY_REVERSED_Z
                    depth = lerp(UNITY_NEAR_CLIP_VALUE, 1.0, depth);
                #endif
                float3 hitWS = ComputeWorldSpacePosition(uv, depth, UNITY_MATRIX_I_VP);
                float3 eyeWS = GetCameraPositionWS();
                if (!IsPerspectiveProjection())
                    eyeWS = ComputeWorldSpacePosition(uv, UNITY_NEAR_CLIP_VALUE, UNITY_MATRIX_I_VP);

                float3 startOS = TransformWorldToObject(eyeWS);
                float3 deltaOS = TransformWorldToObject(hitWS) - startOS;
                float2 span = WaterInterval(startOS, deltaOS);
                float metres = (span.y - span.x) * length(hitWS - eyeWS);
                clip(metres - 0.0001);

                // 수면에서 내려오는 빛은 바닥 가까이 갈수록 약해진다.
                float2 heights = saturate(startOS.y + deltaOS.y * span + 0.5);
                float meanLight = (dot(heights, heights) + heights.x * heights.y) / 3.0;
                float3 scatter = lerp(_DeepColor.rgb, _ShallowColor.rgb, meanLight);

                // 물속 이동 거리에 비례해 빨강을 먼저 흡수하고 청록빛을 더한다.
                float3 extinction = float3(1.0 + _RedAbsorption, 1.0, 0.79);
                float3 transmit = exp(-extinction * (_Density * metres));

                // 모든 색에 공통인 투과량은 원본 화면과 직접 합성해 가까운 물고기의 디테일을 보존한다.
                float3 color = scatter * (1.0 - transmit);
                color += SampleSceneColor(uv) * (transmit - transmit.r);
                return half4(color, 1.0 - transmit.r);
            }
            ENDHLSL
        }
    }
}

