# 人机门走入式入口（2026-09-22）

## 本次做了什么

- 把 `MainRoom` 入口改为角色用 WASD 移动、Shift 跑步，镜头跟随；靠近人机门才提示按 E。远处按 E 无效。
- 人机门原单片门在运行时分为左右门扇，按 E 后分别滑开，露出黑暗入口；按 E 时仍留在房间，角色走入已打开的入口后才切到人机对战。移除鼠标点门和界面按钮触发。
- 增加独立 PlayMode 门交互用例和可见 Player 门口验收驱动，检查关门、开门、持续按 W 走入三个关键时刻。更新人机模式说明与场景生成器注释。
- 聚焦 PlayMode 测试先因角色不能移动而按预期失败，完成实现后通过。最终原工程 PlayMode `68/68`，结果在 `Generated/Validation/door-main-playmode.xml`。隔离工程 EditMode `153/153`，结果在 `Generated/Validation/door-isolated/editmode.xml`。
- 原工程 Windows Player 构建成功，回执在 `Generated/Validation/20260923T035014766713Z/`。Player 运行退出码 0，`Generated/Acceptance/door-main-final-20260922/result.txt` 为 `DOOR_PASS`，日志有 `YHRS_MAIN_ROOM_DOOR_PASS`；已查看关门和开门截图，黑暗入口清晰可见。
- 首轮隔离工程 PlayMode `67/68`，唯一失败属于同时进行的角色动画测试；后续原工程最新状态完整 PlayMode `68/68`，门相关用例均通过。

## 下一步是什么

- 在最新 `Builds/SingleGunSlice.exe` 中由玩家实际行走体验门口距离、镜头与开门节奏；根据体验再调移动速度和门扇动画。
