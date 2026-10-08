using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace YuanQi3D.Battle
{
// User geometry and timeline; the role adapter owns clocks, rig pose and gameplay contact.
public sealed class SteelDragonClaw : MonoBehaviour
{
    [System.Serializable]
    public class Timeline
    {
        [Tooltip("拳套弹出完成")] public float appear = .25f;
        [Tooltip("蓄力完成、开始对撞")] public float wind = .48f;
        [Tooltip("指节对撞")] public float hit = .60f;
        [Tooltip("反弹结束")] public float recoil = .85f;
        [Tooltip("转身完成")] public float turn = 1.15f;
        [Tooltip("上拳出爪")] public float extendA = 1.15f;
        [Tooltip("下拳出爪")] public float extendB = 1.20f;
        [Tooltip("上拳高光带开始（扫 0.25 s）")] public float glintA = 1.30f;
        [Tooltip("下拳高光带开始（扫 0.25 s）")] public float glintB = 1.35f;
        [Tooltip("后拉蓄势")] public float pull = 1.45f;
        [Tooltip("冲刺")] public float dash = 1.62f;
        [Tooltip("下拳冲到左下待命")] public float dashB = 1.92f;
        [Tooltip("第一斩开始")] public float slash1Start = 1.86f;
        [Tooltip("第一斩命中")] public float slash1Hit = 1.93f;
        [Tooltip("第一斩结束 / 开始贴地拖行")] public float slash1End = 2.02f;
        [Tooltip("刮地音")] public float scrape = 1.99f;
        [Tooltip("贴地拖行结束")] public float dragEnd = 2.08f;
        [Tooltip("上拳减速完成")] public float settleA = 2.30f;
        [Tooltip("上拳回到悬停位")] public float hoverA = 2.65f;
        [Tooltip("第二斩开始")] public float slash2Start = 2.06f;
        [Tooltip("第二斩命中")] public float slash2Hit = 2.13f;
        [Tooltip("第二斩结束")] public float slash2End = 2.22f;
        [Tooltip("下拳减速完成")] public float settleB = 2.40f;
        [Tooltip("下拳回到悬停位")] public float hoverB = 2.70f;
        [Tooltip("上拳收爪（0.2 s）")] public float retractA = 2.75f;
        [Tooltip("下拳收爪（0.2 s）")] public float retractB = 2.80f;
        [Tooltip("拳套飞回")] public float back = 3.05f;
        [Tooltip("拳套消失")] public float gone = 3.50f;
        [Tooltip("爪痕开始淡出（0.6 s）")] public float fade = 4.20f;
        [Tooltip("结束")] public float end = 5.00f;
    }

    public const float Lifetime = 5.22f;
    public float effectScale = .85f;
    public bool HasStruck { get; private set; }
    public bool HasImpacted { get; private set; }
    public Vector3 GroundPoint { get; private set; }
    public Transform Stage => stage;
public Transform RightFist => FA.root;
public Transform LeftFist => FB.root;
    public float Elapsed { get; private set; }
    public int GroundMarkCount { get; private set; }
    public IReadOnlyList<string> PlayedSounds => playedSounds;
    readonly List<string> playedSounds = new List<string>();
    readonly SteelClawSfx clips = new SteelClawSfx();
    Transform view, markAnchor;
    Vector3 markOffset;
    Quaternion markRotation;
    bool showImpact;
    float originShift;
    [Range(0, 2)] public float particleDensity = 1f;

    public static SteelDragonClaw Spawn(Transform owner, Vector3 caster, Vector3 target, bool impact, Transform viewpoint, Transform targetMarkAnchor = null)
    {
        var go = new GameObject("Steel dragon claw"); go.transform.SetParent(owner, false);
        try
        {
            var effect = go.AddComponent<SteelDragonClaw>();
            effect.view = viewpoint; effect.showImpact = impact; effect.markAnchor = targetMarkAnchor;
            effect.Initialize(caster, target);
            return effect;
        }
        catch { Destroy(go); throw; }
    }

    [Header("时间线（秒）")]
    public Timeline timing = new Timeline();

    [Header("打击感")]
    [Tooltip("对撞顿帧（真实秒）")] public float clashHitStop = .09f;
    [Tooltip("第一斩顿帧")] public float slash1HitStop = .05f;
    [Tooltip("第二斩顿帧")] public float slash2HitStop = .06f;
    [Header("尺寸")]
    public float clashFlashSize = 1.45f;
    public float slash1FlashSize = .75f, slash2FlashSize = .95f;
    public float clashRingSize = 1.1f, clashGroundRingSize = 2.0f, slash2GroundRingSize = 1.3f;
    [Tooltip("刀光留存时间（秒）")] public float trailLife = .38f;
    [Range(0, 1)] public float trailOpacity = 1f;
    [Range(0, 1)] public float fanOpacity = .14f;

    [Header("颜色 · 金属（运行中修改在下次释放时生效）")]
    public Color chromeColor = new Color32(0xe4, 0xe8, 0xee, 255);
    public Color brushedColor = new Color32(0xa9, 0xaf, 0xb8, 255);
    [Tooltip("龙鳞")] public Color scaleColor = new Color32(0x8d, 0x94, 0x9e, 255);
    [Tooltip("小臂护甲（炮铜）")] public Color gunmetalColor = new Color32(0x40, 0x45, 0x4d, 255);
    public Color palmColor = new Color32(0x85, 0x8b, 0x94, 255);
    [Tooltip("指缝爪槽")] public Color slotColor = new Color32(0x1c, 0x1e, 0x22, 255);
    public Color clawColor = new Color32(0xf2, 0xf5, 0xf8, 255);
    [Tooltip("爪身高光带颜色（提亮，不发光）")] public Color glintColor = new Color(.938f, .946f, .954f, 1);

    [Header("颜色 · 刀光")]
    public Color trailHeadColor = new Color32(0xf8, 0xfa, 0xff, 255);
    public Color trailTailColor = new Color32(0x86, 0xae, 0xe6, 255);
    public Color fanHeadColor = new Color32(0xdf, 0xe8, 0xf6, 255);
    public Color fanTailColor = new Color32(0x9a, 0xb8, 0xe0, 255);

    [Header("颜色 · 火花 / 碎屑 / 尘土")]
    public Color sparkWhite = new Color(1, 1, .95f);
    public Color sparkHot = new Color(1, .97f, .82f);
    public Color sparkOrange = new Color(1, .56f, .16f);
    public Color sparkEmber = new Color(.75f, .22f, .05f);
    [Tooltip("金属屑")] public Color shavingColor = new Color(.86f, .89f, .93f);
    [Tooltip("木屑")] public Color woodChipColor = new Color(.86f, .72f, .45f);
    [Tooltip("冲刺速度线")] public Color speedLineColor = new Color(.9f, .92f, .96f);
    [Tooltip("撞击尘浪（起始 → 结束）")] public Color dustColor = new Color(.72f, .7f, .66f);
    public Color dustColorEnd = new Color(.62f, .6f, .57f);
    [Tooltip("拳套出现 / 消失的尘团")] public Color summonDustColor = new Color(.78f, .78f, .8f);
    [Tooltip("冲刺地面扬尘")] public Color dashDustColor = new Color(.7f, .68f, .64f);
    [Tooltip("爪尖犁地扬尘")] public Color ploughDustColor = new Color(.68f, .66f, .62f);

    [Header("颜色 · 冲击环 / 撞击闪片（闪片运行前修改有效）")]
    public Color clashRingColor = new Color(.92f, .92f, .94f);
    public Color groundRingColor = new Color(.7f, .68f, .64f);
    public Color starOuterColor = new Color32(0xff, 0x9a, 0x2e, 255);
    public Color starMidColor = new Color32(0xff, 0xd3, 0x6a, 255);
    public Color starCoreColor = new Color32(0xff, 0xf6, 0xdc, 255);

    [Header("颜色 · 爪痕 / 占位角色")]
    [Tooltip("木桩爪痕翻边")] public Color bodyGashRim = new Color32(0xe2, 0xc7, 0x9a, 255);
    [Tooltip("木桩爪痕切口")] public Color bodyGashCut = new Color32(0x2a, 0x12, 0x0c, 255);
    [Tooltip("地面爪痕翻边")] public Color groundGashRim = new Color32(0x9a, 0x95, 0x8c, 255);
    [Tooltip("地面爪痕切口")] public Color groundGashCut = new Color32(0x2b, 0x29, 0x26, 255);
    [Header("音效")]
    public bool sound = true;
    [Range(0, 1)] public float volume = .8f;
    [Range(0, 1)] public float spatialBlend = 0f;

    [Header("Shader（留空自动查找）")]
    public Shader particleShader;
    public Shader trailShader;
    public Shader ringShader;
    public Shader litShader;

    // ---------------- 常量（网页版数值，网页坐标） ----------------
    const float CLAW_L = .95f, HOOK = .07f, CLAW_B = .3f, REACH = CLAW_B + CLAW_L, KN = .4f, DUMMY_X = 4.2f, ATK_X = -4.2f, DUMMY_FACE_Z = .25f;
    static readonly float[] ZC = { -.125f, 0, .125f };
    // Web X is the attack direction; web Z is the caster's right. Clash across Z in front of the caster.
    static readonly Vector3 C = new Vector3(-3.15f, 1.55f, 0);
    static readonly Vector3 UP0 = new Vector3(.5f, 1, 0), UPS = new Vector3(0, .45f, 1), UPC = new Vector3(0, 0, 1);
    static readonly Vector3[] S1 = { new Vector3(3.05f, 2.45f, .34f), new Vector3(4.2f, 1.75f, .34f), new Vector3(5.05f, -.12f, .34f) };   // 第一斩爪尖路径（左上→右下）
    static readonly Vector3[] S2 = { new Vector3(4.0f, .72f, .34f), new Vector3(4.5f, 1.75f, .34f), new Vector3(5.45f, 2.35f, .34f) };    // 第二斩爪尖路径（左下→右上）
    static readonly Vector3 AS = new Vector3(-3.15f, 1.55f, .72f), BS = new Vector3(-3.15f, 1.55f, -.72f);
    static readonly Vector3 AE = new Vector3(2.0f, 2.25f, .95f), BE = new Vector3(2.0f, 1.0f, .6f);
    const int DUST_CAP = 700, SPARK_CAP = 1600, RIBBON_MAX = 120, GASH_MAX = 120;

    static readonly int ID_BaseColor = Shader.PropertyToID("_BaseColor"), ID_MainTex = Shader.PropertyToID("_MainTex"), ID_Mode = Shader.PropertyToID("_Mode"),
        ID_R = Shader.PropertyToID("_R"), ID_W = Shader.PropertyToID("_W"), ID_A = Shader.PropertyToID("_A"), ID_BaseMapST = Shader.PropertyToID("_BaseMap_ST");

    // ---------------- 运行时结构 ----------------
    // 拳套姿态：位置 p、朝前 f（指节方向）、手背朝向 u、缩放 s、爪伸出量 ext；bx/by/bz = 网页 basisQ 的三根轴
    struct Pose
    {
        public Vector3 p, f, u, bx, by, bz; public float s, ext;
        public Pose(Vector3 p, Vector3 f, Vector3 u, float s = 1, float ext = 0)
        {
            this.p = p; this.f = f.normalized; this.u = u; this.s = s; this.ext = ext;
            bx = this.f; bz = Vector3.Cross(bx, u).normalized; by = Vector3.Cross(bz, bx);
        }
        public Vector3 World(Vector3 l) => p + (bx * l.x + by * l.y + bz * l.z) * s;   // 网页 worldOf
    }
    class Fist { public Transform root; public Transform[] claws = new Transform[3]; public Material clawMat; }
    class Fx
    {
        public float t; public readonly HashSet<string> flags = new HashSet<string>();
        public bool Once(string k) => flags.Add(k);
    }
    class RingFx { public Transform tr; public Material m; public float age, life, a; public bool on; }
    class FlashFx { public Transform tr; public Material m; public float age, life, size, rot; public bool on; }

    Fx fx; Fist FA, FB;
    Transform stage, dBody;
    PartPool dust, sparks; Ribbon[][] trails = new Ribbon[2][]; Ribbon[] fans = new Ribbon[2];
    Gash[] bodyGash = new Gash[6], groundGash = new Gash[6];
    RingFx[] rings = new RingFx[6]; FlashFx[] flashes = new FlashFx[4];
    readonly List<Object> owned = new List<Object>();
    Material chromeMat, brushedMat, scaleMat, gunMat, palmMat, slotMat;
    Material bodyRimMat, bodyCutMat, groundRimMat, groundCutMat, sparkMat, dustMat, trailMat;
    Texture2D starTex, brushTex, glintTex; Mesh quadMesh;
    AudioSource sfx; readonly System.Random rng = new System.Random();
    float hitstop;

    public bool IsPlaying => fx != null;
    public float Duration => timing.end;
    public float CurrentTime => fx != null ? fx.t : timing.end;
    // ================================================================
    void Initialize(Vector3 caster, Vector3 target)
    {
        particleShader = Template("Particles"); trailShader = Template("Trail");
        ringShader = Template("Ring"); litShader = Template("Metal");
        BuildTextures();
        quadMesh = Own(Quad());
        BuildMaterials();

        stage = new GameObject("Steel claw world resources").transform;
        var direction = target - caster; direction.y = 0;
        float distance = direction.magnitude;
        if (distance < .01f) direction = Vector3.forward; else direction /= distance;
        var rotation = Quaternion.LookRotation(Vector3.Cross(direction, Vector3.up), Vector3.up);
        GroundPoint = target;
        stage.SetPositionAndRotation(target - direction * (DUMMY_X * effectScale), rotation);
        stage.localScale = Vector3.one * effectScale;
        originShift = DUMMY_X - distance / effectScale - ATK_X;
        // Only an invisible, world-owned mark frame. Never create or animate a dummy combatant.
        dBody = new GameObject("Steel claw mark frame").transform; dBody.SetParent(stage, false);
        dBody.localPosition = new Vector3(DUMMY_X, 1.25f, 0);
        if (markAnchor)
        {
            markOffset = markAnchor.InverseTransformPoint(dBody.position);
            markRotation = Quaternion.Inverse(markAnchor.rotation) * dBody.rotation;
        }
        FA = BuildFist("RightFist"); FB = BuildFist("LeftFist");   // Right first, left second; both start at the same forward depth.
        HideFist(FA); HideFist(FB);

        dust = new PartPool(this, DUST_CAP, dustMat, "SteelClaw_Dust", stage);
        sparks = new PartPool(this, SPARK_CAP, sparkMat, "SteelClaw_Sparks", stage);
        for (int k = 0; k < 2; k++)
        {
            trails[k] = new Ribbon[3];
            for (int i = 0; i < 3; i++) trails[k][i] = new Ribbon(this, "ClawTrail", stage, trailMat, RIBBON_MAX);
            fans[k] = new Ribbon(this, "ClawFan", stage, trailMat, RIBBON_MAX);
        }
        for (int i = 0; i < 6; i++)
        {
            bodyGash[i] = new Gash(this, dBody, GASH_MAX, .045f, .02f, bodyRimMat, bodyCutMat, true);
            groundGash[i] = new Gash(this, stage, GASH_MAX, .1f, .045f, groundRimMat, groundCutMat, false);
        }
        for (int i = 0; i < rings.Length; i++)
        {
            var m = Own(new Material(ringShader) { name = "SteelClawRing" }); m.renderQueue = (int)RenderQueue.Transparent + 4;
            rings[i] = new RingFx { m = m, tr = AddMesh("ShockRing", stage, quadMesh, m, false).transform };
            rings[i].tr.gameObject.SetActive(false);
        }
        for (int i = 0; i < flashes.Length; i++)
        {
            var m = Own(MakeFxMat(particleShader, 2, 7)); m.SetTexture(ID_MainTex, starTex);
            flashes[i] = new FlashFx { m = m, tr = AddMesh("ImpactFlash", stage, quadMesh, m, false).transform };
            flashes[i].tr.gameObject.SetActive(false);
        }
        sfx = gameObject.AddComponent<AudioSource>(); sfx.playOnAwake = false; sfx.spatialBlend = spatialBlend;
        clips.Warmup();
        fx = new Fx();
        UpdateFx(0);
    }
    static Shader Template(string name)
    {
        var material = Resources.Load<Material>("YuanQi/Battle/VFX/SteelDragonClaw/" + name);
        if (!material || !material.shader) throw new System.InvalidOperationException("Missing steel claw template: " + name);
        return material.shader;
    }
    void OnDisable() { if (sfx) sfx.Stop(); }
    void OnDestroy()
    {
        if (sfx) sfx.Stop(); clips.Dispose();
        dust?.Dispose(); sparks?.Dispose();
        if (stage) Destroy(stage.gameObject);
        foreach (var o in owned) if (o) Destroy(o);
        owned.Clear();
    }
    // Delta supplied by the actor adapter. Substeps preserve timeline duration at low frame rates.
    public void Step(float delta)
    {
        if (delta <= 0 || fx == null) return;
        Elapsed += delta;
        while (delta > 0 && fx != null)
        {
            float dt = Mathf.Min(delta, 1f / 120f); delta -= dt;
            float used = Mathf.Min(hitstop, dt); hitstop -= used; dt -= used;
            if (dt <= 0) continue;
            UpdateFx(dt); dust.Step(dt); sparks.Step(dt); UpdateRings(dt); UpdateFlashes(dt);
        }
    }
    void LateUpdate()
    {
        if (!stage) return;
        if (markAnchor) dBody.SetPositionAndRotation(markAnchor.TransformPoint(markOffset), markAnchor.rotation * markRotation);
        Vector3 camPos = new Vector3(0, 2.6f, 12.2f), right = Vector3.right, up = Vector3.up;
        if (view)
        {
            camPos = M(stage.InverseTransformPoint(view.position));
            right = M(stage.InverseTransformDirection(view.right)); up = M(stage.InverseTransformDirection(view.up));
        }
        dust.Draw(camPos, right, up); sparks.Draw(camPos, right, up);
        foreach (var f in flashes) if (f.on) f.tr.rotation = (view ? view.rotation : stage.rotation) * Quaternion.Euler(0, 0, f.rot * Mathf.Rad2Deg);
    }
    Vector3 OriginPoint(Vector3 p) => p + Vector3.right * originShift;

    // ================================================================
    // 主时间线（网页版 updateFx）
    void UpdateFx(float dt)
    {
        if (fx == null) return;
        var f = fx; var T = timing; float t0 = f.t, t = (f.t += dt);
        var pa = PoseA(t); var pb = PoseB(t); ApplyPose(FA, pa); ApplyPose(FB, pb);

        // ---- 出现 ----
        if (f.Once("appear")) Sfx("appear");
        if (t > .05f && f.Once("appearDust"))
            foreach (float side in new[] { 1.4f, -1.4f })
            {
                var p = OriginPoint(new Vector3(C.x, 1.95f, side));
                for (int i = 0; i < N(10); i++)
                    Emit(dust, p + new Vector3(Rnd(-.3f, .3f), Rnd(-.25f, .25f), Rnd(-.3f, .3f)), new Vector3(Rnd(-.5f, .5f), Rnd(-.2f, .4f), Rnd(-.4f, .4f)),
                        Rnd(.4f, .7f), Rnd(.2f, .32f), summonDustColor, summonDustColor, .35f, grow: 1, drag: 3, fadeIn: .04f);
            }

        // ---- 指节对撞 ----
        if (t >= T.hit && f.Once("clang"))
        {
            hitstop = clashHitStop; Sfx("clang");
            Flash(OriginPoint(C), clashFlashSize, .14f);
            SparkBurst(OriginPoint(C), N(45), new Vector3(0, 1, .3f), .9f, 6.5f);
            SparkBurst(OriginPoint(C), N(25), new Vector3(0, -.2f, 1), 1.0f, 5, size: .8f);
            Shavings(OriginPoint(C), N(10), new Vector3(0, .6f, .4f), 3.5f, shavingColor);
            Shock(OriginPoint(C), false, clashRingSize, .35f, clashRingColor, .1f, .75f);
            Shock(OriginPoint(new Vector3(C.x, .03f, C.z)), true, clashGroundRingSize, .55f, groundRingColor, .14f, .6f);
            DustPuff(OriginPoint(new Vector3(C.x, .05f, C.z)), N(26), .4f, 3.2f, up: .4f);
        }
        if (t > T.hit && t < T.hit + .25f)
        {
            int k = RateN(60, dt);
            for (int i = 0; i < k; i++) SparkBurst(OriginPoint(C) + new Vector3(Rnd(-.08f, .08f), Rnd(-.15f, .15f), 0), 1, new Vector3(0, -1, 0), .6f, 1.5f, life: .6f);
        }

        // ---- 爪弹出：指缝火花 + 声音 ----
        ExtendFx(pa, T.extendA, "exA", t, dt);
        ExtendFx(pb, T.extendB, "exB", t, dt);

        // ---- 高光带扫过刃身 ----
        SetGlint(FA, t > T.glintA && t < T.glintA + .3f ? -.1f + Seg(t, T.glintA, T.glintA + .25f) * 1.25f : -1);
        SetGlint(FB, t > T.glintB && t < T.glintB + .3f ? -.1f + Seg(t, T.glintB, T.glintB + .25f) * 1.25f : -1);

        // ---- 冲刺：呼啸 + 速度线 + 地面扬尘 ----
        if (t >= T.dash && f.Once("dash")) Sfx("dash");
        if (t > T.dash && t < T.dashB)
            foreach (var ps in new[] { pa, pb })
            {
                int k = RateN(90, dt);
                for (int i = 0; i < k; i++)
                    Emit(sparks, ps.p + new Vector3(Rnd(-.3f, .3f), Rnd(-.3f, .3f), Rnd(-.3f, .3f)), new Vector3(-Rnd(10, 16), Rnd(-.5f, .5f), 0), .14f, .016f,
                        speedLineColor, speedLineColor, .55f, stretch: .03f, fadePow: 1);
                if (ps.p.y < 1.4f && Chance(.5f, dt))
                    Emit(dust, new Vector3(ps.p.x, .05f, ps.p.z), new Vector3(Rnd(-1.5f, -.5f), Rnd(.3f, .8f), Rnd(-.3f, .3f)), .7f, .3f, dashDustColor, dashDustColor, .35f, grow: 1.5f, drag: 2, fadeIn: .05f);
            }

        // ---- 斩击：刀光 + 爪痕（子步采样） ----
        if (t >= T.slash1Start - .02f && f.Once("wh1")) Sfx("whoosh1");
        if (t >= T.slash2Start - .02f && f.Once("wh2")) Sfx("whoosh2");
        SampleStroke(true, t0, t, T.slash1Start, T.dragEnd, 0);
        SampleStroke(false, t0, t, T.slash2Start, T.slash2End, 3);
        Color hN = trailHeadColor.linear, hO = trailTailColor.linear, fN = fanHeadColor.linear, fO = fanTailColor.linear;
        for (int k = 0; k < 2; k++)
        {
            for (int i = 0; i < 3; i++) trails[k][i].Update(t, trailLife, trailOpacity, hN, hO);
            fans[k].Update(t, trailLife, fanOpacity, fN, fO);
        }

        // ---- 切入木桩 / 犁地的火花、木屑、金属屑 ----
        CutFx(pa, T.slash1Start, T.dragEnd, false, t, dt);
        CutFx(pb, T.slash2Start, T.slash2End, true, t, dt);

        // ---- 命中 ----
        if (t >= T.slash1Hit && f.Once("hit1") && showImpact)
        {
            hitstop = slash1HitStop; HasImpacted = true; Sfx("hit1");
            Flash(new Vector3(4.15f, 1.45f, .45f), slash1FlashSize, .1f);
        }
        if (t >= T.scrape && f.Once("scrape")) Sfx("scrape");
        if (t >= T.slash2Hit) HasStruck = true;
        if (t >= T.slash2Hit && f.Once("hit2") && showImpact)
        {
            hitstop = slash2HitStop; HasImpacted = true; Sfx("hit2");
            Flash(new Vector3(4.15f, 1.6f, .45f), slash2FlashSize, .12f);
            DustPuff(new Vector3(DUMMY_X, .05f, 0), N(18), .4f, 2.2f, up: .3f);
            Shock(new Vector3(DUMMY_X, .03f, 0), true, slash2GroundRingSize, .45f, groundRingColor, .14f, .5f);
        }

        // ---- 收爪 ----
        if (t >= T.retractA && f.Once("retA")) Sfx("retract");
        if (t >= T.retractB && f.Once("retB")) Sfx("retract");
        RetractFx(pa, T.retractA, t, dt); RetractFx(pb, T.retractB, t, dt);

        // ---- 退回消失 ----
        if (t >= T.gone - .08f && f.Once("vanish"))
        {
            Sfx("vanish");
            foreach (var p in new[] { new Vector3(-3.5f, 1.9f, .6f), new Vector3(-3.2f, 1.2f, .5f) })
                for (int i = 0; i < N(14); i++)
                    Emit(dust, OriginPoint(p) + new Vector3(Rnd(-.2f, .2f), Rnd(-.2f, .2f), Rnd(-.2f, .2f)), new Vector3(Rnd(-.6f, .6f), Rnd(-.2f, .6f), Rnd(-.5f, .5f)),
                        Rnd(.5f, .9f), Rnd(.2f, .35f), summonDustColor, summonDustColor, .35f, grow: 1.2f, drag: 3, fadeIn: .04f);
        }

        // ---- 爪痕淡出 ----
        SetGashOpacity(1 - Seg(t, T.fade, T.fade + .6f));
        if (t >= T.end) { HideFist(FA); HideFist(FB); fx = null; }
    }

    void ExtendFx(Pose ps, float te, string key, float t, float dt)
    {
        if (t >= te && fx.Once(key)) Sfx("shing");
        if (t >= te && t < te + .2f)
        {
            int k = RateN(140, dt);
            for (int j = 0; j < k; j++)
            {
                int i = j % 3; var slot = ps.World(new Vector3(.31f, .03f, ZC[i]));
                SparkBurst(slot, 1, ps.f + new Vector3(0, .6f, 0), .55f, 4, life: .7f, size: .85f);
            }
        }
    }
    void RetractFx(Pose ps, float te, float t, float dt)
    {
        if (!(t > te && t < te + .18f)) return;
        int k = RateN(50, dt);
        for (int j = 0; j < k; j++) SparkBurst(ps.World(new Vector3(.37f, .03f, ZC[j % 3])), 1, -ps.f + new Vector3(0, 1, 0), .5f, 2.2f, life: .5f, size: .7f);
    }
    void CutFx(Pose ps, float a, float b, bool second, float t, float dt)
    {
        if (t < a || t > b) return;
        for (int i = 0; i < 3; i++)
        {
            var tip = ps.World(TipLocal(i, ps.ext)); var lp = ToBody(tip);
            if (showImpact && Mathf.Abs(lp.x) < .36f && Mathf.Abs(lp.y) < .62f)
            {
                var mv = second ? new Vector3(.6f, .8f, .6f) : new Vector3(.6f, -.8f, .6f);
                SparkBurst(tip, RateN(260, dt), mv, .7f, 4.5f, size: .9f);
                Shavings(tip, RateN(70, dt), new Vector3(.2f, .4f, 1), 2.5f, woodChipColor);
                Shavings(tip, RateN(40, dt), new Vector3(.3f, .5f, 1), 3, shavingColor);
            }
            if (tip.y < .14f)
            {
                SparkBurst(new Vector3(tip.x, .03f, tip.z), RateN(200, dt), new Vector3(.8f, .6f, .3f), .5f, 3.5f, size: .8f);
                if (Chance(.3f, dt))
                    Emit(dust, new Vector3(tip.x, .04f, tip.z), new Vector3(Rnd(0, .8f), Rnd(.3f, .8f), Rnd(-.3f, .3f)), .7f, .2f, ploughDustColor, ploughDustColor, .4f, grow: 1.6f, drag: 2.5f, fadeIn: .04f);
            }
        }
    }

    // 在 [t0, t1] 之间按 1/300 s 子步采样姿态，喂给刀光与爪痕（慢放 / 低帧率时月牙依旧圆滑）
    void SampleStroke(bool upper, float t0, float t1, float a, float b, int gashBase)
    {
        float lo = Mathf.Max(t0, a - .001f), hi = Mathf.Min(t1, b + .06f); if (hi <= lo) return;
        int n = Mathf.Max(1, Mathf.CeilToInt((hi - lo) * 300));
        int key = upper ? 0 : 1;
        for (int s = 1; s <= n; s++)
        {
            float tt = lo + (hi - lo) * s / n; var ps = upper ? PoseA(tt) : PoseB(tt);
            for (int i = 0; i < 3; i++)
            {
                Vector3 tip = ps.World(TipLocal(i, ps.ext)), inn = ps.World(InnerLocal(i, ps.ext));
                if (tt <= b) trails[key][i].Add(tip, inn, tt);
                if (tt <= b + .001f)
                {
                    var lp = ToBody(tip);
                    if (showImpact && Mathf.Abs(lp.x) < .34f && Mathf.Abs(lp.y) < .6f && tip.z < .7f) bodyGash[gashBase + i].Add(new Vector3(lp.x, lp.y, DUMMY_FACE_Z + .004f));
                    if (tip.y < .14f) { groundGash[gashBase + i].Add(new Vector3(tip.x, .012f, tip.z + (i - 1) * .14f)); GroundMarkCount++; }
                }
            }
            if (tt <= b) fans[key].Add(ps.World(TipLocal(1, ps.ext)), ps.World(new Vector3(.3f, .03f, 0)), tt);
        }
    }
    static Vector3 TipLocal(int i, float e) => new Vector3(CLAW_B + CLAW_L * e, .03f - HOOK, ZC[i]);
    static Vector3 InnerLocal(int i, float e) => new Vector3(CLAW_B + CLAW_L * e - .38f, .03f - HOOK * .3f, ZC[i]);
    Vector3 ToBody(Vector3 p) => p - new Vector3(DUMMY_X, 1.25f, 0);

    // ================================================================
    // 动作关键帧（网页版 poseA / poseB，网页坐标）
    Pose PoseA(float t) => AdjustOrigin(RawPoseA(t), t, timing.slash1Start);
    Pose PoseB(float t) => AdjustOrigin(RawPoseB(t), t, timing.dashB);
    Pose AdjustOrigin(Pose pose, float t, float dashEnd)
    {
        float weight = t < timing.back ? 1f - EaseInOut(Seg(t, timing.dash, dashEnd)) : EaseInOut(Seg(t, timing.back, timing.gone));
        pose.p.x += originShift * weight;
        return pose;
    }
    Pose RawPoseA(float t)
    {
        var T = timing;
        Vector3 A0 = V(C.x, 1.95f, 1.4f), Aw = V(C.x, 2.2f, 1.65f), Ah = V(C.x, C.y, KN), Ar = V(C.x, C.y + .06f, KN + .32f);
        float k;
        if (t < T.appear) return new Pose(A0, V(0, .15f, -1), UP0, BackOut(Seg(t, 0, T.appear)));
        if (t < T.wind) { k = EaseOut(Seg(t, T.appear, T.wind)); return new Pose(L(A0, Aw, k), L(V(0, .15f, -1), V(0, .4f, -1), k), UP0); }
        if (t < T.hit) { k = EaseIn(Seg(t, T.wind, T.hit)); return new Pose(Qb(Aw, V(C.x, 2.1f, 1.05f), Ah, k), L(V(0, .4f, -1), V(0, 0, -1), k), UP0); }
        if (t < T.recoil) { k = Seg(t, T.hit, T.recoil); float j = Mathf.Sin(k * 60) * .03f * (1 - k); return new Pose(L(Ah, Ar, EaseOut(k)) + V(0, j, 0), V(0, j * 2, -1), UP0); }
        if (t < T.turn) { k = EaseInOut(Seg(t, T.recoil, T.turn)); float angle = k * Mathf.PI * .5f; return new Pose(L(Ar, AS, k), V(Mathf.Sin(angle), .05f, -Mathf.Cos(angle)), L(UP0, UPS, k)); }
        float ext = t < T.retractA ? ClawExt(t, T.extendA) : 1 - EaseIn(Seg(t, T.retractA, T.retractA + .2f));
        if (t < T.pull) return new Pose(AS + V(0, Mathf.Sin((t - T.turn) * 9) * .02f, 0), V(1, .05f, 0), UPS, 1, ext);
        var S0 = StrokePose(S1, 0, true); Vector3 APull = AS + V(-.3f, .12f, 0);
        if (t < T.dash) { k = EaseOut(Seg(t, T.pull, T.dash)); return new Pose(L(AS, APull, k), L(V(1, .05f, 0), V(1, .25f, 0), k), UPS, 1, ext); }
        if (t < T.slash1Start) { k = EaseInOut(Seg(t, T.dash, T.slash1Start)); return new Pose(Qb(APull, V(0, 3.5f, 1.1f), S0.p, k), L(V(1, .25f, 0), S0.f, k), L(UPS, UPC, k), 1, ext); }
        if (t < T.slash1End) { var s = StrokePose(S1, Seg(t, T.slash1Start, T.slash1End), true); return new Pose(s.p, s.f, s.u, 1, ext); }
        var E = StrokePose(S1, 1, true); Vector3 E2 = E.p + V(.6f, 0, 0), Eo = E.p + V(-.6f, .4f, .3f);
        if (t < T.dragEnd) return new Pose(L(E.p, E2, EaseOut(Seg(t, T.slash1End, T.dragEnd))), E.f, UPC, 1, ext);   // 爪尖贴地拖行，犁出地面爪痕
        if (t < T.settleA) { k = EaseOut(Seg(t, T.dragEnd, T.settleA)); return new Pose(L(E2, Eo, k), L(E.f, V(1, -.3f, -.1f), k), UPC, 1, ext); }
        if (t < T.back) { k = EaseInOut(Seg(t, T.settleA, T.hoverA)); return new Pose(Qb(Eo, V(4.2f, 2.9f, 1.2f), AE, k), L(E.f, V(1, .1f, -.15f), k), L(UPC, UPS, k), 1, ext); }
        k = Seg(t, T.back, T.gone);
        return new Pose(Qb(AE, V(-.5f, 2.8f, .9f), AS, EaseInOut(k)), L(V(1, .1f, -.15f), V(1, .5f, .2f), k), UPS, 1 - EaseIn(k), 0);
    }
    Pose RawPoseB(float t)
    {
        var T = timing;
        Vector3 B0 = V(C.x, 1.95f, -1.4f), Bw = V(C.x, 2.2f, -1.65f), Bh = V(C.x, C.y, -KN), Br = V(C.x, C.y + .06f, -KN - .32f);
        float k;
        if (t < T.appear) return new Pose(B0, V(0, .15f, 1), UP0, BackOut(Seg(Mathf.Max(0, t - .04f), 0, T.appear - .04f)));
        if (t < T.wind) { k = EaseOut(Seg(t, T.appear, T.wind)); return new Pose(L(B0, Bw, k), L(V(0, .15f, 1), V(0, .4f, 1), k), UP0); }
        if (t < T.hit) { k = EaseIn(Seg(t, T.wind, T.hit)); return new Pose(Qb(Bw, V(C.x, 2.1f, -1.05f), Bh, k), L(V(0, .4f, 1), V(0, 0, 1), k), UP0); }
        if (t < T.recoil) { k = Seg(t, T.hit, T.recoil); float j = Mathf.Sin(k * 60 + 1) * .03f * (1 - k); return new Pose(L(Bh, Br, EaseOut(k)) + V(0, j, 0), V(0, j * 2, 1), UP0); }
        if (t < T.turn)
        {   // Left fist turns from inward-facing to the same forward direction as the right fist.
            k = EaseInOut(Seg(t, T.recoil, T.turn)); float angle = k * Mathf.PI * .5f;
            return new Pose(L(Br, BS, k), V(Mathf.Sin(angle), .05f, Mathf.Cos(angle)), L(UP0, UPS, k));
        }
        float ext = t < T.retractB ? ClawExt(t, T.extendB) : 1 - EaseIn(Seg(t, T.retractB, T.retractB + .2f));
        if (t < T.pull) return new Pose(BS + V(0, Mathf.Sin((t - T.turn) * 9 + 2) * .02f, 0), V(1, .05f, 0), UPS, 1, ext);
        var S0 = StrokePose(S2, 0, false); Vector3 BPull = BS + V(-.3f, -.05f, 0);
        if (t < T.dash) { k = EaseOut(Seg(t, T.pull, T.dash)); return new Pose(L(BS, BPull, k), V(1, .05f, 0), UPS, 1, ext); }
        if (t < T.dashB) { k = EaseInOut(Seg(t, T.dash, T.dashB)); return new Pose(Qb(BPull, V(0, .55f, .9f), S0.p, k), L(V(1, .05f, 0), S0.f, k), L(UPS, UPC, k), 1, ext); }
        if (t < T.slash2Start) { float w = Seg(t, T.dashB, T.slash2Start); return new Pose(S0.p + V(-.06f * w, -.03f * Mathf.Sin(w * 3), 0), S0.f, UPC, 1, ext); }
        if (t < T.slash2End) { var s = StrokePose(S2, Seg(t, T.slash2Start, T.slash2End), false); return new Pose(s.p, s.f, s.u, 1, ext); }
        var E = StrokePose(S2, 1, false); Vector3 Eo = E.p + V(.3f, .25f, 0);
        if (t < T.settleB) { k = EaseOut(Seg(t, T.slash2End, T.settleB)); return new Pose(L(E.p, Eo, k), E.f, UPC, 1, ext); }
        if (t < T.back) { k = EaseInOut(Seg(t, T.settleB, T.hoverB)); return new Pose(Qb(Eo, V(3.6f, .6f, 1.1f), BE, k), L(E.f, V(1, -.05f, -.15f), k), L(UPC, UPS, k), 1, ext); }
        k = Seg(t, T.back + .03f, T.gone);
        return new Pose(Qb(BE, V(-.5f, .8f, -.8f), BS, EaseInOut(k)), L(V(1, -.05f, -.15f), V(1, -.3f, .2f), k), UPS, 1 - EaseIn(k), 0);
    }
    // 斩击姿态：爪尖沿二次贝塞尔路径走；爪身与挥动方向成 45°（斜耙），拳套留在爪尖后方 REACH 处
    static Pose StrokePose(Vector3[] path, float k, bool first)
    {
        float s = first ? 1 - Mathf.Pow(1 - k, 1.8f) : 1 - Mathf.Pow(1 - k, 1.6f);
        Vector3 tip = Qb(path[0], path[1], path[2], s), d = QbD(path[0], path[1], path[2], s).normalized;
        float ang = first ? Mathf.PI / 4 : -Mathf.PI / 4, c = Mathf.Cos(ang), sn = Mathf.Sin(ang);
        var f = new Vector3(d.x * c - d.y * sn, d.x * sn + d.y * c, -.16f).normalized;
        return new Pose(tip - f * REACH + V(0, .04f, 0), f, UPC);
    }
    // 爪伸出：0.17 s 冲出带一点过冲回弹
    static float ClawExt(float t, float t0) { float k = Seg(t, t0, t0 + .17f); return k <= 0 ? 0 : k < 1 ? BackOut(k, 1.2f) : 1; }

    void ApplyPose(Fist F, Pose ps)
    {
        F.root.localPosition = M(ps.p);
        F.root.localRotation = Quaternion.LookRotation(-M(ps.bz), M(ps.by));   // 网页旋转 R 的镜像 = [Mx, My, -Mz]
        F.root.localScale = Vector3.one * Mathf.Max(.0001f, ps.s);
        F.root.gameObject.SetActive(ps.s > .01f);
        bool show = ps.ext > .001f;
        for (int i = 0; i < 3; i++)
        {
            F.claws[i].gameObject.SetActive(show);
            F.claws[i].localPosition = M(new Vector3(CLAW_B - CLAW_L * (1 - Mathf.Min(1.08f, ps.ext)), .03f, ZC[i]));
        }
    }
    static void HideFist(Fist F) { F.root.gameObject.SetActive(false); }
    // 高光带：网页 uGlint（沿爪身 x 的位置，-1 = 关），用 _BaseMap_ST 平移高光贴图（贴图覆盖 x - uGlint ∈ [-1, 1]）
    void SetGlint(Fist F, float g) => F.clawMat.SetVector(ID_BaseMapST, new Vector4(.5f, 1, .5f - g * .5f, 0));

    // ================================================================
    // 粒子发射（网页坐标）
    void Emit(PartPool pool, Vector3 p, Vector3 v, float life, float size, Color c0, Color c1, float a = 1, float grow = 0, float stretch = 0,
              float grav = 0, float drag = 0, float fadeIn = 0, float fadePow = 2, bool floor = false)
        => pool.Emit(new Part { p = p, v = v, life = life, size = size, c0 = c0, c1 = c1, a = a, grow = grow, stretch = stretch, grav = grav, drag = drag, fadeIn = fadeIn, fadePow = fadePow, floor = floor });
    // 速度拉伸的实体火花：45% 白热（白 → 橙），其余（淡黄 → 暗红）
    void SparkBurst(Vector3 pos, int n, Vector3 dir, float spread, float speed, float life = 1, float size = 1)
    {
        var dn = dir.normalized;
        for (int i = 0; i < n; i++)
        {
            var v = dn * (Rnd(.3f, 1) * speed) + new Vector3(Rnd(-1, 1), Rnd(-1, 1), Rnd(-1, 1)) * (speed * spread);
            bool hot = Rnd01() < .45f;
            Emit(sparks, pos + new Vector3(Rnd(-.03f, .03f), Rnd(-.03f, .03f), Rnd(-.03f, .03f)), v, Rnd(.25f, .6f) * life, Rnd(.022f, .038f) * size,
                hot ? sparkWhite : sparkHot, hot ? sparkOrange : sparkEmber, 1, stretch: Rnd(.025f, .045f), grav: 7, drag: 1.5f, fadePow: 3, floor: true);
        }
    }
    // 金属屑 / 木屑：短拉伸的小碎片，重力大，落地弹跳
    void Shavings(Vector3 pos, int n, Vector3 dir, float speed, Color col)
    {
        var c1 = new Color(col.r * .7f, col.g * .7f, col.b * .7f, 1);
        for (int i = 0; i < n; i++)
            Emit(sparks, pos, dir * (Rnd(.3f, 1) * speed) + new Vector3(Rnd(-1, 1), Rnd(-.3f, 1.2f), Rnd(-1, 1)) * (speed * .5f), Rnd(.5f, 1.0f), Rnd(.025f, .045f),
                col, c1, 1, stretch: Rnd(.006f, .014f), grav: 9, drag: 2, fadePow: 4, floor: true);
    }
    // 地面尘浪：沿地面向外扩散的柔边尘团
    void DustPuff(Vector3 pos, int n, float r, float speed, float up = .6f, float life = 1, float size = 1, float a = .45f)
    {
        for (int i = 0; i < n; i++)
        {
            float ang = Rnd(0, Mathf.PI * 2); var d = new Vector3(Mathf.Cos(ang), 0, Mathf.Sin(ang));
            Emit(dust, pos + d * Rnd(0, r), d * (Rnd(.4f, 1) * speed) + new Vector3(0, Rnd(.2f, .8f) * up, 0), Rnd(.6f, 1.1f) * life, Rnd(.25f, .45f) * size,
                dustColor, dustColorEnd, a, grow: 1.4f, drag: 3, fadeIn: .05f, fadePow: 1.5f);
        }
    }
    // Non-ground clash rings face the left/right collision axis; the stage's attack direction remains unchanged.
    void Shock(Vector3 pos, bool ground, float size, float life, Color col, float w, float a)
    {
        RingFx r = null; foreach (var x in rings) if (!x.on) { r = x; break; }
        if (r == null) { r = rings[0]; foreach (var x in rings) if (x.age / x.life > r.age / r.life) r = x; }
        r.on = true; r.age = 0; r.life = life; r.a = a;
        r.tr.gameObject.SetActive(true);
        r.tr.localPosition = M(pos); r.tr.localRotation = ground ? Quaternion.Euler(90, 0, 0) : Quaternion.identity;
        r.tr.localScale = Vector3.one * (size * 2);
        r.m.SetColor(ID_BaseColor, col); r.m.SetFloat(ID_W, w); r.m.SetFloat(ID_R, .2f); r.m.SetFloat(ID_A, a);
    }
    void UpdateRings(float dt)
    {
        foreach (var r in rings)
        {
            if (!r.on) continue;
            r.age += dt; float k = r.age / r.life;
            if (k >= 1) { r.on = false; r.tr.gameObject.SetActive(false); continue; }
            r.m.SetFloat(ID_R, .2f + .75f * EaseOut(k)); r.m.SetFloat(ID_A, r.a * (1 - k) * (1 - k));
        }
    }
    // 撞击闪片：锯齿星形实体贴片（白芯橙边，普通混合，非发光），面向相机、随机旋转、略放大并淡出
    void Flash(Vector3 pos, float size, float life)
    {
        FlashFx f = null; foreach (var x in flashes) if (!x.on) { f = x; break; }
        if (f == null) f = flashes[0];
        f.on = true; f.age = 0; f.life = life; f.size = size; f.rot = Rnd(0, 6);
        f.tr.gameObject.SetActive(true); f.tr.localPosition = M(pos); f.tr.localScale = Vector3.one * (size * .7f);
        f.m.SetColor(ID_BaseColor, Color.white);
    }
    void UpdateFlashes(float dt)
    {
        foreach (var f in flashes)
        {
            if (!f.on) continue;
            f.age += dt; float k = f.age / f.life;
            if (k >= 1) { f.on = false; f.tr.gameObject.SetActive(false); continue; }
            f.tr.localScale = Vector3.one * (f.size * (.7f + .5f * k));
            f.m.SetColor(ID_BaseColor, new Color(1, 1, 1, 1 - k * k));
        }
    }
    void SetGashOpacity(float v)
    {
        foreach (var (m, c) in new[] { (bodyRimMat, bodyGashRim), (bodyCutMat, bodyGashCut), (groundRimMat, groundGashRim), (groundCutMat, groundGashCut) })
        { var cc = c; cc.a = v; m.SetColor(ID_BaseColor, cc); }
    }
    void Sfx(string name)
    {
        playedSounds.Add(name);
        if (sound && sfx) sfx.PlayOneShot(clips.Get(name), volume);
    }

    // ================================================================
    // 资源生成：材质 / 贴图
    // ================================================================
    void BuildMaterials()
    {
        chromeMat = Own(LitMat("SteelClaw_Chrome", chromeColor, 1, 1 - .12f));
        brushedMat = Own(LitMat("SteelClaw_Brushed", brushedColor, 1, 1));
        brushedMat.SetTexture("_MetallicGlossMap", brushTex); brushedMat.EnableKeyword("_METALLICSPECGLOSSMAP");   // 拉丝纹：smoothness = 1 - 0.42 × 拉丝灰度（网页 roughness .42 × roughnessMap）
        scaleMat = Own(LitMat("SteelClaw_Scale", scaleColor, 1, 1 - .26f));
        gunMat = Own(LitMat("SteelClaw_Gunmetal", gunmetalColor, 1, 1 - .38f));
        palmMat = Own(LitMat("SteelClaw_Palm", palmColor, 1, 1 - .48f));
        slotMat = Own(LitMat("SteelClaw_Slot", slotColor, .6f, .5f));
        bodyRimMat = Own(LitTransparent("SteelClaw_BodyGashRim", bodyGashRim, 1));
        bodyCutMat = Own(LitTransparent("SteelClaw_BodyGashCut", bodyGashCut, 2));
        groundRimMat = Own(LitTransparent("SteelClaw_GroundGashRim", groundGashRim, 1));
        groundCutMat = Own(LitTransparent("SteelClaw_GroundGashCut", groundGashCut, 2));
        sparkMat = Own(MakeFxMat(particleShader, 0, 6)); sparkMat.name = "SteelClaw_Sparks";
        dustMat = Own(MakeFxMat(particleShader, 1, 3)); dustMat.name = "SteelClaw_Dust";
        trailMat = Own(new Material(trailShader) { name = "SteelClaw_Trail" }); trailMat.renderQueue = (int)RenderQueue.Transparent + 5;
        trailMat.SetColor(ID_BaseColor, Color.white);
    }
    // 每拳一份钢爪材质（高光带各走各的）：镜面钢 + 自发光贴图 = 沿刃身移动的高光带（只提亮颜色，不发光）
    Material ClawMat()
    {
        var m = Own(LitMat("SteelClaw_Claw", clawColor, 1, .9f));
        m.SetTexture("_EmissionMap", glintTex); m.SetColor("_EmissionColor", glintColor); m.EnableKeyword("_EMISSION");
        m.SetVector(ID_BaseMapST, new Vector4(.5f, 1, 1.5f, 0));
        return m;
    }
    void ApplyColors()
    {
        chromeMat.SetColor(ID_BaseColor, chromeColor); brushedMat.SetColor(ID_BaseColor, brushedColor); scaleMat.SetColor(ID_BaseColor, scaleColor);
        gunMat.SetColor(ID_BaseColor, gunmetalColor); palmMat.SetColor(ID_BaseColor, palmColor); slotMat.SetColor(ID_BaseColor, slotColor);
        foreach (var F in new[] { FA, FB }) { F.clawMat.SetColor(ID_BaseColor, clawColor); F.clawMat.SetColor("_EmissionColor", glintColor); }
    }
    Material LitMat(string name, Color col, float metallic, float smoothness)
    {
        var m = new Material(litShader) { name = name };
        m.SetColor(ID_BaseColor, col); m.SetFloat("_Metallic", metallic); m.SetFloat("_Smoothness", smoothness);
        return m;
    }
    // 爪痕：URP/Lit 透明（粗糙、普通混合、不写深度、双面），切口在翻边之上
    Material LitTransparent(string name, Color col, int queueOffset)
    {
        var m = LitMat(name, col, 0, .1f);
        m.SetFloat("_Surface", 1); m.SetFloat("_Blend", 0);
        m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha); m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
        m.SetFloat("_SrcBlendAlpha", (float)BlendMode.One); m.SetFloat("_DstBlendAlpha", (float)BlendMode.OneMinusSrcAlpha);
        m.SetFloat("_ZWrite", 0); m.SetFloat("_Cull", (float)CullMode.Off); m.SetOverrideTag("RenderType", "Transparent");
        m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); m.DisableKeyword("_ALPHAPREMULTIPLY_ON");
        m.renderQueue = (int)RenderQueue.Transparent + queueOffset;
        return m;
    }
    static Material MakeFxMat(Shader sh, int mode, int queueOffset)
    {
        var m = new Material(sh); m.SetFloat(ID_Mode, mode); m.SetColor(ID_BaseColor, Color.white);
        m.renderQueue = (int)RenderQueue.Transparent + queueOffset; return m;
    }

    void BuildTextures()
    {
        // 拉丝金属：网页 canvas 512×128，底色 #6a6a6a + 900 道 1px 横向灰线（50% 透明）；只用灰度 → MetallicGlossMap（R = 金属度 1，A = 光滑度）
        const int BW = 512, BH = 128; var g = new float[BW * BH];
        for (int i = 0; i < g.Length; i++) g[i] = 106 / 255f;
        for (int i = 0; i < 900; i++)
        {
            float v = (70 + (int)(Rnd01() * 90)) / 255f; int x0 = (int)(Rnd01() * BW), y = (int)(Rnd01() * BH), len = (int)(40 + Rnd01() * 200);
            for (int x = x0; x < Mathf.Min(BW, x0 + len); x++) g[y * BW + x] = g[y * BW + x] * .5f + v * .5f;
        }
        var bp = new Color[BW * BH];
        for (int y = 0; y < BH; y++) for (int x = 0; x < BW; x++) bp[(BH - 1 - y) * BW + x] = new Color(1, 0, 0, 1 - .42f * g[y * BW + x]);
        brushTex = Own(new Texture2D(BW, BH, TextureFormat.RGBA32, true, true) { wrapMode = TextureWrapMode.Repeat, name = "SteelClaw_Brushed" });
        brushTex.SetPixels(bp); brushTex.Apply();

        // 高光带：u ∈ [0, 1] 对应 (爪身 x - uGlint) ∈ [-1, 1]，带宽同网页 1 - smoothstep(0, .07, |d|)
        const int GW = 1024; var gp = new Color[GW];
        for (int i = 0; i < GW; i++) { float d = Mathf.Abs(((i + .5f) / GW - .5f) * 2); float k = Mathf.Clamp01(d / .07f); float e = 1 - k * k * (3 - 2 * k); gp[i] = new Color(e, e, e, 1); }
        glintTex = Own(new Texture2D(GW, 1, TextureFormat.RGBA32, false, true) { wrapMode = TextureWrapMode.Clamp, name = "SteelClaw_Glint" });
        glintTex.SetPixels(gp); glintTex.Apply();

        // 撞击闪片：三层锯齿九角星（橙 → 金 → 白芯），外角半径随机 75–100%，逐层 source-over，3×3 超采样抗锯齿
        const int SW = 256; var dst = new Color[SW * SW];
        var layers = new (float R, float r, Color col)[] { (124, 40, starOuterColor), (96, 30, starMidColor), (64, 22, starCoreColor) };
        foreach (var (R, r, col) in layers)
        {
            const int n = 9; var poly = new Vector2[n * 2];
            for (int i = 0; i < n * 2; i++)
            {
                float a = i / (float)(n * 2) * Mathf.PI * 2 + .2f, rr = (i % 2 == 1 ? r : R) * (i % 2 == 1 ? 1 : .75f + .25f * Rnd01());
                poly[i] = new Vector2(128 + Mathf.Cos(a) * rr, 128 + Mathf.Sin(a) * rr);
            }
            for (int y = 0; y < SW; y++) for (int x = 0; x < SW; x++)
            {
                float dx = x + .5f - 128, dy = y + .5f - 128; if (dx * dx + dy * dy > (R + 2) * (R + 2)) continue;
                int hits = 0;
                for (int sy = 0; sy < 3; sy++) for (int sx = 0; sx < 3; sx++) if (InPoly(poly, x + (sx + .5f) / 3, y + (sy + .5f) / 3)) hits++;
                if (hits == 0) continue;
                float sa = hits / 9f; var d = dst[y * SW + x]; float oa = sa + d.a * (1 - sa);
                dst[y * SW + x] = new Color((col.r * sa + d.r * d.a * (1 - sa)) / oa, (col.g * sa + d.g * d.a * (1 - sa)) / oa, (col.b * sa + d.b * d.a * (1 - sa)) / oa, oa);
            }
        }
        starTex = Own(new Texture2D(SW, SW, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, name = "SteelClaw_Star" });
        starTex.SetPixels(dst); starTex.Apply();
    }
    static bool InPoly(Vector2[] p, float x, float y)
    {
        bool inside = false;
        for (int i = 0, j = p.Length - 1; i < p.Length; j = i++)
            if ((p[i].y > y) != (p[j].y > y) && x < (p[j].x - p[i].x) * (y - p[i].y) / (p[j].y - p[i].y) + p[i].x) inside = !inside;
        return inside;
    }

    // ================================================================
    // 资源生成：拳套 / 钢爪 / 占位角色（网页坐标建模，写入网格时 z 取反）
    // ================================================================
    Fist BuildFist(string name)
    {
        var F = new Fist();
        F.root = new GameObject(name).transform; F.root.SetParent(stage, false);
        foreach (var (mesh, mat) in FistMeshes()) AddMesh(mat.name, F.root, mesh, mat, true);
        F.clawMat = ClawMat();
        for (int i = 0; i < 3; i++)
        {
            F.claws[i] = AddMesh("Claw" + i, F.root, clawMesh, F.clawMat, true).transform;
            F.claws[i].localPosition = M(new Vector3(CLAW_B - CLAW_L, .03f, ZC[i]));
            F.claws[i].gameObject.SetActive(false);
        }
        return F;
    }
    List<(Mesh, Material)> fistMeshes; Mesh clawMesh;
    // 两只拳套共用同一组网格（每种材质一张合并网格）
    List<(Mesh, Material)> FistMeshes()
    {
        if (fistMeshes != null) return fistMeshes;
        MeshData chrome = new MeshData(), brushed = new MeshData(), scl = new MeshData(), gun = new MeshData(), palm = new MeshData(), dark = new MeshData();
        // 掌芯（暗色，填满指缝之间的空隙）+ 手背甲板
        palm.Add(RoundedBox(.46f, .36f, .5f, .08f, 3), V(-.02f, -.05f, 0));
        brushed.Add(RoundedBox(.4f, .14f, .54f, .06f, 4), V(-.08f, .13f, 0));
        // 四指握拳：近节（向前）→ 中节（向下，构成拳面）→ 远节（向后卷入掌心）；指节为镜面铬圆包 + 指虎棱 + 尖刺
        var prox = RoundedBox(.2f, .16f, .112f, .045f, 3); var mid = RoundedBox(.14f, .2f, .108f, .045f, 3); var dist = RoundedBox(.15f, .1f, .1f, .04f, 3);
        var knk = Sphere(.068f, 18, 12); var ridge = RoundedBox(.05f, .07f, .118f, .02f, 3); var spike = Cylinder(0, .032f, .09f, 5);
        float[] fz = { -.1875f, -.0625f, .0625f, .1875f };
        for (int i = 0; i < 4; i++)
        {
            float z = fz[i], dz = (i - 1.5f) * -.008f;
            brushed.Add(prox, V(.19f, .09f, z)); brushed.Add(mid, V(.29f, -.07f, z + dz)); brushed.Add(dist, V(.19f, -.2f, z + dz), V(0, 0, -.2f));
            chrome.Add(knk, V(.3f, .1f, z), Vector3.zero, V(1, .95f, .8f));
            chrome.Add(ridge, V(.355f, .13f, z)); chrome.Add(spike, V(.385f, .15f, z), V(0, 0, -Mathf.PI / 2 + .35f));
        }
        // 指缝爪槽
        foreach (float z in ZC) dark.Add(Box(.05f, .1f, .03f), V(.345f, .03f, z));
        // 拇指（+Z 侧，横压在中节前下方）
        chrome.Add(RoundedBox(.3f, .11f, .12f, .05f, 3), V(.17f, -.17f, .2f), V(0, .55f, 0));
        // 腕环 + 小臂护甲 + 肘端翻边 + 肘端封盖
        chrome.Add(Torus(.215f, .035f, 10, 28), V(-.31f, 0, 0), V(0, Mathf.PI / 2, 0));
        gun.Add(Cylinder(.235f, .2f, .62f, 28), V(-.63f, 0, 0), V(0, 0, Mathf.PI / 2));
        chrome.Add(Torus(.24f, .04f, 10, 28), V(-.95f, 0, 0), V(0, Mathf.PI / 2, 0));
        brushed.Add(Sphere(.235f, 24, 12, 0, Mathf.PI / 2), V(-.95f, 0, 0), V(0, 0, Mathf.PI / 2), V(1, .35f, 1));
        // 龙鳞：小臂 5 圈 × 12 片交错鳞片（尖朝手，尾部翘起）+ 手背 2 × 4 片
        var scaleGeo = ScaleGeo();
        for (int i = 0; i < 5; i++) for (int j = 0; j < 12; j++)
        {
            float x = -.88f + i * .115f, phi = (j + (i % 2) * .5f) / 12 * Mathf.PI * 2, r = .2f + (-.32f - x) / .62f * .035f + .006f;
            var nrm = V(0, Mathf.Cos(phi), Mathf.Sin(phi)); var X = V(1, 0, 0);
            var Xt = (X + nrm * .2f).normalized; var Zt = (nrm - X * .2f).normalized; var Yt = Vector3.Cross(Zt, Xt);
            scl.AddBasis(scaleGeo, Xt, Yt, Zt, V(x, nrm.y * r, nrm.z * r));
        }
        for (int i = 0; i < 2; i++) for (int j = 0; j < 4; j++)
            scl.AddBasis(scaleGeo, V(1, 0, 0), V(0, 0, -1), V(0, 1, 0), V(-.2f + i * .1f, .2f, -.19f + j * .125f + (i % 2) * .06f - .03f));
        // 背鳍（龙脊）
        var fin = Cylinder(0, .06f, .22f, 4);
        float[] fx = { -.45f, -.66f, -.86f };
        for (int i = 0; i < 3; i++) chrome.Add(fin, V(fx[i], .29f - i * .005f, 0), V(0, 0, .6f), V(1, 1 - i * .12f, .28f));

        fistMeshes = new List<(Mesh, Material)> {
            (Own(palm.ToMesh("SteelClaw_Palm")), palmMat), (Own(brushed.ToMesh("SteelClaw_Brushed")), brushedMat), (Own(chrome.ToMesh("SteelClaw_Chrome")), chromeMat),
            (Own(gun.ToMesh("SteelClaw_Forearm")), gunMat), (Own(scl.ToMesh("SteelClaw_Scales")), scaleMat), (Own(dark.ToMesh("SteelClaw_Slots")), slotMat) };
        clawMesh = Own(ClawGeo().ToMesh("SteelClaw_Claw"));
        return fistMeshes;
    }

    // 弯钩钢爪：菱形截面（上脊 / 两侧 / 下刃），沿 +X 渐尖，末端向 -Y 微钩；四个面各自独立顶点 → 刃面分明的硬朗高光。
    // uv.x = 沿爪身的 x（高光带用）
    static MeshData ClawGeo()
    {
        const int N = 28; var rings = new Vector3[N + 1][];
        for (int i = 0; i <= N; i++)
        {
            float s = i / (float)N, x = s * CLAW_L, cy = -HOOK * Mathf.Pow(s, 2.6f), h = .1f * Mathf.Pow(1 - s, .75f) + .004f, w = .042f * Mathf.Pow(1 - s, .8f) + .003f;
            rings[i] = new[] { V(x, cy + h * .38f, 0), V(x, cy, w), V(x, cy - h * .62f, 0), V(x, cy, -w) };
        }
        var md = new MeshData();
        for (int f = 0; f < 4; f++)
        {
            int a = f, b = (f + 1) % 4, bas = md.v.Count;
            var fn = new Vector3[N];   // 每段的面法线（朝外）
            for (int i = 0; i < N; i++)
            {
                Vector3 p0 = rings[i][a], q0 = rings[i][b], p1 = rings[i + 1][a];
                var n = Vector3.Cross(p1 - p0, q0 - p0).normalized;
                var mid = (p0 + q0) * .5f; var axis = V(mid.x, -HOOK * Mathf.Pow(mid.x / CLAW_L, 2.6f), 0);
                if (Vector3.Dot(n, mid - axis) < 0) n = -n;
                fn[i] = n;
            }
            for (int i = 0; i <= N; i++)
            {
                var n = (fn[Mathf.Max(0, i - 1)] + fn[Mathf.Min(N - 1, i)]).normalized;
                md.v.Add(rings[i][a]); md.n.Add(n); md.uv.Add(new Vector2(rings[i][a].x, 0));
                md.v.Add(rings[i][b]); md.n.Add(n); md.uv.Add(new Vector2(rings[i][b].x, 1));
            }
            for (int i = 0; i < N; i++) { int k = bas + i * 2; md.Tri(k, k + 1, k + 2); md.Tri(k + 1, k + 3, k + 2); }
        }
        return md;
    }

    // 龙鳞：尖盾形轮廓（四段二次曲线，每段 6 分）挤出 0.008 + 倒角 0.012（2 段），平面着色（同网页 ExtrudeGeometry）
    static MeshData ScaleGeo()
    {
        var pts = new List<Vector2>(); Vector2 cur = new Vector2(-.055f, 0);
        var curves = new[] { (new Vector2(-.05f, .05f), new Vector2(0, .052f)), (new Vector2(.05f, .045f), new Vector2(.075f, 0)),
                             (new Vector2(.05f, -.045f), new Vector2(0, -.052f)), (new Vector2(-.05f, -.05f), new Vector2(-.055f, 0)) };
        foreach (var (c, e) in curves)
        {
            for (int i = 0; i < 6; i++) { float t = i / 6f; pts.Add(cur * ((1 - t) * (1 - t)) + c * (2 * (1 - t) * t) + e * (t * t)); }
            cur = e;
        }
        int n = pts.Count; var cen = Vector2.zero; foreach (var p in pts) cen += p; cen = cen * (1f / n);
        // 每个轮廓点的外扩方向（相邻两边外法线的角平分线，按 1/cos 放大，使两边都外扩同样距离）
        var off = new Vector2[n];
        for (int i = 0; i < n; i++)
        {
            Vector2 p = pts[i], a = pts[(i + n - 1) % n], b = pts[(i + 1) % n];
            Vector2 n1 = OutN(a, p, cen), n2 = OutN(p, b, cen), m = (n1 + n2).normalized;
            float cs = Mathf.Max(.3f, Dot2(m, n1)); off[i] = m * (1 / cs);
        }
        const float BT = .012f, BS = .012f, DEPTH = .008f;
        var loops = new List<(float z, float o)>();
        for (int b = 0; b <= 2; b++) { float t = b / 2f; loops.Add((-BT * Mathf.Cos(t * Mathf.PI / 2), BS * Mathf.Sin(t * Mathf.PI / 2))); }
        loops.Add((DEPTH, BS));
        for (int b = 1; b >= 0; b--) { float t = b / 2f; loops.Add((DEPTH + BT * Mathf.Cos(t * Mathf.PI / 2), BS * Mathf.Sin(t * Mathf.PI / 2))); }
        Vector3 P(int li, int i) { var q = pts[i] + off[i] * loops[li].o; return V(q.x, q.y, loops[li].z); }
        var center = V(cen.x, cen.y, DEPTH * .5f);
        var md = new MeshData();
        for (int li = 0; li < loops.Count - 1; li++)
            for (int i = 0; i < n; i++)
            {
                int j = (i + 1) % n;
                md.FlatTri(P(li, i), P(li, j), P(li + 1, j), center); md.FlatTri(P(li, i), P(li + 1, j), P(li + 1, i), center);
            }
        Vector3 c0 = V(cen.x, cen.y, loops[0].z), c1 = V(cen.x, cen.y, loops[loops.Count - 1].z);
        for (int i = 0; i < n; i++)
        {
            int j = (i + 1) % n;
            md.FlatTri(c0, P(0, i), P(0, j), center); md.FlatTri(c1, P(loops.Count - 1, j), P(loops.Count - 1, i), center);
        }
        return md;
    }
    static float Dot2(Vector2 a, Vector2 b) => a.x * b.x + a.y * b.y;
    static Vector2 OutN(Vector2 a, Vector2 b, Vector2 cen)
    {
        var d = b - a; var n = new Vector2(d.y, -d.x).normalized; var mid = (a + b) * .5f;
        return Dot2(n, mid - cen) < 0 ? n * -1 : n;
    }

    GameObject AddMesh(string name, Transform parent, Mesh mesh, Material mat, bool shadows)
    {
        var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
        go.transform.SetParent(parent, false);
        go.GetComponent<MeshFilter>().sharedMesh = mesh;
        var mr = go.GetComponent<MeshRenderer>(); mr.sharedMaterial = mat;
        mr.shadowCastingMode = shadows ? ShadowCastingMode.On : ShadowCastingMode.Off; mr.receiveShadows = shadows;
        return go;
    }
    T Own<T>(T o) where T : Object { owned.Add(o); return o; }
    static Mesh Quad()
    {
        var m = new Mesh { name = "SteelClaw_Quad" };
        m.vertices = new[] { new Vector3(-.5f, -.5f, 0), new Vector3(.5f, -.5f, 0), new Vector3(-.5f, .5f, 0), new Vector3(.5f, .5f, 0) };
        m.uv = new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 1), new Vector2(1, 1) };
        m.colors = new[] { Color.white, Color.white, Color.white, Color.white };
        m.triangles = new[] { 0, 2, 1, 1, 2, 3 };
        m.RecalculateNormals(); m.RecalculateBounds(); return m;
    }

    // ================================================================
    // 程序化几何（网页坐标、右手系；同 three.js 各 Geometry 的参数含义）
    // ================================================================
    class MeshData
    {
        public readonly List<Vector3> v = new List<Vector3>(), n = new List<Vector3>(); public readonly List<Vector2> uv = new List<Vector2>(); public readonly List<int> t = new List<int>();
        public void Tri(int a, int b, int c) { t.Add(a); t.Add(b); t.Add(c); }
        // 平面着色三角形：法线取面法线并朝向远离 center 的一侧
        public void FlatTri(Vector3 a, Vector3 b, Vector3 c, Vector3 center)
        {
            var nn = Vector3.Cross(b - a, c - a); if (nn.sqrMagnitude < 1e-14f) return; nn = nn.normalized;
            if (Vector3.Dot(nn, (a + b + c) / 3 - center) < 0) nn = -nn;
            int k = v.Count; v.Add(a); v.Add(b); v.Add(c); n.Add(nn); n.Add(nn); n.Add(nn);
            uv.Add(Vector2.zero); uv.Add(Vector2.zero); uv.Add(Vector2.zero); Tri(k, k + 1, k + 2);
        }
        // 按 three.js Object3D 的 position / rotation（Euler XYZ）/ scale 变换后并入
        public void Add(MeshData s, Vector3 pos, Vector3 euler = default, Vector3 scale = default)
        {
            if (scale == Vector3.zero) scale = Vector3.one;
            int bas = v.Count;
            for (int i = 0; i < s.v.Count; i++)
            {
                v.Add(pos + RotXYZ(Vector3.Scale(s.v[i], scale), euler));
                n.Add(RotXYZ(new Vector3(s.n[i].x / scale.x, s.n[i].y / scale.y, s.n[i].z / scale.z), euler).normalized);
                uv.Add(s.uv[i]);
            }
            foreach (int i in s.t) t.Add(bas + i);
        }
        // 按 three.js Matrix4.makeBasis(X, Y, Z).setPosition(pos) 变换后并入（正交基）
        public void AddBasis(MeshData s, Vector3 X, Vector3 Y, Vector3 Z, Vector3 pos)
        {
            int bas = v.Count;
            for (int i = 0; i < s.v.Count; i++)
            {
                var p = s.v[i]; var q = s.n[i];
                v.Add(pos + X * p.x + Y * p.y + Z * p.z); n.Add((X * q.x + Y * q.y + Z * q.z).normalized); uv.Add(s.uv[i]);
            }
            foreach (int i in s.t) t.Add(bas + i);
        }
        public MeshData Moved(Vector3 pos) { var m = new MeshData(); m.Add(this, pos); return m; }
        // 转成 Unity 网格：z 取反（镜像到左手系），并按法线重排每个三角形的绕序（Unity 正面 = Cross(b - a, c - a) 朝外）
        public Mesh ToMesh(string name)
        {
            var vv = new List<Vector3>(v.Count); var nn = new List<Vector3>(n.Count);
            for (int i = 0; i < v.Count; i++) { vv.Add(M(v[i])); nn.Add(M(n[i])); }
            var tt = new List<int>(t.Count);
            for (int i = 0; i < t.Count; i += 3)
            {
                int a = t[i], b = t[i + 1], c = t[i + 2];
                var fn = Vector3.Cross(vv[b] - vv[a], vv[c] - vv[a]);
                if (fn.sqrMagnitude < 1e-16f) continue;   // 退化三角形（锥尖等）
                if (Vector3.Dot(fn, nn[a] + nn[b] + nn[c]) < 0) { int k = b; b = c; c = k; }
                tt.Add(a); tt.Add(b); tt.Add(c);
            }
            var m = new Mesh { name = name, indexFormat = vv.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
            m.SetVertices(vv); m.SetNormals(nn); m.SetUVs(0, uv); m.SetTriangles(tt, 0, true);
            m.RecalculateBounds();
            return m;
        }
    }
    // three.js Euler 'XYZ'：R = Rx · Ry · Rz（先绕 z，再绕 y，最后绕 x）
    static Vector3 RotXYZ(Vector3 p, Vector3 e)
    {
        if (e == Vector3.zero) return p;
        float c = Mathf.Cos(e.z), s = Mathf.Sin(e.z); p = new Vector3(p.x * c - p.y * s, p.x * s + p.y * c, p.z);
        c = Mathf.Cos(e.y); s = Mathf.Sin(e.y); p = new Vector3(p.x * c + p.z * s, p.y, -p.x * s + p.z * c);
        c = Mathf.Cos(e.x); s = Mathf.Sin(e.x); p = new Vector3(p.x, p.y * c - p.z * s, p.y * s + p.z * c);
        return p;
    }
    // 圆角盒（同 RoundedBoxGeometry 的外形）：细分盒面 → 夹到内盒 → 沿夹出方向推出 radius
    static MeshData RoundedBox(float w, float h, float d, float r, int seg)
    {
        var md = new MeshData(); var half = V(w / 2, h / 2, d / 2);
        r = Mathf.Min(r, Mathf.Min(half.x, Mathf.Min(half.y, half.z)) * .999f);
        var inner = half - V(r, r, r);
        float[] Axis(float hh, float ii)
        {
            var a = new List<float>();
            for (int k = 0; k <= seg; k++) a.Add(-ii - (hh - ii) * Mathf.Cos(k / (float)seg * Mathf.PI / 2));
            for (int k = 0; k <= seg; k++) a.Add(ii + (hh - ii) * Mathf.Sin(k / (float)seg * Mathf.PI / 2));
            return a.ToArray();
        }
        float[] ax = Axis(half.x, inner.x), ay = Axis(half.y, inner.y), az = Axis(half.z, inner.z);
        // 六个面：法线轴 n、两个面内轴 (u, v)
        for (int face = 0; face < 6; face++)
        {
            int nAxis = face / 2; float sign = face % 2 == 0 ? 1 : -1;
            int uAxis = (nAxis + 1) % 3, vAxis = (nAxis + 2) % 3;
            float[] ua = uAxis == 0 ? ax : uAxis == 1 ? ay : az, va = vAxis == 0 ? ax : vAxis == 1 ? ay : az;
            int bas = md.v.Count;
            for (int j = 0; j < va.Length; j++) for (int i = 0; i < ua.Length; i++)
            {
                var p = Vector3.zero; p[nAxis] = sign * half[nAxis]; p[uAxis] = ua[i]; p[vAxis] = va[j];
                var c = new Vector3(Mathf.Clamp(p.x, -inner.x, inner.x), Mathf.Clamp(p.y, -inner.y, inner.y), Mathf.Clamp(p.z, -inner.z, inner.z));
                var nn = (p - c).normalized;
                md.v.Add(c + nn * r); md.n.Add(nn); md.uv.Add(new Vector2(i / (float)(ua.Length - 1), j / (float)(va.Length - 1)));
            }
            int cols = ua.Length;
            for (int j = 0; j < va.Length - 1; j++) for (int i = 0; i < cols - 1; i++)
            {
                int a = bas + j * cols + i, b = a + 1, c2 = a + cols, d2 = c2 + 1;
                md.Tri(a, b, d2); md.Tri(a, d2, c2);
            }
        }
        return md;
    }
    static MeshData Box(float w, float h, float d) => RoundedBox(w, h, d, Mathf.Min(w, Mathf.Min(h, d)) * .002f, 1);
    // 同 SphereGeometry(radius, widthSegments, heightSegments, phiStart, phiLength, thetaStart, thetaLength)
    static MeshData Sphere(float rad, int ws, int hs, float thetaStart = 0, float thetaLen = Mathf.PI)
    {
        var md = new MeshData();
        for (int y = 0; y <= hs; y++)
        {
            float vv = y / (float)hs, th = thetaStart + vv * thetaLen;
            for (int x = 0; x <= ws; x++)
            {
                float u = x / (float)ws, ph = u * Mathf.PI * 2;
                var p = V(-rad * Mathf.Cos(ph) * Mathf.Sin(th), rad * Mathf.Cos(th), rad * Mathf.Sin(ph) * Mathf.Sin(th));
                md.v.Add(p); md.n.Add(rad > 0 ? (p / rad).normalized : Vector3.up); md.uv.Add(new Vector2(u, 1 - vv));
            }
        }
        int row = ws + 1;
        for (int y = 0; y < hs; y++) for (int x = 0; x < ws; x++)
        {
            int a = y * row + x + 1, b = y * row + x, c = (y + 1) * row + x, d = (y + 1) * row + x + 1;
            if (y != 0 || thetaStart > 0) md.Tri(a, b, d);
            if (y != hs - 1 || thetaStart + thetaLen < Mathf.PI) md.Tri(b, c, d);
        }
        return md;
    }
    // 同 CylinderGeometry(radiusTop, radiusBottom, height, radialSegments)（rTop = 0 即 ConeGeometry），带端盖
    static MeshData Cylinder(float rTop, float rBot, float h, int rs, bool caps = true)
    {
        var md = new MeshData(); float slope = (rBot - rTop) / h;
        for (int y = 0; y <= 1; y++)
        {
            float rr = y * (rBot - rTop) + rTop;
            for (int x = 0; x <= rs; x++)
            {
                float u = x / (float)rs, th = u * Mathf.PI * 2, s = Mathf.Sin(th), c = Mathf.Cos(th);
                md.v.Add(V(rr * s, -y * h + h / 2, rr * c)); md.n.Add(V(s, slope, c).normalized); md.uv.Add(new Vector2(u, 1 - y));
            }
        }
        for (int x = 0; x < rs; x++) { int a = x, b = x + rs + 1, c = x + rs + 2, d = x + 1; md.Tri(a, b, d); md.Tri(b, c, d); }
        if (!caps) return md;
        for (int top = 0; top < 2; top++)
        {
            float rr = top == 0 ? rTop : rBot, yy = top == 0 ? h / 2 : -h / 2, sg = top == 0 ? 1 : -1;
            if (rr <= 0) continue;
            int cen = md.v.Count; md.v.Add(V(0, yy, 0)); md.n.Add(V(0, sg, 0)); md.uv.Add(new Vector2(.5f, .5f));
            for (int x = 0; x <= rs; x++)
            {
                float th = x / (float)rs * Mathf.PI * 2;
                md.v.Add(V(rr * Mathf.Sin(th), yy, rr * Mathf.Cos(th))); md.n.Add(V(0, sg, 0)); md.uv.Add(new Vector2(Mathf.Cos(th) * .5f + .5f, Mathf.Sin(th) * .5f + .5f));
            }
            for (int x = 0; x < rs; x++) md.Tri(cen, cen + 1 + x, cen + 2 + x);
        }
        return md;
    }
    // 同 TorusGeometry(radius, tube, radialSegments, tubularSegments)：位于 XY 平面，轴为 Z
    static MeshData Torus(float R, float tube, int radial, int tubular)
    {
        var md = new MeshData();
        for (int j = 0; j <= radial; j++) for (int i = 0; i <= tubular; i++)
        {
            float u = i / (float)tubular * Mathf.PI * 2, vv = j / (float)radial * Mathf.PI * 2;
            var p = V((R + tube * Mathf.Cos(vv)) * Mathf.Cos(u), (R + tube * Mathf.Cos(vv)) * Mathf.Sin(u), tube * Mathf.Sin(vv));
            md.v.Add(p); md.n.Add((p - V(R * Mathf.Cos(u), R * Mathf.Sin(u), 0)).normalized); md.uv.Add(new Vector2(i / (float)tubular, j / (float)radial));
        }
        for (int j = 1; j <= radial; j++) for (int i = 1; i <= tubular; i++)
        {
            int a = (tubular + 1) * j + i - 1, b = (tubular + 1) * (j - 1) + i - 1, c = (tubular + 1) * (j - 1) + i, d = (tubular + 1) * j + i;
            md.Tri(a, b, d); md.Tri(b, c, d);
        }
        return md;
    }
    // 同 CapsuleGeometry(radius, length)：上下半球 + 圆柱（中心在原点）
    static MeshData Capsule(float r, float len)
    {
        var md = new MeshData();
        md.Add(Sphere(r, 16, 6, 0, Mathf.PI / 2), V(0, len / 2, 0));
        md.Add(Cylinder(r, r, len, 16, false), Vector3.zero);
        md.Add(Sphere(r, 16, 6, Mathf.PI / 2, Mathf.PI / 2), V(0, -len / 2, 0));
        return md;
    }

    // ================================================================
    // 小工具
    // ================================================================
    static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
    static Vector3 M(Vector3 p) => new Vector3(p.x, p.y, -p.z);   // 网页坐标 ↔ Unity 坐标（z 取反，自逆）
    static Vector3 L(Vector3 a, Vector3 b, float k) => a + (b - a) * k;
    static Vector3 Qb(Vector3 a, Vector3 b, Vector3 c, float t) => a * ((1 - t) * (1 - t)) + b * (2 * (1 - t) * t) + c * (t * t);
    static Vector3 QbD(Vector3 a, Vector3 b, Vector3 c, float t) => (b - a) * (2 * (1 - t)) + (c - b) * (2 * t);
    static float Seg(float t, float a, float b) => Mathf.Clamp01((t - a) / (b - a));
    static float EaseOut(float t) => 1 - Mathf.Pow(1 - t, 3);
    static float EaseIn(float t) => t * t * t;
    static float EaseInOut(float t) => t < .5f ? 4 * t * t * t : 1 - Mathf.Pow(-2 * t + 2, 3) / 2;
    static float BackOut(float t, float s = 1.8f) { t -= 1; return t * t * ((s + 1) * t + s) + 1; }
    static Color LerpLinear(Color a, Color b, float k) => Color.Lerp(a.linear, b.linear, k).gamma;   // three.js Color.lerp 在线性空间里插值
    float Rnd01() => (float)rng.NextDouble();
    float Rnd(float a, float b) => a + (float)rng.NextDouble() * (b - a);
    int N(int n) => Mathf.RoundToInt(n * particleDensity);
    // 按每秒速率发射（随 dt 缩放，慢放下密度一致）—— 同网页版 rateN
    int RateN(float perSec, float dt) { float x = perSec * dt * particleDensity; int n = Mathf.FloorToInt(x); return n + (Rnd01() < x - n ? 1 : 0); }
    // 网页版按"每帧概率"生成粒子（60 fps 基准）；这里换算成与帧率无关的概率
    bool Chance(float perFrame60, float dt) => Rnd01() < perFrame60 * dt * 60 * particleDensity;

    // ================================================================
    // 粒子池：一个动态网格（CPU 上按速度拉伸的四边形）= 一次 draw call，普通混合；模拟在网页坐标里做
    // ================================================================
    struct Part { public Vector3 p, v; public Color c0, c1; public float age, life, size, grow, stretch, grav, drag, a, fadeIn, fadePow; public bool floor; }
    class PartPool
    {
        readonly Part[] ps; int n, prevN; readonly int cap;
        readonly Vector3[] verts; readonly Color32[] cols; readonly Mesh mesh; readonly GameObject go;
        public PartPool(SteelDragonClaw owner, int cap, Material mat, string name, Transform parent)
        {
            this.cap = cap; ps = new Part[cap]; verts = new Vector3[cap * 4]; cols = new Color32[cap * 4];
            var uv = new Vector2[cap * 4]; var tri = new int[cap * 6];
            for (int i = 0; i < cap; i++)
            {
                uv[i * 4] = new Vector2(0, 0); uv[i * 4 + 1] = new Vector2(1, 0); uv[i * 4 + 2] = new Vector2(0, 1); uv[i * 4 + 3] = new Vector2(1, 1);
                int b = i * 4, k = i * 6; tri[k] = b; tri[k + 1] = b + 2; tri[k + 2] = b + 1; tri[k + 3] = b + 1; tri[k + 4] = b + 2; tri[k + 5] = b + 3;
            }
            mesh = new Mesh { name = name }; mesh.MarkDynamic();
            mesh.vertices = verts; mesh.uv = uv; mesh.colors32 = cols; mesh.triangles = tri;
            mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 200);
            go = owner.AddMesh(name, parent, mesh, mat, false);
        }
        public int Count => n;
        public void Clear() { n = 0; }
        public void Emit(Part q) { if (n >= cap) { System.Array.Copy(ps, 1, ps, 0, n - 1); n--; } ps[n++] = q; }   // 满了丢掉最老的（同网页 list.shift）
        public void Step(float dt)
        {
            int w = 0;
            for (int i = 0; i < n; i++) { ps[i].age += dt; if (ps[i].age < ps[i].life) ps[w++] = ps[i]; }
            n = w;
            for (int i = 0; i < n; i++)
            {
                ref var q = ref ps[i];
                q.v.y -= q.grav * dt; q.v *= Mathf.Exp(-q.drag * dt); q.p += q.v * dt;
                if (q.floor && q.p.y < .01f) { q.p.y = .01f; q.v.y = Mathf.Abs(q.v.y) * .3f; q.v.x *= .6f; q.v.z *= .6f; }
            }
        }
        // 四边形：中心 = 头尾中点，沿屏幕上的运动方向长 (投影长度 + size)，横向宽 size（同网页 PART_VS）
        public void Draw(Vector3 cam, Vector3 right, Vector3 up)
        {
            for (int i = 0; i < n; i++)
            {
                var q = ps[i]; float k = q.age / q.life, kc = Mathf.Min(1, k * 1.6f);
                var c = Color.Lerp(q.c0, q.c1, kc);
                float al = q.a * (q.fadeIn > 0 ? Mathf.Clamp01(q.age / q.fadeIn) : 1) * (1 - Mathf.Pow(k, q.fadePow));
                float size = q.size * (1 + q.grow * k);
                Vector3 tail = q.p - q.v * q.stretch, mid = (q.p + tail) * .5f, dv = q.p - tail, view = (mid - cam).normalized;
                var dp = dv - view * Vector3.Dot(dv, view); float len = dp.magnitude;
                Vector3 ax = len > 1e-5f ? dp / len : right, pp = Vector3.Cross(view, ax);
                pp = pp.sqrMagnitude > 1e-8f ? pp.normalized : up;
                Vector3 hx = ax * ((len + size) * .5f), hy = pp * (size * .5f);
                int b = i * 4;
                verts[b] = M(mid - hx - hy); verts[b + 1] = M(mid + hx - hy); verts[b + 2] = M(mid - hx + hy); verts[b + 3] = M(mid + hx + hy);
                var cc = new Color32((byte)Mathf.RoundToInt(Mathf.Clamp01(c.r) * 255), (byte)Mathf.RoundToInt(Mathf.Clamp01(c.g) * 255), (byte)Mathf.RoundToInt(Mathf.Clamp01(c.b) * 255), (byte)Mathf.RoundToInt(Mathf.Clamp01(al) * 255));
                cols[b] = cc; cols[b + 1] = cc; cols[b + 2] = cc; cols[b + 3] = cc;
            }
            for (int i = n; i < prevN; i++)
            {
                int b = i * 4; verts[b] = verts[b + 1] = verts[b + 2] = verts[b + 3] = Vector3.zero;
                var z = new Color32(0, 0, 0, 0); cols[b] = cols[b + 1] = cols[b + 2] = cols[b + 3] = z;
            }
            if (n == 0 && prevN == 0) return;
            prevN = n;
            mesh.vertices = verts; mesh.colors32 = cols;
            mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 200);
        }
        public void Dispose() { if (go) Object.Destroy(go); if (mesh) Object.Destroy(mesh); }
    }

    // 月牙刀光：每根爪尖一条带（爪尖 → 内侧点），尾部收窄成月牙；颜色 银白（新）→ 冷蓝（旧），爪尖一侧不透明、内侧透明
    class Ribbon
    {
        struct Pt { public Vector3 tip, inner; public float t; }
        readonly List<Pt> pts = new List<Pt>(); readonly int max;
        readonly Mesh mesh; readonly MeshRenderer mr; readonly Vector3[] v; readonly Color32[] c;
        public Ribbon(SteelDragonClaw owner, string name, Transform parent, Material mat, int max)
        {
            this.max = max; v = new Vector3[max * 2]; c = new Color32[max * 2];
            var idx = new int[(max - 1) * 6];
            for (int i = 0; i < max - 1; i++) { int k = i * 2, o = i * 6; idx[o] = k; idx[o + 1] = k + 1; idx[o + 2] = k + 2; idx[o + 3] = k + 1; idx[o + 4] = k + 3; idx[o + 5] = k + 2; }
            mesh = owner.Own(new Mesh { name = name }); mesh.MarkDynamic();
            mesh.vertices = v; mesh.colors32 = c; mesh.triangles = idx; mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 200);
            mr = owner.AddMesh(name, parent, mesh, mat, false).GetComponent<MeshRenderer>(); mr.enabled = false;
        }
        public void Add(Vector3 tip, Vector3 inner, float t) { pts.Add(new Pt { tip = tip, inner = inner, t = t }); if (pts.Count > max) pts.RemoveAt(0); }
        public void Clear() { pts.Clear(); if (mr) mr.enabled = false; }
        public void Update(float now, float life, float a0, Color cNewLin, Color cOldLin)
        {
            while (pts.Count > 0 && now - pts[0].t > life) pts.RemoveAt(0);
            int n = pts.Count;
            if (n < 2) { mr.enabled = false; return; }
            for (int i = 0; i < n; i++)
            {
                var q = pts[i]; float age = Mathf.Clamp01((now - q.t) / life), along = i / (float)(n - 1);   // along: 0 = 尾 1 = 头
                float thin = Mathf.Pow(along, .8f) * (1 - age * .6f);                                          // 尾部收窄成月牙
                v[i * 2] = M(q.tip); v[i * 2 + 1] = M(L(q.tip, q.inner, thin));
                var col = Color.Lerp(cOldLin, cNewLin, Mathf.Pow(along, 1.5f) * (1 - age)).gamma;
                float a = a0 * Mathf.Pow(1 - age, 1.3f) * Mathf.Min(1, along * 3) * (along > .985f ? .6f : 1);
                var cc = new Color32((byte)Mathf.RoundToInt(Mathf.Clamp01(col.r) * 255), (byte)Mathf.RoundToInt(Mathf.Clamp01(col.g) * 255), (byte)Mathf.RoundToInt(Mathf.Clamp01(col.b) * 255), (byte)Mathf.RoundToInt(Mathf.Clamp01(a) * 255));
                c[i * 2] = cc; cc.a = 0; c[i * 2 + 1] = cc;
            }
            for (int i = n; i < max; i++) { v[i * 2] = v[i * 2 + 1] = v[n * 2 - 1]; c[i * 2] = c[i * 2 + 1] = new Color32(0, 0, 0, 0); }   // 未用部分退化
            mesh.vertices = v; mesh.colors32 = c; mr.enabled = true;
        }
    }

    // 爪痕：一条折线拉成两层带（浅色翻边在下、深色切口在上），两端收细；木桩正面（normalZ）或地面
    class Gash
    {
        readonly List<Vector3> pts = new List<Vector3>(); readonly int max; readonly bool normalZ;
        readonly Mesh[] mesh = new Mesh[2]; readonly MeshRenderer[] mr = new MeshRenderer[2]; readonly float[] w = new float[2]; readonly Vector3[][] v = new Vector3[2][];
        public Gash(SteelDragonClaw owner, Transform parent, int max, float wOut, float wIn, Material outer, Material inner, bool normalZ)
        {
            this.max = max; this.normalZ = normalZ; w[0] = wOut; w[1] = wIn;
            var idx = new int[(max - 1) * 6];
            for (int i = 0; i < max - 1; i++) { int k = i * 2, o = i * 6; idx[o] = k; idx[o + 1] = k + 1; idx[o + 2] = k + 2; idx[o + 3] = k + 1; idx[o + 4] = k + 3; idx[o + 5] = k + 2; }
            var nrm = new Vector3[max * 2]; var nz = M(normalZ ? new Vector3(0, 0, 1) : Vector3.up);
            for (int i = 0; i < nrm.Length; i++) nrm[i] = nz;
            for (int s = 0; s < 2; s++)
            {
                v[s] = new Vector3[max * 2];
                mesh[s] = owner.Own(new Mesh { name = "SteelClaw_Gash" }); mesh[s].MarkDynamic();
                mesh[s].vertices = v[s]; mesh[s].normals = nrm; mesh[s].triangles = idx; mesh[s].bounds = new Bounds(Vector3.zero, Vector3.one * 200);
                mr[s] = owner.AddMesh(s == 0 ? "GashRim" : "GashCut", parent, mesh[s], s == 0 ? outer : inner, false).GetComponent<MeshRenderer>();
                mr[s].enabled = false;
            }
        }
        public void Add(Vector3 p)
        {
            if (pts.Count > 0 && Vector3.Distance(pts[pts.Count - 1], p) < .015f) return;
            if (pts.Count >= max) return;
            pts.Add(p); Rebuild();
        }
        public void Clear() { pts.Clear(); Rebuild(); }
        void Rebuild()
        {
            int n = pts.Count;
            for (int s = 0; s < 2; s++)
            {
                mr[s].enabled = n >= 2; if (n < 2) continue;
                var a = v[s];
                for (int i = 0; i < n; i++)
                {
                    var p = pts[i]; var d = pts[Mathf.Min(n - 1, i + 1)] - pts[Mathf.Max(0, i - 1)];
                    d = d.sqrMagnitude < 1e-8f ? Vector3.right : d.normalized;
                    var side = normalZ ? new Vector3(-d.y, d.x, 0) : new Vector3(-d.z, 0, d.x);
                    float taper = Mathf.Sin(Mathf.PI * Mathf.Min(1, (i + .5f) / Mathf.Max(1, n - .5f))) * .7f + .3f;
                    var o = side * (w[s] * .5f * taper);
                    a[i * 2] = M(p + o); a[i * 2 + 1] = M(p - o);
                }
                for (int i = n; i < max; i++) a[i * 2] = a[i * 2 + 1] = a[n * 2 - 1];
                mesh[s].vertices = a;
            }
        }
    }
}

}
