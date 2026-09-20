"""Build a standalone placeholder SingleGun with grip and muzzle anchors."""

import math
import sys
from pathlib import Path

import bpy
from mathutils import Vector


PROJECT_ROOT = Path(__file__).resolve().parents[2]


def _material(name, color, metallic, roughness):
    material = bpy.data.materials.new(name)
    material.diffuse_color = (*color, 1.0)
    material.use_nodes = True
    shader = material.node_tree.nodes.get("Principled BSDF")
    shader.inputs["Base Color"].default_value = (*color, 1.0)
    shader.inputs["Metallic"].default_value = metallic
    shader.inputs["Roughness"].default_value = roughness
    return material


def _part(name, position, half_size, material, bevel=0.02):
    bpy.ops.mesh.primitive_cube_add(size=2, location=position)
    obj = bpy.context.object
    obj.name = name
    obj.scale = half_size
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    if bevel:
        modifier = obj.modifiers.new("Machined edges", "BEVEL")
        modifier.width = bevel
        modifier.segments = 2
        bpy.ops.object.modifier_apply(modifier=modifier.name)
        normals = obj.modifiers.new("Weighted normals", "WEIGHTED_NORMAL")
        bpy.ops.object.modifier_apply(modifier=normals.name)
    obj.data.materials.append(material)
    return obj


def _profile(name, outline, half_width, material, bevel=0.004):
    """Extrude a side silhouette along X; outline uses (front/back Y, height Z)."""
    count = len(outline)
    vertices = [(-half_width, y, z) for y, z in outline]
    vertices += [(half_width, y, z) for y, z in outline]
    faces = [tuple(reversed(range(count))), tuple(range(count, count * 2))]
    for index in range(count):
        next_index = (index + 1) % count
        faces.append((index, next_index, next_index + count, index + count))
    mesh = bpy.data.meshes.new(name)
    mesh.from_pydata(vertices, [], faces)
    mesh.update()
    obj = bpy.data.objects.new(name, mesh)
    bpy.context.collection.objects.link(obj)
    modifier = obj.modifiers.new("Rounded machined edges", "BEVEL")
    modifier.width = bevel
    modifier.segments = 2
    bpy.context.view_layer.objects.active = obj
    bpy.ops.object.modifier_apply(modifier=modifier.name)
    obj.data.materials.append(material)
    return obj


def _cylinder(name, position, radius, depth, material):
    bpy.ops.mesh.primitive_cylinder_add(vertices=16, radius=radius, depth=depth,
                                        location=position, rotation=(math.pi / 2, 0, 0))
    obj = bpy.context.object
    obj.name = name
    obj.data.materials.append(material)
    return obj


def _anchor(name, position):
    obj = bpy.data.objects.new(name, None)
    bpy.context.collection.objects.link(obj)
    obj.empty_display_type = "ARROWS"
    obj.empty_display_size = 0.09
    obj.location = position
    return obj


def _look_at(obj, point):
    obj.rotation_euler = (Vector(point) - obj.location).to_track_quat("-Z", "Y").to_euler()


def _render_preview(path):
    world = bpy.data.worlds.new("Preview world")
    bpy.context.scene.world = world
    world.use_nodes = True
    world.node_tree.nodes["Background"].inputs["Color"].default_value = (0.16, 0.19, 0.23, 1)
    world.node_tree.nodes["Background"].inputs["Strength"].default_value = 0.7
    bpy.ops.object.camera_add(location=(0.70, -0.55, 0.35))
    camera = bpy.context.object
    camera.name = "PreviewCamera"
    _look_at(camera, (0, -0.04, 0.015))
    camera.data.type = "ORTHO"
    camera.data.ortho_scale = 0.82
    bpy.context.scene.camera = camera
    bpy.ops.object.light_add(type="AREA", location=(0.35, -0.32, 0.8))
    key = bpy.context.object
    key.name = "PreviewLight"
    key.data.energy = 95
    key.data.shape = "DISK"
    key.data.size = 0.9
    bpy.context.scene.render.engine = "CYCLES"
    bpy.context.scene.cycles.samples = 24
    bpy.context.scene.render.resolution_x = 1000
    bpy.context.scene.render.resolution_y = 700
    bpy.context.scene.render.resolution_percentage = 100
    bpy.context.scene.render.image_settings.file_format = "PNG"
    bpy.context.scene.render.filepath = str(path)
    bpy.ops.render.render(write_still=True)


def build_assets(blend_path, fbx_path, preview_path):
    blend_path = Path(blend_path).resolve()
    fbx_path = Path(fbx_path).resolve()
    preview_path = Path(preview_path).resolve()
    for path in (blend_path, fbx_path, preview_path):
        path.parent.mkdir(parents=True, exist_ok=True)

    bpy.ops.object.select_all(action="SELECT")
    bpy.ops.object.delete(use_global=False)
    dark = _material("1911 blued steel", (0.055, 0.065, 0.075), 0.72, 0.30)
    steel = _material("1911 satin steel", (0.23, 0.25, 0.27), 0.78, 0.28)
    walnut = _material("1911 walnut", (0.12, 0.055, 0.028), 0.0, 0.68)
    inset = _material("1911 recessed details", (0.012, 0.016, 0.020), 0.35, 0.55)

    root = _anchor("SingleGun", (0, 0, 0))
    _profile("Slide", [(-0.330, 0.125), (-0.330, 0.180), (-0.320, 0.204),
                       (0.108, 0.204), (0.125, 0.185), (0.125, 0.125)], 0.047, dark, 0.007)
    _profile("Frame", [(-0.288, 0.121), (0.13, 0.121), (0.127, 0.055),
                       (0.045, 0.045), (-0.09, 0.052), (-0.27, 0.065)], 0.039, steel, 0.004)
    _profile("GripBody", [(0.036, 0.066), (0.128, 0.063), (0.167, -0.211),
                          (0.058, -0.211), (0.014, -0.020)], 0.033, dark, 0.006)
    for side, x in (("Left", -0.036), ("Right", 0.036)):
        panel = _profile(f"Grip{side}", [(0.043, 0.017), (0.122, 0.017),
                                        (0.153, -0.190), (0.065, -0.190)], 0.004, walnut, 0.003)
        panel.location.x = x
        for index, z in enumerate((-0.025, -0.162)):
            _part(f"GripScrew{side}{index}", (x + (0.005 if x > 0 else -0.005),
                 0.09 + (-z * 0.12), z), (0.003, 0.006, 0.006), steel, 0.001)
    _profile("TriggerGuardFront", [(-0.099, 0.048), (-0.099, -0.068),
                                   (-0.080, -0.098), (-0.072, -0.081),
                                   (-0.083, -0.064), (-0.083, 0.048)], 0.006, dark, 0.002)
    _profile("TriggerGuardBottom", [(-0.081, -0.098), (0.045, -0.098),
                                    (0.061, -0.036), (0.046, -0.035),
                                    (0.032, -0.081), (-0.072, -0.081)], 0.006, dark, 0.002)
    _part("Trigger", (0, -0.026, -0.025), (0.004, 0.005, 0.034), inset, 0.001)
    _part("MagazineBase", (0, 0.112, -0.216), (0.040, 0.060, 0.007), steel, 0.003)
    _part("Beavertail", (0, 0.142, 0.099), (0.039, 0.033, 0.009), dark, 0.004)
    _part("Hammer", (0, 0.135, 0.207), (0.011, 0.019, 0.021), steel, 0.004)
    _part("RearSight", (0, 0.077, 0.217), (0.036, 0.015, 0.013), inset, 0.003)
    _part("FrontSight", (0, -0.293, 0.215), (0.015, 0.010, 0.012), inset, 0.002)
    _cylinder("BarrelMouth", (0, -0.334, 0.157), 0.020, 0.007, inset)
    _part("EjectionPort", (0.048, -0.059, 0.172), (0.002, 0.041, 0.012), inset, 0.001)
    _part("ThumbSafety", (0.052, 0.084, 0.110), (0.005, 0.023, 0.004), steel, 0.001)
    _part("SlideStop", (0.052, 0.013, 0.101), (0.005, 0.019, 0.004), steel, 0.001)
    for side, x in (("Left", -0.049), ("Right", 0.049)):
        for index in range(6):
            _part(f"RearSerration{side}{index}", (x, 0.046 + index * 0.010, 0.162),
                  (0.002, 0.002, 0.027), inset, 0.0005)
    grip_anchor = _anchor("GripAnchor", (0, 0.10, -0.08))
    muzzle_anchor = _anchor("MuzzleAnchor", (0, -0.338, 0.157))

    export_objects = [root, grip_anchor, muzzle_anchor]
    for obj in list(bpy.context.scene.objects):
        if obj.type == "MESH":
            obj.parent = root
            export_objects.append(obj)
    grip_anchor.parent = root
    muzzle_anchor.parent = root

    bpy.ops.wm.save_as_mainfile(filepath=str(blend_path))
    bpy.ops.object.select_all(action="DESELECT")
    for obj in export_objects:
        obj.select_set(True)
    bpy.context.view_layer.objects.active = root
    bpy.ops.export_scene.fbx(filepath=str(fbx_path), use_selection=True,
                             object_types={"EMPTY", "MESH"}, apply_unit_scale=True,
                             apply_scale_options="FBX_SCALE_UNITS", axis_forward="-Z", axis_up="Y",
                             bake_anim=False, use_mesh_modifiers=True)
    bpy.ops.object.select_all(action="DESELECT")
    _render_preview(preview_path)
    print(f"SINGLE_GUN_WEAPON_READY blend={blend_path} fbx={fbx_path} preview={preview_path}")


def main():
    args = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    blend = Path(args[0]) if len(args) > 0 else PROJECT_ROOT / "Blender/Weapons/SingleGun.blend"
    fbx = Path(args[1]) if len(args) > 1 else PROJECT_ROOT / "Unity/Assets/Art/Weapons/SingleGun.fbx"
    preview = Path(args[2]) if len(args) > 2 else PROJECT_ROOT / "Blender/Weapons/SingleGun-preview.png"
    build_assets(blend, fbx, preview)


if __name__ == "__main__":
    main()
