# 第二局元气音效修复（2026-09-23）

## 本次做了什么

- 定位到 `BattlePrototypeController.AfterAction` 的整轮演出判定：电脑在第二局使用 `Duang` 等尚无动画的招式时，玩家元气也被一起跳过，因此 `BattlePresentationPlayer` 不会播放 `charge` 音效或元气动作。
- 双人结算时，若玩家使用元气，即使对手招式尚无动画，仍播放已有元气演出与音效；战斗规则和 AI 决策未改。
- 新增 PlayMode 回归用例：修复前第一局收到两次 `charge` 事件，第二局玩家元气对电脑 `Duang` 后事件数仍为 2；修复后第二局事件增加且演出启动。
- 完整测试：EditMode `153/153`、PlayMode `71/71`，证据在 `Generated/Validation/20260923T071751989856Z/`。Windows Player 构建成功，证据在 `Generated/Validation/20260923T072102081995Z/`，程序为 `Builds/SingleGunSlice.exe`。本轮未在可见 Player 中真人试听第二局声音。
- Unity 自动改写的无关 Animator Controller 已恢复；原有地形、桥梁与 Build Settings 工作树改动未纳入本次提交。

## 下一步是什么

- 在最新 Player 的正式人机对战第二局出元气，遇到电脑使用其他招式时真人试听音效与观察动作；如仍有无声组合，记录双方招式和局数以补对应回归用例。
