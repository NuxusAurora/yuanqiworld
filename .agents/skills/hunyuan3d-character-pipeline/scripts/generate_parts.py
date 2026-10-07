#!/usr/bin/env python3
"""Plan, probe or serially generate Hunyuan3D-2.0 MV textured part sources.

No Blender binding or engine writes. Plan/probe require only the standard library.
Generation requires gradio_client and an explicit --generate action.
"""
import argparse
from datetime import datetime, timezone
import hashlib
import json
import math
from pathlib import Path
import re
import shutil
import struct
import sys
import time
from urllib.parse import urlsplit
from urllib.request import urlopen

VIEWS = ('front', 'back', 'left', 'right')
OUTPUTS = ('white_mesh.glb', 'textured_mesh.glb')
PARAMS = {'steps', 'guidance_scale', 'octree_resolution', 'check_box_rembg',
          'num_chunks', 'randomize_seed'}
PENDING = '.generation-pending.json'


def require(condition, message):
    if not condition:
        raise ValueError(message)


def sha256(path):
    digest = hashlib.sha256()
    with path.open('rb') as stream:
        for chunk in iter(lambda: stream.read(1024 * 1024), b''):
            digest.update(chunk)
    return digest.hexdigest()


def local_url(value):
    require(isinstance(value, str), 'service_url must be a string')
    parsed = urlsplit(value)
    require(parsed.scheme in ('http', 'https') and
            parsed.hostname in ('localhost', '127.0.0.1', '::1') and
            not (parsed.username or parsed.password or parsed.query or parsed.fragment),
            'This adapter requires a local HTTP(S) service URL without credentials/query')
    return value.rstrip('/')


def within(root, value):
    require(isinstance(value, str) and value, 'Asset paths must be nonempty strings')
    path = (root / value).resolve()
    require(path != root and path.is_relative_to(root),
            f'Asset path must stay below asset_root: {value}')
    return path


def validate_params(params):
    require(isinstance(params, dict) and set(params) == PARAMS,
            f'params must contain exactly {sorted(PARAMS)}; seed belongs to each part')
    for name in ('steps', 'octree_resolution', 'num_chunks'):
        require(type(params[name]) is int and params[name] > 0,
                f'{name} must be a positive integer')
    guidance = params['guidance_scale']
    require(type(guidance) in (int, float) and math.isfinite(guidance) and guidance >= 0,
            'guidance_scale must be finite and nonnegative')
    require(type(params['check_box_rembg']) is bool and params['randomize_seed'] is False,
            'check_box_rembg must be boolean; randomize_seed must be false')


def load_manifest(path, selected):
    data = json.loads(path.read_text(encoding='utf-8'))
    require(data.get('schema_version') == 1, 'Expected schema_version 1')
    require(isinstance(data.get('asset_id'), str) and data['asset_id'].strip(),
            'asset_id is required')
    root = (path.parent / data.get('asset_root', '.')).resolve()
    service = local_url(data['service_url'])
    validate_params(data['params'])
    expected_model = data.get('expected_shape_model')
    require(expected_model is None or isinstance(expected_model, str) and expected_model,
            'expected_shape_model must be a nonempty string when specified')
    parts = data.get('parts')
    require(isinstance(parts, list) and parts, 'At least one part is required')
    names, outputs, inputs, jobs = set(), [], [], []
    for item in parts:
        name = item.get('name')
        require(isinstance(name, str) and re.fullmatch(r'[a-z][a-z0-9_-]*', name)
                and name not in names, 'Part names must be unique lowercase identifiers')
        names.add(name)
        require(type(item.get('seed')) is int and item['seed'] >= 0,
                f'{name}: seed must be a nonnegative integer')
        require(isinstance(item.get('views'), dict) and set(item['views']) == set(VIEWS),
                f'{name}: provide exactly front/back/left/right')
        views = {view: within(root, item['views'][view]) for view in VIEWS}
        output = within(root, item['output'])
        outputs.append(output)
        inputs.extend(views.values())
        if selected and name not in selected:
            continue
        for view, image in views.items():
            require(image.is_file(), f'{name}: missing {view} input: {image}')
        require(len(set(views.values())) == 4, f'{name}: views must be four separate files')
        request = {
            'asset_id': data['asset_id'], 'part': name, 'service': service,
            'expected_shape_model': expected_model,
            'params': dict(data['params'], seed=item['seed']),
            'views': {view: {'file': str(image.relative_to(root)), 'sha256': sha256(image)}
                      for view, image in views.items()},
        }
        fingerprint = hashlib.sha256(json.dumps(request, sort_keys=True).encode()).hexdigest()
        jobs.append({'name': name, 'output': output, 'views': views,
                     'request': request, 'fingerprint': fingerprint})
    require(not selected or set(selected).issubset(names), 'Unknown --parts selection')
    for index, output in enumerate(outputs):
        require(not any(output == other or output.is_relative_to(other) or
                        other.is_relative_to(output) for other in outputs[index + 1:]),
                'Part outputs must be separate non-nested directories')
        require(not any(image.is_relative_to(output) for image in inputs),
                'Output directories must not contain source images')
        require(not path.is_relative_to(output), 'Outputs must not contain the manifest')
    return root, service, jobs


def inspect_glb(path, textured=False):
    with path.open('rb') as stream:
        header = stream.read(12)
        require(len(header) == 12, f'Truncated GLB: {path}')
        magic, version, total = struct.unpack('<4sII', header)
        require(magic == b'glTF' and version == 2 and total == path.stat().st_size,
                f'Invalid GLB header/length: {path}')
        chunk = stream.read(8)
        require(len(chunk) == 8, f'Missing JSON chunk: {path}')
        length, kind = struct.unpack('<II', chunk)
        require(kind == 0x4E4F534A and 0 < length <= min(total - 20, 32 * 1024 * 1024),
                f'Invalid GLB JSON chunk: {path}')
        data = json.loads(stream.read(length).decode('utf-8').rstrip('\x00 \t\r\n'))
    require(data.get('asset', {}).get('version') == '2.0' and data.get('meshes'),
            f'GLB has no meshes: {path}')
    if textured:
        materials, textures, images = (data.get(key, []) for key in ('materials', 'textures', 'images'))
        found = False
        for material in materials:
            index = material.get('pbrMetallicRoughness', {}).get('baseColorTexture', {}).get('index')
            if type(index) is not int or not 0 <= index < len(textures):
                continue
            source = textures[index].get('source')
            if type(source) is int and 0 <= source < len(images):
                image = images[source]
                found |= 'bufferView' in image or str(image.get('uri', '')).startswith('data:')
        require(found, f'Textured GLB has no embedded base-color texture: {path}')
    return {key: len(data.get(key, [])) for key in ('meshes', 'materials', 'images', 'skins', 'animations')}


def resumed(job):
    output = job['output']
    require(not (output / PENDING).exists(),
            f'{job["name"]}: unresolved generation at {output}; inspect service/cache before retry')
    receipt = output / 'generation.json'
    if receipt.is_file():
        record = json.loads(receipt.read_text(encoding='utf-8'))
        require(record.get('request_fingerprint') == job['fingerprint'],
                f'{job["name"]}: input/params/service changed; choose a new output version')
        for filename in OUTPUTS:
            path = output / filename
            require(path.is_file() and record.get('outputs', {}).get(filename, {}).get('sha256') == sha256(path),
                    f'{job["name"]}: missing/changed source {filename}; choose a new output version')
            inspect_glb(path, filename == 'textured_mesh.glb')
        return True
    require(not output.exists() or output.is_dir() and not any(output.iterdir()),
            f'{job["name"]}: output is nonempty without a complete receipt: {output}')
    return False


def probe_service(service):
    with urlopen(service + '/config', timeout=10) as response:
        config = json.load(response)
    components = config.get('components', [])
    mv = any(c.get('props', {}).get('label') == 'MultiView Prompt' and
             c.get('props', {}).get('visible', True) is not False for c in components)
    labels = {c.get('props', {}).get('label') for c in components}
    button = any(c.get('type') == 'button' and
                 c.get('props', {}).get('value') == 'Gen Textured Shape' and
                 c.get('props', {}).get('visible', True) is not False and
                 c.get('props', {}).get('interactive', True) is not False for c in components)
    endpoint = next((d for d in config.get('dependencies', [])
                     if str(d.get('api_name', '')).lstrip('/') == 'generation_all'), {})
    compatible = (mv and button and set(('Front', 'Back', 'Left', 'Right')).issubset(labels)
                  and len(endpoint.get('inputs', [])) == 13 and len(endpoint.get('outputs', [])) == 5)
    return {'service': service, 'gradio_version': config.get('version'),
            'visible_multiview': mv, 'visible_textured_button': button,
            'generation_all_inputs': len(endpoint.get('inputs', [])),
            'generation_all_outputs': len(endpoint.get('outputs', [])),
            'compatible_2_0_adapter': bool(compatible),
            'scope': 'Public UI/API check; model loading and inference are not proven'}


def result_path(value):
    if isinstance(value, dict):
        value = value.get('path') or value.get('value')
    require(isinstance(value, str) and Path(value).is_file(), 'Generation returned no local result file')
    return Path(value)


def generate(job, client, handle_file):
    output = job['output']
    output.mkdir(parents=True, exist_ok=True)
    require(not any(output.iterdir()), f'Output changed since preflight: {output}')
    with (output / PENDING).open('x', encoding='utf-8') as stream:
        json.dump({'request': job['request'], 'started_utc': datetime.now(timezone.utc).isoformat()}, stream)
    started = time.monotonic()
    result = client.predict(caption=None, image=None,
                            **{'mv_image_' + view: handle_file(str(path))
                               for view, path in job['views'].items()},
                            **job['request']['params'], api_name='/generation_all')
    require(isinstance(result, (tuple, list)) and len(result) == 5, 'Unexpected generation_all result')
    white, textured, _, stats, actual_seed = result
    expected = job['request']['expected_shape_model']
    require(expected is None or isinstance(stats, dict) and
            stats.get('model', {}).get('shapegen') == expected, 'Returned shape model differs from manifest')
    sources = (result_path(white), result_path(textured))
    for source, filename in zip(sources, OUTPUTS):
        inspect_glb(source, filename == 'textured_mesh.glb')
    for view, path in job['views'].items():
        require(sha256(path) == job['request']['views'][view]['sha256'], 'Input image changed during generation')
    records = {}
    for source, filename in zip(sources, OUTPUTS):
        temporary = output / (filename + '.partial')
        shutil.copy2(source, temporary)
        temporary.replace(output / filename)
        records[filename] = {'sha256': sha256(output / filename),
                             'structure': inspect_glb(output / filename, filename == 'textured_mesh.glb')}
    record = {'schema_version': 1, 'request': job['request'],
              'request_fingerprint': job['fingerprint'], 'actual_seed': actual_seed,
              'stats': stats, 'seconds': time.monotonic() - started, 'outputs': records,
              'completed_utc': datetime.now(timezone.utc).isoformat(),
              'status': 'Generated source; Blender binding and visual inspection pending'}
    temporary = output / 'generation.json.partial'
    temporary.write_text(json.dumps(record, ensure_ascii=False, indent=2), encoding='utf-8')
    temporary.replace(output / 'generation.json')
    (output / PENDING).unlink()
    print('GENERATED', job['name'], str(output), flush=True)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    action = parser.add_mutually_exclusive_group(required=True)
    action.add_argument('--probe', metavar='LOCAL_URL')
    action.add_argument('--plan', action='store_true')
    action.add_argument('--generate', action='store_true')
    parser.add_argument('--manifest', type=Path)
    parser.add_argument('--parts', nargs='+')
    parser.add_argument('--client-cache', type=Path)
    args = parser.parse_args()
    if args.probe:
        report = probe_service(local_url(args.probe))
        print(json.dumps(report, ensure_ascii=False, indent=2))
        return 0 if report['compatible_2_0_adapter'] else 2
    require(args.manifest is not None, '--manifest is required for plan/generate')
    root, service, jobs = load_manifest(args.manifest.resolve(), args.parts)
    pending = []
    for job in jobs:
        preserved = resumed(job)
        print('PRESERVED' if preserved else 'PLANNED', job['name'], str(job['output']), flush=True)
        if not preserved:
            pending.append(job)
    if args.plan or not pending:
        return 0
    require(args.client_cache is not None, '--client-cache must name this task\'s isolated cache')
    cache = args.client_cache.resolve()
    require(not cache.is_relative_to(root) and not root.is_relative_to(cache),
            'Client cache must be outside asset_root and must not contain it')
    report = probe_service(service)
    require(report['compatible_2_0_adapter'], f'Unsupported MV/textured API: {report}')
    try:
        from gradio_client import Client, handle_file
    except ImportError as error:
        raise ValueError('Use a task Python environment with gradio_client installed') from error
    cache.mkdir(parents=True, exist_ok=True)
    client = Client(service, download_files=str(cache))
    for job in pending:
        print('START', job['name'], flush=True)
        generate(job, client, handle_file)
    return 0


if __name__ == '__main__':
    try:
        sys.exit(main())
    except Exception as error:
        print(f'ERROR: {error}', file=sys.stderr)
        sys.exit(1)
