"""Canonicalize existing sample LOD exports without rerendering unchanged source references."""
import bpy, bmesh, json
from pathlib import Path
root=Path(__file__).resolve().parents[2]
game=root/'Unity/Assets/Art/Environment/ZeroStyle';source=root/'Blender/Environment/ZeroStyle'
manifest=json.loads((game/'manifest.json').read_text())
for asset in manifest['assets']:
    name=asset['id'];path=source/name/(name+'.blend');bpy.ops.wm.open_mainfile(filepath=str(path))
    meshes=sorted([o for o in bpy.context.scene.objects if o.type=='MESH'],key=lambda o:o.name)
    counts=[]
    for obj in meshes:
        bm=bmesh.new();bm.from_mesh(obj.data)
        bmesh.ops.dissolve_degenerate(bm,dist=.000001,edges=list(bm.edges))
        bmesh.ops.triangulate(bm,faces=list(bm.faces))
        seen=set();duplicates=[]
        for face in bm.faces:
            key=frozenset(face.verts)
            if key in seen:duplicates.append(face)
            else:seen.add(key)
        bmesh.ops.delete(bm,geom=duplicates,context='FACES_ONLY')
        if asset['kind']=='tree':
            bm.normal_update()
            bmesh.ops.reverse_faces(bm,faces=[f for f in bm.faces if f.material_index>=2 and f.normal.z<0])
        else:
            bm.normal_update();eave=3.52 if name=='Cottage' else 5.52
            bmesh.ops.reverse_faces(bm,faces=[f for f in bm.faces if f.material_index>=6 and f.normal.z<-.2
                                            and f.calc_center_median().z>eave+.1 and abs(f.calc_center_median().y)>.16])
        bm.to_mesh(obj.data);bm.free()
        obj.data.calc_loop_triangles();counts.append(len(obj.data.loop_triangles))
    asset['lodTriangles']=counts
    bpy.context.view_layer.update()
    asset['height']=round(meshes[0].dimensions.z,3)
    bpy.ops.wm.save_as_mainfile(filepath=str(path))
    bpy.ops.object.select_all(action='DESELECT')
    for o in meshes:o.select_set(True)
    bpy.context.view_layer.objects.active=meshes[0]
    bpy.ops.export_scene.fbx(filepath=str(game/(name+'.fbx')),use_selection=True,object_types={'MESH'},axis_forward='-Z',axis_up='Y',apply_unit_scale=True,bake_anim=False,path_mode='AUTO',add_leaf_bones=False)
    (source/name/'parameters.json').write_text(json.dumps(asset,indent=2))
(game/'manifest.json').write_text(json.dumps(manifest,indent=2))
print('NORMALIZE_EXPORTS_PASS',flush=True)
