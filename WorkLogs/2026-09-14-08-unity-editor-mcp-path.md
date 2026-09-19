# Unity Editor 与 MCP 路径复核（2026-09-14）

## 本次做了什么

- 用户将 Unity Editor 切换到 `D:\Code\codex\codex-work\yuanqiworld\YuanQi_3D\Unity`。
- 通过原生 `mcp__node_repl__js` 初始化的 `@oai/sky` 枚举 Unity 窗口，并成功读取编辑器窗口状态。
- 只读核对 Unity Editor 进程的 `-projectpath` 和 Unity MCP 进程的 `--project-path`，两者均指向 `YuanQi_3D\Unity`。
- 本次未主动修改 Unity 代码、资产或旧《元气》项目；工作区原有未提交内容保持原状。

## 验证结果

- `sky.list_windows()` 返回 Unity Editor 窗口，标题为 `Unity - Untitled - Windows, Mac, Linux - Unity 6.6 (6000.6.0f1) <DX12>`。
- `Get-CimInstance Win32_Process` 显示 Editor 进程使用 `-projectpath D:\Code\codex\codex-work\yuanqiworld\YuanQi_3D\Unity`。
- 同一检查显示 Unity MCP 进程使用 `unity.exe mcp --project-path D:\Code\codex\codex-work\yuanqiworld\YuanQi_3D\Unity`。
- 当前 Codex 会话工具清单未暴露 Unity 专用 MCP 方法，因此已确认服务进程和目标路径，工具调用级握手仍待后续会话刷新后复核。

## 下一步是什么

- 由用户确认正式角色身份与美术方向；确认后制作元初岛与战斗场环境第一批正式资产，并试听三段原创 WAV 以锁定正式音色。
