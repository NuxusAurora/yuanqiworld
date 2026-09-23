# 大厅鼠标视角与滚轮缩放（2026-09-22）

## 本次做了什么

- 大厅复用世界场景的鼠标视角、滚轮缩放和相机方向移动计算。进入大厅锁定鼠标，Esc 释放、点击画面恢复；切换人机对战时释放。镜头随角色环绕，射线检测限制镜头穿过房间墙体、地板和天花板。
- 更新大厅操作提示，并增加 PlayMode 用例检查旋转、滚轮缩放及拉远后的侧墙保护。
- `dotnet build Unity/YuanQi3D.Slice.PlayModeTests.csproj --no-restore -v:q` 编译成功（0 error）；`rtk git diff --check` 通过。Unity `validate.py test` 启动时退出 198，`Generated/Validation/20260923T061917363788Z/EditMode.log` 显示 `No valid Unity Editor license found`，测试未运行。未构建新 Player，也未完成可见操作验收；现有 EXE 不含本次改动。

## 下一步是什么

- 恢复 Unity 编辑器许可后运行 `rtk proxy python Tools/Validation/validate.py all`（按 `RUNBOOK.md` 的实际 Python 路径执行），再用新构建的 Player 实测大厅镜头、滚轮、Esc/点击恢复及人机门流程；若发现实际手感或镜头遮挡问题，再针对性调整。
