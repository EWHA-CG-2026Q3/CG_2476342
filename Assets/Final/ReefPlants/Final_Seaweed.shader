Shader "CG/Final_Seaweed"
{
    Properties
    {
        _Root ("Shaded base", Color) = (0.085,0.225,0.145,1)
        _Blade ("Leaf", Color) = (0.265,0.56,0.295,1)
        _Tip ("Sunlit edge", Color) = (0.65,0.765,0.32,1)
        _Sway ("Current strength", Range(0,0.18)) = 0.082
        _Speed ("Current speed", Range(0,2)) = 0.86
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
        Cull Off
        ZWrite On

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        CBUFFER_START(UnityPerMaterial)
            half4 _Root, _Blade, _Tip;
            float _Sway, _Speed;
        CBUFFER_END

        struct Attributes
        {
            float4 positionOS : POSITION;
            float3 normalOS : NORMAL;
            float2 uv : TEXCOORD0;
            half4 leaf : COLOR;
        };

        // 모래에 묻힌 밑동은 고정한다. 같은 흐름 안에서도 잎마다 조금씩 늦게 휜다.
        float3 Current(Attributes v)
        {
            float3 p = TransformObjectToWorld(v.positionOS.xyz);
            float t = v.uv.y;
            float time = _Time.y * _Speed;
            float phase = time + dot(p.xz,float2(0.96,0.57)) - t * 1.56;
            float detail = time * 1.62 + 6.28318 * v.leaf.r - 3.6 * t;
            float h = length(TransformObjectToWorldDir(float3(0,1,0),false));
            float amount = _Sway * h * t * t * v.leaf.a;
            p.xz += amount * float2(sin(phase) + 0.30*sin(detail),
                                    0.57*sin(phase+1.1) + 0.20*cos(detail));
            p.y -= amount * 0.11 * abs(sin(phase));
            return p;
        }
        ENDHLSL

        Pass
        {
            Name "Seaweed"
            Tags { "LightMode"="UniversalForwardOnly" }
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                half3 normalWS : TEXCOORD1;
                float2 uv : TEXCOORD2;
                half3 leaf : TEXCOORD3;
            };

            Varyings Vert(Attributes v)
            {
                Varyings o;
                o.positionWS = Current(v);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                o.uv = v.uv;
                o.leaf = v.leaf.rgb;
                return o;
            }

            // 얇은 잎의 뒷면도 은은하게 빛을 받는다.
            half3 LeafLight(Light source, half3 n)
            {
                half d = dot(n, source.direction);
                half wrapped = 0.24h + 0.56h * saturate(d) + 0.38h * saturate(-d);
                return source.color * (source.distanceAttenuation * source.shadowAttenuation * wrapped);
            }

            half4 Frag(Varyings i, FRONT_FACE_TYPE side : FRONT_FACE_SEMANTIC) : SV_Target
            {
                half3 N = normalize(i.normalWS) * IS_FRONT_VFACE(side,1.0h,-1.0h);
                float t = i.uv.y;
                float u = i.uv.x * 2.0 - 1.0;
                float edge = abs(u);
                half rib = 1.0h - smoothstep(0.0,0.105,edge);
                half filaments = sin(53.0*u + 2.0*sin(5.0*t) + 6.28*i.leaf.r);
                half speckle = sin(19.0*t + 3.0*u + i.leaf.r*6.3) * sin(37.0*t - 11.0*u);
                half3 pigment = lerp(_Root.rgb, _Blade.rgb, smoothstep(0.0,0.54,t));
                half tip = smoothstep(0.39,1.10,t) * (0.32h + i.leaf.g * 0.47h);
                pigment = lerp(pigment, _Tip.rgb, tip + 0.065h * smoothstep(0.78,1.0,edge));
                // 수조의 청록 조명 아래 잘피는 짙은 녹색, 다시마는 황갈색으로 차이를 준다.
                half3 species = lerp(half3(1.04h,0.65h,0.88h),half3(1.39h,0.57h,0.57h),i.leaf.b);
                pigment *= species * lerp(0.67h,1.0h,smoothstep(0.06,0.64,t));
                pigment *= (0.66h + 0.53h*i.leaf.g) * (1.0h + 0.20h*rib + 0.031h*filaments + 0.05h*speckle);

                half3 lighting = lerp(half3(0.24h,0.31h,0.37h),half3(0.53h,0.62h,0.57h),t);
                lighting += LeafLight(GetMainLight(TransformWorldToShadowCoord(i.positionWS)), N);
                #if defined(_ADDITIONAL_LIGHTS)
                    InputData inputData = (InputData)0;
                    inputData.positionWS = i.positionWS;
                    inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.positionCS);
                    uint count = GetAdditionalLightsCount();
                    LIGHT_LOOP_BEGIN(count)
                        lighting += LeafLight(GetAdditionalLight(lightIndex, i.positionWS), N);
                    LIGHT_LOOP_END
                #endif
                half rim = 1.0h - saturate(dot(N,GetWorldSpaceNormalizeViewDir(i.positionWS)));
                return half4(pigment * (lighting + 0.14h * rim * rim),1.0h);
            }
            ENDHLSL
        }

        // 깊이 패스에도 같은 변위를 적용해 수조 물과 잎 사이의 경계가 어긋나지 않게 한다.
        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode"="DepthOnly" }
            ColorMask R
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex DepthVert
            #pragma fragment DepthFrag
            float4 DepthVert(Attributes v) : SV_POSITION { return TransformWorldToHClip(Current(v)); }
            half DepthFrag(float4 p : SV_POSITION) : SV_Target { return p.z; }
            ENDHLSL
        }
    }
}
