Shader "CG/Final_SilverScales"
{
    Properties
    {
        _BaseMap ("Sardine", 2D) = "white" {}
        _Glint ("Silver glint", Range(0, 2)) = .88
        _Tail ("Tail amplitude", Range(0, .16)) = .088
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" "DisableBatching"="True" }
        ZWrite On
        Cull Back
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        TEXTURE2D(_BaseMap);
        SAMPLER(sampler_BaseMap);
        CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST;
            float _Glint;
            float _Tail;
        CBUFFER_END
        struct Attributes
        {
            float3 positionOS : POSITION;
            float3 normalOS : NORMAL;
            float2 uv : TEXCOORD0;
            UNITY_VERTEX_INPUT_INSTANCE_ID
        };
        struct Varyings
        {
            float4 positionCS : SV_POSITION;
            float3 positionWS : TEXCOORD0;
            half3 normalWS : TEXCOORD1;
            float2 uv : TEXCOORD2;
        };
        Varyings Swim(Attributes v)
        {
            UNITY_SETUP_INSTANCE_ID(v);
            float3 p = v.positionOS;
            float size = length(TransformObjectToWorldDir(float3(0,1,0),false));
            float u = saturate((v.uv.x - .03) / .94);
            // 몸길이에 따라 주기와 위상을 다르게 하고, 아가미 뒤부터 꼬리로 갈수록 크게 흔든다.
            float wave = _Time.y * (15.3 - 31.0*(size-.30)) + 340.0*size - 6.6*u;
            float a = max(0.0,(u-.22)/.78);
            float sway = _Tail * a*a * sin(wave);
            float slope = _Tail * (2.0*a/.78 * sin(wave) - 6.6*a*a*cos(wave));
            float3 n = v.normalOS;
            p.x += sway;
            n.z += n.x * slope * (p.z * (.5-u) < 0 ? -1.0 : 1.0);
            Varyings o;
            o.positionWS = TransformObjectToWorld(p);
            o.positionCS = TransformWorldToHClip(o.positionWS);
            o.normalWS = TransformObjectToWorldNormal(n);
            o.uv = v.uv;
            return o;
        }
        ENDHLSL
        Pass
        {
            Name "Silver"
            Tags { "LightMode"="UniversalForwardOnly" }
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Swim
            #pragma fragment Shade
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            half4 Shade(Varyings i) : SV_Target
            {
                half3 n = normalize(i.normalWS);
                half3 eye = GetWorldSpaceNormalizeViewDir(i.positionWS);
                half3 albedo = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).rgb;
                half luma = dot(albedo,half3(.27,.63,.10));
                half3 color = lerp(albedo,luma.xxx,.75) * half3(.86,1.04,1.14);
                Light sun = GetMainLight();
                half3 lighting = half3(.75,.89,.98) + .32*n.y;
                lighting += .36*sun.color * saturate(dot(n,sun.direction));
                // 빛이 들어오는 수면과 밝은 관람창이 비치는 각도에서만 은색 옆구리가 밝아진다.
                half3 r = reflect(-eye,n);
                half sky = smoothstep(.12,.94,r.y);
                half band = saturate(1.0 - abs(r.y-.32)*3.3);
                half spec = .58*sky*sky + .46*band*band + .7*pow(saturate(dot(r,sun.direction)),24.0);
                half3 sheen = half3(.84,.97,1.0) * spec * _Glint * saturate(3.6*luma);
                return half4(color * lighting + sheen, 1);
            }
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode"="DepthOnly" }
            ColorMask R
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Swim
            #pragma fragment Depth
            #pragma multi_compile_instancing
            float Depth(Varyings i) : SV_Target { return i.positionCS.z; }
            ENDHLSL
        }
    }
}
