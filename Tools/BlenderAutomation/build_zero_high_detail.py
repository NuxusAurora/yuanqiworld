"""Editable high-detail character reconstruction from the v04 proportion blockout.

Curved volume meshes, tailored cloth, face relief and hardware are modelled here;
the preserved v04 file supplies placement only. Render the actual asset for review.
"""
import bpy
import bmesh
import math
import json
import sys
from pathlib import Path
from mathutils import Matrix, Vector

ROOT=Path(__file__).resolve().parents[2]
OUT=ROOT/'Blender/Characters'
TAU=math.tau
COL=None
M={}


def material(name,color,rough=.6,metal=0,grain=0):
    m=bpy.data.materials.new('Z06_'+name)
    m.diffuse_color=(*color,1)
    m.use_nodes=True
    bs=next(n for n in m.node_tree.nodes if n.type=='BSDF_PRINCIPLED')
    bs.inputs['Base Color'].default_value=(*color,1)
    bs.inputs['Roughness'].default_value=rough
    bs.inputs['Metallic'].default_value=metal
    bs.inputs['Specular IOR Level'].default_value=.22 if metal==0 else .5
    if grain:
        nodes=m.node_tree.nodes; links=m.node_tree.links
        tex=nodes.new('ShaderNodeTexNoise'); tex.inputs['Scale'].default_value=grain
        tex.inputs['Detail'].default_value=2
        bump=nodes.new('ShaderNodeBump'); bump.inputs['Strength'].default_value=.20
        bump.inputs['Distance'].default_value=.00012 if name=='Skin' else .00045
        links.new(tex.outputs['Fac'],bump.inputs['Height']); links.new(bump.outputs['Normal'],bs.inputs['Normal'])
        ramp=nodes.new('ShaderNodeValToRGB')
        ramp.color_ramp.elements[0].color=(*[c*.78 for c in color],1)
        ramp.color_ramp.elements[1].color=(*[c*1.15 for c in color],1)
        links.new(tex.outputs['Fac'],ramp.inputs[0]); links.new(ramp.outputs[0],bs.inputs['Base Color'])
    M[name]=m
    return m


def mesh(name,verts,faces,mat,bone='Spine',smooth=True):
    data=bpy.data.meshes.new(name)
    data.from_pydata(verts,[],faces); data.update()
    bm=bmesh.new(); bm.from_mesh(data)
    bmesh.ops.recalc_face_normals(bm,faces=list(bm.faces))
    bm.to_mesh(data); bm.free()
    obj=bpy.data.objects.new(name,data); COL.objects.link(obj)
    obj.data.materials.append(M[mat] if isinstance(mat,str) else mat)
    obj['deform_bone']=bone
    for p in data.polygons:p.use_smooth=smooth
    return obj


def subsurf(obj,level=1):
    m=obj.modifiers.new('Sculpt surface','SUBSURF'); m.levels=level; m.render_levels=level
    obj['game_subdivision']=min(1,level)
    return obj


def bevel(obj,width=.002,segments=3):
    m=obj.modifiers.new('Manufactured edge radius','BEVEL'); m.width=width; m.segments=segments
    m.limit_method='ANGLE'
    return obj


def pipe(name,points,radius,mat,bone='Spine',cyclic=False):
    d=bpy.data.curves.new(name,'CURVE'); d.dimensions='3D'; d.resolution_u=12
    d.bevel_depth=radius; d.bevel_resolution=3
    s=d.splines.new('POLY'); s.points.add(len(points)-1)
    for p,co in zip(s.points,points):p.co=(*co,1)
    s.use_cyclic_u=cyclic
    obj=bpy.data.objects.new(name,d); COL.objects.link(obj)
    d.materials.append(M[mat]); obj['deform_bone']=bone
    return obj


def cube(name,center,size,mat,bone='Spine',radius=.003):
    bpy.ops.mesh.primitive_cube_add(size=1,location=center)
    o=bpy.context.object; o.name=name; o.dimensions=size
    bpy.ops.object.transform_apply(location=False,rotation=False,scale=True)
    for c in list(o.users_collection): c.objects.unlink(o)
    COL.objects.link(o); o.data.materials.append(M[mat]); o['deform_bone']=bone
    bevel(o,radius)
    return o


def ellipsoid(name,center,scale,mat,bone='Head'):
    bpy.ops.mesh.primitive_uv_sphere_add(segments=32,ring_count=20,radius=1,location=center)
    o=bpy.context.object; o.name=name; o.scale=scale
    bpy.ops.object.transform_apply(location=False,rotation=False,scale=True)
    for c in list(o.users_collection):c.objects.unlink(o)
    COL.objects.link(o); o.data.materials.append(M[mat]); o['deform_bone']=bone
    for p in o.data.polygons:p.use_smooth=True
    return o


def bezier(points,t):
    a,b,c,d=map(Vector,points)
    return (1-t)**3*a+3*(1-t)**2*t*b+3*(1-t)*t*t*c+t**3*d


def hair_lock(name,controls,width,index):
    verts=[]; rings=23; sides=10
    for j in range(rings):
        t=j/(rings-1)*.98
        p=bezier(controls,t)
        tangent=(bezier(controls,min(1,t+.005))-bezier(controls,max(0,t-.005))).normalized()
        radial=(p-Vector((0,.014,1.61))).normalized()
        across=tangent.cross(radial).normalized(); normal=across.cross(tangent).normalized()
        w=width*(.35+.9*math.sin(math.pi*t)**.65)*(1-t)**.46
        depth=.0048*(1-t)**.65
        for k in range(sides):
            a=k*TAU/sides
            # A flattened lens section with shallow sculpted longitudinal ridges.
            cross=across*(w*math.cos(a))+normal*(depth*math.sin(a))
            cross+=normal*(.0009*math.cos(3*math.pi*math.cos(a))*math.sin(math.pi*t))
            verts.append(tuple(p+cross))
    tip=len(verts); verts.append(tuple(Vector(controls[-1])))
    faces=[tuple(reversed(range(sides)))]
    faces.extend((j*sides+k,j*sides+(k+1)%sides,(j+1)*sides+(k+1)%sides,(j+1)*sides+k) for j in range(rings-1) for k in range(sides))
    faces.extend(((rings-1)*sides+k,(rings-1)*sides+(k+1)%sides,tip) for k in range(sides))
    o=mesh(name,verts,faces,'HairHighlight' if index%5==0 else 'Hair','Head')
    return subsurf(o)


def build_head():
    head=bpy.data.objects['Z03_Head_Facial_Loops']
    head.data.materials.clear(); head.data.materials.append(M['Skin'])
    head['deform_bone']='Head'
    for v in head.data.vertices:
        x,y,z=v.co
        front=max(0,min(1,-y/.05))
        # Jaw taper, cheek volume and actual recessed eye sockets.
        if z<1.548: v.co.x*=.94
        socket=math.exp(-((abs(x)-.034)/.025)**2-((z-1.568)/.016)**2)
        cheek=math.exp(-((abs(x)-.045)/.026)**2-((z-1.535)/.022)**2)
        muzzle=math.exp(-(x/.025)**2-((z-1.502)/.020)**2)
        v.co.y+=front*(.004*socket-.0035*cheek-.002*muzzle)
    for p in head.data.polygons:p.use_smooth=True
    subsurf(head,2)
    for obj in list(COL.objects):
        if obj.name.startswith(('Z03_Hair','Z03_Crown','Z03_Fringe','Z03_Side','Z03_Temple','Z03_Sclera','Z03_Eye','Z03_Upper_Lid','Z03_Iris','Z03_Pupil','Z03_Brow','Z03_Nose','Z03_Lip','Z03_Ear')):
            bpy.data.objects.remove(obj,do_unlink=True)
    # Smooth scalp volume under overlapping locks; clipped above the eyebrows.
    verts=[]; n=72; rows=22
    for j in range(rows):
        for k in range(n):
            a=k*TAU/n
            theta=.025+j/(rows-1)*(2.28-.98*max(0,math.cos(a)))
            verts.append((.091*math.sin(theta)*math.sin(a),.011-.088*math.sin(theta)*math.cos(a),1.612+.105*math.cos(theta)))
    faces=[tuple(reversed(range(n)))] + [(j*n+k,j*n+(k+1)%n,(j+1)*n+(k+1)%n,(j+1)*n+k) for j in range(rows-1) for k in range(n)]
    cap=mesh('Z03_Hair_Fitted_Cap',verts,faces,'Hair','Head')
    # Orient open scalp outward explicitly.
    if max(cap.data.polygons,key=lambda p:p.center.z).normal.z<0:
        for p in cap.data.polygons:p.flip()
    for layer,(num,start,end) in enumerate(((15,.18,1.02),(18,.56,1.72),(19,.98,2.40))):
        for i in range(num):
            a=i*TAU/num+layer*.11
            if layer and math.cos(a)>.69:continue
            points=[]
            for t in (0,.34,.7,1):
                theta=start+(end-start)*t
                angle=a+.42*t+.08*math.sin(i*2.8)
                flare=1+.12*t*t
                x=.106*math.sin(theta)*math.sin(angle)*flare
                y=.013-.100*math.sin(theta)*math.cos(angle)*flare
                z=1.613+.122*math.cos(theta)+.015*math.sin(math.pi*t)+.007*math.sin(i*2.4)*t
                points.append((x,y,z))
            hair_lock(f'Z06_Hair_{layer}_{i:02}',points,.022+(i%3)*.002,i)
    for i in range(11):
        x=-.078+i*.0156
        endz=1.585+.016*math.sin(i*2.18)+abs(x)*.19
        hair_lock(f'Z06_Fringe_{i:02}',[(x*.54,.002,1.710),(x*.88,-.080,1.687),
                  (x-.013,-.099,1.628),(x-.015+.014*math.sin(i*2.6),-.080,endz)],.014+(i%3)*.003,i)
    for i in range(4):
        hair_lock(f'Z06_Crown_Sweep_{i}',[(-.035+i*.017,.016,1.701),(-.035+i*.017,.027,1.731),
                  (.008+i*.017,.026,1.752),(.032+i*.018,.020,1.747-i*.005)],.018,i)

    for side,s in [('L',-1),('R',1)]:
        cx=s*.035; cy=-.072; cz=1.565
        # Almond eye surface: curved, with a slanted outer corner, not a flat white disc.
        vs=[(cx,cy-.003,cz)]; N=64; layers=7
        for row in range(1,layers+1):
            r=row/layers
            for k in range(N):
                a=k*TAU/N; dx=.0225*r*math.cos(a)
                dz=(.0056 if math.sin(a)>0 else .0048)*r*math.sin(a)+s*dx*.12
                vs.append((cx+dx,cy-.003*(1-r*r),cz+dz))
        fs=[(0,1+k,1+(k+1)%N) for k in range(N)]
        fs.extend((1+(row-1)*N+k,1+(row-1)*N+(k+1)%N,1+row*N+(k+1)%N,1+row*N+k) for row in range(1,layers) for k in range(N))
        eye=mesh('Z03_Sclera_'+side,vs,fs,'EyeWhite','Head')
        if sum(p.normal.y for p in eye.data.polygons)>0:
            for p in eye.data.polygons:p.flip()
        for label,rx,rz,y,mat in [('Iris',.0065,.0052,-.076,'Iris'),('Pupil',.0029,.0038,-.0772,'Pupil')]:
            v=[(cx,y-.0006,cz)]+[(cx+rx*math.cos(k*TAU/48),y,cz+rz*math.sin(k*TAU/48)) for k in range(48)]
            o=mesh(f'Z03_{label}_{side}',v,[(0,1+(k+1)%48,1+k) for k in range(48)],mat,'Head')
            if sum(p.normal.y for p in o.data.polygons)>0:
                for p in o.data.polygons:p.flip()
        ellipsoid('Z06_Eye_Catchlight_'+side,(cx-.0015,-.0781,cz+.0029),(.00135,.0006,.00135),'EyeWhite')
        for upper in (True,False):
            points=[]
            for k in range(49):
                a=k*math.pi/48+(0 if upper else math.pi)
                dx=.0225*math.cos(a)
                z=cz+(.0056 if upper else .0048)*math.sin(a)+s*dx*.12
                points.append((cx+dx,-.0728,z))
            pipe(f'Z06_Lid_{side}_{upper}',points,.0013 if upper else .0009,'SkinShadow','Head')
            if upper:pipe('Z06_Lash_'+side,[(x,y-.001,z-.0005) for x,y,z in points],.00065,'Pupil','Head')
        brow=[]
        for k in range(20):
            t=k/19
            brow.append((s*(.012+.047*t),-.073+ .008*t,1.576+.009*t-.003*t*t))
        browmesh=mesh('Z06_Brow_'+side,[(x,y,z+dz*(.0018-.0011*i/19)) for i,(x,y,z) in enumerate(brow) for dz in (-1,1)],
             [(i*2,i*2+1,i*2+3,i*2+2) for i in range(19)],'Hair','Head')
        if sum(p.normal.y for p in browmesh.data.polygons)>0:
            for p in browmesh.data.polygons:p.flip()
        browmesh.modifiers.new('Brow volume','SOLIDIFY').thickness=.0006
        # Concha, helix and antihelix: separate readable ear folds.
        ear=ellipsoid('Z06_Ear_'+side,(s*.086,.005,1.549),(.012,.010,.028),'Skin')
        ellipsoid('Z06_Ear_Concha_'+side,(s*.095,-.002,1.549),(.0025,.006,.016),'SkinShadow')
        pipe('Z06_Ear_Helix_'+side,[(s*(.093+.003*math.sin(a)),.004+.008*math.cos(a),1.55+.024*math.sin(a)) for a in [k*TAU/64 for k in range(64)]],.002,'Skin','Head',True)

    # Sculpted nose surface attached along the bridge and alae.
    vs=[]; rows=24; cols=24
    bpy.context.view_layer.update()
    head_eval=head.evaluated_get(bpy.context.evaluated_depsgraph_get())
    for j in range(rows):
        t=j/(rows-1); z=1.523+.051*t
        for k in range(cols):
            u=-1+2*k/(cols-1); width=.004+.009*math.exp(-((t-.20)/.30)**2)
            relief=(.018*math.exp(-((t-.28)/.24)**2)+.009*math.exp(-((t-.66)/.32)**2))*(1-u*u)**1.2*math.sin(math.pi*t)**.35
            hit,location,_,_=head_eval.ray_cast(Vector((u*width,-.25,z)),Vector((0,1,0)))
            base=location.y if hit else -.072
            vs.append((u*width,base-.00025-relief,z))
    nose=mesh('Z03_Nose',vs,[(j*cols+k,j*cols+k+1,(j+1)*cols+k+1,(j+1)*cols+k) for j in range(rows-1) for k in range(cols-1)],'Skin','Head')
    if sum(p.normal.y for p in nose.data.polygons)>0:
        for p in nose.data.polygons:p.flip()
    for s in (-1,1):ellipsoid('Z06_Nostril_'+str(s),(s*.0083,-.0785,1.526),(.003,.0009,.0014),'SkinShadow')
    points=[]
    for k in range(48):
        x=-.019+.038*k/47
        z=1.502+.0012*math.cos(x/.019*math.pi)
        hit,location,_,_=head_eval.ray_cast(Vector((x,-.25,z)),Vector((0,1,0)))
        points.append((x,(location.y if hit else -.072)-.001,z))
    pipe('Z06_Lip_Seam',points,.00045,'LipShadow','Head')
    pipe('Z06_Lower_Lip',[(x,y+.0006,z-.0012) for x,y,z in points[4:-4]],.0008,'Lips','Head')
    # Retain a front-facing seam mesh for the game asset's normal regression test.
    lip=mesh('Z03_Lip_Seam',[(x,y-.0004,z+dz) for x,y,z in points for dz in (-.0003,.0003)],
         [(i*2,i*2+1,i*2+3,i*2+2) for i in range(len(points)-1)],'LipShadow','Head')
    if sum(p.normal.y for p in lip.data.polygons)>0:
        for p in lip.data.polygons:p.flip()


def build_cape():
    for obj in list(COL.objects):
        if obj.name.startswith(('Z03_Open_Front_Cape','Z03_Cape_Hem','Z03_Folded_Hood','Z03_Wrapped_Cowl')):
            bpy.data.objects.remove(obj,do_unlink=True)
    def surface(t,a):
        side=abs(math.sin(a)); back=max(0,-math.cos(a))
        width=.082+.290*math.sin(t*math.pi/2)**.33
        x=width*math.sin(a)
        y=-(.076+(.080+.053*back)*t)*math.cos(a)
        hem=1.400-.290*side-.570*back**2-.035*math.sin(a)*back
        z=1.426+(hem-1.426)*t
        fold=(.009*math.sin(11*a+2*t)+.003*math.sin(23*a-3*t))*t**.8
        x+=math.sin(a)*fold; y-=math.cos(a)*fold
        return (x,y,z+.004*math.sin(8*a)*math.sin(math.pi*t))
    rows=44; cols=100; amin=.10; amax=TAU-.20
    vs=[surface(j/(rows-1),amin+(amax-amin)*k/(cols-1)) for j in range(rows) for k in range(cols)]
    fs=[(j*cols+k,j*cols+k+1,(j+1)*cols+k+1,(j+1)*cols+k) for j in range(rows-1) for k in range(cols-1)]
    cape=mesh('Z03_Open_Front_Cape',vs,fs,'Cape')
    solid=cape.modifiers.new('Woven fabric thickness','SOLIDIFY');solid.thickness=.004
    # Broad inset hem trim follows the actual tailored surface.
    edge=[surface(1,amin+(amax-amin)*k/160) for k in range(161)]
    pipe('Z06_Cape_Bound_Edge',edge,.003,'Trim')
    for offset in (.956,.978):
        line=[surface(offset,amin+(amax-amin)*k/160) for k in range(161)]
        pipe('Z06_Cape_Seam_'+str(offset),line,.0006,'Thread')
    # Double-row visible stitches spaced along the outer edge.
    for k in range(110):
        a=amin+(amax-amin)*(k+.3)/110
        p=Vector(surface(.960,a));q=Vector(surface(.975,a+.008))
        pipe('Z06_Cape_Stitch_%03d'%k,[tuple(p),tuple(q)],.00043,'Thread')
    # Rolled scarf has a soft V at the chin and sloping crosswise folds.
    for band in range(3):
        vs=[]; N=80; R=8
        for j in range(R):
            t=j/(R-1)
            for k in range(N):
                a=k*TAU/N; front=max(0,math.cos(a))
                radius=1+.07*math.sin(t*math.pi)
                z=1.402+band*.019+t*.033-front*.028+.006*math.sin(2*a+band*.8)
                vs.append(((.073+band*.004)*math.sin(a)*radius,-(.071+band*.003)*math.cos(a)*radius,z))
        fs=[(j*N+k,j*N+(k+1)%N,(j+1)*N+(k+1)%N,(j+1)*N+k) for j in range(R-1) for k in range(N)]
        o=mesh('Z05_Folded_Neck_Wrap' if band==0 else f'Z06_Scarf_Fold_{band}',vs,fs,'Scarf')
        o.modifiers.new('Fabric thickness','SOLIDIFY').thickness=.003
    # Dropped hood with a central valley, lateral raised lip and pointed base.
    vs=[]; U=28; V=24
    for j in range(V):
        t=j/(V-1)
        for k in range(U):
            u=-1+2*k/(U-1)
            x=u*(.145*(1-t)+.028*t)
            y=.084+.065*math.sin(math.pi*t*.8)+.018*(1-u*u)+.006*math.sin(u*3*math.pi)*math.sin(math.pi*t)
            z=1.432-.22*t-.10*abs(u)**1.5*(1-t)+.020*abs(u)*math.sin(math.pi*t)
            vs.append((x,y,z))
    o=mesh('Z06_Folded_Hood',vs,[(j*U+k,j*U+k+1,(j+1)*U+k+1,(j+1)*U+k) for j in range(V-1) for k in range(U-1)],'Scarf')
    o.modifiers.new('Hood fabric thickness','SOLIDIFY').thickness=.005
    pipe('Z06_Hood_Edge',[vs[k] for k in range(U)]+[vs[j*U+U-1] for j in range(1,V)]+[vs[(V-1)*U+k] for k in range(U-2,-1,-1)]+[vs[j*U] for j in range(V-2,0,-1)],.0022,'Trim',cyclic=True)


def refine_body():
    from build_zero_v04_game_character import _bone_for
    for obj in list(COL.objects):
        if obj.type!='MESH' or obj.name.startswith(('Z03_Head','Z03_Nose','Z03_Lip','Z03_Iris','Z03_Pupil','Z03_Hair','Z03_Sclera','Z06_','Z05_','Z03_Open_Front_Cape')):continue
        name=obj.name; obj['deform_bone']=_bone_for(name)
        # The old blockout contained inside-out closed rings. Cycles' two-sided
        # shading hid them; correct the source before bevel/subdivision/export.
        bm=bmesh.new();bm.from_mesh(obj.data)
        bmesh.ops.recalc_face_normals(bm,faces=list(bm.faces))
        closed=all(edge.is_manifold for edge in bm.edges)
        front_panel=name.startswith(('Z02_Energy_Strip','Z02_Kneepad','Z03_Glove_Knuckle',
                                    'Z03_Shin_Guard','Z03_Toe_Plate','Z03_Jacket_Lapel',
                                    'Z03_Lapel_Edge','Z02_Jacket_Tail','Z02_Red_Underlap'))
        if (closed and bm.calc_volume(signed=True)<0) or (not closed and front_panel and sum(f.normal.y*f.calc_area() for f in bm.faces)>0):
            bmesh.ops.reverse_faces(bm,faces=list(bm.faces))
        bm.to_mesh(obj.data);bm.free();obj.data.update()
        skin=any(t in name for t in ('Neck','Forearm','Finger','Thumb'))
        cloth=any(t in name for t in ('Tailored_Jacket','Trousers','Sleeve','Jacket_Tail','Lapel','Red_Underlap'))
        metal=any(t in name for t in ('Bracer','Shin_Guard','Toe_Plate','Buckle','Kneepad','Inlay_Edge','Knife_Guard'))
        energy='Energy_Strip' in name
        mat='Skin' if skin else 'Red' if 'Red_' in name or 'Grip_Binding' in name else 'Fabric' if cloth else ('Steel' if 'Buckle' in name or 'Inlay_Edge' in name else 'Armor') if metal else 'Glow' if energy else 'Leather'
        obj.data.materials.clear();obj.data.materials.append(M[mat])
        for p in obj.data.polygons:p.use_smooth=True
        panel=any(t in name for t in ('Jacket_Tail','Lapel','Red_Underlap'))
        if panel:
            bevel(obj,.0018,3)
            obj.modifiers.new('Tailored fabric thickness','SOLIDIFY').thickness=.003
        elif cloth or skin:
            subsurf(obj,2)
        else:bevel(obj,.0016 if metal else .0025,3)
        if 'Trousers' in name or 'Sleeve' in name:
            # Add real displaced folds after subdivision, anchored near joints.
            bpy.context.view_layer.objects.active=obj
            bpy.ops.object.modifier_apply(modifier=obj.modifiers[-1].name)
            inv=obj.matrix_world.inverted()
            for v in obj.data.vertices:
                p=obj.matrix_world@v.co
                if 'Trousers' in name:
                    cx=-.145 if '_L' in name else .145
                    theta=math.atan2(p.y,(p.x-cx)); z=p.z
                    amp=.0045+.006*math.exp(-((z-.58)/.09)**2)+.004*math.exp(-((z-.37)/.06)**2)
                    d=amp*math.sin(z*83+3*theta)*math.sin(theta*.5+.5)**2
                    p.x+=d*math.cos(theta);p.y+=d*math.sin(theta)
                else:
                    p.y+=.0018*math.sin(p.z*92+p.x*14)
                v.co=inv@p
        # Hardware receives small cylindrical rivets instead of painted dots.
        if 'Bracer' in name:
            side='L' if '_L' in name else 'R'; s=-1 if side=='L' else 1
            for z in (.945,1.045):
                center=.338-.027*(z-.945)/.110
                for x in (center-.020,center+.020):
                    ellipsoid(f'Z06_Rivet_{side}_{z}_{x}',(s*x,-.079,z),(.003,.0018,.003),'Steel',f'Arm.{side}')
        if 'Kneepad' in name:
            obj.scale.x*=1.03

    # Soft glove fingers with knuckle transitions, curved tips and nail beds.
    for side,s in [('L',-1),('R',1)]:
        for i in range(4):
            old=bpy.data.objects.get(f'Z02_Finger_{side}{i}')
            if old:bpy.data.objects.remove(old,do_unlink=True)
            top=.85; length=(.051,.063,.060,.048)[i]; cx=s*(.331+i*.016)
            points=[]; N=20; R=15
            for j in range(R):
                t=j/(R-1); rad=.0076*(.88+.1*math.cos(4*math.pi*t))*math.sqrt(max(.03,1-t**6))
                cy=-.030-.010*math.sin(t*math.pi*.7)
                for k in range(N):
                    a=k*TAU/N
                    points.append((cx+rad*math.cos(a),cy+rad*.82*math.sin(a),top-length*t))
            fs=[tuple(reversed(range(N)))]+[(j*N+k,j*N+(k+1)%N,(j+1)*N+(k+1)%N,(j+1)*N+k) for j in range(R-1) for k in range(N)]+[tuple((R-1)*N+k for k in range(N))]
            subsurf(mesh(f'Z02_Finger_{side}{i}',points,fs,'Skin',f'Arm.{side}'))
            ellipsoid(f'Z06_Nail_{side}_{i}',(cx,-.047,top-length+.011),(.0047,.0008,.006),'Nails',f'Arm.{side}')
            for z in (top-.018,top-.033):
                t=(top-z)/length
                cy=-.030-.010*math.sin(t*math.pi*.7)
                radius=.0076*(.88+.1*math.cos(4*math.pi*t))*math.sqrt(max(.03,1-t**6))
                crease=[(cx+dx,cy+radius*.82*math.sqrt(max(0,1-(dx/radius)**2))+.0003,z) for dx in (-.004,0,.004)]
                pipe(f'Z06_Finger_Crease_{side}_{i}_{z}',crease,.00035,'SkinShadow',f'Arm.{side}')
        # Boot sole tread and ankle/toe seam details.
        for j in range(8):
            for sgn in (-1,1):
                cube(f'Z06_Sole_Tread_{side}_{j}_{sgn}',(s*.153+sgn*.054,-.175+j*.032,.027),(.035,.018,.027),'Rubber',f'Leg.{side}',.002)
        for z in (.165,.347):
            cube(f'Z06_Boot_Buckle_{side}_{z}',(s*.202,-.065,z),(.022,.01,.025),'Steel',f'Leg.{side}',.002)
    # Small stitches follow the belt surface.
    for i in range(18):
        x=-.13+i*.015
        pipe('Z06_Belt_Stitch_'+str(i),[(x,-.111,.966),(x+.006,-.111,.966)],.00055,'Thread')

    # Seat reused rigid details on their newly smoothed supports.
    bpy.context.view_layer.update()
    deps=bpy.context.evaluated_depsgraph_get()
    for side in ('L','R'):
        for name,support_name in ((f'Z02_Kneepad_{side}',f'Z02_Trousers_{side}'),
                                  (f'Z03_Shin_Guard_{side}',f'Z02_Boot_{side}')):
            obj=bpy.data.objects[name];support=bpy.data.objects[support_name]
            points=[obj.matrix_world@v.co for v in obj.data.vertices]
            center=sum(points,Vector())/len(points)
            inv=support.matrix_world.inverted()
            ray=inv@Vector((center.x,-.4,center.z))
            hit,loc,_,_=support.evaluated_get(deps).ray_cast(ray,inv.to_3x3()@Vector((0,1,0)))
            if hit:
                rear=max(p.y for p in points)
                obj.location.y+=(support.matrix_world@loc).y-.0015-rear
    for obj in COL.objects:
        if obj.name.startswith('Z02_Buckle_'):
            center=obj.matrix_world@obj.data.vertices[0].co
            obj.location.y+=.034 if center.z<1.1 else .012
    # The old rigid back strap stood away from the new cloth. Rebuild it on the cape.
    old=bpy.data.objects.get('Z02_Back_Belt')
    if old:bpy.data.objects.remove(old,do_unlink=True)
    bpy.context.view_layer.update()
    cape=bpy.data.objects['Z03_Open_Front_Cape'].evaluated_get(bpy.context.evaluated_depsgraph_get())
    vs=[]
    for j in range(30):
        t=j/29
        for side in (-1,1):
            x=-.14+.28*t+side*.008
            z=1.365-.175*t+side*.013
            hit,loc,_,_=cape.ray_cast(Vector((x,.5,z)),Vector((0,-1,0)))
            vs.append((x,(loc.y if hit else .1)+.006,z))
    strap=mesh('Z06_BackHarness',vs,[(j*2,j*2+1,j*2+3,j*2+2) for j in range(29)],'Leather')
    strap.modifiers.new('Strap thickness','SOLIDIFY').thickness=.004


def orient_palms_forward():
    """Turn the whole hand at the wrist: thumb outside, dorsal details behind.

    A proper rotation keeps surface normals and left/right anatomy intact.
    The existing weapon socket remains at the same palm centre.
    """
    for side,sign in (('L',-1),('R',1)):
        center=Vector((sign*.351,-.025,.889))
        turn=Matrix.Translation(center)@Matrix.Rotation(math.pi,4,'Z')@Matrix.Translation(-center)
        prefixes=(f'Z02_Glove_{side}',f'Z02_Thumb_{side}',f'Z02_Finger_{side}',
                  f'Z03_Glove_Knuckle_{side}',f'Z06_Nail_{side}_',f'Z06_Finger_Crease_{side}_')
        for obj in COL.objects:
            if obj.name.startswith(prefixes):obj.matrix_world=turn@obj.matrix_world


def setup_studio(scene):
    for o in list(bpy.data.objects):
        if o.type=='LIGHT':bpy.data.objects.remove(o,do_unlink=True)
    def area(name,loc,power,size,color):
        data=bpy.data.lights.new(name,'AREA');data.energy=power;data.shape='DISK';data.size=size;data.color=color
        o=bpy.data.objects.new(name,data);scene.collection.objects.link(o);o.location=loc
        o.rotation_euler=(Vector((0,0,1))-o.location).to_track_quat('-Z','Y').to_euler()
    area('Studio key',(-2,-3,4),400,3.0,(1,.88,.75))
    area('Studio fill',(2,-1.8,2),210,2.6,(.73,.85,1))
    area('Studio rim',(1,2,3),550,2,(.78,.87,1))
    scene.world.use_nodes=True
    bg=next(n for n in scene.world.node_tree.nodes if n.type=='BACKGROUND');bg.inputs['Color'].default_value=(.16,.18,.21,1);bg.inputs['Strength'].default_value=.35
    scene.render.engine='CYCLES';scene.cycles.samples=48;scene.cycles.use_denoising=True
    scene.view_settings.view_transform='AgX'
    scene.render.resolution_percentage=100
    scene.render.image_settings.file_format='PNG'


def portable_materials():
    """Generate repeatable fabric/leather tiles shared by Blender and Unity.

    UVs are stored on the actual meshes; no Blender-only noise is required in game.
    Color pixels are sRGB encoded, while tangent normal pixels are linear data.
    """
    import numpy as np
    folder=ROOT/'Unity/Assets/Art/Characters/Textures/ZeroHigh'
    folder.mkdir(parents=True,exist_ok=True)
    size=1024
    y,x=np.mgrid[0:size,0:size]/size
    rng=np.random.default_rng(603)
    def noise(cells):
        grid=rng.random((cells,cells))
        xx=x*cells; yy=y*cells
        ix=xx.astype(int);iy=yy.astype(int)
        tx=xx-ix;ty=yy-iy
        tx=tx*tx*(3-2*tx);ty=ty*ty*(3-2*ty)
        return ((1-tx)*(1-ty)*grid[iy,ix]+tx*(1-ty)*grid[iy,(ix+1)%cells]+
                (1-tx)*ty*grid[(iy+1)%cells,ix]+tx*ty*grid[(iy+1)%cells,(ix+1)%cells])
    def save_image(name,rgb,data=False):
        path=folder/(name+'.png')
        im=bpy.data.images.new(name,width=size,height=size,alpha=False)
        im.colorspace_settings.name='Non-Color' if data else 'sRGB'
        rgba=np.ones((size,size,4),dtype=np.float32);rgba[:,:,:3]=rgb
        im.pixels.foreach_set(rgba.ravel());im.filepath_raw=str(path);im.file_format='PNG';im.save()
        bpy.data.images.remove(im)
        im=bpy.data.images.load(str(path));im.colorspace_settings.name='Non-Color' if data else 'sRGB';im.pack()
        return im
    for name in ('Cape','Scarf','Fabric','Leather','Steel','Armor','Trim','Red','Rubber'):
        m=M[name]; cloth=name in ('Cape','Scarf','Fabric','Red')
        broad=noise(14);fine=noise(128)
        weave=np.sin(x*TAU*128)*np.sin(y*TAU*128)
        height=.65*fine+.15*broad+(.2*weave if cloth else .12*noise(256))
        variation=.88+.20*broad+.08*fine+(.018*weave if cloth else 0)
        # Subtle worn mottling in the charcoal cloth, not a flat uniform fill.
        if cloth:variation+=.08*(broad>.59)
        linear=np.clip(np.array(m.diffuse_color[:3])[None,None,:]*variation[:,:,None],0,1)
        rgb=np.where(linear<=.0031308,linear*12.92,1.055*linear**(1/2.4)-.055)
        albedo=save_image('Z06_'+name+'_BaseColor',rgb)
        dx=(np.roll(height,-1,axis=1)-np.roll(height,1,axis=1))*.26
        dy=(np.roll(height,-1,axis=0)-np.roll(height,1,axis=0))*.26
        normal=np.stack((-dx,-dy,np.ones_like(dx)),axis=-1)
        normal/=np.linalg.norm(normal,axis=-1,keepdims=True)
        normal_image=save_image('Z06_'+name+'_Normal',normal*.5+.5,True)
        nodes=m.node_tree.nodes;links=m.node_tree.links
        bs=next(n for n in nodes if n.type=='BSDF_PRINCIPLED')
        for link in list(bs.inputs['Base Color'].links)+list(bs.inputs['Normal'].links):links.remove(link)
        tex=nodes.new('ShaderNodeTexImage');tex.image=albedo
        links.new(tex.outputs['Color'],bs.inputs['Base Color']);bs.inputs['Base Color'].default_value=(1,1,1,1)
        ntex=nodes.new('ShaderNodeTexImage');ntex.image=normal_image
        nm=nodes.new('ShaderNodeNormalMap');nm.inputs['Strength'].default_value=.55
        links.new(ntex.outputs['Color'],nm.inputs['Color']);links.new(nm.outputs['Normal'],bs.inputs['Normal'])
        m.diffuse_color=(1,1,1,1)
    for obj in COL.objects:
        if obj.type!='MESH':continue
        data=obj.data
        uv=data.uv_layers.active or data.uv_layers.new(name='SurfaceUV')
        for face in data.polygons:
            n=obj.matrix_world.to_3x3()@face.normal
            axis=max(range(3),key=lambda i:abs(n[i]))
            a,b=((1,2),(0,2),(0,1))[axis]
            for loop in face.loop_indices:
                co=obj.matrix_world@data.vertices[data.loops[loop].vertex_index].co
                uv.data[loop].uv=(co[a]*3,co[b]*3)


def build():
    global COL
    bpy.ops.wm.open_mainfile(filepath=str(OUT/'ZeroReferenceSculpt_v04.blend'))
    scene=bpy.data.scenes['Zero_Reference_Modeling'];bpy.context.window.scene=scene
    COL=bpy.data.collections['ZERO_v02_Model']
    material('Skin',(.56,.345,.224),.46,grain=240)
    material('SkinShadow',(.22,.105,.062),.6)
    material('Nails',(.64,.40,.29),.32)
    material('Lips',(.38,.19,.13),.52);material('LipShadow',(.105,.043,.027),.65)
    material('Hair',(.011,.013,.018),.76);material('HairHighlight',(.018,.021,.027),.78)
    material('EyeWhite',(.64,.61,.55),.30);material('Iris',(.035,.024,.014),.35);material('Pupil',(.003,.004,.005),.22)
    material('Cape',(.027,.031,.040),.9,grain=150)
    material('Scarf',(.022,.026,.034),.94,grain=190)
    material('Fabric',(.024,.029,.038),.88,grain=175)
    material('Leather',(.032,.023,.017),.58,grain=200)
    material('Steel',(.25,.235,.19),.34,.72,grain=310)
    material('Armor',(.043,.052,.064),.43,.6,grain=310)
    material('Trim',(.19,.159,.113),.71,grain=220)
    material('Thread',(.26,.216,.151),.88)
    material('Red',(.21,.061,.040),.68,grain=160)
    material('Rubber',(.012,.014,.017),.8,grain=150)
    glow=material('Glow',(.02,.48,.72),.22,.25)
    bs=next(n for n in glow.node_tree.nodes if n.type=='BSDF_PRINCIPLED');bs.inputs['Emission Color'].default_value=(.04,.66,1,1);bs.inputs['Emission Strength'].default_value=1.2
    build_head();build_cape();refine_body();orient_palms_forward()
    setup_studio(scene)
    scene['status']='High-detail reconstruction: new facial volumes, curved volumetric hair, tailored cape/scarf, cloth folds, stitches, hardware, fingers and boots.'
    # Convert detail curves to mesh in the saved source so they can be rigged/exported.
    bpy.ops.object.select_all(action='DESELECT')
    for o in list(COL.objects):
        if o.type=='CURVE':
            bpy.context.view_layer.objects.active=o;o.select_set(True);bpy.ops.object.convert(target='MESH');o.select_set(False)
    portable_materials()
    scene.camera.data.type='ORTHO'
    scene.camera.location=(2.5,-5,1.1);scene.camera.rotation_euler=(Vector((0,0,.9))-scene.camera.location).to_track_quat('-Z','Y').to_euler();scene.camera.data.ortho_scale=1.95
    bpy.ops.wm.save_as_mainfile(filepath=str(OUT/'ZeroHighDetail_v06.blend'))
    deps=bpy.context.evaluated_depsgraph_get();stats={'objects':0,'vertices':0,'triangles':0}
    for obj in COL.objects:
        if obj.type!='MESH':continue
        evaluated=obj.evaluated_get(deps);data=evaluated.to_mesh();data.calc_loop_triangles()
        assert all(math.isfinite(c) for v in data.vertices for c in v.co),obj.name
        stats['objects']+=1;stats['vertices']+=len(data.vertices);stats['triangles']+=len(data.loop_triangles);evaluated.to_mesh_clear()
    (OUT/'ZeroHighDetail_v06_report.json').write_text(json.dumps(stats,indent=2))
    print('HIGH_DETAIL_GEOMETRY',stats,flush=True)
    views=[('review',(2.4,-5,1.05),.9,1.94,1100,1500),('front',(0,-5,.9),.9,1.94,1000,1500),('left',(-5,0,.9),.9,1.94,1000,1500),('back',(0,5,.9),.9,1.94,1000,1500),('right',(5,0,.9),.9,1.94,1000,1500),('face',(.22,-2,1.59),1.579,.36,1300,1300),('garment',(.7,-3,1.14),1.13,.85,1300,1300)]
    views.append(('hand',(.51,-2,.88),.875,.24,1100,1300,.351))
    if '--quick' in sys.argv:views=[views[0],views[5]];scene.cycles.samples=24
    for name,pos,z,scale,w,h,*target in views:
        scene.camera.location=pos;scene.camera.rotation_euler=(Vector((target[0] if target else 0,0,z))-scene.camera.location).to_track_quat('-Z','Y').to_euler()
        scene.camera.data.ortho_scale=scale;scene.render.resolution_x=w;scene.render.resolution_y=h
        scene.render.filepath=str(OUT/f'ZeroHigh_v06_{name}.png');bpy.ops.render.render(write_still=True)
    print('ZERO_HIGH_DETAIL_READY',flush=True)


if __name__=='__main__':
    sys.path.insert(0,str(Path(__file__).resolve().parent))
    build()
