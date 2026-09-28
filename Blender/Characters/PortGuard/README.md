# 港口守卫模型

首场港口哨所战斗的敌人。旧项目只读核对：`Assets/Game/Adventure/AdventureEncounter.cs:95–114`（单名港口守卫），以及 `docs/第一章角色绘图提示词表.md` 的港口守卫行与统一风格要求。使用当前磁盘内容，未修改旧项目。

## 文件与范围

- `References/turnaround.png`：内置 imagegen 生成的同角色四视图。`front/back/left/right.png` 为机械分图和透明画布缩放，用于混元输入，原图保留。
- `HunyuanSource/textured_mesh.glb`、`white_mesh.glb`：本机混元 MV Turbo 原始输出，已从临时缓存复制保存。`generation.json` 保存参数、耗时、输入 SHA256 和模型名称。
- `PortGuard_Source.blend`：归一化后的 40,000 面纹理源模型。
- `PortGuard.blend`：1.8 米、15,000 三角面、52 骨的可编辑模型与检查灯光/相机。
- `PortGuard.glb`：内嵌纹理和骨架的便携模型。
- 仓库根 `Unity/Assets/Art/Characters/PortGuard/`：FBX、外部 BaseColor、URP 材质、带骨架 Prefab 与独立预览场景。

模型已绑定与 `ZeroV04Game` 兼容的 52 骨 Generic 骨架，Unity Prefab 复用项目现有 `ZeroV04Game.controller`、Idle 和 Walk；守卫 FBX 不复制动作片段。枪、手套和臂具仍属于同一蒙皮网格，没有独立武器挂点或展开盾动画；因此港湾巡逻使用中立 Walk，而非主角的持枪双手姿态。当前只接入环境巡逻，没有港口战斗触发。手指与扳机细节简化，臂具青色细节在生成中弱化；1.8 米是本轮美术尺度选择，不是旧版剧情事实。

## 重建与验证

从仓库根执行：

```powershell
rtk proxy powershell -NoProfile -File Tools/BlenderAutomation/prepare_port_guard.ps1
rtk proxy D:/tool/hunyuan3d/Hunyuan3D2_WinPortable/python_standalone/python.exe -u Tools/BlenderAutomation/generate_port_guard.py
rtk proxy 'C:/Program Files/Blender Foundation/Blender 5.2/blender.exe' --background --factory-startup --python-exit-code 1 --python Tools/BlenderAutomation/build_port_guard.py
```

混元生成要求先运行 `D:/tool/hunyuan3d/启动多视图.bat`，检查 8080 的 MV 带纹理服务。生成脚本拒绝覆盖已有生成记录；若要新版本，先使用新的资产目录。Blender 重建会覆盖派生文件，手工修改前先另存版本。

Unity 使用个人 `unity-test-queue`，按 `RUNBOOK.md` 入队执行 `YuanQi.PortGuard.Editor.PortGuardAssetBuilder.Build`。该入口验证骨架路径、现有 Walk 曲线绑定、实际腿部变形和蒙皮包围盒，并生成 Prefab、材质、预览场景。预览场景可在 Unity 打开 `Assets/Art/Characters/PortGuard/PortGuardPreview.unity`，选择模型按 F 后环绕观察。

Blender 验证报告与五角度图：`Generated/Validation/port-guard/`；Unity 四面、两帧 Walk 渲染与导入检查：同目录 `unity/`。`verify_port_guard_rig.py` 检查两帧蒙皮画面没有塌缩；`model-report.json` 保存网格、骨架、动作来源和 FBX 往返结果。港湾路线由 `PortGuardPatrol` 驱动，运行证据见 `Generated/Acceptance/port-guard-patrol-release/`。这些检查不代表港口战斗或真人操作手感验收。
