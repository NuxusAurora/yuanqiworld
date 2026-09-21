# 目标锁定输入与视角状态（2026-09-21）

## 本次做了什么
- 修正 Tab 状态恢复：隐藏详情卡后再次按 Tab，重建同一张详情卡并保留当前招式，不再回到分类首页。
- 把返回上一级从右键改为 Q。人物已锁定时，第一次 Q 只取消锁定、清空目标/多枪分配并保留招式；再次 Q 才回到招式列表。
- 把右键改为目标确认。人物目标必须保持准星仍指向同一锁定人物；详情卡点击只提示使用右键，不再提交行动。对空/自身可直接右键，多枪全部分配后以最后目标进入锁定确认。
- 选择目标时相机与头部跟随鼠标；锁定后冻结相机角度与头部插值，并持续到完整行动演出结束。Q 取消或 `AdvanceResult()` 后恢复跟随。更新 HUD、卡片提示、验收驱动、设计事实和交接。
- 回归先在旧实现得到预期红灯：`Generated/Validation/20260921T065729795729Z/` 中 Tab 二次打开为 Categories，Back 绑定仍为 `<Mouse>/rightButton`。最终 `Generated/Validation/20260921T071321358059Z/` 的 EditMode 141/141、PlayMode 59/59 全部通过；新增测试覆盖上述输入和状态边界。
- 最终主构建 `Generated/Validation/20260921T071554489597Z/` 成功，`Builds/build-receipt.json` 源摘要为 `2f77065ca6b627ebbc3de12a1f053d3bf3a69b00a3566010708faf2ee6cf2b9a`。预览构建 `Generated/Validation/target-controls-preview-final-20260921/preview.log` 记录 Success。配置/测试重建 Animator controller 内部对象 ID，动作与过渡相关测试通过。
- 可见 Player `Generated/Acceptance/target-controls-20260921-02/` 退出 0、result PASS，Player 日志含 `YHRS_ACCEPTANCE_PASS`；虚拟键鼠实际覆盖 Tab 双切、Q、转头、锁定、冻结、解锁和完整战斗返回。已查看详情卡、物理卡组和锁定目标截图。虚拟输入不冒充真人手感验收。

## 下一步是什么
- 重启 `Builds/SingleGunSlice.exe` 或 `Builds/Preview/SingleGunBattlePreview.exe`，真人体验“左键锁定 → 保持准星 → 右键确认”和 Q 分层返回的节奏；若锁定冻结感需要缓冲，再以本轮回归与截图为基线调整。
