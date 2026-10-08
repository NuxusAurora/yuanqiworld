// DarkTrapShard.shader —— 陷阱（暗版嵚）变体 B 的暗色玻璃碎片（URP 17 / Unity 6）
// DarkTrapWall.cs 把全部碎片合成一个动态网格（每块三角形独立顶点 + 面法线 = 平直着色），每块的透明度写在顶点色 Alpha 里。
// 对应网页版 MeshStandardMaterial（color 0x1b0b2a、emissive 0x0a0312、roughness 0.18、metalness 0.35、flatShading、双面、opacity 0.92→0）：
//   主光源漫反射 + GGX 高光（URP 同款简化 BRDF）+ 球谐环境光 + 自发光；不接收阴影、不投影。
// 普通透明混合、双面（背面自动翻转法线）、不写深度。参数在 UnityPerMaterial 常量缓冲里，兼容 SRP Batcher。
Shader "Hark/DarkTrapShard"
{
    Properties
    {
        _BaseColor ("颜色", Color) = (0.106, 0.043, 0.165, 1)
        _EmissionColor ("自发光", Color) = (0.039, 0.012, 0.071, 1)
        _Metallic ("金属度", Range(0, 1)) = 0.35
        _Roughness ("粗糙度", Range(0.02, 1)) = 0.18
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent" "RenderType" = "Transparent" "IgnoreProjector" = "True" }
        Pass
        {
            Name "DarkShard"
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
            ZWrite Off
            ZTest LEqual
            Cull Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseColor, _EmissionColor;
                float _Metallic, _Roughness;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float4 color : COLOR; };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 normalWS : TEXCOORD0;
                float3 positionWS : TEXCOORD1;
                float alpha : TEXCOORD2;
            };

            Varyings vert(Attributes v)
            {
                Varyings o;
                o.positionWS = TransformObjectToWorld(v.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                o.alpha = v.color.a;
                return o;
            }

            half4 frag(Varyings i, FRONT_FACE_TYPE face : FRONT_FACE_SEMANTIC) : SV_Target
            {
                float3 n = normalize(i.normalWS) * IS_FRONT_VFACE(face, 1.0, -1.0);
                float3 v = normalize(GetCameraPositionWS() - i.positionWS);
                Light ml = GetMainLight();
                float3 l = normalize(ml.direction);
                float3 albedo = _BaseColor.rgb;
                float3 diffC = albedo * (1.0 - _Metallic);
                float3 specC = lerp(float3(0.04, 0.04, 0.04), albedo, _Metallic);
                float NoL = saturate(dot(n, l));
                float3 h = SafeNormalize(l + v);
                float NoH = saturate(dot(n, h)), LoH = saturate(dot(l, h));
                float rough = max(_Roughness * _Roughness, 0.0078125);    // three.js roughness 为感知粗糙度
                float a2 = rough * rough;
                float d = NoH * NoH * (a2 - 1.0) + 1.00001;
                float specTerm = a2 / ((d * d) * max(0.1, LoH * LoH) * (rough * 4.0 + 2.0));
                float3 direct = (diffC + specC * specTerm) * ml.color * (NoL * ml.distanceAttenuation);
                float3 ambient = diffC * SampleSH(n);
                float3 col = direct + ambient + _EmissionColor.rgb;
                return half4(col, saturate(i.alpha));
            }
            ENDHLSL
        }
    }
    FallBack Off
}
