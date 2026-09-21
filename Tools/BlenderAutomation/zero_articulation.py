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
        elif name.startswith(('Z02_Glove_', 'Z02_Forearm_')):
            # Both sides of the soft wrist seam must share the same blend.
            # Rigid forearm skin meeting a rigid hand glove splits when aiming.
            # Armor still follows its owning bone in the branches below.
            w=pair('Hand.'+side,'Forearm.'+side,smooth((z-.91)/.04))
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
    """In-place 0.8m relaxed cycle: 60% support and low foot clearance.

    Authoring reference: SideFX Character Walk Cycle Workshop (four poses).
    The support interval moves at constant velocity, so game translation can
    cancel it. IK is baked here; no runtime constraints are exported.
    """
    p = phase % 1
    if p < .6:
        y = -.24 + .8*p
        pitch = -7*(1-smooth(p/.10)) if p < .10 else 12*smooth((p-.45)/.15)
        height = 0
    else:
        u = (p-.6)/.4
        y = .24 + .32*u - .8*smooth(u)
        pitch = 12 - 19*smooth(u)
        height = .045*math.sin(math.pi*u)**2
    rotation = Euler((math.radians(pitch),0,0)).to_matrix()
    pivot = Vector((0,.045,-.10)) if pitch < 0 else Vector((0,-.17,-.10))
    roll = pivot - rotation @ pivot
    return Vector((side*.153,y+roll.y,.13+height+roll.z)), rotation


def run_foot(phase, side):
    """Land beneath the hip, travel backward in support, then recover in flight."""
    p = phase % 1
    if p < .25:
        y = -.05 + 1.8*p
        height = 0
        pitch = 20*smooth((p-.15)/.10)
    else:
        u = (p-.25)/.75
        y = .40 + 1.35*u - 1.8*smooth(u)
        # Zero vertical speed at contact and takeoff; early heel recovery
        # followed by a longer lowering arc, rather than a late dangling foot.
        arc = u + .08*math.sin(math.pi*u)
        height = .32*math.sin(math.pi*arc)**2
        pitch = 20*(1-smooth(u/.22)) + 35*math.sin(math.pi*u)**2
    rotation = Euler((math.radians(pitch),0,0)).to_matrix()
    toe = Vector((0,-.17,-.10))
    roll = toe - rotation @ toe
    return Vector((side*.145,y+roll.y,.13+height+roll.z)), rotation


def solve_walk_leg(rig, side, target, foot_rotation):
    """Analytic two-bone solve with forward knee pole, baked to local keys."""
    thigh, shin, foot = (rig.pose.bones[n+'.'+side] for n in ('Leg','Shin','Foot'))
    hip = thigh.head.copy()
    direction = target-hip
    distance = direction.length
    axis = direction.normalized()
    upper, lower = thigh.bone.length, shin.bone.length
    assert abs(upper-lower) < distance < upper+lower, f'{rig.animation_data.action.name}/{side} target={target[:]} hip={hip[:]} distance={distance} reach={upper+lower}'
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


def solve_draw_arm(rig, amount, extraction):
    """Bake palm contact against the same shin-space holster used in Unity."""
    upper, lower, hand = (rig.pose.bones[n+'.R'] for n in ('Arm','Forearm','Hand'))
    shin, ankle = rig.pose.bones['Shin.R'], rig.pose.bones['Foot.R']
    # The sleeve is attached once in the bind pose, then follows Shin.R.
    # Recomputing outward from both moving shins changes the attachment point.
    rest = shin.bone
    up = (rest.head_local-ankle.bone.head_local).normalized()
    outward = rest.head_local-rig.data.bones['Shin.L'].head_local
    outward = (outward-up*outward.dot(up)).normalized()
    bind_point = (rest.head_local+ankle.bone.head_local)*.5+outward*.085+up*extraction
    holster = shin.matrix @ (rest.matrix_local.inverted() @ bind_point)
    rotation = hand.matrix.to_quaternion()
    palm_local = hand.bone.matrix_local.inverted() @ Vector((.351,-.025,.889))
    palm_offset = rotation @ palm_local
    current_palm = hand.head+palm_offset
    target = current_palm.lerp(holster,amount)-palm_offset
    shoulder = upper.head.copy()
    direction = target-shoulder
    a,b = upper.bone.length,lower.bone.length
    distance = min(direction.length,a+b-.001)
    axis = direction.normalized()
    target = shoulder+axis*distance
    along = (a*a-b*b+distance*distance)/(2*distance)
    pole = Vector((1,.25,0))
    bend = (pole-axis*pole.dot(axis)).normalized()
    elbow = shoulder+axis*along+bend*math.sqrt(max(0,a*a-along*along))
    for bone,head,tail in ((upper,shoulder,elbow),(lower,elbow,target)):
        rest = bone.bone.matrix_local.to_quaternion()
        q = (bone.bone.tail_local-bone.bone.head_local).rotation_difference(tail-head) @ rest
        bone.matrix = Matrix.LocRotScale(head,q,Vector((1,1,1)))
        bpy.context.view_layer.update()
    hand.matrix = Matrix.LocRotScale(target,rotation,Vector((1,1,1)))
    bpy.context.view_layer.update()


def actions(rig):
    """Author rotations in character axes, then convert to each bone's rest axes.

    Fully key every bone to prevent a previously sampled action leaking a pose.
    Negative world X raises the downward arm toward character forward (-Y).
    """
    arm_alignment = {}
    for side in ('L', 'R'):
        for segment in ('Arm', 'Forearm'):
            bone = rig.data.bones[segment+'.'+side]
            direction = bone.tail_local-bone.head_local
            arm_alignment[segment+'.'+side] = Euler((0, math.atan2(direction.x, -direction.z), 0)).to_matrix()
    for name in ('Idle','Walk','ArmedIdle','ArmedWalk','Run','ArmedRun','Charge','GunDraw','Fire','DoubleBlade','Hit','Defeat'):
        action=bpy.data.actions.new(name); rig.animation_data_create(); rig.animation_data.action=action
        action.use_fake_user=True
        walking=name.endswith('Walk')
        running=name.endswith('Run')
        moving=walking or running
        # Bake at 96 Hz for smooth knees and contact arcs, including the seam.
        frames=[1+i/4 for i in range(93)] if moving or name=='GunDraw' else (1,4,7,10,13,16,19,22,24)
        for frame in frames:
            phase=(frame-1)/23*math.tau; stride=math.sin(phase); lift=math.sin(phase)**2
            armed=name not in ('Idle','Walk','Run')
            pose={}; root=(0,0,0 if moving else .003*(1-math.cos(phase)))
            for side,s in (('L',-1),('R',1)):
                swing=s*stride
                arm_swing=s*math.cos(phase-.18)
                pose['Arm.'+side]=(-14*arm_swing-2 if walking else -2,0,0)
                pose['Forearm.'+side]=(-7-4*math.sin(phase-.5)*s if walking else -5-4*max(0,swing),0,0)
                # Turn palm inward from the source's forward-facing open palm.
                pose['Hand.'+side]=(0,0,-s*75)
                for finger in (*FINGERS,'Thumb'):
                    for j in range(1,4): pose[f'{finger}.{j:02}.{side}']=(-7 if finger!='Thumb' else -3,0,0)
            pose['Chest']=(0,0,1.5*stride if walking else .4*stride)
            if walking:
                pose['Pelvis']=(1,1.5*math.sin(phase),2*math.cos(phase))
                pose['Spine']=(0,-math.sin(phase),-1.5*math.cos(phase))
                pose['Chest']=(-1,-.5*math.sin(phase),-2*math.cos(phase-.25))
                pose['Neck']=(1,0,math.cos(phase-.15))
            if armed:
                pose['Arm.R']=(-4-12*math.cos(phase-.18) if walking else -10,0,0)
                pose['Forearm.R']=(-9-4*math.sin(phase-.5) if walking else -19,0,0)
                pose['Hand.R']=(0,0,-85)
                for finger in (*FINGERS,'Thumb'):
                    for j in range(1,4):
                        curl=(34,62,48)[j-1] if finger!='Index' else (12,20,25)[j-1]
                        if finger=='Thumb': curl=(20,30,22)[j-1]
                        pose[f'{finger}.{j:02}.R']=(-curl,0,0)
            if running:
                # Yield at load and roll forward into push-off twice per stride.
                # Counter-motion in the lumbar spine keeps the chest steady
                # while the hip sockets actually carry the leg roots with them.
                hip_pitch = 3*math.sin(2*phase-.65)
                pose['Pelvis']=(10+hip_pitch,2*math.sin(phase),4*math.cos(phase))
                pose['Spine']=(5-.65*hip_pitch,-math.sin(phase),-3*math.cos(phase))
                pose['Chest']=(3,-math.sin(phase),-5*math.cos(phase-.2))
                pose['Neck']=(-8,0,2*math.cos(phase))
                # The IK foot reaches its rear extreme near 1/3 cycle. Advance
                # the arm cycle so the same-side wrist leads at that time.
                arm_phase = phase + 1.3
                for side,s in (('L',-1),('R',1)):
                    rear_swing = max(0,-s*math.cos(arm_phase-.3))
                    pose['Arm.'+side]=(-8-22*s*math.cos(arm_phase-.3)+9*rear_swing,0,0)
                    pose['Forearm.'+side]=(-91-3*s*math.sin(arm_phase-.5),0,0)
                    # Roll the source's forward-facing palm inward. With a bent
                    # elbow, leaving this roll near zero points the palm upward.
                    pose['Hand.'+side]=(0,0,-s*85)
                    if not armed or side == 'L':
                        for finger in (*FINGERS,'Thumb'):
                            curl=(42,58,42) if finger!='Thumb' else (20,32,22)
                            for j in range(1,4):
                                pose[f'{finger}.{j:02}.{side}']=(-curl[j-1],0,0)
                if armed:
                    # Swing the pistol arm opposite the leading leg, with
                    # less travel than the free arm and a flexed elbow.
                    pose['Arm.R']=(-15-10*math.cos(arm_phase-.3)+6*max(0,-math.cos(arm_phase-.3)),0,0)
                    pose['Forearm.R']=(-91+2*math.cos(arm_phase-.3)-2*math.sin(arm_phase-.5),0,0)
            if name=='Charge':
                amount=math.sin((frame-1)/23*math.pi)
                pose['Arm.L']=(-24*amount,0,0); pose['Forearm.L']=(-45*amount,0,0)
                pose['Chest']=(-3*amount,0,0)
            if name=='GunDraw':
                reach=smooth((frame-1)/8)
                recover=smooth((frame-11)/12)
                amount=reach*(1-recover)
                root=(0,-.40*amount,0)
                pose['Pelvis']=(32*amount,0,0)
                pose['Spine']=(22*amount,0,0)
                pose['Chest']=(15*amount,0,0)
                pose['Arm.R']=(-2*(1-reach)-35*recover,0,0)
                pose['Forearm.R']=(-5*(1-reach)-20*recover,0,0)
                pose['Hand.R']=(0,0,-85)
                pose['Leg.L']=(-65*amount,0,0)
                pose['Shin.L']=(110*amount,0,0)
                pose['Leg.R']=(-105*amount,0,0)
                pose['Shin.R']=(145*amount,0,0)
            if name=='Fire':
                recoil=max(0,1-abs(frame-4)/5)
                pose['Arm.R']=(-35,0,0); pose['Forearm.R']=(-20-8*recoil,0,0)
                pose['Hand.R']=(-3*recoil,0,-85)
                pose['Clavicle.R']=(-2*recoil,0,0)
                pose['Index.02.R']=(-38-12*recoil,0,0)
                pose['Chest']=(2*recoil,0,0)
            if name=='DoubleBlade':
                draw=smooth((frame-1)/8)
                for side,s in (('L',-1),('R',1)):
                    # Start with each hand reaching across the belt, then
                    # lift the opposite-side knife into a two-hand guard.
                    pose['Arm.'+side]=(-2-30*draw,s*55*(1-draw),s*5*draw)
                    pose['Forearm.'+side]=(-5-50*draw,0,0)
                    pose['Hand.'+side]=(0,0,-s*85)
                    for finger in (*FINGERS,'Thumb'):
                        curl=(40,60,45) if finger!='Thumb' else (20,32,22)
                        for j in range(1,4):
                            pose[f'{finger}.{j:02}.{side}']=(-curl[j-1],0,0)
                pose['Chest']=(2*draw,0,0)
            if name=='Hit': pose['Chest']=(8*math.sin((frame-1)/23*math.pi),0,5*math.sin((frame-1)/23*math.pi))
            if name=='Defeat':
                t=(frame-1)/23; pose['Root']=(0,80*t,0); root=(0,.10*t,-.55*t)
            for bone in rig.pose.bones:
                angles=pose.get(bone.name,(0,0,0))
                basis=bone.bone.matrix_local.to_3x3()
                rotation=Euler(tuple(math.radians(a) for a in angles),'XYZ').to_matrix()
                if moving or name in ('Idle', 'ArmedIdle'):
                    # Remove the sculpt's A-pose before forward/backward swing.
                    # Cancel the parent's alignment at each following joint so
                    # elbow flexion stays in the shoulder's sagittal plane and
                    # the established palm/grip orientation remains unchanged.
                    side = bone.name[-1]
                    if bone.name.startswith('Arm.'):
                        rotation = rotation @ arm_alignment[bone.name]
                    elif bone.name.startswith('Forearm.'):
                        rotation = arm_alignment['Arm.'+side].inverted() @ rotation @ arm_alignment[bone.name]
                    elif bone.name.startswith('Hand.'):
                        rotation = arm_alignment['Forearm.'+side].inverted() @ rotation
                bone.rotation_euler=(basis.inverted()@rotation@basis).to_euler('XYZ')
                bone.location=root if bone.name=='Root' else (0,0,0)
                if moving and bone.name=='Pelvis':
                    # Pose location is in bone rest axes, not character axes.
                    displacement = (-.012*math.sin(phase),0,-.03-.012*math.cos(2*phase-.55)) if walking else (-.012*math.sin(phase),0,-.085+.025*math.cos(2*phase+.6))
                    bone.location=basis.inverted()@Vector(displacement)
            if moving:
                bpy.context.view_layer.update()
                for side,s,offset in (('L',-1,0),('R',1,.5)):
                    target,rotation=(run_foot if running else walk_foot)((frame-1)/23+offset,s)
                    solve_walk_leg(rig,side,target,rotation)
            if name=='GunDraw':
                bpy.context.view_layer.update()
                # Keep the supporting boot planted; only bring the holstered
                # boot slightly forward/up instead of folding both feet in air.
                for side,s in (('L',-1),('R',1)):
                    target=Vector((s*.153,-.18*amount if side=='R' else 0,.13+.10*amount if side=='R' else .13))
                    solve_walk_leg(rig,side,target,Matrix.Identity(3))
                contact=smooth((frame-1)/8)*(1-smooth((frame-11)/8))
                solve_draw_arm(rig,contact,.12*smooth((frame-9)/5))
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
