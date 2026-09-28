# 冒险三扇存档门（2026-09-27）

## 本次做了什么

- 只读核对旧项目当前磁盘的 AdventureSaveSlotService、FileAdventureProgressStore、AdventureSaveData；适配三槽隔离、JSON 校验和临时文件原子替换，采用独立 3D 格式，不导入旧节点地图进度。
- 主房间冒险入口改为独立 AdventureSaveRoom，复用现有房间和开门动画；三个门对应存档 1–3，展示空档/继续、保存时间及错误。空档新建，已有档续玩，B 返回。
- AdventureSaveStore 保存位置、旋转、镜头、全部资源及恢复计时，守卫健康/元气/射击/警戒/巡逻快照。探索周期和稳定事件保存；新档开场、续档直接恢复；死亡保留现有重生规则。损坏/非法/未来格式不覆盖；写入失败阻止返回并提示重试。
- 更新场景生成、构建列表、导航测试、原划船诊断入口；新增跨进程 Player 验收和存储测试。最终门牌提高并放大编号，避免门框遮挡。
- 更新 HANDOFF/RUNBOOK，保留并行相机与武器任务。Unity Animator 等价 transition ID 重排未纳入本次提交；本地证据及测试存档均不提交。

## 实际验证

- 队列 #179：场景生成成功。
- #181，`Generated/Validation/20260928T045601629517Z/`：EditMode 188/188；PlayMode 122/123，唯一失败为新增返回测试手动 InputSystem.Update 后动态更新清除了 wasPressedThisFrame。保留运行时 B 行为，改为让正常动态更新投递按键。
- #185：BeachAdventureTests 3/3，`Generated/Validation/adventure-save-beach.xml`；#190：新增写入失败阻止离开/重试回归后 4/4，`Generated/Validation/adventure-save-final.xml`。
- #191：Windows 构建成功，`Generated/Validation/20260928T050733966476Z/`；实际文件 `Builds/SingleGunSlice.exe`。完整 Unity 源摘要与回执一致：`fb433fbbd33fc1ce27b672b89ed41f37ae9bc227f2ca243c76c246c4656a3469`。
- `Generated/Acceptance/adventure-saves-release/`：write/read 两个独立 Player 进程均退出 0、PASS。覆盖三扇门开门/穿过、新档独立资源、角色位置、守卫死亡保存、跨进程读取、错误槽保留与会话回滚。仅使用显式临时目录，不碰玩家文件。已查看最终空档/续玩/损坏槽门牌和续玩资源画面；门框遮挡已修正。
- 原划船验收第一次发现内存位置恢复触发旧“跳跃泄漏”断言（实际为先前走跑后更高的地面位置）；改为每轮新内存夹具，最终 `Generated/Acceptance/adventure-arrival-saves-release/` 退出 0、PASS，覆盖自然划船、跳过、原走跑跳与返回。该诊断不创建玩家存档。
- 解耦复核：17 个程序集无环，World/Battle/UI 不引用 Adventure。存储通过值快照边界，Flow 拥有场景连接与错误处理；事件在销毁时解绑。当前静态会话保留既有归属，没有创建公共存档服务定位器。场景资产是新文件，未改主房间美术或旧项目。
- 未在最后重跑整个 PlayMode；保留完整首轮结果与定向修复证据。未做真人手感、完整海滩步行路线或新音频主观验收。

## 下一步是什么

- 打开 `Builds/SingleGunSlice.exe`，从主房间冒险门进入并试玩三个槽，正常退出再重开继续。
- 日后增加新关卡/巡逻路线时扩展版本化 DTO 和校验；当前 v1 适配现有海滩六点巡逻。旧版节点存档迁移、删除/重置功能不在本次范围。
