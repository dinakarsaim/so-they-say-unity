// Pen lines drawn into the world with a LineRenderer: Pip's whisper arc (biro), a grown-up's
// gaze (red pen), the path and the hills (ink). Dashes are counted along the line.
Shader "SoTheySay/Notebook/Line"
{
    Properties
    {
        _Color ("Pen colour", Color) = (0.16, 0.17, 0.27, 1)
        _Dashes ("Dash count (0 = solid)", Float) = 0
        _DashFill ("Dash length (0..1)", Range(0.1, 1)) = 0.55
        _Alpha ("Fade", Range(0, 1)) = 1
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent" }
        Pass
        {
            Name "LineForward"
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
                float4 _Color;
                float _Dashes, _DashFill, _Alpha;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; float4 color : COLOR; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; float4 screenPos : TEXCOORD1; float4 color : COLOR; };

            Varyings vert(Attributes v)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
                o.uv = v.uv;
                o.color = v.color;
                o.screenPos = ComputeScreenPos(o.positionCS);
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                float a = _Alpha * i.color.a;
                if (_Dashes > 0.5)
                {
                    float u = i.uv.x * _Dashes;
                    float aa = max(fwidth(u), 1e-4);
                    a *= 1.0 - smoothstep(_DashFill - aa, _DashFill + aa, frac(u));
                }
                // soften the pen's edges across the stroke
                a *= 1.0 - smoothstep(0.38, 0.5, abs(i.uv.y - 0.5));
                float2 suv = i.screenPos.xy / i.screenPos.w;
                return half4(NB_Finish(_Color.rgb, suv, i.positionCS.xy), a);
            }
            ENDHLSL
        }
    }
}
