# 零 v07：分件生成与骨架绑定

本版本按「完整四视图 → 五套部件小四视图 → 混元分别生成 → 共享骨架绑定 → Blender 拼接精修」制作。它是独立的角色制作资产，没有替换 Unity 中的 ZeroV04Game，也没有改动现有游戏动画、玩法和挂点。

## 交付文件

- `References/turnaround.png`：以项目已确认的 `Blender/References/ZeroTurnaround.png` 为来源重新生成，沿用游戏后续确认的无披风、无背兜帽、双腰刀、右靴枪套。
- `Parts/{head,torso,pants,forearm,boot}/turnaround.png`：独立部件四视图；各目录 `front/back/left/right.png` 是统一尺度的 768×768 输入。`views.json` 保存实际裁切矩形与哈希。没有将整个人物图交给混元。
- 各部件 `HunyuanSource/`：永久保存原始白模、纹理 GLB 和 `generation.json`，不依赖混元缓存。
- 各部件 `rigged.glb`：生成后的绑定部件。前臂文件包含左右护腕和重建的连续五指手部。
- `ZeroModular_v07.blend`：可编辑装配、52 骨共享骨架、现有待机/走跑/跳跃动作及审查灯光。
- `ZeroModular_v07.fbx` / `ZeroModular_v07.glb`：带骨骼和权重的静态绑定姿势导出；不烘焙动作，动作保存在 `.blend` 中。
- `Textures/`：五件混元部件的外部贴图；Blend 同时打包图片。手部使用独立皮肤/手套材质，刀具复用项目已有资产。
- `Review/`：正背左右、整体、脸部、待机/走/跑实渲染；`verification.json` 是模型与 FBX 检查结果。

## 本轮精修

统一米制尺寸与原点；五个部件独立减面、清理小碎片和法线；调整袖口与前臂的重叠，镜像左右前臂及靴子；平滑局部发束表面；按腰胯、肩肘、膝踝分配渐变权重。腰刀复用 v06 源雕塑，右靴空枪套为独立 Blender 网格并绑定右胫骨。

按用户“手掌不自然、手腕到手指像骨折”反馈，最终没有采用生成手掌或旧手套块。`zero_modular_hands.py` 重建掌部、虎口、拇指与四指，合成每侧一个连续闭合网格；指套是同一表面的材质区，不再叠壳。校正护腕中心线，手套上缘延伸入护腕，统一腕部蒙皮过渡；手骨及指骨静止方向整体沿前臂调整。v07 内的七个动作重新校准腕部旋转和逐指屈曲，避免沿用旧手型的扭转补偿。游戏原动作没有改动；以后接入持枪动作需重新校准实际武器接触，当前握持预览没有枪。

绑定在制作过程中执行。混元 API 本身不生成骨架；生成器在每个部件完成后立即调用 Blender 绑定，全部完成后再装配完整版本。骨名和父子层级沿用项目既有 52 骨，双手静止朝向已调整，不可假定与旧模型静止姿势完全相同。

## 重建与核验

在仓库根执行，`rtk` 前缀必需：

```powershell
rtk proxy python -X utf8 Tools/BlenderAutomation/prepare_zero_modular_views.py head torso pants forearm boot
rtk proxy python -u -X utf8 Tools/BlenderAutomation/generate_zero_modular.py --url http://127.0.0.1:8081
rtk proxy "C:/Program Files/Blender Foundation/Blender 5.2/blender.exe" --background --factory-startup --python-exit-code 1 --python Tools/BlenderAutomation/build_zero_modular.py -- --final --render
rtk proxy "C:/Program Files/Blender Foundation/Blender 5.2/blender.exe" --background --factory-startup --python-exit-code 1 --python Tools/BlenderAutomation/verify_zero_modular.py
```

只需重新拼接/绑定时运行后两条，无须重跑混元。生成器保护已有 `generation.json`，修改输入后应新建资产版本并更新制作脚本的输出目录，不能把旧生成回执当作新输入的结果。

本机标准混元入口见 `Tools/BlenderAutomation/HUNYUAN3D_LOCAL.md`。本轮 8080 被已有 Python 静态服务占用，因此使用启动器相同的本地 Python、模型缓存和 `--mv --turbo --profile 4` 参数，额外指定 `--port 8081`；没有停止 8080 服务。实际 steps=5、octree=256、chunks=8000，Front 提供纹理参考，实际种子和耗时见每件回执。本轮结束后停止自建的 8081 服务。

## 验证范围与剩余限制

最终为 29 个绑定网格、218550 三角面、52 骨。检查了四面和动作实渲染，以及 `hand-open/hand-fist/hand-grip.png` 近景。双手各一个闭合连通表面；所有顶点权重归一化；七动作各三个姿态检查通过，345 个动画帧的双侧手腕轴线与连接位置通过；采样姿态手部最长边约 3.91 mm。FBX 与 GLB 回读保留网格、52 骨、材质与权重。GLB 导入器的 Icosphere 是骨骼显示辅助对象，不是导出角色网格。

当前为完成首轮拼接精修的绑定制作版。发束仍有图生几何的细碎起伏，面部近景纹理和背面布料细节仍可进一步人工雕刻/重绘。没有表情骨、完整手工四边面拓扑、LOD、布料模拟或 Unity Player 验收；不能称为已替换游戏的最终角色。

一次把开放的头发表面体素重建的尝试导致缺面，已弃用；交付保留完整原始头部并仅做局部平滑，原 GLB 未改。
