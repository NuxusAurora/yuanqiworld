# Blender 自动化

本机混元 3D 白模和带纹理模型初稿的实际安装位置、启动方法与 Blender 接入流程见 [HUNYUAN3D_LOCAL.md](HUNYUAN3D_LOCAL.md)。

## 静态物件阶段快照与四视角检查

编辑环境模块等静态 `.blend` 之前，先保存当前 Blender 文件，再运行 `review_static_asset.py`。命令把磁盘上的源文件复制到新的 `Generated/Validation/blender-static-review/<UTC时间>-<标签>/`，从这份可恢复的快照渲染右前、右侧、左后、俯视四张 PNG，并写出尺寸和 SHA-256 到 `review.json`。源文件不会被保存或改写。完成一轮修改后保存文件并再次运行，比较两轮图片；确认形体后再执行原有 FBX 导出和 Unity 验收。

```powershell
rtk proxy "C:\Program Files\Blender Foundation\Blender 5.2\blender.exe" --background --factory-startup --python-exit-code 1 --python Tools/BlenderAutomation/review_static_asset.py -- --source Blender/Weapons/SingleGun.blend --label single-gun
```

将 `--source` 换成待修改的环境物件即可。此工具使用 Workbench 灰模检查保存的静态几何体，不评估最终材质；快照和图片是本地验证证据，不提交到 Git，也不取代 FBX、Unity 导入及可见 Player 检查。建模时继续分部件、用明确尺寸和可重复参数生成；四视角用于尽早发现高度、侧面轮廓或背面遗漏。

## 跑步手脚相位修正（2026-09-21）

`Run/ArmedRun` 的上臂和前臂摆动整体提前 1.3 弧度（约 0.207 个循环），匹配现有 IK 腿部轨迹。此前手臂极值晚于反侧腿的前摆，产生局部同向运动。`test_zero_run.py` 现采样完整循环内腕相对肩、踝相对髋的实际前后位移，要求同侧相关系数低于 -0.65；修正后两侧约 -0.986，持枪右臂约 -0.988。保留腿部轨迹、跑速、屈肘与持枪摆幅；普通行走不变。

## 持枪手腕蒙皮更新（2026-09-21）

用户授权以持枪效果为准修改模型。游戏派生模型的 `Z02_Glove_*` 与 `Z02_Forearm_*` 在手腕高度 0.91–0.95 米使用相同的 Hand/Forearm 平滑权重，避免软皮肤与手套各自刚性绑定后转腕形成硬折缝；护腕、手背硬甲仍由各自骨骼刚性驱动。`test_zero_v04_game_character.py` 增加两侧接缝权重检查，并继续执行走跑、拔枪和 FBX 往返检查。源 v06 本轮无需改动，变化写入可编辑的 `ZeroV04Game.blend` 与游戏 FBX。

## 靴侧拔枪更新（2026-09-20）

`GunDraw` 以 96 Hz 烘焙右臂两节骨骼求解，在第 9 帧将手心 `WeaponSocket` 对齐右小腿中点外侧 8.5 cm 的枪套握持点，随后沿套口上移 12 cm 并抬枪。Unity 在 8/24 秒交接武器，以 0.34 秒平滑恢复握持方向，23/24 秒后才开火。完整资产测试检查实际手心接触；Unity 测试另检查导入骨架与运行挂点切换。源雕塑保持不变。

## 当前步态更新（2026-09-20）

最新手臂修正：Idle/Walk/Run 及持枪分支消除源雕塑 A-pose 的侧向外张，上臂自然下垂，肘与腕沿肩部下方的前后平面摆动。下游关节抵消上游校正，保留掌心/握枪方向；跑步肘角仍约 83°～89°。`test_zero_run.py` 逐帧检查胸部坐标中的肩肘腕横向偏移；专项战斗动作保留原姿态。

最新跑步修正：骨盆相对上一版抬高 4 cm；摆腿高度使用首尾速度为零的回收曲线，腾空回收时脚踝逐渐伸展、脚尖下垂，落地前回正，避免脚掌始终水平造成靴口急折。`test_zero_run.py` 增加落地两侧速度连续性和回收脚踝姿态检查。下文旧版跑步摆腿轨迹以此更新为准；步频、支撑区间和已确认的摆臂保持。

本节优先于下方历史实现描述。游戏派生模型已移除全部 Cape 网格及九根披风骨，剩余 52 骨；源雕塑保持不变。现在有十个动作，新增 `Run/ArmedRun`。普通走路 0.8 m/s、0.8 m 循环，低抬脚、小摆臂；跑步 3 m/s、1.8 m 循环，有前倾、屈肘与腾空。Unity 按住任一 Shift 跑步，松开回走。

按用户要求，游戏派生模型另排除背后小毛巾对应的 `Z06_Folded_Hood` 和包边 `Z06_Hood_Edge`，保留颈部 `Z05_Folded_Neck_Wrap` 与围领褶皱；v06 源雕塑保留。

`test_zero_run.py` 检查两类 Walk 和 Run 的实际骨骼运动，完整资产测试同样覆盖。Run/ArmedRun 接地时脚踝位于髋部垂线前约 4 cm；单脚支撑占循环 25%，相对身体向后移动，末段脚掌滚向脚尖，位移与 1.8 m 循环行程匹配。两侧跑步肘角约 83°～89°；后摆半周增加上臂摆角后，空手肘相对肩最大向后约 0.133 m，持枪右肘约 0.064 m，持枪臂摆幅仍小于空手臂。双手将源模型朝前的掌心向内旋转约 85°，保持拇指一侧朝上；持枪动作（含 Fire）使用一致的掌心方向。此前把空手转角收至 10° 的判断错误，会在屈肘后形成掌心朝上。测试现通过实际指根平面检查掌心方向，不再把局部转角小当作正确姿势。Player `-walkReview` 记录 Walk/Run 各 48 帧及六个精确相位的跑步侧面图；`-acceptanceCapture` 用实际 `W + Shift` 检查 Run。参考和边界见 `Design/WALK_CYCLE_REFERENCES.md`。

## 基础流水线与历史说明

`build_single_gun_fighter.py` 使用 Blender 5.2.1 LTS 的 Python API，确定性生成 `[PLACEHOLDER]` 身份的低多边形战斗角色、右手 `WeaponSocket`、Rig 和 `Idle` / `Charge` / `Fire` / `Hit` / `Defeat` 动作。`build_single_gun_weapon.py` 读取 [FireWarden 的 CC0 手枪源文件](../../Blender/ThirdParty/FireWardenPistol/SOURCE.md)，调整握把宽度和挂点，输出可编辑的 Blender 文件及 Unity FBX；保留 `GripAnchor`、`MuzzleAnchor`、准星等运行时挂点。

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

游戏手枪 Prefab 使用 1.2 倍尺寸及 55° 下垂握持角。`GripAnchor` 位于握把上部，运行时将它对齐手心的 `WeaponSocket`；只在装配时校正一次 FBX 朝向并应用 Prefab 握持角，之后完整继承右手的平移和旋转。持枪瞄准由腰椎、胸椎和根节点分担水平转向，腰部相对双脚的偏航限制在 ±35°。v04 的手心位置从已采用雕塑读取，不能用原型角色的手臂末端坐标替代。

FBX 导入成功不等于验收完成；仍需运行 Unity EditMode、PlayMode 和 Windows 预览。
