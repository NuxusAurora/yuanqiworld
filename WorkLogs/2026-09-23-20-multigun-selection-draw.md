# 多枪首次选目标与拔枪过渡修复（2026-09-23）

## 本次做了什么

- 排查双枪选卡后的首次目标分配：PlayMode 证实左键对应的分配入口没有锁定行动、生成弹丸或枪口闪光。提前开火的画面来自上膛流程在尚未确认行动时切入 `Fire` 动画。
- 上膛改用持枪待机状态；保存拔枪末帧手臂姿态，在 0.2 秒内过渡到抬枪上膛。上膛目标保持在瞄准高度，结束前枪口不再落回腰侧。
- 新增双枪 PlayMode 回归测试，覆盖首次分配、无弹丸及枪口闪光、拔枪持续、过渡逐帧位移和上膛末段枪口高度。
- Unity 队列 `#78`：`Generated/Validation/20260923T141101073356Z/` 中 EditMode 155/155、PlayMode 94/94；队列 `#77`：`Generated/Validation/20260923T140929058716Z/` 中 Windows Player 构建成功。
- 可见 Player `-gunSelectionReview` 位于 `Generated/Acceptance/multigun-draw-20260923-03/`，退出码 0，`result.txt` 为 `PASS`；已查看连续拔枪、上膛和准备完成截图。该验收捕获共用流程中的单枪画面，双枪首次目标分配由 PlayMode 验证；真人鼠标操作尚未复查。

## 下一步是什么

- 在 `Builds/SingleGunSlice.exe` 中真人选择双枪或六枪，逐发左键分配目标、右键确认，评估上膛手感与实际开火节拍。
