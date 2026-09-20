"""Anatomical rig, blended joint weights and weapon-specific poses for Zero."""
import math
import re
import bpy
from mathutils import Vector, Euler

FINGERS = ('Index', 'Middle', 'Ring', 'Little')


def skeleton():
    bones = {
        'Root': ((0, 0, 0), (0, 0, .2), None),
        'Pelvis': ((0, 0, .86), (0, 0, .98), 'Root'),
        'Spine': ((0, 0, .98), (0, 0, 1.17), 'Pelvis'),
        'Chest': ((0, 0, 1.17), (0, 0, 1.39), 'Spine'),
        'Neck': ((0, 0, 1.39), (0, 0, 1.475), 'Chest'),
        'Head': ((0, 0, 1.475), (0, 0, 1.68), 'Neck'),
    }
    for side, s in (('L', -1), ('R', 1)):
        def add(name, a, b, parent):
            bones[name+'.'+side] = (a, b, parent if parent in bones else parent+'.'+side)
        shoulder=(s*.215,0,1.31); elbow=(s*.291,-.008,1.105); wrist=(s*.346,-.025,.929)
        add('Clavicle',(s*.06,0,1.32),shoulder,'Chest')
        add('Arm',shoulder,elbow,'Clavicle')
        add('Forearm',elbow,wrist,'Arm')
        add('Hand',wrist,(s*.351,-.025,.85),'Forearm')
        add('Leg',(s*.12,0,.88),(s*.145,-.015,.51),'Pelvis')
        add('Shin',(s*.145,-.015,.51),(s*.153,0,.13),'Leg')
        add('Foot',(s*.153,0,.13),(s*.153,-.13,.07),'Shin')
        add('Toe',(s*.153,-.13,.07),(s*.153,-.21,.06),'Foot')
        for i, finger in enumerate(FINGERS):
            length=(.051,.063,.060,.048)[i]; x=s*(.371-i*.016)
            for j in range(3):
                a=(x,-.020,.85-length*j/3); b=(x,-.020,.85-length*(j+1)/3)
                add(f'{finger}.{j+1:02}',a,b,'Hand' if j==0 else f'{finger}.{j:02}')
        for j in range(3):
            add(f'Thumb.{j+1:02}',(s*(.379+j*.004),-.024,.884-j*.014),
                (s*(.383+j*.004),-.024,.870-j*.014),'Hand' if j==0 else f'Thumb.{j:02}')
    for name,x in (('Cape.L',-.18),('Cape.C',0),('Cape.R',.18)):
        bones[name]=((x,.055,1.30),(x,.09,.93),'Chest')
    return bones


def smooth(value):
    t=max(0,min(1,value))
    return t*t*(3-2*t)


def weights(obj, rig, fallback):
    """Smooth cloth across joints; keep plates rigid and fingers articulated."""
    name=obj.name
    side='L' if re.search(r'_L(?:\d|_|$)',name) else 'R'
    def pair(a,b,t):
        return {a:1-t,b:t}
    finger=None
    for pattern in (r'Z02_Finger_([LR])(\d)',r'Z06_Nail_([LR])_(\d)',r'Z06_Finger_Crease_([LR])_(\d)'):
        match=re.match(pattern,name)
        if match: side=match[1]; finger=int(match[2]); break
    groups={}
    for v in obj.data.vertices:
        p=obj.matrix_world@v.co; z=p.z
        w={fallback:1}
        if finger is not None or 'Z02_Thumb_' in name:
            f=FINGERS[finger] if finger is not None else 'Thumb'
            length=(.051,.063,.060,.048)[finger] if finger is not None else .042
            top=.85 if finger is not None else .884
            t=max(0,min(2,(top-z)/length*3-.35)); j=min(1,int(t))
            w=pair(f'{f}.{j+1:02}.{side}',f'{f}.{j+2:02}.{side}',smooth(t-j))
        elif any(t in name for t in ('Glove','Knuckle','Nail')):
            w={'Hand.'+side:1}
        elif fallback.startswith('Arm.'):
            side=fallback[-1]
            if 'Sleeve' in name:
                w=pair('Forearm.'+side,'Arm.'+side,smooth((z-1.065)/.085))
            else:
                w={'Forearm.'+side:1}
        elif fallback.startswith('Leg.'):
            side=fallback[-1]
            if 'Trousers' in name or 'Seam' in name:
                w=pair('Shin.'+side,'Leg.'+side,smooth((z-.46)/.10))
            elif any(t in name for t in ('Sole','Toe','Tread')):
                w={'Foot.'+side:1}
            elif 'Boot' in name:
                w=pair('Foot.'+side,'Shin.'+side,smooth((z-.12)/.12))
            else:
                w={'Shin.'+side if z<.55 else 'Leg.'+side:1}
        elif any(t in name for t in ('Cape','BackHarness')):
            bone='Cape.L' if p.x<-.08 else 'Cape.R' if p.x>.08 else 'Cape.C'
            w=pair(bone,'Chest',smooth((z-1.24)/.10))
        elif fallback=='Spine':
            if 'Neck' in name: w={'Neck':1}
            elif z<1.08: w=pair('Pelvis','Spine',smooth((z-.96)/.12))
            else: w=pair('Spine','Chest',smooth((z-1.09)/.18))
        for bone,weight in w.items():
            if weight<=.00001: continue
            if bone not in groups: groups[bone]=obj.vertex_groups.new(name=bone)
            groups[bone].add([v.index],weight,'REPLACE')
    world=obj.matrix_world.copy(); obj.parent=rig; obj.matrix_world=world
    mod=obj.modifiers.new('Articulated skin','ARMATURE'); mod.object=rig


def actions(rig):
    """Author rotations in character axes, then convert to each bone's rest axes.

    Fully key every bone to prevent a previously sampled action leaking a pose.
    Negative world X raises the downward arm toward character forward (-Y).
    """
    for name in ('Idle','Walk','ArmedIdle','ArmedWalk','Charge','Fire','Hit','Defeat'):
        action=bpy.data.actions.new(name); rig.animation_data_create(); rig.animation_data.action=action
        action.use_fake_user=True
        for frame in (1,4,7,10,13,16,19,22,24):
            phase=(frame-1)/23*math.tau; stride=math.sin(phase); lift=math.sin(phase)**2
            armed=name not in ('Idle','Walk'); walking=name.endswith('Walk')
            pose={}; root=(0,0,.009*lift if walking else .003*(1-math.cos(phase)))
            for side,s in (('L',-1),('R',1)):
                swing=s*stride
                pose['Arm.'+side]=(-14*swing if walking else -2,0,0)
                pose['Forearm.'+side]=(-5-4*max(0,swing),0,0)
                # Turn palm inward from the source's forward-facing open palm.
                pose['Hand.'+side]=(0,0,-s*75)
                if walking:
                    pose['Leg.'+side]=(19*swing,0,0)
                    pose['Shin.'+side]=(25*max(0,-swing),0,0)
                    pose['Foot.'+side]=(-10*max(0,-swing),0,0)
                for finger in (*FINGERS,'Thumb'):
                    for j in range(1,4): pose[f'{finger}.{j:02}.{side}']=(-7 if finger!='Thumb' else -3,0,0)
            pose['Chest']=(0,0,1.5*stride if walking else .4*stride)
            for side in ('L','C','R'): pose['Cape.'+side]=(2*stride if walking else .5*stride,0,0)
            if armed:
                pose['Arm.R']=(-10-(2*stride if walking else 0),0,0)
                pose['Forearm.R']=(-19,0,0)
                pose['Hand.R']=(0,0,-12)
                for finger in (*FINGERS,'Thumb'):
                    for j in range(1,4):
                        curl=(34,62,48)[j-1] if finger!='Index' else (12,20,25)[j-1]
                        if finger=='Thumb': curl=(20,30,22)[j-1]
                        pose[f'{finger}.{j:02}.R']=(-curl,0,0)
            if name=='Charge':
                amount=math.sin((frame-1)/23*math.pi)
                pose['Arm.L']=(-24*amount,0,0); pose['Forearm.L']=(-45*amount,0,0)
                pose['Chest']=(-3*amount,0,0)
            if name=='Fire':
                recoil=max(0,1-abs(frame-4)/5)
                pose['Arm.R']=(-35,0,0); pose['Forearm.R']=(-20-8*recoil,0,0)
                pose['Hand.R']=(-3*recoil,0,0)
                pose['Clavicle.R']=(-2*recoil,0,0)
                pose['Index.02.R']=(-38-12*recoil,0,0)
                pose['Chest']=(2*recoil,0,0)
            if name=='Hit': pose['Chest']=(8*math.sin((frame-1)/23*math.pi),0,5*math.sin((frame-1)/23*math.pi))
            if name=='Defeat':
                t=(frame-1)/23; pose['Root']=(0,80*t,0); root=(0,.10*t,-.55*t)
            for bone in rig.pose.bones:
                angles=pose.get(bone.name,(0,0,0))
                basis=bone.bone.matrix_local.to_3x3()
                rotation=Euler(tuple(math.radians(a) for a in angles),'XYZ').to_matrix()
                bone.rotation_euler=(basis.inverted()@rotation@basis).to_euler('XYZ')
                bone.location=root if bone.name=='Root' else (0,0,0)
                bone.keyframe_insert('rotation_euler',frame=frame,group=bone.name)
                bone.keyframe_insert('location',frame=frame,group=bone.name)
            action.frame_start=1; action.frame_end=24
        for layer in action.layers:
            for strip in layer.strips:
                for bag in strip.channelbags:
                    for curve in bag.fcurves:
                        for key in curve.keyframe_points: key.interpolation='LINEAR'
    rig.animation_data.action=bpy.data.actions['Idle']
    bpy.context.scene.frame_set(1)
