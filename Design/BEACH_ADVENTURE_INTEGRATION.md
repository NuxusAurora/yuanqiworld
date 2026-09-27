# 偷渡海滩冒险接入与划船开场

用户要求：接入原冒险模式，使用以前动作模组；增加划船上岸动画，长按 Space 可跳过。

## 实施与解耦约定

- 主房间复用 RoomDoor 开门机制，显式绑定冒险门；场景跳转由 Sessions/AdventureNavigation 处理，不重置会话。既有人机门及测试世界保留。
- 海滩制作工具提供单独 Adventure 场景，正式 Player 纳入该场景；沿用 WorldPrototypeController、YuanQiGameplay 和 ZeroV04Visual/ZeroV04Game 的 Idle、Walk、Run，不替换动作资产。
- BeachArrivalSequence 拥有开场时间、划桨附加骨骼姿势、镜头和跳过 UI，期间暂停现有移动。正常结束与跳过共用恢复路径：恢复骨骼、碰撞、Animator 和登陆位置，长按跳过必须松开 Space 后才能触发跳跃。
- BeachAdventure 仅负责原两段剧情、海岸边界复位和返回主房间，不引入战斗规则或伪造冒险存档。当前港口后续战斗不在本次范围。
- Runtime 依赖为 World → Common/Sessions/Input/UI 基础设施；海滩 Editor → World 和独立环境生成器；角色、动画与环境通过场景显式引用交接，无 Battle 反向依赖。专用环境预览控制器不进入正式冒险场景。
- 验证冒险门距离/开门/穿门，自然播完、短按不跳过、松手重置累计、长按跳过、结束后不误跳、原走跑动作恢复、往返主房间和既有人机流程。实际 Player 查看划桨、登岸、自由探索截图。

## 内容出处

旧海滩台词与视觉出处沿用 STOWAWAY_BEACH.md。划船/靠岸/登岸镜头为本次用户授权的 3D 表现；不增加新剧情事实。
