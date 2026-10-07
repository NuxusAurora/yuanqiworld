using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace YuanQi3D.Battle
{
// Adapted from the supplied Duang demo; combat playback alone triggers shield impacts.
public sealed class DuangShield : MonoBehaviour, ISkillVfx
{
    public const float Lifetime = 5.8f;
    public float effectScale = .75f;
    readonly Color mainColor = new Color32(0x35, 0xb8, 0xff, 255), hotColor = new Color32(0xdf, 0xf6, 0xff, 255), boltColor = new Color32(0xd9, 0xc8, 0xff, 255);
    const float volume = .65f, spatialBlend = 0f;
    Shader holoShader, unlitShader, litShader;
    readonly DuangSfx synthesis = new DuangSfx();
    public bool IsCasting => casting && fx != null;
    public float Elapsed => fx?.t ?? 0;
    public int BulletImpactCount { get; private set; }
    public int ElectricImpactCount { get; private set; }
    public Vector3 LastContact { get; private set; }
    public Transform WorldRoot => fx?.root;
    public Transform Panel => fx?.shield;
    public Material ShieldMaterial => fx?.shMat;
    public AudioClip LastAudioClip { get; private set; }
    public bool HumPlaying => sfxHum != null && sfxHum.isPlaying;
    bool useUnscaledTime, casting;
    public static DuangShield Spawn(Transform owner, bool unscaledTime = false)
    {
        var go = new GameObject("Duang shield skill VFX"); go.transform.SetParent(owner, false);
        var effect = go.AddComponent<DuangShield>(); effect.useUnscaledTime = unscaledTime; return effect;
    }
    static Material Template(string name) => Resources.Load<Material>("YuanQi/Battle/VFX/Duang/" + name)
        ?? throw new System.InvalidOperationException("Missing Duang material: " + name);

    const int N = 9, MAXH = 12;
    const float HALF = 1.3f, TILE = 2 * HALF / N, SH_Y = 1.45f;
    const float T_OPEN = 1.0f, T_FOLD = 4.7f;

    static readonly int ID_TimeS = Shader.PropertyToID("_TimeS"), ID_Layer = Shader.PropertyToID("_Layer"), ID_Fold = Shader.PropertyToID("_Fold"),
        ID_Tile = Shader.PropertyToID("_Tile"), ID_Half = Shader.PropertyToID("_Half"), ID_Alpha = Shader.PropertyToID("_Alpha"),
        ID_Bolt = Shader.PropertyToID("_Bolt"), ID_Hits = Shader.PropertyToID("_Hits"), ID_ColA = Shader.PropertyToID("_ColA"),
        ID_ColB = Shader.PropertyToID("_ColB"), ID_ColBolt = Shader.PropertyToID("_ColBolt"), ID_BaseColor = Shader.PropertyToID("_BaseColor");

    class Bullet
    {
        public Transform tr, body; public Vector3 pos, vel, spin; public int state; public float t;
    }
    class Fx
    {
        public Transform root, shield; public Material shMat, backMat, brMat, baseMat;
        public Transform[] corners = new Transform[4]; public int[] cornerSign = new int[8];
        public Ribbon arcCore, arcGlow;
        public List<Bullet> bullets = new List<Bullet>();
        public Vector4[] hits = new Vector4[MAXH]; public int hitN;
        public Vector2 boltTarget; public List<List<Vector3>> surfPaths;
        public float t, moteAcc, surfRegen = -1, wobT = -1, wobA, boltTime = -10, foldAt = T_FOLD;
        public int ring = -1; public HashSet<string> flags = new HashSet<string>();
        public List<Object> owned = new List<Object>();
        public bool Once(string k) => flags.Add(k);
    }

    Fx fx; Billboards parts; AudioSource sfxOne, sfxHum; float humTarget, humFade = 4;
    Mesh tileMesh, quadMesh, flatQuad, crossQuad; Texture2D softTex, gridTex; Material brassMat;
    readonly System.Random rng = new System.Random();

    // ================================================================
    void Awake()
    {
        holoShader = Template("Holo").shader;
        unlitShader = Template("Particles").shader;
        litShader = Template("Opaque").shader;
        softTex = MakeSoftTex(); gridTex = MakeGridTex();
        tileMesh = BuildTileMesh();
        quadMesh = Quad(new Vector3(-.5f, -.5f, 0), Vector3.right, Vector3.up);
        flatQuad = Quad(new Vector3(-.5f, 0, -.5f), Vector3.right, Vector3.forward);
        crossQuad = CrossQuad(); parts = new Billboards(unlitShader, softTex, crossQuad);
        brassMat = new Material(litShader); brassMat.SetColor(ID_BaseColor, Hex(0xc9a25e)); brassMat.SetFloat("_Metallic", .85f); brassMat.SetFloat("_Smoothness", .7f);
        sfxOne = gameObject.AddComponent<AudioSource>(); sfxOne.playOnAwake = false; sfxOne.spatialBlend = spatialBlend;
        sfxHum = gameObject.AddComponent<AudioSource>(); sfxHum.playOnAwake = false; sfxHum.loop = true; sfxHum.spatialBlend = spatialBlend;
    }
    void OnDestroy()
    {
        if (fx != null) Cleanup(fx);
        if(sfxOne) sfxOne.Stop(); if(sfxHum) sfxHum.Stop(); synthesis.Dispose(); parts?.Dispose();
        foreach (var o in new Object[] { tileMesh, quadMesh, flatQuad, crossQuad, softTex, gridTex, brassMat }) if (o) Destroy(o);
    }
    // Each defender owns one world panel. Attack playback may extend its open time.
    public void BeginPreview(Vector3 ground, Vector3 incomingDirection)
    {
        if (fx != null) return;
        CreatePanel(ground, incomingDirection);
        UpdatePreview(0);
    }
    public void BeginCast(Vector3 ground, Vector3 incomingDirection)
    {
        if (IsCasting) return;
        if (fx == null) CreatePanel(ground, incomingDirection);
        SetWorldAnchor(fx.root, ground, incomingDirection);
        casting = true; fx.t = 0;
        UpdateFx(0);
    }
    void SetWorldAnchor(Transform root, Vector3 ground, Vector3 incomingDirection)
    {
        incomingDirection.y = 0;
        if (incomingDirection.sqrMagnitude < .001f) incomingDirection = -transform.parent.forward;
        Vector3 normal = -incomingDirection.normalized;
        root.SetPositionAndRotation(ground + normal * .6f, Quaternion.LookRotation(Vector3.Cross(normal, Vector3.up), Vector3.up));
    }
    void CreatePanel(Vector3 ground, Vector3 incomingDirection)
    {
        parts.scale = effectScale;
        var f = new Fx();
        f.root = new GameObject("DuangShield_FX").transform;
        SetWorldAnchor(f.root, ground, incomingDirection);
        f.root.localScale = Vector3.one * effectScale;

        // 盾面：立在根节点 x=0 平面，本地 +Z（法线）朝向攻击者 +X
        f.shield = new GameObject("DuangPanel").transform; f.shield.SetParent(f.root, false);
        f.shield.localPosition = new Vector3(0, SH_Y, 0); f.shield.localRotation = Quaternion.LookRotation(Vector3.right, Vector3.up);
        f.shMat = new Material(holoShader); f.owned.Add(f.shMat);
        f.shMat.SetColor(ID_ColA, mainColor); f.shMat.SetColor(ID_ColB, hotColor); f.shMat.SetColor(ID_ColBolt, boltColor);
        f.shMat.SetFloat(ID_Tile, TILE); f.shMat.SetFloat(ID_Half, HALF); f.shMat.SetVector(ID_Bolt, new Vector4(0, 0, -1, 0));
        for (int i = 0; i < MAXH; i++) f.hits[i] = new Vector4(0, 0, -1, 0);
        f.shMat.SetVectorArray(ID_Hits, f.hits);
        AddMesh("Tiles", f.shield, tileMesh, f.shMat);

        // 背板网格（第二层）
        f.backMat = ParticleMat(gridTex, true); f.owned.Add(f.backMat);
        var back = AddMesh("BackGrid", f.shield, quadMesh, f.backMat); back.transform.localPosition = new Vector3(0, 0, -.07f); back.transform.localScale = new Vector3(HALF * 2, HALF * 2, 1);
        // 前层四角框（第三层）：每角一个 L
        f.brMat = ParticleMat(null, true); f.owned.Add(f.brMat);
        int[,] sgn = { { -1, -1 }, { 1, -1 }, { -1, 1 }, { 1, 1 } };
        for (int c = 0; c < 4; c++)
        {
            float sx = sgn[c, 0], sy = sgn[c, 1]; const float L = .42f, Wd = .045f;
            var corner = new GameObject("Bracket").transform; corner.SetParent(f.shield, false);
            var h = AddMesh("H", corner, quadMesh, f.brMat); h.transform.localPosition = new Vector3(-sx * L / 2, -sy * Wd / 2, .09f); h.transform.localScale = new Vector3(L, Wd, 1);
            var v = AddMesh("V", corner, quadMesh, f.brMat); v.transform.localPosition = new Vector3(-sx * Wd / 2, -sy * L / 2, .09f); v.transform.localScale = new Vector3(Wd, L, 1);
            f.corners[c] = corner; f.cornerSign[c * 2] = (int)sx; f.cornerSign[c * 2 + 1] = (int)sy;
        }
        // 落地光带
        f.baseMat = ParticleMat(softTex, true); f.owned.Add(f.baseMat);
        var bg = AddMesh("BaseGlow", f.root, flatQuad, f.baseMat); bg.transform.localPosition = new Vector3(0, .02f, 0); bg.transform.localScale = new Vector3(.7f, 1, HALF * 2.4f);

        f.arcCore = new Ribbon("DuangArcCore", f.root, ParticleMat(null, true), Hex(0xf2ecff));
        f.arcGlow = new Ribbon("DuangArcGlow", f.root, ParticleMat(null, true), Hex(0x8f7dff));

        fx = f;
    }

    // ================================================================
    public void HoldOpenUntil(float elapsed) { if (fx != null) fx.foldAt = Mathf.Max(fx.foldAt, elapsed + .4f); }
    public Vector3 ContactPoint(Vector3 worldAim)
    {
        var p = fx.shield.InverseTransformPoint(worldAim);
        p.x = Mathf.Clamp(p.x, -HALF + .08f, HALF - .08f);
        p.y = Mathf.Clamp(p.y, -HALF + .08f, HALF - .08f);
        return fx.shield.TransformPoint(new Vector3(p.x, p.y, .03f));
    }
    public void Hit(Vector3 worldContact, bool electric)
    {
        if (!IsCasting) return;
        var f = fx; LastContact = worldContact;
        var local = f.shield.InverseTransformPoint(worldContact);
        var p2 = new Vector2(Mathf.Clamp(local.x,-HALF,HALF),Mathf.Clamp(local.y,-HALF,HALF));
        AddHit(f,p2,electric ? 1.6f : 1f);
        var point=ShToRoot(p2.x,p2.y,.04f);
        if(electric)
        {
            ElectricImpactCount++; f.boltTarget=p2; f.boltTime=f.t; f.surfRegen=-1; f.surfPaths=null;
            f.shMat.SetVector(ID_Bolt,new Vector4(p2.x,p2.y,Mathf.Max(.0001f,f.t),0));
            Play("thunder"); Play("zap");
        }
        else
        {
            BulletImpactCount++; Play("ping"+rng.Next(4));
            var tr=new GameObject("DuangFlattenedBullet").transform; tr.SetParent(f.root,false);
            tr.localPosition=point; tr.localRotation=Quaternion.LookRotation(-Vector3.right,Vector3.up);
            var body=Prim(PrimitiveType.Capsule,tr,brassMat); body.localRotation=Quaternion.Euler(90,0,0); body.localScale=new Vector3(.056f,.063f,.056f);
            f.bullets.Add(new Bullet { tr=tr,body=body,pos=point,state=1 });
        }
        for(int i=0;i<(electric ? 40 : 16);i++)
            Mote(f,point,new Vector3(Rnd(.5f,2.5f),Rnd(-1.2f,2),Rnd(-2,2)),Rnd(.25f,.55f),Rnd(.03f,.07f),.015f,electric ? 0xcbb8ff : 0xffd38a,1,7,1.5f);
        Mote(f,point,Vector3.zero,.18f,.35f,.6f,electric ? 0xe9e0ff : 0xdff6ff,.9f,0,0);
        Puff(f,point+Vector3.right*.05f,new Vector3(.3f,.15f,0),.65f,.06f,.3f,0xb5ada2,.3f,-.05f,2);
    }
    void Update()
    {
        parts.scale=effectScale;
        float dt = useUnscaledTime ? Time.unscaledDeltaTime : Time.deltaTime;
        UpdateHum();
        if (casting) UpdateFx(dt); else UpdatePreview(dt);
        parts.Update(dt);
    }
    public void ApplyPose() { }

    void UpdatePreview(float dt)
    {
        if (fx == null) return;
        fx.t += dt;
        fx.shMat.SetFloat(ID_TimeS, fx.t);
        fx.shMat.SetFloat(ID_Layer, 1f); fx.shMat.SetFloat(ID_Fold, 0f); fx.shMat.SetFloat(ID_Alpha, .85f);
        SetAlpha(fx.backMat, mainColor, 0); SetAlpha(fx.brMat, hotColor, 0); SetAlpha(fx.baseMat, mainColor, 0);
    }

    void UpdateFx(float dt)
    {
        if (fx == null) return;
        var f = fx; f.t += dt; float t = f.t; var m = f.shMat;
        float foldAt = f.foldAt;
        m.SetFloat(ID_TimeS, t);

        // ---- 逐层展开 / 收起 ----
        float layer = 1f + Seg(t, 0, T_OPEN) * 4.4f; m.SetFloat(ID_Layer, layer);
        m.SetFloat(ID_Fold, Seg(t, foldAt, foldAt + .7f) * 5.2f);
        int ring = Mathf.Min(4, Mathf.FloorToInt(layer));
        while (ring > f.ring)
        {
            int r = ++f.ring; Play("click" + r);
            float s = (r + .5f) * TILE;     // 每层翻开时，外缘迸出一圈碎光
            for (int i = 0; i < 6 + r * 6; i++)
            {
                float a = Rnd(-1, 1); int side = rng.Next(4);
                Vector2 p2 = side == 0 ? new Vector2(a * s, s) : side == 1 ? new Vector2(a * s, -s) : side == 2 ? new Vector2(s, a * s) : new Vector2(-s, a * s);
                var radial = ShToRoot(p2.x, p2.y, 0) - new Vector3(0, SH_Y, 0);
                Mote(f, ShToRoot(p2.x, p2.y, .02f), new Vector3(Rnd(.05f, .3f), Rnd(-.1f, .2f), 0) + radial * .25f, Rnd(.25f, .5f), .06f, .02f, 0xbfeaff, .8f, 0, 2);
            }
        }
        if (t > foldAt && f.Once("fold")) { HumStop(); Play("fold"); }
        SetAlpha(f.backMat, mainColor, Seg(t, .7f, .95f) * (1 - Seg(t, foldAt + .2f, foldAt + .6f)) * .16f);
        f.shield.Find("BackGrid").localScale = new Vector3(HALF * 2, HALF * 2, 1) * (.9f + .1f * EaseOut(Seg(t, .7f, .95f)));
        SetAlpha(f.brMat, hotColor, Seg(t, .9f, 1f) * (1 - Seg(t, foldAt, foldAt + .25f)) * .95f);
        float bs = t < foldAt ? .55f + .45f * BackOut(Seg(t, .9f, 1.12f)) : 1 - .4f * Seg(t, foldAt, foldAt + .25f);
        for (int c = 0; c < 4; c++) f.corners[c].localPosition = new Vector3(f.cornerSign[c * 2], f.cornerSign[c * 2 + 1], 0) * (HALF + .06f) * bs;
        if (t > .9f && f.Once("lock")) { Play("lock"); f.wobT = t; f.wobA = .06f; }
        if (t > 1f && f.Once("hum")) HumStart();
        SetAlpha(f.baseMat, mainColor, Seg(t, 0, .4f) * .45f * (1 - Seg(t, foldAt + .2f, foldAt + .7f)));
        float alpha = (.75f + .25f * Seg(t, 0, .2f)) * (1 - Seg(t, foldAt + .55f, foldAt + .8f));
        if (t > T_OPEN && t < foldAt)        // 待机光点
        {
            f.moteAcc += dt * 9;
            while (f.moteAcc > 1) { f.moteAcc--; Mote(f, ShToRoot(Rnd(-HALF, HALF), Rnd(-HALF, HALF), Rnd(-.05f, .05f)), new Vector3(0, Rnd(.15f, .4f), 0), Rnd(.7f, 1.2f), .04f, .015f, 0x9fdcff, .8f, 0, .5f); }
        }

        foreach (var b in f.bullets) UpdateBullet(f, b, dt);
        float bk = t - f.boltTime;
        if (bk > 0 && bk < 1f)                 // 盾面电流爬行 + 盾底导地
        {
            if (f.surfPaths == null || bk - f.surfRegen > .05f)
            {
                f.surfRegen = bk; var paths = new List<List<Vector3>>(); int cnt = Mathf.RoundToInt(9 * (1 - bk));
                for (int i = 0; i < cnt; i++)
                {
                    float x = f.boltTarget.x, y = f.boltTarget.y; var pts = new List<Vector3> { ShToRoot(x, y, .04f) };
                    for (int s = 0; s < 7; s++)
                    {
                        if (Rnd(0, 1) < .5f) x += TILE * (Rnd(0, 1) < .5f ? -1 : 1); else y += TILE * (Rnd(0, 1) < .5f ? -1 : 1);
                        x = Mathf.Clamp(x, -HALF, HALF); y = Mathf.Clamp(y, -HALF, HALF);
                        pts.Add(ShToRoot(x + Rnd(-.03f, .03f), y + Rnd(-.03f, .03f), .04f));
                    }
                    var full = new List<Vector3> { pts[0] };
                    for (int k = 1; k < pts.Count; k++) { var j = Jagged(pts[k - 1], pts[k], 2, .12f); j.RemoveAt(0); full.AddRange(j); }
                    paths.Add(full);
                }
                if (bk > .1f && bk < .8f)
                    for (int i = 0; i < 2; i++)
                    {
                        float x = Rnd(-HALF, HALF);
                        paths.Add(Jagged(ShToRoot(x, -HALF, .03f), ShToRoot(x + Rnd(-.3f, .3f), -SH_Y, 0) + new Vector3(Rnd(.1f, .6f), 0, 0), 3, .25f));
                    }
                f.surfPaths = paths;
            }
            float so = (1 - Seg(bk, .6f, 1f)) * (Rnd(0, 1) < .25f ? .3f : 1);
            f.arcCore.Set(f.surfPaths, .018f, so); f.arcGlow.Set(f.surfPaths, .07f, .4f * so);
            if (Rnd(0, 1) < .5f) Mote(f, ShToRoot(Rnd(-HALF, HALF), Rnd(-HALF, HALF), .05f), new Vector3(Rnd(0, .6f), Rnd(-.3f, .6f), Rnd(-.4f, .4f)), Rnd(.15f, .3f), .04f, .01f, 0xe6dcff, 1, 3, 1);
            alpha *= 1 + .8f * Mathf.Exp(-bk * 4);
        }
        else { f.arcCore.Hide(); f.arcGlow.Hide(); }

        // 盾身：雷击后退 + duang 弹簧颤动
        float recoil = bk > 0 ? Mathf.Exp(-bk * 6) * .08f : 0;
        f.shield.localPosition = new Vector3(-recoil, SH_Y, 0);
        if (f.wobT >= 0) { float wt = t - f.wobT, w = f.wobA * Mathf.Exp(-wt * 6) * Mathf.Sin(wt * 75); f.shield.localScale = new Vector3(1 + w, 1 - w * .6f, 1); }
        m.SetFloat(ID_Alpha, alpha);
        m.SetVectorArray(ID_Hits, f.hits);
        if (t > foldAt + 1.1f) Destroy(gameObject);
    }

    // ---------------- 子弹 ----------------
    void UpdateBullet(Fx f, Bullet b, float dt)
    {
        if (!b.tr) return;
        b.t += dt;
        if (b.state == 1)                // 拍扁贴在盾面上
        {
            float k = Seg(b.t, 0, .05f);
            b.tr.localScale = new Vector3(1 + .9f * k, 1 + .9f * k, 1 - .65f * k);
            if (b.t > .12f) { b.state = 2; b.t = 0; b.vel = new Vector3(Rnd(.4f, 1f), Rnd(.2f, .8f), Rnd(-.4f, .4f)); b.spin = new Vector3(Rnd(-800, 800), Rnd(-800, 800), Rnd(-800, 800)); }
        }
        else                                  // 弹头掉落、弹跳、缩小消失
        {
            b.vel.y -= 9.8f * dt; b.pos += b.vel * dt;
            if (b.pos.y < .04f) { b.pos.y = .04f; if (b.vel.y < -1) Play("drop"); b.vel.y *= -.3f; b.vel.x *= .5f; b.vel.z *= .5f; b.spin *= .5f; }
            b.tr.localRotation *= Quaternion.Euler(b.spin * dt);
            float sh = 1 - Seg(b.t, 1.2f, 1.6f); b.tr.localScale = new Vector3(1.9f, 1.9f, .35f) * sh;
        }
        b.tr.localPosition = b.pos;
    }
    void AddHit(Fx f, Vector2 p2, float strength)
    {
        f.hits[f.hitN++ % MAXH] = new Vector4(p2.x, p2.y, Mathf.Max(.0001f, f.t), strength);
        f.wobT = f.t; f.wobA = .035f * strength;
    }

    // ---------------- 工具 ----------------
    // 盾面本地 (x, y, z) → 根节点本地坐标（与盾的缩放/颤动无关的基准位置）
    Vector3 ShToRoot(float x, float y, float z) => new Vector3(0, SH_Y, 0) + Quaternion.LookRotation(Vector3.right, Vector3.up) * new Vector3(x, y, z);

    List<Vector3> Jagged(Vector3 a, Vector3 b, int depth, float rough)
    {
        var pts = new List<Vector3> { a, b };
        for (int d = 0; d < depth; d++)
        {
            var np = new List<Vector3> { pts[0] };
            for (int i = 1; i < pts.Count; i++)
            {
                var p = pts[i - 1]; var q = pts[i]; float L = Vector3.Distance(p, q);
                np.Add((p + q) * .5f + Random3() * (L * rough)); np.Add(q);
            }
            pts = np; rough *= .62f;
        }
        return pts;
    }
    Vector3 Random3() => new Vector3(Rnd(-1, 1), Rnd(-1, 1), Rnd(-1, 1));

    void Mote(Fx f, Vector3 localPos, Vector3 localVel, float life, float s0, float s1, int hex, float alpha, float grav, float drag)
        => parts.Spawn(f.root.TransformPoint(localPos), f.root.TransformVector(localVel), life, s0, s1, Hex(hex), alpha, grav, drag, true);
    void Puff(Fx f, Vector3 localPos, Vector3 localVel, float life, float s0, float s1, int hex, float alpha, float grav, float drag)
        => parts.Spawn(f.root.TransformPoint(localPos), f.root.TransformVector(localVel), life, s0, s1, Hex(hex), alpha, grav, drag, false);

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
        HumStop();
        foreach (var rb in new[] { f.arcCore, f.arcGlow }) rb?.Dispose();
        foreach (var o in f.owned) if (o) Destroy(o);
        if (f.root) Destroy(f.root.gameObject);
    }

    // 9×9 方格网格：uv0 = 方格内角点 (-1..1)，uv1 = (方格中心 x, y, 层号)
    static Mesh BuildTileMesh()
    {
        var pos = new List<Vector3>(); var q = new List<Vector2>(); var c3 = new List<Vector3>(); var idx = new List<int>();
        Vector2[] corners = { new Vector2(-1, -1), new Vector2(1, -1), new Vector2(-1, 1), new Vector2(1, 1) };
        for (int j = 0; j < N; j++) for (int i = 0; i < N; i++)
        {
            float cx = -HALF + TILE * (i + .5f), cy = -HALF + TILE * (j + .5f); int ring = Mathf.Max(Mathf.Abs(i - 4), Mathf.Abs(j - 4));
            int v = pos.Count;
            foreach (var k in corners) { pos.Add(new Vector3(cx + k.x * TILE * .47f, cy + k.y * TILE * .47f, 0)); q.Add(k); c3.Add(new Vector3(cx, cy, ring)); }
            idx.Add(v); idx.Add(v + 2); idx.Add(v + 1); idx.Add(v + 1); idx.Add(v + 2); idx.Add(v + 3);
        }
        var m = new Mesh { name = "DuangTiles" };
        m.SetVertices(pos); m.SetUVs(0, q); m.SetUVs(1, c3); m.SetTriangles(idx, 0);
        m.bounds = new Bounds(Vector3.zero, Vector3.one * HALF * 4);   // 顶点在 Shader 里翻转/起伏，包围盒留足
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
    static Texture2D MakeSoftTex()
    {
        const int w = 128; var tex = new Texture2D(w, w, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, name = "DuangSoftDot" };
        var px = new Color[w * w];
        for (int y = 0; y < w; y++) for (int x = 0; x < w; x++)
        {
            float d = Vector2.Distance(new Vector2(x + .5f, y + .5f), new Vector2(w / 2f, w / 2f)) / (w / 2f);
            px[y * w + x] = new Color(1, 1, 1, Mathf.Clamp01(1 - d));
        }
        tex.SetPixels(px); tex.Apply(); return tex;
    }
    // 背板：36×36 细网格，每 4 格一个亮点
    static Texture2D MakeGridTex()
    {
        const int w = 512; var tex = new Texture2D(w, w, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp, name = "DuangGrid" };
        var px = new Color[w * w];
        for (int y = 0; y < w; y++) for (int x = 0; x < w; x++)
        {
            float gx = x / (float)w * 36, gy = y / (float)w * 36;
            float lx = Mathf.Abs(gx - Mathf.Round(gx)) * w / 36, ly = Mathf.Abs(gy - Mathf.Round(gy)) * w / 36;
            float a = Mathf.Max(lx < .9f ? .55f : 0, ly < .9f ? .55f : 0);
            bool dot = lx < 2.2f && ly < 2.2f && Mathf.RoundToInt(gx) % 4 == 0 && Mathf.RoundToInt(gy) % 4 == 0;
            px[y * w + x] = new Color(1, 1, 1, dot ? .9f : a);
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
    static Mesh CrossQuad()
    {
        var m=new Mesh { name="DuangMoteCross" };
        m.vertices=new[] { new Vector3(-.5f,-.5f,0),new Vector3(.5f,-.5f,0),new Vector3(-.5f,.5f,0),new Vector3(.5f,.5f,0),new Vector3(0,-.5f,-.5f),new Vector3(0,-.5f,.5f),new Vector3(0,.5f,-.5f),new Vector3(0,.5f,.5f) };
        m.uv=new[] { Vector2.zero,Vector2.right,Vector2.up,Vector2.one,Vector2.zero,Vector2.right,Vector2.up,Vector2.one };
        m.colors=new[] { Color.white,Color.white,Color.white,Color.white,Color.white,Color.white,Color.white,Color.white };
        m.triangles=new[] { 0,2,1,1,2,3,4,6,5,5,6,7 }; m.RecalculateBounds(); return m;
    }
    static Color Hex(int rgb) => new Color32((byte)(rgb >> 16), (byte)(rgb >> 8 & 255), (byte)(rgb & 255), 255);
    static float Seg(float t, float a, float b) => Mathf.Clamp01((t - a) / (b - a));
    static float EaseOut(float t) => 1 - Mathf.Pow(1 - t, 3);
    static float BackOut(float t) { const float s = 1.8f; t -= 1; return t * t * ((s + 1) * t + s) + 1; }
    float Rnd(float a, float b) => a + (float)rng.NextDouble() * (b - a);

    // ---------------- 音效 ----------------
    void Play(string name) { LastAudioClip = synthesis.Get(name); sfxOne.PlayOneShot(LastAudioClip, volume); }
    void HumStart()
    {
        sfxHum.clip = synthesis.Get("hum"); sfxHum.volume = 0; sfxHum.Play(); humTarget = volume; humFade = volume / .3f;
    }
    void HumStop() { humTarget = 0; humFade = Mathf.Max(.01f, sfxHum ? sfxHum.volume / .25f : 1); }
    void UpdateHum()
    {
        sfxOne.spatialBlend = sfxHum.spatialBlend = spatialBlend;
        if (!sfxHum.isPlaying) return;
        sfxHum.volume = Mathf.MoveTowards(sfxHum.volume, humTarget, humFade * Time.unscaledDeltaTime);
        if (sfxHum.volume <= 0 && humTarget <= 0) sfxHum.Stop();
    }

    // ================================================================
    // 盾面电弧带：多条折线合成一个网格（根节点本地坐标）
    class Ribbon
    {
        readonly Mesh mesh; readonly MeshRenderer mr; readonly Material mat; readonly Color col;
        readonly List<Vector3> verts = new List<Vector3>(); readonly List<int> tris = new List<int>();
        public Ribbon(string name, Transform parent, Material m, Color c)
        {
            mat = m; col = c;
            var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer)); go.transform.SetParent(parent, false);
            mesh = new Mesh { name = name }; mesh.MarkDynamic();
            go.GetComponent<MeshFilter>().sharedMesh = mesh;
            mr = go.GetComponent<MeshRenderer>(); mr.sharedMaterial = mat; mr.shadowCastingMode = ShadowCastingMode.Off; mr.receiveShadows = false;
            mat.renderQueue = (int)RenderQueue.Transparent + 30;
            Hide();
        }
        public void Set(List<List<Vector3>> paths, float width, float opacity)
        {
            verts.Clear(); tris.Clear();
            if (paths != null)
                foreach (var pts in paths)
                {
                    int bas = verts.Count;
                    for (int i = 0; i < pts.Count; i++)
                    {
                        var tg = (pts[Mathf.Min(pts.Count - 1, i + 1)] - pts[Mathf.Max(0, i - 1)]).normalized;
                        float w = width * (i == 0 || i == pts.Count - 1 ? .35f : 1) / 2;
                        var side = Vector3.Cross(tg, Vector3.right).normalized * w;
                        if(side.sqrMagnitude<1e-8f) side=Vector3.Cross(tg,Vector3.up).normalized*w;
                        verts.Add(pts[i] - side); verts.Add(pts[i] + side);
                    }
                    for (int i = 0; i < pts.Count - 1; i++) { int k = bas + i * 2; tris.Add(k); tris.Add(k + 1); tris.Add(k + 2); tris.Add(k + 1); tris.Add(k + 3); tris.Add(k + 2); }
                }
            mesh.Clear(); mesh.SetVertices(verts); mesh.SetTriangles(tris, 0);
            mesh.bounds = new Bounds(new Vector3(2, 2, 0), Vector3.one * 12);
            var c = col; c.a = Mathf.Clamp01(opacity); mat.SetColor(ID_BaseColor, c);
            mr.enabled = opacity > .001f && verts.Count > 0;
        }
        public void Hide() { if (mr) mr.enabled = false; }
        public void Dispose() { if (mesh) Object.Destroy(mesh); if (mat) Object.Destroy(mat); }
    }

    // 交叉平面的柔光粒子（加色光点 / 普通烟尘）
    class Billboards
    {
        class P { public Transform tr; public Renderer r; public Vector3 vel; public float life, t, s0, s1, alpha, grav, drag; public Color col; }
        readonly List<P> list = new List<P>();
        readonly Material addMat, alphaMat; readonly Mesh quad; readonly MaterialPropertyBlock mpb = new MaterialPropertyBlock();
        public float scale = 1;
        public Billboards(Shader unlit, Texture tex, Mesh q)
        {
            quad = q;
            addMat = Make(unlit, tex, true); alphaMat = Make(unlit, tex, false);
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
        public void Spawn(Vector3 pos, Vector3 vel, float life, float s0, float s1, Color col, float alpha, float grav, float drag, bool additive)
        {
            var go = new GameObject(additive ? "Mote" : "Puff", typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.position = pos; go.transform.localScale = Vector3.zero;
            go.GetComponent<MeshFilter>().sharedMesh = quad;
            var mr = go.GetComponent<MeshRenderer>(); mr.sharedMaterial = additive ? addMat : alphaMat; mr.shadowCastingMode = ShadowCastingMode.Off; mr.receiveShadows = false;
            list.Add(new P { tr = go.transform, r = mr, vel = vel, life = life, s0 = s0 * scale, s1 = s1 * scale, alpha = alpha, grav = grav * scale, drag = drag, col = col });
        }
        public void Update(float dt)
        {
            for (int i = list.Count - 1; i >= 0; i--)
            {
                var p = list[i]; p.t += dt; float k = p.t / p.life;
                if (k >= 1 || !p.tr) { if (p.tr) Object.Destroy(p.tr.gameObject); list.RemoveAt(i); continue; }
                p.vel *= Mathf.Exp(-p.drag * dt); p.vel.y -= p.grav * dt; p.tr.position += p.vel * dt;
                p.tr.localScale = Vector3.one * (p.s0 + (p.s1 - p.s0) * EaseOut(k));
                var c = p.col; c.a = p.alpha * Mathf.Min(1, k * 6) * (1 - k);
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
