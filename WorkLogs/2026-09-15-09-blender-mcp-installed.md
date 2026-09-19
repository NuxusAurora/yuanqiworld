# 2026-09-15 Blender MCP 安装与注册

## 本次做了什么

- 按用户要求下载并安装 `ahujasid/blender-mcp`，插件已写入 Blender 5.2 用户插件目录。
- 将插件写入 Blender 用户偏好为启用状态。
- 为 Codex 注册全局 `blender` MCP stdio 服务，使用本机 `uvx`，并启用 `BLENDER_MCP_SAFE_MODE=1`。

## 验证结果

- 安装器确认插件路径：`C:\Users\jacky\AppData\Roaming\Blender Foundation\Blender\5.2\scripts\addons\blender_mcp.py`。
- Blender 后台模式输出 `BLENDER_MCP_ADDON_ENABLED` 并保存偏好；它同时提示 background 模式没有 GUI 事件循环，无法启动可执行命令的 MCP 服务，此为预期。
- `codex mcp list` 显示 `blender` 为 enabled。

## 下一步是什么

- 用户保存并关闭现有未保存 Blender 窗口后重新打开 Blender，在插件面板启动 MCP 服务。
- 重启 Codex 或新开任务以加载新 MCP 工具，先做只读握手验证再使用。
