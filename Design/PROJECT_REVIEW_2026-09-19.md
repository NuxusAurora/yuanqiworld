# 项目工程审查（2026-09-19）

## 实施状态（同日重构后）

用户已授权实施。下文保留初次审查的证据与当时行号；当前代码已改变，不应再把以下已处理项当作未修复问题。

| 原问题 | 当前处理 |
|---|---|
| 1 URP 生成/动态特效 | 新增材质改用 URP，特效资产显式引用；Player 确认渲染 |
| 2 场景/Animator 覆盖 | 只补缺失场景、原位更新 Animator、保留 GUID/额外状态/颜色；未保存场景写入前拒绝 |
| 3 共享会话 | 正式新游戏重置边界与运行时初始化；测试无 Order 依赖 |
| 4 战斗控制器职责/播放 | HUD、播放、音效配置、验收驱动分离；结果快照、推进门控、退出清理；等待完整结算音效 |
| 5 工程入口/基线 | 明确 Unity/，错误根配置原样归档，建立快照/分支和含源码摘要的构建回执；尚未提交 Git |
| 6 当前文档矛盾 | 当前快照重写，历史归档，不再累积互相矛盾的状态 |
| 7 事件/返回硬编码 | 触发器 ID/目标场景配置，使用已记录来源场景；多事件内容与持久化存档尚未扩展 |
| 8 引用/界面 | 运行时角色与音效已显式配置；UI 预制体、字体随包、原型模型锚点仍待处理 |
| 9 材质所有权 | 缓存并释放独占实例，瞬态特效共享材质；增加场景退出回归 |

最终 Python 11/11、EditMode 22/22、PlayMode 13/13，Windows 构建和真实 Player 流程通过。实际录音匹配四种原始音效，无削波。另修复原型悬空、返回后球体卡住和倒地音效截断。实际图片仍存在原型角色前向/枪口位置与返回方块遮挡，视觉未完全验收。详情与证据见 [本轮工作记录](../WorkLogs/2026-09-19-05-engineering-refactor.md)。

## 结论与范围

当前项目适合做渐进式重构，不需要推倒重写。问题主要在原型脚本向正式制作流程过渡的边界：生成器与渲染标准脱节、生成操作覆盖后续资产编辑、共享会话污染测试，以及配置和状态文档分散。没有依据把这些问题归因于开发者使用的模型版本。

执行前提：用户已明确将开发、建模、验证和整理工作全部交给 AI。下文的“审查”“检查”“验收”均由 AI 执行并记录证据；用户已确认的 v04 外观是当前制作约束，不设置例行人工制作、测试或审批节点。需要新的创作方向决定时，AI 应先完成可供比较的成果，再向用户说明具体取舍。

审查基于当前磁盘状态，包含未提交内容。读取全部 17 个项目 C# 文件（共 1,624 行，含 Editor 和测试）、Unity 包与设置、规则解析器、资产测试及 v04 精修脚本，并只读核对旧项目 Energy/SingleGun 数据和 SkillDefinition。未审查第三方包内部实现，未进行正式模型拓扑/蒙皮/美术验收。

## Effective Rules

- 加载顺序：Rules/RULES.md → 对应的 Development、Battle、World、UI、Models、Audio/RULES.md；各分支分别继承根规则。
- Tags：无。以上规则无键值冲突。
- 生效要求：旧项目只读；保留已确认战斗规则；先保证纵向切片；结算在行动锁定之后；UI 保留合法目标与确认；世界事件进入独立战斗；模型走 Blender→Unity；音频保留来源；技术、运行、玩法和视听验证分开陈述。
- 本轮交付为审查和记录，没有实施运行时代码或资产重构。

## 应优先处理的发现

### 1. 材质生成逻辑仍停留在迁移 URP 之前（P2，代码已确认）

位置：`Unity/Assets/Editor/YuanQi3DSliceScaffold.cs:205–215`，`Unity/Assets/Game/Battle/CombatantPresentation.cs:146–151`。

工程依赖和 GraphicsSettings 已切换到 URP，当前 21 个 Materials 目录材质也已经转换，EditMode 的材质测试通过。但是 `Mat()` 在材质不存在时仍创建 `Shader.Find("Standard")`，枪口特效仍优先查找 `Particles/Standard Unlit`，没有使用明确的 URP 粒子材质。后续删除并重建材质或新增素材时，会重新引入旧管线资源。

建议：生成器直接使用项目的 URP 材质模板；枪口特效使用经验证的粒子 Prefab 和材质引用。增加“生成后验证”以及 Player 实际画面检查。目前测试只检查已保存的 Materials 目录，不能证明运行时动态特效正确。

参考：[Unity 6000.6 材质迁移说明](https://docs.unity.com/en-us/engine/6000.6/manual/materials-and-shaders/materials/upgrade-material)。本轮未进行可见画面复测，不把代码风险写成已观察到的粉色画面。

### 2. 场景重建会覆盖内容，并删除重建 Animator Controller（P2，正式制作前处理）

位置：`Unity/Assets/Editor/YuanQi3DSliceScaffold.cs:58–74, 77–121, 174–199`；`YuanQi3DProjectScaffold.cs:9–58`。

菜单 Build SingleGun Slice Scenes 重新创建并保存三个固定路径场景，同时 `DeleteAsset(controllerPath)` 后创建新的 Animator Controller。这会覆盖 AI 对这些场景/控制器的后续编辑，删除重建资产也会更换 GUID，生成器外部的引用有失效风险。旧 ProjectScaffold 还可以把相同场景覆盖成没有玩法控制器的最早占位版本。

建议：明确生成场景与后续编辑场景的归属；旧脚手架归档；控制器就地更新并保留 GUID；在任何资产写入前检查全部输入资源；正式角色、环境和 UI 使用 Prefab 装配。若保留“重建覆盖”功能，应使其目标和覆盖行为清楚可见。AI 在重建前核对 Git 差异和资源依赖，重建后验证引用与场景行为。

### 3. 共享会话没有测试隔离边界（P2，已独立复现）

位置：`Unity/Assets/Game/World/WorldBattleSession.cs:27–40, 50–81`；`Unity/Assets/Tests/PlayMode/SliceFlowTests.cs:13–20, 82–108`。

`Shared` 永久持有 `completedEvents`。PlayMode TearDown 只清除当前返回状态，没有清除已完成事件；胜利测试完成后，该事件无法再次开始。因此把胜利测试放在需要相同事件的测试之前，或在保留同一会话的条件下复用它，会受到前一次结果影响。现有测试的 Order 把胜利放在最后，未覆盖这个问题。

独立探针直接编译当前 WorldBattleSession.cs，使用 Unity CoreModule，执行胜利、取回返回点和原样 TearDown 清理逻辑，输出：

```text
First Begin: True
Completed after test teardown: True
Second Begin in same session: False
```

这证明会话状态在清理后仍保留；不是声称本轮完整 PlayMode 测试失败，也不意味着正常游戏应当取消胜利去重。

建议：会话由启动入口创建，控制器通过明确引用使用；测试每次使用新的会话。或者先提供限定用于新游戏/测试启动的重置入口，并在测试 Setup/TearDown 中使用。补充不依赖固定测试顺序的验证。

### 4. 战斗控制器职责混合，结果播放缺少明确生命周期（P2，静态发现）

位置：`Unity/Assets/Game/Battle/BattlePrototypeController.cs:35–75, 85–112, 141–191, 197–211`。

同一个控制器负责创建 HUD、加载音效、玩家选择、敌人策略、战斗推进、弹道、返回世界和自动截图。`ConfirmPlayerAction` 启动播放协程后立刻刷新按钮；ShowingResult 即可 Advance，0.24 秒弹道与之后的受击/倒地动画还可能在运行。没有“播放完成/跳过播放”协议，也没有整体取消与清理路径。

建议：保留 SliceBattle，逐步抽出 BattleHud、BattlePresentationPlayer 和场景切换协调。表现层接收结算快照，不在延迟回调中继续查询可变化的 battle.Health；对推进明确选择“等待播放完成”或“跳过并清理”。验收截图逻辑移入专用诊断入口。补充快速连续确认/推进、播放期间退出的测试。

本项没有在本轮做可见交互复现，不能把“允许推进”直接等同于已证明的逻辑结算错误。

### 5. 工程入口和版本控制基线不清晰（当前协作优先级高）

位置：`.gitignore:1–15`；根 `Packages/manifest.json` 与 `Unity/Packages/manifest.json`；`README.md:7`。

磁盘同时存在两套 Unity 目录：根目录有空 Assets、Packages、ProjectSettings、Library、Logs、UserSettings；真正游戏工程在 Unity/。根 manifest 没有游戏工程的 Input System 和 URP 依赖。`.gitignore` 仅忽略 Unity/ 下的缓存，所以根 Library/ 等出现在 Git 未跟踪列表。

审查开始时 Git 只有一次提交 `77d36a0`，有 30 个已跟踪修改条目、100 个未跟踪条目（目录会折叠计数，不等于实际文件数）。已验收音频、渲染迁移、表现资产和实验模型混在同一工作区，当前 Git HEAD 无法重现已验收的磁盘状态。

建议：明确唯一 Unity 项目入口，并让启动/验证脚本校验路径；核实根工程用途后再整理，不能直接删除未知内容。补齐适当忽略规则。由 AI 按主题核对差异、验证并建立可重现提交基线，再开始结构重构；同时明确大体积模型与备份文件的归档方式。本轮未提交、移动或删除既有文件。

### 6. “当前状态”文档含有互相矛盾的事实（P2，已确认）

位置：`HANDOFF.md:1–41` 与其后追加章节；`Design/CURRENT_STATE.md:18–28`。

HANDOFF 开头仍写“无未提交”“没有可玩闭环”，后面又记载切片和验收已完成；CURRENT_STATE 仍写运行时使用生成 WAV，而当前控制器加载旧 MP3。角色 v04 的阶段采用决定也不在 CURRENT_STATE 中。进入项目时，AI 需要读完整历史并判断哪些陈述已过时。

建议：CURRENT_STATE 只维护当前事实；HANDOFF 顶部维护一页当前快照和下一步；WorkLogs 保存历史。不要继续把所有诊断经过复制到多个“当前”文档。保留用户“暂按 v04 推进”的有效决定。

## 随内容扩展进行的重构

### 7. 世界事件和返回场景仍写死为一个切片

位置：`WorldEventTrigger.cs:7–11`，`WorldPrototypeController.cs:14, 91–107`，`BattlePrototypeController.cs:128`。

所有触发器都调用玩家控制器的同一个 EventId；返回场景固定 WorldPrototype，虽然 WorldReturnPoint 保存了 SceneName，但运行时代码未用它选场景。复制第二个事件或新增区域时，会共享完成标记或返回错误区域。

这是已声明的单事件范围内的合理简化。增加第二个事件之前，把 EventId、遭遇配置和战斗场景放在触发器/配置资产上，返回使用保存的来源场景；移动、镜头、事件导航逐步分开。现在不必引入完整存档框架或联机架构。

### 8. UI、角色和音效接线依赖字符串与运行时创建

位置：`BattlePrototypeController.cs:40–69`，`SliceUi.cs:43–80`，`YuanQi3DSliceScaffold.cs:134–170`。

角色通过 GameObject.Find 的名称查找，模型材质按对象名称 Contains 分配，布局和文案写在 C# 中，字体依赖操作系统。改角色层级、做界面适配或换设备时，需要改代码并容易出现静默缺失。

建议：角色及 HUD 制作成 Prefab，必要组件使用序列化引用，并在装配时验证；布局交给锚点/布局组件；音效以一份配置资产统一引用。中文字体的打包与许可在面向其他设备交付前确认。无需仅为四个音效引入 Addressables，也无需仅因 Text 是旧 API 就立即重写整个 UI。

### 9. 材质实例缺少统一所有权和释放

位置：`CombatantPresentation.cs:24–29, 162–187`，`BattlePrototypeController.cs:169–182`。

读取 Renderer.materials / material 会创建实例，代码没有对应 OnDestroy 释放，弹道也临时实例化材质。粒子材质有显式销毁，但角色和弹道没有一致处理。反复访问 materials 还会产生数组分配。本轮没有性能测量，不能声称已发生明显内存增长或帧率下降。

建议：缓存并明确销毁所拥有的材质实例，或针对纯颜色变化评估合适的覆盖方式；结合 URP 的批处理策略选择方案，不机械套用 MaterialPropertyBlock。当前规模不需要先做全项目对象池。

参考：[Unity Renderer.material API](https://docs.unity3d.com/ja/current/ScriptReference/Renderer-material.html)。

## 测试与构建规范

- 优点：SliceBattle 不引用 UnityEngine，校验、锁定和结算分离；核心测试验证锁定后统一结算、能量成本、合法目标与对枪抵消。这一边界值得保留。
- `LegacySingleGunAudioTests.cs:24–34` 检查源码字符串，重命名/抽取配置即可让正确实现失败，字符串存在也不代表音效真实播放。保留导入资源测试，逐步改为检查配置和实际映射行为。
- `UrpMigrationTests` 只覆盖已保存材质；`SingleGunResolutionSpawnsMuzzleParticle` 只验证组件存在，不验证渲染兼容性。补充生成后校验与可见运行验收。
- PlayMode 有未设期限的 WaitUntil（SliceFlowTests.cs:90、103）；失败时可能拖到测试框架超时，建议提供短期限和具体诊断。
- `Tools/Validation/README.md` 仍为 PLACEHOLDER。应提供统一验证入口，正确区分 Python、Unity、Blender 自动检查以及 AI 对可见画面、音频和玩法的运行验收，并为 Player 记录源提交、脏工作区/源码摘要、Unity 版本和构建时间，避免再次靠 EXE 时间戳推断内容版本。
- Blender 当前 v04 是阶段采用基线，尚待绑定前网格、UV、骨架与动作验证。`test_zero_main_character.py` 测的是旧实验生成器，不证明 v04 可用于游戏。后续验收应针对真正采用的文件；本轮不建议重做用户已接受的外观。

## 本轮验证

2026-09-19 对当前 Unity/ 工程执行 Unity 6000.6.0f1 `-batchmode -nographics -runTests`：

| 验证 | 结果 | 证据 |
|---|---|---|
| EditMode | 16/16 通过，进程退出 0 | Generated/Temp/project-audit-2026-09-19/editmode.xml 与 editmode.log |
| PlayMode | 5/5 通过，进程退出 0 | 同目录 playmode.xml 与 playmode.log |
| RuleResolver | 6/6 通过 | `python -m unittest discover -s Tools/RuleResolver -p test_*.py -v` |
| 历史音频生成工具 | 1/1 通过 | `python -m unittest Tools.AudioPipeline.test_build_single_gun_audio -v`；不代表当前 MP3 听感 |
| 会话污染探针 | 确认清理后完成事件仍保留 | 同目录 SessionProbe.cs、session-probe.txt；直接编译现有 WorldBattleSession.cs |
| Unity Assets 元数据 | 未发现缺失 .meta | 对当前 Assets 文件和目录逐项检查 |

探针首次编译缺少 netstandard 引用，补齐后编译成功；第一次输出收集遇到本机编码问题，改为显式 UTF-8 后重新执行成功。所有最终结论依据成功运行的输出。

未运行新的 Windows Player 构建、可见视听验收或 Blender 资产测试。无图形模式测试通过不能证明画面正确。临时证据位于已有忽略规则覆盖的 Generated/Temp/ 中。

## 推荐实施顺序

1. AI 核对唯一工程入口与全部既有改动，按主题验证并建立可重现基线，整理当前状态文档。
2. 修复 URP 生成路径、资产重建覆盖/GUID 问题和测试会话隔离；补行为测试。
3. 拆开战斗 HUD、播放和流程协调，建立播放完成/跳过协议；通过原有规则和快速操作回归。
4. 接入 v04 的正式制作流程；在第二个世界事件/第三种技能进入前引入事件和技能配置。

不建议当前加入 ECS、通用事件总线、依赖注入容器、全量对象池或重建完整旧战斗框架。先消除有证据的边界问题，再按内容增长扩展。
