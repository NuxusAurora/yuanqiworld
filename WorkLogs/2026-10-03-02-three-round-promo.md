# 元气三回合真实宣传片

## 本次做了什么

## 元气三回合宣传片更新（2026-10-03）

- 按用户新要求改为我方 Energy → SingleGun → Light、对面 Energy → Light → Dark。第二回合单枪实弹对光明，第三回合光明/黑暗同时播放并倒地收尾。原领域规则、特效和场景未改；小白成片未改。
- 显式录制夹具增加 `-gunLightDarkShowcase` 参数。仅必要构建 #253，退出0；原模式与原Player保留。JPEG95真实窗口截图减少采样开销，本次 421 帧，实际约 23.4fps，按真实时间编码，Time.timeScale=1。
- 实机断言通过：第二回合确有 SingleGun projectile 与敌方 LightSkillVfx，双方存活；第三回合 LightSkillVfx/DarkSkillVfx重叠、敌方0血与Defeat状态。记录见 gun-result.txt、result.txt 和实际截图。无核心业务对 Diagnostics 的反向引用，新增序列仍只调用原 ConfirmAction/AdvanceResult 接口。
- 桌面作品宣传片/yuanqi-light-dark.mp4 与同名JPG已替换：18.03秒、1734968字节，1280x720、30fps、H.264、yuv420p、fast-start；完整解码及黑帧检查通过。核对完整时间序列及对冲细节、开头无加载、结尾倒地后停留。无音轨、无新增字幕或音乐。
- 证据/原始帧/脚本/旧成片备份保存在 task/promo-three-round-evidence；完整Player在 task/yuanqi-three-round-player。没有重跑全量测试，没有上传、发布或推送。此前元气14秒成片已归档，小白15秒视频保持原哈希。
- 下一步：用户查看桌面新元气成片。复录直接运行保存的Player并传新参数，无需重新构建。

## 下一步是什么

用户查看桌面新成片，复录使用保存的Player。
