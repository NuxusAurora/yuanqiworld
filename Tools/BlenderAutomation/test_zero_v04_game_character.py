"""The accepted v04 sculpt must survive conversion to an animated game model."""

import importlib
import sys
import tempfile
from pathlib import Path

import bpy
import bmesh
from mathutils import Vector


SCRIPT_DIR = Path(__file__).resolve().parent
if str(SCRIPT_DIR) not in sys.path:
    sys.path.insert(0, str(SCRIPT_DIR))


def check_wrist_weights():
    for side in ('L', 'R'):
        for name in (f'Z02_Glove_{side}', f'Z02_Forearm_{side}'):
            obj = bpy.data.objects[name]
            wrist_vertices = [v for v in obj.data.vertices if .929 < (obj.matrix_world @ v.co).z < .933]
            assert wrist_vertices, f'{name}: no seam vertices sampled'
            for vertex in wrist_vertices:
                weights = {obj.vertex_groups[g.group].name: g.weight for g in vertex.groups}
                assert weights.get('Hand.'+side, 0) > .15 and weights.get('Forearm.'+side, 0) > .15, \
                    f'{name}: wrist seam needs shared skin weights, got {weights}'


def main():
    builder = importlib.import_module("build_zero_v04_game_character")
    with tempfile.TemporaryDirectory() as directory:
        blend = Path(directory) / "ZeroV04Game.blend"
        fbx = Path(directory) / "ZeroV04Game.fbx"
        builder.build_assets(blend, fbx)
        bpy.ops.wm.open_mainfile(filepath=str(blend))
        check_wrist_weights()

        # Unity culls back faces: Blender's two-sided render can hide reversed
        # facial surfaces and an inward-facing scalp, including during head pitch.
        for obj in bpy.context.scene.objects:
            if obj.type != 'MESH':
                continue
            bm = bmesh.new()
            bm.from_mesh(obj.data)
            if all(edge.is_manifold for edge in bm.edges):
                assert bm.calc_volume(signed=True) > 0, f'{obj.name} has inward-facing closed surfaces'
            bm.free()
        for name in ('Z03_Nose', 'Z03_Lip_Seam', 'Z03_Iris_L', 'Z03_Iris_R', 'Z03_Pupil_L', 'Z03_Pupil_R'):
            polygons = bpy.data.objects[name].data.polygons
            average = sum(p.normal.y * p.area for p in polygons) / sum(p.area for p in polygons)
            assert average < -.3, f'{name} faces away from the viewer: normal.y={average}'
        cap = bpy.data.objects['Z03_Hair_Fitted_Cap'].data
        top = max(cap.polygons, key=lambda p: p.center.z)
        assert top.normal.z > .5, 'Scalp crown must face outward, not disappear in Unity.'

        meshes = {obj.name for obj in bpy.context.scene.objects if obj.type == "MESH"}
        assert {"Z03_Head_Facial_Loops", "Z02_Tailored_Jacket"} <= meshes
        assert "Body" not in meshes and "Visor" not in meshes
        assert len(meshes) >= 150, len(meshes)
        assert not any('Cape' in name for name in meshes), 'Game cloak must be removed'
        def center(name):
            obj = bpy.data.objects[name]
            return sum((obj.matrix_world @ v.co for v in obj.data.vertices), Vector()) / len(obj.data.vertices)
        # With palms facing forward, thumbs/index fingers are lateral and nails dorsal.
        for side, sign in (("L", -1), ("R", 1)):
            palm = center(f"Z02_Glove_{side}")
            thumb = center(f"Z02_Thumb_{side}")
            assert sign * (thumb.x - palm.x) > .02, f"{side} thumb is inside with the palm facing forward"
            index = center(f"Z02_Finger_{side}0")
            little = center(f"Z02_Finger_{side}3")
            assert sign * (index.x - little.x) > .03, f"{side} finger order is reversed"
            assert center(f"Z06_Nail_{side}_0").y > index.y + .004, f"{side} nail faces the palm"
            assert center(f"Z03_Glove_Knuckle_{side}0").y > palm.y, f"{side} knuckle armor faces the palm"
        assert {"Idle", "Walk", "Charge", "GunDraw", "Fire", "DoubleBlade", "Hit", "Defeat"} <= set(bpy.data.actions.keys())
        rig = bpy.data.objects["ZeroV04Rig"]
        required = {'Chest', 'Pelvis', 'Neck', 'Forearm.R', 'Hand.R', 'Shin.L', 'Foot.L', 'Index.02.R'}
        assert required <= set(rig.pose.bones.keys()), 'Missing articulated elbows, wrists, fingers and knees'
        for frame in range(1, 25):
            rig.animation_data.action = bpy.data.actions['Walk']
            bpy.context.scene.frame_set(frame)
            for side in ('L', 'R'):
                shoulder = rig.pose.bones['Arm.' + side].head
                wrist = rig.pose.bones['Hand.' + side].head
                assert shoulder.z - wrist.z > .28, f'Walk arm rises above the waist: {side}/{frame}'
                assert abs(wrist.x - shoulder.x) < .20, f'Walk arm spreads sideways: {side}/{frame}'
        rig.animation_data.action = bpy.data.actions['ArmedIdle']
        bpy.context.scene.frame_set(1)
        assert abs(rig.pose.bones['Middle.02.R'].rotation_euler.x) > .5, 'Gun fingers must curl'
        assert abs(rig.pose.bones['Forearm.R'].rotation_euler.x) > .1, 'Gun elbow needs its own pose'
        rig.animation_data.action = bpy.data.actions['DoubleBlade']
        bpy.context.scene.frame_set(16)
        for side in ('L', 'R'):
            assert abs(rig.pose.bones['Middle.02.' + side].rotation_euler.x) > .5, f'{side} blade hand must grip'
        rig.animation_data.action = bpy.data.actions['Idle']
        bpy.context.scene.frame_set(1)
        idle_wrist = rig.pose.bones['Hand.R'].head.z
        rig.animation_data.action = bpy.data.actions['GunDraw']
        bpy.context.scene.frame_set(8)
        assert rig.pose.bones['Hand.R'].head.z < idle_wrist - .12, 'Right hand must reach down toward the boot'
        assert (rig.pose.bones['Hand.R'].head - rig.pose.bones['Shin.R'].tail).length < .4, 'Gun hand must approach the right boot'
        bpy.context.scene.frame_set(9)
        bones=rig.pose.bones
        rest=rig.data.bones['Shin.R']
        ankle=rig.data.bones['Foot.R']
        up=(rest.head_local-ankle.head_local).normalized()
        outward=rest.head_local-rig.data.bones['Shin.L'].head_local
        outward=(outward-up*outward.dot(up)).normalized()
        bind_point=(rest.head_local+ankle.head_local)*.5+outward*.085
        contact=bones['Shin.R'].matrix @ (rest.matrix_local.inverted() @ bind_point)
        assert (bpy.data.objects['WeaponSocket'].matrix_world.translation-contact).length < .005, 'Palm must meet boot grip at transfer frame'
        for frame in range(1,25):
            bpy.context.scene.frame_set(frame)
            assert (bones['Foot.L'].head-Vector((-.153,0,.13))).length < .005, 'Supporting boot must stay planted throughout draw'
        rig.animation_data.action = bpy.data.actions["Walk"]
        # At contact the feet separate, with the opposite hand leading. Local
        # thigh angle signs at passing are not a valid invariant for bent knees.
        bpy.context.scene.frame_set(1)
        feet = rig.pose.bones['Foot.L'].head.y-rig.pose.bones['Foot.R'].head.y
        hands = rig.pose.bones['Hand.L'].head.y-rig.pose.bones['Hand.R'].head.y
        assert  .25 < abs(feet) < .45 and feet*hands < 0, (feet,hands)
        from test_zero_walk import check_walk
        from test_zero_run import check_run
        check_walk(rig)
        check_run(rig)
        rig.animation_data.action = bpy.data.actions['Walk']
        bpy.context.scene.frame_set(1)
        start = rig.pose.bones["Leg.L"].rotation_euler.x
        bpy.context.scene.frame_set(24)
        assert abs(rig.pose.bones["Leg.L"].rotation_euler.x - start) < 0.001
        socket = bpy.data.objects.get("WeaponSocket")
        assert socket is not None and socket.parent_bone == "Hand.R"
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
