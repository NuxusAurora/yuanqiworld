# 放慢行走、明显摆臂与加长披风（2026-09-20）

## 本次做了什么

- 用户否定上一轮实际效果：腿太快、手臂和披风不动。继续主 Agent 工作，读取最新磁盘交接及规则；加载根、Animation、Models、Development，无 Tag/冲突。保留战斗规则，用户本轮对普通行走节奏的反馈优先于上一轮保留 3 m/s 的实现选择。
- 原版 1.2 米周期对应 3 m/s，实际每秒约 5 次落脚。将普通移动速度改为 1.35 m/s，同时按实际速度驱动 Walk，约每秒 2.25 次落脚。没有单独减慢动画造成位移与脚底速度不匹配。
- 增大空手及持枪摆臂、肘部延迟，保留手枪握指。旧测试中持枪手腕相对胸部前后行程仅 0.057m；新测试要求双手有可见行程。旧“全程手腕低于肩 0.32m”的限制阻止正常摆臂，改为仍低于肩 0.28m，保留侧向展开限制。当前空手最低高度差约 0.298m。
- 用户追加类似《进击的巨人》调查兵团的长披风。参考 Good Smile 官方 Levi 商品造型（链接记录于 Design/WALK_CYCLE_REFERENCES.md），保持当前配色和领口，将派生披风后摆由 0.784m 延长至约 0.546m，稍加宽并留出后方空间，包边及缝线同步延长。v04/v05/v06 源雕塑字节摘要与 HEAD 一致。
- 披风由左右中三根骨改为三列三段，共 9 根披风骨、61 根角色骨。肩部固定，横向与纵向平滑蒙皮，下摆落后于上段摆动；背部硬带固定于胸部。游戏成品保存在稳定的 ZeroV04Game.blend/FBX，生成器可复现，不引入布料模拟。
- 新增 `-walkReview`：可见 Player 中按实际 Animator 满速连续播放，48 帧全身画面连同时间戳落盘。保持旧 -weaponReview；本轮不再以两张姿势截图代替步频验收。世界移动采样时间从 0.6 秒延长到 0.9 秒，适配新的行走速度。

## 实际验证

- 修改前快测失败：ArmedWalk 右腕行程 0.057m、披风测试蒙皮下摆相对胸部仅移动 0.038m。加长前检查失败：后摆 0.784m。Unity `Generated/Validation/walk-cloak-20260920/pace-red.xml`：期望 25% 输入对应 0.3375m/s、旧版为 0.75m/s。
- 最终 Blender `Generated/Validation/walk-cloak-20260920/asset-final.log` 退出 0，含 `ZERO_V04_GAME_CHARACTER_TEST_PASS`；验证长披风、两种 Walk、双腕、真实权重测试条、首尾循环、源表面与 FBX 往返。测试条下摆相对躯干行程 0.113m。真实游戏网格另由 Unity BakeMesh 测试验证。
- 最终 `rtk proxy python -X utf8 Tools/Validation/validate.py all`：EditMode 134/134、PlayMode 40/40、主程序构建成功。证据 `Generated/Validation/20260920T114752607152Z/`。同目录 preview.log 为战斗预览构建；两份回执与当前 Unity 源摘要一致。
- 查看 Blender `Generated/Validation/walk-cloak-20260920/front/` 与 `rear/` 关键帧，后摆到膝上且不同相位轮廓明显变化。首次自定义相对路径被 Blender 解释为 C:/Generated，随后将这 8 张本轮图片复制回项目，并修正渲染脚本以项目根目录解析路径；`render-path-check.log` 验证输出已正确落入项目。
- 可见 Player `Generated/Acceptance/walk-cloak-20260920-01/` 退出 0，result PASS、日志 `YHRS_ACCEPTANCE_PASS`。查看连续帧联系图，双臂、长披风及脚底在画面内；walk-timing.csv 计算实际约 2.248 次落脚/秒。`walk-live.gif` 按记录时间戳组合，约 4 秒原地真实 Animator 播放，有临时验收补光，不冒充真人操作录像。世界移动、停步、战斗、胜利返回另由虚拟输入验收通过。
- `rtk git diff --check` 通过，提交前检查暂存列表和 cached check；本任务源码、资产、文档本地提交，Generated/Builds 不入库。

## 下一步是什么

- 重启主程序体验新的普通步行速度与加长披风；主程序和战斗预览版均已更新。
- 根据用户对连续动作的反馈进一步调摆幅。当前披风为蒙皮动画，没有布料碰撞，急转向或极端战斗姿势仍可能穿插；坡面/台阶脚底适配和独立跑步状态未做。
