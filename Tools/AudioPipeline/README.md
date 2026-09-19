# 音频管线

`build_single_gun_audio.py` 只使用 Python 标准库，以固定参数和随机种子合成元气蓄力、单枪发射、单枪命中三段原创 PCM16 单声道 WAV。测试核对 44100 Hz、时长、峰值安全范围和三段内容互异。

```powershell
rtk py -3 -m unittest Tools.AudioPipeline.test_build_single_gun_audio -v
rtk py -3 Tools/AudioPipeline/build_single_gun_audio.py
```

Unity 输出位于 `Unity/Assets/Resources/Audio/SingleGun/`。音频生成测试不替代 Unity 运行时试听。
