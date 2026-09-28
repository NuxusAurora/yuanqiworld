# 敌方枪声与走跑脚步（2026-09-28）

## 本次做了什么

- 修复守卫枪声过快的距离衰减：原 source 使用 1 米起点、45 米最大距离的对数曲线，交战距离容易听不见。新增 GunshotAudio，8 米近场、180 米淡出；24～60 米保留枪声主体。守卫三连发每发真实投射物播放一次音效，增益 0.6，暂停、死亡及禁用停止播放。AI、射击周期和玩法数值保留。
- 用既有 YuanQi_GunFire.mp3 制作 0.74 秒 mono 枪声，主体叠加低电平滤波尾音；左右脚步为固定种子的原创鞋跟/鞋底分层合成，各 0.24 秒。Tools/AudioPipeline/build_locomotion_audio.py 与 foley-recipes.json 仍解析音频 Rules，记录源音频/脚本/配方/规则/成品 SHA256 与许可；成品和 Unity meta 位于 Resources/Audio/Locomotion。原枪声许可凭据 UNKNOWN，未改成可自由商用声明。
- FootstepAudio 消费实际水平位移与接地状态，走/跑半步长 0.5569/1.3526 米，与已有来源动画标定相符；左右音交替、跑步更响。接入主房间/选档大厅、世界/海滩及守卫巡逻/追击；空中、阻挡、传送、暂停、死亡/禁用清除积累。通用鞋底音色，尚未按地表分类。
- 尝试离线 TangoFlux 分层候选，因 google/flan-t5-large 权重缺失失败；未下载模型、未采用失败输出。改用可复现音频加工/原创合成。中间记录保留在忽略的 Generated/Audio/，不提交缓存。
- 新增 5 项音频 PlayMode 检查：射程曲线、左右脚步与拒播条件、跑步节奏及卡顿不补播、实际守卫巡逻/三连发/暂停、世界真实输入/跳跃/暂停。新增显式 LocomotionAudioAcceptance、record_player.py 的 locomotion 模式：真实输入与隔离守卫射击，记录事件、运动 CSV、截图、输出回环；只读取扬声器，不打开麦克风。
- 专项诊断曾因其他任务缺失 SeaCliffArena 场景无法构建，增加 AudioReviewBuild 私有三场景构建，不改全局 BuildSettings。后来竞技场场景已生成，最终使用标准完整 Windows 构建。早期路径分隔符检查失败已修正。两轮旧 Player 验收报世界走路静音；运动追踪的新构建显示接地与位移正常，未证明游戏脚步 bug。诊断输入原按真实时间结束，现按模拟时间累计避免加载卡顿消耗短区间，保留真实时间总超时；最终正式 Player 通过，未修改移动物理来迁就诊断。

实际验证：

- 原曲线回归 #215 先失败；接入后的 #225/#236 音频 PlayMode **5/5**。#236 最终结果 Generated/Validation/enemy-audio-release.xml。
- 音频 Python **16/16**，含成品格式/非静音/峰值/来源哈希及左右瞬态可复现检查。
- 程序集依赖图无环；Adventure/World 引用无业务依赖的 Audio，Common 只暴露 Grounded。没有改变玩法 RNG、全局时间、射击周期或存档格式；音频跟随原对象生命周期。解耦复核通过（本次范围）。
- #227 完整 EditMode **188/188**、PlayMode **131/133**：HeadLookTests.WorldHeadFollowsVerticalView 与同期 JumpLocomotionTests.MovingLandingReturnsToWalkOrRunWithoutPlantedRecovery 失败。#231 音频 5/5，HeadLook 仍失败；头部代码不在本任务改动中。同期跳跃任务 #232 的相关 **59/59** 是其独立证据，未声称再次全量通过。
- #245 正式构建成功：Generated/Validation/20260928T083746300354Z/；源摘要前后一致 **844c8b5403ecfe48f2b38176b24590fd3608eb85aaecb3048b9679e3717ce207**，EXE SHA256 **a4c71b1bfc3e42d02f2f129fe04adef3ebf2343a662884e4b99598e9dfc90e7d**。在同一 FIFO 票内复制完整 Player/回执到 Generated/Acceptance/enemy-audio-release/Player/，防止共享 Builds 被覆盖。
- 最终独立 Player 退出 **0**、LOCOMOTION_AUDIO_PLAYER_PASS：主房间/世界共 8 次走跑脚步，空中与暂停无脚步，守卫在 8/24/60/120 米播放 4 次真实发射声音。recording/ 包含 result.txt、player.log、audio-events.csv、world-motion.csv、world-walk.png、runtime-loopback.wav；已查看截图。
- 波形模板比对通过，相似度各 **>0.998**。8/24/60/120 米枪声峰值约 **-0.92/-3.79/-11.03/-18.55 dBFS**；相对近场降低 **0/2.93/9.99/17.54 dB**。早一轮系统回环模板检查失败，疑似混入背景声音，原因未确认；保留记录且未作为通过证据，最终重录通过。主观听感仍 pending，不将自动化/波形当作真人试听。
- 遵循并发源变化不阻断的最新约定。此前旧摘要门禁拒绝的构建未冒充有效来源；最终回执 Matched，验收后摘要复核仍一致。证据只对应该独立产物；此后竞技场等源码若继续变化，不宣称后续源码已经验证。

更新 RUNBOOK、HANDOFF、音频 README/PROVENANCE；只提交本次源码/音频/meta/文档，MainRoomModeController 和 RUNBOOK 分片暂存。保留同期竞技场及其他任务修改。本地提交，不推送。

## 下一步是什么

- 从 Builds/SingleGunSlice.exe 或保存的独立 Player 体验主房间与海滩脚步、守卫近中远距离枪声；依据真人听感再微调音色和比例。
- 若需要不同地表的脚步或更完整的遮挡/频率传播，单独定义声音表现需求，继续让音频消费物理状态。
- 单独复现并修正头部视角回归；整套检查的实际失败保持可见。
