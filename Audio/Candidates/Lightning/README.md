# 闪电技能独立试听候选

依据 `Classic/Skills/Lightning.asset` 和 YHRS 电声音色规则制作。选择与结算拆成两个事件，避免选牌时提前播放雷击结果感。

- `lightning-selection-v1.wav`：0.735 秒，细小电火花叠加克制的短电弧充能；使用 spark v2 与 charge v2，结尾 90 ms 淡出。
- `lightning-resolution-v2.wav`：重新生成的推荐试听版，0.725 秒。使用无音高、无节拍 Prompt；采用起音直接的 strike v3，以及三条尾音中实测周期性最低、频谱最平坦的 arc-tail v2。
- `lightning-resolution-v1.wav`：用户反馈像华尔兹，已拒绝，仅保留来源与对照，不应导入游戏。
- 相邻 `provenance.json` 记录模型版本、Prompt、种子、规则、处理参数和 SHA-256。

当前推荐的选择音与 v2 结算音均为 44.1 kHz 单声道 PCM16，听感状态为 `pending`，许可状态为 `prototype-license-review-required`。它们位于 Unity 工程外，尚未导入或启用。
