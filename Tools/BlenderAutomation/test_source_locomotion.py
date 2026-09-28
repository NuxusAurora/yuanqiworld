"""Compare exported locomotion against the original downloaded FBX, frame by frame."""
import math
import sys
import statistics
from pathlib import Path
import bpy
from mathutils import Vector

ROOT = Path(__file__).resolve().parents[2]


def check_source_locomotion(target):
    # Explicit anatomical landmarks make this independent of the baker's
    # rotation transfer/calibration implementation.
    mapping = {'Pelvis': 'pelvis', 'Spine': 'spine_01', 'Chest': 'spine_03',
               'Neck': 'neck_01', 'Head': 'Head'}
    for side in ('L', 'R'):
        for ours, theirs in [('Clavicle','clavicle'), ('Arm','upperarm'),
                            ('Forearm','lowerarm'), ('Hand','hand'), ('Leg','thigh'),
                            ('Shin','calf'), ('Foot','foot'), ('Toe','ball')]:
            mapping[ours+'.'+side] = theirs+'_'+side.lower()
    objects = set(bpy.data.objects)
    actions = set(bpy.data.actions)
    fps = bpy.context.scene.render.fps
    bpy.ops.import_scene.fbx(filepath=str(ROOT/'Blender/ThirdParty/Quaternius/UAL1_Standard.fbx'))
    imported = set(bpy.data.objects)-objects
    source = next(o for o in imported if o.type == 'ARMATURE')
    imported_actions = set(bpy.data.actions)-actions
    bpy.context.scene.render.fps = fps
    max_angle = 0
    source_symmetry = {}
    try:
        for name, suffix in [('Walk','Walk_Loop'), ('Run','Sprint_Loop'),
                             ('JumpStart','Jump_Start'), ('JumpLoop','Jump_Loop'), ('JumpLand','Jump_Land')]:
            target.animation_data.action = bpy.data.actions[name]
            source.animation_data.action = next(a for a in imported_actions if a.name.endswith('|'+suffix))
            source_poses = []
            for frame in range(1, int(bpy.data.actions[name].frame_range[1])+1):
                bpy.context.scene.frame_set(frame)
                bpy.context.view_layer.update()
                for ours, theirs in mapping.items():
                    tb, sb = target.pose.bones[ours], source.pose.bones[theirs]
                    actual = target.matrix_world.to_3x3() @ (tb.tail-tb.head)
                    expected = source.matrix_world.to_3x3() @ (sb.tail-sb.head)
                    expected.y *= -1
                    angle = actual.angle(expected)
                    max_angle = max(max_angle, angle)
                    assert angle < .002, (name, frame, ours, 'source direction lost', angle)
                assert target.pose.bones['Root'].location.length < .0001, 'Root motion leaked into code-driven locomotion'
            if name.startswith('Jump'):
                print('SOURCE_JUMP_POSE_PASS', name, flush=True)
                continue
            # Diagnose natural source asymmetry rather than requiring a
            # downloaded sprint to match a procedural half-cycle mirror.
            for i in range(40):
                frame=1+i/40*(bpy.data.actions[name].frame_range[1]-1)
                bpy.context.scene.frame_set(math.floor(frame),subframe=frame%1)
                source_poses.append({s:(source.matrix_world @ source.pose.bones['foot_'+s].head)-(source.matrix_world @ source.pose.bones['pelvis'].head) for s in ('l','r')})
            source_symmetry[name]=max((p['l']-Vector((-source_poses[(i+20)%40]['r'].x,source_poses[(i+20)%40]['r'].y,source_poses[(i+20)%40]['r'].z))).length for i,p in enumerate(source_poses))
            feet=[]
            for i in range(81):
                frame=1+i/80*(bpy.data.actions[name].frame_range[1]-1)
                bpy.context.scene.frame_set(math.floor(frame),subframe=frame%1)
                feet.append({s:target.pose.bones['Foot.'+s].head.copy() for s in ('L','R')})
            strides=[]
            for side in ('L','R'):
                low=min(p[side].z for p in feet)
                for i in range(1,80):
                    stride=(feet[i+1][side].y-feet[i-1][side].y)*40
                    if feet[i][side].z<low+.035 and stride>0:
                        strides.append(stride)
            distance=statistics.median(strides)
            expected_distance=1.114 if name=='Walk' else 2.705
            assert abs(distance-expected_distance)<.025, (name,'recalibrate Unity cadence',distance)
            print('SOURCE_GAIT_STRIDE',name,distance,flush=True)
        print('SOURCE_LOCOMOTION_PASS max_direction_error_degrees=',math.degrees(max_angle),'source_half_cycle_errors=',source_symmetry,flush=True)
    finally:
        for obj in imported:
            bpy.data.objects.remove(obj,do_unlink=True)
        for action in imported_actions:
            bpy.data.actions.remove(action,do_unlink=True)


if __name__ == '__main__':
    args=sys.argv[sys.argv.index('--')+1:] if '--' in sys.argv else []
    blend=Path(args[0]) if args else ROOT/'Blender/Characters/ZeroV04Game.blend'
    bpy.ops.wm.open_mainfile(filepath=str(blend.resolve()))
    check_source_locomotion(bpy.data.objects['ZeroV04Rig'])
