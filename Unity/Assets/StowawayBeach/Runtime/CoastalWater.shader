Shader "YuanQi/Beach/CoastalWater"
{
    Properties { _BaseColor("Water",Color)=(.025,.10,.13,1) }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct A { float4 vertex:POSITION; };
            struct V { float4 position:SV_POSITION; float3 world:TEXCOORD0; float fog:TEXCOORD1; };
            CBUFFER_START(UnityPerMaterial)
            float4 _BaseColor;
            CBUFFER_END
            float wave(float2 p,float t) { return sin(p.x*.8+p.y*.34+t*1.1)*.07+sin(p.x*.24-p.y*1.2-t*.82)*.045+sin(p.x*2.5+p.y*1.7+t)*.018; }
            V vert(A i) { V o; float3 p=TransformObjectToWorld(i.vertex.xyz); p.y+=sin(p.x*.17+p.z*.13+_Time.y*.6)*.035; o.world=p; o.position=TransformWorldToHClip(p); o.fog=ComputeFogFactor(o.position.z); return o; }
            half4 frag(V i):SV_Target
            {
                float t=_Time.y; float2 p=i.world.xz;
                float h=wave(p,t); float3 n=normalize(float3((h-wave(p+float2(.07,0),t))/.07,1,(h-wave(p+float2(0,.07),t))/.07));
                float3 v=normalize(_WorldSpaceCameraPos-i.world); float f=pow(1-saturate(dot(n,v)),3);
                float3 c=lerp(_BaseColor.rgb,float3(.25,.36,.41),f*.8);
                float spec=pow(saturate(dot(reflect(-normalize(float3(-.35,.65,.6)),n),v)),100);
                c+=spec*float3(.53,.69,.78);
                float shore=-26+.0035*(p.x+12)*(p.x+12)+2.2*sin(p.x*.065);
                float d=shore-p.y;
                float crest=sin(d*2.8-t*1.3+sin(p.x*.7)*.4);
                float foam=smoothstep(.70,.98,crest)*saturate(1-abs(d-1.5)/4);
                float breakup=saturate(sin(p.x*3.1+sin(p.y*2))*sin(p.y*4.8+p.x)+.45);
                c=lerp(c,float3(.60,.72,.72),foam*breakup*.75);
                return half4(MixFog(c,i.fog),1);
            }
            ENDHLSL
        }
    }
}
