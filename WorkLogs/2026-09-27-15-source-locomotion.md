# 走跑保留完整下载动作（2026-09-27）

## 本次做了什么

- 用户要求评估并采用完整下载动画。先生成独立候选，再接入正式 `Blender/Characters/ZeroV04Game.blend` 与 `Unity/Assets/Art/Characters/ZeroV04Game.fbx`，原始第三方 FBX 和造型源文件未改。
- `quaternius_retarget.py` 去掉 Walk/Run 及持枪走跑的自制上下身替换和 0.65/0.75 动作压缩。使用参考骨架而非待机第一帧消除左右偏差；将源 T-pose 对齐主角 A-pose，并用拇指边确定手腕扭转。主角骨长保留，源骨盆位移等比转换，固定 -0.03 m 修正鞋底高度，不修改源步态相位或逐帧腿部动作。
- 普通走跑完整使用 Walk_Loop/Sprint_Loop。Standard 无独立持枪走跑，ArmedWalk/ArmedRun 叠加 Pistol_Idle_Loop 上肢并保留拟合握指；将其归一化到步态周期避免循环接缝。ArmedIdle、Charge、GunDraw 和运行时武器处理保留既有适配，未声称所有动画完全来自下载包。
- 实测低位支撑脚行程中位数：Walk 1.113788 m/cycle、Run 2.705253 m/cycle，替换控制器原 0.8/1.8 标定，保持原 0.8/3 m/s 玩法速度。新增 `RefreshZeroLocomotion` 只刷新角色 Animator，不重建场景。
- 新 `test_source_locomotion.py` 对照原始 FBX 每帧解剖骨骼方向、原地 Root 和支撑脚行程。旧游戏模型在 Walk/Pelvis 第 1 帧失败（0.238826 rad）；新模型通过。源冲刺的半周期脚踝误差本来约 0.306 m，移除旧自制对称步态要求，使用真实来源对照。源持枪左掌为约 0.70 垂直分量的斜托，保留该动作及右手/枪身正立要求。
- `render_zero_motion.py` 增加 `--unarmed`，更新资源说明、RUNBOOK、HANDOFF。保留同期已完成的拔枪/落地修复；预存 controller 序列化重排不纳入本次提交，只提交 Walk/Run 的两项 speed 数值。

## 实际验证

- 独立候选初次去掉自制动作后，左右步态检查失败；改用参考骨架并校准 A/T 姿势后消除该适配偏差。持枪循环和托枪位置按原文件核实后调整，不通过削弱所有检查来掩盖问题。
- `test_zero_v04_game_character.py` 最终退出 0，`ZERO_V04_GAME_CHARACTER_TEST_PASS`，包含骨骼/手指/蒙皮/自定义拔枪/导出回读、步态与原始动作对照。日志 `Generated/Validation/source-locomotion/full-blender-final.log`。最终帧方向对照输出最大误差 0°（浮点报告精度），标定值通过。最终生成日志 `build-blender-final.log`。
- #198 定向 Unity 导入/控制器刷新退出 0。#199 `validate.py test`：EditMode 188/188；PlayMode 124/126，失败为冲刺手腕最小 5 cm 下垂约束与要求左右掌均垂直的旧断言。根据来源姿态修订断言，并补手腕扭转校准后，#201 `SliceFlowTests;RunLocomotionTests;AdventureWeaponHandlingTests;GunSelectionTests;JumpLocomotionTests;PortGuardPatrolTests` **57/57**，XML 为 `Generated/Validation/source-locomotion/final-PlayMode.xml`。未最后重复全部 126 项。
- #200 初版构建/Player 通过；最后 #202 构建成功：`Generated/Validation/20260928T055611975482Z/`。当前 Unity 源摘要与 `Builds/build-receipt.json` 一致：`dd1a753b7cdd954ad3ce4b5fbbd97cd647c7c433aeec021cd06d602fc0ce07af`。
- 在同一队列内复制独立 Player 后运行 `-acceptanceCapture -walkReview`，最终 `Generated/Acceptance/source-locomotion-final/` 退出 0、result.txt PASS、`YHRS_ACCEPTANCE_PASS`，覆盖输入驱动移动/停止、世界触发、战斗和返回。连续 Walk/Run 各 48 帧及时间 CSV，按实际采样时距编码 `walk-run-preview.mp4`。
- 已查看 Blender 前/侧/后关键帧和最终 Player 走跑关键帧。Player 背面特写有敌人遮挡，不能用作干净背面验收；Blender 背面视图可供补充。未进行真人长时间手感评价、复杂地形脚锁定或服装蒙皮精修。
- 解耦复核通过（本次范围）：离线 bake 拥有骨架映射与位移适配，Editor 只绑定既有动作并标定倍率；运行时接口、Root 位移归属、武器挂点、状态名和战斗事件时序保留，无新增程序集/反向依赖或共享运行时状态。失败候选仅在 Generated，原资源未覆盖。

## 下一步是什么

- 运行 `Builds/SingleGunSlice.exe` 真人试玩普通走跑和持枪移动；快速预览为 `Generated/Acceptance/source-locomotion-final/walk-run-preview.mp4`。
- 如继续改善启停/急转，单独调整移动加减速和混合策略；本次未改这些控制逻辑。坡地脚 IK、服装接缝/蒙皮属于后续适配，不把更换动作等同于这些问题全部解决。
