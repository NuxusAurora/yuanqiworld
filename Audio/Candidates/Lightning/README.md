# 闪电技能独立试听候选

依据 `Classic/Skills/Lightning.asset` 和 YHRS 电声音色规则制作。选择与结算拆成两个事件，避免选牌时提前播放雷击结果感。

- `lightning-selection-v1.wav`：0.735 秒，细小电火花叠加克制的短电弧充能；使用 spark v2 与 charge v2，结尾 90 ms 淡出。
- `lightning-resolution-v1.wav`：1.275 秒，紧凑雷击瞬态叠加分叉电弧与滋滋衰减；使用 strike v1 与 arc-tail v1。
- 相邻 `provenance.json` 记录模型版本、Prompt、种子、规则、处理参数和 SHA-256。

两条声音均为 44.1 kHz 单声道 PCM16，听感状态为 `pending`，许可状态为 `prototype-license-review-required`。它们位于 Unity 工程外，尚未导入或启用。
