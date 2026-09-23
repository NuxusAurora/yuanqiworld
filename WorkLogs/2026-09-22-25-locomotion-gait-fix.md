# 走跑动作对称与手臂间距修复（2026-09-22）

## 本次做了什么

- 复现用户反馈：旧 `Walk` 左右半周期踝轨迹最大相差约 0.236 米，`Run` 约 0.509 米；`ArmedWalk` 左手跨到胸部右侧。检查 Quaternius 原动画后确认，原跑步左右落脚接近半周期交替，失真发生在仅转移关节旋转到 Zero 不同腿长的重定向阶段。直接将原素材踝轨迹做 IK 时还出现目标超出 Zero 腿长，故没有继续沿用那条失配轨迹。
- 在 `quaternius_retarget.py` 中让走跑片段保留角色自身适配的骨盆和对称 IK 腿部动作；走路与持枪待机上肢改用适配手型和衣身的动作，保留其余可用的 Quaternius 动作、骨架名称、枪挂点及 30 fps 片段时长。
- `zero_articulation.py` 将走路上臂向外展开约 9°，持枪右臂采用较小的摆幅和明确屈肘，左手保留轻微自然摆动。重建 `ZeroV04Game.blend` 与 Unity FBX；源雕塑未修改。新增最终资产检查 `test_retargeted_locomotion.py`，覆盖循环首尾、左右步幅和时序、落地脚掌朝向、手与躯干间距、肩部外展；扩展渲染脚本以审查临时资产的正面和侧面步态。
- 只恢复了 Unity 验证期间自动重排而语义未变的 Animator Controller 序列化差异；其他预存的地形和港口桥工作区改动没有纳入本任务。

## 实际验证

- Blender 原生步态 `ZERO_LOCOMOTION_TEST_PASS`；完整角色生成、FBX 往返与新增步态检查 `ZERO_V04_GAME_CHARACTER_TEST_PASS`、`RETARGETED_LOCOMOTION_PASS`。修复前新增检查在旧 Blend 的 `Walk` 半周期误差 0.2356 米处失败，最终资产通过。
- 最终 Unity 测试：EditMode 153/153、PlayMode 69/69，`Generated/Validation/20260923T055131016181Z/`；Windows Player 构建成功，`Generated/Validation/20260923T055520762561Z/`。
- 最终可见 Player：`Generated/Acceptance/walk-run-fix-20260922-02/` 进程退出 0，`result.txt` 为 PASS、`player.log` 含 `YHRS_ACCEPTANCE_PASS`；已检查 121 张截图中的连续走路、跑步与跑步侧面相位，手臂离开衣身，左靴落地朝向稳定，左右迈步一致。该验收使用自动驱动与原地 Animator 采样，未代表真人操控手感。

## 下一步是什么

- 用户在最新 `Builds/SingleGunSlice.exe` 中实走并反馈手感；若坡面或台阶出现脚滑，再单独评估运行时脚 IK。
