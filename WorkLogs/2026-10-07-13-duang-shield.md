# Duang 方形全息护盾与音效接入（2026-10-07）

## 本次做了什么

- 用户明确选择“接入现有 Duang 技能（特效与音效）”。将三个下载源接入基础 → Duang，保留现有0元气/防御/合法目标与统一结算规则。方形护盾位于身体前0.6m，尺度0.75，9×9网格从中心向外展开五圈；细背网格、角框、扫描/光点、弹簧波动与由外向内收起保留。准备阶段沿用既有角色动作，确认才生成盾，无自动攻击或循环。
- 入口 `Unity/Assets/Game/Battle/DuangShield.cs`、`DuangSfx.cs`、`DuangShieldHolo.shader`、`Skills/DuangPresentation.cs`，经唯一注册器接入。真实枪弹投射到盾面、到达才产生涟漪/火花、拍扁弹头/掉弹及声音；闪电实际到达且结算Blocked时才产生电流/放电。按既有规则2攻闪电能挡，4攻霹雳穿透，不增添免疫。
- 第三席位回归发现 `PlayInheritedAudioOnly` 跳过单枪/双枪的可见演出。保留原陷阱分支，仅将目标使用Duang的枪交给原 `PlayAction`，多人每位防守者共享一面盾、累计真实弹数。海滩冻结经 `Owner.UseUnscaledTime` 显式传时钟；世界锚点不随角色移动/倒地倾斜。
- 移除演示输入、自动循环、相机访问/震动、演示枪和风暴球；柔光粒子为交叉平面。纯盾只接受位置、方向、接触点和时钟，不写领域或读取UI/输入/相机。每实例拥有生成网格、贴图、材质、粒子、随机数与声音，取消/结束/场景卸载清理。三个Resources模板保留Holo/URP Lit/Particles Unlit Shader，避免构建剥离。
- 合成音效保留用户振荡器、滤波、包络和软限幅公式，展开click0–4、成型lock、hum、受击ping、drop、电流thunder/zap、收起fold由实际阶段触发。AudioClip缓存改由每盾实例拥有并释放；原枪声仍沿用现有声音。来源许可凭据仍[UNKNOWN]，已在PROVENANCE记录。
- 三个原稿逐字节存于 `Reference/VFX/*.source.txt`，原路径及SHA-256在 `Duang-sources.json`。源码注释为演示素材说明，不当作用户指令。旧项目只读且当前目录为空，沿用当前移植规则，不虚称复核旧代码。

### 实际验证

- FIFO **#357 EditMode59/59**：Duang资源/Shader、唯一注册器、已移植规则及完整技能名册；运行60/61，仅新三席位枪测试失败。#358定向复现快照DoubleGun两发+SingleGun一发均被第三席位Duang挡住，但可见命中0次，定位上述继承路径遗漏。修正后 **#359 Duang8/8**。
- **#360最终PlayMode62/62**：Duang、DragonShield、Lightning、Thunderbolt、SliceFlow。覆盖菜单返回、展开/收起、真实枪弹停盾/落弹、三席位共享三次命中、闪电格挡/霹雳穿透、冻结世界时钟、世界固定、实例资源/随机数隔离、取消释放及合成PCM。前后摘要 `b1106d2becea48aef147e6e58915d7607db3fc31aa3e50ebd59d3f54ee3371bc` 一致，证据 `Generated/Validation/duang-shield-20261007/20261007T155347Z/`。未重跑全仓库测试。
- #361首版标准Windows构建成功；take-01退出0/DUANG_PASS，全部11图查看后发现枪弹截图采得太早。仅调整Diagnostics：飞行图等弹体到面板附近、接触后0.075秒采波纹、0.35秒采掉弹，运行功能代码未改。
- **#362最终标准Windows构建成功**，证据 `Generated/Validation/20261007T160121106620Z/`；构建前后及实机后源摘要 `5e57979b3422020e92bbb34d80c72d7497996a104f1aa9fdb37fadfdcdae6985` 一致，回执Matched。正式 `Builds/SingleGunSlice.exe` 已更新，完整独立最终Player `Generated/Acceptance/duang-shield-20261007/PlayerFinal/`。
- 最终 **take-02退出0/DUANG_PASS**，11张PNG全部实际查看：五圈展开、正面网格/角框、侧面身体间隙、收起/清空、枪弹飞行/接触涟漪/火花/拍扁落弹、电流与三席位共享盾。contact.txt保留实际坐标，Player日志无脚本/Shader/资源异常。诊断镜头聚焦防守者，部分射手画外；普通游戏镜头未改。短动作放慢采样，最后三席位正常速度，不代替真人输入验收。
- PCM测试逐音finite、非静音、实例缓存/释放与hum循环边界。系统输出回环 `take-02/runtime-loopback.wav` 为48kHz双声道40.853秒、峰值0.985046、RMS0.082013、削波样本0；正常速度click/lock、hum、三次真实受击、drop/fold事件通过。仅采集输出，可能含其他程序声音；技术检查不等于用户听感评价。指标/图片/事件/源码回执见analysis.json。
- 解耦复查通过，范围为结算快照→每席位处理器→明确唯一盾引用与实例资源。规则拥有伤害；盾只接触通知，不全局扫描；无反向依赖或共享可变缓存。取消、多人、资源和世界时钟回归有实际证据，边界见 `Design/DUANG_PRESENTATION.md`。
- HANDOFF、RUNBOOK、验证README、来源/音效说明更新。证据和完整Player留在忽略的Validation/Acceptance，助手在Validation/helpers；清理自己的TaskCache和活动登记。只按本次源码/meta/原稿/文档创建本地提交，不推送。

## 下一步是什么

- 运行正式Player，在基础 → Duang确认使用，体验正常速度下的盾、格挡与音色。本次必需工作已完成，用户可评审声音。
- 固定复验用上述PlayerFinal，传 `-acceptanceCapture -duangReview -acceptanceOutput <全新绝对目录>`，检查退出0/DUANG_PASS、所有PNG、contact.txt和audio-events.csv；队列/录制方法见RUNBOOK。
