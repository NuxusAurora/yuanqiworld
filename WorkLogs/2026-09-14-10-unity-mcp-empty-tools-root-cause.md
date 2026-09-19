# Unity MCP 无工具根因排查（2026-09-14）

## 本次做了什么

- 检查 Codex 侧注册：`codex mcp get unity` 显示服务已启用，stdio 命令为官方 Unity CLI，且工程路径正确。
- 直接启动 `unity mcp --project-path D:\Code\codex\codex-work\yuanqiworld\YuanQi_3D\Unity` 并发送 MCP 协议消息：`initialize` 成功返回 `unity-mcp 1.0.0-beta.8`，`tools/list` 返回空数组。
- 检查运行中的 Editor：`unity editors running --format json` 发现目标工程 PID `10680`，但 `hasPipeline: false`、`reachable: false`。
- 检查 `Unity/Packages/manifest.json`，未安装官方 `com.unity.pipeline` 包。

## 验证结果

- 配置、CLI 可执行性和 MCP 协议握手均正常。
- 没有任何 MCP 工具的原因已定位为目标 Unity 工程缺少 Editor 端 `com.unity.pipeline`，导致官方 MCP 服务没有可导出的 Editor 命令。
- 本次仅诊断；未写入 `manifest.json`、未安装依赖，也未改动运行时代码或资产。

## 下一步是什么

- 获得用户授权后执行：`unity pipeline install --project-path D:\Code\codex\codex-work\yuanqiworld\YuanQi_3D\Unity`。
- Unity 包解析完成后，确认 Editor 状态变为 `hasPipeline: true`、`reachable: true`，再验证 MCP `tools/list` 返回工具。
