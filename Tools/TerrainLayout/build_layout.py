"""Build editable layout masks and a schematic review map from the supplied concept.

The concept is only a layout reference. No output is a measured heightmap.
"""

from __future__ import annotations

import json
import hashlib
from pathlib import Path

import cv2
import numpy as np
from PIL import Image, ImageDraw, ImageFont


ROOT = Path(__file__).resolve().parents[2]
SOURCE_DIR = ROOT / "Design" / "TerrainLayout"
SPEC_PATH = SOURCE_DIR / "layout-spec.json"
SOURCE_PATH = SOURCE_DIR / "terrain-concept.png"
OUT = SOURCE_DIR / "Derived"
MASKS = OUT / "masks"


def shifted(points: list[list[int]], pad: int) -> np.ndarray:
    return np.asarray([(x, y + pad) for x, y in points], dtype=np.int32)


def largest_land_contour(image: np.ndarray) -> np.ndarray:
    """Separate the main island from blue sea using broad color, not pixel brightness."""
    blue, green, red = cv2.split(image.astype(np.float32))
    water = (blue > red * 1.25) & (blue > green * 1.06) & (blue - red > 20)
    candidate = (~water).astype(np.uint8)
    candidate = cv2.morphologyEx(
        candidate,
        cv2.MORPH_CLOSE,
        cv2.getStructuringElement(cv2.MORPH_ELLIPSE, (9, 9)),
    )
    count, labels, stats, _ = cv2.connectedComponentsWithStats(candidate, 8)
    if count < 2:
        raise RuntimeError("Could not isolate the main island")
    island_label = 1 + int(np.argmax(stats[1:, cv2.CC_STAT_AREA]))
    island = np.where(labels == island_label, 255, 0).astype(np.uint8)
    contours, _ = cv2.findContours(island, cv2.RETR_EXTERNAL, cv2.CHAIN_APPROX_SIMPLE)
    return max(contours, key=cv2.contourArea)


def polygon_mask(shape: tuple[int, int], polygons: list[list[list[int]]], pad: int) -> np.ndarray:
    result = np.zeros(shape, dtype=np.uint8)
    for polygon in polygons:
        cv2.fillPoly(result, [shifted(polygon, pad)], 255)
    return result


def ellipse_mask(shape: tuple[int, int], items: list[dict], pad: int) -> np.ndarray:
    result = np.zeros(shape, dtype=np.uint8)
    for item in items:
        if item["type"] == "ellipse":
            x, y = item["center"]
            cv2.ellipse(result, (x, y + pad), tuple(item["radius"]), 0, 0, 360, 255, -1)
        elif item["type"] == "polygon":
            cv2.fillPoly(result, [shifted(item["points"], pad)], 255)
        elif item["type"] == "line":
            cv2.polylines(result, [shifted(item["points"], pad)], False, 255, item["width_px"], cv2.LINE_AA)
        else:
            raise ValueError(f"Unsupported shape: {item['type']}")
    return result


def line_mask(shape: tuple[int, int], items: list[dict], pad: int, radius_key: str = "width_px") -> np.ndarray:
    result = np.zeros(shape, dtype=np.uint8)
    for item in items:
        width = item[radius_key] * (2 if radius_key == "radius_px" else 1)
        cv2.polylines(result, [shifted(item["points"], pad)], False, 255, width, cv2.LINE_AA)
    return result


def write_mask(name: str, mask: np.ndarray) -> None:
    # Binary, lossless masks are deliberately separate from the color review map.
    binary = np.where(mask > 127, 255, 0).astype(np.uint8)
    if not cv2.imwrite(str(MASKS / f"{name}.png"), binary):
        raise OSError(f"Could not write mask {name}")


def font(size: int, bold: bool = False) -> ImageFont.FreeTypeFont:
    name = "arialbd.ttf" if bold else "arial.ttf"
    path = Path("C:/Windows/Fonts") / name
    return ImageFont.truetype(str(path), size)


def make_review(masks: dict[str, np.ndarray], nodes: list[dict], pad: int) -> None:
    land = masks["land"] > 0
    beach = masks["beach"] > 0
    ridge = masks["ridge"] > 0
    forest = masks["forest"] > 0
    inland = masks["inland-water"] > 0
    road = masks["road"] > 0
    road_structure = masks["road-structure"] > 0
    buildable = masks["buildable"] > 0
    north = masks["north-coast-inferred"] > 0
    port_structure = masks["port-structure"] > 0

    h, w = land.shape
    pixels = np.empty((h, w, 3), dtype=np.uint8)
    pixels[:] = (23, 91, 132)
    pixels[land] = (127, 169, 101)
    pixels[beach] = (230, 207, 153)
    pixels[forest] = (66, 125, 73)
    pixels[ridge] = (117, 122, 115)
    pixels[buildable] = (174, 165, 145)
    pixels[road] = (232, 190, 123)
    pixels[road_structure] = (246, 217, 165)
    pixels[inland] = (45, 151, 184)
    pixels[north] = (197, 153, 102)
    pixels[port_structure] = (166, 156, 143)
    image = Image.fromarray(pixels)
    draw = ImageDraw.Draw(image)

    # The sea/land edge and the inferred cap have separate visual treatments.
    contours, _ = cv2.findContours(masks["land"], cv2.RETR_EXTERNAL, cv2.CHAIN_APPROX_SIMPLE)
    for contour in contours:
        points = [tuple(map(int, p[0])) for p in cv2.approxPolyDP(contour, 2.0, True)]
        if len(points) > 2:
            draw.line(points + [points[0]], fill=(245, 232, 189), width=3)

    small = font(19, True)
    label_font = font(23, True)
    for node in nodes:
        x, y = node["at"]
        y += pad
        color = (203, 70, 62) if node["source_color"] == "red" else (255, 255, 255)
        draw.ellipse((x - 12, y - 12, x + 12, y + 12), fill=color, outline=(35, 51, 54), width=2)
        offset = 20 if x < w - 160 else -70
        draw.text((x + offset, y - 14), node["id"], font=label_font, fill=(255, 255, 255), stroke_width=2, stroke_fill=(27, 49, 55))

    legend = (18, 18, 385, 177)
    draw.rounded_rectangle(legend, radius=12, fill=(13, 45, 58), outline=(227, 221, 192), width=2)
    draw.text((34, 30), "YUANCHU ISLAND / LAYOUT DRAFT", font=small, fill="white")
    draw.text((34, 65), "White: main nodes  /  Red: side story", font=font(16), fill="white")
    draw.text((34, 90), "Orange north coast: inferred completion", font=font(16), fill="white")
    draw.text((34, 115), "No measured height or world scale yet", font=font(16), fill="white")
    draw.text((34, 140), "North up  /  x east  /  z north", font=font(16), fill="white")
    image.save(OUT / "layout-review.png", optimize=True)


def main() -> None:
    spec = json.loads(SPEC_PATH.read_text(encoding="utf-8"))
    source = cv2.imread(str(SOURCE_PATH), cv2.IMREAD_COLOR)
    if source is None:
        raise FileNotFoundError(SOURCE_PATH)
    source_h, source_w = source.shape[:2]
    if [source_w, source_h] != spec["reference_size_px"]:
        raise ValueError("Reference image size changed; review coordinates before regenerating")

    pad = spec["north_padding_px"]
    shape = (source_h + pad, source_w)
    OUT.mkdir(parents=True, exist_ok=True)
    MASKS.mkdir(parents=True, exist_ok=True)

    contour = largest_land_contour(source)
    land = np.zeros(shape, dtype=np.uint8)
    shifted_contour = contour.copy()
    shifted_contour[:, :, 1] += pad
    cv2.drawContours(land, [shifted_contour], -1, 255, -1)
    cap = polygon_mask(shape, [spec["north_coast_inferred"]], pad)
    land = cv2.bitwise_or(land, cap)
    land = cv2.morphologyEx(land, cv2.MORPH_CLOSE, cv2.getStructuringElement(cv2.MORPH_ELLIPSE, (7, 7)))
    north_inferred = cv2.bitwise_and(cap, cv2.bitwise_not(cv2.drawContours(np.zeros(shape, dtype=np.uint8), [shifted_contour], -1, 255, -1)))

    # The pale harbour decks in the illustration are separate man-made meshes.
    # Remove their pixels from the natural coast mask, but retain an explicit
    # structure footprint so the visual landmark is not lost.
    blue, green, red = cv2.split(source.astype(np.int16))
    harbour = np.zeros((source_h, source_w), dtype=np.uint8)
    harbour[365:620, 55:470] = 255
    paved = (red > 130) & (green > 125) & (blue > 110) & (red - green < 34) & (green - blue < 34)
    port_source = np.where(paved & (harbour > 0), 255, 0).astype(np.uint8)
    port_source = cv2.morphologyEx(port_source, cv2.MORPH_OPEN, np.ones((3, 3), np.uint8))
    port_source = cv2.morphologyEx(port_source, cv2.MORPH_CLOSE, np.ones((5, 5), np.uint8))
    port_source = cv2.dilate(port_source, np.ones((3, 3), np.uint8))
    port_structure = np.zeros(shape, dtype=np.uint8)
    port_structure[pad:] = port_source
    land = cv2.bitwise_and(land, cv2.bitwise_not(port_structure))
    count, labels, stats, _ = cv2.connectedComponentsWithStats(land, 8)
    main_label = 1 + int(np.argmax(stats[1:count, cv2.CC_STAT_AREA]))
    land = np.where(labels == main_label, 255, 0).astype(np.uint8)

    beach = np.where(cv2.distanceTransform(land, cv2.DIST_L2, 3) < 16, 255, 0).astype(np.uint8)
    beach = cv2.bitwise_and(beach, land)
    ridge = cv2.bitwise_and(line_mask(shape, spec["ridge_lines"], pad, "radius_px"), land)
    road = line_mask(shape, spec["roads"], pad)
    road_terrain = cv2.bitwise_and(road, land)
    road_structure = cv2.bitwise_and(road, cv2.bitwise_not(land))
    inland = cv2.bitwise_and(ellipse_mask(shape, spec["inland_water"], pad), land)
    buildable = cv2.bitwise_and(ellipse_mask(shape, spec["buildable_areas"], pad), land)
    buildable = cv2.bitwise_and(buildable, cv2.bitwise_not(inland))
    ridge = cv2.bitwise_and(ridge, cv2.bitwise_not(buildable))
    forest = cv2.bitwise_and(polygon_mask(shape, spec["forest_areas"], pad), land)
    forest = cv2.bitwise_and(forest, cv2.bitwise_not(cv2.dilate(road, np.ones((23, 23), np.uint8))))
    forest = cv2.bitwise_and(forest, cv2.bitwise_not(buildable))
    forest = cv2.bitwise_and(forest, cv2.bitwise_not(inland))

    masks = {
        "land": land,
        "beach": beach,
        "ridge": ridge,
        "road": road,
        "road-terrain": road_terrain,
        "road-structure": road_structure,
        "inland-water": inland,
        "buildable": buildable,
        "forest": forest,
        "north-coast-inferred": north_inferred,
        "port-structure": port_structure,
    }
    for name, mask in masks.items():
        write_mask(name, mask)

    nodes = []
    for node in spec["nodes"]:
        x, source_y = node["at"]
        canvas_y = source_y + pad
        nodes.append({
            **node,
            "canvas_px": [x, canvas_y],
            "uv": [round(x / source_w, 6), round(canvas_y / shape[0], 6)],
        })

    outer, _ = cv2.findContours(land, cv2.RETR_EXTERNAL, cv2.CHAIN_APPROX_SIMPLE)
    coastline = max(outer, key=cv2.contourArea)
    coastline = cv2.approxPolyDP(coastline, 3.5, True).reshape(-1, 2).tolist()
    coastline.append(coastline[0])
    source_map_path = SOURCE_DIR / "source-concept.png"
    with source_map_path.open("rb") as stream:
        source_hash = hashlib.sha256(stream.read()).hexdigest()
    with SOURCE_PATH.open("rb") as stream:
        terrain_hash = hashlib.sha256(stream.read()).hexdigest()
    data = {
        "schema_version": 1,
        "status": "inferred_layout_not_heightmap",
        "source_image": "terrain-concept.png",
        "source_image_sha256": terrain_hash,
        "original_map": "source-concept.png",
        "original_map_sha256": source_hash,
        "original_map_size_px": [1536, 1024],
        "canvas_px": [source_w, shape[0]],
        "source_offset_px": [0, pad],
        "coordinates": "Origin top-left; u right, v down; world X east and Z north after a scale is chosen.",
        "world_scale_m": None,
        "coastline_closed": True,
        "north_coast_inferred": True,
        "coastline_px": coastline,
        "masks": {name: f"Derived/masks/{name}.png" for name in masks},
        "nodes": nodes,
        "roads": spec["roads"],
        "side_story_links": spec["side_story_links"],
        "ridge_lines": spec["ridge_lines"],
        "inland_water": spec["inland_water"],
        "buildable_areas": spec["buildable_areas"],
    }
    (OUT / "layout-data.json").write_text(json.dumps(data, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")
    make_review(masks, spec["nodes"], pad)
    print(f"Built {source_w}x{shape[0]} layout, {len(coastline)} coast points, {len(nodes)} nodes")


if __name__ == "__main__":
    main()
