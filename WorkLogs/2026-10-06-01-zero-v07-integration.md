# 零 v07 接入游戏与肢体、衣袖和靴子精修（2026-10-06）

## 本次做了什么

- 接入用户已授权的 v07 分件模型。制作版 `Blender/Characters/ZeroModular_v07/ZeroModular_v07.blend` 保留 29 网格、220234 三角面、52 骨及七个造型检查动作；游戏派生源 `ZeroModular_v07_Game.blend` 为 25 网格、52 骨、14 动作。原四视图、五套小四视图及混元原 GLB 未改。
- 新增 `Tools/BlenderAutomation/export_zero_modular_game.py`，补齐既有动作、校准待机/持枪手部参考、新掌心 WeaponSocket 与靴部拔枪接触。保留 Unity `ZeroV04Game.fbx`、`ZeroV04Visual.prefab`、控制器及其 GUID，角色文件名 v04 是兼容入口；游戏由既有运行时组件提供靴套，避免重复，腰刀名字维持收放契约。
- 按手部太细反馈，连续掌指宽度增加 22%、深度增加 40%、长度增加 8%，向腕部渐变；指骨和网格采用同一映射。上臂袖子增厚 18%，小臂增厚 15–24%。用户明确不自然的是截图静止姿势，因此将整臂内收 8° 并同时烘焙网格及新绑定姿势，上臂/小臂外张角约为 12.34°/9.35°。
- 修正手臂与衣服衔接：护臂隐藏上端缩入袖口并延伸至肘部。抬臂实机画面发现图生腋下融合面拉出长尖角；坐标权重和平滑权重尝试未能解决。最终沿左右袖缝拆成衣身/左右袖三个封口表面岛，保留一个对象和原外部 UV，以 `SleeveRegion` 分配权重，衣身不再随手臂拉伸，封口使用 `Zero07_SleeveLining`。
- 修正靴子错位：生成裤装下腿中心约 ±0.116 m，胫骨/靴筒约 ±0.150 m；裤管向外拟合最多 35 mm，向大腿渐变，靴子保持踝骨定位。两侧裤脚与靴口中心差为 1.48/2.98 mm，鞋底高度约 0。新近景在 `Review/boots-front.png`、`boots-back.png`。
- Editor 刷新入口 `YuanQi3DSliceScaffold.RefreshZeroVisual` 更新共享 Prefab 和八个 URP 材质、五件贴图。SkinnedMeshRenderer 开启 `updateWhenOffscreen`，避免运行时手臂 IK 把手部移出导入动画边界后被裁掉。运行时 `CombatantPresentation` 支持新头部名称；`LightSkillVfx` 以掌心偏移修正合掌接触。相关测试更新新网格名称、连续指骨和纹理契约。

## 实际验证

- Blender `verify_zero_modular.py`：权重归一、双手各一个闭合连通表面、七动作各三个姿态、345 帧腕轴/连接位置、FBX/GLB 回读通过。新增衣身无手臂权重、袖区/内衬、静止角度与靴口检查通过；采样手部最长边 5.59 mm。结果 `Blender/Characters/ZeroModular_v07/verification.json`。
- 最终 Unity 队列 #273 刷新通过；#274 `PresentationAssetTests` **9/9**，#276 `SliceFlowTests;GunSelectionTests;AdventureWeaponHandlingTests;JumpLocomotionTests;LightSkillVfxTests;LightningSkillVfxTests` **64/64**。XML/log 在 `Generated/Validation/zero-v07-integration/edit-integrated.*` 与 `play-integrated.*`。没有宣称全量测试通过。
- #275 Windows 构建成功，`Generated/Validation/20261005T135124202597Z/`；构建前后源摘要均为 `0204cd9de593e8cf5700ddba9a42bb48afa05e6d714326d4e8eb58b479e6b397`，来源 Matched。`Builds/SingleGunSlice.exe` SHA256 为 `a4c71b1bfc3e42d02f2f129fe04adef3ebf2343a662884e4b99598e9dfc90e7d`。完成验收后再次核对当前 Unity 源摘要与回执一致。
- 最终 Player `Generated/Acceptance/zero-v07-integrated-walk/` 退出 0，输入驱动走跑、待机、世界触发、锁定战斗、完整播放及胜利返回 PASS，121 张截图。`zero-v07-integrated-jump/` 退出 0，JUMP_PLAYER_PASS，站立/走/跑三组起跳与落地共 270 张截图。`zero-v07-integrated-aim/` 退出 0，CAPTURE_COMPLETE，15 张持枪/手部截图；这是冻结姿态近景采样，另由动作测试和走跑流程覆盖输入行为。
- 已观察最终游戏待机、走跑、起跳/空中/落地和左右握枪近景，以及制作版四面、手部、靴口和抬臂近景。未见此前腕部断折、靴口偏轴或腋下长尖角；技术结果与画面检查分别记录，不把数值通过当作所有动作的美术保证。
- 控制器状态、转换、参数及动作引用语义与前版一致，仅刷新序列化子对象 ID；检查记录 `Generated/Validation/zero-v07-integration/controller-check.txt`。导出文件哈希、测试/Player 结果及构建回执汇总为同目录 `integration-evidence.json`；制作版 `visual-review.json` 更新最终图片哈希。
- 初轮集成暴露拔枪接触距离、待机握枪滚转和合掌间距三项失败，修正后通过上述最终检查。较早 `zero-v07-release-*` 画面在袖区拓扑修正前，只作为排错过程，不代表最终交付。

## 解耦复核与限制

离线 Blender 脚本负责几何及动作适配，Editor 负责材质/Prefab 导入；运行时继续使用既有 RigPoint、Animator 和 WeaponSocket。新增运行时改动限于模型头部识别和掌心接触，不改变玩法数值、存档、物理或场景流程，无业务反向依赖。保留稳定资产 GUID 和动作名，解耦复核通过。

仍为首轮接入精修：无表情骨、LOD、完整手工四边面拓扑、布料模拟或姿态修正形态键；极端动作的衣褶会压缩，发束和面部/背面纹理可继续精修。五张打包贴图导出时有 Blender 保留 packed image 的提示，外部贴图、Unity 材质与实际画面已核对。原始生成输入、资产和生成参数保留。最终本地提交包含相关源文件、资产及文档，排除 Generated、Builds 和临时缓存。

## 下一步是什么

从 `Builds/SingleGunSlice.exe` 体验当前角色，根据具体姿态/近景反馈在 `ZeroModular_v07.blend` 人工精修；按 RUNBOOK 使用当前游戏导出器、刷新共享 Prefab，再做对应动作和画面核验。旧 v04 重建脚本会覆盖游戏 FBX，不应作为当前角色发布入口。
