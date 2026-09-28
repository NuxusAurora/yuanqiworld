# 拔枪交接与落地视角修复（2026-09-27）

## 本次做了什么

- 按磁盘 AGENTS/HANDOFF/最新记录排查。持续右键只进入一次 GunDraw，但拉栓结束时 supportWeight 仍为零，导致枪下降再抬起；现在保留完整瞄准权重。
- 落地时原注视点高度立即变化、相机独立缓动，产生俯仰尖峰。现在将地面高度平滑变化同时应用到相机与注视点，保持空中高度、更高地面跟随及 snap 同步。
- 增加持续右键单次拔枪和最终骨骼高度检查、逐帧落地俯仰、高平台落地；实际 Player 增加海滩跳跃和拉栓交接监测。

## 实际验证

- 队列 #192：世界落地回归失败，俯仰偏差 1.39001846°；主房间通过。
- #193/#194：最初武器断言读到了协程中的临时姿态，不能代表画面；修正为 LateUpdate 后采样。#195 在未修复的武器逻辑上仍失败，可见握持高度降至 0.939776301 米。
- #196：`Generated/Validation/draw-landing-final.xml`，AdventureWeaponHandlingTests + GunSelectionTests + JumpLocomotionTests **20/20**；未重跑全套测试。
- #197：`Generated/Validation/20260928T053348422695Z/`，Windows 构建成功；`Builds/SingleGunSlice.exe` 源摘要与回执匹配：`7dd46adc153b10f1d6c7b99ba147ac360ba3ce437a7e1efc69e9e8488575bcea`。
- `Generated/Acceptance/draw-landing-fix/`：实际 Player 退出 0，完整冒险战斗验收 PASS。LANDING_STABILITY_PASS pitch=0.0001°、rise=0.795 米；GUN_HANDOFF_PASS lowestGrip=1.384 米。已查看拉栓、首次就绪和落地图像；不替代真人手感评价。
- 解耦复核通过（修改范围）：Battle 负责姿态权重，World 负责高度跟随，Diagnostics 仅显式验收启用；无新引用、公共共享状态或存档变更。既有时钟、取消与收枪测试通过。
- HANDOFF/RUNBOOK 已更新。只提交本任务五个源码/测试文件与三份文档；预存 controller 改动和同期 `quaternius_retarget.py` 工作保留，构建/日志/图片不提交、不推送。

## 下一步是什么

- 打开 `Builds/SingleGunSlice.exe` 继续原存档，真人复核持续右键与不同地形跳跃。构建前正常关闭旧 Player，使用正常退出保存流程；验收使用内存会话。
