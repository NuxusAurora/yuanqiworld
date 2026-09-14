# 单枪纵向切片 Implementation Plan

**Goal:** 从 Bootstrap 进入元初岛测试区，以第三人称移动触发单枪战斗，统一结算后返回原位置。

**Architecture:** 纯 C# 的 1v1 战斗核心持有锁定行动、资源和回合结果；场景组件只处理输入、切换和 3D 反馈。跨场景会话保留事件 ID 与世界位置，不作为持久化存档。

**Tech Stack:** Unity 6000.6.0f1、C#、Unity Test Framework、内置 uGUI 与程序化占位音效。

## Global Constraints

- 旧项目只读；仅迁移当前磁盘快照中 `Energy`、`SingleGun` 所需行为。
- 初始生命 1、元气 0；双方行动全部锁定才扣资源和结算。
- 单枪攻击/防御 1，消耗元气 1；元气攻击未指定、防御 0、获得元气 1。
- 场景保留合法目标、确认、战斗结果和返回位置；音画为来源清楚的原型占位。

---

### Task 1: 单枪核心与回归测试

**Files:** `Unity/Assets/Game/Battle/SliceBattle.cs`、`Unity/Assets/Tests/EditMode/SliceBattleTests.cs`

- [ ] 先写测试：无元气不能出单枪；单方确认不改变血量/资源；单枪对元气造成 1 伤害；单枪互指抵消；非法目标和重复确认被拒绝；对空只改变自身资源。
- [ ] 跑 EditMode，观察目标行为因缺失而失败。
- [ ] 实现最小的行动验证、锁定、快照结算、结果和回合推进。
- [ ] 重跑 EditMode，确认全部通过。

### Task 2: 世界会话与场景流程

**Files:** `Unity/Assets/Game/World/WorldBattleSession.cs`、`Unity/Assets/Game/World/WorldPrototypeController.cs`、`Unity/Assets/Game/Bootstrap/BootstrapController.cs`、`Unity/Assets/Tests/EditMode/WorldBattleSessionTests.cs`

- [ ] 先写测试：事件开始保存场景和位置，结算/放弃可返回；成功事件防重复，错误 ID 不可消费。
- [ ] 跑 EditMode，观察失败。
- [ ] 实现内存会话、第三人称移动、事件触发和异步场景桥接。
- [ ] 重跑 EditMode，并用 PlayMode 走场景切换。

### Task 3: 战斗表现和运行验收

**Files:** `Unity/Assets/Game/Battle/BattlePrototypeController.cs`、`Unity/Assets/Editor/YuanQi3DSliceScaffold.cs`、三份 `Unity/Assets/Scenes/*.unity`

- [ ] 用 Unity 编辑器脚本装配原型场景及 UI；战斗界面显示技能、目标、元气、阶段与结果。
- [ ] 以结算结果播放 3D 攻击/命中反馈和程序化占位声，返回世界。
- [ ] 跑 Unity 编译、EditMode、PlayMode，并实际检查画面与声音；记录未能直接验证的项目。
- [ ] 更新 `HANDOFF.md`，验证完成后新建一份 `WorkLogs/` 记录。
