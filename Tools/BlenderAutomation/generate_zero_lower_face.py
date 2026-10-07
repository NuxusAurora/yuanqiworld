"""Generate the isolated lower face in Hunyuan MV, then immediately bind it."""
import argparse
import hashlib
import json
import shutil
import subprocess
import time
import urllib.request
from pathlib import Path

from gradio_client import Client, handle_file

ROOT = Path(__file__).resolve().parents[2]
PART = ROOT / 'Blender/Characters/ZeroModular_v07/Parts/lower_face'


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--url', default='http://127.0.0.1:8080')
    parser.add_argument('--cache', required=True)
    parser.add_argument('--blender', default='C:/Program Files/Blender Foundation/Blender 5.2/blender.exe')
    args = parser.parse_args()
    output = PART / 'HunyuanSource'
    assert not any((output / name).exists() for name in ('generation.json', 'white_mesh.glb', 'textured_mesh.glb')), \
        'Preserve generated input, including partial outputs; use a new version to regenerate'
    deadline = time.monotonic() + 900
    while True:
        try:
            config = json.load(urllib.request.urlopen(args.url + '/config', timeout=5))
            break
        except Exception:
            if time.monotonic() >= deadline:
                raise
            time.sleep(5)
    labels = [c.get('props', {}).get('label') for c in config['components']]
    assert all(v in labels for v in ('Front', 'Back', 'Left', 'Right')), 'MV service required'
    views = {v: PART / (v + '.png') for v in ('front', 'back', 'left', 'right')}
    params = dict(steps=8, guidance_scale=5., seed=100707, octree_resolution=384,
                  check_box_rembg=True, num_chunks=8000, randomize_seed=False)
    client = Client(args.url, download_files=str(Path(args.cache) / 'client'))
    print('LOWER_FACE_GENERATION_START', params, flush=True)
    started = time.time()
    white, textured, _, stats, seed = client.predict(caption=None, image=None,
        **{'mv_image_' + v: handle_file(str(p)) for v, p in views.items()},
        **params, api_name='/generation_all')
    output.mkdir(parents=True, exist_ok=True)
    for value, name in ((white, 'white_mesh.glb'), (textured, 'textured_mesh.glb')):
        src = value['value'] if isinstance(value, dict) else value
        shutil.copy2(src, output / name)
    record = dict(part='lower_face', service=args.url, params=params, seed=seed,
                  seconds=time.time() - started, stats=stats,
                  views={v: dict(file=p.name, sha256=hashlib.sha256(p.read_bytes()).hexdigest())
                         for v, p in views.items()},
                  status='Generated source saved permanently; immediate skeletal binding')
    (output / 'generation.json').write_text(json.dumps(record, indent=2, ensure_ascii=False, default=str), encoding='utf-8')
    print('LOWER_FACE_GENERATED', record['seconds'], flush=True)
    subprocess.run(['rtk', 'proxy', args.blender, '--background', '--factory-startup',
                    '--python-exit-code', '1', '--python',
                    str(ROOT / 'Tools/BlenderAutomation/zero_lower_face.py'), '--', '--bind-only'],
                   cwd=ROOT, check=True)


if __name__ == '__main__':
    main()
