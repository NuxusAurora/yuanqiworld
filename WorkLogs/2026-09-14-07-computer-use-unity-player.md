# Computer Use 原生 Unity Player 通道（2026-09-14）

## 本次做了什么

- 排查 Computer Use 只返回浏览器表面的原因。确认统一 `mcp__cua_repl` 被配置为 `CUA_REPL_ENABLED_SURFACES=browser`，而原生 Windows 通道实际由延迟隐藏的 `mcp__node_repl__js` 与 `@oai/sky` 提供。
- 确认 Computer Use 原生 helper 的命名管道存在，`computer-use@openai-bundled`、`unified-computer-use@openai-bundled`、`node_repl` 和 `cua_repl` 均处于 enabled；问题不是 UnityMCP 未安装，也不是原生 helper 缺失。
- 通过 `@oai/sky` 枚举原生应用，启动 `Builds/SingleGunSlice.exe`，唯一定位到标题为 `Unity` 的 Player 窗口，并用 `sky.get_window_state()` 成功捕获包含“元气 · 3D 原型”入口的原生窗口画面。
- 修正 Codex 全局 `mcp_servers.unity` 的 `--project-path`，从旧《元气》工程改为 `D:\Code\codex\codex-work\yuanqiworld\YuanQi_3D\Unity`。Unity MCP 与 Windows 窗口捕获相互独立。
- 没有修改 Unity 运行时代码、场景或资产；没有修改旧《元气》项目。

## 下一步是什么

- 后续原生 Unity Editor/Player 操作直接走 `mcp__node_repl__js` 初始化的 `@oai/sky`；统一 `mcp__cua_repl` 继续只用于当前已暴露的浏览器表面。
- 如需使用 Unity MCP 控制编辑器，先启动当前 `YuanQi_3D/Unity` 工程，再验证 MCP 连接和工具清单。
