Shader "YuanQi/Beach/MoonSky"
{
    Properties { _Tint("Tint",Color)=(.10,.16,.22,1) }
    SubShader { Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" } Cull Off ZWrite Off
        Pass { HLSLPROGRAM
        #pragma vertex vert
        #pragma fragment frag
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        struct A{ float4 vertex:POSITION; }; struct V{ float4 position:SV_POSITION;float3 dir:TEXCOORD0;};
        CBUFFER_START(UnityPerMaterial) float4 _Tint; CBUFFER_END
        V vert(A i){V o;o.position=TransformObjectToHClip(i.vertex.xyz);o.dir=i.vertex.xyz;return o;}
        float hash(float3 p){return frac(sin(dot(p,float3(17.1,91.7,53.9)))*43758.54);}
        float noise(float3 p){float3 a=floor(p),f=frac(p);f=f*f*(3-2*f);return lerp(lerp(lerp(hash(a),hash(a+float3(1,0,0)),f.x),lerp(hash(a+float3(0,1,0)),hash(a+float3(1,1,0)),f.x),f.y),lerp(lerp(hash(a+float3(0,0,1)),hash(a+float3(1,0,1)),f.x),lerp(hash(a+float3(0,1,1)),hash(a+float3(1,1,1)),f.x),f.y),f.z);}
        half4 frag(V i):SV_Target{
            float3 d=normalize(i.dir);float y=saturate(d.y);
            float3 c=lerp(float3(.16,.235,.27),float3(.017,.038,.075),pow(y,.45));
            float m=dot(d,normalize(float3(.75,.42,.56)));
            c+=float3(.55,.65,.70)*pow(saturate(m),55)*.19;
            float disc=smoothstep(.99967,.99976,m);c=lerp(c,float3(.77,.85,.86)*(.78+.22*noise(d*350)),disc);
            float star=step(.9986,hash(floor(d*650)))*smoothstep(.08,.6,y);c+=star*.35;
            float cloud=noise(d*8)+.5*noise(d*21)+.25*noise(d*53);
            c=lerp(c,float3(.13,.19,.24),smoothstep(.8,1.25,cloud)*.67);return half4(c,1);
        } ENDHLSL }
    }
}
