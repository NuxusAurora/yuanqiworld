# Blender 自动化

`build_single_gun_fighter.py` 使用 Blender 5.2.1 LTS 的 Python API，确定性生成 `[PLACEHOLDER]` 身份的低多边形战斗角色、右手 `WeaponSocket`、Rig 和 `Idle` / `Charge` / `Fire` / `Hit` / `Defeat` 动作。`build_single_gun_weapon.py` 单独生成以 1911 为外形原型、前段略加长的手枪，含 `GripAnchor` 与 `MuzzleAnchor`。

`refine_zero_v05.py` 从阶段采用的 v04 源雕塑生成 `ZeroReferenceSculpt_v05.blend`，优化四视图对应的发束、眉眼下颌、围领与披风层次，修复面部/头皮朝内的面，并渲染四视图及近景。原 v04 源文件不被修改。

`build_zero_v04_game_character.py` 当前读取 v05，沿用 `ZeroV04Game.blend` / FBX 和 `ZeroV04Visual.prefab` 的稳定路径与 GUID；包含基础分件绑定、循环 `Walk` 和五个战斗动作。头部枢轴移至颈部上方，Unity 的 `HeadLookPose` 在世界和战斗中提供左右转头及上下俯仰。分件刚性权重是当前接入用绑定，精细蒙皮、手指握持和布料动画仍待制作。

```powershell
rtk "C:\Program Files\Blender Foundation\Blender 5.2\blender.exe" --background --factory-startup --python Tools/BlenderAutomation/test_single_gun_fighter.py
rtk "C:\Program Files\Blender Foundation\Blender 5.2\blender.exe" --background --factory-startup --python Tools/BlenderAutomation/build_single_gun_fighter.py
rtk "C:\Program Files\Blender Foundation\Blender 5.2\blender.exe" --background --factory-startup --python Tools/BlenderAutomation/test_single_gun_weapon.py
rtk "C:\Program Files\Blender Foundation\Blender 5.2\blender.exe" --background --factory-startup --python Tools/BlenderAutomation/build_single_gun_weapon.py
rtk proxy "C:\Program Files\Blender Foundation\Blender 5.2\blender.exe" --background --factory-startup --python-exit-code 1 --python Tools/BlenderAutomation/refine_zero_v05.py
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
- `Unity/Assets/Art/Characters/ZeroV04Game.fbx`

枪在 Unity 中通过 `Assets/Art/Weapons/SingleGunWeapon.prefab` 复用。生成器将该 Prefab 装到角色的 `WeaponSocket`，并从枪模型上的 `MuzzleAnchor` 读取枪口位置。Blender 在断言失败时可能仍以退出码 0 退出，测试还需确认 `*_TEST_PASS` 输出。

游戏手枪 Prefab 使用 0.45 倍尺寸（总长约 0.231 米）及 55° 下垂握持角，避免枪尾进入护腕。`GripAnchor` 位于握把内部，运行时将它对齐手心的 `WeaponSocket`；只在装配时校正一次 FBX 朝向并应用 Prefab 握持角，之后完整继承右臂的平移和旋转，不能在 `LateUpdate` 中锁回角色朝向。v04 的手心位置从已采用雕塑读取，不能用原型角色的手臂末端坐标替代。

FBX 导入成功不等于验收完成；仍需运行 Unity EditMode、PlayMode 和 Windows 预览。
