# 图片到混元 3D 资产 skill（2026-09-23）

## 本次做了什么

- 新建仓库级 `.agents/skills/yuanqi-hunyuan3d-asset/SKILL.md`，描述单件资产规划、同一物体的多角度参考图、混元 MV 模式带纹理 GLB、Blender 微调、Unity 接入与验收的可复用流程。
- 在 `AGENTS.md` 增加使用时机和 skill 路径，并更新 `HANDOFF.md`。流程沿用现有混元本机入口、Blender 静态资产四视角检查及 Unity 验证排队规则。
- 核对本机启动器与 `gradio_app.py`：启动器可选 `--mv`；MV 模式支持 Front/Back/Left/Right，当前保存配置仍是 `--mini`。本机网页的 MV 贴图阶段使用 Front 图。未切换服务或下载 MV 权重。
- 本次只编写 skill；未生成具体图片或模型，也未运行 Unity。

## 下一步是什么

- 收到具体特效实体或地形模块需求时，按 skill 制作一致的多视图，切换并核验 MV 模式，保存采用资产并以 Blender/Unity 实际结果校准流程。
