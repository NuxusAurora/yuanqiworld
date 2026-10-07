# 龙爪手掌与目标旁同步挥击（2026-10-07）

## 本次做了什么

- 按用户要求将下载的 `DragonClawStrike.cs` 用于基础龙爪：使用者张开右掌，在目标身旁出现鳞掌与四根骨爪，蓄势/前下挥共享同一时钟与角度曲线。0.5–0.62 秒猛挥、实际扣地同步原命中/受击，回拖爪痕、拖尾、碎石/烟尘，约 3 秒清除。默认尺度 0.75。
- `Skills/DragonClawPresentation.cs` 读取现有结算，经 `DragonClawSkillVfx` 连接现有 CharacterRig/TwoBonePose 和纯视觉 `DragonClawStrike`，唯一注册器加入基础龙爪。手指以蒙皮 bind pose 展开；格挡不撕裂地面，镜像返回施法者，对空只有手势。4 元气/攻防、其他龙势、角色及音频资产未改。旧目录为空，沿用当前已移植规则。
- 原稿逐字节保存到 `Reference/VFX/DragonClawStrike.cs.source.txt`，SHA-256 `617d82f7ed327e89131b17663b21c0066c3ebf024858057b9fd199457e9e8ed1`。附带演示注释不视为用户请求；移除输入、自动循环、独立计时和相机代码。三个 Resources 模板保留 URP Lit/Particles Unlit，普通 Alpha Blend，不增光源/Bloom。交叉烟尘面不依赖相机；生成资源和随机数由实例拥有，结束/取消/卸载释放，世界锚点保持固定。
- 新增三个材质检查、六个运行回归；显式 `-dragonClawReview` 经 Diagnostics 从原菜单/控制器运行实机捕捉。RUNBOOK、验证 README、来源与 HANDOFF 已更新。

### 实际验证

- FIFO #342 EditMode **11/13**：模板实际引用 Particles/Lit，核对本机普通 Lit GUID 后修正。#343 **12/13**：Lit 导入默认保留高光将 SrcBlend 改为 One，核对当前 BaseShaderGUI 后关闭 `_BlendModePreserveSpecular`。
- **#344 EditMode 13/13**；PlayMode **44/46**，其中烈焰/场景流程 **40/40**。两项龙爪问题：对空在特效销毁后没有等待原流程的 0.75 秒尾段；镜像 TearDown 中世界节点先被 Unity 销毁，Cleanup 再访问导致 MissingReference。修正测试条件等待和实际清理空检查。
- **#345 最终龙爪 PlayMode 6/6**，覆盖真实开放手指、同钟/挥动、目标命中与倒地、自然清理、格挡、镜像、对空完成、第三席位、世界固定、双实例资源/随机数隔离及取消无迟发命中。前后源码一致 `80bc0df983f3536fac9f91cf1d75cdf7808dba32390617b2683be9e8d8535b21`；证据 `Generated/Validation/dragon-claw-sync-20261007/20261007T140315Z/`。未重跑全仓库测试。
- #346 标准构建/take-01 退出 0/PASS；实际图片发现总览把蓄势龙爪裁出画面。只放宽 Diagnostics 镜头，运行功能代码未变。
- **#347 最终标准 Windows 构建成功**；构建前后及实机后源摘要一致 `70f126afd6b269d16f88cf354638cef8d2c4bc1af2f5af610f16139d6cd2279d`、回执 Matched。构建证据 `Generated/Validation/20261007T140659980474Z/`；正式 `Builds/SingleGunSlice.exe` 更新，完整独立 Player 为 `Generated/Acceptance/dragon-claw-sync-20261007/PlayerFinal/`。
- 最终 **take-02 退出 0、DRAGON_CLAW_PASS**。全部 12 张 PNG 实际查看：张掌、目标旁凝现、同屏蓄势/下挥、四爪侧背面/拖尾/尘环/碎石、倒地/散尘/完全消失、格挡双爪、镜像返回和对空。Player 无脚本/材质/资源异常；D3D12 info queue 查询提示不影响渲染。诊断部分采样 0.3/0.4 倍时间，不等于正常速度真人输入验收；未作既有音效专项试听。
- 解耦复查通过：每席位处理器读取结算，手势适配器拥有时钟/骨架，纯视觉只接收坐标、方向、命中开关和时钟；无 UI/输入/相机/领域反向依赖，不修改玩法或共享随机数。取消、场景卸载、世界固定及独立资源有实际回归。沿用 CharacterRig、TwoBonePose、SkillPresentationRegistry 的必要单向依赖。
- 证据/复验助手保存在忽略的 `Generated/Validation/dragon-claw-sync-20261007/`；Player 和两轮截图保存在同名 Acceptance。清理任务临时缓存和 workbook 登记，仅提交本次源码/材质/meta/原稿/文档，不推送；本次无必需未完成项。

## 下一步是什么

- 运行 `Builds/SingleGunSlice.exe`，积攒 4 元气，在物理 → 龙势 → 龙爪确认目标，体验正常速度同步挥击。
- 固定复验使用上述 `PlayerFinal/SingleGunSlice.exe`，参数 `-acceptanceCapture -dragonClawReview -acceptanceOutput <全新绝对目录>`；检查退出 0、DRAGON_CLAW_PASS、12 图和日志。重跑测试/构建仍经 FIFO；持久助手 README 给出命令。
