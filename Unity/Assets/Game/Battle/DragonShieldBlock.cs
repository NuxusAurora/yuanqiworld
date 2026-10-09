using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using K = YuanQi3D.Battle.DragonShieldKit;
namespace YuanQi3D.Battle
{
public sealed class DragonShieldBlock : MonoBehaviour
{
    public float effectScale = .75f;
    public Vector3 clawOffset = new Vector3(-1.5f, 0, 0);
    public const float Lifetime = 3.25f;
    public float Elapsed { get; private set; }
    public bool HasStruck => fx != null && fx.hitDone;
    public Vector3 HitWorld => fx != null && fx.root ? fx.root.TransformPoint(fx.hitAt) : Vector3.zero;
    public Transform ClawRoot => fx != null ? fx.root : null;
    public float SwingAngle => fx == null ? 0 : fx.piv.localEulerAngles.z * Mathf.Deg2Rad;
    DragonShield shield;
    readonly List<Object> owned = new List<Object>();
    T Own<T>(T value) where T : Object { owned.Add(value); return value; }
    public static DragonShieldBlock Spawn(Transform owner, DragonShield targetShield, Vector3? offset = null)
    {
        var go = new GameObject("DragonShieldBlock"); go.transform.SetParent(owner, false);
        var effect = go.AddComponent<DragonShieldBlock>(); effect.shield = targetShield;
        if (offset.HasValue) effect.clawOffset = offset.Value;
        effect.Play(); return effect;
    }

    [Header("颜色")]
    public Color scaleColor = new Color32(0x2f, 0x4a, 0x3f, 255);
    public Color talonColor = new Color32(0xe8, 0xdc, 0xc0, 255);
    public Color clawDustColor = new Color32(0x6f, 0x8a, 0x7c, 255);
    public Color trailColor = new Color(.95f, .92f, .85f, 1f);

    // Share the attacking palm's 0–.5 s windup and .5–.62 s swipe clock.
    // Visible panel contact freezes the swipe, then recoils and dissolves; no timed impact fallback.
    const float T_END = Lifetime, T_CLAW = 0f, T_UP = .5f, T_HIT = .62f;
    static readonly Vector3 PALM = new Vector3(-.53f, 1.2f, 0f);
    static readonly Vector3 PIV = new Vector3(-1.07f, 1.46f, 0f);   // 手腕最左端支点（爪子本地坐标）
    static readonly float[] LANES = { -.48f, -.16f, .16f, .48f };
    const int TRAIL_N = 26;

    // ---------------- 资源 ----------------
    Material scaleOpaque, scaleFade, talonOpaque, talonFade, trailMat;
    Mesh palmMesh, wristMesh, spikeMesh, knuckleMesh;
    Mesh[] talonMesh = new Mesh[2];
    FxBillboards parts; FxAudio audioFx;
    System.Random rng = new System.Random();

    // ---------------- 运行时 ----------------
    class Trail { public GameObject go; public Mesh mesh; public Vector3[] v; public Color[] c; public List<Vector3[]> pts = new List<Vector3[]>(); }
    class Fx
    {
        public Transform root, piv, claw; public Transform[] fingers = new Transform[4], tips = new Transform[4];
        public List<Renderer> clawRenderers = new List<Renderer>(); public List<bool> isScale = new List<bool>(); public bool fading;
        public Trail[] trails = new Trail[4];
        public K.Panel p;
        public float t, hitT = -1, azHit, rzHit, ctPrev; public Vector3 hitAt;
        public bool roar, whoosh, dust, hitDone;
    }
    Fx fx;
    void Awake()
    {
        BuildMeshes(); BuildMaterials(); parts = new FxBillboards(K.Template("Particles"));
        audioFx = new FxAudio(gameObject, 0f);
    }
    void OnDestroy()
    {
        if (fx != null) Cleanup(fx);
        parts?.Dispose(); audioFx?.Dispose();
        foreach (var asset in owned) if (asset) Destroy(asset);
        owned.Clear();
    }
    void Play()
    {
        var f = new Fx();
        f.root = new GameObject("DragonShieldBlock_FX").transform;
        f.root.SetPositionAndRotation(shield.WorldRoot.position, shield.WorldRoot.rotation);
        f.root.localScale = shield.WorldRoot.localScale; effectScale = f.root.localScale.x;
        f.piv = new GameObject("Pivot").transform; f.piv.SetParent(f.root, false); f.piv.localPosition = PALM + PIV + clawOffset;
        f.claw = BuildClaw(f); f.claw.SetParent(f.piv, false); f.claw.localPosition = -PIV;
        f.claw.gameObject.SetActive(false);
        for (int i = 0; i < 4; i++) f.trails[i] = MakeTrail();
        SetClawFade(f, true); f.p = shield.Shape; fx = f;
    }
    public void Evaluate(float elapsed)
    {
        float next = Mathf.Max(Elapsed, elapsed), dt = next - Elapsed; Elapsed = next;
        parts.scale = effectScale; UpdateFx(dt); parts.Update(dt); audioFx.Update(dt);
    }

    // 龙爪挥动曲线（与 DragonClawStrike 相同）
    static float SwingAz(float ct)
    {
        if (ct < .3f) return .35f * K.EaseOut(K.Seg(ct, 0, .3f));
        if (ct < T_UP) return .35f + .55f * K.EaseOut(K.Seg(ct, .3f, T_UP));
        float k = K.Seg(ct, T_UP, T_HIT); return .9f * (1 - k * k);
    }
    static float SwingRz(float ct)
    {
        if (ct < T_UP) return .75f + .3f * K.EaseOut(K.Seg(ct, .1f, T_UP));
        float k = K.Seg(ct, T_UP, T_HIT); return 1.05f - .3f * k * k;
    }
    void ClawPose(Fx f, float az, float rz, float t)
    {
        f.piv.localRotation = Quaternion.Euler(0, 0, az * Mathf.Rad2Deg);
        for (int i = 0; i < 4; i++)
            f.fingers[i].localRotation = Quaternion.Euler(LANES[i] * -.35f * Mathf.Rad2Deg, 0, (rz + (i % 2 == 1 ? .04f : -.04f) * Mathf.Sin(t * 9)) * Mathf.Rad2Deg);
    }
    // >0 表示有爪尖已进入盾面球壳；at 为最深那根爪尖（特效根节点本地坐标）
    float TipPenetration(Fx f, out Vector3 at)
    {
        float best = -1e9f; at = Vector3.zero;
        for (int i = 0; i < 4; i++)
        {
            var p = f.root.InverseTransformPoint(f.tips[i].position);
            if (!K.Contact(f.p, p, out float d, out var surface)) continue;
            if (d > best) { best = d; at = surface; }
        }
        return best;
    }

    void UpdateFx(float dt)
    {
        if (fx == null) return;
        var f = fx; f.t += dt; float t = f.t;

        // ---- 龙爪 ----
        float ct = t - T_CLAW;
        if (ct > 0 && ct < 3)
        {
            float hT = f.hitT < 0 ? -1 : t - f.hitT;
            float fade = hT < 0 ? 0 : K.Seg(hT, .55f, .95f);
            float sc = (.3f + .7f * K.EaseOut(K.Seg(ct, 0, .3f))) * (1 - .25f * fade);
            float op = K.Seg(ct, 0, .25f) * (1 - fade);
            f.piv.localScale = Vector3.one * sc;
            f.claw.gameObject.SetActive(op > .01f);
            bool needFade = op < .999f;
            if (needFade != f.fading) SetClawFade(f, needFade);
            if (f.fading) foreach (var r in f.clawRenderers) { var c = r.sharedMaterial.GetColor(K.ID_BaseColor); c.a = op; var block = new MaterialPropertyBlock(); block.SetColor(K.ID_BaseColor, c); r.SetPropertyBlock(block); }

            if (f.hitT < 0)
            {
                // 挥动中：分步检测爪尖是否撞到盾面，撞到就停在接触姿态
                // Keep the geometric sweep dense when the frame advances by more than a normal frame.
                int samples = Mathf.Max(8, Mathf.CeilToInt((ct - f.ctPrev) * 240f)); bool hit = false;
                for (int s = 1; s <= samples && !hit; s++)
                {
                    float cs = f.ctPrev + (ct - f.ctPrev) * s / samples;
                    ClawPose(f, SwingAz(cs), SwingRz(cs), cs);
                    if (cs > T_UP && TipPenetration(f, out var at) > 0) { hit = true; f.hitT = t; f.azHit = SwingAz(cs); f.rzHit = SwingRz(cs); f.hitAt = at; }
                }
                if (!f.roar) { f.roar = true; audioFx.Play("roar"); }
                if (ct > T_UP - .02f && !f.whoosh) { f.whoosh = true; audioFx.Play("whoosh"); }
            }
            else
            {
                float k = t - f.hitT;   // 被盾弹回
                ClawPose(f, f.azHit + .28f * K.EaseOut(K.Seg(k, 0, .16f)) - .06f * K.EaseOut(K.Seg(k, .16f, .5f)) + Mathf.Sin(k * 50) * .02f * (1 - K.Seg(k, 0, .3f)),
                            f.rzHit + .25f * K.EaseOut(K.Seg(k, 0, .2f)), t);
            }
            // 拖尾
            bool alive = ct > T_UP - .03f && (f.hitT < 0 || t - f.hitT < .05f);
            for (int i = 0; i < 4; i++)
            {
                Vector3 tw = f.tips[i].position, bw = f.fingers[i].position;
                UpdateTrail(f.trails[i], tw, Vector3.Lerp(tw, bw, .45f), alive);
            }
            // 龙爪散成尘
            if (hT > .55f && !f.dust) { f.dust = true; audioFx.Play("dust"); }
            if (hT > .55f && hT < .95f)
                for (int i = 0; i < 4; i++)
                {
                    Vector3 w = f.claw.TransformPoint(new Vector3(Rnd(-.8f, 1), Rnd(-1, .8f), Rnd(-.6f, .6f)));
                    parts.Spawn(w, f.root.TransformVector(new Vector3(Rnd(-.3f, .3f), Rnd(.2f, .6f), Rnd(-.3f, .3f))), Rnd(.6f, 1), .15f, .45f, clawDustColor, .5f, -.1f, 1, false);
                }
        }
        else if (ct >= 3) { f.claw.gameObject.SetActive(false); for (int i = 0; i < 4; i++) UpdateTrail(f.trails[i], Vector3.zero, Vector3.zero, false); }

        // ---- 撞击 ----
        if (f.hitT >= 0)
        {
            float k = t - f.hitT;
            var n = (f.hitAt - f.p.C).normalized;
            if (!f.hitDone)
            {
                f.hitDone = true; if (shield != null) shield.Hit(f.root.TransformPoint(f.hitAt));
                for (int i = 0; i < 46; i++)
                {
                    var tg = new Vector3(Rnd(-1, 1), Rnd(-1, 1), Rnd(-1, 1)); tg = (tg - n * Vector3.Dot(tg, n)).normalized;
                    var v = n * Rnd(.8f, 3.2f) + tg * Rnd(1, 4);
                    Mote(f, f.hitAt + n * .04f, v, Rnd(.35f, .8f), Rnd(.05f, .1f), .02f, Rnd(0, 1) < .5f ? 0xfff1c4 : 0xd8fff6, 1, 6, 1.2f);
                }
                for (int i = 0; i < 14; i++)
                    Mote(f, f.hitAt, n * Rnd(.2f, .8f) + new Vector3(Rnd(-.4f, .4f), Rnd(0, .4f), Rnd(-.4f, .4f)), Rnd(.4f, .7f), Rnd(.2f, .35f), Rnd(.6f, 1), 0x6ff0d8, .5f, 0, 3);
            }
            if (k < .2f && Rnd(0, 1) < .6f)
                Mote(f, f.hitAt + new Vector3(Rnd(-.1f, .1f), Rnd(-.1f, .1f), Rnd(-.3f, .3f)), n * Rnd(1, 2) + new Vector3(Rnd(-1, 1), Rnd(0, 1.5f), Rnd(-1, 1)), Rnd(.2f, .4f), .05f, .02f, 0xfff1c4, 1, 6, 1);
        }
        f.ctPrev = Mathf.Max(0, ct);
        if (t > T_END) { Cleanup(f); fx = null; }
    }

    void Mote(Fx f, Vector3 localPos, Vector3 localVel, float life, float s0, float s1, int hex, float alpha, float grav, float drag)
        => parts.Spawn(f.root.TransformPoint(localPos), f.root.TransformVector(localVel), life, s0, s1, K.Hex(hex), alpha, grav, drag, true);

    void Cleanup(Fx f)
    {
        if (f.root) Destroy(f.root.gameObject);
        foreach (var tr in f.trails) if (tr.go) Destroy(tr.go);
    }

    // ---------------- 龙爪模型：鳞掌 + 四根反弯骨爪（与 DragonClawStrike 相同） ----------------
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

    void BuildMaterials()
    {
        scaleOpaque = Lit(scaleColor, .45f, .25f, false); scaleFade = Lit(scaleColor, .45f, .25f, true);
        talonOpaque = Lit(talonColor, .65f, .05f, false); talonFade = Lit(talonColor, .65f, .05f, true);
        trailMat = Own(K.ParticleMat(K.Template("Particles"), null, false));
    }
    Material Lit(Color c, float smooth, float metal, bool transparent)
    {
        var m = Own(new Material(K.Template(transparent ? "Fade" : "Opaque")));
        m.SetColor(K.ID_BaseColor, c); m.SetFloat("_Smoothness", smooth); m.SetFloat("_Metallic", metal);
        if (transparent) K.MakeTransparent(m, false);
        return m;
    }
    void BuildMeshes()
    {
        palmMesh = Icosphere(.55f, 1);
        knuckleMesh = Icosphere(.17f, 0);
        wristMesh = Lathe(new[] { new Vector2(.8f, .32f), new Vector2(-.8f, .42f) }, 8, true, true);
        spikeMesh = Lathe(new[] { new Vector2(.16f, 0), new Vector2(-.16f, .08f) }, 4, false, true);
        talonMesh[0] = Talon(.95f, .1f, -1.3f);
        talonMesh[1] = Talon(1.15f, .1f, -1.3f);
    }
    // 骨爪：根部 y=0，尖端 y=-len，沿长度弯成弧（bend<0 反向弯）
    Mesh Talon(float len, float rad, float bend)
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
    Mesh Lathe(Vector2[] rings, int seg, bool capTop, bool capBottom, System.Func<Vector3, Vector3> warp = null)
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
    Mesh FlatMesh(List<Vector3> tris)
    {
        var m = Own(new Mesh()); var idx = new int[tris.Count];
        for (int i = 0; i < idx.Length; i++) idx[i] = i;
        m.SetVertices(tris); m.SetTriangles(idx, 0); m.RecalculateNormals(); m.RecalculateBounds(); return m;
    }
    Mesh Icosphere(float radius, int detail)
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

    float Rnd(float a, float b) => a + (float)rng.NextDouble() * (b - a);
}

}
