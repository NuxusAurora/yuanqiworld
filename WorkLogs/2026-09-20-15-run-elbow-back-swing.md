# 跑步手肘后摆加大（2026-09-20）

## 本次做了什么

- 读取 `AGENTS.md`、`HANDOFF.md`、最新 14 号记录；加载根规则和 Animation、Models、Development、Characters 路径规则，无相关 Tag 或冲突。
- 在 `test_zero_run.py` 用实际骨架矩阵测量手肘相对肩的后伸量。旧 Run 空手两肘约 0.107 m、ArmedRun 持枪右肘约 0.044 m；新增目标断言先在旧动作失败。
- 在 `zero_articulation.py` 仅增大后摆半周的上臂角度：空手最多 9°，持枪右臂最多 6°。前摆端、前臂角度和脚步轨迹保持；新测量为空手约 0.133 m、持枪约 0.064 m，肘角仍约 83°～89°。
- 重生成 `Blender/Characters/ZeroV04Game.blend` 和 `Unity/Assets/Art/Characters/ZeroV04Game.fbx`。快速跑步测试及完整 Blender 资产测试通过，后者输出 `ZERO_V04_GAME_CHARACTER_TEST_PASS`。
- Unity `Generated/Validation/20260920T143242958163Z/` 通过 EditMode 135/135、PlayMode 42/42，主程序构建成功，构建回执与当前 Unity 源摘要匹配。预览构建 `Generated/Validation/preview-run-elbow-back-20260920.log` 输出 `Build Finished, Result: Success.`。
- 可见 Player `Generated/Acceptance/run-elbow-back-20260920-01/` 退出 0，`result.txt` 为 PASS，日志有 `YHRS_ACCEPTANCE_PASS`。验收使用实际 `W + Shift` 流程并记录 Run 连续 48 帧；已查看侧面 0、0.125、0.25、0.5 相位和世界跑步截图，并与上一版侧面图比较。侧面后摆可见增大；远景世界截图不足以单独判断手肘细节。

## 下一步是什么

- 重启主程序 `Builds/SingleGunSlice.exe`，按住 `W + Shift` 并转到侧面连续观察完整跑步循环，确认后摆幅度、持枪手枪轨迹和动态自然度；如需微调，依据 `Generated/Acceptance/run-elbow-back-20260920-01/` 的侧面相位图定位具体相位。
