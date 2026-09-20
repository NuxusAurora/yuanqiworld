# 结算后自动进入下一局（2026-09-20）

## 本次做了什么

- 双人战斗的专属演出及声音结束后自动推进；无专属演出的结算显示约 0.9 秒后自动推进。
- 冰冻等状态令新局立即结算时，继续自动推进，直到需要玩家行动或战斗结束。胜负结束画面保留，点击画面返回世界。
- 更新战斗 HUD 与 `Design/HolographicBattle.md` 的操作说明；保留点击详情卡确认行动及旧版战斗结算规则。

## 实际验证

- 新测试先复现有演出、无演出都停在第 1 局；冰冻连续结算测试先复现停在第 2 局。修复后 `rtk proxy python -X utf8 Tools/Validation/validate.py all` 通过：EditMode 130/130、PlayMode 37/37、Windows 主程序构建成功，证据 `Generated/Validation/20260920T083815606768Z/`。
- `Builds/build-receipt.json` 的源码摘要与当前 Unity 工程一致。直接进入战斗的体验版重新构建成功，同目录 `preview.log` 有 `YHRS_BATTLE_PREVIEW_READY`。
- 主程序可见验收 `Generated/Acceptance/auto-round-20260920-01/` 退出 0，`result.txt` 为 PASS，日志有 `YHRS_ACCEPTANCE_PASS`；已查看胜利截图，战斗结束时停在结果画面并提示点击返回世界。自动进局的行为由 PlayMode 测试验证，可见验收脚本仍保留一次旧的 `AdvanceResult()` 调用，在自动推进后该调用无效。

## 下一步是什么

- 可在 `Builds/Preview/SingleGunBattlePreview.exe` 实际体验自动进入下一局的节奏；如结果停留时间需要调整，在 `BattlePrototypeController.AutoAdvanceResult` 修改 0.9 秒时长并复测。
