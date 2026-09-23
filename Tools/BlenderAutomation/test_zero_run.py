"""Evaluated gait checks, independent of authored angle constants."""
import sys
import math
from pathlib import Path
import bpy
from mathutils import Vector
sys.path.insert(0, str(Path(__file__).resolve().parent))
from build_zero_v04_game_character import _rig
from zero_articulation import actions, run_foot


def check_contact_velocity():
    epsilon = .0001
    contact = run_foot(0, 1)[0]
    before = (contact-run_foot(1-epsilon, 1)[0])/epsilon
    after = (run_foot(epsilon, 1)[0]-contact)/epsilon
    assert (before-after).length < .03, ('landing velocity discontinuity', before[:], after[:])


def check_run(rig):
    check_contact_velocity()
    check_arm_alignment(rig)
    for name in ('Run', 'ArmedRun'):
        assert name in bpy.data.actions, 'Missing independent running clip: '+name
        rig.animation_data.action = bpy.data.actions[name]
        def sample(phase):
            frame = 1 + phase * 23
            bpy.context.scene.frame_set(int(frame), subframe=frame % 1)
            return {b.name: b.matrix.copy() for b in rig.pose.bones}
        samples = [sample(i/48) for i in range(48)]
        # Compare evaluated forward/backward limb travel, not local angle signs.
        # Same-side wrist and ankle must counter-swing over the full cycle.
        for side in ('L', 'R'):
            wrist = [(p['Hand.'+side].translation-p['Arm.'+side].translation).y for p in samples]
            foot = [(p['Foot.'+side].translation-p['Leg.'+side].translation).y for p in samples]
            a = [v-sum(wrist)/len(wrist) for v in wrist]
            b = [v-sum(foot)/len(foot) for v in foot]
            correlation = sum(x*y for x,y in zip(a,b))/math.sqrt(sum(x*x for x in a)*sum(y*y for y in b))
            print(f'{name}/{side} same-side wrist/ankle correlation {correlation:.3f}', flush=True)
            assert correlation < -.65, (name, side, 'same-side limbs must counter-swing', correlation)
        pose_errors = []
        for side, offset in (('L', 0), ('R', .5)):
            contact = sample(offset)
            landing_offset = contact['Foot.'+side].translation.y-contact['Leg.'+side].translation.y
            if abs(landing_offset) >= .12:
                pose_errors.append(f'{name}/{side}: landing foot ahead of hip by {-landing_offset:.3f} m')
        for phase in (0, .25, .5, .75):
            sample(phase)
            for side, sign in (('L', -1), ('R', 1)):
                hand = rig.pose.bones['Hand.'+side]
                index = rig.pose.bones['Index.01.'+side].head
                little = rig.pose.bones['Little.01.'+side].head
                thumb_edge = (index-little).normalized()
                palm_length = (index+little)*.5-hand.head
                palm_normal = palm_length.cross(thumb_edge).normalized()*sign
                inward = palm_normal.dot(Vector((-sign, 0, 0)))
                if inward < .7 or abs(palm_normal.z) > .4 or thumb_edge.z < .7:
                    pose_errors.append(f'{name}/{side}/{phase}: palm inward={inward:.3f}, '
                                       f'palm up={palm_normal.z:.3f}, thumb up={thumb_edge.z:.3f}')
        assert not pose_errors, '\n'.join(pose_errors)
        pelvis_pitch = []
        elbows = {'L': [], 'R': []}
        rear_elbow_reach = {'L': [], 'R': []}
        for pose in samples:
            axis = pose['Pelvis'].to_3x3().col[1]
            pelvis_pitch.append(math.degrees(math.atan2(-axis.y, axis.z)))
        assert max(pelvis_pitch)-min(pelvis_pitch) > 4, (name, 'pelvis pitch locked', pelvis_pitch)
        assert 4 < min(pelvis_pitch) < max(pelvis_pitch) < 16, (name, 'pelvis tilt excessive')
        for pose in samples:
            torso = pose['Neck'].translation-pose['Pelvis'].translation
            lean = math.degrees(math.atan2(-torso.y, torso.z))
            assert 8 < lean < 25, (name, 'forward lean', lean)
            for side in ('L', 'R'):
                shoulder = pose['Arm.'+side].translation
                elbow = pose['Forearm.'+side].translation
                wrist = pose['Hand.'+side].translation
                elbow_angle = math.degrees((shoulder-elbow).angle(wrist-elbow))
                elbows[side].append(elbow_angle)
                rear_elbow_reach[side].append(elbow.y-shoulder.y)
                assert 75 < elbow_angle < 95, (name, side, 'elbow should stay near 85 degrees', elbow_angle)
        minimum_rear_reach = .13 if name == 'Run' else .06
        for side, positions in rear_elbow_reach.items():
            assert max(positions) > minimum_rear_reach, (
                name, side, 'elbow needs more backward reach', max(positions))
        planted_toe_height = sample(.2)['Toe.L'].translation.z
        assert any(min(p['Toe.L'].translation.z,p['Toe.R'].translation.z) > planted_toe_height+.025
                   for p in samples), (name,'no two-foot flight')
        for side, offset in (('L',0),('R',.5)):
            feet=[sample((p+offset)%1)['Foot.'+side].translation for p in (.03,.08,.13)]
            slip=[v.y-p*1.8 for v,p in zip(feet,(.03,.08,.13))]
            assert max(slip)-min(slip)<.015, (name,side,'support slide')
            planted = sample((.10+offset)%1)['Foot.'+side].to_3x3().col[1]
            pushing = sample((.24+offset)%1)['Foot.'+side].to_3x3().col[1]
            toe_roll = math.degrees(planted.angle(pushing))
            assert toe_roll > 10, (name, side, 'missing toe push-off', toe_roll)
            recovering = sample((.625+offset)%1)['Foot.'+side].to_3x3().col[1]
            recovery_roll = math.degrees(planted.angle(recovering))
            assert 20 < recovery_roll < 45, (name, side,
                'recovery foot must release the ankle instead of staying horizontal', recovery_roll)
            toe_positions = [sample((p+offset)%1)['Toe.'+side].translation for p in (.17,.21,.24)]
            planted_toe = [v.y-1.8*p for v,p in zip(toe_positions,(.17,.21,.24))]
            assert max(planted_toe)-min(planted_toe) < .025, (
                name, side, 'toe slides during push-off', planted_toe)
        if name == 'ArmedRun':
            right = [p['Hand.R'].translation for p in samples]
            left = [p['Hand.L'].translation for p in samples]
            right_sweep = max(p.y for p in right)-min(p.y for p in right)
            left_sweep = max(p.y for p in left)-min(p.y for p in left)
            assert .10 < right_sweep < .22 and left_sweep > right_sweep*1.25, (
                name, 'gun hand needs a smaller but visible counter-swing', right_sweep, left_sweep)
        start,end=sample(0),sample(1)
        for bone in start:
            assert (start[bone].translation-end[bone].translation).length<.001, (name,bone,'loop')
        print(name+' lean, flight, support, loop PASS; elbows '+
              ', '.join(f'{side} {min(values):.1f}-{max(values):.1f} deg, rear {max(rear_elbow_reach[side]):.3f} m'
                        for side,values in elbows.items()),flush=True)


def check_arm_alignment(rig):
    for name in ('Idle', 'ArmedIdle', 'Walk', 'ArmedWalk', 'Run', 'ArmedRun'):
        rig.animation_data.action = bpy.data.actions[name]
        offsets = []
        for frame in range(1, 25):
            bpy.context.scene.frame_set(frame)
            chest_inverse = rig.pose.bones['Chest'].matrix.inverted()
            for side in ('L', 'R'):
                shoulder, elbow, wrist = [chest_inverse @ rig.pose.bones[n+'.'+side].head
                                          for n in ('Arm', 'Forearm', 'Hand')]
                sign = -1 if side == 'L' else 1
                offsets.append(sign*(elbow.x-shoulder.x))
                if name not in ('Walk', 'ArmedWalk'):
                    assert abs(wrist.x-shoulder.x) < .015, (name, 'arms splay away from shoulder plane')
        if name in ('Walk', 'ArmedWalk'):
            assert .025 < min(offsets) and max(offsets) < .07, (name, 'shoulder clearance', min(offsets), max(offsets))
        else:
            assert max(abs(value) for value in offsets) < .015, (name, 'arm lateral offset', offsets)
        print(name+' arm lateral offset '+str(round(min(offsets), 5))+'-'+str(round(max(offsets), 5))+' m PASS', flush=True)


if __name__ == '__main__':
    check_contact_velocity()
    bpy.ops.wm.read_factory_settings(use_empty=True)
    rig=_rig()
    actions(rig)
    from test_zero_walk import check_walk
    check_walk(rig)
    check_run(rig)
    print('ZERO_LOCOMOTION_TEST_PASS',flush=True)
