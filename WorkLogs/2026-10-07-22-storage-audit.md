# 项目空间与多余产物检查（2026-10-07）

## 本次做了什么

- 用户要求检查多余构建、旧版本、临时产物、截图与视频。本次只检查，未删除任何既有文件，未运行 Unity/Player、构建或安装；只新增本记录及交接摘要。
- 范围：整个 `D:/Code/codex/codex-work/yuanqiworld/`，包括工作区根目录残留和 Git 子项目 `YuanQi_3D/`。工作区之外的旧《元气》、桌面成片、Windows Videos、Documents/Codex、全局工具/模型缓存未扫描。
- 统计时间：2026-10-07T22:41:30-07:00；99,539 个普通文件。统计使用文件逻辑长度（1 GiB = 1,073,741,824 字节），不是 NTFS 实际分配空间；未穿越重解析点。读取错误 0，跳过重解析点 0。后续文件变化可能改变结果，执行清理时必须复查。
- 开始时当前分支 `refactor/engineering-review-20260919` 工作树干净，workbook 无活动任务；只由主 Agent 执行。按 project-workbook、verification-before-completion 及 maintaining-handoff-docs 保存证据和交接。

### 空间分布

| 范围 | GiB | 文件数 | 判断 |
|---|---:|---:|---|
| 整个工作区 | 31.703 | 99,539 | 检查范围总量 |
| Git 子项目 | 31.602 | 97,494 | 主要占用在本地 Generated |
| 验收构建与媒体 | 25.416 | 39,603 | 含历史可复现环境和必要最终证据，不应整目录删除 |
| 验证输出 | 2.254 | 27,136 | 含旧隔离 Unity 工程、备份及日志/助手 |
| 活动工程 Unity 缓存 | 1.603 | 24,539 | 可重建；清理后重新导入和编译，需先关闭相关工具 |
| 正式 Builds | 0.671 | 818 | 保留正式 Player；三个独立样例原版也有文档入口 |
| Blender 制作源 | 0.516 | 333 | 正式制作资产，不能作为缓存删除 |
| Git 历史 | 0.569 | 339 | 正常版本库，保留；本次没有改写历史 |

### 可优先整理的项

| 项目 | 数量 / GiB | 建议与保留条件 |
|---|---:|---|
| 重复嵌套的独立样例构建 | 65 个目录，共 9.257 | Preview / EnvironmentSamples / StowawayBeach 在多个 Player 内反复出现。抽取其中 6 个完整目录（3 种原版及 death-bell/Player 内对应副本），逐文件 SHA-256 确认 3 对完全相同，共 0.424 GiB。其余同类目录是清理候选，未逐一内容比对；优先保留 Builds 中的原版入口。 |
| 旧隔离测试工程 Library | 1.056 | 不是唯一活动工程 Unity/；保留隔离源码、结果、XML/日志，关闭使用者后可清理其缓存。整个 door-isolated 为 1.232 GiB，不建议一并删除。 |
| 两处误生成的根目录 Library | 0.197 | 工作区 Library/ 与 YuanQi_3D/Library/；文档明确唯一 Unity 入口为 YuanQi_3D/Unity/。不是该活动工程缓存。 |
| Blender 自动备份 | 35 个，0.157 | 均为 .blend1；同名 .blend 存在后才可考虑清理。修改前后恢复点和中间生成稿仍有用途，不能仅按扩展名全删。 |
| 本地旧恢复归档 | 0.152 | 含未采用混元样稿及误建根工程配置；RUNBOOK 仍引用这些来源/评审，是否放弃恢复资料需单独决定。 |
| Generated/Temp | 0.017 | 含 2026-09-19 重构 before.zip 等旧恢复证据；体积很小。 |

### 旧版本 Player

- 找到 54 套 SingleGunSlice 构建目录，共 21.359 GiB。这里按包含 EXE 的目录递归统计，所以包含上述嵌套样例与部分复制进去的旧输出。
- 两个启动 cmd 及其回退链共涉及 6 套，合计 2.293 GiB。其余 48 套合计 19.066 GiB，是历史固定验收环境；不等于全部可以无损删除。旧版本若删除，相关历史记录的复验路径将失效；可以先归档，只保留需要的回归基线。
- **避免重复计数**：历史 Player 合计已经包含其中的嵌套样例，不能与样例重复空间再相加；截图/视频汇总也可能含 Player 下复制的旧输出。

当前应保留的构建入口：

| 路径 | GiB | 依据 |
|---|---:|---|
| `Builds/` | 0.671 | 正式构建；两个 cmd 最终回退 |
| `Generated/Acceptance/dark-trap-20261007/PlayerFinal/` | 0.243 | PreviewEffects 首选 |
| `Generated/Acceptance/recording-desk-20261007/PlayerExportFinal/` | 0.243 | RecordingDesk 首选 |
| `Generated/Acceptance/lightning-dragon-claw-20261007/PlayerFinal/` | 0.234 | PreviewEffects 回退 1 |
| `Generated/Acceptance/qing-vfx-20261007/Player/` | 0.670 | PreviewEffects 回退 2 |
| `Generated/Acceptance/vfx-preview-20261007/Player/` | 0.233 | PreviewEffects 回退 3 |

不在上述启动引用链中的历史目录清单（仅候选，当前全部保留）：

| 路径 | GiB |
|---|---:|
| `Generated/Acceptance/adventure-handling-isolated/Player/` | 0.163 |
| `Generated/Acceptance/airy-hud-runtime/` | 0.164 |
| `Generated/Acceptance/arena-v1/Player/` | 0.235 |
| `Generated/Acceptance/arena-v2/Player/` | 0.235 |
| `Generated/Acceptance/audio-motion-trace/Player/` | 0.126 |
| `Generated/Acceptance/dark-beam-two-phase-20261007/Player/` | 0.242 |
| `Generated/Acceptance/dark-trap-20261007/Player/` | 0.243 |
| `Generated/Acceptance/death-bell-20261006/Player/` | 0.666 |
| `Generated/Acceptance/death-bell-20261006/PlayerFinal/` | 0.666 |
| `Generated/Acceptance/dragon-claw-sync-20261007/Player/` | 0.545 |
| `Generated/Acceptance/dragon-claw-sync-20261007/PlayerFinal/` | 0.545 |
| `Generated/Acceptance/dragon-shield-20261007/Player/` | 0.545 |
| `Generated/Acceptance/dragon-shield-20261007/PlayerFinal/` | 0.545 |
| `Generated/Acceptance/dragon-shield-20261007/PlayerHeadFront/` | 0.545 |
| `Generated/Acceptance/duang-shield-20261007/Player/` | 0.545 |
| `Generated/Acceptance/duang-shield-20261007/PlayerFinal/` | 0.545 |
| `Generated/Acceptance/enemy-audio-release/Player/` | 0.235 |
| `Generated/Acceptance/enemy-footsteps-final/Player/` | 0.165 |
| `Generated/Acceptance/enemy-footsteps/Player/` | 0.164 |
| `Generated/Acceptance/fire-strike-20261007/Player/` | 0.242 |
| `Generated/Acceptance/frost-strike-20261007/Player/` | 0.670 |
| `Generated/Acceptance/frost-strike-20261007/PlayerFinal/` | 0.670 |
| `Generated/Acceptance/frozen-ice-block-20261007/Player/` | 0.670 |
| `Generated/Acceptance/frozen-ice-block-20261007/PlayerFinal/` | 0.670 |
| `Generated/Acceptance/gameplay-promo-audio/Player/` | 0.670 |
| `Generated/Acceptance/gameplay-promo-audio/PlayerFinal/` | 0.670 |
| `Generated/Acceptance/jump-blend/Player/` | 0.165 |
| `Generated/Acceptance/jump-recovery/Player/` | 0.165 |
| `Generated/Acceptance/light-nova-purification-20261007/PlayerFinal/` | 0.242 |
| `Generated/Acceptance/light-nova-purification-20261007/PlayerTake01/` | 0.242 |
| `Generated/Acceptance/light-nova-purification-20261007/PlayerTake02/` | 0.242 |
| `Generated/Acceptance/light-nova-purification-20261007/PlayerTake03/` | 0.242 |
| `Generated/Acceptance/lightning-dragon-claw-20261007/Player/` | 0.234 |
| `Generated/Acceptance/lightning-duang-preview-20261007/Player/` | 0.545 |
| `Generated/Acceptance/lightning-strike-thunderbolt-20261007/PlayerFinal/` | 0.242 |
| `Generated/Acceptance/lightning-strike-thunderbolt-20261007/PlayerTake01/` | 0.242 |
| `Generated/Acceptance/qing-vfx-20261007/PlayerInitial/` | 0.670 |
| `Generated/Acceptance/recording-desk-20261007/PlayerFinal/` | 0.243 |
| `Generated/Acceptance/recording-desk-20261007/PlayerInitial/` | 0.243 |
| `Generated/Acceptance/source-jump-final-v2/Player/` | 0.292 |
| `Generated/Acceptance/source-jump-final/Player/` | 0.292 |
| `Generated/Acceptance/source-locomotion-final/Player/` | 0.292 |
| `Generated/Acceptance/source-locomotion/Player/` | 0.292 |
| `Generated/Acceptance/zero-lower-face/Player/` | 0.670 |
| `Generated/Acceptance/zero-v07-chin/Player/` | 0.666 |
| `Generated/Acceptance/zero-v07-idle-clearance/Player/` | 0.666 |
| `Generated/Acceptance/zero-v07-neck/Player/` | 0.666 |
| `Generated/Validation/door-isolated/Builds/` | 0.127 |

### 截图、逐帧录制、视频与旧模型

- Acceptance 下 PNG/JPG/JPEG 共 15,078 个、4.466 GiB。这是扩展名汇总，其中也包含构建中复制的旧输出；正式贴图、参考四视图及 Unity PackageCache 不列为截图清理目标。
- 排除全部 Player 目录后，剩余验收 PNG/JPG/JPEG/MP4 为 15,013 个、4.585 GiB。本次核对媒体路径、大小与 take 归属，没有全量媒体哈希或逐像素比对；不同取景/时间的截图不自动判为重复，也不声称没有重复图片。
- 截图与原始录制帧的最大两组是 gameplay-promo-audio（6,522 张，约 1.310 GiB）及 recording-desk-20261007（2,166 张，约 0.595 GiB）。大量帧用于编码与诊断；保留最终 MP4、声音、script-recorded.json、时间表、验证结果及代表截图后，可整理旧 take 的原始帧。
- 仅宣传片 take-01/02/03 加录制台 take-01/02/03-small 的整个目录合计 1.607 GiB（含帧、音频、旧成片及少量日志）。它们是较早阶段，不是当前 final 成片；清理时仍应留下必要失败诊断，不直接按整个目录删除。
- 录制台 take-02 的 movie.mp4 约 49.15 MiB，take-03-small 约 37.03 MiB，range-limiter-probe.mp4 约 23.09 MiB，属于早期输出/试验；take-04-final/movie.mp4 约 31.84 MiB 是最终验收成片，应保留。整体视频占用远小于原始帧及 Player 副本。
- Blender/Characters 仍有 ZeroReferenceSculpt_v02/v03/v04/v05、ZeroHighDetail_v06、旧 ZeroV04Game 制作源和评审图。它们是可追溯的历史资产，大部分已跟踪；保留当前 ZeroModular_v07/、Parts/HunyuanSource、四视图与制作回执。Unity 的 ZeroV04Game.fbx / ZeroV04Visual.prefab 是当前 v07 沿用的兼容入口，**不能按 v04 名字删除**。
- 35 份 .blend1 中有 32 份同目录存在同名 .blend；另 3 份位于 Generated/Validation/zero-lower-face/intermediate-backups/（lower_face、ZeroModular_v07、ZeroModular_v07_Game），没有同目录的 .blend，它们是专门转存的中间恢复点，不能按普通自动备份直接删除。
- Git 跟踪文件共 2,244 个，当前文件逻辑大小约 0.561 GiB（不含 .git 历史）。大头来自忽略的本地产物，不需要通过删正式源码/素材或改写 Git 历史节省空间。

### 抽样确认完全相同的样例构建

以下指纹包含目录内全部相对文件名、长度与文件 SHA-256；同组内容完全相同。代表目录优先选正式 Builds 路径；每组其余路径是可整理的重复副本，不代表各父 Player 整体相同。

- 指纹 `ac2eff53fe9b680cecf6ccbfff71abb9934fffbfc54569eb9c8ae8ea7dc8dde4`：2 份，每份 0.143 GiB，重复部分 0.143 GiB。
  保留代表：`Builds/EnvironmentSamples/`。其余：
  - `Generated/Acceptance/death-bell-20261006/Player/EnvironmentSamples/`
- 指纹 `72de7c5735b9f36f633720de6ff0b022b73aea6cd4c49d72eac6c5be012c06dd`：2 份，每份 0.125 GiB，重复部分 0.125 GiB。
  保留代表：`Builds/Preview/`。其余：
  - `Generated/Acceptance/death-bell-20261006/Player/Preview/`
- 指纹 `6937d02c5466642caae15c2767147a9ff66f35bb5dde4adc451929a00b1334aa`：2 份，每份 0.156 GiB，重复部分 0.156 GiB。
  保留代表：`Builds/StowawayBeach/`。其余：
  - `Generated/Acceptance/death-bell-20261006/Player/StowawayBeach/`

### 实际验证与边界

- 文件系统扫描完成且无读取错误。对当前 6 套启动相关版本逐一确认 EXE、SingleGunSlice_Data、UnityPlayer.dll、MonoBleedingEdge 与 build-receipt.json 存在；回执 source_provenance=Matched 是原构建信息，本次没有重新验证游戏运行或最新源码。
- 读取最终 DARK_TRAP_PREVIEW_PASS 与 RECORDING_DESK_PASS 结果文件，仅核对证据归属，不把旧 PASS 当作本次运行。核对当前 PreviewEffects.cmd / RecordingDesk.cmd 和 RUNBOOK；三个独立样例在 Tools 的 README 中有独立入口。
- 6 个完整代表性样例目录哈希读取 1,166 个文件，读取错误 0。起初尝试全量样例哈希，因磁盘读取较慢停止该任务自建只读进程，转为代表性完整目录核验。这里只断言上述 3 对内容相同；未对其余样例及媒体完成全量哈希，也没有断言所有历史 Player 完全相同。
- 扫描时未见 Unity Editor 或游戏 Player 进程，存在绑定当前 Unity/ 的 MCP CLI 连接；活动与隔离工程均未见 UnityLockfile。这不是清理锁，实际删除缓存前仍需重新确认使用者与进程。
- 只做空间审计及文档记录，不涉及游戏功能、UI、运行依赖或解耦变更；未运行 Unity 测试/构建，未删除既有构建、素材、截图或视频。审计临时脚本与统计在任务专属 TaskCache 中，保存本记录后清理；不把临时统计和生成输出加入 Git。
- 收尾复查发现并发录制台修改（Recording 模块、测试、设计和 workbook）及自动推送规则维护登记；全部保留，不归入本次检查提交。本次尺寸是上列时间的快照，随后新增构建/媒体需重新盘点。共享 HANDOFF 仅提交本次审计段落，独立索引限定本次两份文档；不改变其他任务暂存状态。

## 下一步是什么

- 本次“检查”已完成。若后续要求清理，先重新统计并核对当前 cmd 引用及运行占用；优先处理上述同内容样例副本与误建/隔离缓存，保留正式 Builds 的三种样例、所有当前入口及最终验收证据。
- 更大幅度减容时，单独确定历史 Player 的保留基线，归档其余 48 套；同步记录旧路径已归档，保留源码/回执/结果/日志和代表视听证据。之后再整理旧录制 take 原始帧；本次未执行这些删除。
- 为后续避免增长：复制 Player 时明确复制该程序的 EXE/Data/运行依赖/回执，排除其他独立样例与旧录制输出；成功导出后约定原始帧的保留期限。属于后续建议，本次未修改构建或录制代码。
