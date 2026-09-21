# 快拔套错绑与跑步回收修正（2026-09-20）

## 本次做了什么
- 修正快拔套“位置在一条腿旁、父骨却是另一条腿”的坐标错误。旧版距实际右小腿中点 0.339 m；现在按 `Shin.R/Foot.R` 及左右腿骨定位外侧，绑带朝内，屈腿收枪沿套子局部方向。旧正 X 断言改为解剖骨骼距离判断。
- 修正 Run/ArmedRun 落地垂直速度突变；骨盆抬高 4 cm，摆腿回收时增加平滑脚踝伸展，落地前回正。第一轮画面检查发现回收脚仍水平，补充先失败的脚踝回归后再修正。游戏 Blend/FBX 重生成，原源雕塑和战斗规则保持。
- Blender 完整测试日志 `Generated/Validation/boot-gait-final-blender-test.log` 为 PASS；最终 Unity `Generated/Validation/20260921T034911173459Z/`：141/141 EditMode、47/47 PlayMode、主构建成功。中途一次全量 46/47 失败是旧测试错误要求枪在正 X，已按实际骨骼修正并复测。
- 最终可见 Player `Generated/Acceptance/boot-gait-fix-20260920-02/` 退出 0、result PASS、日志 `YHRS_ACCEPTANCE_PASS`。已检查套子、Run 两相位近景、侧面落地/回收及连续关键帧；新增 `-weaponReview` 的 Run 截图。第一轮 `-01` 是脚踝补修前版本。
- 主程序和战斗预览均重建；预览日志 `Generated/Validation/preview-boot-gait-fix-20260920.log`。主回执源摘要与当前工程一致。配置生成器重建 controller 过渡 ID，过渡语义保持；生成/构建证据不入库。源码、派生资产、文档纳入本地提交。

## 下一步是什么
- 在新版 `Builds/SingleGunSlice.exe` 侧面连续跑步，按实际观感确认是否还需调整承重和身体节奏；此次修正了已证实的几何与轨迹问题，不以测试代替审美结论。
- 取枪手与握柄仍是近似接触，地形 Foot IK 仍未实现。后续若反馈这些问题，分别检查 GunDraw 约束和地形适配，避免再次靠扩大摆臂代替定位。
