# 实机宣传片录制

仅 `-gameplayPromo <全新绝对帧目录>` 启用 `GameplayPromoShowcase` 和 `PromoFrameRecorder`。普通入口不创建录制对象。使用可见窗口，当前角色/原场景/原动画/原 UI/原音效；不生成替代游戏画面或声音。

## 当前镜头

按用户 2026-10-07 最终修订：主房间重生 → **4 秒一圈** → 脚部到头部 → 直接回正常游戏视角 → 单机原 UI 下走/跑/跳/真实瞄准扣弹射击 → 现有海崖高空全景/快速拉近 → 固定俯视。原全息卡牌保持主角前方根节点位置和朝向，不为拍摄旋转。依次 Energy/Energy、SingleGun/Light、Light/Dark，第三回合击杀并保留死亡钟声尾音。

单机使用临时 Slot 0，不写用户存档。人机夹具预置双方选择，结算/动画/弹丸/VFX/声音均走实际游戏逻辑。当前海崖不是完整岛屿，用户已确认先用现有全景。

## 录制与编码

从仓库根目录运行。当前完整独立 Player 为 `Generated/Acceptance/gameplay-promo-audio/PlayerFinal/SingleGunSlice.exe`，通过 Unity 队列 #305 标准构建取得。修改 Unity 源后再按 RUNBOOK 排队构建，并在同一个队列命令内复制完整独立 Player；本次构建助手保存在 `Generated/Validation/gameplay-promo-audio/build_and_copy.py`。仅复录时不需要重建。

```powershell
rtk proxy uv run --python 3.11 --with PyAudioWPatch python Tools/Capture/record_gameplay_promo.py --player Generated/Acceptance/gameplay-promo-audio/PlayerFinal/SingleGunSlice.exe --output Generated/Acceptance/gameplay-promo-audio/take-next
rtk proxy uv run --python 3.11 --with numpy --with scipy python Generated/Validation/gameplay-promo-audio/analyze_audio.py take-next
rtk proxy python -X utf8 Tools/Capture/assemble_gameplay_promo.py --recording Generated/Acceptance/gameplay-promo-audio/take-next --output C:/Users/jacky/Desktop/作品宣传片/yuanqi-gameplay-next.mp4 --audio-latency <该次分析的measuredOutputLatencySeconds>
rtk proxy python -X utf8 -m unittest discover -s Tools/Capture -p 'test_*.py' -v
```

需要新构建时先执行下例，再将录制命令的 `--player` 改为新 `Player-next/SingleGunSlice.exe`。目的目录必须尚不存在；助手在开始构建前检查，避免覆盖旧 Player。

```powershell
rtk proxy python C:/Users/jacky/.codex/skills/unity-test-queue/scripts/queue.py run --project Unity -- rtk proxy python -X utf8 Generated/Validation/gameplay-promo-audio/build_and_copy.py --destination Generated/Acceptance/gameplay-promo-audio/Player-next
```

录制器开启默认扬声器 **WASAPI 输出回环**，不打开麦克风，不修改系统音量。帧与音频使用 UTC；保留连续 PCM，不对设备时间戳毫秒抖动插零/删采样。仅初始设备偏移、真正省略的静音间隔和结束静音补齐；音频时钟回退或 PortAudio 异常明确失败。`audio-packets.csv`、`capture.json` 保存采样计数和来源。录制约一分钟并自动退出；必须检查 `frames/result.txt` 为 PASS、Player 退出 0、captureError 为空、discardedFrames=0，再检查画面和声音。

编码器按每帧实际 UTC 差编码 1280×720/30fps H.264 + AAC；仅硬切加载空隙，并对音频做同样的裁切。`--audio-latency` 补偿当次测得的设备/DSP 输出延迟，不能把本次约 0.1635 秒套用到所有设备。默认 `--audio-gain-db -4` 留出 AAC 重建峰值余量；没有替换/合成游戏音效。现有视频拒绝覆盖，输出旁有封面；完整解码、音视频时长差、无黑帧和 faststart 检查写入 `assembly.json`。

## 证据与边界

- 最终录制：`Generated/Acceptance/gameplay-promo-audio/take-04/`，原帧、事件、每帧相机、原音轨、素材相关性、编码及最终核验回执均保留。前三拍仅用于诊断，不交付。
- 本次复查助手/镜头配置/构建与视觉证据：`Generated/Validation/gameplay-promo-audio/`。`review_frames.py` 和 `verify_movie.py` 当前输入为 take-04；其他版本须调整输入。自动波形/编码检查不等于主观试听认可。
- Diagnostics 单向调用既有 Flow/World/Battle/UI/Audio；正常模块不依赖录制。录制器负责临时画面、UI 显隐、相机约束和时间记录；游戏模块负责真实输入、资源/玩法/原菜单和声音。销毁时恢复输入设备/帧设置及录制器拥有的 Canvas 状态，解除事件订阅。
- 截图和实际渲染会带来帧率波动。最终取帧中位间隔约 34.3ms，最慢单帧约 596ms，按真实时间保留，没有把输出 30fps 等同于所有源帧稳定 30fps。

本次交付与完整结果见 `WorkLogs/2026-10-07-04-gameplay-promo-audio.md`。
