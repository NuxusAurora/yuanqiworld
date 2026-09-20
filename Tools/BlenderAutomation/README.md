# Blender 自动化

`build_single_gun_fighter.py` 使用 Blender 5.2.1 LTS 的 Python API，确定性生成 `[PLACEHOLDER]` 身份的低多边形战斗角色、右手 `WeaponSocket`、Rig 和 `Idle` / `Charge` / `Fire` / `Hit` / `Defeat` 动作。`build_single_gun_weapon.py` 单独生成以 1911 为外形原型、前段略加长的手枪，含 `GripAnchor` 与 `MuzzleAnchor`。

`build_zero_v04_game_character.py` 从已采用的 `ZeroReferenceSculpt_v04.blend` 读取造型，另存带基础分件绑定、循环 `Walk` 和五个战斗动作的 `ZeroV04Game.blend` / FBX；原 v04 源文件不被修改。`Walk` 由左右腿和双臂交替摆动、躯干轻微扭转及重心起伏组成。Unity 中主角使用此 FBX 的 `ZeroV04Visual.prefab` 和 URP 材质，敌人仍使用原型角色。分件刚性权重是当前接入用绑定，精细蒙皮、手指握持和布料动画仍待制作。

```powershell
rtk "C:\Program Files\Blender Foundation\Blender 5.2\blender.exe" --background --factory-startup --python Tools/BlenderAutomation/test_single_gun_fighter.py
rtk "C:\Program Files\Blender Foundation\Blender 5.2\blender.exe" --background --factory-startup --python Tools/BlenderAutomation/build_single_gun_fighter.py
rtk "C:\Program Files\Blender Foundation\Blender 5.2\blender.exe" --background --factory-startup --python Tools/BlenderAutomation/test_single_gun_weapon.py
rtk "C:\Program Files\Blender Foundation\Blender 5.2\blender.exe" --background --factory-startup --python Tools/BlenderAutomation/build_single_gun_weapon.py
rtk proxy "C:\Program Files\Blender Foundation\Blender 5.2\blender.exe" --background --factory-startup --python Tools/BlenderAutomation/test_zero_v04_game_character.py
rtk proxy "C:\Program Files\Blender Foundation\Blender 5.2\blender.exe" --background --factory-startup --python Tools/BlenderAutomation/build_zero_v04_game_character.py
```

生成结果：

- `Blender/Characters/SingleGunFighter.blend`
- `Unity/Assets/Art/Characters/SingleGunFighter.fbx`
- `Blender/Weapons/SingleGun.blend` 与 `SingleGun-preview.png`
- `Unity/Assets/Art/Weapons/SingleGun.fbx`
- `Blender/Characters/ZeroV04Game.blend`
- `Unity/Assets/Art/Characters/ZeroV04Game.fbx`

枪在 Unity 中通过 `Assets/Art/Weapons/SingleGunWeapon.prefab` 复用。生成器将该 Prefab 装到角色的 `WeaponSocket`，并从枪模型上的 `MuzzleAnchor` 读取枪口位置。Blender 在断言失败时可能仍以退出码 0 退出，测试还需确认 `*_TEST_PASS` 输出。

游戏手枪 Prefab 使用 0.45 倍尺寸（总长约 0.231 米）及 55° 下垂握持角，避免枪尾进入护腕。`GripAnchor` 位于握把内部，运行时将它对齐手心的 `WeaponSocket`；只在装配时校正一次 FBX 朝向并应用 Prefab 握持角，之后完整继承右臂的平移和旋转，不能在 `LateUpdate` 中锁回角色朝向。v04 的手心位置从已采用雕塑读取，不能用原型角色的手臂末端坐标替代。

FBX 导入成功不等于验收完成；仍需运行 Unity EditMode、PlayMode 和 Windows 预览。
