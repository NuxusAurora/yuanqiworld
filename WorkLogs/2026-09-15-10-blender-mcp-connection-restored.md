# Blender MCP 连接恢复（2026-09-15）

## 本次做了什么

- 核对 Codex 注册、Blender 插件启用状态、运行进程和本机 9876 端口，确认插件已启用，但 Blender GUI 当时未运行，插件 Socket 服务也未启动。
- 启动 Blender 5.2.1 LTS，在 3D View 的 `MCP for Blender` 面板点击 `Connect to MCP server`，面板状态变为 `Connected on port 9876`。
- 验证 `127.0.0.1:9876` 正在监听且 TCP 连接成功。
- 通过 Blender MCP 读取插件状态与默认场景：插件 1.6、协议 5 匹配、无警告，场景查询返回 Cube、Light、Camera。

## 下一步是什么

- 正式使用 MCP 前打开目标 `.blend` 并保持 Blender GUI 与 MCP 面板连接；先执行只读场景查询，再进行建模修改。
