Shader "YuanQi/Arenas/CoastalWater"
{
    Properties { _BaseColor("Deep water",Color)=(.045,.29,.35,1) _ShallowColor("Ripples",Color)=(.20,.57,.57,1) }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct Attributes { float4 positionOS:POSITION; };
            struct Varyings { float4 positionCS:SV_POSITION; float3 world:TEXCOORD0; };
            CBUFFER_START(UnityPerMaterial)
            half4 _BaseColor; half4 _ShallowColor;
            CBUFFER_END
            Varyings vert(Attributes v) { Varyings o; o.world=TransformObjectToWorld(v.positionOS.xyz); o.positionCS=TransformWorldToHClip(o.world); return o; }
            float hash(float2 p) { return frac(sin(dot(p,float2(127.1,311.7)))*43758.5453); }
            float noise(float2 p)
            {
                float2 a=floor(p), b=frac(p); b=b*b*(3-2*b);
                return lerp(lerp(hash(a),hash(a+float2(1,0)),b.x),lerp(hash(a+float2(0,1)),hash(a+1),b.x),b.y);
            }
            half4 frag(Varyings i):SV_Target
            {
                float2 p=i.world.xz;
                float distortion=noise(p*.17+_Time.y*.025);
                float waves=sin(p.y*1.1+p.x*.15+distortion*7-_Time.y*.65);
                float ripple=pow(saturate(waves*.5+.5),14)*smoothstep(.38,.8,noise(p*.8+_Time.y*.03));
                float dist=distance(i.world,_WorldSpaceCameraPos);
                half3 color=lerp(_BaseColor.rgb,_ShallowColor.rgb,.12+noise(p*.06)*.22+ripple*.6);
                float foam=(1-smoothstep(.3,1.5,abs(length(p)-(14+distortion))))*smoothstep(.4,.7,noise(p*1.2+_Time.y*.09));
                color=lerp(color,half3(.75,.85,.81),foam*.65);
                color=lerp(color,half3(.55,.70,.72),saturate(dist/1800));
                return half4(color,1);
            }
            ENDHLSL
        }
    }
}
