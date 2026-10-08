// DarkTrapParticle.shader —— 陷阱（暗版嵚）通用无光照透明材质（URP 17 / Unity 6）
// DarkTrapWall.cs 用它画：黑气 / 火星粒子池（一个动态网格 = 一次 draw call）、冲击环、枪口焰、光团、弹道、
//   线的暗色晕带 / 品红细边、端点火星、暗弹紫环、弹丸、碎片紫色描边（Lines 拓扑）。
// 颜色 = 顶点色 × _BaseColor，透明度 = 贴图 Alpha × 顶点色 Alpha × _BaseColor.a（与网页版点精灵 / MeshBasicMaterial 相同，贴图只用 Alpha）。
// 顶点色按 sRGB 存（与网页版 hex 颜色一致），线性色彩空间工程里在这里转成线性；_BaseColor 由 Unity 自动转换。
// 普通透明混合（SrcAlpha / OneMinusSrcAlpha）、双面、不写深度；_ZTest 可设为 Always（黑气与网页版一样不做深度测试）。
// 参数在 UnityPerMaterial 常量缓冲里，兼容 SRP Batcher。
Shader "Hark/DarkTrapParticle"
{
    Properties
    {
        [NoScaleOffset] _MainTex ("贴图（只用 Alpha）", 2D) = "white" {}
        _BaseColor ("颜色 / 透明度", Color) = (1, 1, 1, 1)
        [Enum(UnityEngine.Rendering.CompareFunction)] _ZTest ("深度测试", Float) = 4
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent" "RenderType" = "Transparent" "IgnoreProjector" = "True" "PreviewType" = "Plane" }
        Pass
        {
            Name "DarkParticle"
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
            ZWrite Off
            ZTest [_ZTest]
            Cull Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"

            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseColor;
                float _ZTest;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float4 color : COLOR; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float4 color : COLOR; float2 uv : TEXCOORD0; };

            Varyings vert(Attributes v)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
                float4 c = v.color;
                #if !defined(UNITY_COLORSPACE_GAMMA)
                c.rgb = SRGBToLinear(c.rgb);
                #endif
                o.color = c * _BaseColor;
                o.uv = v.uv;
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                float a = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv).a * i.color.a;
                if (a < 0.004) discard;
                return half4(i.color.rgb, saturate(a));
            }
            ENDHLSL
        }
    }
    FallBack Off
}
