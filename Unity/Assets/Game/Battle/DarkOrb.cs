// Adapted from user source; original bytes preserved in Reference/VFX. Visual-only, instance-owned.
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace YuanQi3D.Battle
{
public sealed class DarkOrb : MonoBehaviour
{
    readonly VisualTools Fx = new VisualTools("DarkOrb");
    VisualRandom Random => Fx.Random;
    public Vector3 WorldPoint { get; private set; }
    public const float StruggleDuration = .45f, Lifetime = 2.65f;
    public float DeathTime { get; private set; }
    public bool HasShattered { get; private set; }
    bool anchored;
    bool pending;
    public bool IsPending => pending;
    public static DarkOrb Spawn(Transform owner, Vector3 point)
    {
        var go = new GameObject("DarkOrb purification"); go.transform.SetParent(owner, false); go.transform.position = point;
        var effect = go.AddComponent<DarkOrb>(); effect.WorldPoint = point; effect.home = point; effect.anchored = true;
        effect.grow = 1f; effect.Pose(effect.diameter, 0f); return effect;
    }
    void LateUpdate() { if (anchored) transform.SetPositionAndRotation(WorldPoint, Quaternion.identity); }
    void OnDestroy() { Fx.Dispose(); }


    [Tooltip("直径（米），两个手掌约 0.4")]
    public float diameter = 0.4f;
    public float bobAmount = 0.08f;
    [Tooltip("出生时由小变大的时长")]
    public float spawnGrowTime = 0.7f;

    public bool IsDying { get; private set; }

    Material coreMatS, shellAMatS, shellBMatS, lineMatS, crackMatS, wispMatS, smokeMatS, shaftMatS, popMatS;
    Mesh cylMesh, shardMesh;
    Gradient gWisp, gSmoke, gShard, gMote, gSpark;

    Transform visual, core;
    WobbleSphere shellA, shellB;
    LineRenderer[] rings; Vector3[] ringSpin;
    Transform[] cracks;
    ParticleSystem wisps;
    Renderer coreR, shellAR, shellBR;
    MaterialPropertyBlock mpb;
    Vector3 home; float t, phase, grow;

    void InitVisual()
    {
        if (coreMatS) return;
        coreMatS   = Fx.Opaque(Color.black);
        shellAMatS = Fx.Transparent(Fx.Unlit, null, Fx.C(.12f, .04f, .18f, .85f));
        shellBMatS = Fx.Transparent(Fx.Unlit, null, Fx.C(.2f, .08f, .3f, .35f));
        lineMatS   = Fx.Transparent(Fx.PUnlit, Texture2D.whiteTexture, Color.white);
        crackMatS  = Fx.Transparent(Fx.Unlit, null, Fx.C(1f, .96f, .81f, 1f));
        wispMatS   = Fx.Transparent(Fx.PUnlit, Fx.Dot(), Color.white);
        smokeMatS  = Fx.Transparent(Fx.PUnlit, Fx.Blob(128), Color.white);
        shaftMatS  = Fx.Transparent(Fx.Unlit, ColumnTex(), Fx.C(1f, .97f, .88f, 1f));
        popMatS    = Fx.Transparent(Fx.Unlit, Fx.Ring(), Fx.C(1f, .93f, .75f, 1f));
        cylMesh = Fx.Cylinder(16); shardMesh = Fx.ShardMesh();
        gWisp  = Fx.G(new[] { Fx.C(.12f, .06f, .2f), Fx.C(.02f, .01f, .04f) }, new[] { 0f, 1f }, new[] { 0f, .75f, 0f }, new[] { 0f, .3f, 1f });
        gSmoke = Fx.G(new[] { Fx.C(.08f, .04f, .12f), Fx.C(.55f, .46f, .58f), Fx.C(1f, .95f, .8f) }, new[] { 0f, .35f, 1f }, new[] { .75f, .55f, 0f }, new[] { 0f, .35f, 1f });
        gShard = Fx.G(new[] { Fx.C(.1f, .05f, .15f), Fx.C(.95f, .85f, .6f), Fx.C(1f, .95f, .8f) }, new[] { 0f, .45f, 1f }, new[] { 1f, 1f, 0f }, new[] { 0f, .7f, 1f });
        gMote  = Fx.G(new[] { Fx.C(1f, 1f, .9f), Fx.C(1f, .95f, .72f), Fx.C(1f, .85f, .45f) }, new[] { 0f, .15f, 1f }, new[] { 0f, 1f, 0f }, new[] { 0f, .15f, 1f });
        gSpark = Fx.G(new[] { Fx.C(1f, 1f, 1f), Fx.C(1f, .92f, .6f), Fx.C(1f, .8f, .4f) }, new[] { 0f, .4f, 1f }, new[] { 1f, 1f, 0f }, new[] { 0f, .6f, 1f });
    }

    void Awake()
    {
        InitVisual();
        mpb = new MaterialPropertyBlock();
        phase = Random.value * 6f;
        visual = new GameObject("Visual").transform; visual.SetParent(transform, false);
        core = Fx.Obj(visual, "Core", Fx.SphereMesh(), coreMatS);
        shellA = new WobbleSphere(Fx, visual, "ShellA", shellAMatS, .25f, 3f);
        shellB = new WobbleSphere(Fx, visual, "ShellB", shellBMatS, .5f, 2f);
        coreR = core.GetComponent<Renderer>(); shellAR = shellA.tr.GetComponent<Renderer>(); shellBR = shellB.tr.GetComponent<Renderer>();

        rings = new LineRenderer[2]; ringSpin = new Vector3[2];
        for (int i = 0; i < 2; i++)
        {
            rings[i] = Fx.Line(visual, "Ring" + i, lineMatS); rings[i].loop = true; rings[i].positionCount = 48;
            for (int k = 0; k < 48; k++) { float a = k / 48f * Mathf.PI * 2f; rings[i].SetPosition(k, new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a))); }
            rings[i].transform.localRotation = Random.rotation;
            ringSpin[i] = new Vector3(Random.Range(-120f, 120f), Random.Range(90f, 170f), Random.Range(-60f, 60f));
            Fx.LineColor(rings[i], Fx.C(.05f, .02f, .07f, .8f));
        }
        // 净化时从内部裂出的光纹（细圆柱，随机方向）
        cracks = new Transform[9];
        for (int i = 0; i < cracks.Length; i++)
        {
            cracks[i] = Fx.Obj(visual, "Crack" + i, cylMesh, crackMatS);
            cracks[i].localRotation = Quaternion.FromToRotation(Vector3.up, Random.onUnitSphere);
            cracks[i].gameObject.SetActive(false);
        }
        // 待机：周围缓慢吸入的黑雾丝
        wisps = Fx.PS(transform, "Wisps", Vector3.zero, wispMatS, gWisp, .5f, .5f, -1.2f, -.9f, .04f, .07f, 0f, 80);
        Fx.SphereShape(wisps, diameter * 1.4f, 0f); Fx.Rate(wisps, 30f); Fx.Loop(wisps, true);
        { var m = wisps.main; m.simulationSpace = ParticleSystemSimulationSpace.Local; }
        wisps.Play();
    }



    void Update()
    {
        if (IsDying || pending) return;
        t += Time.deltaTime;
        grow = Mathf.Min(1f, grow + Time.deltaTime / Mathf.Max(.01f, spawnGrowTime));
        float s = diameter * Fx.OutCubic(grow) * (1f + Mathf.Sin(t * 7f + phase) * .04f);
        if (anchored) transform.SetPositionAndRotation(WorldPoint, Quaternion.identity);
        else transform.position = home;
        visual.localPosition = Vector3.up * Mathf.Sin(t * 1.6f + phase) * bobAmount;
        Pose(s, t);
    }

    void Pose(float s, float time)
    {
        core.localScale = Vector3.one * s * .82f;
        shellA.tr.localScale = Vector3.one * s;
        shellB.tr.localScale = Vector3.one * s * 1.22f;
        shellA.Update(time); shellB.Update(time);
        for (int i = 0; i < rings.Length; i++)
        {
            rings[i].transform.localScale = Vector3.one * s * .5f * (1.5f + i * .3f);
            rings[i].transform.Rotate(ringSpin[i] * Time.deltaTime, Space.Self);
            rings[i].widthMultiplier = .01f + s * .03f;
        }
    }

    /// <summary>被光明杀死：挣扎 → 内核被照亮、裂出光纹 → 碎裂净化成光点升空，然后销毁。</summary>
    public void HideUntilPurification()
    {
        pending = true;
        visual.gameObject.SetActive(false);
        wisps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
    }

    public void Purify(Vector3 point)
    {
        if (IsDying) return;
        WorldPoint = point; home = point;
        transform.SetPositionAndRotation(point, Quaternion.identity);
        pending = false; visual.gameObject.SetActive(true);
        Purify();
    }

    public void Purify()
    {
        if (IsDying) return;
        IsDying = true;
        StartCoroutine(DeathRoutine());
    }

    IEnumerator DeathRoutine()
    {
        const float Struggle = StruggleDuration;
        float baseS = diameter * Fx.OutCubic(grow);
        Vector3 c = transform.position;
        wisps.Stop(true, ParticleSystemStopBehavior.StopEmitting);

        var sparks = Fx.PS(transform, "Sparks", Vector3.zero, wispMatS, gSpark, .3f, .5f, .4f, 1.2f, .04f, .07f, 0f, 120);
        Fx.SphereShape(sparks, baseS * .5f, 0f); Fx.Rate(sparks, 0f); Fx.Loop(sparks, true); Fx.Drag(sparks, .1f);
        sparks.Play();

        // 1) 挣扎：剧烈抖动、外壳忽胀忽缩，内核由黑被照成金白，光纹一根根从内部裂出
        float k = 0f;
        while (k < Struggle)
        {
            k += Time.deltaTime; DeathTime = k; float q = Mathf.Clamp01(k / Struggle);
            visual.localPosition = Random.onUnitSphere * .035f * q;
            float s = baseS * (1f + Mathf.Sin(k * 60f) * .12f * q + q * .15f);
            Pose(s, t + k);
            Fx.SetColor(coreR, mpb, new Color(q * q, q * q * .93f, q * q * .75f, 1f));
            Fx.SetColor(shellAR, mpb, Fx.C(.12f, .04f, .18f, .85f * (1f - q * .6f)));
            Fx.SetColor(shellBR, mpb, Fx.C(.2f, .08f, .3f, .35f * (1f - q)));
            for (int i = 0; i < cracks.Length; i++)
            {
                float qi = Mathf.Max(0f, (q - i * .06f) / (1f - i * .06f));
                cracks[i].gameObject.SetActive(qi > 0f);
                float w = (.012f + .02f * qi) / Mathf.Max(.001f, visual.lossyScale.x);
                cracks[i].localScale = new Vector3(w, baseS * .5f * (.5f + 1.6f * qi), w);
            }
            Fx.Rate(sparks, 160f * q);
            yield return null;
        }
        transform.position = c;
        sparks.Stop(true, ParticleSystemStopBehavior.StopEmitting);
        visual.gameObject.SetActive(false);

        // 2) 碎裂净化：黑色碎片炸开并被照成金白，黑雾翻成淡金烟，光点升空，一道光柱 + 一圈光环
        HasShattered = true;
        var shards = Fx.PS(transform, "Shards", Vector3.zero, wispMatS, gShard, .5f, .9f, 1.5f, 4.5f, .03f, .07f, .25f, 80);
        Fx.MeshParticles(shards, shardMesh); Fx.SphereShape(shards, baseS * .25f, 0f); Fx.Burst(shards, 60); Fx.Drag(shards, .12f);
        shards.GetComponent<ParticleSystemRenderer>().sharedMaterial = Fx.Transparent(Fx.PUnlit, Texture2D.whiteTexture, Color.white);
        var smoke = Fx.PS(transform, "PurifiedSmoke", Vector3.zero, smokeMatS, gSmoke, .8f, 1.4f, .5f, 1.6f, .3f, .5f, -.04f, 60);
        Fx.SphereShape(smoke, baseS * .3f, 0f); Fx.Burst(smoke, 50); Fx.SizeCurve(smoke, .4f, 1f); Fx.Drag(smoke, .2f);
        var motes = Fx.PS(transform, "Motes", Vector3.zero, wispMatS, gMote, 1f, 1.8f, .3f, .9f, .05f, .1f, -.03f, 80);
        Fx.SphereShape(motes, baseS * .5f, 0f); Fx.Burst(motes, 60); Fx.Vel(motes, new Vector3(0f, .8f, 0f), new Vector3(0f, 2.4f, 0f)); Fx.Drag(motes, .05f);
        shards.Play(); smoke.Play(); motes.Play();

        var shaft = Fx.Obj(transform, "Shaft", cylMesh, shaftMatS);
        shaft.position = new Vector3(c.x, c.y - 1.5f, c.z);
        var pop = Fx.Obj(transform, "Pop", Fx.QuadMesh(), popMatS);
        Renderer shaftR = shaft.GetComponent<Renderer>(), popR = pop.GetComponent<Renderer>();

        float d = 0f;
        while (d < 1.2f)
        {
            d += Time.deltaTime; DeathTime = Struggle + d; float q = d / 1.2f;
            float w = .35f * (1f - Fx.OutCubic(q));
            shaft.localScale = new Vector3(w, 3.5f + q * 2f, w);
            Fx.SetColor(shaftR, mpb, Fx.C(1f, .97f, .88f, Mathf.Max(0f, 1f - q)));
            float ps = .3f + Fx.OutExpo(Mathf.Min(1f, q * 2f)) * 2.2f;
            pop.localScale = new Vector3(ps, ps, 1f);
            pop.rotation = Quaternion.Euler(90f, 0f, 0f);
            Fx.SetColor(popR, mpb, Fx.C(1f, .93f, .75f, Mathf.Max(0f, 1f - q * 2f)));
            yield return null;
        }
        shaft.gameObject.SetActive(false); pop.gameObject.SetActive(false);
        yield return new WaitForSeconds(1f);   // 等光点散尽
        Destroy(gameObject);
    }

    Texture2D ColumnTex()
    {
        var tex = Fx.NewTex(8, 128); var px = new Color32[8 * 128];
        for (int y = 0; y < 128; y++)
        {
            float v = y / 127f;
            float a = v < .6f ? Mathf.Lerp(1f, .5f, v / .6f) : Mathf.Lerp(.5f, 0f, (v - .6f) / .4f);
            a *= Mathf.Clamp01(v * 8f);  // 底端也稍微淡入
            for (int x = 0; x < 8; x++) px[y * 8 + x] = new Color32(255, 255, 255, (byte)(a * 255));
        }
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
