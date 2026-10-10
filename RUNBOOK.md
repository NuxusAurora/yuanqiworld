# 新 Agent 运行指南

## 电脑神秘后选（2026-10-10）

- 正常入口：Builds/SingleGunSlice.exe → 进入游戏 → 人机门；正式一对一电脑在主招式公开并结束揭示后重新选择神秘变化。双方神秘保持二次元素隐藏；主行动、目标和神秘资源规则沿用现有流程。教学双人与多人练习仍用原策略。
- 源码：Unity/Assets/LegacyBattle/AI/DuelAiPolicy.cs 的 ChooseMystery，Unity/Assets/Game/Battle/IBattleComputer.cs 的 DuelBattleComputer；揭示门闩仍由 SliceBattle.OpenMysteryChoiceStage 管理。信息及解耦契约集中在 Design/AI_STRATEGY.md“神秘后选”。
- 定向检查按下方 FIFO：EditMode 过滤 DuelAiPolicyTests;DecouplingTests;ClassicBattleAcceptanceTests;FullClassicRosterTests;RoundLifecycleTests；PlayMode 过滤 SliceFlowTests;HolographicBattleTests。实际结果及保留的范围外失败见 WorkLogs/2026-10-10-01-ai-mystery-secondary.md。
- 固定完整程序：Generated/Acceptance/ai-mystery-secondary-20261009/Player/SingleGunSlice.exe；#498 构建摘要 Matched，223 文件复制清单 player-copy.json。初次漏复制根目录运行 DLL 的失败证据保留，最终副本已补齐 D3D12 和全部根目录 DLL 并逐哈希核对。
- 无图形逻辑复验：以全新输出目录运行上述 EXE，参数 -batchmode -nographics -aiMysteryReview -acceptanceOutput <绝对输出目录> -logFile <绝对日志路径>；需要退出0、result.txt 为 AI_MYSTERY_PASS 和 choices.csv 的 Dark/Light、Energy/Ice、Mystery/合法元素。诊断入口 Unity/Assets/Game/Diagnostics/AiMysteryAcceptance.cs 仅在显式参数下执行，不读写正常 GameSession；最终证据在同级 run-final/。此复验不代表视觉、音频或真人难度验收。
- 持久检查助手：Generated/Validation/ai-mystery-secondary-20261009/helpers/check.py；使用下方队列 wrapper，传入 EditMode/PlayMode、全新结果标签及过滤字符串；build 模式仍调用正式 validate.py 并持队列复制完整程序。


## 寒冰互选对撞（2026-10-09）

- 观看：双击 `PreviewEffects.cmd` → “交互组合” → “寒冰 / 对撞”。首选完整固定 `Generated/Acceptance/ice-clash-20261009/PlayerRendered/`，镜像等旧版本保持回退。“招式特效”中的普通寒冰仍展示命中冻结。
- 正式行为：两份合法寒冰同回合互选对方时，各自正常消耗库存，双方冻结取消；冰锥相向飞往两席位头部之间的世界接点，撞碎后消散。指向其他席位/对空不会取消单向来袭，第三份独立寒冰仍正常判定。
- 源入口：`LegacyBattle/Resolution/Stages/SpecialInteractionStage.cs` → `ResolutionResult.IsIceClash` → `Game/Battle/SliceBattle.cs`只读快照；`BattlePresentationPlayer.cs`对齐双方起点延迟，`Skills/IcePresentation.cs` → `IceSkillVfx.cs` → `FrostStrike.SpawnClash`。均在`Unity/Assets/`下；资源沿用`Resources/YuanQi/Battle/VFX/FrostStrike/`。职责、时钟及清理见`Design/ICE_CLASH.md`。
- 定向检查：经下方FIFO执行 `Generated/Validation/ice-clash-20261009/helpers/check_ice.py`；EditMode过滤`IceClashRuleTests;RoundLifecycleTests;ExtendedClassicRuleTests;TeamBattleTests`（59项），PlayMode过滤`IceSkillVfxTests;VfxPreviewTests;SliceFlowTests`（49项）。标准构建仍用`Tools/Validation/validate.py build`。
- 实机复验：`-acceptanceCapture -vfxPreviewReview -iceClashFocus -acceptanceOutput <全新绝对目录> -screen-width 1600 -screen-height 900 -screen-fullscreen 0 -logFile <目录>/player.log`。隐藏桌面助手为`Generated/Validation/ice-clash-20261009/helpers/review_ice.py --player <完整Player目录> --output <全新目录> --width 1600 --height 900`，沿用本页Python/rtk前缀；另跑1280×720。须退出0/`ICE_CLASH_PREVIEW_PASS`并实际查看13张图，检查飞行、同点撞碎、无冻结、普通寒冰、暂停/重播/切换/退出。
- 批处理截图复用`Diagnostics/BackgroundInteractionAcceptance.CaptureView`的离屏舞台/UI渲染与finally恢复；系统屏幕纹理在隐藏批处理下可能全黑，不可把其运行标记当画面通过。最终证据在`Generated/Acceptance/ice-clash-20261009/rendered-1600/`、`rendered-1280/`及`delivery-verification.json`。

## 镜像（2026-10-09）

- 观看：双击 `PreviewEffects.cmd` → “招式特效” → “镜像”；“交互组合”可看单枪/烈焰弹回原攻击者（无效果）、单枪/烈焰转射第三人、第三人Duang格挡及钢爪撕裂。首选完整固定 `Generated/Acceptance/mirror-deflect-20261009/PlayerContactVerified/`，旧版本保持回退。
- 正式入口：高级元素 → 镜像，选择合法目标后确认。选中形成并保持镜面，确认复用；镜像指定弹射目的地，选来袭攻击原施法者不产生效果。第三人沿用其完整有效防御/特殊规则，反制回镜像使用者；每六局、最高来袭攻击及十点物理撕裂保持。
- 来源及边界：原样六文件ZIP/哈希在 `Reference/VFX/MirrorDeflect-sources.json`；纯镜面 `Unity/Assets/Game/Battle/MirrorDeflect.cs`、`MirrorPlanarReflection.cs`、`MirrorDeflectSfx.cs` 和三个Shader，角色适配 `MirrorSkillVfx.cs`，唯一处理器 `Skills/MirrorPresentation.cs`。专属构建材质 `Resources/YuanQi/Battle/VFX/MirrorDeflect/`；领域 `LegacyBattle/Resolution/Stages/MirrorReflectionStage.cs` → `ResolutionResult` → `SliceResolution` 提供只读弹射快照。几何不补扣血；资源、音效、相机/RT和取消检查见 `Design/MIRROR_DEFLECT_PRESENTATION.md`。
- 测试：按本页FIFO wrapper运行 `Generated/Validation/mirror-deflect-20261009/helpers/check_mirror.py EditMode "MirrorTargetRuleTests;MirrorDeflectAssetTests;ExtendedClassicRuleTests;TeamBattleTests;FullClassicRosterTests;PresentationAssetTests"`（86项）；PlayMode过滤 `MirrorSkillVfxTests;FireSkillVfxTests;DragonClawSkillVfxTests;LightningDragonClawTests;LightningSkillVfxTests;ThunderboltSkillVfxTests;DarkSkillVfxTests`（48项）。目录测试 `VfxPreviewTests.EveryRecipePreparesLegalActionsAndKeepsClassicBlockAndCounterResults`（1项）。标准构建仍用 `Tools/Validation/validate.py build`。
- 实机：`rtk proxy python -X utf8 Tools/Validation/review_interactions.py --player Generated/Acceptance/mirror-deflect-20261009/PlayerContactVerified --output <全新证据目录> --width 1600 --height 900 --mirror`；另跑1280×720。私有桌面以图形Player实际虚拟点选单招/六联动、镜头、暂停、速度、重播和退出。须退出0/`BACKGROUND_INTERACTIONS_PASS`、20张PNG（含真实反射RT）及前台/输入桌面审计通过，然后实际查看全部图。
- 最终证据 `contact-1600/`、`contact-1280/` 共40图已查看，浅色目录、中文标签及控件无裁切，新案例可直接选择。#482构建回执 `Generated/Validation/20261009T142419424891Z/summary.json` 摘要Matched，完整副本223文件清单在 `PlayerContactVerified-copy-verification.json`，最终核对在任务目录 `delivery-verification.json`。
- 声音：`rtk proxy uv run --offline --python 3.11 --with PyAudioWPatch python Generated/Validation/mirror-deflect-20261009/helpers/record_mirror.py --player <完整Player的exe> --output <全新目录> --timeout 220`，只采集系统输出。`audio-directed/`为此前同一声音实现的PlayerDirected输出，120.34秒、非静音/无削波；未把PCM检测当试听通过，音色待实际试听。镜像音源随慢放速度播放，暂停时冻结。

## 元气蓝光格挡绝世龙爪（2026-10-09）

- 观看：`PreviewEffects.cmd` → “交互组合” → “绝世龙爪 / 元气格挡”。优先完整副本`Generated/Acceptance/energy-absolute-block-20261009/PlayerFinal/`，保留上一版交互及既有回退。真实Blocked触发蓝光喷涌、头顶护障截停、回弹与消散；格挡没有挤压、压坑、犁沟或抬起石板。
- 反馈入口`Unity/Assets/Game/Battle/SkillContactVfx.cs`；Absolute处理器注入世界接触高度，`UltimateDragonClaw.SetBlockContact`只负责几何截停，资源租约仍由原适配负责。边界及复查见`Design/ENERGY_ABSOLUTE_BLOCK.md`。Absolute源码及配方仍属于原未提交任务，本次可分离反馈/诊断增量独立提交。
- 定向PlayMode：`AbsoluteDragonClawTests;VfxPreviewTests;EnergyClawBlockCreatesLargeBlueBurstAndReleasesOwnedGeometry;ContactResourcesAreIndependentAndFollowTheInjectedClock;CancelDuringMissingBlockClearsFeedbackAndNoLaterContact`，按下文FIFO执行。最终3项过滤为元气格挡、原命中及蓝光资源专项；结果见本次WorkLog。构建仍用`Tools/Validation/validate.py build`。
- 后台实机：`rtk proxy python Tools/Validation/review_interactions.py --player Generated/Acceptance/energy-absolute-block-20261009/PlayerFinal --output <全新绝对证据目录> --width 1600 --height 900 --energy-block`；另一尺寸1280×720。新增`hidden_player.py`通过Win32创建私有桌面并为Player设置`STARTUPINFO.lpDesktop`，不调用SwitchDesktop；运行后释放进程和桌面句柄，失败不回退到可见启动。
- 要求退出0、BACKGROUND_INTERACTIONS_PASS、各6图及前台审计`player_claimed_foreground=false`、`input_desktop_changed=false`；实际查看接触/回弹/近景/消散/重播。最终`final-1600/`、`final-1280/`12图已查看，近景爪掌部分出画，完整轮廓以全景查看。早期take-1600捕捉到焦点占用，不算后台约束通过；记录保留。

## 已有特效招式交互（2026-10-09）

- 观看：双击`PreviewEffects.cmd`，首选`Generated/Acceptance/featured-interactions-20261009/PlayerVerified/`完整固定Player。交互目录新增“光明 / 陷阱净化”“烈焰 / 光明格挡”“寒冰 / 闪电格挡”，自动按真实回合准备双方招式与元气。攻击按到达时机呈现接触反馈，原专属盾面、返弹和净化继续复用。
- 源码：`Unity/Assets/Game/Battle/SkillContactVfx.cs`、`BattlePresentationPlayer.cs`和`Skills/*Presentation.cs`；类型化范围净化与只读触点契约在`Skills/SkillPresentation.cs`。粗帧龙盾曲面采样在`DragonShieldBlock.cs`；三个配方在`Unity/Assets/Game/Preview/VfxPreviewCatalog.cs`。边界及独立解耦检查在`Design/FEATURED_SKILL_INTERACTIONS.md`。
- 按本页FIFO wrapper执行Unity PlayMode过滤`FeaturedInteractionTests`，覆盖当前数据23种动作/529有序组合、空目标、取消、时钟、实例材质及粗帧盾面。其他定向过滤可用`QingTests;TrapSkillVfxTests;DuangTests;DragonShieldTests;VfxPreviewTests;LightSkillVfxTests`；构建仍使用`Tools/Validation/validate.py build`。精确通过批次集中在本次WorkLog。
- 后台实机复验：`rtk proxy python Tools/Validation/review_interactions.py --player Generated/Acceptance/featured-interactions-20261009/PlayerVerified --output <全新绝对证据目录> --width 1600 --height 900`，另一尺寸1280×720。工具以隐藏图形Player的`-batchmode -force-d3d11 -backgroundInteractionReview`启动，虚拟指针点选首页、五个交互、镜头、速度、暂停/继续、重播和退出；不激活窗口。驱动为`Unity/Assets/Game/Diagnostics/BackgroundInteractionAcceptance.cs`，普通启动不会执行。截图由生产相机与现有Canvas离屏渲染组成；同步捕获后恢复相机、Canvas、层与RenderTexture。
- 要求退出0、`BACKGROUND_INTERACTIONS_PASS`、9张PNG和`foreground-audit.json`中`player_claimed_foreground=false`，并实际查看图。最终证据同级`verified-1600/`、`verified-1280/`，18图已查看；#451回执摘要Matched，完整副本818文件逐哈希一致。近景龙爪掌体局部出画，爪尖/盾面触点可见；该近景用于触点验收，完整轮廓用原全景机位查看。早期图及日志保留，两个本任务中间Player已清理。

## 钢铁龙爪（2026-10-08）

- 观看：双击 `PreviewEffects.cmd` → “招式特效” → “钢铁龙爪”。“交互组合”补有“钢铁龙爪 / 双爪格挡”“钢铁龙爪 / 撕裂镜像”；全部自动准备10元气和合法目标。正式战斗仍在物理 → 龙势 → 钢铁龙爪，保留10攻10防及既有结算。
- 按用户要求，双拳在施法者正前方左右并列、向内对撞，随后共同转向目标展开六爪；再冲刺交叉斩击、收爪及消散。目标受击/倒地在真实第二斩接触时播放，身体爪痕跟随胸骨，地面残痕保持世界水平。对等钢爪格挡，10点物理撕裂镜像；对空只做角色双臂动作。
- 源码 `Unity/Assets/Game/Battle/SteelDragonClaw.cs`、`SteelClawSfx.cs`、三个 `SteelClaw*.shader`，角色适配 `SteelDragonClawSkillVfx.cs`，专属处理器 `Skills/SteelDragonClawPresentation.cs`；唯一注册器复用正式演出。Resources构建引用在 `Unity/Assets/Resources/YuanQi/Battle/VFX/SteelDragonClaw/`。五份原稿原样ZIP与SHA-256集中在 `Reference/VFX/SteelDragonClaw-sources.json`，边界及解耦复查见 `Design/STEEL_DRAGON_CLAW_PRESENTATION.md`。
- 按本页FIFO wrapper运行 `Generated/Validation/steel-dragon-claw-20261007/helpers/check_claw.py`；EditMode过滤钢爪/演出资产及已移植规则，PlayMode过滤钢爪/电爪/预览/流程。定向钢爪可传 `PlayMode SteelDragonClawTests`（8项）。随后标准 `Tools/Validation/validate.py build`；本次#417的完整固定副本 `Generated/Acceptance/steel-dragon-claw-20261007/PlayerLeftRight/` 已由cmd优先启动，陷阱及其他旧固定副本作为回退。完整复制必须包含Builds根部全部原生DLL、Data及Mono。
- 实机参数：`-acceptanceCapture -vfxPreviewReview -steelClawFocus -acceptanceOutput <全新绝对目录> -screen-width 1600 -screen-height 900 -screen-fullscreen 0 -logFile <目录>/player.log`。驱动真实虚拟鼠标点击首页、三案例、镜头/速度、暂停/继续、重播/循环/退出；退出0/`STEEL_CLAW_PREVIEW_PASS`后查看全部21张PNG与日志，尤其 `04b-left-right-windup-close`、`05b-left-right-clash-close`、`06b-metal-claws-close` 及倒地/清空。
- 最终两尺寸证据为同级 `take-1280-left-right/`、`take-1600-left-right/`；全部图已查看，目录/选中/暂停状态可读。系统输出复录：`rtk proxy uv run --python 3.11 --with PyAudioWPatch python Generated/Validation/steel-dragon-claw-20261007/helpers/record_claw.py --player <完整固定Player的exe> --output <全新目录> --timeout 150`。本次83.18秒输出非静音、无削波；未直接听辨音色，技术结果不代替试听。复查助手 `review.py`、`verify_delivery.py` 保留，源摘要/原稿哈希/完整副本验证集中在 `delivery-verification.json`。
- 本次精确测试批次、早期失败与修正、用户左右摆位追加要求及最终范围见 `WorkLogs/2026-10-08-02-steel-dragon-claw.md`。任务目录日期后缀为开始日期；`PlayerFinal`/`PlayerVerified` 为修正前历史版本，当前观看以 `PlayerLeftRight` 为准。

## Windows 程序图标（2026-10-08）

- 正式 `Builds/SingleGunSlice.exe` 已使用新版元气菱形/断线标志；黑色图形、白色圆角底、透明四角，保留比例和空隙。原生Windows窗口图标也采用此图形。
- 唯一输入 `Design/Brand/yuanqi-logo.json`，导出 `rtk proxy python -X utf8 Tools/Branding/export_player_icon.py`（Pillow）。结果为 `Design/Brand/YuanQi.ico` 和 `Unity/Assets/Art/Branding/YuanQiIcon-*.png`；各自独立抗锯齿，不重新设计轮廓。
- 配置入口 `Unity/Assets/Editor/PlayerBranding.cs` 的 `YuanQi3D.Editor.PlayerBranding.Configure`，按本页FIFO规则运行Unity批处理或使用Editor菜单 `YuanQi3D > Branding > Configure Player Icons`。先验证图片与尺寸，再设置默认128px和Standalone的1024/512/256/128/64/48/32/16px槽。设置持久保存在 `ProjectSettings/ProjectSettings.asset`；正式与战斗预览构建自动调用此入口。
- 按本页FIFO规则运行标准 `Tools/Validation/validate.py build` 更新正式EXE。本次FIFO #408配置/构建成功，固定完整副本 `Generated/Acceptance/yuanqi-exe-icon-20261007/Player/`；日志 `Generated/Validation/20261008T065421687137Z/build.log`，助手 `Generated/Validation/yuanqi-exe-icon-20261007/helpers/`。日期后缀为任务开始日期。
- PE资源检查器 `verify_icon.py` 提取RT_GROUP_ICON/RT_ICON并对比品牌源：16/32/48/64/128/256px六档像素一致，自动生成24/96/192px按相邻大图缩放检查，已查看深浅背景原生尺寸。显式Player `-arenaReview <全新目录> -yuanQiLogoReview` 启动后读取实际窗口HICON，按其原生64px提取并查看；`take-02`退出0/ARENA_PLAYER_PASS。证据为 `icon-verification.json`、`exe-icon-sizes.png`、`runtime-window-icon.png`，复验前在助手中更换新的take目录。
- 历史固定Player保持原构建图标；本次入口查看新版。构建后其他钢铁龙爪源码正在修改，图标结果对应本次固定副本，不代表后续特效源码已验证；范围见 `WorkLogs/2026-10-08-01-yuanqi-exe-icon.md`。

## 元气标志（2026-10-07）

- 正式入口 `Builds/SingleGunSlice.exe` → 进入游戏 → 单人对战。海崖岛中央原罗盘换为用户新版菱形双折角、断线标志；联网庭院保持原罗盘。中央石面上的深色哑光嵌片约3.30×4米，无碰撞。
- 原图、可复用透明SVG和唯一轮廓/尺寸输入在 `Design/Brand/`。Blender可编辑源、四面/斜视图与报告在 `Blender/Environment/Arenas/Details/YuanQiLogo/`；Unity FBX为 `Unity/Assets/Art/Environment/Arenas/Models/YuanQiLogo.fbx`，材质为同级上层 `Materials/YuanQi graphite.mat`。
- 制作源重建：`rtk proxy "C:/Program Files/Blender Foundation/Blender 5.2/blender.exe" --background --factory-startup --python-exit-code 1 --python Tools/BlenderAutomation/build_yuanqi_logo.py`。只重建本标志；覆盖人工精修前先保存版本。平面图形采用精确描线/浅挤出，不调用AI模型生成。
- Unity定向安装：按本页FIFO规则执行 `Unity.exe -batchmode -nographics -quit -projectPath Unity -executeMethod YuanQi3D.Editor.ArenaEnvironmentBuilder.InstallYuanQiLogo -logFile <绝对日志路径>`。只更新 `SeaCliffEnvironment.prefab`，不重建场景；海崖预览和BattlePrototype通过既有Prefab引用自动采用新版。完整环境重建 `ArenaEnvironmentBuilder.Build` 也维护此分支。
- 定向验证过滤 `ArenaSceneTests;MainRoomDoorTests`，随后标准 `validate.py build`。实机运行完整Player，传 `-arenaReview <全新绝对输出目录> -yuanQiLogoReview -screen-width 1600 -screen-height 900 -screen-fullscreen 0 -logFile <目录>/Player.log`；须退出0/ARENA_PLAYER_PASS并查看全部PNG，尤其 `sea-cliff-combat.png`、`yuanqi-logo-top.png`、`yuanqi-logo-oblique.png`。
- 本次固定完整Player在 `Generated/Acceptance/yuanqi-logo-20261007/PlayerFinal/`；验证助手和结果在 `Generated/Validation/yuanqi-logo-20261007/`。完整复制需包含Builds根部全部原生DLL（包括dstorage/dstoragecore/WinPixEventRuntime）、Data及Mono。旧特效/录制台cmd继续指向各自固定历史版本，查看本次标志使用正式入口或此固定Player。

## 本地历史产物清理（2026-10-07）

- 用户授权清理后，前次审计中48套历史Player目录已移除。下文旧特效、角色和宣传片章节中指向这些历史固定Player的路径保留为历史记录，不能直接重放原二进制；实际删除目录及保留条件见 `WorkLogs/2026-10-07-24-storage-cleanup.md`，构建回执与清理元数据在 `Generated/LocalArchives/storage-cleanup-20261007/`。
- 当前可用固定版本以 `PreviewEffects.cmd`、`RecordingDesk.cmd` 的首选和回退链为准；正式入口仍为 `Builds/SingleGunSlice.exe`。这6套入口和三个独立样例原版保留，后续录制台任务新增输出也保留。若要复验当前行为，复制当前完整Player到自己的任务目录，并使用对应参数和新输出目录；精确旧版本需重新取得相应源码/资产并构建，当前Player不能冒充旧二进制。
- 独立日志/结果/XML/助手及最终视听证据保留；早期take原始帧仅留首/中/尾代表图，历史时间表/声音/剧本仍在，但删帧的早期take不能原样重新编码。最终宣传片take-04和录制台take-04-final的成片、原始帧、声音、剧本及截图保留。
- 活动 `Unity/Library/Temp`、正式Builds、制作源、专门恢复点以及并发任务缓存未清理；不需要因本次清理重建现有固定Player。

## 陷阱暗幕、吞噬反击与击碎（2026-10-07）

- 默认观看：双击 `PreviewEffects.cmd`，或首页“特效预览”。“招式特效”选“陷阱”；“交互组合”选“单枪 / 陷阱反杀”“黑暗 / 陷阱反杀”“三枪 / 陷阱击碎”。配方自动准备元气、回合及合法目标；无需逐回合蓄气。正式菜单仍为第2局起“基础 → 陷阱”，零消耗、蓄气1、间隔3、无需目标，已移植规则保持。
- 选中为上下两条紫黑暗线，确认沿用同一实例/材质合成烟雾暗幕。实际反杀接触才吞噬、旋涡凹陷/鼓包及发出暗弹，暗弹到达后播放原攻击者受击/倒地；双刀也按真实反杀返回。三枪真实命中先展开热裂纹，再击碎160块暗玻璃及紫边/烟尘，原枪弹继续。多人共享墙、独立返程；单招预览不伪造被击中。
- 入口 `Unity/Assets/Game/Battle/DarkTrapWall.cs`、`DarkTrapSfx.cs`、四个 `DarkTrap*.shader`，骨架适配 `TrapSkillVfx.cs`，唯一处理器 `Skills/TrapPresentation.cs`，直接枪/双刀/黑暗适配由现有演出负责。构建模板 `Unity/Assets/Resources/YuanQi/Battle/VFX/DarkTrap/`。六份原稿及SHA-256在 `Reference/VFX/DarkTrap-sources.json`；边界及复查见 `Design/DARK_TRAP_PRESENTATION.md`。
- 按本页FIFO wrapper运行 `Generated/Validation/dark-trap-20261007/helpers/check_trap.py`：EditMode资产/注册/已移植规则，PlayMode陷阱、黑暗、嵚、预览、光明及声音回归。`check_trap.py PlayMode "TrapSkillVfxTests;VfxPreviewTests"` 用于定向回归。然后标准 `Tools/Validation/validate.py build`；本次完整固定副本在 `Generated/Acceptance/dark-trap-20261007/PlayerFinal/`（#396），启动cmd保留它作为钢爪新版后的首个回退。
- 实机参数 `-acceptanceCapture -vfxPreviewReview -darkTrapFocus -acceptanceOutput <全新绝对目录> -screen-width 1600 -screen-height 900 -screen-fullscreen 0`。退出0/`DARK_TRAP_PREVIEW_PASS`后查看全部19图与日志；驱动实际点选首页/目录、镜头、暂停/继续、重播及退出，覆盖暗线、合幕、吞噬/鼓包、返击/倒地、裂纹/碎片/清空。旧正式菜单诊断 `-acceptanceCapture -trapReview -acceptanceOutput <全新绝对目录>` 须退出0/`TRAP_VFX_PASS`并查看5图。
- 证据同级 `take-1280-audio/`、`take-1600-900/` 是#395副本，两尺寸各19图已查看；#396只同步旧诊断节点名，`final-take-1600/` 19图及 `legacy-take/` 5图再次通过并查看。系统输出回环 `take-1280-audio/runtime-loopback.wav` 非静音/无削波；模型未直接听辨音色，技术结果不代替试听。完整测试和源码摘要范围见 `WorkLogs/2026-10-07-21-dark-trap-wall.md`。

## 录制台与 AI 剧本

- 首页点击“录制台”，或运行 Player 时传 `-recordingDesk`。根目录 `RecordingDesk.cmd` 指向本任务验收的完整固定 Player；正式 `Builds/SingleGunSlice.exe` 同样包含入口。
- “复制 AI 剧本提示”取得当前卡牌数据、JSON v1 契约与示例；在 Codex 粘贴并描述宣传片，生成后在“JSON 导入 / 导出设置”粘贴导入或填写 JSON 文件路径。先按独立战斗预检元气、回合、目标，失败保留原剧本。样例与契约见 `RecordingScripts/three-round-promo.json`、`Design/RECORDING_DESK.md`。
- 左侧选择片段，修改时长、双方招式（中文名或真实 ID）、目标（0 对空/1 左/2 右）与段内出招秒，点击“应用片段”；“本段卡片”设置该段全息显示。at 为整个演出开始时间，内部拔枪/蓄势/命中仍由正式演出控制；片段不足以播完时停止并提示增加时长。
- “片段编排”可改名、插入蓄气回合/停留、复制、删除、上移/下移和撤销（最多20次）。每次修改预检整份剧本，非法回合顺序保留原稿。上移/下移只重排行动，全局镜头秒数保持；复制只复制行动与卡片，新段先保持插入处机位。改时长缩放段内镜头并顺延后续；插入/删除同步调整全局轨道。撤销恢复预览时间和机位，导入新剧本清空历史。
- 镜头轨道用全剧本绝对秒数，可跨回合连续移动。填写底部“镜头秒”、点“定位”，自由调整或选预设机位，再“保存镜头”；更多位置、朝向、FOV 与 linear/smooth/cut 插值可直接编辑 JSON。定位只预览机位，不倒放战斗。
- “插入自由段”在选中片段后插入 3 秒 free，时长可改。按住右键转向并用 WASD/QE 移动、Shift 加速、滚轮变焦；播放中的 free 自动采样路径，Enter 可提前进入下一段（至少拍0.1秒且未暂停）。实际段长与路径会写回剧本，后续轨道前移；完成后“固化自由段”转为hold并保存JSON，用于同一镜头重拍。成片目录自动保存可重播的 `script-recorded.json`，导入后再次点“录制MP4”即可。实时采样不保证两次成片逐帧或总秒数完全相同。
- “片段编排”中的“删除当前镜头”删除底部定位秒数附近的关键帧；0秒起始镜头不能删除，可用“保存镜头”替换。路径超过4096帧/1MiB时均匀降采样并保留首尾，已有其他片段的镜头仍保留；无法满足预算时提示并保留原稿。
- “录制 MP4”从头录制；Space 暂停/继续（同时排除暂停的画面与声音）、H 全息卡片、Esc 停止并编码。拍摄中自动隐藏全部录制台 UI，导出完成后恢复。输出默认 Windows Videos/YuanQi，可在设置修改目录与FFmpeg路径并自动记住；无效设置保留上次有效值。“打开输出目录”“打开本次成片目录”在对应目录存在时可用。每条take使用新文件夹，保存movie.mp4、原始JPG、时间表、audio.wav和剧本。
- 导出使用 PATH 中 FFmpeg，当前为 `C:/Users/jacky/.local/bin/ffmpeg.exe`；其他机器可填写完整路径。真实采样按实测时间编码到 H.264/yuv420p/BT.709有限范围/30fps + AAC/fast-start；浮点游戏混音经限幅及输出余量后编码。30fps 输出不表示实际捕获一定达到 30fps。编码失败保留原始数据与 ffmpeg.log；不覆写旧成片。退出录制台前等待当前编码完成。
- 源码 `Unity/Assets/Game/Recording/`：剧本验证、纯 `RecordingScriptEditor.cs` 编辑操作、控制器、镜头、UI、实帧导出及最终混音采集。BattlePresentationPlayer有可选、复制的每席位演出延迟，不依赖Recording；正式会话与规则不改。
- 定向 PlayMode `RecordingDeskTests`（当前15项）；原预览/流程受影响时加入 `VfxPreviewTests;SliceFlowTests`，按本文件FIFO队列运行。实际可见Player续接验收：`-recordingDeskEditReview <全新绝对目录> -screen-width 1600 -screen-height 900 -screen-fullscreen 0 -logFile <目录>/Player.log`；结果须为退出0/RECORDING_DESK_EDIT_PASS，再查看PNG、首拍/重拍MP4解码及音轨。旧 `-recordingDeskReview` 基础验收保留。驱动为 `Diagnostics/RecordingDeskAcceptance.cs`，不依赖旧 SliceAcceptanceCapture 参数。
- v1 支持普通双人已有正式演出；神秘二次选择、新月、多目标分配暂不支持。剧本最多 600 秒/64 段/4096 镜头帧/1 MiB；联动镜头应让防守者先开始准备，时间差只影响表现，不改变统一规则结果。
- 当前固定完整Player在 `Generated/Acceptance/recording-desk-edit-20261007/PlayerFinal/`（FIFO #405），`RecordingDesk.cmd` 优先启动此版本；同级 `take-1280-final/`、`take-1600-final/` 保存操作/PNG/首拍与重拍MP4/verification.json。复查助手在 `Generated/Validation/recording-desk-edit-20261007/helpers/`，完整证据见 `WorkLogs/2026-10-07-25-recording-desk-edit.md`。首版 `recording-desk-20261007/PlayerExportFinal/` 保留为启动回退，旧证据见第20份记录。

## 闪电龙爪（2026-10-07）

- 观看入口：启动页“特效预览” → “招式特效” → “闪电龙爪”，或双击 `PreviewEffects.cmd`。配方 `lightning-claw` 自动准备6元气和目标；支持原速度/暂停/重播/镜头控件。普通游戏入口仍为物理 → 龙势 → 闪电龙爪，现有6元气、6攻6防与格挡/镜像/避雷规则保持。
- 源码 `Unity/Assets/Game/Battle/LightningDragonClaw.cs`、`LightningClawSfx.cs`、`LightningArc.shader`、`LightningDragonClawSkillVfx.cs`、`Skills/LightningDragonClawPresentation.cs`。普通/电爪角色掌势共用 `DragonClawPalmPose.cs`；纯电爪接收显式时间及观察Transform，不读输入或玩法。构建模板 `Resources/YuanQi/Battle/VFX/LightningDragonClaw/`；来源/哈希 `Reference/VFX/LightningDragonClaw-sources.json`，边界 `Design/LIGHTNING_DRAGON_CLAW_PRESENTATION.md`。
- 按下方FIFO wrapper运行 `Generated/Validation/lightning-dragon-claw-20261007/helpers/check_claw.py`；EditMode资产/注册/合成PCM和已移植规则，PlayMode `LightningDragonClawTests;DragonClawSkillVfxTests;DragonShieldTests;VfxPreviewTests;SliceFlowTests`。之后标准 `Tools/Validation/validate.py build`。
- 默认Player验收传 `-acceptanceCapture -vfxPreviewReview -acceptanceOutput <全新绝对目录>`；原预览回归之外，虚拟指针实际点击闪电龙爪，保存天雷/蓄势/同步挥击/命中/散电/地面残留/清空七图，共18图，要求退出0/VFX_PREVIEW_PASS并查看全部图和日志。
- 专项诊断参数 `-acceptanceCapture -lightningDragonClawReview -acceptanceOutput <全新绝对目录>` 自动准备逻辑夹具，补查原菜单、掌势近景、格挡、镜像、第三席位、对空和正常速度声音事件，要求退出0/LIGHTNING_DRAGON_CLAW_PASS。慢放采样不代替正常速度体验。
- 已验收完整Player：`Generated/Acceptance/lightning-dragon-claw-20261007/PlayerFinal/SingleGunSlice.exe`（FIFO #384），启动文件保留它作为回退。证据同级 `preview-take-02/`（1280×720）、`preview-take-03-large/`（1600×900）；专项 `diagnostic-take-01/` 对应先前#383的 `Player/`。检查结果与源码范围见 `WorkLogs/2026-10-07-19-lightning-dragon-claw.md`。
- 声音复录：`rtk proxy uv run --python 3.11 --with PyAudioWPatch python Generated/Validation/lightning-dragon-claw-20261007/helpers/record_claw.py --player <固定Player的exe> --output <全新目录> --mode gameplay --timeout 160`。仅录系统输出；专项34秒回环、六类实际声音事件及PCM分析在同级诊断目录，技术PCM/事件不代替实际试听与用户音色评价。

## 嵚：两条金线预览与反射光幕（2026-10-07）

- 默认观看入口：双击 `PreviewEffects.cmd` 或启动页“特效预览”，在“招式特效”选“嵚”，在“交互组合”选“单枪 / 嵚反杀”“黑暗 / 嵚反杀”。原战斗菜单“特殊” → 嵚，选中出现上下两条金色光线，确认后复用原对象上下合幕；竖向流光、合缝白闪及收回光线。零元气、无需目标及原攻防规则保持。
- 已结算反杀的单枪实际到幕时涟漪/火花、金色弹丸原路返回枪手；黑暗保留现有射线，到幕衔接压扁黑球、暗紫烟和倒飞爆散。多人攻击共享防守者的一面墙，海滩冻结使用角色非缩放时钟；切换/取消/结束释放。
- 来源与SHA-256：`Reference/VFX/Qing-sources.json`。入口 `Unity/Assets/Game/Battle/QingReflectWall.cs`、`QingCurtain.shader`、`QingSfx.cs`、`Skills/QingPresentation.cs`；专属Shader模板 `Unity/Assets/Resources/YuanQi/Battle/VFX/Qing/`。边界见 `Design/QING_PRESENTATION.md`。
- 按下方FIFO wrapper运行 `Generated/Validation/qing-vfx-20261007/helpers/check_qing.py`；资产/已移植规则及Qing/Duang/黑暗/陷阱/场景流程回归。之后标准 `Tools/Validation/validate.py build`。
- 默认实机复验：`-acceptanceCapture -vfxPreviewReview -qingPreviewReview -acceptanceOutput <全新绝对目录>`，要求退出0/QING_PREVIEW_PASS，查看8图及日志；虚拟鼠标实际点击首页入口、嵚/两个反杀配方、镜头、速度、暂停/继续和返回。固定完整副本 `Generated/Acceptance/qing-vfx-20261007/Player/` 对应FIFO #379，预览证据 `preview-take-01/`；已查看全部图片，扩展目录未压到说明/控制区。
- 辅助战斗菜单采样：`-acceptanceCapture -qingReview -acceptanceOutput <全新绝对目录>`，退出0/QING_PASS，查看15图及日志。短动作慢放采样，最后多人回合正常速度。`PlayerInitial/` 对应#375，证据 `take-01/`；只证明该固定副本，随后新增预览由上面的最终副本验收。
- 输出音频复录：`rtk proxy uv run --python 3.11 --with PyAudioWPatch python Generated/Validation/qing-vfx-20261007/helpers/record_qing_preview.py --player <固定Player的exe> --output <全新目录> --timeout 160`；辅助菜单录制改用同级 `record_qing.py`。仅系统输出回环，不开麦克风；PCM/事件是输出证据，音色待用户评价。FIFO #374资产58/58、运行62/62，#377预览4/4；构建及采集期间并发源码变动的边界见本页验证规则与工作记录。

## 一键特效预览

- 接入技能：[yuanqi-vfx-preview](.agents/skills/yuanqi-vfx-preview/SKILL.md)。后续新增或修订特效按 AGENTS.md 默认读取并执行此 skill，维护单招/联动配方、真实演出与新案例验收，无需用户单独调用；也支持显式调用 `$yuanqi-vfx-preview`。入口位于项目 `.agents/skills/`，不需要全局安装。
- 技能结构校验：先核对验证器路径，使用 `rtk proxy uv run --no-project --cache-dir <任务独立缓存>/uv-cache --python <当前捆绑Python绝对路径> --with PyYAML python -X utf8 -B C:/Users/jacky/.codex/skills/.system/skill-creator/scripts/quick_validate.py .agents/skills/yuanqi-vfx-preview`。捆绑 Python 当前未包含 PyYAML，临时 uv 环境提供此依赖；校验不启动 Unity，结束后按 workbook 规则清理本任务缓存。
- 后续特效观看、联动测试和视觉验收默认走此界面（用户2026-10-07要求）；新增或修订特效时维护对应预览案例，自动准备所需元气与双方招式，无需手动蓄气或逐步输入。元气消耗与战斗规则另做逻辑回归。
- 用户入口：启动页点击“特效预览”；或双击仓库根目录 `PreviewEffects.cmd`。启动文件优先运行本页“镜像”所列已验收完整Player副本，依次保留历史固定版本回退，不存在时使用 `Builds/SingleGunSlice.exe -vfxPreview`，避免并发构建覆盖观看中的程序。
- 左侧“交互组合”和“招式特效”按维护中的目录自动生成按钮。镜像包含单招、弹回原攻击者无效果、三人转射/Duang格挡与钢爪撕裂；其他已有案例仍按目录查看。点选自动准备元气及所有席位的合法行动；重播和连续播放重建独立舞台。
- 底部控制重播、暂停/继续、连续播放与0.25/0.5/1倍速度；上方切换双方全景/侧面/施法者近景/目标近景。返回首页恢复进入时的时间和声音暂停状态。慢放改变演出时间，镜像专属音源随速度播放，其他音源沿用其现有策略；这是观看界面，不保存练习进度。
- 入口源码 `Unity/Assets/Game/Preview/VfxPreviewController.cs`，目录 `VfxPreviewCatalog.cs`，UI `VfxPreviewUi.cs`。仅通过 Flow 的 `InitializePresentation` 配置接口复用原 BattlePresentationPlayer、角色及资源；正常战斗控制器在预览舞台启动前停用。独立 SliceBattle 不读写 GameSession。边界见 `Design/VFX_PREVIEW.md`。
- 定向运行 `Generated/Validation/vfx-preview-20261007/helpers/check_preview.py PlayMode "VfxPreviewTests;DuangTests;TrapSkillVfxTests;DarkSkillVfxTests;SliceFlowTests"`，使用本页下方 FIFO wrapper；然后标准 `validate.py build`。
- 实机复验：正式Player传 `-acceptanceCapture -vfxPreviewReview -acceptanceOutput <全新绝对目录> -screen-width 1600 -screen-height 900 -screen-fullscreen 0`。驱动通过虚拟鼠标实际点击UI，核对格挡/两种反杀、慢放/镜头、暂停/连续播放/重播/退出及闪电龙爪七个阶段，保存18张PNG及 `VFX_PREVIEW_PASS`。另须查看所有PNG和Player日志，输入验收不代替真人手感评审。

## 闪电举过头顶投掷与 Duang 单格预览（2026-10-07）

- 闪电在第3局元素 → 初级元素选中后，右手握住独立蓝紫分叉闪电举过头顶；确认合法目标后前挥，0.48秒从实际握持点投出，飞行0.48秒。取消/切换释放预览，海滩冻结使用席位非缩放时钟。原元气、伤害、格挡和空目标行为保持。
- Duang在基础分类选中时只展开中央1×1方格，确认后沿用同一实例完全展开9×9。仅实际格挡枪/闪电触发受击涟漪/掉弹/电流及受击声，展开/嗡鸣/收起声保留。
- 独立视觉 `Unity/Assets/Game/Battle/LightningBolt.cs` 接受位置/方向/时钟；骨架与投掷适配 `LightningSkillVfx.cs`，只读结果及到达通知 `Skills/LightningPresentation.cs`。Duang的BeginPreview/BeginCast见 `DuangShield.cs` 和 `Skills/DuangPresentation.cs`。边界记录 `Design/LIGHTNING_THROW_PREVIEW.md`。
- FIFO验证助手 `Generated/Validation/lightning-duang-preview-20261007/helpers/check_preview.py`；PlayMode过滤 `DuangTests;LightningSkillVfxTests;DragonShieldTests;ThunderboltSkillVfxTests;SliceFlowTests`，EditMode沿用Duang资源/注册器和已移植规则。标准build并保存完整独立Player。
- 实机参数 `-acceptanceCapture -lightningDuangReview -acceptanceOutput <全新绝对目录>`；检查退出0/LIGHTNING_DUANG_PASS和全部截图，特别是握持近景、选中已举过头顶、确认前挥/离手飞行、实际盾面电流、Duang中央单格/完全展开。Diagnostics放慢投掷采样，不改变正常游戏速度。
- 最新固定副本 `Generated/Acceptance/lightning-duang-preview-20261007/Player/SingleGunSlice.exe`，证据take-01，12图实际查看。FIFO #366运行64/64，#367资产/规则59/59，#368构建成功；构建前后及实机后摘要一致。飞行总览两端人物部分裁切，握持/前挥近景完整，普通游戏镜头未改。
- 声音输出复录：`rtk proxy uv run --python 3.11 --with PyAudioWPatch python Generated/Validation/lightning-duang-preview-20261007/helpers/record_preview.py --player Generated/Acceptance/lightning-duang-preview-20261007/Player/SingleGunSlice.exe --output Generated/Acceptance/lightning-duang-preview-20261007/<全新take> --mode gameplay --timeout 100`。仅采集系统输出，`analyze_preview.py <take目录> Player`核对PASS、12图清单、无受击阶段hum/fold且无受击声、PCM及源码回执；仍须实际查看PNG与评审音色。

## Duang 方形全息护盾（2026-10-07）

- 正式入口 `Builds/SingleGunSlice.exe`；第一局基础 → Duang 即可选择，无需目标、0 元气。选中在身前0.6m显示中央单格，确认后展开9×9五圈蓝色网格、背板与角框。格挡枪时涟漪/火花/弹头拍扁落地，格挡闪电时电流爬行，最后由外向内收起。规则继续决定格挡；2攻闪电可挡，4攻霹雳仍穿透。
- 源码 `Unity/Assets/Game/Battle/DuangShield.cs`、`DuangSfx.cs`、`DuangShieldHolo.shader`、`Skills/DuangPresentation.cs`；唯一注册器连接现有枪/电系演出。构建材质 `Unity/Assets/Resources/YuanQi/Battle/VFX/Duang/`。原稿及哈希 `Reference/VFX/Duang-sources.json`；边界 `Design/DUANG_PRESENTATION.md`。
- 按本页 FIFO 规则运行 `Generated/Validation/duang-shield-20261007/helpers/check_duang.py`：EditMode `DuangAssetTests;PresentationAssetTests;ExtendedClassicRuleTests;FullClassicRosterTests`，PlayMode `DuangTests;DragonShieldTests;LightningSkillVfxTests;ThunderboltSkillVfxTests;SliceFlowTests`。标准 `validate.py build` 更新正式程序。
- 实机复验参数 `-acceptanceCapture -duangReview -acceptanceOutput <全新绝对目录>`。检查退出0/DUANG_PASS及全部 PNG，包含展开/背板/角框/侧面间隙/收起、真实枪击/涟漪/掉弹、闪电电流、三席位共享盾及清空。正常速度合成音频事件记录 `audio-events.csv`；技术结果不代替用户听感或真人输入验收。
- 原始接入阶段固定副本 `Generated/Acceptance/duang-shield-20261007/PlayerFinal/SingleGunSlice.exe`，证据 `take-02/`，11图/音频/analysis.json保留。FIFO #357资产59/59、#360运行62/62、#362构建成功；回执Matched。该历史副本菜单确认前不展开，尚未包含后来单格预览；最新两阶段入口见本页开头。最后三席位正常速度，其余短动作放慢采样。
- 输出回环复验：`rtk proxy uv run --python 3.11 --with PyAudioWPatch python Generated/Validation/duang-shield-20261007/helpers/record_duang.py --player Generated/Acceptance/duang-shield-20261007/PlayerFinal/SingleGunSlice.exe --output Generated/Acceptance/duang-shield-20261007/<全新take> --mode gameplay --timeout 100`。仅采集系统声音输出；结果检查器 `analyze_capture.py <上述take路径> PlayerFinal` 核对图片、事件、PCM与源码回执。

## 龙盾头部前上方与挡龙爪（2026-10-07）

- 正式入口 `Builds/SingleGunSlice.exe`；第一局基础 → 龙盾即可使用。盾面整体在使用者前方，网格最后缘含涟漪余量再留 0.3 m，面板中心取实际 `HeadAimPoint.y + 0.35m`；`BeginCast` 接收面板中心世界坐标。基础龙爪按原规则需4元气，攻击选择龙盾的目标时在抬高后的盾面实际接触、停爪/涟漪/火花、回弹散尘，不撕地。领域规则、其他龙势保持。
- 来源/哈希在 `Reference/VFX/DragonShield-sources.json` 及五个原字节 `.source.txt`；运行入口 `Unity/Assets/Game/Battle/DragonShield*.cs`、`DragonSfx.cs`、`DragonShieldHolo.shader`、`Skills/DragonShieldPresentation.cs`。构建材质 `Resources/YuanQi/Battle/VFX/DragonShield/`。合成 AudioClip 不依赖音频文件，来源见 `Game/Audio/PROVENANCE.md`。
- 定向验证经下方 FIFO：EditMode `DragonShieldAssetTests;DragonClawVfxAssetTests;PresentationAssetTests;ExtendedClassicRuleTests;FullClassicRosterTests`；PlayMode `DragonShieldTests;DragonClawSkillVfxTests;SliceFlowTests`。持久助手 `Generated/Validation/dragon-shield-20261007/helpers/check_shield.py` 可传 `PlayMode "DragonShieldTests;DragonClawSkillVfxTests"`，仍须以 queue.py 包裹。标准 `validate.py build` 更新正式程序。
- 固定实机 `Generated/Acceptance/dragon-shield-20261007/PlayerHeadFront/SingleGunSlice.exe`，参数 `-acceptanceCapture -dragonShieldReview -acceptanceOutput <全新绝对目录>`。检查退出0/DRAGON_SHIELD_PASS、12图、position.txt/contact.txt/audio-events.csv；截图检查头部前上方悬空及前方间隙、接触、回弹/尘及消散。正面蓄势裁切部分爪腕，侧面可见完整爪腕，普通游戏镜头未改。最终take-03-head-front，FIFO #355 14/14、#356构建成功。
- 扬声器回环复验：`rtk proxy uv run --python 3.11 --with PyAudioWPatch python Generated/Validation/dragon-shield-20261007/helpers/record_shield.py --player Generated/Acceptance/dragon-shield-20261007/PlayerHeadFront/SingleGunSlice.exe --output Generated/Acceptance/dragon-shield-20261007/<全新take> --mode gameplay --timeout 100`。只采集输出，不使用麦克风；正常速度最后一轮实际播放合成声。take-03-head-front/runtime-loopback.wav 与分析/源回执保留，听感由用户判断。

## 龙爪手掌与目标旁同步挥击（2026-10-07）

- 正式入口 `Builds/SingleGunSlice.exe`；积攒 4 元气后，在物理 → 龙势 → 龙爪确认合法目标。右手张开，目标身旁鳞掌/四骨爪同步蓄势、前下挥；0.62 秒命中，回拖爪痕/碎石/烟尘，约 3 秒清除。其他龙势保持当前定义。
- 源入口 `Unity/Assets/Game/Battle/DragonClawStrike.cs`、`DragonClawSkillVfx.cs`、`Skills/DragonClawPresentation.cs` 与唯一注册器；构建材质 `Unity/Assets/Resources/YuanQi/Battle/VFX/DragonClawStrike/`；原稿及哈希 `Reference/VFX/`。手指从当前 FBX bind pose 展开；只读结算提供目标/命中/反弹，不改规则/数值/音频。
- FIFO 定向测试：EditMode `DragonClawVfxAssetTests;PresentationAssetTests`，PlayMode `DragonClawSkillVfxTests;FireSkillVfxTests;SliceFlowTests`。覆盖同步/手指、第三席位、格挡/镜像/对空、世界固定、独立资源/随机数和取消无迟发命中。标准构建仍按下方 `validate.py build`。
- 可见 Player 复验 `-acceptanceCapture -dragonClawReview -acceptanceOutput <全新绝对目录>`。`Diagnostics/DragonClawAcceptance.cs` 经实际菜单/控制器捕获手掌、目标旁凝现、同步猛挥、拖尾/爪痕/烟尘、四爪侧背面、倒地/消散、双爪格挡、镜像和对空；退出 0、`DRAGON_CLAW_PASS` 后仍须查看所有 PNG 与 Player 日志。短动作以 0.3/0.4 倍时间采样，正式游戏正常速度。
- 专属证据 `Generated/Validation/dragon-claw-sync-20261007/` 与 `Generated/Acceptance/dragon-claw-sync-20261007/`；任务助手持久保存在 Validation 的 `helpers/`。

## 光明 LightNova 与击杀黑暗净化（2026-10-07）

- 正式入口 `Builds/SingleGunSlice.exe`；第 2 局在元素 → 初级元素选择光明（无需单选目标）。保留双手画圈手势，脚下法阵/光柱蓄力约 1.05 秒，金白双层光墙 360° 扩散到 26 米，约 5.75 秒结束。若规则判定黑暗被光明击杀，在光墙到达时播放黑暗球挣扎/裂光/碎裂净化/光点升空，随后原倒地；多个光明不重复生成净化。
- 源码：`Unity/Assets/Game/Battle/LightSkillVfx.cs`、`LightNova.cs`、`DarkOrb.cs`、`Skills/LightPresentation.cs`。只读净化快照经 `BattlePresentationPlayer` → `SkillPlaybackContext` 传递；领域规则不依赖特效。原稿/哈希在 `Reference/VFX/`，URP 模板在 `Resources/YuanQi/Battle/VFX/LightNova/`、`DarkOrb/`。
- FIFO 定向验证：EditMode `PresentationAssetTests;HolyVfxAssetTests`；PlayMode `LightSkillVfxTests;LightningSkillVfxTests;IceSkillVfxTests;ThunderboltSkillVfxTests;SliceFlowTests`，之后标准 `validate.py build`。取消释放生成材质/贴图/网格；法阵与净化球维持世界位置。未扫到的待净化实例随光明结束销毁，已触发的净化粒子可播完，避免视觉阻塞回合退出。
- 可见 Player：`-acceptanceCapture -lightReview -acceptanceOutput <新绝对目录>`，由 `Diagnostics/LightNovaAcceptance.cs` 捕获实际手势、法阵/光柱、双层光墙、黑暗裂纹/碎片/烟雾/光点、倒地、消散，以及无黑暗时无净化。读取 `result.txt`、退出码与全部 PNG；技术 PASS 之后仍须查看图片。
- 本任务独立 Player 与截图：`Generated/Acceptance/light-nova-purification-20261007/`；测试/构建证据：`Generated/Validation/light-nova-purification-20261007/`。黑暗 DarkBeam 的准备/使用两段为另一个任务，参见对应运行条目。


## 冰冻状态大冰块（2026-10-07）

- 正式入口 `Builds/SingleGunSlice.exe`：第 5 局寒冰命中后，规则 Frozen 的角色被半透明切角大冰块完整包裹，冰面有浅蓝霜边和稀疏裂纹；下一冰冻回合结束后清除。反弹冻结施法者、格挡无冰块，均沿用现有规则。
- 源码 `Unity/Assets/Game/Battle/FrozenFrostVfx.cs`、`FrozenIceBlock.shader`，构建引用 `Unity/Assets/Resources/YuanQi/Battle/VFX/FrozenIceBlock/IceBlock.mat`。状态入口仍是 `CombatantPresentation.SetFrozenFrost`；只有进入冻结时读取当前蒙皮尺寸，不修改模型或碰撞。
- 经下方 FIFO 队列运行 PlayMode `IceSkillVfxTests;SliceFlowTests`；检查包裹尺寸、双实例资源隔离、冻结持续/解冻、反弹、格挡、取消及席位移除。之后标准 `validate.py build` 并复制完整 Player。
- 实机参数 `-acceptanceCapture -iceReview -acceptanceOutput <全新绝对目录>`。`ice-block-front/side/back.png` 在冰刺消散后检查持续冰块三面；同时检查 `ice-target-frost.png`、`ice-frost-cleared.png`、反弹和格挡。PASS 之后仍须查看 PNG。专属证据 `Generated/Validation/frozen-ice-block-20261007/`、`Generated/Acceptance/frozen-ice-block-20261007/`。

## 霹雳抬手、合十与目标雷击（2026-10-07）

- 正式入口：`Builds/SingleGunSlice.exe`；现有规则每 5 局可选“元素 → 高级元素 → 霹雳”，确认合法目标。抬起双手并聚集蓝白雷光，约 0.94 秒合十后目标蓄电，0.35 秒后落雷；分叉闪电、电弧、碎屑与焦痕约 3.6 秒消散。
- 源码：`Unity/Assets/Game/Battle/ThunderboltSkillVfx.cs`、`Skills/ThunderboltPresentation.cs`、`LightningStrike.cs`；原稿/哈希见 `Reference/VFX/`；三个构建材质在 `Unity/Assets/Resources/YuanQi/Battle/VFX/LightningStrike/`。不修改角色资产或规则。格挡无地面爆散，对空仅动作；取消/离场释放生成资源。
- 定向检查：按本页 FIFO 队列运行 EditMode `PresentationAssetTests`、PlayMode `ThunderboltSkillVfxTests;IceSkillVfxTests;LightningSkillVfxTests;LightSkillVfxTests;SliceFlowTests`，之后标准 `validate.py build`。
- 实机复验：`-acceptanceCapture -thunderboltReview -acceptanceOutput <全新绝对目录>`；检查 `thunderbolt-hands-raised.png`、`thunderbolt-palms-joined.png`、`thunderbolt-overhead-lightning.png`，以及地面电弧/碎屑、焦痕、消散、格挡和对空。此诊断模式放慢时间以捕捉短闪光，正式游戏正常速度；PASS 后仍须查看截图。专属证据目录 `Generated/Acceptance/lightning-strike-thunderbolt-20261007/`。

## 烈焰手中投出 FireStrike（2026-10-07）

- 正式入口：`Builds/SingleGunSlice.exe`；第 6 局在元素 → 高级元素选择“烈焰”并确认目标。右手持有火球，约 0.68 秒蓄力/前挥后从手部释放，约 0.55 秒飞到目标胸口，展开原稿的爆炎、烟尘、余烬、双冲击环、焦痕和熔岩裂纹。默认尺度 0.5。
- 源入口：`Unity/Assets/Game/Battle/FireSkillVfx.cs`、`FireStrike.cs`、`Skills/FirePresentation.cs`，唯一注册器 `Skills/SkillPresentationRegistry.cs`。原稿/来源见 `Reference/VFX/`；URP 构建材质在 `Unity/Assets/Resources/YuanQi/Battle/VFX/FireStrike/`。
- 格挡让火球在目标前消散；镜像反弹送回施法者；对空向前飞行且不爆散。黑暗只反弹寒冰，烈焰对黑暗仍按原规则击杀。规则、数值及既有音效资源沿用；取消/退出销毁视觉实例及其生成资源。
- 定向检查：按下方 FIFO 规则运行 EditMode `-testFilter PresentationAssetTests`，PlayMode `-testFilter "FireSkillVfxTests;IceSkillVfxTests;LightSkillVfxTests;LightningSkillVfxTests;ThunderboltSkillVfxTests;SliceFlowTests"`，然后标准 `validate.py build`。
- 实机参数：`-acceptanceCapture -fireReview -acceptanceOutput <全新绝对目录>`。检查手中火球、抬手、出手、途中、命中爆散、反弹、格挡及对空截图，读取 `result.txt` 和 `flight.txt`。Diagnostics 的 `FireVfxAcceptance.cs` 仅通过显式参数启用；技术 PASS 后仍须查看实际截图。
- 本轮固定 Player：`Generated/Acceptance/fire-strike-20261007/Player/SingleGunSlice.exe`；take-01、10 张实际图及回执在同目录上层的 `take-01/`。验证记录 `Generated/Validation/fire-strike-20261007/evidence.json`，复验助手在 `helpers/`。#316 构建前后全项目摘要改变，精确源码对应未确认；结果对应保存的产物，不代表之后并发源码已验证。

## 寒冰抬手与头顶 FrostStrike（2026-10-07）

- 正式入口：`Builds/SingleGunSlice.exe`；寒冰按现有规则每 5 局可用，在元素 → 高级元素选择“寒冰”，确认合法目标。施法者约 0.68 秒抬手后，冰锥从目标上方坠落，落点展开三圈冰刺、冲击环、碎冰及冰裂纹，约 3.2 秒消散。
- 表现入口：`Unity/Assets/Game/Battle/IceSkillVfx.cs` 和 `Skills/IcePresentation.cs`；适配后的特效 `Game/Battle/FrostStrike.cs`。原脚本/哈希见 `Reference/VFX/`；四个构建材质模板在 `Unity/Assets/Resources/YuanQi/Battle/VFX/FrostStrike/`。尺度默认 0.5；不再使用旧的三枚手部飞行冰晶。
- 规则仍决定 Frozen、格挡及反弹：格挡不产生落地爆散；黑暗反弹在施法者头顶重新释放；对空只有抬手，取消/场景离开销毁生成资源。原音效选择保留。
- 定向检查：按下方 FIFO 规则运行 Unity EditMode `-testFilter PresentationAssetTests`，PlayMode `-testFilter "IceSkillVfxTests;LightSkillVfxTests;LightningSkillVfxTests;ThunderboltSkillVfxTests;SliceFlowTests"`；之后标准 `validate.py build`。
- 实机：`-acceptanceCapture -iceReview -acceptanceOutput <全新绝对目录>`。检查 `ice-hands-raised.png`、`ice-overhead-lance.png`、`ice-impact-spikes.png`，及霜层、解冻、反弹、格挡、对空截图；技术 PASS 后仍要看图。验收副本与结果保存在 `Generated/Acceptance/frost-strike-20261007/`。

## 跨项目角色制作 skill（2026-10-07）

- 个人调用：`$hunyuan3d-character-pipeline`，入口 `C:/Users/jacky/.codex/skills/hunyuan3d-character-pipeline/SKILL.md`；版本化源 `.agents/skills/hunyuan3d-character-pipeline/`。内容含完整角色流程、混元本机操作、蒙皮/动作精修、导出/验收及《元气》溯源案例。
- 在其他项目读取其当前规则/资产/引擎契约，再按技能执行。`assets/character-manifest.example.json` 为可配置生成输入；`scripts/generate_parts.py` 支持只读 `--probe`、无网络 `--plan` 和显式 `--generate --client-cache <任务目录>`。按 `--parts <name>` 每次生成一件并进入目标项目 Blender 绑定；助手只保存原始源，不自动产生骨架或修改引擎资产。
- 只读探测：`rtk proxy python -X utf8 .agents/skills/hunyuan3d-character-pipeline/scripts/generate_parts.py --probe http://127.0.0.1:8080`。核对公开 MV Tab、带纹理按钮、13 输入/5 输出，不证明推理成功。
- 离线回归：`rtk proxy python -X utf8 .agents/skills/hunyuan3d-character-pipeline/scripts/test_generate_parts.py`；可用 `CHARACTER_PIPELINE_TEST_CACHE` 指定任务专属缓存父目录。16 项测试使用模拟服务/GLB，不启动 GPU、Blender 或 Unity。
- 技能校验：`rtk proxy python -X utf8 C:/Users/jacky/.codex/skills/.system/skill-creator/scripts/quick_validate.py .agents/skills/hunyuan3d-character-pipeline`。维护后同步同名个人副本，排除 `__pycache__` 和临时产物，再核对文件哈希。
- 本次只提取已完成流程，当前角色制作/导出仍按下方原入口。其他项目建立自身比例/骨架/导出器；原模型/动作/模型权重未随技能打包。

## 零 v07 分件建模与骨架（2026-10-05）

- 当前下半脸已独立用混元重新生成（2026-10-07），源及小四视图在 `Blender/Characters/ZeroModular_v07/Parts/lower_face/`，提示词/裁切/参数/绑定/装配回执均保留。标准启动器 `D:/tool/hunyuan3d/启动多视图.bat`，本次真实 MV 纹理生成使用 8080、steps=8、octree=384、seed=100707；任务结束后关闭自建服务。
- 下半脸裁图/生成使用随附 Python：`rtk proxy "D:/tool/hunyuan3d/Hunyuan3D2_WinPortable/python_standalone/python.exe" -X utf8 Tools/BlenderAutomation/prepare_zero_modular_views.py lower_face`；同一 Python 运行 `Tools/BlenderAutomation/generate_zero_lower_face.py --cache Generated/Tasks/<任务专属目录>`。每件完成立即绑定；已有生成回执拒绝覆盖，重新生成须另存版本并更新消费入口。
- `zero_lower_face.py` 将新生成的外层嘴唇/脸颊/下颌/下巴表面转接到连续头部网格，继承法线并烘焙同名头部贴图；原有完整构建及 `zero_modular_proportions.py` 修订入口会自动采用，标记防叠加。后续仍按下方游戏导出/Prefab 刷新验证；当前制作版 29 网格、255100 三角面、52 骨。原五件生成源保留；新片段后部贴图伪影不进入角色后颈。
- 当前下半脸实机验收入口：`Generated/Acceptance/zero-lower-face/Player/SingleGunSlice.exe`，`-acceptanceCapture -headReview` 保存世界/战斗常态、抬低头和左右转头。正式入口仍为 `Builds/SingleGunSlice.exe`。记录 `WorkLogs/2026-10-07-03-zero-lower-face-regeneration.md`，证据 `Generated/Validation/zero-lower-face/`；此前 chin-only 记录是历史版本。

- 制作入口：`Blender/Characters/ZeroModular_v07/ZeroModular_v07.blend`；游戏派生源为 `ZeroModular_v07_Game.blend`。当前正式游戏使用 v07，保留稳定入口 `Unity/Assets/Art/Characters/ZeroV04Game.fbx`、`ZeroV04Visual.prefab` 与控制器 GUID；文件名中的 v04 是兼容名称。
- 完整四视图在 `References/`；五个部件的小四视图、20 张独立输入、原始混元模型和生成时绑定的 `rigged.glb` 在 `Parts/`。来源及提示词见 `PROMPTS.md`，实际参数在每件 `HunyuanSource/generation.json`。
- 裁图：`rtk proxy python -X utf8 Tools/BlenderAutomation/prepare_zero_modular_views.py head torso pants forearm boot`。分件生成：`rtk proxy python -u -X utf8 Tools/BlenderAutomation/generate_zero_modular.py --url http://127.0.0.1:8081`，需先启动已加载贴图的 MV 服务；每件生成后立即运行 Blender 绑定，已有回执会保留。本轮 8080 是其他服务，使用独立 8081，结束后关闭。
- 只拼接/绑定/预览：`rtk proxy "C:/Program Files/Blender Foundation/Blender 5.2/blender.exe" --background --factory-startup --python-exit-code 1 --python Tools/BlenderAutomation/build_zero_modular.py -- --final --render`。重建会更新本 v07 制作文件，先保存人工修改；不需要重新生成混元。
- 核验：同样 Blender 命令将脚本换成 `Tools/BlenderAutomation/verify_zero_modular.py`，不带末尾参数；成功输出 `ZERO_MODULAR_VERIFY_PASS` 并写 `verification.json`。覆盖连续手部拓扑、权重、七动作姿态、全帧腕部轴线与 FBX/GLB 回读。实际观察 `Review/` 的四面、整体和三张 `hand-*.png`；技术通过不等于最终美术验收。
- 手部由 `Tools/BlenderAutomation/zero_modular_hands.py` 重建，掌指为连续网格。游戏导出在保留 52 骨名称/层级的基础上补齐 14 动作，统一待机与持枪姿势参考，按新掌心位置重算拔枪接触。游戏靴套由原运行时组件提供，导出移除制作版重复靴套；腰刀名称维持收放契约。
- 静止比例修订在同一构建脚本中：掌指和指骨同步增宽增厚，上臂衣袖/小臂增粗，整臂内收 8° 后烘焙网格与骨架新静止姿势；原四视图和混元源文件保留。检查 `Review/arm-rest-front.png`、`arm-rest-back.png` 与整身四面，不能只改手骨旋转或仅缩放网格而留下旧绑定矩阵。衣摆与袖子的权重分区独立，护臂上端收进袖口。
- 裤装下腿向外拟合至胫骨/靴筒中心，最大偏移 35 mm、向大腿渐变；靴子保持踝骨定位。`Review/boots-front.png`、`boots-back.png` 检查静止接缝，核验要求裤脚/靴筒中心差小于 8 mm、鞋底高度小于 1 mm；动画仍需 Player 走跑跳采样。
- 腋下图生桥接面已沿袖缝分成三个封口表面岛，保留一个 torso 对象及原外部 UV；`SleeveRegion` 决定衣身/左右袖的权重，深色 `Zero07_SleeveLining` 材质覆盖内侧封口。重建后必须看 `Review/arms-raised-front.png` 与 `arms-raised-side.png`，只看静止图或仅调权重不能验证这类拉伸问题。
- 更新游戏 FBX：使用上述 Blender 命令，将脚本改为 `Tools/BlenderAutomation/export_zero_modular_game.py`，不传末尾参数。然后按 Unity 队列运行 `YuanQi3D.Editor.YuanQi3DSliceScaffold.RefreshZeroVisual`，只更新共享角色 Prefab、URP 材质和控制器，保留场景；之后标准 `validate.py build` 更新 `Builds/SingleGunSlice.exe`。旧 `build_zero_v04_game_character.py` 仅用于历史模型重建，不再作为当前角色发布入口。
- 定向检查：EditMode `PresentationAssetTests`；PlayMode `SliceFlowTests;GunSelectionTests;AdventureWeaponHandlingTests;JumpLocomotionTests;LightSkillVfxTests;LightningSkillVfxTests`。Player 使用 `-acceptanceCapture` 配合 `-walkReview`、`-jumpReview` 或 `-aimPoseReview` 分别记录走跑、跳跃和实机握枪近景。近景中手部不能被动画导入边界裁掉，因此共享 Prefab 的 SkinnedMeshRenderer 开启 `updateWhenOffscreen`。
- 当前接入与精修验收记录：`WorkLogs/2026-10-06-01-zero-v07-integration.md`；最终资产 9/9、动作 64/64，正式 Player 走跑/跳跃及握枪近景证据在 `Generated/Acceptance/zero-v07-integrated-{walk,jump,aim}/`，本地汇总 `Generated/Validation/zero-v07-integration/integration-evidence.json`。
- 常态手臂间隙由 `Tools/BlenderAutomation/zero_modular_pose.py` 修正 `Idle` 动作；完整重建会自动调用。只更新现有制作版待机时，用上面的 Blender 命令将脚本换成该文件，再运行当前游戏导出器、刷新 Prefab 和构建。修正相对旧动画向外打开 18°，实际待机上臂外展约 6–10°，保留呼吸循环。看 `Review/idle-front.png` 和实机待机，静止绑定四视图不能代替动作检查。
- 颈部比例由 `Tools/BlenderAutomation/zero_modular_proportions.py` 缩短 25 mm，Neck 静止长度 60 mm，Head 和游戏 FaceForward 同步；完整重建自动应用，单独执行重复运行不叠加。看 `Review/neck-{front,side,down,up,turn}.png`。运行时 `Common/HeadLookPose.cs` 的低头上限 25° 适配高领；头部回归在 `HeadLookTests`，Player 用 `-acceptanceCapture -headReview -acceptanceOutput <绝对目录>` 采样世界/战斗中常态、抬头、低头、左右转头，再用 `-aimPoseReview` 检查持枪。诊断现支持 v07 的头/衣领，所有模型输出仍经原 Prefab/GUID 接入。
- 下巴局部轮廓与蒙皮由 `Tools/BlenderAutomation/zero_modular_face.py` 修订，完整构建及现有比例入口在缩短脖子后调用；重复运行不叠加。下巴尖上移约 7.3 mm、局部收回圆润，稀疏下颌/喉部细分，保留上部五官坐标/UV/原法线；下颌随 Head，喉部渐变至 Neck。看 `Review/chin-{front,side,threequarter}.png` 及 `neck-*.png`。制作核验新增五种头部姿态的刚性下颌检查；游戏继续按同一 FBX → Prefab 刷新 → 资产/HeadLookTests → 构建 → `-headReview` 实机验收流程。当前结果见 `WorkLogs/2026-10-07-01-zero-chin-refinement.md`，正式 Player 与独立验收副本均已更新。

## 海崖训练场与环形竞技庭院（2026-09-28）

- 正式入口：Builds/SingleGunSlice.exe → 主房间人机门进入海崖对战；联网模式门靠近按 E 并走入，只进入离线庭院场景预览。
- 预览操作：WASD 移动、Shift 跑、Space 跳、鼠标环视、滚轮缩放、Tab 切换海崖/庭院、B 返回主房间、Esc 释放鼠标。当前没有在线对战功能。
- 概念图与提示词：Design/Arenas/；四视图、混元永久 GLB、Blender 模型与重建说明：Blender/Environment/Arenas/README.md。Unity 资产：Unity/Assets/Art/Environment/Arenas/；场景：Assets/Scenes/SeaCliffArena.unity、RingCourtyard.unity，海崖 Prefab 同时用于 BattlePrototype。
- 场景生成：按本页 Unity FIFO 规则运行 Unity -batchmode -quit -projectPath Unity -executeMethod YuanQi3D.Editor.ArenaEnvironmentBuilder.Build -logFile <绝对日志路径>。会重建两场景及环境资产、更新主房间预览门和人机环境；手工编辑前先保存版本。只核验用同类入口 ArenaEnvironmentBuilder.Verify。之后沿用标准 validate.py build。
- 预览代码：Game/Flow/ArenaSceneExplorer.cs；定向 PlayMode -testFilter ArenaSceneTests;MainRoomDoorTests（shell 中作为一个带引号参数）。显式 Player 验收：-arenaReview <新的绝对输出目录>，成功写 result.txt 的 ARENA_PLAYER_PASS；截图必须另行查看。最终本地证据 Generated/Acceptance/arena-v2/，独立完整 Player 在其 Player/ 下。
- 当前首版保留概念图主要构图，远景地形/植被简化、旗帜静态。不要把无联网的场景预览描述为在线功能完成。


## 统一死亡钟声（2026-10-06）

- 正式入口仍为 `Builds/SingleGunSlice.exe`。回合战斗及海滩冒险中的敌我角色在 `Hit → Defeat` 转换时播放原 `PlayerDeath.mp3` 钟声，每个角色每次死亡仅播放一次；复活重置，取消/禁用停止。
- 统一入口：`Unity/Assets/Game/Battle/CombatantPresentation.cs`，提供 `DeathAudioPlayed` 与真实时间的 `DeathAudioRemaining`。`BattlePresentationPlayer.cs` 观察死亡音频事件并等待尾音，兼容多人演出；`Game/Flow/AdventureCombatController.cs` 重生等待钟声完成。资源沿用 `Unity/Assets/Resources/YuanQi/Battle/Audio/Resolution/PlayerDeath.mp3`。
- 定向 PlayMode：按下文 Unity 队列运行 `-testFilter "GeneratedAudioPlaybackTests;SliceFlowTests;AdventureAudioTests;AdventureWeaponHandlingTests;LightSkillVfxTests;TrapSkillVfxTests;LightningSkillVfxTests"`，读取测试 XML。覆盖独立/技能/多人/反弹致死、一次死亡去重、取消不迟发、守卫复活及结算等待。
- 实机流程：`Builds/SingleGunSlice.exe -adventureCombatReview <全新绝对输出目录> -screen-width 1280 -screen-height 720 -screen-fullscreen 0`。成功应有 `DEATH_BELL_PLAYER_PASS` 与 `ADVENTURE_COMBAT_PLAYER_PASS`，输出 `death-audio.csv` 记录钟声资源、开始时间和时长，并检查重生未截断。系统扬声器回环用于核对实际音频输出；自动流程通过不代表真人音色审美认可。

## 守卫枪声与走跑脚步（2026-09-28）

- 正式入口为 `Builds/SingleGunSlice.exe`：主房间、选档大厅及世界/海滩的主角走跑有脚步；冒险守卫巡逻/追击有脚步，实际三连发逐发播放守卫枪声。左右短音交替，跑步更响；空中、阻挡、传送、暂停、死亡/禁用不产生补播。当前为通用鞋底声音，没有地表材质区分。
- 音频组件：`Unity/Assets/Game/Audio/FootstepAudio.cs` 消费实际位移与接地；`GunshotAudio.cs` 管理守卫枪声及 8～180 米的平滑距离曲线，24～60 米保留明显音量。主角原枪声与经典回合音频保留。接线在 `AdventureGuard.cs`、`WorldPrototypeController.cs`、`MainRoomModeController.cs`；`RoomLocomotion.Grounded` 只提供接地状态。
- 成品/来源：`Unity/Assets/Resources/Audio/Locomotion/` 下三段 WAV、旁文件及 `.meta`。制作：`rtk proxy python -X utf8 Tools/AudioPipeline/build_locomotion_audio.py`；配方 `Tools/AudioPipeline/foley-recipes.json`，由现有枪声加工和原创脚步分层合成，不依赖模型权重。详见 `Tools/AudioPipeline/README.md` 与 `Game/Audio/PROVENANCE.md`。
- 定向 PlayMode：通过下文 Unity 队列运行 `-testFilter AdventureAudioTests`。完整验证/构建仍沿用标准命令。实际 Player 验证参数为 `-locomotionAudioReview <全新绝对输出目录>`，输出真实输入脚步与 8/24/60/120 米守卫射击事件；该距离对照采用显式隔离夹具。
- 同时录音：`rtk proxy uv run --python 3.11 --with PyAudioWPatch python Tools/AudioPipeline/record_player.py --player Builds/SingleGunSlice.exe --mode locomotion --output Generated/Acceptance/locomotion-audio-new`。仅采集扬声器回环，不开麦克风；检查 `result.txt`、`audio-events.csv`、`world-motion.csv`、`world-walk.png` 和 `runtime-loopback.wav`。输入阶段按实际模拟时间累计，避免加载卡顿提前消耗移动区间；总超时仍用真实时间。流程 PASS 与录音非静音不等于真人听感通过；来源 `listening` 保持 pending。系统回环也可能包含其他程序的声音，距离测量须检查背景污染。共享 Builds 正在被其他任务更新时，应在同一队列内构建后复制独立 Player 再检查。
- 隔离诊断构建：通过 Unity 队列执行 `-quit -executeMethod YuanQi3D.Editor.AudioReviewBuild.Build -audioReviewBuildOutput <Generated/Acceptance 下全新绝对目录>`，仅包含 Bootstrap/MainRoom/WorldPrototype，不修改共享 Builds 或 EditorBuildSettings；用于其他场景尚未完成时的声音专项检查，不能替代完整游戏构建。

## 轻量 HUD 与无黑框约定（2026-09-28）

- 正式入口仍为 `Builds/SingleGunSlice.exe`。海滩左上显示地名/目标；左下生命、五段元气槽及恢复储备；右下射击资源和刀次数；底部中央为两行剧情字幕。章节在探索 5 秒后收起，地名字号缩小。
- 按住 **H** 查看移动与冒险操作，松开收起。**E** 按原规则优先小船补给，离船后继续/读完/重读剧情；读完后字幕隐藏，**B** 返回失败仍重新显示错误。靠船/瞄准提示优先，普通操作提示在阅读剧情时收起。
- 外观入口：`Unity/Assets/Game/Common/SliceUi.cs` 的 `HudGroup/HudLabel/HudRule/FadeHud`。HUD 容器无底图，字形轻描边/阴影保障对比度；禁止大面积黑色或近黑矩形底板，见 `AGENTS.md`。开场遮幅、选档提示、回合 HUD、启动页也移除了深色底板。
- 场景接线：`Game/World/WorldPrototypeController.cs`（地名/按住 H 帮助）、`BeachAdventure.cs`（字幕与错误）、`BeachArrivalSequence.cs`（开场字幕）；`Game/Flow/AdventureHud.cs`（资源快照视图）、`AdventureCombatController.cs`（传入剧情可见性、帮助内容及目标）。不改变存档格式或战斗资源规则。
- 实机界面检查：构建后运行 `Builds/SingleGunSlice.exe -adventureCombatReview <全新绝对输出目录> -hudReview -screen-width 1600 -screen-height 900 -screen-fullscreen 0`。诊断只用内存会话，检查 H 显隐、E 翻页/隐藏、保存失败提示、资源消耗/切换及大面积深色 Image；保存剧情/帮助/探索截图，并切换 1280×720、1600×1200、1920×1080。退出 0、`AIRY_HUD_PLAYER_PASS` 与 result.txt 仅证明流程检查；必须另看截图确认布局和文字。
- 开场/跳过检查使用原 `-adventureReview <全新绝对输出目录>`；原地回合等整合检查使用不带 `-hudReview` 的 `-adventureCombatReview`。Unity 批处理仍通过下文队列；相关 PlayMode 筛选为 `BeachAdventureTests;SliceFlowTests;AdventureSpatialTests`。

## 下载跳跃动画（2026-09-27）

- 同一 Quaternius FBX 的 `Jump_Start`、`Jump_Loop`、`Jump_Land` 分别导出为 `JumpStart`、`JumpLoop`、`JumpLand`，保留完整关键帧；使用与走跑相同的参考骨架校准和固定鞋底高度适配。Root 不移动，房间和世界的原物理跳跃负责高度与碰撞。
- `RoomLocomotion` 和 `WorldPrototypeController` 向 Animator 写入 `Grounded`/`VerticalSpeed`。Editor 的 `RefreshZeroLocomotion` 现也同步 FBX 片段导入，建立三段跳跃及走跑恢复；起跳/落地各播放 0.24 秒，空中循环自然速度。战斗暂停控制时清除探索用的空中参数，恢复后按实际物理状态继续。
- 起跳入口从 Idle/Walk/Run/JumpLand 使用 0.16 秒固定混合，缓和下载 `Jump_Start` 首帧蹲伏与原姿势之间的跳变；原地触地和空中循环转场沿用原时长。生成定义在 `Unity/Assets/Editor/YuanQi3DSliceScaffold.cs`，正式控制器为 `Unity/Assets/Art/Characters/ZeroV04Game.controller`。`JumpLocomotionTests.TakeoffBlendsFromIdleWalkAndRun` 以 60 Hz 检查持续混合及骨盆单帧位移，并与原跳跃/走跑/武器交接测试一起运行。
- 落地时实际 `MoveSpeed > 0.1`，直接用 0.08 秒混合回 Walk/Run，不播放双脚站定的 JumpLand；停下才播放完整落地片段。落地恢复中开始移动也可立即转回步态。`MovingLandingReturnsToWalkOrRunWithoutPlantedRecovery` 验证 JumpStart/JumpLoop/JumpLand 三种来源在接地且持续移动时 100 ms 内恢复走跑；三种 Player 采样同时检查站立落地和移动落地。
- 离地上升立即进入起跳；从走跑掉下平台时，下降速度低于 -1 m/s 才进入空中循环，避免 CharacterController 首帧尚未建立地面接触时的微小重力误播落地。物理运动本身不使用该视觉阈值。
- 生成与队列命令沿用下节。`test_source_locomotion.py` 同时对照三段跳跃的逐帧骨骼方向和静止 Root；`JumpLocomotionTests` 验证房间/世界/较高平台、再次跳跃、落地跑步和世界暂停交接。
- 游戏内采样：`Builds/SingleGunSlice.exe -acceptanceCapture -jumpReview -acceptanceOutput <绝对输出目录>`。从 WorldPrototype 分别注入站立、走路、跑步中的真实 Space 输入，固定 60 Hz 模拟，输出 `jump-live-000.png`、`walk-jump-live-000.png`、`run-jump-live-000.png` 等各 90 张连续帧及对应 `*-timing.csv`。预览视频按 60 fps 合成；CSV 在 Animator/LateUpdate 和截图后读取混合状态及骨盆高度，与渲染画面一致。需要查看连续图像，不能仅凭 PASS 判断视觉质量；共享 Builds 有其他构建时，先在同一 Unity 队列中复制独立 Player 再采样。

## 完整来源走跑动画（2026-09-27）

- 来源：`Blender/ThirdParty/Quaternius/UAL1_Standard.fbx`；转换：`Tools/BlenderAutomation/quaternius_retarget.py`；历史动作参考：`Blender/Characters/ZeroV04Game.blend`。当前正式 FBX 保留同名路径，由上文 v07 导出器生成。走跑保留来源身体动作，腕指适配 v07；战斗专用动作仍沿用既有实现。
- 重建：`rtk proxy "C:/Program Files/Blender Foundation/Blender 5.2/blender.exe" --background --factory-startup --python-exit-code 1 --python Tools/BlenderAutomation/build_zero_v04_game_character.py`。完整模型回归将末尾脚本换成 `test_zero_v04_game_character.py`；单独对照已保存动作使用 `test_retargeted_locomotion.py`（含原始 FBX 逐帧对照和步频标定检查）。
- 重建后按 Unity 队列调用 `YuanQi3D.Editor.YuanQi3DSliceScaffold.RefreshZeroLocomotion` 更新 Animator；该入口只更新主角控制器，不重建场景。然后按下文执行 `validate.py test` 和 `build`。播放倍率使用实测支撑脚每周期行程 1.114/2.705 m；修改重定向或模型比例需重新标定，不能沿用旧自制步态的 0.8/1.8 m。
- Blender 多角度：`render_zero_motion.py -- --walk-review --gait-review --unarmed --front --output <目录>`；背面将 `--front` 换为 `--rear`。Player 连续播放：`SingleGunSlice.exe -acceptanceCapture -walkReview -acceptanceOutput <绝对输出目录>`，输出走跑连续帧、时序 CSV 和多面关键帧；默认入口还包含世界移动与战斗返回验证。实际结果见最新 WorkLog，不把图像采样或技术通过当作真人手感验收。

## 拔枪交接与落地相机回归（2026-09-27）

- 源码：`Unity/Assets/Game/Battle/CombatantPresentation.cs` 的 `CockGun` 保持瞄准权重；`Unity/Assets/Game/World/WorldPrototypeController.cs` 的 `UpdateCamera` 同步平滑相机/注视点高度。
- 按下方 Unity 队列运行 PlayMode，参数 `-testFilter "AdventureWeaponHandlingTests;GunSelectionTests;JumpLocomotionTests"`。覆盖持续右键只拔一次、拉栓后不下沉、原选枪/取消/攻击行为、主房间与世界落地、更高平台高度跟随。武器高度在 LateUpdate 后取最终姿态，不用协程中的临时骨骼值判定可见跳变。
- 构建后运行正式 Player 的 `-adventureCombatReview <全新绝对输出目录>`。原冒险验收新增海滩实际跳跃与拉栓交接逐帧检查，日志应有 `LANDING_STABILITY_PASS`、`GUN_HANDOFF_PASS` 及总验收 PASS；新增 `landing-stable.png`、`handling-08a-first-ready.png`。检查图像与真实操作，不用单张截图证明动态稳定。

## 冒险三扇存档门（2026-09-27）

- 正式入口：`Builds/SingleGunSlice.exe` → 主房间冒险门 → 三门选档大厅。从左到右为存档 1、2、3；靠近按 E 开门并走入，空槽新建，已有槽继续，B 返回主房间。
- 探索每 10 秒真实时间自动保存；补给、重生、回合退出、返回房间、失焦及正常退出时保存稳定状态。开场、死亡演出和未完成回合不写入中间状态。继续有效存档跳过划船开场。异常终止最多丢失最近一次保存后的进度。返回时保存失败会留在海滩并显示提示，可修复存储问题后按 B 重试。
- 默认位置：`Application.persistentDataPath/Adventure3D/beach-slot-{1,2,3}-v1.json`，`.bak` 为上一份成功保存。损坏、格式不匹配或未来版本拒绝进入并保留原文件，其他槽可继续使用。当前没有覆盖/删除存档按钮。
- 参考旧项目三槽和原子写入机制，使用独立 3D 格式；没有导入旧版节点地图存档。死亡继续采用现有海滩重生规则。
- 存储与快照：`Unity/Assets/Game/Adventure/AdventureSaveStore.cs`；场景组合：`Game/Flow/AdventureSaveRoom.cs`、`AdventureCombatController.cs`；生成器：`Unity/Assets/Editor/AdventureSaveRoomBuilder.cs`；场景：`Unity/Assets/Scenes/AdventureSaveRoom.unity`。已有房间仅复用，不改主房间美术。新检出已有场景，缺失时构建入口会创建；手动创建同样通过 Unity 队列调用 `YuanQi3D.Editor.AdventureSaveRoomBuilder.Create`。
- 定向 EditMode：`-testFilter AdventureSaveTests`。完整测试/构建沿用下方队列命令。可见跨进程验收：先运行 Player 参数 `-adventureSaveReview <绝对截图目录> write -adventureSaveDirectory <全新临时目录>`，退出后以相同目录和 `read` 再运行；成功分别写 `result-write.txt`、`result-read.txt`，记录 `ADVENTURE_SAVE_PLAYER_PASS`。write 会故意损坏临时槽 3，必须使用全新测试目录，不能指向玩家存档。
- 本次方案与边界：`Design/ADVENTURE_SAVES.md`；实际验证结果见最新 HANDOFF/WorkLog。开场验收 `-adventureReview` 经过选档大厅后使用内存会话检查划船；持久化三门入口使用新验收；`-adventureCombatReview` 仍可直接检查海滩战斗。

## 海滩冒险战斗（2026-09-28）

- 正式入口仍为 `Builds/SingleGunSlice.exe` → 主房间冒险门 → 偷渡海滩。首次检出或更新场景生成代码后，用下文 Unity 队列调用 `YuanQi3D.Editor.YuanQi3DSliceScaffold.PrepareBeachAdventure`，再执行 `validate.py build`。不要运行独立海滩展示程序来验收战斗。
- F 拔/收刀，左键攻击；按住右键拔枪并进入死神之眼，松开恢复时间；R 切换子弹/元气射击。V 冻结并环视收集敌人，在原位置进入回合。回合沿用全息卡、左键选目标、右键确认，Q 取消；未锁定行动时 V 返回探索。靠近小船按 E 补给，B 返回房间。敌人压力下死亡会重置本次海滩。
- 当前元气初始/容量 5，恢复储备 5；探索中每 10 秒游戏时间转入 1 点，回合内的元气招式不消耗储备。实体弹药 6、刀 1 次只用于即时战斗。通过三门选档进入时持久化进度；直接加载海滩的诊断入口保留原内存会话。
- 规则与解耦约定：`Design/ADVENTURE_COMBAT_2026-09-28.md`。独立运行时：`Unity/Assets/Game/Adventure/`；场景组合入口：`Game/Flow/AdventureCombatController.cs`；HUD：`Game/Flow/AdventureHud.cs`；生成接线：`StowawayBeach/Editor/BeachLevelBuilder.cs`。世界控制器不依赖冒险模块，经典对战通过可选配置支持元气容量和原地名单。
- 定向测试：队列内 Unity `-runTests -testPlatform EditMode -testFilter Adventure` 与 `PlayMode`，必须读取 `-testResults` XML。完整验证沿用下文命令；音频管线时长失败已于 2026-09-27 修复，独立验证入口见下节。
- 实际 Player 验收参数：`-adventureCombatReview <绝对输出目录>`。成功为 `result.txt` 中 PASS 与日志 `ADVENTURE_COMBAT_PLAYER_PASS`；输出资源、刀、慢动作、环视、原地回合、蓄气、返回、死亡等截图。验收明确使用临时角色摆放进入港口测试距离，不替代海滩完整路线或真人手感验收。
- 最新验证结果见 HANDOFF 与最新 WorkLog；此处只记录入口和操作，不以命令存在表示验收通过。

## 冒险拔收武器动画

- F 播放双刀拔出/入鞘；从刀切枪先收刀，再拔枪、拉栓。右键拔枪完成后进入死神之眼，拉栓完成可射击，松开恢复时间并收枪。准备期间不响应攻击，不消耗资源。
- 源码：`Unity/Assets/Game/Adventure/AdventureWeapons.cs` 管理输入与顺序；`Game/Battle/CombatantPresentation.cs` 复用 GunDraw/拉栓/收枪，`Game/Battle/BladeHandlingPose.cs` 按实际刀鞘求解手臂拔收动作。现有模型和动画资产直接复用，无须重建 Blender。
- 按 Unity 队列运行 PlayMode `-testFilter "AdventureWeaponHandlingTests;GunSelectionTests"`，读取结果 XML；修改后执行 `validate.py build`。`-adventureCombatReview <绝对目录>` 输出 `handling-01` 至 `handling-09` 动作阶段图，并验证射击门控与松键收枪。

## 音频循环时长回归（2026-09-27）

- 处理入口：`Tools/AudioPipeline/ffmpeg_audio.py` 的 `mix_layers`；管线命令入口与素材目录见 `Tools/AudioPipeline/README.md`。
- 在仓库根运行 `rtk proxy python -X utf8 -m unittest discover -s Tools/AudioPipeline -p 'test_*.py' -v`。本次当前 PATH 的 Python 与 FFmpeg 可用；其他环境按下文使用捆绑 Python 或设置 `YUANQI_FFMPEG`。
- 循环输出长度为最长延时层的混音长度减去一次交叉淡化长度，淡化长度舍入到 44.1 kHz 采样点。测试覆盖 mono/stereo、零淡化、整数/非整数采样点长度及接缝混合采样。
- 本次 14/14 通过；未重混已有候选、重新导入声音或重建 Player。已有成品若需采用修复，应按音频 README 执行 mix/review/import，再试听并重新构建。

## 元初地形切片（遗留工作检查，2026-09-27）

- 场景：`Unity/Assets/Scenes/YuanChuTerrainSlice.unity`；可编辑地形、输入与桥梁 FBX：`Unity/Assets/Art/Terrain/YuanChuSlice/`。这是独立原型，不是已验收的正式关卡。
- 输入生成：`rtk proxy C:/Users/jacky/miniconda3/envs/face_servo/python.exe Tools/TerrainLayout/build_slice.py`；读取 `Design/TerrainLayout/` 的布局和蒙版，覆盖派生高度、权重与 JSON，执行前保存现有输入。
- 桥梁源文件：`Blender/Environment/PortBridgeModule.blend`；重建脚本 `Tools/BlenderAutomation/build_port_bridge_module.py`，用 Blender background 模式执行会覆盖 Blend/FBX。
- Unity 入口：`YuanQi3D.Editor.YuanChuTerrainSliceBuilder.ValidateScene`；按下文队列执行 Unity batchmode。`Create` 拒绝覆盖已有场景/地形；`BuildPreviewPlayer` 输出 `Builds/TerrainPreview/YuanChuTerrainPreview.exe`，本次未执行该预览构建。
- 本次检查：队列 #163 验证 257×257、四层、九段桥梁及 M01–M03 高度；日志 `Generated/Validation/terrain-submit-check.log`。两条路线实走、桥梁接缝、山体镜头遮挡和战斗返回仍待专项验收。

## 第一关港口守卫模型（2026-09-27）

- 模型与四视图：`Blender/Characters/PortGuard/`，包含可编辑 `PortGuard.blend`、便携 `PortGuard.glb`、原始混元 GLB、提示词和参数。完整命令与限制见该目录 `README.md`。
- Unity：`Unity/Assets/Art/Characters/PortGuard/PortGuard.prefab`；在 Unity 打开同目录 `PortGuardPreview.unity` 预览。Prefab 含 52 骨 Generic Rig，并复用现有 `ZeroV04Game.controller` 的 Idle/Walk；正式冒险场景生成时附加感知、追击、射击和回合适配，独立资产预览仍只展示模型。
- Blender 重建：`rtk proxy 'C:/Program Files/Blender Foundation/Blender 5.2/blender.exe' --background --factory-startup --python-exit-code 1 --python Tools/BlenderAutomation/build_port_guard.py`。覆盖派生模型前先保留手工改动版本。
- Unity 检查：从仓库根按下文队列规则，将 Unity 命令设置为 `Unity.exe -batchmode -quit -projectPath Unity -executeMethod YuanQi.PortGuard.Editor.PortGuardAssetBuilder.Build -logFile <绝对日志路径>`。它重建本资产的材质/Prefab/预览场景，验证骨架路径与现有 Walk 曲线，并输出四面和两帧 Walk 的 URP 图片。
- 检查结果：`Generated/Validation/port-guard/report.json`、`unity/result.txt`、`unity/*.png`；最终导入日志 `unity-final.log`。14,998 面、约 1.8 米、52 骨、单 BaseColor。运行 `rtk proxy C:/Users/jacky/.cache/codex-runtimes/codex-primary-runtime/dependencies/python/python.exe Tools/BlenderAutomation/verify_port_guard_rig.py` 检查两帧 Walk 蒙皮覆盖范围。
- 港湾巡逻：`Unity/Assets/StowawayBeach/Runtime/PortGuardPatrol.cs`；`BeachLevelBuilder` 在货运码头生成六点闭环路线。重建独立海滩后须再次调用 `PrepareBeachAdventure`，再构建主程序。

## 偷渡海滩冒险与划船开场（2026-09-27）

- 正式入口：`Builds/SingleGunSlice.exe` → 进入游戏 → 主房间右侧冒险门，靠近按 E 后走入。海滩复用原世界走/跑/跳与自由视角；E 阅读，B 返回主房间。
- 划船靠岸和登岸约 22 秒，连续按住 Space 1.2 秒跳过，有进度条；松手清零，结束后松开再按恢复跳跃。新存档播放，已有有效位置的存档继续时跳过；持久化进度见本页三扇存档门一节。
- 接入生成：按下文 Unity 队列方式调用 `YuanQi3D.Editor.YuanQi3DSliceScaffold.PrepareBeachAdventure`，然后标准 `validate.py build`。新检出或重建独立海滩后先生成；冒险场景为 `Unity/Assets/StowawayBeach/Generated/StowawayBeachAdventure.unity`。
- 源码：`Game/World/BeachArrivalSequence.cs`、`BeachAdventure.cs`、原 `WorldPrototypeController.cs`；导航 `Game/Sessions/AdventureNavigation.cs`；主房间显式门绑定由 `Editor/MainRoomBindingMigration.cs` 更新。完整命令与边界见 `Tools/StowawayBeach/README.md`、`Design/BEACH_ADVENTURE_INTEGRATION.md`。
- 实机验收参数：`-adventureReview <绝对输出目录>`，检查 `result.txt`、`BEACH_ADVENTURE_PLAYER_PASS` 和开场/跳过/走跑/返回截图。

## 偷渡海滩独立环境关卡（2026-09-27）

- 查看：`Builds/StowawayBeach/StowawayBeach.exe`；Unity 场景：`Unity/Assets/StowawayBeach/Generated/StowawayBeach.unity`。WASD、右键转向、Shift 跑步、空格跳跃；E 阅读，Tab 飞行，Q/E 升降，R 回登陆点。
- 源模型与四视图：`Blender/Environment/StowawayBeach/`；工具与完整重建/验证命令：`Tools/StowawayBeach/README.md`；输入：`Unity/Assets/StowawayBeach/Inputs/`；生成入口：`BeachLevelBuilder.Build`。
- 通过项目内固定的 earth-builder Editor 适配版本生成；原工具只读。烘焙场景不提交，首次检出后用 `YuanQi3D > Stowaway Beach > Generate Level` 生成，重建替换本关 Generated 目录。永久编辑写回源文件。
- 专用 Player 的 `-beachReview <绝对输出目录>` 逐帧走七段路线、确认守卫实际移动并捕获九个环境视角；`harbor-patrol.png` 是巡逻近景。语义边界与旧版出处见 `Design/STOWAWAY_BEACH.md`。该预览保持独立，正式冒险接入见上节；战斗/存档仍未扩展。

## 零风格环境样品（2026-09-27）

- 直接查看：`Builds/EnvironmentSamples/ZeroStyleSamples.exe`。WASD 移动、右键转向、Shift 加速、空格跳跃；Tab 切换步行/飞行，Q/E 在飞行时升降，Esc 释放鼠标。
- Unity 场景：`Unity/Assets/EnvironmentSamples/ZeroStyleSamples.unity`；五种可复用 Prefab：`Unity/Assets/Art/Environment/ZeroStyle/Prefabs/`。正式游戏入口未切换。
- 源文件/四视图：`Blender/Environment/ZeroStyle/`；生成、混元对照及 FBX 检查：`Tools/EnvironmentSamples/README.md`。新增风格另建包，不覆盖 ZeroStyle v1。
- 按本页队列规则，将 Unity 命令设为 `Unity.exe -batchmode -quit -projectPath <仓库>/Unity -executeMethod YuanQi.EnvironmentSamples.Editor.EnvironmentSampleBuilder.Build -logFile <日志>`，会重建样品 Prefab/场景并输出专用 Player；不修改 EditorBuildSettings。
- 自动画面/碰撞验证：可见运行专用 Player，加 `-sampleReview <绝对输出目录>`；成功写 `result.txt`，输出八张截图并退出。当前最终结果为 `Generated/Acceptance/zero-style-release/`，构建日志 `Generated/Validation/environment-samples/unity-build-110.log`。
- 混元未采用稿已归档至本机 `Generated/LocalArchives/ZeroStyle/HunyuanDrafts/`，不随 Git 分发；实际生成设置和评审在每件源资产的 `hunyuan-review.json`。房屋目前只做外观，树木无风摆。

本页给出可直接使用的入口。当前事实与下一步以 `HANDOFF.md` 和 `WorkLogs/` 最新记录为准；玩法内容见 `Design/CURRENT_STATE.md`，验证细节见 `Tools/Validation/README.md`。

## EarthBuilder 世界生成工具

- 个人 skill：`C:\Users\jacky\.codex\skills\earth-builder\SKILL.md`；本机独立工具：`D:\tool\earth-builder\`。工具入口是其 `UnityProject/`，配置样例在 `UnityProject/Assets/WorldBuilder/Configs/`，可选灰度 PNG 在 `Inputs/`；运行方法和输出以工具自己的 `RUNBOOK.md` 为准。
- 本项目唯一 Unity 工程仍是下文的 `Unity/`。若使用 EarthBuilder 为本项目制作场景，先在当前工作树中确定功能专属的 Editor 适配器、配置和高度图路径，检查生成范围，再在 `Unity/` 内生成；不能把工具工程的 `Assets/WorldBuilder/Generated/` 当成本项目输出，也不能直接运行其演示生成器替换正式场景。
- 验证时先校验 `WorldConfig`，然后按下文队列规则运行 Unity 编译、对应生成入口及场景检查；有视觉要求再查看实际场景或 Player。适配器的入口、输出与验证证据应随具体功能记录。本节是工具使用指引，不代表现有未提交的 EarthBuilder 接入或场景已通过验收。

## 工程入口

- Git 仓库根目录是本目录 `YuanQi_3D/`；唯一 Unity 工程是 `Unity/`，不要把仓库根目录作为 Unity 项目打开。
- Unity 版本由 `Unity/ProjectSettings/ProjectVersion.txt` 指定，当前为 `6000.6.0f1`。交互编辑时在 Unity Hub 打开 `Unity/`；运行批处理验证前先关闭该工程的 Editor。
- 旧项目 `D:\Code\codex\codex-work\元气` 只能读取。引用旧玩法时从 `Reference/OLD_PROJECT.md` 定位源码。

## 验证、构建、运行

从本仓库根目录运行以下命令。Unity 批处理验证和构建默认先经个人 skill `unity-test-queue` 领号排队；即使锁文件暂时不存在，也不要直接启动 `validate.py`。所有并发任务使用同一个本机队列数据库，队列按工程路径和号码排序。当前 Windows 环境的 `python` 指向 WindowsApps 别名；下列命令显式使用已验证的捆绑 Python。2026-09-23 核对时 PATH 中的 FFmpeg 可运行；原 `C:/Users/jacky/miniconda3/envs/GPTSoVits/Library/bin/ffmpeg.exe` 已不存在，不要将其设置为 `YUANQI_FFMPEG`。在其他环境中先按 `Tools/AudioPipeline/README.md` 核对 FFmpeg；队列脚本位于个人 skill 目录 `~/.codex/skills/unity-test-queue/scripts/queue.py`。

```powershell
rtk proxy powershell -NoProfile -Command '$py="C:/Users/jacky/.cache/codex-runtimes/codex-primary-runtime/dependencies/python/python.exe"; $queue="C:/Users/jacky/.codex/skills/unity-test-queue/scripts/queue.py"; & $py $queue run --project Unity -- $py Tools/Validation/validate.py test'
rtk proxy powershell -NoProfile -Command '$py="C:/Users/jacky/.cache/codex-runtimes/codex-primary-runtime/dependencies/python/python.exe"; $queue="C:/Users/jacky/.codex/skills/unity-test-queue/scripts/queue.py"; & $py $queue run --project Unity -- $py Tools/Validation/validate.py all'
```

- `test`：运行 Python 测试与 Unity EditMode、PlayMode 测试。
- `all`：依次配置现有场景、测试、构建 Windows Player；配置步骤可能更新 Unity 资产，运行前留意工作树状态。只需单独配置或构建时，脚本还接受 `configure`、`build`。
- 单独运行 `configure` 或 `build` 时，沿用上面的排队命令，只替换末尾的 `test` / `all`。Unity 编辑器安装位置不同时，在末尾追加 `--editor <Unity.exe绝对路径>`；`validate.py` 固定定位 `Unity/`。
- 入队后会显示号码和排队位置；用 `rtk proxy powershell -NoProfile -Command '$py="C:/Users/jacky/.cache/codex-runtimes/codex-primary-runtime/dependencies/python/python.exe"; & $py "C:/Users/jacky/.codex/skills/unity-test-queue/scripts/queue.py" status --project Unity'` 查队列。手动打开的 Editor 不领号，其 `Unity/Temp/UnityLockfile` 会让队首继续等待。若运行中的排队进程异常退出，按 skill 指引确认其验证子进程和 Unity Editor 都已退出、锁文件不存在后，再恢复该号码；不要因为等待时间长就删除锁文件或绕过队列。
- Codex 隔离终端中的 Unity 子进程可能无法连接本机 Unity Licensing Client，即使 Hub 显示 Personal 许可证已激活，也会以 198 和 `No valid Unity Editor license found` 退出。遇到此情况先核对 Hub 许可与日志，再通过获准的非隔离命令运行 Unity BatchMode；不要直接判定许可证失效。确认没有 Editor 进程后，才清理失败进程遗留的 `Unity/Temp/UnityLockfile`。
- 每次验证写入新的 `Generated/Validation/<UTC时间>/`，查看其中 `summary.json`、日志和测试 XML。构建成功后查看 `Builds/build-receipt.json`，可见程序是 `Builds/SingleGunSlice.exe`。源码变化默认不退出、不强制重建，继续验证已有产物，最终报告简述版本差异；不把旧 EXE 的结果称为后续源码已通过。构建期间变化会记录 `source_changed_during_build=true`、前后摘要及 `source_provenance=Unconfirmed`；构建成功仍写回执。构建完成后的变化不改写原回执。共享输出可能被覆盖时先复制完整 Player 目录和回执到独立位置；明确需要验证最新源码时再构建。
- 验证工具回归（不启动 Unity）：`rtk proxy python -X utf8 -m unittest discover -s Tools/Validation -p 'test_*.py' -v`，覆盖源码变化继续成功、真实构建失败与缺少 Player 仍失败。

运行 `Builds/SingleGunSlice.exe` 时使用可见窗口，检查实际玩法、画面和声音。自动可见验收的 `-acceptanceCapture -acceptanceOutput <绝对输出目录>` 参数、结果文件和截图检查方式见 `Tools/Validation/README.md` 的“AI 运行验收”；无图形测试通过不等于视听验收。

## 找到下一步

- 当前项目状态：`Design/CURRENT_STATE.md`；近期进展与待办：`HANDOFF.md`、最新 WorkLog。
- 验证和构建细节：`Tools/Validation/README.md`；运行时工程：`Unity/Assets/`；资产制作：`Blender/`、`Tools/BlenderAutomation/README.md`。修改静态 `.blend` 前后按后者的阶段快照与四视角命令检查。
- 音效生成见 `Tools/AudioPipeline/README.md`。其 `Rules/Audio/` 和配方 Tag 是仍在使用的工具输入；其他开发任务不必运行 RuleResolver 或输出 Effective Rules。
- 完成任务后按 `AGENTS.md` 更新交接、另建 WorkLog，并只提交本任务相关文件。其他未提交工作不属于本任务。

## 完整实机宣传片与同步音轨（2026-10-07）

- 当前成片：`C:/Users/jacky/Desktop/作品宣传片/yuanqi-gameplay-sound-20261007.mp4`，54.747 秒，1280×720/30fps，H.264/AAC，旁有 JPG 封面。旧宣传片保留。画面/声音均取自当前游戏；高空采用用户确认的现有海崖全景。
- 入口：`Unity/Assets/Game/Diagnostics/GameplayPromoShowcase.cs`、`PromoFrameRecorder.cs`，只在 `-gameplayPromo <全新绝对帧目录>` 时运行。当前独立 Player：`Generated/Acceptance/gameplay-promo-audio/PlayerFinal/SingleGunSlice.exe`；普通 `Builds/SingleGunSlice.exe` 不传参数即正常游戏。
- 镜头：重生、**4 秒一圈**、脚到头、直接回正常视角；单机显示原正常 UI，通过真实输入跑跳/瞄准/扣三弹/收枪；海崖高空快速拉近后固定俯视，原全息卡片根节点位于主角且保持原朝向，分类/集合/详情沿用游戏原前方布局。Energy/Energy → SingleGun/Light → Light/Dark，第三回合击杀，死亡音效尾音完整。
- 工具与复录完整命令：`Tools/Capture/README.md`。`record_gameplay_promo.py` 使用 PyAudioWPatch 默认扬声器 WASAPI 回环，不打开麦克风；`assemble_gameplay_promo.py` 按实际时间编码并同步裁切加载间隔。新录制测量自己的输出延迟；本次补偿约 0.1635 秒，输出降 4dB 为 AAC 留余量。
- 最终原帧/PCM/每帧相机/事件/分析/编码回执：`Generated/Acceptance/gameplay-promo-audio/take-04/`；镜头配置、构建回执和复查助手/截图：`Generated/Validation/gameplay-promo-audio/`。只复录无需重建；改 Unity 源后按本页 FIFO 队列构建并持锁复制完整 Player。本次 #305 前后及最终源摘要一致。
- 定向工具检查：`rtk proxy python -X utf8 -m unittest discover -s Tools/Capture -p 'test_*.py' -v`，目前 **7/7**。Player 内断言覆盖实际跑跳/扣弹、固定相机、原菜单姿态/卡片在画内、三回合与死亡尾音；另查看实际成片并核验录音波形。输出 30fps 不代表截图源没有帧率波动。

## 光暗真实录制夹具（2026-10-03）

- 源码：Unity/Assets/Game/Diagnostics/LightDarkShowcase.cs；仅传 -lightDarkShowcase 时启用。Editor/ShowcaseBuild.cs 的 Build 入口只用于必要构建，仍通过 Unity 队列。
- 已有可复用 Player：C:/Users/jacky/Documents/Codex/2026-10-03/task/yuanqi-player-fixed/SingleGunSlice.exe。运行参数：`-screen-width 1280 -screen-height 720 -screen-fullscreen 0 -lightDarkShowcase <全新绝对截图目录> -logFile <绝对日志路径>`。录制约 14 秒后自动退出；检查 result.txt 为 PASS、两种 VFX 同时存在、敌方倒地，核对实际图片。
- 编码参考 task/promo-real-evidence/encode_yuanqi.py：按 frame-times.csv 的 realtime_seconds 差值生成 concat 时长，再 fps=30 编码；不可用固定输入帧率加速截图。输出无音轨。逐帧 PNG 截取会降低实机帧率，本次约 13fps，交付30fps。
- 交付与证据路径见 HANDOFF 的 2026-10-03 录制记录。无需为重复录制启动构建。

### 三回合录制（2026-10-03）

- 新Player：C:/Users/jacky/Documents/Codex/2026-10-03/task/yuanqi-three-round-player/SingleGunSlice.exe。
- 在原录制参数后加 `-gunLightDarkShowcase`：第一回合 Energy/Energy，第二回合 SingleGun/Light，第三回合 Light/Dark。约18秒记录，检查 gun-result.txt 和 result.txt 均PASS。截图为JPEG95，frame-times.csv保留真实时间；编码与验证脚本在 task/promo-three-round-evidence/encode_verify.py。老Player仍保留。
- 输出继续使用桌面作品宣传片/yuanqi-light-dark.mp4、yuanqi-light-dark.jpg。旧版归档在 task/promo-three-round-evidence/previous-version；小白文件不变。

### 全息卡牌选择实录（2026-10-05）

- 完整Player：C:/Users/jacky/Documents/Codex/2026-10-05/task/yuanqi-hologram-player/SingleGunSlice.exe。
- 参数：`-screen-width 1280 -screen-height 720 -screen-fullscreen 0 -lightDarkShowcase <全新截图目录> -gunLightDarkShowcase -hologramShowcase -logFile <绝对日志路径>`。录制夹具自动展示原卡牌分类/集合/招式/已选详情，再切回同框战斗；原展开动画保留。检查menu-Energy.txt、menu-SingleGun.txt、menu-Light.txt、gun-result.txt、result.txt均PASS，并看实际卡牌画面。
- JPEG95与frame-times.csv按真实时间编码，脚本及完整证据见task/yuanqi-hologram-evidence。普通录制未传-hologramShowcase时沿用旧模式。复录无需重建。

### 统一上帝视角（2026-10-05）

- 当前录像Player：C:/Users/jacky/Documents/Codex/2026-10-05/task/yuanqi-overhead-player/SingleGunSlice.exe。
- 在三回合全息录像参数后加 `-overheadHolograms`，即 `-lightDarkShowcase <全新截图目录> -gunLightDarkShowcase -hologramShowcase -overheadHolograms -screen-width 1280 -screen-height 720 -screen-fullscreen 0 -logFile <绝对日志>`。
- 左侧Player的原WorldSpace菜单朝向固定观察镜头，选择/对局均保持48度俯视同框；每帧检查相机不变，展开时检查卡牌角点未出界。检查三个menu-PASS、gun/result-PASS，result须含fixed overhead camera=True，并查看实际全程画面。编码和证据见task/yuanqi-overhead-evidence；复录无需构建。

## 黑暗：DarkBeam 准备与使用（2026-10-07）

- 入口：`Unity/Assets/Game/Battle/DarkBeam.cs`、`DarkSkillVfx.cs`、`Skills/DarkPresentation.cs`。原稿在 `Reference/VFX/DarkBeam.cs.source.txt`；三个显式 URP 材质在 `Unity/Assets/Resources/YuanQi/Battle/VFX/DarkBeam/`。
- 第 2 局选择元素 → 初级元素 → 黑暗：准备时双手聚拢黑雾，黑点在 2.2 秒长成约 0.4 米黑球，未确认会保持。确认使用延续同一实例的准备进度，蓄满后停顿 0.35 秒、伸展射线 0.14 秒并持续 1.6 秒；命中目标头部并在其地面生成侵蚀，结束淡出。
- 格挡及陷阱反弹不生成目标侵蚀；反弹沿用陷阱射线，门户按实际到达时间延长视觉保持。对空只有黑球与人物动作；返回/取消释放实例资源。规则、库存、原音效由既有流程决定。
- 定向验证：按本页 FIFO 规则运行 EditMode `PresentationAssetTests`、PlayMode `DarkSkillVfxTests;TrapSkillVfxTests;LightSkillVfxTests;IceSkillVfxTests;SliceFlowTests`。实机复验参数：`-acceptanceCapture -darkReview -acceptanceOutput <全新绝对目录>`；检查 `result.txt` 为 `DARK_VFX_PASS`，并查看 `dark-prepare-*.png`、`dark-use-*.png`、反弹/格挡/对空图。
- 固定已验收 Player：`Generated/Acceptance/dark-beam-two-phase-20261007/Player/SingleGunSlice.exe`；take-01 的 12 张图在同级目录，退出 0/DARK_VFX_PASS。证据及复验助手在 `Generated/Validation/dark-beam-two-phase-20261007/`，本次 #331 源摘要构建前后/实机匹配，后来光明改动不由该副本证明。
