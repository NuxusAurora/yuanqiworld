"""Blender FBX round-trip checks and side-by-side Hunyuan comparison renders."""
import bpy, json, math, sys
from pathlib import Path
from mathutils import Vector

root=Path(__file__).resolve().parents[2]
source=root/'Blender/Environment/ZeroStyle'
game=root/'Unity/Assets/Art/Environment/ZeroStyle'
out=root/'Generated/Validation/environment-samples';out.mkdir(parents=True,exist_ok=True)
manifest=json.loads((game/'manifest.json').read_text())
reports=[]
for asset in manifest['assets']:
    name=asset['id'];bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=str(game/asset['model']))
    meshes=[o for o in bpy.context.scene.objects if o.type=='MESH']
    assert len(meshes)==3,(name,'LOD meshes',len(meshes))
    counts=[]
    for level in range(3):
        obj=next(o for o in meshes if o.name.endswith('LOD'+str(level)))
        assert all(math.isfinite(c) for v in obj.data.vertices for c in v.co)
        assert obj.data.uv_layers and all(m for m in obj.data.materials)
        obj.data.calc_loop_triangles();counts.append(len(obj.data.loop_triangles))
    assert counts==asset['lodTriangles'],(name,counts,asset['lodTriangles'])
    obj=next(o for o in meshes if o.name.endswith('LOD0'))
    corners=[obj.matrix_world@Vector(c) for c in obj.bound_box]
    size=[max(v[i] for v in corners)-min(v[i] for v in corners) for i in range(3)]
    assert abs(size[2]-asset['height'])<.05,(name,size,asset['height'])
    reports.append(dict(asset=name,lodTriangles=counts,size=size,uv=True,finite=True))
(out/'fbx-roundtrip.json').write_text(json.dumps(reports,indent=2))
print('ZERO_STYLE_FBX_ROUNDTRIP_PASS',flush=True)

args=sys.argv[sys.argv.index('--')+1:] if '--' in sys.argv else []
for name in args:
    draft=source/name/'HunyuanDraft/textured_mesh.glb'
    if not draft.exists():draft=root/'Generated/LocalArchives/ZeroStyle/HunyuanDrafts'/name/'textured_mesh.glb'
    if not draft.exists():continue
    bpy.ops.wm.read_factory_settings(use_empty=True)
    with bpy.data.libraries.load(str(source/name/(name+'.blend')),link=False) as (src,dst):
        dst.objects=[n for n in src.objects if n.endswith('LOD0')]
    for obj in dst.objects:bpy.context.collection.objects.link(obj)
    original=dst.objects[0];original.hide_render=False
    h=original.dimensions.z
    bpy.ops.import_scene.gltf(filepath=str(draft))
    generated=[o for o in bpy.context.scene.objects if o.type=='MESH' and o!=original]
    corners=[o.matrix_world@Vector(c) for o in generated for c in o.bound_box]
    low=Vector([min(p[i] for p in corners) for i in range(3)]);high=Vector([max(p[i] for p in corners) for i in range(3)])
    scale=h/(high.z-low.z);offset=max(original.dimensions.x,original.dimensions.y)*.75
    original.location.x=-offset
    for obj in generated:
        obj.matrix_world.translation-=Vector(((low.x+high.x)/2,(low.y+high.y)/2,low.z))
        obj.location*=scale;obj.scale*=scale;obj.location.x+=offset
    bpy.ops.wm.save_as_mainfile(filepath=str(out/(name+'-hunyuan-comparison.blend')))
    scene=bpy.context.scene;scene.world=bpy.data.worlds.new('World');scene.world.color=(.5,.5,.5)
    for nm,loc,power in [('Key',(3,-9,13),2000),('Fill',(-10,-5,9),1400),('Rim',(0,8,11),1400)]:
        d=bpy.data.lights.new(nm,'AREA');d.energy=power;d.size=9
        o=bpy.data.objects.new(nm,d);bpy.context.collection.objects.link(o);o.location=loc;o.rotation_euler=(Vector((0,0,h/2))-o.location).to_track_quat('-Z','Y').to_euler()
    d=bpy.data.cameras.new('Camera');cam=bpy.data.objects.new('Camera',d);bpy.context.collection.objects.link(cam)
    cam.location=(0,-25,h*.8);cam.rotation_euler=(Vector((0,0,h/2))-cam.location).to_track_quat('-Z','Y').to_euler()
    d.type='ORTHO';d.ortho_scale=max(offset*4.2,h*1.7);scene.camera=cam
    scene.render.engine='CYCLES';scene.cycles.samples=16;scene.render.resolution_x=1440;scene.render.resolution_y=850;scene.render.resolution_percentage=100
    scene.render.image_settings.file_format='PNG';scene.render.filepath=str(out/(name+'-comparison.png'))
    bpy.ops.render.render(write_still=True)
    print('COMPARISON_READY',name,flush=True)
