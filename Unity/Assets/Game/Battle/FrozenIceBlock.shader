Shader "YuanQi/FrozenIceBlock"
{
    Properties
    {
        _BaseColor ("Ice tint", Color) = (.42,.76,.94,.38)
        _RimColor ("Frosted edges", Color) = (.65,.91,1,1)
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Back
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                half4 _RimColor;
            CBUFFER_END
            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0;
                half3 normalWS : TEXCOORD1; float3 positionOS : TEXCOORD2; };
            Varyings Vert(Attributes input)
            {
                Varyings output;
                VertexPositionInputs position = GetVertexPositionInputs(input.positionOS.xyz);
                output.positionCS = position.positionCS; output.positionWS = position.positionWS;
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.positionOS = input.positionOS.xyz;
                return output;
            }
            half4 Frag(Varyings input) : SV_Target
            {
                half3 normal = normalize(input.normalWS);
                half3 view = GetWorldSpaceNormalizeViewDir(input.positionWS);
                half rim = pow(1 - saturate(dot(normal, view)), 3);
                Light light = GetMainLight();
                half diffuse = .65 + .35 * saturate(dot(normal, light.direction));
                half specular = pow(saturate(dot(normal, normalize(light.direction + view))), 80);
                half frost = saturate((.17 - input.positionOS.y) * 3) +
                    saturate((input.positionOS.y - .87) * 2.5);
                float3 p = input.positionOS * float3(1, 2, 1);
                half cloud = sin(p.x * 17 + p.y * 9 + p.z * 13) *
                    sin(p.y * 21 - p.z * 16) * .5 + .5;
                cloud = smoothstep(.35, .85, cloud);
                half grain = frac(sin(dot(floor(p * 180), float3(127.1,311.7,74.7))) * 43758.5453);
                half3 tint = _BaseColor.rgb * diffuse + _RimColor.rgb *
                    (rim * .5 + frost * .22 + cloud * .12 + grain * .025);
                tint += light.color * specular * .7;
                return half4(tint, saturate(_BaseColor.a + rim * .4 + frost * .3 + cloud * .1 + specular * .18));
            }
            ENDHLSL
        }
    }
}
