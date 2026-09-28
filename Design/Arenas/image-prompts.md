# 对战场景图片基准

2026-09-28：用户要求先出图片，再按图片建模。使用内置 image_gen；不使用 API/CLI 替代生成。

## 海崖演武场

Use case: stylized-concept. Asset type: production environment concept image for a third-person 3D turn-based duel game named YuanQi. Make a single beautiful wide 16:9 illustration that looks like a carefully art-directed real-time 3D environment, grounded stylized semi-realism, NOT low-poly toy style. Subject: a coastal cliff training arena. A large approximately 26 meter diameter flat circular pale weathered limestone fighting terrace on a solid rugged coastal headland, with restrained concentric stone paving and a modest compass medallion in the center. Central 22 meter diameter must be completely unobstructed, no pillars, trees, statues, obstacles, people or furniture. Terrain naturally connects to mainland woodland behind the camera/left edge; this is not a floating island. Low limestone piers with slender aged bronze railings along the exposed ocean-facing edge; four muted sea-green cloth pennants on slender poles outside the fighting circle. A few wooden practice stands and a weapon rack on an outer landward side terrace, sparse windswept grass and pine trees behind them. Turquoise sea far below, white surf around layered craggy pale gray rocks, atmospheric distant sea stacks, open hazy blue horizon. Materials: realistic chipped limestone edges, subtle stone grain, weathered timber, aged bronze, matte woven cloth. Warm late-afternoon daylight with soft legible shadows, restrained natural sage/cream/turquoise palette. Camera: elevated 3/4 view from the landward entrance at roughly 8 meters height, 28mm lens, show the full circular battle floor and enough cliff below and ocean beyond to understand the scene, clear spatial layout for subsequent 3D modeling. No characters, text, UI, watermark, fantasy glow, oversized statues, dense clutter or central obstacle. Prioritize buildable modular architecture and readable combat space.

## 环形竞技庭院

Use case: stylized-concept. Asset type: production environment concept image for a third-person 3D turn-based duel game named YuanQi. Make a single beautiful wide 16:9 illustration that looks like a carefully art-directed real-time 3D environment, grounded stylized semi-realism, NOT low-poly toy style. Subject: an elegant circular competitive courtyard arena designed for 2 to 6 combatants, with NO combatants shown. Match a coastal limestone training arena's material family: pale warm limestone, subtle weathered stone grain, aged bronze trims, muted sea-green cloth. Main fighting floor approximately 26 meters diameter, level concentric limestone paving, restrained compass medallion, slender bronze ring inlays. Central 22 meters completely unobstructed. Outside the battle floor are three low tiers of semicircular stone spectator benches arranged in FOUR symmetrical 60-degree sectors separated by four broad radial entrance aisles. Each aisle ends at a simple elegant open Romanesque stone arch gate, built from large clearly articulated voussoir blocks, square piers, minimal bronze accent, no roof or portcullis. Gates roughly 6 meters tall. Low perimeter garden wall and Mediterranean trees behind benches, muted teal banners beside the gates, a few compact perimeter planters. Architecture remains low and airy with sky visible, intimate sparring court rather than a giant colosseum or palace. Warm soft afternoon sun; balanced visibility on all sides, calm cream/sage/bronze palette. Camera: elevated 3/4 wide view from above one entrance, around 9 meters high, 28mm lens, show complete fighting floor, three other entrances and surrounding seats, strong readable symmetry, buildable modular layout. No characters, text, UI, watermark, central statue, fountain, central pillars, giant roof, spikes, neon or magical effects.

## 制作约定

- 图像为美术与布局基准，不代表已实现或用户已做视觉验收。
- 中央平整战斗区直径约 22 米，完整石台约 26 米；现有角色站位半径 6 米不变。
- 海崖：保留天然岩岸、海景、陆侧树木、低矮石柱栏杆及外围训练道具。
- 庭院：四向开放拱门、三层低看台、浅石材与青铜/灰绿布料；中央不放遮挡物。
- 本阶段不实现联网；单人规则不改。场景资源与预览输入独立，主房间仅增加预览入口。
- 新的独立资产保留四视图、原始模型、生成参数和 Blender 源文件。既有树木/岩石可按图复用。

## 石材贴图

使用内置 image_gen，输出 `Unity/Assets/Art/Environment/Arenas/Textures/Limestone.png`：

Use case: stylized-concept. Production 3D game PBR base-color texture, seamless tileable square texture of warm pale ivory weathered limestone. Same material as a Mediterranean circular duel courtyard's dressed limestone paving and classical arch. Entire image must be the flat stone material surface, orthographic face-on, no lighting gradients, no shadows, no highlights, no perspective, no seams between blocks, no geometry or objects. Subtle fine warm gray mineral grain, restrained irregular thin buff veins and occasional tiny pores, calm low contrast, light beige with natural pale taupe mineral variation. NOT highly marbled, NOT cartoon, NOT shiny, NOT coarse gravel. Must tile naturally on large dressed limestone blocks. No text, borders or watermark.

拱门四视图的完整提示词另存于 `Blender/Environment/Arenas/Arch/References/prompts.json`。
