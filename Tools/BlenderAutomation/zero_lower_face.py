"""Bind and assemble Hunyuan's independently regenerated lower-face surface."""
import argparse
import hashlib
import json
import sys
from pathlib import Path

import bpy
import bmesh
import numpy as np
from mathutils import Vector
from mathutils.bvhtree import BVHTree
from mathutils.geometry import barycentric_transform

ROOT = Path(__file__).resolve().parents[2]
ASSET = ROOT / 'Blender/Characters/ZeroModular_v07'
PART = ASSET / 'Parts/lower_face'


def smooth(a, b, x):
    t = max(0., min(1., (x - a) / (b - a)))
    return t * t * (3 - 2 * t)


def import_lower_face(rig, part_folder=PART):
    before = set(bpy.data.objects)
    bpy.ops.import_scene.gltf(filepath=str(part_folder / 'HunyuanSource/textured_mesh.glb'))
    objects = [o for o in bpy.data.objects if o not in before and o.type == 'MESH']
    bpy.ops.object.select_all(action='DESELECT')
    for o in objects:
        o.select_set(True)
    bpy.context.view_layer.objects.active = objects[0]
    bpy.ops.object.join()
    obj = bpy.context.object
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    obj.name = 'Zero07_lower_face'
    obj.data.calc_loop_triangles()
    if len(obj.data.loop_triangles) > 24000:
        mod = obj.modifiers.new('Lower face surface budget', 'DECIMATE')
        mod.ratio = 24000 / len(obj.data.loop_triangles)
        bpy.ops.object.modifier_apply(modifier=mod.name)
    points = [v.co.copy() for v in obj.data.vertices]
    low = Vector([min(p[i] for p in points) for i in range(3)])
    high = Vector([max(p[i] for p in points) for i in range(3)])
    scale = .104 / (high.z - low.z)
    mid = (low + high) / 2
    for v in obj.data.vertices:
        v.co = (v.co - Vector((mid.x, mid.y, low.z))) * scale + Vector((0, -.045, 1.408))
        v.co.x *= 1.11
    for p in obj.data.polygons:
        p.use_smooth = True
    obj.data.update()
    skull = obj.vertex_groups.new(name='Head')
    neck = obj.vertex_groups.new(name='Neck')
    for v in obj.data.vertices:
        top = 1.440 + .035 * smooth(-.052, .018, v.co.y)
        weight = smooth(top - .032, top, v.co.z)
        if v.co.z > 1.438 and v.co.y < -.055:
            weight = 1.
        if weight:
            skull.add([v.index], weight, 'REPLACE')
        if weight < 1:
            neck.add([v.index], 1 - weight, 'REPLACE')
    obj.parent = rig
    # The GLB scene root becomes unused after binding. Do not carry a new
    # Hunyuan world empty into the established character/socket hierarchy.
    for imported in list(bpy.data.objects):
        if imported not in before and imported != obj and imported.type == 'EMPTY' and not imported.children:
            bpy.data.objects.remove(imported, do_unlink=True)
    mod = obj.modifiers.new('Shared character skeleton', 'ARMATURE')
    mod.object = rig
    obj['part'] = 'lower_face'
    return obj


def replace_lower_face(rig, head, bake=True, asset=ASSET):
    """Transfer the generated skin surface into the connected head topology.

    Radial surface sampling replaces coordinates with the Hunyuan surface,
    while the shared boundary and existing UV chart remain continuous. New
    skin colors sampled through the source UVs are baked into the head atlas.
    Hair, eyes, ears and back-neck source are protected by material/position.
    """
    if head.get('hunyuan_lower_face_version') == 1:
        return
    part_folder = asset / 'Parts/lower_face'
    assert (part_folder / 'HunyuanSource/generation.json').is_file()
    part = import_lower_face(rig, part_folder)
    part.data.calc_loop_triangles()
    triangles = list(part.data.loop_triangles)
    source_normals = [n.vector.copy() for n in part.data.corner_normals]
    tree = BVHTree.FromPolygons([v.co for v in part.data.vertices],
                               [t.vertices for t in triangles], all_triangles=True)
    source_uv = part.data.uv_layers.active.data
    mesh = head.data
    material = mesh.materials[0]
    image = next(n.image for n in material.node_tree.nodes if n.type == 'TEX_IMAGE')
    pixels = np.asarray(image.pixels[:], dtype=np.float32).reshape(image.size[1], image.size[0], 4)

    def color(uv):
        x = min(image.size[0] - 1, max(0, int(uv.x * image.size[0])))
        y = min(image.size[1] - 1, max(0, int(uv.y * image.size[1])))
        return pixels[y, x, :3]

    # Use original skin color to protect hair in the upper transition. Lower
    # facial shadows and the positional back-neck boundary are handled below.
    skin_sum = np.zeros(len(mesh.vertices))
    face_count = np.zeros(len(mesh.vertices))
    uv_layer = mesh.uv_layers.active.data
    for f in mesh.polygons:
        c = np.mean([color(uv_layer[i].uv) for i in f.loop_indices], axis=0)
        skin = float(c[0] > .035 and c[0] > c[1] * 1.055 and c[0] > c[2] * 1.12)
        for i in f.vertices:
            skin_sum[i] += skin
            face_count[i] += 1
    original_normals = [n.vector.copy() for n in mesh.corner_normals]
    attr = mesh.attributes.new('_GeneratedFaceMask', 'FLOAT', 'POINT')
    normals = mesh.attributes.new('_ProtectedHeadNormal', 'FLOAT_VECTOR', 'CORNER')
    for d, n in zip(normals.data, original_normals):
        d.vector = n
    for v in mesh.vertices:
        p = v.co
        # Facial shadows are anatomy, not holes in a surface mask. Use texture
        # only to protect hair in the upper transition above the nose tip.
        skin = 1. if p.z < 1.498 else smooth(.35, .85, skin_sum[v.index] / max(1, face_count[v.index]))
        w = skin * (1 - smooth(1.498, 1.513, p.z))
        w *= 1 - smooth(-.048, -.024, p.y)
        w *= 1 - smooth(.052, .064, abs(p.x))
        w *= 1 - (1 - smooth(1.439, 1.465, p.z)) * smooth(-.072, -.053, p.y)
        w *= 1 - smooth(1.473, 1.488, p.z) * smooth(.032, .045, abs(p.x)) * smooth(-.065, -.047, p.y)
        attr.data[v.index].value = w
    bm = bmesh.new()
    bm.from_mesh(mesh)
    layer = bm.verts.layers.float['_GeneratedFaceMask']
    edges = [e for e in bm.edges if min(v[layer] for v in e.verts) > .05]
    bmesh.ops.subdivide_edges(bm, edges=edges, cuts=5, use_grid_fill=True)
    bmesh.ops.triangulate(bm, faces=list(bm.faces))
    bm.to_mesh(mesh)
    bm.free()
    mesh.update()
    center = Vector((0, -.032, 1.484))
    transferred = {}
    generated_normals = {}
    distances = []
    mask = mesh.attributes['_GeneratedFaceMask']
    for v in mesh.vertices:
        w = mask.data[v.index].value
        if w < 1e-6:
            continue
        p = v.co.copy()
        direction = (p - center).normalized()
        # The generated mesh contains interior overlaps. Sample from outside
        # so only its visible outer skin reaches the assembled character.
        hit, _, index, _ = tree.ray_cast(center + direction * .3, -direction, .3)
        if hit is None and (p.y > -.055 or p.z < 1.441 or p.z > 1.498):
            hit, _, index, _ = tree.find_nearest(p)
        if hit is None:
            raise AssertionError(('Generated surface missing', v.index, tuple(p)))
        v.co = p.lerp(hit, w)
        distances.append((v.co - p).length)
        transferred[v.index] = (hit, index)
        tri = triangles[index]
        coords = [part.data.vertices[i].co for i in tri.vertices]
        generated_normals[v.index] = barycentric_transform(hit, *coords,
            *[source_normals[i] for i in tri.loops]).normalized()
    mesh.update()
    # Relax only the stitched boundary; retain the regenerated lip/nose/chin
    # surface exactly in the fully replaced central region.
    adjacency = [[] for _ in mesh.vertices]
    for edge in mesh.edges:
        a, b = edge.vertices
        adjacency[a].append(b)
        adjacency[b].append(a)
    for _ in range(6):
        coords = [v.co.copy() for v in mesh.vertices]
        for v in mesh.vertices:
            w = mask.data[v.index].value
            if .001 < w < .999 and v.co.z < 1.498 and adjacency[v.index]:
                mean = sum((coords[i] for i in adjacency[v.index]), Vector()) / len(adjacency[v.index])
                v.co = coords[v.index].lerp(mean, .22 * 4 * w * (1 - w))
    mesh.update()
    generated_image = next(n.image for n in part.data.materials[0].node_tree.nodes if n.type == 'TEX_IMAGE')
    new_pixels = np.asarray(generated_image.pixels[:], dtype=np.float32).reshape(generated_image.size[1], generated_image.size[0], 4)
    new_color = mesh.color_attributes.new(name='GeneratedFaceColor', type='FLOAT_COLOR', domain='CORNER')
    blend = mesh.color_attributes.new(name='GeneratedFaceBlend', type='FLOAT_COLOR', domain='CORNER')
    for loop in mesh.loops:
        w = mask.data[loop.vertex_index].value
        blend.data[loop.index].color = (w, w, w, 1)
        if loop.vertex_index not in transferred:
            continue
        hit, index = transferred[loop.vertex_index]
        tri = triangles[index]
        coords = [part.data.vertices[i].co for i in tri.vertices]
        uvs = [Vector((*source_uv[i].uv, 0)) for i in tri.loops]
        uv = barycentric_transform(hit, *coords, *uvs).xy
        x = max(0., min(generated_image.size[0] - 1., uv.x * generated_image.size[0] - .5))
        y = max(0., min(generated_image.size[1] - 1., uv.y * generated_image.size[1] - .5))
        ix, iy = int(x), int(y)
        jx, jy = min(ix + 1, generated_image.size[0] - 1), min(iy + 1, generated_image.size[1] - 1)
        fx, fy = x - ix, y - iy
        c = ((1 - fy) * ((1 - fx) * new_pixels[iy, ix, :3] + fx * new_pixels[iy, jx, :3]) +
             fy * ((1 - fx) * new_pixels[jy, ix, :3] + fx * new_pixels[jy, jx, :3]))
        if generated_image.colorspace_settings.name == 'sRGB':
            c = np.where(c <= .04045, c / 12.92, ((c + .055) / 1.055) ** 2.4)
        new_color.data[loop.index].color = (*c, 1)
    # Blend generated normals into the new skin, retaining protected upper
    # face/hair custom normals through the BMesh interpolation.
    old_normals = [d.vector.copy() for d in mesh.attributes['_ProtectedHeadNormal'].data]
    mesh.normals_split_custom_set([(0, 0, 0)] * len(mesh.loops))
    mesh.update()
    mesh.normals_split_custom_set([a.lerp(generated_normals.get(l.vertex_index, a),
                                  mask.data[l.vertex_index].value).normalized()
                                  for a, l in zip(old_normals, mesh.loops)])
    mesh.attributes.remove(mesh.attributes['_ProtectedHeadNormal'])
    skull = head.vertex_groups['Head']
    neck = head.vertex_groups['Neck']
    for v in mesh.vertices:
        p = v.co
        old = next((g.weight for g in v.groups if g.group == skull.index), 0)
        top = 1.440 + .035 * smooth(-.052, .018, p.y)
        weight = max(old, smooth(top - .032, top, p.z))
        if p.z > 1.441 and p.y < -.055:
            weight = 1.
        for group, value in ((skull, weight), (neck, 1 - weight)):
            if value:
                group.add([v.index], value, 'REPLACE')
            else:
                group.remove([v.index])
    # Blender bakes original upper-face/hair and generated lower-face colors
    # into one chart. Runtime material names and five texture paths stay stable.
    nodes = material.node_tree.nodes
    links = material.node_tree.links
    bsdf = nodes.get('Principled BSDF')
    old_color = bsdf.inputs['Base Color'].links[0].from_socket
    generated_color = nodes.new('ShaderNodeVertexColor')
    generated_color.layer_name = new_color.name
    factor = nodes.new('ShaderNodeVertexColor')
    factor.layer_name = blend.name
    mix = nodes.new('ShaderNodeMixRGB')
    links.new(factor.outputs['Color'], mix.inputs[0])
    links.new(old_color, mix.inputs[1])
    links.new(generated_color.outputs['Color'], mix.inputs[2])
    links.new(mix.outputs[0], bsdf.inputs['Base Color'])
    mesh.uv_layers.active_index = 0
    mesh.uv_layers[0].active_render = True
    part.hide_render = True
    if bake:
        atlas = bpy.data.images.new('Zero07_head_GeneratedAtlas', width=2048, height=2048, alpha=True)
        target = nodes.new('ShaderNodeTexImage')
        target.image = atlas
        nodes.active = target
        bpy.ops.object.select_all(action='DESELECT')
        head.select_set(True)
        bpy.context.view_layer.objects.active = head
        scene = bpy.context.scene
        previous_engine = scene.render.engine
        scene.render.engine = 'CYCLES'
        scene.cycles.samples = 1
        scene.render.bake.use_pass_direct = False
        scene.render.bake.use_pass_indirect = False
        scene.render.bake.use_pass_color = True
        scene.render.bake.margin = 12
        bpy.ops.object.bake(type='DIFFUSE')
        atlas.filepath_raw = str(asset / 'Textures/head_BaseColor.png')
        atlas.file_format = 'PNG'
        atlas.save()
        atlas.pack()
        image.name = 'Previous_head_BaseColor'
        atlas.name = 'Zero07_head_BaseColor'
        for node in list(nodes):
            if node.type not in ('OUTPUT_MATERIAL', 'BSDF_PRINCIPLED'):
                nodes.remove(node)
        final = nodes.new('ShaderNodeTexImage')
        final.image = atlas
        links.new(final.outputs['Color'], bsdf.inputs['Base Color'])
        scene.render.engine = previous_engine
        mesh.color_attributes.remove(blend)
        mesh.color_attributes.remove(new_color)
    head['hunyuan_lower_face_version'] = 1
    head['chin_refinement'] = 'Hunyuan regenerated lips, cheeks and jaw; connected surface transfer, blended seam and baked head atlas'
    full = [v for v in mesh.vertices if mask.data[v.index].value > .999999]
    error = max(tree.find_nearest(v.co)[3] for v in full)
    assert error < 1e-6, ('Regenerated surface transfer deviation', error)
    bm = bmesh.new()
    bm.from_mesh(mesh)
    assert all(e.is_manifold for e in bm.edges), 'Replacement opened the closed head surface'
    bm.free()
    record = dict(source='Parts/lower_face/HunyuanSource/textured_mesh.glb',
                  sourceSha256=hashlib.sha256((part_folder / 'HunyuanSource/textured_mesh.glb').read_bytes()).hexdigest(),
                  method='Radial transfer of regenerated surface into subdivided connected skin topology; generated UV color baked to existing head atlas',
                  replacedVertices=len(transferred), fullyGeneratedVertices=sum(d.value > .999 for d in mask.data),
                  maxReplacementMeters=max(distances), bones=len(rig.data.bones),
                  generatedSurfaceMaxDeviationMeters=error, closedConnectedBoundary=True,
                  protected='hair, eyes, ears, back neck, other body meshes and all actions',
                  alignment=dict(height=.104, base=1.408, centerY=-.045, widthScale=1.11))
    (part_folder / 'assembly.json').write_text(json.dumps(record, indent=2), encoding='utf-8')
    mesh.attributes.remove(mask)
    bpy.data.objects.remove(part, do_unlink=True)
    bpy.context.view_layer.update()
    print('HUNYUAN_LOWER_FACE_REPLACED', record, flush=True)


def bind_only():
    bpy.ops.wm.open_mainfile(filepath=str(ASSET / 'ZeroModular_v07.blend'))
    rig = bpy.data.objects['ZeroV04Rig']
    rig.animation_data.action = None
    for b in rig.pose.bones:
        b.matrix_basis.identity()
    part = import_lower_face(rig)
    # Remove invalid/degenerate source elements only from the bound review
    # copy. Keep the raw Hunyuan GLB intact for reconstruction provenance.
    cleaned = part.data.validate(verbose=True, clean_customdata=False)
    bpy.ops.object.select_all(action='DESELECT')
    rig.select_set(True)
    part.select_set(True)
    bpy.context.view_layer.objects.active = rig
    bpy.ops.export_scene.gltf(filepath=str(PART / 'rigged.glb'), export_format='GLB',
                              use_selection=True, export_animations=False)
    for obj in list(bpy.data.objects):
        if obj.type == 'MESH' and obj != part:
            bpy.data.objects.remove(obj, do_unlink=True)
    scene = bpy.context.scene
    cam = scene.camera
    scene.render.resolution_x = 768
    scene.render.resolution_y = 768
    scene.render.resolution_percentage = 100
    cam.data.ortho_scale = .18
    for name, location in (('front', (0, -3, 1.466)), ('back', (0, 3, 1.466)),
                           ('left', (-3, 0, 1.466)), ('right', (3, 0, 1.466))):
        cam.location = location
        cam.rotation_euler = (Vector((0, -.02, 1.466)) - cam.location).to_track_quat('-Z', 'Y').to_euler()
        scene.render.filepath = str(PART / (name + '-mesh.png'))
        bpy.ops.render.render(write_still=True)
    bpy.ops.wm.save_as_mainfile(filepath=str(PART / 'lower_face.blend'))
    record = dict(bones=len(rig.data.bones), vertices=len(part.data.vertices),
                  cleanedInvalidSourceElements=cleaned,
                  bounds=[[min(v.co[i] for v in part.data.vertices) for i in range(3)],
                          [max(v.co[i] for v in part.data.vertices) for i in range(3)]],
                  stage='Generated fragment bound to the shared skeleton at the final assembly alignment')
    (PART / 'binding.json').write_text(json.dumps(record, indent=2), encoding='utf-8')
    print('LOWER_FACE_BOUND', record, flush=True)


if __name__ == '__main__':
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--bind-only', action='store_true')
    opts = parser.parse_args(sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else [])
    if opts.bind_only:
        bind_only()
    else:
        parser.error('Use --bind-only; assemble through build_zero_modular.py or zero_modular_proportions.py')
