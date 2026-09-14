# YHRS 根规则

适用于新项目所有任务。任务开始前输出加载顺序、Path Rules、Tags、潜在冲突和 Effective Rules。目标路径可以是尚未创建的计划目录，但必须位于 `Rules/` 下。

新会话开工前先读项目 `AGENTS.md`、`HANDOFF.md` 和 `WorkLogs/` 中按文件名排序的最新工作记录，再判断当前任务状态。

解析器只读取 `## Rules` 下的 `- key: value` 条目。文件中的其他正文用于人工理解。子目录同名 key 覆盖父目录并记录冲突；Tag 同名 key 默认不能覆盖，需写 `Override: yes` 和非空的 `Reason:`。规则冲突不可静默忽略。

每次工作完成后，在项目 `WorkLogs/` 中新建一份 Markdown 工作记录，写清本次完成的工作、验证结果与下一步。每次都用新文件，不覆盖旧记录；命名和格式见 `WorkLogs/README.md`。

## Rules
- project.legacy_access: read-only
- project.migration_priority: presentation-first
- project.confirmed_gameplay: preserve
- task.effective_rules: required-before-important-work
- task.startup_context: agents-handoff-latest-worklog
- task.unknown_content: label-and-seek-confirmation
- task.completion_log: new-worklogs-file-after-each-completed-work
- quality.validation: static,logic,unity-runtime,gameplay,visual-audio
- quality.aesthetic_claim: requires-visual-review
