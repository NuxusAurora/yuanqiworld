# 复活音效与非战斗跳跃（2026-09-23）

## 本次做了什么

- 用 `Tools/AudioPipeline/build_room_respawn_audio.py` 确定性合成 1.2 秒复活音，随主房间两条复活路径的 `RoomRespawnVfx` 播放并自动清理；在 `Unity/Assets/Game/Audio/PROVENANCE.md` 记录来源与 SHA256。
- 在 `YuanQiGameplay.inputactions` 增加空格/手柄南键跳跃输入；主房间角色和世界场景角色实现起跳、重力、落地及落地后再次起跳。按住或在空中重复按键不会连续起跳。战斗控制器未接入跳跃。
- 首轮完整验证 `#82` 暴露 `WasPressedThisFrame()` 在虚拟输入测试中没有被控制器读到；改为控制器维护按键边沿。定点复测 `#85` 又发现世界角色落地高度受 `CharacterController.skinWidth=0.08` 影响，按实际碰撞配置修正测试断言。最终定点复测 `#86` 为 2/2。
- 最终队列 `#87` 完整测试：`Generated/Validation/20260923T143313876268Z/` 中 EditMode 157/157、PlayMode 96/96；队列 `#88` Windows Player 构建成功，见 `Generated/Validation/20260923T143708510664Z/`。
- 可见 Player `-respawnReview` 在 `Generated/Acceptance/respawn-jump-20260923-01/` 退出 0，结果 `RESPAWN_PASS`；检查首次进入、返回的光环截图，并在运行时确认两次复活音源正在播放。程序合成 WAV 的静态检查为 44.1 kHz 单声道 PCM、1.2 秒、非静音；尚未做真人听感验收。

## 下一步是什么

- 在 `Builds/SingleGunSlice.exe` 真人试听两次复活音量与音色，并在主房间和世界场景尝试空格跳跃，评估空中姿态；若需要专用跳跃动画，另行制作并验证。
