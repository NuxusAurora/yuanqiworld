# 当前状态（2026-09-14）

## 旧项目

- [REFERENCE] 旧工程位于 `D:\Code\codex\codex-work\元气`，Unity 版本 `6000.6.0f1`，本轮仅作只读参考。
- [REFERENCE] `Assets/Game/Battle/Core/BattleController.cs` 管理参战者、锁定行动、目标合法性和回合推进；`Assets/Game/Battle/Resolution/BattleResolver.cs` 按阶段统一结算。
- [REFERENCE] `Assets/Game/Battle/Skills/SkillDefinition.cs` 与 `Assets/Game/Data/Skills/*.asset` 保存技能数据；`SkillId.cs` 当前列出基础技能、元波与杠杆步枪等 ID。文档称“36 个经典技能”是早期口径，不等于当前 ID 总量。
- [REFERENCE] `Assets/Game/Adventure/ChapterOneContent.cs` 有八个 `IsImplemented=true` 的第一章节点，到“元贡运输道”；后五个节点 `IsImplemented=false`。这说明内容配置状态，不代表本轮实机复测。
- [REFERENCE] `Assets/Game/Adventure/AdventureSession.cs`、`AdventureCheckpoint.cs` 与 `FileAdventureProgressStore.cs` 负责进度、检查点和 JSON 文件保存。
- [REFERENCE] 旧仓库 HEAD 为 `7fbbcecdffc9103466e6f4f8a2f270a2626a5612`，开始时有 17 个已跟踪文件修改/删除及大量未跟踪本地产物。本轮不会改动或清理。

## 新项目

- [IMPLEMENTED] 已建立目录、设计与规则基线；`Tools/RuleResolver/rule_resolver.py` 可解析路径、Tag、显式覆盖和冲突，6 项 Python 单元测试通过。两份实际 Effective Rules 输出位于 `Design/EffectiveRules/`。
- [IMPLEMENTED] Unity 6000.6.0f1 新工程已创建，`Bootstrap`、`WorldPrototype`、`BattlePrototype` 场景已保存并加入 Build Settings。
- [IMPLEMENTED] 第一个可玩闭环已接通：“第三人称测试区 → 物理事件触发 → 独立 3D 战斗 → 元气蓄力 → 单枪行动 → 统一结算 → 胜负 → 返回世界原位置”。胜利事件在当前内存会话中防止重复触发。
- [IMPLEMENTED] `SliceBattle` 迁移了旧磁盘快照中 `Energy` 和 `SingleGun` 所需的最小规则：生命 1、初始元气 0、单枪攻防 1 且消耗 1、元气获得 1、合法目标、行动锁定、快照结算、对枪抵消和战斗结束。
- [IMPLEMENTED] EditMode 8/8、PlayMode 2/2、RuleResolver 6/6 通过；Windows Player 构建成功。画面检查覆盖世界、战斗、弹道、命中变色、倒地和返回；音频回环捕获覆盖元气、发射、命中三种占位声。
- [PLACEHOLDER] 场景角色、环境、动作、VFX 和程序化声音仍是原型资产，未达到正式美术或音频质量。
- [REFERENCE] Blender 可执行文件为 `C:\Program Files\Blender Foundation\Blender 5.2\blender.exe`，版本 `5.2.1 LTS`。
