# 常态待机双臂间隙修正（2026-10-06）

## 本次做了什么

- 根据用户“常态下手臂离身体太近”反馈，检查磁盘当前 v07 制作版、游戏版和继承动作。绑定静止上臂外展 12.34°，但旧 `Idle` 动作使第一帧上臂向内 8°；手腕中心约 ±0.159 m，小于肩部 ±0.215 m。问题来自动画适配，不能靠进一步改变网格静止姿势解决。
- 新增 `Tools/BlenderAutomation/zero_modular_pose.py`：先缓存整个 Idle 的上臂矩阵，再围绕肩部向外旋转 18°并写入曲线，保留呼吸循环与肢体长度。最终整个循环上臂实际外展 6.29–10.41°，手腕至少在肩部外侧 49.4 mm。动作自带修正属性；重复调用无变化。制作版 `ArmedIdle/Walk/Run/JumpStart/JumpLoop/JumpLand` 曲线与原版一致。
- `build_zero_modular.py` 完整重建会调用同一修正；直接运行新脚本可更新已有制作 Blend 和 `Review/idle.png`、`idle-front.png`。游戏由现有导出器重导，再经 #277 刷新共享 Prefab。保留原骨架、绑定姿势、网格、GUID、动作名及游戏手部/武器参考姿态契约，没有运行时附加姿态逻辑。
- `verify_zero_modular.py` 增加 Idle 全帧有方向的外展与手腕间隙检查，避免绝对角度掩盖向内偏转。Unity `PresentationAssetTests.IdleKeepsBothWristsOutsideTheTorsoWithoutWideArms` 对导入 Idle 采样 13 个时间点，检查手腕在肩部外侧且没有过度张开。

## 实际验证

- Blender 原权重/连续掌指/静止靴口与袖区/345 帧腕轴、七动作三姿态及 FBX/GLB 回读全部通过；新增 Idle 全帧间隙通过，结果在资产 `verification.json`。源动作对比只有 Idle 变化，重复修正不叠加；记录 `Generated/Validation/zero-v07-idle-clearance/action-check.json` 和前后骨位置采样。
- Unity #279 EditMode 资产 **10/10**。#281 定向 PlayMode **63/64**，覆盖 SliceFlow、GunSelection、AdventureWeaponHandling、JumpLocomotion、Light/Lightning。唯一失败是 `SliceFlowTests.DoubleGunCreatesTwoSeparateProjectiles`，`SliceFlowTests.cs:682` 在固定 5 秒后 `IsPresenting` 仍为 true。保存 `play.xml/log`，没有隐藏失败或放宽断言。
- 同期 `death-bell-c6a5833b1a12` 修改 `CombatantPresentation`、`BattlePresentationPlayer` 和冒险死亡逻辑。观察到 BattlePresentationPlayer 新增统一死亡尾音等待；[INFERRED] 这与双枪测试固定 5 秒上限冲突。此失败由音频任务继续核验，模型任务未改对应运行时或测试。
- #282 Windows 构建成功，`Generated/Validation/20261007T053924319541Z/`。构建前后源摘要一致 `0655c10832a0b20646a45499f9452f0683329f49db36c05a038dcc686e3513f9`，来源 Matched；构建包含当时同期未提交的音频工作，不认证后续音频修改。持队列锁复制完整 Player 到 `Generated/Acceptance/zero-v07-idle-clearance/Player/`，保留回执，避免共享 Builds 后续覆盖影响本次验证。
- 独立 Player 走跑模式退出 0，`walk/result.txt` PASS：输入驱动走跑、待机、世界触发、锁定战斗、完整播放和胜利返回，121 张 PNG。握枪模式退出 0，`aim/result.txt` CAPTURE_COMPLETE，15 张 PNG，属于冻结姿态近景检查。已查看待机不同呼吸相位、走跑及左右握枪近景；手与腰部留有间隙，未见新腕部断裂或袖区长尖角。没有重跑 Player 跳跃采样。
- 制作预览、游戏版 Blender 手腕近景和最终 Player 画面分别检查。技术检查与视觉观察分别记录；制作版 `visual-review.json` 更新本轮图片哈希和证据链接。
- 控制器语义检查通过：状态、转换、参数及片段引用保持，只有刷新产生的序列化子对象 ID 变化；结果在同目录 `controller-check.txt`。

## 解耦与提交范围

姿态修正保留在离线 Idle 作者工具；运行时继续消费原 Animator、骨骼和武器接口，无新增业务依赖、玩法参数或物理改动。资产/导出/画面契约保持，解耦复核通过。

本次仅提交模型源、对应游戏资产、离线脚本、待机资产回归和自己的文档片段。同期音频源/测试/文档片段及 workbook 活动记录保留给其任务，缓存与独立 Player 留在本地证据目录，不提交生成输出。

## 下一步是什么

运行当前游戏查看待机时双臂与腰部的间隙，按具体反馈微调 `IDLE_ARM_OPEN_DEGREES` 后重导并核验；同步关注音频任务对双枪演出超时的核验结果。继续人工精修时保留当前手部、袖区和靴口结构。
