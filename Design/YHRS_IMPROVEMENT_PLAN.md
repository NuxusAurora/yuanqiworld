# YHRS 简化实施记录（2026-09-22）

## 已采用的工作方式

普通 Agent 任务从 `AGENTS.md`、`RUNBOOK.md`、`HANDOFF.md`、最新 WorkLog 和相关设计/参考资料开工；不再强制运行 RuleResolver、组合 Tag 或输出 Effective Rules。已确认玩法、旧项目只读、未知内容标记、分层验证与交接提交要求继续有效。运行指南继续提供可执行的 Unity、测试和 Player 入口。

**音频例外：**`Tools/AudioPipeline/audio_pipeline.py` 仍调用 RuleResolver，读取 `Rules/RULES.md`、`Rules/Audio/` 及 `recipes.json` 引用的 Tag，以确定 Prompt、声道、淡化、峰值与来源记录。这个技术依赖和测试保留；普通任务无需调用它。

## 约束去向审计

| 原规则位置 | 处理及现行入口 |
| --- | --- |
| 根规则、Development | 旧项目只读、确认玩法、未知标记、纵向切片、验证和交接流程由 `AGENTS.md` 承载；根文件只保留解析器兼容值。 |
| Battle、UI、World | 行动锁定/统一结算、合法目标和确认、第三人称世界与独立战斗由 `AGENTS.md`、`Design/TARGET_STATE.md`、`Reference/BATTLE_RULES_PORT.md` 承载。 |
| Characters、Story | 旧来源核对、未确认内容与新增剧情事实的边界由 `AGENTS.md`、`Reference/OLD_PROJECT.md` 承载。 |
| Models、Animation、VFX | Blender→Unity、运行验收、玩法事件与视觉片段分离、VFX 不改玩法数值由 `AGENTS.md` 和目标状态承载。 |
| Network、Save | 联机协议暂作参考、旧存档先核对格式且拒绝无效进度由 `AGENTS.md` 和目标状态承载。 |
| Audio 各级规则及配方引用的 Audio/Elements Tag | **仍为音频管线输入**，不改声学参数；见 `Tools/AudioPipeline/README.md`。 |
| 其余 Tag 与 `Design/EffectiveRules/` | 分类/占位与历史快照保留供查询；不作为普通任务的自动生效规则。 |

日期较早的设计和审查文档可能保留当时的 Effective Rules 章节，那是历史证据，不再规定当前流程。已导入音频的 provenance 保留当时规则哈希，不追溯改写。

## 验证

- 修改前后均可规划 10 个音频 cue、28 个层候选；逐项比较 Prompt、处理参数、声道和峰值相同。根文件哈希改变会使未来重新规划的 job ID 改变，旧来源记录保持原状。
- RuleResolver 单元测试 6/6、验证工具单元测试 4/4 通过。
- 音频测试 13/13 通过。当前隔离终端的 WinGet FFmpeg 链接虽在 PATH 中却不可执行；音频工具新增 `YUANQI_FFMPEG` 显式路径覆盖，回归测试先按预期失败、实现后通过，完整音频测试用本机 Conda FFmpeg 通过。`RUNBOOK.md` 提供可复制的环境命令。
- 本轮没有修改 Unity 运行时代码或资产，未重新运行 Unity EditMode、PlayMode 或 Player；此前的运行结果不冒充本轮验证。

## 后续维护

新增跨任务约束优先写入 `AGENTS.md` 或已有事实文档，并附对应验证依据；运行命令变化时同步更新 `RUNBOOK.md`。修改 `Rules/Audio/`、配方 Tag 或 RuleResolver 时复核音频计划和音频测试。若将来确实出现大量跨领域覆盖冲突，再评估是否需要通用规则系统。
