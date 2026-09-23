# Unity 批处理验证默认领号排队（2026-09-23）

## 本次做了什么

- 在 `AGENTS.md` 要求 `Unity/` 的 Editor 批处理测试、配置和构建默认先使用个人 skill `unity-test-queue` 领号；即使当前无锁也先入队。
- 把 `RUNBOOK.md` 的 `test`、`all` 示例改为排队命令，并说明 `configure`、`build`、查号以及异常运行者恢复方法。保留既有 Python、FFmpeg 和许可环境说明。
- 用指南所列捆绑 Python 和 PowerShell 命令实际领取 `#1`、`#2`，分别运行无 Unity 的 `print(123)` 与 `validate.py --help`，均退出 0 并释放号码；队列状态为空。`rtk git diff --check` 通过。本轮未运行真实 Unity 测试或构建，因为只改变运行文档。
- 已有其他任务的 Animator Controller、Build Settings、地形和港口桥等工作树改动不属于本次提交。

## 下一步是什么

- 下一次运行 `validate.py test`、`configure`、`build` 或 `all` 时，使用 `RUNBOOK.md` 中的排队入口，并以实际测试结果判断通过与否。已在运行的直接 Unity 命令不会自动取得号码，需等其工程锁清除。
