import importlib
import sys
import tempfile
from pathlib import Path

import bpy


SCRIPT_DIR = Path(__file__).resolve().parent
if str(SCRIPT_DIR) not in sys.path:
    sys.path.insert(0, str(SCRIPT_DIR))


def main():
    builder = importlib.import_module("build_single_gun_weapon")
    with tempfile.TemporaryDirectory() as temporary_directory:
        output = Path(temporary_directory)
        blend_path = output / "SingleGun.blend"
        fbx_path = output / "SingleGun.fbx"
        preview_path = output / "SingleGun.png"
        builder.build_assets(blend_path, fbx_path, preview_path)

        root = bpy.data.objects["SingleGun"]
        grip = bpy.data.objects["GripAnchor"]
        muzzle = bpy.data.objects["MuzzleAnchor"]
        meshes = [obj for obj in bpy.data.objects if obj.type == "MESH"]
        required = {"Slide", "Frame", "GripLeft", "GripRight", "TriggerGuardFront",
                    "TriggerGuardBottom", "Hammer", "RearSight", "FrontSight", "BarrelMouth"}
        assert required <= {obj.name for obj in meshes}, "1911 silhouette parts are missing"
        assert not any("Stock" in obj.name or "Foregrip" in obj.name for obj in meshes)
        assert all(obj.parent == root for obj in meshes)
        assert grip.parent == root and muzzle.parent == root
        assert 0.06 < grip.location.y < 0.13 and -0.15 < grip.location.z < -0.02, "Grip anchor must sit inside the handle, not at the trigger"
        assert -0.40 < muzzle.location.y < -0.32, "The longer 1911 barrel must stay ahead of the grip"
        assert blend_path.stat().st_size > 10_000
        assert fbx_path.stat().st_size > 10_000
        assert preview_path.stat().st_size > 10_000

    print("SINGLE_GUN_WEAPON_TEST_PASS")


if __name__ == "__main__":
    main()
