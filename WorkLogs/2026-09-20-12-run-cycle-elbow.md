# 持枪跑步脚尖蹬地与约 85° 肘角（2026-09-20）

## 本次做了什么

- 主 Agent 执行。读取 AGENTS、HANDOFF、最新 11 号记录；加载根、Animation、Models、Development、Characters 规则，无相关 Tag 或冲突。
- 确认 Run/ArmedRun 是 `ZeroV04Game.fbx` 中的 Generic 导入动作，Blender 源曲线在 `zero_articulation.py`。Root 原地，Animator `Apply Root Motion` 关闭；世界由 `CharacterController.SimpleMove` 移动，3 m/s 跑速与 1.8 m/循环、实际水平速度驱动的动画倍速对应。没有运行时 Foot IK/Animation Rigging；双骨脚部求解已烘焙进 FBX。
- 诊断发现跑步支撑段脚掌角度恒为 0°、没有脚尖蹬地；通用 Run 手臂曲线覆盖了 ArmedRun 右臂持枪姿势。为支撑末段加入渐进脚尖滚动和脚尖位置补偿，摆腿净空从 0.26 m 收至 0.21 m；保留短暂双脚腾空、骨盆动态起伏和步幅速度对应关系。
- 用户补充要求持枪手也摆动、肘部约 85°。右臂采用比左臂小的对侧摆幅并保持弯肘。实际矩阵测量的 Run/ArmedRun 两侧肘角约 83.2°～88.6°。旧动作先以脚尖蹬地和肘角断言失败；中途 3° 右臂方案的右手行程仅约 0.086 m，也因摆幅不足失败。最终 `test_zero_run.py` 及完整 `test_zero_v04_game_character.py` 通过；后者含 `ZERO_V04_GAME_CHARACTER_TEST_PASS`。
- 重新生成 `Blender/Characters/ZeroV04Game.blend` 与 `Unity/Assets/Art/Characters/ZeroV04Game.fbx`，不动 v04/v05/v06 源雕塑、角色 Mesh/比例或枪模型。Unity 配置重建 controller 过渡对象 ID，条件和 0.16 秒时长保持。
- 可见验收第一次因物理鼠标改变镜头方向，在按 Shift 前中断；修正验收驱动的镜头方向后，以实际 `W + Shift` 进入 Run。第二次因连续截图过多跑进战斗触发区，缩短世界移动截图后 `Generated/Acceptance/run-elbow-20260920-01/` 退出 0，`result.txt` 为 PASS，日志含 `YHRS_ACCEPTANCE_PASS`，包含实际 Shift 跑截图及 Run 动画 48 帧。检查了侧面关键姿态 `Generated/Validation/run-side-20260920/` 与 Unity 跑步画面。
- Unity 最终 `Generated/Validation/20260920T131605424939Z/`：EditMode 135/135、PlayMode 41/41；主构建 `Generated/Validation/20260920T131741578926Z/` 成功；预览构建日志 `Generated/Validation/preview-run-elbow-20260920.log` 为 Success。更早一次 PlayMode 在并行 Blender 渲染期间战斗演出限时超时 1 项，空闲复跑全部通过。技术检查不替代真人连续跑步审美验收。

## 下一步是什么

- 重启 `Builds/SingleGunSlice.exe`，在世界场景按住 `W + Shift`，把镜头转至侧面观察一个以上完整步态循环，确认脚尖蹬地、腾空、承重和持枪手摆幅的观感。也可检查 `Builds/Preview/SingleGunBattlePreview.exe` 的角色持枪姿势。
- 若仍觉得跑步像快走，优先在可见侧面录像中定位具体相位与腿部蒙皮问题，再决定是否改落地轨迹；不要只加大腿部幅度或修改移动速度。
