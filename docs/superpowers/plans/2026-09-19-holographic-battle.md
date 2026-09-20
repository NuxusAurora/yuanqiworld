# 人物前方全息战斗卡牌 Implementation Plan

> 执行：按用户要求，由主 Agent 在本会话逐项实施；不委派。

**Goal:** 第三人称圆周对战，人物前方展开世界空间卡片，完整展示旧版 43 个招式。

**Architecture:** 数据快照独立于 SliceBattle；圆周站位与镜头组件负责空间和输入；世界空间卡片视图负责层级、展开及射线命中；保留元气/单枪原有结算。

**Tech Stack:** Unity 6000.6、Input System、UGUI world-space canvas、C#、Python 标准库导出。

## 约束与确认
- 旧目录只读，引用当前磁盘快照。只改变展示，其他招式本轮占位。
- 分类为基础、物理、元素、特殊、个人技能（空）；龙势入物理，战术与特装入特殊；光明、黑暗、陷阱入元素。
- 主视图与世界保持第三人称镜头参数及鼠标/滚轮习惯；卡片在人物前方固定世界空间，不随镜头转动。
- 两人 180°、三人 120°、N 人 360/N。2 人可结算；新增人数是明确标注的布局演示。
- 1–9 直接选卡，10–18 对应 Shift+1–9；所有卡同时展开，可瞄准点击；右键返回层级、Esc 释放、Tab 重开面板。

## 步骤
- [x] 1. 先添加 PlayMode 行为测试，证明旧场景缺少世界空间卡片；运行并记录失败。
- [x] 2. `Tools/Content/export_legacy_cards.py` 读取旧 SkillId、ClassicSkillPresentation 与 43 个 asset，输出 `Resources/BattleSkillCards.json` 及来源/哈希；`BattleSkillCatalog.cs` 加载快照，不连接旧运行时。
- [x] 3. `BattleOrbitView.cs` 复用世界镜头数学，圆周站位、鼠标转向、缩放、焦点和目标命中。`WorldBattleSession` 保存进战前视角；`WorldPrototypeController` 交接视角。
- [x] 4. `HolographicBattleMenu.cs` 与 `HolographicCard.cs` 展示全息边框、扫描线、旧版卡片内容；世界坐标命中、展开动画、分层导航和个人技能空状态。
- [x] 5. `BattlePrototypeController` 连接预览与现有确认流程；替换 `BattleHud` 旧大面板，只保留小型状态/准星提示；人数演示不伪造多人结算。
- [x] 6. 新增数据覆盖、圆周间距、世界空间固定、返回、输入锁、占位不结算和非法目标测试；运行 `rtk proxy python -X utf8 Tools/Validation/validate.py all`。
- [x] 7. 调整 `SliceAcceptanceCapture` 走新入口，增加全分类/多人截图；启动可见 Player 并检查截图、日志、退出码。使用输入事件验证数字键与视角选卡。
- [x] 8. 更新 `Design/CURRENT_STATE.md`、`HANDOFF.md`，新增独立 WorkLog；审查 diff 和暂存文件，执行 diff --cached --check 后本地提交。

## 来源与分类策略
PORT：名称、消耗、攻防、目标权限、描述及尚未确定的规则说明。ADAPT：用户确认的新分组。REPLACE：战斗布局与 HUD。个人技能不从旧技能中推断补入。
初始分类计数：13 / 15 / 10 / 5 / 0。所有旧技能 ID 保留，包括骑士拳和元气波各阶段；本轮作为全量卡片预览。
