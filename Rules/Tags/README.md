# 横向 Tag

普通 Agent 任务不需要组合 Tag 或输出 Effective Rules。现有 `Audio/` 音色 Tag，以及 `Tools/AudioPipeline/recipes.json` 实际引用的 `Elements/` Tag，仍是音频生成输入；修改前查看 `Tools/AudioPipeline/README.md`。其他 `Elements/`、`PowerTier/`、`Characters/`、`Factions/`、`Regions/`、`States/` 文件保留为分类或历史参考，不把占位等级解释为已确认数值。

RuleResolver 用到的 Tag 默认只补充规则；覆盖同名 Path Rule 仍须在 Tag 顶部写 `Override: yes` 与非空 `Reason:`。角色或派系没有足够依据时不预设内容。
