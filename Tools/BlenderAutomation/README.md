# Blender 自动化

## 当前步态更新（2026-09-20）

本节优先于下方历史实现描述。游戏派生模型已移除全部 Cape 网格及九根披风骨，剩余 52 骨；源雕塑保持不变。现在有十个动作，新增 `Run/ArmedRun`。普通走路 0.8 m/s、0.8 m 循环，低抬脚、小摆臂；跑步 3 m/s、1.8 m 循环，有前倾、屈肘与腾空。Unity 按住任一 Shift 跑步，松开回走。

`test_zero_run.py` 快速检查两类 Walk 和 Run 的实际骨骼运动，完整资产测试同样覆盖；披风测试已替换为无披风检查。Run/ArmedRun 的支撑末段脚掌滚向脚尖，脚尖世界位移与 1.8 m 循环行程匹配，随后进入双脚离地的短暂腾空。两侧跑步肘角按实际骨骼方向约为 83°～89°；持枪右臂随步伐摆动，但摆幅小于左臂。跑步空手手腕约转 10°、手指轻握拳，避免沿用行走的 75° 手掌转角后出现上翻；持枪右手继续握枪。Player `-walkReview` 分别记录 Walk/Run 的 48 帧与时间戳；`-acceptanceCapture` 在世界场景用实际 `W + Shift` 检查 Run 并留下截图。参考和边界见 `Design/WALK_CYCLE_REFERENCES.md`。

## 基础流水线与历史说明

`build_single_gun_fighter.py` 使用 Blender 5.2.1 LTS 的 Python API，确定性生成 `[PLACEHOLDER]` 身份的低多边形战斗角色、右手 `WeaponSocket`、Rig 和 `Idle` / `Charge` / `Fire` / `Hit` / `Defeat` 动作。`build_single_gun_weapon.py` 单独生成以 1911 为外形原型、前段略加长的手枪，含 `GripAnchor` 与 `MuzzleAnchor`。

`refine_zero_v05.py` 从阶段采用的 v04 源雕塑生成 `ZeroReferenceSculpt_v05.blend`，优化四视图对应的发束、眉眼下颌、围领与披风层次，修复面部/头皮朝内的面，并渲染四视图及近景。原 v04 源文件不被修改。

`build_zero_high_detail.py` 从保留的 v04 比例底稿重建 v06 高细节源模型 `ZeroHighDetail_v06.blend`：面部起伏和眼睑、曲面发束、带厚度的披风与围领、衣物褶皱、缝线、铆钉、指节和鞋底。完整运行生成四视图、整体、面部和服装近景；`--quick` 仅渲染整体与面部。源文件包含可编辑细分与倒角修改器，保存时打包纹理；前两版源文件不被修改。

材质脚本确定性生成 9 组 1024×1024 BaseColor / 切线 Normal 贴图到 `Unity/Assets/Art/Characters/Textures/ZeroHigh/`，为实际网格写入 UV。Blender 和 Unity 共用这些图片，不依赖 Unity 不支持的 Blender 程序节点。皮肤等未贴图的小部件保留独立材质。

旧底稿中裤腿、护腕、手套和部分附件的封闭面原本朝内；重建脚本在修改器之前统一纠正，并明确护膝、鞋甲、发光条及手背护片的正面方向。Blender 测试验证封闭网格有向体积为正，防止双面渲染掩盖 Unity 背面剔除导致的缺面。

手掌朝前时，两只手的拇指位于身体外侧；食指到小指由外向内排列，指甲与手背护片在背面，掌侧指节褶线贴合手指。整体绕掌心旋转校正，保留掌心位置与骨骼。Blender 测试覆盖这些解剖方向，`ZeroHigh_v06_hand.png` 提供手部近景。

`build_zero_v04_game_character.py` 当前读取 v06，游戏派生网格降低细分级别并固定三角面，沿用 `ZeroV04Game.blend` / FBX 和 `ZeroV04Visual.prefab` 的稳定路径与 GUID。`zero_articulation.py` 提供 55 骨：躯干、肩肘腕、双手各五指三节、髋膝踝趾及三根披风骨。衣袖、裤腿、靴口和披风使用跨关节权重；手掌与硬质附件保持刚性，手指按指节渐变蒙皮。按角色坐标编写旋转后转换到骨骼坐标，避免复用原型欧拉角导致侧举。

空手 `Idle/Walk` 双臂向下、掌心朝内；`ArmedIdle/ArmedWalk` 保持右肘弯曲、稳定手腕与握指，`Fire` 增加肘腕后坐和食指动作。八个动作均保留在可重新打开的 Blender 文件。Unity 的 Idle/Walk 混合树通过 `WeaponEquipped` 自动选择分支；当前世界与战斗角色均挂枪，挂载成功后启用持枪分支。`WeaponSocket` 改为右手腕下的手部骨，枪随手而非整条上臂。`HeadLookPose` 继续提供上下/左右转头。披风是骨骼近似，不是布料模拟，运行时 LOD 尚未制作。

`render_zero_motion.py` 从磁盘重新打开游戏 Blend，渲染 Walk 两个步态及 ArmedIdle/Fire；输出在 `Generated/Validation/zero-rig-20260920/`。最终枪械装配仍以 Unity 可见 Player 验收为准。

行走已按 [参考案例及方案](../../Design/WALK_CYCLE_REFERENCES.md) 改为脚跟落地、承重、过步和蹬地，使用离线两节腿 IK 烘焙、骨盆升降、髋肩反向和错相摆臂。每循环对应 1.2 米位移，普通行走速度现为 1.35 m/s，Unity Walk 倍速随实际速度变化。没有运行时坡面脚 IK。

当前游戏骨架为 61 骨，披风左右中各三段，肩部固定、下摆延迟跟随；已加长至膝上，包边和缝线一同延伸。源 v06 保持不变，派生延长由 `lengthen_cloak` 在蒙皮前完成。测试覆盖手腕相对胸部摆幅、真实蒙皮披风下摆形变及肩部锚定。

`test_zero_walk.py` 可独立快速验证骨架的接地漂移、摆腿净空、重心与循环；完整角色资产测试也调用它。`render_zero_motion.py -- --walk-review` 渲染持枪步态完整 24 帧到 `Generated/Validation/walk-20260920/frames/`，用于逐帧检查，不包含 Unity 中装配的手枪。游戏装配仍用 Player 的 `-weaponReview` 验收。

渲染参数 `--rear` 可看后摆，`--keyframes` 只渲染 1/7/13/19 帧，`--output <目录>` 指定独立输出目录，相对路径以项目根目录解析。Player `-walkReview` 则以实际运行步频记录 48 帧全身播放及时间戳，便于检查游戏中的节奏和披风。

```powershell
rtk "C:\Program Files\Blender Foundation\Blender 5.2\blender.exe" --background --factory-startup --python Tools/BlenderAutomation/test_single_gun_fighter.py
rtk "C:\Program Files\Blender Foundation\Blender 5.2\blender.exe" --background --factory-startup --python Tools/BlenderAutomation/build_single_gun_fighter.py
rtk "C:\Program Files\Blender Foundation\Blender 5.2\blender.exe" --background --factory-startup --python Tools/BlenderAutomation/test_single_gun_weapon.py
rtk "C:\Program Files\Blender Foundation\Blender 5.2\blender.exe" --background --factory-startup --python Tools/BlenderAutomation/build_single_gun_weapon.py
rtk proxy "C:\Program Files\Blender Foundation\Blender 5.2\blender.exe" --background --factory-startup --python-exit-code 1 --python Tools/BlenderAutomation/refine_zero_v05.py
rtk proxy "C:\Program Files\Blender Foundation\Blender 5.2\blender.exe" --background --factory-startup --python-exit-code 1 --python Tools/BlenderAutomation/build_zero_high_detail.py
rtk proxy "C:\Program Files\Blender Foundation\Blender 5.2\blender.exe" --background --factory-startup --python-exit-code 1 --python Tools/BlenderAutomation/test_zero_v04_game_character.py
rtk proxy "C:\Program Files\Blender Foundation\Blender 5.2\blender.exe" --background --factory-startup --python Tools/BlenderAutomation/build_zero_v04_game_character.py
```

生成结果：

- `Blender/Characters/SingleGunFighter.blend`
- `Unity/Assets/Art/Characters/SingleGunFighter.fbx`
- `Blender/Weapons/SingleGun.blend` 与 `SingleGun-preview.png`
- `Unity/Assets/Art/Weapons/SingleGun.fbx`
- `Blender/Characters/ZeroV04Game.blend`
- `Blender/Characters/ZeroReferenceSculpt_v05.blend` 与 `Zero_v05_front/left/back/right/review/face.png`
- `Blender/Characters/ZeroHighDetail_v06.blend`、`ZeroHighDetail_v06_report.json` 与 `ZeroHigh_v06_front/left/back/right/review/face/garment.png`
- `Unity/Assets/Art/Characters/ZeroV04Game.fbx`

枪在 Unity 中通过 `Assets/Art/Weapons/SingleGunWeapon.prefab` 复用。生成器将该 Prefab 装到角色的 `WeaponSocket`，并从枪模型上的 `MuzzleAnchor` 读取枪口位置。Blender 在断言失败时可能仍以退出码 0 退出，测试还需确认 `*_TEST_PASS` 输出。

游戏手枪 Prefab 使用 0.45 倍尺寸（总长约 0.231 米）及 55° 下垂握持角，避免枪尾进入护腕。`GripAnchor` 位于握把内部，运行时将它对齐手心的 `WeaponSocket`；只在装配时校正一次 FBX 朝向并应用 Prefab 握持角，之后完整继承右臂的平移和旋转，不能在 `LateUpdate` 中锁回角色朝向。v04 的手心位置从已采用雕塑读取，不能用原型角色的手臂末端坐标替代。

FBX 导入成功不等于验收完成；仍需运行 Unity EditMode、PlayMode 和 Windows 预览。
