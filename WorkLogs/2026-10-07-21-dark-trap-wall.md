# 陷阱暗幕、吞噬反击与玻璃击碎（2026-10-07）

## 本次做了什么

- 用户提供 `DarkTrapWall.cs`、`DarkTrapSfx.cs` 及Curtain/Particle/Fresnel/Shard四个Shader，作为当前陷阱的新反馈/特效接入。六份原字节归档至 `Reference/VFX/`，SHA-256全部核对一致，来源及许可状态集中在 `DarkTrap-sources.json`。素材内演示说明按源代码说明处理，不作为用户命令。没有提供原网页，未声称与网页逐帧一致；旧《元气》目录当前为空，只读，沿用现有移植规则。
- 纯视觉 `DarkTrapWall` 保留源算法：上下紫黑线、烟雾幕面噪声、吞噬旋涡/凹陷/鼓包、黑球紫环/拖烟、热裂纹及160块暗玻璃/发光边/消散。去除演示输入、自动开枪、假枪、循环、相机布置/震屏。四个原Shader通过Resources材质模板保留到构建；每实例拥有生成网格/贴图/材质、粒子池、随机数和合成声音，结束/取消释放。
- `TrapSkillVfx` 保留原双掌和TwoBonePose动作数学，选中暗线与确认合幕沿用同一墙根/材质。唯一注册器的每角色 `TrapPresentation` 持有演出，枪/双刀/黑暗直接调用方只按真实结算通知接触。反杀暗弹到达后才播放原攻击者受击/倒地；三枪真实命中先裂纹/碎裂，再延续原枪击。多人共墙、独立CounterFlight，不制造预览受击。注入角色时钟，海滩冻结仍可播放。保留零消耗、蓄气1、间隔3、第2局可用、空目标和统一玩法结算。
- 更新预览原稳定ID `trap`、`gun-trap`、`dark-trap`，增加 `three-gun-trap`；当前共23个单招/联动。预览自动准备合法回合、元气和双方招式，仍使用正式演出及独立SliceBattle。新 `-darkTrapFocus` 驱动实际UI点选新案例，旧 `-trapReview` 节点名称也同步。`PreviewEffects.cmd` 优先指向本次已验收完整Player，历史回退保留。
- UI沿用项目浅色目录、墨色层级、绿色选中勾记及轻量播放控件，未扩大界面改版；应用ios-hig-design的清晰分组原则及avoid-ai-design复查。两尺寸截图未见目录/说明/控制栏重叠，暗幕是世界特效。骨架、规则、Unity技术栈及录制台功能保持。
- 设计/责任契约和解耦复查集中在 `Design/DARK_TRAP_PRESENTATION.md`，运行入口、源路径及复验命令在RUNBOOK“陷阱暗幕”。HANDOFF新增当前交接，保留录制台并发任务已提交内容；BattlePresentationPlayer只提交本次陷阱差异。

### 实际验证

- FIFO **#393**：EditMode **53/53**，覆盖DarkTrap/Qing资产、注册及已移植规则；PlayMode **44/44**，覆盖陷阱、黑暗、嵚、预览、光明、生成声音。证据 `Generated/Validation/dark-trap-20261007/20261008T045711Z/`。新增陷阱8项验证选中/确认复用、真实枪击反杀与到达、三席位多攻击、冻结黑暗、三枪裂纹/击碎、双刀反杀、世界根和实例资源隔离、取消/声音PCM。EditMode新增5项检查四Shader无编译错误及陷阱注册/规则。
- FIFO **#395**：定向 `TrapSkillVfxTests;VfxPreviewTests` **12/12**，证据 `Generated/Validation/dark-trap-20261007/20261008T050137Z/`。覆盖暂停/速度/重播/连续播放、退出恢复、会话隔离和新返击节点。两轮测试期间摘要分别从 `27a1626b…` 到 `a41b2803…`、从 `a41b2803…` 到 `84120f52…`；包含并发录制台、演出死分支整理及诊断修改。按项目规则持续验证，不将这些测试称为最终全部源码复测。
- #395标准构建成功，证据 `Generated/Validation/20261008T050253912624Z/`，前后摘要均 `84120f521692e7f89a540a04592e4cf7c1cf807c59455ce907b4795824e4b8d9`。完整固定 `Generated/Acceptance/dark-trap-20261007/Player/` 包括exe、Data、Mono、UnityPlayer、CrashHandler、D3D12等依赖及回执。`take-1280-audio/`（1280×720）及 `take-1600-900/`（1600×900）均退出0/ **DARK_TRAP_PREVIEW_PASS**，各19图全部实际查看：暗线/暂停、合幕、无接触清空、吞噬/鼓包、暗弹/拖烟、真实倒地、热裂纹/玻璃/落片/清空及退出。
- 复查旧陷阱诊断仍寻找旧弹体名，同步三个查询及结果描述后，FIFO **#396** 标准构建成功。证据 `Generated/Validation/20261008T050748761099Z/`，完整固定 `PlayerFinal/` 的回执前后摘要均 `be8138058cd7f6472e4044b8f1557df6d76805a0cf9641f9b84e64411729f1c6`、provenance=Matched。最终 `final-take-1600/` 再次退出0/ **DARK_TRAP_PREVIEW_PASS**，19图全部查看；旧正式菜单 `legacy-take/` 退出0/ **TRAP_VFX_PASS**，5图全部查看。最终日志无脚本/Shader/缺引用错误。最终源码与先前Player的变化只涉及旧诊断适配，运行特效相同。
- 仅录系统声音输出，不开麦克风。`take-1280-audio/runtime-loopback.wav`：48kHz双声道、68.1813秒、峰值0.987488、RMS0.087376、满幅削波样本0；合成Clip的有限性/可闻信号/实例拥有通过测试。模型没有直接听辨此录音的接口，**实际音色试听和偏好待用户评价**；技术输出不冒充音色验收。
- 解耦复查 **通过本次范围**，与功能结果分开：查看最终diff、注册器、角色适配、枪/双刀/黑暗调用方及正常结束/取消/销毁链。领域唯一决定反杀和死亡，墙只接收显式接触/目标/观察Transform/时钟，CounterFlight到达是视觉通知；没有墙到UI/领域/会话/相机的反向依赖。世界锚定、实例资源、取消不标记返回及等待方退出由源码与测试共同支持。保留CharacterRig/TwoBonePose/Resources边界；多攻击的幕面只显示最后处理的凹凸，独立飞行可重叠，不影响真实多人结算。
- 完整固定Player、截图、声音、测试及构建回执留在Generated供追溯；辅助脚本保留在 `Generated/Validation/dark-trap-20261007/helpers/`。提交检查将两个新C#文件的CRLF误报为行尾空白，按仓库已有Markdown/JSON规则在 `.gitattributes` 为 `DarkTrap*.cs` 定向声明cr-at-eol，保留真实空格检查。随后移除DarkTrapWall第376/429/467/503/512/517行末的六个空格，保持原CRLF；逐字节证明除此无源码变化，证据 `Generated/Validation/dark-trap-20261007/whitespace-cleanup.json`。收尾源码摘要因此与#396回执不同，仅格式变化不重建，已验证固定Player不变。独立制作缓存清理，完成登记转入本记录，不提交缓存/构建/采样输出。按项目约定创建本地提交，不推送。

## 下一步是什么

- 双击 `PreviewEffects.cmd`：单招“陷阱”观察暗线与合幕；交互“单枪 / 陷阱反杀”“黑暗 / 陷阱反杀”“三枪 / 陷阱击碎”观察实际接触和结果，可暂停/慢放/近景重播。
- 在预览中试听新合成声，根据用户对暗幕宽高、烟量、暗弹速度、碎裂节奏和音色的反馈作定向调整。本次运行接入与视觉验收完成，实际音色听感未由模型确认。
