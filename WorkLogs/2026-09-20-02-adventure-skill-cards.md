# 普通对战冒险招式与全息卡信息修正（2026-09-20）

## 本次做了什么

- 对照旧项目当前源码，确认元波1–6与杠杆步枪属于冒险专属。3D 普通对战的全部席位改用旧版默认参战配置排除这七个招式，全息目录只显示 36 张普通对战卡；完整 43 张技能资源保持原样，供后续冒险模式使用。
- 未选中的招式卡只显示名称和元气变化，选中后再显示攻防、目标、说明和操作提示。元气消耗为红色，获得为绿色；魔法之泉等同时存在两种变化的招式分别显示两个数值。
- 更正 `Design/HolographicBattle.md` 和 `Reference/BATTLE_RULES_PORT.md` 中的普通对战分类说明，并更新 `HANDOFF.md`。

## 实际验证

- 修改前测试复现失败：目录实际 43 张，2 人与 3 人练习均允许冒险招式，未选中的魔法之泉提前显示攻防、目标和描述且隐藏消耗数值。
- `rtk proxy python -X utf8 Tools/Validation/validate.py all` 成功：EditMode 130/130、PlayMode 32/32、Windows 主程序构建成功；日志和 XML 位于 `Generated/Validation/20260920T074546121945Z/`。
- 清理测试临时资源后，旧版快照检查通过：`SNAPSHOT_PASS runtime=52 intentional_changes=1 data_assets=45 unique_guids=241`；`Builds/build-receipt.json` 的源码摘要与当前 Unity 源文件一致。直接进入战斗的体验版已重新构建，`preview.log` 显示成功且源码摘要一致。
- 可见 Player 验收位于 `Generated/Acceptance/battle-cards-20260920-01/`：进程退出 0、`result.txt` 为 PASS；已查看 `cards-0.png` 与 `card-detail.png`，确认目录与详情的实际显示及红绿数值。

## 下一步是什么

- 请用户在新版体验程序中实际查看卡片可读性与选择手感；如需调整位置或字号，以用户体验反馈为准。冒险模式场景接入时，再使用保留的七个专属技能资源。
