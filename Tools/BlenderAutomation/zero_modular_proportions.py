"""Refine the assembled head/neck proportions and export current v07 assets."""
import json
import math
import sys
from pathlib import Path

import bpy
from mathutils import Matrix, Vector
sys.path.insert(0, str(Path(__file__).resolve().parent))
from zero_modular_face import refine_chin, render_chin_review
from zero_lower_face import replace_lower_face

NECK_REDUCTION_METERS = .025
NECK_BLEND_BOTTOM = 1.415
NECK_BLEND_TOP = 1.460


def shorten_neck(rig, head):
    """Bake a single proportion correction into mesh and matching rest bones.

    The hidden neck base stays near the collar. Above the jaw transition the
    entire head translates rigidly, retaining face/hair proportions and UVs.
    Existing skin weights and animation curves keep their anatomical roles.
    """
    previous = float(rig.get('zero07_neck_reduction_meters', 0))
    if abs(previous - NECK_REDUCTION_METERS) < 1e-7:
        return
    assert previous == 0, 'Rebuild from the source parts to change a baked neck correction'
    assert rig.animation_data is None or rig.animation_data.action is None
    for bone in rig.pose.bones:
        assert bone.matrix_basis == Matrix.Identity(4), bone.name
    for vertex in head.data.vertices:
        t = max(0, min(1, (vertex.co.z - NECK_BLEND_BOTTOM) /
                       (NECK_BLEND_TOP - NECK_BLEND_BOTTOM)))
        vertex.co.z -= NECK_REDUCTION_METERS * t * t * (3 - 2 * t)
    head.data.update()
    bpy.ops.object.select_all(action='DESELECT')
    rig.select_set(True)
    bpy.context.view_layer.objects.active = rig
    bpy.ops.object.mode_set(mode='EDIT')
    bones = rig.data.edit_bones
    bones['Neck'].tail.z -= NECK_REDUCTION_METERS
    for end in ('head', 'tail'):
        getattr(bones['Head'], end).z -= NECK_REDUCTION_METERS
    bpy.ops.object.mode_set(mode='OBJECT')
    rig['zero07_neck_reduction_meters'] = NECK_REDUCTION_METERS
    head['neck_refinement'] = '25 mm shorter; neck-base blend; rigid face/hair translation'
    bpy.context.view_layer.update()


def render_neck_review(rig, review):
    """Inspect the collar from both sides and at the runtime look limits."""
    scene = bpy.context.scene
    cam = scene.camera
    target = Vector((0, 0, 1.51))
    cam.data.ortho_scale = .43
    for name, loc, pitch, yaw in (
        ('neck-front', (0, -3, 1.51), 0, 0),
        ('neck-side', (3, -.6, 1.51), 0, 0),
        ('neck-down', (2, -3, 1.51), 25, 0),
        ('neck-up', (2, -3, 1.51), -25, 0),
        ('neck-turn', (0, -3, 1.51), 0, 65),
    ):
        bone = rig.pose.bones['Head']
        pivot = bone.bone.head_local
        # Actor right corresponds to Blender +X; runtime yaw is Blender +Z.
        offset = Matrix.Rotation(math.radians(yaw), 4, 'Z') @ Matrix.Rotation(math.radians(pitch), 4, 'X')
        bone.matrix = Matrix.Translation(pivot) @ offset @ Matrix.Translation(-pivot) @ bone.bone.matrix_local
        bpy.context.view_layer.update()
        cam.location = loc
        cam.rotation_euler = (target - cam.location).to_track_quat('-Z', 'Y').to_euler()
        scene.render.filepath = str(review / (name + '.png'))
        bpy.ops.render.render(write_still=True)
        bone.matrix_basis.identity()
    bpy.context.view_layer.update()


def main():
    root = Path(__file__).resolve().parents[2]
    asset = root / 'Blender/Characters/ZeroModular_v07'
    bpy.ops.wm.open_mainfile(filepath=str(asset / 'ZeroModular_v07.blend'))
    rig = bpy.data.objects['ZeroV04Rig']
    rig.animation_data.action = None
    for bone in rig.pose.bones:
        bone.matrix_basis.identity()
    bpy.context.view_layer.update()
    shorten_neck(rig, bpy.data.objects['Zero07_head'])
    refine_chin(rig, bpy.data.objects['Zero07_head'])
    if (asset / 'Parts/lower_face/HunyuanSource/generation.json').exists():
        replace_lower_face(rig, bpy.data.objects['Zero07_head'], asset=asset)
    meshes = [o for o in bpy.context.scene.objects if o.type == 'MESH']
    socket = bpy.data.objects['WeaponSocket']

    def select(objects):
        bpy.ops.object.select_all(action='DESELECT')
        for obj in objects:
            obj.select_set(True)
        bpy.context.view_layer.objects.active = rig

    for name in ('head', 'torso', 'pants', 'forearm', 'boot'):
        parts = [o for o in meshes if o.get('part') == name or
                 (name == 'forearm' and o.get('part') == 'hand')]
        select([rig] + parts)
        bpy.ops.export_scene.gltf(filepath=str(asset / 'Parts' / name / 'rigged.glb'),
                                  export_format='GLB', use_selection=True, export_animations=False)
    select([rig, socket] + meshes)
    bpy.ops.export_scene.gltf(filepath=str(asset / 'ZeroModular_v07.glb'),
                              export_format='GLB', use_selection=True, export_animations=False)
    bpy.ops.export_scene.fbx(filepath=str(asset / 'ZeroModular_v07.fbx'), use_selection=True,
                             object_types={'MESH', 'ARMATURE', 'EMPTY'}, axis_forward='-Z',
                             axis_up='Y', add_leaf_bones=False, bake_anim=False,
                             path_mode='COPY', embed_textures=False)
    scene = bpy.context.scene
    cam = scene.camera
    review = asset / 'Review'

    def render(name, loc, target=(0, 0, .8525), scale=2):
        cam.location = loc
        cam.rotation_euler = (Vector(target) - cam.location).to_track_quat('-Z', 'Y').to_euler()
        cam.data.ortho_scale = scale
        scene.render.filepath = str(review / (name + '.png'))
        bpy.ops.render.render(write_still=True)

    for name, loc in {'front':(0,-5,.8525), 'back':(0,5,.8525),
                      'left':(-5,0,.8525), 'right':(5,0,.8525), 'hero':(3,-5,2.3)}.items():
        render(name, loc)
    render('face', (0,-5,1.555), (0,0,1.555), .40)
    render_neck_review(rig, review)
    render_chin_review(rig, review)
    for name in ('Idle', 'Walk', 'Run'):
        action = bpy.data.actions[name]
        rig.animation_data.action = action
        if action.slots:
            rig.animation_data.action_slot = action.slots[0]
        scene.frame_set(8)
        bpy.context.view_layer.update()
        render(name.lower(), (3,-5,2.3))
        if name == 'Idle':
            render('idle-front', (0,-5,1.1))
    rig.animation_data.action = None
    for bone in rig.pose.bones:
        bone.matrix_basis.identity()
    scene.frame_set(1)
    cam.location = (3,-5,2.3)
    cam.rotation_euler = (Vector((0,0,.8525))-cam.location).to_track_quat('-Z','Y').to_euler()
    cam.data.ortho_scale = 2
    select([rig])
    bpy.ops.wm.save_as_mainfile(filepath=str(asset / 'ZeroModular_v07.blend'))
    report_path = asset / 'model-report.json'
    report = json.loads(report_path.read_text(encoding='utf-8'))
    report['neckRefinement'] = 'Neck shortened 25 mm; neck base blended into collar; face/hair proportions and existing action curves retained'
    report['chinRefinement'] = bpy.data.objects['Zero07_head']['chin_refinement']
    if (asset / 'Parts/lower_face/assembly.json').exists():
        report['lowerFaceRegeneration'] = json.loads((asset / 'Parts/lower_face/assembly.json').read_text(encoding='utf-8'))
    for obj in meshes:
        obj.data.calc_loop_triangles()
    report['triangles'] = sum(len(obj.data.loop_triangles) for obj in meshes)
    report_path.write_text(json.dumps(report, indent=2), encoding='utf-8')
    print('ZERO_HEAD_REFINED', rig.data.bones['Neck'].length, report['triangles'])


if __name__ == '__main__':
    main()
