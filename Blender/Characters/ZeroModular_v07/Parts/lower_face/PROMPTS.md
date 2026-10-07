# 下半脸重新生成（2026-10-07）

用户明确要求重新用混元生成，替换仍损坏的下半脸。参考原 `Parts/head/turnaround.png` 的角色身份与肤色，用内置 imagegen 生成独立下半脸 Front / Back / Left / Right，统一比例、姿势和照明；不含眼睛、头发或衣服。包含鼻梁下部、鼻子、脸颊、闭合嘴唇、下颌、下巴、耳部和短上颈，顶底为制作切面。

提示词重点：same young male character; isolated lower-face anatomical solid; four consistent orthographic views in front/back/left/right order; pure white background; neutral closed mouth; short natural lip-to-chin distance; modest rounded chin; continuous lower lip/chin surface; smooth jaw-to-neck transition; no stretched, hooked, melted or concave chin; minimal baked shadows.

`turnaround.png` 保留生成原图；`prepare_zero_modular_views.py lower_face` 只裁切并统一尺度，不绘制更改。四张 768×768 图片供混元 MV 输入，Front 同时用于贴图。完整实际裁切和哈希见 `views.json`，实际生成参数见 `HunyuanSource/generation.json`。混元完成后立即调用 Blender 绑定现有骨架，再在装配阶段精修接缝。
