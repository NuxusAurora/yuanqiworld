# 全息卡牌选择宣传实录

## 本次做了什么

## 全息卡牌选择实录更新（2026-10-05）

- 用户要求成片能看见展开的全息投影。此前录像关闭全部Canvas，本次仅录制夹具在 -hologramShowcase 时保留 HolographicCard 的原WorldSpace Canvas；其他录制遮挡仍隐藏。没有修改原卡牌设计、动画、素材、领域规则或三回合顺序。
- 选择阶段通过原 ShowCategories/OpenCategory/OpenCollection/Activate 入口演示类别、集合、招式和已选详情。相机按原卡牌WorldCorners包围范围取景，留出展开及阅读停留，确认后回到双方同框镜头。Energy、SingleGun、Light三次展开且选中投影可见的断言通过；另外通过单枪实弹/对面光明及最终光暗重叠/敌人Defeat的实机断言。
- 必要构建 #254 退出0，之后复用同一完整Player录制；没有重复构建或全量测试。最终 20.63秒、4012179字节，439真实截图，实际约21.3fps；按真实时间编码30fps，1280x720、H.264、yuv420p、fast-start，正常速度，无音轨，无新增字幕/音乐。
- 完整解码、黑帧检查通过，并查看整段时间序列、卡牌文字/展开/选中、单枪/光明、光暗对冲及倒地收尾。桌面作品宣传片/yuanqi-light-dark.mp4及同名JPG已替换，小白文件哈希未变。旧元气成片保留在新证据目录previous-version。
- 证据：C:/Users/jacky/Documents/Codex/2026-10-05/task/yuanqi-hologram-evidence，含原始帧、frame-times.csv、三个menu-PASS、gun/result-PASS、encode_verify.py、verification.json。完整可复用Player：同task下yuanqi-hologram-player。
- 结构复核仅夹具范围：Diagnostics单向调用原Menu与Controller；相机和记录生命周期由夹具拥有，无业务反向依赖。原UI美术未改；新取景以实际截图为准。
- 下一步：用户查看桌面新版元气成片并自行决定发送；未上传、发布、推送。

## 下一步是什么

用户观看桌面新版；复录使用保存的Player及上述参数。
