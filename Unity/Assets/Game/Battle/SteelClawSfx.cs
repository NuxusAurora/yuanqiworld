using System.Collections.Generic;
using UnityEngine;

namespace YuanQi3D.Battle
{
public sealed class SteelClawSfx : System.IDisposable
{
    public const int SR = 44100;
    public const float SLOW_RATE = .35f;
    readonly Dictionary<string, AudioClip> cache = new Dictionary<string, AudioClip>();

    public static readonly string[] Names = { "appear", "clang", "shing", "dash", "whoosh1", "whoosh2", "hit1", "hit2", "scrape", "retract", "vanish" };

    public AudioClip Get(string name, bool slow = false)
    {
        string key = name + (slow ? "_slow" : "");
        if (cache.TryGetValue(key, out var c) && c) return c;
        c = Build(name, slow ? SLOW_RATE : 1f); c.name = "SteelClawSfx_" + key; cache[key] = c; return c;
    }

    /// <summary>预先合成全部音效（可在加载时调用，避免第一次释放时卡顿）。</summary>
    public void Warmup(bool slow = false) { foreach (var n in Names) Get(n, slow); }

    /// <summary>直接取合成好的采样（测试 / 导出用），已做主增益与软限幅。</summary>
    public static float[] Synthesize(string name, bool slow = false) => Render(name, slow ? SLOW_RATE : 1f);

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
    // osc(type, f0, f1, t, dur, peak, a)：频率在 dur 秒内指数扫到 f1，t + a + dur + 0.05 停止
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
    // RBJ 双二阶滤波器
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
    // noise(t, dur, peak, type, f0, f1, q, a)：滤波白噪声，截止 / 中心频率在 dur 秒内指数扫频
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
    // 金属泛音（非谐分音，每个分音两只略失谐的正弦 → 轻微拍频）。parts: {倍频, 振幅, 衰减系数}
    static void Ring(Buf b, float t, float bas, float[,] parts, int from, float peak, float decay, float r)
    {
        for (int i = from; i < parts.GetLength(0); i++)
        {
            float ratio = parts[i, 0], amp = parts[i, 1], dk = parts[i, 2];
            Osc(b, W.Sine, bas * ratio, bas * ratio * .998f, t, decay * dk / r, peak * amp, .002f);
            Osc(b, W.Sine, bas * ratio * 1.004f, bas * ratio * 1.002f, t, decay * dk * .8f / r, peak * amp * .5f, .002f);
        }
    }
    static readonly float[,] BELL = { { 1, 1, 1 }, { 2.37f, .7f, .8f }, { 3.62f, .55f, .65f }, { 5.4f, .4f, .5f }, { 7.3f, .28f, .38f }, { 9.9f, .18f, .28f } };
    static readonly float[,] BELL3 = { { 1, 1, 1 }, { 2.37f, .7f, .8f }, { 3.62f, .55f, .65f } };
    static readonly float[,] SHING = { { 1, 1, 1 }, { 1.52f, .7f, .9f }, { 2.31f, .5f, .7f }, { 3.1f, .3f, .5f } };
    static readonly float[,] HITRING = { { 1, 1, 1 }, { 1.73f, .6f, .7f }, { 2.66f, .4f, .5f } };
    static readonly float[,] RETRING = { { 1, 1, 1 }, { 1.6f, .6f, .7f } };

    // whoosh(lo, hi, dur, peak)：带通噪声上扫 + 后半段回落
    static void Whoosh(Buf b, float lo, float hi, float dur, float peak, float r)
    {
        Noise(b, 0, dur / r, peak, F.Band, lo, hi, 1.4f, dur * .45f / r);
        Noise(b, dur * .5f / r, dur * .8f / r, peak * .5f, F.Band, hi, lo * .7f, 1.2f, .01f);
    }
    // hit(big)：爪切入 —— 撕裂 + 闷击 + 金属擦响
    static void Hit(Buf b, bool big, float r)
    {
        Osc(b, W.Sine, big ? 150 : 180, 50, 0, (big ? .35f : .22f) / r, big ? .85f : .6f, .002f);
        Noise(b, 0, .12f / r, .55f, F.Low, 3000, 400, 1, .002f);
        Noise(b, 0, .22f / r, .3f, F.Band, 1400, 700, 2.5f, .005f);                 // 布 / 木撕裂
        Ring(b, 0, 1180, HITRING, 0, .05f, .35f, r);
        for (int i = 0; i < 6; i++) Noise(b, b.R(0, .2f) / r, .02f, b.R(.04f, .1f), F.High, 4500, 4500, 1, .001f);
    }

    static float[] Render(string name, float r)
    {
        int seed = 23; foreach (char ch in name) seed = seed * 31 + ch;          // 稳定的种子：同名音效每次合成一致
        var b = new Buf(seed & 0x7fffffff);
        switch (name)
        {
            case "appear":       // 低沉金属出现声
                Osc(b, W.Sine, 70, 45, 0, .4f / r, .25f, .03f);
                Ring(b, .02f / r, 310, BELL3, 0, .05f, .35f, r);
                Noise(b, 0, .25f / r, .08f, F.Band, 600, 1500, 1, .05f / r);
                break;
            case "clang":        // 双拳对撞：CLANG
                Noise(b, 0, .03f, .9f, F.High, 2500, 2500, .7f, .001f);                // 撞击瞬态
                Osc(b, W.Sine, 130, 48, 0, .35f / r, .9f, .002f);
                Noise(b, 0, .18f / r, .5f, F.Low, 1800, 200, 1, .002f);
                Ring(b, 0, 410, BELL, 0, .16f, 1.3f, r);
                Ring(b, .004f, 537, BELL, 1, .08f, .9f, r);
                for (int i = 0; i < 9; i++) Noise(b, (.02f + b.R(0, .35f)) / r, .02f, b.R(.05f, .12f), F.High, 4000, 4000, 1, .001f);   // 火花噼啪
                break;
            case "shing":        // 爪弹出：刮擦滑出 + 清亮"锵"
                Noise(b, 0, .17f / r, .32f, F.Band, 2400, 6500, 6, .01f);
                Noise(b, 0, .14f / r, .18f, F.High, 3000, 6000, 1, .005f);
                Osc(b, W.Saw, 210, 330, 0, .14f / r, .05f, .005f);                     // 粗糙刮擦底噪
                Ring(b, .13f / r, 1480, SHING, 0, .07f, .8f, r);
                break;
            case "dash": Whoosh(b, 250, 1100, .3f, .32f, r); break;
            case "whoosh1": Whoosh(b, 500, 2600, .18f, .42f, r); break;
            case "whoosh2": Whoosh(b, 450, 2400, .18f, .42f, r); break;
            case "hit1": Hit(b, false, r); break;
            case "hit2": Hit(b, true, r); break;
            case "scrape":
                Noise(b, 0, .3f / r, .25f, F.Band, 2500, 900, 3, .01f);
                Osc(b, W.Saw, 95, 70, 0, .28f / r, .05f, .01f);
                break;
            case "retract":
                Noise(b, 0, .14f / r, .2f, F.Band, 6000, 2200, 6, .01f);
                Ring(b, .12f / r, 820, RETRING, 0, .05f, .3f, r);
                Osc(b, W.Sine, 120, 70, .13f / r, .1f / r, .2f, .002f);
                break;
            case "vanish":
                Noise(b, 0, .35f / r, .12f, F.Band, 1500, 400, 1, .05f / r);
                Osc(b, W.Sine, 90, 50, 0, .3f / r, .15f, .03f / r);
                break;
            default:
                Debug.LogWarning("[SteelClawSfx] 未知音效名：" + name);
                b.Ensure(SR / 20); break;
        }
        var d = new float[b.len]; System.Array.Copy(b.d, d, b.len);
        for (int i = 0; i < d.Length; i++) { float v = d[i] * .7f; d[i] = v / (1 + Mathf.Abs(v)) * 1.15f; }   // 主增益 0.7 + 软限幅（代替压缩器）
        return d;
    }

    static AudioClip Build(string name, float r)
    {
        var d = Render(name, r);
        var clip = AudioClip.Create(name, d.Length, 1, SR, false);
        clip.SetData(d, 0);
        return clip;
    }
}

}
