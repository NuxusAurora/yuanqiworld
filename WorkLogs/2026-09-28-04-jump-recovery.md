# 起跳过渡与移动落地恢复（2026-09-28）

## 本次做了什么

- 用户确认起跳直接切入跳跃动作，随后反馈落地仍播放动作但角色向前平移。定位到起跳仅 0.04 秒混合，以及所有落地都进入双脚站定的 JumpLand 并等待片段完成。
- `Unity/Assets/Editor/YuanQi3DSliceScaffold.cs` 的起跳入口改为 0.16 秒混合；接地且持续移动时用 0.08 秒恢复 Walk/Run，原地落地保留完整片段，落地期间开始移动也可退出。正式 `Unity/Assets/Art/Characters/ZeroV04Game.controller` 同步更新。跳跃物理、源动作、骨架/蒙皮及战斗时序未改。
- `JumpLocomotionTests.cs` 新增两项回归：Idle/Walk/Run 起跳五帧后仍混合、骨盆单帧位移小于 6 cm；JumpStart/JumpLoop/JumpLand 接地且移动后 100 ms 内恢复对应步态。#212 与 #228 分别在修改前失败，修复后 #232 相关 PlayMode **59/59**。证据 `Generated/Validation/jump-recovery-green.xml` 与 `.log`；没有重新执行整套测试。
- `SliceAcceptanceCapture.cs` 的 `-jumpReview` 分别采样站立跳、走跳、跑跳，使用真实虚拟键盘输入、固定 60 Hz、每种 90 帧。CSV 在截图和 Animator/LateUpdate 后记录，避免采到中间姿势；诊断在退出时恢复帧时长与键盘设备。RUNBOOK 已同步入口、采样频率及恢复规则。
- #234 Windows 构建成功，日志 `Generated/Validation/20260928T081833474595Z/build.log`，源摘要与回执一致 `1f30ee1e8b5e2b63aeabc83eb9236e02ebda00c6f9502d3fab830bb9d6ec34f9`。同一队列中保存完整独立 Player 于 `Generated/Acceptance/jump-recovery/Player/`，回执及本任务文件摘要见 `jump-build-evidence.json`。
- 实际独立 Player 退出 0、`JUMP_PLAYER_PASS`。输出 270 张图像、三份 CSV、三段 60 fps 预览视频和起跳/落地接触表。已查看两张接触表的三种连续姿势：起跳逐渐进入空中姿势，移动落地恢复步态，原地落地保留蹲伏恢复。CSV 的起跳混合为第 6～15 帧；移动接地第 41 帧，100 ms 后分别为 Walk/Run，未进入 JumpLand。自动流程与图像检查不代替真人手感评价。
- 控制器语义审计通过：仅四个起跳混合、两个原地落地条件、四个移动落地入口、两个落地移动出口，共 12 项预期转场变化。状态/片段/BlendTree/战斗内容保留；无新程序集依赖或反向依赖。位移由原物理控制器管理，显式诊断只在验收参数下运行。
- 构建后其他任务继续修改竞技场等源码；本次验收对应已保存的独立产物，不代表后续源码通过。共享生成器、RUNBOOK 和 HANDOFF 仅暂存本任务片段，同期 HUD、音频、竞技场及验证工具修改保留。缓存、构建和截图不提交；按项目规则创建本地提交，不推送。

## 下一步是什么

- 运行 `Generated/Acceptance/jump-recovery/Player/SingleGunSlice.exe` 真人体验 Space、W+Space、Shift+W+Space，以及落地后松开或重新按住 W；根据手感决定是否进一步调整过渡时长。
- 需要复验时按 RUNBOOK 的 Unity 队列命令运行上述相关测试，再以 `-acceptanceCapture -jumpReview -acceptanceOutput <全新绝对目录>` 采样；共享构建可能被覆盖时保存完整独立 Player。
