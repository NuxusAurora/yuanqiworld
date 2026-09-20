"""The accepted v04 sculpt must survive conversion to an animated game model."""

import importlib
import sys
import tempfile
from pathlib import Path

import bpy


SCRIPT_DIR = Path(__file__).resolve().parent
if str(SCRIPT_DIR) not in sys.path:
    sys.path.insert(0, str(SCRIPT_DIR))


def main():
    builder = importlib.import_module("build_zero_v04_game_character")
    with tempfile.TemporaryDirectory() as directory:
        blend = Path(directory) / "ZeroV04Game.blend"
        fbx = Path(directory) / "ZeroV04Game.fbx"
        builder.build_assets(blend, fbx)

        # Unity culls back faces: Blender's two-sided render can hide reversed
        # facial surfaces and an inward-facing scalp, including during head pitch.
        for name in ('Z03_Nose', 'Z03_Lip_Seam', 'Z03_Iris_L', 'Z03_Iris_R', 'Z03_Pupil_L', 'Z03_Pupil_R'):
            polygons = bpy.data.objects[name].data.polygons
            average = sum(p.normal.y * p.area for p in polygons) / sum(p.area for p in polygons)
            assert average < -.3, f'{name} faces away from the viewer: normal.y={average}'
        cap = bpy.data.objects['Z03_Hair_Fitted_Cap'].data
        top = max(cap.polygons, key=lambda p: p.center.z)
        assert top.normal.z > .5, 'Scalp crown must face outward, not disappear in Unity.'

        meshes = {obj.name for obj in bpy.context.scene.objects if obj.type == "MESH"}
        assert {"Z03_Head_Facial_Loops", "Z03_Open_Front_Cape", "Z02_Tailored_Jacket"} <= meshes
        assert "Body" not in meshes and "Visor" not in meshes
        assert len(meshes) >= 150, len(meshes)
        assert {"Idle", "Walk", "Charge", "Fire", "Hit", "Defeat"} <= set(bpy.data.actions.keys())
        rig = bpy.data.objects["ZeroV04Rig"]
        rig.animation_data.action = bpy.data.actions["Walk"]
        bpy.context.scene.frame_set(7)
        left_leg = rig.pose.bones["Leg.L"].rotation_euler.x
        right_leg = rig.pose.bones["Leg.R"].rotation_euler.x
        left_arm = rig.pose.bones["Arm.L"].rotation_euler.x
        right_arm = rig.pose.bones["Arm.R"].rotation_euler.x
        assert left_leg * right_leg < 0, (left_leg, right_leg)
        assert left_arm * right_arm < 0, (left_arm, right_arm)
        bpy.context.scene.frame_set(1)
        start = rig.pose.bones["Leg.L"].rotation_euler.x
        bpy.context.scene.frame_set(24)
        assert abs(rig.pose.bones["Leg.L"].rotation_euler.x - start) < 0.001
        socket = bpy.data.objects.get("WeaponSocket")
        assert socket is not None and socket.parent_bone == "Arm.R"
        assert 0.8 < socket.matrix_world.translation.z < 1.5
        assert blend.is_file() and fbx.is_file() and fbx.stat().st_size > 100_000

        bpy.ops.object.select_all(action="SELECT")
        bpy.ops.object.delete(use_global=False)
        bpy.ops.import_scene.fbx(filepath=str(fbx), use_anim=False)
        imported = bpy.data.objects.get("WeaponSocket")
        assert imported is not None and 0.8 < imported.matrix_world.translation.z < 1.5
        assert bpy.data.objects.get("Z03_Head_Facial_Loops") is not None

    print("ZERO_V04_GAME_CHARACTER_TEST_PASS")


if __name__ == "__main__":
    main()
