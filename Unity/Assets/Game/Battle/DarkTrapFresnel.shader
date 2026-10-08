// DarkTrapFresnel.shader —— 陷阱（暗版嵚）的暗色实体 + 紫色掠射描边（URP 17 / Unity 6）
// DarkTrapWall.cs 用它画：两条暗线的圆管（_SwirlAmt = 0）和变体 A 的暗弹（_SwirlAmt = 0.35，带旋转纹）。
//   fr  = pow(1 - |N·V|, 2)
//   sw  = 0.5 + 0.5·sin(atan2(P.y, P.z')·5 + P.x·30 - t·9)     （P 为物体空间坐标，P.z' 为网页版朝向的 z）
//   col = lerp(_Core, _Rim, saturate(fr · (_RimMul + _SwirlAmt·sw)))，alpha = _Alpha
// 与网页版 LINE_FS / ORB_FS 相同：普通透明混合、写深度（three.js transparent 材质默认 depthWrite = true）、背面剔除。
// 参数在 UnityPerMaterial 常量缓冲里，兼容 SRP Batcher。
Shader "Hark/DarkTrapFresnel"
{
    Properties
    {
        _Core ("实体暗色", Color) = (0.1718, 0.0861, 0.2209, 1)
        _Rim ("描边紫", Color) = (0.604, 0.298, 1, 1)
        _RimMul ("描边强度", Float) = 0.75
        _SwirlAmt ("旋转纹强度", Float) = 0
        _TimeS ("Time", Float) = 0
        _Alpha ("透明度", Float) = 1
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent" "RenderType" = "Transparent" "IgnoreProjector" = "True" }
        Pass
        {
            Name "DarkFresnel"
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
            ZWrite On
            ZTest LEqual
            Cull Back

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _Core, _Rim;
                float _RimMul, _SwirlAmt, _TimeS, _Alpha;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 normalWS : TEXCOORD0;
                float3 positionWS : TEXCOORD1;
                float3 positionOS : TEXCOORD2;
            };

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
                float fr = 1.0 - abs(dot(n, vdir)); fr *= fr;
                float3 P = i.positionOS;
                float sw = 0.5 + 0.5 * sin(atan2(P.y, -P.z) * 5.0 + P.x * 30.0 - _TimeS * 9.0);
                float3 col = lerp(_Core.rgb, _Rim.rgb, saturate(fr * (_RimMul + _SwirlAmt * sw)));
                return half4(col, saturate(_Alpha));
            }
            ENDHLSL
        }
    }
    FallBack Off
}
