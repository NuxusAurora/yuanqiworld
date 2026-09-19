# Unity MCP 工具恢复验证（2026-09-15）

## 本次做了什么

- 在用户重启目标 Unity Editor 后，检查 `unity pipeline list --format json`，确认目标工程的 Pipeline HTTP 服务可达（端口 7800）。
- 检查 `unity status --format json`，确认目标 Unity Editor 状态为 `ready`。
- 确认 `packages-lock.json` 和 `Library/PackageCache/` 已包含 `com.unity.pipeline`。
- 通过官方 `unity mcp` 发起 MCP 初始化与 `tools/list`，返回非空工具集，证明 Unity 编辑器命令已成功导出。

## 验证结果

- Unity 官方 MCP 的 Editor 侧服务已可用，工具导出恢复。
- 当前正在运行的 Codex 聊天仍保留启动时的工具描述快照，未出现 `mcp__unity_*` 方法；需新建/重新打开 Codex 会话以加载它们。

## 下一步是什么

- 重新打开 Codex 任务后，先确认 Unity MCP 工具出现在工具清单，再进行只读查询测试。
