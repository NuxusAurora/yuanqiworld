// MirrorDeflectSfx.cs —— 镜像偏转 程序化音效（Unity 6）
// 不需要任何音频文件：首次用到时在内存里离线合成 AudioClip（振荡器 + 滤波噪声 + 包络），之后缓存复用。
// 与网页版 mirror-deflect.html（mirror-deflect.src.js 的 SFX）的 WebAudio 音色一一对应，参数逐项照抄：
//   form      银线画出：五个带颤音的玻璃风铃正弦（1568 / 2093 / 2637 / 3136 / 3951 Hz，间隔 0.07 s）+ 带通嘶声上扫
//   freeze    冻结：14 声细碎高通"咔嚓" + 0.37 s 处清脆定音（1760 Hz 与 2637 Hz 两组玻璃泛音）
//   whoosh1   第一次偏头呼啸（带通 500 → 1700 Hz，0.28 s）
//   whoosh2   第二次反向偏头呼啸（350 → 1300 Hz，0.30 s）
//   whoosh3   收尾转向镜头的轻呼啸（300 → 1100 Hz，0.35 s）
//   gunshot   单枪枪声
//   ping      弹丸被镜面偏转：清脆"叮"（3150 Hz 玻璃泛音）+ 跳弹下滑呼啸（2900 → 700 Hz）
//   charge    紫球蓄能：低沉锯齿 + 正弦上扬 + 带通噪声
//   launch    紫球射出：沉闷发射
//   heavy     紫球重击：低频闷响 + 玻璃泛音 + 玻璃受压"吱"（锯齿 / 方波 + 窄带噪声）+ 裂响 + 10 声碎裂噼啪
//   heal      裂纹愈合：四个上扬的细碎风铃（2349 / 2794 / 3520 / 4186 Hz）
//   boom      远处爆炸：闷、低通（片头留 0.06 s 空白 = 网页版的延迟）
//   shatter   侧翻"嗖" + 16 声随机高频玻璃碎响叮铃 + 高频沙沙
// 用法：每实例创建 MirrorDeflectSfx，调用 Get("ping", slow) 取得 AudioClip，离场时 Dispose。
//   slow = true 为慢放版本：网页版 T 慢放时 form / freeze 用 r = 0.25（起始时刻、时长 ÷ r），这里所有音效都按同一个 r = 0.25 拉长
//   （极短的瞬态 / 起音不拉长，音高不变），与画面 ×0.25 一致。
// 说明：WebAudio 的低通 / 高通 Q 是 dB 单位，这里按规范换算成线性 Q；带通 Q 直接使用。
//   网页版主输出（增益 0.7 → 动态压缩器）这里用软限幅代替。每个音效用固定种子合成，结果可复现。
//   tremOsc（风铃颤音）与网页版相同：LFO 直接叠加在增益上（±0.5 × 峰值），包络衰减后仍保留一点环形调制的余音，直到 dur + 0.1 s 停止。
using System.Collections.Generic;
using UnityEngine;

public sealed class MirrorDeflectSfx : System.IDisposable
{
    public const int SR = 44100;
    public const float SLOW_RATE = .25f;
    readonly Dictionary<string, AudioClip> cache = new Dictionary<string, AudioClip>();

    public static readonly string[] Names = { "form", "freeze", "whoosh1", "whoosh2", "whoosh3", "gunshot", "ping", "charge", "launch", "heavy", "heal", "boom", "shatter" };

    public AudioClip Get(string name, bool slow = false)
    {
        string key = name + (slow ? "_slow" : "");
        if (cache.TryGetValue(key, out var c) && c) return c;
        c = Build(name, slow ? SLOW_RATE : 1f); c.name = "MirrorDeflectSfx_" + key; cache[key] = c; return c;
    }

    /// <summary>预先合成全部音效（可在加载时调用，避免第一次释放时卡顿）。</summary>
    public void Warmup(bool slow = false) { foreach (var n in Names) Get(n, slow); }

    /// <summary>直接取合成好的采样（测试 / 导出用），已做主增益与软限幅。</summary>
    public static float[] Synthesize(string name, bool slow = false) => Render(name, slow ? SLOW_RATE : 1f);

    public void Dispose() { foreach (var clip in cache.Values) if (clip) Object.Destroy(clip); cache.Clear(); }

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
    // tremOsc(f, t, dur, peak, rate)：正弦 f，增益 = env(t, 0.3·dur, peak, 0.7·dur) + 0.5·peak·sin(2π·rate·x)，t + dur + 0.1 停止
    static void TremOsc(Buf b, float f, float t, float dur, float peak, float rate)
    {
        int s0 = Mathf.Max(0, (int)(t * SR)), s1 = (int)((t + dur + .1f) * SR);
        b.Ensure(s1);
        for (int s = s0; s < s1; s++)
        {
            float x = s / (float)SR - t;
            float g = Env(x, dur * .3f, peak, dur * .7f) + peak * .5f * Mathf.Sin(2 * Mathf.PI * rate * x);
            g *= Mathf.Clamp01((s1 - s) / (SR * .005f));   // 停止前 5 ms 淡出（WebAudio 是硬停止，这里去掉末尾的"咔"声）
            b.d[s] += Mathf.Sin(2 * Mathf.PI * f * x) * g;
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
    // 玻璃泛音（网页 glassTone）：近谐分音 1 / 2.02 / 3.03 / 4.1，每个分音两只略失谐的正弦 → 轻微拍频；衰减 ∝ 1/√倍频
    static readonly float[,] GLASS = { { 1, 1 }, { 2.02f, .45f }, { 3.03f, .22f }, { 4.1f, .12f } };
    static void GlassTone(Buf b, float t, float f, float peak, float decay)
    {
        for (int i = 0; i < GLASS.GetLength(0); i++)
        {
            float r = GLASS[i, 0], a = GLASS[i, 1], sq = Mathf.Sqrt(r);
            Osc(b, W.Sine, f * r, f * r * .999f, t, decay / sq, peak * a, .003f);
            Osc(b, W.Sine, f * r * 1.003f, f * r, t, decay * .8f / sq, peak * a * .4f, .003f);
        }
    }
    // whoosh(lo, hi, dur, peak)：带通噪声上扫（起音 = dur / 2）+ 后半段回落
    static void Whoosh(Buf b, float lo, float hi, float dur, float peak, float r)
    {
        Noise(b, 0, dur / r, peak, F.Band, lo, hi, 1.3f, dur * .5f / r);
        Noise(b, dur * .5f / r, dur * .7f / r, peak * .45f, F.Band, hi, lo * .7f, 1.2f, .01f);
    }

    // r = 1 为原速；慢放时 r = 0.25：起始时刻 / 时长 ÷ r（网页版 form(r) / freeze(r) 的做法），极短瞬态不拉长
    static float[] Render(string name, float r)
    {
        int seed = 41; foreach (char ch in name) seed = seed * 31 + ch;          // 稳定的种子：同名音效每次合成一致
        var b = new Buf(seed & 0x7fffffff);
        switch (name)
        {
            case "form":         // 银线画出 + 玻璃风铃颤音（网页 form(r)）
                {
                    float[] fs = { 1568, 2093, 2637, 3136, 3951 };
                    for (int i = 0; i < fs.Length; i++) TremOsc(b, fs[i] * b.R(.997f, 1.003f), i * .07f / r, .9f / r, .028f, 9 + i * 2);
                    Noise(b, 0, .5f / r, .05f, F.Band, 3000, 8000, 3, .15f / r);
                }
                break;
            case "freeze":       // 冻结细碎咔嚓 + 定音（网页 freeze(r)）
                for (int i = 0; i < 14; i++) Noise(b, b.R(0, .38f) / r, .015f, b.R(.04f, .1f), F.High, 5000, 5000, 1, .001f);
                GlassTone(b, .37f / r, 1760, .09f, 1.4f);
                GlassTone(b, .39f / r, 2637, .05f, 1.1f);
                break;
            case "whoosh1": Whoosh(b, 500, 1700, .28f, .22f, r); break;
            case "whoosh2": Whoosh(b, 350, 1300, .3f, .26f, r); break;
            case "whoosh3": Whoosh(b, 300, 1100, .35f, .16f, r); break;
            case "gunshot":
                Noise(b, 0, .02f, .7f, F.High, 2000, 2000, 1, .001f);
                Noise(b, 0, .22f / r, .6f, F.Low, 4000, 300, 1, .002f);
                Osc(b, W.Sine, 150, 45, 0, .25f / r, .6f, .002f);
                Noise(b, .03f / r, .5f / r, .08f, F.Band, 900, 400, 1, .02f);
                break;
            case "ping":         // 叮 + 跳弹呼啸
                Noise(b, 0, .012f, .5f, F.High, 6000, 6000, 1, .001f);
                GlassTone(b, 0, 3150, .16f, .55f / r);
                Osc(b, W.Sine, 4400, 4300, 0, .12f / r, .06f, .001f);
                Osc(b, W.Sine, 2900, 700, .03f / r, .42f / r, .09f, .01f);
                Osc(b, W.Tri, 2950, 760, .03f / r, .4f / r, .04f, .01f);
                break;
            case "charge":
                Osc(b, W.Saw, 70, 150, 0, .62f / r, .1f, .3f / r);
                Osc(b, W.Sine, 140, 300, 0, .62f / r, .12f, .3f / r);
                Noise(b, 0, .6f / r, .08f, F.Band, 300, 1400, 4, .4f / r);
                break;
            case "launch":
                Osc(b, W.Sine, 120, 40, 0, .4f / r, .55f, .005f);
                Noise(b, 0, .35f / r, .3f, F.Low, 1500, 200, 1, .005f);
                Noise(b, .05f / r, .5f / r, .12f, F.Band, 600, 300, 2, .05f / r);
                break;
            case "heavy":        // 重击 + 玻璃受压吱声 + 裂响
                Osc(b, W.Sine, 110, 38, 0, .5f / r, .9f, .002f);
                Noise(b, 0, .2f / r, .5f, F.Low, 2500, 180, 1, .002f);
                GlassTone(b, 0, 1180, .12f, .9f / r);
                Osc(b, W.Saw, 920, 1380, .02f / r, .32f / r, .05f, .03f / r);
                Osc(b, W.Square, 1240, 1010, .05f / r, .28f / r, .025f, .03f / r);
                Noise(b, .02f / r, .35f / r, .12f, F.Band, 2600, 4200, 14, .03f / r);   // 吱——
                Noise(b, .01f / r, .05f, .55f, F.High, 3500, 3500, .8f, .001f);         // 裂
                for (int i = 0; i < 10; i++) Noise(b, (.02f + b.R(0, .14f)) / r, .012f, b.R(.08f, .2f), F.High, 6000, 6000, 1, .001f);
                break;
            case "heal":
                {
                    float[] fs = { 2349, 2794, 3520, 4186 };
                    for (int i = 0; i < fs.Length; i++) GlassTone(b, i * .09f / r, fs[i], .03f, .5f / r);
                }
                break;
            case "boom":         // 远处爆炸（闷、低通），网页版整体延迟 0.06 s
                {
                    float t = .06f / r;
                    Osc(b, W.Sine, 75, 28, t, .9f / r, .7f, .01f);
                    Noise(b, t, .9f / r, .5f, F.Low, 700, 70, .8f, .01f);
                    Noise(b, t + .02f / r, .3f / r, .12f, F.Band, 900, 300, 1, .01f);
                    for (int i = 0; i < 8; i++) Noise(b, t + (.25f + b.R(0, .6f)) / r, .02f, b.R(.02f, .05f), F.Band, 2500, 2500, 2, .002f);
                }
                break;
            case "shatter":      // 嗖 + 玻璃碎响叮铃
                Noise(b, 0, .25f / r, .2f, F.Band, 1500, 5000, 1.5f, .1f / r);
                for (int i = 0; i < 16; i++) GlassTone(b, (.3f + b.R(0, .45f)) / r, b.R(2600, 6200), b.R(.012f, .03f), b.R(.2f, .45f) / r);
                Noise(b, .3f / r, .4f / r, .07f, F.High, 6000, 9000, 1, .01f);
                break;
            default:
                Debug.LogWarning("[MirrorDeflectSfx] 未知音效名：" + name);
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
