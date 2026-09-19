import importlib
import sys
import tempfile
from pathlib import Path

import bpy


SCRIPT_DIR = Path(__file__).resolve().parent
if str(SCRIPT_DIR) not in sys.path:
    sys.path.insert(0, str(SCRIPT_DIR))


def _triangle_count():
    total = 0
    for obj in bpy.data.objects:
        if obj.type != "MESH":
            continue
        total += sum(max(0, len(polygon.vertices) - 2) for polygon in obj.data.polygons)
    return total


def main():
    try:
        builder = importlib.import_module("build_zero_main_character")
    except ModuleNotFoundError as exc:
        raise AssertionError("Zero main-character Blender builder is missing") from exc

    with tempfile.TemporaryDirectory() as temporary_directory:
        output_directory = Path(temporary_directory)
        blend_path = output_directory / "ZeroMainCharacter.blend"
        fbx_path = output_directory / "ZeroMainCharacter.fbx"
        preview_directory = output_directory / "previews"

        builder.build_assets(blend_path, fbx_path, preview_directory)

        required_objects = {
            "ZeroRig",
            "Body",
            "Head",
            "Hair",
            "Cape",
            "Tunic",
            "Belt",
            "Dagger",
            "Holster",
            "BracerEnergy.L",
            "BracerEnergy.R",
            "Boot.L",
            "Boot.R",
            "MuzzleAnchor",
        }
        assert required_objects <= set(bpy.data.objects.keys())

        rig = bpy.data.objects["ZeroRig"]
        required_bones = {
            "Root",
            "Hips",
            "Spine",
            "Chest",
            "Neck",
            "Head",
            "UpperArm.L",
            "Forearm.L",
            "Hand.L",
            "UpperArm.R",
            "Forearm.R",
            "Hand.R",
            "Thigh.L",
            "Shin.L",
            "Foot.L",
            "Thigh.R",
            "Shin.R",
            "Foot.R",
        }
        assert required_bones <= set(rig.data.bones.keys())

        required_materials = {
            "Zero Skin",
            "Zero Hair",
            "Zero Cloth",
            "Zero Cape",
            "Zero Leather",
            "Zero Metal",
            "Zero Red Accent",
            "YuanQi Cyan",
        }
        assert required_materials <= set(bpy.data.materials.keys())

        cyan = bpy.data.materials["YuanQi Cyan"]
        assert cyan.use_nodes
        assert any(node.type == "EMISSION" for node in cyan.node_tree.nodes)

        assert {"Idle", "Charge", "Fire", "Hit", "Defeat"} <= set(bpy.data.actions.keys())
        assert 8_000 <= _triangle_count() <= 20_000

        assert blend_path.is_file()
        assert fbx_path.is_file()
        assert fbx_path.stat().st_size > 100_000
        for view in ("front", "left", "back", "right"):
            preview = preview_directory / f"zero-{view}.png"
            assert preview.is_file()
            assert preview.stat().st_size > 10_000

    print("ZERO_MAIN_CHARACTER_TEST_PASS")


if __name__ == "__main__":
    main()
