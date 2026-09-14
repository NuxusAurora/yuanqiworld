# 第一阶段旧系统映射（2026-09-14）

| 旧入口 | 依据 | 新边界 | 决定 |
|---|---|---|---|
| `BattleController.BeginBattle/ConfirmAction/ResolveRound` | 旧 `Assets/Game/Battle/Core/BattleController.cs` | 未来 `Unity/Assets/Game/Battle/Core` 及世界战斗桥接 | PORT / ADAPT |
| `BattleResolver.Resolve` 与八个结算阶段 | 旧 `Assets/Game/Battle/Resolution/` | 未来新工程的纯战斗核心 | PORT |
| `SkillDefinition.ToSpec`、`SkillDatabase`、`Assets/Game/Data/Skills` | 旧技能源码与资产 | 未来新工程技能资产 | PORT / ADAPT |
| `PropertyRuleSet` 和 `ClassicPropertyRules.asset` | 旧规则源码与资产 | 未来新工程规则资产 | PORT / ADAPT |
| `ChapterOneContent.Nodes` | 当前磁盘快照八个可用节点、五个禁用节点 | 世界事件配置 | REFERENCE / ADAPT |
| `ChapterOneEncounters` | 旧 `AdventureEncounter.cs` | 战斗触发上下文 | ADAPT |
| `AdventureSession`、`AdventureCheckpoint`、`FileAdventureProgressStore` | 旧冒险领域与 JSON 文件存档 | 世界进度与返回点存档 | ADAPT；旧档兼容 UNKNOWN |
| `LocalDebugBattleUI`、`BattleSceneInstaller` | 旧 IMGUI 与单场景接线 | 3D 世界/战斗 UI、场景装配 | REPLACE |
| `BattlePlaybackController` 与 2D 技能特效 | 旧表现代码与资源 | 3D 动画/VFX/音效事件 | REFERENCE / REPLACE |
| `NetworkBattleRuntime` | 旧联机入口 | 后续独立范围 | REFERENCE |

本表是迁移判断，不表示任何旧代码已经复制进新 Unity 工程。开始每项 `PORT` 前需读取对应旧测试和数据资产，并运行新旧等价行为测试。
