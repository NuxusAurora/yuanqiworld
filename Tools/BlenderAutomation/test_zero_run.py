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
        pelvis_pitch = []
        for pose in samples:
            axis = pose['Pelvis'].to_3x3().col[1]
            pelvis_pitch.append(math.degrees(math.atan2(-axis.y, axis.z)))
        assert max(pelvis_pitch)-min(pelvis_pitch) > 4, (name, 'pelvis pitch locked', pelvis_pitch)
        assert 4 < min(pelvis_pitch) < max(pelvis_pitch) < 16, (name, 'pelvis tilt excessive')
        for pose in samples:
            torso = pose['Neck'].translation-pose['Pelvis'].translation
            lean = math.degrees(math.atan2(-torso.y, torso.z))
            assert 8 < lean < 25, (name, 'forward lean', lean)
        assert any(min(p['Foot.L'].translation.z,p['Foot.R'].translation.z) > .17 for p in samples), (name,'no flight')
        for side, offset in (('L',0),('R',.5)):
            feet=[sample((p+offset)%1)['Foot.'+side].translation for p in (.08,.18,.28)]
            slip=[v.y-p*1.8 for v,p in zip(feet,(.08,.18,.28))]
            assert max(slip)-min(slip)<.015, (name,side,'support slide')
        start,end=sample(0),sample(1)
        for bone in start:
            assert (start[bone].translation-end[bone].translation).length<.001, (name,bone,'loop')
        print(name+' lean, flight, support, loop PASS',flush=True)


if __name__ == '__main__':
    bpy.ops.wm.read_factory_settings(use_empty=True)
    rig=_rig()
    actions(rig)
    from test_zero_walk import check_walk
    check_walk(rig)
    check_run(rig)
    print('ZERO_LOCOMOTION_TEST_PASS',flush=True)
