"""Assemble and bind every available Hunyuan part to Zero's established rig.

Run in Blender background mode, optionally with -- --render --final.
Keeps source GLBs unchanged and exports individually bound parts on every run.
"""
import argparse
import json
import math
import sys
from pathlib import Path

import bpy
import bmesh
from mathutils import Vector, Matrix

sys.path.insert(0, str(Path(__file__).resolve().parent))
from zero_articulation import skeleton, smooth
from zero_modular_pose import open_idle_arms
from zero_modular_proportions import shorten_neck, render_neck_review
from zero_modular_face import refine_chin, render_chin_review
from zero_lower_face import replace_lower_face
from zero_modular_hands import build as build_hands, align_skeleton

ROOT = Path(__file__).resolve().parents[2]
ASSET = ROOT/'Blender/Characters/ZeroModular_v07'
PART_NAMES = ('head','torso','pants','forearm','boot')
args = argparse.ArgumentParser()
args.add_argument('--render', action='store_true')
args.add_argument('--final', action='store_true')
opts = args.parse_args(sys.argv[sys.argv.index('--')+1:] if '--' in sys.argv else [])
available = [n for n in PART_NAMES if (ASSET/'Parts'/n/'HunyuanSource/generation.json').exists()]
if opts.final:
    assert len(available)==len(PART_NAMES), available
bpy.ops.wm.read_factory_settings(use_empty=True)
scene = bpy.context.scene
scene.unit_settings.system = 'METRIC'
scene.render.fps = 30
data = bpy.data.armatures.new('ZeroV04Rig')
rig = bpy.data.objects.new('ZeroV04Rig',data)
scene.collection.objects.link(rig)
bpy.context.view_layer.objects.active=rig
rig.select_set(True)
bpy.ops.object.mode_set(mode='EDIT')
for name,(head,tail,_) in skeleton().items():
    b=data.edit_bones.new(name); b.head=head; b.tail=tail
for name,(_,_,parent) in skeleton().items():
    if parent: data.edit_bones[name].parent=data.edit_bones[parent]
bpy.ops.object.mode_set(mode='OBJECT')
hand_transforms=align_skeleton(rig)
rig.show_in_front=True
rig.data.display_type='OCTAHEDRAL'
rig['source_rig']='ZeroV04Game names/hierarchy; hand rest axes aligned to forearms'
for b in rig.pose.bones: b.rotation_mode='XYZ'
report={'availableParts':available,'bones':len(data.bones),'parts':{},'stage':'bound modular assembly; visual review required'}
all_meshes=[]


def bounds(obj):
    points=[obj.matrix_world@v.co for v in obj.data.vertices]
    return Vector([min(p[i] for p in points) for i in range(3)]),Vector([max(p[i] for p in points) for i in range(3)])


def select(objects):
    bpy.ops.object.select_all(action='DESELECT')
    for obj in objects: obj.select_set(True)
    bpy.context.view_layer.objects.active=objects[0]


def import_part(name):
    before=set(bpy.data.objects)
    bpy.ops.import_scene.gltf(filepath=str(ASSET/'Parts'/name/'HunyuanSource/textured_mesh.glb'))
    imported=[o for o in bpy.data.objects if o not in before and o.type=='MESH']
    assert imported,name
    select(imported)
    bpy.ops.object.join()
    obj=bpy.context.object
    bpy.ops.object.transform_apply(location=True,rotation=True,scale=True)
    obj.name='Zero07_'+name
    bm=bmesh.new();bm.from_mesh(obj.data)
    bmesh.ops.remove_doubles(bm,verts=list(bm.verts),dist=.00001)
    bmesh.ops.dissolve_degenerate(bm,edges=list(bm.edges),dist=.000001)
    # Remove only tiny disconnected floaters, preserving separate large locks.
    unseen=set(bm.verts);removed=0
    while unseen:
        seed=unseen.pop();component={seed};stack=[seed]
        while stack:
            v=stack.pop()
            for e in v.link_edges:
                q=e.other_vert(v)
                if q in unseen: unseen.remove(q);component.add(q);stack.append(q)
        if len(component)<24:
            removed+=len(component)
            bmesh.ops.delete(bm,geom=list(component),context='VERTS')
    bmesh.ops.recalc_face_normals(bm,faces=list(bm.faces))
    bm.to_mesh(obj.data);bm.free()
    obj.data.calc_loop_triangles();source_triangles=len(obj.data.loop_triangles)
    limit={'head':24000,'torso':20000,'pants':20000,'forearm':14000,'boot':12000}[name]
    if source_triangles>limit:
        mod=obj.modifiers.new('Preserve silhouette reduction','DECIMATE')
        mod.ratio=limit/source_triangles
        bpy.ops.object.modifier_apply(modifier=mod.name)
    for face in obj.data.polygons:face.use_smooth=True
    low,high=bounds(obj);mid=(low+high)*.5
    height={'head':.30,'torso':.50,'pants':.745,'forearm':.30,'boot':.315}[name]
    bottom={'head':1.425,'torso':.965,'pants':.25,'forearm':.775,'boot':0}[name]
    scale=height/(high.z-low.z)
    for v in obj.data.vertices:
        v.co=(v.co-Vector((mid.x,mid.y,low.z)))*scale
        v.co.z+=bottom
    obj.data.update()
    if name=='pants':
        # Generated calf centers were +/-0.116 m, while the shared shin and
        # boot centers are +/-0.150 m. Fit the trousers to the actual leg
        # skeleton; moving the boots inward would misalign the ankles.
        for v in obj.data.vertices:
            amount=smooth((.82-v.co.z)/.29)*smooth(abs(v.co.x)/.06)
            v.co.x+=math.copysign(.035*amount,v.co.x)
    if name=='torso':
        # Broaden the sleeve around the upper-arm line without inflating the
        # jacket body or moving its chest straps. Fade at shoulder and hem.
        for v in obj.data.vertices:
            z=v.co.z;ax=abs(v.co.x);sign=1 if v.co.x>=0 else -1
            sleeve=smooth((ax-(.165+.25*max(0,1.30-z)))/.060)
            sleeve*=smooth((z-1.025)/.055)*smooth((1.385-z)/.055)
            center=.215+.076*max(0,min(1,(1.31-z)/.205))
            v.co.x=sign*(center+(ax-center)*(1+.18*sleeve))
            v.co.y=-.008+(v.co.y+.008)*(1+.18*sleeve)
        # The generated armpits are fused to the side panels down to the
        # hem. Separate the sleeve surfaces along their anatomical seams;
        # weights cannot unfold that fused bridge during a raised-arm pose.
        lining=bpy.data.materials.new('Zero07_SleeveLining');lining.use_nodes=True
        lining.node_tree.nodes['Principled BSDF'].inputs['Base Color'].default_value=(.022,.026,.030,1)
        lining.node_tree.nodes['Principled BSDF'].inputs['Roughness'].default_value=.85
        obj.data.materials.append(lining);lining_index=len(obj.data.materials)-1
        bm=bmesh.new();bm.from_mesh(obj.data)
        for sign in (-1,1):
            point=Vector((sign*.180,0,1.31));normal=Vector((sign,0,.163)).normalized()
            cut=bmesh.ops.bisect_plane(bm,geom=list(bm.verts)+list(bm.edges)+list(bm.faces),dist=1e-7,plane_co=point,plane_no=normal)
            edges=[e for e in cut['geom_cut'] if isinstance(e,bmesh.types.BMEdge)]
            bmesh.ops.split_edges(bm,edges=edges)
            borders=[e for e in bm.edges if e.is_boundary and all(abs((v.co-point).dot(normal))<1e-5 for v in e.verts)]
            caps=bmesh.ops.holes_fill(bm,edges=borders,sides=0)
            for face in caps['faces']:face.material_index=lining_index
        region=bm.verts.layers.int.new('SleeveRegion')
        unseen=set(bm.verts)
        while unseen:
            seed=unseen.pop();stack=[seed];component=[seed]
            while stack:
                for edge in stack.pop().link_edges:
                    for vertex in edge.verts:
                        if vertex in unseen:unseen.remove(vertex);stack.append(vertex);component.append(vertex)
            center=sum((v.co for v in component),Vector())/len(component)
            side=1 if center.x>.18 else (-1 if center.x<-.18 else 0)
            for vertex in component:vertex[region]=side
        bmesh.ops.recalc_face_normals(bm,faces=list(bm.faces));bm.to_mesh(obj.data);bm.free()
    if name=='forearm':
        # Bend the part's centerline to the established elbow/wrist/palm path.
        for v in obj.data.vertices:
            z=v.co.z
            if z>=.929: x=.346-(.346-.300)*min(1,(z-.929)/.146)
            else:x=.351
            # Fill out the forearm; leave the wrist circumference compatible
            # with the enlarged hand, then grow to the elbow.
            volume=1.15+.09*smooth((z-.929)/.11)
            v.co.x=v.co.x*volume+x;v.co.y=v.co.y*volume-.022
            # The generated bracer's broad upper cap protruded through the
            # sleeve. Tuck that hidden end into its opening, keeping the
            # visible wrist/armor silhouette and source UVs intact.
            tuck=smooth((z-1.025)/.045)
            v.co.x=x+(v.co.x-x)*(1-.25*tuck)-.020*tuck
            v.co.y=-.022+(v.co.y+.022)*(1-.25*tuck)+.023*tuck
            # Extend the hidden cap to the actual elbow rather than ending
            # at the angled edge of the sleeve.
            v.co.z+=.030*tuck
        # Replace fused image-generated fingers with the existing articulated
        # hand topology; the source GLB and source views remain untouched.
        bm=bmesh.new();bm.from_mesh(obj.data)
        bmesh.ops.bisect_plane(bm,geom=list(bm.verts)+list(bm.edges)+list(bm.faces),dist=.000001,plane_co=(0,0,.924),plane_no=(0,0,1),clear_inner=True,clear_outer=False)
        bm.to_mesh(obj.data);bm.free()
    if name=='head':
        group=obj.vertex_groups.new(name='HairSurfacePolish')
        for v in obj.data.vertices:
            if v.co.z>1.615 or (v.co.z>1.55 and v.co.y>-.025):
                group.add([v.index],1,'REPLACE')
        mod=obj.modifiers.new('Smooth generated hair ridges','SMOOTH');mod.factor=.85;mod.iterations=8;mod.vertex_group=group.name
        bpy.ops.object.modifier_apply(modifier=mod.name)
    if name=='boot':
        for v in obj.data.vertices:v.co.x+=.153;v.co.y-=.055
    texdir=ASSET/'Textures';texdir.mkdir(exist_ok=True)
    for i,material in enumerate(obj.data.materials):
        if material.name=='Zero07_SleeveLining':continue
        material.name=f'Zero07_{name}_{i:02}'
        for node in material.node_tree.nodes:
            if node.type=='BSDF_PRINCIPLED':
                node.inputs['Roughness'].default_value=.68 if name=='head' else .8
                node.inputs['Metallic'].default_value=0
            if node.type=='TEX_IMAGE' and node.image:
                img=node.image; img.name=f'Zero07_{name}_BaseColor'
                img.filepath_raw=str(texdir/f'{name}_BaseColor.png');img.file_format='PNG';img.save();img.pack()
    obj['part']=name
    obj['source']='Parts/'+name+'/HunyuanSource/textured_mesh.glb'
    report['parts'][name]={'sourceTriangles':source_triangles,'removedFloaterVertices':removed,'height':height,'bottom':bottom}
    return obj


def blend(a,b,t):
    t=smooth(t)
    return {a:1-t,b:t}


def bind(obj,part,side='R'):
    obj['part']=part
    for g in list(obj.vertex_groups):obj.vertex_groups.remove(g)
    groups={}
    for v in obj.data.vertices:
        p=v.co; z=p.z; ax=abs(p.x); s='R' if p.x>=0 else 'L'
        if part in ('head','hair'): w=blend('Neck','Head',(z-1.435)/.055)
        elif part=='torso':
            if z>1.385:w=blend('Chest','Neck',(z-1.385)/.06)
            elif z<1.095:w=blend('Pelvis','Spine',(z-.965)/.13)
            else:w=blend('Spine','Chest',(z-1.09)/.19)
            region=obj.data.attributes['SleeveRegion'].data[v.index].value
            sleeve=smooth((1.385-z)/.080) if region else 0
            elbow=smooth((1.16-z)/.095)
            w={k:weight*(1-sleeve) for k,weight in w.items()}
            w['Arm.'+s]=sleeve*(1-elbow)
            w['Forearm.'+s]=sleeve*elbow
        elif part=='pants':
            if z>.855:w=blend('Leg.'+s,'Pelvis',(z-.855)/.095)
            elif z>.455:w=blend('Shin.'+s,'Leg.'+s,(z-.455)/.105)
            else:w={'Shin.'+s:1}
        elif part=='boot':
            w=blend('Foot.'+side,'Shin.'+side,(z-.13)/.11)
        elif part=='forearm':
            if z>.94:w=blend('Forearm.'+side,'Arm.'+side,(z-1.065)/.095)
            elif z>.862:w=blend('Hand.'+side,'Forearm.'+side,(z-.91)/.04)
            else:
                # Classify fingers by their rest bone distances. Only the hand
                # neighborhood is eligible; no opposite-hand or torso weights.
                candidates=[b for b in rig.data.bones if b.name.endswith('.'+side) and any(b.name.startswith(f+'.') for f in ('Index','Middle','Ring','Little','Thumb'))]
                def distance(b):
                    a=b.head_local;delta=b.tail_local-a
                    t=max(0,min(1,(p-a).dot(delta)/delta.length_squared))
                    return (p-a-delta*t).length
                nearest=sorted(candidates,key=distance)[:2]
                inv=[1/max(.003,distance(b))**3 for b in nearest]
                total=sum(inv)
                w={b.name:q/total for b,q in zip(nearest,inv)}
                hand=smooth((z-.835)/.027)
                w={k:q*(1-hand) for k,q in w.items()};w['Hand.'+side]=hand
        elif part=='holster':w={'Shin.R':1}
        else:w={'Pelvis':1}
        total=sum(w.values())
        for name,value in w.items():
            if value<=1e-6:continue
            group=groups.get(name)
            if group is None:group=obj.vertex_groups.new(name=name);groups[name]=group
            group.add([v.index],value/total,'REPLACE')
    obj.parent=rig
    mod=obj.modifiers.new('Zero shared skeleton','ARMATURE');mod.object=rig
    mod.use_deform_preserve_volume=False
    obj['bound_at_generation']=True
    all_meshes.append(obj)


for name in available:
    obj=import_part(name)
    bind(obj,name)
    companions=[obj]
    if name in ('forearm','boot'):
        obj.name+='_'+ 'R'
        other=obj.copy();other.data=obj.data.copy();other.name=obj.name[:-1]+'L'
        scene.collection.objects.link(other)
        for mod in list(other.modifiers):other.modifiers.remove(mod)
        for v in other.data.vertices:v.co.x=-v.co.x
        bm=bmesh.new();bm.from_mesh(other.data)
        bmesh.ops.reverse_faces(bm,faces=list(bm.faces));bm.to_mesh(other.data);bm.free()
        bind(other,name,'L');companions.append(other)
    select([rig]+companions)
    bpy.ops.export_scene.gltf(filepath=str(ASSET/'Parts'/name/'rigged.glb'),export_format='GLB',use_selection=True,export_animations=False)

if 'forearm' in available:
    hands=build_hands(rig,hand_transforms);all_meshes.extend(hands)
    report['handRefinement']='Continuous palm/thumb/finger surfaces, anatomical rest alignment, shared wrist blend, calibrated wrist poses'
    select([rig]+hands+[o for o in all_meshes if o.get('part')=='forearm'])
    bpy.ops.export_scene.gltf(filepath=str(ASSET/'Parts/forearm/rigged.glb'),export_format='GLB',use_selection=True,export_animations=False)

if opts.final:
    # Retain the source costume's two independent waist blades; no regeneration
    # of a thin blade fused into a leg, and preserve editable object boundaries.
    with bpy.data.libraries.load(str(ROOT/'Blender/Characters/ZeroHighDetail_v06.blend'),link=False) as (src,dst):
        dst.objects=[n for n in src.objects if n.startswith(('Z02_Knife_Grip','Z02_Knife_Guard','Z02_Knife_Scabbard','Z02_Grip_Binding'))]
    for old in dst.objects:
        if old is None:continue
        scene.collection.objects.link(old)
        old.name='Zero07_'+old.name
        original_basis=old.matrix_basis.copy();old.parent=None;old.matrix_parent_inverse.identity()
        old.data.transform(original_basis);old.matrix_basis.identity()
        bind(old,'accessory')
        other=old.copy();other.data=old.data.copy();other.name=old.name+'_opposite'
        scene.collection.objects.link(other)
        for mod in list(other.modifiers):other.modifiers.remove(mod)
        for v in other.data.vertices:v.co.x=-v.co.x
        bm=bmesh.new();bm.from_mesh(other.data);bmesh.ops.reverse_faces(bm,faces=list(bm.faces));bm.to_mesh(other.data);bm.free()
        bind(other,'accessory')
    # A simple separate boot sleeve follows the game's established shin mount.
    leather=bpy.data.materials.new('Zero07_HolsterLeather');leather.diffuse_color=(.045,.037,.03,1)
    leather.use_nodes=True
    leather.node_tree.nodes['Principled BSDF'].inputs['Base Color'].default_value=(.045,.037,.03,1)
    leather.node_tree.nodes['Principled BSDF'].inputs['Roughness'].default_value=.85
    for name,loc,size in [('back',(.245,.035,.245),(.065,.018,.16)),('outer',(.275,0,.245),(.012,.07,.16)),('inner',(.216,0,.245),(.012,.07,.16)),('base',(.245,0,.17),(.065,.07,.012))]:
        bpy.ops.mesh.primitive_cube_add(size=1,location=loc)
        obj=bpy.context.object;obj.name='Zero07_BootHolster_'+name;obj.dimensions=size
        select([obj]);bpy.ops.object.transform_apply(location=True,rotation=True,scale=True)
        bevel=obj.modifiers.new('Soft leather edges','BEVEL');bevel.width=.003;bevel.segments=2
        bpy.ops.object.modifier_apply(modifier=bevel.name)
        obj.data.materials.append(leather);bind(obj,'holster')

# Bake a relaxed rest stance into both cloth and bones. The previous wide
# A-pose made the thick sleeves appear to sit on outward-bent thin arms.
# Retain joint lengths and use existing weights to transition at the armpit.
for side,sign in [('L',-1),('R',1)]:
    arm=rig.pose.bones['Arm.'+side]
    pivot=arm.head.copy()
    turn=Matrix.Rotation(math.radians(sign*8),4,'Y')
    arm.matrix=Matrix.Translation(pivot)@turn@Matrix.Translation(-pivot)@arm.matrix
    bpy.context.view_layer.update()
for obj in all_meshes:
    bpy.context.view_layer.objects.active=obj
    for mod in list(obj.modifiers):
        if mod.type=='ARMATURE':bpy.ops.object.modifier_apply(modifier=mod.name)
select([rig]);bpy.ops.object.mode_set(mode='POSE');bpy.ops.pose.armature_apply(selected=False);bpy.ops.object.mode_set(mode='OBJECT')
for obj in all_meshes:
    mod=obj.modifiers.new('Zero shared skeleton','ARMATURE');mod.object=rig
    mod.use_deform_preserve_volume=False
if 'head' in available:
    shorten_neck(rig,bpy.data.objects['Zero07_head'])
    refine_chin(rig,bpy.data.objects['Zero07_head'])
    if (ASSET/'Parts/lower_face/HunyuanSource/generation.json').exists():
        replace_lower_face(rig,bpy.data.objects['Zero07_head'],asset=ASSET)
        report['lowerFaceRegeneration']=json.loads((ASSET/'Parts/lower_face/assembly.json').read_text(encoding='utf-8'))
for name in available:
    parts=[o for o in all_meshes if o.get('part')==name or (name=='forearm' and o.get('part')=='hand')]
    select([rig]+parts)
    bpy.ops.export_scene.gltf(filepath=str(ASSET/'Parts'/name/'rigged.glb'),export_format='GLB',use_selection=True,export_animations=False)
report['restRefinement']='Upper sleeves +18%, forearms +15-24%; arms relaxed inward 8 degrees; hidden elbow caps extended and sleeve weights isolated'
report['bootAlignment']='Calf trousers shifted outward up to 35 mm to shared shin/boot centers, smoothly fading into thighs'
report['torsoTopology']='Fused sleeve/body bridges separated into three capped surface islands; independent sleeve and torso weights'
report['neckRefinement']='Neck shortened 25 mm; neck base blended into collar; face/hair proportions and existing action curves retained'
if 'head' in available:
    report['chinRefinement']=bpy.data.objects['Zero07_head']['chin_refinement']

with bpy.data.libraries.load(str(ROOT/'Blender/Characters/ZeroV04Game.blend'),link=False) as (src,dst):
    dst.actions=[n for n in src.actions if n in ('Idle','Walk','Run','ArmedIdle','JumpStart','JumpLoop','JumpLand')]
for action in dst.actions:
    action.use_fake_user=True
    # The old actions cancel the old slanted forearm frame at the wrist. That
    # correction bends the newly aligned hand off-axis. Author wrist-local
    # pronation directly, with no lateral break in the forearm/hand centerline.
    for layer in action.layers:
        for strip in layer.strips:
            for bag in strip.channelbags:
                for curve in bag.fcurves:
                    for side,sign in [('L',-1),('R',1)]:
                        if curve.data_path==f'pose.bones["Hand.{side}"].rotation_euler':
                            value=math.radians(sign*25) if curve.array_index==1 else 0
                            for key in curve.keyframe_points:
                                key.co.y=value;key.handle_left.y=value;key.handle_right.y=value
                        for finger in ('Index','Middle','Ring','Little','Thumb'):
                            for joint in range(1,4):
                                if curve.data_path!=f'pose.bones["{finger}.{joint:02}.{side}"].rotation_euler':continue
                                curls=(6,10,7)
                                if action.name in ('Walk','JumpStart','JumpLoop','JumpLand'):curls=(12,18,10)
                                if action.name=='Run':curls=(45,65,35)
                                if action.name=='ArmedIdle':curls=(42,62,35) if finger!='Index' else (20,30,20)
                                if finger=='Thumb':curls=(22,28,15) if action.name in ('Run','ArmedIdle') else (10,12,7)
                                value=math.radians(-curls[joint-1]) if curve.array_index==0 else 0
                                for key in curve.keyframe_points:
                                    key.co.y=value;key.handle_left.y=value;key.handle_right.y=value
rig.animation_data_create()
open_idle_arms(rig)
report['idleAnimationRefinement']='Idle upper arms opened 18 degrees relative to inherited clip; rest pose and other source actions retained'
rig.animation_data.action=None
socket=bpy.data.objects.new('WeaponSocket',None);scene.collection.objects.link(socket)
socket.parent=rig;socket.parent_type='BONE';socket.parent_bone='Hand.R'
bpy.context.view_layer.update()
hand=rig.data.bones['Hand.R']
socket.matrix_world.translation=hand.head_local.lerp(hand.tail_local,.70)+Vector((0,-.009,0))
for obj in all_meshes:
    assert obj.find_armature()==rig,obj.name
    assert obj.data.uv_layers or obj['part'] in ('accessory','holster','hair','hand'),obj.name
    for v in obj.data.vertices:
        assert all(math.isfinite(c) for c in v.co)
        assert abs(sum(g.weight for g in v.groups)-1)<.0001,(obj.name,v.index)
    obj.data.calc_loop_triangles()
report['meshCount']=len(all_meshes)
report['triangles']=sum(len(o.data.loop_triangles) for o in all_meshes)
report['actions']=[a.name for a in dst.actions]
report['weights']='Every vertex normalized and bound to the shared armature'
select([rig]+all_meshes+[socket])
bpy.ops.export_scene.gltf(filepath=str(ASSET/'ZeroModular_v07.glb'),export_format='GLB',use_selection=True,export_animations=False)
bpy.ops.export_scene.fbx(filepath=str(ASSET/'ZeroModular_v07.fbx'),use_selection=True,object_types={'MESH','ARMATURE','EMPTY'},axis_forward='-Z',axis_up='Y',add_leaf_bones=False,bake_anim=False,path_mode='COPY',embed_textures=False)
scene.world=bpy.data.worlds.new('Zero07 Studio');scene.world.use_nodes=True
scene.world.node_tree.nodes['Background'].inputs[0].default_value=(.18,.20,.24,1)
scene.world.node_tree.nodes['Background'].inputs[1].default_value=.6
for name,loc,power,size in [('Key',(-3,-4,5),400,4),('Fill',(3,-2,3),250,3),('Rim',(0,3,3),400,3)]:
    ld=bpy.data.lights.new(name,'AREA');ld.energy=power;ld.shape='DISK';ld.size=size
    light=bpy.data.objects.new(name,ld);scene.collection.objects.link(light);light.location=loc
    light.rotation_euler=(Vector((0,0,1))-light.location).to_track_quat('-Z','Y').to_euler()
cd=bpy.data.cameras.new('ReviewCamera');cam=bpy.data.objects.new('ReviewCamera',cd);scene.collection.objects.link(cam);scene.camera=cam
cd.type='ORTHO';cd.ortho_scale=2
scene.render.engine='CYCLES';scene.cycles.samples=16
scene.render.resolution_x=720;scene.render.resolution_y=1000;scene.render.resolution_percentage=100
scene.view_settings.view_transform='AgX'
scene.render.image_settings.file_format='PNG'
review=ASSET/'Review';review.mkdir(exist_ok=True)
def render(name,loc,target=(0,0,.865),scale=2):
    cam.location=loc;cam.rotation_euler=(Vector(target)-cam.location).to_track_quat('-Z','Y').to_euler();cd.ortho_scale=scale
    scene.render.filepath=str(review/(name+'.png'));bpy.ops.render.render(write_still=True)
if opts.render:
    for name,loc in {'front':(0,-5,.865),'back':(0,5,.865),'left':(-5,0,.865),'right':(5,0,.865),'hero':(3,-5,2.3)}.items():render(name,loc)
    if 'head' in available:
        render('face',(0,-5,1.555),(0,0,1.555),.40)
        render_neck_review(rig,review)
        render_chin_review(rig,review)
    if 'boot' in available:
        render('boots-front',(0,-3,.24),(0,0,.24),.60)
        render('boots-back',(0,3,.24),(0,0,.24),.60)
    if 'forearm' in available:
        center=rig.data.bones['Hand.R'].head_local.lerp(rig.data.bones['Hand.R'].tail_local,.75)
        render('hand-open',center+Vector((.20,-1,.04)),center,.25)
        render('arm-rest-front',(.29,-2,1.12),(.29,0,1.12),.60)
        render('arm-rest-back',(.29,2,1.12),(.29,0,1.12),.60)
        # A raised-arm inspection exposes chest panels accidentally assigned
        # to sleeve bones; rest-only review cannot catch this failure.
        for side,sign in [('L',-1),('R',1)]:
            upper=rig.pose.bones['Arm.'+side];lower=rig.pose.bones['Forearm.'+side]
            for bone,direction in ((upper,Vector((-sign*.08,-.19,.065))),
                                   (lower,Vector((-sign*.08,-.15,.072)))):
                q=(bone.tail-bone.head).rotation_difference(direction)
                head=bone.head.copy()
                bone.matrix=Matrix.Translation(head)@q.to_matrix().to_4x4()@Matrix.Translation(-head)@bone.matrix
                bpy.context.view_layer.update()
        render('arms-raised-front',(1,-3,1.5),(0,0,1.18),.85)
        render('arms-raised-side',(3,0,1.4),(0,0,1.18),.85)
        for bone in rig.pose.bones:bone.matrix_basis.identity()
        bpy.context.view_layer.update()
    for action_name in ('Idle','Walk','Run'):
        action=bpy.data.actions.get(action_name)
        if action:
            rig.animation_data.action=action
            if action.slots:rig.animation_data.action_slot=action.slots[0]
            scene.frame_set(8);bpy.context.view_layer.update()
            render(action_name.lower(),(3,-5,2.3))
            if action_name=='Idle':render('idle-front',(0,-5,1.1))
            if action_name=='Run':
                hand=rig.pose.bones['Hand.R'].head
                render('hand-fist',hand+Vector((.25,-.6,.2)),hand+Vector((0,0,-.03)),.23)
    action=bpy.data.actions.get('ArmedIdle')
    if opts.render and action:
        rig.animation_data.action=action
        if action.slots:rig.animation_data.action_slot=action.slots[0]
        scene.frame_set(8);bpy.context.view_layer.update()
        hand=rig.pose.bones['Hand.R'].head
        render('hand-grip',hand+Vector((.25,-.6,.2)),hand+Vector((0,0,-.03)),.23)
    rig.animation_data.action=None
    for bone in rig.pose.bones:bone.matrix_basis.identity()
    scene.frame_set(1)
cam.location=(3,-5,2.3);cam.rotation_euler=(Vector((0,0,.865))-cam.location).to_track_quat('-Z','Y').to_euler();cd.ortho_scale=2
select([rig])
bpy.ops.wm.save_as_mainfile(filepath=str(ASSET/'ZeroModular_v07.blend'))
(ASSET/'model-report.json').write_text(json.dumps(report,indent=2),encoding='utf-8')
print('ZERO_MODULAR_BOUND',json.dumps(report),flush=True)
