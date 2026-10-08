# 《元气》3D 项目协作约定

本目录是独立的新 3D 工程。旧项目 `D:\Code\codex\codex-work\元气` 只能读取；未经用户明确授权，不修改、移动或删除旧项目文件。

每次新会话开始处理本项目时，先读本文件、`HANDOFF.md`，再按文件名降序读取 `WorkLogs/` 中最新的一份工作记录（排除 `README.md`）。由此确认最新完成内容和下一步；历史记录仍可按需查阅。

新 Agent 随后读 `RUNBOOK.md`，直接取得唯一 Unity 工程入口、当前环境的验证与构建命令、Windows Player 路径、结果位置和常见启动限制；更细的验收步骤再查 `Tools/Validation/README.md`。

## 特效演示接入（默认执行）

新增或修订战斗特效、维护特效演示目录时，Agent 默认读取并执行项目 skill [yuanqi-vfx-preview](.agents/skills/yuanqi-vfx-preview/SKILL.md)，无需用户另行点名或手动调用。以下核心要求直接生效；参数示例、特殊配方边界及详细步骤见该 skill，当前命令和产物路径见 RUNBOOK“一键特效预览”。

- 每个新增特效维护可独立观看的单招案例；修订已有特效更新原案例，按实际变化补充格挡、反杀等必要联动。配方入口为 `Unity/Assets/Game/Preview/VfxPreviewCatalog.cs`，使用唯一稳定 ID、真实 SkillId 与合法目标，复用目录自动生成按钮的机制。
- 由独立预览配方按现有规则自动准备元气、目标与双方招式，默认观看入口为启动页“特效预览”或 `PreviewEffects.cmd`，不要求用户逐回合蓄气或手打操作。元气消耗和战斗规则仍由各自逻辑测试验证，不改领域状态或伪造结果。
- 复用正式战斗演出与唯一注册器的每角色处理器；保持选中准备、确认出招及用户要求的实例复用，验证切换、重播、暂停/速度、取消和离场清理，不读写正常 GameSession 或留下迟发效果。
- 按 Unity 队列规则运行受影响的配方和演出测试，构建后从本次完整固定 Player 实际点选新增/修订案例，检查准备、出招、接触/结果、消散及界面布局；音效改动须实际试听。自动化入口为 `-acceptanceCapture -vfxPreviewReview`，必要时补新案例覆盖，旧案例 PASS 或编译通过不能代替新案例的视听验收。
- 实际验收后更新 `PreviewEffects.cmd` 的优先路径指向本次已验证的完整 Player 副本，确认入口包含新案例，保留可用回退和旧证据；按项目约定保存交接、WorkLog 和本地提交。
- 用户明确限定素材或交付阶段时按其范围执行，未完成的运行接入与视觉验收如实记录；纯编写/修订 skill 或 Agent 文档仅做文档校验，不触发运行时接入或 Unity 构建。

## 验证与其他协作约定

并发验证默认约定（用户 2026-09-28 明确要求）：本项目停用“源码摘要改变就退出、拒绝回执或强制重建”的规则。构建期间或构建完成后源码变化，继续验证已有产物，仅记录差异并在最终人类报告中简短说明；不得把该结果称为后续源码已通过。构建期间变化时，产物的精确源码对应关系标为未确认。真实编译失败、缺少产物、崩溃和测试断言失败仍正常报错，Unity 队列规则继续执行。共享输出可能被覆盖时使用完整独立 Player 副本；用户明确要求验证最新源码时再构建。个人技能 `C:/Users/jacky/.codex/skills/continue-testing-on-source-change/SKILL.md` 提供执行细节，本段即项目默认规则，无须显式调用技能。

对 `Unity/` 运行 Unity Editor 批处理测试、配置或构建时，默认先使用个人 skill `unity-test-queue` 的 `queue.py run --project Unity -- <原命令>` 领号；`Tools/Validation/validate.py` 的 `test`、`configure`、`build`、`all` 都遵守此规则。即使当前没有 `UnityLockfile` 也先入队，确保并发任务按号执行。完整命令、查号和异常恢复见 `RUNBOOK.md`。

普通任务直接从本文件、`RUNBOOK.md`、交接和相关设计/参考文档确认约束；不需要运行 RuleResolver、组合 Tag 或输出 Effective Rules。`Rules/` 中非音频条目保留为历史参考。音效制作例外：`Tools/AudioPipeline/audio_pipeline.py` 仍读取 `Rules/Audio/` 和配方引用的 Tag，经 RuleResolver 生成声音参数与来源记录；修改这些输入时按 `Tools/AudioPipeline/README.md` 验证。

制作静态特效实体、岩石、断崖或地形模块，且需要 AI 模型初稿时，读取项目 skill `.agents/skills/yuanqi-hunyuan3d-asset/SKILL.md`：先自行生成同一物体的多角度参考图，在混元 3D 的 MV 模式生成带纹理 GLB，经过 Blender 微调后接入 Unity 验收。具体入口、模式切换、资产整理和检查步骤由该 skill 与 `Tools/BlenderAutomation/HUNYUAN3D_LOCAL.md` 给出；已有可用资产或用户限定交付阶段时按实际需求调整。

制作或修订可绑定/带动画的角色、分件重生成或把角色接入其他项目时，使用可复用 skill `hunyuan3d-character-pipeline`。项目源位于 `.agents/skills/hunyuan3d-character-pipeline/SKILL.md`，个人安装位于 `C:/Users/jacky/.codex/skills/hunyuan3d-character-pipeline/SKILL.md`。它覆盖完整四视图、部件四视图、逐件混元生成、Blender 共享骨架/蒙皮/精修、动作与挂点适配、派生导出及引擎验收；目标项目的比例、骨架、预算和引擎约定优先，不直接套用 Zero 的坐标或 52 骨参数。

使用本机 EarthBuilder 生成地形、道路、水体或环境原型时，先读个人 skill `$earth-builder` 和 `D:\tool\earth-builder` 的当前 `README.md`、`RUNBOOK.md`、配置契约及生成器。工具工程是独立上游；在本项目接入时，将适配器和输入、输出限定在对应功能的 `Unity/Assets/` 子目录，核对硬编码路径、程序集、URP 与演示 Explorer 的差异。生成前检查目标输出及未保存场景，不覆盖正式游戏入口或其他任务的资产；Unity 批处理仍按本项目队列规则执行。不得把工具的自然语言、GIS 或参考图接入计划写成已实现功能。入口与验证说明见本项目 `RUNBOOK.md` 的 EarthBuilder 小节。

旧版出现过的技能、角色、事件、数值和剧情，先查 `Reference/OLD_PROJECT.md` 指向的旧源码及资源，再决定 PORT、ADAPT、REPLACE、REFERENCE、REMOVE 或 UNKNOWN。3D 化默认先改变表现，不擅自改动已确认的核心玩法和战斗规则。推断与未确认内容分别标记 `[INFERRED]`、`[UNKNOWN]`，不得冒充事实。

领域边界：战斗继续遵守已确认的行动锁定与统一结算；UI 保留合法目标及确认步骤。普通世界事件保留独立战斗；海滩冒险按 `Design/ADVENTURE_COMBAT_2026-09-28.md` 在原场景冻结并进入回合，不重排位置。Adventure 通过 Slice/Flow 组合层连接 World、Battle 与 UI，不向这些模块添加反向依赖。动画的玩法事件与视觉片段分开，VFX 不重新定义玩法数值；模型从 Blender 接入 Unity，音频记录来源和许可并在运行时试听。既有角色/剧情先核对旧来源，新增剧情事实需用户确认。联机协议在明确规划前只作参考；适配旧存档先核对格式并拒绝无效进度。详见 `Design/TARGET_STATE.md`、`Reference/BATTLE_RULES_PORT.md` 和各领域现有资料。

改动后按静态、逻辑、Unity 运行、玩法及视听层级验证。技术检查通过不等于审美通过。每次完成任务报告改了什么、原因、实际验证和遗留问题；在 `HANDOFF.md` 更新交接状态。

UI 硬性约定（用户 2026-09-28 明确要求）：禁止大面积黑色或近黑色矩形底板，包括章节、HUD、操作说明、剧情字幕和开场遮幅；不得以高透明度黑框替代设计。优先使用无底板分组、暖白文字及轻描边/阴影、细线和少量低饱和强调色。操作说明按需展开，剧情与普通提示避免堆叠；重要错误仍须可见。新 UI 或改版必须检查实际 Player 截图，不能仅以编译或测试通过作为视觉验收。通用轻量控件入口为 `Unity/Assets/Game/Common/SliceUi.cs` 的 `HudGroup/HudLabel/HudRule`。

每次工作完成后，必须在 `WorkLogs/` **新建一个独立的 Markdown 文件**，写明“本次做了什么”和“下一步是什么”。按 `YYYY-MM-DD-NN-简短主题.md` 命名，同一天的 `NN` 递增；不得覆盖或复用旧记录。写入前先完成本次验证，记录实际结果。格式见 `WorkLogs/README.md`。

本目录是 Git 仓库根目录。完成已授权的任务并验证后，更新 `HANDOFF.md`、新增 WorkLog，检查将要提交的文件，然后在当前工作分支创建本地提交；本地提交不需要另行询问用户。只暂存本任务相关的源码、资产、Unity `.meta`、规则和文档，排除缓存、构建产物、临时文件及密钥。提交前运行 `rtk git diff --cached --check` 并检查暂存清单；遇到失败先定位原因，不能因检查或提交失败而把未提交工作描述为已完成。若用户明确要求保留未提交状态，则遵从该要求。完整工作完成后，遵循总规则 `C:/Users/jacky/.codex/AGENTS.md` 的“Git completion”自动推送当前工作分支一次；失败立即停止并汇报用户，同一远端和分支未经用户明确要求不再次尝试。用户明确要求不推送或仅本地提交时，遵从该要求。

第一轮只搭建基础设施、原型场景入口和纵向切片计划，不提前制作完整大世界。
