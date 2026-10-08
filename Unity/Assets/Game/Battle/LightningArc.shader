Shader "Hark/LightningArc"
{
    Properties
    {
        _Color ("电弧颜色", Color) = (0.886, 0.839, 1.0, 1)
        _Opacity ("不透明度", Float) = 1
        _TimeS ("Time", Float) = 0
        _Flow ("流速", Float) = 3
        _Freq ("主脉冲密度", Float) = 2.5
        _Freq2 ("次脉冲密度", Float) = 6.3
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent+30" "RenderType" = "Transparent" "IgnoreProjector" = "True" "PreviewType" = "Plane" }
        Pass
        {
            Name "Arc"
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha One
            ZWrite Off
            ZTest LEqual
            Cull Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _Color;
                float _Opacity, _TimeS, _Flow, _Freq, _Freq2;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float s : TEXCOORD0;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings vert(Attributes v)
            {
                Varyings o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
                o.s = v.uv.x;
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                float p = frac(i.s * _Freq - _TimeS * _Flow);
                float q = frac(i.s * _Freq2 - _TimeS * _Flow * 1.7 + 0.37);
                float pulse = smoothstep(0.55, 1.0, p) * (1.0 - smoothstep(0.97, 1.0, p)) + 0.5 * smoothstep(0.8, 1.0, q);
                // 网页版写入 8 位画布，颜色和透明度在混合前都被截到 0..1；HDR 目标下这里手动截断以保持同样的观感
                float3 col = saturate(_Color.rgb * (1.0 + pulse * 0.6));
                float a = saturate(_Opacity * (0.32 + pulse * 1.1));
                return half4(col, a);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
