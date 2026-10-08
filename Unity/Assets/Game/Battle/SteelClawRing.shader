// SteelClawRing.shader —— 钢铁龙爪 冲击环（URP 17 / Unity 6）
// SteelDragonClaw.cs 用它画：对撞时的竖直冲击环、对撞 / 重命中时的地面尘环。
// 与网页版 RING_FS 相同：r = 到中心距离 × 2，Alpha = (1 - smoothstep(0, _W, |r - _R|)) × _A；颜色 = _BaseColor（实体色，非发光）。
// _R 随时间 0.2 → 0.95（easeOut），_A 按 (1 - k)² 淡出，由脚本逐帧设置。
// 普通透明混合，不发光、不加色；双面、不写深度。参数在 UnityPerMaterial 常量缓冲里，兼容 SRP Batcher。
Shader "Hark/SteelClawRing"
{
    Properties
    {
        _BaseColor ("颜色", Color) = (0.92, 0.92, 0.94, 1)
        _R ("环半径（0–1）", Float) = 0.2
        _W ("环宽", Float) = 0.12
        _A ("透明度", Float) = 0.7
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent" "RenderType" = "Transparent" "IgnoreProjector" = "True" "PreviewType" = "Plane" }
        Pass
        {
            Name "SteelClawRing"
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
            ZWrite Off
            ZTest LEqual
            Cull Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseColor;
                float _R;
                float _W;
                float _A;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; };

            Varyings vert(Attributes v)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
                o.uv = v.uv;
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                float r = length(i.uv - 0.5) * 2.0;
                float a = (1.0 - smoothstep(0.0, max(_W, 1e-4), abs(r - _R))) * _A * _BaseColor.a;
                if (a < 0.01) discard;
                return half4(_BaseColor.rgb, saturate(a));
            }
            ENDHLSL
        }
    }
    FallBack Off
}
