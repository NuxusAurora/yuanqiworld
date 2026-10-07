# 寒冰 FrostStrike 来源

- 用户提供：`C:/Users/jacky/Downloads/FrostStrike.cs`，2026-10-07。
- 原文件逐字节保存：`FrostStrike.cs.source.txt`；SHA-256 `a993699a7767c24345bcd0cd6d0b6aa68f26fee6976578c2cecabcdf5c65b266`。
- 游戏适配：`Unity/Assets/Game/Battle/FrostStrike.cs`。保留天降冰锥、三圈冰刺、双冲击环、冰裂纹、碎冰及冰晶粒子的原生成方式；默认尺度按人物调整为 0.5，起始高度依据目标头部定位。
- `IceSkillVfx` 管理抬手和释放，`Skills/IcePresentation.cs` 按现有结算结果选择目标、格挡或反弹，并在命中时更新规则已确定的霜层。对空只播放抬手。
- 适配移除原鼠标点击、自动循环和直接相机震动；不写玩法状态，视觉随机数使用独立实例。生成材质、网格、贴图在结束/取消时销毁。四个 URP 材质模板位于 `Unity/Assets/Resources/YuanQi/Battle/VFX/FrostStrike/`，随 Player 保留所需着色器。
- 原脚本的 `MainModule.start3DRotation` 修正为本机 Unity 6000.6 API 的 `startRotation3D`。
- 旧项目目录当前为空，无法重新检查旧版源；本次只替换当前 3D 工程表现，现有规则代码和技能定义未改。
