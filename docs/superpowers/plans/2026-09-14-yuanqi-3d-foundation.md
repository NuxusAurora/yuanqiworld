# 《元气》3D 第一轮开工实施计划

**目标：** 建立独立的新工程、可执行的 YHRS 最小规则解析器，以及首个 3D 纵向切片的明确实施边界。

**架构：** 旧 Unity 工程保持只读。新项目将设计与规则文档、规则 CLI、Unity 工程和资产生产入口分开。首轮 Unity 场景仅为结构占位；玩法结算迁移留给纵向切片实施。

**技术：** Unity 6000.6.0f1、Python 3 标准库、PowerShell；Blender 仅检查可用性。

## 全局约束

- 旧项目路径 `D:\Code\codex\codex-work\元气`，只读。
- 新项目路径 `D:\Code\codex\codex-work\yuanqiworld\YuanQi_3D`。
- 不改变已确认的战斗规则与剧情；未确认内容标记 `[UNKNOWN]` 或 `[INFERRED]`。
- 第一轮只创建基础设施和场景入口，不声称完成可玩纵向切片。

## 工作项

### 1. 参考边界和事实盘点

- 读取旧项目的 `BattleController`、`BattleResolver`、技能定义、第一章内容、冒险存档和 UI 入口。
- 记录旧仓库 HEAD 与工作区状态，并在末尾复查，确认本轮没有改变旧目录。
- 产出 `Reference/OLD_PROJECT.md`、`Reference/MigrationMap/PHASE_01.md` 和 `Design/CURRENT_STATE.md`，逐项给出旧代码证据与迁移分类。

### 2. 新项目文档和 YHRS 基线

- 创建总指令规定的目录、根 `AGENTS.md`、`Rules/RULES.md`、设计文档及各领域 `RULES.md`。
- 在根规则中定义路径继承、Tag 补充、显式 Override、冲突报告及 Effective Rules 输出格式。
- 为 RuleResolver 开发与 Unity 工程初始化分别生成 Effective Rules 记录。

### 3. RuleResolver CLI（先测试）

- 测试：临时规则树中逐级加载根到目标路径的规则；手工 Tag 的普通补充与 `Override:`；重复键冲突报告；目标路径越界或 Tag 文件缺失时失败。
- 先运行测试确认因实现缺失而失败，再实现 `Tools/RuleResolver/rule_resolver.py`。
- 运行 Python 单元测试及 CLI 示例，检查输出加载顺序、有效规则和冲突。

### 4. Unity 独立工程

- 使用本机 Unity `-createProject` 在 `Unity/` 创建新 3D 工程，不复制旧工程。
- 用编辑器脚本创建 `Bootstrap`、`WorldPrototype`、`BattlePrototype` 三个场景。`Bootstrap` 仅设为启动场景；两个原型场景仅布置最小可辨识的 3D 几何体、相机和灯光。
- 执行 Unity batchmode 导入/编译检查，并检查三个场景文件和 Editor 日志。

### 5. 纵向切片计划和交接

- 写 `Design/VERTICAL_SLICE_01.md`，明确世界移动、触发、进入战斗、旧技能行动、结算、返回世界的实现与验收步骤。
- 更新 `HANDOFF.md`，记录本轮验证和未完成项；复核生成文件、旧目录状态与首轮完成标准。
