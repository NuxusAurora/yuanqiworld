"""Read-only Blender FBX round-trip checks of exported coastal kit."""
from pathlib import Path
import bpy
import json
from mathutils import Vector

root=Path(__file__).resolve().parents[2]
report=json.loads((root/'Blender/Environment/StowawayBeach/kit-report.json').read_text())
results={}
for name,expected in report.items():
    bpy.ops.object.select_all(action='SELECT');bpy.ops.object.delete(use_global=False)
    bpy.ops.import_scene.fbx(filepath=str(root/'Unity/Assets/StowawayBeach/Models'/(name+'.fbx')))
    bpy.context.view_layer.update()
    objects=[o for o in bpy.context.scene.objects if o.type=='MESH']
    assert objects,name+' has no mesh'
    points=[o.matrix_world@Vector(v) for o in objects for v in o.bound_box]
    size=[max(v[i] for v in points)-min(v[i] for v in points) for i in range(3)]
    assert all(abs(a-b)<.025 for a,b in zip(size,expected['dimensions'])),(name,size,expected)
    assert all(len(o.data.uv_layers)>0 and len(o.data.materials)>0 for o in objects),name+' missing UV/materials'
    triangles=0
    for o in objects:o.data.calc_loop_triangles();triangles+=len(o.data.loop_triangles)
    results[name]={'dimensions_m':size,'triangles':triangles,'uv_and_materials':True}
out=root/'Generated/Validation/stowaway-beach/fbx-roundtrip.json';out.parent.mkdir(parents=True,exist_ok=True)
out.write_text(json.dumps(results,indent=2));print('BEACH_FBX_ROUNDTRIP_PASS',json.dumps(results))
