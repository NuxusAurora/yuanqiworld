// SteelClawTrail.shader —— 钢铁龙爪 月牙刀光 / 扇面（URP 17 / Unity 6）
// SteelDragonClaw.cs 用它画每根爪尖的细月牙刀光带（银白 → 冷蓝）和每次斩击的一道淡扇面。
// 网页版是 MeshBasicMaterial（顶点色 + 透明度，toneMapped = false）：颜色 = 顶点色，透明度 = 顶点 Alpha（爪尖一侧不透明、内侧 0）。
// 顶点色按 sRGB 存，线性色彩空间工程里在这里转成线性；_BaseColor（整体乘色 / 透明度）由 Unity 自动转换。
// 普通透明混合（SrcAlpha / OneMinusSrcAlpha），不发光、不加色、不依赖 Bloom；双面、不写深度。
// 参数在 UnityPerMaterial 常量缓冲里，兼容 SRP Batcher。
Shader "Hark/SteelClawTrail"
{
    Properties
    {
        _BaseColor ("整体乘色 / 透明度", Color) = (1, 1, 1, 1)
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent" "RenderType" = "Transparent" "IgnoreProjector" = "True" }
        Pass
        {
            Name "SteelClawTrail"
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
            ZWrite Off
            ZTest LEqual
            Cull Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseColor;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float4 color : COLOR; };
            struct Varyings { float4 positionCS : SV_POSITION; float4 color : COLOR; };

            Varyings vert(Attributes v)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
                float4 c = v.color;
                #if !defined(UNITY_COLORSPACE_GAMMA)
                c.rgb = SRGBToLinear(c.rgb);
                #endif
                o.color = c * _BaseColor;
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                if (i.color.a < 0.004) discard;
                return half4(i.color.rgb, saturate(i.color.a));
            }
            ENDHLSL
        }
    }
    FallBack Off
}
