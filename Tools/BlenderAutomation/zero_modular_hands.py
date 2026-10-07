"""Rounded anatomical fingerless gloves fitted to Zero's existing finger rig."""
import math
import bpy
import bmesh
from mathutils import Vector, Matrix
from zero_articulation import smooth


def material(name,color,roughness):
    mat=bpy.data.materials.get(name) or bpy.data.materials.new(name)
    mat.use_nodes=True
    shader=mat.node_tree.nodes['Principled BSDF']
    shader.inputs['Base Color'].default_value=(*color,1)
    shader.inputs['Roughness'].default_value=roughness
    return mat


def surface(name,rings,mat):
    count=len(rings[0]);vertices=[p for ring in rings for p in ring]
    faces=[tuple(reversed(range(count)))]
    for j in range(len(rings)-1):
        for k in range(count):faces.append((j*count+k,j*count+(k+1)%count,(j+1)*count+(k+1)%count,(j+1)*count+k))
    faces.append(tuple(range((len(rings)-1)*count,len(rings)*count)))
    mesh=bpy.data.meshes.new(name);mesh.from_pydata(vertices,[],faces);mesh.update()
    bm=bmesh.new();bm.from_mesh(mesh);bmesh.ops.recalc_face_normals(bm,faces=list(bm.faces));bm.to_mesh(mesh);bm.free()
    obj=bpy.data.objects.new(name,mesh);bpy.context.scene.collection.objects.link(obj)
    obj.data.materials.append(mat)
    for polygon in mesh.polygons:polygon.use_smooth=True
    return obj


def bind(obj,rig,kind,side):
    groups={}
    for vertex in obj.data.vertices:
        z=vertex.co.z
        if kind=='palm':
            forearm=smooth((z-.91)/.04)
            weights={'Hand.'+side:1-forearm,'Forearm.'+side:forearm}
        elif kind.startswith('finger'):
            finger=kind.split(':')[1]
            length={'Index':.051,'Middle':.063,'Ring':.060,'Little':.048}[finger]
            t=max(0,min(2,(.85-z)/length*3-.5));j=min(1,int(t));distal=smooth(t-j)
            weights={f'{finger}.{j+1:02}.{side}':1-distal,f'{finger}.{j+2:02}.{side}':distal}
            palm=smooth((z-.847)/.013)
            weights={k:w*(1-palm) for k,w in weights.items()};weights['Hand.'+side]=palm
        else:
            t=max(0,min(2,(.884-z)/.042*3-.35));j=min(1,int(t));f=smooth(t-j)
            weights={f'Thumb.{j+1:02}.{side}':1-f,f'Thumb.{j+2:02}.{side}':f}
            palm=smooth((z-.873)/.012)
            weights={k:w*(1-palm) for k,w in weights.items()};weights['Hand.'+side]=palm
        for name,weight in weights.items():
            if weight<1e-6:continue
            group=groups.get(name)
            if group is None:group=obj.vertex_groups.new(name=name);groups[name]=group
            group.add([vertex.index],weight,'REPLACE')
    obj.parent=rig
    mod=obj.modifiers.new('Shared hand skeleton','ARMATURE');mod.object=rig
    obj['part']='hand';obj['bound_at_generation']=True
    obj['source']='Anatomical palm rebuild aligned to existing Zero finger bones'


def fuller_hand(point, side):
    """Widen the entire hand (including finger spacing), tapering at the wrist."""
    p=point.copy();sign=1 if side=='R' else -1
    amount=smooth((.929-p.z)/.029)
    p.x=sign*(.347+(sign*p.x-.347)*(1+.22*amount))
    p.y=-.025+(p.y+.025)*(1+.40*amount)
    p.z=.929+(p.z-.929)*(1+.08*amount)
    return p


def align_skeleton(rig):
    """Align the whole hand rest frame with the forearm, retaining joint rolls."""
    transforms={}
    bpy.context.view_layer.objects.active=rig
    bpy.ops.object.mode_set(mode='EDIT')
    for side in ('L','R'):
        arm=rig.data.edit_bones['Forearm.'+side]
        hand=rig.data.edit_bones['Hand.'+side]
        # Shape joints and mesh with the same mapping; do not leave thin-hand
        # finger pivots behind inside the enlarged palm.
        for bone in [hand]+list(hand.children_recursive):
            bone.head=fuller_hand(bone.head,side)
            bone.tail=fuller_hand(bone.tail,side)
        pivot=hand.head.copy()
        q=(hand.tail-hand.head).rotation_difference(arm.tail-arm.head)
        transform=Matrix.Translation(pivot)@q.to_matrix().to_4x4()@Matrix.Translation(-pivot)
        for bone in [hand]+list(hand.children_recursive):bone.transform(transform)
        transforms[side]=transform
    bpy.ops.object.mode_set(mode='OBJECT')
    return transforms


def build(rig,transforms):
    leather=material('Zero07_SoftGlove',(.023,.028,.033),.68)
    skin=material('Zero07_ThumbSkin',(.64,.43,.31),.58)
    objects=[]
    for side,sign in [('L',-1),('R',1)]:
        # Narrow oval wrist, broad thenar/metacarpal region, rounded knuckle line.
        profile=[(.962,.345,.020,.012),(.950,.345,.021,.012),(.935,.346,.022,.013),(.928,.346,.023,.013),(.918,.347,.027,.014),
                 (.902,.349,.032,.016),(.883,.350,.035,.0155),(.863,.347,.034,.013),
                 (.852,.347,.033,.0105),(.848,.347,.031,.0095)]
        rings=[]
        for z,x,rx,ry in profile:
            ring=[]
            for i in range(24):
                a=i*math.tau/24;c=math.cos(a);s=math.sin(a)
                across=math.copysign(abs(c)**.8,c)
                depth=math.copysign(abs(s)**.8,s)
                # Thenar pad is part of the palm silhouette, not a block stuck on it.
                pad=.003*math.exp(-((z-.887)/.019)**2)*max(0,across)
                ring.append((sign*(x+rx*across+pad),-.025+ry*depth,z))
            rings.append(ring)
        palm=surface('Zero07_AnatomicalPalm_'+side,rings,leather)
        bpy.context.view_layer.objects.active=palm
        mod=palm.modifiers.new('Rounded palm surface','SUBSURF');mod.levels=2
        bpy.ops.object.modifier_apply(modifier=mod.name)
        bind(palm,rig,'palm',side);objects.append(palm)
        for index,finger in enumerate(('Index','Middle','Ring','Little')):
            x=.371-index*.016
            length=(.051,.063,.060,.048)[index]
            skinrings=[]
            for j in range(33):
                t=j/32;z=.852-(length+.002)*t
                # Soft knuckles, mildly flexed resting profile, rounded fingertip.
                radius=((.0068,.0070,.0067,.0058)[index]-.0008*t)*(1+.025*math.cos(t*math.tau*2))
                if t>.84:radius*=math.sqrt(max(.012,1-((t-.84)/.16)**2))
                cy=-.020-.0015*math.sin(t*math.pi)
                skinrings.append([(sign*(x+radius*math.cos(i*math.tau/20)),cy+radius*.88*math.sin(i*math.tau/20),z) for i in range(20)])
            digit=surface(f'Zero07_AnatomicalFinger_{finger}_{side}',skinrings,skin)
            bind(digit,rig,'finger:'+finger,side);objects.append(digit)
            rings=[]
            for z,radius in [(.861,.009),(.855,.008),(.848,.007),(.844,.0068)]:
                rings.append([(sign*(x+radius*math.cos(i*math.tau/16)),-.025+radius*.85*math.sin(i*math.tau/16),z) for i in range(16)])
            cuff=surface(f'Zero07_FingerlessCuff_{finger}_{side}',rings,leather)
            bind(cuff,rig,'finger:'+finger,side);objects.append(cuff)
        # Curved thumb and a flared glove opening overlap the thenar pad.
        for label,top,bottom,mat in [('Thumb',.890,.840,skin),('ThumbCuff',.892,.872,leather)]:
            rings=[]
            for j in range(13):
                t=j/12;z=top+(bottom-top)*t
                x=.377+(.894-z)*.37
                radius=(.0115 if label=='ThumbCuff' else .0098)*(1-.25*t)
                if label=='Thumb' and t>.82:radius*=max(.15,math.sqrt(max(.02,1-((t-.82)/.18)**2)))
                rings.append([(sign*(x+radius*math.cos(i*math.tau/20)),-.022+radius*.9*math.sin(i*math.tau/20),z) for i in range(20)])
            thumb=surface('Zero07_'+label+'_'+side,rings,mat)
            bind(thumb,rig,'thumb',side);objects.append(thumb)
    # Union before skinning: palm, webbing and digits share one surface. Material
    # boundaries replace intersecting cuff shells, so flexion cannot unzip them.
    result=[]
    side_pieces={side:[o for o in objects if o.name.endswith('_'+side)] for side in ('L','R')}
    for side,sign in [('L',-1),('R',1)]:
        pieces=side_pieces[side]
        bpy.ops.object.select_all(action='DESELECT')
        for obj in pieces:
            obj.select_set(True)
            for mod in list(obj.modifiers):obj.modifiers.remove(mod)
        bpy.context.view_layer.objects.active=pieces[0]
        bpy.ops.object.join()
        obj=bpy.context.object;obj.name='Zero07_ContinuousHand_'+side
        for group in list(obj.vertex_groups):obj.vertex_groups.remove(group)
        remesh=obj.modifiers.new('Continuous anatomical surface','REMESH')
        remesh.mode='VOXEL';remesh.voxel_size=.0011;remesh.use_smooth_shade=True
        bpy.ops.object.modifier_apply(modifier=remesh.name)
        polish=obj.modifiers.new('Soften webbing','SMOOTH');polish.factor=.55;polish.iterations=4
        bpy.ops.object.modifier_apply(modifier=polish.name)
        # Cut material seams into topology instead of stair-stepping across
        # voxel faces. These are color boundaries on the same closed surface.
        bm=bmesh.new();bm.from_mesh(obj.data)
        for point,normal in [((0,0,.842),(0,0,1)),((0,0,.870),(0,0,1)),((sign*.384,0,0),(1,0,0))]:
            bmesh.ops.bisect_plane(bm,geom=list(bm.verts)+list(bm.edges)+list(bm.faces),dist=.0000001,plane_co=point,plane_no=normal)
        bm.to_mesh(obj.data);bm.free()
        obj.data.materials.clear();obj.data.materials.append(leather);obj.data.materials.append(skin)
        def nearest_digit(p):
            x=sign*p.x;z=p.z
            thumb_a=Vector((.379,-.024,.884));thumb_b=Vector((.397,-.022,.840))
            v=Vector((x,p.y,z));d=thumb_b-thumb_a
            thumb_distance=(v-thumb_a-d*max(0,min(1,(v-thumb_a).dot(d)/d.length_squared))).length
            i=min(range(4),key=lambda i:abs(x-(.371-i*.016)))
            finger_distance=(v-Vector((.371-i*.016,-.020,min(.85,z)))).length
            return 'Thumb' if thumb_distance<finger_distance else ('Index','Middle','Ring','Little')[i]
        for poly in obj.data.polygons:
            center=sum((obj.data.vertices[i].co for i in poly.vertices),Vector())/len(poly.vertices)
            poly.material_index=int(center.z<.842 or (sign*center.x>.384 and center.z<.870))
            poly.use_smooth=True
        groups={}
        for v in obj.data.vertices:
            x=sign*v.co.x;z=v.co.z
            if x>.381 and z<.887:
                top=.884;length=.042;finger='Thumb';blendtop=.888;blendbottom=.871
            elif z<.862:
                i=min(range(4),key=lambda i:abs(x-(.371-i*.016)))
                finger=('Index','Middle','Ring','Little')[i]
                top=.85;length=(.051,.063,.060,.048)[i];blendtop=.86;blendbottom=.846
            else:finger=None
            if finger:
                # Blend near each actual hinge, keeping phalanx shafts rigid.
                t=(top-z)/length*3
                if t<1:
                    j=1;f=smooth((t-.72)/.56)
                else:
                    j=2;f=smooth((t-1.72)/.56)
                w={f'{finger}.{j:02}.{side}':1-f,f'{finger}.{j+1:02}.{side}':f}
                palm=smooth((z-blendbottom)/(blendtop-blendbottom))
                if finger=='Thumb':palm=1-(1-palm)*smooth((x-.381)/.013)
                w={k:value*(1-palm) for k,value in w.items()};w['Hand.'+side]=palm
            else:
                forearm=smooth((z-.91)/.04)
                w={'Hand.'+side:1-forearm,'Forearm.'+side:forearm}
            for name,value in w.items():
                if value<=0:continue
                if name not in groups:groups[name]=obj.vertex_groups.new(name=name)
                groups[name].add([v.index],value,'REPLACE')
            v.co=transforms[side]@fuller_hand(v.co,side)
        mod=obj.modifiers.new('Continuous hand skin','ARMATURE');mod.object=rig
        obj.parent=rig;obj['part']='hand';obj['bound_at_generation']=True
        obj['proportion_refinement']='Width +22%, depth +40%, length +8%; wrist tapered; joints matched'
        result.append(obj)
    return result
