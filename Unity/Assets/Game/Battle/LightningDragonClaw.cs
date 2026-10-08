using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;


namespace YuanQi3D.Battle
{
// Explicit visual clock and owned resources; original bytes are archived in Reference/VFX.
public sealed class LightningDragonClaw : MonoBehaviour
{
    public const float Lifetime = 3f, HitTime = .62f;
    public float effectScale = .75f;
    public float Elapsed { get; private set; }
    public bool HasStruck { get; private set; }
    public bool HasImpacted { get; private set; }
    public Vector3 GroundPoint { get; private set; }
    public Transform ClawRoot => fx != null ? fx.root : null;
    public float SwingAngle => EvaluateSwing(Elapsed);
    public IReadOnlyList<string> PlayedSounds => playedSounds;
    readonly List<string> playedSounds = new List<string>();
    readonly LightningClawSfx clips = new LightningClawSfx();
    Transform view, worldRoot;
    bool showImpact;

    public static LightningDragonClaw Spawn(Transform owner, Vector3 point, Vector3 direction,
        bool impact, Transform viewpoint)
    {
        var go = new GameObject("LightningDragonClaw");
        go.transform.SetParent(owner, false);
        try
        {
            var effect = go.AddComponent<LightningDragonClaw>();
            effect.showImpact = impact; effect.view = viewpoint;
            effect.Initialize();
            effect.Cast(point, direction);
            return effect;
        }
        catch { Destroy(go); throw; }
    }

    public static float EvaluateSwing(float t)
    {
        if (t < .3f) return .35f * EaseOut(Seg(t, 0, .3f));
        if (t < .5f) return .35f + .55f * EaseOut(Seg(t, .3f, .5f));
        if (t < HitTime) { float k = Seg(t, .5f, HitTime); return .9f * (1 - k * k); }
        return Mathf.Sin((t - HitTime) * 40) * .03f * (1 - Seg(t, HitTime, HitTime + .3f));
    }

    [Header("时间线（秒）")]
    [Tooltip("天雷劈落、爪身电弧加粗的时长")] public float skyBoltEnd = .16f;
    [Tooltip("开始上抬蓄势")] public float raiseStart = .3f;
    [Tooltip("蓄势结束、开始猛挥")] public float tUp = .5f;
    [Tooltip("爪尖扣地（落雷）")] public float tHit = .62f;
    [Tooltip("回拖结束（爪痕撕满）")] public float tDragEnd = .78f;
    [Tooltip("开始碎成电火花")] public float dissolveStart = 1.1f;
    [Tooltip("电火花散尽")] public float dissolveEnd = 1.5f;
    [Tooltip("地面残留电弧持续时间（从命中起算）")] public float groundArcLife = 2.0f;
    public float gashFadeStart = 2.2f;
    public float gashFadeEnd = 2.9f;
    public float tEnd = 3.0f;
    [Tooltip("爪身电弧形状重生间隔")] public float arcRegen = .045f;
    [Tooltip("地面电弧形状重生间隔")] public float groundArcRegen = .05f;

    [Header("电弧")]
    [Tooltip("电弧芯颜色。默认值已按网页版实际显示换算（网页 ShaderMaterial 未做色彩空间转换，#f2ecff 显示为 #e2d6ff）")]
    public Color arcCoreColor = new Color32(0xe2, 0xd6, 0xff, 255);
    [Tooltip("电弧外晕颜色（网页 #7f72ff 实际显示为 #362bff）")]
    public Color arcGlowColor = new Color32(0x36, 0x2b, 0xff, 255);
    public float coreWidth = .03f, glowWidth = .13f;
    public float skyCoreWidth = .05f, skyGlowWidth = .22f;
    public float groundCoreWidth = .02f, groundGlowWidth = .09f;
    [Range(0, 1)] public float glowOpacity = .5f;
    [Range(0, 1)] public float groundGlowOpacity = .45f;
    [Tooltip("亮光沿电弧奔流的速度")] public float flowSpeed = 3f;

    [Header("颜色")]
    public Color sparkColor = new Color32(0xd9, 0xd2, 0xff, 255);
    public Color moteColor = new Color32(0x7f, 0x72, 0xff, 255);
    public Color dissolveColor = new Color32(0x8f, 0x86, 0xff, 255);
    public Color flashColor = new Color32(0xf4, 0xf0, 0xff, 255);
    public Color shockRingColor = new Color32(0x9d, 0x92, 0xff, 255);
    public Color dustColor = new Color32(0x8f, 0x8a, 0x99, 255);
    public Color rockColor = new Color32(0x4a, 0x46, 0x50, 255);
    public Color trailTipColor = new Color(.92f, .9f, 1f, 1f);
    public Color trailBaseColor = new Color(.42f, .38f, 1f, 1f);
    [Tooltip("爪痕电光芯外圈（运行前修改有效）")] public Color gashGlowOuter = new Color(120 / 255f, 110 / 255f, 1f, .45f);
    [Tooltip("爪痕电光芯中心（运行前修改有效）")] public Color gashGlowCore = new Color(225 / 255f, 220 / 255f, 1f, 1f);

    [Header("音效")]
    public bool sound = true;
    [Range(0, 1)] public float volume = .8f;
    [Range(0, 1)] public float spatialBlend = 0f;

    Shader arcShader, unlitShader, litShader;

    // ---------------- 常量（与网页一致） ----------------
    static readonly Vector3 PALM = new Vector3(-.53f, 1.2f, 0f);
    static readonly Vector3 PIV = new Vector3(-1.07f, 1.46f, 0f);   // 腕部最左端支点（爪子本地坐标）
    static readonly float[] LANES = { -.48f, -.16f, .16f, .48f };   // 网页四道爪痕 z；Unity 中取反
    const float GASH_LEN = .6f;
    const int TRAIL_N = 26, CLAW_MAX_PTS = 2400, GROUND_MAX_PTS = 1200;
    static float LZ(int i) => -LANES[i];                           // 第 i 根爪指 / 爪痕在 Unity 中的 z

    static readonly int ID_BaseColor = Shader.PropertyToID("_BaseColor"), ID_Color = Shader.PropertyToID("_Color"),
        ID_Opacity = Shader.PropertyToID("_Opacity"), ID_TimeS = Shader.PropertyToID("_TimeS"), ID_Flow = Shader.PropertyToID("_Flow");

    // ---------------- 骨架（看不见，只用来拉电弧） ----------------
    class Skeleton
    {
        public Matrix4x4 claw, thumb;
        public Matrix4x4[] finger = new Matrix4x4[4], joint = new Matrix4x4[4], talon = new Matrix4x4[4];
        public Vector3[] tips = new Vector3[4];
        public Vector3 P(float x, float y, float z) => claw.MultiplyPoint3x4(new Vector3(x, y, -z));   // 爪子本地坐标（填网页原值，z 自动取反）
    }
    static float FingerL1(int i) => (i == 0 || i == 3) ? .26f : .32f;
    static float FingerL2(int i) => (i == 0 || i == 3) ? .22f : .27f;
    static float FingerTL(int i) => (i == 0 || i == 3) ? .5f : .6f;
    static float FingerR(int i) => (i == 0 || i == 3) ? .085f : .095f;

    class Trail { public GameObject go; public Mesh mesh; public Vector3[] v; public Color[] c; public List<Vector3[]> pts = new List<Vector3[]>(); }
    class Fx
    {
        public Transform root; public Skeleton sk = new Skeleton();
        public Ribbon core, glow, gCore, gGlow;
        public Renderer gash, gashGlow, ring; public Trail[] trails = new Trail[4];
        public List<List<Vector3>> clawPaths = new List<List<Vector3>>(), groundPaths = new List<List<Vector3>>();
        public float t, lastRev, regen = -1, gRegen = -1;
        public bool hit, clawShow, groundShow;
        public float clawCoreW, clawGlowW, clawOp, groundOp;
        public HashSet<string> flags = new HashSet<string>();
        public bool Once(string k) => flags.Add(k);
    }
    class Shard { public Transform tr; public Renderer r; public Vector3 vel, spin; public float life, t; }

    Fx fx; Billboards parts; readonly List<Shard> shards = new List<Shard>(); MaterialPropertyBlock mpb;
    Mesh quadMesh, flatQuad, gashMesh, chunkMesh; Texture2D softTex, ringTex, gashTex, gashGlowTex;
    Material clawCoreMat, clawGlowMat, groundCoreMat, groundGlowMat, trailMat, gashMat, gashGlowMat, ringMat, rockMat;
    AudioSource sfx; readonly System.Random rng = new System.Random();
    float arcTime, emitAcc;

    // ================================================================
    void Initialize()
    {
        mpb = new MaterialPropertyBlock();
        worldRoot = new GameObject("Lightning claw world resources").transform;
        arcShader = Template("Arc"); unlitShader = Template("Particles"); litShader = Template("Rock");
        BuildTextures(); BuildMeshes(); BuildMaterials();
        parts = new Billboards(unlitShader, softTex, quadMesh, worldRoot);
        sfx = gameObject.AddComponent<AudioSource>(); sfx.playOnAwake = false; sfx.spatialBlend = spatialBlend;
        foreach (var name in new[] { "form", "whoosh", "thunder", "rip", "fade", "crackle0", "crackle1", "crackle2", "crackle3" }) clips.Get(name);
    }
    static Shader Template(string name)
    {
        var material = Resources.Load<Material>("YuanQi/Battle/VFX/LightningDragonClaw/" + name);
        if (!material || !material.shader) throw new System.InvalidOperationException("Missing lightning claw template: " + name);
        return material.shader;
    }
    void OnDestroy()
    {
        if (sfx) sfx.Stop();
        clips.Dispose();
        if (fx != null) Cleanup(fx);
        parts?.Dispose();
        foreach (var s in shards) if (s.tr) Destroy(s.tr.gameObject);
        shards.Clear();
        foreach (var o in new Object[] { quadMesh, flatQuad, gashMesh, chunkMesh, softTex, ringTex, gashTex, gashGlowTex,
                 clawCoreMat, clawGlowMat, groundCoreMat, groundGlowMat, trailMat, gashMat, gashGlowMat, ringMat, rockMat }) if (o) Destroy(o);
        if (worldRoot) Destroy(worldRoot.gameObject);
    }


    // ================================================================
    void Cast(Vector3 worldPoint, Vector3 direction)
    {
        GroundPoint = worldPoint;
        direction.y = 0;
        if (direction.sqrMagnitude < .001f) direction = Vector3.forward;
        var f = new Fx();
        f.root = new GameObject("LightningDragonClaw_FX").transform;
        f.root.SetParent(worldRoot, false);
        f.root.SetPositionAndRotation(worldPoint, Quaternion.LookRotation(Vector3.Cross(direction.normalized, Vector3.up), Vector3.up));
        f.root.localScale = Vector3.one * effectScale;

        f.core = new Ribbon("ClawArcCore", f.root, clawCoreMat, CLAW_MAX_PTS);
        f.glow = new Ribbon("ClawArcGlow", f.root, clawGlowMat, CLAW_MAX_PTS);
        f.gCore = new Ribbon("GroundArcCore", f.root, groundCoreMat, GROUND_MAX_PTS);
        f.gGlow = new Ribbon("GroundArcGlow", f.root, groundGlowMat, GROUND_MAX_PTS);

        // 焦黑爪痕（普通混合）+ 电光芯（加色）：锚点在右端（爪尖落点），向掌心方向撕开
        f.gash = MakeDecal("Gash", gashMesh, gashMat, f.root, new Vector3(.12f, .012f, 0));
        f.gashGlow = MakeDecal("GashGlow", gashMesh, gashGlowMat, f.root, new Vector3(.12f, .016f, 0));
        f.gash.transform.localScale = f.gashGlow.transform.localScale = new Vector3(.001f, 1, 2f);
        f.ring = MakeDecal("ShockRing", flatQuad, ringMat, f.root, new Vector3(0, .03f, 0));
        SetTint(f.gash, Color.white, 0); SetTint(f.gashGlow, Color.white, 0); SetTint(f.ring, shockRingColor, 0);
        for (int i = 0; i < 4; i++) f.trails[i] = MakeTrail();

        fx = f;
        Play("form");
        UpdateFx(0);
    }

    // ================================================================
    // Supplied by the actor after its Animator pose. Pause, slow motion and frozen worlds share this clock.
    public void Evaluate(float elapsed)
    {
        float next = Mathf.Max(Elapsed, elapsed), dt = next - Elapsed;
        Elapsed = next;
        if (dt <= 0) return;
        parts.scale = effectScale;
        emitAcc += dt * 60f;
        int frames = Mathf.FloorToInt(emitAcc); emitAcc -= frames;
        arcTime = Elapsed;
        UpdateFx(dt, frames);
        parts.Update(dt, view);
        UpdateShards(dt);
    }

    // 电弧带在相机移动之后再朝向相机
    void LateUpdate()
    {
        foreach (var (m, c) in new[] { (clawCoreMat, arcCoreColor), (clawGlowMat, arcGlowColor), (groundCoreMat, arcCoreColor), (groundGlowMat, arcGlowColor) })
        { if (!m) continue; m.SetColor(ID_Color, c); m.SetFloat(ID_TimeS, arcTime); m.SetFloat(ID_Flow, flowSpeed); }
        if (fx == null) return;
        Vector3 camLocal = view ? fx.root.InverseTransformPoint(view.position) : new Vector3(5f, 3.6f, -6f);
        if (fx.clawShow) { fx.core.Set(fx.clawPaths, fx.clawCoreW, camLocal, fx.clawOp); fx.glow.Set(fx.clawPaths, fx.clawGlowW, camLocal, glowOpacity * fx.clawOp); }
        else { fx.core.Hide(); fx.glow.Hide(); }
        if (fx.groundShow) { fx.gCore.Set(fx.groundPaths, groundCoreWidth, camLocal, fx.groundOp); fx.gGlow.Set(fx.groundPaths, groundGlowWidth, camLocal, groundGlowOpacity * fx.groundOp); }
        else { fx.gCore.Hide(); fx.gGlow.Hide(); }
    }

    void UpdateFx(float dt, int frames = 1)
    {
        if (fx == null) return;
        var f = fx; f.t += dt; float t = f.t; var sk = f.sk;
        if (t > tUp - .02f && f.Once("whoosh")) Play("whoosh");
        if (showImpact && t > tHit + .02f && f.Once("rip")) Play("rip");
        if (t > dissolveStart && f.Once("fade")) Play("fade");

        // ---- 姿态：支点固定；凝成时缩放淡入，消散时略放大 ----
        float sc = (.3f + .7f * EaseOut(Seg(t, 0, raiseStart))) * (1 + .15f * Seg(t, dissolveStart, dissolveEnd));
        float op = Seg(t, .03f, .22f) * (1 - Seg(t, dissolveStart, dissolveStart + .35f));
        float az = EvaluateSwing(t);
        float rz;
        if (t < tUp) rz = .75f + .3f * EaseOut(Seg(t, .1f, tUp));
        else if (t < tHit) { float k = Seg(t, tUp, tHit); rz = 1.05f - .3f * k * k; }
        else rz = .75f - .32f * EaseOut(Seg(t, tHit, tDragEnd));
        // 指节弯曲：张开时伸直，扣地回拖时攥紧
        float curl = t < tUp ? .3f - .2f * EaseOut(Seg(t, .1f, tUp)) : t < tHit ? .1f + .15f * Seg(t, tUp, tHit) : .25f + .35f * EaseOut(Seg(t, tHit, tDragEnd));
        PoseSkeleton(sk, az, sc, rz, curl, t);
        Vector3[] tips = sk.tips;

        // ---- 爪尖电光拖尾：猛挥段生成 ----
        bool alive = t > tUp - .03f && t < tDragEnd + .02f;
        for (int i = 0; i < 4; i++)
        {
            Vector3 tw = f.root.TransformPoint(tips[i]), bw = f.root.TransformPoint(sk.talon[i].MultiplyPoint3x4(Vector3.zero));
            UpdateTrail(f.trails[i], tw, Vector3.Lerp(tw, bw, .45f), alive);
        }

        // ---- 爪身电弧（天雷 + 骨架电弧），每 arcRegen 秒重生一次形状 ----
        float clawHide = dissolveStart + .35f;
        if (t < clawHide && t - f.regen > arcRegen)
        {
            f.regen = t; f.clawPaths = BuildClawPaths(sk, t);
            if (t > .1f && Rnd01() < .35f) Play("crackle");
        }
        f.clawShow = t < clawHide;
        if (f.clawShow)
        {
            bool sky = t < skyBoltEnd;
            f.clawOp = (sky ? 1 : op) * (Rnd01() < .2f ? .35f : 1);
            f.clawCoreW = sky ? skyCoreWidth : coreWidth; f.clawGlowW = sky ? skyGlowWidth : glowWidth;
        }
        for (int fr = 0; fr < frames; fr++)
        {
            // 电弧周围的电光点，给爪形一点体积
            if (t < dissolveStart && f.clawPaths.Count > 0)
                for (int i = 0; i < 4; i++)
                {
                    var pa = f.clawPaths[RndI(f.clawPaths.Count)]; var pt = pa[RndI(pa.Count)];
                    Mote(f, pt, new Vector3(Rnd(-.2f, .2f), Rnd(-.2f, .2f), Rnd(-.2f, .2f)), Rnd(.1f, .22f), .1f, .03f, moteColor, .5f * op, 0, 2);
                }
            if (t < raiseStart)
                for (int i = 0; i < 3; i++)
                    Mote(f, sk.P(Rnd(-1, .8f), Rnd(-.6f, 1.4f), Rnd(-.6f, .6f)), new Vector3(Rnd(-.3f, .3f), Rnd(-.3f, .3f), Rnd(-.3f, .3f)), Rnd(.15f, .3f), .07f, .02f, sparkColor, .9f, 0, 2);
            if (alive && t > tUp)
                foreach (var tp in tips) Mote(f, tp, new Vector3(Rnd(-.5f, .5f), Rnd(0, .8f), Rnd(-.5f, .5f)), Rnd(.15f, .3f), .06f, .015f, sparkColor, 1, 4, 1);
        }

        // ---- 爪尖回拖撕开地面 ----
        float rev = showImpact ? EaseOut(Seg(t, tHit, tDragEnd)) : 0;
        var gs = new Vector3(Mathf.Max(.001f, rev * GASH_LEN), 1, 2f);
        f.gash.transform.localScale = gs; f.gashGlow.transform.localScale = gs;
        SetTint(f.gash, Color.white, !showImpact || t < tHit ? 0 : Mathf.Min(1, (t - tHit) * 14) * (1 - Seg(t, gashFadeStart, gashFadeEnd)));
        float glowA = !showImpact || t < tHit ? 0 : (1 - Seg(t, .9f, 2.4f) * .75f) * (1 - Seg(t, gashFadeStart, gashFadeStart + .5f));
        SetTint(f.gashGlow, Color.white, glowA * (Rnd01() < .15f ? .4f : 1));
        if (rev > f.lastRev)
        {
            float x = .12f - rev * GASH_LEN;
            for (int li = 0; li < 4; li++)
            {
                float z = LZ(li), zz = z * 1.43f;
                SpawnShard(f.root, new Vector3(x + Rnd(-.05f, .05f), .05f, zz + Rnd(-.05f, .05f)), new Vector3(Rnd(-.5f, 1.5f), Rnd(1.5f, 3.5f), Rnd(-.6f, .6f) + z), Rnd(.035f, .08f), Rnd(.8f, 1.3f));
                Mote(f, new Vector3(x, .05f, zz), new Vector3(Rnd(-1, 1.5f), Rnd(1, 3), Rnd(-.8f, .8f)), Rnd(.2f, .45f), .06f, .015f, sparkColor, 1, 6, 1);
                if (Rnd01() < .5f) Puff(f, new Vector3(x, .1f, zz), new Vector3(Rnd(0, .8f), Rnd(.3f, .8f), z * .6f), Rnd(.8f, 1.4f), .22f, .8f, dustColor, .5f, -.05f, 1.8f);
            }
            f.lastRev = rev;
        }

        // ---- 命中：落雷 ----
        if (t >= tHit) HasStruck = true;
        if (showImpact && t >= tHit && !f.hit)
        {
            f.hit = true; HasImpacted = true; Play("thunder");
            var hp = new Vector3(0, .1f, 0);
            Mote(f, hp + new Vector3(0, .3f, 0), Vector3.zero, .18f, 1.2f, 2.6f, flashColor, 1, 0, 0);   // 白闪
            for (int i = 0; i < 50; i++)
            {
                float a = Rnd(0, Mathf.PI * 2), sp = Rnd(2, 6);
                Mote(f, hp, new Vector3(Mathf.Cos(a) * sp, Rnd(1, 5), Mathf.Sin(a) * sp), Rnd(.3f, .7f), Rnd(.04f, .08f), .015f, Rnd01() < .5f ? Color.white : sparkColor, 1, 9, 1.2f);
            }
            for (int i = 0; i < 30; i++)
            {
                float a = Rnd(0, Mathf.PI * 2), sp = Rnd(1.2f, 3);
                Puff(f, new Vector3(Mathf.Cos(a) * .3f, .15f, Mathf.Sin(a) * .3f), new Vector3(Mathf.Cos(a) * sp + .5f, Rnd(.2f, .7f), Mathf.Sin(a) * sp), Rnd(1, 1.8f), Rnd(.35f, .6f), Rnd(1.3f, 2.2f), dustColor, .5f, -.05f, 1.8f);
            }
            for (int i = 0; i < 28; i++)
            {
                float a = Rnd(0, Mathf.PI * 2);
                SpawnShard(f.root, new Vector3(0, .1f, 0), new Vector3(Mathf.Cos(a) * Rnd(1, 3.5f) + .8f, Rnd(2, 5), Mathf.Sin(a) * Rnd(1, 3.5f)), Rnd(.05f, .13f), Rnd(1, 1.6f));
            }
        }
        float rt = Seg(t, tHit, tHit + .45f), rs = .6f + rt * 6;
        f.ring.transform.localScale = new Vector3(rs, 1, rs);
        SetTint(f.ring, shockRingColor, showImpact && t > tHit ? (1 - rt) * .9f : 0);

        // ---- 地面电弧：命中瞬间八道向外炸开，之后沿四道爪痕残留闪烁 ----
        float gk = showImpact ? t - tHit : -1;
        if (gk > 0 && gk < groundArcLife && t - f.gRegen > groundArcRegen)
        {
            f.gRegen = t; var P = new List<List<Vector3>>();
            if (gk < .35f)
                for (int i = 0; i < 8; i++)
                {
                    float a = i / 8f * Mathf.PI * 2 + Rnd(-.3f, .3f), L = Rnd(1.2f, 2.4f) * (.4f + gk * 2);
                    P.Add(ClampY(Jagged(new Vector3(0, .03f, 0), new Vector3(Mathf.Cos(a) * L, .03f, Mathf.Sin(a) * L), 4, .18f), .02f, .12f));
                }
            float len = rev * GASH_LEN;
            for (int li = 0; li < 4; li++)
                if (Rnd01() < (gk < .5f ? .9f : .45f * (1 - Seg(gk, .5f, groundArcLife))))
                {
                    float zz = LZ(li) * 1.43f, x0 = .12f, x1 = .12f - len * Rnd(.6f, 1);
                    P.Add(ClampY(Jagged(new Vector3(x0, .04f, zz), new Vector3(x1, .04f, zz), 3, .12f), .02f, .16f));
                }
            f.groundPaths = P;
            if (gk > .5f && P.Count > 0 && Rnd01() < .5f) Play("crackle");
            if (gk > .3f && P.Count > 0)
            {
                var lp = P[RndI(P.Count)]; var pt = lp[RndI(lp.Count)];
                Mote(f, pt, new Vector3(Rnd(-.4f, .4f), Rnd(.5f, 1.5f), Rnd(-.4f, .4f)), Rnd(.15f, .3f), .05f, .01f, sparkColor, 1, 5, 1);
            }
        }
        f.groundShow = gk > 0 && gk < groundArcLife;
        if (f.groundShow) f.groundOp = (1 - Seg(gk, groundArcLife - .4f, groundArcLife)) * (Rnd01() < .25f ? .3f : 1);

        // ---- 散成电火花 ----
        if (t > dissolveStart && t < dissolveEnd)
            for (int fr = 0; fr < frames; fr++)
                for (int i = 0; i < 6; i++)
                    Mote(f, sk.P(Rnd(-.8f, 1), Rnd(-1, .8f), Rnd(-.6f, .6f)), new Vector3(Rnd(-.6f, .6f), Rnd(-.2f, .9f), Rnd(-.6f, .6f)), Rnd(.3f, .7f), .07f, .015f, Rnd01() < .5f ? sparkColor : dissolveColor, 1, 1.5f, 1.5f);

        if (t > tEnd) { Cleanup(f); fx = null; }
    }

    void Cleanup(Fx f)
    {
        foreach (var rb in new[] { f.core, f.glow, f.gCore, f.gGlow }) rb?.Dispose();
        foreach (var tr in f.trails) if (tr != null) { if (tr.mesh) Destroy(tr.mesh); if (tr.go) Destroy(tr.go); }
        if (f.root) Destroy(f.root.gameObject);
    }

    // ================================================================
    // 骨架：前臂/掌 = claw 矩阵；四根爪指 指根 f → 中关节 j → 钩爪 tg；后侧悬爪 th。全部在特效根节点本地坐标里计算。
    static Quaternion Rz(float rad) => Quaternion.Euler(0, 0, rad * Mathf.Rad2Deg);
    static void PoseSkeleton(Skeleton sk, float az, float sc, float rz, float curl, float t)
    {
        sk.claw = Matrix4x4.TRS(PALM + PIV, Rz(az), Vector3.one * sc) * Matrix4x4.Translate(-PIV);
        for (int i = 0; i < 4; i++)
        {
            float z = LZ(i);
            float zr = rz + (i % 2 == 1 ? .04f : -.04f) * Mathf.Sin(t * 9);
            // 网页 rotation.set(z*-.35, 0, zr)（XYZ 顺序 = Rx·Rz）；Unity Euler(x,0,z) 也是 Rx·Rz
            sk.finger[i] = sk.claw * Matrix4x4.TRS(new Vector3(.38f, -.12f, z * 1.15f), Quaternion.Euler(z * -.35f * Mathf.Rad2Deg, 0, zr * Mathf.Rad2Deg), Vector3.one);
            sk.joint[i] = sk.finger[i] * Matrix4x4.TRS(new Vector3(0, -FingerL1(i), 0), Rz(-curl), Vector3.one);
            sk.talon[i] = sk.joint[i] * Matrix4x4.TRS(new Vector3(0, -FingerL2(i), 0), Rz(-curl * .8f), Vector3.one);
            sk.tips[i] = sk.talon[i].MultiplyPoint3x4(TalonPoint(FingerTL(i), 1f, 0));
        }
        // 后侧悬爪：网页 position(-.38,-.1,-.42) rotation(.3,0,-.9)，z 取反后 x 旋转也取反
        sk.thumb = sk.claw * Matrix4x4.TRS(new Vector3(-.38f, -.1f, .42f), Quaternion.Euler(-.3f * Mathf.Rad2Deg, 0, -.9f * Mathf.Rad2Deg), Vector3.one);
    }
    // 钩爪弧线上的点（钩爪本地坐标）：k = 0 根部 … 1 爪尖，w = 横向偏移
    static Vector3 TalonPoint(float TL, float k, float w)
    {
        const float a = -1.4f; float r = TL / a, ak = a * k;
        return new Vector3(r - r * Mathf.Cos(ak) + w, -r * Mathf.Sin(ak), 0);
    }

    // 纯电弧龙爪：沿骨架拉出多股电弧，股与股之间的空隙勾出前臂、掌、爪指、钩爪的轮廓
    List<List<Vector3>> BuildClawPaths(Skeleton sk, float t)
    {
        var P = new List<List<Vector3>>();
        Vector3 palmW = sk.P(0, 0, 0), wristW = sk.P(-1.0f, 1.4f, 0);
        // 天雷：从左上方劈到腕部，带两道分叉
        if (t < skyBoltEnd)
        {
            var main = Jagged(new Vector3(-3.2f, 7.5f, 1.2f), wristW, 5, .2f); P.Add(main);
            for (int i = 0; i < 2; i++)
            {
                var s = main[Mathf.Min(main.Count - 1, 4 + RndI(20))];
                P.Add(Jagged(s, s + new Vector3(Rnd(-.8f, .8f), Rnd(-1.4f, -.4f), Rnd(-.8f, .8f)), 3, .3f));
            }
        }
        // 前臂：五股电弧沿外壁从腕到掌（后两股各有 30% 概率缺席），越近掌越粗
        float A0 = -1.07f, A1 = 1.46f, B0 = -.12f, B1 = .02f, nx = .84f, ny = .54f;
        int[,] strands = { { 1, 0 }, { -1, 0 }, { 0, 0 }, { 0, 1 }, { 0, -1 } };
        for (int si = 0; si < 5; si++)
        {
            if (si > 2 && Rnd01() < .3f) continue;
            int u = strands[si, 0], w = strands[si, 1];
            var pts = new List<Vector3>();
            for (int k = 0; k <= 5; k++)
            {
                float q = k / 5f, r = (.24f + .12f * Mathf.Min(1, q * 1.4f)) * (q > .85f ? .55f : 1) * Rnd(.85f, 1.1f);
                pts.Add(sk.P(A0 + (B0 - A0) * q + nx * r * u, A1 + (B1 - A1) * q + ny * r * u, r * w));
            }
            var path = Chain(pts, .1f); P.Add(path); if (si == 0) Fork(P, path, 1, .25f);
        }
        // 背脊电刺：前臂背侧几道短电弧向外翘
        for (int k = 0; k < 6; k++)
        {
            if (Rnd01() < .35f) continue;
            float q = .1f + k * .15f, r = .26f + .12f * q, bx = A0 + (B0 - A0) * q + nx * r, by = A1 + (B1 - A1) * q + ny * r;
            P.Add(Jagged(sk.P(bx, by, 0), sk.P(bx + nx * .28f - .12f, by + ny * .28f + .1f, 0), 2, .25f));
        }
        // 掌：从掌根散到四个指根，外加一圈掌缘
        var kn = new Vector3[4];
        for (int i = 0; i < 4; i++) kn[i] = sk.finger[i].MultiplyPoint3x4(Vector3.zero);
        foreach (var k in kn) P.Add(Chain(new List<Vector3> { sk.P(-.4f, .1f, 0), palmW, k }, .12f));
        P.Add(Chain(new List<Vector3> { sk.P(-.35f, .05f, -.5f), kn[0], kn[1], kn[2], kn[3], sk.P(-.35f, .05f, .5f) }, .1f));
        // 四根爪指：两股电弧 指根 → 中关节 → 爪鞘 → 沿钩爪弧线 → 爪尖
        for (int i = 0; i < 4; i++)
        {
            float TL = FingerTL(i), rr = FingerR(i) * 1.1f;
            for (int sI = 0; sI < 2; sI++)
            {
                if (sI == 1 && Rnd01() < .25f) continue;
                float o = sI == 1 ? -rr : rr;
                var pts = new List<Vector3> {
                    sk.finger[i].MultiplyPoint3x4(new Vector3(o, 0, 0)),
                    sk.joint[i].MultiplyPoint3x4(new Vector3(o * .9f, 0, 0)),
                    sk.talon[i].MultiplyPoint3x4(new Vector3(o * .8f, 0, 0)) };
                for (int k = 1; k <= 4; k++) pts.Add(sk.talon[i].MultiplyPoint3x4(TalonPoint(TL, k / 4f, o * .7f * (1 - k / 4f))));
                pts[pts.Count - 1] = sk.tips[i];
                var path = Chain(pts, .1f); P.Add(path); if (sI == 0 && Rnd01() < .5f) Fork(P, path, 1, .15f);
            }
        }
        // 后侧悬爪
        P.Add(Chain(new List<Vector3> { palmW, sk.thumb.MultiplyPoint3x4(Vector3.zero), sk.thumb.MultiplyPoint3x4(new Vector3(0, -.2f, 0)), sk.thumb.MultiplyPoint3x4(new Vector3(.12f, -.48f, 0)) }, .12f));
        // 扣地后：爪尖导电入地
        if (showImpact && t > tHit && t < dissolveStart)
            foreach (var tp in sk.tips) P.Add(Jagged(tp, new Vector3(tp.x + Rnd(-.3f, .1f), 0, tp.z + Rnd(-.15f, .15f)), 2, .3f));
        return P;
    }

    // 中点位移锯齿折线（网页 jagged）：每层把每段中点随机推开 L*rough，rough 每层 ×0.62
    List<Vector3> Jagged(Vector3 a, Vector3 b, int depth, float rough)
    {
        var pts = new List<Vector3> { a, b };
        for (int d = 0; d < depth; d++)
        {
            var np = new List<Vector3>(pts.Count * 2) { pts[0] };
            for (int i = 1; i < pts.Count; i++)
            {
                Vector3 p = pts[i - 1], q = pts[i]; float L = Vector3.Distance(p, q);
                np.Add((p + q) * .5f + new Vector3(Rnd(-1, 1), Rnd(-1, 1), Rnd(-1, 1)) * (L * rough)); np.Add(q);
            }
            pts = np; rough *= .62f;
        }
        return pts;
    }
    List<Vector3> Chain(List<Vector3> pts, float rough)
    {
        var o = new List<Vector3> { pts[0] };
        for (int k = 1; k < pts.Count; k++) { var j = Jagged(pts[k - 1], pts[k], 2, rough); j.RemoveAt(0); o.AddRange(j); }
        return o;
    }
    void Fork(List<List<Vector3>> P, List<Vector3> path, int n, float len)
    {
        if (path.Count < 3) return;
        for (int k = 0; k < n; k++)
        {
            var s0 = path[1 + RndI(path.Count - 2)];
            var dir = new Vector3(Rnd(-1, 1), Rnd(-1, 1), Rnd(-1, 1)).normalized;
            P.Add(Jagged(s0, s0 + dir * (len * Rnd(.5f, 1)), 2, .35f));
        }
    }
    static List<Vector3> ClampY(List<Vector3> pts, float lo, float hi)
    {
        for (int i = 0; i < pts.Count; i++) { var p = pts[i]; p.y = Mathf.Max(lo, Mathf.Min(p.y, hi)); pts[i] = p; }
        return pts;
    }

    // ================================================================
    // 粒子（坐标都是特效根节点本地坐标）
    void Mote(Fx f, Vector3 local, Vector3 vel, float life, float s0, float s1, Color col, float alpha, float grav, float drag)
        => parts.Spawn(f.root.TransformPoint(local), f.root.TransformVector(vel), life, s0, s1, col, alpha, grav, drag, true);
    void Puff(Fx f, Vector3 local, Vector3 vel, float life, float s0, float s1, Color col, float alpha, float grav, float drag)
        => parts.Spawn(f.root.TransformPoint(local), f.root.TransformVector(vel), life, s0, s1, col, alpha, grav, drag, false);

    void SpawnShard(Transform root, Vector3 localPos, Vector3 localVel, float size, float life)
    {
        var go = new GameObject("Rock", typeof(MeshFilter), typeof(MeshRenderer));
        go.transform.SetParent(worldRoot, false);
        go.transform.position = root.TransformPoint(localPos);
        go.transform.rotation = Quaternion.Euler(Rnd(0, 360), Rnd(0, 360), 0);
        float s = size * effectScale; go.transform.localScale = new Vector3(s, s * Rnd(1, 2), s);
        go.GetComponent<MeshFilter>().sharedMesh = chunkMesh;
        var mr = go.GetComponent<MeshRenderer>(); mr.sharedMaterial = rockMat;
        shards.Add(new Shard { tr = go.transform, r = mr, vel = root.TransformVector(localVel), spin = new Vector3(Rnd(-9, 9), Rnd(-9, 9), Rnd(-9, 9)) * Mathf.Rad2Deg, life = life });
    }
    void UpdateShards(float dt)
    {
        float groundY = fx != null ? fx.root.position.y : transform.position.y;
        float floorY = groundY + .03f * effectScale, g = 9.8f * effectScale;
        for (int i = shards.Count - 1; i >= 0; i--)
        {
            var p = shards[i]; p.t += dt; float k = p.t / p.life;
            if (k >= 1 || !p.tr) { if (p.tr) Destroy(p.tr.gameObject); shards.RemoveAt(i); continue; }
            p.vel.y -= g * dt; p.tr.position += p.vel * dt;
            if (p.tr.position.y < floorY) { var q = p.tr.position; q.y = floorY; p.tr.position = q; p.vel.y *= -.35f; p.vel.x *= .6f; p.vel.z *= .6f; p.spin *= .6f; }
            p.tr.rotation *= Quaternion.Euler(p.spin * dt);
            var c = rockColor; c.a = 1 - Seg(k, .7f, 1); mpb.Clear(); mpb.SetColor(ID_BaseColor, c); p.r.SetPropertyBlock(mpb);
        }
    }

    // ---------------- 地面贴片 ----------------
    Renderer MakeDecal(string name, Mesh mesh, Material mat, Transform parent, Vector3 pos)
    {
        var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
        go.transform.SetParent(parent, false); go.transform.localPosition = pos;
        go.GetComponent<MeshFilter>().sharedMesh = mesh;
        var mr = go.GetComponent<MeshRenderer>(); mr.sharedMaterial = mat; mr.shadowCastingMode = ShadowCastingMode.Off; mr.receiveShadows = false;
        return mr;
    }
    void SetTint(Renderer r, Color c, float a)
    {
        c.a = a; mpb.Clear(); mpb.SetColor(ID_BaseColor, c); r.SetPropertyBlock(mpb);
        r.enabled = a > .001f;
    }

    // ---------------- 爪尖电光拖尾 ----------------
    Trail MakeTrail()
    {
        var tr = new Trail();
        tr.go = new GameObject("LightningClawTrail", typeof(MeshFilter), typeof(MeshRenderer));
        tr.go.transform.SetParent(worldRoot, false);
        tr.mesh = new Mesh { name = "LightningClawTrail" }; tr.mesh.MarkDynamic();
        tr.v = new Vector3[TRAIL_N * 2]; tr.c = new Color[TRAIL_N * 2];
        var idx = new int[(TRAIL_N - 1) * 6];
        for (int i = 0; i < TRAIL_N - 1; i++) { int k = i * 2, o = i * 6; idx[o] = k; idx[o + 1] = k + 1; idx[o + 2] = k + 2; idx[o + 3] = k + 1; idx[o + 4] = k + 3; idx[o + 5] = k + 2; }
        tr.mesh.vertices = tr.v; tr.mesh.colors = tr.c; tr.mesh.triangles = idx;
        tr.mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 10000);
        tr.go.GetComponent<MeshFilter>().sharedMesh = tr.mesh;
        var mr = tr.go.GetComponent<MeshRenderer>(); mr.sharedMaterial = trailMat; mr.shadowCastingMode = ShadowCastingMode.Off; mr.receiveShadows = false;
        return tr;
    }
    void UpdateTrail(Trail tr, Vector3 tipW, Vector3 baseW, bool alive)
    {
        if (alive) tr.pts.Insert(0, new[] { tipW, baseW }); else if (tr.pts.Count > 0) tr.pts.RemoveAt(tr.pts.Count - 1);
        if (tr.pts.Count > TRAIL_N) tr.pts.RemoveRange(TRAIL_N, tr.pts.Count - TRAIL_N);
        Color tc = trailTipColor, bc = trailBaseColor; bc.a = 0;
        int n = tr.pts.Count;
        for (int i = 0; i < TRAIL_N; i++)
        {
            Vector3 A = Vector3.zero, B = Vector3.zero; float a = 0;
            if (n > 0) { var e = tr.pts[Mathf.Min(i, n - 1)]; A = e[0]; B = e[1]; a = (1 - (float)i / TRAIL_N) * (i < n ? 1 : 0); }
            tr.v[i * 2] = A; tr.v[i * 2 + 1] = B;
            tc.a = a * .9f; tr.c[i * 2] = tc; tr.c[i * 2 + 1] = bc;
        }
        tr.mesh.vertices = tr.v; tr.mesh.colors = tr.c;
        tr.go.GetComponent<MeshRenderer>().enabled = n > 0;
    }

    // ---------------- 音效 ----------------
    void Play(string name)
    {
        if (!sound || !sfx) return;
        playedSounds.Add(name);
        sfx.PlayOneShot(clips.Get(name), volume);
    }

    // ================================================================
    // 资源生成
    // ================================================================
    void BuildMaterials()
    {
        clawCoreMat = ArcMat("ClawCore", 5); clawGlowMat = ArcMat("ClawGlow", 4);
        groundCoreMat = ArcMat("GroundCore", 3); groundGlowMat = ArcMat("GroundGlow", 2);
        trailMat = ParticleMat(null, true, 10);
        gashMat = ParticleMat(gashTex, false, 0);
        gashGlowMat = ParticleMat(gashGlowTex, true, 1);
        ringMat = ParticleMat(ringTex, true, 2);
        rockMat = new Material(litShader) { name = "LightningClawRock" };
        rockMat.SetColor(ID_BaseColor, rockColor); rockMat.SetFloat("_Smoothness", .05f); rockMat.SetFloat("_Metallic", 0);
        rockMat.SetFloat("_Surface", 1); rockMat.SetFloat("_Blend", 0);
        rockMat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha); rockMat.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
        rockMat.SetFloat("_SrcBlendAlpha", (float)BlendMode.One); rockMat.SetFloat("_DstBlendAlpha", (float)BlendMode.OneMinusSrcAlpha);
        rockMat.SetFloat("_ZWrite", 0); rockMat.SetOverrideTag("RenderType", "Transparent");
        rockMat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); rockMat.DisableKeyword("_ALPHAPREMULTIPLY_ON");
        rockMat.renderQueue = (int)RenderQueue.Transparent;
    }
    Material ArcMat(string name, int queueOffset)
    {
        var m = new Material(arcShader) { name = "LightningArc_" + name };
        m.SetFloat(ID_Opacity, 0); m.SetFloat(ID_Flow, flowSpeed);
        m.renderQueue = (int)RenderQueue.Transparent + 30 + queueOffset;
        return m;
    }
    Material ParticleMat(Texture tex, bool additive, int queueOffset)
    {
        var m = new Material(unlitShader);
        if (tex) m.SetTexture("_BaseMap", tex);
        m.SetColor(ID_BaseColor, Color.white);
        m.SetFloat("_Surface", 1); m.SetFloat("_Blend", additive ? 2 : 0);
        m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha); m.SetFloat("_DstBlend", (float)(additive ? BlendMode.One : BlendMode.OneMinusSrcAlpha));
        m.SetFloat("_SrcBlendAlpha", (float)BlendMode.One); m.SetFloat("_DstBlendAlpha", (float)(additive ? BlendMode.One : BlendMode.OneMinusSrcAlpha));
        m.SetFloat("_ZWrite", 0); m.SetFloat("_Cull", (float)CullMode.Off); m.SetOverrideTag("RenderType", "Transparent");
        m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); m.DisableKeyword("_ALPHAPREMULTIPLY_ON");
        if (additive) m.EnableKeyword("_BLENDMODE_ADD"); else m.DisableKeyword("_BLENDMODE_ADD");
        m.renderQueue = (int)RenderQueue.Transparent + queueOffset;
        return m;
    }

    void BuildMeshes()
    {
        chunkMesh = Icosphere(1f, 0);
        quadMesh = Quad(new Vector3(-.5f, -.5f, 0), Vector3.right, Vector3.up);
        flatQuad = Quad(new Vector3(-.5f, 0, -.5f), Vector3.right, Vector3.forward);
        gashMesh = Quad(new Vector3(-1f, 0, -.5f), Vector3.right, Vector3.forward);   // 锚点在右端（爪尖落点），向掌心方向撕开
    }
    static Mesh Quad(Vector3 origin, Vector3 u, Vector3 v)
    {
        var m = new Mesh();
        m.vertices = new[] { origin, origin + u, origin + v, origin + u + v };
        m.uv = new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 1), new Vector2(1, 1) };
        m.colors = new[] { Color.white, Color.white, Color.white, Color.white };
        m.triangles = new[] { 0, 2, 1, 1, 2, 3 };
        m.RecalculateNormals(); m.RecalculateBounds(); return m;
    }
    static Mesh Icosphere(float radius, int detail)
    {
        float t = (1 + Mathf.Sqrt(5)) / 2;
        var v = new List<Vector3> { new Vector3(-1, t, 0), new Vector3(1, t, 0), new Vector3(-1, -t, 0), new Vector3(1, -t, 0), new Vector3(0, -1, t), new Vector3(0, 1, t),
                                    new Vector3(0, -1, -t), new Vector3(0, 1, -t), new Vector3(t, 0, -1), new Vector3(t, 0, 1), new Vector3(-t, 0, -1), new Vector3(-t, 0, 1) };
        int[] f = { 0,11,5, 0,5,1, 0,1,7, 0,7,10, 0,10,11, 1,5,9, 5,11,4, 11,10,2, 10,7,6, 7,1,8, 3,9,4, 3,4,2, 3,2,6, 3,6,8, 3,8,9, 4,9,5, 2,4,11, 6,2,10, 8,6,7, 9,8,1 };
        var faces = new List<Vector3[]>();
        for (int i = 0; i < f.Length; i += 3) faces.Add(new[] { v[f[i]].normalized, v[f[i + 1]].normalized, v[f[i + 2]].normalized });
        for (int d = 0; d < detail; d++)
        {
            var nf = new List<Vector3[]>();
            foreach (var q in faces)
            {
                Vector3 a = ((q[0] + q[1]) * .5f).normalized, b = ((q[1] + q[2]) * .5f).normalized, c = ((q[2] + q[0]) * .5f).normalized;
                nf.Add(new[] { q[0], a, c }); nf.Add(new[] { q[1], b, a }); nf.Add(new[] { q[2], c, b }); nf.Add(new[] { a, b, c });
            }
            faces = nf;
        }
        var tris = new List<Vector3>();
        foreach (var q in faces)
        {
            Vector3 a = q[0] * radius, b = q[1] * radius, c = q[2] * radius;
            if (Vector3.Dot(Vector3.Cross(b - a, c - a), a + b + c) < 0) { var tmp = b; b = c; c = tmp; }   // 法线朝外
            tris.Add(a); tris.Add(b); tris.Add(c);
        }
        var m = new Mesh { name = "LightningClawRock" }; var idx = new int[tris.Count];
        for (int i = 0; i < idx.Length; i++) idx[i] = i;
        m.SetVertices(tris); m.SetTriangles(idx, 0); m.RecalculateNormals(); m.RecalculateBounds(); return m;
    }

    void BuildTextures()
    {
        // 柔边圆点
        softTex = MakeTex(128, 128, (x, y, w, h) =>
        {
            float d = Vector2.Distance(new Vector2(x + .5f, y + .5f), new Vector2(w / 2f, h / 2f)) / (w / 2f);
            return new Color(1, 1, 1, Mathf.Clamp01(1 - d));
        });
        // 冲击环（半径 0.3→0.5，0.75 处最亮）；颜色由材质 _BaseColor 再乘电环紫色
        var ringCol = new Color(210 / 255f, 200 / 255f, 185 / 255f);
        ringTex = MakeTex(256, 256, (x, y, w, h) =>
        {
            float d = Vector2.Distance(new Vector2(x + .5f, y + .5f), new Vector2(w / 2f, h / 2f)) / w;
            float k = (d - .3f) / .2f; if (k < 0 || k > 1) return new Color(1, 1, 1, 0);
            if (k < .75f) { float s = k / .75f; return new Color(Mathf.Lerp(1, ringCol.r, s), Mathf.Lerp(1, ringCol.g, s), Mathf.Lerp(1, ringCol.b, s), .9f * s); }
            float s2 = (k - .75f) / .25f; return new Color(Mathf.Lerp(ringCol.r, 1, s2), Mathf.Lerp(ringCol.g, 1, s2), Mathf.Lerp(ringCol.b, 1, s2), .9f * (1 - s2));
        });
        // 四道爪痕：焦黑三层描边 + 电光芯两层描边，共用同一组折线保证对齐
        var lanes = new List<Vector2[]>();
        const int GW = 1024, GH = 256;
        for (int li = 0; li < LANES.Length; li++)
        {
            float y0 = GH / 2f + LANES[li] / 1.4f * GH; var pts = new List<Vector2>();
            for (int x = 20; x <= GW - 20; x += 16) pts.Add(new Vector2(x, y0 + Mathf.Sin(x / 260f + li) * 8 + (Rnd01() - .5f) * 6));
            lanes.Add(pts.ToArray());
        }
        gashTex = StrokeTex(GW, GH, lanes, new (float, Color)[] {
            (34, new Color(40 / 255f, 36 / 255f, 48 / 255f, .5f)), (20, new Color(18 / 255f, 14 / 255f, 24 / 255f, .95f)), (8, new Color(6 / 255f, 4 / 255f, 10 / 255f, 1f)) });
        gashGlowTex = StrokeTex(GW, GH, lanes, new (float, Color)[] { (16, gashGlowOuter), (5, gashGlowCore) });
    }
    static Texture2D MakeTex(int w, int h, System.Func<int, int, int, int, Color> f)
    {
        var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        var px = new Color[w * h];
        for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) px[y * w + x] = f(x, y, w, h);
        tex.SetPixels(px); tex.Apply(); return tex;
    }
    // 圆头折线描边（两端收细），逐层 source-over 叠加；画布 y 向下，写入时翻转
    static Texture2D StrokeTex(int w, int h, List<Vector2[]> lanes, (float lw, Color col)[] layers)
    {
        var dst = new Color[w * h]; for (int i = 0; i < dst.Length; i++) dst[i] = new Color(0, 0, 0, 0);
        var cov = new float[w * h];
        foreach (var (lw, col) in layers)
        {
            System.Array.Clear(cov, 0, cov.Length);
            foreach (var pts in lanes)
                for (int k = 1; k < pts.Length; k++)
                {
                    float taper = Mathf.Sin(Mathf.PI * k / (pts.Length - 1));
                    float rad = Mathf.Max(1, lw * (.3f + .7f * taper)) / 2f;
                    Vector2 a = pts[k - 1], b = pts[k];
                    int x0 = Mathf.Max(0, (int)(Mathf.Min(a.x, b.x) - rad - 2)), x1 = Mathf.Min(w - 1, (int)(Mathf.Max(a.x, b.x) + rad + 2));
                    int y0 = Mathf.Max(0, (int)(Mathf.Min(a.y, b.y) - rad - 2)), y1 = Mathf.Min(h - 1, (int)(Mathf.Max(a.y, b.y) + rad + 2));
                    Vector2 ab = b - a; float L2 = Mathf.Max(1e-6f, ab.sqrMagnitude);
                    for (int y = y0; y <= y1; y++) for (int x = x0; x <= x1; x++)
                    {
                        var p = new Vector2(x + .5f, y + .5f); float s = Mathf.Clamp01(Vector2.Dot(p - a, ab) / L2);
                        float d = Vector2.Distance(p, a + ab * s);
                        float c = Mathf.Clamp01(rad - d + .5f);
                        int idx = (h - 1 - y) * w + x; if (c > cov[idx]) cov[idx] = c;   // 翻转后：贴片 +z 一侧对应网页 -z（与 z 取反一致）
                    }
                }
            for (int i = 0; i < dst.Length; i++)
            {
                float sa = col.a * cov[i]; if (sa <= 0) continue;
                var d = dst[i]; float oa = sa + d.a * (1 - sa);
                dst[i] = new Color((col.r * sa + d.r * d.a * (1 - sa)) / oa, (col.g * sa + d.g * d.a * (1 - sa)) / oa, (col.b * sa + d.b * d.a * (1 - sa)) / oa, oa);
            }
        }
        var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        tex.SetPixels(dst); tex.Apply(); return tex;
    }

    // ---------------- 小工具 ----------------
    float Rnd01() => (float)rng.NextDouble();
    float Rnd(float a, float b) => a + (float)rng.NextDouble() * (b - a);
    int RndI(int n) => n <= 1 ? 0 : Mathf.Min(n - 1, (int)(rng.NextDouble() * n));
    static float Seg(float t, float a, float b) => Mathf.Clamp01((t - a) / (b - a));
    static float EaseOut(float t) => 1 - Mathf.Pow(1 - t, 3);

    // ================================================================
    // 面向相机的电弧带：多条折线合成一个网格（特效根节点本地坐标）
    // uv0.x = 沿电弧的累计长度（Shader 用它让亮光沿电弧奔流），uv0.y = 左 0 / 右 1
    class Ribbon
    {
        readonly Mesh mesh; readonly MeshRenderer mr; readonly Material mat; readonly int max;
        readonly List<Vector3> verts = new List<Vector3>(); readonly List<Vector2> uvs = new List<Vector2>(); readonly List<int> tris = new List<int>();
        public Ribbon(string name, Transform parent, Material m, int maxPts)
        {
            mat = m; max = maxPts;
            var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer)); go.transform.SetParent(parent, false);
            mesh = new Mesh { name = name }; mesh.MarkDynamic();
            go.GetComponent<MeshFilter>().sharedMesh = mesh;
            mr = go.GetComponent<MeshRenderer>(); mr.sharedMaterial = mat; mr.shadowCastingMode = ShadowCastingMode.Off; mr.receiveShadows = false;
            Hide();
        }
        public void Set(List<List<Vector3>> paths, float width, Vector3 camLocal, float opacity)
        {
            verts.Clear(); uvs.Clear(); tris.Clear();
            int v = 0;
            if (paths != null)
                foreach (var pts in paths)
                {
                    if (pts == null || pts.Count < 2) continue;
                    if (v + pts.Count > max) break;
                    int bas = v; float acc = 0;
                    for (int i = 0; i < pts.Count; i++)
                    {
                        if (i > 0) acc += Vector3.Distance(pts[i], pts[i - 1]);
                        var tg = (pts[Mathf.Min(pts.Count - 1, i + 1)] - pts[Mathf.Max(0, i - 1)]).normalized;
                        float w = width * (i == 0 || i == pts.Count - 1 ? .3f : 1) / 2;
                        var side = Vector3.Cross(tg, camLocal - pts[i]).normalized * w;
                        verts.Add(pts[i] - side); verts.Add(pts[i] + side);
                        uvs.Add(new Vector2(acc, 0)); uvs.Add(new Vector2(acc, 1));
                        v++;
                    }
                    for (int i = 0; i < pts.Count - 1; i++) { int k = (bas + i) * 2; tris.Add(k); tris.Add(k + 1); tris.Add(k + 2); tris.Add(k + 1); tris.Add(k + 3); tris.Add(k + 2); }
                }
            mesh.Clear(); mesh.SetVertices(verts); mesh.SetUVs(0, uvs); mesh.SetTriangles(tris, 0, false);
            mesh.bounds = new Bounds(new Vector3(0, 3, 0), Vector3.one * 20);
            mat.SetFloat(ID_Opacity, opacity);
            mr.enabled = opacity > .001f && tris.Count > 0;
        }
        public void Hide() { if (mr) mr.enabled = false; }
        public void Dispose() { if (mesh) Object.Destroy(mesh); }
    }

    // 面向相机的柔光粒子（加色电火花 / 普通烟尘），对象池复用
    class Billboards
    {
        class P { public GameObject go; public Transform tr; public Renderer r; public Vector3 vel; public float life, t, s0, s1, alpha, grav, drag; public Color col; }
        readonly List<P> live = new List<P>(); readonly Stack<P> free = new Stack<P>();
        readonly Material addMat, alphaMat; readonly Mesh quad; readonly MaterialPropertyBlock block = new MaterialPropertyBlock();
        public float scale = 1;
        readonly Transform parent;
        public Billboards(Shader unlit, Texture tex, Mesh q, Transform owner) { parent = owner; quad = q; addMat = Make(unlit, tex, true); alphaMat = Make(unlit, tex, false); }
        static Material Make(Shader unlit, Texture tex, bool additive)
        {
            var m = new Material(unlit); m.SetTexture("_BaseMap", tex); m.SetColor(ID_BaseColor, Color.white);
            m.SetFloat("_Surface", 1); m.SetFloat("_Blend", additive ? 2 : 0);
            m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha); m.SetFloat("_DstBlend", (float)(additive ? BlendMode.One : BlendMode.OneMinusSrcAlpha));
            m.SetFloat("_ZWrite", 0); m.SetFloat("_Cull", (float)CullMode.Off); m.SetOverrideTag("RenderType", "Transparent");
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); if (additive) m.EnableKeyword("_BLENDMODE_ADD");
            m.renderQueue = (int)RenderQueue.Transparent + 25; return m;
        }
        public void Spawn(Vector3 pos, Vector3 vel, float life, float s0, float s1, Color col, float alpha, float grav, float drag, bool additive)
        {
            P p;
            if (free.Count > 0) { p = free.Pop(); if (!p.go) p = null; } else p = null;
            if (p == null)
            {
                var go = new GameObject("LightningMote", typeof(MeshFilter), typeof(MeshRenderer));
                go.transform.SetParent(parent, false);
                go.GetComponent<MeshFilter>().sharedMesh = quad;
                var mr0 = go.GetComponent<MeshRenderer>(); mr0.shadowCastingMode = ShadowCastingMode.Off; mr0.receiveShadows = false;
                p = new P { go = go, tr = go.transform, r = mr0 };
            }
            p.go.SetActive(true); p.r.sharedMaterial = additive ? addMat : alphaMat;
            p.tr.position = pos; p.tr.localScale = Vector3.zero;
            p.vel = vel; p.life = life; p.t = 0; p.s0 = s0 * scale; p.s1 = s1 * scale; p.alpha = alpha; p.grav = grav * scale; p.drag = drag; p.col = col;
            live.Add(p);
        }
        public void Update(float dt, Transform viewpoint)
        {
            for (int i = live.Count - 1; i >= 0; i--)
            {
                var p = live[i]; p.t += dt; float k = p.t / p.life;
                if (!p.go) { live.RemoveAt(i); continue; }
                if (k >= 1) { p.go.SetActive(false); free.Push(p); live.RemoveAt(i); continue; }
                p.vel *= Mathf.Exp(-p.drag * dt); p.vel.y -= p.grav * dt; p.tr.position += p.vel * dt;
                p.tr.localScale = Vector3.one * (p.s0 + (p.s1 - p.s0) * EaseOut(k));
                if (viewpoint) p.tr.rotation = viewpoint.rotation;
                var c = p.col; c.a = p.alpha * Mathf.Min(1, k * 6) * (1 - k);
                block.SetColor(ID_BaseColor, c); p.r.SetPropertyBlock(block);
            }
        }
        public void Dispose()
        {
            foreach (var p in live) if (p.go) Object.Destroy(p.go);
            foreach (var p in free) if (p.go) Object.Destroy(p.go);
            live.Clear(); free.Clear(); Object.Destroy(addMat); Object.Destroy(alphaMat);
        }
    }
}

}
