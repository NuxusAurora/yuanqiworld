# 元气本地分层音效管线

## 守卫枪声与走跑脚步（2026-09-28）

本批使用 `build_locomotion_audio.py` 与 `foley-recipes.json`：守卫枪声由项目已有 `YuanQi_GunFire.mp3` 的主体及低通尾音混合，脚步为固定种子的鞋跟/鞋底分层合成，不依赖生成模型。仍按配方读取 `Rules/Audio/` 和 Tag，并记录 RuleResolver 结果、来源与许可、脚本/配方/声音 SHA256。最初 TangoFlux 尝试缺少 `google/flan-t5-large` 离线权重，未产生或采用任何模型声音。

```powershell
rtk proxy python -X utf8 Tools/AudioPipeline/build_locomotion_audio.py
rtk proxy python -X utf8 -m unittest discover -s Tools/AudioPipeline -p 'test_*.py' -v
rtk proxy uv run --python 3.11 --with PyAudioWPatch python Tools/AudioPipeline/record_player.py --player Builds/SingleGunSlice.exe --mode locomotion --output Generated/Acceptance/locomotion-audio-new
```

成品与来源旁文件位于 `Unity/Assets/Resources/Audio/Locomotion/`；中间 WAV 与 FFmpeg 日志在 `Generated/Audio/locomotion-foley/`。三段成品是 44.1 kHz、mono PCM16；守卫枪声 0.74 秒，两种脚步各 0.24 秒。Unity 导入设置为 PCM、预加载、保留采样率；重建 WAV 不改已有 `.meta`。

`GunshotAudio` 统一维护守卫枪声加载与 8～180 米渐进自定义衰减。`FootstepAudio` 消费实际位移/接地/游戏时间，不反向驱动移动，不消耗玩法随机数；主角走/跑半步长使用来源动画标定 0.5569/1.3526 米，左右短音交替，巡逻/追击复用同一音效组件。空中、阻挡、暂停、传送、死亡和禁用时不累积补播。当前使用通用鞋底声音，未加入分地表材质或完整声学传播模拟。

Unity 队列中的 PlayMode 筛选为 `AdventureAudioTests`。构建后 `-locomotionAudioReview <全新绝对目录>` 用真实输入验证主房间/世界走跑与暂停、空中静音，随后在隔离守卫夹具中播放 8/24/60/120 米的真实枪声；输出 `audio-events.csv`、`world-motion.csv`、`world-walk.png` 与 `result.txt`。移动区间按模拟时间累计，总超时按真实时间检查。上面的 `record_player.py --mode locomotion` 同时记录扬声器回环，未开启麦克风；系统其他声音也会进入回环，测量前需核对背景污染。流程 PASS、录音/波形检查与主观听感分别记录，来源 `listening` 保持 pending。

技能/场景源文件 → 音频规则配置 → Codex 编写声音分层 → 每层英文 Prompt → TangoFlux 多候选 → FFmpeg → 最终 WAV → Unity 技能事件。规则配置仍由 RuleResolver 读取，这只是音频生产的技术依赖，不是普通 Agent 任务的强制流程。

音乐/环境分支可用 Stable Audio Open 1.0。模型在已有 Conda 环境独立进程内运行，默认离线，只读原安装与缓存；旧音效保留为回退。

## 快速使用

在 `YuanQi_3D/` 执行：

当前 Codex 环境若 `python` 指向 WindowsApps 别名，使用项目 `RUNBOOK.md` 中已核对的 Python 路径替换下列命令中的 `python`。

```powershell
rtk proxy python -X utf8 Tools/AudioPipeline/audio_pipeline.py doctor
rtk proxy python -X utf8 Tools/AudioPipeline/audio_pipeline.py build --cue battle.shot --work Generated/Audio/my-shot
```

`build` 执行 plan → generate → process → 初始 selection → mix → review → import。每层初选 v1，只作为技术候选，**不会写成试听通过，也不会自动启用新导入声音**。初选不代表模型评分或人工优选。再次运行复用哈希一致的成功 WAV，失败任务重试。清单变化导致旧 selection 失效时，另开 work 目录或更新 selection 中的 job ID。

打开工作目录的 `review.html` 对比各层原始 WAV、处理候选与最终混音；编辑 `selection.json` 中各层 `job`、`offset`（秒）、`mix_gain_db`。可加 `processing` 覆盖裁切/EQ/淡化等参数，直接重混，不重新调用模型。例如 `"processing": {"start": 2.065, "duration": 0.65}`。实际试听后可写 `listening: passed` 与 notes。随后：

```powershell
rtk proxy python -X utf8 Tools/AudioPipeline/audio_pipeline.py mix --work Generated/Audio/my-shot
rtk proxy python -X utf8 Tools/AudioPipeline/audio_pipeline.py review --work Generated/Audio/my-shot
rtk proxy python -X utf8 Tools/AudioPipeline/audio_pipeline.py import --work Generated/Audio/my-shot
rtk proxy python -X utf8 Tools/AudioPipeline/audio_pipeline.py enable --cue battle.shot
```

`enable` 只启用原型，不会把 pending 改成 passed；`disable --cue battle.shot` 恢复旧枪声。Editor 菜单 `YuanQi3D → Audio → Candidate Library` 可试听最终 WAV、启停和记录听感验收。改完需重新进入 Play，独立程序需重新构建并重启。

各阶段可单独执行：`plan / generate / process / select / mix / review / import`。`--cue all` 表示清单中的示例，不代表全游戏所有技能。清单覆盖枪声、上膛、元气、命中、双刀、闪电选择/结算、UI、环境和音乐；已真实生成单枪、音乐与闪电候选。闪电的采用混音保存在 `Audio/Candidates/Lightning/`，在试听确认前不导入 Unity。

## Codex 制作新技能

1. 阅读当前技能资产、场景描述、既有动作事件及旧项目来源。未确认设定标 `[UNKNOWN]`；`source` 指向已核对的源文件，计划记录其 SHA256。不要根据技能名捏造数值、角色声线或剧情。
2. 拆解声音组成。准备、发射、命中是不同 cue/event；同一事件可分成瞬态、主体、尾音多个 layer。**命中不能提前混进发射音**，否则落空也有命中声。
3. `target` 指向 `Rules/Audio/` 下的类别/战斗/具体技能规则路径；`tags` 叠加元素、强度、角色声音规则。音频任务内部保存加载顺序、来源哈希和解析结果，冲突阻止生成；不要求在普通任务报告中另存一份 Effective Rules。
4. `audio.prompt.*` 的英文条目追加到每层 Prompt。声音 Tag 示例：`Rules/Tags/Audio/YuanQi.md`、`Lightning.md`、`LowIntensity.md`、`Zero.md`。玩法元素 Tag 可同时保留，但只标识元素的旧 Tag 不自动捏造音色。原 PowerTier 尚为占位，声音强度不冒充已确认玩法数值。
5. Codex 在 `recipes.json` 写各层英文声学描述、时长、种子、候选数和处理参数。该清单是可审查的设计输入；脚本不另调云端 LLM，也不会自动理解未经阅读的技能文件。
6. 试听后在 selection 选择候选、覆盖裁切起点、时序与音量，再混音与导入。selection.processing 会生成独立 selected WAV，原 WAV 和原候选保留。recipe 默认处理参数计入任务 ID，直接修改 recipe 会产生新任务；已有素材的剪辑应使用 selection.processing。

层配置示例：

```json
{
  "id": "body-tail",
  "prompt": "One low gunshot thump with a brief metallic decay",
  "duration": 3,
  "offset": 0.025,
  "mix_gain_db": -6,
  "processing": {
    "start": 0, "duration": 0.9, "channels": "mono", "fade_ms": 15,
    "highpass": 35, "lowpass": 2200, "gain_db": 0,
    "eq": {"frequency": 120, "gain_db": 2}
  }
}
```

## FFmpeg 与来源记录

音频处理优先使用环境变量 `YUANQI_FFMPEG` 指向的 `ffmpeg.exe`，未设置时才查 PATH；`doctor` 使用相同入口。2026-09-23 核对时当前环境可使用 PATH 中的 FFmpeg；此前记录的 `C:\Users\jacky\miniconda3\envs\GPTSoVits\Library\bin\ffmpeg.exe` 已不存在，不能再设为 `YUANQI_FFMPEG`。完整验证命令见项目 `RUNBOOK.md`；其他机器可使用有效的显式路径或 PATH 中的 FFmpeg。

- 原始 `raw.wav` 是浮点 WAV，保留模型未归一化输出。
- 每层：裁切 → 时间归零 → 44.1 kHz → 高/低通与 EQ → 增益 → 淡入淡出 → 延迟补偿限幅 → PCM16。
- 混音：每层独立增益/延时 → amix → 最终峰值限幅；SFX 默认上限 -3 dBFS，音乐/环境 -9 dBFS。这是峰值余量，**不是 LUFS 响度归一化**。
- 循环：按 44.1 kHz 采样点裁取尾与头，分别线性淡出/淡入后重叠混合，再旋转接缝；成品长度减少一个 crossfade 时长（舍入到采样点）。避免等长短片段经 acrossfade 产生空接缝。不保证和声/节拍自然，仍需试听。
- 静音、无效时长、越界裁切、削波、源哈希变化会报错。模型与 FFmpeg 日志留在对应目录。

```text
Generated/Audio/<任务>/
  plan.json                      # 任务、Prompt、YHRS、模型版本与许可
  jobs/<cue.layer.variant.hash>/  # raw / processed / job / state / quality / logs
  selection.json                 # 候选、各层时序与音量
  mixes/<cue.hash>/               # final.wav、provenance.json
  mixes.json
  review.html
Unity/Assets/Resources/GeneratedAudio/
  catalog.json
  <cue.contenthash>.wav
  <cue.contenthash>.provenance.json
```

Generated 是 Git 忽略的本地生产档案；采用的 WAV、来源 JSON 和 Unity `.meta` 纳入提交。同一文件保留 `.meta`，内容变化生成新文件并默认禁用。旧版本不自动删除，确认无引用后按明确路径清理。

## Unity 事件契约

| 事件 | 触发位置 |
| --- | --- |
| `SingleGun / prepare` | 原上膛动作回调，动作约 0.20 秒；取消即停止 |
| `技能名 / fire` | 每发实际枪弹发射同帧，多枪逐发触发，回退 `battle.shot` |
| `Energy / charge` | 元气蓄力动作开始 |
| `技能名 / impact` | 枪弹抵达且结算 Hit；双刀在已有 0.55 秒接触点 |
| `DoubleBlade / release` | 双刀动作开始 |
| `技能名 / death` | 原倒地判定位置，回退旧倒地声 |

其他尚无专属动画的技能只在结算时刻触发 release/impact，不宣称动画帧同步。后续动作可调用 `GameAudioEmitter.PlayCue(string)` 绑定 Animation Event 或场景触发，避免与已有事件重复播放。组件有单次音和独立循环通道，禁用即停止；场景音乐可调用 `PlayCue("music.exploration")`，目录中该 cue 需启用。

按 `skill + eventName` 优先查找，再查通用 cue ID；禁用/缺失资源回退旧音或无声。`BattleAudioLibrary` 原四个引用不变。等待完整结算声音后才允许推进；取消/退出清理。`AudioPlayed` 事件用于时序验证。

## 本机环境与许可

默认 Python：`~/miniconda3/envs/tangoflux/python.exe`、`~/miniconda3/envs/stableaudio/python.exe`；可用 `YUANQI_TANGOFLUX_PYTHON` / `YUANQI_STABLEAUDIO_PYTHON` 覆盖。缓存遵守 `HF_HUB_CACHE` / `HF_HOME`；缺权重明确报错。

TangoFlux 最多 30 秒；Stable Audio Open 1.0 最多 47 秒，不是原生长曲模型。音乐用经过试听的循环片段长时间播放。本机 BF16 已在 RTX 5060 Laptop 8 GB 实测；单批串行，不同时启动多个生成命令。Stable Audio 冻结 T5 未注册为子模块，worker 显式统一 BF16，修复本地 Transformers SDPA 的 FP16 溢出，不修改安装包。

- [TangoFlux 模型卡](https://huggingface.co/declare-lab/TangoFlux)：非商业研究限制及关联许可，不能标为可自由商用素材。
- [Stable Audio 模型卡](https://huggingface.co/stabilityai/stable-audio-open-1.0) 与 [License](https://huggingface.co/stabilityai/stable-audio-open-1.0/blob/main/LICENSE.md)：适用条件随素材记录，本任务未核验用户商业资格。

导入统一标记 `prototype-license-review-required`。启用原型不等于许可审核或正式发行就绪。

## 验证

```powershell
rtk proxy python -X utf8 -m unittest discover -s Tools/AudioPipeline -p 'test_*.py' -v
rtk proxy python -X utf8 Tools/Validation/validate.py all
rtk proxy uv run --python 3.11 --with PyAudioWPatch python Tools/AudioPipeline/record_player.py --player Builds/SingleGunSlice.exe --output Generated/Acceptance/audio-review-unique
```

最后一条运行可见 Player，逐条播放所有导入候选（含禁用），循环跨接缝播放两遍，记录扬声器回环、DSP 时间与日志。输出目录必须是新目录；`--mode gameplay` 改为原有世界→战斗→返回验收。只采集扬声器回环，不打开麦克风；其他应用声音可能混入。

`PLAYBACK_COMPLETE` 只代表流程结束。录音非静音、片段匹配、自动测试、构建与主观试听分别记录；示例听感仍为 pending。

旧 `build_single_gun_audio.py` 只保留历史三段程序合成工具，不承担新 AI 管线。
