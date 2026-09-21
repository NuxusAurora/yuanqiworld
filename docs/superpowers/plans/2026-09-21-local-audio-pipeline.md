# 本地音效生成与 Unity 导入

## 目标与边界
落实开工总指令第 19 节：YHRS 规则组合、两个已有本地模型、可追溯素材、Unity 导入和实际播放。旧项目只读，不改变战斗规则。现有四个 MP3 保留为默认回退。

本机环境：`~/miniconda3/envs/tangoflux`、`~/miniconda3/envs/stableaudio`；权重在 Hugging Face 缓存。`D:/AI/TangoFlux` 是输出目录，`D:/AI/StableAudio/test_generate.py` 为交互测试脚本。模型调用由项目独立 worker 完成，不改原安装。

TangoFlux 单次最多 30 秒；Stable Audio Open 1.0 最多 47 秒，适合音乐循环/氛围素材，不承诺长篇连贯作曲。8 GB 显卡串行运行，低精度推理，生成失败保留日志及任务状态，不假造音频。默认离线加载，缺权重明确报错。

## 交付步骤
1. 增加 SFX/战斗/UI/环境/音乐规则与需求清单，保存完整 Effective Rules、模型版本、种子、提示词和许可信息。
2. CLI 提供 doctor、plan、generate、process、review、import 命令；独立任务目录、批量候选、跳过已有成功任务、失败可重试。
3. 按用户指定流程，将技能事件拆为声层，每层生成英文 Prompt 与多个候选；保留原始 WAV。FFmpeg 完成单声道 SFX/立体声音乐、裁切、高/低通、EQ、增益、淡入淡出、延迟混音、峰值限幅及可选循环交叉淡化。质量报告拒绝静音、非有限数值和无效输入；峰值规范不冒充 LUFS 或听感验收。
4. 本地 HTML 分层试听页和显式选择状态，导入候选默认不替换旧音效；enable/disable 或 Editor 候选库控制采用。单枪样例启用为原型验证，仍标记听感 pending；原 MP3 可恢复。音乐以循环播放实现长时间使用。
5. Unity 自动设定导入参数、构建目录资产，提供编辑器试听及独立运行时播放器；战斗四类事件支持可选生成声音覆盖与原音回退。取消与退出停止声音。
6. 验证输入/路径/哈希/处理/重试逻辑，真实运行两个模型，各生成样本并导入 Unity，执行相关 EditMode/PlayMode 与构建。试听判断独立记录，不把有波形当作听感合格。
7. 更新 README、HANDOFF、独立 WorkLog，检查差异并本地提交。

## 来源
- https://huggingface.co/declare-lab/TangoFlux （模型卡：非商业研究限制及关联许可）
- https://huggingface.co/stabilityai/stable-audio-open-1.0 （模型卡与 LICENSE.md；商业资格未在本任务核验）

许可证记录随素材保留；原型导入不标记为可商用或正式发行就绪。正式采用需要实际试听与适用许可核验。

## 交付状态

上述工具与 Unity 接入已实现；单枪与循环音乐已有真实本地生成、处理、导入和 Player 输出匹配证据。单枪原型启用，音乐仅候选，主观试听均 pending。其余技能按清单逐批制作，不把管线建成等同于全部音库完成。完整结果及本地路径见 `WorkLogs/2026-09-21-06-local-audio-pipeline.md`。
