using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace YuanQi3D.Battle
{
    // Adapted from the supplied FireStrike.cs; original preserved in Reference/VFX.
    public sealed class FireStrike : MonoBehaviour
    {
        public const float FlightDuration = .55f, Lifetime = 4.4f;
        public const float AfterImpactLifetime = Lifetime - FlightDuration;
        float flyTime = FlightDuration;
        Vector3 launchOrigin, aimPoint;
        bool showImpact;
        Transform ballTransform, strikeRoot;
        public bool HasArrived { get; private set; }
        public bool HasImpacted { get; private set; }
        public Vector3 LaunchOrigin => launchOrigin;
        public Vector3 AimPoint => aimPoint;
        public Vector3 ProjectilePosition => ballTransform != null ? ballTransform.position : aimPoint;
        public Vector3 GroundPoint { get; private set; }

        public static FireStrike Spawn(Transform owner, Vector3 from, Vector3 to, Vector3 ground,
            bool impact, float flightDuration = FlightDuration)
        {
            var go = new GameObject("FireStrike");
            go.transform.SetParent(owner, false);
            var effect = go.AddComponent<FireStrike>();
            effect.launchOrigin = from; effect.aimPoint = to; effect.GroundPoint = ground;
            effect.flyTime = Mathf.Max(.05f, flightDuration); effect.showImpact = impact;
            effect.StartCoroutine(effect.StrikeRoutine(ground));
            return effect;
        }

        static Material LoadMaterial(string name)
        {
            var source = Resources.Load<Material>("YuanQi/Battle/VFX/FireStrike/" + name);
            if (source == null) throw new System.InvalidOperationException("Missing FireStrike material: " + name);
            return new Material(source) { name = "FireStrike " + name + " (runtime)" };
        }
        readonly System.Random visualRandom = new System.Random();
        readonly List<Texture2D> textures = new List<Texture2D>();
        Texture2D Track(Texture2D texture) { textures.Add(texture); return texture; }
        float Range(float min, float max) => Mathf.Lerp(min, max, (float)visualRandom.NextDouble());
        float RandomValue => (float)visualRandom.NextDouble();

        [Header("规模")]
        public float size = .5f;
        public int fireBurst = 700, smokeBurst = 160, emberBurst = 260, dustBurst = 140, debrisCount = 70;

        Material fireMat, smokeMat, emberMat, debrisMat, ballCoreMat, ballShellMat, ringMat, scorchMat, lavaMat;
        Mesh rockMesh;
        Gradient gFire, gSmoke, gEmber, gDust, gDebris;
        MaterialPropertyBlock mpb;
        static readonly int BaseColor = Shader.PropertyToID("_BaseColor");

        // ---------------- 初始化 ----------------
        void Awake()
        {
            mpb = new MaterialPropertyBlock();
            rockMesh = RockMesh();

            var blob = Track(BlobTex(128));
            fireMat  = Transparent("Particles", blob, Color.white);
            smokeMat = Transparent("Particles", blob, Color.white);
            emberMat = Transparent("Particles", Track(DotTex(32)), Color.white);
            ringMat  = Transparent("Surface", Track(RingTex(256)), new Color(1f, .75f, .45f, 1f));
            scorchMat = Transparent("Surface", Track(ScorchTex(512)), Color.white);
            lavaMat  = Transparent("Surface", Track(LavaTex(512)), new Color(1f, .7f, .35f, 1f));
            ballCoreMat = LoadMaterial("Core"); ballCoreMat.SetColor(BaseColor, new Color(1f, .82f, .54f));
            ballShellMat = Transparent("Surface", Texture2D.whiteTexture, new Color(1f, .48f, .13f, .55f));
            debrisMat = LoadMaterial("Debris");
            debrisMat.SetFloat("_Smoothness", .15f);

            gFire = G(new[] { C(1f, .96f, .75f), C(1f, .78f, .3f), C(1f, .45f, .08f), C(.7f, .15f, .04f), C(.18f, .12f, .1f), C(.12f, .1f, .09f) },
                      new[] { 0f, .15f, .4f, .65f, .85f, 1f },
                      new[] { .95f, .85f, .6f, .35f, 0f }, new[] { 0f, .4f, .65f, .85f, 1f });
            gSmoke = G(new[] { C(.25f, .18f, .14f), C(.16f, .14f, .13f), C(.12f, .11f, .11f) }, new[] { 0f, .6f, 1f },
                       new[] { 0f, .55f, .4f, 0f }, new[] { 0f, .12f, .6f, 1f });
            gEmber = G(new[] { C(1f, .9f, .5f), C(1f, .45f, .1f), C(.5f, .08f, .02f) }, new[] { 0f, .5f, 1f },
                       new[] { 1f, 1f, 0f }, new[] { 0f, .7f, 1f });
            gDust = G(new[] { C(.45f, .32f, .22f), C(.3f, .22f, .16f) }, new[] { 0f, 1f },
                      new[] { 0f, .5f, 0f }, new[] { 0f, .1f, 1f });
            gDebris = G(new[] { C(1f, .48f, .16f), C(.18f, .12f, .09f), C(.18f, .12f, .09f) }, new[] { 0f, .45f, 1f },
                        new[] { 1f, 1f, 0f }, new[] { 0f, .9f, 1f });
        }

        // Ownership stays under the caster for cancellation, while the eruption stays in world space.
        void LateUpdate()
        {
            if (strikeRoot != null) strikeRoot.SetPositionAndRotation(GroundPoint, Quaternion.identity);
        }

        // ---------------- 主流程 ----------------
        IEnumerator StrikeRoutine(Vector3 target)
        {
            var root = strikeRoot = new GameObject("FireStrike_FX").transform;
            root.SetParent(transform, false);
            root.position = target; root.rotation = Quaternion.identity;

            // 1) 火球 + 拖尾
            var ball = ballTransform = new GameObject("Fireball").transform; ball.SetParent(root, false);
            ball.position = launchOrigin;
            var core = Sphere(ball, ballCoreMat, .84f);
            var shell = Sphere(ball, ballShellMat, 1.24f);
            var trail = BasePS(ball, "Trail", Vector3.zero, fireMat, gFire, .25f, .5f, .3f, 1.2f, 1f, 1.6f, -.2f, 600);
            { var em = trail.emission; em.rateOverTime = 120f; em.rateOverDistance = 40f / size;
              var sh = trail.shape; sh.shapeType = ParticleSystemShapeType.Sphere; sh.radius = .25f * size;
              Grow(trail, .5f); SetLoop(trail, true); }
            var trailSmoke = BasePS(ball, "TrailSmoke", Vector3.zero, smokeMat, gSmoke, .6f, 1f, .2f, .8f, .6f, 1.8f, -.05f, 200);
            { var em = trailSmoke.emission; em.rateOverTime = 40f;
              var sh = trailSmoke.shape; sh.shapeType = ParticleSystemShapeType.Sphere; sh.radius = .2f * size;
              Grow(trailSmoke, .35f); SetLoop(trailSmoke, true); }
            trail.Play(); trailSmoke.Play();

            // 2) 预建爆炸系统
            var fire = BasePS(root, "Fire", Vector3.up * .5f, fireMat, gFire, .55f, 1.3f, 2f, 11f, 2f, 3.4f, -.25f, fireBurst + 10);
            Burst(fire, fireBurst); Cone(fire, 80f, .3f); Drag(fire, .15f); Grow(fire, .3f);

            var smoke = BasePS(root, "Smoke", Vector3.up * .8f, smokeMat, gSmoke, 1.6f, 3f, 1f, 4f, 4f, 6.5f, -.06f, smokeBurst + 10);
            Burst(smoke, smokeBurst); Cone(smoke, 70f, .8f); Drag(smoke, .1f); Grow(smoke, .35f);
            smoke.GetComponent<ParticleSystemRenderer>().sortingFudge = 10f;

            var embers = BasePS(root, "Embers", Vector3.up * .6f, emberMat, gEmber, 1f, 2.4f, 5f, 16f, .08f, .2f, .9f, emberBurst + 10);
            Burst(embers, emberBurst); Cone(embers, 70f, .2f); Shrink(embers); Floor(embers, root, .35f);
            embers.GetComponent<ParticleSystemRenderer>().sortingFudge = -10f;

            var dust = BasePS(root, "Dust", Vector3.up * .25f, smokeMat, gDust, .9f, 1.5f, 6f, 12f, 3f, 3.2f, 0f, dustBurst + 10);
            Burst(dust, dustBurst); Drag(dust, .2f); Grow(dust, .3f);
            { var sh = dust.shape; sh.shapeType = ParticleSystemShapeType.Circle; sh.radius = .8f * size; sh.radiusThickness = 0f; sh.rotation = new Vector3(90f, 0f, 0f);
              VelY(dust, .2f, .9f); }
            dust.GetComponent<ParticleSystemRenderer>().sortingFudge = 5f;

            var pillar = BasePS(root, "Pillar", Vector3.up * .3f, fireMat, gFire, .4f, .8f, 6f, 11f, 1.6f, 2.6f, -.1f, 1200);
            { var em = pillar.emission; em.rateOverTime = new ParticleSystem.MinMaxCurve(1800f, AnimationCurve.Linear(0f, 1f, 1f, 0f));
              var m = pillar.main; m.duration = .5f; Cone(pillar, 8f, .5f); Drag(pillar, .1f); Grow(pillar, .5f); }

            var flameRing = BasePS(root, "FlameRing", Vector3.up * .1f, fireMat, gFire, .35f, .7f, .2f, .6f, 1f, 1.7f, -.15f, 1500);
            { var em = flameRing.emission; em.rateOverTime = new ParticleSystem.MinMaxCurve(1800f, AnimationCurve.Linear(0f, 1f, 1f, 0f));
              var m = flameRing.main; m.duration = 1.3f;
              var sh = flameRing.shape; sh.shapeType = ParticleSystemShapeType.Circle; sh.radius = 2.8f * size; sh.radiusThickness = .45f; sh.rotation = new Vector3(90f, 0f, 0f);
              VelY(flameRing, 2.5f, 5f); Grow(flameRing, .4f); }

            var debris = BasePS(root, "Debris", Vector3.up * .4f, debrisMat, gDebris, 2.8f, 3.6f, 4f, 12f, .06f, .26f, 2.2f, debrisCount + 5);
            { Burst(debris, debrisCount); Cone(debris, 70f, .3f);
              var m = debris.main; m.startRotation3D = true;
              m.startRotationX = m.startRotationY = m.startRotationZ = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
              var rot = debris.rotationOverLifetime; rot.enabled = true; rot.separateAxes = true;
              rot.x = rot.y = rot.z = new ParticleSystem.MinMaxCurve(-10f, 10f);
              Floor(debris, root, .5f);
              var pr = debris.GetComponent<ParticleSystemRenderer>();
              pr.renderMode = ParticleSystemRenderMode.Mesh; pr.mesh = rockMesh; pr.alignment = ParticleSystemRenderSpace.World; }

            // 3) 冲击环 / 焦痕 / 熔岩裂纹
            var ringA = Quad(root, ringMat, .06f); var ringB = Quad(root, ringMat, .08f);
            var scorch = Quad(root, scorchMat, .015f);
            var lava = Quad(root, lavaMat, .025f); lava.localRotation = Quaternion.Euler(90f, Range(0f, 360f), 0f);
            foreach (var q in new[] { ringA, ringB, scorch, lava }) q.gameObject.SetActive(false);
            Renderer rA = ringA.GetComponent<Renderer>(), rB = ringB.GetComponent<Renderer>(), rS = scorch.GetComponent<Renderer>(), rL = lava.GetComponent<Renderer>();

            // 4) 时间线
            Vector3 start = root.InverseTransformPoint(launchOrigin), end = root.InverseTransformPoint(aimPoint);
            Vector3 ctrl = (start + end) * .5f + Vector3.up * .6f;
            float t = 0f; bool boom = false;
            while (t < flyTime + AfterImpactLifetime)
            {
                t += Time.deltaTime;
                if (!boom)
                {
                    float k = Mathf.Clamp01(t / flyTime), u = 1f - k;
                    ball.localPosition = u * u * start + 2f * u * k * ctrl + k * k * end;
                    shell.Rotate(0f, 480f * Time.deltaTime, 0f);
                    shell.localScale = Vector3.one * 1.24f * size * (1f + Mathf.Sin(t * 40f) * .08f);
                    if (t >= flyTime)
                    {
                        boom = true; HasArrived = true;
                        HasImpacted = showImpact;
                        core.gameObject.SetActive(false); shell.gameObject.SetActive(false);
                        trail.Stop(true, ParticleSystemStopBehavior.StopEmitting); trailSmoke.Stop(true, ParticleSystemStopBehavior.StopEmitting);
                        if (!showImpact)
                        {
                            yield return new WaitForSeconds(1f);
                            Destroy(gameObject);
                            yield break;
                        }
                        fire.Play(); smoke.Play(); embers.Play(); dust.Play(); pillar.Play(); flameRing.Play(); debris.Play();
                        foreach (var q in new[] { ringA, ringB, scorch, lava }) q.gameObject.SetActive(true);
                    }
                }
                else
                {
                    float lt = t - flyTime;
                    RingStep(ringA, rA, lt, 10f, 0f);
                    RingStep(ringB, rB, lt, 15f, .07f);
                    float ss = (3f + OutExpo(Mathf.Clamp01(lt / .3f)) * 6f) * size;
                    scorch.localScale = new Vector3(ss, ss, 1f);
                    SetColor(rS, new Color(1f, 1f, 1f, lt < 2.5f ? Mathf.Min(1f, lt * 8f) : Mathf.Max(0f, 1f - (lt - 2.5f) / 1.1f)));
                    float ls = (2f + OutExpo(Mathf.Clamp01(lt / .35f)) * 7f) * size;
                    lava.localScale = new Vector3(ls, ls, 1f);
                    float la = lt < .3f ? lt / .3f : Mathf.Max(0f, 1f - (lt - .3f) / 1.8f);
                    SetColor(rL, new Color(1f, Mathf.Max(.35f, 1f - lt * .5f), Mathf.Max(.2f, 1f - lt), la));
                }
                yield return null;
            }
            Destroy(gameObject);
        }

        void RingStep(Transform tr, Renderer r, float lt, float maxScale, float delay)
        {
            float x = lt - delay;
            if (x <= 0f || x > .8f) { tr.gameObject.SetActive(false); return; }
            tr.gameObject.SetActive(true);
            float s = (OutExpo(x / .8f) * maxScale + .5f) * size;
            tr.localScale = new Vector3(s, s, 1f);
            var c = ringMat.GetColor(BaseColor); c.a = .6f * (1f - x / .8f); SetColor(r, c);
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
            ps.useAutoRandomSeed = false; ps.randomSeed = (uint)visualRandom.Next(1, int.MaxValue);
            var em = ps.emission; em.rateOverTime = 0f;
            var col = ps.colorOverLifetime; col.enabled = true; col.color = new ParticleSystem.MinMaxGradient(grad);
            var pr = ps.GetComponent<ParticleSystemRenderer>(); pr.sharedMaterial = mat; pr.shadowCastingMode = ShadowCastingMode.Off;
            return ps;
        }
        static void SetLoop(ParticleSystem ps, bool loop) { var m = ps.main; m.loop = loop; }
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
        static void Shrink(ParticleSystem ps)
        {
            var s = ps.sizeOverLifetime; s.enabled = true;
            s.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, .15f));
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
        Transform Sphere(Transform parent, Material mat, float diameter)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false); go.transform.localScale = Vector3.one * diameter * size;
            var mr = go.GetComponent<MeshRenderer>(); mr.sharedMaterial = mat; mr.shadowCastingMode = ShadowCastingMode.Off;
            return go.transform;
        }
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
            var v = new Vector3[24]; var t = new int[24];
            for (int i = 0; i < 8; i++)
            {
                Vector3 a = p[f[i, 0]], b = p[f[i, 1]], c = p[f[i, 2]];
                if (Vector3.Dot(Vector3.Cross(b - a, c - a), a + b + c) < 0f) (b, c) = (c, b);
                v[i * 3] = a * .5f; v[i * 3 + 1] = b * .5f; v[i * 3 + 2] = c * .5f;
                t[i * 3] = i * 3; t[i * 3 + 1] = i * 3 + 1; t[i * 3 + 2] = i * 3 + 2;
            }
            var m = new Mesh { name = "Rock", vertices = v, triangles = t };
            m.RecalculateNormals(); return m;
        }

        static Texture2D NewTex(int s) => new Texture2D(s, s, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };

        Texture2D BlobTex(int s) // 带噪点的软火团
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
        static Texture2D DotTex(int s)
        {
            var tex = NewTex(s); var px = new Color32[s * s];
            for (int y = 0; y < s; y++) for (int x = 0; x < s; x++)
            {
                float d = new Vector2(x - s / 2f, y - s / 2f).magnitude / (s / 2f);
                px[y * s + x] = new Color32(255, 255, 255, (byte)(Mathf.Clamp01(1f - d * d) * 255));
            }
            tex.SetPixels32(px); tex.Apply(); return tex;
        }
        static Texture2D RingTex(int s)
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
        Texture2D ScorchTex(int s)
        {
            var tex = NewTex(s); var px = new Color32[s * s];
            float ox = RandomValue * 100f;
            for (int y = 0; y < s; y++) for (int x = 0; x < s; x++)
            {
                float d = new Vector2(x - s / 2f, y - s / 2f).magnitude / (s / 2f);
                float n = Mathf.PerlinNoise(ox + x * .03f, ox + y * .03f);
                float a = Mathf.Clamp01((1f - d) * 1.6f + (n - .5f) * .8f) * .95f;
                byte c = (byte)Mathf.Lerp(10, 32, d);
                px[y * s + x] = new Color32(c, (byte)(c * .55f), (byte)(c * .35f), (byte)(a * 255));
            }
            tex.SetPixels32(px); tex.Apply(); return tex;
        }
        Texture2D LavaTex(int s)
        {
            var tex = NewTex(s); var alpha = new float[s * s];
            void Stamp(float cx, float cy, float r)
            {
                int x0 = Mathf.Max(0, (int)(cx - r)), x1 = Mathf.Min(s - 1, (int)(cx + r)), y0 = Mathf.Max(0, (int)(cy - r)), y1 = Mathf.Min(s - 1, (int)(cy + r));
                for (int y = y0; y <= y1; y++) for (int x = x0; x <= x1; x++) if ((x - cx) * (x - cx) + (y - cy) * (y - cy) <= r * r) alpha[y * s + x] = 1f;
            }
            void Branch(Vector2 p, float a, float len, float w, int depth)
            {
                if (depth <= 0 || len < 2f) return;
                var n = p + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * len;
                int steps = Mathf.CeilToInt(len);
                for (int i = 0; i <= steps; i++) { var q = Vector2.Lerp(p, n, i / (float)steps); Stamp(q.x, q.y, w * .5f); }
                Branch(n, a + Range(-.35f, .35f), len * .8f, w * .75f, depth - 1);
                if (RandomValue < .5f) Branch(n, a + (RandomValue < .5f ? -1f : 1f) * Range(.5f, 1.1f), len * .5f, w * .6f, depth - 2);
            }
            float u = s / 1024f; var c = new Vector2(s / 2f, s / 2f);
            for (int i = 0; i < 14; i++) Branch(c, i / 14f * Mathf.PI * 2f + Range(0f, .4f), (45f + Range(0f, 25f)) * u, 9f * u + 1f, 8);
            float coreR = 140f * u;
            var px = new Color32[s * s];
            for (int y = 0; y < s; y++) for (int x = 0; x < s; x++)
            {
                float d = Vector2.Distance(new Vector2(x, y), c);
                float a = Mathf.Max(alpha[y * s + x], Mathf.Clamp01(1f - d / coreR));
                px[y * s + x] = new Color32(255, 255, 255, (byte)(a * 255));
            }
            tex.SetPixels32(px); tex.Apply(); return tex;
        }

        void OnDestroy()
        {
            foreach (var material in new[] { fireMat, smokeMat, emberMat, debrisMat, ballCoreMat,
                ballShellMat, ringMat, scorchMat, lavaMat }) if (material != null) Destroy(material);
            if (rockMesh != null) Destroy(rockMesh);
            foreach (var texture in textures) if (texture != null) Destroy(texture);
        }

        static float OutExpo(float t) => t >= 1f ? 1f : 1f - Mathf.Pow(2f, -10f * t);
    }

}
