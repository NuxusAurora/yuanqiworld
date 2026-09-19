# 1911 外形手枪资产

`SingleGun.blend` 是本项目自制的低多边形游戏资产，参考 [Colt 1911 Classic 官方产品页](https://www.colt.com/detail-page/classic/) 的外部轮廓：平直套筒、倾斜握把、木质握片、扳机护圈、击锤和前后机械瞄具。按用户要求，前段套筒与枪管相对经典比例略加长。这不是实物尺寸复刻或可制造的机械模型，不包含内部结构。

`Tools/BlenderAutomation/build_single_gun_weapon.py` 是可重复生成的源脚本。网格原点附近是握持位置；`GripAnchor` 在原点，`MuzzleAnchor` 位于加长枪口。导出 `Unity/Assets/Art/Weapons/SingleGun.fbx` 后，Unity `SingleGunWeapon.prefab` 持有 URP 材质。角色提供 `WeaponSocket`，武器 Prefab 提供枪口锚点；另一个角色使用同一武器时，只需提供自己的挂点与持枪动作。

`SingleGun-preview.png` 是 Blender 的独立资产预览。当前战斗镜头距离较远，模型细节以此图检查；最终持枪姿态仍需随 v04 角色绑定和动画一起验收。
