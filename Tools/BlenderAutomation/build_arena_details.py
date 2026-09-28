"""Build editable modular rail, cloth and medallion geometry from Design/Arenas concepts.

Blender coordinates: X right, -Y front, Z up. Source meshes and material slots are
exported; Unity assigns project materials explicitly. No existing assets modified.
"""
import bpy
import math
import json
from pathlib import Path
from mathutils import Vector

ROOT = Path(__file__).resolve().parents[2]
OUT = ROOT / 'Blender/Environment/Arenas/Details'
ART = ROOT / 'Unity/Assets/Art/Environment/Arenas/Models'
OUT.mkdir(parents=True, exist_ok=True)
ART.mkdir(parents=True, exist_ok=True)


def material(name, color, metallic=0):
    m = bpy.data.materials.new(name)
    m.diffuse_color = (*color, 1)
    m.use_nodes = True
    b = m.node_tree.nodes.get('Principled BSDF')
    b.inputs['Base Color'].default_value = (*color, 1)
    b.inputs['Metallic'].default_value = metallic
    b.inputs['Roughness'].default_value = .65
    return m


def cube(name, loc, size, mat, bevel=.025):
    bpy.ops.mesh.primitive_cube_add(size=1, location=loc)
    o = bpy.context.object
    o.name = name
    o.scale = size
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    o.data.materials.append(mat)
    if bevel:
        mod = o.modifiers.new('Dressed edges', 'BEVEL'); mod.width = bevel; mod.segments = 2
        o.modifiers.new('Weighted normals', 'WEIGHTED_NORMAL')
    return o


def tube(name, points, radius, mat, cyclic=False):
    c = bpy.data.curves.new(name, 'CURVE'); c.dimensions = '3D'; c.resolution_u = 1
    c.bevel_depth = radius; c.bevel_resolution = 2
    s = c.splines.new('POLY'); s.points.add(len(points)-1)
    for v, p in zip(s.points, points): v.co = (*p, 1)
    s.use_cyclic_u = cyclic
    o = bpy.data.objects.new(name, c); bpy.context.collection.objects.link(o)
    c.materials.append(mat)
    return o


def mesh(name, verts, faces, mat):
    m = bpy.data.meshes.new(name); m.from_pydata(verts, [], faces); m.update()
    o = bpy.data.objects.new(name, m); bpy.context.collection.objects.link(o); m.materials.append(mat)
    return o


def views(name):
    scene = bpy.context.scene
    scene.render.engine = 'BLENDER_WORKBENCH'; scene.display.shading.light = 'STUDIO'
    scene.display.shading.color_type = 'MATERIAL'; scene.display.shading.show_cavity = True
    scene.render.resolution_x = 720; scene.render.resolution_y = 720; scene.render.resolution_percentage = 100
    corners = [o.matrix_world @ Vector(c) for o in scene.objects if o.type in {'MESH', 'CURVE'} for c in o.bound_box]
    lo = Vector([min(p[i] for p in corners) for i in range(3)])
    hi = Vector([max(p[i] for p in corners) for i in range(3)])
    center = (lo+hi)/2
    bpy.ops.object.camera_add(); cam = bpy.context.object; scene.camera = cam; cam.data.type = 'ORTHO'
    cam.data.ortho_scale = max(hi-lo)*1.2
    folder = OUT/name/'References'; folder.mkdir(parents=True, exist_ok=True)
    for side, vector in [('front',(0,-1,.04)),('back',(0,1,.04)),('left',(-1,0,.04)),('right',(1,0,.04))]:
        cam.location = center + Vector(vector)*max(hi-lo)*3
        cam.rotation_euler = (center-cam.location).to_track_quat('-Z','Y').to_euler()
        scene.render.filepath = str(folder/(side+'.png')); bpy.ops.render.render(write_still=True)
    bpy.data.objects.remove(cam, do_unlink=True)


def save(name):
    bpy.context.view_layer.update()
    # These consistent geometry-derived views are the reference for the exported module.
    views(name)
    bpy.ops.object.select_all(action='SELECT')
    bpy.ops.object.convert(target='MESH')
    objects = [o for o in bpy.context.scene.objects if o.type == 'MESH']
    for o in objects:
        bpy.context.view_layer.objects.active = o
        for mod in list(o.modifiers): bpy.ops.object.modifier_apply(modifier=mod.name)
    bpy.ops.wm.save_as_mainfile(filepath=str(OUT/(name+'.blend')))
    bpy.ops.export_scene.fbx(filepath=str(ART/(name+'.fbx')), use_selection=True,
        object_types={'MESH'}, axis_forward='-Z', axis_up='Y', bake_anim=False, add_leaf_bones=False)
    print('ARENA_MODULE_EXPORTED', name, sum(len(o.data.polygons) for o in objects), flush=True)


def reset():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    return (material('ArenaStone',(.78,.73,.62)), material('ArenaBronze',(.30,.27,.16),.7),
            material('ArenaCloth',(.18,.34,.33)), material('ArenaWood',(.30,.22,.14)))


stone, bronze, cloth, wood = reset()
# A rail span matching the two horizontal bronze rails and central circular emblem.
for x in [-1.25, 1.25]:
    cube('Stone pier', (x,0,.48), (.42,.48,.96), stone, .045)
    cube('Pier cap', (x,0,1), (.55,.61,.14), stone)
    cube('Pier foot', (x,0,.09), (.52,.58,.18), stone)
for z in [.39,.79]: tube('Bronze rail', [(-1.04,0,z),(1.04,0,z)], .028, bronze)
tube('Central ring', [(math.sin(i*math.tau/48)*.18,0,.59+math.cos(i*math.tau/48)*.18) for i in range(48)], .02, bronze, True)
for s in [-1,1]:
    tube('Swept brace', [(s*.18,0,.59),(s*.65,0,.43),(s*1.04,0,.39)], .016, bronze)
    tube('Swept brace', [(s*.18,0,.59),(s*.65,0,.75),(s*1.04,0,.79)], .016, bronze)
save('Balustrade')

stone, bronze, cloth, wood = reset()
cube('Pedestal',(0,0,.16),(.48,.48,.32),stone)
tube('Bronze mast',[(0,0,.3),(0,0,4.1)],.035,bronze)
tube('Crossarm',[(-.55,0,3.88),(.55,0,3.88)],.027,bronze)
verts=[]; faces=[]
for j in range(21):
    for i in range(9):
        u=i/8; v=j/20
        verts.append((-.46+u*.92, .07*math.sin(u*math.pi*3+v*2)*v,
            3.82-v*2.32 + (max(0,(v-.85)/.15)*(.15*abs(2*u-1)))))
for j in range(20):
    for i in range(8):
        n=j*9+i; faces.append((n,n+1,n+10,n+9))
o=mesh('Draped cloth',verts,faces,cloth)
solid=o.modifiers.new('Cloth thickness','SOLIDIFY'); solid.thickness=.008
for side in [-.42,.42]:
    tube('Stitched border',[(side,.08,3.78),(side,.09,1.63)],.009,bronze)
tube('Woven insignia',[(math.sin(i*math.tau/48)*.19,-.085,2.94+math.cos(i*math.tau/48)*.19) for i in range(48)],.014,bronze,True)
tube('Insignia vertical',[(0,-.085,2.64),(0,-.085,3.24)],.012,bronze)
tube('Insignia horizontal',[(-.27,-.085,2.94),(.27,-.085,2.94)],.012,bronze)
save('Banner')

stone, bronze, cloth, wood = reset()
# Flat eight-point compass rose read directly from the scene concept.
for i in range(8):
    a=i*math.pi/4; length=1.65 if i%2==0 else 1.1
    tip=(math.sin(a)*length, math.cos(a)*length, .006)
    left=(math.sin(a-.27)*.48,math.cos(a-.27)*.48,.006)
    right=(math.sin(a+.27)*.48,math.cos(a+.27)*.48,.006)
    mesh('Compass ray',[(0,0,.006),left,tip,right],[(0,2,1),(0,3,2)],bronze)
for r in [1.78,1.85,2.15]:
    tube('Compass ring',[(math.sin(i*math.tau/128)*r,math.cos(i*math.tau/128)*r,.005) for i in range(128)],.012,bronze,True)
save('Compass')

stone, bronze, cloth, wood = reset()
cube('Base',(0,0,.1),(.85,.7,.2),wood)
cube('Post',(0,0,.92),(.18,.2,1.8),wood)
cube('Crossarm',(0,0,1.35),(1.15,.14,.14),wood)
bpy.ops.mesh.primitive_cylinder_add(vertices=16,radius=.2,depth=.6,location=(0,0,1.5)); bpy.context.object.data.materials.append(wood)
for i in range(12):
    tube('Rope binding',[(math.sin(k*math.tau/24)*.205,math.cos(k*math.tau/24)*.205,1.25+i*.043) for k in range(24)],.014,bronze,True)
save('PracticeStand')
