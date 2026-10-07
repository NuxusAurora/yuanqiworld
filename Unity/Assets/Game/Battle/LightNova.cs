// Adapted from user source; original bytes preserved in Reference/VFX. Visual-only, instance-owned.
using System.Collections;
using UnityEngine;
using UnityEngine.Rendering;

namespace YuanQi3D.Battle
{
public sealed class LightNova : MonoBehaviour
{
    [Header("扩散")]
    [Tooltip("光潮最大半径（米）")]
    public float maxRadius = 32f;
    public float chargeTime = 0.75f;
    [Tooltip("从角色扩散到最大半径的时间")]
    public float waveTime = 2.8f;
    public float wallHeight = 3.2f;
    public Color lightColor = new Color(1f, .96f, .85f, 1f);
    public Color goldColor = new Color(1f, .9f, .62f, 1f);

    readonly VisualTools Fx = new VisualTools("LightNova");
    VisualRandom Random => Fx.Random;
    Transform visualRoot;
    public Vector3 GroundPoint { get; private set; }
    public float WaveRadius { get; private set; }
    public float CastTime { get; private set; }
    public const float WaveDuration = 2.8f, TailDuration = 1.9f;
    public static LightNova Spawn(Transform owner, Vector3 ground, float radius = 26f, float charge = 1.05f)
    {
        var go = new GameObject("LightNova"); go.transform.SetParent(owner, false);
        var effect = go.AddComponent<LightNova>(); effect.GroundPoint = ground;
        effect.maxRadius = radius; effect.chargeTime = charge;
        effect.wallHeight = 2.1f; effect.Cast(); return effect;
    }
    void LateUpdate() { if (visualRoot != null) visualRoot.SetPositionAndRotation(GroundPoint, Quaternion.identity); }
    void OnDestroy() { Fx.Dispose(); }

    Material runeMat, columnMat, wallAMat, wallBMat, ringMat, washMat, moteMat, smokeMat;
    Mesh cylMesh;
    Gradient gMote, gSpark, gWash;
    MaterialPropertyBlock mpb;
    public bool IsCasting { get; private set; }

    void Awake()
    {
        mpb = new MaterialPropertyBlock();
        cylMesh = Fx.Cylinder(128);
        runeMat   = Fx.Transparent(Fx.Unlit, RuneTex(1024), goldColor);
        columnMat = Fx.Transparent(Fx.Unlit, ColumnTex(), lightColor);
        var wall = WallTex(512, 128);
        wallAMat  = Fx.Transparent(Fx.Unlit, wall, lightColor);
        wallBMat  = Fx.Transparent(Fx.Unlit, wall, goldColor);
        ringMat   = Fx.Transparent(Fx.Unlit, Fx.Ring(), lightColor);
        washMat   = Fx.Transparent(Fx.Unlit, Fx.Soft(), lightColor);
        moteMat   = Fx.Transparent(Fx.PUnlit, Fx.Dot(), Color.white);
        smokeMat  = Fx.Transparent(Fx.PUnlit, Fx.Blob(128), Color.white);
        gMote  = Fx.G(new[] { Fx.C(1f, 1f, .9f), Fx.C(1f, .95f, .72f), Fx.C(1f, .85f, .45f) }, new[] { 0f, .15f, 1f }, new[] { 0f, 1f, 0f }, new[] { 0f, .15f, 1f });
        gSpark = Fx.G(new[] { Fx.C(1f, 1f, 1f), Fx.C(1f, .92f, .6f), Fx.C(1f, .8f, .4f) }, new[] { 0f, .4f, 1f }, new[] { 1f, 1f, 0f }, new[] { 0f, .6f, 1f });
        gWash  = Fx.G(new[] { Fx.C(1f, .97f, .85f), Fx.C(1f, .9f, .6f) }, new[] { 0f, 1f }, new[] { 0f, .5f, 0f }, new[] { 0f, .2f, 1f });
    }

    public void Cast() { if (!IsCasting) StartCoroutine(Routine()); }

    IEnumerator Routine()
    {
        IsCasting = true;
        Vector3 c = GroundPoint;
        var root = visualRoot = new GameObject("LightNova_FX").transform; root.SetParent(transform, false); root.SetPositionAndRotation(c, Quaternion.identity);

        // 脚下法阵 + 光柱
        var rune = Fx.Quad(root, runeMat, .03f); var rRune = rune.GetComponent<Renderer>();
        var column = Fx.Obj(root, "Column", cylMesh, columnMat); var rCol = column.GetComponent<Renderer>();
        // 扩散光墙：外层高而淡、内层矮而亮
        var wallA = Fx.Obj(root, "WallA", cylMesh, wallAMat); var rWA = wallA.GetComponent<Renderer>();
        var wallB = Fx.Obj(root, "WallB", cylMesh, wallBMat); var rWB = wallB.GetComponent<Renderer>();
        // 地面光环 ×2 + 光芒铺地
        var ringA = Fx.Quad(root, ringMat, .05f); var ringB = Fx.Quad(root, ringMat, .06f); var wash = Fx.Quad(root, washMat, .04f);
        Renderer rRA = ringA.GetComponent<Renderer>(), rRB = ringB.GetComponent<Renderer>(), rWash = wash.GetComponent<Renderer>();
        foreach (var o in new[] { wallA, wallB, ringA, ringB, wash }) o.gameObject.SetActive(false);

        // 蓄力光点：从脚边向内收拢并上升
        var gather = Fx.PS(root, "Gather", Vector3.up * .05f, moteMat, gMote, .4f, .7f, -2f, -1f, .05f, .1f, 0f, 800);
        Fx.CircleShape(gather, 1.6f, .6f); Fx.Rate(gather, 600f); Fx.Loop(gather, true);
        Fx.Vel(gather, new Vector3(0f, 2f, 0f), new Vector3(0f, 5f, 0f));
        gather.Play();
        // 释放瞬间：光屑爆散 + 地面光尘浪
        var burst = Fx.PS(root, "Burst", Vector3.up, moteMat, gSpark, .5f, 1.2f, 4f, 14f, .06f, .14f, .3f, 320);
        Fx.Cone(burst, 85f, .3f); Fx.Burst(burst, 300); Fx.Drag(burst, .25f);
        var dust = Fx.PS(root, "LightDust", Vector3.up * .2f, smokeMat, gWash, .8f, 1.4f, 5f, 11f, 2f, 2.8f, 0f, 100);
        Fx.CircleShape(dust, .6f, 0f); Fx.Burst(dust, 80); Fx.Drag(dust, .25f); Fx.SizeCurve(dust, .3f, 1f);
        // 光潮前沿溅起的光点（发射圆半径每帧跟随光潮）
        var front = Fx.PS(root, "Front", Vector3.up * .05f, moteMat, gMote, .4f, .8f, .5f, 2f, .06f, .14f, 0f, 4000);
        Fx.CircleShape(front, 1f, .02f); Fx.Rate(front, 0f); Fx.Loop(front, true);
        Fx.Vel(front, new Vector3(0f, .8f, 0f), new Vector3(0f, 2.5f, 0f));
        front.Play();

        float t = 0f; bool released = false;
        float total = chargeTime + waveTime + .4f;
        while (t < total)
        {
            t += Time.deltaTime; CastTime = t;

            // —— 法阵：展开、旋转、淡出 ——
            float rq = Fx.OutCubic(t / .5f);
            rune.localScale = new Vector3(2.4f * rq, 2.4f * rq, 1f);
            rune.Rotate(0f, 0f, (t < chargeTime ? 70f : 25f) * Time.deltaTime, Space.Self);
            float runeA = t < chargeTime + .8f ? Mathf.Min(1f, t * 3f) : Mathf.Max(0f, 1f - (t - chargeTime - .8f) / 1.2f);
            Fx.SetColor(rRune, mpb, new Color(goldColor.r, goldColor.g, goldColor.b, runeA));

            // —— 光柱：蓄力时长高，释放后变细消散 ——
            float colH = t < chargeTime ? Fx.OutCubic(t / chargeTime) * 4.6f : 4.6f + (t - chargeTime) * 4f;
            float colW = t < chargeTime ? .35f + .15f * Mathf.Sin(t * 30f) : .5f * Mathf.Max(0f, 1f - (t - chargeTime) / 1.1f);
            column.localScale = new Vector3(colW, colH, colW);
            float colA = t < chargeTime ? Mathf.Min(.9f, t * 2f) : Mathf.Max(0f, .9f - (t - chargeTime) / 1.1f);
            Fx.SetColor(rCol, mpb, new Color(lightColor.r, lightColor.g, lightColor.b, colA));

            if (t >= chargeTime && !released)
            {
                released = true;
                gather.Stop(true, ParticleSystemStopBehavior.StopEmitting);
                burst.Play(); dust.Play();
                foreach (var o in new[] { wallA, wallB, ringA, ringB, wash }) o.gameObject.SetActive(true);
            }

            if (released)
            {
                float lt = t - chargeTime, q = Mathf.Clamp01(lt / waveTime);
                float R = WaveRadius = 1f + (maxRadius - 1f) * Fx.OutCubic(q);
                float fade = q < .7f ? 1f : 1f - (q - .7f) / .3f;

                wallA.localScale = new Vector3(R, wallHeight * (1f - .56f * q), R);
                Fx.SetColor(rWA, mpb, new Color(lightColor.r, lightColor.g, lightColor.b, .75f * fade));
                float rb = Mathf.Max(.5f, R - 1.2f);
                wallB.localScale = new Vector3(rb, wallHeight * .4f * (1f - .46f * q), rb);
                Fx.SetColor(rWB, mpb, new Color(goldColor.r, goldColor.g, goldColor.b, .9f * fade));
                // 光纹按周长平铺并缓慢流动（两层反向）
                wallAMat.SetTextureScale("_BaseMap", new Vector2(Mathf.Max(1f, Mathf.Round(R * .8f)), 1f));
                wallAMat.SetTextureOffset("_BaseMap", new Vector2(t * .05f, 0f));
                wallBMat.SetTextureScale("_BaseMap", new Vector2(Mathf.Max(1f, Mathf.Round(rb * 1.1f)), 1f));
                wallBMat.SetTextureOffset("_BaseMap", new Vector2(-t * .08f, 0f));

                ringA.localScale = new Vector3(R * 2.08f, R * 2.08f, 1f);
                Fx.SetColor(rRA, mpb, new Color(lightColor.r, lightColor.g, lightColor.b, .9f * fade));
                float r2 = Mathf.Max(.5f, 1f + (maxRadius - 1f) * Fx.OutCubic(Mathf.Max(0f, lt - .18f) / waveTime));
                ringB.localScale = new Vector3(r2 * 2f, r2 * 2f, 1f);
                Fx.SetColor(rRB, mpb, new Color(goldColor.r, goldColor.g, goldColor.b, .5f * fade));
                wash.localScale = new Vector3(R * 2f, R * 2f, 1f);
                float washA = (lt < 1.2f ? .32f : Mathf.Max(0f, .32f - (lt - 1.2f) * .15f)) * Mathf.Min(1f, lt * 5f);
                Fx.SetColor(rWash, mpb, new Color(lightColor.r, lightColor.g, lightColor.b, washA));

                { var sh = front.shape; sh.radius = R; }
                Fx.Rate(front, fade > 0f ? (1800f + R * 120f) * fade : 0f);
                { var m = front.main; m.startSizeMultiplier = 1f + R / 20f; }


            }
            yield return null;
        }
        front.Stop(true, ParticleSystemStopBehavior.StopEmitting);
        foreach (var o in new[] { wallA, wallB, ringA, ringB, wash, rune, column }) o.gameObject.SetActive(false);
        IsCasting = false;
        yield return new WaitForSeconds(1.5f);   // 等粒子散尽
        Destroy(gameObject);
    }

    // ---------------- 程序化贴图 ----------------
    // 光墙：底部亮、向上渐隐，带竖向光纹；横向可平铺
    Texture2D WallTex(int w, int h)
    {
        var tex = Fx.NewTex(w, h, true); tex.wrapModeV = TextureWrapMode.Clamp;
        var col = new float[w]; var top = new float[w];
        float ox = Random.value * 100f;
        for (int x = 0; x < w; x++)
        {
            float a = x / (float)w * Mathf.PI * 2f;
            float n1 = Mathf.PerlinNoise(ox + Mathf.Cos(a) * 6f, ox + Mathf.Sin(a) * 6f);
            float n2 = Mathf.PerlinNoise(ox + 50f + Mathf.Cos(a) * 20f, ox + Mathf.Sin(a) * 20f);
            col[x] = Mathf.Clamp01(Mathf.Pow(n1 * .5f + n2 * .7f, 2f));
            top[x] = Mathf.Lerp(.35f, 1f, Mathf.PerlinNoise(ox + 90f + Mathf.Cos(a) * 9f, ox + Mathf.Sin(a) * 9f));
        }
        var px = new Color32[w * h];
        for (int y = 0; y < h; y++)
        {
            float v = y / (float)(h - 1);
            float baseA = v < .5f ? Mathf.Lerp(.55f, .12f, v / .5f) : Mathf.Lerp(.12f, 0f, (v - .5f) / .5f);
            for (int x = 0; x < w; x++)
            {
                float streak = col[x] * Mathf.Clamp01(1f - v / top[x]);
                float mask = v < .25f ? Mathf.Lerp(1f, .8f, v / .25f) : Mathf.Lerp(.8f, 0f, (v - .25f) / .75f);
                float a = Mathf.Clamp01(baseA + streak * mask);
                px[y * w + x] = new Color32(255, 255, 255, (byte)(a * 255));
            }
        }
        tex.SetPixels32(px); tex.Apply(); return tex;
    }
    Texture2D ColumnTex()
    {
        var tex = Fx.NewTex(8, 128); var px = new Color32[8 * 128];
        for (int y = 0; y < 128; y++)
        {
            float v = y / 127f, a = v < .6f ? Mathf.Lerp(1f, .5f, v / .6f) : Mathf.Lerp(.5f, 0f, (v - .6f) / .4f);
            for (int x = 0; x < 8; x++) px[y * 8 + x] = new Color32(255, 255, 255, (byte)(a * 255));
        }
        tex.SetPixels32(px); tex.Apply(); return tex;
    }
    // 法阵：多重圆环、刻度、八芒星、八个小圆、放射线
    Texture2D RuneTex(int s)
    {
        var a = new float[s * s]; float k = s / 1024f, cx = s / 2f;
        void Dot(float x, float y, float r)
        {
            int x0 = Mathf.Max(0, (int)(x - r)), x1 = Mathf.Min(s - 1, (int)(x + r + 1)), y0 = Mathf.Max(0, (int)(y - r)), y1 = Mathf.Min(s - 1, (int)(y + r + 1));
            for (int yy = y0; yy <= y1; yy++) for (int xx = x0; xx <= x1; xx++)
            {
                float d = Mathf.Sqrt((xx - x) * (xx - x) + (yy - y) * (yy - y));
                float v = Mathf.Clamp01(r - d + .5f); if (v > a[yy * s + xx]) a[yy * s + xx] = v;
            }
        }
        void Seg(Vector2 p0, Vector2 p1, float w)
        { int n = Mathf.CeilToInt(Vector2.Distance(p0, p1) / Mathf.Max(.5f, w * .4f)); for (int i = 0; i <= n; i++) { var p = Vector2.Lerp(p0, p1, i / (float)n); Dot(p.x, p.y, w * .5f); } }
        Vector2 P(float ang, float r) => new Vector2(cx + Mathf.Cos(ang) * r * k, cx + Mathf.Sin(ang) * r * k);
        void Circle(float r, float w) { int n = Mathf.CeilToInt(r * k * .9f) + 8; for (int i = 0; i < n; i++) Seg(P(i / (float)n * Mathf.PI * 2f, r), P((i + 1) / (float)n * Mathf.PI * 2f, r), w * k); }

        Circle(490f, 10f); Circle(452f, 4f); Circle(300f, 7f); Circle(268f, 3f); Circle(110f, 6f);
        for (int i = 0; i < 72; i++) { float ang = i / 72f * Mathf.PI * 2f, l = i % 6 != 0 ? 14f : 30f; Seg(P(ang, 452f), P(ang, 452f - l), (i % 6 != 0 ? 3f : 6f) * k); }
        for (int i = 0; i < 8; i++) { float a0 = i * 3f / 8f * Mathf.PI * 2f - Mathf.PI / 2f, a1 = (i + 1) * 3f / 8f * Mathf.PI * 2f - Mathf.PI / 2f; Seg(P(a0, 300f), P(a1, 300f), 6f * k); }
        for (int i = 0; i < 8; i++)
        {
            float ang = i / 8f * Mathf.PI * 2f; var c = P(ang, 376f);
            int n = 40; for (int j = 0; j < n; j++) Seg(c + new Vector2(Mathf.Cos(j / (float)n * Mathf.PI * 2f), Mathf.Sin(j / (float)n * Mathf.PI * 2f)) * 22f * k, c + new Vector2(Mathf.Cos((j + 1) / (float)n * Mathf.PI * 2f), Mathf.Sin((j + 1) / (float)n * Mathf.PI * 2f)) * 22f * k, 5f * k);
            Dot(c.x, c.y, 7f * k);
        }
        for (int i = 0; i < 12; i++) { float ang = i / 12f * Mathf.PI * 2f; Seg(P(ang, 110f), P(ang, 268f), 4f * k); }

        var tex = Fx.NewTex(s, s); var px = new Color32[s * s];
        for (int i = 0; i < px.Length; i++) px[i] = new Color32(255, 255, 255, (byte)(a[i] * 255));
        tex.SetPixels32(px); tex.Apply(); return tex;
    }

    // ================= 通用工具（每个脚本自带一份，互不依赖） =================
    sealed class VisualTools
    {
        public readonly VisualRandom Random = new VisualRandom();
        readonly System.Collections.Generic.List<Object> owned = new System.Collections.Generic.List<Object>();
        readonly string folder;
        public VisualTools(string folder) { this.folder = folder; }
        public T Own<T>(T item) where T : Object { owned.Add(item); return item; }
        Material Load(string name)
        {
            var template = Resources.Load<Material>("YuanQi/Battle/VFX/" + folder + "/" + name);
            if (template == null) throw new System.InvalidOperationException("Missing " + folder + " material: " + name);
            return new Material(template) { name = folder + " " + name + " (runtime)" };
        }
        public void Dispose() { foreach (var item in owned) if (item != null) Object.Destroy(item); owned.Clear(); }

        public static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        public readonly string Unlit = "Universal Render Pipeline/Unlit", PUnlit = "Universal Render Pipeline/Particles/Unlit", PLit = "Universal Render Pipeline/Particles/Lit";

        public Material Transparent(string shader, Texture tex, Color c)
        {
            var m = Load(shader == PUnlit ? "Particles" : "Surface");
            m.SetFloat("_Surface", 1f); m.SetFloat("_Blend", 0f);
            m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha); m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_SrcBlendAlpha", (float)BlendMode.One); m.SetFloat("_DstBlendAlpha", (float)BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_ZWrite", 0f); m.SetFloat("_Cull", 0f);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.renderQueue = (int)RenderQueue.Transparent;
            if (tex) m.SetTexture("_BaseMap", tex);
            m.SetColor(BaseColor, c);
            return Own(m);
        }
        public Material Opaque(Color c) { var m = Load("Opaque"); m.SetColor(BaseColor, c); return Own(m); }

        public Color C(float r, float g, float b, float a = 1f) => new Color(r, g, b, a);
        public Gradient G(Color[] cols, float[] ct, float[] alphas, float[] at)
        {
            var ck = new GradientColorKey[cols.Length]; for (int i = 0; i < cols.Length; i++) ck[i] = new GradientColorKey(cols[i], ct[i]);
            var ak = new GradientAlphaKey[alphas.Length]; for (int i = 0; i < alphas.Length; i++) ak[i] = new GradientAlphaKey(alphas[i], at[i]);
            var g = new Gradient(); g.SetKeys(ck, ak); return g;
        }

        public ParticleSystem PS(Transform parent, string name, Vector3 localPos, Material mat, Gradient grad,
            float lifeMin, float lifeMax, float speedMin, float speedMax, float sizeMin, float sizeMax, float gravity, int max)
        {
            var go = new GameObject(name); go.transform.SetParent(parent, false); go.transform.localPosition = localPos;
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            ps.useAutoRandomSeed = false; ps.randomSeed = (uint)Random.Range(1f, 10000000f);
            var m = ps.main;
            m.playOnAwake = false; m.loop = false; m.duration = 1f;
            m.startLifetime = new ParticleSystem.MinMaxCurve(lifeMin, lifeMax);
            m.startSpeed = new ParticleSystem.MinMaxCurve(speedMin, speedMax);
            m.startSize = new ParticleSystem.MinMaxCurve(sizeMin, sizeMax);
            m.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            m.gravityModifier = gravity; m.simulationSpace = ParticleSystemSimulationSpace.World; m.maxParticles = max;
            var em = ps.emission; em.rateOverTime = 0f;
            var col = ps.colorOverLifetime; col.enabled = true; col.color = new ParticleSystem.MinMaxGradient(grad);
            var pr = ps.GetComponent<ParticleSystemRenderer>(); pr.sharedMaterial = mat; pr.shadowCastingMode = ShadowCastingMode.Off;
            return ps;
        }
        public void Burst(ParticleSystem ps, int n) { var em = ps.emission; em.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)n) }); }
        public void Rate(ParticleSystem ps, float r) { var em = ps.emission; em.rateOverTime = r; }
        public void Loop(ParticleSystem ps, bool l) { var m = ps.main; m.loop = l; }
        public void Cone(ParticleSystem ps, float angle, float radius)
        { var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Cone; sh.angle = angle; sh.radius = Mathf.Max(.0001f, radius); sh.rotation = new Vector3(-90f, 0f, 0f); }
        public void SphereShape(ParticleSystem ps, float radius, float thickness = 1f)
        { var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Sphere; sh.radius = Mathf.Max(.0001f, radius); sh.radiusThickness = thickness; }
        public void CircleShape(ParticleSystem ps, float radius, float thickness)
        { var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Circle; sh.radius = Mathf.Max(.0001f, radius); sh.radiusThickness = thickness; sh.rotation = new Vector3(90f, 0f, 0f); }
        public void Drag(ParticleSystem ps, float dampen) { var l = ps.limitVelocityOverLifetime; l.enabled = true; l.limit = 0f; l.dampen = dampen; }
        public void SizeCurve(ParticleSystem ps, float from, float to)
        { var s = ps.sizeOverLifetime; s.enabled = true; s.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, from, 0f, (to - from) * 2f), new Keyframe(1f, to, 0f, 0f))); }
        public void Vel(ParticleSystem ps, Vector3 min, Vector3 max)
        {
            var v = ps.velocityOverLifetime; v.enabled = true; v.space = ParticleSystemSimulationSpace.World;
            v.x = new ParticleSystem.MinMaxCurve(min.x, max.x); v.y = new ParticleSystem.MinMaxCurve(min.y, max.y); v.z = new ParticleSystem.MinMaxCurve(min.z, max.z);
        }
        public void Floor(ParticleSystem ps, Transform plane, float bounce)
        {
            var c = ps.collision; c.enabled = true; c.type = ParticleSystemCollisionType.Planes;
            c.SetPlane(0, plane); c.bounce = bounce; c.dampen = .5f; c.lifetimeLoss = 0f; c.radiusScale = .5f;
        }
        public void Stretch(ParticleSystem ps, float velScale, float lenScale)
        { var pr = ps.GetComponent<ParticleSystemRenderer>(); pr.renderMode = ParticleSystemRenderMode.Stretch; pr.velocityScale = velScale; pr.lengthScale = lenScale; }
        public void MeshParticles(ParticleSystem ps, Mesh mesh)
        {
            var m = ps.main; m.startRotation3D = true;
            m.startRotationX = m.startRotationY = m.startRotationZ = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            var rot = ps.rotationOverLifetime; rot.enabled = true; rot.separateAxes = true;
            rot.x = rot.y = rot.z = new ParticleSystem.MinMaxCurve(-10f, 10f);
            var pr = ps.GetComponent<ParticleSystemRenderer>(); pr.renderMode = ParticleSystemRenderMode.Mesh; pr.mesh = mesh; pr.alignment = ParticleSystemRenderSpace.World;
        }

        public Transform Obj(Transform parent, string name, Mesh mesh, Material mat)
        {
            var go = new GameObject(name); go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>(); mr.sharedMaterial = mat; mr.shadowCastingMode = ShadowCastingMode.Off; mr.receiveShadows = false;
            return go.transform;
        }
        public Transform Quad(Transform parent, Material mat, float y)
        {
            var t = Obj(parent, "Decal", QuadMesh(), mat);
            t.localPosition = Vector3.up * y; t.localRotation = Quaternion.Euler(90f, 0f, 0f); return t;
        }
        Mesh quad;
        public Mesh QuadMesh()
        {
            if (quad) return quad;
            quad = new Mesh { name = "Quad",
                vertices = new[] { new Vector3(-.5f, -.5f), new Vector3(.5f, -.5f), new Vector3(-.5f, .5f), new Vector3(.5f, .5f) },
                uv = new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 1), new Vector2(1, 1) },
                triangles = new[] { 0, 2, 1, 2, 3, 1 } };
            quad.RecalculateNormals(); quad.RecalculateBounds(); return Own(quad);
        }
        Mesh sphere;
        public Mesh SphereMesh()
        {
            if (sphere) return sphere;
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere); sphere = Own(Object.Instantiate(go.GetComponent<MeshFilter>().sharedMesh)); Object.Destroy(go);
            return sphere;
        }
        // 开口圆柱：半径 1，底在 y=0、顶在 y=1；uv.x 绕圈，uv.y 沿高度
        public Mesh Cylinder(int seg)
        {
            var v = new Vector3[(seg + 1) * 2]; var uv = new Vector2[v.Length]; var t = new int[seg * 6];
            for (int i = 0; i <= seg; i++)
            {
                float a = i / (float)seg * Mathf.PI * 2f; var p = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                v[i * 2] = p; v[i * 2 + 1] = p + Vector3.up; uv[i * 2] = new Vector2(i / (float)seg, 0f); uv[i * 2 + 1] = new Vector2(i / (float)seg, 1f);
                if (i < seg) { int k = i * 6, b = i * 2; t[k] = b; t[k + 1] = b + 1; t[k + 2] = b + 2; t[k + 3] = b + 1; t[k + 4] = b + 3; t[k + 5] = b + 2; }
            }
            var m = new Mesh { name = "Cylinder", vertices = v, uv = uv, triangles = t }; m.RecalculateNormals();
            m.bounds = new Bounds(Vector3.up * .5f, new Vector3(2f, 1f, 2f)); return Own(m);
        }
        public Mesh ShardMesh()
        {
            Vector3[] p = { new Vector3(0, .9f, 0), new Vector3(-.4f, -.3f, .35f), new Vector3(.45f, -.25f, .3f), new Vector3(0, -.35f, -.5f) };
            int[] f = { 0, 1, 2, 0, 2, 3, 0, 3, 1, 1, 3, 2 };
            var v = new Vector3[12]; var t = new int[12];
            for (int i = 0; i < 12; i++) { v[i] = p[f[i]] * .5f; t[i] = i; }
            var m = new Mesh { name = "Shard", vertices = v, triangles = t }; m.RecalculateNormals(); return Own(m);
        }
        public LineRenderer Line(Transform parent, string name, Material mat, bool world = false)
        {
            var go = new GameObject(name); go.transform.SetParent(parent, false);
            var lr = go.AddComponent<LineRenderer>();
            lr.useWorldSpace = world; lr.sharedMaterial = mat; lr.numCapVertices = 2; lr.numCornerVertices = 1;
            lr.alignment = LineAlignment.View; lr.shadowCastingMode = ShadowCastingMode.Off; lr.receiveShadows = false;
            lr.positionCount = 0; return lr;
        }
        public void LineColor(LineRenderer lr, Color c)
        {
            var g = new Gradient(); g.SetKeys(new[] { new GradientColorKey(c, 0f), new GradientColorKey(c, 1f) }, new[] { new GradientAlphaKey(c.a, 0f), new GradientAlphaKey(c.a, 1f) });
            lr.colorGradient = g;
        }
        public void SetColor(Renderer r, MaterialPropertyBlock mpb, Color c) { r.GetPropertyBlock(mpb); mpb.SetColor(BaseColor, c); r.SetPropertyBlock(mpb); }

        // ---- 程序化贴图 ----
        public Texture2D NewTex(int w, int h, bool repeat = false) => Own(new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = repeat ? TextureWrapMode.Repeat : TextureWrapMode.Clamp });
        public Texture2D Radial(int s, System.Func<float, float> alphaOfDist)
        {
            var tex = NewTex(s, s); var px = new Color32[s * s];
            for (int y = 0; y < s; y++) for (int x = 0; x < s; x++)
            {
                float d = new Vector2(x - s / 2f + .5f, y - s / 2f + .5f).magnitude / (s / 2f);
                px[y * s + x] = new Color32(255, 255, 255, (byte)(Mathf.Clamp01(alphaOfDist(d)) * 255));
            }
            tex.SetPixels32(px); tex.Apply(); return tex;
        }
        public Texture2D Dot() => Radial(32, d => 1f - d * d);
        public Texture2D Soft() => Radial(64, d => Mathf.SmoothStep(1f, 0f, d));
        public Texture2D Ring() => Radial(256, d => { float a = d < .6f || d > 1f ? 0f : d < .86f ? Mathf.InverseLerp(.6f, .86f, d) : Mathf.InverseLerp(1f, .86f, d); return a * a; });
        public Texture2D Blob(int s)
        {
            var tex = NewTex(s, s); var px = new Color32[s * s];
            float ox = Random.value * 100f, oy = Random.value * 100f;
            for (int y = 0; y < s; y++) for (int x = 0; x < s; x++)
            {
                Vector2 p = new Vector2(x - s / 2f, y - s / 2f) / (s / 2f);
                float n = Mathf.PerlinNoise(ox + x * .06f, oy + y * .06f) * .6f + Mathf.PerlinNoise(ox + x * .15f, oy + y * .15f) * .4f;
                px[y * s + x] = new Color32(255, 255, 255, (byte)(Mathf.SmoothStep(1f, 0f, Mathf.Clamp01(p.magnitude + (n - .5f) * .5f)) * 255));
            }
            tex.SetPixels32(px); tex.Apply(); return tex;
        }
        // 沿 v 方向拉长的噪声条纹（可平铺），用于射线 / 光墙滚动
        public Texture2D Streaks(int w, int h, float lo, float hi, bool fadeTop)
        {
            var tex = NewTex(w, h, true); var px = new Color32[w * h];
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++)
            {
                float u = x / (float)w, v = y / (float)h;
                float n = Mathf.PerlinNoise(Mathf.Sin(u * Mathf.PI * 2f) * 2f + 10f, v * 6f) * .6f + Mathf.PerlinNoise(Mathf.Cos(u * Mathf.PI * 2f) * 4f + 30f, v * 14f) * .4f;
                float a = Mathf.Lerp(lo, hi, n);
                if (fadeTop) a *= 1f - v;
                px[y * w + x] = new Color32(255, 255, 255, (byte)(Mathf.Clamp01(a) * 255));
            }
            tex.SetPixels32(px); tex.Apply(); return tex;
        }

        public float OutExpo(float t) => t >= 1f ? 1f : 1f - Mathf.Pow(2f, -10f * t);
        public float OutCubic(float t) { t = Mathf.Clamp01(t); return 1f - (1f - t) * (1f - t) * (1f - t); }
        public float InOutCubic(float t) { t = Mathf.Clamp01(t); return t < .5f ? 4f * t * t * t : 1f - Mathf.Pow(-2f * t + 2f, 3f) / 2f; }
    }

    // 运行时噪声扰动的球面（CPU 顶点变形，代替自定义 Shader）
    sealed class WobbleSphere
    {
        public readonly Transform tr; readonly Mesh mesh; readonly Vector3[] baseV, v; readonly float amount, freq, seed;
        readonly VisualTools Fx; readonly VisualRandom Random;
        public WobbleSphere(VisualTools tools, Transform parent, string name, Material mat, float amount, float freq)
        {
            Fx = tools; Random = tools.Random;
            var src = Fx.SphereMesh(); mesh = Fx.Own(Object.Instantiate(src)); mesh.name = name;
            baseV = src.vertices; v = new Vector3[baseV.Length];
            this.amount = amount; this.freq = freq; seed = Random.value * 100f;
            tr = Fx.Obj(parent, name, mesh, mat);
        }
        public void Update(float t)
        {
            for (int i = 0; i < baseV.Length; i++)
            {
                var p = baseV[i];
                float n = Mathf.PerlinNoise(seed + p.x * freq + t * 1.3f, p.y * freq + p.z * freq * .7f - t);
                v[i] = p * (1f + (n - .5f) * amount);
            }
            mesh.vertices = v; mesh.RecalculateBounds();
        }
    }

    sealed class VisualRandom
    {
        readonly System.Random random = new System.Random();
        public float value => (float)random.NextDouble();
        public float Range(float min, float max) => Mathf.Lerp(min, max, value);
        public Vector3 onUnitSphere { get { float y = Range(-1f, 1f), a = Range(0f, Mathf.PI * 2f), r = Mathf.Sqrt(1f - y*y); return new Vector3(r*Mathf.Cos(a), y, r*Mathf.Sin(a)); } }
        public Quaternion rotation => Quaternion.LookRotation(onUnitSphere, onUnitSphere);
    }
}

}
