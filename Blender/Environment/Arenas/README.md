# 对战场景资产

## 图片基准

- `../../../Design/Arenas/sea-cliff-concept-v1.png`、`ring-courtyard-concept-v1.png`：先由内置 image_gen 生成，之后按图制作。提示词在 `Design/Arenas/image-prompts.md`。
- 两图统一浅色风化石材、低矮围合、青铜嵌线和灰绿色织物。中央战斗区不放遮挡物，不改变半径 6 米的战斗站位。
- 图片是美术目标；引擎内结果需以实际 Player 截图为准。

## 拱门

- `Arch/References/{front,back,left,right}.png` 与 `prompts.json`：同一拱门四视图，来自庭院场景图。
- `Arch/HunyuanSource/`：本机多视图带纹理生成的白模、纹理 GLB 和参数记录。Front 同时用于纹理生成；永久保留结果，不依赖 Gradio 缓存。
- `Arch/ArchRaw.blend`：高度校准为 6 米的原始模型；`Arch/Arch.blend`：焊接近重合顶点、统一法线、减面后的可编辑模型。原 40,000 面，导出约 22,000 面；实际尺寸以 `mesh-report.json` 为准。
- Unity：`Assets/Art/Environment/Arenas/Models/Arch.fbx` 与 `Textures/ArchBaseColor.png`。四个庭院入口共用同一网格、材质。

重建初稿用 `Tools/BlenderAutomation/generate_arena_arch.py`，要求本机混元 MV 纹理服务已就绪。脚本拒绝覆盖已记录的生成结果。

Blender 导入：`prepare_arena_arch.py -- --raw`；按项目 `review_static_asset.py` 保存并渲染修改前快照；运行 `prepare_arena_arch.py` 整理、导出，再做修改后四面检查。

## 细节模块

`Details/` 保留栏杆、旗帜、训练木桩、罗盘各自的 `.blend` 和四视图。`Tools/BlenderAutomation/build_arena_details.py` 根据场景图建立模块，先输出一致几何的四面参考，再应用倒角/实体厚度并导出 FBX。

- 栏杆：双横杆、圆环徽记、低石柱；保留玩家视野。
- 旗帜：灰绿布料、轻微布褶与青铜纹饰；当前为静态网格。
- 罗盘：平面八向纹样和三条圆环；不作为碰撞障碍。
- 木桩：木质支架和绳圈；只摆在战斗区外围。

树木复用 ZeroStyle 已有 Prefab；岩岸复用永久保存的 `StowawayBeach/Models/BasaltA/B.fbx`，更换为本场景石材。场景拼装源码是 `Unity/Assets/Editor/ArenaEnvironmentBuilder.cs`；烘焙的场景、环境 Prefab、石台/看台网格也保留在 Unity 工程中。

## 边界

`ArenaSceneExplorer` 仅管理预览角色、相机和场景返回；不依赖战斗规则，不创建 GameSession 的战斗请求。主房间显式绑定联网门的预览入口。人机模式仍由原 BattleNavigation/战斗控制器负责。没有网络协议、房间匹配或在线状态同步。

验证入口和实际结果见项目 RUNBOOK、HANDOFF 及本次 WorkLog。
