# 新 Agent 运行指南

本页给出可直接使用的入口。当前事实与下一步以 `HANDOFF.md` 和 `WorkLogs/` 最新记录为准；玩法内容见 `Design/CURRENT_STATE.md`，验证细节见 `Tools/Validation/README.md`。

## 工程入口

- Git 仓库根目录是本目录 `YuanQi_3D/`；唯一 Unity 工程是 `Unity/`，不要把仓库根目录作为 Unity 项目打开。
- Unity 版本由 `Unity/ProjectSettings/ProjectVersion.txt` 指定，当前为 `6000.6.0f1`。交互编辑时在 Unity Hub 打开 `Unity/`；运行批处理验证前先关闭该工程的 Editor。
- 旧项目 `D:\Code\codex\codex-work\元气` 只能读取。引用旧玩法时从 `Reference/OLD_PROJECT.md` 定位源码。

## 验证、构建、运行

从本仓库根目录运行以下命令。Unity 批处理验证和构建默认先经个人 skill `unity-test-queue` 领号排队；即使锁文件暂时不存在，也不要直接启动 `validate.py`。所有并发任务使用同一个本机队列数据库，队列按工程路径和号码排序。当前 Windows 环境的 `python` 指向 WindowsApps 别名；Codex 隔离终端也不能执行 WinGet 的 FFmpeg 链接。下列命令显式使用已验证的捆绑 Python 和 Conda FFmpeg。如果路径在新环境中不存在，用 Codex 的 `load_workspace_dependencies` 查 Python 路径，并按 `Tools/AudioPipeline/README.md` 核对 FFmpeg；队列脚本位于个人 skill 目录 `~/.codex/skills/unity-test-queue/scripts/queue.py`。

```powershell
rtk proxy powershell -NoProfile -Command '$env:YUANQI_FFMPEG="C:/Users/jacky/miniconda3/envs/GPTSoVits/Library/bin/ffmpeg.exe"; $py="C:/Users/jacky/.cache/codex-runtimes/codex-primary-runtime/dependencies/python/python.exe"; $queue="C:/Users/jacky/.codex/skills/unity-test-queue/scripts/queue.py"; & $py $queue run --project Unity -- $py Tools/Validation/validate.py test'
rtk proxy powershell -NoProfile -Command '$env:YUANQI_FFMPEG="C:/Users/jacky/miniconda3/envs/GPTSoVits/Library/bin/ffmpeg.exe"; $py="C:/Users/jacky/.cache/codex-runtimes/codex-primary-runtime/dependencies/python/python.exe"; $queue="C:/Users/jacky/.codex/skills/unity-test-queue/scripts/queue.py"; & $py $queue run --project Unity -- $py Tools/Validation/validate.py all'
```

- `test`：运行 Python 测试与 Unity EditMode、PlayMode 测试。
- `all`：依次配置现有场景、测试、构建 Windows Player；配置步骤可能更新 Unity 资产，运行前留意工作树状态。只需单独配置或构建时，脚本还接受 `configure`、`build`。
- 单独运行 `configure` 或 `build` 时，沿用上面的排队命令，只替换末尾的 `test` / `all`。Unity 编辑器安装位置不同时，在末尾追加 `--editor <Unity.exe绝对路径>`；`validate.py` 固定定位 `Unity/`。
- 入队后会显示号码和排队位置；用 `rtk proxy powershell -NoProfile -Command '$py="C:/Users/jacky/.cache/codex-runtimes/codex-primary-runtime/dependencies/python/python.exe"; & $py "C:/Users/jacky/.codex/skills/unity-test-queue/scripts/queue.py" status --project Unity'` 查队列。手动打开的 Editor 不领号，其 `Unity/Temp/UnityLockfile` 会让队首继续等待。若运行中的排队进程异常退出，按 skill 指引确认其验证子进程和 Unity Editor 都已退出、锁文件不存在后，再恢复该号码；不要因为等待时间长就删除锁文件或绕过队列。
- Codex 隔离终端中的 Unity 子进程可能无法连接本机 Unity Licensing Client，即使 Hub 显示 Personal 许可证已激活，也会以 198 和 `No valid Unity Editor license found` 退出。遇到此情况先核对 Hub 许可与日志，再通过获准的非隔离命令运行 Unity BatchMode；不要直接判定许可证失效。确认没有 Editor 进程后，才清理失败进程遗留的 `Unity/Temp/UnityLockfile`。
- 每次验证写入新的 `Generated/Validation/<UTC时间>/`，查看其中 `summary.json`、日志和测试 XML。构建成功后查看 `Builds/build-receipt.json`，可见程序是 `Builds/SingleGunSlice.exe`。源码改动后重新构建，不把旧 EXE 当成当前工作树的结果。

运行 `Builds/SingleGunSlice.exe` 时使用可见窗口，检查实际玩法、画面和声音。自动可见验收的 `-acceptanceCapture -acceptanceOutput <绝对输出目录>` 参数、结果文件和截图检查方式见 `Tools/Validation/README.md` 的“AI 运行验收”；无图形测试通过不等于视听验收。

## 找到下一步

- 当前项目状态：`Design/CURRENT_STATE.md`；近期进展与待办：`HANDOFF.md`、最新 WorkLog。
- 验证和构建细节：`Tools/Validation/README.md`；运行时工程：`Unity/Assets/`；资产制作：`Blender/`、`Tools/BlenderAutomation/README.md`。修改静态 `.blend` 前后按后者的阶段快照与四视角命令检查。
- 音效生成见 `Tools/AudioPipeline/README.md`。其 `Rules/Audio/` 和配方 Tag 是仍在使用的工具输入；其他开发任务不必运行 RuleResolver 或输出 Effective Rules。
- 完成任务后按 `AGENTS.md` 更新交接、另建 WorkLog，并只提交本任务相关文件。其他未提交工作不属于本任务。
