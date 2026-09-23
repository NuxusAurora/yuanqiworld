# 《元气》3D

Unity 项目唯一入口是 **`Unity/`**，版本见 `Unity/ProjectSettings/ProjectVersion.txt`。在 Unity Hub 中选择该目录；不要把此仓库根目录作为 Unity 项目打开。

当前是可玩的第三人称探索与单枪战斗纵向切片。战斗保持元气/单枪、双方锁定后统一结算及胜利返回规则。主角“零”的后续资产制作基线为 `Blender/Characters/ZeroReferenceSculpt_v04.blend`，当前 Unity 仍使用已接入的原型角色。

- 当前事实：[Design/CURRENT_STATE.md](Design/CURRENT_STATE.md)
- 当前交接：[HANDOFF.md](HANDOFF.md)；历史记录：[WorkLogs/](WorkLogs/)
- 新 Agent 运行指南：[RUNBOOK.md](RUNBOOK.md)
- 验证和构建：[Tools/Validation/README.md](Tools/Validation/README.md)
- 工程审查：[Design/PROJECT_REVIEW_2026-09-19.md](Design/PROJECT_REVIEW_2026-09-19.md)
- 旧工程只读边界：[Reference/OLD_PROJECT.md](Reference/OLD_PROJECT.md)

从本目录运行：

```powershell
rtk proxy python Tools/Validation/validate.py all
```

验证工具自动定位 `Unity/`，也可以从任意目录使用脚本绝对路径运行。开发、建模、检查和运行验收由 AI 完成，并保留证据；用户已确认的玩法和造型决定是制作约束。

根目录曾误生成的 Unity 配置已保存在 `Generated/LocalArchives/root-unity-project-20260919/`，重构前源码和资产快照位于 `Generated/Temp/refactor-2026-09-19/before.zip`。这些是本地恢复资料，不是第二个活动工程。
