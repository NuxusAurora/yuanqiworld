# 闪电选择与结算音效候选（2026-09-22）

## 本次做了什么

- 核对 `Lightning.asset`：闪电为元素技能，消耗 2、攻防 2，可对他人或空目标；本轮没有据此改玩法。
- 加载根规则、Audio/SFX/Combat 路径规则，以及 Lightning 元素/声音 Tag；选择音额外叠加低强度声音 Tag，无规则冲突。
- 在 `recipes.json` 新增 `lightning.selection` 与 `lightning.resolution`。选择拆为 spark/charge，结算拆为 strike/arc-tail；每层用 TangoFlux 生成 2 个候选，共 8 个原始 WAV。
- 技术初选发现 selection spark v1 在目标窗口近乎静音，改用 spark v2 的 2.05 秒瞬态，并使用立即可读的 charge v2；结尾使用 90 ms 淡出。结算初选使用 strike v1 与 arc-tail v1。
- 最终独立候选保存到 `Audio/Candidates/Lightning/`，完整工作档案、原始/处理候选和试听页保存在 `Generated/Audio/lightning-selection-v1/`、`lightning-resolution-v1/`。未调用 import，不进入 Unity。
- 技术结果：选择音 0.735 秒、峰值 -3.51 dBFS；结算音 1.275 秒、峰值 -3.00 dBFS；均为 44.1 kHz 单声道 PCM16、非静音、无削波。音频管线测试 12/12 通过。主观听感仍为 pending。
- 新增闪电 cue 后，原时长测试暴露出依赖清单首项的脆弱假设；根因是测试修改首项却计划 `battle.shot`，现改为按 cue ID 定位并验证通过。

## 下一步是什么

用户试听选择音与结算音，反馈瞬态强弱、层次、尾音和是否符合闪电气质。认可后再决定是否导入 Unity；选择音接入需要新增通用选牌音频回调，结算音可使用现有 `Lightning/release` 事件。未经确认保持独立候选和 listening pending。
