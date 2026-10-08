using System.Collections.Generic;
using UnityEngine;

namespace YuanQi3D.Battle
{
public sealed class DarkTrapSfx : System.IDisposable
{
    public const int SR = 44100;
    public const float SLOW_RATE = .35f;
    readonly Dictionary<string, AudioClip> cache = new Dictionary<string, AudioClip>();

    public static readonly string[] Names = { "lineDraw", "grow", "seam", "gunshot", "swallow", "darkCharge", "darkFire", "darkImpact", "withdraw",
        "heavyCharge", "heavyShot", "crack", "crack2", "crack3", "shatter" };

    public AudioClip Get(string name, bool slow = false)
    {
        string key = name + (slow ? "_slow" : "");
        if (cache.TryGetValue(key, out var c) && c) return c;
        c = Build(name, slow ? SLOW_RATE : 1f); c.name = "DarkTrapSfx_" + key; cache[key] = c; return c;
    }

    /// <summary>黑气嘶声的可循环 clip（音量淡入 / 淡出由调用方用 AudioSource.volume 做）。</summary>
    public AudioClip GetHissLoop(bool slow = false)
    {
        string key = "hiss" + (slow ? "_slow" : "");
        if (cache.TryGetValue(key, out var c) && c) return c;
        c = BuildHiss(slow ? SLOW_RATE : 1f); c.name = "DarkTrapSfx_" + key; cache[key] = c; return c;
    }

    /// <summary>预先合成全部音效（可在加载时调用，避免第一次释放时卡顿）。</summary>
    public void Warmup(bool slow = false)
    {
        foreach (var n in Names) Get(n, slow);
        GetHissLoop(slow);
    }

    // ------------------------------------------------------------------
    class Buf
    {
        public float[] d = new float[SR / 10]; public int len; public System.Random rng;
        public Buf(int seed) { rng = new System.Random(seed); }
        public float R(float a, float b) => a + (float)rng.NextDouble() * (b - a);
        public void Ensure(int n)
        {
            if (n > len) len = n;
            if (n <= d.Length) return;
            int cap = d.Length; while (cap < n) cap *= 2;
            System.Array.Resize(ref d, cap);
        }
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
    // osc(type, f0, f1, t, dur, peak, a)：频率在 dur 秒内指数扫到 f1
    static void Osc(Buf b, W w, float f0, float f1, float t, float dur, float peak, float a = .01f)
    {
        int s0 = Mathf.Max(0, (int)(t * SR)), s1 = (int)((t + a + dur + .05f) * SR);
        b.Ensure(s1);
        double ph = 0;
        for (int s = s0; s < s1; s++)
        {
            float x = s / (float)SR - t;
            ph += Sweep(x, f0, f1, dur) / SR;
            b.d[s] += Wave(w, (float)ph) * Env(x, a, peak, dur);
        }
    }
    // RBJ 双二阶滤波器系数
    struct Biquad
    {
        public float b0, b1, b2, a1, a2, x1, x2, y1, y2;
        public void Set(F type, float f, float q)
        {
            f = Mathf.Clamp(f, 10, SR * .45f);
            float qq = type == F.Band ? q : Mathf.Pow(10, q / 20f);            // WebAudio：低通 / 高通的 Q 为 dB
            float w0 = 2 * Mathf.PI * f / SR, cs = Mathf.Cos(w0), al = Mathf.Sin(w0) / (2 * Mathf.Max(qq, 1e-3f)), A0 = 1 + al;
            switch (type)
            {
                case F.Low: b0 = (1 - cs) / 2; b1 = 1 - cs; b2 = b0; break;
                case F.High: b0 = (1 + cs) / 2; b1 = -(1 + cs); b2 = b0; break;
                default: b0 = al; b1 = 0; b2 = -al; break;
            }
            b0 /= A0; b1 /= A0; b2 /= A0; a1 = -2 * cs / A0; a2 = (1 - al) / A0;
        }
        public float Run(float xin)
        {
            float y = b0 * xin + b1 * x1 + b2 * x2 - a1 * y1 - a2 * y2;
            x2 = x1; x1 = xin; y2 = y1; y1 = y; return y;
        }
    }
    // noise(t, dur, peak, type, f0, f1, q, a)：滤波白噪声，截止频率指数扫频
    static void Noise(Buf b, float t, float dur, float peak, F type, float f0, float f1, float q = 1, float a = .005f)
    {
        int s0 = Mathf.Max(0, (int)(t * SR)), s1 = (int)((t + a + dur + .05f) * SR);
        b.Ensure(s1);
        var bq = new Biquad();
        for (int s = s0; s < s1; s++)
        {
            float x = s / (float)SR - t;
            if (((s - s0) & 15) == 0) bq.Set(type, Sweep(x, f0, f1, dur), q);
            float y = bq.Run((float)b.rng.NextDouble() * 2 - 1);
            b.d[s] += y * Env(x, a, peak, dur);
        }
    }

    static AudioClip Build(string name, float r)
    {
        int seed = 17; foreach (char ch in name) seed = seed * 31 + ch;          // 稳定的种子：同名音效每次合成一致
        var b = new Buf(seed & 0x7fffffff);
        switch (name)
        {
            case "lineDraw":     // 暗线画出：低沉嗡鸣 + 气声
                Osc(b, W.Saw, 55, 70, 0, .55f / r, .07f, .08f / r); Osc(b, W.Sine, 110, 98, 0, .6f / r, .12f, .06f / r);
                Noise(b, 0, .5f / r, .1f, F.Band, 400, 1400, 2, .1f / r);
                break;
            case "grow":         // 幕布生长：低频上扬 + 布料气流
                Osc(b, W.Saw, 40, 85, 0, .75f / r, .09f, .2f / r); Osc(b, W.Sine, 65, 130, 0, .75f / r, .16f, .15f / r);
                Noise(b, 0, .75f / r, .12f, F.Low, 300, 1200, 2, .25f / r);
                break;
            case "seam":         // 沉重合缝：闷击 + 低音 + 暗沉余音
            {
                Osc(b, W.Sine, 70, 32, 0, .7f / r, .8f, .003f); Noise(b, 0, .3f / r, .5f, F.Low, 900, 90, 1, .002f);
                Osc(b, W.Saw, 98, 49, 0, .9f / r, .08f, .01f);
                float[] fs = { 87, 130, 174 };
                for (int i = 0; i < 3; i++) Osc(b, W.Tri, fs[i], fs[i] * .97f, 0, (1.6f - i * .3f) / r, .07f, .01f);
                Noise(b, .03f, .9f / r, .12f, F.Band, 700, 250, 1.2f, .05f / r);
                break;
            }
            case "gunshot":
                Noise(b, 0, .02f, .7f, F.High, 2000, 2000, 1, .001f);
                Noise(b, 0, .22f / r, .6f, F.Low, 4000, 300, 1, .002f); Osc(b, W.Sine, 150, 45, 0, .25f / r, .6f, .002f);
                Noise(b, .03f, .5f / r, .08f, F.Band, 900, 400, 1, .02f);
                break;
            case "swallow":      // 吞噬：深沉吸入 + 咕噜
                Noise(b, 0, .02f, .3f, F.High, 3000, 3000, 1, .001f);
                Noise(b, 0, .55f / r, .35f, F.Band, 2400, 160, 3, .02f); Osc(b, W.Sine, 190, 38, 0, .6f / r, .45f, .01f);
                Osc(b, W.Sine, 130, 62, .22f / r, .16f / r, .4f, .01f); Osc(b, W.Sine, 95, 48, .4f / r, .2f / r, .35f, .01f);
                Osc(b, W.Saw, 60, 35, 0, .7f / r, .06f, .05f);
                break;
            case "darkCharge":   // 鼓包蓄力：低频上扬
                Osc(b, W.Saw, 40, 80, 0, .32f / r, .1f, .2f / r); Osc(b, W.Sine, 55, 120, 0, .32f / r, .25f, .2f / r);
                Noise(b, 0, .32f / r, .15f, F.Low, 150, 600, 4, .2f / r);
                break;
            case "darkFire":     // 暗弹发射：低频轰 + 呼啸
                Osc(b, W.Sine, 120, 40, 0, .4f / r, .6f, .003f); Noise(b, 0, .12f / r, .4f, F.Low, 2000, 300, 1, .002f);
                Noise(b, .02f, .45f / r, .2f, F.Band, 600, 1800, 3, .05f / r); Osc(b, W.Saw, 90, 180, 0, .3f / r, .05f, .02f);
                break;
            case "darkImpact":   // 暗系命中：重闷爆
                Osc(b, W.Sine, 95, 26, 0, .9f / r, .9f, .002f); Noise(b, 0, .45f / r, .6f, F.Low, 1500, 100, 1, .002f);
                Noise(b, 0, .03f, .4f, F.High, 1800, 1800, 1, .001f); Osc(b, W.Square, 70, 35, 0, .3f / r, .08f, .005f);
                Noise(b, .05f, .8f / r, .15f, F.Band, 500, 150, 1, .05f / r);
                break;
            case "withdraw":     // 收束：下行
                Osc(b, W.Sine, 180, 55, 0, .75f / r, .14f, .05f / r); Osc(b, W.Saw, 120, 40, 0, .75f / r, .04f, .1f / r);
                Noise(b, 0, .7f / r, .08f, F.Low, 1200, 200, 2, .1f / r);
                break;
            case "heavyCharge":  // 重弹蓄力：上扬尖啸
                Osc(b, W.Saw, 220, 1400, 0, .35f / r, .05f, .2f / r); Osc(b, W.Sine, 440, 2600, 0, .35f / r, .06f, .2f / r);
                Noise(b, 0, .35f / r, .06f, F.Band, 1500, 6000, 4, .2f / r);
                break;
            case "heavyShot":    // 重型枪声
                Noise(b, 0, .03f, .9f, F.High, 1500, 1500, 1, .001f); Noise(b, 0, .35f / r, .8f, F.Low, 5000, 200, 1, .002f);
                Osc(b, W.Sine, 120, 35, 0, .4f / r, .8f, .002f); Osc(b, W.Square, 220, 60, 0, .12f / r, .08f, .002f);
                Noise(b, .04f, .7f / r, .12f, F.Band, 800, 300, 1, .02f);
                break;
            case "crack": Crack(b, r, 1f); break;
            case "crack2": Crack(b, r, 1.2f); break;
            case "crack3": Crack(b, r, 1.6f); break;
            case "shatter":      // 击碎 + 碎片叮当 + 坍塌轰鸣
                Noise(b, 0, .05f, 1, F.High, 1000, 1000, 1, .001f); Noise(b, 0, .6f / r, .6f, F.High, 6000, 1500, 1, .002f);
                Noise(b, 0, .4f / r, .5f, F.Band, 2500, 800, 1, .002f);
                Osc(b, W.Sine, 110, 30, 0, .7f / r, .8f, .002f);
                for (int i = 0; i < 22; i++)
                {
                    float tt = b.R(.03f, 1.1f) * Mathf.Pow((float)b.rng.NextDouble(), .7f) / r, f = b.R(2400, 6400);
                    Osc(b, W.Sine, f, f * .99f, tt, b.R(.08f, .3f) / r, b.R(.03f, .09f), .001f);
                    Osc(b, W.Tri, f * 1.52f, f * 1.5f, tt, .06f / r, .03f, .001f);
                }
                Noise(b, .08f / r, 1.5f / r, .3f, F.Low, 220, 50, 1, .1f / r);
                Osc(b, W.Sine, 45, 28, .05f / r, 1.4f / r, .4f, .1f / r); Osc(b, W.Saw, 38, 30, .1f / r, 1.2f / r, .05f, .2f / r);
                break;
            default:
                Debug.LogWarning("[DarkTrapSfx] 未知音效名：" + name);
                b.Ensure(SR / 20); break;
        }
        var d = new float[b.len]; System.Array.Copy(b.d, d, b.len);
        return ToClip(name, d, .7f);
    }

    // 碎裂：一串尖锐噼啪 + 高频 + 低沉一击（big 越大越多越响）
    static void Crack(Buf b, float r, float big)
    {
        int n = 5 + Mathf.RoundToInt(big * 4);
        for (int i = 0; i < n; i++)
        {
            float tt = (i * .025f + b.R(0, .02f)) / r;
            Noise(b, tt, .03f, .35f * big, F.High, b.R(2500, 5000), 2000, 2, .001f);
            Osc(b, W.Square, b.R(1800, 3200), 900, tt, .03f, .04f * big, .001f);
        }
        Osc(b, W.Sine, 4200, 3000, 0, .25f / r, .05f, .002f); Noise(b, 0, .25f / r, .15f * big, F.Band, 1200, 500, 1, .005f);
        Osc(b, W.Sine, 80, 45, 0, .3f / r, .25f * big, .003f);
    }

    // 黑气嘶声：带通噪声（中心 1500 Hz ± 700 Hz，LFO 1.3·r Hz，Q 0.8），增益 0.05 + 0.05·sin(46 Hz)。
    // 长度取 LFO 整周期（4 个），46 Hz 颤动也取整周期，保证首尾无缝循环。
    static AudioClip BuildHiss(float r)
    {
        float lfoF = 1.3f * r, L = 4f / lfoF;
        int n = Mathf.RoundToInt(L * SR);
        float amF = Mathf.Round(46f * L) / L;
        var b = new Buf(9137); b.Ensure(n);
        var bq = new Biquad();
        // 先空跑一段让滤波器稳定，避免循环开头的瞬态
        for (int s = -2048; s < n; s++)
        {
            float x = Mathf.Max(0, s) / (float)SR;
            if ((s & 15) == 0 || s == -2048) bq.Set(F.Band, 1500 + 700 * Mathf.Sin(2 * Mathf.PI * lfoF * x), .8f);
            float y = bq.Run((float)b.rng.NextDouble() * 2 - 1);
            if (s >= 0) b.d[s] = y * (.05f + .05f * Mathf.Sin(2 * Mathf.PI * amF * x));
        }
        var d = new float[n]; System.Array.Copy(b.d, d, n);
        return ToClip("hiss", d, .7f);
    }

    static AudioClip ToClip(string name, float[] d, float master)
    {
        for (int i = 0; i < d.Length; i++) { float v = d[i] * master; d[i] = v / (1 + Mathf.Abs(v)) * 1.15f; }   // 软限幅，代替网页版的压缩器
        var clip = AudioClip.Create(name, d.Length, 1, SR, false);
        clip.SetData(d, 0);
        return clip;
    }
    public void Dispose()
    {
        foreach (var clip in cache.Values) if (clip) { if (Application.isPlaying) Object.Destroy(clip); else Object.DestroyImmediate(clip); }
        cache.Clear();
    }
}
}
