"""Fit the inherited idle action to the modular character's relaxed rest rig."""
import math
import json
from pathlib import Path
import bpy
from mathutils import Matrix, Vector

IDLE_ARM_OPEN_DEGREES = 18.0


def open_idle_arms(rig):
    action = bpy.data.actions['Idle']
    previous = action.get('zero07_idle_arm_open_degrees', 0.0)
    change = IDLE_ARM_OPEN_DEGREES - previous
    if abs(change) < 1e-6:
        return
    rig.animation_data_create()
    rig.animation_data.action = action
    if action.slots:
        rig.animation_data.action_slot = action.slots[0]
    # Cache the whole source clip before inserting keys. Evaluating a partly
    # rewritten action would otherwise accumulate the offset in later frames.
    poses = {}
    for frame in range(int(action.frame_range[0]), int(action.frame_range[1]) + 1):
        bpy.context.scene.frame_set(frame)
        bpy.context.view_layer.update()
        poses[frame] = {side: rig.pose.bones['Arm.' + side].matrix.copy() for side in ('L', 'R')}
    for frame, matrices in poses.items():
        bpy.context.scene.frame_set(frame)
        for side, sign in (('L', -1), ('R', 1)):
            arm = rig.pose.bones['Arm.' + side]
            pivot = matrices[side].translation
            turn = Matrix.Rotation(math.radians(-sign * change), 4, 'Y')
            arm.matrix = Matrix.Translation(pivot) @ turn @ Matrix.Translation(-pivot) @ matrices[side]
            bpy.context.view_layer.update()
            arm.keyframe_insert('rotation_euler', frame=frame, group=arm.name)
    action['zero07_idle_arm_open_degrees'] = IDLE_ARM_OPEN_DEGREES


if __name__ == '__main__':
    root = Path(__file__).resolve().parents[2]
    folder = root / 'Blender/Characters/ZeroModular_v07'
    bpy.ops.wm.open_mainfile(filepath=str(folder / 'ZeroModular_v07.blend'))
    rig = bpy.data.objects['ZeroV04Rig']
    open_idle_arms(rig)
    scene = bpy.context.scene
    scene.frame_set(1)
    camera = scene.camera
    scene.render.filepath = str(folder / 'Review/idle.png')
    camera.location = (3, -5, 2.3)
    camera.rotation_euler = (Vector((0, 0, .865)) - camera.location).to_track_quat('-Z', 'Y').to_euler()
    camera.data.ortho_scale = 2
    bpy.ops.render.render(write_still=True)
    camera.location = (0, -5, 1.1)
    camera.rotation_euler = (Vector((0, 0, .865)) - camera.location).to_track_quat('-Z', 'Y').to_euler()
    scene.render.filepath = str(folder / 'Review/idle-front.png')
    bpy.ops.render.render(write_still=True)
    rig.animation_data.action = None
    for bone in rig.pose.bones:
        bone.matrix_basis.identity()
    bpy.context.view_layer.update()
    camera.location = (3, -5, 2.3)
    camera.rotation_euler = (Vector((0, 0, .865)) - camera.location).to_track_quat('-Z', 'Y').to_euler()
    scene.render.filepath = str(folder / 'Review/hero.png')
    bpy.ops.wm.save_as_mainfile(filepath=str(folder / 'ZeroModular_v07.blend'))
    report = json.loads((folder / 'model-report.json').read_text(encoding='utf-8'))
    report['idleAnimationRefinement'] = 'Idle upper arms opened 18 degrees relative to inherited clip; rest pose and other source actions retained'
    (folder / 'model-report.json').write_text(json.dumps(report, indent=2), encoding='utf-8')
    print('ZERO_IDLE_CLEARANCE_UPDATED')
