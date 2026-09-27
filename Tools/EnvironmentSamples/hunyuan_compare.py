"""Generate MV textured comparison drafts; never modifies the local model installation."""
import json, shutil, sys, time, hashlib
from pathlib import Path
from gradio_client import Client, handle_file
import trimesh

sys.stdout.reconfigure(encoding='utf8')
root=Path(__file__).resolve().parents[2]
base=root/'Blender/Environment/ZeroStyle'
client=Client('http://127.0.0.1:8080')
for n,name in enumerate(sys.argv[1:] or ['Cottage','Lodge','Broadleaf','Pine','Sapling']):
    folder=base/name
    output=folder/'HunyuanDraft';output.mkdir(exist_ok=True)
    if (output/'generation.json').exists() or (folder/'hunyuan-review.json').exists():
        print('ALREADY_GENERATED',name,flush=True);continue
    inputs=output/'Inputs';inputs.mkdir(exist_ok=True)
    for v in ['front','back','left','right']:shutil.copy2(folder/(v+'.png'),inputs/(v+'.png'))
    views={v:inputs/(v+'.png') for v in ['front','back','left','right']}
    params=dict(steps=5,guidance_scale=5.0,seed=92700+n,octree_resolution=256,
                check_box_rembg=False,num_chunks=8000,randomize_seed=False)
    print('GENERATING',name,params,flush=True);start=time.time()
    result=client.predict(caption=None,image=None,**{'mv_image_'+v:handle_file(str(p)) for v,p in views.items()},
                          **params,api_name='/generation_all')
    white,textured,_,stats,seed=result
    for value,target in [(white,'white_mesh.glb'),(textured,'textured_mesh.glb')]:
        path=value['value'] if isinstance(value,dict) else value
        shutil.copy2(path,output/target)
    scene=trimesh.load(output/'textured_mesh.glb',force='scene')
    textures=any(getattr(getattr(g.visual,'material',None),'baseColorTexture',None) is not None or
                 getattr(getattr(g.visual,'material',None),'image',None) is not None for g in scene.geometry.values())
    if not textures:raise RuntimeError('Missing generated texture for '+name)
    record=dict(asset=name,model='tencent/Hunyuan3D-2mv/hunyuan3d-dit-v2-mv-turbo',
        parameters=params,seed=seed,stats=stats,seconds=time.time()-start,
        triangles=sum(len(g.faces) for g in scene.geometry.values()),hasTexture=textures,
        views={v:dict(file=p.name,sha256=hashlib.sha256(p.read_bytes()).hexdigest()) for v,p in views.items()},
        selected=False,review='Pending visual comparison; generated drafts are not production prefabs.')
    (output/'generation.json').write_text(json.dumps(record,indent=2,ensure_ascii=False,default=str),encoding='utf8')
    print('HUNYUAN_DRAFT_PASS',name,record['triangles'],round(record['seconds'],1),flush=True)
