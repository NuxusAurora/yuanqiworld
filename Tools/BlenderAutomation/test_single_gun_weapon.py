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
        required = {"Slide", "Frame", "Barrel", "Trigger", "Hammer", "Sights", "MagazineBase"}
        assert required <= {obj.name for obj in meshes}, "FireWarden pistol parts are missing"
        assert not any("Stock" in obj.name or "Foregrip" in obj.name for obj in meshes)
        assert all(obj.parent == root for obj in meshes if obj.name != "Sights")
        assert bpy.data.objects["Sights"].parent == bpy.data.objects["Slide"]
        assert grip.parent == root and muzzle.parent == root
        assert bpy.data.objects["BarrelMouth"].parent == root
        assert bpy.data.objects["RearSight"].parent == root and bpy.data.objects["FrontSight"].parent == root
        assert -.013 < grip.location.x < -.007 and .005 < grip.location.y < .015
        assert .035 < grip.location.z < .065, "Grip anchor must sit at the upper handle"
        assert -.21 < muzzle.location.y < -.18, "Muzzle must be ahead of the grip"
        assert bpy.data.objects["BarrelMouth"].location.y > muzzle.location.y
        assert blend_path.stat().st_size > 10_000
        assert fbx_path.stat().st_size > 10_000
        assert preview_path.stat().st_size > 10_000

    print("SINGLE_GUN_WEAPON_TEST_PASS")


if __name__ == "__main__":
    main()
