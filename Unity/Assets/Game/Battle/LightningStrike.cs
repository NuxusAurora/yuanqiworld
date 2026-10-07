using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace YuanQi3D.Battle
{
    // Adapted from the user-supplied LightningStrike.cs; original preserved in Reference/VFX.
    [DefaultExecutionOrder(100)]
    public sealed class LightningStrike : MonoBehaviour
    {
        [Header("闪电")]
        public float boltHeight = 10f;
        [Tooltip("蓄力时长（秒）")]
        public float chargeTime = ChargeDelay;
        public float boltWidth = 0.32f;
        public int branchCount = 6;
        public int groundArcCount = 7;
        public Color coreColor = new Color(.95f, .97f, 1f, 1f);
        public Color edgeColor = new Color(.45f, .6f, 1f, .45f);

        [Header("规模")]
        public float size = .5f;
        public int sparkBurst = 220, dustBurst = 90, debrisCount = 45;

        public const float ChargeDelay = .35f, Lifetime = ChargeDelay + 3.6f;
        const float Life = 3.6f;
        Material lineMat, sparkMat, smokeMat, debrisMat, ringMat, scorchMat;
        Mesh rockMesh;
        Gradient gSpark, gCharge, gDust, gDebris;
        MaterialPropertyBlock mpb;
        readonly System.Random visualRandom = new System.Random();
        readonly List<Texture2D> textures = new List<Texture2D>();
        Transform strikeRoot;
        LineRenderer boltCore;
        bool showImpact;
        public bool HasStruck { get; private set; }
        public bool HasImpacted { get; private set; }
        public Vector3 GroundPoint { get; private set; }
        public bool HasVisibleBolt => boltCore != null && boltCore.enabled;
        float Range(float min, float max) => Mathf.Lerp(min, max, (float)visualRandom.NextDouble());
        int Range(int min, int max) => visualRandom.Next(min, max);
        float RandomValue => (float)visualRandom.NextDouble();
        Vector3 RandomDirection => new Vector3(Range(-1f, 1f), Range(-1f, 1f), Range(-1f, 1f)).normalized;

        public static LightningStrike Spawn(Transform owner, Vector3 point, bool impact = true)
        {
            var go = new GameObject("LightningStrike");
            go.transform.SetParent(owner, false);
            var effect = go.AddComponent<LightningStrike>();
            effect.GroundPoint = point;
            effect.showImpact = impact;
            effect.StartCoroutine(effect.StrikeRoutine(point));
            return effect;
        }

        static Material LoadMaterial(string name)
        {
            var source = Resources.Load<Material>("YuanQi/Battle/VFX/LightningStrike/" + name);
            if (source == null) throw new System.InvalidOperationException("Missing LightningStrike material: " + name);
            return new Material(source) { name = "LightningStrike " + name + " (runtime)" };
        }
        static readonly int BaseColor = Shader.PropertyToID("_BaseColor");

        // ---------------- 初始化 ----------------
        void Awake()
        {
            mpb = new MaterialPropertyBlock();
            rockMesh = RockMesh();
            lineMat   = Transparent("Particles", Texture2D.whiteTexture, Color.white);
            sparkMat  = Transparent("Particles", DotTex(32), Color.white);
            smokeMat  = Transparent("Particles", BlobTex(128), Color.white);
            ringMat   = Transparent("Surface", RingTex(256), new Color(.75f, .85f, 1f, 1f));
            scorchMat = Transparent("Surface", ScorchTex(512), Color.white);
            debrisMat = LoadMaterial("Debris");
            debrisMat.SetFloat("_Smoothness", .2f);

            gSpark  = G(new[] { C(1f, 1f, 1f), C(.6f, .78f, 1f), C(.3f, .4f, .9f) }, new[] { 0f, .35f, 1f }, new[] { 1f, .9f, 0f }, new[] { 0f, .6f, 1f });
            gCharge = G(new[] { C(.55f, .7f, 1f), C(.95f, .97f, 1f) }, new[] { 0f, 1f }, new[] { 0f, .9f, 1f }, new[] { 0f, .5f, 1f });
            gDust   = G(new[] { C(.42f, .42f, .46f), C(.28f, .28f, .31f) }, new[] { 0f, 1f }, new[] { 0f, .5f, 0f }, new[] { 0f, .12f, 1f });
            gDebris = G(new[] { C(.7f, .78f, 1f), C(.22f, .22f, .25f), C(.22f, .22f, .25f) }, new[] { 0f, .25f, 1f }, new[] { 1f, 1f, 0f }, new[] { 0f, .9f, 1f });
        }

        // Keep cancellation ownership under the caster while anchoring the strike
        // to its resolved world point, including when the caster falls or moves.
        void LateUpdate()
        {
            if (strikeRoot != null) strikeRoot.SetPositionAndRotation(GroundPoint, Quaternion.identity);
        }

        // ---------------- 主流程 ----------------
        IEnumerator StrikeRoutine(Vector3 target)
        {
            var root = new GameObject("LightningStrike_FX").transform;
            strikeRoot = root;
            root.SetParent(transform, false);
            root.position = target;
            root.rotation = Quaternion.identity;

            // 1) 蓄力：电火花向中心汇聚 + 收缩预警圈
            var charge = BasePS(root, "Charge", Vector3.up * .8f, sparkMat, gCharge, .3f, .4f, -7f, -5f, .08f, .16f, 0f, 200);
            { var em = charge.emission; em.rateOverTime = 420f;
              var sh = charge.shape; sh.shapeType = ParticleSystemShapeType.Sphere; sh.radius = 2.4f * size; sh.radiusThickness = 0f;
              var pr = charge.GetComponent<ParticleSystemRenderer>(); pr.renderMode = ParticleSystemRenderMode.Stretch; pr.velocityScale = .06f; pr.lengthScale = 1f;
              var m = charge.main; m.duration = Mathf.Max(.05f, chargeTime); }
            var tele = Quad(root, ringMat, .05f); var rT = tele.GetComponent<Renderer>();

            // 2) 闪电线：主干（内芯 + 外缘）、分叉、地面电弧
            var mainCore = boltCore = Line(root, "BoltCore");
            var mainEdge = Line(root, "BoltEdge");
            var branches = new LineRenderer[branchCount];
            for (int i = 0; i < branchCount; i++) branches[i] = Line(root, "Branch" + i);
            var arcs = new LineRenderer[groundArcCount];
            for (int i = 0; i < groundArcCount; i++) arcs[i] = Line(root, "Arc" + i);
            float[] arcAngle = new float[groundArcCount], arcLen = new float[groundArcCount];
            for (int i = 0; i < groundArcCount; i++) { arcAngle[i] = (i + RandomValue * .6f) / groundArcCount * Mathf.PI * 2f; arcLen[i] = Range(2.2f, 4.2f) * size; }

            // 3) 落雷后的爆发
            var sparks = BasePS(root, "Sparks", Vector3.up * .3f, sparkMat, gSpark, .4f, 1.1f, 6f, 18f, .06f, .14f, 1.4f, sparkBurst + 10);
            Burst(sparks, sparkBurst); Cone(sparks, 75f, .2f); Floor(sparks, root, .45f);
            { var pr = sparks.GetComponent<ParticleSystemRenderer>(); pr.renderMode = ParticleSystemRenderMode.Stretch; pr.velocityScale = .045f; pr.lengthScale = 1f; pr.sortingFudge = -10f; }

            var dust = BasePS(root, "Dust", Vector3.up * .25f, smokeMat, gDust, 1f, 1.8f, 5f, 10f, 2.6f, 3.2f, 0f, dustBurst + 10);
            Burst(dust, dustBurst); Drag(dust, .2f); Grow(dust, .3f);
            { var sh = dust.shape; sh.shapeType = ParticleSystemShapeType.Circle; sh.radius = .6f * size; sh.radiusThickness = 0f; sh.rotation = new Vector3(90f, 0f, 0f);
              VelY(dust, .3f, 1.2f); dust.GetComponent<ParticleSystemRenderer>().sortingFudge = 10f; }

            var smoke = BasePS(root, "Smoke", Vector3.up * .5f, smokeMat, gDust, 1.6f, 2.6f, .8f, 2.5f, 2.5f, 4f, -.05f, 50);
            Burst(smoke, 40); Cone(smoke, 35f, .5f); Drag(smoke, .1f); Grow(smoke, .4f);
            smoke.GetComponent<ParticleSystemRenderer>().sortingFudge = 12f;

            var debris = BasePS(root, "Debris", Vector3.up * .3f, debrisMat, gDebris, 2.2f, 3f, 4f, 11f, .06f, .22f, 2.2f, debrisCount + 5);
            { Burst(debris, debrisCount); Cone(debris, 65f, .3f);
              var m = debris.main; m.startRotation3D = true;
              m.startRotationX = m.startRotationY = m.startRotationZ = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
              var rot = debris.rotationOverLifetime; rot.enabled = true; rot.separateAxes = true;
              rot.x = rot.y = rot.z = new ParticleSystem.MinMaxCurve(-10f, 10f);
              Floor(debris, root, .45f);
              var pr = debris.GetComponent<ParticleSystemRenderer>(); pr.renderMode = ParticleSystemRenderMode.Mesh; pr.mesh = rockMesh; pr.alignment = ParticleSystemRenderSpace.World; }

            var ringA = Quad(root, ringMat, .06f); var ringB = Quad(root, ringMat, .08f);
            var scorch = Quad(root, scorchMat, .02f); scorch.localRotation = Quaternion.Euler(90f, Range(0f, 360f), 0f);
            foreach (var q in new[] { ringA, ringB, scorch }) q.gameObject.SetActive(false);
            Renderer rA = ringA.GetComponent<Renderer>(), rB = ringB.GetComponent<Renderer>(), rS = scorch.GetComponent<Renderer>();

            // 4) 时间线
            // 闪电在落雷后分几次“闪动”：每次闪动重新生成路径，强度递减
            float[] pulseOn  = { 0f, .11f, .22f, .34f };
            float[] pulseOff = { .08f, .17f, .27f, .38f };
            float[] pulseA   = { 1f, .75f, .85f, .45f };
            int lastPulse = -1;
            float arcTimer = 0f, t = 0f;
            bool struck = false;
            charge.Play();

            while (t < chargeTime + Life)
            {
                t += Time.deltaTime;
                if (!struck)
                {
                    float k = Mathf.Clamp01(t / Mathf.Max(.01f, chargeTime));
                    float s = Mathf.Lerp(5f, 1.2f, k * k) * size;
                    tele.localScale = new Vector3(s, s, 1f);
                    SetColor(rT, new Color(.75f, .85f, 1f, .2f + .5f * k));
                    if (t >= chargeTime)
                    {
                        struck = true; HasStruck = true; HasImpacted = showImpact;
                        tele.gameObject.SetActive(false);
                        charge.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                        if (showImpact)
                        {
                            sparks.Play(); dust.Play(); smoke.Play(); debris.Play();
                            foreach (var q in new[] { ringA, ringB, scorch }) q.gameObject.SetActive(true);
                        }
                    }
                    yield return null; continue;
                }

                float lt = t - chargeTime;

                // —— 主干与分叉的闪动 ——
                int pulse = -1;
                for (int i = 0; i < pulseOn.Length; i++) if (lt >= pulseOn[i] && lt < pulseOff[i]) pulse = i;
                bool boltOn = pulse >= 0;
                if (boltOn && pulse != lastPulse)
                {
                    lastPulse = pulse;
                    BuildBolt(mainCore, mainEdge, branches, pulseA[pulse]);
                }
                mainCore.enabled = mainEdge.enabled = boltOn;
                foreach (var b in branches) b.enabled = boltOn && b.positionCount > 1;

                // —— 地面电弧：沿地面爬行，持续重排抖动 ——
                float arcLife = .9f;
                bool arcsOn = showImpact && lt < arcLife;
                arcTimer -= Time.deltaTime;
                for (int i = 0; i < arcs.Length; i++) arcs[i].enabled = arcsOn;
                if (arcsOn && arcTimer <= 0f)
                {
                    arcTimer = .04f;
                    float fade = 1f - lt / arcLife;
                    for (int i = 0; i < arcs.Length; i++)
                    {
                        if (RandomValue < .25f) { arcs[i].enabled = false; continue; }
                        float a = arcAngle[i] + Range(-.15f, .15f);
                        float len = arcLen[i] * Mathf.Lerp(.5f, 1f, Mathf.Clamp01(lt / .15f));
                        Vector3 dir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                        var pts = Jagged(Vector3.up * .05f, dir * len + Vector3.up * .05f, .35f * size, 4, true);
                        SetLine(arcs[i], pts, .12f * size * fade + .02f, coreColor, edgeColor, fade);
                    }
                }

                // —— 冲击环 / 焦痕 ——
                if (!showImpact)
                {
                    if (lt >= .45f) break;
                    yield return null;
                    continue;
                }
                RingStep(ringA, rA, lt, 9f, 0f);
                RingStep(ringB, rB, lt, 13f, .08f);
                float ss = (2f + OutExpo(Mathf.Clamp01(lt / .25f)) * 6.5f) * size;
                scorch.localScale = new Vector3(ss, ss, 1f);
                float sa = lt < 2.2f ? Mathf.Min(1f, lt * 10f) : Mathf.Max(0f, 1f - (lt - 2.2f) / 1.2f);
                // 焦痕刚落下时偏蓝白，随后变成焦黑
                float cool = Mathf.Clamp01(lt / .6f);
                SetColor(rS, new Color(Mathf.Lerp(.75f, 1f, cool), Mathf.Lerp(.85f, 1f, cool), 1f, sa));

                yield return null;
            }
            Destroy(gameObject);
        }

        // ---------------- 闪电几何 ----------------
        void BuildBolt(LineRenderer core, LineRenderer edge, LineRenderer[] branches, float alpha)
        {
            Vector3 top = new Vector3(Range(-3f, 3f), boltHeight, Range(-3f, 3f)) * size;
            top.y = boltHeight * size;
            var pts = Jagged(top, Vector3.zero, 2.2f * size, 6, false);   // 2^6 = 64 段
            SetLine(core, pts, boltWidth * size, coreColor, coreColor, alpha);
            SetLine(edge, pts, boltWidth * 3.2f * size, edgeColor, edgeColor, alpha);
            edge.sortingOrder = -1; core.sortingOrder = 0;

            foreach (var b in branches)
            {
                if (RandomValue < .2f) { b.positionCount = 0; continue; }
                int idx = Range(pts.Count / 6, pts.Count * 4 / 5);
                Vector3 from = pts[idx];
                Vector3 dir = (pts[Mathf.Min(idx + 4, pts.Count - 1)] - from).normalized;
                Vector3 side = new Vector3(Range(-1f, 1f), 0f, Range(-1f, 1f)).normalized;
                float len = Range(2f, 5.5f) * size;
                Vector3 to = from + (dir * .6f + side * .8f + Vector3.down * .3f).normalized * len;
                to.y = Mathf.Max(to.y, .2f * size);
                var bp = Jagged(from, to, .6f * size, 4, false);
                SetLine(b, bp, boltWidth * .45f * size, coreColor, edgeColor, alpha * .85f);
            }
        }

        // 中点位移生成锯齿折线
        List<Vector3> Jagged(Vector3 a, Vector3 b, float offset, int depth, bool flat)
        {
            var pts = new List<Vector3> { a, b };
            for (int d = 0; d < depth; d++)
            {
                var next = new List<Vector3>(pts.Count * 2);
                for (int i = 0; i < pts.Count - 1; i++)
                {
                    next.Add(pts[i]);
                    Vector3 mid = (pts[i] + pts[i + 1]) * .5f;
                    Vector3 seg = pts[i + 1] - pts[i];
                    Vector3 perp = Vector3.Cross(seg, flat ? Vector3.up : RandomDirection).normalized;
                    if (perp.sqrMagnitude < .01f) perp = Vector3.right;
                    mid += perp * Range(-offset, offset);
                    if (flat) mid.y = a.y;
                    next.Add(mid);
                }
                next.Add(pts[pts.Count - 1]);
                pts = next; offset *= .55f;
            }
            return pts;
        }

        static void SetLine(LineRenderer lr, List<Vector3> pts, float width, Color start, Color end, float alpha)
        {
            lr.positionCount = pts.Count;
            for (int i = 0; i < pts.Count; i++) lr.SetPosition(i, pts[i]);
            lr.widthCurve = new AnimationCurve(new Keyframe(0f, .55f), new Keyframe(.85f, 1f), new Keyframe(1f, .7f));
            lr.widthMultiplier = width;
            var s = start; s.a *= alpha; var e = end; e.a *= alpha;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(s, 0f), new GradientColorKey(e, 1f) },
                      new[] { new GradientAlphaKey(s.a * .8f, 0f), new GradientAlphaKey(e.a, 1f) });
            lr.colorGradient = g;
        }

        LineRenderer Line(Transform parent, string name)
        {
            var go = new GameObject(name); go.transform.SetParent(parent, false);
            var lr = go.AddComponent<LineRenderer>();
            lr.useWorldSpace = false; lr.sharedMaterial = lineMat;
            lr.numCapVertices = 2; lr.numCornerVertices = 1;
            lr.alignment = LineAlignment.View; lr.textureMode = LineTextureMode.Stretch;
            lr.shadowCastingMode = ShadowCastingMode.Off; lr.receiveShadows = false;
            lr.positionCount = 0; lr.enabled = false;
            return lr;
        }

        void RingStep(Transform tr, Renderer r, float lt, float maxScale, float delay)
        {
            float x = lt - delay;
            if (x <= 0f || x > .7f) { tr.gameObject.SetActive(false); return; }
            tr.gameObject.SetActive(true);
            float s = (OutExpo(x / .7f) * maxScale + .5f) * size;
            tr.localScale = new Vector3(s, s, 1f);
            SetColor(r, new Color(.75f, .85f, 1f, .6f * (1f - x / .7f)));
        }

        void SetColor(Renderer r, Color c) { r.GetPropertyBlock(mpb); mpb.SetColor(BaseColor, c); r.SetPropertyBlock(mpb); }

        // ---------------- 粒子工具 ----------------
        ParticleSystem BasePS(Transform parent, string name, Vector3 localPos, Material mat, Gradient grad,
                              float lifeMin, float lifeMax, float speedMin, float speedMax, float sizeMin, float sizeMax, float gravity, int max)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos * size;
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var m = ps.main;
            m.playOnAwake = false; m.loop = false; m.duration = 1f;
            m.startLifetime = new ParticleSystem.MinMaxCurve(lifeMin, lifeMax);
            m.startSpeed = new ParticleSystem.MinMaxCurve(speedMin * size, speedMax * size);
            m.startSize = new ParticleSystem.MinMaxCurve(sizeMin * size, sizeMax * size);
            m.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            m.gravityModifier = gravity;
            m.simulationSpace = ParticleSystemSimulationSpace.World;
            m.maxParticles = max;
            var em = ps.emission; em.rateOverTime = 0f;
            var col = ps.colorOverLifetime; col.enabled = true; col.color = new ParticleSystem.MinMaxGradient(grad);
            var pr = ps.GetComponent<ParticleSystemRenderer>(); pr.sharedMaterial = mat; pr.shadowCastingMode = ShadowCastingMode.Off;
            return ps;
        }
        static void Burst(ParticleSystem ps, int n) { var em = ps.emission; em.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)n) }); }
        void Cone(ParticleSystem ps, float angle, float radius)
        {
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Cone; sh.angle = angle; sh.radius = radius * size; sh.rotation = new Vector3(-90f, 0f, 0f);
        }
        static void Drag(ParticleSystem ps, float dampen) { var l = ps.limitVelocityOverLifetime; l.enabled = true; l.limit = 0f; l.dampen = dampen; }
        static void Grow(ParticleSystem ps, float from)
        {
            var s = ps.sizeOverLifetime; s.enabled = true;
            s.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, from, 0f, 2f), new Keyframe(1f, 1f, 0f, 0f)));
        }
        static void VelY(ParticleSystem ps, float min, float max)
        {
            var v = ps.velocityOverLifetime; v.enabled = true; v.space = ParticleSystemSimulationSpace.World;
            v.x = new ParticleSystem.MinMaxCurve(0f, 0f); v.z = new ParticleSystem.MinMaxCurve(0f, 0f);
            v.y = new ParticleSystem.MinMaxCurve(min, max);
        }
        static void Floor(ParticleSystem ps, Transform plane, float bounce)
        {
            var c = ps.collision; c.enabled = true; c.type = ParticleSystemCollisionType.Planes;
            c.SetPlane(0, plane); c.bounce = bounce; c.dampen = .5f; c.lifetimeLoss = 0f; c.radiusScale = .5f;
        }

        // ---------------- 物体 ----------------
        Transform Quad(Transform parent, Material mat, float y)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localPosition = Vector3.up * y;
            go.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            var mr = go.GetComponent<MeshRenderer>(); mr.sharedMaterial = mat; mr.shadowCastingMode = ShadowCastingMode.Off;
            return go.transform;
        }
        static Material Transparent(string shader, Texture tex, Color c)
        {
            var m = LoadMaterial(shader);
            m.SetFloat("_Surface", 1f); m.SetFloat("_Blend", 0f);
            m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha); m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_SrcBlendAlpha", (float)BlendMode.One); m.SetFloat("_DstBlendAlpha", (float)BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_ZWrite", 0f); m.SetFloat("_Cull", 0f);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.renderQueue = (int)RenderQueue.Transparent;
            m.SetTexture("_BaseMap", tex); m.SetColor(BaseColor, c);
            return m;
        }
        static Color C(float r, float g, float b) => new Color(r, g, b);
        static Gradient G(Color[] cols, float[] ct, float[] alphas, float[] at)
        {
            var ck = new GradientColorKey[cols.Length]; for (int i = 0; i < cols.Length; i++) ck[i] = new GradientColorKey(cols[i], ct[i]);
            var ak = new GradientAlphaKey[alphas.Length]; for (int i = 0; i < alphas.Length; i++) ak[i] = new GradientAlphaKey(alphas[i], at[i]);
            var g = new Gradient(); g.SetKeys(ck, ak); return g;
        }

        // ---------------- 程序化网格 / 贴图 ----------------
        Mesh RockMesh()
        {
            Vector3[] p = { Vector3.up, Vector3.down, Vector3.left, Vector3.right, Vector3.forward, Vector3.back };
            for (int i = 0; i < p.Length; i++) p[i] *= Range(.7f, 1.2f);
            int[,] f = { { 0, 4, 3 }, { 0, 3, 5 }, { 0, 5, 2 }, { 0, 2, 4 }, { 1, 3, 4 }, { 1, 5, 3 }, { 1, 2, 5 }, { 1, 4, 2 } };
            var v = new Vector3[24]; var tri = new int[24];
            for (int i = 0; i < 8; i++)
            {
                Vector3 a = p[f[i, 0]], b = p[f[i, 1]], c = p[f[i, 2]];
                if (Vector3.Dot(Vector3.Cross(b - a, c - a), a + b + c) < 0f) (b, c) = (c, b);
                v[i * 3] = a * .5f; v[i * 3 + 1] = b * .5f; v[i * 3 + 2] = c * .5f;
                tri[i * 3] = i * 3; tri[i * 3 + 1] = i * 3 + 1; tri[i * 3 + 2] = i * 3 + 2;
            }
            var m = new Mesh { name = "Rock", vertices = v, triangles = tri };
            m.RecalculateNormals(); return m;
        }

        Texture2D NewTex(int s)
        {
            var texture = new Texture2D(s, s, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            textures.Add(texture);
            return texture;
        }

        Texture2D BlobTex(int s)
        {
            var tex = NewTex(s); var px = new Color32[s * s];
            float ox = RandomValue * 100f, oy = RandomValue * 100f;
            for (int y = 0; y < s; y++) for (int x = 0; x < s; x++)
            {
                Vector2 p = new Vector2(x - s / 2f, y - s / 2f) / (s / 2f);
                float n = Mathf.PerlinNoise(ox + x * .06f, oy + y * .06f) * .6f + Mathf.PerlinNoise(ox + x * .15f, oy + y * .15f) * .4f;
                float a = Mathf.SmoothStep(1f, 0f, Mathf.Clamp01(p.magnitude + (n - .5f) * .5f));
                px[y * s + x] = new Color32(255, 255, 255, (byte)(a * 255));
            }
            tex.SetPixels32(px); tex.Apply(); return tex;
        }
        Texture2D DotTex(int s)
        {
            var tex = NewTex(s); var px = new Color32[s * s];
            for (int y = 0; y < s; y++) for (int x = 0; x < s; x++)
            {
                float d = new Vector2(x - s / 2f, y - s / 2f).magnitude / (s / 2f);
                px[y * s + x] = new Color32(255, 255, 255, (byte)(Mathf.Clamp01(1f - d * d) * 255));
            }
            tex.SetPixels32(px); tex.Apply(); return tex;
        }
        Texture2D RingTex(int s)
        {
            var tex = NewTex(s); var px = new Color32[s * s];
            for (int y = 0; y < s; y++) for (int x = 0; x < s; x++)
            {
                float d = new Vector2(x - s / 2f, y - s / 2f).magnitude / (s / 2f);
                float a = d < .6f || d > 1f ? 0f : d < .86f ? Mathf.InverseLerp(.6f, .86f, d) : Mathf.InverseLerp(1f, .86f, d);
                px[y * s + x] = new Color32(255, 255, 255, (byte)(a * a * 255));
            }
            tex.SetPixels32(px); tex.Apply(); return tex;
        }
        // 焦痕：中心焦黑圆斑 + 向外放射的“利希滕贝格”雷击纹
        Texture2D ScorchTex(int s)
        {
            var alpha = new float[s * s];
            void Stamp(float cx, float cy, float r, float a)
            {
                int x0 = Mathf.Max(0, (int)(cx - r)), x1 = Mathf.Min(s - 1, (int)(cx + r)), y0 = Mathf.Max(0, (int)(cy - r)), y1 = Mathf.Min(s - 1, (int)(cy + r));
                for (int y = y0; y <= y1; y++) for (int x = x0; x <= x1; x++)
                    if ((x - cx) * (x - cx) + (y - cy) * (y - cy) <= r * r) alpha[y * s + x] = Mathf.Max(alpha[y * s + x], a);
            }
            void Branch(Vector2 p, float ang, float len, float w, int depth, float a)
            {
                if (depth <= 0 || len < 2f) return;
                var n = p + new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * len;
                int steps = Mathf.CeilToInt(len);
                for (int i = 0; i <= steps; i++) { var q = Vector2.Lerp(p, n, i / (float)steps); Stamp(q.x, q.y, w * .5f, a); }
                Branch(n, ang + Range(-.5f, .5f), len * .85f, w * .82f, depth - 1, a * .95f);
                if (RandomValue < .6f) Branch(n, ang + (RandomValue < .5f ? -1f : 1f) * Range(.4f, 1f), len * .6f, w * .6f, depth - 2, a * .85f);
            }
            float u = s / 1024f; var c = new Vector2(s / 2f, s / 2f);
            for (int i = 0; i < 11; i++) Branch(c, i / 11f * Mathf.PI * 2f + Range(0f, .5f), (40f + Range(0f, 25f)) * u, 7f * u + 1f, 9, .9f);
            float ox = RandomValue * 100f, coreR = 150f * u;
            var tex = NewTex(s); var px = new Color32[s * s];
            for (int y = 0; y < s; y++) for (int x = 0; x < s; x++)
            {
                float d = Vector2.Distance(new Vector2(x, y), c);
                float n = Mathf.PerlinNoise(ox + x * .04f, ox + y * .04f);
                float core = Mathf.Clamp01((1f - d / coreR) * 1.5f + (n - .5f) * .6f);
                float a = Mathf.Max(alpha[y * s + x], core) * .95f;
                px[y * s + x] = new Color32(18, 18, 22, (byte)(a * 255));
            }
            tex.SetPixels32(px); tex.Apply(); return tex;
        }

        static float OutExpo(float t) => t >= 1f ? 1f : 1f - Mathf.Pow(2f, -10f * t);
        void OnDisable()
        {
            StopAllCoroutines();
            if (strikeRoot != null) Destroy(strikeRoot.gameObject);
        }

        void OnDestroy()
        {
            if (rockMesh != null) Destroy(rockMesh);
            foreach (var material in new[] { lineMat, sparkMat, smokeMat, debrisMat, ringMat, scorchMat })
                if (material != null) Destroy(material);
            foreach (var texture in textures) if (texture != null) Destroy(texture);
        }
    }
}
