# 偷渡海滩：独立 3D 环境关卡

后续接入：现已在正式主房间冒险门加入此环境，并复用原动作模组，新增可长按 Space 跳过的划船登岸开场；见 `BEACH_ADVENTURE_INTEGRATION.md`。本文保留环境资产制作及独立预览的范围说明。

## 已核对的内容与范围

用户授权使用本机 earth-builder 制作第一关，要求认真打磨。当前交付范围为可探索的海滩环境、登陆小艇、礁石、港口远景、通向哨所的路线、港湾守卫环境巡逻，以及原有两段剧情的阅读展示。没有新增剧情事实、战斗规则、奖励或持久化进度；哨所是本次环境路线终点。

只读来源为旧项目当前磁盘快照：

- `D:/Code/codex/codex-work/元气/Assets/Game/Adventure/ChapterOneContent.cs`：`StowawayBeach` 是 Story 起点，完成后才有 PortOutpost。
- `Assets/Game/UI/Adventure/ChapterOneRevealContent.cs`：海雾、黑礁、小艇、持续运作的港口吊机和输送管；运行时两段阅读文字逐字取自此处。
- `Assets/Resources/YuanQi/Adventure/ChapterOne/StowawayBeach.png`：月夜海岸、前景小艇、远处工业港口的构图参考。没有将该背景图片冒充 3D 成果。

`[INFERRED]` 具体海湾尺寸、路线坐标、资产摆放、可探索边界属于本次 3D 布景设计，不是旧版提供的精确地图。

## 制作与依赖边界

- earth-builder 原工具位于 `D:/tool/earth-builder`，只读。将其 `WorldConfig` 与生成器固定为项目内 Editor 适配版本，保留来源 SHA-256。`prepare_inputs.py` 生成适配版本和确定性高度图；`BeachLevelBuilder.Generate` 实际调用它生成 TerrainData，再加上本关材质和场景布置。
- `Unity/Assets/StowawayBeach/Editor/` 负责离线生成、材质绑定、Prefab、碰撞、检查和构建。生成器只替换本关 `Generated/`，不要在那里手工存放需要保留的编辑；永久改动写回配置、源模型或生成器。
- `Unity/Assets/StowawayBeach/Runtime/` 只依赖 Unity/Input System。角色与环境通过 Prefab/Camera/Terrain 显式字段交接；`PortGuardPatrol` 只管理六点闭环移动、朝向和现有 Animator 参数。运行时不调用 earth-builder、Blender 或旧项目，不读写冒险存档，不引用 Battle/Sessions。
- 零使用现有视觉 Prefab 和 Animator；树木与哨所小屋复用 ZeroStyle Prefab。保留这些可替换资产依赖，不改它们的源文件。
- 角色控制器拥有当前关卡内的移动/飞行/阅读状态，退出时释放鼠标；水边及地形边界回到登陆点。通过角色控制器走完整条路线验证通行。
- 正式游戏入口、Build Settings 和已有未提交地形保持原状；专用构建明确只包含本关场景。

## 资产与美术设计

256 m 高度场、1025 高度采样、512 地表权重图；湿砾、干沙、岩屑、海岸草地四层材质。海面是细分网格和动态法线/岸线泡沫，天空为月亮、星点与云层着色器。冷色月光与暖色码头灯形成视觉引导。

六件新建资产保存 Blender、FBX、UV、四视图和尺寸报告：LandingBoat、BasaltA/B、CargoCrane、CargoCrate、OakBarrel。小艇包括船底、搭接木板、肋骨、横座、船桨与缆绳；吊机包括桁架、驾驶室、钢索、吊钩与梯子。FBX 导入使用外层摆放节点，保留子模型的单位/轴向变换。

## 验收边界

检查 Unity 编译与 shader 错误、模型实际米制尺寸、材质和碰撞；在可见 Player 中走完整条路线，确认守卫实际移动，并拍摄登陆、船体、沿岸、港口、巡逻近景、哨所、全景与反向视角。截图用于实际视觉复查，日志通过本身不代表画面或真人手感通过。历史失败日志应保留，不冒充最终成功。

没有制作房屋室内、可操作吊机、港口哨所战斗、海水游泳、完整章节存档和环境音轨。巡逻守卫不会发现、追击或攻击玩家。
