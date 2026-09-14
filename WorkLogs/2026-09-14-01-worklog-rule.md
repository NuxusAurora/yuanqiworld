# 每次工作新建记录的规则（2026-09-14）

## 本次做了什么

- 建立 `WorkLogs/`，在 `AGENTS.md` 和 `Rules/RULES.md` 增加“每次工作完成后新建独立 Markdown 记录”的规则；文件需写明本次工作和下一步，不覆盖旧记录。
- 在 `WorkLogs/README.md` 规定日期加序号的命名方式与最小记录格式；更新 `HANDOFF.md` 和两份 Effective Rules 输出。
- 验证：RuleResolver 能解析新增规则且无冲突；现有 6 项单元测试全部通过。本次未改 Unity 代码。

## 下一步是什么

- 按 `Design/VERTICAL_SLICE_01.md` 开始最小战斗核心迁移与世界事件闭环。完成该次工作并验证后，在本目录新建 `2026-09-14-02-简短主题.md`（若日期变化则按新日期从 `01` 编号）。
