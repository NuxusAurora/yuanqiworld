Shader "Hark/QingCurtain"
{
    Properties
    {
        _ColA ("主色（淡金）", Color) = (1, 0.824, 0.478, 1)
        _ColB ("高亮色（白金）", Color) = (1, 0.965, 0.863, 1)
        _TimeS ("Time", Float) = 0
        _Top ("上幕进度 0-1", Range(0, 1)) = 1
        _Bot ("下幕进度 0-1", Range(0, 1)) = 1
        _Draw ("光线画出比例 0-1", Range(0, 1)) = 1
        _Seam ("合缝亮度", Float) = 0.12
        _Flash ("整面闪光", Float) = 0
        _Alpha ("整体透明度", Float) = 1
        _Intensity ("整体亮度", Float) = 1
        _Size ("墙尺寸 (宽, 高, -, -)", Vector) = (3, 2.57, 0, 0)
        _Hit0 ("受击0 (x, y, 开始时间, 强度)", Vector) = (0, 0, 0, 0)
        _Hit1 ("受击1", Vector) = (0, 0, 0, 0)
        _Hit2 ("受击2", Vector) = (0, 0, 0, 0)
        _Hit3 ("受击3", Vector) = (0, 0, 0, 0)
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent" "RenderType" = "Transparent" "IgnoreProjector" = "True" }
        Pass
        {
            Name "Curtain"
            Tags { "LightMode" = "UniversalForward" }
            Blend One One, Zero One
            ZWrite Off
            ZTest LEqual
            Cull Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _ColA, _ColB, _Size;
                float4 _Hit0, _Hit1, _Hit2, _Hit3;
                float _TimeS, _Top, _Bot, _Draw, _Seam, _Flash, _Alpha, _Intensity;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 l : TEXCOORD0;      // 墙面本地坐标（米）
                float fog : TEXCOORD1;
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
                float3 p = v.positionOS.xyz;
                float4 hits[4] = { _Hit0, _Hit1, _Hit2, _Hit3 };
                // 受击：从击中点扩散的波纹，墙面沿法线起伏
                [unroll] for (int i = 0; i < 4; i++)
                {
                    float4 h = hits[i]; float ht = _TimeS - h.z;
                    if (h.w > 0.0 && ht >= 0.0 && ht < 3.0)
                    {
                        float d = distance(v.positionOS.xy, h.xy);
                        p.z += sin(d * 13.0 - ht * 20.0) * exp(-ht * 2.6) * exp(-d * 1.3) * h.w * 0.07;
                    }
                }
                // 常驻的轻微呼吸起伏
                p.z += sin(p.y * 3.0 + _TimeS * 2.0) * sin(p.x * 2.1 - _TimeS * 1.3) * 0.012;

                o.positionCS = TransformObjectToHClip(p);
                o.l = v.positionOS.xy;
                o.fog = ComputeFogFactor(o.positionCS.z);
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                float2 L = i.l;
                float hy = L.y / _Size.y + 0.5;                    // 0 = 下线, 1 = 上线
                float xn = abs(L.x) / (_Size.x * 0.5);             // 0 = 中, 1 = 两端
                clip(_Draw - xn);                                  // 横向：跟随光线画出的长度
                float topEdge = 1.0 - _Top * 0.5, botEdge = _Bot * 0.5;
                bool inTop = hy >= topEdge;
                bool inBot = hy <= botEdge;
                clip((inTop || inBot) ? 1.0 : -1.0);               // 纵向：只保留已经长出来的两块幕
                float dir = inTop ? -1.0 : 1.0;                    // 流向：从各自的线流向中缝
                float dEdge = (inTop ? hy - topEdge : botEdge - hy) * _Size.y;   // 距前沿（米）
                float prog = inTop ? _Top : _Bot;
                float growing = step(prog, 0.999);

                // 竖向流光纹
                float n1 = vnoise(float2(L.x * 9.0, L.y * 1.4 + dir * _TimeS * 1.8));
                float n2 = vnoise(float2(L.x * 19.0, L.y * 3.0 + dir * _TimeS * 3.2));
                float streak = pow(saturate(0.5 + 0.5 * sin(L.x * 52.0 + n1 * 2.2)), 10.0) * (0.25 + 0.75 * n2) + pow(n2, 4.0) * 0.5;
                float body = 0.045 + 0.07 * n1 + streak * 0.2;

                // 前沿 / 边框
                float lead = exp(-dEdge / 0.05) * growing * 1.4 + exp(-dEdge / 0.25) * growing * 0.35;
                float sideRim = exp(-(_Draw - xn) * _Size.x * 0.5 / 0.035) * 0.9;
                float lineRim = exp(-min(hy, 1.0 - hy) * _Size.y / 0.06) * 0.8;
                float seam = exp(-sq((hy - 0.5) * _Size.y / 0.05)) * _Seam * 2.5 + exp(-abs(hy - 0.5) * _Size.y / 0.5) * _Seam * 0.5;
                body *= 0.75 + 0.5 * abs(hy - 0.5) * 2.0;          // 靠近中缝稍淡，靠近线稍浓

                // 受击涟漪：两道扩散光环 + 击中点亮斑
                float4 hits[4] = { _Hit0, _Hit1, _Hit2, _Hit3 };
                float hitSum = 0.0;
                [unroll] for (int k = 0; k < 4; k++)
                {
                    float4 h = hits[k]; float ht = _TimeS - h.z;
                    if (h.w > 0.0 && ht >= 0.0 && ht < 3.0)
                    {
                        float d = distance(L, h.xy);
                        float ring  = exp(-sq((d - ht * 2.8) * 9.0)) * exp(-ht * 2.4) * h.w * 0.8;
                        float ring2 = exp(-sq((d - ht * 1.6) * 9.0)) * exp(-ht * 3.0) * h.w * 0.6;
                        float glow  = exp(-d * 9.0) * exp(-ht * 7.0) * h.w * 1.1;
                        hitSum += ring + ring2 + glow;
                    }
                }

                float a = body + lead + sideRim + lineRim + seam + hitSum + _Flash * (0.18 + streak * 0.5);
                a *= _Alpha * _Intensity;
                float hot = saturate(lead + sideRim * 0.7 + lineRim * 0.6 + seam + hitSum + _Flash + streak * 0.3);
                float3 col = lerp(_ColA.rgb, _ColB.rgb, hot) * a;
                col = MixFogColor(col, half3(0, 0, 0), i.fog);     // 加色物体：雾里按浓度变暗
                return half4(col, 1.0);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
