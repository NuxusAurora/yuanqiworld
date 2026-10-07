# 统一死亡钟声（2026-10-06）

## 本次做了什么

- 用户要求统一接入钟声。原代码只有单枪特定致死分支播放 `PlayerDeath.mp3`，冒险、双刀、元素、范围和反弹等死亡演出缺少统一音频。现在 `Unity/Assets/Game/Battle/CombatantPresentation.cs` 在 `PlayDefeat` 转换时播放原资源，每个角色每次死亡只播放一次；非致命命中不播放。音源按第一次死亡创建，避免提前增加或在名单克隆时复制音源。
- 角色提供 `DeathAudioPlayed` 和按真实时间计算的 `DeathAudioRemaining`；取消/禁用停止播放及待发 Hit 协程，复活重置。`BattlePresentationPlayer.cs` 移除单枪分支重复播放，观察死亡事件，普通及多人继承演出均补齐死亡模板并等待尾音。练习名单是可变列表，每次播放前刷新订阅，销毁解除订阅。
- `Unity/Assets/Game/Flow/AdventureCombatController.cs` 保留原 1.5 秒倒地等待，随后等待钟声结束才重生，完整播放约 3.528 秒音效。`Diagnostics/AdventureCombatAcceptance.cs` 检查真实守卫子弹致死的一次钟声、资源身份及尾音完成，输出 `death-audio.csv`。
- 新增独立/非致命/重复死亡、复活、取消/禁用、不受冻结时钟阻塞、元素、范围、多席、陷阱反弹及守卫即时死亡回归。双枪测试仍检查两枚独立弹丸，其总等待上限由原 5 秒加实际钟声时长，适配此前该路径缺失的声音。
- 更新 `RUNBOOK.md` 的入口、资源、测试及实机检查命令。同期待机姿态工作已由其任务提交，本次没有修改模型或旧项目。

## 实际验证

- #278 修复前回归 **0/2**：独立死亡没有钟声音源，光明致死没有 death 事件，均为预期失败；#280 初轮定向 **12/12**。
- #283 扩展 **66/68**：三席范围致死只转发一个事件，定位为名单增加后订阅未刷新；双枪固定 5 秒上限不包含新增尾音。修正后 #284 最终 **68/68**，XML/log 在 `Generated/Validation/death-bell-20261006/verified.xml` 和 `verified.log`。原失败文件同目录保留。没有宣称全项目全量测试通过。
- #285 Windows 构建成功，日志/汇总 `Generated/Validation/20261007T054649091045Z/`；源码构建前后与最终核对均为 `74000544af239da5ea25109c0349cedb4525e2d894111eec118754cf5bf442a1`，来源 Matched。正式 `Builds/SingleGunSlice.exe` 已更新，完整独立副本 `Generated/Acceptance/death-bell-20261006/PlayerFinal/`。
- 最终 Player 用 `-adventureCombatReview` 运行真实输入、守卫投射物致死、尾音/重生和回合胜利返回，退出 **0**，有 `DEATH_BELL_PLAYER_PASS clip=PlayerDeath count=1 duration=3.528` 与 `ADVENTURE_COMBAT_PLAYER_PASS`。结果、事件 CSV、截图及扬声器回环在 `Generated/Acceptance/death-bell-20261006/recording-final/`。
- 回环录音 53.589 秒；原钟声波形匹配相关系数 **0.99698**，匹配区 RMS **-16.51 dBFS**、峰值 **-0.18 dBFS**，确认实际输出而非仅产生代码事件。没有开启麦克风。测量不代表真人试听或音色审美通过。
- 先复用了 #282 独立 Player 验证既有版本；当时摘要差异仅为 Unity 正在写入的临时 InitTestScene。继续验收并记录差异，没有因此重建。#285 是为随后实际运行时代码的名单刷新/禁用修订构建，最终摘要匹配。早期录音保留在同证据父目录 `recording/`，最终结论以 `recording-final/` 为准。
- `git diff --check` 通过；提交前检查暂存清单，只提交本任务源码、测试、RUNBOOK、HANDOFF 和本 WorkLog，排除 Generated、Builds、实时 workbook 及其他任务文件。

## 解耦复核

通过（本次音频范围）。死亡状态及音源由角色演出实例持有，战斗规则与资源结算不依赖音频。回合通过有类型事件观察音频，冒险通过只读剩余时间等待，订阅随名单刷新并在销毁时解除；没有新增业务反向引用、全局可变播放状态或重复技能分派。原资源及 GUID 保留，Gameplay/存档格式不变。

## 下一步是什么

从 `Builds/SingleGunSlice.exe` 体验回合或海滩冒险中的钟声、倒地与重生节奏；如果用户希望调整音量或时长，集中修改死亡演出入口并重新做声音验证。当前没有必需的未完成项。
