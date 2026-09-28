"""Build deterministic, editable YuanChu Terrain inputs from the layout masks.

Run with the project's image-processing Python environment. The binary grids are
source inputs for the Unity editor builder, not a baked mesh or final island map.
"""
from __future__ import annotations

import json
from pathlib import Path

import cv2
import numpy as np


ROOT = Path(__file__).resolve().parents[2]
LAYOUT = ROOT / "Design/TerrainLayout"
OUT = ROOT / "Unity/Assets/Art/Terrain/YuanChuSlice"
ORIGIN_X, ORIGIN_Z = -24.0, -40.0
SIZE_X, SIZE_Z, SIZE_Y = 128.0, 96.0, 24.0
BASE_Y = -4.0
HEIGHT_RES = 257
ALPHA_RES = 256
PX_PER_M = 1.0 / 0.35
PAD = 100


def world(point: list[int] | tuple[float, float]) -> np.ndarray:
    return np.array([(point[0] - 283) * 0.35, (617 - point[1]) * 0.35], dtype=np.float32)


def mask(name: str) -> np.ndarray:
    data = cv2.imread(str(LAYOUT / "Derived/masks" / f"{name}.png"), cv2.IMREAD_GRAYSCALE)
    if data is None or data.shape != (1041, 1672):
        raise ValueError(f"Missing or unexpected layout mask: {name}")
    return data


def sample(image: np.ndarray, x: np.ndarray, z: np.ndarray, interpolation=cv2.INTER_LINEAR) -> np.ndarray:
    px = (283 + x * PX_PER_M).astype(np.float32)
    py = (617 - z * PX_PER_M + PAD).astype(np.float32)
    return cv2.remap(image.astype(np.float32), px, py, interpolation,
                     borderMode=cv2.BORDER_CONSTANT, borderValue=0)


def smoothstep(a: float, b: float, value: np.ndarray) -> np.ndarray:
    t = np.clip((value - a) / (b - a), 0, 1)
    return t * t * (3 - 2 * t)


def route_distance(x: np.ndarray, z: np.ndarray, points: list[list[int]], start_y: float,
                   end_y: float) -> tuple[np.ndarray, np.ndarray]:
    route = np.stack([world(point) for point in points])
    segment_lengths = np.linalg.norm(np.diff(route, axis=0), axis=1)
    total = float(segment_lengths.sum())
    cumulative = np.r_[0.0, np.cumsum(segment_lengths)]
    distance = np.full(x.shape, np.inf, np.float32)
    target_height = np.zeros(x.shape, np.float32)
    for index, (a, b) in enumerate(zip(route, route[1:])):
        vector = b - a
        t = np.clip(((x - a[0]) * vector[0] + (z - a[1]) * vector[1]) /
                    float(vector @ vector), 0, 1)
        d = np.hypot(x - (a[0] + t * vector[0]), z - (a[1] + t * vector[1]))
        closer = d < distance
        distance = np.where(closer, d, distance)
        progress = (cumulative[index] + t * segment_lengths[index]) / total
        target_height = np.where(closer, start_y + (end_y - start_y) * progress, target_height)
    return distance, target_height


def bridge_segments(points: list[list[int]], structure: np.ndarray) -> list[dict]:
    route = [world(point) for point in points]
    spans = []
    for a, b in zip(route, route[1:]):
        length = float(np.linalg.norm(b - a))
        count = max(2, int(np.ceil(length / .2)))
        ts = np.linspace(0, 1, count)
        positions = np.array([a + (b - a) * t for t in ts])
        hits = sample(structure, positions[:, 0], positions[:, 1], cv2.INTER_NEAREST) > 127
        indices = np.flatnonzero(hits)
        if len(indices):
            start = max(0.0, float(ts[indices[0]]) - .8 / length)
            end = min(1.0, float(ts[indices[-1]]) + .8 / length)
            p0, p1 = a + (b - a) * start, a + (b - a) * end
            spans.append({"x0": float(p0[0]), "z0": float(p0[1]),
                          "x1": float(p1[0]), "z1": float(p1[1])})
    if not spans:
        raise ValueError("Port access has no off-land section in road-structure mask")
    return spans


def build() -> None:
    spec = json.loads((LAYOUT / "layout-spec.json").read_text(encoding="utf-8"))
    roads = {item["id"]: item["points"] for item in spec["roads"]}
    nodes = {item["id"]: item["at"] for item in spec["nodes"]}
    land = mask("land")
    beach = mask("beach")
    ridge = mask("ridge")
    forest = mask("forest")
    road_structure = mask("road-structure")

    def grid(resolution: int) -> tuple[np.ndarray, np.ndarray]:
        xs = np.linspace(ORIGIN_X, ORIGIN_X + SIZE_X, resolution, dtype=np.float32)
        zs = np.linspace(ORIGIN_Z, ORIGIN_Z + SIZE_Z, resolution, dtype=np.float32)
        return np.meshgrid(xs, zs)

    x, z = grid(HEIGHT_RES)
    inside = cv2.distanceTransform((land > 0).astype(np.uint8), cv2.DIST_L2, 5)
    outside = cv2.distanceTransform((land == 0).astype(np.uint8), cv2.DIST_L2, 5)
    signed_m = sample(inside - outside, x, z) * .35
    height = -2.0 + 4.8 * smoothstep(-2.5, 2.5, signed_m)
    rng = np.random.default_rng(260922)
    noise = cv2.GaussianBlur(rng.standard_normal(x.shape).astype(np.float32), (0, 0), 7)
    noise /= max(float(np.max(np.abs(noise))), 1e-6)
    height += .35 * noise * smoothstep(.5, 3.0, signed_m)
    ridge_soft = cv2.GaussianBlur((ridge > 0).astype(np.float32), (0, 0), 25)
    height += 4.2 * sample(ridge_soft, x, z) * smoothstep(.5, 4.0, signed_m)

    main = roads["main_route"][:5]
    port = roads["port_access"]
    main_distance, main_y = route_distance(x, z, main, 3.0, 7.0)
    port_distance, port_y = route_distance(x, z, port, 3.0, 3.0)
    choose_main = main_distance <= port_distance
    route_distance_m = np.where(choose_main, main_distance, port_distance)
    route_y = np.where(choose_main, main_y, port_y)
    road_blend = 1.0 - smoothstep(2.1, 11.0, route_distance_m)
    height = height * (1 - road_blend) + route_y * road_blend
    height = np.clip(height, BASE_Y + .1, BASE_Y + SIZE_Y - .1)

    ax, az = grid(ALPHA_RES)
    signed_alpha = sample(inside - outside, ax, az) * .35
    beach_alpha = sample(beach, ax, az, cv2.INTER_NEAREST) / 255.0
    ridge_alpha = sample(ridge_soft, ax, az)
    forest_alpha = sample(forest, ax, az, cv2.INTER_NEAREST) / 255.0
    main_dist_a, _ = route_distance(ax, az, main, 3.0, 7.0)
    port_dist_a, _ = route_distance(ax, az, port, 3.0, 3.0)
    road_alpha = 1.0 - smoothstep(1.65, 3.2, np.minimum(main_dist_a, port_dist_a))
    sand = np.maximum(beach_alpha * .9, 1.0 - smoothstep(0, 4, signed_alpha))
    stone = np.clip(ridge_alpha * .75, 0, .75)
    grass = np.clip(1 - sand - stone, 0, 1)
    grass *= 1.0 + .1 * forest_alpha
    weights = np.stack([grass * (1 - road_alpha), sand * (1 - road_alpha),
                        stone * (1 - road_alpha), road_alpha], axis=-1)
    weights /= np.maximum(weights.sum(axis=-1, keepdims=True), 1e-6)

    OUT.mkdir(parents=True, exist_ok=True)
    normalized = np.rint((height - BASE_Y) / SIZE_Y * 65535).astype("<u2")
    (OUT / "height.r16.bytes").write_bytes(normalized.tobytes())
    (OUT / "weights.rgba.bytes").write_bytes(np.rint(weights * 255).astype(np.uint8).tobytes())
    route_json = {
        "schema": 1,
        "originX": ORIGIN_X, "originZ": ORIGIN_Z, "baseY": BASE_Y,
        "sizeX": SIZE_X, "sizeZ": SIZE_Z, "sizeY": SIZE_Y,
        "heightResolution": HEIGHT_RES, "alphaResolution": ALPHA_RES,
        "nodes": [{"id": node, "x": float(world(nodes[node])[0]),
                   "z": float(world(nodes[node])[1]), "y": {"M01": 3., "M02": 3., "M03": 7.}[node]}
                  for node in ("M01", "M02", "M03")],
        "mainRoute": [{"x": float(world(p)[0]), "z": float(world(p)[1])} for p in main],
        "portRoute": [{"x": float(world(p)[0]), "z": float(world(p)[1])} for p in port],
        "bridges": bridge_segments(port, road_structure),
        "source": "Design/TerrainLayout/layout-spec.json and Derived/masks",
        "assumption": "[INFERRED] 0.35 m/px, local heights; not whole-island scale",
    }
    (OUT / "slice-layout.json").write_text(json.dumps(route_json, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")
    print(f"TERRAIN_SLICE_INPUT_PASS: {HEIGHT_RES}x{HEIGHT_RES} heights, {ALPHA_RES}x{ALPHA_RES} splat, "
          f"{len(route_json['bridges'])} bridge span(s); height {height.min():.2f}..{height.max():.2f} m")


if __name__ == "__main__":
    build()
