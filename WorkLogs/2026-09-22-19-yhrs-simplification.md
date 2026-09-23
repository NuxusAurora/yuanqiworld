# YHRS 日常流程简化（2026-09-22）

## 本次做了什么

- 逐类核对根规则、18 份领域规则、Tag、历史 Effective Rules 快照及代码调用方。`Tools/AudioPipeline/audio_pipeline.py` 确实调用 RuleResolver；保留其规则文件、配方 Tag、解析器和测试，未删除技术依赖。
- 修改 `AGENTS.md`、`RUNBOOK.md` 和相关入口文档：普通开发任务直接查交接、运行指南与现行事实资料，不再强制解析 YHRS 或输出 Effective Rules。关键玩法和项目边界仍有明确入口；旧快照标为历史资料。实施细节见 `Design/YHRS_IMPROVEMENT_PLAN.md`。
- 比较规则调整前后的音频规划：均为 10 个 cue、28 个层候选；Prompt、处理参数、声道和峰值相同。根规则文件哈希改变会改变未来重新规划的 job ID；既有音频 provenance 未追溯改写。
- 当前 Codex 隔离终端不能执行 PATH 中的 WinGet FFmpeg 链接。音频工具新增 `YUANQI_FFMPEG` 显式可执行文件入口，`doctor` 与实际处理共用；在运行指南中写明当前已验证的 Python 和 Conda FFmpeg 命令。
- 验证：RuleResolver 单元测试 6/6、验证工具单元测试 4/4、音频单元测试 13/13 通过；新增 FFmpeg 路径用例先失败后通过。`RUNBOOK.md` 的验证命令用 `validate.py --help` 核对成功。本轮没有修改 Unity 运行时代码或资产，未重新运行 Unity EditMode、PlayMode 或 Player。

## 下一步是什么

- 下一项实际开发任务按 `AGENTS.md` → `RUNBOOK.md` → 交接和相关资料开工，检查入口是否足够；若出现具体缺项，更新对应指南或权威文档。
- 若修改音频规则、配方 Tag 或 RuleResolver，重新比较音频计划并运行音频测试，再试听实际素材。
