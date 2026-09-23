# 本机混元 3D 白模初稿

本机实际部署目录是 `D:\tool\hunyuan3d\Hunyuan3D2_WinPortable`。`D:\tool\Hunyuan3D-2-WinPortable` 是整合包源码与说明目录，不是运行目录。

## 已核实的入口（2026-09-23）

- 双击 `D:\tool\hunyuan3d\启动白模.bat`。服务已运行时，脚本直接打开 `http://127.0.0.1:8080/`；未运行时，等待控制台显示 Uvicorn 监听 8080 后再打开网页。
- 当前预设：Hunyuan3D 2.0 mini、Turbo、显存优化等级 4、只生成几何。启动参数含 `--disable_tex`；启动器配置的文生 3D 也未启用。需要贴图或文生 3D 时，先通过 `Hunyuan3D2_WinPortable\启动.bat` 调整配置并单独验证。
- 当前网页及 `/config` 均返回 HTTP 200，`/shape_generation` 接口存在。`D:\tool\hunyuan3d\white_mesh_example.glb` 是已经生成并核对过 GLB 结构的图生白模样例。自动调用的输入与结果处理示例见 `D:\tool\hunyuan3d\verify_white_model.py`。
- 2.0 生成缓存位于 `D:\tool\hunyuan3d\Hunyuan3D2_WinPortable\Hunyuan3D-2\gradio_cache`；需要保留的结果应复制到明确的项目资产位置。

## 用于《元气》的流程

1. 特效所需的实体形状、岩石、断崖、建筑碎片等，先准备轮廓清楚的单物件参考图，在网页用图生白模快速取得 GLB 初稿。当前配置适合做几何初稿；粒子、光效和动画仍在 Blender/Unity 中制作。
2. 把选中的 GLB 导入 Blender，检查正反面、悬浮碎片、孔洞、比例和朝向；按游戏需要重拓扑或减面，确定原点、实际尺寸、UV、材质和碰撞简化形状。地形整体高度、道路与可走区域仍按关卡布局校准。
3. 保存可编辑 `.blend`，按本目录 `README.md` 的阶段快照和四视角流程检查；再导出游戏资产并在 Unity 中检查材质、碰撞、性能和可见画面。生成模型只是初稿，最终采用的资产以 Blender 源文件和 Unity 验收为准。

这份记录只核实了现有白模服务与示例 GLB；尚未针对《元气》的具体特效或地形生成新资产。
