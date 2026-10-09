// MirrorDeflect.cs —— 镜像偏转：银镜成形 → 斜角偏转两次攻击 → 侧翻成线碎散（Unity 6 / URP 17.6）
// 按网页版 mirror-deflect.html（mirror-deflect.src.js，已确认的最终效果）移植：动作、时间线、镜面角度、颜色、粒子、音效、自动运镜一致。
// 镜面是真实平面反射（MirrorPlanarReflection.cs：反射相机 + RenderTexture + 斜裁剪平面），可以照出枪、攻击者木偶、地面和远处立柱；
// 所有网格（防守者 / 攻击者 / 枪 / 镜框 / 镜钉 / 碎片 / 场景）、贴图（星形闪片、焦痕）都在运行时用代码生成，不需要任何模型、贴图、音频文件。
//
// 需要同目录的：MirrorDeflectGlass.shader（"Hark/MirrorDeflectGlass"：镜面——液态银 / 冻结前沿 / 涟漪 / 裂纹 / 高光扫过 / 色调 / 透明度）、
//   MirrorDeflectFx.shader（"Hark/MirrorDeflectFx"：火花 / 尘土 / 微尘 / 闪片 / 焦痕 / 冲击环 / 拖尾 / 折角 / 弹丸 / 天空穹顶）、
//   MirrorDeflectOrb.shader（"Hark/MirrorDeflectOrb"：紫色能量球外壳）、MirrorPlanarReflection.cs（平面反射）、MirrorDeflectSfx.cs（程序化音效）。
//   金属 / 角色 / 地面 / 碎片用 URP 自带的 "Universal Render Pipeline/Lit"。不依赖其他特效（钢铁龙爪 / 陷阱 / 嵚 ……）的任何文件。
//
// 【风格】无发光：不依赖 Bloom / 后处理，没有任何加色混合，没有点光源；所有透明物体都是普通透明混合（SrcAlpha / OneMinusSrcAlpha）。
//   亮度只来自颜色、金属对环境的反射和镜面的真实反射。镜框 / 背板 / 碎片是 URP/Lit 金属（Metallic = 1），
//   请在场景里放一个 Reflection Probe（或用带天空盒的环境反射），否则金属会发黑；关闭平面反射时镜面也回退到这个 Probe。
//
// 【设置步骤】
//   1. 把 MirrorDeflect.cs、MirrorDeflectSfx.cs、MirrorPlanarReflection.cs、MirrorDeflectGlass.shader、MirrorDeflectFx.shader、
//      MirrorDeflectOrb.shader 放进 Assets 任意目录（项目需为 URP；Unity 6000.0.12f1 及以上用官方 SubmitRenderRequest 路径渲染反射）。
//   2. 场景里建一个空物体放在地面上，挂上 MirrorDeflect，运行即可（默认自动循环）。
//      该物体位置 = 镜子脚下（镜心正下方的地面点，网页版 (-2.0, 0, 0)）。防守者在本地 x = -1.2（网页 -3.2），
//      枪在本地 x = +5.7、攻击者在 +6.35（网页 3.7 / 4.35），攻击从 +X（红轴）方向射来；转动物体的 Y 轴即可改方向。
//      脚本自带占位防守者（蓝灰胶囊人）、攻击者（红色胶囊木偶）、单枪，以及给镜面反射用的场景（地面圆盘、远处立柱、渐变天空穹顶），
//      都可在 Inspector 关掉。
//   3. 触发：空格 = 在默认位置释放；鼠标左键单击地面 = 把镜子移到点击处再释放（整套特效随之平移；有 Collider 用射线，否则用
//      脚本所在高度的水平面；拖动超过 6 像素不触发）；T = 慢放 ×0.25（音效换慢放版）；M = 音效开关；A = 自动重播开关；
//      Inspector 组件右上角菜单 / 右键 →「释放镜像偏转」（运行模式下）；
//      代码调用：Cast() / Cast(Vector3 镜子脚下世界坐标) / Play() / Play(Vector3)。
//   4. placeCamera 勾选时，运行开始把相机摆到网页版机位 A（36° 视野）；cameraPan 勾选时相机按网页版自动运镜
//      （2.0–2.6 s 沿弧线移到攻击者右后上方的机位 B 看紫球偏向远处地面，4.1–4.65 s 回到 A）。放进游戏里请把这两项关掉。
//      applySceneLook 勾选时设置网页版的雾（线性 16–52 m）、环境光（天空 / 地面渐变）和相机背景色，销毁时还原。
//   5. 反射：planarReflection（默认开）、reflectionResolution（默认 1024）、reflectionMsaa（默认 4）、reflectionShadows、reflectionRenderPath。
//      关掉 planarReflection 即回退到 Reflection Probe。
//   6. 打包时请确保 3 个 Hark/MirrorDeflect* Shader 与 URP/Lit 被包含（在 Inspector 里直接指定最省事，或加入 Always Included Shaders）。
//
// 【时间线（秒，×1 速；"顿帧" 为额外的真实时间停顿，不计入）】—— 全部可在 Inspector「时间线」里调；带 ≈ 的时刻由镜面姿态、距离、速度算出
//   0.00–0.22  防守者抬手；镜心一条竖直银线从中点向上下画出（线端银色微尘）                         音：form 玻璃风铃颤音
//   0.22–0.50  银线一分为二向左右滑开，上下边框随之伸展；两线之间露出"液态银"镜面（反射扭曲晃动、半透明）
//   0.45–0.85  镜面从中心向外冻结：锯齿霜晶前沿（白色细边）扫过，扫过处变为清晰真实镜面（冷银青色调）  音：freeze 细碎咔嚓 + 0.82 定音
//   0.80–0.95  四角菱形镜钉弹出
//   0.85–1.15  斜向高光从左下扫到右上（镜面"擦亮"）；此刻镜中可见攻击者与舞台
//   1.12–1.40  镜子偏头到第一击角度（ψ 34.8° → 18°，φ 0 → 16° 后仰）                               音：whoosh1
//   1.30       单枪开火（星形枪口闪片 + 火星，橙色弹丸 32 m/s）                                       音：gunshot
//   ≈1.453     弹丸击中镜面 (-1.96, 1.23, 0)：同心涟漪、银青星形闪片、冲击环、青白 + 橙火花；按 入射角 = 反射角 折向右上方
//              （方向 ≈ (0.68, 0.50, -0.54)【Unity z】，36 m/s），命中点留 0.38 m 青白折角（0.55 s 淡出）    音：ping 叮 + 跳弹呼啸
//   1.45–1.70  弹丸飞出画面，橙色拖尾 0.45 s 淡出
//   2.00–2.60  相机沿弧线移到机位 B（攻击者右后上方）
//   2.10–2.72  枪口前凝聚紫色能量球（紫色微粒内吸、球体长大）                                           音：charge 低沉蓄能
//   2.72       紫球射出（半径 0.19 m，8 m/s，紫色拖尾 + 紫烟），枪后坐 + 轻震屏                         音：launch
//   3.00–3.24  镜子反向偏头（ψ 18° → -30°，φ 16° → -6°）                                              音：whoosh2
//   ≈3.272     紫球撞镜：顿帧 0.07 s、强涟漪、镜子沿法线被压退 0.11 m 后弹簧回弹、发丝状星形裂纹 0.05 s 内铺开、
//              紫白星形闪片、紫烟四溅、震屏；紫球压扁后沿反射方向斜飞向后下方远处（10.5 m/s）             音：heavy 重击 + 玻璃吱声 + 裂响
//   3.39–3.97  裂纹从末梢向中心收回、愈合（≈3.41 起上扬风铃）                                         音：heal
//   ≈3.87      紫球砸进远处地面 ≈ (1.37, 0, 5.32)【Unity z】：紫白 / 橙星形闪片、地面冲击环、尘土团 + 紫烟柱、碎石、焦痕
//                                                                                                     音：boom 远处爆炸（延迟 0.06 s）
//   4.10–4.65  相机回到机位 A；4.12–4.55 镜子转向镜头（ψ → 50°，φ → 0）                               音：whoosh3
//   4.60–4.90  镜子绕竖轴急转侧翻、宽度收为 0 → 一条竖直银线（正好对机位 A 侧棱）                      音：shatter（嗖 + 碎响叮铃）
//   4.90–5.18  银线从两端向中间崩解为银色三角碎片与微尘（碎片翻转、下落、淡出）
//   5.00–5.75  焦痕与尘土淡出；5.10–5.50 防守者放下手
//   5.80       结束；autoLoop 时 0.4 s 后自动重播
//
// 坐标说明：Unity 是左手坐标系，为了让画面与网页版完全一致（而不是镜像），网页里所有 z 值在这里取反
//   （脚本内部全部按网页版的数值和坐标计算，只在写入 Transform / 网格顶点时把 z 取反；旋转按镜像换算 = [Mx, My, -Mz]）。
//   网页：镜心 M = (-2.0, 1.35, 0)，镜面 1.3 × 2.3 m（局部 +z 为镜面法线 = Unity 镜面物体的本地 -Z）；枪 (3.7, 1.2, 0) 朝 -x，
//   枪口 ≈ (2.94, 1.23, 0)；镜面朝向 ψ（绕 Y，正 = 法线转向镜头 +z）、φ（俯仰，正 = 法线朝上），n = (cosφ·cosψ, sinφ, cosφ·sinψ)，
//   three.js rotation = (-φ, 90° - ψ, 0)，顺序 YXZ。机位 A = (1.5, 2.6, 9.6) → (0.2, 1.25, 0)；机位 B = (8.4, 4.4, -1.7) → (-0.4, 0.6, -3.0)。

using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

public class MirrorDeflect : MonoBehaviour
{
    [System.Serializable]
    public class Timeline
    {
        [Tooltip("银线画出完成（从 0 开始）")] public float drawEnd = .22f;
        [Tooltip("银线开始分开")] public float openStart = .22f;
        [Tooltip("分开完成")] public float openEnd = .50f;
        [Tooltip("开始冻结")] public float freezeStart = .45f;
        [Tooltip("冻结完成")] public float freezeEnd = .85f;
        [Tooltip("镜钉开始弹出")] public float nubStart = .80f;
        [Tooltip("镜钉弹出完成")] public float nubEnd = .95f;
        [Tooltip("高光扫过开始")] public float sweepStart = .85f;
        [Tooltip("高光扫过结束")] public float sweepEnd = 1.15f;
        [Tooltip("第一次偏头开始")] public float swivel1Start = 1.12f;
        [Tooltip("第一次偏头结束")] public float swivel1End = 1.40f;
        [Tooltip("单枪开火")] public float fire1 = 1.30f;
        [Tooltip("相机开始移到机位 B")] public float camToBStart = 2.0f;
        [Tooltip("相机到达机位 B")] public float camToBEnd = 2.6f;
        [Tooltip("紫球开始凝聚")] public float chargeStart = 2.10f;
        [Tooltip("紫球射出")] public float fire2 = 2.72f;
        [Tooltip("第二次（反向）偏头开始")] public float swivel2Start = 3.00f;
        [Tooltip("第二次偏头结束")] public float swivel2End = 3.24f;
        [Tooltip("相机开始回到机位 A")] public float camToAStart = 4.10f;
        [Tooltip("相机回到机位 A")] public float camToAEnd = 4.65f;
        [Tooltip("镜子转向镜头开始")] public float swivel3Start = 4.12f;
        [Tooltip("镜子转向镜头结束")] public float swivel3End = 4.55f;
        [Tooltip("侧翻开始")] public float flipStart = 4.60f;
        [Tooltip("侧翻成线")] public float flipEnd = 4.90f;
        [Tooltip("银线开始崩解")] public float shatterStart = 4.90f;
        [Tooltip("崩解结束")] public float shatterEnd = 5.18f;
        [Tooltip("焦痕开始淡出")] public float scorchFadeStart = 5.00f;
        [Tooltip("焦痕淡出完成")] public float scorchFadeEnd = 5.75f;
        [Tooltip("防守者开始放下手")] public float armDownStart = 5.10f;
        [Tooltip("防守者放下手")] public float armDownEnd = 5.50f;
        [Tooltip("结束")] public float end = 5.80f;
    }

    [Header("触发")]
    public bool playOnStart = true;
    [Tooltip("结束后自动重播（A 键切换）")] public bool autoLoop = true;
    public float loopDelay = .4f;
    public bool keyboardTrigger = true;
    [Tooltip("左键单击地面：把镜子移到点击处并释放")] public bool clickGroundToCast = true;
    public LayerMask groundMask = ~0;

    [Header("整体")]
    [Min(.05f)] public float effectScale = 1f;
    [Range(.05f, 2f)] public float timeScale = 1f;
    [Tooltip("慢放：时间 ×0.25，音效用慢放版本（T 键切换）")] public bool slowMotion = false;
    public Camera targetCamera;
    [Tooltip("开始运行时把相机摆到网页版机位 A")] public bool placeCamera = true;
    [Tooltip("相机按网页版自动运镜 A → B → A（游戏里请关掉）")] public bool cameraPan = true;
    public bool cameraShake = true;
    [Tooltip("震屏幅度（网页 0.14）")] public float shakeStrength = .14f;
    [Tooltip("开始运行时设置网页版的雾 / 环境光 / 相机背景（销毁时还原）")] public bool applySceneLook = true;
    [Tooltip("显示占位防守者（蓝灰胶囊人）")] public bool showDefender = true;
    [Tooltip("显示占位攻击者（红色木偶）和枪")] public bool showAttacker = true;
    [Tooltip("显示场景：地面圆盘、远处立柱、渐变天空穹顶（镜中可辨认的参照物）")] public bool showBackdrop = true;
    [Tooltip("粒子数量倍率")] [Range(0, 2)] public float particleDensity = 1f;

    [Header("时间线（秒）")]
    public Timeline timing = new Timeline();

    [Header("镜面姿态（度）")]
    [Tooltip("成形角 ψ 自动取 = 镜头 A 与枪口方向的角平分线（≈ 34.8°，让枪 / 攻击者正好映入镜中）")] public bool autoFormAngle = true;
    public float formPsi = 34.8f, formPhi = 0;
    [Tooltip("第一击：ψ 18°、φ 16°（后仰）")] public float hit1Psi = 18, hit1Phi = 16;
    [Tooltip("第二击：ψ -30°、φ -6°（反向 + 略前倾）")] public float hit2Psi = -30, hit2Phi = -6;
    [Tooltip("收尾转向镜头：ψ 50°、φ 0（之后自动侧翻到正对机位 A 的侧棱）")] public float endPsi = 50, endPhi = 0;

    [Header("弹道 / 打击感")]
    public float bulletSpeed = 32f;
    [Tooltip("弹丸偏转后速度")] public float bulletOutSpeed = 36f;
    public float orbSpeed = 8f;
    [Tooltip("紫球偏转后速度")] public float orbOutSpeed = 10.5f;
    public float orbRadius = .19f;
    [Tooltip("紫球撞镜顿帧（真实秒）")] public float hitStop = .07f;
    [Tooltip("紫球撞镜时镜子沿法线被压退距离（米）")] public float pushBack = .11f;
    public float fire2Shake = .3f, hit2Shake = .9f, landShake = .35f;
    [Tooltip("偏转点青白折角：长度（米）/ 留存（秒）")] public float kinkLength = .38f, kinkLife = .55f;
    [Tooltip("弹丸拖尾 / 紫球拖尾留存（秒）")] public float bulletTrailLife = .45f, orbTrailLife = .5f;

    [Header("平面反射")]
    [Tooltip("真实平面反射（关掉 = 回退到 Reflection Probe / 环境反射）")] public bool planarReflection = true;
    [Tooltip("反射贴图分辨率（正方形，同网页版 1024）")] [Range(64, 4096)] public int reflectionResolution = 1024;
    [Tooltip("反射贴图 MSAA（同网页 multisample 4）")] public int reflectionMsaa = 4;
    public bool reflectionShadows = true;
    public LayerMask reflectionLayers = ~0;
    public MirrorPlanarReflection.RenderPath reflectionRenderPath = MirrorPlanarReflection.RenderPath.BeginCameraRendering;

    [Header("颜色 · 镜面（线性值，同网页版着色器常量；运行中修改在下次释放时生效）")]
    [Tooltip("冷银青色调")] public Color mirrorTint = new Color(.84f, .94f, 1f);
    [Tooltip("色调偏移（加在反射上）")] public Color mirrorTintAdd = new Color(.012f, .028f, .036f);
    [Tooltip("液态银")] public Color liquidColor = new Color(.5f, .57f, .63f);
    [Tooltip("霜晶前沿白边")] public Color frostEdgeColor = new Color(.96f, 1f, 1f);
    [Tooltip("涟漪亮脊")] public Color rippleLightColor = new Color(.95f, 1f, 1f);
    [Tooltip("斜向高光带（> 1，交给色调映射）")] [ColorUsage(false, true)] public Color sweepColor = new Color(1.6f, 1.6f, 1.6f);
    [Tooltip("内倒角细边")] public Color mirrorEdgeColor = new Color(.9f, .97f, 1f);
    [Tooltip("裂纹暗芯")] public Color crackDarkColor = new Color(.12f, .16f, .2f);
    [Tooltip("裂纹白边（> 1）")] [ColorUsage(false, true)] public Color crackLightColor = new Color(1.25f, 1.25f, 1.25f);
    [Range(0, 1)] public float mirrorOpacity = 1f;

    [Header("颜色 · 镜框 / 背板 / 碎片")]
    public Color frameColor = new Color32(0xe6, 0xeb, 0xf0, 255);
    public Color backColor = new Color32(0x8e, 0x95, 0x9d, 255);
    public Color shardColor = new Color32(0xee, 0xf6, 0xff, 255);
    [Tooltip("碎片自发光（只是提亮，不发光）")] public Color shardEmissive = new Color32(0x56, 0x62, 0x6e, 255);

    [Header("颜色 · 弹丸 / 紫球 / 拖尾 / 折角")]
    public Color bulletColor = new Color32(0xff, 0xd2, 0x8a, 255);
    public Color bulletTrailOld = new Color32(0xff, 0x8a, 0x2a, 255);
    public Color bulletTrailNew = new Color32(0xff, 0xe2, 0xa0, 255);
    [Tooltip("折角外层")] public Color kinkColor = new Color32(0x9f, 0xf4, 0xff, 255);
    [Tooltip("折角内芯")] public Color kinkCoreColor = new Color32(0xf4, 0xff, 0xff, 255);
    public Color orbCoreColor = new Color32(0xe9, 0xdc, 0xff, 255);
    public Color orbInnerColor = new Color(.78f, .6f, 1f), orbOuterColor = new Color(.34f, .12f, .62f), orbSwirlColor = new Color(.95f, .88f, 1f);
    public Color orbTrailColor = new Color32(0x8a, 0x46, 0xe0, 255);
    public Color orbTrailHeadColor = new Color32(0xd9, 0xc2, 0xff, 255);

    [Header("颜色 · 火花 / 微尘 / 烟尘")]
    public Color sparkWhite = new Color(1, 1, .95f);
    public Color sparkHot = new Color(1, .97f, .82f);
    public Color sparkOrange = new Color(1, .56f, .16f);
    public Color sparkEmber = new Color(.75f, .22f, .05f);
    public Color silverMote = new Color(.86f, .9f, .94f);
    public Color cyanWhite = new Color(.85f, .97f, 1f);
    public Color purple = new Color(.55f, .25f, .9f);
    public Color lilac = new Color(.85f, .72f, 1f);
    [Tooltip("紫球拖烟（起 → 止）")] public Color orbSmoke = new Color(.5f, .3f, .78f), orbSmokeEnd = new Color(.38f, .32f, .44f);
    [Tooltip("撞镜紫烟（起 → 止）")] public Color hitSmoke = new Color(.6f, .4f, .9f), hitSmokeEnd = new Color(.45f, .4f, .5f);
    [Tooltip("落地尘土（起 → 止）")] public Color dustColor = new Color(.72f, .7f, .66f), dustColorEnd = new Color(.62f, .6f, .57f);
    [Tooltip("落地紫烟柱（起 → 止）")] public Color landSmoke = new Color(.55f, .42f, .7f), landSmokeEnd = new Color(.55f, .53f, .55f);
    public Color debrisDark = new Color(.36f, .34f, .32f), debrisLight = new Color(.5f, .48f, .45f);

    [Header("颜色 · 冲击环 / 星形闪片（闪片运行前修改有效）")]
    public Color hit1RingColor = new Color(.88f, .98f, 1f);
    public Color hit2RingColor = new Color(.9f, .82f, 1f);
    public Color groundRingColor = new Color(.85f, .82f, .78f);
    public Color[] starSilverColors = { new Color32(0x9f, 0xb4, 0xc4, 255), new Color32(0xd4, 0xec, 0xf6, 255), Color.white };
    public Color[] starOrangeColors = { new Color32(0xff, 0x9a, 0x2e, 255), new Color32(0xff, 0xd3, 0x6a, 255), new Color32(0xff, 0xf6, 0xdc, 255) };
    public Color[] starPurpleColors = { new Color32(0x7b, 0x3f, 0xd0, 255), new Color32(0xc4, 0x9b, 0xff, 255), new Color32(0xf6, 0xee, 0xff, 255) };

    [Header("颜色 · 占位角色 / 场景")]
    public Color defenderColor = new Color32(0x4f, 0x6f, 0x9a, 255);
    public Color attackerColor = new Color32(0x9b, 0x54, 0x44, 255);
    public Color attackerHeadColor = new Color32(0xb9, 0x8d, 0x63, 255);
    public Color gunMetalColor = new Color32(0x2d, 0x2f, 0x33, 255);
    public Color gunWoodColor = new Color32(0x6b, 0x4a, 0x2e, 255);
    public Color groundColor = new Color32(0x77, 0x78, 0x7c, 255);
    public Color pillarColor = new Color32(0x8a, 0x8c, 0x92, 255), pillarColor2 = new Color32(0x6d, 0x7a, 0x8c, 255);
    [Tooltip("天空穹顶 下 / 中 / 上（线性值）")] public Color skyLow = new Color(.235f, .24f, .26f), skyMid = new Color(.38f, .41f, .46f), skyHigh = new Color(.56f, .62f, .7f);

    [Header("音效")]
    public bool sound = true;
    [Range(0, 1)] public float volume = .8f;
    [Range(0, 1)] public float spatialBlend = 0f;

    [Header("Shader（留空自动查找）")]
    public Shader glassShader;
    public Shader fxShader;
    public Shader orbShader;
    public Shader litShader;

    // Game adapter mode: geometry consumes an injected clock and actual presentation contacts.
    public bool externalPlayback;
    public bool UseUnscaledTime;
    public bool IsCasting { get; private set; }
    public int ImpactCount { get; private set; }
    public bool IsBroken { get; private set; }
    public Transform Panel => glassTr;
    public Transform WorldRoot => stage;
    public Material GlassMaterial => glassMat;
    public MirrorPlanarReflection Reflection => reflection;
    public AudioClip LastAudioClip { get; private set; }
    public Vector3 LastContact { get; private set; }
    readonly MirrorDeflectSfx audioClips = new MirrorDeflectSfx();
    bool audioPaused;

    public void BeginPreview() { Cast(); IsCasting = false; tHit1 = tHit2 = float.PositiveInfinity; }
    public void BeginCast() { if (fx == null) BeginPreview(); IsCasting = true; }
    public void HoldOpenFor(float seconds)
    {
        if (fx == null || IsBroken) return;
        float start = Mathf.Max(timing.flipStart, fx.t + seconds);
        timing.flipStart = start; timing.flipEnd = start + .3f;
        timing.shatterStart = start + .3f; timing.shatterEnd = start + .58f; timing.end = start + 1.7f;
    }
    public Vector3 ContactPoint(Vector3 aim)
    {
        var p = glassTr.InverseTransformPoint(aim);
        return glassTr.TransformPoint(new Vector3(Mathf.Clamp(p.x,-MIRROR_W*.46f,MIRROR_W*.46f),Mathf.Clamp(p.y,-MIRROR_H*.46f,MIRROR_H*.46f),0));
    }
    public void Hit(Vector3 point, Vector3 incoming, bool heavy, bool breaks)
    {
        if (!IsCasting || fx == null || IsBroken) return;
        LastContact = ContactPoint(point); ImpactCount++;
        var p = M(stage.InverseTransformPoint(LastContact)); var lp = pose.Local(p);
        var direction = M(stage.InverseTransformDirection(incoming)).normalized;
        var reflected = Vector3.Reflect(direction,pose.N);
        if (heavy) { tHit2 = fx.t; glassMat.SetVector(ID_H2,new Vector4(lp.x,lp.y,0,1.5f)); glassMat.SetVector(ID_CrackC,new Vector4(lp.x,lp.y,0,0)); Sfx("heavy"); }
        else { tHit1 = fx.t; glassMat.SetVector(ID_H1,new Vector4(lp.x,lp.y,0,1)); Sfx("ping"); }
        Flash(heavy ? starPurple : starSilver,p,.7f,.16f);
        SparkBurst(p,N(heavy ? 28 : 16),reflected,.6f,4,Color.white,heavy ? lilac : cyanWhite,life:.7f);
        Shock(p,pose.N,.55f,.4f,heavy ? hit2RingColor : hit1RingColor,.1f,.8f);
        if (breaks)
        {
            IsBroken = true; timing.flipStart = timing.flipEnd = fx.t;
            timing.shatterStart = fx.t; timing.shatterEnd = fx.t + .28f; timing.end = fx.t + 1.6f;
            for (int i=0;i<SHARD_N;i++) SpawnShard(p+V(Rnd(-.6f,.6f),Rnd(-1,1),0),V(Rnd(-1,1),Rnd(.1f,1.5f),Rnd(-1,1))*2);
        }
        else HoldOpenFor(1.3f);
    }

    void UpdateExternal(float dt)
    {
        float t = fx.t = IsCasting ? fx.t + dt : Mathf.Min(1.15f,fx.t + dt);
        UpdateMirror(t,dt,out float hw,out float hh);
        if (fx.Once("form")) Sfx("form");
        if (t >= timing.freezeStart && fx.Once("freeze")) Sfx("freeze");
        if (tHit2 < float.PositiveInfinity && t >= tHit2+.14f && !IsBroken && fx.Once("heal")) Sfx("heal");
        if (IsCasting && t >= timing.flipStart && fx.Once("flip")) Sfx("shatter");
        if (IsCasting && t >= timing.shatterStart && t < timing.shatterEnd)
            for(int i=0;i<RateN(160,dt);i++) SpawnShard(pose.World(V(0,Rnd(-hh,hh),0)),V(Rnd(-1,1),Rnd(-.3f,1),Rnd(-1,1)));
        if (IsCasting && t >= timing.end) { fx=null; mirrorTr.gameObject.SetActive(false); }
    }

    // ---------------- 常量（网页版数值，网页坐标） ----------------
    const float MIRROR_W = 1.3f, MIRROR_H = 2.3f, BAR = .034f, DEF_X = -3.2f, ATK_X = 4.35f;
    static readonly Vector3 MC = new Vector3(-2.0f, 1.35f, 0);
    static readonly Vector3 GUN_POS = new Vector3(3.7f, 1.2f, 0), MUZZLE = new Vector3(-.76f, .03f, 0);
    static readonly Vector3 MUZ0 = GUN_POS + MUZZLE;
    static readonly Vector3 CAM_A_P = new Vector3(1.5f, 2.6f, 9.6f), CAM_A_T = new Vector3(.2f, 1.25f, 0);
    static readonly Vector3 CAM_B_P = new Vector3(8.4f, 4.4f, -1.7f), CAM_B_T = new Vector3(-.4f, .6f, -3.0f);
    static readonly Vector3 CAM_BULGE = new Vector3(2.2f, 1.2f, 1.8f);   // 转场时绕开枪 / 攻击者
    const int DUST_CAP = 700, SPARK_CAP = 1400, MOTE_CAP = 500, TRAIL_MAX = 160, SHARD_N = 70;

    static readonly int ID_BaseColor = Shader.PropertyToID("_BaseColor"), ID_MainTex = Shader.PropertyToID("_MainTex"), ID_Mode = Shader.PropertyToID("_Mode"),
        ID_R = Shader.PropertyToID("_R"), ID_W = Shader.PropertyToID("_W"), ID_A = Shader.PropertyToID("_A"), ID_Cull = Shader.PropertyToID("_Cull"), ID_ZWrite = Shader.PropertyToID("_ZWrite"),
        ID_Open = Shader.PropertyToID("_Open"), ID_Vert = Shader.PropertyToID("_Vert"), ID_Freeze = Shader.PropertyToID("_Freeze"), ID_Sweep = Shader.PropertyToID("_Sweep"),
        ID_Alpha = Shader.PropertyToID("_Alpha"), ID_MTime = Shader.PropertyToID("_MirrorTime"), ID_H1 = Shader.PropertyToID("_H1"), ID_H2 = Shader.PropertyToID("_H2"),
        ID_Crack = Shader.PropertyToID("_Crack"), ID_CrackA = Shader.PropertyToID("_CrackA"), ID_CrackC = Shader.PropertyToID("_CrackC"), ID_Size = Shader.PropertyToID("_Size"),
        ID_TimeS = Shader.PropertyToID("_TimeS");

    // ---------------- 运行时结构 ----------------
    // 镜子姿态（网页坐标）：pos = 镜心，X / Y / Z = 镜面本地三轴（含收尾侧翻），N = 偏头后的法线（不含侧翻，同网页 mRoot）
    struct MPose
    {
        public Vector3 pos, X, Y, Z, N;
        public Vector3 World(Vector3 l) => pos + X * l.x + Y * l.y + Z * l.z;
        public Vector3 Local(Vector3 w) { var d = w - pos; return new Vector3(Vector3.Dot(d, X), Vector3.Dot(d, Y), Vector3.Dot(d, Z)); }
    }
    class Fx
    {
        public float t, gunKick; public bool cornerAdded, c2; public readonly HashSet<string> flags = new HashSet<string>();
        public bool Once(string k) => flags.Add(k);
    }
    struct Hist { public Vector3 p; public float t; public Hist(Vector3 p, float t) { this.p = p; this.t = t; } }
    class RingFx { public Transform tr; public Material m; public float age, life, a; public bool on; }
    class FlashFx { public Transform tr; public Material m; public float age, life, size, rot; public bool on; }
    class ShardFx { public Transform tr; public Material m; public Vector3 p, v, w, e; public float t, life, scale; public bool on; }

    Fx fx; string sub = "";
    // 预计算的两次命中（Plan）
    float tHit1, tHit2, tLand, spinEnd, psiForm;
    Vector3 P1, R1, C2, P2, R2, N2, LAND;
    MPose pose;

    Transform stage, mirrorTr, glassTr, backTr, barL, barR, barT, barB, defender, defArm, attacker, gun, gunShadow, bullet, orb, scorch, backdrop, sky;
    Transform[] nubs = new Transform[4]; static readonly Vector2[] NUB_S = { new Vector2(-1, -1), new Vector2(1, -1), new Vector2(-1, 1), new Vector2(1, 1) };
    MeshRenderer glassMR, backMR;
    MirrorPlanarReflection reflection;
    PartPool dust, sparks, motes;
    Strip trail1, kink, kinkCore, trail2;
    readonly List<Hist> hist1 = new List<Hist>(), hist2 = new List<Hist>();
    readonly List<StripPt> sp1 = new List<StripPt>(), sp2 = new List<StripPt>(), spK = new List<StripPt>(), spKC = new List<StripPt>();
    RingFx[] rings = new RingFx[6]; FlashFx[] flashes = new FlashFx[8]; ShardFx[] shards = new ShardFx[SHARD_N];
    readonly List<Object> owned = new List<Object>();
    Material glassMat, frameMat, backMat, sparkMat, dustMat, moteMat, bulletMat, orbCoreMat, orbShellMat, scorchMat, shadowMat, skyMat;
    Material defMat, atkMat, atkHeadMat, metalMat, woodMat, groundMat, pillarMat, pillarMat2;
    Texture2D starSilver, starOrange, starPurple, scorchTex; Mesh quadMesh, shardMesh;
    AudioSource sfx; readonly System.Random rng = new System.Random();
    float idle, hitstop, shake; Vector3 camOff, lastPoint; bool everCast, ready, lookApplied; Vector2 downPos; bool downValid;
    // applySceneLook 还原用
    bool oldFog; FogMode oldFogMode; Color oldFogColor, oldAmbSky, oldAmbEq, oldAmbGround; float oldFogStart, oldFogEnd; AmbientMode oldAmbMode;

    public bool IsPlaying => fx != null;
    public float Duration => timing.end;
    public float CurrentTime => fx != null ? fx.t : -1;
    /// <summary>当前字幕（同网页版：银 镜 凝 成 / 偏 转）。</summary>
    public string Subtitle => sub;
    /// <summary>预计算的命中时刻（第一击 / 第二击 / 紫球落地，秒）。</summary>
    public Vector3 HitTimes => new Vector3(tHit1, tHit2, tLand);

    // ================================================================
    void Awake()
    {
        if (!glassShader) glassShader = Shader.Find("Hark/MirrorDeflectGlass");
        if (!fxShader) fxShader = Shader.Find("Hark/MirrorDeflectFx");
        if (!orbShader) orbShader = Shader.Find("Hark/MirrorDeflectOrb");
        if (!litShader) litShader = Shader.Find("Universal Render Pipeline/Lit");
        if (!glassShader || !fxShader || !orbShader)
            Debug.LogError("[MirrorDeflect] 找不到 Hark/MirrorDeflect* Shader，请把 MirrorDeflectGlass / MirrorDeflectFx / MirrorDeflectOrb.shader 放进项目或在 Inspector 指定。");
        if (!litShader) Debug.LogError("[MirrorDeflect] 找不到 URP/Lit，请确认项目使用 URP 并在 Inspector 指定。");
        if (!glassShader || !fxShader || !orbShader || !litShader) { enabled = false; return; }

        BuildTextures();
        quadMesh = Own(Quad());
        BuildMaterials();

        stage = new GameObject("MirrorDeflect_Stage").transform;
        PlaceStage(transform.position);
        if (!externalPlayback) { BuildBackdrop(); BuildActors(); }
        BuildMirror();
        if (!externalPlayback) BuildProjectiles();

        dust = new PartPool(this, DUST_CAP, dustMat, "MirrorDeflect_Dust", stage);
        sparks = new PartPool(this, SPARK_CAP, sparkMat, "MirrorDeflect_Sparks", stage);
        motes = new PartPool(this, MOTE_CAP, moteMat, "MirrorDeflect_Motes", stage);
        trail1 = new Strip(this, "BulletTrail", stage, MakeFxMat(4, 7), TRAIL_MAX);
        kink = new Strip(this, "Kink", stage, MakeFxMat(4, 9), 3);
        kinkCore = new Strip(this, "KinkCore", stage, MakeFxMat(4, 10), 3);
        trail2 = new Strip(this, "OrbTrail", stage, MakeFxMat(4, 6), TRAIL_MAX);
        for (int i = 0; i < rings.Length; i++)
        {
            var m = MakeFxMat(3, 4);
            rings[i] = new RingFx { m = m, tr = AddMesh("ShockRing", stage, quadMesh, m, false).transform };
            rings[i].tr.gameObject.SetActive(false);
        }
        for (int i = 0; i < flashes.Length; i++)
        {
            var m = MakeFxMat(2, 8);
            flashes[i] = new FlashFx { m = m, tr = AddMesh("StarFlash", stage, quadMesh, m, false).transform };
            flashes[i].tr.gameObject.SetActive(false);
        }
        for (int i = 0; i < SHARD_N; i++)
        {
            var m = Own(LitTransparent("MirrorDeflect_Shard", shardColor, .85f, 1 - .08f, 6, false));
            m.SetTexture("_EmissionMap", null); m.SetColor("_EmissionColor", shardEmissive); m.EnableKeyword("_EMISSION");
            shards[i] = new ShardFx { m = m, tr = AddMesh("Shard", stage, shardMesh, m, false).transform };
            shards[i].tr.gameObject.SetActive(false);
        }
        sfx = gameObject.AddComponent<AudioSource>(); sfx.playOnAwake = false; sfx.spatialBlend = spatialBlend;
        Plan();
        ApplyMirrorPose(0);
        mirrorTr.gameObject.SetActive(false);   // 第一次释放前不显示镜子
        ready = true;
    }
    void Start()
    {
        if (!ready) return;
        if (applySceneLook) ApplySceneLook();
        if (placeCamera && Cam)
        {
            var c = Cam;
            c.transform.position = stage.TransformPoint(M(CAM_A_P));
            c.transform.LookAt(stage.TransformPoint(M(CAM_A_T)), Vector3.up);
            c.fieldOfView = 36; c.nearClipPlane = .05f; c.farClipPlane = Mathf.Max(c.farClipPlane, 100);
        }
        if (playOnStart) Cast();
    }
    void OnDisable() { if (stage) stage.gameObject.SetActive(false); if (sfx) sfx.Stop(); var cam = Cam; if (cam && camOff != Vector3.zero) { cam.transform.position -= camOff; camOff = Vector3.zero; } }
    void OnDestroy()
    {
        if (lookApplied) RestoreSceneLook();
        dust?.Dispose(); sparks?.Dispose(); motes?.Dispose();
        if (stage) Destroy(stage.gameObject);
        foreach (var o in owned) if (o) Destroy(o);
        owned.Clear(); audioClips.Dispose();
    }
    Camera Cam => targetCamera ? targetCamera : Camera.main;
    Quaternion Yaw => Quaternion.Euler(0, transform.eulerAngles.y, 0);

    // ================================================================
    [ContextMenu("释放镜像偏转")]
    void CastFromMenu() { if (Application.isPlaying) Cast(); else Debug.LogWarning("[MirrorDeflect] 请在运行模式下释放。"); }

    public void Play() => Cast();
    public void Play(Vector3 mirrorFoot) => Cast(mirrorFoot);
    /// <summary>在默认位置释放（镜子立在本物体位置，攻击从本物体 +X 方向射来）。</summary>
    public void Cast() => Cast(transform.position);
    /// <summary>以世界坐标 mirrorFoot（镜子脚下的地面点）释放；整套特效平移过去，朝向随本物体的 Y 轴。</summary>
    public void Cast(Vector3 mirrorFoot)
    {
        if (!ready) { Debug.LogWarning("[MirrorDeflect] 未初始化（缺少 Shader？），无法释放。"); return; }
        lastPoint = mirrorFoot; everCast = true;
        PlaceStage(mirrorFoot);
        ApplyColors();
        Plan();
        mirrorTr.gameObject.SetActive(true);
        fx = new Fx(); idle = 0; hitstop = 0; sub = "";
        dust.Clear(); sparks.Clear(); motes.Clear();
        hist1.Clear(); hist2.Clear(); sp1.Clear(); sp2.Clear(); spK.Clear(); spKC.Clear();
        trail1.Hide(); trail2.Hide(); kink.Hide(); kinkCore.Hide();
        foreach (var r in rings) { r.on = false; r.tr.gameObject.SetActive(false); }
        foreach (var f in flashes) { f.on = false; f.tr.gameObject.SetActive(false); }
        foreach (var s in shards) { s.on = false; s.tr.gameObject.SetActive(false); }
        glassMat.SetVector(ID_H1, new Vector4(0, 0, -1, 0)); glassMat.SetVector(ID_H2, new Vector4(0, 0, -1, 0));
        glassMat.SetVector(ID_CrackC, Vector4.zero);
        UpdateFx(0);
    }
    void PlaceStage(Vector3 mirrorFoot)
    {
        var yaw = Yaw;
        stage.SetPositionAndRotation(mirrorFoot - yaw * new Vector3(MC.x * effectScale, 0, 0), yaw);
        stage.localScale = Vector3.one * effectScale;
    }

    // ================================================================
    void Update()
    {
        if (!ready) return;
        if (!externalPlayback) HandleInput();
        sfx.spatialBlend = spatialBlend;
        if (defender) defender.gameObject.SetActive(showDefender);
        if (attacker) attacker.gameObject.SetActive(showAttacker);
        if (gun) gun.gameObject.SetActive(showAttacker);
        if (gunShadow) gunShadow.gameObject.SetActive(showAttacker);
        if (backdrop) backdrop.gameObject.SetActive(showBackdrop);
        if (reflection)
        {
            reflection.planarReflection = planarReflection; reflection.resolution = reflectionResolution; reflection.msaa = reflectionMsaa;
            reflection.renderShadows = reflectionShadows; reflection.reflectLayers = reflectionLayers; reflection.renderPath = reflectionRenderPath;
            reflection.sourceCamera = Cam;
        }
        float delta = UseUnscaledTime ? Time.unscaledDeltaTime : Time.deltaTime;
        float rdt = delta * timeScale * (slowMotion ? .25f : 1f);
        if (externalPlayback && sfx)
        {
            if (rdt <= 0 && !audioPaused) { sfx.Pause(); audioPaused = true; }
            else if (rdt > 0 && audioPaused) { sfx.UnPause(); audioPaused = false; }
            sfx.pitch = UseUnscaledTime ? 1f : Mathf.Clamp(Time.timeScale,.01f,3f);
        }
        if (fx == null && autoLoop && everCast && (idle += rdt) > loopDelay) Cast(lastPoint);
        Step(rdt);
        shake = Mathf.Max(0, shake - rdt * 2.5f);
    }
    // 顿帧：消耗真实时间，期间整个特效（含粒子、镜子、相机运镜）冻结（同网页 step）
    void Step(float rdt)
    {
        float eff = rdt;
        if (hitstop > 0) { float used = Mathf.Min(hitstop, rdt); hitstop -= used; eff = rdt - used; }
        if (eff > 0)
        {
            UpdateFx(eff);
            dust.Step(eff); sparks.Step(eff); motes.Step(eff);
            UpdateRings(eff); UpdateFlashes(eff); UpdateShards(eff);
        }
    }

    // 相机运镜 / 震屏（震屏偏移每帧先撤销再重算），然后让粒子 / 条带 / 闪片朝向最终相机
    void LateUpdate()
    {
        if (!ready) return;
        var cam = Cam;
        if (cam)
        {
            cam.transform.position -= camOff; camOff = Vector3.zero;
            if (cameraPan && everCast)
            {
                CamAt(fx != null ? fx.t : 0, out var cp, out var ct);
                cam.transform.position = stage.TransformPoint(M(cp));
                cam.transform.LookAt(stage.TransformPoint(M(ct)), Vector3.up);
            }
            if (cameraShake && shake > 0)
            {
                float s = shake * shake * shakeStrength * effectScale;
                var off = stage.right * ((Rnd01() - .5f) * s) + Vector3.up * ((Rnd01() - .5f) * s);
                cam.transform.position += off; camOff = off;
            }
        }
        Vector3 camPos3 = CAM_A_P, right3 = Vector3.right, up3 = Vector3.up;
        if (cam)
        {
            camPos3 = M(stage.InverseTransformPoint(cam.transform.position));
            right3 = M(stage.InverseTransformDirection(cam.transform.right));
            up3 = M(stage.InverseTransformDirection(cam.transform.up));
        }
        dust.Draw(camPos3, right3, up3); sparks.Draw(camPos3, right3, up3); motes.Draw(camPos3, right3, up3);
        trail1.Draw(sp1, camPos3); trail2.Draw(sp2, camPos3); kink.Draw(spK, camPos3); kinkCore.Draw(spKC, camPos3);
        Quaternion camRot = cam ? cam.transform.rotation : stage.rotation;
        foreach (var f in flashes) if (f.on) f.tr.rotation = camRot * Quaternion.Euler(0, 0, f.rot * Mathf.Rad2Deg);
    }
    // 网页版自动镜头：A（成形 + 第一击）→ B（第二击偏向远处）→ 回 A，转场沿弧线绕开枪 / 攻击者
    void CamAt(float t, out Vector3 p, out Vector3 target)
    {
        var T = timing;
        float k = EaseInOut(Seg(t, T.camToBStart, T.camToBEnd)) * (1 - EaseInOut(Seg(t, T.camToAStart, T.camToAEnd)));
        p = L(CAM_A_P, CAM_B_P, k) + CAM_BULGE * Mathf.Sin(Mathf.PI * k);
        target = L(CAM_A_T, CAM_B_T, k);
    }

    // ================================================================
    // 镜面姿态（网页 poseAngles / recoil / applyPose）
    // ================================================================
    Vector2 PoseAngles(float t)
    {
        var T = timing;
        if (externalPlayback)
        {
            float age = t - Mathf.Min(tHit1,tHit2);
            float wobble = float.IsInfinity(age) ? 0 : Mathf.Exp(-Mathf.Max(0,age)*3)*Mathf.Sin(age*14)*.16f;
            return new Vector2(psiForm+wobble,formPhi*Mathf.Deg2Rad+wobble*.6f);
        }
        float psi = psiForm, phi = formPhi * Mathf.Deg2Rad;
        float k1 = EaseInOut(Seg(t, T.swivel1Start, T.swivel1End)), k2 = EaseInOut(Seg(t, T.swivel2Start, T.swivel2End));
        psi += (hit1Psi * Mathf.Deg2Rad - psi) * k1; phi += (hit1Phi * Mathf.Deg2Rad - phi) * k1;
        psi += (hit2Psi * Mathf.Deg2Rad - psi) * k2; phi += (hit2Phi * Mathf.Deg2Rad - phi) * k2;
        float k3 = EaseInOut(Seg(t, T.swivel3Start, T.swivel3End)); psi += (endPsi * Mathf.Deg2Rad - psi) * k3; phi += (endPhi * Mathf.Deg2Rad - phi) * k3;
        // 成形后轻微呼吸摆动
        float idleW = Seg(t, .85f, 1.0f) * (1 - Seg(t, 4.5f, 4.6f));
        psi += Mathf.Sin(t * 2.3f) * .012f * idleW; phi += Mathf.Sin(t * 1.7f + 1) * .008f * idleW;
        return new Vector2(psi, phi);
    }
    // 沿法线后退距离（米）：第一击轻微颤动；第二击 0.05 s 内压退 pushBack，再弹簧回弹
    float Recoil(float t)
    {
        float r = 0;
        if (tHit1 > 0 && t > tHit1) { float k = t - tHit1; r += .03f * Mathf.Exp(-k * 9) * Mathf.Cos(k * 30); }
        if (tHit2 > 0 && t > tHit2) { float k = t - tHit2; r += k < .05f ? pushBack * (k / .05f) : pushBack * Mathf.Exp(-(k - .05f) * 6) * Mathf.Cos((k - .05f) * 22); }
        return r;
    }
    static Vector3 Nrm(float psi, float phi) => new Vector3(Mathf.Cos(phi) * Mathf.Cos(psi), Mathf.Sin(phi), Mathf.Cos(phi) * Mathf.Sin(psi));
    float Spin(float t) => EaseIn(Seg(t, timing.flipStart, timing.flipEnd)) * spinEnd;
    // three.js：mRoot.rotation = (-φ, 90° - ψ, 0, 'YXZ') → R = Ry(90° - ψ)·Rx(-φ)；mSpin.rotation.y = spin
    MPose MirrorPose(float t, float spin)
    {
        var a = PoseAngles(t); float psi = a.x, phi = a.y;
        var ps = new MPose { N = Nrm(psi, phi) };
        ps.pos = MC - ps.N * Recoil(t);
        ps.pos.y += Mathf.Sin(t * 1.9f) * .015f * Seg(t, .85f, 1.1f);
        float ax = -phi, by = Mathf.PI / 2 - psi;
        ps.X = RotY(RotX(RotY(Vector3.right, spin), ax), by);
        ps.Y = RotY(RotX(RotY(Vector3.up, spin), ax), by);
        ps.Z = RotY(RotX(RotY(Vector3.forward, spin), ax), by);
        return ps;
    }

    // 预计算两次命中（与镜子姿态一致：入射角 = 反射角）—— 同网页 plan()
    void Plan()
    {
        var T = timing;
        if (autoFormAngle)
        {
            Vector3 c = (CAM_A_P - MC).normalized, g = (MUZ0 - MC).normalized, b = c + g;
            psiForm = Mathf.Atan2(b.z, b.x);
        }
        else psiForm = formPsi * Mathf.Deg2Rad;
        { var c = CAM_A_P - MC; spinEnd = endPsi * Mathf.Deg2Rad - (Mathf.Atan2(c.z, c.x) - Mathf.PI / 2); }   // 侧翻到正好对镜头 A 侧棱
        tHit1 = 0; tHit2 = 0;
        var dIn = new Vector3(-1, 0, 0);
        // 第一击：弹丸点状，迭代求命中时刻（镜子在命中前已静止）
        float th = T.fire1 + 5.6f / bulletSpeed;
        for (int i = 0; i < 4; i++)
        {
            var ps = MirrorPose(th, 0); var n = ps.N;
            float s = Vector3.Dot(ps.pos - MUZ0, n) / Vector3.Dot(dIn, n);
            P1 = MUZ0 + dIn * s; th = T.fire1 + s / bulletSpeed;
            R1 = Vector3.Reflect(dIn, n).normalized;
        }
        tHit1 = th;
        // 第二击：球心距镜面 = 半径时接触
        var O0 = OrbStart;
        th = T.fire2 + 5 / orbSpeed;
        for (int i = 0; i < 4; i++)
        {
            var ps = MirrorPose(th, 0); var n = ps.N;
            float s = (orbRadius - Vector3.Dot(O0 - ps.pos, n)) / Vector3.Dot(dIn, n);
            C2 = O0 + dIn * s; P2 = C2 - n * orbRadius; th = T.fire2 + s / orbSpeed;
            N2 = n; R2 = Vector3.Reflect(dIn, n).normalized;
        }
        tHit2 = th;
        if (R2.y < -.02f)
        {
            float sl = (C2.y - orbRadius * .6f) / -R2.y; LAND = C2 + R2 * sl; LAND.y = 0; tLand = tHit2 + sl / orbOutSpeed;
        }
        else { LAND = C2 + R2 * 30; tLand = tHit2 + 30 / orbOutSpeed; }   // 角度改得朝上时紫球不落地（网页版无此分支）
    }
    static Vector3 OrbStart => MUZ0 + new Vector3(-.32f, 0, 0);

    void ApplyMirrorPose(float t)
    {
        pose = MirrorPose(t, Spin(t));
        mirrorTr.localPosition = M(pose.pos);
        mirrorTr.localRotation = Basis(pose.X, pose.Y, pose.Z);
    }

    // 网页 updateMirror：成形 / 冻结 / 高光 / 收尾侧翻 / 崩解 / 涟漪 / 裂纹
    void UpdateMirror(float t, float dt, out float hw, out float hh)
    {
        var T = timing;
        ApplyMirrorPose(t);
        float vert = EaseOut(Seg(t, 0, T.drawEnd)), open = EaseInOut(Seg(t, T.openStart, T.openEnd));
        float freeze = Seg(t, T.freezeStart, T.freezeEnd);
        float flip = Seg(t, T.flipStart, T.flipEnd), shat = Seg(t, T.shatterStart, T.shatterEnd);
        float widthK = 1 - EaseIn(flip);                               // 宽度收为 0
        float vk = vert * (1 - EaseInOut(shat));                       // 竖线从两端收缩
        float ok = open * widthK;
        glassMat.SetFloat(ID_Vert, Mathf.Max(vk, .0001f)); glassMat.SetFloat(ID_Open, ok); glassMat.SetFloat(ID_Freeze, freeze); glassMat.SetFloat(ID_MTime, t);
        glassMat.SetFloat(ID_Sweep, t < T.sweepStart ? -2 : -1.4f + 3.0f * EaseInOut(Seg(t, T.sweepStart, T.sweepEnd)));
        glassMat.SetFloat(ID_Alpha, mirrorOpacity);
        bool vis = t < T.shatterEnd + .02f;
        bool gv = vis && ok > .002f;
        glassMR.enabled = gv; backMR.enabled = gv; backTr.localScale = new Vector3(Mathf.Max(ok, 1e-4f), Mathf.Max(vk, 1e-4f), 1);
        hw = MIRROR_W * .5f * ok; hh = MIRROR_H * .5f * vk;
        barL.localPosition = M(V(-hw, 0, 0)); barR.localPosition = M(V(hw, 0, 0));
        barL.localScale = barR.localScale = new Vector3(1, Mathf.Max(vk, .001f), 1);
        bool lv = vis && vert > .001f && vk > .01f;
        barL.gameObject.SetActive(lv); barR.gameObject.SetActive(lv && ok > .01f);   // 未分开前只显示一条中线
        barT.localScale = barB.localScale = new Vector3(Mathf.Max(2 * hw, .001f), 1, 1);
        barT.localPosition = M(V(0, hh, 0)); barB.localPosition = M(V(0, -hh, 0));
        barT.gameObject.SetActive(vis && ok > .01f); barB.gameObject.SetActive(vis && ok > .01f);
        float nubK = BackOut(Seg(t, T.nubStart, T.nubEnd), 2.5f) * (1 - Seg(t, T.flipStart, T.flipStart + .1f));
        for (int i = 0; i < 4; i++)
        {
            var n = nubs[i];
            n.localPosition = M(V(NUB_S[i].x * hw, NUB_S[i].y * hh, 0));
            n.localScale = new Vector3(nubK, nubK, nubK * .5f);
            n.localRotation = Quaternion.Euler(0, 0, t * .6f * Mathf.Rad2Deg);   // 网页 rotation.z（绕镜面法线，z 镜像下公式不变）
            n.gameObject.SetActive(nubK > .01f && vis);
        }
        // 画线端点 / 开合时的银色微尘
        if (t < .55f)
        {
            int cnt = RateN(70, dt);
            for (int i = 0; i < cnt; i++)
            {
                float sy = Rnd01() < .5f ? 1 : -1, sx = Rnd01() < .5f ? 1 : -1;
                var lp = t < T.drawEnd ? V(0, sy * hh, 0) : V(sx * hw, Rnd(-hh, hh), 0);
                Emit(motes, pose.World(lp), V(Rnd(-.2f, .2f), Rnd(-.1f, .3f), Rnd(-.2f, .2f)), Rnd(.4f, .8f), Rnd(.025f, .05f), cyanWhite, silverMote, .9f, drag: 2, fadePow: 2);
            }
        }
        // 涟漪 / 裂纹
        var h1 = glassMat.GetVector(ID_H1); h1.z = t >= tHit1 ? t - tHit1 : -1; glassMat.SetVector(ID_H1, h1);
        var h2 = glassMat.GetVector(ID_H2); h2.z = t >= tHit2 ? t - tHit2 : -1; glassMat.SetVector(ID_H2, h2);
        float ck = t < tHit2 ? 0 : t < tHit2 + .05f ? EaseOut((t - tHit2) / .05f) : 1 - EaseInOut(Seg(t, tHit2 + .12f, tHit2 + .7f));
        glassMat.SetFloat(ID_Crack, ck); glassMat.SetFloat(ID_CrackA, t < tHit2 ? 0 : 1 - Seg(t, tHit2 + .5f, tHit2 + .72f));
    }

    // ================================================================
    // 主时间线（网页版 updateFx）
    // ================================================================
    void UpdateFx(float dt)
    {
        if (fx == null) return;
        if (externalPlayback) { UpdateExternal(dt); return; }
        var f = fx; var T = timing; float t0 = f.t, t = (f.t += dt);
        // 防守者抬手（指向镜子）
        defArm.localRotation = Quaternion.Euler(0, 0, -EaseOut(Seg(t, 0, .3f)) * 1.25f * (1 - EaseInOut(Seg(t, T.armDownStart, T.armDownEnd))) * Mathf.Rad2Deg);
        UpdateMirror(t, dt, out float hw, out float hh);
        if (t >= 0 && f.Once("form")) { Sfx("form"); sub = "银 镜 凝 成"; }
        if (t >= T.freezeStart && f.Once("freeze")) Sfx("freeze");
        // 枪
        f.gunKick = Mathf.Max(0, f.gunKick - dt * 5);
        var gunP = GUN_POS + V(f.gunKick * .12f, 0, 0);
        gun.localPosition = M(gunP); gun.localRotation = Quaternion.Euler(0, 0, f.gunKick * -.35f * Mathf.Rad2Deg);
        var muzzleW = gunP + MUZZLE;

        // —— 第一击：偏头 → 弹丸 → 偏转 ——
        if (t >= T.swivel1Start && f.Once("sw1")) { Sfx("whoosh1"); sub = "偏 转"; }
        if (t >= T.fire1 && f.Once("fire1")) { Sfx("gunshot"); f.gunKick = 1; Flash(starOrange, muzzleW, .45f, .07f); SparkBurst(muzzleW, N(8), V(-1, 0, 0), .4f, 4); }
        bullet.gameObject.SetActive(false);
        if (t >= T.fire1 && t < tHit1 + .4f)
        {
            // 子步采样（保证折角精确落在命中点）
            float lo = Mathf.Max(T.fire1, t0); int steps = Mathf.Max(1, Mathf.CeilToInt((t - lo) * 240));
            for (int s = 1; s <= steps; s++)
            {
                float tt = lo + (t - lo) * s / steps;
                if (t0 < tHit1 && tt >= tHit1 && !f.cornerAdded) { hist1.Add(new Hist(P1, tHit1)); f.cornerAdded = true; }
                var p = tt < tHit1 ? MUZ0 + V(-(tt - T.fire1) * bulletSpeed, 0, 0) : P1 + R1 * ((tt - tHit1) * bulletOutSpeed);
                hist1.Add(new Hist(p, tt));
            }
            if (hist1.Count > 0)
            {
                var p = hist1[hist1.Count - 1].p;
                bullet.gameObject.SetActive(p.y < 7);
                bullet.localPosition = M(p);
                var dir = t < tHit1 ? V(-1, 0, 0) : R1;
                bullet.localRotation = Quaternion.FromToRotation(Vector3.up, M(dir));
            }
        }
        {
            float Lf = bulletTrailLife; while (hist1.Count > 0 && t - hist1[0].t > Lf) hist1.RemoveAt(0);
            if (hist1.Count > TRAIL_MAX - 1) hist1.RemoveRange(0, hist1.Count - (TRAIL_MAX - 1));
            sp1.Clear();
            Color oLin = bulletTrailOld.linear, nLin = bulletTrailNew.linear;
            foreach (var h in hist1)
            {
                float k = 1 - (t - h.t) / Lf;
                sp1.Add(new StripPt { p = h.p, w = .035f * (.3f + .7f * k), c = Color.Lerp(oLin, nLin, Mathf.Pow(Mathf.Max(k, 0), 3)).gamma, a = Mathf.Pow(Mathf.Clamp01(k), 1.4f) * .95f });
            }
        }
        if (t >= tHit1 && f.Once("hit1"))
        {
            Sfx("ping"); var lp = pose.Local(P1); glassMat.SetVector(ID_H1, new Vector4(lp.x, lp.y, 0, 1));
            Flash(starSilver, P1, .55f, .12f);
            SparkBurst(P1, N(14), R1, .5f, 5, Color.white, cyanWhite, life: .6f, grav: 4);
            SparkBurst(P1, N(8), R1, .7f, 4);
            var n = (R1 - V(-1, 0, 0)).normalized;
            Shock(P1 + n * .01f, n, .3f, .3f, hit1RingColor, .1f, .8f);
        }
        // 折角（入射 / 出射各 kinkLength，青白色）
        spK.Clear(); spKC.Clear();
        if (t >= tHit1 && t < tHit1 + kinkLife)
        {
            float k = (t - tHit1) / kinkLife, pop = BackOut(Mathf.Clamp01((t - tHit1) / .08f), 2), a = 1 - EaseIn(k), Lk = kinkLength * pop;
            var pts = new[] { P1 + V(Lk, 0, 0), P1, P1 + R1 * Lk };
            foreach (var p in pts) { spK.Add(new StripPt { p = p, w = .07f, c = kinkColor, a = a * .95f }); spKC.Add(new StripPt { p = p, w = .025f, c = kinkCoreColor, a = a }); }
        }

        // —— 第二击：紫球蓄能 → 镜子反向偏头 → 撞击 → 偏向远处地面 ——
        var O0 = OrbStart;
        if (t >= T.chargeStart && f.Once("chg")) { Sfx("charge"); sub = ""; }
        orb.gameObject.SetActive(false);
        if (t >= T.chargeStart && t < T.fire2)
        {
            float k = Seg(t, T.chargeStart, T.fire2);
            orb.gameObject.SetActive(true); orb.localPosition = M(O0); orb.localRotation = Quaternion.identity;
            orb.localScale = Vector3.one * (orbRadius * EaseOut(k) * (1 + Mathf.Sin(t * 40) * .04f));
            int cnt = RateN(90, dt);
            for (int i = 0; i < cnt; i++)
            {
                var d = V(Rnd(-1, 1), Rnd(-1, 1), Rnd(-1, 1)).normalized * Rnd(.5f, .9f);
                Emit(motes, O0 + d, d * -2.2f, .4f, Rnd(.03f, .06f), lilac, purple, .9f, fadeIn: .1f, fadePow: 4);
            }
        }
        if (t >= T.fire2 && f.Once("fire2")) { Sfx("launch"); f.gunKick = 1.5f; Shake(fire2Shake); Flash(starPurple, O0, .6f, .1f); }
        bool hasOc = false; Vector3 oc = Vector3.zero; float squash = 1;
        if (t >= T.fire2 && t < tHit2) { oc = O0 + V(-(t - T.fire2) * orbSpeed, 0, 0); hasOc = true; }
        else if (t >= tHit2 && t < tLand) { float k = t - tHit2; oc = C2 + R2 * (Mathf.Max(0, k - .03f) * orbOutSpeed); squash = 1 - .45f * Mathf.Exp(-k * 18); hasOc = true; }
        if (t0 < tHit2 && t >= tHit2 && !f.c2) { hist2.Add(new Hist(C2, tHit2)); f.c2 = true; }   // 折点（网页版在本帧点之后插入，这里按时间顺序插在前面）
        if (hasOc)
        {
            orb.gameObject.SetActive(true); orb.localPosition = M(oc);
            if (t >= tHit2 && t < tHit2 + .2f)
            {
                orb.localRotation = Quaternion.FromToRotation(Vector3.forward, M(N2));
                orb.localScale = new Vector3(orbRadius * (2 - squash), orbRadius * (2 - squash), orbRadius * squash);
            }
            else { orb.localRotation = Quaternion.identity; orb.localScale = Vector3.one * orbRadius; }
            hist2.Add(new Hist(oc, t));
            if (Chance(.7f, dt))
                Emit(dust, oc + V(Rnd(-.08f, .08f), Rnd(-.08f, .08f), Rnd(-.08f, .08f)), V(Rnd(-.2f, .2f), Rnd(0, .3f), Rnd(-.2f, .2f)), Rnd(.4f, .7f), Rnd(.12f, .2f),
                    orbSmoke, orbSmokeEnd, .5f, grow: 1.2f, drag: 2, fadePow: 1.5f);
        }
        orbShellMat.SetFloat(ID_TimeS, t);
        {
            float Lf = orbTrailLife; while (hist2.Count > 0 && t - hist2[0].t > Lf) hist2.RemoveAt(0);
            if (hist2.Count > TRAIL_MAX - 1) hist2.RemoveRange(0, hist2.Count - (TRAIL_MAX - 1));
            sp2.Clear();
            Color oLin = orbTrailColor.linear, nLin = orbTrailHeadColor.linear;
            foreach (var h in hist2)
            {
                float k = 1 - (t - h.t) / Lf;
                sp2.Add(new StripPt { p = h.p, w = .2f * (.25f + .75f * k), c = Color.Lerp(oLin, nLin, Mathf.Pow(Mathf.Max(k, 0), 4) * .6f).gamma, a = Mathf.Pow(Mathf.Clamp01(k), 1.6f) * .6f });
            }
        }
        if (t >= T.swivel2Start && f.Once("sw2")) Sfx("whoosh2");
        if (t >= tHit2 && f.Once("hit2"))
        {
            Sfx("heavy"); hitstop = hitStop; Shake(hit2Shake); sub = "偏 转";
            var lp = pose.Local(P2); glassMat.SetVector(ID_H2, new Vector4(lp.x, lp.y, 0, 1.5f)); glassMat.SetVector(ID_CrackC, new Vector4(lp.x, lp.y, 0, 0));
            Flash(starPurple, P2 + N2 * .05f, .9f, .14f); Flash(starSilver, P2 + N2 * .03f, .5f, .09f);
            SparkBurst(P2, N(22), N2 + R2, .6f, 4.5f, Color.white, lilac, life: .7f, grav: 5);
            for (int i = 0; i < N(16); i++)
            {
                var d = (V(Rnd(-1, 1), Rnd(-1, 1), Rnd(-1, 1)) + N2 * 1.3f).normalized;
                Emit(dust, P2 + N2 * .1f, d * Rnd(1, 2.2f), Rnd(.4f, .8f), Rnd(.12f, .22f), hitSmoke, hitSmokeEnd, .5f, grow: 1.6f, drag: 3, fadePow: 1.5f);
            }
            Shock(P2 + N2 * .02f, N2, .6f, .4f, hit2RingColor, .12f, .8f);
        }
        if (t >= tHit2 + .14f && f.Once("heal")) Sfx("heal");
        if (t >= tLand && f.Once("land"))
        {
            Sfx("boom"); Shake(landShake);
            Flash(starPurple, LAND + V(0, .45f, 0), 1.9f, .18f); Flash(starOrange, LAND + V(0, .3f, 0), 1.0f, .1f);
            Shock(LAND + V(0, .03f, 0), Vector3.up, 2.2f, .6f, groundRingColor, .1f, .8f);
            DustPuff(LAND, N(26), .5f, 3.2f, dustColor, dustColorEnd, up: 1.4f, size: 1.4f, life: 1.3f, a: .55f);
            DustPuff(LAND, N(12), .2f, 1.2f, landSmoke, landSmokeEnd, up: 3, size: 1.1f, life: 1.5f, a: .5f);
            Debris(LAND, N(34), 4.2f); SparkBurst(LAND + V(0, .1f, 0), N(20), V(0, 1, 0), .8f, 5, Color.white, lilac);
            scorch.localPosition = M(V(LAND.x, .013f, LAND.z)); scorch.localRotation = Quaternion.Euler(90, 0, 0) * Quaternion.Euler(0, 0, Rnd(0, 6) * Mathf.Rad2Deg);
        }
        float so = t >= tLand ? .8f * (1 - Seg(t, T.scorchFadeStart, T.scorchFadeEnd)) : 0;
        scorch.gameObject.SetActive(so > .001f); scorchMat.SetColor(ID_BaseColor, new Color(1, 1, 1, so));
        if (t >= T.swivel3Start && f.Once("sw3")) Sfx("whoosh3");
        // —— 收尾：侧翻成线 → 碎散 ——
        if (t >= T.flipStart && f.Once("flip")) { Sfx("shatter"); sub = ""; }
        if (t >= T.shatterStart && t < T.shatterEnd + .02f)
        {
            int cnt = RateN(200, dt);
            for (int i = 0; i < cnt; i++)
            {
                float sy = Rnd01() < .5f ? 1 : -1;
                var lp = V(0, sy * hh * (Rnd01() < .6f ? Rnd(.85f, 1) : Rnd(0, 1)), 0); var wp = pose.World(lp);
                var v = V(Rnd(-1, 1), Rnd(-.4f, 1), Rnd(-1, 1)) * Rnd(.5f, 1.6f) + V(0, -sy * .6f, 0);
                if (Rnd01() < .5f) SpawnShard(wp, v);
                Emit(motes, wp, v * .6f, Rnd(.7f, 1.3f), Rnd(.04f, .08f), cyanWhite, silverMote, .9f, grav: -.2f, drag: 1.5f, fadePow: 2);
            }
        }
        if (t >= T.shatterEnd && f.Once("shatEnd"))
        {
            var p = pose.pos;
            for (int i = 0; i < 10; i++) SpawnShard(p + V(0, Rnd(-.1f, .1f), 0), V(Rnd(-1, 1), Rnd(-.3f, 1), Rnd(-1, 1)) * Rnd(.6f, 1.4f));
        }
        if (t >= T.end) { fx = null; idle = 0; sub = ""; }
    }

    // ================================================================
    // 粒子 / 闪片 / 冲击环 / 碎片（网页坐标）
    // ================================================================
    void Emit(PartPool pool, Vector3 p, Vector3 v, float life, float size, Color c0, Color c1, float a = 1, float grow = 0, float stretch = 0,
              float grav = 0, float drag = 0, float fadeIn = 0, float fadePow = 2, bool floor = false)
        => pool.Emit(new Part { p = p, v = v, life = life, size = size, c0 = c0, c1 = c1, a = a, grow = grow, stretch = stretch, grav = grav, drag = drag, fadeIn = fadeIn, fadePow = fadePow, floor = floor });
    // 速度拉伸的实体火花：默认 45% 白热（白 → 橙）、其余（淡黄 → 暗红）；给定 c0 / c1 时全部用给定色（同网页 sparkBurst）
    void SparkBurst(Vector3 pos, int n, Vector3 dir, float spread, float speed, Color? c0 = null, Color? c1 = null, float life = 1, float size = 1, float grav = 7)
    {
        var dn = dir.normalized;
        for (int i = 0; i < n; i++)
        {
            var v = dn * (Rnd(.3f, 1) * speed) + V(Rnd(-1, 1), Rnd(-1, 1), Rnd(-1, 1)) * (speed * spread);
            bool hot = Rnd01() < .45f;
            Color a = c0 ?? (hot ? sparkWhite : sparkHot), b = c1 ?? (hot ? sparkOrange : sparkEmber);
            Emit(sparks, pos + V(Rnd(-.02f, .02f), Rnd(-.02f, .02f), Rnd(-.02f, .02f)), v, Rnd(.25f, .6f) * life, Rnd(.018f, .032f) * size, a, b, 1,
                stretch: Rnd(.022f, .04f), grav: grav, drag: 1.5f, fadePow: 3, floor: true);
        }
    }
    // 地面尘浪：沿地面向外扩散的柔边尘团（同网页 dustPuff）
    void DustPuff(Vector3 pos, int n, float r, float speed, Color c0, Color c1, float up = .6f, float life = 1, float size = 1, float a = .5f)
    {
        for (int i = 0; i < n; i++)
        {
            float ang = Rnd(0, Mathf.PI * 2); var d = V(Mathf.Cos(ang), 0, Mathf.Sin(ang));
            Emit(dust, pos + d * Rnd(0, r), d * (Rnd(.4f, 1) * speed) + V(0, Rnd(.2f, .8f) * up, 0), Rnd(.7f, 1.3f) * life, Rnd(.25f, .45f) * size,
                c0, c1, a, grow: 1.5f, drag: 2.6f, fadeIn: .05f, fadePow: 1.5f);
        }
    }
    // 碎石：短拉伸的实体小块，重力大，落地弹跳（同网页 debris）
    void Debris(Vector3 pos, int n, float speed)
    {
        for (int i = 0; i < n; i++)
        {
            float ang = Rnd(0, 6.28f); var v = V(Mathf.Cos(ang) * Rnd(.3f, 1), Rnd(.8f, 1.6f), Mathf.Sin(ang) * Rnd(.3f, 1)) * speed;
            var c = Rnd01() < .5f ? debrisDark : debrisLight;
            Emit(sparks, pos + V(Rnd(-.15f, .15f), .05f, Rnd(-.15f, .15f)), v, Rnd(.8f, 1.3f), Rnd(.045f, .09f), c, c, 1, stretch: Rnd(.004f, .01f), grav: 11, drag: .6f, fadePow: 6, floor: true);
        }
    }
    // 冲击环：环面法线 = normal（网页 setFromUnitVectors(z, n)）；Vector3.up = 平铺地面（网页 Q_GROUND）
    void Shock(Vector3 pos, Vector3 normal, float size, float life, Color col, float w, float a)
    {
        RingFx r = null; foreach (var x in rings) if (!x.on) { r = x; break; }
        if (r == null) { r = rings[0]; foreach (var x in rings) if (x.age / x.life > r.age / r.life) r = x; }
        r.on = true; r.age = 0; r.life = life; r.a = a;
        r.tr.gameObject.SetActive(true);
        r.tr.localPosition = M(pos); r.tr.localRotation = Quaternion.FromToRotation(Vector3.forward, M(normal));
        r.tr.localScale = Vector3.one * (size * 2);
        r.m.SetColor(ID_BaseColor, col); r.m.SetFloat(ID_W, w); r.m.SetFloat(ID_R, .2f); r.m.SetFloat(ID_A, a);
    }
    void UpdateRings(float dt)
    {
        foreach (var r in rings)
        {
            if (!r.on) continue;
            r.age += dt; float k = r.age / r.life;
            if (k >= 1) { r.on = false; r.tr.gameObject.SetActive(false); continue; }
            r.m.SetFloat(ID_R, .2f + .75f * EaseOut(k)); r.m.SetFloat(ID_A, r.a * (1 - k) * (1 - k));
        }
    }
    // 星形闪片：锯齿星形实体贴片（普通混合，非发光），面向相机、随机旋转、略放大并淡出（同网页 flash，Sprite 缩放 = 世界尺寸）
    void Flash(Texture2D tex, Vector3 pos, float size, float life)
    {
        FlashFx f = null; foreach (var x in flashes) if (!x.on) { f = x; break; }
        if (f == null) { f = flashes[0]; foreach (var x in flashes) if (x.age / x.life > f.age / f.life) f = x; }
        f.on = true; f.age = 0; f.life = life; f.size = size; f.rot = Rnd(0, 6);
        f.tr.gameObject.SetActive(true); f.tr.localPosition = M(pos); f.tr.localScale = Vector3.one * (size * .7f);
        f.m.SetTexture(ID_MainTex, tex); f.m.SetColor(ID_BaseColor, Color.white);
    }
    void UpdateFlashes(float dt)
    {
        foreach (var f in flashes)
        {
            if (!f.on) continue;
            f.age += dt; float k = f.age / f.life;
            if (k >= 1) { f.on = false; f.tr.gameObject.SetActive(false); continue; }
            f.tr.localScale = Vector3.one * (f.size * (.7f + .5f * k));
            f.m.SetColor(ID_BaseColor, new Color(1, 1, 1, 1 - k * k));
        }
    }
    // 银色三角碎片（同网页 spawnShard / updateShards）
    void SpawnShard(Vector3 p, Vector3 v)
    {
        ShardFx s = null; foreach (var x in shards) if (!x.on) { s = x; break; }
        if (s == null) return;
        s.on = true; s.t = 0; s.life = Rnd(.6f, 1.1f); s.p = p; s.v = v;
        s.w = V(Rnd(-14, 14), Rnd(-14, 14), Rnd(-14, 14)); s.scale = Rnd(1.3f, 2.6f); s.e = V(Rnd(0, 6), Rnd(0, 6), Rnd(0, 6));
        s.tr.gameObject.SetActive(true); var c = shardColor; c.a = 1; s.m.SetColor(ID_BaseColor, c);
        ApplyShard(s);
    }
    void UpdateShards(float dt)
    {
        foreach (var s in shards)
        {
            if (!s.on) continue;
            s.t += dt; s.v.y -= 4 * dt; s.v *= Mathf.Exp(-1.2f * dt); s.p += s.v * dt;
            if (s.p.y < .02f) { s.p.y = .02f; s.v = V(s.v.x * .4f, Mathf.Abs(s.v.y) * .2f, s.v.z * .4f); s.w *= .5f; }
            s.e += s.w * dt;
            float k = s.t / s.life; var c = shardColor; c.a = 1 - EaseIn(Mathf.Clamp01(k)); s.m.SetColor(ID_BaseColor, c);
            s.scale *= 1 - dt * .6f;
            if (k >= 1) { s.on = false; s.tr.gameObject.SetActive(false); continue; }
            ApplyShard(s);
        }
    }
    void ApplyShard(ShardFx s)
    {
        s.tr.localPosition = M(s.p);
        s.tr.localRotation = Basis(RotXYZ(Vector3.right, s.e), RotXYZ(Vector3.up, s.e), RotXYZ(Vector3.forward, s.e));   // three.js Euler XYZ
        s.tr.localScale = Vector3.one * s.scale;
    }
    void Shake(float s) => shake = Mathf.Max(shake, s);
    void Sfx(string name) { if (sound && sfx) { LastAudioClip = audioClips.Get(name, slowMotion); sfx.PlayOneShot(LastAudioClip, volume); } }

    // ---------------- 输入 ----------------
    void HandleInput()
    {
        bool space = false, tKey = false, mKey = false, aKey = false, mDown = false, mUp = false; Vector2 mPos = Vector2.zero;
#if ENABLE_INPUT_SYSTEM
        var kb = Keyboard.current; var ms = Mouse.current;
        if (kb != null) { space = kb.spaceKey.wasPressedThisFrame; tKey = kb.tKey.wasPressedThisFrame; mKey = kb.mKey.wasPressedThisFrame; aKey = kb.aKey.wasPressedThisFrame; }
        if (ms != null) { mDown = ms.leftButton.wasPressedThisFrame; mUp = ms.leftButton.wasReleasedThisFrame; mPos = ms.position.ReadValue(); }
#else
        space = Input.GetKeyDown(KeyCode.Space); tKey = Input.GetKeyDown(KeyCode.T); mKey = Input.GetKeyDown(KeyCode.M); aKey = Input.GetKeyDown(KeyCode.A);
        mDown = Input.GetMouseButtonDown(0); mUp = Input.GetMouseButtonUp(0); mPos = Input.mousePosition;
#endif
        if (keyboardTrigger)
        {
            if (space) Cast();
            if (tKey) slowMotion = !slowMotion;
            if (mKey) sound = !sound;
            if (aKey) autoLoop = !autoLoop;
        }
        if (!clickGroundToCast) return;
        if (mDown) { downPos = mPos; downValid = true; }
        if (mUp && downValid)
        {
            downValid = false;
            if ((mPos - downPos).magnitude > 6) return;   // 拖拽视角时不触发
            var cam = Cam; if (!cam) return;
            var ray = cam.ScreenPointToRay(mPos);
            if (Physics.Raycast(ray, out var hit, 500f, groundMask)) Cast(hit.point);
            else if (new Plane(Vector3.up, transform.position).Raycast(ray, out float d)) Cast(ray.GetPoint(d));
        }
    }

    // ---------------- 场景氛围（网页：雾 0x45474d 16–52 m、半球光 0xeef0f4 / 0x34373d、背景 0x3c3d42） ----------------
    void ApplySceneLook()
    {
        oldFog = RenderSettings.fog; oldFogMode = RenderSettings.fogMode; oldFogColor = RenderSettings.fogColor; oldFogStart = RenderSettings.fogStartDistance; oldFogEnd = RenderSettings.fogEndDistance;
        oldAmbMode = RenderSettings.ambientMode; oldAmbSky = RenderSettings.ambientSkyColor; oldAmbEq = RenderSettings.ambientEquatorColor; oldAmbGround = RenderSettings.ambientGroundColor;
        RenderSettings.fog = true; RenderSettings.fogMode = FogMode.Linear; RenderSettings.fogColor = new Color32(0x45, 0x47, 0x4d, 255);
        RenderSettings.fogStartDistance = 16 * effectScale; RenderSettings.fogEndDistance = 52 * effectScale;
        RenderSettings.ambientMode = AmbientMode.Trilight;
        var skyC = (Color)new Color32(0xee, 0xf0, 0xf4, 255); var grC = (Color)new Color32(0x34, 0x37, 0x3d, 255);
        RenderSettings.ambientSkyColor = skyC * .9f; RenderSettings.ambientEquatorColor = Color.Lerp(skyC, grC, .5f) * .9f; RenderSettings.ambientGroundColor = grC * .9f;
        var cam = Cam; if (cam) cam.backgroundColor = new Color32(0x3c, 0x3d, 0x42, 255);
        lookApplied = true;
    }
    void RestoreSceneLook()
    {
        RenderSettings.fog = oldFog; RenderSettings.fogMode = oldFogMode; RenderSettings.fogColor = oldFogColor; RenderSettings.fogStartDistance = oldFogStart; RenderSettings.fogEndDistance = oldFogEnd;
        RenderSettings.ambientMode = oldAmbMode; RenderSettings.ambientSkyColor = oldAmbSky; RenderSettings.ambientEquatorColor = oldAmbEq; RenderSettings.ambientGroundColor = oldAmbGround;
        lookApplied = false;
    }

    // ================================================================
    // 资源生成：材质 / 贴图
    // ================================================================
    void BuildMaterials()
    {
        glassMat = Own(new Material(glassShader) { name = "MirrorDeflect_Glass" }); glassMat.renderQueue = (int)RenderQueue.Transparent + 2;
        glassMat.SetVector(ID_Size, new Vector4(MIRROR_W, MIRROR_H, 0, 0));
        frameMat = Own(LitMat("MirrorDeflect_Frame", frameColor, 1, 1 - .14f));
        backMat = Own(LitMat("MirrorDeflect_Back", backColor, 1, 1 - .35f));   // 背板网格本身做成正反两面（网页 DoubleSide），材质保持背面剔除
        sparkMat = MakeFxMat(0, 6); sparkMat.name = "MirrorDeflect_Sparks";
        dustMat = MakeFxMat(1, 3); dustMat.name = "MirrorDeflect_Dust";
        moteMat = MakeFxMat(1, 5); moteMat.name = "MirrorDeflect_Motes";
        bulletMat = MakeFxMat(4, 8); bulletMat.name = "MirrorDeflect_Bullet"; bulletMat.SetFloat(ID_ZWrite, 1);   // 网页 MeshBasic 不透明：写深度
        orbCoreMat = MakeFxMat(4, 5); orbCoreMat.name = "MirrorDeflect_OrbCore"; orbCoreMat.SetFloat(ID_ZWrite, 1);   // 内核不透明（先画、写深度），外壳 +7 再叠上
        orbShellMat = Own(new Material(orbShader) { name = "MirrorDeflect_OrbShell" }); orbShellMat.renderQueue = (int)RenderQueue.Transparent + 7;
        scorchMat = MakeFxMat(2, 1); scorchMat.name = "MirrorDeflect_Scorch"; scorchMat.SetTexture(ID_MainTex, scorchTex);
        shadowMat = MakeFxMat(4, 0); shadowMat.name = "MirrorDeflect_GunShadow";
        skyMat = MakeFxMat(5, 0); skyMat.name = "MirrorDeflect_Sky"; skyMat.renderQueue = (int)RenderQueue.Background;
        skyMat.SetFloat(ID_Cull, (float)CullMode.Front); skyMat.SetFloat(ID_ZWrite, 1);
        defMat = Own(LitMat("MirrorDeflect_Defender", defenderColor, 0, 1 - .7f));
        atkMat = Own(LitMat("MirrorDeflect_Attacker", attackerColor, 0, 1 - .8f));
        atkHeadMat = Own(LitMat("MirrorDeflect_AttackerHead", attackerHeadColor, 0, 1 - .95f));
        metalMat = Own(LitMat("MirrorDeflect_GunMetal", gunMetalColor, .65f, 1 - .42f));
        woodMat = Own(LitMat("MirrorDeflect_GunWood", gunWoodColor, 0, 1 - .8f));
        groundMat = Own(LitMat("MirrorDeflect_Ground", groundColor, 0, 1 - .95f));
        pillarMat = Own(LitMat("MirrorDeflect_Pillar", pillarColor, 0, 1 - .8f));
        pillarMat2 = Own(LitMat("MirrorDeflect_Pillar2", pillarColor2, 0, 1 - .7f));
        ApplyColors();
    }
    void ApplyColors()
    {
        glassMat.SetColor("_Color", Color.white);
        SetLinear(glassMat, "_Tint", mirrorTint); SetLinear(glassMat, "_TintAdd", mirrorTintAdd); SetLinear(glassMat, "_Liquid", liquidColor);
        SetLinear(glassMat, "_FrostEdge", frostEdgeColor); SetLinear(glassMat, "_RippleLight", rippleLightColor); SetLinear(glassMat, "_SweepColor", sweepColor);
        SetLinear(glassMat, "_EdgeColor", mirrorEdgeColor); SetLinear(glassMat, "_CrackDark", crackDarkColor); SetLinear(glassMat, "_CrackLight", crackLightColor);
        frameMat.SetColor(ID_BaseColor, frameColor); backMat.SetColor(ID_BaseColor, backColor);
        bulletMat.SetColor(ID_BaseColor, bulletColor); orbCoreMat.SetColor(ID_BaseColor, orbCoreColor);
        orbShellMat.SetColor("_Inner", orbInnerColor); orbShellMat.SetColor("_Outer", orbOuterColor); orbShellMat.SetColor("_Swirl", orbSwirlColor); orbShellMat.SetFloat("_Alpha", 1);
        shadowMat.SetColor(ID_BaseColor, new Color(0, 0, 0, .18f));
        SetLinear(skyMat, "_SkyLow", skyLow); SetLinear(skyMat, "_SkyMid", skyMid); SetLinear(skyMat, "_SkyHigh", skyHigh);
        defMat.SetColor(ID_BaseColor, defenderColor); atkMat.SetColor(ID_BaseColor, attackerColor); atkHeadMat.SetColor(ID_BaseColor, attackerHeadColor);
        metalMat.SetColor(ID_BaseColor, gunMetalColor); woodMat.SetColor(ID_BaseColor, gunWoodColor); groundMat.SetColor(ID_BaseColor, groundColor);
        pillarMat.SetColor(ID_BaseColor, pillarColor); pillarMat2.SetColor(ID_BaseColor, pillarColor2);
        foreach (var s in shards) if (s != null) s.m.SetColor("_EmissionColor", shardEmissive);
    }
    // 网页版着色器里的线性常量：用 SetVector 写入，避免 SetColor 的 sRGB → 线性转换
    static void SetLinear(Material m, string prop, Color c) => m.SetVector(prop, new Vector4(c.r, c.g, c.b, c.a));
    Material LitMat(string name, Color col, float metallic, float smoothness)
    {
        var m = new Material(litShader) { name = name };
        m.SetColor(ID_BaseColor, col); m.SetFloat("_Metallic", metallic); m.SetFloat("_Smoothness", smoothness);
        return m;
    }
    // URP/Lit 透明（普通混合、写深度可选、双面可选）
    Material LitTransparent(string name, Color col, float metallic, float smoothness, int queueOffset, bool doubleSided)
    {
        var m = LitMat(name, col, metallic, smoothness);
        m.SetFloat("_Surface", 1); m.SetFloat("_Blend", 0);
        m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha); m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
        m.SetFloat("_SrcBlendAlpha", (float)BlendMode.One); m.SetFloat("_DstBlendAlpha", (float)BlendMode.OneMinusSrcAlpha);
        m.SetFloat("_ZWrite", 1); m.SetFloat("_Cull", (float)(doubleSided ? CullMode.Off : CullMode.Back)); m.SetOverrideTag("RenderType", "Transparent");
        m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); m.DisableKeyword("_ALPHAPREMULTIPLY_ON");
        m.renderQueue = (int)RenderQueue.Transparent + queueOffset;
        return m;
    }
    Material MakeFxMat(int mode, int queueOffset)
    {
        var m = Own(new Material(fxShader) { name = "MirrorDeflect_Fx" }); m.SetFloat(ID_Mode, mode); m.SetColor(ID_BaseColor, Color.white);
        m.SetFloat(ID_Cull, (float)CullMode.Off); m.SetFloat(ID_ZWrite, 0);
        m.renderQueue = (int)RenderQueue.Transparent + queueOffset; return m;
    }

    void BuildTextures()
    {
        starSilver = Own(StarTex(starSilverColors, 11)); starOrange = Own(StarTex(starOrangeColors, 12)); starPurple = Own(StarTex(starPurpleColors, 13));
        scorchTex = Own(ScorchTex());
    }
    // 网页 starTexOf：256² 画布上三层 8 角锯齿星（外 124 / 34、中 92 / 26、内 58 / 18），长角半径随机 0.72–1（3×3 超采样抗锯齿）
    Texture2D StarTex(Color[] cols, int seed)
    {
        const int S = 256; var rr = new System.Random(seed);
        var polys = new List<Vector2[]>();
        float[,] spec = { { 124, 34 }, { 92, 26 }, { 58, 18 } };
        for (int l = 0; l < 3; l++)
        {
            var pts = new Vector2[16];
            for (int i = 0; i < 16; i++)
            {
                float a = i / 16f * Mathf.PI * 2 + .2f, rad = (i % 2 == 1 ? spec[l, 1] : spec[l, 0]) * (i % 2 == 1 ? 1 : .72f + .28f * (float)rr.NextDouble());
                pts[i] = new Vector2(128 + Mathf.Cos(a) * rad, 128 + Mathf.Sin(a) * rad);
            }
            polys.Add(pts);
        }
        var px = new Color[S * S];
        for (int y = 0; y < S; y++) for (int x = 0; x < S; x++)
        {
            Color acc = new Color(0, 0, 0, 0);
            for (int sy = 0; sy < 3; sy++) for (int sx = 0; sx < 3; sx++)
            {
                var p = new Vector2(x + (sx + .5f) / 3f, y + (sy + .5f) / 3f); Color c = new Color(0, 0, 0, 0);
                for (int l = 0; l < 3; l++) if (Inside(polys[l], p)) c = l < cols.Length ? cols[l] : Color.white;
                c.a = c.a > 0 ? 1 : 0; acc.r += c.r * c.a; acc.g += c.g * c.a; acc.b += c.b * c.a; acc.a += c.a;
            }
            var o = acc.a > 0 ? new Color(acc.r / acc.a, acc.g / acc.a, acc.b / acc.a, acc.a / 9f) : new Color(1, 1, 1, 0);
            px[(S - 1 - y) * S + x] = o;
        }
        var t = new Texture2D(S, S, TextureFormat.RGBA32, false) { name = "MirrorDeflect_Star", wrapMode = TextureWrapMode.Clamp };
        t.SetPixels(px); t.Apply(); return t;
    }
    static bool Inside(Vector2[] poly, Vector2 p)
    {
        bool c = false;
        for (int i = 0, j = poly.Length - 1; i < poly.Length; j = i++)
            if ((poly[i].y > p.y) != (poly[j].y > p.y) && p.x < (poly[j].x - poly[i].x) * (p.y - poly[i].y) / (poly[j].y - poly[i].y) + poly[i].x) c = !c;
        return c;
    }
    // 网页 scorchTex：径向渐变（中心 rgba(20,16,26,.85) → .45 处 (30,26,34,.55) → 边缘透明）+ 14 道放射状暗裂纹（3 px，rgba(15,12,18,.5)）
    Texture2D ScorchTex()
    {
        const int S = 256; var rr = new System.Random(7);
        float R01() => (float)rr.NextDouble();
        var px = new Color[S * S];
        Color c0 = new Color(20 / 255f, 16 / 255f, 26 / 255f, .85f), c1 = new Color(30 / 255f, 26 / 255f, 34 / 255f, .55f), c2 = new Color(40 / 255f, 38 / 255f, 40 / 255f, 0);
        for (int y = 0; y < S; y++) for (int x = 0; x < S; x++)
        {
            float d = Mathf.Sqrt((x + .5f - 128) * (x + .5f - 128) + (y + .5f - 128) * (y + .5f - 128)) / 128f;
            px[y * S + x] = d < .45f ? Color.Lerp(c0, c1, d / .45f) : d < 1 ? Color.Lerp(c1, c2, (d - .45f) / .55f) : c2;
        }
        var lc = new Color(15 / 255f, 12 / 255f, 18 / 255f, .5f);
        for (int i = 0; i < 14; i++)
        {
            float a = R01() * 6.28f, a2 = a + (R01() * .4f - .2f), len = 70 + R01() * 50;
            Vector2 p0 = new Vector2(128 + Mathf.Cos(a) * 30, 128 + Mathf.Sin(a) * 30), p1 = new Vector2(128 + Mathf.Cos(a2) * len, 128 + Mathf.Sin(a2) * len);
            int x0 = Mathf.Max(0, (int)Mathf.Min(p0.x, p1.x) - 3), x1 = Mathf.Min(S - 1, (int)Mathf.Max(p0.x, p1.x) + 3);
            int y0 = Mathf.Max(0, (int)Mathf.Min(p0.y, p1.y) - 3), y1 = Mathf.Min(S - 1, (int)Mathf.Max(p0.y, p1.y) + 3);
            for (int y = y0; y <= y1; y++) for (int x = x0; x <= x1; x++)
            {
                var p = new Vector2(x + .5f, y + .5f); var ab = p1 - p0; float tt = Mathf.Clamp01(Dot2(p - p0, ab) / Mathf.Max(Dot2(ab, ab), 1e-4f));
                float dist = (p - (p0 + ab * tt)).magnitude, cov = Mathf.Clamp01(2.0f - dist);   // 线宽 3 px（半宽 1.5 + 0.5 px 抗锯齿）
                if (cov <= 0) continue;
                var dst = px[y * S + x]; float sa = lc.a * cov, oa = sa + dst.a * (1 - sa);
                px[y * S + x] = oa > 0 ? new Color((lc.r * sa + dst.r * dst.a * (1 - sa)) / oa, (lc.g * sa + dst.g * dst.a * (1 - sa)) / oa, (lc.b * sa + dst.b * dst.a * (1 - sa)) / oa, oa) : dst;
            }
        }
        var t = new Texture2D(S, S, TextureFormat.RGBA32, false) { name = "MirrorDeflect_Scorch", wrapMode = TextureWrapMode.Clamp };
        t.SetPixels(px); t.Apply(); return t;
    }

    // ================================================================
    // 场景 / 角色 / 镜子 / 弹丸
    // ================================================================
    void BuildBackdrop()
    {
        backdrop = new GameObject("Backdrop").transform; backdrop.SetParent(stage, false);
        AddMesh("Ground", backdrop, Own(Disc(40, 64).ToMesh("MirrorDeflect_Ground")), groundMat, false).GetComponent<MeshRenderer>().receiveShadows = true;
        for (int i = 0; i < 14; i++)
        {
            float a = i / 14f * Mathf.PI * 2 + .33f, R = 24 + (i % 3) * 3, h = 2.5f + (i * 37 % 5) * .8f;
            var md = i % 2 == 1 ? Box(1.2f, h, 1.2f) : Cylinder(.5f, .6f, h, 16);
            var go = AddMesh("Pillar", backdrop, Own(md.ToMesh("MirrorDeflect_Pillar")), i % 4 == 1 ? pillarMat2 : pillarMat, false);
            go.transform.localPosition = M(V(Mathf.Cos(a) * R, h / 2, Mathf.Sin(a) * R));
        }
        sky = AddMesh("SkyDome", backdrop, Own(Sphere(60, 32, 16).ToMesh("MirrorDeflect_Sky")), skyMat, false).transform;
    }
    void BuildActors()
    {
        var eyeMat = Own(LitMat("MirrorDeflect_DefEye", new Color32(0x1a, 0x1d, 0x22, 255), 0, 0));
        var atkEyeMat = Own(LitMat("MirrorDeflect_AtkEye", new Color32(0x2a, 0x1d, 0x17, 255), 0, 0));
        // 防守者（左，蓝灰胶囊，面朝 +x），抬起的手臂绕肩（网页 defArm）转动
        defender = new GameObject("Defender").transform; defender.SetParent(stage, false); defender.localPosition = M(V(DEF_X, 0, 0));
        AddMesh("Body", defender, Own(Capsule(.28f, .7f).Moved(V(0, .85f, 0)).ToMesh("MirrorDeflect_DefBody")), defMat, true);
        AddMesh("Head", defender, Own(Sphere(.22f, 20, 14).Moved(V(0, 1.62f, 0)).ToMesh("MirrorDeflect_DefHead")), defMat, true);
        AddMesh("Eye", defender, Own(Box(.06f, .05f, .2f).Moved(V(.2f, 1.66f, 0)).ToMesh("MirrorDeflect_DefEye")), eyeMat, false);
        defArm = new GameObject("Arm").transform; defArm.SetParent(defender, false); defArm.localPosition = M(V(.05f, 1.28f, .26f));
        AddMesh("ArmMesh", defArm, Own(Capsule(.07f, .42f).Moved(V(0, -.25f, 0)).ToMesh("MirrorDeflect_DefArm")), defMat, true);
        // 攻击者（右，红色胶囊木偶，持枪朝 -x）
        attacker = new GameObject("Attacker").transform; attacker.SetParent(stage, false); attacker.localPosition = M(V(ATK_X, 0, 0));
        AddMesh("Body", attacker, Own(Capsule(.28f, .7f).Moved(V(0, .85f, 0)).ToMesh("MirrorDeflect_AtkBody")), atkMat, true);
        AddMesh("Head", attacker, Own(Sphere(.22f, 20, 14).Moved(V(0, 1.62f, 0)).ToMesh("MirrorDeflect_AtkHead")), atkHeadMat, true);
        AddMesh("Eye", attacker, Own(Box(.06f, .05f, .2f).Moved(V(-.2f, 1.66f, 0)).ToMesh("MirrorDeflect_AtkEye")), atkEyeMat, false);
        { var md = new MeshData(); md.Add(Capsule(.07f, .5f), V(-.36f, 1.25f, 0), V(0, 0, Mathf.PI / 2 - .25f)); AddMesh("Arm", attacker, Own(md.ToMesh("MirrorDeflect_AtkArm")), atkMat, true); }
        // 枪（单枪，沿用既有预览造型）：枪身 + 枪管 + 木握把 + 准星 + 扳机护圈
        gun = new GameObject("Gun").transform; gun.SetParent(stage, false); gun.localPosition = M(GUN_POS);
        var gm = new MeshData();
        gm.Add(Box(.5f, .14f, .09f), Vector3.zero);
        gm.Add(Cylinder(.03f, .03f, .55f, 10), V(-.48f, .03f, 0), V(0, 0, Mathf.PI / 2));
        gm.Add(Box(.04f, .04f, .02f), V(-.7f, .07f, 0));
        gm.Add(Torus(.06f, .012f, 6, 12, Mathf.PI), V(.02f, -.08f, 0), V(0, 0, Mathf.PI));
        AddMesh("GunMetal", gun, Own(gm.ToMesh("MirrorDeflect_GunMetal")), metalMat, true);
        var wm = new MeshData(); wm.Add(Box(.11f, .28f, .08f), V(.14f, -.16f, 0), V(0, 0, -.3f));
        AddMesh("GunGrip", gun, Own(wm.ToMesh("MirrorDeflect_GunGrip")), woodMat, true);
        gunShadow = AddMesh("GunShadow", stage, Own(Disc(.4f, 24).ToMesh("MirrorDeflect_GunShadow")), shadowMat, false).transform;
        gunShadow.localPosition = M(V(GUN_POS.x - .2f, .012f, GUN_POS.z));
    }
    void BuildMirror()
    {
        // 层级：mirror（位置 + 朝向 ψ/φ + 收尾侧翻，网页 mRoot × mSpin）→ 镜面 / 背板 / 边框 / 镜钉
        mirrorTr = new GameObject("Mirror").transform; mirrorTr.SetParent(stage, false);
        glassTr = AddMesh("Glass", mirrorTr, Own(Plane(MIRROR_W, MIRROR_H, 52, 92, false).ToMesh("MirrorDeflect_Glass")), glassMat, false).transform;
        glassMR = glassTr.GetComponent<MeshRenderer>();
        reflection = glassTr.gameObject.AddComponent<MirrorPlanarReflection>();
        reflection.targetRenderer = glassMR; reflection.hideWhileRendering = new Renderer[] { glassMR };
        reflection.localNormal = Vector3.back; reflection.clipPlaneOffset = .002f;
        backTr = AddMesh("Back", mirrorTr, Own(Plane(MIRROR_W, MIRROR_H, 1, 1, true).ToMesh("MirrorDeflect_Back")), backMat, true).transform;
        backTr.localPosition = M(V(0, 0, -.012f)); backMR = backTr.GetComponent<MeshRenderer>();
        var vbar = Own(Box(BAR, MIRROR_H + BAR, .05f).ToMesh("MirrorDeflect_BarV")); var hbar = Own(Box(1, BAR, .05f).ToMesh("MirrorDeflect_BarH"));
        barL = AddMesh("BarL", mirrorTr, vbar, frameMat, true).transform; barR = AddMesh("BarR", mirrorTr, vbar, frameMat, true).transform;
        barT = AddMesh("BarT", mirrorTr, hbar, frameMat, true).transform; barB = AddMesh("BarB", mirrorTr, hbar, frameMat, true).transform;
        var nubMesh = Own(Octahedron(.055f).ToMesh("MirrorDeflect_Nub"));
        for (int i = 0; i < 4; i++) nubs[i] = AddMesh("Nub", mirrorTr, nubMesh, frameMat, false).transform;
    }
    void BuildProjectiles()
    {
        bullet = AddMesh("Bullet", stage, Own(Capsule(.035f, .12f).ToMesh("MirrorDeflect_Bullet")), bulletMat, false).transform;
        bullet.gameObject.SetActive(false);
        orb = new GameObject("Orb").transform; orb.SetParent(stage, false);
        var core = AddMesh("OrbCore", orb, Own(Sphere(1, 24, 16).ToMesh("MirrorDeflect_OrbCore")), orbCoreMat, false).transform; core.localScale = Vector3.one * .55f;
        AddMesh("OrbShell", orb, Own(Sphere(1, 32, 20).ToMesh("MirrorDeflect_OrbShell")), orbShellMat, false);
        orb.localScale = Vector3.one * orbRadius; orb.gameObject.SetActive(false);
        scorch = AddMesh("Scorch", stage, quadMesh, scorchMat, false).transform; scorch.localScale = Vector3.one * 2.2f; scorch.gameObject.SetActive(false);
        var sm = new MeshData();   // 三角碎片（双面：正反各一片，法线 ±z，同网页 DoubleSide）
        Vector3 a = V(0, .05f, 0), b = V(-.03f, -.03f, 0), c = V(.035f, -.02f, 0);
        sm.v.AddRange(new[] { a, b, c, a, b, c }); sm.n.AddRange(new[] { Vector3.forward, Vector3.forward, Vector3.forward, Vector3.back, Vector3.back, Vector3.back });
        for (int i = 0; i < 6; i++) sm.uv.Add(Vector2.zero);
        sm.Tri(0, 1, 2); sm.Tri(3, 5, 4);
        shardMesh = Own(sm.ToMesh("MirrorDeflect_Shard"));
    }

    GameObject AddMesh(string name, Transform parent, Mesh mesh, Material mat, bool shadows)
    {
        var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
        go.transform.SetParent(parent, false);
        go.GetComponent<MeshFilter>().sharedMesh = mesh;
        var mr = go.GetComponent<MeshRenderer>(); mr.sharedMaterial = mat;
        mr.shadowCastingMode = shadows ? ShadowCastingMode.On : ShadowCastingMode.Off; mr.receiveShadows = shadows;
        return go;
    }
    T Own<T>(T o) where T : Object { owned.Add(o); return o; }
    static Mesh Quad()
    {
        var m = new Mesh { name = "MirrorDeflect_Quad" };
        m.vertices = new[] { new Vector3(-.5f, -.5f, 0), new Vector3(.5f, -.5f, 0), new Vector3(-.5f, .5f, 0), new Vector3(.5f, .5f, 0) };
        m.uv = new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 1), new Vector2(1, 1) };
        m.colors = new[] { Color.white, Color.white, Color.white, Color.white };
        m.triangles = new[] { 0, 2, 1, 1, 2, 3 };
        m.RecalculateNormals(); m.RecalculateBounds(); return m;
    }

    // ================================================================
    // 程序化几何（网页坐标、右手系；同 three.js 各 Geometry 的参数含义）
    // ================================================================
    class MeshData
    {
        public readonly List<Vector3> v = new List<Vector3>(), n = new List<Vector3>(); public readonly List<Vector2> uv = new List<Vector2>(); public readonly List<int> t = new List<int>();
        public void Tri(int a, int b, int c) { t.Add(a); t.Add(b); t.Add(c); }
        // 平面着色三角形：法线取面法线并朝向远离 center 的一侧
        public void FlatTri(Vector3 a, Vector3 b, Vector3 c, Vector3 center)
        {
            var nn = Vector3.Cross(b - a, c - a); if (nn.sqrMagnitude < 1e-14f) return; nn = nn.normalized;
            if (Vector3.Dot(nn, (a + b + c) / 3 - center) < 0) nn = -nn;
            int k = v.Count; v.Add(a); v.Add(b); v.Add(c); n.Add(nn); n.Add(nn); n.Add(nn);
            uv.Add(Vector2.zero); uv.Add(Vector2.zero); uv.Add(Vector2.zero); Tri(k, k + 1, k + 2);
        }
        // 按 three.js Object3D 的 position / rotation（Euler XYZ）变换后并入
        public void Add(MeshData s, Vector3 pos, Vector3 euler = default)
        {
            int bas = v.Count;
            for (int i = 0; i < s.v.Count; i++) { v.Add(pos + RotXYZ(s.v[i], euler)); n.Add(RotXYZ(s.n[i], euler).normalized); uv.Add(s.uv[i]); }
            foreach (int i in s.t) t.Add(bas + i);
        }
        public MeshData Moved(Vector3 pos) { var m = new MeshData(); m.Add(this, pos); return m; }
        // 转成 Unity 网格：z 取反（镜像到左手系），并按法线重排每个三角形的绕序（Unity 正面 = Cross(b - a, c - a) 朝外）；顶点色全白
        public Mesh ToMesh(string name)
        {
            var vv = new List<Vector3>(v.Count); var nn = new List<Vector3>(n.Count);
            for (int i = 0; i < v.Count; i++) { vv.Add(M(v[i])); nn.Add(M(n[i])); }
            var tt = new List<int>(t.Count);
            for (int i = 0; i < t.Count; i += 3)
            {
                int a = t[i], b = t[i + 1], c = t[i + 2];
                var fn = Vector3.Cross(vv[b] - vv[a], vv[c] - vv[a]);
                if (fn.sqrMagnitude < 1e-16f) continue;   // 退化三角形
                if (Vector3.Dot(fn, nn[a] + nn[b] + nn[c]) < 0) { int k = b; b = c; c = k; }
                tt.Add(a); tt.Add(b); tt.Add(c);
            }
            var cols = new List<Color>(vv.Count); for (int i = 0; i < vv.Count; i++) cols.Add(Color.white);
            var m = new Mesh { name = name, indexFormat = vv.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
            m.SetVertices(vv); m.SetNormals(nn); m.SetUVs(0, uv); m.SetColors(cols); m.SetTriangles(tt, 0, true);
            m.RecalculateBounds();
            return m;
        }
    }
    // three.js Euler 'XYZ'：R = Rx · Ry · Rz（先绕 z，再绕 y，最后绕 x）
    static Vector3 RotXYZ(Vector3 p, Vector3 e)
    {
        if (e == Vector3.zero) return p;
        float c = Mathf.Cos(e.z), s = Mathf.Sin(e.z); p = new Vector3(p.x * c - p.y * s, p.x * s + p.y * c, p.z);
        c = Mathf.Cos(e.y); s = Mathf.Sin(e.y); p = new Vector3(p.x * c + p.z * s, p.y, -p.x * s + p.z * c);
        c = Mathf.Cos(e.x); s = Mathf.Sin(e.x); p = new Vector3(p.x, p.y * c - p.z * s, p.y * s + p.z * c);
        return p;
    }
    static Vector3 RotY(Vector3 p, float a) { float c = Mathf.Cos(a), s = Mathf.Sin(a); return new Vector3(p.x * c + p.z * s, p.y, -p.x * s + p.z * c); }
    static Vector3 RotX(Vector3 p, float a) { float c = Mathf.Cos(a), s = Mathf.Sin(a); return new Vector3(p.x, p.y * c - p.z * s, p.y * s + p.z * c); }
    // 网页旋转（三轴 X / Y / Z）的镜像 = Unity 旋转 [Mx, My, -Mz]
    static Quaternion Basis(Vector3 X, Vector3 Y, Vector3 Z) => Quaternion.LookRotation(-M(Z), M(Y));

    static MeshData Box(float w, float h, float d)
    {
        var md = new MeshData(); var hs = V(w / 2, h / 2, d / 2);
        for (int face = 0; face < 6; face++)
        {
            int ax = face / 2; float sg = face % 2 == 0 ? 1 : -1; int ua = (ax + 1) % 3, va = (ax + 2) % 3;
            var nn = Vector3.zero; nn[ax] = sg; int bas = md.v.Count;
            for (int j = 0; j < 2; j++) for (int i = 0; i < 2; i++)
            {
                var p = Vector3.zero; p[ax] = sg * hs[ax]; p[ua] = (i * 2 - 1) * hs[ua]; p[va] = (j * 2 - 1) * hs[va];
                md.v.Add(p); md.n.Add(nn); md.uv.Add(new Vector2(i, j));
            }
            md.Tri(bas, bas + 1, bas + 3); md.Tri(bas, bas + 3, bas + 2);
        }
        return md;
    }
    // 同 PlaneGeometry(w, h, sx, sy)：XY 平面、法线 +z；twoSided = 再加一层法线 -z 的背面（网页 DoubleSide 背板）
    static MeshData Plane(float w, float h, int sx, int sy, bool twoSided)
    {
        var md = new MeshData();
        for (int side = 0; side < (twoSided ? 2 : 1); side++)
        {
            int bas = md.v.Count; var nn = side == 0 ? Vector3.forward : Vector3.back;
            for (int j = 0; j <= sy; j++) for (int i = 0; i <= sx; i++)
            {
                md.v.Add(V(-w / 2 + w * i / sx, -h / 2 + h * j / sy, 0)); md.n.Add(nn); md.uv.Add(new Vector2(i / (float)sx, j / (float)sy));
            }
            for (int j = 0; j < sy; j++) for (int i = 0; i < sx; i++)
            {
                int a = bas + j * (sx + 1) + i, b = a + 1, c = a + sx + 1, d = c + 1;
                md.Tri(a, b, d); md.Tri(a, d, c);
            }
        }
        return md;
    }
    // 同 CircleGeometry(r, seg) 再 rotation.x = -π/2：地面圆盘，法线 +y
    static MeshData Disc(float r, int seg)
    {
        var md = new MeshData(); md.v.Add(Vector3.zero); md.n.Add(Vector3.up); md.uv.Add(new Vector2(.5f, .5f));
        for (int i = 0; i <= seg; i++) { float a = i / (float)seg * Mathf.PI * 2; md.v.Add(V(Mathf.Cos(a) * r, 0, Mathf.Sin(a) * r)); md.n.Add(Vector3.up); md.uv.Add(new Vector2(Mathf.Cos(a) * .5f + .5f, Mathf.Sin(a) * .5f + .5f)); }
        for (int i = 0; i < seg; i++) md.Tri(0, i + 1, i + 2);
        return md;
    }
    // 同 SphereGeometry(radius, widthSegments, heightSegments)
    static MeshData Sphere(float rad, int ws, int hs, float thetaStart = 0, float thetaLen = Mathf.PI)
    {
        var md = new MeshData();
        for (int y = 0; y <= hs; y++)
        {
            float vv = y / (float)hs, th = thetaStart + vv * thetaLen;
            for (int x = 0; x <= ws; x++)
            {
                float u = x / (float)ws, ph = u * Mathf.PI * 2;
                var p = V(-rad * Mathf.Cos(ph) * Mathf.Sin(th), rad * Mathf.Cos(th), rad * Mathf.Sin(ph) * Mathf.Sin(th));
                md.v.Add(p); md.n.Add(rad > 0 ? (p / rad).normalized : Vector3.up); md.uv.Add(new Vector2(u, 1 - vv));
            }
        }
        int row = ws + 1;
        for (int y = 0; y < hs; y++) for (int x = 0; x < ws; x++)
        {
            int a = y * row + x + 1, b = y * row + x, c = (y + 1) * row + x, d = (y + 1) * row + x + 1;
            if (y != 0 || thetaStart > 0) md.Tri(a, b, d);
            if (y != hs - 1 || thetaStart + thetaLen < Mathf.PI) md.Tri(b, c, d);
        }
        return md;
    }
    // 同 CylinderGeometry(radiusTop, radiusBottom, height, radialSegments)，带端盖
    static MeshData Cylinder(float rTop, float rBot, float h, int rs, bool caps = true)
    {
        var md = new MeshData(); float slope = (rBot - rTop) / h;
        for (int y = 0; y <= 1; y++)
        {
            float rr = y * (rBot - rTop) + rTop;
            for (int x = 0; x <= rs; x++)
            {
                float u = x / (float)rs, th = u * Mathf.PI * 2, s = Mathf.Sin(th), c = Mathf.Cos(th);
                md.v.Add(V(rr * s, -y * h + h / 2, rr * c)); md.n.Add(V(s, slope, c).normalized); md.uv.Add(new Vector2(u, 1 - y));
            }
        }
        for (int x = 0; x < rs; x++) { int a = x, b = x + rs + 1, c = x + rs + 2, d = x + 1; md.Tri(a, b, d); md.Tri(b, c, d); }
        if (!caps) return md;
        for (int top = 0; top < 2; top++)
        {
            float rr = top == 0 ? rTop : rBot, yy = top == 0 ? h / 2 : -h / 2, sg = top == 0 ? 1 : -1;
            if (rr <= 0) continue;
            int cen = md.v.Count; md.v.Add(V(0, yy, 0)); md.n.Add(V(0, sg, 0)); md.uv.Add(new Vector2(.5f, .5f));
            for (int x = 0; x <= rs; x++)
            {
                float th = x / (float)rs * Mathf.PI * 2;
                md.v.Add(V(rr * Mathf.Sin(th), yy, rr * Mathf.Cos(th))); md.n.Add(V(0, sg, 0)); md.uv.Add(new Vector2(Mathf.Cos(th) * .5f + .5f, Mathf.Sin(th) * .5f + .5f));
            }
            for (int x = 0; x < rs; x++) md.Tri(cen, cen + 1 + x, cen + 2 + x);
        }
        return md;
    }
    // 同 CapsuleGeometry(radius, length)：上下半球 + 圆柱（中心在原点）
    static MeshData Capsule(float r, float len)
    {
        var md = new MeshData();
        md.Add(Sphere(r, 16, 6, 0, Mathf.PI / 2), V(0, len / 2, 0));
        md.Add(Cylinder(r, r, len, 16, false), Vector3.zero);
        md.Add(Sphere(r, 16, 6, Mathf.PI / 2, Mathf.PI / 2), V(0, -len / 2, 0));
        return md;
    }
    // 同 TorusGeometry(radius, tube, radialSegments, tubularSegments, arc)：位于 XY 平面，轴为 Z
    static MeshData Torus(float R, float tube, int radial, int tubular, float arc)
    {
        var md = new MeshData();
        for (int j = 0; j <= radial; j++) for (int i = 0; i <= tubular; i++)
        {
            float u = i / (float)tubular * arc, vv = j / (float)radial * Mathf.PI * 2;
            var p = V((R + tube * Mathf.Cos(vv)) * Mathf.Cos(u), (R + tube * Mathf.Cos(vv)) * Mathf.Sin(u), tube * Mathf.Sin(vv));
            md.v.Add(p); md.n.Add((p - V(R * Mathf.Cos(u), R * Mathf.Sin(u), 0)).normalized); md.uv.Add(new Vector2(i / (float)tubular, j / (float)radial));
        }
        for (int j = 1; j <= radial; j++) for (int i = 1; i <= tubular; i++)
        {
            int a = (tubular + 1) * j + i - 1, b = (tubular + 1) * (j - 1) + i - 1, c = (tubular + 1) * (j - 1) + i, d = (tubular + 1) * j + i;
            md.Tri(a, b, d); md.Tri(b, c, d);
        }
        return md;
    }
    // 同 OctahedronGeometry(r, 0)：八个平面三角形（菱形镜钉）
    static MeshData Octahedron(float r)
    {
        var md = new MeshData(); Vector3[] ax = { V(r, 0, 0), V(-r, 0, 0), V(0, r, 0), V(0, -r, 0), V(0, 0, r), V(0, 0, -r) };
        foreach (int x in new[] { 0, 1 }) foreach (int y in new[] { 2, 3 }) foreach (int z in new[] { 4, 5 }) md.FlatTri(ax[x], ax[y], ax[z], Vector3.zero);
        return md;
    }

    // ================================================================
    // 小工具
    // ================================================================
    static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
    static Vector3 M(Vector3 p) => new Vector3(p.x, p.y, -p.z);   // 网页坐标 ↔ Unity 坐标（z 取反，自逆）
    static Vector3 L(Vector3 a, Vector3 b, float k) => a + (b - a) * k;
    static float Dot2(Vector2 a, Vector2 b) => a.x * b.x + a.y * b.y;
    static float Seg(float t, float a, float b) => Mathf.Clamp01((t - a) / (b - a));
    static float EaseOut(float t) => 1 - Mathf.Pow(1 - t, 3);
    static float EaseIn(float t) => t * t * t;
    static float EaseInOut(float t) => t < .5f ? 4 * t * t * t : 1 - Mathf.Pow(-2 * t + 2, 3) / 2;
    static float BackOut(float t, float s = 1.8f) { t -= 1; return t * t * ((s + 1) * t + s) + 1; }
    float Rnd01() => (float)rng.NextDouble();
    float Rnd(float a, float b) => a + (float)rng.NextDouble() * (b - a);
    int N(int n) => Mathf.RoundToInt(n * particleDensity);
    // 按每秒速率发射（随 dt 缩放，慢放下密度一致）—— 同网页版 rateN
    int RateN(float perSec, float dt) { float x = perSec * dt * particleDensity; int n = Mathf.FloorToInt(x); return n + (Rnd01() < x - n ? 1 : 0); }
    // 网页版按"每帧概率"生成粒子（60 fps 基准）；这里换算成与帧率无关的概率
    bool Chance(float perFrame60, float dt) => Rnd01() < perFrame60 * dt * 60 * particleDensity;

    // ================================================================
    // 粒子池：一个动态网格（CPU 上按速度拉伸的四边形）= 一次 draw call，普通混合；模拟在网页坐标里做（同网页 Parts）
    // ================================================================
    struct Part { public Vector3 p, v; public Color c0, c1; public float age, life, size, grow, stretch, grav, drag, a, fadeIn, fadePow; public bool floor; }
    class PartPool
    {
        readonly Part[] ps; int n, prevN; readonly int cap;
        readonly Vector3[] verts; readonly Color32[] cols; readonly Mesh mesh; readonly GameObject go;
        public PartPool(MirrorDeflect owner, int cap, Material mat, string name, Transform parent)
        {
            this.cap = cap; ps = new Part[cap]; verts = new Vector3[cap * 4]; cols = new Color32[cap * 4];
            var uv = new Vector2[cap * 4]; var tri = new int[cap * 6];
            for (int i = 0; i < cap; i++)
            {
                uv[i * 4] = new Vector2(0, 0); uv[i * 4 + 1] = new Vector2(1, 0); uv[i * 4 + 2] = new Vector2(0, 1); uv[i * 4 + 3] = new Vector2(1, 1);
                int b = i * 4, k = i * 6; tri[k] = b; tri[k + 1] = b + 2; tri[k + 2] = b + 1; tri[k + 3] = b + 1; tri[k + 4] = b + 2; tri[k + 5] = b + 3;
            }
            mesh = new Mesh { name = name }; mesh.MarkDynamic();
            mesh.vertices = verts; mesh.uv = uv; mesh.colors32 = cols; mesh.triangles = tri;
            mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 200);
            go = owner.AddMesh(name, parent, mesh, mat, false);
        }
        public int Count => n;
        public void Clear() { n = 0; }
        public void Emit(Part q) { if (n >= cap) { System.Array.Copy(ps, 1, ps, 0, n - 1); n--; } ps[n++] = q; }   // 满了丢掉最老的（同网页 list.shift）
        public void Step(float dt)
        {
            int w = 0;
            for (int i = 0; i < n; i++) { ps[i].age += dt; if (ps[i].age < ps[i].life) ps[w++] = ps[i]; }
            n = w;
            for (int i = 0; i < n; i++)
            {
                ref var q = ref ps[i];
                q.v.y -= q.grav * dt; q.v *= Mathf.Exp(-q.drag * dt); q.p += q.v * dt;
                if (q.floor && q.p.y < .01f) { q.p.y = .01f; q.v.y = Mathf.Abs(q.v.y) * .3f; q.v.x *= .6f; q.v.z *= .6f; }
            }
        }
        // 四边形：中心 = 头尾中点，沿屏幕上的运动方向长 (投影长度 + size)，横向宽 size（同网页 PART_VS）
        public void Draw(Vector3 cam, Vector3 right, Vector3 up)
        {
            for (int i = 0; i < n; i++)
            {
                var q = ps[i]; float k = q.age / q.life, kc = Mathf.Min(1, k * 1.6f);
                var c = Color.Lerp(q.c0, q.c1, kc);
                float al = q.a * (q.fadeIn > 0 ? Mathf.Clamp01(q.age / q.fadeIn) : 1) * (1 - Mathf.Pow(k, q.fadePow));
                float size = q.size * (1 + q.grow * k);
                Vector3 tail = q.p - q.v * q.stretch, mid = (q.p + tail) * .5f, dv = q.p - tail, view = (mid - cam).normalized;
                var dp = dv - view * Vector3.Dot(dv, view); float len = dp.magnitude;
                Vector3 ax = len > 1e-5f ? dp / len : right, pp = Vector3.Cross(view, ax);
                pp = pp.sqrMagnitude > 1e-8f ? pp.normalized : up;
                Vector3 hx = ax * ((len + size) * .5f), hy = pp * (size * .5f);
                int b = i * 4;
                verts[b] = M(mid - hx - hy); verts[b + 1] = M(mid + hx - hy); verts[b + 2] = M(mid - hx + hy); verts[b + 3] = M(mid + hx + hy);
                var cc = C32(c, al);
                cols[b] = cc; cols[b + 1] = cc; cols[b + 2] = cc; cols[b + 3] = cc;
            }
            for (int i = n; i < prevN; i++)
            {
                int b = i * 4; verts[b] = verts[b + 1] = verts[b + 2] = verts[b + 3] = Vector3.zero;
                var z = new Color32(0, 0, 0, 0); cols[b] = cols[b + 1] = cols[b + 2] = cols[b + 3] = z;
            }
            if (n == 0 && prevN == 0) return;
            prevN = n;
            mesh.vertices = verts; mesh.colors32 = cols;
            mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 200);
        }
        public void Dispose() { if (go) Object.Destroy(go); if (mesh) Object.Destroy(mesh); }
    }
    static Color32 C32(Color c, float a) => new Color32((byte)Mathf.RoundToInt(Mathf.Clamp01(c.r) * 255), (byte)Mathf.RoundToInt(Mathf.Clamp01(c.g) * 255), (byte)Mathf.RoundToInt(Mathf.Clamp01(c.b) * 255), (byte)Mathf.RoundToInt(Mathf.Clamp01(a) * 255));

    // 相机朝向的条带（弹道拖尾 / 折角）：每点宽度 / 颜色（sRGB）/ 透明度（同网页 Strip）
    struct StripPt { public Vector3 p; public float w, a; public Color c; }
    class Strip
    {
        readonly int max; readonly Mesh mesh; readonly MeshRenderer mr; readonly Vector3[] v; readonly Color32[] c;
        public Strip(MirrorDeflect owner, string name, Transform parent, Material mat, int max)
        {
            this.max = max; v = new Vector3[max * 2]; c = new Color32[max * 2];
            var idx = new int[(max - 1) * 6];
            for (int i = 0; i < max - 1; i++) { int k = i * 2, o = i * 6; idx[o] = k; idx[o + 1] = k + 1; idx[o + 2] = k + 2; idx[o + 3] = k + 1; idx[o + 4] = k + 3; idx[o + 5] = k + 2; }
            mesh = owner.Own(new Mesh { name = name }); mesh.MarkDynamic();
            mesh.vertices = v; mesh.colors32 = c; mesh.triangles = idx; mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 200);
            mr = owner.AddMesh(name, parent, mesh, mat, false).GetComponent<MeshRenderer>(); mr.enabled = false;
        }
        public void Hide() { if (mr) mr.enabled = false; }
        public void Draw(List<StripPt> pts, Vector3 cam)
        {
            int n = Mathf.Min(pts.Count, max);
            if (n < 2) { mr.enabled = false; return; }
            for (int i = 0; i < n; i++)
            {
                var p = pts[i].p; var pa = pts[Mathf.Max(0, i - 1)].p; var pb = pts[Mathf.Min(n - 1, i + 1)].p;
                var tan = pb - pa; if (tan.sqrMagnitude < 1e-10f) tan = Vector3.right; tan = tan.normalized;
                var side = Vector3.Cross(tan, cam - p).normalized * (pts[i].w * .5f);
                v[i * 2] = M(p + side); v[i * 2 + 1] = M(p - side);
                var cc = C32(pts[i].c, pts[i].a); c[i * 2] = cc; c[i * 2 + 1] = cc;
            }
            for (int i = n; i < max; i++) { v[i * 2] = v[i * 2 + 1] = v[n * 2 - 1]; c[i * 2] = c[i * 2 + 1] = new Color32(0, 0, 0, 0); }   // 未用部分退化
            mesh.vertices = v; mesh.colors32 = c; mr.enabled = true;
        }
    }
}
