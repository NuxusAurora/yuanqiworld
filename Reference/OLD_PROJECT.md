# 旧项目只读参考

- 路径：`D:\Code\codex\codex-work\元气`
- 权限：**READ ONLY**；不要修改、移动、删除文件，不在该目录开发 3D 版。
- 开始时 HEAD：`7fbbcecdffc9103466e6f4f8a2f270a2626a5612`，工作区已有未提交修改及大量本地产物。其内容可能比提交版本新，引用时标明“当前磁盘快照”。
- Unity 版本：`ProjectSettings/ProjectVersion.txt` 写明 `6000.6.0f1`。

## 第一阶段查阅入口

| 主题 | 旧项目相对路径 |
|---|---|
| 玩法事实 | `docs/当前玩法说明.md`、`docs/classic-rule-decisions.md` |
| 第一章状态 | `docs/冒险模式第一章交接文档.md`、`Assets/Game/Adventure/ChapterOneContent.cs` |
| 战斗控制与状态 | `Assets/Game/Battle/Core/BattleController.cs`、`BattleState.cs`、`BattleAction.cs` |
| 结算与规则 | `Assets/Game/Battle/Resolution/BattleResolver.cs`、`Stages/`、`Assets/Game/Battle/Rules/` |
| 技能 | `Assets/Game/Battle/Skills/SkillDefinition.cs`、`SkillId.cs`、`Assets/Game/Data/Skills/` |
| 第一章遭遇 | `Assets/Game/Adventure/AdventureEncounter.cs`、`AdventureBattleSession.cs` |
| 冒险进度 | `Assets/Game/Adventure/AdventureSession.cs`、`AdventureCheckpoint.cs`、`FileAdventureProgressStore.cs` |
| UI | `Assets/Game/UI/Battle/LocalDebugBattleUI.cs`、`BattleSceneInstaller.cs` |
| 验证 | `Assets/Tests/EditMode/`；历史 `TestResults/` 仅作记录，不能代表当前代码通过。 |

当前目录里 `GPT_REVIEW_PACKAGE/` 是旧工作区的审查资料，可辅助定位；与当前源码不一致时以实际源码和明确确认的规则为准。
