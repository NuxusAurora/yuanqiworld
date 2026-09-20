# 四视图 v05 精修与头部俯仰（2026-09-20）

## 本次做了什么

- 对照四视图继续调整实体碎发、后脑轮廓、眉眼下颌、围领和披风叠层；新增可复现的 `refine_zero_v05.py`、v05 源雕塑和六张实际渲染。v04 源文件保持不变。
- 游戏生成器改用 v05，保留已有游戏 Blend/FBX 路径与 GUID，重新生成骨架和原有动作；头骨枢轴抬至颈部上方。
- 新增共享 `HeadLookPose`；世界和战斗中鼠标上下视线驱动头部平滑俯仰（抬头 25°、低头 35°、左右 65°），不旋转身体或卡片。
- 修正源模型鼻子、虹膜、瞳孔、唇线和头皮朝内的面，解决 Unity 中五官消失、头皮漏面的表现；补充 Blender 回归检查。
- 增加可选 `-headReview` 近景采样，记录两场景三种姿态。补光只用于验收，在继续玩法前移除。

## 实际验证

- PlayMode 新测试先以向上视线下脸部方向 y≈0.014 失败；修复后验证抬头、低头限幅、左右限幅、持续帧不累积和身体朝向不变。
- Blender 朝向检查先以鼻子平均 normal.y=+0.735 失败；修复后运行转换及 FBX 往返测试通过，`normals-green.log` 有 `ZERO_V04_GAME_CHARACTER_TEST_PASS`。证据目录：`Generated/Validation/zero-head-20260920/`。后续命令使用 `--python-exit-code 1`，避免 Blender 吞掉断言退出码。
- 最终 `rtk proxy python -X utf8 Tools/Validation/validate.py all` 通过：EditMode 130/130、PlayMode 39/39、Windows 主程序构建成功，日志 `Generated/Validation/20260920T091155306649Z/`。直接战斗版也构建成功，源码摘要一致。
- 可见 Player `Generated/Acceptance/zero-head-20260920-02/` 退出 0、result PASS、日志 `YHRS_ACCEPTANCE_PASS`，无脚本异常；有既存 D3D12 info queue 查询诊断。已查看世界/战斗中立、抬头、低头和返回截图，五官可见、俯仰生效，完整行走和战斗返回流程通过。
- `...-01/` 发现面朝向问题，即使流程 PASS 也不作为最终美术证据。近景用控制器角度采样真实头部姿态，加固定镜头及临时补光；并非真人物理鼠标手感验证。
- 已查看前后左右和脸部实际 Blender 渲染。当前是进一步精修，不能称为四视图成稿质量。

## 下一步是什么

- 用户可打开 `Builds/SingleGunSlice.exe` 或 `Builds/Preview/SingleGunBattlePreview.exe`，上下移动鼠标体验头部跟随。
- 从 `Tools/BlenderAutomation/refine_zero_v05.py` 继续细化发束衔接、脸部神态、围领过渡和衣物层次；精细蒙皮、手指握持、布料动画仍待制作。

## 交接与提交

- 更新 HANDOFF、当前状态、操作设计与 Blender 工具说明；本轮资产、源码、测试和文档纳入本地提交。
- 构建程序、验收日志和自动截图留在被忽略的 Builds/、Generated/Validation/、Generated/Acceptance/，不纳入 Git。
