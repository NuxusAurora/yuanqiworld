"""Archive and inspect a saved static Blender asset from four fixed angles.

Run this before changing the source asset, then run it again after the edit.
Each invocation creates a separate, recoverable .blend snapshot and review set.
"""

import argparse
import hashlib
import json
import re
import shutil
import sys
from datetime import datetime, timezone
from pathlib import Path

import bpy
from mathutils import Vector


ROOT = Path(__file__).resolve().parents[2]
ANGLES = (
    ("front-right", (1.0, -1.0, 0.7)),
    ("right-side", (1.0, 0.0, 0.15)),
    ("back-left", (-1.0, 1.0, 0.7)),
    ("top", (0.0, 0.0, 1.0)),
)


def project_path(value):
    path = Path(value).expanduser()
    return (path if path.is_absolute() else ROOT / path).resolve()


def sha256(path):
    digest = hashlib.sha256()
    with path.open("rb") as stream:
        for chunk in iter(lambda: stream.read(1024 * 1024), b""):
            digest.update(chunk)
    return digest.hexdigest()


def scene_corners():
    corners = []
    for obj in bpy.context.scene.objects:
        if obj.type not in {"MESH", "CURVE", "SURFACE", "FONT"} or obj.hide_render:
            continue
        corners.extend(obj.matrix_world @ Vector(corner) for corner in obj.bound_box)
    if not corners:
        raise ValueError("The saved scene has no renderable static geometry")
    return corners


def render_views(output):
    scene = bpy.context.scene
    corners = scene_corners()
    low = [min(point[axis] for point in corners) for axis in range(3)]
    high = [max(point[axis] for point in corners) for axis in range(3)]
    center = Vector((low[0] + high[0], low[1] + high[1], low[2] + high[2])) / 2
    span = [high[axis] - low[axis] for axis in range(3)]

    camera_data = bpy.data.cameras.new("Asset review camera")
    camera = bpy.data.objects.new("Asset review camera", camera_data)
    scene.collection.objects.link(camera)
    scene.camera = camera
    camera_data.type = "ORTHO"

    scene.render.engine = "BLENDER_WORKBENCH"
    scene.display.shading.light = "STUDIO"
    scene.display.shading.color_type = "MATERIAL"
    scene.display.shading.show_cavity = True
    scene.render.resolution_x = 768
    scene.render.resolution_y = 768
    scene.render.resolution_percentage = 100
    scene.render.image_settings.file_format = "PNG"
    scene.render.film_transparent = False

    images = []
    distance = max(span) * 3 + 1
    for name, direction in ANGLES:
        camera.location = center + Vector(direction).normalized() * distance
        camera.rotation_euler = (center - camera.location).to_track_quat("-Z", "Y").to_euler()
        inverse = camera.rotation_euler.to_quaternion().inverted()
        projected = [inverse @ (point - center) for point in corners]
        width = max(point.x for point in projected) - min(point.x for point in projected)
        height = max(point.y for point in projected) - min(point.y for point in projected)
        camera_data.ortho_scale = max(width, height, 0.1) * 1.25
        image_path = output / f"{name}.png"
        scene.render.filepath = str(image_path)
        bpy.ops.render.render(write_still=True)
        images.append(image_path.name)

    return {"bounds_min_m": low, "bounds_max_m": high, "size_m": span, "images": images}


def main():
    arguments = sys.argv[sys.argv.index("--") + 1 :] if "--" in sys.argv else []
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--source", required=True, help="Saved .blend file to inspect")
    parser.add_argument("--label", help="Short label for the review directory")
    parser.add_argument("--output", help="New output directory; default is Generated/Validation")
    args = parser.parse_args(arguments)

    source = project_path(args.source)
    if not source.is_file() or source.suffix.lower() != ".blend":
        parser.error(f"Source must be an existing .blend file: {source}")
    label = re.sub(r"[^a-z0-9-]+", "-", (args.label or source.stem).lower()).strip("-")
    if not label:
        parser.error("Label must contain a letter or digit")
    stamp = datetime.now(timezone.utc).strftime("%Y%m%dT%H%M%S%fZ")
    output = project_path(args.output) if args.output else ROOT / "Generated/Validation/blender-static-review" / f"{stamp}-{label}"
    if output.exists():
        parser.error(f"Output directory already exists: {output}")
    output.mkdir(parents=True)

    snapshot = output / source.name
    shutil.copy2(source, snapshot)
    source_hash = sha256(source)
    if sha256(snapshot) != source_hash:
        raise RuntimeError("Snapshot differs from source; review aborted")

    # Open the snapshot so every image describes the recoverable file, not a later edit.
    bpy.ops.wm.open_mainfile(filepath=str(snapshot))
    review = render_views(output)
    report = {
        "source": str(source),
        "snapshot": str(snapshot),
        "sha256": source_hash,
        **review,
    }
    (output / "review.json").write_text(json.dumps(report, indent=2) + "\n", encoding="utf-8")
    print(f"STATIC_ASSET_REVIEW_PASS: {output}")


if __name__ == "__main__":
    main()
