"""Render the three mode plaques used by the Unity main-room scene."""

from pathlib import Path

from PIL import Image, ImageDraw, ImageFilter, ImageFont


ROOT = Path(__file__).resolve().parents[2]
OUT = ROOT / "Unity/Assets/Art/MainRoom"
CHINESE_FONT = Path("C:/Windows/Fonts/msyhbd.ttc")
LATIN_FONT = Path("C:/Windows/Fonts/arialbd.ttf")


def plaque(filename: str, title: str, subtitle: str, number: str, accent: tuple[int, int, int]) -> None:
    width, height = 1024, 256
    image = Image.new("RGB", (width, height), (12, 21, 29))
    draw = ImageDraw.Draw(image)
    for y in range(height):
        level = int(6 * (1 - abs(y - height / 2) / (height / 2)))
        draw.line((0, y, width, y), fill=(12 + level, 21 + level, 29 + level))

    glow = Image.new("RGB", (width, height), (0, 0, 0))
    glow_draw = ImageDraw.Draw(glow)
    glow_draw.rounded_rectangle((14, 14, width - 15, height - 15), radius=20, outline=accent, width=10)
    glow = glow.filter(ImageFilter.GaussianBlur(15))
    image = Image.blend(image, glow, 0.23)
    draw = ImageDraw.Draw(image)
    draw.rounded_rectangle((14, 14, width - 15, height - 15), radius=20, outline=accent, width=5)
    draw.line((180, 198, 875, 198), fill=accent, width=2)
    draw.ellipse((44, 74, 134, 164), outline=accent, width=5)
    draw.text((89, 119), number, font=ImageFont.truetype(LATIN_FONT, 36),
              anchor="mm", fill=(232, 238, 235))
    draw.text((189, 45), title, font=ImageFont.truetype(CHINESE_FONT, 80),
              fill=(244, 242, 226), stroke_width=1, stroke_fill=accent)
    draw.text((191, 163), subtitle, font=ImageFont.truetype(LATIN_FONT, 27),
              fill=(159, 180, 185))
    image.save(OUT / filename, optimize=True)


def main() -> None:
    OUT.mkdir(parents=True, exist_ok=True)
    plaque("door-ai.png", "人机模式", "SOLO  /  AI", "01", (68, 196, 204))
    plaque("door-online.png", "联网模式", "ONLINE", "02", (105, 141, 225))
    plaque("door-adventure.png", "冒险模式", "ADVENTURE", "03", (229, 166, 87))


if __name__ == "__main__":
    main()
