# 功能解耦实施进度

目标：落实 COUPLING_REVIEW_2026-09-25.md 中的七类边界改进，保持已确认玩法、动作与音效时点。由主 Agent 执行；已有地形和资源工作不纳入提交。

- [x] 公共镜头配置、移动计算、手臂求解与角色挂点独立。
- [x] 参战角色/席位与相机分离；技能预览、播放和取消通过处理器注册。
- [x] HUD 使用只读快照；协调代码不访问 Classic.State；资源与 AI 支持注入。
- [x] 房间场景绑定、门与移动解开；战斗入口/返回使用显式上下文与导航服务。
- [x] 划分无环程序集，增加边界与行为回归。
- [x] Unity 队列测试、构建、可见 Player 验证，审查差异、更新交接与本地提交。

实施约束：保持迁移文件的 Unity GUID；固定 43 技能/34 规则检查保留在正式资源入口；公共工具不反向引用具体功能；不通过全局事件总线替代显式依赖；每个步骤的实际结果完成后更新。

## 最终模块边界

`YuanQi3D.Slice` 负责 Bootstrap/Flow/Diagnostics 组合。新增 Common、Sessions、Audio、Battle、UI、World 六个程序集；含 Legacy/Editor/Tests 的 11 个程序集内部引用无环，编译和边界回归均通过。World 不再引用战斗模块，UI 不再引用战斗控制器，Battle 不再引用 UI、World 或 Sessions。

- Common：独立镜头配置、移动数学、房间移动、双骨骼求解、角色挂点、抬头姿态与基础 UI 工具。
- Battle：`BattleRoster` 管席位及克隆生命周期；相机消费角色表。六种元素表现通过 `SkillPresentationRegistry` 创建独立处理器，统一预览、取消、播放、LateUpdate 姿态更新。
- UI/Flow：HUD 只接收不可变 `BattleHudSnapshot`，组合层生成文本；`Classic` 收紧为内部成员，仅测试友元访问。会话提供明确查询与诊断入口。
- BattleResources/IBattleComputer：正式 Resources 校验集中在工厂；`SliceBattle` 可以注入内存技能目录、规则和电脑策略。
- Sessions：独立可构造 `GameSession`、不可变 `BattleRequest`、可替换 `ISceneTransition`，导航负责失败回滚和返回消费。旧两个静态 API 是兼容门面，不再各自持有全局状态。
- 房间：MainRoom 场景保存显式绑定，门组件独立更新，移动服务不依赖门存在；原有名称解析仅用于显式 Editor 迁移。

## 验证证据

- 队列 #102：房间绑定迁移成功（#101 编译暴露遗漏的六个 LateUpdate 字段，已改为统一姿态入口）。
- 队列 #103：`Generated/Validation/20260925T100219445924Z/`，EditMode 166/166、PlayMode 109/109；新增 12 项用例覆盖边界、注入、会话隔离/失败回滚、取消、镜头销毁与房间缺门。
- 队列 #105：恢复任务开始时的 Animator 字节后构建成功；五条可见 Player 验收位于 `Generated/Acceptance/decoupling-20260925-{door,respawn-02,ice,trap,world}/`，全部退出 0，各自 PASS。
- 已查看开门、返回复活、寒冰飞行、陷阱暗射线反弹、世界单枪战斗画面，并检查上述日志无异常。首次 respawn 调用漏传 `-acceptanceCapture`，未产出结果，停止该任务 Player 后用新目录重跑；不计为通过。
- 最后仅清除 HUD 工厂一行尾随空格，队列 #106 再构建成功：`Generated/Validation/20260925T101140635298Z/`。测试与画面验收的运行时代码语义相同；最终构建回执按内容摘要复核。
- Animator 与 EditorBuildSettings 保持任务开始前已有改动，地形和港口桥等工作不纳入提交。未改玩法规则、音频资源。

## 保留边界与后续扩展约定

解耦不等于所有类都无依赖。组合层仍协调输入、目标、结算和场景；枪械/双刀共用表现仍在 BattlePresentationPlayer，六种元素已分离。UI 菜单分类和音效选择仍是 UI 内部逻辑；没有把这次工作扩为卡牌配置系统重写。CharacterRig 保留现有模型名称回退，枪械手指及部分外观定位仍使用现有模型约定，未来更换骨架时再补对应显式挂点。场景名集中在导航默认入口，Shared 仅作为运行入口，业务测试使用独立会话。正式资源的 43/34 完整性检查有意保留，不限制注入测试目录。

新元素表现应新增处理器并在 Registry 注册；新 UI 信息先加只读查询/快照；新入口通过导航服务传入上下文。不要重新在跨功能控制器间添加反向调用。真人手感与音色评审未由自动化验收替代。
