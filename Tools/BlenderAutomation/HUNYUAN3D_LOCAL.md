# 本机混元 3D 模型初稿

本机实际部署目录是 `D:\tool\hunyuan3d\Hunyuan3D2_WinPortable`。`D:\tool\Hunyuan3D-2-WinPortable` 是整合包源码与说明目录，不是运行目录。

## 已核实的入口（2026-09-23）

- 需要生成纹理时，使用 `D:\tool\hunyuan3d\Hunyuan3D2_WinPortable\启动.bat` 打开启动器；其当前配置已启用纹理生成。服务启动后打开 `http://127.0.0.1:8080/`。当前运行的 Hunyuan3D 2.0 mini、Turbo、显存优化等级 4 进程加载了 `--texgen_model_path`，没有 `--disable_tex`。
- `D:\tool\hunyuan3d\启动白模.bat` 是仅生成白模的快捷脚本。它在尚无服务时以 `--disable_tex` 启动；如果 8080 已有混元服务，则只打开现有网页，保留现有服务的模式。
- 当前网页及 `/config` 均返回 HTTP 200，图生白模 `/shape_generation` 与带纹理生成 `/generation_all` 接口存在。缓存中已生成 `textured_mesh.glb`，文件包含网格、材质和纹理图像。`D:\tool\hunyuan3d\white_mesh_example.glb` 是白模样例；白模自动调用见 `D:\tool\hunyuan3d\verify_white_model.py`。文生 3D 仍未启用。
- 启动器“模型选择”另有“多视图输入（MV）”选项，对应 `--mv` 与 Hunyuan3D-2mv，可输入 Front、Back、Left、Right 四个视角。当前保存的 `--mini` 配置与运行进程仍为单图模式；使用多视图前需要切换模式并重启，首次可能下载 MV 权重。根据本机 `gradio_app.py`，MV 生成几何可读入 1–4 个视角，贴图阶段使用 Front 图，因此制作带纹理模型时需提供 Front 并重点检查背面贴图。
- 2.0 生成缓存位于 `D:\tool\hunyuan3d\Hunyuan3D2_WinPortable\Hunyuan3D-2\gradio_cache`；需要保留的结果应复制到明确的项目资产位置。

## 用于《元气》的流程

1. 特效所需的实体形状、岩石、断崖、建筑碎片等，先准备同一物体轮廓与材质一致的多个角度参考图，优先在 MV 模式生成白模或带纹理 GLB 初稿；只需单图快速预览时可沿用 mini 模式。粒子、光效和动画仍在 Blender/Unity 中制作。
2. 把选中的 GLB 导入 Blender，检查正反面、悬浮碎片、孔洞、比例和朝向；按游戏需要重拓扑或减面，确定原点、实际尺寸、UV、材质、纹理图像和碰撞简化形状。地形整体高度、道路与可走区域仍按关卡布局校准。
3. 保存可编辑 `.blend`，按本目录 `README.md` 的阶段快照和四视角流程检查；再导出游戏资产并在 Unity 中检查材质、碰撞、性能和可见画面。生成模型只是初稿，最终采用的资产以 Blender 源文件和 Unity 验收为准。

这份记录核实了当前带纹理服务、已有白模样例和缓存中的带纹理 GLB；尚未针对《元气》的具体特效或地形生成新资产。
