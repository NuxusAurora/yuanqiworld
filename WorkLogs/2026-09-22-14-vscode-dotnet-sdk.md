# VS Code 的 Unity.slnx SDK 提示修复（2026-09-22）

## 本次做了什么

- 根据 VS Code 提示核对 `Unity/Unity.slnx` 和本机 .NET 环境：解决方案文件存在，原本 `dotnet --info` 报告没有安装任何 SDK，只有 8/9/10 Runtime。
- 经用户批准管理员权限，下载并安装微软官方 .NET SDK `10.0.401`。安装包大小为 215,437,248 字节，SHA-256 为 `c4c36d27dd98edbeca236628611b617a6cb0e9623563e3ffd97f3b83952405d9`，与微软 WinGet 包清单一致；安装器退出码为 0。
- 验证：`dotnet --list-sdks` 显示 `10.0.401 [C:\Program Files\dotnet\sdk]`；在 `Unity/` 执行 `dotnet sln Unity.slnx list` 成功列出 5 个项目。没有改动 Unity 项目文件，未测试 VS Code 已打开窗口的界面状态。

## 下一步是什么

- 在 VS Code 执行“开发人员: 重新加载窗口”或重启，再确认 C# 开发工具包不再提示 SDK 版本不足；若仍提示，检查 VS Code 扩展实际使用的 `dotnet` 路径。
