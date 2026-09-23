# 全息卡牌集合与元素细分（2026-09-23）

## 本次做了什么

- 物理目录改为枪械（单枪至六枪）、龙势（五种龙爪）两个集合，双刀和骑士之拳仍为独立卡；元素目录改为初级元素（光明、黑暗、陷阱）、高级元素（霹雳、寒冰、烈焰、镜像、神秘）两个集合，闪电为独立卡。
- 集合卡只显示名称和招式数，不显示元气消耗；点入集合后才显示具体招式及元气变化。Q 从详情、集合、分类逐级返回。收紧 5–6 张卡的横向间距，确保物理目录六张入口都在画面内。
- 将血剑移到特殊分类，卡面说明改为“击杀初级和高级元素。”；保留旧版战斗结算、消耗及可用性规则。
- 更新目录测试、选枪/光明/神秘相关测试路径和 Player 卡牌验收入口；同步更新设计说明与当前状态。

## 验证

- Unity 排队任务 `#33`：`Generated/Validation/20260923T113622805668Z/`，EditMode 155/155、PlayMode 80/80。
- Unity 排队任务 `#44`：`Generated/Validation/20260923T120330405172Z/`，Windows Player 构建成功；`Builds/build-receipt.json` 的源码摘要与构建后当前 Unity 源文件一致。
- `Generated/Acceptance/card-catalog-20260923-05/`：可见 Player 退出码 0、`CARD_CATALOG_PASS`、8 张截图；已检查物理集合、元素集合及血剑详情，集合外未出现集合元气消耗。
- 原 `-hologramReview` 两次在世界场景的虚拟 W 输入没有推动角色，尚未进入卡牌阶段；独立 Player 日志记录 `World locomotion failed`。因此新增直接进入战斗的 `-cardCatalogReview`，用于本次卡牌画面验收。它不替代真人操作手感检查。

## 下一步是什么

- 在 `Builds/SingleGunSlice.exe` 的正式对战中实际点击枪械、龙势和元素集合，确认卡牌尺寸与逐级返回手感；若继续调整布局，从 `HolographicBattleMenu.cs` 的 `Add` 位置和大小参数入手，并重拍 `-cardCatalogReview`。
