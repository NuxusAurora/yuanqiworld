# 元初岛地形布局数据

本目录把两张用户提供的概念图转成**可检查、可修改的布局草案**。它不是测绘图、Unity 高度图、碰撞网格或已经确认的剧情节点表。

## 输入与坐标

- `source-concept.png`：最初带白色路线节点和红色标记的 1536×1024 地图。
- `terrain-concept.png`：去掉界面标记后的 1672×941 地形概念图。
- `layout-spec.json`：人工比对两图后的可编辑数据。所有 `at`、路线和区域点以第二张图的像素为准，左上角为 `(0, 0)`、右为 X 正方向、下为 Y 正方向。`source_px` 保留原图中的标记中心坐标。

为了闭合原图被画幅切掉的北岸，输出画布在顶端加了 100 像素，尺寸为 **1672×1041**。新增的北岸用橙色显示、独立输出 `north-coast-inferred.png`；它是推断，不是已确认地图内容。

`Derived/layout-data.json` 同时保存输出画布像素坐标和 `uv`。确定世界尺寸 `W×H` 米后，可以按 `worldX=(u-0.5)×W`、`worldZ=(0.5-v)×H` 转换到 Unity。当前 `world_scale_m` 为 `null`，不能把概念图像素直接当米。

## 交付文件

- `Derived/layout-review.png`：独立绘制的编号分区图，用来核对海岸、路线、地标与节点，不使用原图像素充当高度。
- `Derived/layout-data.json`：闭合海岸多边形、路线、山脊引导线、建设用地、节点坐标和图片摘要。
- `Derived/masks/*.png`：同尺寸的 8 位黑白二值蒙版，白色为该区域。分别包含 `land`、`beach`、`ridge`、`forest`、`inland-water`、`buildable`、`road`、`road-terrain`、`road-structure`、`port-structure`、`north-coast-inferred`。

`road-terrain` 是可由地形压平的路段；`road-structure` 是路线跨过非天然陆地的部分，当前位于港口栈桥占位上，后续要由网格结构承载。`port-structure` 只是从图中分离的港口平台轮廓，边缘需在 Unity 场景中重新修整。`ridge` 表示需要隆起的位置，**不包含真实海拔或可行走坡度**。

## 节点含义

原图检测到 **10 个白点、3 个红点**，都在 `layout-spec.json` 中保留了原图坐标和新图对应点。`M01` 是西南红点，暂作主路线起点候选；`B01`、`B02` 是另两个红点，暂作独立候选点。三个红点的玩法含义都标为 `unknown_gameplay`。白点从港口附近到东侧建筑中心依次对应 `M02`–`M10`、`L01`；位置转译为 `[INFERRED]`，没有写入游戏事件。

主路线从 `M01` 沿岛内道路到 `M10`；`M02`→`M03` 是港口入口分支。`L01` 是城市中心地标，不代表已经决定可通行或可触发。原图红色虚线未自动变成道路。

## 更新与校验

修改节点、路线、北岸补全或区域时，编辑 `layout-spec.json`，随后在具有 NumPy、Pillow、OpenCV 的 Python 环境中运行：

```powershell
rtk proxy C:\Users\jacky\miniconda3\envs\face_servo\python.exe Tools\TerrainLayout\build_layout.py
rtk proxy C:\Users\jacky\miniconda3\envs\face_servo\python.exe Tools\TerrainLayout\validate_layout.py
```

校验检查蒙版尺寸/二值、单一闭合主岛、全部 13 个原图标记、主路始终位于陆地、港口分支离陆地时有结构承载。最后仍需人工查看编号图。现阶段只完成布局数据，首段 60–100 米实际地形、世界尺度、镜头与坡面验收尚未开始。
