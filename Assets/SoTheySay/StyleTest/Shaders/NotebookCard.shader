// Flat drawn cards standing in the 3D village: characters, doodles, the sky page, captions.
// The mask marks where crayon may go; belief colours it in from the bottom up.
Shader "SoTheySay/Notebook/Card"
{
    Properties
    {
        _MainTex ("Drawing", 2D) = "white" {}
        _MaskTex ("Colour-in mask (R)", 2D) = "black" {}
        _FillColor ("Crayon colour", Color) = (0.91, 0.27, 0.49, 1)
        _Fill ("Crayon level (0..1)", Range(0, 1)) = 0
        _CrayonFreq ("Crayon strokes per card height", Float) = 26
        _Alpha ("Fade", Range(0, 1)) = 1
        _Night ("Affected by night (0..1)", Range(0, 1)) = 1
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
        TEXTURE2D(_MaskTex); SAMPLER(sampler_MaskTex);
        CBUFFER_START(UnityPerMaterial)
            float4 _MainTex_ST, _FillColor;
            float _Fill, _CrayonFreq, _Alpha, _Night;
        CBUFFER_END
        ENDHLSL

        Pass
        {
            Name "CardForward"
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "NotebookCommon.hlsl"

            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; float4 screenPos : TEXCOORD1; };

            Varyings vert(Attributes v)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
                o.uv = v.uv;
                o.screenPos = ComputeScreenPos(o.positionCS);
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                half4 d = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv);
                float mask = SAMPLE_TEXTURE2D(_MaskTex, sampler_MaskTex, i.uv).r;
                float3 col = d.rgb;
                if (_Fill > 0.001 && mask > 0.01)
                {
                    float edge = (NB_Noise2(float2(i.uv.x * 9.0, 3.1)) - 0.5) * 0.05 * (1.0 - step(0.999, _Fill));
                    float inside = 1.0 - smoothstep(_Fill + edge - 0.004, _Fill + edge + 0.004, i.uv.y);
                    float u = (i.uv.y + i.uv.x * 0.16) * _CrayonFreq;
                    float cover = NB_Crayon(u, float3(i.uv * float2(110.0, 170.0), 1.7));
                    float paperness = saturate((NB_Luma(col) - 0.12) / 0.55);
                    col = lerp(col, lerp(col, _FillColor.rgb, cover), paperness * mask * inside);
                }
                float2 suv = i.screenPos.xy / i.screenPos.w;
                float3 fin = NB_Finish(col, suv, i.positionCS.xy);
                col = lerp(col, fin, _Night);
                return half4(col, d.a * _Alpha);
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            ZWrite On
            ColorMask 0
            Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
            float3 _LightDirection;
            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; };
            Varyings vert(Attributes v)
            {
                Varyings o;
                float3 p = TransformObjectToWorld(v.positionOS.xyz);
                float3 n = TransformObjectToWorldNormal(v.normalOS);
                float4 cs = TransformWorldToHClip(ApplyShadowBias(p, n, _LightDirection));
                #if UNITY_REVERSED_Z
                cs.z = min(cs.z, UNITY_NEAR_CLIP_VALUE);
                #else
                cs.z = max(cs.z, UNITY_NEAR_CLIP_VALUE);
                #endif
                o.positionCS = cs;
                o.uv = v.uv;
                return o;
            }
            half4 frag(Varyings i) : SV_Target
            {
                clip(SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv).a * _Alpha - 0.5);
                return 0;
            }
            ENDHLSL
        }
    }
}
