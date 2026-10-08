using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace YuanQi3D.Battle
{
// Source curtain animation, with contacts supplied only by resolved combat playback.
public sealed class QingReflectWall : MonoBehaviour, ISkillVfx
{
    public const float Lifetime = 5.4f, GrowEnd = .95f, DarkReturnDuration = .65f;
    const float effectScale = .75f, wallWidth = 3f, wallHeight = 2.57f, groundOffset = .03f;
    const float curtainIntensity = 1f, volume = .65f, spatialBlend = 0f;
    readonly Color goldColor = new Color32(0xff,0xd2,0x7a,255), hotColor = new Color32(0xff,0xf6,0xdc,255);
    readonly Color darkCoreColor = new Color32(0x0c,0x06,0x10,255), darkSmokeColor = new Color32(0x2a,0x12,0x38,255);
    Shader curtainShader, unlitShader;
    readonly QingSfx synthesis = new QingSfx();
    sealed class Timeline
    {
        public float drawEnd = .35f, growEnd = GrowEnd, retractStart = 4.2f, retractEnd = 4.8f, fadeEnd = 5.1f, end = Lifetime;
    }
    readonly Timeline timing = new Timeline();
    bool casting, useUnscaledTime;
    float previewAge;
    public bool IsCasting => casting && fx != null;
    public float Elapsed => fx?.t ?? 0;
    public Transform WorldRoot => fx?.root;
    public Transform Panel => fx?.wall;
    public Material CurtainMaterial => fx?.wallMat;
    public int BulletImpactCount { get; private set; }
    public int DarkImpactCount { get; private set; }
    public Vector3 LastContact { get; private set; }
    public AudioClip LastAudioClip { get; private set; }
    public Material ReturnBulletMaterial { get; private set; }
    public bool HasDarkReturn => returns.Count > 0;
    public void ApplyPose() { }
    public static QingReflectWall Spawn(Transform owner, bool unscaledTime = false)
    {
        var go = new GameObject("Qing wall skill VFX"); go.transform.SetParent(owner, false);
        var effect = go.AddComponent<QingReflectWall>(); effect.useUnscaledTime = unscaledTime; return effect;
    }
    static Material Template(string name) => Resources.Load<Material>("YuanQi/Battle/VFX/Qing/" + name)
        ?? throw new System.InvalidOperationException("Missing Qing material: " + name);
    // ---------------- 常量 ----------------
    const int MAXH = 4;                                       // 光幕同时记录的受击点数（与 QingCurtain.shader 的 _Hit0.._Hit3 对应）

    static readonly Quaternion WALL_ROT = Quaternion.LookRotation(Vector3.right, Vector3.up);   // 墙面本地 +Z → 根节点 +X，本地 +X → 根节点 -Z

    static readonly int ID_TimeS = Shader.PropertyToID("_TimeS"), ID_Top = Shader.PropertyToID("_Top"), ID_Bot = Shader.PropertyToID("_Bot"),
        ID_Draw = Shader.PropertyToID("_Draw"), ID_Seam = Shader.PropertyToID("_Seam"), ID_Flash = Shader.PropertyToID("_Flash"),
        ID_Alpha = Shader.PropertyToID("_Alpha"), ID_Intensity = Shader.PropertyToID("_Intensity"), ID_Size = Shader.PropertyToID("_Size"),
        ID_ColA = Shader.PropertyToID("_ColA"), ID_ColB = Shader.PropertyToID("_ColB"), ID_BaseColor = Shader.PropertyToID("_BaseColor");
    static readonly int[] ID_Hit = { Shader.PropertyToID("_Hit0"), Shader.PropertyToID("_Hit1"), Shader.PropertyToID("_Hit2"), Shader.PropertyToID("_Hit3") };

    class LineFx
    {
        public Transform g, v, h, halo, core; public Transform[] ends = new Transform[2];
        public Material vMat, hMat, haloMat, coreMat; public Material[] endMat = new Material[2];
        public float haloOp; public bool ground;
    }
    class Ring { public Transform tr; public Material m; public Color col; public float t, life, size, alpha; }
    class Fx
    {
        public Transform root, wall, foot, seamFlash;
        public Material wallMat, footMat, seamMat;
        public LineFx top, bot;
        public readonly List<Ring> rings = new List<Ring>();
        public readonly Vector4[] hits = new Vector4[MAXH]; public int hitN;
        public float t, accA, yBot, yTop, ySeam, W, H, tBHit = -100, tOHit = -100;
        public readonly HashSet<string> flags = new HashSet<string>();
        public readonly List<Object> owned = new List<Object>();
        public bool Once(string k) => flags.Add(k);
    }
    sealed class DarkReturn
    { public Transform orb, rim; public Material coreMat, rimMat; public Vector3 from, to; public float age; }
    readonly List<DarkReturn> returns = new List<DarkReturn>();
    Fx fx; Billboards parts; AudioSource sfxOne;
    Mesh quadMesh, flatQuad; Texture2D softTex, smokeTex, ringTex, barTex;
    readonly System.Random rng = new System.Random();
    void Awake()
    {
        curtainShader = Template("Curtain").shader; unlitShader = Template("Particles").shader;
        ReturnBulletMaterial = ParticleMat(null, true); SetAlpha(ReturnBulletMaterial, Hex(0xffd890), 1);
        softTex = MakeSoftTex(); smokeTex = MakeSmokeTex(); ringTex = MakeRingTex(); barTex = MakeBarTex();
        quadMesh = Quad(new Vector3(-.5f,-.5f,0), Vector3.right, Vector3.up);
        flatQuad = Quad(new Vector3(-.5f,0,-.5f), Vector3.right, Vector3.forward);
        parts = new Billboards(unlitShader, softTex, smokeTex, quadMesh);
        sfxOne = gameObject.AddComponent<AudioSource>(); sfxOne.playOnAwake = false; sfxOne.spatialBlend = spatialBlend;
    }
    void OnDestroy()
    {
        if (sfxOne) sfxOne.Stop(); synthesis.Dispose(); parts?.Dispose();
        foreach (var r in returns) { if(r.coreMat) Destroy(r.coreMat); if(r.rimMat) Destroy(r.rimMat); }
        returns.Clear();
        if (fx != null) Cleanup(fx);
        if (ReturnBulletMaterial) Destroy(ReturnBulletMaterial);
        foreach (var o in new Object[] {quadMesh, flatQuad, softTex, smokeTex, ringTex, barTex}) if(o) Destroy(o);
    }
    public void BeginPreview(Vector3 ground, Vector3 incomingDirection)
    {
        if (fx != null) return;
        CreatePanel(ground, incomingDirection); Sfx("lineDraw"); UpdatePreview(0);
    }
    public void BeginCast(Vector3 ground, Vector3 incomingDirection)
    {
        if (IsCasting) return;
        bool hadPreview = fx != null;
        if (!hadPreview) CreatePanel(ground, incomingDirection);
        SetAnchor(fx.root, ground, incomingDirection);
        casting = true; fx.t = hadPreview ? timing.drawEnd : 0;
        if (!hadPreview) Sfx("lineDraw");
        UpdateFx(0);
    }
    void SetAnchor(Transform root, Vector3 ground, Vector3 incomingDirection)
    {
        incomingDirection.y = 0;
        if(incomingDirection.sqrMagnitude < .001f) incomingDirection = -transform.parent.forward;
        var normal = -incomingDirection.normalized;
        root.SetPositionAndRotation(ground + normal * .65f, Quaternion.LookRotation(Vector3.Cross(normal,Vector3.up),Vector3.up));
    }
    void CreatePanel(Vector3 ground, Vector3 incomingDirection)
    {
        parts.scale = effectScale;
        var f = new Fx();
        f.W = wallWidth; f.H = wallHeight; f.yBot = groundOffset; f.yTop = groundOffset + wallHeight; f.ySeam = groundOffset + wallHeight / 2;
        f.root = new GameObject("QingReflectWall_FX").transform;
        SetAnchor(f.root, ground, incomingDirection);
        f.root.localScale = Vector3.one * effectScale;
        // ---- 光幕：一整面细分平面，本地 +Z 朝向来袭方 ----
        f.wall = new GameObject("QingCurtain").transform; f.wall.SetParent(f.root, false);
        f.wall.localPosition = new Vector3(0, f.ySeam, 0); f.wall.localRotation = WALL_ROT;
        var wallMesh = BuildWallMesh(f.W, f.H, 90, 80); f.owned.Add(wallMesh);
        f.wallMat = new Material(curtainShader); f.owned.Add(f.wallMat);
        f.wallMat.SetColor(ID_ColA, goldColor); f.wallMat.SetColor(ID_ColB, hotColor);
        f.wallMat.SetVector(ID_Size, new Vector4(f.W, f.H, 0, 0));
        f.wallMat.renderQueue = (int)RenderQueue.Transparent;
        for (int i = 0; i < MAXH; i++) { f.hits[i] = Vector4.zero; f.wallMat.SetVector(ID_Hit[i], Vector4.zero); }
        AddMesh("Curtain", f.wall, wallMesh, f.wallMat);

        // ---- 两条光线 ----
        f.top = MakeLine(f, f.yTop, false);
        f.bot = MakeLine(f, f.yBot + .005f, true);

        // 地面墙脚光晕
        f.footMat = Owned(f, ParticleMat(softTex, true));
        f.foot = AddMesh("FootGlow", f.root, flatQuad, f.footMat).transform;
        f.foot.localPosition = new Vector3(0, .015f, 0); f.foot.localScale = new Vector3(1.4f, 1, f.W * 1.25f);
        // 合缝闪光条（墙面内的横向亮带）
        f.seamMat = Owned(f, ParticleMat(barTex, true));
        f.seamFlash = AddMesh("SeamFlash", f.root, quadMesh, f.seamMat).transform;
        f.seamFlash.localPosition = new Vector3(.02f, f.ySeam, 0); f.seamFlash.localRotation = WALL_ROT;

        fx = f;
    }
    void UpdatePreview(float dt)
    {
        previewAge += dt;
        float draw = EaseOut(Seg(previewAge,0,timing.drawEnd));
        SetLine(fx,fx.top,draw,1,0,previewAge); SetLine(fx,fx.bot,draw,1,0,previewAge);
        fx.wall.gameObject.SetActive(false); fx.foot.gameObject.SetActive(false); fx.seamFlash.gameObject.SetActive(false);
    }
    public void HoldOpenUntil(float age)
    {
        timing.retractStart = Mathf.Max(timing.retractStart, age);
        timing.retractEnd = timing.retractStart + .6f; timing.fadeEnd = timing.retractEnd + .3f; timing.end = timing.fadeEnd + .3f;
    }
    public Vector3 ContactPoint(Vector3 aim)
    {
        if (Panel == null) return aim;
        var p = Panel.InverseTransformPoint(aim);
        p.x = Mathf.Clamp(p.x,-wallWidth*.45f,wallWidth*.45f);
        p.y = Mathf.Clamp(p.y,-wallHeight*.45f,wallHeight*.45f); p.z = 0;
        return Panel.TransformPoint(p);
    }
    public void HitBullet(Vector3 point)
    {
        if(!IsCasting) return;
        LastContact = ContactPoint(point); BulletImpactCount++; fx.tBHit = fx.t;
        var p = fx.root.InverseTransformPoint(LastContact);
        Sfx("ricochet"); AddHit(fx,p,1);
        SparkBurst(fx,p + Vector3.right*.03f,26,Vector3.right,.9f,4,Hex(0xffe6a0));
        SparkBurst(fx,p + Vector3.right*.03f,10,Vector3.right,.6f,3,Hex(0xff9a40));
        Shock(fx,p + Vector3.right*.03f,hotColor,.8f,.3f,true,.6f);
    }
    public void BulletReturned(Vector3 point)
    {
        if(!IsCasting) return;
        Sfx("clink"); SparkBurst(fx,fx.root.InverseTransformPoint(point),18,Vector3.right,.8f,3,Hex(0xffc070));
    }
    public void ReflectDark(Vector3 point, Vector3 attacker)
    {
        if(!IsCasting) return;
        LastContact = ContactPoint(point); DarkImpactCount++; fx.tOHit = fx.t;
        HoldOpenUntil(Elapsed + DarkReturnDuration + .4f);
        var p = fx.root.InverseTransformPoint(LastContact);
        Sfx("darkReflect"); AddHit(fx,p,2);
        for(int i=0;i<34;i++)
        {
            float a=Rnd(0,Mathf.PI*2), sp=Rnd(1,3.2f);
            Smoke(fx,p+Vector3.right*.12f,new Vector3(Rnd(.3f,1.6f),Mathf.Sin(a)*sp,Mathf.Cos(a)*sp),Rnd(.7f,1.2f),Rnd(.15f,.26f),Rnd(.5f,.8f),i%3!=0?Hex(0x0a0510):Hex(0x2e1442),.9f,.6f,3);
        }
        SparkBurst(fx,p+Vector3.right*.04f,24,Vector3.right,1.1f,3.5f,Hex(0xfff0c0));
        Shock(fx,p+Vector3.right*.04f,hotColor,1.6f,.45f,true,.6f);
        var r = new DarkReturn { from=LastContact, to=attacker };
        r.coreMat=ParticleMat(null,false); r.rimMat=ParticleMat(ringTex,false);
        r.orb=Prim(PrimitiveType.Sphere,fx.root,r.coreMat); r.orb.name="Qing reflected dark orb";
        r.rim=AddMesh("Qing dark orb rim",fx.root,quadMesh,r.rimMat).transform;
        returns.Add(r); UpdateReturns(0);
    }
    void UpdateReturns(float dt)
    {
        for(int i=returns.Count-1;i>=0;i--)
        {
            var r=returns[i]; r.age+=dt; float k=Mathf.Clamp01(r.age/DarkReturnDuration);
            var pos=Vector3.Lerp(r.from,r.to,k); float squash=1-.45f*Mathf.Exp(-r.age*14);
            r.orb.position=pos; r.orb.localRotation=Quaternion.identity;
            r.orb.localScale=new Vector3(.4f*squash,.4f/Mathf.Sqrt(squash),.4f/Mathf.Sqrt(squash));
            SetAlpha(r.coreMat,darkCoreColor,.95f*(1-Seg(k,.8f,1)));
            r.rim.position=pos; r.rim.localRotation=WALL_ROT; r.rim.localScale=Vector3.one*.7f;
            SetAlpha(r.rimMat,Hex(0x5a2380),.8f*(1-k));
            if(Chance(.95f,dt)) Smoke(fx,fx.root.InverseTransformPoint(pos),new Vector3(-Rnd(.3f,.9f),Rnd(-.1f,.25f),Rnd(-.15f,.15f)),Rnd(.5f,.9f),.22f,.5f,darkSmokeColor,.65f,-.15f,1.5f);
            if(k<1) continue;
            Sfx("darkPop");
            for(int n=0;n<24;n++) Smoke(fx,fx.root.InverseTransformPoint(pos),Random3().normalized*Rnd(.6f,1.6f),Rnd(.6f,1.1f),.2f,.7f,n%2==1?Hex(0x150a1e):Hex(0x34184a),.6f,-.2f,2.5f);
            if(r.orb) Destroy(r.orb.gameObject); if(r.rim) Destroy(r.rim.gameObject);
            Destroy(r.coreMat); Destroy(r.rimMat); returns.RemoveAt(i);
        }
    }
    LineFx MakeLine(Fx f, float y, bool onGround)
    {
        var L = new LineFx { ground = onGround, haloOp = .35f };
        L.g = new GameObject(onGround ? "LineBottom" : "LineTop").transform; L.g.SetParent(f.root, false); L.g.localPosition = new Vector3(0, y, 0);
        var vertical = WALL_ROT;                                                       // 墙面内（竖直），长度沿 Z
        var flat = Quaternion.LookRotation(Vector3.up, Vector3.right);                 // 水平（俯视可见），长度沿 Z
        L.vMat = Owned(f, ParticleMat(barTex, true)); L.v = AddMesh("V", L.g, quadMesh, L.vMat).transform; L.v.localRotation = vertical;
        L.hMat = Owned(f, ParticleMat(barTex, true)); L.h = AddMesh("H", L.g, quadMesh, L.hMat).transform; L.h.localRotation = flat;
        L.haloMat = Owned(f, ParticleMat(barTex, true)); L.halo = AddMesh("Halo", L.g, quadMesh, L.haloMat).transform;
        if (onGround) { L.halo.localRotation = flat; L.halo.localPosition = new Vector3(0, -.02f, 0); } else L.halo.localRotation = vertical;
        L.coreMat = Owned(f, ParticleMat(null, true));
        L.core = Prim(PrimitiveType.Cylinder, L.g, L.coreMat); L.core.localRotation = Quaternion.Euler(90, 0, 0);
        for (int i = 0; i < 2; i++)
        {
            L.endMat[i] = Owned(f, ParticleMat(softTex, true));
            L.ends[i] = AddMesh("End", L.g, quadMesh, L.endMat[i]).transform;
        }
        return L;
    }

    void SetLine(Fx f, LineFx L, float draw, float alpha, float pulse, float t)
    {
        float len = Mathf.Max(.001f, draw * f.W), k = Mathf.Min(2f, alpha * (1 + pulse));
        float hw = L.ground ? .9f : .6f;
        L.v.localScale = new Vector3(len, .22f, 1);
        L.h.localScale = new Vector3(len, .22f, 1);
        L.halo.localScale = new Vector3(len * 1.04f, hw, 1);
        L.core.localScale = new Vector3(.024f, len / 2, .024f);
        SetAlpha(L.vMat, goldColor, k); SetAlpha(L.hMat, goldColor, k); SetAlpha(L.haloMat, goldColor, L.haloOp * k); SetAlpha(L.coreMat, hotColor, k);
        for (int i = 0; i < 2; i++)
        {
            float s = i == 0 ? -1 : 1;
            L.ends[i].localPosition = new Vector3(0, 0, s * len / 2);
            L.ends[i].localScale = Vector3.one * (.25f + .15f * Mathf.Sin(t * 30 + s));
            L.ends[i].localRotation = WALL_ROT;
            SetAlpha(L.endMat[i], hotColor, Mathf.Min(2f, alpha * (draw < .999f ? 1 : .5f + pulse)));
        }
        L.g.gameObject.SetActive(alpha > .002f);
    }

    void Update()
    {
        if(fx == null) return;
        float dt = useUnscaledTime ? Time.unscaledDeltaTime : Time.deltaTime;
        if(!casting) { UpdatePreview(dt); return; }
        fx.wall.gameObject.SetActive(true); fx.foot.gameObject.SetActive(true);
        UpdateFx(dt); if(fx != null) UpdateReturns(dt); parts.Update(dt);
        if(fx == null) Destroy(gameObject);
    }
    void UpdateFx(float dt)
    {
        if (fx == null) return;
        var f = fx; var T = timing; f.t += dt; float t = f.t; var m = f.wallMat;
        m.SetFloat(ID_TimeS, t); m.SetFloat(ID_Intensity, curtainIntensity);
        m.SetColor(ID_ColA, goldColor); m.SetColor(ID_ColB, hotColor);

        // ---- 光线 ----
        float draw = EaseOut(Seg(t, 0, T.drawEnd)) * (1 - EaseInOut(Seg(t, T.retractEnd, T.fadeEnd)));
        float lAlpha = Mathf.Min(1, t / .06f) * (1 - Seg(t, T.retractEnd + .15f, T.fadeEnd));
        float lPulse = (t > T.growEnd ? Mathf.Exp(-(t - T.growEnd) * 6) : 0) + Mathf.Exp(-Mathf.Abs(t - f.tOHit) * 8) * .6f;
        SetLine(f, f.top, draw, lAlpha, lPulse, t); SetLine(f, f.bot, draw, lAlpha, lPulse, t);
        if (t < T.drawEnd)                    // 画线端点火星
            foreach (float y in new[] { f.yTop, f.yBot + .03f })
                for (int s = -1; s <= 1; s += 2)
                    if (Chance(.7f, dt)) Mote(f, new Vector3(0, y, s * draw * f.W / 2), new Vector3(Rnd(-.3f, .3f), Rnd(-.2f, .5f), s * Rnd(.2f, 1)), Rnd(.25f, .5f), .08f, .01f, hotColor, 1, 1.5f, 2);

        // ---- 光幕 ----
        float grow = EaseInOut(Seg(t, T.drawEnd, T.growEnd)), retract = EaseInOut(Seg(t, T.retractStart, T.retractEnd));
        float prog = grow * (1 - retract);
        m.SetFloat(ID_Top, prog); m.SetFloat(ID_Bot, prog); m.SetFloat(ID_Draw, Mathf.Max(draw, .0001f));
        m.SetFloat(ID_Seam, t >= T.growEnd && t < T.retractStart ? Mathf.Exp(-(t - T.growEnd) * 4) * 1.4f + .12f : (t >= T.retractStart ? .12f * (1 - retract) : 0));
        m.SetFloat(ID_Flash, (t >= T.growEnd ? Mathf.Exp(-(t - T.growEnd) * 7) * .9f : 0)
            + (t >= f.tOHit ? Mathf.Exp(-(t - f.tOHit) * 5) * (.6f + .4f * Mathf.Sin(t * 60)) : 0)
            + (t >= f.tBHit ? Mathf.Exp(-(t - f.tBHit) * 12) * .35f : 0));
        m.SetFloat(ID_Alpha, 1);
        SetAlpha(f.footMat, goldColor, lAlpha * (.25f + .35f * prog));
        float yT = f.yTop - prog * f.H / 2, yB = f.yBot + prog * f.H / 2, hz = f.W / 2;
        if (t > T.drawEnd && t < T.growEnd && Chance(.9f, dt))       // 前沿光点
            for (int i = 0; i < 2; i++)
            {
                Mote(f, new Vector3(Rnd(-.03f, .03f), yT, Rnd(-hz, hz)), new Vector3(Rnd(-.1f, .3f), -Rnd(.2f, .6f), 0), Rnd(.3f, .5f), .07f, .01f, hotColor, .9f, 0, 2);
                Mote(f, new Vector3(Rnd(-.03f, .03f), yB, Rnd(-hz, hz)), new Vector3(Rnd(-.1f, .3f), Rnd(.2f, .6f), 0), Rnd(.3f, .5f), .07f, .01f, hotColor, .9f, 0, 2);
            }
        if (t > T.retractStart && t < T.retractEnd)                   // 收回时前沿光点
            for (int n = Emit(ref f.accA, 60, dt); n > 0; n--)
            {
                Mote(f, new Vector3(0, yT, Rnd(-hz, hz)), new Vector3(Rnd(0, .3f), Rnd(.1f, .4f), 0), .4f, .06f, .01f, goldColor, .8f, 0, 2);
                Mote(f, new Vector3(0, yB, Rnd(-hz, hz)), new Vector3(Rnd(0, .3f), -Rnd(0, .2f), 0), .4f, .06f, .01f, goldColor, .8f, 0, 2);
            }
        if (prog > .99f && Chance(.25f, dt))                           // 稳定时零星光点飘出
            Mote(f, new Vector3(Rnd(0, .05f), Rnd(f.yBot + .1f, f.yTop - .1f), Rnd(-hz + .1f, hz - .1f)), new Vector3(Rnd(.05f, .2f), Rnd(-.1f, .1f), 0), Rnd(.6f, 1f), .05f, .02f, goldColor, .7f, 0, .5f);
        if (t > T.drawEnd + .02f && f.Once("grow")) Sfx("grow");
        if (t >= T.growEnd && f.Once("seam"))
        {
            Sfx("seam");
            for (int i = 0; i < 40; i++) Mote(f, new Vector3(0, f.ySeam, Rnd(-hz, hz)), new Vector3(Rnd(0, .6f), Rnd(-.5f, .5f), Rnd(-.3f, .3f)), Rnd(.3f, .6f), Rnd(.06f, .12f), .01f, hotColor, 1, 0, 3);
        }
        {
            float k = t >= T.growEnd ? t - T.growEnd : -1;
            SetAlpha(f.seamMat, hotColor, k >= 0 ? Mathf.Min(1, Mathf.Exp(-k * 5) * 1.2f) : 0);
            float kk = Mathf.Max(k, 0); f.seamFlash.localScale = new Vector3(f.W * (1 + kk * .5f), .4f + kk * 1.5f, 1);
            f.seamFlash.gameObject.SetActive(k >= 0 && k < 1.5f);
        }
        if (t >= T.retractStart && f.Once("close")) Sfx("close");

        // ---- 冲击环 ----
        for (int i = f.rings.Count - 1; i >= 0; i--)
        {
            var r = f.rings[i]; r.t += dt; float k = r.t / r.life;
            if (k >= 1) { if (r.tr) Destroy(r.tr.gameObject); if (r.m) Destroy(r.m); f.rings.RemoveAt(i); continue; }
            r.tr.localScale = Vector3.one * (.1f + EaseOut(k) * r.size); SetAlpha(r.m, r.col, r.alpha * (1 - k));
        }

        for (int i = 0; i < MAXH; i++) m.SetVector(ID_Hit[i], f.hits[i]);
        if (t > T.end) { Cleanup(f); fx = null; }
    }

    // ---------------- 受击 / 冲击环 ----------------
    // rootP：根节点本地坐标里的击中点（在墙面上）。换算成墙面本地 XY 写入 Shader。
    void AddHit(Fx f, Vector3 rootP, float strength)
    {
        var l = Quaternion.Inverse(WALL_ROT) * (rootP - new Vector3(0, f.ySeam, 0));
        f.hits[f.hitN++ % MAXH] = new Vector4(l.x, l.y, Mathf.Max(.0001f, f.t), strength);
    }
    void Shock(Fx f, Vector3 rootP, Color col, float size, float life, bool additive, float alpha)
    {
        var mat = ParticleMat(ringTex, additive);
        var tr = AddMesh("Shock", f.root, quadMesh, mat).transform; tr.localPosition = rootP; tr.localRotation = WALL_ROT; tr.localScale = Vector3.one * .1f;
        SetAlpha(mat, col, 0);
        f.rings.Add(new Ring { tr = tr, m = mat, col = col, life = life, size = size, alpha = alpha });
    }

    // ---------------- 粒子 ----------------
    void Mote(Fx f, Vector3 localPos, Vector3 localVel, float life, float s0, float s1, Color col, float alpha, float grav, float drag)
        => parts.Spawn(f.root.TransformPoint(localPos), f.root.TransformVector(localVel), life, s0, s1, col, alpha, grav, drag, true, Rnd(0, 360), Rnd(-115, 115));
    void Smoke(Fx f, Vector3 localPos, Vector3 localVel, float life, float s0, float s1, Color col, float alpha, float grav, float drag)
        => parts.Spawn(f.root.TransformPoint(localPos), f.root.TransformVector(localVel), life, s0, s1, col, alpha, grav, drag, false, Rnd(0, 360), Rnd(-115, 115));
    void SparkBurst(Fx f, Vector3 p, int n, Vector3 dir, float spread, float sp, Color col)
    {
        for (int i = 0; i < n; i++)
        {
            var v = dir * (sp * Rnd(.4f, 1)) + Random3() * (spread * sp);
            Mote(f, p, v, Rnd(.18f, .45f), Rnd(.05f, .09f), .01f, col, 1, 6, 2.5f);
        }
    }
    // 网页版按"每帧概率"生成粒子（60 fps 基准）；这里换算成与帧率无关的概率 / 速率
    bool Chance(float perFrame60, float dt) => Rnd(0, 1) < perFrame60 * dt * 60;
    static int Emit(ref float acc, float perSecond, float dt) { acc += perSecond * dt; int n = (int)acc; acc -= n; return n; }
    Vector3 Random3() => new Vector3(Rnd(-1, 1), Rnd(-1, 1), Rnd(-1, 1));

    // ---------------- 工具 ----------------
    static Material Owned(Fx f, Material m) { f.owned.Add(m); return m; }
    static void SetAlpha(Material m, Color c, float a) { c.a = a; m.SetColor(ID_BaseColor, c); }

    GameObject AddMesh(string name, Transform parent, Mesh mesh, Material mat)
    {
        var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
        go.transform.SetParent(parent, false);
        go.GetComponent<MeshFilter>().sharedMesh = mesh;
        var mr = go.GetComponent<MeshRenderer>(); mr.sharedMaterial = mat; mr.shadowCastingMode = ShadowCastingMode.Off; mr.receiveShadows = false;
        return go;
    }
    static Transform Prim(PrimitiveType type, Transform parent, Material mat)
    {
        var go = GameObject.CreatePrimitive(type);
        var col = go.GetComponent<Collider>(); if (col) Destroy(col);
        go.transform.SetParent(parent, false);
        var mr = go.GetComponent<MeshRenderer>(); mr.sharedMaterial = mat; mr.shadowCastingMode = ShadowCastingMode.Off;
        return go.transform;
    }

    void Cleanup(Fx f)
    {
        foreach (var r in f.rings) { if (r.m) Destroy(r.m); }
        foreach (var o in f.owned) if (o) Destroy(o);
        if (f.root) Destroy(f.root.gameObject);
    }

    // 光幕网格：宽 w × 高 h 的细分平面（本地 XY，中心在原点），细分供涟漪起伏用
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
        var m = new Mesh { name = "QingCurtain" };
        m.vertices = verts; m.triangles = tris;
        m.bounds = new Bounds(Vector3.zero, new Vector3(w + .5f, h + .5f, 1f));   // 顶点在 Shader 里沿 Z 起伏，包围盒留足
        return m;
    }

    Material ParticleMat(Texture tex, bool additive)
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
        m.renderQueue = (int)RenderQueue.Transparent + 20;
        return m;
    }

    // ---------------- 贴图（与网页版 canvas 贴图相同的渐变） ----------------
    static Texture2D NewTex(int w, int h, string name) => new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, name = name };
    // 柔光点：中心 1 → 0.35 处 0.45 → 边缘 0
    static Texture2D MakeSoftTex()
    {
        const int w = 128; var tex = NewTex(w, w, "QingSoftDot"); var px = new Color[w * w];
        for (int y = 0; y < w; y++) for (int x = 0; x < w; x++)
        {
            float d = Vector2.Distance(new Vector2(x + .5f, y + .5f), new Vector2(w / 2f, w / 2f)) / (w / 2f);
            float a = d < .35f ? Mathf.Lerp(1, .45f, d / .35f) : Mathf.Lerp(.45f, 0, (d - .35f) / .65f);
            px[y * w + x] = new Color(1, 1, 1, Mathf.Clamp01(a));
        }
        tex.SetPixels(px); tex.Apply(); return tex;
    }
    // 烟团：14 个随机柔光团叠加
    static Texture2D MakeSmokeTex()
    {
        const int w = 128; var tex = NewTex(w, w, "QingSmoke"); var px = new Color[w * w]; var r = new System.Random(7);
        System.Func<float, float, float> R = (a, b) => a + (float)r.NextDouble() * (b - a);
        var blobs = new Vector3[14];
        for (int i = 0; i < blobs.Length; i++) blobs[i] = new Vector3(w / 2f + R(-22, 22), w / 2f + R(-22, 22), R(18, 40));
        for (int y = 0; y < w; y++) for (int x = 0; x < w; x++)
        {
            float a = 0;
            foreach (var b in blobs)
            {
                float d = Vector2.Distance(new Vector2(x + .5f, y + .5f), new Vector2(b.x, b.y)) / b.z;
                if (d < 1) { float s = .35f * (1 - d); a = a + s * (1 - a); }   // source-over 叠加
            }
            px[y * w + x] = new Color(1, 1, 1, a);
        }
        tex.SetPixels(px); tex.Apply(); return tex;
    }
    // 圆环：半径 0.56 以内透明，0.56→1 之间 0 → 0.9 → 0
    static Texture2D MakeRingTex()
    {
        const int w = 256; var tex = NewTex(w, w, "QingRing"); var px = new Color[w * w];
        for (int y = 0; y < w; y++) for (int x = 0; x < w; x++)
        {
            float d = Vector2.Distance(new Vector2(x + .5f, y + .5f), new Vector2(w / 2f, w / 2f)) / (w / 2f);
            float k = (d - .56f) / .44f, a = k <= 0 || k >= 1 ? 0 : k < .7f ? .9f * k / .7f : .9f * (1 - (k - .7f) / .3f);
            px[y * w + x] = new Color(1, 1, 1, a);
        }
        tex.SetPixels(px); tex.Apply(); return tex;
    }
    // 光带横截面（沿 V 方向）：中心亮、两侧柔和
    static Texture2D MakeBarTex()
    {
        const int w = 8, h = 128; var tex = NewTex(w, h, "QingBar"); var px = new Color[w * h];
        float[] st = { 0, .38f, .5f, .62f, 1 }, av = { 0, .25f, 1, .25f, 0 };
        for (int y = 0; y < h; y++)
        {
            float v = (y + .5f) / h, a = 0;
            for (int i = 0; i < 4; i++) if (v >= st[i] && v <= st[i + 1]) a = Mathf.Lerp(av[i], av[i + 1], (v - st[i]) / (st[i + 1] - st[i]));
            for (int x = 0; x < w; x++) px[y * w + x] = new Color(1, 1, 1, a);
        }
        tex.SetPixels(px); tex.Apply(); return tex;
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
    static Color Hex(int rgb) => new Color32((byte)(rgb >> 16), (byte)(rgb >> 8 & 255), (byte)(rgb & 255), 255);
    static float Seg(float t, float a, float b) => Mathf.Clamp01((t - a) / (b - a));
    static float EaseOut(float t) => 1 - Mathf.Pow(1 - t, 3);
    static float EaseInOut(float t) => t < .5f ? 4 * t * t * t : 1 - Mathf.Pow(-2 * t + 2, 3) / 2;
    float Rnd(float a, float b) => a + (float)rng.NextDouble() * (b - a);

    void Sfx(string name)
    { LastAudioClip = synthesis.Get(name); if(sfxOne) sfxOne.PlayOneShot(LastAudioClip,volume); }
    class Billboards
    {
        class P { public Transform tr; public Renderer r; public Vector3 vel; public float life, t, s0, s1, alpha, grav, drag, rot, spin; public Color col; }
        readonly List<P> list = new List<P>();
        readonly Material addMat, alphaMat; readonly Mesh quad; readonly MaterialPropertyBlock mpb = new MaterialPropertyBlock();
        public float scale = 1;
        public Billboards(Shader unlit, Texture moteTex, Texture smokeTex, Mesh q)
        {
            quad = q;
            addMat = Make(unlit, moteTex, true); alphaMat = Make(unlit, smokeTex, false);
        }
        static Material Make(Shader unlit, Texture tex, bool additive)
        {
            var m = new Material(unlit); m.SetTexture("_BaseMap", tex); m.SetColor(ID_BaseColor, Color.white);
            m.SetFloat("_Surface", 1); m.SetFloat("_Blend", additive ? 2 : 0);
            m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha); m.SetFloat("_DstBlend", (float)(additive ? BlendMode.One : BlendMode.OneMinusSrcAlpha));
            m.SetFloat("_ZWrite", 0); m.SetFloat("_Cull", (float)CullMode.Off); m.SetOverrideTag("RenderType", "Transparent");
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); if (additive) m.EnableKeyword("_BLENDMODE_ADD");
            m.renderQueue = (int)RenderQueue.Transparent + 25; return m;
        }
        public void Spawn(Vector3 pos, Vector3 vel, float life, float s0, float s1, Color col, float alpha, float grav, float drag, bool additive, float rot, float spin)
        {
            var go = new GameObject(additive ? "Mote" : "Smoke", typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.position = pos; go.transform.localScale = Vector3.zero;
            go.GetComponent<MeshFilter>().sharedMesh = quad;
            var mr = go.GetComponent<MeshRenderer>(); mr.sharedMaterial = additive ? addMat : alphaMat; mr.shadowCastingMode = ShadowCastingMode.Off; mr.receiveShadows = false;
            list.Add(new P { tr = go.transform, r = mr, vel = vel, life = life, s0 = s0 * scale, s1 = s1 * scale, alpha = alpha, grav = grav * scale, drag = drag, col = col, rot = rot, spin = spin });
        }
        public void Update(float dt)
        {
            for (int i = list.Count - 1; i >= 0; i--)
            {
                var p = list[i]; p.t += dt; float k = p.t / p.life;
                if (k >= 1 || !p.tr) { if (p.tr) Object.Destroy(p.tr.gameObject); list.RemoveAt(i); continue; }
                p.vel *= Mathf.Exp(-p.drag * dt); p.vel.y -= p.grav * dt; p.tr.position += p.vel * dt;
                p.tr.localScale = Vector3.one * (p.s0 + (p.s1 - p.s0) * EaseOut(k));
                p.rot += p.spin * dt;
                p.tr.rotation = Quaternion.Euler(0, 45, p.rot);
                var c = p.col; c.a = p.alpha * Mathf.Min(1, k * 8) * (1 - k);
                mpb.SetColor(ID_BaseColor, c); p.r.SetPropertyBlock(mpb);
            }
        }
        public void Dispose()
        {
            foreach (var p in list) if (p.tr) Object.Destroy(p.tr.gameObject);
            list.Clear(); Object.Destroy(addMat); Object.Destroy(alphaMat);
        }
    }
}

}
