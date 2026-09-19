# 当前状态（2026-09-19）

## 工程与玩法

- [IMPLEMENTED] 唯一 Unity 入口为 `Unity/`，Unity 6000.6.0f1、URP 17.6.0、Input System 1.20.0。根目录误建配置已原样归档。
- [IMPLEMENTED] Bootstrap → 第三人称世界 → 事件触发 → 单枪战斗 → 胜利/放弃返回。胜利事件在当前内存会话去重；从启动页进入新游戏会重置会话。尚无持久化存档。
- [IMPLEMENTED] `SliceBattle` 规则保持：生命 1、初始元气 0；元气增加 1；单枪消耗 1、伤害 1；双方锁定后统一结算，保留合法目标、抵消和对空。本轮未改核心文件。
- [IMPLEMENTED] 触发器配置事件 ID/战斗场景，返回使用保存的来源场景。中途返回后离开触发区才可再次触发。修正胶囊中心导致的悬空、装饰球碰撞导致的卡住。

## 代码与工具

- [IMPLEMENTED] 协调控制器、BattleHud、BattlePresentationPlayer、BattleAudioLibrary 已分离。角色/特效序列化引用，音效关联原始四个 MP3。
- [IMPLEMENTED] 结算播放期间禁止重复确认和推进，等待动画与完整结算音效。退出取消协程/音效/特效；独占材质和输入实例按生命周期释放。
- [IMPLEMENTED] 生成器只补缺失场景，保留已有场景、Animator GUID/额外状态、材质颜色，新增材质使用 URP；写入前拒绝未保存场景。显式迁移单独配置现有场景。
- [IMPLEMENTED] `Tools/Validation/validate.py all` 完成配置、Python/Unity 测试、Windows 构建；独立日志目录、超时、XML 检查、源码摘要回执。验收驱动仅在 `-acceptanceCapture` 启用。

## 最新验证

- Python 11/11（规则 6、验证工具 4、历史音频工具 1）；EditMode 22/22；PlayMode 13/13；Windows 构建成功。
- 日志：`Generated/Validation/20260919T113941121462Z/`；产物：`Builds/SingleGunSlice.exe`；来源：`Builds/build-receipt.json`。
- 实际 Player 完成完整流程，退出 0，生成六张图片与 PASS 记录。系统音频录制 13.3 秒，无削波；四个原始音效与录音相关系数为 0.83–0.96。证据：`Generated/Acceptance/refactor-20260919-audio-fixed/`。
- 已检查实际画面：UI、战斗、倒地、返回可运行，无粉色缺失材质；原型模型朝向/枪口位置与返回方块遮挡仍不合格，不标记为美术验收通过。
- 未发现缺失 .meta 或重复 GUID。核心规则、原始 MP3、Blender 资产摘要与重构前一致。

## 资产与后续

- [PLACEHOLDER] Unity 仍使用 SingleGunFighter 原型角色、原型场景和程序化 HUD；字体依赖系统。当前只有一组事件与元气/单枪技能。
- [ADOPTED] 用户阶段采用 `Blender/Characters/ZeroReferenceSculpt_v04.blend` 造型，预览 `Blender/Characters/Zero_v04_review.png`。本次未改 Blender 资产，不回退或擅自重新设计。
- [PENDING] v04 绑定前网格整理、UV/材质、骨架蒙皮、动画、Unity 接入。接入时必须验证模型前向、武器/枪口锚点；事件标记需避免遮挡角色。
- [REFERENCE] 旧项目 `D:\Code\codex\codex-work\元气` 只读，依据见 `Reference/OLD_PROJECT.md`。

开发、建模、检查和验收由 AI 执行。当前续接入口为 HANDOFF，历史快照保存在 WorkLogs/History。
