# 港口守卫模型

首场港口哨所战斗的敌人。旧项目只读核对：`Assets/Game/Adventure/AdventureEncounter.cs:95–114`（单名港口守卫），以及 `docs/第一章角色绘图提示词表.md` 的港口守卫行与统一风格要求。使用当前磁盘内容，未修改旧项目。

## 文件与范围

- `References/turnaround.png`：内置 imagegen 生成的同角色四视图。`front/back/left/right.png` 为机械分图和透明画布缩放，用于混元输入，原图保留。
- `HunyuanSource/textured_mesh.glb`、`white_mesh.glb`：本机混元 MV Turbo 原始输出，已从临时缓存复制保存。`generation.json` 保存参数、耗时、输入 SHA256 和模型名称。
- `PortGuard_Source.blend`：归一化后的 40,000 面纹理源模型。
- `PortGuard.blend`：1.8 米、15,000 三角面的可编辑模型与检查灯光/相机。
- `PortGuard.glb`：内嵌纹理的便携模型。
- 仓库根 `Unity/Assets/Art/Characters/PortGuard/`：FBX、外部 BaseColor、URP 材质、Prefab 与独立预览场景。

这是静态造型资产。未绑定骨骼，未制作动作、武器独立挂点、展开盾动画或战斗接入。枪和手套属于同一网格，手指与扳机细节简化；臂具青色细节在生成中弱化。四面检查未见大面积缺面，服装/配件细节比输入软化。1.8 米是本轮美术尺度选择，不是旧版剧情事实。

## 重建与验证

从仓库根执行：

```powershell
rtk proxy powershell -NoProfile -File Tools/BlenderAutomation/prepare_port_guard.ps1
rtk proxy D:/tool/hunyuan3d/Hunyuan3D2_WinPortable/python_standalone/python.exe -u Tools/BlenderAutomation/generate_port_guard.py
rtk proxy 'C:/Program Files/Blender Foundation/Blender 5.2/blender.exe' --background --factory-startup --python-exit-code 1 --python Tools/BlenderAutomation/build_port_guard.py
```

混元生成要求先运行 `D:/tool/hunyuan3d/启动多视图.bat`，检查 8080 的 MV 带纹理服务。生成脚本拒绝覆盖已有生成记录；若要新版本，先使用新的资产目录。Blender 重建会覆盖派生文件，手工修改前先另存版本。

Unity 使用个人 `unity-test-queue`，按 `RUNBOOK.md` 入队执行 `YuanQi.PortGuard.Editor.PortGuardAssetBuilder.Build`。仅生成本资产目录的 Prefab、材质、预览场景，不修改正式关卡或 Build Settings。预览场景可在 Unity 打开 `Assets/Art/Characters/PortGuard/PortGuardPreview.unity`，选择模型按 F 后环绕观察。

Blender 验证报告与五角度图：`Generated/Validation/port-guard/`；Unity 四面渲染与导入检查：同目录 `unity/`。`model-report.json` 为本轮交付网格的统计与 FBX 往返结果。技术检查不代表绑定、动画和实战验收。
