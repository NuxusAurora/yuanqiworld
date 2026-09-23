# GitHub SSH 连接诊断（2026-09-22）

## 本次做了什么

- 复查先前 `git ls-remote origin HEAD` 的失败：错误是 `ssh: connect to host github.com port 22: Permission denied`，发生在 TCP 连接阶段，不是 GitHub 返回的 `Permission denied (publickey)`。
- `Resolve-DnsName` 在当前终端得到 `github.com → 198.18.0.182`、`ssh.github.com → 198.18.0.199`；两者位于 IANA 指定、Mihomo Fake-IP 常用的 `198.18.0.0/15` 保留网段。
- `Test-NetConnection` 检查 `github.com:22`、`github.com:443`、`ssh.github.com:443`，三项均为 `TcpTestSucceeded: False`。
- 运行中的进程包含 `clash-verge`、`clash-verge-service`、`verge-mihomo`；`route print -4` 显示 `Meta Tunnel` 默认路由 metric 0，WLAN 默认路由 metric 50。TUN 确实处于当前流量路径上。它与故障高度相关，但具体是代理规则、上游网络还是 Codex 执行环境限制仍未确定。
- 没有修改 Git 远端地址或推送。已有未跟踪的 `Design/TerrainLayout/`、`Tools/TerrainLayout/` 仍不属于本次工作。

## 下一步是什么

- 在普通 Windows 终端先运行 `ssh -T git@github.com` 与 `Test-NetConnection github.com -Port 22`；然后临时关闭 Clash Verge 的 TUN 模式，重新执行相同检查。若关闭后成功，检查 TUN 的 GitHub 流量规则；若仍失败，再检查上游网络或 Codex 执行环境。
