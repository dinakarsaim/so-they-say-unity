// Ink on every hard edge of a shape (box corners, roof ridges, window frames), drawn as a pen
// stroke of constant on-screen width that overshoots a little at both ends, like a hand-drawn
// box. The silhouette comes from the Surface shader's outline pass, so outer contours read heavier.
Shader "SoTheySay/Notebook/Edges"
{
    Properties
    {
        _Ink ("Ink", Color) = (0.165, 0.169, 0.271, 1)
        _Width ("Width (px at 1080p)", Float) = 2.3
        _Overshoot ("Overshoot (px at 1080p)", Float) = 5
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry+50" }
        Pass
        {
            Name "EdgesForward"
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "NotebookCommon.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float4 _Ink;
                float _Width, _Overshoot;
            CBUFFER_END

            struct Attributes { float3 p0 : POSITION; float3 p1 : TEXCOORD0; float2 se : TEXCOORD1; };
            struct Varyings { float4 positionCS : SV_POSITION; float across : TEXCOORD0; float4 screenPos : TEXCOORD1; };

            Varyings vert(Attributes v)
            {
                Varyings o;
                float3 w0 = TransformObjectToWorld(v.p0);
                float3 w1 = TransformObjectToWorld(v.p1);
                float3 cam = GetCameraPositionWS();
                w0 += normalize(cam - w0) * 0.03;
                w1 += normalize(cam - w1) * 0.03;
                float4 c0 = TransformWorldToHClip(w0);
                float4 c1 = TransformWorldToHClip(w1);
                float2 s0 = c0.xy / max(c0.w, 1e-4) * _ScreenParams.xy * 0.5;
                float2 s1 = c1.xy / max(c1.w, 1e-4) * _ScreenParams.xy * 0.5;
                float2 dir = normalize(s1 - s0 + float2(1e-5, 0));
                float2 nrm = float2(-dir.y, dir.x);
                bool atEnd = v.se.y > 0.5;
                float4 c = atEnd ? c1 : c0;
                float scale = _ScreenParams.y / 1080.0;
                float boil = NB_Noise(v.p0 * 5.3 + v.p1 * 2.1 + _NB_Time * 5.0);
                float over = _Overshoot * scale * (0.4 + 0.9 * NB_Noise(v.p0 * 3.1 + v.p1 + _NB_Time * 3.3 + v.se.y * 4.0));
                float2 offPx = nrm * v.se.x * _Width * scale * 0.5 * (0.8 + 0.45 * boil)
                             + dir * (atEnd ? over : -over)
                             + nrm * (boil - 0.5) * 1.3 * scale;
                c.xy += offPx * 2.0 / _ScreenParams.xy * c.w;
                o.positionCS = c;
                o.across = v.se.x;
                o.screenPos = ComputeScreenPos(c);
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                float a = 1.0 - smoothstep(0.55, 1.0, abs(i.across));
                float2 suv = i.screenPos.xy / i.screenPos.w;
                return half4(NB_Finish(_Ink.rgb, suv, i.positionCS.xy), a);
            }
            ENDHLSL
        }
    }
}
