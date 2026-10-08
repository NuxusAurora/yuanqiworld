# 项目特效预览接入 skill（2026-10-07）

## 本次做了什么

- 用户要求编写本项目 skill，固化新特效接入特效演示界面的工作流程。交付 `.agents/skills/yuanqi-vfx-preview/SKILL.md` 和 `agents/openai.yaml`，保持可隐式使用，默认提示可显式调用 `$yuanqi-vfx-preview`；未全局安装。
- 从当前 VfxPreviewCatalog/Controller/Ui、SkillPresentation/Registry、SliceBattle、场景配置、VfxPreviewTests 和 Diagnostics 核对契约。技能明确唯一稳定配方 ID、真实 SkillId/目标、16 回合合法备气、两组目录自动按钮、席位 1 的选中准备与双方确认，以及需要额外适配的非普通双人行动。
- 规定复用正式演出和每角色处理器、规则结果只读、时间注入、取消/重播/退出清理；实际点选新案例、查看截图/试听、完整固定 Player 保存和验收后更新 PreviewEffects。通用旧案例 PASS 不代替新案例验收，源码摘要变化仍继续验收固定产物并记录范围。
- 在 AGENTS 和 RUNBOOK 登记技能的触发条件、用途、有效项目路径与校验方式，更新 HANDOFF；本次未修改运行时代码、资源、现有案例或启动脚本。
- 首轮捆绑 Python 校验缺少 PyYAML，使用独立 uv 临时环境运行 `skill-creator/scripts/quick_validate.py .agents/skills/yuanqi-vfx-preview`，退出 0，结果 `Skill is valid!`。运行参数为 `--no-project --cache-dir <本任务缓存>/uv-cache --python <当前捆绑Python> --with PyYAML python -X utf8 -B`；没有改动项目依赖。
- 链接与元数据检查退出 0：技能内 14 个本地链接均存在且落在本仓库；AGENTS/RUNBOOK 的 2 个入口链接有效；UI 简介长度、默认提示中的技能名和隐式调用策略检查通过。`rtk git diff --check` 退出 0。
- 完成静态情景走查：已有注册特效补单招走配方复用；格挡/反杀联动按双方合法目标与真实结果验证，并为防守者准备阶段保留单招；仅编写 skill 不触发 Unity/运行接入；并发源变化不废弃固定产物。此项是静态走查，不是运行行为实验。
- 本次解耦复查不适用运行代码变更（纯文档）；技能已列出后续接入的状态/资源所有者、依赖方向、契约和生命周期复查要求。未运行 Unity/Player、未生成新截图或音频，不声称新特效视觉/声音通过。
- 验证器临时环境仅位于 `Generated/TaskCache/vfx-preview-skill-20261007/`，解析绝对路径核对归属后已清理；不删除其他任务缓存。保留开始时及工作中出现的闪电龙爪改动、RUNBOOK 的独立新增章节和 workbook 活动记录，仅提交本任务技能/文档。

## 下一步是什么

- 下次新增或修订战斗特效时调用 `$yuanqi-vfx-preview`，维护相应单招/联动配方，从实际新 Player 的“特效预览”点击新案例验收，再更新 `PreviewEffects.cmd`。
- 本次仅 skill 交付，无必需未完成项；闪电龙爪的构建与验收由其现有任务继续，不由本文档校验代替。
