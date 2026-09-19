# 2026-09-15 主角“零”程序化建模尝试（未通过）

## 本次做了什么

- 按 Models、Characters 与 YuanQi Tag 规则核对旧项目只读资料，确认主角身份为“零”，并保存用户提供的四视图参考。
- 通过 Blender 5.2.1 Python API 生成实验性角色模型、骨架、战斗动作、`.blend`、FBX 和四角度渲染；自动化模型测试通过，三角面数为 9,244。
- 对照参考图进行人工审形，判定模型仍是粗糙 primitive 拼装，脸型、头发、斗篷、服装层次及整体比例差异过大，不接受为正式资产。
- 撤回实验模型的 Unity 玩家角色接入，重新生成场景并恢复原 `SingleGunFighterVisual` 占位角色。

## 验证结果

- Blender 测试输出 `ZERO_MAIN_CHARACTER_TEST_PASS`。
- 视觉验收不通过；不以自动测试替代审美结论。
- `Builds/unity-restore-placeholder.log` 输出 `YHRS_SLICE_SCENES_READY` 和 `Exiting batchmode successfully now!`；场景文本仅包含 `SingleGunFighterVisual`，不包含 `ZeroMainCharacterVisual`。

## 下一步是什么

- 若继续制作正式主角，必须切换为交互式角色建模与分阶段审形流程，不再沿用简单 primitive 拼装方案。
- 未经用户确认，不把实验 `ZeroMainCharacter.fbx` 接入 Unity。
