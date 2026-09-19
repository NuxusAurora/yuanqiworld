# 2026-09-15 新标准 Input System 与 URP 迁移

## 本次工作

- 经用户授权，在当前 `main` 工作区直接执行技术基线迁移；旧《元气》项目未写入。
- 通过 Unity Pipeline 安装 `com.unity.inputsystem: 1.20.0` 与 `com.unity.render-pipelines.universal: 17.6.0`。
- 添加 `YuanQiGameplay.inputactions`，将世界移动改为 `Gameplay/Move`（WASD、方向键、手柄左摇杆），并将 uGUI EventSystem 改为 `InputSystemUIInputModule`。`activeInputHandler` 设为 `1`，不再依赖旧 Input Manager。
- 创建 `YuanQi3D-URP.asset` 与关联 Universal Renderer，配置为默认渲染管线；转换 `Assets/Materials` 下 16 个材质至 `Universal Render Pipeline/Lit`，保留常用材质外观参数。
- 新增 `WorldInputTests` 与 `UrpMigrationTests`。迁移后专用测试通过；完整 Unity EditMode 14/14、PlayMode 5/5 通过。`console_status` 无编译失败、无 Unity 控制台错误或警告。
- 用于创建 URP 资产与转换材质的 `Unity/AgentScripts/YuanQi3DUrpMigration.cs` 为一次性编辑器外脚本，完成后已删除；正式资产与配置保留在 Unity 工程中。

## 当前状态

- Graphics Settings 默认渲染管线：`Assets/Settings/YuanQi3D-URP.asset`。
- 输入后端：Input System only；游戏代码未保留 `Input.GetAxis` 或 `StandaloneInputModule` 调用。
- 迁移相关变更与既有工作区改动均未提交。

## 下一步

1. 用 Unity Player 人工检查世界和战斗场景的实际光照、材质和 UI 观感。
2. 后续功能通过 `YuanQiGameplay.inputactions` 扩展输入动作，不回退到旧 Input Manager。
3. 提交前按主题审阅并拆分脏工作区中的前序改动与本次迁移改动。
