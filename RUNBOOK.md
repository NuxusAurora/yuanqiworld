# 新 Agent 运行指南

本页给出可直接使用的入口。当前事实与下一步以 `HANDOFF.md` 和 `WorkLogs/` 最新记录为准；玩法内容见 `Design/CURRENT_STATE.md`，验证细节见 `Tools/Validation/README.md`。

## 工程入口

- Git 仓库根目录是本目录 `YuanQi_3D/`；唯一 Unity 工程是 `Unity/`，不要把仓库根目录作为 Unity 项目打开。
- Unity 版本由 `Unity/ProjectSettings/ProjectVersion.txt` 指定，当前为 `6000.6.0f1`。交互编辑时在 Unity Hub 打开 `Unity/`；运行批处理验证前先关闭该工程的 Editor。
- 旧项目 `D:\Code\codex\codex-work\元气` 只能读取。引用旧玩法时从 `Reference/OLD_PROJECT.md` 定位源码。

## 验证、构建、运行

从本仓库根目录运行以下命令。当前 Windows 环境的 `python` 指向 WindowsApps 别名；Codex 隔离终端也不能执行 WinGet 的 FFmpeg 链接。下列命令显式使用已验证的捆绑 Python 和 Conda FFmpeg。如果路径在新环境中不存在，用 Codex 的 `load_workspace_dependencies` 查 Python 路径，并按 `Tools/AudioPipeline/README.md` 核对 FFmpeg。

```powershell
rtk proxy powershell -NoProfile -Command '$env:YUANQI_FFMPEG="C:/Users/jacky/miniconda3/envs/GPTSoVits/Library/bin/ffmpeg.exe"; & "C:\Users\jacky\.cache\codex-runtimes\codex-primary-runtime\dependencies\python\python.exe" Tools/Validation/validate.py test'
rtk proxy powershell -NoProfile -Command '$env:YUANQI_FFMPEG="C:/Users/jacky/miniconda3/envs/GPTSoVits/Library/bin/ffmpeg.exe"; & "C:\Users\jacky\.cache\codex-runtimes\codex-primary-runtime\dependencies\python\python.exe" Tools/Validation/validate.py all'
```

- `test`：运行 Python 测试与 Unity EditMode、PlayMode 测试。
- `all`：依次配置现有场景、测试、构建 Windows Player；配置步骤可能更新 Unity 资产，运行前留意工作树状态。只需单独配置或构建时，脚本还接受 `configure`、`build`。
- 脚本固定定位 `Unity/`，默认寻找同版本 Unity Editor；安装位置不同时传 `--editor <Unity.exe绝对路径>`。若项目仍被 Editor 打开，脚本会因 `Unity/Temp/UnityLockfile` 拒绝运行。
- Codex 隔离终端中的 Unity 子进程可能无法连接本机 Unity Licensing Client，即使 Hub 显示 Personal 许可证已激活，也会以 198 和 `No valid Unity Editor license found` 退出。遇到此情况先核对 Hub 许可与日志，再通过获准的非隔离命令运行 Unity BatchMode；不要直接判定许可证失效。确认没有 Editor 进程后，才清理失败进程遗留的 `Unity/Temp/UnityLockfile`。
- 每次验证写入新的 `Generated/Validation/<UTC时间>/`，查看其中 `summary.json`、日志和测试 XML。构建成功后查看 `Builds/build-receipt.json`，可见程序是 `Builds/SingleGunSlice.exe`。源码改动后重新构建，不把旧 EXE 当成当前工作树的结果。

运行 `Builds/SingleGunSlice.exe` 时使用可见窗口，检查实际玩法、画面和声音。自动可见验收的 `-acceptanceCapture -acceptanceOutput <绝对输出目录>` 参数、结果文件和截图检查方式见 `Tools/Validation/README.md` 的“AI 运行验收”；无图形测试通过不等于视听验收。

## 找到下一步

- 当前项目状态：`Design/CURRENT_STATE.md`；近期进展与待办：`HANDOFF.md`、最新 WorkLog。
- 验证和构建细节：`Tools/Validation/README.md`；运行时工程：`Unity/Assets/`；资产制作：`Blender/`、`Tools/BlenderAutomation/README.md`。修改静态 `.blend` 前后按后者的阶段快照与四视角命令检查。
- 音效生成见 `Tools/AudioPipeline/README.md`。其 `Rules/Audio/` 和配方 Tag 是仍在使用的工具输入；其他开发任务不必运行 RuleResolver 或输出 Effective Rules。
- 完成任务后按 `AGENTS.md` 更新交接、另建 WorkLog，并只提交本任务相关文件。其他未提交工作不属于本任务。
