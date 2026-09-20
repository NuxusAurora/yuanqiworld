"""Reproducible four-view refinement from the preserved v04 sculpt."""
import math
from pathlib import Path
import bpy
import bmesh
from mathutils import Vector

ROOT = Path(__file__).resolve().parents[2]


def mesh(name, vertices, faces, material, collection):
    data = bpy.data.meshes.new(name)
    data.from_pydata(vertices, [], faces)
    data.update()
    obj = bpy.data.objects.new(name, data)
    collection.objects.link(obj)
    data.materials.append(material)
    bm = bmesh.new()
    bm.from_mesh(data)
    bmesh.ops.recalc_face_normals(bm, faces=list(bm.faces))
    bm.to_mesh(data)
    bm.free()
    return obj


def lock(name, points, width, material, collection):
    """Closed diamond-section lock: finite pointed tip, no folded ribbon ngons."""
    points = [Vector(p) for p in points]
    vertices = []
    for i, p in enumerate(points[:-1]):
        tangent = (points[i+1] - points[max(0, i-1)]).normalized()
        normal = (p - Vector((0, .012, 1.61))).normalized()
        side = tangent.cross(normal).normalized()
        normal = side.cross(tangent).normalized()
        w = width * (0.58, 1.0, .60)[i]
        for delta in (side*w, normal*.008, -side*w, -normal*.003):
            vertices.append(tuple(p+delta))
    vertices.append(tuple(points[-1]))
    faces = [(3, 2, 1, 0)]
    for r in range(2):
        for k in range(4):
            faces.append((r*4+k, r*4+(k+1)%4, (r+1)*4+(k+1)%4, (r+1)*4+k))
    for k in range(4):
        faces.append((8+k, 8+(k+1)%4, 12))
    return mesh(name, vertices, faces, material, collection)


def build():
    bpy.ops.wm.open_mainfile(filepath=str(ROOT/'Blender/Characters/ZeroReferenceSculpt_v04.blend'))
    scene = bpy.data.scenes['Zero_Reference_Modeling']
    bpy.context.window.scene = scene
    collection = bpy.data.collections['ZERO_v02_Model']
    hair = bpy.data.materials['Z02_Hair']
    highlight = bpy.data.materials['Z03_Hair_Soft_Highlight']
    for mat, color in [(hair, (.026, .029, .035, 1)), (highlight, (.040, .043, .049, 1))]:
        mat.diffuse_color = color
        shader = next(n for n in mat.node_tree.nodes if n.type == 'BSDF_PRINCIPLED')
        shader.inputs['Base Color'].default_value = color
        shader.inputs['Roughness'].default_value = .86
    for obj in list(collection.objects):
        if obj.name.startswith(('Z03_Crown_Lock', 'Z03_Side_', 'Z03_Fringe_', 'Z03_Temple')):
            bpy.data.objects.remove(obj, do_unlink=True)

    # Crown and sides overlap like the broad swept tufts in the turnaround.
    for layer, count in enumerate((13, 18, 18)):
        for i in range(count):
            phi = i*math.tau/count + layer*.19
            if layer > 0 and math.cos(phi) > .65:
                continue  # Forehead is covered separately, keeping brows readable.
            points=[]
            for t in (0, .38, .72, 1):
                theta = (.12, .56, .94)[layer] + t*(.98, .96, 1.02)[layer]
                a = phi + .28*t
                flare = 1 + .17*t*t
                points.append((.108*math.sin(theta)*math.sin(a)*flare,
                               .01-.105*math.sin(theta)*math.cos(a)*flare,
                               1.608+.125*math.cos(theta)+.013*math.sin(math.pi*t)+.005*math.sin(i*2.3)*t))
            lock(f'Z03_Crown_Lock_v05_{layer}_{i:02}', points, .030 if layer == 0 else .029,
                 highlight if i%4 == 0 else hair, collection)
    cap=bpy.data.objects['Z03_Hair_Fitted_Cap']
    for v in cap.data.vertices:
        v.co.z += .014*max(0,min(1,(v.co.z-1.64)/.075))
    for i in range(4):
        lock(f'Z03_Crown_Lock_v05_peak_{i}',
             [(-.028+i*.014,.025,1.709),(-.012+i*.015,.017,1.730),
              (.003+i*.015,.012,1.739),(.020+i*.015,.005,1.744-i*.003)],
             .016, highlight if i==1 else hair, collection)
    for i in range(9):
        x = -.075 + i*.0185
        tipx = x - .013 + .007*math.sin(i*1.7)
        tipz = 1.581 + .013*math.sin(i*2.4) + .014*abs(x)/.075
        lock(f'Z03_Fringe_v05_{i:02}', [(x*.7, -.054, 1.692-abs(x)*.22),
             (x*.94, -.083, 1.659), (tipx, -.093, tipz+.029), (tipx-.007, -.084, tipz)],
             .019, highlight if i%4 == 1 else hair, collection)
    # Stronger upper eyelid and larger dark iris, with slightly narrower whites.
    for obj in collection.objects:
        if obj.name.startswith(('Z03_Sclera', 'Z03_Iris', 'Z03_Pupil', 'Z03_Eyelid', 'Z03_Upper_Lid')):
            for v in obj.data.vertices:
                v.co.z = 1.566 + (v.co.z-1.566)*.83
                if obj.name.startswith(('Z03_Iris', 'Z03_Pupil')):
                    center = -.034 if v.co.x < 0 else .034
                    v.co.x = center + (v.co.x-center)*1.22
                if obj.name.startswith('Z03_Upper_Lid'):
                    v.co.y -= .003
        if obj.name.startswith('Z03_Brow'):
            for v in obj.data.vertices:
                v.co.z -= .004*(1-min(1, abs(v.co.x)/.06))
                v.co.y -= .002
        if obj.name == 'Z03_Head_Facial_Loops':
            for v in obj.data.vertices:
                z=v.co.z
                if z < 1.548:
                    v.co.x *= 1 - .055*math.sin(math.pi*max(0,min(1,(z-1.453)/.095)))
                    if v.co.y < 0:
                        v.co.y -= .003*max(0,1-abs(z-1.487)/.04)

    def drape(v):
        x,y,z=v
        side = min(1, abs(x)/.25)
        weight=max(0,min(1,(1.43-z)/.25))
        return (x*(1+.14*weight), y, z-.035*side*weight)
    for name in ('Z03_Open_Front_Cape', 'Z03_Cape_Hem'):
        obj=bpy.data.objects[name]
        for v in obj.data.vertices:
            v.co=drape(v.co)
        for p in obj.data.polygons:
            p.use_smooth=False
    cape=bpy.data.objects['Z03_Open_Front_Cape']
    # Sparse diagonal folds and subtle face tones give cloth readable planes.
    for v in cape.data.vertices:
        x,y,z=v.co
        if y > .03:
            v.co.y += .009*math.sin(x*28+z*12)*max(0,min(1,(1.42-z)/.15))
    base=bpy.data.materials['Z02_Cape']
    for n, factor in enumerate((.88, 1.08)):
        mat=base.copy(); mat.name=f'Z05_Cape_Plane_{n}'
        shader=next(n for n in mat.node_tree.nodes if n.type=='BSDF_PRINCIPLED')
        c=shader.inputs['Base Color'].default_value
        shader.inputs['Base Color'].default_value=(*[c[k]*factor for k in range(3)],1)
        cape.data.materials.append(mat)
    # Large contiguous fold bands avoid a checkerboard of per-face colors.
    for p in cape.data.polygons:
        p.material_index = 1 if 24 <= p.index%64 <= 28 else 2 if 42 <= p.index%64 <= 45 else 0
    overlap=mesh('Z05_Back_Cape_Overlap',
         [(.15,.155,1.395),(-.16,.185,1.29),(-.26,.217,1.01),(-.19,.233,.735),
          (.06,.253,.935),(.26,.223,1.14),(.08,.245,1.18)],
         [(0,1,6),(1,2,6),(2,3,4,6),(4,5,6),(5,0,6)],base,collection)
    overlap.modifiers.new('Cloth thickness','SOLIDIFY').thickness=.004

    # Folded neck wrap: raised sides/back, low V at the chin for pitch clearance.
    verts=[]
    for row in range(3):
        for i in range(24):
            a=i*math.tau/24
            front=max(0,math.cos(a))
            rx=(.069,.085,.084)[row]; ry=(.065,.077,.070)[row]
            z=(1.395,1.439,1.477)[row] - front*(.0,.013,.032)[row]
            verts.append((rx*math.sin(a), -ry*math.cos(a), z))
    faces=[(r*24+i,r*24+(i+1)%24,(r+1)*24+(i+1)%24,(r+1)*24+i) for r in range(2) for i in range(24)]
    collar=mesh('Z05_Folded_Neck_Wrap', verts, faces, bpy.data.materials['Z02_Charcoal'], collection)
    solid=collar.modifiers.new('Cloth thickness','SOLIDIFY'); solid.thickness=.004
    # Keep the folded hood broad enough to read in rear and profile views.
    hood=bpy.data.objects['Z03_Folded_Hood']
    for v in hood.data.vertices:
        v.co.x*=1.13
        if v.co.y>.13: v.co.y+=.012
    for p in hood.data.polygons: p.use_smooth=False
    # v04's open facial patches and scalp were wound inward. Blender displays
    # both sides, while Unity correctly culls them. Fix the geometry at source.
    for name in ('Z03_Nose','Z03_Lip_Seam','Z03_Iris_L','Z03_Iris_R',
                 'Z03_Pupil_L','Z03_Pupil_R','Z03_Hair_Fitted_Cap'):
        data=bpy.data.objects[name].data
        bm=bmesh.new(); bm.from_mesh(data)
        bmesh.ops.reverse_faces(bm,faces=list(bm.faces))
        bm.to_mesh(data); bm.free(); data.update()
    for obj in collection.objects:
        if obj.type=='MESH':
            assert all(math.isfinite(c) for v in obj.data.vertices for c in v.co), obj.name
    scene['status']='v05 four-view refinement: solid layered hair, eyes/jaw, cape planes and neck wrap; runtime review required.'
    scene.render.engine='CYCLES'
    scene.cycles.samples=24
    scene.render.resolution_percentage=100
    scene.render.image_settings.file_format='PNG'
    scene.camera.data.type='ORTHO'
    target=ROOT/'Blender/Characters/ZeroReferenceSculpt_v05.blend'
    bpy.ops.wm.save_as_mainfile(filepath=str(target))
    for name, position in [('front',(0,-5,.9)),('left',(-5,0,.9)),('back',(0,5,.9)),('right',(5,0,.9)),('review',(2.3,-5,.95)),('face',(.32,-2,1.60))]:
        focus=Vector((0,0,1.58 if name=='face' else .88))
        scene.camera.location=position
        scene.camera.rotation_euler=(focus-scene.camera.location).to_track_quat('-Z','Y').to_euler()
        scene.camera.data.ortho_scale=.40 if name=='face' else 1.91
        scene.render.resolution_x=800 if name=='face' else 720
        scene.render.resolution_y=800 if name=='face' else 1000
        scene.render.filepath=str(ROOT/f'Blender/Characters/Zero_v05_{name}.png')
        bpy.ops.render.render(write_still=True)
    print('ZERO_V05_REFINED_AND_RENDERED')


if __name__=='__main__':
    build()
