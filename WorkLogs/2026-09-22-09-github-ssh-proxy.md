# GitHub SSH 通过本地代理（2026-09-22）

## 本次做了什么

- 确认 Clash Verge/Mihomo 在 `127.0.0.1:7897` 监听；HTTP CONNECT 到 `github.com:22`、`ssh.github.com:443` 均返回 200，并收到 SSH 服务端标识。
- 新增 `Tools/Git/ssh_http_connect.py`，作为 OpenSSH `ProxyCommand` 在本地 HTTP CONNECT 代理和 SSH 标准输入/输出之间转发字节。
- 新增 `Tools/Git/github_known_hosts`，使用 GitHub 官方发布的 Ed25519 主机公钥；`ssh-keygen -lf` 验证指纹为 `SHA256:+DiY3wvvV6TuJJhbpZisF/zLDA0zPMSvHdkr4UvCOqU`，与官方文档一致。
- 在当前仓库本地 `.git/config` 设置 `core.sshCommand`，通过 `127.0.0.1:7897` 连接，并启用严格主机密钥校验。没有更改全局 SSH 配置或 `origin` 地址。
- 实际 `git ls-remote origin HEAD` 已到达 GitHub SSH 认证阶段，返回 `Permission denied (publickey)`。当前 Codex 隔离用户目录没有私钥或 agent；远端仓库读取和推送尚未成功，未推送。
- 没有暂存或修改现有无关的地形/设计工作树文件。

## 下一步是什么

- 在有 GitHub SSH 密钥或 agent 的普通终端，进入本仓库运行 `git ls-remote origin HEAD`。如代理端口改变，需要同步更新本仓库的 `core.sshCommand`；通过认证后，按用户授权再推送。
