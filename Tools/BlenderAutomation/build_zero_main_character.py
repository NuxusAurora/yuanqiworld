"""Build the confirmed low-poly protagonist Zero and export it for Unity."""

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
        bpy.data.cameras,
        bpy.data.lights,
    ):
        for item in list(collection):
            collection.remove(item)


def _material(name, color, metallic=0.0, roughness=0.6):
    material = bpy.data.materials.new(name)
    material.diffuse_color = (*color, 1.0)
    material.use_nodes = True
    principled = material.node_tree.nodes.get("Principled BSDF")
    principled.inputs["Base Color"].default_value = (*color, 1.0)
    principled.inputs["Metallic"].default_value = metallic
    principled.inputs["Roughness"].default_value = roughness
    return material


def _emission_material(name, color, strength=5.0):
    material = bpy.data.materials.new(name)
    material.diffuse_color = (*color, 1.0)
    material.use_nodes = True
    nodes = material.node_tree.nodes
    links = material.node_tree.links
    nodes.clear()
    output = nodes.new("ShaderNodeOutputMaterial")
    emission = nodes.new("ShaderNodeEmission")
    emission.inputs["Color"].default_value = (*color, 1.0)
    emission.inputs["Strength"].default_value = strength
    links.new(emission.outputs["Emission"], output.inputs["Surface"])
    return material


def _apply_modifier(obj, modifier):
    bpy.context.view_layer.objects.active = obj
    obj.select_set(True)
    bpy.ops.object.modifier_apply(modifier=modifier.name)
    obj.select_set(False)


def _bevelled_cube(name, location, scale, material, bevel=0.035, rotation=(0.0, 0.0, 0.0)):
    bpy.ops.mesh.primitive_cube_add(location=location, rotation=rotation)
    obj = bpy.context.object
    obj.name = name
    obj.scale = scale
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    modifier = obj.modifiers.new("Low-poly bevel", "BEVEL")
    modifier.width = bevel
    modifier.segments = 2
    _apply_modifier(obj, modifier)
    obj.data.materials.append(material)
    return obj


def _ico(name, location, scale, material, subdivisions=2):
    bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=subdivisions, radius=1.0, location=location)
    obj = bpy.context.object
    obj.name = name
    obj.scale = scale
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    obj.data.materials.append(material)
    return obj


def _cylinder(name, location, radius, depth, material, vertices=10, rotation=(0.0, 0.0, 0.0), bevel=0.02):
    bpy.ops.mesh.primitive_cylinder_add(vertices=vertices, radius=radius, depth=depth, location=location, rotation=rotation)
    obj = bpy.context.object
    obj.name = name
    if bevel:
        modifier = obj.modifiers.new("Low-poly bevel", "BEVEL")
        modifier.width = bevel
        modifier.segments = 2
        _apply_modifier(obj, modifier)
    obj.data.materials.append(material)
    return obj


def _torus(name, location, major_radius, minor_radius, material, rotation=(0.0, 0.0, 0.0)):
    bpy.ops.mesh.primitive_torus_add(
        major_radius=major_radius,
        minor_radius=minor_radius,
        major_segments=12,
        minor_segments=6,
        location=location,
        rotation=rotation,
    )
    obj = bpy.context.object
    obj.name = name
    obj.data.materials.append(material)
    return obj


def _segment(name, start, end, width, depth, material, bevel=0.035):
    start = Vector(start)
    end = Vector(end)
    direction = end - start
    obj = _bevelled_cube(name, (start + end) * 0.5, (width, depth, direction.length * 0.5), material, bevel)
    obj.rotation_mode = "QUATERNION"
    obj.rotation_quaternion = Vector((0.0, 0.0, 1.0)).rotation_difference(direction.normalized())
    bpy.context.view_layer.objects.active = obj
    obj.select_set(True)
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=False)
    obj.select_set(False)
    return obj


def _mesh(name, vertices, faces, material, bevel=0.0, solidify=0.0):
    mesh = bpy.data.meshes.new(f"{name}Mesh")
    mesh.from_pydata(vertices, [], faces)
    mesh.update()
    obj = bpy.data.objects.new(name, mesh)
    bpy.context.collection.objects.link(obj)
    obj.data.materials.append(material)
    if solidify:
        modifier = obj.modifiers.new("Garment thickness", "SOLIDIFY")
        modifier.thickness = solidify
        _apply_modifier(obj, modifier)
    if bevel:
        modifier = obj.modifiers.new("Garment edge bevel", "BEVEL")
        modifier.width = bevel
        modifier.segments = 2
        _apply_modifier(obj, modifier)
    return obj


def _join(objects, name):
    bpy.ops.object.select_all(action="DESELECT")
    for obj in objects:
        obj.select_set(True)
    bpy.context.view_layer.objects.active = objects[0]
    bpy.ops.object.join()
    objects[0].name = name
    return objects[0]


def _build_armature():
    data = bpy.data.armatures.new("ZeroRig")
    rig = bpy.data.objects.new("ZeroRig", data)
    bpy.context.collection.objects.link(rig)
    bpy.context.view_layer.objects.active = rig
    rig.select_set(True)
    bpy.ops.object.mode_set(mode="EDIT")

    def bone(name, head, tail, parent=None, connected=False):
        edit_bone = data.edit_bones.new(name)
        edit_bone.head = head
        edit_bone.tail = tail
        edit_bone.parent = parent
        edit_bone.use_connect = connected
        return edit_bone

    root = bone("Root", (0.0, 0.0, 0.0), (0.0, 0.0, 0.18))
    hips = bone("Hips", (0.0, 0.0, 0.92), (0.0, 0.0, 1.18), root)
    spine = bone("Spine", (0.0, 0.0, 1.18), (0.0, 0.0, 1.48), hips, True)
    chest = bone("Chest", (0.0, 0.0, 1.48), (0.0, 0.0, 1.72), spine, True)
    neck = bone("Neck", (0.0, 0.0, 1.72), (0.0, 0.0, 1.88), chest, True)
    bone("Head", (0.0, 0.0, 1.88), (0.0, 0.0, 2.18), neck, True)

    for side, sign in (("L", -1.0), ("R", 1.0)):
        upper = bone(f"UpperArm.{side}", (0.16 * sign, 0.0, 1.68), (0.65 * sign, 0.0, 1.48), chest)
        forearm = bone(f"Forearm.{side}", (0.65 * sign, 0.0, 1.48), (0.94 * sign, -0.01, 1.27), upper, True)
        bone(f"Hand.{side}", (0.94 * sign, -0.01, 1.27), (1.12 * sign, -0.02, 1.18), forearm, True)
        thigh = bone(f"Thigh.{side}", (0.17 * sign, 0.0, 1.02), (0.20 * sign, 0.0, 0.62), hips)
        shin = bone(f"Shin.{side}", (0.20 * sign, 0.0, 0.62), (0.20 * sign, 0.0, 0.18), thigh, True)
        bone(f"Foot.{side}", (0.20 * sign, 0.0, 0.18), (0.20 * sign, -0.26, 0.08), shin)

    bpy.ops.object.mode_set(mode="POSE")
    for pose_bone in rig.pose.bones:
        pose_bone.rotation_mode = "XYZ"
    bpy.ops.object.mode_set(mode="OBJECT")
    rig.select_set(False)
    return rig


def _skin_to_bone(obj, rig, bone_name):
    world_matrix = obj.matrix_world.copy()
    obj.parent = rig
    obj.matrix_world = world_matrix
    group = obj.vertex_groups.new(name=bone_name)
    group.add(range(len(obj.data.vertices)), 1.0, "REPLACE")
    modifier = obj.modifiers.new("ZeroRig", "ARMATURE")
    modifier.object = rig


def _parent_to_bone(obj, rig, bone_name):
    world_matrix = obj.matrix_world.copy()
    obj.parent = rig
    obj.parent_type = "BONE"
    obj.parent_bone = bone_name
    obj.matrix_world = world_matrix


def _build_hair(rig, hair_material):
    pieces = [_ico("Hair cap", (0.0, 0.030, 2.070), (0.245, 0.220, 0.205), hair_material, 2)]
    spikes = [
        (-0.22, -0.12, 2.19, -0.40, -0.20, 0.10),
        (-0.12, -0.19, 2.22, -0.18, -0.38, 0.12),
        (0.00, -0.21, 2.23, 0.02, -0.42, 0.10),
        (0.13, -0.18, 2.22, 0.22, -0.34, 0.10),
        (0.23, -0.10, 2.18, 0.40, -0.16, 0.08),
        (-0.24, 0.00, 2.23, -0.43, 0.02, 0.18),
        (-0.12, 0.04, 2.27, -0.22, 0.10, 0.26),
        (0.02, 0.05, 2.29, 0.06, 0.10, 0.30),
        (0.15, 0.03, 2.27, 0.28, 0.06, 0.25),
        (0.25, 0.00, 2.22, 0.44, 0.01, 0.17),
        (-0.23, 0.11, 2.18, -0.40, 0.20, 0.10),
        (-0.10, 0.17, 2.20, -0.16, 0.36, 0.12),
        (0.04, 0.18, 2.20, 0.08, 0.38, 0.12),
        (0.18, 0.14, 2.18, 0.31, 0.28, 0.09),
    ]
    for index, (x, y, z, dx, dy, dz) in enumerate(spikes):
        direction = Vector((dx, dy, dz))
        length = 0.205 if index < 10 else 0.175
        bpy.ops.mesh.primitive_cone_add(vertices=5, radius1=0.066, radius2=0.012, depth=length, location=(x * 0.88, y * 0.88, z - 0.018))
        spike = bpy.context.object
        spike.name = f"Hair spike {index:02d}"
        spike.rotation_mode = "QUATERNION"
        spike.rotation_quaternion = Vector((0.0, 0.0, 1.0)).rotation_difference(direction.normalized())
        spike.data.materials.append(hair_material)
        pieces.append(spike)
    hair = _join(pieces, "Hair")
    _skin_to_bone(hair, rig, "Head")
    return hair


def _build_cape(rig, cape_material, leather_material, weather_material):
    back_vertices = [
        (-0.43, 0.13, 1.76), (0.43, 0.13, 1.76),
        (-0.55, 0.19, 1.53), (0.55, 0.19, 1.53),
        (-0.43, 0.23, 0.88), (-0.16, 0.27, 0.70),
        (0.10, 0.25, 0.79), (0.30, 0.27, 0.64), (0.46, 0.22, 0.91),
    ]
    back_faces = [(0, 1, 3, 2), (2, 3, 8, 4), (4, 8, 7, 6, 5)]
    back = _mesh("Cape back", back_vertices, back_faces, cape_material, bevel=0.018, solidify=0.028)

    left = _mesh(
        "Cape shoulder L",
        [(-0.43, -0.03, 1.75), (-0.08, -0.18, 1.70), (-0.18, -0.23, 1.43), (-0.61, -0.05, 1.47)],
        [(0, 1, 2, 3)], cape_material, bevel=0.018, solidify=0.025,
    )
    right = _mesh(
        "Cape shoulder R",
        [(0.08, -0.18, 1.70), (0.43, -0.03, 1.75), (0.61, -0.05, 1.47), (0.18, -0.23, 1.43)],
        [(0, 1, 2, 3)], cape_material, bevel=0.018, solidify=0.025,
    )
    collar = _torus("Cape collar", (0.0, 0.015, 1.79), 0.275, 0.065, cape_material)
    collar.scale = (1.0, 0.82, 1.0)
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    hood = _ico("Folded hood", (0.0, 0.155, 1.84), (0.31, 0.145, 0.17), cape_material, 2)

    strap_front = _bevelled_cube(
        "Cape strap front", (0.10, -0.245, 1.53), (0.034, 0.014, 0.30), leather_material, 0.014,
        rotation=(0.0, math.radians(22.0), 0.0),
    )
    strap_back = _bevelled_cube(
        "Cape strap back", (-0.08, 0.278, 1.52), (0.034, 0.014, 0.30), leather_material, 0.014,
        rotation=(0.0, math.radians(-26.0), 0.0),
    )
    weather = _mesh(
        "Cape weathering",
        [(-0.38, 0.263, 0.91), (-0.20, 0.274, 0.80), (-0.08, 0.269, 0.94), (-0.29, 0.260, 1.01)],
        [(0, 1, 2, 3)], weather_material, solidify=0.006,
    )
    cape = _join([back, left, right, collar, hood, strap_front, strap_back, weather], "Cape")
    _skin_to_bone(cape, rig, "Chest")
    return cape


def _build_face(rig, materials):
    skin, hair, eye_white, eye_dark = materials
    head = _ico("Head", (0.0, -0.020, 2.015), (0.190, 0.175, 0.235), skin, 3)
    _skin_to_bone(head, rig, "Head")
    neck = _cylinder("Neck mesh", (0.0, 0.0, 1.82), 0.105, 0.22, skin, vertices=10, bevel=0.015)
    _skin_to_bone(neck, rig, "Neck")
    for side, sign in (("L", -1.0), ("R", 1.0)):
        ear = _ico(f"Ear.{side}", (0.187 * sign, -0.01, 2.02), (0.030, 0.020, 0.052), skin, 2)
        _skin_to_bone(ear, rig, "Head")
        eye = _ico(f"Eye.{side}", (0.065 * sign, -0.177, 2.050), (0.035, 0.012, 0.020), eye_white, 2)
        _skin_to_bone(eye, rig, "Head")
        iris = _ico(f"Iris.{side}", (0.065 * sign, -0.188, 2.049), (0.010, 0.006, 0.011), eye_dark, 2)
        _skin_to_bone(iris, rig, "Head")
        brow = _bevelled_cube(
            f"Brow.{side}", (0.065 * sign, -0.191, 2.095), (0.043, 0.007, 0.009), hair, 0.006,
            rotation=(0.0, math.radians(12.0 * sign), math.radians(-4.0 * sign)),
        )
        _skin_to_bone(brow, rig, "Head")
    nose = _mesh(
        "Nose",
        [(-0.020, -0.176, 2.050), (0.020, -0.176, 2.050), (0.0, -0.218, 2.010), (0.0, -0.178, 1.995)],
        [(0, 1, 2), (0, 2, 3), (1, 3, 2), (0, 3, 1)], skin,
    )
    _skin_to_bone(nose, rig, "Head")
    mouth = _bevelled_cube("Mouth", (0.0, -0.187, 1.958), (0.034, 0.005, 0.004), eye_dark, 0.004)
    _skin_to_bone(mouth, rig, "Head")
    _build_hair(rig, hair)


def _build_body(rig, materials):
    cloth, cape, leather, metal, red, cyan, skin, weather = materials
    body = _bevelled_cube("Body", (0.0, 0.0, 1.43), (0.31, 0.20, 0.34), cloth, 0.105)
    _skin_to_bone(body, rig, "Spine")
    tunic = _mesh(
        "Tunic",
        [
            (-0.32, -0.22, 1.60), (0.32, -0.22, 1.60), (0.35, 0.18, 1.60), (-0.35, 0.18, 1.60),
            (-0.28, -0.20, 1.05), (0.28, -0.20, 1.05), (0.30, 0.17, 1.05), (-0.30, 0.17, 1.05),
        ],
        [(0, 1, 2, 3), (4, 7, 6, 5), (0, 4, 5, 1), (1, 5, 6, 2), (2, 6, 7, 3), (3, 7, 4, 0)],
        cloth, bevel=0.035,
    )
    _skin_to_bone(tunic, rig, "Spine")
    _build_cape(rig, cape, leather, weather)

    belt = _bevelled_cube("Belt", (0.0, -0.005, 1.08), (0.36, 0.235, 0.065), leather, 0.022)
    _skin_to_bone(belt, rig, "Hips")
    buckle = _bevelled_cube("Belt buckle", (0.0, -0.25, 1.08), (0.09, 0.025, 0.065), metal, 0.014)
    _skin_to_bone(buckle, rig, "Hips")
    red_panel = _mesh(
        "Red chest accent",
        [(-0.16, -0.245, 1.58), (-0.04, -0.245, 1.57), (-0.10, -0.245, 1.12), (-0.22, -0.245, 1.18)],
        [(0, 1, 2, 3)], red, bevel=0.008, solidify=0.012,
    )
    _skin_to_bone(red_panel, rig, "Spine")

    for side, sign in (("L", -1.0), ("R", 1.0)):
        upper_start = (0.29 * sign, 0.0, 1.65)
        upper_end = (0.65 * sign, 0.0, 1.48)
        forearm_end = (0.94 * sign, -0.01, 1.27)
        hand_end = (1.10 * sign, -0.02, 1.18)
        upper = _segment(f"UpperArm.{side}.Mesh", upper_start, upper_end, 0.105, 0.118, cloth, 0.045)
        _skin_to_bone(upper, rig, f"UpperArm.{side}")
        sleeve_cuff = _segment(f"SleeveCuff.{side}", (0.57 * sign, 0.0, 1.52), (0.69 * sign, 0.0, 1.44), 0.118, 0.132, cloth, 0.038)
        _skin_to_bone(sleeve_cuff, rig, f"UpperArm.{side}")
        forearm = _segment(f"Forearm.{side}.Mesh", upper_end, forearm_end, 0.085, 0.092, skin, 0.035)
        _skin_to_bone(forearm, rig, f"Forearm.{side}")
        bracer = _segment(f"Bracer.{side}", (0.69 * sign, 0.0, 1.45), (0.91 * sign, -0.01, 1.29), 0.112, 0.112, metal, 0.032)
        _skin_to_bone(bracer, rig, f"Forearm.{side}")
        energy = _segment(f"BracerEnergy.{side}", (0.73 * sign, -0.145, 1.42), (0.88 * sign, -0.15, 1.31), 0.024, 0.012, cyan, 0.010)
        _skin_to_bone(energy, rig, f"Forearm.{side}")
        glove = _segment(f"Glove.{side}", forearm_end, hand_end, 0.080, 0.085, cloth, 0.030)
        _skin_to_bone(glove, rig, f"Hand.{side}")
        for finger_index in range(4):
            finger_x = (1.085 + finger_index * 0.015) * sign
            finger = _cylinder(
                f"Finger.{side}.{finger_index}",
                (finger_x, -0.035 + finger_index * 0.012, 1.135),
                0.018, 0.105, skin, vertices=8,
                rotation=(0.0, math.radians(64.0 * sign), 0.0), bevel=0.008,
            )
            _skin_to_bone(finger, rig, f"Hand.{side}")

        thigh = _segment(f"Thigh.{side}.Mesh", (0.17 * sign, 0.0, 1.02), (0.20 * sign, 0.0, 0.63), 0.155, 0.155, cloth, 0.055)
        _skin_to_bone(thigh, rig, f"Thigh.{side}")
        knee = _bevelled_cube(f"KneePad.{side}", (0.20 * sign, -0.160, 0.62), (0.135, 0.060, 0.115), metal, 0.035)
        _skin_to_bone(knee, rig, f"Shin.{side}")
        shin = _segment(f"Shin.{side}.Mesh", (0.20 * sign, 0.0, 0.57), (0.20 * sign, 0.0, 0.22), 0.140, 0.145, cloth, 0.052)
        _skin_to_bone(shin, rig, f"Shin.{side}")
        boot_shaft = _bevelled_cube(f"BootShaft.{side}", (0.20 * sign, 0.0, 0.26), (0.155, 0.155, 0.18), leather, 0.045)
        _skin_to_bone(boot_shaft, rig, f"Foot.{side}")
        boot = _bevelled_cube(f"Boot.{side}", (0.20 * sign, -0.095, 0.090), (0.165, 0.255, 0.090), leather, 0.040)
        _skin_to_bone(boot, rig, f"Foot.{side}")
        sole = _bevelled_cube(f"BootSole.{side}", (0.20 * sign, -0.105, 0.030), (0.178, 0.270, 0.032), metal, 0.014)
        _skin_to_bone(sole, rig, f"Foot.{side}")
        ankle_strap = _bevelled_cube(f"AnkleStrap.{side}", (0.20 * sign, 0.0, 0.26), (0.168, 0.168, 0.028), red, 0.010)
        _skin_to_bone(ankle_strap, rig, f"Foot.{side}")

    pouch_left = _bevelled_cube("HipPouch.L", (-0.33, 0.0, 0.99), (0.075, 0.145, 0.135), leather, 0.030)
    _skin_to_bone(pouch_left, rig, "Hips")
    holster = _bevelled_cube("Holster", (-0.30, -0.16, 0.90), (0.085, 0.060, 0.21), leather, 0.030, rotation=(0.0, math.radians(-8.0), 0.0))
    _skin_to_bone(holster, rig, "Hips")
    thigh_pouch = _bevelled_cube("ThighPouch.R", (0.31, -0.06, 0.82), (0.080, 0.130, 0.14), leather, 0.030)
    _skin_to_bone(thigh_pouch, rig, "Thigh.R")
    thigh_strap = _bevelled_cube("ThighStrap.R", (0.22, 0.0, 0.82), (0.205, 0.165, 0.028), leather, 0.012)
    _skin_to_bone(thigh_strap, rig, "Thigh.R")

    dagger = _bevelled_cube("Dagger", (0.34, -0.24, 1.00), (0.035, 0.035, 0.27), metal, 0.014, rotation=(0.0, math.radians(-10.0), 0.0))
    _skin_to_bone(dagger, rig, "Hips")
    dagger_grip = _cylinder("Dagger grip", (0.39, -0.24, 1.22), 0.045, 0.20, red, vertices=8, rotation=(0.0, math.radians(-10.0), 0.0), bevel=0.012)
    _skin_to_bone(dagger_grip, rig, "Hips")

    weapon_parts = [
        _bevelled_cube("Rifle body", (1.07, -0.08, 1.12), (0.060, 0.145, 0.060), metal, 0.024, rotation=(0.0, 0.0, math.radians(-18.0))),
        _bevelled_cube("Rifle grip", (1.06, 0.03, 1.04), (0.055, 0.09, 0.055), leather, 0.022, rotation=(math.radians(-24.0), 0.0, math.radians(-18.0))),
        _cylinder("Rifle barrel", (1.09, -0.25, 1.17), 0.028, 0.20, metal, vertices=10, rotation=(math.radians(90.0), 0.0, 0.0), bevel=0.010),
        _cylinder("Rifle chamber", (1.09, -0.11, 1.16), 0.055, 0.10, cyan, vertices=10, rotation=(math.radians(90.0), 0.0, 0.0), bevel=0.014),
    ]
    rifle = _join(weapon_parts, "Rifle")
    _parent_to_bone(rifle, rig, "Hand.R")

    muzzle = bpy.data.objects.new("MuzzleAnchor", None)
    bpy.context.collection.objects.link(muzzle)
    muzzle.empty_display_type = "SPHERE"
    muzzle.empty_display_size = 0.05
    muzzle.location = (1.09, -0.36, 1.17)
    _parent_to_bone(muzzle, rig, "Hand.R")


def _reset_pose(rig):
    for pose_bone in rig.pose.bones:
        pose_bone.location = Vector((0.0, 0.0, 0.0))
        pose_bone.rotation_euler = Vector((0.0, 0.0, 0.0))
        pose_bone.scale = Vector((1.0, 1.0, 1.0))


def _key_pose(rig, frame, rotations=None, locations=None):
    for bone_name, rotation in (rotations or {}).items():
        bone = rig.pose.bones[bone_name]
        bone.rotation_euler = tuple(math.radians(value) for value in rotation)
        bone.keyframe_insert(data_path="rotation_euler", frame=frame, group=bone_name)
    for bone_name, location in (locations or {}).items():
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
        (1, {"Chest": (0, 0, -1), "UpperArm.L": (-2, 0, -2), "UpperArm.R": (-3, 0, 2)}, {}),
        (12, {"Chest": (1.5, 0, 1), "Head": (-1, 0, 0)}, {"Root": (0, 0, 0.012)}),
        (24, {"Chest": (0, 0, -1), "UpperArm.L": (-2, 0, -2), "UpperArm.R": (-3, 0, 2)}, {"Root": (0, 0, 0)}),
    ])
    _action(rig, "Charge", [
        (1, {}, {}),
        (12, {"Chest": (-7, 0, 0), "UpperArm.L": (-18, -5, -20), "Forearm.L": (-18, 0, 0), "UpperArm.R": (-25, 8, 15)}, {"Root": (0, 0.02, -0.025)}),
        (24, {}, {}),
    ])
    _action(rig, "Fire", [
        (1, {"UpperArm.R": (-16, 10, 12), "Forearm.R": (-22, 0, 0), "UpperArm.L": (-12, -8, -14)}, {}),
        (7, {"Chest": (-8, 0, 0), "UpperArm.R": (-36, 14, 18), "Forearm.R": (-34, 0, 0), "UpperArm.L": (-28, -10, -20)}, {"Root": (0, 0.06, 0)}),
        (14, {"Chest": (3, 0, 0), "UpperArm.R": (-20, 10, 12), "Forearm.R": (-24, 0, 0)}, {"Root": (0, -0.02, 0)}),
        (24, {"UpperArm.R": (-16, 10, 12), "Forearm.R": (-22, 0, 0), "UpperArm.L": (-12, -8, -14)}, {}),
    ])
    _action(rig, "Hit", [
        (1, {}, {}),
        (8, {"Chest": (10, 0, 14), "Head": (-10, 0, -8), "UpperArm.L": (10, 0, -18), "UpperArm.R": (8, 0, 20)}, {"Root": (0, 0.08, -0.04)}),
        (24, {}, {}),
    ])
    _action(rig, "Defeat", [
        (1, {}, {}),
        (12, {"Root": (0, 36, 0), "Chest": (10, 0, 15), "UpperArm.L": (20, 0, -24), "UpperArm.R": (20, 0, 28)}, {"Root": (0, 0.04, -0.17)}),
        (24, {"Root": (0, 78, 0), "Chest": (18, 0, 22), "UpperArm.L": (32, 0, -34), "UpperArm.R": (30, 0, 40)}, {"Root": (0, 0.09, -0.52)}),
    ])
    rig.animation_data.action = bpy.data.actions["Idle"]


def _look_at(obj, target):
    direction = Vector(target) - obj.location
    obj.rotation_euler = direction.to_track_quat("-Z", "Y").to_euler()


def _render_previews(preview_directory, export_objects):
    preview_directory.mkdir(parents=True, exist_ok=True)
    scene = bpy.context.scene
    scene.render.engine = "BLENDER_EEVEE"
    scene.render.resolution_x = 640
    scene.render.resolution_y = 768
    scene.render.resolution_percentage = 100
    scene.render.image_settings.file_format = "PNG"
    scene.render.film_transparent = False
    scene.world.color = (0.16, 0.17, 0.19)

    camera_data = bpy.data.cameras.new("PreviewCamera")
    camera = bpy.data.objects.new("PreviewCamera", camera_data)
    bpy.context.collection.objects.link(camera)
    camera.data.type = "ORTHO"
    camera.data.ortho_scale = 2.62
    scene.camera = camera

    for index, (location, energy, size) in enumerate((
        ((-3.5, -4.5, 5.0), 950.0, 4.0),
        ((4.0, -2.0, 3.0), 700.0, 3.0),
        ((0.0, 4.0, 4.5), 850.0, 3.5),
    )):
        light_data = bpy.data.lights.new(f"PreviewLight{index}", "AREA")
        light_data.energy = energy
        light_data.shape = "DISK"
        light_data.size = size
        light = bpy.data.objects.new(f"PreviewLight{index}", light_data)
        bpy.context.collection.objects.link(light)
        light.location = location
        _look_at(light, (0.0, 0.0, 1.15))

    views = {
        "front": (6.0, 0.0, 1.16),
        "left": (0.0, -6.0, 1.16),
        "back": (-6.0, 0.0, 1.16),
        "right": (0.0, 6.0, 1.16),
    }
    for name, location in views.items():
        camera.location = location
        _look_at(camera, (0.0, 0.0, 1.16))
        scene.render.filepath = str(preview_directory / f"zero-{name}.png")
        bpy.ops.render.render(write_still=True)

    for obj in export_objects:
        obj.select_set(True)


def _triangle_count():
    return sum(
        max(0, len(polygon.vertices) - 2)
        for obj in bpy.data.objects if obj.type == "MESH"
        for polygon in obj.data.polygons
    )


def build_assets(blend_path, fbx_path, preview_directory=None):
    blend_path = Path(blend_path).resolve()
    fbx_path = Path(fbx_path).resolve()
    preview_directory = Path(preview_directory).resolve() if preview_directory else None
    blend_path.parent.mkdir(parents=True, exist_ok=True)
    fbx_path.parent.mkdir(parents=True, exist_ok=True)

    _clear_scene()
    skin = _material("Zero Skin", (0.72, 0.47, 0.36), roughness=0.68)
    hair = _material("Zero Hair", (0.018, 0.022, 0.030), roughness=0.52)
    cloth = _material("Zero Cloth", (0.035, 0.042, 0.052), roughness=0.82)
    cape = _material("Zero Cape", (0.055, 0.058, 0.066), roughness=0.86)
    leather = _material("Zero Leather", (0.075, 0.064, 0.057), roughness=0.70)
    metal = _material("Zero Metal", (0.095, 0.105, 0.115), metallic=0.72, roughness=0.34)
    red = _material("Zero Red Accent", (0.30, 0.075, 0.052), roughness=0.66)
    cyan = _emission_material("YuanQi Cyan", (0.02, 0.72, 0.95), 6.0)
    eye_white = _material("Zero Eye White", (0.86, 0.80, 0.73), roughness=0.42)
    eye_dark = _material("Zero Eye Dark", (0.025, 0.018, 0.016), roughness=0.38)
    weather = _material("Zero Weathering", (0.23, 0.20, 0.17), roughness=0.95)

    rig = _build_armature()
    _build_body(rig, (cloth, cape, leather, metal, red, cyan, skin, weather))
    _build_face(rig, (skin, hair, eye_white, eye_dark))
    _build_actions(rig)

    scene = bpy.context.scene
    scene.render.fps = 24
    scene.frame_start = 1
    scene.frame_end = 24
    scene.unit_settings.system = "METRIC"
    scene.unit_settings.scale_length = 1.0

    export_objects = [obj for obj in scene.objects if obj.type in {"MESH", "ARMATURE", "EMPTY"}]
    if preview_directory:
        _render_previews(preview_directory, export_objects)

    bpy.ops.wm.save_as_mainfile(filepath=str(blend_path))
    bpy.ops.object.select_all(action="DESELECT")
    for obj in export_objects:
        obj.select_set(True)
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
    print(
        f"ZERO_MAIN_CHARACTER_READY triangles={_triangle_count()} "
        f"blend={blend_path} fbx={fbx_path} previews={preview_directory}"
    )


def main():
    args = sys.argv[sys.argv.index("--") + 1 :] if "--" in sys.argv else []
    blend_path = Path(args[0]) if len(args) > 0 else PROJECT_ROOT / "Blender/Characters/ZeroMainCharacter.blend"
    fbx_path = Path(args[1]) if len(args) > 1 else PROJECT_ROOT / "Unity/Assets/Art/Characters/ZeroMainCharacter.fbx"
    preview_directory = Path(args[2]) if len(args) > 2 else PROJECT_ROOT / "Generated/Acceptance/ZeroMainCharacter"
    build_assets(blend_path, fbx_path, preview_directory)


if __name__ == "__main__":
    main()
