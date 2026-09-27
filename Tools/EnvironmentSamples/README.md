# 环境样品离线制作与验收

从 YuanQi_3D 仓库根运行。仅修改 ZeroStyle 样品目录，不修改正式世界、战斗、角色和 Build Settings。

## 生成

```powershell
rtk proxy "C:/Program Files/Blender Foundation/Blender 5.2/blender.exe" --background --factory-startup --python-exit-code 1 --python Tools/EnvironmentSamples/build_assets.py
```

将重新生成本批源文件、四视图及 FBX。修改已有样品前，按 `Tools/BlenderAutomation/README.md` 运行 `review_static_asset.py` 保存四角度快照。修改后同样复查；不要用此命令覆盖手工编辑而未归档的源文件。

混元对照（先检查本机 MV 带纹理服务 8080 已启动）：

```powershell
rtk proxy "D:/tool/hunyuan3d/Hunyuan3D2_WinPortable/python_standalone/python.exe" -u Tools/EnvironmentSamples/hunyuan_compare.py Cottage
```

不传名字则按五件样品逐个生成。程序跳过已有 `generation.json` 或 `hunyuan-review.json`，另一次实验应另建版本目录；服务输出复制到 `HunyuanDraft/`，不依赖临时缓存。第一次 384 分辨率阔叶树试验产生约 83 MB 白模，减面长时间未完成，未采用；默认对照使用 256。树叶薄片与空隙是生成模型的重点检查项目。

本批五份纹理初稿全部生成成功，评审后均未采用。`finalize_records.py` 将原稿及输入移至 `Generated/LocalArchives/ZeroStyle/HunyuanDrafts/`，把评审和实际参数写回资产目录。`review_exports.py -- Cottage Lodge` 检查五件 FBX 往返、UV、面数及尺寸，并渲染指定资产与混元的对照图；支持从归档读取。`normalize_exports.py` 仅用于已有源文件的重复面/三角化与法线整理，原始生成器已含相应修正。

## Unity

通过 `unity-test-queue` 执行 Unity 的 `YuanQi.EnvironmentSamples.Editor.EnvironmentSampleBuilder.Build`。该入口导入 FBX、制作三档 LOD/碰撞 Prefab、建立独立 64 m 样品场景，检查面数严格下降和 URP 材质，再构建专用 Player。生成 Terrain 高度间距为 0.125 m；这只是采样间距，不等同真实地理精度。

输出：

- Prefab：`Unity/Assets/Art/Environment/ZeroStyle/Prefabs/`。
- 场景：`Unity/Assets/EnvironmentSamples/ZeroStyleSamples.unity`。
- 可交互程序：`Builds/EnvironmentSamples/ZeroStyleSamples.exe`。
- 自动检查参数：`-sampleReview <绝对输出目录>`，记录五种 Prefab 的射线碰撞及八个实际渲染视角，完成后退出。应在可见窗口运行；无图形或最小化窗口不能替代实际画面验收。
- 操作：WASD，按住右键转向，Shift 加速，空格跳跃；Tab 切换步行/飞行，飞行时 Q/E 升降；Esc 释放鼠标。

## 扩展

正式场景可直接引用上述 Prefab，旋转及有限统一缩放实现复用。每个风格包拥有自己的资源路径；不要复制样品浏览器进入正式玩法。Runtime 样品程序集只依赖 Input System，不依赖 Battle、Sessions 或旧项目。Hunyuan 与 Blender 只在制作阶段使用，游戏无需连接本机服务。
