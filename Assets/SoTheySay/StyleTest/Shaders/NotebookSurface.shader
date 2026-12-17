// Every solid thing in the style test: paper surface, pencil hatching where it is in shade
// (always, on cover), crayon colour rising from the feet, an ink outline of constant width.
Shader "SoTheySay/Notebook/Surface"
{
    Properties
    {
        _Paper ("Paper", Color) = (0.969, 0.945, 0.890, 1)
        _Ink ("Ink", Color) = (0.16, 0.17, 0.27, 1)
        _Pencil ("Pencil", Color) = (0.56, 0.54, 0.60, 1)
        _Rule ("Ruled line", Color) = (0.74, 0.83, 0.93, 1)
        _Margin ("Margin line", Color) = (0.91, 0.63, 0.63, 1)
        _FillColor ("Crayon colour", Color) = (0.91, 0.27, 0.49, 1)
        _Fill ("Crayon level (0..1)", Range(0, 1)) = 0
        _FillBottom ("Crayon bottom (world Y)", Float) = 0
        _FillTop ("Crayon top (world Y)", Float) = 3
        _Cover ("Cover: always shaded", Range(0, 1)) = 0
        _HatchFreq ("Hatch lines per metre", Float) = 9
        _CrayonFreq ("Crayon strokes per metre", Float) = 11
        _LineWidth ("Outline width (px at 1080p)", Float) = 3.2
        _Ruled ("Ruled page (ground)", Range(0, 1)) = 0
        _RuleGap ("Ruled line gap (m)", Float) = 0.9
        _MarginX ("Margin line x (m)", Float) = -9
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        CBUFFER_START(UnityPerMaterial)
            float4 _Paper, _Ink, _Pencil, _Rule, _Margin, _FillColor;
            float _Fill, _FillBottom, _FillTop, _Cover, _HatchFreq, _CrayonFreq, _LineWidth, _Ruled, _RuleGap, _MarginX;
        CBUFFER_END
        ENDHLSL

        Pass
        {
            Name "NotebookForward"
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "NotebookCommon.hlsl"

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float4 screenPos : TEXCOORD2;
            };

            Varyings vert(Attributes v)
            {
                Varyings o;
                o.positionWS = TransformObjectToWorld(v.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                o.screenPos = ComputeScreenPos(o.positionCS);
                return o;
            }

            float HatchLines(float u, float amount)
            {
                float aa = max(fwidth(u), 1e-4) * 0.9;
                amount *= saturate(1.6 - aa * 3.0); // fade far-off hatching instead of letting it turn to grey
                float hw = amount * 0.13;
                float f = abs(frac(u) - 0.5);
                return (1.0 - smoothstep(hw - aa, hw + aa, f)) * saturate(amount * 5.0);
            }

            half4 frag(Varyings i) : SV_Target
            {
                float3 wp = i.positionWS;
                float3 n = normalize(i.normalWS);
                float3 col = _Paper.rgb;

                // Ruled notebook page on the ground.
                if (_Ruled > 0.5)
                {
                    float rz = wp.z / _RuleGap;
                    float dz = abs(frac(rz + 0.5) - 0.5) * _RuleGap;
                    float aaz = max(fwidth(wp.z), 1e-4);
                    col = lerp(col, _Rule.rgb, 1.0 - smoothstep(0.018 - aaz, 0.018 + aaz, dz));
                    float dx = abs(wp.x - _MarginX);
                    float aax = max(fwidth(wp.x), 1e-4);
                    col = lerp(col, _Margin.rgb, 1.0 - smoothstep(0.025 - aax, 0.025 + aax, dx));
                }

                // Crayon: belief rises from the feet, with a ragged top edge.
                if (_Fill > 0.001)
                {
                    float edge = (NB_Noise(float3(wp.xz * 5.0, wp.y * 2.0)) - 0.5) * 0.18 * (1.0 - step(0.999, _Fill));
                    float level = lerp(_FillBottom, _FillTop, _Fill) + edge;
                    float inside = 1.0 - smoothstep(level - 0.01, level + 0.01, wp.y);
                    float u = (wp.y + (wp.x + wp.z) * 0.22) * _CrayonFreq;
                    float cover = NB_Crayon(u, wp * 38.0);
                    col = lerp(col, _FillColor.rgb, cover * inside);
                }

                // Pencil shading: in shade, and always on cover (hedges, eaves).
                float4 sc = TransformWorldToShadowCoord(wp);
                Light L = GetMainLight(sc);
                // The ground is only shaded where a shadow falls; walls also turn away from the sun.
                float facing = _Ruled > 0.5 ? saturate(dot(n, L.direction) * 12.0) : saturate(dot(n, L.direction) * 2.2);
                float lit = facing * L.shadowAttenuation;
                float dark = max(1.0 - lit, _Cover * 0.8);
                float wob = (NB_Noise(wp * 2.1) - 0.5) * 0.5;
                float h1 = HatchLines(dot(wp, float3(0.70, 0.70, 0.35)) * _HatchFreq + wob, smoothstep(0.30, 0.70, dark));
                float h2 = HatchLines(dot(wp, float3(-0.62, 0.70, -0.40)) * _HatchFreq * 0.9 + wob, smoothstep(0.9, 1.0, dark) * 0.7);
                col = lerp(col, _Pencil.rgb, saturate(h1 + h2) * 0.7);

                float2 suv = i.screenPos.xy / i.screenPos.w;
                return half4(NB_Finish(col, suv, i.positionCS.xy), 1);
            }
            ENDHLSL
        }

        Pass
        {
            Name "NotebookOutline"
            Tags { "LightMode" = "SRPDefaultUnlit" }
            Cull Front
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "NotebookCommon.hlsl"

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float3 smoothNormal : TEXCOORD3; };
            struct Varyings { float4 positionCS : SV_POSITION; float4 screenPos : TEXCOORD0; };

            Varyings vert(Attributes v)
            {
                Varyings o;
                float3 sn = dot(v.smoothNormal, v.smoothNormal) > 0.01 ? v.smoothNormal : v.normalOS;
                float4 cs = TransformObjectToHClip(v.positionOS.xyz);
                float3 nWS = TransformObjectToWorldNormal(sn);
                float2 nCS = mul((float3x3)UNITY_MATRIX_VP, nWS).xy;
                float2 dir = normalize(nCS * _ScreenParams.xy + 1e-5);
                float boil = 0.75 + 0.5 * NB_Noise(v.positionOS.xyz * 3.0 + _NB_Time * 7.31);
                float px = _LineWidth * boil * (_ScreenParams.y / 1080.0);
                cs.xy += dir * px * 2.0 / _ScreenParams.xy * cs.w;
                o.positionCS = cs;
                o.screenPos = ComputeScreenPos(cs);
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                clip(_LineWidth - 0.01);
                float2 suv = i.screenPos.xy / i.screenPos.w;
                return half4(NB_Finish(_Ink.rgb, suv, i.positionCS.xy), 1);
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            ZWrite On
            ColorMask 0
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
            float3 _LightDirection;
            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; };
            float4 vert(Attributes v) : SV_POSITION
            {
                float3 p = TransformObjectToWorld(v.positionOS.xyz);
                float3 n = TransformObjectToWorldNormal(v.normalOS);
                float4 cs = TransformWorldToHClip(ApplyShadowBias(p, n, _LightDirection));
                #if UNITY_REVERSED_Z
                cs.z = min(cs.z, UNITY_NEAR_CLIP_VALUE);
                #else
                cs.z = max(cs.z, UNITY_NEAR_CLIP_VALUE);
                #endif
                return cs;
            }
            half4 frag() : SV_Target { return 0; }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ZWrite On
            ColorMask R
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            struct Attributes { float4 positionOS : POSITION; };
            float4 vert(Attributes v) : SV_POSITION { return TransformObjectToHClip(v.positionOS.xyz); }
            half4 frag() : SV_Target { return 0; }
            ENDHLSL
        }
    }
}
