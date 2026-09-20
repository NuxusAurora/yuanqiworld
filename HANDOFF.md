# 当前交接（2026-09-19）

## 本轮完成：Esc 释放世界场景鼠标控制

世界场景现可按 Esc 解除鼠标锁定并显示指针；点击游戏画面后重新捕获鼠标、恢复视角控制。主动释放后，窗口重新获得焦点也不会自动锁回。使用 Input System 按钮动作回调处理 Esc 与左键，界面提示同步更新。

用户已在实际程序中确认功能生效。`rtk proxy python Tools/Validation/validate.py all` 通过：EditMode 40/40、PlayMode 21/21、Windows Player 构建成功，证据 `Generated/Validation/20260920T050000456518Z/`。PlayMode 测试覆盖释放、失焦后保持释放、重新捕获的状态；Unity 测试环境中的虚拟键盘事件未用于证明实际按键，实际操作以用户验收为准。本轮记录：`WorkLogs/2026-09-19-16-escape-mouse-release.md`。

## 本轮修复：实体滚轮缩放幅度过小

用户反馈滚轮缩放没有生效。先发现用户运行中的游戏进程启动于旧版构建前，重启后确认新版界面；随后用 Windows 系统滚轮复现仍几乎无变化。诊断记录显示窗口聚焦、鼠标锁定且 `Gameplay/Zoom` 收到了滚轮值 `5`，但旧系数 `0.01` 仅将镜头从约 8.163 米改到 8.113 米。先前虚拟验收一次送入 `120`，因此掩盖了真实每格输入问题。现改为每格 0.3 米（5 格约 1.5 米），保留原 2.5–12 米限制与俯仰地面保护；虚拟验收改用实际量级的 5 格与 -10 格。临时诊断日志已移除。

验证：修复前新测试以 `6.99` 对期望 `6.7` 失败；修复后 `rtk proxy python Tools/Validation/validate.py all` 成功，EditMode 40/40、PlayMode 20/20、Windows Player 构建成功，证据 `Generated/Validation/20260920T040635870466Z/`。`Generated/Acceptance/zoom-wheel-fix-20260919-01/` 可见 Player 验收 PASS，包含拉近拉远及完整战斗返回。额外通过 `computer-use` 向最新打开的游戏窗口发送 Windows 系统滚轮：向前 5 格后角色明显放大，反向 5 格后缩回。最新程序仍在该世界场景中打开，构建源码摘要 `BUILD_SOURCE_MATCH`。

本轮记录：`WorkLogs/2026-09-19-15-wheel-zoom-sensitivity-fix.md`。旧版运行中的进程不会自动加载新构建的数据，更新后需重启程序；本轮已完成重启。

## 本轮完成：世界镜头滚轮缩放

`Gameplay/Zoom` 绑定 `<Mouse>/scroll`，世界场景在窗口聚焦且鼠标锁定时按滚轮纵向输入调整第三人称跟随距离：向前滚拉近、向后滚拉远，限制在 2.5–12 米。保留原有平滑跟随、自由环绕和仰视时的地面保护。世界界面提示已加入“滚轮缩放”。新增 EditMode 输入绑定和近远边界测试，以及可选 `-zoomReview` 可见程序验收截图。

验证：`rtk proxy python Tools/Validation/validate.py all` 成功，EditMode 40/40、PlayMode 20/20、Windows Player 构建成功；证据 `Generated/Validation/20260920T035707964836Z/`，构建源码摘要复核为 `BUILD_SOURCE_MATCH`。可见 Player `Generated/Acceptance/zoom-20260919-01/` 进程退出 0、`result.txt` 为 PASS、日志包含 `YHRS_ACCEPTANCE_PASS`。已查看默认、滚轮拉近、滚轮拉远截图；画面里的角色大小相应变化，后续世界移动、战斗及返回也通过。滚轮验收使用 Input System 虚拟鼠标输入，尚未做真人物理滚轮手感调节。

本轮记录：`WorkLogs/2026-09-19-14-world-camera-wheel-zoom.md`；最新程序 `Builds/SingleGunSlice.exe`。

## 本轮修复：手枪随手臂摆动、握持点与尺寸

删除 `CombatantPresentation.LateUpdate` 每帧强制枪朝向角色前方的覆盖，只在挂接时校准 FBX 轴向与 Prefab 握持角，之后完整继承右臂骨骼。v04 的 `WeaponSocket` 改到源雕塑右手心；武器的 `GripAnchor` 改到实际握把内部，装配时两点对齐。枪的游戏尺寸改为 0.45 倍（约 23.1 厘米长），采用 55° 下垂角，避免原水平枪尾进入护腕。同步重新生成游戏角色及枪的 Blend/FBX，已采用的源雕塑不变。开枪时先求值 Fire 姿态，再从同一实际枪口生成闪光和弹丸，避免沿用上一帧位置。

验证：`rtk proxy python Tools/Validation/validate.py all` 成功，EditMode 35/35、PlayMode 20/20、Windows Player 构建成功；证据 `Generated/Validation/20260920T034701908905Z/`。两个 Blender 资产测试均输出 `*_TEST_PASS`。新增测试先复现了枪相对手旋转漂移、约 51 厘米枪体、握持点偏移约 12 厘米；补充测试还复现了弹丸和闪光起点偏移约 19 厘米，最终全部通过。构建源码摘要与当前 Unity 文件一致。

可见 Player 验收：`Generated/Acceptance/pistol-20260919-03/`，进程退出 0、`result.txt` 为 PASS、日志包含 `YHRS_ACCEPTANCE_PASS`。已查看 Idle/Walk/Charge/Fire/Hit 各两张近景和实战开枪截图，枪随手摆动、尺寸收小，原枪尾穿入护腕现象已纠正。新增可选 `-weaponReview` 近景采样模式；Walk 在战斗场景采样，不代表世界角色已挂枪。第二次验收与后台测试同时运行时未收到虚拟移动输入而失败，最终单独运行的新目录验收通过，不使用失败截图作成功证据。

剩余美术限制：当前仍是刚性分件手部，手指保持简易张开手型，未精修闭合握枪与食指扣扳机；这与本轮枪体刚性随动修复区分记录。后续从 `Tools/BlenderAutomation/build_zero_v04_game_character.py` 细化握枪手型，再用 `-weaponReview` 复查。最新程序 `Builds/SingleGunSlice.exe`；本轮记录 `WorkLogs/2026-09-19-13-pistol-hand-follow.md`。

## 本轮修复：Windows 窗口最大化

Unity Player 的 `resizableWindow` 原为 0，导致 Windows 程序窗口无法最大化。现已在 `Unity/ProjectSettings/ProjectSettings.asset` 中改为 1，并重新构建 `Builds/SingleGunSlice.exe`。`rtk proxy python Tools/Validation/validate.py build` 成功，构建记录位于 `Generated/Validation/20260919T142704967016Z/`。本轮尚未用人工点击新程序的最大化按钮进行视觉验收。

本轮工作记录：`WorkLogs/2026-09-19-12-window-maximize.md`。

## 本轮修复：行走动画停止

`ZeroV04Game.fbx` 的 `Walk` 原先导入为非循环片段，角色持续移动时动画停在第一轮末帧。现已在 `YuanQi3DSliceScaffold.EnsureZeroV04Visual` 的导入流程中确保 `Walk.loopTime` 为 true，并更新 FBX 的 `.meta`。世界移动速度驱动和战斗流程未改。

新增 EditMode 导入循环检查及 PlayMode 多轮步态检查。修复前两项均复现失败（运行时腿部角度变化为 0°）；修复后 `rtk proxy python Tools/Validation/validate.py all` 通过：EditMode 35/35、PlayMode 17/17、Windows Player 构建成功。证据位于 `Generated/Validation/20260919T141340786426Z/`；最新构建为 `Builds/SingleGunSlice.exe`。本轮未做真人操作下的近镜头步态美术验收。

本轮工作记录：`WorkLogs/2026-09-19-11-walk-loop-fix.md`。

## 本轮完成

已按用户要求加入类似《绝地求生》的第三人称自由视角：世界场景中移动鼠标即可水平环绕、上下俯仰，无需按住鼠标键。`Gameplay/Look` 使用 `<Mouse>/delta`；`WorldPrototypeController` 将 W/S/A/D 转成当前镜头方向的平面位移，在世界启用时锁定鼠标，离开或切换战斗时释放。俯仰限制为 -25° 到 70°，仰视时自动缩短相机距离，避免相机穿入测试区地面。事件触发、战斗结算和返回位置逻辑保留。

主角阶段采用的 v04 造型已加入循环 `Walk`：两腿和双臂交替摆动，躯干轻微扭转与重心起伏。重新生成 `Blender/Characters/ZeroV04Game.blend` 和 `Unity/Assets/Art/Characters/ZeroV04Game.fbx`，并在 `ZeroV04Game.controller` 中加入 `MoveSpeed` 驱动的 Idle↔Walk。世界角色的参数由实际水平速度设置。已采用的源雕塑 `ZeroReferenceSculpt_v04.blend` 未修改，敌人原型和 `SliceBattle` 规则未修改。配置流程同时校正世界与战斗主角视觉节点的朝向；此前重新导入后战斗主角面部偏转 90° 的 PlayMode 失败现已消除。

## 验证与证据

- Blender 转换、FBX 往返及动作检查输出 `ZERO_V04_GAME_CHARACTER_TEST_PASS`；测试确认 `Walk` 的左右腿、双臂反相及首尾循环。
- `rtk proxy python Tools/Validation/validate.py all`：配置成功，EditMode 34/34、PlayMode 16/16，Windows Player 构建成功。日志与 XML：`Generated/Validation/20260919T135928361935Z/`。最新 Player：`Builds/SingleGunSlice.exe`；回执：`Builds/build-receipt.json`。
- 可见 Player 验收：`Generated/Acceptance/world-locomotion-20260919-01/` 的 `result.txt` 为 PASS，Player 日志含 `YHRS_ACCEPTANCE_PASS`。验收驱动通过 Input System 虚拟键盘持续输入 W，确认世界位移、Walk、停步 Idle、事件进入战斗与胜利返回；已查看世界、行走、战斗初始和返回截图。另在可见 Player 用鼠标输入观察到水平环绕、仰视和俯视；仰视画面中相机未穿地。
- 编辑器输入测试覆盖 Look 绑定、镜头转向、W/S/A/D 平面方向与俯仰地面保护。短按式 Windows 自动按键无法提供可靠的持续键盘输入，因此持续移动采用可见 Player 的 Input System 验收驱动；没有把它记作真人长按键盘测试。

## 当前限制与下一步

1. v04 仍是 7 骨、162 个网格分件整体绑到单骨的基础绑定。`world-walk.png` 恰好拍在步态接近中立的位置；运行状态和 Blender 反相摆动已验证，但远镜头步态可读性、关节接缝、持枪手指和披风动作还需近镜头美术验收。可在 `Tools/BlenderAutomation/build_zero_v04_game_character.py` 中细化权重与步态，再复查 Unity Player；保持源雕塑不变。
2. FBX 导入仍报告少数头发束面自交，后续整理拓扑时检查缺面；UV、贴图和枪口粒子亮度也仍待处理。原型场景、敌人和 HUD 继续按首个纵向切片推进。
3. 如需更接近正式游戏的相机手感，下一轮在可见 Player 中调试灵敏度、镜头距离和障碍物遮挡；当前只处理了平坦测试区的地面防穿透。

## Git 与恢复资料

- 仓库根目录：`YuanQi_3D/`；分支：`refactor/engineering-review-20260919`，无远端。旧项目 `D:\Code\codex\codex-work\元气` 只读。
- 本轮工作记录：`WorkLogs/2026-09-19-10-world-locomotion.md`。当前游戏事实：`Design/CURRENT_STATE.md`。历史交接：`WorkLogs/History/HANDOFF-through-2026-09-19-review.md`。
