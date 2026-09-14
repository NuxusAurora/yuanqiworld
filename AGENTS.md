# 《元气》3D 项目协作约定

本目录是独立的新 3D 工程。旧项目 `D:\Code\codex\codex-work\元气` 只能读取；未经用户明确授权，不修改、移动或删除旧项目文件。

每次新会话开始处理本项目时，先读本文件、`HANDOFF.md`，再按文件名降序读取 `WorkLogs/` 中最新的一份工作记录（排除 `README.md`）。由此确认最新完成内容和下一步；历史记录仍可按需查阅。

开始重要任务前，先读 `Rules/RULES.md`，再沿目标所在的 `Rules/` 路径逐级读取 `RULES.md`，最后加入相关 Tag，并输出 Effective Rules。路径规则子级覆盖父级；Tag 默认只补充，只有写明 `Override:` 和原因时才可覆盖。冲突必须在输出中可见，不得静默处理。参见 `Tools/RuleResolver/README.md`。

旧版出现过的技能、角色、事件、数值和剧情，先查 `Reference/OLD_PROJECT.md` 指向的旧源码及资源，再决定 PORT、ADAPT、REPLACE、REFERENCE、REMOVE 或 UNKNOWN。3D 化默认先改变表现，不擅自改动已确认的核心玩法和战斗规则。推断与未确认内容分别标记 `[INFERRED]`、`[UNKNOWN]`，不得冒充事实。

改动后按静态、逻辑、Unity 运行、玩法及视听层级验证。技术检查通过不等于审美通过。每次完成任务报告改了什么、原因、实际验证和遗留问题；在 `HANDOFF.md` 更新交接状态。

每次工作完成后，必须在 `WorkLogs/` **新建一个独立的 Markdown 文件**，写明“本次做了什么”和“下一步是什么”。按 `YYYY-MM-DD-NN-简短主题.md` 命名，同一天的 `NN` 递增；不得覆盖或复用旧记录。写入前先完成本次验证，记录实际结果。格式见 `WorkLogs/README.md`。

第一轮只搭建基础设施、原型场景入口和纵向切片计划，不提前制作完整大世界。
