# 用户提供的技能特效来源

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
