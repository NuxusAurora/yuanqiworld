"""Bake Quaternius Standard motions onto Zero's existing Generic game rig.

The two rigs have different rest poses and face opposite Blender Y directions.
Locomotion uses calibrated rest poses so the complete source gait survives.
Weapon-specific idle and battle clips keep their existing fitted reference.
"""

import math
from pathlib import Path

import bpy
from mathutils import Matrix


SOURCE_FPS = 30.0
MIRROR_Y = Matrix(((1, 0, 0), (0, -1, 0), (0, 0, 1)))
SOURCE_FILE = Path(__file__).resolve().parents[2] / "Blender/ThirdParty/Quaternius/UAL1_Standard.fbx"

MOTIONS = {
    "Idle": "Idle_Loop",
    "Walk": "Walk_Loop",
    "Run": "Sprint_Loop",
    "JumpStart": "Jump_Start",
    "JumpLoop": "Jump_Loop",
    "JumpLand": "Jump_Land",
    "ArmedIdle": "Pistol_Idle_Loop",
    "ArmedWalk": "Walk_Loop",
    "ArmedRun": "Sprint_Loop",
    "Fire": "Pistol_Shoot",
    "Hit": "Hit_Chest",
    "Defeat": "Death01",
}
ARMED_LOCOMOTION = {"ArmedWalk", "ArmedRun"}
SOURCE_LOCOMOTION = {"Walk", "Run", "ArmedWalk", "ArmedRun"}
SOURCE_BODY_MOTIONS = SOURCE_LOCOMOTION | {"JumpStart", "JumpLoop", "JumpLand"}
GRIP_MOTIONS = {"ArmedIdle", "ArmedWalk", "ArmedRun", "Fire"}


def bone_map():
    names = {
        "Pelvis": "pelvis", "Spine": "spine_01", "Chest": "spine_03",
        "Neck": "neck_01", "Head": "Head",
    }
    for side in ("L", "R"):
        suffix = side.lower()
        for ours, theirs in (
            ("Clavicle", "clavicle"), ("Arm", "upperarm"),
            ("Forearm", "lowerarm"), ("Hand", "hand"),
            ("Leg", "thigh"), ("Shin", "calf"),
            ("Foot", "foot"), ("Toe", "ball"),
        ):
            names[f"{ours}.{side}"] = f"{theirs}_{suffix}"
        for ours, theirs in (
            ("Index", "index"), ("Middle", "middle"),
            ("Ring", "ring"), ("Little", "pinky"), ("Thumb", "thumb"),
        ):
            for joint in range(1, 4):
                names[f"{ours}.{joint:02}.{side}"] = f"{theirs}_{joint:02}_{suffix}"
    return names


def _evaluate(rig, action, frame):
    rig.animation_data.action = action
    whole = math.floor(frame)
    bpy.context.scene.frame_set(whole, subframe=frame - whole)
    bpy.context.view_layer.update()
    return {
        bone.name: (rig.matrix_world @ bone.matrix).copy()
        for bone in rig.pose.bones
    }


def _source_action(actions, suffix):
    found = [action for action in actions if action.name.endswith("|" + suffix)]
    if len(found) != 1:
        raise ValueError(f"Expected one Quaternius {suffix} action; got {[a.name for a in found]}")
    return found[0]


def _upper_body(name):
    return name.startswith(("Clavicle.", "Arm.", "Forearm.", "Hand.",
                            "Index.", "Middle.", "Ring.", "Little.", "Thumb."))


def bake(target, source_path=SOURCE_FILE):
    """Replace matching Zero clips; leave custom Charge and GunDraw intact."""
    source_path = Path(source_path)
    if not source_path.is_file():
        raise FileNotFoundError(f"Quaternius Standard FBX is missing: {source_path}")
    mapping = bone_map()
    missing = set(mapping) - set(target.pose.bones.keys())
    if missing:
        raise ValueError(f"Target is missing bones: {sorted(missing)}")
    idle = bpy.data.actions.get("Idle")
    if idle is None:
        raise ValueError("Target Idle action must exist before retargeting")
    target_idle = _evaluate(target, idle, 1.0)
    target_basis = {
        bone.name: (bone.location.copy(), bone.rotation_euler.copy())
        for bone in target.pose.bones
    }
    armed_idle = bpy.data.actions.get("ArmedIdle")
    if armed_idle is None:
        raise ValueError("Target ArmedIdle action must exist before retargeting")
    _evaluate(target, armed_idle, 1.0)
    grip_local = {
        bone.name: bone.rotation_euler.copy()
        for bone in target.pose.bones
        if bone.name.startswith(("Index.", "Middle.", "Ring.", "Little.", "Thumb."))
    }
    existing_actions = set(bpy.data.actions)
    existing_objects = set(bpy.data.objects)
    target_fps = bpy.context.scene.render.fps
    bpy.ops.object.select_all(action="DESELECT")
    bpy.ops.import_scene.fbx(filepath=str(source_path), use_anim=True)
    # FBX import may reset the active scene rate. Preserve the requested
    # project rate and sample source keys at matching real times.
    bpy.context.scene.render.fps = target_fps
    source_objects = [obj for obj in bpy.data.objects if obj not in existing_objects]
    source_rigs = [obj for obj in source_objects if obj.type == "ARMATURE"]
    if len(source_rigs) != 1:
        raise ValueError(f"Expected one Quaternius rig; got {[obj.name for obj in source_rigs]}")
    source = source_rigs[0]
    imported_actions = set(bpy.data.actions) - existing_actions
    missing = set(mapping.values()) - set(source.pose.bones.keys())
    if missing:
        raise ValueError(f"Quaternius is missing bones: {sorted(missing)}")
    source_idle_action = _source_action(imported_actions, "Idle_Loop")
    source_idle = _evaluate(source, source_idle_action, 1.0)
    source_rest = {bone.name: source.matrix_world @ bone.matrix_local for bone in source.data.bones}
    target_rest = {bone.name: target.matrix_world @ bone.matrix_local for bone in target.data.bones}
    # Calibrate the target A-pose to the source T-pose before transferring
    # rotations. Subtracting an animated idle introduces asymmetric offsets.
    for target_name, source_name in mapping.items():
        target_bone = target.data.bones[target_name]
        source_bone = source.data.bones[source_name]
        target_direction = target.matrix_world.to_3x3() @ (target_bone.tail_local - target_bone.head_local)
        source_direction = MIRROR_Y @ source.matrix_world.to_3x3() @ (source_bone.tail_local - source_bone.head_local)
        alignment = target_direction.rotation_difference(source_direction)
        if target_name.startswith("Hand."):
            # Bone direction leaves wrist roll undetermined. Match the thumb
            # edge as well so source palm orientation survives A/T calibration.
            side = target_name[-1]
            target_edge = target.matrix_world.to_3x3() @ (target.data.bones['Index.01.'+side].head_local - target.data.bones['Little.01.'+side].head_local)
            source_edge = MIRROR_Y @ source.matrix_world.to_3x3() @ (source.data.bones['index_01_'+side.lower()].head_local - source.data.bones['pinky_01_'+side.lower()].head_local)
            def frame(direction, edge):
                y = direction.normalized()
                x = (edge - y * edge.dot(y)).normalized()
                return Matrix((x, y, x.cross(y))).transposed()
            alignment = (frame(source_direction, source_edge) @ frame(target_direction, target_edge).transposed()).to_quaternion()
        target_rest[target_name] = (alignment @ target_rest[target_name].to_quaternion()).to_matrix().to_4x4()
    source_pelvis_height = source_idle["Head"].translation.z
    target_pelvis_height = target_idle["Head"].translation.z
    height_scale = target_pelvis_height / source_pelvis_height
    target.animation_data.action = None
    baked = {}
    for name, suffix in MOTIONS.items():
        source_action = _source_action(imported_actions, suffix)
        source_reference = source_rest if name in SOURCE_BODY_MOTIONS else source_idle
        target_reference = target_rest if name in SOURCE_BODY_MOTIONS else target_idle
        original = bpy.data.actions.get(name)
        native_action = original if name == "ArmedIdle" else None
        if native_action is not None:
            native_action.name = "__ZeroNative_" + name
        elif original is not None:
            bpy.data.actions.remove(original, do_unlink=True)
        action = bpy.data.actions.new(name)
        action.use_fake_user = True
        target.animation_data.action = action
        source_start, source_end = source_action.frame_range
        frame_count = round((source_end - source_start) * target_fps / SOURCE_FPS) + 1
        previous_euler = {}
        for frame in range(1, frame_count + 1):
            source_frame = min(source_end, source_start + (frame - 1) * SOURCE_FPS / target_fps)
            source_pose = _evaluate(source, source_action, source_frame)
            pistol_pose = None
            if name in ARMED_LOCOMOTION:
                pistol_action = _source_action(imported_actions, "Pistol_Idle_Loop")
                pistol_start, pistol_end = pistol_action.frame_range
                pistol_frame = pistol_start + (frame - 1) / (frame_count - 1) * (pistol_end - pistol_start)
                pistol_pose = _evaluate(source, pistol_action, pistol_frame)
            native_pose = None
            if native_action is not None:
                native_start, native_end = native_action.frame_range
                native_frame = native_start + (frame - 1) * (native_end - native_start) / (frame_count - 1)
                native_pose = _evaluate(target, native_action, native_frame)
                target.animation_data.action = action
            desired_rotation = {"Root": target_idle["Root"].to_quaternion()}
            for bone in target.data.bones:
                target_name = bone.name
                if target_name == "Root":
                    continue
                source_name = mapping[target_name]
                current = (pistol_pose if pistol_pose is not None and _upper_body(target_name)
                           else source_pose)[source_name]
                source_delta = current.to_quaternion() @ source_reference[source_name].to_quaternion().inverted()
                reflected = (MIRROR_Y @ source_delta.to_matrix() @ MIRROR_Y).to_quaternion()
                desired = (native_pose[target_name].to_quaternion()
                           if native_pose is not None and _upper_body(target_name)
                           else reflected @ target_reference[target_name].to_quaternion())
                parent = bone.parent
                rest = bone.matrix_local.to_quaternion()
                if parent is None:
                    base = rest
                else:
                    base = desired_rotation[parent.name] @ parent.matrix_local.to_quaternion().inverted() @ rest
                if name in GRIP_MOTIONS and target_name in grip_local:
                    # Keep Zero's fitted closed fingers on the existing gun
                    # socket while the pistol stance comes from Quaternius.
                    desired = base @ grip_local[target_name].to_quaternion()
                local = base.inverted() @ desired
                pose_bone = target.pose.bones[target_name]
                pose_bone.rotation_mode = "XYZ"
                pose_bone.rotation_euler = local.to_euler("XYZ", previous_euler.get(target_name))
                previous_euler[target_name] = pose_bone.rotation_euler.copy()
                desired_rotation[target_name] = desired
                if target_name == "Pelvis":
                    displacement = current.translation - source_idle[source_name].translation
                    target_displacement = MIRROR_Y @ displacement * height_scale
                    # Constant bind-height correction for Zero's boots; retain
                    # the source's full pelvis bob, sway and flight phase.
                    if name in SOURCE_BODY_MOTIONS:
                        target_displacement.z -= .03
                    pose_bone.location = target_basis[target_name][0] + rest.inverted() @ target_displacement
                    pose_bone.keyframe_insert(data_path="location", frame=frame, group=target_name)
                pose_bone.keyframe_insert(data_path="rotation_euler", frame=frame, group=target_name)
            root = target.pose.bones["Root"]
            root.location = target_basis["Root"][0]
            root.rotation_euler = target_basis["Root"][1]
            root.keyframe_insert(data_path="location", frame=frame, group="Root")
            root.keyframe_insert(data_path="rotation_euler", frame=frame, group="Root")
        baked[name] = frame_count
        if native_action is not None:
            bpy.data.actions.remove(native_action, do_unlink=True)
        print(f"QUATERNIUS_BAKED {name} <- {suffix} frames={frame_count}")
    target.animation_data.action = bpy.data.actions["Idle"]
    bpy.context.scene.frame_set(1)
    for obj in source_objects:
        bpy.data.objects.remove(obj, do_unlink=True)
    for action in imported_actions:
        bpy.data.actions.remove(action, do_unlink=True)
    return baked
