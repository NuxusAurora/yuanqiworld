# 切换代理后的 GitHub SSH 复测（2026-09-22）

## 本次做了什么

- 用户切换为代理后，重新运行非交互 `git ls-remote origin HEAD`：仍失败，错误为 `ssh: connect to host github.com port 22: Permission denied`。
- `Test-NetConnection` 对 `github.com:22`（解析为 `20.205.243.166`）和 `ssh.github.com:443`（解析为 `20.205.243.160`）均显示 `TcpTestSucceeded: False`。
- `route print -4` 不再显示 `Meta Tunnel`，默认路由经 WLAN；之前的 Fake-IP/TUN 路径已消失。WinHTTP 显示 direct，当前用户系统代理 `ProxyEnable` 为 0。当前 SSH 仍直连 GitHub，并没有通过 Windows 系统代理。
- 未修改 `origin`，未推送；此前未跟踪的地形文件保留原状。

## 下一步是什么

- 确认代理软件提供给命令行使用的本地 HTTP/SOCKS 端口，再通过该代理单独验证 GitHub SSH 连接；或在普通 Windows 终端对照运行 `ssh -T git@github.com`，区分当前执行环境与主机网络策略。
