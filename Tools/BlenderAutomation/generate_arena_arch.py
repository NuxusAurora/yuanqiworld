"""Generate the arena arch from its saved four-view references using local Hunyuan MV."""
import hashlib
import json
import shutil
import sys
import time
import urllib.request
from pathlib import Path
from gradio_client import Client, handle_file

sys.stdout.reconfigure(encoding='utf8')
ROOT = Path(__file__).resolve().parents[2]
ASSET = ROOT / 'Blender/Environment/Arenas/Arch'
OUTPUT = ASSET / 'HunyuanSource'
OUTPUT.mkdir(parents=True, exist_ok=True)
if (OUTPUT / 'generation.json').exists():
    raise SystemExit('Existing generation preserved; use a new version directory to regenerate.')
for attempt in range(90):
    try:
        with urllib.request.urlopen('http://127.0.0.1:8080/config', timeout=5) as response:
            config = json.load(response)
        break
    except Exception:
        if attempt == 89:
            raise
        time.sleep(5)
assert 'generation_all' in [d.get('api_name') for d in config['dependencies']]
assert all(v in [c.get('props', {}).get('label') for c in config['components']] for v in ['Front', 'Back', 'Left', 'Right'])
client = Client('http://127.0.0.1:8080')
views = {v: ASSET / 'References' / (v + '.png') for v in ['front', 'back', 'left', 'right']}
params = dict(steps=5, guidance_scale=5.0, seed=92801, octree_resolution=256,
              check_box_rembg=True, num_chunks=8000, randomize_seed=False)
print('GENERATING_ARENA_ARCH', params, flush=True)
start = time.time()
result = client.predict(caption=None, image=None,
    **{'mv_image_' + v: handle_file(str(p)) for v, p in views.items()},
    **params, api_name='/generation_all')
white, textured, _, stats, seed = result
for value, name in [(white, 'white_mesh.glb'), (textured, 'textured_mesh.glb')]:
    path = value['value'] if isinstance(value, dict) else value
    shutil.copy2(path, OUTPUT / name)
record = dict(asset='ArenaArch', model='tencent/Hunyuan3D-2mv/hunyuan3d-dit-v2-mv-turbo',
    parameters=params, seed=seed, stats=stats, seconds=time.time() - start,
    views={v: dict(file=str(p.relative_to(ASSET)), sha256=hashlib.sha256(p.read_bytes()).hexdigest()) for v, p in views.items()},
    status='Generated source; Blender review required')
(OUTPUT / 'generation.json').write_text(json.dumps(record, indent=2, ensure_ascii=False, default=str), encoding='utf8')
print('ARENA_ARCH_GENERATED', record['seconds'], flush=True)
