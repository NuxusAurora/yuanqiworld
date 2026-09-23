# 同步结算、死亡模板与头顶投雷（2026-09-23）

## 本次做了什么

- 双方动作改为同一结算节拍启动，并行等待各自完成；多发枪弹分别管理，取消时清理。死亡角色复用既有 `Hit → Defeat` 动画，范围及未制作动作技能造成的死亡也进入该模板。
- 闪电动作改为右手与雷枪举过头顶，短暂停顿后像标枪一样前挥掷出；投掷方向按导入骨架的实际左右侧计算，对空仍不投掷。
- Unity 队列 `#57`：`Generated/Validation/20260923T133511866334Z/`，EditMode 155/155、PlayMode 87/87；包含同步起手、手位、挥臂及死亡模板用例。队列 `#60`：`Generated/Validation/20260923T134301435563Z/`，Windows Player 构建成功。
- `Generated/Acceptance/lightning-simultaneous-20260923-01/`：可见 Player 退出 0，`LIGHTNING_VFX_PASS`；已查看头顶蓄势与直线飞行截图。并发的陷阱、地形、桥梁和枪械工作树改动未纳入本任务。

## 下一步是什么

- 在 `Builds/SingleGunSlice.exe` 正式对战中真人查看双方同时出手、倒地与雷枪投掷的完整连续节奏；若需要调整，从 `LightningSkillVfx.cs` 的举手停顿和 `BattlePresentationPlayer.cs` 的命中时点入手。
