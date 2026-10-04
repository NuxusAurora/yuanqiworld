# 真实宣传片录制（2026-10-03）

## 本次做了什么

## 真实宣传片录制（2026-10-03）

- 已交付桌面 `C:/Users/jacky/Desktop/作品宣传片/`：yuanqi-light-dark.mp4（14.03 秒，1,073,542 字节）、xiaobai-pet.mp4（15 秒，505,911 字节）及同名 JPG 封面。未上传、推送或发布。
- 先确认 #251 成功退出、队列空、锁不存在，运行原 Player 后复现夹具重复 Advance 异常。原表现完成回调会推进回合；LightDarkShowcase 改用已有 guarded AdvanceResult。仅必要修复构建 #252，退出 0；未更改场景、技能、动画或战斗规则。
- 最终元气真实 Player：同时存在原 LightSkillVfx 与 DarkSkillVfx、敌方 Health=0、Defeat 状态检查通过，182 张真实渲染帧，Time.timeScale=1；按 frame-times.csv 的实际时间编码，实际采样约 13fps，输出 30fps，不补造动作。第一回合双方 Energy，第二回合敌 Dark、玩家 Light，包含碰撞及倒地收尾。中途出现原程序选择卡片，未另加文案。
- 小白运行完整副本内原 pet.py/Pet 与 cake.py/Cake，在干净背景区域捕获真实分层窗口；录制脚本调用原散步/拖拎/投喂入口，原代码自动追蛋糕、碰触后吃两遍并播放爱你。未合成素材动画，未修改原素材；未干预用户已有桌宠或桌面图标。放置起点、朝向及可达蛋糕位置用于构图。
- 两段完整解码成功，无检测黑帧；逐段图像核对动作、完整入镜、开头无加载、结尾保留动作后的停留；原生待机/倒地停留并非录制冻结。两段均为 1280x720、30fps、H.264、yuv420p，moov 位于 mdat 前，每段小于 20MB。视频无音轨，未添加音乐、字幕。
- 证据与可复现脚本：`C:/Users/jacky/Documents/Codex/2026-10-03/task/promo-real-evidence/`，含 verification.json、原始元气截图/时间表/PASS、运行日志、小白状态追踪及录制脚本。修正后的完整 Player 保存在 `C:/Users/jacky/Documents/Codex/2026-10-03/task/yuanqi-player-fixed/`，原 #251 输出保留。
- 结构检查范围仅录制夹具：Diagnostics 单向调用 Flow 现有控制器的安全入口；业务、领域与特效无反向依赖或新共享状态。编译和最终实机断言通过；没有重跑全量测试。
- 下一步：用户手动审阅并发送给 raddot；已有场景与其他历史待办继续见前文。本任务缓存清理后，复录直接复用保存的 Player，不因源码变化默认重建。

## 下一步是什么

用户检查桌面成片并手动发送 raddot。复录使用保存的完整 Player 与原桌宠程序。
