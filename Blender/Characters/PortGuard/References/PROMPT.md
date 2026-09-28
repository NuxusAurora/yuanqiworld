# 四视图提示词

工具：内置 `image_gen`，新图生成，`transparent_background=true`。没有使用 CLI 图像 API。原图输出 1774 × 887，四视图顺序为正、背、左、右。

```text
Use case: stylized-concept. Create a precise 3D model reference turnaround sheet for the FIRST ENEMY of YuanQi: a male port guard. Exactly FOUR evenly spaced full-body orthographic views in a single horizontal row, ordered FRONT, BACK, LEFT PROFILE, RIGHT PROFILE. No text or labels. All views depict the EXACT SAME adult man, identical scale, stance, clothing and equipment, neutral A-pose with arms separated from torso, feet apart, full soles and cap visible, ample margin. Stylized low-poly game art, normal adult proportions, strong readable silhouette, restrained geometry, 8000-15000 triangle design language. Eastern industrial fantasy. Tired adult East Asian male with angular simplified face, rainproof navy military peaked cap, dark blue-gray short military coat with simple buttons and two pockets, old brown leather shoulder and belt protection, charcoal trousers, heavy dark boots, dark gloves. Small closed foldable Duang shield bracer on LEFT forearm with one tiny muted cyan inset. A simple standard single-shot short pistol in RIGHT hand pointed downwards away from leg; keep pistol clear and compact. Functional plain low-ranking uniform, minimal salt-weathering and rust, restrained antique brass fasteners. Clean planar clothing volumes, limited material palette, neutral even studio lighting. Transparent background, no floor, no shadows, no scenery, no dramatic effects, no oversized head, no bulky sci-fi armor. Four anatomically consistent views, never mirror the left/right equipment.
```

实际观察：四面衣装、帽子、背带与左右装备一致；侧视图的手臂投影比正面内收。源图服装细节比预期低模风格更密集。模型输出以实际四面检查为准。
