# 手臂自然下垂与摆动平面对齐（2026-09-20）

## 本次做了什么
- 按用户要求消除待机、行走、跑步及持枪分支的侧向外张。源骨架为 A-pose，旧待机手腕在肩外约 13.1 cm；在动作烘焙时依据骨骼静止方向校正上臂和前臂，并抵消父级校正，保留掌心方向与前后摆动。跑步肘角仍约 83°～89°。
- Blender 对齐测试先复现 0.131 m 偏移，修正后六种动作逐帧横向对齐；完整 Blender 资产测试 `Generated/Validation/arms-down-blender-test.log` PASS。游戏 Blend/FBX 已重建，源雕塑及专项战斗动作不改。
- Unity 完整验证 `Generated/Validation/20260921T040115000460Z/`：141/141 EditMode、48/48 PlayMode、主构建成功。新增运行回归覆盖 Idle/Walk/Run、空手/持枪及四相位，主回执源码摘要一致。
- 可见 Player `Generated/Acceptance/arms-down-20260920-01/` 退出 0、result PASS、`YHRS_ACCEPTANCE_PASS`。新增正面待机/跑步相位图，已查看正面与侧面：上臂下垂、跑步不再向两侧张肘，前后摆臂仍在。预览构建日志 `Generated/Validation/preview-arms-down-20260920.log`；主程序及预览版均更新。
- 更新交接与工具文档，任务源码、派生资产和记录纳入本地提交；Generated/Builds 留作未入库验证产物。

## 下一步是什么
- 在新版主程序观察待机与连续跑步。若继续反馈手臂轮廓，分别检查袖子网格的宽度和骨骼位置，不把宽袖外轮廓误当作骨骼外张。
