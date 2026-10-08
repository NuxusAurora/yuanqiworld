"""Build the user's exact flat mark as an editable, closed, shallow stone inlay.

The canonical image-space polygons also produce the reusable transparent SVG.
No AI geometry inference is needed for this supplied planar silhouette.
"""
import bpy
import bmesh
import hashlib
import json
from pathlib import Path
from mathutils import Vector

ROOT = Path(__file__).resolve().parents[2]
BRAND = ROOT / 'Design/Brand'
OUT = ROOT / 'Blender/Environment/Arenas/Details/YuanQiLogo'
ART = ROOT / 'Unity/Assets/Art/Environment/Arenas/Models'
data = json.loads((BRAND / 'yuanqi-logo.json').read_text(encoding='utf-8'))
OUT.mkdir(parents=True, exist_ok=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
mat = bpy.data.materials.new('YuanQi graphite inlay')
mat.diffuse_color = (.012, .014, .016, 1)
mat.use_nodes = True
bsdf = mat.node_tree.nodes.get('Principled BSDF')
bsdf.inputs['Base Color'].default_value = mat.diffuse_color
bsdf.inputs['Roughness'].default_value = .72
scale = data['height_m'] / data['image_height']
cx, cy = data['image_center']
objects = []
for index, points in enumerate(data['polygons']):
    n = len(points)
    xy = [((x-cx)*scale, (cy-y)*scale) for x, y in points]
    vertices = [(x, y, z) for z in [data['bottom_m'], data['top_m']] for x, y in xy]
    faces = [tuple(reversed(range(n))), tuple(range(n, 2*n))]
    faces += [(i, (i+1)%n, (i+1)%n+n, i+n) for i in range(n)]
    mesh = bpy.data.meshes.new(f'YuanQi silhouette {index+1}')
    mesh.from_pydata(vertices, [], faces)
    mesh.update()
    bm = bmesh.new()
    bm.from_mesh(mesh)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    assert all(edge.is_manifold for edge in bm.edges), 'Inlay must be closed'
    assert bm.calc_volume(signed=True) > 0, 'Inlay normals must face outward'
    bm.to_mesh(mesh)
    bm.free()
    obj = bpy.data.objects.new(f'YuanQi mark part {index+1}', mesh)
    bpy.context.collection.objects.link(obj)
    mesh.materials.append(mat)
    # Submillimetre edge treatment keeps the supplied corners and gaps crisp.
    bevel = obj.modifiers.new('Inlay edge', 'BEVEL')
    bevel.width = .0008
    bevel.segments = 1
    obj.modifiers.new('Triangulate caps', 'TRIANGULATE')
    objects.append(obj)

svg = '<svg xmlns="http://www.w3.org/2000/svg" viewBox="120 50 780 944">\n'
svg += '\n'.join('<polygon fill="#111111" points="'+ ' '.join(f'{x},{y}' for x,y in p) +'"/>' for p in data['polygons'])
(BRAND/'yuanqi-logo.svg').write_text(svg+'\n</svg>\n', encoding='utf-8')
bpy.context.view_layer.update()
bpy.ops.wm.save_as_mainfile(filepath=str(OUT/'YuanQiLogo.blend'))
bpy.ops.object.select_all(action='DESELECT')
for obj in objects:
    obj.select_set(True)
bpy.context.view_layer.objects.active = objects[0]
bpy.ops.export_scene.fbx(filepath=str(ART/'YuanQiLogo.fbx'), use_selection=True,
    object_types={'MESH'}, axis_forward='-Z', axis_up='Y', bake_anim=False, add_leaf_bones=False)

scene = bpy.context.scene
scene.render.engine = 'BLENDER_WORKBENCH'
scene.display.shading.light = 'STUDIO'
scene.display.shading.color_type = 'MATERIAL'
scene.display.shading.background_type = 'WORLD'
scene.world = bpy.data.worlds.new('Logo review background')
scene.world.color = (.78, .78, .78)
scene.render.resolution_x = 800
scene.render.resolution_y = 800
scene.render.resolution_percentage = 100
bpy.ops.object.camera_add()
cam = bpy.context.object
scene.camera = cam
cam.data.type = 'ORTHO'
cam.data.ortho_scale = 4.65
views = OUT/'References'
views.mkdir(exist_ok=True)
for name, direction in [('top',(0,0,1)),('back',(0,0,-1)),('left',(-1,0,.015)),('right',(1,0,.015)),('perspective',(.4,-.6,1))]:
    cam.location = Vector(direction).normalized()*10
    cam.rotation_euler = (-cam.location).to_track_quat('-Z','Y').to_euler()
    scene.render.filepath = str(views/(name+'.png'))
    bpy.ops.render.render(write_still=True)

report = {
    'source_sha256': hashlib.sha256((BRAND/'user-reference.png').read_bytes()).hexdigest(),
    'parts': len(objects), 'height_m': data['height_m'],
    'width_m': (888-132)*scale, 'bottom_m': data['bottom_m'], 'top_m': data['top_m'],
    'closed_outward_meshes': True, 'colliders': False,
    'model': 'Unity/Assets/Art/Environment/Arenas/Models/YuanQiLogo.fbx',
    'method': 'Supplied planar silhouette traced to polygons; shallow extrusion in Blender',
}
(OUT/'mesh-report.json').write_text(json.dumps(report, ensure_ascii=False, indent=2)+'\n', encoding='utf-8')
print('YUANQI_LOGO_EXPORTED', json.dumps(report), flush=True)
