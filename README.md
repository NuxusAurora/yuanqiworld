# 《元气》3D

[PORTING] 本目录是《元气》独立 3D 工程的第一轮基础设施。目标是第三人称世界探索、事件触发独立 3D 战斗、沿用旧版已确认的同时锁定与统一结算规则，然后返回世界。

入口：`Design/CURRENT_STATE.md` 记录事实，`Design/TARGET_STATE.md` 记录目标，`Design/MIGRATION.md` 记录迁移边界，`Design/VERTICAL_SLICE_01.md` 记录下一阶段最小闭环。旧工程路径与只读边界见 `Reference/OLD_PROJECT.md`。

YHRS 使用 `Rules/` 中的分层 Markdown 规则和 `Tools/RuleResolver/rule_resolver.py`。Unity 新工程位于 `Unity/`；Blender、Generated、Tools 目录为独立资产与工具入口。
