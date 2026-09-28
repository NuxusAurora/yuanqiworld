# 第一关港口守卫建模（2026-09-27）

## 本次做了什么

- 只读核对旧项目首战配置：港口哨所只有一名港口守卫；造型沿用旧角色提示词表中的防雨军帽、深蓝灰短军衣、皮护具、短枪和 Duang 臂具。
- 内置 imagegen 生成一致四视图，保存原图、分图与完整提示词。本机运行 `启动多视图.bat`，实际验证 MV 带纹理接口，以 seed 92741、5 steps、256 resolution 生成模型，约 82 秒。白模、带纹理 GLB 与参数已复制进项目，不依赖 Gradio 缓存。
- Blender 保存 40,000 面源模型；先焊接接缝顶点，再减面、修复法线、校准 1.8 米尺寸。交付约 15,000 面 Blend/GLB/FBX、纹理、Unity URP 材质和 Prefab、独立预览场景。
- 制作可复用的分图、混元生成、Blender 导出及 Unity Editor 资产检查工具；更新 RUNBOOK、HANDOFF 和资产说明。工具不引用玩法程序集，运行时无混元/Blender 服务依赖。

## 验证与证据

- 最终网格 14,998 三角面、7,501 顶点、1 个 UV 层、开放边 0、有向体积约 0.15035 m³；实际高度 1.80058 m。`model-report.json` 保存统计。
- Blender FBX 独立重新导入：面数、尺寸、UV 和材质检查通过；五角度渲染位于 `Generated/Validation/port-guard/`。
- 首次 Unity 队列 #135 文件检查通过，但四面图显示大量缺面，因此未视作美术验收通过。定位到 UV 接缝顶点在减面前未焊接，导致后续重新定向法线不一致。只在减面后焊接仍有 5,224 条开放边；改为先焊接再减面后开放边归零。
- 最终 Unity 队列 #136 退出 0，`unity/result.txt` 写入 `PORT_GUARD_UNITY_PASS`；`unity-final.log` 记录导入和生成。查看四面 URP 渲染，原缺面消失，未使用双面材质遮盖问题。
- 未运行完整玩法测试、构建新 Player 或接入战斗；本轮只改静态资产与离线制作工具。已有 Animator、Build Settings、地形和桥梁工作保留。生成日志、渲染证据、Blender 自动备份不提交。

## 下一步是什么

- 可打开 `Blender/Characters/PortGuard/PortGuard.blend` 或 Unity 的 `PortGuardPreview.unity` 检查造型。
- 若要投入战斗，先拆分右手短枪与左臂盾、精修手指和扳机，再制作骨骼/权重/动作并接入港口哨所。当前短枪、手指和臂具细节软化，青色纹样弱于参考；不能将静态模型当作已完成的动画角色。
