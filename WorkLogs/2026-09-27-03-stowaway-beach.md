# 偷渡海滩环境与探索展示（2026-09-27）

## 本次做了什么

- 核对旧项目 ChapterOneContent、ChapterOneRevealContent 和 StowawayBeach 图片；保留月夜登陆、工业港口及两段原剧情。旧项目只读，详细空间布局标记为表现推断。
- 使用 `D:/tool/earth-builder` 实际 WorldConfig/WorldBuilderGenerator，保存来源 SHA-256，在 `Unity/Assets/StowawayBeach/Editor/EarthBuilder/` 适配独立路径、程序集和 URP，去除原演示控制器。上游工具未修改。
- 制作 256 m 高度图海岸和四层地表；Blender 六件模型为小艇、两种礁石、吊机、货箱和木桶，保存源文件、四视图、FBX 及重建脚本。补充码头、仓库、能源管线、哨所入口、月夜天空/海面、雾和植被，复用既有 ZeroStyle 资产。
- 独立 Player 支持第三人称步行、跳跃、飞行与原剧情阅读；没有接入战斗、冒险进度、存档或环境音。正式游戏入口保持不变。
- 源码、重建/验收命令见 `Tools/StowawayBeach/README.md`；设计见 `Design/STOWAWAY_BEACH.md`。生成目录不提交；首次检出需通过 Generate Level 重建。

## 实际验证

- 六件 FBX 在 Blender 往返检查尺寸、UV、材质成功：`Generated/Validation/stowaway-beach/fbx-roundtrip.json`。
- 多轮可视检查中修正导入根节点比例导致资产过小、礁石轮廓与散布、月亮噪声、shader 保留字编译错误和哨所摄影机被墙遮挡。增加显式 ShaderHasError，避免仅凭 BuildReport 误报成功。
- 最终 Unity 队列 #116：编译、地形图层、URP 材质、路线高度、模型碰撞/尺寸检查及 Windows 构建成功；`Generated/Validation/stowaway-beach/build-06.log` 无 Shader error、C# 编译错误或异常。
- 最终可见 Player 退出 0，逐帧走通七段 CharacterController 路线；`Generated/Acceptance/stowaway-beach-release/result.txt` 为 PASS。八张环境视角与一张中文游戏 UI 截图已生成并检查；日志 `Generated/Validation/stowaway-beach/player-release.log`。
- Runtime 仅引用 Input System，Editor 依赖自身 Runtime 和 URP；不反向依赖 Battle、Sessions。没有将静态/自动验证写成真人手感、音频、性能预算或全项目回归通过。
- 保留原有角色 Animator、Build Settings、Terrain、桥梁及 Unity/Generated 工作；仅提交本任务源码、源资产、输入和文档，不推送。

## 下一步是什么

- 从 `Builds/StowawayBeach/StowawayBeach.exe` 试玩并收集画面和行走反馈，按目标设备测量性能后决定 LOD/散布预算。
- 后续独立任务接入港口哨所、冒险导航及进度；声音需按项目音频规则另行制作和试听。
