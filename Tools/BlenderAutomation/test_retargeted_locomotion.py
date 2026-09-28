"""Check the baked game rig's visible gait, not the source clip's key values."""

import math
import sys
from pathlib import Path

import bpy
from mathutils import Vector


ROOT = Path(__file__).resolve().parents[2]
if str(Path(__file__).resolve().parent) not in sys.path:
    sys.path.insert(0, str(Path(__file__).resolve().parent))


def check_locomotion(rig):
    scene = bpy.context.scene

    def sample(name, phase):
        action = bpy.data.actions[name]
        rig.animation_data.action = action
        start, end = action.frame_range
        frame = start + phase * (end - start)
        scene.frame_set(math.floor(frame), subframe=frame % 1)
        return {bone.name: bone.matrix.copy() for bone in rig.pose.bones}

    for name in ('Walk', 'ArmedWalk', 'Run', 'ArmedRun'):
        samples = [sample(name, i / 40) for i in range(40)]
        first, last = sample(name, 0), sample(name, 1)
        for bone in ('Pelvis', 'Arm.L', 'Arm.R', 'Leg.L', 'Leg.R', 'Foot.L', 'Foot.R'):
            assert (first[bone].translation - last[bone].translation).length < .005, (
                name, bone, 'loop seam moves the joint')
            assert first[bone].to_quaternion().rotation_difference(last[bone].to_quaternion()).angle < .03, (
                name, bone, 'loop seam snaps the joint')
        half_cycle_errors = []
        for i, left in enumerate(samples):
            right = samples[(i + 20) % 40]
            left_ankle = left['Foot.L'].translation - left['Pelvis'].translation
            right_ankle = right['Foot.R'].translation - right['Pelvis'].translation
            half_cycle_errors.append((left_ankle - Vector((-right_ankle.x, right_ankle.y, right_ankle.z))).length)
        if 'Walk' in name:
            assert max(half_cycle_errors) < .10, (
                name, 'left and right steps have different lengths or timing', max(half_cycle_errors))
        # Sprint_Loop itself has asymmetric half-cycles (source ankle error
        # ~0.306m). Its fidelity is checked against the actual FBX below.

        for side, phase in (('L', 0), ('R', .5)):
            stance = sample(name, phase)
            forward = stance['Toe.' + side].translation - stance['Foot.' + side].translation
            heading = math.degrees(math.atan2(forward.x, -forward.y))
            assert abs(heading) < 15, (name, side, 'planted foot twists outward', heading)

        if name == 'Walk':
            for pose in samples:
                chest_x = pose['Chest'].translation.x
                for side, sign in (('L', -1), ('R', 1)):
                    hand_x = pose['Hand.' + side].translation.x - chest_x
                    assert sign * hand_x > .16, (
                        name, side, 'hand crosses or clips the torso', hand_x)
                    elbow_x = pose['Forearm.' + side].translation.x - pose['Arm.' + side].translation.x
                    assert sign * elbow_x > .025, (
                        name, side, 'upper arm hangs against the jacket', elbow_x)
        if name.startswith('Armed'):
            # The source pistol pose brings both hands together in front;
            # lateral hand clearance only applies to freely swinging arms.
            for pose in samples:
                for side in ('L', 'R'):
                    clearance = pose['Chest'].translation.y - pose['Hand.' + side].translation.y
                    assert clearance > .10, (name, side, 'pistol hand clips torso', clearance)

    for pose in (sample('ArmedIdle', i / 20) for i in range(20)):
        chest_x = pose['Chest'].translation.x
        assert pose['Hand.L'].translation.x - chest_x < -.16, 'idle left hand crosses the chest'

    from test_source_locomotion import check_source_locomotion
    check_source_locomotion(rig)
    print('RETARGETED_LOCOMOTION_PASS', flush=True)


if __name__ == '__main__':
    args = sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else []
    blend = Path(args[0]) if args else ROOT / 'Blender/Characters/ZeroV04Game.blend'
    bpy.ops.wm.open_mainfile(filepath=str(blend.resolve()))
    check_locomotion(bpy.data.objects['ZeroV04Rig'])
