# 电脑神秘在揭示后重新选择（2026-10-10）

## 本次做了什么

- 按用户要求让正式一对一电脑也在公开主招式后决定神秘元素。主行动/目标仍在玩家锁牌前预选，回合开始克隆由 DuelBattleComputer 拥有；揭示结束由 SliceBattle 原入口触发 ChooseMystery，输出一个合法 SkillId 后交真实领域统一结算。教学双人与多人练习未调整。
- 对已公开招式重新试算；单一确定回应取最优，有隐藏目标/枪数分配/新月来源或双方神秘时枚举可能回应，剔除被支配变化后求混合策略。同回合/种子可重放；对手 SourceSkillId 为 Mystery 时不读取其已提交的隐藏元素或被清空的目标。主行动中的元素仍为试算假设，不锁定后选结果。
- 沿用七种已解锁元素与神秘来源的库存/元气规则，所变元素无需自身库存，元气增加仍按其原有规则。没有修改领域结算、技能资源、界面、揭示时长或正式演出。使用 project-workbook、decoupling-check、test-driven-development、unity-test-queue、verification-before-completion；遇到测试断言兼容问题时使用 systematic-debugging。
- 新增显式 AiMysteryAcceptance 参数诊断，真实构建程序使用原 SliceBattle 和 DuelBattleComputer 检查门闩、后选、双神秘保密与统一结算；普通启动不创建诊断对局。现有绝世龙爪、材质、预览和共享文档未提交改动保留。

## 实际验证与限制

- FIFO #492 红测：Dark/Light 用例确实失败，旧电脑沿用 Ice；Energy/Ice 用例的元素正确，但新增断言误把元素原有 +1 元气遗漏，后续改为10。两项失败均保留在 Generated/Validation/ai-mystery-secondary-20261009/red/，不把错误资源断言当作业务缺陷证据。
- #493 基础 AI 9/9。#494 因本项目 NUnit 没有 Is.AnyOf 而编译失败，改为 EqualTo(...).Or.EqualTo(...)；确认 Editor 已退出、仅三个 Unity MCP 进程后清除失败编译遗留锁，再经队列继续。#495 定向50/50。
- #496 最终 EditMode 51/51，摘要前后一致；含 AI14项、真实结算/生命周期及现有程序集边界。新增覆盖公开黑暗→光明、元气→寒冰、256种子不放弃确定光明反制、源快照不变、重放、耗尽元素库存仍可变化、输入阶段保护、双方神秘即便玩家先选 Light/Ice 仍不影响同种子电脑选择。
- #497 PlayMode 57项中56通过。人机入口、神秘揭示、神秘菜单及其他场景流程通过；HolographicBattleTests.ClickingTheResultContinuesToTheNextRound 在3人练习 Duang 确认后立即 ClickScene，期望第2局但仍第1局。调用链为 BattleResources.Load(false)→PracticeBattleComputer，AfterAction 的继承音效演出使 IsPresenting 保护点击；本次未改该分支，未为通过此用例改变演出/点击语义，也未声称整个场景套件通过。需单独核对测试契约与演出完成时序。
- #498 正式构建成功：Generated/Validation/ai-mystery-secondary-20261009/build/summary.json，源码摘要6210fcda30590f01b75b3829b185137c3bbecc8410cc15b8bbdfe7eb008d8b87，前后相同/Matched。完整固定Player最终223文件逐哈希一致，清单 Generated/Acceptance/ai-mystery-secondary-20261009/player-copy.json。初次副本漏根目录 DLL，退出3221225781且无结果，run/与不完整清单保留；补齐 D3D12 及所有根目录 DLL 后验证完整副本，未因此重复构建。
- 最终无图形 Windows Player：Generated/Acceptance/ai-mystery-secondary-20261009/run-final/，退出0，result.txt 为 AI_MYSTERY_PASS。choices.csv 实际记录 seed0 的 Dark→Light、Energy→Ice、Mystery→Ice；揭示前拒绝二次提交，双方神秘时Roster仍只显示Mystery，全部变化齐备后才结算。此项验证运行逻辑，不作视觉/声音验收或最强AI声明。
- 旧参考目录 D:/Code/codex/codex-work/元气 当前为空；历史快照工具返回 Unexpected runtime differences: []，因此无法完成旧源码逐文件比较。未修改工具或旧目录，本次核心领域和数据资产未改，兼容证据来自实际定向规则测试与diff范围。

## 解耦复查

通过本次 DuelAiPolicy→DuelBattleComputer→SliceBattle 调用链：策略只接收无人锁牌的独立克隆、自身行动、公开技能名与种子，输出 SkillId；没有 Flow/UI/存储/时钟依赖。适配器拥有并逐回合替换克隆，检查回合匹配；真实状态只由原控制器确认命令改变。SliceBattle 仍拥有揭示门闩；无新全局可变状态、订阅或迟发回调，离场对象回收其快照。依据最终diff、调用方、快照不变/保密回归和现有程序集检查；功能、结构与运行结论分开记录。

保留项：主行动仍使用原预估元素收益矩阵，未重做完整多阶段信息集求解；本次实际二次选择会重新试算，不依赖主行动的预估元素。Scope不包含多人练习AI、全仓架构或原演出资源。

## 下一步是什么

正常从人机门对战，观察电脑在第10个人回合起使用神秘时的后选；按实战反馈调策略。多人练习即时点击测试另行核对。RUNBOOK保存正式入口和复验参数，最终程序和必要失败/通过证据保留；清理本任务缓存和活动登记后只提交本次文件并按项目规则正常推送一次，实际Git结果见最终回复。
