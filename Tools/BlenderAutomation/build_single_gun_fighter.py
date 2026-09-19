"""Build the reproducible SingleGun low-poly fighter and export it for Unity."""

import math
import sys
from pathlib import Path

import bpy
from mathutils import Vector


SCRIPT_DIR = Path(__file__).resolve().parent
PROJECT_ROOT = SCRIPT_DIR.parents[1]


def _clear_scene():
    bpy.ops.object.select_all(action="SELECT")
    bpy.ops.object.delete(use_global=False)
    for collection in (
        bpy.data.armatures,
        bpy.data.meshes,
        bpy.data.materials,
        bpy.data.actions,
    ):
        for item in list(collection):
            collection.remove(item)


def _material(name, color, metallic=0.0, roughness=0.55):
    material = bpy.data.materials.new(name)
    material.diffuse_color = (*color, 1.0)
    material.metallic = metallic
    material.roughness = roughness
    return material


def _bevelled_cube(name, location, scale, material, bevel=0.08):
    bpy.ops.mesh.primitive_cube_add(location=location)
    obj = bpy.context.object
    obj.name = name
    obj.scale = scale
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    modifier = obj.modifiers.new("Soft bevel", "BEVEL")
    modifier.width = bevel
    modifier.segments = 2
    bpy.context.view_layer.objects.active = obj
    bpy.ops.object.modifier_apply(modifier=modifier.name)
    obj.data.materials.append(material)
    return obj


def _low_poly_sphere(name, location, scale, material):
    bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=2, radius=1.0, location=location)
    obj = bpy.context.object
    obj.name = name
    obj.scale = scale
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    obj.data.materials.append(material)
    return obj


def _build_armature():
    data = bpy.data.armatures.new("FighterRig")
    rig = bpy.data.objects.new("FighterRig", data)
    bpy.context.collection.objects.link(rig)
    bpy.context.view_layer.objects.active = rig
    rig.select_set(True)
    bpy.ops.object.mode_set(mode="EDIT")

    root = data.edit_bones.new("Root")
    root.head = (0.0, 0.0, 0.0)
    root.tail = (0.0, 0.0, 0.25)

    spine = data.edit_bones.new("Spine")
    spine.head = (0.0, 0.0, 0.75)
    spine.tail = (0.0, 0.0, 1.55)
    spine.parent = root

    head = data.edit_bones.new("Head")
    head.head = (0.0, 0.0, 1.55)
    head.tail = (0.0, 0.0, 2.05)
    head.parent = spine
    head.use_connect = True

    for side, x in (("L", -0.38), ("R", 0.38)):
        arm = data.edit_bones.new(f"Arm.{side}")
        arm.head = (x * 0.35, 0.0, 1.45)
        arm.tail = (x, -0.18, 1.05)
        arm.parent = spine

        leg = data.edit_bones.new(f"Leg.{side}")
        leg.head = (x * 0.45, 0.0, 0.82)
        leg.tail = (x * 0.62, 0.0, 0.05)
        leg.parent = root

    bpy.ops.object.mode_set(mode="POSE")
    for pose_bone in rig.pose.bones:
        pose_bone.rotation_mode = "XYZ"
    bpy.ops.object.mode_set(mode="OBJECT")
    return rig


def _skin_to_bone(obj, rig, bone_name):
    world_matrix = obj.matrix_world.copy()
    obj.parent = rig
    obj.matrix_world = world_matrix
    group = obj.vertex_groups.new(name=bone_name)
    group.add(range(len(obj.data.vertices)), 1.0, "REPLACE")
    modifier = obj.modifiers.new("FighterRig", "ARMATURE")
    modifier.object = rig


def _build_meshes(rig):
    teal = _material("Fighter teal", (0.035, 0.31, 0.34), metallic=0.15, roughness=0.42)
    cloth = _material("Coat cloth", (0.025, 0.075, 0.10), roughness=0.78)
    skin = _material("Neutral mask", (0.50, 0.58, 0.55), roughness=0.62)
    visor = _material("YuanQi visor", (0.10, 0.92, 0.92), metallic=0.25, roughness=0.20)
    metal = _material("Rifle metal", (0.035, 0.045, 0.055), metallic=0.82, roughness=0.28)
    energy = _material("Rifle energy", (1.0, 0.28, 0.05), metallic=0.10, roughness=0.18)

    body = _bevelled_cube("Body", (0.0, 0.0, 1.18), (0.34, 0.23, 0.43), teal, 0.14)
    _skin_to_bone(body, rig, "Spine")
    coat = _bevelled_cube("Coat", (0.0, 0.16, 0.86), (0.43, 0.12, 0.38), cloth, 0.09)
    coat.rotation_euler.x = math.radians(-8.0)
    _skin_to_bone(coat, rig, "Spine")
    head = _low_poly_sphere("Head", (0.0, 0.0, 1.78), (0.27, 0.25, 0.31), skin)
    _skin_to_bone(head, rig, "Head")
    visor_mesh = _bevelled_cube("Visor", (0.0, -0.235, 1.82), (0.22, 0.035, 0.075), visor, 0.025)
    _skin_to_bone(visor_mesh, rig, "Head")

    for side, x in (("L", -0.40), ("R", 0.40)):
        shoulder = _low_poly_sphere(f"Shoulder.{side}", (x, -0.01, 1.43), (0.18, 0.18, 0.18), teal)
        _skin_to_bone(shoulder, rig, f"Arm.{side}")
        arm = _bevelled_cube(f"Forearm.{side}", (x, -0.19, 1.18), (0.13, 0.22, 0.13), cloth, 0.06)
        arm.rotation_euler.x = math.radians(-18.0)
        _skin_to_bone(arm, rig, f"Arm.{side}")
        leg = _bevelled_cube(f"Leg.{side}", (x * 0.50, 0.0, 0.43), (0.16, 0.18, 0.40), cloth, 0.07)
        _skin_to_bone(leg, rig, f"Leg.{side}")
        boot = _bevelled_cube(f"Boot.{side}", (x * 0.50, -0.08, 0.09), (0.19, 0.29, 0.11), metal, 0.05)
        _skin_to_bone(boot, rig, f"Leg.{side}")

    rifle = _bevelled_cube("Rifle", (0.27, -0.55, 1.28), (0.10, 0.58, 0.09), metal, 0.045)
    stock = _bevelled_cube("RifleStock", (0.27, 0.01, 1.22), (0.14, 0.24, 0.14), cloth, 0.06)
    barrel = _bevelled_cube("RifleBarrel", (0.27, -1.08, 1.30), (0.055, 0.28, 0.055), metal, 0.025)
    chamber = _low_poly_sphere("RifleChamber", (0.27, -0.52, 1.30), (0.15, 0.19, 0.15), energy)

    for part in (rifle, stock, barrel, chamber):
        world_matrix = part.matrix_world.copy()
        part.parent = rig
        part.parent_type = "BONE"
        part.parent_bone = "Arm.R"
        part.matrix_world = world_matrix

    muzzle = bpy.data.objects.new("MuzzleAnchor", None)
    bpy.context.collection.objects.link(muzzle)
    muzzle.empty_display_type = "SPHERE"
    muzzle.empty_display_size = 0.08
    muzzle.location = (0.27, -1.38, 1.30)
    world_matrix = muzzle.matrix_world.copy()
    muzzle.parent = rig
    muzzle.parent_type = "BONE"
    muzzle.parent_bone = "Arm.R"
    muzzle.matrix_world = world_matrix

    return [obj for obj in bpy.context.scene.objects if obj.type in {"MESH", "ARMATURE", "EMPTY"}]


def _reset_pose(rig):
    for pose_bone in rig.pose.bones:
        pose_bone.location = Vector((0.0, 0.0, 0.0))
        pose_bone.rotation_euler = Vector((0.0, 0.0, 0.0))
        pose_bone.scale = Vector((1.0, 1.0, 1.0))


def _key_pose(rig, frame, rotations=None, locations=None):
    rotations = rotations or {}
    locations = locations or {}
    for bone_name, rotation in rotations.items():
        bone = rig.pose.bones[bone_name]
        bone.rotation_euler = tuple(math.radians(value) for value in rotation)
        bone.keyframe_insert(data_path="rotation_euler", frame=frame, group=bone_name)
    for bone_name, location in locations.items():
        bone = rig.pose.bones[bone_name]
        bone.location = location
        bone.keyframe_insert(data_path="location", frame=frame, group=bone_name)


def _action(rig, name, keyframes):
    _reset_pose(rig)
    action = bpy.data.actions.new(name)
    rig.animation_data_create()
    rig.animation_data.action = action
    for frame, rotations, locations in keyframes:
        _key_pose(rig, frame, rotations, locations)
    action.frame_start = 1
    action.frame_end = 24
    for layer in action.layers:
        for strip in layer.strips:
            for channelbag in strip.channelbags:
                for fcurve in channelbag.fcurves:
                    for point in fcurve.keyframe_points:
                        point.interpolation = "BEZIER"
    return action


def _build_actions(rig):
    _action(rig, "Idle", [
        (1, {"Spine": (0, 0, -2), "Arm.L": (-8, 0, -6), "Arm.R": (-12, 0, 5)}, {}),
        (12, {"Spine": (1.5, 0, 2), "Arm.L": (-5, 0, -3), "Arm.R": (-9, 0, 3)}, {"Root": (0, 0, 0.015)}),
        (24, {"Spine": (0, 0, -2), "Arm.L": (-8, 0, -6), "Arm.R": (-12, 0, 5)}, {"Root": (0, 0, 0)}),
    ])
    _action(rig, "Charge", [
        (1, {"Spine": (0, 0, 0), "Arm.L": (-8, 0, -6), "Arm.R": (-12, 0, 5)}, {}),
        (12, {"Spine": (-9, 0, 0), "Head": (8, 0, 0), "Arm.L": (-36, 0, -28), "Arm.R": (-34, 0, 20)}, {"Root": (0, 0.03, -0.03)}),
        (24, {"Spine": (0, 0, 0), "Arm.L": (-8, 0, -6), "Arm.R": (-12, 0, 5)}, {}),
    ])
    _action(rig, "Fire", [
        (1, {"Spine": (0, 0, 0), "Arm.L": (-18, 0, -12), "Arm.R": (-22, 0, 8)}, {}),
        (7, {"Spine": (-7, 0, 0), "Arm.L": (-32, 0, -18), "Arm.R": (-38, 0, 12)}, {"Root": (0, 0.08, 0)}),
        (14, {"Spine": (3, 0, 0), "Arm.L": (-12, 0, -8), "Arm.R": (-16, 0, 5)}, {"Root": (0, -0.025, 0)}),
        (24, {"Spine": (0, 0, 0), "Arm.L": (-18, 0, -12), "Arm.R": (-22, 0, 8)}, {}),
    ])
    _action(rig, "Hit", [
        (1, {"Spine": (0, 0, 0), "Head": (0, 0, 0)}, {}),
        (8, {"Spine": (12, 0, 15), "Head": (-12, 0, -8), "Arm.L": (8, 0, -20), "Arm.R": (5, 0, 20)}, {"Root": (0, 0.10, -0.05)}),
        (24, {"Spine": (0, 0, 0), "Head": (0, 0, 0)}, {}),
    ])
    _action(rig, "Defeat", [
        (1, {"Root": (0, 0, 0), "Spine": (0, 0, 0)}, {}),
        (12, {"Root": (0, 42, 0), "Spine": (10, 0, 16), "Arm.L": (18, 0, -25), "Arm.R": (20, 0, 30)}, {"Root": (0, 0.04, -0.18)}),
        (24, {"Root": (0, 82, 0), "Spine": (18, 0, 24), "Arm.L": (35, 0, -35), "Arm.R": (30, 0, 42)}, {"Root": (0, 0.10, -0.55)}),
    ])
    rig.animation_data.action = bpy.data.actions["Idle"]


def build_assets(blend_path, fbx_path):
    blend_path = Path(blend_path).resolve()
    fbx_path = Path(fbx_path).resolve()
    blend_path.parent.mkdir(parents=True, exist_ok=True)
    fbx_path.parent.mkdir(parents=True, exist_ok=True)

    _clear_scene()
    rig = _build_armature()
    _build_meshes(rig)
    _build_actions(rig)
    bpy.context.scene.render.fps = 24
    bpy.context.scene.frame_start = 1
    bpy.context.scene.frame_end = 24

    bpy.ops.wm.save_as_mainfile(filepath=str(blend_path))
    bpy.ops.object.select_all(action="SELECT")
    bpy.context.view_layer.objects.active = rig
    bpy.ops.export_scene.fbx(
        filepath=str(fbx_path),
        use_selection=True,
        object_types={"ARMATURE", "MESH", "EMPTY"},
        apply_unit_scale=True,
        apply_scale_options="FBX_SCALE_UNITS",
        axis_forward="-Z",
        axis_up="Y",
        add_leaf_bones=False,
        use_armature_deform_only=True,
        bake_anim=True,
        bake_anim_use_all_bones=True,
        bake_anim_use_all_actions=True,
        bake_anim_force_startend_keying=True,
        bake_anim_simplify_factor=0.0,
    )
    print(f"SINGLE_GUN_FIGHTER_READY blend={blend_path} fbx={fbx_path}")


def main():
    args = sys.argv[sys.argv.index("--") + 1 :] if "--" in sys.argv else []
    blend_path = Path(args[0]) if len(args) > 0 else PROJECT_ROOT / "Blender/Characters/SingleGunFighter.blend"
    fbx_path = Path(args[1]) if len(args) > 1 else PROJECT_ROOT / "Unity/Assets/Art/Characters/SingleGunFighter.fbx"
    build_assets(blend_path, fbx_path)


if __name__ == "__main__":
    main()
