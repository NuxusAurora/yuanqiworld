# Pipeline 安装后连通性复核（2026-09-15）

## 本次做了什么

- 用户完成 `com.unity.pipeline` 安装后，核对工程清单已包含 `0.7.0-exp.1`。
- `unity pipeline list --format json` 识别目标 Unity Editor 运行中且有 Pipeline 包。
- 再次检查 Editor 状态和官方 MCP：Editor 为 `hasPipeline: true` 但 `reachable: false`；MCP `tools/list` 仍返回空数组。
- 检查包解析产物，`packages-lock.json` 和 `Library/PackageCache/` 尚未出现 `com.unity.pipeline`，表明清单写入后 Editor 端尚未完成解析/重载。

## 验证结果

- Pipeline 已写入工程清单，但尚未成为可连接的 Editor 服务。
- 当前不能通过 Unity MCP 调用工具；这不是 Codex 配置问题。

## 下一步是什么

- 关闭并重新打开 `YuanQi_3D/Unity` 的 Unity Editor，等待 Package Manager 完成包解析与域重载。
- 再运行 `unity pipeline list --format json`，确认 `pipelineServer.isReachable: true` 后重新验证 MCP 工具列表。
