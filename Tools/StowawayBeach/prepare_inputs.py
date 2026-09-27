"""Prepare deterministic heightmap and a scoped earth-builder editor adapter.

Run from the repository root. The local tool and legacy project are read only.
"""
from pathlib import Path
import hashlib
import json
import numpy as np
from PIL import Image

ROOT = Path(__file__).resolve().parents[2]
TOOL = Path('D:/tool/earth-builder')
AREA = ROOT / 'Unity/Assets/StowawayBeach'


def write(path, value):
    path.parent.mkdir(parents=True, exist_ok=True)
    path.write_bytes(value.replace('\r\n', '\n').encode('utf-8'))


def main():
    editor = AREA / 'Editor/EarthBuilder'
    source = TOOL / 'UnityProject/Assets/WorldBuilder'
    originals = {}
    for filename, folder in [('WorldConfig.cs', 'Runtime'), ('WorldBuilderGenerator.cs', 'Editor')]:
        raw = (source / folder / filename).read_text(encoding='utf-8-sig')
        originals[filename] = hashlib.sha256((source / folder / filename).read_bytes()).hexdigest()
        if filename == 'WorldBuilderGenerator.cs':
            raw = raw.replace('            ModelImportPipeline.VerifyCube();\n', '')
            raw = raw.replace('            BuildExplorer(config, terrain, world.transform);\n', '')
            start = raw.index('        static void BuildExplorer(')
            end = raw.index('        static void BuildLighting(', start)
            raw = raw[:start] + raw[end:]
            raw = raw.replace(' ||\n                !roots[0].GetComponentInChildren<ExplorerController>()', '')
            raw = raw.replace('Shader.Find("Standard") ?? Shader.Find("Universal Render Pipeline/Lit")', 'Shader.Find("Universal Render Pipeline/Lit")')
            raw = raw.replace('WorldBuilder/Generated', 'StowawayBeach/Generated')
            raw = raw.replace('Assets/WorldBuilder/Configs/IslandDemo.json', 'Assets/StowawayBeach/Inputs/StowawayBeach.json')
            raw = raw.replace('Assets/WorldBuilder/Configs/MapDemo.json', 'Assets/StowawayBeach/Inputs/StowawayBeach.json')
            # Expose only the level builder's menu: tool demo commands would replace the final level.
            start = raw.index('        [MenuItem(')
            end = raw.index('        public static void GenerateFromFile(', start)
            raw = raw[:start] + raw[end:]
            start = raw.index('        public static void VerifyGenerated()')
            raw = raw[:start] + '    }\n}\n'
        raw = raw.replace('WorldBuilder/Inputs', 'StowawayBeach/Inputs')
        raw = raw.replace('AIWorldBuilder', 'YuanQi.StowawayBeach.EarthBuilder')
        raw = raw.replace('Tools/AI World Builder/', 'YuanQi3D/Stowaway Beach/Earth Builder/')
        write(editor / filename, '// Adapted from local earth-builder; see PROVENANCE.json.\n' + raw)
    write(editor / 'PROVENANCE.json', json.dumps({
        'source': str(TOOL), 'source_sha256': originals,
        'adaptations': ['Output and heightmap paths scoped to StowawayBeach', 'URP shader',
                         'Explorer provided by level runtime; remove old-input explorer and cube verification',
                         'Separate namespace and Editor-only assembly'],
    }, indent=2))
    write(AREA / 'Runtime/YuanQi.StowawayBeach.asmdef', json.dumps({
        'name': 'YuanQi.StowawayBeach', 'references': ['Unity.InputSystem'], 'autoReferenced': False}, indent=2))
    write(AREA / 'Editor/YuanQi.StowawayBeach.Editor.asmdef', json.dumps({
        'name': 'YuanQi.StowawayBeach.Editor', 'references': ['YuanQi.StowawayBeach','YuanQi3D.World','Unity.RenderPipelines.Core.Runtime','Unity.RenderPipelines.Universal.Runtime'],
        'includePlatforms': ['Editor'], 'autoReferenced': False}, indent=2))
    # PNG bottom is Unity -Z. Sloped crescent beach surrounding a sheltered bay.
    n = 1025
    x, z = np.meshgrid(np.linspace(-128, 128, n), np.linspace(128, -128, n))
    coast = -26 + .0035 * (x + 12)**2 + 2.2 * np.sin(x * .065)
    inland = z - coast
    h = 6 + inland * .075
    h += .17 * np.sin(x*.25) * np.cos(z*.18) * np.clip(inland/12, 0, 1)
    # Rugged northern escarpment; the beach route remains gently graded.
    ridge = np.clip((z-48)/42, 0, 1)
    h += ridge * (9 + 5*np.sin(x*.045)**2 + 2*np.cos(x*.19)*np.cos(z*.12))
    h += 5*np.exp(-((x+91)/18)**2-((z-12)/27)**2)
    h = np.clip(h, .5, 30)
    inputs = AREA / 'Inputs'
    inputs.mkdir(parents=True, exist_ok=True)
    Image.fromarray(np.uint8(np.round(h/32*255))).convert('RGB').save(inputs/'BeachHeight.png')
    route = [(-48,-6),(-40,7),(-26,15),(-7,19),(13,23),(32,32),(48,41),(64,48)]
    config = {'schemaVersion':1,'name':'StowawayBeach','seed':92701,
              'terrain':{'size':256,'height':32,'resolution':1025,'waterHeight':6,
                         'noiseScale':.01,'islandRadius':.85,
                         'heightmapAssetPath':'Assets/StowawayBeach/Inputs/BeachHeight.png'},
              'road':{'width':3,'points':[{'x':a,'z':b} for a,b in route]},
              # Required by tool schema; off-map so there is no invented river in this bay.
              'river':{'width':1,'points':[{'x':500,'z':500},{'x':510,'z':510}]},
              'lakes':[], 'buildings':{'count':0,'width':8,'depth':8,'floors':1},
              'vegetation':{'treeCount':0}}
    write(inputs/'StowawayBeach.json', json.dumps(config, indent=2))
    print('BEACH_INPUTS_PASS', len(route), 'route points; earth-builder adapter ready')


if __name__ == '__main__':
    main()
