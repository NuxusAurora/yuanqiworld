"""Offline regression checks; no GPU, Gradio installation or network needed."""
import base64
from contextlib import redirect_stdout
import io
import json
import os
from pathlib import Path
import struct
import sys
import tempfile
from types import SimpleNamespace
import unittest
from unittest.mock import patch

import generate_parts as pipeline

PNG = base64.b64decode('iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAQAAAC1HAwCAAAAC0lEQVR42mP8/x8AAwMCAO+aB1sAAAAASUVORK5CYII=')


def write_glb(path, textured):
    binary = struct.pack('<9f', 0, 0, 0, 1, 0, 0, 0, 1, 0) + PNG
    binary += b'\0' * (-len(binary) % 4)
    data = {
        'asset': {'version': '2.0'}, 'buffers': [{'byteLength': len(binary)}],
        'bufferViews': [{'buffer': 0, 'byteOffset': 0, 'byteLength': 36}],
        'accessors': [{'bufferView': 0, 'componentType': 5126, 'count': 3, 'type': 'VEC3',
                       'min': [0, 0, 0], 'max': [1, 1, 0]}],
        'meshes': [{'primitives': [{'attributes': {'POSITION': 0}}]}],
        'nodes': [{'mesh': 0}], 'scenes': [{'nodes': [0]}], 'scene': 0,
    }
    if textured:
        data['bufferViews'].append({'buffer': 0, 'byteOffset': 36, 'byteLength': len(PNG)})
        data['images'] = [{'bufferView': 1, 'mimeType': 'image/png'}]
        data['textures'] = [{'source': 0}]
        data['materials'] = [{'pbrMetallicRoughness': {'baseColorTexture': {'index': 0}}}]
        data['meshes'][0]['primitives'][0]['material'] = 0
    chunk = json.dumps(data).encode()
    chunk += b' ' * (-len(chunk) % 4)
    body = struct.pack('<II', len(chunk), 0x4E4F534A) + chunk
    body += struct.pack('<II', len(binary), 0x004E4942) + binary
    path.write_bytes(struct.pack('<4sII', b'glTF', 2, 12 + len(body)) + body)


def config(visible=True):
    return {'version': 'fixture', 'components': [
        {'type': 'tabitem', 'props': {'label': 'MultiView Prompt', 'visible': visible}},
        {'type': 'button', 'props': {'value': 'Gen Textured Shape', 'visible': True}},
        *[{'props': {'label': view.title()}} for view in pipeline.VIEWS],
    ], 'dependencies': [{'api_name': 'generation_all', 'inputs': list(range(13)),
                          'outputs': list(range(5))}]}


class PipelineChecks(unittest.TestCase):
    def setUp(self):
        cache = os.environ.get('CHARACTER_PIPELINE_TEST_CACHE')
        self.temp = tempfile.TemporaryDirectory(prefix='pipeline-', dir=cache)
        self.addCleanup(self.temp.cleanup)
        self.base = Path(self.temp.name)
        self.root = self.base / 'asset'
        self.root.mkdir()
        self.manifest = self.root / 'character-manifest.json'
        template = Path(__file__).resolve().parents[1] / 'assets/character-manifest.example.json'
        self.data = json.loads(template.read_text(encoding='utf-8'))
        self.data['expected_shape_model'] = 'fixture-model'
        self.data['parts'] = self.data['parts'][:2]
        for item in self.data['parts']:
            for relative in item['views'].values():
                path = self.root / relative
                path.parent.mkdir(parents=True, exist_ok=True)
                path.write_bytes(PNG)
        self.save()
        self.white, self.textured = (self.base / name for name in pipeline.OUTPUTS)
        write_glb(self.white, False)
        write_glb(self.textured, True)
        self.calls, self.fail_part = [], None
        owner = self

        class FakeClient:
            def __init__(self, service, download_files):
                self.service = service

            def predict(self, **kwargs):
                part = Path(kwargs['mv_image_front']).parent.name
                owner.calls.append(part)
                if owner.fail_part == part:
                    raise RuntimeError('Simulated unknown inference outcome')
                return (str(owner.white), {'value': str(owner.textured)}, '',
                        {'model': {'shapegen': 'fixture-model'}}, kwargs['seed'])

        self.fake_gradio = SimpleNamespace(Client=FakeClient, handle_file=lambda path: path)
        self.api = {'compatible_2_0_adapter': True}

    def save(self):
        self.manifest.write_text(json.dumps(self.data), encoding='utf-8')

    def run_main(self, action='--generate', parts=None, cache=None):
        args = ['generate_parts.py', action, '--manifest', str(self.manifest)]
        if parts:
            args.extend(['--parts', *parts])
        if action == '--generate':
            args.extend(['--client-cache', str(cache or self.base / 'client-cache')])
        with patch.object(sys, 'argv', args), redirect_stdout(io.StringIO()), \
             patch.dict(sys.modules, {'gradio_client': self.fake_gradio}), \
             patch.object(pipeline, 'probe_service', return_value=self.api):
            return pipeline.main()

    def output(self, name='head'):
        return self.root / f'Parts/{name}/HunyuanSource'

    def test_plan_is_read_only_without_service_or_gradio(self):
        with patch.object(pipeline, 'probe_service', side_effect=AssertionError('No network')):
            # run_main normally provides a probe fixture; use direct CLI for this check.
            with patch.object(sys, 'argv', ['script', '--plan', '--manifest', str(self.manifest)]), \
                 redirect_stdout(io.StringIO()):
                self.assertEqual(pipeline.main(), 0)
        self.assertFalse(self.output().exists())
        self.assertEqual(self.calls, [])

    def test_serial_generation_preserves_model_and_inputs(self):
        hashes = {str(path): pipeline.sha256(path) for path in self.root.rglob('*.png')}
        self.assertEqual(self.run_main(), 0)
        self.assertEqual(self.calls, ['head', 'torso'])
        for name in self.calls:
            receipt = json.loads((self.output(name) / 'generation.json').read_text())
            self.assertEqual(receipt['actual_seed'], receipt['request']['params']['seed'])
            self.assertIn('binding', receipt['status'])
            self.assertEqual(receipt['outputs']['textured_mesh.glb']['sha256'], pipeline.sha256(self.textured))
            self.assertFalse((self.output(name) / pipeline.PENDING).exists())
        self.assertEqual(hashes, {str(path): pipeline.sha256(path) for path in self.root.rglob('*.png')})

    def test_matching_resume_needs_no_service(self):
        self.run_main()
        _, _, jobs = pipeline.load_manifest(self.manifest, None)
        self.assertTrue(all(pipeline.resumed(job) for job in jobs))
        with patch.object(pipeline, 'probe_service', side_effect=AssertionError('No service')):
            with patch.object(sys, 'argv', ['script', '--generate', '--manifest', str(self.manifest)]), \
                 redirect_stdout(io.StringIO()):
                self.assertEqual(pipeline.main(), 0)
        self.assertEqual(self.calls, ['head', 'torso'])

    def test_selection_generates_only_one_part(self):
        self.run_main(parts=['torso'])
        self.assertEqual(self.calls, ['torso'])
        self.assertFalse(self.output().exists())

    def test_changed_input_refuses_resume(self):
        self.run_main(parts=['head'])
        (self.root / 'Parts/head/front.png').write_bytes(PNG + b'changed')
        with self.assertRaisesRegex(ValueError, 'input/params/service changed'):
            self.run_main(parts=['head'])
        self.assertEqual(self.calls, ['head'])

    def test_changed_params_or_model_refuses_resume(self):
        self.run_main(parts=['head'])
        self.data['expected_shape_model'] = 'different-model'
        self.save()
        with self.assertRaisesRegex(ValueError, 'input/params/service changed'):
            self.run_main(parts=['head'])

    def test_changed_glb_refuses_resume(self):
        self.run_main(parts=['head'])
        (self.output() / 'textured_mesh.glb').write_bytes(b'corrupt')
        with self.assertRaisesRegex(ValueError, 'missing/changed source'):
            self.run_main(parts=['head'])

    def test_incomplete_output_is_preserved(self):
        self.output().mkdir()
        old = self.output() / 'manual-work.glb'
        old.write_bytes(b'keep')
        with self.assertRaisesRegex(ValueError, 'nonempty without a complete receipt'):
            self.run_main()
        self.assertEqual(old.read_bytes(), b'keep')
        self.assertEqual(self.calls, [])

    def test_failed_second_part_blocks_duplicate_request(self):
        self.fail_part = 'torso'
        with self.assertRaisesRegex(RuntimeError, 'unknown inference'):
            self.run_main()
        self.assertTrue((self.output() / 'generation.json').exists())
        self.assertTrue((self.output('torso') / pipeline.PENDING).exists())
        with self.assertRaisesRegex(ValueError, 'unresolved generation'):
            self.run_main()
        self.assertEqual(self.calls, ['head', 'torso'])

    def test_output_escape_and_nested_outputs_are_rejected(self):
        self.data['parts'][0]['output'] = '../escape'
        self.save()
        with self.assertRaisesRegex(ValueError, 'stay below asset_root'):
            self.run_main('--plan')
        self.data['parts'][0]['output'] = 'Parts'
        self.save()
        with self.assertRaisesRegex(ValueError, 'non-nested'):
            self.run_main('--plan')

    def test_output_must_not_contain_source_images(self):
        self.data['parts'][0]['output'] = 'Parts/head'
        self.save()
        with self.assertRaisesRegex(ValueError, 'must not contain source images'):
            self.run_main('--plan')

    def test_asset_directory_cannot_be_client_cache(self):
        with self.assertRaisesRegex(ValueError, 'outside asset_root'):
            self.run_main(cache=self.root / 'cache')
        self.assertFalse(self.output().exists())

    def test_unknown_part_and_invalid_params_are_rejected(self):
        with self.assertRaisesRegex(ValueError, 'Unknown --parts'):
            self.run_main('--plan', ['unknown'])
        self.data['params']['steps'] = 0
        self.save()
        with self.assertRaisesRegex(ValueError, 'positive integer'):
            self.run_main('--plan')

    def test_wrong_returned_model_leaves_pending_record(self):
        self.data['expected_shape_model'] = 'other-model'
        self.save()
        with self.assertRaisesRegex(ValueError, 'Returned shape model'):
            self.run_main(parts=['head'])
        self.assertTrue((self.output() / pipeline.PENDING).exists())
        self.assertFalse((self.output() / 'generation.json').exists())

    def test_missing_texture_and_bad_header_are_rejected(self):
        with self.assertRaisesRegex(ValueError, 'no embedded base-color'):
            pipeline.inspect_glb(self.white, True)
        self.white.write_bytes(b'not-glb')
        with self.assertRaisesRegex(ValueError, 'Truncated GLB'):
            pipeline.inspect_glb(self.white)

    def test_public_probe_distinguishes_hidden_mv_and_wrong_signature(self):
        for visible, outputs, expected in [(True, 5, True), (False, 5, False), (True, 4, False)]:
            fixture = config(visible)
            fixture['dependencies'][0]['outputs'] = list(range(outputs))
            with patch.object(pipeline, 'urlopen', return_value=io.BytesIO(json.dumps(fixture).encode())):
                self.assertEqual(pipeline.probe_service('http://127.0.0.1:8080')['compatible_2_0_adapter'], expected)


if __name__ == '__main__':
    unittest.main()
