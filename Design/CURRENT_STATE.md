# 当前状态（2026-09-27）

## 最新：海滩冒险即时战斗与原地回合

- [IMPLEMENTED] 正式冒险接入共享生命/当前元气、有限恢复储备、世界枪刀、死神之眼、守卫追击射击、小船补给；V 环视收集画面中无遮挡敌人，冻结世界并使用既有单机回合，不换场景或重排站位。回合不使用实体弹药/刀或恢复储备。
- [IMPLEMENTED] 死亡重置海滩，B 返回房间再进入保留资源与敌人状态。Adventure 独立程序集，通过 Flow 组合层接入 World/Battle/UI；HUD 读取资源快照，程序集依赖无环。
- [VERIFIED] 完整 EditMode 179/179、PlayMode 119/119；Windows 构建和实际 Player 验收通过，关键截图已查看。具体证据、操作和剩余边界见 HANDOFF、RUNBOOK 首节及 `Design/ADVENTURE_COMBAT_2026-09-28.md`。
- [LIMIT] 暂无跨程序存档；正式场景一名守卫。实机使用位置夹具验收战斗，不代表完整路线/真人手感或音色已评估。既有音频工具时长断言仍有 1 项失败。

## 最新：复活声音与非战斗跳跃

- [IMPLEMENTED] 首次进入主房间及战斗返回时，复活光环同步播放仓库脚本合成的短促上升音。主房间与 `WorldPrototype` 可用空格或手柄南键跳跃，空中不能再次起跳，落地后可重跳；战斗输入不接入跳跃。
- [VERIFIED] Unity 队列 `#87`：EditMode 157/157、PlayMode 96/96；`#88`：Windows Player 构建成功。可见 Player `Generated/Acceptance/respawn-jump-20260923-01/` 返回 `RESPAWN_PASS`，两条复活路径的音源均处于播放状态。真人试听和跳跃视觉手感尚待复查。

## 最新：陷阱空间裂口与反杀表现

- [IMPLEMENTED] 选中陷阱时出现轻微空间裂纹与黑色波动；结算时双掌水平、上下拉开并弯曲指尖，人物前方展开大型黑暗裂口。旧版规则判定陷阱反杀黑暗时，来袭射线在裂口折返；反杀单枪时，来袭子弹从裂口飞回枪手。双人与三人练习均显示对应返程表现；伤害、元气及目标规则未改。
- [VERIFIED] 队列 `#71`：EditMode 155/155、PlayMode 94/94；`#73`：Windows Player 构建成功。可见 Player `Generated/Acceptance/trap-vfx-20260923-04/` 退出 0，`TRAP_VFX_PASS`，已查看选中微裂、展开裂口、暗射线及子弹返程截图。真人操作节奏仍可复查。

## 最新：闪电选中与投掷特效

- [IMPLEMENTED] 选中闪电时双手冒雷光并汇聚成右手闪电；指定人物目标时右手蓄势投出雷枪，雷枪直线飞向目标。对空只蓄雷并消散，不投掷。双人及多人结算共用此表现；旧版规则、消耗、伤害和音效未改。
- [VERIFIED] 排队任务 `#51`：EditMode 155/155、PlayMode 85/85；`#52`：Windows Player 构建成功。可见 Player `Generated/Acceptance/lightning-vfx-20260923-02/` 退出 0，`LIGHTNING_VFX_PASS`，已查看汇聚、蓄势、飞行与对空截图。真人操作手感仍可在正式对战中复查。

## 最新：仅显示当前可用的招式

- [IMPLEMENTED] 战斗菜单按当前席位和回合过滤元气不足、局数库存未刷新、未解锁、骑士之拳阶段不符或没有合法目标的招式；空的大类和集合隐藏，可见卡牌数字槽位连续。第一局仅显示基础、特殊两类，获得元气或进入后续局数时重新计算。
- [IMPLEMENTED] 神秘变化与新月槽阶段只显示允许且已解锁的元素，沿用附加选择的独立规则，不按普通招式的元气与库存过滤。
- [VERIFIED] 排队任务 `#47`：EditMode 155/155、PlayMode 82/82；`#48`：Windows Player 构建成功。可见 Player `Generated/Acceptance/available-cards-20260923-01/` 退出 0，`CARD_CATALOG_PASS`；已查看第一局分类和物理、元素、枪械、高级元素、特殊截图。

## 最新：全息卡牌集合与元素细分

- [IMPLEMENTED] 物理目录显示枪械（单枪至六枪）、龙势（五种龙爪）集合及独立招式；元素目录显示初级元素（光明、黑暗、陷阱）、高级元素（霹雳、寒冰、烈焰、镜像、神秘）集合及独立闪电。集合卡不显示元气数值，点入后才显示具体招式。血剑移到特殊，卡面说明为“击杀初级和高级元素。”；旧版结算规则未改。
- [IMPLEMENTED] 普通对战目录仍为 36 张具体招式：基础 7、物理 15、元素 9、特殊 5。`Q` 在具体招式、集合、分类间逐级返回。分类与交互见 `Design/HolographicBattle.md`。

## 最新：Quaternius 30 fps 主角动作

- [IMPLEMENTED] 免费 CC0 Standard 动作已重定向到 Zero 的 52 骨游戏派生模型；九段动作覆盖待机、走跑、持枪走跑、开火、受击和倒地。原有 Charge/GunDraw 按 30 fps 重定时，枪械挂点和骨名稳定。
- [IMPLEMENTED] 仅移除角色 DoubleBlade 专用动画；双刀技能与卡牌保留，改用 Charge 演出。Unity 导入区间同步更新，旧 24 帧截断已消除。
- [VERIFIED] Blender 完整生成和 FBX 往返检查通过；Unity EditMode 153/153、PlayMode 68/68 与 Windows Player 构建通过。两轮可见 Player 走跑与武器验收均 PASS；证据见 `WorkLogs/2026-09-22-20-quaternius-30fps-animation.md`。

## 最新：战斗目标锁定与确认输入

- [IMPLEMENTED] Tab 收展保留当前选定招式；Q 返回上一级。锁定人物时 Q 先取消目标并保留招式，右键仅在准星仍指向同一锁定人物时确认；详情卡不再确认人物目标。
- [IMPLEMENTED] 选择目标时相机和头部随鼠标水平/俯仰转动；锁定后两者冻结，Q 取消或完整行动结束后恢复。对空/自身目标可直接右键确认，多枪在分配完成后锁定最后目标。
- [VERIFIED] 最终 Unity EditMode 141/141、PlayMode 59/59；主程序与直接战斗预览版构建成功。可见 Player `Generated/Acceptance/target-controls-20260921-02/` PASS，并检查详情卡、卡片选择与目标锁定截图。虚拟输入不代替用户真人手感体验。

## 最新：短步走路 / Shift 跑步 / 无披风

- [IMPLEMENTED] 普通步行 0.8 m/s、0.8 m 循环，降低抬脚、重心起伏及摆臂幅度；按住任一 Shift 加移动键以 3 m/s 跑步，松开回走，单独 Shift 不移动。Run/ArmedRun 有前倾、弯肘、短暂腾空，按实际速度播放。
- [IMPLEMENTED] 游戏模型移除披风及附属边缘和九根披风骨，保留 52 骨关节、握枪及头部跟随；源雕塑未改。下面 7 骨和披风待办是历史记录，不代表当前资产。
- [VERIFIED] Blender 步态/完整资产检查、Unity EditMode 135/135、PlayMode 41/41，主/预览构建成功。可见程序 `Generated/Acceptance/relaxed-run-20260920-01/` PASS，已检查世界跑步及连续 Walk/Run 全身画面。交接见 HANDOFF 与本日 10 号 WorkLog。
- [PENDING] 用户实际体验反馈；运行时地形脚 IK 尚未制作，坡面/台阶/急转及短暂混合可能脚滑。

## 最新：角色 v06 高细节重建

- [IMPLEMENTED] 新源模型 `ZeroHighDetail_v06.blend`：286,504 三角面，面部起伏、眼睑、曲面发束、带厚度的披风与围领、衣物褶皱、缝线、指节和鞋底；保留 v04/v05。生成器和八张实际渲染位于 `Tools/BlenderAutomation/`、`Blender/Characters/`。
- [IMPLEMENTED] 9 组 1K BaseColor / Normal 贴图、网格 UV、Z06 URP 材质；游戏派生模型使用原稳定 Blend/FBX/Prefab 路径和 GUID，保留 Walk、战斗动作及头部上下/左右转动。
- [FIXED] 手掌朝前时拇指位于外侧，四指排序、指甲/护片所在手背及掌侧褶线同步校正。旧底稿内向闭合面在源网格纠正，游戏网格显式三角化，避免 Unity 丢弃鞋头多边形。
- [VERIFIED] Blender 最终 FBX 往返、闭合面朝向、手部解剖方向及动作检查通过。Unity EditMode 131/131、PlayMode 39/39、两个程序构建成功并与当前源码摘要一致；证据 `Generated/Validation/20260920T100134237290Z/`。最终可见验收 `Generated/Acceptance/zero-high-20260920-02/` PASS，已检查中立/抬头/低头、Idle/Fire 和返回画面；固定近景与验收补光不代表正式打光或人工输入验收。
- [PENDING] 仍使用 7 骨分件刚性绑定；布料动态、精细握枪、表情绑定和 LOD 待制作。Fire 抬臂时仍有袖子与披风穿插。高细节不等于与四视图成稿完全一致，发型、神态与剪裁仍可继续精修。见 `WorkLogs/2026-09-20-06-zero-high-detail.md`。

## 前轮：角色 v05 与头部俯仰

- [IMPLEMENTED] 对照四视图精修发束、眉眼下颌、围领、披风折面和背部叠层；新增 `ZeroReferenceSculpt_v05.blend`，保留 v04。游戏使用稳定命名的 `ZeroV04Game.blend` / FBX，由生成器读取 v05。
- [IMPLEMENTED] 世界与战斗的头部随鼠标平滑抬头/低头（25°/35°）、左右转动（±65°），按角色轴转换到 FBX 骨骼，身体朝向不受头部控制影响。
- [FIXED] 鼻子、虹膜、瞳孔、唇线和头皮原有内向面在 Unity 中被剔除，现已在 v05 源网格纠正。
- [VERIFIED] Blender 朝向及 FBX 往返测试通过；Unity EditMode 130/130、PlayMode 39/39，主程序及直接战斗版构建成功。最终可见验收 `Generated/Acceptance/zero-head-20260920-02/` 通过，近景已检查；使用固定镜头和验收专用补光，不代表正式打光验收。
- [PENDING] 距离四视图成稿仍有发型自然度、脸部神态、服装纹理和精细绑定差距；见最新 HANDOFF 与 `WorkLogs/2026-09-20-05-zero-refinement-head-pitch.md`。

## 前序：旧版经典战斗规则接入

- [IMPLEMENTED] 旧项目当前磁盘快照的战斗核心、AI、43 个技能资源及 34 条性质规则已复制到独立 `YuanQi.Battle` 程序集。`SliceBattle` 接入旧控制器，卡片可执行真实的资源、目标、回合、状态及结算规则。来源、唯一代码差异和验证入口见 `Reference/BATTLE_RULES_PORT.md`。
- [IMPLEMENTED] 本地单人操作玩家 1。双人世界遭遇沿用教学型电脑每局元气；F6 在首局行动前选择 3–6 人单人练习，电脑使用旧 AI，所有行动统一结算。多枪逐发分配目标；神秘进入二次元素选择；G 使用新月槽。没有本地双人轮流操作或线上联机。
- [IMPLEMENTED] 结果和全部席位的生命、元气、冰冻状态显示在 HUD。本轮没有新增音效/视觉特效；除原有元气/单枪演出外，技能用文字及数值反馈。
- [VERIFIED] 旧版六份规则测试与新项目测试在本工程通过：EditMode 128/128、PlayMode 31/31，Windows Player 构建成功（`Generated/Validation/20260920T071318481438Z/`）。可见 Player 验收 `Generated/Acceptance/classic-rules-20260920-02/` 为 PASS；构建源码摘要与当前 Unity 源文件一致。

## 前序：全息卡片呈现

- [IMPLEMENTED] 战斗采用大世界同款第三人称鼠标视角，保存进战前的角度和缩放；人物圆周等分站位，面向中心。
- [HISTORICAL] 初版全息卡导入完整 43 张旧版招式卡，支持数字快捷键、转头瞄准点击、分层返回和目标锁定；当时把冒险专属卡也放进了普通对战目录。当前目录及分类以上方最新记录和 `Design/HolographicBattle.md` 为准。
- [HISTORICAL] 上一轮其他招式和多人站位是占位预览；本轮已接入规则和单人对电脑结算。
- [VERIFIED] Unity EditMode 45/45、PlayMode 26/26（`Generated/Validation/20260920T055527032148Z/`）；显示微调后最终构建 `20260920T060242785203Z/`，可见 Player `Generated/Acceptance/hologram-20260919-05/` 全流程 PASS，键鼠选择与多人站位截图已检查。非真人手感/正式美术验收。

## 工程与玩法

- [IMPLEMENTED] 唯一 Unity 入口为 `Unity/`，Unity 6000.6.0f1、URP 17.6.0、Input System 1.20.0。根目录误建配置已原样归档。
- [IMPLEMENTED] Bootstrap → 第三人称世界 → 事件触发 → 单枪战斗 → 胜利/放弃返回。胜利事件在当前内存会话去重；从启动页进入新游戏会重置会话。尚无持久化存档。
- [IMPLEMENTED] 每人默认生命 1、元气 0；旧规则控制器负责全部已确认经典技能。教学型双人遭遇仍可走元气/单枪的原演出与返回流程。
- [IMPLEMENTED] 触发器配置事件 ID/战斗场景，返回使用保存的来源场景。中途返回后离开触发区才可再次触发。修正胶囊中心导致的悬空、装饰球碰撞导致的卡住。

## 代码与工具

- [IMPLEMENTED] 协调控制器、BattleHud、BattlePresentationPlayer、BattleAudioLibrary 已分离。角色/特效序列化引用，四个原始 MP3 保留为回退；本地分层音效管线现通过 GeneratedAudioCatalog 按技能事件提供可选覆盖，单枪生成候选已移出 Unity，游戏恢复原始枪声，候选仅独立试听。独立 1911 外形武器 Prefab 在角色 `WeaponSocket` 下实例化，枪口位置由武器自身 `MuzzleAnchor` 提供。
- [IMPLEMENTED] 结算播放期间禁止重复确认和推进，等待动画与完整结算音效。退出取消协程/音效/特效；独占材质和输入实例按生命周期释放。
- [IMPLEMENTED] 生成器只补缺失场景，保留已有场景、Animator GUID/额外状态、材质颜色，新增材质使用 URP；写入前拒绝未保存场景。显式迁移单独配置现有场景。
- [IMPLEMENTED] 主角的世界与战斗场景视觉已换为阶段采用的 v04 造型：`Blender/Characters/ZeroV04Game.blend`、`Unity/Assets/Art/Characters/ZeroV04Game.fbx`、`ZeroV04Visual.prefab`。源雕塑 `ZeroReferenceSculpt_v04.blend` 保留。敌人继续使用 `SingleGunFighter` 原型。
- [IMPLEMENTED] 世界模式鼠标直接控制第三人称相机水平环绕和有限俯仰，无需按住鼠标键；仰视时相机缩短距离避免穿地。W/S/A/D 按当前镜头方向移动，主角按实际速度在 Idle 和循环 Walk 间切换；进入世界锁定鼠标，离开世界释放。
- [IMPLEMENTED] `Tools/Validation/validate.py all` 完成配置、Python/Unity 测试、Windows 构建；独立日志目录、超时、XML 检查、源码摘要回执。验收驱动仅在 `-acceptanceCapture` 启用。

## 前序验证

- v04 转换与 FBX 往返测试输出 `ZERO_V04_GAME_CHARACTER_TEST_PASS`；最新 `validate.py all` 配置成功、Unity EditMode 34/34、PlayMode 16/16、Windows 构建成功，日志：`Generated/Validation/20260919T135928361935Z/`。产物：`Builds/SingleGunSlice.exe`、`Builds/build-receipt.json`。
- 可见 Player 验收通过：`Generated/Acceptance/world-locomotion-20260919-01/` 的 `result.txt` 为 PASS，日志包含 `YHRS_ACCEPTANCE_PASS`；通过 Input System 虚拟键盘持续输入 W，确认位移、Walk、停步 Idle、事件触发、战斗与返回。截图已检查世界、行走、战斗初始与返回画面。另在可见窗口手动拖动鼠标，观察到水平环绕、上下俯仰和仰视时相机不穿地。远镜头的步态可读性与近镜头关节效果尚未完成美术验收。
- 上轮系统音频录制 13.3 秒、无削波；四个原始音效与录音相关系数为 0.83–0.96，见 `Generated/Acceptance/refactor-20260919-audio-fixed/`。本轮未改音源，未重新录制系统音频。
- 未发现缺失 .meta 或重复 GUID。核心规则、原始 MP3、Blender 资产摘要与重构前一致。

## 资产与后续

- [PLACEHOLDER] 场景、敌人和程序化 HUD 仍为原型；字体依赖系统。当前只有一组世界事件，技能规则已接入但多数技能缺少专属视听演出。手枪作为可复用的独立资产保存在 `Blender/Weapons/SingleGun.blend` 和 `Unity/Assets/Art/Weapons/SingleGunWeapon.prefab`。枪体参考 1911 外形，按用户要求前段稍加长；预览为 `Blender/Weapons/SingleGun-preview.png`。
- [ADOPTED] 用户阶段采用 `Blender/Characters/ZeroReferenceSculpt_v04.blend` 造型，预览 `Blender/Characters/Zero_v04_review.png`。源雕塑未改；游戏用派生 `.blend` / FBX 已加入 Walk。
- [PENDING] v04 已通过分件刚性绑定、`WeaponSocket`、循环 Walk 和基础战斗动作接入 Unity；精细网格整理、UV、关节权重、手指握持、布料动作及近镜头美术验收仍待制作。当前 Player 远镜头下角色细节较小、枪口粒子偏亮。
- [REFERENCE] 旧项目 `D:\Code\codex\codex-work\元气` 只读，依据见 `Reference/OLD_PROJECT.md`。

开发、建模、检查和验收由 AI 执行。当前续接入口为 HANDOFF，历史快照保存在 WorkLogs/History。
