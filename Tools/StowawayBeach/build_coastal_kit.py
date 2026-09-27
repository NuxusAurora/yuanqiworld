"""Blender batch: editable coastal kit, FBX, and four consistent source views."""
from pathlib import Path
import bpy
import math
import random
import json
from mathutils import Vector
from mathutils import noise

ROOT = Path(__file__).resolve().parents[2]
SOURCE = ROOT/'Blender/Environment/StowawayBeach'
EXPORT = ROOT/'Unity/Assets/StowawayBeach/Models'
SOURCE.mkdir(parents=True, exist_ok=True)
EXPORT.mkdir(parents=True, exist_ok=True)
random.seed(92701)


def material(name, rgb, metal=0, rough=.75):
    m=bpy.data.materials.new(name); m.diffuse_color=(*rgb,1); m.use_nodes=True
    bs=m.node_tree.nodes.get('Principled BSDF')
    bs.inputs['Base Color'].default_value=(*rgb,1)
    bs.inputs['Roughness'].default_value=rough; bs.inputs['Metallic'].default_value=metal
    return m


def mesh(name, verts, faces, mat):
    data=bpy.data.meshes.new(name); data.from_pydata(verts,[],faces); data.update()
    obj=bpy.data.objects.new(name,data); bpy.context.collection.objects.link(obj); obj.data.materials.append(mat)
    return obj


def cube(name, pos, scale, mat, bevel=.025):
    bpy.ops.mesh.primitive_cube_add(size=1, location=pos); obj=bpy.context.object; obj.name=name
    obj.dimensions=scale; bpy.ops.object.transform_apply(location=False,rotation=False,scale=True)
    obj.data.materials.append(mat)
    if bevel:
        mod=obj.modifiers.new('Worn edges','BEVEL'); mod.width=bevel; mod.segments=2
        bpy.ops.object.modifier_apply(modifier=mod.name)
    return obj


def beam(name,a,b,width,mat,depth=None):
    a,b=Vector(a),Vector(b); obj=cube(name,(a+b)/2,(width,depth or width,(b-a).length),mat,.015)
    obj.rotation_euler=(b-a).to_track_quat('Z','Y').to_euler(); return obj


def cylinder(name,pos,radius,depth,mat,vertices=16):
    bpy.ops.mesh.primitive_cylinder_add(vertices=vertices,radius=radius,depth=depth,location=pos)
    obj=bpy.context.object; obj.name=name; obj.data.materials.append(mat); return obj


def rope(name, points, radius, mat):
    curve=bpy.data.curves.new(name,'CURVE'); curve.dimensions='3D'; curve.bevel_depth=radius; curve.bevel_resolution=2
    spline=curve.splines.new('POLY'); spline.points.add(len(points)-1)
    for p,co in zip(spline.points,points): p.co=(*co,1)
    obj=bpy.data.objects.new(name,curve); bpy.context.collection.objects.link(obj); obj.data.materials.append(mat)
    bpy.context.view_layer.objects.active=obj; obj.select_set(True); bpy.ops.object.convert(target='MESH'); obj.select_set(False)
    return obj


def boat():
    # Longitudinal clinker planks: visible interior, ribs, gunwales and transom.
    vs=[]
    for j in range(33):
        t=j/32; taper=max(.09,math.sin(math.pi*t)**.55)
        for side in [-1,1]: vs.append((side*taper*.25,(t-.5)*5.7,.18+.31*(abs(t-.5)*2)**3))
    floor=mesh('Watertight bottom',vs,[(j*2,j*2+1,j*2+3,j*2+2) for j in range(32)],timber)
    bpy.context.view_layer.objects.active=floor
    mod=floor.modifiers.new('Bottom thickness','SOLIDIFY');mod.thickness=.05;bpy.ops.object.modifier_apply(modifier=mod.name)
    for side in [-1,1]:
        for row in range(7):
            vs=[]
            for j in range(33):
                t=j/32; y=(t-.5)*5.7; taper=max(.09, math.sin(math.pi*t)**.55)
                for edge in [0,1]:
                    level=(row+edge*.95)/7
                    x=side*taper*(.24+.78*level)
                    z=.18+level*.88 + .31*(abs(t-.5)*2)**3
                    vs.append((x,y,z))
            obj=mesh('Clinker plank',vs,[(j*2,j*2+1,j*2+3,j*2+2) for j in range(32)],timber if row%2 else timber2)
            bpy.context.view_layer.objects.active=obj
            mod=obj.modifiers.new('Plank thickness','SOLIDIFY'); mod.thickness=.045; bpy.ops.object.modifier_apply(modifier=mod.name)
        points=[]
        for j in range(49):
            t=j/48; points.append((side*max(.09,math.sin(math.pi*t)**.55)*1.02,(t-.5)*5.7,1.1+.31*(abs(t-.5)*2)**3))
        rope('Gunwale',points,.055,timber2)
    for j in range(9):
        y=-2+j*.5; t=y/5.7+.5; taper=math.sin(math.pi*t)**.55
        pts=[(s*taper*(.24+.78*k/8),y,.19+k/8*.88) for s in [-1,1] for k in (range(8,-1,-1) if s==-1 else range(9))]
        rope('Bent oak rib',pts,.04,timber2)
    for y in [-1.5,0,1.4]:
        w=1.65*math.sin(math.pi*(y/5.7+.5))**.55
        cube('Thwart seat',(0,y,.79),(w,.31,.08),timber2)
    for i in range(5): cube('Floor board',((i-2)*.13,0,.28),(.12,3.5,.055),timber)
    beam('Keel',(0,-2.9,.3),(0,2.9,.3),.14,timber2)
    beam('Oar shaft',(-.4,-1.9,1.2),(.68,2.7,1.35),.065,timber2)
    obj=cube('Oar blade',(.59,2.4,1.34),(.25,.85,.065),timber); obj.rotation_euler.z=-.23
    for r in range(7):
        rope('Coiled rope',[(.40+(.18+r*.024)*math.cos(t*.12),-.8+(.18+r*.024)*math.sin(t*.12),.86+r*.009) for t in range(54)],.014,fiber)
    for y in [-2.8,2.8]: beam('Stem',(0,y,.25),(0,y,1.48),.13,timber2)


def rock(seed):
    rng=random.Random(seed)
    noise.seed_set(seed)
    bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=5,radius=1)
    obj=bpy.context.object; obj.name='Fractured basalt'; obj.data.materials.append(stone)
    for v in obj.data.vertices:
        x,y,z=v.co
        distortion=1+.19*noise.noise(Vector((x*2+seed,y*2,z*2)))+.018*noise.noise(Vector((x*19,y*19,z*19)))
        p=Vector((x*distortion,y*distortion,z*distortion))
        # Intersect an irregular mass with oblique fracture planes: broad faces, chipped edges.
        for normal,limit in [(Vector((.8,.15,.58)).normalized(),.78),(Vector((-.6,.7,.3)).normalized(),.80),(Vector((.2,-.9,.38)).normalized(),.84)]:
            excess=p.dot(normal)-limit
            if excess>0:p-=normal*excess
        p+=Vector((1,1,1))*noise.noise(p*29)*.008
        v.co=(p.x*1.4+p.z*.19,p.y,max(-.38,p.z*1.35)+.38)
    mod=obj.modifiers.new('Fracture simplification','DECIMATE'); mod.ratio=.65
    bpy.context.view_layer.objects.active=obj; bpy.ops.object.modifier_apply(modifier=mod.name)
    for p in obj.data.polygons: p.use_smooth=True


def crane():
    for x in [-1.9,1.9]:
        for y in [-1.9,1.9]:
            beam('Tapered gantry leg',(x,y,0),(x*.6,y*.6,12),.30,iron)
            cube('Riveted foot',(x,y,.15),(.85,.85,.30),iron)
    for z in [2,5,8,11]:
        w=1.9-z*.063
        for y in [-1,1]:
            beam('Cross girder',(-w,y*w,z),(w,y*w,z),.20,iron)
            beam('Diagonal brace',(-w,y*w,z),(w-.15,y*(w-.15),z+2.6),.12,rust)
        for x in [-1,1]: beam('Side cross brace',(x*w,-w,z),(x*(w-.15),w-.15,z+2.6),.12,iron)
    cube('Operator cabin',(0,-.6,12.7),(2.7,2.8,2.1),iron)
    for x in [-.8,0,.8]: cube('Cab window',(x,-2.02,13),(.65,.035,.82),glass)
    for z in [14,16]: beam('Boom main chord',(0,-3,z),(0,14,z+3),.22,iron)
    for y in range(-3,14,2):
        z=14+(y+3)/17*3
        beam('Boom web',(0,y,z),(0,y+2,z+2.35),.13,rust)
        beam('Boom web',(0,y,z+2),(0,y+2,z+.35),.13,iron)
    for x in [-.5,.5]:
        beam('Boom side rail',(x,-3,14),(x,14,17),.13,iron)
        beam('Stay cable',(x,-3,14),(x,4,22),.035,iron)
        beam('Stay cable',(x,4,22),(x,14,19),.035,iron)
    beam('A frame',(0,-2,14),(0,4,22),.24,iron)
    beam('Suspended cable',(0,13,18.8),(0,13,7),.035,iron)
    cylinder('Hook block',(0,13,7),.32,.7,rust)
    rope('Hook',[(0,13+.45*math.sin(t),6.4-.45*math.cos(t)) for t in [i*math.pi/16 for i in range(26)]],.09,iron)
    cube('Counterweight',(0,-3.1,14.6),(2.1,2.4,1.5),stone)
    for z in range(12):
        beam('Ladder rung',(-.3,-1.98,z+.4),(.3,-1.98,z+.4),.055,iron)
    for x in [-.37,.37]: beam('Ladder rail',(x,-1.98,0),(x,-1.98,12),.065,iron)


def crate():
    for side in [-1,1]:
        for i in range(7):
            cube('Timber board',(side*.59,0,.10+i*.18),(.10,1.2,.165),timber)
            cube('Timber board',(0,side*.59,.10+i*.18),(1.2,.10,.165),timber)
        for v in [-.43,.43]:
            cube('Iron strap',(v,side*.66,.65),(.07,.035,1.3),iron)
    for i in range(6): cube('Lid board',((i-2.5)*.2,0,1.31),(.19,1.2,.08),timber2)
    beam('Diagonal lid brace',(-.5,-.5,1.37),(.5,.5,1.37),.12,timber2,.055)


def barrel():
    for i in range(16):
        a=i*math.tau/16; vs=[]
        for z,r in [(0,.38),(.15,.44),(.62,.48),(1.08,.44),(1.2,.38)]:
            for edge in [-.48,.48]:
                angle=a+edge*math.tau/16; vs.append((r*math.cos(angle),r*math.sin(angle),z))
        mesh('Oak stave',vs,[(j*2,j*2+1,j*2+3,j*2+2) for j in range(4)],timber if i%3 else timber2)
    for z,r in [(.12,.44),(.32,.475),(.90,.475),(1.10,.44)]:
        rope('Iron hoop',[(r*math.cos(i*math.tau/64),r*math.sin(i*math.tau/64),z) for i in range(65)],.028,iron)
    cylinder('Barrel lid',(0,0,1.17),.38,.04,timber2)


def save_asset(name, build):
    bpy.ops.object.select_all(action='SELECT'); bpy.ops.object.delete(use_global=False)
    build()
    bpy.ops.object.select_all(action='SELECT'); bpy.context.view_layer.objects.active=bpy.context.selected_objects[0]
    bpy.ops.object.convert(target='MESH'); bpy.ops.object.join(); obj=bpy.context.object; obj.name=name
    bpy.ops.object.transform_apply(location=True,rotation=True,scale=True)
    bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT'); bpy.ops.mesh.normals_make_consistent(inside=False)
    bpy.ops.uv.smart_project(angle_limit=1.15,island_margin=.015); bpy.ops.object.mode_set(mode='OBJECT')
    bpy.ops.wm.save_as_mainfile(filepath=str(SOURCE/(name+'.blend')))
    bpy.ops.export_scene.fbx(filepath=str(EXPORT/(name+'.fbx')),use_selection=True,object_types={'MESH'},
        apply_unit_scale=True,axis_forward='-Z',axis_up='Y',bake_anim=False,add_leaf_bones=False)
    bpy.context.view_layer.update()
    bounds=[obj.matrix_world@Vector(c) for c in obj.bound_box]
    center=sum(bounds,Vector())/8; size=max(obj.dimensions); stats[name]={'dimensions':list(obj.dimensions),'vertices':len(obj.data.vertices),'polygons':len(obj.data.polygons)}
    # Same asset and framing in all four views. These are source-model checks, not game lighting.
    scene=bpy.context.scene; scene.render.engine='BLENDER_WORKBENCH'; scene.render.resolution_x=720; scene.render.resolution_y=720; scene.render.resolution_percentage=100
    scene.display.shading.light='STUDIO'; scene.display.shading.color_type='MATERIAL'; scene.display.shading.show_shadows=True; scene.display.shading.show_cavity=True
    scene.display.shading.background_type='WORLD'; scene.world.color=(.07,.09,.12)
    camdata=bpy.data.cameras.new('Review'); cam=bpy.data.objects.new('Review',camdata); scene.collection.objects.link(cam); scene.camera=cam
    camdata.type='ORTHO'; camdata.ortho_scale=size*1.25
    for label,direction in [('front',(0,-1,.32)),('back',(0,1,.32)),('left',(-1,0,.32)),('right',(1,0,.32))]:
        cam.location=center+Vector(direction)*size*2; cam.rotation_euler=(center-cam.location).to_track_quat('-Z','Y').to_euler()
        scene.render.filepath=str(SOURCE/(name+'_'+label+'.png')); bpy.ops.render.render(write_still=True)


bpy.ops.wm.read_factory_settings(use_empty=False)
timber=material('WeatheredOak',(.24,.17,.105)); timber2=material('OakEdges',(.36,.27,.17))
iron=material('HarborIron',(.075,.105,.12),.7,.42); rust=material('OxidizedIron',(.26,.12,.065),.5,.7)
stone=material('Basalt',(.13,.17,.19),.05,.52); fiber=material('HempRope',(.48,.41,.27))
glass=material('CabGlass',(.27,.48,.55),.45,.18)
stats={}
for name,build in [('LandingBoat',boat),('BasaltA',lambda:rock(17)),('BasaltB',lambda:rock(35)),('CargoCrane',crane),('CargoCrate',crate),('OakBarrel',barrel)]:
    save_asset(name,build)
(SOURCE/'kit-report.json').write_text(json.dumps(stats,indent=2),encoding='utf-8')
print('COASTAL_KIT_PASS',json.dumps(stats))
