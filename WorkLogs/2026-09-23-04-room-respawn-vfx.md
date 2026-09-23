# 进入游戏与返回房间的复活特效（2026-09-23）

## 本次做了什么

- 新增 `RoomRespawnVfx`：角色在三门房间出现时播放约 1.25 秒的脚下扩散光环、向上收束光环、光点及柔光，随角色移动并自动清理。
- `MainRoomModeController` 在大厅场景加载完成后触发一次，因此启动界面的“进入游戏”和人机对战返回房间共用同一效果；未修改战斗结算或移动数值。
- 新增 PlayMode 用例覆盖两条路径及清理，并为可见 Player 增加 `-respawnReview` 三阶段截图。
- 最终验证：EditMode `153/153`、PlayMode `72/72`，`Generated/Validation/20260923T080711688255Z/`；Windows Player 构建成功，`Generated/Validation/20260923T080604248353Z/`。可见 Player 验收 `Generated/Acceptance/respawn-20260923-01/` 退出 0、`result.txt` 为 `RESPAWN_PASS`；三张截图已逐张检查。
- 首轮完整 PlayMode `69/72` 是同期枪械瞄准测试读取无 Renderer 的 `Head` 所致；该组代码不是本次改动，后续同工程回归 `72/72`。其他枪械、地形和 Build Settings 工作树改动未纳入本任务。

## 下一步是什么

- 在 `Builds/SingleGunSlice.exe` 里实际体验进入游戏和战斗返回时的亮度与节奏；若有美术反馈，以 `Generated/Acceptance/respawn-20260923-01/` 三张截图为参照调整光环、光点和持续时间。
