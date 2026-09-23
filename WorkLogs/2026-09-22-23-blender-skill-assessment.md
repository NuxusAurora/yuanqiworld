# 外部 Blender skill 适用性评估（2026-09-22）

## 本次做了什么

- 阅读 `https://github.com/jithinolickal/blender` 的 README、`skills/blender/SKILL.md`、参考目录与 `viewport_helpers.py`。它是指导 AI 通过另行安装的 Blender MCP 操作 Blender 的 skill，并非 Blender 软件、MCP 服务端或可直接导入的游戏资产库。
- 对照本项目 `Tools/BlenderAutomation/README.md`、现有角色/武器/环境脚本与最新交接。四视角核查、阶段版本保存、逐部件参数化建模对静态环境模块有参考价值；项目已具备批处理生成、`.blend`/FBX 导出、贴图/骨骼/动画验证及 Unity Player 验收。
- 该 skill 的示例集中于木板、圆盘、家具、Cycles 材质及渲染；未见 Unity/FBX、角色蒙皮、动作重定向或游戏资产验证的指导。Blender 程序材质不能直接替代本项目使用的烘焙贴图。建议按需借鉴流程，不整体接入为工程依赖。
- 这是文档与仓库内容的静态评估；未安装 Blender MCP，未运行外部代码或修改游戏资产。评估前已有的地形/港口模块未提交改动保持原状。

## 下一步是什么

- 制作下一个静态环境模块时，可试用四视角截图核查和阶段版本保存；若对实际建模迭代有可测的帮助，再将局部做法写进现有 Blender 自动化脚本，不替换现行导出和 Unity 验收。
