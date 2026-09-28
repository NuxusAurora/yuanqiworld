"""Normalize, preserve textured source, export and render the Port Guard model."""
import bpy
import bmesh
import json
import math
import sys
from pathlib import Path
from mathutils import Vector

SCRIPT_DIR = Path(__file__).resolve().parent
if str(SCRIPT_DIR) not in sys.path:
    sys.path.insert(0, str(SCRIPT_DIR))
from zero_articulation import skeleton

ROOT = Path(__file__).resolve().parents[2]
ASSET = ROOT/'Blender/Characters/PortGuard'
GAME = ROOT/'Unity/Assets/Art/Characters/PortGuard'
REVIEW = ROOT/'Generated/Validation/port-guard'
ZERO_ANIMATION_SOURCE = ROOT/'Blender/Characters/ZeroV04Game.blend'
for p in [GAME, REVIEW, GAME/'Textures']:
    p.mkdir(parents=True, exist_ok=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.gltf(filepath=str(ASSET/'HunyuanSource/textured_mesh.glb'))
meshes = [o for o in bpy.context.scene.objects if o.type == 'MESH']
assert meshes, 'No generated meshes'
corners = [o.matrix_world@Vector(c) for o in meshes for c in o.bound_box]
low = Vector([min(p[i] for p in corners) for i in range(3)])
high = Vector([max(p[i] for p in corners) for i in range(3)])
scale = 1.80/(high.z-low.z)
for o in meshes:
    o.matrix_world.translation -= Vector(((low.x+high.x)/2,(low.y+high.y)/2,low.z))
    o.location *= scale
    o.scale *= scale
bpy.ops.object.select_all(action='DESELECT')
for o in meshes:
    o.select_set(True)
bpy.context.view_layer.objects.active = meshes[0]
bpy.ops.object.transform_apply(location=False,rotation=False,scale=True)
bpy.ops.object.join()
obj=bpy.context.object
obj.name='PortGuard'
obj.data.name='PortGuardMesh'
bpy.ops.object.transform_apply(location=True,rotation=True,scale=True)
obj.data.calc_loop_triangles()
source_triangles=len(obj.data.loop_triangles)
# Keep a recoverable normalized source before reducing geometry.
bpy.ops.wm.save_as_mainfile(filepath=str(ASSET/'PortGuard_Source.blend'))
bpy.ops.object.mode_set(mode='EDIT')
bpy.ops.mesh.select_all(action='SELECT')
# Reconnect UV seam duplicates before decimation can move the separate boundaries.
bpy.ops.mesh.remove_doubles(threshold=0.00001)
bpy.ops.mesh.normals_make_consistent(inside=False)
bpy.ops.object.mode_set(mode='OBJECT')
if source_triangles>15000:
    dec=obj.modifiers.new('Game mesh reduction','DECIMATE')
    dec.ratio=15000/source_triangles
    dec.use_collapse_triangulate=True
    bpy.ops.object.modifier_apply(modifier=dec.name)
bpy.ops.object.mode_set(mode='EDIT')
bpy.ops.mesh.select_all(action='SELECT')
# glTF duplicates vertices at UV seams. Weld geometry before orienting connected faces;
# UVs live on loops and survive this operation.
bpy.ops.mesh.remove_doubles(threshold=0.000001)
bpy.ops.mesh.normals_make_consistent(inside=False)
bpy.ops.object.mode_set(mode='OBJECT')
tri=obj.modifiers.new('Explicit triangles','TRIANGULATE')
bpy.ops.object.modifier_apply(modifier=tri.name)
for polygon in obj.data.polygons:
    polygon.use_smooth=True

# Use Zero's established Generic Rig hierarchy so the existing project
# controller and animation clips can drive this mesh without copied clips.
armature_data=bpy.data.armatures.new('ZeroV04Rig')
rig=bpy.data.objects.new('ZeroV04Rig',armature_data)
bpy.context.collection.objects.link(rig)
bpy.context.view_layer.objects.active=rig;rig.select_set(True)
bpy.ops.object.mode_set(mode='EDIT')
for name,(head,tail,_) in skeleton().items():
    bone=armature_data.edit_bones.new(name);bone.head=head;bone.tail=tail
for name,(_,_,parent) in skeleton().items():
    if parent:armature_data.edit_bones[name].parent=armature_data.edit_bones[parent]
bpy.ops.object.mode_set(mode='POSE')
for bone in rig.pose.bones:bone.rotation_mode='XYZ'
bpy.ops.object.mode_set(mode='OBJECT')

def assign(vertex,bone,weight):
    if weight<=0:return
    group=obj.vertex_groups.get(bone) or obj.vertex_groups.new(name=bone)
    group.add([vertex.index],weight,'REPLACE')

for vertex in obj.data.vertices:
    x,z=vertex.co.x,vertex.co.z; ax=abs(x);side='L' if x<0 else 'R'
    values={}
    def blend(a,b,t):
        t=max(0,min(1,t));t=t*t*(3-2*t);values[a]=1-t;values[b]=t
    arm_threshold=.17 if z>1.23 else (.34 if z<.78 else .22)
    if z>1.43:
        blend('Neck','Head',(z-1.43)/.10)
    elif ax>arm_threshold and z>.45:
        if z>1.24: values['Arm.'+side]=1
        elif z>1.04: blend('Forearm.'+side,'Arm.'+side,(z-1.04)/.20)
        elif z>.89: blend('Hand.'+side,'Forearm.'+side,(z-.89)/.15)
        else: values['Hand.'+side]=1
    elif z<.92 and ax>.045:
        if z>.52: values['Leg.'+side]=1
        elif z>.18: blend('Shin.'+side,'Leg.'+side,(z-.43)/.09)
        elif z>.075: blend('Foot.'+side,'Shin.'+side,(z-.11)/.07)
        else: values['Toe.'+side]=1
    elif z<1.01: values['Pelvis']=1
    elif z<1.19: blend('Pelvis','Spine',(z-1.01)/.18)
    elif z<1.38: blend('Spine','Chest',(z-1.19)/.19)
    else: blend('Chest','Neck',(z-1.38)/.07)
    total=sum(max(0,w) for w in values.values())
    for bone,weight in values.items():assign(vertex,bone,max(0,weight)/total)
modifier=obj.modifiers.new('Port Guard armature','ARMATURE');modifier.object=rig
obj.parent=rig

if not ZERO_ANIMATION_SOURCE.exists():raise FileNotFoundError(ZERO_ANIMATION_SOURCE)
with bpy.data.libraries.load(str(ZERO_ANIMATION_SOURCE),link=False) as (source,loaded):
    loaded.actions=[name for name in source.actions if name in ('Idle','Walk')]
if not all(name in bpy.data.actions for name in ('Idle','Walk')):
    raise RuntimeError('Existing Zero Idle/Walk actions were not loaded')
rig.animation_data_create();rig.animation_data.action=bpy.data.actions['Idle']
images=[]
for material in obj.data.materials:
    material.name='PortGuard_Surface'
    for node in material.node_tree.nodes:
        if node.type=='BSDF_PRINCIPLED':
            node.inputs['Roughness'].default_value=.78
        if node.type=='TEX_IMAGE' and node.image:
            img=node.image
            target=GAME/'Textures'/'PortGuard_BaseColor.png'
            img.filepath_raw=str(target)
            img.file_format='PNG'
            img.save()
            img.pack()
            images.append(str(target.relative_to(ROOT)))
assert images and obj.data.uv_layers, 'Textured UV mesh required'
obj.data.calc_loop_triangles()
triangles=len(obj.data.loop_triangles)
assert all(math.isfinite(c) for v in obj.data.vertices for c in v.co)
bpy.ops.object.select_all(action='DESELECT');obj.select_set(True);rig.select_set(True);bpy.context.view_layer.objects.active=rig
bpy.ops.export_scene.fbx(filepath=str(GAME/'PortGuard.fbx'),use_selection=True,
    object_types={'MESH','ARMATURE'},axis_forward='-Z',axis_up='Y',add_leaf_bones=False,bake_anim=False,
    apply_unit_scale=True,apply_scale_options='FBX_SCALE_UNITS',use_armature_deform_only=True,
    path_mode='COPY',embed_textures=False)
bpy.ops.export_scene.gltf(filepath=str(ASSET/'PortGuard.glb'),export_format='GLB',use_selection=True,export_animations=False)
scene=bpy.context.scene
scene.world=bpy.data.worlds.new('Studio')
scene.world.use_nodes=True
scene.world.node_tree.nodes['Background'].inputs[0].default_value=(.16,.18,.22,1)
scene.world.node_tree.nodes['Background'].inputs[1].default_value=.55
for name,loc,power,size in [('Key',(3,-4,5),450,4),('Fill',(-3,-2,3),300,3),('Rim',(1,3,4),500,3)]:
    data=bpy.data.lights.new(name,'AREA');data.energy=power;data.shape='DISK';data.size=size
    light=bpy.data.objects.new(name,data);scene.collection.objects.link(light);light.location=loc
    light.rotation_euler=(Vector((0,0,1))-light.location).to_track_quat('-Z','Y').to_euler()
data=bpy.data.cameras.new('ReviewCamera');cam=bpy.data.objects.new('ReviewCamera',data)
scene.collection.objects.link(cam);scene.camera=cam;data.type='ORTHO';data.ortho_scale=2.15
scene.render.engine='CYCLES';scene.cycles.samples=24
scene.render.resolution_x=800;scene.render.resolution_y=1000;scene.render.resolution_percentage=100
scene.render.image_settings.file_format='PNG'
scene.view_settings.view_transform='AgX'
views={'front':(0,-5,1),'back':(0,5,1),'left':(-5,0,1),'right':(5,0,1),'hero':(3,-5,2.2)}
for name,location in views.items():
    cam.location=location
    cam.rotation_euler=(Vector((0,0,.91))-cam.location).to_track_quat('-Z','Y').to_euler()
    scene.render.filepath=str(REVIEW/(name+'.png'))
    bpy.ops.render.render(write_still=True)
bpy.ops.wm.save_as_mainfile(filepath=str(ASSET/'PortGuard.blend'))
report=dict(heightMeters=round(obj.dimensions.z,5),sourceTriangles=source_triangles,
    triangles=triangles,vertices=len(obj.data.vertices),uvLayers=len(obj.data.uv_layers),
    textureFiles=images,rigged=True,bones=len(rig.data.bones),
    animationSource='Blender/Characters/ZeroV04Game.blend',animations=['Idle','Walk'],reviewViews=list(views))
bm=bmesh.new();bm.from_mesh(obj.data)
report['boundaryEdges']=sum(e.is_boundary for e in bm.edges)
report['signedVolume']=bm.calc_volume(signed=True)
bm.free()
# Reimport the delivery FBX independently and verify texture/UV/scale survived.
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=str(GAME/'PortGuard.fbx'))
exported=[o for o in bpy.context.scene.objects if o.type=='MESH']
assert len(exported)==1
mesh=exported[0];mesh.data.calc_loop_triangles()
assert len(mesh.data.loop_triangles)==triangles
assert abs(mesh.dimensions.z-1.8)<.005
assert mesh.data.uv_layers and mesh.data.materials
armatures=[o for o in bpy.context.scene.objects if o.type=='ARMATURE']
assert len(armatures)==1 and len(armatures[0].data.bones)==len(skeleton())
assert mesh.vertex_groups and mesh.find_armature()==armatures[0]
report['fbxRoundtrip']='PASS'
(REVIEW/'report.json').write_text(json.dumps(report,indent=2),encoding='utf8')
(ASSET/'model-report.json').write_text(json.dumps(report,indent=2),encoding='utf8')
print('PORT_GUARD_MODEL_PASS',json.dumps(report),flush=True)
