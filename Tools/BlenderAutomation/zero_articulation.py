"""Anatomical rig, blended joint weights and weapon-specific poses for Zero."""
import math
import re
import bpy
from mathutils import Vector, Euler, Matrix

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
        side=name[-1]
        bones[name]=((x,.055,1.30),(x,.10,1.10),'Chest')
        bones['CapeMid.'+side]=((x,.10,1.10),(x,.15,.87),name)
        bones['CapeTip.'+side]=((x,.15,.87),(x,.21,.54),'CapeMid.'+side)
    return bones


def smooth(value):
    t=max(0,min(1,value))
    return t*t*(3-2*t)


def lengthen_cloak(obj):
    """Extend the game cloak and its bound edges; keep the source sculpt intact."""
    if 'Cape' not in obj.name:
        return
    inverse=obj.matrix_world.inverted()
    for vertex in obj.data.vertices:
        p=obj.matrix_world@vertex.co
        lower=max(0,1.28-p.z)
        p.z-=.48*lower
        p.x*=1+.15*smooth(lower/.45)
        p.y+=.07*smooth(lower/.45)
        vertex.co=inverse@p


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
        elif 'Cape' in name:
            collar=smooth((z-1.24)/.10)
            middle=smooth((1.18-z)/.22)
            tip=smooth((.92-z)/.25)
            lateral=smooth(abs(p.x)/.24)
            w={'Chest':collar}
            for section,amount in (('Cape',1-middle),('CapeMid',middle*(1-tip)),('CapeTip',middle*tip)):
                for lane,weight in (('C',1-lateral),('L' if p.x<0 else 'R',lateral)):
                    w[section+'.'+lane]=(1-collar)*amount*weight
        elif 'BackHarness' in name:
            w={'Chest':1}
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


def walk_foot(phase, side):
    """In-place 1.2m cycle: 60% support, heel roll, toe-off, then clearance.

    Authoring reference: SideFX Character Walk Cycle Workshop (four poses).
    The support interval moves at constant velocity, so game translation can
    cancel it. IK is baked here; no runtime constraints are exported.
    """
    p = phase % 1
    if p < .6:
        y = -.36 + 1.2*p
        pitch = -12*(1-smooth(p/.10)) if p < .10 else 22*smooth((p-.45)/.15)
        height = 0
    else:
        u = (p-.6)/.4
        y = .36 + .48*u - 1.2*smooth(u)
        pitch = 22 - 34*smooth(u)
        height = .11*math.sin(math.pi*u)**2
    rotation = Euler((math.radians(pitch),0,0)).to_matrix()
    pivot = Vector((0,.045,-.10)) if pitch < 0 else Vector((0,-.17,-.10))
    roll = pivot - rotation @ pivot
    return Vector((side*.153,y+roll.y,.13+height+roll.z)), rotation


def solve_walk_leg(rig, side, target, foot_rotation):
    """Analytic two-bone solve with forward knee pole, baked to local keys."""
    thigh, shin, foot = (rig.pose.bones[n+'.'+side] for n in ('Leg','Shin','Foot'))
    hip = thigh.head.copy()
    direction = target-hip
    distance = direction.length
    axis = direction.normalized()
    upper, lower = thigh.bone.length, shin.bone.length
    assert abs(upper-lower) < distance < upper+lower, 'Walk target exceeds leg reach'
    along = (upper*upper-lower*lower+distance*distance)/(2*distance)
    pole = Vector((0,-1,0))
    bend = (pole-axis*pole.dot(axis)).normalized()
    knee = hip+axis*along+bend*math.sqrt(max(0,upper*upper-along*along))
    for bone, head, tail in ((thigh,hip,knee),(shin,knee,target)):
        rest = bone.bone.matrix_local.to_quaternion()
        rotation = (bone.bone.tail_local-bone.bone.head_local).rotation_difference(tail-head) @ rest
        bone.matrix = Matrix.LocRotScale(head,rotation,Vector((1,1,1)))
        bpy.context.view_layer.update()
    foot.matrix = Matrix.LocRotScale(target,(foot_rotation @ foot.bone.matrix_local.to_3x3()).to_quaternion(),Vector((1,1,1)))
    bpy.context.view_layer.update()


def actions(rig):
    """Author rotations in character axes, then convert to each bone's rest axes.

    Fully key every bone to prevent a previously sampled action leaking a pose.
    Negative world X raises the downward arm toward character forward (-Y).
    """
    for name in ('Idle','Walk','ArmedIdle','ArmedWalk','Charge','Fire','Hit','Defeat'):
        action=bpy.data.actions.new(name); rig.animation_data_create(); rig.animation_data.action=action
        action.use_fake_user=True
        walking=name.endswith('Walk')
        # Bake at 96 Hz for smooth knees and contact arcs, including the seam.
        frames=[1+i/4 for i in range(93)] if walking else (1,4,7,10,13,16,19,22,24)
        for frame in frames:
            phase=(frame-1)/23*math.tau; stride=math.sin(phase); lift=math.sin(phase)**2
            armed=name not in ('Idle','Walk'); walking=name.endswith('Walk')
            pose={}; root=(0,0,0 if walking else .003*(1-math.cos(phase)))
            for side,s in (('L',-1),('R',1)):
                swing=s*stride
                arm_swing=s*math.cos(phase-.18)
                pose['Arm.'+side]=(-27*arm_swing-2 if walking else -2,0,0)
                pose['Forearm.'+side]=(-10-8*math.sin(phase-.5)*s if walking else -5-4*max(0,swing),0,0)
                # Turn palm inward from the source's forward-facing open palm.
                pose['Hand.'+side]=(0,0,-s*75)
                for finger in (*FINGERS,'Thumb'):
                    for j in range(1,4): pose[f'{finger}.{j:02}.{side}']=(-7 if finger!='Thumb' else -3,0,0)
            pose['Chest']=(0,0,1.5*stride if walking else .4*stride)
            for side in ('L','C','R'): pose['Cape.'+side]=(2*stride if walking else .5*stride,0,0)
            if walking:
                pose['Pelvis']=(1,2*math.sin(phase),3*math.cos(phase))
                pose['Spine']=(-2,-1.3*math.sin(phase),-2*math.cos(phase))
                pose['Chest']=(-1,-.7*math.sin(phase),-3*math.cos(phase-.15))
                pose['Neck']=(1,0,math.cos(phase-.15))
                for i,side in enumerate(('L','C','R')):
                    wave=phase-.6-i*.25
                    pose['Cape.'+side]=(5+4*math.sin(wave),0,1.5*math.sin(wave))
                    pose['CapeMid.'+side]=(5+7*math.sin(wave-.45),0,2*math.sin(wave-.45))
                    pose['CapeTip.'+side]=(6+10*math.sin(wave-.95),0,3*math.sin(wave-.95))
            if armed:
                pose['Arm.R']=(-6-22*math.cos(phase-.18) if walking else -10,0,0)
                pose['Forearm.R']=(-12-7*math.sin(phase-.5) if walking else -19,0,0)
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
                if walking and bone.name=='Pelvis':
                    # Pose location is in bone rest axes, not character axes.
                    bone.location=basis.inverted()@Vector((-.018*math.sin(phase),0,-.062-.04*math.cos(2*phase-.55)))
            if walking:
                bpy.context.view_layer.update()
                for side,s,offset in (('L',-1,0),('R',1,.5)):
                    target,rotation=walk_foot((frame-1)/23+offset,s)
                    solve_walk_leg(rig,side,target,rotation)
            for bone in rig.pose.bones:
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
