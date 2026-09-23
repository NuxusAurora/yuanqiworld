# 本机混元 3D 白模工具接入说明（2026-09-23）

## 本次做了什么

- 区分整合包源码目录 `D:\tool\Hunyuan3D-2-WinPortable` 与实际运行目录 `D:\tool\hunyuan3d\Hunyuan3D2_WinPortable`，读取启动脚本、配置和已有的示例调用。
- 核实 `http://127.0.0.1:8080/` 与 `/config` 返回 HTTP 200，`/shape_generation` 接口存在；示例 `white_mesh_example.glb` 的文件长度与 GLB 头一致，包含一个网格。
- 在 `Tools/BlenderAutomation/HUNYUAN3D_LOCAL.md` 记录启动、图生白模、Blender 微调和 Unity 验收步骤，并从 Blender README 链接。未生成项目新资产，未运行 Unity 测试或构建。

## 下一步是什么

- 制作具体特效实体或地形模块时，提供对应参考图，生成候选 GLB，在 Blender 中整理并按项目流程导入、验收 Unity 资产。贴图和文生 3D 模式需另行启用并验证。
