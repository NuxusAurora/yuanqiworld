# 旧版战斗规则移植（2026-09-20）

旧项目 `D:\Code\codex\codex-work\元气` 保持只读。本次依据其**当前磁盘快照**移植，不把旧文档中的规划项当作已实现规则。来源入口见 `OLD_PROJECT.md`；可运行 `rtk proxy python -X utf8 Tools/Validation/check_legacy_battle_snapshot.py 'D:\Code\codex\codex-work\元气'` 检查复制内容。

## 处理结论

| 类别 | 内容 |
|---|---|
| PORT | `Assets/Game/Battle/{Core,Skills,Rules,Resolution,Status,Logging,AI}` 的 52 个运行时 C# 文件；43 个技能资源、`SkillDatabase.asset`、`ClassicPropertyRules.asset`（34 条性质规则）及其 Unity `.meta`。复制到新工程的 `Assets/LegacyBattle/`、`Assets/Resources/Classic/`。原程序集名 `YuanQi.Battle` 保留，确保序列化引用解析。 |
| ADAPT | `SliceBattle` 成为旧规则控制器的 3D 场景适配层；全息卡确认走旧版技能可用性、目标验证、锁定、统一结算、周期库存、状态、资源与胜负。多枪逐发点选并分配全部枪数；神秘结算前选择元素；G 使用已获得的新月槽。 |
| ADAPT | 本地只有玩家 1 输入。F6 在首局行动前选择 2–6 人单人练习。双人世界遭遇沿用教学型电脑（每局元气），保留既有元气/单枪流程；3–6 人电脑使用旧版 `AiPracticeSession` 的 Normal 决策。没有本地双人轮流操作。 |
| ADAPT | 旧 AI 的候选生成会把神秘对空列为合法候选，但旧控制器在确认时明确拒绝。新工程复制文件 `AI/AiDecisionEngine.cs` 只改一处：排除该候选；3D 适配层也在确认前拒绝神秘对空。 |
| REFERENCE | 旧项目的音效、特效、卡面演出与 UI 仅作为参考；本次不新增音效或视觉特效。原有元气/单枪演出维持既有流程；其他技能通过结果文字、生命/元气/状态与目标反馈呈现。 |
| UNKNOWN | 线上联机的会话、同步与输入协议尚未接入新项目；本次没有声称完成线上多人。旧项目冒险地图、存档、剧情没有列入本次战斗规则移植。 |

## 普通对战目录勘误（2026-09-20）

43 个技能资源是完整旧版数据快照，不等于普通对战的可选目录。旧版 `BattleController.CreateDefaultSetups` 明确排除 `YuanWave1`–`YuanWave6` 和 `LeverRifle`，所以 3D 单人练习的参战配置与全息卡目录均只允许其余 36 个招式。七个冒险专属资源保留原样，旧规则程序集保持快照一致。

## 验证范围

### 冒险原地回合的可选约束（2026-09-28）

用户确认冒险模式使用现有人机结算、共享当前元气/生命，但上限 5；回合元气招式免费蓄气且不扣大世界恢复储备。`BattleParticipantSetup` 新增可选 `energyCapacity`（默认 `int.MaxValue`），`BattlePlayer` 在统一资源结算处限制容量，并在试算克隆保留该值。默认人机起始值、招式数据与伤害/防御规则不变。

`BattleController.BeginBattle(setups)`、`BattleState.CreateBattle` 与 `TeamAssignment` 增加可选 `allowLargeRoster`，仅冒险配置启用以容纳环视中所有可见敌人；普通对战的 2–6 人限制保留。名单与物理遮挡由 3D 层提供，经典规则不依赖 Unity 摄像机或碰撞。快照校验额外登记 `BattleParticipantSetup.cs` 与 `TeamAssignment.cs`，共七个明确受控差异；45 个数据资产仍保持旧版快照。

### 人机试算所需的受控差异（2026-09-22）

正式人机模式增加了 `BattleController`、`BattleState`、`BattlePlayer`、`SkillRuntimeState` 的显式试算克隆方法。克隆仅允许在本局无人锁定行动的 `PlayerInput` 阶段创建，复制回合、血量、元气、招式库存与刷新标记、状态和新月槽；规则、资源与结算器仍沿用移植版本。新 `DuelAiPolicy` 文件是独立策略层，不覆盖旧 AI。快照检查现把上述四个文件及原有 `AiDecisionEngine` 修正列为五处预期差异，数据资产仍逐一对照旧项目。

- 从旧项目复制并改写资产路径的六份规则测试位于 `Unity/Assets/Tests/EditMode/LegacyRules/`，覆盖经典结算、完整招式目录、性质克制、周期库存、团队保护及多人规则。
- 新项目测试覆盖全息卡选择、Duang 实结算、3 人电脑行动、多枪分配、神秘二次选择、新月槽，以及适配层的光明/黑暗、枪械分配与神秘目标边界。
- `check_legacy_battle_snapshot.py` 对比 52 个运行时文件和 45 个数据资产，并检查新工程 `.meta` GUID 唯一性；允许的运行时差异是 AI 候选修复、四个受控试算克隆文件及上述冒险容量/名单扩展，共七个文件。
