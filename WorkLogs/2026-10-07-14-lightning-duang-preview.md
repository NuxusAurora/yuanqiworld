# 闪电握持投掷与 Duang 单格预览（2026-10-07）

## 本次做了什么

- 用户澄清：只有受击音效须在格挡枪/闪电时触发，保留展开、嗡鸣和收起声。核对只读Blocked/TargetSkill条件及实际到达通知，原触发条件正确。随后按追加要求实现闪电选中握持举过头顶、确认投出，Duang选中中央1×1、确认继续完全展开。
- 新独立 `Unity/Assets/Game/Battle/LightningBolt.cs` 根据Duang原稿主闪电的分叉/抖动/双色核心制作。它只接收位置、方向、时钟和可见性，不访问骨架/UI/输入/相机/战斗或Duang组件；每实例拥有材质、随机数及折线。使用既有普通Alpha材质模板，不增添点光源或Bloom。
- `LightningSkillVfx.cs`负责右手握持、抬过头顶与前挥，用实际蒙皮bind pose闭合手指，中心节点固定在握持点。确认后0.48秒从同一点离手，0.48秒沿直线到已结算目标；手中与飞行复用同一独立闪电对象。取消/切换/结束释放，领域元气、伤害、目标和空目标行为保持。
- `DuangShield.BeginPreview`只显示中央单格，恒定Layer1，隐藏背网格/角框/底光，无声音或受击；`BeginCast`继续同一世界面板/材质展开全部9×9。DuangPresentation经原注册器切阶段；无预览的对手仍可直接施放。世界固定、资源隔离和旧格挡反馈保持。
- 时钟由每席位UseUnscaledTime注入。冻结回归揭示原LightningPresentation的缩放等待阻塞接触通知，改为等实际视觉Elapsed到达及实例结束；取消提前结束不迟发命中。只改本次闪电表现链，不扩展其他技能时钟重构。
- 原稿不改；来源适配、设计边界、RUNBOOK及验证README更新，老Duang副本标记为单格预览前的历史产物。独立诊断 `LightningDuangAcceptance.cs` 仅经显式 `-lightningDuangReview` 启用；旧lightningReview检查同步兼容新视觉节点。

### 实际验证

- FIFO #363新契约2/2按预期失败：原选择闪电手高0.904m低于头顶1.715m；原Duang无世界面板预览。#364修改后12/14，一项测试误读取明确为空的预览AudioClip，修正断言位置；另一项冻结回归发现闪电已投出并结束、盾仍无电系命中。#365预览通过，冻结再次复现：盾Elapsed4.039、闪电1.500/已发射、领域Blocked，说明不是结算或视觉时钟，而是协程WaitForSeconds阻塞。
- 修正等待后 **#366 PlayMode64/64**，证据 `Generated/Validation/lightning-duang-preview-20261007/20261007T162907Z/`。包含Duang8、闪电6与龙盾/霹雳/SliceFlow；覆盖实际菜单选择、头顶持续握持、同一对象离手飞行、单格复用继续展开、返回/取消、多实例资源/随机数隔离、实际格挡/强攻击穿透及海滩冻结。运行行为代码之后保持；测试期间/后Diagnostics记录和新meta修改使整体摘要变化，不声称完整源快照前后一致，也未称全仓库测试通过。
- **#367 EditMode59/59**，资源/Shader导入、注册器、已移植规则和完整技能名册，证据 `Generated/Validation/lightning-duang-preview-20261007/20261007T163225Z/`。
- **#368标准Windows构建成功**，证据 `Generated/Validation/20261007T163335298864Z/`。构建前后及实机后摘要一致 `6b1c0df821bd07aa20cd327c24f8fe8ec7439c303c326200266fe798120adcd9`，回执Matched。正式Builds已更新，完整固定Player `Generated/Acceptance/lightning-duang-preview-20261007/Player/`。
- take-01 **退出0/LIGHTNING_DUANG_PASS**，12张PNG已逐张查看：Duang单格正侧、确认继续展开、完整面板、收起/清空；闪电头顶正侧、拳头握持近景、前挥、离手飞行和实际盾面电流。拳头握持点与闪电中心相连，身体与单格留有间隙。飞行总览两端人物部分裁切，握持/前挥近景完整；普通游戏镜头未改。投掷放慢采样，单格待机/展开后收起记录有正常速度阶段；不代替真人输入验收。日志无脚本/Shader/资源异常。
- 系统输出回环 `take-01/runtime-loopback.wav` 为48kHz双声道26.475秒，峰值0.985046、RMS0.048484、削波样本0。duang-idle-audio.csv记录无受击情况下hum/fold、命中0、无ping/drop/thunder/zap；analysis.json核对PCM、12图清单、事件和源码回执。仅录输出，可能含其他程序声音；技术结果不等于用户听感评价。原合成公式未改。
- 解耦复查通过本次注册器/每席位处理器/骨架适配/纯闪电与Duang两阶段调用链：规则只读、资源实例所有、无循环/重复分派/共享可变缓存，取消无迟发命中；CharacterRig、TwoBonePose与模板输入为必要单向依赖。实际取消、双实例、冻结、预览复用回归支持结论，边界见Design文档。
- HANDOFF及独立本记录保存。证据/复验助手留在忽略的Validation/Acceptance；清理本任务TaskCache和活动登记，检查暂存差异后仅本地提交，不推送。

## 下一步是什么

- 运行正式Player，第3局元素 → 初级元素 → 闪电，在选中阶段查看头顶握持，确认目标后投掷；基础 → Duang查看中央单格和完整护盾。本次必需工作已完成。
- 固定复验用上述Player，传 `-acceptanceCapture -lightningDuangReview -acceptanceOutput <全新绝对目录>`；输出录制及检查助手见RUNBOOK。用户可评审音色和手势。
