// User supplied curtain, vortex, particle and shard algorithms; resolved contacts supplied by the combat adapter.
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace YuanQi3D.Battle
{
public enum TrapVariant
{
    [InspectorName("A · 吞噬反击")] SwallowCounter = 0,
    [InspectorName("B · 陷阱击碎")] Shatter = 1,
}

public sealed class DarkTrapWall : MonoBehaviour
{
    sealed class Timeline
    {
        public float drawEnd = .4f, growEnd = GrowEnd, end = Lifetime;
        public float aBulge = .45f, aCounterFire = ReturnDelay;
        public float aRetractStart = 3.5f, aRetractEnd = 4.1f, aFadeEnd = 4.4f;
        public float bCrack2, bCrack3, bShatter;
    }

    public const float Lifetime = 5f, GrowEnd = 1.1f, ReturnDelay = .75f, ReturnTravel = .55f;
    const float effectScale = .75f, wallWidth = 3f, wallHeight = 2.57f, groundOffset = .03f;
    readonly Timeline timing = new Timeline();
    bool casting, useUnscaledTime;
    Quaternion facing;
    Transform view;
    readonly DarkTrapSfx synthesis = new DarkTrapSfx();
    readonly List<Fx> returns = new List<Fx>();
    public sealed class CounterFlight { public bool Returned { get; internal set; } }
    public bool IsCasting => casting && fx != null;
    public float Elapsed => fx?.t ?? 0f;
    public Transform WorldRoot => fx?.root;
    public Transform Panel => fx?.wall;
    public Material CurtainMaterial => fx?.wallMat;
    public int CounterCount { get; private set; }
    public int ShatterCount { get; private set; }
    public bool HasCounter => returns.Exists(f => !f.flight.Returned);
    public bool HasShattered => fx != null && fx.v == TrapVariant.Shatter && fx.t >= timing.bShatter;
    public AudioClip LastAudioClip { get; private set; }
    public Vector3 LastContact { get; private set; }
    public static DarkTrapWall Spawn(Transform owner, bool unscaledTime, Transform observer)
    {
        var go = new GameObject("Dark trap wall VFX"); go.transform.SetParent(owner, false);
        var wall = go.AddComponent<DarkTrapWall>(); wall.useUnscaledTime = unscaledTime; wall.view = observer;
        try { wall.Initialize(); } catch { Destroy(go); throw; }
        return wall;
    }
    static Shader RequiredShader(string name) => (Resources.Load<Material>("YuanQi/Battle/VFX/DarkTrap/" + name)
        ?? throw new System.InvalidOperationException("Missing dark trap material: " + name)).shader;
    public Vector3 ContactPoint(Vector3 requested)
    {
        var p = fx.root.InverseTransformPoint(requested); p.x = 0;
        p.y = Mathf.Clamp(p.y, fx.yBot + .15f, fx.yTop - .15f);
        p.z = Mathf.Clamp(p.z, -fx.W * .45f, fx.W * .45f);
        return fx.root.TransformPoint(p);
    }
    public void HoldOpenUntil(float time)
    {
        float delta = Mathf.Max(0, time - timing.aRetractStart);
        timing.aRetractStart += delta; timing.aRetractEnd += delta; timing.aFadeEnd += delta; timing.end += delta;
    }
    public void BeginPreview(Vector3 position, Vector3 incomingDirection)
    {
        facing = Quaternion.FromToRotation(Vector3.right, Vector3.ProjectOnPlane(incomingDirection, Vector3.up).normalized);
        Build(position); casting = false;
    }
    public void BeginCast()
    {
        casting = true; fx.t = 0; UpdateFx(0);
    }
    public CounterFlight Counter(Vector3 point, Vector3 destination, bool embeddedBullet)
    {
        if (!IsCasting || HasShattered) return null;
        var f = new Fx { hit = fx.root.InverseTransformPoint(ContactPoint(point)),
            target = fx.root.InverseTransformPoint(destination), tAHit = 0, tAChit = ReturnDelay + ReturnTravel,
            embeddedBullet = embeddedBullet, flight = new CounterFlight(),
            timeline = new Timeline { aBulge = .45f, aCounterFire = ReturnDelay, aRetractStart = 99 } };
        f.root = new GameObject("Trap counter resources").transform; f.root.SetParent(fx.root, false);
        CreateReturnMeshes(f); returns.Add(f); CounterCount++; LastContact = ContactPoint(point);
        HoldOpenUntil(Elapsed + ReturnDelay + ReturnTravel + 1.4f);
        return f.flight;
    }
    public void Shatter(Vector3 point)
    {
        if (!IsCasting || fx.v == TrapVariant.Shatter) return;
        fx.v = TrapVariant.Shatter; fx.hit = fx.root.InverseTransformPoint(ContactPoint(point));
        fx.wallMat.SetVector(ID_Hit, new Vector4(fx.hit.z, fx.hit.y - fx.ySeam, 0, 0));
        fx.tBHit = fx.t; timing.bCrack2 = fx.t + .2f; timing.bCrack3 = fx.t + .42f;
        timing.bShatter = fx.t + .65f; timing.end = Mathf.Max(timing.end, timing.bShatter + 2.5f);
        BuildShards(fx); ShatterCount++; LastContact = ContactPoint(point);
    }

    [Header("颜色")]
    public Color violet = new Color32(0x9a, 0x4c, 0xff, 255);
    public Color violetLight = new Color32(0xd9, 0xa6, 0xff, 255);
    public Color magenta = new Color32(0xc2, 0x3c, 0xff, 255);
    public Color curtainDark = new Color32(0x06, 0x03, 0x09, 255);
    public Color curtainDark2 = new Color32(0x2a, 0x12, 0x40, 255);
    public Color crackColor = new Color32(0xc0, 0x7c, 0xff, 255);
    public Color hotColor = new Color32(0xff, 0xf0, 0xc8, 255);
    [Tooltip("线圆管的实体暗色")] public Color lineCoreColor = new Color(.1718f, .0861f, .2209f, 1);
    [Tooltip("墙内暗晕带 / 地面焦痕")] public Color lineStripColor = new Color32(0x1a, 0x0a, 0x28, 255);
    public Color orbCoreColor = new Color(.1121f, 0, .1718f, 1);
    public Color orbRimColor = new Color(.8095f, .5469f, 1, 1);
    public Color orbRingColor = new Color32(0x7a, 0x34, 0xc8, 255);
    public Color shardColor = new Color32(0x1b, 0x0b, 0x2a, 255);
    public Color shardEmission = new Color32(0x0a, 0x03, 0x12, 255);
    public Color shardEdgeColor = new Color32(0xb9, 0x78, 0xff, 255);
    public Color shardEdgeDyingColor = new Color32(0x7a, 0x3a, 0xc0, 255);
    [Tooltip("黑气颜色（随机取）")]
    public Color[] smokeColors =
    {
        new Color32(0x05, 0x02, 0x08, 255), new Color32(0x0b, 0x05, 0x10, 255), new Color32(0x14, 0x0a, 0x1d, 255),
        new Color32(0x1c, 0x0d, 0x29, 255), new Color32(0x0a, 0x04, 0x10, 255),
    };

    const bool sound = true, slowMotion = false;
    const float volume = .65f, spatialBlend = 0f;
    Shader curtainShader, particleShader, fresnelShader, shardShader;

    // ---------------- 常量 ----------------
    const float ORB_R = .17f;
    const int SMOKE_CAP = 4000, MOTE_CAP = 1500;
    const int SHARD_NC = 10, SHARD_NR = 8;
    static readonly Quaternion WALL_ROT = Quaternion.LookRotation(Vector3.right, Vector3.up);  // 墙面本地 +Z → 根节点 +X

    static readonly int ID_TimeS = Shader.PropertyToID("_TimeS"), ID_Top = Shader.PropertyToID("_Top"), ID_Bot = Shader.PropertyToID("_Bot"),
        ID_Draw = Shader.PropertyToID("_Draw"), ID_Seam = Shader.PropertyToID("_Seam"), ID_Flash = Shader.PropertyToID("_Flash"),
        ID_Alpha = Shader.PropertyToID("_Alpha"), ID_Size = Shader.PropertyToID("_Size"), ID_Hit = Shader.PropertyToID("_Hit"),
        ID_Swirl = Shader.PropertyToID("_Swirl"), ID_Vortex = Shader.PropertyToID("_Vortex"), ID_Dimple = Shader.PropertyToID("_Dimple"),
        ID_Bulge = Shader.PropertyToID("_Bulge"), ID_Tremble = Shader.PropertyToID("_Tremble"), ID_CrackR = Shader.PropertyToID("_CrackR"),
        ID_CrackHot = Shader.PropertyToID("_CrackHot"), ID_HitGlow = Shader.PropertyToID("_HitGlow"),
        ID_Dark = Shader.PropertyToID("_Dark"), ID_Dark2 = Shader.PropertyToID("_Dark2"), ID_Rim = Shader.PropertyToID("_Rim"),
        ID_Crack = Shader.PropertyToID("_Crack"), ID_HotCol = Shader.PropertyToID("_HotCol"),
        ID_Core = Shader.PropertyToID("_Core"), ID_RimMul = Shader.PropertyToID("_RimMul"), ID_SwirlAmt = Shader.PropertyToID("_SwirlAmt"),
        ID_BaseColor = Shader.PropertyToID("_BaseColor"), ID_MainTex = Shader.PropertyToID("_MainTex"), ID_ZTest = Shader.PropertyToID("_ZTest"),
        ID_Emission = Shader.PropertyToID("_EmissionColor"), ID_Metallic = Shader.PropertyToID("_Metallic"), ID_Roughness = Shader.PropertyToID("_Roughness");

    // ---------------- 运行时结构 ----------------
    class Half { public Transform h, core, strip, rim; public float s; }
    class LineFx
    {
        public Transform g; public bool ground; public Half[] halves = new Half[2]; public Transform[] ends = new Transform[2];
        public Material coreMat, stripMat, rimMat, endMat;
    }
    class Ring { public Transform tr; public Material m; public Color col; public float t, life, size, alpha; }
    class Shard
    {
        public Vector3 home, pos, vel, w, rot, a, b, c, n; public float area, t, die, dieLen; public int puffed; public bool on;
    }
    class Fx
    {
        public TrapVariant v;
        public Timeline timeline; public Vector3 target; public bool embeddedBullet; public CounterFlight flight;
        public Transform root, wall, bullet, orb, orbRim;
        public Material wallMat, bulletMat, orbMat, orbRimMat;
        public Material shardMat, shardEdgeMat; public Mesh shardMesh, shardEdgeMesh; public GameObject shardGo, shardEdgeGo;
        public Vector3[] shardV, shardN, edgeV; public Color32[] shardC, edgeC;
        public LineFx top, bot;
        public List<Ring> rings = new List<Ring>();
        public List<Shard> shards = new List<Shard>();
        public float t, swirlAcc;
        public float yBot, yTop, ySeam, W, H, tAHit, tAChit, tBHit;
        public Vector3 hit;
        public bool shardsLive;
        public HashSet<string> flags = new HashSet<string>();
        public List<Object> owned = new List<Object>();
        public bool Once(string k) => flags.Add(k);
    }

    Fx fx; Pool smokePool, motePool; AudioSource sfxOne, hissSrc;
    Mesh quadMesh, flatQuad, bulletMesh, orbMesh; Mesh[] cylMesh = new Mesh[2], stripVMesh = new Mesh[2], stripGMesh = new Mesh[2], rimMesh = new Mesh[2];
    Texture2D softTex, dotTex, smokeTex, ringTex, barTex;
    readonly System.Random rng = new System.Random();
    float globalT, hissVol, hissTarget, hissSpeed = 1;

    void Initialize()
    {
        curtainShader = RequiredShader("Curtain"); particleShader = RequiredShader("Particle");
        fresnelShader = RequiredShader("Fresnel"); shardShader = RequiredShader("Shard");
        softTex = MakeRadialTex(128, "DarkTrapSoft", new[] { 0f, .35f, 1f }, new[] { 1f, .45f, 0f });
        dotTex = MakeRadialTex(64, "DarkTrapDot", new[] { 0f, .45f, 1f }, new[] { 1f, .9f, 0f });
        ringTex = MakeRadialTex(256, "DarkTrapRing", new[] { 0f, .56f, .56f + .44f * .7f, 1f }, new[] { 0f, 0f, .9f, 0f });
        smokeTex = MakeSmokeTex(); barTex = MakeBarTex();

        quadMesh = Quad(new Vector3(-.5f, -.5f, 0), Vector3.right, Vector3.up);
        flatQuad = Quad(new Vector3(-.5f, 0, -.5f), Vector3.right, Vector3.forward);
        bulletMesh = SphereMesh(.035f, 12, 8); orbMesh = SphereMesh(ORB_R, 28, 20);
        for (int i = 0; i < 2; i++)
        {
            float s = i == 0 ? -1 : 1;
            cylMesh[i] = CylinderMesh(.032f, 12, s);
            stripVMesh[i] = StripMesh(s, Vector3.zero, new Vector3(0, .34f, 0));               // 墙面内的暗色晕带（竖直）
            stripGMesh[i] = StripMesh(s, new Vector3(0, -.025f, 0), new Vector3(.7f, 0, 0));   // 地面焦痕（水平）
            rimMesh[i] = StripMesh(s, new Vector3(.035f, 0, 0), new Vector3(0, .09f, 0));      // 面向来袭方的品红细边
        }

        smokePool = new Pool(this, SMOKE_CAP, MakeMat(particleShader, smokeTex, 5, false), "DarkTrap_Smoke");
        motePool = new Pool(this, MOTE_CAP, MakeMat(particleShader, dotTex, 6, true), "DarkTrap_Motes");

        sfxOne = gameObject.AddComponent<AudioSource>(); sfxOne.playOnAwake = false; sfxOne.spatialBlend = spatialBlend;
        hissSrc = gameObject.AddComponent<AudioSource>(); hissSrc.playOnAwake = false; hissSrc.loop = true; hissSrc.spatialBlend = spatialBlend; hissSrc.volume = 0;
    }
    void OnDestroy()
    {
        if (sfxOne) sfxOne.Stop(); if (hissSrc) hissSrc.Stop();
        foreach (var f in returns) Cleanup(f, false); returns.Clear();
        if (fx != null) Cleanup(fx);
        smokePool?.Dispose(); motePool?.Dispose(); synthesis.Dispose();
        var list = new List<Object> { quadMesh, flatQuad, bulletMesh, orbMesh, softTex, dotTex, smokeTex, ringTex, barTex };
        list.AddRange(cylMesh); list.AddRange(stripVMesh); list.AddRange(stripGMesh); list.AddRange(rimMesh);
        foreach (var o in list) if (o) Destroy(o);
    }
    void Build(Vector3 worldPoint)
    {
        var f = new Fx { v = TrapVariant.SwallowCounter }; fx = f;
        f.W = wallWidth; f.H = wallHeight; f.yBot = groundOffset;
        f.yTop = groundOffset + wallHeight; f.ySeam = groundOffset + wallHeight / 2;
        f.root = new GameObject("DarkTrapWall_FX").transform;
        f.root.SetPositionAndRotation(worldPoint, facing); f.root.localScale = Vector3.one * effectScale;
        smokePool.Attach(f.root); motePool.Attach(f.root);
        f.wall = new GameObject("DarkTrapCurtain").transform; f.wall.SetParent(f.root, false);
        f.wall.localPosition = new Vector3(0, f.ySeam, 0); f.wall.localRotation = WALL_ROT;
        var wallMesh = BuildWallMesh(f.W, f.H, 90, 80); f.owned.Add(wallMesh);
        f.wallMat = Owned(f, new Material(curtainShader)); f.wallMat.renderQueue = (int)RenderQueue.Transparent + 2;
        f.wallMat.SetVector(ID_Size, new Vector4(f.W, f.H, 0, 0));
        AddMesh("Curtain", f.wall, wallMesh, f.wallMat);
        f.top = MakeLine(f, f.yTop, false); f.bot = MakeLine(f, f.yBot + .005f, true);
        Sfx("lineDraw"); UpdateFx(0);
    }
    void CreateReturnMeshes(Fx f)
    {
        f.bulletMat = Owned(f, MakeMat(particleShader, null, 6, true));
        f.bullet = AddMesh("Trap swallowed bullet", f.root, bulletMesh, f.bulletMat).transform;
        f.bullet.gameObject.SetActive(false);
        f.orbMat = Owned(f, new Material(fresnelShader)); f.orbMat.renderQueue = (int)RenderQueue.Transparent + 6;
        f.orbMat.SetColor(ID_Core, orbCoreColor); f.orbMat.SetColor(ID_Rim, orbRimColor);
        f.orbMat.SetFloat(ID_RimMul, .65f); f.orbMat.SetFloat(ID_SwirlAmt, .35f);
        f.orb = AddMesh("Trap reflected dark orb", f.root, orbMesh, f.orbMat).transform;
        f.orbRimMat = Owned(f, MakeMat(particleShader, ringTex, 5, true));
        f.orbRim = AddMesh("Trap counter purple ring", f.root, quadMesh, f.orbRimMat).transform;
        f.orb.gameObject.SetActive(false); f.orbRim.gameObject.SetActive(false);
    }

    LineFx MakeLine(Fx f, float y, bool onGround)
    {
        var L = new LineFx { ground = onGround };
        L.g = new GameObject(onGround ? "LineBottom" : "LineTop").transform; L.g.SetParent(f.root, false); L.g.localPosition = new Vector3(0, y, 0);
        L.coreMat = Owned(f, new Material(fresnelShader)); L.coreMat.renderQueue = (int)RenderQueue.Transparent + 1; L.coreMat.SetFloat(ID_SwirlAmt, 0);
        L.stripMat = Owned(f, MakeMat(particleShader, barTex, 0, true));
        L.rimMat = Owned(f, MakeMat(particleShader, barTex, 1, true));
        L.endMat = Owned(f, MakeMat(particleShader, dotTex, 0, true));
        for (int i = 0; i < 2; i++)
        {
            var H = new Half { s = i == 0 ? -1 : 1 };
            H.h = new GameObject("Half").transform; H.h.SetParent(L.g, false);
            H.core = AddMesh("Core", H.h, cylMesh[i], L.coreMat).transform;
            H.strip = AddMesh(onGround ? "Scorch" : "Strip", H.h, onGround ? stripGMesh[i] : stripVMesh[i], L.stripMat).transform;
            H.rim = AddMesh("Rim", H.h, rimMesh[i], L.rimMat).transform;
            L.halves[i] = H;
            L.ends[i] = AddMesh("End", L.g, quadMesh, L.endMat).transform; L.ends[i].localScale = Vector3.one * .14f;
        }
        return L;
    }

    // 对应网页版 line.set(draw, alpha, pulse, snap)
    void SetLine(Fx f, LineFx L, float draw, float alpha, float pulse, float snap, Quaternion camRot)
    {
        float len = Mathf.Max(.001f, draw * f.W) / 2;
        L.coreMat.SetFloat(ID_Alpha, alpha); L.coreMat.SetFloat(ID_RimMul, .75f + pulse);
        L.coreMat.SetColor(ID_Core, lineCoreColor); L.coreMat.SetColor(ID_Rim, violet);
        SetAlpha(L.stripMat, lineStripColor, alpha * .6f); SetAlpha(L.rimMat, magenta, alpha * (.35f + .5f * pulse));
        foreach (var H in L.halves)
        {
            var sc = new Vector3(1, 1, len);
            H.core.localScale = sc; H.strip.localScale = sc; H.rim.localScale = sc;
            if (L.ground) { H.h.localPosition = new Vector3(0, 0, H.s * snap * .45f); H.h.localRotation = Quaternion.Euler(0, H.s * snap * .22f * Mathf.Rad2Deg, 0); }   // 两半在地面上向来袭方张开
            else { H.h.localPosition = new Vector3(0, -snap * snap * .5f, H.s * snap * .45f); H.h.localRotation = Quaternion.Euler(H.s * snap * .5f * Mathf.Rad2Deg, 0, 0); }   // 两半下垂
        }
        for (int i = 0; i < 2; i++)
        {
            float s = L.halves[i].s;
            L.ends[i].localPosition = new Vector3(0, 0, s * (len + snap * .45f)); L.ends[i].rotation = camRot;
        }
        SetAlpha(L.endMat, violetLight, alpha * (draw < .999f ? 1 : .55f + .4f * pulse) * (1 - snap));
        L.g.gameObject.SetActive(alpha > .002f);
    }

    // ================================================================
    void Update()
    {
        if (fx == null || !fx.root) return;
        float dt = useUnscaledTime ? Time.unscaledDeltaTime : Time.deltaTime;
        globalT += dt;
        UpdateFx(dt);
        Vector3 right = fx.root.InverseTransformDirection(view ? view.right : Vector3.right);
        Vector3 up = fx.root.InverseTransformDirection(view ? view.up : Vector3.up);
        smokePool.Update(dt, right, up); motePool.Update(dt, right, up); UpdateRings(fx, dt);
        hissVol = Mathf.MoveTowards(hissVol, hissTarget, hissSpeed * dt);
        hissSrc.volume = hissVol * volume;
        if (hissTarget <= 0 && hissVol <= 0 && hissSrc.isPlaying) hissSrc.Stop();
        if (casting && fx.t >= timing.end) Destroy(gameObject);
    }

    void UpdateFx(float dt)
    {
        if (fx == null) return;
        var f = fx; var T = timing; f.t = casting ? f.t + dt : Mathf.Min(T.drawEnd, f.t + dt); float t = f.t; var u = f.wallMat;
        Quaternion camRot = view ? view.rotation : Quaternion.identity;
        bool A = f.v == TrapVariant.SwallowCounter; float r = slowMotion ? DarkTrapSfx.SLOW_RATE : 1;
        float hz = f.W / 2;
        u.SetFloat(ID_TimeS, globalT);
        u.SetColor(ID_Dark, curtainDark); u.SetColor(ID_Dark2, curtainDark2); u.SetColor(ID_Rim, violet); u.SetColor(ID_Crack, crackColor); u.SetColor(ID_HotCol, hotColor);

        // ===== 公共：暗线与幕布 =====
        float ret0 = A ? T.aRetractStart : 99, ret1 = A ? T.aRetractEnd : 99, lineEnd0 = A ? T.aRetractEnd : 99, lineEnd1 = A ? T.aFadeEnd : 99;
        float draw = EaseOut(Seg(t, 0, T.drawEnd)) * (1 - EaseInOut(Seg(t, lineEnd0, lineEnd1)));
        float snap = A ? 0 : EaseOut(Seg(t, T.bShatter, T.bShatter + .35f));
        float lAlpha = Mathf.Min(1, t / .06f) * (A ? 1 - Seg(t, lineEnd0 + .1f, lineEnd1) : 1 - Seg(t, T.bShatter + .1f, T.bShatter + .45f));
        float lPulse = (t > T.growEnd ? Mathf.Exp(-(t - T.growEnd) * 5) : 0) + .15f + .1f * Mathf.Sin(t * 5);
        SetLine(f, f.top, draw, lAlpha, lPulse, snap, camRot); SetLine(f, f.bot, draw, lAlpha, lPulse, snap, camRot);
        float grow = EaseInOut(Seg(t, T.drawEnd, T.growEnd)), retract = EaseInOut(Seg(t, ret0, ret1));
        float prog = grow * (1 - retract);
        bool shattered = !A && t >= T.bShatter;
        u.SetFloat(ID_Top, prog); u.SetFloat(ID_Bot, prog); u.SetFloat(ID_Draw, Mathf.Max(draw, .0001f));
        u.SetFloat(ID_Alpha, shattered ? 0 : 1);
        f.wall.gameObject.SetActive(casting && !shattered);
        u.SetFloat(ID_Seam, t >= T.growEnd ? Mathf.Exp(-(t - T.growEnd) * 4) * 1.1f + .25f * (1 - retract) : 0);
        u.SetFloat(ID_Flash, t >= T.growEnd ? Mathf.Exp(-(t - T.growEnd) * 6) * .8f : 0);
        // 画线端点：紫色火星 + 黑气
        if (t < T.drawEnd)
            foreach (float y in new[] { f.yTop, f.yBot + .03f })
                for (int s = -1; s <= 1; s += 2)
                {
                    var p = new Vector3(0, y, s * draw * hz);
                    if (Chance(.6f, dt)) Mote(p, new Vector3(Rnd(-.3f, .3f), Rnd(-.1f, .5f), s * Rnd(.2f, .8f)), Rnd(.25f, .45f), .05f, violetLight, 1, 1, 2);
                    if (Chance(.5f, dt)) Smoke(p, new Vector3(Rnd(-.1f, .1f), Rnd(.3f, .6f), s * Rnd(0, .3f)), Rnd(.8f, 1.2f), .18f, .5f, .6f);
                }
        // 持续黑气：两条线
        float lineSmoke = lAlpha * (1 - snap) * draw;
        if (lineSmoke > .01f)
            for (int li = 0; li < 2; li++)
            {
                float y = li == 0 ? f.yTop : f.yBot + .05f;
                for (int k = RateN((li == 0 ? 55 : 45) * lineSmoke, dt); k > 0; k--)
                    Smoke(new Vector3(Rnd(-.08f, .08f), y + Rnd(-.03f, .05f), Rnd(-1, 1) * draw * hz), new Vector3(Rnd(-.12f, .2f), Rnd(.35f, .75f), Rnd(-.08f, .08f)),
                        Rnd(1.2f, 2.0f), Rnd(.12f, .22f), Rnd(.5f, .9f), Rnd(.4f, .6f));
            }
        // 持续黑气：幕面
        if (prog > .02f && !shattered)
            for (int k = RateN(38 * prog, dt); k > 0; k--)
                Smoke(WallPoint(f, prog, draw), new Vector3(Rnd(-.05f, .25f), Rnd(.25f, .6f), Rnd(-.06f, .06f)), Rnd(1.0f, 1.6f), Rnd(.14f, .24f), Rnd(.45f, .8f), Rnd(.3f, .45f));
        // 生长前沿 / 收回前沿：浓黑气 + 品红点
        bool growing = (t > T.drawEnd && t < T.growEnd) || (t > ret0 && t < ret1);
        if (growing)
        {
            float yT = f.yTop - prog * f.H / 2, yB = f.yBot + prog * f.H / 2, dirY = t < T.growEnd ? 1 : -1;
            for (int k = RateN(70, dt); k > 0; k--)
            {
                float z = Rnd(-1, 1) * draw * hz;
                Smoke(new Vector3(Rnd(-.05f, .1f), yT, z), new Vector3(Rnd(-.1f, .3f), -dirY * Rnd(.1f, .4f) + .3f, 0), Rnd(.8f, 1.3f), .2f, .7f, .6f);
                Smoke(new Vector3(Rnd(-.05f, .1f), yB, z), new Vector3(Rnd(-.1f, .3f), dirY * Rnd(.2f, .5f), 0), Rnd(.8f, 1.3f), .2f, .7f, .6f);
                if (Rnd(0, 1) < .3f)
                {
                    Mote(new Vector3(.03f, yT, z), new Vector3(Rnd(0, .2f), -dirY * Rnd(.2f, .5f), 0), .4f, .045f, magenta, .9f, 0, 2);
                    Mote(new Vector3(.03f, yB, z), new Vector3(Rnd(0, .2f), dirY * Rnd(.2f, .5f), 0), .4f, .045f, magenta, .9f, 0, 2);
                }
            }
        }
        if (t > T.drawEnd + .02f && f.Once("grow")) Sfx("grow");
        if (t >= T.growEnd && f.Once("seam"))
        {
            Sfx("seam"); StartHiss(r);
            for (int i = 0; i < 70; i++)
            {
                float side = Rnd(0, 1) < .7f ? 1 : -1;
                Smoke(new Vector3(0, f.ySeam + Rnd(-.06f, .06f), Rnd(-hz, hz)), new Vector3(side * Rnd(.4f, 1.4f), Rnd(.1f, .9f), Rnd(-.3f, .3f)),
                    Rnd(.7f, 1.15f), Rnd(.16f, .26f), Rnd(.55f, .95f), .4f, null, -.6f, 2.4f, .04f);
            }
            for (int i = 0; i < 30; i++)
                Mote(new Vector3(.03f, f.ySeam, Rnd(-hz, hz)), new Vector3(Rnd(0, .6f), Rnd(-.4f, .4f), Rnd(-.3f, .3f)), Rnd(.3f, .6f), .05f, i % 2 == 1 ? violetLight : magenta, 1, 0, 3);
        }
        if (t > T.growEnd && !shattered && prog > .99f)                 // 中缝持续冒气
            for (int k = RateN(14, dt); k > 0; k--)
                Smoke(new Vector3(Rnd(0, .08f), f.ySeam, Rnd(-1.4f, 1.4f) * hz / 1.5f), new Vector3(Rnd(0, .25f), Rnd(.3f, .6f), 0), Rnd(.8f, 1.2f), .15f, .45f, .3f);

        u.SetFloat(ID_Dimple, 0); u.SetFloat(ID_Bulge, 0); u.SetFloat(ID_Vortex, 0); u.SetFloat(ID_Swirl, 0);
        foreach (var flight in returns)
        {
            flight.t += dt;
            u.SetVector(ID_Hit, new Vector4(flight.hit.z, flight.hit.y - f.ySeam, 0, 0));
            flight.orbMat.SetFloat(ID_TimeS, globalT);
            UpdateA(flight, flight.t, dt, r, u, camRot); UpdateRings(flight, dt);
        }
        for (int i = returns.Count - 1; i >= 0; i--)
            if (returns[i].t > returns[i].tAChit + 1.4f) { Cleanup(returns[i], false); returns.RemoveAt(i); }
        if (!A) UpdateB(f, t, dt, r, u, camRot);
        if (A && t >= T.aRetractStart && f.Once("ret")) { Sfx("withdraw"); StopHiss(.9f); }
    }

    // ===== 变体 A：吞噬反击 =====
    void UpdateA(Fx f, float t, float dt, float r, Material u, Quaternion camRot)
    {
        var T = f.timeline; Vector3 HIT = f.hit;
        f.bullet.gameObject.SetActive(f.embeddedBullet && t < .3f);
        if (f.embeddedBullet && t < .3f)
        {
            float k = t / .3f, sc = 1 - k * .7f;
            f.bullet.localPosition = HIT + Vector3.left * EaseOut(k) * .32f;
            f.bullet.localScale = new Vector3(2.2f * sc, sc, sc);
            SetAlpha(f.bulletMat, LerpLinear(Hex(0xfff0d0), Hex(0x4a1a70), k), 1 - k * .6f);
        }
        // 凹陷 / 旋涡 / 鼓包
        float h = t - f.tAHit;
        float dimple = h >= 0 ? EaseOut(Mathf.Clamp01(h / .14f)) * (1 - EaseInOut(Seg(t, T.aBulge - .05f, T.aBulge + .1f))) : 0;
        float swirlAmt = h >= 0 ? Mathf.Clamp01(h / .15f) * (1 - Seg(t, T.aBulge - .1f, T.aBulge + .1f)) : 0;
        f.swirlAcc += dt * 7 * swirlAmt; u.SetFloat(ID_Swirl, f.swirlAcc * swirlAmt);
        u.SetFloat(ID_Dimple, dimple);
        u.SetFloat(ID_Vortex, h >= 0 ? EaseOut(Mathf.Clamp01(h / .2f)) * (1 - Seg(t, T.aBulge, T.aBulge + .12f)) : 0);
        float bulge = 0;
        if (t >= T.aBulge && t < T.aCounterFire) bulge = EaseIn(Seg(t, T.aBulge, T.aCounterFire));
        else if (t >= T.aCounterFire) { float k = t - T.aCounterFire; bulge = Mathf.Exp(-k * 7) * Mathf.Cos(k * 26); }
        u.SetFloat(ID_Bulge, bulge);
        if (t >= f.tAHit && f.Once("swallow"))
        {
            Sfx("swallow");
            SparkBurst(HIT + new Vector3(.04f, 0, 0), 10, Vector3.right, .5f, 1.8f, Hex(0xffb060), .04f, 2);
            Shock(f, HIT + new Vector3(.03f, 0, 0), true, Hex(0x2a0f40), 1.0f, .35f, .6f);
        }
        // 黑气 + 紫色火星被螺旋吸入命中点
        if (h >= 0 && t < T.aBulge)
            for (int k = RateN(t < f.tAHit + .5f ? 90 : 45, dt); k > 0; k--)
            {
                float a = Rnd(0, 6.28f), rr = Rnd(.55f, 1.1f);
                var p = HIT + new Vector3(Rnd(.04f, .2f), Mathf.Sin(a) * rr, Mathf.Cos(a) * rr);
                Smoke(p, Vector3.zero, Rnd(.4f, .55f), Rnd(.22f, .34f), .04f, .7f, null, 0, 0, .2f, new Swirl(HIT + new Vector3(-.15f, 0, 0), 2.0f, 2.4f));
                if (Rnd(0, 1) < .6f)
                    Mote(p + new Vector3(.04f, 0, 0), Vector3.zero, Rnd(.35f, .5f), .055f, Rnd(0, 1) < .5f ? violetLight : magenta, 1, 0, 0, .12f, new Swirl(HIT, 2.4f, 2.6f));
            }
        // 暗弹：从鼓包中顶出 → 反射
        float ox = float.NaN, os = 1;
        if (t >= T.aBulge && t < T.aCounterFire) { float k = Seg(t, T.aBulge, T.aCounterFire); ox = Mathf.Lerp(-.12f, .16f, EaseIn(k)); os = .2f + .8f * EaseOut(k); }
        else if (t >= T.aCounterFire && t < f.tAChit) ox = .16f;
        bool oOn = !float.IsNaN(ox);
        f.orb.gameObject.SetActive(oOn); f.orbRim.gameObject.SetActive(oOn);
        if (oOn)
        {
            var op = t < T.aCounterFire ? HIT + Vector3.right * ox : Vector3.Lerp(HIT + Vector3.right * .16f, f.target, Seg(t, T.aCounterFire, f.tAChit)); float st = t >= T.aCounterFire ? 1.35f : 1;
            f.orb.localPosition = op; f.orb.localScale = new Vector3(os * st, os / Mathf.Sqrt(st), os / Mathf.Sqrt(st)); f.orbMat.SetFloat(ID_Alpha, 1);
            f.orbRim.localPosition = op; f.orbRim.rotation = camRot; f.orbRim.localScale = Vector3.one * .62f * os; SetAlpha(f.orbRimMat, orbRingColor, .85f);
            if (t < T.aCounterFire && Chance(.6f, dt))
                Smoke(op + new Vector3(Rnd(-.05f, .05f), Rnd(-.15f, .15f), Rnd(-.15f, .15f)), new Vector3(Rnd(0, .2f), Rnd(.2f, .5f), 0), .8f, .12f, .4f, .6f);
            if (t >= T.aCounterFire)
            {
                for (int k = RateN(160, dt); k > 0; k--)                  // 拖尾黑烟
                    Smoke(op + new Vector3(Rnd(-.15f, .05f), Rnd(-.1f, .1f), Rnd(-.1f, .1f)), new Vector3(-Rnd(.3f, 1.2f), Rnd(0, .35f), Rnd(-.15f, .15f)),
                        Rnd(.5f, .9f), .2f, .55f, .75f, null, -.2f, 1.5f);
                if (Chance(.5f, dt)) Mote(op, new Vector3(-Rnd(.5f, 2), Rnd(-.3f, .3f), Rnd(-.3f, .3f)), .3f, .04f, magenta, .9f, 0, 2);
            }
        }
        if (t >= T.aBulge && f.Once("bulge")) Sfx("darkCharge");
        if (t >= T.aCounterFire && f.Once("cfire"))
        {
            Sfx("darkFire");
            Shock(f, HIT + new Vector3(.08f, 0, 0), true, Hex(0x7a34c8), 1.0f, .35f, .7f);
            for (int i = 0; i < 26; i++)
            {
                float a = Rnd(0, 6.28f);
                Smoke(HIT + new Vector3(.1f, 0, 0), new Vector3(Rnd(.3f, 1), Mathf.Sin(a) * Rnd(.6f, 1.6f), Mathf.Cos(a) * Rnd(.6f, 1.6f)), Rnd(.6f, 1), .18f, .6f, .75f, null, -.2f, 2.5f, .04f);
            }
        }
        if (t >= f.tAChit && f.Once("chit"))
        {
            Sfx("darkImpact"); f.flight.Returned = true;
            var p = f.target;
            SmokeBurst(p, 60, 2.6f, .25f, 1.0f, 1.0f, .85f, .4f);
            SparkBurst(p, 30, Vector3.right, 1.2f, 3, Hex(0xc070ff), .06f, 2); SparkBurst(p, 14, new Vector3(1, .3f, 0), 1, 2.5f, Hex(0xffe0ff), .05f, 3);
            Shock(f, p, true, Hex(0x8a3ce0), 1.8f, .45f, .8f); Shock(f, p, false, Hex(0x8a3ce0), 1.4f, .45f, .5f);
            Shock(f, p + new Vector3(.05f, 0, 0), true, Hex(0x0a0410), 1.4f, .6f, .85f);
        }
        if (t >= T.aRetractStart && f.Once("ret")) { Sfx("withdraw"); StopHiss(.9f / r); }
    }

    // ===== 变体 B：陷阱击碎 =====
    void UpdateB(Fx f, float t, float dt, float r, Material u, Quaternion camRot)
    {
        var T = timing; Vector3 HIT = f.hit;
        // 裂纹扩散
        float crackR = 0;
        if (t >= f.tBHit) crackR = .8f * EaseOut(Seg(t, f.tBHit, f.tBHit + .12f)) + .9f * EaseOut(Seg(t, T.bCrack2, T.bCrack2 + .15f)) + 1.5f * EaseOut(Seg(t, T.bCrack3, T.bCrack3 + .18f));
        u.SetFloat(ID_CrackR, crackR);
        u.SetFloat(ID_CrackHot, t >= f.tBHit
            ? Mathf.Max(Mathf.Exp(-(t - f.tBHit) * 8), Mathf.Max(t > T.bCrack2 ? Mathf.Exp(-(t - T.bCrack2) * 8) : 0, t > T.bCrack3 ? Mathf.Exp(-(t - T.bCrack3) * 6) : 0))
              + (t > T.bCrack3 ? .45f + .45f * Mathf.Sin((t - T.bCrack3) * 40) : 0)
            : 0);
        u.SetFloat(ID_HitGlow, t >= f.tBHit ? Mathf.Exp(-(t - f.tBHit) * 3) * 1.2f : 0);
        u.SetFloat(ID_Tremble, t >= f.tBHit && t < T.bShatter ? Mathf.Exp(-(t - f.tBHit) * 6) * 1.2f + Seg(t, T.bCrack3, T.bShatter) * 1.0f : 0);
        if (t >= f.tBHit && f.Once("hit"))
        {
            Sfx("crack");
            var hp = HIT + new Vector3(.05f, 0, 0);
            SparkBurst(hp, 40, Vector3.right, 1.0f, 4.5f, Hex(0xffd090), .07f); SparkBurst(hp, 18, Vector3.right, .8f, 3.5f, Hex(0xfff6e0), .05f);
            SparkBurst(hp, 16, Vector3.right, 1.0f, 2.5f, violetLight, .05f);
            Shock(f, hp, true, Hex(0xffd8a0), .9f, .25f, .8f);
            SmokeBurst(HIT + new Vector3(.1f, 0, 0), 16, 1.2f, .15f, .6f, .9f, .7f, .2f);
        }
        if (t >= T.bCrack2 && f.Once("cr2"))
        {
            Sfx("crack2");
            for (int i = 0; i < 10; i++) Mote(HIT + new Vector3(.05f, Rnd(-1, 1), Rnd(-1, 1)), new Vector3(Rnd(.1f, .6f), Rnd(-.5f, .3f), 0), Rnd(.5f, .8f), .04f, Hex(0x2a1240), 1, 4, .5f);
        }
        if (t >= T.bCrack3 && f.Once("cr3"))
        {
            Sfx("crack3");
            for (int i = 0; i < 16; i++) Mote(new Vector3(.05f, Rnd(f.yBot + .2f, f.yTop - .2f), Rnd(-1.4f, 1.4f)), new Vector3(Rnd(.1f, .5f), Rnd(-.4f, .2f), 0), Rnd(.5f, .9f), .045f, Hex(0x2a1240), 1, 5, .5f);
        }
        // 击碎
        if (t >= T.bShatter && f.Once("shatter"))
        {
            Sfx("shatter"); StopHiss(.25f / r);  ShatterShards(f);
            for (int i = 0; i < 110; i++)
            {
                var p = new Vector3(Rnd(-.05f, .05f), Rnd(f.yBot + .1f, f.yTop - .1f), Rnd(-1.5f, 1.5f));
                var d = (p - HIT).normalized * Rnd(.3f, 1.2f) + new Vector3(-Rnd(0, .8f), Rnd(.1f, .5f), 0);
                Smoke(p, d, Rnd(1.2f, 2.2f), Rnd(.25f, .4f), Rnd(.8f, 1.4f), .7f, null, -.12f, 1.8f, .05f);
            }
            SparkBurst(HIT, 40, Vector3.left, 1.3f, 3.5f, violetLight, .05f, 4);
            Shock(f, HIT, true, Hex(0xc08cff), 2.6f, .4f, .7f);
            foreach (float y in new[] { f.yTop, f.yBot + .03f })     // 线断开处火星 + 黑气
            {
                SparkBurst(new Vector3(0, y, 0), 18, new Vector3(0, .3f, 0), 1.2f, 2.2f, violetLight, .05f, 4);
                SmokeBurst(new Vector3(0, y, 0), 14, .8f, .2f, .7f, 1.2f, .7f, .3f);
            }
        }
        if (t >= T.bShatter && t < T.bShatter + .5f)                     // 坍塌扬起的黑尘
            for (int k = RateN(60, dt); k > 0; k--)
                Smoke(new Vector3(Rnd(-.8f, .4f), .05f, Rnd(-1.6f, 1.6f)), new Vector3(Rnd(-.4f, .4f), Rnd(.2f, .6f), Rnd(-.3f, .3f)), Rnd(1.2f, 2), .25f, .9f, .5f);
        UpdateShards(f, dt);
    }

    // ---------------- 碎片 ----------------
    void BuildShards(Fx f)
    {
        var pts = new Vector3[SHARD_NR + 1, SHARD_NC + 1];
        for (int rr = 0; rr <= SHARD_NR; rr++)
            for (int c = 0; c <= SHARD_NC; c++)
            {
                float z = -f.W / 2 + c / (float)SHARD_NC * f.W, y = f.yBot + rr / (float)SHARD_NR * f.H;
                if (c > 0 && c < SHARD_NC) z += Rnd(-.4f, .4f) * f.W / SHARD_NC;
                if (rr > 0 && rr < SHARD_NR) y += Rnd(-.4f, .4f) * f.H / SHARD_NR;
                pts[rr, c] = new Vector3(0, y, z);
            }
        for (int rr = 0; rr < SHARD_NR; rr++)
            for (int c = 0; c < SHARD_NC; c++)
            {
                Vector3 a = pts[rr, c], b = pts[rr, c + 1], d = pts[rr + 1, c], e = pts[rr + 1, c + 1];
                if ((rr + c) % 2 == 1) { AddShard(f, a, b, e); AddShard(f, a, e, d); } else { AddShard(f, a, b, d); AddShard(f, b, e, d); }
            }
        int n = f.shards.Count;
        f.shardV = new Vector3[n * 3]; f.shardN = new Vector3[n * 3]; f.shardC = new Color32[n * 3];
        f.edgeV = new Vector3[n * 6]; f.edgeC = new Color32[n * 6];
        var tri = new int[n * 3]; for (int i = 0; i < tri.Length; i++) tri[i] = i;
        var lines = new int[n * 6]; for (int i = 0; i < lines.Length; i++) lines[i] = i;
        f.shardMesh = new Mesh { name = "DarkTrapShards" }; f.shardMesh.MarkDynamic(); f.owned.Add(f.shardMesh);
        f.shardMesh.vertices = f.shardV; f.shardMesh.normals = f.shardN; f.shardMesh.colors32 = f.shardC; f.shardMesh.triangles = tri;
        f.shardEdgeMesh = new Mesh { name = "DarkTrapShardEdges" }; f.shardEdgeMesh.MarkDynamic(); f.owned.Add(f.shardEdgeMesh);
        f.shardEdgeMesh.vertices = f.edgeV; f.shardEdgeMesh.colors32 = f.edgeC; f.shardEdgeMesh.SetIndices(lines, MeshTopology.Lines, 0);
        f.shardMat = Owned(f, new Material(shardShader)); f.shardMat.renderQueue = (int)RenderQueue.Transparent + 4;
        f.shardMat.SetColor(ID_BaseColor, shardColor); f.shardMat.SetColor(ID_Emission, shardEmission); f.shardMat.SetFloat(ID_Metallic, .35f); f.shardMat.SetFloat(ID_Roughness, .18f);
        f.shardEdgeMat = Owned(f, MakeMat(particleShader, null, 4, true));
        f.shardGo = AddMesh("Shards", f.root, f.shardMesh, f.shardMat); f.shardEdgeGo = AddMesh("ShardEdges", f.root, f.shardEdgeMesh, f.shardEdgeMat);
        f.shardGo.SetActive(false); f.shardEdgeGo.SetActive(false);
    }
    void AddShard(Fx f, Vector3 a, Vector3 b, Vector3 c)
    {
        var cen = (a + b + c) / 3;
        var cr = Vector3.Cross(b - a, c - a);
        f.shards.Add(new Shard { home = cen, a = a - cen, b = b - cen, c = c - cen, n = cr.normalized, area = cr.magnitude / 2 });
    }
    void ShatterShards(Fx f)
    {
        if (f.shards.Count == 0) return;
        foreach (var s in f.shards)
        {
            var rel = s.home - f.hit; float d = rel.magnitude; var dir = rel.normalized;
            float pw = 3.2f * Mathf.Exp(-d / 1.1f) + .6f;
            s.on = true; s.t = 0; s.pos = s.home; s.rot = Vector3.zero;
            s.vel = dir * (pw * Rnd(.6f, 1.1f)) + new Vector3(-Rnd(.4f, 2.2f) * (1.2f - Mathf.Min(d, 1.8f) / 2), Rnd(0, .8f), 0);
            if (Rnd(0, 1) < .3f) s.vel.x = Rnd(.2f, 1.2f);               // 少量碎片向攻击方迸出
            s.w = Random3() * Rnd(4, 11);
            s.die = Rnd(.35f, 1.0f); s.dieLen = Rnd(.3f, .45f); s.puffed = 0;
        }
        f.shardsLive = true; f.shardGo.SetActive(true); f.shardEdgeGo.SetActive(true);
    }
    void UpdateShards(Fx f, float dt)
    {
        if (!f.shardsLive) return;
        bool any = false;
        Color32 edgeLive = shardEdgeColor, edgeDying = shardEdgeDyingColor;
        for (int i = 0; i < f.shards.Count; i++)
        {
            var s = f.shards[i]; float alpha = 0, eAlpha = 0, sc = 0; bool dying = false;
            if (s.on)
            {
                s.t += dt;
                s.vel.y -= 6.5f * dt; s.vel *= Mathf.Exp(-.6f * dt); s.pos += s.vel * dt;
                if (s.pos.y < .03f) { s.pos.y = .03f; s.vel.y = Mathf.Abs(s.vel.y) * .25f; s.vel.x *= .6f; s.vel.z *= .6f; s.w *= .6f; }
                s.rot += s.w * dt;
                float k = Seg(s.t, s.die, s.die + s.dieLen);
                sc = 1 - EaseIn(k) * .95f; alpha = .92f * (1 - k); eAlpha = Mathf.Max(0, .95f * (1 - k * 1.2f)); dying = k > 0;
                if (k > 0 && s.puffed < 4 && Chance(.5f, dt))           // 化为黑气
                {
                    s.puffed++;
                    Smoke(s.pos, new Vector3(Rnd(-.2f, .2f), Rnd(.2f, .6f), Rnd(-.2f, .2f)), Rnd(.9f, 1.5f), .15f + s.area * .6f, .5f + s.area, .65f);
                }
                if (k >= 1) s.on = false; else any = true;
            }
            var q = Quaternion.Euler(s.rot * Mathf.Rad2Deg);
            Vector3 pa = s.pos + q * (s.a * sc), pb = s.pos + q * (s.b * sc), pc = s.pos + q * (s.c * sc), nn = q * s.n;
            byte ab = (byte)Mathf.RoundToInt(Mathf.Clamp01(s.on ? alpha : 0) * 255), eb = (byte)Mathf.RoundToInt(Mathf.Clamp01(s.on ? eAlpha : 0) * 255);
            var sCol = new Color32(255, 255, 255, ab); var eCol = dying ? edgeDying : edgeLive; eCol.a = eb;
            int v = i * 3; f.shardV[v] = pa; f.shardV[v + 1] = pb; f.shardV[v + 2] = pc;
            f.shardN[v] = nn; f.shardN[v + 1] = nn; f.shardN[v + 2] = nn;
            f.shardC[v] = sCol; f.shardC[v + 1] = sCol; f.shardC[v + 2] = sCol;
            int e = i * 6; f.edgeV[e] = pa; f.edgeV[e + 1] = pb; f.edgeV[e + 2] = pb; f.edgeV[e + 3] = pc; f.edgeV[e + 4] = pc; f.edgeV[e + 5] = pa;
            for (int j = 0; j < 6; j++) f.edgeC[e + j] = eCol;
        }
        f.shardMesh.vertices = f.shardV; f.shardMesh.normals = f.shardN; f.shardMesh.colors32 = f.shardC;
        f.shardEdgeMesh.vertices = f.edgeV; f.shardEdgeMesh.colors32 = f.edgeC;
        var big = new Bounds(new Vector3(0, 2, 0), new Vector3(30, 10, 30));
        f.shardMesh.bounds = big; f.shardEdgeMesh.bounds = big;
        if (!any) { f.shardsLive = false; f.shardGo.SetActive(false); f.shardEdgeGo.SetActive(false); }
    }

    // ---------------- 冲击环 ----------------
    // wallFacing = true：环面在墙面平面内（网页版 rotation.y = π/2）；false：环面朝 ±Z（rotation.y = 0）
    void Shock(Fx f, Vector3 p, bool wallFacing, Color col, float size, float life, float alpha)
    {
        var mat = MakeMat(particleShader, ringTex, 7, true);
        var tr = AddMesh("Shock", f.root, quadMesh, mat).transform; tr.localPosition = p; tr.localRotation = wallFacing ? WALL_ROT : Quaternion.identity; tr.localScale = Vector3.one * .1f;
        SetAlpha(mat, col, 0);
        f.rings.Add(new Ring { tr = tr, m = mat, col = col, life = life, size = size, alpha = alpha });
    }
    void UpdateRings(Fx f, float dt)
    {
        for (int i = f.rings.Count - 1; i >= 0; i--)
        {
            var g = f.rings[i]; g.t += dt; float k = g.t / g.life;
            if (k >= 1) { if (g.tr) Destroy(g.tr.gameObject); if (g.m) Destroy(g.m); f.rings.RemoveAt(i); continue; }
            g.tr.localScale = Vector3.one * (.1f + EaseOut(k) * g.size); SetAlpha(g.m, g.col, g.alpha * (1 - k));
        }
    }

    // ---------------- 粒子发射（根节点本地坐标） ----------------
    Color SmokeCol() => smokeColors != null && smokeColors.Length > 0 ? smokeColors[rng.Next(smokeColors.Length)] : Color.black;
    void Smoke(Vector3 p, Vector3 v, float life, float s0, float s1, float a = .55f, Color? col = null, float grav = -.1f, float drag = 1.2f, float fadeIn = .12f, Swirl sw = null)
        => smokePool.Emit(p, v, life, s0, s1, col ?? SmokeCol(), a, grav, drag, fadeIn, sw);
    void Mote(Vector3 p, Vector3 v, float life, float s, Color col, float a = 1, float grav = 0, float drag = 2, float fadeIn = .12f, Swirl sw = null)
        => motePool.Emit(p, v, life, s, s * .2f, col, a, grav, drag, fadeIn, sw);
    void SparkBurst(Vector3 p, int n, Vector3 dir, float spread, float sp, Color col, float size = .07f, float grav = 5)
    {
        for (int i = 0; i < n; i++)
        {
            var v = dir * (sp * Rnd(.4f, 1)) + Random3() * (spread * sp);
            Mote(p, v, Rnd(.2f, .5f), size * Rnd(.7f, 1.3f), col, 1, grav, 2.5f, .02f);
        }
    }
    void SmokeBurst(Vector3 p, int n, float sp, float s0, float s1, float life = 1, float a = .7f, float up = .3f)
    {
        for (int i = 0; i < n; i++)
        {
            var d = Random3().normalized * (Rnd(.3f, 1) * sp); d.y += up;
            Smoke(p + new Vector3(Rnd(-.05f, .05f), Rnd(-.05f, .05f), Rnd(-.05f, .05f)), d, life * Rnd(.7f, 1.3f), s0, s1, a, null, -.25f, 2.2f, .05f);
        }
    }
    // 在墙面当前覆盖区域内随机取点
    Vector3 WallPoint(Fx f, float prog, float draw)
    {
        float half = prog * f.H / 2; bool top = Rnd(0, 1) < .5f;
        float y = top ? f.yTop - Rnd(0, 1) * half : f.yBot + Rnd(0, 1) * half;
        return new Vector3(Rnd(-.03f, .06f), y, Rnd(-1, 1) * draw * f.W / 2);
    }
    // 按每秒速率发射（随 dt 缩放，慢放下密度一致）—— 同网页版 rateN
    int RateN(float perSec, float dt) { float x = perSec * dt; int n = Mathf.FloorToInt(x); return n + (Rnd(0, 1) < x - n ? 1 : 0); }
    // 网页版按"每帧概率"生成粒子（60 fps 基准）；这里换算成与帧率无关的概率
    bool Chance(float perFrame60, float dt) => Rnd(0, 1) < perFrame60 * dt * 60;
    Vector3 Random3() => new Vector3(Rnd(-1, 1), Rnd(-1, 1), Rnd(-1, 1));

    // ---------------- 音效 ----------------
    void Sfx(string name) { if (sound && sfxOne) { LastAudioClip = synthesis.Get(name); sfxOne.PlayOneShot(LastAudioClip, volume); } }
    // 黑气嘶声：0 → 满音量线性淡入 0.4 / r 秒（同网页版 hissStart）
    void StartHiss(float r)
    {
        if (!hissSrc) return;
        hissSrc.Stop(); hissSrc.clip = synthesis.GetHissLoop(); hissSrc.volume = 0; hissVol = 0;
        hissTarget = 1; hissSpeed = 1 / Mathf.Max(.01f, .4f / r);
        hissSrc.Play();
    }
    // fade：淡出秒数（调用处已按网页版除以 r）
    void StopHiss(float fade)
    {
        hissTarget = 0; hissSpeed = Mathf.Max(hissVol, .001f) / Mathf.Max(.01f, fade);
    }

    // ---------------- 工具 ----------------
    static Material Owned(Fx f, Material m) { f.owned.Add(m); return m; }
    static void SetAlpha(Material m, Color c, float a) { c.a = a; m.SetColor(ID_BaseColor, c); }
    static Color LerpLinear(Color a, Color b, float k) => Color.Lerp(a.linear, b.linear, k).gamma;   // three.js 的 Color.lerp 在线性空间里插值

    GameObject AddMesh(string name, Transform parent, Mesh mesh, Material mat)
    {
        var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
        go.transform.SetParent(parent, false);
        go.GetComponent<MeshFilter>().sharedMesh = mesh;
        var mr = go.GetComponent<MeshRenderer>(); mr.sharedMaterial = mat; mr.shadowCastingMode = ShadowCastingMode.Off; mr.receiveShadows = false;
        return go;
    }
    void Cleanup(Fx f, bool clearPools = true)
    {
        foreach (var g in f.rings) { if (g.m) Destroy(g.m); }
        foreach (var o in f.owned) if (o) Destroy(o);
        if (f.root) Destroy(f.root.gameObject);
        if (clearPools) { smokePool?.Clear(); motePool?.Clear(); }
    }

    // 透明材质（DarkTrapParticle）：贴图只用 Alpha，颜色 = _BaseColor；queueOffset 对应网页版 renderOrder
    Material MakeMat(Shader sh, Texture tex, int queueOffset, bool depthTest)
    {
        var m = new Material(sh);
        if (tex) m.SetTexture(ID_MainTex, tex);
        m.SetColor(ID_BaseColor, Color.white);
        m.SetFloat(ID_ZTest, (float)(depthTest ? CompareFunction.LessEqual : CompareFunction.Always));
        m.renderQueue = (int)RenderQueue.Transparent + queueOffset;
        return m;
    }

    // ---------------- 网格 ----------------
    // 暗幕网格：宽 w × 高 h 的细分平面（本地 XY，中心在原点），细分供凹陷 / 鼓包 / 颤抖用
    static Mesh BuildWallMesh(float w, float h, int sx, int sy)
    {
        var verts = new Vector3[(sx + 1) * (sy + 1)]; var tris = new int[sx * sy * 6];
        for (int j = 0; j <= sy; j++) for (int i = 0; i <= sx; i++)
            verts[j * (sx + 1) + i] = new Vector3((i / (float)sx - .5f) * w, (j / (float)sy - .5f) * h, 0);
        int k = 0;
        for (int j = 0; j < sy; j++) for (int i = 0; i < sx; i++)
        {
            int a = j * (sx + 1) + i, b = a + 1, c = a + sx + 1, d = c + 1;
            tris[k++] = a; tris[k++] = c; tris[k++] = b; tris[k++] = b; tris[k++] = c; tris[k++] = d;
        }
        var m = new Mesh { name = "DarkTrapCurtain" };
        m.vertices = verts; m.triangles = tris;
        m.bounds = new Bounds(Vector3.zero, new Vector3(w + .5f, h + .5f, 2f));   // 顶点在 Shader 里沿 Z 起伏（凹陷 0.38 m），包围盒留足
        return m;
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
    // 半条线的平面带：沿 Z 从 0 伸到 sign（长度由 localScale.z 缩放），横截面方向 across（贴图 V 方向），中心偏移 offset
    static Mesh StripMesh(float sign, Vector3 offset, Vector3 across)
    {
        var m = new Mesh();
        Vector3 a0 = offset - across / 2, a1 = offset + across / 2, dz = new Vector3(0, 0, sign);
        m.vertices = new[] { a0, a0 + dz, a1, a1 + dz };
        m.uv = new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 1), new Vector2(1, 1) };
        m.colors = new[] { Color.white, Color.white, Color.white, Color.white };
        m.triangles = new[] { 0, 2, 1, 1, 2, 3 };
        m.RecalculateNormals(); m.RecalculateBounds(); return m;
    }
    // 三角形按期望朝向自动调整绕序（Unity：cross(b-a, c-a) 为正面法线）
    static void Tri(List<int> idx, List<Vector3> v, int a, int b, int c, Vector3 outward)
    {
        if (Vector3.Dot(Vector3.Cross(v[b] - v[a], v[c] - v[a]), outward) >= 0) { idx.Add(a); idx.Add(b); idx.Add(c); }
        else { idx.Add(a); idx.Add(c); idx.Add(b); }
    }
    // 线的圆管（半条）：半径 r，沿 Z 从 0 到 sign，带两端盖（同 three.js CylinderGeometry）
    static Mesh CylinderMesh(float r, int seg, float sign)
    {
        var v = new List<Vector3>(); var n = new List<Vector3>(); var idx = new List<int>();
        for (int i = 0; i <= seg; i++)
        {
            float a = i / (float)seg * Mathf.PI * 2; var d = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0);
            v.Add(d * r); n.Add(d); v.Add(d * r + new Vector3(0, 0, sign)); n.Add(d);
        }
        for (int i = 0; i < seg; i++)
        {
            int a = i * 2, b = a + 1, c = a + 2, d = a + 3; var o = (n[a] + n[c]) * .5f;
            Tri(idx, v, a, c, b, o); Tri(idx, v, b, c, d, o);
        }
        for (int cap = 0; cap < 2; cap++)
        {
            float z = cap * sign; var nz = new Vector3(0, 0, cap == 0 ? -sign : sign);
            int center = v.Count; v.Add(new Vector3(0, 0, z)); n.Add(nz);
            int start = v.Count;
            for (int i = 0; i <= seg; i++) { float a = i / (float)seg * Mathf.PI * 2; v.Add(new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, z)); n.Add(nz); }
            for (int i = 0; i < seg; i++) Tri(idx, v, center, start + i, start + i + 1, nz);
        }
        var m = new Mesh { name = "DarkTrapLineTube" };
        m.SetVertices(v); m.SetNormals(n); m.SetTriangles(idx, 0); m.RecalculateBounds();
        return m;
    }
    static Mesh SphereMesh(float r, int ws, int hs)
    {
        var v = new List<Vector3>(); var n = new List<Vector3>(); var idx = new List<int>();
        for (int j = 0; j <= hs; j++)
        {
            float th = j / (float)hs * Mathf.PI;
            for (int i = 0; i <= ws; i++)
            {
                float ph = i / (float)ws * Mathf.PI * 2;
                var d = new Vector3(-Mathf.Cos(ph) * Mathf.Sin(th), Mathf.Cos(th), Mathf.Sin(ph) * Mathf.Sin(th));
                v.Add(d * r); n.Add(d);
            }
        }
        for (int j = 0; j < hs; j++)
            for (int i = 0; i < ws; i++)
            {
                int a = j * (ws + 1) + i, b = a + 1, c = a + ws + 1, d = c + 1;
                var o = (n[a] + n[b] + n[c] + n[d]).normalized;
                if (j != 0) Tri(idx, v, a, c, b, o);
                if (j != hs - 1) Tri(idx, v, b, c, d, o);
            }
        var m = new Mesh { name = "DarkTrapSphere" };
        m.SetVertices(v); m.SetNormals(n); m.SetTriangles(idx, 0); m.RecalculateBounds();
        return m;
    }

    // ---------------- 贴图（与网页版 canvas 贴图相同的渐变，只用 Alpha） ----------------
    static Texture2D NewTex(int w, int h, string name) => new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, name = name };
    static float Stops(float x, float[] st, float[] av)
    {
        if (x <= st[0]) return av[0];
        for (int i = 0; i < st.Length - 1; i++)
            if (x <= st[i + 1]) return st[i + 1] - st[i] < 1e-6f ? av[i + 1] : Mathf.Lerp(av[i], av[i + 1], (x - st[i]) / (st[i + 1] - st[i]));
        return av[av.Length - 1];
    }
    // 径向渐变（距中心的归一化距离 0..1 → alpha）
    static Texture2D MakeRadialTex(int w, string name, float[] st, float[] av)
    {
        var tex = NewTex(w, w, name); var px = new Color[w * w];
        for (int y = 0; y < w; y++) for (int x = 0; x < w; x++)
        {
            float d = Vector2.Distance(new Vector2(x + .5f, y + .5f), new Vector2(w / 2f, w / 2f)) / (w / 2f);
            px[y * w + x] = new Color(1, 1, 1, Mathf.Clamp01(Stops(d, st, av)));
        }
        tex.SetPixels(px); tex.Apply(); return tex;
    }
    // 烟团：26 个随机柔光团（中心 alpha 0.22）source-over 叠加，再乘径向衰减（1 → 0.55 处 0.8 → 边缘 0），边缘必为 0
    static Texture2D MakeSmokeTex()
    {
        const int w = 128; var tex = NewTex(w, w, "DarkTrapSmoke"); var px = new Color[w * w]; var r = new System.Random(11);
        System.Func<float, float, float> R = (a, b) => a + (float)r.NextDouble() * (b - a);
        var blobs = new Vector3[26];
        for (int i = 0; i < blobs.Length; i++) { float a = R(0, 6.28f), d = R(0, 26); blobs[i] = new Vector3(w / 2f + Mathf.Cos(a) * d, w / 2f + Mathf.Sin(a) * d, R(14, 30)); }
        float[] mst = { 0, .55f, 1 }, mav = { 1, .8f, 0 };
        for (int y = 0; y < w; y++) for (int x = 0; x < w; x++)
        {
            float al = 0; var p = new Vector2(x + .5f, y + .5f);
            foreach (var b in blobs)
            {
                float d = Vector2.Distance(p, new Vector2(b.x, b.y)) / b.z;
                if (d < 1) { float s = .22f * (1 - d); al = s + al * (1 - s); }
            }
            float dm = Vector2.Distance(p, new Vector2(w / 2f, w / 2f)) / (w / 2f);
            px[y * w + x] = new Color(1, 1, 1, al * Stops(dm, mst, mav));
        }
        tex.SetPixels(px); tex.Apply(); return tex;
    }
    // 光带横截面（沿 V）：0 → 0.38 处 0.3 → 0.5 处 1 → 0.62 处 0.3 → 0
    static Texture2D MakeBarTex()
    {
        const int w = 8, h = 128; var tex = NewTex(w, h, "DarkTrapBar"); var px = new Color[w * h];
        float[] st = { 0, .38f, .5f, .62f, 1 }, av = { 0, .3f, 1, .3f, 0 };
        for (int y = 0; y < h; y++)
        {
            float a = Stops((y + .5f) / h, st, av);
            for (int x = 0; x < w; x++) px[y * w + x] = new Color(1, 1, 1, a);
        }
        tex.SetPixels(px); tex.Apply(); return tex;
    }
    // 实心圆（枪的地面阴影，同网页版 CircleGeometry）
    static Color Hex(int rgb) => new Color32((byte)(rgb >> 16), (byte)(rgb >> 8 & 255), (byte)(rgb & 255), 255);
    static float Seg(float t, float a, float b) => Mathf.Clamp01((t - a) / (b - a));
    static float EaseOut(float t) => 1 - Mathf.Pow(1 - t, 3);
    static float EaseIn(float t) => t * t * t;
    static float EaseInOut(float t) => t < .5f ? 4 * t * t * t : 1 - Mathf.Pow(-2 * t + 2, 3) / 2;
    float Rnd(float a, float b) => a + (float)rng.NextDouble() * (b - a);

    // ================================================================
    // 吸入运动（变体 A：黑气 / 火星绕命中点旋转收缩）
    class Swirl
    {
        public Vector3 c; public float tang, pull;
        public Swirl(Vector3 c, float tang, float pull) { this.c = c; this.tang = tang; this.pull = pull; }
    }

    // 点粒子池：一个动态网格（面向相机的四边形）= 一次 draw call，普通混合；位置在根节点本地坐标里模拟
    class Pool
    {
        readonly int cap; int n, prevN;
        readonly Vector3[] p, v; readonly float[] life, t, s0, s1, a, grav, drag, rot, vr, fadeIn; readonly Color32[] col; readonly Swirl[] sw;
        readonly Vector3[] verts; readonly Color32[] cols; readonly Mesh mesh; readonly GameObject go; readonly Material mat;
        readonly DarkTrapWall owner;
        public Pool(DarkTrapWall owner, int cap, Material mat, string name)
        {
            this.owner = owner; this.cap = cap; this.mat = mat;
            p = new Vector3[cap]; v = new Vector3[cap]; life = new float[cap]; t = new float[cap]; s0 = new float[cap]; s1 = new float[cap];
            a = new float[cap]; grav = new float[cap]; drag = new float[cap]; rot = new float[cap]; vr = new float[cap]; fadeIn = new float[cap];
            col = new Color32[cap]; sw = new Swirl[cap];
            verts = new Vector3[cap * 4]; cols = new Color32[cap * 4];
            var uv = new Vector2[cap * 4]; var tri = new int[cap * 6];
            for (int i = 0; i < cap; i++)
            {
                uv[i * 4] = new Vector2(0, 0); uv[i * 4 + 1] = new Vector2(1, 0); uv[i * 4 + 2] = new Vector2(0, 1); uv[i * 4 + 3] = new Vector2(1, 1);
                int b = i * 4, k = i * 6; tri[k] = b; tri[k + 1] = b + 2; tri[k + 2] = b + 1; tri[k + 3] = b + 1; tri[k + 4] = b + 2; tri[k + 5] = b + 3;
            }
            mesh = new Mesh { name = name, indexFormat = IndexFormat.UInt32 }; mesh.MarkDynamic();
            mesh.vertices = verts; mesh.uv = uv; mesh.colors32 = cols; mesh.triangles = tri;
            mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 200);
            go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            go.GetComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.GetComponent<MeshRenderer>(); mr.sharedMaterial = mat; mr.shadowCastingMode = ShadowCastingMode.Off; mr.receiveShadows = false;
        }
        // 网格跟随根节点（位置 / 朝向 / 缩放），粒子坐标即根节点本地坐标
        public void Attach(Transform root)
        {
            go.transform.SetPositionAndRotation(root.position, root.rotation);
            go.transform.localScale = root.localScale;
        }
        public void Clear() { n = 0; }
        public void Emit(Vector3 pos, Vector3 vel, float lf, float sz0, float sz1, Color c, float alpha, float g, float dr, float fi, Swirl s)
        {
            if (n >= cap) return;
            int i = n++;
            p[i] = pos; v[i] = vel; life[i] = lf; t[i] = 0; s0[i] = sz0; s1[i] = sz1; col[i] = c; a[i] = alpha; grav[i] = g; drag[i] = dr;
            rot[i] = owner.Rnd(0, 6.28f); vr[i] = owner.Rnd(-1.5f, 1.5f); fadeIn[i] = fi; sw[i] = s;
        }
        public void Update(float dt, Vector3 right, Vector3 up)
        {
            int w = 0;
            for (int i = 0; i < n; i++)
            {
                t[i] += dt; if (t[i] >= life[i]) continue;
                v[i] *= Mathf.Exp(-drag[i] * dt); v[i].y -= grav[i] * dt;
                if (sw[i] != null)                                         // 向吸入点旋转收缩
                {
                    var s = sw[i]; var d = p[i] - s.c; float rr = d.magnitude;
                    var tang = new Vector3(0, d.z, -d.y).normalized * s.tang;   // = 网页版 (0, -d.z, d.y)，Z 取反后同一转向
                    v[i] = tang + d * (-s.pull / Mathf.Max(rr, .05f));
                }
                p[i] += v[i] * dt; rot[i] += vr[i] * dt;
                if (w != i) { p[w] = p[i]; v[w] = v[i]; life[w] = life[i]; t[w] = t[i]; s0[w] = s0[i]; s1[w] = s1[i]; col[w] = col[i]; a[w] = a[i]; grav[w] = grav[i]; drag[w] = drag[i]; rot[w] = rot[i]; vr[w] = vr[i]; fadeIn[w] = fadeIn[i]; sw[w] = sw[i]; }
                w++;
            }
            for (int i = w; i < n; i++) sw[i] = null;
            n = w;
            for (int i = 0; i < n; i++)
            {
                float k = t[i] / life[i];
                float size = s0[i] + (s1[i] - s0[i]) * EaseOut(k);
                float al = a[i] * Mathf.Min(1, k / fadeIn[i]) * (1 - k) * (1 - k * .3f);
                float c = Mathf.Cos(rot[i]) * size * .5f, s = Mathf.Sin(rot[i]) * size * .5f;
                Vector3 ax = right * c + up * s, ay = up * c - right * s;
                int b = i * 4;
                verts[b] = p[i] - ax - ay; verts[b + 1] = p[i] + ax - ay; verts[b + 2] = p[i] - ax + ay; verts[b + 3] = p[i] + ax + ay;
                var cc = col[i]; cc.a = (byte)Mathf.RoundToInt(Mathf.Clamp01(al) * 255);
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
        public void Dispose()
        {
            if (go) Object.Destroy(go);
            if (mesh) Object.Destroy(mesh);
            if (mat) Object.Destroy(mat);
        }
    }
}

}
