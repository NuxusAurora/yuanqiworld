# 偷渡海滩制作与查看

## 直接查看

本机程序：`Builds/StowawayBeach/StowawayBeach.exe`。

- WASD 移动，按住右键转动镜头，Shift 跑步，空格跳跃。
- E 循环阅读旧版海滩的两段剧情；它是本场景展示，不写入冒险存档。
- Tab 切换步行/飞行；飞行时 Q/E 升降。R 回到登陆点，Esc 释放鼠标。
- 向港口走至两根灯柱之间是本场景路线终点，没有冒充已实现的哨所战斗。

Unity 中打开 `Assets/StowawayBeach/Generated/StowawayBeach.unity`。源模型和代码可编辑，烘焙场景可由菜单 `YuanQi3D > Stowaway Beach > Generate Level` 重建。**重建替换本关 Generated 目录**；需要永久保留的改动应写回源模型、输入或生成器。生成结果、Player 和验证日志不纳入版本控制；首次检出后先生成。

## 入口与来源

- `Tools/StowawayBeach/prepare_inputs.py`：生成 256 m、1025×1025 的高度图和 JSON，并从本机 `D:/tool/earth-builder` 固定项目内 Editor 适配版本。普通重建无需重新运行此步骤：输入与适配代码已纳入版本控制。
- `Unity/Assets/StowawayBeach/Editor/EarthBuilder/PROVENANCE.json`：实际源文件的 SHA-256 与适配说明。原工具不修改。
- `build_coastal_kit.py`：Blender 六件资产。`Blender/Environment/StowawayBeach/` 是 .blend、四视图和尺寸报告；`Unity/Assets/StowawayBeach/Models/` 是 FBX 交接资产。
- `Unity/Assets/StowawayBeach/Editor/BeachLevelBuilder.cs`：调用 earth-builder 的高度图生成流程，随后添加地表、海面、资产、港口、照明与角色。
- `Unity/Assets/StowawayBeach/Runtime/`：独立探索控制、海面和天空 shader；无战斗/存档依赖。
- 旧项目出处、原创布景推断及解耦约定见 `Design/STOWAWAY_BEACH.md`。

## 重建与验证

以下命令从 `YuanQi_3D/` 执行。Python 显式采用有 NumPy/Pillow 的捆绑运行时；PATH 中的另一 Python 缺 NumPy。

```powershell
rtk proxy C:/Users/jacky/.cache/codex-runtimes/codex-primary-runtime/dependencies/python/python.exe -X utf8 Tools/StowawayBeach/prepare_inputs.py
rtk proxy "C:/Program Files/Blender Foundation/Blender 5.2/blender.exe" --background --factory-startup --python-exit-code 1 --python Tools/StowawayBeach/build_coastal_kit.py
rtk proxy "C:/Program Files/Blender Foundation/Blender 5.2/blender.exe" --background --factory-startup --python-exit-code 1 --python Tools/StowawayBeach/verify_fbx.py
rtk proxy C:/Users/jacky/.cache/codex-runtimes/codex-primary-runtime/dependencies/python/python.exe C:/Users/jacky/.codex/skills/unity-test-queue/scripts/queue.py run --project Unity -- "C:/Program Files/Unity/Hub/Editor/6000.6.0f1/Editor/Unity.exe" -batchmode -quit -projectPath Unity -executeMethod YuanQi.StowawayBeach.Editor.BeachLevelBuilder.Build -logFile D:/Code/codex/codex-work/yuanqiworld/YuanQi_3D/Generated/Validation/stowaway-beach/rebuild.log
```

`Build` 同时生成和检查，不改变正式游戏的 EditorBuildSettings；结果是专用 `Builds/StowawayBeach/StowawayBeach.exe`。只做场景生成可调用 `BeachLevelBuilder.Generate`，已有场景检查可调用 `BeachLevelBuilder.Verify`，同样使用 Unity 队列。

可见 Player 自动验证：

```powershell
rtk proxy powershell -NoProfile -Command "& 'D:/Code/codex/codex-work/yuanqiworld/YuanQi_3D/Builds/StowawayBeach/StowawayBeach.exe' -screen-fullscreen 0 -screen-width 1440 -screen-height 900 -beachReview 'D:/Code/codex/codex-work/yuanqiworld/YuanQi_3D/Generated/Acceptance/stowaway-beach-review' -logFile 'D:/Code/codex/codex-work/yuanqiworld/YuanQi_3D/Generated/Validation/stowaway-beach/player-review.log'"
```

检查进程退出码、`result.txt`、`STOWAWAY_BEACH_PLAYER_PASS`，并实际打开八张环境截图及一张游戏 UI 截图。自动流程用 CharacterController 沿七段路线逐帧移动，并非只检查锚点高度。它不代表真人键鼠手感或性能预算通过。Editor 批处理首帧可能在 shader 热身时颜色未稳定，最终视觉以 Player 捕获为准。

Shader 构建错误可能未导致 Unity 的 BuildReport 失败，因此还须检查日志中的 `Shader error`；本生成器对两件自定义 shader 使用 `ShaderUtil.ShaderHasError` 阻止错误结果被标记成功。
