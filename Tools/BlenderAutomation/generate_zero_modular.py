"""Serial, resumable Hunyuan MV generation for Zero's approved isolated parts."""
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
ASSET = ROOT/'Blender/Characters/ZeroModular_v07'


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--url', default='http://127.0.0.1:8081')
    parser.add_argument('--parts', nargs='+', default=['head','torso','pants','forearm','boot'])
    parser.add_argument('--blender', default='C:/Program Files/Blender Foundation/Blender 5.2/blender.exe')
    args = parser.parse_args()
    deadline = time.monotonic() + 900
    while True:
        try:
            with urllib.request.urlopen(args.url+'/config', timeout=5) as response:
                config = json.load(response)
            break
        except Exception:
            if time.monotonic() >= deadline:
                raise
            time.sleep(5)
    labels = [c.get('props',{}).get('label') for c in config['components']]
    assert all(v in labels for v in ('Front','Back','Left','Right')), 'Not an MV service'
    assert any(d.get('api_name') == 'generation_all' for d in config['dependencies'])
    client = Client(args.url, download_files=str(ROOT/'Generated/Tasks/zero-modular-20261005/client'))
    for name in args.parts:
        part = ASSET/'Parts'/name
        output = part/'HunyuanSource'
        if (output/'generation.json').exists():
            print('PRESERVED', name, flush=True)
            continue
        views = {v:part/(v+'.png') for v in ('front','back','left','right')}
        assert all(p.is_file() for p in views.values()), name
        seed = 100507 + ['head','torso','pants','forearm','boot'].index(name)*101
        params = dict(steps=5, guidance_scale=5., seed=seed, octree_resolution=256,
                      check_box_rembg=True, num_chunks=8000, randomize_seed=False)
        print('START', name, params, flush=True)
        started = time.time()
        result = client.predict(caption=None, image=None,
            **{'mv_image_'+v:handle_file(str(p)) for v,p in views.items()},
            **params, api_name='/generation_all')
        white, textured, _, stats, actual_seed = result
        output.mkdir(parents=True, exist_ok=True)
        for value, filename in ((white,'white_mesh.glb'),(textured,'textured_mesh.glb')):
            src = value['value'] if isinstance(value,dict) else value
            shutil.copy2(src, output/filename)
        record = dict(part=name, service=args.url, params=params, seed=actual_seed,
            stats=stats, seconds=time.time()-started,
            views={v:dict(file=p.name,sha256=hashlib.sha256(p.read_bytes()).hexdigest()) for v,p in views.items()},
            status='Generated source; assembly and visual inspection pending')
        (output/'generation.json').write_text(json.dumps(record,indent=2,ensure_ascii=False,default=str),encoding='utf-8')
        print('DONE', name, round(record['seconds'],1), flush=True)
        # A successful generation immediately produces bound, editable parts.
        # Blender and Hunyuan run serially so neither races the assembly files.
        subprocess.run([args.blender,'--background','--factory-startup','--python-exit-code','1',
                        '--python',str(ROOT/'Tools/BlenderAutomation/build_zero_modular.py')],check=True,cwd=ROOT)
    if all((ASSET/'Parts'/p/'HunyuanSource/generation.json').exists() for p in ('head','torso','pants','forearm','boot')):
        subprocess.run([args.blender,'--background','--factory-startup','--python-exit-code','1',
                        '--python',str(ROOT/'Tools/BlenderAutomation/build_zero_modular.py'),
                        '--','--final','--render'],check=True,cwd=ROOT)


if __name__ == '__main__':
    main()
