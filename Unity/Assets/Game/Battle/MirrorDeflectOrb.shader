// MirrorDeflectOrb.shader —— 镜像偏转 紫色能量球外壳（URP 17 / Unity 6）
// 与网页版 orbShell 的 ShaderMaterial 相同：
//   f   = 1 - |N·V|
//   sw  = 0.5 + 0.5·sin(atan2(P.z', P.x)·5 + P.y·6 - t·9)          （P 为物体空间坐标，P.z' = -P.z 即网页版的 z）
//   col = lerp(_Inner (.78,.6,1), _Outer (.34,.12,.62), smoothstep(.2, .95, f));  col = lerp(col, _Swirl (.95,.88,1), sw·(1 - f)·.35)
//   a   = (.35 + .6·f^1.4) × _Alpha
// 网页版这段着色器不做色彩空间转换（输出值即显示值），所以三个颜色按 sRGB 当作 Color 属性给出，由 Unity 自动转成线性。
// 普通透明混合、不写深度（网页 depthWrite = false）、背面剔除。不发光、不加色。参数在 UnityPerMaterial 常量缓冲里，兼容 SRP Batcher。
Shader "Hark/MirrorDeflectOrb"
{
    Properties
    {
        _Inner ("中心色", Color) = (0.78, 0.6, 1, 1)
        _Outer ("边缘色", Color) = (0.34, 0.12, 0.62, 1)
        _Swirl ("旋纹色", Color) = (0.95, 0.88, 1, 1)
        _TimeS ("时间", Float) = 0
        _Alpha ("透明度", Float) = 1
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent" "RenderType" = "Transparent" "IgnoreProjector" = "True" }
        Pass
        {
            Name "MirrorDeflectOrb"
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
            ZWrite Off
            ZTest LEqual
            Cull Back

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _Inner, _Outer, _Swirl;
                float _TimeS, _Alpha;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 normalWS : TEXCOORD0; float3 positionWS : TEXCOORD1; float3 positionOS : TEXCOORD2; };

            Varyings vert(Attributes v)
            {
                Varyings o;
                o.positionWS = TransformObjectToWorld(v.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                o.positionOS = v.positionOS.xyz;
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                float3 n = normalize(i.normalWS);
                float3 vdir = normalize(GetCameraPositionWS() - i.positionWS);
                float f = 1.0 - abs(dot(n, vdir));
                float3 P = i.positionOS;
                float sw = 0.5 + 0.5 * sin(atan2(-P.z, P.x) * 5.0 + P.y * 6.0 - _TimeS * 9.0);
                float3 c = lerp(_Inner.rgb, _Outer.rgb, smoothstep(0.2, 0.95, f));
                c = lerp(c, _Swirl.rgb, sw * (1.0 - f) * 0.35);
                float a = (0.35 + 0.6 * pow(max(f, 1e-4), 1.4)) * _Alpha;
                return half4(c, saturate(a));
            }
            ENDHLSL
        }
    }
    FallBack Off
}
