---
name: yuanqi-vfx-preview
description: 在《元气》3D 项目新增或修订战斗特效时，将其接入特效演示界面的单招或联动配方，自动准备元气与目标，并验证准备、出招、重播及实际 Player 画面。用于特效预览目录接入和维护。
---

# 元气特效预览接入

让本次特效从启动页“特效预览”或 `PreviewEffects.cmd` 一键观看，使用游戏里的实际演出。仅编写或修订本 skill 时，检查结构、路径与静态情景即可，不因此修改运行时代码或启动 Unity。

## 当前入口

以下链接相对本 skill 定位到 `YuanQi_3D/` 仓库。开始时按 [AGENTS.md](../../../AGENTS.md) 读取交接、最新工作记录及 [RUNBOOK.md](../../../RUNBOOK.md)，遵守 workbook 登记、Unity 队列和提交约定。命令、Python/Editor 路径、固定 Player 及证据以当前 RUNBOOK 为准，不沿用历史构建目录或假定忽略目录中的助手仍存在。

| 职责 | 源码或文档 |
| --- | --- |
| 配方与合法备气 | [VfxPreviewCatalog.cs](../../../Unity/Assets/Game/Preview/VfxPreviewCatalog.cs) |
| 舞台、准备/确认、速度、镜头和退出 | [VfxPreviewController.cs](../../../Unity/Assets/Game/Preview/VfxPreviewController.cs) |
| 两组目录和播放控件 | [VfxPreviewUi.cs](../../../Unity/Assets/Game/Preview/VfxPreviewUi.cs) |
| 每席位演出注册和契约 | [SkillPresentationRegistry.cs](../../../Unity/Assets/Game/Battle/Skills/SkillPresentationRegistry.cs)、[SkillPresentation.cs](../../../Unity/Assets/Game/Battle/Skills/SkillPresentation.cs) |
| 战斗规则与场景配置 | [SliceBattle.cs](../../../Unity/Assets/Game/Battle/SliceBattle.cs)、[BattlePrototypeController.cs](../../../Unity/Assets/Game/Flow/BattlePrototypeController.cs) |
| 配方/控制器回归与 Player 验收 | [VfxPreviewTests.cs](../../../Unity/Assets/Tests/PlayMode/VfxPreviewTests.cs)、[VfxPreviewAcceptance.cs](../../../Unity/Assets/Game/Diagnostics/VfxPreviewAcceptance.cs)、[SliceAcceptanceCapture.cs](../../../Unity/Assets/Game/Diagnostics/SliceAcceptanceCapture.cs) |
| 依赖边界与操作说明 | [Design/VFX_PREVIEW.md](../../../Design/VFX_PREVIEW.md)、[Tools/Validation/README.md](../../../Tools/Validation/README.md) |

先读本次涉及的配方、演出处理器与验收分支。其余源码按需要读取；不为新增目录条目重写整个控制器。

## 先确定接入边界

- 已有特效：复用其 `SkillPresentation` 和已注册的 `SkillId`，通常只维护配方与相关验收。需要新演出处理器时，接到唯一注册器的每角色实例；单枪仍走现有枪演出路径。不要在 UI、预览控制器和正式战斗各写一套特效分派。
- 预览层拥有独立 `SliceBattle`、UI、场景加载及观看时钟，通过 `InitializePresentation` 复用正式演出配置。领域规则不依赖 Preview/VFX；纯特效不读预览 UI、输入或 `GameSession`，不写元气、血量或结算。
- 实现前明确本次的状态归属、只读结果/目标/时钟契约、资源所有者和取消路径。实际命中、格挡、反杀、穿透等分支由已有规则结果驱动，接触时点由演出适配，不在预览里伪造结果。
- 当前配方支持两席位普通 `Confirm`。多人、分配多目标、神秘/新月后续选择、特殊前置状态或非战斗特效可能需要额外适配；先检查当前契约，只在授权范围内扩展，不能靠跳过校验把它们塞进普通配方。完整实现计划不是普通目录接入的前置条件。

## 维护配方

在 `VfxPreviewCatalog.All` 新增或更新 `VfxPreviewRecipe`。用已有真实案例理解参数，以下条目已存在，不能再次插入同名 ID：

```csharp
new VfxPreviewRecipe("lightning", "闪电", "握持举过头顶 · 前挥投掷",
    false, "Lightning", 2),
new VfxPreviewRecipe("lightning-duang", "闪电 / Duang 格挡", "头顶握持与投掷 · 盾面电流",
    true, "Lightning", 2, "Duang", 0),
```

- `Id` 为唯一且稳定的案例标识；`Title` 是中文按钮名，`Description` 简短说明可见阶段。测试按 ID 查找条目，不能依赖插入位置。使用按钮文字定位的 UI 验收需同步更新名称，避免重名导致选择歧义。
- `Interaction=false` 显示在“招式特效”，`true` 显示在“交互组合”，UI 会自动生成按钮。为本次新特效提供可独立观看的案例；只修订已有特效时更新原案例，按实际变化补充有意义的联动，不机械地穷举所有技能组合。
- `Skill` 是 `SkillId` 的真实枚举名称，不是按钮中文名。席位 1 施放该技能，席位 2 施放 `OpponentSkill`；对手默认 `Energy`，默认 `OpponentTarget=0`。攻击对手通常填 `Target=2`，对手攻击施法者通常填 `OpponentTarget=1`；`0` 表示无选择目标，是否允许仍由 `CanConfirm` 判定，不能按外观猜测。
- `PrepareBattle()` 当前最多通过双方 `Energy`/`Advance` 准备 16 回合，逐轮检查双方 `CanConfirm`。复用它准备元气及解锁回合，不直接赋值领域状态。配方仍不合法时先查名称、目标、可用回合和前置条件；确需新准备步骤时显式扩展局部契约并验证，不无界蓄气或削弱规则。
- 控制器目前先给席位 1 播放约 1.5 秒选中准备，再确认席位 2、席位 1，交给 `BattlePresentationPlayer` 播放。交互配方并不自动展示对手的选中阶段；需检查防守特效的准备阶段时，把它作为席位 1 的单招案例观看。

## 演出与界面适配

已有处理器能播放时沿用它。确需新增或修订时，保证 `Preview`、`Play`、`CancelPreview`、`Cancel` 的语义一致；保持用户指定的选中/确认两阶段及实例复用要求。生成的材质、网格、贴图、声音、订阅和协程归明确所有者，切换、重播、取消及离场后无残留、无迟发命中或声音。

预览的暂停与 0.25/0.5/1 倍速度由现有控制器管理，特效接收适配器提供的时钟；不要自行改全局 `Time.timeScale`、`AudioListener.pause`，也不要强行使用非缩放时间使暂停失效。共享海滩演出需要非缩放时间时，沿用角色注入的 `UseUnscaledTime`，验证相应路径。停止旧播放后不得向新配方发送旧回调。

普通目录接入不增加硬编码按钮或全局特效管理器。新增行仍要查看两组目录实际布局；目前行高随组内数量缩小，条目增多可能挤压可读性。只有确需调整布局时修改 UI，并按 AGENTS 的 UI 技能规则执行；沿用浅色目录、中文字体、清晰选中状态和既有鼠标操作，不引入大面积黑色底板。检查准备、播放、完成、暂停及适用的失败/禁用状态，错误不可被说明文字遮住。

导入新资源时沿用本特效的来源记录与 URP 构建引用方式，保留相应 `.meta`；不要仅凭 Editor 可见就假定 Shader 或动态加载资源已进入 Player。

## 验证并更新观看入口

1. **逻辑与生命周期。** 按当前 RUNBOOK 的 FIFO 命令运行 `VfxPreviewTests` 和本次受影响的演出测试；目录唯一 ID、双方合法确认已有遍历检查可复用。联动新增有意义的结果断言，例如真实格挡/反杀，不能只断言条目存在。按变更验证快速切换、重播、循环、暂停/速度、退出清理和 `GameSession` 保留；资源改动补相关资产检查。规则和元气消耗另走原逻辑测试，不让自动备气替代规则验收。
2. **新构建。** 按 RUNBOOK 经 Unity 队列运行标准 `Tools/Validation/validate.py build`，检查日志及 `Builds/build-receipt.json`。共享输出可能被覆盖时，把完整运行目录连同回执保存到本任务新的 `Generated/Acceptance/<任务>/Player/`；仅复制 EXE 不构成可运行固定副本。
3. **实际点选新案例。** 从本次固定 Player 的首页进入“特效预览”，选择新增/修订的单招及必要联动，查看准备、出招、实际接触/结果、消散和重播。现有通用驱动不一定访问新增条目；需要自动覆盖时，扩展 `VfxPreviewAcceptance` 或已有专项预览分支，使用真实按钮点选并等待实际阶段，不能让旧案例 PASS 代替新案例验收。
4. **预览自动化。** 正常直接观看用 `-vfxPreview`；首页 UI 验收用下列参数，不同时传 `-vfxPreview`，以保留首页点击路径：

   ```text
   -acceptanceCapture -vfxPreviewReview -acceptanceOutput <全新绝对输出目录> -screen-width 1600 -screen-height 900 -screen-fullscreen 0
   ```

   当前通用成功标记为 `VFX_PREVIEW_PASS`；使用已接入的专项分支时按其真实标记核对。检查本轮退出码、`result.txt` 和 Player 日志，再实际查看所有截图。图数以当前驱动为准，不复用旧结果目录；技术 PASS 不等于视觉验收。
5. **画面与声音。** 用全景和相关近景查看手部/目标、尺度、遮挡、时序与残留；在 1600×900 和 1280×720 查看目录文字、选中、说明及控件是否可读。音效变更实际试听；回环 PCM/事件只能说明输出与时序，不代替音色评价。虚拟输入不等于真人手感评审。
6. **启动文件。** 本次固定副本完成实际验收后，再把 `PreviewEffects.cmd` 的优先路径指向该完整 Player，保留可用回退和旧证据，并确认命令仍传 `-vfxPreview`。检查该路径确实含有新案例，避免验收新程序却向用户交付旧程序。只更新本任务已验证的入口，不覆盖他人进行中的发布改动。

构建中或构建后源码变化，按 AGENTS 继续验收已有固定产物，记录前后摘要和实际范围；构建中变化时精确源码对应关系未确认，不能用旧副本证明后续源码通过。真实编译失败、缺产物、崩溃和断言失败仍为失败。

## 交付

回看最终 diff、调用方及取消/销毁路径，单独报告本次解耦检查的范围、结论和证据。更新 RUNBOOK 中的案例、源入口、复验方式与固定产物路径；交接和新建 WorkLog 按 AGENTS 执行，保存必要证据后清理自己的 workbook 登记及缓存，仅提交本任务文件，不推送。

向用户说明可点选的案例名称、观看入口、本次实际运行的检查及视觉/声音结论；未实际预览时明确标为待验证，不把构建成功或静态检查写成画面通过。
