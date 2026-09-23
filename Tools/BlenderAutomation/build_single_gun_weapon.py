"""Fit FireWarden's CC0 pistol to Zero's existing weapon socket and handling rig."""

import sys
from pathlib import Path

import bpy
from mathutils import Vector


ROOT = Path(__file__).resolve().parents[2]
SOURCE = ROOT / "Blender/ThirdParty/FireWardenPistol/Pistol.blend"


def material(name, color, metallic, roughness):
    result = bpy.data.materials.new(name)
    result.diffuse_color = (*color, 1)
    result.use_nodes = True
    shader = result.node_tree.nodes.get("Principled BSDF")
    shader.inputs["Base Color"].default_value = (*color, 1)
    shader.inputs["Metallic"].default_value = metallic
    shader.inputs["Roughness"].default_value = roughness
    return result


def anchor(name, position, parent):
    result = bpy.data.objects.new(name, None)
    bpy.context.collection.objects.link(result)
    result.location = position
    result.parent = parent
    return result


def build_assets(blend_path, fbx_path, preview_path):
    blend_path, fbx_path, preview_path = (Path(path).resolve() for path in
                                          (blend_path, fbx_path, preview_path))
    for path in (blend_path, fbx_path, preview_path):
        path.parent.mkdir(parents=True, exist_ok=True)
    bpy.ops.wm.open_mainfile(filepath=str(SOURCE))

    keep = {
        "Pistol": "Frame", "slide": "Slide", "barrel": "Barrel",
        "hammer": "Hammer", "night sights": "Sights",
        "magazine (loaded)": "MagazineBase", "trigger": "Trigger",
    }
    for obj in list(bpy.data.objects):
        if obj.name not in keep:
            bpy.data.objects.remove(obj, do_unlink=True)
    meshes = []
    for old, new in keep.items():
        obj = bpy.data.objects.get(old)
        if obj is None or obj.type != "MESH":
            raise ValueError(f"Source pistol is missing {old}")
        obj.name = new
        obj.scale.x *= 1.18  # The accepted glove is wider than the source grip.
        meshes.append(obj)

    dark = material("FireWarden blued slide", (.045, .055, .067), .68, .34)
    steel = material("FireWarden steel frame", (.16, .19, .21), .56, .40)
    grip = material("FireWarden dark grip", (.075, .054, .045), .10, .65)
    inset = material("FireWarden recessed parts", (.016, .021, .026), .3, .55)
    for obj in meshes:
        obj.data.materials.clear()
        if obj.name == "Frame":
            obj.data.materials.append(steel)
            obj.data.materials.append(grip)
            for face in obj.data.polygons:
                center = obj.matrix_world @ face.center
                face.material_index = int(center.y > -.027 and center.z < .072)
        else:
            obj.data.materials.append(
                dark if obj.name == "Slide" else
                inset if obj.name == "Trigger" else steel)

    root = anchor("SingleGun", (0, 0, 0), None)
    for obj in meshes:
        world = obj.matrix_world.copy()
        obj.parent = root
        obj.matrix_world = world
    sights = bpy.data.objects["Sights"]
    world = sights.matrix_world.copy()
    sights.parent = bpy.data.objects["Slide"]
    sights.matrix_world = world
    # Offset the handle toward the curled fingertips. The finger roots stay
    # outside one side of the grip while their tips reach around the other.
    anchor("GripAnchor", (-.01, .01, .05), root)
    anchor("MuzzleAnchor", (0, -.192, .078), root)
    anchor("BarrelMouth", (0, -.17, .078), root)
    anchor("RearSight", (0, .005, .152), root)
    anchor("FrontSight", (0, -.165, .152), root)

    bpy.ops.wm.save_as_mainfile(filepath=str(blend_path))
    bpy.ops.object.select_all(action="DESELECT")
    for obj in (root, *meshes, *[bpy.data.objects[name] for name in
                                 ("GripAnchor", "MuzzleAnchor", "BarrelMouth", "RearSight", "FrontSight")]):
        obj.select_set(True)
    bpy.context.view_layer.objects.active = root
    bpy.ops.export_scene.fbx(
        filepath=str(fbx_path), use_selection=True,
        object_types={"EMPTY", "MESH"}, apply_unit_scale=True,
        apply_scale_options="FBX_SCALE_UNITS", axis_forward="-Z", axis_up="Y",
        bake_anim=False, use_mesh_modifiers=True,
    )

    world = bpy.data.worlds.new("Preview world")
    bpy.context.scene.world = world
    world.use_nodes = True
    world.node_tree.nodes["Background"].inputs["Color"].default_value = (.14, .17, .21, 1)
    world.node_tree.nodes["Background"].inputs["Strength"].default_value = .8
    bpy.ops.object.camera_add(location=(.36, -.43, .29))
    camera = bpy.context.object
    camera.rotation_euler = (Vector((0, -.06, .055)) - camera.location).to_track_quat("-Z", "Y").to_euler()
    camera.data.type = "ORTHO"
    camera.data.ortho_scale = .36
    bpy.context.scene.camera = camera
    bpy.ops.object.light_add(type="AREA", location=(.15, -.23, .5))
    bpy.context.object.data.energy = 85
    bpy.context.object.data.size = .55
    scene = bpy.context.scene
    scene.render.engine = "CYCLES"
    scene.cycles.samples = 24
    scene.render.resolution_x = 960
    scene.render.resolution_y = 720
    scene.render.image_settings.file_format = "PNG"
    scene.render.filepath = str(preview_path)
    bpy.ops.render.render(write_still=True)
    print(f"SINGLE_GUN_WEAPON_READY blend={blend_path} fbx={fbx_path} preview={preview_path}")


if __name__ == "__main__":
    args = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    build_assets(
        Path(args[0]) if len(args) > 0 else ROOT / "Blender/Weapons/SingleGun.blend",
        Path(args[1]) if len(args) > 1 else ROOT / "Unity/Assets/Art/Weapons/SingleGun.fbx",
        Path(args[2]) if len(args) > 2 else ROOT / "Blender/Weapons/SingleGun-preview.png",
    )
