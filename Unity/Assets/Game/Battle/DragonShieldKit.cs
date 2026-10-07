// DragonShieldKit.cs —— 龙盾公用部分（DragonShield.cs 与 DragonShieldBlock.cs 共用）
// 球面弯曲盾面网格、全息材质、落地光带、加色/普通粒子、音效播放器。
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace YuanQi3D.Battle
{
public static class DragonShieldKit
{
    public static readonly int ID_BaseColor = Shader.PropertyToID("_BaseColor");
    public static readonly int ID_TimeS = Shader.PropertyToID("_TimeS"), ID_Reveal = Shader.PropertyToID("_Reveal"), ID_Fade = Shader.PropertyToID("_Fade"),
        ID_Alpha = Shader.PropertyToID("_Alpha"), ID_HitT = Shader.PropertyToID("_HitT"), ID_HitPos = Shader.PropertyToID("_HitPos"),
        ID_Wobble = Shader.PropertyToID("_Wobble"), ID_Pulse = Shader.PropertyToID("_Pulse"), ID_Aspect = Shader.PropertyToID("_Aspect"),
        ID_Origin = Shader.PropertyToID("_Origin"), ID_ColA = Shader.PropertyToID("_ColA"), ID_ColB = Shader.PropertyToID("_ColB");

    public static Material Template(string name)
    {
        var result = Resources.Load<Material>("YuanQi/Battle/VFX/DragonShield/" + name);
        if (!result) throw new System.InvalidOperationException("Missing dragon shield material: " + name);
        return result;
    }
    // 盾面参数：球心 C、半径 R、朝向 F（盾面中心的外法线）、横向 ±A、纵向 -B1..+B2（弧度）。全部在特效根节点的本地坐标里。
    public class Panel
    {
        public Vector3 C, F, U, Rt; public float R, A, B1, B2;
        public Panel(Vector3 c, float r, Vector3 f, float a, float b1, float b2)
        {
            C = c; R = r; A = a; B1 = b1; B2 = b2; F = f.normalized;
            U = Vector3.up - F * F.y; if (U.sqrMagnitude < 1e-4f) U = Vector3.right; U.Normalize();
            Rt = Vector3.Cross(F, U).normalized;
        }
        public Vector3 Dir(float a, float b) => F * (Mathf.Cos(b) * Mathf.Cos(a)) + Rt * (Mathf.Cos(b) * Mathf.Sin(a)) + U * Mathf.Sin(b);
        public Vector3 Point(float a, float b) => C + Dir(a, b) * R;
        public Vector3 RandPoint(System.Random rng) => Point(Lerp(rng, -A, A), Lerp(rng, -B1, B2));
        public float Aspect => 2 * A * Mathf.Cos((B2 - B1) / 2) / (B1 + B2);
    }
    public static bool Contact(Panel p, Vector3 point, out float depth, out Vector3 surface)
    {
        Vector3 relative = point - p.C;
        float radius = relative.magnitude;
        if (radius < .0001f) { depth = -1; surface = point; return false; }
        Vector3 dir = relative / radius;
        float a = Mathf.Atan2(Vector3.Dot(dir,p.Rt), Vector3.Dot(dir,p.F));
        float b = Mathf.Asin(Mathf.Clamp(Vector3.Dot(dir,p.U),-1,1));
        surface = p.C + dir * p.R; surface.y = Mathf.Max(.015f,surface.y);
        depth = p.R + .02f - radius;
        return Mathf.Abs(a) <= p.A && b >= -p.B1 && b <= p.B2 && point.y >= .015f;
    }
    static float Lerp(System.Random rng, float a, float b) => a + (float)rng.NextDouble() * (b - a);

    public static Mesh BuildPanelMesh(Panel p)
    {
        const int NA = 64, NB = 44;
        var pos = new Vector3[(NA + 1) * (NB + 1)]; var nrm = new Vector3[pos.Length]; var uv = new Vector2[pos.Length];
        for (int j = 0; j <= NB; j++) for (int i = 0; i <= NA; i++)
        {
            float a = -p.A + 2 * p.A * i / NA, b = -p.B1 + (p.B1 + p.B2) * j / NB;
            var v = p.Point(a, b); if (v.y < .015f) v.y = .015f;
            int k = j * (NA + 1) + i; pos[k] = v; nrm[k] = (v - p.C).normalized; uv[k] = new Vector2((float)i / NA, (float)j / NB);
        }
        var idx = new List<int>(NA * NB * 6);
        for (int j = 0; j < NB; j++) for (int i = 0; i < NA; i++)
        {
            int k = j * (NA + 1) + i;
            idx.Add(k); idx.Add(k + NA + 1); idx.Add(k + 1); idx.Add(k + 1); idx.Add(k + NA + 1); idx.Add(k + NA + 2);
        }
        var m = new Mesh { name = "DragonShieldPanel" };
        m.vertices = pos; m.normals = nrm; m.uv = uv; m.SetTriangles(idx, 0); m.RecalculateBounds();
        var bnd = m.bounds; bnd.Expand(.3f); m.bounds = bnd;   // 涟漪顶点位移留余量
        return m;
    }

    public static Material NewShieldMaterial(Material template, Panel p, Color colA, Color colB)
    {
        var m = new Material(template);
        m.SetColor(ID_ColA, colA); m.SetColor(ID_ColB, colB);
        m.SetFloat(ID_Aspect, p.Aspect); m.SetVector(ID_Origin, new Vector4(.5f, 0, 0, 0));
        m.SetFloat(ID_Reveal, 0); m.SetFloat(ID_Fade, 0); m.SetFloat(ID_Alpha, 1); m.SetFloat(ID_HitT, -1);
        m.SetVector(ID_HitPos, new Vector4(0, -99, 0, 0)); m.SetFloat(ID_Wobble, 1); m.SetFloat(ID_Pulse, 0);
        return m;
    }

    // 落地光带：贴地的柔光片，宽度方向沿盾面横向
    public static Renderer MakeBaseGlow(Panel p, Transform root, Material additiveBase, Mesh flatQuad)
    {
        var go = new GameObject("ShieldBaseGlow", typeof(MeshFilter), typeof(MeshRenderer));
        go.transform.SetParent(root, false);
        var bc = p.Point(0, -p.B1); go.transform.localPosition = new Vector3(bc.x, .02f, bc.z);
        var fh = new Vector3(p.F.x, 0, p.F.z); if (fh.sqrMagnitude < 1e-4f) fh = Vector3.forward;
        go.transform.localRotation = Quaternion.LookRotation(Vector3.Cross(p.Rt, Vector3.up).sqrMagnitude > 1e-4f ? Vector3.Cross(p.Rt, Vector3.up) : fh.normalized, Vector3.up);
        go.transform.localScale = new Vector3(p.R * 2 * Mathf.Sin(p.A) * 1.3f, 1, .9f);
        go.GetComponent<MeshFilter>().sharedMesh = flatQuad;
        var mr = go.GetComponent<MeshRenderer>(); mr.shadowCastingMode = ShadowCastingMode.Off;
        mr.material = new Material(additiveBase);
        return mr;
    }

    // ---------------- 材质/贴图/网格小工具 ----------------
    public static Material ParticleMat(Material template, Texture tex, bool additive)
    {
        var m = new Material(template);
        if (tex) m.SetTexture("_BaseMap", tex);
        m.SetColor(ID_BaseColor, Color.white);
        MakeTransparent(m, additive); m.SetFloat("_Cull", (float)CullMode.Off);
        return m;
    }
    public static void MakeTransparent(Material m, bool additive)
    {
        m.SetFloat("_Surface", 1); m.SetFloat("_Blend", additive ? 2 : 0);
        m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha); m.SetFloat("_DstBlend", (float)(additive ? BlendMode.One : BlendMode.OneMinusSrcAlpha));
        m.SetFloat("_SrcBlendAlpha", (float)BlendMode.One); m.SetFloat("_DstBlendAlpha", (float)(additive ? BlendMode.One : BlendMode.OneMinusSrcAlpha));
        m.SetFloat("_ZWrite", 0); m.SetOverrideTag("RenderType", "Transparent");
        m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); m.DisableKeyword("_ALPHAPREMULTIPLY_ON");
        if (additive) m.EnableKeyword("_BLENDMODE_ADD"); else m.DisableKeyword("_BLENDMODE_ADD");
        m.renderQueue = (int)RenderQueue.Transparent;
    }
    public static Texture2D SoftTex()
    {
        const int w = 128; var softTex = new Texture2D(w, w, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, name = "SoftDot" };
        var px = new Color[w * w];
        for (int y = 0; y < w; y++) for (int x = 0; x < w; x++)
        {
            float d = Vector2.Distance(new Vector2(x + .5f, y + .5f), new Vector2(w / 2f, w / 2f)) / (w / 2f);
            px[y * w + x] = new Color(1, 1, 1, Mathf.Clamp01(1 - d));
        }
        softTex.SetPixels(px); softTex.Apply(); return softTex;
    }
    public static Mesh Quad(Vector3 origin, Vector3 u, Vector3 v)
    {
        var m = new Mesh();
        m.vertices = new[] { origin, origin + u, origin + v, origin + u + v };
        m.uv = new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 1), new Vector2(1, 1) };
        m.colors = new[] { Color.white, Color.white, Color.white, Color.white };
        m.triangles = new[] { 0, 2, 1, 1, 2, 3 };
        m.RecalculateNormals(); m.RecalculateBounds(); return m;
    }
    public static Color Hex(int rgb) => new Color32((byte)(rgb >> 16), (byte)(rgb >> 8 & 255), (byte)(rgb & 255), 255);
    public static float Seg(float t, float a, float b) => Mathf.Clamp01((t - a) / (b - a));
    public static float EaseOut(float t) => 1 - Mathf.Pow(1 - t, 3);
}

// ---------------- 交叉柔光面（加色光点 / 普通烟尘，无相机依赖） ----------------
public class FxBillboards
{
    class P { public Transform tr; public Renderer r; public Vector3 vel; public float life, t, s0, s1, alpha, grav, drag; public Color col; }
    readonly List<P> list = new List<P>();
    readonly Material addMat, alphaMat; readonly Texture2D texture; readonly Mesh quad; readonly MaterialPropertyBlock mpb = new MaterialPropertyBlock();
    public float scale = 1;

    public FxBillboards(Material template)
    {
        var tex = texture = DragonShieldKit.SoftTex();
        addMat = DragonShieldKit.ParticleMat(template, tex, true);
        alphaMat = DragonShieldKit.ParticleMat(template, tex, false);
        // Crossed soft planes remain readable without observing or steering a camera.
        quad = new Mesh { name = "DragonShieldMoteCross" };
        quad.vertices = new[] { new Vector3(-.5f,-.5f,0), new Vector3(.5f,-.5f,0), new Vector3(-.5f,.5f,0), new Vector3(.5f,.5f,0),
            new Vector3(0,-.5f,-.5f), new Vector3(0,-.5f,.5f), new Vector3(0,.5f,-.5f), new Vector3(0,.5f,.5f) };
        quad.uv = new[] { Vector2.zero, Vector2.right, Vector2.up, Vector2.one, Vector2.zero, Vector2.right, Vector2.up, Vector2.one };
        quad.colors = new[] { Color.white,Color.white,Color.white,Color.white,Color.white,Color.white,Color.white,Color.white };
        quad.triangles = new[] { 0,2,1,1,2,3,4,6,5,5,6,7 }; quad.RecalculateBounds();
    }
    // 位置/速度为世界坐标；尺寸与重力按 scale 缩放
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
            p.tr.localScale = Vector3.one * (p.s0 + (p.s1 - p.s0) * DragonShieldKit.EaseOut(k));
            var c = p.col; c.a = p.alpha * Mathf.Min(1, k * 6) * (1 - k);
            mpb.SetColor(DragonShieldKit.ID_BaseColor, c); p.r.SetPropertyBlock(mpb);
        }
    }
    public void Clear() { foreach (var p in list) if (p.tr) Object.Destroy(p.tr.gameObject); list.Clear(); }
    public void Dispose() { Clear(); Object.Destroy(addMat); Object.Destroy(alphaMat); Object.Destroy(quad); Object.Destroy(texture); }
}

// Sources and generated clips belong to the effect; cancellation stops both immediately.
public sealed class FxAudio : System.IDisposable
{
    readonly AudioSource one, hum;
    readonly DragonSfx synthesis = new DragonSfx();
    float humTarget, humFadeSpeed = 4;
    public bool enabled = true;
    public float volume = .55f;
    public AudioClip LastClip { get; private set; }
    public bool HumPlaying => hum != null && hum.isPlaying;
    public FxAudio(GameObject host, float spatialBlend)
    {
        one = host.AddComponent<AudioSource>(); one.playOnAwake = false; one.spatialBlend = spatialBlend;
        hum = host.AddComponent<AudioSource>(); hum.playOnAwake = false; hum.loop = true; hum.spatialBlend = spatialBlend;
    }
    public void Play(string name, bool slow = false)
    {
        if (!enabled || one == null) return;
        LastClip = synthesis.Get(name, slow); one.PlayOneShot(LastClip, volume);
    }
    public void HumStart(bool slow = false)
    {
        if (!enabled || hum == null) return;
        hum.clip = synthesis.Get("hum", slow); hum.volume = 0; hum.Play(); humTarget = volume; humFadeSpeed = volume / .3f;
    }
    public void HumStop() { if (hum != null) { humTarget = 0; humFadeSpeed = Mathf.Max(.01f, hum.volume / .25f); } }
    public void Update(float dt)
    {
        if (hum == null || !hum.isPlaying) return;
        hum.volume = Mathf.MoveTowards(hum.volume, enabled ? humTarget : 0, humFadeSpeed * dt);
        if (hum.volume <= 0 && humTarget <= 0) hum.Stop();
    }
    public void Dispose()
    {
        if (one != null) { one.Stop(); Object.Destroy(one); }
        if (hum != null) { hum.Stop(); Object.Destroy(hum); }
        synthesis.Dispose();
    }
}
}
