"""Export v07 through the stable game FBX contract, preserving all action names."""
import json
import math
import shutil
from pathlib import Path
import bpy
from mathutils import Vector, Matrix

ROOT=Path(__file__).resolve().parents[2]
SOURCE=ROOT/'Blender/Characters/ZeroModular_v07'
GAME=ROOT/'Unity/Assets/Art/Characters'
weapon_actions=('Idle','ArmedIdle','ArmedWalk','ArmedRun','GunDraw','Fire')
# Preserve the established weapon-facing deformation in the imported source,
# while the new neutral hand remains aligned to its forearm.
bpy.ops.wm.open_mainfile(filepath=str(ROOT/'Blender/Characters/ZeroV04Game.blend'))
legacy=bpy.data.objects['ZeroV04Rig'];weapon_rotations={}
for name in weapon_actions:
    action=bpy.data.actions[name];legacy.animation_data.action=action
    if action.slots:legacy.animation_data.action_slot=action.slots[0]
    samples={}
    for frame in range(int(action.frame_range[0]),int(action.frame_range[1])+1):
        bpy.context.scene.frame_set(frame);bpy.context.view_layer.update()
        samples[frame]={side:legacy.pose.bones['Hand.'+side].matrix.to_quaternion() @
            legacy.data.bones['Hand.'+side].matrix_local.to_quaternion().inverted() for side in ('L','R')}
    weapon_rotations[name]=samples
bpy.ops.wm.open_mainfile(filepath=str(SOURCE/'ZeroModular_v07.blend'))
rig=bpy.data.objects['ZeroV04Rig']
existing={a.name for a in bpy.data.actions}
required={'Idle','Walk','Run','ArmedIdle','ArmedWalk','ArmedRun','Charge','GunDraw','Fire','Hit','Defeat','JumpStart','JumpLoop','JumpLand'}
with bpy.data.libraries.load(str(ROOT/'Blender/Characters/ZeroV04Game.blend'),link=False) as (src,dst):
    dst.actions=[n for n in src.actions if n in required and n not in existing]
for action in dst.actions:
    action.use_fake_user=True
    # Keep the body choreography and timing. Fit the added clips to the same
    # aligned hand rest frames and continuous fingers used by the v07 source.
    for layer in action.layers:
        for strip in layer.strips:
            for bag in strip.channelbags:
                for curve in bag.fcurves:
                    for side,sign in [('L',-1),('R',1)]:
                        value=None
                        if curve.data_path==f'pose.bones["Hand.{side}"].rotation_euler':
                            value=math.radians(sign*25) if curve.array_index==1 else 0
                        for finger in ('Index','Middle','Ring','Little','Thumb'):
                            for joint in range(1,4):
                                if curve.data_path!=f'pose.bones["{finger}.{joint:02}.{side}"].rotation_euler':continue
                                curls=(42,62,35) if finger!='Index' else (20,30,20)
                                if finger=='Thumb':curls=(22,28,15)
                                if action.name in ('Charge','Hit','Defeat'):curls=(12,18,10)
                                value=math.radians(-curls[joint-1]) if curve.array_index==0 else 0
                        if value is not None:
                            for key in curve.keyframe_points:
                                key.co.y=value;key.handle_left.y=value;key.handle_right.y=value
assert required.issubset({a.name for a in bpy.data.actions})
rig.animation_data.action=None
for b in rig.pose.bones:b.matrix_basis.identity()
bpy.context.view_layer.update()
socket=bpy.data.objects['WeaponSocket']
# Match the palm contact rather than the old world-Z point. Position sits on
# the palm side, near the proximal phalanges where the pistol grip is held.
hand=rig.data.bones['Hand.R']
center=hand.head_local.lerp(hand.tail_local,.70)
center.y-=.009
socket.matrix_world.translation=center
bpy.context.view_layer.update()
palm_local=rig.data.bones['Hand.R'].matrix_local.inverted()@center
def smooth(t):
    t=max(0,min(1,t));return t*t*(3-2*t)

def fit_draw_contact(amount,extraction):
    upper,lower,hand=(rig.pose.bones[n+'.R'] for n in ('Arm','Forearm','Hand'))
    shin=rig.pose.bones['Shin.R'];rest=shin.bone;ankle=rig.data.bones['Foot.R']
    up=(rest.head_local-ankle.head_local).normalized()
    outward=rest.head_local-rig.data.bones['Shin.L'].head_local
    outward=(outward-up*outward.dot(up)).normalized()
    contact=(rest.head_local+ankle.head_local)*.5+outward*.085+up*extraction
    contact=shin.matrix@(rest.matrix_local.inverted()@contact)
    rotation=hand.matrix.to_quaternion()
    target=(hand.head+rotation@palm_local).lerp(contact,amount)-rotation@palm_local
    shoulder=upper.head.copy();direction=target-shoulder
    a,b=upper.bone.length,lower.bone.length;distance=min(direction.length,a+b-.001)
    axis=direction.normalized();target=shoulder+axis*distance
    along=(a*a-b*b+distance*distance)/(2*distance)
    pole=Vector((1,.25,0));bend=(pole-axis*pole.dot(axis)).normalized()
    elbow=shoulder+axis*along+bend*math.sqrt(max(0,a*a-along*along))
    for bone,head,tail in ((upper,shoulder,elbow),(lower,elbow,target)):
        q=(bone.bone.tail_local-bone.bone.head_local).rotation_difference(tail-head)@bone.bone.matrix_local.to_quaternion()
        bone.matrix=Matrix.LocRotScale(head,q,Vector((1,1,1)));bpy.context.view_layer.update()
    hand.matrix=Matrix.LocRotScale(target,rotation,Vector((1,1,1)))
    bpy.context.view_layer.update()

for name,samples in weapon_rotations.items():
    action=bpy.data.actions[name];rig.animation_data.action=action
    if action.slots:rig.animation_data.action_slot=action.slots[0]
    for frame,rotations in samples.items():
        bpy.context.scene.frame_set(frame);bpy.context.view_layer.update()
        for side,delta in rotations.items():
            hand=rig.pose.bones['Hand.'+side]
            hand.matrix=Matrix.LocRotScale(hand.head,delta@hand.bone.matrix_local.to_quaternion(),Vector((1,1,1)))
            bpy.context.view_layer.update()
        if name=='GunDraw':
            t=1+(frame-1)*23/29
            fit_draw_contact(smooth((t-1)/8)*(1-smooth((t-11)/8)),.12*smooth((t-9)/5))
        for joint in ('Hand.L','Hand.R')+(('Arm.R','Forearm.R') if name=='GunDraw' else ()):
            rig.pose.bones[joint].keyframe_insert('rotation_euler',frame=frame,group=joint)
    for layer in action.layers:
        for strip in layer.strips:
            for bag in strip.channelbags:
                for curve in bag.fcurves:
                    for key in curve.keyframe_points:key.interpolation='LINEAR'
rig.animation_data.action=None
for bone in rig.pose.bones:bone.matrix_basis.identity()
bpy.context.view_layer.update()
face=bpy.data.objects.new('FaceForward',None)
bpy.context.scene.collection.objects.link(face)
face.location=rig.data.bones['Head'].head_local+Vector((0,-.080,.090))
bpy.context.view_layer.update()
face_world=face.matrix_world.copy()
face.parent=rig;face.parent_type='BONE';face.parent_bone='Head'
face.matrix_world=face_world
meshes=[]
for obj in list(bpy.context.scene.objects):
    if obj.type!='MESH':continue
    if obj.name.startswith('Zero07_BootHolster_'):
        bpy.data.objects.remove(obj,do_unlink=True)
        continue
    if obj.name.startswith('Zero07_Z02_'):
        obj.name=obj.name.removeprefix('Zero07_')
        if obj.name.endswith('_opposite'):
            obj.name=obj.name.removesuffix('_opposite').replace('Z02_','Z02_Second_',1)
    bpy.context.view_layer.objects.active=obj
    triangulate=obj.modifiers.new('Portable surface triangles','TRIANGULATE')
    bpy.ops.object.modifier_apply(modifier=triangulate.name)
    meshes.append(obj)
assert len(meshes)==25
texdir=GAME/'Textures/ZeroModular_v07';texdir.mkdir(parents=True,exist_ok=True)
for image in bpy.data.images:
    if image.name.startswith('Zero07_') and image.packed_file:
        source=SOURCE/'Textures'/(image.name.removeprefix('Zero07_')+'.png')
        if source.exists():
            dest=texdir/source.name;shutil.copy2(source,dest)
            image.filepath=str(dest)
bpy.context.scene.render.fps=30
bpy.ops.object.select_all(action='DESELECT')
for obj in [rig,socket,face,*meshes]:obj.select_set(True)
bpy.context.view_layer.objects.active=rig
out=SOURCE/'ZeroModular_v07_Game.blend'
bpy.ops.wm.save_as_mainfile(filepath=str(out))
bpy.ops.export_scene.fbx(filepath=str(GAME/'ZeroV04Game.fbx'),use_selection=True,
    object_types={'ARMATURE','MESH','EMPTY'},apply_unit_scale=True,apply_scale_options='FBX_SCALE_UNITS',
    axis_forward='-Z',axis_up='Y',add_leaf_bones=False,use_armature_deform_only=True,
    bake_anim=True,bake_anim_use_all_bones=True,bake_anim_use_all_actions=True,
    bake_anim_force_startend_keying=True,bake_anim_simplify_factor=0.0)
report={'source':'ZeroModular_v07.blend','gameFbx':'Unity/Assets/Art/Characters/ZeroV04Game.fbx',
        'meshes':len(meshes),'bones':len(rig.data.bones),'actions':sorted(required),
        'bootHolster':'Provided by existing runtime presentation','socketRestPosition':list(center),
        'neckLengthMeters':rig.data.bones['Neck'].length,'faceRestPosition':list(face_world.translation)}
(SOURCE/'game-export.json').write_text(json.dumps(report,indent=2),encoding='utf-8')
print('ZERO_V07_GAME_EXPORT',json.dumps(report))
