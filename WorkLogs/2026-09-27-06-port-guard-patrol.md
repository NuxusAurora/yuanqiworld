# 港口守卫骨骼与港湾巡逻（2026-09-27）

## 本次做了什么

- 将第一关港口守卫绑定到与 `ZeroV04Game` 一致的 52 骨 Generic 骨架，保留单一蒙皮网格、原 UV 和 BaseColor。FBX/GLB/Blend、Unity Prefab 与预览场景同步更新。
- 复用项目已有 `ZeroV04Game.controller`、Idle 和 Walk；守卫 FBX 不复制动作片段。资产构建器会验证外部 Walk 曲线可绑定到守卫骨架，并检查实际腿部变形和蒙皮包围盒。
- 新增 `PortGuardPatrol`，按六点闭环路线在货运码头移动、转向、停顿并驱动 `MoveSpeed`。生成器放置一名环境守卫；没有接入战斗、发现/追击、会话或存档状态。
- 独立关卡验收增加守卫累计移动检查和 `harbor-patrol.png` 近景；重建正式冒险场景和主 Windows Player。更新资产、关卡、运行指南和交接文档。

## 诊断与修复

- 首次 Unity 动作截图出现蒙皮塌缩。Blender 内动作变形正常，动作曲线路径也全部匹配；对比现有角色后发现守卫 FBX 的骨架根缩放异常。
- 将导出改为 `apply_unit_scale=True` 与 `FBX_SCALE_UNITS` 后，Unity 根缩放恢复 `(1,1,1)`，Walk 蒙皮不再塌缩。
- 后续低处枪盾顶点曾误分到腿部权重，走路时出现拉扯。按高度调整手臂附着阈值后，附件稳定且衣摆没有被拉向手臂。
- 枪、盾和手套仍属于原生成模型的同一网格，因此巡逻使用中立 Walk；没有声称完成独立武器挂点或精细手指握持。

## 验证与证据

- `Tools/BlenderAutomation/verify_port_guard_rig.py`：两帧 Walk 前景覆盖分别约 `0.463 × 0.815`、`0.455 × 0.815`，输出 `PORT_GUARD_RIG_VISUAL_PASS`。
- `Generated/Validation/port-guard/unity/result.txt`：14,998 三角面、52 骨、Walk 腿部变形约 24.6764°，结果 `PORT_GUARD_UNITY_PASS`。
- 新增 PlayMode 定向测试先因缺少组件失败，完成实现后 1/1 通过；完整 Unity Test Runner：EditMode 167/167、PlayMode 113/113。
- 最终初始化修正后，定向测试队列 #159 为 1/1；独立 Player `Generated/Acceptance/port-guard-patrol-release/` 退出 0，确认七段玩家路线和守卫实际移动，九个环境视角及 UI 捕获成功；已查看 `harbor-patrol.png`。
- 最终 `PrepareBeachAdventure` 队列 #161 成功；主程序构建 `Generated/Validation/20260928T023317762329Z/` 成功，输出 `Builds/SingleGunSlice.exe`。

## 边界与保留工作

- 运行时巡逻程序集只依赖 Unity/Input System；不引用 Battle、Sessions 或主角色程序集。Editor 生成器负责把 Prefab 和路线组合到场景。
- 未制作港口哨所战斗、AI 感知、攻击、盾展开、独立枪械挂点或存档。枪械、手指和臂具纹理仍有生成细节软化。
- 工作树里已有的 Animator、Build Settings、地形、桥梁和 `Unity/Generated/` 改动不属于本次提交，保持原状。
