# ZeroStyle v1 环境样品

以项目现有主角零为风格参照：低饱和蓝灰、暖褐、哑光和动漫化清晰结构。首批三种树和两种房屋；同风格优先实例化 Prefab，新风格另建目录，不复制并修改每一个实例的材质。

每件目录保存：

- `front/back/left/right.png`：同一 Blender 结构的正交四视图，透明背景，匹配尺度。
- `*_source.blend`：减面前源文件；`*.blend`：包含三档 LOD 的可编辑源文件（LOD1/2 默认不参与渲染）。
- `parameters.json`：尺寸、面数与资产选择信息；完整生成算法在 `Tools/EnvironmentSamples/build_assets.py`，种子为 9272026。
- `hunyuan-review.json`：本批五件混元初稿均已完成并评审，未采用；原始白模、纹理 GLB、输入与参数保留在本机 `Generated/LocalArchives/ZeroStyle/HunyuanDrafts/<名称>/`，不纳入游戏资源或 Git。
- `preview.png`：Blender 材质预览；实际游戏外观以 Unity Player 为准。

独立瓦片、梁柱、窗格、石基、枝条及叶片为可编辑网格。叶片双面由 Unity 材质渲染；LOD 会减少叶片数量并调整保留叶片尺度，不能只对零散叶片做整体减面。材质使用局部区域色和轻微程序化表面变化，无外部素材依赖。

`house-style-concept.png` 由内置 image_gen 生成，作为配色/建筑语言参考，非最终资产截图。实际模型刻意与零保持较干净的风格，未照搬概念图的重度旧化。

## 适用边界

树木目前是静态样品，无风摆。房屋为外观资产，无可进入室内、开门或导航。碰撞用树干胶囊和房屋盒体，未拿高模整树作碰撞。样品场景演示复用、地表纹理与角色尺度，不代表已替换元初岛正式地形。

## 来源

几何与表面生成脚本为本任务在项目内创建；风格参考为项目已有角色。Hunyuan 模型产生的对照稿须保留其 `generation.json` 与本机模型来源，不能把模型许可证省略为自制几何许可。
