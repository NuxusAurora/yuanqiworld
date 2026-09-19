# Git 提交流程与积压改动入库（2026-09-19）

## 本次做了什么

- 确认 Git 仓库在 `YuanQi_3D/`，上一级工作区不是仓库。当前分支从唯一初始化提交 `77d36a0` 分出，后续工作长期未提交；身份配置正常，没有锁文件或生效的提交钩子。
- 清点已有积压：37 个已跟踪文件有修改，151 个未跟踪文件约 14.08 MB，包含此前各轮的代码、Unity `.meta`、Blender/图片资源、设计和工作记录。缓存、构建产物、本地验收录制继续由 `.gitignore` 排除。
- 在工作区和项目 `AGENTS.md` 写明仓库位置与完成任务后创建本地提交的规则。工作区 `AGENTS.md` 位于仓库外，只影响本地工作区；项目 `AGENTS.md` 会随仓库版本化。
- 新增 `.gitattributes`，让 Git 空白检查识别 CRLF Markdown 与 Unity 序列化文件的空字段。此前 `git diff --check` 报这些格式造成的错误；修改后退出码为 0。
- 更新 `HANDOFF.md`，把积压成果与本次流程修复分开记录。本轮在 `refactor/engineering-review-20260919` 分支创建本地提交；仓库尚无远端。
- 本次验证：`rtk git fsck --full` 退出 0；`rtk proxy git diff --check` 退出 0；RuleResolver 6/6、Validation 4/4、AudioPipeline 1/1。当前 Unity 编辑器有多个进程，未重跑 Unity 测试；上一轮的 22/22 EditMode、13/13 PlayMode 和 Windows 构建证据见 `2026-09-19-05-engineering-refactor.md`。

## 下一步是什么

- 后续每次完成已授权任务，按项目 `AGENTS.md` 检查暂存清单与空白检查，更新交接和独立 WorkLog，然后本地提交；若需跨机器备份或协作，先配置用户指定的 Git 远端。
- 游戏开发继续按 `HANDOFF.md` 的原型角色朝向、枪口锚点、返回点遮挡及 v04 模型接入事项推进。
