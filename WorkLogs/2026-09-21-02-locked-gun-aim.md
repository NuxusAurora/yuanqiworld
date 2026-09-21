# 锁定后实体枪管对准目标（2026-09-21）

## 本次做了什么
- 定位到目标锁定只冻结相机和头部，未把锁定目标传给双手持枪姿态；弹丸与特效在开火时单独朝目标旋转，所以规则命中正常而实体枪口可见偏离。
- 锁定人物后把目标胸口世界坐标传入 `TwoHandGunPose`，右手沿瞄准方向布置，并用实际 `GripAnchor → MuzzleAnchor` 枪管误差迭代校正；左手继续跟随最终右手姿态贴合握把。
- 在取消锁定、切换招式/人数、新月选择和结算推进时清除瞄准点；开火时按每发目标更新瞄准点。战斗规则、伤害和输入确认逻辑未改。
- 新增三人站位 PlayMode 回归。修复前实体枪管偏离第三名目标约 30.88°，修复后要求小于 4°，并继续验证支撑手贴合握把。
- `Generated/Validation/20260921T074534947918Z/`：EditMode 141/141、PlayMode 60/60。补充锁定后支撑手接触断言的最终完整配置、测试和主构建 `Generated/Validation/20260921T075401508657Z/` 成功。
- 可见 Player `Generated/Acceptance/gun-lock-aim-20260921-01/` 退出 0，`result.txt` 为 PASS；已查看 `target-locked.png`、`battle-shot.png` 和 `selection-twohand-contact.png`。虚拟输入和自动角度量测不冒充真人手感验收。

## 下一步是什么
- 重启 `Builds/SingleGunSlice.exe`，真人体验两人及多人侧向目标锁定，重点确认肩、肘、手腕转向是否自然；如需美术微调，以本轮角度回归和截图为基线。
