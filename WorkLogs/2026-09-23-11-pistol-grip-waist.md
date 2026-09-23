# 2026-09-23：单枪握持与腰部转向

## 本次做了什么

- 核对当前选枪后的 `IdleWeaponBlend`：`WeaponEquipped=1` 播放 `ArmedIdle`。该片段从 Quaternius `Pistol_Idle_Loop` 映射，但上半身和握指采用 Zero 的适配动作，运行时再叠加双手瞄准姿态。
- 以 FireWarden 的 [CC0 Lowpoly Pistol](https://opengameart.org/content/lowpoly-pistol) 替换旧手枪。保留原始 Blend/FBX/贴图和来源记录，重新生成分件模型、Prefab 材质和游戏挂点；依据实际 Player 手指关节坐标，把枪柄移到弯曲手指之间，并调整持枪指节角度。
- 瞄准目标侧方时让腰椎、胸椎分担转向，超出 ±35° 的部分由角色根节点转动；收枪重置朝向。添加四人侧方目标的 PlayMode 测试与 Player 侧面/握把姿态截图。

## 验证

- Blender 单枪模型测试 `SINGLE_GUN_WEAPON_TEST_PASS`，角色资产测试 `ZERO_V04_GAME_CHARACTER_TEST_PASS`；最终静态四视角审查 `Generated/Validation/blender-static-review/20260923T101502297507Z-single-gun-final-grip/`。
- `Generated/Validation/20260923T101424027478Z/`：Unity EditMode 153/153、PlayMode 73/73 通过。
- `Generated/Validation/20260923T101159826489Z/`：Windows Player 构建通过。`Generated/Acceptance/gun-waist-firewarden-20260923-08/`：Player 退出码 0，`CAPTURE_COMPLETE`；检查了锁定和侧方目标的握把与上身画面。自动截图驱动不等于真实输入验收。
- `Generated/Acceptance/gun-selection-firewarden-20260923/`：真实菜单选枪、持续持枪、瞄准、收枪、完整战斗与返回世界的 Player 输入验收退出码 0，`result.txt` 为 `PASS`；已查看 `selection-ready-close.png` 和 `selection-twohand-contact.png`。

## 下一步

- 若后续改动手套网格或枪柄尺寸，重新查看握持近景与四人侧方目标，避免新的手指穿模；继续保持第三方资产来源记录与独立可编辑源文件。
