# 战斗确认改为鼠标点击（2026-09-20）

## 本次做了什么

- 战斗不再绑定 Enter。选中招式后点击详情卡确认；先点击合法目标，多枪分配完全部枪数后再点击详情卡。结算后点击画面继续或返回世界。
- 同步修改详情卡、HUD、状态提示和 `Design/HolographicBattle.md`，避免继续提示按 Enter。
- 新增 PlayMode 回归测试覆盖结算画面点击进入下一局；旧代码下该测试失败于仍停留第 1 局。

## 实际验证

- `rtk proxy python -X utf8 Tools/Validation/validate.py all` 通过：EditMode 130/130、PlayMode 33/33、Windows 主程序构建成功；证据在 `Generated/Validation/20260920T082400046464Z/`。
- `Builds/build-receipt.json` 源码摘要与当前 Unity 工程一致。直接进战斗的体验版已重新构建，同目录 `preview.log` 有 `YHRS_BATTLE_PREVIEW_READY`。
- 主程序可见验收 `Generated/Acceptance/click-confirm-20260920-02/`：进程退出 0，`result.txt` 为 PASS，日志有 `YHRS_ACCEPTANCE_PASS`；已查看详情卡截图，卡面和 HUD 均显示点击确认。验收脚本的战斗行动由代码直接调用，尚未以真人鼠标评估点击详情卡的手感。
- 首次将需要世界事件的验收脚本用于直接进战斗的体验版，流程在世界事件完成检查处失败；改用主程序后通过。这次失败不作为成功证据。

## 下一步是什么

- 请用户在 `Builds/Preview/SingleGunBattlePreview.exe` 实际体验“选卡 → 选目标 → 点击详情卡确认”和结算后点击继续，反馈卡片位置与点击手感。
