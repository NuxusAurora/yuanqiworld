using System.Collections.Generic;
using UnityEngine;

namespace YuanQi3D.Battle
{
// Per-effect clip cache; original synthesis and soft limiter retained.
public sealed class LightningClawSfx : System.IDisposable
{
    public const int SR = 44100;
    readonly Dictionary<string, AudioClip> cache = new Dictionary<string, AudioClip>();
    readonly System.Random pick = new System.Random();

    public AudioClip Get(string name, bool slow = false)
    {
        if (name == "crackle") name = "crackle" + pick.Next(4);
        string key = name + (slow && !name.StartsWith("crackle") ? "_slow" : "");   // 网页版噼啪不随慢放变化
        if (cache.TryGetValue(key, out var c) && c) return c;
        c = Build(name, slow && !name.StartsWith("crackle") ? .35f : 1f); c.name = "LightningClawSfx_" + key; cache[key] = c; return c;
    }

    public void Dispose()
    {
        foreach (var clip in cache.Values) if (clip)
        {
            if (Application.isPlaying) Object.Destroy(clip);
            else Object.DestroyImmediate(clip);
        }
        cache.Clear();
    }

    // ------------------------------------------------------------------
    class Buf
    {
        public float[] d; public System.Random rng;
        public Buf(float seconds, int seed) { d = new float[Mathf.CeilToInt(seconds * SR) + 1]; rng = new System.Random(seed); }
        public float R(float a, float b) => a + (float)rng.NextDouble() * (b - a);
    }
    enum W { Sine, Saw, Square, Tri }
    enum F { Low, High, Band }

    // 包络：0 → peak 线性上升 a 秒，再指数衰减 dur 秒（到 0.0001），同 WebAudio linearRamp + exponentialRamp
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
        if (name.StartsWith("crackle") && name.Length == 8)
        {
            b = new Buf(.12f, 300 + (name[7] - '0'));
            Noise(b, 0, .04f, b.R(.05f, .12f), F.High, b.R(2500, 5000), 3000, 1, .001f);
            return ToClip(name, b.d, .7f);
        }
        switch (name)
        {
            case "form":   // 天雷落下、龙爪凝成
                b = new Buf(.62f / r + .1f, 11);
                Noise(b, 0, .08f / r, .5f, F.High, 1800, 1800, .7f, .001f);        // 劈啪主裂
                Osc(b, W.Saw, 50, 140, 0, .35f / r, .12f, .03f);                   // 电流上扬
                Osc(b, W.Square, 90, 260, .05f, .3f / r, .05f, .03f);
                Noise(b, 0, .4f / r, .18f, F.Band, 1200, 4500, 3, .03f);
                for (int i = 0; i < 10; i++) Noise(b, b.R(0, .35f) / r, .025f, b.R(.06f, .16f), F.High, 3500, 3500, 1, .001f);
                break;
            case "whoosh": // 带电挥爪
                b = new Buf(.45f / r + .1f, 12);
                Noise(b, 0, .2f / r, .3f, F.Band, 500, 2600, 1.5f, .07f / r);
                Osc(b, W.Saw, 70, 160, 0, .18f / r, .07f, .04f);
                Osc(b, W.Sine, 90, 60, 0, .25f / r, .1f, .05f);
                break;
            case "thunder": // 爪击落地 = 落雷
                b = new Buf(1.45f / r + .15f, 13);
                Noise(b, 0, .07f / r, .7f, F.High, 1500, 1500, .7f, .001f);        // 炸裂
                Osc(b, W.Sine, 110, 30, 0, .7f / r, .8f, .002f);                   // 低频重击
                Noise(b, 0, .3f / r, .5f, F.Low, 2000, 160, 1, .002f);
                Noise(b, .03f, 1.3f / r, .38f, F.Low, 700, 60, 1, .02f);          // 雷声滚动
                for (int i = 0; i < 18; i++) Noise(b, b.R(0, .7f) / r, .025f, b.R(.08f, .2f), F.High, 3000, 3000, 1, .001f);
                for (int i = 0; i < 8; i++) Noise(b, .05f + b.R(0, .6f) / r, .05f, b.R(.05f, .12f), F.Band, b.R(1500, 4000), b.R(800, 2000), 2, .002f); // 碎石
                break;
            case "rip":    // 带电撕地：撕裂 + 电流嘶嘶
                b = new Buf(.6f / r + .1f, 14);
                Noise(b, 0, .3f / r, .32f, F.Band, 2200, 500, 1.5f, .01f);
                Osc(b, W.Saw, 62, 55, 0, .5f / r, .1f, .01f); Osc(b, W.Square, 124, 110, 0, .5f / r, .05f, .01f);
                Noise(b, 0, .5f / r, .14f, F.Band, 3200, 1400, 2, .01f);
                for (int i = 0; i < 8; i++) Noise(b, i * .03f / r, .04f, .1f, F.High, 2500, 2500, 1, .002f);
                break;
            case "fade":   // 龙爪散成电火花
                b = new Buf(.62f / r + .15f, 15);
                Osc(b, W.Saw, 220, 50, 0, .5f / r, .06f, .02f);
                Noise(b, 0, .5f / r, .12f, F.High, 5000, 2000, 1, .05f);
                for (int i = 0; i < 10; i++) Osc(b, W.Tri, b.R(2000, 4500), b.R(1500, 3000), b.R(0, .4f) / r, .06f, .025f, .001f);
                break;
            default: b = new Buf(.05f, 1); break;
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
