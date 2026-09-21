# 枪口在锁定前后跟随准星（2026-09-21）

## 本次做了什么
- 修复未锁定时枪口不随水平视线移动：备枪且未锁定目标期间，每帧使用当前准星射线作为 `TwoHandGunPose` 的瞄准输入；锁定后继续使用目标胸口坐标。
- 新增 PlayMode 回归，覆盖自由转头后的枪管方向、三人侧向目标锁定，以及默认双人越肩镜头稳定后的枪管方向。修复前自由枪管与准星相差 29.12°；修复后全部通过。
- 完整验证 `Generated/Validation/20260921T093350052158Z/` 通过：EditMode 141/141、PlayMode 62/62、Windows 主构建成功。
- 可见 Player `Generated/Acceptance/gun-aim-follow-20260921-01/` 为 PASS；已查看 `target-free-aim.png` 和 `target-locked.png`，锁定前后实体枪管均朝向对手，锁定后没有朝向地板。

## 下一步是什么
- 重启 `Builds/SingleGunSlice.exe`，真人体验自由转头与锁定切镜时肩、肘、手腕的连续性；如需微调，只调整持枪表现，不改变目标确认与战斗规则。
