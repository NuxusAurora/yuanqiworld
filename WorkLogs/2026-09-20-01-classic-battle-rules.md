# 旧版经典战斗规则接入（2026-09-20）

## 本次做了什么

- 以只读方式检查旧《元气》项目，把 52 个战斗运行源码和 45 个数据资源（43 个技能、技能数据库、34 条性质规则）连同 Unity `.meta` 复制到新项目。旧规则位于独立 `YuanQi.Battle` 程序集；来源及规则迁移边界见 `Reference/BATTLE_RULES_PORT.md`。唯一有意代码调整是旧 AI 不再为“神秘”生成空目标，因为旧控制器会拒绝该行动。
- 用旧版控制器替换 `SliceBattle` 的占位结算，使 43 张卡真正执行旧版技能可用性、目标合法性、资源消耗、同步锁定、性质优先级、状态、伤害、胜负及多枪分配。导入六组旧版回归测试，并补充 3D 适配测试。
- 本地只有玩家 1 操作；双人世界遭遇保留选择元气的教学电脑和原元气/单枪演出。首轮行动前按 F6 可选 3–6 人单人练习，其余席位由旧 AI 控制。多枪逐次指定目标；神秘招式选择二次元素；G 使用新月槽。HUD 显示全部席位资源、状态与最近行动，并以文字反馈其他技能结果。
- 没有增加音效和视觉特效，也没有实现本地双人或线上联机。后续多人玩家对战只应走线上联机。

## 实际验证

- 快照检查：`rtk proxy python -X utf8 Tools/Validation/check_legacy_battle_snapshot.py 'D:\Code\codex\codex-work\元气'` 输出 `SNAPSHOT_PASS runtime=52 intentional_changes=1 data_assets=45 unique_guids=241`。
- 完整工程验证：`rtk proxy python -X utf8 Tools/Validation/validate.py all` 成功；EditMode 128/128、PlayMode 31/31、Windows 主程序构建成功；证据 `Generated/Validation/20260920T071318481438Z/`。`Builds/build-receipt.json` 的源码摘要与当前 Unity 源文件一致。
- 可见 Player 验收：`Generated/Acceptance/classic-rules-20260920-02/`，进程退出 0、`result.txt` 为 PASS，Player 日志有 `YHRS_ACCEPTANCE_PASS`；检查了三人回合结果截图，玩家 Duang 和两个电脑元气行动均显示。此验收使用 Input System 虚拟输入，真人操作手感仍需实际体验。
- `Builds/Preview/SingleGunBattlePreview.exe` 已重新构建并打开；构建日志 `Generated/Validation/20260920T071318481438Z/preview.log` 有 `YHRS_BATTLE_PREVIEW_READY`。

## 下一步是什么

- 由用户试玩当前单人规则与多电脑回合，反馈难度、目标选择和文字结果的可读性。
- 需要多人玩家对战时实现线上行动收集、同步和断线处理；再按优先级为技能补专属音效、特效和演出。
