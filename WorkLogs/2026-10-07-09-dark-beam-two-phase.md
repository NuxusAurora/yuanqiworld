# 黑暗 DarkBeam 准备与使用（2026-10-07）

主 Agent 完成，无委派。起始已有霹雳工作，期间该任务提交为 8ce9115；随后光明/净化任务并发修改，保留且不纳入本次提交。旧项目目录当前为空，依据当前已移植规则。

## 本次做了什么

- 接入用户 `C:/Users/jacky/Downloads/DarkBeam.cs`，逐字节原稿在 `Reference/VFX/DarkBeam.cs.source.txt`，SHA-256 `c6202028fa3c9f59e0310d6ec31725f997bc080b87cb73b0715f95900899b64b`。保留纯黑内核、翻涌球壳、暗环、吸入黑雾、黑芯/暗紫/薄雾射线、双螺旋、命中烟雾与地面侵蚀，Alpha Blend、无新增光源/Bloom。
- `DarkSkillVfx` 与 `Skills/DarkPresentation.cs` 接到既有唯一注册器：选中准备时 2.2 秒聚成约 0.4 米黑球并持续保持；确认使用不重建、不重置进度，蓄满后 0.35 秒停顿、0.14 秒伸展、1.6 秒射线与随后淡出。早点确认会完成剩余准备；对空只有黑球/动作。命中读取目标和地面快照，格挡/陷阱不生成目标侵蚀，不修改规则、技能资产、数值或音频。
- 陷阱原 2.55 秒视觉寿命短于新蓄力，增加显式 KeepPortalFor/KeepAliveFor 接口，仅在黑暗反击需要时延长视觉寿命并等待资源消失；沿用原反弹射线和受击/死亡链，默认陷阱寿命不变。
- 原演示点击、自动循环、相机震动、Shader.Find 未接入；三个 Resources 材质显式保留 URP Shader。随机数、粒子 seed、生成网格/贴图/材质归实例；FX 根、目标烟雾及地面坐标保持世界空间，取消和完成清理。
- 新 `Diagnostics/DarkBeamAcceptance.cs` 替换旧 darkReview 内联逻辑。更新 RUNBOOK、验证说明及来源文档。

### 实际验证

- **#326** 首次编译被同时新增的 LightNova/DarkOrb 常量实例调用 CS0176 阻断；对应任务自行修正，本次未编辑其源。
- **#327** 资产 **10/10**、运行 **53/56**。两处 Dark 断言失败是受击后头部移动约 0.026 米（应查确认瞬间目标快照）及反弹后尚未经过原 0.12 秒 Hit→Defeat（改等真实状态）。只修正测试与 Diagnostics 观测，不修改黑暗行为。第三处 Light 失败是并发 DarkOrb/Opaque.mat 第 30 行 YAML 错误，由对应任务修正。该批 Trap 6/6、Ice/SliceFlow 回归通过；整体源变化，自己的行为文件哈希一致。证据 `Generated/Validation/dark-beam-two-phase-20261007/20261007T111749Z/`。
- **#329 最终 DarkSkillVfxTests + TrapSkillVfxTests 12/12 全通过**，涵盖准备保持/返回释放、原实例继续使用、提前确认、实际选中目标和地面、对空、同级格挡、延长门户反弹、三席位、独立随机数和取消无迟发受击。证据 `Generated/Validation/dark-beam-two-phase-20261007/20261007T112300Z/`；整体源及本任务文件前后摘要一致。未声称全仓库测试通过。
- **#331 标准 Windows 构建通过**；证据 `Generated/Validation/20261007T112529352884Z/`。构建前后及实机结束后摘要匹配 `6089860cb78dca4713fdebbc38a9db746636c0d259e07acbe0b1b4c69c58f948`，回执 Matched。完整独立 Player 在 `Generated/Acceptance/dark-beam-two-phase-20261007/Player/`。
- **take-01 退出 0、DARK_VFX_PASS**；已查看全部 12 张实际 Player PNG，包含小黑点、黑雾汇聚、黑球保持、射线伸展/命中、目标地面侵蚀、陷阱返回与施法者受击、格挡无侵蚀、对空无射线及消散。Player 日志无脚本/Shader/资源异常。未作原音效专项试听。验收后光明任务继续改源，本次结果对应该 Player 副本，不作为后续光明源码通过的证明；本次行为文件保持一致。提交前仅将 DarkBeam.cs 的 CRLF 换行规范为 LF，逐行代码文本一致，未改行为；换行证据在 normalization.json。
- 解耦复查**通过**，范围为 DarkPresentation → DarkSkillVfx → DarkBeam 及 Trap 视觉保持接口。目标/命中只读快照；人物姿态与纯视觉职责分开；规则/UI/输入/相机无反向依赖；资源/随机数实例所有。回归证明一个实例清理不影响另一个、取消释放资源无迟发命中；世界地面锚点在施法者倒地仍水平。原陷阱门户调用是已有的技能交互，延长仅通过类型化接口完成。
- 证据与 verify/build/review 助手保留在 Generated 持久目录；本次临时缓存和活动登记完成后清理。只将本次源、材质/meta、原稿和文档差异本地提交，不推送；光明/净化差异保留给其任务。

## 下一步是什么

本次无必需未完成项。第 2 局从元素 → 初级元素 → 黑暗体验准备与使用。固定验收版本用上述 Player；复验参数 `-acceptanceCapture -darkReview -acceptanceOutput <全新绝对目录>`，先检查退出 0 与 DARK_VFX_PASS，再看准备/使用、反弹、格挡和对空 PNG。视觉后续调整以用户反馈为准。
