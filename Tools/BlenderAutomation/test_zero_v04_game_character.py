"""The accepted v04 sculpt must survive conversion to an animated game model."""

import importlib
import sys
import tempfile
import traceback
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


def check_retargeted_motions(rig):
    expected_frames = {
        'Idle': 76, 'Walk': 41, 'Run': 21,
        'JumpStart': 41, 'JumpLoop': 76, 'JumpLand': 39,
        'ArmedIdle': 51, 'ArmedWalk': 41, 'ArmedRun': 21,
        'Fire': 20, 'Hit': 11, 'Defeat': 73,
    }
    for name, last_frame in expected_frames.items():
        action = bpy.data.actions[name]
        assert tuple(round(value) for value in action.frame_range) == (1, last_frame), (name, action.frame_range)
        assert action.use_fake_user, f'{name} must survive saving without an active user'
        rig.animation_data.action = action
        positions = []
        for frame in range(1, last_frame + 1):
            bpy.context.scene.frame_set(frame)
            root = rig.pose.bones['Root']
            assert root.location.length < .0001, f'{name} contains root motion at frame {frame}'
            positions.append(rig.pose.bones['Foot.L'].head.copy())
        if name in {'Walk', 'Run', 'ArmedWalk', 'ArmedRun'}:
            travel = max(point.y for point in positions) - min(point.y for point in positions)
            assert travel > .2, f'{name} has no meaningful gait: {travel}'
    for name in ('Walk', 'Run', 'ArmedWalk', 'ArmedRun', 'JumpLoop'):
        rig.animation_data.action = bpy.data.actions[name]
        bpy.context.scene.frame_set(1)
        first = rig.pose.bones['Leg.L'].rotation_euler.copy()
        bpy.context.scene.frame_set(round(bpy.data.actions[name].frame_range[1]))
        last = rig.pose.bones['Leg.L'].rotation_euler.copy()
        gap = first.to_quaternion().rotation_difference(last.to_quaternion()).angle
        assert gap < .12, f'{name} does not close its loop: {gap}'


def set_authored_frame(frame):
    mapped = 1.0 + (frame - 1.0) * 29.0 / 23.0
    whole = int(mapped)
    bpy.context.scene.frame_set(whole, subframe=mapped - whole)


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
        assert bpy.context.scene.render.fps == 30
        assert {"Idle", "Walk", "Charge", "GunDraw", "Fire", "Hit", "Defeat"} <= set(bpy.data.actions.keys())
        assert "DoubleBlade" not in bpy.data.actions
        rig = bpy.data.objects["ZeroV04Rig"]
        required = {'Chest', 'Pelvis', 'Neck', 'Forearm.R', 'Hand.R', 'Shin.L', 'Foot.L', 'Index.02.R'}
        assert required <= set(rig.pose.bones.keys()), 'Missing articulated elbows, wrists, fingers and knees'
        check_retargeted_motions(rig)
        from test_retargeted_locomotion import check_locomotion
        check_locomotion(rig)
        for name in ('ArmedIdle', 'ArmedWalk', 'ArmedRun', 'Fire'):
            rig.animation_data.action = bpy.data.actions[name]
            bpy.context.scene.frame_set(1)
            assert abs(rig.pose.bones['Middle.02.R'].rotation_euler.x) > .5, f'{name} must keep a closed gun grip'
        for name in ('Charge', 'GunDraw'):
            assert tuple(round(value) for value in bpy.data.actions[name].frame_range) == (1, 30)
        rig.animation_data.action = bpy.data.actions['Idle']
        bpy.context.scene.frame_set(1)
        idle_wrist = rig.pose.bones['Hand.R'].head.z
        rig.animation_data.action = bpy.data.actions['GunDraw']
        set_authored_frame(8)
        assert rig.pose.bones['Hand.R'].head.z < idle_wrist - .12, 'Right hand must reach down toward the boot'
        assert (rig.pose.bones['Hand.R'].head - rig.pose.bones['Shin.R'].tail).length < .4, 'Gun hand must approach the right boot'
        set_authored_frame(9)
        bones=rig.pose.bones
        rest=rig.data.bones['Shin.R']
        ankle=rig.data.bones['Foot.R']
        up=(rest.head_local-ankle.head_local).normalized()
        outward=rest.head_local-rig.data.bones['Shin.L'].head_local
        outward=(outward-up*outward.dot(up)).normalized()
        bind_point=(rest.head_local+ankle.head_local)*.5+outward*.085
        contact=bones['Shin.R'].matrix @ (rest.matrix_local.inverted() @ bind_point)
        assert (bpy.data.objects['WeaponSocket'].matrix_world.translation-contact).length < .005, 'Palm must meet boot grip at transfer frame'
        for frame in range(1,31):
            bpy.context.scene.frame_set(frame)
            assert (bones['Foot.L'].head-Vector((-.153,0,.13))).length < .005, 'Supporting boot must stay planted throughout draw'
        rig.animation_data.action = bpy.data.actions['Walk']
        bpy.context.scene.frame_set(1)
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
    try:
        main()
    except Exception:
        traceback.print_exc()
        sys.exit(1)
