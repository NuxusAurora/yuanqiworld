# v04 主角接入游戏（2026-09-19）

## 本次做了什么

- 读取本轮开工交接与最新 WorkLog，确认用户阶段采用的模型是 `Blender/Characters/ZeroReferenceSculpt_v04.blend`。原文件保持不变，新建可运行的 `ZeroV04Game.blend` 和 `Unity/Assets/Art/Characters/ZeroV04Game.fbx`；保留 162 个造型网格，加入基础骨架、分件刚性权重、五种原型战斗动作和右臂 `WeaponSocket`。
- 新增 Unity `ZeroV04Visual.prefab`、Animator Controller 与 12 种 URP 材质。世界角色与玩家战斗角色换为 v04；敌方仍用原型角色。现有独立 1911 武器挂到 v04 挂点，战斗与音效逻辑未更改。
- 更新场景迁移和缺失场景生成器，新建场景会直接使用 v04，重复配置可保留原场景其他内容。新增 Blender FBX 往返测试、Unity 资产与场景测试。首次 PlayMode 检查发现角色朝向不对，修正后通过。
- Blender 测试输出 `ZERO_V04_GAME_CHARACTER_TEST_PASS`；`rtk proxy python Tools/Validation/validate.py all` 配置成功、EditMode 25/25、PlayMode 16/16、Windows 构建成功，日志 `Generated/Validation/20260919T131056836640Z/`。可见窗口 Player 退出 0，完整流程 `result.txt` 为 PASS，截图在 `Generated/Acceptance/zero-v04-20260919-02/`。检查战斗初始画面确认主角出现且与敌人相向；前一轮同版本截图还检查了世界、开枪、结算画面。
- Unity 导入 FBX 时报告少数头发束面自交并丢弃；当前远镜头截图没有明显缺口。此轮未做系统音频录制，原四个音源未改。当前只算模型接入与流程验证，未完成精细蒙皮、手指握枪、披风动作或最终美术验收。

## 下一步是什么

- 整理 v04 拓扑和头发束问题、制作精细权重与 UV/贴图、改进右手握枪和披风动作。然后在实际 Player 的近景与当前战斗镜头中复查角色辨识度、武器对位和枪口特效亮度。
