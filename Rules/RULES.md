# YHRS 兼容输入

普通 Agent 任务以项目 `AGENTS.md` 和 `RUNBOOK.md` 为入口，不再强制解析本目录或输出 Effective Rules。原有非音频领域文件保留供历史对照；不要据短标签创造新的玩法事实。

本文件仍由音频管线经 RuleResolver 读取。`Rules/Audio/` 和音频配方引用的 Tag 是实际生成输入，修改会改变后续任务的规则哈希与来源记录。已导入音频的旧 provenance 是当时的快照，不因本文件更新而重写。

解析器只读取 `## Rules` 下的 `- key: value` 条目。以下保留跨领域兼容值；任务启动、工作记录和提交规则统一见 `AGENTS.md`。

## Rules
- project.legacy_access: read-only
- project.migration_priority: presentation-first
- project.confirmed_gameplay: preserve
- task.unknown_content: label-and-seek-confirmation
- quality.validation: static,logic,unity-runtime,gameplay,visual-audio
- quality.aesthetic_claim: requires-visual-review
