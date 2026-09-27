# 偷渡海滩接入冒险与划船上岸（2026-09-27）

## 本次做了什么

- 主房间原冒险门接入偷渡海滩：靠近按 E 开门，穿过门口进入；海滩按 B 返回。保留原 AI 门流程。
- 新增 22 秒划船、靠岸、起身与步行上岸开场。连续长按 Space 1.2 秒跳过，松开重置进度；字幕和跳过进度在独立界面显示。
- 正常结束和跳过共用恢复路径，恢复碰撞、镜头、原 Animator 和玩家操作；跳过时按住的 Space 不会误触发跳跃。上岸阶段按地形高度落脚。
- 沿用原角色及 Idle/Walk/Run、移动、跑步、跳跃与镜头控制；划船使用现有骨骼的附加姿势。未替换原动作资产。完整 EditMode 测试会生成资产，测试后已恢复任务开始时的 Animator 原始字节，并恢复测试改动的发光材质。
- EarthBuilder 独立展示场景保留；编辑器从该场景生成冒险版本，主程序包含新场景。加入场景切换测试、开场生命周期测试和真实 Player 验收入口。
- 更新 RUNBOOK、工具说明及 Design/BEACH_ADVENTURE_INTEGRATION.md。当前包含环境探索和原有两句剧情，尚未添加本关战斗、存档或进度系统。

## 验证与证据

- 完整 EditMode：167/167 通过，`Generated/Validation/beach-adventure-editmode.xml`。
- 完整 PlayMode：112/112 通过，`Generated/Validation/beach-adventure-playmode.xml`。
- 地形落脚调整后专项 PlayMode：3/3 通过，`Generated/Validation/beach-adventure-focus-final.xml`。
- 最终 Windows 主程序构建成功，Unity 队列 #134；日志 `Generated/Validation/20260927T163218663799Z/build.log`，程序 `Builds/SingleGunSlice.exe`。
- 最终真实 Player 验收退出码 0，`Generated/Acceptance/beach-adventure-complete/result.txt` 为 PASS，保存 15 张截图。覆盖冒险门、自然上岸、原走跑、剧情、返回与重入、短按不跳过、松开重置、持续长按跳过、跳过后无误跳和松开后的正常跳跃。人工检查划船、上岸、字幕与跳过进度截图；功能测试不代替视觉检查。
- 解耦检查：15 个 asmdef 无循环；编辑器负责场景组装，运行时通过显式引用操作场景对象；过场清理 UI 并恢复角色状态。没有引入对外部 EarthBuilder 进程的运行时依赖。
- 已有音频工具测试仍有 1 项失败：`Tools/AudioPipeline/test_audio_pipeline.py:79` 的 `test_ffmpeg_trim_eq_gain_and_loop_have_real_audio`，预期 1 秒、实际 0.9 秒；该组 12/13 通过。本次没有修改音频工具，不能宣称全部项目检查通过。
- 保留任务开始前的角色 Animator、YuanChuTerrainSlice Build Settings 条目与地形/桥梁未提交工作；只提交本次文件和 Build Settings 中新增的冒险条目。

## 下一步是什么

- 在主房间进入冒险，实际体验镜头节奏与划船姿势；根据反馈调整表现。
- 后续单独确认港口前哨玩法、战斗和存档范围，再继续接入。
- 音频工具时长测试作为独立问题处理。
