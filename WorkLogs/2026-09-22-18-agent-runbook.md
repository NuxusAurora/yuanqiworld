# 新 Agent 运行指南入口（2026-09-22）

## 本次做了什么

- 在 `AGENTS.md` 加入必读 `RUNBOOK.md` 的入口，新增一页运行指南，列出唯一 Unity 工程、编辑器版本、当前可用 Python、验证与构建命令、Player 位置、证据目录和常见启动限制。
- 更新 `Design/YHRS_IMPROVEMENT_PLAN.md`：简化 YHRS 的同时必须保留新 Agent 的实际运行指导；此轮先完成指南入口，其余规则简化尚未实施。
- 静态核对指南引用的文件、Unity Editor 与 Python 路径均存在。以 Codex 捆绑 Python 运行 `Tools/Validation/validate.py --help` 成功，确认命令入口和 `test/configure/build/all` 参数；没有运行完整 Unity 测试或构建，本轮不声称游戏验收通过。

## 下一步是什么

- 后续实施 YHRS 简化计划时，先核对必须保留的约束及调用方；保持 `RUNBOOK.md` 中的命令与实际脚本一致，并用下一项真实任务检查新 Agent 能否按指南运行。
