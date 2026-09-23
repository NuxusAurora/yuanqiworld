"""Check that the layout data is usable before a Unity terrain is built from it."""

from __future__ import annotations

import json
from pathlib import Path

import cv2
import numpy as np


ROOT = Path(__file__).resolve().parents[2]
BASE = ROOT / "Design" / "TerrainLayout"
DERIVED = BASE / "Derived"


def route_samples(points: list[list[int]], padding: int):
    for start, end in zip(points[:-1], points[1:]):
        length = max(abs(end[0] - start[0]), abs(end[1] - start[1]))
        for x, y in zip(
            np.linspace(start[0], end[0], length + 1),
            np.linspace(start[1], end[1], length + 1),
        ):
            yield round(x), round(y) + padding


def main() -> None:
    spec = json.loads((BASE / "layout-spec.json").read_text(encoding="utf-8"))
    data = json.loads((DERIVED / "layout-data.json").read_text(encoding="utf-8"))
    width, source_height = spec["reference_size_px"]
    padding = spec["north_padding_px"]
    assert data["canvas_px"] == [width, source_height + padding]
    assert data["world_scale_m"] is None, "Concept layout must not claim a measured scale"
    assert data["coastline_px"][0] == data["coastline_px"][-1], "Coastline is open"

    masks = {}
    for name, path in data["masks"].items():
        mask = cv2.imread(str(BASE / path), cv2.IMREAD_GRAYSCALE)
        assert mask is not None, f"Missing {name} mask"
        assert mask.shape == (source_height + padding, width), f"Wrong {name} size"
        assert set(np.unique(mask)).issubset({0, 255}), f"{name} is not binary"
        assert np.count_nonzero(mask) > 0, f"{name} is empty"
        masks[name] = mask

    land = masks["land"]
    component_count, _, _, _ = cv2.connectedComponentsWithStats(land, 8)
    assert component_count == 2, "Land mask has disconnected terrain islands"
    assert np.count_nonzero(land[0]) == 0, "Island reaches the northern frame"
    assert np.count_nonzero(land[-1]) == 0, "Island reaches the southern frame"
    assert np.count_nonzero(land[:, 0]) == 0 and np.count_nonzero(land[:, -1]) == 0
    assert np.count_nonzero(masks["north-coast-inferred"]) > 0
    assert np.count_nonzero(masks["port-structure"]) > 0
    assert np.count_nonzero(masks["buildable"] & masks["inland-water"]) == 0
    assert np.array_equal(
        masks["road"], cv2.bitwise_or(masks["road-terrain"], masks["road-structure"])
    )
    assert np.count_nonzero(masks["road-terrain"] & masks["road-structure"]) == 0

    node_ids = [node["id"] for node in data["nodes"]]
    assert len(node_ids) == len(set(node_ids)) == 13
    assert sum(node["source_color"] == "white" for node in data["nodes"]) == 10
    assert sum(node["source_color"] == "red" for node in data["nodes"]) == 3
    assert {node["id"] for node in data["nodes"] if node["source_color"] == "white"} == {
        f"M{index:02d}" for index in range(1, 11)
    }
    assert {node["id"] for node in data["nodes"] if node["source_color"] == "red"} == {
        f"B{index:02d}" for index in range(1, 4)
    }
    for node in data["nodes"]:
        x, y = node["canvas_px"]
        assert 0 <= x < width and 0 <= y < source_height + padding
        assert land[y, x], f"Node {node['id']} sits outside land"
        assert 0 <= node["source_px"][0] < 1536 and 0 <= node["source_px"][1] < 1024
        if node["source_color"] == "red":
            assert node["kind"] == "side_story" and node["status"] == "confirmed_type"
            assert node["content_status"] == "unknown", "Side story content was silently invented"

    assert data["side_story_links"] == spec["side_story_links"]
    assert {link["to"] for link in data["side_story_links"]} == {"B01", "B02", "B03"}
    assert all(link["from"] in node_ids and link["traversability"] == "unknown" for link in data["side_story_links"])
    assert spec["roads"][0]["id"] == "main_route"
    assert spec["roads"][0]["points"][0] == next(node["at"] for node in spec["nodes"] if node["id"] == "M01")
    assert spec["roads"][0]["points"][-1] == next(node["at"] for node in spec["nodes"] if node["id"] == "M10")

    for route in spec["roads"]:
        samples = list(route_samples(route["points"], padding))
        assert samples, f"Route {route['id']} has no length"
        assert all(0 <= x < width and 0 <= y < source_height + padding for x, y in samples)
        off_land = [(x, y) for x, y in samples if not land[y, x]]
        if route["id"] == "main_route" or route.get("surface") == "terrain":
            assert not off_land, f"Terrain route {route['id']} leaves land at {off_land[:5]}"
        else:
            assert route["surface"] == "terrain_with_port_mesh_bridge"
            assert all(masks["port-structure"][y, x] for x, y in off_land), (
                f"Port access leaves both land and port structure at {off_land[:5]}"
            )

    print(
        f"LAYOUT_PASS: {len(data['nodes'])} traced markers, "
        f"{len(data['coastline_px']) - 1} coast vertices, {len(masks)} binary masks"
    )


if __name__ == "__main__":
    main()
