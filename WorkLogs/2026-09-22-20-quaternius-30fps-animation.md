# Quaternius 动作接入与 30 fps 统一（2026-09-22）

## 这轮做了什么

- 按用户授权，将 Quaternius Universal Animation Library 免费 Standard 版接入主角 Zero 的游戏派生模型。素材来自作者页面，许可为 CC0 1.0；原始 `UAL1_Standard.fbx`、许可和来源记录保存在 `Blender/ThirdParty/Quaternius/`，原下载 ZIP 的 SHA-256 为 `cc73fc4e495b82958207316596317a3f40b9fa38065bde1027937452da537724`。
- Blender 重定向脚本把原包的待机、行走、冲刺、持枪待机、开火、受击和倒地动作烘焙到现有 52 骨 Generic 角色；保留稳定骨名、网格、材质、WeaponSocket、枪械处理和头部跟随路径。持枪走跑沿用新下肢动作与持枪上肢，跑步上肢保留适合当前造型的弯肘姿态，持枪手指保留原角色的闭合握姿。
- 按用户追加要求，将整个游戏派生资产统一为 30 fps；原蓄力与拔枪关键帧等比例重定时，维持原实际时长和枪械交接时点。用户只要求删除角色的双刀动作，因此从 Blender 动作、FBX、Animator 状态中移除 DoubleBlade；双刀技能和卡牌继续存在，演出时使用蓄力姿态并显示双刀道具。
- Unity 导入配置按新 FBX 实际片段长度更新原有导入片段，保持其稳定 ID，避免旧 24 帧区间截断新动作。角色相关 EditMode/PlayMode 检查改为核对 30 fps 时长、交替步态、持枪姿态和新动作下的自然头部微动。

## 实际验证

- Blender 完整角色构建、重定向、握枪手指、枪械交接、足部循环、闭合面方向和 FBX 往返检查输出 `ZERO_V04_GAME_CHARACTER_TEST_PASS`。
- Unity 批处理首次在受限环境中无法读取许可证；使用现有 Unity Personal 许可证的正常桌面权限后，`configure` 成功，导入片段如 Idle 0–75、Walk 0–40、Run 0–20，DoubleBlade 片段和状态已移除。
- 最终 `rtk proxy python Tools/Validation/validate.py all` 成功：EditMode 153/153、PlayMode 68/68、Windows 主 Player 构建成功；日志、XML 和汇总位于 `Generated/Validation/20260923T033828155895Z/`。构建前后 Unity 源摘要一致，回执 SHA-256 为 `1efce89f2f6546cc1faf1c52ba2cd1ec3d43fc692167b2cc261dbb89fe001fe4`。
- 可见 Player 两轮验收均退出 0、`result.txt` 为 PASS 且日志有 `YHRS_ACCEPTANCE_PASS`：`Generated/Acceptance/quaternius-30fps-walkReview/` 有 121 张截图，`Generated/Acceptance/quaternius-30fps-weaponReview/` 有 28 张。已查看连续走跑、跑步正侧面、实际战斗开火以及双刀 Charge 回退画面。双刀技能目前没有专用握刀手指动画，近景手型为通用姿态；真实玩家手感与坡面脚 IK 未在本轮验收。

## 下一步是什么

- 本轮完成后按最新 HANDOFF 继续其他功能；坡面脚部 IK 和用户实际手感反馈仍待后续工作。
