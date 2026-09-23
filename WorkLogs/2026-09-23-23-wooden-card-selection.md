# 无专属音效卡片的木质选择声（2026-09-23）

## 本次做了什么

- 从只读旧项目 `Assets/Game/UI/Battle/BattleSoundPalette.cs` 移植 `CreateWoodClick` 的确定性合成参数，在 `HolographicBattleMenu` 选中目录、集合和无专属选择音的招式卡时播放。枪械卡保留拔枪后的上膛音，不叠加木质声；未来存在专属选择资源时优先使用该资源。
- 在 `Unity/Assets/Game/Audio/PROVENANCE.md` 记录原始源码、音频规格、用途和未知的单独许可状态。旧项目文件未改。
- Unity 队列 `#89` 的 `Generated/Validation/20260923T144935323007Z/`：EditMode 157/157、PlayMode 97/97。新增 PlayMode 用例验证合成片段非静音、普通卡和集合卡会播放、枪械卡不会播放木质声。
- 队列 `#94` 在 `Generated/Validation/20260923T150610223452Z/` 完成 Windows Player 构建并写入成功摘要。先前 `#91` 的 Unity 构建退出 0，但并行新增的 Unity 源文件使构建前后摘要不同，验证脚本拒绝写回执；重建后摘要稳定。未由真人试听新 Player 的木质音色与音量。

## 下一步是什么

- 在最新 `Builds/SingleGunSlice.exe` 进入战斗，分别选目录、集合、普通招式和枪械卡，真人试听木质短音的音色、响度及与上膛音的衔接；如需调整，保留旧版采样公式的来源记录并重新测试与构建。
