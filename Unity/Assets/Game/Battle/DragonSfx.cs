// DragonSfx.cs —— 龙盾 / 龙爪 程序化音效（Unity 6）
// 不需要任何音频文件：在内存中合成并由每个播放器拥有、复用和释放 AudioClip。
// 与网页版 WebAudio 音色一致：deploy 展开 / hum 嗡鸣(循环) / crackle 电噼啪 / pulse 脉冲 / impact 盾受击
//   whoosh 挥爪风声 / roar 凝现低吼 / slam 砸地 / rip 撕地 / dust 散尘 / shatter 盾碎散
// 实例 Get("impact", slow) 取得 AudioClip；Dispose 释放本实例生成的声音。
using System.Collections.Generic;
using UnityEngine;

namespace YuanQi3D.Battle
{
public sealed class DragonSfx : System.IDisposable
{
    public const int SR = 44100;
    readonly Dictionary<string, AudioClip> cache = new Dictionary<string, AudioClip>();

    public AudioClip Get(string name, bool slow = false)
    {
        string key = name + (slow ? "_slow" : "");
        if (cache.TryGetValue(key, out var c) && c) return c;
        float rate = name == "hum" ? (slow ? .5f : 1f) : (slow ? .35f : 1f);
        c = Build(name, rate); c.name = "DragonSfx_" + key; cache[key] = c; return c;
    }

    public void Dispose()
    {
        foreach (var clip in cache.Values) if (clip) Object.Destroy(clip);
        cache.Clear();
    }

    // ------------------------------------------------------------------
    class Buf
    {
        public float[] d; public System.Random rng = new System.Random(1234);
        public Buf(float seconds) { d = new float[Mathf.CeilToInt(seconds * SR) + 1]; }
        public float R(float a, float b) => a + (float)rng.NextDouble() * (b - a);
    }
    enum W { Sine, Saw, Square, Tri }
    enum F { Low, High, Band }

    // 包络：0 → peak 线性上升 a 秒，再指数衰减 dur 秒（到 0.0001）
    static float Env(float x, float a, float peak, float dur)
    {
        if (x < 0) return 0;
        if (x < a) return peak * x / Mathf.Max(a, 1e-5f);
        float k = (x - a) / dur; if (k >= 1) return 0;
        return peak * Mathf.Pow(.0001f / peak, k);
    }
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
    // RBJ 双二阶滤波的白噪声，截止频率指数扫频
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

    static AudioClip Build(string name, float rate)
    {
        float r = rate; Buf b;
        switch (name)
        {
            case "deploy":
                b = new Buf(1.1f / r);
                Osc(b, W.Saw, 70, 260, 0, .45f / r, .12f, .02f);             // 上扬能量
                Osc(b, W.Sine, 180, 720, 0, .4f / r, .14f, .01f);
                Noise(b, 0, .45f / r, .12f, F.Band, 600, 4200, 2, .02f);      // 展开嘶声
                Osc(b, W.Tri, 1320, 1320, .38f / r, .5f / r, .06f, .005f);    // 成型"叮"
                Osc(b, W.Sine, 1980, 1980, .4f / r, .4f / r, .04f, .005f);
                break;
            case "hum": return BuildHum(rate);
            case "crackle":
                b = new Buf(.12f); Noise(b, 0, .05f, .05f, F.High, 3000, 3000, 1, .002f); break;
            case "pulse":
                b = new Buf(.5f); Osc(b, W.Sine, 300, 900, 0, .35f, .06f, .02f); Noise(b, 0, .3f, .04f, F.Band, 1200, 3000, 4, .02f); break;
            case "impact":
                b = new Buf(1.2f / r);
                Osc(b, W.Sine, 120, 38, 0, .5f / r, .55f, .003f);              // 低频撞击
                Noise(b, 0, .18f / r, .5f, F.Low, 2500, 300, 1, .002f);        // 冲击爆音
                Osc(b, W.Square, 880, 440, 0, .25f / r, .08f, .002f);          // 能量盾受击的电子"铛"
                Osc(b, W.Tri, 1760, 1500, 0, .7f / r, .12f, .002f);
                Osc(b, W.Sine, 2637, 2637, 0, .9f / r, .05f, .002f);
                Noise(b, .02f, .35f / r, .22f, F.Band, 5000, 2000, 3, .005f);  // 火花嘶
                for (int i = 0; i < 6; i++) Noise(b, .04f + b.R(0, .3f) / r, .03f, .12f, F.High, 4000, 4000, 1, .001f); // 噼啪
                Osc(b, W.Saw, 220, 90, .05f, .5f / r, .06f, .01f);             // 盾面嗡震
                break;
            case "whoosh":
                b = new Buf(.5f / r); Noise(b, 0, .22f / r, .3f, F.Band, 400, 1800, 1.5f, .08f / r); Osc(b, W.Sine, 90, 60, 0, .25f / r, .1f, .05f); break;
            case "roar":
                b = new Buf(.8f / r); Osc(b, W.Saw, 55, 70, 0, .4f / r, .08f, .12f); Noise(b, 0, .45f / r, .12f, F.Low, 300, 600, 2, .1f); break;
            case "slam":
                b = new Buf(1.0f / r);
                Osc(b, W.Sine, 95, 32, 0, .6f / r, .7f, .002f);
                Noise(b, 0, .25f / r, .6f, F.Low, 1800, 180, 1, .002f);
                Noise(b, 0, .5f / r, .25f, F.Band, 900, 300, 1.2f, .01f);
                for (int i = 0; i < 10; i++) Noise(b, .05f + b.R(0, .6f) / r, .05f, b.R(.05f, .14f), F.Band, b.R(1500, 4000), b.R(800, 2000), 2, .002f); // 碎石落地
                break;
            case "rip":
                b = new Buf(.6f / r);
                Noise(b, 0, .3f / r, .35f, F.Band, 2200, 500, 1.5f, .01f);
                Noise(b, 0, .28f / r, .18f, F.Low, 600, 200, 1, .01f);
                for (int i = 0; i < 8; i++) Noise(b, i * .03f / r, .04f, .1f, F.High, 2500, 2500, 1, .002f);
                break;
            case "dust":
                b = new Buf(.9f / r); Noise(b, 0, .5f / r, .1f, F.Band, 800, 3000, 1, .15f); break;
            case "shatter":
                b = new Buf(1.0f / r);
                Noise(b, 0, .6f / r, .14f, F.High, 2500, 6000, 1, .02f); Osc(b, W.Sine, 900, 180, 0, .55f / r, .08f, .01f);
                for (int i = 0; i < 14; i++) Osc(b, W.Tri, b.R(1800, 4200), b.R(1500, 3000), b.R(0, .5f) / r, .12f, .03f, .002f);
                break;
            default: b = new Buf(.05f); break;
        }
        return ToClip(name, b.d, .7f, false);
    }

    // 嗡鸣：两路略失谐锯齿 + LFO 调制低通；2 秒无缝循环（所有频率在 2 秒内都是整数周期）
    static AudioClip BuildHum(float rate)
    {
        int n = SR * 2; var d = new float[n];
        float fA = 110 * rate, fB = (110 + .5f) * rate;
        fA = Mathf.Round(fA * 2) / 2; fB = Mathf.Round(fB * 2) / 2; if (fB == fA) fB += .5f;
        float x1 = 0, x2 = 0, y1 = 0, y2 = 0;
        // 先跑一遍让滤波器稳定，再取第二遍写入，循环点无爆音
        for (int pass = 0; pass < 2; pass++)
            for (int s = 0; s < n; s++)
            {
                float t = s / (float)SR;
                float x = Wave(W.Saw, fA * t) + Wave(W.Saw, fB * t);
                float f = 700 + 250 * Mathf.Sin(2 * Mathf.PI * 5.5f * t), w0 = 2 * Mathf.PI * f / SR, cs = Mathf.Cos(w0), al = Mathf.Sin(w0) / 6f, A0 = 1 + al;
                float b0 = (1 - cs) / 2 / A0, b1 = (1 - cs) / A0, a1 = -2 * cs / A0, a2 = (1 - al) / A0;
                float y = b0 * x + b1 * x1 + b0 * x2 - a1 * y1 - a2 * y2;
                x2 = x1; x1 = x; y2 = y1; y1 = y;
                if (pass == 1) d[s] = y * .07f;
            }
        return ToClip("hum", d, .7f, true);
    }

    static AudioClip ToClip(string name, float[] d, float master, bool loop)
    {
        for (int i = 0; i < d.Length; i++) { float v = d[i] * master; d[i] = v / (1 + Mathf.Abs(v)) * 1.15f; }   // 软限幅，代替压缩器
        var clip = AudioClip.Create(name, d.Length, 1, SR, false);
        clip.SetData(d, 0);
        return clip;
    }
}

}
