# 修复 Windows 程序窗口最大化（2026-09-19）

## 本次做了什么
- 查明 Unity Player 设置 `resizableWindow: 0` 会使程序窗口无法最大化；改为 `1`。
- 重新构建 Windows Player：`rtk proxy python Tools/Validation/validate.py build` 成功，证据在 `Generated/Validation/20260919T142704967016Z/`，程序为 `Builds/SingleGunSlice.exe`。
- 本轮未进行人工点击最大化按钮的视觉验收。

## 下一步是什么
- 启动新构建的 `Builds/SingleGunSlice.exe`，点击标题栏最大化按钮，确认窗口充满屏幕且画面正常缩放。
