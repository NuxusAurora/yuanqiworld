# 静态 Blender 资产快照与四视角检查（2026-09-22）

## 本次做了什么

- 新增 `Tools/BlenderAutomation/review_static_asset.py`：对已保存的静态 `.blend` 建立独立、可恢复的阶段快照，再从该快照输出右前、右侧、左后、俯视四张 Workbench 灰模图及包含 SHA-256、外包尺寸的 `review.json`。它不保存或改写源文件。
- 在 `Tools/BlenderAutomation/README.md` 写入“编辑前运行、改后复查、最后按原流程导出 FBX 并在 Unity 验收”的具体命令与边界，并从 `RUNBOOK.md` 指向该入口。做法借鉴 `jithinolickal/blender` 的多角度检查及阶段保存思路，代码按本项目离线 Blender 批处理流程实现，不依赖 Blender MCP。
- 使用 Blender 5.2.1 LTS 对当前工作树的 `Blender/Environment/PortBridgeModule.blend` 实跑，输出 `STATIC_ASSET_REVIEW_PASS`。四张 PNG 均已逐张查看，桥面、端部及支柱完整可见；`review.json` 报告尺寸约 4.4 × 1.0 × 4.0 米。原文件与快照的 SHA-256 均为 `33c55faf0d68d73e8aca935874c6c67b63183acf4dfebdd4f4f8bb8e4d38ecb2`。
- README 中的已跟踪示例 `Blender/Weapons/SingleGun.blend` 也实跑通过，四图写入 `Generated/Validation/blender-static-review/20260923T051502178868Z-single-gun/`；查看了右前和俯视图，枪身及部件完整入镜。
- 证据在 `Generated/Validation/blender-static-review/20260923T051126463748Z-port-bridge-before-edit/`。本轮仅改流程脚本和文档，未修改桥梁、地形或 Unity 资产；这些已有工作树内容不纳入本次提交。因没有改运行时资源或玩法，未运行 Unity 测试或 Player 构建。

## 下一步是什么

- 下次迭代静态环境模块时，先运行此命令保留阶段快照，改后再运行一次比较四个视角；确认造型后继续现有 FBX 导出和 Unity 可见验收。
