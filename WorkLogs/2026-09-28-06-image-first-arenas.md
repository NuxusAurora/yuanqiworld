# 先出图再建模：对战场景首版（2026-09-28）

## 本次做了什么

- 根据用户要求暂停直接搭场景，先生成海崖训练场、环形竞技庭院概念图，永久保存于 Design/Arenas/，记录提示词。制作拱门前生成同一物体的前后左右四视图；使用本机混元 MV 带纹理生成，保留 GLB 与参数，再经 Blender 校准到 6 米、整理法线和减面至 21,996 面。修改前后多面渲染已检查。
- 按概念图制作栏杆、旗帜、罗盘、训练木桩，保留 Blender 文件和四面参考；树木、玄武岩复用项目永久资产。新建 Unity 浅石材圆台、低看台、四拱门、海面及环境 Prefab。保存全部源图、模型和 Unity meta，缓存不作为依赖。
- 人机模式 BattlePrototype 接入海崖场景；主房间联网模式门只打开本地庭院预览。WASD/Shift/Space 走跑跳，鼠标/滚轮看景，Tab 切换两场景，B 返回。没有联网、匹配、同步功能；没有改变对战规则和半径 6 米站位。
- Editor 生成器负责静态场景；Flow 预览控制器只消费 Common 移动/相机，不创建战斗会话；原 BattleNavigation 保留人机生命周期。显式诊断只在 -arenaReview 参数出现时运行。无新程序集或业务反向依赖，解耦复核通过本次范围。
- 首轮画面发现台面共面闪烁、复用岩石原始尺寸被重复放大、罗盘朝下面。已降低台基、按实际包围盒归一岩石、翻正罗盘面。随后结构验证发现石砖缝地面降低，增加独立不可见连续走路碰撞面，避免靠视觉砖缝支撑角色。

实际验证：

- #243 ArenaSceneTests/MainRoomDoorTests/SliceFlowTests：40/40。修正美术后 #249 场景 Build/Verify 通过；#250 ArenaSceneTests/MainRoomDoorTests 最终 5/5，Generated/Validation/arena-final-tests.xml。
- #250 标准 Windows 构建成功，Generated/Validation/20260928T084643724216Z/。回执 Matched，构建前后 source SHA256 均为 6d81c1b7302265ce0373636a969dc50ec62e9d5167a6b8d9912acd7f61871fa6。
- 完整独立 Player 保存在 Generated/Acceptance/arena-v2/Player/；退出 0，result.txt 为 ARENA_PLAYER_PASS，无 errors.txt。覆盖实际门开启/穿过、两场景真实输入走跑跳、地面与边界、人机进入和返回。查看总览、反向、眼平及对战截图，确认闪烁/遮挡/罗盘修正；不把自动化通过称为审美认可。
- Blender 原稿/成稿检查位于 Generated/Validation/blender-static-review/ 的 arena-arch-raw/final 和 arena-compass-before/after 记录。首轮 arena-v1 及失败的 arena-scenes-v2 日志保留作排查证据，不冒充最终结果。
- 本次没有重新执行全量测试；其他任务已记录的头部视角回归仍是独立待办。只提交竞技场相关修改，保留其他任务已完成内容。

## 下一步是什么

- 运行 Builds/SingleGunSlice.exe，从人机门体验海崖对战，从联网模式门进入离线庭院预览，按实机观感反馈调整。
- 当前为按概念图主要构图落地的首版，远景地形、岩岸轮廓和植被仍简化，旗帜静态；尚未达到概念图的全部细节与光照质感。后续美术精修单独进行，联网继续保持未实现。
