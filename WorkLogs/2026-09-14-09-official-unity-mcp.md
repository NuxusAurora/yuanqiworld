# 官方 Unity MCP 下载与配置核验（2026-09-14）

## 本次做了什么

- 核实 Unity 官方 MCP 的当前发布方式：由 Unity CLI 内置 `unity mcp` 提供，不是需要另行下载的第三方 Unity 包。
- 检查本机官方 CLI：`C:\Users\jacky\AppData\Local\Unity\bin\unity.exe` 存在，`unity --version` 为 `1.0.0-beta.8`。
- 检查当前工程目标：官方 MCP 使用 `--project-path D:\Code\codex\codex-work\yuanqiworld\YuanQi_3D\Unity`。
- 检查 Codex CLI 注册状态：`unity mcp configure --list --format json` 返回 Codex 为 `configured`；全局配置中的 `mcp_servers.unity` 指向同一工程。
- 检查 Unity 工程包清单：未添加 `com.unity.ai.assistant`，本次不重复引入编辑器 AI Assistant 包，也未修改代码、资产或工程清单。

## 验证结果

- 官方 Unity CLI 可执行并支持 `mcp` 子命令。
- Unity MCP 已配置并绑定当前 Unity 工程。
- 当前已运行的桌面 Codex 会话尚未把 Unity 方法动态加载进工具清单；需要刷新或重启会话后再次检查。

## 下一步是什么

- 刷新或重启 Codex 会话，重新检查 Unity MCP 工具是否出现。
- 若仍未出现，再用官方 CLI 入口做 MCP 握手核验；继续保持旧项目只读，不安装第三方 Unity MCP。
