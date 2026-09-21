# 单枪独立试听候选

用户要求：生成枪声不要放入游戏；游戏单枪继续使用原来的 `YuanQi_GunFire.mp3`。

- `original.wav`：上一轮生成的约 0.925 秒混音，原始来源见相邻 provenance。
- `smooth-tail.wav`：保持前 0.425 秒不变，从 0.425 秒开始做 0.5 秒 quarter-sine 淡出，平滑归零；不增加混响。
- `smooth-tail.provenance.json`：处理参数、哈希与技术指标。

这些文件在 Unity 工程外，不进入游戏构建。听感等待用户试听；未经用户新指示，不导入或启用。
