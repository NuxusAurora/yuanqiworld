"""Export the canonical YuanQi polygons as deterministic Windows application icons.

Requires Pillow. The white field keeps the black mark legible on any desktop;
only the rounded corners are transparent. No screenshot background is sampled.
"""
import json
from pathlib import Path

from PIL import Image, ImageDraw


ROOT = Path(__file__).resolve().parents[2]
BRAND = ROOT / "Design/Brand"
UNITY = ROOT / "Unity/Assets/Art/Branding"
SIZES = (16, 24, 32, 48, 64, 128, 256, 512, 1024)


def render(polygons, size):
    # Render every native size independently, preserving the same proportions
    # while antialiasing the two groups of short breaks at small resolutions.
    scale = 8
    canvas = size * scale
    image = Image.new("RGBA", (canvas, canvas), (255, 255, 255, 0))
    draw = ImageDraw.Draw(image)
    draw.rounded_rectangle((0, 0, canvas - 1, canvas - 1),
                           radius=canvas * .12, fill=(255, 255, 255, 255))
    points = [point for polygon in polygons for point in polygon]
    left, right = min(p[0] for p in points), max(p[0] for p in points)
    top, bottom = min(p[1] for p in points), max(p[1] for p in points)
    ratio = canvas * .84 / (bottom - top)
    cx, cy = (left + right) / 2, (top + bottom) / 2
    for polygon in polygons:
        transformed = [((x - cx) * ratio + canvas / 2,
                        (y - cy) * ratio + canvas / 2) for x, y in polygon]
        draw.polygon(transformed, fill=(17, 17, 17, 255))
    return image.resize((size, size), Image.Resampling.LANCZOS)


def main():
    data = json.loads((BRAND / "yuanqi-logo.json").read_text(encoding="utf-8"))
    UNITY.mkdir(parents=True, exist_ok=True)
    images = {size: render(data["polygons"], size) for size in SIZES}
    for size, image in images.items():
        image.save(UNITY / f"YuanQiIcon-{size}.png")
    ico_sizes = [size for size in SIZES if size <= 256]
    images[256].save(BRAND / "YuanQi.ico", format="ICO",
                     sizes=[(size, size) for size in ico_sizes],
                     append_images=[images[size] for size in ico_sizes if size != 256])
    print(f"YUANQI_ICON_EXPORT_PASS: PNG sizes={SIZES}; ICO sizes={ico_sizes}")


if __name__ == "__main__":
    main()
