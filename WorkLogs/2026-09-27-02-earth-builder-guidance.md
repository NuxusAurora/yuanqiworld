# EarthBuilder 使用说明（2026-09-27）

## 本次做了什么

- 建立个人 skill `C:\Users\jacky\.codex\skills\earth-builder\SKILL.md`，说明工具自身生成与接入其他 Unity 工程的流程、`WorldConfig` 约束、生成目录替换行为和验证边界。
- 在 `D:\tool\earth-builder\AGENTS.md` 新建工具仓库协作说明；在本项目 `AGENTS.md` 与 `RUNBOOK.md` 加入 EarthBuilder 的入口、隔离范围和队列验证要求，并更新 `HANDOFF.md`。
- 已读取 EarthBuilder 当前 `README.md`、`RUNBOOK.md`、`HANDOFF.md`、配置解析器及生成器，核对说明与现有实现一致。`quick_validate.py` 使用 UTF-8 Python 与 PyYAML 运行，结果 `Skill is valid!`；本项目 `rtk git diff --check` 通过。此轮未运行 Unity 或生成场景，未验收其他未提交的环境工作。

## 下一步是什么

- 实际使用 EarthBuilder 接入本项目的具体场景时，先核对该功能当前工作树，确定输入与生成目录，再按项目 Unity 队列运行编译、场景检查和可见画面验收；将真实入口与证据补进 `RUNBOOK.md`。
