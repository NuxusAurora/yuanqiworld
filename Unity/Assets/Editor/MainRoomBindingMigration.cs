using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using YuanQi3D.Bootstrap;
namespace YuanQi3D.Editor
{
    public static class MainRoomBindingMigration
    {
        [MenuItem("YuanQi3D/Migrate Main Room Bindings")]
        public static void Migrate()
        {
            for (int i = 0; i < SceneManager.sceneCount; i++)
                if (SceneManager.GetSceneAt(i).isDirty) throw new InvalidOperationException("Save open scenes before migration.");
            var scene = EditorSceneManager.OpenScene("Assets/Scenes/MainRoom.unity", OpenSceneMode.Single);
            Configure(scene);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("MAIN_ROOM_BINDINGS_MIGRATED");
        }
        public static void Configure(Scene scene)
        {
            var roots = scene.GetRootGameObjects();
            Transform Find(string name) => Array.Find(roots, root => root.name == name)?.transform;
            var room = Find("MainRoomArchitecture");
            var avatar = Find("MainRoomCharacter");
            var entrance = Find("MainRoomDoor_AI");
            var camera = roots.SelectMany(root => root.GetComponentsInChildren<Camera>(true)).FirstOrDefault();
            if (room == null || avatar == null || entrance == null || camera == null)
                throw new InvalidOperationException("Cannot migrate an incomplete main room.");
            var leaf = entrance.Find("Closed door leaf");
            Renderer Part(string name) => room.Find(name)?.GetComponent<Renderer>();
            var floor = Part("Floor"); var ceiling = Part("Ceiling");
            var left = Part("Left wall"); var right = Part("Right wall"); var front = Part("Door wall");
            if (leaf == null || floor == null || ceiling == null || left == null || right == null || front == null)
                throw new InvalidOperationException("Missing room geometry bindings.");
            var door = entrance.GetComponent<RoomDoor>() ?? entrance.gameObject.AddComponent<RoomDoor>();
            door.Configure(leaf, entrance.Find("Center seam"), entrance.Find("Dark opening")?.GetComponent<Renderer>(),
                entrance.Cast<Transform>().Where(part => part.name.StartsWith("AI circuit left")).ToArray(),
                entrance.Cast<Transform>().Where(part => part.name.StartsWith("AI circuit right")).ToArray());
            var services = roots.FirstOrDefault(root => root.GetComponent<MainRoomBindings>() != null) ?? new GameObject("MainRoomServices");
            SceneManager.MoveGameObjectToScene(services, scene);
            var bindings = services.GetComponent<MainRoomBindings>() ?? services.AddComponent<MainRoomBindings>();
            bindings.Configure(camera, avatar, door, floor, ceiling, left, right, front);
            var adventure = Find("MainRoomDoor_Adventure");
            if (adventure == null || adventure.Find("Closed door leaf") == null)
                throw new InvalidOperationException("Adventure door geometry is required.");
            var adventureDoor = adventure.GetComponent<RoomDoor>() ?? adventure.gameObject.AddComponent<RoomDoor>();
            adventureDoor.Configure(adventure.Find("Closed door leaf"), adventure.Find("Center seam"),
                adventure.Find("Dark opening")?.GetComponent<Renderer>(),
                adventure.Cast<Transform>().Where(part => part.name.StartsWith("Adventure rune left")).ToArray(),
                adventure.Cast<Transform>().Where(part => part.name.StartsWith("Adventure rune right")).ToArray());
            bindings.ConfigureAdventure(adventureDoor);
            EditorUtility.SetDirty(adventureDoor);
            var controller = services.GetComponent<MainRoomModeController>() ?? services.AddComponent<MainRoomModeController>();
            controller.Configure(bindings);
            EditorUtility.SetDirty(door); EditorUtility.SetDirty(bindings); EditorUtility.SetDirty(controller);
        }
    }
}
