# 手枪锁定后瞄准目标头部（2026-09-23）

## 本次做了什么

- 将手枪锁定时的目标点从角色根节点上方 1.15 米改为可见头部网格中心；锁定镜头、持枪双手姿态与可见弹丸使用同一头部目标点。非枪招式仍使用原来的躯干点，战斗命中与伤害结算未改。
- 更新 PlayMode 用例，检查实际枪管、镜头准星与弹丸方向指向头部，并检查锁定后头部准星仍可识别人物用于右键确认。
- 手枪聚焦 PlayMode `10/10`，完整 EditMode `153/153`、PlayMode `72/72`，证据为 `Generated/Validation/head-aim-focus.xml` 和 `Generated/Validation/20260923T080711688255Z/`；新增右键目标识别断言 `1/1`，见 `Generated/Validation/head-aim-confirm.xml`。
- 最终 Windows Player 构建成功，见 `Generated/Validation/20260923T081300225981Z/`。可见 Player `-aimPoseReview` 退出码 0，`Generated/Acceptance/head-aim-20260923-01/result.txt` 为 `CAPTURE_COMPLETE`；已查看锁定画面、侧面姿态与握把近景。该画面采样由诊断组件直接选择目标，不代表真人鼠标手感验收。
- 验证过程中同工程另一轮 PlayMode 和构建占用过 Editor，待其结束后再独立完成本次聚焦、完整回归及最终构建。地形、港口桥、Animator Controller 与 Build Settings 的既有工作树改动未纳入本次任务。

## 下一步是什么

- 在最终 `Builds/SingleGunSlice.exe` 的正式人机对战中由用户体验锁定目标、右键确认和射击画面；如需微调枪口抬高幅度或锁定镜头构图，以 `Generated/Acceptance/head-aim-20260923-01/target-locked.png` 为参考反馈。
