# 零的高细节重建与手掌解剖方向（2026-09-20）

## 本次做了什么

- 用户否定 v05 的粗糙程度后，从保留的 v04 比例底稿重建独立 v06 源模型。新增面部起伏与眼窝/眼睑、弧形实体发束、带厚度的披风和围领、服装褶皱与缝线、铆钉、手指关节及鞋底。`Blender/Characters/ZeroHighDetail_v06.blend` 的求值结果为 382 个网格分件、145,694 顶点、286,504 三角面；可复现脚本 `Tools/BlenderAutomation/build_zero_high_detail.py`。旧 v04/v05 文件字节摘要与提交前 HEAD 一致。
- 生成并实际查看四视图、整体、面部、服装、手部八张渲染：`Blender/Characters/ZeroHigh_v06_*.png`。多轮检查后纠正披风前缘轮廓、头发后脑覆盖、眉眼形状、服装面片收缩、悬空唇线/腰扣/护膝、背带贴合及浮动装饰。没有把增加面数本身当作审美通过。
- 按用户补充，校正手掌朝前时拇指在外侧的结构。整体绕掌心旋转两只手，同步校正四指顺序、指甲/护片的背面位置与掌侧指节褶线，保持掌心及 WeaponSocket 位置。`ZeroHigh_v06_hand.png` 为手部近景。新增方向回归先以 `L thumb is inside with the palm facing forward` 失败，修复后通过；日志 `Generated/Validation/zero-high-20260920/hand-red.log`、`hand-green.log`。
- 生成 9 组 1024×1024 BaseColor / Normal 贴图和实际网格 UV，源 Blender 打包图片，Unity 复用 `Assets/Art/Characters/Textures/ZeroHigh/`。修正旧 Prefab 覆盖项遮盖新材质的问题，为 Z06 配置 URP 材质和 NormalMap 导入类型。新增 Unity 回归先因旧 `Z02_Cape` 失败，再验证新材质、纹理、UV 和头部细节骨骼。
- 实际程序中发现旧底稿的裤腿、护腕、手套和附件闭合面朝内；Blender 双面显示曾掩盖缺面。高模源网格现统一修正闭合面及开放护甲片的朝向。闭合网格有向体积回归先以 `Z02_Trousers_L` 失败，修复后通过。游戏导出固定三角划分，消除 Unity 丢弃两处鞋头倒角多边形的警告。
- 游戏派生网格仍使用 `ZeroV04Game.blend`、`ZeroV04Game.fbx`、`ZeroV04Visual.prefab` 稳定路径和 GUID；生成器现读取 v06，降低部分细分级别并应用修改器，根据部件 `deform_bone` 属性绑定。沿用 7 骨、循环 Walk、五个战斗动作和上一轮头部上下/左右转动。旧项目及战斗规则未修改。

## 实际验证

- Blender 5.2.1：最终 `test_zero_v04_game_character.py` 退出 0，输出 `ZERO_V04_GAME_CHARACTER_TEST_PASS`。检查覆盖闭合面方向、面部正面、头皮、手部解剖方向、骨骼、Walk 反相与循环、WeaponSocket 和 FBX 往返。最终日志 `Generated/Validation/zero-high-20260920/body-normals-green.log`，源渲染日志 `sculpt-normals-final.log`，游戏导出 `export-normals-final.log`。
- 最终 `rtk proxy python -X utf8 Tools/Validation/validate.py all` 成功：EditMode 131/131、PlayMode 39/39、Windows 主程序构建通过；目录 `Generated/Validation/20260920T100134237290Z/`。最终 configure 日志没有自交多边形丢弃提示。同目录 `preview.log` 证明直接战斗版构建成功，两个 build-receipt 的源码摘要与当前 Unity 工程一致。
- 可见 Player `Generated/Acceptance/zero-high-20260920-02/` 退出 0，`result.txt` 为 `PASS:` 开头的成功回执，日志有 `YHRS_ACCEPTANCE_PASS`。捕获世界/战斗中立、抬头、低头以及 Idle/Walk/Charge/Fire/Hit、战斗和返回；实际查看头部、Idle/Fire、返回画面，确认旧闭合面缺失已修正。姿态由真实控制器/动画采样，固定近景和补光仅用于诊断，不等同人工鼠标输入、正式场景打光或所有动画的美术验收。
- `...-01/` 流程虽 PASS，但暴露内向面，不作为最终美术证据；辅助包装脚本曾把带说明的 `PASS:` 与纯 `PASS` 严格比较而报错，最终修正为按实际回执格式检查。

## 下一步是什么

- 在 v06 源模型继续对照四视图精修发型自然度、脸部神态和服装剪裁；此版本是高细节风格化重建，未宣称与成稿完全一致。
- 细化肩肘骨、蒙皮及手指握枪；Fire 抬臂近景仍有袖子与披风穿插，需披风权重或布料处理。表情绑定、布料动态及 LOD 尚未制作，当前约 25.8 万三角面游戏模型也尚未做目标硬件性能预算。
- 使用 `Builds/SingleGunSlice.exe` 体验完整流程，`Builds/Preview/SingleGunBattlePreview.exe` 直接进战斗；后续继续用 `-headReview`、`-weaponReview` 检查动作和装配。

本轮仅使用本地 Blender。Lux3D 账号未配置，未发起付费或外部生成任务。所有工作由主 Agent 完成。
