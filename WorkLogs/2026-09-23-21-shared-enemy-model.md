# 敌人临时复用主角模型（2026-09-23）

## 本次做了什么

- 将战斗场景敌人从 `SingleGunFighter.fbx` 与独立动画控制器切到主角的 `ZeroV04Visual.prefab`、`ZeroV04Game.controller`，并让场景搭建器和现有场景配置沿用同一选择。保留旧资产，供未来制作不同敌人外观。
- 更新依赖旧敌人网格名的枪械与朝向测试，新增场景级测试，检查双方共享预制体、动画控制器、手部及武器挂点。
- Unity 队列 `#81`：EditMode 156/156、PlayMode 94/94，记录在 `Generated/Validation/20260923T142049727741Z/`。该轮 Player 构建成功，但同期其他源码变化导致摘要检查失败；队列 `#83` 重新构建并通过摘要检查，记录在 `Generated/Validation/20260923T142925264149Z/`。
- 可见 Player `-trapReview` 退出 0，`Generated/Acceptance/shared-enemy-model-20260923-01/result.txt` 为 `TRAP_VFX_PASS`；已查看共用模型、陷阱裂口和暗射线折返截图。未作真人操作审美验收。

## 下一步是什么

- 需要敌人差异化时，在新模型上兼容当前手部、头部和武器挂点，或为特效层增加明确的骨骼映射后，再替换这个临时共用模型。
