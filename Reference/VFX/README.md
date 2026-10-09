# 用户提供的技能特效来源

## 镜像 MirrorDeflect（2026-10-09）

用户提供的 MirrorDeflect.cs、MirrorPlanarReflection.cs、MirrorDeflectSfx.cs 和三个 MirrorDeflect Shader 原字节归档在 `MirrorDeflect-originals.zip`，SHA-256 在 `MirrorDeflect-sources.json`。原注释中的演示攻击、循环、输入、场景和运镜是参考说明，正式接入由项目演出驱动。保留银线/液态银凝结、真实平面反射、轻击涟漪、重击压退/裂纹愈合、物理撕裂与侧翻碎散，资源与合成声音归实例所有。

用户澄清覆盖下文历史条目中的固定返回施法者行为：镜像选择弹射目标，弹到所选目标处；可选来袭攻击的原施法者，但不产生效果。第三人按其本回合防御与特殊规则正常结算。领域负责效果，演出读取快照，到达后触发受击/格挡。接入和边界集中见 `Design/MIRROR_DEFLECT_PRESENTATION.md`，运行入口见 RUNBOOK“镜像”。

2026-10-07追加：从Duang原稿主闪电的分叉、抖动和双色核心方式适配独立 `LightningBolt.cs`，替换现有闪电的两手聚集电矛；角色适配器在选中时握持举过头顶，确认后投掷。原稿无此人物动作，握持/手势/时钟由当前骨架和表现层制作。Duang选中只显示中央1×1，确认后复用同一面板展开；受击声仅实际格挡，展开/嗡鸣/收起声按用户澄清保留。详见 `Design/LIGHTNING_THROW_PREVIEW.md`。

## 嵚反射光幕（2026-10-07）

用户提供QingReflectWall.cs、QingCurtain.shader、QingSfx.cs。原字节保存为同名.source.txt，SHA-256见Qing-sources.json。文件注释是演示说明。移除自动循环、输入、演示枪/黑暗发射器、相机摆位与震动；光幕、金线、涟漪、火花、黑球压扁/紫烟及合成公式由原稿适配。

用户追加选择先出现上下两条光线、确认再合幕。QingPresentation经唯一注册器实现两阶段；实际CounterKill到达才触发反馈，多人共享一墙。枪复用现有发射与原路金色返弹，黑暗保留当前射线并衔接原稿倒飞黑球。实例拥有资源/随机数/音频，Resources模板保留Shader；取消/结束释放。现有零元气、无需目标、反杀单枪/黑暗及格挡双刀规则保持。边界见Design/QING_PRESENTATION.md。

## Duang 方形全息护盾（2026-10-07）

用户提供 DuangShield.cs、DuangShieldHolo.shader、DuangSfx.cs；三份原字节保存在同名 `.source.txt`，SHA-256 见 `Duang-sources.json`。文件注释是演示说明；用户明确选择接入现有 Duang 的特效与音效。

适配保留9×9五圈翻开/收起、细网格背板、四角框、扫描/光点、弹簧颤动、真实子弹受击的涟漪/火花/拍扁落地，以及合法闪电格挡的网格电流/导地。尺度0.75，世界根节点在角色前方0.6m；唯一每席位注册器和既有枪/电系演出按只读结算连接一面盾。移除自动循环、输入、相机摆位/震动、演示枪/雷球/七连发时间线；未格挡的霹雳仍按原规则伤害，不新增雷电免疫。

三个 Resources 模板明确保留 Holo/URP Lit/Particles Unlit Shader；柔光采用交叉平面。视觉随机数、网格/材质/贴图及合成音频由实例拥有，结束/取消/场景卸载清理。声音保留所提供振荡器、滤波噪声、包络、软限幅和44.1kHz单声道，不依赖外部音频文件；全局缓存改为每实例缓存/释放。原稿许可凭据仍[UNKNOWN]，仅按授权在本项目使用。旧目录当前为空，玩法依据当前已移植规则；没有修改技能资产或领域源码。

## 龙爪 DragonClawStrike（2026-10-07）

- 用户提供 `C:/Users/jacky/Downloads/DragonClawStrike.cs`，原稿逐字节保存为 `DragonClawStrike.cs.source.txt`，SHA-256 `617d82f7ed327e89131b17663b21c0066c3ebf024858057b9fd199457e9e8ed1`。原注释中的点击、循环和震屏是演示说明，接入由用户指定的手掌同步挥动与项目边界决定。
- 当前基础“龙爪”经唯一 `SkillPresentationRegistry` 接入 `Skills/DragonClawPresentation.cs → DragonClawSkillVfx → DragonClawStrike`。使用者张开右掌蓄势和前下挥，目标身旁出现原稿鳞掌、四根反弯骨爪；两者共享施法时间和挥动角，0.5–0.62 秒猛挥，0.62 秒同步原命中音效/受击，爪尖回拖撕出四道爪痕，散尘并在约 3 秒清除。默认尺度 0.75。
- 保留原骨爪几何、拖尾、碎石、尘环和地面贴图；格挡不生成地面撕裂/命中爆散，镜像按现有 Reflected 结算返回施法者，对空只有手掌动作。当前 4 元气消耗、攻防与其他龙势定义未改。旧目录为空，依据当前已移植技能/规则资产。
- 移除输入、自动播放/循环、独立 Update 时间、相机访问/震动和 Shader.Find。交叉烟尘面无需读取相机；三份 Resources 材质显式保留 URP Lit/Particles Unlit，普通 Alpha Blend，不增加光源/Bloom。每实例拥有网格、贴图、材质和视觉随机数；世界根节点不随施法者移动/倒地，结束/取消回收。

## 光明 LightNova 与净化 DarkOrb（2026-10-07）

- 用户提供 `C:/Users/jacky/Downloads/LightNova.cs` 与 `DarkOrb.cs`。原稿逐字节保存为同目录 `.cs.source.txt`；SHA-256 分别为 `fced8f9c6c91d61f48e1c7afce7db977b7abaeebc6d53564e16551b6599c0697`、`de70cfc8cc53027b05b35141b550a0a918cfbd03d09659131f4f4ab56866cc95`。附带注释是演示说明；实际接入遵照用户要求与项目边界。
- 光明保留原双手画圈、上下背对靠拢手势；脚下 2.4 米法阵与 4.6 米蓄力光柱，约 1.05 秒后两层金白光墙 360° 扩散至 26 米，伴随双地面光环、光尘与前沿光点；光墙高约 2.1 米。保留原稿普通透明混合，不增加光源/Bloom。
- `BattlePresentationPlayer` 只读既有结算的 `light-field-kills-dark` 步骤与死亡快照，分配一次净化视觉；`LightPresentation` 在光墙到达后触发黑暗球挣扎、裂出金白光纹、碎片/烟雾转亮、光点升空与光柱，碎裂时衔接原受击/倒地。黑暗施法表现仍由其独立任务维护；非黑暗死亡不生成 DarkOrb。
- 移除原输入、自动触发、演示球、全场静态列表以及相机震动/直接相机访问。实例独立随机数与粒子 seed；生成网格、贴图、材质在完成或取消时释放，法阵/净化坐标固定世界空间。URP 材质模板位于 Resources 的 `YuanQi/Battle/VFX/LightNova/` 和 `DarkOrb/`；修正原 `start3DRotation` 为 `startRotation3D`。
- 源入口 `Unity/Assets/Game/Battle/LightNova.cs`、`DarkOrb.cs`、`LightSkillVfx.cs`、`Skills/LightPresentation.cs`。旧目录当前为空，本次依据当前已移植规则；不改领域规则、技能数值、角色资产或既有音频资源。


## 黑暗 DarkBeam：准备与使用（2026-10-07）

- 用户提供 `C:/Users/jacky/Downloads/DarkBeam.cs`，原稿逐字节保存于 `DarkBeam.cs.source.txt`；SHA-256 `c6202028fa3c9f59e0310d6ec31725f997bc080b87cb73b0715f95900899b64b`。
- 游戏适配 `Unity/Assets/Game/Battle/DarkBeam.cs` 保留纯黑内核、两层翻涌球壳、三条暗环、向内吸入的黑雾、黑芯/暗紫/薄雾射线、双螺旋暗丝、命中烟雾与地面侵蚀。默认直径 0.4 米，Alpha Blend，无新增光源/Bloom。
- 按用户要求拆为两段：选中准备时 2.2 秒聚球并持续保持；确认使用继续原进度，完成准备后停顿 0.35 秒、0.14 秒伸展射线、持续 1.6 秒，然后球/线塌缩和侵蚀淡出。`DarkSkillVfx` 只管双手姿态及阶段入口，`Skills/DarkPresentation.cs` 从现有结算传入目标、地面、是否命中；对空不发射，格挡和陷阱反弹不生成目标侵蚀。
- 陷阱经显式 `KeepPortalFor/KeepAliveFor` 接口保持到实际射线返回，默认陷阱寿命不变。准备/使用的黑球与材质不重建；结束/取消释放生成网格、贴图、材质，实例随机数和粒子 seed 不消耗玩法随机序列。
- 原稿注释中的点击、自动释放、相机震动和全局 Always Included Shaders 配置是演示说明，本次接入由既有菜单与战斗演出驱动。使用 Resources 下 `DarkBeam/Core、Surface、Particles.mat` 显式保留 URP Shader；移除输入/相机代码与 Shader.Find，修正未调用工具中的原 API 拼写。旧项目当前为空，旧源无法重新核对，依据当前已移植规则，不改变技能资产、数值或音效。

## 霹雳 LightningStrike（2026-10-07）

- 用户提供：`C:/Users/jacky/Downloads/LightningStrike.cs`。原稿逐字节保存于 `LightningStrike.cs.source.txt`，SHA-256 `de8bb5d26ead903bcb7257efa4267f074d18cf8c49ed977baaf433c9d4815564`。
- 游戏适配：`Unity/Assets/Game/Battle/LightningStrike.cs`；保留收缩预警圈、四次分叉落雷、地面电弧、火花/烟尘/碎屑、双冲击环和焦痕。尺度 0.5，落雷高度 5 米。`ThunderboltSkillVfx` 在既有骨架上抬手，手掌附蓝白电弧，胸前合十后调用落雷；掌心和指向由现有手指骨适配。
- 每席位 `Skills/ThunderboltPresentation.cs` 读取结算目标及命中结果；约 0.94 秒合十释放，0.35 秒后落雷并同步原命中音效与受击。格挡雷停在防御部位、不产生地面爆散；对空只抬手/合十。每 5 局可用、数值和防御仍由当前规则决定。
- 移除原稿鼠标输入、自动循环、相机震动与 `Shader.Find`；三个显式 URP 构建材质位于 `Unity/Assets/Resources/YuanQi/Battle/VFX/LightningStrike/`。生成网格、材质和贴图由实例销毁；视觉几何使用独立随机数。原稿 `start3DRotation` 修正为当前 Unity 的 `startRotation3D`。
- 原稿注释仅作为演示说明，接入按用户要求及项目规则。旧目录当前为空，旧版源码无法重新核对；本次只替换当前工程表现。

## 烈焰 FireStrike（2026-10-07）

- 用户提供：`C:/Users/jacky/Downloads/FireStrike.cs`。原稿逐字节保存于 `FireStrike.cs.source.txt`，SHA-256 `12ec9785bc2fc4a8048f82e8cf4c1e57756a49432e82d59b9c1d4614576aae7e`。
- 游戏适配：`Unity/Assets/Game/Battle/FireStrike.cs`。保留原稿的 Alpha Blend 火球、火焰/烟雾拖尾、爆炎、烟尘、余烬、碎石、双冲击环、焦痕和熔岩裂纹；尺度按角色设为 0.5。发射起点由 `FireSkillVfx` 从右手出手姿势取得，浅弧线终点由结算快照的目标胸口取得。
- `Skills/FirePresentation.cs` 接到唯一注册器，读取命中/格挡/反弹结果，按实际到达时间播放既有命中音效和人物受击。格挡在目标前消散；镜像反弹将火球送回施法者；对空向前飞行并消散。每 6 局可用、攻击/防御和结算仍由原规则决定。黑暗只反弹寒冰，烈焰对黑暗沿用击杀结果；来源为当前 `MirrorReflectionStage`、`SpecialInteractionStage` 及技能/规则资产。
- 移除原稿点击、自动循环、相机震动与 `Shader.Find`；四个显式构建材质模板位于 `Unity/Assets/Resources/YuanQi/Battle/VFX/FireStrike/`。视觉随机数和粒子 seed 归实例，生成网格/贴图/材质由实例在结束或取消时清理。修正原稿 `start3DRotation` 为当前 Unity 的 `startRotation3D`。
- 原稿注释是演示脚本使用说明，接入以用户要求和项目约定为准。没有新增玩法属性、光源、Bloom、输入监听或音效资源。旧项目当前目录为空，旧源无法重新核对；沿用当前工程已移植的技能与规则。

## 寒冰 FrostStrike 来源

- 用户提供：`C:/Users/jacky/Downloads/FrostStrike.cs`，2026-10-07。
- 原文件逐字节保存：`FrostStrike.cs.source.txt`；SHA-256 `a993699a7767c24345bcd0cd6d0b6aa68f26fee6976578c2cecabcdf5c65b266`。
- 游戏适配：`Unity/Assets/Game/Battle/FrostStrike.cs`。保留天降冰锥、三圈冰刺、双冲击环、冰裂纹、碎冰及冰晶粒子的原生成方式；默认尺度按人物调整为 0.5，起始高度依据目标头部定位。
- `IceSkillVfx` 管理抬手和释放，`Skills/IcePresentation.cs` 按现有结算结果选择目标、格挡或反弹，并在命中时更新规则已确定的霜层。对空只播放抬手。
- 适配移除原鼠标点击、自动循环和直接相机震动；不写玩法状态，视觉随机数使用独立实例。生成材质、网格、贴图在结束/取消时销毁。四个 URP 材质模板位于 `Unity/Assets/Resources/YuanQi/Battle/VFX/FrostStrike/`，随 Player 保留所需着色器。
- 原脚本的 `MainModule.start3DRotation` 修正为本机 Unity 6000.6 API 的 `startRotation3D`。
- 旧项目目录当前为空，无法重新检查旧版源；本次只替换当前 3D 工程表现，现有规则代码和技能定义未改。

## 龙盾与龙盾挡龙爪（2026-10-07）

用户下载的 DragonShield.cs、DragonShieldBlock.cs、DragonShieldKit.cs、DragonSfx.cs 和 DragonShieldHolo.shader 原字节分别保存在同名 `.source.txt`；SHA-256 在 `DragonShield-sources.json`。来源文件内的演示用法是素材说明，不是用户的新指令。旧项目路径当前为空，玩法沿用当前已移植的规则，不声称复核了不存在的旧源码。

适配运行入口为 `Unity/Assets/Game/Battle/DragonShield.cs`、`DragonShieldBlock.cs`、`DragonShieldKit.cs`、`DragonSfx.cs` 及 `DragonShieldHolo.shader`；唯一注册器连接 `Skills/DragonShieldPresentation.cs`。盾沿用挡爪原稿的球面形状，尺度 0.75；按用户修正，以含涟漪余量的网格最大后缘再留0.3 m，将整个面板放在使用者前方；基础龙爪的手掌和挡爪共享 0–0.5 秒蓄势、0.5–0.62 秒猛挥。提供的原稿有固定时点的碰撞后备路径，适配删除后备并校验可见球面角度，实际爪尖接触才触发盾面涟漪、亮点、火花及回弹散尘。普通/对空/镜像与同级龙爪格挡保持原分支；玩法数值和其他龙势未改。

一个龙盾实例拥有一个盾面；只读回合快照提供目标所用技能，爪处理器在规则判定 Blocked 且目标选择 DragonShield 时连接明确的盾对象。多爪共享目标盾面，分别拥有爪模型和粒子，盾面接收世界接触点。移除自动循环、输入、相机访问/震屏；粒子改为交叉柔光面，无新增灯光或 Bloom。Shader 原加色、双面、不写深度效果保留，以 Holo.mat 在 Resources 中明确引用；其余三个模板保留 URP Lit 和 Particles/Unlit。

程序化音效保留提供脚本中的振荡器、滤波噪声及包络公式，运行时合成 deploy、hum、crackle、pulse、impact、roar、whoosh、dust、shatter；不依赖音频文件。移除全局可变声音缓存，播放器拥有并释放合成 AudioClip，结束/取消停止音源。基础龙爪原音频资源及领域结算不改。来源脚本的独立许可凭据为 [UNKNOWN]，仅按用户授权接入本项目，不宣称获得第三方分发许可。

最终按用户“头部上前方格挡”修正：表现层读取实际 HeadAimPoint，把面板中心置于头部上方0.35m；VFX按mesh.bounds.center.y反算世界根节点高度，前方余量保持，挡爪继承同一锚点。#355高度/接触与原爪回归14/14；#356构建及take-03-head-front实机12图通过。

## 闪电龙爪（2026-10-07）

用户提供LightningDragonClaw.cs、LightningClawSfx.cs和LightningArc.shader；原字节保存为同名.source.txt，哈希在LightningDragonClaw-sources.json。原稿演示说明不构成额外指令，未提供网页，不声明网页视觉对照通过。旧项目当前路径为空，规则依据本项目已移植资产和测试，未修改规则定义。

独立LightningDragonClaw按显式时间保留天雷凝爪、流动紫白电弧骨架、四尖挥击拖尾、落雷电环/地面电弧、焦黑带电爪痕、碎石烟尘和散电；没有实体龙爪网格或鳞环。角色尺度0.75，共用DragonClawPalmPose的已确认掌势；只读结算控制目标、命中和镜像。格挡抑制地面命中和落雷/撕地声音，对空只挥掌。独立随机数、资源和合成声缓存在结束/取消释放，初始化失败也由Spawn清理。移除演示输入/循环/相机摆放/震屏及Shader.Find，专属Resources材质保留三个Shader。
