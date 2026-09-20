# 身体下方落地、双手掌心朝内与移除背后小毛巾（2026-09-20）

## 本次做了什么

- 用户指出上轮改后双手都朝上，并两次明确要求接地点在身体正下方。主 Agent 读取当前状态并执行根、Animation、Models、Development、Characters 规则，无 Tag 覆盖或冲突。
- 纠正上轮诊断：源模型掌心朝前，屈肘后朝上；把空手手腕转角从 75° 收至 10° 会加重上翻。初步检查指尖高度后，进一步定位到掌心平面，未采用翻转手指弯曲方向的假设。现在双手掌心向内、拇指边朝上，空手轻握拳；持枪动作手腕统一为约 85°，包含 Fire，保留既有挂枪校准和随手运动机制。
- 实测旧 Run/ArmedRun 接地时脚踝位于髋部前方 0.349 m；现在约 0.039 m。接地轨迹由前伸跨步改为髋部下方接地、向后支撑、脚尖蹬地、摆腿回收。单脚支撑由 40% 改为 25%，相对地面运动仍对应 1.8 m/循环，测试检查支撑和脚尖阶段不滑动。脚部离线 IK 全部烘焙进 FBX；跑速 3 m/s、Shift 操作、实际约 83°～89° 肘角继续保留。
- 用户追加移除背后小毛巾。定位到 `Z06_Folded_Hood` 和包边 `Z06_Hood_Edge`，从游戏派生资产过滤，保留颈部围领及 v06 源雕塑。最终资产检查记录 `BACK_CLOTH_REMOVED_NECK_WRAP_RETAINED`，已查看实际 Player 的背部与侧面外观。
- `test_zero_run.py` 先同时复现接地点过前和掌心朝上；用指根几何平面及拇指边方向替换旧局部角度断言。修改后快速步态与完整资产测试通过，最终日志 `Generated/Validation/run-no-back-cloth-asset-test.log` 含 `ZERO_V04_GAME_CHARACTER_TEST_PASS`。
- Unity 新用例 `RunningPalmsFaceInwardAndPistolStaysUpright` 先以旧掌心向上分量 0.891 失败（`run-palm-red.xml`），资产导入后通过（`run-palm-mount.xml`）；枪械相对手部握持测试补入 Run。移除布片后最终 `Generated/Validation/20260920T141139009767Z/` 为 EditMode 135/135、PlayMode 42/42 和主构建成功。预览构建 `Generated/Validation/preview-run-nohood-20260920.log` 为 Success。
- 最终可见 Player `Generated/Acceptance/run-underbody-nohood-20260920-01/` 退出 0、result PASS、日志 `YHRS_ACCEPTANCE_PASS`。实际 W + Shift 输入走完整流程；`-walkReview` 保留 48 帧连续跑步采样，另增加六个精确相位的侧面冻结图及背面图。已查看左右接地、支撑、蹬地和带枪正侧面图，区分冻结相位检查与实际输入验收。

## 下一步是什么

- 重启 `Builds/SingleGunSlice.exe`，按住 W + Shift 从侧面观察完整循环，对照 `run-side-000.png` / `run-side-500.png` 的左右接地位置和掌心方向判断动态观感。技术测试通过不代替用户对跑步自然度的判断。
