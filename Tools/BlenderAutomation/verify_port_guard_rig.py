"""Check that reused walk clips produce a visible, full-height skinned guard."""
from pathlib import Path
from PIL import Image

ROOT = Path(__file__).resolve().parents[2]
OUTPUT = ROOT / "Generated/Validation/port-guard/unity"

for name in ("walk-a", "walk-b"):
    image = Image.open(OUTPUT / f"{name}.png").convert("RGB")
    background = image.getpixel((0, 0))
    points = []
    for y in range(image.height):
        for x in range(image.width):
            pixel = image.getpixel((x, y))
            if max(abs(pixel[i] - background[i]) for i in range(3)) > 16:
                points.append((x, y))
    if not points:
        raise AssertionError(f"{name} contains no visible animated guard")
    width = (max(p[0] for p in points) - min(p[0] for p in points) + 1) / image.width
    height = (max(p[1] for p in points) - min(p[1] for p in points) + 1) / image.height
    if width < .32 or height < .72:
        raise AssertionError(f"{name} skin collapsed: coverage={width:.3f} x {height:.3f}")
    print(f"{name}: coverage={width:.3f} x {height:.3f}")

print("PORT_GUARD_RIG_VISUAL_PASS")
