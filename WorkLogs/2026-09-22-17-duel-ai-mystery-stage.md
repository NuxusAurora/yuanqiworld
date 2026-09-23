# 正式人机对战与神秘独立变化阶段（2026-09-22）

## 本次做了什么

- 从 `MainRoom` 人机门进入固定 1 对 1 正式对战；只使用新 AI 策略，无难度菜单。胜负平后可再战或返回房间。
- 新 `DuelAiPolicy` 在玩家锁牌前克隆完整经典战斗状态，枚举双方合法行动并逐对真实结算，用混合策略出牌。覆盖神秘变化、新月和枪械分配；每局新种子，不启用跨局学习表。教学及练习电脑保持独立。
- 按用户更正，把神秘拆成选择、公开所有主招式、独立元素变化、结算四步；电脑预定的变化在揭示结束后才提交。HUD 在揭示和变化期间保留双方原本主招式。
- 单独执行旧规则快照检查，结果 `SNAPSHOT_PASS runtime=52 intentional_changes=5 data_assets=45 unique_guids=337`。EditMode `153/153`、PlayMode `67/67` 通过，结果在 `Generated/Validation/ai-final-full-editmode.xml` 与 `ai-final-full-playmode.xml`。
- Windows Player 构建通过，回执在 `Generated/Validation/20260923T024200373577Z/`。人机入口、AI 锁牌、返回房间的 Player 验收通过；神秘 Player 验收写入 `Generated/Acceptance/duel-mystery-20260922/`，`result.txt` 为 `DUEL_MYSTERY_PASS`，揭示截图已人工查看。
- 实机流程和自动测试不等于 AI 实战强度验证。样例矩阵在 Editor 中约 121 次/0.054 秒和 1444 次/0.566 秒；Player 决策尾延迟与长期对战手感仍待评估。

## 下一步是什么

- 用成对随机种子、交换座位的批量对局比较新策略与旧高手、合法随机和只积元气策略；记录胜平负、行动分布和拖局，再据结果调整评价函数与 Player 性能预算。
