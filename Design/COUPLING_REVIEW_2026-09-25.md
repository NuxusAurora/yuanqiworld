# 本地代码耦合审查（2026-09-25）

## 结论与范围

存在明显的功能耦合，主要集中在 Unity 的 3D 接入与表现层。已有文件拆分，但新增技能、调整镜头、替换角色或改变战斗入口仍会牵动其他功能。建议分批重构；这次只完成审查，没有修改运行时代码。

基准提交：`2063ace83b314d137fb194b6c6347f95fe1e2529`，审查对象为当前磁盘工作树。盘点 `Unity/Assets` 下 122 个 C# 文件：Game 34、LegacyBattle 53、Editor 5、Tests 30。对程序集与命名空间依赖做全局扫描，重点阅读战斗协调、演出、角色、UI、世界、房间、会话及对应测试；不是对全部文件逐行审计。Blender/Python 工具链不在本次深入审查范围。

以下“高 / 中”表示对独立开发和维护的影响，不表示已经复现运行错误。源码位置按本次基准记录。

## 1. 高：每个技能的演出接入分散在三个核心类

- `Unity/Assets/Game/Battle/BattlePrototypeController.cs:80`：选卡、换卡和取消时逐个枚举 Light、Dark、Lightning、Thunderbolt、Trap、Ice 的预览方法；`:291` 又根据具体技能和人数决定演出路径。
- `Unity/Assets/Game/Battle/CombatantPresentation.cs:34`：持有每种具体特效；`:287` 起分别实现预览、取消、施放包装。该文件共 892 行，同时承担武器挂接、上膛、双刀、动画、受击、材质及特效生命周期。
- `Unity/Assets/Game/Battle/BattlePresentationPlayer.cs:162`、`:215`、`:243`：维护技能白名单，并在两条演出路径分别分派技能；`:459` 等方法包含各技能的飞行与命中时序。

影响：增加一种元素演出，需要同步修改三个核心类及两条播放路径。遗漏某个入口可能导致能选卡却没有演出，或某种人数下行为不同；取消清理也必须同步维护。这里是代码路径风险，本次未复现具体遗漏。

建议：按 SkillId 注册技能表现处理器，让每个处理器拥有预览、播放、取消及自身音效时序。播放器负责并发调度与完成通知，控制器只发选择/播放请求。角色层提供动画、挂点、受击等基础能力。冰冻等持续状态由单独的状态表现组件接收结算快照。保留枪械准备的特殊生命周期和既有统一结算顺序。

验收：已有规则中的新技能增加演出时，只新增处理器与注册项，无需给上述三个类增加技能分支；覆盖双人、多人、取消、格挡、反弹、对空和持续状态。

## 2. 高：UI 和协调层绕过战斗适配器，读取底层引擎状态

- `Unity/Assets/Game/Battle/SliceBattle.cs:68` 暴露整个可变 `BattleController Classic`。
- `Unity/Assets/Game/UI/BattleHud.cs:35` 接收具体 `SliceBattle` 与 `BattleOrbitView`，`:47` 直接读取 `battle.Classic.State.Actions`。
- `Unity/Assets/Game/Battle/BattlePrototypeController.cs:127`、`:131`、`:181`、`:223`、`:355`、`:467` 穿透读取玩家、行动字典、新月槽，或直接调用底层目标校验。

影响：改变引擎内部行动结构或阶段表示，需要同时修改 HUD 和交互控制器；HUD 不能只凭显示数据独立预览。公开 Classic 还允许调用者绕过适配器的 CaptureResults 更新路径；当前列出的生产调用主要是查询，不能据此声称已经发生状态损坏。

建议：适配器提供明确的合法操作查询和命令结果；HUD 接收只读显示快照（回合、角色状态、公开行动、准星及提示），不访问引擎或相机组件。把主流程协调移到装配层，使 UI 与规则之间通过契约交互。

验收：生产 UI 和协调代码不再出现 `.Classic.State`；HUD 能用普通数据构建；行动锁定、神秘变化公开时点和新月选择规则维持原样。

## 3. 高：世界控制器成为房间与战斗的公共镜头/移动库

- `Unity/Assets/Game/Battle/BattleOrbitView.cs:67` 读取 WorldBattleSession，并在 `:68`、`:185`、`:197`、`:231`、`:234` 使用 WorldPrototypeController 的默认值、旋转、缩放和相机偏移。
- `Unity/Assets/Game/Bootstrap/MainRoomModeController.cs:55`、`:250`、`:256`、`:258`、`:292` 使用同一个世界控制器的镜头、移动与跳跃参数。
- `Unity/Assets/Game/World/WorldPrototypeController.cs:212` 的灵敏度、俯仰范围，以及 `:216` 的缩放范围均写死；`:219` 的偏移函数还包含世界地面保护。
- `Unity/Assets/Game/Battle/BattleOrbitView.cs:121` 同时负责创建、删除和排列参战角色，播放器的角色表又由它提供。

影响：为了世界探索调整镜头参数，会同时改变房间与战斗镜头。替换战斗镜头时，还必须保留角色生成、席位与生命周期职责。房间和世界各自实现移动更新，公共能力却依赖某个具体场景控制器。

建议：抽出独立镜头计算与按模式配置的参数、角色移动输入/动作能力；将房间边界和世界地面保护留给各自约束。战斗角色表与席位布局独立于相机，由装配层交给相机和播放器。

验收：修改世界镜头配置不改变战斗/房间；换战斗相机不需要修改角色创建或演出；保留现有缩放、跳跃、持枪瞄准和席位回收回归。

## 4. 中：元素施法依赖枪械上膛类，骨骼名称分散

- `Unity/Assets/Game/Battle/LightSkillVfx.cs:190`、`DarkSkillVfx.cs:223`、`LightningSkillVfx.cs:172`、`IceSkillVfx.cs:214`、`TrapSkillVfx.cs:160` 调用 `GunCockPose.Solve`；`TwoHandGunPose.cs:83`、`:105` 也使用该方法。
- `IceSkillVfx.cs:64`、`LightSkillVfx.cs:52`、`DarkSkillVfx.cs:57` 等各自查找 `Arm.L`、`Forearm.L`、`Hand.L` 及右侧对应骨骼；`FrozenFrostVfx.cs:31` 另行查找挂点。
- `CombatantPresentation.cs:72` 还识别两个具体头部网格名称。

影响：上膛类承载了跨技能通用的手臂求解职责。替换骨骼命名或角色结构时，多个技能都要改查找与回退逻辑；修改通用求解方法会影响所有调用者。

建议：把不依赖枪械的两段骨骼求解提为通用动作工具，骨骼映射集中到角色 Rig/挂点组件。特效使用语义引用（左手、右手、头部、枪口），动作与视觉各自保留职责。

验收：用不同节点名称、相同语义映射的测试角色验证施法和持枪；无需修改各技能脚本。不得因抽取改变现有姿态与动画时序。

## 5. 中：房间控制器依赖美术对象名称，并把多个功能绑在同一生命周期

- `Unity/Assets/Game/Bootstrap/MainRoomModeController.cs:143` 用 GameObject.Find 查人物和门，`:167` 起按房间、地板、墙壁名称查 Renderer 计算镜头边界。
- `:145`、`:155` 在门、角色或镜头边界缺失时禁用整个控制器。
- `:227` 当门叶不存在时直接跳过 Update，连角色移动和镜头输入也不执行。

影响：重命名房间美术节点或替换门模型，会使不相关的移动/观察功能一起停用。依赖通过字符串隐藏，Inspector 无法直接查看完整接线。

建议：通过场景绑定组件或 Prefab 序列化引用注入人物、门和边界；拆分移动、镜头边界、门交互/动画、模式入口。编辑器验证缺失引用，尽量把失效限制在相应功能。

验收：只修改对象显示名称不影响功能；门组件失效时仍可移动和转动镜头；保留开门、穿门、战斗返回和镜头不穿墙测试。

## 6. 中：SliceBattle 同时绑定资源加载、AI 策略和固定内容规模

- `Unity/Assets/Game/Battle/SliceBattle.cs:55` 的唯一构造路径调用 Resources.Load，要求恰好 43 个技能、34 条规则。
- `:88`、`:109`、`:198` 在内部创建并选择 DuelAiPolicy、AiPracticeSession 或双人固定元气行为。
- `Unity/Assets/Game/Battle/BattleSkillCatalog.cs:33` 另行从 JSON 加载卡牌，并再次要求 43 张；`:44` 与 `Unity/Assets/Game/UI/HolographicBattleMenu.cs:83` 分别维护集合和特殊目录排布。

影响：独立验证适配器必须先装载整套 Unity Resources；更换 AI 或扩展内容，要修改会话核心和多处目录代码。固定数量检查是当前迁移快照的保护，不应直接删掉以“修复”耦合。

建议：由资源装配入口保留完整性检查，并向会话注入 ISkillCatalog、规则集和电脑行动策略。卡片保留自己的展示元数据，规则数值和合法性以引擎为准；目录排布使用单一展示配置。

验收：能注入小型内存技能集与确定性 AI 测试适配器；正式资源入口继续验证已确认的 43/34 快照；无需加载场景即可验证会话行为。

## 7. 中：战斗入口与返回由多个全局会话和场景字符串共同决定

- `Unity/Assets/Game/World/WorldBattleSession.cs:33` 是全局 Shared，同时保存世界事件、返回位置和镜头状态。
- `Unity/Assets/Game/Battle/DuelModeSession.cs:6` 是另一个全局静态会话，保存 Active 和 Seed。
- `Unity/Assets/Game/Battle/BattlePrototypeController.cs:53` 根据这两者决定初始化，`:423` 决定模式分支、结果写回、返回场景和退出清理。
- `Unity/Assets/Game/Bootstrap/MainRoomModeController.cs:329` 则负责设置 DuelModeSession 并加载 BattlePrototype。

影响：战斗如何开始与返回，依赖其他场景预先写入的全局状态。增加入口、重赛或独立测试时，必须知道这套隐含调用顺序；新增模式也容易继续扩大控制器分支。WorldBattleSession 已有新游戏重置和返回消费机制，不能说完全没有生命周期管理。

建议：用显式战斗请求携带模式、种子、参战配置及返回上下文；流程协调器负责切场景、提交结果和失败恢复，战斗模块只接收请求并输出结果。镜头恢复数据作为明确上下文传递，避免相机主动读取世界进度。

验收：独立构造两个会话互不影响；覆盖世界进入、房间进入、重赛、提前退出、加载失败与结果只消费一次。

## 编译边界与已具备的基础

`Unity/Assets/Game/YuanQi3D.Slice.asmdef` 将上述全部 34 个 Game 脚本放在同一程序集。按 using 声明扫描并人工核对具体引用，存在以下源码依赖：

```text
Battle → UI     （BattlePrototypeController → HUD / Menu）
UI → Battle     （HUD → SliceBattle / BattleOrbitView；Menu → Catalog）
Battle → World  （BattleOrbitView → WorldPrototypeController / Session）
World → Battle  （WorldPrototypeController → HeadLookPose）
```

这是命名空间/功能层面的双向依赖，不是 asmdef 之间的循环引用。直接按现有文件夹拆程序集，会先遇到这些边界问题；应先迁移公共能力、契约和装配职责，再用 asmdef 限制引用方向。

值得保留的基础：LegacyBattle 有独立的 `YuanQi.Battle` 程序集，源码扫描未发现反向引用 YuanQi3D；`BattleController.cs:21` 已接收 ISkillCatalog 与 PropertyRuleSet；`BattleResolver.cs:21` 使用 IResolutionStage 串联八个阶段。固定阶段顺序符合统一结算要求，不应仅为减少依赖而拆散。该程序集仍包含 ScriptableObject 资源类型，不能称为完全脱离 Unity。

## 建议的实施顺序与完成标准

1. 抽出镜头计算/配置、通用手臂求解和角色挂点，先去掉具体功能对其他控制器的工具性依赖。保持 Unity 组件 GUID 和现有资源引用可迁移。
2. 把角色表/席位从相机移出，建立技能表现注册入口，先迁移一个技能验证完整生命周期，再逐个迁移其余技能；同步保留双人与多人行为。
3. 引入只读战斗显示快照和查询接口，消除 UI/控制器穿透 Classic；把资源与 AI 组装移到入口。
4. 独立场景流程和房间绑定组件，显式传递战斗上下文；最后拆分程序集，约束 UI、表现、世界只能依赖所需契约/公共能力，装配层负责接线。

总体标准：新增某个功能的实现，通常只修改该功能目录及一处显式注册/配置；调整其配置不隐式改变其他模式；公共能力不引用具体功能控制器；模块可以用最小输入独立验证。跨功能协调仍然需要，但应集中、可见，且只依赖必要契约。无需给每个小类增加接口，也无需引入全局事件总线或大型 DI 框架。

后续实际重构需按 RUNBOOK 通过队列运行受影响测试，覆盖锁定与统一结算、技能效果与音效时点、相机/移动、会话返回；构建后进行可见 Player 验证。本次只做静态审查与文档核对，没有运行 Unity 测试/构建，不使用历史通过数量证明当前工作树正确。
