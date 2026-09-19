# Blender 自动化

`build_single_gun_fighter.py` 使用 Blender 5.2.1 LTS 的 Python API，确定性生成 `[PLACEHOLDER]` 身份的低多边形战斗角色、右手 `WeaponSocket`、Rig 和 `Idle` / `Charge` / `Fire` / `Hit` / `Defeat` 动作。`build_single_gun_weapon.py` 单独生成以 1911 为外形原型、前段略加长的手枪，含 `GripAnchor` 与 `MuzzleAnchor`。

```powershell
rtk "C:\Program Files\Blender Foundation\Blender 5.2\blender.exe" --background --factory-startup --python Tools/BlenderAutomation/test_single_gun_fighter.py
rtk "C:\Program Files\Blender Foundation\Blender 5.2\blender.exe" --background --factory-startup --python Tools/BlenderAutomation/build_single_gun_fighter.py
rtk "C:\Program Files\Blender Foundation\Blender 5.2\blender.exe" --background --factory-startup --python Tools/BlenderAutomation/test_single_gun_weapon.py
rtk "C:\Program Files\Blender Foundation\Blender 5.2\blender.exe" --background --factory-startup --python Tools/BlenderAutomation/build_single_gun_weapon.py
```

生成结果：

- `Blender/Characters/SingleGunFighter.blend`
- `Unity/Assets/Art/Characters/SingleGunFighter.fbx`
- `Blender/Weapons/SingleGun.blend` 与 `SingleGun-preview.png`
- `Unity/Assets/Art/Weapons/SingleGun.fbx`

枪在 Unity 中通过 `Assets/Art/Weapons/SingleGunWeapon.prefab` 复用。生成器将该 Prefab 装到角色的 `WeaponSocket`，并从枪模型上的 `MuzzleAnchor` 读取枪口位置。Blender 在断言失败时可能仍以退出码 0 退出，测试还需确认 `*_TEST_PASS` 输出。

FBX 导入成功不等于验收完成；仍需运行 Unity EditMode、PlayMode 和 Windows 预览。
