# 零 v07：分件生成与骨架绑定

本版本按「完整四视图 → 五套部件小四视图 → 混元分别生成 → 共享骨架绑定 → Blender 拼接精修」制作。制作版保存在本目录；用户确认接入后，新增 `ZeroModular_v07_Game.blend`，通过稳定的 Unity `ZeroV04Game.fbx` 与 `ZeroV04Visual.prefab` 入口接入正式游戏。

## 交付文件

- `References/turnaround.png`：以项目已确认的 `Blender/References/ZeroTurnaround.png` 为来源重新生成，沿用游戏后续确认的无披风、无背兜帽、双腰刀、右靴枪套。
- `Parts/{head,torso,pants,forearm,boot}/turnaround.png`：独立部件四视图；各目录 `front/back/left/right.png` 是统一尺度的 768×768 输入。`views.json` 保存实际裁切矩形与哈希。没有将整个人物图交给混元。
- 各部件 `HunyuanSource/`：永久保存原始白模、纹理 GLB 和 `generation.json`，不依赖混元缓存。
- 各部件 `rigged.glb`：生成后的绑定部件。前臂文件包含左右护腕和重建的连续五指手部。
- `ZeroModular_v07.blend`：可编辑装配、52 骨共享骨架、现有待机/走跑/跳跃动作及审查灯光。
- `ZeroModular_v07.fbx` / `ZeroModular_v07.glb`：制作版静态绑定导出。游戏版另由 `Tools/BlenderAutomation/export_zero_modular_game.py` 生成 `ZeroModular_v07_Game.blend` 和 Unity 下的 `ZeroV04Game.fbx`，含完整 14 个动作；`game-export.json` 记录游戏导出范围。
- `Textures/`：五件混元部件的外部贴图；Blend 同时打包图片。手部使用独立皮肤/手套材质，刀具复用项目已有资产。
- `Review/`：正背左右、整体、脸部、待机/走/跑实渲染；`verification.json` 是模型与 FBX 检查结果。

## 本轮精修

统一米制尺寸与原点；五个部件独立减面、清理小碎片和法线；调整袖口与前臂的重叠，镜像左右前臂及靴子；平滑局部发束表面；按腰胯、肩肘、膝踝分配渐变权重。腰刀复用 v06 源雕塑，右靴空枪套为独立 Blender 网格并绑定右胫骨。

按用户“手掌不自然、手腕到手指像骨折”反馈，最终没有采用生成手掌或旧手套块。`zero_modular_hands.py` 重建掌部、虎口、拇指与四指，合成每侧一个连续闭合网格；指套是同一表面的材质区，不再叠壳。校正护腕中心线，手套上缘延伸入护腕，统一腕部蒙皮过渡；手骨及指骨静止方向整体沿前臂调整。制作版七动作供造型检查，游戏导出另做待机/持枪参考姿势适配，补齐战斗动作，并以新掌心坐标重算靴部拔枪接触。

绑定在制作过程中执行。混元 API 本身不生成骨架；生成器在每个部件完成后立即调用 Blender 绑定，全部完成后再装配完整版本。骨名和父子层级沿用项目既有 52 骨，双手静止朝向已调整，不可假定与旧模型静止姿势完全相同。

接入期间按用户静止造型反馈继续调整：掌指宽度增加 22%、厚度增加 40%、长度增加 8%，在腕部渐变收回，指骨使用同一形变映射；上臂衣袖局部增厚 18%，小臂横截面增加 15–24%。双臂静止向内收 8°，上臂/小臂外张角约为 12.34°/9.35°，网格与绑定静止矩阵一起更新。护臂隐藏上端延伸进入袖口，肘部过渡采用相同权重；衣摆侧片不再误跟随前臂。`arm-rest-front/back.png` 为静止衔接近景。

靴子反馈定位为裤管与胫骨不共轴：生成裤装的下腿中心约为左右 0.116 m，靴筒/踝骨在约 0.150 m。将裤装小腿向外调整最多 35 mm，向大腿平滑消退；靴子保留正确的踝骨定位和地面高度。`boots-front/back.png` 与核验中的 `bootCuffAlignment` 检查两侧衔接。

后续常态手臂贴身反馈定位到 `Idle` 动作：旧动画抵消原较宽的静止上臂，在新骨架下变成向内偏转。`zero_modular_pose.py` 相对继承动画向外修正 18°，实际全循环上臂外展 6.29–10.41°，手腕至少位于肩部外侧 49.4 mm；保留呼吸循环、肢体长度和制作版其他动作。修正会记录动作属性，重复运行不会叠加偏转。`Review/idle-front.png` 是修正后的动画姿势，区别于绑定静止四视图；`verification.json` 的 `idleArmClearance` 及 Unity 导入资产测试检查此行为。

抬臂检查进一步发现混元把腋下衣身与袖子融合，单改坐标权重或沿网格平滑权重都不能消除桥接面的拉伸。最终沿左右袖缝拆分为衣身/左袖/右袖三个封口表面岛，保留同一对象和原外部 UV，新增深色 `Zero07_SleeveLining` 内衬；`SleeveRegion` 标记控制归属，衣身不含手臂权重。`arms-raised-front/side.png` 验证抬臂时不再出现原长尖角。

## 重建与核验

当前下半脸按用户要求重新由混元生成，替代上一轮仍被指出损坏的轮廓。`Parts/lower_face/` 保存独立小四视图、四张输入、提示词、原始白模/纹理 GLB、即时绑定副本与生成/装配回执。本轮使用标准启动器的 8080 MV Turbo 服务，steps=8、octree=384、seed=100707，Front 提供纹理，实际生成耗时约 118 秒。生成完成后立即绑定 52 骨，原始五件混元源保留。

`Tools/BlenderAutomation/zero_lower_face.py` 从外侧采样新生成的嘴唇、脸颊、下颌及下巴表面，转接到细分后的连续头部拓扑；沿边界渐变并局部平滑，保留上部脸/发型、耳部及后颈，继承新表面的自定义法线。使用外侧采样避开混元的内部重叠面；新颜色先按表面取样再烘焙到原头部 UV 图表，避免跨越新模型 UV 岛时拉花。头部仍为一个闭合网格，继续使用同名 `head_BaseColor.png`，Unity 无新增运行时材质或依赖。下颌刚性随 Head，喉部过渡至 Neck。

完整构建和现有比例修订入口会在旧版颈/下巴预处理后应用这份生成源，标记防止重复叠加；旧局部雕刻仅保留为确定性的基底处理，不再代表最终下颌表面。当前制作版 **255100** 三角面、29 网格、52 骨。采用表面 7575 个完全替换点到混元源的最大偏差约 0.000131 mm；核验检查输入源哈希、闭合接缝及五种头部姿态。原始片段背面有贴图伪影，未用于角色后颈；绑定审查副本清理一个重复面，原始 GLB 未改。游戏验证与当前预览见 `WorkLogs/2026-10-07-03-zero-lower-face-regeneration.md`。

裁切新片段使用混元随附 Python（包含 NumPy/Pillow）：`rtk proxy "D:/tool/hunyuan3d/Hunyuan3D2_WinPortable/python_standalone/python.exe" -X utf8 Tools/BlenderAutomation/prepare_zero_modular_views.py lower_face`。生成入口为同一 Python 执行 `generate_zero_lower_face.py --cache Generated/Tasks/<本任务目录>`；已有生成回执会拒绝覆盖，进一步重生成须另存版本并更新消费入口。已有生成源的装配修订用下面的 Blender 命令将脚本换成 `zero_modular_proportions.py`；之后游戏导出、Prefab 刷新、定向测试和实机验收步骤相同。

上一轮下巴反馈曾通过 `Tools/BlenderAutomation/zero_modular_face.py` 局部修订：尖端上移约 7.3 mm，局部收回并圆润，细分/平滑稀疏的下颌及喉部表面；下颌刚性跟随 Head，喉部渐变至 Neck，修复按高度简单混合导致的转头拉扯。口鼻眼睛和上部头发坐标/UV 保留，自定义法线在原编码精度内保留；全部静止骨和动作保留，Neck 仍为 60 mm。完整构建及下方比例脚本均会在缩短颈部后调用，版本标记防止叠加。新增 `Review/chin-front/side/threequarter.png`，配合五张 `neck-*.png` 检查头部转动；制作核验新增五种姿态的刚性下颌检查。游戏更新及实机十张世界/战斗头部近景见 `WorkLogs/2026-10-07-01-zero-chin-refinement.md`。

脖子过长反馈通过 `Tools/BlenderAutomation/zero_modular_proportions.py` 修订：颈部缩短 25 mm，隐藏基部平滑衔接衣领，脸及发型刚性下移，保留 UV、权重和原动作曲线；Neck 静止长度从 85 mm 改为 60 mm，Head 关节和游戏 FaceForward 同步。完整构建会应用同一修正；只修订现有制作版时，用下方 Blender 命令改为该脚本，再执行游戏导出、Unity Prefab 刷新和构建。重复执行不会再次压缩。`Review/neck-front/side/down/up/turn.png` 检查衔接；游戏低头限制为 25°、抬头 25°、转头 65°，保留实例平滑和视角控制。

在仓库根执行，`rtk` 前缀必需：

```powershell
rtk proxy python -X utf8 Tools/BlenderAutomation/prepare_zero_modular_views.py head torso pants forearm boot
rtk proxy python -u -X utf8 Tools/BlenderAutomation/generate_zero_modular.py --url http://127.0.0.1:8081
rtk proxy "C:/Program Files/Blender Foundation/Blender 5.2/blender.exe" --background --factory-startup --python-exit-code 1 --python Tools/BlenderAutomation/build_zero_modular.py -- --final --render
rtk proxy "C:/Program Files/Blender Foundation/Blender 5.2/blender.exe" --background --factory-startup --python-exit-code 1 --python Tools/BlenderAutomation/verify_zero_modular.py
```

只需重新拼接/绑定时运行后两条，无须重跑混元。生成器保护已有 `generation.json`，修改输入后应新建资产版本并更新制作脚本的输出目录，不能把旧生成回执当作新输入的结果。

本机标准混元入口见 `Tools/BlenderAutomation/HUNYUAN3D_LOCAL.md`。原五件生成时 8080 被已有 Python 静态服务占用，因此使用启动器相同的本地 Python、模型缓存和 `--mv --turbo --profile 4` 参数，额外指定 `--port 8081`；没有停止当时的 8080 服务。原五件实际 steps=5、octree=256、chunks=8000，Front 提供纹理参考，实际种子和耗时见每件回执。原五件任务结束后停止自建的 8081 服务；本次下半脸任务使用上文的 8080 参数。

## 验证范围与剩余限制

最终为 29 个绑定网格、255100 三角面、52 骨。检查了四面和动作实渲染，以及 `hand-open/hand-fist/hand-grip.png`、静止手臂近景。双手各一个闭合连通表面；所有顶点权重归一化；七动作各三个姿态检查通过，345 个动画帧的双侧手腕轴线与连接位置通过；采样姿态手部最长边约 5.59 mm。FBX 与 GLB 回读保留网格、52 骨、材质与权重。GLB 导入器的 Icosphere 是骨骼显示辅助对象，不是导出角色网格。

当前为拼接精修并接入游戏的版本，下半脸已独立重新生成。近景唇线仍偏柔和，极端转头时原颈侧纹理/表面仍有折面；发束仍有图生几何的细碎起伏，背面布料细节也可继续提升。没有表情骨、完整手工四边面拓扑、LOD 或布料模拟。上面的 `verification.json` 仅覆盖制作版；当前游戏验证见 `WorkLogs/2026-10-07-03-zero-lower-face-regeneration.md` 和项目 RUNBOOK，原接入记录保留在 `WorkLogs/2026-10-06-01-zero-v07-integration.md`。

早期把开放的头发表面体素重建的尝试导致缺面，已弃用；交付保留原头部发型并做局部平滑，下半脸使用本次的新生成表面。原五件 GLB 未改，新下半脸原始 GLB 也单独保留。
