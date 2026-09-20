# 行走动作参考与实现（2026-09-20）

用户要求查找网上现成案例，改善走路僵硬。本轮参考教学和技术方案，自行编写适配当前 55 骨角色的动作；没有导入第三方动作文件，也没有把程序生成动作称为动作捕捉。

## 参考案例

- [SideFX — Character Walk Cycle Workshop](https://www.sidefx.com/tutorials/character-walk-cycle-workshop/)：完整步态教学，包含 contact/down/passing/up、曲线精修、胸部/手臂/头部的延迟跟随、膝盖跳动和循环处理。本轮采用分阶段步态及髋肩反向、摆臂延迟。
- [Animator Island — Animation Secret: Walks Simplified](https://www.animatorisland.com/secret-of-animation-walks-simplified/)：把步行解释为重心下落、前脚承重、支撑抬升的连续过程。本轮将骨盆下沉安排在落脚后，并在过步时升高，避免全程弯膝蹲行。
- [Daniel Holden — Code vs Data Driven Displacement](https://www.theorangeduck.com/page/code-vs-data-driven-displacement)：讨论位移与动画速度不匹配产生的脚滑，以及接触约束的适用边界。本轮使用匀速支撑轨迹，并让 Unity Walk 倍速随实际水平速度变化。这里没有实现该文的惯性化或运行时锁脚系统。

## 当前方案

`zero_articulation.py` 中 Walk/ArmedWalk 共用腿部轨迹：每循环对应 1.2 米位移，单脚支撑占 60%，两脚相差半周期；脚跟落地、平脚承重、脚尖蹬地与摆腿净空分开处理。两节腿的解析 IK 在 Blender 生成时烘焙成普通骨骼关键帧，不增加 Unity 运行时约束或第三方依赖。硬靴整体滚动，未增加软鞋脚趾弯曲。

骨盆位移转换到骨骼本地坐标，髋肩反向旋转，肘腕和披风有错相摆动。空手摆臂较大；持枪手臂保留较小幅度及原有握指。动作以 96 Hz 编写，FBX 以场景 24 fps 烘焙。稳定的 Blend/FBX 路径、GUID、源雕塑及战斗动作保持。

Unity 的 Walk 基础速率为 `3 * clip.length / 1.2`，并乘现有 `MoveSpeed`（实际水平速度 / 3）。因此普通直行及部分摇杆输入的支撑脚速度与角色位移匹配。游戏原有最高 3 m/s 不变，满速是快步节奏；不会用减慢移动速度掩盖动作问题。停止仍使用既有 Idle 过渡。

## 验证边界

- Blender 骨架测试检查脚底支撑漂移、摆腿净空、骨盆起伏与循环首尾，资产测试检查重开 Blend 和 FBX 往返。
- Unity 测试检查导入后的实际脚部轨迹以及满速/部分输入时的步频，另跑现有战斗、持枪、世界流程回归。
- 完整周期渲染和可见 Player 用于检查实际蒙皮与游戏装配。技术测试不代替审美评审。
- 本轮没有运行时地形脚 IK；快速转向、坡面和台阶仍可能脚滑。披风仍为骨骼近似，未实现布料模拟。
