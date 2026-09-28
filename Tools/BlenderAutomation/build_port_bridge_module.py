"""Create the reusable 4.4 m wide, 1 m long port bridge blockout."""
from pathlib import Path
import bpy

ROOT = Path(__file__).resolve().parents[2]
SOURCE = ROOT / "Blender/Environment/PortBridgeModule.blend"
TARGET = ROOT / "Unity/Assets/Art/Terrain/YuanChuSlice/PortBridgeModule.fbx"

bpy.ops.object.select_all(action="SELECT")
bpy.ops.object.delete(use_global=False)


def box(name, location, scale):
    x, y, z = location  # author in Unity coordinates
    sx, sy, sz = scale
    bpy.ops.mesh.primitive_cube_add(size=1, location=(x, -z, y))
    obj = bpy.context.object
    obj.name = name
    obj.dimensions = (sx, sz, sy)
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    bevel = obj.modifiers.new("Soft edges", "BEVEL")
    bevel.width = .035
    bevel.segments = 1
    obj.modifiers.new("Weighted normals", "WEIGHTED_NORMAL")
    return obj


# Z is length in Unity after FBX export; deck top is local Y=0.
box("Deck plank", (0, -.12, 0), (4.4, .24, 1.0))
for x in (-2.05, 2.05):
    box("Long beam", (x, -.36, 0), (.24, .32, 1.0))
    box("Guard curb", (x, .14, 0), (.15, .28, 1.0))
for x in (-1.85, 1.85):
    for z in (-.38, .38):
        box("Support post", (x, -1.92, z), (.22, 3.6, .22))

SOURCE.parent.mkdir(parents=True, exist_ok=True)
TARGET.parent.mkdir(parents=True, exist_ok=True)
bpy.ops.wm.save_as_mainfile(filepath=str(SOURCE))
bpy.ops.object.select_all(action="SELECT")
bpy.ops.export_scene.fbx(filepath=str(TARGET), use_selection=True, apply_unit_scale=True,
                         axis_forward="-Z", axis_up="Y", add_leaf_bones=False,
                         bake_space_transform=False, use_mesh_modifiers=True)
print(f"PORT_BRIDGE_MODULE_PASS: {SOURCE} | {TARGET}")
