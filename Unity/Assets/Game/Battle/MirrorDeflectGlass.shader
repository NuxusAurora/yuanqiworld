// MirrorDeflectGlass.shader —— 镜像偏转 镜面（URP 17 / Unity 6）
// 网页版 MIRROR_VS / MIRROR_FS 的逐行移植（three.js Reflector 自定义 shader），全部由 MirrorDeflect.cs 逐帧写入的参数驱动：
//   _Open / _Vert   镜面左右 / 上下张开比例（0–1），超出部分 discard（银线画出 → 分开 → 侧翻收窄 → 崩解）
//   _Freeze         冻结前沿进度（0–1）：从中心向外、带锯齿霜晶噪声的前沿，扫过处由"液态银"变为清晰镜面；前沿是白色细边
//   _Sweep          斜向高光带位置（左下 → 右上，"擦亮"）
//   _H1 / _H2       两次命中的涟漪：xy = 镜面本地命中点（米），z = 命中后经过时间（< 0 无效），w = 强度。
//                   顶点沿法线起伏 0.025 m × H，片元用数值梯度做反射扭曲和明暗环（亮脊 / 暗谷，只靠颜色）
//   _Crack / _CrackA / _CrackC   发丝状星形裂纹（11 条 + 两圈断续环 + 中心碎点 + 扇区反射错位）的长度、可见度、中心
//   _MirrorTime     时间（液态银晃动）
// 反射来源：_UsePlanar = 1 时采样 MirrorPlanarReflection 渲染的 _ReflectionTex（屏幕坐标，_ReflFlipX = 1 时 u' = 1 - u），
//   = 0 时回退到 URP 环境反射（最近的 Reflection Probe / 天空盒，GlossyEnvironmentReflection），同样带涟漪扭曲。
// 颜色常量按网页版写（网页版这些值在线性空间计算后再做色彩空间转换，所以这里是线性值，声明为 Vector，脚本用 SetVector 写入，不做 sRGB 转换）：
//   冷银青色调 _Tint (.84,.94,1)、偏移 _TintAdd (.012,.028,.036)、液态银 _Liquid (.5,.57,.63)、霜晶边 _FrostEdge (.96,1,1)、
//   高光带 _SweepColor 1.6（> 1，交给色调映射；没有 HDR 时就是纯白）、内倒角细边 _EdgeColor (.9,.97,1)、裂纹暗芯 / 白边。
// 普通透明混合（SrcAlpha / OneMinusSrcAlpha）、写深度（同网页 depthWrite = true）、背面剔除（只有镜面一侧可见，背面是金属背板）。
// 不发光、不加色、不依赖 Bloom。参数在 UnityPerMaterial 常量缓冲里，兼容 SRP Batcher。
Shader "Hark/MirrorDeflectGlass"
{
    Properties
    {
        [NoScaleOffset] _ReflectionTex ("反射贴图（脚本写入）", 2D) = "gray" {}
        _UsePlanar ("使用平面反射（脚本写入）", Float) = 0
        _ReflFlipX ("反射贴图左右翻转（脚本写入）", Float) = 1
        _Color ("反射颜色（网页 color）", Color) = (1, 1, 1, 1)
        _Tint ("冷银青色调", Vector) = (0.84, 0.94, 1, 1)
        _TintAdd ("色调偏移", Vector) = (0.012, 0.028, 0.036, 1)
        _Liquid ("液态银", Vector) = (0.5, 0.57, 0.63, 1)
        _FrostEdge ("霜晶前沿", Vector) = (0.96, 1, 1, 1)
        _RippleLight ("涟漪亮脊", Vector) = (0.95, 1, 1, 1)
        _SweepColor ("高光带（可 > 1）", Vector) = (1.6, 1.6, 1.6, 1)
        _EdgeColor ("内倒角细边", Vector) = (0.9, 0.97, 1, 1)
        _CrackDark ("裂纹暗芯", Vector) = (0.12, 0.16, 0.2, 1)
        _CrackLight ("裂纹白边（可 > 1）", Vector) = (1.25, 1.25, 1.25, 1)
        _Size ("镜面尺寸 (宽, 高)", Vector) = (1.3, 2.3, 0, 0)
        _Open ("左右张开", Float) = 1
        _Vert ("上下张开", Float) = 1
        _Freeze ("冻结进度", Float) = 1
        _Sweep ("高光带位置", Float) = -2
        _Alpha ("透明度", Float) = 1
        _MirrorTime ("时间", Float) = 0
        _H1 ("涟漪 1", Vector) = (0, 0, -1, 0)
        _H2 ("涟漪 2", Vector) = (0, 0, -1, 0)
        _Crack ("裂纹长度", Float) = 0
        _CrackA ("裂纹可见度", Float) = 0
        _CrackC ("裂纹中心", Vector) = (0, 0, 0, 0)
        _RippleAmp ("涟漪顶点起伏（米）", Float) = 0.025
        _Distort ("涟漪反射扭曲", Float) = 0.03
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent" "RenderType" = "Transparent" "IgnoreProjector" = "True" }
        Pass
        {
            Name "MirrorDeflectGlass"
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
            ZWrite On
            ZTest LEqual
            Cull Back

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_ReflectionTex); SAMPLER(sampler_ReflectionTex);
            CBUFFER_START(UnityPerMaterial)
                float4 _Color, _Tint, _TintAdd, _Liquid, _FrostEdge, _RippleLight, _SweepColor, _EdgeColor, _CrackDark, _CrackLight;
                float4 _Size, _H1, _H2, _CrackC;
                float _UsePlanar, _ReflFlipX, _Open, _Vert, _Freeze, _Sweep, _Alpha, _MirrorTime, _Crack, _CrackA, _RippleAmp, _Distort;
            CBUFFER_END

            #define PI2 6.2831853
            #define PI1 3.14159265

            // 网页 rip()：以命中点为圆心向外扩散的阻尼正弦波
            float Rip(float2 p, float4 h)
            {
                if (h.z < 0.0 || h.w <= 0.0) return 0.0;
                float d = distance(p, h.xy), R = 0.08 + h.z * 1.7, b = R - d;
                if (b < 0.0) return 0.0;
                return sin(b * 36.0) * exp(-b * 4.5) * exp(-h.z * 2.4) * h.w * smoothstep(0.0, 0.05, b) / (1.0 + d * 2.5);
            }
            float H(float2 p) { return Rip(p, _H1) + Rip(p, _H2); }
            // GLSL smoothstep(e0, e1, x) 在 e0 > e1 时的写法（网页版裂纹用到），HLSL 里显式实现
            float SS(float e0, float e1, float x) { float t = saturate((x - e0) / (e1 - e0)); return t * t * (3.0 - 2.0 * t); }
            float ModP(float x, float y) { return x - y * floor(x / y); }       // GLSL mod（负数也取正余数）
            float Hash1(float n) { return frac(sin(n * 91.345) * 47453.5453); }
            float Hash2(float2 p) { return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453); }
            float VNoise(float2 p)
            {
                float2 i = floor(p), f = frac(p); f = f * f * (3.0 - 2.0 * f);
                return lerp(lerp(Hash2(i), Hash2(i + float2(1, 0)), f.x), lerp(Hash2(i + float2(0, 1)), Hash2(i + float2(1, 1)), f.x), f.y);
            }

            struct Attributes { float4 positionOS : POSITION; };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float4 screenPos : TEXCOORD0;
                float2 local : TEXCOORD1;     // 网页 vL：镜面本地 xy（米）
                float3 positionWS : TEXCOORD2;
            };

            Varyings vert(Attributes v)
            {
                Varyings o;
                float3 p = v.positionOS.xyz;
                o.local = p.xy;
                p.z -= H(p.xy) * _RippleAmp;            // 网页 +z（镜面法线）= Unity 本地 -z
                o.positionWS = TransformObjectToWorld(p);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.screenPos = ComputeScreenPos(o.positionCS);
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                float2 vL = i.local;
                float2 hs = _Size.xy * 0.5;
                float xn = abs(vL.x) / hs.x, yn = abs(vL.y) / hs.y;
                if (xn > _Open || yn > _Vert) discard;
                // 涟漪梯度（数值求导）
                float e = 0.004, h0 = H(vL);
                float2 g = float2(H(vL + float2(e, 0.0)) - h0, H(vL + float2(0.0, e)) - h0) / e;
                // 冻结前沿：从中心向外，带锯齿霜晶
                float dc = length(vL * float2(1.25, 0.8));
                float nz = VNoise(vL * 9.0) * 0.2 + VNoise(vL * 27.0) * 0.08 + abs(sin(atan2(vL.y, vL.x) * 7.0)) * 0.06;
                float front = _Freeze * 1.75 - dc - nz;
                float frozen = smoothstep(0.0, 0.015, front);
                float2 wob = float2(sin(vL.y * 13.0 + _MirrorTime * 7.0), cos(vL.x * 11.0 - _MirrorTime * 6.0)) * 0.035 * (1.0 - frozen);
                // 裂纹：以 _CrackC 为中心的发丝状星形
                float2 q = vL - _CrackC.xy; float r = length(q), a = atan2(q.y, q.x);
                float N = 11.0, fi = (a + PI1) / PI2 * N, i0 = floor(fi);
                float cw = 0.0, cd = 0.0; float2 cOff = float2(0.0, 0.0);
                if (_Crack > 0.001)
                {
                    [unroll] for (int k = -1; k <= 1; k++)
                    {
                        float ii = ModP(i0 + (float)k + N, N);
                        float ai = (ii + 0.5 + (Hash1(ii) - 0.5) * 0.7) / N * PI2 - PI1 + (VNoise(float2(r * 16.0, ii * 3.1)) - 0.5) * 0.16;
                        float L = _Crack * (0.3 + 0.5 * Hash1(ii + 17.0));
                        float da = abs(ModP(a - ai + PI1, PI2) - PI1);
                        float dist = r * sin(min(da, 1.5));
                        float w = 0.008 * (1.0 - r / max(L, 1e-3)) + 0.0018;
                        float on = step(r, L) * step(da, 1.2);
                        cw = max(cw, SS(w, w * 0.3, dist) * on);
                        cd = max(cd, SS(w * 3.2, w, dist) * on);
                    }
                    // 两圈断续环形裂纹
                    float ring1 = SS(0.004, 0.001, abs(r - 0.07 * _Crack)) * step(0.35, Hash1(i0 + 3.0));
                    float ring2 = SS(0.004, 0.001, abs(r - 0.15 * _Crack)) * step(0.55, Hash1(i0 + 9.0));
                    cw = max(cw, max(ring1, ring2) * step(0.02, _Crack));
                    cw = max(cw, SS(0.028 * _Crack, 0.015 * _Crack, r));            // 中心碎点
                    float inside = step(r, _Crack * 0.5);
                    cOff = (float2(Hash1(i0 + 1.0), Hash1(i0 + 5.0)) - 0.5) * 0.022 * _CrackA * inside;   // 扇区错位 → 碎裂反射
                }
                float2 offs = g * _Distort + wob + cOff;
                float3 refl;
                if (_UsePlanar > 0.5)
                {
                    float2 suv = i.screenPos.xy / max(i.screenPos.w, 1e-5);
                    if (_ReflFlipX > 0.5) suv.x = 1.0 - suv.x;
                    refl = SAMPLE_TEXTURE2D(_ReflectionTex, sampler_ReflectionTex, suv + offs).rgb;
                }
                else
                {
                    // 回退：环境反射（Reflection Probe / 天空盒），法线按涟漪梯度和扭曲量倾斜
                    float3 nWS = normalize(mul((float3x3)GetObjectToWorldMatrix(), float3(0, 0, -1)));
                    float3 tX = normalize(mul((float3x3)GetObjectToWorldMatrix(), float3(1, 0, 0)));
                    float3 tY = normalize(mul((float3x3)GetObjectToWorldMatrix(), float3(0, 1, 0)));
                    nWS = normalize(nWS - (tX * offs.x + tY * offs.y) * 2.0);
                    float3 vWS = normalize(GetCameraPositionWS() - i.positionWS);
                    refl = GlossyEnvironmentReflection(reflect(-vWS, nWS), 0.0h, 1.0h);
                }
                float3 tint = _Tint.rgb;
                float3 col = refl * tint * _Color.rgb + _TintAdd.rgb;
                float3 liquid = lerp(_Liquid.rgb, refl * tint, 0.4) + 0.06 * sin(vL.y * 20.0 + _MirrorTime * 9.0 + vL.x * 8.0);
                col = lerp(liquid, col, frozen);
                // 霜晶前沿（白色细边）
                float fl = exp(-abs(front) / 0.014) * step(_Freeze, 0.999) * step(0.001, _Freeze);
                col = lerp(col, _FrostEdge.rgb, fl * 0.9);
                // 涟漪明暗（亮脊 / 暗谷，只靠颜色）
                float sh = dot(g, normalize(float2(-0.55, 0.85)));
                col = lerp(col, _RippleLight.rgb, clamp(sh * 0.22, 0.0, 0.5));
                col *= 1.0 + clamp(sh * 0.18, -0.35, 0.0);
                // 斜向高光扫过（注意：不能用 pow(负数, 2)，HLSL 会得到 NaN）
                float sw = (vL.x * 0.6 + vL.y) / hs.y;
                float s1 = (sw - _Sweep) * 6.0, s2 = (sw - _Sweep + 0.16) * 26.0;
                float band = exp(-s1 * s1) * 0.55 + exp(-s2 * s2) * 0.5;
                col = lerp(col, _SweepColor.rgb, saturate(band) * frozen);
                // 内倒角细边
                float edge = min(hs.x * _Open - abs(vL.x), hs.y * _Vert - abs(vL.y));
                col = lerp(col, _EdgeColor.rgb, exp(-edge / 0.01) * 0.55);
                // 裂纹：白边 + 暗芯
                col = lerp(col, _CrackDark.rgb, (cd - cw) * 0.55 * _CrackA);
                col = lerp(col, _CrackLight.rgb, cw * _CrackA);
                float alpha = lerp(0.62, 1.0, frozen) * _Alpha;
                return half4(col, saturate(alpha));
            }
            ENDHLSL
        }
    }
    FallBack Off
}
