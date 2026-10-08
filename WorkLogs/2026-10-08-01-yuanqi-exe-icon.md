# Windows EXE 元气图标（2026-10-08）

## 本次做了什么

- 按用户“把exe图标也换成这个”的要求，复用最后确认的新版元气菱形双折角/两组断线。`Tools/Branding/export_player_icon.py` 从唯一 `Design/Brand/yuanqi-logo.json` 生成9个尺寸PNG和7档 `Design/Brand/YuanQi.ico`。不重新生成或更改标志轮廓；黑色标志高度占84%，白色圆角底/透明四角适配深浅桌面。
- 按ios-hig-design的图形对比/留白及avoid-ai-design的品牌优先/克制原则检查实际尺寸，没有添加文字、渐变、发光或装饰。16px完整形体可辨，两组短断线变细；24px以上更明确。此Windows打包任务不使用Apple平台专用尺寸/API。
- `Unity/Assets/Editor/PlayerBranding.cs` 验证图片/尺寸，关闭mipmap及纹理压缩，再设置默认128px和Standalone八档图标。PNG/meta及 `ProjectSettings/ProjectSettings.asset` 保存绑定；`YuanQi3DSliceScaffold.BuildPlayer/BuildBattlePreviewPlayer` 各增加一次纯Editor配置调用，后续构建自动沿用。没有修改产品名称、游戏运行逻辑、场景或旧项目。
- 品牌说明、RUNBOOK和HANDOFF已更新。此任务开始于10月7日，生成证据目录沿用20261007；完成日期按最新客户端日期10月8日写新记录。

### 实际验证

- 导出退出0/YUANQI_ICON_EXPORT_PASS；PNG尺寸和ICO七档目录检查通过。已查看源图标在深浅背景的16/24/32/48/64/128/256px预览。
- Unity FIFO **#408**：配置退出0/YUANQI_PLAYER_ICONS_PASS。日志确认默认[128]、Standalone[1024,512,256,128,64,48,32,16]；标准Windows构建成功。配置日志 `Generated/Validation/yuanqi-exe-icon-20261007/configure.log`；构建日志 `Generated/Validation/20261008T065421687137Z/build.log`。
- 完整固定Player在 `Generated/Acceptance/yuanqi-exe-icon-20261007/Player/`，包含Data、Mono、根部全部DLL及回执。EXE SHA-256 `0f13ff642181d65893805e137876844e8422a7b18f3a4af1663263aefdc9c12b`。构建前后摘要相同 `3f518ae53b22c2f7ee230c8220d3bc5e7eff3a534e8a32a324904946b43e8d06`，回执Matched。
- 原生PE资源RT_GROUP_ICON 103含16/24/32/48/64/96/128/192/256px九档。16/32/48/64/128/256六档与品牌源像素一致；Unity额外生成的24/96/192档按相邻较大槽缩放。最初直接比较24px独立渲染图片失败，逐档探测确认它来自32px缩放；按此实际资源合同核对后，深浅背景平均RGB误差最高1.84/255。多档完整轮廓和两组断线均实际查看，没有误将Unity派生尺寸视为额外可配置槽。
- 初次窗口检查将原生64px HICON强制绘制为32px，GDI最近邻缩放导致比较失败，程序被检查器终止，`take-01`不作为成功证据。改为查询HICON原生位图尺寸并以64px绘制后，与EXE64px资源平均RGB误差约0.45/255；提取的实际窗口图标已查看，正确采用新版标志。
- `take-02`实机退出0/ARENA_PLAYER_PASS，沿用已有岛屿/走跳/进入返回检查；图标证据为 `icon-verification.json`、`exe-icon-sizes.png`、`runtime-window-icon.png`，检查助手保存于 `Generated/Validation/yuanqi-exe-icon-20261007/helpers/verify_icon.py`。本次以PE资源和运行窗口HICON的原生提取验证外观，不把构建成功单独作为视觉验收。没有新增镜像实现的单元测试，也未重跑与图标无关的全量战斗测试。
- 构建完成后并发钢铁龙爪任务新增/修改Battle/Preview等源码；按项目规则继续验收保存的固定Player，不重建或拒绝回执。其后续源码未由本次固定副本验证。提交收尾对本任务ProjectSettings及新meta仅去掉Unity生成的行尾空格；图标GUID、尺寸、导入设置和EXE二进制保持。

### 解耦复查

**通过本次约定范围**，与功能/外观结果分别判断。最终diff及两个构建调用方已检查：JSON唯一源→确定性PNG/ICO→纯Editor配置→PlayerSettings/PE资源为单向依赖；配置没有运行域引用、静态会话状态、监听器、任务或需取消的运行资源。缺失PNG/尺寸/平台槽先抛出错误，不修改场景；两套数组加载成功后才更新品牌绑定。Texture由AssetDatabase管理，打包后由Windows持有图标；无需新增运行清理入口。保留既有UnityEditor/BuildPipeline外部依赖，品牌替换入口是JSON与专用Editor配置，没有为简单资源改动增加公共管理器。复查不覆盖并发钢铁龙爪或历史构建架构。

- 活动workbook仅移除本任务记录，保留并发任务；验证助手/必要证据留在Generated，构建和缓存不进入Git。仅品牌资产、纯Editor源/meta、图标设置和交接文档纳入本任务提交。已授权完成后正常推送当前分支一次，结果由最终回复报告。

## 下一步是什么

- 启动 `Builds/SingleGunSlice.exe` 查看新版程序/窗口图标；完整固定副本及多尺寸证据见上述目录。后续构建自动继承品牌，无需手工改EXE资源。
- 历史固定Player保持其原构建图标；如以后重建预览或录制台，既有构建入口会使用新版。并发钢铁龙爪由对应任务继续验证。
