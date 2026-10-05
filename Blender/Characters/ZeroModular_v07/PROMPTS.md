# 图像来源与提示词

工具：内置 `image_gen`，没有使用外部图像 API。所有图像先生成整体，随后以整体 `References/turnaround.png` 为共同输入编辑出部件；不是各部位独立设计。原始已确认来源：`Blender/References/ZeroTurnaround.png`。源图与最终小视图均保存于本目录。

## 整体提示

Create a refined production character model sheet based on the approved Zero reference. Same young adult male anime adventurer, black tousled short layered hair, brown eyes, lean athletic proportions, charcoal graphite costume, restrained weathered bronze edges, leather straps, cyan forearm bracers, fingerless gloves, knee armor and midcalf boots. Remove cape/cloak and back hood; retain compact folded neck wrap. Two short sheathed daggers at left and right waist, empty quickdraw pistol holster outside the right boot. Four full-body orthographic views: front, back, left profile, right profile. Same character and neutral A pose, scale, framing and proportions, light neutral background, no text. This sheet defines assembly proportions; do not explode it yet.

## 部件共用提示

Derive the specified detached part from this exact character. Exactly four orthographic views of the same part in one horizontal row: FRONT, BACK, LEFT SIDE, RIGHT SIDE. Keep identical camera scale, aligned top and bottom, complete silhouettes and safe margins. Pure white background, neutral soft shadowless studio lighting. No labels, no text, no borders, no scene, no extra character or parts. Preserve costume identity and palette; refined sculpted stylized 3D surfaces. These will be split into four images for Hunyuan multi-view generation.

## 部件专用提示

- **head**：Only head with hair, ears and short neck, flat cut at neck base. Preserve focused neutral young adult male face, brown eyes, warm pale skin, layered black tousled short hair and ear anatomy. No clothing, scarf, shoulders or bust. Clean sculptable tapered hair locks with solid roots. Left profile nose points image left; right profile nose points image right.
- **torso**：Only upper costume from neck base to waist, compact neck wrap, charcoal fitted jacket, diagonal leather chest strap with bronze buckle, small red front cloth accent, short layered shoulder covers and elbow-length sleeves in A pose. No head, skin, forearms, hands, waist belt, daggers, skirt flaps or legs; no cape or hood. Wearable volumes and clean cut ends, not paper cutouts.
- **pants**：Only lower clothing from waist to boot-top height: pants, waist belt and buckle, asymmetrical short hip flap, thigh pouches, straps and kneepads. Both legs with clear separation below crotch. No torso, arms, boots, feet, daggers or holster. Same belt level and dimensions across views; true profiles.
- **forearm**：One detached right forearm and hand assembly: skin below elbow, angular dark bracer, single outward cyan strip, leather straps, fingerless glove and five fingertips. Vertical elbow cut at top and extended fingers down, straight wrist. Front shows back of glove, rear shows palm, sides are edges; maintain one handedness. No upper arm, torso or weapons. This generation's fused fingers were later replaced in Blender; source images remain unchanged.
- **boot**：One right midcalf armored leather boot, dark shin plate, bronze edges, two brown straps, metal buckles, reinforced toe and thick sole. No trouser, leg or character, no holster. Same right boot rotated for front toe, rear heel, left profile, right profile; sole line level. Holster added separately in Blender.

裁切只提取原图中已有部件并统一白边和分辨率，不绘制新细节。实际四列未总是等宽，因此按前景间隔裁切，不能简单四等分；详见 `prepare_zero_modular_views.py` 与每件 `views.json`。
