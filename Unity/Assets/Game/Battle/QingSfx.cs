using System.Collections.Generic;
using UnityEngine;

namespace YuanQi3D.Battle
{
public sealed class QingSfx : System.IDisposable
{
    public const int SR = 44100;
    public const float SLOW_RATE = .35f;
    readonly Dictionary<string, AudioClip> cache = new Dictionary<string, AudioClip>();

    public AudioClip Get(string name, bool slow = false)
    {
        string key = name + (slow ? "_slow" : "");
        if (cache.TryGetValue(key, out var c) && c) return c;
        c = Build(name, slow ? SLOW_RATE : 1f); c.name = "QingSfx_" + key; cache[key] = c; return c;
    }

    /// <summary>预先合成全部音效（可在加载时调用，避免第一次释放时卡顿）。</summary>
    public void Warmup(bool slow = false)
    {
        foreach (var n in Names) Get(n, slow);
    }
    public static IReadOnlyList<string> Names { get; } = System.Array.AsReadOnly(new[] { "lineDraw", "grow", "seam", "gunshot", "ricochet", "clink", "darkCharge", "darkLaunch", "darkReflect", "darkPop", "close" });

    public void Dispose()
    { foreach(var clip in cache.Values) if(clip) Object.Destroy(clip); cache.Clear(); }

    // ------------------------------------------------------------------
    class Buf
    {
        public float[] d; public System.Random rng = new System.Random(4321);
        public Buf(float seconds) { d = new float[Mathf.CeilToInt(seconds * SR) + 1]; }
        public float R(float a, float b) => a + (float)rng.NextDouble() * (b - a);
    }
    enum W { Sine, Saw, Square, Tri }
    enum F { Low, High, Band }

    // 包络（同 WebAudio 版 env）：0 → peak 线性上升 a 秒，再指数衰减 dur 秒（到 0.0001）
    static float Env(float x, float a, float peak, float dur)
    {
        if (x < 0) return 0;
        if (x < a) return peak * x / Mathf.Max(a, 1e-5f);
        float k = (x - a) / dur; if (k >= 1) return 0;
        return peak * Mathf.Pow(.0001f / peak, k);
    }
    // exponentialRampToValueAtTime 的等效：dur 秒内由 f0 指数过渡到 f1
    static float Sweep(float x, float f0, float f1, float dur) => f0 == f1 ? f0 : f0 * Mathf.Pow(f1 / f0, Mathf.Clamp01(x / dur));
    static float Wave(W w, float ph)
    {
        ph -= Mathf.Floor(ph);
        switch (w)
        {
            case W.Sine: return Mathf.Sin(ph * Mathf.PI * 2);
            case W.Saw: return ph * 2 - 1;
            case W.Square: return ph < .5f ? 1 : -1;
            default: return ph < .5f ? ph * 4 - 1 : 3 - ph * 4;
        }
    }
    // osc(type, f0, f1, t, dur, peak, a)
    static void Osc(Buf b, W w, float f0, float f1, float t, float dur, float peak, float a = .01f)
    {
        int s0 = Mathf.Max(0, (int)(t * SR)), s1 = Mathf.Min(b.d.Length, (int)((t + a + dur + .05f) * SR));
        double ph = 0;
        for (int s = s0; s < s1; s++)
        {
            float x = s / (float)SR - t;
            ph += Sweep(x, f0, f1, dur) / SR;
            b.d[s] += Wave(w, (float)ph) * Env(x, a, peak, dur);
        }
    }
    // shimmer(f, t, dur, peak, a)：正弦 + 9–14 Hz 颤音（深度 1.2%）
    static void Shimmer(Buf b, float f, float t, float dur, float peak, float a)
    {
        int s0 = Mathf.Max(0, (int)(t * SR)), s1 = Mathf.Min(b.d.Length, (int)((t + a + dur + .05f) * SR));
        float lf = b.R(9, 14), depth = f * .012f;
        double ph = 0;
        for (int s = s0; s < s1; s++)
        {
            float x = s / (float)SR - t;
            ph += (f + Mathf.Sin(x * lf * Mathf.PI * 2) * depth) / SR;
            b.d[s] += Mathf.Sin((float)ph * Mathf.PI * 2) * Env(x, a, peak, dur);
        }
    }
    // noise(t, dur, peak, type, f0, f1, q, a)：RBJ 双二阶滤波白噪声，截止频率指数扫频
    static void Noise(Buf b, float t, float dur, float peak, F type, float f0, float f1, float q = 1, float a = .005f)
    {
        int s0 = Mathf.Max(0, (int)(t * SR)), s1 = Mathf.Min(b.d.Length, (int)((t + a + dur + .05f) * SR));
        float x1 = 0, x2 = 0, y1 = 0, y2 = 0, b0 = 0, b1 = 0, b2 = 0, a1 = 0, a2 = 0;
        for (int s = s0; s < s1; s++)
        {
            float x = s / (float)SR - t;
            if (((s - s0) & 15) == 0)
            {
                float f = Mathf.Min(Sweep(x, f0, f1, dur), SR * .45f), w0 = 2 * Mathf.PI * f / SR, cs = Mathf.Cos(w0), al = Mathf.Sin(w0) / (2 * q), A0 = 1 + al;
                switch (type)
                {
                    case F.Low: b0 = (1 - cs) / 2; b1 = 1 - cs; b2 = b0; break;
                    case F.High: b0 = (1 + cs) / 2; b1 = -(1 + cs); b2 = b0; break;
                    default: b0 = al; b1 = 0; b2 = -al; break;
                }
                b0 /= A0; b1 /= A0; b2 /= A0; a1 = -2 * cs / A0; a2 = (1 - al) / A0;
            }
            float xin = (float)b.rng.NextDouble() * 2 - 1;
            float y = b0 * xin + b1 * x1 + b2 * x2 - a1 * y1 - a2 * y2;
            x2 = x1; x1 = xin; y2 = y1; y1 = y;
            b.d[s] += y * Env(x, a, peak, dur);
        }
    }

    static AudioClip Build(string name, float r)
    {
        Buf b;
        switch (name)
        {
            case "lineDraw":   // 光线画出：高频颤音 + 嘶声扫过
            {
                b = new Buf(.8f / r + .1f);
                float[] fs = { 1568, 2093, 2637, 3136 };
                for (int i = 0; i < fs.Length; i++) Shimmer(b, fs[i], i * .05f / r, .5f / r, .035f, .08f / r);
                Noise(b, 0, .4f / r, .06f, F.High, 3000, 7000, 1, .1f / r);
                break;
            }
            case "grow":       // 光幕生长：上扬扫频
                b = new Buf(.85f / r + .1f);
                Osc(b, W.Saw, 110, 330, 0, .6f / r, .05f, .15f / r); Osc(b, W.Sine, 220, 660, 0, .6f / r, .09f, .1f / r);
                Noise(b, 0, .6f / r, .09f, F.Band, 500, 3500, 3, .2f / r);
                break;
            case "seam":       // 合拢：钟鸣 + 金属铛
            {
                b = new Buf(2.3f / r + .1f);
                Osc(b, W.Sine, 80, 50, 0, .35f / r, .35f, .003f);
                Noise(b, 0, .08f / r, .25f, F.Band, 3000, 1500, 2, .002f);
                float[,] bell = { { 523, .16f, 2.2f }, { 1046, .1f, 1.8f }, { 1568, .07f, 1.4f }, { 2349, .05f, 1.0f }, { 3322, .03f, .7f } };
                for (int i = 0; i < 5; i++) Osc(b, W.Sine, bell[i, 0], bell[i, 0] * .998f, 0, bell[i, 2] / r, bell[i, 1], .003f);
                Osc(b, W.Tri, 1318, 1310, 0, 1.2f / r, .06f, .003f);
                break;
            }
            case "gunshot":
                b = new Buf(.6f / r + .1f);
                Noise(b, 0, .02f, .7f, F.High, 2000, 2000, 1, .001f);
                Noise(b, 0, .22f / r, .6f, F.Low, 4000, 300, 1, .002f); Osc(b, W.Sine, 150, 45, 0, .25f / r, .6f, .002f);
                Noise(b, .03f, .5f / r, .08f, F.Band, 900, 400, 1, .02f);
                break;
            case "ricochet":   // 反弹：叮 + 回飞呼啸
                b = new Buf(.9f / r + .1f);
                Osc(b, W.Sine, 3600, 2400, 0, .35f / r, .18f, .002f); Osc(b, W.Tri, 5200, 4100, 0, .2f / r, .05f, .002f);
                Osc(b, W.Sine, 1760, 1760, 0, .8f / r, .06f, .002f); Osc(b, W.Sine, 2640, 2640, 0, .8f / r, .06f, .002f);
                Noise(b, 0, .05f, .25f, F.High, 5000, 5000, 1, .001f);
                Noise(b, .02f, .3f / r, .18f, F.Band, 2600, 700, 4, .05f / r);
                break;
            case "clink":      // 弹回打中枪身
                b = new Buf(.35f / r + .1f);
                Osc(b, W.Square, 2100, 1700, 0, .12f / r, .06f, .001f); Osc(b, W.Sine, 3100, 3000, 0, .3f / r, .06f, .001f);
                Noise(b, 0, .1f / r, .2f, F.Band, 3500, 2000, 2, .001f);
                break;
            case "darkCharge": // 黑暗凝聚 + 飞行低沉呼啸
                b = new Buf(1.5f / r + .1f);
                Osc(b, W.Saw, 45, 70, 0, 1.1f / r, .1f, .3f / r); Osc(b, W.Sine, 60, 95, 0, 1.1f / r, .2f, .3f / r);
                Noise(b, 0, 1.1f / r, .16f, F.Low, 200, 700, 4, .4f / r);
                break;
            case "darkLaunch":
                b = new Buf(.85f / r + .1f);
                Noise(b, 0, .7f / r, .22f, F.Band, 250, 700, 1.5f, .1f / r); Osc(b, W.Sine, 90, 55, 0, .7f / r, .2f, .05f);
                break;
            case "darkReflect": // 重击闷响 + 墙面低鸣 + 倒飞呼啸
            {
                b = new Buf(1.7f / r + .1f);
                Osc(b, W.Sine, 85, 28, 0, .9f / r, .8f, .003f); Noise(b, 0, .35f / r, .5f, F.Low, 1200, 120, 1, .002f);
                float[] hs = { 262, 392, 523, 784 };
                for (int i = 0; i < 4; i++) Osc(b, W.Sine, hs[i], hs[i] * .99f, 0, (1.6f - i * .25f) / r, .1f - i * .015f, .004f);
                Osc(b, W.Saw, 130, 65, 0, .6f / r, .07f, .01f);
                Noise(b, .05f, .55f / r, .2f, F.Band, 900, 220, 1.5f, .05f / r);
                break;
            }
            case "darkPop":
                b = new Buf(.6f / r + .1f);
                Noise(b, 0, .5f / r, .2f, F.Low, 600, 120, 1, .01f); Osc(b, W.Sine, 70, 35, 0, .4f / r, .2f, .01f);
                break;
            case "close":      // 收束：下行扫频 + 轻柔余音
                b = new Buf(1.25f / r + .1f);
                Osc(b, W.Sine, 660, 200, 0, .7f / r, .08f, .05f / r); Osc(b, W.Saw, 300, 90, 0, .7f / r, .03f, .1f / r);
                Noise(b, 0, .6f / r, .07f, F.Band, 3000, 400, 3, .1f / r);
                Osc(b, W.Sine, 1568, 1568, .55f / r, .6f / r, .04f, .01f);
                break;
            default:
                Debug.LogWarning("[QingSfx] 未知音效名：" + name);
                b = new Buf(.05f); break;
        }
        return ToClip(name, b.d, .7f);
    }

    static AudioClip ToClip(string name, float[] d, float master)
    {
        for (int i = 0; i < d.Length; i++) { float v = d[i] * master; d[i] = v / (1 + Mathf.Abs(v)) * 1.15f; }   // 软限幅，代替网页版的压缩器
        var clip = AudioClip.Create(name, d.Length, 1, SR, false);
        clip.SetData(d, 0);
        return clip;
    }
}

}
