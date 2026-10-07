# 零 v07 颈部比例（2026-10-06）

## 本次做了什么

- 用户指出脖子太长。先查看当前脸部/常态预览并测量：Neck 静止骨长 85 mm；下巴到高领之间的颈部偏长。新增 `Tools/BlenderAutomation/zero_modular_proportions.py`，缩短 25 mm，隐藏颈部基段使用平滑渐变，脸和发型以上区域整体下移，Head 关节同步；Neck 长度为 60 mm。游戏导出 FaceForward 按 Head 的实际位置计算，从 1.565 m 改为 1.540 m。
- 保留分件四视图、混元源 GLB 和原生成回执；本次在现有拼接模型上精修，无需重新调用混元。更新制作/游戏 Blend、静态 FBX/GLB、五件绑定 GLB 和正式 `Unity/Assets/Art/Characters/ZeroV04Game.fbx`；保持 Prefab/控制器/GUID 入口及 52 骨、14 动作。原常态臂距、手臂/手掌/袖缝/靴口精修保留。
- 原 35° 低头近景会将下巴压入高领。`Common/HeadLookPose.cs` 将低头上限适配为 25°，抬头仍 25°、偏航仍 65°；没有改变相机轨道、射击、运动或存档。`SliceAcceptanceCapture` 的 opt-in `-headReview` 改为识别当前 v07 头/衣领，并采样常态、抬/低头、左右转头。
- 完整重建会自动使用同一比例修订，重复执行不叠加。新增 `Review/neck-front.png`、`neck-side.png`、`neck-down.png`、`neck-up.png`、`neck-turn.png`；更新整体四面、脸部、待机/走/跑及视觉核对记录，README/RUNBOOK 同步入口。

## 实际验证

- 离线前后比较：只改 `Zero07_head` 网格及 Neck/Head 两骨，其余顶点、全部 UV/权重和七动作曲线完全一致；11807 个脸/发型顶点刚性下移 25 mm。重复执行保持坐标；在独立缓存从原始部件完整重建，头部与全部骨架的最大坐标差均为 **0**，29 网格、220234 三角面、52 骨。
- 制作版核验通过：所有顶点有限/权重归一化、双手闭合连续、345 帧腕轴、常态臂距、袖子与衣身独立、两侧靴口及鞋底；Neck 60 mm、Head 长度/连接正确，静态 FBX/GLB 回读保持此比例。`verification.json` 已更新。
- 先收紧头部低头检查，再用原 35° 上限跑 #286，**0/2**，两项都因低头过度而预期失败。改为 25° 后 #288 资产 **10/10**，#289 动作 **65/66**，唯一失败为世界头部检查。
- #290 诊断 **1/2**：世界校准阶段处于 JumpLand，随后处于 JumpLoop，颈部父骨有约 32° 身体前倾；固定时间等待在无图形批处理下混入落地过渡，因此初始脸轴和后续样本不是同一站立基准。测试使用稳定 60 Hz，先等待 Grounded/Idle 再校准，保留更严格的低头范围、持续无漂移、根朝向和 65° 转头断言；未改移动物理。#291 头部 **2/2**，最终 #292 定向 PlayMode **66/66**，覆盖头部、走跑跳、收拔枪、单/双枪、Light/Lightning 和原回合流程。原失败/诊断证据保留，未宣称全量全项目测试通过。
- #287 Prefab 刷新、#293 Windows 标准构建成功；日志/汇总 `Generated/Validation/20261007T061607480129Z/`。构建前后及实际 Player 结束后的源码摘要一致：`a148d7c89d99c0a0f2c7ffad990a983037fea73b67223deb824b65d185dab9eb`，来源 Matched。在同一 Unity 队列持锁期间复制完整独立 Player 到 `Generated/Acceptance/zero-v07-neck/Player/`。
- 实机 `-headReview` 退出 **0**，日志 `YHRS_ACCEPTANCE_PASS`，真实走/跑/停止、世界事件、锁定战斗演出、胜利返回通过；已查看世界与战斗共十张头部近景。另跑 `-aimPoseReview`，退出 **0**、`CAPTURE_COMPLETE`，查看自由/锁定持枪侧面、左右手近景；该模式为姿态/视觉采样，不能称为输入验收。两次共保存 35 张 PNG。画面在 `Generated/Acceptance/zero-v07-neck/{head,aim}/`。
- Blender 四面、脸、颈部角度、待机/走/跑预览与上述实际 Player 画面已人工查看：颈部比例更短，选定低头姿态下口鼻保留在领口以上，持枪与转头衔接保留。极端偏航仍有图生表面折面；技术检查不代表任意组合姿态都已完成美术验收，无布料模拟/修正形态键。
- `Generated/Validation/zero-v07-neck/evidence.json` 保存模型比较、重建比较、XML、构建回执、源摘要、Player 结果和图像/资产哈希；独立缓存清理前保存必要证据。控制器状态/片段/转换/参数语义相同，Prefab 差异仅为刷新实例序列化 ID。

## 解耦复核

通过（本次比例与视线表现范围）。离线模块只改网格/静止骨架，现有构建与导出消费结果；公共 HeadLookPose 仍通过 RigPoint 解析头部，拥有实例状态，无业务/资源反向引用。视角、战斗、射击继续消费同一表现契约。诊断的资源名称核对、姿态冻结和临时灯光限定在显式验收入口，结束恢复控制器/相机并销毁灯光。保留骨名层级、动作、WeaponSocket、GUID 和既有玩法/存档；没有新增共享可变状态或重复分派。

## 下一步是什么

运行 `Builds/SingleGunSlice.exe` 观察新的常态头颈比例。如后续有具体画面反馈，在 `ZeroModular_v07.blend` 继续人工精修，按 RUNBOOK 的游戏导出、Prefab 刷新、头部测试及 Player 近景步骤验证；本次没有必需的未完成项。
