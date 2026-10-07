using System.Collections.Generic;
using UnityEngine;

namespace YuanQi3D.Battle
{
// Supplied oscillators and envelopes; generated clips are owned per effect.
public sealed class DuangSfx : System.IDisposable
{
    public const int SR = 44100;
    readonly Dictionary<string, AudioClip> cache = new Dictionary<string, AudioClip>();

    public AudioClip Get(string name, bool slow = false)
    {
        string key = name + (slow ? "_slow" : "");
        if (cache.TryGetValue(key, out var c) && c) return c;
        float rate = name == "hum" ? (slow ? .5f : 1f) : (slow ? .35f : 1f);
        c = Build(name, rate); c.name = "DuangSfx_" + key; cache[key] = c; return c;
    }

    public void Dispose()
    {
        foreach(var clip in cache.Values) if(clip) Object.Destroy(clip);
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

    // "duang"：三个分音（三角波基频 + 2.01 倍正弦 + 半频正弦），共用一个颤音 LFO（15→7 Hz，深度 32%→1%），
    // 起音 70ms 内从 1.7 倍音高落到基频，之后整体下滑到 0.82 倍；共振低通由 12f 扫到 2.2f。
    static void Duang(Buf b, float t, float f, float big, float rate)
    {
        float dur = (.45f + .55f * big) / rate, peak = .55f * (.5f + .5f * big), atk = .07f / rate;
        int s0 = Mathf.Max(0, (int)(t * SR)), s1 = Mathf.Min(b.d.Length, (int)((t + dur + .1f) * SR));
        float[] mul = { 1f, 2.01f, .5f }, amp = { 1f, .35f, .6f }; W[] wav = { W.Tri, W.Sine, W.Sine };
        double[] ph = new double[3]; double lph = 0;
        float x1 = 0, x2 = 0, y1 = 0, y2 = 0, b0 = 0, b1 = 0, a1 = 0, a2 = 0;
        for (int s = s0; s < s1; s++)
        {
            float x = s / (float)SR - t, k = Mathf.Clamp01(x / dur);
            lph += Sweep(x, 15, 7, dur) / SR;
            float vib = Mathf.Sin((float)lph * Mathf.PI * 2) * Sweep(x, .32f, .01f, dur);
            float baseF = x < atk ? Sweep(x, f * 1.7f, f, atk) : Sweep(x - atk, f, f * .82f, dur - atk);
            float sum = 0;
            for (int i = 0; i < 3; i++) { ph[i] += (baseF * mul[i] + f * vib * mul[i]) / SR; sum += Wave(wav[i], (float)ph[i]) * amp[i]; }
            if (((s - s0) & 15) == 0)
            {
                float fc = Mathf.Min(Sweep(x, f * 12, f * 2.2f, dur), SR * .45f), w0 = 2 * Mathf.PI * fc / SR, cs = Mathf.Cos(w0), al = Mathf.Sin(w0) / 12f, A0 = 1 + al;
                b0 = (1 - cs) / 2 / A0; b1 = (1 - cs) / A0; a1 = -2 * cs / A0; a2 = (1 - al) / A0;
            }
            float y = b0 * sum + b1 * x1 + b0 * x2 - a1 * y1 - a2 * y2;
            x2 = x1; x1 = sum; y2 = y1; y1 = y;
            b.d[s] += y * Env(x, .006f, peak, dur);
        }
        Noise(b, t, .03f, .2f * big, F.Low, 1500, 400, 1, .001f);
    }

    static AudioClip Build(string name, float rate)
    {
        float r = rate; Buf b;
        if (name.StartsWith("click") && name.Length == 6)
        {
            int i = name[5] - '0'; float f = 520 * Mathf.Pow(1.19f, i);
            b = new Buf(.25f / r);
            Osc(b, W.Square, f, f * .97f, 0, .06f / r, .07f, .002f); Osc(b, W.Sine, f * 2, f * 2, 0, .12f / r, .05f, .002f);
            Noise(b, 0, .04f, .08f, F.High, 3500, 3500, 1, .001f);
            return ToClip(name, b.d, .7f, false);
        }
        if (name.StartsWith("ping") && name.Length == 5)
        {
            int i = name[4] - '0';
            b = new Buf(.9f / r); b.rng = new System.Random(77 + i);
            Duang(b, 0, 190 + 16 * i, .35f, r);
            Osc(b, W.Tri, b.R(2300, 2900), b.R(1700, 2000), 0, .12f / r, .04f, .001f);
            Noise(b, 0, .05f / r, .15f, F.Band, 3000, 1500, 2, .001f);
            return ToClip(name, b.d, .7f, false);
        }
        switch (name)
        {
            case "lock":
                b = new Buf(1.3f / r); Duang(b, 0, 130, 1, r); Osc(b, W.Tri, 880, 880, 0, .3f / r, .03f, .004f); break;
            case "hum": return BuildHum(rate);
            case "gun":
                b = new Buf(.5f / r);
                Noise(b, 0, .12f / r, .45f, F.Low, 4000, 600, 1, .001f); Osc(b, W.Sine, 160, 50, 0, .14f / r, .4f, .001f);
                Noise(b, 0, .3f / r, .08f, F.Band, 1200, 400, 1, .01f); break;
            case "drop":
                b = new Buf(.2f / r); Osc(b, W.Tri, b.R(3000, 3600), 2800, 0, .08f / r, .05f, .001f); break;
            case "charge":
                b = new Buf(1.0f / r);
                Osc(b, W.Saw, 60, 240, 0, .5f / r, .09f, .3f / r); Noise(b, 0, .5f / r, .1f, F.Band, 800, 5000, 3, .3f / r);
                for (int i = 0; i < 8; i++) Noise(b, b.R(0, .45f) / r, .03f, .08f, F.High, 4000, 4000, 1, .001f); break;
            case "thunder":
                b = new Buf(1.8f / r);
                Duang(b, 0, 95, 1.3f, r); Noise(b, 0, .09f / r, .6f, F.High, 1500, 1500, .7f, .001f);
                Noise(b, 0, 1.2f / r, .4f, F.Low, 900, 70, 1, .005f);
                for (int i = 0; i < 16; i++) Noise(b, b.R(0, .6f) / r, .025f, b.R(.08f, .2f), F.High, 3000, 3000, 1, .001f); break;
            case "zap":
                b = new Buf(1.0f / r);
                Osc(b, W.Saw, 62, 58, 0, .8f / r, .08f, .01f); Osc(b, W.Square, 124, 118, 0, .8f / r, .04f, .01f);
                Noise(b, 0, .8f / r, .12f, F.Band, 2600, 1200, 2, .01f); break;
            case "fold":
                b = new Buf(1.0f / r);
                for (int i = 0; i < 5; i++) Osc(b, W.Square, 1100 * Mathf.Pow(.85f, i), 1050 * Mathf.Pow(.85f, i), i * .13f / r, .05f / r, .05f, .002f);
                Osc(b, W.Sine, 600, 150, 0, .7f / r, .07f, .02f); break;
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
