# 初始镜头、拔枪上膛与瞄准倍率（2026-09-20）

## 本次做了什么
- 初始世界镜头距离改为 5.2 m；返回世界保留已有缩放。重做 GunDraw 鞋套接触、提枪轨迹与左脚支撑，96 Hz 烘焙，游戏 Blend/FBX/controller 更新，源雕塑保持。
- 所有 IsGun 技能选择时立即拔枪，然后左手拉套筒上膛，与原选择音效同步。动作完成持续持枪，确认不重复拔枪；提前确认等待准备完成。返回上级播放收枪并取消声音，切换与快速取消清理动作状态。
- 瞄准时平滑切至实际 1.5 倍透视倍率，60° FOV 对应约 42.10°；返回收枪恢复 60°，不改变滚轮距离。
- 引入 Kenney Particle Pack CC0 的 spark_01/smoke_01 原纹理，保存许可和来源；优化枪口闪光、短时灯光、烟雾、弹道拖尾及命中表面火花。战斗数值和枪数保持。
- Blender 完整资产检查 Generated/Validation/draw-grounded-asset-test.log PASS。检查中修正了下蹲时支撑脚浮起；Unity 验证中倍率断言最初过早读取平滑过渡，改在稳定后检查。
- 最终完整验证 Generated/Validation/20260921T044427500878Z/：EditMode 141/141、PlayMode 55/55、主构建成功；新增选枪测试覆盖全部枪技、声画阶段、返回/快速取消、提前确认和准备完成后确认。主构建源摘要与当前内容一致。预览构建 Generated/Validation/gun-selection-final/preview.log 成功。
- 可见程序 Generated/Acceptance/camera-gun-selection-20260920-01/ 退出 0、result PASS、YHRS_ACCEPTANCE_PASS，无异常；查看实际上膛、持枪、1.5 倍画面、收枪恢复及特效近景。selection-timing.csv 记录音频播放与上膛阶段；录得 27.04 秒 WASAPI 系统输出 runtime-loopback.wav，没有声称主观试听。冻结姿态与实际连续采样分开命名，截图不冒充固定帧率录像。
- 提交检查发现第三方许可原文件的 CRLF 与行尾空白；仅规范空白、保留许可文字，并重新构建主程序回执。
- 两份程序已更新，HANDOFF 与验证文档同步。构建和验证产物保留在忽略目录，不纳入提交。

## 下一步是什么
- 重启 Builds/SingleGunSlice.exe，选择单枪或多枪，观察拔枪—上膛—持枪和 1.5 倍视野；右键返回上级检查收枪。根据实际动态观感继续微调，技术验收不代替用户审美判断。
