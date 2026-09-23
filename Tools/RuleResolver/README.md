# RuleResolver：音频管线依赖与手动查询工具

普通 Agent 任务不需要运行 RuleResolver 或输出 Effective Rules；开工与运行入口见项目 `AGENTS.md`、`RUNBOOK.md`。本工具仍由 `Tools/AudioPipeline/audio_pipeline.py` 调用：从 `Rules/RULES.md` 沿音频目标路径读取 `RULES.md`，加入配方指定的 Tag，并把结果、冲突及规则文件哈希写入音频任务来源。音频规则或 Tag 冲突会阻止生成，因此不能删除或绕过此依赖。

Python 3 标准库实现。只解析 `## Rules` 下的 `- key: value`；子路径同名键覆盖父路径并记录冲突。Tag 默认只补充；需要覆盖时，Tag 顶部必须写 `Override: yes` 和非空的 `Reason:`。解析器负责组合与溯源，不验证游戏行为或声音听感。

手动调查音频规则时，从仓库根目录运行以下命令。Python 路径以 `RUNBOOK.md` 当前环境入口为准：

```powershell
rtk proxy C:\Users\jacky\.cache\codex-runtimes\codex-primary-runtime\dependencies\python\python.exe Tools/RuleResolver/rule_resolver.py --target Rules/Audio/SFX/Combat --tag Rules/Tags/Audio/Lightning.md --json
rtk proxy C:\Users\jacky\.cache\codex-runtimes\codex-primary-runtime\dependencies\python\python.exe -m unittest discover -s Tools/RuleResolver -p test_*.py -v
```

`--output` 可按需保存一次解析结果。`Design/EffectiveRules/` 中已有文件是历史快照，普通任务不再持续生成；音频任务的实际来源记录由音频管线保存。
