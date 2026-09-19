# 2026-09-15 单枪音效继承迁移

## 本次工作

- 用户反馈当前单枪音效没有沿用旧材质且质量偏低，并明确授权迁移旧项目素材。
- 只读检查旧项目音频后，将 `YuanQi_GunCock.mp3`、`YuanQi_GunFire.mp3`、`Energy.mp3` 与 `PlayerDeath.mp3` 复制到新工程的 `Resources/YuanQi/Battle/Audio/`；未复制 `.meta`，旧项目没有被写入。
- 先添加资源导入与控制器映射测试。资源复制前测试缺失；复制后四个资源可被 Unity 加载；控制器映射测试仍按预期失败，随后实现正式路径加载并移除 `Tone`/`LoadAudioOrTone`。
- 单枪选择播放枪机声，单枪结算播放枪声，元气结算播放 Energy，致命命中播放 PlayerDeath。当前 1 生命纵向切片没有非致命命中，故不保留低质量通用 impact 占位音。
- 更新 `Unity/Assets/Game/Audio/PROVENANCE.md`：记录映射、当前任务中的用户授权及 `[UNKNOWN]` 许可状态；早期生成 WAV 保留但不再是运行时资源。

## 验证

- 临时独立 Unity 副本（避免触碰当前已卡住测试服务的原编辑器）中：`LegacySingleGunAudioTests` 红绿验证完成。
- Unity EditMode：16/16 通过。
- Unity PlayMode：5/5 通过。

## 当前状态与下一步

- 原工程 Unity Editor 的先前测试任务仍显示运行中，未强制关闭或中断，因而尚未在原工程完成重新导入与人工试听。
- 重启原 Editor 后，让 Unity 生成新 MP3 元数据，运行测试，并在 Player 中试听枪机、枪声、元气及死亡四个事件。
- 未来扩展非致命命中时，补充来源与许可明确的独立 impact 音效；不要恢复程序化正弦音或低质量占位 WAV。
