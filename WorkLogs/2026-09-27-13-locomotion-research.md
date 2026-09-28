# 主角移动僵硬调查（2026-09-27）

## 本次做了什么

- 按用户请求检查磁盘源码并检索动画作者及 Unity 官方资料；本次仅调查，没有修改角色、动画、控制器或构建 Player。
- 来源记录 `Blender/ThirdParty/Quaternius/README.md` 指向 Quaternius UAL Standard 无 Root Motion 版本。生成入口 `Tools/BlenderAutomation/build_zero_v04_game_character.py` 先调用本地 actions，再调用 quaternius_retarget.bake。
- `Tools/BlenderAutomation/quaternius_retarget.py` 的 NATIVE_LOCOMOTION/use_native_lower 对走跑保留自制骨盆、腿、脚、脚趾；use_native_upper 对走路保留自制手臂，对跑步保留自制躯干和手臂。走路其余来源旋转还有 0.65 幅度系数。因此当前生成流程不是完整保留下载步态。注释说明替换旨在适配短腿触地时序与外套避穿模。
- `WorldPrototypeController.Update` 直接采用 0.8/3 m/s，没有水平加减速；移动方向即时变化而朝向 Slerp，急转时位移与身体朝向可能不一致。MoveSpeed 直接写入实际速度，没有阻尼。房间 `RoomLocomotion.Tick` 同样直接切速，且动画速度由输入而非约束后位移驱动。
- `YuanQi3DSliceScaffold.EnsureController` 中 BlendTree 用于持枪/空手混合；Idle/Walk/Run 仍按 Running 和 MoveSpeed 阈值走固定 0.16 秒过渡。播放倍率随 MoveSpeed 改变，停止归零时会同时降低动作播放速度；其视觉影响需实际采样确认。
- [INFERRED] 自制步态替换、瞬时速度切换与急转朝向滞后是优先排查项，尚未用原始 FBX / 游戏 FBX / 实际 Player 三方录像证明各项贡献。未提供别人演示的具体链接，不能确定其设置。

## 网上资料与适用方案

- 作者：https://quaternius.com/packs/universalanimationlibrary.html 。动画库提供可重定向的人形动作；不等于完整角色移动系统。
- Unity Blend Trees：https://docs.unity3d.com/cn/6000.0/Manual/class-BlendTree.html 。按速度连续混合相近动作，并对齐左右脚触地的标准化相位。
- Unity SetFloat：https://docs.unity3d.com/6000.0/Documentation/ScriptReference/Animator.SetFloat.html 。提供 dampTime/deltaTime 重载，可平滑参数；不能代替真实移动加减速，也不能恢复已替换的源步态。
- Root Motion：https://docs.unity.com/en-us/engine/6000.3/manual/animation-section/animation-mecanim/avatar-creationand-setup/root-motion 。当前使用无 Root Motion 资源及脚本位移，不应把勾选 Apply Root Motion 当作一键修复。

## 实际验证

- 静态核对资源来源、生成链、重定向骨骼选择、世界/房间控制和 Animator 生成逻辑；在线阅读作者页及 Unity 官方资料。
- 未运行 Unity、Blender 动画采样、性能分析或真人手感验收；未声称已经修复。已有 ZeroV04Game.controller 未提交改动保留。

## 下一步是什么

1. 同视角对照原始 Walk_Loop/Sprint_Loop、游戏导出动作和 Player，分别检查稳态步态与启停/转向。
2. 优先修正重定向，保留源动作重心与身体协调，再用适配/脚部约束解决短腿与外套问题；避免直接删除保护分支造成穿模。
3. 按实际速度同步位移、动作混合和步频，加入短加减速及合理急转；单独保留战斗动作时序。最后做走跑切换、急停、180 度转身、撞墙、斜坡与持枪的可见验收。
