// DuangShieldHolo.shader —— Duang 方形全息护盾（URP 17 / Unity 6）
// 由 Resources/YuanQi/Battle/VFX/Duang/Holo.mat 保留构建引用，DuangShield 按战斗接触逐帧设置参数。
// 网格是 9×9 块方格，每块的顶点带：uv0 = 方格内角点(-1..1)，uv1 = (方格中心 x, y, 层号 0..4)。
// 逐层展开：每一圈方格从内一圈的位置滑出并由侧立翻成平面；收起时由外圈到中心。
// 加色混合、双面、不写深度；无 Bloom 依赖。
Shader "Hark/DuangShieldHolo"
{
    Properties
    {
        _ColA ("主色", Color) = (0.208, 0.722, 1.0, 1)
        _ColB ("高亮色", Color) = (0.875, 0.965, 1.0, 1)
        _ColBolt ("雷电色", Color) = (0.851, 0.784, 1.0, 1)
        _TimeS ("Time", Float) = 0
        _Layer ("展开层数 0-5.4", Float) = 5.4
        _Fold ("收起层数 0-5.2", Float) = 0
        _Tile ("方格边长", Float) = 0.2889
        _Half ("半边长", Float) = 1.3
        _Alpha ("Alpha", Float) = 1
        _Bolt ("雷击 (x, y, 开始时间, -)", Vector) = (0, 0, -1, 0)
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

            #define MAXH 12
            CBUFFER_START(UnityPerMaterial)
                float4 _ColA, _ColB, _ColBolt, _Bolt;
                float _TimeS, _Layer, _Fold, _Tile, _Half, _Alpha;
            CBUFFER_END
            float4 _Hits[MAXH];   // 子弹/雷击受击：(x, y, 开始时间, 强度)，开始时间 <= 0 表示空

            struct Attributes { float4 positionOS : POSITION; float2 q : TEXCOORD0; float3 c : TEXCOORD1; };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 q : TEXCOORD0;
                float2 p : TEXCOORD1;
                float o : TEXCOORD2;
                float flash : TEXCOORD3;
            };

            float hash21(float2 p) { return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453); }
            float vnoise(float2 p)
            {
                float2 i = floor(p), f = frac(p); f = f * f * (3.0 - 2.0 * f);
                return lerp(lerp(hash21(i), hash21(i + float2(1, 0)), f.x), lerp(hash21(i + float2(0, 1)), hash21(i + float2(1, 1)), f.x), f.y);
            }
            float sq(float x) { return x * x; }

            Varyings vert(Attributes v)
            {
                Varyings o;
                float ring = v.c.z;
                float op = saturate(_Layer - ring) * (1.0 - saturate(_Fold - (4.0 - ring)));
                float eo = 1.0 - pow(1.0 - op, 3.0);
                float2 c = v.c.xy;
                float2 cin = ring > 0.0 ? c * (ring - 1.0) / max(ring, 1.0) : c;    // 从内一圈的位置滑出
                float2 cc = lerp(cin, c, eo);
                float2 d = length(c) > 1e-3 ? normalize(c) : float2(0, 1);
                float2 off = v.q * _Tile * 0.47 * lerp(0.25, 1.0, eo);
                float along = dot(off, d); float2 perp = off - d * along;
                float ang = (1.0 - eo) * 1.5708;                                     // 由侧立翻成平面
                float3 p = float3(cc + perp + d * along * cos(ang), along * sin(ang));
                // 子弹受击：盾面沿法线起伏
                [unroll] for (int i = 0; i < MAXH; i++)
                {
                    float4 h = _Hits[i]; float ht = _TimeS - h.z;
                    if (h.z > 0.0 && ht > 0.0 && ht < 1.2)
                    {
                        float dd = distance(p.xy, h.xy);
                        p.z -= sin(dd * 16.0 - ht * 28.0) * exp(-ht * 4.0) * exp(-dd * 2.5) * 0.05 * h.w;
                    }
                }
                // 雷击：盾身高频震颤
                float bt = _TimeS - _Bolt.z;
                if (_Bolt.z > 0.0 && bt > 0.0) p.z += sin(_TimeS * 95.0 + c.x * 23.0 + c.y * 17.0) * 0.022 * exp(-bt * 2.2);

                o.positionCS = TransformObjectToHClip(p);
                o.q = v.q; o.p = p.xy; o.o = op;
                float since = _Layer - ring - 1.0;
                o.flash = step(0.0, since) * (1.0 - saturate(since * 2.2));
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                clip(i.o - 0.002);
                float2 q = abs(i.q); float e = max(q.x, q.y);
                float frame = smoothstep(0.80, 0.92, e);
                float inner = exp(-sq((e - 0.58) / 0.035)) * 0.5;
                float corner = step(0.68, q.x) * step(0.68, q.y);
                float cross_ = (1.0 - smoothstep(0.0, 0.05, min(q.x, q.y))) * step(e, 0.3) * 0.35;   // 中心十字准星
                float2 g = abs(i.p) / _Half; float gb = max(g.x, g.y);
                float outer = smoothstep(0.955, 0.99, gb);
                float sweep = exp(-sq((i.p.y / _Half - (frac(_TimeS * 0.45) * 2.6 - 1.3)) / 0.07));
                float tileId = hash21(floor((i.p + _Half) / (2.0 * _Half / 9.0)));
                float flick = 0.88 + 0.12 * sin(_TimeS * 37.0 + tileId * 40.0);

                float hit = 0.0;
                [unroll] for (int k = 0; k < MAXH; k++)
                {
                    float4 h = _Hits[k]; float ht = _TimeS - h.z;
                    if (h.z > 0.0 && ht > 0.0 && ht < 1.5)
                    {
                        float dd = distance(i.p, h.xy);
                        hit += (exp(-sq((dd - ht * 2.4) * 7.0)) * exp(-ht * 3.0) * (0.4 + frame) + exp(-dd * 9.0) * exp(-ht * 6.0) * 1.6) * h.w;
                    }
                }
                // 雷击：电流沿格子边缘蔓延
                float bolt = 0.0, bt = _TimeS - _Bolt.z;
                if (_Bolt.z > 0.0 && bt > 0.0)
                {
                    float dd = distance(i.p, _Bolt.xy);
                    float reach = smoothstep(bt * 6.0 + 0.05, bt * 6.0 - 0.35, dd) * exp(-bt * 1.6);
                    float arcs = step(0.62, vnoise(i.p * 7.0 + float2(_TimeS * 23.0, -_TimeS * 31.0))) * frame;
                    bolt = reach * (arcs * 2.2 + frame * 0.5 + 0.15) + exp(-dd * 4.0) * exp(-bt * 3.5) * 1.5;
                }
                float a = 0.045 + frame * 0.5 + inner + corner * 0.35 + cross_ + outer * 0.9 + sweep * (0.06 + frame * 0.3)
                        + i.flash * (0.5 + frame) + hit + bolt;
                a *= flick * _Alpha * smoothstep(0.0, 0.35, i.o);
                float hot = saturate(frame * 0.35 + outer + i.flash + hit * 0.8 + corner * 0.3);
                float3 col = lerp(_ColA.rgb, _ColB.rgb, hot);
                col = lerp(col, _ColBolt.rgb, saturate(bolt));
                return half4(col, saturate(a));
            }
            ENDHLSL
        }
    }
    FallBack Off
}
