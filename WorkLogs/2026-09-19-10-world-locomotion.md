# 世界自由视角与主角行走（2026-09-19）

## 本次做了什么

- 在 `Unity/Assets/Resources/YuanQiGameplay.inputactions` 增加鼠标 `Look`。`WorldPrototypeController.cs` 用鼠标位移控制第三人称相机水平环绕、上下俯仰；W/S/A/D 相对当前镜头方向移动。进入世界锁定鼠标，离开或进入战斗时释放；仰视时镜头缩短距离避免穿入测试区地面。
- 在 `build_zero_v04_game_character.py` 为阶段采用的 v04 角色生成循环 Walk，并重建派生 `.blend` 与 FBX。Unity scaffold 为 v04 Animator 创建 `MoveSpeed`、Idle↔Walk 过渡并校正世界/战斗主角朝向。已采用的 `ZeroReferenceSculpt_v04.blend`、敌人原型、`SliceBattle` 规则和四个音源未修改。
- 扩展 Blender 测试和 Unity EditMode 输入、资源测试；可见 Player 验收驱动改为通过 Input System 持续输入 W，检查位移、Walk、Idle、事件、战斗与返回。手动在可见 Player 检查水平环绕、仰视与俯视。
- 验证：Blender 输出 `ZERO_V04_GAME_CHARACTER_TEST_PASS`；`rtk proxy python Tools/Validation/validate.py all` 配置成功、EditMode 34/34、PlayMode 16/16、Windows 构建成功，详见 `Generated/Validation/20260919T135928361935Z/`。可见 Player 验收 `Generated/Acceptance/world-locomotion-20260919-01/result.txt` 为 PASS，日志含 `YHRS_ACCEPTANCE_PASS`；已查看 `world.png`、`world-walk.png`、`battle-initial.png` 和 `world-return.png`。
- 自动化 Windows 短按键无法稳定形成持续输入，故持续 W 的运行验收由可见 Player 内的 Input System 虚拟键盘执行；这并非真人长按测试。行走截图拍在步态接近中立的相位，不作为最终动画美术验收。

## 下一步是什么

- 近镜头检查 v04 步态、关节接缝与手臂持枪姿态；如有明显断裂，细化 `build_zero_v04_game_character.py` 中的必要权重，并重新导出、运行 Unity 与可见 Player 验证。
- 整理少数自交的头发束网格，再处理 UV/贴图、手指握枪、披风动作与枪口粒子亮度；测试区之外的镜头障碍物遮挡仍需后续实现。
