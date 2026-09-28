# 音频循环时长断言复查与修复（2026-09-27）

## 本次做了什么

- 开始时工作树干净。读取项目约定、交接、最新工作记录与音频说明，复现既有 1 秒/0.9 秒断言失败。
- 独立 FFmpeg 实验确认：两个长度恰好等于交叉淡化长度的头尾片段经 acrossfade 产生 0 帧输出。原 1.1 秒混音减去两端 0.1 秒只剩 0.9 秒，违反文档约定的只缩短一次淡化长度。
- `Tools/AudioPipeline/ffmpeg_audio.py` 改为按采样点裁切头尾、互补线性淡入淡出与 amix 重叠混合，再连接中段。维持原循环接缝旋转和长度契约；原失败断言未更改。
- 新增 mono/stereo、零淡化及 0.1/0.07321 秒淡化回归，检查准确帧数、接缝中点混合以及两端连续性，防止只补时长而未混合音频。
- 更新 HANDOFF、RUNBOOK 与音频 README。代码仍局限于离线 FFmpeg 处理层，未增加依赖或修改 Unity、规则、素材与旧项目。

## 实际验证

- 修复前 `test_audio_pipeline.py`：12 项中 1 项失败，实际 duration 0.9。
- 独立 acrossfade 实验：blend 输出 0 帧，日志提示 No filtered frames / Output file is empty。
- 修复后 `rtk proxy python -X utf8 -m unittest discover -s Tools/AudioPipeline -p 'test_*.py' -v`：**14/14 通过**，含原时长断言、采样回归及历史单枪生成测试。
- 未执行 Unity 测试/构建、素材重混或主观试听；自动采样检查只验证处理契约，不代表音色验收。

## 下一步是什么

- 若需要将修复应用到已有循环素材，按音频 README 对其工作目录重新 mix/review/import，实际试听循环接缝后再构建 Player。
