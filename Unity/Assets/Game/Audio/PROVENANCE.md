# 战斗音频来源

## 镜像程序化音效（2026-10-09）

`Game/Battle/MirrorDeflectSfx.cs` 适配用户提供的同名脚本；原字节归档与 SHA-256 见 `Reference/VFX/MirrorDeflect-originals.zip`、`MirrorDeflect-sources.json`。保留44.1kHz单声道振荡器、固定种子滤波噪声、包络和软限幅公式，不依赖外部采样或生成服务。正式演出播放银线、展开/凝结、循环嗡鸣、真实接触轻响/重击、裂纹愈合、撕裂和收束；原稿演示攻击不自动触发。

缓存和生成 AudioClip 由每个镜像实例拥有，取消/结束停止音源并释放；时钟由角色注入，暂停冻结声音，慢放音源速度同步。原攻击者无效果时不播放其受击声，第三人受击或格挡由只读结算及弹道到达触发。来源脚本的独立许可凭据为[UNKNOWN]，按用户授权用于本项目。实际Player输出与PCM检测见本次WorkLog；音色听辨仍待试听。

## Duang 程序化音效（2026-10-07）

`Game/Battle/DuangSfx.cs` 适配用户三文件中的同名脚本；原字节及SHA-256见 `Reference/VFX/DuangSfx.cs.source.txt` 和 `Duang-sources.json`。保留振荡器/滤波噪声/包络/软限幅公式，44.1kHz单声道，无外部采样或模型输出。展开五圈click、lock成型、hum循环、ping0～3枪击、drop落弹、thunder/zap雷击和fold收起由 `DuangShield` 按真实战斗时点播放。源稿gun/charge配方仍保留但不自动制造演示枪/雷球或发声。

每个盾实例拥有声音缓存、两个AudioSource及所生成AudioClip；取消/结束立即停止并释放。既有枪/闪电/死亡音频资产保持。来源脚本独立许可凭据[UNKNOWN]，仅按用户授权用于本项目。PCM、实际Player输出与用户听感是不同验收层级，具体结果见本次WorkLog。

## 守卫枪声与脚步（2026-09-28）

`Resources/Audio/Locomotion/GuardShot.wav` 由当前项目继承的 `YuanQi/Battle/Audio/Resolution/YuanQi_GunFire.mp3` 制作：65～14000 Hz 主体叠加低电平、延后 40 ms 的 110～2400 Hz 尾音，最终峰值上限 -3 dBFS，0.74 秒。原 MP3、主角及经典回合使用的枪声均保留。继承音频的独立许可凭据仍为 `[UNKNOWN]`，只供本项目使用，不把派生混音标为可自由商用。

`FootstepLeft.wav` 与 `FootstepRight.wav` 是固定种子 48301/48401 的原创鞋跟低频短冲击及鞋底颗粒噪声合成，各 0.24 秒、峰值约 -11.06 dBFS，没有第三方采样或模型输出；随本项目许可使用，项目许可未确定时只限本项目。

三段均为 44.1 kHz、单声道 PCM16。可复现入口为 `Tools/AudioPipeline/build_locomotion_audio.py` 与 `foley-recipes.json`；每段 `.provenance.json` 保存实际来源、配方、RuleResolver 结果、加载规则与各 SHA256。使用 `GunshotAudio` 和 `FootstepAudio` 绑定守卫发射与实际接地移动。最初离线 TangoFlux 生成失败，未采用其输出。技术验证/扬声器回环不代表真人听感验收，`listening` 保持 pending。

## 主房间复活音效（2026-09-23）

`Resources/Audio/RoomRespawn.wav` 由本仓库 `Tools/AudioPipeline/build_room_respawn_audio.py` 确定性合成，没有使用第三方采样、旧项目音频或外部生成服务。44.1 kHz、单声道、16-bit PCM、1.2 秒；SHA256 为 `aba26a8a074371d868736c1f96e1ef2b3145922f46b93a62c6c93195a10b2706`。跟随 `RoomRespawnVfx` 在进入游戏和战斗返回主房间时播放，并随 1.25 秒特效销毁。随本项目采用相同许可证；在项目许可证确定前仅限本项目使用。

## 本地 AI 分层管线（2026-09-21）

`Tools/AudioPipeline/` 现支持 YHRS、英文分层 Prompt、TangoFlux/Stable Audio、本地多候选、FFmpeg 裁切/EQ/混音和 Unity 事件映射。单枪生成候选已按用户要求从 Unity 资源和 catalog 移除，游戏使用原来的 YuanQi_GunFire.mp3。生成枪声仅保存在工程外层 Audio/Candidates/SingleGun 供试听，不导入游戏。

最终 WAV 旁的 `.provenance.json` 保存来源、模型版本、许可说明、每层 Prompt/种子/规则/处理参数与哈希。TangoFlux 模型卡标注非商业研究限制；所有导入生成素材均标为 `prototype-license-review-required`，本次不宣称可商用或正式发行就绪。示例听感状态 pending，不把生成和录音成功视为试听通过。

## 继承的旧项目音频（用户授权）

本次迁移经用户在当前任务中明确授权。源项目 `D:\Code\codex\codex-work\元气` 保持只读；以下文件从其当前磁盘快照复制到本项目的 `Resources`，供 `BattlePrototypeController` 运行时直接加载。

### 木质选卡短音（2026-09-23）

用户要求无专属音效的卡片选中时沿用旧项目木质声。旧项目此声没有独立音频文件，而是由 `Assets/Game/UI/Battle/BattleSoundPalette.cs` 的 `CreateWoodClick` 在运行时确定性合成。本项目将相同采样公式、44.1 kHz 单声道、0.12 秒时长及播放增益移入 `HolographicBattleMenu.cs`；目录卡、集合卡和无专属选中音的招式卡使用它，枪械卡继续使用拔枪后的上膛音。旧项目源码未修改；合成声随项目使用，单独许可凭据为 `[UNKNOWN]`。

| 旧项目源文件 | 本项目资源路径 | 用途 |
| --- | --- | --- |
| `Assets/Resources/YuanQi/Battle/Audio/Selection/YuanQi_GunCock.mp3` | `YuanQi/Battle/Audio/Selection/YuanQi_GunCock` | 选择任意 IsGun 枪械后，拔枪完成、开始拉套筒时播放 |
| `Assets/Resources/YuanQi/Battle/Audio/Resolution/YuanQi_GunFire.mp3` | `YuanQi/Battle/Audio/Resolution/YuanQi_GunFire` | 单枪发射 |
| `Assets/Resources/YuanQi/Battle/Audio/Resolution/Energy.mp3` | `YuanQi/Battle/Audio/Resolution/Energy` | 元气结算 |
| `Assets/Resources/YuanQi/Battle/Audio/Resolution/PlayerDeath.mp3` | `YuanQi/Battle/Audio/Resolution/PlayerDeath` | 致命命中/死亡 |

旧项目内未找到这四个文件各自的外部许可证或来源凭据；许可状态标记为 `[UNKNOWN]`。它们仅作为已授权的旧项目继承素材使用，不对外宣称为公共领域、CC0 或可独立再分发。

### 光明与黑暗结算音效（2026-09-23）

按本次用户要求，另从旧项目当前磁盘快照原样复制 `Assets/Resources/YuanQi/Battle/Audio/Resolution/Light.wav` 与 `Dark.wav` 及其 Unity `.meta`，旧项目保持只读。两段均为 48 kHz、双声道、16-bit PCM、2.8 秒；本项目对应的 `Resources/YuanQi/Battle/Audio/Resolution/<SkillId>` 在光明/黑暗的 `release` 事件播放。生成音频目录若以后启用同招式同事件候选，仍优先使用启用的候选。

| 素材 | SHA256 |
| --- | --- |
| `Light.wav` | `b9258e1cca3551d7e624502a2d9e17104700dd5be82234f3d328527aa73ef5dc` |
| `Dark.wav` | `58bd5b314348fc181be11b6f6d413ffa689300aeca93db1409e0ae580f147ce7` |

旧项目 `docs/action-feedback-coverage.md` 将该批招式音色描述为本地程序合成，但没有找到两份 WAV 各自的源工程或独立许可凭据；权利状态仍记为 `[UNKNOWN]`，仅作为本项目继承素材使用。两段文件未做编辑或响度重混，具体听感需在新 Player 中试听。

选枪音效使用独立 AudioSource，取消选牌会立即停止。上膛姿态约 0.84 秒：0.20 秒触发原音频，0.36 秒拉回、0.50–0.57 秒回弹；对应原片段约 0.15/0.35 秒的两次主要机械瞬态。音频文件未编辑；确认时保留已完成或正在进行的准备动作，不重复拔枪/上膛。

本纵向切片中单枪命中即为致命命中，因此不再播放低质量通用命中占位音。未来如加入非致命命中，必须先补充来源与许可证明确的专用音效。

## 已停用的原型生成音频

- `Resources/Audio/SingleGun/energy-charge.wav`
- `Resources/Audio/SingleGun/single-gun-fire.wav`
- `Resources/Audio/SingleGun/single-gun-impact.wav`

三段声音由本仓库 `Tools/AudioPipeline/build_single_gun_audio.py` 确定性生成，作者为本项目，没有使用第三方采样、旧项目音频或外部生成服务。它们保留为早期原型产物，不再被战斗运行时加载；本次不删除，以避免改动用户现有工作树。生成物随本项目采用相同许可证；若项目许可证尚未确定，则默认仅限本项目使用，不向外声称为公共领域或 CC0。固定生成参数与自动化测试保留了可复现性。

## 龙盾程序化音效（2026-10-07）

`Game/Battle/DragonSfx.cs` 由用户提供的同名脚本适配；原字节及 SHA-256 在 `Reference/VFX/DragonSfx.cs.source.txt` 和 `DragonShield-sources.json`。声音由 44.1 kHz 单声道振荡器、固定种子滤波噪声、包络及软限幅产生，不加载第三方采样、模型权重或外部音频文件。配方公式保留，生成的声音由 `DragonShieldKit.FxAudio` 每实例拥有、复用并在取消/销毁时停止释放；没有改音频管线、规则或既有龙爪/死亡声音资产。

播放入口为龙盾展开/成型、循环嗡鸣、电流噼啪、扫描脉冲、盾面实际受击、鳞片消散及挡爪凝现/挥动/散尘。脚本来源的独立许可凭据 [UNKNOWN]，本次仅按用户授权在本项目使用。PCM 与真实 Player 输出的验证结果见对应 WorkLog 和 `Generated/Acceptance/dragon-shield-20261007/`；技术结果不等于用户听感认可。

## 闪电龙爪合成声音（2026-10-07）

`Game/Battle/LightningClawSfx.cs`适配用户提供的脚本，原字节/哈希在`Reference/VFX/LightningDragonClaw-sources.json`。保留44.1kHz单声道振荡器、固定种子滤波噪声、包络和软限幅；无外部采样或模型服务。天雷凝爪、带电挥爪、落雷、撕地、散电与四个噼啪变体按电爪显式时间触发，格挡不触发落雷和撕地。每实例缓存AudioClip、停止和释放，随机选择不改Unity.Random；不重复原release/impact声音。来源许可独立凭据[UNKNOWN]，按用户授权用于本项目。技术PCM和Player输出检查不能替代用户对音色的评价。
