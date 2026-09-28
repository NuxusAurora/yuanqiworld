"""Import the saved Hunyuan result, preserve the raw Blender source, refine and export.

Run once with --raw for the pre-edit snapshot. After review, run without --raw.
"""
import bpy
import sys
import json
from pathlib import Path
from mathutils import Vector

ROOT=Path(__file__).resolve().parents[2]
ASSET=ROOT/'Blender/Environment/Arenas/Arch'
ART=ROOT/'Unity/Assets/Art/Environment/Arenas'
RAW='--raw' in sys.argv
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.gltf(filepath=str(ASSET/'HunyuanSource/textured_mesh.glb'))
objects=[o for o in bpy.context.scene.objects if o.type=='MESH']
if not objects: raise RuntimeError('No generated mesh')
corners=[o.matrix_world@Vector(c) for o in objects for c in o.bound_box]
low=Vector([min(c[i] for c in corners) for i in range(3)])
high=Vector([max(c[i] for c in corners) for i in range(3)])
scale=6/(high.z-low.z)
offset=Vector(((low.x+high.x)/2,(low.y+high.y)/2,low.z))
for o in objects:
    for v in o.data.vertices: v.co=(o.matrix_world@v.co-offset)*scale
    o.matrix_world.identity()
    o.name='ArenaArch'
bpy.context.view_layer.update()
if RAW:
    bpy.ops.wm.save_as_mainfile(filepath=str(ASSET/'ArchRaw.blend'))
    print('ARCH_RAW_READY', list((high-low)*scale))
else:
    original=sum(len(o.data.polygons) for o in objects)
    for o in objects:
        bpy.context.view_layer.objects.active=o; o.select_set(True)
        bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT')
        bpy.ops.mesh.remove_doubles(threshold=.0002); bpy.ops.mesh.normals_make_consistent(inside=False)
        bpy.ops.object.mode_set(mode='OBJECT')
        if original>22000:
            mod=o.modifiers.new('Game mesh budget','DECIMATE'); mod.ratio=22000/original
            bpy.ops.object.modifier_apply(modifier=mod.name)
        for poly in o.data.polygons: poly.use_smooth=True
    texdir=ART/'Textures'; texdir.mkdir(parents=True,exist_ok=True)
    for m in bpy.data.materials:
        if not m.use_nodes: continue
        m.name='ArchStone'
        for node in m.node_tree.nodes:
            if node.type=='TEX_IMAGE' and node.image:
                node.image.filepath_raw=str(texdir/'ArchBaseColor.png')
                node.image.file_format='PNG'; node.image.save()
    bpy.ops.wm.save_as_mainfile(filepath=str(ASSET/'Arch.blend'))
    (ART/'Models').mkdir(parents=True,exist_ok=True)
    bpy.ops.object.select_all(action='DESELECT')
    for o in objects:o.select_set(True)
    bpy.ops.export_scene.fbx(filepath=str(ART/'Models/Arch.fbx'),use_selection=True,object_types={'MESH'},
        axis_forward='-Z',axis_up='Y',bake_anim=False,add_leaf_bones=False,path_mode='RELATIVE')
    report={'source':'HunyuanSource/textured_mesh.glb','height_m':6,'original_faces':original,
        'final_faces':sum(len(o.data.polygons) for o in objects),'status':'Exported; four-side and Unity review required'}
    (ASSET/'mesh-report.json').write_text(json.dumps(report,indent=2),encoding='utf8')
    print('ARCH_EXPORT_PASS',report)
