// SteelClawParticle.shader —— 钢铁龙爪 粒子 / 撞击闪片（URP 17 / Unity 6）
// SteelDragonClaw.cs 用它画：速度拉伸的实体火花 / 金属屑 / 木屑 / 速度线（_Mode = 0）、柔边尘土（_Mode = 1）、
//   锯齿星形撞击闪片（_Mode = 2，贴图 RGBA）。粒子池 = 一个动态网格 = 一次 draw call，四边形在 CPU 上按速度方向拉伸。
// 形状与网页版 PART_FS 相同：
//   火花：Alpha = (1 - smoothstep(.2, .5, |v - .5|)) × (1 - smoothstep(.25, .5, |u - .5|))（u 沿速度方向）
//   尘土：Alpha = 1 - smoothstep(.12, .5, 到中心距离)
// 颜色：顶点色按 sRGB 存（网页版 ShaderMaterial 直接输出这些数值），线性色彩空间工程里在这里转成线性；_BaseColor 由 Unity 自动转换。
// 普通透明混合（SrcAlpha / OneMinusSrcAlpha）—— 不发光、不加色、不依赖 Bloom；双面、不写深度、做深度测试。
// 参数在 UnityPerMaterial 常量缓冲里，兼容 SRP Batcher。
Shader "Hark/SteelClawParticle"
{
    Properties
    {
        [NoScaleOffset] _MainTex ("贴图（仅闪片模式）", 2D) = "white" {}
        _BaseColor ("颜色 / 透明度", Color) = (1, 1, 1, 1)
        [Enum(Spark,0,Dust,1,Texture,2)] _Mode ("模式", Float) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent" "RenderType" = "Transparent" "IgnoreProjector" = "True" "PreviewType" = "Plane" }
        Pass
        {
            Name "SteelClawParticle"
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

            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseColor;
                float _Mode;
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
                float2 q = i.uv - 0.5;
                float3 rgb = i.color.rgb;
                float a;
                if (_Mode > 1.5)
                {
                    float4 t = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv);
                    rgb *= t.rgb; a = t.a;
                }
                else if (_Mode > 0.5) a = 1.0 - smoothstep(0.12, 0.5, length(q));
                else a = (1.0 - smoothstep(0.2, 0.5, abs(q.y))) * (1.0 - smoothstep(0.25, 0.5, abs(q.x)));
                a *= i.color.a;
                if (a < 0.01) discard;
                return half4(rgb, saturate(a));
            }
            ENDHLSL
        }
    }
    FallBack Off
}
