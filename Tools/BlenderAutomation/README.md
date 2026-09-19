# Blender 自动化

`build_single_gun_fighter.py` 使用 Blender 5.2.1 LTS 的 Python API，确定性生成 `[PLACEHOLDER]` 身份的低多边形战斗角色、步枪、Rig 和 `Idle` / `Charge` / `Fire` / `Hit` / `Defeat` 动作，并同时保存 `.blend` 与导出 Unity FBX。

```powershell
rtk "C:\Program Files\Blender Foundation\Blender 5.2\blender.exe" --background --factory-startup --python Tools/BlenderAutomation/test_single_gun_fighter.py
rtk "C:\Program Files\Blender Foundation\Blender 5.2\blender.exe" --background --factory-startup --python Tools/BlenderAutomation/build_single_gun_fighter.py
```

生成结果：

- `Blender/Characters/SingleGunFighter.blend`
- `Unity/Assets/Art/Characters/SingleGunFighter.fbx`

FBX 导入成功不等于验收完成；仍需运行 Unity EditMode、PlayMode 和 Windows 预览。
