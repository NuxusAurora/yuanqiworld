# Unity 验证重试（2026-09-22）

## 本次做了什么

- 按用户要求重试 `Tools/Validation/validate.py test`。第一次被上次许可失败残留的 `Unity/Temp/UnityLockfile` 阻止；确认没有运行中的 Unity Editor 后清除临时锁。
- 第二次 Unity EditMode 启动后退出码仍为 198。日志 `Generated/Validation/20260923T062630372975Z/EditMode.log` 明确记录 `No valid Unity Editor license found`，许可服务返回 0 项可用 entitlement；测试用例未运行。失败后清除了新留下的临时锁文件。
- 本次未修改游戏代码，也未构建新 Player。大厅相机改动保持在提交 `f1670f5`，旧 EXE 不含该改动。

## 下一步是什么

- 在 Unity Hub 恢复该编辑器的有效许可，再从项目根目录运行 `Tools/Validation/validate.py test` 与 `build`（具体 Python 路径见 `RUNBOOK.md`），随后打开新 Player 实测大厅鼠标视角、滚轮缩放和人机门流程。
