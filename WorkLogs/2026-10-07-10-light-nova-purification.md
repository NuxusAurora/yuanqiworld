# 光明 LightNova 与击杀黑暗净化（2026-10-07）

## 本次做了什么

- 按用户请求接入下载的 `LightNova.cs` 和 `DarkOrb.cs`。原稿逐字节保存到 `Reference/VFX/*.cs.source.txt`，SHA-256 分别为 `fced8f9c6c91d61f48e1c7afce7db977b7abaeebc6d53564e16551b6599c0697`、`de70cfc8cc53027b05b35141b550a0a918cfbd03d09659131f4f4ab56866cc95`。原文件注释是演示说明，接入遵照用户请求与项目边界。
- 光明保留现有画圈和上下背对靠拢手势，手部柔和光点；脚下法阵直径 2.4 米、光柱高 4.6 米，蓄力 1.05 秒后金白双层光墙（高 2.1 米）360° 扩散到 26 米，伴随光环、光尘和前沿光点，约 5.75 秒结束。
- `BattlePresentationPlayer` 只读既有 `light-field-kills-dark` 结算步骤和死亡快照，为每个黑暗死者选一个视觉所有者，经只读 `SkillPlaybackContext.PurificationTargets` 交给 `LightPresentation`。光墙到达才替换当前黑暗球并净化，0.45 秒挣扎/裂光后碎片、烟雾变亮、光点升空；实际碎裂时衔接原受击/死亡音效/倒地。多个光明不会重复净化，陷阱或其他对象的死亡不产生 DarkOrb。
- 运行入口：`Unity/Assets/Game/Battle/LightNova.cs`、`DarkOrb.cs`、`LightSkillVfx.cs`、`Skills/LightPresentation.cs`；六个显式构建材质在 `Resources/YuanQi/Battle/VFX/LightNova/` 和 `DarkOrb/`。移除输入、自动施放、演示对象、静态全场列表、相机震动与 Shader.Find，修正 `start3DRotation` 为当前 `startRotation3D`。普通 Alpha Blend，无新增光源/Bloom。实例拥有材质、纹理、网格、随机数和粒子 seed，取消或结束清理；世界根节点不随施法者移动或倒地漂移。未到达的待净化对象不能阻塞已完成的战斗结算。
- 新增 `HolyVfxAssetTests.cs` 六个材质检查，扩展 `LightSkillVfxTests.cs` 至十个实际运行用例；`Diagnostics/LightNovaAcceptance.cs` 经显式 `-lightReview` 从原菜单/控制器驱动，原 `SliceAcceptanceCapture` 光明分支委托至该诊断。并发黑暗分支及 `3af63e5` 的 DarkBeam、陷阱保持接口完整保留，不改领域规则、技能数值、角色或音频资产。旧目录为空，无法重核旧源，依据当前工程已移植规则。

### 实际验证与修正

- Unity Editor 全部经 FIFO 队列。#326 并发构建曾被适配工具常量的实例访问 CS0176 阻断，改为实例字段。#328 资产 **10/10**，运行 **55/60**；五项光明失败来自 Opaque 材质空列表 YAML，inline `[]` 修复。相邻 Lightning/Ice/Thunderbolt/SliceFlow 共 **52/52** 当时通过，不将其当作最终全仓库结果。
- #330 材质 **6/6**、光明 **7/8**，唯一失败为球体 bob 在 Update 改动世界根节点；改为视觉子节点 bob。#332 材质 **6/6**、光明 **8/8**。材质此后未改。#333 首版构建与 take-01 退出 0/PASS，并看完 11 张图。
- #334 新回归复现 `HasShattered` 比实际隐藏球体早一帧；改为实际碎裂节点更新该标记，#335 光明 **9/9**，#336 构建/take-02 退出 0/PASS。#337 新回归复现缩小视觉范围后，待净化实例阻止演出退出；只等待已触发净化，未到达者随光明销毁，#338 光明 **10/10**；#339 构建/take-03 退出 0/PASS，11 图实际查看发现手部预览方片，补实例软圆点纹理并在销毁时释放。
- **#340 最终 PlayMode 光明 10/10 全通过**，包括选中/取消、手势、全场光墙、原倒地、波前同步、两光明/两黑暗唯一实例、非黑暗筛选、世界固定、资源/随机数隔离、实际碎裂信号及未到达实例的退出保护。证据 `Generated/Validation/light-nova-purification-20261007/20261007T114614Z/`；前后源摘要一致 `c3a16453ee558865fd922caf9cf156f4d4f0df741ba316d7ac99ae87e669b2bb`。
- **#341 最终标准 Windows 构建成功**，证据 `Generated/Validation/20261007T114823258306Z/`；前后和实机结束后摘要均为上述 `c3a164...`，回执 Matched。完整 Player 持锁复制到 `Generated/Acceptance/light-nova-purification-20261007/PlayerFinal/`，正式 `Builds/SingleGunSlice.exe` 已更新。
- 最终 **take-04 退出 0、LIGHT_VFX_PASS**。实际查看全部 11 张 PNG，含手部/画圈/靠拢、法阵光柱、双层光墙及全圈、黑暗挣扎裂光/碎片烟雾/光点升空、倒地、消散、无黑暗场景。日志无脚本/Shader/资源异常。诊断部分阶段 0.3 倍时间，检查由控制器驱动，不称为真人输入验收；未作原音效专项试听。
- 解耦复查：领域拥有结算；表现层只读取明确死者和位置；`LightPresentation → LightSkillVfx → LightNova/DarkOrb` 单向调用，纯特效无 UI/输入/相机/领域反向依赖，不写玩法或共享可变资源，生命周期由显式所有者与取消链管理。十个运行用例覆盖相关边界。
- 提交前 `git diff --cached --check` 将两个新运行脚本的 CRLF 识别为行尾空白；仅将 LightNova.cs、DarkOrb.cs 规范为 LF，逐行代码文本与实测版本一致。记录 `normalization.json`，当前字节摘要随换行改变；已有测试/Player 对应上述 c3a164... 版本，未修改行为或强制重建。
- 更新 `HANDOFF.md`、`RUNBOOK.md`、来源和验证 README。汇总证据/助手在 `Generated/Validation/light-nova-purification-20261007/evidence.json`、`helpers/`，完整 Player/截图/日志留在 Generated，不加入提交；本任务源码/资源/meta/原稿/文档按约定仅本地提交，不推送。清理自己缓存与 workbook 登记，保留历史及其他任务结果。本次无必需未完成项。

## 下一步是什么

- 运行正式 `Builds/SingleGunSlice.exe`；第 2 局元素 → 初级元素 → 光明，正常速度查看法阵蓄力和整圈光墙，黑暗对光明时观察净化与原倒地。
- 固定复验运行上述 `PlayerFinal/SingleGunSlice.exe`，传 `-acceptanceCapture -lightReview -acceptanceOutput <全新绝对目录>`；检查退出 0、`LIGHT_VFX_PASS`、全部 11 图及 Player 日志。定向测试和构建继续经 FIFO，当前入口见 RUNBOOK。
