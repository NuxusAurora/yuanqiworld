"""Verify continuous hands, aligned wrist motion, skinning and export round trips."""
import json
import hashlib
import math
from pathlib import Path
import bpy
import bmesh
import numpy as np
from mathutils import Matrix, Vector

ROOT=Path(__file__).resolve().parents[2]
ASSET=ROOT/'Blender/Characters/ZeroModular_v07'
report={}


def positions(obj,deps):
    evaluated=obj.evaluated_get(deps)
    mesh=evaluated.to_mesh()
    points=np.array([tuple(evaluated.matrix_world@v.co) for v in mesh.vertices])
    evaluated.to_mesh_clear()
    return points


bpy.ops.wm.open_mainfile(filepath=str(ASSET/'ZeroModular_v07.blend'))
rig=bpy.data.objects['ZeroV04Rig']
rig.animation_data.action=None
for b in rig.pose.bones:b.matrix_basis.identity()
bpy.context.view_layer.update()
meshes=[o for o in bpy.context.scene.objects if o.type=='MESH']
assert len(rig.data.bones)==52
for obj in meshes:
    assert obj.find_armature()==rig,obj.name
    for vertex in obj.data.vertices:
        assert all(math.isfinite(v) for v in vertex.co)
        assert abs(sum(g.weight for g in vertex.groups)-1)<.0001,(obj.name,vertex.index)
report['boundMeshCount']=len(meshes)
report['boneCount']=len(rig.data.bones)
neck=rig.data.bones['Neck'];head=rig.data.bones['Head']
assert .0599<neck.length<.0601,('Short neck rest length',neck.length)
assert (head.head_local-neck.tail_local).length<1e-6,'Head disconnected from shortened neck'
assert abs(head.length-.205)<1e-5,'Face/head bone length must be preserved'
report['neckProportions']={'neckLengthMeters':neck.length,'headPivot':list(head.head_local),
                           'headLengthMeters':head.length,'headMeshTop':max(v.co.z for v in bpy.data.objects['Zero07_head'].data.vertices)}
head_mesh=bpy.data.objects['Zero07_head']
if (ASSET/'Parts/lower_face/HunyuanSource/generation.json').exists():
    assert head_mesh.get('hunyuan_lower_face_version')==1,'Regenerated lower face not assembled'
    assembly=json.loads((ASSET/'Parts/lower_face/assembly.json').read_text(encoding='utf-8'))
    source=ASSET/'Parts/lower_face/HunyuanSource/textured_mesh.glb'
    assert assembly['sourceSha256']==hashlib.sha256(source.read_bytes()).hexdigest()
    assert assembly['generatedSurfaceMaxDeviationMeters']<1e-6
    bm=bmesh.new();bm.from_mesh(head_mesh.data)
    assert all(e.is_manifold for e in bm.edges),'Replacement opened the head'
    bm.free()
    report['hunyuanLowerFace']=assembly
jaw=[v for v in head_mesh.data.vertices if 1.443<v.co.z<1.470 and v.co.y<-.055 and abs(v.co.x)<.070]
assert len(jaw)>20,'No anatomical jaw sample'
for v in jaw:
    weights={head_mesh.vertex_groups[g.group].name:g.weight for g in v.groups}
    assert weights.get('Head',0)>.99999,('Jaw dragged by neck',v.index,weights)
report['jawSkinning']={'rigidJawVertices':len(jaw),'poses':[]}
bone=rig.pose.bones['Head'];pivot=bone.bone.head_local
for pitch,yaw in ((0,-65),(0,65),(-25,0),(25,0),(25,65)):
    offset=Matrix.Rotation(math.radians(yaw),4,'Z')@Matrix.Rotation(math.radians(pitch),4,'X')
    bone.matrix=Matrix.Translation(pivot)@offset@Matrix.Translation(-pivot)@bone.bone.matrix_local
    bpy.context.view_layer.update()
    points=positions(head_mesh,bpy.context.evaluated_depsgraph_get())
    transform=rig.matrix_world@bone.matrix@bone.bone.matrix_local.inverted()@rig.matrix_world.inverted()@head_mesh.matrix_world
    error=max((Vector(points[v.index])-transform@v.co).length for v in jaw)
    assert error<1e-5,('Jaw deformed instead of moving with skull',pitch,yaw,error)
    report['jawSkinning']['poses'].append({'pitch':pitch,'yaw':yaw,'maxRigidPositionErrorMeters':error})
    bone.matrix_basis.identity()
bpy.context.view_layer.update()
torso=bpy.data.objects['Zero07_torso']
regions=torso.data.attributes['SleeveRegion']
assert {v.value for v in regions.data}=={-1,0,1}
for v in torso.data.vertices:
    if regions.data[v.index].value==0:
        assert not any(torso.vertex_groups[g.group].name.startswith(('Arm.','Forearm.')) and g.weight>1e-6 for g in v.groups),v.index
assert any(m.name=='Zero07_SleeveLining' for m in torso.data.materials)
report['torsoSeparation']='PASS: independent left/body/right regions; body panels have no arm/forearm weights; capped dark lining'
report['bootCuffAlignment']=[]
pants=bpy.data.objects['Zero07_pants']
for side,sign in [('L',-1),('R',1)]:
    boot=bpy.data.objects['Zero07_boot_'+side]
    def cuff_center(obj):
        xs=[v.co.x for v in obj.data.vertices if abs(v.co.z-.27)<.01 and sign*v.co.x>0]
        assert xs,obj.name
        return (min(xs)+max(xs))*.5
    offset=abs(cuff_center(pants)-cuff_center(boot))
    assert offset<.008,(side,'Trouser/boot center mismatch',offset)
    sole=min(v.co.z for v in boot.data.vertices)
    assert abs(sole)<.001,(side,'Sole height',sole)
    report['bootCuffAlignment'].append({'side':side,'lateralOffsetMeters':offset,'soleHeightMeters':sole})
report['relaxedRestArms']=[]
for side in ('L','R'):
    upper=rig.data.bones['Arm.'+side];lower=rig.data.bones['Forearm.'+side]
    angles=[]
    for bone,limit in ((upper,15),(lower,13)):
        delta=bone.tail_local-bone.head_local
        angle=math.degrees(math.atan2(abs(delta.x),-delta.z))
        assert angle<limit,(bone.name,angle)
        angles.append(angle)
    report['relaxedRestArms'].append({'side':side,'upperOutwardDegrees':angles[0],'forearmOutwardDegrees':angles[1]})
hands=[o for o in meshes if o.name.startswith('Zero07_ContinuousHand_')]
assert len(hands)==2
report['continuousHands']=[]
hand_edges={}
for obj in hands:
    bm=bmesh.new();bm.from_mesh(obj.data)
    assert all(e.is_manifold for e in bm.edges),obj.name
    unseen=set(bm.verts);components=0
    while unseen:
        stack=[unseen.pop()];components+=1
        while stack:
            for edge in stack.pop().link_edges:
                for v in edge.verts:
                    if v in unseen:unseen.remove(v);stack.append(v)
    assert components==1,(obj.name,components)
    bm.free()
    indices=np.array([tuple(e.vertices) for e in obj.data.edges])
    hand_edges[obj.name]=indices
    report['continuousHands'].append({'name':obj.name,'connectedComponents':components,'closedManifold':True})
assert not any('Z02_Glove_' in o.name or 'Z02_Thumb_' in o.name for o in meshes)
report['poseChecks']=[]
report['wristAlignmentFrames']=0
report['idleArmClearance']={'minUpperOutwardDegrees':180.0,'maxUpperOutwardDegrees':0.0,'minWristOutsideShoulderMeters':1.0}
for action_name in ('Idle','Walk','Run','ArmedIdle','JumpStart','JumpLoop','JumpLand'):
    action=bpy.data.actions.get(action_name)
    assert action,action_name
    rig.animation_data.action=action
    if action.slots:rig.animation_data.action_slot=action.slots[0]
    for frame in range(int(action.frame_range[0]),int(action.frame_range[1])+1):
        bpy.context.scene.frame_set(frame);bpy.context.view_layer.update()
        for side in ('L','R'):
            arm=rig.pose.bones['Forearm.'+side];hand=rig.pose.bones['Hand.'+side]
            a=(arm.tail-arm.head).normalized();b=(hand.tail-hand.head).normalized()
            angle=math.degrees(a.angle(b))
            assert angle<.1,(action_name,frame,side,angle)
            assert (hand.head-arm.tail).length<.00001
            if action_name=='Idle':
                upper=rig.pose.bones['Arm.'+side];sign=-1 if side=='L' else 1
                delta=upper.tail-upper.head
                outward=math.degrees(math.atan2(sign*delta.x,-delta.z))
                clearance=sign*(hand.head.x-upper.head.x)
                assert 5<outward<13,(frame,side,'Idle upper arm inward or overextended',outward)
                assert .04<clearance<.09,(frame,side,'Idle wrist not clear of torso',clearance)
                result=report['idleArmClearance']
                result['minUpperOutwardDegrees']=min(result['minUpperOutwardDegrees'],outward)
                result['maxUpperOutwardDegrees']=max(result['maxUpperOutwardDegrees'],outward)
                result['minWristOutsideShoulderMeters']=min(result['minWristOutsideShoulderMeters'],clearance)
        report['wristAlignmentFrames']+=1
    maxextent=0
    for frame in (int(action.frame_range[0]),int(sum(action.frame_range)/2),int(action.frame_range[1])):
        bpy.context.scene.frame_set(frame);bpy.context.view_layer.update()
        deps=bpy.context.evaluated_depsgraph_get()
        evaluated={o.name:positions(o,deps) for o in meshes}
        points=np.concatenate(list(evaluated.values()))
        assert np.isfinite(points).all(),(action_name,frame)
        extent=points.max(axis=0)-points.min(axis=0)
        assert max(extent)<3,(action_name,frame,extent)
        maxextent=max(maxextent,float(max(extent)))
        for obj in hands:
            p=evaluated[obj.name];e=hand_edges[obj.name]
            longest=float(np.linalg.norm(p[e[:,0]]-p[e[:,1]],axis=1).max())
            assert longest<.012,(action_name,frame,obj.name,longest)
            report['maximumPosedHandEdgeMeters']=max(report.get('maximumPosedHandEdgeMeters',0),longest)
    report['poseChecks'].append({'action':action_name,'frames':3,'maxExtent':maxextent})

expected_count=len(meshes)
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=str(ASSET/'ZeroModular_v07.fbx'))
meshes=[o for o in bpy.context.scene.objects if o.type=='MESH']
rigs=[o for o in bpy.context.scene.objects if o.type=='ARMATURE']
assert len(rigs)==1
assert len(rigs[0].data.bones)==52
assert abs(rigs[0].data.bones['Neck'].length-.060)<1e-5,'FBX neck correction missing'
assert len(meshes)==expected_count,(len(meshes),expected_count)
assert all(o.find_armature()==rigs[0] for o in meshes)
for obj in meshes:
    assert obj.data.materials,obj.name
    for v in obj.data.vertices:
        assert v.groups,(obj.name,v.index)
report['fbxRoundtrip']='PASS: same bound mesh count, 52 bones, materials, vertex weights'
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.gltf(filepath=str(ASSET/'ZeroModular_v07.glb'))
rigs=[o for o in bpy.context.scene.objects if o.type=='ARMATURE']
assert len(rigs)==1 and len(rigs[0].data.bones)==52
assert abs(rigs[0].data.bones['Neck'].length-.060)<1e-5,'GLB neck correction missing'
custom_shapes={p.custom_shape for p in rigs[0].pose.bones if p.custom_shape}
meshes=[o for o in bpy.context.scene.objects if o.type=='MESH' and o not in custom_shapes]
report['glbImporterBoneDisplayHelpers']=[o.name for o in custom_shapes]
assert len(meshes)==expected_count,(len(meshes),expected_count,[o.name for o in meshes])
assert all(o.find_armature()==rigs[0] and o.data.materials for o in meshes)
assert all(v.groups for o in meshes for v in o.data.vertices)
report['glbRoundtrip']='PASS: same bound mesh count, 52 bones, materials, vertex weights'
report['scope']='Standalone bound Blender/FBX/GLB verification; Unity acceptance is recorded separately in WorkLogs'
report['status']='PASS'
(ASSET/'verification.json').write_text(json.dumps(report,indent=2),encoding='utf-8')
print('ZERO_MODULAR_VERIFY_PASS',json.dumps(report))
