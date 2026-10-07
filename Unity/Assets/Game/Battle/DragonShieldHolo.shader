// DragonShieldHolo.shader —— 全息龙盾（URP 17 / Unity 6）
// Resources/YuanQi/Battle/VFX/DragonShield/Holo.mat 保留实际 Shader 引用。
// DragonShield 拥有盾面材质及展开、扫描、受击与消散时间线。
// 加色混合、双面、不写深度；无 Bloom 依赖。
Shader "Hark/DragonShieldHolo"
{
    Properties
    {
        _ColA ("主色", Color) = (0.184, 0.878, 0.784, 1)
        _ColB ("高亮色", Color) = (0.847, 1.0, 0.965, 1)
        _TimeS ("Time", Float) = 0
        _Reveal ("Reveal 展开 0-1", Range(0, 1)) = 1
        _Fade ("Fade 消散 0-1.05", Range(0, 1.05)) = 0
        _Alpha ("Alpha", Float) = 1
        _HitT ("Hit Time (<0 无)", Float) = -1
        _HitPos ("Hit Pos (物体空间)", Vector) = (0, -99, 0, 0)
        _Wobble ("Wobble", Float) = 1
        _Pulse ("Pulse 0-1", Float) = 0
        _Aspect ("Aspect", Float) = 1.5
        _Origin ("展开原点 UV", Vector) = (0.5, 0, 0, 0)
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent+10" "RenderType" = "Transparent" "IgnoreProjector" = "True" }
        Pass
        {
            Name "Holo"
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha One
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _ColA, _ColB, _HitPos, _Origin;
                float _TimeS, _Reveal, _Fade, _Alpha, _HitT, _Wobble, _Pulse, _Aspect;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float2 uv : TEXCOORD0; };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 posOS : TEXCOORD1;
                float3 nWS : TEXCOORD2;
                float3 vWS : TEXCOORD3;
            };

            float hash21(float2 p) { return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453); }
            float sq(float x) { return x * x; }

            Varyings vert(Attributes v)
            {
                Varyings o;
                float3 p = v.positionOS.xyz; float3 n = normalize(v.normalOS);
                // 受击涟漪：顶点沿法线起伏
                float d = distance(p, _HitPos.xyz);
                float on = step(0.0, _HitT); float ht = max(_HitT, 0.0);
                p += n * sin(d * 14.0 - ht * 24.0) * exp(-ht * 3.0) * exp(-d * 1.4) * on * _Wobble * 0.06;
                o.posOS = p;
                float3 wp = TransformObjectToWorld(p);
                o.nWS = TransformObjectToWorldNormal(n);
                o.vWS = GetWorldSpaceViewDir(wp);
                o.positionCS = TransformWorldToHClip(wp);
                o.uv = v.uv;
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                float2 uv = i.uv;
                // 展开：从底部中心向外扩散
                float2 q = (uv - _Origin.xy) * float2(_Aspect, 1.0);
                float rd = length(q), rMax = _Reveal * (_Aspect * 0.55 + 1.15);
                clip(rMax - rd);
                float front = (1.0 - smoothstep(0.0, 0.06, rMax - rd)) * step(_Reveal, 0.999);

                // 龙鳞：鱼鳞排布，上排压住下排，只露出下缘弧
                float2 g = uv * float2(_Aspect * 6.5, 6.5);
                float rad = 0.64, bestR = -1e9, bestD = 0.0; float2 bestId = float2(0, 0);
                float r0 = floor(g.y);
                [unroll] for (int dy = -1; dy <= 2; dy++)
                {
                    float r = r0 + dy; float off = (r - 2.0 * floor(r * 0.5)) * 0.5;
                    [unroll] for (int dx = -1; dx <= 1; dx++)
                    {
                        float c = floor(g.x - off) + dx; float2 ctr = float2(c + off + 0.5, r);
                        float dd = length(g - ctr);
                        if (dd < rad && r > bestR) { bestR = r; bestId = float2(c, r); bestD = dd; }
                    }
                }
                float line_ = 1.0 - smoothstep(0.0, 0.07, rad - bestD);
                float shade = bestD / rad;
                float h = hash21(bestId);

                // 消散：按鳞片随机熄灭
                clip(h - _Fade);
                float dEdge = (1.0 - smoothstep(0.0, 0.1, h - _Fade)) * step(0.001, _Fade);

                // 菲涅尔、边框、扫描
                float fr = sq(1.0 - abs(dot(normalize(i.nWS), normalize(i.vWS))));
                float bd = min(min(uv.x, 1.0 - uv.x) * _Aspect, min(uv.y, 1.0 - uv.y));
                float border = 1.0 - smoothstep(0.0, 0.022, bd);
                float border2 = exp(-sq((bd - 0.055) / 0.007));
                float scan = 0.5 + 0.5 * sin(i.posOS.y * 90.0 - _TimeS * 5.0);
                float sp = frac(_TimeS * 0.45) * 1.5 - 0.25; float sweep = exp(-sq((uv.y - sp) / 0.05));
                float pulse = exp(-sq((rd - _Pulse * 2.0) * 5.0)) * step(0.001, _Pulse) * (1.0 - _Pulse);

                // 受击
                float on = step(0.0, _HitT), ht = max(_HitT, 0.0), hd = distance(i.posOS, _HitPos.xyz);
                float ring = exp(-sq((hd - ht * 3.2) * 5.0)) * exp(-ht * 1.8) * on;
                float glow = exp(-hd * 2.5) * exp(-ht * 3.0) * on;
                float flick = 0.9 + 0.1 * sin(_TimeS * 41.0 + h * 30.0);

                float a = 0.05 + line_ * 0.42 + shade * shade * 0.08 + fr * 0.32 + border * 0.9 + border2 * 0.45
                        + sweep * (0.08 + line_ * 0.35) + scan * 0.04 + front + pulse * (0.3 + line_ * 0.6)
                        + ring * (0.5 + line_ * 0.8) + glow * (0.5 + line_) + dEdge * 0.9;
                a *= flick * _Alpha;
                float hot = saturate(line_ * 0.5 + border + front + ring + glow + dEdge + pulse * 0.6);
                return half4(lerp(_ColA.rgb, _ColB.rgb, hot), saturate(a));
            }
            ENDHLSL
        }
    }
    FallBack Off
}
