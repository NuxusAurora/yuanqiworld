using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace YuanQi3D.Battle
{
// Adapted from the user-supplied visual; original and SHA-256 preserved in Reference/VFX.
public sealed class DragonClawStrike : MonoBehaviour
{
    public const float Lifetime = 3f, WindupEnd = .5f, HitTime = .62f;
    public float effectScale = .75f;
    public bool HasStruck { get; private set; }
    public bool HasImpacted { get; private set; }
    public Vector3 GroundPoint { get; private set; }
    public float Elapsed { get; private set; }
    public Transform ClawRoot => fx != null ? fx.root : null;
    public float SwingAngle => EvaluateSwing(Elapsed);
    bool showImpact;
    readonly List<Object> owned = new List<Object>();
    T Own<T>(T value) where T : Object { owned.Add(value); return value; }

    public static DragonClawStrike Spawn(Transform owner, Vector3 point, Vector3 direction, bool impact)
    {
        var go = new GameObject("DragonClawStrike");
        go.transform.SetParent(owner, false);
        var effect = go.AddComponent<DragonClawStrike>();
        effect.showImpact = impact;
        effect.Strike(point, direction);
        return effect;
    }

    [Header("颜色")]
    public Color scaleColor = new Color32(0x2f, 0x4a, 0x3f, 255);
    public Color talonColor = new Color32(0xe8, 0xdc, 0xc0, 255);
    public Color rockColor  = new Color32(0x5a, 0x52, 0x49, 255);
    public Color dustColor  = new Color32(0xb3, 0xa8, 0x95, 255);
    public Color ripDustColor = new Color32(0xb8, 0xad, 0x9c, 255);
    public Color clawDustColor = new Color32(0x6f, 0x8a, 0x7c, 255);
    public Color trailColor = new Color(.95f, .92f, .85f, 1f);

    // ---------------- 时间线（秒） ----------------
    // 0.00–0.30 龙爪凝现（缩放+淡入），整只爪开始绕支点抬起
    // 0.30–0.50 继续抬高蓄势，爪指微张
    // 0.50–0.62 整只爪向下前方猛挥，爪尖拖出白色爪痕
    // 0.62      爪尖扣地：冲击尘环、碎石飞溅、震屏，爪身轻弹
    // 0.62–0.78 爪指向掌心回拖，地面撕出四道爪痕
    // 1.10–1.50 龙爪缩小淡出散成尘；2.20–2.90 爪痕淡去；3.0 结束
    const float T_END = 3f, T_UP = .5f, T_HIT = .62f, GASH_LEN = .6f;
    static readonly Vector3 PALM = new Vector3(-.53f, 1.2f, 0f);
    static readonly Vector3 PIV = new Vector3(-1.07f, 1.46f, 0f);   // 手腕最左端支点（爪子本地坐标）
    static readonly float[] LANES = { -.48f, -.16f, .16f, .48f };
    const int TRAIL_N = 26;

    // ---------------- 资源 ----------------
    Material scaleOpaque, scaleFade, talonOpaque, talonFade, rockFade, decalBase, puffBase, trailMat;
    Mesh palmMesh, wristMesh, spikeMesh, knuckleMesh, chunkMesh, quadMesh, puffMesh, gashMesh, ringMesh;
    Mesh[] talonMesh = new Mesh[2];
    Texture2D softTex, ringTex, gashTex;
    System.Random rng = new System.Random();

    // ---------------- 运行时 ----------------
    class Trail { public GameObject go; public Mesh mesh; public Vector3[] v; public Color[] c; public List<Vector3[]> pts = new List<Vector3[]>(); }
    class Fx
    {
        public Transform root, piv, claw; public Transform[] fingers = new Transform[4], tips = new Transform[4];
        public List<Renderer> clawRenderers = new List<Renderer>(); public List<bool> isScale = new List<bool>(); public bool fading;
        public Renderer gash, ring; public Trail[] trails = new Trail[4];
        public float t, lastRev; public bool hit;
    }
    class Puff { public Transform tr; public Renderer r; public MaterialPropertyBlock mpb; public Vector3 vel; public float life, t, s0, s1, alpha, grav, drag; public Color col; }
    class Shard { public Transform tr; public Renderer r; public Vector3 vel, spin; public float life, t; public Color col; }

    Fx fx; readonly List<Puff> puffs = new List<Puff>(); readonly List<Shard> shards = new List<Shard>();
    static readonly int ID_BaseColor = Shader.PropertyToID("_BaseColor");

    // =====================================================================
    void Awake()
    {
        BuildTextures(); BuildMeshes(); BuildMaterials();
    }
    void OnDestroy()
    {
        if (fx != null) Cleanup(fx);
        foreach (var p in puffs) if (p.tr) Destroy(p.tr.gameObject);
        foreach (var shard in shards) if (shard.tr) Destroy(shard.tr.gameObject);
        foreach (var asset in owned) if (asset) Destroy(asset);
        owned.Clear();
    }

    void Strike(Vector3 worldPoint, Vector3 direction)
    {
        GroundPoint = worldPoint;
        direction.y = 0;
        if (direction.sqrMagnitude < .001f) direction = Vector3.forward;
        // Source claw swipes along its local +X; orient that axis toward the target.
        var f = new Fx();
        f.root = new GameObject("DragonClawStrike_FX").transform;
        f.root.SetPositionAndRotation(worldPoint,
            Quaternion.LookRotation(Vector3.Cross(direction.normalized, Vector3.up), Vector3.up));
        f.root.localScale = Vector3.one * effectScale;
        f.piv = new GameObject("Pivot").transform; f.piv.SetParent(f.root, false); f.piv.localPosition = PALM + PIV;
        f.claw = BuildClaw(f); f.claw.SetParent(f.piv, false); f.claw.localPosition = -PIV;
        f.gash = MakeDecal("Gash", gashMesh, gashTex, f.root, new Vector3(.12f, .012f, 0));
        f.gash.transform.localScale = new Vector3(.001f, 1, 2f);
        f.ring = MakeDecal("Ring", ringMesh, ringTex, f.root, new Vector3(0, .03f, 0));
        for (int i = 0; i < 4; i++) f.trails[i] = MakeTrail();
        SetClawFade(f, true);
        fx = f; UpdateFx(0);
    }

    // The actor's post-Animator pose pass supplies the same clock used by the palm.
    // No independent Update clock, input handling, gameplay or camera access.
    public void Evaluate(float elapsed)
    {
        float next = Mathf.Max(Elapsed, elapsed);
        float dt = next - Elapsed;
        Elapsed = next;
        UpdateFx(dt); UpdateParticles(dt);
    }

    public static float EvaluateSwing(float t)
    {
        if (t < .3f) return .35f * EaseOut(Seg(t, 0, .3f));
        if (t < T_UP) return .35f + .55f * EaseOut(Seg(t, .3f, T_UP));
        if (t < T_HIT) { float k = Seg(t, T_UP, T_HIT); return .9f * (1 - k * k); }
        return Mathf.Sin((t - T_HIT) * 40) * .03f * (1 - Seg(t, T_HIT, T_HIT + .3f));
    }

    void UpdateFx(float dt)
    {
        if (fx == null) return;
        var f = fx; f.t += dt; float t = f.t;

        // 支点固定；淡入淡出
        float sc = (.3f + .7f * EaseOut(Seg(t, 0, .3f))) * (1 - .25f * Seg(t, 1.1f, 1.5f));
        float op = Seg(t, 0, .25f) * (1 - Seg(t, 1.1f, 1.5f));
        f.piv.localScale = Vector3.one * sc;

        // 整只爪绕最左端支点挥动：抬起蓄势 → 向下前方猛挥 → 命中轻弹
        float az = EvaluateSwing(t);
        f.piv.localRotation = Quaternion.Euler(0, 0, az * Mathf.Rad2Deg);

        bool needFade = op < .999f;
        if (needFade != f.fading) SetClawFade(f, needFade);
        f.claw.gameObject.SetActive(op > .01f);
        if (f.fading) foreach (var r in f.clawRenderers) SetAlpha(r, op);

        // 爪指随挥动略张，命中后回拖
        float rz;
        if (t < T_UP) rz = .75f + .3f * EaseOut(Seg(t, .1f, T_UP));
        else if (t < T_HIT) { float k = Seg(t, T_UP, T_HIT); rz = 1.05f - .3f * k * k; }
        else rz = .75f - .32f * EaseOut(Seg(t, T_HIT, .78f));
        for (int i = 0; i < 4; i++)
            f.fingers[i].localRotation = Quaternion.Euler(LANES[i] * -.35f * Mathf.Rad2Deg, 0,
                (rz + (i % 2 == 1 ? .04f : -.04f) * Mathf.Sin(t * 9)) * Mathf.Rad2Deg);

        // 拖尾：猛挥段生成
        bool alive = t > T_UP - .03f && t < .8f;
        for (int i = 0; i < 4; i++)
        {
            Vector3 tw = f.tips[i].position, bw = f.fingers[i].position;
            UpdateTrail(f.trails[i], tw, Vector3.Lerp(tw, bw, .45f), alive);
        }

        // 爪尖回拖撕开地面
        float rev = showImpact ? EaseOut(Seg(t, T_HIT, .78f)) : 0f;
        f.gash.transform.localScale = new Vector3(Mathf.Max(.001f, rev * GASH_LEN), 1, 2f);
        SetAlpha(f.gash, !showImpact || t < T_HIT ? 0 : Mathf.Min(1, (t - T_HIT) * 14) * (1 - Seg(t, 2.2f, 2.9f)));
        if (rev > f.lastRev)
        {
            float x = .12f - rev * GASH_LEN;
            foreach (float z in LANES)
            {
                float zz = z * 1.43f;
                SpawnShard(f.root, new Vector3(x + Rnd(-.05f, .05f), .05f, zz + Rnd(-.05f, .05f)), new Vector3(Rnd(-.5f, 1.5f), Rnd(1.5f, 3.5f), Rnd(-.6f, .6f) + z), Rnd(.035f, .08f), Rnd(.8f, 1.3f));
                if (Rnd(0, 1) < .5f) SpawnPuff(f.root, new Vector3(x, .1f, zz), new Vector3(Rnd(0, .8f), Rnd(.3f, .8f), z * .6f), Rnd(.8f, 1.4f), .22f, .8f, ripDustColor, .5f, -.05f, 1.8f);
            }
            f.lastRev = rev;
        }

        // 命中
        if (t >= T_HIT && !f.hit)
        {
            f.hit = true; HasStruck = true; HasImpacted = showImpact;
            if (showImpact)
            {
            for (int i = 0; i < 36; i++)
            {
                float a = Rnd(0, Mathf.PI * 2), sp = Rnd(1.2f, 3);
                SpawnPuff(f.root, new Vector3(Mathf.Cos(a) * .3f, .15f, Mathf.Sin(a) * .3f), new Vector3(Mathf.Cos(a) * sp + .5f, Rnd(.2f, .7f), Mathf.Sin(a) * sp), Rnd(1, 1.8f), Rnd(.35f, .6f), Rnd(1.3f, 2.2f), dustColor, .55f, -.05f, 1.8f);
            }
            for (int i = 0; i < 30; i++)
            {
                float a = Rnd(0, Mathf.PI * 2);
                SpawnShard(f.root, new Vector3(0, .1f, 0), new Vector3(Mathf.Cos(a) * Rnd(1, 3.5f) + .8f, Rnd(2, 5), Mathf.Sin(a) * Rnd(1, 3.5f)), Rnd(.05f, .13f), Rnd(1, 1.6f));
            }
        }
        }
        float rt = Seg(t, T_HIT, T_HIT + .5f);
        float rs = .6f + rt * 5; f.ring.transform.localScale = new Vector3(rs, 1, rs);
        SetAlpha(f.ring, showImpact && t > T_HIT ? (1 - rt) * .85f : 0);

        // 龙爪散成尘
        if (t > 1.1f && t < 1.5f)
            for (int i = 0; i < 4; i++)
            {
                Vector3 w = f.claw.TransformPoint(new Vector3(Rnd(-.8f, 1), Rnd(-1, .8f), Rnd(-.6f, .6f)));
                SpawnPuff(f.root, f.root.InverseTransformPoint(w), new Vector3(Rnd(-.3f, .3f), Rnd(.2f, .6f), Rnd(-.3f, .3f)), Rnd(.6f, 1), .15f, .45f, clawDustColor, .5f, -.1f, 1);
            }

        if (t > T_END) { Cleanup(f); fx = null; }
    }

    void Cleanup(Fx f)
    {
        // Scene unload can destroy detached world nodes before their owning actor.
        if (f.root) Destroy(f.root.gameObject);
        foreach (var tr in f.trails)
        {
            if (tr.mesh) Destroy(tr.mesh);
            if (tr.go) Destroy(tr.go);
        }
    }

    // ---------------- 龙爪模型：鳞掌 + 四根反弯骨爪 ----------------
    Transform BuildClaw(Fx f)
    {
        var claw = new GameObject("Claw").transform;
        var palm = MakePart("Palm", palmMesh, true, claw, Vector3.zero, 0, f); palm.localScale = new Vector3(1.1f, .7f, 1.25f);
        MakePart("Wrist", wristMesh, true, claw, new Vector3(-.55f, .85f, 0), .7f, f);
        for (int i = 0; i < 9; i++)
            MakePart("Spike", spikeMesh, true, claw, new Vector3(-.9f + i * .18f, .45f + Mathf.Max(0, .9f - i * .2f) * .6f, Rnd(-.1f, .1f)), .5f, f);
        for (int i = 0; i < 4; i++)
        {
            float z = LANES[i];
            var fg = new GameObject("Finger" + i).transform; fg.SetParent(claw, false); fg.localPosition = new Vector3(.35f, -.2f, z * 1.15f);
            MakePart("Knuckle", knuckleMesh, true, fg, Vector3.zero, 0, f);
            int li = (i == 0 || i == 3) ? 0 : 1; float len = li == 0 ? .95f : 1.15f;
            MakePart("Talon", talonMesh[li], false, fg, new Vector3(0, -.08f, 0), 0, f);
            float a = -1.3f, r = len / a;
            var tip = new GameObject("Tip").transform; tip.SetParent(fg, false); tip.localPosition = new Vector3(r - r * Mathf.Cos(a), -.08f - r * Mathf.Sin(a), 0);
            f.fingers[i] = fg; f.tips[i] = tip;
        }
        return claw;
    }
    Transform MakePart(string name, Mesh mesh, bool scale, Transform parent, Vector3 pos, float rotZ, Fx f)
    {
        var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
        go.transform.SetParent(parent, false); go.transform.localPosition = pos; go.transform.localRotation = Quaternion.Euler(0, 0, rotZ * Mathf.Rad2Deg);
        go.GetComponent<MeshFilter>().sharedMesh = mesh;
        var mr = go.GetComponent<MeshRenderer>(); mr.sharedMaterial = scale ? scaleOpaque : talonOpaque;
        f.clawRenderers.Add(mr); f.isScale.Add(scale); return go.transform;
    }
    void SetClawFade(Fx f, bool fade)
    {
        f.fading = fade;
        for (int i = 0; i < f.clawRenderers.Count; i++)
        {
            var r = f.clawRenderers[i]; bool s = f.isScale[i];
            r.sharedMaterial = fade ? (s ? scaleFade : talonFade) : (s ? scaleOpaque : talonOpaque);
        }
    }

    // ---------------- 地面贴片 ----------------
    Renderer MakeDecal(string name, Mesh mesh, Texture2D tex, Transform parent, Vector3 pos)
    {
        var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
        go.transform.SetParent(parent, false); go.transform.localPosition = pos;
        go.GetComponent<MeshFilter>().sharedMesh = mesh;
        var mr = go.GetComponent<MeshRenderer>(); mr.shadowCastingMode = ShadowCastingMode.Off;
        var m = Own(new Material(decalBase)); m.SetTexture("_BaseMap", tex); m.SetColor(ID_BaseColor, new Color(1, 1, 1, 0)); mr.sharedMaterial = m;
        return mr;
    }
    static void SetAlpha(Renderer r, float a)
    {
        var block = new MaterialPropertyBlock();
        var c = r.sharedMaterial.GetColor(ID_BaseColor); c.a = a;
        block.SetColor(ID_BaseColor, c); r.SetPropertyBlock(block);
    }

    // ---------------- 爪痕拖尾 ----------------
    Trail MakeTrail()
    {
        var tr = new Trail();
        tr.go = new GameObject("ClawTrail", typeof(MeshFilter), typeof(MeshRenderer));
        tr.mesh = Own(new Mesh { name = "Trail" }); tr.mesh.MarkDynamic();
        tr.v = new Vector3[TRAIL_N * 2]; tr.c = new Color[TRAIL_N * 2];
        var idx = new int[(TRAIL_N - 1) * 6];
        for (int i = 0; i < TRAIL_N - 1; i++) { int k = i * 2, o = i * 6; idx[o] = k; idx[o + 1] = k + 1; idx[o + 2] = k + 2; idx[o + 3] = k + 1; idx[o + 4] = k + 3; idx[o + 5] = k + 2; }
        tr.mesh.vertices = tr.v; tr.mesh.colors = tr.c; tr.mesh.triangles = idx;
        tr.mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 10000);
        tr.go.GetComponent<MeshFilter>().sharedMesh = tr.mesh;
        var mr = tr.go.GetComponent<MeshRenderer>(); mr.sharedMaterial = trailMat; mr.shadowCastingMode = ShadowCastingMode.Off;
        return tr;
    }
    void UpdateTrail(Trail tr, Vector3 tipW, Vector3 baseW, bool alive)
    {
        if (alive) tr.pts.Insert(0, new[] { tipW, baseW }); else if (tr.pts.Count > 0) tr.pts.RemoveAt(tr.pts.Count - 1);
        if (tr.pts.Count > TRAIL_N) tr.pts.RemoveRange(TRAIL_N, tr.pts.Count - TRAIL_N);
        Color tc = trailColor, bc = new Color(.55f, .6f, .55f, 0);
        for (int i = 0; i < TRAIL_N; i++)
        {
            int n = tr.pts.Count;
            Vector3 A = Vector3.zero, B = Vector3.zero; float a = 0;
            if (n > 0) { var e = tr.pts[Mathf.Min(i, n - 1)]; A = e[0]; B = e[1]; a = (1 - (float)i / TRAIL_N) * (i < n ? 1 : 0); }
            tr.v[i * 2] = A; tr.v[i * 2 + 1] = B;
            tc.a = a * .85f; tr.c[i * 2] = tc; tr.c[i * 2 + 1] = bc;
        }
        tr.mesh.vertices = tr.v; tr.mesh.colors = tr.c;
    }

    // ---------------- 粒子 ----------------
    void SpawnPuff(Transform root, Vector3 localPos, Vector3 localVel, float life, float s0, float s1, Color col, float alpha, float grav, float drag)
    {
        var go = new GameObject("Puff", typeof(MeshFilter), typeof(MeshRenderer));
        go.transform.position = root.TransformPoint(localPos);
        go.GetComponent<MeshFilter>().sharedMesh = puffMesh;
        var mr = go.GetComponent<MeshRenderer>(); mr.sharedMaterial = puffBase; mr.shadowCastingMode = ShadowCastingMode.Off;
        var p = new Puff { tr = go.transform, r = mr, mpb = new MaterialPropertyBlock(), vel = root.TransformVector(localVel), life = life, s0 = s0 * effectScale, s1 = s1 * effectScale, alpha = alpha, grav = grav * effectScale, drag = drag, col = col };
        go.transform.localScale = Vector3.zero; puffs.Add(p);
    }
    void SpawnShard(Transform root, Vector3 localPos, Vector3 localVel, float size, float life)
    {
        var go = new GameObject("Shard", typeof(MeshFilter), typeof(MeshRenderer));
        go.transform.position = root.TransformPoint(localPos);
        go.transform.rotation = Quaternion.Euler(Rnd(0, 360), Rnd(0, 360), 0);
        float s = size * effectScale; go.transform.localScale = new Vector3(s, s * Rnd(1, 2), s);
        go.GetComponent<MeshFilter>().sharedMesh = chunkMesh;
        var mr = go.GetComponent<MeshRenderer>(); mr.sharedMaterial = rockFade;
        shards.Add(new Shard { tr = go.transform, r = mr, vel = root.TransformVector(localVel), spin = new Vector3(Rnd(-9, 9), Rnd(-9, 9), Rnd(-9, 9)) * Mathf.Rad2Deg, life = life, col = rockColor });
    }
    void UpdateParticles(float dt)
    {
        for (int i = puffs.Count - 1; i >= 0; i--)
        {
            var p = puffs[i]; p.t += dt; float k = p.t / p.life;
            if (k >= 1) { Destroy(p.tr.gameObject); puffs.RemoveAt(i); continue; }
            p.vel *= Mathf.Exp(-p.drag * dt); p.vel.y -= p.grav * dt; p.tr.position += p.vel * dt;
            p.tr.localScale = Vector3.one * (p.s0 + (p.s1 - p.s0) * EaseOut(k));
            var c = p.col; c.a = p.alpha * Mathf.Min(1, k * 6) * (1 - k);
            p.mpb.SetColor(ID_BaseColor, c); p.r.SetPropertyBlock(p.mpb);
        }
        float groundY = GroundPoint.y; // 碎石落地高度
        if (fx != null) groundY = fx.root.position.y;
        float floorY = groundY + .03f * effectScale, g = 9.8f * effectScale;
        var mpb = new MaterialPropertyBlock();
        for (int i = shards.Count - 1; i >= 0; i--)
        {
            var p = shards[i]; p.t += dt; float k = p.t / p.life;
            if (k >= 1) { Destroy(p.tr.gameObject); shards.RemoveAt(i); continue; }
            p.vel.y -= g * dt; p.tr.position += p.vel * dt;
            if (p.tr.position.y < floorY) { var q = p.tr.position; q.y = floorY; p.tr.position = q; p.vel.y *= -.35f; p.vel.x *= .6f; p.vel.z *= .6f; p.spin *= .6f; }
            p.tr.rotation *= Quaternion.Euler(p.spin * dt);
            var c = p.col; c.a = 1 - Seg(k, .7f, 1); mpb.SetColor(ID_BaseColor, c); p.r.SetPropertyBlock(mpb);
        }
    }

    // =====================================================================
    // 资源生成
    // =====================================================================
    Material LoadMaterial(string name)
    {
        var source = Resources.Load<Material>("YuanQi/Battle/VFX/DragonClawStrike/" + name);
        if (!source) throw new System.InvalidOperationException("Missing DragonClawStrike material: " + name);
        return Own(new Material(source) { name = "DragonClawStrike " + name + " (runtime)" });
    }
    void BuildMaterials()
    {
        scaleOpaque = Lit(scaleColor, .45f, .25f, false); scaleFade = Lit(scaleColor, .45f, .25f, true);
        talonOpaque = Lit(talonColor, .65f, .05f, false); talonFade = Lit(talonColor, .65f, .05f, true);
        rockFade = Lit(rockColor, .05f, 0, true);
        decalBase = Unlit(null); puffBase = Unlit(softTex); trailMat = Unlit(null);
    }
    Material Lit(Color c, float smooth, float metal, bool transparent)
    {
        var m = LoadMaterial(transparent ? "Fade" : "Opaque");
        m.SetColor(ID_BaseColor, c); m.SetFloat("_Smoothness", smooth); m.SetFloat("_Metallic", metal);
        if (transparent) MakeTransparent(m);
        return m;
    }
    Material Unlit(Texture tex)
    {
        var m = LoadMaterial("Particles");
        if (tex) m.SetTexture("_BaseMap", tex);
        m.SetColor(ID_BaseColor, Color.white);
        MakeTransparent(m); m.SetFloat("_Cull", (float)CullMode.Off);
        return m;
    }
    static void MakeTransparent(Material m)
    {
        m.SetFloat("_Surface", 1); m.SetFloat("_Blend", 0);
        m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha); m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
        m.SetFloat("_SrcBlendAlpha", (float)BlendMode.One); m.SetFloat("_DstBlendAlpha", (float)BlendMode.OneMinusSrcAlpha);
        m.SetFloat("_ZWrite", 0); m.SetOverrideTag("RenderType", "Transparent");
        m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); m.DisableKeyword("_ALPHAPREMULTIPLY_ON");
        m.renderQueue = (int)RenderQueue.Transparent;
    }

    void BuildMeshes()
    {
        palmMesh = Own(Icosphere(.55f, 1));
        knuckleMesh = Own(Icosphere(.17f, 0));
        chunkMesh = Own(Icosphere(1f, 0));
        wristMesh = Own(Lathe(new[] { new Vector2(.8f, .32f), new Vector2(-.8f, .42f) }, 8, true, true));
        spikeMesh = Own(Lathe(new[] { new Vector2(.16f, 0), new Vector2(-.16f, .08f) }, 4, false, true));
        talonMesh[0] = Own(Talon(.95f, .1f, -1.3f));
        talonMesh[1] = Own(Talon(1.15f, .1f, -1.3f));
        quadMesh = Own(Quad(new Vector3(-.5f, -.5f, 0), Vector3.right, Vector3.up));
        var combines = new CombineInstance[3];
        for (int i = 0; i < 3; i++) combines[i] = new CombineInstance { mesh = quadMesh,
            transform = Matrix4x4.Rotate(Quaternion.Euler(0, i * 60, 0)) };
        puffMesh = Own(new Mesh { name = "DragonClaw crossed dust" });
        puffMesh.CombineMeshes(combines);
        gashMesh = Own(Quad(new Vector3(-1f, 0, -.5f), Vector3.right, Vector3.forward));    // 锚点在右端（爪尖落点），向掌心方向撕开
        ringMesh = Own(Quad(new Vector3(-.5f, 0, -.5f), Vector3.right, Vector3.forward));
    }

    // 骨爪：根部 y=0，尖端 y=-len，沿长度弯成弧（bend<0 反向弯）
    static Mesh Talon(float len, float rad, float bend)
    {
        const int H = 10; var rings = new Vector2[H + 1];
        for (int i = 0; i <= H; i++) rings[i] = new Vector2(-len * i / H, rad * (1 - (float)i / H));
        return Lathe(rings, 7, true, false, v =>
        {
            float k = -v.y / len, a = k * bend, r = len / bend;
            return new Vector3(r - r * Mathf.Cos(a) + v.x * Mathf.Cos(a), -r * Mathf.Sin(a) + v.x * Mathf.Sin(a), v.z);
        });
    }

    // 旋转体：rings 从上到下 (y, 半径)，平面着色
    static Mesh Lathe(Vector2[] rings, int seg, bool capTop, bool capBottom, System.Func<Vector3, Vector3> warp = null)
    {
        var tris = new List<Vector3>();
        Vector3 P(int i, int j) { float th = j * Mathf.PI * 2 / seg; var p = new Vector3(rings[i].y * Mathf.Cos(th), rings[i].x, rings[i].y * Mathf.Sin(th)); return warp != null ? warp(p) : p; }
        Vector3 C(int i) { var p = new Vector3(0, rings[i].x, 0); return warp != null ? warp(p) : p; }
        for (int i = 0; i < rings.Length - 1; i++)
            for (int j = 0; j < seg; j++)
            {
                Vector3 A = P(i, j), B = P(i, j + 1), Cc = P(i + 1, j), D = P(i + 1, j + 1);
                AddTri(tris, A, B, D); AddTri(tris, A, D, Cc);
            }
        int last = rings.Length - 1;
        if (capTop && rings[0].y > 0) for (int j = 0; j < seg; j++) AddTri(tris, C(0), P(0, j + 1), P(0, j));
        if (capBottom && rings[last].y > 0) for (int j = 0; j < seg; j++) AddTri(tris, C(last), P(last, j), P(last, j + 1));
        return FlatMesh(tris);
    }
    static void AddTri(List<Vector3> l, Vector3 a, Vector3 b, Vector3 c)
    {
        if (Vector3.Cross(b - a, c - a).sqrMagnitude < 1e-12f) return;
        l.Add(a); l.Add(b); l.Add(c);
    }
    static Mesh FlatMesh(List<Vector3> tris)
    {
        var m = new Mesh(); var idx = new int[tris.Count];
        for (int i = 0; i < idx.Length; i++) idx[i] = i;
        m.SetVertices(tris); m.SetTriangles(idx, 0); m.RecalculateNormals(); m.RecalculateBounds(); return m;
    }
    static Mesh Icosphere(float radius, int detail)
    {
        float t = (1 + Mathf.Sqrt(5)) / 2;
        var v = new List<Vector3> { new(-1, t, 0), new(1, t, 0), new(-1, -t, 0), new(1, -t, 0), new(0, -1, t), new(0, 1, t), new(0, -1, -t), new(0, 1, -t), new(t, 0, -1), new(t, 0, 1), new(-t, 0, -1), new(-t, 0, 1) };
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
        return FlatMesh(tris);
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

    void BuildTextures()
    {
        // 柔边圆点
        softTex = Own(MakeTex(128, 128, (x, y, w, h) =>
        {
            float d = Vector2.Distance(new Vector2(x + .5f, y + .5f), new Vector2(w / 2f, h / 2f)) / (w / 2f);
            return new Color(1, 1, 1, Mathf.Clamp01(1 - d));
        }));
        // 冲击尘环
        var ringCol = new Color(210 / 255f, 200 / 255f, 185 / 255f);
        ringTex = Own(MakeTex(256, 256, (x, y, w, h) =>
        {
            float d = Vector2.Distance(new Vector2(x + .5f, y + .5f), new Vector2(w / 2f, h / 2f)) / w;   // 0..~.7
            float k = (d - .3f) / .2f; if (k < 0 || k > 1) return new Color(1, 1, 1, 0);
            if (k < .75f) { float s = k / .75f; return new Color(Mathf.Lerp(1, ringCol.r, s), Mathf.Lerp(1, ringCol.g, s), Mathf.Lerp(1, ringCol.b, s), .9f * s); }
            float s2 = (k - .75f) / .25f; return new Color(Mathf.Lerp(ringCol.r, 1, s2), Mathf.Lerp(ringCol.g, 1, s2), Mathf.Lerp(ringCol.b, 1, s2), .9f * (1 - s2));
        }));
        gashTex = Own(BuildGashTex(1024, 256));
    }
    static Texture2D MakeTex(int w, int h, System.Func<int, int, int, int, Color> f)
    {
        var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        var px = new Color[w * h];
        for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) px[y * w + x] = f(x, y, w, h);
        tex.SetPixels(px); tex.Apply(); return tex;
    }
    // 地面四道爪痕：三层描边（浅色外沿 / 深色沟 / 黑色底），两端收细
    Texture2D BuildGashTex(int w, int h)
    {
        var dst = new Color[w * h]; for (int i = 0; i < dst.Length; i++) dst[i] = new Color(0, 0, 0, 0);
        var layers = new (float lw, Color col)[] { (30, new Color(70 / 255f, 60 / 255f, 50 / 255f, .55f)), (18, new Color(25 / 255f, 18 / 255f, 14 / 255f, .95f)), (6, new Color(5 / 255f, 3 / 255f, 2 / 255f, 1f)) };
        var lanePts = new List<Vector2[]>();
        for (int li = 0; li < LANES.Length; li++)
        {
            float y0 = h / 2f + LANES[li] / 1.4f * h; var pts = new List<Vector2>();
            for (int x = 20; x <= w - 20; x += 16) pts.Add(new Vector2(x, y0 + Mathf.Sin(x / 260f + li) * 8 + (Rnd(0, 1) - .5f) * 4));
            lanePts.Add(pts.ToArray());
        }
        var cov = new float[w * h];
        foreach (var (lw, col) in layers)
        {
            System.Array.Clear(cov, 0, cov.Length);
            foreach (var pts in lanePts)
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
                        int idx = (h - 1 - y) * w + x; if (c > cov[idx]) cov[idx] = c;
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
    float Rnd(float a, float b) => a + (float)rng.NextDouble() * (b - a);
    static float Seg(float t, float a, float b) => Mathf.Clamp01((t - a) / (b - a));
    static float EaseOut(float t) => 1 - Mathf.Pow(1 - t, 3);
}
}
