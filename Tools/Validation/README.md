# 验证与构建

## 嵚反射光幕验收

默认用户入口为启动页“特效预览”或 `PreviewEffects.cmd`，目录中的“嵚”“单枪 / 嵚反杀”“黑暗 / 嵚反杀”自动准备并播放。实际战斗菜单“特殊” → 嵚，选择出现上下两条金线，确认后同一墙面合拢。FIFO定向验证运行 `Generated/Validation/qing-vfx-20261007/helpers/check_qing.py`，覆盖Qing资产、已移植规则、Qing/Duang/黑暗/陷阱/场景流程；预览定向 `PlayMode VfxPreviewTests`。#374为58/58+62/62，#377为4/4；随后#379标准构建。

默认Player参数 `-acceptanceCapture -vfxPreviewReview -qingPreviewReview -acceptanceOutput <全新绝对目录>` 调用QingPreviewAcceptance，虚拟鼠标点击实际首页入口、目录、近景/侧面、0.25/0.5倍、暂停/继续、返回；捕获两线、确认生长、完整墙、暂停、两个反杀及回首页，共8图。检查退出0/QING_PREVIEW_PASS、Player日志并查看全部PNG。固定完整Player/preview-take-01在 `Generated/Acceptance/qing-vfx-20261007/`，目录扩展后无控制区遮挡。

显式Player参数 `-acceptanceCapture -qingReview -acceptanceOutput <全新绝对目录>` 调用独立QingAcceptance，捕获两线正侧、确认生长/合缝、完整流光墙/身体间隙、收回/清空、枪弹涟漪/金色返程、黑球压扁/紫烟/返程与三席位共享墙，共15图。检查退出0、QING_PASS及Player日志，并实际查看全部PNG；仅前半阶段放慢采样，最后多人正常速度。输出回环录制及源码/资源入口见RUNBOOK；诊断不代替真人输入节奏或用户音色评价。

## 一键特效预览验收

后续特效联动与视觉验收默认使用此入口；新增或修订特效时补充对应预览案例。配方自动准备元气、角色和双方招式，不经过手动蓄气流程。

正常用户入口为启动页“特效预览”或仓库 `PreviewEffects.cmd`。直接运行正式Player可传 `-vfxPreview`；完整UI验收使用 `-acceptanceCapture -vfxPreviewReview -acceptanceOutput <全新绝对目录>`，不要同时传直接入口参数。驱动用Input System虚拟鼠标点击实际按钮，核对单枪/Duang实际接触、单枪和黑暗/陷阱返程/倒地、两个目录、镜头/速度、暂停、循环、重播、返回及会话/时钟保留。要求退出0和 `VFX_PREVIEW_PASS`，再查看11张PNG及日志；虚拟鼠标不能代替真人操作节奏评审。

定向测试 `VfxPreviewTests;DuangTests;TrapSkillVfxTests;DarkSkillVfxTests;SliceFlowTests`，由RUNBOOK中的FIFO wrapper调用 `Generated/Validation/vfx-preview-20261007/helpers/check_preview.py`。之后标准构建并在可见窗口运行，持久证据归 `Generated/Acceptance/vfx-preview-20261007/`。预览场景使用独立SliceBattle，合法蓄气/确认，不重置GameSession或改技能数值。实现边界见 `Design/VFX_PREVIEW.md`。

本工具固定使用仓库内 `Unity/` 工程，不受当前工作目录影响。根目录不是 Unity 项目入口。Python 仅使用标准库；Unity 版本从 `Unity/ProjectSettings/ProjectVersion.txt` 读取。

当前 Codex 隔离终端的 Python/FFmpeg 路径见项目 `RUNBOOK.md`，可直接复制其中的验证命令；下列命令适用于 Python 与 FFmpeg 已正常配置在环境中的终端。

```powershell
rtk proxy python Tools/Validation/validate.py test
rtk proxy python Tools/Validation/validate.py configure
rtk proxy python Tools/Validation/validate.py build
rtk proxy python Tools/Validation/validate.py all
```

- `test`：RuleResolver（仍被音频管线使用）、验证工具、历史音频生成工具及 Unity EditMode/PlayMode；普通任务无需单独输出解析结果。
- `configure`：验证资源，保留已有场景内容，配置战斗角色、音效和 URP 特效引用。
- `build`：生成 `Builds/SingleGunSlice.exe` 和 `Builds/build-receipt.json`。
- `all`：依次 configure、test、build。
- Editor 运行时需先关闭该工程，避免批处理争用。可传 `--editor` 指定同版本 Editor 路径；`--timeout` 是每个进程的秒数，默认 600。

每次日志与 XML 写入独立的 `Generated/Validation/<UTC时间>/`。退出码非零、缺少结果、无测试、失败/跳过/未确定用例均视为验证失败。独立输出目录防止误读旧 XML。无图形测试不替代实际画面检查。

构建回执包括 Git 提交、工作区是否有未提交内容、Assets/Packages/ProjectSettings 的构建前后 SHA256 汇总、Player EXE 摘要、Unity 版本和完成时间。真实构建失败或缺少 Player 不留下成功回执；源码在构建期间变化默认不阻断，构建成功仍生成回执，记录 `source_changed_during_build=true` 和 `source_provenance=Unconfirmed`。兼容字段 `source_sha256` 表示构建后的源码摘要，此时不能当作产物的精确源码版本；`player_sha256` 标识 EXE，不涵盖整个运行目录。文件内容摘要包含未跟踪资产，不能仅靠 Git HEAD 或 EXE 时间戳判断构建来源。

构建完成后源码继续变化，也不因摘要不同退出或强制重建。使用已有产物完成验证，保留原回执，在最终报告简述“测试对应该产物，后续源码未验证”；若变化发生在构建期间，说明精确源码版本未确认。共享 Builds 可能被覆盖时复制完整 Player 目录和回执到任务独立位置。Unity 排队、真实构建错误及测试失败处理保持生效；用户明确要求验证最新源码时再安排构建。

## AI 运行验收

闪电/Duang两阶段：显式 `-acceptanceCapture -lightningDuangReview -acceptanceOutput <全新绝对目录>` 调用LightningDuangAcceptance。实际菜单采集握持/举过头顶正侧与近景、确认前挥/独立飞行/电流格挡、Duang单格预览及继续全展开；检查退出0/LIGHTNING_DUANG_PASS并实际查看所有PNG。测试/构建按FIFO，助手和证据保存在 `Generated/Validation/lightning-duang-preview-20261007/`；独立Player与图保存在同名Acceptance。

Duang 复验：`-acceptanceCapture -duangReview -acceptanceOutput <全新绝对目录>`。原菜单基础 → Duang 经实际确认生成方形护盾；捕获五圈展开、细网格/角框、侧面身体间隙、反向收起、真实枪弹接触/涟漪/火花/拍扁落弹、闪电电流与三席位唯一面板。检查退出0/DUANG_PASS、全部 PNG、contact.txt/audio-events.csv。该诊断部分阶段放慢取样，最后三席位枪击使用正常速度；不替代真人键鼠/听感验收。源码与定向 FIFO 测试见 RUNBOOK 的 Duang 小节。

龙盾复验（头部前上方，面板中心高于HeadAimPoint 0.35m）：`-acceptanceCapture -dragonShieldReview -acceptanceOutput <新绝对目录>`。基础 → 龙盾，第一局可用；独立运行盾、盾挡基础爪及正常速度合成音频。检查12图中的前方间隙、展开/扫描/消散、爪尖实际接触/涟漪/火花、回弹/散尘/清空，退出0/DRAGON_SHIELD_PASS。Tests `DragonShieldAssetTests`/`DragonShieldTests` 及原龙爪/规则/场景回归经FIFO；输出回环和固定 PlayerFinal 入口见 RUNBOOK 的龙盾小节。技术结果不代替用户听感或真人键鼠验收。


龙爪复验：`-acceptanceCapture -dragonClawReview -acceptanceOutput <全新绝对目录>`。从物理 → 龙势实际选择基础龙爪，确认后截图开放手掌、目标旁凝现、同步蓄势/猛挥、四爪拖尾/地面撕裂/烟尘、侧背面、倒地和消散；重新开局检查格挡、镜像返回和对空仅手势。`result.txt` 应为 `DRAGON_CLAW_PASS`、退出 0；须查看全部 PNG，技术结果不代替画面审查。PlayMode `DragonClawSkillVfxTests` 覆盖同钟、骨骼手指、目标第三席位、结果分支、世界锚点、随机数隔离和取消回收；EditMode `DragonClawVfxAssetTests` 检查三个构建材质。测试及构建经 FIFO，证据在 `Generated/Validation/dragon-claw-sync-20261007/` 与 `Generated/Acceptance/dragon-claw-sync-20261007/`。

光明复验：`-acceptanceCapture -lightReview -acceptanceOutput <全新绝对目录>`。`Diagnostics/LightNovaAcceptance.cs` 通过原菜单/结算入口确认光明对黑暗，捕获手势、脚下法阵和光柱、360° 双层光墙、黑暗球挣扎裂光/净化碎片烟雾/光点升空及倒地、远处光墙和消散；另验证无黑暗时无净化及取消。`result.txt` 应为 `LIGHT_VFX_PASS`，退出 0，仍须检查所有图片和 Player 日志。部分采样使用 0.3 倍时间便于看清过程，不称为正常速度真人输入验收。PlayMode `LightSkillVfxTests` 覆盖波前同步、结算筛选、多人唯一实例、世界固定、独立随机数、实际碎裂信号、未到达实例的退出保护和资源回收；EditMode `HolyVfxAssetTests` 核对六个构建材质模板。

`-darkReview` 由独立 `Diagnostics/DarkBeamAcceptance.cs` 展示新 DarkBeam 的两段：准备的小黑点、吸入黑雾、长成黑球与保持；使用时延续原实例、射线伸展、命中及地面侵蚀，随后检查陷阱反弹、同级格挡、对空黑球和取消。参数 `-acceptanceCapture -darkReview -acceptanceOutput <全新绝对目录>`；退出 0、`DARK_VFX_PASS` 为技术边界结果，另须查看实际 PNG。诊断短暂放慢时间捕捉 0.14 秒的伸展，正常玩法时序不变。定向测试为 `DarkSkillVfxTests;TrapSkillVfxTests`，仍经 FIFO 队列。

冰冻大冰块复验沿用 `-iceReview`：新增 `ice-block-front.png`、`ice-block-side.png`、`ice-block-back.png`，在第六局、冰刺消散后检查全身半透明切角包裹；冰块跟随规则 Frozen，解冻移除，不增加碰撞。PlayMode `IceSkillVfxTests` 包含实际角色蒙皮包围、双角色资源隔离和取消释放回归。证据位于 `Generated/Acceptance/frozen-ice-block-20261007/`，构建及测试仍先经 FIFO 队列。

`-fireReview` 在第六局从实际菜单选择烈焰，捕获手中火球、蓄力前挥、手部出手、目标飞行、爆炎、烟尘/熔岩、镜像反弹、格挡无爆散及对空。使用 `-acceptanceCapture -fireReview -acceptanceOutput <全新绝对目录>`，由独立 `Diagnostics/FireVfxAcceptance.cs` 执行。检查 `result.txt` 为 `FIRE_VFX_PASS`、Player 退出 0，并核对 `flight.txt` 的发射点及手部距离和全部 PNG。此驱动直接通过现有菜单/控制器操作；不代表真人键鼠输入验收。生成证据归 `Generated/Acceptance/fire-strike-20261007/`；定向测试及标准构建仍先经 Unity FIFO 队列。

持枪阶段使用运行时双臂求解：双手抬起前伸，左手贴合实际握把并跟随后坐；拔枪、上膛和收枪使用各自专项动作。`selection-twohand-contact.png` 检查稳定持枪接触；`selection-ready-close.png` 在上膛完成并等待姿态过渡后采样。

瞄准时双手抬至肩线以上，备枪镜头缩近并抬高观察点；锁定后相机位于目标方向后方 1.65 米、右侧 0.85 米、高 2.05 米。枪管求解使用 `BarrelMouth → MuzzleAnchor` 的实际轴线，测试独立使用前后准星校验；`GripAnchor → MuzzleAnchor` 是握把到枪口的斜线，不能当作枪管方向。

`-hologramReview` 会等待备枪完成后记录 `target-free-aim.png`、`target-locked.png`，另冻结实际姿态并移动检查相机生成 `free-aim-side.png`、`locked-aim-side.png` 及关节投影坐标。侧面图不能替代原游戏机位的可见性检查；需同时确认双臂没有被躯干或底部 HUD 遮住。可见 Player 与 Unity 批处理测试应顺序运行，避免焦点争用使键盘验收失效。

`-aimPoseReview` 直接载入战斗并选择单枪，输出自由/锁定游戏画面、侧面、握把近景和关节坐标，并在四人局选择侧方目标复查腰部转向和握持。关节文本同时记录手指相对 `GripAnchor` 的坐标。它通过控制器直接调用摆出姿态，结果标记 `CAPTURE_COMPLETE`，不等于虚拟键鼠或真人操作验收。参考来源与改编边界见 `Reference/AIM_POSE.md`。

`-gunSelectionReview` 从真实菜单选中单枪，连续采样拔枪、上膛和声音播放时间到 `selection-live-*.png` / `selection-timing.csv`；随后检查持续持枪、1.5 倍瞄准视野、返回上级收枪、恢复视野，以及快速取消后不迟发声音。倍率使用透视投影正切公式，60° 基础 FOV 放大后约 42.10°，不改变滚轮跟随距离。

`-drawReview` 增加拔枪六个冻结相位、实际播放连续截图和枪口/命中特效近景。冻结图与连续播放分开命名；连续截图受截屏耗时影响，不是固定帧率录像。特效近景将实际粒子模拟到指定时间后暂停，实战仍由后续战斗流程验证。世界与战斗默认采用右肩越肩构图：距离 3 米、目标高度 1.5 米、向镜头右侧偏移 0.65 米、初始俯角 10°；返回世界保留玩家缩放距离。

`-energyReview` 在第一局实际确认元气时临时使用近景、隐藏 UI，保存 `energy-early.png`、`energy-pulse.png`、`energy-release.png`，随后恢复镜头并继续完整战斗验收。

使用有图形的 Windows Player，传入 `-acceptanceCapture -acceptanceOutput <绝对输出目录>`，可额外传 `-screen-width 1600 -screen-height 900 -screen-fullscreen 0`。独立诊断组件驱动启动页、物理事件触发、元气、单枪、完整受击/倒地和返回世界，保存 PNG、`result.txt` 与 `YHRS_ACCEPTANCE_PASS` 日志。45 秒未完成会退出失败；AI 必须查看截图和 Player 日志再判断画面是否通过。

窗口必须可见且能正常渲染；隐藏窗口可能导致 `CaptureScreenshotAsTexture` 返回空纹理。每次使用新的输出目录并同时检查进程退出码，不能把以前留下的 `result.txt` 当作本轮成功。此驱动针对从 Bootstrap 启动的主 Player，预览构建不在此验收路径内。

额外传入 `-weaponReview` 会在战斗初始画面后，临时隐藏 UI，近拍右鞋快拔套、主角 Idle、Walk、Run、Charge、GunDraw、Fire、Hit 各两个姿态，以及双刀交叉拔出三个相位，输出 `weapon-*.png`，随后恢复镜头并继续完整战斗验收。Walk/Run 在战斗场景手动采样，用于检查武器随动；实际世界跑动另由输入流程验证。右鞋套按 `Shin.R` 与 `Foot.R` 定位；导入后骨骼左右不能用角色局部 X 的正负代替。

额外传入 `-zoomReview` 会在世界场景通过 Input System 虚拟滚轮先向前、再向后滚动，检查镜头距离并输出 `world-zoom-near.png`、`world-zoom-far.png`，随后继续原有世界移动与战斗验收。

额外传入 `-walkReview` 会在战斗场景分别记录实际 Animator 满速走路/跑步的 48 张 `walk-live-*.png` / `run-live-*.png`，并写入相应 `*-timing.csv`（时间与 normalizedTime）。使用全身固定镜头及临时补光，显示手枪与双脚，当前游戏披风已移除；这是原地连续播放，世界位移、按住 Shift 跑与松键回走由前面的虚拟键盘流程检查。可据时间戳组合预览，不得将其描述为真人操作录像。

随后捕获 `run-side-000/125/250/500/625/750.png`：固定侧面正交镜头，采样对应的 Run normalizedTime，便于检查接地、支撑和蹬地；`run-back.png` 检查背部服装。它们是冻结相位检查图，与前面的连续播放和世界 Shift 输入验收分别记录。

另捕获 `idle-front-000/250/500/750.png` 和 `run-front-000/250/500/750.png` 正面正交相位图，用于检查上臂下垂和前臂是否侧向外张。

额外传入 `-hologramReview` 会通过虚拟键鼠验证第一局仅出现可用大类、获得元气后物理与单枪出现、数字键、Q 逐级返回、Tab 收展、鼠标转头点击卡片与对手、F6 人数预览；保存分类、集合、详情和 3–6 人截图，再完成原有战斗返回。此模式把验收时限延长至 135 秒。虚拟输入验收与真人手感评审分别记录。

额外传入 `-cardCatalogReview` 会直接进入战斗场景，先截图第一局可用分类，再用测试回合与元气展示物理集合、枪械、龙势、元素集合、初级/高级元素、特殊及血剑详情，并写入 `CARD_CATALOG_PASS`。它检查卡牌画面与菜单路径，无需经过世界场景的虚拟移动。

额外传入 `-lightningReview` 会直接进入战斗场景，积攒两点元气后捕获闪电双手汇聚、选中雷枪、投掷蓄势及直线飞行；重新进入场景后确认对空不生成飞行雷枪，写入 `LIGHTNING_VFX_PASS`。输出 `lightning-*.png` 与 `result.txt`；须与 `-acceptanceCapture -acceptanceOutput <目录>` 一同使用。

额外传入 `-thunderboltReview` 会在第五局选中霹雳，捕获抬起的双手雷光、胸前合十、目标预警圈、头顶落雷、地面电弧/碎屑、焦痕和消散；重新进入场景检查实际格挡、对空仅动作及取消清理，写入 `THUNDERBOLT_VFX_PASS`。输出 `thunderbolt-*.png` 与 `result.txt`；诊断中放慢时间捕捉短闪光，正式游戏不受影响。当前特效源为用户提供的 `LightningStrike.cs`，溯源见 `Reference/VFX/README.md`；与 `-acceptanceCapture -acceptanceOutput <新绝对目录>` 一起使用。

额外传入 `-iceReview` 会在第五局依次捕获寒冰选卡指尖、抬手、目标头顶冰锥、冰刺/碎冰爆散、目标霜层及状态结束清除；重新进入场景检查黑暗反弹到施法者、闪电格挡和对空抬手，写入 `ICE_VFX_PASS`。输出 `ice-*.png` 与 `result.txt`。当前特效源为用户提供的 `FrostStrike.cs`，溯源见 `Reference/VFX/README.md`；与 `-acceptanceCapture -acceptanceOutput <新绝对目录>` 一起使用。

额外传入 `-trapReview` 会直接进入第二局，捕获陷阱选中时的空间微裂、上下双掌撕开黑暗裂口、黑暗射线反弹，以及重新开局后的单枪子弹反弹，写入 `TRAP_VFX_PASS`。输出 `trap-*.png` 与 `result.txt`；须与 `-acceptanceCapture -acceptanceOutput <目录>` 一同使用。

`YuanQi3D.Editor.YuanQi3DSliceScaffold.BuildBattlePreviewPlayer` 可单独构建 `Builds/Preview/SingleGunBattlePreview.exe`，第一场景直接为 BattlePrototype，方便体验卡片；完整流程验收仍使用主 Player。

诊断未开启时不创建验收对象或输出文件。声音事件通过真实音效配置播放；可记录系统回环验证输出，不能用组件存在或无图形测试冒充试听。

## 资产生成

`YuanQi3D/Create Missing Slice Scenes` 只创建缺失场景，保留已有场景文件、Animator GUID、自定义状态和材质颜色。旧 `YuanQi3DProjectScaffold.CreateScenes` 委托此入口。

`Configure Existing Slice Presentation` 是单独迁移操作：保存未保存场景后执行，保留现有对象与变换，只配置新增表现依赖。场景中的角色名称仅在此迁移中解析一次；运行时使用序列化引用。

两个场景工具在写入资源前都会拒绝任何未保存的场景。当前迁移还修正原型玩家默认胶囊中心，并关闭装饰性事件球体的实体碰撞；已有的自定义非零胶囊中心不被覆盖。
