using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace YuanQi3D.Battle
{
    // Adapted from the user-supplied FrostStrike.cs; original preserved in Reference/VFX.
    public sealed class FrostStrike : MonoBehaviour
    {
        [Header("外观")]
        public float size = .5f;
        public Color iceColor = new Color(0.62f, 0.88f, 1f);
        [Range(0, 1)] public float iceSmoothness = 0.92f;
        public int shardCount = 160;
        public int sparkCount = 300;

        public const float ImpactDelay = .22f, Lifetime = 3.2f;
        public const float ClashFlightDuration = .48f, ClashLifetime = ClashFlightDuration + 1.5f;
        const float Impact = ImpactDelay, Life = Lifetime;

        Mesh[] crystalMeshes;
        Mesh shardMesh;
        Material iceMat, shardMat, sparkMat, ringMat, crackMat;
        readonly System.Random visualRandom = new System.Random();
        readonly List<Texture2D> textures = new List<Texture2D>();
        Transform strikeRoot, lanceTransform;
        float fallHeight;
        bool showImpact;
        bool unscaled;
        float FrameDelta => unscaled ? Time.unscaledDeltaTime : Time.deltaTime;
        public bool HasImpacted { get; private set; }
        public bool IsClash { get; private set; }
        public bool HasClashed { get; private set; }
        public float ClashTime { get; private set; }
        public Vector3 ClashPoint { get; private set; }
        public Vector3 GroundPoint { get; private set; }
        public Vector3 LanceTip => lanceTransform != null
            ? lanceTransform.position + (IsClash ? lanceTransform.up * (2.3f * size) : -Vector3.up * (3.2f * size))
            : GroundPoint;

        float Range(float min, float max) => Mathf.Lerp(min, max, (float)visualRandom.NextDouble());
        int Range(int min, int max) => visualRandom.Next(min, max);
        float RandomValue => (float)visualRandom.NextDouble();

        public static FrostStrike Spawn(Transform owner, Vector3 ground, float headY, bool impact = true,
            bool useUnscaledTime = false)
        {
            var go = new GameObject("FrostStrike");
            go.transform.SetParent(owner, false);
            var effect = go.AddComponent<FrostStrike>();
            effect.GroundPoint = ground;
            effect.fallHeight = Mathf.Max(2f, headY - ground.y + 2.4f);
            effect.showImpact = impact;
            effect.unscaled = useUnscaledTime;
            effect.StartCoroutine(effect.StrikeRoutine(ground));
            return effect;
        }

        public static FrostStrike SpawnClash(Transform owner, Vector3 origin, Vector3 contact, bool burst,
            bool useUnscaledTime)
        {
            var go = new GameObject("FrostStrike clash");
            go.transform.SetParent(owner, false);
            var effect = go.AddComponent<FrostStrike>();
            effect.IsClash = true;
            effect.ClashPoint = contact;
            effect.unscaled = useUnscaledTime;
            effect.StartCoroutine(effect.ClashRoutine(origin, contact, burst));
            return effect;
        }

        IEnumerator ClashRoutine(Vector3 origin, Vector3 contact, bool burst)
        {
            var root = strikeRoot = new GameObject("FrostStrike_ClashFX").transform;
            root.SetParent(transform, false);
            root.position = contact;
            root.rotation = Quaternion.identity;
            Vector3 direction = (contact - origin).normalized;
            var lance = lanceTransform = Piece(root, crystalMeshes[0], iceMat);
            lance.name = "Opposing ice lance";
            lance.rotation = Quaternion.FromToRotation(Vector3.up, direction);
            lance.localScale = new Vector3(.40f, 2.3f, .40f) * size;
            lance.position = origin - direction * (2.3f * size);
            var trail = lance.gameObject.AddComponent<TrailRenderer>();
            trail.sharedMaterial = sparkMat;
            trail.time = .16f; trail.startWidth = .20f; trail.endWidth = .01f;
            trail.startColor = new Color(.55f, .9f, 1f, .65f);
            trail.endColor = new Color(.65f, .95f, 1f, 0f);
            trail.shadowCastingMode = ShadowCastingMode.Off;

            while (ClashTime < ClashFlightDuration)
            {
                float k = Mathf.SmoothStep(0f, 1f, ClashTime / ClashFlightDuration);
                lance.position = Vector3.Lerp(origin, contact, k) - direction * (2.3f * size);
                yield return null;
                ClashTime += FrameDelta;
            }
            lance.position = contact - direction * (2.3f * size);
            HasClashed = true;
            lance.gameObject.SetActive(false);
            Transform ring = null;
            if (burst)
            {
                var shards = MakeShards(root);
                var collision = shards.collision; collision.enabled = false;
                var main = shards.main;
                main.startLifetime = new ParticleSystem.MinMaxCurve(.65f, 1.2f);
                main.startSpeed = new ParticleSystem.MinMaxCurve(1.8f, 4.8f);
                main.gravityModifier = .7f;
                var shape = shards.shape; shape.shapeType = ParticleSystemShapeType.Sphere; shape.radius = .10f;
                var emission = shards.emission; emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 80) });
                shards.transform.localPosition = Vector3.zero;
                var sparks = MakeSparks(root);
                shape = sparks.shape; shape.shapeType = ParticleSystemShapeType.Sphere; shape.radius = .12f;
                sparks.transform.localPosition = Vector3.zero;
                shards.Play(); sparks.Play();
                ring = Quad(root, ringMat, 0f);
                ring.name = "Ice clash shockwave";
                ring.rotation = Quaternion.LookRotation(direction);
            }
            while (ClashTime < ClashLifetime)
            {
                float after = ClashTime - ClashFlightDuration;
                if (ring != null)
                {
                    ring.localScale = Vector3.one * (.3f + Mathf.Sqrt(after) * 3.2f);
                    SetAlpha(ring.GetComponent<Renderer>(), new Color(.65f, .95f, 1f),
                        Mathf.Max(0f, 1f - after / .6f) * .7f);
                    ring.gameObject.SetActive(after < .6f);
                }
                yield return null;
                ClashTime += FrameDelta;
            }
            Destroy(gameObject);
        }

        static Material LoadMaterial(string name)
        {
            var source = Resources.Load<Material>("YuanQi/Battle/VFX/FrostStrike/" + name);
            if (source == null) throw new System.InvalidOperationException("Missing FrostStrike material: " + name);
            return new Material(source) { name = "FrostStrike " + name + " (runtime)" };
        }

        Texture2D Track(Texture2D texture) { textures.Add(texture); return texture; }
        MaterialPropertyBlock mpb;
        static readonly int BaseColor = Shader.PropertyToID("_BaseColor");

        // ---------------- 初始化 ----------------
        void Awake()
        {
            mpb = new MaterialPropertyBlock();
            crystalMeshes = new Mesh[6];
            for (int i = 0; i < crystalMeshes.Length; i++) crystalMeshes[i] = CrystalMesh(5 + Range(0, 3));
            shardMesh = ShardMesh();

            iceMat = LoadMaterial("Ice");
            iceMat.SetColor(BaseColor, iceColor);
            iceMat.SetFloat("_Smoothness", iceSmoothness);
            iceMat.SetFloat("_Metallic", 0f);

            shardMat = LoadMaterial("Shards");
            shardMat.SetColor(BaseColor, iceColor);
            shardMat.SetFloat("_Smoothness", iceSmoothness);

            sparkMat = Transparent("Sparks", Track(SparkTex(64)), new Color(0.85f, 0.96f, 1f, 0.6f));
            ringMat  = Transparent("Surface", Track(RingTex(256)), new Color(0.75f, 0.92f, 1f, 1f));
            crackMat = Transparent("Surface", Track(CrackTex(512)), new Color(0.8f, 0.95f, 1f, 1f));
        }

        // ---------------- 主流程 ----------------
        IEnumerator StrikeRoutine(Vector3 pos)
        {
            var root = strikeRoot = new GameObject("FrostStrike_FX").transform;
            root.SetParent(transform, false);
            root.position = pos;
            root.rotation = Quaternion.identity;

            // 1) 天降冰锥
            var lance = lanceTransform = Piece(root, crystalMeshes[0], iceMat);
            lance.name = "Overhead ice lance";
            lance.localRotation = Quaternion.Euler(180f, 0f, 0f);
            lance.localScale = new Vector3(0.35f, 3.2f, 0.35f) * size;

            // 2) 三圈冰刺
            var spikes = new List<(Transform tr, float h, float w, float delay)>();
            (int n, float r, float h0, float h1, float w)[] rings = { (7, .3f, 3.2f, 4.6f, .45f), (14, 1.4f, 1.6f, 2.8f, .32f), (22, 2.8f, .6f, 1.5f, .22f) };
            for (int ri = 0; ri < rings.Length; ri++)
            {
                var ring = rings[ri];
                for (int i = 0; i < ring.n; i++)
                {
                    float a = i / (float)ring.n * Mathf.PI * 2f + Range(0f, .4f);
                    float r = (ring.r + Range(0f, .6f)) * size;
                    Vector3 outDir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                    float tilt = .25f + ri * .25f + Range(0f, .2f);
                    var tr = Piece(root, crystalMeshes[Range(0, crystalMeshes.Length)], iceMat);
                    tr.localPosition = outDir * r + Vector3.down * .1f * size;
                    Vector3 axis = Vector3.up * Mathf.Cos(tilt) + outDir * Mathf.Sin(tilt);
                    tr.localRotation = Quaternion.FromToRotation(Vector3.up, axis) * Quaternion.Euler(0f, Range(0f, 360f), 0f);
                    tr.localScale = Vector3.zero;
                    spikes.Add((tr, Range(ring.h0, ring.h1) * size, ring.w * Range(.7f, 1.3f) * size, Impact + ri * .05f + Range(0f, .04f)));
                }
            }

            // 3) 冲击环 ×2、地面冰裂纹
            var ringA = Quad(root, ringMat, .05f); var ringB = Quad(root, ringMat, .07f);
            var crack = Quad(root, crackMat, .02f);
            crack.localRotation = Quaternion.Euler(90f, Range(0f, 360f), 0f);
            ringA.gameObject.SetActive(false); ringB.gameObject.SetActive(false); crack.gameObject.SetActive(false);

            // 4) 粒子：碎冰 + 冰晶
            var shards = MakeShards(root);
            var sparks = MakeSparks(root);

            float t = 0f; bool hit = false;
            var rA = ringA.GetComponent<Renderer>(); var rB = ringB.GetComponent<Renderer>(); var rC = crack.GetComponent<Renderer>();
            while (t < Life)
            {
                t += FrameDelta;
                float lt = t - Impact;

                // 冰锥下落
                float k = Mathf.Clamp01(t / Impact);
                lance.localPosition = Vector3.up * (fallHeight * (1f - k * k) + 3.2f * size + (showImpact ? 0f : 1.2f));
                lance.gameObject.SetActive(t < Impact + .04f);

                if (!showImpact && t >= Impact) break;
                if (!hit && lt >= 0f)
                {
                    hit = true; HasImpacted = true;
                    shards.Play(); sparks.Play();
                    ringA.gameObject.SetActive(true); ringB.gameObject.SetActive(true); crack.gameObject.SetActive(true);
                }

                // 冰刺生长 + 融化
                float melt = t > 2.2f ? Mathf.Max(0f, 1f - (t - 2.2f) / .8f) : 1f;
                foreach (var s in spikes)
                {
                    float st = t - s.delay; if (st < 0f) continue;
                    float g = OutBack(Mathf.Clamp01(st / .28f));
                    s.tr.localScale = new Vector3(s.w * melt, s.h * g * melt, s.w * melt);
                }

                if (hit)
                {
                    RingStep(ringA, rA, lt, 11f, 0f);
                    RingStep(ringB, rB, lt, 16f, .08f);
                    float cs = (2f + OutExpo(Mathf.Clamp01(lt / .35f)) * 10f) * size;
                    crack.localScale = new Vector3(cs, cs, 1f);
                    float ca = .55f * (lt < 1.6f ? Mathf.Min(1f, lt * 6f) : Mathf.Max(0f, 1f - (lt - 1.6f) / 1.4f));
                    SetAlpha(rC, crackMat.GetColor(BaseColor), ca);
                }
                yield return null;
            }
            Destroy(gameObject);
        }

        void RingStep(Transform tr, Renderer r, float lt, float maxScale, float delay)
        {
            float x = lt - delay;
            if (x <= 0f || x > .9f) { tr.gameObject.SetActive(false); return; }
            tr.gameObject.SetActive(true);
            float s = (OutExpo(x / .9f) * maxScale + .5f) * size;
            tr.localScale = new Vector3(s, s, 1f);
            SetAlpha(r, ringMat.GetColor(BaseColor), .5f * (1f - x / .9f));
        }

        void SetAlpha(Renderer r, Color c, float a)
        {
            c.a = a; r.GetPropertyBlock(mpb); mpb.SetColor(BaseColor, c); r.SetPropertyBlock(mpb);
        }

        // ---------------- 粒子 ----------------
        ParticleSystem MakeShards(Transform parent)
        {
            var ps = NewPS(parent, "Shards", .5f);
            var main = ps.main;
            main.duration = 1f; main.loop = false; main.playOnAwake = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(2.2f, 3f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(5f * size, 13f * size);
            main.startSize = new ParticleSystem.MinMaxCurve(.06f * size, .3f * size);
            main.startRotation3D = true;
            main.startRotationX = main.startRotationY = main.startRotationZ = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.gravityModifier = 2.2f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = shardCount + 10;

            var em = ps.emission; em.rateOverTime = 0f; em.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)shardCount) });
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Cone; sh.angle = 65f; sh.radius = .3f * size; sh.rotation = new Vector3(-90f, 0f, 0f);

            var rot = ps.rotationOverLifetime; rot.enabled = true; rot.separateAxes = true;
            rot.x = rot.y = rot.z = new ParticleSystem.MinMaxCurve(-12f, 12f);

            var col = ps.collision; col.enabled = true; col.type = ParticleSystemCollisionType.Planes;
            col.SetPlane(0, parent); col.bounce = .3f; col.dampen = .5f; col.lifetimeLoss = 0f; col.radiusScale = .5f;

            var sol = ps.sizeOverLifetime; sol.enabled = true;
            sol.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(.8f, 1f), new Keyframe(1f, 0f)));

            var pr = ps.GetComponent<ParticleSystemRenderer>();
            pr.renderMode = ParticleSystemRenderMode.Mesh; pr.mesh = shardMesh; pr.sharedMaterial = shardMat;
            pr.alignment = ParticleSystemRenderSpace.World;
            return ps;
        }

        ParticleSystem MakeSparks(Transform parent)
        {
            var ps = NewPS(parent, "Sparks", .5f);
            var main = ps.main;
            main.duration = 1f; main.loop = false; main.playOnAwake = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(.8f, 1.5f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(5f * size, 16f * size);
            main.startSize = new ParticleSystem.MinMaxCurve(.12f * size, .35f * size);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.gravityModifier = .3f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = sparkCount + 10;

            var em = ps.emission; em.rateOverTime = 0f; em.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)sparkCount) });
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Cone; sh.angle = 80f; sh.radius = .4f * size; sh.rotation = new Vector3(-90f, 0f, 0f);

            var lim = ps.limitVelocityOverLifetime; lim.enabled = true; lim.limit = 0f; lim.dampen = .08f;

            var grad = new Gradient();
            grad.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                         new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0f, 1f) });
            var col = ps.colorOverLifetime; col.enabled = true; col.color = new ParticleSystem.MinMaxGradient(grad);

            var pr = ps.GetComponent<ParticleSystemRenderer>();
            pr.renderMode = ParticleSystemRenderMode.Billboard; pr.sharedMaterial = sparkMat;
            return ps;
        }

        ParticleSystem NewPS(Transform parent, string name, float y)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = Vector3.up * y * size;
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main; main.useUnscaledTime = unscaled;
            return ps;
        }

        // ---------------- 物体 ----------------
        Transform Piece(Transform parent, Mesh mesh, Material mat)
        {
            var go = new GameObject("Ice");
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>(); mr.sharedMaterial = mat;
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

        // ---------------- 程序化网格 ----------------
        Mesh CrystalMesh(int sides)
        {
            var v = new List<Vector3>(); var tris = new List<int>();
            Vector3 center = new Vector3(0f, .4f, 0f);
            Vector3 apex = new Vector3(Range(-.05f, .05f), 1f, Range(-.05f, .05f));
            var baseR = new Vector3[sides]; var mid = new Vector3[sides];
            float shoulder = Range(.55f, .78f);
            for (int i = 0; i < sides; i++)
            {
                float a = i * Mathf.PI * 2f / sides + Range(-.15f, .15f);
                float r = Range(.8f, 1.15f);
                baseR[i] = new Vector3(Mathf.Cos(a) * r, 0f, Mathf.Sin(a) * r);
                mid[i] = new Vector3(baseR[i].x * .85f, shoulder, baseR[i].z * .85f);
            }
            void Tri(Vector3 a, Vector3 b, Vector3 c)
            {
                if (Vector3.Dot(Vector3.Cross(b - a, c - a), (a + b + c) / 3f - center) < 0f) (b, c) = (c, b);
                int n = v.Count; v.Add(a); v.Add(b); v.Add(c); tris.Add(n); tris.Add(n + 1); tris.Add(n + 2);
            }
            for (int i = 0; i < sides; i++)
            {
                int j = (i + 1) % sides;
                Tri(baseR[i], baseR[j], mid[j]); Tri(baseR[i], mid[j], mid[i]);
                Tri(mid[i], mid[j], apex);
                Tri(Vector3.zero, baseR[j], baseR[i]);
            }
            var m = new Mesh { name = "Crystal" };
            m.SetVertices(v); m.SetTriangles(tris, 0); m.RecalculateNormals(); m.RecalculateBounds();
            return m;
        }

        static Mesh ShardMesh()
        {
            Vector3[] p = { new Vector3(1, 1, 1), new Vector3(-1, -1, 1), new Vector3(-1, 1, -1), new Vector3(1, -1, -1) };
            int[][] f = { new[] { 0, 1, 2 }, new[] { 0, 3, 1 }, new[] { 0, 2, 3 }, new[] { 1, 3, 2 } };
            var v = new List<Vector3>(); var t = new List<int>();
            foreach (var face in f)
            {
                Vector3 a = p[face[0]] * .5f, b = p[face[1]] * .5f, c = p[face[2]] * .5f;
                if (Vector3.Dot(Vector3.Cross(b - a, c - a), a + b + c) < 0f) (b, c) = (c, b);
                int n = v.Count; v.Add(a); v.Add(b); v.Add(c); t.Add(n); t.Add(n + 1); t.Add(n + 2);
            }
            var m = new Mesh { name = "Shard" };
            m.SetVertices(v); m.SetTriangles(t, 0); m.RecalculateNormals();
            return m;
        }

        // ---------------- 程序化贴图 ----------------
        static Texture2D NewTex(int s) => new Texture2D(s, s, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };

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

        static Texture2D SparkTex(int s)
        {
            var tex = NewTex(s); var px = new Color32[s * s];
            for (int y = 0; y < s; y++) for (int x = 0; x < s; x++)
            {
                Vector2 p = new Vector2(x - s / 2f, y - s / 2f) / (s / 2f);
                float d = p.magnitude, ang = Mathf.Atan2(p.y, p.x);
                float star = Mathf.Pow(Mathf.Abs(Mathf.Cos(ang * 3f)), 40f) * Mathf.Clamp01(1f - d);
                float a = Mathf.Clamp01(Mathf.Clamp01(1f - d * 3f) + star);
                px[y * s + x] = new Color32(255, 255, 255, (byte)(a * 255));
            }
            tex.SetPixels32(px); tex.Apply(); return tex;
        }

        Texture2D CrackTex(int s)
        {
            var tex = NewTex(s); var alpha = new float[s * s];
            for (int y = 0; y < s; y++) for (int x = 0; x < s; x++)
            {
                float d = new Vector2(x - s / 2f, y - s / 2f).magnitude / (s / 2f);
                alpha[y * s + x] = d > 1f ? 0f : Mathf.Lerp(.45f, 0f, Mathf.Clamp01(d / 1f)) * (d < .35f ? 1f : .6f);
            }
            void Stamp(float cx, float cy, float r)
            {
                int x0 = Mathf.Max(0, (int)(cx - r)), x1 = Mathf.Min(s - 1, (int)(cx + r));
                int y0 = Mathf.Max(0, (int)(cy - r)), y1 = Mathf.Min(s - 1, (int)(cy + r));
                for (int y = y0; y <= y1; y++) for (int x = x0; x <= x1; x++)
                    if ((x - cx) * (x - cx) + (y - cy) * (y - cy) <= r * r) alpha[y * s + x] = 1f;
            }
            void Line(Vector2 a, Vector2 b, float w)
            {
                int steps = Mathf.CeilToInt(Vector2.Distance(a, b));
                for (int i = 0; i <= steps; i++) { var p = Vector2.Lerp(a, b, i / (float)Mathf.Max(1, steps)); Stamp(p.x, p.y, w * .5f); }
            }
            void Branch(Vector2 p, float a, float len, float w, int depth)
            {
                if (depth <= 0 || len < 3f) return;
                var n = p + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * len;
                Line(p, n, w);
                Branch(n, a + Range(-.3f, .3f), len * .82f, w * .78f, depth - 1);
                if (RandomValue < .55f) Branch(n, a + (RandomValue < .5f ? -1f : 1f) * Range(.5f, 1.1f), len * .55f, w * .6f, depth - 2);
            }
            var c = new Vector2(s / 2f, s / 2f);
            float u = s / 1024f;
            for (int i = 0; i < 18; i++) Branch(c, i / 18f * Mathf.PI * 2f + Range(0f, .3f), (50f + Range(0f, 25f)) * u, 6f * u + 1f, 8);
            var px = new Color32[s * s];
            for (int i = 0; i < px.Length; i++) px[i] = new Color32(255, 255, 255, (byte)(Mathf.Clamp01(alpha[i]) * 255));
            tex.SetPixels32(px); tex.Apply(); return tex;
        }

        // ---------------- 缓动 ----------------
        static float OutExpo(float t) => t >= 1f ? 1f : 1f - Mathf.Pow(2f, -10f * t);
        static float OutBack(float t) { const float c = 2.2f; float x = t - 1f; return 1f + (c + 1f) * x * x * x + c * x * x; }
        void OnDisable()
        {
            StopAllCoroutines();
            if (strikeRoot != null) { strikeRoot.gameObject.SetActive(false); Destroy(strikeRoot.gameObject); }
        }

        void OnDestroy()
        {
            if (crystalMeshes != null) foreach (var mesh in crystalMeshes) if (mesh != null) Destroy(mesh);
            if (shardMesh != null) Destroy(shardMesh);
            foreach (var material in new[] { iceMat, shardMat, sparkMat, ringMat, crackMat })
                if (material != null) Destroy(material);
            foreach (var texture in textures) if (texture != null) Destroy(texture);
        }

    }
}
