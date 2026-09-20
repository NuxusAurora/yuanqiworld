"""Evaluated gait checks, independent of authored angle constants."""
import sys
import math
from pathlib import Path
import bpy
sys.path.insert(0, str(Path(__file__).resolve().parent))
from build_zero_v04_game_character import _rig
from zero_articulation import actions


def check_run(rig):
    for name in ('Run', 'ArmedRun'):
        assert name in bpy.data.actions, 'Missing independent running clip: '+name
        rig.animation_data.action = bpy.data.actions[name]
        def sample(phase):
            frame = 1 + phase * 23
            bpy.context.scene.frame_set(int(frame), subframe=frame % 1)
            return {b.name: b.matrix.copy() for b in rig.pose.bones}
        samples = [sample(i/48) for i in range(48)]
        for phase in (0, .25, .5, .75):
            sample(phase)
            for side in (('L',) if name == 'ArmedRun' else ('L', 'R')):
                hand = rig.pose.bones['Hand.'+side]
                finger = rig.pose.bones['Index.01.'+side]
                wrist_twist = math.degrees(hand.matrix_basis.to_quaternion().angle)
                finger_curl = math.degrees(finger.matrix_basis.to_quaternion().angle)
                assert wrist_twist < 25, (name, side, 'free wrist flips upward', wrist_twist)
                assert finger_curl > 25, (name, side, 'free hand stays open', finger_curl)
        pelvis_pitch = []
        elbows = {'L': [], 'R': []}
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
                assert 75 < elbow_angle < 95, (name, side, 'elbow should stay near 85 degrees', elbow_angle)
        planted_toe_height = sample(.2)['Toe.L'].translation.z
        assert any(min(p['Toe.L'].translation.z,p['Toe.R'].translation.z) > planted_toe_height+.025
                   for p in samples), (name,'no two-foot flight')
        for side, offset in (('L',0),('R',.5)):
            feet=[sample((p+offset)%1)['Foot.'+side].translation for p in (.08,.18,.28)]
            slip=[v.y-p*1.8 for v,p in zip(feet,(.08,.18,.28))]
            assert max(slip)-min(slip)<.015, (name,side,'support slide')
            planted = sample((.18+offset)%1)['Foot.'+side].to_3x3().col[1]
            pushing = sample((.37+offset)%1)['Foot.'+side].to_3x3().col[1]
            toe_roll = math.degrees(planted.angle(pushing))
            assert toe_roll > 10, (name, side, 'missing toe push-off', toe_roll)
            toe_positions = [sample((p+offset)%1)['Toe.'+side].translation for p in (.31,.35,.39)]
            planted_toe = [v.y-1.8*p for v,p in zip(toe_positions,(.31,.35,.39))]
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
              ', '.join(f'{side} {min(values):.1f}-{max(values):.1f} deg' for side,values in elbows.items()),flush=True)


if __name__ == '__main__':
    bpy.ops.wm.read_factory_settings(use_empty=True)
    rig=_rig()
    actions(rig)
    from test_zero_walk import check_walk
    check_walk(rig)
    check_run(rig)
    print('ZERO_LOCOMOTION_TEST_PASS',flush=True)
