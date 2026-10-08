// DarkTrapCurtain.shader —— 陷阱（暗版嵚）的暗色烟雾幕布（URP 17 / Unity 6）
// 由 DarkTrapWall.cs 用 Shader.Find("Hark/DarkTrapCurtain") 建材质并逐帧设置参数，不需要手动建材质。
// 网格：DarkTrapWall 生成的细分平面（本地 XY，中心在原点，宽 _Size.x、高 _Size.y，本地 +Z 朝向来袭方）。
// 一整面网格按上/下进度裁切成两块幕：上幕从上线向下长、下幕从下线向上长，在中缝（本地 y = 0）合拢。
//   向上流动的 fbm 烟雾纹 + 暗色主体、烟雾状参差的生长前沿（细紫边）、上下线边 / 两侧边 / 中缝细紫边、合缝闪光；
//   变体 A：命中点向内凹陷（0.38 m）+ 旋转扭曲 + 暗紫旋涡，随后向外鼓包；变体 B：橙白高热点 + 放射 / 蛛网裂纹 + 颤抖。
// 坐标说明：Unity 是左手系，C# 里墙面本地 +X 指向根节点 -Z；为了让噪声、旋涡转向、裂纹走向与网页版逐像素一致，
//   这里把本地 x 取反（L = (-x, y)），即回到网页版 three.js 的墙面本地坐标；_Hit 也按这个坐标传入。
// 普通透明混合（SrcAlpha / OneMinusSrcAlpha）、双面、不写深度、做深度测试；无 Bloom / 后处理依赖。
// 所有参数都在 UnityPerMaterial 常量缓冲里，兼容 SRP Batcher。
Shader "Hark/DarkTrapCurtain"
{
    Properties
    {
        _Dark ("暗色", Color) = (0.0235, 0.0118, 0.0353, 1)
        _Dark2 ("暗紫", Color) = (0.1647, 0.0706, 0.251, 1)
        _Rim ("描边紫", Color) = (0.604, 0.298, 1, 1)
        _Crack ("裂纹紫", Color) = (0.753, 0.486, 1, 1)
        _HotCol ("高热色", Color) = (1, 0.941, 0.784, 1)
        _TimeS ("Time", Float) = 0
        _Top ("上幕进度 0-1", Range(0, 1)) = 1
        _Bot ("下幕进度 0-1", Range(0, 1)) = 1
        _Draw ("线画出比例 0-1", Range(0, 1)) = 1
        _Seam ("中缝描边", Float) = 0.25
        _Flash ("合缝闪光", Float) = 0
        _Alpha ("整体透明度", Float) = 1
        _Swirl ("旋转扭曲（弧度）", Float) = 0
        _Vortex ("旋涡 0-1", Float) = 0
        _Dimple ("凹陷 0-1", Float) = 0
        _Bulge ("鼓包", Float) = 0
        _Tremble ("颤抖", Float) = 0
        _CrackR ("裂纹半径 m", Float) = 0
        _CrackHot ("裂纹亮度", Float) = 0
        _HitGlow ("命中高热", Float) = 0
        _Hit ("命中点（网页版墙面本地 xy）", Vector) = (0, -99, 0, 0)
        _Size ("墙尺寸 (宽, 高, -, -)", Vector) = (3, 2.57, 0, 0)
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent" "RenderType" = "Transparent" "IgnoreProjector" = "True" }
        Pass
        {
            Name "DarkCurtain"
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
            ZWrite Off
            ZTest LEqual
            Cull Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _Dark, _Dark2, _Rim, _Crack, _HotCol, _Hit, _Size;
                float _TimeS, _Top, _Bot, _Draw, _Seam, _Flash, _Alpha, _Swirl, _Vortex, _Dimple, _Bulge, _Tremble, _CrackR, _CrackHot, _HitGlow;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 l : TEXCOORD0;      // 墙面本地坐标（米，网页版朝向）
                float disp : TEXCOORD1;    // 顶点沿法线的位移
            };

            float hash(float2 p) { return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453); }
            float2 hash2(float2 p) { return frac(sin(float2(dot(p, float2(127.1, 311.7)), dot(p, float2(269.5, 183.3)))) * 43758.5453); }
            float vnoise(float2 p)
            {
                float2 i = floor(p), f = frac(p); f = f * f * (3.0 - 2.0 * f);
                return lerp(lerp(hash(i), hash(i + float2(1, 0)), f.x), lerp(hash(i + float2(0, 1)), hash(i + float2(1, 1)), f.x), f.y);
            }
            float fbm(float2 p)
            {
                float a = 0.5, s = 0.0;
                [unroll] for (int i = 0; i < 4; i++) { s += a * vnoise(p); p = p * 2.03 + float2(1.7, 9.2); a *= 0.5; }
                return s;
            }
            float voro(float2 p)
            {
                float2 i = floor(p), f = frac(p); float d1 = 8.0, d2 = 8.0;
                [unroll] for (int y = -1; y <= 1; y++)
                [unroll] for (int x = -1; x <= 1; x++)
                {
                    float2 o = float2(x, y); float2 r = o + hash2(i + o) - f; float d = dot(r, r);
                    if (d < d1) { d2 = d1; d1 = d; } else if (d < d2) d2 = d;
                }
                return sqrt(d2) - sqrt(d1);
            }
            // GLSL smoothstep 等价（允许 e0 > e1 反向使用，并避免 e0 == e1 时除零）
            float sstep(float e0, float e1, float x)
            {
                float d = e1 - e0; d = abs(d) < 1e-5 ? (d < 0 ? -1e-5 : 1e-5) : d;
                float t = saturate((x - e0) / d);
                return t * t * (3.0 - 2.0 * t);
            }

            Varyings vert(Attributes v)
            {
                Varyings o;
                float3 p = v.positionOS.xyz;
                float2 L = float2(-p.x, p.y);
                float2 q = L - _Hit.xy; float d2 = dot(q, q);
                float disp = -_Dimple * 0.38 * exp(-d2 / 0.22) + _Bulge * 0.32 * exp(-d2 / 0.07);
                disp += sin(L.y * 3.0 + _TimeS * 1.7) * sin(L.x * 2.3 - _TimeS * 1.1) * 0.022;
                disp += _Tremble * sin(_TimeS * 95.0 + L.x * 13.0 + L.y * 7.0) * 0.018;
                p.z += disp;
                o.positionCS = TransformObjectToHClip(p);
                o.l = L;
                o.disp = disp;
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                float2 vL = i.l;
                float hy = vL.y / _Size.y + 0.5;                    // 0 = 下线, 1 = 上线
                float xn = abs(vL.x) / (_Size.x * 0.5);             // 0 = 中, 1 = 两端
                if (xn > _Draw) discard;                            // 横向：跟随线画出的长度
                float topEdge = 1.0 - _Top * 0.5, botEdge = _Bot * 0.5;
                bool inTop = hy >= topEdge;
                bool inBot = hy <= botEdge;
                if (!inTop && !inBot) discard;                      // 纵向：只保留已长出的两块幕
                float dEdge = (inTop ? hy - topEdge : botEdge - hy) * _Size.y;
                float prog = inTop ? _Top : _Bot;
                float growing = step(prog, 0.999);
                float rag = vnoise(float2(vL.x * 7.0 + (inTop ? 0.0 : 11.0), _TimeS * 1.6)) * 0.16 * growing;
                if (dEdge < rag) discard;                           // 烟雾状参差前沿

                // 旋涡扭曲坐标
                float2 q = vL - _Hit.xy; float dq = length(q);
                float ang = _Swirl * exp(-dq * 2.4); float ca = cos(ang), sa = sin(ang);
                float2 uv = _Hit.xy + float2(ca * q.x + sa * q.y, -sa * q.x + ca * q.y);   // = GLSL mat2(ca,-sa,sa,ca) * q
                float2 flow = float2(uv.x * 1.8, uv.y * 1.3 - _TimeS * 0.5);
                float n = fbm(flow * 1.6), n2 = fbm(flow * 3.7 + float2(_TimeS * 0.25, 0.0));
                float body = 0.5 + 0.38 * n - 0.22 * n2;
                body *= 0.82 + 0.28 * abs(hy - 0.5) * 2.0;
                float3 col = lerp(_Dark.rgb, _Dark2.rgb, sstep(0.25, 0.75, n * n2 * 1.9));
                float vein = pow(max(0.0, 1.0 - abs(n2 * 2.0 - 1.0)), 22.0) * 0.1;
                float lead = exp(-(dEdge - rag) / 0.03) * growing * 1.2;
                float lineRim = exp(-min(hy, 1.0 - hy) * _Size.y / 0.05) * 0.55;
                float sideRim = exp(-(_Draw - xn) * _Size.x * 0.5 / 0.03) * 0.6;
                float sy = (hy - 0.5) * _Size.y / 0.035;
                float seam = exp(-sy * sy) * _Seam;
                float rimAmt = saturate(lead + lineRim + sideRim + seam + vein + _Flash * 0.35);
                col *= clamp(1.0 + i.disp * 1.8, 0.25, 1.4);        // 凹陷处更暗，鼓包处稍亮
                col = lerp(col, _Rim.rgb, rimAmt);
                float a = max(body, rimAmt);

                // 暗紫旋涡
                if (_Vortex > 0.001)
                {
                    float arms = 0.5 + 0.5 * sin(atan2(q.y, q.x) * 3.0 - dq * 26.0 + _TimeS * 13.0);
                    float vm = exp(-dq / (0.2 * _Vortex + 0.001));
                    col = lerp(col, float3(0, 0, 0), vm * 0.6 * _Vortex);
                    col = lerp(col, _Rim.rgb, sstep(0.6, 0.95, arms) * vm * _Vortex * sstep(0.05, 0.12, dq));
                    col = lerp(col, float3(0, 0, 0), sstep(0.13 * _Vortex, 0.04, dq));
                    a = max(a, vm * _Vortex);
                }
                // 命中点橙白高热
                col = lerp(col, _HotCol.rgb, saturate(exp(-dq / 0.12) * _HitGlow));
                // 裂纹：放射裂纹 + 蛛网（Voronoi 边）
                if (_CrackR > 0.001)
                {
                    float within = sstep(_CrackR, _CrackR - 0.25, dq);
                    float an = atan2(q.y, q.x); float rays = 11.0; float k = an / 6.2832 * rays;
                    float wob = (vnoise(float2(dq * 3.5, floor(k + 0.5) * 7.3)) - 0.5) * 0.5;
                    float ad = abs(frac(k + 0.5 + wob * 0.35) - 0.5) / rays * 6.2832 * dq;
                    float wid = 0.012 + 0.01 * _CrackHot;
                    float radial = sstep(wid, 0.0, ad) * step(0.03, dq);
                    float cell = voro(vL * 2.4 + float2(3.1, 1.7));
                    float web = sstep(wid * 2.2, 0.0, cell) * sstep(0.12, 0.45, dq);
                    float crack = max(radial, web * 0.9) * within;
                    float star = exp(-dq / 0.1) * step(0.001, _CrackR);
                    col = lerp(col, _Crack.rgb, saturate(crack + star * 0.8));
                    col = lerp(col, float3(1, 1, 1), crack * sstep(wid * 0.5, 0.0, min(ad, cell * 0.5)) * 0.3 * (0.3 + _CrackHot));
                    a = max(a, saturate(crack + star));
                }
                return half4(col, saturate(a) * _Alpha);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
