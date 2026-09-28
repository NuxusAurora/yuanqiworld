"""Render the saved game rig, including its reloaded actions, for pose review."""
import sys
from pathlib import Path
import bpy
from mathutils import Vector

ROOT=Path(__file__).resolve().parents[2]
blend=Path(sys.argv[sys.argv.index('--blend')+1]) if '--blend' in sys.argv else ROOT/'Blender/Characters/ZeroV04Game.blend'
if not blend.is_absolute(): blend=ROOT/blend
bpy.ops.wm.open_mainfile(filepath=str(blend))
scene=bpy.context.scene
scene.render.engine='CYCLES'; scene.cycles.samples=16
scene.render.resolution_x=800; scene.render.resolution_y=1000; scene.render.resolution_percentage=100
scene.world.color=(.15,.15,.15)
for loc,power,size in [((-2,-3,4),450,3),((2,-2,2),250,2),((0,2,3),400,2)]:
    data=bpy.data.lights.new('Review light','AREA'); data.energy=power; data.shape='DISK'; data.size=size
    obj=bpy.data.objects.new('Review light',data); scene.collection.objects.link(obj); obj.location=loc
    obj.rotation_euler=(Vector((0,0,1))-obj.location).to_track_quat('-Z','Y').to_euler()
data=bpy.data.cameras.new('Review camera'); camera=bpy.data.objects.new('Review camera',data)
scene.collection.objects.link(camera); scene.camera=camera; data.type='ORTHO'; data.ortho_scale=1.95
camera.location=(2,-4,2); camera.rotation_euler=(Vector((0,0,.87))-camera.location).to_track_quat('-Z','Y').to_euler()
rig=bpy.data.objects['ZeroV04Rig']
out=ROOT/'Generated/Validation/zero-rig-20260920'; out.mkdir(parents=True,exist_ok=True)
samples=[('Walk',7),('Walk',19),('ArmedIdle',1),('Fire',4)]
if '--walk-review' in sys.argv:
    out=ROOT/'Generated/Validation/walk-20260920/frames'; out.mkdir(parents=True,exist_ok=True)
    scene.render.engine='CYCLES'; scene.cycles.samples=8
    scene.render.resolution_x=480; scene.render.resolution_y=600
    camera.location=(3,-1.7,1.6)
    camera.rotation_euler=(Vector((0,0,.82))-camera.location).to_track_quat('-Z','Y').to_euler()
    bpy.ops.mesh.primitive_plane_add(size=200,location=(0,0,.02))
    floor=bpy.context.object
    mat=bpy.data.materials.new('Review ground'); mat.diffuse_color=(.12,.15,.18,1); floor.data.materials.append(mat)
    samples=[('ArmedWalk',frame) for frame in range(1,25)]
if '--output' in sys.argv:
    out=Path(sys.argv[sys.argv.index('--output')+1])
    if not out.is_absolute(): out=ROOT/out
    out.mkdir(parents=True,exist_ok=True)
if '--rear' in sys.argv:
    camera.location=(3,2.5,1.7)
    camera.rotation_euler=(Vector((0,0,.82))-camera.location).to_track_quat('-Z','Y').to_euler()
if '--front' in sys.argv:
    camera.location=(0,-4,1.5)
    camera.rotation_euler=(Vector((0,0,.82))-camera.location).to_track_quat('-Z','Y').to_euler()
if '--keyframes' in sys.argv:
    samples=[('ArmedWalk',frame) for frame in (1,7,13,19)]
if '--run-review' in sys.argv:
    samples=[('ArmedRun',frame) for _,frame in samples]
if '--gait-review' in sys.argv:
    samples=[(state,frame) for state,frames in (
        ('ArmedWalk',(1,11,21,31)), ('ArmedRun',(1,6,11,16))) for frame in frames]
if '--unarmed' in sys.argv:
    samples=[(state.removeprefix('Armed'),frame) for state,frame in samples]
for state,frame in samples:
    rig.animation_data.action=bpy.data.actions[state]; scene.frame_set(frame)
    scene.render.filepath=str(out/f'{state}-{frame}.png'); bpy.ops.render.render(write_still=True)
