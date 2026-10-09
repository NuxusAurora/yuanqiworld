// MirrorDeflectFx.shader —— 镜像偏转 通用特效着色器（URP 17 / Unity 6）
// MirrorDeflect.cs 用它画（_Mode 选择形状，全部普通透明混合 SrcAlpha / OneMinusSrcAlpha —— 不发光、不加色、不依赖 Bloom）：
//   0 火花 / 碎石：速度拉伸的实体小条，Alpha = (1 - smoothstep(.2, .5, |v - .5|)) × (1 - smoothstep(.25, .5, |u - .5|))（同网页 PART_FS）
//   1 尘土 / 紫烟 / 银色微尘：柔边圆，Alpha = 1 - smoothstep(.12, .5, 到中心距离)
//   2 贴图：星形闪片（银青 / 橙 / 紫）、焦痕；RGB × 贴图、Alpha × 贴图 Alpha
//   3 冲击环：r = 到中心距离 × 2，Alpha = (1 - smoothstep(0, _W, |r - _R|)) × _A（同网页 RING_FS）
//   4 顶点色：弹道拖尾 / 青白折角（相机朝向条带）、弹丸、紫球内核、枪下阴影
//   5 天空穹顶：竖直渐变（同网页 sky 着色器，_SkyLow / _SkyMid / _SkyHigh 为线性值），双面关闭 = 只画内侧
// 顶点色按 sRGB 存（网页版这些颜色是显示值），线性色彩空间工程里在这里转成线性；_BaseColor 由 Unity 自动转换。
// _Cull / _ZWrite 可在材质上改（天空穹顶：正面剔除 + 写深度，避免被 URP 天空盒覆盖）。参数在 UnityPerMaterial 常量缓冲里，兼容 SRP Batcher。
Shader "Hark/MirrorDeflectFx"
{
    Properties
    {
        [NoScaleOffset] _MainTex ("贴图（模式 2）", 2D) = "white" {}
        _BaseColor ("颜色 / 透明度", Color) = (1, 1, 1, 1)
        [Enum(Spark,0,Dust,1,Texture,2,Ring,3,VertexColor,4,Sky,5)] _Mode ("模式", Float) = 0
        _R ("环半径（模式 3）", Float) = 0.2
        _W ("环宽（模式 3）", Float) = 0.12
        _A ("环透明度（模式 3）", Float) = 0.7
        _SkyLow ("天空 下", Vector) = (0.235, 0.24, 0.26, 1)
        _SkyMid ("天空 中", Vector) = (0.38, 0.41, 0.46, 1)
        _SkyHigh ("天空 上", Vector) = (0.56, 0.62, 0.7, 1)
        [Enum(UnityEngine.Rendering.CullMode)] _Cull ("剔除", Float) = 0
        [Enum(Off,0,On,1)] _ZWrite ("写深度", Float) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent" "RenderType" = "Transparent" "IgnoreProjector" = "True" "PreviewType" = "Plane" }
        Pass
        {
            Name "MirrorDeflectFx"
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
            ZWrite [_ZWrite]
            ZTest LEqual
            Cull [_Cull]

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"

            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseColor, _SkyLow, _SkyMid, _SkyHigh;
                float _Mode, _R, _W, _A, _Cull, _ZWrite;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float4 color : COLOR; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float4 color : COLOR; float2 uv : TEXCOORD0; float3 dirOS : TEXCOORD1; };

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
                o.dirOS = v.positionOS.xyz;
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                float2 q = i.uv - 0.5;
                float3 rgb = i.color.rgb;
                float a;
                if (_Mode > 4.5)
                {
                    float h = normalize(i.dirOS).y;
                    float3 c = lerp(_SkyLow.rgb, _SkyMid.rgb, smoothstep(-0.02, 0.3, h));
                    c = lerp(c, _SkyHigh.rgb, smoothstep(0.3, 1.0, h));
                    return half4(c, 1.0);
                }
                else if (_Mode > 3.5) a = 1.0;
                else if (_Mode > 2.5)
                {
                    float r = length(q) * 2.0;
                    a = (1.0 - smoothstep(0.0, max(_W, 1e-4), abs(r - _R))) * _A;
                }
                else if (_Mode > 1.5)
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
