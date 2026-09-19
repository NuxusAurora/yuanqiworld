import importlib
import sys
import tempfile
from pathlib import Path

import bpy


SCRIPT_DIR = Path(__file__).resolve().parent
if str(SCRIPT_DIR) not in sys.path:
    sys.path.insert(0, str(SCRIPT_DIR))


def main():
    builder = importlib.import_module("build_single_gun_fighter")
    with tempfile.TemporaryDirectory() as temporary_directory:
        output_directory = Path(temporary_directory)
        blend_path = output_directory / "SingleGunFighter.blend"
        fbx_path = output_directory / "SingleGunFighter.fbx"

        builder.build_assets(blend_path, fbx_path)

        assert bpy.data.objects.get("FighterRig") is not None
        socket = bpy.data.objects.get("WeaponSocket")
        assert socket is not None
        assert socket.parent == bpy.data.objects["FighterRig"]
        assert socket.parent_type == "BONE"
        assert socket.parent_bone == "Arm.R"
        assert socket.matrix_world.translation.z > 0.8
        assert {"Body", "Head", "Coat"} <= set(bpy.data.objects.keys())
        assert not any(name.startswith("Rifle") for name in bpy.data.objects.keys())
        assert bpy.data.objects.get("MuzzleAnchor") is None
        assert {"Idle", "Charge", "Fire", "Hit", "Defeat"} <= set(bpy.data.actions.keys())
        assert blend_path.is_file()
        assert fbx_path.is_file()
        assert fbx_path.stat().st_size > 10_000

        bpy.ops.object.select_all(action="SELECT")
        bpy.ops.object.delete(use_global=False)
        bpy.ops.import_scene.fbx(filepath=str(fbx_path), use_anim=False)
        imported_socket = bpy.data.objects.get("WeaponSocket")
        assert imported_socket is not None
        assert imported_socket.matrix_world.translation.z > 0.8, (
            f"The exported socket fell below the hand: {imported_socket.matrix_world.translation}"
        )

    print("SINGLE_GUN_FIGHTER_TEST_PASS")


if __name__ == "__main__":
    main()
