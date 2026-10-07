"""Local chin refinement on the assembled, shortened-neck v07 character."""
import bmesh
import bpy
from mathutils import Matrix, Vector

CHIN_REFINEMENT_VERSION = 1


def smooth(a, b, x):
    t = max(0, min(1, (x - a) / (b - a)))
    return t * t * (3 - 2 * t)


def jaw_surface_mask(p):
    return ((1 - smooth(1.440, 1.459, p.z)) *
            (1 - smooth(.020, .035, p.y)) *
            (1 - smooth(.070, .090, abs(p.x))))


def refine_chin(rig, head):
    """Round the chin and bind the jaw to the skull, with a throat transition.

    This runs after shorten_neck on both the full builder and existing model.
    Refinement is baked once. The nose, mouth, eyes and hair keep their original
    positions and corner normals; local edge subdivision interpolates UVs.
    """
    previous = int(head.get('chin_refinement_version', 0))
    if previous == CHIN_REFINEMENT_VERSION:
        return
    assert previous == 0, 'Rebuild from the source parts to revise a baked chin correction'
    assert abs(float(rig.get('zero07_neck_reduction_meters', 0)) - .025) < 1e-7
    assert rig.animation_data is None or rig.animation_data.action is None
    assert all(b.matrix_basis == Matrix.Identity(4) for b in rig.pose.bones)
    mesh = head.data
    # Capture before creating the attribute, since mesh edits invalidate the
    # lazy corner-normal collection. BMesh interpolates this corner attribute.
    original = [n.vector.copy() for n in mesh.corner_normals]
    normal_attr = mesh.attributes.new('_OriginalFaceNormal', 'FLOAT_VECTOR', 'CORNER')
    for d, n in zip(normal_attr.data, original):
        d.vector = n
    for v in mesh.vertices:
        p = v.co
        w = ((1 - smooth(-.060, -.022, p.y)) *
             (1 - smooth(.045, .080, abs(p.x))) *
             (1 - smooth(1.432, 1.460, p.z)) *
             smooth(1.418, 1.433, p.z))
        p.x *= 1 + .16 * w
        p.y += .004 * w
        p.z += .007 * w
    mesh.update()
    bm = bmesh.new()
    try:
        bm.from_mesh(mesh)
        edges = [e for e in bm.edges if all(
            v.co.z < 1.460 and abs(v.co.x) < .090 and v.co.y < .025 for v in e.verts)]
        bmesh.ops.subdivide_edges(bm, edges=edges, cuts=2, use_grid_fill=True)
        for _ in range(4):
            coords = {v: v.co.copy() for v in bm.verts}
            for v in bm.verts:
                p = coords[v]
                w = jaw_surface_mask(p) * smooth(1.417, 1.431, p.z)
                if w and v.link_edges:
                    avg = sum((coords[e.other_vert(v)] for e in v.link_edges), Vector()) / len(v.link_edges)
                    v.co = p.lerp(avg, .22 * w)
        bmesh.ops.triangulate(bm, faces=list(bm.faces))
        bm.to_mesh(mesh)
    finally:
        bm.free()
    mesh.update()
    original = [d.vector.copy() for d in mesh.attributes['_OriginalFaceNormal'].data]
    mesh.normals_split_custom_set([(0, 0, 0)] * len(mesh.loops))
    mesh.update()
    automatic = [n.vector.copy() for n in mesh.corner_normals]
    normals = [old.lerp(new, jaw_surface_mask(mesh.vertices[loop.vertex_index].co)).normalized()
               for loop, old, new in zip(mesh.loops, original, automatic)]
    mesh.normals_split_custom_set(normals)
    mesh.attributes.remove(mesh.attributes['_OriginalFaceNormal'])
    skull = head.vertex_groups['Head']
    neck = head.vertex_groups['Neck']
    for v in mesh.vertices:
        p = v.co
        # The boundary follows the underside of the jaw, rather than a flat
        # height plane through the chin. Never reduce existing skull binding.
        top = 1.440 + .035 * smooth(-.052, .018, p.y)
        old = next((g.weight for g in v.groups if g.group == skull.index), 0)
        weight = max(old, smooth(top - .032, top, p.z))
        for group, value in ((skull, weight), (neck, 1 - weight)):
            if value > 0:
                group.add([v.index], value, 'REPLACE')
            else:
                group.remove([v.index])
    mesh.update()
    head['chin_refinement_version'] = CHIN_REFINEMENT_VERSION
    head['chin_refinement'] = 'Shorter round chin; local jaw/throat subdivision; rigid skull jaw and blended throat; face normals retained'
    bpy.context.view_layer.update()


def render_chin_review(rig, review):
    scene = bpy.context.scene
    cam = scene.camera
    target = Vector((0, -.045, 1.485))
    cam.data.ortho_scale = .25
    for name, location in (('chin-front', (0, -3, 1.485)),
                           ('chin-side', (3, 0, 1.485)),
                           ('chin-threequarter', (3, -5, 1.485))):
        cam.location = location
        cam.rotation_euler = (target - cam.location).to_track_quat('-Z', 'Y').to_euler()
        scene.render.filepath = str(review / (name + '.png'))
        bpy.ops.render.render(write_still=True)
