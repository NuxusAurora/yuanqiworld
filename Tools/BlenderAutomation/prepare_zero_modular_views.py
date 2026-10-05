"""Split approved modular turnaround sheets without redrawing their contents.

Usage: python prepare_zero_modular_views.py head torso ...
Only handles white-background horizontal sheets containing four isolated objects.
The original sheet is always retained. All views use one common pixel scale.
"""
import hashlib
import json
import sys
from pathlib import Path

import numpy as np
from PIL import Image

ROOT = Path(__file__).resolve().parents[2]
PARTS = ROOT / 'Blender/Characters/ZeroModular_v07/Parts'
VIEWS = ('front', 'back', 'left', 'right')


def split(name):
    folder = PARTS / name
    source = folder / 'turnaround.png'
    image = Image.open(source).convert('RGB')
    pixels = np.asarray(image)
    foreground = pixels.min(axis=2) < 225
    active = foreground.sum(axis=0) > max(5, image.height * .008)
    xs = np.flatnonzero(active)
    groups = np.split(xs, np.where(np.diff(xs) > 12)[0] + 1)
    groups = [g for g in groups if len(g) >= 15]
    if len(groups) != 4:
        raise ValueError(f'{name}: expected four separated views, found {len(groups)}')
    boxes = []
    for group in groups:
        x0, x1 = max(0, int(group[0])-5), min(image.width, int(group[-1])+6)
        ys = np.flatnonzero(foreground[:, x0:x1].any(axis=1))
        boxes.append((x0, max(0, int(ys[0])-5), x1, min(image.height, int(ys[-1])+6)))
    top = min(b[1] for b in boxes)
    bottom = max(b[3] for b in boxes)
    side = int(max(bottom-top, max(b[2]-b[0] for b in boxes)) * 1.16)
    entries = {}
    for view, box in zip(VIEWS, boxes):
        cropbox = (box[0], top, box[2], bottom)
        crop = image.crop(cropbox)
        canvas = Image.new('RGB', (side, side), 'white')
        canvas.paste(crop, ((side-crop.width)//2, (side-crop.height)//2))
        canvas = canvas.resize((768, 768), Image.Resampling.LANCZOS)
        path = folder / f'{view}.png'
        canvas.save(path)
        entries[view] = dict(file=path.name, source_box=cropbox,
                             sha256=hashlib.sha256(path.read_bytes()).hexdigest())
    record = dict(source=source.name, source_sha256=hashlib.sha256(source.read_bytes()).hexdigest(),
                  source_size=image.size, common_crop_canvas=side, output_size=[768,768],
                  method='column separation; crop and uniform-scale white padding; no painted changes',
                  views=entries)
    (folder/'views.json').write_text(json.dumps(record, indent=2), encoding='utf-8')
    print(name, boxes, flush=True)


if __name__ == '__main__':
    for name in sys.argv[1:]:
        split(name)
