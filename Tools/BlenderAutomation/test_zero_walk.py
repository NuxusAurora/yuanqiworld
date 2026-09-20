"""Measure the evaluated rig: foot support, clearance, weight transfer and loop."""
import sys
from pathlib import Path
import bpy

sys.path.insert(0, str(Path(__file__).resolve().parent))
from build_zero_v04_game_character import _rig
from zero_articulation import actions
from zero_articulation import weights


def check_walk(rig):
    for name in ('Walk', 'ArmedWalk'):
        rig.animation_data.action = bpy.data.actions[name]
        def sample(phase):
            frame = 1 + phase * 23
            bpy.context.scene.frame_set(int(frame), subframe=frame % 1)
            return {b.name: b.matrix.copy() for b in rig.pose.bones}
        for side, offset in (('L', 0), ('R', .5)):
            samples = [sample((p + offset) % 1) for p in (.12, .22, .32, .42)]
            feet = [s['Foot.'+side].translation for s in samples]
            drift = max(p.z for p in feet) - min(p.z for p in feet)
            assert drift < .008, f'{name}/{side}: planted ankle bobs {drift:.4f}m'
            # Add independently specified 1.2m/cycle forward travel: support
            # foot must stay at the same world position, not skate back/forth.
            world_y = [p.y - phase * 1.2 for p, phase in zip(feet, (.12,.22,.32,.42))]
            slip = max(world_y)-min(world_y)
            assert slip < .012, f'{name}/{side}: support foot slides {slip:.4f}m'
            swing = sample((.80 + offset) % 1)['Foot.'+side].translation
            assert swing.z > max(p.z for p in feet) + .065, f'{name}/{side}: no swing clearance'
        heights = [sample(p)['Pelvis'].translation.z for p in (0,.125,.25,.375)]
        assert max(heights)-min(heights) > .02, f'{name}: pelvis has no weight transfer'
        for side in ('L','R'):
            poses=[sample(i/24) for i in range(24)]
            wrists=[(p['Chest'].inverted()@p['Hand.'+side].translation).z for p in poses]
            span=max(wrists)-min(wrists)
            assert span > .18, f'{name}/{side}: wrist swing is barely visible: {span:.3f}m'
        start, end = sample(0), sample(1)
        for bone in start:
            assert (start[bone].translation-end[bone].translation).length < .001, (name,bone,'loop position')
            assert start[bone].to_quaternion().rotation_difference(end[bone].to_quaternion()).angle < .002, (name,bone,'loop rotation')
        print(f'{name}: support, swing, pelvis and loop PASS', flush=True)


def check_cape_skin(rig):
    # A real weighted cloth strip distinguishes hem deformation from the
    # entire torso rotating. This also catches weights pinned to the chest.
    mesh=bpy.data.meshes.new('Cape test mesh')
    mesh.from_pydata([(0,.10,1.34),(0,.10,1.10),(0,.10,.87)],[],[])
    obj=bpy.data.objects.new('Cape test',mesh)
    bpy.context.scene.collection.objects.link(obj)
    weights(obj,rig,'Spine')
    rig.animation_data.action=bpy.data.actions['ArmedWalk']
    points=[]
    for frame in range(1,25):
        bpy.context.scene.frame_set(frame)
        evaluated=obj.evaluated_get(bpy.context.evaluated_depsgraph_get())
        inverse=rig.pose.bones['Chest'].matrix.inverted()
        points.append([inverse@evaluated.matrix_world@v.co for v in evaluated.data.vertices])
    assert max((p[0]-points[0][0]).length for p in points)<.005, 'Cape collar detaches'
    span=max((a[2]-b[2]).length for a in points for b in points)
    assert span>.07, f'Cape hem barely moves relative to torso: {span:.3f}m'
    bpy.data.objects.remove(obj,do_unlink=True)
    print(f'Cape hem relative motion {span:.3f}m PASS',flush=True)


if __name__ == '__main__':
    bpy.ops.wm.read_factory_settings(use_empty=True)
    rig = _rig()
    actions(rig)
    check_walk(rig)
    check_cape_skin(rig)
    print('ZERO_WALK_TEST_PASS', flush=True)
