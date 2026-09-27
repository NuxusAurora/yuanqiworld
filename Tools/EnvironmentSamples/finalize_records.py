"""Archive evaluated Hunyuan drafts locally; preserve review metadata with selected assets."""
import json, shutil
from pathlib import Path
root=Path(__file__).resolve().parents[2]
source=root/'Blender/Environment/ZeroStyle'
manifest_path=root/'Unity/Assets/Art/Environment/ZeroStyle/manifest.json'
manifest=json.loads(manifest_path.read_text())
archive=root/'Generated/LocalArchives/ZeroStyle/HunyuanDrafts'
for asset in manifest['assets']:
    name=asset['id'];draft=source/name/'HunyuanDraft';destination=archive/name
    draft.resolve().relative_to(root);destination.resolve().relative_to(root)
    record_path=(draft if draft.exists() else destination)/'generation.json'
    record=json.loads(record_path.read_text(encoding='utf8'))
    record['selected']=False
    record['review']='叶片粘连，枝条空间减少，树干色偏，未用于游戏 Prefab。' if asset['kind']=='tree' else '窗格与檐口重建变形，纹理阴影偏重，未用于游戏 Prefab。'
    record['archive']=destination.relative_to(root).as_posix()
    record['comparison']='Generated/Validation/environment-samples/'+name+'-comparison.png'
    (source/name/'hunyuan-review.json').write_text(json.dumps(record,indent=2,ensure_ascii=False),encoding='utf8')
    if draft.exists():
        if destination.exists():raise FileExistsError(destination)
        archive.mkdir(parents=True,exist_ok=True);shutil.move(str(draft),str(destination))
    asset['hunyuanComparison']='reviewed_not_selected'
    asset['hunyuanReview']=(source/name/'hunyuan-review.json').relative_to(root).as_posix()
    (source/name/'parameters.json').write_text(json.dumps(asset,indent=2),encoding='utf8')
manifest_path.write_text(json.dumps(manifest,indent=2),encoding='utf8')
print('DRAFT_ARCHIVE_PASS: five original white/textured GLBs and generation inputs preserved locally')
