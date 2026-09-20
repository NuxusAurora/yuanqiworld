# 零四视图精修与头部俯仰 Implementation Plan

> 主 Agent 按 executing-plans 在当前会话逐项执行；用户禁止默认委派，沿用当前工作分支。

**Goal:** 对照 ZeroTurnaround.png 改善角色轮廓，并让世界与战斗角色随鼠标抬头低头。
**Architecture:** 保留 v04 源雕塑，生成可复现的 v05 源文件，再复用游戏骨架、动作和 Unity 资产 GUID。共享头部姿态计算在动画更新之后执行，以角色坐标轴计算，避免 FBX 骨骼局部轴差异。
**Tech Stack:** Blender Python、Unity C#、Unity Test Framework。

## Global Constraints
- 旧项目只读；玩法及战斗数值保持。
- 模型必须经 Blender、FBX、Unity Player 验证；美术改善以实际渲染对比为准。
- HANDOFF、新 WorkLog、本地提交是完成条件。

## Task 1: 头部俯仰
Files: Unity/Assets/Game/Battle/BattleOrbitView.cs, Unity/Assets/Game/World/WorldPrototypeController.cs, Unity/Assets/Game/Battle/HeadLookPose.cs, Unity/Assets/Tests/PlayMode/HeadLookTests.cs.
- [x] 在实际场景设定中立、向上、向下视线，记录真实 Head 方向，先运行 PlayMode 复现缺少俯仰。
- [x] 新增共享 HeadLookPose，限幅抬头 25°、低头 35°、左右 65°；平滑转动，沿角色世界轴叠加到头骨静止旋转，关闭控制时复位。
- [x] 世界和战斗 LateUpdate 调用；验证方向、限幅、重复帧不累积及角色根不转动。

## Task 2: 四视图建模
Files: Tools/BlenderAutomation/refine_zero_v05.py, Blender/Characters/ZeroReferenceSculpt_v05.blend, Tools/BlenderAutomation/build_zero_v04_game_character.py, Blender/Characters/ZeroV04Game.blend, Unity/Assets/Art/Characters/ZeroV04Game.fbx.
- [x] 检查现有网格坐标和拓扑；以 v04 为输入，可复现地改善发束体积、眉眼、下颌与披风层次。
- [x] 生成前后左右正交预览，实际查看并修正；游戏生成器使用 v05，保留现有资产路径/GUID。
- [x] 运行 Blender 游戏模型往返测试与导出，检查新增头发绑定、有限坐标、面退化和源文件保留。

## Task 3: 验收与交接
Files: Unity/Assets/Game/Diagnostics/SliceAcceptanceCapture.cs, HANDOFF.md, WorkLogs/2026-09-20-05-zero-refinement-head-pitch.md.
- [x] 增加可选 -headReview，固定近景拍摄中立、抬头、低头。
- [x] 运行 rtk proxy python -X utf8 Tools/Validation/validate.py all；重建直接战斗预览。
- [x] 可见 Player 验收并查看四视图与俯仰截图，核对源码摘要。
- [x] 更新交接、记录实际限制；检查暂存文件、diff --cached --check 后本地提交。

实施补充：运行近景发现 v04 遗留内向面，新增失败测试后修正 v05 面朝向；最终验证和限制见 WorkLogs/2026-09-20-05-zero-refinement-head-pitch.md。
