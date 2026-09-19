"""Refine the existing reference sculpt; retain v03 as the source checkpoint."""
import bpy
import math
from mathutils import Vector
from pathlib import Path

root = Path(__file__).resolve().parents[2]
target = root / 'Blender/Characters/ZeroReferenceSculpt_v04.blend'
assert not target.exists(), 'Inspect existing v04 before replacing it'
bpy.ops.wm.open_mainfile(filepath=str(root / 'Blender/Characters/ZeroReferenceSculpt_v03.blend'))
scene = bpy.data.scenes['Zero_Reference_Modeling']
bpy.context.window.scene = scene
collection = bpy.data.collections['ZERO_v02_Model']

# Make the eyebrows angular, lowering the inner ends for the reference expression.
for obj in collection.objects:
    if obj.name.startswith('Z03_Brow'):
        for vert in obj.data.vertices:
            x = abs(vert.co.x)
            vert.co.z -= .0035 * max(0, 1 - x / .06)
    if obj.name.startswith(('Z03_Sclera', 'Z03_Eyelid', 'Z03_Upper_Lid')):
        for vert in obj.data.vertices:
            x = abs(vert.co.x)
            vert.co.z += .065 * (x - .034)

# Reorient each crown lock into an irregular swept silhouette instead of a cap.
for obj in collection.objects:
    if obj.name.startswith('Z03_Crown_Lock'):
        index = int(obj.name.rsplit('_', 1)[-1])
        verts = obj.data.vertices
        base = sum((v.co for v in verts[:7]), Vector()) / 7
        for i, vert in enumerate(verts):
            t = (i // 7) / 7
            angle = .10 * math.sin(index * 2.1)
            delta = vert.co - base
            vert.co.x = base.x + delta.x * math.cos(angle) - delta.y * math.sin(angle)
            vert.co.y = base.y + delta.x * math.sin(angle) + delta.y * math.cos(angle)
            vert.co.z += (.010 + .007 * math.sin(index * 1.7)) * math.sin(t * math.pi)

# Add shallow cloth folds that radiate from the clasp across the shoulder.
cape = bpy.data.objects['Z03_Open_Front_Cape']
for vert in cape.data.vertices:
    x, y, z = vert.co
    influence = max(0, min(1, (1.44 - z) / .20))
    angle = math.atan2(x, -y)
    fold = .004 * math.sin(13 * angle + z * 8) * influence
    vert.co.y += fold * (1 if y > 0 else -1)
    vert.co.z += .003 * math.sin(9 * angle) * influence

# Improve cloth and leather separation without claiming finished textures.
for matname, roughness in [('Z02_Cape', .92), ('Z02_Charcoal', .85), ('Z02_Leather', .62)]:
    mat = bpy.data.materials.get(matname)
    if mat and mat.use_nodes:
        shader = next(n for n in mat.node_tree.nodes if n.type == 'BSDF_PRINCIPLED')
        shader.inputs['Roughness'].default_value = roughness

scene['status'] = 'WIP v04: expression, crown silhouette and shoulder folds; no final aesthetic approval.'
scene.camera.location = (2.3, -5, .94)
scene.camera.rotation_euler = (Vector((0, 0, .89)) - scene.camera.location).to_track_quat('-Z', 'Y').to_euler()
scene.camera.data.ortho_scale = 1.93
scene.render.resolution_x = 1000
scene.render.resolution_y = 1200
scene.render.resolution_percentage = 100
scene.cycles.samples = 32
scene.render.filepath = str(root / 'Blender/Characters/Zero_v04_review.png')
bpy.ops.wm.save_as_mainfile(filepath=str(target))
bpy.ops.render.render(write_still=True)
objects = [o for o in collection.objects if o.type == 'MESH']
assert all(math.isfinite(c) for o in objects for v in o.data.vertices for c in v.co)
print('ZERO_V04_SAVED_AND_RENDERED', len(objects), 'meshes')
