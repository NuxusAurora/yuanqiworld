# 《元气》分件角色案例与来源

需要本机案例或溯源时读取。主流程/清单/助手独立于原项目；角色专用代码不随技能复制，目标项目建立自己的骨架、绑定和导出器。

提取依据为 2026-10-07 磁盘的已完成记录 `WorkLogs/2026-10-07-01-zero-chin-refinement.md` 和 10-05/06 分件/接入文档。另有下半脸重生成活动任务，未完成内容不作为已验证案例。

仓库：`D:/Code/codex/codex-work/yuanqiworld/YuanQi_3D/`。继续本项目以当前 AGENTS/HANDOFF/最新 WorkLog/RUNBOOK 为准。

| 阶段 | 仓库内来源 | 可迁移经验 |
| --- | --- | --- |
| 参考 | `Blender/Characters/ZeroModular_v07/{References,Parts}/`、`PROMPTS.md` | 完整四视图，再做各件小四视图 |
| 裁切 | `Tools/BlenderAutomation/prepare_zero_modular_views.py` | 白底横排四件，共同比例/高度、裁切记录和哈希 |
| 生成 | `Tools/BlenderAutomation/generate_zero_modular.py` | 串行、保存 GLB、每件完成绑定；通用助手增加恢复哈希核对 |
| 装配 | `Tools/BlenderAutomation/{zero_articulation,build_zero_modular}.py` | 共享骨名/层级、尺寸/镜像、拓扑与权重分区 |
| 手部 | `Tools/BlenderAutomation/zero_modular_hands.py` | 连续掌指、腕轴/指骨/皮肤一起修订 |
| 修订 | `Tools/BlenderAutomation/zero_modular_{proportions,pose,face}.py` | 比例/Idle/解剖蒙皮、局部法线保留、防重复标记 |
| 核验 | `Tools/BlenderAutomation/verify_zero_modular.py` | evaluated pose、接缝/腕轴/下颌、FBX/GLB 回读 |
| 游戏导出 | `Tools/BlenderAutomation/export_zero_modular_game.py` | 制作/游戏源分开、动作与掌心接触、稳定引用 |
| 引擎 | `RUNBOOK.md`、`Tools/Validation/README.md`、上述 WorkLog | 定向测试、完整 Player、实际动作和近景 |

案例为 head/torso/pants/forearm/boot 五组，前臂/靴为单侧源再处理左右，20 张单独视图，白模/纹理源/绑定件永久保存。混元不生成骨架，Blender 使用既有 52 骨绑定。

head 回执：URL `http://127.0.0.1:8081`、模型 `tencent/Hunyuan3D-2mv/hunyuan3d-dit-v2-mv-turbo`、5 steps、guidance 5、octree 256、num_chunks 8000、seed 100507，只是本机可重复起点。

已完成制作版 29 网格/52 骨/7 动作，游戏版 25 网格/14 动作。制作静态 FBX/GLB 不含动画；游戏 FBX 烘焙所需动作。Unity 稳定入口 `ZeroV04Game.fbx`、`ZeroV04Visual.prefab` 名称用于保持引用。

袖身融合需拆拓扑；手部校正影响指骨/掌心/持物；rest pose 修订还需检查旧 Idle；水平高度混权重会拉扯下颌。具体百分比/毫米/角度/网格数都是案例参数。

原脚本硬编码 Zero 路径、坐标、骨名、动画和配件，迁移时提取算法并显式配置，不运行原项目构建器来写另一个项目。技能不打包原角色模型/参考/动画或第三方模型权重。
