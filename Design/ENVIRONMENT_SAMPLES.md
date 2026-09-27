# 零风格环境样品 / ZeroStyle v1

用户授权：先制作可复用树木与房屋样品，提高细节，用于本项目；风格参照现有主角零。同风格复用，新风格另建目录。

## 本批范围

- Broadleaf：8 m 阔叶树，分叉树干、独立叶片和非对称树冠。
- Pine：10 m 松树，分层枝条、簇状针叶轮廓。
- Sapling：4.5 m 幼树，较疏树冠，供林缘复用。
- Cottage：单层灰瓦木构民居，约 7 × 6 m，门窗、瓦片、梁柱和石基。
- Lodge：两层同风格小屋，约 8 × 7 m，额外檐廊与窗格。
- 独立样品地形与展示程序，示范实例复用、LOD、碰撞、材质及角色尺度。现有未提交地形、桥梁、角色控制器与 Build Settings 保留。

## 美术依据

采用 `Blender/Characters/ZeroHigh_v06_review.png` 及现有游戏角色：动漫化但非 Q 版，低饱和蓝灰与暖褐、哑光材质，明确中尺度结构。植被使用灰绿、深绿与暖叶缘；建筑以蓝灰瓦、暖木、米灰墙面配合。不是用户确认的剧情地点或建筑历史。

## 制作与验收

1. 以 Blender 可编辑结构生成同一物体四视图，消除多图结构漂移；保存生成参数和共同风格概念图。
2. 本机 Hunyuan3D MV + texture 生成对照初稿，保存原始 GLB、种子与实际状态。对照叶片孔隙、梁柱、窗框及屋顶轮廓，选择可用结构；不以生成成功代替美术验收。
3. Blender 完成米制原点、UV、三档 LOD、FBX、源文件及预览。细枝与建筑结构优先保留可编辑网格。
4. Unity 独立资产包、Prefab、展示地形和 Windows Player；排队编译、构建，在 Player 中看各样品近景及复用整体。

## 解耦约定

资产源与离线工具放 `Blender/Environment/ZeroStyle`、`Tools/EnvironmentSamples`；Unity 资产位于 `Assets/Art/Environment/ZeroStyle`。样品浏览器使用单独 runtime/editor 程序集，仅依赖 Unity 与 Input System；通过 Prefab 和清单交接，不依赖战斗/会话/旧项目，不改正式场景入口。离线生成失败只影响本批目录；运行时无模型服务或 Blender 依赖。新增风格使用不同根目录，不覆盖 v1。验收记录实际面数、文件引用、LOD、碰撞与画面，风摆、室内和完整岛屿散布暂不包含。
