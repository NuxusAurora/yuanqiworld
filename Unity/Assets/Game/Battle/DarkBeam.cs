using System.Collections;
using UnityEngine;
using UnityEngine.Rendering;

namespace YuanQi3D.Battle
{
// Adapted from the supplied DarkBeam.cs; original preserved byte-for-byte in Reference/VFX.
public sealed class DarkBeam : MonoBehaviour
{
    [Header("黑球")]
    [Tooltip("最终直径（米），两个手掌约 0.4")]
    public float orbDiameter = 0.4f;
    public float growTime = 2.2f;
    public float holdTime = 0.35f;

    [Header("射线")]
    public float beamTime = 1.6f;
    [Tooltip("射线粗细相对黑球直径")]
    public float beamWidthRatio = 0.55f;
    public Color beamColor = new Color(.16f, .06f, .25f, 1f);


    Material coreMat, shellAMat, shellBMat, ringMat, beamCoreMat, beamMidMat, beamOutMat, spiralMat, smokeMat, wispMat, stainMat;
    Mesh cylMesh, shardMesh;
    Gradient gWisp, gSmoke, gShard;
    MaterialPropertyBlock mpb;
    float scroll, preparationAge, useAge;
    bool usingEffect, emitRay, showImpact;
    readonly Fx fx = new Fx();
    Transform fxRoot, beamRoot, impactRoot, groundRoot;

    public const float GrowTime = 2.2f, HoldTime = .35f, BeamTime = 1.6f, TravelTime = .14f;
    public const float MaximumUseDuration = GrowTime + HoldTime + BeamTime + 1.8f;
    public bool IsPreparing => !usingEffect;
    public bool IsUsing => usingEffect;
    public bool HasArrived { get; private set; }
    public bool HasImpacted { get; private set; }
    public bool HasReleased { get; private set; }
    public float PreparationProgress => Mathf.Clamp01(preparationAge / growTime);
    public float ReleaseDelay => Mathf.Max(0f, growTime - preparationAge) + holdTime;
    public float PlannedUseDuration => ReleaseDelay + beamTime + 1.8f;
    public float UseAge => useAge;
    public float BeamProgress { get; private set; }
    public Vector3 AimPoint { get; private set; }
    public Vector3 GroundPoint { get; private set; }
    public Vector3 Origin => transform.position;
    public Transform Orb { get; private set; }

    bool useUnscaledTime;
    float FrameDelta => useUnscaledTime ? Time.unscaledDeltaTime : Time.deltaTime;

    public static DarkBeam Spawn(Transform owner, bool unscaledTime = false)
    {
        var go = new GameObject("DarkBeam"); go.transform.SetParent(owner, false);
        var effect = go.AddComponent<DarkBeam>(); effect.useUnscaledTime = unscaledTime;
        effect.StartCoroutine(effect.Routine());
        return effect;
    }

    public void BeginUse(Vector3 target, Vector3 ground, bool ray, bool impact)
    {
        if (usingEffect) return;
        AimPoint = target; GroundPoint = ground; emitRay = ray; showImpact = impact;
        usingEffect = true;
    }

    public void UpdateAnchors()
    {
        if (fxRoot != null) fxRoot.SetPositionAndRotation(Origin, Quaternion.identity);
        if (beamRoot != null && usingEffect)
            beamRoot.rotation = Quaternion.FromToRotation(Vector3.up, (AimPoint - Origin).normalized);
        if (impactRoot != null && usingEffect) impactRoot.SetPositionAndRotation(AimPoint, Quaternion.identity);
        if (groundRoot != null && usingEffect) groundRoot.SetPositionAndRotation(GroundPoint, Quaternion.identity);
    }
    void LateUpdate() => UpdateAnchors();
    void Update() { scroll += FrameDelta; if (usingEffect) useAge += FrameDelta; }
    void OnDestroy() => fx.Dispose();

    void Awake()
    {
        mpb = new MaterialPropertyBlock();
        cylMesh = fx.Cylinder(32); shardMesh = fx.ShardMesh();
        coreMat   = fx.Opaque(Color.black);
        shellAMat = fx.Transparent(fx.Unlit, null, fx.C(.12f, .04f, .18f, .85f));
        shellBMat = fx.Transparent(fx.Unlit, null, fx.C(.2f, .08f, .3f, .35f));
        ringMat   = fx.Transparent(fx.PUnlit, Texture2D.whiteTexture, Color.white);
        spiralMat = ringMat;
        var streak = fx.Streaks(64, 256, .35f, 1f, false);
        beamCoreMat = fx.Transparent(fx.Unlit, streak, fx.C(0f, 0f, 0f, 1f));
        beamMidMat  = fx.Transparent(fx.Unlit, streak, new Color(beamColor.r, beamColor.g, beamColor.b, .75f));
        beamOutMat  = fx.Transparent(fx.Unlit, fx.Streaks(64, 256, 0f, .8f, false), new Color(beamColor.r * 1.4f, beamColor.g * 1.4f, beamColor.b * 1.4f, .3f));
        smokeMat = fx.Transparent(fx.PUnlit, fx.Blob(128), Color.white);
        wispMat  = fx.Transparent(fx.PUnlit, fx.Dot(), Color.white);
        stainMat = fx.Transparent(fx.Unlit, StainTex(512), Color.white);

        gWisp  = fx.G(new[] { fx.C(.12f, .06f, .2f), fx.C(.1f, .04f, .16f), fx.C(.02f, .01f, .04f) }, new[] { 0f, .3f, 1f }, new[] { 0f, .75f, .9f }, new[] { 0f, .3f, 1f });
        gSmoke = fx.G(new[] { fx.C(.05f, .03f, .08f), fx.C(.08f, .05f, .12f), fx.C(.2f, .18f, .24f) }, new[] { 0f, .3f, 1f }, new[] { 0f, .7f, .4f, 0f }, new[] { 0f, .15f, .7f, 1f });
        gShard = fx.G(new[] { fx.C(.25f, .1f, .4f), fx.C(.06f, .03f, .1f), fx.C(.02f, .02f, .03f) }, new[] { 0f, .4f, 1f }, new[] { 1f, 1f, 0f }, new[] { 0f, .8f, 1f });
    }

    IEnumerator Routine()
    {
        float R = orbDiameter * .5f;
        Vector3 origin = transform.position;
        Vector3 dir = Vector3.forward; float len = 0f;
        float tFire = growTime + holdTime, tEnd = tFire + beamTime + .6f;

        var root = fxRoot = new GameObject("DarkBeam_FX").transform; root.SetParent(transform, false); root.position = origin; root.rotation = Quaternion.identity;

        // 1) 黑球：纯黑内核 + 两层噪声扰动外壳 + 环绕暗环
        var orb = Orb = new GameObject("Orb").transform; orb.SetParent(root, false);
        var core = fx.Obj(orb, "Core", fx.SphereMesh(), coreMat);
        var shellA = new WobbleSphere(fx, orb, "ShellA", shellAMat, .25f, 3f);
        var shellB = new WobbleSphere(fx, orb, "ShellB", shellBMat, .5f, 2f);
        var rings = new LineRenderer[3]; var ringSpin = new Vector3[3];
        for (int i = 0; i < 3; i++)
        {
            rings[i] = fx.Line(orb, "Ring" + i, ringMat); rings[i].loop = true; rings[i].positionCount = 64;
            for (int k = 0; k < 64; k++) { float a = k / 64f * Mathf.PI * 2f; rings[i].SetPosition(k, new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a))); }
            rings[i].transform.localRotation = fx.Rotation; ringSpin[i] = new Vector3(fx.Range(-120f, 120f), fx.Range(90f, 170f), fx.Range(-60f, 60f));
        }

        // 汇聚的黑雾丝（球形发射，负速度 = 向内吸）
        var wisps = fx.PS(root, "Wisps", Vector3.zero, wispMat, gWisp, .35f, .6f, -2.6f, -1.6f, .05f, .09f, 0f, 600);
        fx.SphereShape(wisps, 1f, 0f); fx.Rate(wisps, 240f); fx.Loop(wisps, true); fx.SizeCurve(wisps, 1f, .2f);
        wisps.Play();

        // 2) 射线：纯黑芯 + 暗紫噪声中层 + 薄雾外层 + 两条螺旋暗丝
        var beam = beamRoot = new GameObject("Beam").transform; beam.SetParent(root, false);
        beam.rotation = Quaternion.FromToRotation(Vector3.up, dir);
        var bCore = fx.Obj(beam, "Core", cylMesh, beamCoreMat);
        var bMid  = fx.Obj(beam, "Mid", cylMesh, beamMidMat);
        var bOut  = fx.Obj(beam, "Outer", cylMesh, beamOutMat);
        var spirals = new LineRenderer[2];
        for (int i = 0; i < 2; i++)
        {
            spirals[i] = fx.Line(beam, "Spiral" + i, spiralMat); spirals[i].alignment = LineAlignment.View;
            fx.LineColor(spirals[i], fx.C(.07f, .03f, .1f, .85f));
        }
        beam.gameObject.SetActive(false);

        var trailSmoke = fx.PS(root, "BeamSmoke", Vector3.zero, smokeMat, gSmoke, .6f, 1.2f, .2f, .6f, .25f, .45f, -.02f, 800);
        { var sh = trailSmoke.shape; sh.shapeType = ParticleSystemShapeType.Box; fx.Rate(trailSmoke, 0f); fx.Loop(trailSmoke, true); fx.SizeCurve(trailSmoke, .3f, 1f); fx.Drag(trailSmoke, .15f); }
        var muzzle = fx.PS(root, "Muzzle", Vector3.zero, smokeMat, gSmoke, .5f, 1f, .6f, 1.8f, .3f, .5f, -.01f, 140);
        fx.SphereShape(muzzle, R, 0f); fx.Burst(muzzle, 120); fx.SizeCurve(muzzle, .3f, 1f); fx.Drag(muzzle, .25f);

        var hitRoot = impactRoot = new GameObject("Impact").transform; hitRoot.SetParent(root, false);
        var floor = groundRoot = new GameObject("Ground").transform; floor.SetParent(root, false);
        var hitSmoke = fx.PS(hitRoot, "HitSmoke", Vector3.up * .05f, smokeMat, gSmoke, .6f, 1.3f, .8f, 2.5f, .5f, .9f, -.03f, 600);
        fx.Cone(hitSmoke, 70f, .1f); fx.Rate(hitSmoke, 0f); fx.Loop(hitSmoke, true); fx.SizeCurve(hitSmoke, .3f, 1f); fx.Drag(hitSmoke, .2f);
        var shards = fx.PS(hitRoot, "Shards", Vector3.up * .05f, wispMat, gShard, .4f, .8f, 2f, 5f, .04f, .08f, .9f, 400);
        fx.Cone(shards, 70f, .05f); fx.Rate(shards, 0f); fx.Loop(shards, true); fx.Floor(shards, floor, .3f);
        var stain = fx.Quad(floor, stainMat, .018f); stain.localRotation = Quaternion.Euler(90f, fx.Range(0f, 360f), 0f);
        var rStain = stain.GetComponent<Renderer>(); stain.gameObject.SetActive(false);

        // 3) 时间线
        foreach (var particles in GetComponentsInChildren<ParticleSystem>(true))
        { var main = particles.main; main.useUnscaledTime = useUnscaledTime; }
        float t = 0f, orbScale = .02f; bool fired = false, hitting = false;
        while (!usingEffect || t < tEnd)
        {
            t = usingEffect ? t + FrameDelta : Mathf.Min(growTime, t + FrameDelta);
            preparationAge = Mathf.Min(t, growTime);
            origin = Origin; dir = AimPoint - origin; len = dir.magnitude; dir /= Mathf.Max(.001f, len);
            UpdateAnchors();

            // —— 黑球尺寸：0.02 m → R，蓄满后微缩，发射时颤动，射完塌缩 ——
            if (t < growTime) orbScale = Mathf.Lerp(.02f, R, fx.InOutCubic(t / growTime));
            else if (t < tFire) orbScale = R * (1f - .12f * Mathf.Sin((t - growTime) / holdTime * Mathf.PI * .5f));
            else if (t < tFire + beamTime) orbScale = R * (1.05f + Mathf.Sin(t * 30f) * .03f);
            else orbScale = R * Mathf.Max(0f, 1f - fx.OutCubic((t - tFire - beamTime) / .5f));
            float pulse = 1f + Mathf.Sin(scroll * 7f) * .04f;
            orb.gameObject.SetActive(orbScale > .002f);
            core.localScale = Vector3.one * orbScale * 2f * .82f;
            shellA.tr.localScale = Vector3.one * orbScale * 2f * pulse;
            shellB.tr.localScale = Vector3.one * orbScale * 2f * 1.22f * (2f - pulse);
            shellA.Update(scroll); shellB.Update(scroll);
            for (int i = 0; i < 3; i++)
            {
                rings[i].transform.localScale = Vector3.one * orbScale * (1.5f + i * .25f);
                rings[i].transform.Rotate(ringSpin[i] * FrameDelta, Space.Self);
                rings[i].widthMultiplier = .012f + orbScale * .05f;
                fx.LineColor(rings[i], fx.C(.05f, .02f, .07f, Mathf.Min(.8f, t) * orbScale / R));
            }
            { var sh = wisps.shape; sh.radius = Mathf.Lerp(.5f, 1.1f, orbScale / R); }
            if (usingEffect && t >= growTime && t < tFire) fx.Rate(wisps, 480f);
            if (t >= tFire) wisps.Stop(true, ParticleSystemStopBehavior.StopEmitting);

            // —— 射线 ——
            float lt = t - tFire;
            if (usingEffect && lt >= 0f && !fired) { fired = HasReleased = true; if (emitRay) { muzzle.Play(); beam.gameObject.SetActive(true); trailSmoke.Play(); } }
            if (fired)
            {
                float extend = fx.OutCubic(lt / TravelTime);
                BeamProgress = emitRay ? extend : 0f;
                if (lt >= TravelTime) HasArrived = true;
                float thin = lt < beamTime ? 1f : Mathf.Max(0f, 1f - (lt - beamTime) / .5f);
                float flick = 1f + Mathf.Sin(lt * 50f) * .06f + Mathf.Sin(lt * 23f) * .05f;
                float br = R * 2f * beamWidthRatio * .5f * thin * flick;
                float L = len * extend;
                beam.gameObject.SetActive(emitRay && thin > 0f);
                bCore.localScale = new Vector3(br * .55f, L, br * .55f);
                bMid.localScale  = new Vector3(br, L, br);
                bOut.localScale  = new Vector3(br * 1.6f, L, br * 1.6f);
                foreach (var m in new[] { beamCoreMat, beamMidMat, beamOutMat })
                { m.SetTextureScale("_BaseMap", new Vector2(1f, Mathf.Max(1f, L * .6f))); }
                beamCoreMat.SetTextureOffset("_BaseMap", new Vector2(0f, -scroll * 6f));
                beamMidMat.SetTextureOffset("_BaseMap", new Vector2(.3f, -scroll * 3.5f));
                beamOutMat.SetTextureOffset("_BaseMap", new Vector2(.6f, -scroll * 2f));
                for (int i = 0; i < 2; i++)
                {
                    int n = Mathf.Clamp(Mathf.CeilToInt(L * 40f), 2, 400);
                    spirals[i].positionCount = n; spirals[i].widthMultiplier = .012f * thin;
                    float rr = br * 1.25f, off = i * Mathf.PI + lt * 9f;
                    for (int k = 0; k < n; k++)
                    { float y = k / (float)(n - 1) * L, a = off + y * Mathf.PI * 2f * 3f; spirals[i].SetPosition(k, new Vector3(Mathf.Cos(a) * rr, y, Mathf.Sin(a) * rr)); }
                }

                // 沿射线散逸的黑烟：把 Box 发射器拉成射线形状
                var sh = trailSmoke.shape; sh.position = Vector3.zero;
                trailSmoke.transform.position = origin + dir * L * .5f; trailSmoke.transform.rotation = beam.rotation;
                sh.scale = new Vector3(br * 2.4f, Mathf.Max(.01f, L), br * 2.4f);
                fx.Rate(trailSmoke, emitRay && thin > 0f ? 360f * thin : 0f);

                // 命中点
                bool nowHit = emitRay && showImpact && HasArrived && thin > 0f;
                if (nowHit && !hitting) { hitting = HasImpacted = true; hitSmoke.Play(); shards.Play(); stain.gameObject.SetActive(true); }
                fx.Rate(hitSmoke, nowHit ? 480f * thin : 0f); fx.Rate(shards, nowHit ? 300f * thin : 0f);

                float st = lt - .14f;
                if (st > 0f)
                {
                    float s = .3f + fx.OutCubic(st / beamTime) * 1.8f; stain.localScale = new Vector3(s, s, 1f);
                    float end = beamTime + 1f;
                    fx.SetColor(rStain, mpb, new Color(1f, 1f, 1f, st < end ? Mathf.Min(1f, st * 4f) : Mathf.Max(0f, 1f - (st - end))));
                }
            }
            yield return null;
        }
        // 地面痕迹再留一会儿后淡出
        float ft = 0f;
        while (ft < 1.2f) { ft += FrameDelta; fx.SetColor(rStain, mpb, new Color(1f, 1f, 1f, Mathf.Max(0f, .8f - ft))); yield return null; }
        Destroy(gameObject);
    }

    Texture2D StainTex(int s)
    {
        var alpha = new float[s * s];
        void Stamp(float cx, float cy, float r, float a)
        {
            int x0 = Mathf.Max(0, (int)(cx - r)), x1 = Mathf.Min(s - 1, (int)(cx + r)), y0 = Mathf.Max(0, (int)(cy - r)), y1 = Mathf.Min(s - 1, (int)(cy + r));
            for (int y = y0; y <= y1; y++) for (int x = x0; x <= x1; x++)
                if ((x - cx) * (x - cx) + (y - cy) * (y - cy) <= r * r) alpha[y * s + x] = Mathf.Max(alpha[y * s + x], a);
        }
        float u = s / 512f;
        for (int i = 0; i < 16; i++)
        {
            float x = s / 2f, y = s / 2f, a = fx.RandomValue * Mathf.PI * 2f, w = 10f * u;
            for (int k = 0; k < 14; k++)
            {
                float nx = x + Mathf.Cos(a) * 14f * u, ny = y + Mathf.Sin(a) * 14f * u;
                for (int j = 0; j <= 14; j++) Stamp(Mathf.Lerp(x, nx, j / 14f), Mathf.Lerp(y, ny, j / 14f), w * .5f, .7f - k * .04f);
                x = nx; y = ny; a += fx.Range(-.45f, .45f); w *= .88f;
            }
        }
        var tex = fx.NewTex(s, s); var px = new Color32[s * s];
        for (int y = 0; y < s; y++) for (int x = 0; x < s; x++)
        {
            float d = new Vector2(x - s / 2f, y - s / 2f).magnitude / (s / 2f);
            float core = d < .45f ? Mathf.Lerp(.95f, .75f, d / .45f) : Mathf.Lerp(.75f, 0f, (d - .45f) / .55f);
            px[y * s + x] = new Color32(10, 5, 16, (byte)(Mathf.Clamp01(Mathf.Max(core, alpha[y * s + x])) * 255));
        }
        tex.SetPixels32(px); tex.Apply(); return tex;
    }

    // ================= 通用工具（每个脚本自带一份，互不依赖） =================
    sealed class Fx
    {
        readonly System.Random visualRandom = new System.Random();
        readonly System.Collections.Generic.List<Object> owned = new System.Collections.Generic.List<Object>();
        public float RandomValue => (float)visualRandom.NextDouble();
        public float Range(float min, float max) => Mathf.Lerp(min, max, RandomValue);
        public Quaternion Rotation => Quaternion.Euler(Range(0f, 360f), Range(0f, 360f), Range(0f, 360f));
        public Mesh TrackMesh(Mesh mesh) { owned.Add(mesh); return mesh; }
        Texture2D TrackTexture(Texture2D texture) { owned.Add(texture); return texture; }
        Material Material(string name)
        {
            var template = Resources.Load<Material>("YuanQi/Battle/VFX/DarkBeam/" + name);
            if (template == null) throw new System.InvalidOperationException("Missing DarkBeam material: " + name);
            var material = new Material(template) { name = "DarkBeam " + name + " (runtime)" };
            owned.Add(material); return material;
        }
        public void Dispose() { foreach (var resource in owned) if (resource != null) UnityEngine.Object.Destroy(resource); owned.Clear(); }

        public readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        public readonly string Unlit = "Universal Render Pipeline/Unlit", PUnlit = "Universal Render Pipeline/Particles/Unlit", PLit = "Universal Render Pipeline/Particles/Lit";

        public Material Transparent(string shader, Texture tex, Color c)
        {
            var m = Material(shader == PUnlit ? "Particles" : "Surface");
            m.SetFloat("_Surface", 1f); m.SetFloat("_Blend", 0f);
            m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha); m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_SrcBlendAlpha", (float)BlendMode.One); m.SetFloat("_DstBlendAlpha", (float)BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_ZWrite", 0f); m.SetFloat("_Cull", 0f);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.renderQueue = (int)RenderQueue.Transparent;
            if (tex) m.SetTexture("_BaseMap", tex);
            m.SetColor(BaseColor, c);
            return m;
        }
        public Material Opaque(Color c) { var m = Material("Core"); m.SetColor(BaseColor, c); return m; }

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
            var m = ps.main;
            m.playOnAwake = false; m.loop = false; m.duration = 1f;
            m.startLifetime = new ParticleSystem.MinMaxCurve(lifeMin, lifeMax);
            m.startSpeed = new ParticleSystem.MinMaxCurve(speedMin, speedMax);
            m.startSize = new ParticleSystem.MinMaxCurve(sizeMin, sizeMax);
            m.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            m.gravityModifier = gravity; m.simulationSpace = ParticleSystemSimulationSpace.World; m.maxParticles = max;
            ps.useAutoRandomSeed = false; ps.randomSeed = (uint)visualRandom.Next(1, int.MaxValue);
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
            quad = TrackMesh(new Mesh { name = "Quad",
                vertices = new[] { new Vector3(-.5f, -.5f), new Vector3(.5f, -.5f), new Vector3(-.5f, .5f), new Vector3(.5f, .5f) },
                uv = new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 1), new Vector2(1, 1) },
                triangles = new[] { 0, 2, 1, 2, 3, 1 } });
            quad.RecalculateNormals(); quad.RecalculateBounds(); return quad;
        }
        Mesh sphere;
        public Mesh SphereMesh()
        {
            if (sphere) return sphere;
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere); sphere = TrackMesh(UnityEngine.Object.Instantiate(go.GetComponent<MeshFilter>().sharedMesh)); UnityEngine.Object.Destroy(go);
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
            m.bounds = new Bounds(Vector3.up * .5f, new Vector3(2f, 1f, 2f)); return TrackMesh(m);
        }
        public Mesh ShardMesh()
        {
            Vector3[] p = { new Vector3(0, .9f, 0), new Vector3(-.4f, -.3f, .35f), new Vector3(.45f, -.25f, .3f), new Vector3(0, -.35f, -.5f) };
            int[] f = { 0, 1, 2, 0, 2, 3, 0, 3, 1, 1, 3, 2 };
            var v = new Vector3[12]; var t = new int[12];
            for (int i = 0; i < 12; i++) { v[i] = p[f[i]] * .5f; t[i] = i; }
            var m = new Mesh { name = "Shard", vertices = v, triangles = t }; m.RecalculateNormals(); return TrackMesh(m);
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
        public Texture2D NewTex(int w, int h, bool repeat = false) => TrackTexture(new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = repeat ? TextureWrapMode.Repeat : TextureWrapMode.Clamp });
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
            float ox = RandomValue * 100f, oy = RandomValue * 100f;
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
        public WobbleSphere(Fx fx, Transform parent, string name, Material mat, float amount, float freq)
        {
            var src = fx.SphereMesh(); mesh = fx.TrackMesh(UnityEngine.Object.Instantiate(src)); mesh.name = name;
            baseV = src.vertices; v = new Vector3[baseV.Length];
            this.amount = amount; this.freq = freq; seed = fx.RandomValue * 100f;
            tr = fx.Obj(parent, name, mesh, mat);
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
}

}
