"""Render the saved game rig, including its reloaded actions, for pose review."""
import sys
from pathlib import Path
import bpy
from mathutils import Vector

ROOT=Path(__file__).resolve().parents[2]
bpy.ops.wm.open_mainfile(filepath=str(ROOT/'Blender/Characters/ZeroV04Game.blend'))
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
for state,frame in [('Walk',7),('Walk',19),('ArmedIdle',1),('Fire',4)]:
    rig.animation_data.action=bpy.data.actions[state]; scene.frame_set(frame)
    scene.render.filepath=str(out/f'{state}-{frame}.png'); bpy.ops.render.render(write_still=True)
