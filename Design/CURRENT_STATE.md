# 当前状态（2026-09-19）

## 工程与玩法

- [IMPLEMENTED] 唯一 Unity 入口为 `Unity/`，Unity 6000.6.0f1、URP 17.6.0、Input System 1.20.0。根目录误建配置已原样归档。
- [IMPLEMENTED] Bootstrap → 第三人称世界 → 事件触发 → 单枪战斗 → 胜利/放弃返回。胜利事件在当前内存会话去重；从启动页进入新游戏会重置会话。尚无持久化存档。
- [IMPLEMENTED] `SliceBattle` 规则保持：生命 1、初始元气 0；元气增加 1；单枪消耗 1、伤害 1；双方锁定后统一结算，保留合法目标、抵消和对空。本轮未改核心文件。
- [IMPLEMENTED] 触发器配置事件 ID/战斗场景，返回使用保存的来源场景。中途返回后离开触发区才可再次触发。修正胶囊中心导致的悬空、装饰球碰撞导致的卡住。

## 代码与工具

- [IMPLEMENTED] 协调控制器、BattleHud、BattlePresentationPlayer、BattleAudioLibrary 已分离。角色/特效序列化引用，音效关联原始四个 MP3。独立 1911 外形武器 Prefab 在角色 `WeaponSocket` 下实例化，枪口位置由武器自身 `MuzzleAnchor` 提供。
- [IMPLEMENTED] 结算播放期间禁止重复确认和推进，等待动画与完整结算音效。退出取消协程/音效/特效；独占材质和输入实例按生命周期释放。
- [IMPLEMENTED] 生成器只补缺失场景，保留已有场景、Animator GUID/额外状态、材质颜色，新增材质使用 URP；写入前拒绝未保存场景。显式迁移单独配置现有场景。
- [IMPLEMENTED] `Tools/Validation/validate.py all` 完成配置、Python/Unity 测试、Windows 构建；独立日志目录、超时、XML 检查、源码摘要回执。验收驱动仅在 `-acceptanceCapture` 启用。

## 最新验证

- 本轮 Python 套件通过、Blender 角色/武器测试通过；EditMode 24/24；PlayMode 16/16；Windows 构建成功。测试与构建日志：`Generated/Validation/20260919T124641208277Z/`；产物：`Builds/SingleGunSlice.exe`、`Builds/build-receipt.json`。重复配置时保留自定义武器材质的测试也已通过。
- 实际 Player 完成完整流程、退出 0，六张截图与 PASS 日志：`Generated/Acceptance/1911-longslide-20260919-04/`。已检查画面：原型双方朝向正确，枪口特效位于持枪高度，返回点不再有实心方块遮挡；手枪在当前远镜头中较小、枪口粒子偏亮，不标记为最终美术验收通过。
- 上轮系统音频录制 13.3 秒、无削波；四个原始音效与录音相关系数为 0.83–0.96，见 `Generated/Acceptance/refactor-20260919-audio-fixed/`。本轮未改音源，未重新录制系统音频。
- 未发现缺失 .meta 或重复 GUID。核心规则、原始 MP3、Blender 资产摘要与重构前一致。

## 资产与后续

- [PLACEHOLDER] Unity 仍使用 SingleGunFighter 原型角色、原型场景和程序化 HUD；字体依赖系统。当前只有一组事件与元气/单枪技能。原型角色 FBX 已移除内嵌步枪，手枪作为可复用的独立资产保存在 `Blender/Weapons/SingleGun.blend` 和 `Unity/Assets/Art/Weapons/SingleGunWeapon.prefab`。枪体参考 1911 外形，按用户要求前段稍加长；预览为 `Blender/Weapons/SingleGun-preview.png`。
- [ADOPTED] 用户阶段采用 `Blender/Characters/ZeroReferenceSculpt_v04.blend` 造型，预览 `Blender/Characters/Zero_v04_review.png`。本次未改 Blender 资产，不回退或擅自重新设计。
- [PENDING] v04 绑定前网格整理、UV/材质、骨架蒙皮、持枪动画、Unity 接入。接入时为 v04 配置 `WeaponSocket`，复用独立手枪并验证枪口、姿态及镜头表现。
- [REFERENCE] 旧项目 `D:\Code\codex\codex-work\元气` 只读，依据见 `Reference/OLD_PROJECT.md`。

开发、建模、检查和验收由 AI 执行。当前续接入口为 HANDOFF，历史快照保存在 WorkLogs/History。
