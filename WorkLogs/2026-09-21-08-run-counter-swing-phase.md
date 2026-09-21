# 跑步手脚相位修正（2026-09-21）

## 本次做了什么

- 加载根规则和动画规则，无 Tag、无冲突；旧项目未修改，玩法保持。
- 复现跑步摆臂相对腿部滞后：旧左手/左脚前后位移相关系数 -0.323，新回归失败。腕相对肩、踝相对髋采样实际变换，避免以局部旋转符号代替身体运动。
- `zero_articulation.py` 将 Run/ArmedRun 的上臂和前臂提前 1.3 弧度（约 0.207 周期）；保留腿部、跑速、摆幅和其他动作。新相关性为 Run 双侧 -0.986、ArmedRun 左侧 -0.986/右侧 -0.988。
- 重新生成 `Blender/Characters/ZeroV04Game.blend`、Unity FBX。完整 Blender 资产、蒙皮、动作、FBX 往返测试通过，日志 `Generated/Validation/run-phase-asset-test.log` 含 `ZERO_V04_GAME_CHARACTER_TEST_PASS`。
- Unity 全套 `Generated/Validation/20260921T132828607273Z/`：EditMode 144/144，PlayMode 64/64，主构建成功。预览构建 `Generated/Validation/run-phase-preview/preview.log` 成功，主/预览源码摘要一致。配置器产生的 controller 差异已验证仅过渡内部 ID 改写。
- 可见 Player 验收 `Generated/Acceptance/run-phase-20260921/` 退出 0、result PASS、日志 `YHRS_ACCEPTANCE_PASS`，未见异常。走跑各 48 帧连续采样、侧面/正面冻结相位已输出；已检查 0/0.25/0.5/0.75 侧面图的交叉摆动。完整流程使用虚拟输入，不冒充真人操作；静态相位图不冒充连续录像。
- 更新 HANDOFF 和动画工具说明，本轮相关源码、资产、测试和文档纳入本地提交；Generated/Builds 验证产物保持忽略。

## 下一步是什么

用户重新打开最新 `Builds/SingleGunSlice.exe`，按 Shift 跑步确认自然度；若仍有局部别扭，按具体相位检查肩部与膝部关系。本轮没有改变普通走路动作。
