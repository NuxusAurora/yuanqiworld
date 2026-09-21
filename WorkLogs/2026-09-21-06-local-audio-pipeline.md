# 本地 AI 分层音效管线（2026-09-21）

## 本次做了什么
- 先读总计划 Audio 节、当前交接和规则；核对本机 TangoFlux/Stable Audio 两个 Conda 环境与模型缓存，旧项目只读。按用户补充的分层链路实现，不使用云端音频服务。
- `Tools/AudioPipeline/` 提供 doctor、plan、generate、process、select、mix、review、import、build、enable/disable；YHRS 规则和 Prompt/seed/model revision/hash 随素材记录。模型批内串行，成功任务按原始 WAV 哈希复用，失败重试，新尝试保留独立日志。
- 声音清单含 8 cue、18 候选的可执行计划；实际制作单枪两层各两候选、音乐两候选。主瞬态、主体尾音分开生成，selection 支持换候选及裁切/EQ/音量覆盖，不重跑模型。FFmpeg 负责后处理/混音/循环，原文件保留。
- 修正两个真实模型接口问题：Stable Audio 冻结 T5 没被 engine.to 转为 BF16，造成 FP16/SDPA 溢出；TangoFlux 的 generate 包装没传 seed，改调实际采样器。前者重试已成功，后者重生成最终四候选并有传参回归。旧批次不当作最终种子复现证据。
- 修正限幅器未补偿延迟对声音时序和尾部的影响；根据实测波形裁切枪声，最终约 0.925 秒。音乐从 16 秒生成片段以 1 秒交叉淡化形成 15 秒循环，非原生长曲作曲。
- Unity 导入按来源中的声道/长度/循环设 PCM 或 Streaming/Vorbis，验证哈希/来源。候选库可试听/启停；新资源默认禁用，单枪示例本轮明确启用原型验证。其他旧音引用不变，可禁用生成 cue 恢复旧枪声。新增 GameAudioEmitter 场景/动画事件入口。
- 技能事件接入 prepare、fire、charge、impact、death、release；实际枪弹逐发触发，取消不迟发。无动画的技能只按结算时刻触发，未实现的专属演出明确保留限制。
- 增加可见 Player 音频审查、WASAPI 扬声器回环录制和波形匹配工具。录音不访问麦克风；已修复输出设备静音后阻塞读取不能收尾的问题。

## 验证结果
- Python 音频套件最终 12/12，通过真实 FFmpeg 验证裁切/EQ/混音/循环、静音和越界拒绝、种子传递、重试、哈希复用、剪辑不重生成、重复导入保留审核/GUID及内容变化禁用。
- `Generated/Validation/20260921T112757661757Z/` 全套 EditMode 144/144、PlayMode 64/64、主构建成功；随后 `audio-final-20260921/` 对更新候选做 3/3 EditMode 与 1/1 PlayMode，覆盖真实 catalog、事件与取消。
- 最终裁切资源 `audio-trim-final-20260921/import.log` 为 YHRS_AUDIO_IMPORT_PASS，preview.log 构建成功；主构建 `20260921T114111158009Z/` 成功。两份回执最终源摘要均为 `68b6b1ec96c845a8c0e6a6313286d3a5619d229ce2c367f71a5d8a0894fa3f56`。预览入口本身不刷新旧回执，本次按已完成构建日志及主构建前后相同的源摘要更新回执。
- `Generated/Acceptance/audio-pipeline-final-20260921/`：播放完成、无异常，录音 35.48 秒，枪声/音乐相关系数 0.99863/0.99899，逐声道峰值 0.64917。
- `Generated/Acceptance/audio-pipeline-gameplay-20260921/`：输入驱动走路、事件进入战斗、开枪、完整播放、胜利返回 PASS；录音 16.87 秒，枪声相关系数 0.74487，逐声道峰值 0.98615，无削波样本；已查看 battle-shot.png。该流程是模拟输入，不等于真人手感或主观听感验收。
- 配置流程重建 Animator 内部 ID；按去 ID 后排序的 YAML 对象比较语义相同。无战斗核心、模型或动画行为改动。

## 下一步是什么
- 试听 `Generated/Audio/single-gun-final/review.html` / `Generated/Audio/music-v1/review.html`；两个成品听感均 pending。可在 selection 调整后执行 mix/review/import；新内容导入后需启用、重建并重启。
- 按真实技能/场景补充分层设计和元素、强度、角色声音 Tag，逐批制作其余音库。当前是完整生产工具与真实样例，不是已完成所有技能音效。
- TangoFlux 模型卡有非商业研究限制；Stable Audio 的适用商业资格未核验。来源记录统一 prototype-license-review-required，不宣称正式发行就绪。
- 采用的源码、WAV、来源、Unity .meta 与规则文档本地提交。Generated/Audio、Generated/Acceptance、Generated/Validation 和 Builds 留作忽略的本地档案。
