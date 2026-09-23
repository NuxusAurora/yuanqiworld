"""Derive the animated game mesh from v06, preserving stable asset names/actions."""

import sys
from pathlib import Path

import bpy

SCRIPT_DIR = Path(__file__).resolve().parent
if str(SCRIPT_DIR) not in sys.path:
    sys.path.insert(0, str(SCRIPT_DIR))
from zero_articulation import skeleton, weights, actions
from quaternius_retarget import bake as bake_quaternius


ROOT = Path(__file__).resolve().parents[2]
SOURCE = ROOT / "Blender/Characters/ZeroHighDetail_v06.blend"


def _rig():
    data = bpy.data.armatures.new("ZeroV04Rig")
    rig = bpy.data.objects.new("ZeroV04Rig", data)
    bpy.context.collection.objects.link(rig)
    bpy.context.view_layer.objects.active = rig
    rig.select_set(True)
    bpy.ops.object.mode_set(mode="EDIT")
    bones = skeleton()
    for name, (head, tail, _) in bones.items():
        bone = data.edit_bones.new(name)
        bone.head = head
        bone.tail = tail
    for name, (_, _, parent) in bones.items():
        if parent:
            data.edit_bones[name].parent = data.edit_bones[parent]
    bpy.ops.object.mode_set(mode="POSE")
    for bone in rig.pose.bones:
        bone.rotation_mode = "XYZ"
    bpy.ops.object.mode_set(mode="OBJECT")
    return rig


def _bone_for(name):
    if name.startswith(("Z03_Head", "Z03_Hair", "Z03_Crown", "Z03_Fringe", "Z03_Side", "Z03_Temple", "Z03_Ear", "Z03_Brow", "Z03_Eye", "Z03_Upper_Lid", "Z03_Sclera", "Z03_Iris", "Z03_Pupil", "Z03_Nose", "Z03_Lip")):
        return "Head"
    if name.startswith(("Z02_Boot", "Z02_Sole", "Z02_Trousers", "Z02_Kneepad", "Z03_Shin", "Z03_Toe", "Z03_Thigh")):
        return "Leg.L" if "_L" in name else "Leg.R"
    if name.startswith(("Z02_Sleeve", "Z02_Forearm", "Z02_Bracer", "Z02_Glove", "Z02_Finger", "Z02_Thumb", "Z02_Energy_Strip", "Z03_Gauntlet", "Z03_Glove_Knuckle", "Z03_Energy_Inlay")):
        return "Arm.L" if "_L" in name else "Arm.R"
    return "Spine"


def build_assets(blend_path, fbx_path):
    blend_path = Path(blend_path).resolve()
    fbx_path = Path(fbx_path).resolve()
    blend_path.parent.mkdir(parents=True, exist_ok=True)
    fbx_path.parent.mkdir(parents=True, exist_ok=True)
    bpy.ops.wm.open_mainfile(filepath=str(SOURCE))
    scene = bpy.data.scenes["Zero_Reference_Modeling"]
    bpy.context.window.scene = scene
    model = bpy.data.collections["ZERO_v02_Model"]
    omitted_back_cloth = {'Z06_Folded_Hood', 'Z06_Hood_Edge'}
    meshes = [obj for obj in model.objects if obj.type == "MESH"
              and 'Cape' not in obj.name and obj.name not in omitted_back_cloth]
    assert len(meshes) >= 150, "The character source is incomplete."
    # The accepted sculpt's knife appears at the left waist in Unity after
    # FBX axis conversion. Put its matched duplicate at the right waist;
    # leave the source sculpt untouched.
    source_knife = [obj for obj in meshes if obj.name.startswith((
        'Z02_Knife_Grip', 'Z02_Knife_Guard', 'Z02_Knife_Scabbard', 'Z02_Grip_Binding'))]
    assert len(source_knife) >= 4, "The sculpt's original knife is incomplete."
    for obj in source_knife:
        second = obj.copy()
        second.data = obj.data.copy()
        second.name = obj.name.replace('Z02_', 'Z02_Second_', 1)
        scene.collection.objects.link(second)
        for vertex in second.data.vertices:
            vertex.co.x -= .38
        meshes.append(second)
    for obj in list(bpy.data.objects):
        if obj not in meshes:
            bpy.data.objects.remove(obj, do_unlink=True)
    rig = _rig()
    for obj in meshes:
        bpy.context.view_layer.objects.active = obj
        for modifier in list(obj.modifiers):
            if modifier.type == "SUBSURF":
                modifier.levels = obj.get("game_subdivision", 1)
                modifier.render_levels = modifier.levels
            bpy.ops.object.modifier_apply(modifier=modifier.name)
        # Freeze Blender's tessellation before FBX: Unity otherwise discards
        # non-planar bevel ngons on the toe plates as self-intersecting polygons.
        triangulate = obj.modifiers.new("Portable surface triangles", "TRIANGULATE")
        bpy.ops.object.modifier_apply(modifier=triangulate.name)
        # New face, hair and hardware carry their owning bone in the editable source.
        weights(obj, rig, obj.get("deform_bone", _bone_for(obj.name)))

    socket = bpy.data.objects.new("WeaponSocket", None)
    scene.collection.objects.link(socket)
    socket.empty_display_type = "ARROWS"
    socket.empty_display_size = 0.06
    # Match the accepted sculpt's right palm; the arm tail is not the hand centre.
    socket.location = (0.351, -0.025, 0.889)
    bpy.context.view_layer.update()
    world = socket.matrix_world.copy()
    socket.parent = rig
    socket.parent_type = "BONE"
    socket.parent_bone = "Hand.R"
    socket.matrix_world = world
    bpy.context.view_layer.update()

    actions(rig)
    # Original battle keys were authored at 24 fps. Keep their real-time
    # choreography when exporting the complete character at 30 fps.
    for name in ("Charge", "GunDraw"):
        action = bpy.data.actions[name]
        for layer in action.layers:
            for strip in layer.strips:
                for bag in strip.channelbags:
                    for curve in bag.fcurves:
                        for key in curve.keyframe_points:
                            for point in (key.co, key.handle_left, key.handle_right):
                                point.x = 1.0 + (point.x - 1.0) * 29.0 / 23.0
                        curve.update()
    scene.render.fps = 30
    bake_quaternius(rig)
    rig.animation_data.action = bpy.data.actions["Idle"]
    scene.frame_start = 1
    scene.frame_end = 30
    bpy.ops.wm.save_as_mainfile(filepath=str(blend_path))
    bpy.ops.object.select_all(action="DESELECT")
    for obj in [*meshes, rig, socket]:
        obj.select_set(True)
    bpy.context.view_layer.objects.active = rig
    bpy.ops.export_scene.fbx(
        filepath=str(fbx_path), use_selection=True,
        object_types={"ARMATURE", "MESH", "EMPTY"},
        apply_unit_scale=True, apply_scale_options="FBX_SCALE_UNITS",
        axis_forward="-Z", axis_up="Y", add_leaf_bones=False,
        use_armature_deform_only=True, bake_anim=True,
        bake_anim_use_all_bones=True, bake_anim_use_all_actions=True,
        bake_anim_force_startend_keying=True, bake_anim_simplify_factor=0.0,
    )
    print(f"ZERO_V04_GAME_CHARACTER_READY blend={blend_path} fbx={fbx_path}")


if __name__ == "__main__":
    args = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    blend = Path(args[0]) if args else ROOT / "Blender/Characters/ZeroV04Game.blend"
    fbx = Path(args[1]) if len(args) > 1 else ROOT / "Unity/Assets/Art/Characters/ZeroV04Game.fbx"
    build_assets(blend, fbx)
