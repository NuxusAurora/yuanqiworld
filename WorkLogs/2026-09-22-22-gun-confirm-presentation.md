# 确认枪击后被收枪的修复（2026-09-22）

## 本次做了什么

- 定位到 `BattlePrototypeController.AfterAction` 的整轮演出判定：当电脑使用 `Duang` 等尚无动画的招式时，即使玩家选择了枪击，整轮也被判为无演出，转而执行 `CancelGunSelection`，因此玩家看到把枪插回枪套。
- 调整条件：双人结算只要包含枪击，就运行已有的 `BattlePresentationPlayer` 射击演出；非枪招式的原有推进路径不变。未改战斗伤害或 AI 决策。
- 在 `GunSelectionTests` 增加“玩家单枪、对手 Duang”的 PlayMode 用例；修改前稳定失败，原因是确认后 `IsPresenting == false`，修改后通过并确认生成弹丸。
- 完整测试结果：EditMode `153/153`、PlayMode `69/69`，记录在 `Generated/Validation/20260923T045555555053Z/`。Windows Player 构建成功，记录在 `Generated/Validation/20260923T045912172245Z/`，程序为 `Builds/SingleGunSlice.exe`。
- 首次放宽条件时，完整 PlayMode 出现“新月”用例失败；将条件收窄到枪击后完整重跑通过。Unity 批处理自动重写的无关 Animator Controller 序列化变化已恢复。工作区原有地形改动未纳入本任务。

## 下一步是什么

- 在最新 Windows Player 的正式人机对战中，选择枪击并遇到电脑非枪招式时实看射击画面、音效和手感；本轮的自动测试证明弹丸和流程，尚未做真人可见操作验收。
