# 参考现成案例重做行走步态（2026-09-20）

## 本次做了什么

- 读取磁盘 AGENTS、HANDOFF 和最新记录，加载根、Animation、Models、Characters、Development 规则；无适用 Tag、无冲突。仅主 Agent 工作，旧项目只读，原有移动速度和战斗玩法保持。
- 网上查阅 SideFX Character Walk Cycle Workshop、Animator Island Walks Simplified、Daniel Holden Code vs Data Driven Displacement。来源与采用范围记录于 `Design/WALK_CYCLE_REFERENCES.md`。采用步态设计和接触/位移匹配原则，自编适配现有骨架的动作，没有导入第三方动画或动作捕捉数据。
- `zero_articulation.py` 将 Walk/ArmedWalk 改为脚跟落地、平脚承重、蹬地、摆腿四阶段。60% 支撑期和 1.2 米/循环轨迹使用离线解析两节腿 IK 烘焙；加入骨盆升降与侧移、髋肩反向、错相肘腕/披风摆动。持枪右臂保持较小摆幅及握指。
- 第一轮渲染发现过步骨盆过低、支撑膝过弯，调整为落脚后下沉、过步抬升。最终渲染完整 24 帧，检查六帧联系图。源雕塑 v04/v05/v06 的 Git 对象摘要与 HEAD 一致。
- Unity Walk 从固定 1.8 倍速改为与实际速度匹配：`3 * clip.length / 1.2 * MoveSpeed`，沿用实际水平速度/3 的现有参数。停止转换和战斗动作时序保持，重新生成游戏 Blend/FBX、控制器。
- `test_zero_walk.py` 可快速测量骨架接地漂移、净空、重心和循环；完整资产测试调用它。旧测试的“第 7 帧两腿本地角必须异号”不适用于屈膝过步，替换为接触时双脚分离且对侧手领先的空间行为检查。

## 实际验证

- 修改前骨架测试失败：`Walk/L: planted ankle bobs 0.0163m`。修改前 Unity 步频测试失败：25% 输入期望脚部 0.75 m/s、实际固定播放推算为 2.2539 m/s；证据 `Generated/Validation/walk-20260920/cadence-red.xml`。
- Blender 最终 `asset-final.log` 退出 0，含 `ZERO_V04_GAME_CHARACTER_TEST_PASS`；包含重开 Blend、两种行走测试及 FBX 往返。第一轮资产测试因旧的本地角符号断言失败，未将其计为通过。
- 最终 `rtk proxy python -X utf8 Tools/Validation/validate.py all`：EditMode 133/133、PlayMode 40/40、主 Player 构建成功。目录 `Generated/Validation/20260920T113046281913Z/`。同目录 `preview.log` 为战斗预览构建，主程序与预览回执均核对当前源摘要一致。
- 最终 Blender 周期渲染：`Generated/Validation/walk-20260920/frames/`，联系图 `walk-contact-sheet.jpg`，循环预览 `walk-cycle.gif`。GIF 采用作者编排速度，未装配 Unity 手枪，不冒充游戏录像。
- 可见 Player `Generated/Acceptance/walk-20260920-01/` 退出 0，`result.txt` 为 PASS，日志含 `YHRS_ACCEPTANCE_PASS`。查看世界移动和两帧持枪 Walk；流程检查包含停止回 Idle、事件进战斗、胜利返回。近景采样截到小腿，脚底细节以 Blender 全身渲染及 Unity 导入轨迹测试为证；虚拟输入验收不冒充真人长按键盘评审。
- `rtk git diff --check` 通过。提交前检查暂存列表和 `rtk git diff --cached --check`，本任务资产、源码和文档在当前分支本地提交；Builds/Generated 保持本地，不入库。

## 下一步是什么

- 重启 `Builds/SingleGunSlice.exe` 体验更新后的行走；战斗预览也已更新。
- 当前 3 m/s 满速对应快步节奏。后续如需慢走/跑步区分，可分别制作 gait，再由速度混合，需结合用户手感反馈确定。
- 本轮没有运行时坡面/台阶脚 IK、急转向锁脚或布料模拟；不要把平地直行支撑测试解释为所有地形都无脚滑。手指与枪握把贴合及源模型外观精修仍沿用上一轮待办。
