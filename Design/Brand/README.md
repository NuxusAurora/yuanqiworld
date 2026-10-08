# 元气标志

采用用户本次最终提供的菱形双折角、两组断线图形。`user-reference.png` 原字节保存；其白底、圆角和截图深色外框不属于标志。

- `yuanqi-logo.svg`：透明底可编辑矢量；八块独立轮廓，保留原图比例和空隙。
- `yuanqi-logo.json`：唯一轮廓及尺寸输入，图像坐标转为平面几何。与参考图二值轮廓的交并比为 98.57%，清理了抗锯齿边缘。
- 制作源：`../../Blender/Environment/Arenas/Details/YuanQiLogo/YuanQiLogo.blend`，同目录含四面和斜视参考及 `mesh-report.json`。
- Unity模型：`../../Unity/Assets/Art/Environment/Arenas/Models/YuanQiLogo.fbx`；使用独立 `YuanQi graphite` 材质，深色、哑光、非发光。

本次仅替换单人海崖对战岛 `SeaCliffEnvironment.prefab` 中央罗盘。图形约3.298×4米；底面3毫米、顶面9毫米，八块闭合几何无碰撞，无运行脚本。保留已有石台与青铜边圈；联网庭院继续使用罗盘。

重建、定向迁移与实机检查命令集中在 `../../RUNBOOK.md` 的“元气标志”章节。旧Compass源及FBX保留。生成器不调用图像或AI模型生成服务：用户已给出完整平面轮廓，直接描线并在Blender浅挤出可保持标志形状。

边界约定：输入轮廓/Blender/FBX只承载静态外观；Editor装配器单向引用资产，既有海崖Prefab负责实例共享及场景卸载。安装入口先验证新资产再保存；只更新该Prefab，不重建手工场景。正常Battle/Flow/GameSession无反向引用、共享状态或新增回调。完成后的实际复查与功能证据见独立WorkLog。

## Windows 程序图标

`YuanQi.ico` 与 `Unity/Assets/Art/Branding/YuanQiIcon-*.png` 复用同一个 `yuanqi-logo.json`，不截取截图外框。图形高度占图标84%，保留原比例和两组断线；黑色标志配白色圆角底，四角透明，在深浅桌面背景均保持对比。PNG包含16/24/32/48/64/128/256/512/1024像素，ICO包含16至256的七档。

确定性导出入口 `Tools/Branding/export_player_icon.py`（Pillow）；Unity默认128px及Standalone八档绑定由纯Editor `PlayerBranding.Configure` 管理。正式与战斗预览构建入口均调用它，未来构建沿用同一品牌资产。配置和实机验证命令集中在RUNBOOK“Windows程序图标”；Windows自动生成的24/96/192px EXE资源有缩放差异，不是额外的Unity图标槽。

图标资产只进入PlayerSettings/打包资源；不引用战斗、场景或GameSession，不创建运行时状态。原生窗口HICON与EXE资源的提取预览已检查；独立验证、并发源码范围及解耦复查见 `WorkLogs/2026-10-08-01-yuanqi-exe-icon.md`。
