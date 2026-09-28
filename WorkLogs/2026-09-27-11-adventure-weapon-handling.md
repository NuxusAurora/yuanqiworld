# 冒险拔收武器与选枪动画（2026-09-27）

## 本次做了什么

- 冒险 F 播放双刀伸手接触刀鞘、抽出、放下与反向收刀；BladeHandlingPose 使用既有 TwoBonePose 和实际刀鞘位置，挂点在动作接触阶段交接。
- 右键先播放已有 GunDraw，完成后 Aiming 开启死神之眼，随后复用 PlayGunCock 和既有选枪音效；拉栓完成前禁止开火、扣资源。松键即时退出慢动作并收枪，从刀切枪先收刀。
- AdventureWeapons 串行处理最新输入意图，快速切换最终与按键一致。准备期间临时采用未缩放动画时钟，完成/取消恢复；射击与挥刀结束保留手中武器。进入回合或死亡 Suspend 停止冒险武器管理，避免冒险层把回合枪械收回。
- 表现层增加可选 KeepWeaponsEquipped，默认 false 保持原对战行为。新增四项 PlayMode 回归；扩充实际 Player 验收的 9 个 handling 近景采样和时序断言。无新模型、FBX 或声音文件。
- 开始时工作树干净，期间其他任务修改跳跃、存档及共用文档。保留其工作；Flow 和 RUNBOOK 等混合文件仅暂存本任务改动，未推送。更新 RUNBOOK/HANDOFF 与战斗设计中的右键时序。

## 实际验证

- #176 定向测试 3/4：刀位移检查在接触刀鞘处采样，仅约 1.6 cm；该阶段手腕原本接近腰间。改为抽刀最高点检查，并把要求从 5 cm 提高到 15 cm。其他三项通过。
- #178 AdventureWeaponHandlingTests + GunSelectionTests **16/16 通过**；XML：`Generated/Validation/adventure-handling/handling-and-selection.xml`。覆盖真实枪栓后拉/复位、准备不能射击或消耗库存、开火后保持持枪、收刀/收枪、快速取消、刀枪顺序、暂停后回合接管和动画时钟恢复。
- 并行 #177 全量结果 EditMode 179/179、PlayMode 122/123；唯一失败为上述旧采样断言。未将该次全量结果报告为全绿；最终受影响链路由 #178 与 Player 回归验证。
- #180、#184 Unity 构建退出 0，但源文件在构建期间被并行工作修改，摘要校验拒绝成功回执。#186 构建成功；随后直接从共享 Builds 运行的复验在另一构建 #188 覆盖资源期间出现 TextAsset 序列化读取失败。
- 最终 #189 在同一个队列占用内构建、复制完整 Player 副本、执行验收，全部退出 0。构建日志/摘要：`Generated/Validation/20260928T050417303503Z/`；源码摘要 `f65b7c7bb3f755af958970299d6e5c3fabd03197c30ae5d9416c1a41368ae9b3`。本次武器源码摘要在构建和验收后保持一致。
- 最终 Player：`Generated/Acceptance/adventure-handling-isolated/`，result.txt 为 PASS、日志含 ADVENTURE_COMBAT_PLAYER_PASS、24 张截图。验证 F/左键/R/右键/E/V/B、刀枪准备与松开、资源隔离、原位回合、返回保留、死亡重生和胜利退出。已查看刀枪关键阶段近景。验收含显式角色摆位和检查用侧视相机；不代表完整步行路线、真人手感或主观音色通过。
- 早期 `adventure-handling-01` 右键/R 未生效，前台激活后的同构建 `adventure-handling-02` 完整 PASS；最终独立副本也使用 computer-use 激活窗口，未更改游戏的焦点门控。
- 解耦检查：17 个程序集依赖无环；Adventure 只调用 Battle 表现契约，Flow 注入声音并管理全局慢动作；UI/World/Battle 不反向依赖 Adventure。检查取消、暂停、销毁、回合接管与临时时钟恢复路径，通过本次范围复查。

## 下一步是什么

- 运行 `Builds/SingleGunSlice.exe`，在冒险中实际体验连续 F、右键松放及持刀切枪节奏。需复现本次完整构建时，可使用 `Generated/Acceptance/adventure-handling-isolated/Player/SingleGunSlice.exe`。
- 手指握持精度沿用既有模型；如需更细美术打磨，结合 handling 近景调整握刀手形。本次不把技术通过等同于真人观感或音色验收。
- 其他任务的存档源码、场景、文档和 Unity 序列化改动仍由对应任务处理，不能一并清理或纳入本次提交。
