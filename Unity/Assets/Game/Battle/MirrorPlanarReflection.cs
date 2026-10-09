// MirrorPlanarReflection.cs —— 镜像偏转 的真实平面反射（Unity 6 / URP 17.6）
// 对应网页版 three.js 的 Reflector：一台隐藏的反射相机，按镜面平面把当前相机镜像过去，用斜裁剪平面（oblique near plane）
// 只渲染镜面前方的场景，结果写进 RenderTexture，再由 "Hark/MirrorDeflectGlass" 着色器按屏幕坐标采样（带涟漪扭曲）。
//
// 【用法】MirrorDeflect.cs 会自动把它挂在镜面网格上并配置好，一般不需要手动设置。也可以单独挂在任何平面物体上：
//   该物体本地 localNormal（默认 -Z，即镜面朝向）为反射面法线、本地原点在镜面上；targetRenderer 的材质需要有
//   _ReflectionTex / _UsePlanar / _ReflFlipX 三个属性（Hark/MirrorDeflectGlass 带这三个）。
//
// 【渲染路径】（Inspector「renderPath」）
//   BeginCameraRendering（默认）：订阅 RenderPipelineManager.beginCameraRendering，在每台 Game / SceneView 相机渲染前
//     先渲染一次反射相机。Unity 6（UNITY_6000_0_OR_NEWER）用官方推荐的
//     RenderPipeline.SubmitRenderRequest + UniversalRenderPipeline.SingleCameraRequest；更早版本用 UniversalRenderPipeline.RenderSingleCamera。
//   LegacyRenderSingleCamera：在 beginCameraRendering 里强制用（已标记过时的）RenderSingleCamera —— 如果某个 Unity 6 小版本里
//     SubmitRenderRequest 在相机回调中嵌套调用有问题，可以切到这个。
//   LateUpdate：不嵌套在渲染回调里，而是在 LateUpdate（执行顺序 1000，晚于 MirrorDeflect 的相机运镜）里只给 sourceCamera / Camera.main
//     渲染一次（官方文档里 SubmitRenderRequest 的标准用法）；Scene 视图里镜子会显示主相机角度的反射。
//
// 【实现要点】
//   · 反射矩阵 R（平面 n·x + d = 0）：反射相机 worldToCamera = 主相机 worldToCamera × R；位置 / 朝向也镜像过去（给 URP 的 _WorldSpaceCameraPos、排序用）。
//   · 斜裁剪：Camera.CalculateObliqueMatrix(相机空间里的镜面平面)，裁掉镜子背后的物体；clipPlaneOffset 同网页 clipBias。
//   · 镜像会把三角形绕序反过来。这里不用 GL.invertCulling（Render Graph 下不可靠），而是把投影矩阵再左右翻一次（det 回正 → 绕序恢复），
//     着色器里对应用 u' = 1 - u 采样（_ReflFlipX = 1）。
//   · 渲染反射时隐藏镜面本身（hideWhileRendering，同 three.js Reflector 渲染时把自己设为不可见）。
//   · 相机在镜子背面 / 镜面不可见时跳过渲染。分辨率（默认 1024，同网页 textureWidth/Height）、MSAA（默认 4）、HDR、阴影都可调。
//   · 关闭 planarReflection（或 RenderTexture 不可用）时 _UsePlanar = 0：着色器改用 URP 的环境反射（最近的 Reflection Probe / 天空盒），
//     所以请在场景里放一个 Reflection Probe 作为回退。
// 风格：只是镜面里的真实反射，不加任何发光 / Bloom。
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

[DefaultExecutionOrder(1000)]
[DisallowMultipleComponent]
public class MirrorPlanarReflection : MonoBehaviour
{
    public enum RenderPath { BeginCameraRendering, LegacyRenderSingleCamera, LateUpdate }

    [Tooltip("真实平面反射（关掉 = 回退到 Reflection Probe / 环境反射）")] public bool planarReflection = true;
    public RenderPath renderPath = RenderPath.BeginCameraRendering;
    [Tooltip("反射贴图分辨率（正方形，同网页版 1024）")] [Range(64, 4096)] public int resolution = 1024;
    [Tooltip("反射贴图 MSAA（1 / 2 / 4 / 8）")] public int msaa = 4;
    [Tooltip("反射贴图用 HDR 格式（ARGBHalf）")] public bool hdr = true;
    [Tooltip("反射相机渲染阴影")] public bool renderShadows = true;
    [Tooltip("反射相机可见的层")] public LayerMask reflectLayers = ~0;
    [Tooltip("斜裁剪平面偏移（米，同网页 clipBias 0.002）")] public float clipPlaneOffset = .002f;
    [Tooltip("本地空间里的镜面法线（MirrorDeflect 的镜面朝本地 -Z）")] public Vector3 localNormal = Vector3.back;
    [Tooltip("采样反射贴图的材质所在渲染器（留空 = 本物体的 Renderer）")] public Renderer targetRenderer;
    [Tooltip("渲染反射时隐藏的渲染器（镜面自身）；留空 = targetRenderer")] public Renderer[] hideWhileRendering;
    [Tooltip("LateUpdate 模式下用的相机（留空 = Camera.main）")] public Camera sourceCamera;

    Camera reflCam; RenderTexture rt; int rtRes, rtMsaa; bool rtHdr;
    static bool s_Rendering;
    static readonly int ID_ReflTex = Shader.PropertyToID("_ReflectionTex"), ID_UsePlanar = Shader.PropertyToID("_UsePlanar"), ID_FlipX = Shader.PropertyToID("_ReflFlipX");

    public RenderTexture Texture => rt;
    public Camera ReflectionCamera => reflCam;

    void OnEnable() { RenderPipelineManager.beginCameraRendering += OnBeginCamera; }
    void OnDisable()
    {
        RenderPipelineManager.beginCameraRendering -= OnBeginCamera;
        SetMaterial(false);
        Release();
    }
    void OnDestroy() { Release(); if (reflCam) Destroy(reflCam.gameObject); reflCam = null; }

    Renderer Target => targetRenderer ? targetRenderer : GetComponent<Renderer>();

    void LateUpdate()
    {
        if (renderPath != RenderPath.LateUpdate) return;
        var cam = sourceCamera ? sourceCamera : Camera.main;
        if (cam) RenderFor(cam, default(ScriptableRenderContext), false);
    }

    void OnBeginCamera(ScriptableRenderContext ctx, Camera cam)
    {
        if (renderPath == RenderPath.LateUpdate) return;
        if (s_Rendering || cam == reflCam || cam == null) return;
        if (sourceCamera != null && cam != sourceCamera) return;
        if (cam.cameraType != CameraType.Game && cam.cameraType != CameraType.SceneView) return;
        RenderFor(cam, ctx, true);
    }

    void RenderFor(Camera cam, ScriptableRenderContext ctx, bool insideCallback)
    {
        var target = Target;
        if (!planarReflection || !isActiveAndEnabled || !target || !target.enabled || !target.gameObject.activeInHierarchy) { SetMaterial(false); return; }
        Vector3 pos = transform.position, normal = transform.TransformDirection(localNormal).normalized;
        if (Vector3.Dot(cam.transform.position - pos, normal) <= 0) return;   // 相机在镜子背面：看不到镜面，不渲染
        if (!EnsureResources()) { SetMaterial(false); return; }

        // ---- 反射相机姿态 / 矩阵 ----
        reflCam.CopyFrom(cam);
        reflCam.enabled = false;
        reflCam.cameraType = CameraType.Game;
        reflCam.targetTexture = rt;
        reflCam.cullingMask = cam.cullingMask & reflectLayers;
        reflCam.useOcclusionCulling = false;
        reflCam.allowMSAA = msaa > 1;
        reflCam.allowHDR = hdr;
        float d = -Vector3.Dot(normal, pos) - clipPlaneOffset;
        var R = ReflectionMatrix(new Vector4(normal.x, normal.y, normal.z, d));
        reflCam.transform.SetPositionAndRotation(R.MultiplyPoint(cam.transform.position),
            Quaternion.LookRotation(Vector3.Reflect(cam.transform.forward, normal), Vector3.Reflect(cam.transform.up, normal)));
        reflCam.worldToCameraMatrix = cam.worldToCameraMatrix * R;
        reflCam.projectionMatrix = cam.projectionMatrix;
        var clip = CameraSpacePlane(reflCam.worldToCameraMatrix, pos, normal, clipPlaneOffset);
        var proj = reflCam.CalculateObliqueMatrix(clip);
        reflCam.projectionMatrix = Matrix4x4.Scale(new Vector3(-1, 1, 1)) * proj;   // 左右翻转 → 绕序恢复正常（着色器 u' = 1 - u）
        reflCam.cullingMatrix = reflCam.projectionMatrix * reflCam.worldToCameraMatrix;
        var data = reflCam.GetUniversalAdditionalCameraData();
        if (data != null)
        {
            data.renderShadows = renderShadows;
            data.renderPostProcessing = false;
            data.antialiasing = AntialiasingMode.None;
            data.requiresColorOption = CameraOverrideOption.Off;
            data.requiresDepthOption = CameraOverrideOption.Off;
            data.renderType = CameraRenderType.Base;
        }

        // ---- 渲染（隐藏镜面自身） ----
        var hide = hideWhileRendering != null && hideWhileRendering.Length > 0 ? hideWhileRendering : new[] { target };
        var was = new bool[hide.Length];
        for (int i = 0; i < hide.Length; i++) if (hide[i]) { was[i] = hide[i].enabled; hide[i].enabled = false; }
        s_Rendering = true;
        try
        {
            bool done = false;
#if UNITY_6000_0_OR_NEWER
            // Unity 6000.0.12f1 起官方支持在 beginCameraRendering 回调里 SubmitRenderRequest（SRP Core 17.x「in-loop render requests」）
            if (renderPath != RenderPath.LegacyRenderSingleCamera || !insideCallback)
            {
                var req = new UniversalRenderPipeline.SingleCameraRequest { destination = rt };
                if (RenderPipeline.SupportsRenderRequest(reflCam, req)) { RenderPipeline.SubmitRenderRequest(reflCam, req); done = true; }
            }
#endif
            if (!done && insideCallback)
            {
#pragma warning disable 0618, 0612
                UniversalRenderPipeline.RenderSingleCamera(ctx, reflCam);
#pragma warning restore 0618, 0612
                done = true;
            }
            if (!done && !insideCallback) { reflCam.Render(); done = true; }   // 旧版本 + LateUpdate 模式
            SetMaterial(done);
        }
        finally
        {
            s_Rendering = false;
            for (int i = 0; i < hide.Length; i++) if (hide[i]) hide[i].enabled = was[i];
        }
    }

    bool EnsureResources()
    {
        if (!reflCam)
        {
            var go = new GameObject("MirrorReflectionCamera") { hideFlags = HideFlags.HideAndDontSave };
            reflCam = go.AddComponent<Camera>(); reflCam.enabled = false;
            go.AddComponent<UniversalAdditionalCameraData>();
        }
        int res = Mathf.Clamp(resolution, 16, 8192), aa = msaa >= 8 ? 8 : msaa >= 4 ? 4 : msaa >= 2 ? 2 : 1;
        if (rt && (rtRes != res || rtMsaa != aa || rtHdr != hdr)) Release();
        if (!rt)
        {
            var fmt = hdr && SystemInfo.SupportsRenderTextureFormat(RenderTextureFormat.ARGBHalf) ? RenderTextureFormat.ARGBHalf : RenderTextureFormat.ARGB32;
            rt = new RenderTexture(res, res, 24, fmt) { name = "MirrorReflection_RT", antiAliasing = aa, useMipMap = false, autoGenerateMips = false, wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, hideFlags = HideFlags.DontSave };
            if (!rt.Create()) { Release(); return false; }
            rtRes = res; rtMsaa = aa; rtHdr = hdr;
        }
        return true;
    }
    void Release()
    {
        if (rt) { if (reflCam && reflCam.targetTexture == rt) reflCam.targetTexture = null; rt.Release(); Destroy(rt); }
        rt = null;
    }
    void SetMaterial(bool planar)
    {
        var target = Target; if (!target) return;
        var m = target.sharedMaterial; if (!m) return;
        if (planar && rt) m.SetTexture(ID_ReflTex, rt);
        m.SetFloat(ID_UsePlanar, planar && rt ? 1 : 0);
        m.SetFloat(ID_FlipX, 1);
    }

    // 平面 (n, d)（n·x + d = 0）的反射矩阵
    public static Matrix4x4 ReflectionMatrix(Vector4 p)
    {
        var m = Matrix4x4.identity;
        m.m00 = 1 - 2 * p.x * p.x; m.m01 = -2 * p.x * p.y; m.m02 = -2 * p.x * p.z; m.m03 = -2 * p.w * p.x;
        m.m10 = -2 * p.y * p.x; m.m11 = 1 - 2 * p.y * p.y; m.m12 = -2 * p.y * p.z; m.m13 = -2 * p.w * p.y;
        m.m20 = -2 * p.z * p.x; m.m21 = -2 * p.z * p.y; m.m22 = 1 - 2 * p.z * p.z; m.m23 = -2 * p.w * p.z;
        m.m30 = 0; m.m31 = 0; m.m32 = 0; m.m33 = 1;
        return m;
    }
    // 世界空间平面 → 相机空间平面（给 CalculateObliqueMatrix）
    public static Vector4 CameraSpacePlane(Matrix4x4 worldToCamera, Vector3 pos, Vector3 normal, float offset)
    {
        Vector3 cpos = worldToCamera.MultiplyPoint(pos + normal * offset);
        Vector3 cn = worldToCamera.MultiplyVector(normal).normalized;
        return new Vector4(cn.x, cn.y, cn.z, -Vector3.Dot(cpos, cn));
    }
}
