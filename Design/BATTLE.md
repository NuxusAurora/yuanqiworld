# 3D 战斗模式

## 旧规则约束

- [REFERENCE] 旧 `BattleController` 校验技能库存、元气、行动阶段和目标合法性，锁定 `BattleAction`；`BattleResolver` 在全员行动齐备后运行阶段化结算。
- [REFERENCE] 结算阶段包括 Validation、LightField、GunDuel、MirrorReflection、SpecialInteraction、NumericCombat、OutcomeApplication、Resource，实际迁移要核对旧测试与资产配置。
- [DESIGNED] 新 3D 表现从 `ResolutionResult`/表现事件消费结算结果，不另写一套伤害规则。

## 第一阶段闭环

1. [DESIGNED] 世界事件写入战斗上下文，进入 `BattlePrototype`。
2. [DESIGNED] 玩家和一个敌人按旧版参战者配置创建，展示可选旧技能与目标。
3. [DESIGNED] 玩家锁定行动，敌方锁定行动；只在全员齐备时统一结算。
4. [DESIGNED] 场景播放 3D 攻击、命中和结果反馈；战斗结束返回世界事件点。

- [UNKNOWN] 正式站位、镜头分镜、动作 Rig、VFX 美术方向与音效质量标准待后续视听验收。
