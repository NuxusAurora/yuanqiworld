"""Editable ZeroStyle environment assets. Run with Blender --background --python.
All dimensions are metres; deterministic seed. No downloaded asset dependencies.
"""
import bpy, bmesh, math, random, json
from pathlib import Path
from mathutils import Vector

ROOT = Path(__file__).resolve().parents[2]
SOURCE = ROOT / 'Blender/Environment/ZeroStyle'
GAME = ROOT / 'Unity/Assets/Art/Environment/ZeroStyle'
random.seed(9272026)
for p in (SOURCE, GAME): p.mkdir(parents=True, exist_ok=True)

def material(name, color, rough=.85):
    m = bpy.data.materials.new(name); m.diffuse_color = (*color, 1)
    m.use_nodes = True
    p = m.node_tree.nodes.get('Principled BSDF')
    p.inputs['Base Color'].default_value = (*color, 1)
    p.inputs['Roughness'].default_value = rough
    return m

class Mesh:
    def __init__(self, name, mats):
        self.name=name; self.mats=mats; self.v=[]; self.f=[]; self.mi=[]; self.leaves=[]
    def add(self, verts, faces, mat=0):
        off=len(self.v); self.v.extend(verts)
        self.f.extend([tuple(off+i for i in f) for f in faces]); self.mi.extend([mat]*len(faces))
    def box(self, center, size, mat=0):
        c=Vector(center); s=Vector(size)*.5
        self.add([c+Vector((x*s.x,y*s.y,z*s.z)) for x,y,z in
                  [(-1,-1,-1),(1,-1,-1),(1,1,-1),(-1,1,-1),(-1,-1,1),(1,-1,1),(1,1,1),(-1,1,1)]],
                 [(0,3,2,1),(4,5,6,7),(0,1,5,4),(1,2,6,5),(2,3,7,6),(3,0,4,7)],mat)
    def tube(self, points, radii, mat=0, sides=9, grooves=.08):
        verts=[]
        for i,p in enumerate(points):
            p=Vector(p); direction=Vector(points[min(i+1,len(points)-1)])-Vector(points[max(0,i-1)])
            z=direction.normalized(); x=z.cross(Vector((0,1,0)))
            if x.length < .1: x=z.cross(Vector((1,0,0)))
            x.normalize(); y=z.cross(x)
            for j in range(sides):
                a=2*math.pi*j/sides; r=radii[i]*(1+grooves*math.sin(j*3.7+i*.8))
                verts.append(p+r*(math.cos(a)*x+math.sin(a)*y))
        faces=[tuple(reversed(range(sides)))]
        faces.extend((i*sides+j,i*sides+(j+1)%sides,(i+1)*sides+(j+1)%sides,(i+1)*sides+j)
                     for i in range(len(points)-1) for j in range(sides))
        faces.append(tuple((len(points)-1)*sides+j for j in range(sides)))
        self.add(verts,faces,mat)
    def leaf(self, center, length, width, mat):
        self.leaves.append((len(self.v),len(self.f)))
        a=random.uniform(0,math.tau); tilt=random.uniform(-.7,.7)
        u=Vector((math.cos(a),math.sin(a),tilt)).normalized(); v=Vector((-math.sin(a),math.cos(a),0))
        c=Vector(center); n=u.cross(v)
        self.add([c-u*length*.5,c-u*length*.15+v*width*.5,c+u*length*.5,
                  c-u*length*.15-v*width*.5,c+n*width*.13],
                 [(0,4,1),(1,4,2),(2,4,3),(3,4,0)],mat)
    def object(self):
        mesh=bpy.data.meshes.new(self.name); mesh.from_pydata(self.v,[],self.f); mesh.update()
        obj=bpy.data.objects.new(self.name,mesh); bpy.context.collection.objects.link(obj)
        for m in self.mats: mesh.materials.append(m)
        for poly,mi in zip(mesh.polygons,self.mi): poly.material_index=mi
        leaf_id=mesh.attributes.new('leaf_id','INT','FACE')
        for group,(_,first) in enumerate(self.leaves,1):
            for i in range(first,first+4):leaf_id.data[i].value=group
        # Deterministic planar UVs; materials are vertex-region palettes, not painted shadows.
        uv=mesh.uv_layers.new(name='UVMap')
        for p in mesh.polygons:
            axis=max(range(3),key=lambda i:abs(p.normal[i])); axes=[i for i in range(3) if i!=axis]
            for li in p.loop_indices:
                co=mesh.vertices[mesh.loops[li].vertex_index].co
                uv.data[li].uv=(co[axes[0]]*.3,co[axes[1]]*.3)
        return obj

def tree(kind):
    h={'Broadleaf':8,'Pine':10,'Sapling':4.5}[kind]
    mats=[material('Bark',(.20,.14,.10)),material('BarkLight',(.29,.22,.15))]
    mats += [material('Leaf'+str(i),c) for i,c in enumerate([
        (.085,.16,.105),(.13,.235,.14),(.205,.30,.16),(.27,.355,.19),(.33,.39,.22)])]
    m=Mesh(kind,mats); pine=kind=='Pine'; sap=kind=='Sapling'; radius=.32 if not sap else .15
    trunk=[(.13*math.sin(i*.55),.08*math.sin(i),i*h/12*(.92 if pine else .90)) for i in range(13)]
    m.tube(trunk,[radius*(1-i/14)**1.2+.016 for i in range(13)],0,16,.15)
    for j in range(7):
        a=j*math.tau/7
        m.tube([(math.cos(a)*radius*2.6,math.sin(a)*radius*2.6,.025),(math.cos(a)*radius,math.sin(a)*radius,.25),(0,0,.9)], [.035,.13,radius*.7],j%2,8)
    levels=12 if pine else (8 if sap else 13)
    for i in range(levels):
        z=h*(.24+.65*i/levels) if pine else h*(.36+.48*i/levels)
        count=5 if pine else 3
        for j in range(count):
            a=i*2.399+j*math.tau/count+random.uniform(-.18,.18)
            r=(h-z)*.46 if pine else h*.32*math.sqrt(max(.12,1-((z/h-.6)/.29)**2))
            r*=random.uniform(.75,1.05)
            start=Vector((0,0,z)); end=Vector((math.cos(a)*r,math.sin(a)*r,z+(r*.10 if pine else r*.55)))
            mid=start.lerp(end,.55)+Vector((0,0,-.14 if pine else .18))
            m.tube([start,mid,end],[radius*.38,.055 if not sap else .027,.012],0,8)
            clusters=4 if pine else 5
            for k in range(clusters):
                t=.4+.6*k/(clusters-1); center=start.lerp(end,t)
                side=Vector((-math.sin(a),math.cos(a),.3))*(.24 if sap else .4)*(1 if k%2 else -1)
                center+=side
                m.tube([start.lerp(end,max(.2,t-.2)),center],[.028,.008],1,6)
                for q in range(44 if pine else (25 if sap else 44)):
                    # ellipsoidal sprays keep branch structure and open canopy visible
                    u=random.uniform(-1,1); phi=random.uniform(0,math.tau); scale=random.random()**.33
                    rr=math.sqrt(1-u*u)*scale
                    spread=(.52 if pine else (.39 if sap else .69))
                    p=center+Vector((math.cos(phi)*rr*spread,math.sin(phi)*rr*spread,u*spread*.65))
                    size=random.uniform(.22,.38) if pine else random.uniform(.24,.42)
                    m.leaf(p,size,size*(.28 if pine else .57),random.choices(range(2,7),[1,3,5,3,1])[0])
    return m.object(),h

def house(kind):
    lodge=kind=='Lodge'; w=8 if lodge else 7; d=6.6 if lodge else 5.8
    wallh=5.1 if lodge else 3.1; base=.42; eave=wallh+base
    mats=[material('Plaster',(.66,.63,.53)),material('Timber',(.19,.125,.085)),
          material('Stone',(.34,.35,.32)),material('Door',(.29,.20,.13)),
          material('WindowRecess',(.065,.11,.12)),material('Brass',(.40,.32,.18),.45)]
    mats += [material('Slate'+str(i),(.13+i*.014,.18+i*.014,.215+i*.016)) for i in range(5)]
    m=Mesh(kind,mats)
    m.box((0,0,base+wallh/2),(w,d,wallh),0)
    # staggered visible foundation stones
    for z in (.105,.315):
        for side in (-1,1):
            for i in range(int(w/.6)):
                x=-w/2+.3+i*.6+(0.15 if z>.2 else 0)
                m.box((x,side*d/2,z),(.575,.34,.195),2)
            for i in range(int(d/.6)):
                m.box((side*w/2,-d/2+.3+i*.6,z),(.34,.575,.195),2)
    for x in (-w/2,-w/4,w/4,w/2):
        for y in (-d/2-.04,d/2+.04): m.box((x,y,base+wallh/2),(.18,.18,wallh),1)
    for z in ([base+.12,base+wallh/2,eave-.12] if lodge else [base+.12,eave-.12]):
        for y in (-d/2-.045,d/2+.045):m.box((0,y,z),(w+.24,.18,.18),1)
        for x in (-w/2-.045,w/2+.045):m.box((x,0,z),(.18,d,.18),1)
    # door with individually relieved boards, cross rails and hinge hardware
    front=-d/2-.13
    m.box((0,front,base+1.12),(1.42,.12,2.24),1)
    for i in range(7): m.box((-.57+i*.19,front-.08,base+1.10),(.178,.09,2.10),3)
    for z in (base+.35,base+1.7): m.box((0,front-.15,z),(1.27,.075,.095),1)
    for x in (-.22,.22): m.tube([(x,front-.23,base+.95),(x,front-.23,base+1.1)],[.025,.025],5,8)
    for z,sz,depth in ((.10,1.95,.85),(.24,1.72,.60),(.36,1.50,.34)):
        m.box((0,front-depth/2,z),(sz,depth,.13),2)
    def window(x,y,z,side=False):
        outward=1 if y>0 else -1
        def b(cx,cy,cz,sx,sy,sz,mat):
            if side: m.box((cy,cx,cz),(sy,sx,sz),mat)
            else: m.box((cx,cy,cz),(sx,sy,sz),mat)
        b(x,y,z,1.3,.10,1.3,4)
        for dx in (-.69,.69): b(x+dx,y+outward*.06,z,.10,.15,1.48,1)
        for dz in (-.69,.69): b(x,y+outward*.06,z+dz,1.48,.15,.10,1)
        for dx in (-.40,0,.40): b(x+dx,y+outward*.1,z,.045,.12,1.3,3)
        for dz in (-.34,.12,.42):b(x,y+outward*.1,z+dz,1.3,.12,.045,3)
        b(x,y+outward*.13,z-.79,1.64,.31,.12,2)
    for z in ([1.9,4.15] if lodge else [1.9]):
        for y in (front,-front):
            for x in (-w*.31,w*.31):window(x,y,z)
        for x in (-w/2-.12,w/2+.12):
            for y in (-d*.23,d*.23):window(y,x,z,True)
    rise=1.7 if lodge else 1.5; half=d/2+.65
    def roofz(y):return eave+rise*(1-abs(y)/half)**1.18+.15*(abs(y)/half)**5
    # closed gables
    for x in (-w/2,w/2):
        m.add([(xx,y,z) for xx in (x-.05,x+.05) for y,z in [(-d/2,eave),(d/2,eave),(0,eave+rise)]],
              [(0,2,1),(3,4,5),(0,1,4,3),(1,2,5,4),(2,0,3,5)],0)
        m.tube([(x,-d/2,eave),(x,0,eave+rise),(x,d/2,eave)],[.10]*3,1,6,0)
    # individual overlap tiles, curved cross section, geometric thickness
    cols=int((w+1.05)/.28); rows=12
    for sign in (-1,1):
        for row in range(rows):
            y0=sign*(row/rows*half); y1=sign*min(half,(row+1.25)/rows*half)
            for col in range(cols):
                x=-w/2-.53+col*(w+1.06)/cols
                verts=[]
                for yy in (y0,y1):
                    for k in range(5):
                        dx=k/4*(w+1.06)/cols
                        verts.append((x+dx,yy,roofz(yy)+.055*math.sin(k*math.pi/4)+.03))
                faces=[(k,k+1,k+6,k+5) for k in range(4)]
                if sign < 0: faces=[tuple(reversed(f)) for f in faces]
                # lip closes thin front edge
                verts += [(v[0],v[1],v[2]-.045) for v in verts[5:10]]
                faces.extend((5+k,6+k,11+k,10+k) for k in range(4))
                m.add(verts,faces,6+random.randrange(5))
    m.tube([(-w/2-.65,0,eave+rise+.1),(w/2+.65,0,eave+rise+.1)],[.14,.14],7,10,0)
    for side in (-1,1):
        m.tube([(-w/2-.57,side*half,roofz(half)),(w/2+.57,side*half,roofz(half))],[.105,.105],1,8,0)
    if lodge:
        # covered entry porch, railing and visible posts
        for x in (-1.6,1.6):m.box((x,front-1.25,1.55),(.17,.17,2.6),1)
        m.box((0,front-.65,.32),(3.5,1.6,.18),3)
        for i in range(16):m.box((-1.62+i*.215,front-.75,2.93),(.205,1.7,.16),7+i%3)
    return m.object(),eave+rise+.25

def camera(position,target,scale):
    data=bpy.data.cameras.new('ReviewCamera'); obj=bpy.data.objects.new('ReviewCamera',data); bpy.context.collection.objects.link(obj)
    obj.location=position; obj.rotation_euler=(Vector(target)-obj.location).to_track_quat('-Z','Y').to_euler()
    data.type='ORTHO'; data.ortho_scale=scale; bpy.context.scene.camera=obj
    return obj

def setup_render():
    s=bpy.context.scene; s.render.engine='CYCLES'; s.cycles.samples=16
    s.render.resolution_x=768;s.render.resolution_y=768;s.render.resolution_percentage=100
    s.render.image_settings.file_format='PNG';s.render.image_settings.color_mode='RGBA';s.render.film_transparent=True
    s.world.color=(.65,.65,.65)
    s.view_settings.view_transform='AgX'
    for name,loc,power,size in [('Key',(5,-8,13),1800,8),('Fill',(-6,-2,7),900,7),('Rim',(2,6,11),1400,6)]:
        data=bpy.data.lights.new(name,'AREA');data.energy=power;data.shape='DISK';data.size=size
        obj=bpy.data.objects.new(name,data);bpy.context.collection.objects.link(obj);obj.location=loc
        obj.rotation_euler=(Vector((0,0,3))-obj.location).to_track_quat('-Z','Y').to_euler()

manifest={'style':'ZeroStyle','version':1,'seed':9272026,'assets':[]}
for name in ['Broadleaf','Pine','Sapling','Cottage','Lodge']:
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.context.scene.world=bpy.data.worlds.new('World')
    bpy.context.scene.unit_settings.system='METRIC'
    obj,h=tree(name) if name in ['Broadleaf','Pine','Sapling'] else house(name)
    obj.name=name+'_LOD0'; bpy.context.view_layer.objects.active=obj;obj.select_set(True)
    for poly in obj.data.polygons:poly.use_smooth=False
    out=SOURCE/name;out.mkdir(exist_ok=True)
    setup_render();bpy.context.view_layer.update()
    bounds=[obj.matrix_world@Vector(c) for c in obj.bound_box]
    height=max(v.z for v in bounds); width=max(max(v.x for v in bounds)-min(v.x for v in bounds),max(v.y for v in bounds)-min(v.y for v in bounds))
    scale=max(height,width)*1.18; target=(0,0,height/2)
    cam=camera((0,-20,height/2),target,scale)
    bpy.ops.wm.save_as_mainfile(filepath=str(out/(name+'_source.blend')))
    for label,pos in [('front',(0,-20,height/2)),('back',(0,20,height/2)),('left',(-20,0,height/2)),('right',(20,0,height/2))]:
        cam.location=pos;cam.rotation_euler=(Vector(target)-cam.location).to_track_quat('-Z','Y').to_euler()
        bpy.context.scene.render.filepath=str(out/(label+'.png'));bpy.ops.render.render(write_still=True)
    cam.location=(12,-18,height*.85);cam.rotation_euler=(Vector(target)-cam.location).to_track_quat('-Z','Y').to_euler();cam.data.ortho_scale=scale*1.4
    bpy.context.scene.render.filepath=str(out/'preview.png');bpy.ops.render.render(write_still=True)
    lods=[obj]; counts=[]
    for idx,ratio in [(1,.42),(2,.14)]:
        copy=obj.copy();copy.data=obj.data.copy();bpy.context.collection.objects.link(copy);copy.name=name+'_LOD'+str(idx)
        bpy.context.view_layer.objects.active=copy
        if name in ['Broadleaf','Pine','Sapling']:
            bm=bmesh.new();bm.from_mesh(copy.data);layer=bm.faces.layers.int.get('leaf_id')
            groups={}
            for f in bm.faces:
                if f[layer]>0:groups.setdefault(f[layer],set()).update(f.verts)
            remove=[]
            for group,verts in groups.items():
                if ((group*2654435761)%1000)/1000 > ratio:remove.extend(verts)
                else:
                    center=sum((v.co for v in verts),Vector())/len(verts)
                    for v in verts:v.co=center+(v.co-center)*min(1.8,ratio**-.3)
            bmesh.ops.delete(bm,geom=list(set(remove)),context='VERTS')
            bm.to_mesh(copy.data);bm.free()
        mod=copy.modifiers.new('Distance simplification','DECIMATE');mod.ratio=ratio
        bpy.ops.object.modifier_apply(modifier=mod.name);copy.hide_render=True;lods.append(copy)
    for lod in lods:
        # Canonical triangles prevent Blender and Unity from tessellating collapsed n-gons differently.
        bm=bmesh.new();bm.from_mesh(lod.data)
        bmesh.ops.dissolve_degenerate(bm,dist=0.000001,edges=list(bm.edges))
        bmesh.ops.triangulate(bm,faces=list(bm.faces))
        seen=set();duplicates=[]
        for face in bm.faces:
            key=frozenset(face.verts)
            if key in seen:duplicates.append(face)
            else:seen.add(key)
        bmesh.ops.delete(bm,geom=duplicates,context='FACES_ONLY')
        bm.to_mesh(lod.data);bm.free()
        lod.data.calc_loop_triangles();counts.append(len(lod.data.loop_triangles))
    bpy.ops.wm.save_as_mainfile(filepath=str(out/(name+'.blend')))
    bpy.ops.object.select_all(action='DESELECT')
    for lod in lods:lod.hide_render=False;lod.select_set(True)
    bpy.context.view_layer.objects.active=obj
    bpy.ops.export_scene.fbx(filepath=str(GAME/(name+'.fbx')),use_selection=True,object_types={'MESH'},
        axis_forward='-Z',axis_up='Y',apply_unit_scale=True,bake_anim=False,path_mode='AUTO',add_leaf_bones=False)
    manifest['assets'].append({'id':name,'kind':'tree' if name in ['Broadleaf','Pine','Sapling'] else 'house',
        'height':round(height-min(v.z for v in bounds),3),'lodTriangles':counts,'source':str(out.relative_to(ROOT)).replace('\\','/'),
        'model':name+'.fbx','selectedGeometry':'editable_blender','hunyuanComparison':'pending'})
    (out/'parameters.json').write_text(json.dumps(manifest['assets'][-1],indent=2),encoding='utf8')
    print('ASSET_READY',name,counts,flush=True)
(GAME/'manifest.json').write_text(json.dumps(manifest,indent=2),encoding='utf8')
print('ZERO_STYLE_ASSETS_PASS',flush=True)
