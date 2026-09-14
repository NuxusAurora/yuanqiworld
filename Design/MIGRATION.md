# 旧系统迁移边界

分类定义：`PORT` 尽量保留逻辑；`ADAPT` 为新边界改接线；`REPLACE` 用新实现替代旧表现；`REFERENCE` 仅查阅；`REMOVE` 有明确理由不再使用；`UNKNOWN` 尚待调查。具体证据见 `Reference/MigrationMap/PHASE_01.md`。

| 旧系统 | 当前判断 | 原因与边界 |
|---|---|---|
| `BattleController`、`BattleResolver` 与结算阶段 | PORT / ADAPT | 保留确认、锁定和统一结算；改造新工程组装与 3D 事件接线，先用旧测试验证一致性。 |
| `SkillDefinition`、技能资产及性质规则资产 | PORT / ADAPT | 数值和规则不重设计；核对 Unity 序列化、引用与资源 GUID 后迁入。 |
| `ChapterOneContent`、遭遇配置与叙事文本 | REFERENCE / ADAPT | 用于 3D 世界事件建模；只迁已实现且已确认的内容。 |
| `AdventureProgress`、检查点、文件存档 | ADAPT | 复用不变量与奖励幂等思想；新世界位置与战斗返回状态需新存档边界。旧存档兼容未决定。 |
| 旧 IMGUI 地图和战斗 UI | REPLACE | 新 3D 探索与战斗需要新的交互与布局，但保持合法目标及锁定语义。 |
| 旧 2D 卡牌演出、贴图和相机特效 | REPLACE / REFERENCE | 参考节拍、反馈层级和声音来源，不把 2D 表现当作最终 3D 资产。 |
| 旧联网运行时 | REFERENCE | 第一阶段纵向切片不含联机，后续单独设计。 |
| 元贡车队及其后未实现内容 | UNKNOWN | 设计稿不是可迁移的已实现代码。 |

本轮不执行旧代码复制。实际 `PORT` 前需逐项梳理依赖、资产 GUID、旧测试和许可证。
